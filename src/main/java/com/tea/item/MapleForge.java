package com.tea.item;

import com.tea.model.Char;
import com.tea.model.MapleCalendar;
import java.time.LocalDate;
import com.tea.network.Message;
import com.tea.network.Service;
import com.tea.option.ItemOption;
import java.io.*;
import java.util.List;
import java.util.concurrent.ThreadLocalRandom;
import org.json.simple.JSONArray;

/** One quote per connected client. The item reference and its state must both still match. */
public final class MapleForge {
    public static final int FEATURE=7, LIMIT=25;
    private Item quoted;
    private State version;
    private int serial, quotedPlace, quotedSlot;

    public record Roll(int grade,int first,int second,int third) {
        int code(int i){return i==0?first:i==1?second:third;}
    }
    public record State(int stars,Roll active,Roll pending) {}
    public static final State EMPTY=new State(0,null,null);
    private LocalDate quoteDate;
    private static int band(Item item){return Math.min(12,Math.max(0,(item.template.level-1)/10));}
    private static boolean weapon(Item item){return item.template.isTypeWeapon();}
    private static int[][] pool(Item item,int grade){return ForgeTables.OPTIONS[2*(grade-1)+(weapon(item)?1:0)];}
    private static int[] find(Item item,int code){
        int rank=code/10000;
        if(rank>=1&&rank<=4)for(int[] row:pool(item,rank))if(row[0]==code)return row;
        return null;
    }
    public static JSONArray save(State state){
        JSONArray out=new JSONArray();
        out.add(state.stars);
        for(Roll r:new Roll[]{state.active,state.pending}){
            out.add(r==null?0:r.grade);
            for(int i=0;i<3;i++)out.add(r==null?0:r.code(i));
        }
        return out;
    }
    private static int number(JSONArray a,int i){return ((Number)a.get(i)).intValue();}
    private static Roll restore(JSONArray a,int i){
        int rank=number(a,i);
        if(rank<1||rank>4)return null;
        return new Roll(rank,number(a,i+1),number(a,i+2),number(a,i+3));
    }
    public static State load(JSONArray a){
        if(a==null||a.size()!=9)return EMPTY;
        try{return new State(Math.max(0,Math.min(LIMIT,number(a,0))),restore(a,1),restore(a,5));}
        catch(RuntimeException ex){return EMPTY;}
    }
    private static int starId(Item item){return weapon(item)?73:item.template.isTypeClothe()?6:10;}
    private static int value(Item item,int stars){
        int units=stars+Math.max(0,stars-10)+Math.max(0,stars-15)*2+Math.max(0,stars-20)*3;
        return units*(1+band(item)/4)*(starId(item)==6?8:1);
    }
    public static void bonuses(Item item,List<ItemOption> out){
        State state=item.forge;
        if(state==null||state==EMPTY)return;
        if(state.stars>0)out.add(new ItemOption(starId(item),value(item,state.stars)));
        if(state.active!=null)for(int i=0;i<3;i++){
            int[] row=find(item,state.active.code(i));
            if(row!=null)out.add(new ItemOption(row[2],row[3+band(item)]));
        }
    }
    private static int cubeFee(Item it,int grade){
        return ForgeTables.CUBE_COST[Math.max(0,grade-1)][Math.max(0,Math.min(25,it.template.level/10))];
    }
    private static int draw(Item it,int grade,int line){
        var random=ThreadLocalRandom.current();
        if(grade>1 && random.nextInt(10000)>=ForgeTables.LINE[grade-1][line])grade--;
        int[][] table=pool(it,grade);
        int total=0;
        for(int[] o:table)total+=o[1];
        int n=random.nextInt(total);
        for(int[] o:table)if((n-=o[1])<0)return o[0];
        throw new IllegalStateException("Missing potential weight");
    }
    static int nextStar(int current,int n){
        if(current>=LIMIT)return LIMIT;
        return nextStar(current,n,ForgeTables.SUCCESS[current]);
    }
    static int nextStar(int current,int n,int success){
        if(n<success)return current+1;
        // Destruction outcomes become a safe hold. Preserve downgrade odds separately.
        return n<success+ForgeTables.DOWN[current]?Math.max(0,current-1):current;
    }
    static Roll roll(Item it,int grade){
        int rank=grade==0?1:grade+(ThreadLocalRandom.current().nextInt(10000)<ForgeTables.GRADE[grade-1]?1:0);
        return new Roll(rank,draw(it,rank,0),draw(it,rank,1),draw(it,rank,2));
    }
    private static void writeRoll(DataOutputStream w,Item item,Roll r)throws IOException{
        w.writeByte(r==null?0:r.grade);
        if(r==null)return;
        for(int i=0;i<3;i++){
            int code=r.code(i);
            int[] row=find(item,code);
            w.writeByte(code/10000);w.writeShort(row==null?0:row[2]);w.writeInt(row==null?0:row[3+band(item)]);
        }
    }
    private static void writeBadges(Char c, Service service) throws IOException {
        Message out=new Message(-124);
        try {
            DataOutputStream w=out.writer();
            w.writeByte(FEATURE);
            w.writeByte(2); // summary, not an item quote
            for(int place=0;place<2;place++){
                Item[] items=place==0?c.equipment:c.bag;
                if(items==null)continue;
                for(int i=0;i<items.length;i++){
                    Item it=items[i];
                    if(it==null||it.forge==null||it.forge==EMPTY||it.template==null||it.template.type<0||it.template.type>9)continue;
                    w.writeByte(place); w.writeShort(i); w.writeShort(it.id);
                    w.writeByte(it.forge.stars); w.writeByte(it.forge.active==null?0:it.forge.active.grade);
                }
            }
            w.writeByte(-1);
            w.flush();service.sendMessage(out);
        }finally{out.cleanup();}
    }

    public void request(Char c,Service service,DataInputStream input,int action)throws IOException{
        if(c==null||input.available()!=9||action<0||action>5)return;
        int place=input.readUnsignedByte(),slot=input.readUnsignedShort(),id=input.readUnsignedShort(),stamp=input.readInt();
        if(place>1)return;
        c.lockItem.lock();
        try{
            synchronized(c){
                if(c.isCleaned||c.zone==null||!c.isLoadFinish())return;
                if(action==5){writeBadges(c,service);return;}
                Item[] items=place==0?c.equipment:c.bag;
                Item item=items!=null&&slot<items.length?items[slot]:null;
                LocalDate today=LocalDate.now();
                int status=0;
                String note="";
                boolean changed=false;
                if(item==null||item.id!=id||item.template==null||item.template.type<0||item.template.type>9||item.isExpired()){
                    item=null;status=3;note="Trang bị đã chuyển ô hoặc không hợp lệ.";
                }else if(action>0){
                    State s=item.forge;
                    int grade=s.active==null?0:s.active.grade;
                    int price=action==1&&s.stars<LIMIT?MapleCalendar.starPrice(ForgeTables.STAR_COST[s.stars],today):action==2?cubeFee(item,grade):0;
                    status=2;
                    if(quoted!=item||version!=s||serial!=stamp||place!=quotedPlace||slot!=quotedSlot)
                        note="Trang bị đã thay đổi. Kiểm tra lại trước khi tiếp tục.";
                    else if(action==1 && !today.equals(quoteDate))note="Lịch Maple đã đổi ngày. Hãy xem lại giá và tỉ lệ.";
                    else if(c.trade!=null||c.isDead||!c.isHuman||c.isCleaned)note="Không thể rèn khi giao dịch hoặc đã gục.";
                    else if(action==1&&s.stars>=LIMIT)note="Trang bị đã đạt tối đa 25 sao.";
                    else if(action<=2&&s.pending!=null)note="Hãy chọn bộ tiềm năng trước.";
                    else if(action>=3&&s.pending==null)note="Không có kết quả đang chờ.";
                    else if(c.yen<price)note="Không đủ Meso đỏ.";
                    else{
                        State result;
                        status=1;
                        if(action==1){
                            int stars=nextStar(s.stars,ThreadLocalRandom.current().nextInt(1000),MapleCalendar.starChance(s.stars,ForgeTables.SUCCESS[s.stars],today));
                            result=new State(stars,s.active,null);
                            note=stars>s.stars?"Thành công! Trang bị đạt "+stars+" sao.":stars<s.stars?"Thất bại. Trang bị còn "+stars+" sao.":"Chưa thành công. Giữ nguyên số sao.";
                            if(stars<=s.stars)status=2;
                        }else if(action==2){
                            Roll rolled=roll(item,grade);
                            result=grade==0?new State(s.stars,rolled,null):new State(s.stars,s.active,rolled);
                            note=grade==0?"Đã mở ba dòng tiềm năng.":"Đã quay. Chọn bộ dòng muốn giữ.";
                        }else{
                            result=new State(s.stars,action==3?s.pending:s.active,null);
                            note=action==3?"Đã áp dụng bộ mới.":"Đã giữ bộ cũ.";
                        }
                        if(price>0)c.addYen(-price);
                        item.forge=result;
                        changed=true;
                    }
                }
                if(changed){
                    if(place==0){
                        c.setAbility();
                        c.hp=Math.min(c.maxHP,c.hp);c.mp=Math.min(c.maxMP,c.mp);
                        service.updatePotential();service.updateHp();service.updateMp();
                    }
                    c.saveData();
                }
                serial++;quoteDate=today;quoted=item;version=item==null?null:item.forge;quotedPlace=place;quotedSlot=slot;
                Message out=new Message(-124);
                try{
                    DataOutputStream w=out.writer();
                    w.writeByte(FEATURE);w.writeByte(place);w.writeShort(slot);w.writeShort(id);w.writeInt(serial);
                    w.writeByte(status);w.writeUTF(note);w.writeInt((int)c.yen);
                    if(item!=null){
                        State s=item.forge;
                        int n=s.stars,grade=s.active==null?0:s.active.grade;
                        w.writeByte(n);w.writeInt(n<LIMIT?MapleCalendar.starPrice(ForgeTables.STAR_COST[n],today):0);
                        w.writeShort(n<LIMIT?MapleCalendar.starChance(n,ForgeTables.SUCCESS[n],today):0);w.writeShort(n<LIMIT?ForgeTables.DOWN[n]:0);
                        w.writeShort(starId(item));w.writeInt(value(item,n));w.writeInt(value(item,Math.min(n+1,LIMIT)));
                        w.writeInt(cubeFee(item,grade));w.writeShort(grade==0?0:ForgeTables.GRADE[grade-1]);
                        writeRoll(w,item,s.active);writeRoll(w,item,s.pending);
                        w.writeInt(c.damage);w.writeInt(c.maxHP);w.writeInt(c.maxMP);
                    }
                    w.flush();service.sendMessage(out);
                }finally{out.cleanup();}
            }
        }finally{c.lockItem.unlock();}
    }
}
