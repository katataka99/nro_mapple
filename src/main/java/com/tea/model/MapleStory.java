package com.tea.model;

import com.tea.constants.CMDMenu;
import com.tea.task.TaskTemplate;

/** Vietnamese Explorer campaign based on the supplied TMS QuestData. Each entry
 * occupies one existing task slot. Quest ids, stage indices, objectives, items,
 * NPC routes and reward checks are always owned by the original task engine. */
public final class MapleStory {
    private MapleStory() {}
    record Page(int source, int steps, String chapter, String title, String story, String end) {}
    private static final Page[] BOOK = {
        new Page(32200,7,"Đảo Maple","Ánh sáng sau xiềng xích","Tôi mở mắt trong bóng tối. Qua một mắt xích rạn nứt, tôi thấy nắng và một chiếc lá phong đỏ. Khi chạm đất, tôi đã ở trên cành cây cao nhất đảo.","Dân làng chỉ cho tôi con đường xuống bến cảng."),
        new Page(32203,6,"Đảo Maple","Lời chào của Mai","Mai nhặt chiếc lá vướng trên tóc tôi. Cô gọi tôi là nhà thám hiểm, rồi hỏi liệu tôi có biết mình vừa đặt chân đến đâu. Tôi đành thú nhận mình chưa biết cả tên hòn đảo.","Tôi ghi hai chữ đầu tiên vào sổ tay. Đảo Maple."),
        new Page(32205,3,"Đảo Maple","Nhát kiếm đầu tiên","Mai chỉ cho tôi những quả cầu đá dưới chân đồi. Tôi phải trang bị vũ khí, đánh vỡ quả cầu rồi mang về một mảnh đá để chứng minh mình đã sẵn sàng.","Mai xem mảnh đá rồi mỉm cười. Bài học tiếp theo đã nằm trong túi tôi."),
        new Page(32206,5,"Đảo Maple","Quả táo của Mai","Mai đưa tôi một quả táo và bảo tôi thử ăn ngay. Đường ra bến còn dài, tôi phải học cách tự hồi sức trong lúc đi đường.","Tôi đã biết cách dùng đồ trong túi. Từ xa, tiếng còi tàu vọng vào làng."),
        new Page(32209,4,"Đảo Maple","Áo giáp của người đi biển","Gió cảng thổi xuyên qua tấm áo mỏng. Trưởng làng Lucas cho tôi xem chiếc áo ông từng mặc khi ra khơi. Lớp lót được may từ vật liệu tìm thấy ngay trên đảo.","Lucas khâu một chiếc lá đỏ lên vai áo mới."),
        new Page(32210,3,"Đảo Maple","Tấm vé của Lucas","Lucas để dành cho tôi một vé tàu. Trước khi đi, tôi hứa sẽ giúp người chữa bệnh chuẩn bị túi thuốc cho những người dễ say sóng.","Tấm vé nằm gọn giữa hai trang sổ, cạnh chiếc lá phong."),
        new Page(32211,5,"Chuyến tàu Victoria","Lần cuối nhìn về làng","Tôi muốn nhớ đường về nhà ngay cả khi không có bản đồ. Tôi đi qua những bãi tập, khu rừng và cánh đồng, đánh dấu từng ngã rẽ bằng một nét mực đỏ.","Từ mỏm đá cuối đường, tôi đã thấy tàu của thuyền trưởng Shanks."),
        new Page(32213,17,"Chuyến tàu Victoria","Cô gái mất vé","Một cô gái tên Sugar đang lục tung hành lý bên cầu tàu. Vé của cô đã biến mất. Muốn biết ai vừa lên tàu, chúng tôi phải ghép lời kể của ba người giữ bến.","Sugar tìm thấy vé. Dưới khoang tàu có tiếng va đập rất mạnh."),
        new Page(32214,5,"Chuyến tàu Victoria","Hành khách dưới khoang","Mano, con ốc sên khổng lồ, đã chui vào khoang hàng. Ba người hướng dẫn có ba cách khác nhau để đưa nó ra. Tôi muốn nghe hết trước khi chọn đường của mình.","Con tàu rời bến. Một người lạ nhìn tôi và gọi cái tên Kao."),
        new Page(32216,4,"Chuyến tàu Victoria","Năm con đường","Sugar vẽ năm nhánh đường trên lan can phủ sương. Khi bến Victoria hiện ra, tôi đã chọn được cách mình muốn chiến đấu và người sẽ chỉ dạy tôi.","Helena đón chúng tôi ở bến. Trên tay bà là một cuốn sách trống."),
        new Page(32240,4,"Cuốn sách phiêu lưu","Chiếc lá giữa hai trang","Helena trao tôi Cuốn sách phiêu lưu. Trên trang giấy đầu tiên, chiếc lá từ Đảo Maple để lại một đường gân màu vàng. Nó dài thêm mỗi khi tôi vượt qua thử thách.","Đường gân trên lá rẽ thành sáu nhánh giống hệt Ngã Sáu."),
        new Page(32241,3,"Cuốn sách phiêu lưu","Hẹn nhau dưới gốc cây","Tại Ngã Sáu, Sugar đang cố ôm một thân cây rộng bằng cả căn nhà. Cô nhờ tôi tìm thêm bạn. Một mình cô chẳng thể nào kiểm tra hết từng nhánh rễ.","Chúng tôi tìm thấy những lỗ sâu đục dưới lớp vỏ cây."),
        new Page(32242,5,"Cuốn sách phiêu lưu","Vết thương của cổ thụ","Sâu cây đã đục thủng cả lớp giáp của người giữ rừng. Tôi mang vũ khí và áo giáp đến lò rèn. Sugar ngồi ngoài cửa, kiên nhẫn gỡ từng mảnh vỏ cây.","Bên trong vết thương còn một mầm xanh."),
        new Page(32243,5,"Cuốn sách phiêu lưu","Ba người giữ rừng","Nhà thảo dược ở Sleepywood biết cách cứu cổ thụ. Muốn mang thuốc qua rừng, tôi cần chứng minh với ba người giữ đường rằng mình đủ sức bảo vệ nó.","Con đường vào rừng đã mở. Chúng tôi vẫn còn kịp."),
        new Page(32244,4,"Cuốn sách phiêu lưu","Thuốc cho rễ cây","Sabitrama chỉ cho tôi cách nhận ra bụi Ellivra. Chỉ cần một quả chín là đủ pha dưỡng chất. Sugar đang chờ chúng tôi dưới gốc cổ thụ.","Sáng ra, một chồi non đã xuyên qua lớp thuốc."),
        new Page(32246,5,"Cánh cổng lạ","Thư qua Ngã Sáu","Cánh cổng bên cổ thụ bỗng mở vào một vùng trời khác. Ba lá thư phải đến ba trạm gác trước khi có người vô tình bước qua. Một cậu bé đội mũ đứng chờ bên cổng.","Cơn gió từ cánh cổng hất tung chiếc mũ của Rondo."),
        new Page(32249,4,"Cánh cổng lạ","Quê nhà của Rondo","Rondo giấu đôi tai thú dưới mũ vì sợ bị nhận ra. Cậu đến từ Grandis. Bên kia cánh cổng, chiến tranh đã đẩy những đàn thú độc sát đường sơ tán.","Rondo quyết định ở lại tập luyện để một ngày có thể trở về."),
        new Page(32251,3,"Cánh cổng lạ","Người lạc giữa hai bờ","Kyrin gửi về danh sách những người chưa đến được bến Nautilus. Có một đứa trẻ đi nhầm đường. Tôi cùng Rondo lần theo những dấu chân nhỏ trước khi thủy triều lên.","Đứa trẻ đã về nhà. Nó kể có một người bịt mặt theo sát chúng tôi."),
        new Page(32253,4,"Cánh cổng lạ","Dấu chân trên boong","Người bịt mặt tên Tess. Tôi đuổi kịp anh khi anh đang chặn một con thỏ đeo mặt nạ đen. Một thủy thủ bị thương trên đường đuổi bắt và cần thuốc ngay.","Thủy thủ tỉnh lại và vẽ hình đôi cánh đen lên bàn."),
        new Page(32255,3,"Cánh cổng lạ","Điều Tess giấu kín","Tess chỉ chịu bỏ mặt nạ khi vết thương đã được rửa sạch. Anh kể chuyện gia đình mình và Kyrin, rồi nhờ tôi giữ bí mật cho đến khi anh biết ai đã cử con thỏ đến.","Trong túi áo của kẻ chạy trốn có một tấm thiệp từ Kerning."),
        new Page(32256,3,"Viên đá phong ấn","Lời mời của Olivia","Olivia chờ bên quán nhạc ở Kerning. Cô đang tìm một viên đá trong kho của hội đạo tặc. Cô nhờ tôi tìm Chúa tể Bóng Tối ở nơi ẩn náu của hội.","Olivia chỉ cho tôi lối vào mật thất."),
        new Page(32259,4,"Viên đá phong ấn","Mật thất của hội","Sau hai lớp bẫy lạnh, cánh cửa mật thất hé mở. Tôi thoáng thấy mặt nạ thỏ đen biến mất sau giá sách. Olivia ở ngoài hành lang và không nhìn thấy gì.","Trong két chỉ còn một mảnh giấy ghi lộ trình từ sa mạc Nihal."),
        new Page(32266,3,"Viên đá phong ấn","Đoàn xe từ Nihal","Đoàn xe chở bảo vật bị phục kích trên đường tới Henesys. Chìa khóa các thùng hàng văng khắp nơi. Helena muốn biết chính xác thứ gì đã bị lấy đi.","Mọi thùng hàng đều còn nguyên, trừ chiếc hộp nhỏ nhất."),
        new Page(32267,3,"Viên đá phong ấn","Bản đồ dưới lớp lót","Con thỏ đeo mặt nạ đã để quên một tấm địa đồ. Nét mực chỉ hiện khi soi dưới ánh đèn. Cuối con đường là dấu tròn vừa khít viên đá bị mất.","Tôi nhận ra nơi giao hàng trước khi ngọn đèn tắt."),
        new Page(32268,3,"Viên đá phong ấn","Cuộc bàn giao","Tôi đã tìm lại viên ngọc. Olivia xuất hiện đúng lúc và chìa tay nhận nó để chuyển cho Helena. Nhưng khi tôi về đến nơi, Helena vẫn còn ngồi đợi.","Cửa chưa mở lần nào. Vậy người nhận viên ngọc là ai?"),
        new Page(32270,4,"Viên đá phong ấn","Hai bóng người","Helena nói viên ngọc là Đá Phong Ấn. Giữa lúc tôi lần theo đường rút của kẻ trộm, một người giống hệt Olivia chạy ngang qua, theo sau là chính Olivia.","Gương mặt của một trong hai người tan ra như khói."),
        new Page(32275,3,"Đôi Cánh Đen","Bằng chứng ở Ereve","Olivia khẳng định có kẻ mạo danh mình. Trong băng còn đọng trên đường đi của hắn, tôi tìm được những sợi lông đen. Hội hiệp sĩ Ereve từng gặp dấu vết này.","Nineheart đồng ý mở kho hồ sơ cho chúng tôi."),
        new Page(32277,3,"Đôi Cánh Đen","Hồ sơ biến hình","Nineheart gửi một hồ sơ viết bằng mực ẩn. Muốn đọc được nó, tôi cần hơi nóng từ cánh dơi lửa. Từng nét chữ hiện lên, ghép thành hình đôi cánh.","Kẻ biến hình làm việc cho tổ chức Cánh Đen."),
        new Page(32284,4,"Đôi Cánh Đen","Đường vào mỏ","Tess đã lần đến khu mỏ Edelstein. Chúng tôi cần một chiếc mũ của Cánh Đen để qua gác. Trong lúc chờ, tôi dọn lối thoát qua đường hầm đầy chuột.","Người mang chiếc mũ lại là một liên lạc viên của quân Kháng chiến."),
        new Page(32289,3,"Đôi Cánh Đen","Tín hiệu của Kháng chiến","Ở quảng trường bí mật, bác sĩ của quân Kháng chiến trao tôi mật hiệu. Muốn gặp được người đưa tin tiếp theo, tôi phải vượt qua một đội lính tinh anh canh cửa.","Hai bản hồ sơ khớp nhau. Olivia đã được minh oan."),
        new Page(32292,4,"Đôi Cánh Đen","Kẻ đột nhập thánh địa","Helena báo động từ thánh địa El Nath. Kẻ biến hình đã đến trước chúng tôi. Tôi nhận việc tuần tra và săn đầu lĩnh để giữ đường thông cho đội tiếp viện.","Đằng sau bức tường băng, tôi nghe tiếng người vọng ra."),
        new Page(32294,4,"Đôi Cánh Đen","Lối đi pha lê","Đường hầm dài hơn dự tính. Chúng tôi phải tìm thêm lương thực. Sau vách pha lê, một tên lính thú nhận ngay cả hắn cũng không biết ai đã ra lệnh thu thập những viên đá.","Kẻ biến hình hiện nguyên dạng. Viên đá rơi khỏi tay hắn."),
        new Page(32295,3,"Đền Thời Gian","Vật thất lạc","Viên đá lăn xuống khe tối. Tôi thả dây, dò từng hốc đá rồi kéo nó lên bằng chiếc móc nhỏ. Helena đặt nó cạnh tấm bản đồ cổ của Đền Thời Gian.","Một cánh cửa trên bản đồ đang mở dù không ai chạm vào."),
        new Page(32307,4,"Đền Thời Gian","Cánh cửa Hiện Tại","Hai bóng ma đi qua cánh cửa mà lẽ ra phải đóng kín. Khi chúng biến mất, tôi nhìn thấy một bóng người bị xích trong bóng tối. Tôi đã từng thấy những mắt xích ấy.","Hắc Pháp Sư mở mắt."),
        new Page(32313,3,"Đền Thời Gian","Giọng nói sau màn đêm","Một giọng nói hứa sẽ cho tôi mọi thứ nếu tôi bỏ mặc phong ấn. Tôi từ chối. Viên đá nứt toác. Tôi chỉ kịp mang theo ít nấm thuốc trước khi chạy về báo tin.","Sugar gửi lời cầu cứu. Đảo Maple đang cháy."),
        new Page(32317,3,"Ngày đảo bốc cháy","Nước cho cây phong","Sugar dùng hai bàn tay trần dập lửa trên gốc phong. Tôi chạy đi lấy nước. Mỗi lần quay về, tôi đều thấy cô vẫn đứng chắn trước cái cây nơi chúng tôi gặp nhau.","Ngọn lửa đã tắt. Dưới lớp tro vẫn còn một chiếc lá."),
        new Page(32320,3,"Ngày đảo bốc cháy","Tiếng vọng của các anh hùng","Tess nghĩ những người chế tạo Đá Phong Ấn có thể cứu hòn đảo. Tôi thu lại những tiếng vọng còn sót trong đống đổ nát để hỏi họ cách trả lại sự sống cho cây.","Aran đã nhận được lời nhắn và gửi tới một viên đá từ Victoria."),
        new Page(32332,4,"Ngày đảo bốc cháy","Bí mật của viên đá","Evan mang về câu trả lời từ rồng Afrien. Mỗi viên đá chỉ có thể phục hồi vùng đất đã sinh ra nó. Tôi vượt qua hai đội canh để đem tin này về cho mọi người.","Viên đá của Victoria không thể cứu Đảo Maple."),
        new Page(32337,4,"Ngày đảo bốc cháy","Đèn trên đảo vắng","Mercedes kể rằng vào thời các anh hùng, Đảo Maple còn chưa ra đời. Dân làng thắp đèn để người đi biển nhìn thấy đường về. Tôi gom cánh bướm làm chụp đèn.","Hòn đảo này chưa từng có Đá Phong Ấn của riêng mình."),
        new Page(32342,5,"Chiếc lá cuối cùng","Câu hỏi của Phantom","Phantom hỏi tôi chiến đấu để trả thù hay để bảo vệ ai. Tôi không trả lời ngay. Tôi dành cả ngày cùng đồng đội mở lối, săn thú và đưa người dân về nhà.","Tối ấy, nhìn bến cảng sáng đèn, tôi đã có câu trả lời."),
        new Page(32350,5,"Chiếc lá cuối cùng","Bắt đầu từ một hạt giống","Luminous giải thích cách các anh hùng từng gửi ý nguyện vào đá. Chúng tôi chia nhau mở các thùng tiếp tế. Rondo sửa cầu tàu, Tess dựng nhà, Sugar đem hạt giống lên đồi.","Một chiếc lá đỏ bay khỏi trang sách và dừng trên tay Sugar."),
        new Page(32355,3,"Chiếc lá cuối cùng","Bóng tối trở lại","Bóng của Hắc Pháp Sư phủ kín ngọn đồi. Mọi đòn đánh đều xuyên qua hắn. Từng người một bước ra giữ chiến tuyến, và trên mặt lá bắt đầu hiện lên những đường gân vàng.","Chiếc lá hấp thụ ánh sáng từ từng người đứng cạnh tôi."),
        new Page(32358,4,"Chiếc lá cuối cùng","Đá Phong Ấn của đảo","Tôi đánh bại bóng của Hắc Pháp Sư bên phong ấn. Chiếc lá hóa thành đá. Nữ thần hiện ra, và tôi nhận ra đôi mắt của Sugar. Cô đã ở bên chúng tôi từ chuyến tàu đầu tiên.","Bóng tối tan đi. Đảo Maple hồi sinh và Sugar hẹn gặp lại trên hành trình mới.")
    };

    static Page page(int id) { return id < 0 || id >= BOOK.length ? null : BOOK[id]; }

    /** Applied after loading the canonical templates and before any character can log in. */
    public static void bind(TaskTemplate t) {
        int id = t.getTaskId();
        Page p = page(id);
        if (p == null) return;
        if (p.steps() != t.getSubNames().length || p.steps() != t.getCounts().length)
            throw new IllegalStateException("Maple quest stage mismatch for " + id);
        t.setName(p.title());
        t.setDetail(p.chapter() + " · " + p.story());
        MapleQuest.bind(t);
    }

    static String offer(int id) {
        Page p=page(id);
        return p==null ? "Nhận nhiệm vụ này?" : p.title()+"\n"+p.story()+"\nNhận nhiệm vụ?";
    }

    // Earlier clients bind these same A/B/C/D commands. The answer and the
    // displayed choices now come from a single row so they cannot drift apart.
    private record Question(int answer, String prompt, String... choices) {}
    private static final Question[][] QUIZ = {
        {
            new Question(0,"Bạn vừa đặt chân lên hòn đảo nào?","Đảo Maple","Victoria","Rien","Ereve"),
            new Question(2,"Ai đón bạn ở ngôi làng đầu tiên?","Phantom","Tess","Mai","Mano"),
            new Question(1,"Vật gì mắc trên tóc bạn khi tỉnh dậy?","Một chiếc chìa khóa","Lá phong đỏ","Vỏ ốc","Lông chim"),
            new Question(3,"Bạn đã mở lối ra khỏi bóng tối bằng cách nào?","Bơi qua sông","Đốt lá","Đào hầm","Phá xiềng xích"),
            new Question(3,"Bạn nhìn thấy gì sau mắt xích rạn nứt?","Một viên đá","Một cánh buồm","Con ốc sên","Ánh nắng"),
            new Question(0,"Mai gọi bạn là gì?","Nhà thám hiểm","Thuyền trưởng","Hiệp sĩ","Thợ rèn"),
            new Question(2,"Muốn đọc lại hành trình đã qua, bạn mở mục nào trong Hoạt động?","Săn boss","Phụ bản","Nhật ký","Happy Day")
        },{
            new Question(1,"Ai đánh mất vé ở bến tàu?","Mai","Sugar","Lucas"),
            new Question(0,"Ai tặng bạn tấm vé?","Lucas","Tess","Sugar"),
            new Question(1,"Sugar tìm gì trong hành lý?","Một cây kiếm","Vé tàu","Một cái chuông"),
            new Question(1,"Thứ gì được may trên vai áo?","Mặt trăng","Lá phong đỏ","Cánh chim"),
            new Question(2,"Mai bảo bạn nhặt gì sau trận đánh đầu tiên?","Một lá cờ","Một tấm bản đồ","Mảnh cầu đá")
        },{
            new Question(2,"Ai chỉ huy con tàu rời đảo?","Lucas","Mai","Shanks"),
            new Question(0,"Tàu sẽ đưa bạn đến đâu?","Victoria","Ereve","Rien"),
            new Question(2,"Âm thanh báo tàu tới làng là gì?","Tiếng trống","Tiếng chim","Tiếng còi tàu"),
            new Question(2,"Túi thảo dược được chuẩn bị cho ai?","Thợ rèn","Người giữ đèn","Người say sóng"),
            new Question(1,"Bạn cất vé ở đâu?","Trong giày","Giữa hai trang sổ","Dưới cầu tàu")
        },{
            new Question(0,"Bạn đã đánh dấu đường về bằng màu mực nào?","Đỏ","Đen","Xanh"),
            new Question(1,"Lần đầu tỉnh dậy trên đảo, bạn ở đâu?","Dưới cầu tàu","Trên cây phong","Trong hầm"),
            new Question(2,"Ai hướng dẫn bạn đánh quả cầu đá?","Lucas","Sugar","Mai"),
            new Question(2,"Mai cho bạn ăn gì để hồi sức?","Lông chim","Mảnh giấy","Quả táo"),
            new Question(1,"Khi vượt biển bạn cần mang theo gì để hồi sức?","Khoáng thạch","Thức ăn","Vỏ ốc")
        }
    };
    private static int quiz(int id,int stage) {
        if(id==1 && stage==0)return 0;
        if(id==7)return switch(stage){case 1 -> 1;case 6 -> 2;case 11 -> 3;default -> -1;};
        return -1;
    }
    static boolean correct(int id,int stage,int n,int command) {
        int group=quiz(id,stage);
        return group>=0 && n>=0 && n<QUIZ[group].length && command==CMDMenu.A+QUIZ[group][n].answer();
    }
    static void ask(Char c) {
        if(c.taskMain==null)return;
        int group=quiz(c.taskId,c.taskMain.index);
        if(group<0 || c.nAnswer<0 || c.nAnswer>=QUIZ[group].length)return;
        Question question=QUIZ[group][c.nAnswer];
        c.menus.clear();
        for(int i=0;i<question.choices().length;i++) c.menus.add(new Menu(CMDMenu.A+i,question.choices()[i]));
        c.getService().openUIConfirm(c.getTaskNpcId(), (c.nAnswer+1)+"/"+QUIZ[group].length+" · "+question.prompt());
    }

    static int unlocked(int taskId) {return Math.max(0,Math.min(BOOK.length-1,taskId));}
    static String read(int id,int taskId) {
        Page p=page(id);
        if(p==null || id>unlocked(taskId))return "c1Chưa mở phần này";
        return "c1"+p.title()+"\nc2"+p.chapter()+"    ·    "+(id+1)+" / "+BOOK.length+"\nc0"+p.story()
            +(id<taskId?"\nc2"+p.end():"\nc1Hoàn thành nhiệm vụ để mở đoạn kết.");
    }
}
