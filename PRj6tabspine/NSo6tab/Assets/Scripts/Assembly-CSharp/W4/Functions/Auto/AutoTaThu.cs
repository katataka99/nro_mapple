namespace W4
{
using System;
using System.Threading;

namespace Functions.Auto
{
    public class AutoTaThu : Auto
    {
        public TaskOrder taskOder;

        public void update()
        {
            this.taskOder = Char.FindTask(1);
            this.Update();
        }

        public override void Run()
        {
            if (Auto.isDie(Char.getMyChar()))
            {
                Hoisinh(isWait: true);
                Sleep(500);
            }
            else
            {
                Actions.PriorityBoss = true;
                Actions.isThuLinh = true;
                Actions.isTinhAnh = true;
                Default();
                Start();
            }
        }

        public void Pick(int npcId, int menuId, int optionId = 0)
        {
            Npc npc = Char.FindNpc(npcId);
            if (npc != null)
            {
                Char.Move(npc.cx, npc.cy);
                Service.gI().menu(-1, npcId, menuId, optionId);
            }
        }

        public void Start()
        {
            this.taskOder = Char.FindTask(1);
            if (this.taskOder == null)
            {
                if (!TileMap.isTruong(TileMap.mapID))
                {
                    Handle.Paint("Di chuyển đến trường nhận NV Tà thú");
                    Handle.GoMap(1);
                    return;
                }
                Handle.Paint("Nhận NV Tà thú");
                Pick(25, 2, 0);
                Clock.Lock();
                return;
            }

            if (this.taskOder.count >= this.taskOder.maxCount)
            {
                if (!TileMap.isTruong(TileMap.mapID))
                {
                    Handle.Paint("Tự sát về trả NV Tà thú");
                    Handle.Die();
                    return;
                }
                Handle.Paint("Hoàn thành NV Tà thú");
                Pick(25, 2, 2);
                Clock.Lock();
                return;
            }

            if (TileMap.mapID == this.taskOder.mapId)
            {
                this.Attack(this.taskOder.killId, -1);
                Handle.Paint("Auto Tà thú: " + this.taskOder.count + "/" + this.taskOder.maxCount);
            }
            else
            {
                Handle.Paint("Di chuyển đến map " + this.taskOder.mapId);
                Handle.GoMap(this.taskOder.mapId);
            }
        }

        public static void Sleep(int milisSeconds = 1000)
        {
            Handle.Sleep(milisSeconds);
        }

        public override string ToString()
        {
            if (taskOder != null)
            {
                return "Auto Tà Thú: " + taskOder.count + "/" + taskOder.maxCount;
            }
            return "Auto Tà Thú";
        }
    }
}

}