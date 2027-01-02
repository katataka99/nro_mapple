package com.tea.model;

import com.tea.item.Item;
import com.tea.network.NoService;
import com.tea.network.Service;
import com.tea.task.Task;
import java.io.ByteArrayOutputStream;
import java.io.DataOutputStream;
import java.time.LocalDate;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;
import org.json.simple.JSONObject;
import org.json.simple.JSONValue;

public final class JourneyCheck {
    static void check(boolean value,String message) { if(!value)throw new AssertionError(message); }
    static int n(MapleJourney p,String k){return ((Number)p.save().get(k)).intValue();}
    static MapleJourney reload(MapleJourney p){return MapleJourney.load(JSONValue.parse(p.save().toJSONString()));}
    public static void main(String[] args){
        MapleJourney p=MapleJourney.load(null);
        for(int i=0;i<999;i++)p.hunt(i<15);
        check(p.score()==100,"Haste score");
        check(p.boss(115,32,49,false)==0,"too little damage");
        check(p.boss(115,32,50,false)==1 && p.boss(115,28,1000,false)==0,"daily boss credit");
        check(p.boss(201,25,900,true)==5 && n(p,"mileage")==6,"hard credit");
        for(int i=0;i<8;i++){p.clear(i,20+i);p.clear(i,50+i);p.clear(i,10+i);}
        p=reload(p);check(n(p,"totalClears")==24 && n(p,"kills")==999,"save");
        check(p.boss(201,6,500,true)==0,"relogin duplicate");
        var best=(org.json.simple.JSONArray)p.save().get("best");
        for(int i=0;i<8;i++)check(((Number)best.get(i)).intValue()==10+i,"best time");
        check(n(p,"totalBoss")==4 && n(p,"mileage")==6,"four qualifying kills, two paid templates");
        p.roll(LocalDate.now().plusDays(1));check(p.score()==0 && n(p,"mileage")==6 && n(p,"totalBoss")==4,"daily reset");
        check(((org.json.simple.JSONArray)p.save().get("credited")).isEmpty(),"daily IDs");
        JSONObject a=new JSONObject();a.put("v",1);a.put("day",LocalDate.of(2027,2,20).toEpochDay());a.put("checked",true);a.put("stamps",14);a.put("chapters",3);
        p=MapleJourney.load(a);p.roll(LocalDate.of(2027,2,21));check(n(p,"stamps")==14&&!Boolean.TRUE.equals(p.save().get("checked")),"day");p.roll(LocalDate.of(2027,3,1));check(n(p,"stamps")==0&&n(p,"chapters")==3,"month");
        a.put("v",3);check(MapleJourney.load(a).save().equals(a),"unknown schema");
        System.out.println("PASS Haste, boss reset and credits, 8 records, persistence, month boundary and future version");
    }
    public static void live(Char actor)throws Exception {
        main(new String[0]);
        Char c=new Char(87899){@Override public Service getService(){return NoService.getInstance();}};
        c.zone=actor.zone;c.level=8;c.numberCellBag=1;c.bag=new Item[1];c.bag[0]=new Item(194);c.taskId=2;c.taskMain=new Task((short)2,(byte)1,(short)7);
        for(int i=0;i<300;i++)c.journey.hunt(false);
        c.journey.claim(c,3,0);check(n(c.journey,"stamps")==0 && c.bag[0].id==194,"bag full");
        c.bag[0]=null;var pool=Executors.newFixedThreadPool(6);
        for(int i=0;i<30;i++)pool.submit(()->{c.journey.claim(c,3,0);c.journey.claim(c,2,1);c.journey.claim(c,4,0);});
        pool.shutdown();check(pool.awaitTermination(10,TimeUnit.SECONDS),"claim lock");check(n(c.journey,"stamps")==1 && c.bag[0].getQuantity()==5 && c.yen==2000,"duplicate claims");
        c.journey=reload(c.journey);c.journey.claim(c,3,1);c.journey.claim(c,2,1);c.journey.claim(c,4,0);check(n(c.journey,"stamps")==1 && c.yen==2000,"reload");
        c.yen=2_000_000_000L;c.journey.claim(c,2,2);check(n(c.journey,"claimed")==2,"wallet cap");
        check(c.taskId==2 && c.taskMain.index==1 && c.taskMain.count==7,"original task");
        for(int i=0;i<43;i++){
            c.taskId=(short)i;var t=Task.getTaskTemplate(i);check(t!=null,"template");
            for(int j=0;j<t.getSubNames().length;j++){
                c.taskMain=new Task((short)i,(byte)j,(short)0);
                c.journey.panel(c,new DataOutputStream(new ByteArrayOutputStream()),0,0);
                check(c.taskMain.index==j && c.taskMain.count==0,"guide wrote progress");
            }
        }
        c.taskMain=null;c.taskId=43;c.journey.panel(c,new DataOutputStream(new ByteArrayOutputStream()),0,0);
        System.out.println("PASS all 43 quest guides, completed story, full bag, wallet cap, 30 parallel claims");
    }
    public static void advance(Char c,int count){for(int i=0;i<count;i++)c.journey.hunt(i<15);}
}
