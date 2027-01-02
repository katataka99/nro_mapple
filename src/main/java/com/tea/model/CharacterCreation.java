package com.tea.model;

import com.tea.item.ItemManager;
import com.tea.item.ItemTemplate;
import com.tea.server.GameData;
import com.tea.skill.HeroSkills;
import com.tea.skill.Skill;
import java.io.DataInputStream;
import java.io.IOException;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import com.tea.item.Item;
import org.json.simple.JSONObject;

/** Server-owned initial state. Only a name, appearance and playable class cross the wire. */
final class CharacterCreation {
    private static final int[][] HEADS = {{11, 26, 27, 28}, {2, 23, 24, 25}};
    final String name;
    final int gender;
    final int head;
    final int hero;

    private CharacterCreation(String name, int gender, int head, int hero) {
        this.name = name;
        this.gender = gender;
        this.head = head;
        this.hero = hero;
    }

    static CharacterCreation read(DataInputStream in) throws IOException {
        String name = in.readUTF();
        if (!name.matches("[a-z0-9]{6,15}")) {
            throw new IllegalArgumentException("Tên cần từ 6 đến 15 chữ thường không dấu hoặc chữ số.");
        }
        int gender = in.readUnsignedByte();
        int head = in.readUnsignedByte();
        if (gender > 1) throw new IllegalArgumentException("Giới tính không hợp lệ.");
        boolean legacy = in.available() == 0;
        int hero = legacy ? HeroClass.NONE : in.readUnsignedByte();
        if (!legacy && (!HeroClass.valid(hero) || in.available() != 0)) {
            throw new IllegalArgumentException("Lớp nhân vật không hợp lệ.");
        }
        for (int valid : HEADS[gender]) {
            if (head == valid) return new CharacterCreation(name, gender, head, hero);
        }
        if (legacy) return new CharacterCreation(name, gender, HEADS[gender][0], HeroClass.NONE);
        throw new IllegalArgumentException("Kiểu tóc không hợp lệ.");
    }

    JSONObject profile() {
        JSONObject data = new JSONObject();
        data.put("heroClass", hero);
        data.put("jobId", HeroClass.jobId(hero));
        data.put("exp", 0);
        data.put("expDown", 0);
        data.put("hieuChien", 0);
        data.put("countFinishDay", 20);
        data.put("countLoopBoss", 2);
        data.put("countPB", 1);
        data.put("limitKyNangSo", 0);
        data.put("limitTiemNangSo", 0);
        return data;
    }

    int equipmentKey() {
        return hero == HeroClass.NONE ? 0 : HeroClass.baseClass(hero);
    }

    String potentials() {
        return hero == HeroClass.NONE || equipmentKey() % 2 == 1 ? "[15,5,5,5]" : "[5,5,10,10]";
    }

    String starterSkills() {
        if (hero == HeroClass.NONE) return "[]";
        return "[{\"id\":" + HeroClass.starterAttack(hero) + ",\"point\":1}]";
    }

    String shortcuts(int slots) {
        int first = hero == HeroClass.NONE ? -1 : HeroSkills.shortcutCode(HeroClass.starterAttack(hero));
        return "[" + first + ",-1".repeat(slots - 1) + "]";
    }

    String equipment() {
        if (hero == HeroClass.NONE) return "[]";
        // A bound, unenhanced weapon. Use only beginner-strength bonuses, not the later school reward.
        int key = equipmentKey();
        int attackOption = key % 2 == 1 ? 0 : 1;
        return "[{\"id\":" + HeroClass.starterWeapon(hero) + ",\"expire\":-1,\"isLock\":true,\"yen\":0,\"upgrade\":0,"
                + "\"sys\":" + ((key + 1) / 2) + ",\"options\":[[" + attackOption + ",10],[" + (8 + attackOption) + ",1]],\"gems\":[]}]";
    }

    static boolean isStarter(int hero, Item item) {
        if (!HeroClass.valid(hero) || item == null || item.id != HeroClass.starterWeapon(hero)
                || !item.isLock || item.upgrade != 0 || item.yen != 0 || item.options == null || item.options.size() != 2) {
            return false;
        }
        int key = HeroClass.baseClass(hero);
        int option = key % 2 == 1 ? 0 : 1;
        return item.sys == (key + 1) / 2 && item.options.get(0).optionTemplate.id == option
                && item.options.get(0).param == 10 && item.options.get(1).optionTemplate.id == option + 8
                && item.options.get(1).param == 1;
    }

    private int weaponPart() throws SQLException {
        if (hero == HeroClass.NONE) return -1;
        int id = HeroClass.starterAttack(hero);
        Skill first = GameData.getInstance().getSkill(HeroClass.jobId(hero), id, 1);
        if (first == null || first.template.type != Skill.SKILL_CLICK_USE_ATTACK || HeroSkills.heroOf(id) != hero) {
            throw new SQLException("Starter attack unavailable for class " + hero);
        }
        ItemTemplate weapon = ItemManager.getInstance().getItemTemplate(HeroClass.starterWeapon(hero));
        if (weapon == null || !weapon.isTypeWeapon() || !weapon.checkSys(equipmentKey())) {
            throw new SQLException("Starter weapon unavailable for class " + hero);
        }
        return weapon.part;
    }

    String insert(Connection conn, int account, int server) throws SQLException {
        if (conn.getAutoCommit()) throw new SQLException("Character creation requires a transaction");
        try (PreparedStatement lock = conn.prepareStatement("SELECT id FROM users WHERE id = ? FOR UPDATE")) {
            lock.setInt(1, account);
            try (ResultSet rs = lock.executeQuery()) {
                if (!rs.next()) throw new SQLException("Account unavailable");
            }
        }
        try (PreparedStatement slots = conn.prepareStatement("SELECT COUNT(*) FROM players WHERE user_id = ? AND server_id = ?")) {
            slots.setInt(1, account);
            slots.setInt(2, server);
            try (ResultSet rs = slots.executeQuery()) {
                if (!rs.next()) throw new SQLException("Roster unavailable");
                int limit = hero == HeroClass.NONE ? HeroClass.LEGACY_SLOTS : HeroClass.CHARACTER_SLOTS;
                if (rs.getInt(1) >= limit) return "Tài khoản đã đủ " + limit + " nhân vật trên máy chủ này.";
            }
        }
        try (PreparedStatement names = conn.prepareStatement("SELECT id FROM players WHERE name = ? LIMIT 1 FOR UPDATE")) {
            names.setString(1, name);
            try (ResultSet rs = names.executeQuery()) {
                if (rs.next()) return "Tên nhân vật đã tồn tại!";
            }
        }
        return insertPlayer(conn, account, server, weaponPart());
    }

    String insertPlayer(Connection conn, int account, int server, int weaponPart) throws SQLException {
        String sql = "INSERT INTO players(user_id,server_id,name,gender,head,`class`,`data`,potential,`point`,"
                + "skill,equiped,weapon,onCSkill,onKSkill,onOSkill,fashion,bijuu,bag,box,mount,effect,friends,enemies) "
                + "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,'[]','[]','[]','[]','[]','[]','[]','[]')";
        try (PreparedStatement stmt = conn.prepareStatement(sql)) {
            stmt.setInt(1, account);
            stmt.setInt(2, server);
            stmt.setString(3, name);
            stmt.setInt(4, gender);
            stmt.setInt(5, head);
            stmt.setInt(6, equipmentKey());
            stmt.setString(7, profile().toJSONString());
            stmt.setString(8, potentials());
            stmt.setInt(9, hero == HeroClass.NONE ? 0 : 5);
            stmt.setString(10, starterSkills());
            stmt.setString(11, equipment());
            stmt.setInt(12, weaponPart);
            stmt.setString(13, shortcuts(5));
            stmt.setString(14, shortcuts(3));
            stmt.setString(15, shortcuts(5));
            if (stmt.executeUpdate() != 1) throw new SQLException("Character insert did not affect one row");
        }
        return null;
    }
}
