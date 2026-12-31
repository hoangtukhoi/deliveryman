// Minigame "Bà ơi bấm nút xanh!" (teach_grandma_phone, sự kiện ba_tu_pho_2).
// Bà Tư muốn gọi video cho con trai ở Úc. Người chơi KHÔNG cầm máy, chỉ nói (chọn câu 1-3) để bà tự bấm.
// 5 bước + 1 sự cố ngẫu nhiên xen giữa. Nói sai: bà làm theo nghĩa đen, mất 1 nấc kiên nhẫn (4 nấc, hết là thua).
// Phím 4 "Để con bấm cho nhanh": xong ngay (tính thắng) nhưng bà không học được gì.
// Toàn bộ màn hình điện thoại vẽ bằng code lên Canvas32; tên app là tên tự đặt, không dùng thương hiệu thật.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public interface IMinigame
    {
        void Draw(Ui u, float dt);
        void Key(int n);  // 0..6 = phím 1..7, -1 = Enter, -2 = Space
    }

    public partial class GrandmaPhone : IMinigame
    {
        class Opt { public string say, react; public bool ok; }
        class Step { public string screen, ask, done; public List<Opt> opts; }

        readonly List<Step> steps = new List<Step>();
        readonly Action<bool> onEnd;
        int step, patience = 4, sel; // sel: dòng đang trỏ bằng phím mũi tên
        string bubble = Lang.T("Con chỉ bà với. Bà bấm hoài không được.");
        bool sad, finished, won, helped;
        public bool Helped => helped; // bấm giùm: bà chưa học được, lần sau lại nhờ
        float t, shake;
        List<Opt> shown;

        static Opt O(string say, string react, bool ok = false) => new Opt { say = say, react = react, ok = ok };

        public GrandmaPhone(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            steps.Add(new Step
            {
                screen = "lock", ask = Lang.T("Nó khóa màn hình rồi con ơi, mở sao vậy?"), done = Lang.T("À, nó mở ra rồi nè!"),
                opts = new List<Opt>
                {
                    O(Lang.T("Bà vuốt nhẹ một ngón từ dưới lên ạ"), "", true),
                    O(Lang.T("Bà vuốt lên ạ"), Lang.T("Bà lấy nguyên bàn tay chà lên màn hình như lau bụi. \"Vuốt rồi đó, sao nó không ra?\"")),
                    O(Lang.T("Bà bấm cái nút bên hông"), Lang.T("Bà bấm giữ nút nguồn. Màn hình tắt ngóm. \"Trời, nó tắt luôn rồi con ơi!\"")),
                },
            });
            steps.Add(new Step
            {
                screen = "home", ask = Lang.T("Rồi giờ bấm cái nào con? Cái nào cũng có hình."), done = Lang.T("Cái hình máy quay xanh xanh đây phải hông?"),
                opts = new List<Opt>
                {
                    O(Lang.T("Bà bấm ô màu xanh lá có hình máy quay"), "", true),
                    O(Lang.T("Bà bấm cái hình màu xanh dương"), Lang.T("Bà mở nhầm app Mặt Sách, trúng cái video nấu canh chua. \"Khoan con, để bà coi hết cái này cái đã.\"")),
                    O(Lang.T("Bà bấm cái app gọi điện"), Lang.T("Bà bấm nút gọi thường, gọi trúng tổng đài. \"Nó kêu bấm phím 1 phím 2 gì lẹ quá, bà nghe không kịp con ơi!\"")),
                },
            });
            steps.Add(new Step
            {
                screen = "contacts", ask = Lang.T("Trời, sao nhiều tên quá vậy con?"), done = Lang.T("Đây rồi! Thằng Hiếu bên Úc đây nè."),
                opts = new List<Opt>
                {
                    O(Lang.T("Bà gõ chữ \"Úc\" vô ô tìm kiếm ở trên"), "", true),
                    O(Lang.T("Bà kéo xuống tìm tên anh Hiếu"), Lang.T("Bà kéo, kéo, kéo... \"Quá trời đứa tên Hiếu luôn con ơi, biết đứa nào là con bà?\"")),
                    O(Lang.T("Bà bấm người đầu tiên"), Lang.T("Bà bấm trúng \"Hiếu Bán Xôi\". Đầu bên kia: \"Dạ xôi mặn hay xôi ngọt cô?\"")),
                },
            });
            steps.Add(new Step
            {
                screen = "contact", ask = Lang.T("Có hai cái nút nè, cái nào con?"), done = Lang.T("Nó đổ chuông rồi! Nó đổ chuông rồi!"),
                opts = new List<Opt>
                {
                    O(Lang.T("Bà bấm cái nút máy quay nhỏ cạnh tên anh Hiếu"), "", true),
                    O(Lang.T("Bà bấm nút hình máy quay phim"), Lang.T("Bà mở nhầm camera, quay một đoạn dài cái trần nhà. \"Ủa, sao hổng thấy mặt thằng Hiếu đâu hết con?\"")),
                    O(Lang.T("Bà bấm cái nút ống nghe"), Lang.T("Bà gọi thường. \"Alo, alo... sao không thấy mặt nó?\" Bà cúp máy.")),
                },
            });
            steps.Add(new Step
            {
                screen = "calling", ask = Lang.T("Nó bắt máy rồi, giờ sao con?"), done = "",
                opts = new List<Opt>
                {
                    O(Lang.T("Bà cầm máy ra trước mặt, dựng đứng lên"), "", true),
                    O(Lang.T("Bà áp điện thoại vô tai nghe cho rõ"), Lang.T("Bà áp máy vô tai. Bên Úc chỉ thấy... một cái tai. \"Má? Má ơi?\"")),
                    O(Lang.T("Bà nói to lên cho bên kia nghe"), Lang.T("Bà hét \"HIẾU ƠI!\" vào camera, che kín ống kính. Hàng xóm ngó qua.")),
                },
            });
            // sự cố ngẫu nhiên chèn trước bước 3 hoặc 4
            var trouble = UnityEngine.Random.value < .5f
                ? new Step
                {
                    screen = "torch", ask = Lang.T("Ủa, sao đằng sau nó sáng trưng vậy con?"), done = Lang.T("Tắt rồi. Nãy giờ làm bà hết hồn."),
                    opts = new List<Opt>
                    {
                        O(Lang.T("Bà vuốt từ trên xuống, bấm hình bóng đèn"), "", true),
                        O(Lang.T("Bà thổi tắt đi"), Lang.T("Bà thổi phù phù vô cái đèn. Đèn vẫn sáng. Bà thổi mạnh hơn.")),
                        O(Lang.T("Kệ nó bà, làm tiếp đi"), Lang.T("\"Kệ sao được, nó chói mắt quá trời nè con!\" Bà úp máy xuống bàn.")),
                    },
                }
                : new Step
                {
                    screen = "zoom", ask = Lang.T("Chữ nó bự tổ chảng, bà thấy có một chữ à."), done = Lang.T("Nhỏ lại rồi, đọc được rồi."),
                    opts = new List<Opt>
                    {
                        O(Lang.T("Bà chụm hai ngón tay lại trên màn hình"), "", true),
                        O(Lang.T("Bà đeo kiếng vô thử"), Lang.T("Bà đeo kiếng vô. Chữ còn bự hơn. \"Giờ bà thấy được có nửa chữ à.\"")),
                        O(Lang.T("Bà lắc lắc cái máy"), Lang.T("Bà lắc mạnh. Máy bật luôn chế độ... đèn pin.")),
                    },
                };
            steps.Insert(UnityEngine.Random.Range(2, 4), trouble);
            Shuffle();
        }

        void Shuffle()
        {
            shown = new List<Opt>(steps[step].opts);
            for (int i = shown.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (shown[i], shown[j]) = (shown[j], shown[i]); }
            if (step > 0 || bubble == "") bubble = steps[step].ask;
            sel = 0;
        }

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (n == -1) n = sel < shown.Count ? sel : 3; // Enter: chọn dòng đang trỏ (dòng cuối là "4. Để con bấm")
            if (n == 3)
            {
                helped = true; won = true; finished = true; step = steps.Count - 1;
                bubble = Lang.T("\"Ờ, con bấm giùm bà.\" Bạn bấm một mạch là gọi được. Bà mừng, nhưng lần sau chắc lại gọi bạn tới.");
                return;
            }
            if (n < 0 || n >= shown.Count) return;
            var o = shown[n];
            if (o.ok)
            {
                sad = false;
                if (step == steps.Count - 1)
                {
                    won = true; finished = true;
                    bubble = Lang.T("\"HIẾU ƠI! Má nè!\" Đầu bên kia: \"Má! Má khoẻ hông má?\" Bà Tư khóc.");
                    return;
                }
                string done = steps[step].done;
                step++;
                Shuffle();
                bubble = done + " " + steps[step].ask;
            }
            else
            {
                patience--; sad = true; shake = .35f;
                bubble = o.react;
                if (patience <= 0)
                {
                    finished = true; won = false;
                    bubble = o.react + Lang.T(" \"Thôi con, bà già rồi... để tối thằng cháu về nó chỉ.\"");
                }
            }
        }

        public void Draw(Ui u, float dt)
        {
            t += dt;
            shake = Mathf.Max(0, shake - dt);
            if (Mg.Co("bv-nen")) { VeMoi(u); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, 215));
            int total = steps.Count;
            c.TextOutlined(u.F12, Lang.T("Chỉ bà Tư gọi video"), SW / 2, 6, Pal.White);
            c.TextOutlined(u.F10, finished ? (won ? Lang.T("Xong!") : Lang.T("Bà hết kiên nhẫn")) : Lang.T("Bước ") + (step + 1) + "/" + total, SW / 2, 22, Pal.ConcreteLight);

            // bà Tư + kiên nhẫn + lời bà
            int bx = 18, by = 44;
            u.Nine("card", bx, by, 96, 96);
            // 4 biểu cảm cầm điện thoại (Gemini, art/src/make_gemini_batch2.py); thiếu ảnh thì dùng chân dung thường
            string mood = finished ? (won ? "cry" : "grumble") : sad ? (patience <= 2 ? "grumble" : "confused") : "focus";
            string fp = "people/portraits/ba-tu-phone-" + mood;
            var face = Art.Has(fp) ? Art.Img(fp) : Art.Img(sad && !won ? "people/portraits/portrait-ba-cu-sad" : "people/portraits/portrait-ba-cu");
            int sx = shake > 0 ? (int)(Mathf.Sin(t * 60) * 2) : 0;
            c.Blit(face, bx + (96 - face.w) / 2 + sx, by + 94 - face.h);
            c.Text(u.F10, Lang.T("Kiên nhẫn"), bx + 102, by + 2, Pal.White);
            for (int i = 0; i < 4; i++) Heart(c, bx + 104 + i * 11, by + 18, i < patience ? Pal.Red : Pal.AsphaltLight);
            u.Nine("panel", bx, by + 98, 220, 120);
            int ly = by + 106;
            foreach (var l in u.F10.Wrap(bubble, 200)) { if (ly > by + 205) break; c.Text(u.F10, l, bx + 10, ly - 3, Pal.Outline); ly += 13; }

            // điện thoại
            int px = 252, py = 42, pw = 120, ph = 230;
            // máy của bà: cùng kiểu máy nền tối trong game (Phone.cs), viền bo góc pixel, ốp hoa nhí màu hồng của bà
            var bez = new Color32(0x14, 0x16, 0x1b, 255); var caseC = new Color32(0xc9, 0x6f, 0x86, 255); var caseHi = new Color32(0xe8, 0x9c, 0xae, 255);
            c.Fill(px + 2, py, pw - 4, ph, caseC); c.Fill(px, py + 2, pw, ph - 4, caseC); c.Fill(px + 1, py + 1, pw - 2, ph - 2, caseC);
            c.Fill(px + 3, py + 1, pw - 6, 1, caseHi);
            for (int k = 0; k < 9; k++) { int hx = px + 6 + (k * 37) % (pw - 12), hy = py + 4 + (k * 53) % (ph - 8); if (hx > px + 5 && hx < px + pw - 7) c.Fill(hx, hy, 2, 2, caseHi); }
            c.Fill(px + 5, py + 4, pw - 10, ph - 8, bez);
            int scx = px + 8, scy = py + 18, sw = pw - 16, sh = ph - 34;
            c.Fill(px + pw / 2 - 10, py + 9, 20, 3, new Color32(0x2f, 0x34, 0x40, 255)); // loa
            c.Fill(px + pw / 2 - 8, py + ph - 13, 16, 3, new Color32(0x2f, 0x34, 0x40, 255)); // vạch home
            Screen(u, finished ? (won ? "video" : steps[step].screen) : steps[step].screen, scx, scy, sw, sh);

            // lựa chọn
            int ox = 392, oy = 50, ow = 232;
            if (!finished)
            {
                c.Text(u.F10, Lang.T("Bạn nói:"), ox, oy - 6, Pal.White);
                int cnt = shown.Count + 1, tap = -1;
                if (Inp.Down(K.Up)) { sel = (sel + cnt - 1) % cnt; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { sel = (sel + 1) % cnt; Sfx.Play("click"); }
                oy += 10;
                for (int i = 0; i < shown.Count; i++)
                {
                    var lines = u.F10.Wrap((i + 1) + ". " + shown[i].say, ow - 14);
                    int hh = lines.Count * 13 + 8;
                    u.Nine("button-alt", ox, oy, ow, hh);
                    if (i == sel) { c.Fill(ox - 2, oy - 2, ow + 4, 2, Pal.WallYLight); c.Fill(ox - 2, oy + hh, ow + 4, 2, Pal.WallYLight); c.Fill(ox - 2, oy, 2, hh, Pal.WallYLight); c.Fill(ox + ow, oy, 2, hh, Pal.WallYLight); }
                    for (int k = 0; k < lines.Count; k++) c.Text(u.F10, lines[k], ox + 7, oy + 1 + k * 13, Pal.Outline);
                    if (Inp.ClickIn(new RectInt(ox, oy, ow, hh))) tap = i;
                    oy += hh + 4;
                }
                oy += 6;
                u.Nine("button", ox, oy, ow, 20);
                if (sel == shown.Count) { c.Fill(ox - 2, oy - 2, ow + 4, 2, Pal.WallYLight); c.Fill(ox - 2, oy + 20, ow + 4, 2, Pal.WallYLight); c.Fill(ox - 2, oy, 2, 20, Pal.WallYLight); c.Fill(ox + ow, oy, 2, 20, Pal.WallYLight); }
                c.Text(u.F10, Lang.T("4. Để con bấm cho nhanh"), ox + 7, oy + 2, Pal.White);
                if (Inp.ClickIn(new RectInt(ox, oy, ow, 20))) tap = 3;
                if (tap >= 0) Key(tap);
            }
            else
            {
                u.Nine("button", ox, oy, ow, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), ox + 7, oy + 2, Pal.White);
                if (Inp.ClickIn(new RectInt(ox, oy, ow, 20))) { onEnd(won); return; }
                if (helped) c.Text(u.F10, Lang.T("Bà chưa tự làm được lần nào."), ox, oy + 30, Pal.ConcreteLight);
            }
        }

        static readonly string[] HeartPx = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };

        static void Heart(Canvas32 c, int x, int y, Color32 col)
        {
            for (int j = 0; j < HeartPx.Length; j++)
                for (int i = 0; i < HeartPx[j].Length; i++)
                    if (HeartPx[j][i] == '#') c.Put(x + i, y + j, col);
        }

        // Màn hình app giả (sw × sh px)
        void Screen(Ui u, string s, int x, int y, int w, int h)
        {
            var c = u.c;
            var F = u.F10;
            var green = new Color32(0x4c, 0x96, 0x49, 255);
            var blue = new Color32(0x4e, 0x93, 0xc2, 255);
            switch (s)
            {
                case "lock":
                    c.Fill(x, y, w, h, new Color32(0x23, 0x26, 0x2e, 255));
                    // hình nền: ảnh cháu (khung ảnh pixel tối giản: trời cam, đồi xanh)
                    c.Fill(x + 10, y + 84, w - 20, 60, new Color32(0x2f, 0x34, 0x40, 255));
                    c.Fill(x + 12, y + 86, w - 24, 34, new Color32(0xff, 0xc9, 0x8a, 255));
                    for (int k = 0; k < w - 24; k++) c.Fill(x + 12 + k, y + 112 - (int)(6 * Mathf.Sin(k * .08f)), 1, 30 + (int)(6 * Mathf.Sin(k * .08f)), new Color32(0x5e, 0x80, 0x6e, 255));
                    c.Text(u.F12, "9:41", x + w / 2, y + 40, new Color32(0xee, 0xf0, 0xf5, 255), 1);
                    c.Text(F, Lang.T("Thứ Bảy"), x + w / 2, y + 58, Pal.Glass, 1);
                    if (((int)(t * 2)) % 2 == 0) c.Text(F, Lang.T("↑ vuốt để mở"), x + w / 2, y + h - 22, Pal.White, 1);
                    break;
                case "home":
                    c.Fill(x, y, w, h, new Color32(0x23, 0x26, 0x2e, 255));
                    AppIcon(c, F, x + 10, y + 20, green, Lang.T("Gọi Lẹ"), 0);
                    AppIcon(c, F, x + 56, y + 20, blue, Lang.T("Mặt Sách"), 1);
                    AppIcon(c, F, x + 10, y + 78, Pal.Red, Lang.T("Ống Tuýp"), 2);
                    AppIcon(c, F, x + 56, y + 78, Pal.White, Lang.T("Lịch"), 3);
                    break;
                case "contacts":
                    c.Fill(x, y, w, h, Pal.White);
                    c.Fill(x + 4, y + 4, w - 8, 14, Pal.Line);
                    c.Text(F, Lang.T("Tìm kiếm..."), x + 8, y + 3, Pal.Concrete);
                    string[] names = { Lang.T("Hiếu Bán Xôi"), Lang.T("Hiếu Chú Bảy"), Lang.T("Hiếu Sửa Xe"), Lang.T("Hiếu Cháu Út"), Lang.T("Hiếu Ve Chai"), Lang.T("Hiếu Bảo Hiểm"), Lang.T("Hiếu ???") };
                    for (int i = 0; i < names.Length; i++)
                    {
                        int ry = y + 22 + i * 22;
                        c.Fill(x + 4, ry + 3, 12, 12, Pal.ConcreteLight);
                        c.Text(F, names[i], x + 20, ry, Pal.Outline);
                        c.Fill(x + 4, ry + 19, w - 8, 1, Pal.Line);
                    }
                    break;
                case "contact":
                    c.Fill(x, y, w, h, Pal.White);
                    c.Fill(x + w / 2 - 18, y + 16, 36, 36, Pal.ConcreteLight);
                    c.Text(F, "H", x + w / 2, y + 26, Pal.Outline, 1);
                    c.Text(F, Lang.T("Thằng Hiếu (Úc)"), x + w / 2, y + 58, Pal.Outline, 1);
                    c.Fill(x + 18, y + 90, 26, 26, green);   // ống nghe
                    c.Text(F, Lang.T("Gọi"), x + 31, y + 96, Pal.White, 1);
                    c.Fill(x + w - 44, y + 90, 26, 26, green); // máy quay nhỏ
                    c.Fill(x + w - 39, y + 99, 10, 8, Pal.White);
                    c.Fill(x + w - 28, y + 100, 4, 6, Pal.White);
                    c.Text(F, Lang.T("(máy quay phim)"), x + w / 2, y + h - 30, Pal.Concrete, 1);
                    break;
                case "calling":
                    c.Fill(x, y, w, h, new Color32(0x2c, 0x63, 0x40, 255));
                    c.Text(F, Lang.T("Thằng Hiếu (Úc)"), x + w / 2, y + 30, Pal.White, 1);
                    c.Text(F, Lang.T("Đã kết nối"), x + w / 2, y + 46, Pal.LeafLight, 1);
                    int r = 6 + (int)(t * 8) % 10;
                    c.Fill(x + w / 2 - r, y + 90 - r, r * 2, r * 2, Pal.A(Pal.White, 60));
                    c.Fill(x + w / 2 - 5, y + 85, 10, 10, Pal.White);
                    break;
                case "torch":
                    c.Fill(x, y, w, h, Pal.Glass);
                    if (((int)(t * 4)) % 2 == 0) c.Fill(x - 6, y - 6, w + 12, 10, Pal.A(Pal.White, 200));
                    c.Text(F, Lang.T("ĐÈN PIN: BẬT"), x + w / 2, y + h / 2, Pal.Outline, 1);
                    break;
                case "zoom":
                    c.Fill(x, y, w, h, Pal.White);
                    for (int k = 0; k < 4; k++) c.Text(u.F12, "Hi", x + 6 + k * 30, y + 40 + k * 30, Pal.Outline);
                    c.Text(F, Lang.T("(chữ phóng to x8)"), x + w / 2, y + h - 22, Pal.Concrete, 1);
                    break;
                case "video":
                    c.Fill(x, y, w, h, Pal.AsphaltDeep);
                    var son = Art.Img("people/portraits/portrait-con-trai");
                    c.Blit(son, x + (w - son.w) / 2, y + 30);
                    c.Text(F, Lang.T("Má!"), x + w / 2, y + 120, Pal.WallYLight, 1);
                    c.Fill(x + w - 30, y + h - 40, 24, 32, Pal.ConcreteLight); // ô nhỏ: mặt bà
                    break;
            }
        }

        static void AppIcon(Canvas32 c, PFont F, int x, int y, Color32 col, string label, int glyph)
        {
            // icon bo góc cắt pixel, mép trên sáng, đáy tối (giống icon điện thoại trong game)
            c.Fill(x + 2, y, 34, 38, col); c.Fill(x, y + 2, 38, 34, col); c.Fill(x + 1, y + 1, 36, 36, col);
            c.Fill(x + 3, y + 1, 32, 1, Pal.A(Pal.White, 110));
            c.Fill(x + 2, y + 35, 34, 2, Pal.A(Pal.Outline, 90));
            var w = Pal.White;
            switch (glyph)
            {
                case 0: c.Fill(x + 9, y + 14, 14, 10, w); c.Fill(x + 24, y + 15, 5, 8, w); break;   // máy quay
                case 1: c.Fill(x + 8, y + 16, 22, 8, w); c.Fill(x + 26, y + 12, 4, 6, w); break;    // cá voi
                case 2: for (int j = 0; j < 12; j++) c.Fill(x + 14, y + 13 + j, 1 + (j < 6 ? j : 11 - j), 1, w); break; // nút phát
                case 3: c.Text(F, "12", x + 19, y + 12, Pal.Red, 1); break;
            }
            c.Text(F, label, x + 19, y + 40, new Color32(0xee, 0xf0, 0xf5, 255), 1);
        }
    }
}
