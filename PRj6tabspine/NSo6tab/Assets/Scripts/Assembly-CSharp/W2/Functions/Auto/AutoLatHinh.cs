namespace W2
{
using System;
using System.Threading;
using Functions.Auto;

namespace Functions.Auto
{
    public class AutoLatHinh
    {
        public static long time = 100L;
        public static int lap;
        public static bool bat;

        public static void Start(int count)
        {
            lap = count;
            bat = true;
            new Thread(new ThreadStart(Run)) { IsBackground = true }.Start();
        }

        public static void Stop()
        {
            bat = false;
        }

        private static void Run()
        {
            try
            {
                if (TileMap.mapID != 72)
                {
                    Handle.Paint("Đứng ở Okaza để auto");
                    bat = false;
                    return;
                }

                Char.PickNpc(30, 0, 0);
                Handle.Sleep(500);

                int count = 0;
                do
                {
                    count++;
                    if (!bat) break;

                    Service.gI().selectCard();
                    GameCanvas.startWaitDlg();
                    Handle.Sleep((int)time);

                } while (count < lap);

                bat = false;
                GameCanvas.endDlg();
                Handle.Paint("Auto lật hình hoàn tất!");
            }
            catch (Exception)
            {
                bat = false;
                GameCanvas.endDlg();
            }
        }
    }
}

}
