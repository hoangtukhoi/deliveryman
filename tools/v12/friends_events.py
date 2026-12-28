# -*- coding: utf-8 -*-
"""15 chuyện riêng của khách quen (Friends.cs). Chạy qua add_events.py."""
def L(*a): return [dict(speaker=s, text=t) for s, t in a]
def O(text, ch=1.0, cond=None, **ef):
    o = {"chance": ch, "text": text}
    if cond: o["condition"] = cond
    p = ef.pop("portrait", None)
    if p: o["portrait"] = p
    if ef: o["effects"] = ef
    return o
def C(id, text, *outs, **kw): return dict(id=id, text=text, outcomes=list(outs), **kw)
def F(id, title, lines, *ch, **kw):
    return dict(id=id, title=title, category="friend", trigger=dict(type="friend", once=True), dialogue=L(*lines), choices=list(ch), **kw)
S = "system"
def R(k, v): return {k: v}

EV = [
 F("kq_ba_tu_1", "Hai phần cơm", [
   (S, "Bàn ăn nhà Bà Tư dọn sẵn hai cái chén, hai đôi đũa. Mà nhà chỉ có một mình bà."),
   ("ba_tu", "Cái chén kia của thằng Hiếu. Nó đi ba năm rồi mà tới bữa tay bà cứ lấy dư một cái. Quen tay đó con."),
   ("ba_tu", "Con đừng có nhìn bà kiểu đó. Bà đâu có buồn. Dư chén thì rửa thêm, có sao đâu.")],
   C("ngoi", "Kéo ghế ngồi vô chỗ dư", O("Bà khựng lại một chút, rồi xới cho bạn chén cơm đầy có ngọn. Bữa đó cá kho hơi mặn. Bà nói tại bà quên, mà bà cười suốt bữa.", conscience=5, relationship=R("ba_tu", 6))),
   C("hoi", "Hỏi bà hồi nhỏ anh Hiếu ra sao", O("Bà kể một mạch: anh Hiếu hồi nhỏ trốn ngủ trưa, té xuống mương, về nói dối là cá kéo xuống. Kể xong bà cất cái chén kia vô tủ, nhẹ tay như cất đồ quý.", conscience=3, relationship=R("ba_tu", 5)))),
 F("kq_ba_tu_2", "Nhớ giùm bà", [
   ("ba_tu", "Con vô đây, bà chỉ cho món này. Phở bò nhà mình, thằng Hiếu ăn ba tô còn đòi nữa."),
   ("ba_tu", "Gừng phải nướng cho cháy vỏ. Nước hầm thì canh lửa riu riu. Bà ghi ra giấy rồi mà giờ để đâu không nhớ."),
   ("ba_tu", "Dạo này bà hay quên. Lỡ mai mốt bà quên món này, con nhớ giùm bà nghen.")],
   C("ghi", "Lấy điện thoại ghi từng bước", O("Bạn ghi đủ mười hai bước, có cả dòng 'bà dặn: đừng nói chuyện điện thoại lúc canh lửa'. Bà đọc lại, gật đầu: 'Vậy là món này không mất được rồi.'", conscience=4, relationship=R("ba_tu", 6))),
   C("nau", "Xắn tay nấu chung với bà luôn", O("Bạn nướng gừng cháy thành than. Bà cười tới ho: 'Y chang thằng Hiếu!' Nồi phở vẫn ngon, vì bà lén vớt cục than ra.", conscience=4, time=1800, relationship=R("ba_tu", 7)))),
 F("kq_ba_tu_3", "Phần cơm thứ ba", [
   (S, "Trước cổng nhà Bà Tư có một cái vali to. Trong nhà có tiếng đàn ông cười."),
   ("ba_tu", "Con! Vô đây, vô đây lẹ! Thằng Hiếu nó về rồi nè! Nó đứng ngoài cửa mà bà tưởng người ta giao hàng!"),
   (S, "Anh Hiếu bắt tay bạn thật chặt: 'Em là người chỉ má anh gọi video đúng không? Tháng nào má cũng kể về em, anh nghe riết thành quen.'"),
   (S, "Trên bàn có ba cái chén. Bà Tư chỉ vô cái thứ ba.")],
   C("an", "Ngồi xuống ăn cơm", O("Chẳng ai nói gì nhiều. Anh Hiếu ăn ba tô phở. Ăn xong anh khoe đã xin chuyển về làm trong nước, đầu năm sau là ở hẳn. Bà Tư đứng rửa chén, lưng quay lại, vai run run mà miệng hát nhỏ. Bà tháo cái đồng hồ quả lắc trên tường đưa bạn: 'Hồi đó bà canh nó đợi thằng Hiếu. Giờ khỏi đợi nữa.'", conscience=10, reputation=3, relationship=R("ba_tu", 10)))),

 F("kq_be_na_1", "Người hùng của em", [
   ("be_na", "Chú ơi! Cô giáo cho vẽ người hùng của em! Bạn Bin vẽ siêu nhân, bạn Su vẽ khủng long, con vẽ chú nè!"),
   (S, "Trong tranh là một người đội mũ bảo hiểm xanh, cầm bánh kem, có áo choàng. Xe máy thì có sáu bánh."),
   ("be_na", "Cô hỏi sao xe sáu bánh, con nói tại chú chạy nhanh quá con đếm không kịp.")],
   C("khen", "Khen đẹp, xin chụp lại để dành", O("Bé đứng thẳng lưng cho bạn chụp, mặt nghiêm như đi thi hoa hậu. Bạn đặt hình đó làm hình nền điện thoại. Khách nào nhìn thấy cũng hỏi.", conscience=4, relationship=R("be_na", 6))),
   C("bay", "Khoác áo mưa chạy một vòng cho giống tranh", O("Bạn quấn áo mưa làm áo choàng, chạy vòng quanh sân. Cả khu tập thể ló đầu ra coi. Bé Na la lớn: 'Con nói rồi mà! Chú biết bay!'", conscience=4, reputation=2, relationship=R("be_na", 7)))),
 F("kq_be_na_2", "Ca đêm của mẹ", [
   ("me_be_na", "Em ơi, tối nay quán thiếu người chị phải đứng ca đêm. Em ghé coi chừng bé Na giùm chị một chút được không? Cơm chị để trong nồi."),
   ("be_na", "Con tự lo được mà! Con lớn rồi! Mà... chú chỉ con chiên trứng đi. Mai mẹ về con chiên cho mẹ ăn.")],
   C("day", "Dạy bé chiên trứng, mình cầm chảo", O("Bé đập trứng: hai trái vô tô, một trái xuống sàn, một trái vô tay áo bạn. Món trứng ra hình bản đồ nước nào đó. Bé gật gù: 'Ngon hơn ngoài tiệm.' Lúc mẹ về, bé ngủ gục trên bàn, tay còn cầm đôi đũa.", conscience=6, time=1800, relationship=R("be_na", 7))),
   C("ke", "Kể chuyện đi giao hàng cho bé nghe tới ngủ", O("Bạn kể chuyện con gà sổng giữa chợ. Bé cười lăn, hỏi con gà giờ sống có vui không. Kể tới đơn thứ bảy thì bé ngáy. Mẹ bé về, đứng ở cửa nhìn, lí nhí cảm ơn.", conscience=5, time=1800, relationship=R("be_na", 6)))),
 F("kq_be_na_3", "Bữa cơm hơi khét", [
   (S, "Cửa nhà bé Na mở toang, khói bay ra từng cuộn. Bạn tính la cháy thì bé chạy ra, mặt dính lọ nghẹ."),
   ("be_na", "Không có cháy! Con nấu cơm! Con làm hết một mình! Chú vô ăn chung, mẹ con sắp về rồi!"),
   ("me_be_na", "Trời ơi nhà mình... Na? Con nấu hết mớ này hả?")],
   C("an", "Gắp miếng trứng khét nhất, khen ngon", O("Mẹ bé ăn một miếng rồi quay mặt đi, nói khói cay mắt. Ba người ăn sạch dĩa trứng, không chừa miếng khét nào. Mẹ bé khoe vừa được lên quản lý, từ tháng sau hết ca đêm. Bé Na tặng bạn bức tranh mới: lần này có ba người, và xe đã đủ hai bánh.", conscience=9, reputation=2, relationship=R("be_na", 10)))),

 F("kq_lan_1", "Tập thơ trong ngăn bàn", [
   ("lan_nguoi_yeu", "Nói cái này đừng cười nha. Từ hồi cấp ba tới giờ tui cũng làm thơ. Giấu dưới ngăn bàn, dưới ba lớp giấy báo."),
   ("lan_nguoi_yeu", "Không ai biết hết. Có lần má tìm được, má tưởng là giấy nợ."),
   (S, "Lan đưa bạn một tập vở cũ, bìa dán hình con mèo.")],
   C("doc", "Đọc thử một bài, nói thật cảm nhận", O("Bài thơ kể về tiếng xe máy chạy ngang lúc nửa đêm. Bạn nói: 'Cái này tui nghe hằng đêm mà chưa nghĩ ra nó buồn vậy.' Lan im một hồi, rồi lấy lại tập vở, mặt đỏ: 'Vậy là hiểu đúng rồi đó.'", conscience=3, relationship=R("lan_nguoi_yeu", 7))),
   C("khich", "Nói Lan nên cho người khác đọc", O("'Người khác' làm Lan đứng hình. Lúc bạn lên xe, Lan nói với theo: 'Một người thôi! Để tui nghĩ coi là ai!'", conscience=2, relationship=R("lan_nguoi_yeu", 5)))),
 F("kq_lan_2", "Quán vắng sáu người", [
   ("lan_nguoi_yeu", "Tui đăng ký đọc thơ ở quán cà phê rồi. Quán có sáu người. Tui tính trốn về mà lỡ kêu ly nước."),
   ("lan_nguoi_yeu", "Anh nghe tui đọc thử trước đi. Nghe xong làm ơn đừng vỗ tay kiểu lịch sự.")],
   C("nghe", "Ngồi xuống nghe cho hết", O("Lan đọc, giọng run ở câu đầu, tới câu thứ ba thì hết run. Tối đó quán có sáu người nghe thiệt. Bảy, tính luôn anh giữ xe đứng ngoài cửa. Người vỗ tay lớn nhất là anh giữ xe.", conscience=4, time=900, relationship=R("lan_nguoi_yeu", 7))),
   C("meo", "Chỉ mẹo: cứ coi khán giả là đơn hàng", O("'Mỗi người một đơn, đọc là giao, giao xong thì về.' Lan cười nghiêng ngả. Sau bữa đó Lan nhắn: 'Giao xong sáu đơn, không ai boom.'", conscience=3, reputation=1, relationship=R("lan_nguoi_yeu", 7)))),
 F("kq_lan_3", "Đêm thơ", [
   (S, "Quán cà phê hôm nay phải kê thêm ghế. Trên tường dán tờ giấy: 'Đêm thơ của Lan. Vào cửa tự do, ra cửa nhớ trả tiền nước.'"),
   ("lan_nguoi_yeu", "Đông quá anh ơi. Bài cuối tui viết về một người đi giao thơ giùm người khác. Tui muốn anh lên đọc chung.")],
   C("len", "Lên đọc chung bài cuối", 
     O("Cả quán im phăng phắc, rồi vỗ tay rần rần. Bà chủ quán khóc, nói tại hành tây, mà quán đâu có bán gì có hành. Lan ký tặng bạn cuốn thơ in đầu tiên, kèm cái kệ sách nhỏ để có chỗ mà cất.", cond="success", conscience=6, reputation=5, relationship=R("lan_nguoi_yeu", 10)),
     O("Bạn đọc vấp ngay chữ đầu. Lan đọc đỡ chữ thứ hai. Thành ra hai người đọc so le, nghe lại hay. Cả quán vừa cười vừa vỗ tay. Lan ký tặng bạn cuốn thơ in đầu tiên, kèm cái kệ sách nhỏ để có chỗ mà cất.", cond="fail", conscience=6, reputation=3, relationship=R("lan_nguoi_yeu", 10)), minigame="poem_rhythm"),
   C("ngoi", "Ngồi dưới làm khán giả số một", O("Lan đọc một mình, không run chữ nào. Đọc xong nhìn xuống chỗ bạn ngồi, gật đầu một cái. Lan ký tặng bạn cuốn thơ in đầu tiên, kèm cái kệ sách nhỏ để có chỗ mà cất.", conscience=6, reputation=2, relationship=R("lan_nguoi_yeu", 10)))),

 F("kq_chu_nam_1", "Đại Ca về hưu", [
   ("chu_nam_ga", "Con coi, con Đại Ca nè. Hồi đó nó đá mười trận thắng chín. Trận thứ mười nó bỏ chạy, chui vô áo chú."),
   ("chu_nam_ga", "Bữa đó chú ẵm nó về, tim nó đập thình thịch. Chú nghĩ bụng: mình thua tiền thì kiếm lại, chớ nó thua là hết. Từ đó chú nghỉ, hổng đá đấm gì nữa."),
   (S, "Con Đại Ca nhìn bạn từ đầu tới chân, kêu một tiếng 'cục' rất nghiêm.")],
   C("chao", "Cúi chào Đại Ca", O("Con gà cũng gật đầu một cái. Chú Năm trợn mắt: 'Nó chưa chào ai bao giờ! Con có số làm ăn rồi đó!'", conscience=3, relationship=R("chu_nam_ga", 7))),
   C("vuot", "Đưa tay vuốt lông nó", O("Nó mổ bạn một cái, nhẹ thôi, kiểu nhắc nhở. Chú Năm nói vậy là nó mến, không mến thì nó mổ mắt.", conscience=3, relationship=R("chu_nam_ga", 6)))),
 F("kq_chu_nam_2", "Đại Ca mất tích", [
   ("chu_nam_ga", "Con ơi! Đại Ca đi đâu mất tiêu rồi! Chú tìm từ sáng giờ, khan cổ luôn! Nó mà lạc chắc chú bỏ cơm!"),
   ("chu_nam_ga", "Hồi sáng nó còn đứng ngó theo xe con mà...")],
   C("thung", "Khoan đã... mở thử thùng hàng của mình", O("Đại Ca nằm ngủ trong thùng giao hàng, đầu gối lên cái khăn lau. Bên cạnh có một cái lông và một hột bắp. Nó đi ké xe bạn cả buổi sáng, giao hết ba đơn. Chú Năm vừa la vừa khóc: 'Con trốn đi làm hả con?'", conscience=5, reputation=1, relationship=R("chu_nam_ga", 8))),
   C("tim", "Chia nhau đi tìm quanh xóm", O("Hai chú cháu đi hết bốn con hẻm, hỏi từng nhà. Về tới nơi thì nghe tiếng gáy trong thùng xe của bạn. Nó ngủ trưa trong đó, không biết gì hết. Cả xóm kể lại chuyện này suốt một tuần.", conscience=5, reputation=3, time=1800, relationship=R("chu_nam_ga", 7)))),
 F("kq_chu_nam_3", "Quán chay Đại Ca", [
   (S, "Trước nhà chú Năm treo tấm bảng gỗ sơn tay: 'QUÁN CHAY ĐẠI CA. Không bán gà.'"),
   ("chu_nam_ga", "Nuôi nó riết, chú hết ăn thịt gà được. Mà vợ chú nấu chay ngon lắm, nên mở quán luôn. Bữa nay khai trương, con là khách đầu tiên."),
   (S, "Đại Ca đứng trên quầy thu ngân, mặt lạnh như quản lý.")],
   C("an", "Ăn sạch ba món, đăng hình giùm quán", O("Tấm hình 'gà trống quản lý quán chay' lên mạng buổi trưa, buổi chiều xe đậu kín hẻm. Có người ghé chỉ để xin chữ ký, Đại Ca giẫm chân vô mực rồi ký thiệt. Chú Năm đưa bạn cái cúp vô địch cuối cùng: 'Đồ của đời cũ, chú gửi con giữ.'", conscience=6, reputation=6, relationship=R("chu_nam_ga", 10)))),

 F("kq_chi_mai_1", "Tám tháng đi bộ", [
   ("chi_mai_chung_cu", "Em biết thang máy hỏng bao lâu rồi không? Tám tháng. Ban quản lý nói chờ linh kiện. Linh kiện gì mà đi bộ từ bên kia trái đất về cũng tới rồi."),
   ("chi_mai_chung_cu", "Chị làm thiết kế, ngồi nhà suốt, cũng ráng được. Mà bác Sáu tầng 19 đi khám bệnh, phải nghỉ bốn lần mới tới nơi.")],
   C("ban", "Bàn với chị làm đơn cho cả chung cư ký", O("Chị Mai ngồi dậy liền, mở máy tính gõ lia lịa. Mười phút sau có lá đơn trình bày đẹp như quảng cáo. 'Chị làm deadline cho khách hoài, nay làm deadline cho mình một bữa.'", conscience=4, relationship=R("chi_mai_chung_cu", 7))),
   C("vac", "Phụ xách đồ chợ lên cho bác Sáu", O("Bạn xách hai túi đồ lên tầng 19. Bác Sáu mời ly nước, nói: 'Ở đây tám tháng mới có người gõ cửa mà không phải thu tiền điện.' Chị Mai nghe kể lại, quyết làm đơn kiến nghị.", conscience=6, time=1200, relationship=R("chi_mai_chung_cu", 7)))),
 F("kq_chi_mai_2", "Một trăm hai mươi chữ ký", [
   ("chi_mai_chung_cu", "Cần một trăm hai mươi chữ ký, chị mới xin được ba mươi. Ai cũng ủng hộ, mà không ai mở cửa, tưởng chị bán bảo hiểm."),
   ("chi_mai_chung_cu", "Mà em thì nhà nào cũng mở cửa cho em...")],
   C("ky", "Vừa giao hàng vừa xin chữ ký giùm", O("'Dạ giao hàng ạ, với ký giùm chị Mai cái này.' Ba ngày sau đủ một trăm ba mươi mốt chữ ký. Trong đó có một chữ ký hình con mèo của bé tầng 7, chị Mai vẫn tính.", conscience=5, reputation=4, relationship=R("chi_mai_chung_cu", 8))),
   C("loa", "Rủ chị mở loa dưới sân gọi cả tòa", O("Hai chị em đứng dưới sân, chị Mai cầm loa đọc đơn. Tới câu 'thang máy là quyền chứ không phải phần thưởng' thì cả tòa mở cửa sổ vỗ tay. Có người thả giỏ dây xuống lấy giấy lên ký.", conscience=5, reputation=3, relationship=R("chi_mai_chung_cu", 8)))),
 F("kq_chi_mai_3", "Thang máy chạy rồi", [
   (S, "Sảnh chung cư treo băng rôn. Cửa thang máy bóng loáng. Cả tòa nhà đứng chờ, ai cũng mặc đồ đẹp."),
   ("chi_mai_chung_cu", "Chị xin cho em đi chuyến đầu tiên. Người leo bộ nhiều nhất tòa này là em chớ ai."),
   (S, "Cửa đóng. Thang đi lên tới tầng 12. Rồi dừng. Đèn chớp một cái.")],
   C("ke", "Kể chuyện cười cho mọi người đỡ sợ", O("Kẹt đúng mười phút. Trong mười phút đó bác Sáu hát hai bài cải lương, chị Mai chốt được một khách thiết kế, còn bạn kể chuyện con gà đi ké xe. Cửa mở ra, không ai chịu bước ra ngoài liền. Chị Mai tặng bạn chậu cây: 'Nó sống tám tháng không cần thang máy. Giống em.'", conscience=7, reputation=4, time=600, relationship=R("chi_mai_chung_cu", 10))),
   C("chuong", "Bấm chuông báo, trấn an mọi người", O("Bạn bấm chuông, đọc số cho kỹ thuật viên nghe, giọng bình tĩnh như đọc địa chỉ giao hàng. Mười phút sau cửa mở. Bác Sáu bắt tay bạn: 'Cậu này làm cơ trưởng được.' Chị Mai tặng bạn chậu cây: 'Nó sống tám tháng không cần thang máy. Giống em.'", conscience=6, reputation=5, time=600, relationship=R("chi_mai_chung_cu", 10)))),
]
