namespace W6
{
using System;

public class Menu
{
    public bool showMenu, disableClose, pointerIsDowning, isDownWhenRunning, showbyServer;
    public MyVector menuItems;
    public int menuSelectedItem, menuX, menuY, menuW = 60, menuH = 60, w, tDelay;
    public bool[] isNotClose;
    public long timeStart;
    public static int[] menuTemY;
    public static int cmtoX, cmx, cmxLim, xc;

    private Command left = new Command(mResources.SELECT, 0);
    private Command right = GameCanvas.isTouch ? null : new Command(mResources.CLOSE, 0, GameCanvas.w - 71, GameCanvas.h - mScreen.cmdH + 1);
    private Command center;
    private bool trans, touch, close, isClose;
    private int pointerDownTime, pointerDownFirstX, waitToPerform, cmRun, cmvx, cmdx;
    private int[] pointerDownLastX = new int[3];
    public sbyte wait;

    // ─── Khởi động ───────────────────────────────────────────────
    public void startWithoutCloseButton(MyVector items, int pos) { startAt(items, pos); disableClose = true; }

    public void startAt(MyVector items, int pos)
    {
        if (showMenu || items.size() == 0) return;

        // Reset state
        showbyServer = isClose = touch = close = false;
        disableClose = false;
        tDelay = 0;
        menuItems = items;
        isNotClose = new bool[items.size()];   // bool[] mặc định false, khỏi vòng lặp init
        ChatPopup.currentMultilineChatPopup = null;
        InfoDlg.hide();

        // Tính caption split một lần
        int count = items.size();
        menuTemY = new int[count];
        for (int i = 0; i < count; i++)
        {
            var cmd = (Command)items.elementAt(i);
            int tw = mFont.tahoma_7_yellow.getWidth(cmd.caption);
            if (tw > menuW - 8)
                cmd.subCaption = mFont.tahoma_7_yellow.splitFontArray(cmd.caption, menuW - 8);
            menuTemY[i] = GameCanvas.h;          // init luôn trong vòng lặp này
        }

        menuX = System.Math.Max(1, (GameCanvas.w - count * menuW) / 2);
        menuY = GameCanvas.h - menuH - (Paint.hTab + 1) + 27 - (GameCanvas.isTouch ? 3 : 0);
        w = System.Math.Min(count * menuW - 1, GameCanvas.w - 2);
        cmxLim = System.Math.Max(0, count * menuW - GameCanvas.w);
        if (pos >= 0 && pos < count && pos != 3)
        {
            menuSelectedItem = pos;
        }
        else
        {
            menuSelectedItem = 0;
        }
        cmtoX = System.Math.Clamp(menuSelectedItem * menuW + menuW - GameCanvas.w / 2, 0, cmxLim);
        cmx = cmtoX;
        xc = 50;
        showMenu = true;
        mScreen.keyTouch = -1;
    }

    // ─── Input ────────────────────────────────────────────────────
    public void updateMenuKey()
    {
        if (!showMenu) return;
        if (wait > 0) { wait--; }
        if (isScrolling()) return;

        // Phím trái/phải (chấp nhận cả các phím mũi tên Lên/Xuống hoặc Trái/Phải của di động & PC)
        bool pressLeft  = GameCanvas.keyPressedz[2] || GameCanvas.keyPressedz[4] || GameCanvas.keyPressedz[24] || GameCanvas.keyPressedz[23];
        bool pressRight = GameCanvas.keyPressedz[8] || GameCanvas.keyPressedz[6] || GameCanvas.keyPressedz[25] || GameCanvas.keyPressedz[22];
        if (pressLeft || pressRight)
        {
            int sz = menuItems.size();
            menuSelectedItem = pressLeft
                ? (menuSelectedItem - 1 + sz) % sz
                : (menuSelectedItem + 1) % sz;

            cmtoX = System.Math.Clamp(menuSelectedItem * menuW + menuW - GameCanvas.w / 2, 0, cmxLim);
            if (menuSelectedItem == 0 || menuSelectedItem == sz - 1)
                cmx = cmtoX;
        }
        else if (GameCanvas.keyPressedz[5])
        {
            if (center?.idAction > 0)
                (center.actionListener == GameScr.gI() ? (Action)(() => GameScr.gI().actionPerform(center.idAction, center.p))
                                                        : () => perform(center.idAction, center.p))();
            else
                waitToPerform = 2;
        }
        else if (GameCanvas.keyPressedz[12])
        {
            if (left.idAction > 0) perform(left.idAction, left.p);
            else waitToPerform = 2;
        }
        else if (!disableClose && (GameCanvas.keyPressedz[13] || mScreen.getCmdPointerLast(right) || UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape)))
        {
            close = isClose = true;
        }

        // Đóng khi chạm ngoài vùng menu
        if (wait <= 0 && !disableClose && GameCanvas.isPointerJustRelease
            && !GameCanvas.isPointer(menuX, menuY, w, menuH) && !pointerIsDowning)
        {
            if (!isScrolling())
            {
                pointerDownTime = pointerDownFirstX = 0;
                isClose = close = true;
                TrySendServerCancel();
            }
            GameCanvas.isPointerJustRelease = false;
            GameCanvas.isPointerClick = false;
            return;
        }

        HandlePointer();
        GameCanvas.clearKeyPressed();
        GameCanvas.clearKeyHold();
    }

    private void HandlePointer()
    {
        if (GameCanvas.isPointerDown)
        {
            if (!pointerIsDowning && GameCanvas.isPointer(menuX, menuY, w, menuH))
            {
                // Bắt đầu chạm
                int px = GameCanvas.px;
                for (int i = 0; i < pointerDownLastX.Length; i++) pointerDownLastX[i] = px;
                pointerDownFirstX = px;
                pointerIsDowning = true;
                isDownWhenRunning = cmRun != 0;
                cmRun = 0;
            }
            else if (pointerIsDowning)
            {
                int px = GameCanvas.px;
                pointerDownTime++;
                if (pointerDownTime > 5 && pointerDownFirstX == px && !isDownWhenRunning)
                {
                    pointerDownFirstX = -1000;
                    menuSelectedItem = (cmtoX + px - menuX) / menuW;
                }
                int dx = px - pointerDownLastX[0];
                if (dx != 0 && menuSelectedItem != -1) menuSelectedItem = -1;

                // Dịch mảng lịch sử
                pointerDownLastX[2] = pointerDownLastX[1];
                pointerDownLastX[1] = pointerDownLastX[0];
                pointerDownLastX[0] = px;

                cmtoX = System.Math.Clamp(cmtoX - dx, 0, cmxLim);
                cmx -= (cmx < 0 || cmx > cmxLim) ? dx / 2 : dx;
            }
        }

        if (!GameCanvas.isPointerJustRelease || !pointerIsDowning) return;

        int relPx = GameCanvas.px;
        int vel = relPx - pointerDownLastX[0];
        GameCanvas.isPointerJustRelease = false;
        GameCanvas.isPointerClick = false;

        bool smallMove = Res.abs(vel) < 20 && Res.abs(relPx - pointerDownFirstX) < 20 && !isDownWhenRunning;
        if (smallMove)
        {
            cmRun = 0;
            cmtoX = cmx;
            pointerDownFirstX = -1000;
            menuSelectedItem = (cmtoX + relPx - menuX) / menuW;
            pointerDownTime = 0;
            waitToPerform = 10;
        }
        else if (menuSelectedItem != -1 && pointerDownTime > 5)
        {
            pointerDownTime = 0;
            waitToPerform = 1;
        }
        else if (menuSelectedItem == -1 && !isDownWhenRunning)
        {
            if (cmx < 0) cmtoX = 0;
            else if (cmx > cmxLim) cmtoX = cmxLim;
            else
            {
                int momentum = vel + (pointerDownLastX[0] - pointerDownLastX[1]) + (pointerDownLastX[1] - pointerDownLastX[2]);
                cmRun = System.Math.Clamp(momentum, -10, 10) * 100;
            }
        }

        pointerIsDowning = false;
        pointerDownTime = 0;
        GameCanvas.isPointerJustRelease = false;
        GameCanvas.isPointerClick = false;
    }

    // ─── Camera ───────────────────────────────────────────────────
    public void moveCamera()
    {
        if (cmRun != 0 && !pointerIsDowning)
        {
            cmtoX = System.Math.Clamp(cmtoX + cmRun / 100, 0, cmxLim);
            if (cmtoX > 0 && cmtoX < cmxLim) cmx = cmtoX;
            cmRun = cmRun * 9 / 10;
            if (cmRun is > -100 and < 100) cmRun = 0;
        }
        if (cmx != cmtoX && !pointerIsDowning)
        {
            cmvx = (cmtoX - cmx) << 2;
            cmdx += cmvx;
            cmx += cmdx >> 4;
            cmdx &= 15;
        }
    }

    // ─── Vẽ ──────────────────────────────────────────────────────
    public void paintMenu(mGraphics g)
    {
        g.translate(-g.getTranslateX(), -g.getTranslateY());
        g.translate(-cmx, 0);
        int count = menuItems.size();
        for (int i = 0; i < count; i++)
        {
            int ix = menuX + i * menuW - 1, iy = menuTemY[i] + 1;
            g.drawImage(i == menuSelectedItem ? GameScr.imgMenu2 : GameScr.imgMenu1, ix, iy, mGraphics.TOP | mGraphics.LEFT);

            var cmd = (Command)menuItems.elementAt(i);
            string[] lines = cmd.subCaption ?? new[] { cmd.caption };
            int ty = menuTemY[i] + (menuH - lines.Length * 14) / 2 + 1;
            int cx = menuX + i * menuW + menuW / 2 - 2;
            for (int j = 0; j < lines.Length; j++)
                mFont.tahoma_7_yellow.drawString(g, lines[j], cx, ty + j * 14, 2);
        }
        g.translate(-g.getTranslateX(), -g.getTranslateY());
        var closeCmd = disableClose ? null : right;
        GameCanvas.paintz.paintCmdBar(g, GameCanvas.isTouch ? null : left, center, closeCmd);
    }

    // ─── Update ───────────────────────────────────────────────────
    public void updateMenu()
    {
        moveCamera();
        bool timedOut = (mSystem.currentTimeMillis() - timeStart) / 1000 > 5;

        if (!isClose)
        {
            tDelay++;
            for (int i = 0; i < menuTemY.Length; i++)
            {
                if (menuTemY[i] <= menuY) continue;
                if (timedOut)
                {
                    if (tDelay > i)
                        menuTemY[i] -= System.Math.Max(1, (menuTemY[i] - menuY) >> 1);
                }
                else menuTemY[i] = menuY;
            }
            if (menuTemY[menuTemY.Length - 1] <= menuY) tDelay = 0;
        }
        else
        {
            tDelay++;
            bool allOut = true;
            for (int j = 0; j < menuTemY.Length; j++)
            {
                if (menuTemY[j] < GameCanvas.h)
                {
                    menuTemY[j] = GameCanvas.h;
                    timeStart = mSystem.currentTimeMillis();
                }
                if (menuTemY[j] < GameCanvas.h) allOut = false;
            }
            if (allOut) { tDelay = 0; doCloseMenu(); }
        }

        if (xc != 0) { xc >>= 1; if (xc < 0) xc = 0; }

        if (isScrolling() || waitToPerform <= 0) return;
        if (--waitToPerform == 0)
        {
            if (!isNotClose[menuSelectedItem]) { isClose = touch = true; }
            else performSelect();
        }
    }

    // ─── Đóng ────────────────────────────────────────────────────
    public void doCloseMenu()
    {
        isClose = showMenu = false;
        InfoDlg.hide();

        if (close)
        {
            TrySendServerCancel();
            if (Char.getMyChar().npcFocus?.chatPopup != null)
                Char.getMyChar().npcFocus.chatPopup = null;
        }
        else if (touch && menuSelectedItem >= 0)
        {
            showbyServer = false;
            ((Command)menuItems.elementAt(menuSelectedItem))?.performAction();
        }
        else showbyServer = false;
    }

    private void TrySendServerCancel()
    {
        if (!showbyServer) return;
        Service.gI().menu(1, Char.getMyChar().npcFocus.template.npcTemplateId, menuSelectedItem, 0);
        showbyServer = false;
    }

    // ─── Helpers ──────────────────────────────────────────────────
    public bool isScrolling() =>
        (!isClose && menuTemY[menuTemY.Length - 1] > menuY) ||
        (isClose  && menuTemY[menuTemY.Length - 1] < GameCanvas.h);

    public void perform(int idAction, object p) { }

    public void performSelect()
    {
        InfoDlg.hide();
        if (menuSelectedItem >= 0)
            ((Command)menuItems.elementAt(menuSelectedItem))?.performAction();
    }
}
}