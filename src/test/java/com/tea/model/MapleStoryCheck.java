package com.tea.model;

import com.tea.constants.CMDMenu;
import com.tea.task.Task;
import com.tea.network.NoService;
import com.tea.network.Service;
import java.time.*;
import java.util.HashSet;
import java.util.concurrent.*;
import java.io.*;
import org.json.simple.JSONObject;
import org.json.simple.JSONValue;

public final class MapleStoryCheck {
    private static void check(boolean ok,String text){if(!ok)throw new AssertionError(text);}
    static MapleCalendar at(String time){return new MapleCalendar(Clock.fixed(Instant.parse(time+"Z"),ZoneOffset.UTC));}
    static MapleCalendar resume(MapleCalendar prior,String time){MapleCalendar n=at(time);n.restore(JSONValue.parse(prior.save().toJSONString()));return n;}
    static final MapleCalendar.Goal GOAL=new MapleCalendar.Goal(999,15,1,1,1,100);
    public static void main(String...args) throws Exception {
        int steps=0;var titles=new HashSet<String>();var chapters=new HashSet<String>();
        for(int i=0;i<43;i++){
            var p=MapleStory.page(i);check(p!=null && titles.add(p.title()) && !p.end().isEmpty() && p.story().length()>60,"story "+i);
            chapters.add(p.chapter());steps+=p.steps();
            check(!MapleStory.read(i,i).contains(p.end()) && MapleStory.read(i,i+1).contains(p.end()),"spoiler "+i);
            check(!MapleStory.read(i,i-1).contains(p.story())||i==0,"lock "+i);
        }
        check(steps==181&&chapters.size()==9&&MapleStory.page(43)==null&&MapleStory.unlocked(43)==42,"coverage");
        String[] answers={"ACBDDAC","BABBC","CACCB","ABCCB"};int questions=0;
        for(int i=0;i<answers.length;i++)for(int n=0;n<answers[i].length();n++){
            for(int a=0;a<4;a++)check(MapleStory.correct(i==0?1:7,i==0?0:(i-1)*5+1,n,CMDMenu.A+a)==(a==answers[i].charAt(n)-'A'),"quiz");
            questions++;
        }
        check(questions==22,"questions");
        int days=0,events=0;
        for(LocalDate d=LocalDate.of(2026,1,1);d.isBefore(LocalDate.of(2030,1,1));d=d.plusDays(1)){
            var t=d.atTime(MapleCalendar.OPEN);boolean scheduled=d.getDayOfWeek()!=DayOfWeek.SUNDAY;
            check(!MapleCalendar.entry(t.minusSeconds(1)) && MapleCalendar.entry(t)==scheduled && MapleCalendar.entry(t.plusSeconds(89))==scheduled && !MapleCalendar.entry(t.plusSeconds(90)),"registration "+d);
            check(!MapleCalendar.live(t.plusSeconds(112)) && MapleCalendar.live(t.plusSeconds(113))==scheduled && MapleCalendar.live(t.plusSeconds(712))==scheduled && !MapleCalendar.live(t.plusSeconds(713)),"round "+d);
            check(MapleCalendar.game(d)==(scheduled?d.getDayOfWeek().getValue()%2==0?2:1:0),"weekdays");days++;
        }
        for(var e:MapleCalendar.seasons(LocalDateTime.of(2027,1,1,0,0))){
            check(!e.contains(e.start().minusSeconds(1))&&e.contains(e.start())&&e.contains(e.end().minusSeconds(1))&&!e.contains(e.end()),"window "+e.id());events++;
        }
        check(events==7,"six repeating seasons with Campus across years");
        LocalDate anchor=LocalDate.of(2025,6,1);for(int n=0;n<100;n++)check(MapleCalendar.sunday(anchor.plusWeeks(n))==n%4+1,"Sunday rotation");
        check(MapleCalendar.starChance(4,500,anchor)==500&&MapleCalendar.starChance(5,500,anchor)==600&&MapleCalendar.starChance(5,950,anchor)==1000,"success");
        check(MapleCalendar.starPrice(1000,anchor.plusWeeks(2))==500&&MapleCalendar.parkBonus(400,anchor.plusWeeks(3))==1200,"Sunday rewards");
        check(MapleCalendar.orb(50,8,anchor.plusWeeks(1))==320&&MapleCalendar.orb(49,8,anchor)==0,"orb");
        for(int i=0;i<5;i++)check(MapleCalendar.line(31<<(5*i))&&MapleCalendar.line(0x108421<<i),"lines");
        check(MapleCalendar.line(0x1041041)&&MapleCalendar.line(0x111110)&&!MapleCalendar.line(15),"diagonal");
        System.out.println("PASS 43 story pages / 181 steps / 22 questions / "+days+" days / seasons / Sunday / Bingo");
    }
    public static void live(Char actor) throws Exception {
        main();
        Char c=new Char(80405){@Override public Service getService(){return NoService.getInstance();}};
        c.zone=actor.zone;c.level=8;c.language=actor.language;
        for(short i=0;i<43;i++){
            var t=Task.getTaskTemplate(i);var p=MapleStory.page(i);c.taskId=i;
            check(t.getName().equals(p.title())&&t.getDetail().contains(p.story())&&t.getCounts().length==p.steps(),"bound "+i);
            for(int j=0;j<p.steps();j++){
                c.taskMain=new Task(i,(byte)j,(short)0);
                for(int sub:new int[]{0,3,5,48,49})c.journey.panel(c,new DataOutputStream(new ByteArrayOutputStream()),0,sub);
                check(c.taskMain.index==j&&c.taskMain.count==0,"read-only");
            }
        }
        c.taskId=43;c.taskMain=null;
        var old=(JSONObject)JSONValue.parse("{\"v\":1,\"chapters\":17,\"mileage\":45,\"fujukaKeys\":1,\"best\":[7,9],\"totalBoss\":12}");
        var upgraded=MapleJourney.load(old);check(upgraded.save().get("mileage").toString().equals("45")&&upgraded.save().get("chapters").toString().equals("17"),"legacy record");
        c.journey.panel(c,new DataOutputStream(new ByteArrayOutputStream()),0,5);
        var season=at("2027-01-02T12:00:00");c.journey=new MapleJourney(season);c.journey.questDone();
        var pool=Executors.newFixedThreadPool(6);for(int i=0;i<30;i++)pool.submit(()->c.journey.claim(c,7,0));pool.shutdown();
        check(pool.awaitTermination(10,TimeUnit.SECONDS)&&c.yen==1500,"repeat claim");
        var stored=c.journey.save();var after=resume(season,"2027-01-02T21:00:00");after.play(c,GOAL,7,0);check(c.yen==1500,"after login");
        var next=resume(after,"2027-01-03T09:00:00");next.play(c,GOAL,7,0);check(c.yen==3000,"new day");
        c.yen=2000000000;var cap=at("2027-07-01T12:00:00");cap.play(c,GOAL,7,2);check(cap.agenda(GOAL,null).action()==7,"cap");c.yen=0;cap.play(c,GOAL,7,2);check(c.yen==2000,"retry");
        for(String date:new String[]{"2027-01-02","2027-01-04"}){
            var lobby=at(date+"T21:00:05");var panel=lobby.lobby();check(panel.action()==8,"entry");lobby.play(c,GOAL,8,panel.index());
            var running=resume(lobby,date+"T21:01:58");int attempts=0;
            for(;attempts<100;attempts++){
                var p=running.lobby();if(p.action()==12)break;
                check(p.action()==9||p.action()==13,"live");running.play(c,GOAL,p.action(),p.index());
                var changed=running.save();running.play(c,GOAL,p.action(),p.index());check(changed.equals(running.save()),"stale input");
            }
            var winner=resume(running,date+"T23:59:59");check(winner.lobby().action()==12,"winner");long pre=c.yen;
            int key=winner.lobby().index();winner.play(c,GOAL,12,key);winner.play(c,GOAL,12,key);check(c.yen==pre+3000,"paid twice");
        }
        System.out.println("PASS bound templates, all steps, save compatibility, concurrent claims, rejoin games, stale inputs, wallet cap");
    }
    public static void time(Char c,String iso) {
        var old=c.journey.save();var clock=at(iso);clock.restore(old.get("calendar"));c.journey=new MapleJourney(clock);c.journey.questDone();
    }
}
