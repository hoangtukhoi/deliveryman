// Bảy lễ một tuần (PLAN_LE.md mục 3 tới 5), chỉ bản giờ thật: 8/3, đường hoa, sinh nhật Giao Lẹ, đón hè, âm nhạc, cắm trại, ẩm thực.
// Ba lễ hai tuần cũ (Trung Thu, Halloween, Giáng Sinh) có bộ mười món với món tự làm ở đây.
// Mỗi lễ có: tám món đổi tem bày phòng, đồ treo trước nhà, cảnh quanh sạp, cái ốp điện thoại, một món tự làm ở bàn trong công viên.
// Hình: art/src/make_le_bo_v23.py.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static partial class Le
    {
        // ---------- bộ đồ đổi tem, món tự làm ----------
        static void Bay(List<FurnDef> l, Action<string, FurnDef[]> bo, Func<string, int, string, string, bool, FurnDef> d)
        {
            bo("p8", new[]
            {
                d("baby", 4, Lang.T("Bình bông baby"), Lang.T("Bó bông trắng li ti, để khô vẫn đẹp."), false),
                d("tucau", 5, Lang.T("Bình cẩm tú cầu"), Lang.T("Bông xanh dương, mau khát nước lắm."), false),
                d("daybong", 6, Lang.T("Dây bông giấy"), Lang.T("Bông xếp bằng giấy nhún, giăng ngang tường."), true),
                d("socola", 7, Lang.T("Hai hộp sô cô la"), Lang.T("Hộp trái tim, một hộp đắng một hộp ngọt."), false),
                d("dentim", 8, Lang.T("Đèn trái tim"), Lang.T("Đèn bảng của xe bông cũ, tối bật lên đỏ hồng."), false),
                d("oaihuong", 9, Lang.T("Kệ oải hương"), Lang.T("Để gần giường, tối ngủ thơm nhẹ nhẹ."), false),
                d("ketim", 10, Lang.T("Kệ quà trái tim"), Lang.T("Kệ hai tầng, tầng nào cũng xếp hộp trái tim."), false),
                d("quaybong", 11, Lang.T("Quầy bông nhỏ"), Lang.T("Mái đỏ, trưng sẵn hai bình bông."), false),
            });
            bo("hoa", new[]
            {
                d("xobong", 4, Lang.T("Chậu bông bốn màu"), Lang.T("Bốn cây bông trồng chung một chậu đỏ."), false),
                d("nhachim", 5, Lang.T("Nhà chim"), Lang.T("Để ở cửa sổ, lâu lâu có con chim sẻ ghé."), false),
                d("kechau", 6, Lang.T("Kệ treo hai chậu"), Lang.T("Kệ gỗ đóng lên tường, để vừa hai chậu nhỏ."), true),
                d("batang", 7, Lang.T("Cây kiểng ba tầng"), Lang.T("Thợ vườn cắt tròn ba tầng, nhìn gọn mắt."), false),
                d("gaucay", 8, Lang.T("Gấu cây kiểng"), Lang.T("Cây tỉa hình con gấu, lâu lâu phải cắt lá."), false),
                d("xebong", 9, Lang.T("Xe đẩy chở bông"), Lang.T("Xe gỗ một bánh, trên xe chất mấy chậu bông."), false),
                d("voicay", 10, Lang.T("Voi cây kiểng"), Lang.T("Con voi tỉa từ bụi cây lớn, đứng gần hết vách phòng."), false),
                d("dainuoc", 11, Lang.T("Đài phun nước nhỏ"), Lang.T("Hai tầng, cắm điện là nước chảy róc rách."), false),
            });
            bo("sn", new[]
            {
                d("chongqua", 4, Lang.T("Chồng hộp quà"), Lang.T("Ba hộp quà gói giấy đỏ, thắt nơ vàng."), false),
                d("daycosn", 5, Lang.T("Dây cờ sinh nhật"), Lang.T("Cờ giấy nhiều màu, mua kèm bong bóng."), true),
                d("echbong", 6, Lang.T("Ếch bông Giao Lẹ"), Lang.T("Con ếch xanh trên logo app, bản nhồi bông."), false),
                d("bkem", 7, Lang.T("Bánh kem mô hình"), Lang.T("Bánh trưng tủ kiếng của tiệm, không ăn được."), false),
                d("bantiec", 8, Lang.T("Bàn tiệc nhỏ"), Lang.T("Có bánh, có quà, có chồng dĩa giấy."), false),
                d("tukem", 9, Lang.T("Tủ kem mini"), Lang.T("Dưa, dâu, xoài, sữa. Để trong phòng trọ hơi chật."), false),
                d("xekeo", 10, Lang.T("Xe bán kẹo"), Lang.T("Xe đẩy mái sọc hồng, kẹo xếp theo từng màu."), false),
                d("congbong", 11, Lang.T("Chùm bong bóng dài"), Lang.T("Năm trái cột thành hàng, để góc phòng cho vui."), false),
            });
            bo("he", new[]
            {
                d("xocat", 4, Lang.T("Xô xúc cát"), Lang.T("Cái xẻng đỏ đi kèm, cát còn dính dưới đáy."), false),
                d("banhbien", 5, Lang.T("Banh bãi biển"), Lang.T("Banh nhựa bơm hơi, nhẹ hều."), false),
                d("dayoc", 6, Lang.T("Dây vỏ ốc"), Lang.T("Ốc với sao biển, lấy chỉ xâu lại."), true),
                d("honghac", 7, Lang.T("Phao hồng hạc"), Lang.T("Phao bơi hình con hồng hạc, bơm căng để góc phòng."), false),
                d("ghebo", 8, Lang.T("Ghế bố sọc cam"), Lang.T("Ghế xếp ngoài biển, ngả lưng rất đã."), false),
                d("khunglong", 9, Lang.T("Phao khủng long"), Lang.T("To gần bằng cái giường, con nít nào thấy cũng đòi mượn."), false),
                d("dubien", 10, Lang.T("Dù bãi biển"), Lang.T("Dù vàng trắng, bung ra che gần nửa phòng."), false),
                d("ghecuuho", 11, Lang.T("Ghế cứu hộ"), Lang.T("Ghế cao ngoài hồ bơi, leo ba nấc mới lên tới."), false),
            });
            bo("nhac", new[]
            {
                d("bongo", 4, Lang.T("Ba trống tay"), Lang.T("Ba cái trống vỗ bằng tay, tiếng cao thấp khác nhau."), false),
                d("giandn", 5, Lang.T("Giàn đèn sân khấu"), Lang.T("Sáu cái đèn gắn chung một thanh sắt trên tường."), true),
                d("loa", 6, Lang.T("Loa đứng"), Lang.T("Loa cũ của dàn nhạc phường, còn nghe tốt."), false),
                d("mixer", 7, Lang.T("Bàn chỉnh nhạc"), Lang.T("Cả trăm cái nút, mới biết xài có hai nút."), false),
                d("danhac", 8, Lang.T("Đàn hạc"), Lang.T("Đàn đứng, hơn chục dây, tiếng nhẹ mà ngân lâu."), false),
                d("dj", 9, Lang.T("Bàn DJ"), Lang.T("Hai mâm đĩa với một dàn nút ở giữa."), false),
                d("piano", 10, Lang.T("Đàn piano cánh"), Lang.T("Piano gỗ vàng, nắp mở sẵn, để bản nhạc trên giá."), false),
                d("danloa", 11, Lang.T("Dàn loa sân khấu"), Lang.T("Hai chồng loa cao gần bằng cái tủ."), false),
            });
            bo("trai", new[]
            {
                d("cui", 4, Lang.T("Bó củi"), Lang.T("Củi chẻ sẵn, còn khô, để dành đốt lửa trại."), false),
                d("balo", 5, Lang.T("Ba lô đi rừng"), Lang.T("Ba lô đỏ, bên hông có chỗ móc bình nước."), false),
                d("gocriu", 6, Lang.T("Gốc cây cắm rìu"), Lang.T("Gốc cây để chẻ củi, cái rìu cắm chặt lắm."), false),
                d("tuingu", 7, Lang.T("Túi ngủ xanh"), Lang.T("Chui vô kéo dây lên tới cổ, trời lạnh cũng ấm."), false),
                d("ghenam", 8, Lang.T("Ghế nằm xếp"), Lang.T("Ghế khung sắt, gấp lại cầm một tay được."), false),
                d("lonuong", 9, Lang.T("Lò nướng than"), Lang.T("Lò tròn nắp đỏ, nướng bắp hay nướng thịt đều được."), false),
                d("noitreo", 10, Lang.T("Nồi treo ba chân"), Lang.T("Nồi canh treo trên đống củi, kiểu nấu ngoài trại."), false),
                d("bantrai", 11, Lang.T("Bàn dã ngoại"), Lang.T("Bàn liền ghế, dọn sẵn ly với dĩa trứng."), false),
            });
            bo("an", new[]
            {
                d("daytoi", 4, Lang.T("Dây tỏi treo"), Lang.T("Tỏi phơi khô, treo trong bếp xài dần."), true),
                d("mayxay", 5, Lang.T("Máy xay sinh tố"), Lang.T("Cối nhựa xanh, xay đá cũng được."), false),
                d("traicay", 6, Lang.T("Rổ rau vườn"), Lang.T("Rau với bắp mới hái, để trong rổ tre."), false),
                d("giocho", 7, Lang.T("Giỏ đi chợ"), Lang.T("Giỏ mây lót khăn sọc đỏ."), false),
                d("thungca", 8, Lang.T("Thùng tôm"), Lang.T("Tôm mới về bến, xếp trong mấy thùng gỗ."), false),
                d("kebanh", 9, Lang.T("Kệ bánh mì"), Lang.T("Kệ sắt nhiều tầng, bánh mới ra lò còn nóng."), false),
                d("tumat", 10, Lang.T("Tủ mát"), Lang.T("Tủ hai cánh kiếng, đựng nước với đồ ăn vặt."), false),
                d("quaytre", 11, Lang.T("Quầy nước mái tre"), Lang.T("Quầy tre có mái che, trên bàn bày sẵn bình với ly."), false),
            });
            bo("tt", new[]
            {
                d("tt-dia", 5, Lang.T("Dĩa cam chuối"), Lang.T("Dĩa trái cây nhỏ, để cúng rằm rồi hạ xuống ăn."), false),
                d("tt-trong", 7, Lang.T("Trống con"), Lang.T("Trống nhỏ mấy đứa nhỏ gõ đi theo đoàn lân."), false),
                d("tt-tra", 9, Lang.T("Mâm bánh với bình trà"), Lang.T("Bánh trung thu cắt nhỏ, uống với trà nóng mới hợp."), false),
                d("tt-vang", 10, Lang.T("Lồng đèn vàng treo cọc"), Lang.T("Lồng đèn giấy vàng, cắm đâu sáng đó."), false),
                d("tt-day", 12, Lang.T("Dây lồng đèn"), Lang.T("Dây lồng đèn có ngôi sao vàng ở giữa."), true),
                d("tt-sao", 13, Lang.T("Đèn ông sao cắm cọc"), Lang.T("Đèn ông sao đỏ, giấy kiếng còn mới."), false),
                d("tt-ban", 14, Lang.T("Bàn trà ngắm trăng"), Lang.T("Bàn thấp với cái đèn tròn treo phía trên, nhìn như mặt trăng."), false),
                d("tt-lan", 15, Lang.T("Đầu lân treo tường"), Lang.T("Đầu con lân vàng, đoàn lân cho lại sau mùa diễn."), true),
                d("tt-ong", 17, Lang.T("Tượng Ông Địa"), Lang.T("Ông Địa cầm quạt, cái bụng tròn vo."), false),
                d("tt-sap", 18, Lang.T("Sạp lồng đèn"), Lang.T("Nguyên cái sạp nhỏ, có bánh có đèn, để vừa một góc phòng."), false),
            });
            bo("hw", new[]
            {
                d("hw-keo", 5, Lang.T("Giỏ kẹo bí ngô"), Lang.T("Giỏ hình trái bí, còn đầy kẹo."), false),
                d("hw-non", 7, Lang.T("Nón phù thuỷ"), Lang.T("Nón vải đen, chóp nón cứ gục qua một bên."), false),
                d("hw-qua", 9, Lang.T("Quạ nhồi bông"), Lang.T("Con quạ đen, mắt làm bằng nút áo."), false),
                d("hw-day", 10, Lang.T("Dây dơi với ma"), Lang.T("Hình cắt bằng giấy, treo lên tường."), true),
                d("hw-phone", 12, Lang.T("Điện thoại quay số"), Lang.T("Máy xanh đời cũ, dây cắm mất tiêu rồi."), false),
                d("hw-gau", 13, Lang.T("Gấu bông vá"), Lang.T("Con gấu cũ, vá mấy chỗ mà ôm vẫn êm."), false),
                d("hw-nen", 14, Lang.T("Chân nến sắt"), Lang.T("Chân nến cao, cắm được ba cây."), false),
                d("hw-mo", 15, Lang.T("Bia mộ bằng xốp"), Lang.T("Đồ trang trí thôi, một tay cũng nhấc lên được."), false),
                d("hw-sach", 17, Lang.T("Tủ sách có trái bí"), Lang.T("Tủ sách cũ, ngăn giữa để một trái bí ngô."), false),
                d("hw-cay", 18, Lang.T("Cây khô treo bí"), Lang.T("Cây giả cao gần đụng trần, treo hai trái bí sáng đèn."), false),
            });
            bo("xm", new[]
            {
                d("xm-cau", 5, Lang.T("Quả cầu tuyết"), Lang.T("Lắc lên là tuyết bay lung tung bên trong."), false),
                d("xm-nho", 7, Lang.T("Cây thông để bàn"), Lang.T("Cao chừng hai gang tay, trên ngọn có ngôi sao."), false),
                d("xm-banh", 9, Lang.T("Dĩa bánh gừng"), Lang.T("Bánh hình người, thơm mùi gừng với quế."), false),
                d("xm-vo", 10, Lang.T("Dây vớ Noel"), Lang.T("Bốn chiếc vớ, không chiếc nào chung một đôi."), true),
                d("xm-tranh", 12, Lang.T("Tranh người tuyết"), Lang.T("Khung gỗ nhỏ, vẽ người tuyết quàng khăn."), true),
                d("xm-qua", 13, Lang.T("Đống hộp quà"), Lang.T("Mấy hộp quà xếp chồng, hộp nào cũng thắt nơ."), false),
                d("xm-loc", 14, Lang.T("Tuần lộc bông"), Lang.T("Con tuần lộc quàng khăn, cái sừng mềm xèo."), false),
                d("xm-bao", 15, Lang.T("Bao quà đỏ"), Lang.T("Bao vải đỏ, đồ chơi nhét đầy tới miệng."), false),
                d("xm-vua", 17, Lang.T("Vua gỗ"), Lang.T("Ông vua gỗ đội vương miện, tay cầm gậy."), false),
                d("xm-lo", 18, Lang.T("Lò sưởi điện"), Lang.T("Lửa trong lò là đèn thôi, sáng chứ không nóng."), false),
            });
            bo("lam", new[] { d("lam-p8", 0, Lang.T("Giỏ bông tự cắm"), Lam.Ta("p8"), false) });
            bo("lam", new[] { d("lam-hoa", 0, Lang.T("Tiểu cảnh tự làm"), Lam.Ta("hoa"), false) });
            bo("lam", new[] { d("lam-sn", 0, Lang.T("Bánh kem đất sét"), Lam.Ta("sn"), false) });
            bo("lam", new[] { d("lam-he", 0, Lang.T("Lâu đài cát"), Lam.Ta("he"), false) });
            bo("lam", new[] { d("lam-nhac", 0, Lang.T("Áp phích tự dán"), Lam.Ta("nhac"), false) });
            bo("lam", new[] { d("lam-trai", 0, Lang.T("Bảng tên trại"), Lam.Ta("trai"), false) });
            bo("lam", new[] { d("lam-an", 0, Lang.T("Mâm cơm đất sét"), Lam.Ta("an"), false) });
            bo("lam", new[] { d("lam-tt", 0, Lang.T("Mâm Trung Thu"), Lam.Ta("tt"), false) });
            bo("lam", new[] { d("lam-hw", 0, Lang.T("Nghĩa địa mini"), Lam.Ta("hw"), false) });
            bo("lam", new[] { d("lam-xm", 0, Lang.T("Cây thông tự trang trí"), Lam.Ta("xm"), false) });
        }
        /// <summary>bấm vô món đồ trong phòng thì làm gì: t gõ lắc, j nhún, h ôm, n nước, g ngồi nằm, b vỗ trống, a đánh đàn (Toys.cs). Cây với đèn thì nằm trong danh sách cây, đèn</summary>
        public static (string id, string nut, char kieu, string cau)[] Choi() => new[]
        {
            ("le-baby", Lang.T("Thay nước"), 'n', Lang.T("Thay nước xong rớt mấy bông nhỏ xíu đầy bàn.")),
            ("le-tucau", Lang.T("Thay nước"), 'n', Lang.T("Mới qua một đêm mà nước trong bình cạn gần nửa.")),
            ("le-daybong", Lang.T("Vuốt cho ngay"), 't', Lang.T("Cánh giấy bị quăn, lấy tay vuốt lại từng cái.")),
            ("le-socola", Lang.T("Mở nắp"), 't', Lang.T("Mở nắp ra ngửi thử rồi đậy lại, để dành.")),
            ("le-ketim", Lang.T("Xếp lại"), 't', Lang.T("Xếp mấy hộp cho thẳng hàng, dư một hộp không biết để đâu.")),
            ("le-quaybong", Lang.T("Sửa bông"), 'j', Lang.T("Xoay bình hồng ra ngoài cho dễ thấy.")),
            ("le-nhachim", Lang.T("Ngó vô trong"), 't', Lang.T("Bên trong có mấy cọng rơm, chắc chim mới tha về.")),
            ("le-kechau", Lang.T("Lau kệ"), 't', Lang.T("Lau đất rớt trên kệ. Tay dính bùn, lau hoài mới sạch.")),
            ("le-gaucay", Lang.T("Tỉa lá"), 't', Lang.T("Tỉa bớt lá ở lỗ tai bên trái, giờ hai bên bằng nhau rồi.")),
            ("le-xebong", Lang.T("Đẩy thử"), 'j', Lang.T("Đẩy một chút thì bánh xe kêu cót két.")),
            ("le-voicay", Lang.T("Tỉa lá"), 't', Lang.T("Tỉa cái vòi mất cả buổi, lá rớt đầy sàn.")),
            ("le-dainuoc", Lang.T("Thò tay vô nước"), 'n', Lang.T("Nước mát rượi. Để tay một hồi thấy đỡ mệt.")),
            ("le-chongqua", Lang.T("Lắc thử"), 't', Lang.T("Lắc hộp trên cùng nghe lộc cộc, chưa đoán ra trong đó có gì.")),
            ("le-daycosn", Lang.T("Vuốt cho ngay"), 't', Lang.T("Có lá cờ bị lật ngược, gỡ ra dán lại.")),
            ("le-echbong", null, 'h', Lang.T("Ôm vừa gọn trong tay, bụng nó mềm nhất.")),
            ("le-bkem", Lang.T("Gõ thử"), 't', Lang.T("Gõ nghe cộc cộc, vậy mà lần nào ngó cũng tưởng bánh thiệt.")),
            ("le-bantiec", Lang.T("Dọn bàn"), 't', Lang.T("Xếp lại chồng dĩa, lau vệt kem dính trên khăn.")),
            ("le-tukem", Lang.T("Mở tủ"), 't', Lang.T("Mở nắp ra hơi lạnh phà lên mặt, đứng thêm chút cho mát.")),
            ("le-xekeo", Lang.T("Đẩy thử"), 'j', Lang.T("Bánh xe trơn, đẩy nhẹ một cái đã đụng vách.")),
            ("le-congbong", Lang.T("Búng thử"), 'j', Lang.T("Búng một trái mà cả hàng lắc theo.")),
            ("le-xocat", Lang.T("Lắc thử"), 't', Lang.T("Lắc một cái, cát rớt ra sàn, lại phải quét.")),
            ("le-banhbien", Lang.T("Tung lên"), 'j', Lang.T("Tung lên đụng trần nhà, rớt xuống lăn tuốt vô gầm giường.")),
            ("le-dayoc", Lang.T("Nghe tiếng ốc"), 't', Lang.T("Chạm nhẹ vô là mấy con ốc kêu lách cách.")),
            ("le-honghac", null, 'h', Lang.T("Ôm cái cổ phao thì nó kêu cọt kẹt.")),
            ("le-ghebo", Lang.T("Ngả lưng"), 'g', Lang.T("Nằm một chút mà mắt muốn nhắm lại.")),
            ("le-khunglong", null, 'h', Lang.T("Ôm không hết vòng tay, mùi nhựa mới còn nồng.")),
            ("le-dubien", Lang.T("Xoay dù"), 't', Lang.T("Xoay một vòng, bụi trên dù rớt xuống tóc.")),
            ("le-ghecuuho", Lang.T("Leo lên ngồi"), 'g', Lang.T("Ngồi cao ghê, thấy luôn bụi trên nóc tủ.")),
            ("le-bongo", Lang.T("Vỗ trống"), 'b', Lang.T("Vỗ nhẹ mấy cái, tay còn chưa theo kịp nhịp.")),
            ("le-loa", Lang.T("Gõ thử"), 't', Lang.T("Gõ vô thùng loa nghe bụp bụp, lưới loa rung theo.")),
            ("le-mixer", Lang.T("Vặn nút"), 't', Lang.T("Vặn thử một nút, không nghe gì đổi, vặn lại chỗ cũ.")),
            ("le-danhac", Lang.T("Gảy thử"), 'a', Lang.T("Vuốt một đường từ dây dài tới dây ngắn, tiếng ngân cả phòng.")),
            ("le-dj", Lang.T("Xoay đĩa"), 't', Lang.T("Xoay cái đĩa tới lui nghe rẹt rẹt.")),
            ("le-piano", Lang.T("Đánh thử"), 'a', Lang.T("Đánh được nửa bài thì quên nốt, đánh lại từ đầu.")),
            ("le-danloa", Lang.T("Gõ thử"), 't', Lang.T("Gõ thử thôi chứ không dám mở lớn, sợ cả dãy trọ thức.")),
            ("le-cui", Lang.T("Xếp lại"), 't', Lang.T("Xếp củi cho ngay, dằm đâm vô tay một cái.")),
            ("le-balo", Lang.T("Lục ba lô"), 't', Lang.T("Lục ngăn nhỏ thấy cái đèn pin hết sạch pin rồi.")),
            ("le-gocriu", Lang.T("Rút thử"), 't', Lang.T("Kéo hai tay cũng không nhúc nhích, thôi để vậy.")),
            ("le-tuingu", Lang.T("Chui vô nằm"), 'g', Lang.T("Kéo dây lên một nửa đã thấy nóng, phòng này đâu có lạnh.")),
            ("le-ghenam", Lang.T("Nằm thử"), 'g', Lang.T("Nằm xuống thì ghế kêu một tiếng, nhưng vẫn chắc.")),
            ("le-lonuong", Lang.T("Mở nắp"), 't', Lang.T("Vỉ còn dính chút than, lấy bàn chải chà lại.")),
            ("le-noitreo", Lang.T("Khuấy nồi"), 't', Lang.T("Khuấy một vòng, dưới đáy có mấy củ khoai.")),
            ("le-bantrai", Lang.T("Ngồi vô bàn"), 't', Lang.T("Ngồi vô ghế, phải vòng chân qua thanh gỗ hơi kẹt.")),
            ("le-daytoi", Lang.T("Ngửi thử"), 't', Lang.T("Lại gần là nghe mùi tỏi liền.")),
            ("le-mayxay", Lang.T("Bấm thử"), 't', Lang.T("Bấm thử một cái, máy kêu rồ lên, giật mình thả tay ra liền.")),
            ("le-traicay", Lang.T("Lựa rau"), 't', Lang.T("Lựa mấy cọng héo bỏ ra ngoài.")),
            ("le-giocho", Lang.T("Mở giỏ"), 't', Lang.T("Trong giỏ còn tờ giấy ghi: hành, chanh, nửa ký thịt.")),
            ("le-thungca", Lang.T("Coi tôm"), 't', Lang.T("Cầm thử một con, càng của nó còn ướt.")),
            ("le-kebanh", Lang.T("Ngửi thử"), 'j', Lang.T("Mùi bơ thơm quá, đứng đây một hồi là đói bụng.")),
            ("le-tumat", Lang.T("Mở tủ"), 't', Lang.T("Mở tủ đứng ngó một hồi rồi đóng lại, không lấy gì.")),
            ("le-quaytre", Lang.T("Lau quầy"), 't', Lang.T("Lau mặt quầy, mấy chai nước xếp lại cho ngay hàng.")),
            ("le-tt-dia", Lang.T("Lấy một trái"), 't', Lang.T("Lấy trái cam lên ngửi, rồi thôi để lại cho đủ dĩa.")),
            ("le-tt-trong", Lang.T("Gõ trống"), 'b', Lang.T("Gõ được một hồi thì phòng kế bên ho một tiếng.")),
            ("le-tt-tra", Lang.T("Rót trà"), 'n', Lang.T("Rót ly trà, ăn một miếng bánh thập cẩm. Ngọt quá, uống thêm ly nữa.")),
            ("le-tt-lan", Lang.T("Vuốt râu"), 't', Lang.T("Râu nó rối nùi, gỡ một hồi mới suôn.")),
            ("le-tt-ong", Lang.T("Xoa bụng"), 'j', Lang.T("Xoa bụng ổng một cái lấy hên.")),
            ("le-tt-sap", Lang.T("Bày lại"), 't', Lang.T("Treo lại cái lồng đèn, xếp mâm bánh vô giữa.")),
            ("le-hw-keo", Lang.T("Lấy cục kẹo"), 't', Lang.T("Lấy một cục kẹo cam. Chua quá, nhăn cả mặt.")),
            ("le-hw-non", Lang.T("Đội thử"), 'j', Lang.T("Đội lên thì cái vành sụp xuống che hết mắt.")),
            ("le-hw-qua", Lang.T("Chọt thử"), 'j', Lang.T("Chọt nhẹ một cái, nó lắc qua lắc lại chứ không té.")),
            ("le-hw-day", Lang.T("Vuốt cho ngay"), 't', Lang.T("Con dơi bị gập một bên cánh, vuốt lại cho thẳng.")),
            ("le-hw-phone", Lang.T("Nhấc máy"), 't', Lang.T("Nhấc lên nghe thử, không có tiếng gì hết.")),
            ("le-hw-gau", null, 'h', Lang.T("Ôm một cái, thấy đường chỉ sau lưng sắp bung.")),
            ("le-hw-mo", Lang.T("Gõ thử"), 't', Lang.T("Gõ nghe bộp bộp, xốp thiệt.")),
            ("le-hw-sach", Lang.T("Rút một cuốn"), 't', Lang.T("Rút trúng cuốn nấu ăn, trang món bí đỏ bị dính lại.")),
            ("le-xm-cau", Lang.T("Lắc thử"), 't', Lang.T("Lắc một cái rồi ngồi coi tuyết rớt xuống hết.")),
            ("le-xm-banh", Lang.T("Ngửi thử"), 'j', Lang.T("Bánh cứng mà thơm, nhúng sữa ăn mới ngon.")),
            ("le-xm-vo", Lang.T("Thò tay vô vớ"), 't', Lang.T("Thò tay vô từng chiếc, chưa thấy ai bỏ gì vô hết.")),
            ("le-xm-tranh", Lang.T("Ngắm tranh"), 't', Lang.T("Đứng ngó một hồi, thấy người tuyết hơi giống Chú Năm.")),
            ("le-xm-qua", Lang.T("Lắc thử"), 't', Lang.T("Lắc từng hộp, có một hộp nghe leng keng.")),
            ("le-xm-loc", null, 'h', Lang.T("Ôm nó thì cái sừng chọt vô cằm, hơi nhột.")),
            ("le-xm-bao", Lang.T("Lục bao"), 't', Lang.T("Lục tới đáy thấy trái banh với con ngựa gỗ.")),
            ("le-xm-vua", Lang.T("Chào"), 'j', Lang.T("Gật đầu chào ổng một cái rồi đi làm.")),
            ("le-lam-hoa", Lang.T("Tưới nước"), 'n', Lang.T("Tưới một chút xíu cho đất ẩm thôi.")),
            ("le-lam-p8", Lang.T("Xịt nước"), 'n', Lang.T("Xịt nước lên cánh bông, thơm cả góc phòng.")),
            ("le-lam-sn", Lang.T("Ngó kỹ"), 't', Lang.T("Lại gần mới thấy còn dấu ngón tay trên lớp kem.")),
            ("le-lam-he", Lang.T("Thổi bụi"), 't', Lang.T("Thổi nhẹ mà cát vẫn bay ra ngoài khay.")),
            ("le-lam-nhac", Lang.T("Vuốt mép"), 't', Lang.T("Có một góc bị bong, lấy tay ấn xuống lại.")),
            ("le-lam-trai", Lang.T("Gõ thử"), 't', Lang.T("Gõ nghe chắc tay, đinh đóng kỹ.")),
            ("le-lam-an", Lang.T("Bày lại"), 't', Lang.T("Xoay mấy cái dĩa cho cân, nhìn thèm cơm ghê.")),
            ("le-lam-tt", Lang.T("Bày lại"), 't', Lang.T("Xếp lại mâm cho cân, trái cam lăn hoài.")),
            ("le-lam-hw", Lang.T("Ngó kỹ"), 't', Lang.T("Ngó kỹ thấy con ma nhỏ đứng hơi nghiêng.")),
            ("le-lam-xm", Lang.T("Phủi bụi"), 't', Lang.T("Phủi nhẹ thôi mà kim tuyến rớt đầy tay.")),
        };

        // ---------- lời Dì Nga ngày chính ----------
        static string Chinh(string key) => key == "p8" ? Lang.T("Mốt là tám tháng Ba rồi, bữa nay người ta đặt bông nhiều lắm đó con. Chạy xe nhớ coi chừng dập bông của khách nghen.") : key == "hoa" ? Lang.T("Cuối tuần này người ta đổ ra coi đường hoa đông lắm. Con chạy qua khúc đó nhớ đi chậm chậm nghen.") : key == "sn" ? Lang.T("Nay bên Giao Lẹ làm sinh nhật lớn dữ ha, dì thấy ngoài công viên đông nghẹt. Con có ghé qua coi chưa?") : key == "he" ? Lang.T("Mấy bữa nay trời nắng gắt, tụi nhỏ kéo nhau đi bơi hết. Con chạy ngoài đường nhớ uống nước nghen.") : key == "nhac" ? Lang.T("Tối nay ngoài công viên có ca nhạc lớn đó con, dì cũng tính ra ngồi nghe chút. Chạy xong thì ghé qua chơi.") : key == "trai" ? Lang.T("Tụi nhỏ dựng lều xong hết rồi, tối nay đốt lửa trại. Thằng Tít từ sáng giờ cứ hỏi chừng nào mới tới tối.") : key == "an" ? Lang.T("Mấy ngày này hàng quán ngoài công viên bán đông lắm, khách đặt giao cũng nhiều. Con nhớ ăn uống đàng hoàng rồi hãy chạy nghen.") : null;

        // ---------- ốp điện thoại ----------
        public static (string ten, string cach, uint mau) Op(string id) => id == "p8" ? (Lang.T("Hoa hồng"), Lang.T("Đủ bộ đồ 8/3"), 0xc43f6cu) : id == "hoa" ? (Lang.T("Vườn hoa"), Lang.T("Đủ bộ đồ Đường hoa"), 0x3d8038u) : id == "sn" ? (Lang.T("Kẹo màu"), Lang.T("Đủ bộ đồ sinh nhật"), 0xe8a03cu) : id == "he" ? (Lang.T("Biển xanh"), Lang.T("Đủ bộ đồ Đón hè"), 0x2680b0u) : id == "nhac" ? (Lang.T("Đêm nhạc"), Lang.T("Đủ bộ đồ âm nhạc"), 0x46307au) : id == "trai" ? (Lang.T("Cắm trại"), Lang.T("Đủ bộ đồ cắm trại"), 0x5a6b34u) : id == "an" ? (Lang.T("Ca rô đỏ"), Lang.T("Đủ bộ đồ ẩm thực"), 0xc0392fu) : id == "chep" ? (Lang.T("Cá chép"), Lang.T("Đủ bộ đồ Trung Thu"), 0xc8501eu) : id == "hw" ? (Lang.T("Bí ngô"), Lang.T("Đủ bộ đồ Halloween"), 0x2e2440u) : id == "thong" ? (Lang.T("Cây thông"), Lang.T("Đủ bộ đồ Giáng Sinh"), 0x1f5a3cu) : (null, null, 0u);

        // ---------- ngoài phố ----------
        /// <summary>đồ trước nhà (Season.Items). treo: dán trên tường, dat: đứng dưới đất</summary>
        public static void Truoc(int f, int h, float side, int flip, bool day, Action<string, float, float, int> treo, Action<string, float, float> dat)
        {
            string k = Season.All[f].key; bool a = h % 2 == 0;
            switch (f)
            {
                case P8: treo("p8-vong", 0, -26, 0); dat(h % 3 == 0 ? "p8-ke" : "p8-hong", flip * side, 3); dat("p8-phan", -flip * side, 3); break;
                case HOA: treo("hoa-vong", 0, -26, 0); dat(h % 3 == 0 ? "hoa-kieng" : "hoa-chau", flip * side, 3); dat(h % 3 == 0 ? "hoa-kieng" : "hoa-xanh", -flip * side, 3); break;
                case SN: treo("sn-bong", flip * side, -17, 0); dat(a ? "sn-ech" : "sn-hop", flip * side, 3); dat("sn-hop", -flip * side, 3); break;
                case HE: treo("he-phao", 0, -25, 0); dat("he-xo", flip * side, 3); dat("he-banh", -flip * side, 3); break;
                case NHAC: treo("nhac-dan", -side, -19, 0); treo("nhac-dan2", side, -19, 0); dat(a ? "nhac-loa" : "nhac-trong", flip * side, 3); break;
                case TRAI: treo("trai-den", -side, -18, 0); treo("trai-den", side, -18, 0); dat(h % 3 == 0 ? "trai-ghe" : h % 3 == 1 ? "trai-cui" : "trai-balo", flip * side, 3); break;
                case AN: treo("an-toi", 0, -26, 0); dat(a ? "an-gio" : "an-chum", flip * side, 3); dat("an-rau", -flip * side, 3); break;
            }
            if (day) treo(k + "-string", 0, f == TRAI || f == NHAC || f == SN ? -46 : -44, 1);
        }
        /// <summary>đồ bày hai bên sạp ở công viên</summary>
        public static (string id, float dx, float dy)[] CanhSap(int f) => f == P8 ? new[] { ("p8-ke", -36f, 8f), ("p8-hong", -52f, 12f), ("p8-ke", 36f, 8f), ("p8-phan", 51f, 12f) } : f == HOA ? new[] { ("hoa-kieng", -36f, 8f), ("hoa-chau", -51f, 13f), ("hoa-kieng", 36f, 8f), ("hoa-xanh", 50f, 13f) }
            : f == SN ? new[] { ("sn-bong", -38f, 2f), ("sn-qua", -46f, 14f), ("sn-bong", 38f, 2f), ("sn-ech", 40f, 14f) } : f == HE ? new[] { ("he-hac", -44f, 12f), ("he-xo", 34f, 13f), ("he-banh", 49f, 13f) } : f == NHAC ? new[] { ("nhac-loa", -36f, 6f), ("nhac-dan", -52f, 12f), ("nhac-loa", 36f, 6f), ("nhac-trong", 52f, 12f) }
            : f == TRAI ? new[] { ("trai-balo", -40f, 13f), ("trai-ghe", -58f, 9f), ("trai-cui", 38f, 10f), ("trai-den", 54f, 13f) } : new[] { ("an-thung", -42f, 12f), ("an-chum", 34f, 10f), ("an-gio", 50f, 13f) };
    }

    public static partial class Lam
    {
        // ---------- món tự làm của bảy lễ ----------
        static Do[] Them() => new[]
        {
            new Do
            {
                le = "p8", ai = "ped-thao", be = "ped-be", de = 3, mieng = 9, r = 20, loe = 8, cuong = new[] { 8, 7, 7, 7, 5, 4, 4, 8 },
                cho = new[] { (0, 10), (-9, 7), (9, 7), (-4, 3), (5, 3), (-13, 2), (13, 2), (0, 15), (0, 0) },
                ten = Lang.T("Giỏ bông tự cắm"), ngan = Lang.T("giỏ bông"), ban = Lang.T("Bàn cắm giỏ bông"), nut = Lang.T("Cắm giỏ bông"), tua = Lang.T("Cắm giỏ bông"), dem = Lang.T("{0}/{1} cành"), nhac = Lang.T("Kéo bông cắm vô giỏ, chạm giỏ để đổi màu, hoặc ← → chọn, Space cắm, ↓ gỡ"), tiep = Lang.T("Cắm tiếp"),
                moi = Lang.T("Em ơi, vô cắm giỏ bông nè, bông có sẵn hết rồi."), chao = Lang.T("Em lấy bông nào cũng được, cắm đại rồi sửa sau."), meo = Lang.T("Bông lớn em để giữa, lá để hai bên cho đầy giỏ."), it = Lang.T("Còn trống nhiều quá, cắm thêm vài bông nữa đi em."), day = Lang.T("Giỏ đầy rồi đó em."), xong = Lang.T("Dễ thương ghê. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Về nhớ xịt chút nước cho bông tươi nha."), goi = Lang.T("Chờ chị cột cái nơ nha."),
            },
            new Do
            {
                le = "hoa", ai = "ped-uncle", be = "ped-be", de = 3, kieu = 1, mieng = 7, r = 16, cao = 12, dau = 32,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Tiểu cảnh tự làm"), ngan = Lang.T("tiểu cảnh"), ban = Lang.T("Bàn làm tiểu cảnh"), nut = Lang.T("Làm tiểu cảnh"), tua = Lang.T("Làm tiểu cảnh"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên đất, chạm chậu để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Làm tiếp"),
                moi = Lang.T("Vô làm cái tiểu cảnh chơi con, chú có đất sẵn rồi."), chao = Lang.T("Con lựa cây rồi đặt lên đất đi, chỗ nào cũng được."), meo = Lang.T("Cây cao con để phía sau, đá với nấm để trước cho dễ thấy."), it = Lang.T("Chậu còn trống nhiều lắm, thêm vài món nữa đi con."), day = Lang.T("Chật rồi con, nhét nữa là cây không có chỗ lớn."), xong = Lang.T("Được đó con. Đem về hay gói lại đem tặng?"), ve = Lang.T("Hai ba bữa tưới một lần thôi, tưới nhiều là úng."), goi = Lang.T("Để chú bọc cái chậu lại cho đất khỏi đổ."),
            },
            new Do
            {
                le = "sn", ai = "ped-thao", be = "ped-be", de = 3, kieu = 1, mieng = 17, r = 14, cao = 8, dau = 23,
                cho = new[] { (0, 8), (-10, 6), (10, 6), (-5, 2), (5, 2), (-13, 1), (13, 1), (0, 4), (0, 0) },
                ten = Lang.T("Bánh kem đất sét"), ngan = Lang.T("bánh kem đất sét"), ban = Lang.T("Bàn nặn bánh đất sét"), nut = Lang.T("Làm bánh đất sét"), tua = Lang.T("Làm bánh đất sét"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên bánh, chạm bánh để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Làm tiếp"),
                moi = Lang.T("Em ơi, vô làm bánh kem đất sét nè, làm xong đem về luôn."), chao = Lang.T("Bánh chị nặn sẵn rồi, em trang trí lên trên thôi."), meo = Lang.T("Đồ lớn em đặt phía sau, đồ nhỏ đặt trước mới không bị che."), it = Lang.T("Bánh còn trống quá, thêm vài món nữa đi em."), day = Lang.T("Hết chỗ rồi em ơi."), xong = Lang.T("Nhìn như bánh thiệt luôn. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Đất sét còn mềm, em cầm nhẹ tay nha."), goi = Lang.T("Để chị bỏ vô hộp bánh cho giống thiệt."),
            },
            new Do
            {
                le = "he", ai = "ped-man", be = "ped-be", de = 2, kieu = 1, mieng = 6, r = 16, cao = 14, dau = 15,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Lâu đài cát"), ngan = Lang.T("lâu đài cát"), ban = Lang.T("Bàn đắp lâu đài cát"), nut = Lang.T("Đắp lâu đài cát"), tua = Lang.T("Đắp lâu đài cát"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên cát, chạm khay để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Đắp tiếp"),
                moi = Lang.T("Vô đắp lâu đài cát chơi em, khỏi ra biển luôn."), chao = Lang.T("Tháp anh đúc sẵn đó, em xếp lên cát đi."), meo = Lang.T("Tháp để sau, vỏ ốc rải phía trước nhìn mới ra bãi biển."), it = Lang.T("Mới có chút xíu à, xếp thêm vài món nữa đi em."), day = Lang.T("Đầy khay rồi, thêm nữa là đổ tháp."), xong = Lang.T("Ngon lành. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Cát anh trộn keo rồi, không bể đâu, đừng ngâm nước là được."), goi = Lang.T("Đợi anh kiếm cái hộp cho vừa."),
            },
            new Do
            {
                le = "nhac", ai = "ped-man", be = "ped-be", de = 3, kieu = 1, mieng = 6, r = 12, cao = 26, dau = 31, tran = 40,
                cho = new[] { (0, 10), (-9, 24), (9, 24), (-10, 2), (10, 2), (-9, 14), (9, 14), (0, 26), (0, 0) },
                ten = Lang.T("Áp phích tự dán"), ngan = Lang.T("áp phích"), ban = Lang.T("Bàn dán áp phích"), nut = Lang.T("Dán áp phích"), tua = Lang.T("Dán áp phích"), dem = Lang.T("{0}/{1} miếng"), nhac = Lang.T("Kéo từng miếng dán lên giấy, chạm giấy để đổi màu, hoặc ← → chọn, Space dán, ↓ gỡ"), tiep = Lang.T("Dán tiếp"),
                moi = Lang.T("Em ơi, ghé làm tờ áp phích chơi nè."), chao = Lang.T("Hình cắt sẵn hết rồi, em lựa miếng nào thích thì dán."), meo = Lang.T("Cây đàn dán giữa, mấy hình nhỏ dán xung quanh là đẹp."), it = Lang.T("Còn trống nhiều quá, dán thêm đi em."), day = Lang.T("Kín giấy rồi đó em."), xong = Lang.T("Nhìn là muốn đi nghe nhạc liền. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Keo chưa khô đâu, em cầm hai mép giấy thôi nha."), goi = Lang.T("Để anh bọc giấy kiếng lại cho khỏi trầy."),
            },
            new Do
            {
                le = "trai", ai = "ped-uncle", be = "ped-be", de = 2, kieu = 1, mieng = 17, r = 17, cao = 14, dau = 17, tran = 40,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Bảng tên trại"), ngan = Lang.T("bảng tên trại"), ban = Lang.T("Bàn làm bảng trại"), nut = Lang.T("Làm bảng trại"), tua = Lang.T("Làm bảng trại"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món gắn lên bảng, chạm bảng để đổi màu, hoặc ← → chọn, Space gắn, ↓ gỡ"), tiep = Lang.T("Gắn tiếp"),
                moi = Lang.T("Vô làm cái bảng trại đi con, lều nào cũng có một cái."), chao = Lang.T("Gỗ chú cưa sẵn rồi, con lấy đồ gắn lên đi."), meo = Lang.T("Đồ nặng con gắn chính giữa, lá với nấm để hai bên."), it = Lang.T("Bảng còn trống quá, gắn thêm vài món nữa đi con."), day = Lang.T("Kín chỗ hết rồi con."), xong = Lang.T("Coi được quá. Con đem về hay gói lại đem tặng?"), ve = Lang.T("Chân bảng chú đóng chắc rồi, dựng đâu cũng được."), goi = Lang.T("Để chú lấy bao bố quấn lại cho khỏi trầy."),
            },
            new Do
            {
                le = "an", ai = "ped-nonla", be = "ped-be", de = 3, kieu = 1, mieng = 11, r = 16, cao = 12, dau = 12,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Mâm cơm đất sét"), ngan = Lang.T("mâm cơm đất sét"), ban = Lang.T("Bàn nặn mâm cơm"), nut = Lang.T("Bày mâm cơm"), tua = Lang.T("Bày mâm cơm đất sét"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên bàn, chạm bàn để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Bày tiếp"),
                moi = Lang.T("Vô bày mâm cơm đất sét chơi đi con."), chao = Lang.T("Đồ ăn cô nặn hết rồi, con dọn lên bàn đi."), meo = Lang.T("Dĩa lớn con để giữa, ly nước để ngoài mép cho dễ lấy."), it = Lang.T("Mâm cơm còn ít món quá, thêm vài món nữa đi con."), day = Lang.T("Hết chỗ để rồi con ơi."), xong = Lang.T("Nhìn mà cô đói bụng luôn. Con đem về hay gói lại đem tặng?"), ve = Lang.T("Để chỗ mát nghen con, phơi nắng là nứt."), goi = Lang.T("Để cô lót giấy báo cho khỏi mẻ dĩa."),
            },
            new Do
            {
                le = "tt", ai = "ped-nonla", be = "ped-be", de = 3, kieu = 1, mieng = 8, r = 13, cao = 11, dau = 21,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Mâm Trung Thu"), ngan = Lang.T("mâm Trung Thu"), ban = Lang.T("Bàn bày mâm Trung Thu"), nut = Lang.T("Bày mâm"), tua = Lang.T("Bày mâm Trung Thu"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên mâm, chạm mâm để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Bày tiếp"),
                moi = Lang.T("Vô bày mâm Trung Thu chơi đi con, rằm tới nơi rồi."), chao = Lang.T("Đồ cô để sẵn đây, con thích món nào thì bày món đó."), meo = Lang.T("Dĩa bánh để giữa, trái cây để xung quanh cho đều."), it = Lang.T("Mâm còn ít món quá, thêm vài món nữa đi con."), day = Lang.T("Hết chỗ để rồi con ơi."), xong = Lang.T("Đẹp quá ta. Con đem về hay gói lại đem tặng?"), ve = Lang.T("Đem về để ngay cửa sổ, tối ngồi coi trăng cho vui nghen con."), goi = Lang.T("Để cô bọc giấy kiếng đỏ cho đẹp."),
            },
            new Do
            {
                le = "hw", ai = "ped-man", be = "ped-be", de = 3, kieu = 1, mieng = 7, r = 16, cao = 12, dau = 26,
                cho = new[] { (0, 6), (-11, 11), (11, 11), (-6, 2), (6, 2), (-15, 5), (15, 5), (0, 12), (0, 0) },
                ten = Lang.T("Nghĩa địa mini"), ngan = Lang.T("nghĩa địa mini"), ban = Lang.T("Bàn làm nghĩa địa mini"), nut = Lang.T("Làm nghĩa địa mini"), tua = Lang.T("Làm nghĩa địa mini"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món đặt lên đất, chạm chậu để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"), tiep = Lang.T("Làm tiếp"),
                moi = Lang.T("Em ơi, vô làm cái nghĩa địa mini chơi Halloween nè."), chao = Lang.T("Bia mộ với bí anh làm sẵn rồi, em đặt lên đất đi."), meo = Lang.T("Con ma em để phía sau, cho nó ló cái đầu lên thôi."), it = Lang.T("Còn trống nhiều quá, thêm vài món nữa đi em."), day = Lang.T("Hết chỗ để rồi em ơi."), xong = Lang.T("Nhìn cũng ghê ghê đó. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Tối tắt đèn, để cây đèn pin phía sau nhìn mới đã."), goi = Lang.T("Đợi anh kiếm cái hộp cho vừa."),
            },
            new Do
            {
                le = "xm", ai = "ped-thao", be = "ped-be", de = 3, kieu = 1, mieng = 7, r = 11, rt = 1, cao = 23, dau = 16,
                cho = new[] { (0, 23), (-5, 11), (5, 11), (-9, 2), (9, 2), (0, 6), (0, 14), (-4, 17), (0, 0) },
                ten = Lang.T("Cây thông tự trang trí"), ngan = Lang.T("cây thông"), ban = Lang.T("Bàn trang trí cây thông"), nut = Lang.T("Trang trí cây thông"), tua = Lang.T("Trang trí cây thông"), dem = Lang.T("{0}/{1} món"), nhac = Lang.T("Kéo từng món treo lên cây, chạm cây để đổi màu, hoặc ← → chọn, Space treo, ↓ gỡ"), tiep = Lang.T("Treo tiếp"),
                moi = Lang.T("Em ơi, vô trang trí cây thông nhỏ nè."), chao = Lang.T("Đồ treo ở trong khay đó, em thích món nào thì treo món đó."), meo = Lang.T("Ngôi sao em gắn trên ngọn, vớ treo thấp thấp cho khỏi xệ cành."), it = Lang.T("Cây còn trống quá, treo thêm đi em."), day = Lang.T("Kín cây rồi đó em."), xong = Lang.T("Xinh ghê. Em đem về hay gói lại đem tặng?"), ve = Lang.T("Cây giả nên khỏi tưới, lâu lâu phủi bụi là được."), goi = Lang.T("Chờ chị cột cái nơ nha."),
            },
        };
        /// <summary>người quen nhận món không phải bông</summary>
        static string NhanMon(string ai) => ai == "ba_tu" ? Lang.T("Con tự làm hả? Khéo tay quá chừng. Để bà bày ngay phòng khách.") : ai == "be_na" ? Lang.T("Trời ơi đẹp quá chú ơi! Con để trên bàn học nha.") : ai == "lan_nguoi_yeu" ? Lang.T("Anh tự làm thiệt hả? Đẹp ghê. Để tui bày trên bàn.") : ai == "chu_nam_ga" ? Lang.T("Con khéo tay dữ. Để chú kiếm chỗ nào con Đại Ca không mổ tới.") : Lang.T("Đẹp dữ em! Để chị bày ngay cửa sổ, làm mệt thì ngó chút cho đỡ mỏi mắt.");
    }
}
