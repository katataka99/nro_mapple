public class Paint
{
    // -------------------------------------------------------------------------
    // Constants
    // -------------------------------------------------------------------------
    public static int COLORBACKGROUND = 8144928;  // Bright Wood (0x7C4820)
    public static int COLORLIGHT      = 9919533;  // Lighter Wood (0x975C2D)
    public static int COLORDARK       = 5845265;  // Dark Wood (0x593111)
    public static int COLORBORDER     = 4400138;  // Wood Border (0x43230A)
    public static int COLORFOCUS      = 15106082; // Gold Accent (0xE67E22)

    public static int hTab      = 24;
    public static int lenCaption = 0;

    // -------------------------------------------------------------------------
    // Static images
    // -------------------------------------------------------------------------
    public static Image imgBg;
    public static Image imgLogo;
    public static Image imgLB;
    public static Image imgLT;
    public static Image imgRB;
    public static Image imgRT;
    public static Image imgChuong;
    public static Image imgSelectBoard;
    public static Image imgtoiSmall;
    public static Image imgTayTren;
    public static Image imgTayDuoi;
    public static Image imgCheckPass;
    public static Image[] imgTick = new Image[2];
    public static Image[] imgMsg  = new Image[2];

    // -------------------------------------------------------------------------
    // Instance data
    // -------------------------------------------------------------------------
    public int[] color = new int[7]
    {
        15970400, 11528155, 2250052, 16374659, 15906669, 12931125, 3108954
    };

    // =========================================================================
    // Background helpers
    // =========================================================================

    public void paintDefaultBg(mGraphics g)
    {
        g.setColor(14211288);
        g.fillRect(0, 0, GameCanvas.w, GameCanvas.h);

        g.drawImage(imgBg, GameCanvas.w / 2, GameCanvas.h / 2 - hTab / 2 - 1, 3);
        g.drawImage(imgLT, 0, 0, 0);
        g.drawImage(imgRT, GameCanvas.w, 0, mGraphics.TOP | mGraphics.RIGHT);

        int bottomY = GameCanvas.h - hTab - 2;
        g.drawImage(imgLB, 0,            bottomY, mGraphics.BOTTOM | mGraphics.LEFT);
        g.drawImage(imgRB, GameCanvas.w, bottomY, mGraphics.BOTTOM | mGraphics.RIGHT);

        g.setColor(16774843);
        g.drawRect(0, 0, GameCanvas.w, 0);
        g.drawRect(0, bottomY, GameCanvas.w, 0);
        g.drawRect(0, 0, 0, GameCanvas.h - hTab);
        g.drawRect(GameCanvas.w - 1, 0, 0, GameCanvas.h - hTab);
    }

    public void paintfillDefaultBg(mGraphics g)
    {
        g.setColor(14211288);
        g.fillRect(0, 0, GameCanvas.w, GameCanvas.h);
    }

    public void repaintCircleBg() { }
    public void paintSolidBg(mGraphics g) { }

    // =========================================================================
    // Popup backgrounds
    // =========================================================================

    public void paintDefaultPopup(mGraphics g, int x, int y, int w, int h)
    {
        g.setColor(Paint.COLORDARK);
        g.fillRect(x, y, w, h);
        g.setColor(Paint.COLORBORDER);
        g.drawRect(x, y, w, h);
    }

    public void paintWhitePopup(mGraphics g, int y, int x, int width, int height)
    {
        g.setColor(16776363);
        g.fillRect(x, y, width, height);
        g.setColor(0);
        g.drawRect(x - 1, y - 1, width + 1, height + 1);
    }

    public void paintDefaultPopupH(mGraphics g, int h)
    {
        g.setColor(14211288);
        g.fillRect(8, GameCanvas.h - (h + 37), GameCanvas.w - 16, h + 4);
        g.setColor(Paint.COLORBACKGROUND);
        g.fillRect(10, GameCanvas.h - (h + 35), GameCanvas.w - 20, h);
    }

    // =========================================================================
    // Command bar
    // =========================================================================

    public void paintCmdBar(mGraphics g, Command left, Command center, Command right)
    {
        mFont font   = mFont.tahoma_7b_yellow;
        int   cmdY   = GameCanvas.h - mScreen.cmdH + 1;
        int   textOY = 3;

        paintCmdButton(g, font, left,   1,                  cmdY, textOY, 35,                2, 0);
        paintCmdButton(g, font, center, GameCanvas.hw - 35, cmdY, textOY, GameCanvas.hw,     2, 1);
        paintCmdButton(g, font, right,  GameCanvas.w - 73,  cmdY, textOY, GameCanvas.w - 35, 2, 2);
    }

    /// <summary>Renders a single command button if it has a valid caption.</summary>
    private void paintCmdButton(mGraphics g, mFont font, Command cmd,
                                int btnX, int btnY, int textOY,
                                int textX, int textAnchor, int touchIndex)
    {
        if (cmd == null) return;

        lenCaption = font.getWidth(cmd.caption);
        if (lenCaption <= 0) return;

        if (cmd.x > 0 && cmd.y > 0)
        {
            cmd.paint(g);
            return;
        }

        Image btn = (mScreen.keyTouch == touchIndex)
            ? GameScr.imgLbtnFocus
            : GameScr.imgLbtn;

        g.drawImage(btn, btnX, btnY, 0);
        font.drawString(g, cmd.caption, textX, btnY + textOY, textAnchor);
    }

    // =========================================================================
    // Frame drawing  (core fix: zoom alignment)
    // =========================================================================

    /// <summary>
    /// Draws the full frame (fill + border) at any zoom level.
    /// FIX: corners now use the same leftX/rightX as side tiles so
    ///      everything stays aligned at zoom x3 and x4.
    /// </summary>
    public void paintFrame(int x, int y, int w, int h, mGraphics g)
    {
        if (mGraphics.zoomLevel == 1)
        {
            paintFrameZoom1Fill(x, y, w, h, g);
            paintFrameZoom1Border(x, y, w, h, g);
            return;
        }

        // Fill background
        g.setColor(COLORBACKGROUND);
        int zoomOff = mGraphics.zoomLevel - 2;
        int leftX = x - 3 + MotherCanvas.addL + zoomOff;
        int rightAnchorX = x + w + 2 + MotherCanvas.addR - zoomOff;
        int topY = y - 2;
        int bottomY = y + h + 1;
        g.fillRect(leftX, topY, rightAnchorX - leftX, bottomY - topY);

        paintFrameTilesAndCorners(x, y, w, h, g);
    }

    /// <summary>
    /// Draws only the border (no fill) at any zoom level.
    /// </summary>
    public void paintFrameBorder(int x, int y, int w, int h, mGraphics g)
    {
        if (mGraphics.zoomLevel == 1)
        {
            paintFrameZoom1Border(x, y, w, h, g);
            return;
        }

        paintFrameTilesAndCorners(x, y, w, h, g);
    }

    /// <summary>Fills the frame interior only (no border).</summary>
    public void paintFrameInside(int x, int y, int w, int h, mGraphics g)
    {
        g.setColor(COLORBACKGROUND);
        g.fillRect(x, y, w, h);
    }

    /// <summary>Fills the frame interior in the selection highlight colour.</summary>
    public void paintFrameInsideSelected(int x, int y, int w, int h, mGraphics g)
    {
        g.setColor(COLORLIGHT);
        g.fillRect(x, y, w, h);
    }

    // -------------------------------------------------------------------------
    // Private frame helpers
    // -------------------------------------------------------------------------

    private void paintFrameZoom1Fill(int x, int y, int w, int h, mGraphics g)
    {
        g.setColor(COLORBACKGROUND);
        g.fillRect(x, y, w, h);
    }

    private void paintFrameZoom1Border(int x, int y, int w, int h, mGraphics g)
    {
        g.setColor(4144959, 0.9f);
        g.drawRect(x - 2, y - 2, w + 3, h + 3);
        g.setColor(Paint.COLORBORDER);
        g.drawRect(x - 1, y - 1, w + 1, h + 1);
        g.setColor(Paint.COLORBACKGROUND);
        g.drawRect(x, y, w - 1, h - 1);

        int cw = GameCanvas.wImgimgBorder;
        int ch = GameCanvas.hImgimgBorder;

        g.drawImage (GameCanvas.imgBorder[0], x - 2,     y - 2, mGraphics.TOP | mGraphics.LEFT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cw, ch, 2, x + w + 2, y - 2,     mGraphics.TOP    | mGraphics.RIGHT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cw, ch, 1, x - 2,     y + h + 2, mGraphics.BOTTOM | mGraphics.LEFT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cw, ch, 3, x + w + 2, y + h + 2, mGraphics.BOTTOM | mGraphics.RIGHT);

        g.drawImage(GameCanvas.imgBorder[2],
                    x + w / 2,
                    y - GameCanvas.imgBorder[1].getHeight() / 2 + 2,
                    mGraphics.TOP | mGraphics.HCENTER);
    }

    /// <summary>
    /// Shared tile + corner logic for zoom >= 2.
    /// KEY FIX: leftX and rightX are computed once and reused for BOTH
    /// the side border tiles AND the corner images, eliminating drift at
    /// higher zoom levels.
    /// </summary>
    private void paintFrameTilesAndCorners(int x, int y, int w, int h, mGraphics g)
    {
        int lineW   = GameCanvas.borderLineW;
        int lineH   = GameCanvas.borderLineH;
        int cornerW = GameCanvas.borderConnerW;
        int cornerH = GameCanvas.borderConnerH;
        int sideW   = GameCanvas.imgBorder[3].getWidth();
        int zoomOff = mGraphics.zoomLevel - 2;

        // Unified X anchors — same for tiles AND corners
        int leftX        = x - 3 + MotherCanvas.addL + zoomOff;
        int rightX       = x + w + 2 - sideW + MotherCanvas.addR - zoomOff;
        int rightAnchorX = rightX + sideW;

        // Corner pixel bounds (same offsets used when drawing corner images)
        int topY    = y - 2;
        int bottomY = y + h + 1;

        // --- Top / Bottom horizontal tiles ---
        // hStart: right edge of top-left corner (corner drawn at leftX, width=cornerW)
        // hEnd  : left edge of top-right corner (corner drawn at rightAnchorX, mirror)
        int hStart = leftX + cornerW;
        int hEnd   = rightAnchorX - cornerW;
        int hSpan  = hEnd - hStart;
        int hTiles = (hSpan + lineW - 1) / lineW; // ceil — no gap

        for (int i = 0; i < hTiles; i++)
        {
            int tx = hStart + i * lineW;
            // Top: align to topY (same as corner top edge)
            g.drawImage(GameCanvas.imgBorder[1], tx, topY);
            // Bottom: grow upward from bottomY so it butts against bottom corner
            g.drawRegion(GameCanvas.imgBorder[1], 0, 0, lineW, lineH, 3,
                         tx, bottomY, StaticObj.BOTTOM_LEFT);
        }

        // --- Left / Right vertical tiles ---
        // tileStartY: bottom edge of top corner
        // tileEndY  : top edge of bottom corner
        // Ceil division so tiles fill all the way to the bottom corner.
        int vStart = topY + cornerH;
        int vEnd   = bottomY - cornerH;         // exclusive
        int vSpan  = vEnd - vStart;
        int vTiles = (vSpan + lineH - 1) / lineH;    // ceil

        for (int j = 0; j < vTiles; j++)
        {
            int ty = vStart + j * lineH;
            g.drawImage(GameCanvas.imgBorder[4], leftX,  ty, StaticObj.TOP_LEFT);
            g.drawImage(GameCanvas.imgBorder[3], rightX, ty, StaticObj.TOP_LEFT);
        }

        // --- Four corners ---
        g.drawImage (GameCanvas.imgBorder[0], leftX,        topY,    mGraphics.TOP    | mGraphics.LEFT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 2, rightAnchorX, topY,    StaticObj.TOP_RIGHT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 1, leftX,        bottomY, StaticObj.BOTTOM_LEFT);
        g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 3, rightAnchorX, bottomY, StaticObj.BOTTOM_RIGHT);

        // Top-centre decoration
        g.drawImage(GameCanvas.imgBorder[2], x + w / 2, y - 7, StaticObj.TOP_CENTER);
    }

    // =========================================================================
    // Input / UI elements
    // =========================================================================

    public void paintInputTf(mGraphics g, bool isz, int x, int y, int w, int h,
                             int xText, int yText, string text)
    {
        g.setColor(0);
        drawTfRegions(g, isz, x, y, w);

        // Apply clip then draw text
        g.setClip(x + 3, y + 1, w - 4, h - 4);
        mFont.tahoma_8b.drawString(g, text, xText, yText - 3, 0);
    }

    public void paintInputTf_new(mGraphics g, bool isz, int x, int y, int w, int h,
                                 int xText, int yText, string text)
    {
        g.setColor(0);
        drawTfRegions(g, isz, x, y, w);

        // No clip — draws text freely
        mFont.tahoma_8b.drawString(g, text, xText, yText - 3, 0);
    }

    /// <summary>Shared region-draw logic for both paintInputTf variants.</summary>
    private void drawTfRegions(mGraphics g, bool focused, int x, int y, int w)
    {
        int srcY0 = focused ? 81  : 0;    // left-cap source Y
        int srcY1 = focused ? 108 : 27;   // middle source Y
        int srcY2 = focused ? 135 : 54;   // right-cap source Y

        g.drawRegion(GameScr.imgTf, 0, srcY0, 29, 27, 0, x,           y, 0);
        g.drawRegion(GameScr.imgTf, 0, srcY2, 29, 27, 0, x + w - 29,  y, 0);
        g.drawRegion(GameScr.imgTf, 0, srcY1, 29, 27, 0, x + w - 58,  y, 0);

        int midTiles = (w - 58) / 29;
        for (int i = 0; i < midTiles; i++)
            g.drawRegion(GameScr.imgTf, 0, srcY1, 29, 27, 0, x + 29 + i * 29, y, 0);
    }

    public void paintInputDlg(mGraphics g, int x, int y, int w, int h,
                              string[] str, Image imgCapcha)
    {
        int frameY = (imgCapcha != null) ? y - imgCapcha.getHeight() : y;
        int frameH = (imgCapcha != null) ? h + imgCapcha.getHeight() : h;

        paintFrame(x, frameY, w, frameH, g);

        if (imgCapcha != null)
            g.drawImage(imgCapcha, x + w / 2, y + h / 2 - 4, mGraphics.HCENTER | mGraphics.BOTTOM);

        int lineH  = mFont.tahoma_8b.getHeight();
        int startY = y + 20 - lineH - (imgCapcha != null ? imgCapcha.getHeight() : 0);

        for (int i = 0; i < str.Length; i++)
            mFont.tahoma_8b.drawString(g, str[i], x + w / 2, startY + i * lineH, 2);
    }

    // =========================================================================
    // Menu / selection helpers
    // =========================================================================

    public void paintBackMenu(mGraphics g, int x, int y, int w, int h, bool isz)
    {
        if (isz)
        {
            g.setColor(16646144);
            g.fillRoundRect(x, y, w, h, 10, 10);
            g.setColor(16770612);
        }
        else
        {
            g.setColor(16775097);
            g.fillRoundRect(x, y, w, h, 10, 10);
            // colour already set above
        }
        g.fillRoundRect(x + 3, y + 3, w - 6, h - 6, 10, 10);
    }

    public void paintSelect(mGraphics g, int x, int y, int w, int h)
    {
        g.setColor(16774843);
        g.fillRect(x, y, w, h);
    }

    public void paintSellectBoard(mGraphics g, int x, int y, int w, int h)
    {
        g.drawImage(imgSelectBoard, x - 7, y, 0);
    }

    public void paintSellectedShop(mGraphics g, int x, int y, int w, int h)
    {
        g.setColor(16777215);
        g.drawRect(x,     y,     40, 40);
        g.drawRect(x + 1, y + 1, 38, 38);
    }

    // =========================================================================
    // List / scroll helpers
    // =========================================================================

    public void paintMsgBG(mGraphics g, int x, int y, int w, int h,
                           string title, string subTitle, string check)
    {
        g.setClip(x, y, w, h);
        g.setColor(5215093);
        g.fillRect(x, y, w - 1, h - 1);
        g.setColor(16777215);
        g.drawRect(x, y, w - 1, h - 1);
        g.setColor(3502080);
        g.fillRect(x + 1, y + 25, w - 2, mScreen.ITEM_HEIGHT);
        mFont.tahoma_8b.drawString(g, subTitle,           x + 10,              y + 28, 0);
        mFont.tahoma_8b.drawString(g, check,  x + GameCanvas.w - 45, y + 28, 2);
    }

    public void paintDefaultScrList(mGraphics g, string title, string subTitle, string check)
    {
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        paintDefaultBg(g);
        g.setColor(16770612);
        g.fillRect(0, 25, GameCanvas.w, mScreen.ITEM_HEIGHT);
        mFont.tahoma_8b.drawString(g, subTitle, 10,                    28, 0);
        mFont.tahoma_8b.drawString(g, check,    GameCanvas.w - 20, 28, 2);
    }

    public void paintScroll(mGraphics g, int x, int y, int h)
    {
        g.setColor(3847752);
        g.fillRect(x, y, 4, h);
    }

    public void paintLineRoom(mGraphics g, int x, int y, int xTo, int yTo)
    {
        g.setColor(16774843);
        g.drawLine(x, y, xTo, yTo);
    }

    public void paintCellContaint(mGraphics g, int x, int y, int w, int h, bool isz)
    {
        if (isz)
        {
            g.setColor(13132288);
            g.fillRect(x + 2, y + 2, w - 3, w - 3);
        }
        g.setColor(3502080);
        g.drawRect(x, y, w, w);
    }

    // =========================================================================
    // Check / tick / message icons
    // =========================================================================

    public void paintCheck(mGraphics g, int x, int y, int index)
    {
        g.drawImage(imgTick[1], x, y, 3);
        if (index == 1)
            g.drawImage(imgTick[0], x + 1, y - 3, 3);
    }

    public void paintImgMsg(mGraphics g, int x, int y, int index)
    {
        g.drawImage(imgMsg[index], x, y, 0);
    }

    public void paintCheckPass(mGraphics g, int x, int y, bool check, bool focus)
    {
        g.drawRegion(imgCheckPass, 0, check ? 14 : 0, 14, 14, 0, x - 2, y - 2, 0);
    }

    // =========================================================================
    // Logo / title / misc
    // =========================================================================

    public void paintLogo(mGraphics g, int x, int y)
    {
        g.drawImage(imgLogo, x, y, 3);
    }

    public void paintLogo(mGraphics g)
    {
        g.setColor(8916494);
        g.fillRect(0, 0, GameCanvas.w, GameCanvas.h);
        g.drawImage(imgLogo,
                    GameCanvas.instance.getWidth()  >> 1,
                    GameCanvas.instance.getHeight() >> 1,
                    3);
    }

    public void paintTitleBoard(mGraphics g, int roomId)
    {
        paintDefaultBg(g);
    }

    public void paintTextLogin(mGraphics g, bool isRes)
    {
        int offset = (!isRes && GameCanvas.h <= 240) ? 15 : 0;
        mFont.tahoma_7b_white.drawString(g, mResources.LOGINLABELS[0], GameCanvas.hw, GameCanvas.hh + 60 - offset, 2);
        mFont.tahoma_7b_white.drawString(g, mResources.LOGINLABELS[1], GameCanvas.hw, GameCanvas.hh + 73 - offset, 2);
    }

    public void paintHotline(mGraphics g, string number) { }
    public void paintIconMainMenu(mGraphics g, int x, int y, bool isz, bool isSe, int i, int wStr) { }
    public void doSelect(int focus) { }

    // =========================================================================
    // Queries / accessors
    // =========================================================================

    public int[] getColorMsg() => color;

    public int isRegisterUsingWAP() => 0;

    public string getCard() => "/vmg/card.on";

    public string getUrlUpdateGame() =>
        "http://wap.teamobi.com?info=checkupdate&game=3&version=2.5.1&provider=" + GameMidlet.userProvider;
}
