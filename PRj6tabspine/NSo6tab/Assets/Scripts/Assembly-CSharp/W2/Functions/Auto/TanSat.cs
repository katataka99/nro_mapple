namespace W2
{
namespace Functions.Auto
{
    public class TanSat : Auto
    {
        public int templateId;

        public int mobId;

        public override void Run()
        {
            if (Auto.isDie(Char.getMyChar()))
            {
                Hoisinh(isWait: true);
                return;
            }
            if (Actions.reMap && TileMap.mapID != mapID)
            {
                try
                {
                    if (!TileMap.GoMap(mapID))
                    {
                        return;
                    }
                }
                catch (System.Exception)
                {
                    return;
                }
                return;
            }
            if (Actions.reMap && zoneID >= 0 && TileMap.zoneID != zoneID)
            {
                Go(mapID, zoneID);
                return;
            }

            Default();
            PickItems();
            Attack(templateId, mobId);
        }

        public override string ToString()
        {
            if (templateId == -1)
            {
                return "Tàn sát + HS lượng: " + (GameScr.HoiSinhLuong ? "Bật" : "Tắt");
            }
            return "Tàn sát: " + Mob.MobName(templateId) + " + HS lượng: " + (GameScr.HoiSinhLuong ? "Bật" : "Tắt");
        }

        public void update(int temlpateId, int mobId = -1)
        {
            Update();
            zoneID = -1;
            mapID = (UpSettings.SavedMap != -1) ? UpSettings.SavedMap : TileMap.mapID;
            templateId = temlpateId;
            this.mobId = mobId;
        }
    }
}
}
