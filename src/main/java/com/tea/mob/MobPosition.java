/*
 * To change this license header, choose License Headers in Project Properties.
 * To change this template file, choose Tools | Templates
 * and open the template in the editor.
 */
package com.tea.mob;

import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.Setter;

/**
 *
 * @author kitakeyos - Hoàng Hữu Dũng
 */
@Getter
@Setter
@AllArgsConstructor
@Builder
public class MobPosition {

    private short id;
    private short x;
    private short y;
    private boolean isBeast;
    private short rx0;
    private short rx1;
    private int mobTime;
    private boolean tmsElite;

    // WZ zero means no explicit interval. Keep the local policy in that case.
    // This import never converts negative, hidden or scripted entries into timers.
    public void readMobTime(Object raw) {
        if (raw instanceof Long value && value > 0 && value <= 86400) {
            mobTime = value.intValue();
        }
    }

    public MobPosition(short id, short x, short y, boolean isBeast, short rx0, short rx1) {
        this(id, x, y, isBeast, rx0, rx1, 0, false);
    }

    public MobPosition(short id, short x, short y, boolean isBeast) {
        this(id, x, y, isBeast, (short) 0, (short) 0);
    }

}
