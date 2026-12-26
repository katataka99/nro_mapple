namespace W4
{
using System;
using UnityEngine;

/// <summary>
/// UI Phúc Lợi — chỉ vẽ và xử lý input. Data đến từ server qua Service/Controller.
///
/// Sub type:
///   0 = exchange   (đổi thưởng, mua nhiều lần)
///   1 = one-time   (mua 1 lần, sequential)
///   2 = rolling    (giới hạn theo ngày/tuần/tháng)
///   3 = online-time welfare (phúc lợi giờ chơi, nhận theo mốc giờ, không trừ timeOnline)
/// </summary>
public static class PhucLoi
{
    // ─── Data Models ──────────────────────────────────────────────────────────

    public class CurrencyReward { public int iconId, amount; }

    public class Package
    {
        public string          name;
        public string          desc;
        public string          descPurchased;
        public int             price;
        public int             value;          // base reward (exchange type)
        public bool            purchased;      // soldOut flag từ server
        public int             buyCount;
        public int             currentLimit;
        public bool            canBuy = true;
        public long            remainingMs;
        public CurrencyReward[] currencies;
        public Item[]           items;
    }

    public class SubTab
    {
        public string    title;
        public int       type;           // 0=exchange, 1=one-time, 2=rolling
        public int       packageIcon;
        public Package[] packages;
    }

    public class Tab
    {
        public string   title;
        public SubTab[] subTabs;
    }

    // ─── State ───────────────────────────────────────────────────────────────

    static Tab[]   _tabs      = Array.Empty<Tab>();
    static int     _tabIdx, _subIdx;
    static bool    _expanded;
    static int     _focusRow = -1, _focusSlot = -1;
    static bool    _isLoading;
    static long    _balance;
    static long    _onlineMs;
    static long    _depositMonth;
    static long    _depositTotal;

    // Spin wheel fields
    static bool    _isSpinning;
    static int[]   _wonSlots;
    static int     _wonIndexPointer;
    static int     _spinSlotHighlight;
    static int     _spinStepsRemaining;
    static int     _spinDelay;
    static int     _spinDelayTimer;
    static int     _targetSlot;

    static readonly Scroll _leftScroll  = new Scroll();
    static readonly Scroll _rightScroll = new Scroll();
    static readonly IActionListener _listener = new BuyListener();

    // ─── Layout constants ─────────────────────────────────────────────────────

    static int TabH  => GameScr.imgLbtn?.getHeight() ?? 26;
    static int TabW  => GameScr.imgLbtn?.getWidth()  ?? 70;
    static int SubH  => Math.Max(1, (int)(TabH * 39f / 42f));
    static int SubW  => Math.Max(1, (int)(TabW * 126f / 138f));

    const int SlotW  = 23;
    const int SlotWE = 29;   // exchange slot lớn hơn
    const int ItemH  = 51;
    const int Pad    = 4;

    // ─── Init ─────────────────────────────────────────────────────────────────

    public static void resetState()
    {
        _tabs      = Array.Empty<Tab>();
        _tabIdx    = _subIdx = 0;
        _expanded  = false;
        _focusRow  = _focusSlot = -1;
        _isLoading = true;
        _leftScroll.clear(); _rightScroll.clear();
        Service.gI().requestPhucLoi();
    }

    // ─── Server Handlers ──────────────────────────────────────────────────────

    public static void onMessage(Message msg)
    {
        try
        {
            switch (msg.reader().readByte())
            {
                case 2: onServerData(msg); break;
                case 4: onBuyResult(msg);  break;
            }
        }
        catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
    }

    static void onServerData(Message msg)
    {
        try
        {
            _balance = msg.reader().readLong();
            _onlineMs = msg.reader().readLong();
            _depositMonth = msg.reader().readLong();
            _depositTotal = msg.reader().readLong();

            int tabCount = msg.reader().readUnsignedByte();
            var tabs = new Tab[tabCount];
            for (int t = 0; t < tabCount; t++)
            {
                var tab   = new Tab { title = msg.reader().readUTF() };
                int sc    = msg.reader().readUnsignedByte();
                tab.subTabs = new SubTab[sc];
                for (int s = 0; s < sc; s++)
                {
                    var sub = new SubTab
                    {
                        title       = msg.reader().readUTF(),
                        type        = msg.reader().readByte(),
                        packageIcon = msg.reader().readInt()
                    };
                    int pc    = msg.reader().readUnsignedByte();
                    sub.packages = new Package[pc];
                    for (int p = 0; p < pc; p++)
                        sub.packages[p] = readPackage(msg);
                    tab.subTabs[s] = sub;
                }
                tabs[t] = tab;
            }
            _tabs      = tabs;
            _expanded  = _tabs.Length > 0;
            _isLoading = false;
        }
        catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
    }

    static void onBuyResult(Message msg)
    {
        try
        {
            GameCanvas.endDlg();
            if (msg.reader().readUnsignedByte() == 0)
            {
                GameCanvas.startOKDlg(msg.reader().readUTF());
                return;
            }

            _balance = msg.reader().readLong();
            _onlineMs = msg.reader().readLong();
            _depositMonth = msg.reader().readLong();
            _depositTotal = msg.reader().readLong();
            int tIdx = msg.reader().readByte();
            int sIdx = msg.reader().readByte();
            int pIdx = msg.reader().readByte();

            var pkg = TryGetPackage(tIdx, sIdx, pIdx);
            if (pkg != null) applyBuyResultState(msg, pkg);

            var sub = (tIdx >= 0 && tIdx < _tabs.Length && _tabs[tIdx]?.subTabs != null && sIdx >= 0 && sIdx < _tabs[tIdx].subTabs.Length)
                ? _tabs[tIdx].subTabs[sIdx]
                : null;
            if (sub != null && sub.type == 6)
            {
                int wonCount = msg.reader().readUnsignedByte();
                int[] wonSlots = new int[wonCount];
                for (int i = 0; i < wonCount; i++)
                {
                    wonSlots[i] = msg.reader().readUnsignedByte();
                }
                StartSpinAnimation(wonSlots);
            }

            if (sub != null && ShouldRefreshAfterBuy(sub.type))
            {
                _isLoading = true;
                Service.gI().requestPhucLoi();
            }

            Sound.play(Sound.MBClick, 0.5f);
        }
        catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
    }

    // ─── Message Read Helpers ─────────────────────────────────────────────────

    /**
     * Đọc toàn bộ một Package từ message — Action 2 (sendPhucLoiData).
     * Thứ tự server ghi: name, desc, descP, price, base,
     *                    soldOut, buyCount, limit, canBuy, remainingMs,
     *                    [currencies], [items]
     */
    static Package readPackage(Message msg)
    {
        var pkg = new Package
        {
            name          = msg.reader().readUTF(),
            desc          = msg.reader().readUTF(),
            descPurchased = msg.reader().readUTF(),
            price         = msg.reader().readInt(),
            value         = msg.reader().readInt(),   // base reward
            purchased     = msg.reader().readBoolean(),
            buyCount      = msg.reader().readInt(),
            currentLimit  = msg.reader().readInt(),
            canBuy        = msg.reader().readBoolean(),
            remainingMs   = msg.reader().readLong(),
        };

        int cc = msg.reader().readUnsignedByte();
        pkg.currencies = new CurrencyReward[cc];
        for (int c = 0; c < cc; c++)
            pkg.currencies[c] = new CurrencyReward
            {
                iconId = msg.reader().readInt(),
                amount = msg.reader().readInt()
            };

        int ic    = msg.reader().readUnsignedByte();
        pkg.items = new Item[ic];
        for (int i = 0; i < ic; i++)
            pkg.items[i] = readItem(msg);

        return pkg;
    }

    /**
     * Cập nhật state của package sau khi mua — Action 4 (sendBuyResult).
     * Thứ tự server ghi (writePackageHeader không gửi name/price lại):
     *   name(skip), desc(skip), descP(skip), price(skip), base→value,
     *   soldOut→purchased, buyCount, limit, canBuy, remainingMs
     * Sau đó writePackageHeader dừng — desc/descP đã được ghi ở đầu header
     * nên client chỉ cần đọc đúng từ value trở đi.
     *
     * Thực tế writePackageHeader ghi: name,desc,descP,price,base,soldOut,buyCount,limit,canBuy,remainingMs
     * Client đã có pkg nên bỏ qua name/desc/descP/price, chỉ đọc 6 field còn lại.
     */
    static void applyBuyResultState(Message msg, Package pkg)
    {
        // Server gọi writePackageHeader → ghi đủ: name,desc,descP,price,base,soldOut,buyCount,limit,canBuy,remainingMs
        // Client đọc lại toàn bộ để đồng bộ desc mới (server có thể thay placeholder %c/%m)
        pkg.name          = msg.reader().readUTF();
        pkg.desc          = msg.reader().readUTF();
        pkg.descPurchased = msg.reader().readUTF();
        pkg.price         = msg.reader().readInt();
        pkg.value         = msg.reader().readInt();
        pkg.purchased     = msg.reader().readBoolean();
        pkg.buyCount      = msg.reader().readInt();
        pkg.currentLimit  = msg.reader().readInt();
        pkg.canBuy        = msg.reader().readBoolean();
        pkg.remainingMs   = msg.reader().readLong();
    }

    static Item readItem(Message msg)
    {
        var it      = new Item();
        short tplId = msg.reader().readShort();
        it.template = ItemTemplates.get(tplId);
        it.upgrade  = msg.reader().readByte();
        it.isLock   = msg.reader().readBoolean();
        it.expires  = msg.reader().readLong();
        it.sys      = msg.reader().readByte();

        int optCnt = msg.reader().readUnsignedByte();
        if (optCnt > 0)
        {
            it.options = new MyVector();
            for (int o = 0; o < optCnt; o++)
                it.options.addElement(new ItemOption(msg.reader().readUnsignedByte(), msg.reader().readInt()));
        }
        it.quantity = msg.reader().readUnsignedShort();
        return it;
    }

    static bool ShouldRefreshAfterBuy(int type)
    {
        return type == 1 || type == 2 || type == 3 || type == 4 || type == 5;
    }

    // ─── Paint ───────────────────────────────────────────────────────────────

    public static void paint(mGraphics g)
    {
        if (!GameScr.isPaintPhucLoi) return;

        int lx = GameScr.popupX + 6, ly = GameScr.popupY + 10;
        int clipH = GameScr.popupH - 16;
        int sepX  = lx + TabW + 6;

        PaintBg(g);
        _leftScroll.setStyle(CalcLeftHeight(), 1, lx, ly, TabW + 8, clipH, true, 1);
        PaintSep(g, sepX);
        PaintLeft(g, lx, ly, clipH);
        PaintRight(g, sepX);
    }

    static void PaintBg(mGraphics g)
    {
        GameScr.resetTranslate(g);
        GameCanvas.paintz.paintFrame(GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH, g);
        GameScr.paintTitle2(g, "Nạp tiền", GameScr.popupX + GameScr.popupW / 2, GameScr.popupY);
    }

    static void PaintSep(mGraphics g, int x)
    {
        g.setColor(3355446);
        g.fillRect(x, GameScr.popupY + 6, 1, GameScr.popupH - 12);
    }

    static void PaintLeft(mGraphics g, int lx, int ly, int clipH)
    {
        _leftScroll.setClip(g, lx, ly, TabW + 8, clipH);
        int y = ly;

        if (_isLoading) { GameCanvas.paintShukiren(lx + (TabW + 8) / 2, ly + 30, g, false); return; }

        for (int i = 0; i < _tabs.Length; i++)
        {
            DrawBtn(g, lx, y, TabW, TabH, _tabs[i].title, false, mFont.tahoma_7b_white);
            y += TabH + 2;
            if (_expanded && _tabIdx == i && _tabs[i].subTabs != null)
                for (int j = 0; j < _tabs[i].subTabs.Length; j++)
                {
                    DrawBtnScale(g, lx + 8, y, SubW, SubH, _tabs[i].subTabs[j].title,
                                 _subIdx == j, mFont.tahoma_7_white);
                    y += SubH + 1;
                }
        }
    }

    static void PaintRight(mGraphics g, int sepX)
    {
        GameScr.resetTranslate(g);
        if (_isLoading || _tabs.Length == 0) return;

        var sub = CurrentSub();
        if (sub == null) return;

        int vx = sepX + 3, vy = GameScr.popupY + 13;
        int vw = GameScr.popupW - (sepX - GameScr.popupX) - 5;
        int vh = Math.Max(0, GameScr.popupH - 16);

        string topRight = sub.type == 3
            ? "Giờ chơi : " + FormatOnlineTime(_onlineMs)
            : sub.type == 4
                ? "Nạp tháng : " + NinjaUtil.numberToString(_depositMonth.ToString())
                : sub.type == 5
                    ? "Tổng nạp : " + NinjaUtil.numberToString(_depositTotal.ToString())
                    : "Số dư : " + NinjaUtil.numberToString(_balance.ToString());
        mFont.tahoma_7_white.drawString2(g, topRight,
            GameScr.popupX + GameScr.popupW - 3, GameScr.popupY, mFont.RIGHT, 6.2f);

        switch (sub.type)
        {
            case 0:
                PaintPackageRows(g, sub, vx, vy, vw, vh, isExchange: true);
                break;
            case 1:
            case 2:
            case 3:
            case 4:
            case 5:
                PaintPackageRows(g, sub, vx, vy, vw, vh, isExchange: false);
                PaintSlotHighlight(g, sub, vx, vy);
                break;
            case 6:
                PaintLuckySpinWheel(g, sub, vx, vy, vw, vh);
                break;
            default:
                int rx = sepX + 12;
                mFont.tahoma_7b_white.drawString(g, _tabs[_tabIdx].title ?? "", rx, GameScr.popupY + 16, mFont.LEFT);
                mFont.tahoma_7_white .drawString(g, sub.title ?? "",            rx, GameScr.popupY + 30, mFont.LEFT);
                break;
        }
    }

    // ─── Unified Package Row Painter ──────────────────────────────────────────

    /**
     * Vẽ danh sách package.
     * isExchange=true → layout exchange (icon lớn bên phải, 2 dòng text).
     * isExchange=false → layout package (slot nhỏ phía dưới, nút mua, highlight).
     */
    static void PaintPackageRows(mGraphics g, SubTab sub, int lx, int ly, int lw, int lh, bool isExchange)
    {
        if (sub.packages == null) return;
        int cw = lw - 4;
        _rightScroll.setStyle(sub.packages.Length, ItemH, lx, ly, lw, lh, true, 1);
        _rightScroll.setClip(g, lx, ly, lw, lh);

        for (int i = 0; i < sub.packages.Length; i++)
        {
            int relY = i * ItemH - _rightScroll.cmy;
            if (relY + ItemH < 0 || relY > lh) continue;

            var pkg  = sub.packages[i];
            int rowY = ly + i * ItemH;
            int cx   = lx + 2;
            int bx   = cx + cw - Pad - SubW;
            int by   = rowY + (ItemH - SubH) / 2;

            // Nền row
            g.setColor(1381656);  g.fillRect(cx, rowY + 2, cw, ItemH - 5);
            g.setColor(3355446); g.drawRect(cx, rowY + 2, cw, ItemH - 5);

            if (isExchange)
                PaintExchangeRow(g, sub, pkg, cx, rowY, cw, bx, by);
            else
                PaintPackageRow(g, sub, pkg, cx, rowY, cw, bx, by);
        }
        GameScr.resetTranslate(g);
    }

    /** Nội dung row cho type exchange (type 0). */
    static void PaintExchangeRow(mGraphics g, SubTab sub, Package pkg,
                                 int cx, int rowY, int cw, int bx, int by)
    {
        // Nút mua (luôn active với exchange)
        bool hold = GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(bx, by, SubW, SubH);
        DrawBtnScale(g, bx, by, SubW, SubH, "Mua", hold, mFont.tahoma_7_white);

        // Icon reward lớn
        int rx = bx - SlotWE - 6, ry = rowY + (ItemH - SlotWE) / 2;
        DrawSlot(g, rx, ry, SlotWE, sub.packageIcon, mSystem.FormatCompactMoney(pkg.value));

        // Tên + desc
        int tx = cx + Pad + 2, maxW = rx - (cx + Pad + 2) - 5;
        int fh = mFont.tahoma_7_white.getHeight();
        mFont.tahoma_7_yellow.drawString(g, Trunc(mFont.tahoma_7_yellow, pkg.name, maxW),
                                         tx, rowY + ItemH / 2 - fh - 1, 0);

        // Type 0: đã mua đủ limit thì chuyển sang descPurchased + màu grey
        bool maxed      = pkg.currentLimit > 0 && pkg.buyCount >= pkg.currentLimit;
        string descLine = maxed ? pkg.descPurchased : pkg.desc;
        mFont font2     = maxed ? mFont.tahoma_7_grey : mFont.tahoma_7_green2;
        if (!string.IsNullOrEmpty(descLine))
            font2.drawString2(g, Trunc(font2, descLine, maxW), tx, rowY + ItemH / 2 + 1, 0, 6.2f);
    }

    /** Nội dung row cho type package (type 1 & 2). */
    static void PaintPackageRow(mGraphics g, SubTab sub, Package pkg,
                                int cx, int rowY, int cw, int bx, int by)
    {
        // Nút mua/nhận
        bool soldOut = IsSoldOut(sub, pkg);
        bool locked  = (sub.type == 1 || sub.type == 2 || sub.type == 3 || sub.type == 4 || sub.type == 5) && !pkg.canBuy;
        bool isClaimType = (sub.type == 3 || sub.type == 4 || sub.type == 5);

        if (isClaimType)
        {
            if (soldOut)
                mFont.tahoma_7_yellow.drawString(g, "Đã nhận", bx + SubW / 2 + 3,
                                                 by + (SubH - mFont.tahoma_7_yellow.getHeight()) / 2, mFont.CENTER);
            else if (locked)
                DrawBtnScale(g, bx, by, SubW, SubH, "Nhận", false, mFont.tahoma_7_grey);
            else
            {
                bool hold = GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(bx, by, SubW, SubH);
                DrawBtnScale(g, bx, by, SubW, SubH, "Nhận", hold, mFont.tahoma_7_white);
            }
        }
        else
        {
            if (soldOut && sub.type != 2)
                mFont.tahoma_7_yellow.drawString(g, "Đã mua", bx + SubW / 2 + 3,
                                                 by + (SubH - mFont.tahoma_7_yellow.getHeight()) / 2, mFont.CENTER);
            else if (soldOut || locked)
                DrawBtnScale(g, bx, by, SubW, SubH, "Mua", false, mFont.tahoma_7_grey);
            else
            {
                bool hold = GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(bx, by, SubW, SubH);
                DrawBtnScale(g, bx, by, SubW, SubH, "Mua", hold, mFont.tahoma_7_white);
            }
        }

        // Tiêu đề
        string title  = BuildPackageTitle(sub, pkg);
        int tx = cx + Pad + 2, titleMaxW = bx - tx - 5;
        int ty = rowY + Pad + 2;
        mFont.tahoma_7_yellow.drawString(g, Trunc(mFont.tahoma_7_yellow, title, titleMaxW), tx, ty, 0);

        // Slots: currencies rồi items
        int slotY = ty + mFont.tahoma_7_white.getHeight() + 3, slotIdx = 0;
        if (pkg.currencies != null)
            foreach (var c in pkg.currencies)
                DrawSlot(g, tx + slotIdx++ * (SlotW + 3), slotY, SlotW,
                         c.iconId, mSystem.FormatCompactMoney(c.amount));
        if (pkg.items != null)
            foreach (var it in pkg.items)
            {
                if (it?.template == null) { slotIdx++; continue; }
                if (GameCanvas.gameTick % 6 == 0)
                {
                    it.indexFrame = (it.indexFrame + 1) % 3;
                }
                DrawSlot(g, tx + slotIdx++ * (SlotW + 3), slotY, SlotW,
                         it.template.iconID, it.quantity > 1 ? it.quantity.ToString() : null, it.indexFrame);
            }
    }

    // ─── Slot Highlight ───────────────────────────────────────────────────────

    static void PaintSlotHighlight(mGraphics g, SubTab sub, int lx, int ly)
    {
        if (_focusRow < 0 || _focusSlot < 0) return;
        int rowY  = ly + _focusRow * ItemH - _rightScroll.cmy;
        int tx    = lx + 2 + Pad + 2;
        int slotY = rowY + Pad + 2 + mFont.tahoma_7_white.getHeight() + 3;
        int sx    = tx + _focusSlot * (SlotW + 3);
        g.setColor(0xFFFFFF);
        g.drawRect(sx - 1, slotY - 1, SlotW + 2, SlotW + 2);
    }

    // ─── Draw Primitives ──────────────────────────────────────────────────────

    static void DrawBtn(mGraphics g, int x, int y, int w, int h, string text, bool focus, mFont font)
    {
        var img = focus ? GameScr.imgLbtnFocus : GameScr.imgLbtn;
        if (img != null) g.drawImage(img, x, y, 0);
        else { g.setColor(focus ? 0xB8A86A : 0x6B5B35); g.fillRect(x, y, w, h); }
        font.drawString(g, text, x + w / 2 + 2, y + (h - font.getHeight()) / 2, mFont.CENTER);
    }

    static void DrawBtnScale(mGraphics g, int x, int y, int w, int h, string text, bool focus, mFont font)
    {
        var img = focus ? GameScr.imgLbtnFocus : GameScr.imgLbtn;
        if (img != null) g.drawImageScale(img, x, y, w, h, 0);
        else { g.setColor(focus ? 0xB8A86A : 0x6B5B35); g.fillRect(x, y, w, h); }
        font.drawString(g, text, x + w / 2 + 2, y + (h - font.getHeight()) / 2, mFont.CENTER);
    }

    static void DrawSlot(mGraphics g, int x, int y, int w, int iconId, string label, int indexFrame = 0)
    {
        g.setColor(1184276);     g.fillRect(x, y, w, w);
        g.setColor(3355446); g.drawRect(x, y, w, w);
        SmallImage.drawSmallImageNew(g, iconId, x + w / 2, y + w / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, indexFrame);
        if (!string.IsNullOrEmpty(label))
        {
            int lw2 = mFont.number_yellow.getWidth(label);
            mFont.number_yellow.drawString(g, label, x + w - lw2 + 2, y + w - mFont.number_yellow.getHeight() + 2, 0);
        }
    }

    // ─── Input ───────────────────────────────────────────────────────────────

    public static void updateKey()
    {
        if (!GameScr.isPaintPhucLoi) return;
        UpdateSpin();
        if (_isSpinning)
        {
            GameCanvas.clearKeyHold();
            GameCanvas.clearKeyPressed();
            return;
        }
        if (_isLoading) { GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed(); return; }
        if (GameScr.isPaintItemInfo) { HandleItemInfoInput(); return; }
        if (GameCanvas.currentDialog != null || GameCanvas.menu.showMenu)
        { GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed(); return; }

        int lx = GameScr.popupX + 6, ly = GameScr.popupY + 10, clipH = GameScr.popupH - 16;
        int sepX = lx + TabW + 6;
        int vx   = sepX + 3, vy = GameScr.popupY + 13;
        int vw   = GameScr.popupW - (sepX - GameScr.popupX) - 5;
        int vh   = Math.Max(0, GameScr.popupH - 16);

        _leftScroll.setStyle(CalcLeftHeight(), 1, lx, ly, TabW + 8, clipH, true, 1);
        var sub = CurrentSub();
        if (sub?.packages != null)
            _rightScroll.setStyle(sub.packages.Length, ItemH, vx, vy, vw, vh, true, 1);

        var ls = _leftScroll.updateKey();
        if (GameCanvas.isTouch && ls.isFinish && ls.selected >= 0)
            HandleLeftTap(lx, ly, clipH);

        var rs = _rightScroll.updateKey();

        if (GameCanvas.isTouch && rs.isFinish)
            HandleRightTap(vx, vy, vw, vh);

        _leftScroll.updatecm();
        _rightScroll.updatecm();
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
    }

    static void HandleItemInfoInput()
    {
        if (GameCanvas.isTouch) GameScr.scrInfo.updateKey();
        bool tapOut = GameCanvas.isTouch && GameCanvas.isPointerJustRelease && GameCanvas.isPointerClick
                   && !GameCanvas.isPointerHoldIn(GameScr.inforX, GameScr.inforY, GameScr.inforW, GameScr.inforH);
        if (tapOut) CloseItemInfo();
        GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed();
    }

    static void HandleLeftTap(int lx, int ly, int clipH)
    {
        int px = GameCanvas.px, py = GameCanvas.py;
        if (px < lx || px > lx + TabW + 8 || py < ly || py > ly + clipH) return;

        int realY = py + _leftScroll.cmy, y = ly;
        for (int i = 0; i < _tabs.Length; i++)
        {
            if (realY >= y && realY < y + TabH) { OnTabTap(i); return; }
            y += TabH + 2;
            if (_expanded && _tabIdx == i && _tabs[i]?.subTabs != null)
                for (int j = 0; j < _tabs[i].subTabs.Length; j++)
                {
                    if (realY >= y && realY < y + SubH) { OnSubTap(j); return; }
                    y += SubH + 1;
                }
        }
    }

    static void OnTabTap(int i)
    {
        if (_tabIdx == i) _expanded = !_expanded;
        else { _tabIdx = i; _expanded = true; _subIdx = 0; }
        ClearFocus(); Sound.play(Sound.MBClick, 0.5f);
    }

    static void OnSubTap(int j)
    {
        _subIdx = j; ClearFocus(); Sound.play(Sound.MBClick, 0.5f);
    }

    static void HandleRightTap(int lx, int ly, int lw, int lh)
    {
        if (GameCanvas.px < lx || GameCanvas.px > lx + lw || GameCanvas.py < ly || GameCanvas.py > ly + lh) return;

        var sub = CurrentSub();
        if (sub?.packages == null) return;

        if (sub.type == 6)
        {
            HandleLuckySpinTap(sub, lx, ly, lw, lh);
            return;
        }

        int row = (GameCanvas.py + _rightScroll.cmy - ly) / ItemH;
        if (row < 0 || row >= sub.packages.Length) { CloseItemInfo(); return; }

        var pkg     = sub.packages[row];
        int rowScrY = ly + row * ItemH - _rightScroll.cmy;
        int cw      = lw - 4, cx = lx + 2;
        int bx      = cx + cw - Pad - SubW, by = rowScrY + (ItemH - SubH) / 2;

        // Tap nút Mua
        if (GameCanvas.px >= bx && GameCanvas.px <= bx + SubW &&
            GameCanvas.py >= by && GameCanvas.py <= by + SubH)
        {
            HandleBuyTap(sub, pkg, row);
            return;
        }

        // Tap slot item (chỉ type 1, 2, 3, 4, 5)
        if (sub.type == 1 || sub.type == 2 || sub.type == 3 || sub.type == 4 || sub.type == 5)
            HandleSlotTap(sub, pkg, row, cx, rowScrY);
        else
            CloseItemInfo();
    }

    static void HandleBuyTap(SubTab sub, Package pkg, int row)
    {
        bool soldOut = IsSoldOut(sub, pkg);
        if (soldOut)
        {
            // type 2: cooldown habis → server tự kiểm tra lại
            if (sub.type == 2) { GameCanvas.msgdlg.pleasewait(); Service.gI().requestPhucLoiBuy(_tabIdx, _subIdx, row); }
            return;
        }
        if ((sub.type == 1 || sub.type == 2) && !pkg.canBuy)
        {
            if (pkg.remainingMs > 0)
            {
                long remainMs = pkg.remainingMs;
                long remainH = (remainMs + 3600000L - 1L) / 3600000L;
                GameCanvas.startOKDlg("Chưa đủ điều kiện. Còn thiếu " + remainH + " giờ.");
            }
            else
            {
                GameCanvas.startOKDlg("Chưa đủ điều kiện để mua gói này.");
            }
            return;
        }

        if (sub.type == 3 || sub.type == 4 || sub.type == 5)
        {
            if (!pkg.canBuy)
            {
                if (pkg.remainingMs > 0)
                {
                    if (sub.type == 3)
                    {
                        long remainMs = pkg.remainingMs;
                        long remainH = (remainMs + 3600000L - 1L) / 3600000L;
                        GameCanvas.startOKDlg("Chưa đủ giờ chơi. Còn thiếu " + remainH + " giờ.");
                    }
                    else
                    {
                        GameCanvas.startOKDlg("Chưa đủ điều kiện. Còn thiếu " + pkg.remainingMs + " Coin.");
                    }
                }
                else
                {
                    GameCanvas.startOKDlg("Chưa thể nhận gói này.");
                }
                return;
            }
            GameCanvas.startYesNoDlg(
                "Bạn có muốn nhận gói " + pkg.name + " này không ?",
                new Command(mResources.YES, _listener, 311300, new object[] { _tabIdx, _subIdx, row }),
                new Command(mResources.NO, GameCanvas.instance, 8882, null));
            return;
        }

        GameCanvas.startYesNoDlg(
            "Bạn có đồng ý mua gói " + pkg.name + " này không ?",
            new Command(mResources.YES, _listener, 311300, new object[] { _tabIdx, _subIdx, row }),
            new Command(mResources.NO,  GameCanvas.instance, 8882, null));
    }

    static void HandleSlotTap(SubTab sub, Package pkg, int row, int cx, int rowScrY)
    {
        int tx    = cx + Pad + 2;
        int slotY = rowScrY + Pad + 2 + mFont.tahoma_7_white.getHeight() + 3;
        int cc    = pkg.currencies?.Length ?? 0;

        if (pkg.currencies != null)
            for (int j = 0; j < pkg.currencies.Length; j++)
                if (HitSlot(tx + j * (SlotW + 3), slotY))
                {
                    _focusRow = row; _focusSlot = j;
                    var c    = pkg.currencies[j];
                    string name = c.iconId == 300010 ? "Xu" : c.iconId == 493 ? "Yên" : "Lượng";
                    GameCanvas.startOKDlg(name + ": " + NinjaUtil.numberToString(c.amount.ToString()));
                    return;
                }

        if (pkg.items != null)
            for (int j = 0; j < pkg.items.Length; j++)
            {
                var it = pkg.items[j];
                if (it?.template == null) continue;
                int si = cc + j;
                if (HitSlot(tx + si * (SlotW + 3), slotY))
                {
                    _focusRow = row; _focusSlot = si;
                    GameScr.phucLoiItemRectX = tx + si * (SlotW + 3);
                    GameScr.phucLoiItemRectY = slotY;
                    GameScr.phucLoiItemRectW = GameScr.phucLoiItemRectH = SlotW;
                    GameScr.gI().updateItemInfo(it.typeUI, it);
                    return;
                }
            }

        CloseItemInfo();
    }

    // ─── Utilities ────────────────────────────────────────────────────────────

    static bool HitSlot(int sx, int sy) =>
        GameCanvas.px >= sx && GameCanvas.px <= sx + SlotW &&
        GameCanvas.py >= sy && GameCanvas.py <= sy + SlotW;

    static void CloseItemInfo()
    {
        GameScr.isPaintItemInfo = false;
        GameScr.scrInfo.clear();
        ClearFocus();
    }

    static void ClearFocus() => _focusRow = _focusSlot = -1;

    static SubTab CurrentSub()
    {
        if (_tabs.Length == 0) return null;
        _tabIdx = Clamp(_tabIdx, 0, _tabs.Length - 1);
        var subs = _tabs[_tabIdx]?.subTabs;
        if (subs == null || subs.Length == 0) return null;
        _subIdx = Clamp(_subIdx, 0, subs.Length - 1);
        return subs[_subIdx];
    }

    static Package TryGetPackage(int tIdx, int sIdx, int pIdx)
    {
        if (tIdx < 0 || tIdx >= _tabs.Length)             return null;
        var subs = _tabs[tIdx]?.subTabs;
        if (subs == null || sIdx < 0 || sIdx >= subs.Length) return null;
        var pkgs = subs[sIdx]?.packages;
        if (pkgs == null || pIdx < 0 || pIdx >= pkgs.Length) return null;
        return pkgs[pIdx];
    }

    static int CalcLeftHeight()
    {
        int total = _tabs.Length * (TabH + 2);
        if (_expanded && _tabIdx >= 0 && _tabIdx < _tabs.Length)
            total += (_tabs[_tabIdx]?.subTabs?.Length ?? 0) * (SubH + 1);
        return total;
    }

    static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

    /** Sold-out: type 2 dùng buyCount/limit; các type khác dùng flag purchased. */
    static bool IsSoldOut(SubTab sub, Package pkg)
    {
        if (pkg == null) return false;
        return sub?.type == 2
            ? pkg.currentLimit > 0 && pkg.buyCount >= pkg.currentLimit
            : pkg.purchased;
    }

    /** Tiêu đề package: type 2 hiển thị thêm (buyCount/limit). */
    static string BuildPackageTitle(SubTab sub, Package pkg)
    {
        if (pkg == null) return string.Empty;
        string name = pkg.name ?? string.Empty;
        return sub?.type == 2
            ? name + " - (" + pkg.buyCount + "/" + Math.Max(1, pkg.currentLimit) + ")"
            : name;
    }

    static string Trunc(mFont f, string s, int maxW)
    {
        if (s == null) return string.Empty;
        if (f.getWidth(s) <= maxW) return s;
        int ellW = f.getWidth("…"), lo = 1, hi = s.Length - 1, best = 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (f.getWidth(s.Substring(0, mid)) + ellW <= maxW) { best = mid; lo = mid + 1; }
            else hi = mid - 1;
        }
        return s.Substring(0, best) + "…";
    }

    static string FormatOnlineTime(long onlineMs)
    {
        if (onlineMs < 0) onlineMs = 0;
        long hours = onlineMs / 3600000L;
        return hours + " giờ";
    }

    // ─── Buy Listener ─────────────────────────────────────────────────────────

    class BuyListener : IActionListener
    {
        public void perform(int id, object p)
        {
            if (id != 311300) return;
            var arr = (object[])p;
            GameCanvas.msgdlg.pleasewait();
            Service.gI().requestPhucLoiBuy((int)arr[0], (int)arr[1], (int)arr[2]);
        }
    }

    // ─── Spin Wheel Helpers ───────────────────────────────────────────────────

    public static void StartSpinAnimation(int[] wonSlots)
    {
        _wonSlots = wonSlots;
        _wonIndexPointer = 0;
        TriggerNextSpin();
    }

    static void TriggerNextSpin()
    {
        if (_wonSlots == null || _wonIndexPointer >= _wonSlots.Length)
        {
            _isSpinning = false;
            return;
        }

        _targetSlot = _wonSlots[_wonIndexPointer];
        _isSpinning = true;

        int current = _spinSlotHighlight;
        int diff = _targetSlot - current;
        if (diff <= 0) diff += 28;
        _spinStepsRemaining = 56 + diff;

        _spinDelay = 1;
        _spinDelayTimer = 0;
    }

    public static void UpdateSpin()
    {
        if (!_isSpinning) return;

        _spinDelayTimer++;
        if (_spinDelayTimer >= _spinDelay)
        {
            _spinDelayTimer = 0;
            _spinSlotHighlight = (_spinSlotHighlight + 1) % 28;
            _spinStepsRemaining--;

            if (_spinStepsRemaining > 40) _spinDelay = 1;
            else if (_spinStepsRemaining > 20) _spinDelay = 2;
            else if (_spinStepsRemaining > 10) _spinDelay = 4;
            else if (_spinStepsRemaining > 5) _spinDelay = 8;
            else _spinDelay = 12;

            if (_spinStepsRemaining <= 0)
            {
                _wonIndexPointer++;
                if (_wonIndexPointer < _wonSlots.Length)
                {
                    TriggerNextSpin();
                }
                else
                {
                    _isSpinning = false;
                    ShowWonRewardsDialog();
                }
            }
        }
    }

    static void ShowWonRewardsDialog()
    {
        if (_wonSlots == null || _wonSlots.Length == 0) return;
        var sub = CurrentSub();
        if (sub?.packages == null) return;

        string msg = "Chúc mừng bạn đã nhận được:\n";
        for (int i = 0; i < _wonSlots.Length; i++)
        {
            int idx = _wonSlots[i];
            if (idx >= 0 && idx < sub.packages.Length)
            {
                var pkg = sub.packages[idx];
                msg += "- " + pkg.name + "\n";
            }
        }
        GameCanvas.startOKDlg(msg);
    }

    static void GetSlotColRow(int index, out int col, out int row)
    {
        if (index >= 0 && index <= 9)
        {
            col = index;
            row = 0;
        }
        else if (index >= 10 && index <= 13)
        {
            col = 9;
            row = index - 9;
        }
        else if (index >= 14 && index <= 23)
        {
            col = 23 - index;
            row = 5;
        }
        else
        {
            col = 0;
            row = 27 - index + 1;
        }
    }

    static void PaintLuckySpinWheel(mGraphics g, SubTab sub, int vx, int vy, int vw, int vh)
    {
        if (sub.packages == null) return;

        for (int i = 0; i < 28; i++)
        {
            int col, row;
            GetSlotColRow(i, out col, out row);

            int x = vx + col * (SlotW + 2);
            int y = vy + row * (SlotW + 2);

            g.setColor(1184276);
            g.fillRect(x, y, SlotW, SlotW);
            g.setColor(3355446);
            g.drawRect(x, y, SlotW, SlotW);

            if (i < sub.packages.Length)
            {
                var pkg = sub.packages[i];
                if (pkg.currencies != null && pkg.currencies.Length > 0)
                {
                    var c = pkg.currencies[0];
                    SmallImage.drawSmallImageNew(g, c.iconId, x + SlotW / 2, y + SlotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, 0);
                    if (c.amount > 1)
                    {
                        string lbl = mSystem.FormatCompactMoney(c.amount);
                        int lw = mFont.number_yellow.getWidth(lbl);
                        mFont.number_yellow.drawString(g, lbl, x + SlotW - lw + 2, y + SlotW - mFont.number_yellow.getHeight() + 2, 0);
                    }
                }
                else if (pkg.items != null && pkg.items.Length > 0)
                {
                    var it = pkg.items[0];
                    if (it?.template != null)
                    {
                        if (GameCanvas.gameTick % 6 == 0)
                        {
                            it.indexFrame = (it.indexFrame + 1) % 3;
                        }
                        SmallImage.drawSmallImageNew(g, it.template.iconID, x + SlotW / 2, y + SlotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, it.indexFrame);
                        if (it.quantity > 1)
                        {
                            string lbl = it.quantity.ToString();
                            int lw = mFont.number_yellow.getWidth(lbl);
                            mFont.number_yellow.drawString(g, lbl, x + SlotW - lw + 2, y + SlotW - mFont.number_yellow.getHeight() + 2, 0);
                        }
                    }
                }
            }

            if (_isSpinning && i == _spinSlotHighlight)
            {
                g.setColor(0xFFFF00);
                g.drawRect(x - 1, y - 1, SlotW + 2, SlotW + 2);
                g.drawRect(x - 2, y - 2, SlotW + 4, SlotW + 4);
            }
        }

        int cx = vx + 1 * (SlotW + 2);
        int cy = vy + 1 * (SlotW + 2);
        int cw = 8 * SlotW + 7 * 2;
        int ch = 4 * SlotW + 3 * 2;

        g.setColor(14666676);
        g.fillRect(cx, cy, cw, ch);
        g.setColor(9132587);
        g.drawRect(cx, cy, cw, ch);

        int fee = sub.packages.Length > 0 ? sub.packages[0].price : 100000;
        string feeText = "Phi " + NinjaUtil.numberToString(fee.ToString()) + " Xu";
        mFont.tahoma_7b_white.drawString(g, feeText, cx + cw / 2, cy + 8, mFont.CENTER);

        int iconX = cx + cw / 2 - SlotW / 2;
        int iconY = cy + 25;
        g.setColor(1184276);
        g.fillRect(iconX, iconY, SlotW, SlotW);
        g.setColor(3355446);
        g.drawRect(iconX, iconY, SlotW, SlotW);

        int previewIdx = _isSpinning ? _spinSlotHighlight : 0;
        if (previewIdx < sub.packages.Length)
        {
            var pkg = sub.packages[previewIdx];
            if (pkg.currencies != null && pkg.currencies.Length > 0)
            {
                var c = pkg.currencies[0];
                SmallImage.drawSmallImageNew(g, c.iconId, iconX + SlotW / 2, iconY + SlotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, 0);
            }
            else if (pkg.items != null && pkg.items.Length > 0)
            {
                var it = pkg.items[0];
                if (it?.template != null)
                {
                    SmallImage.drawSmallImageNew(g, it.template.iconID, iconX + SlotW / 2, iconY + SlotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, it.indexFrame);
                }
            }
        }

        int btnW = 55, btnH = 20;
        int btnY = cy + 55;
        int btnX1 = cx + cw / 4 - btnW / 2;
        int btnX10 = cx + 3 * cw / 4 - btnW / 2;

        bool hold1 = GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(btnX1, btnY, btnW, btnH);
        bool hold10 = GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(btnX10, btnY, btnW, btnH);

        DrawBtnScale(g, btnX1, btnY, btnW, btnH, "Quay x1", hold1, mFont.tahoma_7_white);
        DrawBtnScale(g, btnX10, btnY, btnW, btnH, "Quay x10", hold10, mFont.tahoma_7_white);

        string balanceText = "Xu: " + NinjaUtil.numberToString(_balance.ToString());
        mFont.tahoma_7_yellow.drawString(g, balanceText, cx + cw / 2, cy + ch - 12, mFont.CENTER);
    }

    static void HandleLuckySpinTap(SubTab sub, int lx, int ly, int lw, int lh)
    {
        if (_isSpinning) return;

        int vx = lx + 3, vy = GameScr.popupY + 13;

        for (int i = 0; i < 28; i++)
        {
            int col, row;
            GetSlotColRow(i, out col, out row);
            int sx = vx + col * (SlotW + 2);
            int sy = vy + row * (SlotW + 2);
            if (GameCanvas.px >= sx && GameCanvas.px <= sx + SlotW &&
                GameCanvas.py >= sy && GameCanvas.py <= sy + SlotW)
            {
                if (i < sub.packages.Length)
                {
                    var pkg = sub.packages[i];
                    if (pkg.items != null && pkg.items.Length > 0)
                    {
                        _focusRow = 0;
                        _focusSlot = i;
                        GameScr.phucLoiItemRectX = sx;
                        GameScr.phucLoiItemRectY = sy;
                        GameScr.phucLoiItemRectW = GameScr.phucLoiItemRectH = SlotW;
                        GameScr.gI().updateItemInfo(pkg.items[0].typeUI, pkg.items[0]);
                        return;
                    }
                    else if (pkg.currencies != null && pkg.currencies.Length > 0)
                    {
                        var c = pkg.currencies[0];
                        string name = c.iconId == 300010 ? "Xu" : c.iconId == 493 ? "Yên" : "Lượng";
                        GameCanvas.startOKDlg(name + ": " + NinjaUtil.numberToString(c.amount.ToString()));
                        return;
                    }
                }
            }
        }

        int cx = vx + 1 * (SlotW + 2);
        int cy = vy + 1 * (SlotW + 2);
        int cw = 8 * SlotW + 7 * 2;

        int btnW = 55, btnH = 20;
        int btnY = cy + 55;
        int btnX1 = cx + cw / 4 - btnW / 2;
        int btnX10 = cx + 3 * cw / 4 - btnW / 2;

        int fee = sub.packages.Length > 0 ? sub.packages[0].price : 100000;

        if (GameCanvas.px >= btnX1 && GameCanvas.px <= btnX1 + btnW &&
            GameCanvas.py >= btnY && GameCanvas.py <= btnY + btnH)
        {
            if (_balance < fee)
            {
                GameCanvas.startOKDlg("Ban khong du xu de tham gia");
                return;
            }
            GameCanvas.msgdlg.pleasewait();
            Service.gI().requestPhucLoiBuy(_tabIdx, _subIdx, 0);
            Sound.play(Sound.MBClick, 0.5f);
        }
        else if (GameCanvas.px >= btnX10 && GameCanvas.px <= btnX10 + btnW &&
                 GameCanvas.py >= btnY && GameCanvas.py <= btnY + btnH)
        {
            if (_balance < fee * 10)
            {
                GameCanvas.startOKDlg("Ban khong du xu de tham gia");
                return;
            }
            GameCanvas.msgdlg.pleasewait();
            Service.gI().requestPhucLoiBuy(_tabIdx, _subIdx, 1);
            Sound.play(Sound.MBClick, 0.5f);
        }
    }
}

}