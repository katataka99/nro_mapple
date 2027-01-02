package com.tea.model;
import com.tea.task.Task;
import com.tea.map.MapManager;
import com.tea.map.TileMap;
import com.tea.map.zones.Zone;
import com.tea.server.Server;
import com.tea.server.Config;
import com.tea.item.*;
import com.tea.mob.*;
import com.tea.network.*;
import java.io.*;
import java.util.*;

/** These checks use normal task methods and a transient, never-registered character. */
public final class MapleQuestCheck {
    static void check(boolean value,String msg){if(!value)throw new AssertionError(msg);}
    public static void main(String[] args) throws Exception {
        check(MapleQuest.npc(50)&&!MapleQuest.npc(49)&&MapleQuest.npc(99)&&!MapleQuest.npc(100),"npc slots");
        check(MapleQuest.monster(262)&&MapleQuest.monster(269)&&!MapleQuest.monster(261)&&!MapleQuest.monster(270),"mob slots");
        check(MapleQuest.material(1464)&&!MapleQuest.material(1463)&&MapleQuest.material(1479)&&!MapleQuest.material(1480),"item slots");
        var field=MapleQuest.class.getDeclaredField("ROUTES");field.setAccessible(true);var routes=(Object[])field.get(null);
        int steps=0;for(int i=0;i<43;i++){
            var p=routes[i];var type=p.getClass();var list=(Object[])type.getDeclaredMethod("steps").invoke(p);
            check(list.length==MapleStory.page(i).steps(),"counts "+i);steps+=list.length;
            check(((Integer)type.getDeclaredMethod("tms").invoke(p))==MapleStory.page(i).source(),"source "+i);
        }
        check(steps==181,"step total");
        System.out.println("PASS 43 Explorer quests, 181 stages, slot boundaries");
    }
    public static void live(Char actor) throws Exception {
        main(new String[0]);
        var npcSlots=new HashSet<Integer>();var mobSlots=new HashSet<Integer>();
        var safe=Zone.class.getDeclaredMethod("onSafeFloor",int.class,int.class);safe.setAccessible(true);
        int visited=0, spawns=0, transitions=0, start=22;
        for(int i=0;i<200;i++){
            var map=MapManager.getInstance().find(i);if(map==null)continue;var tile=map.tilemap;
            for(var n:tile.npcs)if(MapleQuest.npc(n.template.npcTemplateId)){
                var zone=map.getZoneById(0);var live=zone.getNpc(n.template.npcTemplateId);
                check(live!=null&&live.cx==n.cx&&live.cy==n.cy&&(boolean)safe.invoke(zone,n.cx,n.cy),"npc floor "+i+" "+n.template.name);
                npcSlots.add(n.template.npcTemplateId);
            }
            for(var point:tile.monsterCoordinates)if(MapleQuest.monster(point.getId())){
                var z=map.getZoneById(0);check((boolean)safe.invoke(z,(int)point.getX(),(int)point.getY()),"mob floor "+i);
                check(z.getMonsters().stream().anyMatch(m->m.template.id==point.getId()&&m.x==point.getX()&&m.y==point.getY()),"missing mob "+point.getId()+" map "+i);
                mobSlots.add((int)point.getId());spawns++;
            }
        }
        check(npcSlots.size()==50&&mobSlots.size()==8&&spawns==11,"actor coverage "+npcSlots.size()+"/"+spawns);
        Char p=new Char(780123){@Override public Service getService(){return NoService.getInstance();}};
        p.language=actor.language;p.level=100;p.numberCellBag=6;p.bag=new Item[6];p.equipment=actor.equipment;p.mount=new Mount[5];p.zone=actor.zone;p.mapId=actor.mapId;
        for(short id=0;id<43;id++){
            p.taskId=id;p.initListCanEnterMap();var t=Task.getTaskTemplate(id);check(t!=null,"missing template");
            for(int i=-1;i<t.getCounts().length;i++){
                p.taskMain=i<0?null:new Task(id,(byte)i,(short)0);int map=p.getTaskMapId();if(map< -3)map+=256;int npc=p.getTaskNpcId();
                check(map>=0&&p.isCanEnterMap(map),"locked map "+map+" task "+id+"/"+i);
                if(start!=map) {
                    Set<Integer> seen=new HashSet<>();Deque<Integer> queue=new ArrayDeque<>();queue.add(start);seen.add(start);
                    while(!queue.isEmpty()){
                        int at=queue.removeFirst();
                        for(var gate:MapManager.getInstance().find(at).tilemap.waypoints){
                            int to=gate.next;if(to<0 || !p.isCanEnterMap(to) || !seen.add(to))continue;
                            queue.addLast(to);
                        }
                    }
                    check(seen.contains(map),"missing path "+start+" to "+map+" at "+id+"/"+i);transitions++;
                }
                start=map;
                var z=MapManager.getInstance().find(map).getZoneById(0);
                if(npc>=0)check(z.getNpc(npc)!=null,"target "+id+"/"+i);
                else check(i>=0&&mobSlots.contains((int)t.getMobs()[i][0]),"monster "+id+"/"+i);
                p.journey.panel(p,new DataOutputStream(new ByteArrayOutputStream()),0,0);
                if(i>=0){p.taskNext();p.updateTaskCount(1000);p.updateTaskLevelUp();check(p.taskMain.index==i&&p.taskMain.count==0,"legacy bypass");}
                visited++;
            }
        }
        p.taskId=2;p.taskMain=new Task((short)2,(byte)1,(short)7); MapleQuest.resume(p.taskMain,true);
        check(p.taskMain.template.getCounts()[1]==10&&p.taskMain.count==7&&Task.getTaskTemplate(2).getCounts()[1]==1,"isolated progress");
        p.zone=MapManager.getInstance().find(22).getZoneById(0);p.mapId=22;
        p.taskMain=null;p.taskId=10;p.level=9;var n=p.zone.getNpc(p.getTaskNpcId());p.setXY((short)n.cx,(short)n.cy);
        p.takingTask();check(p.taskMain==null,"level gate");p.level=10;p.takingTask();check(p.taskMain!=null,"level met");
        p.taskMain=null;p.taskId=3;n=p.zone.getNpc(p.getTaskNpcId());p.setXY((short)n.cx,(short)n.cy);
        for(int i=0;i<6;i++){p.bag[i]=new Item(195);p.bag[i].index=i;}
        p.takingTask();check(p.taskMain==null,"full bag");p.bag[1]=null;p.takingTask();check(p.taskMain!=null&&p.bag[1].id==1465,"reissue");
        check(MapleQuest.consumeQuestItem(p,p.bag[1])&&p.taskMain.index==1&&p.bag[1]==null,"apple");
        System.out.println("PASS reachable via open portals for "+transitions+" map changes");
        check(visited==224,"coverage");System.out.println("PASS 224 route targets, 50 NPCs, 11 spawns, legacy save, level gate, inventory, apple");
    }
}
