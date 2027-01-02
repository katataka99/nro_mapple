/*
 * To change this license header, choose License Headers in Project Properties.
 * To change this template file, choose Tools | Templates
 * and open the template in the editor.
 */
package com.tea.map.zones;

import com.tea.map.Map;
import com.tea.map.world.CandyBattlefield;
import com.tea.map.world.World;
import com.tea.model.Char;
import com.tea.util.NinjaUtils;
import lombok.Setter;

/**
 *
 * @author kitakeyos - Hoàng Hữu Dũng
 */
public class WaitingRoom extends Zone {

    @Setter
    private World world;
    private boolean waitToClose;

    public WaitingRoom(Map map, World world) {
        super(0, map.tilemap, map);
        setWorld(world);
    }

    public void join(Char p) {
        Zone preZone = p.zone;
        p.addMemberForWorld(preZone, this);
        super.join(p);

    }

    public void out(Char p) {
        super.out(p);
        if (!((CandyBattlefield) world).isOpened() && getNumberChar() == 0 && !waitToClose) {
            waitToClose = true;
            NinjaUtils.setTimeout(() -> {
                waitToClose = false;
                if (!((CandyBattlefield) world).isOpened() && getNumberChar() == 0) {
                    world.close();
                }
            }, 300000);
        }
    }

    @Override
    public void update() {
        if (!world.isClosed()) {
            CandyBattlefield match = (CandyBattlefield) world;
            if (!match.isOpened() && match.getMaxPlayer() > 0 && match.getNumberPlayer() >= match.getMaxPlayer()) {
                match.open();
                Zone white = match.find(com.tea.constants.MapName.KEO_TRANG);
                Zone black = match.find(com.tea.constants.MapName.KEO_DEN);
                int index = 0;
                for (Char member : match.getMembers()) {
                    if (member.zone != this || member.isNhanBan) continue;
                    boolean first = index++ % 2 == 0;
                    member.outZone();
                    member.setXY((short) (first ? 1560 : 300), (short) (first ? 552 : 720));
                    (first ? white : black).join(member);
                }
                match.removeZone(this);
                close();
                return;
            }
        }
        super.update();
    }

}
