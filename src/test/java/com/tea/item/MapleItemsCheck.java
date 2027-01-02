package com.tea.item;
import com.tea.model.Char;
import com.tea.store.StoreManager;
import com.tea.convert.Converter;
import org.json.simple.JSONObject;
import org.json.simple.JSONValue;

/** Run live() only after the item and store tables have loaded. No player is mutated. */
public final class MapleItemsCheck {
    static void check(boolean b,String msg){if(!b)throw new AssertionError(msg);}
    public static void main(String[] args){
        int[][] expected={{50,150,300,2000,4000,5000},{100,300,800,2000,4050,5000}};
        for(int mana=0;mana<2;mana++)for(int lv=1;lv<=130;lv++){
            int idx=lv<10?0:lv<30?1:lv<50?2:lv<70?3:lv<90?4:5;
            int id=MapleItems.potionDrop(mana==1,lv);
            check(MapleItems.recovery(id,mana==1)==expected[mana][idx],"potion level "+lv);
            check(MapleItems.recovery(id,mana==0)==0,"wrong category");
        }
        check(MapleItems.restored(0,100,50)==50,"empty MP");
        check(MapleItems.restored(95,100,50)==100,"cap");
        check(MapleItems.restored(100,100,5000)==100,"full");
        check(MapleItems.restored(Integer.MAX_VALUE-5,Integer.MAX_VALUE,5000)==Integer.MAX_VALUE,"overflow");
        System.out.println("MAPLE POTIONS PASS levels=260");
    }
    public static String live(Char ignored){
        main(new String[0]);
        Char c=new Char(-100);c.equipment=new Equip[16];c.fashion=new Equip[16];c.haveOptions=new boolean[c.options.length];
        int pairs=0,rare=0;
        for(int lv=1;lv<=130;lv++)for(int job=0;job<=6;job++)for(int gender=0;gender<2;gender++){
            c.level=lv;c.classId=(byte)job;c.gender=(byte)gender;
            var it=MapleItems.equipmentDrop(c,lv);
            check(it!=null && MapleItems.gear(it.template) && it.template.level<=lv,"wrong tier");
            check(it.template.gender==2||it.template.gender==gender,"wrong gender");
            if(it.template.type==1)check(it.template.checkSys(job)||it.template.isStarterArm(),"weapon");
            check(!it.options.isEmpty(),"empty loot");
            if(it.forge.active()!=null){
                var saved=(JSONObject)JSONValue.parse(it.toJSONObject().toJSONString());
                var reload=Converter.getInstance().toEquip(new Item(saved));
                check(reload.forge.equals(it.forge)&&reload.forge.active().grade()==1,"potential save");rare++;
            }
            pairs++;
        }
        int catalogChecks=0;
        for(int level=90;level<=130;level++)for(int job=0;job<=6;job++)for(int gender=0;gender<2;gender++)for(int slot=0;slot<10;slot++){
            var t=MapleItems.fieldUpgrade(slot,level,gender,job);
            if(t==null){check(level<100,"missing late gear");continue;}
            var gearDrop=ItemFactory.getInstance().newItem9X(t.id);
            check(t.level<120 && t.level<=level && t.type==slot && (t.gender==gender||t.gender==2),"high level mismatch");
            check(!gearDrop.options.isEmpty() && (slot!=1 || t.checkSys(job)),"late gear stats "+t.id);
            catalogChecks++;
        }
        int gear=0;int[] count=new int[8];
        for(int i=0;i<=1463;i++){
            var t=ItemManager.getInstance().getItemTemplate(i);if(!MapleItems.gear(t))continue;
            count[MapleItems.tier(MapleData.SET_LEVELS,t.level)]|=1<<t.type;gear++;
        }
        for(int i=0;i<count.length;i++)check(Integer.bitCount(count[i])>=MapleData.BONUS[i][0][0],"unreachable set "+i);
        check(gear==305,"catalog count "+gear);
        c.equipment[1]=new Equip(194);c.fashion[0]=new Equip(1305);c.equipment[0]=new Equip(1305);
        check(MapleItems.applySets(c)==0 && c.options[10]==0,"fashion counted");
        c.equipment[8]=new Equip(195);c.equipment[6]=new Equip(197);c.equipment[4]=new Equip(199);
        check(MapleItems.applySets(c)==1 && c.options[10]==20 && c.options[5]==20 && c.options[128]==1 && c.options[73]==1,"four piece");
        c.equipment[8].expire=System.currentTimeMillis()-10000;java.util.Arrays.fill(c.options,0);MapleItems.applySets(c);
        check(c.options[73]==0,"expired slot");
        int offers=0;for(var row:StoreManager.getInstance().getListEquipmentWithLevelRange(1,127)){
            var it=Converter.getInstance().toItem(row,Converter.MAX_OPTION);check(MapleItems.gear(row.getTemplate()),"shop template");
            check(it.options.size()>=row.getMaxOptions().size(),"missing base stats");offers++;
        }
        return "PASS-gear="+gear+",sets=8,drops="+pairs+",rare="+rare+",offers="+offers+",field="+catalogChecks;
    }
}
