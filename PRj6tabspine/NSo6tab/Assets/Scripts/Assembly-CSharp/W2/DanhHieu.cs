namespace W2
{
using System;

/// <summary>Danh sách, xem trước và trang bị danh hiệu.</summary>
public static class DanhHieu
{
    public class TitleEntry
    {
        public short effectId;
        public string name;
        public string description;
        public string[] options;
        public long expiresAt;
        public bool owned;
        public bool equipped;
        public Image icon;
    }

    static TitleEntry[] _titles = Array.Empty<TitleEntry>();
    static int _selected = -1;
    static bool _loading;
    static bool _giftTab;
    static readonly Scroll _scroll = new Scroll();
    static readonly IActionListener _listener = new TitleListener();
    const int Slot = 46;

    public static void resetState()
    {
        closeInfo();
        _giftTab = true;
        _titles = Array.Empty<TitleEntry>();
        _selected = -1;
        _loading = true;
        _scroll.clear();
        updateCommand();
        Service.gI().requestDanhHieu();
        QuaTang.request();
    }

    public static void onMessage(Message msg)
    {
        try
        {
            int action = msg.reader().readUnsignedByte();
            if (action == 7) { QuaTang.onMessage(msg); return; }
            if (action == 2)
            {
                short equippedId = msg.reader().readShort();
                int count = msg.reader().readUnsignedByte();
                var list = new TitleEntry[count];
                for (int i = 0; i < count; i++)
                {
                    var entry = new TitleEntry();
                    entry.effectId = msg.reader().readShort();
                    entry.name = msg.reader().readUTF();
                    entry.description = msg.reader().readUTF();
                    int optionCount = msg.reader().readUnsignedByte();
                    entry.options = new string[optionCount];
                    for (int o = 0; o < optionCount; o++)
                        entry.options[o] = msg.reader().readUTF();
                    int iconLength = msg.reader().readInt();
                    if (iconLength > 0)
                    {
                        sbyte[] iconData = new sbyte[iconLength];
                        msg.reader().read(ref iconData);
                        entry.icon = Controller.createImage(iconData);
                    }
                    entry.expiresAt = msg.reader().readLong();
                    entry.owned = msg.reader().readBoolean();
                    entry.equipped = msg.reader().readBoolean() || (entry.owned && entry.effectId == equippedId);
                    list[i] = entry;
                }
                _titles = list;
                _selected = count > 0 ? 0 : -1;
                _loading = false;
                updateCommand();
            }
            else if (action == 4)
            {
                GameCanvas.endDlg();
                bool ok = msg.reader().readBoolean();
                short equippedId = msg.reader().readShort();
                string text = msg.reader().readUTF();
                if (ok)
                {
                    Char me = Char.getMyChar();
                    me.cHP = msg.reader().readInt();
                    me.cMaxHP = msg.reader().readInt();
                    me.cMP = msg.reader().readInt();
                    me.cMaxMP = msg.reader().readInt();
                    me.cspeed = msg.reader().readByte();
                    me.cdame = msg.reader().readInt();
                    me.cExactly = msg.reader().readShort();
                    me.cMiss = msg.reader().readShort();
                    me.cFatal = msg.reader().readShort();
                    me.cResFire = msg.reader().readShort();
                    me.cResIce = msg.reader().readShort();
                    me.cResWind = msg.reader().readShort();
                    for (int i = 0; i < _titles.Length; i++)
                        _titles[i].equipped = _titles[i].effectId == equippedId;
                }
                updateCommand();
                GameCanvas.startOKDlg(text);
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogException(ex);
            _loading = false;
        }
    }

    public static void paint(mGraphics g)
    {
        if (!GameScr.isPaintDanhHieu) return;

        GameScr.resetTranslate(g);
        GameCanvas.paintz.paintFrame(GameScr.popupX, GameScr.popupY,
                GameScr.popupW, GameScr.popupH, g);
        paintGiftTabs(g);
        if (_giftTab) { QuaTang.paint(g); return; }

        const int outerPadding = 7;
        const int gap = 5;
        int listX = GameScr.popupX + outerPadding;
        int top = GameScr.popupY + 13;
        int height = GameScr.popupH - 20;
        // Keep the character preview on the right; the title list uses all remaining width.
        int previewW = Math.Max(118, GameScr.popupW * 38 / 100);
        int previewX = GameScr.popupX + GameScr.popupW - previewW - outerPadding;
        int listW = previewX - listX - gap;

        g.setColor(3355446);
        g.drawRect(listX, top, listW, height);
        g.drawRect(previewX, top, previewW, height);

        if (_loading)
        {
            GameCanvas.paintShukiren(GameScr.popupX + GameScr.popupW / 2,
                    GameScr.popupY + 80, g, false);
            return;
        }
        if (_titles.Length == 0)
        {
            mFont.tahoma_7_white.drawString(g, "Bạn chưa có danh hiệu.",
                    listX + listW / 2, top + height / 2, mFont.CENTER);
            return;
        }

        paintList(g, listX + 2, top + 2, listW - 4, height - 4);
        paintPreview(g, previewX + 2, top + 2, previewW - 4, height - 4);
    }

    static void paintList(mGraphics g, int x, int y, int w, int h)
    {
        _scroll.setStyle(_titles.Length, Slot, x, y, w, h, true, 1);
        _scroll.setClip(g, x, y, w, h);
        int iconBox = Slot - 8;
        for (int i = 0; i < _titles.Length; i++)
        {
            TitleEntry entry = _titles[i];
            int sy = y + i * Slot;
            bool selected = i == _selected;

            // Row shell, then a square icon box and a separate black text panel.
            g.setColor(0x202024);
            g.fillRect(x + 2, sy + 2, w - 4, Slot - 4);
            g.setColor(selected ? 0xFFFFFF : (entry.equipped ? 0xC49A32 : 0x666666));
            g.drawRect(x + 2, sy + 2, w - 4, Slot - 4);

            int iconX = x + 6;
            int iconY = sy + 4;
            g.setColor(0x101820);
            g.fillRect(iconX, iconY, iconBox, iconBox);
            g.setColor(selected ? 0xFFFFFF : 0x666666);
            g.drawRect(iconX, iconY, iconBox, iconBox);
            if (entry.icon != null)
                g.drawImageScale(entry.icon, iconX + 3, iconY + (iconBox - 17) / 2,
                        iconBox - 6, 17, 0);

            int textX = iconX + iconBox + 6;
            int textW = x + w - textX - 6;
            g.setColor(0x000000);
            g.fillRect(textX, sy + 5, textW, Slot - 10);
            mFont.tahoma_7b_yellow.drawString(g, entry.name,
                    textX + 4, sy + 7, 0);
            mFont statusFont = entry.owned && entry.equipped ? mFont.tahoma_7_yellow : mFont.tahoma_7_white;
            statusFont.drawString(g, !entry.owned ? "Chưa sở hữu" : (entry.equipped ? "Đang sử dụng" : "Sẵn sàng sử dụng"),
                    textX + 4, sy + 25, 0);
        }
        GameScr.resetTranslate(g);
    }

    static void paintPreview(mGraphics g, int x, int y, int w, int h)
    {
        TitleEntry entry = current();
        if (entry == null) return;

        int cx = x + w / 2;
        int cy = y + h - 25;
        mFont.tahoma_7b_yellow.drawString(g, entry.name, cx, y + 7, mFont.CENTER);
        mFont.tahoma_7_white.drawString(g,
                "Chạm biểu tượng để xem thông tin", cx, y + 24, mFont.CENTER);

        Char character = Char.getMyChar();
        if (character != null)
        {
            int frame = (GameCanvas.gameTick / 8) % 2;
            character.paintHead(g, cx, cy);
            character.paintWeaponUIBot(g, cx, cy, frame);
            character.paintPPUIBot(g, cx, cy, frame);
            character.paintLegUI(g, cx, cy, frame);
            character.paintBodyUI(g, cx, cy, frame);
            character.paintHeadUI(g, cx, cy, frame);
            character.paintPPUITop(g, cx, cy, frame);
            character.paintWeaponUITop(g, cx, cy, frame);
        }
        if (entry.icon != null)
            g.drawImageScale(entry.icon, cx - 31, cy - 78, 62, 27, 0);
        if (!entry.owned)
            mFont.tahoma_7_white.drawString(g, "Chưa sở hữu - dùng item để kích hoạt",
                    cx, y + h - 12, mFont.CENTER);
        else if (entry.equipped)
            mFont.tahoma_7_yellow.drawString(g, "Đang sử dụng",
                    cx, y + h - 12, mFont.CENTER);
    }

    public static void updateKey()
    {
        if (!GameScr.isPaintDanhHieu) return;
        if (GameScr.isPaintItemInfo)
        {
            updateInfoKey();
            return;
        }
        if (updateGiftTabTouch()) return;
        if (_giftTab) { QuaTang.updateKey(); return; }
        if (_loading || GameCanvas.currentDialog != null || GameCanvas.menu.showMenu)
        {
            clearKeys();
            return;
        }

        int x = GameScr.popupX + 9;
        int y = GameScr.popupY + 15;
        int previewW = Math.Max(118, GameScr.popupW * 38 / 100);
        int previewX = GameScr.popupX + GameScr.popupW - previewW - 7;
        int w = previewX - x - 5;
        int h = GameScr.popupH - 24;
        _scroll.setStyle(_titles.Length, Slot, x, y, w, h, true, 1);
        ScrollResult result = _scroll.updateKey();
        if (GameCanvas.isTouch && result.isFinish
                && result.selected >= 0 && result.selected < _titles.Length)
        {
            _selected = result.selected;
            Sound.play(Sound.MBClick, 0.5f);
            updateCommand();
            openInfo(_titles[_selected]);
        }
        _scroll.updatecm();
        clearKeys();
    }

    static void openInfo(TitleEntry entry)
    {
        if (entry == null) return;
        var item = new Item();
        item.template = new ItemTemplate(-1, 16, 2, entry.name,
                entry.description ?? "", 0, -1, -1, false);
        item.options = new MyVector();
        item.expires = entry.expiresAt;
        item.typeUI = Item.UI_SHOP_ONLINE;

        if (entry.expiresAt < 0)
            addInfoLine(item, "Hạn sử dụng: Vĩnh viễn", 8, 85);
        if (entry.options != null)
            for (int i = 0; i < entry.options.Length; i++)
                addInfoLine(item, entry.options[i], 1, -1000 - i);
        if (entry.equipped)
            addInfoLine(item, "Đang sử dụng", 8, 85);

        GameScr.gI().updateItemInfo(item.typeUI, item);
    }

    static void addInfoLine(Item item, string text, int type, int id)
    {
        if (string.IsNullOrEmpty(text)) return;
        var option = new ItemOption();
        option.param = 0;
        option.optionTemplate = new ItemOptionTemplate();
        option.optionTemplate.id = id;
        option.optionTemplate.type = type;
        option.optionTemplate.name = text;
        item.options.addElement(option);
    }

    static void updateInfoKey()
    {
        if (GameCanvas.isTouch) GameScr.scrInfo.updateKey();
        bool tapOut = GameCanvas.isTouch && GameCanvas.isPointerJustRelease
                && GameCanvas.isPointerClick
                && !GameCanvas.isPointerHoldIn(GameScr.inforX, GameScr.inforY,
                        GameScr.inforW, GameScr.inforH);
        if (tapOut) closeInfo();
        GameScr.scrInfo.updatecm();
        clearKeys();
    }

    static void closeInfo()
    {
        GameScr.isPaintItemInfo = false;
        GameScr.scrInfo.clear();
    }

    static void clearKeys()
    {
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
    }

    static void useSelected()
    {
        TitleEntry entry = current();
        if (entry == null) return;
        if (!entry.owned)
        {
            GameCanvas.startOKDlg("Danh hiệu này chưa sở hữu. Hãy dùng item kích hoạt.");
            return;
        }
        if (entry.expiresAt > 0 && entry.expiresAt <= mSystem.currentTimeMillis())
        {
            GameCanvas.startOKDlg("Danh hiệu đã hết hạn.");
            return;
        }
        closeInfo();
        GameCanvas.msgdlg.pleasewait();
        Service.gI().requestDanhHieuUse(entry.effectId);
    }

    static void updateCommand()
    {
        if (!GameScr.isPaintDanhHieu) return;
        TitleEntry entry = current();
        GameScr.gI().left = entry == null || !entry.owned ? null
                : new Command(entry.equipped ? "Đang dùng" : "Sử Dụng",
                        _listener, 1, null);
    }

    static TitleEntry current()
    {
        return _selected >= 0 && _selected < _titles.Length
                ? _titles[_selected] : null;
    }

    sealed class TitleListener : IActionListener
    {
        public void perform(int idAction, object p)
        {
            if (idAction == 1) useSelected();
        }
    }
    static void paintGiftTabs(mGraphics g)
    {
        string giftText = "Quà Tặng";
        string titleText = "Danh Hiệu";
        int gap = 4;
        int giftW = mFont.tahoma_8b.getWidth(giftText) + 22;
        int titleW = mFont.tahoma_8b.getWidth(titleText) + 22;
        int startX = GameScr.popupX + (GameScr.popupW - giftW - titleW - gap) / 2;
        paintGiftTabButton(g, giftText, startX, giftW, _giftTab);
        paintGiftTabButton(g, titleText, startX + giftW + gap, titleW, !_giftTab);
    }

    static void paintGiftTabButton(mGraphics g, string text, int x, int w, bool selected)
    {
        int y = GameScr.popupY - 14;
        g.setColor(selected ? 7023616 : 1381656);
        g.fillRoundRect(x, y, w, 24, 6, 6);
        g.setColor(selected ? Paint.COLORFOCUS : 4473924);
        g.drawRoundRect(x, y, w, 24, 6, 6);
        mFont font = selected ? mFont.tahoma_7b_yellow : mFont.tahoma_7_grey;
        font.drawString(g, text, x + w / 2, y + (24 - font.getHeight()) / 2, 2);
    }

    static bool updateGiftTabTouch()
    {
        if (!GameCanvas.isTouch || !GameCanvas.isPointerJustRelease) return false;
        string giftText = "Quà Tặng";
        string titleText = "Danh Hiệu";
        int gap = 4;
        int giftW = mFont.tahoma_8b.getWidth(giftText) + 22;
        int titleW = mFont.tahoma_8b.getWidth(titleText) + 22;
        int startX = GameScr.popupX + (GameScr.popupW - giftW - titleW - gap) / 2;
        int tabY = GameScr.popupY - 14;
        if (GameCanvas.isPointerHoldIn(startX, tabY, giftW, 26))
        {
            _giftTab = true;
            QuaTang.request();
            return true;
        }
        if (GameCanvas.isPointerHoldIn(startX + giftW + gap, tabY, titleW, 26))
        {
            _giftTab = false;
            updateCommand();
            return true;
        }
        return false;
    }}
}
