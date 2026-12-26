namespace W1
{
using System;
using System.Threading;

namespace Functions.Auto
{
    public class AutoNVHN : Auto
    {
        public static bool start;
        private static String[] textNpc;
        private static int countNv;
        private TaskOrder taskOder;
        public static object objTask;
        public static bool isTask;
        public static object objSleep;

        static AutoNVHN()
        {
            objTask = new object();
            objSleep = new object();

            init();
        }
        public static void init()
        {
            start = false;
            textNpc = new String[] { "Hôm nay con đã làm hết nhiệm vụ ta giao. Hãy quay lại vào ngày hôm sau.", "Đây là lần nhận nhiệm vụ thứ ", " trong ngày hôm nay. Mỗi ngày được nhận tối đa 20 lần con nhé." };
        }

        public static void checkText(String var0)
        {
            UnityEngine.Debug.LogError("Check text " + var0);

            // Kiểm tra chuỗi báo hết nhiệm vụ hàng ngày
            if (var0.Contains("hết nhiệm vụ") || var0.Contains("quay lại vào ngày hôm sau") || var0.Contains("quay lại vào ngày mai") || var0.Contains("tối đa 20 lần"))
            {
                if (var0.Contains("hết nhiệm vụ") || var0.Contains("quay lại vào ngày hôm sau") || var0.Contains("quay lại vào ngày mai"))
                {
                    countNv = 21;
                    Clock.CancelLock();
                    return;
                }
            }

            // Tìm vị trí bắt đầu của phần chuỗi số lần nhận nhiệm vụ
            int var1 = var0.IndexOf("nhiệm vụ thứ");
            if (var1 >= 0)
            {
                string numStr = "";
                for (int i = var1 + "nhiệm vụ thứ".Length; i < var0.Length; i++)
                {
                    if (char.IsDigit(var0[i]))
                    {
                        numStr += var0[i];
                    }
                    else if (numStr.Length > 0)
                    {
                        break;
                    }
                }
                if (numStr.Length > 0)
                {
                    try
                    {
                        countNv = int.Parse(numStr);
                        UnityEngine.Debug.LogError("Parsed countNv: " + countNv);
                        return;
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogError("Error parsing task count: " + e.Message);
                    }
                }
            }

            // Fallback: tìm kiếm bất kỳ số nào từ 1 đến 20 nếu có từ khóa "nhiệm vụ"
            if (var0.Contains("nhiệm vụ"))
            {
                string numStr = "";
                for (int i = 0; i < var0.Length; i++)
                {
                    if (char.IsDigit(var0[i]))
                    {
                        numStr += var0[i];
                        if (i + 1 >= var0.Length || !char.IsDigit(var0[i + 1]))
                        {
                            try
                            {
                                int val = int.Parse(numStr);
                                if (val > 0 && val <= 20)
                                {
                                    countNv = val;
                                    UnityEngine.Debug.LogError("Fallback parsed countNv: " + countNv);
                                    return;
                                }
                            }
                            catch {}
                            numStr = "";
                        }
                    }
                }
            }
        }


        public void update()
        {
            countNv = 0;
            this.taskOder = Char.FindTask(0);
            this.Update();
        }
        public void getTask()
        {
            this.taskOder = Char.FindTask(0);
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
        public override void Run()
        {
            if (Auto.isDie(Char.getMyChar()))
            {
                Hoisinh(isWait: true);
                Sleep(500);

            }
            else
            {
                //Actions.isThuLinh = false;
                //Actions.isTinhAnh = false;
                Default();
                Start();
            }
        }

        public void Start()
        {
            if (countNv <= 20)
            {
                if (TileMap.isTruong(TileMap.mapID))
                {
                    if (this.taskOder == null)
                    {
                        Handle.Paint("Nhận NV " + (countNv + 1) + "/20");
                        Pick(25, 1, 0);
                        Clock.Lock();
                        this.taskOder = Char.FindTask(0);
                        return;
                    }

                    if (this.taskOder.count >= this.taskOder.maxCount)
                    {
                        if (Char.checkBag() <= 0)
                        {
                            Handle.Paint("Hành trang đầy");
                            return;
                        }

                        Handle.Paint("Hoàn thành NV " + countNv + "/20");
                        Pick(25, 1, 2);
                        this.taskOder = null;
                        return;
                    }

                    Handle.Paint("Đi làm NV " + countNv + "/20");
                    Pick(25, 1, 3);
                    TileMap.LockMap();
                    this.Go(-1);
                    return;
                }
                else
                {
                    if (this.taskOder != null && this.taskOder.count >= this.taskOder.maxCount)
                    {
                        Handle.Paint("Tự sát về trường");
                        Handle.Die();
                        return;
                    }
                    else if (this.taskOder == null)
                    {
                        Handle.Paint("Di chuyển đến trường");
                        Handle.GoMap(1);
                        return;
                    }
                    else
                    {
                        if (TileMap.mapID == this.taskOder.mapId)
                        {
                            this.Attack(this.taskOder.killId, -1);

                            if (start)
                            {
                                string mobName = "Quái";
                                if (Mob.arrMobTemplate != null && this.taskOder.killId >= 0 && this.taskOder.killId < Mob.arrMobTemplate.Length && Mob.arrMobTemplate[this.taskOder.killId] != null)
                                {
                                    mobName = Mob.arrMobTemplate[this.taskOder.killId].name;
                                }
                                Handle.Paint("Nhiệm vụ " + countNv + "/20:" + this.taskOder.count + "/" + this.taskOder.maxCount + " " + mobName);
                                start = false;
                            }
                        }
                        else
                        {
                            Handle.Paint("Di chuyển đến map " + this.taskOder.mapId);
                            Handle.GoMap(this.taskOder.mapId);
                        }
                    }
                }
            }
            else
            {
                Handle.Paint("Hoàn thành!");
                Handle.Abort();
            }
        }

        public static void Sleep(int milisSeconds = 1000)
        {
            lock (objSleep)
            {
                Monitor.Wait(objSleep, milisSeconds);
            }
        }
        public override string ToString()
        {
            return "Auto Nhiệm vụ hằng ngày: " + countNv + "/20";
        }

    }
}

}