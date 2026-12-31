// Minigame "Năn nỉ mua pizza" (persuade_dialogue, sự kiện pizza_tra_thu). Hội thoại trước cửa nhà: phía trên là cảnh phố nhìn từ trên, phía dưới là chân dung và lời thoại.
// Người mở cửa có một tính cách ẩn (mẹ bỉm sữa, dân văn phòng, sinh viên, ông chú khó tính) — câu nói đầu tiên là gợi ý.
// Mỗi lượt chọn một cách nói: 1 Kể khổ · 2 Pha trò · 3 Giảm giá · 4 Khen. Hợp tính thì "Thiện cảm" tăng nhiều,
// lặp lại cách vừa dùng thì giảm tác dụng. Kiên nhẫn: trúng tính không mất, tạm được mất 1, trật tính mất 2.
// Game không nói thẳng cách nào hợp: người chơi tự đoán qua câu trả lời, nét mặt và thanh thiện cảm. Chần chừ quá 9 giây cũng mất kiên nhẫn.
// Thắng: thiện cảm đủ 100. Thua: hết kiên nhẫn, cửa đóng sập.
using System;
using UnityEngine;

namespace Shipper
{
    public partial class Persuade : IMinigame
    {
        class Who
        {
            public string name, face, ped, house, x, open; // ped, house: hình nhỏ và căn nhà trong cảnh phố; x: cách gọi (chị/anh/chú)
            public int[] gain;                 // theo cách nói: kể khổ, pha trò, giảm giá, khen
            public string[] good, ok, bad;
            public string win;
        }

        static string[] Ways => _Ways.V;
        static readonly Tr<string[]> _Ways = new Tr<string[]>(() => new string[] { Lang.T("Kể khổ"), Lang.T("Pha trò"), Lang.T("Giảm giá"), Lang.T("Khen") });
        static string[][] Lines => _Lines.V;
        static readonly Tr<string[][]> _Lines = new Tr<string[][]>(() => new string[][]
        {
            new[] { Lang.T("Dạ em bị bom nguyên 20 hộp, mất gần hết tháng lương rồi..."), Lang.T("Em chạy từ sáng chưa có miếng gì vô bụng, còn ôm 20 hộp này..."), Lang.T("Không bán được chắc em phải ăn pizza trừ cơm cả tháng {x} ơi.") },
            new[] { Lang.T("{X} mua một hộp, em tặng kèm... một nụ cười!"), Lang.T("Pizza này ăn vô là trúng vé số đó {x}, em thề!"), Lang.T("Em ôm 20 hộp mệt quá trời, {x} phụ em bớt nha.") },
            new[] { Lang.T("Em để 100k thôi, rẻ hơn trên app 20k luôn!"), Lang.T("Mua 2 hộp em bớt thêm 30k, mua 5 hộp em... khóc."), Lang.T("Giá vốn em để lại, lỗ cũng được, miễn đừng bỏ phí {x} ơi.") },
            new[] { Lang.T("Nhìn {x} là biết người sành ăn rồi."), Lang.T("{X} nói chuyện dễ thương vậy chắc hàng xóm quý lắm."), Lang.T("Cả hẻm này em thấy có mỗi {x} là nhìn hiền.") },
        });

        static Who[] People => _People.V;
        static readonly Tr<Who[]> _People = new Tr<Who[]>(() => new Who[]
        {
            new Who { name = Lang.T("Chị Hạnh (mẹ bỉm)"), face = "people/portraits/portrait-khach-nu", ped = "ped-girl", house = "tube-house-b", x = Lang.T("chị"),
                open = Lang.T("Suỵt! Nói nhỏ thôi em, con chị mới ngủ... Pizza gì? Chị có đặt đâu."),
                gain = new[] { 38, 8, 18, 22 },
                good = new[] { Lang.T("Trời ơi tội nghiệp... con chị mai mốt mà đi ship chắc chị khóc."), Lang.T("Thôi thôi đừng kể nữa, chị nghe mà xót.") },
                ok = new[] { Lang.T("Ừm... nói tiếp đi, nhỏ thôi."), Lang.T("Cũng được... mà chị đang tính tiền sữa tháng này.") },
                bad = new[] { Lang.T("Suỵt! Cười gì to vậy, bé thức bây giờ!"), Lang.T("Em làm ồn quá à.") },
                win = Lang.T("Thôi lấy chị 5 hộp, để chị nhắn nhóm mẹ bỉm trong chung cư luôn.") },
            new Who { name = Lang.T("Chị Vy (dân văn phòng)"), face = "people/portraits/portrait-vy", ped = "ped-girl", house = "apartment", x = Lang.T("chị"),
                open = Lang.T("Chị đang họp online, có 30 giây thôi. Bao nhiêu một hộp, nói nhanh."),
                gain = new[] { 5, 14, 40, 4 },
                good = new[] { Lang.T("Ok giá này được. Còn gì nữa không?"), Lang.T("Hmm, tính ra rẻ hơn đặt qua app đó.") },
                ok = new[] { Lang.T("Ừ, rồi sao nữa?"), Lang.T("Chị cười rồi đó, nói lẹ đi.") },
                bad = new[] { Lang.T("Em ơi chị không có thời gian nghe tâm sự."), Lang.T("Khen gì tầm này, chị đang tắt mic đó.") },
                win = Lang.T("Deal. Chị lấy 5 hộp cho team, để chị nhắn phòng kế toán lấy thêm.") },
            new Who { name = Lang.T("Tú (sinh viên)"), face = "people/portraits/portrait-bao", ped = "ped-man", house = "tube-house-a-tile", x = Lang.T("anh"),
                open = Lang.T("Ủa gì dzậy trời, 20 hộp pizza luôn hả? Ai đặt vậy, quay TikTok hả anh?"),
                gain = new[] { 16, 40, 24, 8 },
                good = new[] { Lang.T("Hahaha trời ơi anh này nói chuyện duyên ghê!"), Lang.T("Cười xỉu, để em quay lại đăng story.") },
                ok = new[] { Lang.T("Cũng hợp lý... sinh viên tụi em nghèo lắm á."), Lang.T("Ờ ờ, được đó.") },
                bad = new[] { Lang.T("Khen gì kỳ vậy anh, sượng trân."), Lang.T("Anh nói gì nghe như đi lừa đảo.") },
                win = Lang.T("Tụi em góp tiền lấy 5 hộp! Để em hú cả phòng trọ bên cạnh ra mua nữa.") },
            new Who { name = Lang.T("Chú Ba (khó tính)"), face = "people/portraits/portrait-chu-ba", ped = "ped-nonla", house = "tube-house-a", x = Lang.T("chú"),
                open = Lang.T("Cậu là ai? Đứng trước cửa làm gì? Tui không mua gì đâu."),
                gain = new[] { 20, -8, 14, 38 },
                good = new[] { Lang.T("Hừm... cậu cũng biết ăn nói ghê."), Lang.T("Ờ, hồi trẻ tui cũng có tiếng trong xóm này.") },
                ok = new[] { Lang.T("Hừ. Rồi sao?"), Lang.T("Tui nghe nè, nói tiếp đi.") },
                bad = new[] { Lang.T("Giỡn cái gì! Thanh niên bây giờ..."), Lang.T("Đừng có giỡn nhây với tui.") },
                win = Lang.T("Thôi được, lấy tui 5 hộp. Để tui kêu mấy ông bạn đánh cờ đầu hẻm qua lấy thêm.") },
        });

        const float TURN = 9, REACT = 1.8f;
        readonly Action<bool> onEnd;
        readonly Who who;
        int favor, patience = 5, last = -1, turn, sel; // sel: lựa chọn đang trỏ bằng phím mũi tên
        Img bg;
        float waitT = TURN, reactT, shake, anim;
        bool sad, finished, won;
        string mine, theirs;
        string msg = Lang.T("Đoán tính người ta qua câu nói rồi chọn 1-4 (hoặc mũi tên + Enter). Đừng dùng một chiêu hai lần liền!");

        public Persuade(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            who = People[UnityEngine.Random.Range(0, People.Length)];
            theirs = who.open;
            mine = Fmt(Lang.T("Dạ có người đặt 20 hộp pizza tới đây rồi tắt máy, mà em lỡ ứng 2 triệu 4 trả quán rồi. {X} mua giùm em vài hộp nha?"), who.x);
        }

        static string Fmt(string s, string x) => s.Replace("{x}", x).Replace("{X}", char.ToUpper(x[0]) + x.Substring(1));
        static string Pick(string[] a) => a[UnityEngine.Random.Range(0, a.Length)];

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (n == -1) n = sel; // Enter: chọn ô đang trỏ
            if (reactT > 0 || n < 0 || n > 3) return;
            sel = n;
            Say(n);
        }

        void Say(int k)
        {
            turn++;
            mine = Fmt(Pick(Lines[k]), who.x);
            int fit = who.gain[k], g = fit;
            bool repeat = k == last;
            if (repeat) g = Mathf.RoundToInt(g * .4f);
            g += UnityEngine.Random.Range(-3, 4);
            favor = Mathf.Clamp(favor + g, 0, 100);
            last = k;
            if (repeat) { patience--; theirs = Lang.T("Em nói câu đó rồi mà. Hết chiêu rồi hả?"); sad = true; }
            else if (fit >= 30) { theirs = Pick(who.good); sad = false; }
            else if (fit >= 12) { patience--; theirs = Pick(who.ok); sad = false; }
            else { theirs = Pick(who.bad); sad = true; patience -= 2; shake = .35f; }
            msg = repeat ? Lang.T("Câu này nói rồi, nghe hết linh.") : Lang.T("Nhìn mặt và nghe câu trả lời mà đoán ý...");
            reactT = REACT; waitT = TURN;
            Check();
        }

        void Check()
        {
            if (favor >= 100) { finished = true; won = true; sad = false; theirs = who.win; msg = Lang.T("Thuyết phục thành công!"); }
            else if (patience <= 0) { finished = true; won = false; sad = true; theirs = Lang.T("Thôi em đi đi, đừng làm phiền nữa."); msg = Lang.T("Cửa đóng sập."); }
        }

        void Tick(float dt)
        {
            shake = Mathf.Max(0, shake - dt); anim += dt;
            if (finished) return;
            if (reactT > 0)
            {
                reactT -= dt;
                if (reactT <= 0) msg = Lang.T("Lượt ") + (turn + 1) + Lang.T(": nói gì tiếp đây? (1-4)");
                return;
            }
            waitT -= dt;
            if (waitT <= 0)
            {
                patience--; waitT = TURN; sad = true; mine = "...";
                theirs = Lang.T("Sao đứng đó nhìn hoài vậy? Nói gì thì nói lẹ đi.");
                msg = Lang.T("Chần chừ lâu quá, mất kiên nhẫn.");
                reactT = REACT;
                Check();
            }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("nn-nen0")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;

            // cảnh phố: khách đứng trước cửa nhà mình, shipper ôm cọc pizza đứng đối diện
            const int TOP = 124, DOOR = 120;
            if (bg == null)
            {
                bg = TopView.Bake(SW, SH, TOP, 190, 0, 1, 1, true, 4);
                TopView.Stamp(bg, who.house, DOOR, TOP);
            }
            c.Blit(bg, 0, 0);
            int feet = TOP + 34;
            bool gone = finished && !won; // đóng cửa vô nhà
            int step = won ? (int)(anim * 5) % 2 * 2 : 0;
            if (!gone) TopView.Person(c, who.ped, TopView.RIGHT, 1, DOOR, feet - step);
            TopView.Person(c, "shipper", TopView.LEFT, 1, DOOR + 62, feet);
            var stack = Art.Img("props/mini/pizza-stack");
            for (int i = 0; i < (won ? 1 : 2); i++)
            {
                TopView.Shadow(c, DOOR + 94 + i * 28, feet, 13);
                TopView.Blit(c, stack, DOOR + 94 + i * 28, feet + 2, 1);
            }
            c.TextOutlined(u.F10, won ? Lang.T("bớt được 5 hộp!") : Lang.T("20 hộp"), DOOR + 108, feet - 54, Pal.WallYLight);
            // phản ứng trên đầu khách: tim, dấu ba chấm, dấu bực
            if (!gone && (reactT > 0 || won))
            {
                if (sad) c.TextOutlined(u.F12, "!!", DOOR, feet - 62, Pal.RedLight);
                else Heart(c, DOOR - 5, feet - 60 - (int)(anim * 8) % 4, true);
            }

            // chân dung lớn
            int dx = 14 + (shake > 0 ? (((int)(shake * 60)) % 2) * 4 - 2 : 0);
            u.Nine("panel", dx - 4, 160, 172, 180);
            c.Fill(dx + 2, 166, 160, 160, Pal.WallYLight);
            string face = who.face + (sad ? "-sad" : "");
            if (!Art.Has(face)) face = who.face;
            Blit2x(c, Art.Img(face), dx + 2, 166);
            c.TextOutlined(u.F10, who.name, dx + 82, 311, Pal.White);

            // lời khách
            u.Nine("panel", 190, 172, 440, 46);
            c.Text(u.F10, who.x == Lang.T("chú") ? Lang.T("Chú:") : who.x == Lang.T("anh") ? Lang.T("Tú:") : Lang.T("Chị:"), 202, 177, Pal.TealDark);
            Wrap(u, theirs, 236, 177, 384);
            // lời mình
            if (mine != "")
            {
                u.Nine("panel", 190, 222, 440, 46);
                c.Text(u.F10, Lang.T("Bạn:"), 202, 227, Pal.Teal);
                Wrap(u, mine, 236, 227, 384);
            }

            // lựa chọn
            if (!finished)
            {
                if (Inp.Down(K.Left) || Inp.Down(K.Right)) { sel ^= 1; Sfx.Play("click"); } // lưới 2x2
                if (Inp.Down(K.Up) || Inp.Down(K.Down)) { sel ^= 2; Sfx.Play("click"); }
                int tap = -1;
                for (int i = 0; i < 4; i++)
                {
                    int bx = 190 + (i % 2) * 222, by = 272 + (i / 2) * 25;
                    if (i == sel) { c.Fill(bx - 2, by - 2, 218 + 4, 2, Pal.WallYLight); c.Fill(bx - 2, by + 22, 218 + 4, 2, Pal.WallYLight); c.Fill(bx - 2, by, 2, 22, Pal.WallYLight); c.Fill(bx + 218, by, 2, 22, Pal.WallYLight); }
                    bool dim = reactT > 0;
                    u.Nine(i == last ? "panel" : "button", bx, by, 218, 22);
                    var col = i == last ? Pal.Concrete : dim ? Pal.ConcreteLight : Pal.White;
                    c.Text(u.F10, (i + 1) + ". " + Ways[i], bx + 109, by + 4, col, 1);
                    if (Inp.ClickIn(new RectInt(bx, by, 218, 24))) tap = i;
                }
                if (tap >= 0) Key(tap);
                if (reactT <= 0)
                {
                    c.Fill(190, 322, 440, 5, Pal.Outline);
                    c.Fill(191, 323, Mathf.RoundToInt(438 * waitT / TURN), 3, waitT < 3 ? Pal.RedLight : Pal.TealLight);
                }
            }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 240));
            c.Text(u.F12, Lang.T("Năn nỉ mua pizza"), 8, 4, Pal.White);
            c.Text(u.F10, Lang.T("Thiện cảm"), 190, 4, Pal.White);
            c.Fill(250, 9, 122, 8, Pal.Outline);
            c.Fill(251, 10, Mathf.RoundToInt(120 * favor / 100f), 6, Pal.RedLight);
            c.Text(u.F10, Lang.T("Kiên nhẫn"), 400, 4, Pal.White);
            for (int i = 0; i < 5; i++) Heart(c, 462 + i * 14, 9, i < patience);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80 + 90, SH - 72, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2 + 90, SH - 70, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 + 10, SH - 72, 160, 20))) onEnd(won);
            }
        }

        // xuống dòng theo bề rộng (tối đa 3 dòng)
        static void Wrap(Ui u, string s, int x, int y, int w)
        {
            var words = s.Split(' ');
            string line = "";
            int n = 0;
            foreach (var wd in words)
            {
                string tryL = line == "" ? wd : line + " " + wd;
                if (u.F10.Width(tryL) > w && line != "")
                {
                    u.c.Text(u.F10, line, x, y + n * 12, Pal.Outline);
                    n++; line = wd;
                    if (n >= 3) return;
                }
                else line = tryL;
            }
            if (line != "") u.c.Text(u.F10, line, x, y + n * 12, Pal.Outline);
        }

        static void Heart(Canvas32 c, int x, int y, bool full)
        {
            var col = full ? Pal.RedLight : Pal.Asphalt;
            c.Fill(x + 1, y, 3, 2, col); c.Fill(x + 6, y, 3, 2, col);
            c.Fill(x, y + 2, 10, 3, col); c.Fill(x + 1, y + 5, 8, 2, col); c.Fill(x + 3, y + 7, 4, 2, col);
        }

        static void Blit2x(Canvas32 c, Img im, int x, int y)
        {
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                {
                    var col = im.px[j * im.w + i];
                    if (col.a != 0) c.Fill(x + i * 2, y + j * 2, 2, 2, col);
                }
        }
    }
}
