// Mở đầu cốt truyện, chạy một lần khi bấm Chơi mới. Dùng khung hội thoại sẵn có (Talk). Esc bỏ qua cả đoạn.
// Sửa lời: sửa thẳng ở đây (tiếng Việt) rồi thêm bản tiếng Anh vào tools/i18n/en/prologue.json và chạy i18n.py export.
using System;
using System.Collections.Generic;

namespace Shipper
{
    public static class Prologue
    {
        const string ME = "people/portraits/portrait-shipper", MA = "people/portraits/portrait-me-ngoc", HAI = "people/portraits/portrait-khach-nu";

        class Beat
        {
            public string title, face, tag;
            public bool dark, home;   // dark: nền đen (ở quê); home: trong phòng trọ
            public (string who, string text)[] lines;
            public string[] picks;
        }

        static List<Beat> Make()
        {
            string ma = Lang.T("Má"), hai = Lang.T("Chị Hai");
            string que = Lang.T("Mở đầu · Quê nhà"), pho = Lang.T("Mở đầu · Phường Bến Mới"), tro = Lang.T("Mở đầu · Phòng trọ");
            return new List<Beat>
            {
                new Beat { title = que, face = ME, dark = true, lines = new[] {
                    ("", Lang.T("Tiệm tạp hoá của má nằm cuối chợ quê. Từ ngày đầu chợ mọc lên cái siêu thị mini, có bữa cả ngày má bán được đúng hai gói bột giặt.")),
                } },
                new Beat { title = que, face = MA, dark = true, lines = new[] {
                    (ma, Lang.T("Con lên thành phố đi. Ở đây giữ tiệm với má hoài sao được con?")),
                    (ma, Lang.T("Cầm lấy 200 ngàn. Làm được thì ở, không được thì về, má vẫn chừa chỗ sau quầy cho con.")),
                } },
                new Beat { title = pho, face = ME, lines = new[] {
                    ("", Lang.T("Bốn tiếng xe khách, hai lần chết máy, và một con gà của ai đó ngủ trên chân bạn suốt dọc đường.")),
                    ("", Lang.T("Chị Hai đứng đợi ở đầu hẻm, một tay cầm chùm chìa khoá, một tay vịn chiếc Wave cũ.")),
                } },
                new Beat { title = pho, face = HAI, lines = new[] {
                    (hai, Lang.T("Xe này chị chạy tám năm rồi. Nó chưa bao giờ bỏ chị giữa đường. Trừ mấy bữa hết xăng.")),
                    (hai, Lang.T("Phòng trọ chị lo xong rồi. Còn cơm với xăng thì em tự lo nha. Kẹt quá thì nói chị, đừng có giấu.")),
                } },
                new Beat { title = tro, face = ME, home = true, lines = new[] {
                    ("", Lang.T("Phòng có một tấm chiếu, một cái bếp ga mini và hai gói mì người thuê trước để lại. Vậy là có bữa tối.")),
                    ("", Lang.T("Bạn tải app Giao Lẹ. Màn hình hiện lên câu hỏi: \"Vì sao bạn muốn làm shipper?\"")),
                }, picks = new[] {
                    Lang.T("Để có tiền gửi về cho má"),
                    Lang.T("Để không ai bắt em ngồi yên một chỗ"),
                    Lang.T("Vì mấy chỗ khác không ai nhận em"),
                } },
                new Beat { title = tro, face = ME, home = true, lines = new[] {
                    (Lang.T("App Giao Lẹ"), Lang.T("Cảm ơn bạn! Câu trả lời này không ảnh hưởng gì tới kết quả. Tài khoản đã được duyệt.")),
                    ("", Lang.T("Hồ sơ của bạn hiện 5,0 sao. Đó là số điểm đẹp nhất đời bạn, vì chưa có khách nào kịp chấm.")),
                } },
                new Beat { title = tro, face = MA, tag = Lang.T("nhắn tin"), home = true, lines = new[] {
                    (ma, Lang.T("Dậy chưa con? Nhớ đội mũ bảo hiểm. Nhớ ăn sáng. Nhớ gọi má.")),
                } },
                new Beat { title = tro, face = ME, home = true, lines = new[] {
                    ("", Lang.T("Sáu giờ sáng. Ngoài hẻm có tiếng rao bánh mì. Điện thoại rung: đơn đầu tiên đang chờ. Bạn đội mũ, hít một hơi, và lần đầu tiên có người gọi bạn là \"anh shipper\".")),
                } },
            };
        }

        public static void Play(Game g, Action done) => Step(g, Make(), 0, done);

        static void Step(Game g, List<Beat> l, int i, Action done)
        {
            if (i >= l.Count) { done(); return; }
            var b = l[i];
            if (b.home && g.home == null) g.EnterHome();
            var m = new Modal { title = b.title, portrait = b.face, tag = b.tag, dark = b.dark, skip = done };
            foreach (var x in b.lines) m.lines.Add(x);
            if (b.picks != null) for (int k = 0; k < b.picks.Length; k++) m.buttons.Add((k + 1) + ". " + b.picks[k]);
            else m.buttons.Add(Lang.T("Tiếp tục"));
            m.cb = _ => Step(g, l, i + 1, done);
            g.ui.Open(m);
        }
    }
}
