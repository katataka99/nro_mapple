package com.tea.mob;

import com.tea.constants.MobName;
import com.tea.model.Char;
import com.tea.model.MapleJourney;
import com.tea.network.Message;
import java.io.IOException;
import java.util.HashMap;
import java.util.Map;

/** Owned by a single boss spawn. Keep player ids only so a logout cannot retain the session. */
final class BossEncounter {
    private final Map<Integer,Long> dealt = new HashMap<>();
    private long started, total, strikeAt;
    private int phase, target, x, y;
    private boolean complete;

    static boolean eligible(Mob m) {
        return m.isBoss && m.zone != null && m.template != null && m.id >= 0 && m.maxHP > 0
                && m.template.id < MobName.PET_BI_RE_HANH && m.template.id != MobName.KORO
                && m.template.id != MobName.TUAN_LOC && m.template.id != MobName.BOSS_TUAN_LOC
                && !m.zone.tilemap.isChienTruong()
                && m.template.id != MobName.HOP_BI_AN && m.template.id != MobName.QUAI_VAT
                && m.template.id != MobName.BACH_LONG_TRU && m.template.id != MobName.HAC_LONG_TRU;
    }

    void hit(Mob m, Char c, int before, long now) {
        if (!MapleJourney.player(c) || c.zone!=m.zone || before<=0) return;
        int damage = before - Math.max(0,m.hp);
        if (damage <= 0) return;
        boolean warn = false;
        synchronized (this) {
            if (complete) return;
            if (total==0) started=now;
            total+=damage;
            dealt.merge(c.id,(long)damage,Long::sum);
            // Keep scripted objects, seasonal bosses and faction objectives on their own AI.
            if (m.hp>0 && m.level>0 && m.template.id!=MobName.NGUOI_TUYET && m.template.id!=MobName.BOSS_TUAN_LOC
                    && m.template.id!=MobName.CHUOT_CANH_TY && m.template.id!=MobName.KORO_KING
                    && !m.zone.tilemap.isChienTruong() && !m.zone.tilemap.isDungeoClan()) {
                int next = 100L*m.hp<=30L*m.maxHP ? 2 : 100L*m.hp<=70L*m.maxHP ? 1 : 0;
                if(next>phase){
                    phase=next;
                    if(strikeAt==0){
                        target=c.id; x=c.x; y=c.y; strikeAt=now+3_000_000_000L;warn=true;
                    }
                }
            }
        }
        if (warn) {
            c.serverMessage("Boss đánh dấu vị trí! Ra khỏi vùng đỏ trong 3 giây.");
            Message mark = new Message(-124);
            try {
                var w = mark.writer();
                w.writeByte(2);
                w.writeByte(3);
                w.writeShort(m.zone.tilemap.id);
                w.writeByte(m.id);
                w.writeShort(x);
                w.writeShort(y);
                c.getService().sendMessage(mark);
            } catch (IOException e) {
                com.tea.util.Log.error("Boss mark", e);
            } finally { mark.cleanup(); }
        }
    }

    void tick(Mob m,long now) {
        int id,px,py;
        synchronized(this){
            if(complete || strikeAt==0 || now-strikeAt<0)return;
            id=target;px=x;py=y;strikeAt=0;
        }
        if(m.isDead || m.hp<=0 || m.isDisable || m.isIce || m.isWind || m.zone==null)return;
        Char c=m.zone.findCharById(id);
        if (!MapleJourney.player(c) || c.zone!=m.zone || c.isDead || c.hp<=0 || c.isInvisible())return;
        if (Math.abs(c.x-px)>=72 || Math.abs(c.y-py)>=48) {
            c.serverMessage("Đã né đòn của boss.");
            return;
        }
        // Apply the existing mitigation, evasion and survival rules for the additional strike.
        if(Math.abs(m.x-c.x)<=600 && Math.abs(m.y-c.y)<=600)m.attack(c,null);
    }

    void finish(Mob m,long now) {
        Map<Integer,Long> participants;
        int seconds;
        synchronized(this){
            if(complete || total==0)return;
            complete=true;strikeAt=0;
            seconds=(int)Math.max(1,(now-started)/1_000_000_000L);
            participants=new HashMap<>(dealt);dealt.clear();
        }
        for (Char c:m.zone.getChars()) {
            if(!MapleJourney.player(c)||c.zone!=m.zone)continue;
            long amount=participants.getOrDefault(c.id,0L);
            if(amount<=0)continue;
            int share=(int)(amount*1000L/total);
            int points=c.journey.boss(m.template.id,seconds,share,m.level>=90);
            String reward=share<50?"Cần 5% để ghi công":points>0?"+"+points+" điểm boss":"Đã tính điểm hôm nay";
            c.serverMessage(m.template.name+" · "+seconds+" giây · "+share/10+","+share%10+"% · "+reward);
        }
    }
}
