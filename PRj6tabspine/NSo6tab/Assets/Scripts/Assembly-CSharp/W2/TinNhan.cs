namespace W2
{
using System;
using UnityEngine;

public static class TinNhan
{
    public static Image imgClose, imgCloseFocus;
    public static bool  isPointerDownClose;

    public static int      selectedTabIndex = 2;
    public static string[] tabNames =
    {
        "Hệ Thống", "Công cộng", "Kênh thế giới",
        "Gia tộc",  "Chung nhóm", "Tin nhắn riêng"
    };
    public static ChatTab activePrivateTab = null;

    public static Image  imgKhungAvatar, imgChatBubble;
    public static Image  imgMail, imgMailFocus, imgThuOn, imgThuEnd, imgRedNode;
    public static TField _tf;
    public static bool   _micDown       = false;
    public static bool   _plusDown      = false;
    public static bool   _sendDown      = false;
    private const int SEND_COOLDOWN_MS = 3000;
    private static long _sendCooldownUntil;
    public static bool   isShowPlusMenu = false;
    public static int    selectedPlusIdx = 0;
    public static int    selectedItemTabIdx = 0;
    public const sbyte CHAT_ITEM_SOURCE_BAG = 0;
    public const sbyte CHAT_ITEM_SOURCE_BOX = 1;
    public const sbyte CHAT_ITEM_SOURCE_BODY = 2;

    private static int   selectedItemSlot = -1;
    private static bool  _requestedItemBox;
    private static sbyte _pendingChatItemSource = -1;
    private static int _pendingChatItemIndex = -1;
    private static string _pendingChatText;
    private static string _pendingAvatarMenuName;
    private static TinNhanMail.MailData _openMail;
    private static bool _mailPopupClaimDown;
    private static bool _mailPopupCloseDown;
    private static int _mailPopupItemDown = -1;
    private static int _mailPopupSelectedItem = -1;
    
    private const int CMD_DELETE_MAIL = 11001;
    private const int CMD_DELETE_CLAIMED = 11002;
    private const int CMD_DELETE_ALL = 11003;

    private class MailListener : IActionListener
    {
        public void perform(int id, object obj)
        {
            switch (id)
            {
                case CMD_DELETE_MAIL:
                    Service.gI().requestMailDelete((int)obj);
                    _openMail = null;
                    GameCanvas.endDlg();
                    break;
                case CMD_DELETE_CLAIMED:
                    Service.gI().requestMailDeleteClaimed();
                    GameCanvas.endDlg();
                    break;
                case CMD_DELETE_ALL:
                    Service.gI().requestMailDeleteAll();
                    _openMail = null;
                    GameCanvas.endDlg();
                    break;
            }
        }
    }
    private static readonly IActionListener _mailListener = new MailListener();

    private static int selectedEmojiIdx = -1;
    public class EmojiFrame { public int x, y, w, h; }
    public class EmojiInfo
    {
        public int      id;
        public MyVector frames = new MyVector();
        public int      imgIdx;
        public int      fps = 5;
    }
    public static MyVector vEmojis        = new MyVector();
    public static Image[]  imgEmojis      = new Image[2];
    public static bool     isLoadedEmojis = false;

    private static Scroll _emojiScroll   = new Scroll();
    private static Scroll _contentScroll = new Scroll();
    private static Scroll _itemScroll    = new Scroll();
    private static Scroll _mailPopupScroll = new Scroll();
    private const int CONTENT_SCROLL_START_THRESHOLD = 8;
    private static bool _contentScrollDragTracking;
    private static bool _contentScrollDragActive;
    private static int _contentScrollDragStartX;
    private static int _contentScrollDragStartY;

    private class LruImageCache
    {
        private readonly int[]   _keys;
        private readonly Image[] _vals;
        private int              _count;
        private readonly int     _cap;

        public LruImageCache(int cap)
        {
            _cap  = cap;
            _keys = new int[cap];
            _vals = new Image[cap];
        }

        public Image Get(int key)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_keys[i] != key) continue;
                if (i > 0) MoveToFront(i);
                return _vals[0];
            }
            return null;
        }

        public void Put(int key, Image val)
        {
            if (val == null) return;
            if (_count == _cap) { _vals[_cap - 1] = null; _count--; }
            System.Array.Copy(_keys, 0, _keys, 1, _count);
            System.Array.Copy(_vals, 0, _vals, 1, _count);
            _keys[0] = key;
            _vals[0] = val;
            _count++;
        }

        private void MoveToFront(int i)
        {
            int   k = _keys[i];
            Image v = _vals[i];
            System.Array.Copy(_keys, 0, _keys, 1, i);
            System.Array.Copy(_vals, 0, _vals, 1, i);
            _keys[0] = k;
            _vals[0] = v;
        }
    }

    private struct CharMeta
    {
        public int level;
        public int headPart;
    }
    private static System.Collections.Generic.Dictionary<string, CharMeta> _charMeta
        = new System.Collections.Generic.Dictionary<string, CharMeta>();
    private static LruImageCache _avtCache = new LruImageCache(16);

    public static void SetCharMeta(string charName, int level, int headPart)
    {
        if (string.IsNullOrEmpty(charName)) return;
        CharMeta meta;
        if (!_charMeta.TryGetValue(charName, out meta))
            meta = new CharMeta { headPart = -1 };
        if (level    >  0) meta.level    = level;
        if (headPart >= 0) meta.headPart = headPart;
        _charMeta[charName] = meta;
    }

    private static Char FindCharByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        for (int i = 0; i < GameScr.vCharInMap.size(); i++)
        {
            Char ch = (Char)GameScr.vCharInMap.elementAt(i);
            if (ch != null && ch.cName != null && ch.cName.Equals(name)) return ch;
        }
        return null;
    }

    private static Image GetAvtImage(int headPart)
    {
        const int DEFAULT_ICON_ID = 2;
        int iconId = headPart;
        if (headPart < 0) iconId = DEFAULT_ICON_ID;
        if (GameScr.parts != null && headPart >= 0 && headPart < GameScr.parts.Length)
        {
            var p = GameScr.parts[headPart];
            if (p != null && p.pi != null && p.pi.Length > 0)
                iconId = p.pi[0].id;
        }
        Image cached = _avtCache.Get(iconId);
        if (cached != null) return cached;

        Image img = GameCanvas.loadImage("/hd/avt_chat/" + iconId);
        if (img != null)
        {
            _avtCache.Put(iconId, img);
            return img;
        }

        if (iconId == DEFAULT_ICON_ID) return null;
        Image defCached = _avtCache.Get(DEFAULT_ICON_ID);
        if (defCached != null) return defCached;
        Image defImg = GameCanvas.loadImage("/hd/avt_chat/" + DEFAULT_ICON_ID);
        if (defImg != null) _avtCache.Put(DEFAULT_ICON_ID, defImg);
        return defImg;
    }

    private static CharMeta GetPrivateChatMeta(string name)
    {
        CharMeta meta = new CharMeta { headPart = -1 };
        if (string.IsNullOrEmpty(name)) return meta;
        if (_charMeta.TryGetValue(name, out meta)) return meta;

        Char matchedChar = FindCharByName(name);
        if (matchedChar != null)
        {
            meta.level = matchedChar.clevel;
            meta.headPart = matchedChar.head;
            SetCharMeta(name, matchedChar.clevel, matchedChar.head);
        }
        return meta;
    }

    private static string FitTextWidth(string text, mFont font, int maxW)
    {
        if (maxW <= 0) return string.Empty;
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (font.getWidth(text) <= maxW) return text;
        string suffix = "...";
        int limit = text.Length;
        while (limit > 0 && font.getWidth(text.Substring(0, limit) + suffix) > maxW)
        {
            limit--;
        }
        return limit > 0 ? text.Substring(0, limit) + suffix : suffix;
    }

    private static int   lastMsgCount    = -1;
    private static int   lastSelectedTab = -1;
    private static long  lastTabMsgTime  = -1;

    public enum PartType { Text, Emoji, Mention }
    public class MessagePart
    {
        public PartType  type;
        public string    text;
        public EmojiInfo emoji;
        public mFont     font;
        public int       w;
    }

    private struct CoordLink
    {
        public bool   isValid;
        public string mapName;
        public int    mapId;
        public int    zoneId;
        public int    targetX;
        public int    targetY;
    }

    private class Bubble
    {
        public string   rawName;
        public int      level;
        public int      headPart = -1;
        public Item     chatItem;
        public VoiceChatData voice;
        public bool     isMe;
        public bool     isSystemStyle;
        public int      yLine;
        public int      w, h;
        public int      bubW, bubH;
        public CoordLink coordLink;
        public MyVector lines = new MyVector();
    }
    private static MyVector vBubbles            = new MyVector();
    private static int      lastProcessedMsgIdx = -1;
    private static int      currentBubY         = 0;

    private const int   PAD_X_TAIL = 9;
    private const int   PAD_X_FLAT = 4;
    private const int   PAD_Y      = 2;
    private const int   LINE_H     = 15;
    private const int   NAME_H     = 14;
    private const int   GAP_CHAT   = 4;
    private const int   GAP_SYS    = 2;
    private const float SLICE_T    = 0.25f;
    private const float SLICE_B    = 0.25f;
    private const float SLICE_L    = 0.13f;
    private const float SLICE_R    = 0.13f;
    private const int   EM_CELL    = 26;
    private const int   E_SCALE    = 28;
    private const int   AVATAR_SZ  = 32;
    private const int   AVATAR_PAD_X = 4;
    private const int   AVATAR_GAP = 1;
    private const int   PRIVATE_ROW_H = 52;
    private const int   MAIL_TAB_INDEX = 7;
    private const int   MAIL_ROW_H = 37;
    private const int   MAIL_POPUP_W = 225;
    private const int   MAIL_POPUP_H = 270;
    private const int   MAIL_POPUP_TITLE_W = 104;
    private const int   MAIL_POPUP_TITLE_H = 23;
    private const int   MAIL_POPUP_SIDE_PAD = 11;
    private const int   MAIL_REWARD_SLOT_W = 28;
    private const int   MAIL_REWARD_SLOT_GAP = 2;
    private const int   MAIL_REWARD_MAX_SLOTS = 6;
    private const int   BUTTON_BG_NORMAL = 1381656;
    private const int   BUTTON_BG_PRESSED = 3092530;
    private const int   BUTTON_BG_VOICE_ACTIVE = 9449984;
    private const int   BUTTON_BG_DISABLED = 8421504;
    private const int   BUTTON_BORDER = 3355446;
    private const int   BUTTON_BORDER_DISABLED = 10526880;
    private const int   PANEL_BORDER = 3355446;
    private const int   SLOT_BORDER = 3355446;
    private const int   GRID_BG_ICON = 154;
    private const int   EMPTY_ITEM_ROWS = 2;
    private const int   EMOJI_TOP_CLIP_OFFSET = 2;
    // Reuse tokenizer buffer on wrap path to reduce short-lived allocations.
    private static readonly System.Collections.Generic.List<string> _tokenizeBuffer
        = new System.Collections.Generic.List<string>(32);

    private struct PlusMenuLayout
    {
        public int menuX, menuY, menuW, menuH;
        public int gridX, innerY, gridSide;
        public int rightX, rightW, emVisH;
        public int itemTabX, itemTabY, itemTabH;
        public int itemContentX, itemContentY, itemContentW, itemContentH;
    }

    private struct FooterLayout
    {
        public int footerTop;
        public int inputY;
        public int inputH;
        public int sendX;
        public int sendW;
        public int plusX;
        public int micX;
        public int micW;
    }

    private struct PrivateFooterLayout
    {
        public int clearAllX, clearSelectedX, y, w, h;
    }

    private struct EmojiPanelLayout
    {
        public int cols;
        public int rows;
        public int startX;
    }

    private struct BubbleLayout
    {
        public bool showIdentity;
        public bool noNameStyle;
        public int  screenY;
        public int  bubY;
        public int  bubbleX;
        public int  textX;
        public int  textY;
        public int  hitX;
        public int  hitY;
        public int  hitW;
        public int  hitH;
        public int  avatarX;
        public int  avatarCenterX;
        public int  avatarCenterY; 
        public int  nameX;
    }

    private struct ContentPaneLayout
    {
        public int x, y, w, h;
    }

    private struct MailPopupLayout
    {
        public int x, y, w, h;
        public int titleX, titleY;
        public int bodyX, bodyY, bodyW, bodyH;
        public int metaY;
        public int itemsY;
        public int claimX, closeX, btnY, btnW, btnH;
    }

    private static bool IsStrictTap(int releaseX, int releaseY)
    {
        return Res.abs(releaseX - GameCanvas.pxFirst) <= 3 &&
               Res.abs(releaseY - GameCanvas.pyFirst) <= 3;
    }

    private static ContentPaneLayout GetContentPaneLayout()
    {
        int tabPaneW = 82;
        return new ContentPaneLayout
        {
            x = GameScr.popupX + tabPaneW,
            y = GameScr.popupY,
            w = GameScr.popupW - tabPaneW,
            h = GameScr.popupH - 41
        };
    }

    private static MailPopupLayout GetMailPopupLayout()
    {
        MailPopupLayout layout = new MailPopupLayout();
        layout.w = MAIL_POPUP_W;
        layout.h = MAIL_POPUP_H;
        layout.x = (GameCanvas.w - layout.w) / 2;
        layout.y = (GameCanvas.h - layout.h) / 2;
        layout.titleX = layout.x + (layout.w - MAIL_POPUP_TITLE_W) / 2;
        layout.titleY = layout.y + 5;
        layout.bodyX = layout.x + 12;
        layout.bodyY = layout.titleY + MAIL_POPUP_TITLE_H + 10;
        layout.bodyW = layout.w - 24;
        layout.itemsY = layout.y + layout.h - 69;
        layout.metaY = layout.itemsY - 18;
        layout.bodyH = layout.metaY - layout.bodyY - 8;
        layout.btnW = 72;
        layout.btnH = 24;
        layout.btnY = layout.y + layout.h - 32;
        layout.claimX = layout.x + MAIL_POPUP_SIDE_PAD;
        layout.closeX = layout.x + layout.w - MAIL_POPUP_SIDE_PAD - layout.btnW;
        return layout;
    }

    private static PlusMenuLayout GetPlusMenuLayout()
    {
        PlusMenuLayout layout = new PlusMenuLayout();
        layout.menuH   = 155;
        layout.menuW   = GameCanvas.w - 6;
        layout.menuX   = 2;
        layout.menuY   = GameScr.popupY + GameScr.popupH - 40 - layout.menuH;
        int pad = 5;
        layout.gridSide = 142;
        layout.gridX    = layout.menuX + pad;
        layout.innerY   = layout.menuY + pad;
        layout.rightX   = layout.gridX + layout.gridSide + pad;
        layout.rightW   = (layout.menuX + layout.menuW - pad) - layout.rightX;
        layout.emVisH   = 142;
        layout.itemTabX = layout.rightX + 3;
        layout.itemTabY = layout.innerY + 3;
        layout.itemTabH = 20;
        layout.itemContentX = layout.rightX + 3;
        layout.itemContentY = layout.itemTabY + layout.itemTabH + 4;
        layout.itemContentW = layout.rightW - 6;
        layout.itemContentH = layout.gridSide - (layout.itemContentY - layout.innerY) - 3;
        return layout;
    }

    private static FooterLayout GetFooterLayout()
    {
        FooterLayout layout = new FooterLayout();
        layout.footerTop = GameScr.popupY + GameScr.popupH - 40;
        layout.inputY    = layout.footerTop + 7;
        layout.inputH    = 24;
        layout.micX      = GameScr.popupX + 8;
        layout.micW      = 26;

        if (VoiceChat.isMode)
        {
            layout.plusX = GameScr.popupX + GameScr.popupW - 8 - layout.inputH;
            layout.sendW = 140;
            layout.sendX = layout.plusX - 6 - layout.sendW;
        }
        else
        {
            layout.sendW = 50;
            layout.sendX = GameScr.popupX + GameScr.popupW - 8 - layout.sendW;
            layout.plusX = layout.sendX - 6 - layout.inputH;
        }
        return layout;
    }

    private static PrivateFooterLayout GetPrivateFooterLayout()
    {
        PrivateFooterLayout layout = new PrivateFooterLayout();
        layout.y = GameScr.popupY + GameScr.popupH - 31;
        layout.h = 18;
        layout.w = 75;
        int totalW = (layout.w * 2) + 10;
        layout.clearAllX = GameScr.popupX + (GameScr.popupW - totalW) / 2;
        layout.clearSelectedX = layout.clearAllX + layout.w + 10;
        return layout;
    }

    private static void EnsureMailImages()
    {
        if (imgMail == null) imgMail = GameCanvas.loadImage("/hd/mail");
        if (imgMailFocus == null) imgMailFocus = GameCanvas.loadImage("/hd/mailf");
        if (imgThuOn == null) imgThuOn = GameCanvas.loadImage("/hd/thu_on");
        if (imgThuEnd == null) imgThuEnd = GameCanvas.loadImage("/hd/thu_end");
        if (imgRedNode == null) imgRedNode = GameCanvas.loadImage("/hd/red-node");
    }

    private static void GetMailButtonLayout(out int x, out int y, out int w, out int h)
    {
        EnsureMailImages();
        int tabPaneW = 82;
        Image btn = imgMail != null ? imgMail : imgMailFocus;
        w = btn != null ? mGraphics.getImageWidth(btn) : 24;
        h = btn != null ? mGraphics.getImageHeight(btn) : 24;
        x = GameScr.popupX + (tabPaneW - w) / 2;
        y = GameScr.popupY + GameScr.popupH - 40 - 5 - h;
    }

    // Group bubble/layout calculations so paint and hit-test share the same geometry.
    private static bool ShouldShowBubbleIdentity(Bubble b)
    {
        return selectedTabIndex != 0 && !string.IsNullOrEmpty(b.rawName);
    }

    private static bool IsNoNameBubble(Bubble b)
    {
        return b.isSystemStyle || string.IsNullOrEmpty(b.rawName);
    }

    private static BubbleLayout GetBubbleLayout(Bubble b, int contentX, int contentW, int screenY)
    {
        BubbleLayout layout = new BubbleLayout();
        layout.showIdentity = ShouldShowBubbleIdentity(b);
        layout.noNameStyle  = IsNoNameBubble(b);
        layout.screenY      = screenY;
        layout.bubY         = screenY + (layout.showIdentity ? NAME_H : 0);
        layout.bubbleX      = GetBubbleX(b, contentX, contentW);

        int textPad = b.isMe ? PAD_X_FLAT : PAD_X_TAIL;
        if (b.voice != null && !b.isMe) textPad = 5;
        layout.textX = layout.bubbleX + (layout.noNameStyle ? 0 : textPad);
        layout.textY = layout.bubY + (layout.noNameStyle ? 0 : PAD_Y);
        layout.hitX  = layout.noNameStyle ? layout.bubbleX : layout.bubbleX + textPad;
        layout.hitY  = layout.textY;
        layout.hitW  = layout.noNameStyle ? b.bubW : b.bubW - (PAD_X_TAIL + PAD_X_FLAT);
        layout.hitH  = b.lines.size() * LINE_H;

        layout.avatarX = b.isMe
            ? (contentX + contentW - AVATAR_PAD_X - AVATAR_SZ)
            : (contentX + AVATAR_PAD_X);
        layout.avatarCenterX = layout.avatarX + AVATAR_SZ / 2;
        layout.avatarCenterY = screenY + 2 + AVATAR_SZ / 2;
        layout.nameX = b.isMe
            ? (contentX + contentW - AVATAR_PAD_X - AVATAR_SZ - AVATAR_GAP)
            : (contentX + AVATAR_PAD_X + AVATAR_SZ + AVATAR_GAP + 4);
        return layout;
    }

    // Centralize common filled-rect + border drawing used by footer, plus-menu and item panel.
    private static void PaintRectFrame(mGraphics g, int x, int y, int w, int h, int fillColor, int borderColor)
    {
        g.setColor(fillColor);
        g.fillRect(x, y, w, h);
        g.setColor(borderColor);
        g.drawRect(x, y, w, h);
    }

    private static void RecreatePlusScrolls()
    {
        _emojiScroll = new Scroll();
        _itemScroll = new Scroll();
    }

    private static void ClosePlusMenu()
    {
        isShowPlusMenu = false;
        VoiceChat.ResetPressState();
        RecreatePlusScrolls();
    }

    private static int GetGridRowCount(int slotCount, int cols)
    {
        if (cols <= 0) cols = 1;
        return System.Math.Max(1, (slotCount + cols - 1) / cols);
    }

    private static void SelectPlusTab(int plusTabIndex)
    {
        if (selectedPlusIdx == plusTabIndex) return;
        selectedPlusIdx = plusTabIndex;
        selectedEmojiIdx = -1;
        RecreatePlusScrolls();
    }

    private static void SelectItemTab(int itemTabIndex)
    {
        if (selectedItemTabIdx == itemTabIndex) return;
        selectedItemTabIdx = itemTabIndex;
        selectedItemSlot = -1;
        if (selectedItemTabIdx != 1) _requestedItemBox = false;
        _itemScroll = new Scroll();
        EnsureBoxDataLoadedIfNeeded();
    }

    public static void FormatMailContentWithAttachments(TinNhanMail.MailData mail)
    {
        if (mail == null || mail.attachments == null || mail.attachments.size() == 0) return;
        if (mail.content == null) mail.content = string.Empty;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append(mail.content);
        if (mail.content.Length > 0 && !mail.content.EndsWith("\n")) sb.Append("\n");
        sb.Append("\nVật phẩm đính kèm bao gồm:\n");
        
        for (int i = 0; i < mail.attachments.size(); i++)
        {
            TinNhanMail.MailAttachment att = (TinNhanMail.MailAttachment)mail.attachments.elementAt(i);
            if (att.isCurrency)
            {
                string name = "";
                if (att.iconId == 300009) name = " lượng";
                else if (att.iconId == 493) name = " yên";
                else if (att.iconId == 492) name = " xu";
                else name = " (Loại: " + att.iconId + ")";
                
                sb.Append("- ").Append(NinjaUtil.numberToString(att.amount.ToString())).Append(name).Append("\n");
            }
            else if (att.item != null && att.item.template != null)
            {
                sb.Append("- ");
                if (att.item.quantity > 1) sb.Append("x").Append(NinjaUtil.numberToString(att.item.quantity.ToString())).Append(" ");
                sb.Append(att.item.template.name);
                if (att.item.upgrade > 0) sb.Append(" +").Append(att.item.upgrade);
                
                string txtLock = att.item.isLock ? "Khóa" : "Không khóa";
                sb.Append(" (").Append(txtLock).Append(")\n");
            }
            else
            {
                sb.Append("- x").Append(att.label).Append(" Vật phẩm (ID: ").Append(att.iconId).Append(")\n");
            }
        }
        sb.Append("\nHãy nhận vật phẩm trong thư này!");
        mail.content = sb.ToString();
    }

    private static void EnsureTf()
    {
        if (_tf != null) return;
        _tf = new TField();
        _tf.setIputType(TField.INPUT_TYPE_ANY);
        _tf.setText(string.Empty);
    }

    private static bool IsPointerInPlusDetailArea(PlusMenuLayout layout)
    {
        if (selectedPlusIdx == 0)
        {
            return GameCanvas.isPointerHoldIn(layout.rightX, layout.innerY, layout.rightW, layout.emVisH);
        }
        if (selectedPlusIdx == 1)
        {
            return GameCanvas.isPointerHoldIn(layout.itemTabX, layout.itemTabY, layout.itemContentW, layout.itemTabH) ||
                   GameCanvas.isPointerHoldIn(layout.itemContentX, layout.itemContentY, layout.itemContentW, layout.itemContentH);
        }
        return false;
    }

    private static EmojiPanelLayout GetEmojiPanelLayout(PlusMenuLayout layout)
    {
        EmojiPanelLayout emojiLayout = new EmojiPanelLayout();
        emojiLayout.cols = System.Math.Max(1, System.Math.Min(13, layout.rightW / EM_CELL));
        emojiLayout.rows = GetGridRowCount(vEmojis.size(), emojiLayout.cols);
        emojiLayout.startX = layout.rightX + (layout.rightW - emojiLayout.cols * EM_CELL) / 2;
        return emojiLayout;
    }

    private static int GetPlusGridIndexAt(PlusMenuLayout layout, int px, int py)
    {
        const int cellSz = 41;
        const int margin = 4;
        const int midGap = 5;
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                int cellX = layout.gridX + margin + col * (cellSz + midGap);
                int cellY = layout.innerY + margin + row * (cellSz + midGap);
                if (IsPointInRect(px, py, cellX, cellY, cellSz, cellSz))
                    return row * 3 + col;
            }
        }
        return -1;
    }

    private static int GetEmojiIndexAt(PlusMenuLayout layout, EmojiPanelLayout emojiLayout, int px, int py)
    {
        int localX = px - emojiLayout.startX;
        int localY = py + _emojiScroll.cmy - layout.innerY;
        if (localX < 0 || localY < 0) return -1;
        int col = localX / EM_CELL;
        int row = localY / EM_CELL;
        if (col < 0 || col >= emojiLayout.cols || row < 0) return -1;
        int idx = row * emojiLayout.cols + col;
        return idx >= 0 && idx < vEmojis.size() ? idx : -1;
    }

    private static int GetItemPanelIndexAt(PlusMenuLayout layout, int px, int py)
    {
        int cell = GameScr.indexSize;
        int cols = GetItemGridCols(layout.itemContentW);
        int startX = layout.itemContentX + 4;
        int startY = layout.itemContentY + 4;
        int localX = px - startX;
        int localY = py + _itemScroll.cmy - startY;
        if (localX < 0 || localY < 0) return -1;
        int col = localX / cell;
        int row = localY / cell;
        if (col < 0 || col >= cols || row < 0) return -1;
        return row * cols + col;
    }

    private static void SetPendingChatItemRef(Item item, string text)
    {
        _pendingChatItemSource = -1;
        _pendingChatItemIndex = -1;
        if (item != null)
        {
            _pendingChatItemSource = GetChatItemSource(item);
            _pendingChatItemIndex = item.indexUI;
        }
        _pendingChatText = text;
    }

    private static bool ConsumePendingChatItemRef(string text, out sbyte source, out int index)
    {
        bool isValid = _pendingChatItemSource >= 0 &&
                       _pendingChatItemIndex >= 0 &&
                       !string.IsNullOrEmpty(_pendingChatText) &&
                       !string.IsNullOrEmpty(text) &&
                       text.IndexOf(_pendingChatText, StringComparison.Ordinal) >= 0;
        source = isValid ? _pendingChatItemSource : (sbyte)(-1);
        index = isValid ? _pendingChatItemIndex : -1;
        _pendingChatItemSource = -1;
        _pendingChatItemIndex = -1;
        _pendingChatText = null;
        return isValid;
    }

    public static bool TryTakePendingChatItemRef(string text, out sbyte source, out int index)
    {
        return ConsumePendingChatItemRef(text, out source, out index);
    }

    public static Item GetChatItemPreview(sbyte source, int index)
    {
        if (index < 0) return null;
        Char me = Char.getMyChar();
        if (me == null) return null;
        Item item = null;
        switch (source)
        {
            case CHAT_ITEM_SOURCE_BAG:
                if (me.arrItemBag != null && index < me.arrItemBag.Length) item = me.arrItemBag[index];
                break;
            case CHAT_ITEM_SOURCE_BOX:
                if (me.arrItemBox != null && index < me.arrItemBox.Length) item = me.arrItemBox[index];
                break;
            case CHAT_ITEM_SOURCE_BODY:
                if (me.arrItemBody != null && index < me.arrItemBody.Length) item = me.arrItemBody[index];
                break;
        }
        return item != null ? item.clone() : null;
    }

    private static sbyte GetChatItemSource(Item item)
    {
        if (item == null) return -1;
        switch (selectedItemTabIdx)
        {
            case 1: return CHAT_ITEM_SOURCE_BOX;
            case 2: return CHAT_ITEM_SOURCE_BODY;
            default: return CHAT_ITEM_SOURCE_BAG;
        }
    }

    private static string FormatChatItemText(Item item)
    {
        if (item == null || item.template == null) return string.Empty;
        if (item.isTypeBody() || item.isTypeMounts() || item.isTypeNgocKham())
        {
            return "<" + item.template.name + (item.upgrade > 0 ? " +" + item.upgrade : string.Empty) + ">";
        }
        return item.isLock
            ? "<" + item.template.name + " (Khóa x" + item.quantity + ")>"
            : "<" + item.template.name + " (x" + item.quantity + ")>";
    }

    private static void OpenChatItemInfo(Item item)
    {
        if (item == null) return;
        Item infoItem = item.clone();
        if (infoItem.expires == 0L) infoItem.expires = -1L;

        GameScr.isMailItemInfo = (_mailPopupSelectedItem != -1 && selectedTabIndex == MAIL_TAB_INDEX && _openMail != null);
        if (GameScr.isMailItemInfo)
        {
            MailPopupLayout layout = GetMailPopupLayout();
            int slotW = MAIL_REWARD_SLOT_W;
            int gap = MAIL_REWARD_SLOT_GAP;
            GameScr.mailItemRectX = layout.claimX + _mailPopupSelectedItem * (slotW + gap);
            GameScr.mailItemRectY = layout.itemsY;
            GameScr.mailItemRectW = slotW;
            GameScr.mailItemRectH = slotW;
        }

        GameScr.gI().updateItemInfo(infoItem.typeUI > 0 ? infoItem.typeUI : 3, infoItem);
    }

    private static void CloseChatItemInfo()
    {
        GameScr.isPaintItemInfo = false;
        GameScr.isMailItemInfo = false;
        GameScr.isViewNext = false;
        GameScr.scrInfo.clear();
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
        // Clear selection highlight so the border disappears when ItemInfo closes.
        selectedItemSlot = -1;
        _mailPopupSelectedItem = -1;
    }

    private static bool HandleItemInfoInput()
    {
        if (!GameScr.isPaintItemInfo) return false;

        Item itemFocus = GameScr.gI().itemFocus;
        if (itemFocus == null || itemFocus.template == null)
        {
            CloseChatItemInfo();
            return true;
        }

        if (!GameScr.isMailItemInfo)
        {
            GameScr.inforW = 220;
            GameScr.inforH = 185;
            GameScr.inforX = GameCanvas.w / 2 - GameScr.inforW / 2;
            GameScr.inforY = GameCanvas.h / 2 - GameScr.inforH / 2;
        }

        bool tapOutside = GameCanvas.isPointerJustRelease &&
                          GameCanvas.isPointerClick &&
                          !GameCanvas.isPointerHoldIn(GameScr.inforX, GameScr.inforY, GameScr.inforW, GameScr.inforH);
        if (tapOutside)
        {
            CloseChatItemInfo();
            ClearPointer();
            return true;
        }

        if (GameCanvas.isPointerHoldIn(GameScr.inforX, GameScr.inforY, GameScr.inforW, GameScr.inforH) ||
            GameScr.scrInfo.pointerIsDowning)
        {
            GameScr.scrInfo.updateKey();
        }
        GameScr.scrInfo.updatecm();
        GameCanvas.clearKeyHold();
        GameCanvas.clearKeyPressed();
        return true;
    }

    public static void resetState()
    {
        VoiceChat.ResetState();
        lastMsgCount        = -1;
        lastSelectedTab     = -1;
        lastProcessedMsgIdx = -1;
        currentBubY         = 0;
        vBubbles.removeAllElements();
        ClosePlusMenu();
        selectedPlusIdx = 0;
        selectedItemTabIdx = 0;
        selectedItemSlot = -1;
        _requestedItemBox = false;
        _pendingChatItemSource = -1;
        _pendingChatItemIndex = -1;
        _pendingChatText = null;
        _pendingAvatarMenuName = null;
        _openMail = null;
        ResetMailPopupPressState();
        _mailPopupSelectedItem = -1;
        _sendCooldownUntil = 0L;
        _contentScroll.clear();
        _mailPopupScroll.clear();
        LoadEmojis();
        Service.gI().requestMailList();

        var me = Char.getMyChar();
        if (me != null) SetCharMeta(me.cName, me.clevel, me.head);
    }

    public static void LoadEmojis()
    {
        if (isLoadedEmojis) return;
        int zoom = mGraphics.zoomLevel;
        int z    = zoom <= 0 ? 1 : zoom;
        try
        {
            string jsonPath = Main.res + "/x" + z + "/hd/icon/data";
            myReader reader;
            try { reader = new myReader(jsonPath); }
            catch { return; }
            if (reader?.buffer == null) return;

            string txt = System.Text.Encoding.UTF8.GetString(mSystem.convetToByte(reader.buffer));
            vEmojis.removeAllElements();
            imgEmojis = new Image[] { GameCanvas.loadImage("/hd/icon/emoji-0") };
            if (imgEmojis[0] == null) return;

            int tileW = int.Parse(ExtractValue(txt, "w"));
            int tileH = int.Parse(ExtractValue(txt, "h"));
            int cols  = imgEmojis[0].w / tileW;
            int pos   = 0;

            while (true)
            {
                int effKeyIdx = txt.IndexOf("\"effect_", pos);
                if (effKeyIdx < 0) break;

                int idStart = effKeyIdx + 8;
                int idEnd   = txt.IndexOf("\"", idStart);
                int id      = int.Parse(txt.Substring(idStart, idEnd - idStart));

                string fpsKey = "\"fps\":";
                int    fpsIdx = txt.IndexOf(fpsKey, idEnd);
                int    fpsVal = 6;
                if (fpsIdx >= 0 && fpsIdx < txt.IndexOf("}", idEnd))
                {
                    int s = fpsIdx + fpsKey.Length;
                    while (s < txt.Length && char.IsWhiteSpace(txt[s])) s++;
                    int e = s;
                    while (e < txt.Length && (char.IsDigit(txt[e]) || txt[e] == '.')) e++;
                    if (e > s) int.TryParse(txt.Substring(s, e - s).Split('.')[0], out fpsVal);
                }

                int      framesStart  = txt.IndexOf("[", idEnd);
                int      framesEnd    = txt.IndexOf("]", framesStart);
                string[] frameIndices = txt.Substring(framesStart + 1, framesEnd - framesStart - 1)
                                           .Split(new char[] { ',', ' ', '\n', '\r' },
                                                  StringSplitOptions.RemoveEmptyEntries);

                EmojiInfo curEmoji = new EmojiInfo
                {
                    id     = id,
                    imgIdx = 0,
                    fps    = (fpsVal > 0 ? (30 / fpsVal) : 5)
                };
                foreach (string fStr in frameIndices)
                {
                    int fIdx = int.Parse(fStr);
                    curEmoji.frames.addElement(new EmojiFrame
                    {
                        x = (fIdx % cols) * tileW / z,
                        y = (fIdx / cols) * tileH / z,
                        w = tileW / z,
                        h = tileH / z,
                    });
                }
                vEmojis.addElement(curEmoji);
                pos = framesEnd;
            }
            isLoadedEmojis = true;
        }
        catch (Exception ex) { UnityEngine.Debug.Log("LoadEmojis: " + ex); }
    }

    public static void Show(int tabType, ChatTab targetTab = null)
    {
        GameScr gs = GameScr.gI();
        gs.resetButton();
        GameScr.isPaintTinNhan = true;
        gs.isLockKey = true;
        GameScr.setPopupSize(285, GameCanvas.h);
        GameScr.popupW = 285;
        int zOff = (mGraphics.zoomLevel > 2) ? 1 : 0;
        GameScr.popupX = 2 - zOff;
        GameScr.popupY = 2;
        GameScr.popupH = GameCanvas.h - 5;
        resetState();
        if (tabType == 2 && targetTab != null)
        {
            activePrivateTab = targetTab;
        }
        selectedTabIndex = ResolveSelectedTabIndex(tabType, targetTab);
        lastMsgCount = -1;
        _contentScroll.clear();
        ClearPointer();
        gs.updateCommandForUI();
        gs.right = (gs.center = (gs.left = null));
    }

    private static int ResolveSelectedTabIndex(int tabType, ChatTab targetTab)
    {
        switch (tabType)
        {
            case 5: return 0;
            case 0: return 1;
            case 3: return 2;
            case 4: return 3;
            case 1: return 4;
            case 2: return targetTab != null ? 6 : 5;
            default: return tabType;
        }
    }

    private static string ExtractValue(string json, string key)
    {
        int kIdx = json.IndexOf("\"" + key + "\"");
        if (kIdx < 0) return "";
        int valStart = json.IndexOf(":", kIdx) + 1;
        while (valStart < json.Length &&
               (char.IsWhiteSpace(json[valStart]) || json[valStart] == '"')) valStart++;
        int valEnd = valStart;
        while (valEnd < json.Length &&
               !char.IsWhiteSpace(json[valEnd]) && json[valEnd] != '"' &&
               json[valEnd] != ',' && json[valEnd] != '}' && json[valEnd] != ']') valEnd++;
        return json.Substring(valStart, valEnd - valStart);
    }

    private static MyVector GetPrivateTabs()
    {
        var v = new MyVector();
        for (int i = 0; i < ChatManager.gI().chatTabs.size(); i++)
        {
            var t = (ChatTab)ChatManager.gI().chatTabs.elementAt(i);
            if (t.type == 2) v.addElement(t);
        }
        return v;
    }

    private static ChatTab GetTabByType(int type)
    {
        for (int i = 0; i < ChatManager.gI().chatTabs.size(); i++)
        {
            var t = (ChatTab)ChatManager.gI().chatTabs.elementAt(i);
            if (t.type == type) return t;
        }
        return null;
    }

    private static ChatTab GetCurrentTab()
    {
        int tabType = GetChatTabTypeFromSelectedIndex(selectedTabIndex);
        if (tabType >= 0) return GetTabByType(tabType);
        return selectedTabIndex == 6 ? activePrivateTab : null;
    }

    private static int GetChatTabTypeFromSelectedIndex(int index)
    {
        switch (index)
        {
            case 0: return 5;
            case 1: return 0;
            case 2: return 3;
            case 3: return 4;
            case 4: return 1;
            default: return -1;
        }
    }

    private static bool IsInputBlocked(out string msg)
    {
        msg = null;
        var me = Char.getMyChar();
        if (selectedTabIndex == 0)
            { msg = "! Kênh hiện không thể nhập hãy đổi kênh khác"; return true; }
        if (selectedTabIndex == 5) return true;
        if (selectedTabIndex == MAIL_TAB_INDEX) return true;
        if (selectedTabIndex == 3 && me != null && me.cClanName.Equals(string.Empty))
            { msg = "! Hiện không có gia tộc"; return true; }
        if (selectedTabIndex == 4 && (GameScr.vParty == null || GameScr.vParty.size() == 0))
            { msg = "! Hiện không có nhóm"; return true; }
        if (selectedTabIndex == 2 && me != null)
        {
            if (me.clevel < 10) { msg = "! Yêu cầu đạt cấp độ 10 để phát ngôn"; return true; }
            if (me.luong  < 5)  { msg = "! Yêu cầu có ít nhất 5 lượng";         return true; }
        }
        return false;
    }

// Use StringBuilder and reusable token buffer on the wrap path to cut repeated allocations.
private static void WrapAndAppend(Bubble b, string raw, int wrapW, Item lineItem)
{
    if (!isLoadedEmojis) LoadEmojis();
    mFont font = mFont.tahoma_7_blue;
    raw = StripLegacyChatPrefix(raw);

    if (!b.coordLink.isValid)
    {
        CoordLink coordLink;
        if (TryParseCoordLink(raw, out coordLink)) b.coordLink = coordLink;
    }

    string[] sourceLines = raw.Split('\n');
    for (int lineIndex = 0; lineIndex < sourceLines.Length; lineIndex++)
    {
        string srcLine = sourceLines[lineIndex];
        if (srcLine.Length == 0)
        {
            b.lines.addElement(string.Empty);
            continue;
        }

        var wrappedOut = WrapString(srcLine, font, wrapW, E_SCALE, lineItem);
        for (int i = 0; i < wrappedOut.size(); i++)
            b.lines.addElement(wrappedOut.elementAt(i));
    }
}

private static MyVector WrapString(string srcLine, mFont font, int wrapW, int emojiScale, Item lineItem = null)
{
    MyVector outLines = new MyVector();
    System.Text.StringBuilder lineBuilder = new System.Text.StringBuilder(srcLine.Length);
    int currentWidth = 0;
    int tokenIndex = 0;

    while (tokenIndex < srcLine.Length)
    {
        string token = ReadWrapToken(srcLine, ref tokenIndex);
        if (token.Length == 0) continue;

        int tokenWidth = GetTextWidthWithEmoji(token, font, emojiScale, true, lineItem);
        if (IsCoordTextToken(token) && currentWidth + tokenWidth > wrapW && lineBuilder.Length > 0)
        {
            outLines.addElement(lineBuilder.ToString().TrimEnd(' '));
            lineBuilder.Length = 0;
            currentWidth = 0;
        }

        if (tokenWidth > wrapW && lineBuilder.Length == 0)
        {
            System.Collections.Generic.List<string> atoms = TokenizeAtomic(token);
            for (int atomIndex = 0; atomIndex < atoms.Count; atomIndex++)
            {
                string atom = atoms[atomIndex];
                int atomWidth = GetTextWidthWithEmoji(atom, font, emojiScale, true, lineItem);
                if (currentWidth + atomWidth > wrapW && lineBuilder.Length > 0)
                {
                    outLines.addElement(lineBuilder.ToString().TrimEnd(' '));
                    lineBuilder.Length = 0;
                    currentWidth = 0;
                }
                lineBuilder.Append(atom);
                currentWidth += atomWidth;
            }
            continue;
        }

        if (currentWidth + tokenWidth > wrapW && lineBuilder.Length > 0)
        {
            outLines.addElement(lineBuilder.ToString().TrimEnd(' '));
            lineBuilder.Length = 0;
            currentWidth = 0;
        }

        lineBuilder.Append(token);
        currentWidth += tokenWidth;
    }

    if (lineBuilder.Length > 0) outLines.addElement(lineBuilder.ToString().TrimEnd(' '));
    return outLines;
}


private static string ReadWrapToken(string srcLine, ref int idx)
{
    if (idx >= srcLine.Length) return string.Empty;

    if (srcLine[idx] == '<')
    {
        int blockEnd = FindBracketBlockEnd(srcLine, idx);
        if (blockEnd > idx)
        {
            int tokenEnd = blockEnd;
            if (tokenEnd < srcLine.Length && srcLine[tokenEnd] == ' ') tokenEnd++;
            string token = srcLine.Substring(idx, tokenEnd - idx);
            idx = tokenEnd;
            return token;
        }
    }

    int spaceIdx = srcLine.IndexOf(' ', idx);
    int end = spaceIdx >= 0 ? spaceIdx : srcLine.Length;
    bool hasSpace = spaceIdx >= 0;
    string word = srcLine.Substring(idx, end - idx);
    string normalToken = hasSpace ? word + " " : word;
    idx = end + (hasSpace ? 1 : 0);
    return normalToken;
}

private static int FindBracketBlockEnd(string text, int startIdx, string requiredContent = null)
{
    if (string.IsNullOrEmpty(text) || startIdx < 0 || startIdx >= text.Length || text[startIdx] != '<')
        return -1;
    int endIdx = text.IndexOf('>', startIdx + 1);
    if (endIdx <= startIdx) return -1;
    if (requiredContent != null)
    {
        string seg = text.Substring(startIdx, endIdx - startIdx + 1);
        if (!seg.Contains(requiredContent)) return -1;
    }
    return endIdx + 1;
}

private static int FindCoordBlockEnd(string text, int startIdx)
{
    return FindBracketBlockEnd(text, startIdx, " - Khu ");
}

private static System.Collections.Generic.List<string> TokenizeAtomic(string s)
{
    _tokenizeBuffer.Clear();
    int i = 0;
    while (i < s.Length)
    {
        if (s[i] == '#' && i + 1 < s.Length && char.IsDigit(s[i + 1]))
        {
            int j = i + 1;
            while (j < s.Length && char.IsDigit(s[j])) j++;
            _tokenizeBuffer.Add(s.Substring(i, j - i));
            i = j; continue;
        }
        _tokenizeBuffer.Add(s[i].ToString());
        i++;
    }
    return _tokenizeBuffer;
}

private static bool IsCoordTextToken(string token)
{
    return FindCoordBlockEnd(token, 0) == token.TrimEnd(' ').Length;
}

    private static string StripLegacyChatPrefix(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        if (s.StartsWith("c3@")) return "@" + s.Substring(3);
        if (s.StartsWith("c0")) return s.Substring(2);
        return s;
    }

    private static bool ParseHeader(string raw, out string name)
    {
        name = string.Empty;
        if (string.IsNullOrEmpty(raw)) return false;
        string clean = StripLegacyChatPrefix(raw);
        if (string.IsNullOrEmpty(clean) || clean[0] != '@') return false;
        name = clean.Substring(1).Trim();
        if (name.EndsWith(":")) name = name.Substring(0, name.Length - 1).Trim();
        return name.Length > 0;
    }

    // Keep bubble header construction in one place so BuildBubbles only drives the stream state.
    private static Bubble CreateBubbleFromHeader(string cleanHeader)
    {
        Bubble bubble = new Bubble();
        string name = string.Empty;
        if (ParseHeader(cleanHeader, out name))
        {
            bubble.rawName = name;
            CharMeta meta;
            if (_charMeta.TryGetValue(name, out meta))
            {
                bubble.level = meta.level;
                bubble.headPart = meta.headPart;
            }
            else
            {
                Char myChar = Char.getMyChar();
                Char matchedChar = (myChar != null && name.Equals(myChar.cName))
                    ? myChar
                    : FindCharByName(name);
                if (matchedChar != null)
                {
                    bubble.level = matchedChar.clevel;
                    bubble.headPart = matchedChar.head;
                    SetCharMeta(name, matchedChar.clevel, matchedChar.head);
                }
                else
                {
                    bubble.headPart = -1;
                }
            }
        }
        else
        {
            bubble.rawName = cleanHeader.TrimStart('@').TrimEnd(':').Trim();
        }

        string serverAlert = mResources.SERVER_ALERT;
        bool isServerName = !string.IsNullOrEmpty(serverAlert) &&
                            bubble.rawName.Equals(serverAlert, StringComparison.OrdinalIgnoreCase);
        if (isServerName)
        {
            bubble.rawName = string.Empty;
            bubble.isSystemStyle = true;
        }
        else
        {
            bubble.isSystemStyle = selectedTabIndex == 0;
        }

        Char me = Char.getMyChar();
        bubble.isMe = me != null && bubble.rawName.Equals(me.cName, StringComparison.OrdinalIgnoreCase);
        return bubble;
    }

    private static void BuildBubbles(ChatTab tab, int contentPaneW)
    {
        if (tab == null)
        {
            vBubbles.removeAllElements();
            lastProcessedMsgIdx = -1;
            currentBubY = 0;
            return;
        }

        if (lastSelectedTab != selectedTabIndex)
        {
            vBubbles.removeAllElements();
            lastProcessedMsgIdx = -1;
            currentBubY         = 0;
            lastSelectedTab     = selectedTabIndex;
        }

        if (tab.contents.size() <= lastProcessedMsgIdx + 1) return;

        int normalWrapW = contentPaneW - AVATAR_SZ - 15;
        if (normalWrapW < 40) normalWrapW = 40;
        int sysWrapW = contentPaneW - 4; // Tăng độ rộng để sát mép phải nhất có thể
        if (sysWrapW < 40) sysWrapW = 40;

        Bubble cur = null;

        for (int i = lastProcessedMsgIdx + 1; i < tab.contents.size(); i++)
        {
            string raw   = (string)tab.contents.elementAt(i);
            string clean = StripLegacyChatPrefix(raw);
            Item lineItem = tab.getItemAt(i);
            VoiceChatData lineVoice = tab.getVoiceAt(i);

            if (selectedTabIndex == 0 && clean == "@") continue;

            bool isNameLine = (selectedTabIndex != 0) &&
                              !string.IsNullOrEmpty(clean) &&
                              (clean.Length > 0 && clean[0] == '@') && clean.EndsWith(":");

            if (isNameLine)
            {
                // If it's a name line and it's the very last line in the tab, 
                // wait for the content lines before creating a bubble.
                if (i == tab.contents.size() - 1) break;

                if (cur != null) FlushBubble(cur);
                cur = CreateBubbleFromHeader(clean);
            }
            else
            {
                if (cur == null)
                    cur = new Bubble { rawName = "", isMe = false, isSystemStyle = true };
                if (lineItem != null && cur.chatItem == null)
                    cur.chatItem = lineItem.clone();
                if (lineVoice != null && cur.voice == null)
                    cur.voice = lineVoice;

                bool noAvatar = cur.isSystemStyle || string.IsNullOrEmpty(cur.rawName);
                int  wrapW    = noAvatar ? sysWrapW : normalWrapW;
                if (lineVoice != null)
                    cur.lines.addElement(clean);
                else
                    WrapAndAppend(cur, raw, wrapW, lineItem);
            }
            lastProcessedMsgIdx = i;
        }

        if (cur != null) FlushBubble(cur);
    }

    public static MyVector ParseToParts(string text, mFont font, int emojiScale, bool useCoordColor = true, Item chatItem = null)
    {
        var result = new MyVector();
        if (string.IsNullOrEmpty(text)) return result;

        string itemToken = FormatChatItemText(chatItem);
        int i = 0, lastPos = 0;
        while (i < text.Length)
        {
            if (i == 0 && text.StartsWith("@"))
            {
                int spaceIdx = text.IndexOf(' ', i);
                int tagLen = spaceIdx > i ? spaceIdx - i : text.Length - i;
                if (tagLen > 1)
                {
                    string tagStr = text.Substring(i, tagLen);
                    result.addElement(new MessagePart { type = PartType.Mention, text = tagStr, font = mFont.tahoma_7_brown1, w = mFont.tahoma_7_brown1.getWidth(tagStr) });
                    i += tagLen;
                    lastPos = i;
                    continue;
                }
            }

            if (!string.IsNullOrEmpty(itemToken) &&
                i + itemToken.Length <= text.Length &&
                string.CompareOrdinal(text, i, itemToken, 0, itemToken.Length) == 0)
            {
                if (i > lastPos)
                {
                    string seg = text.Substring(lastPos, i - lastPos);
                    result.addElement(new MessagePart
                        { type = PartType.Text, text = seg, font = font, w = font.getWidth(seg) });
                }

                int iconW = (chatItem != null && chatItem.template != null) ? 21 : 0;
                result.addElement(new MessagePart
                {
                    type = PartType.Text,
                    text = itemToken,
                    font = mFont.tahoma_7_red,
                    w = mFont.tahoma_7_red.getWidth(itemToken) + iconW
                });
                i += itemToken.Length;
                lastPos = i;
                continue;
            }

            if (text[i] == '<')
            {
                int coordEnd = FindCoordBlockEnd(text, i);
                if (coordEnd > i)
                {
                    if (i > lastPos)
                    {
                        string seg = text.Substring(lastPos, i - lastPos);
                        result.addElement(new MessagePart
                            { type = PartType.Text, text = seg, font = font, w = font.getWidth(seg) });
                    }

                    string coordSeg = text.Substring(i, coordEnd - i);
                    mFont coordFont = useCoordColor ? mFont.tahoma_7_green2 : font;
                    result.addElement(new MessagePart
                    {
                        type = PartType.Text,
                        text = coordSeg,
                        font = coordFont,
                        w = coordFont.getWidth(coordSeg)
                    });
                    i = coordEnd;
                    lastPos = i;
                    continue;
                }
            }
            if (text[i] == '#' && i + 1 < text.Length && char.IsDigit(text[i + 1]))
            {
                if (i > lastPos)
                {
                    string seg = text.Substring(lastPos, i - lastPos);
                    result.addElement(new MessagePart
                        { type = PartType.Text, text = seg, font = font, w = font.getWidth(seg) });
                    lastPos = i;
                }

                int start = i + 1, j = start;
                while (j < text.Length && char.IsDigit(text[j])) j++;
                int id = int.Parse(text.Substring(start, j - start));

                EmojiInfo em = FindEmoji(id);
                int unitW = (em != null) ? (emojiScale / 2 + 1) : font.getWidth("#" + id);
                result.addElement(new MessagePart
                {
                    type  = PartType.Emoji,
                    emoji = em,
                    text  = (em == null) ? ("#" + id) : null,
                    w     = unitW,
                    font  = font
                });
                i = j; lastPos = i;
            }
            else i++;
        }

        if (lastPos < text.Length)
        {
            string seg = text.Substring(lastPos);
            result.addElement(new MessagePart
                { type = PartType.Text, text = seg, font = font, w = font.getWidth(seg) });
        }
        return result;
    }

    public static int GetTextWidthWithEmoji(string text, mFont font, int emojiScale, bool useCoordColor = true, Item chatItem = null)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        MyVector parts  = ParseToParts(text, font, emojiScale, useCoordColor, chatItem);
        int      totalW = 0;
        for (int i = 0; i < parts.size(); i++)
            totalW += ((MessagePart)parts.elementAt(i)).w;
        return totalW;
    }

    public static void DrawTextWithEmoji(mGraphics g, string text, int x, int y,
                                          int align, mFont font, int emojiScale, bool useCoordColor = true, Item chatItem = null, bool iconFirst = true)
    {
        if (string.IsNullOrEmpty(text)) return;
        MyVector parts  = ParseToParts(text, font, emojiScale, useCoordColor, chatItem);
        int      totalW = 0;
        for (int i = 0; i < parts.size(); i++)
            totalW += ((MessagePart)parts.elementAt(i)).w;

        int curX = x;
        if (align == mFont.CENTER) curX -= totalW / 2;
        else if (align == mFont.RIGHT) curX -= totalW;

        string itemToken = FormatChatItemText(chatItem);
        for (int i = 0; i < parts.size(); i++)
        {
            MessagePart p = (MessagePart)parts.elementAt(i);
            if (p.type == PartType.Emoji)
            {
                var em = p.emoji;
                if (em != null && imgEmojis != null && em.imgIdx >= 0 &&
                    em.imgIdx < imgEmojis.Length && imgEmojis[em.imgIdx] != null &&
                    em.frames.size() > 0)
                {
                    int fIdx = (int)((GameCanvas.gameTick / em.fps) % em.frames.size());
                    var f    = (EmojiFrame)em.frames.elementAt(fIdx);
                    int dw   = emojiScale / 2;
                    int dh   = emojiScale / 2;
                    g.drawRegion(imgEmojis[em.imgIdx], f.x, f.y, f.w, f.h, 0,
                        curX + dw / 2 + 1, y + font.getHeight() / 2 + 1,
                        mGraphics.VCENTER | mGraphics.HCENTER, dw, dh);
                }
                else if (p.text != null)
                {
                    font.drawString(g, p.text, curX, y, 0);
                }
            }
            else if (!string.IsNullOrEmpty(itemToken) && p.text == itemToken && p.font == mFont.tahoma_7_red)
            {
                // Item token: draw icon + text based on iconFirst
                bool hasIcon = chatItem != null && chatItem.template != null;
                if (hasIcon && iconFirst)
                {
                    SmallImage.drawSmallImageNew(g, chatItem.template.iconID, curX + 1, y + font.getHeight() / 2, 0, mGraphics.LEFT | mGraphics.VCENTER, 0);
                    curX += 21;
                }
                mFont.tahoma_7_red.drawString(g, itemToken, curX, y, 0);
                curX += mFont.tahoma_7_red.getWidth(itemToken);
                if (hasIcon && !iconFirst)
                {
                    SmallImage.drawSmallImageNew(g, chatItem.template.iconID, curX + 3, y + font.getHeight() / 2, 0, mGraphics.LEFT | mGraphics.VCENTER, 0);
                    curX += 21;
                }
                continue; // skip curX += p.w at the bottom
            }
            else
            {
                p.font.drawString(g, p.text, curX, y, 0);
            }
            curX += p.w;
        }
    }

    public static string[] SplitWithEmoji(string src, mFont font, int lineWidth, int emojiScale)
    {
        if (string.IsNullOrEmpty(src)) return new string[] { string.Empty };
        if (font == null) font = mFont.tahoma_7;
        if (lineWidth <= 0) return new string[] { src };

        MyVector outLines = new MyVector();
        string[] rawLines = Res.split(src, "\n", 0);

        for (int li = 0; li < rawLines.Length; li++)
        {
            string lineSrc = rawLines[li] ?? string.Empty;
            if (lineSrc.Length == 0)
            {
                outLines.addElement(string.Empty);
                continue;
            }

            var wrapped = WrapString(lineSrc, font, lineWidth, emojiScale);
            for (int i = 0; i < wrapped.size(); i++)
                outLines.addElement(wrapped.elementAt(i));
        }

        string[] result = new string[outLines.size()];
        for (int i = 0; i < outLines.size(); i++)
        {
            result[i] = (string)outLines.elementAt(i);
        }
        return result;
    }

    private static void FlushBubble(Bubble b)
    {
        if (b.lines.size() == 0) return;
        b.yLine = currentBubY;
        UpdateBubblePos(b);
        currentBubY += b.h + (b.isSystemStyle ? GAP_SYS : GAP_CHAT);
        vBubbles.addElement(b);
    }

    private static void UpdateBubblePos(Bubble b)
    {
        mFont fnt  = mFont.tahoma_7_blue;
        int   maxW = 2;
        for (int i = 0; i < b.lines.size(); i++)
        {
            string line = (string)b.lines.elementAt(i);
            int    lw   = GetTextWidthWithEmoji(line, fnt, E_SCALE, true, b.chatItem);
            if (lw > maxW) maxW = lw;
        }
        if (b.voice != null)
        {
            maxW = System.Math.Max(maxW + VoiceChat.SPEAKER_GAP + VoiceChat.SPEAKER_VISUAL_W,
                VoiceChat.BUBBLE_MIN_CONTENT_W);
        }
        bool noNameStyle = b.isSystemStyle || string.IsNullOrEmpty(b.rawName);
        b.bubW = maxW + (noNameStyle ? 0 : (PAD_X_TAIL + PAD_X_FLAT));
        if (!noNameStyle && b.bubW < 15) b.bubW = 15;
        b.bubH = b.lines.size() * LINE_H + (noNameStyle ? 0 : PAD_Y * 2);
        if (!noNameStyle && b.lines.size() == 1) b.bubH = 20;

        int nameH = (b.isSystemStyle || string.IsNullOrEmpty(b.rawName)) ? 0 : NAME_H;
        b.w = b.bubW;
        b.h = nameH + b.bubH;
    }

    private static int GetBubbleX(Bubble b, int x, int w)
    {
        const int bXGap    = 1;

        if (b.isSystemStyle) return x + 4;

        if (b.isMe)
        {
            int bX = x + w - AVATAR_PAD_X - AVATAR_SZ - bXGap - b.bubW;
            return (bX < x + 2) ? (x + 2) : bX;
        }

        return x + AVATAR_PAD_X + AVATAR_SZ + bXGap;
    }

    private static void Draw9Slice(mGraphics g, int bX, int bY, int bW, int bH, bool isMe)
    {
        if (imgChatBubble == null) return;
        int imgW = mGraphics.getImageWidth(imgChatBubble);
        int imgH = mGraphics.getImageHeight(imgChatBubble);
        int sL   = (int)(imgW * SLICE_L), sR = (int)(imgW * SLICE_R), sMW = imgW - sL - sR;
        int sT   = (int)(imgH * SLICE_T), sB = (int)(imgH * SLICE_B), sMH = imgH - sT - sB;
        int dL   = sL, dR = sR, dMW = bW - dL - dR;
        int dT   = sT, dB = sB, dMH = bH - dT - dB;
        int trans = isMe ? 0 : mGraphics.TRANS_MIRROR;
        int xL    = isMe ? bX : (bX + bW - dL);
        int xR    = isMe ? (bX + bW - dR) : bX;
        int xM    = isMe ? (bX + dL) : (bX + dR);
        int y0    = bY, y1 = bY + dT, y2 = bY + bH - dB;

        g.drawRegion(imgChatBubble, 0,       0,      sL, sT, trans, xL, y0, 0);
        g.drawRegion(imgChatBubble, sL + sMW, 0,      sR, sT, trans, xR, y0, 0);
        g.drawRegion(imgChatBubble, 0,       sT+sMH, sL, sB, trans, xL, y2, 0);
        g.drawRegion(imgChatBubble, sL + sMW, sT+sMH, sR, sB, trans, xR, y2, 0);

        for (int dx = 0; dx < dMW; dx += sMW)
        {
            int rw = System.Math.Min(sMW, dMW - dx);
            int tx = xM + (isMe ? dx : (dMW - dx - rw));
            g.drawRegion(imgChatBubble, sL, 0,       rw, sT, trans, tx, y0, 0);
            g.drawRegion(imgChatBubble, sL, sT + sMH, rw, sB, trans, tx, y2, 0);
            for (int dy = 0; dy < dMH; dy += sMH)
            {
                int rh = System.Math.Min(sMH, dMH - dy);
                g.drawRegion(imgChatBubble, sL, sT, rw, rh, trans, tx, y1 + dy, 0);
            }
        }
        for (int dy = 0; dy < dMH; dy += sMH)
        {
            int rh = System.Math.Min(sMH, dMH - dy);
            g.drawRegion(imgChatBubble, 0,       sT, sL, rh, trans, xL, y1 + dy, 0);
            g.drawRegion(imgChatBubble, sL + sMW, sT, sR, rh, trans, xR, y1 + dy, 0);
        }
    }

    private static void ClearPointer()
    {
        GameCanvas.isPointerDown        = false;
        GameCanvas.isPointerClick       = false;
        GameCanvas.isPointerJustRelease = false;
    }

    private static void ConsumeClick()
    {
        GameCanvas.isPointerClick       = false;
        GameCanvas.isPointerJustRelease = false;
    }

    private static bool HandleMailPopupInput()
    {
        if (_openMail == null) return false;

        MailPopupLayout layout = GetMailPopupLayout();
        int totalH = GetMailPopupBodyContentHeight(layout);
        _mailPopupScroll.setStyle(totalH, 1, layout.bodyX, layout.bodyY, layout.bodyW, layout.bodyH, true, 1);
        if (GameCanvas.isPointerHoldIn(layout.bodyX, layout.bodyY, layout.bodyW, layout.bodyH) || _mailPopupScroll.pointerIsDowning)
        {
            _mailPopupScroll.updateKey();
        }
        _mailPopupScroll.updatecm();

        bool canClaim = _openMail.hasAttachment && !_openMail.claimed && !_openMail.attachmentReceived;
        int pointerX = GameCanvas.px;
        int pointerY = GameCanvas.py;
        bool isRelease = GameCanvas.isPointerJustRelease;
        BlockUnderlyingScrollInput();

        if (GameCanvas.isPointerDown)
        {
            _mailPopupClaimDown = canClaim && IsPointInRect(pointerX, pointerY, layout.claimX, layout.btnY, layout.btnW, layout.btnH);
            _mailPopupCloseDown = IsPointInRect(pointerX, pointerY, layout.closeX, layout.btnY, layout.btnW, layout.btnH);
            _mailPopupItemDown = GetMailPopupItemIndexAt(layout, pointerX, pointerY);
            return true;
        }

        if (isRelease)
        {
            if (!IsPointInRect(pointerX, pointerY, layout.x, layout.y, layout.w, layout.h))
            {
                _openMail = null;
                ResetMailPopupPressState();
                _mailPopupSelectedItem = -1;
                ConsumeClick();
                return true;
            }
            if (_mailPopupClaimDown && canClaim && IsPointInRect(pointerX, pointerY, layout.claimX, layout.btnY, layout.btnW, layout.btnH))
            {
                Service.gI().requestMailClaim(_openMail.id);
                JumpToNextUnclaimedMail();
                _mailPopupSelectedItem = -1;
                ResetMailPopupPressState();
                ConsumeClick();
                return true;
            }
            if (_mailPopupCloseDown && IsPointInRect(pointerX, pointerY, layout.closeX, layout.btnY, layout.btnW, layout.btnH))
            {
                bool needsConfirm = _openMail.hasAttachment && !_openMail.claimed && !_openMail.attachmentReceived;
                if (needsConfirm)
                {
                    Command yes = new Command("Xóa", _mailListener, CMD_DELETE_MAIL, _openMail.id);
                    Command no = new Command("Hủy", GameCanvas.instance, 8882, null);
                    GameCanvas.msgdlg.setInfo("Bạn có chắc muốn xóa thư này?", yes, null, no);
                    GameCanvas.msgdlg.show();
                }
                else
                {
                    Service.gI().requestMailDelete(_openMail.id);
                    _openMail = null;
                }
                ResetMailPopupPressState();
                ConsumeClick();
                return true;
            }

            Item mailItem = GetMailPopupItemAt(layout, _mailPopupItemDown, pointerX, pointerY);
            if (mailItem != null)
            {
                _mailPopupSelectedItem = _mailPopupItemDown;
                OpenChatItemInfo(mailItem);
            }
            ResetMailPopupPressState();
            ConsumeClick();
            return true;
        }

        return true;
    }

    private static void BlockUnderlyingScrollInput()
    {
        _contentScroll.pointerIsDowning = false;
        _emojiScroll.pointerIsDowning = false;
        _itemScroll.pointerIsDowning = false;
        ResetContentScrollDragGate();
    }

    private static void ResetMailPopupPressState()
    {
        _mailPopupClaimDown = false;
        _mailPopupCloseDown = false;
        _mailPopupItemDown = -1;
    }

    private static bool IsPointInRect(int px, int py, int x, int y, int w, int h)
    {
        return px >= x && px < x + w && py >= y && py < y + h;
    }

    private static void ResetContentScrollDragGate()
    {
        _contentScrollDragTracking = false;
        _contentScrollDragActive = false;
        _contentScrollDragStartX = 0;
        _contentScrollDragStartY = 0;
    }

    private static bool ShouldUpdateContentScrollInput(ContentPaneLayout cp)
    {
        if (_contentScroll.pointerIsDowning)
        {
            _contentScrollDragActive = true;
            return true;
        }

        if (!GameCanvas.isPointerDown)
        {
            ResetContentScrollDragGate();
            return false;
        }

        if (!GameCanvas.isPointerHoldIn(cp.x, cp.y, cp.w, cp.h))
        {
            ResetContentScrollDragGate();
            return false;
        }

        if (!_contentScrollDragTracking)
        {
            _contentScrollDragTracking = true;
            _contentScrollDragActive = false;
            _contentScrollDragStartX = GameCanvas.px;
            _contentScrollDragStartY = GameCanvas.py;
            return false;
        }

        int dx = Res.abs(GameCanvas.px - _contentScrollDragStartX);
        int dy = Res.abs(GameCanvas.py - _contentScrollDragStartY);
        if (!_contentScrollDragActive)
        {
            if (dy < CONTENT_SCROLL_START_THRESHOLD || dy <= dx)
                return false;
            _contentScrollDragActive = true;
        }
        return true;
    }

    private static bool IsContentTapRelease()
    {
        if (_contentScrollDragActive || _contentScroll.pointerIsDowning) return false;
        if (!_contentScrollDragTracking) return true;
        int dx = Res.abs(GameCanvas.px - _contentScrollDragStartX);
        int dy = Res.abs(GameCanvas.py - _contentScrollDragStartY);
        return dx < CONTENT_SCROLL_START_THRESHOLD && dy < CONTENT_SCROLL_START_THRESHOLD;
    }

    private static void UpdateBubblesIfNeeded(ContentPaneLayout cp)
    {
        var tab = GetCurrentTab();
        if (tab == null) return;
        bool hadNewMsgs = (lastMsgCount == -1 ||
                           lastSelectedTab != selectedTabIndex ||
                           tab.contents.size() != lastMsgCount ||
                           tab.lastMessageTime != lastTabMsgTime);
        if (hadNewMsgs)
        {
            // If the size didn't increase linearly, or we switch tabs, 
            // the list might have shifted (clear/wrap-around). Force a full rebuild.
            if (lastSelectedTab != selectedTabIndex || tab.contents.size() <= lastMsgCount)
            {
                vBubbles.removeAllElements();
                lastProcessedMsgIdx = -1;
                currentBubY = 0;
            }

            bool wasAtBottom = (_contentScroll.cmy >= _contentScroll.cmyLim - 5) || (_contentScroll.cmyLim <= 0);
            BuildBubbles(tab, cp.w);
            lastMsgCount = tab.contents.size();
            lastTabMsgTime = tab.lastMessageTime;
            _contentScroll.setStyle(currentBubY + 32, 1, cp.x, cp.y, cp.w, cp.h, true, 1);
            if (wasAtBottom) _contentScroll.cmtoY = _contentScroll.cmyLim;
        }
    }

    public static void updateKey()
    {
        if (!GameScr.isPaintTinNhan) return;
        EnsureTf();
        VoiceChat.UpdatePlayback();

        if (TryOpenPendingAvatarMenu()) return;

        PlusMenuLayout plusLayout = GetPlusMenuLayout();
        FooterLayout footerLayout = GetFooterLayout();
        ContentPaneLayout cpLayout = GetContentPaneLayout();

        int xBtn = GameScr.popupX + GameScr.popupW + 2, yBtn = 32;
        int wBtn = imgClose != null ? mGraphics.getImageWidth(imgClose)  : 20;
        int hBtn = imgClose != null ? mGraphics.getImageHeight(imgClose) : 20;
        isPointerDownClose = GameCanvas.isPointerDown &&
                             GameCanvas.isPointerHoldIn(xBtn, yBtn, wBtn, hBtn);
        if (isPointerDownClose && GameCanvas.isPointerClick)
        {
            GameScr.gI().resetButton();
            ClearPointer();
            return;
        }

        if (HandleItemInfoInput()) return;
        if (HandleMailPopupInput()) return;
        if (HandleMailFooterInput()) return;
        if (HandlePrivateFooterInput()) return;

        // --- Footer buttons (always active regardless of plus menu) ---
        bool isBlock = IsInputBlocked(out _);
        bool isSendCooldown = !VoiceChat.isMode && IsSendOnCooldown();
        _micDown = _sendDown = _plusDown = false;
        if (!isBlock)
        {
            bool isVoiceInputHandled = VoiceChat.HandleHoldInput(footerLayout.sendX, footerLayout.inputY, footerLayout.sendW, footerLayout.inputH);
            if (isVoiceInputHandled)
            {
                VoiceChat.UpdateRecordingState();
                _contentScroll.updatecm();
                UpdateBubblesIfNeeded(cpLayout);
                return;
            }

            if (GameCanvas.isPointerDown)
            {
                if (GameCanvas.isPointerHoldIn(footerLayout.micX, footerLayout.footerTop + 6, footerLayout.micW, 26)) _micDown = true;
                if (!isSendCooldown && GameCanvas.isPointerHoldIn(footerLayout.sendX, footerLayout.inputY, footerLayout.sendW, footerLayout.inputH)) _sendDown = true;
                if (GameCanvas.isPointerHoldIn(footerLayout.plusX, footerLayout.inputY, footerLayout.inputH, footerLayout.inputH)) _plusDown = true;
            }

            if (GameCanvas.isPointerClick && GameCanvas.isPointerJustRelease)
            {
                if (GameCanvas.isPointerHoldIn(footerLayout.micX, footerLayout.footerTop + 6, footerLayout.micW, 26))
                {
                    VoiceChat.ToggleMode(_tf);
                    ClearPointer(); return;
                }
                if (!VoiceChat.isMode && GameCanvas.isPointerHoldIn(footerLayout.sendX, footerLayout.inputY, footerLayout.sendW, footerLayout.inputH))
                {
                    if (isSendCooldown)
                    {
                        ClearPointer(); return;
                    }
                    TrySendMessage(); ClearPointer(); return;
                }
                if (GameCanvas.isPointerHoldIn(footerLayout.plusX, footerLayout.inputY, footerLayout.inputH, footerLayout.inputH))
                {
                    if (VoiceChat.isMode)
                    {
                        VoiceChat.ExitMode(_tf);
                    }

                    if (isShowPlusMenu) ClosePlusMenu();
                    else
                    {
                        RecreatePlusScrolls();
                        isShowPlusMenu = true;
                    }
                    ClearPointer(); return;
                }
            }

            if (!VoiceChat.isMode)
            {
                _tf.x      = footerLayout.micX + footerLayout.micW + 8;
                _tf.y      = footerLayout.inputY;
                _tf.width  = footerLayout.plusX - 4 - _tf.x;
                _tf.height = footerLayout.inputH;
                if (!isShowPlusMenu) _tf.update();
                if (GameCanvas.keyAsciiPress != 0)
                {
                    _tf.keyPressed(GameCanvas.keyAsciiPress);
                    GameCanvas.keyAsciiPress = 0;
                    return;
                }
            }
        }

        VoiceChat.UpdateRecordingState();

        // --- Plus menu handling (blocks all content scroll when open) ---
        if (isShowPlusMenu)
        {
            if (selectedPlusIdx < 0 || selectedPlusIdx > 8) selectedPlusIdx = 0;
            if (selectedPlusIdx == 0)
            {
                if (UpdateEmojiPanel(plusLayout))
                {
                    ClearPointer();
                    return;
                }
            }
            else if (selectedPlusIdx == 1)
            {
                UpdateItemPanel(plusLayout);
            }

            if (GameCanvas.isPointerJustRelease && GameCanvas.isPointerClick)
            {
                if (GameCanvas.isPointerHoldIn(plusLayout.gridX, plusLayout.innerY, plusLayout.gridSide, plusLayout.gridSide))
                {
                    int idx = GetPlusGridIndexAt(plusLayout, GameCanvas.px, GameCanvas.py);
                    if (idx >= 0)
                    {
                        SelectPlusTab(idx);
                        if (selectedPlusIdx == 2)
                        {
                            Char me = Char.getMyChar();
                            if (me != null)
                            {
                                string mapName = TileMap.mapName;
                                int zoneId = TileMap.zoneID;
                                int cx = me.cx;
                                int cy = me.cy;
                                string coordMsg = "<" + mapName + " - Khu " + zoneId + ": " + cx + "," + cy + "> ta đang ở đây!";
                                _tf.setText(coordMsg);
                            }
                        }
                    }
                    ClearPointer();
                    return;
                }
                else if (GameCanvas.isPointerHoldIn(plusLayout.menuX, plusLayout.menuY, plusLayout.menuW, plusLayout.menuH))
                {
                    if (IsPointerInPlusDetailArea(plusLayout)) return;
                    // Click inside plus menu but not on grid - consume
                    ClearPointer();
                    return;
                }
                else
                {
                    ClosePlusMenu();
                    ClearPointer();
                    return;
                }
            }

            // Plus menu is open: still update content scroll animation but block input
            _contentScroll.updatecm();

            UpdateBubblesIfNeeded(cpLayout);

            // Block fall-through to content scroll - do NOT call ClearPointer() here;
            // doing so would set isPointerDown=false every frame and break ongoing
            // scroll drags inside the emoji/item panels.
            return;
        }

        // --- Normal flow (plus menu closed) ---
        int tabPaneW = 82;
        int numTabs  = tabNames.Length + (activePrivateTab != null ? 1 : 0);
        int tabH     = (numTabs > 0 && numTabs * 25 > GameScr.popupH - 40)
                       ? (GameScr.popupH - 40) / numTabs : 25;

        if (GameCanvas.isPointerClick && GameCanvas.isPointerJustRelease)
        {
            for (int i = 0; i < numTabs; i++)
            {
                if (GameCanvas.isPointerHoldIn(
                        GameScr.popupX, GameScr.popupY + i * tabH, tabPaneW, tabH))
                {
                    if (selectedTabIndex != i)
                    {
                        selectedTabIndex = i;
                        lastMsgCount     = -1;
                        _contentScroll.clear();
                        ResetContentScrollDragGate();
                        ClearPointer();
                        return;
                    }
                    ClearPointer(); return;
                }
            }

            int mailX, mailY, mailW, mailH;
            GetMailButtonLayout(out mailX, out mailY, out mailW, out mailH);
            if (GameCanvas.isPointerHoldIn(mailX - 4, mailY - 4, mailW + 8, mailH + 8))
            {
                if (selectedTabIndex != MAIL_TAB_INDEX)
                {
                    selectedTabIndex = MAIL_TAB_INDEX;
                    lastMsgCount     = -1;
                    _contentScroll.clear();
                    Service.gI().requestMailList();
                    ResetContentScrollDragGate();
                }
                ClearPointer();
                return;
            }
        }

        if (selectedTabIndex == 5)
        {
            var privateTabs = GetPrivateTabs();
            int nItems      = privateTabs.size();
            int totalH      = 12 + nItems * PRIVATE_ROW_H + 20;
            _contentScroll.setStyle(nItems, PRIVATE_ROW_H, cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h, true, 1);
            _contentScroll.cmyLim = Math.Max(0, totalH - cpLayout.h);
        }
        else if (selectedTabIndex == MAIL_TAB_INDEX)
        {
            MyVector mails = TinNhanMail.GetMails();
            int nItems = mails.size();
            int totalH = 12 + nItems * MAIL_ROW_H + 20;
            _contentScroll.setStyle(nItems, MAIL_ROW_H, cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h, true, 1);
            _contentScroll.cmyLim = Math.Max(0, totalH - cpLayout.h);
        }
        else
        {
            _contentScroll.setStyle(currentBubY + 32, 1, cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h, true, 1);
        }

        bool isPointerClick       = GameCanvas.isPointerClick;
        bool isPointerJustRelease = GameCanvas.isPointerJustRelease;

        if ((selectedTabIndex <= 4 || selectedTabIndex == 6) &&
            UpdateMessageClicks(cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h, isPointerClick, isPointerJustRelease))
        {
            return;
        }

        // Content scroll - only when plus menu is closed
        if (ShouldUpdateContentScrollInput(cpLayout))
        {
            _contentScroll.updateKey();
        }
        _contentScroll.updatecm();

        if (selectedTabIndex == 5)
        {
            var privateTabs = GetPrivateTabs();
            // Block any click within the private message list area that falls into the footer
            PrivateFooterLayout fLayout = GetPrivateFooterLayout();
            bool isClickInFooter = GameCanvas.isPointerHoldIn(GameScr.popupX, fLayout.y, GameScr.popupW, GameCanvas.h - fLayout.y);

            if (!isClickInFooter && isPointerClick && isPointerJustRelease && IsContentTapRelease() &&
                GameCanvas.isPointerHoldIn(cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h))
            {
                int row = (GameCanvas.py + _contentScroll.cmy - cpLayout.y - 12) / PRIVATE_ROW_H;
                if (row >= 0 && row < privateTabs.size())
                {
                    activePrivateTab = (ChatTab)privateTabs.elementAt(row);
                    selectedTabIndex = 6;
                    lastMsgCount     = -1;
                    _contentScroll.clear();
                    ResetContentScrollDragGate();
                    ClearPointer(); return;
                }
            }
        }
        else if (selectedTabIndex == MAIL_TAB_INDEX)
        {
            MyVector mails = TinNhanMail.GetMails();
            // Block any click within the mail list area that falls into the footer
            PrivateFooterLayout fLayout = GetPrivateFooterLayout();
            bool isClickInFooter = GameCanvas.isPointerHoldIn(GameScr.popupX, fLayout.y, GameScr.popupW, GameCanvas.h - fLayout.y);

            if (!isClickInFooter && isPointerClick && isPointerJustRelease && IsContentTapRelease() &&
                GameCanvas.isPointerHoldIn(cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h))
            {
                int relY = GameCanvas.py + _contentScroll.cmy - cpLayout.y - 12;
                if (relY >= 0)
                {
                    int row = relY / MAIL_ROW_H;
                    if (row >= 0 && row < mails.size())
                    {
                        TinNhanMail.MailData mail = (TinNhanMail.MailData)mails.elementAt(row);
                        if (mail != null)
                        {
                            Service.gI().requestMailOpen(mail.id);
                            _openMail = mail;
                            _mailPopupSelectedItem = -1;
                            _mailPopupScroll.clear();
                            ClosePlusMenu();
                        }
                        ClearPointer();
                        return;
                    }
                }
            }
        }
        else
        {
            UpdateBubblesIfNeeded(cpLayout);
        }

        if ((selectedTabIndex <= 4 || selectedTabIndex == 6) &&
            UpdateAvatarClicks(cpLayout.x, cpLayout.y, cpLayout.w, cpLayout.h, isPointerClick, isPointerJustRelease))
        {
            return;
        }

        // Chỉ xử lý "thả tay" khi không còn nhấn. Nếu isPointerJustRelease còn sót từ lần trước
        // trong khi isPointerDown=true (pointerPressed không xóa cờ), đoạn này gọi ClearPointer
        // và tắt isPointerDown ngay frame chạm - làm "Nhấn nói" bị nhả tay giả.
        if (!GameCanvas.isPointerDown && GameCanvas.isPointerJustRelease && GameCanvas.isPointerClick)
        {
            if (!GameCanvas.isPointerHoldIn(
                    GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH))
                GameScr.gI().resetButton();
            ClearPointer();
        }
    }

    private static void TrySendMessage()
    {
        if (IsSendOnCooldown()) return;
        if (_tf == null) return;
        string txt = (_tf.getText() ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(txt)) return;
        string target = GetSendTarget();

        var me = Char.getMyChar();
        if (me != null && IsTrackedChatTarget(target))
        {
            SetCharMeta(me.cName, me.clevel, me.head);
        }

        GameScr.gI().onChatFromMe(txt, target);
        _tf.setText(string.Empty);
        lastMsgCount = -1;
        _sendCooldownUntil = mSystem.currentTimeMillis() + SEND_COOLDOWN_MS;
    }

    private static bool IsSendOnCooldown()
    {
        return GetSendCooldownRemaining() > 0;
    }

    // Keep one cooldown source of truth and optionally expose rounded seconds for UI.
    private static long GetSendCooldownRemaining(bool roundToSeconds = false)
    {
        long remaining = _sendCooldownUntil - mSystem.currentTimeMillis();
        if (remaining <= 0) return 0;
        return roundToSeconds ? ((remaining + 999) / 1000) : remaining;
    }

    private static int GetSendCooldownRemainingSeconds()
    {
        return (int)GetSendCooldownRemaining(true);
    }

    public static void StartSendCooldown()
    {
        _sendCooldownUntil = mSystem.currentTimeMillis() + SEND_COOLDOWN_MS;
    }

    public static void InvalidateMessageCache()
    {
        lastMsgCount = -1;
    }

    private static string GetSendTarget()
    {
        switch (selectedTabIndex)
        {
            case 2: return mResources.GLOBALCHAT[0];
            case 3: return mResources.CLANCHAT[0];
            case 4: return mResources.PARTYCHAT[0];
            case 6: return activePrivateTab != null ? activePrivateTab.ownerName : mResources.PUBLICCHAT[0];
            default: return mResources.PUBLICCHAT[0];
        }
    }

    private static bool IsTrackedChatTarget(string target)
    {
        return target.Equals(mResources.PUBLICCHAT[0]) ||
               target.Equals(mResources.GLOBALCHAT[0]) ||
               target.Equals(mResources.CLANCHAT[0]) ||
               target.Equals(mResources.PARTYCHAT[0]);
    }

    public static void paint(mGraphics g)
    {
        if (!GameScr.isPaintTinNhan) return;

        int tabPaneW = 82;

        g.setColor(5125166);
        g.fillRect(GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH);

        int numTabs = tabNames.Length + (activePrivateTab != null ? 1 : 0);
        int tabH    = (numTabs > 0 && numTabs * 25 > GameScr.popupH - 40)
                      ? (GameScr.popupH - 40) / numTabs : 25;

        for (int i = 0; i < numTabs; i++)
        {
            int tY = GameScr.popupY + i * tabH;
            g.setColor(i == selectedTabIndex ? 4924686 : 12353881);
            g.fillRect(GameScr.popupX, tY, tabPaneW, tabH);
            g.setColor(4924686);
            g.drawRect(GameScr.popupX, tY, tabPaneW, tabH);
            string tname = i < 6 ? tabNames[i] : activePrivateTab.ownerName;
            mFont.tahoma_7_white.drawString(g, tname, GameScr.popupX + tabPaneW / 2, tY + tabH / 2 - 7, mFont.CENTER);
        }
        PaintMailButton(g);

        g.setColor(8475203);
        g.fillRect(GameScr.popupX, GameScr.popupY + GameScr.popupH - 40, GameScr.popupW, 40);
        GameCanvas.paintz.paintFrameBorder(
            GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH, g);

        int footerY = GameScr.popupY + GameScr.popupH - 27;
        if (selectedTabIndex == MAIL_TAB_INDEX)
        {
            PaintMailFooter(g);
        }
        else if (selectedTabIndex == 5)
        {
            PaintPrivateFooter(g);
        }
        else if (IsInputBlocked(out string blockMsg))
        {
            if (!string.IsNullOrEmpty(blockMsg))
                mFont.tahoma_7_white.drawString(g, blockMsg,
                    GameScr.popupX + GameScr.popupW / 2, footerY, mFont.CENTER);
        }
        else PaintFooterActive(g);

        ContentPaneLayout cp = GetContentPaneLayout();
        g.setColor(1381656);
        g.fillRect(cp.x, cp.y, cp.w, cp.h);
        GameCanvas.paintz.paintFrameBorder(cp.x, cp.y, cp.w, cp.h, g);
        
        g.setClip(cp.x + 1, cp.y + 1, cp.w - 2, cp.h - 2);
        g.translate(0, -_contentScroll.cmy);
        PaintContent(g, cp.x, cp.y, cp.w, cp.h);
        GameCanvas.resetTrans(g);
        VoiceChat.PaintRecordingOverlay(g, cp.x, cp.y, cp.w, cp.h);

        Image closeImg = isPointerDownClose ? imgCloseFocus : imgClose;
        if (closeImg != null)
            g.drawImage(closeImg, GameScr.popupX + GameScr.popupW + 2, 32, 0);

        if (isShowPlusMenu) PaintPlusMenu(g);
        if (_openMail != null) PaintMailPopup(g);
        GameCanvas.resetTrans(g);
    }

    private static void JumpToNextUnclaimedMail()
    {
        MyVector mails = TinNhanMail.GetMails();
        if (mails == null || mails.size() == 0 || _openMail == null) return;
        
        int currentIndex = -1;
        for (int i = 0; i < mails.size(); i++)
        {
            if (((TinNhanMail.MailData)mails.elementAt(i)).id == _openMail.id)
            {
                currentIndex = i;
                break;
            }
        }
        
        for (int i = 1; i <= mails.size(); i++)
        {
            int nextIdx = (currentIndex + i) % mails.size();
            TinNhanMail.MailData m = (TinNhanMail.MailData)mails.elementAt(nextIdx);
            if (m != null && m.hasAttachment && !m.claimed && !m.attachmentReceived)
            {
                Service.gI().requestMailOpen(m.id);
                _openMail = m;
                _mailPopupScroll.clear();
                return;
            }
        }
        _openMail = null;
    }

    private static void PaintMailButton(mGraphics g)
    {
        int x, y, w, h;
        GetMailButtonLayout(out x, out y, out w, out h);
        bool isFocus = selectedTabIndex == MAIL_TAB_INDEX ||
                       (GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(x - 4, y - 4, w + 8, h + 8));
        Image btn = isFocus && imgMailFocus != null ? imgMailFocus : imgMail;
        if (btn != null)
        {
            g.drawImage(btn, x, y, 0);
        }
        
        int unreadCount = TinNhanMail.GetUnreadMailCount();
        if (unreadCount > 0 && imgRedNode != null)
        {
            int nodeW = mGraphics.getImageWidth(imgRedNode);
            int nodeH = mGraphics.getImageHeight(imgRedNode);
            int dw = nodeW * 11 / 10; // Phóng to 10%
            int dh = nodeH * 11 / 10;
            int nodeX = x + w - nodeW / 2 - 12; 
            int nodeY = y - nodeH / 2; // Hạ thấp xuống 1px (bỏ -1)
            // Vẽ bằng drawRegion để có thể scale kích thước dw, dh
            g.drawRegion(imgRedNode, 0, 0, nodeW, nodeH, 0, nodeX + dw / 2, nodeY + dh / 2, mGraphics.HCENTER | mGraphics.VCENTER, dw, dh);
            
            string countStr = unreadCount.ToString();
            // 1 số -> xOff=3, 2 số -> xOff=2 (lùi trái 1px)
            int xOff = (countStr.Length == 1) ? 3 : 2;
            mFont.tahoma_7_white.drawString2(g, countStr, nodeX + nodeW / 2 + xOff, nodeY + nodeH / 2 - 6, mFont.CENTER, 5f);
        }
    }

    private static void PaintContent(mGraphics g, int x, int y, int w, int h)
    {
        if (selectedTabIndex == MAIL_TAB_INDEX)
        {
            PaintMailContent(g, x, y, w, h);
            return;
        }
        if (selectedTabIndex == 5)
        {
            var ptrs = GetPrivateTabs();
            if (ptrs.size() == 0)
            {
                mFont.tahoma_7_white.drawString(g, "Không có tin nhắn riêng",
                    x + w / 2, y + h / 2, mFont.CENTER);
                return;
            }
            for (int i = 0; i < ptrs.size(); i++)
            {
                var t    = (ChatTab)ptrs.elementAt(i);
                int rowY = y + 12 + i * PRIVATE_ROW_H;
                if (rowY + PRIVATE_ROW_H < y + _contentScroll.cmy || rowY > y + h + _contentScroll.cmy) continue;
                bool isActive = t == activePrivateTab;
                g.setColor(isActive ? 3092530 : 1381656);
                g.fillRect(x + 3, rowY, w - 6, PRIVATE_ROW_H - 5);
                g.setColor(isActive ? 15106082 : 3355446);
                g.drawRect(x + 3, rowY, w - 6, PRIVATE_ROW_H - 5);
                CharMeta meta = GetPrivateChatMeta(t.ownerName);
                int avatarCenterX = x + 25;
                int avatarCenterY = rowY + (PRIVATE_ROW_H - 5) / 2;
                Image avt = GetAvtImage(meta.headPart);
                if (avt != null)
                    g.drawImage(avt, avatarCenterX, avatarCenterY, mGraphics.VCENTER | mGraphics.HCENTER);
                if (imgKhungAvatar != null)
                {
                    g.drawImage(imgKhungAvatar, avatarCenterX, avatarCenterY, mGraphics.VCENTER | mGraphics.HCENTER);
                }
                else
                {
                    g.setColor(6710886);
                    g.drawRect(avatarCenterX - AVATAR_SZ / 2, avatarCenterY - AVATAR_SZ / 2, AVATAR_SZ, AVATAR_SZ);
                    g.setColor(16777215);
                    g.drawRect(avatarCenterX - AVATAR_SZ / 2 + 1, avatarCenterY - AVATAR_SZ / 2 + 1, AVATAR_SZ - 2, AVATAR_SZ - 2);
                }
                if (meta.level > 0)
                {
                    int lvX = avatarCenterX + AVATAR_SZ / 2 + 3;
                    int lvY = avatarCenterY + AVATAR_SZ / 2 - mFont.bigNumber_brown.getHeight() + 4;
                    mFont.bigNumber_brown.drawString2(g, meta.level.ToString(), lvX, lvY, mFont.RIGHT, 7.5f);
                }
                int textX = x + 48;
                int textMaxW = w - 58;
                long   diff  = mSystem.currentTimeMillis() - t.lastMessageTime;
                string timeS = diff > 86400000 ? (diff / 86400000) + " ngày trước"
                             : diff > 3600000  ? (diff / 3600000)  + " giờ trước"
                             : diff > 60000    ? (diff / 60000)    + " phút trước"
                             : "Vừa xong";
                int timeW = mFont.tahoma_7_white.getWidth(timeS) + 4;
                mFont.tahoma_7_yellow.drawString(g, FitTextWidth(t.ownerName, mFont.tahoma_7_yellow, textMaxW - timeW), textX, rowY + 6, 0);
                mFont.tahoma_7_white.drawString(g, timeS, x + w - 8, rowY + 6, mFont.RIGHT);
                string preview = "Chưa có tin nhắn";
                if (t.contents.size() > 0)
                {
                    preview = StripLegacyChatPrefix((string)t.contents.lastElement());
                    int ci  = preview.IndexOf(": ");
                    if (ci > 0) preview = preview.Substring(ci + 2);
                }
                preview = FitTextWidth(preview, mFont.tahoma_7_white, textMaxW);
                mFont.tahoma_7_white.drawString(g, preview, textX, rowY + 24, 0);
            }
            return;
        }
        if (vBubbles.size() == 0)
        {
            mFont.tahoma_7_white.drawString(g, "Chưa có tin nhắn",
                x + w / 2, y + h / 2, mFont.CENTER);
            g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
            return;
        }
        for (int i = 0; i < vBubbles.size(); i++)
        {
            var b       = (Bubble)vBubbles.elementAt(i);
            int screenY = y + 12 + b.yLine;
            if (screenY + b.h < y + _contentScroll.cmy || screenY > y + h + _contentScroll.cmy) continue;
            BubbleLayout layout = GetBubbleLayout(b, x, w, screenY);
            if (!layout.noNameStyle)
                Draw9Slice(g, layout.bubbleX, layout.bubY, b.bubW, b.bubH, b.isMe);
            mFont fnt = mFont.tahoma_7_blue;
            if (b.voice != null)
            {
                string line = b.lines.size() > 0 ? (string)b.lines.elementAt(0) : (b.voice.DurationSeconds + "\"");
                int frame = VoiceChat.IsPlaying(b.voice) ? ((GameCanvas.gameTick / 4) % 4) : 3;
                Image speaker = VoiceChat.GetSpeakerImage(frame);
                int textW = GetTextWidthWithEmoji(line, fnt, E_SCALE, true, b.chatItem);
                if (!b.isMe && speaker != null)
                {
                    int iconX = layout.textX + VoiceChat.SPEAKER_VISUAL_W / 2;
                    int iconY = layout.textY + LINE_H / 2;
                    g.drawRegion(speaker, 0, 0, mGraphics.getImageWidth(speaker), mGraphics.getImageHeight(speaker),
                        0, iconX, iconY, mGraphics.VCENTER | mGraphics.HCENTER);
                    DrawTextWithEmoji(g, line, layout.textX + VoiceChat.SPEAKER_VISUAL_W + VoiceChat.SPEAKER_GAP,
                        layout.textY, 0, fnt, E_SCALE, true, b.chatItem, b.isMe);
                }
                else
                {
                    DrawTextWithEmoji(g, line, layout.textX, layout.textY, 0, fnt, E_SCALE, true, b.chatItem, b.isMe);
                    if (speaker != null)
                    {
                        int iconX = layout.textX + textW + VoiceChat.SPEAKER_GAP + VoiceChat.SPEAKER_VISUAL_W / 2;
                        int iconY = layout.textY + LINE_H / 2;
                        g.drawRegion(speaker, 0, 0, mGraphics.getImageWidth(speaker), mGraphics.getImageHeight(speaker),
                            mGraphics.TRANS_MIRROR, iconX, iconY, mGraphics.VCENTER | mGraphics.HCENTER);
                    }
                }
            }
            else for (int j = 0; j < b.lines.size(); j++)
            {
                string line = (string)b.lines.elementAt(j);
                DrawTextWithEmoji(g, line, layout.textX, layout.textY + j * LINE_H, 0, fnt, E_SCALE, true, b.chatItem, b.isMe);
            }
            if (layout.showIdentity)
            {
                Image avt = GetAvtImage(b.headPart);
                if (avt != null)
                    g.drawImage(avt, layout.avatarCenterX, layout.avatarCenterY, mGraphics.VCENTER | mGraphics.HCENTER);
                if (imgKhungAvatar != null)
                    g.drawImage(imgKhungAvatar, layout.avatarCenterX, layout.avatarCenterY, mGraphics.VCENTER | mGraphics.HCENTER);
                if (b.level > 0)
                {
                    int lvX = layout.avatarCenterX + AVATAR_SZ / 2 - 2 + 5;
                    int lvY = layout.avatarCenterY + AVATAR_SZ / 2 - mFont.bigNumber_brown.getHeight() + 4;
                    mFont.bigNumber_brown.drawString2(g, b.level.ToString(), lvX, lvY, mFont.RIGHT, 7.5f);
                }
                mFont.tahoma_7_brown.drawString(g, b.rawName, layout.nameX, screenY,
                    b.isMe ? mFont.RIGHT : 0);
            }
        }
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
    }

    private static void PaintMailContent(mGraphics g, int x, int y, int w, int h)
    {
        MyVector mails = TinNhanMail.GetMails();
        if (mails.size() == 0)
        {
            mFont.tahoma_7_white.drawString(g, "Không có thư", x + w / 2, y + h / 2, mFont.CENTER);
            return;
        }

        EnsureMailImages();
        for (int i = 0; i < mails.size(); i++)
        {
            TinNhanMail.MailData mail = (TinNhanMail.MailData)mails.elementAt(i);
            if (mail == null) continue;
            int rowY = y + 12 + i * MAIL_ROW_H;
            if (rowY + MAIL_ROW_H < y + _contentScroll.cmy || rowY > y + h + _contentScroll.cmy) continue;
            
            bool isActive = _openMail != null && mail.id == _openMail.id;
            g.setColor(isActive ? 3092530 : 1381656);
            g.fillRect(x + 3, rowY, w - 6, MAIL_ROW_H - 2);
            g.setColor(isActive ? 15106082 : 3355446);
            g.drawRect(x + 3, rowY, w - 6, MAIL_ROW_H - 2);

            Image icon = mail.isRead ? imgThuEnd : imgThuOn;
            if (icon == null) icon = imgMail;
            int iconX = x + 24;
            int iconY = rowY + (MAIL_ROW_H - 2) / 2;
            if (icon != null)
            {
                g.drawImage(icon, iconX, iconY, mGraphics.VCENTER | mGraphics.HCENTER);
            }

            string remain = "Còn " + TinNhanMail.GetRemainDays(mail) + " ngày";
            int remainW = mFont.tahoma_7_white.getWidth(remain) + 4;
            int textX = x + 48;
            int titleMaxW = w - 58;
            int statusMaxW = w - 62 - remainW;
            mFont.tahoma_7_white.drawString(g, FitTextWidth(mail.title, mFont.tahoma_7_white, titleMaxW), textX, rowY + 4, 0);
            mFont.tahoma_7_white.drawString2(g, remain, x + w - 8, rowY + 20, mFont.RIGHT, 6.2f);

            string status = TinNhanMail.GetAttachmentStatus(mail);
            if (!string.IsNullOrEmpty(status))
            {
                mFont.tahoma_7_yellow.drawString2(g, FitTextWidth(status, mFont.tahoma_7_yellow, statusMaxW), textX, rowY + 20, 0, 6.2f);
            }
        }
    }

    private static void PaintMailPopup(mGraphics g)
    {
        if (_openMail == null) return;

        // The content pane sets a clip before calling PaintContent and may not reset it
        // (e.g. when selectedTabIndex == MAIL_TAB_INDEX the clip leaks here).
        // Always reset to full screen before drawing the popup overlay.
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        GameCanvas.resetTrans(g);

        MailPopupLayout layout = GetMailPopupLayout();
        g.setColor(1381656);
        g.fillRect(layout.x, layout.y, layout.w, layout.h);
        GameCanvas.paintz.paintFrameBorder(layout.x, layout.y, layout.w, layout.h, g);

        PaintRectFrame(g, layout.titleX, layout.titleY, MAIL_POPUP_TITLE_W, MAIL_POPUP_TITLE_H, 1381656, 3355446);
        mFont.tahoma_8b.drawString(g,
            FitTextWidth(_openMail.title, mFont.tahoma_8b, MAIL_POPUP_TITLE_W - 8),
            layout.titleX + MAIL_POPUP_TITLE_W / 2 + 1, layout.titleY + 4, mFont.CENTER);

        PaintMailPopupBody(g, layout);
        PaintMailPopupMeta(g, layout);
        PaintMailPopupItems(g, layout);

        bool canClaim = _openMail.hasAttachment && !_openMail.claimed && !_openMail.attachmentReceived;
        if (canClaim)
            PaintMailPopupButton(g, layout.claimX, layout.btnY, layout.btnW, layout.btnH, "Nhận", true);
        PaintMailPopupButton(g, layout.closeX, layout.btnY, layout.btnW, layout.btnH, "Xóa", true);
    }

    private static mFont GetFontFromColorTag(mFont current, string raw, out string stripped)
    {
        stripped = raw;
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("c") || raw.Length < 2) return current;
        string prefix = raw.Substring(0, 2);
        switch (prefix)
        {
            case "c0": stripped = raw.Substring(2); return mFont.tahoma_7_white;
            case "c1": stripped = raw.Substring(2); return mFont.tahoma_7b_yellow;
            case "c2": stripped = raw.Substring(2); return mFont.tahoma_7b_white;
            case "c3": stripped = raw.Substring(2); return mFont.tahoma_7_yellow;
            case "c4": stripped = raw.Substring(2); return mFont.tahoma_7b_red;
            case "c5": stripped = raw.Substring(2); return mFont.tahoma_7_red;
            case "c6": stripped = raw.Substring(2); return mFont.tahoma_7_grey;
            case "c7": stripped = raw.Substring(2); return mFont.tahoma_7b_blue;
            case "c8": stripped = raw.Substring(2); return mFont.tahoma_7_blue;
            case "c9": stripped = raw.Substring(2); return mFont.tahoma_7_green;
        }
        return current;
    }

    private static void PaintMailPopupBody(mGraphics g, MailPopupLayout layout)
    {
        string content = _openMail.content ?? string.Empty;
        string[] rawLines = content.Replace("\r", string.Empty).Split('\n');
        
        g.setClip(layout.bodyX, layout.bodyY, layout.bodyW, layout.bodyH);
        g.translate(0, -_mailPopupScroll.cmy);

        int lineY = layout.bodyY;
        mFont currentFont = mFont.tahoma_7_white;
        for (int i = 0; i < rawLines.Length; i++)
        {
            string raw = rawLines[i];
            if (string.IsNullOrEmpty(raw))
            {
                lineY += 10;
                continue;
            }

            string stripped;
            currentFont = GetFontFromColorTag(currentFont, raw, out stripped);
            string[] lines = currentFont.splitFontArray(stripped, layout.bodyW - 4);
            for (int j = 0; j < lines.Length; j++)
            {
                if (lineY + 12 >= layout.bodyY + _mailPopupScroll.cmy && lineY <= layout.bodyY + layout.bodyH + _mailPopupScroll.cmy)
                {
                    currentFont.drawString(g, lines[j], layout.bodyX + 2, lineY, 0);
                }
                lineY += 12;
            }
        }
        GameCanvas.resetTrans(g);
    }

    private static int GetMailPopupBodyContentHeight(MailPopupLayout layout)
    {
        if (_openMail == null) return 0;
        string content = _openMail.content ?? string.Empty;
        string[] rawLines = content.Replace("\r", string.Empty).Split('\n');
        int totalH = 0;
        mFont currentFont = mFont.tahoma_7_white;
        for (int i = 0; i < rawLines.Length; i++)
        {
            string raw = rawLines[i];
            if (string.IsNullOrEmpty(raw))
            {
                totalH += 10;
                continue;
            }

            string stripped;
            currentFont = GetFontFromColorTag(currentFont, raw, out stripped);
            string[] lines = currentFont.splitFontArray(stripped, layout.bodyW - 4);
            totalH += Math.Max(1, lines.Length) * 12;
        }
        return totalH;
    }

    private static void PaintMailPopupMeta(mGraphics g, MailPopupLayout layout)
    {
        string sender = string.IsNullOrEmpty(_openMail.sender) ? "Hệ thống" : _openMail.sender;
        string expire = FormatMailExpireTime(_openMail.expireAt);
        int metaY = ShouldPaintMailPopupItems()
            ? layout.metaY
            : layout.btnY - mFont.tahoma_7_yellow.getHeight() - 8;
        mFont.tahoma_7_yellow.drawString(g, FitTextWidth(sender, mFont.tahoma_7_yellow, layout.w / 2 - 20),
            layout.claimX, metaY, 0);
        mFont.tahoma_7_white.drawString(g, expire, layout.x + layout.w - 4, metaY, mFont.RIGHT);
    }

    private static string FormatMailExpireTime(long millis)
    {
        if (millis <= 0) return string.Empty;
        DateTime dt = mSystem.MillisToLocal(millis);
        return string.Format("{0:D2}:{1:D2}:{2:D2} {3:D2}/{4:D2}/{5}",
            dt.Hour, dt.Minute, dt.Second, dt.Day, dt.Month, dt.Year);
    }

    private static void PaintMailPopupItems(mGraphics g, MailPopupLayout layout)
    {
        if (!ShouldPaintMailPopupItems()) return;

        const int slotW = MAIL_REWARD_SLOT_W;
        const int gap = MAIL_REWARD_SLOT_GAP;
        int maxSlots = System.Math.Min(MAIL_REWARD_MAX_SLOTS, _openMail.attachments.size());
        int itemsX = layout.claimX;
        for (int i = 0; i < maxSlots; i++)
        {
            TinNhanMail.MailAttachment att = (TinNhanMail.MailAttachment)_openMail.attachments.elementAt(i);
            PaintMailRewardSlot(g, att, itemsX + i * (slotW + gap), layout.itemsY, slotW, i == _mailPopupSelectedItem);
        }
    }

    private static int GetMailPopupItemIndexAt(MailPopupLayout layout, int px, int py)
    {
        if (!ShouldPaintMailPopupItems()) return -1;

        const int slotW = MAIL_REWARD_SLOT_W;
        const int gap = MAIL_REWARD_SLOT_GAP;
        int maxSlots = System.Math.Min(MAIL_REWARD_MAX_SLOTS, _openMail.attachments.size());
        int itemsX = layout.claimX;
        for (int i = 0; i < maxSlots; i++)
        {
            int x = itemsX + i * (slotW + gap);
            if (IsPointInRect(px, py, x, layout.itemsY, slotW, slotW)) return i;
        }
        return -1;
    }

    private static Item GetMailPopupItemAt(MailPopupLayout layout, int itemIndex, int px, int py)
    {
        if (itemIndex < 0 || !ShouldPaintMailPopupItems()) return null;

        const int slotW = MAIL_REWARD_SLOT_W;
        const int gap = MAIL_REWARD_SLOT_GAP;
        int maxSlots = System.Math.Min(MAIL_REWARD_MAX_SLOTS, _openMail.attachments.size());
        if (itemIndex >= maxSlots) return null;

        int x = layout.claimX + itemIndex * (slotW + gap);
        if (!IsPointInRect(px, py, x, layout.itemsY, slotW, slotW)) return null;
        TinNhanMail.MailAttachment att = (TinNhanMail.MailAttachment)_openMail.attachments.elementAt(itemIndex);
        return att != null ? att.item : null;
    }

    private static bool ShouldPaintMailPopupItems()
    {
        return _openMail != null && !_openMail.claimed && !_openMail.attachmentReceived &&
               _openMail.attachments != null && _openMail.attachments.size() > 0;
    }

    private static void PaintMailRewardSlot(mGraphics g, TinNhanMail.MailAttachment att, int x, int y, int slotW, bool selected)
    {
        if (att == null) return;

        Item item = att.item;
        bool isItem = item != null && item.template != null;
        int bgColor = 1184276;
        int iconId = att.iconId;
        string label = att.label;

        if (isItem)
        {
            iconId = ItemTemplates.getIcon(item.template.id);
            label = item.quantity > 1 ? item.quantity.ToString() : label;
            bgColor = item.upgrade >= 4 ? GetItemUpgradeColor(item.upgrade) : (item.isLock ? 1184276 : 1184276);
        }

        g.setColor(bgColor);
        g.fillRect(x + 1, y + 1, slotW - 1, slotW - 1);
        SmallImage.drawSmallImage(g, GRID_BG_ICON, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
        g.setColor(SLOT_BORDER);
        g.drawRect(x, y, slotW, slotW);

        if (iconId > 0)
        {
            if (isItem && GameCanvas.gameTick % 6 == 0) item.indexFrame = (item.indexFrame + 1) % 3;
            if (isItem && item.isNewitem()) g.drawImage(GameCanvas.backitem, x + slotW / 2, y + slotW / 2, 3);
            if (isItem) SmallImage.drawSmallImageNew(g, iconId, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, item.indexFrame);
            else SmallImage.drawSmallImage(g, iconId, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
        }

        if (isItem && item.upgrade > 0)
            GameScr.gI().paintUpgradeEffect(x + slotW / 2, y + slotW / 2, item.upgrade, g);

        if (!string.IsNullOrEmpty(label))
        {
            mFont.number_yellow.drawString(g, label, x + slotW - mFont.number_yellow.getWidth(label) + 2,
                y + slotW - mFont.number_yellow.getHeight() + 2, 0);
        }

        if (selected)
        {
            // Single drawRect = 1px thin border - same as normal slot-border thickness.
            g.setColor(16777215);
            g.drawRect(x, y, slotW, slotW);
        }
    }

    private static void PaintMailPopupButton(mGraphics g, int x, int y, int w, int h, string text, bool enabled)
    {
        bool focus = enabled && GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(x, y, w, h);
        Image img = focus ? GameScr.imgLbtnFocus : GameScr.imgLbtn;
        if (img != null) g.drawImageScale(img, x, y, w, h, 0);
        else PaintRectFrame(g, x, y, w, h, enabled ? BUTTON_BG_NORMAL : BUTTON_BG_DISABLED, enabled ? BUTTON_BORDER : BUTTON_BORDER_DISABLED);

        mFont font = enabled ? mFont.tahoma_7b_yellow : mFont.tahoma_7_grey;
        font.drawString(g, text, x + w / 2 + 2, y + (h - font.getHeight()) / 2 - 1, mFont.CENTER);
    }

    private static void PaintPrivateFooter(mGraphics g)
    {
        PrivateFooterLayout layout = GetPrivateFooterLayout();
        bool hasPrivate = GetPrivateTabs().size() > 0;
        bool hasSelected = activePrivateTab != null && activePrivateTab.type == 2 && ChatManager.gI().findTab(activePrivateTab.ownerName) == activePrivateTab;
        PaintPrivateFooterButton(g, layout.clearAllX, layout.y, layout.w, layout.h, "Xóa tất cả", hasPrivate);
        PaintPrivateFooterButton(g, layout.clearSelectedX, layout.y, layout.w, layout.h, "Xóa đã chọn", hasSelected);
    }

    private static void PaintPrivateFooterButton(mGraphics g, int x, int y, int w, int h, string text, bool enabled)
    {
        bool down = enabled && GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(x, y, w, h);
        int fill = !enabled ? BUTTON_BG_DISABLED : down ? BUTTON_BG_PRESSED : BUTTON_BG_NORMAL;
        int border = enabled ? BUTTON_BORDER : BUTTON_BORDER_DISABLED;
        PaintRectFrame(g, x, y, w, h, fill, border);
        mFont font = enabled ? mFont.tahoma_7_white : mFont.tahoma_7_grey;
        // Adjust vertical offset slightly for visual centering
        int textY = y + (h - font.getHeight()) / 2 - 1;
        font.drawString(g, text, x + w / 2 + 3, textY, mFont.CENTER);
    }

    private static bool HandleMailFooterInput()
    {
        if (selectedTabIndex != MAIL_TAB_INDEX) return false;
        
        PrivateFooterLayout layout = GetPrivateFooterLayout();
        // Consume any pointer event in the footer area to prevent bleed-through to the list
        bool inFooter = GameCanvas.isPointerHoldIn(GameScr.popupX, layout.y - 9, GameScr.popupW, GameCanvas.h - (layout.y - 9));
        
        if (!GameCanvas.isPointerClick || !GameCanvas.isPointerJustRelease) 
        {
            return inFooter;
        }

        if (GameCanvas.isPointerHoldIn(layout.clearAllX, layout.y, layout.w, layout.h))
        {
            Command yes = new Command("Xác nhận", _mailListener, CMD_DELETE_ALL, null);
            Command no = new Command("Hủy", GameCanvas.instance, 8882, null);
            GameCanvas.msgdlg.setInfo("Bạn có chắc muốn xóa TẤT CẢ thư?", yes, null, no);
            GameCanvas.msgdlg.show();
            ClearPointer();
            return true;
        }
        if (GameCanvas.isPointerHoldIn(layout.clearSelectedX, layout.y, layout.w, layout.h))
        {
            Service.gI().requestMailDeleteClaimed();
            ClearPointer();
            return true;
        }
        return inFooter;
    }

    private static void PaintMailFooter(mGraphics g)
    {
        PrivateFooterLayout layout = GetPrivateFooterLayout();
        PaintMailFooterButton(g, layout.clearAllX, layout.y, layout.w, layout.h, "Xóa hết", true);
        PaintMailFooterButton(g, layout.clearSelectedX, layout.y, layout.w, layout.h, "Xóa đã nhận", true);
    }

    private static void PaintMailFooterButton(mGraphics g, int x, int y, int w, int h, string text, bool enabled)
    {
        PaintPrivateFooterButton(g, x, y, w, h, text, enabled);
    }

    private static bool HandlePrivateFooterInput()
    {
        if (selectedTabIndex != 5) return false;

        PrivateFooterLayout layout = GetPrivateFooterLayout();
        // Consume any pointer event in the footer area to prevent bleed-through to the list
        bool inFooter = GameCanvas.isPointerHoldIn(GameScr.popupX, layout.y - 9, GameScr.popupW, GameCanvas.h - (layout.y - 9));

        if (!GameCanvas.isPointerClick || !GameCanvas.isPointerJustRelease)
        {
            return inFooter;
        }

        if (GameCanvas.isPointerHoldIn(layout.clearAllX, layout.y, layout.w, layout.h))
        {
            DeleteAllPrivateChats();
            ClearPointer();
            return true;
        }
        if (GameCanvas.isPointerHoldIn(layout.clearSelectedX, layout.y, layout.w, layout.h))
        {
            DeleteSelectedPrivateChat();
            ClearPointer();
            return true;
        }
        return inFooter;
    }

    private static void DeleteSelectedPrivateChat()
    {
        if (activePrivateTab == null || activePrivateTab.type != 2)
        {
            return;
        }
        ChatManager.gI().removePrivateTab(activePrivateTab);
        activePrivateTab = null;
        selectedTabIndex = 5;
        lastMsgCount = -1;
        _contentScroll.clear();
        ResetContentScrollDragGate();
    }

    private static void DeleteAllPrivateChats()
    {
        ChatManager.gI().removeAllPrivateTabs();
        activePrivateTab = null;
        selectedTabIndex = 5;
        lastMsgCount = -1;
        _contentScroll.clear();
        ResetContentScrollDragGate();
    }

    private static EmojiInfo FindEmoji(int id)
    {
        if (!isLoadedEmojis) LoadEmojis();
        for (int i = 0; i < vEmojis.size(); i++)
        {
            var em = (EmojiInfo)vEmojis.elementAt(i);
            if (em.id == id) return em;
        }
        return null;
    }

    private static void PaintFooterActive(mGraphics g)
    {
        FooterLayout layout = GetFooterLayout();
        Image micImg = VoiceChat.isMode
            ? (_micDown ? VoiceChat.imgKeyBoardf : VoiceChat.imgKeyBoard)
            : (_micDown ? VoiceChat.imgVoicef   : VoiceChat.imgVoice);
        if (micImg != null)
            g.drawImage(micImg, layout.micX + layout.micW / 2, layout.footerTop + 19,
                mGraphics.VCENTER | mGraphics.HCENTER);
        if (!VoiceChat.isMode) _tf?.paint(g);
        g.setClip(0, -200, GameCanvas.w, 200 + GameCanvas.h);
        PaintRectFrame(g, layout.plusX, layout.inputY, layout.inputH, layout.inputH,
            _plusDown ? BUTTON_BG_PRESSED : BUTTON_BG_NORMAL, BUTTON_BORDER);
        g.setColor(16777215);
        int cx = layout.plusX + layout.inputH / 2, cy = layout.inputY + layout.inputH / 2;
        g.fillRect(cx - 6, cy - 1, 12, 2);
        g.fillRect(cx - 1, cy - 6,  2, 12);

        bool isSendCooldown = !VoiceChat.isMode && IsSendOnCooldown();
        string sendLabel = isSendCooldown ? GetSendCooldownRemainingSeconds() + "s" : (VoiceChat.isMode ? "Nhấn nói" : "Gửi");

        bool isVoiceActive = VoiceChat.isMode && (_sendDown || VoiceChat.IsActive);
        int bgCol = isSendCooldown
            ? BUTTON_BG_DISABLED
            : (isVoiceActive ? BUTTON_BG_VOICE_ACTIVE : (_sendDown ? BUTTON_BG_PRESSED : BUTTON_BG_NORMAL));
        int bdCol = isSendCooldown ? BUTTON_BORDER_DISABLED : BUTTON_BORDER;
        PaintRectFrame(g, layout.sendX, layout.inputY, layout.sendW, layout.inputH, bgCol, bdCol);
        if (VoiceChat.isMode && (isVoiceActive || VoiceChat.IsRecording))
        {
            string rightLabel = "Giữ";
            if (VoiceChat.IsRecording)
            {
                int remainingMs = VoiceChat.VOICE_RECORD_MAX_MS - (int)(mSystem.currentTimeMillis() - VoiceChat.RecordStartMs);
                if (remainingMs < 0) remainingMs = 0;
                rightLabel = ((remainingMs + 999) / 1000) + "s";
            }
            else if (VoiceChat.IsPendingStart)
            {
                rightLabel = "...";
            }
            mFont.tahoma_7b_white.drawString(g, rightLabel, layout.sendX + layout.sendW - 18,
                layout.inputY + (layout.inputH - mFont.tahoma_7b_white.getHeight()) / 2 - 1, mFont.CENTER);
        }
        else
        {
            mFont.tahoma_7b_white.drawString(g, sendLabel, layout.sendX + layout.sendW / 2,
                layout.inputY + (layout.inputH - mFont.tahoma_7b_white.getHeight()) / 2 - 1, mFont.CENTER);
        }
    }

    // Reuse frame drawing for plus-menu cells and right-side panels to reduce repeated UI paint code.
    private static void PaintPlusMenu(mGraphics g)
    {
        PlusMenuLayout layout = GetPlusMenuLayout();
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        g.setColor(BUTTON_BG_NORMAL);
        g.fillRect(layout.menuX, layout.menuY, layout.menuW, layout.menuH);
        GameCanvas.paintz.paintFrameBorder(layout.menuX, layout.menuY, layout.menuW, layout.menuH, g);
        g.setColor(PANEL_BORDER);
        g.drawRect(layout.gridX, layout.innerY, layout.gridSide, layout.gridSide);
        int      cellSz = 41, margin = 4, midGap = 5;
        string[] labels = { "Biểu cảm", "Vật phẩm", "Tọa độ", "4", "5", "6", "7", "8", "9" };
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                int  cX  = layout.gridX + margin + col * (cellSz + midGap);
                int  cY  = layout.innerY + margin + row * (cellSz + midGap);
                int  idx = row * 3 + col;
                bool sel = (idx == selectedPlusIdx);
                PaintRectFrame(g, cX, cY, cellSz, cellSz, sel ? 9384448 : 3937280, sel ? 16777215 : 12215825);
                if (idx < labels.Length)
                {
                    string lb = labels[idx];
                    int    tx = cX + cellSz / 2 + 3;
                    int    ty = cY + cellSz / 2 - 3;
                    if (lb.Contains(" "))
                    {
                        string[] lparts = lb.Split(' ');
                        mFont.tahoma_7_white.drawString(g, lparts[0], tx, ty - 8, mFont.CENTER);
                        mFont.tahoma_7_white.drawString(g, lparts[1], tx, ty + 2, mFont.CENTER);
                    }
                    else
                    {
                        mFont.tahoma_7_white.drawString(g, lb, tx, ty - 5, mFont.CENTER);
                    }
                }
            }
        }
        if (layout.rightW <= 20) return;
        PaintRectFrame(g, layout.rightX, layout.innerY, layout.rightW, layout.gridSide,
            selectedPlusIdx == 0 ? 5315328 : BUTTON_BG_NORMAL, PANEL_BORDER);
        if (selectedPlusIdx == 0)
        {
            EmojiPanelLayout emojiLayout = GetEmojiPanelLayout(layout);
            g.setClip(layout.rightX, layout.innerY + EMOJI_TOP_CLIP_OFFSET,
                layout.rightW, layout.emVisH - EMOJI_TOP_CLIP_OFFSET);
            for (int i = 0; i < vEmojis.size(); i++)
            {
                int col  = i % emojiLayout.cols;
                int row  = i / emojiLayout.cols;
                int relY = row * EM_CELL - _emojiScroll.cmy;
                if (relY + EM_CELL < 0 || relY > layout.emVisH) continue;
                int cellX = emojiLayout.startX + col * EM_CELL;
                int cellY = layout.innerY + relY;
                if (i == selectedEmojiIdx)
                {
                    g.setColor(16777215);
                    g.drawRect(cellX + 1, cellY + 1, EM_CELL - 2, EM_CELL - 2);
                }
                var em = (EmojiInfo)vEmojis.elementAt(i);
                if (imgEmojis[em.imgIdx] == null || em.frames.size() == 0) continue;
                int        fIdx = (int)((GameCanvas.gameTick / em.fps) % em.frames.size());
                EmojiFrame f    = (EmojiFrame)em.frames.elementAt(fIdx);
                int        dw   = 20;
                int        dh   = 20;
                g.drawRegion(imgEmojis[em.imgIdx], f.x, f.y, f.w, f.h, 0,
                    cellX + EM_CELL / 2, cellY + EM_CELL / 2,
                    mGraphics.VCENTER | mGraphics.HCENTER, dw, dh);
            }
            g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
            GameScr.resetTranslate(g);
        }
        else if (selectedPlusIdx == 1)
        {
            PaintItemPanel(g, layout);
        }
    }

    private static bool UpdateEmojiPanel(PlusMenuLayout layout)
    {
        EnsureTf();
        EmojiPanelLayout emojiLayout = GetEmojiPanelLayout(layout);
        bool isPointerClick = GameCanvas.isPointerClick;
        bool wasPointerDown = GameCanvas.isPointerDown;
        bool wasPointerJustRelease = GameCanvas.isPointerJustRelease;
        ScrollResult scrollResult = null;
        int releaseX = GameCanvas.px;
        int releaseY = GameCanvas.py;

        // Match GameScr pattern: setStyle every frame to keep bounds current.
        _emojiScroll.setStyle(emojiLayout.rows, EM_CELL, layout.rightX, layout.innerY, layout.rightW, layout.emVisH, true, emojiLayout.cols);

        // Guard updateKey exactly like GameScr.scrMain: only call when pointer is
        // inside the panel OR a drag is already in progress.
        if (GameCanvas.isPointerHoldIn(layout.rightX, layout.innerY, layout.rightW, layout.emVisH)
            || _emojiScroll.pointerIsDowning)
        {
            scrollResult = _emojiScroll.updateKey();
        }
        _emojiScroll.updatecm();
        bool isCleanTapRelease = wasPointerJustRelease && !wasPointerDown;
        if (scrollResult != null && scrollResult.isFinish && isPointerClick && isCleanTapRelease &&
            IsStrictTap(releaseX, releaseY))
        {
            int idx = GetEmojiIndexAt(layout, emojiLayout, releaseX, releaseY);
            if (idx >= 0 && idx < vEmojis.size())
            {
                EmojiInfo emoji = (EmojiInfo)vEmojis.elementAt(idx);
                _tf.setText(_tf.getText() + "#" + emoji.id);
                selectedEmojiIdx = idx;
                ClearPointer();
                return true;
            }
        }
        return false;
    }

    private static void UpdateItemPanel(PlusMenuLayout layout)
    {
        const int tabCount = 3;
        if (layout.itemContentW <= 0 || layout.itemContentH <= 0) return;

        // Tab click must be checked BEFORE scroll so a quick tap on the tab row
        // is not swallowed by the scroll handler.
        int tabW = layout.itemContentW / tabCount;
        if (GameCanvas.isPointerJustRelease && GameCanvas.isPointerClick &&
            GameCanvas.isPointerHoldIn(layout.itemTabX, layout.itemTabY, layout.itemContentW, layout.itemTabH))
        {
            int idx = (GameCanvas.px - layout.itemTabX) / System.Math.Max(1, tabW);
            if (idx >= 0 && idx < tabCount)
            {
                SelectItemTab(idx);
                ClearPointer();
                return;
            }
        }

        EnsureBoxDataLoadedIfNeeded();

        int rows = GetItemPanelRowCount(layout);
        int rowH = GetItemPanelRowHeight();
        int cols = GetItemGridCols(layout.itemContentW);
        bool isPointerClick = GameCanvas.isPointerClick;
        bool wasPointerDown = GameCanvas.isPointerDown;
        bool wasPointerJustRelease = GameCanvas.isPointerJustRelease;
        ScrollResult scrollResult = null;
        int releaseX = GameCanvas.px;
        int releaseY = GameCanvas.py;

        // Match GameScr pattern: setStyle each frame, then guard updateKey.
        _itemScroll.setStyle(rows, rowH, layout.itemContentX, layout.itemContentY, layout.itemContentW, layout.itemContentH, true, cols);

        if (GameCanvas.isPointerHoldIn(layout.itemContentX, layout.itemContentY, layout.itemContentW, layout.itemContentH)
            || _itemScroll.pointerIsDowning)
        {
            scrollResult = _itemScroll.updateKey();
        }
        _itemScroll.updatecm();
        bool isCleanTapRelease = wasPointerJustRelease && !wasPointerDown;
        if (scrollResult != null && scrollResult.isFinish && isPointerClick && isCleanTapRelease &&
            IsStrictTap(releaseX, releaseY))
        {
            int selected = GetItemPanelIndexAt(layout, releaseX, releaseY);
            if (selected >= 0)
            {
                Item item = GetPanelItemBySelectedIndex(selected);
                if (item != null)
                {
                    selectedItemSlot = selected;
                    string text = FormatChatItemText(item);
                    _tf.setText(text);
                    SetPendingChatItemRef(item, text);
                    ClearPointer();
                }
            }
        }
    }

    private static int GetItemPanelRowHeight()
    {
        return GameScr.indexSize;
    }

    private static int GetItemPanelRowCount(PlusMenuLayout layout)
    {
        int cols = GetItemGridCols(layout.itemContentW);
        Item[] items = GetCurrentItemPanelItems();
        return System.Math.Max(EMPTY_ITEM_ROWS, GetGridRowCount(GetCurrentItemPanelSlotCount(items), cols));
    }

    private static int GetItemGridCols(int width)
    {
        return System.Math.Max(1, (width - 8) / GameScr.indexSize);
    }

    private static Item[] GetCurrentItemTabSource()
    {
        Char me = Char.getMyChar();
        if (me == null) return new Item[0];
        if (selectedItemTabIdx == 1) return me.arrItemBox ?? new Item[0];
        return me.arrItemBag ?? new Item[0];
    }

    private static Item GetPanelItemBySelectedIndex(int selectedIdx)
    {
        if (selectedIdx < 0) return null;

        if (selectedItemTabIdx == 2)
        {
            Item[] equips = GetEquipItemsAsArray();
            return (equips != null && selectedIdx < equips.Length) ? equips[selectedIdx] : null;
        }

        Item[] items = GetCurrentItemPanelItems();
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null && items[i].indexUI == selectedIdx) return items[i];
        }
        return null;
    }

    private static void EnsureBoxDataLoadedIfNeeded()
    {
        Char me = Char.getMyChar();
        if (selectedItemTabIdx != 1 || me == null) return;
        if (me.arrItemBox != null)
        {
            _requestedItemBox = false;
            return;
        }
        if (_requestedItemBox) return;
        _requestedItemBox = true;
        Service.gI().requestItem(4);
    }

    private static MyVector GetEquippedItems()
    {
        MyVector list = new MyVector();
        Char me = Char.getMyChar();
        if (me == null || me.arrItemBody == null) return list;

        for (int i = 0; i < me.arrItemBody.Length; i++)
        {
            Item item = me.arrItemBody[i];
            if (item != null) list.addElement(item);
        }
        return list;
    }

    private static Item[] GetCurrentItemPanelItems()
    {
        return selectedItemTabIdx == 2 ? GetEquipItemsAsArray() : GetCurrentItemTabSource();
    }

    private static int GetCurrentItemPanelSlotCount(Item[] items)
    {
        if (items == null || items.Length == 0) return 0;
        if (selectedItemTabIdx == 2) return items.Length;

        int maxSlotIndex = -1;
        for (int i = 0; i < items.Length; i++)
        {
            Item item = items[i];
            if (item != null && item.indexUI > maxSlotIndex) maxSlotIndex = item.indexUI;
        }
        return System.Math.Max(items.Length, maxSlotIndex + 1);
    }

    private static bool UseIndexUIForCurrentItemPanel()
    {
        return selectedItemTabIdx != 2;
    }

    private static string GetItemPanelEmptyMessage()
    {
        switch (selectedItemTabIdx)
        {
            case 1: return "Đang tải rương đồ";
            case 2: return "Chưa có trang bị";
            default: return "Chưa có dữ liệu";
        }
    }

    private static void PaintItemPanel(mGraphics g, PlusMenuLayout layout)
    {
        string[] itemTabs = { "Hành trang", "Rương đồ", "Trang bị" };
        int tabW = layout.itemContentW / itemTabs.Length;
        for (int i = 0; i < itemTabs.Length; i++)
        {
            int tx = layout.itemTabX + i * tabW;
            int tw = (i == itemTabs.Length - 1) ? layout.itemContentW - i * tabW : tabW - 2;
            g.setColor(i == selectedItemTabIdx ? 9449984 : 3937280);
            g.fillRect(tx, layout.itemTabY, tw, layout.itemTabH);
            g.setColor(13342771);
            g.drawRect(tx, layout.itemTabY, tw, layout.itemTabH);
            mFont.tahoma_7_white.drawString(g, itemTabs[i], tx + tw / 2, layout.itemTabY + 3, mFont.CENTER);
        }

        PaintRectFrame(g, layout.itemContentX, layout.itemContentY, layout.itemContentW, layout.itemContentH, 5315328, PANEL_BORDER);
        g.setClip(layout.itemContentX + 1, layout.itemContentY + 1, layout.itemContentW - 2, layout.itemContentH - 2);
        g.translate(0, -_itemScroll.cmy);
        PaintItemGrid(g, layout);
        GameCanvas.resetTrans(g);
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
    }

    private static void PaintItemGrid(mGraphics g, PlusMenuLayout layout)
    {
        int cell = GameScr.indexSize;
        int cols = GetItemGridCols(layout.itemContentW);
        int startX = layout.itemContentX + 4;
        int startY = layout.itemContentY + 4;
        int rows = GetItemPanelRowCount(layout);
        Item[] items = GetCurrentItemPanelItems();
        bool useIndexUI = UseIndexUIForCurrentItemPanel();

        // g.translate(0, -_itemScroll.cmy) is already applied by the caller.
        // Cull in translated (screen) space: visible window is [contentY, contentY+contentH].
        // rowY is in world space so visible if: rowY - cmy is in that window.
        for (int row = 0; row < rows; row++)
        {
            int rowY = startY + row * cell;
            int screenRowY = rowY - _itemScroll.cmy;
            if (screenRowY + cell < layout.itemContentY || screenRowY > layout.itemContentY + layout.itemContentH) continue;

            for (int col = 0; col < cols; col++)
            {
                int cellX = startX + col * cell;
                SmallImage.drawSmallImage(g, GRID_BG_ICON, cellX + cell / 2, rowY + cell / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
                g.setColor(SLOT_BORDER);
                g.drawRect(cellX, rowY, cell, cell);
            }
        }

        PaintGridItems(g, layout, items, startX, startY, cell, cols, useIndexUI);
    }

    private static Item[] GetEquipItemsAsArray()
    {
        MyVector items = GetEquippedItems();
        Item[] arr = new Item[items.size()];
        for (int i = 0; i < items.size(); i++) arr[i] = (Item)items.elementAt(i);
        return arr;
    }

    private static void PaintGridItems(mGraphics g, PlusMenuLayout layout, Item[] items, int startX, int startY, int cell, int cols, bool useIndexUI)
    {
        if (items == null || items.Length == 0)
        {
            mFont.tahoma_7_white.drawString(g, GetItemPanelEmptyMessage(),
                layout.itemContentX + layout.itemContentW / 2,
                layout.itemContentY + layout.itemContentH / 2 - 6, mFont.CENTER);
            return;
        }

        for (int i = 0; i < items.Length; i++)
        {
            Item item = items[i];
            if (item == null || item.template == null) continue;

            int idx = useIndexUI ? item.indexUI : i;
            int row = idx / cols;
            int col = idx - row * cols;
            int x = startX + col * cell;
            int y = startY + row * cell;
            int screenY = y - _itemScroll.cmy;
            if (screenY + cell < layout.itemContentY || screenY > layout.itemContentY + layout.itemContentH) continue;
            PaintGridItem(g, item, x, y, cell);
            if (item.quantity > 1)
            {
                mFont.number_yellow.drawString(g, item.quantity.ToString(),
                    x + cell, y + cell - mFont.number_yellow.getHeight() + 1, 1);
            }
            if (idx == selectedItemSlot)
            {
                // Single drawRect = 1px thin border, matching normal slot-border thickness.
                g.setColor(16777215);
                g.drawRect(x, y, cell, cell);
            }
        }
    }

    // Item cell paint now funnels repeated background drawing through one helper without changing effects/order.
    private static void PaintGridItem(mGraphics g, Item item, int x, int y, int cell)
    {
        if (item == null || item.template == null) return;
        int upgrade = !item.isTypeMounts() ? item.upgrade : 0;
        int fillColor = (upgrade >= 4) ? GetItemUpgradeColor(upgrade) : (item.isLock ? 1184276 : 1184276);
        PaintGridItemBase(g, x, y, cell, fillColor, upgrade >= 4);
        if (upgrade > 0)
            GameScr.gI().paintUpgradeEffect(x + cell / 2, y + cell / 2, upgrade, g);

        if (GameCanvas.gameTick % 6 == 0) item.indexFrame = (item.indexFrame + 1) % 3;
        if (item.isNewitem()) g.drawImage(GameCanvas.backitem, x + cell / 2, y + cell / 2, 3);
        SmallImage.drawSmallImageNew(g, item.template.iconID, x + cell / 2, y + cell / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, item.indexFrame);
    }

    private static void PaintGridItemBase(mGraphics g, int x, int y, int cell, int fillColor, bool isUpgradeHighlight)
    {
        g.setColor(fillColor);
        g.fillRect(x + 1, y + 1, cell - (isUpgradeHighlight ? 1 : 2), cell - (isUpgradeHighlight ? 1 : 2));
        SmallImage.drawSmallImage(g, GRID_BG_ICON, x + cell / 2, y + cell / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
    }

    private static int GetItemUpgradeColor(int upgrade)
    {
        int[] colors =
        {
            0, 0, 0, 0, 600841, 600841, 667658, 667658, 3346944, 3346688,
            4199680, 5052928, 3276851, 3932211, 4587571, 5046280, 6684682, 3359744
        };
        if (upgrade < 0) upgrade = 0;
        if (upgrade >= colors.Length) upgrade = colors.Length - 1;
        return colors[upgrade];
    }

    // Reuse the visible-bubble scan for both message hit-tests and avatar hit-tests.
    private static bool TryGetPointerBubble(int contentX, int contentY, int contentW, int contentH, bool avatarOnly,
        out Bubble bubble, out BubbleLayout layout)
    {
        bubble = null;
        layout = new BubbleLayout();
        for (int i = 0; i < vBubbles.size(); i++)
        {
            Bubble currentBubble = (Bubble)vBubbles.elementAt(i);
            int screenY = contentY + 12 + currentBubble.yLine - _contentScroll.cmy;
            if (screenY + currentBubble.h < contentY || screenY > contentY + contentH) continue;

            BubbleLayout currentLayout = GetBubbleLayout(currentBubble, contentX, contentW, screenY);
            bool isHit = avatarOnly
                ? (currentLayout.showIdentity &&
                   GameCanvas.isPointerHoldIn(currentLayout.avatarX, screenY + 2, AVATAR_SZ, AVATAR_SZ))
                : GameCanvas.isPointerHoldIn(currentLayout.hitX, currentLayout.hitY, currentLayout.hitW, currentLayout.hitH);
            if (!isHit) continue;

            bubble = currentBubble;
            layout = currentLayout;
            return true;
        }
        return false;
    }

    private static bool UpdateMessageClicks(int x, int y, int w, int h, bool isPointerClick, bool isPointerJustRelease)
    {
        if (!isPointerJustRelease || !isPointerClick) return false;
        if (!IsContentTapRelease()) return false;
        if (!GameCanvas.isPointerHoldIn(x, y, w, h))   return false;

        Bubble bubble;
        BubbleLayout bubbleLayout;
        if (!TryGetPointerBubble(x, y, w, h, false, out bubble, out bubbleLayout)) return false;

        // Hit-test for @mentions inside text lines - Prioritize specific segment clicks
        int clickedLineIdx = (GameCanvas.py + _contentScroll.cmy - bubbleLayout.hitY) / LINE_H;
        if (clickedLineIdx >= 0 && clickedLineIdx < bubble.lines.size())
        {
            string lineText = (string)bubble.lines.elementAt(clickedLineIdx);
            MyVector parts = ParseToParts(lineText, mFont.tahoma_7_blue, E_SCALE, true, bubble.chatItem);
            int curX = bubbleLayout.textX;
            int pointerX = GameCanvas.px;
            for (int k = 0; k < parts.size(); k++)
            {
                MessagePart p = (MessagePart)parts.elementAt(k);
                if (pointerX >= curX && pointerX < curX + p.w)
                {
                    if (p.type == PartType.Mention)
                    {
                        string name = p.text.Substring(1).TrimEnd(':').Trim();
                        PerformAvatarAction(name);
                        ConsumeClick();
                        return true;
                    }
                    break;
                }
                curX += p.w;
            }
        }

        if (bubble.voice != null)
        {
            VoiceChat.TogglePlayback(bubble.voice);
            ConsumeClick();
            return true;
        }

        if (bubble.chatItem != null)
        {
            OpenChatItemInfo(bubble.chatItem);
            ConsumeClick();
            return true;
        }

        if (bubble.coordLink.isValid)
        {
            GoToCoordLink(bubble.coordLink);
            ConsumeClick();
            return true;
        }

        return false;
    }

    private static bool TryParseCoordLink(string line, out CoordLink coordLink)
    {
        coordLink = new CoordLink();
        try
        {
            string clean = StripLegacyChatPrefix(line);
            int lt = clean.IndexOf('<');
            int gt = clean.IndexOf('>', lt + 1);
            if (lt == -1 || gt == -1) return false;

            string coord = clean.Substring(lt + 1, gt - lt - 1).Trim();
            int khuIdx = coord.LastIndexOf(" - Khu ");
            if (khuIdx == -1) return false;

            string mapPart = coord.Substring(0, khuIdx).Trim();
            string rest = coord.Substring(khuIdx + 7).Trim();

            int zoneSep = rest.IndexOf(':');
            if (zoneSep == -1) return false;

            int zoneId;
            if (!int.TryParse(rest.Substring(0, zoneSep).Trim(), out zoneId))
                return false;

            int mapId = -1;
            int idStart = mapPart.LastIndexOf('[');
            int idEnd = mapPart.LastIndexOf(']');
            if (idStart >= 0 && idEnd > idStart)
            {
                int.TryParse(mapPart.Substring(idStart + 1, idEnd - idStart - 1), out mapId);
                mapPart = mapPart.Substring(0, idStart).Trim();
            }
            if (mapId < 0)
            {
                mapId = ResolveMapIdByName(mapPart);
                if (mapId < 0) return false;
            }

            string[] coords = rest.Substring(zoneSep + 1).Trim().Split(',');
            if (coords.Length < 2) return false;

            int targetX;
            int targetY;
            if (!int.TryParse(coords[0].Trim(), out targetX) ||
                !int.TryParse(coords[1].Trim(), out targetY))
                return false;

            coordLink = new CoordLink
            {
                isValid = true,
                mapName = mapPart,
                mapId = mapId,
                zoneId = zoneId,
                targetX = targetX,
                targetY = targetY
            };
            return true;
        }
        catch (Exception ex)
        {
            Out.LogError("TryParseCoordLink Error: " + ex.Message);
        }
        return false;
    }

    private static void GoToCoordLink(CoordLink coordLink)
    {
        if (!coordLink.isValid) return;
        Functions.Auto.Handle.S(new Functions.Auto.GoAuto(
            coordLink.mapId,
            coordLink.zoneId,
            coordLink.targetX,
            coordLink.targetY));
    }

    private static int ResolveMapIdByName(string mapName)
    {
        if (string.IsNullOrEmpty(mapName) || TileMap.mapNames == null) return -1;
        for (int i = 0; i < TileMap.mapNames.Length; i++)
        {
            string s = TileMap.mapNames[i];
            if (!string.IsNullOrEmpty(s) && s.Equals(mapName, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }


    private static bool UpdateAvatarClicks(int x, int y, int w, int h, bool isPointerClick, bool isPointerJustRelease)
    {
        if (!isPointerJustRelease || !isPointerClick) return false;
        if (!GameCanvas.isPointerHoldIn(x, y, w, h))   return false;

        Bubble bubble;
        BubbleLayout bubbleLayout;
        if (!TryGetPointerBubble(x, y, w, h, true, out bubble, out bubbleLayout)) return false;

        PerformAvatarAction(bubble.rawName);
        ConsumeClick();
        return true;
    }

    private static void PerformAvatarAction(string name)
    {
        if (string.IsNullOrEmpty(name)) return;

        var me = Char.getMyChar();
        if ((me != null && name.Equals(me.cName))) return;

        string alert = mResources.SERVER_ALERT;
        if (!string.IsNullOrEmpty(alert) &&
            (name.Equals(alert) ||
             (alert.Length >= 5 && name.StartsWith(alert.Substring(0, 5))))) return;

        _pendingAvatarMenuName = name;
    }

    private static bool TryOpenPendingAvatarMenu()
    {
        if (string.IsNullOrEmpty(_pendingAvatarMenuName)) return false;

        string name = _pendingAvatarMenuName;
        _pendingAvatarMenuName = null;

        MyVector commands = new MyVector();
        commands.addElement(new Command(mResources.CHAR_ORDER[7], 12002, name));
        commands.addElement(new Command(mResources.TEAMLEADER_SELECT[2], 110803, name));
        commands.addElement(new Command(mResources.MOVETO, 14020, name));
        commands.addElement(new Command(mResources.CHAR_ORDER[6], 1108041, name));

        if (commands.size() == 0) return false;

        GameCanvas.menu.startAt(commands, 0);
        GameCanvas.menu.wait = 10;
        ClearPointer();
        return true;
    }
}

}