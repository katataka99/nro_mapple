namespace W3
{
using Functions;
using Functions.Auto;

public class InfoMe
{
	public static int FADE_IN_FRAMES = 3;

	public static int SLIDE_FRAMES = 10;

	public static int HOLD_LEFT_FRAMES = 40;

	public static int FADE_OUT_FRAMES = 3;

	public static int MAX_ROWS = 1;

	public static int w = 260;

	public static int hI = 16;

	public static int rowGap = 4;

	public static int limLeft = 2;

	private class ActiveRow
	{
		public string s;

		public mFont f;

		public float alpha;

		public int timer;

		public int totalTimer;

		public int textWidth;

		public State state;

		public enum State
		{
			FadeIn,
			SlideLeft,
			HoldLeft,
			SlideOut
		}

		public ActiveRow(InfoItem item)
		{
			s = item.s;
			f = item.f;
			alpha = 0f;
			timer = FADE_IN_FRAMES;
			totalTimer = FADE_IN_FRAMES;
			textWidth = f.getWidth(s);
			state = State.FadeIn;
		}
	}

	private static MyVector rows = new MyVector();

	private static readonly object queueLock = new object();

	private static System.Collections.Generic.Queue<InfoItem> pendingInfoItems = new System.Collections.Generic.Queue<InfoItem>();

	private static float easeOut(float t)
	{
		if (t < 0f)
		{
			t = 0f;
		}
		if (t > 1f)
		{
			t = 1f;
		}
		return 1f - (1f - t) * (1f - t);
	}

	private static float easeIn(float t)
	{
		if (t < 0f)
		{
			t = 0f;
		}
		if (t > 1f)
		{
			t = 1f;
		}
		return t * t;
	}

	private static int getRightX(int strW)
	{
		int xRow = (GameCanvas.w - w) / 2;
		int overflow = strW - (w - limLeft * 2);
		if (overflow > 0)
		{
			return xRow + limLeft - overflow;
		}
		return xRow + w - limLeft - strW;
	}

	private static int getLeftX(int strW)
	{
		int xRow = (GameCanvas.w - w) / 2;
		int overflow = strW - (w - limLeft * 2);
		if (overflow > 0)
		{
			return xRow + limLeft - overflow;
		}
		return xRow + limLeft;
	}

	public static void paint(mGraphics g)
	{
		if (rows.size() == 0)
		{
			return;
		}

		int yBase = GameCanvas.h - 35 - hI - 15;
		g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
		int visibleCount = rows.size();
		if (visibleCount > MAX_ROWS)
		{
			visibleCount = MAX_ROWS;
		}

		for (int i = 0; i < visibleCount; i++)
		{
			ActiveRow row = (ActiveRow)rows.elementAt(i);
			if (row.alpha <= 0.05f)
			{
				continue;
			}

			int yRow = yBase;
			int xRow = (GameCanvas.w - w) / 2;
			if (yRow + hI < 0 || yRow > GameCanvas.h)
			{
				continue;
			}

			g.setColor(0, 0.45f * row.alpha);
			g.fillRect(xRow, yRow, w, hI);
			g.setClip(xRow, yRow, w, hI);

			int strW = row.textWidth;
			int xText = xRow + (w - strW) / 2;
			if (row.state == ActiveRow.State.FadeIn)
			{
				float t = 1f - (float)row.timer / row.totalTimer;
				row.alpha = easeOut(t);
				xText = getRightX(strW);
			}
			else if (row.state == ActiveRow.State.SlideLeft)
			{
				float progress = 1f - (float)row.timer / row.totalTimer;
				float eased = easeOut(progress);
				int startX = getRightX(strW);
				int endX = getLeftX(strW);
				int distance = startX - endX;
				xText = (int)(startX - distance * eased);
				row.alpha = 1f;
			}
			else if (row.state == ActiveRow.State.HoldLeft)
			{
				xText = getLeftX(strW);
				row.alpha = 1f;
			}
			else if (row.state == ActiveRow.State.SlideOut)
			{
				float progress = 1f - (float)row.timer / row.totalTimer;
				float eased = easeIn(progress);
				int startX = getLeftX(strW);
				int distance = w + strW;
				xText = (int)(startX - distance * eased);
				if (row.timer <= FADE_OUT_FRAMES)
				{
					row.alpha = (float)row.timer / FADE_OUT_FRAMES;
				}
				else
				{
					row.alpha = 1f;
				}
			}

			int yText = yRow + (hI - row.f.getHeight()) / 2 - 2;
			row.f.drawString(g, row.s, xText, yText, 0);
			g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
		}
	}

	public static void update()
	{
		lock (queueLock)
		{
			while (pendingInfoItems.Count > 0)
			{
				addInfoOnMainThread(pendingInfoItems.Dequeue());
			}
		}

		int count = rows.size();
		for (int i = count - 1; i >= 0; i--)
		{
			ActiveRow row = (ActiveRow)rows.elementAt(i);
			switch (row.state)
			{
			case ActiveRow.State.FadeIn:
				row.timer--;
				if (row.timer <= 0)
				{
					row.alpha = 1f;
					row.state = ActiveRow.State.SlideLeft;
					row.timer = SLIDE_FRAMES;
					row.totalTimer = SLIDE_FRAMES;
				}
				break;
			case ActiveRow.State.SlideLeft:
				row.timer--;
				if (row.timer <= 0)
				{
					row.state = ActiveRow.State.HoldLeft;
					row.timer = HOLD_LEFT_FRAMES;
					row.totalTimer = HOLD_LEFT_FRAMES;
				}
				break;
			case ActiveRow.State.HoldLeft:
				row.timer--;
				if (row.timer <= 0)
				{
					row.state = ActiveRow.State.SlideOut;
					row.timer = FADE_OUT_FRAMES;
					row.totalTimer = FADE_OUT_FRAMES;
				}
				break;
			case ActiveRow.State.SlideOut:
				row.timer--;
				if (row.timer <= 0)
				{
					rows.removeElementAt(i);
					count = rows.size();
				}
				break;
			}
		}
	}

	public static void addInfo(string s)
	{
		addInfoItem(new InfoItem(s));
	}

	public static void addInfo(string s, int speed, mFont f)
	{
		if (GameCanvas.msgdlg != null && GameCanvas.msgdlg.isIpad)
		{
			GameCanvas.endDlg();
		}
		addInfoItem(new InfoItem(s, f, speed));
	}

	private static void addInfoItem(InfoItem item)
	{
		if (System.Threading.Thread.CurrentThread.Name != "Main")
		{
			lock (queueLock)
			{
				pendingInfoItems.Enqueue(item);
			}
			return;
		}
		addInfoOnMainThread(item);
	}

	private static void addInfoOnMainThread(InfoItem item)
	{
		if (item.s.Equals("Cần có Phân thân lệnh để thực hiện."))
		{
			GameScr.isAutoClone = false;
			Handle.SaveAuto();
		}
		ChatManager.gI().addChatSummary("[HT]", string.Empty, item.s, 11, 11, 11);
		ChatTab systemTab = ChatManager.gI().findTab("Hệ Thống");
		if (systemTab != null)
		{
			systemTab.addInfo(item.s);
		}
		if (GameCanvas.w == 128)
		{
			limLeft = 1;
		}

		if (rows.size() >= MAX_ROWS)
		{
			for (int i = rows.size() - 1; i >= MAX_ROWS - 1; i--)
			{
				ActiveRow row = (ActiveRow)rows.elementAt(i);
				if (row.state != ActiveRow.State.SlideOut)
				{
					row.state = ActiveRow.State.SlideOut;
					row.timer = FADE_OUT_FRAMES * 2;
					row.totalTimer = row.timer;
				}
			}
			while (rows.size() > MAX_ROWS + 2)
			{
				rows.removeElementAt(rows.size() - 1);
			}
		}

		rows.insertElementAt(new ActiveRow(item), 0);
	}

	public static bool isEmpty()
	{
		return rows.size() == 0;
	}
}
}
