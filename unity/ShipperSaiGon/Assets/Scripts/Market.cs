// Bản 2.1 "Nhà mình": Chợ Đồ Cũ, sưu tầm đồ theo bộ, kỷ vật, thuê thêm phòng. Chỉ có ở bản giờ thật.
//   Mỗi ngày phố có 6 món đồ cũ người ta đăng bán. Mua xong anh Bảy ba gác chở tới, về phòng khui kiện hàng.
//   15 bộ, mỗi bộ 6 món của một người bán: 6 tin rao là 6 mẩu chuyện nhỏ, đủ bộ thì người bán nhắn thêm và tặng giấy dán tường + gạch của bộ đó.
//   Không có hàng "hết hạn": món nào chưa mua thì bữa khác lại có người đăng. "Dặn tìm" một món: nó có mặt mỗi ngày cho tới khi mua.
//   Kỷ vật: 18 món không bán, làm được việc gì đó trong phố thì có người gửi tặng.
// Lưu trong Life: "mkd" ngày của lứa hàng đang bày, "mk0".."mk5" món (chỉ số + 1), "mkq:<mã>" phút thật hàng tới nơi, "mkn:<mã>" đã báo tới, "mk_n" số món đã mua,
//   "wish" món dặn tìm (chỉ số + 1), "mkset:<bộ>" đã đủ bộ, "rooms" số phòng thuê thêm, "wp:<phòng>" "fl:<phòng>" giấy, gạch đang dán, "pw:<i>" "pf:<i>" giấy, gạch mua lẻ,
//   "rm:<mã>" món nằm phòng nào (RoomEdit.cs), "kv:<mã>" kỷ vật đã gửi.
// Hình: cắt từ LimeZu (art/src/make_items_v21.py).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class SetDef { public string id, name, who, intro, done; }
    public class KeepDef { public string id, how, who, face, say; public int need; public Func<int> have; }

    public static class Market
    {
        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial;
        public const int SIZE = 6;                                   // mỗi ngày phố rao 6 món
        public const int WAIT_FIRST = 3, WAIT = 14, WAIT_BIG = 28;   // phút thật chờ chở tới (14 phút = 1 giờ phố); món đầu tiên tới nhanh cho biết
        public const int BIG = 500000;                               // từ giá này là đồ cồng kềnh
        public static readonly int[] RoomPrice = { 0, 2500000, 5000000, 8000000 };
        public static string App => Lang.T("Chợ Đồ Cũ");
        public static string Carrier => Lang.T("Anh Bảy ba gác");
        public const int CARRIER_ROW = 15;                           // hàng trong dải props/ban21 (15 người bán rồi tới anh Bảy)

        // ---------- 15 bộ ----------
        public static SetDef[] Sets => _Sets.V;
        static readonly Tr<SetDef[]> _Sets = new Tr<SetDef[]>(() => new[]
        {
            new SetDef { id = "nhac", name = Lang.T("Góc nhạc"), who = Lang.T("Thầy Khôi"), intro = Lang.T("Thầy Khôi dạy đàn ở lớp Nốt Đô mười hai năm. Nay thầy trả mặt bằng nên bán bớt đồ."), done = Lang.T("Cảm ơn em lấy hết đồ của thầy nghen. Thầy trả mặt bằng rồi, giờ dạy ở nhà thôi. Mấy cây đàn em cứ đánh thường, để không lâu là lạc dây đó.") },
            new SetDef { id = "tra", name = Lang.T("Góc trà"), who = Lang.T("Bà Hai Sen"), intro = Lang.T("Bà Hai Sen sắp dọn qua ở với con gái. Bộ đồ trà của ông, bà muốn để lại cho ai thích uống trà."), done = Lang.T("Con ơi, đồ trà của ông nhà bà con lấy hết rồi đó. Nhà con gái bà chật quá, để không hết. Có người xài là bà mừng rồi.") },
            new SetDef { id = "truong", name = Lang.T("Hồi đi học"), who = Lang.T("Cô Hạnh"), intro = Lang.T("Cô Hạnh sắp nghỉ hưu, trường thì dời qua chỗ mới. Đồ cũ trong lớp cô gom lại bán."), done = Lang.T("Em ơi, hôm qua học trò cũ tới dọn lớp phụ cô, có thằng Tuấn 5B nữa. Nó hỏi cái bàn của nó đâu, cô nói bán cho em rồi, nó cười quá trời.") },
            new SetDef { id = "ve", name = Lang.T("Xưởng vẽ"), who = "Nhật", intro = Lang.T("Nhật học vẽ bốn năm, ra trường đi làm văn phòng nên dọn cái phòng vẽ nhỏ."), done = Lang.T("Anh ơi, em nghỉ làm văn phòng rồi, giờ đi dạy tụi nhỏ vẽ. Đồ cũ anh cứ xài nha, em mua bộ mới rồi.") },
            new SetDef { id = "song", name = Lang.T("Miền sông nước"), who = Lang.T("Bác Ba ghe"), intro = Lang.T("Bác Ba bán ghe lên bờ ở. Đồ câu theo bác mấy chục năm, giờ hết chỗ để."), done = Lang.T("Lên bờ ở mấy bữa đầu bác ngủ không được, giờ quen rồi con. Sáng nào bác cũng ra bến ngồi, con rảnh thì ra, bác chỉ chỗ có cá.") },
            new SetDef { id = "game", name = Lang.T("Tiệm game đầu hẻm"), who = Lang.T("Anh Tín"), intro = Lang.T("Tiệm game của anh Tín đóng cửa. Con nít trong xóm vẫn hay đứng ngó vô."), done = Lang.T("Anh Tín nè em. Tiệm dẹp rồi, giờ anh đi sửa máy lạnh, tối về ăn cơm với vợ con được. Tụi nhỏ hỏi mấy cái máy đâu, anh lỡ chỉ qua phòng em rồi, thông cảm nha.") },
            new SetDef { id = "ngoai", name = Lang.T("Nhà của ngoại"), who = Lang.T("Chị Hòa"), intro = Lang.T("Chị Hòa dọn nhà của ngoại, đồ còn xài được nên đăng bán."), done = Lang.T("Em ơi, nhà ngoại giao cho người ta rồi. Mấy dì của chị nghe em mua hết đồ của ngoại nên đòi coi hình, rảnh em chụp giùm chị một tấm nha.") },
            new SetDef { id = "mo", name = Lang.T("Góc mơ mộng"), who = "Thư", intro = Lang.T("Thư sắp đi học xa, vô ký túc xá ở nên bán bớt đồ trong phòng."), done = Lang.T("Anh ơi, em vô ký túc xá rồi nè, sáu đứa một phòng, vui lắm. Đồ của em anh giữ kỹ giùm nha, em nhớ mấy bé thú bông ghê.") },
            new SetDef { id = "vuon", name = Lang.T("Vườn trong phòng"), who = Lang.T("Anh Lâm"), intro = Lang.T("Anh Lâm mê cây, mua riết ban công hết chỗ đứng, giờ phải bán bớt."), done = Lang.T("Cảm ơn em nha, ban công nhà anh có chỗ phơi đồ lại rồi, vợ anh mừng lắm. Mà hôm qua anh lỡ mua thêm chậu nữa, em đừng nói ai nha.") },
            new SetDef { id = "caphe", name = Lang.T("Quán cà phê nhỏ"), who = "Trinh", intro = Lang.T("Quán của Trinh với Hậu tới hạn trả mặt bằng nên bán lại bàn ghế với đồ trong quán."), done = Lang.T("Trinh với Hậu nè bạn. Tụi mình trả mặt bằng rồi, giờ đẩy xe bán cà phê trước cổng trường, bán buổi sáng thôi. Bữa nào chạy ngang ghé tụi mình pha cho một ly nha.") },
            new SetDef { id = "kem", name = Lang.T("Tiệm kem"), who = Lang.T("Chú Phước kem"), intro = Lang.T("Chú Phước bán kem hơn chục năm, sắp giao tiệm lại cho cô phụ việc."), done = Lang.T("Chú sang tiệm cho cô phụ việc rồi con. Kem cổ làm ngon hơn chú nữa. Con ghé nói quen chú, cổ cho thêm một viên.") },
            new SetDef { id = "choi", name = Lang.T("Phòng đồ chơi"), who = Lang.T("Anh Quân"), intro = Lang.T("Hai đứa con anh Quân lớn hết rồi. Đồ chơi để trong phòng không ai đụng tới."), done = Lang.T("Bán đồ chơi xong anh đem hình cũ ra coi với hai đứa nhỏ, tụi nó cười quá trời. Cảm ơn em mua giùm nha.") },
            new SetDef { id = "tap", name = Lang.T("Góc tập thể dục"), who = Lang.T("Anh Hùng"), intro = Lang.T("Anh Hùng mua đủ thứ máy tập, tập được mấy bữa rồi thôi. Giờ bán lại cho rộng phòng."), done = Lang.T("Dọn đồ xong phòng rộng hẳn em ơi. Giờ sáng nào anh cũng tập theo tivi, được hai tuần rồi đó. Mấy cái máy em nhớ xài nha, đừng để phơi đồ như anh.") },
            new SetDef { id = "ma", name = Lang.T("Góc nhà ma"), who = Lang.T("Chị Kiều"), intro = Lang.T("Đoàn kịch ma của chị Kiều nghỉ diễn rồi. Đạo cụ còn đầy kho nên bán bớt."), done = Lang.T("Đoàn chị rã rồi em ơi, mà mấy anh em mới ngồi lại tính dựng vở mới, lần này diễn hài. Bữa nào diễn chị nhắn em tới coi nha.") },
            new SetDef { id = "baotang", name = Lang.T("Bảo tàng tại gia"), who = Lang.T("Ông Tám Cổ"), intro = Lang.T("Ông Tám Cổ mở bảo tàng tại nhà mười năm. Giờ ông lớn tuổi, dọn dẹp không nổi nữa nên bán lại."), done = Lang.T("Đồ của ông con rước về gần hết rồi đó. Bữa nào rảnh cho ông qua phòng con ngó lại chút nghen.") },
        });
        public static int SetIdx(string set) => Array.FindIndex(Sets, s => s.id == set);

        // kind: 0 đặt trên sàn, 1 treo tường, 2 trải dưới chân
        static FurnDef It(string set, string id, string name, int price, string line, int kind = 0) => new FurnDef { id = set + "-" + id, set = set, name = name, price = price, desc = line, gift = true, wall = kind == 1, under = kind == 2 };

        static FurnDef[] Goods() => new[]
        {
            It("nhac", "piano", Lang.T("Đàn piano cũ"), 650000, Lang.T("Đàn xài ở lớp mười hai năm rồi, phím Fa hơi cứng. Ai lấy thì kêu thợ chỉnh phím lại là được.")),
            It("nhac", "trong", Lang.T("Dàn trống"), 480000, Lang.T("Dàn trống tập, còn đủ chập chõa với cặp dùi. Hàng xóm than ồn quá nên tôi bán.")),
            It("nhac", "organ", Lang.T("Đàn organ"), 320000, Lang.T("Organ cho người mới học, có sẵn điệu bolero. Học trò tôi đứa nào cũng bắt đầu từ cây này.")),
            It("nhac", "dien", Lang.T("Guitar điện"), 260000, Lang.T("Học trò gửi ba năm không tới lấy, giờ nó nhờ tôi bán giùm. Đàn còn xài tốt.")),
            It("nhac", "mic", Lang.T("Cây micro"), 90000, Lang.T("Micro còn tốt, đứng gần loa quá thì hú.")),
            It("nhac", "loa", Lang.T("Cặp loa thùng"), 220000, Lang.T("Cặp loa nặng lắm, nhớ kêu thêm người khiêng. Tiếng trầm nghe còn chắc.")),

            It("tra", "chieu", Lang.T("Chiếu cói viền đỏ"), 120000, Lang.T("Chiếu trải nhà trên. Ông nhà tôi ngồi đúng một góc nên góc đó hơi mòn."), 2),
            It("tra", "ban", Lang.T("Bàn trà gỗ mun"), 280000, Lang.T("Bàn có dấu chén nóng chùi không ra. Ai kỹ tính thì trải khăn lên.")),
            It("tra", "bonsai", Lang.T("Cây bon sai"), 350000, Lang.T("Cây này hơn hai chục tuổi, ổng uốn từ hồi còn nhỏ xíu. Tưới ít thôi, nó không chịu úng đâu.")),
            It("tra", "tranh", Lang.T("Tranh cành đào"), 150000, Lang.T("Tranh người bạn vẽ tặng ổng. Tôi không rành tranh, chỉ thấy treo lên sáng nhà."), 1),
            It("tra", "binhphong", Lang.T("Bình phong giấy"), 300000, Lang.T("Rách một ô, tôi dán lại rồi, đứng xa nhìn không ra. Để cửa sau chắn gió tốt lắm.")),
            It("tra", "vuonda", Lang.T("Vườn đá"), 420000, Lang.T("Khay đá này sáng nào ổng cũng cào, cào xong mới chịu ăn sáng. Ai mua tôi cho luôn cây cào.")),

            It("truong", "bang", Lang.T("Bảng phấn xanh"), 260000, Lang.T("Trường dời rồi, xài bảng điện tử hết. Bảng này còn viết tốt, cô tặng thêm hộp phấn.")),
            It("truong", "ban", Lang.T("Bàn học trò"), 140000, Lang.T("Mặt bàn có khắc chữ \"Tuấn 5B\". Tuấn giờ có con học lớp năm rồi.")),
            It("truong", "bancogiao", Lang.T("Bàn cô giáo"), 240000, Lang.T("Bàn cô ngồi chấm bài hai mươi bảy năm. Hộc bàn bên trái hơi kẹt, nhấc lên một chút rồi hãy kéo.")),
            It("truong", "bando", Lang.T("Bản đồ thế giới"), 110000, Lang.T("Bản đồ in năm 2003, có vài nước đổi tên rồi. Treo tường vẫn đẹp."), 1),
            It("truong", "tusach", Lang.T("Tủ sách lớp"), 320000, Lang.T("Sách học trò góp mỗi đứa một cuốn, bán chung với tủ. Cuốn nào có ghi tên thì cứ để vậy nghen.")),
            It("truong", "tusat", Lang.T("Tủ sắt cá nhân"), 180000, Lang.T("Tủ khóa mà mất chìa, cô mới nhờ thợ mở. Bên trong có một chiếc dép với trái banh xẹp, ai nhận thì cô trả.")),

            It("ve", "gia", Lang.T("Giá vẽ tranh đồi"), 180000, Lang.T("Giá vẽ còn kẹp bức tranh đồi em vẽ chưa xong. Em để luôn, ai thích thì vẽ tiếp giùm.")),
            It("ve", "dodang", Lang.T("Bức vẽ cô bán bông"), 150000, Lang.T("Em vẽ cô bán bông đầu hẻm, mới xong phần bông thì cô dọn đi chỗ khác. Thôi bán vậy luôn.")),
            It("ve", "ban", Lang.T("Bàn pha màu"), 260000, Lang.T("Bàn dính màu chùi không ra. Em học bốn năm ở cái bàn này, giờ đi làm văn phòng nên để lại.")),
            It("ve", "son", Lang.T("Mấy thùng sơn"), 80000, Lang.T("Sơn còn chừng nửa thùng. Nắp cứng lắm, phải lấy muỗng nạy.")),
            It("ve", "gom", Lang.T("Chum gốm"), 220000, Lang.T("Ba cái chum em nặn hồi học gốm. Cái giữa hơi méo, thầy cho sáu điểm.")),
            It("ve", "tranh", Lang.T("Tranh quái vật tím"), 130000, Lang.T("Con này em vẽ lúc ba giờ sáng, trước hôm nộp bài. Cả lớp cười, mà nó được điểm cao nhất."), 1),

            It("song", "can", Lang.T("Giá cần câu"), 240000, Lang.T("Ba cây cần, bán luôn cái giá. Cây dưới cùng từng kéo được con cá tra tám ký, có người làm chứng đàng hoàng."), 1),
            It("song", "ghe", Lang.T("Ghế xếp"), 110000, Lang.T("Ghế bác ngồi trên mui ghe. Vải mới thay, xếp lại kẹp nách đi được.")),
            It("song", "thungda", Lang.T("Thùng đá"), 160000, Lang.T("Thùng này đi chợ nổi với bác mười mấy năm. Nắp còn kín, nước đá để qua đêm chưa tan hết.")),
            It("song", "du", Lang.T("Dù che nắng"), 200000, Lang.T("Dù che mũi ghe. Gió lớn nhớ cụp lại, bác rớt một cây xuống sông rồi đó.")),
            It("song", "ca", Lang.T("Cá lóc ép khung"), 170000, Lang.T("Con cá đầu tiên thằng cháu bác câu được, nó đòi ép khung cho bằng được. Giờ nó mười bốn, mắc cỡ kêu bán."), 1),
            It("song", "xe", Lang.T("Xe đẩy đồ câu"), 190000, Lang.T("Xe đẩy bánh còn trơn. Chở được thùng đá, hai cây cần với một đứa nhỏ ngồi lên trên.")),

            It("game", "thung", Lang.T("Máy game thùng"), 700000, Lang.T("Máy đời cũ, nút đỏ hơi lì. Anh chỉnh rồi, khỏi bỏ xu nó cũng chạy.")),
            It("game", "dua", Lang.T("Máy đua xe"), 850000, Lang.T("Có vô lăng, có chân ga đàng hoàng. Chiều thứ bảy tụi nhỏ xếp hàng tới cửa, kỷ lục vẫn của thằng Bo.")),
            It("game", "bida", Lang.T("Bàn bi-da"), 950000, Lang.T("Nỉ mới thay năm ngoái. Nặng lắm, hồi khiêng vô tiệm anh phải tháo cánh cửa.")),
            It("game", "tv", Lang.T("Dàn máy điện tử"), 600000, Lang.T("Kèm hai tay cầm, một cái phải bấm mạnh mới ăn. Tặng mấy cái dĩa, dĩa nào trầy thì chùi lại rồi chơi.")),
            It("game", "luoi", Lang.T("Ghế lười"), 180000, Lang.T("Ghế ngồi chơi game. Ngồi xuống là làm biếng đứng dậy, anh nói trước rồi đó.")),
            It("game", "co", Lang.T("Giá cơ bi-da"), 120000, Lang.T("Giá để cơ, còn năm cây. Cây thứ sáu ai mượn thì đem trả giùm anh.")),

            It("ngoai", "tuao", Lang.T("Tủ áo cánh gương"), 520000, Lang.T("Tủ áo của ngoại. Mở ra còn mùi long não, để thoáng vài bữa là hết.")),
            It("ngoai", "banphan", Lang.T("Bàn phấn"), 380000, Lang.T("Sáng nào ngoại cũng ngồi chải đầu ở bàn này. Kiếng ố một góc, soi vẫn rõ.")),
            It("ngoai", "tuchen", Lang.T("Tủ chén"), 340000, Lang.T("Hồi nhỏ, anh chị em đứa nào cũng bị la vì mở tủ này kiếm bánh.")),
            It("ngoai", "khanren", Lang.T("Bàn trải khăn ren"), 220000, Lang.T("Khăn ren ngoại móc tay, bán chung với cái bàn. Vải ngả vàng rồi, giặt nhẹ tay thôi nha.")),
            It("ngoai", "den", Lang.T("Đèn đứng chụp đỏ"), 160000, Lang.T("Chị thay bóng mới rồi. Hồi đó ngoại thức may đồ tới khuya cũng nhờ cây đèn này.")),
            It("ngoai", "ghe", Lang.T("Cặp ghế gỗ"), 120000, Lang.T("Hai cái ghế, một cái cập kênh, kê miếng giấy dưới chân là ngồi vững.")),

            It("mo", "tham", Lang.T("Thảm tròn caro hồng"), 200000, Lang.T("Thảm em giặt sạch rồi. Ký túc xá giường tầng nên em không đem theo được."), 2),
            It("mo", "thubong", Lang.T("Bầy thú bông"), 140000, Lang.T("Ba bé bán chung, đừng tách ra tội tụi nó. Tên từng bé em ghi trên miếng băng keo dưới chân.")),
            It("mo", "bupbe", Lang.T("Búp bê tóc xanh"), 120000, Lang.T("Hồi lớp ba em cắt tóc nó xong ngồi khóc nguyên buổi. Giờ nhìn lại thấy cũng hợp.")),
            It("mo", "bongbay", Lang.T("Chùm bong bóng"), 60000, Lang.T("Bong bóng sinh nhật mười tám tuổi. Loại này lâu xì lắm á.")),
            It("mo", "daytim", Lang.T("Dây trái tim"), 70000, Lang.T("Dây treo đầu giường. Ba treo cho em, treo lệch một bên mà em để vậy luôn."), 1),
            It("mo", "hoahong", Lang.T("Bình hoa hồng phấn"), 90000, Lang.T("Hoa giả nên khỏi tưới nha. Mẹ em tưới một tháng rồi mới biết.")),

            It("vuon", "co", Lang.T("Cây cọ cảnh"), 180000, Lang.T("Cây cao quá, đụng trần nhà anh rồi. Nhà ai trần cao thì rước nó giùm.")),
            It("vuon", "leo", Lang.T("Trầu bà leo"), 160000, Lang.T("Cắt một nhánh cắm ly nước là ra cây nữa. Anh lỡ cắm hai chục ly.")),
            It("vuon", "xuongrong", Lang.T("Bầy xương rồng"), 140000, Lang.T("Hai tuần tưới một lần, quên cũng không sao. Lúc bưng nhớ mang bao tay.")),
            It("vuon", "kehoa", Lang.T("Kệ hoa hai tầng"), 320000, Lang.T("Bán kệ kèm hoa. Vợ anh nói trong nhà chỉ được giữ một thứ, kệ hoa hoặc anh.")),
            It("vuon", "cattron", Lang.T("Bụi cây cắt tròn"), 210000, Lang.T("Bụi này anh tự tỉa. Lố tay mấy lần nên giờ nó nhỏ hơn hồi mới mua.")),
            It("vuon", "bang", Lang.T("Cây bàng Singapore"), 230000, Lang.T("Để chỗ sáng rồi đừng dời nữa. Cây này dời chỗ là rụng lá liền.")),

            It("caphe", "quay", Lang.T("Quầy pha cà phê"), 650000, Lang.T("Quầy tụi mình tự đóng, bán kèm máy pha. Máy kêu hơi to mà cà phê ra thơm lắm.")),
            It("caphe", "banh", Lang.T("Tủ bánh ngọt"), 380000, Lang.T("Đèn trong tủ còn sáng. Mấy cái bánh là bánh mẫu, đừng ăn nha bạn.")),
            It("caphe", "ban", Lang.T("Bàn caro hai ghế"), 260000, Lang.T("Bàn này sát cửa sổ nên khách hay giành. Có một cặp cầu hôn ngay bàn này luôn.")),
            It("caphe", "bang", Lang.T("Bảng phấn ghi món"), 120000, Lang.T("Chữ trên bảng là mình viết đó. Anh Hậu không cho xóa nên để nguyên vậy bán luôn."), 1),
            It("caphe", "open", Lang.T("Bảng OPEN"), 90000, Lang.T("Bảng treo cửa. Ngày cuối tụi mình quên lật lại, sáng ra có hai người khách đứng chờ."), 1),
            It("caphe", "giatreo", Lang.T("Giá treo ly"), 80000, Lang.T("Giá treo ly gắn tường, gãy một móc. Chắc có ai đem treo áo khoác."), 1),

            It("kem", "quay", Lang.T("Tủ kem bốn vị"), 620000, Lang.T("Tủ còn lạnh ngon lành. Hồi chú mới mở tiệm có mỗi vị dừa mà khách xếp hàng.")),
            It("kem", "oc", Lang.T("Cây kem khổng lồ"), 240000, Lang.T("Cây kem treo trước tiệm. Trời nắng tụi con nít đứng ngó, chờ coi nó có chảy không."), 1),
            It("kem", "bang", Lang.T("Bảng giá kem"), 100000, Lang.T("Bảng ghi giá năm 2012. Khách cũ nhìn vô là đòi trả đúng giá đó."), 1),
            It("kem", "muong", Lang.T("Cái muỗng bự"), 90000, Lang.T("Muỗng để trưng thôi, đừng có múc. Hồi đó có người hỏi mua về xúc cơm."), 1),
            It("kem", "ban", Lang.T("Bàn kem hai ghế"), 230000, Lang.T("Hồi đó mấy cặp học trò kêu một ly hai muỗng. Giờ có cặp dắt con quay lại ngồi đúng bàn này.")),
            It("kem", "ke", Lang.T("Kệ ốc quế"), 260000, Lang.T("Kệ cắm bánh ốc quế, còn dính hai cây mẫu. Coi chừng mèo gặm.")),

            It("choi", "tau", Lang.T("Tàu lửa đồ chơi"), 150000, Lang.T("Tàu chạy pin, thiếu một toa. Toa đó rớt sau tủ lạnh từ hồi thằng lớn học lớp một.")),
            It("choi", "nha", Lang.T("Nhà đồ chơi"), 380000, Lang.T("Trong nhà có đủ bàn ghế nhỏ xíu. Con gái anh mười sáu rồi, nó kêu ba bán đi cho đỡ chật.")),
            It("choi", "tham", Lang.T("Thảm đường phố"), 240000, Lang.T("Thảm in đường phố, để xe hơi nhỏ lên chạy được. Có chỗ dính kẹo, giặt hai nước chưa ra."), 2),
            It("choi", "hiepsi", Lang.T("Hai chàng hiệp sĩ"), 130000, Lang.T("Hồi nhỏ thằng con anh sợ ma, có hai ông này đứng canh cửa nó mới chịu ngủ.")),
            It("choi", "dan", Lang.T("Đàn đồ chơi"), 110000, Lang.T("Đàn kêu đúng một bài. Bài đó chắc anh nghe cả ngàn lần rồi, giờ nhường em.")),
            It("choi", "xe", Lang.T("Bộ xe hơi nhỏ"), 90000, Lang.T("Ba chiếc xe nhỏ. Đi chân không trong nhà thì coi chừng, anh đạp trúng hoài.")),

            It("tap", "chay", Lang.T("Máy chạy bộ"), 780000, Lang.T("Máy mới chạy đúng bốn lần, còn lại để phơi đồ. Nên máy còn mới lắm.")),
            It("tap", "bao", Lang.T("Bao cát"), 260000, Lang.T("Bao cát anh ít xài, da còn láng. Đấm mạnh quá nhà dưới lên hỏi thăm đó.")),
            It("tap", "ta", Lang.T("Kệ tạ tay"), 240000, Lang.T("Đủ cỡ từ một ký tới mười ký. Mấy cục một ký hơi trầy, mấy cục kia còn y nguyên.")),
            It("tap", "ghe", Lang.T("Ghế đẩy tạ"), 420000, Lang.T("Ghế đẩy tạ mà anh nằm coi điện thoại là chính. Nệm êm, khỏi chê.")),
            It("tap", "bong", Lang.T("Bóng tập"), 90000, Lang.T("Ngồi làm việc cũng được. Con anh tưởng banh, nó đá bể cái bình của mẹ nó rồi.")),
            It("tap", "ro", Lang.T("Rổ bóng treo tường"), 150000, Lang.T("Vặn hai con ốc là treo được. Vò giấy ném cũng ghiền lắm."), 1),

            It("ma", "hom", Lang.T("Hòm có người ở"), 450000, Lang.T("Đạo cụ vở ma của đoàn chị. Bộ xương nằm trong đó diễn đủ hai trăm suất, chưa trễ suất nào.")),
            It("ma", "tv", Lang.T("TV sọc nhiễu"), 180000, Lang.T("TV không bắt được đài nào, mở lên chỉ có sọc. Mở ban đêm coi cũng có không khí lắm.")),
            It("ma", "sach", Lang.T("Sách bùa"), 160000, Lang.T("Bìa thì ghê vậy thôi, bên trong bác bảo vệ chép công thức nấu chè. Đọc lớn tiếng cũng không sao.")),
            It("ma", "guong", Lang.T("Gương soi không thấy mình"), 140000, Lang.T("Gương đạo cụ, soi không thấy mình đâu. Được cái khỏi lo tóc tai."), 1),
            It("ma", "bi", Lang.T("Bầy bí cười"), 110000, Lang.T("Bốn trái bí bằng mút, nhẹ hều. Trái cười tươi nhất đóng vai ác.")),
            It("ma", "matna", Lang.T("Ba cái mặt nạ"), 130000, Lang.T("Cái trắng là của chị đeo. Nóng lắm, diễn xong gỡ ra tóc ướt nhẹp."), 1),

            It("baotang", "basung", Lang.T("Bộ xương ba sừng"), 2400000, Lang.T("Ông ráp từ ba trăm miếng thạch cao, hết hai mùa mưa. Còn dư một miếng, không biết của khúc nào.")),
            It("baotang", "codai", Lang.T("Bộ xương cổ dài"), 3200000, Lang.T("Con này đứng giữa bảo tàng, ai vô cũng ngước lên. Muốn rước thì về đo trần nhà trước nghen.")),
            It("baotang", "tranh", Lang.T("Tranh cô cười mỉm chi"), 600000, Lang.T("Tranh chép thôi, nói thiệt luôn. Mà lạ, đứng góc nào cũng thấy cổ dòm mình."), 1),
            It("baotang", "binh", Lang.T("Bình cổ trên bệ"), 520000, Lang.T("Ông đào được sau vườn. Đem đi hỏi, người ta nói chắc của ông cố nhà ông để quên.")),
            It("baotang", "buom", Lang.T("Khung bướm"), 380000, Lang.T("Bướm giấy đó, cháu ngoại ông xếp. Bướm thiệt thì để nó bay ngoài vườn."), 1),
            It("baotang", "tuong", Lang.T("Tượng đá"), 700000, Lang.T("Tượng ai thì ông cũng không rõ. Khách hỏi, ông nói đại là người gác cửa.")),
        };

        // ---------- kỷ vật ----------
        static FurnDef Kv(string id, string name, string desc, int kind = 0) => new FurnDef { id = "kv-" + id, set = "kv", name = name, desc = desc, gift = true, wall = kind == 1, under = kind == 2 };
        static FurnDef[] KeepGoods() => new[]
        {
            Kv("cup100", Lang.T("Cúp 100 đơn"), Lang.T("Giao Lẹ gửi tặng. Nhỏ bằng bàn tay mà cầm nặng ghê.")),
            Kv("thang", Lang.T("Ảnh shipper của tháng"), Lang.T("Ảnh treo ở văn phòng Giao Lẹ một tháng, tóc tai hơi rối."), 1),
            Kv("cup1000", Lang.T("Cúp pha lê 1000 đơn"), Lang.T("Để chỗ có nắng là nó lấp lánh cả góc phòng.")),
            Kv("camap", Lang.T("Tranh cá mập"), Lang.T("Chú Tư Râu cho. Treo lên nhìn cũng ngầu."), 1),
            Kv("duoica", Lang.T("Đuôi cá vàng"), Lang.T("Ông Sáu Câu tặng, đặt trên bệ đàng hoàng.")),
            Kv("toroi", Lang.T("Tờ rơi tìm mèo"), Lang.T("Tờ rơi Dì Nga in bữa mèo đi lạc, chưa kịp dán."), 1),
            Kv("chao", Lang.T("Giá treo nồi chảo"), Lang.T("Cô Út cho, cô qua đóng đinh giùm luôn."), 1),
            Kv("mayquay", Lang.T("Máy quay cũ"), Lang.T("Anh Phúc cho lại. Máy không quay được nữa mà nhìn vẫn ngầu.")),
            Kv("huychuong", Lang.T("Khung huy chương"), Lang.T("Khung Anh Tư Cờ Caro đóng cho, treo mấy cái huy chương đua."), 1),
            Kv("tau", Lang.T("Tàu điện mô hình"), Lang.T("Quà của ga Sao Mai cho khách đi tàu nhiều.")),
            Kv("leu", Lang.T("Căn lều xanh"), Lang.T("Lều của chú Năm Lều. Dựng trong phòng nằm chơi cũng được.")),
            Kv("ma", Lang.T("Con ma vải vá"), Lang.T("Bà Bảy may bằng drap cũ, vá hai miếng.")),
            Kv("chiakhoa", Lang.T("Móc chìa khóa"), Lang.T("Dì Nga cho. Treo ngay cửa, sáng khỏi lục túi kiếm chìa."), 1),
            Kv("anhkhach", Lang.T("Bảng hình khách ghé"), Lang.T("Bảng ghim hình Dì Nga cho. Ai ghé phòng chơi cũng có hình ở đây."), 1),
            Kv("bonghoa", Lang.T("Ba bình hoa bi"), Lang.T("Sạp hoa đầu hẻm cắm tặng, để hoài không héo.")),
            Kv("khunglongbong", Lang.T("Khủng long nằm ngủ"), Lang.T("Quà của hội chợ đêm. Con khủng long nằm ngủ, bụng mềm lắm.")),
            Kv("ghenoel", Lang.T("Ghế ông Noel"), Lang.T("Ông Noel để lại, sang năm ghé ngồi tiếp.")),
            Kv("diorama", Lang.T("Ba sừng mẹ con"), Lang.T("Ông Tám Cổ cho. Món này ông không bán cho ai.")),
            Kv("hoca", Lang.T("Hồ cá lớn"), Lang.T("Ông Sáu Câu cho. Nuôi được tám con, câu ở sông với ở hồ đem về thả.")),
            Kv("danhac", Lang.T("Đàn hạc vàng"), Lang.T("Thầy Khôi cho. Rê tay ngang qua là cả dãy dây kêu.")),
            Kv("thammeo", Lang.T("Thảm tròn cho mèo"), Lang.T("Dì Nga ráp bằng vải vụn. Có chỗ nằm êm nên mèo hàng xóm ghé thường hơn."), 2),
            Kv("cuccu", Lang.T("Đồng hồ cúc cu"), Lang.T("Mấy giờ thì kêu mấy tiếng. Khuya thì không kêu."), 1),
            Kv("tranhbien", Lang.T("Tranh hoàng hôn"), Lang.T("Biển lúc mặt trời gần lặn. Ông Sáu Câu mua hồi đi ghe ra tới cửa biển."), 1),
            Kv("hopnhac", Lang.T("Hộp nhạc ngựa quay"), Lang.T("Dì Nga cho. Vặn dây cót là ngựa chạy vòng vòng.")),
            Kv("husoi", Lang.T("Hũ sỏi"), Lang.T("Năm chục viên sỏi với hai cục đá lớn. Bày ra là chơi được ô ăn quan.")),
            Kv("dai", Lang.T("Radio cũ"), Lang.T("Cái radio bắt được đúng một đài. Bảy giờ tối có chương trình Thư Khuya.")),
            Kv("vongco", Lang.T("Hộp vòng cổ"), Lang.T("Tám cái vòng cổ đủ màu, cái nào cũng có chuông. Mèo nhà My không chịu đeo.")),
            Kv("denquay", Lang.T("Đèn quay phim"), Lang.T("Duy cho. Chiếu vô góc nào là góc đó sáng trưng.")),
            Kv("ongnhom", Lang.T("Ống nhòm cũ"), Lang.T("Chú Năm Lều gửi. Ngó qua nó thấy thêm được nhiều ngôi sao mờ.")),
            Kv("tranhsao", Lang.T("Tranh đêm đầy sao"), Lang.T("Anh Phúc đóng khung tặng. Sao trong tranh to bằng cái dĩa."), 1),
            Kv("binhtuoi", Lang.T("Bình tưới của Cô Út"), Lang.T("Cô Út tưới rau bằng nó mười mấy năm. Vòi hơi nghẹt một bên.")),
            Kv("dendong", Lang.T("Đèn bão đồng"), Lang.T("Dì Nga cho luôn. Đèn này dì thắp trên sân thượng mấy bữa cúp điện.")),
        };

        public static KeepDef[] Keeps => _Keeps.V;
        static readonly Tr<KeepDef[]> _Keeps = new Tr<KeepDef[]>(() => new[]
        {
            new KeepDef { id = "kv-cup100", need = 100, have = () => Life.N("del"), how = Lang.T("Giao đủ 100 đơn"), who = Lang.T("App Giao Lẹ"), say = Lang.T("Chúc mừng bạn giao được đơn thứ 100! Giao Lẹ gửi bạn cái cúp nhỏ làm kỷ niệm nha.") },
            new KeepDef { id = "kv-thang", need = 300, have = () => Life.N("del"), how = Lang.T("Giao đủ 300 đơn"), who = Lang.T("App Giao Lẹ"), say = Lang.T("Tháng rồi hình bạn được treo ở văn phòng đó. Giờ qua tháng mới, tụi mình gửi hình về cho bạn giữ nha.") },
            new KeepDef { id = "kv-cup1000", need = 1000, have = () => Life.N("del"), how = Lang.T("Giao đủ 1000 đơn"), who = Lang.T("App Giao Lẹ"), say = Lang.T("Đơn thứ 1000 rồi bạn ơi! Giao Lẹ gửi bạn cái cúp pha lê, cảm ơn bạn chạy với tụi mình lâu vậy nha.") },
            new KeepDef { id = "kv-camap", need = 30, have = () => Life.N("fish_total"), how = Lang.T("Câu được 30 con cá"), who = Lang.T("Chú Tư Râu"), face = "tu-rau", say = Lang.T("Chú dọn ghe thấy tấm hình cá mập này, con lấy về treo chơi đi.") },
            new KeepDef { id = "kv-duoica", need = 15, have = () => FishBook.Count(), how = Lang.T("Ghi 15 loài vào sổ cá"), who = Lang.T("Ông Sáu Câu"), say = Lang.T("Ông có cái đuôi cá bằng đồng, để trong tủ hoài cũng vậy. Con mê câu cá, ông cho con đó.") },
            new KeepDef { id = "kv-toroi", need = 1, have = () => Life.N("cat_found"), how = Lang.T("Tìm được một con mèo đi lạc"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Bữa con đi kiếm mèo, dì có in tờ này tính đem dán. Chưa kịp dán thì nó về rồi. Con giữ làm kỷ niệm đi.") },
            new KeepDef { id = "kv-chao", need = 8, have = () => Kitchen.known.Count, how = Lang.T("Nấu được 8 món khác nhau"), who = Lang.T("Cô Út"), face = "co-ut", say = Lang.T("Cô mới mua cái giá treo khác, cái này còn xài tốt lắm. Con đem về treo nồi chảo cho gọn bếp.") },
            new KeepDef { id = "kv-mayquay", need = 10, have = () => Life.N("photo_spots"), how = Lang.T("Trang Góc Phố mua 10 tấm hình"), who = Lang.T("Anh Phúc"), face = "phuc", say = Lang.T("Cái máy quay này của anh hư rồi mà bỏ thì tiếc. Em lấy về chưng trong phòng đi, nhìn cũng được lắm.") },
            new KeepDef { id = "kv-huychuong", need = 3, have = Medals, how = Lang.T("Có huy chương đua ở 3 khu"), who = Lang.T("Anh Tư Cờ Caro"), say = Lang.T("Tui mới đóng cái khung nè, ông bỏ mấy cái huy chương vô treo lên đi. Để trong hộc tủ hoài uổng lắm.") },
            new KeepDef { id = "kv-tau", need = 15, have = () => Life.N("metro_rides"), how = Lang.T("Đi tàu điện 15 chuyến"), who = Lang.T("Ga Sao Mai"), say = Lang.T("Cảm ơn quý khách thường xuyên đi tàu điện. Nhà ga xin gửi tặng quý khách mô hình đoàn tàu làm kỷ niệm.") },
            new KeepDef { id = "kv-leu", need = 2, have = () => Life.N("camp_nights"), how = Lang.T("Ngủ lại hồ 2 đêm rằm"), who = Lang.T("Chú Năm Lều"), face = "nam-leu", say = Lang.T("Chú dư cái lều này, con lấy đi. Không lên hồ được thì dựng trong phòng nằm chơi cũng vui.") },
            new KeepDef { id = "kv-ma", need = 8, have = () => GhostAlbum.Count, how = Lang.T("Chụp được 8 con ma"), who = Lang.T("Bà Bảy"), face = "ba-bay", say = Lang.T("Bà rảnh nên may con ma bằng drap cũ nè, con đem về để đầu giường chơi.") },
            new KeepDef { id = "kv-chiakhoa", need = 4, have = () => Life.N("rent_good"), how = Lang.T("Đóng trọ đúng hẹn 4 kỳ liền"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Con đóng tiền trọ lúc nào cũng đúng hẹn, dì đỡ phải nhắc. Dì mua cho con cái móc chìa khóa nè, treo ngay cửa cho khỏi kiếm.") },
            new KeepDef { id = "kv-anhkhach", need = 12, have = () => Guests.Met, how = Lang.T("12 người đã ghé phòng"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Phòng con dạo này đông vui ha. Dì có tấm bảng ghim hình để không, con lấy về dán hình bạn bè đi.") },
            new KeepDef { id = "kv-bonghoa", need = 8, have = () => Life.N("hoa"), how = Lang.T("Trồng được 8 bó hoa"), who = Lang.T("Sạp hoa đầu hẻm"), say = Lang.T("Bông con trồng khách khen quá trời. Cô cắm cho con ba bình nè, đem về phòng chưng đi.") },
            new KeepDef { id = "kv-khunglongbong", need = 15, have = () => Life.N("hc_choi"), how = Lang.T("Chơi 15 ván ở hội chợ đêm"), who = Lang.T("Hội chợ đêm"), say = Lang.T("Bạn chơi bên mình hoài nên tụi mình tặng bạn con khủng long này nha. Nhớ ghé nữa đó.") },
            new KeepDef { id = "kv-hoca", need = 10, have = () => FishBook.Count(), how = Lang.T("Ghi 10 loài vào sổ cá"), who = Lang.T("Ông Sáu Câu"), say = Lang.T("Ông còn cái hồ kiếng bỏ không sau nhà, con lấy về đi. Câu được con nào đẹp thì để lại nuôi.") },
            new KeepDef { id = "kv-danhac", need = 10, have = () => Songs.Known, how = Lang.T("Thuộc 10 bài trên đàn phím"), who = Lang.T("Thầy Khôi"), say = Lang.T("Thầy có cây đàn hạc mua hồi còn trẻ, giờ tay đau không gảy nữa. Để không thì uổng, em đem về chơi đi.") },
            new KeepDef { id = "kv-thammeo", need = 8, have = () => CatGuest.Met, how = Lang.T("8 con mèo hàng xóm đã ghé"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Mèo hàng xóm qua phòng con hoài ha. Dì may cái thảm bằng vải vụn nè, con trải cho tụi nó nằm.") },
            new KeepDef { id = "kv-cuccu", need = 5, have = () => Life.N("oq_w"), how = Lang.T("Thắng 5 ván ô ăn quan"), who = Lang.T("Ông Sáu"), face = "ong-sau", say = Lang.T("Ông mới sửa lại cái đồng hồ cúc cu, con đem về treo đi. Bữa nào rảnh chơi ô ăn quan với ông nữa nghen.") },
            new KeepDef { id = "kv-tranhbien", need = 10, have = () => Life.N("hc_tha"), how = Lang.T("Thả 10 con cá về sông"), who = Lang.T("Ông Sáu Câu"), say = Lang.T("Ông có tấm tranh biển mua hồi còn đi ghe, con thích thì đem về treo.") },
            new KeepDef { id = "kv-hopnhac", need = 6, have = () => Gallery.given.Count, how = Lang.T("Tặng tranh tự vẽ cho 6 người"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Con tặng tranh cho bà con hoài, dì cũng có cái này cho con nè. Hộp nhạc đó, vặn dây cót là nó chạy.") },
            new KeepDef { id = "kv-husoi", need = 1, have = () => Life.N("oq_n"), how = Lang.T("Chơi ô ăn quan với khách ghé phòng"), who = Lang.T("Bé Na"), face = "be-na", say = Lang.T("Chú có chơi ô ăn quan hả chú? Con lượm sỏi ngoài sân, rửa sạch rồi bỏ vô hũ nè. Chú cất ở nhà, bữa nào con qua chơi.") },
            new KeepDef { id = "kv-dai", need = 3, have = () => Game.I == null ? 0 : Game.I.day, how = Lang.T("Ở trọ được 3 ngày"), who = Lang.T("Ông Sáu"), face = "ong-sau", say = Lang.T("Ông mới dọn nhà, có cái radio cũ còn nghe được, con lấy về xài đi. Tối có chương trình đọc thư, nghe cũng vui.") },
            new KeepDef { id = "kv-vongco", need = 2, have = () => Cats.Adopted, how = Lang.T("Nuôi 2 con mèo"), who = "My", face = "my", say = Lang.T("Em mua nguyên hộp vòng cổ mà mèo nhà em không chịu đeo. Anh lấy cho mấy bé nhà anh đi, để không uổng lắm.") },
            new KeepDef { id = "kv-denquay", need = RoomPost.FANS, have = () => RoomPost.Fans, how = Lang.T("200 người theo dõi trên Góc Phố"), who = "Duy", face = "duy", say = Lang.T("Dạo này em thấy anh đăng hình hoài. Em dư cây đèn quay phim nè, anh lấy về chụp cho sáng.") },
            new KeepDef { id = "kv-ongnhom", need = 5, have = () => Sky.Count, how = Lang.T("Nhận ra 5 chòm sao trên sân thượng"), who = Lang.T("Chú Năm Lều"), face = "nam-leu", say = Lang.T("Nghe nói con mê ngắm sao. Chú có cái ống nhòm cũ, con lấy mà ngó, thấy được nhiều sao hơn đó.") },
            new KeepDef { id = "kv-tranhsao", need = 12, have = () => Sky.Count, how = Lang.T("Nhận ra 12 chòm sao trên sân thượng"), who = Lang.T("Anh Phúc"), face = "phuc", say = Lang.T("Nghe em mê ngắm sao, anh đóng khung cho em tấm này nè. Treo trong phòng đẹp lắm.") },
            new KeepDef { id = "kv-binhtuoi", need = 20, have = () => Life.N("vh_n"), how = Lang.T("Hái 20 lần trên sân thượng"), who = Lang.T("Cô Út"), face = "co-ut", say = Lang.T("Cô mua bình tưới mới rồi, cái cũ này cho con. Vòi hơi nghẹt một bên mà tưới còn tốt.") },
            new KeepDef { id = "kv-dendong", need = 2, have = () => Life.N("cd_roof"), how = Lang.T("Ngồi sân thượng 2 bữa cúp điện"), who = Lang.T("Dì Nga"), face = "di-nga", say = Lang.T("Cây đèn bão bữa cúp điện đó, dì cho con luôn. Để sẵn trong phòng, lỡ cúp nữa thì có mà thắp.") },
            new KeepDef { id = "kv-ghenoel", need = 1, have = () => Life.Has("d:santa_photo") ? 1 : 0, how = Lang.T("Chụp hình với ông Noel"), who = Lang.T("Ông Noel Bảy Râu"), face = "noel", say = Lang.T("Hô hô, xong mùa Noel rồi, ông để lại cái ghế cho con ngồi. Sang năm ông ghé thì cho ông ngồi ké.") },
            new KeepDef { id = "kv-diorama", need = 15, have = () => SetsDone, how = Lang.T("Sưu tầm đủ 15 bộ đồ cũ"), who = Lang.T("Ông Tám Cổ"), say = Lang.T("Bộ ba sừng mẹ con này ông giữ lại, tính không bán cho ai. Mà thấy con mê đồ cũ thiệt, thôi ông cho con luôn.") },
        });
        static int Medals() { int n = 0; foreach (var m in Maps.All) if (Life.N("rc_medal:" + m.id) > 0) n++; return n; }

        // ---------- nối vô danh sách đồ của phòng ----------
        /// <summary>Town.All = đồ cũ của các bản trước + đồ chợ + kỷ vật (chỉ nối thêm ở cuối)</summary>
        public static FurnDef[] With(FurnDef[] old)
        {
            var l = new List<FurnDef>(old);
            int[] fx = { 90, 222, 480, 552, 120, 516 }, fy = { 198, 204, 198, 252, 312, 318 }; // chỗ mặc định trên sàn; đụng món khác thì Room.Place tự dời
            int[] wx = { 174, 486, 60, 420 };
            string set = null; int nf = 0, nw = 0;
            void Add(FurnDef f)
            {
                if (f.set != set) { set = f.set; nf = nw = 0; }
                if (f.wall) { f.x = wx[nw % 4]; f.y = 102; nw++; } else if (f.under) { f.x = 336; f.y = 300; } else { f.x = fx[nf % 6]; f.y = fy[nf % 6]; nf++; }
                l.Add(f);
            }
            foreach (var f in Goods()) Add(f);
            foreach (var f in KeepGoods()) Add(f);
            foreach (var f in Roof.Goods()) Add(f); // sáu chậu bông trồng trên sân thượng (SanThuong.cs)
            l.AddRange(Gallery.Defs()); // tranh mình vẽ (Ve.cs)
            foreach (var f in Le.Goods()) Add(f); // bộ đồ mỗi lễ (LeTem.cs)
            return l.ToArray();
        }

        public static FurnDef[] Items => _Items.V;
        static readonly Tr<FurnDef[]> _Items = new Tr<FurnDef[]>(() => Array.FindAll(Town.All, Sold));
        /// <summary>đồ rao bán ở Chợ Đồ Cũ: có người bán, có bộ. Kỷ vật (kv), chậu sân thượng (st), đồ lễ (le-) thì không</summary>
        public static bool Sold(FurnDef f) => f.set != null && f.set != "kv" && f.set != "st" && !Le.IsSet(f.set);
        public static FurnDef[] OfSet(string set) => Array.FindAll(Town.All, f => f.set == set);
        public static FurnDef Def(string id) => Town.Def(id);
        public static KeepDef Keep(string id) => Array.Find(Keeps, k => k.id == id);
        public static int Own(string set) { int n = 0; foreach (var f in Town.All) if (f.set == set && Town.Has(f.id)) n++; return n; }
        public static bool Full(string set) => Own(set) >= 6;
        public static int SetsDone { get { int n = 0; foreach (var s in Sets) if (Full(s.id)) n++; return n; } }
        public static int Owned { get { int n = 0; foreach (var f in Items) if (Town.Has(f.id)) n++; return n; } }
        public static int KeepsOwned { get { int n = 0; foreach (var k in Keeps) if (Town.Has(k.id)) n++; return n; } }

        // ---------- lứa hàng mỗi ngày ----------
        public static FurnDef Slot(int i) { int k = Life.N("mk" + i) - 1; return k >= 0 && k < Items.Length ? Items[k] : null; }
        public static FurnDef Wish { get { int k = Life.N("wish") - 1; return k >= 0 && k < Items.Length ? Items[k] : null; } }
        public static void SetWish(FurnDef f) { Life.Set("wish", f == null ? 0 : Array.IndexOf(Items, f) + 1); Life.Set("wish_told", 0); }
        public static bool Coming(string id) => Life.N("mkq:" + id) > 0;

        public static void Plan(Game g)
        {
            if (!On(g) || Life.N("mkd") == g.day) return;
            var it = Items; var last = new HashSet<int>(); for (int i = 0; i < SIZE; i++) last.Add(Life.N("mk" + i) - 1);
            var pool = new List<int>(); for (int i = 0; i < it.Length; i++) if (!Town.Has(it[i].id) && !Coming(it[i].id)) pool.Add(i);
            var pick = new List<int>();
            int w = Life.N("wish") - 1;
            if (w >= 0 && pool.Remove(w))
            {
                pick.Add(w);
                if (Life.N("wish_told") == 0) { Life.Set("wish_told", 1); g.ui.Notify(string.Format(Lang.T("Món bạn dặn có người đăng bán rồi: {0}. Tụi mình giữ cho bạn, khi nào tiện thì vô mua."), it[w].name), App); }
            }
            else if (w >= 0) SetWish(null);
            float W(int i) => (last.Contains(i) ? .12f : 1) * (1 + .3f * Mathf.Min(5, Own(it[i].set))); // bữa trước mới rao thì nghỉ; bộ đang gom dở thì hay gặp hơn
            void Take(Predicate<int> ok, int n)
            {
                for (; n > 0; n--)
                {
                    float sum = 0; foreach (int i in pool) if (ok(i)) sum += W(i);
                    if (sum <= 0) return;
                    float r = UnityEngine.Random.value * sum; int got = -1;
                    foreach (int i in pool) if (ok(i)) { got = i; if ((r -= W(i)) <= 0) break; }
                    pool.Remove(got); pick.Add(got);
                }
            }
            Take(i => it[i].price <= 150000, 2); Take(i => it[i].price > 150000 && it[i].price <= 350000, 2); Take(i => true, SIZE - pick.Count);
            for (int i = 0; i < SIZE; i++) Life.Set("mk" + i, i < pick.Count ? pick[i] + 1 : 0);
            Life.Set("mkd", g.day);
        }

        /// <summary>null = mua được; không thì lý do</summary>
        public static string Buy(Game g, FurnDef f)
        {
            if (Town.Has(f.id) || Coming(f.id)) return Lang.T("Món này mua rồi");
            if (g.money < f.price) return Lang.T("Không đủ tiền");
            g.money -= f.price;
            Send(f.id, Life.Add("mk_n") == 1 ? WAIT_FIRST : f.price >= BIG ? WAIT_BIG : WAIT);
            if (Wish == f) SetWish(null);
            Sfx.Play("cash");
            return null;
        }

        // ---------- hàng đang chở, hàng để trước cửa ----------
        public static void Send(string id, int min) { Life.Set("mkq:" + id, RealTime.Min + min); Life.Set("mkn:" + id, 0); }
        public static int Left(string id)
        {
            int at = Life.N("mkq:" + id), m = at - RealTime.Min;
            if (m > WAIT_BIG + 2) { Life.Set("mkq:" + id, RealTime.Min + WAIT); m = WAIT; } // máy vừa chỉnh lùi giờ: đừng bắt chờ cả ngày
            return Mathf.Max(0, m);
        }
        public static List<FurnDef> Queue()
        {
            var l = new List<FurnDef>(); foreach (var f in Town.All) if (f.set != null && Coming(f.id)) l.Add(f);
            l.Sort((a, b) => Life.N("mkq:" + a.id).CompareTo(Life.N("mkq:" + b.id)));
            return l;
        }
        public static List<FurnDef> Boxes() { var l = Queue(); l.RemoveAll(f => Left(f.id) > 0); return l; }
        /// <summary>khui xong: món thành của mình</summary>
        public static void Take(FurnDef f) { Life.Set("mkq:" + f.id, 0); Life.Set("mkn:" + f.id, 0); Town.furn.Add(f.id); }

        static string Names(List<FurnDef> l) { string s = ""; for (int i = 0; i < l.Count && i < 3; i++) s += (i > 0 ? ", " : "") + (i > 0 ? Low(l[i].name) : l[i].name); return l.Count > 3 ? s + string.Format(Lang.T(" và {0} món nữa"), l.Count - 3) : s; }
        public static string Low(string s) => s.Length < 2 || char.IsUpper(s[1]) ? s : char.ToLower(s[0]) + s.Substring(1);

        static float t;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => t = 0;

        public static void Tick(Game g)
        {
            if (!On(g) || g.ui.modal != null || g.ui.minigame != null) return;
            t -= Film.Dt; if (t > 0) return; t = 1.2f;
            Step(g);
        }
        public static void Step(Game g)
        {
            Plan(g); Hello(g); KeepTick(g); Dai.Tick(g); Roof.Tick(g); ChinChan.Tick(g);
            var fresh = Boxes(); fresh.RemoveAll(f => Life.N("mkn:" + f.id) > 0);
            if (fresh.Count == 0) return;
            foreach (var f in fresh) Life.Set("mkn:" + f.id, 1);
            if (g.home != null) { Sfx.Play("click"); g.ui.Toast(Lang.T("Có hàng nè em: ") + Names(fresh)); g.home.Refresh(); }
            else g.ui.Notify(string.Format(Lang.T("Anh để hàng trước cửa phòng em rồi nha: {0}."), Names(fresh)), Carrier);
        }

        /// <summary>mở lại game: hàng tới lúc đi vắng</summary>
        public static Guests.Row AwayRow(Game g)
        {
            if (!On(g)) return null;
            var l = Boxes(); l.RemoveAll(f => Life.N("mkn:" + f.id) > 0);
            if (l.Count == 0) return null;
            foreach (var f in l) Life.Set("mkn:" + f.id, 1);
            return new Guests.Row { icon = "props/kien21", title = Carrier, text = string.Format(Lang.T("Hàng em mua tới rồi, anh để trước cửa: {0}."), Names(l)) };
        }

        // lời nhắn đầu tiên về chợ (ván mới: giao được ba đơn, bản lưu cũ: Game.RtWelcome)
        static void Hello(Game g)
        {
            if (Life.N("mk_hi") > 0 || Life.N("del") < 3) return;
            Life.Set("mk_hi", 1);
            g.ui.Notify(Lang.T("Con cần sắm đồ thì vô Chợ Đồ Cũ nghen. Bà con dọn nhà đăng bán hoài, rẻ mà còn xài tốt."), Lang.T("Dì Nga"));
        }

        // đủ điều kiện thì có người gửi kỷ vật tới, mỗi lần một món cho khỏi dồn
        static void KeepTick(Game g)
        {
            foreach (var k in Keeps)
            {
                if (Life.N("kv:" + k.id) > 0 || Town.Has(k.id) || k.have() < k.need) continue;
                Life.Set("kv:" + k.id, 1); Send(k.id, WAIT_FIRST);
                g.ui.Notify(k.say, k.who); Sfx.Play("win", .6f);
                return;
            }
        }

        // ---------- câu của anh Bảy ba gác lúc khui hàng ----------
        static readonly Tr<string[]> _Small = new Tr<string[]>(() => new[]
        {
            Lang.T("Món này nhẹ, anh chở cái vèo là tới."), Lang.T("Hẻm nhà em quẹo gắt ghê. Anh lùi ba lần mới vô được."), Lang.T("Người ta dặn chạy chậm cho khỏi bể, anh bò từ trưa tới giờ mới tới đó."),
            Lang.T("Anh cột kỹ lắm, đồ còn nguyên. Em coi lại giùm anh nha."), Lang.T("Để ngay cửa nha em. Anh còn chuyến chở tủ qua bên kia sông."),
        });
        static readonly Tr<string[]> _Large = new Tr<string[]>(() => new[]
        {
            Lang.T("Món này nặng à nghen. Anh phải kêu thêm thằng cháu khiêng phụ."), Lang.T("Chở món này qua cầu, ai chạy ngang cũng quay lại dòm."), Lang.T("Anh đo rồi, vô lọt cửa đó. Hơi khít chút thôi."),
        });
        public static string CarrierSays(FurnDef f) { var a = f.price >= BIG ? _Large.V : _Small.V; return a[(Trends.StableHash(f.id) & 0x7fffffff) % a.Length]; }

        // ---------- thuê thêm phòng ----------
        public static int Rooms => RealTime.On ? Mathf.Clamp(Life.N("rooms"), 0, 3) : 0; // số phòng thuê thêm
        public static string RoomName(int k) => Lang.T("Phòng ") + (k + 1);
        public static void AskRoom(Game g)
        {
            int k = Rooms + 1; if (k > 3) return;
            string say = k == 1 ? Lang.T("Phòng kế bên trống cả tháng nay rồi. Con lấy thì dì kêu thợ trổ cửa thông qua, tiền cửa tính một lần, tiền trọ hằng tháng vẫn như cũ.")
                : k == 2 ? Lang.T("Còn phòng thứ ba nữa. Hồi trước cho thợ may ở nên sáng sủa lắm. Con lấy thì dì trổ thêm cửa.")
                : Lang.T("Phòng trong góc có tới ba cái cửa sổ, dì tính để đó phơi đồ. Mà thấy con chất đồ hết chỗ đi rồi, thôi dì để cho con.");
            Life.Ask(g, Lang.T("Thuê thêm phòng"), "di-nga", new[] { (Lang.T("Dì Nga"), say) },
                (Lang.T("Thuê, trả ") + Data.K(RoomPrice[k]), () =>
                {
                    if (!Life.Spend(g, RoomPrice[k])) return;
                    Life.Set("rooms", k); Sfx.Play("win");
                    g.home?.Refresh();
                    g.ui.Notify(string.Format(Lang.T("{0} mở cửa rồi đó. Đi qua cửa thông bên phải là tới. Giấy dán với gạch dì mới thay, con thích kiểu khác thì cứ đổi."), RoomName(k)), Lang.T("Dì Nga"));
                }), (Lang.T("Để con tính lại"), null));
        }

        // ---------- giấy dán tường, gạch ----------
        // 0 mặc định; 1..15 theo bộ (đủ bộ là có); 16.. bán lẻ, vài mẫu có sẵn khi thuê phòng
        public const int LOOKS = 24;
        static readonly int[] DefW = { 0, 16, 18, 21 }, DefF = { 0, 17, 16, 21 };
        public static int Wall(int room) => RealTime.On ? Mathf.Clamp(Life.N("wp:" + room, DefW[room]), 0, LOOKS - 1) : 0;
        public static int Floor(int room) => RealTime.On ? Mathf.Clamp(Life.N("fl:" + room, DefF[room]), 0, LOOKS - 1) : 0;
        public static void SetLook(int room, bool floor, int i) => Life.Set((floor ? "fl:" : "wp:") + room, i);
        static readonly int[] PriceW = { 0, 120000, 0, 120000, 150000, 0, 200000, 180000 }, PriceF = { 0, 0, 180000, 120000, 150000, 0, 150000, 180000 }; // mẫu 16..23
        public static int LookPrice(bool floor, int i) => i < 16 ? 0 : (floor ? PriceF : PriceW)[i - 16];
        public static bool OwnLook(bool floor, int i)
        {
            if (i == 0) return true;
            if (i <= 15) return Full(Sets[i - 1].id);
            for (int k = 1; k <= Rooms; k++) if ((floor ? DefF : DefW)[k] == i) return true;
            return Life.N((floor ? "pf:" : "pw:") + i) > 0;
        }
        /// <summary>vì sao chưa dán được (null = dán được, hoặc mua lẻ được)</summary>
        public static string LookLock(bool floor, int i)
        {
            if (OwnLook(floor, i) || LookPrice(floor, i) > 0) return null;
            if (i <= 15) return string.Format(Lang.T("Đủ bộ {0} mới có"), Sets[i - 1].name);
            int k = Array.IndexOf(floor ? DefF : DefW, i); return string.Format(Lang.T("Có sẵn ở {0}"), Low(RoomName(Mathf.Max(1, k))));
        }
        static readonly Tr<string[]> _WN = new Tr<string[]>(() => new[] { Lang.T("Kem trơn"), Lang.T("Hồng san hô"), Lang.T("Tím sọc"), Lang.T("Cam đất"), Lang.T("Ca rô xanh"), Lang.T("Vàng bơ"), Lang.T("Nan gỗ"), Lang.T("Gạch men trắng") });
        static readonly Tr<string[]> _FN = new Tr<string[]>(() => new[] { Lang.T("Gạch trắng xám"), Lang.T("Đá cát"), Lang.T("Gạch hoa nâu"), Lang.T("Hồng đất"), Lang.T("Gạch đỏ"), Lang.T("Gỗ nâu đậm"), Lang.T("Xanh nhạt"), Lang.T("Ca rô đỏ xám") });
        public static string LookName(bool floor, int i) => i == 0 ? Lang.T("Có sẵn") : i <= 15 ? Sets[i - 1].name : (floor ? _FN : _WN).V[i - 16];
        public static bool BuyLook(Game g, bool floor, int i) { if (!Life.Spend(g, LookPrice(floor, i))) return false; Life.Set((floor ? "pf:" : "pw:") + i, 1); return true; }
    }
}
