package com.tea.item;

import com.tea.convert.Converter;
import org.json.simple.JSONObject;
import org.json.simple.JSONValue;
import org.json.simple.JSONArray;

/** Standalone checks. Only uses in-memory equipment templates. */
public final class ForgeCheck {
    static void check(boolean b){if(!b)throw new AssertionError();}
    private static JSONObject saved(Item item) {
        return (JSONObject) JSONValue.parse(item.toJSONObject().toJSONString());
    }

    // The main server uses separate JSON readers for the bag and equipped slots.
    private static void checkStorage(Item item) {
        item.upgrade = 3;
        JSONObject legacy = saved(item);
        check(!legacy.containsKey("mapleForge"));
        check(new Item(legacy).forge == MapleForge.EMPTY);
        Converter converter = Converter.getInstance();
        check(new Equip(saved(converter.toEquip(item))).forge == MapleForge.EMPTY);

        var active = MapleForge.roll(item, 0);
        var pending = MapleForge.roll(item, active.grade());
        var state = new MapleForge.State(7, active, pending);
        item.forge = state;
        int base = item.options.size();
        Equip worn = new Equip(saved(converter.toEquip(converter.newItem(item))));
        check(worn.forge.equals(state) && worn.upgrade == 3);
        // A star bonus and three active lines apply once. Pending lines stay inactive.
        check(worn.getOptions().size() == base + 4);
        check(worn.getDisplayOptions().size() == base + 4);
        check(worn.options.size() == base);
        Item inBag = new Item(saved(converter.toItem(worn)));
        check(inBag.forge.equals(state) && inBag.upgrade == 3);
        check(inBag.getOptions().size() == base + 4);
    }

    public static void main(String[] args) throws Exception {
        for(int n=0;n<25;n++){
            int up=0,down=0;
            for(int r=0;r<1000;r++){
                int v=MapleForge.nextStar(n,r);
                check(v>=0&&v<=25&&Math.abs(n-v)<=1);
                if(v>n)up++;
                if(v<n)down++;
            }
            check(up==ForgeTables.SUCCESS[n] && down==ForgeTables.DOWN[n] && ForgeTables.STAR_COST[n]>0);
        }
        check(MapleForge.nextStar(25,0)==25);
        check(MapleForge.load(null)==MapleForge.EMPTY);
        ItemManager manager = ItemManager.getInstance();
        for (int id = 0; id <= 128; id++) {
            ItemOptionTemplate option = new ItemOptionTemplate();
            option.id = id;
            manager.add(option);
        }
        for(byte type=0;type<10;type++){
            ItemTemplate t=new ItemTemplate();
            t.id=type;t.type=type;t.level=10;
            manager.add(t);
            Item it=new Item(type);
            checkStorage(it);
            for(int grade=0;grade<=4;grade++){
                for(int i=0;i<1000;i++){
                    var a=MapleForge.roll(it,grade);
                    check(a.grade()>=Math.max(1,grade)&&a.grade()<=Math.min(4,grade+1));
                    for(int line=0;line<3;line++){
                        int rank=a.code(line)/10000;
                        check(rank==a.grade()||(line!=0&&rank==a.grade()-1));
                        boolean found=false;
                        for(int[] data:ForgeTables.OPTIONS[(rank-1)*2+(type==1?1:0)])if(data[0]==a.code(line))found=true;
                        check(found);
                    }
                    if(i%100==0){
                        var state=new MapleForge.State(i%26,a,MapleForge.roll(it,a.grade()));
                        JSONArray json=(JSONArray)JSONValue.parse(MapleForge.save(state).toJSONString());
                        check(MapleForge.load(json).equals(state));
                    }
                }
            }
        }
        System.out.println("PASS 25000 star outcomes, cap, 50000 potential rolls across 10 slots, 500 JSON round trips, 10 bag/equipment storage checks with pending choice");
    }
}
