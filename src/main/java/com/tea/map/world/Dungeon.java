package com.tea.map.world;

import com.tea.map.zones.Zone;
import java.util.List;

import com.tea.map.Map;
import com.tea.map.TileMap;
import com.tea.map.zones.Cave;
import com.tea.model.Char;
import com.tea.mob.Mob;
import com.tea.constants.MobName;
import com.tea.map.MapManager;
import com.tea.constants.TaskName;
import com.tea.util.NinjaUtils;
import java.util.ArrayList;

public class Dungeon extends World {

    public static final int[][] MAP_DUNGEON = { { 91, 92, 93 }, { 94, 95, 96, 97 }, { 105, -1, 109 }, { 114, 115, 116 },
            { 125, 126, 127, 128 }, { -2 } };
    public static final int[] MAP_DUNGEON_5X = { 106, 107, 108 };
    public static final int[] MAP_DUNGEON_9X = { 157, 158, 159 };
    public static final int[][] INFO = { { 91, 35, 264, 0, 35 }, { 94, 35, 408, 1, 45 }, { 105, 35, 360, 2, 55 },
            { 114, 35, 576, 3, 65 }, { 125, 35, 552, 4, 75 }, { 157, 60, 264, 5, 95 } };
    public static final int[] REWARD = { 272, 272, 282, 282, 282, 647 };
    public static final int[] POINT = { 10, 10, 33, 33, 33, 27 };
    public static List<Dungeon> dungeons = new ArrayList<>();

    public static void addDungeon(Dungeon dungeon) {
        synchronized (dungeons) {
            dungeons.add(dungeon);
        }
    }

    public static Dungeon findDungeonById(int id) {
        synchronized (dungeons) {
            for (Dungeon dun : dungeons) {
                if (dun.id == id) {
                    return dun;
                }
            }
        }
        return null;
    }

    public ArrayList<Integer> listCharId;
    public volatile int timeFinish = 0;
    public int level;
    public long timeCreate;
    public int index = 0;
    public int levelMonster = 0;
    public int time;
    public boolean bossAppeared = false;
    private volatile boolean finished;
    private final java.util.concurrent.atomic.AtomicInteger parkExp = new java.util.concurrent.atomic.AtomicInteger();
    private final java.util.Set<Mob> defeated = java.util.concurrent.ConcurrentHashMap.newKeySet();

    public String statusLine() {
        return "Tuyến " + INFO[level][4] + " · " + defeated.size() + " quái · " + parkExp.get() + " EXP";
    }

    public static int chestCount(int level, int points, int elapsed, int members) {
        return Math.max(0, points / POINT[level]) + (elapsed > 0 ? members : 0);
    }

    public int chestCount(int points) {
        return chestCount(level, points, timeFinish, listCharId.size());
    }

    public void recordKill(Mob m, Char killer) {
        if (!com.tea.model.MapleJourney.player(killer) || killer.zone != m.zone || !m.isDead
                || !(m.zone instanceof Cave room) || room.getWorld() != this) return;
        int total, count;
        synchronized (defeated) {
            if (finished || isClosed || !defeated.add(m)) return;
            int unit = 55 * (level + 1);
            total = parkExp.addAndGet(unit * (m.isBoss ? 5 : m.levelBoss > 0 ? 2 : 1));
            count = defeated.size();
        }
        if (count == 1 || count % 10 == 0 || m.isBoss)
            service.serverMessage("Monster Park · " + total + " EXP chờ phá đảo.");
    }

    public Dungeon(int level, int time) {
        setType(World.DUNGEON);
        this.name = "Dungeon";
        generateId();
        this.listCharId = new ArrayList<>();
        this.countDown = time;
        this.time = time;
        this.level = level;
        open();
        this.timeCreate = System.currentTimeMillis();
        initFinished = true;
    }

    @Override
    public synchronized void update() {
        if (isClosed) return;
        if (countDown <= 0) {
            close();
            return;
        }
        if (finished && level != 3) { countDown--; return; }
        if (level == 5) {
            boolean isMonsterLive = false;
            for (Zone zone : zones) {
                // tối ưu lại hang 9x
                List<Mob> monsters = zone.getLivingMonsters();
                int numberLiving = monsters.size();
                if (numberLiving > 0) {
                    boolean isBossLive = false;
                    for (Mob mob : monsters) {
                        if (mob.isBoss) {
                            isBossLive = true;
                            isMonsterLive = true;
                            break;
                        }
                    }
                    if (!isBossLive) {
                        zone.killAllMonsters();
                        addPointPB(numberLiving);
                    }
                }
            }
            // All three wings must be clear. Do not randomly replay a cleared room.
            if (!isMonsterLive && !finished) finish();
        } else {
            Zone zone = zones.get(index);
            if (zone != null) {
                List<Mob> mobs = zone.getLivingMonsters();
                if (mobs.isEmpty()) {
                    if (level == 2 ? index == 4 : index == MAP_DUNGEON[level].length - 1) {
                        if (level == 4 && !bossAppeared) {
                            int size = zone.getMonsters().size();
                            Mob mob = new Mob(size, (short) 138, 120000000, (short) 75, (short) 756,
                                    (short) 672, false, true, zone);
                            size++;
                            Mob mob2 = new Mob(size, (short) 138, 120000000, (short) 75, (short) 708,
                                    (short) 672, false, true, zone);
                            zone.addMob(mob);
                            zone.addMob(mob2);
                            bossAppeared = true;
                        } else {
                            finish();
                        }
                    } else if (level == 2 && index == 1) {
                        boolean isAllMonsterLive = false;
                        for (int i = 2; i <= MAP_DUNGEON_5X.length; i++) {
                            Zone z = zones.get(i);
                            if (z.getLivingMonsters().size() > 0) {
                                isAllMonsterLive = true;
                                break;
                            }
                        }
                        if (!isAllMonsterLive) {
                            index = 2;
                            open();
                            index = 4;
                        }
                    } else {
                        index++;
                        open();
                    }
                } else {
                    if (zone.tilemap.id == 114 || zone.tilemap.id == 115) {
                        if (mobs.get(0).hp > 100) {
                            boolean mobLive = false;
                            for (Mob mob : mobs) {
                                if (mob.template.id == MobName.TRUNG_TAM_SAC
                                        || mob.template.id == MobName.LAM_THACH_THAO) {
                                    mobLive = true;
                                    break;
                                }
                            }
                            if (!mobLive) {
                                zone.setHPAllMonsters(100);
                            }
                        }
                    }
                }
            }
        }
        countDown--;
    }

    public void open() {
        int mapID = MAP_DUNGEON[this.level][index];
        if (mapID == -1) {
            for (int map5x : MAP_DUNGEON_5X) {
                Map map = MapManager.getInstance().find(map5x);
                Cave cave = new Cave(0, map.tilemap, map);
                cave.setWorld(this);
                addZone(cave);
                service.serverMessage(map.tilemap.name + " đã mở.");
            }
        } else if (mapID == -2) {
            for (int map9x : MAP_DUNGEON_9X) {
                Map map = MapManager.getInstance().find(map9x);
                Cave cave = new Cave(0, map.tilemap, map);
                cave.setWorld(this);
                addZone(cave);
                service.serverMessage(map.tilemap.name + " đã mở.");
            }
        } else {
            Map map = MapManager.getInstance().find(mapID);
            Cave cave = new Cave(0, map.tilemap, map);
            cave.setWorld(this);
            addZone(cave);
            if (index > 0) {
                service.serverMessage("Monster Park · Đã mở " + map.tilemap.name + " · " + parkExp.get() + " EXP");
            }
        }
    }

    public synchronized void finish() {
        if (isClosed || countDown <= 0) return;
        if (this.level == 3) {
            Zone zone = zones.get(index);
            if (!zone.getLivingMonsters().isEmpty()) return;
            levelMonster++;
            zone.recoveryAllMonsters(levelMonster);
        }
        int bonus;
        synchronized (defeated) {
            if (finished) return;
            finished = true;
            timeFinish = Math.max(1, time - countDown);
            bonus = com.tea.model.MapleCalendar.parkBonus(parkExp.get(),java.time.LocalDate.now());
        }
        service.serverMessage("Monster Park · Hoàn thành sau " + timeFinish + " giây. Đến Kanata nhận rương.");
        List<Char> members = getMembers();
        members.forEach(_char -> {
            try {
                if (_char.isHuman) {
                    if (com.tea.model.MapleJourney.player(_char) && _char.zone instanceof Cave room && room.getWorld()==this) {
                        _char.journey.clear(level,timeFinish);
                        if (bonus>0) {
                            _char.addExp(bonus);
                            _char.serverMessage("Monster Park · +"+bonus+" EXP");
                        }
                    }
                    if (_char.taskId == TaskName.NV_HOAT_DONG_HANG_NGAY) {
                        if (_char.taskMain != null && _char.taskMain.index == 2) {
                            _char.updateTaskCount(1);
                        }
                    }
                    if (_char.clan != null) {
                        _char.addClanPoint(10);
                    }
                }
            } catch (Exception e) {
                e.printStackTrace();
            }
        });
        if (this.level != 3) {
            countDown = 60;
            service.sendTimeInMap(countDown);
        }
    }

    public void joinZone(Char _char, int map) {
        for (Zone z : this.zones) {
            TileMap tilemap = z.tilemap;
            if (tilemap.id == map) {
                z.join(_char);
                return;
            }
        }
    }

    @Override
    public void addMember(Char _char) {
        super.addMember(_char);
        synchronized (listCharId) {
            if (!listCharId.contains(_char.id)) listCharId.add(_char.id);
        }
    }

    public void addPointPB(int point) {
        List<Char> members = getMembers();
        for (Char _char : members) {
            try {
                _char.updatePointPB(point);
            } catch (Exception e) {
                e.printStackTrace();
            }
        }

    }

    public void addExp(Char _c, long exp) {
        List<Char> members = getMembers();
        for (Char _char : members) {
            try {
                if (_char != _c) {
                    _char.addExp(exp);
                }
            } catch (Exception e) {
                e.printStackTrace();
            }
        }

    }

    public synchronized void close() {
        if (this.isClosed) {
            return;
        }
        List<Char> members = getMembers();
        for (Char _char : members) {
            try {
                if (_char.isCleaned) {
                    continue;
                }
                short[] xy = NinjaUtils.getXY(_char.mapBeforeEnterPB);
                _char.setXY(xy[0], xy[1]);
                _char.changeMap(_char.mapBeforeEnterPB);
                _char.serverMessage("Cửa hang động đã được khép lại.");
            } catch (Exception e) {
                e.printStackTrace();
            }
        }
        synchronized (defeated) {
            finished = true;
            defeated.clear();
        }
        super.close();
    }

    @Override
    public boolean enterWorld(Zone pre, Zone next) {
        return !pre.tilemap.isDungeo() && next.tilemap.isDungeo();
    }

    @Override
    public boolean leaveWorld(Zone pre, Zone next) {
        return pre.tilemap.isDungeo() && !next.tilemap.isDungeo();
    }
}
