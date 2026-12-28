// Anh Chín Chắn (bản 2.1): ông anh nón đen, kính râm, ria mép, miệng ngậm tăm, hay nói đạo lý. Nhân vật hư cấu, không lấy tên hay mặt người thật.
//   Ngoài đường: một chuyện bên đường của Happenings (mã "chin"), mỗi ngày phố gặp nhiều nhất một lần.
//   Góc Phố Live (GocPhoLive.cs): app Góc Phố trên điện thoại, trưa 11h30-13h30 và tối 19h-22h giờ phố, mỗi buổi coi một lần. Đang live thì không đứng ngoài đường.
//   Không cho sức mạnh, không bắt coi đúng giờ: câu nào bỏ lỡ thì buổi sau lại có. Trà đá mỗi buổi nhận một ly, tặng nữa ảnh không lấy tiền.
// Lưu trong Life: "chin_n" số lần gặp ngoài đường, "lv_n" số buổi đã coi hết, "lv_s" buổi coi gần nhất, "lv_hi" Long đã rủ coi, "lv_go" buổi đã báo, "lv_fl" đã theo dõi, "ch:<câu>" số lần nghe, "chd:<câu>" ngày nghe lần đầu.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class ChinChan
    {
        public const string ID = "chin"; public const int CALM = 0, TALK = 1, GRIN = 2, PEEK = 3, TEA = 3000;
        public const int BOTH = 0, ROAD = 1, LIVE = 2;
        public static bool On(Game g) => Market.On(g);
        public static string Name => Lang.T("Anh Chín Chắn");
        public static string Face(int m) => m == TALK ? "chin-noi" : m == GRIN ? "chin-cuoi" : m == PEEK ? "chin-ngo" : "chin";

        public class Cau { public string key, text; public int mat, at; public bool now; public Func<Game, bool> can; public (string who, string text)[] cm; }
        // người coi live: tên trên mạng dùng chung với Góc Phố (KhoePhong.cs), hàng xóm thì tên thật
        const string Bm = "banhmi.khong.ot", Xo = "xoai.muoi.ot", Cf = "caphe.mot.minh", Hoa = "cam.tu.cau", Kh = "khuya.chua.ngu";
        static string Sv => Lang.T("Sinh Viên Năm Cuối");
        static string Tho => Lang.T("Thợ Điện Khu 3");
        static string Nha => Lang.T("Nhà Có Hai Con");
        static (string, string)[] R(string who, string text) => new[] { (who, text) };

        static bool Raining(Game g) => g.weather.Raining;
        static bool Boiled => Kitchen.known.Contains("ga-luoc");

        public static Cau[] All => _All.V;
        // câu nào có "now" thì hợp đúng lúc này (mưa, khuya, hết tiền...), được nói trước
        static readonly Tr<Cau[]> _All = new Tr<Cau[]>(() => new[]
        {
            new Cau { key = "ga", mat = TALK, text = Lang.T("Em cứ thử luộc một con gà lên, không cần chặt. Để nguội rồi xé ra, chấm tí muối tiêu. Ăn xong ra đây kể anh nghe."), can = g => !Boiled || Life.N("ch:ga") == 0, cm = R(Lang.T("Chú Năm"), Lang.T("Đại Ca nhà tui đang ngồi kế bên nghe đó nghen.")) },
            new Cau { key = "ga2", mat = CALM, at = ROAD, now = true, text = Lang.T("Con gà anh bảo hôm nọ, em luộc chưa? Chưa à. Thôi không sao, con gà nó cũng không vội."), can = g => !Boiled && Life.N("chd:ga") > 0 && Life.N("chd:ga") < g.day },
            new Cau { key = "rau", mat = TALK, text = Lang.T("Mình ăn cơm thì cũng phải cho thằng em mình tí rau tí bún chứ. Đấy, sống nó chỉ có thế thôi em ạ."), cm = R("Long", Lang.T("câu này của em mà anh")) },
            new Cau { key = "chan", mat = CALM, text = Lang.T("Mình đắp cái chăn thì phải cho em mình đắp cái chiếu. Nó mà rét, nó kêu cả đêm, mình có ngủ được đâu."), cm = R(Kh, Lang.T("sao không cho nó cái chăn luôn anh")) },
            new Cau { key = "chao", mat = TALK, text = Lang.T("Mình ăn bát cơm, cho em mình ăn bát cháo. Còn ai rửa bát thì hai thằng oẳn tù tì."), cm = R(Nha, Lang.T("hai đứa nhà mình oẳn tù tì từ trưa tới giờ")) },
            new Cau { key = "tinhcam", mat = CALM, text = Lang.T("Anh sống bằng tình cảm. Tiền thì anh cũng thích, mà nó không thích anh."), cm = R(Sv, Lang.T("nó cũng không thích em anh ơi")) },
            new Cau { key = "tam", mat = PEEK, text = Lang.T("Túi anh chả có nghìn nào. Nhưng ra đường anh vẫn ngậm cái tăm, cho người ta tưởng mình vừa ăn phở."), cm = R(Bm, Lang.T("vậy cây tăm ở đâu ra vậy anh")) },
            new Cau { key = "mam", mat = GRIN, text = Lang.T("Mâm cơm nhỏ, hạnh phúc to. Mâm nhà anh bé lắm, để được mỗi đĩa rau với bát mắm, thế mà vui."), cm = R(Cf, Lang.T("vậy con gà trước mặt anh là của ai")) },
            new Cau { key = "anh", mat = PEEK, text = Lang.T("Làm anh phải đáng nên anh. Hôm qua thằng em anh nó mời phở, anh ngại quá, anh ăn có hai bát."), cm = R("Duy", Lang.T("em là thằng em đó nè, cuối tháng rồi anh ơi")) },
            new Cau { key = "amtham", mat = CALM, text = Lang.T("Anh sợ nhất những người âm thầm. Như con mèo kia kìa, nó nhìn anh từ sáng."), cm = R(Kh, Lang.T("em cũng đang âm thầm coi nè")) },
            new Cau { key = "den", mat = TALK, text = Lang.T("Em cứ đến nhà anh tự nhiên, anh tiếp. Nhà anh cuối ngõ, cửa lúc nào cũng mở, tại cái khóa nó hỏng."), cm = R(Tho, Lang.T("nhắn địa chỉ đi anh, em qua sửa khóa cho")) },
            new Cau { key = "phut", mat = TALK, text = Lang.T("Bát phở anh xử lý chưa đầy nửa phút. Nhưng đi xe thì em cứ từ từ, phở nó có chạy mất đâu."), cm = R(Lang.T("Dì Nga"), Lang.T("Ăn từ từ thôi, nghẹn đó con.")) },
            new Cau { key = "vo", mat = GRIN, text = Lang.T("Ngày xưa anh bảo vợ anh, chỉ cần một bộ quần áo, anh cõng em đi hết. Cô ấy bảo thôi, đi xe buýt cho nhanh."), cm = R(Hoa, Lang.T("chị nhà tỉnh quá")) },
            new Cau { key = "kinh", mat = PEEK, now = true, text = Lang.T("Tối rồi sao anh còn đeo kính râm à? Bỏ ra thì hàng xóm họ không nhận ra anh."), can = g => g.Hour >= 19 || g.Hour < 5, cm = R(Lang.T("Tít"), Lang.T("em nhận ra mà anh")) },

            // chỉ nói ngoài đường
            new Cau { key = "trada", mat = CALM, at = ROAD, text = Lang.T("Cốc trà đá này hết bao tiền, anh trả. Ba nghìn thì anh trả được.") },
            new Cau { key = "chong", mat = PEEK, at = ROAD, text = Lang.T("Em ơi, cái chuyện đó... Cái chân chống xe em chưa gạt kìa.") },
            new Cau { key = "long", mat = PEEK, at = ROAD, text = Lang.T("Thằng Long ngày nào cũng ra đây nghe anh nói. Về xóm nó bảo là nó nghĩ ra đấy."), can = g => Life.N("gs:long") > 0 },
            new Cau { key = "nghe", mat = CALM, at = ROAD, text = Lang.T("Ai cũng hỏi anh làm nghề gì mà đứng đây cả ngày. Thì anh làm nghề đứng đây.") },
            new Cau { key = "ru", mat = GRIN, at = ROAD, text = Lang.T("Bảy giờ tối anh live đấy, em vào cho đông. Hôm qua được mười một người, ba người là máy của anh."), can = g => g.Hour < 19 },
            new Cau { key = "mua", mat = CALM, at = ROAD, now = true, text = Lang.T("Mưa thế này em tấp vào đâu ngồi tí đi. Đơn thì mai lại có, chứ ốm ra đấy thì ai nấu cháo cho."), can = Raining },
            new Cau { key = "khuya", mat = CALM, at = ROAD, now = true, text = Lang.T("Khuya rồi, về ngủ đi em. Anh cũng về đây. Đứng làm người từng trải cả ngày, mỏi chân lắm."), can = g => g.Hour >= 22 },
            new Cau { key = "nang", mat = CALM, at = ROAD, now = true, text = Lang.T("Nắng thế này em nhớ uống nước vào. Anh đứng trong bóng râm từ sáng mà còn khát đây."), can = g => g.Hour >= 10 && g.Hour < 15 && !Raining(g) },
            new Cau { key = "het", mat = CALM, at = ROAD, now = true, text = Lang.T("Hết tiền à em? Không sao. Anh cũng thế, mà có ai biết đâu."), can = g => g.money < 60000 },
            new Cau { key = "meo", mat = GRIN, at = ROAD, text = Lang.T("Nghe bảo em nuôi mèo à? Thế là có người chờ cơm rồi đấy. Sướng nhé."), can = g => Cats.Adopted > 0 },
            new Cau { key = "quen", mat = PEEK, at = ROAD, text = Lang.T("Dạo này cứ gặp em suốt. Hay là em thích nghe anh nói thật? Đừng bảo ai nhé, anh ngại."), can = g => Life.N("chin_n") >= 5 },

            // chỉ nói trên live
            new Cau { key = "ban", mat = TALK, at = LIVE, text = Lang.T("Bạn bè ấy mà, lúc mình có tiền thì nó gọi. Lúc mình hết tiền thì nó cũng gọi, nó hỏi bao giờ trả."), cm = R(Sv, Lang.T("anh trả em chưa")) },
            new Cau { key = "day", mat = CALM, at = LIVE, text = Lang.T("Người thành công họ dậy từ năm giờ sáng. Anh cũng dậy năm giờ, xong anh ngủ tiếp."), cm = R(Lang.T("Chú Năm"), Lang.T("Năm giờ là Đại Ca nhà tui gáy đó.")) },
            new Cau { key = "ngheo", mat = TALK, at = LIVE, text = Lang.T("Nghèo không có tội. Nhưng mà nghèo thì nó hơi mệt."), cm = R(Bm, Lang.T("câu này em in ra dán tường")) },
            new Cau { key = "nga", mat = CALM, at = LIVE, text = Lang.T("Ngã ở đâu thì đứng dậy ở đó. Trừ khi ngã giữa đường, thì phải chạy vào lề đã."), cm = R("Long", Lang.T("hồi sáng em té thiệt nè")) },
            new Cau { key = "sai", mat = PEEK, at = LIVE, text = Lang.T("Cãi nhau với vợ thì mình phải nhận sai trước. Nhận xong rồi mới hỏi xem mình sai cái gì."), cm = R(Nha, Lang.T("chồng mình coi khúc này ba lần rồi")) },
            new Cau { key = "ship", mat = GRIN, at = LIVE, text = Lang.T("Anh nể mấy em chạy giao hàng. Khách hỏi tới đâu rồi, bảo sắp tới, mà vẫn đang đội mũ ở nhà."), cm = R("Long", Lang.T("ai nói anh biết vậy")) },
            new Cau { key = "met", mat = CALM, at = LIVE, text = Lang.T("Mệt thì nghỉ. Nghỉ mà vẫn mệt thì ăn cơm. Ăn rồi mà vẫn mệt thì đi rửa bát, cho nó có lý do."), cm = R("My", Lang.T("phòng em bốn đứa đều đang mệt")) },
            new Cau { key = "dong", mat = GRIN, at = LIVE, text = Lang.T("Có em hỏi bí quyết live đông người. Anh bảo cứ live đi, lúc nào đông thì đông."), cm = R("Duy", Lang.T("em live đàn có hai người coi, một người là anh")) },
            new Cau { key = "tute", mat = CALM, at = LIVE, text = Lang.T("Các em cứ sống tử tế vào. Chả ai trả tiền đâu, nhưng mà ra đường người ta chào mình."), cm = R(Lang.T("Dì Nga"), Lang.T("Câu này được nè.")) },
            new Cau { key = "goi", mat = PEEK, at = LIVE, text = Lang.T("Đang live thì đừng ai gọi cho anh. À mà cũng chả ai gọi. Thôi, cứ gọi đi."), cm = R(Cf, Lang.T("số mấy anh ơi")) },
            // 27 câu của tác giả game soạn (27/12), giữ nguyên chữ. Câu nào nhắc mâm cơm hay người đang coi thì chỉ nói trên live
            // đời sống, nếp sinh hoạt
            new Cau { key = "sieng", mat = TALK, text = Lang.T("Ở xã hội này chỉ có làm, chịu khó, cần cù thì bù... siêng năng. Còn không làm gì cả thì cũng đỡ tốn nước rửa bát."), cm = R(Nha, Lang.T("nhà mình tháng này đỡ được nửa chai rồi anh")) },
            new Cau { key = "trua", mat = GRIN, text = Lang.T("Ngủ quá giờ trưa thì anh chưa thấy ai giàu, nhưng mà chắc chắn là bỏ lỡ mất bữa sáng rồi đấy em."), cm = R(Kh, Lang.T("em mới dậy nè, ăn trưa coi như ăn sáng luôn")) },
            new Cau { key = "muoi", mat = CALM, text = Lang.T("Đời nó buồn cười lắm, lúc có tiền thì chẳng biết ăn gì, đến lúc trong túi còn mỗi tờ mười nghìn thì nhìn món gì cũng thấy ngon."), cm = R(Sv, Lang.T("em đang cầm đúng tờ mười ngàn nè anh")) },
            new Cau { key = "nuocdung", mat = PEEK, text = Lang.T("Có những hôm anh đi ăn phở, hết thịt hết bánh rồi mà vẫn ngồi hút nốt nước dùng. Người ngoài nhìn vào cứ tưởng anh kỹ tính, chứ thực ra anh tiếc tiền."), cm = R(Cf, Lang.T("em cũng vậy, mà ai hỏi em nói tại nước ngon")) },
            new Cau { key = "nhac", mat = CALM, text = Lang.T("Dậy sớm để thành công thì anh chưa kiểm chứng được, nhưng dậy sớm để nghe hàng xóm mở nhạc tập thể dục thì ngày nào cũng đúng giờ."), cm = R(Lang.T("Ông Sáu"), Lang.T("Nhạc ông mở đó con. Mai ông vặn nhỏ lại nghen.")) },
            // tình anh em, sòng phẳng
            new Cau { key = "matnhau", mat = TALK, text = Lang.T("Bạn bè chơi với nhau lúc khó khăn mới biết mặt nhau. Chứ lúc bình thường thì cứ gọi nhau đi ăn là có mặt đủ cả."), cm = R("Long", Lang.T("ai rủ ăn vậy anh, em có mặt")) },
            new Cau { key = "vay", mat = PEEK, text = Lang.T("Nói thật với em, vay tiền không đáng sợ. Đáng sợ là lúc người ta hỏi lại thì mình lại bảo 'mày nhắn tin cho tao làm gì thế'."), cm = R(Xo, Lang.T("em mới nhắn y chang câu đó hồi sáng")) },
            new Cau { key = "ghe", mat = TALK, text = Lang.T("Mình mời nó cốc trà đá thì ít ra nó cũng phải trả lại mình cái... ghế nhựa mà ngồi. Sống ở đời nó phải có trước có sau."), cm = R(Lang.T("Cô Út"), Lang.T("Ghế của quán người ta, ngồi xong nhớ trả nghen.")) },
            new Cau { key = "noicom", mat = TALK, text = Lang.T("Anh em bốn bể là nhà, nhưng cái nồi cơm điện thì ai ăn người đấy cắm, đừng có để nguyên cái lòng nồi khô khốc cho nhau."), cm = R("My", Lang.T("để em chụp câu này gửi vô nhóm phòng em")) },
            new Cau { key = "lau", mat = GRIN, text = Lang.T("Anh em chơi với nhau, có nồi lẩu thì tìm đến, lúc rửa bát thì vội đi vệ sinh. Đấy, sống nó cũng tinh tế thế thôi."), cm = R("Duy", Lang.T("bữa đó em đau bụng thiệt mà anh")) },
            new Cau { key = "mai", mat = PEEK, text = Lang.T("Đứa nào vay tiền mà bảo 'để mai tao trả', em đừng hỏi ngày mai là thứ mấy. Hỏi xong mất bạn đấy."), cm = R(Bm, Lang.T("mai thứ mấy vậy mọi người")) },
            new Cau { key = "tro", mat = CALM, text = Lang.T("Anh em bốn bể là nhà, nhưng tiền trọ cuối tháng thì vẫn phải chia đều, không anh em nào đóng hộ được đâu em."), cm = R(Lang.T("Dì Nga"), Lang.T("Nhắc mới nhớ, dãy sau còn hai phòng chưa đóng nghen.")) },
            new Cau { key = "sac", mat = TALK, text = Lang.T("Mình cho nó mượn cái sạc, thì nó phải trả lại đúng cái củ sạc zin. Đời nó sòng phẳng từng cái dây cáp một."), cm = R(Tho, Lang.T("đưa em coi, zin hay dỏm em cầm lên là biết")) },
            // gà luộc, ăn uống, mạng xã hội
            new Cau { key = "diaga", mat = CALM, at = LIVE, text = Lang.T("Em cứ nhìn đĩa gà này xem, chặt ra thì nó mất nguyên vẹn, mà để nguyên con thì khó ăn. Cuộc đời cũng thế, cái gì muốn tròn trịa thì đều phải tự xé lẻ ra mà gặm."), cm = R(Hoa, Lang.T("nói vậy chứ anh gặm miếng nào chưa")) },
            new Cau { key = "muoichin", mat = PEEK, at = LIVE, text = Lang.T("Mười chín người đang coi mà chẳng thấy ai nói gì. Thôi thì im lặng là vàng, anh cứ ăn cho chắc bụng đã."), cm = R(Lang.T("Tít"), Lang.T("tại tụi em đang nghe mà anh")) },
            new Cau { key = "thoc", mat = TALK, text = Lang.T("Lên mạng nghe người ta nói đạo lý thì nhiều, chứ hỏi vay năm chục nghìn để nạp điện thoại thì im như thóc."), cm = R(Kh, Lang.T("mạng nhà em tự nhiên yếu quá anh ơi")) },
            new Cau { key = "can", mat = GRIN, text = Lang.T("Đừng có nghe lời khuyên giảm cân trên mạng. Em cứ ăn no đi, người nặng một tí đi ra đường gió to nó đỡ thổi bay."), cm = R(Lang.T("Dì Nga"), Lang.T("Đứa nào ốm quá thì qua đây dì xới thêm cho chén nữa.")) },
            // đúng nhận sai cãi, tự tin thái quá
            new Cau { key = "dungsai", mat = PEEK, at = LIVE, text = Lang.T("Mấy đứa đang coi live nay trông mặt hơi đói đấy. Đúng nhận, sai cãi."), cm = new[] { (Sv, Lang.T("dạ em nhận")), ("My", Lang.T("phòng em nhận hết bốn đứa")) } },
            new Cau { key = "hu", mat = TALK, at = LIVE, text = Lang.T("Anh nói thật, anh chiều các em quá rồi đấy. Tối nào cũng lên live đúng giờ thế này, các em không thương anh thì thôi chứ đừng có mà hư."), can = g => Window(g) == 2, cm = R(Cf, Lang.T("hôm qua trễ ba phút nha anh")) },
            new Cau { key = "bamuoi", mat = PEEK, at = LIVE, text = Lang.T("Tôi năm nay hơn ba mươi tuổi rồi mà chưa thấy cái trường hợp nào ngồi coi người ta ăn cơm từ đầu đến cuối không sót phút nào như này."), cm = R(Xo, Lang.T("tại nhà em hết cơm nên em coi đỡ")) },
            new Cau { key = "canh", mat = GRIN, text = Lang.T("Hôm nay có tí tiền trong túi, đi đường quyền múc canh nó cũng mạnh tay hơn hẳn."), cm = R(Nha, Lang.T("mạnh tay quá là lau bàn đó anh, nhà mình bị rồi")) },
            // nhà bao việc, lười giải thích
            new Cau { key = "baoviec", mat = CALM, at = LIVE, text = Lang.T("Hỏi anh sao không đi chơi? Nhà bao việc. Đĩa gà này còn chưa ăn hết, lấy đâu ra thời gian mà ra đường."), cm = R("Long", Lang.T("ủa vậy hồi sáng ai đứng đầu đường ta")) },
            new Cau { key = "giaithich", mat = PEEK, text = Lang.T("Đời anh không cần giải thích nhiều. Ai hiểu thì hiểu, không hiểu thì... mai vào live anh giải thích tiếp."), cm = R(Bm, Lang.T("em coi ba bữa rồi chưa hiểu gì hết mà vẫn coi")) },
            new Cau { key = "truocsau", mat = GRIN, at = LIVE, text = Lang.T("Anh em mình sống với nhau nó phải có trước có sau. Nồi cơm này anh ăn trước, còn cái nồi thì em rửa sau."), cm = R("Duy", Lang.T("vậy bữa sau em ăn trước nha anh")) },
            // siêu to khổng lồ, nhân tình thế thái
            new Cau { key = "chaolong", mat = GRIN, text = Lang.T("Nói không phải khoe chứ cái chảo lòng xào dưa hôm qua anh làm nó phải gọi là siêu to khổng lồ, ăn từ trưa qua tới sáng nay vẫn chưa hết."), cm = R(Lang.T("Chú Năm"), Lang.T("Còn dư thì đem qua đây, tui với Đại Ca phụ cho.")) },
            new Cau { key = "no", mat = TALK, text = Lang.T("Đi lên từ hai bàn tay trắng, và hiện tại anh đã gây dựng được... một khoản nợ vừa phải, đủ để có động lực đi làm mỗi ngày."), cm = R(Sv, Lang.T("em thì dư động lực luôn rồi anh ơi")) },
            new Cau { key = "tiennhieu", mat = CALM, text = Lang.T("Người ta hay hỏi anh tiền nhiều để làm gì. Anh cũng đang định hỏi câu đấy, cơ mà chưa có đủ tiền để hỏi."), cm = R(Hoa, Lang.T("em góp năm ngàn cho anh hỏi nè")) },
            new Cau { key = "het2", mat = CALM, now = true, text = Lang.T("Anh nói hết rồi đấy. Giờ tới lượt em kể anh nghe, hôm nay em thế nào?"), can = g => { foreach (var c in All) if (c.key != "het2" && Life.N("ch:" + c.key) == 0) return false; return true; } },
        });

        public static int Total => All.Length;
        public static int HeardN { get { int n = 0; foreach (var c in All) if (Life.N("ch:" + c.key) > 0) n++; return n; } }
        /// <summary>những câu đã nghe, câu mới nằm trên</summary>
        public static List<Cau> Book { get { var l = new List<Cau>(); foreach (var c in All) if (Life.N("ch:" + c.key) > 0) l.Add(c); l.Sort((a, b) => Life.N("chd:" + b.key) - Life.N("chd:" + a.key)); return l; } }
        public static void Hear(Game g, Cau c) { if (c.key == null) return; if (Life.Add("ch:" + c.key) == 1) Life.Set("chd:" + c.key, Mathf.Max(1, g.day)); Life.Mark("chn:" + c.key); }

        /// <summary>câu kế tiếp: câu hợp lúc này trước (mỗi ngày một lần), rồi tới câu ít nghe nhất</summary>
        public static Cau Next(Game g, int where, ICollection<string> told)
        {
            Cau best = null; float bs = 1e9f;
            foreach (var c in All)
            {
                if (c.at != BOTH && c.at != where || told.Contains(c.key) || c.can != null && !c.can(g)) continue;
                float s = Life.N("ch:" + c.key) * 10 - (c.now && !Life.Today("chn:" + c.key) ? 60 : 0) + Random.value * 8; if (s < bs) { bs = s; best = c; }
            }
            return best;
        }

        // ---------- giờ live ----------
        /// <summary>1: buổi trưa, 2: buổi tối, 0: không phải giờ live</summary>
        public static int Window(Game g) { float h = g.Hour; return h >= 11.5f && h < 13.5f ? 1 : h >= 19 && h < 22 ? 2 : 0; }
        public static int Slot(Game g) => g.day * 2 + Window(g) - 1;
        public static bool LiveNow(Game g) => On(g) && g.day >= 2 && Window(g) > 0 && Life.N("lv_s", -1) != Slot(g);
        /// <summary>ngoài giờ live thì đứng lề đường</summary>
        public static bool Outside(Game g) => On(g) && Window(g) == 0;

        /// <summary>gọi chừng mỗi giây (Market.Step): tới giờ live thì nhắn vô máy một dòng, không bật lên màn hình. Lần đầu Long rủ coi</summary>
        public static void Tick(Game g)
        {
            if (!LiveNow(g) || Life.N("lv_go", -1) == Slot(g)) return; Life.Set("lv_go", Slot(g));
            if (Life.N("lv_hi") == 0 && Life.N("lv_n") == 0) { Life.Set("lv_hi", 1); g.ui.Notify(Lang.T("Ông mở máy vô Góc Phố coi ông Chín Chắn live đi. Tui coi mà cười đau bụng."), "Long"); }
            else PhoneUI.Notify(Lang.T("Anh đang live trên Góc Phố nhé. Em nào rảnh thì vào nghe anh nói tí."), Name);
        }

        // ---------- gặp ngoài đường ----------
        static readonly List<string> told = new List<string>(); static int turn; static bool tea;
        static readonly Tr<string[]> _Tea = new Tr<string[]>(() => new[]
        {
            Lang.T("Đấy, thế mới là anh em chứ. Cốc này anh nhớ. Hôm nào em khát cứ ra đây, mình lại uống, em lại trả."),
            Lang.T("Anh có khát đâu. Nhưng em đã mời thì anh phải uống, người ta gọi là nể nhau."),
            Lang.T("Mát quá. Uống xong tự dưng anh nghĩ ra một câu hay lắm. Mai anh nói, giờ anh đang bận uống."),
        });
        public static string Shout(Game g)
        {
            if (Raining(g)) return Lang.T("Mưa đấy em, vào đây!");
            int k = Random.Range(0, 3); return k == 0 ? Lang.T("Em ơi, lại đây anh bảo!") : k == 1 ? Lang.T("Đi đâu mà vội thế em?") : Lang.T("Này, nghe anh câu này đã!");
        }
        public static void Meet(Game g)
        {
            told.Clear(); turn = 0; tea = false; int n = Life.Add("chin_n"); Life.Soul(g, 1);
            if (n > 1) { Tell(g, Next(g, ROAD, told)); return; }
            Tell(g, Life.N("lv_n") > 0 ? new Cau { mat = GRIN, text = Lang.T("Ơ, em hay vào xem live của anh đúng không? Ngoài đời anh thấp hơn một tí, ai gặp cũng bảo thế.") }
                : new Cau { mat = TALK, text = Lang.T("Em giao hàng à? Đứng lại đây anh bảo tí. Anh tên Chín, trong xóm gọi anh là Chín Chắn. Anh chả bán gì đâu, anh nói mấy câu cho em nghe thôi.") });
        }
        static void Tell(Game g, Cau c)
        {
            if (c.key != null) { Hear(g, c); told.Add(c.key); }
            var ch = new List<(string, Action)>();
            if (Boiled && Life.N("ch:ga") > 0 && Life.N("chin_ga") == 0) ch.Add((Lang.T("Khoe con gà mới luộc"), () => { Life.Set("chin_ga", 1); Life.Soul(g, 3); Needs.Buff("vui"); Sfx.Play("win", .6f); Say(g, GRIN, Lang.T("Em luộc thật à? Không chặt chứ? Câu này anh nói cả nghìn lần rồi, em là người đầu tiên luộc thật.")); }));
            ch.Add((Lang.T("Nghe thêm câu nữa"), () =>
            {
                var x = ++turn < 3 ? Next(g, ROAD, told) : null;
                if (x != null) Tell(g, x); else Say(g, PEEK, Lang.T("Thôi, nói ít thôi, đau đầu lắm. Không, anh đang bảo anh đấy. Đi giao hàng đi em."));
            }));
            if (!tea && g.money >= TEA) ch.Add((Lang.T("Mời ảnh ly trà đá (3k)"), () => { if (!Life.Spend(g, TEA)) return; tea = true; Life.Add("chin_tra"); Sfx.Play("pick"); Say(g, GRIN, _Tea.V[(Life.N("chin_tra") - 1) % 3]); }));
            ch.Add((Lang.T("Dạ, em đi giao tiếp"), null));
            Life.Ask(g, Name, Face(c.mat), new[] { (Name, c.text) }, ch.ToArray());
        }
        static void Say(Game g, int mat, string text) => Life.Say(g, Name, Face(mat), Name, text);

        // ---------- chữ trên live ----------
        public static readonly Tr<string[]> Hi = new Tr<string[]>(() => new[]
        {
            Lang.T("A lô, một hai ba. Nghe rõ không các em? Anh là Chín, trong xóm gọi là Chín Chắn. Anh lên đây nói chuyện thôi, anh chả bán gì."),
            Lang.T("Chào các em. Hôm nay đông thế, anh hồi hộp quá."),
            Lang.T("Các em ăn cơm chưa? Ai chưa ăn thì cứ ăn đi, vừa ăn vừa nghe anh nói cũng được."),
            Lang.T("Hôm nay mạng khỏe lắm các em ạ. Mạng nhà hàng xóm."),
            Lang.T("Rồi, hôm nay anh chia sẻ mấy câu. Em nào thấy hay thì thả tim, thấy không hay thì cũng thả cho anh vui."),
        });
        public static string Again => Lang.T("Em nào mới vào đấy? Vào đi em. Anh vừa nói tới đâu rồi nhỉ.");
        // câu thứ hai: đang nói thì máy hết pin, màn hình tắt ngang
        public static readonly Tr<string[]> Bye = new Tr<string[]>(() => new[]
        {
            Lang.T("Thôi, nói ít thôi, đau đầu lắm. Không, anh đang bảo anh đấy. Anh nghỉ đây, mai anh lại lên."),
            Lang.T("Điện thoại anh còn hai phần trăm pin. Trước khi tắt, câu quan trọng nhất đời anh muốn nói với các em là..."),
            Lang.T("Vợ anh gọi ăn cơm rồi. Đạo lý thì để mai, cơm phải ăn lúc nóng."),
        });
        public static readonly Tr<string[]> Tea3 = new Tr<string[]>(() => new[]
        {
            Lang.T("Có em tặng anh cốc trà đá. Đấy, thế mới là anh em chứ. Anh uống luôn đây."),
            Lang.T("Trà đá à? Anh cảm ơn em. Nhớ để tiền mà ăn cơm, tặng một cốc là anh vui cả buổi rồi."),
            Lang.T("Ba nghìn cũng là tiền em chạy ngoài nắng mới có. Cốc này anh uống anh quý lắm."),
        });
        public static string Enough => Lang.T("Một cốc là đủ rồi em ạ. Uống nữa là anh đi vệ sinh suốt, ai ngồi đây mà nói.");
        public static string Thanks => Lang.T("Có em vừa theo dõi anh đấy. Đếm đi đếm lại, thế là được mười hai người.");
        public static string Tim => Lang.T("Tim đâu mà nhiều thế. Anh cảm ơn, mà anh chưa biết cái này đổi ra gạo kiểu gì.");

        public class Hoi { public string ask, say; public int mat; public Func<Game, bool> can; }
        public static readonly Tr<Hoi[]> Asks = new Tr<Hoi[]>(() => new[]
        {
            new Hoi { ask = Lang.T("Chào anh Chín, em chạy Giao Lẹ nè."), mat = TALK, say = Lang.T("À, em giao hàng. Đang chạy xe thì tắt live đi em. Đỗ lại rồi hẵng xem, anh không đi đâu cả.") },
            new Hoi { ask = Lang.T("Anh ăn cơm chưa?"), mat = GRIN, say = Lang.T("Anh ăn rồi. Mà em hỏi thế là anh lại thấy đói.") },
            new Hoi { ask = Lang.T("Kiếng anh mua ở đâu vậy?"), mat = PEEK, say = Lang.T("Kính này anh mua ngoài vỉa hè, ba mươi nghìn. Đeo vào ai cũng tưởng anh đang nghĩ chuyện lớn.") },
            new Hoi { ask = Lang.T("Anh hát một bài đi!"), mat = GRIN, say = Lang.T("Anh mà hát thì hàng xóm gọi trật tự phường. Thôi để anh nói một câu cho lành.") },
            new Hoi { ask = Lang.T("Luộc gà bao lâu hả anh?"), mat = CALM, say = Lang.T("Nước sôi lăn tăn hai mươi phút, tắt bếp, ngâm thêm mười lăm phút nữa. Cái này anh nói thật đấy, không đùa.") },
            new Hoi { ask = Lang.T("Cho em xin vía giàu với."), mat = PEEK, say = Lang.T("Vía giàu thì anh không có. Anh có vía no, em lấy không?") },
            new Hoi { ask = Lang.T("Chị nhà đâu rồi anh?"), mat = GRIN, say = Lang.T("Vợ anh đang cầm điện thoại quay anh đây này. Em ơi, chào mọi người đi. Đấy, cô ấy không chào.") },
            new Hoi { ask = Lang.T("Sao anh không bỏ nón ra?"), mat = PEEK, say = Lang.T("Bỏ nón ra thì em thấy tóc anh. Thôi, mình giữ cho nhau tí bí mật.") },
            new Hoi { ask = Lang.T("Buồn quá thì làm sao hả anh?"), mat = CALM, say = Lang.T("Buồn thì cứ buồn một tí, không sao. Xong rồi đi ăn cái gì nóng nóng vào. Bụng ấm là đỡ được một nửa.") },
            new Hoi { ask = Lang.T("Anh Chín làm nghề gì vậy?"), mat = TALK, say = Lang.T("Anh làm nghề nói. Lương thì chưa có, nhưng mà đều, ngày nào cũng đi làm.") },
            new Hoi { ask = Lang.T("Mai anh live nữa không?"), mat = GRIN, say = Lang.T("Mai anh lại lên. Có một người xem anh cũng lên. Mà em đang xem rồi, thế là đủ người.") },
            new Hoi { ask = Lang.T("Làm sao chín chắn được như anh?"), mat = PEEK, say = Lang.T("Dễ lắm. Nói chậm lại, gật đầu nhiều vào, rồi đeo cái kính. Còn lại thì anh cũng đang học.") },
            new Hoi { ask = Lang.T("Con mèo nhà em cũng đang coi anh."), mat = GRIN, can = g => Cats.Adopted > 0, say = Lang.T("Thế à? Bảo nó là anh chào nó nhé. Nó có nói gì không?") },
            new Hoi { ask = Lang.T("Em hết tiền rồi anh ơi."), mat = CALM, can = g => g.money < 60000, say = Lang.T("Thế là em giàu hơn anh rồi, anh hết từ đầu tháng. Nấu gói mì đi, thả quả trứng vào, mai tính.") },
            new Hoi { ask = Lang.T("Em luộc gà rồi nè anh!"), mat = GRIN, can = g => Boiled, say = Lang.T("Đấy, các em thấy chưa. Có người luộc rồi đấy. Mà em có để nguội không đấy?") },
        });

        // bình luận chung, chạy suốt buổi. who = null: lấy đại một tên trên mạng
        public static readonly Tr<(string who, string text)[]> Chat = new Tr<(string, string)[]>(() => new (string, string)[]
        {
            (null, Lang.T("chào anh Chín")), (null, Lang.T("anh ơi chào em cái")), (null, Lang.T("mới vô, có gì chưa mọi người")), (null, Lang.T("kính đẹp dữ")), (null, Lang.T("nghe mà thấm")),
            (null, Lang.T("thấm thì thấm mà đói quá")), (null, Lang.T("ai giao cơm giùm em với")), (null, Lang.T("má em hỏi coi ai vậy")), (null, Lang.T("nói nữa đi anh")), (null, Lang.T("đang rửa chén mà cũng mở nghe")),
            (null, Lang.T("mạng lag, anh đứng hình ngay lúc há miệng luôn")), (null, Lang.T("coi live mà quên nồi cơm")), (null, Lang.T("cho em xin cái nón")), (null, Lang.T("câu hồi nãy là gì vậy mọi người")),
            (null, Lang.T("em coi từ hồi có ba người")), (null, Lang.T("ba em ngồi kế bên gật đầu nãy giờ")), (null, Lang.T("con gà nhìn ngon quá anh")), (null, Lang.T("áo mới hả anh")), (null, Lang.T("áo này hôm qua mà")),
            (null, Lang.T("đang chạy đơn cũng ráng tấp lề nghe nè")), (null, Lang.T("nghe xong em đi ngủ được rồi")), (null, Lang.T("ngậm tăm chi vậy anh")), (null, Lang.T("rồi khi nào ăn con gà vậy anh")),
            ("Long", Lang.T("điểm danh")), ("Long", Lang.T("anh Chín nói đúng quá")), (Lang.T("Tít"), Lang.T("anh Chín ơi em làm bài tập xong rồi")), ("My", Lang.T("cả phòng em đang coi chung một máy nè anh")), ("Duy", Lang.T("anh cần nhạc nền không em đàn cho")), (Lang.T("Dì Nga"), Lang.T("Ăn cơm chưa mà ngồi nói hoài vậy con.")),
        });
        static string[] Net => new[] { Bm, Xo, Cf, Hoa, Kh, Sv, Tho, Nha };
        public static string Someone => Net[Random.Range(0, Net.Length)];
    }
}
