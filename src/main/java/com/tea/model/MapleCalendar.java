package com.tea.model;

import java.io.DataOutputStream;
import java.io.IOException;
import java.time.*;
import java.time.format.DateTimeFormatter;
import java.time.temporal.TemporalAdjusters;
import java.time.temporal.ChronoUnit;
import java.util.List;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.concurrent.ThreadLocalRandom;
import org.json.simple.JSONObject;

/** Local adaptation of the supplied TMS schedule. The server clock controls
 * eligibility. No jobs are needed to open an event after a restart. */
public final class MapleCalendar {
    static final LocalTime OPEN = LocalTime.of(21,0,5);
    static final int ENTRY = 90, START = ENTRY+3+20, END = START+600;
    private static final DateTimeFormatter DATE=DateTimeFormatter.ofPattern("dd/MM");
    private static final DateTimeFormatter TIME=DateTimeFormatter.ofPattern("HH:mm:ss");
    private static final String[] DAYS={"","T2","T3","T4","T5","T6","T7","CN"};
    private static final String[] HANDS={"Búa","Bao","Kéo"};
    private static final int CELLS=(1<<25)-1;
    private static final LocalDate ANCHOR=LocalDate.of(2025,6,1);
    static final int PRIZE=3000;
    private final Clock clock;
    private long day=-1, notified=-1;
    private int seasonal, wins, draws, lastDraw, round, lastChoice=-1, lastOpponent=-1;
    private boolean joined, paid;
    private JSONObject newer;

    MapleCalendar(){this(Clock.systemDefaultZone());}
    MapleCalendar(Clock clock){this.clock=clock;}
    LocalDateTime now(){return LocalDateTime.now(clock);}
    private static int read(JSONObject j,String key,int fallback,int limit){
        Object value=j.get(key);
        return value instanceof Number n && n.longValue()>=0 && n.longValue()<=limit ? n.intValue():fallback;
    }
    void restore(Object value){
        if(!(value instanceof JSONObject j))return;
        if(read(j,"v",0,100)!=1){newer=j;return;}
        day=read(j,"day",-1,365241780);seasonal=read(j,"seasons",0,63);
        wins=read(j,"wins",0,3);draws=read(j,"draws",0,CELLS);
        lastDraw=read(j,"last",0,25);round=read(j,"round",0,255);
        lastChoice=read(j,"mine",-1,2);lastOpponent=read(j,"theirs",-1,2);
        joined=Boolean.TRUE.equals(j.get("joined"));paid=Boolean.TRUE.equals(j.get("paid"));
    }
    JSONObject save(){
        if(newer!=null)return newer;
        JSONObject j=new JSONObject();j.put("v",1);j.put("day",day);j.put("seasons",seasonal);
        j.put("wins",wins);j.put("draws",draws);j.put("last",lastDraw);j.put("round",round);
        j.put("mine",lastChoice);j.put("theirs",lastOpponent);j.put("joined",joined);j.put("paid",paid);
        return j;
    }
    private void advance(LocalDate date){
        long today=date.toEpochDay();
        if(today<=day)return;
        day=today;joined=paid=false;seasonal=wins=draws=lastDraw=round=0;lastChoice=lastOpponent=-1;
    }
    // EventList.json lists 4 June Sundays. Repeat those weeks in sequence, including fifth Sundays.
    public static int sunday(LocalDate date){
        if(date.getDayOfWeek()!=DayOfWeek.SUNDAY)return 0;
        return 1+Math.floorMod(ChronoUnit.WEEKS.between(ANCHOR,date),4);
    }
    public static int starPrice(int fee,LocalDate date){return sunday(date)==3?(fee+1)/2:fee;}
    public static int starChance(int stars,int base,LocalDate date){
        return sunday(date)==1 && stars>=5 ? Math.min(1000,base*120/100):base;
    }
    public static int parkBonus(int exp,LocalDate date){return sunday(date)==4?exp*3:exp;}
    static int orb(int kills,int level,LocalDate date){
        if(kills<=0 || kills%50!=0 || kills>999)return 0;
        int base=10*Math.max(1,Math.min(200,level));
        return sunday(date)==2?4*base:base;
    }
    static String sundayText(LocalDate date){return switch(sunday(date)){
        case 1 -> "Rèn từ 5 sao · tỉ lệ thành công ×1,2";
        case 2 -> "Ngọc EXP mỗi 50 quái · EXP ×4";
        case 3 -> "Giảm 50% phí nâng sao";
        case 4 -> "EXP phá đảo Monster Park ×3";
        default -> "";
    };}
    static int game(LocalDate date){int d=date.getDayOfWeek().getValue();return d==7?0:(d%2==1?1:2);}
    static String name(LocalDate date){return switch(game(date)){case 1->"Oẳn tù tì";case 2->"Bingo";default->"Sunday Maple";};}
    static int seconds(LocalDateTime t){return t.toLocalTime().toSecondOfDay()-OPEN.toSecondOfDay();}
    static boolean entry(LocalDateTime t){return game(t.toLocalDate())!=0 && seconds(t)>=0 && seconds(t)<ENTRY;}
    static boolean live(LocalDateTime t){return game(t.toLocalDate())!=0 && seconds(t)>=START && seconds(t)<END;}
    String reminder(LocalDateTime t){
        LocalDate d=t.toLocalDate();if(notified==d.toEpochDay())return null;
        if(game(d)==0){notified=d.toEpochDay();return "Sunday Maple · "+sundayText(d);}
        if(!entry(t))return null;
        notified=d.toEpochDay();return name(d)+" đang mở đăng ký! Vào Hoạt động > Lịch Maple trước 21:01:35.";
    }
    // Month/day and time taken from QuestData/16403, UIEvent.skillData and AnnualEvent 2021-23.
    // Past campaign years are projected onto the local calendar, never enabled as old TMS jobs.
    record Season(int id,String title,LocalDateTime start,LocalDateTime end,String goal,int target,int meso){
        boolean contains(LocalDateTime t){return !t.isBefore(start)&&t.isBefore(end);}
        int progress(int kills,int elite,int missions,int clears,int bosses,int score){
            return Math.min(target,switch(id){case 0 -> missions;case 1 -> elite;case 2 -> kills;case 3 -> clears;case 4 -> score;default -> bosses;});
        }
    }
    static List<Season> seasons(LocalDateTime now){
        List<Season> list=new ArrayList<>();
        int year=now.getYear();
        for(int y=year-1;y<=year+1;y++){
            LocalDate wed=LocalDate.of(y,11,1).with(TemporalAdjusters.firstInMonth(DayOfWeek.WEDNESDAY));
            list.add(new Season(0,"Campus Life",LocalDateTime.of(y,12,5,0,0),LocalDateTime.of(y+1,6,19,0,0),"Trả nhiệm vụ hoặc chế tạo lễ hội",1,1500));
            list.add(new Season(1,"Haste Plus",LocalDateTime.of(y,5,12,9,0),LocalDateTime.of(y,5,26,0,0),"Hạ quái tinh anh",15,4000));
            list.add(new Season(2,"Starlight",LocalDateTime.of(y,6,25,9,0),LocalDateTime.of(y,9,17,0,0),"Săn quái gần cấp",300,2000));
            list.add(new Season(3,"Double Up",LocalDateTime.of(y,8,20,9,0),LocalDateTime.of(y,10,15,0,0),"Phá đảo phụ bản",1,2500));
            list.add(new Season(4,"Battle Pass",LocalDateTime.of(y,9,10,0,0),LocalDateTime.of(y,10,15,0,0),"Điểm Haste",100,2500));
            list.add(new Season(5,"Eos và Helios",wed.atTime(9,0),wed.plusWeeks(4).atStartOfDay(),"Hạ boss đủ ghi công",1,3000));
        }
        list.removeIf(s->!s.end().isAfter(now)||s.start().isAfter(now.plusYears(1)));
        list.sort(Comparator.comparing(Season::start));return list;
    }
    record Goal(int kills,int elite,int missions,int clears,int bosses,int score){
        int progress(Season s){return s.progress(kills,elite,missions,clears,bosses,score);}
    }
    record Panel(String text,int action,int index,String button){}
    Panel agenda(Goal goal,String local){
        LocalDateTime now=now();LocalDate date=now.toLocalDate();advance(date);
        StringBuilder s=new StringBuilder("c1LỊCH MAPLE  ·  "+DAYS[date.getDayOfWeek().getValue()]+"  "+DATE.format(date)+"\nc0Giờ máy chủ  "+TIME.format(now)+"   UTC"+clock.getZone().getRules().getOffset(now)+"\n");
        if(game(date)==0)s.append("c2Sunday Maple · ").append(sundayText(date)).append('\n');
        else s.append("c2").append(name(date)).append(" · ").append(phase(now)).append('\n');
        s.append("c0Hằng ngày · Happy Day và Haste\nc1ĐANG DIỄN RA\n");
        int action=0,index=0;String button="";boolean any=false;
        List<Season> all=seasons(now);
        for(Season e:all){
            if(!e.contains(now))continue;
            any=true;boolean done=(seasonal&(1<<e.id()))!=0;int count=goal.progress(e);
            s.append(done?"c2":"b").append(e.title()).append(" · đến ").append(DATE.format(e.end().minusSeconds(1))).append(done?" · Đã nhận hôm nay":" · "+e.meso()+" Meso đỏ").append('\n');
            s.append("c0").append(e.goal()).append("   ").append(count).append('/').append(e.target()).append('\n');
            if(!done && count==e.target() && action==0){action=7;index=e.id();button="Nhận "+e.title();}
        }
        if(!any)s.append("c0Chưa có chiến dịch mùa.\n");
        s.append("c0Mỗi chiến dịch có một phần quà mỗi ngày.\n");
        while(s.chars().filter(ch->ch=='\n').count()<10)s.append("c0\n");
        s.append("c1BẢY NGÀY TIẾP THEO\n");
        for(int i=1;i<=7;i++){
            LocalDate d=date.plusDays(i);s.append("c0").append(DAYS[d.getDayOfWeek().getValue()]).append("  ").append(DATE.format(d)).append("   ·   ");
            if(game(d)==0)s.append(sundayText(d));else s.append("21:00:05   ").append(name(d));
            s.append('\n');
        }
        s.append("c0Đăng ký 90 giây. Chơi ngay trong bảng Hoạt động.\nc1CÁC ĐỢT SẮP TỚI\n");
        for(Season e:all)if(now.isBefore(e.start()))s.append("c0").append(DATE.format(e.start())).append("  ").append(e.start().toLocalTime()).append(" – ").append(DATE.format(e.end().minusSeconds(1))).append("    ").append(e.title()).append('\n');
        if(local!=null)s.append("c2").append(local);else if(s.length()>0)s.setLength(s.length()-1);
        return new Panel(s.toString(),action,index,button);
    }
    private String phase(LocalDateTime t){
        if(paid)return "Đã nhận quà";
        if(complete(t.toLocalDate()))return "Đang chờ nhận quà";
        if(entry(t)&&!joined)return "Đăng ký trước 21:01:35";
        if(joined&&seconds(t)<START)return "Bắt đầu lúc 21:01:58";
        if(joined&&live(t))return "Đang chơi · kết thúc 21:11:58";
        return seconds(t)<0?"Đăng ký 21:00:05 – 21:01:35":"Đã đóng đăng ký";
    }
    static boolean line(int board){
        for(int i=0;i<5;i++){
            int row=31<<(i*5), column=0x108421<<i;
            if((board&row)==row||(board&column)==column)return true;
        }
        int a=0x1041041,b=0x111110;
        return (board&a)==a||(board&b)==b;
    }
    private boolean complete(LocalDate date){return game(date)==1?wins==3:game(date)==2&&line(draws);}
    private static int result(int choice,int opponent){return Math.floorMod(choice-opponent,3);}
    Panel lobby(){
        LocalDateTime t=now();LocalDate date=t.toLocalDate();advance(date);int type=game(date);
        if(type==0)return new Panel("c1SUNDAY MAPLE\nc2"+sundayText(date)+"\nc0Ưu đãi tự áp dụng hôm nay.\nc0Thứ Hai, Tư, Sáu · Oẳn tù tì\nc0Thứ Ba, Năm, Bảy · Bingo\nc0Đăng ký lúc 21:00:05 theo giờ máy chủ.",0,0,"");
        String title="c1"+name(date)+"   ·   "+TIME.format(t)+"\nc2"+phase(t)+"\n";
        if(complete(date))return new Panel(title+"c0"+(type==1?"Đã thắng 3 ván.":"Bingo! Đã hoàn thành một hàng.")+"\nc0Quà hôm nay · 3.000 Meso đỏ",paid?0:12,round,"Nhận quà");
        if(!joined||!live(t))return new Panel(title+"c0T2, T4, T6 · Oẳn tù tì. Thắng 3 ván.\nc0T3, T5, T7 · Bingo. Hoàn thành một hàng.\nc0Đăng ký trong 90 giây từ 21:00:05.\nc0Ván chơi từ 21:01:58 đến 21:11:58.\nc0Chơi cá nhân, không cần rời bản đồ.\nc0Quà thắng · 3.000 Meso đỏ một lần mỗi ngày.",entry(t)&&!joined?8:0,round,"Đăng ký");
        if(type==1){
            String last=lastChoice<0?"Chọn một trong ba nút bên dưới.":"Bạn ra "+HANDS[lastChoice]+" · Máy ra "+HANDS[lastOpponent]+" · "+new String[]{"Hòa","Thắng","Thua"}[result(lastChoice,lastOpponent)];
            return new Panel(title+"c0Thắng   "+wins+" / 3\nc0"+last+"\nc0Búa thắng Kéo, Kéo thắng Bao, Bao thắng Búa.",9,round,"Búa");
        }
        StringBuilder board=new StringBuilder(title).append("c0Rút số để xếp đủ một hàng ngang, dọc hoặc chéo.\n");
        for(int i=0;i<25;i++){
            if(i%5==0)board.append('b');board.append((draws&(1<<i))!=0?"[×]":String.format(java.util.Locale.ROOT,"%02d",i+1));
            board.append(i%5==4?"\n":"       ");
        }
        board.append("c2").append(lastDraw==0?"Chọn Rút số để bắt đầu.":"Vừa rút số "+lastDraw+" · Đã rút "+Integer.bitCount(draws)+" / 25");
        return new Panel(board.toString(),13,round,"Rút số");
    }
    // Called inside the same inventory, character and journey locks as the older milestones.
    String play(Char c,Goal goal,int action,int index){
        LocalDateTime t=now();LocalDate date=t.toLocalDate();advance(date);
        if(newer!=null || day!=date.toEpochDay())return "Chưa thể cập nhật lịch.";
        if(action==7){
            for(Season e:seasons(t))if(e.id()==index&&e.contains(t)&&goal.progress(e)==e.target() && (seasonal&(1<<index))==0){
                String error=MapleJourney.money(c,e.meso());if(error!=null)return error;
                seasonal|=1<<index;return e.title()+" · Đã nhận "+e.meso()+" Meso đỏ.";
            }
            return "Chưa đủ điều kiện hoặc đã nhận quà mùa hôm nay.";
        }
        if(index!=round || paid || game(date)==0)return "Ván đã thay đổi. Hãy xem lại lịch.";
        if(action==8 && !joined && entry(t)){joined=true;round++;return "Đã đăng ký. Trở lại lúc 21:01:58 để chơi.";}
        if(!joined)return "Chưa đăng ký hoặc đã hết giờ.";
        if(complete(date)){
            if(action!=12)return "Bạn đã thắng. Hãy nhận quà.";
            String error=MapleJourney.money(c,PRIZE);if(error!=null)return error;
            paid=true;return "Đã nhận 3.000 Meso đỏ.";
        }
        if(!live(t))return "Ván chưa bắt đầu hoặc đã kết thúc.";
        var rng=ThreadLocalRandom.current();
        if(game(date)==1 && action>=9 && action<=11){
            lastChoice=action-9;lastOpponent=rng.nextInt(3);
            if(result(lastChoice,lastOpponent)==1)wins++;
        }else if(game(date)==2 && action==13){
            int left=CELLS&~draws;
            int skip=rng.nextInt(Integer.bitCount(left));while(skip-->0)left&=left-1;
            lastDraw=Integer.numberOfTrailingZeros(left)+1;draws|=Integer.lowestOneBit(left);
        }else return "Thao tác không phù hợp với trò chơi hôm nay.";
        round=(round+1)&255;return "";
    }
}
