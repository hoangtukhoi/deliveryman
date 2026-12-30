// Bản 2.0 (PLAN_2.0.md mục A): khách ghé phòng trọ. Mở game sau vài tiếng hay đi giao về thì có khi đã có người ngồi chờ trong phòng.
//   Luật: vắng dưới 2 tiếng thì thôi, 2-5 tiếng có thể một người, từ 5 tiếng một hoặc hai người, không dồn nhiều hơn dù vắng bao lâu.
//   Khách không đòi gì, không giận, không có hạn. Mời ly nước hay mời ăn món nhà nấu thì nghe thêm chuyện; ghé tới lần thứ ba thì tặng một món kỷ niệm để trưng.
//   Ai ghé cũng ghi vào Sổ khách ghé (điện thoại > Album). Phòng có món hợp ý thì người đó hay ghé hơn.
// Lưu trong Life: "gs:<mã>" số lần ghé, "gd:<mã>" ngày thật ghé đầu tiên, "gl:<mã>" đã thấy món hợp ý, "gn" người đang ngồi (chỉ số + 1), "gt" đã nói chuyện, "gv" đã mời nước,
//   "gq" lúc ngồi vô (phút), "gz" từ phút nào mới có khách kế.
// Hình người: ghép từ LimeZu cho khớp chân dung (art/src/make_guests_v20.py). Quà: LimeZu Interiors.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Guest
    {
        public string key, name, face, kind, pose = "ngoi"; // pose: ngoi, dt (điện thoại), sach, dung
        public string friend;            // mã khách quen (Friends): quen rồi mới ghé
        public int w = 10;               // hay ghé tới mức nào
        public Func<Game, bool> can;     // đủ điều kiện mới ghé (null: ai cũng ghé)
        public Func<Game, float> boost;  // nhân thêm theo lúc này (trời mưa, đêm rằm...)
        public string likes, hint;       // chữ trong sổ khách; hint: gợi ý khi chưa gặp
        public string first, mem;
        public string[] chat, note;
        public (string id, string text)[] item;
        public string gift, giftText, dish;
        public int N => Life.N("gs:" + key);
    }

    public static class Guests
    {
        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial;

        public static Guest[] All => _All.V;
        static readonly Tr<Guest[]> _All = new Tr<Guest[]>(() => new Guest[]
        {
            new Guest { key = "nga", name = Lang.T("Dì Nga"), face = "di-nga", kind = "ped-dinga", w = 9, dish = "canh-cai-thit", likes = Lang.T("phòng gọn, có cây xanh"),
                first = Lang.T("Dì đem cái bình bông qua cho sáng phòng. Con đi miết, phòng trống trơn như chưa ai ở."),
                chat = new[] { Lang.T("Đi đâu về mà mồ hôi nhễ nhại vậy con? Vô ngồi trước quạt cho ráo đi, coi chừng cảm."), Lang.T("Ống nước phòng con có rỉ thì nói dì, đừng có tự quấn băng keo nữa nghen."), Lang.T("Dì mới quét hành lang xong đó. Bánh xe dính sình thì xịt sơ ngoài vòi rồi hãy dắt vô nghen con.") },
                item = new[] { ("cay-canh", Lang.T("Chậu cây con mua lên xanh ghê. Vậy mà hồi đó dì tưởng con nuôi không nổi.")), ("quat", Lang.T("Có cái quạt rồi hả? Mùa nắng này không có nó chắc con ra hành lang ngủ.")), ("giuong", Lang.T("Sắm được cái giường gỗ rồi ha con. Chớ nằm đất hoài ẩm lưng lắm.")), ("vuon-kehoa", Lang.T("Có cái kệ để bông coi gọn ha con. Đẩy ra gần cửa sổ chút cho nó có nắng.")), ("ngoai-tuao", Lang.T("Tủ đồ này gỗ chắc lắm, đời giờ kiếm không ra đâu. Mùa mưa con bỏ gói trà khô vô cho khỏi mốc.")) },
                mem = Lang.T("Hồi mới dọn vô con có đúng cái ba lô với hai gói mì. Giờ nhìn coi, ra dáng cái nhà rồi đó."),
                note = new[] { Lang.T("Dì ghé mà con đi vắng. Dì để chai nước mát trên bàn, uống đi nghen."), Lang.T("Dì vô tắt giùm con cái đèn. Lần sau ra cửa nhớ ngó lại.") },
                gift = "binh-bong", giftText = Lang.T("Bông này dì cắt ngoài sân. Cái bình thì con giữ luôn đi, dì còn mấy cái nữa.") },
            new Guest { key = "sau", name = Lang.T("Ông Sáu"), face = "ong-sau", kind = "ped-sau", w = 10, dish = "ca-kho", likes = Lang.T("trà, cờ tướng, đồng hồ cũ"),
                first = Lang.T("Ông đi bộ ngang, Dì Nga kêu vô ngồi. Phòng con mát, cho ông nghỉ chân chút nghen."),
                chat = new[] { Lang.T("Chân cẳng yếu rồi, ngày ông đi được có một vòng xóm. Đi mà có chỗ ghé thì vui hơn."), Lang.T("Con còn trẻ, đừng có thức khuya quá nghen. Hồi bằng tuổi con, ông cũng ỷ mình khỏe hoài."), Lang.T("Bữa con giao thuốc vội quá. Nay mới có dịp ngồi nói chuyện.") },
                item = new[] { ("ban-ghe", Lang.T("Có cái bàn này thì bữa nào ông đem bàn cờ qua. Con biết đánh cờ tướng hông?")), ("dong-ho", Lang.T("Đồng hồ quả lắc này nhà ông hồi xưa cũng có một cái. Nghe nó gõ là biết tới giờ cơm.")), ("tra-ban", Lang.T("Bàn trà gỗ mun hả con? Gỗ này tốt lắm, còn in dấu chung trà nè.")), ("tra-bonsai", Lang.T("Cây uốn kiểu này là người ta chăm mấy chục năm. Con đừng tự cắt, bữa nào ông chỉ cho.")) },
                mem = Lang.T("Ghé riết thành quen. Bữa nào không đi ngang đây là ông thấy thiếu thiếu."),
                note = new[] { Lang.T("Ông ghé uống ly nước rồi về. Ông khép cửa lại rồi nghen."), Lang.T("Ông có để mấy trái chuối chín trên bàn. Ăn liền đi, mai là rục.") },
                gift = "ban-tra", giftText = Lang.T("Cái bàn trà này ông ngồi ba chục năm rồi. Để bên con nghen, bữa nào rảnh ông qua uống trà.") },
            new Guest { key = "ut", name = Lang.T("Cô Út"), face = "co-ut", kind = "ped-ut", w = 10, dish = "canh-chua-ca", likes = Lang.T("bếp núc, cây kiểng"),
                first = Lang.T("Trời ơi, phòng con trai mà sạch dữ. Cô tính qua coi con có chịu ăn rau hông thôi đó."),
                chat = new[] { Lang.T("Sáng đi chợ thấy rau muống non quá nên cô mua dư nè. Con nấu tô canh đi, ăn mì hoài nóng trong người."), Lang.T("Thằng con cô cũng chạy xe như con. Hỏi ăn chưa là nó cười trừ."), Lang.T("Bữa trước cô thấy con quẹo khúc ngã tư mà đứng tim. Chạy từ từ thôi nghen.") },
                item = new[] { ("bep-doi", Lang.T("Có bếp đôi rồi hả? Vậy bữa nào cô chỉ con kho cá một bên, nấu canh một bên.")), ("cay-mai", Lang.T("Chậu mai này lặt lá đúng bữa là Tết bông vàng rực. Để cô canh ngày cho.")), ("ngoai-tuchen", Lang.T("Tủ chén này giống hệt cái của má cô. Con lót tờ giấy báo bên dưới cho khỏi trầy gỗ nghen.")), ("caphe-banh", Lang.T("Ủa, bánh giả hả con? Cô tưởng bánh thiệt, xém thò tay lấy rồi.")) },
                mem = Lang.T("Cô coi con như thằng con cô ở nhà vậy đó. Đói thì qua cô ăn cơm, đừng có ngại."),
                note = new[] { Lang.T("Cô ghé thấy con ngủ say quá nên thôi. Cô khép cửa lại giùm rồi đó."), Lang.T("Cô để bó rau muống trước cửa. Con lấy vô liền nghen, để hồi nó héo hết.") },
                gift = "hu-dua", giftText = Lang.T("Cô muối hũ dưa cải nè. Ăn với cơm trắng cũng hết nồi đó.") },
            new Guest { key = "duy", name = "Duy", face = "duy", kind = "ped-duy", w = 9, dish = "trung-chien", likes = Lang.T("đàn, loa, có chỗ để hát"),
                first = Lang.T("Em là Duy, phòng cuối dãy. Nghe anh mới dọn đồ về nên em qua phụ một tay, mà anh dọn xong mất tiêu rồi."),
                chat = new[] { Lang.T("Em tập đàn ban đêm, có ồn thì anh gõ tường ba cái là em biết liền."), Lang.T("Ban nhạc em có bốn đứa mà ba đứa bận đi làm thêm. Thành ra em đánh một mình."), Lang.T("Em viết được nửa bài hát rồi. Đóng xong học phí rồi viết tiếp.") },
                item = new[] { ("guitar", Lang.T("Cây đàn này tiếng ấm ghê anh. Để em lên dây lại cho, nó xuống nửa cung rồi.")), ("loa-keo", Lang.T("Có loa kéo nữa hả? Mở nhỏ thôi nha anh, hông thôi Dì Nga la đó.")), ("nhac-piano", Lang.T("Đàn này của thầy Khôi phải hông anh? Hồi lớp bảy em học thầy, phím Fa cứng từ hồi đó tới giờ.")), ("nhac-trong", Lang.T("Có dàn trống luôn hả anh? Bữa nào cả dãy đi vắng anh cho em gõ thử nha.")), ("nhac-dien", Lang.T("Guitar điện nữa hả? Ban nhạc em thiếu đúng một người đó anh, suy nghĩ đi nha.")) },
                mem = Lang.T("Bài bữa hổm em viết xong rồi nè. Đoạn đầu là cảnh chạy xe dầm mưa, bữa nào em hát anh nghe thử nha."),
                note = new[] { Lang.T("Em qua mượn cây tua vít mà hông thấy anh đâu. Em xài xong trả lại chỗ cũ rồi á."), Lang.T("Tối nay em hát ở quán cà phê đầu hẻm. Rảnh thì anh ghé nghe cho vui nha.") },
                gift = "trong", giftText = Lang.T("Cái trống này em đánh lân hồi cấp hai. Phòng em chật quá, gửi anh giữ giùm nha.") },
            new Guest { key = "long", name = "Long", face = "long", kind = "ped-long", pose = "dt", w = 10, dish = "mi-goi-nau", likes = Lang.T("xe cộ, chỗ ngồi có quạt"),
                first = Lang.T("Ê, tui là Long, chạy bên app kia. Đứng chờ đơn chung hoài mà giờ mới biết nhà ông."),
                chat = new[] { Lang.T("Nay tui bị bom hai đơn, cho ngồi thở cái đã."), Lang.T("Vỏ sau xe ông mòn rồi đó. Trời mưa chạy chậm chậm nghe."), Lang.T("Tui mới biết đường tắt sau chợ, đỡ được hai cái đèn đỏ. Bữa nào tui chỉ cho."), Lang.T("Khỏi bày biện chi hết, cho tui tí rau tí bún là được rồi. Anh em mình sống bằng tình cảm mà."), Lang.T("Ông ơi, cái chuyện đó... Tô hủ tiếu bữa trước tui còn thiếu ông đó. Nay tui đem tiền trả mà để quên trong bóp, bóp thì để quên ở nhà.") },
                item = new[] { ("poster", Lang.T("Poster đẹp ghê. Chiếc đó tui mê lắm, để dành hoài chưa đủ tiền mua.")), ("quat", Lang.T("Có quạt là ngon rồi. Phòng tui nóng như lò, bữa nào phải sắm một cái.")), ("game-thung", Lang.T("Máy này hồi nhỏ tui nướng hết tiền ăn sáng vô đó. Cho tui chơi một bàn, thua là tui về liền.")), ("tap-chay", Lang.T("Chạy ngoài đường cả ngày chưa đã hay sao mà về còn chạy bộ nữa ông nội? Tui nể luôn.")) },
                mem = Lang.T("Hồi mới chạy tui cắm đầu cày không à. Giờ có chỗ ghé ngồi tám với ông vài câu, đỡ mệt thiệt."),
                note = new[] { Lang.T("Tui ghé rủ ăn hủ tiếu mà ông đi đâu mất tiêu. Bữa sau ông thiếu tui một chầu đó nha."), Lang.T("Có đơn nổ gần đây nên tui chạy luôn, chưa kịp chào. Nước tui uống rồi, cảm ơn ông."), Lang.T("Tui lãnh thưởng, qua rủ ông đi ăn hủ tiếu, hết bao nhiêu tui trả. Mà ông đi mất rồi, thôi bữa khác ông trả nha.") },
                gift = "van-truot", giftText = Lang.T("Ván trượt của tui hồi mười sáu tuổi đó. Giờ hết dám leo lên rồi, ông đem về trưng cho vui.") },
            new Guest { key = "thao", name = Lang.T("Chị Thảo"), face = "thao", kind = "ped-thao", pose = "sach", w = 10, dish = "canh-cai-tom", likes = Lang.T("sách, đèn vàng"),
                first = Lang.T("Chị Thảo nè, khách ruột của em đó. Nay thang máy hư, chị ngồi nhờ chút cho đỡ mỏi chân."),
                chat = new[] { Lang.T("Chị đặt đồ ăn hoài, mà bữa nào cũng ngồi ăn một mình, chán lắm."), Lang.T("Công ty chị họp từ sáng tới giờ, hết cuộc này tới cuộc khác. Qua đây ngồi cho yên."), Lang.T("Bữa mưa lớn vậy mà em giao hộp cơm tới còn nóng hổi. Chị khen với mấy đứa trong phòng quá trời.") },
                item = new[] { ("ke-sach", Lang.T("Kệ sách này của em hả? Cho chị mượn cuốn thơ, đọc xong chị trả liền.")), ("den", Lang.T("Đèn vàng này ngồi đọc sách dịu mắt ghê. Đèn ở công ty chị trắng mà chói quá.")), ("truong-tusach", Lang.T("Cuốn này có ghi tên Thảo nè, trùng tên chị luôn. Cho chị mượn nha, đọc xong chị trả.")), ("ngoai-den", Lang.T("Cây đèn đỏ này mở lên thấy phòng ấm ghê. Chị ngồi thêm chút nữa nha?")) },
                mem = Lang.T("Bữa nào kẹt xe giao trễ em cũng nhắn trước đàng hoàng. Chị chịu cái tính đó lắm."),
                note = new[] { Lang.T("Chị ghé ngồi đọc mấy trang rồi về. Cảm ơn em nha."), Lang.T("Chị có để hộp bánh trên bàn, công ty phát. Em ăn giùm chị.") },
                gift = "den-cay", giftText = Lang.T("Chị chuyển nhà nên dư cây đèn này. Ánh sáng nó dịu, tối về em mở cây này cho đỡ chói nha.") },
            new Guest { key = "my", name = "My", face = "my", kind = "ped-my", pose = "dung", w = 12, dish = "mi-trung", likes = Lang.T("mèo, gấu bông"), can = g => Cats.Adopted > 0, hint = Lang.T("Có cô sinh viên nghe tiếng mèo là ghé. Phòng có mèo chưa?"),
                first = Lang.T("Em là My, hay đặt trà sữa anh giao á. Nghe Dì Nga nói phòng anh có mèo nên em ghé coi ké chút nha."),
                chat = new[] { Lang.T("Em ở ký túc xá, không được nuôi mèo. Cho em ôm ké năm phút thôi."), Lang.T("Nó nhìn em nãy giờ mà chưa chịu lại, chắc còn lạ mùi."), Lang.T("Mai em thi mà giờ còn ngồi đây chơi với mèo. Anh đừng cười em nha.") },
                item = new[] { ("gau-bong", Lang.T("Con gấu bự quá trời! Mèo nhà anh có chịu ngủ chung với nó hông?")), ("tham", Lang.T("Cái thảm này lông mèo bám đầy luôn. Để em lăn giùm cho.")), ("mo-thubong", Lang.T("Ba bé này ngồi chung dễ thương quá trời! Dưới chân có ghi tên chủ cũ nữa nè anh.")), ("game-luoi", Lang.T("Ghế êm quá anh ơi. Em ngồi cái là quên mai có kiểm tra luôn.")) },
                mem = Lang.T("Mấy bé quen mặt em rồi nè. Em vừa mở cửa là tụi nó chạy ra liền."),
                note = new[] { Lang.T("Em ghé thăm mấy bé, chụp được mấy tấm cưng lắm nè."), Lang.T("Em có để gói hạt trên bàn cho mấy bé ăn nha anh.") },
                gift = "day-sao", giftText = Lang.T("Em có sợi dây đèn sao mà ký túc xá cấm giăng dây. Em đem qua treo phòng anh cho đẹp nha.") },
            new Guest { key = "phuc", name = Lang.T("Anh Phúc"), face = "phuc", kind = "ped-phuc", pose = "dt", w = 10, dish = "bo-kho", likes = Lang.T("tranh treo tường, nắng cửa sổ"), can = g => Life.N("photos") > 0 || Town.Has("tranh") || Town.Has("poster") || Town.Has("cay-canh"), hint = Lang.T("Có anh hay chụp hình phố, thích phòng có tranh, có cây."),
                first = Lang.T("Anh là Phúc, hay chụp hình phố. Cửa sổ phòng em nhìn ra đẹp quá, cho anh chụp ké một tấm nha."),
                chat = new[] { Lang.T("Đèn đường vừa bật là trời còn xanh chừng mười phút nữa thôi. Muốn chụp đẹp phải canh đúng lúc đó."), Lang.T("Hôm bữa anh chụp lúc em chạy ngang mà nhòe hết trơn. Bữa nào chạy tà tà cho anh bắt nét thử nha."), Lang.T("Máy ảnh này anh mua lại của ông chú. Cũ mà chụp vẫn êm lắm.") },
                item = new[] { ("tranh", Lang.T("Tranh treo chỗ này lên màu đẹp ghê. Em biết lựa góc đó.")), ("cay-canh", Lang.T("Để anh xích chậu cây qua một chút cho vô khung hình. Rồi, đẹp.")), ("kv-mayquay", Lang.T("Máy quay của anh nè, để góc này hợp ghê. Đứng kế bên đi, anh bấm cho em một tấm.")), ("ve-tranh", Lang.T("Tranh con quái vật này ngộ ghê. Đứng yên đó, để anh chụp một tấm.")) },
                mem = Lang.T("Bữa anh coi lại đống hình cũ, chụp khúc này là hay dính em chạy ngang lắm. Ngộ ghê."),
                note = new[] { Lang.T("Anh ghé mà cửa sổ hết nắng rồi. Mai anh quay lại."), Lang.T("Anh mới chụp khúc đường nhìn từ phòng em. Bữa nào rửa hình xong anh đưa em một tấm nha.") },
                gift = "anh-chieu", giftText = Lang.T("Tấm này anh chụp ngoài bến lúc xế chiều. Tặng em treo chơi nha.") },
            new Guest { key = "rau", name = Lang.T("Chú Tư Râu"), face = "tu-rau", kind = "ped-rau", w = 10, dish = "ca-chien", likes = Lang.T("câu cá, sông nước"), can = g => Life.N("fish_total") > 0, hint = Lang.T("Bãi sông có ông chú mê câu cá. Ai câu được cá là ổng kiếm làm quen liền."),
                first = Lang.T("Chú Tư nè. Nghe Dì Nga nói con biết câu cá, chú qua coi mặt bạn câu."),
                chat = new[] { Lang.T("Con nước lớn thì cá lóc vô sát bờ. Đừng quăng xa quá, nó ở dưới chân mình chớ đâu."), Lang.T("Hồi trẻ chú đi ghe hàng bông, sống trên sông miết."), Lang.T("Câu hụt thì thôi. Con cá sẩy con nào cũng bự, chú nghe hoài quen rồi.") },
                item = new[] { ("be-ca", Lang.T("Nuôi cá vàng mà nước trong vầy là con khéo đó.")), ("tranh", Lang.T("Bức tranh này giống khúc sông quê chú ghê. Thiếu có chiếc ghe thôi.")), ("song-can", Lang.T("Con cá tra tám ký đó hả? Người làm chứng là chú nè. Mà nói nhỏ con nghe, có sáu ký thôi.")), ("song-ghe", Lang.T("Ghế này của ông Ba ghe chớ ai. Ngồi câu êm lắm, con nhớ xách ra bãi, để trong phòng uổng.")) },
                mem = Lang.T("Bữa nào rảnh xuống bãi sông ngồi với chú. Không câu cũng được, hóng gió cho mát."),
                note = new[] { Lang.T("Chú ghé rủ đi câu mà con đi mất. Cá nay cắn dữ lắm, tiếc cho con."), Lang.T("Chú mượn cuộn cước, mai chú trả. Chú có ghi giấy đàng hoàng nghen.") },
                gift = "ca-go", giftText = Lang.T("Con cá này chú đẽo bằng gỗ mít, hết một mùa mưa. Treo lên tường, khỏi cần thay nước.") },
            new Guest { key = "coba", name = Lang.T("Cô Ba vé số"), face = "co-ba", kind = "ped-coba", w = 4, boost = g => g.weather.Raining ? 6 : 1, likes = Lang.T("hiên khô ráo, lồng đèn"), hint = Lang.T("Trời mưa hay có người xin đụt mưa."),
                first = Lang.T("Cho cô ngồi nhờ chút nghen con. Vé số mà ướt là đại lý không nhận lại, cô lỗ chết."),
                chat = new[] { Lang.T("Nay còn có mười mấy tờ. Bán hết là cô về sớm nấu cơm."), Lang.T("Mỗi ngày cô đi bộ chừng mười cây số. Khỏe người, có điều dép mau mòn."), Lang.T("Có người trúng giải tám, bữa sau quay lại dúi cho cô năm chục uống cà phê. Dễ thương gì đâu.") },
                item = new[] { ("long-den", Lang.T("Nhìn cái lồng đèn đỏ này cô nhớ hồi nhỏ ghê. Tới rằm tháng Tám mới được xách đi vòng vòng xóm.")), ("den-ong-sao", Lang.T("Lồng đèn ông sao hả con? Hồi nhỏ ba cô vót tre dán giấy kiếng cho cô, bự gấp đôi vầy nè.")), ("caphe-ban", Lang.T("Cho cô ké cái ghế này chút nghen con. Thở xíu rồi cô đi bán tiếp.")), ("song-du", Lang.T("Cây dù bự dữ con. Cô mà có cây này thì khỏi lo ướt vé số.")) },
                mem = Lang.T("Đi bán cả ngày, có chỗ quen ghé ngồi vầy cũng đỡ mỏi cẳng lắm con."),
                note = new[] { Lang.T("Mưa tạnh rồi cô đi bán tiếp. Cảm ơn con cho cô ngồi nhờ."), Lang.T("Cô nhét dưới cửa tờ vé số, coi như cảm ơn con cho ngồi nhờ. Trúng thì mời cô ly nước nghen.") },
                gift = "moc-ao", giftText = Lang.T("Cây móc áo này hàng xóm dọn đi để lại cho cô. Con lấy treo áo mưa cho mau khô nghen.") },
            new Guest { key = "tit", name = Lang.T("Tít"), face = "tit", kind = "ped-tit", pose = "dung", w = 8, dish = "ga-ran", likes = Lang.T("đồ chơi, túi mù"), can = g => Town.Has("ke-do-choi") || Life.Any("toy") || Life.Any("tm"), hint = Lang.T("Ở Biển Hạnh Phúc có đứa nhỏ mê túi mù. Quen nó rồi nó qua chơi hoài."),
                first = Lang.T("Anh shipper! Em leo rào qua chơi nè, anh đừng méc mẹ em nha."),
                chat = new[] { Lang.T("Em mới đổi được con hiếm với thằng kia. Nó đòi ba con thường, em năn nỉ xuống còn hai à."), Lang.T("Nhà trên cây của tụi em mới gắn cái chuông. Muốn vô là phải rung đó."), Lang.T("Mai em kiểm tra toán. Anh biết bảy nhân tám bằng mấy hông?") },
                item = new[] { ("ke-do-choi", Lang.T("Kệ của anh đủ bảy con luôn! Cho em đứng ngó thêm chút nữa nha.")), ("poster", Lang.T("Xe này chạy nhanh hơn xe buýt hông anh?")), ("choi-tau", Lang.T("Tàu này thiếu một toa nè anh. Em có hộp sữa, để em làm toa giả cho.")), ("game-dua", Lang.T("Cho em lái thử nha anh! Em lái lẹ lắm á.")) },
                mem = Lang.T("Em nói với tụi nó anh là người lớn duy nhất được lên nhà trên cây. Tụi nó chịu hết rồi."),
                note = new[] { Lang.T("Hồi nãy em qua mà anh hông có nhà. Em ngồi canh cửa giùm anh quá trời lâu luôn đó."), Lang.T("Em vẽ cái mặt cười lên cửa kiếng. Anh hà hơi vô là thấy.") },
                gift = "robot-tit", giftText = Lang.T("Cho anh con robot này. Tay nó gãy một lần rồi mà em dán lại, chắc lắm.") },
            new Guest { key = "tu", name = Lang.T("Anh Tư"), face = "anh-tu", kind = "ped-ghostship", pose = "dung", w = 3, likes = Lang.T("phòng tối, đồ của Bà Bảy"), can = g => Life.N("haunt_visits") > 0 || Life.N("ghost_pics") > 0, boost = g => (DoiMa.FullMoon(g) ? 5 : 1) * (g.Hour >= 19 || g.Hour < 5 ? 2 : .2f), hint = Lang.T("Đêm rằm có người khách không đi bằng cửa."),
                first = Lang.T("Suỵt, anh Tư nè. Anh kiếm địa chỉ này từ năm 1995, ai dè giờ là phòng em."),
                chat = new[] { Lang.T("Đường giờ sáng quá, anh đi lạc hoài. Hồi xưa có đúng một bóng đèn đầu hẻm."), Lang.T("Em đừng mở cửa sổ, gió lùa là anh bay ra ngoài luôn đó."), Lang.T("Anh đi giao mà hổng ai thấy. Được cái khỏi bị chó rượt.") },
                item = new[] { ("ma-treo", Lang.T("Con ma treo tường này nhìn mặt quen quen. Để anh về hỏi lại bà con.")), ("den-bi-ngo-lon", Lang.T("Đèn của Bà Bảy nè. Bả quý em lắm mới cho đó.")), ("ma-hom", Lang.T("Cái hòm này vừa người ghê. Em đừng la, anh nằm thử có một chút hà.")), ("ma-guong", Lang.T("Kiếng này soi hổng thấy mình hả? Với anh thì kiếng nào cũng vậy đó em.")) },
                mem = Lang.T("Lâu lắm rồi mới có người mời anh ngồi. Ma cũng mỏi chân chớ bộ."),
                note = new[] { Lang.T("Tối qua anh ghé, em ngủ say nên anh không gõ cửa. Anh đi xuyên qua luôn."), Lang.T("Anh lau giùm em cái kệ rồi. Bụi vầy anh chịu hổng nổi.") },
                gift = "den-bao", giftText = Lang.T("Cây đèn bão này hồi xưa treo ở quán, cúp điện là đốt lên. Em để đầu giường, tối hù còn có cái mà soi.") },
            new Guest { key = "leu", name = Lang.T("Chú Năm Lều"), face = "nam-leu", kind = "ped-leu", w = 7, dish = "ga-kho", likes = Lang.T("chuyện đi xa, trà nóng"), can = g => Life.N("camp_nights") > 0 || Life.N("chief_met") > 0, hint = Lang.T("Có ông chú coi trại bên hồ. Lên đó chơi rồi có bữa chú ghé lại."),
                first = Lang.T("Chú Năm Lều nè con, nhớ chú hông? Bữa nay trên hồ sương mù mịt nên chú xuống phố chơi."),
                chat = new[] { Lang.T("Ở phố khó ngủ ghê. Không có ếch kêu chú trằn trọc hoài."), Lang.T("Củi khô chú còn để dành cả đống. Rằm này nhóm lửa, lên chơi nghen."), Lang.T("Chú đi nhiều tỉnh rồi. Chỗ nào có người mời trà là chú nhớ hoài.") },
                item = new[] { ("tranh", Lang.T("Tranh vẽ hồ hả con? Thiếu cái cầu ván của chú rồi.")), ("vac-xanh", Lang.T("Nồi gì mà sôi không cần lửa? Chú xin một cái đem lên trại nấu trà.")), ("kv-leu", Lang.T("Cái lều này dựng trong phòng coi bộ cũng được quá chớ. Con ngủ thử đêm nào chưa?")), ("song-thungda", Lang.T("Thùng đá này đem lên trại là hết ý. Rằm này con nhớ xách theo, chú lo mồi.")) },
                mem = Lang.T("Chú ngủ lều quanh năm. Lâu lâu có chỗ ghé ngồi như vầy cũng sướng."),
                note = new[] { Lang.T("Chú xuống phố mua dầu đèn, sẵn ghé ngó con mà con đi mất. Thôi để bữa khác."), Lang.T("Chú gửi con bó gỗ thông, để góc phòng cho thơm nghen.") },
                gift = "dia-cau", giftText = Lang.T("Quả địa cầu này chú mua về ngó cho vui, chớ chú đi mới có mấy tỉnh. Mai mốt con đi tới đâu nhớ kể chú nghe.") },
            new Guest { key = "noel", name = Lang.T("Ông Noel Bảy Râu"), face = "noel", kind = "ped-santa", pose = "dung", w = 9, dish = "banh-khuc-cay", likes = Lang.T("cây thông, ly nước đá"), can = g => RealTime.Now.Month == 12, hint = Lang.T("Tháng mười hai có ông khách mặc đồ đỏ."),
                first = Lang.T("Hô hô, ông đi phát quà mà nóng quá, ghé xin con ly nước đá."),
                chat = new[] { Lang.T("Cái bao này nhẹ hều hà. Quà ông phát gần hết rồi, còn sót mấy cục kẹo thôi."), Lang.T("Nhà ở đây không có ống khói. Ông toàn phải xin Dì Nga chìa khóa."), Lang.T("Con nít giờ viết thư toàn xin nạp thẻ game không hà.") },
                item = new[] { ("cay-thong", Lang.T("Cây thông này dựng khéo lắm. Để ông đứng kế bên cho giống trong hình.")), ("vong-noel", Lang.T("Treo cái vòng lá này lên là thấy Noel liền ha, dù ngoài trời nóng hầm hập.")), ("kv-ghenoel", Lang.T("Cái ghế của ông còn y nguyên nè. Để ông ngồi xíu, đứng phát quà cả ngày mỏi chân quá.")), ("choi-tau", Lang.T("Tàu lửa này năm nào cũng có đứa viết thư xin. Con bật lên cho ông coi nó chạy một vòng đi.")) },
                mem = Lang.T("Sang năm ông lại ghé. Con nhớ chừa ông ly nước đá nghen."),
                note = new[] { Lang.T("Ông ghé mà con đi vắng. Không thấy treo vớ nên ông để viên kẹo dưới gối."), Lang.T("Phòng con bữa nay gọn ghẽ quá ha, chắc mới dọn đón Noel.") },
                gift = "linh-go", giftText = Lang.T("Cho con chú lính gỗ nè. Để ngay cửa coi oai lắm, y như chú bảo vệ đầu hẻm nhà ông.") },
            // khách quen trong danh bạ: quà của họ có sẵn ở phần khách quen (Friends)
            new Guest { key = "batu", friend = "ba_tu", name = Lang.T("Bà Tư"), face = "ba-cu", kind = "ped-batu", w = 8, dish = "pho-bo-nha", likes = Lang.T("phở bò, đồng hồ quả lắc"),
                first = Lang.T("Bà nhờ thằng Hiếu chở qua coi chỗ con ở. Leo có mấy bậc thang mà thở gần chết."),
                chat = new[] { Lang.T("Con ở một mình thì nhớ khóa cửa sổ nghen. Hồi xưa xóm mình mở cửa suốt, giờ khác rồi."), Lang.T("Bà đem mấy cái áo thằng Hiếu mặc chật nè. Con thử coi vừa hông.") },
                item = new[] { ("dong-ho", Lang.T("Đồng hồ này qua nhà con chạy còn đúng hơn ở nhà bà. Nó chịu con rồi đó.")), ("ngoai-banphan", Lang.T("Hồi bà về nhà chồng cũng có cái bàn phấn y vầy. Gương ố đúng góc này luôn con.")) },
                mem = Lang.T("Con qua nhà bà hoài rồi, giờ tới phiên bà qua con chơi."),
                note = new[] { Lang.T("Bà ghé đưa con hũ chà bông. Bà gửi Dì Nga rồi, nhớ qua lấy nghen."), Lang.T("Bà ngồi chờ một lát, nghe hết hai bài vọng cổ rồi bà về.") } },
            new Guest { key = "bena", friend = "be_na", name = Lang.T("Bé Na"), face = "be-na", kind = "ped-bena", pose = "dung", w = 8, dish = "com-chien-trung", likes = Lang.T("cơm chiên trứng, tranh vẽ"),
                first = Lang.T("Chú ơi con qua chơi nè! Mẹ con đứng dưới cổng chờ, con được chơi mười phút."),
                chat = new[] { Lang.T("Phòng chú nhỏ xíu mà có quá trời đồ luôn."), Lang.T("Con đem tập qua làm bài nè. Chú đừng chỉ nha, để con tự làm coi đúng hết hông.") },
                item = new[] { ("tranh-be-na", Lang.T("Chú treo tranh con vẽ thiệt hả! Để con về vẽ thêm cái xe cho đủ bộ.")), ("ve-gia", Lang.T("Chú cũng biết vẽ hả? Chỗ này còn trống nè, cho con vẽ ông mặt trời vô nha!")), ("mo-bupbe", Lang.T("Búp bê tóc xanh luôn! Con đặt tên cho nó là Na Nhỏ được hông chú?")) },
                mem = Lang.T("Con kể mẹ nghe rồi, nói chú hiền, hay cho con qua chơi."),
                note = new[] { Lang.T("Hồi nãy con qua mà chú đi giao hàng mất tiêu. Con để cục kẹo trên bàn, chú nhớ ăn nha."), Lang.T("Con xếp dép lại ngay ngắn cho chú rồi đó.") } },
            new Guest { key = "lan", friend = "lan_nguoi_yeu", name = "Lan", face = "lan", kind = "ped-lan", pose = "sach", w = 8, dish = "tom-rang-me", likes = Lang.T("tôm rang me, chỗ yên để viết"),
                first = Lang.T("Tui đi ngang, thấy đèn phòng còn sáng nên ghé. Anh cứ làm gì làm, cho tui ngồi viết ké."),
                chat = new[] { Lang.T("Ở nhà tui viết không ra chữ nào. Qua đây nghe xe chạy ngoài hẻm lại được hai câu."), Lang.T("Đừng coi lén nha, tui viết chưa xong đâu. Xong cũng chưa chắc cho coi.") },
                item = new[] { ("ke-sach", Lang.T("Kệ sách anh để ngay chỗ sáng nhất phòng luôn hả? Bữa nào cho tui mượn một cuốn nha.")), ("truong-ban", Lang.T("Bàn học có khắc tên luôn kìa. Hồi đó tui cũng khắc, bị phạt quét lớp nguyên tuần.")) },
                mem = Lang.T("Tui gom được một tập thơ rồi. Có ba bài viết ở phòng này, anh đoán thử bài nào."),
                note = new[] { Lang.T("Tui ghé ngồi một lát, viết được nửa trang. Cảm ơn anh nha."), Lang.T("Tui mượn cây viết trên bàn, mai mốt tui trả nha.") } },
            new Guest { key = "nam", friend = "chu_nam_ga", name = Lang.T("Chú Năm"), face = "chu-nam", kind = "ped-chunam", w = 8, dish = "canh-chua-ca", likes = Lang.T("canh chua cá, chuyện gà"),
                first = Lang.T("Chú qua coi phòng con có chỗ nào nuôi gà được hông. Giỡn thôi, chú ngồi chơi."),
                chat = new[] { Lang.T("Bữa nay Đại Ca không chịu gáy, chú dắt nó đi dạo cho thoáng."), Lang.T("Ở quê chú, hàng xóm qua nhà là khỏi gõ cửa. Lên đây chú tập gõ cửa hết hai năm.") },
                item = new[] { ("cup-dai-ca", Lang.T("Cái cúp con chùi bóng dữ. Đại Ca mà soi vô, tưởng gà lạ là xù lông liền.")), ("baotang-tuong", Lang.T("Ông tượng này mặt dữ thiệt. Để canh cửa thì được, chớ Đại Ca mà thấy là nó đá liền.")) },
                mem = Lang.T("Có con trong xóm chú cũng yên bụng. Lỡ gà sổng chuồng còn có người rượt phụ."),
                note = new[] { Lang.T("Chú ghé cho mấy trứng gà, mấy con mái nhà chú mới đẻ. Để trong rổ, coi chừng mèo khều."), Lang.T("Chú qua rủ con đi uống cà phê mà con đi mất. Thôi để bữa khác, chú về cho gà ăn.") } },
            new Guest { key = "mai", friend = "chi_mai_chung_cu", name = Lang.T("Chị Mai"), face = "chi-mai", kind = "ped-chimai", pose = "dt", w = 8, dish = "canh-kho-qua", likes = Lang.T("canh khổ qua, wifi mạnh"),
                first = Lang.T("Cho chị ngồi ké wifi chút nha. Nhà chị rớt mạng mà tám giờ phải gửi file cho khách rồi."),
                chat = new[] { Lang.T("Khách mới nhắn: đẹp rồi em, mà đổi hết lại giùm anh. Chị hít thở sâu nãy giờ."), Lang.T("Qua phòng em chị làm được việc hơn ở nhà. Chắc tại ở đây không có cái giường của chị.") },
                item = new[] { ("cay-sanh", Lang.T("Cây lên xanh quá. Hồi ở nhà chị nó héo queo.")), ("caphe-quay", Lang.T("Em có nguyên quầy cà phê trong phòng luôn hả? Vậy mai chị khỏi ra quán nha.")), ("tap-bao", Lang.T("Cho chị đấm bao cát này mấy cái. Khách mới nhắn đòi sửa lần thứ chín.")) },
                mem = Lang.T("Đợt này chị né mấy job gấp rồi. Tự nhiên rảnh rang ghé em chơi, sướng ghê."),
                note = new[] { Lang.T("Chị ghé rủ đi ăn mà em đi đâu mất tiêu. Thôi chị ăn luôn hai phần nha."), Lang.T("Chị để trên bàn cái khăn giấy có vẽ con mèo, vẽ lúc ngồi chờ em đó.") } },
        });

        // ---------- trạng thái ----------
        static int Min => RealTime.Min;
        public static Guest Now { get { int i = Life.N("gn") - 1; return i >= 0 && i < All.Length ? All[i] : null; } }
        public static bool Talked => Life.N("gt") > 0;
        public static int Met { get { int n = 0; foreach (var t in All) if (t.N > 0) n++; return n; } }
        public static int Visits { get { int n = 0; foreach (var t in All) n += t.N; return n; } }

        static bool CanCome(Game g, Guest t)
        {
            if (t.friend != null) { var f = Array.Find(Friends.All, x => x.key == t.friend); return f != null && f.Known; }
            return t.can == null || t.can(g);
        }
        public static bool LikesRoom(Guest t) { if (t.item != null) foreach (var (id, _) in t.item) if (Room.Shown(id)) return true; return false; }

        static float Weight(Game g, Guest t)
        {
            if (!CanCome(g, t)) return 0;
            float w = t.w * (t.boost?.Invoke(g) ?? 1);
            if (LikesRoom(t)) w *= 1.8f;
            if (t.N == 0) w *= 1.6f; else if (t.N >= 3) w *= .8f; // ưu tiên người chưa gặp
            if (Life.N("ga") == Array.IndexOf(All, t) + 1) w *= .15f; // người mới ghé lần trước
            return w;
        }

        static Guest Pick(Game g, Guest not = null)
        {
            if (Met == 0) return All[0]; // người đầu tiên luôn là Dì Nga
            float sum = 0; foreach (var t in All) if (t != not) sum += Weight(g, t);
            float r = UnityEngine.Random.value * sum;
            foreach (var t in All) { if (t == not) continue; r -= Weight(g, t); if (r <= 0 && Weight(g, t) > 0) return t; }
            return All[1];
        }

        static void Count(Guest t)
        {
            Life.Add("gs:" + t.key);
            if (t.N == 1) Life.Set("gd:" + t.key, (int)(RealTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays);
            Life.Set("ga", Array.IndexOf(All, t) + 1);
            Life.Set("gz", Min + UnityEngine.Random.Range(50, 110));
            Doodle.Visit(t.key); // VeKe.cs
        }

        static void SitDown(Game g, Guest t)
        {
            Count(t);
            Life.Set("gn", Array.IndexOf(All, t) + 1); Life.Set("gt", 0); Life.Set("gv", 0); Life.Set("gq", Min);
            sayT = -1; walk = 0; seat = Vector2.zero;
        }
        static void Gone() { Life.Set("gn", 0); Life.Set("gt", 0); Life.Set("gv", 0); seat = Vector2.zero; walk = 0; }

        // ---------- lúc đi vắng ----------
        public class Row { public string face, title, text, icon; }
        /// <summary>mở lại game: ai đã ghé, để lại lời nhắn gì. Tính một lần lúc mở, không bốc lại được.</summary>
        public static List<Row> Away(Game g, double h)
        {
            var l = new List<Row>();
            if (!On(g) || h < 2) return l;
            var cur = Now;
            if (cur != null) // người ngồi chờ từ lần trước: đã về, để lại mấy chữ (đã tính lượt ghé)
            {
                if (!Talked) l.Add(Note(g, cur));
                Gone();
            }
            int n = h < 5 ? (UnityEngine.Random.value < .55f ? 1 : 0) : UnityEngine.Random.value < .45f ? 2 : 1;
            if (Met == 0) n = 1; // lần đầu chỉ có Dì Nga ngồi chờ, cho dễ hiểu
            n = Mathf.Min(n, 2 - l.Count);
            bool night = g.Hour >= 23 || g.Hour < 6;
            for (int i = 0; i < n; i++)
            {
                var t = Pick(g, cur); cur = t;
                bool stay = i == n - 1 && (Met == 0 || UnityEngine.Random.value < .65f) && (!night || t.key == "tu");
                if (stay) SitDown(g, t);
                else { Count(t); l.Add(Note(g, t)); }
            }
            return l;
        }

        static Row Note(Game g, Guest t)
        {
            var r = new Row { face = t.face, title = t.name, text = Doodle.Say(t.key) ?? t.note[UnityEngine.Random.Range(0, t.note.Length)] };
            string give = t.key == "coba" && r.text == t.note[1] ? "lotto" : t.key == "my" && r.text == t.note[1] ? "hat-meo" : t.key == "nam" && r.text == t.note[0] ? "trung" : t.key == "ut" && r.text == t.note[1] ? "rau-muong" : null;
            int bi = give == null ? -1 : Bag.Find(give);
            if (bi >= 0 && Bag.RoomFor(bi) > 0 && (give != "lotto" || Bag.n[bi] < 5)) { Bag.Put(g, bi, give == "trung" ? 3 : 1); r.text += " (+" + (give == "trung" ? 3 : 1) + " " + Bag.Defs[bi].name.ToLower() + ")"; }
            return r;
        }

        // mèo ở nhà lúc mình đi vắng
        public static Row CatRow(Game g)
        {
            var l = new List<CatDef>(); foreach (var c in Cats.All) if (Cats.Home(c)) l.Add(c);
            var k = l[UnityEngine.Random.Range(0, l.Count)];
            string[] s = { Lang.T("Nằm ngay cửa chờ, nghe tiếng xe là vểnh tai."), Lang.T("Ngủ nguyên buổi trên gối của bạn, còn in cái lỗ tròn."), Lang.T("Đẩy rớt cái ly xuống gầm giường. Nãy giờ ngồi im re, chắc biết lỗi."), Lang.T("Ngồi cửa sổ canh chim cả buổi, chưa bắt được con nào."), Lang.T("Dì Nga mới cho ăn xong. Vậy mà nó vẫn ngồi canh cái tô, làm như chưa có gì trong bụng.") };
            return new Row { icon = "props/catw-" + k.id, title = k.name, text = s[UnityEngine.Random.Range(0, s.Length)] };
        }

        // ---------- về phòng ----------
        static bool fresh;
        public static void OnEnterHome(Game g)
        {
            if (!On(g)) return;
            var t = Now;
            if (t != null && !Talked && Min - Life.N("gq") > 180) { g.ui.Notify(t.note[0], t.name); Gone(); t = null; } // chờ lâu quá thì về, để lại lời nhắn
            if (t == null && Due(g)) { SitDown(g, Pick(g)); t = Now; }
            fresh = t != null && !Talked;
            sayT = fresh ? 5 : -1;
        }

        static bool Due(Game g)
        {
            if (g.Hour >= 24.5f || g.Hour < 5.5f) return false;
            if (Met == 0) return Life.N("del") >= 2 || Town.furn.Count > 0; // người đầu tiên tới sớm: xong hai đơn hoặc mua món đồ đầu tiên
            return Min >= Next && UnityEngine.Random.value < .5f;
        }
        /// <summary>bảng OPEN đang bày, đang sáng (bộ cà phê): bà con thấy đèn nên ghé sớm hơn chừng 25 phút</summary>
        public static bool Sign => RealTime.On && Town.Has("caphe-open") && Toys.Lit("caphe-open") && !Room.Stored("caphe-open");
        static int Next => Life.N("gz") - (Sign ? 25 : 0);

        // ra khỏi phòng: đã nói chuyện rồi thì khách cũng về
        public static void OnLeaveHome() { if (Now != null && Talked) Gone(); }

        // ---------- trong phòng ----------
        public static Vector2 seat;
        static Vector2 pos; static float walk; // walk: 1 đang đi vô, 2 đang đi ra
        static bool stool;                     // đang ngồi ghế nhựa của bộ bàn xếp (nhích lên cho đúng mặt ghế)
        static float sayT = -1, animT;
        static readonly Dictionary<string, Img> sheets = new Dictionary<string, Img>();
        static readonly Dictionary<string, Img[]> cuts = new Dictionary<string, Img[]>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sheets.Clear(); cuts.Clear(); seat = Vector2.zero; sayT = -1; walk = 0; }

        static readonly Vector2[] Seats = { new Vector2(414, 246), new Vector2(294, 246), new Vector2(408, 288), new Vector2(270, 288), new Vector2(462, 222), new Vector2(240, 210), new Vector2(486, 270), new Vector2(210, 300) };
        public static void Seat(Func<float, float, bool> free)
        {
            if (Now == null) return;
            stool = false;
            var l = new List<Vector2>();
            if (Now.pose == "ngoi" && Room.Here("ban-ghe")) // có ghế thì ngồi ghế
            {
                var p = Room.At(Array.Find(Town.Furn, d => d.id == "ban-ghe"));
                foreach (int s in new[] { 54, -54 })
                    if (free(p.x + s, p.y + 1) && !Covered(p.x + s, p.y + 1)) { seat = pos = new Vector2(p.x + s, p.y + 1); stool = true; return; }
            }
            l.AddRange(Seats);
            foreach (var p in l)
            {
                if (!free(p.x, p.y) || !free(p.x - 12, p.y) || !free(p.x + 12, p.y)) continue;
                if (!Covered(p.x, p.y) && !(Room.Here("ban-ghe") && Vector2.Distance(p, Room.At(Array.Find(Town.Furn, d => d.id == "ban-ghe"))) < 80)) { seat = p; pos = p; return; }
            }
            seat = pos = new Vector2(408, 288);
        }
        // chỗ này có món đồ nào đè lên hay che mất người không
        static bool Covered(float x, float y)
        {
            foreach (var it in Room.Items(0))
                if (!it.wall && !it.under && it.key != "ban-ghe" && Mathf.Abs(it.Pos.x - x) < it.im.w * 3 / 2 + 16 && it.Pos.y > y - 30 && it.Pos.y - it.im.h * 3 < y + 6 && it.Pos.y - y < 60) return true;
            return false;
        }

        public static void Update(Game g, float dt, Func<float, float, bool> free)
        {
            if (!On(g)) return;
            animT += dt;
            if (sayT > 0) sayT -= dt;
            var t = Now;
            if (t == null)
            {
                if (Life.N("gz") > 0 && Met > 0 && Min >= Next && g.ui.modal == null && g.ui.minigame == null && g.Hour < 23 && g.Hour >= 6)
                {
                    if (UnityEngine.Random.value > .6f) { Life.Set("gz", Min + UnityEngine.Random.Range(25, 60)); return; }
                    SitDown(g, Pick(g)); Seat(free); pos = new Vector2(336, 326); walk = 1; // gõ cửa rồi đi vô
                    Sfx.Play("click"); g.ui.Toast(Lang.T("Cốc cốc. ") + (Sign ? string.Format(Lang.T("Thấy bảng OPEN sáng đèn, {0} ghé vô."), Now.name) : Now.name + Lang.T(" ghé chơi.")));
                }
                return;
            }
            if (seat == Vector2.zero) Seat(free);
            if (walk > 0)
            {
                var to = walk == 1 ? seat : new Vector2(336, 332);
                // đi vô: thẳng lên rồi mới rẽ; đi ra: rẽ về giữa cửa rồi đi xuống
                var step = walk == 1 ? (Mathf.Abs(pos.y - to.y) > 2 ? new Vector2(pos.x, to.y) : to) : Mathf.Abs(pos.x - to.x) > 2 ? new Vector2(to.x, pos.y) : to;
                pos = Vector2.MoveTowards(pos, step, 95 * dt);
                if ((pos - to).sqrMagnitude < 4) { if (walk == 2) { Gone(); return; } walk = 0; pos = to; if (!Talked) sayT = 5; }
            }
        }

        static Img[] Pose(Guest t)
        {
            string k = t.kind + ":" + t.pose;
            if (cuts.TryGetValue(k, out var fr)) return fr;
            string art = "anim/gs/" + t.kind.Replace("ped-", "");
            int row = t.pose == "ngoi" ? 0 : t.pose == "dt" ? 1 : t.pose == "sach" ? 2 : -1;
            if (row >= 0 && Art.Has(art)) { var im = Art.Img(art); fr = new Img[6]; for (int i = 0; i < 6; i++) fr[i] = im.Sub(i * 16, row * 32, 16, 32); }
            return cuts[k] = fr;
        }

        /// <summary>đứng cầm điện thoại hay đọc sách (sân thượng); null: người này chỉ đứng không</summary>
        public static Img[] Hold(Guest t) => t.pose == "dt" || t.pose == "sach" ? Pose(t) : null;
        /// <summary>xếp vào danh sách vẽ của phòng (che nhau theo chỗ đứng); px, py đổi toạ độ phòng ra màn</summary>
        public static void Layers(List<(float y, Action draw)> layers, Canvas32 c, Func<float, int> px, Func<float, int> py)
        {
            var t = Now;
            if (t == null || seat == Vector2.zero) return;
            layers.Add((pos.y, () =>
            {
                int x = px(pos.x), y = py(pos.y);
                if (walk > 0)
                {
                    var to = walk == 1 ? seat : new Vector2(336, 332);
                    bool vert = walk == 1 ? Mathf.Abs(pos.y - to.y) > 2 : Mathf.Abs(pos.x - to.x) <= 2;
                    int dir = vert ? (walk == 1 ? TopView.UP : TopView.DOWN) : (walk == 1 ? to.x - pos.x : to.x - pos.x) > 0 ? TopView.RIGHT : TopView.LEFT;
                    TopView.Person(c, t.kind, dir, (int)(animT * 8) % 4, x, y);
                    return;
                }
                var fr = Pose(t);
                if (fr == null) { TopView.Person(c, t.kind, TopView.DOWN, 1, x, y); return; }
                if (!stool) TopView.Shadow(c, x, y, 11);
                bool left = stool ? pos.x > Room.At(Array.Find(Town.Furn, d => d.id == "ban-ghe")).x : pos.x > 336; // ngồi thì quay mặt vô bàn, không có bàn thì quay vô giữa phòng
                TopView.Blit(c, fr[(int)(animT * 5) % 6], x, y - (stool ? 14 : 0), 2, t.pose == "ngoi" && left);
            }));
        }

        static string Hello(Guest t)
        {
            if (t.key == "bena") return Lang.T("Chú về rồi!");
            if (t.key == "nga" || t.key == "ut" || t.key == "coba" || t.key == "sau" || t.key == "batu" || t.key == "rau" || t.key == "nam" || t.key == "leu") return Lang.T("Về rồi hả con?");
            if (t.key == "noel") return Lang.T("Hô hô hô!");
            if (t.key == "long") return Lang.T("Ông về rồi hả?");
            if (t.key == "phuc" || t.key == "thao" || t.key == "mai") return Lang.T("Em về rồi hả?");
            return Lang.T("Anh về rồi hả?");
        }

        // bong bóng chào trên đầu khách, vẽ sau lớp tối
        public static void DrawSay(Ui u, Canvas32 c, Func<float, int> px, Func<float, int> py)
        {
            var t = Now;
            if (t == null || seat == Vector2.zero || walk > 0 || u.modal != null) return;
            int x = px(pos.x), y = py(pos.y) - (stool ? 72 : 66);
            if (sayT > 0) { Bubble(u, c, Hello(t), x, y); return; }
            if (!Talked && (int)(animT * 2) % 6 < 4) { c.Fill(x - 4, y - 3, 9, 13, Pal.Outline); c.Fill(x - 3, y - 2, 7, 11, Pal.White); c.Text(u.F10, "!", x + 1, y - 3, Pal.Outline, 1); }
        }
        public static void Bubble(Ui u, Canvas32 c, string s, int x, int y)
        {
            int w = u.F10.Width(s) + 10;
            c.Fill(x - w / 2 + 1, y - 4, w - 2, 16, Pal.Outline); c.Fill(x - w / 2, y - 3, w, 14, Pal.Outline);
            c.Fill(x - w / 2 + 1, y - 3, w - 2, 14, Pal.White);
            c.Fill(x - 2, y + 11, 5, 2, Pal.Outline); c.Fill(x - 1, y + 11, 3, 1, Pal.White);
            c.Text(u.F10, s, x + 1, y - 3, Pal.Outline, 1);
        }

        public static bool Saying => Now != null && walk == 0 && sayT > 0; // đang có bong bóng chào: khỏi vẽ mũi tên đè lên
        public static bool Near(Vector2 p, float r) => Now != null && walk == 0 && seat != Vector2.zero && Vector2.Distance(p, pos + new Vector2(0, 10)) < r;
        public static RectInt Rect => new RectInt((int)pos.x - 26, (int)pos.y - 78, 52, 84);
        public static bool Hit(Vector2Int m) => Now != null && walk == 0 && seat != Vector2.zero && Rect.Contains(m);
        public static bool Blocks(float x, float y) => Now != null && walk == 0 && seat != Vector2.zero && Mathf.Abs(x - pos.x) < 20 && Mathf.Abs(y - pos.y) < 12;

        public static string NameOf(string key) => Array.Find(All, t => t.key == key)?.name ?? key;
        public static string FaceOf(string key) => Array.Find(All, t => t.key == key)?.face ?? "di-nga";

        // ---------- nói chuyện ----------
        static string Line(Guest t, int k)
        {
            if (k == 0 && t.N <= 1) return t.first;
            if (k == 0 && t.N >= 3 && Life.N("gm:" + t.key) == 0) { Life.Set("gm:" + t.key, 1); return t.mem; }
            if (k == 0 && RealTime.On) { string pic = Gallery.GuestLine(t.key); if (pic != null) return pic; } // tranh mình vẽ (Ve.cs)
            // món hợp ý trong phòng: mỗi món nói một lần
            if (t.item != null) for (int i = 0; i < t.item.Length; i++)
                if (Room.Shown(t.item[i].id) && Life.N("gi:" + t.key + i) == 0) { Life.Set("gi:" + t.key + i, 1); Life.Set("gl:" + t.key, 1); return (Room.Of(t.item[i].id) > 0 ? Lang.T("(Ngó qua phòng bên) ") : "") + t.item[i].text; }
            string x = Xom.GuestLine(t);
            if (x != null) return x;
            return t.chat[(t.N * 2 + k) % t.chat.Length];
        }

        public static void Talk(Game g)
        {
            var t = Now;
            if (t == null) return;
            bool again = Talked;
            Life.Set("gt", 1); sayT = -1;
            string text = again ? t.chat[(t.N * 2 + 1 + Life.N("gv")) % t.chat.Length] : Doodle.Say(t.key) ?? Line(t, 0);
            Sfx.Play("select");
            var ch = new List<(string, Action)>();
            if (Life.N("gv") == 0)
            {
                ch.Add((Lang.T("Mời ly nước"), () => Serve(g, t, null)));
                Dish best = null;
                foreach (var d in Kitchen.dishes) if (d.rid != "fail" && d.q >= 1 && d.n > 0 && (best == null || d.rid == t.dish && best.rid != t.dish)) best = d;
                if (best != null) ch.Add((Lang.T("Mời ăn ") + Kitchen.DishName(best).ToLower(), () => Serve(g, t, best)));
            }
            if (t.N >= 2 && Gallery.CanGive(t.key)) ch.Add((Lang.T("Tặng một bức tranh"), () => g.ui.minigame = new GiveScreen(g, t.key, t.name, i =>
            {
                Gallery.Give(g, i, t.key); Life.Add("gp:" + t.key, 3); Sfx.Play("win", .5f); g.home?.Refresh();
                var fr = t.friend == null ? null : Array.Find(Friends.All, x => x.key == t.friend); if (fr != null) Friends.Add(g, fr, 4, true);
                Life.Say(g, Lang.T("Khách ghé phòng"), t.face, t.name, Gallery.GiftLine(t.key));
            })));
            if (Toys.On && OQuanScreen.Can(t.key)) ch.Add((Lang.T("Chơi ô ăn quan"), () => OQuanScreen.Open(g, t)));
            ch.Add((again || Life.N("gv") > 0 ? Lang.T("Ngồi chơi nha") : Lang.T("Cứ ngồi chơi nha"), null));
            Life.Ask(g, Lang.T("Khách ghé phòng"), t.face, new[] { (t.name, text) }, ch.ToArray());
        }

        static readonly Tr<string[]> _Yum = new Tr<string[]>(() => new[] { Lang.T("Ngon ghê. Cơm nhà nấu ăn là khác liền."), Lang.T("Nấu khéo quá, ăn một miếng là muốn hết tô."), Lang.T("Lâu lắm rồi mới được ngồi ăn thong thả vầy.") });
        static void Serve(Game g, Guest t, Dish d)
        {
            Life.Set("gv", 1); Life.Add("gs_serve"); Life.Add("gp:" + t.key, d != null ? 2 : 1);
            Sfx.Play("pick");
            string pre = "";
            if (d != null)
            {
                bool fav = d.rid == t.dish;
                pre = (fav ? Lang.T("Trúng món ruột luôn! ") : "") + (fav && t.key == "long" ? Lang.T("Tô này tui xử lý chưa đầy nửa phút.") : _Yum.V[UnityEngine.Random.Range(0, 3)]);
                if (--d.n <= 0) Kitchen.dishes.Remove(d);
                if (fav) Life.Set("gl:" + t.key, 1);
            }
            var fr = t.friend == null ? null : Array.Find(Friends.All, x => x.key == t.friend);
            if (fr != null) Friends.Add(g, fr, d == null ? 1 : d.rid == t.dish ? 4 : 2, true);
            Life.Soul(g, 1);
            bool gift = t.gift != null && !Town.Has(t.gift) && (t.key == "nga" || t.N >= 3);
            string text = gift ? t.giftText : d != null ? pre : Line(t, 1);
            Life.Say(g, Lang.T("Khách ghé phòng"), t.face, t.name, text, () =>
            {
                if (!gift || !Town.furn.Add(t.gift)) return;
                Room.AutoPlace(t.gift);
                var f = Array.Find(Town.Furn, x => x.id == t.gift);
                g.ui.Notify(t.name + Lang.T(" tặng: ") + f.name + "." + Room.GiftNote(t.gift));
                Sfx.Play("win", .7f);
                g.home?.Refresh();
            });
        }

        // khách tiễn ra cửa: dùng khi chụp thử
        public static void Leave() { if (Now != null) walk = 2; }
        public static void Test(Game g, string key, bool walkIn = false) { SitDown(g, Array.Find(All, t => t.key == key)); sayT = 5; if (walkIn) { walk = 1; pos = new Vector2(336, 300); } }
        /// <summary>Shot: ai cũng ghé được và đã ghé n lần</summary>
        public static void TestAll(int n) { foreach (var t in All) { Life.Set("gs:" + t.key, n); Life.Set("gd:" + t.key, 360); Life.Set("gl:" + t.key, 1); if (n >= 3) Life.Set("gm:" + t.key, 1); } }

        /// <summary>gợi ý (tối đa max câu) về người chưa gặp, cho sổ khách</summary>
        public static List<string> Hints(Game g, int max)
        {
            var l = new List<string>();
            foreach (var t in All) if (l.Count < max && t.N == 0 && t.hint != null && !(t.key == "noel" && RealTime.Now.Month != 12) && !CanCome(g, t)) l.Add(t.hint);
            foreach (var t in All) if (l.Count < max && t.N == 0 && t.hint != null && CanCome(g, t) && !l.Contains(t.hint)) l.Add(t.hint);
            return l;
        }

        // ---------- hình đại diện: phần mặt của chân dung ----------
        static readonly Dictionary<string, Img> faces = new Dictionary<string, Img>();
        public static Img Face(string face, int s = 44)
        {
            string k = face + s;
            if (faces.TryGetValue(k, out var im)) return im;
            string p = "people/portraits/portrait-" + face;
            if (!Art.Has(p)) return faces[k] = null;
            var a = Art.Img(p);
            if (Coarse(a)) { var b = new Img(a.w / 2, a.h / 2); for (int y = 0; y < b.h; y++) for (int x = 0; x < b.w; x++) b.px[y * b.w + x] = a.px[y * 2 * a.w + x * 2]; var o = new Img(s, s); for (int y = 0; y < Mathf.Min(s, b.h); y++) for (int x = 0; x < Mathf.Min(s, b.w); x++) o.px[(y + s - Mathf.Min(s, b.h)) * s + x + (s - Mathf.Min(s, b.w)) / 2] = b.px[y * b.w + x]; return faces[k] = o; }
            int top = 0; for (int y = 0; y < a.h && top == 0; y++) for (int x = 0; x < a.w; x++) if (a.px[y * a.w + x].a > 0) { top = y; break; } // bắt đầu từ đỉnh đầu
            return faces[k] = a.Sub((a.w - s) / 2, Mathf.Clamp(top - 1, 0, a.h - s), s, s);
        }
        static bool Coarse(Img a)
        {
            for (int y = 0; y + 1 < a.h; y += 2) for (int x = 0; x + 1 < a.w; x += 2)
            {
                var p = a.px[y * a.w + x];
                foreach (int q in new[] { y * a.w + x + 1, (y + 1) * a.w + x, (y + 1) * a.w + x + 1 }) { var r = a.px[q]; if (r.a != p.a || p.a > 0 && (r.r != p.r || r.g != p.g || r.b != p.b)) return false; }
            }
            return true;
        }
        public static void Avatar(Canvas32 c, string face, int x, int y, int s = 44)
        {
            c.Fill(x - 1, y, s + 2, s, Pal.Outline); c.Fill(x, y - 1, s, s + 2, Pal.Outline);
            c.Fill(x, y, s, s, new Color32(255, 238, 212, 255));
            var im = Face(face, s);
            if (im != null) c.Blit(im, x, y);
        }
    }

    // ---------- bảng "Trong lúc bạn đi vắng" ----------
    public class AwayBoard : IMinigame, IPadBook
    {
        readonly Game g; readonly List<Guests.Row> rows; readonly string when; int frames;
        static readonly RectInt Btn = new RectInt(250, 312, 140, 24);
        static readonly Color32 Paper = new Color32(255, 238, 212, 255);
        public AwayBoard(Game g, List<Guests.Row> rows, double h)
        {
            this.g = g; this.rows = rows;
            when = h >= 48 ? Lang.T("Đi vắng ") + (int)(h / 24) + Lang.T(" ngày") : h >= 1 ? Lang.T("Đi vắng ") + (int)h + Lang.T(" tiếng") : "";
        }
        void Close() { Sfx.Play("select"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 8 && (n == -1 || n == 0 || n == -2)) Close(); }
        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 8 && (Inp.Down(K.Esc) || Inp.Click)) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 150));
            int n = Mathf.Min(rows.Count, 5), rh = 50, h = 44 + n * rh + 40, y0 = (Ui.SH - h) / 2;
            GridShop.Wood(c, 110, y0, 420, h);
            c.TextOutlined(u.F12, Lang.T("Trong lúc bạn đi vắng"), 126, y0 + 8, Pal.White, 0);
            c.TextOutlined(u.F10, when, 516, y0 + 11, Pal.WallYLight, 2);
            int y = y0 + 30;
            for (int i = 0; i < n; i++, y += rh)
            {
                var r = rows[i];
                c.Fill(122, y, 396, rh - 4, Pal.Outline); c.Fill(123, y + 1, 394, rh - 6, Paper);
                if (r.face != null) Guests.Avatar(c, r.face, 125, y + 3, 40);
                else if (r.icon != null) IconAt(u, c, r.icon, 145, y + 23);
                c.Text(u.F10, r.title, 176, y + 3, Pal.OrangeDark, 0);
                var ls = u.F10.Wrap(r.text, 334);
                for (int k = 0; k < Mathf.Min(2, ls.Count); k++) c.Text(u.F10, ls[k], 176, y + 16 + k * 12, Pal.Outline, 0);
            }
            var b = new RectInt(Btn.x, y0 + h - 34, Btn.width, Btn.height);
            GridShop.WoodBtn(c, b, b.Contains(Inp.Mouse2) || (int)(Film.Now * 2) % 2 == 0);
            c.TextOutlined(u.F12, g.home != null ? Lang.T("Vô phòng") : Lang.T("Chơi tiếp"), b.x + b.width / 2, b.y + 4, Pal.White, 1);
        }
        // hình nhỏ bên trái: ảnh trong Art (vẽ vừa khung 40)
        static void IconAt(Ui u, Canvas32 c, string art, int cx, int cy)
        {
            c.Fill(cx - 21, cy - 20, 42, 40, Pal.Outline); c.Fill(cx - 20, cy - 19, 40, 38, new Color32(196, 226, 242, 255));
            if (art.StartsWith("item:")) { Icons.Draw(u, art.Substring(5), "", cx - 16, cy - 16); return; }
            if (!Art.Has(art)) return;
            var im = Art.Img(art); if (art.StartsWith("props/catw-")) { string id = art.Substring(11); im = Collar.Frames(id, Collar.Of(id))[0]; } else if (art.Contains("catw-") || art.Contains("cath-") || art.Contains("nuoc")) im = im.Sub(0, 0, art.Contains("nuoc") ? 32 : im.h, im.h);
            int s = im.w <= 19 && im.h <= 18 ? 2 : 1;
            if (im.w * s > 40 || im.h * s > 38) im = im.Sub(Mathf.Max(0, (im.w - 40) / 2), Mathf.Max(0, im.h - 38), Mathf.Min(40, im.w), Mathf.Min(38, im.h));
            TopView.Blit(c, im, cx, cy + im.h * s / 2, s);
        }
    }

    // ---------- sổ khách ghé ----------
    public class GuestBook : IMinigame, IPadBook
    {
        readonly Game g; readonly List<Guest> met = new List<Guest>(); int sel, frames;
        readonly List<string> hints;
        static readonly Color32 Paper = new Color32(255, 238, 212, 255), Dim = new Color32(58, 58, 80, 255);
        public GuestBook(Game g)
        {
            this.g = g;
            foreach (var t in Guests.All) if (t.N > 0) met.Add(t);
            hints = Guests.Hints(g, 2);
        }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new GuestBook(g); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            const int COLS = 5; int nMet = met.Count;
            if (nMet > 0)
            {
                if (Inp.Down(K.Right)) sel = (sel + 1) % nMet; if (Inp.Down(K.Left)) sel = (sel + nMet - 1) % nMet;
                if (Inp.Down(K.Down)) sel = Mathf.Min(nMet - 1, sel + COLS); if (Inp.Down(K.Up)) sel = Mathf.Max(0, sel - COLS);
            }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Sổ khách ghé"), 40, 14, Pal.White, 0);
            if (CatGuest.On(g)) { GridShop.WoodBtn(c, CatBook.Swap, CatBook.Swap.Contains(Inp.Mouse2)); c.TextOutlined(u.F10, Lang.T("Sổ mèo ghé"), CatBook.Swap.x + CatBook.Swap.width / 2, CatBook.Swap.y + 5, Pal.WallYLight, 1); if (frames > 2 && Inp.Click && CatBook.Swap.Contains(Inp.Mouse2)) { CatBook.Open(g); return; } }
            c.TextOutlined(u.F10, nMet + Lang.T(" người · ") + Guests.Visits + Lang.T(" lượt ghé"), 600, 16, Pal.WallYLight, 2);
            if (nMet == 0)
            {
                c.TextOutlined(u.F12, Lang.T("Chưa có ai ghé phòng."), 320, 120, Pal.White, 1);
                c.TextOutlined(u.F10, Lang.T("Giao vài đơn, sắm món đồ cho phòng. Đi về là có khi gặp khách."), 320, 146, Pal.WallYLight, 1);
            }
            bool hit = false;
            for (int i = 0; i < nMet; i++)
            {
                int x = 42 + (i % COLS) * 58, y = 42 + (i / COLS) * 58;
                var r = new RectInt(x - 4, y - 4, 54, 54);
                if (Inp.Click && r.Contains(Inp.Mouse2)) { sel = i; hit = true; Sfx.Play("click"); }
                if (i == sel) { c.Fill(x - 4, y - 4, 54, 54, Pal.WallYLight); }
                Guests.Avatar(c, met[i].face, x + 1, y + 1);
            }
            if (nMet > 0)
            {
                var t = met[sel]; int x = 344, w = 256;
                c.Fill(x, 38, w, 254, Pal.Outline); c.Fill(x + 2, 40, w - 4, 250, Paper);
                Guests.Avatar(c, t.face, x + 10, 50);
                c.Text(u.F12, t.name, x + 64, 48, Pal.Outline, 0);
                var d = new DateTime(2026, 1, 1).AddDays(Life.N("gd:" + t.key));
                c.Text(u.F10, Lang.T("Gặp lần đầu ") + d.ToString("dd/MM/yyyy"), x + 64, 66, Pal.TealDark, 0);
                c.Text(u.F10, string.Format(Lang.T("Ghé {0} lần"), t.N), x + 64, 80, Pal.TealDark, 0);
                int y = 104;
                void Para(string head, string body)
                {
                    c.Text(u.F10, head, x + 10, y, Pal.OrangeDark, 0); y += 13;
                    foreach (var s in u.F10.Wrap(body, w - 20)) { c.Text(u.F10, s, x + 10, y, Pal.Outline, 0); y += 12; }
                    y += 6;
                }
                Para(Lang.T("Thích"), Life.N("gl:" + t.key) > 0 || t.N >= 2 ? t.likes : Lang.T("chưa rõ, ghé thêm vài lần nữa"));
                Para(Lang.T("Lần đầu nói"), t.first);
                if (Life.N("gm:" + t.key) > 0) Para(Lang.T("Nhớ nhất"), t.mem);
                if (t.gift != null && Town.Has(t.gift))
                {
                    var im = Art.Has("props/room2-" + t.gift) ? Art.Img("props/room2-" + t.gift) : null;
                    if (im != null) TopView.Blit(c, im, x + w - 30, 98, im.h <= 26 ? 2 : 1);
                    if (y < 270) Para(Lang.T("Đã tặng"), Array.Find(Town.Furn, f => f.id == t.gift).name);
                }
            }
            int hy = 300;
            foreach (var s in hints) { c.TextOutlined(u.F10, u.Fit(u.F10, s, 560), 40, hy, Pal.White, 0); hy += 14; }
            if (hints.Count == 0) c.TextOutlined(u.F10, Lang.T("Cả xóm ai cũng ghé phòng bạn rồi."), 40, hy, Pal.White, 0);
            c.TextOutlined(u.F10, Pad.On ? Lang.T("Bấm vào mặt để xem") : Lang.T("Phím hướng: chọn · Esc: đóng"), 600, 332, Pal.WallYLight, 2);
            if (frames > 2 && Inp.Click && !hit && !new RectInt(24, 8, 592, 344).Contains(Inp.Mouse2)) Close();
        }
    }
}
