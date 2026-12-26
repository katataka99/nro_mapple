namespace W1
{
using Functions.Auto;
using UnityEngine;

public class SelectServerScr : mScreen, IActionListener
{
    // ──────────────────────────────────────────────
    // Action IDs
    // ──────────────────────────────────────────────
    private const int ACTION_OPEN_SETTINGS       = 9100;
    private const int ACTION_OPEN_SCREEN_MENU    = 9101;
    private const int ACTION_OPEN_ZOOM_MENU      = 9102;
    private const int ACTION_RESET_GAME_CONFIRM  = 9120;
    private const int ACTION_RESET_GAME          = 9121;
    private const int ACTION_OPEN_LANGUAGE_MENU  = 9140;
    private const int ACTION_LANG_VI             = 9141;
    private const int ACTION_LANG_EN             = 9142;

    // Screen resolutions
    private const int ACTION_SCREEN_480_320      = 9131;
    private const int ACTION_SCREEN_960_640      = 9132;
    private const int ACTION_SCREEN_1024_600     = 9133;
    private const int ACTION_SCREEN_1280_720     = 9134;
    private const int ACTION_SCREEN_1440_810     = 9135;
    private const int ACTION_SCREEN_1778_1000    = 9136;

    // Zoom levels
    private const int ACTION_ZOOM_1              = 9111;
    private const int ACTION_ZOOM_2              = 9112;
    private const int ACTION_ZOOM_3              = 9113;
    private const int ACTION_ZOOM_4              = 9114;

    // Menu actions
    private const int ACTION_CHOI_MOI            = 1000;
    private const int ACTION_CHOI_MOI_CONFIRM    = 10001;
    private const int ACTION_DOI_TAI_KHOAN       = 1001;
    private const int ACTION_DOI_TAI_KHOAN_CONF  = 10004;
    private const int ACTION_CHON_SERVER         = 1002;
    private const int ACTION_CHOI_TIEP           = 1003;
    private const int ACTION_UPD_LINK_SV         = 20100;

    // Server select base (20000 + serverIndex)
    private const int ACTION_SERVER_BASE         = 20000;
    private const int ACTION_SERVER_MAX          = 20019;

    // ──────────────────────────────────────────────
    // Layout
    // ──────────────────────────────────────────────
    private const int ROW_HEIGHT    = 35;
    private const int ROW_H_SMALL   = 28;
    private const int MENU_TOP_PAD  = 50;

    private int popupW, popupH, popupX, popupY;

    // ──────────────────────────────────────────────
    // State
    // ──────────────────────────────────────────────
    private int indexRow = -1;

    public static bool     isFromLogin;
    public static string[] menu;
    public static string   uname;
    public static string   pass;
    public static string   unameChange  = string.Empty;
    public static string   passChange   = string.Empty;
    public static int      ipSelect;

    public static Command   cmdChoiMoi;
    public static Command   cmdDoiTaiKhoan;
    public static Command   cmdChoiTiep;
    public static Command   cmdChonServer;
    public static Command   cmdUpdLinkSv;
    public static Command[][] cmd;

    public bool   isFAQ;
    public string listFAQ     = string.Empty;
    public string titleFAQ;
    public string subtitleFAQ;
    public string randomResuft;

    // ══════════════════════════════════════════════
    // Server helpers
    // ══════════════════════════════════════════════
    public static void loadIP()
    {
        ipSelect = loadIndexServer();
        bool validIndex = ipSelect >= 0 && ipSelect < GameMidlet.nameServer.Length;
        loadInfoIp(validIndex ? ipSelect : GameMidlet.GetWorldIndex());
    }

    public static void loadInfoIp(int index)
    {
        if (Session_ME.gI().isConnected())
            Session_ME.gI().close();

        ipSelect                  = index;
        saveIndexServer(ipSelect);
        GameMidlet.IP             = GameMidlet.ipList[ipSelect];
        GameMidlet.PORT           = GameMidlet.portList[ipSelect];
        GameMidlet.serverLogin    = GameMidlet.serverLoginList[ipSelect];
        int userLang = RMS.loadRMSInt("userLang");
        if (userLang == 0 || userLang == 1)
        {
            mResources.loadLanguage(userLang);
        }
        else
        {
            mResources.loadLanguage(GameMidlet.language[ipSelect]);
        }
        refreshContentCacheForLanguage(mResources.languageID);
        GameCanvas.menu.menuSelectedItem = GameMidlet.serverST[ipSelect];
        GameCanvas.connect(5);
    }

    private static void refreshContentCacheForLanguage(int languageId)
    {
        if (RMS.loadRMSInt("contentLanguage") == languageId)
        {
            return;
        }

        RMS.deleteRecord("data");
        RMS.deleteRecord("dataVersion");
        RMS.deleteRecord("map");
        RMS.deleteRecord("mapVersion");
        RMS.deleteRecord("skill");
        RMS.deleteRecord("skillVersion");
        RMS.deleteRecord("item");
        RMS.deleteRecord("itemVersion");
        RMS.saveRMSInt("contentLanguage", languageId);

        GameScr.vcData = -1;
        GameScr.vcMap = -1;
        GameScr.vcSkill = -1;
        GameScr.vcItem = -1;
    }

    public static void saveIndexServer(int index) => RMS.saveRMSInt("indServer", index);
    public static int  loadIndexServer()           => RMS.loadRMSInt("indServer");

    // ══════════════════════════════════════════════
    // switchToMe
    // ══════════════════════════════════════════════
    public override void switchToMe()
    {
        Handle.Stop();

        // Kiemduyet flag
        GameCanvas.isKiemduyet = (RMS.loadRMSInt("isKiemduyet") == 0);

        // Background
        GameScr.gH = GameCanvas.h;
        GameCanvas.loadBG(GameCanvas.typeBg == 2 ? 0 : TileMap.bgID);

        base.switchToMe();

        if (GameScr.instance != null)
            GameScr.instance = null;

        // Random background tile (skip 5 & 6)
        TileMap.bgID = (sbyte)(mSystem.currentTimeMillis() % 9);
        if (TileMap.bgID == 5 || TileMap.bgID == 6)
            TileMap.bgID = 4;

        GameScr.loadCamera(true);
        GameScr.cmx = 100;

        // Popup size
        bool smallScreen = (GameCanvas.w == 128 || GameCanvas.h <= 208);
        popupW = smallScreen ? 126 : 170;
        popupH = smallScreen ? 160 : 175;
        popupX = GameCanvas.w / 2 - popupW / 2;
        popupY = GameCanvas.h / 2 - popupH / 2;
        if (GameCanvas.h <= 250) popupY -= 10;

        // Left command
        left = new Command(mResources.languageID == mResources.Lang_VI ? "Cài Đặt" : "Settings", this, ACTION_OPEN_SETTINGS, null);
        left.setpos(1, GameCanvas.h - mScreen.cmdH - 3);

        // Row selection
        indexRow = GameCanvas.isTouch ? -1 : 0;

        // Build commands dynamically for translation
        string okLabel = GameCanvas.isTouch ? string.Empty : mResources.OK;
        cmdChoiMoi     = new Command(okLabel, this, ACTION_CHOI_MOI,      null);
        cmdDoiTaiKhoan = new Command(okLabel, this, ACTION_DOI_TAI_KHOAN, null);
        cmdChonServer  = new Command(okLabel, this, ACTION_CHON_SERVER,   null);
        cmdChoiTiep    = new Command(okLabel, this, ACTION_CHOI_TIEP,     null);
        cmdUpdLinkSv   = new Command(okLabel, this, ACTION_UPD_LINK_SV,   null);

        cmd = new Command[2][]
        {
            new Command[] { cmdChoiMoi,  cmdDoiTaiKhoan, cmdChonServer, cmdUpdLinkSv },
            new Command[] { cmdChoiTiep, cmdDoiTaiKhoan, cmdChonServer, cmdUpdLinkSv }
        };

        // Load saved credentials
        uname = RMS.loadRMSString("acc")  ?? string.Empty;
        pass  = RMS.loadRMSString("pass") ?? string.Empty;

        // Menu items
        bool hasAccount = !uname.Equals(string.Empty) || !unameChange.Equals(string.Empty);
        menu = new string[]
        {
            hasAccount ? mResources.COUNTINUE_PLAY : mResources.NEW_PLAY,
            mResources.CHANGE_ACC,
            mResources.SERVER,
            mResources.UPDATE_LINKSV
        };

        // Restore server selection
        int savedServer = loadIndexServer();
        int worldIdx    = GameMidlet.GetWorldIndex();
        bool validSaved = savedServer >= 0 && savedServer < GameMidlet.ipList.Length;

        GameCanvas.menu.menuSelectedItem = validSaved ? savedServer   : worldIdx;
        GameMidlet.IP                    = validSaved ? GameMidlet.ipList[savedServer] : GameMidlet.ipList[worldIdx];

        // Random seed (first run)
        if (RMS.loadRMSString("random") == null)
            RMS.saveRMSString("random", randomNumberlist());

        // Title image
        if (LoginScr.imgTitle == null)
            LoginScr.imgTitle = GameCanvas.loadImage("/tt");
    }

    // ══════════════════════════════════════════════
    // Paint
    // ══════════════════════════════════════════════
    public override void paint(mGraphics g)
    {
        // Background
        g.setColor(0);
        g.fillRect(0, 0, GameCanvas.w, GameCanvas.h);
        GameCanvas.paintBGGameScr(g);

        // Title image
        int imgX = GameCanvas.hw - LoginScr.imgTitle.getWidth() / 2;
        int imgY = popupY + 10 - LoginScr.imgTitle.getHeight() / 2;
        g.drawImage(LoginScr.imgTitle, imgX, imgY, 0);

        // Ensure menu has selection on non-touch
        if (!GameCanvas.isTouch && GameCanvas.menu.menuSelectedItem == -1)
            GameCanvas.menu.menuSelectedItem = 0;

        int menuTop = popupY + MENU_TOP_PAD;

        for (int i = 0; i < menu.Length; i++)
        {
            int rowX = popupX + 10;
            int rowY = menuTop + i * ROW_HEIGHT;
            int rowW = popupW - 20;

            // Row background
            g.setColor(i == indexRow ? 3092530 : 1381656);
            g.fillRect(rowX, rowY, rowW, ROW_H_SMALL);
            GameCanvas.paintz.paintFrameBorder(rowX, rowY, rowW, ROW_H_SMALL, g);

            // Row label
            string label = GetMenuLabel(i);
            int    textY = rowY + (i == 2 ? 8 : 6);
            mFont.tahoma_7b_white.drawString(g, label, popupX + popupW / 2, textY, 2);
        }

        if (GameCanvas.currentDialog == null)
            GameCanvas.paintz.paintCmdBar(g, left, center, right);

        base.paint(g);
    }

    private string GetMenuLabel(int i)
    {
        bool noAccount = uname.Equals(string.Empty) && unameChange.Equals(string.Empty);

        switch (i)
        {
            case 0:
                if (noAccount) return menu[0];
                string displayName = !unameChange.Equals(string.Empty)   ? unameChange
                                   : !uname.StartsWith("tmpusr")         ? uname
                                   : string.Empty;
                return menu[0] + (displayName.Equals(string.Empty) ? string.Empty : ": " + displayName);

            case 2:
                return menu[2] + GameMidlet.nameServer[loadIndexServer()];

            default:
                return menu[i];
        }
    }

    // ══════════════════════════════════════════════
    // Update
    // ══════════════════════════════════════════════
    public override void update()
    {
        int row    = uname.Equals(string.Empty) && unameChange.Equals(string.Empty) ? 0 : 1;
        Command[] currentCmd = cmd[row];

        if (indexRow >= 0 && indexRow < currentCmd.Length)
            center = currentCmd[indexRow];

        GameScr.cmx++;
        if (GameScr.cmx > GameCanvas.w * 3 + 100)
            GameScr.cmx = 100;

        base.update();
    }

    // ══════════════════════════════════════════════
    // UpdateKey
    // ══════════════════════════════════════════════
    public override void updateKey()
    {
        // D-pad navigation
        if (GameCanvas.keyPressedz[2] || GameCanvas.keyPressedz[4])
        {
            indexRow = (indexRow - 1 + menu.Length) % menu.Length;
        }
        else if (GameCanvas.keyPressedz[8] || GameCanvas.keyPressedz[6])
        {
            indexRow = (indexRow + 1) % menu.Length;
        }

        // Touch / pointer
        if (GameCanvas.isPointerJustRelease &&
            GameCanvas.isPointerHoldIn(popupX + 10, popupY + 45, popupW - 10, 170))
        {
            if (GameCanvas.isPointerClick)
                indexRow = (GameCanvas.py - (popupY + 45)) / ROW_HEIGHT;

            PerformCurrentRow();
        }

        base.updateKey();
        GameCanvas.clearKeyPressed();
    }

    private void PerformCurrentRow()
    {
        int row = (uname.Equals(string.Empty) && unameChange.Equals(string.Empty)) ? 0 : 1;
        Command[] currentCmd = cmd[row];
        if (indexRow >= 0 && indexRow < currentCmd.Length)
            currentCmd[indexRow].performAction();
    }

    // ══════════════════════════════════════════════
    // Server selection dialog
    // ══════════════════════════════════════════════
    protected void doSelectServer()
    {
        if (GameMidlet.indexClient != 0)
        {
            // Single-client mode: jump directly to world server
            GameCanvas.menu.showMenu = false;
            GameMidlet.IP            = GameMidlet.ipList[GameMidlet.GetWorldIndex()];
            saveIndexServer(GameMidlet.GetWorldIndex());
            return;
        }

        MyVector myVector = new MyVector();
        int start = GameMidlet.isWorldver ? GameMidlet.GetLastIndex() + 1 : 0;
        int end   = GameMidlet.isWorldver ? GameMidlet.language.Length - 1 : GameMidlet.GetLastIndex();

        for (int i = start; i <= end; i++)
            myVector.addElement(new Command(GameMidlet.nameServer[i], this, ACTION_SERVER_BASE + i, null));

        GameCanvas.menu.startAt(myVector, 0);

        int saved = loadIndexServer();
        if (saved >= 0 && saved < GameMidlet.serverST.Length)
            GameCanvas.menu.menuSelectedItem = GameMidlet.serverST[saved];
    }

    // ══════════════════════════════════════════════
    // FAQ
    // ══════════════════════════════════════════════
    public void doViewFAQ()
    {
        // BUG FIX: original condition was always true (!x || !x)
        // Only connect if actually needed (listFAQ not yet loaded)
        if (listFAQ.Equals(string.Empty) && !Session_ME.connected)
        {
            isFAQ = true;
            GameCanvas.connect(6);
        }
        GameCanvas.startWaitDlg();
    }

    // ══════════════════════════════════════════════
    // Account helpers
    // ══════════════════════════════════════════════
    public static bool isVirtualAcc()
    {
        return uname != null && (uname.StartsWith("tmpusr") || uname.Equals(string.Empty));
    }

    public static string randomNumberlist()
    {
        var sb = new System.Text.StringBuilder(12);
        for (int i = 0; i < 12; i++)
            sb.Append(Res.random(0, 9));
        return sb.ToString();
    }

    // ══════════════════════════════════════════════
    // Pending account change helper
    // ══════════════════════════════════════════════
    private void ApplyPendingAccountChange()
    {
        if (unameChange.Equals(string.Empty)) return;
        uname       = unameChange;
        pass        = passChange;
        unameChange = string.Empty;
        passChange  = string.Empty;
        RMS.saveRMSString("acc",  uname);
        RMS.saveRMSString("pass", pass);
    }

    // ══════════════════════════════════════════════
    // Screen / zoom change helper
    // ══════════════════════════════════════════════
    private static void ApplyResolution(int idAction)
    {
        if (!Main.isMayTinh) return;

        int w = 1024, h = 600;
        switch (idAction)
        {
            case ACTION_SCREEN_480_320:  w = 480;  h = 320;  break;
            case ACTION_SCREEN_960_640:  w = 960;  h = 640;  break;
            case ACTION_SCREEN_1280_720: w = 1280; h = 720;  break;
            case ACTION_SCREEN_1440_810: w = 1440; h = 810;  break;
            case ACTION_SCREEN_1778_1000:w = 1778; h = 1000; break;
            // ACTION_SCREEN_1024_600 → default values above
        }
        W1.RMS.saveRMSInt("screenW", w);
        W1.RMS.saveRMSInt("screenH", h);

        W2.RMS.saveRMSInt("screenW", w);
        W2.RMS.saveRMSInt("screenH", h);

        W3.RMS.saveRMSInt("screenW", w);
        W3.RMS.saveRMSInt("screenH", h);

        W4.RMS.saveRMSInt("screenW", w);
        W4.RMS.saveRMSInt("screenH", h);

        W5.RMS.saveRMSInt("screenW", w);
        W5.RMS.saveRMSInt("screenH", h);

        W6.RMS.saveRMSInt("screenW", w);
        W6.RMS.saveRMSInt("screenH", h);

        PlayerPrefs.SetInt("W1_screenW_val", w);
        PlayerPrefs.SetInt("W1_screenH_val", h);
        PlayerPrefs.Save();

        Screen.SetResolution(w, h, false);
        Main.exit();
    }

    private static void ApplyZoom(int idAction)
    {
        int zoom = idAction - ACTION_ZOOM_1 + 1;
        W1.RMS.saveRMSInt("lastZoomlevel", zoom);
        W2.RMS.saveRMSInt("lastZoomlevel", zoom);
        W3.RMS.saveRMSInt("lastZoomlevel", zoom);
        W4.RMS.saveRMSInt("lastZoomlevel", zoom);
        W5.RMS.saveRMSInt("lastZoomlevel", zoom);
        W6.RMS.saveRMSInt("lastZoomlevel", zoom);

        PlayerPrefs.SetInt("W1_lastZoomlevel_val", zoom);
        PlayerPrefs.Save();

        Main.exit();
    }

    // ══════════════════════════════════════════════
    // perform (IActionListener)
    // ══════════════════════════════════════════════
    public void perform(int idAction, object p)
    {
        // ── Server select (dynamic range) ──────────
        if (idAction >= ACTION_SERVER_BASE && idAction <= ACTION_SERVER_MAX)
        {
            int serverIdx = idAction - ACTION_SERVER_BASE;
            if (Session_ME.gI().isConnected()) Session_ME.gI().close();
            GameCanvas.menu.showMenu         = false;
            GameMidlet.IP                    = GameMidlet.ipList[serverIdx];
            GameMidlet.PORT                  = GameMidlet.portList[serverIdx];
            GameMidlet.serverLogin           = GameMidlet.serverLoginList[serverIdx];
            saveIndexServer(serverIdx);
            GameCanvas.menu.menuSelectedItem = GameMidlet.serverST[serverIdx];
            GameCanvas.connect(7);
            return;
        }

        switch (idAction)
        {
            // ── Settings menu ─────────────────────
            case ACTION_OPEN_SETTINGS:
            {
                var v = new MyVector();
                if (Main.isMayTinh)
                    v.addElement(new Command(mResources.languageID == mResources.Lang_VI ? "Màn Hình" : "Screen Size", this, ACTION_OPEN_SCREEN_MENU,   null));
                v.addElement(new Command(mResources.languageID == mResources.Lang_VI ? "Chọn Zoom Level" : "Zoom Level", this, ACTION_OPEN_ZOOM_MENU,     null));
                v.addElement(new Command(mResources.languageID == mResources.Lang_VI ? "Chọn Ngôn Ngữ" : "Language", this, ACTION_OPEN_LANGUAGE_MENU, null));
                v.addElement(new Command(mResources.languageID == mResources.Lang_VI ? "Reset Game" : "Reset Game",      this, ACTION_RESET_GAME_CONFIRM, null));
                GameCanvas.menu.startAt(v, 0);
                break;
            }

            case ACTION_OPEN_SCREEN_MENU:
            {
                if (!Main.isMayTinh) break;
                var v = new MyVector();
                v.addElement(new Command("480x320",   this, ACTION_SCREEN_480_320,   null));
                v.addElement(new Command("960x640",   this, ACTION_SCREEN_960_640,   null));
                v.addElement(new Command("1024x600",  this, ACTION_SCREEN_1024_600,  null));
                v.addElement(new Command("1280x720",  this, ACTION_SCREEN_1280_720,  null));
                v.addElement(new Command("1440x810",  this, ACTION_SCREEN_1440_810,  null));
                v.addElement(new Command("1778x1000", this, ACTION_SCREEN_1778_1000, null));
                GameCanvas.menu.startAt(v, 0);
                break;
            }

            case ACTION_SCREEN_480_320:
            case ACTION_SCREEN_960_640:
            case ACTION_SCREEN_1024_600:
            case ACTION_SCREEN_1280_720:
            case ACTION_SCREEN_1440_810:
            case ACTION_SCREEN_1778_1000:
                if (!Main.isMayTinh) break;
                GameCanvas.menu.showMenu = false;
                GameCanvas.endDlg();
                ApplyResolution(idAction);
                break;

            case ACTION_OPEN_ZOOM_MENU:
            {
                var v = new MyVector();
                v.addElement(new Command("Zoom 1", this, ACTION_ZOOM_1, null));
                v.addElement(new Command("Zoom 2", this, ACTION_ZOOM_2, null));
                v.addElement(new Command("Zoom 3", this, ACTION_ZOOM_3, null));
                v.addElement(new Command("Zoom 4", this, ACTION_ZOOM_4, null));
                GameCanvas.menu.startAt(v, 0);
                break;
            }

            case ACTION_ZOOM_1:
            case ACTION_ZOOM_2:
            case ACTION_ZOOM_3:
            case ACTION_ZOOM_4:
                GameCanvas.menu.showMenu = false;
                GameCanvas.endDlg();
                ApplyZoom(idAction);
                break;

            case ACTION_OPEN_LANGUAGE_MENU:
            {
                var v = new MyVector();
                v.addElement(new Command("Tiếng Việt", this, ACTION_LANG_VI, null));
                v.addElement(new Command("English", this, ACTION_LANG_EN, null));
                GameCanvas.menu.startAt(v, 0);
                break;
            }

            case ACTION_LANG_VI:
                GameCanvas.menu.showMenu = false;
                RMS.saveRMSInt("userLang", mResources.Lang_VI);
                mResources.loadLanguage(mResources.Lang_VI);
                switchToMe();
                break;

            case ACTION_LANG_EN:
                GameCanvas.menu.showMenu = false;
                RMS.saveRMSInt("userLang", mResources.Lang_EN);
                mResources.loadLanguage(mResources.Lang_EN);
                switchToMe();
                break;

            // ── Reset game ───────────────────────
            case ACTION_RESET_GAME_CONFIRM:
                GameCanvas.startYesNoDlg(
                    mResources.languageID == mResources.Lang_VI ? "Bạn có muốn reset game?" : "Do you want to reset the game?",
                    new Command(mResources.OK,  this, ACTION_RESET_GAME, null),
                    new Command(mResources.NO,  GameCanvas.instance, 8882, null));
                break;

            case ACTION_RESET_GAME:
                GameCanvas.menu.showMenu = false;
                GameCanvas.endDlg();
                W1.RMS.deleteAll();
                W2.RMS.deleteAll();
                W3.RMS.deleteAll();
                W4.RMS.deleteAll();
                W5.RMS.deleteAll();
                W6.RMS.deleteAll();
                PlayerPrefs.DeleteKey("W1_lastZoomlevel_val");
                PlayerPrefs.DeleteKey("W1_screenW_val");
                PlayerPrefs.DeleteKey("W1_screenH_val");
                PlayerPrefs.Save();
                Main.exit();
                break;

            // ── Chơi mới ─────────────────────────
            case ACTION_CHOI_MOI:
                if (isVirtualAcc() && !uname.Equals(string.Empty))
                {
                    GameCanvas.startYesNoDlg(
                        mResources.NEW_ACC_ARLET,
                        new Command(mResources.COUNTINUE_PLAY, this, ACTION_CHOI_MOI_CONFIRM, null),
                        new Command(mResources.NO, GameCanvas.instance, 8882, null));
                    break;
                }
                doViewFAQ();
                Service.gI().login("-1", "12345", "2.5.1");
                break;

            case ACTION_CHOI_MOI_CONFIRM:
                doViewFAQ();
                Service.gI().login("-1", "12345", "2.5.1");
                ApplyPendingAccountChange();
                break;

            // ── Đổi tài khoản ────────────────────
            case ACTION_DOI_TAI_KHOAN:
                if (isVirtualAcc() && !uname.Equals(string.Empty) && unameChange.Equals(string.Empty))
                {
                    GameCanvas.startYesNoDlg(
                        mResources.NEW_ACC_ARLET,
                        new Command(mResources.COUNTINUE, this, ACTION_DOI_TAI_KHOAN_CONF, null),
                        new Command(mResources.NO, GameCanvas.instance, 8882, null));
                }
                else
                {
                    GameCanvas.loginScr.switchToMe();
                }
                break;

            case ACTION_DOI_TAI_KHOAN_CONF:
                GameCanvas.currentDialog = null;
                GameCanvas.loginScr.switchToMe();
                break;

            // ── Chọn server ──────────────────────
            case ACTION_CHON_SERVER:
                doSelectServer();
                break;

            // ── Chơi tiếp ────────────────────────
            case ACTION_CHOI_TIEP:
                doViewFAQ();
                ApplyPendingAccountChange();
                Service.gI().login(uname, pass, "2.5.1");
                break;

            // ── Cập nhật link server ─────────────
            case ACTION_UPD_LINK_SV:
                GameCanvas.startWaitDlg();
                GameMidlet.getStrSv();
                GameCanvas.endDlg();
                break;
        }
    }
}
}
