namespace W1
{
using System;
using System.Text;

public static class HoatDong
{
	// ──────────────────────── State ────────────────────────
	static bool _isLoading;
	static int  _tabIdx, _subIdx;
	static bool _expanded;
	static bool _hasReward, _hasCheckinReward;
	
	enum ScrollFocus { None, Left, Right }
	static ScrollFocus _scrollFocus = ScrollFocus.None;

	public sealed class Activity
	{
		public string name;
		public string count;
		public string points;
		public sbyte state; // 1: "-", 2: "Hoàn thành", 3: "Nhận"
	}

	public sealed class CheckinReward
	{
		// rewardType: 0=item, 1=xu, 2=yên, 3=lượng
		public sbyte rewardType;
		// item
		public short itemTemplateId;
		public int   quantity;
		public bool  isLock;
		public byte  upgrade;
		public byte  sys;
		public Item  item;
		// currency
		public int xu;
		public int yen;
		public int luong;
		// state: 0=chưa đến, 1=hôm nay (có thể nhận), 2=đã nhận, 3=bỏ lỡ
		public sbyte state;
	}

	public sealed class Data
	{
		public string[] subsTinTuc;
		public int type;
		public string[] contentLines;
		public int totalPoint;
		public int[] milestones;
		public int[] milestoneIcons;
		public Activity[] activities;
		public bool[] milestoneClaimed;
		public CheckinReward[] checkinRewards;
		public int checkinDay;
	}

	static Data _data;
	static Command  _cmdClaim;
	static Command  _cmdCheckin;

	// Effect reward – load 1 lần theo zoom
	static Image   _effRewardImg;
	static int[][] _effRewardFrames;
	static int     _effRewardZoomLoaded = -1;
	static Image   _checkinClaimedOverlay;

	// Frame index cache – tính 1 lần/frame
	static int  _cachedFrameIdx  = -1;

	// Layout cache
	static int _lx, _ly, _clipH, _sepX, _vx, _vy, _vw, _vh;
	static int _leftHeight   = -1;
	static int _lastPopupX   = -1, _lastPopupY = -1;

	struct ContentLine { public string text; public mFont font; }
	static ContentLine[] _parsedLines;

	static readonly Scroll _leftScroll  = new Scroll();
	static readonly Scroll _rightScroll = new Scroll();

	static int TabH => GameScr.imgLbtn?.getHeight() ?? 26;
	static int TabW => GameScr.imgLbtn?.getWidth()  ?? 70;
	static int SubH => Math.Max(1, (int)(TabH * 39f / 42f));
	static int SubW => Math.Max(1, (int)(TabW * 126f / 138f));

	static readonly string[] _tabs      = { "Tin tức", "Hằng ngày", "Nhiệm vụ" };
	static readonly string[] _subsDaily = { "Hoạt động", "Điểm danh" };
	static readonly string[] _subsTask  = { "Chính tuyến", "Phụ tuyến" };
	static string[] _subsNews = Array.Empty<string>();

	static readonly int[] _milestonesDefault = { 0, 20, 40, 60, 80, 100 };
	static readonly int[] _iconIdsDefault    = { 1214, 17012, 17013, 17014, 17015, 3228 };
	static int[] _milestones = _milestonesDefault;
	static int[] _iconIds    = _iconIdsDefault;

	const int Pad = 4, RowH = 51, CheckinContentYOffset = 9;
	const int ActionClaim = 100, ActionClaimConfirm = 101, ActionCheckinConfirm = 102, ActionCheckin = 103;

	// ──────────────────────── Listener ────────────────────────
	static readonly IActionListener _listener = new SimpleListener(cmd => {
		if      (cmd.idAction == ActionClaim)          DoClaim();
		else if (cmd.idAction == ActionClaimConfirm)   DoClaimConfirmed(cmd.p);
		else if (cmd.idAction == ActionCheckinConfirm) DoCheckinConfirmed(cmd.p);
		else if (cmd.idAction == ActionCheckin)        DoCheckin();
	});

	// ──────────────────────── Init ────────────────────────
	public static void resetState()
	{
		_isLoading = true; _tabIdx = 0; _subIdx = 0; _expanded = true;
		_hasReward = _hasCheckinReward = false;
		_leftScroll.clear(); _rightScroll.clear();
		_data = null; _subsNews = Array.Empty<string>();
		_cmdClaim = new Command("Nhận", _listener, ActionClaim, null);
		_cmdCheckin = new Command("Điểm danh", _listener, ActionCheckin, null);
		Service.gI().requestHoatDongData(0, 0);
	}

	public static void clear()
	{
		_data = null;
		_effRewardImg = null;
		_effRewardFrames = null;
		_checkinClaimedOverlay = null;
		_effRewardZoomLoaded = -1;
		_leftScroll.clear();
		_rightScroll.clear();
		_parsedLines = null;
		_subsNews = Array.Empty<string>();
		_cachedFrameIdx = -1;
	}

	public static void onMessage(Message msg)
	{
		try
		{
			sbyte action = msg.reader().readByte();
			if (action == 1) // On Data
			{
				sbyte type = msg.reader().readByte();
				var data = new Data { type = type };

				if (type == 0) // Tin Tức
				{
					sbyte numSubs = msg.reader().readByte();
					if (numSubs > 0)
					{
                        data.subsTinTuc = new string[numSubs];
                        for (int i = 0; i < numSubs; i++) data.subsTinTuc[i] = msg.reader().readUTF();
					}
					else data.subsTinTuc = Array.Empty<string>();

                    string content = msg.reader().readUTF();
                    data.contentLines = !string.IsNullOrEmpty(content)
                        ? content.Split(new[] { '\n' })
                        : Array.Empty<string>();
				}
				else if (type == 2) // Hoạt Động
				{
					data.totalPoint = msg.reader().readInt();
					sbyte numMilestones = msg.reader().readByte();
					if (numMilestones > 0)
					{
                        data.milestones = new int[numMilestones];
                        for (int i = 0; i < numMilestones; i++) data.milestones[i] = msg.reader().readInt();
                    }
                    sbyte numIcons = msg.reader().readByte();
                    if (numIcons > 0)
                    {
                        data.milestoneIcons = new int[numIcons];
                        for (int i = 0; i < numIcons; i++) data.milestoneIcons[i] = msg.reader().readInt();
                    }
                    sbyte numClaimed = msg.reader().readByte();
                    if (numClaimed > 0)
                    {
                        data.milestoneClaimed = new bool[numClaimed];
                        for (int i = 0; i < numClaimed; i++) data.milestoneClaimed[i] = msg.reader().readBoolean();
                    }
					sbyte numActs = msg.reader().readByte();
					if (numActs > 0)
					{
                        data.activities = new Activity[numActs];
                        for (int i = 0; i < numActs; i++)
                        {
                            data.activities[i] = new Activity
                            {
                                name = msg.reader().readUTF(),
                                count = msg.reader().readUTF(),
                                points = msg.reader().readUTF(),
                                state = msg.reader().readByte()
                            };
                        }
					}
				}
				else if (type == 3) // Điểm danh
				{
					data.checkinDay = msg.reader().readInt(); // ngày hiện tại của tháng (1-based)
					sbyte numDays = msg.reader().readByte();
					if (numDays > 0)
					{
                        data.checkinRewards = new CheckinReward[numDays];
                        for (int i = 0; i < numDays; i++)
                        {
                            var r = new CheckinReward();
                            r.rewardType = msg.reader().readByte();
                            if (r.rewardType == 0) // Item
                            {
                                r.itemTemplateId = msg.reader().readShort();
                                r.quantity = msg.reader().readInt();
                                r.isLock = msg.reader().readBoolean();
                                r.upgrade = (byte)msg.reader().readByte();
                                r.sys = (byte)msg.reader().readByte();
                                r.item = new Item();
                                r.item.template = ItemTemplates.get(r.itemTemplateId);
                                r.item.quantity = r.quantity;
                                r.item.isLock = r.isLock;
                                r.item.upgrade = r.upgrade;
                                r.item.sys = r.sys;
                                sbyte numOpts = msg.reader().readByte();
                                if (numOpts > 0)
                                {
                                    r.item.options = new MyVector();
                                    for (int j = 0; j < numOpts; j++)
                                    {
                                        var opt = new ItemOption();
                                        opt.optionTemplate = GameScr.iOptionTemplates[msg.reader().readUnsignedByte()];
                                        opt.param = msg.reader().readInt();
                                        r.item.options.addElement(opt);
                                    }
                                }
                            }
                            else if (r.rewardType == 1) // Xu
                            {
                                r.xu = msg.reader().readInt();
                            }
                            else if (r.rewardType == 2) // Yên
                            {
                                r.yen = msg.reader().readInt();
                            }
                            else if (r.rewardType == 3) // Lượng
                            {
                                r.luong = msg.reader().readInt();
                            }
                            r.state = msg.reader().readByte();
                            data.checkinRewards[i] = r;
                        }
					}
				}
				else if (type == 4) // Nhiệm vụ
				{
					// BuildTask
				}

				_data = data;
				if (data.type == 0) _subsNews = data.subsTinTuc ?? Array.Empty<string>();
				if (data.type == 2)
				{
					_milestones = data.milestones ?? _milestonesDefault;
					_iconIds = data.milestoneIcons ?? _iconIdsDefault;
				}
				ParseContentLines();
				_isLoading = false;
				RebuildRewardState();
			}
			else if (action == 2) // Action Result
			{
                GameCanvas.endDlg();
                string text = msg.reader().readUTF();
                if (!string.IsNullOrEmpty(text))
                {
                    Sound.play(Sound.MBClick, 0.5f);
                    GameCanvas.startOKDlg(text);
                }
                Service.gI().requestHoatDongData(_tabIdx, _subIdx);
			}
		}
		catch (Exception ex) { Out.println(ex.Message + ex.StackTrace); }
	}

	static void ParseContentLines()
	{
		if (_data?.contentLines == null) { _parsedLines = null; return; }
		_parsedLines = new ContentLine[_data.contentLines.Length];
		for (int i = 0; i < _data.contentLines.Length; i++)
			DecodeLine(_data.contentLines[i], out _parsedLines[i].text, out _parsedLines[i].font);
	}

	// ──────────────────────── Reward logic ────────────────────────
	static void RebuildRewardState()
	{
		_hasReward = _hasCheckinReward = false;
		if (_data?.type == 2 && _data.milestoneClaimed != null)
		{
			int max = Math.Min(_milestones.Length, _data.milestoneClaimed.Length);
			for (int i = 1; i < max; i++)
				if (_data.totalPoint >= _milestones[i] && !_data.milestoneClaimed[i]) { _hasReward = true; break; }
		}
		else if (_data?.type == 3 && _data.checkinRewards != null)
		{
			for (int i = 0; i < _data.checkinRewards.Length; i++)
				if (_data.checkinRewards[i].state == 1) { _hasCheckinReward = true; break; }
		}
		// Chỉ hiện nút Nhận ở tab Hoạt động (type 2). Tab Điểm danh nhận bằng click vào ô.
		if (_data?.type == 2 && _hasReward) GameScr.gI().left = _cmdClaim;
		else if (GameScr.gI().left == _cmdClaim) GameScr.gI().left = null;

		if (_data?.type == 3 && _hasCheckinReward) GameScr.gI().center = _cmdCheckin;
		else if (GameScr.gI().center == _cmdCheckin) GameScr.gI().center = null;
	}

	static void DoClaim()
	{
		if (_data?.type == 3)
		{
			int dayIdx = _data.checkinDay - 1;
			if (dayIdx >= 0 && _data.checkinRewards != null && dayIdx < _data.checkinRewards.Length)
			{
				var r = _data.checkinRewards[dayIdx];
				if (r.state == 1)
				{
					HandleCheckinTap(dayIdx);
					return;
				}
			}
			Sound.play(Sound.MBClick, 0.5f);
			GameCanvas.startOKDlg("Hôm nay bạn đã điểm danh rồi.");
			return;
		}

		int idx = FindNextClaimableMilestoneIndex();
		if (idx <= 0) { Sound.play(Sound.MBClick, 0.5f); GameCanvas.startOKDlg("Bạn chưa có mốc nào để nhận."); return; }
		GameCanvas.startYesNoDlg(
			"Bạn có muốn nhận mốc " + _milestones[idx] + " điểm này không ?",
			new Command(mResources.YES, _listener, ActionClaimConfirm, new object[] { idx }),
			new Command(mResources.NO,  GameCanvas.instance, 8882, null));
	}

	static void DoClaimConfirmed(object p)
	{
		int idx = p is object[] arr && arr.Length > 0 ? (int)arr[0] : p is int i ? i : -1;
		if (idx <= 0) { Sound.play(Sound.MBClick, 0.5f); GameCanvas.startOKDlg("Mốc nhận không hợp lệ."); return; }
		Service.gI().requestHoatDongAction(2, idx);
	}

	static void DoCheckinConfirmed(object p)
	{
		if (!(p is int idx)) return;
		Service.gI().requestHoatDongAction(3, idx);
	}

	static void DoCheckin()
	{
		if (_data?.type != 3) return;
		int dayIdx = _data.checkinDay - 1;
		if (dayIdx < 0 || _data.checkinRewards == null || dayIdx >= _data.checkinRewards.Length) return;
		HandleCheckinTap(dayIdx);
	}

	static void DecodeLine(string raw, out string line, out mFont font)
	{
		line = raw; font = mFont.tahoma_7_white;
		if (string.IsNullOrEmpty(line)) return;
		if      (line.StartsWith("c0")) { line = line.Substring(2); font = mFont.tahoma_7_white; }
		else if (line.StartsWith("c1")) { line = line.Substring(2); font = mFont.tahoma_7_yellow; }
		else if (line.StartsWith("c2")) { line = line.Substring(2); font = mFont.tahoma_7_green; }
		else if (line.StartsWith("c3")) { line = line.Substring(2); font = mFont.tahoma_7_grey; }
		else if (line.StartsWith("b"))  { line = line.Substring(1); font = mFont.tahoma_7b_white; }
	}

	static int FindNextClaimableMilestoneIndex()
	{
		if (_data?.type != 2 || _data.milestoneClaimed == null) return -1;
		int max = Math.Min(_milestones.Length, _data.milestoneClaimed.Length);
		for (int i = 1; i < max; i++)
			if (_data.totalPoint >= _milestones[i] && !_data.milestoneClaimed[i]) return i;
		return -1;
	}

	// ──────────────────────── Task builder ────────────────────────
	static void BuildTask()
	{
		CalcLayout(); int wrapW = _vw + 80;
		var lines = new System.Collections.Generic.List<string>();

		if (_subIdx == 0)
		{
			var myChar = Char.getMyChar();
			lines.Add("c1NHIỆM VỤ CHÍNH TUYẾN");
			if (myChar?.taskMaint != null)
			{
				foreach (var name in myChar.taskMaint.names) lines.Add(name);
				bool nextYellow = false;
				var sb = new StringBuilder();
				for (int i = 0; i < myChar.taskMaint.subNames.Length; i++)
				{
					string sub = myChar.taskMaint.subNames[i];
					if (string.IsNullOrEmpty(sub)) continue;
					string color = "c0"; sb.Length = 0;
					if (myChar.taskMaint.counts[i] != -1)
					{
						if (myChar.taskMaint.index == i)
						{
							sb.Append(' ').Append(myChar.taskMaint.count).Append('/').Append(myChar.taskMaint.counts[i]);
							if (myChar.taskMaint.count != myChar.taskMaint.counts[i])
								color = nextYellow ? "c3" : (nextYellow = true) == true ? "c1" : "c1";
						}
						else if (myChar.taskMaint.index > i)
						{ sb.Append(' ').Append(myChar.taskMaint.counts[i]).Append('/').Append(myChar.taskMaint.counts[i]); }
						else
						{
							sb.Append(" 0/").Append(myChar.taskMaint.counts[i]);
							color = nextYellow ? "c3" : (nextYellow = true) == true ? "c1" : "c1";
						}
					}
					else
					{
						if (myChar.taskMaint.index <= i)
							color = nextYellow ? "c3" : (nextYellow = true) == true ? "c1" : "c1";
					}
					lines.Add(color + "- " + sub + sb);
				}
				var sbDetail = new StringBuilder();
				foreach (var d in myChar.taskMaint.details) if (!string.IsNullOrEmpty(d)) sbDetail.Append(d).Append(' ');
				string detail = sbDetail.ToString().Trim();
				if (!string.IsNullOrEmpty(detail))
					foreach (var s in mFont.tahoma_7_white.splitFontArray(detail, wrapW)) lines.Add("c0" + s);
			}
			else
			{
				sbyte mapId = GameScr.gI()?.getTaskMapId() ?? -1, npcId = GameScr.gI()?.getTaskNpcId() ?? -1;
				var myChar2 = Char.getMyChar();
				if (mapId == -3 || npcId == -3) lines.Add("c0" + mResources.DES_TASK[3]);
				else if (myChar2 != null && myChar2.ctaskId == 9 && myChar2.nClass.classId == 0) lines.Add("c0" + mResources.TASK_INPUT_CLASS);
				else if (npcId >= 0 && mapId >= 0)
					foreach (var s in mFont.tahoma_7_white.splitFontArray(
						mResources.DES_TASK[0] + Npc.arrNpcTemplate[npcId].name + mResources.DES_TASK[1] + TileMap.mapNames[mapId] + mResources.DES_TASK[2], wrapW))
						lines.Add("c0" + s);
				else lines.Add("c0Không có nhiệm vụ chính tuyến.");
			}
		}
		else
		{
			var myChar = Char.getMyChar();
			lines.Add("c1NHIỆM VỤ PHỤ TUYẾN");
			if (myChar?.taskOrders != null && myChar.taskOrders.size() > 0)
			{
				for (int i = 0; i < myChar.taskOrders.size(); i++)
				{
					var task = (TaskOrder)myChar.taskOrders.elementAt(i);
					lines.Add(task.name);
					string[] labels = { mResources.KILL, mResources.KILLBOSS, mResources.GIOITHIEU, mResources.KILL, mResources.KILLBOSS1, mResources.KILLBOSS2, mResources.KILLBOSS3 };
					string typeLabel = task.taskId < labels.Length ? labels[task.taskId] : "";
					if (task.taskId != 2 && task.taskId != 6) typeLabel += " " + Mob.arrMobTemplate[task.killId].name;
					lines.Add((task.count == task.maxCount ? "c0" : "c1") + "- " + typeLabel + " " + task.count + "/" + task.maxCount);
					if (!string.IsNullOrEmpty(task.description))
						foreach (var s in mFont.tahoma_7_white.splitFontArray(task.description.Replace("\n", " ").Replace("\r", " "), wrapW))
							lines.Add("c0" + s);
					lines.Add("c0 ");
				}
			}
			if (GameScr.gI().typeba > 0)
			{
				lines.Add("c0" + mResources.noti_hiddenquest);
				switch (GameScr.gI().typeba)
				{
				case 1: lines.Add("c0" + mResources.noti_aggressivepoint); break;
				case 2: lines.Add("c0" + mResources.noti_cave); break;
				case 3: lines.Add("c0" + mResources.noti_huntingwildbeast); break;
				case 4: lines.Add("c0" + mResources.noti_upgrade); break;
				case 5: lines.Add("c0" + mResources.noti_dailyquest); break;
				case 6: lines.Add("c0" + mResources.noti_battlefield); break;
				case 7: lines.Add("c0" + mResources.noti_sevenbeasts); break;
				case 8: lines.Add("c0" + mResources.noti_luckycard); break;
				}
			}
		}

		_data = new Data { type = 4, contentLines = lines.ToArray() };
		ParseContentLines();
	}

	// ──────────────────────── Layout ────────────────────────
	static string[] GetCurrentSubs() => _tabIdx == 0 ? _subsNews : _tabIdx == 1 ? _subsDaily : _tabIdx == 2 ? _subsTask : Array.Empty<string>();

	static void CalcLayout()
	{
		if (_lastPopupX == GameScr.popupX && _lastPopupY == GameScr.popupY) return;
		_lastPopupX = GameScr.popupX; _lastPopupY = GameScr.popupY;
		_lx    = GameScr.popupX + 6;
		_ly    = GameScr.popupY + 10;
		_clipH = GameScr.popupH - 16;
		_sepX  = _lx + TabW + 6;
		_vx    = _sepX + 3;
		_vy    = GameScr.popupY + 13;
		_vw    = GameScr.popupW - (_sepX - GameScr.popupX) - 5;
		_vh    = Math.Max(0, GameScr.popupH - 16);
		_leftHeight = -1;
	}

	static int CalcLeftHeight()
	{
		if (_leftHeight >= 0) return _leftHeight;
		_leftHeight = _tabs.Length * (TabH + 2);
		if (_expanded) { var subs = GetCurrentSubs(); _leftHeight += subs.Length * (SubH + 1); }
		return _leftHeight;
	}

	// ──────────────────────── Paint ────────────────────────
	public static void paint(mGraphics g)
	{
		if (!GameScr.isPaintHoatDong) return;

		// Tính frame index 30fps (~33ms/frame)
		if (_effRewardFrames != null && _effRewardFrames.Length > 0)
		{
			_cachedFrameIdx = (int)((mSystem.currentTimeMillis() / 30L) % _effRewardFrames.Length);
		}
		else _cachedFrameIdx = -1;

		CalcLayout();

		// Background & title
		GameScr.resetTranslate(g);
		GameCanvas.paintz.paintFrame(GameScr.popupX, GameScr.popupY, GameScr.popupW, GameScr.popupH, g);
		GameScr.paintTitle2(g, "Hoạt động", GameScr.popupX + GameScr.popupW / 2, GameScr.popupY);

		// Separator
		int[] sepColors = { 4475471, 9672086, 11448241, 4940146 };
		for (int i = 0; i < sepColors.Length; i++) { g.setColor(sepColors[i]); g.fillRect1px(_sepX, GameScr.popupY, 1, GameScr.popupH - 1, i); }

		// Left panel
		_leftScroll.setStyle(CalcLeftHeight(), 1, _lx, _ly, TabW + 8, _clipH, true, 1);
		_leftScroll.setClip(g, _lx, _ly, TabW + 8, _clipH);
		int y = _ly; var subs = GetCurrentSubs();
		for (int i = 0; i < _tabs.Length; i++)
		{
			DrawBtn(g, _lx, y, TabW, TabH, _tabs[i], _tabIdx == i, mFont.tahoma_7b_white);
			y += TabH + 2;
			if (_expanded && _tabIdx == i)
				for (int j = 0; j < subs.Length; j++)
				{ DrawBtnScale(g, _lx + 8, y, SubW, SubH, subs[j], _subIdx == j, mFont.tahoma_7_white); y += SubH + 1; }
		}
		GameScr.resetTranslate(g);

		// Right panel
		if (_isLoading) { GameCanvas.paintShukiren(_vx + _vw / 2, _vy + 30, g, false); GameScr.resetTranslate(g); return; }
		if (_data == null) return;

		if (_data.type == 2) { PaintActivityTab(g); return; }
		if (_data.type == 3) { PaintCheckinTab(g); return; }
		if (_parsedLines == null) return;

		if (_parsedLines.Length > 0)
			_parsedLines[0].font.drawString(g, _parsedLines[0].text, _vx + 8, GameScr.popupY + 20, mFont.LEFT);

		int contentY = GameScr.popupY + 36, contentH = _vh - (contentY - _vy);
		_rightScroll.setClip(g, _vx, contentY, _vw, contentH);
		int cmy = _rightScroll.cmy;
		for (int i = 1; i < _parsedLines.Length; i++)
		{
			int rowY = contentY + (i - 1) * 12;
			if (rowY + 12 < contentY + cmy) continue;
			if (rowY > contentY + contentH + cmy) break;
			_parsedLines[i].font.drawString(g, _parsedLines[i].text, _vx + 8, rowY, mFont.LEFT);
		}
		GameScr.resetTranslate(g);
	}

	// ──────────────────────── Activity tab ────────────────────────
	static void PaintActivityTab(mGraphics g)
	{
		// Progress bar
		int lineY = _vy + 18, startX = _vx + 10, totalW = _vw - 20;
		g.setColor(6710886); g.fillRect(startX, lineY - 1, totalW, 4);
		g.setColor(3355443); g.fillRect(startX, lineY, totalW, 2);
		int point = Math.Min(100, Math.Max(0, _data.totalPoint));
		int filledW = totalW * point / 100;
		if (filledW > 0) { g.setColor(6710886); g.fillRect(startX, lineY - 1, filledW, 4); g.setColor(6349824); g.fillRect(startX, lineY, filledW, 2); }

		if (_hasReward) EnsureEffRewardLoaded();
		int mCount = _milestones.Length;
		for (int i = 0; i < mCount; i++)
		{
			int x = startX + (mCount > 1 ? i * totalW / (mCount - 1) : 0);
			int iconId = (i < _iconIds.Length) ? _iconIds[i] : 0;
			SmallImage.drawSmallImage(g, iconId, x, lineY + 1, 0, mGraphics.VCENTER | mGraphics.HCENTER);
			mFont.tahoma_7_white.drawString(g, _milestones[i].ToString(), x + 2, lineY + 11, mFont.CENTER);

			if (_hasReward && i > 0 && point >= _milestones[i]
				&& (_data.milestoneClaimed == null || i >= _data.milestoneClaimed.Length || !_data.milestoneClaimed[i]))
				PaintEffectAt(g, x, lineY + 1);
		}

		// Activity table
		const int headerH = 15, rowH = 15, margin = 5;
		int tvx = _vx + margin, tvw = _vw - margin * 2;
		int tableY = _vy + 44 + headerH, tableH = _vh - 44 - Pad - headerH;
		int col1 = tvx + (int)(tvw * 0.55f), col2 = tvx + (int)(tvw * 0.75f), col3 = tvx + (int)(tvw * 0.9f);

		mFont.tahoma_7_yellow.drawString2(g, "Tên hoạt động", tvx + 5, _vy + 44 + 1, mFont.LEFT,   6.1f);
		mFont.tahoma_7_yellow.drawString2(g, "Số lần",        col1,    _vy + 44 + 1, mFont.CENTER, 6.1f);
		mFont.tahoma_7_yellow.drawString2(g, "Điểm",          col2,    _vy + 44 + 1, mFont.CENTER, 6.1f);
		mFont.tahoma_7_yellow.drawString2(g, "Trạng thái",    col3,    _vy + 44 + 1, mFont.CENTER, 6.1f);

		if (_data.activities == null) return;
		_rightScroll.setClip(g, tvx, tableY, tvw, tableH);
		int cmy = _rightScroll.cmy, actLen = _data.activities.Length, textDy = (rowH - 10) / 2 - 1;

		for (int i = 0; i < actLen; i++)
		{
			int rowY = tableY + i * rowH;
			if (rowY + rowH < tableY + cmy) continue;
			if (rowY > tableY + tableH + cmy) break;
			var act = _data.activities[i];
			g.setColor(8816262);
			g.fillRect(tvx,           rowY, 1,   rowH); g.fillRect(tvx + tvw - 1, rowY, 1,  rowH);
			g.fillRect(tvx,           rowY, tvw, 1);
			if (i == actLen - 1) g.fillRect(tvx, rowY + rowH - 1, tvw, 1);

			mFont font = mFont.tahoma_7_white;
			string status = "-";
			if (act.state == 2) { font = mFont.tahoma_7_green2; status = "Hoàn thành"; }

			font.drawString2(g, act.name,   tvx + 5, rowY + textDy, mFont.LEFT,   6.1f);
			font.drawString2(g, act.count,  col1,    rowY + textDy, mFont.CENTER, 6.1f);
			font.drawString2(g, act.points, col2,    rowY + textDy, mFont.CENTER, 6.1f);
			font.drawString2(g, status,     col3,    rowY + textDy, mFont.CENTER, 6.1f);
		}
	}

	// ──────────────────────── Checkin tab ────────────────────────
	static void PaintCheckinTab(mGraphics g)
	{
		if (_data.checkinRewards == null || _data.checkinRewards.Length == 0) return;
		if (_checkinClaimedOverlay == null) try { _checkinClaimedOverlay = GameCanvas.loadImage("/hd/diemdanh"); } catch { }
		if (_hasCheckinReward) EnsureEffRewardLoaded();

		const int cols = 7, slotW = 28, padX = 7, padY = 6, gap = 7;
		int strideX = slotW + gap, strideY = slotW + 6;
		int startX  = _vx + padX;
		int contentY = GameScr.popupY + CheckinContentYOffset, contentH = _vh - (contentY - _vy);
		int startY  = contentY + padY;
		_rightScroll.setClip(g, _vx, contentY, _vw, contentH);
		int cmy = _rightScroll.cmy;

		for (int i = 0; i < _data.checkinRewards.Length; i++)
		{
			int x = startX + (i % cols) * strideX, y = startY + (i / cols) * strideY;
			if (y + slotW < contentY + cmy) continue;
			if (y > contentY + contentH + cmy) break;

			var r = _data.checkinRewards[i];

			// Xác định icon và label tùy rewardType
			int iconId = 0; string label = null;
			switch (r.rewardType)
			{
				case 0: // item
					if (r.item?.template != null) { iconId = r.item.template.iconID; }
					else { try { var tpl = ItemTemplates.get(r.itemTemplateId); if (tpl != null) iconId = tpl.iconID; } catch { } }
					label = r.quantity > 1 ? r.quantity.ToString() : null;
					break;
				case 1: // xu – dùng icon xu (300010)
					iconId = 300010;
					label = r.xu > 0 ? mSystem.FormatCompactMoney(r.xu) : null;
					break;
				case 2: // yên – icon yên (493)
					iconId = 493;
					label = r.yen > 0 ? r.yen.ToString() : null;
					break;
				case 3: // lượng – icon lượng (300009)
					iconId = 300009;
					label = r.luong > 0 ? r.luong.ToString() : null;
					break;
			}

			// Nền ô
			bool isItem = r.rewardType == 0;
			int bgColor = 6425; // Mặc định khóa
			if (isItem)
			{
				if (r.upgrade >= 4 && GameScr.instance != null && GameScr.instance.color != null)
				{
					bgColor = GameScr.instance.color[(r.upgrade <= 16) ? (int)r.upgrade : 16];
				}
				else if (!r.isLock)
				{
					bgColor = 1184276;
				}
			}
			g.setColor(bgColor);
			g.fillRect(x + 1, y + 1, slotW - 1, slotW - 1);
			
			// Background image 154 (thường dùng trong hành trang)
			SmallImage.drawSmallImage(g, 154, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
			
			// Viền ô
			g.setColor(3355446);
			g.drawRect(x, y, slotW, slotW);

			// Vẽ icon
			if (iconId > 0)
			{
				if (isItem && GameCanvas.gameTick % 6 == 0 && r.item != null)
				{
					r.item.indexFrame = (r.item.indexFrame + 1) % 3;
				}
				
				if (isItem && r.item != null && r.item.isNewitem())
				{
					g.drawImage(GameCanvas.backitem, x + slotW / 2, y + slotW / 2, 3);
				}

				if (isItem && r.item != null)
				{
					SmallImage.drawSmallImageNew(g, iconId, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER, r.item.indexFrame);
				}
				else
				{
					SmallImage.drawSmallImage(g, iconId, x + slotW / 2, y + slotW / 2, 0, mGraphics.VCENTER | mGraphics.HCENTER);
				}
			}
			
			// Hiệu ứng cường hóa (particle)
			if (isItem && r.upgrade >= 1 && GameScr.instance != null)
			{
				GameScr.instance.paintUpgradeEffect(x + slotW / 2, y + slotW / 2, r.upgrade, g);
			}

			// Label (Số lượng hoặc giá trị tiền)
			if (!string.IsNullOrEmpty(label))
			{
				mFont f = (r.state == 2 || r.state == 3) ? mFont.number_white : mFont.number_yellow;
				f.drawString(g, label, x + slotW - f.getWidth(label) + 2, y + slotW - f.getHeight() + 2, 0);
			}
			
			
			// Overlay theo state
			if (r.state == 2) // Đã nhận – overlay xanh lá
			{
				g.setColor(5426002); g.drawRect(x, y, slotW, slotW);
				if (_checkinClaimedOverlay != null) g.drawImageScale(_checkinClaimedOverlay, x, y, slotW, slotW, 0);
			}
			else if (r.state == 3) // Bỏ lỡ
			{
				// Không vẽ overlay xám nữa theo yêu cầu
			}
			else if (r.state == 1) // Hôm nay – viền vàng + hiệu ứng
			{
				g.setColor((int)0xFFFF00); g.drawRect(x, y, slotW, slotW);
				PaintEffectAt(g, x + slotW / 2, y + slotW / 2);
			}
		}
		GameScr.resetTranslate(g);
	}

	static void PaintEffectAt(mGraphics g, int cx, int cy)
	{
		if (_effRewardImg == null || _effRewardFrames == null || _cachedFrameIdx < 0) return;
		int[] fr = _effRewardFrames[_cachedFrameIdx];
		if (fr?.Length >= 4) g.drawRegion(_effRewardImg, fr[0], fr[1], fr[2], fr[3], 0, cx, cy, mGraphics.VCENTER | mGraphics.HCENTER);
	}

	// ──────────────────────── Effect asset loader ────────────────────────
	static void EnsureEffRewardLoaded()
	{
		int zoom = mGraphics.zoomLevel;
		if (_effRewardZoomLoaded == zoom) return;
		_effRewardZoomLoaded = zoom; _effRewardImg = null; _effRewardFrames = null;
		_cachedFrameIdx = -1;

		try { _effRewardImg = GameCanvas.loadImage("/hd/eff_reward/img"); } catch { }
		try
		{
			string txt = Encoding.UTF8.GetString(mSystem.convetToByte(new myReader(Main.res + "/x" + zoom + "/hd/eff_reward/data").buffer));
			string[] lines = txt.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
			var frames = new int[lines.Length][]; int count = 0, z = zoom <= 0 ? 1 : zoom;
			foreach (var line in lines)
			{
				string[] p = line.Trim().Split(';');
				if (p.Length < 5) continue;
				if (!int.TryParse(p[1], out int x) || !int.TryParse(p[2], out int y) ||
					!int.TryParse(p[3], out int w) || !int.TryParse(p[4], out int h)) continue;
				frames[count++] = new[] { x / z, y / z, Math.Max(1, w / z), Math.Max(1, h / z) };
			}
			if (count > 0) { if (count < frames.Length) { var t = new int[count][]; Array.Copy(frames, 0, t, 0, count); frames = t; } _effRewardFrames = frames; }
		}
		catch { }
	}

	// ──────────────────────── Button helpers ────────────────────────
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

	// ──────────────────────── Input / Touch ────────────────────────
	public static void updateKey()
	{
		if (!GameScr.isPaintHoatDong) return;
		if (GameCanvas.currentDialog != null || GameCanvas.menu.showMenu)
		{ _scrollFocus = ScrollFocus.None; GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed(); return; }

		CalcLayout();
		_leftScroll.setStyle(CalcLeftHeight(), 1, _lx, _ly, TabW + 8, _clipH, true, 1);

		if (!_isLoading && _data != null)
		{
			if (_data.type == 2 && _data.activities != null)
				_rightScroll.setStyle(_data.activities.Length, 15, _vx + 5, _vy + 59, _vw - 10, _vh - 44 - Pad - 15, true, 1);
			else if (_data.type == 3 && _data.checkinRewards != null)
			{
				int cY = GameScr.popupY + CheckinContentYOffset, cH = _vh - (cY - _vy);
				int rows = (_data.checkinRewards.Length + 6) / 7;
				_rightScroll.setStyle(rows, 29 + 6, _vx, cY, _vw, cH, true, 1);
			}
			else if (_data?.contentLines?.Length > 1)
				_rightScroll.setStyle(_data.contentLines.Length - 1, 12, _vx, GameScr.popupY + 36, _vw, _vh - 23, true, 1);
		}

		if (GameCanvas.isTouch && !GameCanvas.isPointerDown) _scrollFocus = ScrollFocus.None;

		ScrollResult ls = _leftScroll.updateKey();
		ScrollResult rs = _rightScroll.updateKey();

		_leftScroll.updatecm();
		_rightScroll.updatecm();

		if (GameCanvas.isTouch)
		{
			if (ls.isFinish) HandleLeftTap();
			if (!_isLoading && rs.isFinish) HandleRightTap();
		}
		else
		{
			if (!_isLoading && GameCanvas.isPointerJustRelease) HandleRightTap();
		}

		if (!_isLoading && GameScr.gI().left != null)
		{
			GameScr.gI().left.updatePointer();
			if (GameCanvas.keyPressedz[12]) { GameScr.gI().left.performAction(); GameCanvas.clearKeyPressed(); }
		}
		if (!_isLoading && GameScr.gI().center != null)
		{
			GameScr.gI().center.updatePointer();
			if (GameCanvas.keyPressedz[13]) { GameScr.gI().center.performAction(); GameCanvas.clearKeyPressed(); }
		}
		GameCanvas.clearKeyHold(); GameCanvas.clearKeyPressed();
	}

	static void HandleLeftTap()
	{
		int px = GameCanvas.pxFirst, py = GameCanvas.pyFirst;
		if (px < _lx || px > _lx + TabW + 8 || py < _ly || py > _ly + _clipH) return;

		int realY = py + _leftScroll.cmy, y = _ly;
		var subs = GetCurrentSubs();
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (realY >= y && realY < y + TabH)
			{
				if (_tabIdx == i) _expanded = !_expanded;
				else { _tabIdx = i; _expanded = true; _subIdx = 0; }
				_leftHeight = -1; RequestTab(); return;
			}
			y += TabH + 2;
			if (_expanded && _tabIdx == i)
				for (int j = 0; j < subs.Length; j++)
				{
					if (realY >= y && realY < y + SubH) { _subIdx = j; RequestTab(); return; }
					y += SubH + 1;
				}
		}
	}

	static void RequestTab()
	{
		Sound.play(Sound.MBClick, 0.5f);
		if (_tabIdx == 2) { BuildTask(); _isLoading = false; RebuildRewardState(); return; }
		_isLoading = true;
		Service.gI().requestHoatDongData(_tabIdx, _subIdx);
	}

	static void HandleRightTap()
	{
		int px = GameCanvas.pxFirst, py = GameCanvas.pyFirst;
		int contentY = GameScr.popupY + 36;
		int contentH = _vh - (contentY - _vy);
		if (px < _vx || px > _vx + _vw || py < contentY || py > contentY + contentH) return;

		if (_data.type == 2)
		{
			int lineY = _vy + 18, startX = _vx + 10, totalW = _vw - 20;
			int mCount = _milestones.Length;

			for (int i = 1; i < mCount; i++)
			{
				int x = startX + (mCount > 1 ? i * totalW / (mCount - 1) : 0);
				if (px >= x - 10 && px <= x + 10 && py >= lineY - 14 && py <= lineY + 14)
				{
					if (_data.totalPoint >= _milestones[i])
					{
						if (_data.milestoneClaimed == null || i >= _data.milestoneClaimed.Length || !_data.milestoneClaimed[i])
						{
							Sound.play(Sound.MBClick, 0.5f);
							GameCanvas.startYesNoDlg(
								"Bạn có muốn nhận mốc " + _milestones[i] + " điểm này không ?",
								new Command(mResources.YES, _listener, ActionClaimConfirm, new object[] { i }),
								new Command(mResources.NO,  GameCanvas.instance, 8882, null));
						}
					}
					else
					{
						Sound.play(Sound.MBClick, 0.5f);
						GameCanvas.startOKDlg("Bạn cần đạt " + _milestones[i] + " điểm để nhận mốc này.");
					}
					return;
				}
			}
		}
	}

	static void HandleCheckinTap(int idx)
	{
		var r = _data.checkinRewards[idx];
		if (r.state == 1)
		{
			Sound.play(Sound.MBClick, 0.5f);
			string rewardDesc;
			switch (r.rewardType)
			{
				case 0: rewardDesc = (r.item?.template?.name ?? "vật phẩm") + (r.quantity > 1 ? " x" + r.quantity : ""); break;
				case 1: rewardDesc = mSystem.FormatCompactMoney(r.xu) + " xu"; break;
				case 2: rewardDesc = r.yen + " yên"; break;
				case 3: rewardDesc = r.luong + " lượng"; break;
				default: rewardDesc = "phần thưởng"; break;
			}
			GameCanvas.startYesNoDlg(
				"Điểm danh ngày " + (idx + 1) + "\nNhận: " + rewardDesc + "\nBạn có muốn điểm danh không ?",
				new Command(mResources.YES, _listener, ActionCheckinConfirm, idx),
				new Command(mResources.NO, GameCanvas.instance, 8882, null));
		}
		else if (r.state == 3)
		{
			Sound.play(Sound.MBClick, 0.5f);
			GameCanvas.startOKDlg("Đã bỏ lỡ ngày " + (idx + 1) + ", không thể điểm danh bù.");
		}
	}

	private class SimpleListener : IActionListener
	{
		private readonly Action<Command> _action;
		public SimpleListener(Action<Command> action) => _action = action;
		public void perform(int idAction, object p) => _action(new Command(null, null, idAction, p));
	}

	static void ResolveScrollFocus()
	{
		if (!GameCanvas.isTouch) { _scrollFocus = ScrollFocus.None; return; }
		if (!GameCanvas.isPointerDown)
		{
			_scrollFocus = ScrollFocus.None;
			return;
		}
		if (_scrollFocus != ScrollFocus.None) return;

		int px = GameCanvas.pxFirst;
		if (px < _lx + TabW + 12) _scrollFocus = ScrollFocus.Left;
		else _scrollFocus = ScrollFocus.Right;
	}
}
}