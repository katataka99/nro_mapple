namespace W3
{
using System;

public static class Ranking
{
	public sealed class Row
	{
		public int rank;
		public sbyte classId;
		public string name;
		public string clanName;
		public string value;
		public bool isMe;
	}

	public sealed class Data
	{
		public int type; // 0: hiện chỉ số, 1: ẩn chỉ số để đua
		public string title;
		public string[] columns;
		public Row[] rows;
	}

	public sealed class TabDef
	{
		public string name;
		public string[] subs;
	}

	static int _tabIdx, _subIdx, _page;
	static int _selectedRow = -1;
	static bool _expanded;
	static Data _data;

	static int _lx, _ly, _clipH, _sepX, _vx, _vy, _vw;
	static int _leftHeight = -1, _lastPopupX = -1, _lastPopupY = -1, _lastPopupW = -1, _lastPopupH = -1;

	static readonly Scroll _leftScroll = new Scroll();

	static TabDef[] _tabs = new TabDef[0];

	static int TabH => GameScr.imgLbtn?.getHeight() ?? 26;
	static int TabW => GameScr.imgLbtn?.getWidth() ?? 70;
	static int SubH => Math.Max(1, (int)(TabH * 39f / 42f));
	static int SubW => Math.Max(1, (int)(TabW * 126f / 138f));

	const bool UseLocalData = false;
	const int RowPerPage = 7;
	const int HeaderH = 18;
	const int RowH = 24;
	const int FooterH = 20;
	const int RankBoxH = 20;
	const int Pad = 4;
	const int TableTopOffset = 6;
	const int TableBodyOffset = 25;
	const int RankBgColor = 6627840;
	const int FooterBgColor = 4337191;
	const int RowSelectBorderColor = 16777215;
	const int RowBorderColor = 13932896;
	const int RowMeBorderColor = 16776960;

	public static void resetState()
	{
		_tabIdx = 0;
		_subIdx = 0;
		_page = 0;
		_selectedRow = -1;
		_expanded = true;
		_tabs = new TabDef[0];
		_leftScroll.clear();
		ApplyData(null);
		RequestConfig();
	}

	public static void clear()
	{
		_data = null;
		_page = 0;
		_selectedRow = -1;
		_tabs = new TabDef[0];
		_leftScroll.clear();
		_leftHeight = -1;
		_lastPopupX = _lastPopupY = _lastPopupW = _lastPopupH = -1;
	}

	public static void onMessage(Message msg)
	{
		try
		{
			sbyte action = msg.reader().readByte();
			if (action == 0)
			{
				ApplyConfig(ReadConfig(msg));
				return;
			}
			if (action != 1) return;

			Data data = new Data();
			data.type = msg.reader().readByte();
			data.title = msg.reader().readUTF();

			int colCount = msg.reader().readUnsignedByte();
			data.columns = new string[colCount];
			for (int i = 0; i < colCount; i++)
			{
				data.columns[i] = msg.reader().readUTF();
			}

			int rowCount = msg.reader().readUnsignedByte();
			data.rows = new Row[rowCount];
			for (int i = 0; i < rowCount; i++)
			{
				data.rows[i] = new Row
				{
					rank = msg.reader().readInt(),
					classId = msg.reader().readByte(),
					name = msg.reader().readUTF(),
					clanName = msg.reader().readUTF(),
					value = msg.reader().readUTF()
				};
			}
			ApplyData(data);
		}
		catch (Exception)
		{
			ApplyData(null);
		}
	}

	public static void paint(mGraphics g)
	{
		if (!GameScr.isPaintRanking) return;
		CalcLayout();

		GameScr.resetTranslate(g);
		GameCanvas.paintz.paintFrame(GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH, g);
		GameScr.paintTitle2(g, "Bảng Xếp Hạng", GameScr.popupX + GameScr.popupW / 2, GameScr.popupY);
		PaintSeparator(g);
		PaintLeft(g);
		PaintRankBox(g);
		PaintTable(g);
		PaintFooter(g);
		GameScr.resetTranslate(g);
	}

	public static void updateKey()
	{
		if (!GameScr.isPaintRanking) return;
		if (GameCanvas.currentDialog != null || GameCanvas.menu.showMenu)
		{
			GameCanvas.clearKeyHold();
			GameCanvas.clearKeyPressed();
			return;
		}

		CalcLayout();
		_leftScroll.setStyle(CalcLeftHeight(), 1, _lx, _ly, TabW + 8, _clipH, true, 1);
		ScrollResult ls = _leftScroll.updateKey();
		_leftScroll.updatecm();

		if (GameCanvas.isTouch && ls.isFinish)
		{
			HandleLeftTap();
		}
		if (GameCanvas.isTouch && GameCanvas.isPointerClick && GameCanvas.isPointerJustRelease && HandleRowTap())
		{
			GameCanvas.isPointerClick = false;
			GameCanvas.isPointerJustRelease = false;
			GameCanvas.clearKeyHold();
			GameCanvas.clearKeyPressed();
			return;
		}
		if (GameCanvas.isPointerClick && GameCanvas.isPointerJustRelease && HandlePageTap())
		{
			GameCanvas.isPointerClick = false;
			GameCanvas.isPointerJustRelease = false;
		}
		if (GameCanvas.keyPressedz[Key.NUM4] || GameCanvas.keyPressedz[23])
		{
			ChangePage(-1);
		}
		else if (GameCanvas.keyPressedz[Key.NUM6] || GameCanvas.keyPressedz[22])
		{
			ChangePage(1);
		}
		GameCanvas.clearKeyHold();
		GameCanvas.clearKeyPressed();
	}

	static void PaintSeparator(mGraphics g)
	{
		int[] sepColors = { 4475471, 9672086, 11448241, 4940146 };
		for (int i = 0; i < sepColors.Length; i++)
		{
			g.setColor(sepColors[i]);
			g.fillRect1px(_sepX, GameScr.popupY, 1, GameScr.popupH - 1, i);
		}
	}

	static void PaintLeft(mGraphics g)
	{
		_leftScroll.setStyle(CalcLeftHeight(), 1, _lx, _ly, TabW + 8, _clipH, true, 1);
		_leftScroll.setClip(g, _lx, _ly, TabW + 8, _clipH);
		int y = _ly;
		TabDef[] tabs = GetTabs();
		string[] subs = GetCurrentSubs();
		for (int i = 0; i < tabs.Length; i++)
		{
			DrawBtn(g, _lx, y, TabW, TabH, tabs[i].name, _tabIdx == i, mFont.tahoma_7b_white);
			y += TabH + 2;
			if (_expanded && _tabIdx == i)
			{
				for (int j = 0; j < subs.Length; j++)
				{
					DrawBtnScale(g, _lx + 8, y, SubW, SubH, subs[j], _subIdx == j, mFont.tahoma_7_white);
					y += SubH + 1;
				}
			}
		}
		GameScr.resetTranslate(g);
	}

	static void PaintTable(mGraphics g)
	{
		Data data = _data;
		if (data == null)
		{
			mFont.tahoma_7_white.drawString(g, mResources.EMPTY_INFO, _vx + _vw / 2, _vy + 55, mFont.CENTER);
			return;
		}

		int tableX = _vx + Pad + 2;
		int tableW = _vw - Pad * 2 - 4;
		int footerY = GameScr.popupY + GameScr.popupH - FooterH;
		int tableY = GameScr.popupY + TableTopOffset;
		int bodyY = GameScr.popupY + TableBodyOffset;
		int rowPitch = RowH;
		int rowBoxH = RowH - 4;
		int listH = Math.Min(RowPerPage * rowPitch, footerY - bodyY - 4);

		int[] colX = GetColumnX(tableX, tableW, data.columns);
		int rowTextY = tableY + (HeaderH - mFont.tahoma_7_yellow.getHeight()) / 2 - 2;
		for (int i = 0; i < data.columns.Length; i++)
		{
			mFont.tahoma_7_yellow.drawString(g, data.columns[i], colX[i], rowTextY, GetColumnAnchor(i, data.columns.Length));
		}

		g.setColor(1184276);
		g.fillRect(tableX - 2, bodyY - 2, tableW + 4, listH + 4);

		Row[] rows = data.rows ?? new Row[0];
		int start = _page * RowPerPage;
		for (int slot = 0; slot < RowPerPage; slot++)
		{
			int rowIdx = start + slot;
			int rowY = bodyY + slot * rowPitch;
			int rowBoxX = tableX + 2;
			int rowBoxY = rowY + 2;
			int rowBoxW = tableW - 4;
			g.setColor(rowIdx == _selectedRow ? 3092530 : 1381656);
			g.fillRect(rowBoxX, rowBoxY, rowBoxW, rowBoxH);
			g.setColor(rowIdx == _selectedRow ? 15106082 : (rowIdx < rows.Length && rows[rowIdx].isMe ? RowMeBorderColor : 3355446));
			g.drawRect(rowBoxX, rowBoxY, rowBoxW, rowBoxH);
			if (rowIdx < rows.Length)
			{
				PaintRow(g, rows[rowIdx], rowBoxY, rowBoxH, colX, data);
			}
		}
	}

	static void PaintRow(mGraphics g, Row row, int rowY, int rowH, int[] colX, Data data)
	{
		int colCount = data.columns.Length;
		int textY = rowY + (rowH - mFont.tahoma_7_white.getHeight()) / 2 - 2;
		mFont rankFont = row.rank <= 3 ? mFont.tahoma_7_yellow : mFont.tahoma_7_white;
		rankFont.drawString(g, row.rank.ToString(), colX[0], textY, mFont.CENTER);

		if (IsClanBoard())
		{
			mFont.tahoma_7_white.drawString(g, FitText(mFont.tahoma_7_white, row.name ?? string.Empty, colX[2] - colX[1] - 18), colX[1], textY, GetColumnAnchor(1, colCount));
			if (colCount >= 4)
			{
				mFont.tahoma_7_white.drawString(g, FitText(mFont.tahoma_7_white, string.IsNullOrEmpty(row.clanName) ? "-" : row.clanName, colX[3] - colX[2] - 22), colX[2], textY, GetColumnAnchor(2, colCount));
				mFont.tahoma_7_yellow.drawString(g, DisplayValue(row.value, data.type), colX[3], textY, GetColumnAnchor(3, colCount));
				return;
			}
			mFont.tahoma_7_white.drawString(g, DisplayValue(row.value, data.type), colX[2], textY, GetColumnAnchor(2, colCount));
			return;
		}

		short iconId = row.classId > 0 ? Party.getClassIcon(row.classId) : (short)-1;
		if (iconId > 0)
		{
			SmallImage.drawSmallImage(g, iconId, colX[1] - 13, rowY + rowH / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
		}
		mFont nameFont = row.isMe ? mFont.tahoma_7_yellow : mFont.tahoma_7_white;
		nameFont.drawString(g, FitText(nameFont, row.name ?? string.Empty, colX[2] - colX[1] - 18), colX[1], textY, GetColumnAnchor(1, colCount));
		mFont.tahoma_7_white.drawString(g, FitText(mFont.tahoma_7_white, string.IsNullOrEmpty(row.clanName) ? "-" : row.clanName, colX[3] - colX[2] - 22), colX[2], textY, GetColumnAnchor(2, colCount));
		mFont.tahoma_7_yellow.drawString(g, DisplayValue(row.value, data.type), colX[3], textY, GetColumnAnchor(3, colCount));
	}

	static void PaintFooter(mGraphics g)
	{
		int x = _sepX + 2;
		int w = GameScr.popupX + GameScr.popupW - x;
		int y = GameScr.popupY + GameScr.popupH - FooterH;

		mFont.tahoma_7b_white.drawString(g, (_page + 1) + "/" + GetPageCount(), x + w / 2, y + 1, mFont.CENTER);
		PaintPageArrow(g, x + w / 2 - 70, y + 1, false, CanPrevPage());
		PaintPageArrow(g, x + w / 2 + 60, y + 1, true, CanNextPage());
	}

	static void PaintPageArrow(mGraphics g, int x, int y, bool right, bool enabled)
	{
		Image img = right ? GameScr.imgArrow : GameScr.imgInvArrow;
		Image imgPressed = right ? GameScr.imgArrow2 : GameScr.imgInvArrowF;
		bool pressed = enabled && GameCanvas.isPointerDown && GameCanvas.isPointerHoldIn(x - 6, y - 5, 28, FooterH + 10);
		Image draw = pressed && imgPressed != null ? imgPressed : img;
		if (draw != null)
		{
			g.drawImage(draw, x, y, 0);
			return;
		}
		g.setColor(enabled ? 16777215 : 8421504);
		g.fillRect(x, y + 7, 18, 4);
	}

	static void HandleLeftTap()
	{
		int px = GameCanvas.pxFirst;
		int py = GameCanvas.pyFirst;
		if (px < _lx || px > _lx + TabW + 8 || py < _ly || py > _ly + _clipH) return;

		int realY = py + _leftScroll.cmy;
		int y = _ly;
		TabDef[] tabs = GetTabs();
		string[] subs = GetCurrentSubs();
		for (int i = 0; i < tabs.Length; i++)
		{
			if (realY >= y && realY < y + TabH)
			{
				Sound.play(Sound.MBClick, 0.5f);
				string[] tabSubs = GetSubs(i);
				if (_tabIdx == i)
				{
					_expanded = tabSubs.Length > 0 && !_expanded;
				}
				else
				{
					_tabIdx = i;
					_subIdx = 0;
					_expanded = tabSubs.Length > 0;
				}
				_leftHeight = -1;
				RequestTab();
				return;
			}
			y += TabH + 2;
			if (_expanded && _tabIdx == i)
			{
				for (int j = 0; j < subs.Length; j++)
				{
					if (realY >= y && realY < y + SubH)
					{
						Sound.play(Sound.MBClick, 0.5f);
						_subIdx = j;
						RequestTab();
						return;
					}
					y += SubH + 1;
				}
			}
		}
	}

	static bool HandlePageTap()
	{
		int x = _sepX + 2;
		int w = GameScr.popupX + GameScr.popupW - x;
		int y = GameScr.popupY + GameScr.popupH - FooterH;
		if (GameCanvas.isPointerHoldIn(x + w / 2 - 78, y - 2, 36, FooterH + 4))
		{
			return ChangePage(-1);
		}
		if (GameCanvas.isPointerHoldIn(x + w / 2 + 52, y - 2, 36, FooterH + 4))
		{
			return ChangePage(1);
		}
		return false;
	}

	static bool HandleRowTap()
	{
		if (IsClanBoard() || _data == null || _data.rows == null) return false;
		int tableX = _vx + Pad + 2;
		int tableW = _vw - Pad * 2 - 4;
		int bodyY = GameScr.popupY + TableBodyOffset;
		int px = GameCanvas.px;
		int py = GameCanvas.py;
		if (px < tableX || px > tableX + tableW || py < bodyY || py > bodyY + RowPerPage * RowH) return false;

		int slot = (py - bodyY) / RowH;
		int rowIdx = _page * RowPerPage + slot;
		if (slot < 0 || slot >= RowPerPage || rowIdx < 0 || rowIdx >= _data.rows.Length) return false;

		Row row = _data.rows[rowIdx];
		if (row == null || string.IsNullOrEmpty(row.name) || row.isMe) return false;
		_selectedRow = rowIdx;
		Sound.play(Sound.MBClick, 0.5f);
		OpenPlayerMenu(row.name);
		return true;
	}

	static void OpenPlayerMenu(string name)
	{
		MyVector menu = new MyVector();
		menu.addElement(new Command(mResources.CHAR_ORDER[7], 12002, name));
		menu.addElement(new Command(mResources.CHAR_ORDER[6], 1108041, name));
		menu.addElement(new Command(mResources.CHAR_ORDER[3], 110803, name));
		GameCanvas.menu.startAt(menu, 0);
	}

	static bool ChangePage(int delta)
	{
		int pageCount = GetPageCount();
		int next = _page + delta;
		if (next < 0 || next >= pageCount) return false;
		_page = next;
		_selectedRow = -1;
		Sound.play(Sound.MBClick, 0.5f);
		return true;
	}

	static void RequestTab()
	{
		_page = 0;
		ClampSelection();
		if (GetTabs().Length == 0)
		{
			ApplyData(null);
			return;
		}
		Service.gI().requestRankingData(_tabIdx, _subIdx);
	}

	static void RequestConfig()
	{
		Service.gI().requestRankingConfig();
	}

	public static void refresh()
	{
		Service.gI().requestRankingRefresh(_tabIdx, _subIdx);
	}

	static void ApplyData(Data data)
	{
		_data = data ?? new Data { type = 0, title = string.Empty, columns = new string[0], rows = new Row[0] };
		if (_data.columns == null) _data.columns = new string[0];
		if (_data.rows == null) _data.rows = new Row[0];

		string myName = Char.getMyChar()?.cName;
		string myClan = Char.getMyChar()?.cClanName;
		for (int i = 0; i < _data.rows.Length; i++)
		{
			Row row = _data.rows[i];
			if (row == null) continue;
			if (IsClanBoard())
			{
				row.isMe = !string.IsNullOrEmpty(myClan) && myClan.Equals(row.name);
			}
			else
			{
				row.isMe = !string.IsNullOrEmpty(myName) && myName.Equals(row.name);
			}
		}

		_page = 0;
		_selectedRow = -1;
	}

	static string GetMyRank()
	{
		if (_data == null || _data.rows == null) return "-";
		for (int i = 0; i < _data.rows.Length; i++)
		{
			Row row = _data.rows[i];
			if (row != null && row.isMe)
			{
				return row.rank.ToString();
			}
		}
		return "-";
	}

	static void PaintRankBox(mGraphics g)
	{
		int rbx = _lx;
		int rbw = TabW;
		int rby = GameScr.popupY + GameScr.popupH - RankBoxH - 9;
		int rbh = RankBoxH;

		g.setColor(1381656);
		g.fillRect(rbx, rby, rbw, rbh);
		PaintCornerBorder(g, rbx, rby, rbw, rbh);

		string rankStr = "Hạng: " + GetMyRank();
		int textY = rby + (rbh - mFont.tahoma_7b_white.getHeight()) / 2 - 1;
		mFont.tahoma_7b_white.drawString(g, rankStr, rbx + rbw / 2, textY, mFont.CENTER);
	}

	static TabDef[] ReadConfig(Message msg)
	{
		int tabCount = msg.reader().readUnsignedByte();
		TabDef[] tabs = new TabDef[tabCount];
		for (int i = 0; i < tabCount; i++)
		{
			tabs[i] = new TabDef();
			tabs[i].name = msg.reader().readUTF();
			int subCount = msg.reader().readUnsignedByte();
			tabs[i].subs = new string[subCount];
			for (int j = 0; j < subCount; j++)
			{
				tabs[i].subs[j] = msg.reader().readUTF();
			}
		}
		return tabs;
	}

	static void ApplyConfig(TabDef[] tabs)
	{
		if (tabs == null) tabs = new TabDef[0];
		for (int i = 0; i < tabs.Length; i++)
		{
			if (tabs[i] == null) tabs[i] = new TabDef();
			if (string.IsNullOrEmpty(tabs[i].name)) tabs[i].name = "BXH";
			if (tabs[i].subs == null) tabs[i].subs = new string[0];
			if (i == 0 || tabs[i].name == "Gia tộc" || tabs[i].name.ToLower() == "gia tộc")
			{
				if (tabs[i].subs.Length == 0)
				{
					tabs[i].subs = new string[] { "TÓP GIA TỘC" };
				}
			}
		}
		_tabs = tabs;
		ClampSelection();
		_leftHeight = -1;
		RequestTab();
	}

	static TabDef[] GetTabs()
	{
		if (_tabs == null) _tabs = new TabDef[0];
		return _tabs;
	}

	static string[] GetCurrentSubs()
	{
		return GetSubs(_tabIdx);
	}

	static string[] GetSubs(int tabIndex)
	{
		TabDef[] tabs = GetTabs();
		if (tabIndex < 0 || tabIndex >= tabs.Length || tabs[tabIndex] == null) return new string[0];
		if (tabIndex == 0 || tabs[tabIndex].name == "Gia tộc" || (tabs[tabIndex].name != null && tabs[tabIndex].name.ToLower() == "gia tộc"))
		{
			return new string[] { "TÓP GIA TỘC" };
		}
		if (tabs[tabIndex].subs == null) return new string[0];
		return tabs[tabIndex].subs;
	}

	static int CalcLeftHeight()
	{
		if (_leftHeight >= 0) return _leftHeight;
		_leftHeight = GetTabs().Length * (TabH + 2);
		if (_expanded) _leftHeight += GetCurrentSubs().Length * (SubH + 1);
		return _leftHeight;
	}

	static void ClampSelection()
	{
		TabDef[] tabs = GetTabs();
		if (tabs.Length == 0)
		{
			_tabIdx = 0;
			_subIdx = 0;
			return;
		}
		if (_tabIdx < 0) _tabIdx = 0;
		if (_tabIdx >= tabs.Length) _tabIdx = tabs.Length - 1;

		string[] subs = GetCurrentSubs();
		if (_subIdx < 0) _subIdx = 0;
		if (subs.Length == 0) _subIdx = 0;
		else if (_subIdx >= subs.Length) _subIdx = subs.Length - 1;
	}

	static int[] GetColumnX(int x, int w, string[] columns)
	{
		if (columns.Length == 3)
		{
			return new[] { x + 18, x + 82, x + w - 70 };
		}
		return new[] { x + 18, x + 62, x + w - 122, x + w - 36 };
	}

	static string FitText(mFont font, string text, int maxW)
	{
		if (string.IsNullOrEmpty(text)) return "-";
		if (font.getWidth(text) <= maxW) return text;
		while (text.Length > 1 && font.getWidth(text + "...") > maxW)
		{
			text = text.Substring(0, text.Length - 1);
		}
		return text + "...";
	}

	static int GetColumnAnchor(int index, int count)
	{
		if (index == 0) return mFont.CENTER;
		if (count == 3 && index == 2) return mFont.CENTER;
		if (count == 4 && index == 3) return mFont.CENTER;
		return mFont.LEFT;
	}

	static string DisplayValue(string value, int type)
	{
		if (type == 1) return "Đang ẩn";
		return string.IsNullOrEmpty(value) ? "-" : value;
	}

	static bool IsClanBoard()
	{
		return _tabIdx == 0;
	}

	static int GetPageCount()
	{
		int count = (_data == null || _data.rows == null) ? 0 : _data.rows.Length;
		return Math.Max(1, (count + RowPerPage - 1) / RowPerPage);
	}

	static bool CanPrevPage()
	{
		return _page > 0;
	}

	static bool CanNextPage()
	{
		return _page + 1 < GetPageCount();
	}

	static void CalcLayout()
	{
		if (_lastPopupX == GameScr.popupX && _lastPopupY == GameScr.popupY && _lastPopupW == GameScr.popupW && _lastPopupH == GameScr.popupH) return;
		_lastPopupX = GameScr.popupX;
		_lastPopupY = GameScr.popupY;
		_lastPopupW = GameScr.popupW;
		_lastPopupH = GameScr.popupH;

		_lx = GameScr.popupX + 6;
		_ly = GameScr.popupY + 10;
		_clipH = GameScr.popupH - RankBoxH - 19;
		_sepX = _lx + TabW + 6;
		_vx = _sepX + 3;
		_vy = GameScr.popupY + 13;
		_vw = GameScr.popupW - (_sepX - GameScr.popupX) - 5;
		_leftHeight = -1;
	}

	static void PaintCornerBorder(mGraphics g, int x, int y, int w, int h)
	{
		if (GameCanvas.imgBorder == null || GameCanvas.imgBorder.Length < 5 || GameCanvas.imgBorder[0] == null || GameCanvas.imgBorder[1] == null || GameCanvas.imgBorder[3] == null || GameCanvas.imgBorder[4] == null)
		{
			g.setColor(5720393);
			g.drawRect(x, y, w - 1, h - 1);
			return;
		}

		int lineW = GameCanvas.borderLineW;
		int lineH = GameCanvas.borderLineH;
		int cornerW = GameCanvas.borderConnerW;
		int cornerH = GameCanvas.borderConnerH;
		int sideW = GameCanvas.imgBorder[3].getWidth();
		int zoomOff = mGraphics.zoomLevel - 2;
		int leftX = x - 3 + MotherCanvas.addL + zoomOff;
		int rightX = x + w + 2 - sideW + MotherCanvas.addR - zoomOff;
		int rightAnchorX = rightX + sideW;
		int topY = y - 2;
		int bottomY = y + h + 1;

		if (lineW > 0)
		{
			int hStart = leftX + cornerW;
			int hEnd = rightAnchorX - cornerW;
			int hTiles = Math.Max(0, (hEnd - hStart + lineW - 1) / lineW);
			for (int i = 0; i < hTiles; i++)
			{
				int tx = hStart + i * lineW;
				g.drawImage(GameCanvas.imgBorder[1], tx, topY);
				g.drawRegion(GameCanvas.imgBorder[1], 0, 0, lineW, lineH, 3, tx, bottomY, StaticObj.BOTTOM_LEFT);
			}
		}

		if (lineH > 0)
		{
			int vStart = topY + cornerH;
			int vEnd = bottomY - cornerH;
			int vTiles = Math.Max(0, (vEnd - vStart + lineH - 1) / lineH);
			for (int i = 0; i < vTiles; i++)
			{
				int ty = vStart + i * lineH;
				g.drawImage(GameCanvas.imgBorder[4], leftX, ty, StaticObj.TOP_LEFT);
				g.drawImage(GameCanvas.imgBorder[3], rightX, ty, StaticObj.TOP_LEFT);
			}
		}

		g.drawImage(GameCanvas.imgBorder[0], leftX, topY, mGraphics.TOP | mGraphics.LEFT);
		g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 2, rightAnchorX, topY, StaticObj.TOP_RIGHT);
		g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 1, leftX, bottomY, StaticObj.BOTTOM_LEFT);
		g.drawRegion(GameCanvas.imgBorder[0], 0, 0, cornerW, cornerH, 3, rightAnchorX, bottomY, StaticObj.BOTTOM_RIGHT);
	}

	static void DrawBtn(mGraphics g, int x, int y, int w, int h, string text, bool focus, mFont font)
	{
		Image img = focus ? GameScr.imgLbtnFocus : GameScr.imgLbtn;
		if (img != null) g.drawImage(img, x, y, 0);
		else
		{
			g.setColor(focus ? 11357003 : 6509312);
			g.fillRect(x, y, w, h);
		}
		font.drawString(g, text, x + w / 2 + 2, y + (h - font.getHeight()) / 2, mFont.CENTER);
	}

	static void DrawBtnScale(mGraphics g, int x, int y, int w, int h, string text, bool focus, mFont font)
	{
		Image img = focus ? GameScr.imgLbtnFocus : GameScr.imgLbtn;
		if (img != null) g.drawImageScale(img, x, y, w, h, 0);
		else
		{
			g.setColor(focus ? 11357003 : 6509312);
			g.fillRect(x, y, w, h);
		}
		font.drawString(g, text, x + w / 2 + 2, y + (h - font.getHeight()) / 2, mFont.CENTER);
	}
}

}