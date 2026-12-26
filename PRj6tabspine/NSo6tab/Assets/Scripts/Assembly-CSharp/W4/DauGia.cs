namespace W4
{


using System;
using System.Text;

public class DauGiaEntryState
{
    public int  finishedAt;
    public bool iWon;
}

public class DauGiaEntry
{
    public ItemStands stand;
    public int        buyoutPrice;
    public int        stepPrice;
    public int        tabKind;
    public int        type;
    public bool       hasBid;
    public bool       isMyBid;
    public bool       isWaiting;
    public bool       moveToWorldIfNoBid;

    public DauGiaEntryState state;

    public bool HasBuyout()
    {
        return type != 1 && buyoutPrice > 0;
    }
}

public static class DauGiaScr
{
    // ── Hằng số ──────────────────────────────────────────────────────────────

    private static readonly string[] TABS = { "Gia Tộc", "Thế Giới", "Sự Kiện" };

    private const int TAB_H        = 20;
    private const int TAB_GAP      = 3;
    private const int POPUP_PAD_X  = 5;
    private const int ROW_ITEM_PAD = 2;
    private const int ICON_TEXT_GAP = 6;

    // Pre-computed từ TABS (hằng, chỉ tính 1 lần)
    private static readonly int _tabWConst;

    static DauGiaScr()
    {
        int maxLen = 0;
        for (int i = 0; i < TABS.Length; i++)
            if (TABS[i].Length > maxLen) maxLen = TABS[i].Length;
        _tabWConst = maxLen * 6 + 20;
    }

    // ── Trạng thái ───────────────────────────────────────────────────────────

    private static int    _tab;
    private static int    _rowSelect = -1;
    private static Scroll scrList    = new Scroll();
    private static bool   _isLoading;

    public static MyVector vClan  = new MyVector();
    public static MyVector vWorld = new MyVector();
    public static MyVector vEvent = new MyVector();
    public static int      profitLuong;
    public static int      _persistedTab;

    // ── Filtered view cache (fix B1: chỉ rebuild 1 lần/frame) ────────────────

    private static readonly MyVector _filteredView = new MyVector();
    private static bool _viewCacheValid;

    // ── Per-frame cache (fix R2, R3) ─────────────────────────────────────────

    private static int _frameNowSec;
    private static int _rowH;

    // ── Layout cache (fix R1) ────────────────────────────────────────────────

    private static int _tabBarY, _tabTextY, _tabStartX, _tabW;
    private static int _listY, _listClipH;
    private static int _frameLeft, _frameW;
    private static int _xstart, _colW;
    private static int _itemRectX, _itemRectY, _itemRectW, _itemRectH;
    private static int _filterCbX, _filterCbY, _filterCbW, _filterCbH;
    private static int _bottomTextY;
    private static int _prevPX, _prevPY, _prevPW, _prevPH, _prevZoom;

    // ── View state ───────────────────────────────────────────────────────────

    private static int  _viewFirst;
    private static int  _viewLast;
    private static int  _viewTotal;
    private static bool _filterOnlyMyBids;

    // ── String cache (fix G1-G6: zero-alloc paint) ───────────────────────────

    private static readonly StringBuilder _sb = new StringBuilder(64);
    private static string _cachedUng;
    private static int    _cachedMyLuong = int.MinValue;
    private static string _cachedMyLuongStr;

    // ── Menu listener ────────────────────────────────────────────────────────

    private static readonly IActionListener _menuListener = new MenuListener();

    private class MenuListener : IActionListener
    {
        public void perform(int id, object p)
        {
            switch (id)
            {
                case 311200: onCmdSelect();                                           break;
                case 311201: onCmdBid();                                              break;
                case 311202: onCmdBuyout();                                           break;
                case 311203: GameCanvas.endDlg(); DoBidConfirmed((DauGiaEntry)p);    break;
                case 311204: GameCanvas.endDlg(); DoBuyoutConfirmed((DauGiaEntry)p); break;
            }
        }
    }


    public static void resetState()
    {
        _tab            = _persistedTab;
        _rowSelect      = -1;
        _viewCacheValid = false;
        scrList.clear();
        _isLoading      = true;
        RefreshCommands();
        Service.gI().requestAuctionList(_tab); //DauGia.cs – yêu cầu danh sách tab hiện tại
    }

    public static void setLoading(bool isLoading) => _isLoading = isLoading;

    public static void clearLists()
    {
        vClan.removeAllElements();
        vWorld.removeAllElements();
        vEvent.removeAllElements();
        _viewCacheValid = false;
    }

    public static DauGiaEntry GetSelected()
    {
        MyVector v = CurListView();
        if (_rowSelect < 0 || _rowSelect >= v.size()) return null;
        return (DauGiaEntry)v.elementAt(_rowSelect);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static MyVector CurList()
    {
        if (_tab == 0) return vClan;
        if (_tab == 1) return vWorld;
        return vEvent;
    }

    /// <summary>
    /// [Fix B1] Trả về view đã filter. Cache kết quả, chỉ rebuild 1 lần/frame.
    /// </summary>
    private static MyVector CurListView()
    {
        MyVector raw = CurList();
        if (!_filterOnlyMyBids) return raw;

        if (_viewCacheValid) return _filteredView;

        _filteredView.removeAllElements();
        if (raw != null)
        {
            for (int i = 0, n = raw.size(); i < n; i++)
            {
                DauGiaEntry e = (DauGiaEntry)raw.elementAt(i);
                if (e != null && e.isMyBid)
                    _filteredView.addElement(e);
            }
        }
        _viewCacheValid = true;
        return _filteredView;
    }

    /// <summary>
    /// [Fix G6] Binary search thay vì linear scan cắt từng ký tự.
    /// </summary>
    private static string Trunc(mFont f, string s, int maxW)
    {
        if (f.getWidth(s) <= maxW) return s;
        int ellipsisW = f.getWidth("…");
        int lo = 1, hi = s.Length - 1, best = 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (f.getWidth(s.Substring(0, mid)) + ellipsisW <= maxW)
            { best = mid; lo = mid + 1; }
            else
            { hi = mid - 1; }
        }
        return s.Substring(0, best) + "…";
    }

    /// <summary>
    /// [Fix G2] StringBuilder reuse, zero per-frame GC cho thời gian.
    /// </summary>
    private static string FmtTime(int sec)
    {
        if (sec <= 0) return "0s";
        _sb.Length = 0;
        if (sec < 60)
        {
            if (sec < 10) _sb.Append('0');
            _sb.Append(sec).Append('s');
            return _sb.ToString();
        }
        int h = sec / 3600, m = (sec % 3600) / 60;
        if (h > 0)
        {
            _sb.Append(h).Append(':');
            if (m < 10) _sb.Append('0');
            _sb.Append(m).Append('\'');
        }
        else
        {
            _sb.Append(m).Append('\'');
        }
        return _sb.ToString();
    }

    // ── Layout (chỉ rebuild khi popup thay đổi) ─────────────────────────────

    private static void BuildLayout()
    {
        int px = GameScr.popupX, py = GameScr.popupY;
        int pw = GameScr.popupW, ph = GameScr.popupH;
        int zoom = mGraphics.zoomLevel;

        if (px == _prevPX && py == _prevPY && pw == _prevPW && ph == _prevPH && zoom == _prevZoom)
            return;
        _prevPX = px; _prevPY = py; _prevPW = pw; _prevPH = ph; _prevZoom = zoom;

        _xstart    = px + POPUP_PAD_X;
        _colW      = pw;
        _frameLeft = _xstart - 2;
        _frameW    = _colW - 6;
        _tabW      = _tabWConst;

        int totalTabW = TABS.Length * _tabW + (TABS.Length - 1) * TAB_GAP;
        _tabStartX = px + (pw - totalTabW) / 2;

        int fh    = mFont.tahoma_7_white.getHeight();
        _tabBarY  = py + 6;
        _tabTextY = _tabBarY + (TAB_H - fh) / 2 - 1;
        if (zoom == 4) _tabTextY -= 2;

        _listY = _tabBarY + TAB_H + 7;
        int bottomLineY = py + ph - 16;
        _listClipH = Math.Max(48, bottomLineY - 4 - _listY);

        _filterCbX   = px + 6 + 5;
        _filterCbY   = bottomLineY + (fh - 12) / 2 + 2;
        _filterCbW   = 12;
        _filterCbH   = 12;
        _bottomTextY = _filterCbY + (_filterCbH + fh) / 2 - 15;
    }

    // ── Paint ────────────────────────────────────────────────────────────────

    public static void paint(mGraphics g)
    {
        if (!GameScr.isDauGia) return;

        // Per-frame cache
        _frameNowSec    = (int)(mSystem.getCurrentTimeMillis() / 1000);
        _rowH           = GameScr.indexSize + 6;
        _viewCacheValid = false;   // invalidate đầu frame

        GameScr.resetTranslate(g);
        GameCanvas.paintz.paintFrame(GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH, g);

        BuildLayout();
        PaintTabs(g);

        g.setColor(1184276);
        g.fillRect(_frameLeft, _listY - 2, _frameW, _listClipH + 4);

        PaintList(g);

        // Filter checkbox
        GameCanvas.paintz.paintCheckPass(g, _filterCbX, _filterCbY, _filterOnlyMyBids, false);
        mFont.tahoma_7_white.drawString(g, "Vật phẩm đang đấu giá", _filterCbX + 18, _bottomTextY, mFont.LEFT);

        // [Fix G5] Cache luong string – chỉ rebuild khi giá trị thay đổi
        Char me = Char.getMyChar();
        if (me != null)
        {
            if (_cachedMyLuongStr == null || me.luong != _cachedMyLuong)
            {
                _cachedMyLuong    = me.luong;
                _cachedMyLuongStr = mResources.LUONG + ": " + NinjaUtil.numberToString(me.luong.ToString());
            }
            mFont.tahoma_7_yellow.drawString(g, _cachedMyLuongStr,
                GameScr.popupX + GameScr.popupW - 6, _bottomTextY, mFont.RIGHT);
        }

        PaintNumCount(g);
        GameScr.resetTranslate(g);
    }

    /// <summary>[Fix G4] StringBuilder reuse.</summary>
    private static void PaintNumCount(mGraphics g)
    {
        int total = _viewTotal;
        if (total <= 0) return;

        int idx = _rowSelect;
        if (idx < 0) idx = _viewFirst;
        if (idx < 0) idx = 0;
        if (idx >= total) idx = total - 1;

        int cur = (idx + 1 >= total) ? total : (idx + 1);
        _sb.Length = 0;
        _sb.Append(cur).Append('/').Append(total);
        mFont.tahoma_7_yellow.drawString(g, _sb.ToString(),
            GameScr.popupX + GameScr.popupW / 2, _bottomTextY, mFont.CENTER, mFont.tahoma_7_grey);
    }

    // ── Tab bar ──────────────────────────────────────────────────────────────

    private static void PaintTabs(mGraphics g)
    {
        GameScr.paintSimpleTabs(g, TABS, _tab, GameScr.popupX, GameScr.popupW, GameScr.popupY + 6, _tabW, TAB_H, TAB_GAP);
    }

    // ── Danh sách ────────────────────────────────────────────────────────────

    private static void PaintList(mGraphics g)
    {
        MyVector v = CurListView();

        _viewFirst = 0;
        _viewLast  = 0;
        _viewTotal = v != null ? v.size() : 0;

        if (_isLoading)
        {
            GameCanvas.paintShukiren(GameScr.popupX + GameScr.popupW / 2, GameScr.popupY + 75, g, false);
            mFont.tahoma_7b_white.drawString(g, mResources.PLEASEWAIT,
                GameScr.popupX + GameScr.popupW / 2, GameScr.popupY + 90, mFont.CENTER);
            return;
        }

        if (v.size() == 0)
        {
            mFont.tahoma_7_white.drawString(g, mResources.EMPTY_INFO,
                GameScr.popupX + _colW / 2, GameScr.popupY + 40, mFont.CENTER);
            return;
        }

        int rowH = _rowH;
        scrList.setStyle(v.size(), rowH, _xstart, _listY, _colW - 3, _listClipH, true, 1);

        GameScr.resetTranslate(g);
        scrList.setClip(g, _xstart, _listY, _colW - 3, _listClipH + 2);

        int n = v.size();

        // Virtualize: chỉ vẽ dòng trong vùng nhìn thấy
        int topOffset    = scrList.cmy - rowH;
        int bottomOffset = scrList.cmy + _listClipH + rowH;
        int first = topOffset <= 0 ? 0 : topOffset / rowH;
        int last  = bottomOffset <= 0 ? 0 : (bottomOffset / rowH) + 1;
        if (first < 0) first = 0;
        if (last  > n) last  = n;

        _viewFirst = first;
        _viewLast  = last;
        _viewTotal = n;

        for (int i = first; i < last; i++)
        {
            int rowTop = _listY + i * rowH;
            PaintRow(g, (DauGiaEntry)v.elementAt(i), i, rowTop);
        }

        GameScr.resetTranslate(g);
    }

    // ── Row ──────────────────────────────────────────────────────────────────

    private static void PaintRow(mGraphics g, DauGiaEntry e, int rowIndex, int rowTop)
    {
        if (e?.stand?.item?.template == null) return;

        ItemStands st   = e.stand;
        Item       item = st.item;
        int        idx  = GameScr.indexSize;
        bool       sel  = rowIndex == _rowSelect;

        bool iWon      = e != null && e.state != null && e.state.iWon;
        bool finishing = e != null && e.state != null && e.state.finishedAt > 0;

        PaintRowBackground(g, e, rowTop, idx, sel, finishing, iWon);
        PaintRowIcon(g, st, item, rowTop, idx, finishing);

        int iconX    = _xstart + 2 + ROW_ITEM_PAD;
        int tx       = iconX + idx + ICON_TEXT_GAP;
        int rowRight = _xstart + 2 + Math.Max(20, _colW - 15) - 5;

        PaintRowText(g, e, st, rowTop, tx, rowRight, finishing, iWon);
    }

    private static void PaintRowBackground(
        mGraphics g, DauGiaEntry e,
        int rowTop, int idx, bool sel,
        bool finishing, bool iWon)
    {
        int bgX = _xstart + 2;
        int bgW = Math.Max(20, _colW - 15);
        int bgY = rowTop + 2;
        int bgH = idx + 4;

        if (finishing)
            g.setColor(iWon ? 0x006600 : 0x4D0000);
        else
            g.setColor(sel ? 3092530 : 1381656);

        g.fillRect(bgX, bgY, bgW, bgH);

        g.setColor(3355446);
        g.drawRect(bgX, bgY, bgW, bgH);

        if (!finishing && e.isMyBid) { g.setColor(4974559);  g.drawRect(bgX, bgY, bgW, bgH); }
        if (!finishing && sel)       { g.setColor(15106082); g.drawRect(bgX, bgY, bgW, bgH); }

        if (finishing)
        {
            g.setColor(iWon ? 0x00CC00 : 0xCC0000);
            g.drawRect(bgX, bgY, bgW, bgH);
        }
    }

    /// <summary>[Fix G1] Bỏ param e (unused), dùng StringBuilder cho quantity.</summary>
    private static void PaintRowIcon(
        mGraphics g, ItemStands st,
        Item item, int rowTop, int idx, bool finishing)
    {
        int iconX = _xstart + 2 + ROW_ITEM_PAD;
        int iconY = rowTop + 4;

        GameScr.gI().paintItemInSlot(g, item, iconX, iconY);

        g.setColor(3355446);
        g.drawRect(iconX, iconY, idx, idx);

        if (item.quantity > 1)
        {
            _sb.Length = 0;
            _sb.Append(item.quantity);
            mFont.number_yellow.drawString(g, _sb.ToString(), iconX + idx, iconY + idx / 2 + 6, 1);
        }

        // Badge trạng thái – dùng _frameNowSec thay vì gọi NowSec()
        int  now    = _frameNowSec;
        bool active = st.timeStart - now <= 0 && st.timeEnd - now > 0;

        if (!finishing && active)
            mFont.number_green.drawString(g, "Đấu", iconX + 13, iconY + 4, mFont.CENTER);
    }

    /// <summary>Dùng _frameNowSec + _rowH thay vì gọi lại.</summary>
    private static void PaintRowText(
        mGraphics g, DauGiaEntry e, ItemStands st,
        int rowTop, int tx, int rowRight,
        bool finishing, bool iWon)
    {
        int now        = _frameNowSec;
        int secWait    = st.timeStart - now;
        int secAuction = st.timeEnd   - now;

        mFont  fTime;
        string timeLabel;

        if (finishing)
        {
            fTime     = iWon ? mFont.tahoma_7_green : mFont.tahoma_7_red;
            timeLabel = iWon ? "Thành công" : "Kết thúc";
        }
        else if (secWait > 0)
        {
            fTime     = mFont.tahoma_7_blue;
            timeLabel = FmtTime(secWait);
        }
        else if (secAuction > 0)
        {
            fTime     = secAuction <= 10 ? mFont.tahoma_7b_red : mFont.tahoma_7_green;
            timeLabel = FmtTime(secAuction);
        }
        else
        {
            fTime     = mFont.tahoma_7_red;
            timeLabel = "Kết Thúc";
        }

        int fh    = mFont.tahoma_7_white.getHeight();
        int rowH  = _rowH;
        int padY  = (rowH - (fh * 2 + 2)) / 2;
        int line1 = rowTop + padY - 1;
        int line2 = line1 + fh + 3;

        int timeY = rowTop + (rowH - fTime.getHeight()) / 2;
        fTime.drawString(g, timeLabel, rowRight, timeY, mFont.RIGHT);

        int    timeW    = fTime.getWidth(timeLabel);
        int    maxNameW = Math.Max(20, rowRight - timeW - 8 - tx);
        string nameStr  = Trunc(mFont.tahoma_7_white, st.item.template.name, maxNameW);
        mFont.tahoma_7_white.drawString(g, nameStr, tx, line1, mFont.LEFT);

        if (!finishing)
            PaintPriceLine(g, e, st, tx, rowRight, line2);
    }

    // ── Dòng giá ─────────────────────────────────────────────────────────────

    /// <summary>[Fix G3] Cache ung suffix, dùng ToString() thay "" + val.</summary>
    private static void PaintPriceLine(
        mGraphics g, DauGiaEntry e, ItemStands st,
        int tx, int rowRight, int y)
    {
        mFont fW = mFont.number_white;
        mFont fY = mFont.number_yellow;
        mFont fP = mFont.tahoma_7_yellow;

        // Cache suffix 1 lần
        if (_cachedUng == null) _cachedUng = " " + mResources.LUONG;
        string ung = _cachedUng;

        string stepLabel = "Giá bước:";
        string buyLabel  = "Giá chót:";
        int    cx        = tx;

        string priceStr = NinjaUtil.numberToString(st.price.ToString()) + ung;
        fP.drawString(g, priceStr, cx, y, mFont.LEFT);
        cx += fP.getWidth(priceStr) + 10;

        int buyY  = y + 2;
        int stepY = buyY - fY.getHeight() - 1;

        int stepPrice = e.stepPrice;
        if (stepPrice <= 0 && e.type == 1) stepPrice = 1;

        bool hasStep   = stepPrice > 0;
        bool hasBuyout = e.HasBuyout();
        bool showBuyoutLine = hasBuyout || e.type == 1;

        int stepW = 0;
        string stepValStr = null;
        if (hasStep)
        {
            stepValStr = NinjaUtil.numberToString(stepPrice.ToString()) + ung;
            stepW = fW.getWidth(stepLabel) + 2 + fY.getWidth(stepValStr);
        }

        int buyW = 0;
        string buyValStr = null;
        if (showBuyoutLine)
        {
            buyValStr = e.type == 1 ? "Vô Hạn" : NinjaUtil.numberToString(e.buyoutPrice.ToString()) + ung;
            buyW = fW.getWidth(buyLabel) + 2 + fY.getWidth(buyValStr);
        }

        int blockW = Math.Max(stepW, buyW);
        int midX   = tx + (rowRight - tx) / 2;
        int baseX  = Math.Max(cx, midX - blockW / 2);

        if (hasStep)
        {
            int x = baseX;
            int stepLabelW = fW.getWidth(stepLabel);
            fW.drawString(g, stepLabel, x, stepY, mFont.LEFT);
            fY.drawString(g, stepValStr, x + stepLabelW + 2, stepY, mFont.LEFT);
        }

        if (showBuyoutLine)
        {
            int x = baseX;
            int buyLabelW = fW.getWidth(buyLabel);
            fW.drawString(g, buyLabel, x, buyY, mFont.LEFT);
            fY.drawString(g, buyValStr, x + buyLabelW + 2, buyY, mFont.LEFT);
        }
    }

    // ── Input ────────────────────────────────────────────────────────────────

    public static void updateKey()
    {
        if (!GameScr.isDauGia) return;

        // Per-frame cache
        _frameNowSec    = (int)(mSystem.getCurrentTimeMillis() / 1000);
        _rowH           = GameScr.indexSize + 6;
        _viewCacheValid = false;

        // DauGiaLocal.Update() – bỏ, mọi xử lý do server quyết định //DauGia.cs

        MyVector vClamp   = CurListView();
        int      sizeClamp = vClamp != null ? vClamp.size() : 0;
        if (sizeClamp <= 0)             _rowSelect = -1;
        else if (_rowSelect >= sizeClamp) _rowSelect = sizeClamp - 1;

        if (GameScr.isPaintItemInfo) { HandleInputWhileItemInfoOpen(); return; }
        if (GameCanvas.currentDialog != null || GameCanvas.menu.showMenu)
        {
            GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed(); return;
        }

        BuildLayout();

        if (GameCanvas.isTouch) HandleTouch();
        else                    HandleKeyboard();

        RefreshCommands();
        if (!GameCanvas.isPointerDown)
        {
            GameCanvas.clearKeyHold();
            GameCanvas.clearKeyPressed();
        }
    }

    private static void HandleInputWhileItemInfoOpen()
    {
        if (GetSelected() == null) { CloseItemInfo(); return; }

        bool tapOutside =
            GameCanvas.isTouch &&
            GameCanvas.isPointerJustRelease &&
            GameCanvas.isPointerClick &&
            !GameCanvas.isPointerHoldIn(GameScr.inforX, GameScr.inforY, GameScr.inforW, GameScr.inforH);

        if (tapOutside) { CloseItemInfo(); return; }

        GameScr.scrInfo.updateKey();
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
    }

    private static void HandleTouch()
    {
        ScrollResult sr = UpdateScroll();
        int px = GameCanvas.px, py = GameCanvas.py;

        if (GameCanvas.isPointerJustRelease && GameCanvas.isPointerClick)
        {
            if (TryToggleMyBidFilter(px, py)) return;
            if (TrySelectTab(px, py))         return;
            TryClickRow(sr, px, py);
        }
        else if (sr != null && (sr.isDowning || sr.isFinish) && sr.selected >= 0)
        {
            _rowSelect = sr.selected;
        }
    }

    private static void HandleKeyboard()
    {
        UpdateScroll();

        MyVector v    = CurListView();
        int      size = v != null ? v.size() : 0;

        if (size > 0)
        {
            if (_rowSelect < 0) _rowSelect = 0;

            int  prev = _rowSelect;
            bool down = GameCanvas.keyPressedz[Key.NUM8] || GameCanvas.keyPressedz[25];
            bool up   = GameCanvas.keyPressedz[Key.NUM2] || GameCanvas.keyPressedz[24];

            if (down) _rowSelect = Math.Min(_rowSelect + 1, size - 1);
            if (up)   _rowSelect = Math.Max(_rowSelect - 1, 0);

            if (_rowSelect != prev) scrList.moveTo(_rowSelect * _rowH);
        }

        bool left  = GameCanvas.keyPressedz[Key.NUM4] || GameCanvas.keyPressedz[23];
        bool right = GameCanvas.keyPressedz[Key.NUM6] || GameCanvas.keyPressedz[22];

        if (left)  SwitchTab((_tab + TABS.Length - 1) % TABS.Length);
        if (right) SwitchTab((_tab + 1) % TABS.Length);
    }

    // ── Tab / row ────────────────────────────────────────────────────────────

    private static bool TrySelectTab(int px, int py)
    {
        for (int i = 0; i < TABS.Length; i++)
        {
            int x = _tabStartX + i * (_tabW + TAB_GAP);
            if (px >= x && px <= x + _tabW && py >= _tabBarY && py <= _tabBarY + TAB_H)
            {
                SwitchTab(i);
                return true;
            }
        }
        return false;
    }

    private static bool TryClickRow(ScrollResult sr, int px, int py)
    {
        if (!IsInListArea(px, py)) return false;

        bool scrollDone = sr != null && sr.isFinish && sr.selected >= 0;
        int  row        = scrollDone
            ? sr.selected
            : (py - _listY + scrList.cmy) / _rowH;

        MyVector v = CurListView();
        if (row < 0 || row >= v.size()) return false;

        DauGiaEntry e = (DauGiaEntry)v.elementAt(row);
        if (e?.stand?.item?.template == null) return false;

        _rowSelect = row;
        CacheItemRect(row);
        Sound.play(Sound.MBClick, 0.5f);
        return true;
    }

    private static bool IsInListArea(int px, int py)
        => px >= _xstart && px <= _xstart + _colW - 3
        && py >= _listY  && py <= _listY  + _listClipH;

    private static ScrollResult UpdateScroll()
    {
        MyVector v = CurListView();
        if (v.size() == 0) return null;

        scrList.setStyle(v.size(), _rowH, _xstart, _listY, _colW - 3, _listClipH, true, 1);
        ScrollResult sr = scrList.updateKey();
        scrList.updatecm();
        return sr;
    }

    private static void SwitchTab(int idx)
    {
        _tab          = idx;
        _persistedTab = idx;
        _rowSelect      = -1;
        _viewCacheValid = false;
        scrList.clear();
        _isLoading      = true;
        RefreshCommands();
        Service.gI().requestAuctionList(idx); //DauGia.cs – yêu cầu danh sách tab mới
        Sound.play(Sound.MBClick, 0.5f);
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
    }

    private static bool TryToggleMyBidFilter(int px, int py)
    {
        int hitW = _filterCbW + 18 + mFont.tahoma_7_white.getWidth("Vật phẩm đang đấu giá");
        int hitH = Math.Max(_filterCbH, mFont.tahoma_7_white.getHeight());

        if (px < _filterCbX || px > _filterCbX + hitW || py < _filterCbY || py > _filterCbY + hitH)
            return false;

        _filterOnlyMyBids = !_filterOnlyMyBids;
        _rowSelect        = -1;
        _viewCacheValid   = false;
        scrList.clear();
        Sound.play(Sound.MBClick, 0.5f);
        return true;
    }

    // ── Commands ─────────────────────────────────────────────────────────────

    private static void RefreshCommands()
    {
        if (!GameScr.isDauGia) return;
        GameScr gs = GameScr.gI();

        if (GameScr.isPaintItemInfo) { gs.left = null; return; }

        DauGiaEntry e  = GetSelected();
        Item        it = e?.stand?.item;

        if (it == null || it.template == null) { gs.center = null; gs.left = null; return; }

        int  now     = _frameNowSec;
        bool waiting = e.stand.timeStart - now > 0;
        bool expired = e.stand.timeEnd   - now <= 0;

        string centerLabel = GameCanvas.isTouch ? mResources.VIEW : string.Empty;
        gs.center = new Command(centerLabel, 311104, null);

        bool iWon      = e != null && e.state != null && e.state.iWon;
        bool finishing = e != null && e.state != null && e.state.finishedAt > 0;

        if (waiting || expired || finishing)
            gs.left = null;
        else
        {
            string leftLabel = GameCanvas.isTouch ? "Chọn" : string.Empty;
            gs.left = new Command(leftLabel, _menuListener, 311200, null);
        }
    }

    // ── Command handlers ─────────────────────────────────────────────────────

    public static void onCmdSelect()
    {
        if (!GameScr.isDauGia) return;

        DauGiaEntry e  = GetSelected();
        Item        it = e?.stand?.item;
        if (it == null || it.template == null) { GameCanvas.startOKDlg("Hãy chọn vật phẩm."); return; }

        int  now     = _frameNowSec;
        bool waiting = e.stand.timeStart - now > 0;
        bool expired = e.stand.timeEnd   - now <= 0;
        bool iWon      = e != null && e.state != null && e.state.iWon;
        bool finishing = e != null && e.state != null && e.state.finishedAt > 0;
        if (waiting || expired || finishing) return;

        MyVector menuItems = new MyVector();
        string   bidLabel  = e.isMyBid ? "Tăng giá" : "Đấu giá";
        menuItems.addElement(new Command(bidLabel, _menuListener, 311201, null));
        if (e.HasBuyout())
            menuItems.addElement(new Command("Mua đứt", _menuListener, 311202, null));

        GameCanvas.menu.startAt(menuItems, 0);
    }

    private static void onCmdBid()
    {
        if (!GameScr.isDauGia) return;

        DauGiaEntry e  = GetSelected();
        Item        it = e?.stand?.item;
        if (it == null || it.template == null) { GameCanvas.startOKDlg("Hãy chọn vật phẩm."); return; }

        int now = _frameNowSec;
        if (e.stand.timeStart - now > 0 || e.stand.timeEnd - now <= 0) return;

        int step     = GetEffectiveStepPrice(e);
        int bidPrice = e.stand.price + step;
        if (e.HasBuyout() && bidPrice > e.buyoutPrice) bidPrice = e.buyoutPrice;

        string msg = e.isMyBid
            ? "Bạn có muốn tăng giá " + it.template.name + " với giá " + FormatLuong(bidPrice) + " ?"
            : "Bạn có muốn đấu giá " + it.template.name + " với giá " + FormatLuong(bidPrice) + " ?";

        Command yes = new Command(mResources.YES, _menuListener, 311203, e);
        Command no  = new Command(mResources.NO,  GameCanvas.instance, 8882, null);
        GameCanvas.startYesNoDlg(msg, yes, no);
    }

    private static void onCmdBuyout()
    {
        if (!GameScr.isDauGia) return;

        DauGiaEntry e  = GetSelected();
        Item        it = e?.stand?.item;
        if (it == null || it.template == null) { GameCanvas.startOKDlg("Hãy chọn vật phẩm."); return; }

        int now = _frameNowSec;
        if (e.stand.timeStart - now > 0 || e.stand.timeEnd - now <= 0 || !e.HasBuyout()) return;

        string msg = "Bạn có muốn mua đứt " + it.template.name + " với giá " + FormatLuong(e.buyoutPrice) + " không ?";
        Command yes = new Command(mResources.YES, _menuListener, 311204, e);
        Command no  = new Command(mResources.NO,  GameCanvas.instance, 8882, null);
        GameCanvas.startYesNoDlg(msg, yes, no);
    }

    private static int GetEffectiveStepPrice(DauGiaEntry e)
    {
        if (e == null) return 0;
        int step = e.stepPrice;
        if (step <= 0 && e.type == 1) step = 1;
        return step;
    }

    private static string FormatLuong(int val)
        => NinjaUtil.numberToString(val.ToString()) + " " + mResources.LUONG;

    private static void DoBidConfirmed(DauGiaEntry e)
    {
        if (e?.stand?.item == null) return;
        GameCanvas.msgdlg.pleasewait();
        Service.gI().placeBid(e.stand.item.itemId); //DauGia.cs – server xử lý bid
    }

    private static void DoBuyoutConfirmed(DauGiaEntry e)
    {
        if (e?.stand?.item == null) return;
        GameCanvas.msgdlg.pleasewait();
        Service.gI().buyout(e.stand.item.itemId); //DauGia.cs – server xử lý buyout
    }

    public static void onCmdViewInfo()
    {
        if (!GameScr.isDauGia) return;

        if (GameScr.isPaintItemInfo) { CloseItemInfo(); return; }

        DauGiaEntry e = GetSelected();
        if (e?.stand?.item?.template == null) { GameCanvas.startOKDlg("Hãy chọn vật phẩm."); return; }

        if (_rowSelect < 0) _rowSelect = 0;
        CacheItemRect(_rowSelect);
        OpenItemInfo(e.stand.item);
    }

    // ── Item info ────────────────────────────────────────────────────────────

    private static void CacheItemRect(int row)
    {
        int rowY  = _listY + row * _rowH - scrList.cmy;
        int iconX = _xstart + 2 + ROW_ITEM_PAD;
        _itemRectX = iconX;
        _itemRectY = rowY + 4;
        _itemRectW = GameScr.indexSize;
        _itemRectH = GameScr.indexSize;
    }

    private static void OpenItemInfo(Item item)
    {
        GameScr.dauGiaItemRectX = _itemRectX;
        GameScr.dauGiaItemRectY = _itemRectY;
        GameScr.dauGiaItemRectW = _itemRectW;
        GameScr.dauGiaItemRectH = _itemRectH;
        GameScr.gI().updateItemInfo(item.typeUI, item);
    }

    private static void CloseItemInfo()
    {
        GameScr.isPaintItemInfo = false;
        GameScr.scrInfo.clear();
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
        RefreshCommands();
    }

    // ── Server handlers (gọi từ Controller.cs) ──────────────────────────────

    /// <summary>Sub=2 : Server trả toàn bộ danh sách 1 tab.</summary> //DauGia.cs
    public static void onAuctionList(Message msg)
    {
        try
        {
            int tabKind = msg.reader().readUnsignedByte();
            MyVector target = tabKind == 0 ? vClan : tabKind == 1 ? vWorld : vEvent;
            target.removeAllElements();

            int count = msg.reader().readUnsignedByte();
            for (int i = 0; i < count; i++)
            {
                DauGiaEntry e = ReadEntry(msg, tabKind);
                if (e != null) target.addElement(e);
            }
            _viewCacheValid = false;
            _isLoading      = false;
        }
        catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
    }

    /// <summary>Sub=4 : Kết quả trả giá từ server.</summary> //DauGia.cs
    public static void onBidResult(Message msg)
    {
        try
        {
            GameCanvas.endDlg();
            int ok = msg.reader().readUnsignedByte();
            if (ok == 0)
            {
                GameCanvas.startOKDlg(msg.reader().readUTF());
                return;
            }
            // OK: cập nhật số lượng lượng mới từ server
            int newLuong = msg.reader().readInt();
            Char me = Char.getMyChar();
            if (me != null) me.luong = newLuong;
        }
        catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
    }

    /// <summary>Sub=6 : Kết quả mua đứt từ server.</summary> //DauGia.cs
    public static void onBuyoutResult(Message msg)
    {
        try
        {
            GameCanvas.endDlg();
            int ok = msg.reader().readUnsignedByte();
            if (ok == 0)
            {
                GameCanvas.startOKDlg(msg.reader().readUTF());
                return;
            }
            int newLuong = msg.reader().readInt();
            Char me = Char.getMyChar();
            if (me != null) me.luong = newLuong;
            InfoMe.addInfo("Bạn đã mua đứt thành công! Vật phẩm sẽ được gửi vào hộp thư.",
                50, mFont.tahoma_7_yellow);
        }
        catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
    }

    /// <summary>Sub=7 : Broadcast cập nhật giá/thời gian realtime.</summary> //DauGia.cs
    public static void onAuctionUpdate(Message msg)
    {
        try
        {
            int  itemId   = msg.reader().readInt();
            int  newPrice = msg.reader().readInt();
            int  timeEnd  = msg.reader().readInt();
            bool isMyBid  = msg.reader().readBoolean();

            DauGiaEntry e = FindEntryById(itemId);
            if (e == null) return;

            e.stand.price   = newPrice;
            e.stand.timeEnd = timeEnd;
            e.hasBid        = true;
            e.isMyBid       = isMyBid;
            if (e.state != null && e.state.finishedAt > 0)
            {
                e.state.finishedAt = 0;
                e.state.iWon = false;
            }
            _viewCacheValid = false;
        }
        catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
    }

    /// <summary>Sub=8 : Phiên đấu giá kết thúc, server thông báo thắng/thua.</summary> //DauGia.cs
    public static void onAuctionFinished(Message msg)
    {
        try
        {
            int  itemId = msg.reader().readInt();
            bool iWon   = msg.reader().readBoolean();

            DauGiaEntry e = FindEntryById(itemId);
            if (e == null) return;

            if (e.state == null) e.state = new DauGiaEntryState();
            e.state.finishedAt = (int)(mSystem.getCurrentTimeMillis() / 1000);
            e.state.iWon       = iWon;
            e.isMyBid          = iWon;
            if (e.stand != null)
                e.stand.timeEnd = (int)(mSystem.getCurrentTimeMillis() / 1000);
            _viewCacheValid    = false;

            if (iWon)
                InfoMe.addInfo(
                    "Bạn đã thắng đấu giá! Vật phẩm đã được gửi vào hộp thư.",
                    50, mFont.tahoma_7_yellow);
        }
        catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
    }

    // ── Helpers parse & tìm kiếm ─────────────────────────────────────────────

    /// <summary>
    /// Parse 1 DauGiaEntry từ stream server. Protocol 1 entry:  //DauGia.cs
    /// id | templateId | upgrade | isLock | expires | sys | optCount | [optId, param]... | quantity
    /// | price | timeStart | timeEnd | buyoutPrice | stepPrice | type | moveToWorldIfNoBid | hasBid | isMyBid
    /// </summary>
    private static DauGiaEntry ReadEntry(Message msg, int tabKind)
    {
        Item item    = new Item();
        item.itemId  = msg.reader().readInt();

        item.template = ItemTemplates.get(msg.reader().readShort());
        if (item.template == null) return null;
        item.typeUI    = 37;
        item.upgrade   = msg.reader().readUnsignedByte();
        item.isLock    = msg.reader().readBoolean();
        item.expires   = msg.reader().readLong();
        item.sys       = msg.reader().readUnsignedByte();

        int optCount   = msg.reader().readUnsignedByte();
        if (optCount > 0)
        {
            item.options = new MyVector();
            for (int j = 0; j < optCount; j++)
                item.options.addElement(
                    new ItemOption(msg.reader().readUnsignedByte(), msg.reader().readInt()));
        }
        item.quantity = msg.reader().readUnsignedShort();

        ItemStands st = new ItemStands();
        st.item      = item;
        st.price     = msg.reader().readInt();
        st.timeStart = msg.reader().readInt();
        st.timeEnd   = msg.reader().readInt();

        DauGiaEntry e = new DauGiaEntry();
        e.stand              = st;
        e.buyoutPrice        = msg.reader().readInt();
        e.stepPrice          = msg.reader().readInt();
        e.type               = msg.reader().readUnsignedByte();
        e.moveToWorldIfNoBid = msg.reader().readBoolean();
        e.hasBid             = msg.reader().readBoolean();
        e.isMyBid            = msg.reader().readBoolean();
        
        e.tabKind            = tabKind;
        e.state              = new DauGiaEntryState();
        e.isWaiting          = st.timeStart - (int)(mSystem.getCurrentTimeMillis() / 1000) > 0;
        return e;
    }

    /// <summary>Tìm entry theo itemId trên cả 3 danh sách.</summary> //DauGia.cs
    private static DauGiaEntry FindEntryById(int itemId)
    {
        return FindInList(vClan, itemId)
            ?? FindInList(vWorld, itemId)
            ?? FindInList(vEvent, itemId);
    }

    private static DauGiaEntry FindInList(MyVector v, int itemId)
    {
        if (v == null) return null;
        for (int i = 0, n = v.size(); i < n; i++)
        {
            DauGiaEntry e = (DauGiaEntry)v.elementAt(i);
            if (e?.stand?.item != null && e.stand.item.itemId == itemId) return e;
        }
        return null;
    }
}

}