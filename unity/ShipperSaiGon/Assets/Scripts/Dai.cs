// Bản 2.1 đợt 3: đài khuya và loa phường. Chỉ có ở bản giờ thật.
// Đài (kỷ vật kv-dai, Ông Sáu cho): từ 19h tới 4h sáng giờ phố, chương trình "Thư Khuya" của Diệu đọc một lá thư chưa đọc. Nghe hết lá đó thì đêm ấy chỉ còn nhạc. Bỏ đêm nào không mất lá nào.
//   Người mình từng giúp ngoài đường (Happenings: "hapc:<mã>.<câu số mấy>" = ngày chọn lần đầu) bữa sau gửi thư kể lại. Thư riêng xen với thư chung.
//   Nghe được 6 lá thì Diệu chừa chỗ cho mình gửi một chuyện (ba chuyện để chọn): đêm sau đài đọc, ít bữa sau có người trả lời.
// Loa phường: 17h giờ phố, đang ở khu nhà trọ thì loa đọc một thông báo. Mỗi cái đọc một lần, hết thì thôi.
// Lưu trong Life: "dk:<mã>" ngày phố đã nghe, "dk_d" đêm nghe gần nhất, "dk_c" lá gần nhất là thư riêng, "dk_me" chuyện mình gửi (1..3), "dk_md" ngày gửi, "lp" đã đọc mấy thông báo, "lp_d" ngày đọc gần nhất.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Letter
    {
        public string id, who, text, host; public Func<bool> can; public int kind; // kind: 0 thư chung, 1 thư riêng (có điều kiện), 2 thư của mình và thư trả lời
        public bool Heard => Life.N("dk:" + id) > 0;
        public string Short { get { int i = who.IndexOf(','); return i < 0 ? who : who.Substring(0, i); } } // tên trong sổ thư: bỏ phần sau dấu phẩy
    }

    public static class Dai
    {
        const int H0 = 19, H1 = 28, ASK = 6; // giờ phát; nghe mấy lá thì được gửi chuyện
        public static bool On(Game g) => Market.On(g);
        static int Day => Game.I == null ? 0 : Game.I.day;
        /// <summary>vừa chọn câu thứ k trong một chuyện ngoài đường (Happenings.Enter)</summary>
        public static void Chose(Game g, string hap, int k) { if (Life.N("hapc:" + hap + "." + k) == 0) Life.Set("hapc:" + hap + "." + k, Mathf.Max(1, g.day)); }
        static bool Did(string hap, int pick) { int d = Life.N("hapc:" + hap + "." + pick); return d > 0 && Day > d; }
        static bool After(string id, int days) => Life.N("dk:" + id) > 0 && Day >= Life.N("dk:" + id) + days;
        static Letter L(string id, string who, string text, string host, int kind = 0, Func<bool> can = null) => new Letter { id = id, who = who, text = text, host = host, kind = kind, can = can };

        public static Letter[] All => _All.V;
        static readonly Tr<Letter[]> _All = new Tr<Letter[]>(() => new[]
        {
            // ---------- thư chung ----------
            L("bun", Lang.T("Chị Tư bán bún, Bến Mới"), Lang.T("Ba giờ sáng tôi dậy nấu nước lèo, mở đài nghe cho có tiếng người. Bữa hổm lo nghe quá, tôi nêm mắm hai lần. Khách ăn không ai nói gì, có ông còn kêu thêm tô nữa. Từ đó tôi nêm vậy luôn, chỉ sợ người ta hỏi bí quyết thì không biết trả lời sao."), Lang.T("Chị cứ nói bí quyết gia truyền là được chị ơi.")),
            L("ngay", Lang.T("Một bạn năm hai, ký túc xá"), Lang.T("Phòng em bốn đứa, ba đứa kia ngáy ba kiểu khác nhau. Trước em phải đeo tai nghe mở đài mới ngủ được. Giờ nghỉ hè, tụi nó về quê hết, phòng im ru, em nằm tới hai giờ sáng. Em có nhắn vô nhóm nói nhớ tụi nó, mà không dám nói nhớ cái gì."), Lang.T("Em nói thiệt đi. Biết đâu ở quê tụi nó cũng đang khó ngủ.")),
            L("chuot", Lang.T("Chú Bền gác kho, Phố Mới"), Lang.T("Tôi gác kho ban đêm. Có con chuột cứ mười hai giờ là đi ngang cửa, đúng giờ hơn thằng đổi ca của tôi. Mấy bữa nay không thấy nó. Tôi để miếng bánh ngay chỗ cũ, sáng ra bánh còn nguyên. Nói ra người ta cười, chớ tôi cũng hơi lo."), Lang.T("Chú để thêm bữa nữa coi sao. Có gì nhắn cho Diệu biết nha chú.")),
            L("trada", Lang.T("Chị Hai trà đá, cổng bệnh viện"), Lang.T("Có ông bác ngày nào cũng mua hai ly trà đá, uống một ly, còn một ly để đó tới khi đá tan. Tôi quen mặt ổng mà không dám hỏi. Hôm qua ổng dắt bác gái ra, tay bác còn đeo cái vòng của bệnh viện. Hai người ngồi uống hết hai ly rồi ra bắt xe về. Bữa đó tôi không lấy tiền."), Lang.T("Dạ, Diệu chúc hai bác mạnh khỏe.")),
            L("du", Lang.T("Người giấu tên, Biển Hạnh Phúc"), Lang.T("Hồi lớp mười tôi mượn thằng bạn cây dù rồi quên trả. Giờ hai đứa hơn ba mươi, nó mới dọn về gần nhà tôi. Hôm qua nó qua chơi, lúc về trời mưa, tôi đưa đúng cây dù đó. Nó cầm đi, còn hứa mai trả. Vậy là tôi trả rồi, hay là nó đang thiếu tôi cây dù?"), Lang.T("Câu này Diệu chịu. Bạn nào rành thì nhắn về giùm.")),
            L("botgiat", Lang.T("Nhi, nhân viên siêu thị"), Lang.T("Ngày nào cũng có người hỏi em bột giặt ở đâu, em chỉ quầy số bảy, chỉ riết thành quen miệng. Bữa em nghỉ, đi siêu thị khác mua đồ, kiếm bột giặt không ra, phải hỏi bạn nhân viên. Bạn đó không ngẩng đầu lên, nói quầy số bảy. Em ra tới nơi thì đúng quầy số bảy thiệt."), Lang.T("Vậy mai mốt Diệu cứ ra quầy số bảy trước ha.")),
            L("dongho", Lang.T("Chú Bảy sửa đồng hồ, chợ cũ"), Lang.T("Có cô đem cái đồng hồ của ba cô tới, dặn tôi lau thôi, đừng sửa. Nó đứng ở bốn giờ mười. Tôi lau xong lỡ tay lên dây, nó chạy lại. Tôi hoảng quá, ngồi canh tới đúng bốn giờ mười rồi cho nó ngừng y như cũ. Cô tới lấy, nhìn mặt đồng hồ, cảm ơn tôi hai lần."), Lang.T("Dạ, chú Bảy ngồi canh vậy chắc cũng lâu.")),
            L("xebuyt", Lang.T("Tài xế chuyến xe buýt chót"), Lang.T("Chuyến mười giờ đêm có cô bé hay ngủ gục, xuống trạm nào tôi thuộc rồi. Tới trạm tôi thắng mạnh hơn chút xíu cho cô giật mình dậy. Tối kia cô xuống xe rồi còn quay lại nói: chú ơi con thức mà, chú thắng êm êm giùm con. Tôi quê quá, quên đóng cửa xe."), Lang.T("Cô bé mà có nghe đài thì mai chào chú tài xế một tiếng nha.")),
            L("loc", Lang.T("Anh Lộc, Hội Phố"), Lang.T("Tôi không có chuyện gì để kể hết. Tôi chỉ muốn nghe thử tên mình trên đài coi ra sao. Tôi tên Nguyễn Văn Lộc."), Lang.T("Dạ. Anh Nguyễn Văn Lộc. Anh Lộc ở Hội Phố. Chúc anh Lộc ngủ ngon.")),
            L("lan", Lang.T("Chị Lành, chăm người già"), Lang.T("Tôi chăm một bà cụ lẫn. Sáng nào bà cũng hỏi cô là ai, tôi lại nói tên tôi. Hôm qua bà không hỏi. Bà kéo tôi ngồi xuống, lấy lược chải đầu cho tôi, gọi tôi bằng tên con gái bà. Tóc tôi mới gội, đâu có rối. Tôi cũng ngồi cho bà chải."), Lang.T("Diệu mở một bài nhẹ thôi nha. Chút nữa mình nói chuyện tiếp.")),
            L("banhtrang", Lang.T("Bạn trai của Thúy"), Lang.T("Quen ba năm, lần nào Thúy cũng nói ăn gì cũng được. Em ghi lại mấy món Thúy chê, được bốn trang giấy. Có đúng một món chưa chê lần nào là bánh tráng trộn của dì bán trước cổng trường. Tuần rồi dì nghỉ bán. Ai biết dì dọn đi đâu thì nhắn giùm em, em cần gấp."), Lang.T("Ai biết thì nhắn liền giùm nha, chuyện này coi bộ gấp thiệt.")),
            L("wifi", Lang.T("Nhà số 4, không ghi hẻm nào"), Lang.T("Nhà số 5 mượn tôi cái nồi hai tháng chưa trả. Tôi ngại hỏi, nên đổi tên wifi nhà tôi thành \"Nhà số 5 trả nồi\". Ba bữa sau có người để cái nồi trước cửa. Tối đó tôi dò wifi, thấy có mạng mới tên là \"Nồi thủng sẵn nha\"."), Lang.T("Hai nhà cách nhau có bức vách. Thôi mai gặp nhau nói chuyện đi.")),
            L("ongngoai", Lang.T("Ông ngoại bé Bắp"), Lang.T("Cháu tôi học lớp một, cô giáo kêu tả con vật nuôi trong nhà. Nhà tôi không nuôi con gì nên nó tả tôi. Nó viết ông ngoại hay nằm võng, kêu hoài mới dậy, thích ăn cơm cháy. Cô cho chín điểm, phê là tả rất giống. Mà cô có gặp tôi lần nào đâu."), Lang.T("Dạ, chắc cô đọc thấy thương quá nên cô tin.")),
            L("xedap", Lang.T("Cô Sương, năm mươi tám tuổi"), Lang.T("Cô mới tập chạy xe đạp. Hồi nhỏ nhà không có xe, lớn lên thì bận. Tối nào cô cũng ra bãi đất trống tập, nghĩ là té cũng không ai thấy. Hôm qua cô chạy được trọn một vòng, mừng quá la lên. Mấy nhà xung quanh bật đèn, có người vỗ tay. Vậy là tối nào người ta cũng coi."), Lang.T("Cô chạy giỏi rồi thì ghé đài chở Diệu một vòng nha cô.")),
            L("xetai", Lang.T("Anh Lực lái xe tải"), Lang.T("Tôi chạy đường dài, tối nghe đài cho tỉnh. Con gái tôi năm tuổi gọi hỏi ba đang ở đâu. Tôi nói ba đang ở chỗ có nhiều đèn. Nó nói nhà mình cũng có đèn mà. Mẹ nó kể tối đó nó bật hết đèn trong nhà, không cho ai tắt. Mai tôi về tới."), Lang.T("Anh Lực chạy cẩn thận nha. Mệt thì tấp vô nghỉ.")),
            L("chuot2", Lang.T("Lại là chú Bền gác kho"), Lang.T("Con chuột về rồi. Nó dắt theo bốn con nhỏ, đi thành hàng, cũng đúng mười hai giờ. Giờ tối nào tôi cũng phải để năm miếng bánh. Chủ kho mà có nghe đài thì cho tôi xin lỗi trước."), Lang.T("Diệu mừng cho chú Bền. Còn chủ kho thì chắc giờ này ngủ rồi, chú đừng lo."), 0, () => After("chuot", 4)),
            L("banhtrang2", Lang.T("Dì bán bánh tráng trộn"), Lang.T("Dì đây. Dì có đi đâu đâu, dì đau răng nên nghỉ một tuần. Đang nằm nghe đài, nghe người ta nhắc mình, dì hết hồn. Mai dì bán lại. Con Thúy với thằng gì đó ra đi, dì để dành cho hai đứa bịch nhiều trứng cút."), Lang.T("Dạ, thằng gì đó nhớ ra sớm nha."), 0, () => After("banhtrang", 3)),

            // ---------- thư riêng: người mình từng gặp ----------
            L("vi", Lang.T("Chú Hòa thợ sơn"), Lang.T("Bữa trước tôi rớt cái ví, có chú shipper lượm được đem nộp phường. Tôi gọi cảm ơn mà run quá, nói không hết câu, nên viết thêm ở đây. Trong ví có tấm hình con gái tôi hồi bốn tuổi. Giờ nó mười chín, coi lại tấm hình rồi nói ba ơi hồi đó con xấu quá. Tôi thì thấy đẹp."), Lang.T("Dạ chú, hình con mình thì tấm nào cũng đẹp. Bạn shipper mà nghe được chắc cũng vui."), 1, () => Did("vi_roi", 1)),
            L("bacu", Lang.T("Bà Sáu Lựu, cháu nội viết giùm"), Lang.T("Bữa đó bà đi chợ về, xe đông quá, đứng hoài không dám bước. Có cậu shipper dựng xe, dắt bà qua tới bên kia. Bà có cho cậu gói kẹo hay chưa, giờ bà quên mất rồi. Nếu chưa thì cậu ghé nhà, bà để dành. Nhà bà có cây vú sữa trước cửa. Cháu viết thêm: nhà em đốn cây vú sữa lâu rồi, bà nhớ nhà cũ."), Lang.T("Dạ, bà Sáu cứ để dành đó. Thế nào cũng có người ghé."), 1, () => Did("qua_duong", 1)),
            L("cuoi", Lang.T("Vợ chồng Khánh và Vy"), Lang.T("Tụi em mới cưới. Trong album có tấm chụp ngoài phố, phía sau có anh shipper đứng chống xe. Bên nội tưởng ảnh là bà con bên ngoại, bên ngoại tưởng bên nội, hai bên hỏi nhau cả buổi. Giờ má chồng em cứ thắc mắc sao đám cưới không thấy ảnh tới. Anh shipper có nghe thì bữa nào ghé nhà em ăn cơm."), Lang.T("Vậy là có bà con hai bên luôn rồi. Diệu chúc hai bạn trăm năm hạnh phúc."), 1, () => Did("anh_cuoi", 1)),
            L("bongbong", Lang.T("Mẹ bé Sóc"), Lang.T("Con tôi được anh shipper mua cho trái bong bóng xanh. Nó cột vô cổ tay, đi ngủ cũng không chịu tháo. Sáng dậy bong bóng xì hết, nằm xẹp kế gối. Nó vuốt vuốt rồi nói nhỏ: nó ngủ đó mẹ. Tôi không biết trả lời sao, nên đi rón rén luôn."), Lang.T("Dạ, vậy Diệu cũng đọc nhỏ lại."), 1, () => Did("bong_bong", 2)),
            L("lop", Lang.T("Tiệm sửa xe Tám Lốp"), Lang.T("Con mèo cam hay nằm giữa đường là mèo tiệm tôi, tên nó là Lốp. Dạo này cứ có người dừng xe, ẵm nó lên lề rồi gãi bụng nó. Giờ nghe tiếng thắng xe là nó nằm ngửa ra chờ sẵn. Bà con thương thì cứ gãi, đừng ẵm. Nó sáu ký, tôi ẵm còn trẹo lưng."), Lang.T("Bà con chạy xe khúc đó nhớ chậm lại nha, có mèo Lốp nằm đường."), 1, () => Did("meo_duong", 1) || Did("meo_duong", 2)),
            L("ongnuoc", Lang.T("Đám nhỏ hẻm 9"), Lang.T("Tụi con ở hẻm 9. Bữa ống nước bể, tụi con đang tắm thì có anh shipper gọi người ta tới sửa mất tiêu. Tụi con không có giận đâu. Tụi con chỉ muốn hỏi ảnh có biết chừng nào ống nước bể nữa không."), Lang.T("Mấy đứa đừng có tự làm bể nha. Diệu nói trước đó."), 1, () => Did("ong_nuoc", 2)),
            L("den", Lang.T("Ba của thằng nhỏ thả đèn"), Lang.T("Đêm rằm con tôi thả đèn trời, đèn mắc trên cây, có anh shipper leo lên gỡ giùm. Nó ước cho tôi hết đau lưng. Nói thiệt là lưng tôi vẫn đau. Mà bữa nào nó hỏi, tôi cũng đứng thẳng lên cho nó coi."), Lang.T("Anh nhớ đi khám nha anh. Diệu không có nói với bé đâu."), 1, () => Did("den_mac", 1)),
            L("cauhon", Lang.T("Quân, người quỳ trên cầu ván"), Lang.T("Em là đứa cầu hôn ở hồ bữa rằm, có anh shipper quay clip giùm. Vợ sắp cưới của em coi lại, cổ nói lúc em quỳ cổ không thấy gì hết, tại đèn trời bay ngang chói mắt. Cổ gật đại. Giờ em hơi lo, mà thiệp thì in rồi."), Lang.T("Quân về hỏi cổ lại lần nữa cho chắc đi. Nhớ chọn chỗ nào ít đèn."), 1, () => Did("cau_hon", 1)),
            L("aotrang", Lang.T("Thư không ghi tên, giấy hơi ẩm"), Lang.T("Cảm ơn anh shipper cho em quá giang xuống chân đồi. Em đi bộ đường đó lâu lắm rồi, ít ai chịu dừng xe. Em có để lại chút tiền xăng. Bữa nào không có tiền thì em để bông. Anh đừng quay lại kiếm em nha, đường khuya trơn lắm."), Lang.T("Lá thư này không có dấu bưu điện. Diệu hỏi rồi, trong đài không ai biết ai đem tới. Thôi, mình nghe nhạc nha."), 1, () => Did("ao_trang", 1)),
            L("dinga", Lang.T("Dì Nga, chủ nhà trọ"), Lang.T("Thằng nhỏ thuê phòng nhà tôi có con mèo bỏ đi. Nó chạy kiếm cả buổi, kiếm được, ẵm về, mặt mũi tèm lem mà cười. Tôi không biết nói gì nên nấu nồi canh đem lên. Nhờ đài nhắn với nó, cái nồi chừng nào rảnh thì trả, tôi không có gấp."), Lang.T("Dì Nga ơi, nhắn trên đài vầy là cả thành phố biết rồi đó dì."), 1, () => Life.N("cat_found") > 0),
            L("thaykhoi", Lang.T("Thầy Khôi, dạy đàn"), Lang.T("Tôi bán cây đàn cho một em trong hẻm. Tối tôi hay đi bộ ngang đó, nghe em tập một bài, lần nào cũng vấp đúng một chỗ. Tối qua em đàn một lèo tới hết. Tôi đứng dưới đường vỗ tay, có người đi ngang tưởng tôi đập muỗi."), Lang.T("Dạ thầy, vậy tối nay thầy đi bộ sớm sớm, biết đâu có bài mới."), 1, () => (Town.Has("nhac-piano") || Town.Has("nhac-organ")) && Songs.Known > 0),
            L("cohanh", Lang.T("Cô Hạnh, dạy tiểu học"), Lang.T("Cô có bán cái bàn giáo viên cho một em shipper mà quên dặn: hộc bàn hay kẹt, phải nhấc lên một chút rồi mới kéo. Trong đó còn mấy tờ giấy của học trò, cô cố ý để lại. Em đọc xong thì xếp lại như cũ giùm cô. Có đứa giờ làm bác sĩ rồi."), Lang.T("Em nào có bài kiểm điểm trong đó thì tự nhận nha."), 1, () => Town.Has("truong-bancogiao")),
            L("thaca", Lang.T("Một chú câu cá ngoài bến"), Lang.T("Có cậu kia câu được cá thì đem về nuôi, nuôi mập rồi đem ra sông thả. Tôi ngồi câu gần đó, lát sau dính ngay con mới thả. Nó ngó tôi, tôi ngó nó. Thôi tôi cũng thả luôn. Cậu có thả nữa thì đi xa xa chỗ tôi chút nghen, tôi còn phải đem cá về cho vợ."), Lang.T("Diệu nhắn giùm chú rồi đó. Bữa nào không có cá thì chú ghé chợ."), 1, () => Life.N("hc_tha") >= 3),
            L("ghexom", Lang.T("Ông tập dưỡng sinh, công viên khu trọ"), Lang.T("Công viên gần nhà tôi mới có thêm đồ, nghe nói bà con trong xóm góp tiền làm. Sáng nào tập xong tôi cũng ra đó ngồi. Bữa kia có cặp trai gái ngồi trước, tôi ngại nên đi thêm một vòng, rồi thêm một vòng nữa. Tuần này tôi sụt được một ký."), Lang.T("Dạ, vậy cặp đó cứ ngồi tiếp giùm bác nha."), 1, () => Xom.DoneCount > 0),

            // ---------- chuyện mình gửi, có người trả lời ----------
            L("me1", Lang.T("Một bạn shipper ở hẻm 15/1"), Lang.T("Em đi giao hàng cả ngày. Về tới cửa là mèo nhà em ngồi sẵn, em cứ tưởng nó mừng em. Bữa kia em về mà quên mua pate. Nó ngó cái túi, ngó em, rồi quay lưng đi vô. Từ đó em biết nó mừng cái túi."), Lang.T("Bạn shipper đừng buồn. Cái túi đó cũng nhờ bạn xách về mà."), 2, () => Life.N("dk_me") == 1 && Day > Life.N("dk_md")),
            L("me2", Lang.T("Một bạn shipper ở hẻm 15/1"), Lang.T("Em ở trọ trong hẻm. Ai cũng biết em đi giao hàng nên hay nhờ em đem đồ qua nhà khác, từ nhà số ba qua nhà số bảy, đi bộ có hai phút. Không ai trả tiền ship. Mà tối em về phòng là thấy bịch chè treo ngoài cửa, không ghi tên ai."), Lang.T("Diệu cũng muốn dọn về hẻm đó ở."), 2, () => Life.N("dk_me") == 2 && Day > Life.N("dk_md")),
            L("me3", Lang.T("Một bạn shipper ở hẻm 15/1"), Lang.T("Có chị khách đơn nào cũng ghi: để trước cửa, đừng bấm chuông, em bé đang ngủ. Em giao riết quen, tới nhà chị là đi nhón chân. Bữa kia thấy ghi chú đổi: bấm chuông thoải mái, bé đi học rồi. Em đứng trước cửa tự nhiên thấy vui, mà bấm chuông lại run."), Lang.T("Diệu đọc tới đây cũng thấy vui lây."), 2, () => Life.N("dk_me") == 3 && Day > Life.N("dk_md")),
            L("tl1", Lang.T("Chị Xuân, nuôi mười một con mèo"), Lang.T("Nghe bạn shipper kể mà chị cười. Nhà chị mười một con, chị về tới là mười một con ra đón cái túi. Bữa chị nằm viện ba ngày, về không cầm theo gì hết. Tụi nó vẫn ra đủ, nằm quanh cái ghế chị ngồi. Chắc tụi nó mừng cả hai, tại tụi nó không nói thôi."), Lang.T("Bạn shipper nghe chưa. Mai về thử không cầm túi coi."), 2, () => Life.N("dk_me") == 1 && After("me1", 2)),
            L("tl2", Lang.T("Nhà số bảy"), Lang.T("Chè đó của nhà tôi. Tôi treo mấy bữa mà không thấy chú shipper hỏi, tưởng chú chê. Nghe đài mới biết. Mai tôi nấu chè đậu trắng, treo chỗ cũ nghen. Còn bịch chè bữa thứ hai thì không phải tôi, chắc của nhà số ba."), Lang.T("Vậy là hai nhà lận. Bạn shipper nhớ ăn cho hết."), 2, () => Life.N("dk_me") == 2 && After("me2", 2)),
            L("tl3", Lang.T("Chị khách của bạn shipper"), Lang.T("Chị nghe đài mà giật mình, đúng là nhà chị rồi. Bé nhà chị tên Bơ, mới vô lớp mầm. Nó hỏi người bấm chuông là ai, chị nói chú đó giao đồ cho nhà mình hoài mà toàn đi nhón chân. Lần sau em cứ bấm chuông nha, nó đòi ra mở cửa."), Lang.T("Bé Bơ ơi, chú shipper sắp tới đó."), 2, () => Life.N("dk_me") == 3 && After("me3", 2)),
        });
        public static readonly string[] MineLb = { "me1", "me2", "me3" };

        public static int HeardN { get { int n = 0; foreach (var l in All) if (l.Heard) n++; return n; } }
        /// <summary>tổng số lá nghe được trong một đời chơi (chuyện mình gửi chỉ có một, trả lời một)</summary>
        public static int Total { get { int n = 2; foreach (var l in All) if (l.kind < 2) n++; return n; } }
        public static bool Night(Game g) { float h = g.Hour; return h >= H0 && h < H1 || h < 4; }

        /// <summary>lá thư đêm nay; null: chưa tới giờ, nghe rồi, hoặc hết thư</summary>
        public static Letter Tonight(Game g)
        {
            if (!On(g) || !Night(g) || Life.N("dk_d", -1) == g.day) return null;
            Letter any = null, own = null; foreach (var l in All) { if (l.Heard || l.can != null && !l.can()) continue; if (l.kind == 2) return l; if (l.kind == 1) { if (own == null) own = l; } else if (any == null) any = l; }
            return own != null && (any == null || Life.N("dk_c") == 0 && HeardN > 0) ? own : any ?? own; // lá đầu tiên là thư chung, sau đó thư riêng xen với thư chung
        }
        public static void Heard(Game g, Letter l)
        {
            Life.Set("dk_d", g.day); if (l.Heard) return; Life.Set("dk:" + l.id, Mathf.Max(1, g.day)); Life.Set("dk_c", l.kind == 1 ? 1 : 0); Life.Soul(g, 1); if (l.kind > 0) Needs.Buff("vui");
        }
        public static bool CanSend => HeardN >= ASK && Life.N("dk_me") == 0;
        public static void Send(Game g, int k) { Life.Set("dk_me", k); Life.Set("dk_md", g.day); }

        // ---------- lời chào của Diệu ----------
        static readonly Tr<string[]> _Hi = new Tr<string[]>(() => new[]
        {
            Lang.T("Đây là Thư Khuya, Diệu đọc. Tối nay có một lá thư."), Lang.T("Chào bà con còn thức. Đây là Thư Khuya, Diệu đọc."), Lang.T("Thư Khuya đây. Diệu mới pha ly trà, mình bắt đầu nha."), Lang.T("Đây là Thư Khuya. Ai đang nằm thì cứ nằm nghe, khỏi ngồi dậy."), Lang.T("Thư Khuya, Diệu đọc. Bữa nay thùng thư có mấy lá, Diệu bốc đại một lá."),
        });
        public static string Hi(Game g) => g.weather.Raining ? Lang.T("Đây là Thư Khuya, Diệu đọc. Ngoài trời đang mưa. Ai còn phơi đồ thì chạy ra lấy vô, Diệu chờ.") : g.Hour >= 24 || g.Hour < 4 ? Lang.T("Quá nửa đêm rồi mà còn người nghe. Đây là Thư Khuya, Diệu đọc nhỏ thôi nha.") : _Hi.V[HeardN % _Hi.V.Length];
        static readonly Tr<string[]> _Off = new Tr<string[]>(() => new[] { Lang.T("Ban ngày đài đọc giá heo hơi với tin tìm xe bị mất. Thư Khuya bảy giờ tối mới có."), Lang.T("Đang giờ tập thể dục, có người hô một hai ba bốn. Tối mở lại nghe thư."), Lang.T("Ban ngày sóng rè quá, nghe tiếng được tiếng mất. Tối sóng rõ hơn.") });
        /// <summary>mở đài mà không có thư: nói vì sao</summary>
        public static string Why(Game g) => !Night(g) ? _Off.V[(g.day + (int)g.Hour) % _Off.V.Length] : Life.N("dk_d", -1) == g.day ? Lang.T("Thư tối nay đọc rồi. Giờ đài mở nhạc tới sáng.") : Lang.T("Tối nay thùng thư trống. Diệu mở nhạc, ai có chuyện gì thì nhắn về.");

        // ---------- loa phường ----------
        static readonly Tr<string[]> _Loa = new Tr<string[]>(() => new[]
        {
            Lang.T("Alô, alô. Chiều nay cúp nước từ hai giờ tới năm giờ. Bây giờ là năm giờ. Bà con xài nước lại bình thường."),
            Lang.T("Nhà nào có con gà trống gáy lúc hai giờ sáng, đề nghị chỉnh lại giờ cho gà."),
            Lang.T("Có người lượm được một chiếc dép, chân trái, số ba mươi chín. Ai đang đi một chiếc thì lên phường nhận."),
            Lang.T("Đề nghị bà con hát karaoke nghỉ trước mười giờ đêm. Riêng nhà số 8 nghỉ trước chín giờ, theo nguyện vọng của cả hẻm."),
            Lang.T("Thứ bảy này tổng vệ sinh, bà con nhớ đem chổi. Lần trước có người đem ghế ra ngồi coi."),
            Lang.T("Cháu Tí sáu tuổi đi lạc ở chợ, hiện đang ngồi ở phường ăn kem. Cháu nói ba mẹ cứ từ từ, cháu không gấp."),
            Lang.T("Nhắc lại, thả diều phải tránh xa dây điện. Con diều hình con cá đang mắc trên cột số 4, chủ diều lên phường gặp anh Bình."),
            Lang.T("Lớp dưỡng sinh sáng mai dời qua năm giờ rưỡi, vì năm giờ không ai dậy nổi, kể cả cô giáo."),
            Lang.T("Bà con phơi đồ ngoài dây phơi chung nhớ ghi tên. Phường đang giữ mười một cái quần đùi giống nhau."),
            Lang.T("Ai mượn cái thang của phường thì đem trả giùm. Loa này đang rè mà không leo lên sửa được."),
            Lang.T("Thùng xanh bỏ rác thường, thùng vàng bỏ rác tái chế. Con mèo nằm trong thùng vàng không phải rác, bà con đừng đậy nắp."),
            Lang.T("Kết quả thi hẻm sạch đẹp: hẻm mình hạng nhì. Có hai hẻm dự thi."),
            Lang.T("Tối nay phường chiếu phim ngoài sân, phim gì thì chưa biết. Bà con tự đem ghế với nhang muỗi."),
            Lang.T("Tìm chủ con két đậu trên nóc phường từ sáng tới giờ. Két nói được hai câu: khách tới kìa, hết tiền rồi."),
            Lang.T("Bác Tám gửi lời cảm ơn bà con xách nước qua chữa cháy chiều hôm qua. Bác nói lúc đó bác đang nướng khô mực."),
            Lang.T("Xe kem được vô hẻm từ ba giờ tới năm giờ chiều. Đề nghị vặn nhỏ nhạc lại, phụ huynh phản ánh là tụi nhỏ học bài không vô."),
            Lang.T("Loa phường xin nghỉ ít lâu để sửa. Bà con thấy yên tĩnh quá thì ráng chờ."),
        });
        public static int LoaN => _Loa.V.Length;
        /// <summary>gọi chừng mỗi giây (Market.Step): tới giờ loa thì đọc một thông báo</summary>
        public static void Tick(Game g)
        {
            float h = g.Hour; if (!On(g) || h < 17 || h >= 19 || g.day < 2 || Maps.cur != Maps.homeMap || Life.N("lp_d", -1) == g.day) return;
            int k = Life.N("lp"); if (k >= _Loa.V.Length) return;
            Life.Set("lp_d", g.day); Life.Set("lp", k + 1); Synth.Static(); g.ui.Notify(_Loa.V[k], Lang.T("Loa phường"));
        }
    }

    public class RadioScreen : IMinigame, IPadBook
    {
        const int PER = 9, LH = 18; const float CPS = 46; // số chữ hiện ra mỗi giây
        readonly Game g; int frames, st, page; float T, ty; Letter cur; readonly string hi; string why; // st: 0 coi sổ thư, 1 Diệu chào, 2 đọc thư, 3 Diệu nói, 4 hỏi có gửi chuyện không
        static readonly RectInt Pic = new RectInt(34, 38, 150, 84), Doc = new RectInt(192, 38, 412, 258), PageBtn = new RectInt(34, 128 + PER * 21, 150, 20);
        static RectInt Row(int i) => new RectInt(34, 128 + i * 21, 150, 20);

        RadioScreen(Game g) { this.g = g; hi = Dai.Hi(g); cur = Dai.Tonight(g); why = Dai.Why(g); st = cur != null ? 1 : 0; Synth.Static(); if (cur != null) { int k = 0; foreach (int m in new[] { 67, 72, 76, 79 }) { int n = m; Toys.After(.7f + k++ * .28f, () => Synth.Note(Synth.ELEC, n, .3f)); } } }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new RadioScreen(g); }
        void Close() { Sfx.Play("click"); Synth.StopAll(); g.ui.minigame = null; g.home?.Refresh(); }
        public bool Reading => st > 0;
        string Said => st == 1 ? hi : cur == null ? why : cur.text;

        void Next()
        {
            if (st == 0 || st == 4) return; if (ty * CPS < Said.Length && st < 3) { ty = 999; return; }
            if (st == 1) { st = 2; ty = 0; Sfx.Play("click", .5f); } else if (st == 2) { st = 3; Dai.Heard(g, cur); Sfx.Play("click", .5f); } else { st = Dai.CanSend ? 4 : 0; page = 0; Sfx.Play("click", .5f); }
        }
        public void Key(int n) { if (frames < 3) return; if (st == 4) { if (n >= 0 && n < 4) Pick(n); return; } if (n == -1 || n == -2) { if (st == 0) Close(); else Next(); } }
        void Pick(int k) { if (k < 3) { Dai.Send(g, k + 1); Sfx.Play("win", .5f); why = Lang.T("Gửi rồi. Tối mai mở đài nghe thử coi Diệu đọc ra sao."); } else Sfx.Play("click"); cur = null; st = 0; }
        static List<Letter> Had() { var l = new List<Letter>(); foreach (var x in Dai.All) if (x.Heard) l.Add(x); l.Sort((a, b) => Life.N("dk:" + b.id) - Life.N("dk:" + a.id)); return l; }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; ty += dt; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Lang.T("Radio cũ"), 38, 14, Pal.White, 0);
            c.TextOutlined(u.F10, string.Format(Lang.T("Đã nghe {0}/{1} lá thư"), Dai.HeardN, Dai.Total), 602, 16, Pal.WallYLight, 2);

            // cái đài: đang đọc thì rung nhẹ, có nốt nhạc bay ra
            GridShop.Slot(c, Pic, false); var im = Art.Img("props/room2-kv-dai"); int jig = st > 0 && (int)(T * 12) % 5 == 0 ? 1 : 0; TopView.Blit(c, im, Pic.x + Pic.width / 2, Pic.yMax - 12 - jig, 4); if (st > 0 || T < 3) Toys.EmoAt(c, (int)(T / 2.4f) % 2 == 0 ? Toys.NOTE : Toys.NOTE2, Pic.xMax - 26, Pic.y + 40, T);

            // sổ thư: lá mới nghe nằm trên
            var had = Had(); int pages = Mathf.Max(1, (had.Count + PER - 1) / PER); page = Mathf.Min(page, pages - 1); bool free = st == 0;
            for (int i = 0; i < PER; i++)
            {
                var r = Row(i); int k = page * PER + i; if (k >= had.Count) { if (i == 0 && had.Count == 0) foreach (var (s, j) in Lines(u, Lang.T("Thư nào nghe rồi thì nằm ở đây, muốn nghe lại lúc nào cũng được."), 142)) c.TextOutlined(u.F10, s, r.x + 4, r.y + 4 + j * 13, Pal.WallYLight, 0); break; }
                var l = had[k]; bool on = cur == l, hv = free && r.Contains(ms); c.Fill(r.x, r.y, r.width, r.height, Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, on || hv ? Pal.WallYLight : MarketUi.Paper); c.Text(u.F10, u.Fit(u.F10, l.Short, 140), r.x + 6, r.y + 4, l.kind > 0 ? Pal.OrangeDark : Pal.Outline, 0);
                if (click && hv) { cur = l; Sfx.Play("click"); click = false; }
            }
            if (pages > 1) { GridShop.WoodBtn(c, PageBtn, PageBtn.Contains(ms)); c.TextOutlined(u.F10, string.Format(Lang.T("Trang {0}/{1} →"), page + 1, pages), PageBtn.x + 75, PageBtn.y + 4, Pal.WallYLight, 1); if (click && free && PageBtn.Contains(ms)) { page = (page + 1) % pages; Sfx.Play("click"); click = false; } }

            // tờ thư
            c.Fill(Doc.x - 1, Doc.y - 1, Doc.width + 2, Doc.height + 2, Pal.Outline); c.Fill(Doc.x, Doc.y, Doc.width, Doc.height, MarketUi.Paper); int y = Doc.y + 12, x = Doc.x + 16, w = Doc.width - 32;
            c.Text(u.F10, Lang.T("Thư Khuya, Diệu đọc"), x, y, Pal.TealDark, 0); y += 20;
            if (st == 4)
            {
                foreach (var s in u.F12.Wrap(Lang.T("Diệu: Tối mai chương trình còn trống một chỗ. Ai đang nghe có chuyện gì thì nhắn về, chuyện nhỏ cũng được."), w)) { c.Text(u.F12, s, x, y, Pal.Outline, 0); y += LH; } y += 8;
                var lb = new[] { Lang.T("Kể chuyện con mèo"), Lang.T("Kể chuyện trong hẻm"), Lang.T("Kể chuyện đi giao hàng"), Lang.T("Để bữa khác") };
                for (int i = 0; i < 4; i++) { var r = new RectInt(x, y + i * 34, w, 28); bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv); c.TextOutlined(u.F10, (i + 1) + ". " + lb[i], r.x + 14, r.y + 8, Pal.White, 0); if (click && hv) { Pick(i); break; } }
            }
            else
            {
                if (st != 1 && cur != null) { c.Text(u.F12, u.Fit(u.F12, cur.who, w), x, y, Pal.OrangeDark, 0); y += 22; }
                int left = st == 0 || st == 3 ? 9999 : Mathf.Max(0, (int)(ty * CPS)); foreach (var s in u.F12.Wrap(Said, w)) { if (left <= 0) break; c.Text(u.F12, s.Length <= left ? s : s.Substring(0, left), x, y, Pal.Outline, 0); left -= s.Length + 1; y += LH; }
                if (cur != null && (st == 3 || st == 0)) { y += 10; foreach (var s in u.F12.Wrap(Lang.T("Diệu: ") + cur.host, w)) { c.Text(u.F12, s, x, y, Pal.TealDark, 0); y += LH; } }
            }
            string tip = st == 0 ? had.Count > 0 ? Lang.T("Bấm vô tên để nghe lại.") : "" : st == 4 ? "" : Pad.On ? Lang.T("Chạm để nghe tiếp") : Lang.T("Bấm để nghe tiếp"); c.TextOutlined(u.F10, tip, 196, 304, Pal.WallYLight, 0);
            RoomCats.Row(c, 400, 42, 346, 4, T); if (click && st > 0 && st < 4) Next();
        }
        static List<(string, int)> Lines(Ui u, string s, int w) { var l = new List<(string, int)>(); foreach (var x in u.F10.Wrap(s, w)) l.Add((x, l.Count)); return l; }

        // ---------- bài tự thử ----------
        public int TestSt => st; public Letter TestCur => cur; public void TestNext() { ty = 999; Next(); } public void TestType(float t) => ty = t; public void TestPick(int k) => Pick(k); public void TestShow(string id) { cur = Array.Find(Dai.All, l => l.id == id); st = 0; }
        /// <summary>lá dài nhất có lọt khung không (kiểm cả bản tiếng Anh)</summary>
        public static string TestFit(Ui u) { string bad = ""; foreach (var l in Dai.All) { int n = u.F12.Wrap(l.text, Doc.width - 32).Count + u.F12.Wrap(Lang.T("Diệu: ") + l.host, Doc.width - 32).Count; if (Doc.y + 54 + n * LH + 10 > Doc.yMax - 4) bad += l.id + ":" + n + " "; } return bad; }
    }
}
