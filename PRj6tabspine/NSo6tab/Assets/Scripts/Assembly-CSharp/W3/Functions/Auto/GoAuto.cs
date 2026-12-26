namespace W3
{
using System;
using System.Threading;

namespace Functions.Auto
{
    public class GoAuto : Auto
    {
        public int targetMapID;
        public int targetZoneID;
        public int targetX;
        public int targetY;
        private int reachCount = 0;

        public GoAuto(int mapID, int zoneID, int x, int y)
        {
            this.targetMapID = mapID;
            this.targetZoneID = zoneID;
            this.targetX = x;
            this.targetY = y;
        }

        public override void Run()
        {
            try
            {
                Char me = Char.getMyChar();
                if (me == null || isDie(me)) return;

                // Step 1: Map Change
                if (TileMap.mapID != targetMapID)
                {
                    if (!TileMap.IsDangGoMap)
                    {
                        TileMap.GoMap(targetMapID);
                    }
                    reachCount = 0;
                    return;
                }

                // Step 2: Zone Change (if target zone is specified and mismatch)
                if (targetZoneID != -1 && TileMap.zoneID != targetZoneID)
                {
                    if (mSystem.currentTimeMillis() - Handle.timeChangeZone < 2000) return;

                    Npc npc = Char.FindNpc(13); // NPC "Khu vực"
                    if (npc != null)
                    {
                        if (Math.abs(me.cx - npc.cx) > 40 || Math.abs(me.cy - npc.cy) > 40)
                        {
                            Char.Move(npc.cx, npc.cy);
                        }
                        else
                        {
                            if (!GameScr.isPaintZone)
                            {
                                Service.gI().openUIZone();
                                Thread.Sleep(500);
                            }
                            else
                            {
                                Service.gI().requestChangeZone(targetZoneID, -1);
                                Handle.timeChangeZone = mSystem.currentTimeMillis();
                                Thread.Sleep(500);
                            }
                        }
                    }
                    else
                    {
                        // If no NPC found, try changing zone anyway (some maps might differ)
                        Service.gI().requestChangeZone(targetZoneID, -1);
                        Handle.timeChangeZone = mSystem.currentTimeMillis();
                        Thread.Sleep(500);
                    }
                    reachCount = 0;
                    return;
                }

                // Step 3: Positional Movement
                if (Math.abs(me.cx - targetX) > 10 || Math.abs(me.cy - targetY) > 15)
                {
                    Char.Move(targetX, targetY);
                    reachCount = 0;
                }
                else
                {
                    // Confirm reach after a few ticks
                    reachCount++;
                    if (reachCount > 5)
                    {
                        Handle.T = null; // Stop navigation
                        Handle.Paint("Đã tới: " + targetX + "," + targetY);
                    }
                }
            }
            catch (Exception ex)
            {
                Out.LogError("GoAuto Run Error: " + ex.Message);
            }
        }
    }
}

}