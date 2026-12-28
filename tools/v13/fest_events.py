# -*- coding: utf-8 -*-
"""Chuyện mùa lễ của bản 1.3 (nhân vật hư cấu). Chạy: python -X utf8 tools/v13/fest_events.py  (chạy lại được)."""
import json, sys
from pathlib import Path
R = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(R / "tools/v12"))
from trend_events import D, C, O, S, K
def F(fest, *a, **kw):
    e = D(*a, cd=2, **kw); e["trigger"]["fest"] = fest; return e
EV = [
 F("tt", "le_tt_mooncake", "Hộp bánh đi vòng", 12, [
   (K, "Ủa, hộp bánh này... chữ ký này... là hộp tui tặng sếp tuần trước mà!"),
   (S, "Khách lật đáy hộp. Có chữ 'Kính tặng' của sáu người khác nhau, gạch bỏ lần lượt.")],
   C("ky", "Đưa bút cho khách ký tiếp", O("Khách ký tên thứ bảy, dán lại, đặt ship cho người thứ tám. Cái bánh này đi nhiều hơn bạn.", rating=5, money=25000)),
   C("an", "\"Hay mình ăn luôn cho nó nghỉ hưu?\"", O("Hai người mở hộp. Bên trong là một tờ giấy: 'Ai mở là người tử tế. Bánh tui ăn rồi.' Khách cười tới chảy nước mắt.", .6, rating=5, conscience=2), O("Bánh còn nguyên, nhân thập cẩm, ngon bất ngờ. Khách cắt cho bạn miếng có cái trứng.", .4, rating=5))),
 F("tt", "le_tt_concept", "Chụp ảnh với đèn lồng", 12, [
   (S, "Hẻm kẹt cứng: ba mươi người mặc áo dài xếp hàng chụp hình với đúng một cái lồng đèn."),
   (K, "Anh đứng im đó! Đừng nhúc nhích! Anh với cái xe đang đúng tông màu em cần!")],
   C("mau", "Đứng làm mẫu", O("Một trăm hai mươi tấm. Bạn nháy mắt trong một trăm mười chín tấm. Tấm còn lại được ba ngàn tim.", rating=5, reputation=4, time=300)),
   C("cam", "Cầm đèn soi cho khách chụp", O("Bạn soi từ dưới cằm lên. Ảnh ra thành phim ma. Khách coi lại, im lặng, rồi nói: 'Để dành tháng mười đăng.'", rating=5, money=15000))),
 F("hw", "le_hw_dau_bi", "Người đầu bí", 12, [
   (S, "Người mở cửa không có đầu. Chỗ cái đầu là một trái bí ngô đang cười."),
   (K, "Anh cứ đưa hàng bình thường. Em đang quay. Mà em không thấy đường nên anh đưa trúng tay giùm.")],
   C("bat_tay", "Nhét hàng vô tay, bắt tay trái bí", O("Trái bí gật đầu cảm ơn rồi rớt xuống đất cái bịch. Bên trong là một cậu sinh viên tóc dính đầy ruột bí. Clip đó lên xu hướng.", rating=5, reputation=3)),
   C("la", "La làng", O("Bạn la. Trái bí cũng la. Hàng xóm mở cửa ra, thấy, la tiếp. Cả hẻm la đúng một phút rồi ai về nhà nấy.", .6, rating=5, time=180), O("Trái bí quay qua dỗ bạn, cho bạn viên kẹo. Trong túi bí còn mười bảy viên.", .4, rating=5, money=10000))),
 F("hw", "le_hw_ma_that", "Hóa trang thành shipper", 12, [
   (K, "Trời ơi đồ hóa trang đẹp dữ! Nón cũ, áo phai, mặt mệt y như thiệt! Mua ở đâu vậy?"),
   (S, "Trong nhà là tiệc hóa trang. Có hai người khác cũng đang mặc đồ shipper.")],
   C("thi", "Vô thi luôn", O("Bạn được giải ba. Giải nhất là người mặc đồ shipper mới tinh. Ban giám khảo nói bạn 'diễn hơi lố'.", .7, money=40000, rating=5, time=300), O("Bạn được giải nhất. Bài phát biểu nhận giải của bạn là: 'Dạ còn ba đơn nữa em xin phép.'", .3, money=80000, rating=5, reputation=3, time=300)),
   C("that", "\"Dạ đồ này em mặc bốn năm rồi\"", O("Cả nhà im lặng. Rồi có người vỗ tay. Rồi ai cũng vỗ tay. Bạn được mời một ly nước đỏ lòm, vị dâu.", rating=5, conscience=2))),
 F("xm", "le_xm_gau", "Hẹn hò mùa lạnh", 12, [
   (K, "Anh ơi gói cái này lại giùm em. Em tự tặng em. Mà em muốn lúc mở ra phải bất ngờ."),
   (S, "Trời ba mươi ba độ. Khách choàng khăn len, đội mũ len, mồ hôi chảy ròng ròng.")],
   C("goi", "Gói thật kỹ, thắt nơ", O("Khách nhận lại, lắc lắc: 'Không biết trong này là gì ta?' rồi mở ra, hét lên thiệt. Bạn cũng không hiểu sao mình thấy vui.", rating=5, conscience=3, time=180)),
   C("them", "Viết thêm tấm thiệp giấu bên trong", O("'Gửi người tự thương mình giỏi nhất hẻm. Ký tên: ông già Noel chạy xe số.' Tối đó khách đăng hình, khóc, tip bạn 30k.", rating=5, money=30000, reputation=1, time=180))),
 F("xm", "le_xm_tuyet", "Tuyết rơi trong hẻm", 12, [
   (S, "Giữa hẻm có tuyết rơi. Nhìn kỹ là một ông chú đứng trên lầu rải thùng xốp bào vụn."),
   (K, "Đứng xích vô giữa chút con! Con trai chú ở xa về, nó nói thèm thấy tuyết ở nhà mình.")],
   C("dung", "Đứng hứng tuyết, ngửa mặt lên trời", O("Một hột xốp bay vô miệng. Nhưng thằng nhỏ trên thềm cười tít mắt, chú thì quay mặt đi dụi dụi. Chắc xốp bay vô mắt.", rating=5, conscience=3)),
   C("quet", "Đứng hứng xong quét giùm", O("Quét được hai bao. Chú dặn để dành sang năm rải tiếp. Dúi cho bạn bịch trà đá với 20k.", rating=5, money=20000, conscience=4, time=300))),
 F("tet", "le_tet_linh_vat", "Linh vật hơi lạ", 12, [
   (S, "Đầu hẻm mới dựng một linh vật năm mới. Không ai chắc nó là con gì."),
   (K, "Em làm chứng giùm: nó là con rồng đúng không? Cả xóm nói là con cá sấu đội nón!")],
   C("rong", "\"Dạ rồng, nhìn cái râu là biết\"", O("'Râu đó là cọng kẽm bung ra.' Khách buồn năm giây rồi quyết định gọi nó là rồng kẽm. Tới chiều người ta kéo tới chụp hình nườm nượp.", rating=5, reputation=2)),
   C("sau", "\"Dạ... cá sấu cũng hên mà\"", O("Khách suy nghĩ: 'Cá sấu hả... miệng lớn, ăn nên làm ra!' Sáng sau linh vật có thêm tấm bảng: CÁ SẤU PHÁT TÀI.", .6, rating=5, money=20000), O("Tác giả bức tượng bước ra từ phía sau. Ông làm con mèo.", .4, rating=4, conscience=-1))),
 F("tet", "le_tet_mut", "Làm mứt cùng bà", 12, [
   (S, "Trong bếp, một cô bé giơ điện thoại quay bà đảo chảo mứt dừa. Trên bếp dán kịch bản ba trang."),
   (K, "Anh shipper vô khung hình đi! Tới đoạn 'bất ngờ có khách'. Nội ơi, diễn lại, đừng nhìn máy!")],
   C("dien", "Diễn vai khách tới chơi", O("Bạn nói đúng một câu thoại, quên mất, nói lại chín lần. Bà nhịn không nổi, cười khục khục, clip hay nhất là đoạn đó. Bà cho bạn một hũ mứt.", rating=5, reputation=3, money=10000, time=300)),
   C("dao", "Cầm đũa đảo mứt giùm bà", O("Bà ngồi xuống được một lát, xoa xoa cổ tay. Cô bé nhìn, rồi cất điện thoại, xắn tay áo vô đảo chung. Không ai quay đoạn đó hết.", rating=5, conscience=4, time=300))),
]
if __name__ == "__main__":
    P = R / "data/events.json"; d = json.loads(P.read_text(encoding="utf8")); ids = {e["id"] for e in EV}
    d["events"] = [e for e in d["events"] if e["id"] not in ids] + EV
    for e in d["events"]:
        if e["id"] == "cay_mai_ngay_tet": e["trigger"]["fest"] = "tet"; e["trigger"]["min_day"] = 1
    P.write_text(json.dumps(d, ensure_ascii=False, indent=2) + "\n", encoding="utf8"); print(len(d["events"]))
