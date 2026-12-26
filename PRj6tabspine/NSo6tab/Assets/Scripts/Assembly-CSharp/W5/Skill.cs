namespace W5
{
using Functions.Auto;

public class Skill
{
	public const sbyte ATT_STAND = 0;

	public const sbyte ATT_FLY = 1;

	public const sbyte SKILL_AUTO_USE = 0;

	public const sbyte SKILL_CLICK_USE_ATTACK = 1;

	public const sbyte SKILL_CLICK_USE_BUFF = 2;

	public const sbyte SKILL_CLICK_NPC = 3;

	public const sbyte SKILL_CLICK_LIVE = 4;

	public SkillTemplate template;

	public short skillId;

	public int point;

	public int level;

	public int coolDown;

	public long lastTimeUseThisSkill;

	public int dx;

	public int dy;

	public int maxFight;

	public int manaUse;

	public SkillOption[] options;

	public bool paintCanNotUseSkill;

	public static Skill me;

	public static Skill gI()
	{
		return (me != null) ? me : (me = new Skill());
	}

	public string strTimeReplay()
	{
		if (coolDown % 1000 == 0)
		{
			return (coolDown / 1000).ToString();
		}
		int num = coolDown % 1000;
		return coolDown / 1000 + "." + ((num % 100 != 0) ? (num / 10) : (num / 100));
	}

	public void paint(int x, int y, mGraphics g)
	{
		int icon = (template.id == 85 || template.id == 86)
			? template.iconId
			: ((template.iconId < 1000) ? (30000 + template.iconId) : (300000 + template.iconId));
		SmallImage.drawSmallImage(g, icon, x, y, 0, StaticObj.VCENTER_HCENTER);
		long currentTimeMillis = mSystem.getCurrentTimeMillis();
		long elapsed = currentTimeMillis - lastTimeUseThisSkill;
		if (elapsed < coolDown)
		{
			// Hiển thị icon trạng thái hồi skill (302238) đè lên icon skill
			SmallImage.drawSmallImage(g, 302238, x, y, 0, StaticObj.VCENTER_HCENTER);
			// Tính thời gian còn lại (ms) và hiển thị dạng x.x
			long remaining = coolDown - elapsed;
			int totalTenths = (int)(remaining / 100); // đơn vị 0.1 giây
			int secs = totalTenths / 10;
			int tenths = totalTenths % 10;
			string timeStr = secs + "." + tenths;
			mFont.tahoma_7b_white.drawString(g, timeStr, x + 3, y - 8, mFont.CENTER);
		}
		else
		{
			paintCanNotUseSkill = false;
		}
	}

	public bool isCooldown()
	{
		long currentTimeMillis = mSystem.getCurrentTimeMillis();
		long num = currentTimeMillis - lastTimeUseThisSkill;
		if (num < coolDown)
		{
			return true;
		}
		return false;
	}

	public bool isCooldown(long add)
	{
		return mSystem.getCurrentTimeMillis() - lastTimeUseThisSkill < coolDown + add;
	}

	public void Paint(int type = 0)
	{
		try
		{
			Char myChar = Char.getMyChar();
			if (myChar == null || template == null || GameScr.sks == null || template.id < 0 || template.id >= GameScr.sks.Length)
			{
				return;
			}
			SkillPaint skillPaint = GameScr.sks[template.id];
			if (skillPaint == null)
			{
				return;
			}
			lastTimeUseThisSkill = mSystem.currentTimeMillis();
			paintCanNotUseSkill = true;
			myChar.setAutoSkillPaint(skillPaint, type);
			
			int targetCount = Auto.Quai.size() + Auto.Nguoi.size();
			myChar.effPaints = new EffectPaint[targetCount];
			
			int effIdx = skillPaint.effId - 1;
			EffectCharPaint eff = (GameScr.efs != null && effIdx >= 0 && effIdx < GameScr.efs.Length) ? GameScr.efs[effIdx] : null;
			
			for (int i = 0; i < Auto.Quai.size(); i++)
			{
				myChar.effPaints[i] = new EffectPaint();
				myChar.effPaints[i].effCharPaint = eff;
				myChar.effPaints[i].eMob = (Mob)Auto.Quai.elementAt(i);
			}
			for (int j = 0; j < Auto.Nguoi.size(); j++)
			{
				myChar.effPaints[j + Auto.Quai.size()] = new EffectPaint();
				myChar.effPaints[j + Auto.Quai.size()].effCharPaint = eff;
				myChar.effPaints[j + Auto.Quai.size()].eChar = (Char)Auto.Nguoi.elementAt(j);
			}
			GameCanvas.debug("Sk8", 0);
			if (myChar.effPaints.Length <= 1)
			{
				return;
			}
			EPosition firstPos = new EPosition();
			if (myChar.effPaints[0].eMob != null)
			{
				firstPos = new EPosition(myChar.effPaints[0].eMob.x, myChar.effPaints[0].eMob.y);
			}
			else if (myChar.effPaints[0].eChar != null)
			{
				firstPos = new EPosition(myChar.effPaints[0].eChar.cx, myChar.effPaints[0].eChar.cy);
			}
			MyVector myVector = new MyVector();
			for (int k = 1; k < myChar.effPaints.Length; k++)
			{
				if (myChar.effPaints[k].eMob != null)
				{
					myVector.addElement(new EPosition(myChar.effPaints[k].eMob.x, myChar.effPaints[k].eMob.y));
				}
				else if (myChar.effPaints[k].eChar != null)
				{
					myVector.addElement(new EPosition(myChar.effPaints[k].eChar.cx, myChar.effPaints[k].eChar.cy));
				}
				if (k > 5)
				{
					break;
				}
			}
			Lightning.addLight(myVector, firstPos, isContinue: true, myChar.getClassColor());
		}
		catch (System.Exception ex)
		{
			Out.println(ex.Message + ex.StackTrace);
		}
	}
}

}
