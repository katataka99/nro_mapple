package com.tea.network;

import com.tea.db.jdbc.DbManager;
import com.tea.server.NinjaSchool;
import com.tea.util.StringUtils;
import java.io.DataInputStream;
import java.io.IOException;
import java.io.UTFDataFormatException;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.HashMap;
import java.util.Map;
import java.util.concurrent.Semaphore;
import java.util.concurrent.TimeUnit;

/** Handles one v95 pre-login REGISTER request without changing the session's login state. */
final class Registration95 {
    private Registration95() {}

    static final String OK = "[REG_OK] Tạo tài khoản thành công. Bạn có thể đăng nhập ngay.";
    static final String TAKEN = "[REG_TAKEN] Tên tài khoản đã được sử dụng.";
    static final String INVALID = "[REG_INVALID] Kiểm tra tên tài khoản và mật khẩu.";
    static final String RETRY = "[REG_RETRY] Vui lòng chờ một lát rồi thử lại.";
    static final String ERROR = "[REG_ERROR] Không thể tạo tài khoản lúc này.";

    // Bound CPU-intensive bcrypt work independently of the number of connected sockets.
    private static final Semaphore HASH_SLOTS = new Semaphore(2);
    private static final long WINDOW = TimeUnit.MINUTES.toNanos(1);
    private static final Map<String, long[]> ATTEMPTS = new HashMap<>();
    private static final String INSERT = "INSERT INTO users "
            + "(username, password, status, activated, group_id, Is_Admin_WEB, tester, online, balance, luong, level_reward) "
            + "VALUES (?, ?, 1, 1, 1, 0, 0, 0, 0, 0, '[0,0,0,0,0]')";

    static synchronized boolean allow(String ip, long now) {
        long[] window = ATTEMPTS.get(ip);
        if (window == null || now - window[0] >= WINDOW) {
            if (ATTEMPTS.size() >= 4096) {
                ATTEMPTS.values().removeIf(v -> now - v[0] >= WINDOW);
                if (ATTEMPTS.size() >= 4096) return false;
            }
            window = new long[] {now, 0};
            ATTEMPTS.put(ip, window);
        }
        if (window[1] >= 5) return false;
        window[1]++;
        return true;
    }

    // The Unity client prefixes standard UTF-8 bytes with a uint16 length. Java's
    // readUTF alone cannot decode four-byte UTF-8 on a subsequent ordinary login.
    private static String utf8(DataInputStream in, int max) throws IOException {
        int n = in.readUnsignedShort();
        if (n > max || n > in.available()) throw new UTFDataFormatException();
        byte[] data = new byte[n];
        try {
            in.readFully(data);
            return StandardCharsets.UTF_8.newDecoder().decode(ByteBuffer.wrap(data)).toString();
        } finally {
            java.util.Arrays.fill(data, (byte) 0);
        }
    }

    static String loginPassword(DataInputStream in) throws IOException {
        if (!in.markSupported()) return in.readUTF();
        in.mark(65537);
        try {
            return in.readUTF();
        } catch (UTFDataFormatException badModifiedUTF) {
            in.reset();
            return utf8(in, 65535);
        }
    }

    static boolean valid(String user, String secret) {
        if (user == null || !user.matches("[a-z0-9]{4,20}") || secret == null || secret.isEmpty()) return false;
        if (secret.codePoints().anyMatch(Character::isISOControl)) return false;
        int first = secret.codePointAt(0), last = secret.codePointBefore(secret.length());
        if (Character.isWhitespace(first) || Character.isSpaceChar(first)
                || Character.isWhitespace(last) || Character.isSpaceChar(last)) return false;
        int size = secret.getBytes(StandardCharsets.UTF_8).length;
        return size >= 8 && size <= 64;
    }

    static void request(Session session, Message packet) {
        if (!session.connected || session.isClosed || session.user != null
                || session.isLoginSuccess || session.isLogin || !session.sendKeyComplete) return;
        String result;
        try {
            String ip = session.IPAddress;
            if (NinjaSchool.isStop || !session.isSetClientType || ip == null || ip.isBlank() || !allow(ip, System.nanoTime())) {
                result = RETRY;
            } else if (session.isIPBlocked1(ip)) {
                result = ERROR;
            } else {
                result = submit(packet.reader(), ip, () -> DbManager.getInstance().getConnection());
            }
        } catch (Exception unavailable) {
            // Never echo or log input, driver exceptions or any derived secret.
            result = ERROR;
        }
        if (session.connected && session.user == null) session.getService().serverDialog(result);
    }

    @FunctionalInterface
    interface Pool { Connection open() throws SQLException; }

    static String submit(DataInputStream in, String ip, Pool pool) {
        final String name, secret;
        try {
            if (in == null || in.available() > 88) return INVALID;
            name = utf8(in, 20);
            secret = utf8(in, 64);
            if (in.available() != 0 || !valid(name, secret)) return INVALID;
        } catch (IOException invalidFields) {
            return INVALID;
        }
        if (!HASH_SLOTS.tryAcquire()) return RETRY;
        try {
            // No connection or row lock is held while deriving the bcrypt hash.
            final String hashed = StringUtils.hashPass(secret);
            for (int attempt = 0; attempt < 2; attempt++) {
                try (Connection db = pool.open()) {
                    return insert(db, name, hashed, ip);
                } catch (SQLException e) {
                    if (e.getErrorCode() == 1062) return TAKEN;
                    // An InnoDB gap-lock conflict can choose one concurrent insert as victim.
                    if (e.getErrorCode() != 1213 && e.getErrorCode() != 1205) return ERROR;
                }
            }
            return RETRY;
        } catch (RuntimeException e) {
            return ERROR;
        } finally {
            HASH_SLOTS.release();
        }
    }

    private static boolean exists(Connection db, String sql, String key) throws SQLException {
        try (PreparedStatement p = db.prepareStatement(sql)) {
            p.setQueryTimeout(4);
            p.setString(1, key);
            try (ResultSet rows = p.executeQuery()) { return rows.next(); }
        }
    }

    static String insert(Connection db, String name, String hashed, String ip) throws SQLException {
        // DbManager.getConnection() leases an exclusive Hikari connection. Closing
        // the lease resets its isolation and auto-commit before reuse by the pool.
        db.setTransactionIsolation(Connection.TRANSACTION_REPEATABLE_READ);
        db.setAutoCommit(false);
        try {
            if (exists(db, "SELECT 1 FROM blockip_list WHERE blocker_ip = ? LIMIT 1", ip)) {
                db.rollback();
                return ERROR;
            }
            // The v95 users.username index is non-unique. A locking equality read
            // also protects the missing-key gap until the transaction commits.
            if (exists(db, "SELECT id FROM users WHERE username = ? LIMIT 1 FOR UPDATE", name)) {
                db.rollback();
                return TAKEN;
            }
            try (PreparedStatement p = db.prepareStatement(INSERT)) {
                p.setQueryTimeout(4);
                p.setString(1, name);
                p.setString(2, hashed);
                if (p.executeUpdate() != 1) throw new SQLException("Unexpected number of account rows");
            }
            db.commit();
            return OK;
        } catch (SQLException | RuntimeException e) {
            db.rollback();
            throw e;
        }
    }
}
