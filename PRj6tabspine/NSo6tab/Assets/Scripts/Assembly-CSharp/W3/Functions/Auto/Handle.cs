namespace W3
{
using System;
using System.IO;

using System.Text;
using System.Threading;

using UnityEngine;

namespace Functions.Auto
{
    public class Handle
    {
        private static readonly object paintLock = new object();
        private static System.Collections.Generic.Queue<string> paintQueue = new System.Collections.Generic.Queue<string>();

        public static int dem;

        public static int count;

        public static Thread GetThread;

        public static ThreadStart GetthreadStart;

        public static Auto T;

        public static bool DkChay;

        public static TanSat tanSat;
        public static long timeAutouse;
        public static long w;

        public static MyVector s;

        public static long timeChangeZone;

        public static int demTask;

        public static AutoTask autoTask;
        public static AutoNVHN autoNVHN;
        public static AutoTaThu autoTaThu;

        public static Buff buff;

        public static int ccc;

        public static int CharIDSave;

        public static bool isHackGiay = true;

        public static int HackGiay = 8;

        public static int attackSpeedDelay = -1;

        public static MyVector vCharInMap;

        public static MyVector vItemMap;

        public static bool FirstZone;

        public static bool bagshort;

        public static int test;

        public static MyVector Item;

        public static long timeDo;

        public static bool acUse;
        public static bool isAutoSellItem
        {
            get { return GameScr.isAutoSellItem; }
            set { GameScr.isAutoSellItem = value; }
        }
        public static long lastimeAutoDel = 0;

        public static int SpNextMap;
        public static short[] arrItemDell = new short[120];

        public static int NextMinMaxInt => new System.Random().Next(int.MinValue, int.MaxValue);

        public static void Sleep(int milisSeconds)
        {
            try
            {
                Thread.Sleep(milisSeconds);
            }
            catch (ArgumentOutOfRangeException)
            {
            }
        }

        public static bool ChatMod(string text)
        {
            int num = 0;
            if (text.Equals("lg"))
            {
                MainFuctions.showLogo = !MainFuctions.showLogo;
                return true;
            }
            if (text.Equals("ktg"))
            {
                MainFuctions.showktg = !MainFuctions.showktg;
                return true;
            }
            if (text.Equals("as10"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(-1, true, num);
                return true;
            }
            if (text.Equals("as20"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(0, false, num);
                return true;
            }
            if (text.Equals("ld"))
            {
                isAutoSellItem = !isAutoSellItem;
                Paint("Lọc đồ: " + (isAutoSellItem ? "Bật" : "Tắt"));
                return true;
            }
            if (text.Equals("as20k"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(1, false, num);
                return true;
            }
            if (text.Equals("as20t"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(2, false, num);
                return true;
            }
            if (text.Equals("as20u"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(3, false, num);
                return true;
            }
            if (text.Equals("as20c"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(4, false, num);
                return true;
            }
            if (text.Equals("as20d"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(5, false, num);
                return true;
            }
            if (text.Equals("as20q"))
            {
                if (num == 0)
                {
                    num = -1;
                }
                Paint("Auto nhiệm vụ");
                AT(6, false, num);
                return true;
            }

            StringBuilder stringBuilder = new StringBuilder();
            StringBuilder stringBuilder2 = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c;
                if (((c = text[i]) >= '0' && c <= '9') || c == ' ')
                {
                    for (; i < text.Length; i++)
                    {
                        char c2;
                        if ((c2 = text[i]) < '0')
                        {
                            break;
                        }
                        if (c2 > '9')
                        {
                            break;
                        }
                        stringBuilder2.Append(c2);
                    }
                    break;
                }
                stringBuilder.Append(c);
            }
            text = stringBuilder.ToString().ToLower();
            Debug.Log(text);
            if (stringBuilder2.Length > 0)
            {
                try
                {
                    num = int.Parse(stringBuilder2.ToString());
                }
                catch (Exception)
                {
                }
            }
            bool hasNum = stringBuilder2.Length > 0;
            if (text.Equals("tda"))
            {
                if (!hasNum)
                {
                    if (attackSpeedDelay == -1)
                    {
                        attackSpeedDelay = 0;
                        Paint("Bật hack tốc đánh (0ms)");
                    }
                    else
                    {
                        attackSpeedDelay = -1;
                        Paint("Tắt hack tốc đánh");
                    }
                }
                else
                {
                    if (num < 0)
                    {
                        attackSpeedDelay = -1;
                        Paint("Tắt hack tốc đánh");
                    }
                    else
                    {
                        attackSpeedDelay = num;
                        Paint("Bật hack tốc đánh (" + num + "ms)");
                    }
                }
                return true;
            }
            if (text.Equals("atl"))
            {
                if (!hasNum)
                {
                    if (Char.isAutoTinhLuyen)
                    {
                        Char.isAutoTinhLuyen = false;
                        Paint("Tắt tự động tinh luyện");
                    }
                    else
                    {
                        Paint("Vui lòng nhập: atl [vị trí hành trang từ 0] để tinh luyện");
                    }
                }
                else
                {
                    if (num >= 0 && num < Char.getMyChar().arrItemBag.Length)
                    {
                        Item item = Char.getMyChar().arrItemBag[num];
                        if (item != null && (item.isTypeBody() || item.isTypeMounts()))
                        {
                            Char.isAutoTinhLuyen = true;
                            Char.indexAutoTinhLuyen = num;
                            Char.autoTinhLuyenTemplateId = item.template.id;
                            Paint("Bắt đầu tự động tinh luyện " + item.template.name);
                        }
                        else
                        {
                            Paint("Vật phẩm ở ô " + num + " không phải là trang bị!");
                        }
                    }
                    else
                    {
                        Paint("Vị trí hành trang " + num + " không hợp lệ!");
                    }
                }
                return true;
            }
            if (text.Equals("u"))
            {
                if (num == 0)
                {
                    num = 50;
                }
                Paint("Khinh kông " + num);
                Char.Move(Char.getMyChar().cx, Char.getMyChar().cy - num);
                return true;
            }
            if (text.Equals("d"))
            {
                if (num == 0)
                {
                    num = 50;
                }
                Paint("Độn thổ " + num);
                Char.Move(Char.getMyChar().cx, Char.getMyChar().cy + num);
                return true;
            }
            if (text.Equals("r"))
            {
                if (num == 0)
                {
                    num = 50;
                }
                Paint("Dịch phải " + num);
                Char.Move(Char.getMyChar().cx + num, Char.getMyChar().cy);
                return true;
            }
            if (text.Equals("l"))
            {
                if (num == 0)
                {
                    num = 50;
                }
                Paint("Dịch trái " + num);
                Char.Move(Char.getMyChar().cx - num, Char.getMyChar().cy);
                return true;
            }
            if (text.Equals("g"))
            {
                new Thread((ThreadStart)delegate
                {
                    Char myChar = Char.getMyChar();
                    if (myChar.charFocus != null)
                    {
                        Paint("MoveTo " + myChar.charFocus.cName);
                        Char.Move(myChar.charFocus.cx, myChar.charFocus.cy);
                    }
                    else if (myChar.npcFocus != null)
                    {
                        Paint("MoveTo " + myChar.npcFocus.template.name);
                        Char.Move(myChar.npcFocus.cx, myChar.npcFocus.cy);
                    }
                    else if (myChar.mobFocus != null)
                    {
                        Paint("MoveTo " + myChar.mobFocus.getTemplate().name);
                        Char.Move(myChar.mobFocus.xFirst, myChar.mobFocus.yFirst);
                    }
                    else if (myChar.itemFocus != null)
                    {
                        Paint("MoveTo " + myChar.itemFocus.template.name);
                        Char.Move(myChar.itemFocus.x, myChar.itemFocus.y);
                    }
                }) { IsBackground = true }.Start();
                return true;
            }
            if (text.Contains("npc"))
            {
                Paint("Act NPC: " + num);
                Npc npc = Char.FindNpc(num);
                if (Math.abs(Char.getMyChar().cx - npc.cx) > 22 || Math.abs(Char.getMyChar().cy - npc.cy) > 22)
                {
                    Char.Move(npc.cx, npc.cy);
                }
                return true;
            }
            if (text.Equals("gm"))
            {
                Paint("Đến map: " + TileMap.mapNames[num]);
                GoMap(num);
                return true;
            }
            if (text.Equals("nm"))
            {
                Paint("Next map: " + num);
                NextMap(num);
                return true;
            }
            if (text.Equals("hs"))
            {
                Paint("Next to Hirosaki");
                GoMap(1);
                return true;
            }
            if (text.Equals("hr"))
            {
                Paint("Next to Harunna");
                GoMap(27);
                return true;
            }
            if (text.Equals("oz"))
            {
                Paint("Next to Oozaka");
                GoMap(72);
                return true;
            }
            if (text.Equals("kj"))
            {
                Paint("Next to Kojin");
                GoMap(10);
                return true;
            }
            if (text.Equals("sz"))
            {
                Paint("Next to Sanzu");
                GoMap(17);
                return true;
            }
            if (text.Equals("tn"))
            {
                Paint("Next to Tone");
                GoMap(22);
                return true;
            }
            if (text.Equals("lc"))
            {
                Paint("Next to Chài");
                GoMap(32);
                return true;
            }
            if (text.Equals("ck"))
            {
                Paint("Next to Chakumi");
                GoMap(38);
                return true;
            }
            if (text.Equals("eg"))
            {
                Paint("Next to Echigo");
                GoMap(43);
                return true;
            }
            if (text.Equals("os"))
            {
                Paint("Next to Oshin");
                GoMap(48);
                return true;
            }
            if (text.Equals("ts"))
            {
                if (Mob.MobContain(num))
                {
                    Paint("Tàn sát: " + Mob.MobName(num));
                    TS(num);
                }
                else
                {
                    Paint("Tàn sát: all");
                    TS(-1);
                }
                return true;
            }
            if (text.Equals("die"))
            {
                Paint("Tự sát");
                Die();
                return true;
            }
            if (text.Equals("e") || text.Equals("pe"))
            {
                Paint("End Auto");
                Abort();
                return true;
            }

            if (text.Equals("bux"))
            {
                if (GameScr.vParty.size() > 0 && Char.getMyChar().nClass.classId == 6 && Char.getMyChar() != ((Party)GameScr.vParty.firstElement()).c)
                {
                    Paint("chỉ buff xa");
                    BHSX(isHsx: false);
                }
                return true;
            }
            if (text.Equals("hsx"))
            {
                if (GameScr.vParty.size() > 0 && Char.getMyChar().nClass.classId == 6 && Char.getMyChar() != ((Party)GameScr.vParty.firstElement()).c)
                {
                    Paint("chỉ hsx xa");
                    BHSX(isHsx: true, isBuff: false);
                }
                return true;
            }
            if (text.Equals("buff"))
            {
                if (GameScr.vParty.size() > 0 && Char.getMyChar().nClass.classId == 6 && Char.getMyChar() != ((Party)GameScr.vParty.firstElement()).c)
                {
                    Paint("Buff hsx team");
                    BHSX();
                }
                return true;
            }
            if (text.Equals("mnv"))
            {
                Paint("Đến map nhiệm vụ");
                GoMap(GameScr.gI().getTaskMapId());
                return true;
            }
            if (text.Equals("mnvp"))
            {
                Paint("Đến map nhiệm vụ hằng ngày");
                GoMap(Char.FindTask(0).mapId);
                return true;
            }
            if (text.Equals("mnvtt"))
            {
                Paint("Đến map nhiệm vụ tà thú");
                GoMap(Char.FindTask(1).mapId);
                return true;
            }
            if (text.Equals("s"))
            {
                Paint("Fake tốc độ chạy: " + num);
                isHackGiay = true;
                HackGiay = num;
                return true;
            }

            if (text.Equals("rs"))
            {
                Paint("Reset tốc chạy");
                isHackGiay = false;
                return true;
            }
            if (text.Contains("nv"))
            {
                GameScr.nhanvat = !GameScr.nhanvat;
                Paint("Hiển thị nhận vật trong map: " + (GameScr.nhanvat ? "Bật" : "Tắt"));
                return true;
            }
            if (text.Contains("ltd"))
            {
                autoTask.Pick(5, 1);
                return true;
            }
            if (text.Contains("ak"))
            {
                GameScr.isTudanh = !GameScr.isTudanh;
                Paint("Tự Đánh: " + (GameScr.isTudanh ? "Bật" : "Tắt"));
                return true;
            }

            if (text.Equals("tdm"))
            {
                if (num <= 0)
                {
                    Paint("Nên đặt tốc độ NextMap từ 1 đến 5000ms");
                }
                else
                {
                    Paint("Tốc độ NextMap: " + num + "ms");
                    SpNextMap = num;
                }
                return true;
            }


            if (text.Contains("xdh"))
            {
                GameCanvas.lowGraphic = !GameCanvas.lowGraphic;
                Paint("Xóa địa hình: " + (GameCanvas.lowGraphic ? "Bật" : "Tắt"));
                return true;
            }
            if (text.Contains("k"))
            {
                Paint("Chuyển khu: " + num);
                Npc npc2 = Char.FindNpc(13);
                if (Math.abs(Char.getMyChar().cx - npc2.cx) > 22 || Math.abs(Char.getMyChar().cy - npc2.cy) > 22)
                {
                    Char.Move(npc2.cx, npc2.cy);
                }
                Service.gI().requestChangeZone(num, -1);
                return true;
            }
            if (text.Contains("cnhat"))
            {
                GameScr.HutVatPham = !GameScr.HutVatPham;
                Paint(GameScr.HutVatPham ? "Bật hút VP" : "Bật nhặt xa");
                return true;
            }
        
            return false;
        }

        public static void Paint(string text)
        {
            if (System.Threading.Thread.CurrentThread.Name != "Main")
            {
                lock (paintLock)
                {
                    paintQueue.Enqueue(text);
                }
            }
            else
            {
                ChatPopup.addChatPopupMultiLine("[Auto] " + text, 1000, Char.getMyChar());
            }
        }

        public static void addItemDell(short var0)
        {
            int var1;
            for (var1 = 0; var1 < arrItemDell.Length; ++var1)
            {
                if (arrItemDell[var1] == var0)
                {
                    return;
                }
            }

            var1 = -1;

            for (int var2 = 0; var2 < arrItemDell.Length; ++var2)
            {
                if (arrItemDell[var2] < 0)
                {
                    var1 = var2;
                    break;
                }
            }

            if (var1 == -1)
            {
                var1 = arrItemDell.Length;
                short[] var4 = new short[arrItemDell.Length + 10];
                Array.Copy(arrItemDell, 0, var4, 0, arrItemDell.Length);

                for (int var3 = arrItemDell.Length; var3 < var4.Length; ++var3)
                {
                    var4[var3] = -1;
                }

                arrItemDell = var4;
            }

            arrItemDell[var1] = var0;
        }


        public static void removeItemDell(short var0)
        {
            for (int var1 = 0; var1 < arrItemDell.Length; ++var1)
            {
                if (arrItemDell[var1] == var0)
                {
                    arrItemDell[var1] = -1;
                }
            }

        }

        public static void sortItemDel()
        {
            for (int var0 = 0; var0 < arrItemDell.Length; ++var0)
            {
                if (arrItemDell[var0] > 0)
                {
                    for (int var1 = 0; var1 <= var0; ++var1)
                    {
                        if (arrItemDell[var1] == -1)
                        {
                            arrItemDell[var1] = arrItemDell[var0];
                            arrItemDell[var0] = -1;
                            break;
                        }
                    }
                }
            }

        }
        public static void GoMap(int mapID)
        {
            new Thread((ThreadStart)delegate
            {
                try
                {
                    TileMap.GoMap(mapID);
                }
                catch (Exception value)
                {
                    Console.WriteLine(value);
                }
                if (Session_ME.connecting)
                {
                    GameScr.gI().switchToMe();
                }
                GameCanvas.isLoading = false;
                }) { IsBackground = true }.Start();
        }

    
        public static void Fixed()
        {
            dem = new System.Random().Next(0, 7);
            if (Auto.isDie(Char.getMyChar()) && (TileMap.IsDangGoMap || TileMap.MapMod != TileMap.mapID))
            {
                TileMap.HuyLockMap();
            }

            string msg = null;
            lock (paintLock)
            {
                if (paintQueue.Count > 0)
                {
                    msg = paintQueue.Dequeue();
                }
            }
            if (msg != null)
            {
                ChatPopup.addChatPopupMultiLine("[Auto] " + msg, 1000, Char.getMyChar());
            }
        }

        
        static Handle()
        {
            Item = new MyVector();
            SpNextMap = 200;
            test = 23123213;
            buff = new Buff();
            autoTask = new AutoTask();
            autoNVHN = new AutoNVHN();
            autoTaThu = new AutoTaThu();
            tanSat = new TanSat();
            s = new MyVector();
            for (int i = 0; i < arrItemDell.Length; ++i)
            {
                arrItemDell[i] = -1;
            }
        }

        public static void NextMap(int way)
        {
            new Thread((ThreadStart)delegate
            {
                GameCanvas.startWaitDlgWithoutCancel();
                try
                {
                    TileMap.NextMap(way);
                }
                catch (Exception value)
                {
                    Console.WriteLine(value);
                }
                if (Session_ME.connecting)
                {
                    GameScr.gI().switchToMe();
                }
                GameCanvas.endDlg();
                GameCanvas.isLoading = false;
                }) { IsBackground = true }.Start();
        }
        public static bool delItem(Item var0)
        {
            if (T is AutoTask)
            {
                return false;
            }
            else if (var0 == null)
            {
                return false;
            }
            else if (var0.upgrade > 0)
            {
                var0.v = true;
                return false;
            }
            else
            {
                for (int var1 = 0; var1 < arrItemDell.Length; ++var1)
                {
                    if (arrItemDell[var1] > 0 && var0.template.id == arrItemDell[var1])
                    {
                        return true;
                    }
                }
                if (!var0.v && mSystem.currentTimeMillis() - var0.u >= 5000L)
                {
                    if (var0.template.type == 26 && var0.template.id < 11)
                    {
                        return true;
                    }
                    else
                    {
                        if (var0.template.type < 10 || var0.template.type >= 29 && var0.template.type <= 32)
                        {
                            if (var0.template.type < 10)
                            {
                                if (var0.template.level < 50)
                                {
                                    return true;
                                }

                                return false;
                            }

                            if (!var0.s && mSystem.currentTimeMillis() - var0.t > 5000L)
                            {
                                var0.t = mSystem.currentTimeMillis();
                                Service.gI().requestItemInfo(var0.typeUI, var0.indexUI);
                                if (!var0.s)
                                {
                                    return false;
                                }
                            }

                            if (var0.checkOption(85))
                            {
                                var0.v = true;
                                return false;
                            }

                            if (var0.template.type >= 29 && var0.template.type <= 32)
                            {
                                if (var0.saleCoinLock != 0)
                                {
                                    var0.v = true;
                                    return false;
                                }

                                return true;
                            }

                            if (var0.saleCoinLock >= 0)
                            {
                                return true;
                            }

                            bool var5;
                            if (var0.checkOption(2))
                            {
                                var5 = true;
                            }
                            else
                            {
                                var5 = false;
                            }


                            if (!var5)
                            {
                                return true;
                            }

                            if (var0.template.type == 1)
                            {
                                if (var0.checkOption(0) && var0.checkOption(1))
                                {
                                    if (!var0.checkOption(8) && !var0.checkOption(9))
                                    {
                                        return true;
                                    }

                                    if (!var0.checkOption(10))
                                    {
                                        return true;
                                    }

                                    var0.v = true;
                                    return false;
                                }

                                return true;
                            }

                            if (!var0.checkOption(6) || !var0.checkOption(7))
                            {
                                return true;
                            }

                            if (var0.countOptions(0) < 2)
                            {
                                return true;
                            }

                            if (var0.template.type == 8 && !var0.checkOption(16))
                            {
                                return true;
                            }
                        }

                        var0.v = true;
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }
        }
        private static bool check_del(Item item)
        {
            if (item == null)
            {
                return false;
            }
            else
            {
                for (int i = 0; i < arrItemDell.Length; ++i)
                {
                    if (arrItemDell[i] > 0 && item.template.id == arrItemDell[i] && !item.isdontSale())
                    {
                        return true;
                    }
                }
                if (UpSettings.ItemAutoSell.contains((int)item.template.id) && !item.isdontSale())
                {
                    return true;
                }

                return false;
            }
        }

        private static void autoDell()
        {
            Char myChar = Char.getMyChar();
            try
            {
                if (isAutoSellItem && ((T != null && !(T is AutoTask)) || GameScr.isTudanh))
                {

                    for (int i = 0; i < myChar.arrItemBag.Length; ++i)
                    {
                        Item var20 = myChar.arrItemBag[i];
                        if (check_del(var20))
                        {
                            Service.gI().saleItem2(var20.indexUI, 1);
                            Thread.Sleep(250);
                        }
                    }
                }
            }
            catch (Exception var4)
            {
                Out.LogError(var4.Message);
            }
        }

        private static void autoDrop()
        {
            Char myChar = Char.getMyChar();
            try
            {
                if (GameScr.isAutoDropItem)
                {
                    for (int i = 0; i < myChar.arrItemBag.Length; ++i)
                    {
                        Item item = myChar.arrItemBag[i];
                        if (item != null && UpSettings.ItemAutoDrop.contains((int)item.template.id))
                        {
                            Service.gI().throwItem(item.indexUI);
                            Thread.Sleep(250);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Out.LogError(ex.Message);
            }
        }

        public static void Run()
        {
            try
            {
                while (DkChay)
                {
                    long num = mSystem.currentTimeMillis();
                    try
                    {
                        Char var3 = Char.getMyChar();
                        if (T != null)
                        {
                            T.Run();
                        }
                        autoDell();
                        autoDrop();
                        if (mSystem.currentTimeMillis() - GameScr.lastimeAutouse > 2000)
                        {
                            int var9;
                            int var7;
                            int var5;
                            Effect var10;
                            for (var9 = 0; var9 < GameScr.ItemAutoUse.size(); ++var9)
                            {
                                var7 = (int)GameScr.ItemAutoUse.elementAt(var9);
                                ItemTemplate var27 = ItemTemplates.get((short)(var7));
                                if (Char.checkItem(var7))
                                {
                                    bool effectExists = false;
                                    for (var5 = 0; var5 < var3.vEff.size(); ++var5)
                                    {
                                        if ((var10 = (Effect)var3.vEff.elementAt(var5)) != null && var10.template.iconId == var27.iconID)
                                        {
                                            effectExists = true;
                                            break;
                                        }
                                    }

                                    if (!effectExists && (var5 = Char.checkIndexBag(var7)) >= 0)
                                    {
                                        Service.gI().useItem(var5);
                                        continue;
                                    }
                                }
                                else
                                {
                                    GameScr.ItemAutoUse.removeElementAt(var9);
                                    --var9;
                                }
                            }

                            GameScr.lastimeAutouse = mSystem.currentTimeMillis();
                        }
                    }
                    catch (Exception)
                    {
                    }
                    long num2 = mSystem.currentTimeMillis() - num;
                    if (mSystem.currentTimeMillis() - num < 100)
                    {
                        Thread.Sleep((int)(100 - num2));
                    }
                    else
                    {
                        Thread.Sleep(0);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        public static void SwitchToMe()
        {
            if (!DkChay)
            {
                DkChay = true;
                GetthreadStart = Run;
                GetThread = new Thread(GetthreadStart) { IsBackground = true };
                GetThread.Start();
            }
            CharIDSave = Char.getMyChar().charID;

        }

        public static void Abort()
        {
            if (T != null)
            {
                T = null;
            }
            if (GetThread != null)
            {
                GetThread.Abort();
                GetThread = null;
                if (GetthreadStart != null)
                {
                    GetthreadStart = null;
                }
            }
            GetthreadStart = Run;
            GetThread = new Thread(GetthreadStart) { IsBackground = true };
            GetThread.Start();
        }

        public static void Shutdown()
        {
            DkChay = false;
            T = null;
        }

        public static void Stop()
        {
            Auto t = T;
            DkChay = false;
            if (T != null)
            {
                T = null;
            }
            if (GetThread != null)
            {
                GetThread.Abort();
                GetThread = null;
                if (GetthreadStart != null)
                {
                    GetthreadStart = null;
                }
            }
            if (GetThread != null)
            {
                GetThread.Abort();
                GetThread = null;
                if (GetthreadStart != null)
                {
                    GetthreadStart = null;
                }
            }
            T = t;

        }

        public static void S(Auto auto)
        {
            auto.T = T;
            T = auto;
        }

        public static bool boolItemBagId(int paramInt)
        {
            Item[] arrItemBag = Char.getMyChar().arrItemBag;
            for (int i = 0; i < arrItemBag.Length; i++)
            {
                if (arrItemBag[i] != null && arrItemBag[i].template.id == paramInt)
                {
                    return true;
                }
            }
            return false;
        }

        public static void Die()
        {
            Npc npc = Char.FindNpc(13);
            if (TileMap.mapID == 20)
            {
                Char.Move(TileMap.pxw, TileMap.pxh);
            }
            else if (npc == null)
            {
                if (!boolItemBagId(37) && !boolItemBagId(35))
                {
                    Char.Move(Char.getMyChar().cx, YDirt(Char.getMyChar().cx, Char.getMyChar().cy));
                    Service.gI().openUIZone();
                }
                else
                {
                    Char.Move(TileMap.pxw, TileMap.pxh);
                }
            }
            else if (Math.abs(npc.cx - Char.getMyChar().cx) <= 200 && Math.abs(npc.cy - Char.getMyChar().cy) <= 200)
            {
                if (!boolItemBagId(37) && !boolItemBagId(35))
                {
                    if (npc.cx < Char.getMyChar().cx)
                    {
                        Char.Move((Char.getMyChar().cx + 200 >= TileMap.pxw) ? (Char.getMyChar().cx - 200 - Math.abs(Char.getMyChar().cx - npc.cx)) : (Char.getMyChar().cx + 200), YDirt(Char.getMyChar().cx + 200, Char.getMyChar().cy));
                    }
                    else
                    {
                        Char.Move((Char.getMyChar().cx - 200 <= 0) ? (Char.getMyChar().cx + 200 + Math.abs(Char.getMyChar().cx - npc.cx)) : (Char.getMyChar().cx - 200), YDirt(Char.getMyChar().cx + 200, Char.getMyChar().cy));
                    }
                    Char.Move(Char.getMyChar().cx, YDirt(Char.getMyChar().cx, Char.getMyChar().cy));
                    Service.gI().openUIZone();
                }
                else
                {
                    Char.Move(Char.getMyChar().cx, TileMap.pxh);
                }
            }
            else if (!boolItemBagId(37) && !boolItemBagId(35))
            {
                Char.Move(Char.getMyChar().cx, YDirt(Char.getMyChar().cx, Char.getMyChar().cy));
                Service.gI().openUIZone();
            }
            else
            {
                Char.Move(Char.getMyChar().cx, TileMap.pxh);
            }
        }

        public static int YDirt(int cx, int cy)
        {
            cy = TileMap.tileYofPixel(cy);
            for (int i = 0; i < 240; i++)
            {
                int num = cy + i * 12;
                if (TileMap.tileTypeAt(cx, num, 2))
                {
                    return num;
                }
            }
            for (int j = 0; j < 240; j++)
            {
                int num2 = cy + j * 12;
                if (TileMap.tileTypeAt(cx, num2, 2))
                {
                    return num2;
                }
            }
            return cy;
        }

        public static void PaintG(mGraphics g)
        {
        }
        public static void Update()
        {

        }
        public static void TS(int templateId, int mobId = -1)
        {
            tanSat.update(templateId, mobId);
            S(tanSat);
        }


        public static void ATNVHN()
        {
            autoNVHN.update();
            S(autoNVHN);
        }

        public static void ATT()
        {
            autoTaThu.update();
            S(autoTaThu);
        }

        public static void AT(int phai, bool isLevel10, int LorETask = -1)
        {

            autoTask.update(phai, isLevel10, LorETask);
            S(autoTask);
        }

        public static void BHSX(bool isHsx = true, bool isBuff = true)
        {
            buff.update(isHsx, isBuff);
            S(buff);
        }

        public static bool ToBoolean(int value)
        {
            return value.Equals(0);
        }

        public static int ToInt32(bool value)
        {
            if (value.Equals(obj: true))
            {
                return 0;
            }
            return 1;
        }

        public static void LoadAuto()
        {
            Debug.LogError("Load auto");
            sbyte[] data = RMS.loadRMS("NjAuto");
            if (data == null)
            {
                bagshort = false;
                GameScr.isPaintChatSummary = true;
                GameScr.isPaintGridMenu = true;
                return;
            }
            DataInputStream dataInputStream = new DataInputStream(data);
            try
            {
                myReader dis = dataInputStream.r;
                Char.isAHP = dis.readBoolean();
                Char.aHpValue = dis.readInt();
                Char.isAMP = dis.readBoolean();
                Char.aMpValue = dis.readInt();
                Char.isAFood = dis.readBoolean();
                Char.aFoodValue = dis.readInt();
                Char.isABuff = dis.readBoolean();
                int lent = dis.readInt();
                int i;
                if (arrItemDell.Length < lent)
                {
                    arrItemDell = new short[10 * (lent / 10 + 1)];
                }

                for (i = 0; i < lent; ++i)
                {
                    arrItemDell[i] = dis.readShort();
                }

                GameScr.isVoicePublic = dis.readBoolean();
                GameScr.isNightMode = dis.readBoolean();
                GameScr.isVoiceWorld = dis.readBoolean();
                GameScr.isChangeMapSameUI = dis.readBoolean();
                GameScr.isGameSpeed = dis.readBoolean();
                GameScr.gameSpeedValue = dis.readInt();
                GameScr.isVoiceClan = dis.readBoolean();
                GameScr.isHideWeaponFashion = dis.readBoolean();
                GameScr.isHidePlayer = dis.readBoolean();
                GameScr.isVoiceGroup = dis.readBoolean();
                GameScr.isHideMask = dis.readBoolean();
                GameScr.isHideFashion = dis.readBoolean();
                GameScr.isAutoPK = dis.readBoolean();
                GameScr.autoPkMode = dis.readByte();
                GameScr.isAutoPotential = dis.readBoolean();
                GameScr.autoPotentialMode = dis.readByte();
                GameScr.isAutoSkill = dis.readBoolean();
                GameScr.autoSkillMode = dis.readByte();
                GameScr.isAutoManaShield = dis.readBoolean();
                GameScr.isAutoBurnAndHide = dis.readBoolean();
                GameScr.isAutoClone = dis.readBoolean();
                GameScr.isAutoUseItem = dis.readBoolean();
                GameScr.isAutoSellItem = dis.readBoolean();
                GameScr.isAutoDropItem = dis.readBoolean();
                try
                {
                    GameScr.isPaintChatSummary = dis.readBoolean();
                }
                catch (Exception)
                {
                    GameScr.isPaintChatSummary = true;
                }
                try
                {
                    GameScr.isPaintGridMenu = dis.readBoolean();
                }
                catch (Exception)
                {
                    GameScr.isPaintGridMenu = true;
                }
                try
                {
                    GameScr.autoReconnect = dis.readBoolean();
                }
                catch (Exception)
                {
                    GameScr.autoReconnect = false;
                }
                try
                {
                    GameScr.isVoicePrivate = dis.readBoolean();
                }
                catch (Exception)
                {
                    GameScr.isVoicePrivate = false;
                }
                try
                {
                    GameScr.isAutoAcceptPartyRequest = dis.readBoolean();
                    GameScr.autoAcceptPartyClass = dis.readInt();
                    GameScr.autoAcceptPartyMinLevel = dis.readInt();
                    GameScr.autoAcceptPartyMaxLevel = dis.readInt();
                    GameScr.autoAcceptPartySameClan = dis.readBoolean();
                }
                catch (Exception)
                {
                    ValidatePartyAutoAcceptConfig();
                }
            }
            catch (Exception)
            {
                Debug.LogError("Load auto err ");
            }
            finally
            {
                try
                {
                    dataInputStream.close();
                }
                catch (Exception ex2)
                {
                    Out.println(ex2.Message + ex2.StackTrace);
                }
            }

            if (GameScr.gameSpeedValue < 1)
            {
                GameScr.gameSpeedValue = 1;
            }
            if (GameScr.gameSpeedValue > 20)
            {
                GameScr.gameSpeedValue = 20;
            }
            if (GameScr.autoPkMode < 0 || GameScr.autoPkMode > 2)
            {
                GameScr.autoPkMode = 0;
            }
            if (GameScr.autoPotentialMode < 0 || GameScr.autoPotentialMode > 3)
            {
                GameScr.autoPotentialMode = 0;
            }
            if (GameScr.autoSkillMode < 0 || GameScr.autoSkillMode >= GameScr.autoSkillLevels.Length)
            {
                GameScr.autoSkillMode = 0;
            }
            ValidatePartyAutoAcceptConfig();
            UnityEngine.Time.timeScale = GameScr.isGameSpeed ? ((GameScr.gameSpeedValue == 1) ? 1f : (1f + (float)GameScr.gameSpeedValue / 10f)) : 1f;
            bagshort = false;
        }

        private static void ValidatePartyAutoAcceptConfig()
        {
            if (GameScr.autoAcceptPartyClass < -1 || GameScr.autoAcceptPartyClass > 6)
            {
                GameScr.autoAcceptPartyClass = -1;
            }
            if (GameScr.autoAcceptPartyMinLevel <= 0)
            {
                GameScr.autoAcceptPartyMinLevel = 1;
            }
            if (GameScr.autoAcceptPartyMaxLevel <= 0)
            {
                GameScr.autoAcceptPartyMaxLevel = 200;
            }
            if (GameScr.autoAcceptPartyMinLevel > GameScr.autoAcceptPartyMaxLevel)
            {
                int num = GameScr.autoAcceptPartyMinLevel;
                GameScr.autoAcceptPartyMinLevel = GameScr.autoAcceptPartyMaxLevel;
                GameScr.autoAcceptPartyMaxLevel = num;
            }
        }

        public static void SaveAuto()
        {
            Debug.LogError("Save auto ");
            timeChangeZone = 0L;
            ValidatePartyAutoAcceptConfig();
            DataOutputStream dos = new DataOutputStream();
            try
            {
                dos.writeBoolean(Char.isAHP);
                dos.writeInt(Char.aHpValue);
                dos.writeBoolean(Char.isAMP);
                dos.writeInt(Char.aMpValue);
                dos.writeBoolean(Char.isAFood);
                dos.writeInt(Char.aFoodValue);
                dos.writeBoolean(Char.isABuff);
                int lent = 0;
                int i;
                for (i = 0; i < arrItemDell.Length; ++i)
                {
                    if (arrItemDell[i] >= 0)
                    {
                        ++lent;
                    }
                }

                Debug.LogError("lent: " + lent);
                dos.writeInt(lent);

                for (i = 0; i < arrItemDell.Length; ++i)
                {
                    if (arrItemDell[i] >= 0)
                    {
                        dos.writeShort(arrItemDell[i]);
                    }
                }

                dos.writeBoolean(GameScr.isVoicePublic);
                dos.writeBoolean(GameScr.isNightMode);
                dos.writeBoolean(GameScr.isVoiceWorld);
                dos.writeBoolean(GameScr.isChangeMapSameUI);
                dos.writeBoolean(GameScr.isGameSpeed);
                dos.writeInt(GameScr.gameSpeedValue);
                dos.writeBoolean(GameScr.isVoiceClan);
                dos.writeBoolean(GameScr.isHideWeaponFashion);
                dos.writeBoolean(GameScr.isHidePlayer);
                dos.writeBoolean(GameScr.isVoiceGroup);
                dos.writeBoolean(GameScr.isHideMask);
                dos.writeBoolean(GameScr.isHideFashion);
                dos.writeBoolean(GameScr.isAutoPK);
                dos.writeByte((sbyte)GameScr.autoPkMode);
                dos.writeBoolean(GameScr.isAutoPotential);
                dos.writeByte((sbyte)GameScr.autoPotentialMode);
                dos.writeBoolean(GameScr.isAutoSkill);
                dos.writeByte((sbyte)GameScr.autoSkillMode);
                dos.writeBoolean(GameScr.isAutoManaShield);
                dos.writeBoolean(GameScr.isAutoBurnAndHide);
                dos.writeBoolean(GameScr.isAutoClone);
                dos.writeBoolean(GameScr.isAutoUseItem);
                dos.writeBoolean(GameScr.isAutoSellItem);
                dos.writeBoolean(GameScr.isAutoDropItem);
                dos.writeBoolean(GameScr.isPaintChatSummary);
                dos.writeBoolean(GameScr.isPaintGridMenu);
                dos.writeBoolean(GameScr.autoReconnect);
                dos.writeBoolean(GameScr.isVoicePrivate);
                dos.writeBoolean(GameScr.isAutoAcceptPartyRequest);
                dos.writeInt(GameScr.autoAcceptPartyClass);
                dos.writeInt(GameScr.autoAcceptPartyMinLevel);
                dos.writeInt(GameScr.autoAcceptPartyMaxLevel);
                dos.writeBoolean(GameScr.autoAcceptPartySameClan);

                RMS.saveRMS("NjAuto", dos.toByteArray());

            }
            catch (Exception e)
            {
                Debug.LogError("Save auto err " + e.Message);
            }
            finally
            {
                try
                {
                    dos.close();
                }
                catch (Exception ex2)
                {
                    Out.println(ex2.Message + ex2.StackTrace);
                }
            }
            string path = Application.persistentDataPath + "/buffmap";
            string path2 = Application.persistentDataPath + "/buffzone";
            File.WriteAllText(path, string.Concat(-2));
            File.WriteAllText(path2, string.Concat(-2));
        }



        public static void atcAutoUse(Item item)
        {

            try
            {
                int var1 = 0;
                do
                {
                    if (!(GameCanvas.currentScreen is GameScr))
                    {
                        return;
                    }
                    if (mSystem.currentTimeMillis() - timeAutouse >= 50)
                    {
                        Service.gI().useItem(item.indexUI);
                        Thread.Sleep(50);
                        timeAutouse = mSystem.currentTimeMillis();
                        var1++;
                        if ((var1 >= item.quantity))
                        {
                            break;
                        }
                    }
                } while (Char.solg_hanhtrang() > 0);
            }
            catch (Exception)
            {

            }
        }
    }
}

}
