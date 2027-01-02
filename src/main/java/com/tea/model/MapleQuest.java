package com.tea.model;

import com.tea.constants.CMDMenu;
import com.tea.item.Item;
import com.tea.item.ItemFactory;
import com.tea.item.ItemManager;
import com.tea.item.ItemTemplate;
import com.tea.map.MapManager;
import com.tea.map.TileMap;
import com.tea.map.item.ItemMap;
import com.tea.mob.*;
import com.tea.npc.*;
import com.tea.server.Server;
import com.tea.task.Task;
import com.tea.task.TaskTemplate;
import java.util.*;

/** Explorer story. Source ids are never sent through the one-byte NPC protocol.
 * WorldV2 coordinates are floor points on local collision grids, not TMS pixels. */
public final class MapleQuest {
    private MapleQuest() {}
    private record Actor(int id,int source,String name,int map,int x,int y) {}
    private record Enemy(Actor actor,int level,int hp,int model) {}
    private record Material(int id,int source,String name,int icon) {}
    private enum Kind { TALK, EQUIP, HUNT, TAKE, GIVE, EAT, QUIZ, FINISH }
    private record Step(Kind kind,Actor actor,Material item,String text) {}
    private record Route(int tms,int level,Actor giver,Step[] steps,Material[] supplies,Material carry) {}
    private static final Map<Integer,Actor> PEOPLE=new LinkedHashMap<>();
    private static final Map<Integer,Enemy> ENEMIES=new LinkedHashMap<>();
    private static final Map<Integer,Material> ITEMS=new LinkedHashMap<>();
    private static final List<Actor> SPAWNS=new ArrayList<>();
    private static final Route[] ROUTES=new Route[43];
    private static void actor(int wire,int source,String name,int map,int x,int y){
        PEOPLE.put(wire,new Actor(wire,source,name,map,x,y));
    }
    private static void enemy(int wire,int source,String name,int map,int x,int y,int level,int hp,int model){
        Actor a=new Actor(wire,source,name,map,x,y);
        SPAWNS.add(a);ENEMIES.putIfAbsent(wire,new Enemy(a,level,hp,model));
    }
    private static void item(int wire,int source,String name,int icon){ITEMS.put(wire,new Material(wire,source,name,icon));}
    private static void route(int id,int source,int level,int giver,int[] start,int keep,Step... stages){
        Material[] supplies=Arrays.stream(start).mapToObj(ITEMS::get).toArray(Material[]::new);
        ROUTES[id]=new Route(source,level,PEOPLE.get(giver),stages,supplies,ITEMS.get(keep));
    }
    private static Step step(Kind kind,int target,int material,String prompt){
        Actor a=kind==Kind.HUNT?ENEMIES.get(target).actor():PEOPLE.get(target);
        return new Step(kind,Objects.requireNonNull(a),ITEMS.get(material),prompt);
    }
    static {
        actor(50, 10301, "Mai", 22, 348, 600);
        actor(51, 10302, "Mai · Bãi tập", 22, 1284, 792);
        actor(52, 10303, "Mai · Lối ra", 22, 2412, 648);
        actor(53, 10304, "Trưởng làng Lucas", 22, 2940, 744);
        actor(54, 10305, "Thuyền trưởng Shanks", 199, 3036, 792);
        actor(55, 10306, "Sugar", 199, 2364, 480);
        actor(56, 10307, "Tess", 199, 3612, 792);
        actor(57, 1012100, "Helena", 22, 3540, 744);
        actor(58, 1520000, "Sugar", 25, 444, 1584);
        actor(59, 1520063, "Sugar · Gốc cổ thụ", 25, 732, 1584);
        actor(60, 1061005, "Sabitrama", 6, 1164, 288);
        actor(61, 1520001, "Rondo", 25, 588, 1584);
        actor(62, 3000000, "Katalion", 26, 1092, 288);
        actor(63, 1090000, "Kyrin", 32, 1260, 768);
        actor(64, 1520003, "Tess", 32, 588, 768);
        actor(65, 1520005, "Olivia", 27, 1980, 1152);
        actor(66, 1052001, "Chúa tể Bóng Tối", 28, 972, 240);
        actor(67, 1520006, "Olivia", 23, 444, 144);
        actor(68, 1520007, "Olivia giả", 23, 660, 240);
        actor(69, 1520008, "Olivia", 72, 804, 360);
        actor(70, 1520010, "Rondo", 72, 972, 360);
        actor(71, 1101002, "Nineheart", 72, 1356, 360);
        actor(72, 1520014, "Xenon", 38, 732, 528);
        actor(73, 2152004, "Jigmund", 38, 1068, 624);
        actor(74, 2151003, "Jigmund · Kháng chiến", 68, 732, 1848);
        actor(75, 2030006, "Đá thiêng", 43, 2100, 624);
        actor(76, 1520021, "Cửa Hiện Tại", 18, 228, 2568);
        actor(77, 1520028, "Giọng nói trong ấn", 19, 1092, 744);
        actor(78, 1520034, "Sugar · Đồi phong", 22, 4212, 744);
        actor(79, 1520035, "Tess", 22, 4500, 744);
        actor(80, 1520040, "Aran", 44, 324, 480);
        actor(81, 1520041, "Evan", 17, 708, 696);
        actor(82, 1520044, "Mercedes", 17, 1668, 744);
        actor(83, 1520046, "Phantom", 72, 2028, 360);
        actor(84, 1520048, "Luminous", 17, 1188, 696);
        actor(85, 1520051, "Olivia · Tái thiết", 22, 3900, 744);
        actor(86, 1520029, "Hắc Pháp Sư", 19, 876, 888);
        actor(87, 1520058, "Linh hồn Maple", 22, 2172, 648);
        actor(88, 1520059, "Sugar · Bến tàu", 199, 1524, 792);
        actor(89, 0, "Xiềng xích", 22, 828, 648);
        actor(90, 0, "Lá phong đỏ", 22, 1092, 744);
        actor(91, 1002009, "Thùng hành lý", 199, 972, 792);
        actor(92, 1012000, "Bụi Ellivra", 6, 804, 288);
        actor(93, 0, "Suối nước trong", 22, 3156, 744);
        actor(94, 1033110, "Hộp nhạc", 17, 1836, 744);
        actor(95, 0, "Két của hội", 28, 1092, 240);
        actor(96, 1520026, "Phong ấn thời gian", 19, 780, 888);
        actor(97, 1520049, "Rondo · Bến tàu", 199, 1908, 744);
        actor(98, 1520050, "Tess · Tái thiết", 199, 4164, 768);
        actor(99, 1520052, "Sugar · Hạt giống", 22, 1740, 744);
        enemy(262, 9300018, "Quả cầu đá nhỏ", 22, 1524, 792, 1, 15, 0);
        enemy(262, 9300018, "Quả cầu đá nhỏ", 22, 1668, 648, 1, 15, 0);
        enemy(262, 9300018, "Quả cầu đá nhỏ", 22, 1788, 648, 1, 15, 0);
        enemy(262, 9300018, "Quả cầu đá nhỏ", 22, 2052, 648, 1, 15, 0);
        enemy(263, 9300815, "Mano", 199, 636, 720, 10, 300, 1);
        enemy(264, 9300801, "Sâu đục cây", 25, 804, 1440, 27, 1300, 3);
        enemy(265, 9300802, "Thỏ khả nghi", 27, 2508, 1152, 27, 1300, 2);
        enemy(266, 9300803, "Thỏ mặt nạ đen", 23, 540, 240, 43, 4400, 42);
        enemy(267, 9300804, "Pháp sư biến hình", 44, 2580, 312, 73, 150000, 58);
        enemy(268, 9300805, "Rô-bốt canh rừng", 17, 996, 696, 90, 220000, 58);
        enemy(269, 9300807, "Bóng Hắc Pháp Sư", 19, 972, 744, 100, 2000000, 58);
        item(1464, 4033920, "Mảnh cầu đá", 188);
        item(1465, 2010000, "Táo của Mai", 2514);
        item(1466, 4033919, "Vé tàu của Lucas", 3592);
        item(1467, 4033914, "Vé tàu của Sugar", 1630);
        item(1468, 4033912, "Quả Ellivra", 2514);
        item(1469, 4033880, "Dưỡng chất cho cây", 1225);
        item(1470, 4033884, "Ngọc sa mạc Nihal", 1174);
        item(1471, 4033886, "Thư của Nineheart", 1134);
        item(1472, 4033889, "Hồ sơ Kháng chiến", 2654);
        item(1473, 4033891, "Đá Phong Ấn Nihal", 1178);
        item(1474, 4033894, "Xô nước đầy", 1168);
        item(1475, 4033899, "Bản nhạc phép thuật", 656);
        item(1476, 4033900, "Biểu ngữ của Cygnus", 1630);
        item(1477, 4033901, "Hộp dụng cụ sửa bến", 1233);
        item(1478, 4033902, "Hộp dụng cụ sửa nhà", 1233);
        item(1479, 4033903, "Hộp hạt giống", 1233);
        // 0 - Ánh sáng sau xiềng xích
        route(0, 32200, 1, 50, new int[]{}, -1,
                step(Kind.TALK, 89, -1, "Kiểm tra Xiềng xích"),
                step(Kind.TALK, 89, -1, ""),
                step(Kind.TALK, 90, -1, "Kiểm tra Lá phong đỏ"),
                step(Kind.TALK, 90, -1, ""),
                step(Kind.TALK, 50, -1, "Kể cho Mai về chiếc lá"),
                step(Kind.TALK, 50, -1, ""),
                step(Kind.FINISH, 50, -1, "Báo lại Mai"));
        // 1 - Lời chào của Mai
        route(1, 32203, 1, 50, new int[]{}, -1,
                step(Kind.QUIZ, 50, -1, "Trả lời câu hỏi của Mai"),
                step(Kind.QUIZ, 50, -1, ""),
                step(Kind.QUIZ, 50, -1, ""),
                step(Kind.QUIZ, 50, -1, ""),
                step(Kind.QUIZ, 50, -1, ""),
                step(Kind.FINISH, 50, -1, "Báo lại Mai"));
        // 2 - Nhát kiếm đầu tiên
        route(2, 32205, 1, 51, new int[]{}, -1,
                step(Kind.EQUIP, 51, -1, "Trang bị vũ khí rồi gặp Mai"),
                step(Kind.HUNT, 262, 1464, "Hạ Quả cầu đá nhỏ và nhặt Mảnh cầu đá"),
                step(Kind.FINISH, 51, 1464, "Giao Mảnh cầu đá cho Mai · Bãi tập"));
        // 3 - Bữa trưa bị đánh cắp
        route(3, 32206, 1, 51, new int[]{1465}, -1,
                step(Kind.EAT, 51, 1465, "Dùng Táo của Mai trong túi đồ"),
                step(Kind.TALK, 51, -1, "Gặp Mai · Bãi tập"),
                step(Kind.TALK, 52, -1, "Gặp Mai · Lối ra"),
                step(Kind.TALK, 52, -1, ""),
                step(Kind.FINISH, 51, -1, "Báo lại Mai · Bãi tập"));
        // 4 - Áo giáp của người đi biển
        route(4, 32209, 1, 52, new int[]{}, -1,
                step(Kind.TALK, 52, -1, "Trao đổi với Mai · Lối ra"),
                step(Kind.EQUIP, 52, -1, "Trang bị vũ khí rồi gặp Mai"),
                step(Kind.TALK, 52, -1, "Gặp Mai · Lối ra"),
                step(Kind.FINISH, 52, -1, "Báo lại Mai · Lối ra"));
        // 5 - Tấm vé của Lucas
        route(5, 32210, 1, 52, new int[]{}, -1,
                step(Kind.TALK, 52, -1, "Gặp Mai · Lối ra"),
                step(Kind.TALK, 53, -1, "Gặp Trưởng làng Lucas"),
                step(Kind.FINISH, 53, -1, "Báo lại Trưởng làng Lucas"));
        // 6 - Lần cuối nhìn về làng
        route(6, 32211, 1, 53, new int[]{1466}, -1,
                step(Kind.TALK, 53, -1, "Gặp Trưởng làng Lucas"),
                step(Kind.TALK, 54, -1, "Gặp Thuyền trưởng Shanks"),
                step(Kind.TALK, 55, -1, "Gặp Sugar"),
                step(Kind.TALK, 54, -1, "Gặp Thuyền trưởng Shanks"),
                step(Kind.FINISH, 54, 1466, "Giao Vé tàu của Lucas cho Thuyền trưởng Shanks"));
        // 7 - Cô gái mất vé
        route(7, 32213, 1, 55, new int[]{}, -1,
                step(Kind.TAKE, 91, 1467, "Lấy Vé tàu của Sugar tại Thùng hành lý"),
                step(Kind.QUIZ, 55, -1, "Trả lời câu hỏi của Sugar"),
                step(Kind.QUIZ, 55, -1, ""),
                step(Kind.QUIZ, 55, -1, ""),
                step(Kind.QUIZ, 55, -1, ""),
                step(Kind.QUIZ, 55, -1, ""),
                step(Kind.QUIZ, 54, -1, "Trả lời câu hỏi của Thuyền trưởng Shanks"),
                step(Kind.QUIZ, 54, -1, ""),
                step(Kind.QUIZ, 54, -1, ""),
                step(Kind.QUIZ, 54, -1, ""),
                step(Kind.QUIZ, 54, -1, ""),
                step(Kind.QUIZ, 56, -1, "Trả lời câu hỏi của Tess"),
                step(Kind.QUIZ, 56, -1, ""),
                step(Kind.QUIZ, 56, -1, ""),
                step(Kind.QUIZ, 56, -1, ""),
                step(Kind.QUIZ, 56, -1, ""),
                step(Kind.FINISH, 55, 1467, "Giao Vé tàu của Sugar cho Sugar"));
        // 8 - Hành khách dưới khoang
        route(8, 32214, 1, 54, new int[]{}, -1,
                step(Kind.TALK, 54, -1, "Trao đổi với Thuyền trưởng Shanks"),
                step(Kind.TALK, 56, -1, "Gặp Tess"),
                step(Kind.HUNT, 263, -1, "Hạ Mano"),
                step(Kind.TALK, 54, -1, "Gặp Thuyền trưởng Shanks"),
                step(Kind.FINISH, 54, -1, "Báo lại Thuyền trưởng Shanks"));
        // 9 - Năm con đường
        route(9, 32216, 1, 55, new int[]{}, -1,
                step(Kind.TALK, 55, -1, "Gặp Sugar"),
                step(Kind.TALK, 56, -1, "Gặp Tess"),
                step(Kind.TALK, 54, -1, "Gặp Thuyền trưởng Shanks"),
                step(Kind.FINISH, 57, -1, "Báo lại Helena"));
        // 10 - Chiếc lá giữa hai trang
        route(10, 32240, 10, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Trao đổi với Helena"),
                step(Kind.TALK, 90, -1, "Kiểm tra Lá phong đỏ"),
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.FINISH, 57, -1, "Báo lại Helena"));
        // 11 - Hẹn nhau dưới gốc cây
        route(11, 32241, 25, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.TALK, 58, -1, "Gặp Sugar"),
                step(Kind.FINISH, 58, -1, "Báo lại Sugar"));
        // 12 - Vết thương của cổ thụ
        route(12, 32242, 25, 58, new int[]{}, -1,
                step(Kind.TALK, 58, -1, "Trao đổi với Sugar"),
                step(Kind.TALK, 59, -1, "Gặp Sugar · Gốc cổ thụ"),
                step(Kind.HUNT, 264, -1, "Hạ Sâu đục cây"),
                step(Kind.TALK, 58, -1, "Gặp Sugar"),
                step(Kind.FINISH, 58, -1, "Báo lại Sugar"));
        // 13 - Ba người giữ rừng
        route(13, 32243, 25, 59, new int[]{}, -1,
                step(Kind.TALK, 59, -1, "Gặp Sugar · Gốc cổ thụ"),
                step(Kind.TALK, 58, -1, "Gặp Sugar"),
                step(Kind.TALK, 60, -1, "Gặp Sabitrama"),
                step(Kind.TALK, 60, -1, ""),
                step(Kind.FINISH, 60, -1, "Báo lại Sabitrama"));
        // 14 - Thuốc cho rễ cây
        route(14, 32244, 25, 60, new int[]{}, -1,
                step(Kind.TALK, 60, -1, "Gặp Sabitrama"),
                step(Kind.TAKE, 92, 1468, "Lấy Quả Ellivra tại Bụi Ellivra"),
                step(Kind.TALK, 60, -1, "Gặp Sabitrama"),
                step(Kind.FINISH, 60, 1468, "Giao Quả Ellivra cho Sabitrama"));
        // 15 - Thư qua Ngã Sáu
        route(15, 32246, 25, 60, new int[]{1469}, -1,
                step(Kind.GIVE, 58, 1469, "Giao Dưỡng chất cho cây cho Sugar"),
                step(Kind.TALK, 59, -1, "Gặp Sugar · Gốc cổ thụ"),
                step(Kind.TALK, 61, -1, "Gặp Rondo"),
                step(Kind.TALK, 61, -1, ""),
                step(Kind.FINISH, 61, -1, "Báo lại Rondo"));
        // 16 - Quê nhà của Rondo
        route(16, 32249, 25, 61, new int[]{}, -1,
                step(Kind.TALK, 61, -1, "Gặp Rondo"),
                step(Kind.TALK, 62, -1, "Gặp Katalion"),
                step(Kind.TALK, 61, -1, "Gặp Rondo"),
                step(Kind.FINISH, 62, -1, "Báo lại Katalion"));
        // 17 - Người lạc giữa hai bờ
        route(17, 32251, 25, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.TALK, 63, -1, "Gặp Kyrin"),
                step(Kind.FINISH, 63, -1, "Báo lại Kyrin"));
        // 18 - Dấu chân trên boong
        route(18, 32253, 25, 63, new int[]{}, -1,
                step(Kind.TALK, 63, -1, "Gặp Kyrin"),
                step(Kind.TALK, 64, -1, "Gặp Tess"),
                step(Kind.TALK, 64, -1, ""),
                step(Kind.FINISH, 64, -1, "Báo lại Tess"));
        // 19 - Điều Tess giấu kín
        route(19, 32255, 25, 64, new int[]{}, -1,
                step(Kind.TALK, 64, -1, "Trao đổi với Tess"),
                step(Kind.TALK, 63, -1, "Gặp Kyrin"),
                step(Kind.FINISH, 64, -1, "Báo lại Tess"));
        // 20 - Lời mời của Olivia
        route(20, 32256, 25, 64, new int[]{}, -1,
                step(Kind.TALK, 64, -1, "Gặp Tess"),
                step(Kind.TALK, 65, -1, "Gặp Olivia"),
                step(Kind.FINISH, 65, -1, "Báo lại Olivia"));
        // 21 - Mật thất của hội
        route(21, 32259, 25, 65, new int[]{}, -1,
                step(Kind.TALK, 95, -1, "Kiểm tra Két của hội"),
                step(Kind.HUNT, 265, -1, "Hạ Thỏ khả nghi"),
                step(Kind.TALK, 66, -1, "Gặp Chúa tể Bóng Tối"),
                step(Kind.FINISH, 66, -1, "Báo lại Chúa tể Bóng Tối"));
        // 22 - Đoàn xe từ Nihal
        route(22, 32266, 45, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Trao đổi với Helena"),
                step(Kind.TALK, 67, -1, "Gặp Olivia"),
                step(Kind.FINISH, 57, -1, "Báo lại Helena"));
        // 23 - Bản đồ dưới lớp lót
        route(23, 32267, 45, 57, new int[]{}, 1470,
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.HUNT, 266, 1470, "Hạ Thỏ mặt nạ đen và nhặt Ngọc sa mạc Nihal"),
                step(Kind.FINISH, 67, 1470, "Báo lại Olivia"));
        // 24 - Cuộc bàn giao
        route(24, 32268, 45, 67, new int[]{}, -1,
                step(Kind.TALK, 67, -1, "Gặp Olivia"),
                step(Kind.TALK, 68, -1, "Gặp Olivia giả"),
                step(Kind.FINISH, 67, 1470, "Giao Ngọc sa mạc Nihal cho Olivia"));
        // 25 - Hai bóng người
        route(25, 32270, 45, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Trao đổi với Helena"),
                step(Kind.TALK, 68, -1, "Gặp Olivia giả"),
                step(Kind.TALK, 67, -1, "Gặp Olivia"),
                step(Kind.FINISH, 57, -1, "Báo lại Helena"));
        // 26 - Bằng chứng ở Ereve
        route(26, 32275, 60, 69, new int[]{}, -1,
                step(Kind.TALK, 69, -1, "Gặp Olivia"),
                step(Kind.TALK, 70, -1, "Gặp Rondo"),
                step(Kind.FINISH, 70, -1, "Báo lại Rondo"));
        // 27 - Hồ sơ biến hình
        route(27, 32277, 60, 71, new int[]{1471}, -1,
                step(Kind.TALK, 71, -1, "Gặp Nineheart"),
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.FINISH, 57, 1471, "Giao Thư của Nineheart cho Helena"));
        // 28 - Đường vào mỏ
        route(28, 32284, 60, 72, new int[]{}, 1472,
                step(Kind.TALK, 72, -1, "Trao đổi với Xenon"),
                step(Kind.TALK, 73, -1, "Gặp Jigmund"),
                step(Kind.TALK, 72, -1, "Gặp Xenon"),
                step(Kind.FINISH, 72, -1, "Báo lại Xenon"));
        // 29 - Tín hiệu của Kháng chiến
        route(29, 32289, 60, 73, new int[]{}, -1,
                step(Kind.TALK, 73, -1, "Gặp Jigmund"),
                step(Kind.TALK, 74, -1, "Gặp Jigmund · Kháng chiến"),
                step(Kind.FINISH, 74, 1472, "Giao Hồ sơ Kháng chiến cho Jigmund · Kháng chiến"));
        // 30 - Kẻ đột nhập thánh địa
        route(30, 32292, 70, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.TALK, 75, -1, "Gặp Đá thiêng"),
                step(Kind.TALK, 75, -1, ""),
                step(Kind.FINISH, 75, -1, "Báo lại Đá thiêng"));
        // 31 - Lối đi pha lê
        route(31, 32294, 70, 75, new int[]{}, 1473,
                step(Kind.TALK, 75, -1, "Gặp Đá thiêng"),
                step(Kind.HUNT, 267, 1473, "Hạ Pháp sư biến hình và nhặt Đá Phong Ấn Nihal"),
                step(Kind.TALK, 75, -1, "Gặp Đá thiêng"),
                step(Kind.FINISH, 75, 1473, "Báo lại Đá thiêng"));
        // 32 - Vật thất lạc
        route(32, 32295, 70, 75, new int[]{}, -1,
                step(Kind.TALK, 75, -1, "Gặp Đá thiêng"),
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.FINISH, 57, 1473, "Giao Đá Phong Ấn Nihal cho Helena"));
        // 33 - Cánh cửa Hiện Tại
        route(33, 32307, 80, 57, new int[]{}, -1,
                step(Kind.TALK, 57, -1, "Gặp Helena"),
                step(Kind.TALK, 76, -1, "Kiểm tra Cửa Hiện Tại"),
                step(Kind.TALK, 96, -1, "Kiểm tra Phong ấn thời gian"),
                step(Kind.FINISH, 76, -1, "Báo lại Cửa Hiện Tại"));
        // 34 - Giọng nói sau màn đêm
        route(34, 32313, 80, 77, new int[]{}, -1,
                step(Kind.TALK, 96, -1, "Kiểm tra Phong ấn thời gian"),
                step(Kind.TALK, 77, -1, "Gặp Giọng nói trong ấn"),
                step(Kind.FINISH, 77, -1, "Báo lại Giọng nói trong ấn"));
        // 35 - Nước cho cây phong
        route(35, 32317, 90, 78, new int[]{}, -1,
                step(Kind.TAKE, 93, 1474, "Lấy Xô nước đầy tại Suối nước trong"),
                step(Kind.TALK, 78, -1, "Gặp Sugar · Đồi phong"),
                step(Kind.FINISH, 78, 1474, "Giao Xô nước đầy cho Sugar · Đồi phong"));
        // 36 - Tiếng vọng của các anh hùng
        route(36, 32320, 90, 79, new int[]{}, -1,
                step(Kind.TALK, 79, -1, "Trao đổi với Tess"),
                step(Kind.TALK, 80, -1, "Gặp Aran"),
                step(Kind.FINISH, 79, -1, "Báo lại Tess"));
        // 37 - Bí mật của viên đá
        route(37, 32332, 90, 81, new int[]{}, -1,
                step(Kind.TALK, 81, -1, "Trao đổi với Evan"),
                step(Kind.TALK, 80, -1, "Gặp Aran"),
                step(Kind.TALK, 81, -1, "Gặp Evan"),
                step(Kind.FINISH, 81, -1, "Báo lại Evan"));
        // 38 - Đèn trên đảo vắng
        route(38, 32337, 90, 82, new int[]{}, -1,
                step(Kind.TALK, 82, -1, "Gặp Mercedes"),
                step(Kind.TAKE, 94, 1475, "Lấy Bản nhạc phép thuật tại Hộp nhạc"),
                step(Kind.TALK, 94, -1, "Kiểm tra Hộp nhạc"),
                step(Kind.FINISH, 82, 1475, "Giao Bản nhạc phép thuật cho Mercedes"));
        // 39 - Câu hỏi của Phantom
        route(39, 32342, 90, 83, new int[]{1476}, -1,
                step(Kind.GIVE, 83, 1476, "Giao Biểu ngữ của Cygnus cho Phantom"),
                step(Kind.TALK, 83, -1, "Gặp Phantom"),
                step(Kind.HUNT, 268, -1, "Hạ Rô-bốt canh rừng"),
                step(Kind.TALK, 84, -1, "Gặp Luminous"),
                step(Kind.FINISH, 83, -1, "Báo lại Phantom"));
        // 40 - Bắt đầu từ một hạt giống
        route(40, 32350, 100, 85, new int[]{1477, 1478, 1479}, -1,
                step(Kind.GIVE, 97, 1477, "Giao Hộp dụng cụ sửa bến cho Rondo · Bến tàu"),
                step(Kind.GIVE, 98, 1478, "Giao Hộp dụng cụ sửa nhà cho Tess · Tái thiết"),
                step(Kind.GIVE, 99, 1479, "Giao Hộp hạt giống cho Sugar · Hạt giống"),
                step(Kind.TALK, 57, -1, "Báo tin cho Helena"),
                step(Kind.FINISH, 57, -1, "Báo lại Helena"));
        // 41 - Bóng tối trở lại
        route(41, 32355, 100, 86, new int[]{}, -1,
                step(Kind.TALK, 86, -1, "Trao đổi với Hắc Pháp Sư"),
                step(Kind.TALK, 96, -1, "Kiểm tra Phong ấn thời gian"),
                step(Kind.FINISH, 86, -1, "Báo lại Hắc Pháp Sư"));
        // 42 - Đá Phong Ấn của đảo
        route(42, 32358, 100, 87, new int[]{}, -1,
                step(Kind.TALK, 77, -1, "Gặp Giọng nói trong ấn"),
                step(Kind.HUNT, 269, -1, "Hạ Bóng Hắc Pháp Sư"),
                step(Kind.TALK, 87, -1, "Gặp Linh hồn Maple"),
                step(Kind.FINISH, 87, -1, "Gặp Linh hồn Maple để hồi sinh đảo"));
    }
    private static Route route(int id){return id>=0&&id<ROUTES.length?ROUTES[id]:null;}
    static boolean managed(Char c){return c.taskMain!=null && route(c.taskId)!=null && c.taskMain.taskId==c.taskId;}
    public static boolean monster(int id){return ENEMIES.containsKey(id);}
    public static boolean material(int id){return ITEMS.containsKey(id);}
    public static boolean npc(int id){return PEOPLE.containsKey(id);}
    public static int mobModel(int id){var mob=ENEMIES.get(id);return mob==null?id:mob.model;}
    static Step active(Char c){
        if(!managed(c))return null;
        var r=ROUTES[c.taskId];int index=c.taskMain.index;
        return index>=0&&index<r.steps.length?r.steps[index]:null;
    }
    public static void registerActors(){
        NpcManager npcs=NpcManager.getInstance();
        for(Actor a:PEOPLE.values()){
            if(a.id!=npcs.getNpcTemplates().size())throw new IllegalStateException("NPC catalog changed at "+a.id);
            NpcTemplate n=new NpcTemplate();n.npcTemplateId=a.id;n.name=a.name;n.menu=new String[0][];
            var model=npcs.find(12);n.headId=model.headId;n.bodyId=model.bodyId;n.legId=model.legId;npcs.add(n);
        }
        MobManager mobs=MobManager.getInstance();
        for(Enemy e:ENEMIES.values()){
            if(e.actor.id!=mobs.getMobs().size())throw new IllegalStateException("Monster catalog changed at "+e.actor.id);
            MobTemplate t=new MobTemplate(), base=mobs.find(e.model);
            t.id=e.actor.id;t.name=e.actor.name;t.type=1;t.level=(short)e.level;t.hp=e.hp;
            t.rangeMove=0;t.speed=1;t.typeFly=base.typeFly;t.numberImage=base.numberImage;
            t.frameBoss=base.frameBoss;t.frameBossAttack=base.frameBossAttack;t.frameBossMove=base.frameBossMove;
            t.imgInfo=base.imgInfo;t.frameChar=base.frameChar;t.sequence=base.sequence;t.indexSplash=base.indexSplash;
            mobs.add(t);
        }
    }
    public static void registerItems(List<ItemTemplate> items){
        for(Material m:ITEMS.values()){
            if(items.size()!=m.id)throw new IllegalStateException("Item catalog changed at "+m.id);
            ItemTemplate t=new ItemTemplate();t.id=m.id;t.name=m.name;t.gender=2;t.type=ItemTemplate.TYPE_TASK_SAVE;
            t.icon=(short)m.icon;t.level=1;t.part=-1;t.fashion=-1;t.isUpToUp=true;
            t.description=m.source==2010000?"Ăn táo để hoàn thành bài học của Mai.":"Vật phẩm hành trình Maple. Xem điểm giao trong Hoạt động.";
            items.add(t);
        }
    }
    public static void populate(TileMap map){
        int next=map.npcs.stream().mapToInt(n->n.id).max().orElse(-1)+1;
        for(Actor a:PEOPLE.values())if(a.map==map.id){
            map.npcs.add(NpcFactory.getInstance().newNpc(next++,a.id,a.x,a.y,1));
        }
        for(Actor a:SPAWNS)if(a.map==map.id){
            if(map.monsterCoordinates.size()>=127)throw new IllegalStateException("Map full "+map.id);
            map.monsterCoordinates.add(new MobPosition((short)a.id,(short)a.x,(short)a.y,false));
        }
    }
    public static void bind(TaskTemplate t){
        int id=t.getTaskId();Route r=route(id);if(r==null)return;
        int n=r.steps.length;
        if(t.getCounts().length!=n || t.getSubNames().length!=n || Server.npcTasks[id].length!=n+1
                || Server.mapTasks[id].length!=n+1 || r.tms!=MapleStory.page(id).source())
            throw new IllegalStateException("Incompatible story slot "+id);
        short[] counts=new short[n],items=new short[n];short[][] mobs=new short[n][2];String[] names=new String[n];
        Arrays.fill(counts,(short)-1);Arrays.fill(items,(short)-1);
        Server.npcTasks[id][0]=(byte)r.giver.id;Server.mapTasks[id][0]=(byte)r.giver.map;
        for(int i=0;i<n;i++){
            Step s=r.steps[i];boolean hunt=s.kind==Kind.HUNT;
            names[i]=s.text;mobs[i][0]=(short)(hunt?s.actor.id:-1);
            if(hunt)counts[i]=1;
            if(s.item!=null)items[i]=(short)s.item.id;
            Server.mapTasks[id][i+1]=(byte)s.actor.map;
            Server.npcTasks[id][i+1]=(byte)(hunt?-2:s.actor.id);
        }
        t.setSubNames(names);t.setCounts(counts);t.setItems(items);t.setMobs(mobs);t.setLeveRequire((short)r.level);
    }
    // A player partway through the old ten-hit training step finishes only the
    // outstanding hits. New recruits use the TMS one-kill condition. Never edit a shared template.
    static void resume(Task task,boolean migrated){
        if(task==null || task.taskId!=2 || task.index!=1 || !migrated)return;
        TaskTemplate t=task.template;
        short[] counts=t.getCounts().clone();counts[1]=10;
        task.template=TaskTemplate.builder().taskId(t.getTaskId()).name(t.getName()).detail(t.getDetail())
                .subNames(t.getSubNames()).counts(counts).mobs(t.getMobs()).items(t.getItems()).leveRequire(t.getLeveRequire()).build();
    }
    static boolean ten(Task t){return t!=null&&t.taskId==2&&t.index==1&&t.template.getCounts()[1]==10;}
    private static boolean usable(Char c){return MapleJourney.player(c)&&!c.isDead&&c.trade==null&&c.zone!=null;}
    private static boolean near(Char c,Actor a){
        if(!usable(c)||c.mapId!=a.map||c.zone.tilemap.id!=a.map)return false;
        Npc n=c.zone.getNpc(a.id);
        return n!=null&&Math.abs(n.cx-c.x)<60&&Math.abs(n.cy-c.y)<40;
    }
    private static int slot(Char c,Material m){return c.getIndexItemByIdInBag(m.id,true);}
    private static boolean has(Char c,Material m){int i=slot(c,m);return i>=0&&c.bag[i]!=null&&c.bag[i].has(1);}
    private static Item create(Material m){Item it=ItemFactory.getInstance().newItem(m.id);it.isLock=true;it.setQuantity(1);return it;}
    private static boolean issue(Char c,Material m){
        if(has(c,m))return true;
        if(!c.themItemToBag(create(m))){c.warningBagFull();return false;}
        c.serverMessage("Đã nhận "+m.name+".");return true;
    }
    private static void consume(Char c,Material m){int i=slot(c,m);if(i>=0)c.removeItem(i,1,true);}
    static boolean accept(Char c){
        Route r=route(c.taskId);if(r==null)return false;
        if(!near(c,r.giver)||c.taskMain!=null)return true;
        if(c.level<r.level){c.serverMessage("Cần đạt cấp "+r.level+" để nhận nhiệm vụ.");return true;}
        int missing=0;for(Material m:r.supplies)if(!has(c,m))missing++;
        if(c.getSlotNull()<missing){c.warningBagFull();return true;}
        for(Material m:r.supplies)if(!issue(c,m))return true;
        c.taskMain=new Task(c.taskId,(byte)0,(short)-1);c.nAnswer=0;
        c.getService().sendTaskInfo();
        if(active(c).kind==Kind.EQUIP && weapon(c))advance(c);
        explain(c);return true;
    }
    private static boolean weapon(Char c){return c.equipment!=null&&c.equipment[1]!=null&&c.equipment[1].template.isTypeWeapon();}
    static void equipped(Char c){if(usable(c)&&active(c)!=null&&active(c).kind==Kind.EQUIP&&weapon(c))advance(c);}
    private static void advance(Char c){
        if(!managed(c)||c.taskMain.isComplete())return;
        c.advanceMapleTask();
        if(active(c)!=null&&active(c).kind==Kind.EQUIP&&weapon(c))c.advanceMapleTask();
    }
    static boolean consumeQuestItem(Char c,Item item){
        if(!material(item.id))return false;
        synchronized(c){
            var s=active(c);
            if(usable(c)&&s!=null&&s.kind==Kind.EAT&&s.item.id==item.id&&item.isLock&&has(c,s.item)){
                consume(c,s.item);c.addHp(Math.min(30,Math.max(0,c.maxHP-c.hp)));c.getService().updateHp();advance(c);explain(c);
            }else c.serverMessage("Xem nơi giao vật phẩm trong Hoạt động > Hành trình.");
        }
        return true;
    }
    static boolean mayFinish(Char c){
        var s=active(c);if(s==null||s.kind!=Kind.FINISH||!near(c,s.actor))return false;
        if(s.item!=null&&!has(c,s.item)){c.serverMessage("Cần có "+s.item.name+" để giao.");return false;}
        var carry=ROUTES[c.taskId].carry;
        return carry==null||issue(c,carry);
    }
    static void complete(Char c){
        var s=active(c);if(s!=null&&s.item!=null&&s.item!=ROUTES[c.taskId].carry)consume(c,s.item);
    }
    static boolean readyQuiz(Char c,int npcId){var s=active(c);return s!=null&&s.kind==Kind.QUIZ&&s.actor.id==npcId&&near(c,s.actor);}
    private static void talk(Char c,Actor a,Task task,int index){
        c.lockItem.lock();
        try { synchronized(c){
            if(!near(c,a)||task!=c.taskMain||task==null||task.index!=index)return;
            Step s=active(c);if(s==null||s.actor!=a)return;
            switch(s.kind){
                case TAKE -> {if(!issue(c,s.item))return;}
                case GIVE -> {
                    if(!has(c,s.item)){c.serverMessage("Thiếu "+s.item.name+". Hãy quay lại người giao nhiệm vụ.");return;}
                    consume(c,s.item);
                }
                case EQUIP -> {if(!weapon(c)){explain(c);return;}}
                case EAT -> {if(!has(c,s.item))issue(c,s.item);explain(c);return;}
                case TALK -> { }
                default -> {return;}
            }
            advance(c);
            // Consecutive lines of one conversation share one interaction. Never skip the hand-in.
            while(active(c)!=null&&active(c).actor==a&&active(c).kind==Kind.TALK)advance(c);
            explain(c);
        }} finally {c.lockItem.unlock();}
    }
    private static void explain(Char c){
        var s=active(c);if(s==null)return;
        String map=MapManager.getInstance().find(s.actor.map).tilemap.name;
        c.serverMessage(s.text+" · "+map+" ("+s.actor.x+", "+s.actor.y+")");
    }
    // Explorer path (TMS 32360). The equipment slot alone cannot distinguish
    // Dark Knight, Aran, Eunwol and Hoyoung, who all use the same NSO weapon.
    public static int explorerPath(Char c){
        int hero=HeroClass.valid(c.heroClass)?c.heroClass:HeroClass.defaultFor(c.classId);
        return switch(hero){
            case HeroClass.HERO, HeroClass.PALADIN, HeroClass.SOULMASTER, HeroClass.HAYATO,
                 HeroClass.ADELE, HeroClass.DARKKNIGHT, HeroClass.ARAN -> 1;
            case HeroClass.ARCHMAGE_IL, HeroClass.ARCHMAGEFP, HeroClass.BISHOP,
                 HeroClass.LUMINOUS, HeroClass.KANNA, HeroClass.EVAN -> 2;
            case HeroClass.BOWMASTER, HeroClass.MARKSMAN, HeroClass.WILDHUNTER, HeroClass.WINDBREAKER -> 3;
            case HeroClass.NIGHTLORD, HeroClass.DUALBLADE, HeroClass.SHADOWER, HeroClass.CADENA, HeroClass.HOYOUNG -> 4;
            case HeroClass.EUNWOL -> 5;
            default -> 0;
        };
    }
    // 32247 and 32248 share the conversation and hand-in of NSO slot 15.
    // Bind the menu to the original task instance so late selections cannot finish a later quest.
    private static void giveRondoHat(Char c,Actor a,Task task,int item){
        c.lockItem.lock();
        try { synchronized(c){
            if(!near(c,a)||task!=c.taskMain||!managed(c)||c.taskId!=15||task.index!=4||
                    a.id!=61||explorerPath(c)!=2)return;
            c.finishTask(false);
            if(c.taskId==16 && c.taskMain==null){
                c.journey.chooseRondoHat(item);
                c.getService().sendHeroClass();
            }
        }} finally {c.lockItem.unlock();}
    }
    static void menu(Char c,int id){
        Actor a=PEOPLE.get(id);if(a==null)return;
        Route r=route(c.taskId);Step s=active(c);
        if(!near(c,a)) {c.serverMessage("Hãy đến gần "+a.name+".");return;}
        if(r==null){c.menus.add(new Menu(CMDMenu.EXECUTE,"Cuốn sách phiêu lưu",()->c.serverMessage("Bạn đã hoàn thành hành trình Đảo Maple.")));return;}
        if(s==null && r.giver==a){
            c.menus.add(new Menu(CMDMenu.NHAN_NHIEM_VU,MapleStory.page(c.taskId).title()));return;
        }
        if(s!=null&&s.actor==a){
            var task=c.taskMain;int index=task.index;
            if(id==61 && c.taskId==15 && index==4 && s.kind==Kind.FINISH && explorerPath(c)==2){
                c.menus.add(new Menu(CMDMenu.EXECUTE,"Trả mũ lông cho Rondo",()->giveRondoHat(c,a,task,4033883)));
                c.menus.add(new Menu(CMDMenu.EXECUTE,"Tặng khăn sao đỏ",()->giveRondoHat(c,a,task,4033881)));
                c.menus.add(new Menu(CMDMenu.EXECUTE,"Tặng mũ hổ xanh",()->giveRondoHat(c,a,task,4033882)));
            }
            else if(s.kind==Kind.FINISH)c.menus.add(new Menu(CMDMenu.HOAN_THANH_NHIEM_VU,"Trả nhiệm vụ"));
            else if(s.kind==Kind.QUIZ)c.menus.add(new Menu(CMDMenu.LAM_NHIEM_VU,"Trả lời câu đố"));
            else c.menus.add(new Menu(CMDMenu.EXECUTE,s.text,()->talk(c,a,task,index)));
        }
        if(s!=null&&a==r.giver){
            Material missing=recoverable(c,r);
            if(missing!=null)c.menus.add(new Menu(CMDMenu.EXECUTE,"Nhận lại "+missing.name,()->{
                c.lockItem.lock();try{synchronized(c){if(near(c,a)&&active(c)==s&&recoverable(c,r)==missing)issue(c,missing);}}finally{c.lockItem.unlock();}
            }));
        }
        if(c.menus.isEmpty())c.menus.add(new Menu(CMDMenu.EXECUTE,"Hỏi đường",()->c.serverMessage(direction(c))));
    }
    private static Material recoverable(Char c,Route r){
        var s=active(c);if(s==null)return null;
        if(s.item!=null&&!has(c,s.item)&&(s.kind==Kind.EAT||s.kind==Kind.FINISH||s.kind==Kind.GIVE))return s.item;
        return null;
    }
    public static boolean canHunt(Char c,Mob m){
        if(!usable(c)||m==null||m.zone!=c.zone)return false;
        var s=active(c);return s!=null&&s.kind==Kind.HUNT&&s.actor.id==m.template.id&&s.actor.map==c.mapId;
    }
    public static void killed(Char c,Mob m){
        if(c==null)return;
        synchronized(c){
            if(!m.isDead||!canHunt(c,m))return;
            Task t=c.taskMain;Step s=active(c);int target=t.template.getCounts()[t.index];
            if(t.count<target){t.count=(short)(Math.max(0,t.count)+1);c.getService().updateTaskCount(t.count);}
            if(t.count<target)return;
            if(s.item==null||has(c,s.item)){advance(c);explain(c);return;}
            // A personal drop can be obtained again if it expires or a full bag blocks pickup.
            var drop=new ItemMap(m.zone.numberDropItem++);drop.setX(m.x);drop.setY(m.y);drop.setItem(create(s.item));drop.setOwnerID(c.id);
            m.zone.addItemMap(drop);m.zone.getService().addItemMap(drop);
            c.serverMessage("Nhặt "+s.item.name+" để tiếp tục.");
        }
    }
    static boolean pickup(Char c,ItemMap drop){
        if(!material(drop.getItemID()))return false;
        synchronized(c){
            Step s=active(c);
            if(!usable(c)||s==null||s.kind!=Kind.HUNT||c.mapId!=s.actor.map||drop.getOwnerID()!=c.id||
                    s.item==null||s.item.id!=drop.getItemID()||c.taskMain.count<c.taskMain.template.getCounts()[c.taskMain.index])return true;
            if(!issue(c,s.item))return true;
            drop.setPickedUp(true);c.zone.getService().pickItem(c,drop);c.zone.removeItem(drop);advance(c);explain(c);
        }
        return true;
    }
    static String direction(Char c){
        Route r=route(c.taskId);if(r==null)return "Đã hoàn thành hành trình.";
        Step s=active(c);Actor dest=s==null?r.giver:s.actor;
        String map=MapManager.getInstance().find(dest.map).tilemap.name;
        return dest.name+" · "+map+"  ("+dest.x+", "+dest.y+")";
    }
    static boolean atNpc(Char c,int id){Actor a=PEOPLE.get(id);return a!=null&&near(c,a);}
    static String hint(Char c){
        var s=active(c);Route r=route(c.taskId);if(r==null)return "";
        Actor a=s==null?r.giver:s.actor;
        if(s==null && c.level<r.level)return "Cần cấp "+r.level+". Hiện tại cấp "+c.level+".";
        if(s!=null&&s.kind==Kind.HUNT&&s.item!=null&&c.taskMain.count>=c.taskMain.template.getCounts()[c.taskMain.index])return "Nhặt "+s.item.name+". Nếu mất, hạ lại quái.";
        if(s!=null&&recoverable(c,r)!=null)return "Nhận lại tại "+r.giver.name+" · "+MapManager.getInstance().find(r.giver.map).tilemap.name+" ("+r.giver.x+", "+r.giver.y+")";
        if(c.mapId==a.map || c.zone==null)return "";
        int[] from=new int[200];Arrays.fill(from,-1);
        if(c.mapId<0||c.mapId>=from.length)return "";
        Deque<Integer> search=new ArrayDeque<>();search.add((int)c.mapId);from[c.mapId]=c.mapId;
        while(!search.isEmpty()){
            int here=search.removeFirst();var area=MapManager.getInstance().find(here);if(area==null)continue;
            for(var gate:area.tilemap.waypoints){
                int dest=gate.next;if(dest<0||dest>=from.length||from[dest]>=0||!c.isCanEnterMap(dest))continue;
                from[dest]=here;
                if(dest==a.map){
                    while(from[dest]!=c.mapId)dest=from[dest];
                    var next=MapManager.getInstance().find(dest);
                    return next==null?"":"Cổng tiếp theo · "+next.tilemap.name;
                }
                search.addLast(dest);
            }
        }
        return "Trở về làng để tiếp tục hành trình.";
    }
}
