namespace W4
{
using System;
using System.IO;
using UnityEngine;

namespace Functions.Auto
{
    public class UpSettings
    {
        public static int SavedMap = -1;
        public static MyVector AllowedZones = new MyVector();
        public static MyVector SavedCoordinates = new MyVector();

        public static int CurrentCoordinateIndex = 0;
        public static long LastTimeNoMob = 0;

        // --- TAB 0: CÀI ĐẶT ---
        public static bool isHienKhungLixi = true;
        public static bool isHienTrangBiSpine = true;
        public static bool isTuDungBiThuat = true;

        // --- TAB 1: TỰ ĐỘNG ---
        public static bool isGiaHanTBL = false;
        public static bool isGiaHanKDL = false;
        public static bool isGiaHanVBL = false;
        public static bool isTocBienDiChuyen = false;

        // --- TAB 2: NHẶT ĐỒ ---
        public static bool isPickYen = true;
        public static bool isPickHPMP = true;
        public static int hpmpPickLevel = 1;
        public static bool isPickStone = true;
        public static int stonePickLevel = 1;
        public static bool isPickAll = false;
        public static bool isPickNone = false;
        public static bool isPickWeapon = true;
        public static int weaponPickLevel = 10;
        public static bool isPickEquip = true;
        public static int equipPickLevel = 1;
        public static bool isPickRare = true;
        public static bool isAutoOnlyPick = false;
        public static bool isPickBook = true;
        public static bool isPickQuest = true;
        public static bool isPickEvent = true;
        public static bool isPickUseful = true;

        public static MyVector ItemAutoDrop = new MyVector();
        public static MyVector ItemAutoSell = new MyVector();
        public static MyVector ItemAutoPick = new MyVector();

        // --- TAB 4: NÂNG CAO ---
        public static bool isAutoLuyenDa = false;
        public static int luyenDaLevel = 5;
        public static bool isAutoPKNangCao = false;
        public static int autoPKNangCaoMode = 0;
        public static bool isPKTheoDanhSach = false;
        public static bool isAutoLangCo = false;
        public static bool isAutoMuaCoLenh = false;
        public static int muaCoLenhQuantity = 2;
        public static bool isAutoUseHLCT = false;
        public static bool isAutoLockGroup = false;

        static UpSettings()
        {
            Load();
        }

        public static void Save()
        {
            try
            {
                string dir = Application.persistentDataPath;

                // Save Map
                File.WriteAllText(dir + "/up_map.txt", SavedMap.ToString());

                // Save Zones
                System.Text.StringBuilder sbZones = new System.Text.StringBuilder();
                for (int i = 0; i < AllowedZones.size(); i++)
                {
                    sbZones.Append(AllowedZones.elementAt(i).ToString());
                    if (i < AllowedZones.size() - 1) sbZones.Append(",");
                }
                File.WriteAllText(dir + "/up_zones.txt", sbZones.ToString());

                // Save Coordinates
                System.Text.StringBuilder sbCoords = new System.Text.StringBuilder();
                for (int i = 0; i < SavedCoordinates.size(); i++)
                {
                    Position pos = (Position)SavedCoordinates.elementAt(i);
                    sbCoords.Append(pos.x).Append(",").Append(pos.y);
                    if (i < SavedCoordinates.size() - 1) sbCoords.Append("\n");
                }
                File.WriteAllText(dir + "/up_coords.txt", sbCoords.ToString());

                // Save general configs
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("isHienKhungLixi:" + isHienKhungLixi);
                sb.AppendLine("isHienTrangBiSpine:" + isHienTrangBiSpine);
                sb.AppendLine("isTuDungBiThuat:" + isTuDungBiThuat);
                sb.AppendLine("isGiaHanTBL:" + isGiaHanTBL);
                sb.AppendLine("isGiaHanKDL:" + isGiaHanKDL);
                sb.AppendLine("isGiaHanVBL:" + isGiaHanVBL);
                sb.AppendLine("isTocBienDiChuyen:" + isTocBienDiChuyen);
                sb.AppendLine("isPickYen:" + isPickYen);
                sb.AppendLine("isPickHPMP:" + isPickHPMP);
                sb.AppendLine("hpmpPickLevel:" + hpmpPickLevel);
                sb.AppendLine("isPickStone:" + isPickStone);
                sb.AppendLine("stonePickLevel:" + stonePickLevel);
                sb.AppendLine("isPickAll:" + isPickAll);
                sb.AppendLine("isPickNone:" + isPickNone);
                sb.AppendLine("isPickWeapon:" + isPickWeapon);
                sb.AppendLine("weaponPickLevel:" + weaponPickLevel);
                sb.AppendLine("isPickEquip:" + isPickEquip);
                sb.AppendLine("equipPickLevel:" + equipPickLevel);
                sb.AppendLine("isPickRare:" + isPickRare);
                sb.AppendLine("isAutoOnlyPick:" + isAutoOnlyPick);
                sb.AppendLine("isPickBook:" + isPickBook);
                sb.AppendLine("isPickQuest:" + isPickQuest);
                sb.AppendLine("isPickEvent:" + isPickEvent);
                sb.AppendLine("isPickUseful:" + isPickUseful);
                sb.AppendLine("isAutoLuyenDa:" + isAutoLuyenDa);
                sb.AppendLine("luyenDaLevel:" + luyenDaLevel);
                sb.AppendLine("isAutoPKNangCao:" + isAutoPKNangCao);
                sb.AppendLine("autoPKNangCaoMode:" + autoPKNangCaoMode);
                sb.AppendLine("isPKTheoDanhSach:" + isPKTheoDanhSach);
                sb.AppendLine("isAutoLangCo:" + isAutoLangCo);
                sb.AppendLine("isAutoMuaCoLenh:" + isAutoMuaCoLenh);
                sb.AppendLine("muaCoLenhQuantity:" + muaCoLenhQuantity);
                sb.AppendLine("isAutoUseHLCT:" + isAutoUseHLCT);
                sb.AppendLine("isAutoLockGroup:" + isAutoLockGroup);
                sb.AppendLine("ItemAutoDrop:" + VectorToString(ItemAutoDrop));
                sb.AppendLine("ItemAutoSell:" + VectorToString(ItemAutoSell));
                sb.AppendLine("ItemAutoPick:" + VectorToString(ItemAutoPick));

                File.WriteAllText(dir + "/up_config.txt", sb.ToString());
            }
            catch (Exception ex)
            {
                Debug.LogError("Error saving UpSettings: " + ex.Message);
            }
        }

        public static void Load()
        {
            try
            {
                string dir = Application.persistentDataPath;

                // Load Map
                string mapPath = dir + "/up_map.txt";
                if (File.Exists(mapPath))
                {
                    int.TryParse(File.ReadAllText(mapPath), out SavedMap);
                }
                else
                {
                    SavedMap = -1;
                }

                // Load Zones
                AllowedZones.removeAllElements();
                string zonesPath = dir + "/up_zones.txt";
                if (File.Exists(zonesPath))
                {
                    string content = File.ReadAllText(zonesPath);
                    if (!string.IsNullOrEmpty(content))
                    {
                        string[] parts = content.Split(',');
                        foreach (string part in parts)
                        {
                            if (int.TryParse(part, out int zone))
                            {
                                AllowedZones.addElement(zone);
                            }
                        }
                    }
                }

                // Load Coordinates
                SavedCoordinates.removeAllElements();
                string coordsPath = dir + "/up_coords.txt";
                if (File.Exists(coordsPath))
                {
                    string content = File.ReadAllText(coordsPath);
                    if (!string.IsNullOrEmpty(content))
                    {
                        string[] lines = content.Split('\n');
                        foreach (string line in lines)
                        {
                            if (string.IsNullOrEmpty(line)) continue;
                            string[] parts = line.Split(',');
                            if (parts.Length == 2)
                            {
                                if (int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                                {
                                    SavedCoordinates.addElement(new Position(x, y));
                                }
                            }
                        }
                    }
                }

                // Load general configs
                string configPath = dir + "/up_config.txt";
                if (File.Exists(configPath))
                {
                    string[] lines = File.ReadAllLines(configPath);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrEmpty(line)) continue;
                        string[] parts = line.Split(':');
                        if (parts.Length == 2)
                        {
                            string key = parts[0].Trim();
                            string val = parts[1].Trim();
                            switch (key)
                            {
                                case "isHienKhungLixi": bool.TryParse(val, out isHienKhungLixi); break;
                                case "isHienTrangBiSpine":
                                    bool.TryParse(val, out isHienTrangBiSpine);
                                    CharSpineRenderer.IsEnabled = isHienTrangBiSpine;
                                    break;
                                case "isTuDungBiThuat": bool.TryParse(val, out isTuDungBiThuat); break;
                                case "isGiaHanTBL": bool.TryParse(val, out isGiaHanTBL); break;
                                case "isGiaHanKDL": bool.TryParse(val, out isGiaHanKDL); break;
                                case "isGiaHanVBL": bool.TryParse(val, out isGiaHanVBL); break;
                                case "isTocBienDiChuyen": bool.TryParse(val, out isTocBienDiChuyen); break;
                                case "isPickYen": bool.TryParse(val, out isPickYen); break;
                                case "isPickHPMP": bool.TryParse(val, out isPickHPMP); break;
                                case "hpmpPickLevel": int.TryParse(val, out hpmpPickLevel); break;
                                case "isPickStone": bool.TryParse(val, out isPickStone); break;
                                case "stonePickLevel": int.TryParse(val, out stonePickLevel); break;
                                case "isPickAll": bool.TryParse(val, out isPickAll); break;
                                case "isPickNone": bool.TryParse(val, out isPickNone); break;
                                case "isPickWeapon": bool.TryParse(val, out isPickWeapon); break;
                                case "weaponPickLevel": int.TryParse(val, out weaponPickLevel); break;
                                case "isPickEquip": bool.TryParse(val, out isPickEquip); break;
                                case "equipPickLevel": int.TryParse(val, out equipPickLevel); break;
                                case "isPickRare": bool.TryParse(val, out isPickRare); break;
                                case "isAutoOnlyPick": bool.TryParse(val, out isAutoOnlyPick); break;
                                case "isPickBook": bool.TryParse(val, out isPickBook); break;
                                case "isPickQuest": bool.TryParse(val, out isPickQuest); break;
                                case "isPickEvent": bool.TryParse(val, out isPickEvent); break;
                                case "isPickUseful": bool.TryParse(val, out isPickUseful); break;
                                case "isAutoLuyenDa": bool.TryParse(val, out isAutoLuyenDa); break;
                                case "luyenDaLevel": int.TryParse(val, out luyenDaLevel); break;
                                case "isAutoPKNangCao": bool.TryParse(val, out isAutoPKNangCao); break;
                                case "autoPKNangCaoMode": int.TryParse(val, out autoPKNangCaoMode); break;
                                case "isPKTheoDanhSach": bool.TryParse(val, out isPKTheoDanhSach); break;
                                case "isAutoLangCo": bool.TryParse(val, out isAutoLangCo); break;
                                case "isAutoMuaCoLenh": bool.TryParse(val, out isAutoMuaCoLenh); break;
                                case "muaCoLenhQuantity": int.TryParse(val, out muaCoLenhQuantity); break;
                                case "isAutoUseHLCT": bool.TryParse(val, out isAutoUseHLCT); break;
                                case "isAutoLockGroup": bool.TryParse(val, out isAutoLockGroup); break;
                                case "ItemAutoDrop": ParseVector(val, ItemAutoDrop); break;
                                case "ItemAutoSell": ParseVector(val, ItemAutoSell); break;
                                case "ItemAutoPick": ParseVector(val, ItemAutoPick); break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("Error loading UpSettings: " + ex.Message);
            }
        }

        private static string VectorToString(MyVector vec)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < vec.size(); i++)
            {
                sb.Append(vec.elementAt(i).ToString());
                if (i < vec.size() - 1) sb.Append(",");
            }
            return sb.ToString();
        }

        private static void ParseVector(string val, MyVector vec)
        {
            vec.removeAllElements();
            if (string.IsNullOrEmpty(val)) return;
            string[] parts = val.Split(',');
            foreach (string part in parts)
            {
                if (int.TryParse(part, out int id))
                {
                    vec.addElement(id);
                }
            }
        }

        public static void ClearMap()
        {
            SavedMap = -1;
            Save();
            InfoMe.addInfo("Đã xoá bản đồ lưu", 20, mFont.tahoma_7_yellow);
        }

        public static void ClearZones()
        {
            AllowedZones.removeAllElements();
            Save();
            InfoMe.addInfo("Đã xoá danh sách khu vực", 20, mFont.tahoma_7_yellow);
        }

        public static void ClearCoordinates()
        {
            SavedCoordinates.removeAllElements();
            Save();
            InfoMe.addInfo("Đã xoá danh sách toạ độ", 20, mFont.tahoma_7_yellow);
        }

        public static void SaveMap()
        {
            SavedMap = TileMap.mapID;
            Save();
            InfoMe.addInfo("Đã lưu bản đồ: " + TileMap.mapName, 20, mFont.tahoma_7_yellow);
        }

        public static void AddZone()
        {
            int zone = TileMap.zoneID;
            bool exists = false;
            for (int i = 0; i < AllowedZones.size(); i++)
            {
                if ((int)AllowedZones.elementAt(i) == zone)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                AllowedZones.addElement(zone);
                Save();
                InfoMe.addInfo("Đã thêm khu vực: " + zone, 20, mFont.tahoma_7_yellow);
            }
            else
            {
                InfoMe.addInfo("Khu vực " + zone + " đã tồn tại", 20, mFont.tahoma_7_yellow);
            }
        }

        public static void AddCoordinate()
        {
            Char myChar = Char.getMyChar();
            if (myChar == null) return;
            int cx = myChar.cx;
            int cy = myChar.cy;

            bool exists = false;
            for (int i = 0; i < SavedCoordinates.size(); i++)
            {
                Position pos = (Position)SavedCoordinates.elementAt(i);
                if (pos.x == cx && pos.y == cy)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                SavedCoordinates.addElement(new Position(cx, cy));
                Save();
                InfoMe.addInfo("Đã thêm toạ độ: " + cx + "," + cy, 20, mFont.tahoma_7_yellow);
            }
            else
            {
                InfoMe.addInfo("Toạ độ " + cx + "," + cy + " đã tồn tại", 20, mFont.tahoma_7_yellow);
            }
        }

        public static bool IsZoneAllowed(int zoneID)
        {
            if (AllowedZones.size() == 0) return true;
            for (int i = 0; i < AllowedZones.size(); i++)
            {
                if ((int)AllowedZones.elementAt(i) == zoneID)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsNearSavedCoordinates(int x, int y)
        {
            if (SavedCoordinates.size() == 0) return true;
            for (int i = 0; i < SavedCoordinates.size(); i++)
            {
                Position pos = (Position)SavedCoordinates.elementAt(i);
                if (Res.distance(x, y, pos.x, pos.y) <= 120)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsEquipment(int type)
        {
            return (type >= 0 && type <= 15 && type != 1 && type != 10 && type != 15);
        }

        public static bool ShouldPick(ItemMap itemMap)
        {
            if (itemMap == null || itemMap.template == null) return false;
            ItemTemplate temp = itemMap.template;

            // Nếu bật "Auto chỉ nhận", chỉ nhặt nếu vật phẩm có trong danh sách nhặt
            if (isAutoOnlyPick)
            {
                return ItemAutoPick.contains((int)temp.id);
            }

            // Không nhặt gì cả
            if (isPickNone) return false;

            // Nhặt từ danh sách tự nhặt (custom list)
            if (ItemAutoPick.contains((int)temp.id)) return true;

            // Nhặt tất cả
            if (isPickAll) return true;

            // Nhặt Yên
            if (isPickYen && temp.type == 19) return true;

            // Nhặt HP/MP
            if (isPickHPMP && (temp.type == 16 || temp.type == 17) && temp.level >= hpmpPickLevel) return true;

            // Nhặt đá từ cấp
            if (isPickStone && temp.type == 26 && temp.level >= stonePickLevel) return true;

            // Nhặt sách võ công
            if (isPickBook && temp.type == 15) return true;

            // Nhặt vật phẩm nhiệm vụ
            if (isPickQuest && temp.isVatPhamNhiemVu()) return true;

            // Nhặt vũ khí từ cấp
            if (isPickWeapon && temp.type == 1 && temp.level >= weaponPickLevel) return true;

            // Nhặt trang bị từ cấp
            if (isPickEquip && IsEquipment(temp.type) && temp.level >= equipPickLevel) return true;

            // Nhặt trang bị hiếm (level >= 40)
            if (isPickRare && IsEquipment(temp.type) && temp.level >= 40) return true;

            // Nhặt vật phẩm sự kiện
            if (isPickEvent)
            {
                string nameLower = temp.name.ToLower();
                if (nameLower.Contains("bánh") || nameLower.Contains("kẹo") || nameLower.Contains("quà") || 
                    nameLower.Contains("lì xì") || nameLower.Contains("hoa") || nameLower.Contains("thiệp") || 
                    nameLower.Contains("rượu") || nameLower.Contains("trứng") || nameLower.Contains("sự kiện") ||
                    nameLower.Contains("event") || nameLower.Contains("hộp"))
                {
                    return true;
                }
            }

            // Nhặt vật phẩm hữu ích
            if (isPickUseful)
            {
                if (temp.type == 27 || temp.type == 28 || temp.id == 11) return true;
                string nameLower = temp.name.ToLower();
                if (nameLower.Contains("lệnh") || nameLower.Contains("thảo") || nameLower.Contains("khóa") || 
                    nameLower.Contains("đá danh vọng") || nameLower.Contains("tinh anh") || nameLower.Contains("chìa khóa"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

}