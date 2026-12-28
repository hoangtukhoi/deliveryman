# -*- coding: utf-8 -*-
"""Chuyện vui theo trend mạng (nhân vật hư cấu, chỉ nhại câu cửa miệng chung). Chạy qua add_events.py."""
from friends_events import L, O, C
S, K = "system", "random"
def D(id, title, w, lines, *ch, cd=3, **kw):
    tr = dict(type="delivery", weight=w, cooldown_days=cd)
    for k in ("items", "min_day", "time_of_day", "weather"):
        if k in kw: tr[k] = kw.pop(k)
    return dict(id=id, title=title, category="trend", trigger=tr, dialogue=L(*lines), choices=list(ch), **kw)

EV = [
 D("tr_hoi_chieu_mua", "Hồi chiều trời mưa", 4, [
   (K, "Hồi chiều trời mưa."), (S, "Trời đang nắng chang chang. Khách nhìn bạn, chờ đợi điều gì đó."), (K, "Hồi chiều... trời mưa...")],
   C("ung", "\"Dạ, em cũng ướt hết trơn\"", O("Khách vỗ đùi cái đét: 'Đúng bài rồi! Cả buổi nay mới có người đáp!' Tip liền 20k, còn xin chụp hình chung.", money=20000, rating=5)),
   C("that", "\"Dạ trời nắng mà anh?\"", O("Khách thở dài, cầm hàng vô nhà, lẩm bẩm: 'Thế hệ này hết hy vọng.'", .6, rating=4), O("Đúng lúc đó mây kéo tới thiệt. Khách chỉ lên trời: 'Thấy chưa!' rồi đóng cửa, mặt đắc thắng.", .4, rating=5))),
 D("tr_aura", "Buổi quay farm aura", 4, [
   (S, "Một cậu đứng khoanh tay trên thềm nhà, áo khoác bay phấp phới. Phía sau có người cầm quạt máy."),
   (K, "Anh để hàng xuống, đi lùi ba bước, đừng nói gì hết. Em đang tích aura.")],
   C("phoi", "Đi lùi ba bước, mặt lạnh tanh", O("Bạn lùi ba bước, tháo mũ bảo hiểm thật chậm. Cậu kia há miệng: 'Anh shipper này bá khí quá!' Clip đăng lên, ai cũng khen... bạn.", .7, rating=5, reputation=4), O("Bước thứ ba đạp trúng dép, ngã ngồi vô chậu kiểng. 'Trừ một ngàn aura!' Cả nhà cười lăn, mà khách vẫn cho 5 sao.", .3, rating=5, money=-20000)),
   C("quat", "Cầm quạt giùm cho gió mạnh hơn", O("Bạn chỉnh quạt lên số ba. Áo khoác bay trùm kín mặt cậu ta. 'Đúng cảm giác em cần!' cậu nói từ trong áo.", rating=5, money=10000))),
 D("tr_mo_hon", "Công chúa phòng trọ", 4, [
   (K, "Đơn của trẫm tới rồi hả? Sao khanh tới trễ mười giây?"),
   (S, "Khách mặc đồ ngủ, đội vương miện nhựa, đứng trên bậc thềm cao đúng một gang tay.")],
   C("quy", "\"Dạ bẩm công chúa, đường kẹt xe ngự\"", O("Khách phất tay: 'Miễn lễ. Ban cho khanh mười lăm ngàn.' Bạn cùng phòng trong nhà la vọng ra: 'Công chúa ơi tới phiên rửa chén kìa!'", rating=5, money=15000)),
   C("mo", "\"Dạ công chúa ký nhận giùm, em còn giao cho hoàng hậu\"", O("Khách cười sặc, rớt luôn vương miện: 'Mỏ hỗn mà duyên! Năm sao!'", .65, rating=5, reputation=1), O("Khách đứng hình ba giây: 'Ta sẽ nhớ mặt ngươi.' Rồi cho bốn sao, kèm chữ 'hơi láo'.", .35, rating=4))),
 D("tr_go_xa_cu", "Dạ gỗ xà cừ ạ", 3, [
   (K, "Khoan về em! Vô coi giùm anh bộ bàn ghế mới. Em đoán coi gỗ gì?"),
   (S, "Bộ ghế to chiếm hết phòng khách. Muốn vô nhà phải leo qua nó.")],
   C("xacu", "\"Dạ gỗ xà cừ ạ\"", O("Khách đứng phắt dậy, bắt tay bạn hai lần: 'Người hiểu chuyện đây rồi!' Bạn phải ngồi nghe kể lịch sử bộ ghế hết mười phút mới được về.", rating=5, money=20000, time=600)),
   C("nhua", "\"Dạ cái này HDPE thì ngon luôn anh\"", O("Khách gõ gõ cái ghế, mặt đăm chiêu: 'Nhựa hả? Ừ ha... bền thiệt...' Từ đó anh ta hoang mang về cuộc đời.", .5, rating=4), O("'Nói bậy! Ghế này tám tạ!' Khách bắt bạn bưng thử. Không nhúc nhích. Sáng mai bạn đau lưng.", .5, rating=4, time=300))),
 D("tr_server", "Dữ liệu không khớp", 4, [
   (S, "Khách cầm ly lên, nhìn, đặt xuống, rồi nhìn bạn bằng ánh mắt của người máy."),
   (K, "Cảnh báo. Dữ liệu không khớp với máy chủ gốc. Trong ảnh ly này đầy hơn hai phân.")],
   C("robot", "Trả lời bằng giọng robot", O("'Xin. Chào. Đá. Đã. Tan.' Hai người nói giọng máy với nhau năm phút. Hàng xóm gọi con vô nhà. Khách cho 5 sao, ghi: 'đã đồng bộ'.", rating=5, reputation=1, time=300)),
   C("giai", "Giải thích: đá tan nên nhìn vơi", O("Khách gật đầu: 'Đã cập nhật bản vá.' Rồi uống một hơi cạn ly trước mặt bạn để kiểm tra.", .7, rating=5), O("'Lỗi 404: không tìm thấy niềm tin.' Bốn sao.", .3, rating=4)), items=["tea"]),
 D("tr_khong_ai_hoi", "Không ai hỏi nhưng xin phép kể", 4, [
   (K, "Không ai hỏi nhưng tôi xin phép kể. Sáng nay tôi dậy sớm. Dậy xong tôi ngủ lại. Câu chuyện tới đây là bắt đầu."),
   (S, "Khách đã kéo sẵn hai cái ghế nhựa ra hiên.")],
   C("nghe", "Ngồi nghe cho trót", O("Câu chuyện kéo dài mười lăm phút, có ba nhân vật phản diện, mà tất cả đều là cái đồng hồ báo thức. Khách kể xong thấy nhẹ lòng, dúi cho bạn 30k.", rating=5, money=30000, conscience=2, time=900)),
   C("chot", "\"Dạ hay quá, mà em có đơn gấp, hẹn tập hai\"", O("Khách gật gù: 'Được, tập hai có đánh nhau.' Nhận hàng, 5 sao, còn lưu số bạn là 'khán giả'.", .7, rating=5), O("'Ờ, ai cũng bận...' Khách ngồi lại một mình trên cái ghế nhựa. Tự nhiên bạn thấy có lỗi.", .3, rating=4, conscience=-1))),
 D("tr_ua_alo", "Ủa alo?", 4, [
   (S, "Bạn bấm chuông. Điện thoại reo. Trong nhà cũng có tiếng chuông điện thoại."),
   (K, "Ủa alo? Alo? Shipper hả? Em tới đâu rồi?"), (S, "Khách đang đứng đối diện bạn, cách nửa mét, vẫn áp điện thoại vô tai.")],
   C("noi", "Cũng nói qua điện thoại luôn", O("'Dạ em đang ở trước mặt chị.' 'Vậy em đứng yên đó chị ra liền!' Chị quay lưng đi vô nhà. Hai phút sau chị quay ra, cười muốn xỉu, tip 15k.", rating=5, money=15000)),
   C("vay", "Vẫy tay trước mặt khách", O("Khách giật mình rớt điện thoại. Bạn chụp được bằng một tay. 'Trời, phản xạ ghê!' Năm sao.", .7, rating=5, reputation=1), O("Khách giật mình la lớn, cả hẻm chạy ra. Giải thích hết năm phút.", .3, rating=4, time=300))),
 D("tr_da_tan", "Học tới khi đá tan", 3, [
   (S, "Một bạn sinh viên mở cửa, sau lưng là chồng sách cao tới cổ."),
   (K, "Em hứa học tới khi nào đá trong ly này tan hết mới nghỉ. Mà anh giao nhanh quá, đá còn nguyên. Giờ sao đây anh?")],
   C("hoc", "\"Vậy thì học chớ sao\"", O("Bạn ấy nuốt nước mắt ngồi xuống học. Ba ngày sau nhắn: 'Em qua môn rồi! Tại anh giao nhanh!'", rating=5, conscience=2)),
   C("boc", "Lén lấy bớt đá giùm", O("Bạn ấy nhìn bạn như nhìn ân nhân. Tối đó đi ngủ sớm, hôm sau thi được năm điểm rưỡi. 'Vừa đủ. Cảm ơn anh.'", rating=5, conscience=-1, money=10000)), items=["tea"], time_of_day=["afternoon", "evening", "night"]),
 D("tr_tui_mu", "Đơn hàng túi mù", 4, [
   (K, "Đứng đó làm chứng giùm em! Em xé túi mù quay clip. Con ẩn đó anh, tỉ lệ một trên một trăm!"),
   (S, "Khách đưa túi lên sát tai lắc lắc, mắt nhắm nghiền, miệng đọc thần chú.")],
   C("tay", "\"Đưa em xé cho, tay em hên\"", O("Xoẹt. Con ẩn màu vàng nằm chễm chệ. Khách hét to tới mức chó cả hẻm sủa theo. Tip liền 50k.", .35, rating=5, money=50000, reputation=1), O("Xoẹt. Con ếch. Con ếch thứ mười bốn của khách. Hai người cùng im lặng tưởng niệm.", .65, rating=4)),
   C("chung", "Đứng làm chứng thôi", O("Khách xé ra con gấu trúc. 'Không phải con ẩn mà cũng cưng.' Khách cho bạn luôn cái túi rỗng làm kỷ niệm.", rating=5)), items=["parcel"]),
 D("tr_lo_vi_song", "Cái lò vi sóng", 3, [
   (K, "Trong lúc chờ em, chị hâm đồ ăn bằng cái... mi-cờ-rô... mi-cơ-rô-quao... cái đó đó."), (S, "Khách quay sang cái lò, cái lò kêu 'ting' như cũng đang chờ câu trả lời.")],
   C("giup", "\"Dạ lò vi sóng\"", O("'Đúng rồi! Nói tiếng mình có phải nhanh không!' Chị cắt cho bạn miếng bánh vừa hâm, nóng phỏng lưỡi.", rating=5, conscience=1)),
   C("choi", "\"Dạ, mai-cờ-rô-queo\"", O("Hai người luyện phát âm năm phút trước cửa. Càng luyện càng xa. Cái lò ting thêm cái nữa như xin tha.", rating=5, reputation=1, time=300))),
 D("tr_nieu_keo", "Níu kéo anh shipper", 3, [
   (S, "Khách không cầm hàng mà nắm luôn quai cặp của bạn."),
   (K, "Anh ơi đừng nghỉ Tết sớm! Em còn mười bốn đơn đang chờ lấy hàng! Anh mà nghỉ là em mặc đồ cũ đó!")],
   C("hua", "\"Còn đơn là còn anh\"", O("Khách rưng rưng: 'Câu này em in ra dán tủ lạnh.' Năm sao, và đúng mười bốn đơn sau ai cũng gọi đích danh bạn.", rating=5, reputation=4)),
   C("that", "\"Anh cũng phải về với má chớ\"", O("Khách buông tay ra, im một chút: 'Ờ ha. Vậy anh về sớm đi. Đồ cũ em còn đẹp chán.' Dúi cho bạn 20k tiền xe.", rating=5, money=20000, conscience=2)), cd=5),
 D("tr_xoai_van_don", "Trái xoài dán mã vận đơn", 3, [
   (S, "Cái 'gói hàng' bạn đang cầm là một trái xoài. Không hộp, không túi. Mã vận đơn dán thẳng lên vỏ."),
   (K, "Đúng rồi đó! Em đặt thử coi người ta có giao thiệt không. Trời ơi có thiệt kìa!")],
   C("quay", "Giao trịnh trọng bằng hai tay", O("Khách nhận trái xoài bằng hai tay, cúi đầu. Clip 'lễ trao xoài' được mấy trăm ngàn lượt xem. Khách xẻ xoài mời bạn nửa trái.", rating=5, reputation=3)),
   C("khuyen", "\"Lần sau bỏ hộp giùm em, em lo cho nó muốn chết\"", O("Khách cười: 'Anh lo cho trái xoài hơn người yêu cũ lo cho em.' Tip 15k.", rating=5, money=15000)), items=["parcel"]),
 D("tr_ferrari", "Xe cũ vẫn là xe", 3, [
   (K, "Xe em đi lâu chưa? Nhìn cũ mà anh thấy khí chất lắm nha."), (S, "Khách đi một vòng quanh xe bạn, tay chắp sau lưng như giám khảo.")],
   C("ferrari", "\"Ferrari cũ vẫn là Ferrari anh ơi\"", O("Khách cười ha hả, vỗ yên xe cái bộp. Cái kính chiếu hậu rớt xuống. 'Để anh đền!' Khách đưa 40k, còn giúp bạn gắn lại.", rating=5, money=40000)),
   C("that", "\"Dạ nó còn chạy là em mừng\"", O("'Nói vậy mới là người yêu xe.' Khách lấy chai nhớt còn dư trong nhà ra tra sên giùm bạn.", rating=5, fuel=5))),
 D("tr_cau_tai", "Kết ấn cầu tài trước cửa", 3, [
   (S, "Khách đứng trước cửa, hai tay bắt một thế rất khó, mắt nhắm."),
   (K, "Suỵt. Em đứng hướng đông nam giùm anh. Tiền đang tới.")],
   C("dung", "Đứng qua hướng đông nam", O("Một cơn gió thổi tờ 10 ngàn từ đâu bay tới trúng mặt khách. Hai người nhìn nhau, không ai dám nói gì. Khách chia đôi với bạn cho chắc.", .4, rating=5, money=5000, reputation=1), O("Đứng ba phút. Không có gì hết. 'Chắc tại em đội mũ.' Khách nhận hàng, vẫn năm sao.", .6, rating=5, time=180)),
   C("tien", "\"Dạ tiền tới rồi đây, mà là tiền ship anh trả em\"", O("Khách mở mắt, thở dài: 'Linh thiệt, linh mà ngược chiều.' Trả đủ, thêm 10k cho câu nói hay.", rating=5, money=10000))),
 D("tr_len_nguoc_l_n", "Lớp chữa ngọng", 3, [
   (K, "Anh giao hàng cho em hỏi, hôm lay chời lắng hay chời mưa ạ? À không... hôm nay... trời... nắng! Được rồi! Em nói được rồi!"),
   (S, "Sau lưng khách, cả nhà sáu người cùng vỗ tay.")],
   C("khen", "Vỗ tay theo, khen tiến bộ", O("Khách đọc luôn một lèo: 'Lúa nếp là lúa nếp làng.' Không sai chữ nào. Bà ngoại khóc. Bạn được cho một bịch bánh mang về.", rating=5, conscience=3)),
   C("do", "Đố thêm: 'Lan nói năng lanh lảnh'", O("Khách hít sâu: 'Lan lói... Nan nói...' rồi ngồi sụp xuống. 'Mai em luyện tiếp.' Cả nhà cười, mời bạn mai ghé nghe kết quả.", rating=5, reputation=1))),
 D("tr_2016", "Năm 2016 nhắn năm 2026", 2, [
   (S, "Khách chỉ vô tấm hình cũ dán trên cửa: mười năm trước, mái tóc che một bên mắt."),
   (K, "Nếu gặp lại mình của mười năm trước, em sẽ nói gì?")],
   C("dung", "\"Cắt tóc đi\"", O("Khách cười chảy nước mắt: 'Anh cũng nói y vậy!' Hai người đập tay một cái.", rating=5, money=10000)),
   C("that", "\"Ráng lên, rồi cũng quen đường\"", O("Khách im một lúc rồi gật đầu: 'Ừ. Rồi cũng quen đường.' Bữa đó bạn chạy xe về mà thấy lòng nhẹ tênh.", rating=5, conscience=4)), cd=8, time_of_day=["evening", "night"]),
]
