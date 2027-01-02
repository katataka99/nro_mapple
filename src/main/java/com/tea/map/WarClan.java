package com.tea.map;

import com.tea.clan.Clan;
import com.tea.constants.MapName;
import com.tea.map.zones.Zone;
import com.tea.constants.ItemName;
import com.tea.event.Event;
import com.tea.event.KoroKing;
import com.tea.item.Item;
import com.tea.item.ItemFactory;
import com.tea.model.Char;
import com.tea.model.WarMember;
import com.tea.option.ItemOption;
import com.tea.server.GlobalService;
import com.tea.server.Server;
import com.tea.util.Log;
import com.tea.util.NinjaUtils;

import java.util.ArrayList;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.locks.ReadWriteLock;
import java.util.concurrent.locks.ReentrantReadWriteLock;
import java.util.logging.Level;
import java.util.logging.Logger;

public class WarClan {

    public int coinTotal;
    public String whiteName;
    public String blackName;
    public ArrayList<String> mandatoryWhiteMemberNames;
    public ArrayList<String> mandatoryBlackMemberNames;
    public ArrayList<Char> whiteMembers;
    public ArrayList<Char> blackMembers;
    public int whitePoint;
    public int blackPoint;
    public int whiteTurretKill;
    public int blackTurretKill;
    public int numberJoinedWhite;
    public int numberJoinedBlack;
    public ArrayList<WarMember> members;
    public Clan clanWhite;
    public Clan clanBlack;
    public long time;
    public volatile int status;

    public ReadWriteLock lock = new ReentrantReadWriteLock();
    public void notify(String text) {
        GlobalService.getInstance().chat("Hệ Thống", text);
    }
    public WarClan(){
        this.blackMembers = new ArrayList<>();
        this.whiteMembers = new ArrayList<>();
        this.members = new ArrayList<>();
        this.numberJoinedWhite = 0;
        this.numberJoinedBlack = 0;
        this.time = System.currentTimeMillis();
        this.whiteTurretKill = 0;
        this.blackTurretKill = 0;
        this.whitePoint = 0;
        this.blackPoint = 0;
        this.whiteName ="";
        this.blackName = "";
    }
    public WarClan(Clan clanWhite, Clan clanBlack){
        this.blackMembers = new ArrayList<>();
        this.whiteMembers = new ArrayList<>();
        this.members = new ArrayList<>();
        this.numberJoinedWhite = 0;
        this.numberJoinedBlack = 0;
        this.time = System.currentTimeMillis();
        this.whiteTurretKill = 0;
        this.blackTurretKill = 0;
        this.whitePoint = 0;
        this.blackPoint = 0;
        this.clanWhite = clanWhite;
        this.clanBlack = clanBlack;
        this.whiteName =clanWhite.name;
        this.blackName = clanBlack.name;
        this.notify("Gia tộc "+whiteName +" và gia tộc "+ blackName +" đang giao chiến với nhau");
    }

    public void initMap() {
        for (Map map : MapManager.getInstance().getMaps()) {
            if (map.id >= 117 && map.id <= 124) {
                map.setWarClan(this);
                // The clan maps have no permanent zones in the WorldV2 data.
                if (map.getZones().isEmpty()) new Zone(0, map.tilemap, map);
            }
        }
    }

    public void register() {
        this.status = 0;
    }

    public void viewTop(Char _char) {
        String info = "";
        int whitePointAdd = this.whiteTurretKill * 500;
        int blackPointAdd = this.blackTurretKill * 500;
        int whitePoint = this.whitePoint;
        if (whitePoint < 0) {
            whitePoint = 0;
        }
        int blackPoint = this.blackPoint;
        if (blackPoint < 0) {
            blackPoint = 0;
        }
        boolean checkWin = whitePoint > blackPoint;
        info += "Bạch giả: " + whitePoint + " (" + (checkWin ? "Thắng" : "Thua") + ")";
//        info += "\nTiêu diệt: " + this.whiteTurretKill + " Hắc Long Trụ";
        // info += "\nĐiểm toàn đội: +" + whitePointAdd + " và -" + blackPointAdd;
        info += "\n";
        info += "\nHắc giả: " + blackPoint + " (" + (!checkWin ? "Thắng" : "Thua") + ")";
//        info += "\nTiêu diệt: " + this.blackTurretKill + " Bạch Long Trụ";
        // info += "\nĐiểm toàn đội: +" + blackPointAdd + " và -" + whitePointAdd;
        boolean reward = false;

        info += "\n--------------------------";
        if (_char.faction != -1 && _char.time == this.time && _char.member != null) {
            int pointCT = _char.member.point;
            if (_char.faction == 0) {
                pointCT += whitePointAdd - blackPointAdd;
            }
            if (_char.faction == 1) {
                pointCT += blackPointAdd - whitePointAdd;
            }
            info += "\nĐiểm của bạn: " + pointCT;
            info += "\nK/D: " + _char.nKill + "/" + _char.nDead;
            if (this.status == 2 && _char.faction != -1 && this.time == _char.time && pointCT > 200 && _char.member.point > 200 && !_char.isRewarded) {
                reward = true;
            }
        }
        ArrayList<WarMember> list = new ArrayList<>();
        for (WarMember mem : this.members) {
            WarMember clone = mem.clone();
            if (clone.faction == 0) {
                clone.point += whitePointAdd - blackPointAdd;
            }
            if (clone.faction == 1) {
                clone.point += blackPointAdd - whitePointAdd;
            }
            if (clone.point < 0) {
                clone.point = 0;
            }
            list.add(clone);
        }
        list.sort((m1, m2) -> (Integer.compare(m2.point, m1.point)));
        int size = list.size();
        if (size > 10) {
            size = 10;
        }
        for (int i = 0; i < size; i++) {
            WarMember mem = list.get(i);
            info += "\n" + (i + 1) + ". " + Char.setNameVip(mem.name) + ": " + mem.point + " (" + (mem.faction == 0 ? "Bạch" : "Hắc") + ")";
            info += "\nDanh hiệu: " + mem.getRank();
        }
        _char.getService().reviewCT(info,  reward);
    }

    public void finish(final byte type) {
        if (this.status == 2 ) {
            final int coin = this.coinTotal * 2 * 9 / 10;
            if (type == -1) {
                clanWhite.addXu(coin / 2);
                clanBlack.addXu(coin / 2);
                for (final WarMember member : members) {
                    Char player = Char.findCharByName(member.name);
                    if (player != null) {
                        player.serverMessage("Hai gia tộc hoà nhau và nhận lại " + coin + " xu gia tộc.");
                    }
                }
            } else if (type == 0) {
                clanWhite.addXu(coin / 2);
                for (final WarMember member : members) {
                    Char player = Char.findCharByName(member.name);
                    if (player != null) {
                        player.serverMessage("Gia tộc " + clanWhite.name + " giành chiến thắng và nhận được " + coin + " xu gia tộc.");
                    }
                }
            } else if (type == 1) {
                clanBlack.addXu(coin);
                for (final WarMember member : members) {
                    Char player = Char.findCharByName(member.name);
                    if (player != null) {
                        player.serverMessage("Gia tộc " + clanBlack.name + " giành chiến thắng và nhận được " + coin + " xu gia tộc.");
                    }
                }

            }
        }
    }

    public void end() {
        ArrayList<Char> participants;
        lock.writeLock().lock();
        try {
            if (status == 2) return;
            status = 2;
            participants = new ArrayList<>(whiteMembers);
            participants.addAll(blackMembers);
        } finally {
            lock.writeLock().unlock();
        }
        try {
            if (clanWhite != null && clanBlack != null) {
                finish((byte) (whitePoint == blackPoint ? -1 : whitePoint > blackPoint ? 0 : 1));
            }
        } catch (Exception e) {
            Log.error("Failed to settle clan battle", e);
        }
        for (Char player : participants) {
            if (player.warClan != this) continue;
            player.warClan = null;
            if (player.isCleaned || player.zone == null || player.mapId < MapName.KHU_BAO_DANH_2
                    || player.mapId > MapName.SANH_2) continue;
            try {
                int destination = player.mapBeforeEnterPB;
                Map map = MapManager.getInstance().find(destination);
                if (map == null || map.tilemap.isNotSave() || map.getZones().isEmpty()) {
                    destination = player.saveCoordinate;
                }
                player.setXY(NinjaUtils.getXY(destination));
                player.changeMap(destination);
            } catch (Exception e) {
                Log.error("Failed to leave clan battle", e);
            }
        }
        if (!Boolean.getBoolean("nso.local")) {
            for (WarMember score : members) {
                try {
                    score.save();
                } catch (Exception e) {
                    Log.error("Failed to save a clan battle score", e);
                }
            }
        }
    }

    public void addMember(Char _char) {
        lock.writeLock().lock();
        try {
            if (_char.faction == 0) {
                if (!this.whiteMembers.contains(_char)) {
                    this.whiteMembers.add(_char);
                }
            }
            if (_char.faction == 1) {
                if (!this.blackMembers.contains(_char)) {
                    this.blackMembers.add(_char);
                }
            }
        } finally {
            lock.writeLock().unlock();
        }
    }
    public void addTurretPoint(int faction) {
        if (faction == 0) {
            this.whiteTurretKill += 1;
        }
        if (faction == 1) {
            this.blackTurretKill += 1;
        }
    }
    public void addMember(WarMember mem) {
        lock.writeLock().lock();
        try {
            this.members.add(mem);
        } finally {
            lock.writeLock().unlock();
        }
    }
    public void removeMember(Char _char) {
        lock.writeLock().lock();
        try {
            if (_char.faction == 0) {
                this.whiteMembers.remove(_char);
            }
            if (_char.faction == 1) {
                this.blackMembers.remove(_char);
            }
        } finally {
            lock.writeLock().unlock();
        }
    }

    public void start() {
        lock.writeLock().lock();
        try {
            if (status == 0) status = 1;
        } finally {
            lock.writeLock().unlock();
        }
    }

    public static synchronized WarClan initWarClan(Clan white, Clan black) {
        MapManager maps = MapManager.getInstance();
        if (maps.warClan != null && maps.warClan.status != 2) return null;
        WarClan match = new WarClan(white, black);
        match.initMap();
        match.register();
        maps.warClan = match;
        // The session must process both transfers immediately, outside the match timer.
        Thread timer = new Thread(new Runnable() {
            @Override
            public void run() {
                try {
                    Thread.sleep(TimeUnit.MINUTES.toMillis(5));
                    if (match.status != 0) return;
                    match.start();
                    Thread.sleep(TimeUnit.HOURS.toMillis(1));
                } catch (InterruptedException e) {
                    Thread.currentThread().interrupt();
                } finally {
                    match.end();
                }
            }
        }, "Clan battle timer");
        timer.setDaemon(true);
        timer.start();
        return match;
    }
}
