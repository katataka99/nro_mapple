package com.tea.mob;

import com.tea.map.TileMap;
import java.io.DataOutputStream;
import java.io.IOException;
import java.util.List;

/** A server-owned patrol along a single validated Maple platform, in NSO world units. */
public final class FieldPatrol {
    private static final int MAGIC = 0x4d505431; // MPT1
    private static final int WAIT = 600;
    private final short home, left, right;
    private final int step, leg, period, resetPhase;
    private long epoch, pausedAt;

    static long clock() { return System.nanoTime() / 1_000_000L; }

    public static void readBounds(MobPosition origin, Object low, Object high) {
        if (!(low instanceof Number) || !(high instanceof Number)) return;
        long a = ((Number) low).longValue(), b = ((Number) high).longValue();
        if (a < 0 || b > Short.MAX_VALUE || a >= b || origin.getX() < a || origin.getX() > b) return;
        origin.setRx0((short) a);
        origin.setRx1((short) b);
    }

    static FieldPatrol bind(TileMap map, int slot, short templateId, short x, short y, int speed) {
        if (map == null || map.monsterCoordinates == null || slot < 0 || slot >= map.monsterCoordinates.size()
                || speed <= 0 || y < 0 || y % 24 != 0 || y >= map.tmh * 24) return null;
        MobPosition p = map.monsterCoordinates.get(slot);
        int a = p.getRx0(), b = p.getRx1();
        if (p.getId() != templateId || p.getX() != x || p.getY() != y || p.isBeast()
                || a < 0 || b >= map.tmw * 24 || a >= b || x < a || x > b || map.maps == null) return null;
        for (int col = a / 24; col <= b / 24; ++col) {
            int cell = map.maps[(y / 24) * map.tmw + col];
            if (cell != 1 && cell != 7 && cell != 13 && cell != 17) return null;
        }
        return new FieldPatrol(p, slot, speed, clock());
    }

    FieldPatrol(MobPosition p, int slot, int speed, long now) {
        home = p.getX(); left = p.getRx0(); right = p.getRx1();
        // At most 24 pixels per second, within the existing one-second combat tolerance.
        step = Math.max(42, 76 - speed * 10 + slot % 3 * 3);
        leg = (right - left) * step;
        period = 2 * (leg + WAIT);
        resetPhase = (slot & 1) == 0 ? (home - left) * step : leg + WAIT + (right - home) * step;
        epoch = now - resetPhase;
    }

    synchronized short restart() {
        epoch = clock() - resetPhase;
        pausedAt = 0;
        return home;
    }

    synchronized int phase(long now) {
        return (int) Math.floorMod((pausedAt != 0 ? pausedAt : now) - epoch, (long) period);
    }

    short sample(int t) {
        int offset = t <= leg + WAIT ? Math.min(leg, t) : Math.max(0, 2 * leg + WAIT - t);
        return (short) (left + (offset + step / 2) / step);
    }

    synchronized short advance(boolean frozen) {
        long now = clock();
        if (frozen && pausedAt == 0) pausedAt = now;
        if (!frozen && pausedAt != 0) { epoch += now - pausedAt; pausedAt = 0; }
        return sample(phase(now));
    }

    static void writeEntry(DataOutputStream out, int ordinal, FieldPatrol p, long now) throws IOException {
        out.writeByte(ordinal);
        out.writeShort(p.home); out.writeShort(p.left); out.writeShort(p.right);
        out.writeShort(p.step); out.writeInt(p.phase(now));
    }

    public static void writeRoutes(DataOutputStream out, List<Mob> actors) throws IOException {
        if (actors.size() > 127) return;
        int count = 0;
        for (Mob m : actors) if (m.patrol != null) ++count;
        if (count == 0) return;
        out.writeInt(MAGIC); out.writeByte(count);
        long now = clock();
        for (int i = 0; i < actors.size(); ++i) {
            FieldPatrol p = actors.get(i).patrol;
            if (p != null) writeEntry(out, i, p, now);
        }
    }
}
