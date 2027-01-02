package com.tea.model;

import com.tea.constants.MobName;
import com.tea.constants.ItemName;
import com.tea.event.Event;
import com.tea.item.Item;
import com.tea.item.ItemFactory;
import com.tea.item.MapleItems;
import com.tea.map.world.Dungeon;
import com.tea.map.world.World;
import com.tea.mob.Mob;
import com.tea.network.Message;
import com.tea.network.Service;
import com.tea.task.Task;
import com.tea.task.TaskTemplate;
import java.io.DataInputStream;
import java.io.DataOutputStream;
import java.io.IOException;
import java.time.LocalDate;
import java.util.BitSet;
import org.json.simple.JSONArray;
import org.json.simple.JSONObject;

/** Character-local Maple progress. The task id, dungeon and seasonal ledgers remain authoritative. */
public final class MapleJourney {
    public static final String KEY = "mapleJourney";
    private static final int VERSION = 1;
    static final int DAYS = 28, HAPPY_GOAL = 300, HUNT = 999, ELITE = 15;
    private static final int[] MILESTONES = {0, 20, 40, 60, 80, 100};
    private static final int[] MESO = {0, 1000, 2000, 3000, 4000, 5000};
    private static final int[] CHAPTERS = {1, 3, 5, 10, 15, 20, 25, 30, 35, 40, 43};
    private static final String[] ROUTES = {"35", "45", "55", "65", "75", "95", "Fujuka", "Nymoz"};
    private static final String[] NEWS = {"Hành trình", "Boss", "Phụ bản", "Lịch Maple", "Máy chủ"};
    private static final int WALLET_LIMIT = 2_000_000_000;
    private long day = -1;
    private int kills, elite, missions, bosses, clears, claimed, stamps, chapterMask, mileage;
    private boolean checked;
    // TMS 32363 stores a story choice. Its item numbers are never NSO inventory IDs.
    private int rondoHat;
    public synchronized int rondoHat() { return rondoHat; }
    synchronized void chooseRondoHat(int item) {
        if (future == null && item >= 4033881 && item <= 4033883) rondoHat = item;
    }
    private int pendingChests, pendingKeys, exchange;
    private int totalBoss, totalClears, lastBoss = -1, lastSeconds, lastShare;
    private final BitSet credited = new BitSet();
    private final int[] best = new int[ROUTES.length];
    private JSONObject future;
    private final MapleCalendar calendar;

    public MapleJourney() { this(new MapleCalendar()); }
    MapleJourney(MapleCalendar calendar) { this.calendar=calendar; }

    private MapleCalendar.Goal goals() {
        return new MapleCalendar.Goal(kills,elite,missions,clears,bosses,score());
    }
    public void remind(Char c) {
        String notice;
        synchronized(this) { notice=calendar.reminder(calendar.now()); }
        if(notice!=null) c.serverMessage(notice);
    }

    public static boolean player(Char c) {
        return c != null && c.id > 0 && c.isHuman && !c.isNhanBan && !c.isPet && !c.isBot() && !c.isCleaned;
    }

    private static int number(JSONObject j, String key, int fallback, int limit) {
        Object value = j.get(key);
        if (!(value instanceof Number n) || n.longValue() < 0 || n.longValue() > limit) return fallback;
        return n.intValue();
    }

    // A newer record must survive a downgrade, even if the old server cannot read it.
    public static MapleJourney load(Object value) {
        MapleJourney p = new MapleJourney();
        if (!(value instanceof JSONObject j)) return p;
        if (number(j,"v",0,Integer.MAX_VALUE) != VERSION) { p.future = j; return p; }
        p.calendar.restore(j.get("calendar"));
        p.chooseRondoHat(number(j,"rondoHat",0,4033883));
        p.day = number(j,"day",-1,365241780);
        p.kills = number(j,"kills",0,HUNT);
        p.elite = number(j,"elite",0,ELITE);
        p.missions = number(j,"missions",0,1);
        p.bosses = number(j,"bosses",0,1000000);
        p.clears = number(j,"clears",0,1000000);
        p.claimed = number(j,"claimed",0,63);
        p.stamps = number(j,"stamps",0,DAYS);
        p.pendingChests = number(j,"fujukaChests",0,Integer.MAX_VALUE);
        p.pendingKeys = number(j,"fujukaKeys",0,Integer.MAX_VALUE);
        p.exchange = number(j,"exchange",0,255);
        p.checked = Boolean.TRUE.equals(j.get("checked"));
        p.chapterMask = number(j,"chapters",0,(1<<CHAPTERS.length)-1);
        p.mileage = number(j,"mileage",0,1000000);
        p.totalBoss = number(j,"totalBoss",0,Integer.MAX_VALUE);
        p.totalClears = number(j,"totalClears",0,Integer.MAX_VALUE);
        p.lastBoss = number(j,"lastBoss",-1,65535);
        p.lastSeconds = number(j,"lastSeconds",0,Integer.MAX_VALUE);
        p.lastShare = number(j,"lastShare",0,1000);
        if (j.get("credited") instanceof JSONArray ids) for (Object id : ids) {
            if (id instanceof Number n && n.longValue() >= 0 && n.longValue() <= 65535) p.credited.set(n.intValue());
        }
        if (j.get("best") instanceof JSONArray times) for (int i=0;i<Math.min(times.size(),p.best.length);i++) {
            if (times.get(i) instanceof Number n && n.longValue()>0 && n.longValue()<=86400) p.best[i]=n.intValue();
        }
        return p;
    }

    public synchronized JSONObject save() {
        if (future != null) return future;
        JSONObject j = new JSONObject();
        j.put("v",VERSION); j.put("day",day); j.put("kills",kills); j.put("elite",elite);
        j.put("missions",missions); j.put("bosses",bosses); j.put("clears",clears);
        j.put("claimed",claimed); j.put("stamps",stamps); j.put("checked",checked);
        j.put("chapters",chapterMask); j.put("mileage",mileage); j.put("totalBoss",totalBoss);
        j.put("totalClears",totalClears); j.put("lastBoss",lastBoss); j.put("lastSeconds",lastSeconds);
        j.put("lastShare",lastShare);
        j.put("fujukaChests",pendingChests); j.put("fujukaKeys",pendingKeys); j.put("exchange",exchange);
        JSONArray ids = new JSONArray(), times = new JSONArray();
        credited.stream().forEach(ids::add);
        for (int t : best) times.add(t);
        j.put("credited",ids); j.put("best",times);
        j.put("calendar",calendar.save());
        if (rondoHat != 0) j.put("rondoHat",rondoHat);
        return j;
    }

    synchronized void roll(LocalDate date) {
        long next = date.toEpochDay();
        if (next <= day) return;
        if (day < 0 || day < date.withDayOfMonth(1).toEpochDay()) stamps = 0;
        day = next;
        kills = elite = missions = bosses = clears = claimed = 0;
        checked = false;
        credited.clear();
    }

    public synchronized void questDone() {
        roll(calendar.now().toLocalDate());
        missions = 1;
    }

    public static boolean huntable(Mob m) {
        if (m == null || m.id < 0 || m.template == null || m.level <= 0 || m.isBeast()) return false;
        return switch (m.template.id) {
            case MobName.BU_NHIN, MobName.MOC_NHAN, MobName.THAO_DUOC, MobName.HOP_BI_AN,
                 MobName.BACH_LONG_TRU, MobName.HAC_LONG_TRU, MobName.LAM_THACH_THAO,
                 MobName.TRUNG_TAM_SAC, MobName.QUAI_VAT -> false;
            default -> true;
        };
    }

    public static void killed(Char killer, Mob mob) {
        if (!player(killer) || !huntable(mob) || killer.zone == null || killer.zone != mob.zone) return;
        if (Math.abs(killer.level - mob.level) > 20) return;
        String notice;
        int orb;
        MapleJourney p=killer.journey;
        synchronized(p){
            int prev=p.kills;
            notice=p.hunt(mob.levelBoss==1 || mob.levelBoss==2);
            orb=p.kills==prev?0:MapleCalendar.orb(p.kills,killer.level,LocalDate.ofEpochDay(p.day));
        }
        if (notice != null) killer.serverMessage(notice);
        if (orb > 0) {
            killer.addExp(orb);
            killer.serverMessage("Ngọc EXP · +"+orb+" EXP");
        }
    }

    synchronized String hunt(boolean special) {
        roll(calendar.now().toLocalDate());
        boolean reachedElite = special && elite < ELITE && ++elite == ELITE;
        if (kills >= HUNT && !reachedElite) return null;
        if (kills < HUNT) kills++;
        if (kills == HAPPY_GOAL && !checked && stamps < DAYS) return "Happy Day · Đủ 300 quái. Mở Hoạt động để nhận quà.";
        if (kills == 20 || kills == 100 || kills == HUNT || reachedElite)
            return "Haste · Đạt " + score() + " điểm. Xem quà ở Hoạt động.";
        return null;
    }

    public synchronized int boss(int id, int seconds, int share, boolean hard) {
        roll(calendar.now().toLocalDate());
        if (id < 0 || id > 65535 || share < 50 || share > 1000) return 0;
        lastBoss = id; lastSeconds = seconds; lastShare = share;
        bosses = Math.min(1000000,bosses+1);
        if (totalBoss<Integer.MAX_VALUE) totalBoss++;
        if (credited.get(id)) return 0;
        credited.set(id);
        int award = Math.min(hard ? 5 : 1, 1000000 - mileage);
        mileage += award;
        return award;
    }

    public synchronized void clear(int route, int seconds) {
        if (route < 0 || route >= best.length) return;
        roll(calendar.now().toLocalDate());
        clears = Math.min(1000000,clears+1);
        if (totalClears<Integer.MAX_VALUE) totalClears++;
        if (seconds>0 && (best[route]==0 || seconds<best[route])) best[route] = seconds;
    }

    int score() {
        int points = (kills>=20?20:0)+(kills>=100?20:0)+(kills>=300?20:0)+(kills>=HUNT?20:0);
        points += (elite>=ELITE?20:0)+(missions>0?20:0)+(bosses>0?20:0)+(clears>0?20:0);
        return Math.min(100,points);
    }

    // Map Happy Day consumables onto the existing locked Maple potion stacks.
    // Elixirs have no matching combined-use template. Give level-appropriate HP or MP supplies.
    static int gift(int slot,int level) {
        return switch (slot) {
            case 1,7 -> 13;
            case 2 -> 14;
            case 3 -> 15;
            case 4 -> 18;
            case 6 -> 19;
            default -> MapleItems.potionDrop((slot & 1) == 1,level);
        };
    }
    static int quantity(int slot) { return (slot+1)%7==0 ? 20 : 5; }
    static String money(Char c,int amount) {
        if (c.yen > WALLET_LIMIT - amount) return "Ví Meso đỏ đã đầy. Hãy để trống chỗ rồi nhận lại.";
        c.addYen(amount);
        return null;
    }

    // These two templates cannot be stacked. Carry undelivered units across logout and daily reset.
    private int deliver(Char c, int id, int remaining) {
        while (remaining > 0 && c.getSlotNull() > 0) {
            Item item = ItemFactory.getInstance().newItem(id);
            item.setQuantity(1);
            item.isLock = id == ItemName.RUONG_HAC_AM;
            if (!c.themItemToBag(item)) break;
            remaining--;
        }
        return remaining;
    }

    private int pending() { return pendingChests + pendingKeys; }

    private void deliverFujuka(Char c) {
        pendingChests = deliver(c, ItemName.RUONG_HAC_AM, pendingChests);
        pendingKeys = deliver(c, ItemName.KHOA_HAC_AM, pendingKeys);
    }

    public void fujukaReward(Char c, int chests, int keys) {
        if (!player(c) || c.journey != this || chests < 0 || keys < 0) return;
        c.lockItem.lock();
        try {
            synchronized (c) {
                synchronized (this) {
                    pendingChests += chests;
                    pendingKeys += keys;
                    if (c.trade == null) deliverFujuka(c);
                    if (pending() > 0) c.serverMessage("Túi đầy. Nhận quà Fujuka còn lại ở Hoạt động → Phụ bản.");
                }
            }
        } finally { c.lockItem.unlock(); }
    }

    // Order matches the inventory handler. saveData is synchronized on the same character.
    public String claim(Char c,int action,int index) {
        if (!player(c) || c.zone == null) return "Chưa thể nhận quà.";
        c.lockItem.lock();
        try {
            synchronized (c) {
                synchronized (this) {
                    if (c.journey != this || c.isCleaned || c.trade != null || c.isDead || future!=null) return "Chưa thể nhận quà lúc này.";
                    roll(calendar.now().toLocalDate());
                    if (action>=7 && action<=13) return calendar.play(c,goals(),action,index);
                    if (action == 2 && index > 0 && index < MILESTONES.length) {
                        if (score()<MILESTONES[index] || (claimed & (1<<index))!=0) return "Mốc này chưa mở hoặc đã nhận.";
                        String error = money(c,MESO[index]);
                        if (error!=null) return error;
                        claimed |= 1<<index;
                        return "Đã nhận " + MESO[index] + " Meso đỏ.";
                    }
                    if (action == 3 && index == stamps && stamps < DAYS && kills >= HAPPY_GOAL && !checked) {
                        Item item=ItemFactory.getInstance().newItem(gift(stamps,c.level));
                        item.setQuantity(quantity(stamps)); item.isLock=true;
                        if (!c.themItemToBag(item)) return "Túi đầy. Hãy dọn chỗ rồi nhận lại.";
                        checked=true; stamps++;
                        return "Happy Day · Ngày " + stamps + " · " + item.template.name + " × " + quantity(stamps-1);
                    }
                    if (action==4 && index>=0 && index<CHAPTERS.length && c.taskId>=CHAPTERS[index] && (chapterMask & (1<<index))==0) {
                        int amount=CHAPTERS[index]*1000;
                        String error=money(c,amount);
                        if (error!=null) return error;
                        chapterMask |= 1<<index;
                        return "Maple Guide · Nhận " + amount + " Meso đỏ.";
                    }
                    if (action==5 && index==exchange && mileage>=5) {
                        String error=money(c,5000);
                        if (error!=null) return error;
                        mileage-=5;
                        exchange=(exchange+1)&255;
                        return "Đã đổi 5 điểm boss lấy 5.000 Meso đỏ.";
                    }
                    if (action==6 && index==0 && pending()>0) {
                        int before = pending();
                        deliverFujuka(c);
                        if (before==pending()) return "Túi đầy. Quà Fujuka vẫn đang chờ.";
                        return "Đã nhận " + (before-pending()) + " món Fujuka. Còn " + pending() + " món.";
                    }
                    return "Chưa đủ điều kiện hoặc đã nhận quà.";
                }
            }
        } finally { c.lockItem.unlock(); }
    }

    private static String clock(int seconds) { return seconds > 0 ? seconds/60+":"+(seconds%60<10?"0":"")+seconds%60 : "—"; }

    private String guide(Char c) {
        StringBuilder s=new StringBuilder("c1MAPLE GUIDE    ·    "+Math.min(43,c.taskId)+" / 43\n");
        Task task = c.taskMain;
        TaskTemplate t = task==null ? Task.getTaskTemplate(c.taskId) : task.template;
        if (t==null) s.append("c2Đã hoàn thành · Đảo Maple hồi sinh.\nc0Mở Nhật ký để đọc lại 43 phần.\n");
        else {
            var page=MapleStory.page(c.taskId);
            if (page!=null) s.append("c2").append(page.chapter()).append("   ·   Xem Nhật ký\n");
            s.append("b").append(t.getName()).append('\n');
            if (task==null) s.append("c0Cấp yêu cầu   ").append(Math.max(1,t.getLeveRequire())).append('\n');
            else if (task.index>=0 && task.index<t.getSubNames().length) {
                String step=t.getSubNames()[task.index];
                s.append("c0Bước ").append(task.index+1).append(" / ").append(t.getSubNames().length).append('\n');
                if (step!=null && !step.isBlank()) s.append("c0").append(step).append('\n');
                if(task.index<t.getCounts().length && t.getCounts()[task.index]>0) s.append("c2Tiến độ  ").append(task.count).append(" / ").append(t.getCounts()[task.index]).append('\n');
            }
        }
        if (t!=null) {
            s.append("c2").append(MapleQuest.direction(c)).append('\n');
            String hint=MapleQuest.hint(c);
            if(!hint.isEmpty())s.append("c0").append(hint).append('\n');
        }
        int i=nextChapter();
        if(i<CHAPTERS.length)s.append("c1Mốc ").append(CHAPTERS[i]).append(" nhiệm vụ · ").append(CHAPTERS[i]*1000).append(" Meso đỏ\n");
        else s.append("c2Đã nhận đủ 11 mốc hành trình.\n");
        return s.append("c0Haste hôm nay    ").append(kills).append(" / 999\nc0Happy Day    ").append(Math.min(kills,HAPPY_GOAL)).append(" / 300").toString();
    }
    private int nextChapter() {
        for(int i=0;i<CHAPTERS.length;i++)if((chapterMask & (1<<i))==0)return i;
        return CHAPTERS.length;
    }
    private String bossText() {
        String text="c1SĂN BOSS    ·    "+mileage+" điểm\nc0Hôm nay  "+bosses+"   ·   Tổng  "+totalBoss+"\n";
        if(lastBoss>=0) {
            var t=com.tea.mob.MobManager.getInstance().find((short)lastBoss);
            if(t!=null)text+="b"+t.name+"\nc2"+clock(lastSeconds)+"   ·   Đóng góp "+lastShare/10+","+lastShare%10+"%\n";
        }
        return text+"c0Gây ít nhất 5% sát thương.\nc0Mỗi loại boss tính điểm một lần/ngày.\nc0Thường +1 · Từ cấp 90 +5\nc0Đổi 5 điểm lấy 5.000 Meso đỏ.";
    }
    private String park(Char c) {
        StringBuilder s = new StringBuilder("c1MONSTER PARK    ·    " + totalClears + " lần thắng\n");
        if(c.findWorld(World.DUNGEON) instanceof Dungeon d && !d.isClosed())s.append("c2").append(d.statusLine()).append('\n');
        else s.append("c0Kanata · Còn ").append(c.countPB).append(" lượt vào\n");
        s.append("c0Hạ quái tích EXP, nhận khi phá đảo.\nc0Kỷ lục theo tuyến\n");
        for(int i=0;i<best.length;i+=2)s.append("c0").append(ROUTES[i]).append("   ").append(clock(best[i])).append("      ·      ").append(ROUTES[i+1]).append("   ").append(clock(best[i+1])).append('\n');
        if (pending()>0) s.append("c2Chờ nhận   ").append(pendingChests).append(" rương · ").append(pendingKeys).append(" chìa khóa Fujuka");
        else if (c.parkReward()>0) s.append("c2Đến Kanata nhận ").append(c.parkReward()).append(" rương.");
        return s.toString();
    }
    private String eventText(Char c) {
        String season = "Chưa có mùa đặc biệt";
        if (Event.isEvent()) {
            String name = switch (Event.getEvent().getId()) {
                case Event.NGAY_PHU_NU_VIET_NAM -> "Phụ nữ Việt Nam";
                case Event.KOROKING -> "Koro King";
                case Event.TRUNG_THU -> "Trung thu";
                case Event.HALLOWEEN -> "Halloween";
                case Event.NOEL -> "Giáng sinh";
                case Event.LUNAR_NEW_YEAR -> "Tết Nguyên đán";
                case Event.WOMENS_DAY -> "Quốc tế Phụ nữ";
                case Event.SEA_GAME -> "SEA Games";
                case Event.SUMMER -> "Mùa hè";
                default -> "Lễ hội";
            };
            var points = c.getEventPoint();
            String key = com.tea.event.eventpoint.EventPoint.DIEM_TIEU_XAI;
            season = name + (points != null && points.find(key) != null ? " · Điểm tiêu xài " + points.getPoint(key) : "")
                    + "\nc0Chế tạo quà hoặc trả nhiệm vụ để được 20 điểm Haste.";
        }
        return Event.isEvent() ? season : null;
    }

    private static void row(DataOutputStream w,String label,int value,int target)throws IOException {
        w.writeUTF(label); w.writeUTF(Math.min(target,value)+"/"+target); w.writeUTF("20");w.writeByte(value>=target?2:1);
    }
    synchronized void panel(Char c, DataOutputStream w,int tab,int sub)throws IOException {
        roll(calendar.now().toLocalDate());
        if(tab==1 && sub==0){
            w.writeByte(2);w.writeInt(score());w.writeByte(MILESTONES.length);
            for(int m:MILESTONES)w.writeInt(m);
            w.writeByte(0);w.writeByte(MILESTONES.length);
            for(int i=0;i<MILESTONES.length;i++)w.writeBoolean((claimed & (1<<i))!=0);
            w.writeByte(8);
            row(w,"Săn quái",kills,20);row(w,"Săn quái",kills,100);row(w,"Happy Day",kills,HAPPY_GOAL);
            row(w,"Haste",kills,HUNT);row(w,"Tinh anh",elite,ELITE);row(w,Event.isEvent()?"Nhiệm vụ / lễ hội":"Trả nhiệm vụ",missions,1);
            row(w,"Săn boss",bosses,1);row(w,"Phá đảo",clears,1);
        }else if(tab==1 && sub==1){
            w.writeByte(3);w.writeInt(Math.min(DAYS,stamps+(checked?0:1)));w.writeByte(DAYS);
            for(int i=0;i<DAYS;i++){
                w.writeByte(0);w.writeShort(gift(i,c.level));w.writeInt(quantity(i));w.writeBoolean(true);
                w.writeByte(0);w.writeByte(0);w.writeByte(0);
                w.writeByte(i<stamps?2:i==stamps && kills>=HAPPY_GOAL && !checked?1:0);
            }
            w.writeInt(Math.min(HAPPY_GOAL,kills));w.writeInt(stamps);
        }else{
            w.writeByte(0);w.writeByte(NEWS.length);for(String title:NEWS)w.writeUTF(title);
            int latest=MapleStory.unlocked(c.taskId);
            int page=sub==5 ? latest : Math.min(latest,sub-6);
            MapleCalendar.Panel panel = sub==3 ? calendar.agenda(goals(),eventText(c)) : sub==49 ? calendar.lobby() : null;
            String text=panel!=null ? panel.text() : switch(sub){
                case 0 -> guide(c);
                case 1 -> bossText();
                case 2 -> park(c);
                case 4 -> "c1MÁY CHỦ\nc0Gia tộc   "+com.tea.clan.Clan.mapClan.size()+"\nc0Đang chơi   "+com.tea.server.ServerManager.getChars().size();
                default -> MapleStory.read(page,c.taskId);
            };
            w.writeUTF(text);
            int next=nextChapter();
            if(panel!=null && panel.action()!=0){w.writeByte(panel.action());w.writeByte(panel.index());w.writeUTF(panel.button());}
            else if(sub==0 && next<CHAPTERS.length && c.taskId>=CHAPTERS[next]){w.writeByte(4);w.writeByte(next);w.writeUTF("Nhận mốc "+CHAPTERS[next]);}
            else if(sub==1 && mileage>=5){w.writeByte(5);w.writeByte(exchange);w.writeUTF("Đổi 5 điểm");}
            else if(sub==2 && pending()>0){w.writeByte(6);w.writeByte(0);w.writeUTF("Nhận quà Fujuka");}
            else w.writeByte(0);
            w.writeByte(sub);
            if(sub>=5 && sub<49){w.writeByte(page);w.writeByte(latest);}
        }
    }
    public void request(Char c,Service service,DataInputStream in,int action)throws IOException {
        if (!player(c) || c.zone==null || c.journey!=this) return;
        Message out=new Message(-124);
        try {
            DataOutputStream w=out.writer();w.writeByte(2);
            if(action==1 && in.available()==2){
                int tab=in.readUnsignedByte(),sub=in.readUnsignedByte();
                if(tab>1 || sub>=(tab==0?50:2))return;
                w.writeByte(1);panel(c,w,tab,sub);
            }else if(action>=2 && action<=13 && in.available()==1){
                w.writeByte(2);w.writeUTF(claim(c,action,in.readUnsignedByte()));
            }else return;
            service.sendMessage(out);
        } finally {out.cleanup();}
    }
}
