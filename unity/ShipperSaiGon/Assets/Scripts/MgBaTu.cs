// Chỉ bà Tư gọi video, hình mới: hai bà cháu ngồi ở bàn ăn nhà bà, bên phải là cái điện thoại của bà phóng to, màn hình giống app thật.
// Luật chơi ở GrandmaPhone.cs. Nền: make_mg_v22.py ba_video(); chân dung bà cầm máy: Gemini vẽ (people/portraits/ba-tu-phone-*).
using UnityEngine;

namespace Shipper
{
    public partial class GrandmaPhone
    {
        const int PX = 462, PY = 50, PW = 160, PH = 300; // cái điện thoại
        static readonly Color32 may = new Color32(0x14, 0x16, 0x1b, 255), op = new Color32(0xc9, 0x6f, 0x86, 255), opD = new Color32(0x9c, 0x4c, 0x62, 255), opL = new Color32(0xe8, 0x9c, 0xae, 255),
            xanhLa = new Color32(0x2f, 0x9e, 0x6b, 255), xanhD = new Color32(0x3d, 0x7b, 0xd9, 255), nenApp = new Color32(0xf4, 0xf1, 0xec, 255), chuMo = new Color32(0x7a, 0x7c, 0x8c, 255), vach = new Color32(0xdc, 0xd8, 0xd2, 255);
        static Img nenMay; static byte nenToi;

        void VeMoi(Ui u)
        {
            var c = u.c; int SW = Ui.SW, total = steps.Count, dx = shake > 0 ? (int)(Mathf.Sin(t * 60) * 2) : 0;
            c.Nen2(Mg.Hinh("bv-nen"), 0, 0, Mg.Toi); Mg.DanKinh(c, "cua-so", 108, 72, Mg.Troi());
            // bà đứng bên kia bàn cầm máy, mình ngồi ghế bên trái ngó qua
            TopView.Blit(c, Mg.Khung("anim/gs/batu", 16, (int)(t * 6) % 6, 1, 32), 192 + dx, 174, 2); Mg.Dan(c, "bv-ghe", 226, 238); TopView.Sit(c, "shipper", TopView.RIGHT, 142, 208); Mg.Dan(c, "bv-ban", 226, 238);
            if (sad && !finished) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, (int)(t * 3) % 2), 116, 164, 2);
            if (finished && won) TopView.Blit(c, Mg.Khung("props/mg/emo-tim", 16, (int)(t * 3) % 2), 230, 150, 2);
            Mg.Loi(u, bubble, 192, 118, 300, 8, 446);

            Mg.Bang(u, Lang.T("Chỉ bà Tư gọi video"), finished ? won ? Lang.T("Xong!") : Lang.T("Bà hết kiên nhẫn") : Lang.T("Bước ") + (step + 1) + "/" + total, finished && !won);
            c.TextOutlined(u.F10, Lang.T("Kiên nhẫn"), 20, 24, Pal.White, 0); int hx = 28 + u.F10.Width(Lang.T("Kiên nhẫn")); for (int i = 0; i < 4; i++) PhoneUI.DrawHeart(c, hx + i * 17, 25, i < patience ? Pal.RedLight : new Color32(0x8c, 0x4a, 0x30, 255), 2);

            // khung dưới: mặt bà với mấy câu mình có thể nói
            GridShop.Wood(c, 6, 238, 440, 118); string mood = finished ? won ? "cry" : "grumble" : sad ? patience <= 2 ? "grumble" : "confused" : "focus"; var face = Art.Img("people/portraits/ba-tu-phone-" + mood);
            c.Fill(14, 249, 94, 96, Pal.Outline); c.Fill(15, 250, 92, 94, MarketUi.Paper); c.Blit(face, 61 - face.w / 2, 344 - face.h);
            const int OX = 116, OW = 322;
            if (!finished)
            {
                int cnt = shown.Count + 1, tap = -1; if (Inp.Down(K.Up)) { sel = (sel + cnt - 1) % cnt; Sfx.Play("click"); } if (Inp.Down(K.Down)) { sel = (sel + 1) % cnt; Sfx.Play("click"); }
                for (int i = 0; i < cnt; i++)
                {
                    var r = new RectInt(OX, 245 + i * 26, OW, 24); GridShop.WoodBtn(c, r, i == sel || Inp.Over(r)); if (Inp.ClickIn(r)) tap = i;
                    c.TextOutlined(u.F10, u.Fit(u.F10, i < shown.Count ? (i + 1) + ". " + shown[i].say : Lang.T("4. Để con bấm cho nhanh"), OW - 16), OX + 8, r.y + 5, i < shown.Count ? Pal.White : Pal.WallYLight, 0);
                }
                if (tap >= 0) Key(tap);
            }
            else
            {
                if (helped) c.TextOutlined(u.F10, Lang.T("Bà chưa tự làm được lần nào."), OX + OW / 2, 268, Pal.WallYLight, 1);
                var r = new RectInt(OX + OW / 2 - 90, 296, 180, 24); GridShop.WoodBtn(c, r, Inp.Over(r)); c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), OX + OW / 2, r.y + 5, Pal.White, 1);
                if (Inp.ClickIn(r)) { onEnd(won); return; }
            }

            // máy của bà: ốp hồng hoa nhí
            GridShop.Wood(c, 452, 44, 180, 312);
            if (!finished && steps[step].screen == "torch") for (int j = 0; j < 5; j++) { int k = 26 - j * 5; c.Fill(PX - k / 2, PY - k / 3, PW + k, PH / 2 + k, Pal.A(Pal.WallYLight, (byte)(26 + j * 8 + ((int)(t * 6) % 2) * 6))); } // đèn sau lưng máy sáng trưng
            for (int j = 0; j < PH; j++) { int a = j < 5 ? new[] { 5, 3, 2, 1, 1 }[j] : PH - 1 - j < 5 ? new[] { 5, 3, 2, 1, 1 }[PH - 1 - j] : 0; c.Fill(PX + a, PY + j, PW - 2 * a, 1, Pal.Outline); if (j > 0 && j < PH - 1) c.Fill(PX + a + 1, PY + j, PW - 2 * a - 2, 1, j > PH - 5 ? opD : op); }
            c.Fill(PX + 6, PY + 1, PW - 12, 1, opL); for (int k = 0; k < 40; k++) { int x = k % 2 == 0 ? PX + 2 : PX + PW - 5, y = PY + 9 + k * 7; if (y < PY + PH - 9) { c.Fill(x, y, 2, 2, k % 3 == 0 ? Pal.WallYLight : opL); } }
            c.Fill(PX + 6, PY + 5, PW - 12, PH - 10, may); c.Fill(PX + PW / 2 - 12, PY + 9, 24, 3, new Color32(0x2f, 0x34, 0x40, 255)); c.Fill(PX + PW / 2 - 16, PY + PH - 11, 32, 3, new Color32(0x4a, 0x50, 0x5e, 255));
            Man(u, finished && won ? "video" : steps[step].screen, PX + 8, PY + 16, PW - 16, PH - 32);
        }

        // ---------- màn hình ----------
        void Man(Ui u, string s, int x, int y, int w, int h)
        {
            var c = u.c; var F = u.F10; int mx = x + w / 2; var g = Game.I; string gio = g != null ? g.Hhmm() : "9:41"; var son = Art.Img("people/portraits/portrait-con-trai");
            void Hinh(byte toi)
            {
                if (nenMay == null || nenToi != toi) { var im = Mg.Hinh("bv-hinh-nen"); nenToi = toi; nenMay = new Img(w, h); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { var p = Color32.Lerp(im.px[(j >> 1) * im.w + (i >> 1)], may, toi / 255f); p.a = 255; nenMay.px[j * w + i] = p; } }
                c.Blit(nenMay, x, y);
            }
            void Tren(Color32 k) { c.Text(F, gio, x + 5, y + 1, k); c.Fill(x + w - 21, y + 4, 14, 8, k); c.Fill(x + w - 7, y + 6, 2, 4, k); c.Fill(x + w - 20, y + 5, 12, 6, xanhLa); }
            switch (s)
            {
                case "lock":
                    Hinh(96); c.TextOutlined(Art.F24, gio, mx, y + 40, Pal.White, 1); c.TextOutlined(F, RealTime.Today.Day + "/" + RealTime.Today.Month, mx, y + 72, Pal.White, 1);
                    int len = (int)(t * 26) % 18; Ui.ExitArrow(c, mx, y + h - 52 - len, 0); c.TextOutlined(F, Lang.T("↑ vuốt để mở"), mx, y + h - 28, Pal.White, 1); break;
                case "home":
                case "torch":
                    Hinh(70); c.Fill(x, y, w, 15, Pal.A(may, 150)); Tren(Pal.White);
                    App(u, x + 25, y + 28, xanhLa, Lang.T("Gọi Lẹ"), 0); App(u, x + 85, y + 28, xanhD, Lang.T("Mặt Sách"), 1); App(u, x + 25, y + 98, new Color32(0xd9, 0x40, 0x40, 255), Lang.T("Ống Tuýp"), 2);
                    App(u, x + 85, y + 98, nenApp, Lang.T("Lịch"), 3); App(u, x + 25, y + 168, new Color32(0x59, 0x60, 0x6e, 255), Lang.T("Chụp hình"), 4); App(u, x + 85, y + 168, new Color32(0xc9, 0xa2, 0x27, 255), Lang.T("Gọi điện"), 5);
                    if (s == "torch") { c.Fill(x + 8, y + h - 34, w - 16, 26, Pal.Outline); c.Fill(x + 9, y + h - 33, w - 18, 24, Pal.WallYLight); c.Text(F, Lang.T("ĐÈN PIN: BẬT"), mx, y + h - 28, Pal.Outline, 1); }
                    break;
                case "contacts":
                    c.Fill(x, y, w, h, nenApp); c.Fill(x, y, w, 40, xanhLa); Tren(Pal.White); c.Fill(x + 6, y + 18, w - 12, 17, Pal.White); c.Text(F, Lang.T("Tìm kiếm..."), x + 24, y + 19, chuMo); Kinh(c, x + 11, y + 21);
                    if ((int)(t * 2) % 2 == 0) c.Fill(x + 22, y + 21, 1, 11, Pal.Outline);
                    string[] ten = { Lang.T("Hiếu Bán Xôi"), Lang.T("Hiếu Chú Bảy"), Lang.T("Hiếu Sửa Xe"), Lang.T("Hiếu Cháu Út"), Lang.T("Hiếu Ve Chai"), Lang.T("Hiếu Bảo Hiểm"), Lang.T("Hiếu ???") };
                    for (int i = 0; i < ten.Length; i++)
                    {
                        int ry = y + 44 + i * 32; Tron(c, x + 19, ry + 14, 12, Mau[i % Mau.Length]); c.Text(F, "H", x + 19, ry + 7, Pal.White, 1); c.Text(F, u.Fit(F, ten[i], w - 44), x + 38, ry + 7, Pal.Outline); if (i < ten.Length - 1) c.Fill(x + 38, ry + 30, w - 44, 1, vach);
                    }
                    break;
                case "contact": // khung chat: tên anh Hiếu ở trên, hai nút gọi nằm cạnh tên
                    c.Fill(x, y, w, h, nenApp); c.Fill(x, y, w, 48, xanhLa); Tren(Pal.White); Tron(c, x + 15, y + 31, 11, Mau[1]); c.Text(F, "H", x + 15, y + 24, Pal.White, 1);
                    var tn = F.Wrap(Lang.T("Thằng Hiếu (Úc)"), 70); for (int i = 0; i < tn.Count; i++) c.Text(F, tn[i], x + 31, y + 25 - (tn.Count - 1) * 7 + i * 13, Pal.White); Nghe(c, x + w - 38, y + 26, Pal.White); MayQuay(c, x + w - 19, y + 27, Pal.White);
                    int cy = y + 60; cy = Tin(u, x, w, cy, Lang.T("Má ăn cơm chưa?"), false); cy = Tin(u, x, w, cy, Lang.T("Má ăn rồi con"), true); cy = Tin(u, x, w, cy, Lang.T("Bữa nào rảnh gọi má nghen"), true); Tin(u, x, w, cy, Lang.T("Dạ má"), false);
                    c.Fill(x, y + h - 26, w, 26, Pal.White); c.Fill(x, y + h - 26, w, 1, vach); PhimQuay(c, x + 8, y + h - 20, chuMo); c.Fill(x + 32, y + h - 21, w - 40, 16, vach); break;
                case "calling": // video tới rồi mà máy còn nằm trên bàn: bên kia chỉ thấy trần nhà
                    To(c, Mg.Hinh("bv-uc"), x, y, w, h); To(c, son, x, y + 50, w, h - 50); c.TextOutlined(F, Lang.T("Thằng Hiếu (Úc)"), mx, y + 16, Pal.White, 1); c.TextOutlined(F, Lang.T("Đã kết nối"), mx, y + 32, Pal.LeafLight, 1);
                    c.Fill(x + w - 50, y + h - 86, 44, 56, Pal.Outline); c.Fill(x + w - 49, y + h - 85, 42, 54, nenApp); c.Fill(x + w - 49, y + h - 60, 42, 1, vach); c.Fill(x + w - 30, y + h - 85, 1, 54, vach); Goi(c, x, y, w, h); break;
                case "zoom":
                    c.Fill(x, y, w, h, nenApp); for (int k = 0; k < 4; k++) { Tron(c, x + 26, y + 36 + k * 66, 24, Mau[k % Mau.Length]); c.Text(Art.F24, Lang.T("Hiếu Bán Xôi").Substring(0, k == 3 ? 2 : 3), x + 60, y + 22 + k * 66, Pal.Outline); c.Fill(x, y + 68 + k * 66, w, 2, vach); }
                    c.Fill(x, y + h - 22, w, 22, Pal.A(may, 190)); c.Text(F, Lang.T("(chữ phóng to x8)"), mx, y + h - 18, Pal.White, 1); break;
                case "video":
                    To(c, Mg.Hinh("bv-uc"), x, y, w, h); To(c, son, x, y + 50, w, h - 50); Mg.Loi(u, Lang.T("Má!"), mx + 30, y + 104, 100, x + 4, x + w - 4);
                    var ba = Art.Img("people/portraits/ba-tu-phone-cry"); c.Fill(x + w - 50, y + h - 86, 44, 56, Pal.Outline); for (int j = 0; j < 54; j++) for (int i = 0; i < 42; i++) { var p = ba.px[(ba.h - 1 - (j + 4)) * 0 + (j + 4) * ba.w + i + 16]; c.Fill(x + w - 49 + i, y + h - 85 + j, 1, 1, p.a == 255 ? p : MarketUi.Paper); }
                    Goi(c, x, y, w, h); break;
            }
        }

        static readonly Color32[] Mau = { new Color32(0xd9, 0x82, 0x2b, 255), new Color32(0x3d, 0x7b, 0xd9, 255), new Color32(0x8a, 0x5a, 0xd9, 255), new Color32(0x2a, 0x9a, 0xa8, 255), new Color32(0xd9, 0x4f, 0x7a, 255) };
        static void Tron(Canvas32 c, int x, int y, int r, Color32 k) { for (int j = -r; j <= r; j++) { int a = Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j + r * .6f)); c.Fill(x - a, y + j, a * 2 + 1, 1, k); } }
        // hình phóng 2 lần, đứng sát đáy khung, cắt trong khung
        static void To(Canvas32 c, Img im, int x, int y, int w, int h)
        {
            int x0 = x + w / 2 - im.w, y0 = y + h - im.h * 2; for (int j = 0; j < im.h * 2; j++) for (int i = 0; i < im.w * 2; i++) { int X = x0 + i, Y = y0 + j; if (X < x || X >= x + w || Y < y || Y >= y + h) continue; var p = im.px[(j >> 1) * im.w + (i >> 1)]; if (p.a == 255) c.Fill(X, Y, 1, 1, p); }
        }
        static void Goi(Canvas32 c, int x, int y, int w, int h) { Tron(c, x + w / 2, y + h - 18, 12, new Color32(0xd9, 0x40, 0x40, 255)); c.Fill(x + w / 2 - 7, y + h - 20, 15, 4, Pal.White); c.Fill(x + w / 2 - 7, y + h - 18, 4, 4, Pal.White); c.Fill(x + w / 2 + 4, y + h - 18, 4, 4, Pal.White); }
        static void Kinh(Canvas32 c, int x, int y, int k = 1) { c.Fill(x + 1, y, 5, 1, chuMo); c.Fill(x + 1, y + 6, 5, 1, chuMo); c.Fill(x, y + 1, 1, 5, chuMo); c.Fill(x + 6, y + 1, 1, 5, chuMo); c.Fill(x + 6, y + 6, 2, 2, chuMo); c.Fill(x + 7, y + 7, 2, 2, chuMo); }
        static void Nghe(Canvas32 c, int x, int y, Color32 k) { c.Fill(x, y, 4, 5, k); c.Fill(x + 1, y + 5, 3, 2, k); c.Fill(x + 2, y + 7, 4, 2, k); c.Fill(x + 4, y + 8, 4, 2, k); c.Fill(x + 7, y + 8, 5, 4, k); }
        static void MayQuay(Canvas32 c, int x, int y, Color32 k) { c.Fill(x, y + 1, 9, 8, k); c.Fill(x + 10, y + 4, 1, 2, k); c.Fill(x + 11, y + 3, 1, 4, k); c.Fill(x + 12, y + 2, 2, 6, k); }
        static void PhimQuay(Canvas32 c, int x, int y, Color32 k) { c.Fill(x, y + 5, 15, 9, k); Tron(c, x + 4, y + 2, 2, k); Tron(c, x + 11, y + 2, 2, k); c.Fill(x + 15, y + 7, 3, 5, k); }

        static int Tin(Ui u, int x, int w, int y, string s, bool minh)
        {
            var ls = u.F10.Wrap(s, w - 50); int k = 0; foreach (var q in ls) k = Mathf.Max(k, u.F10.Width(q)); k += 12; int h = ls.Count * 13 + 4, bx = minh ? x + w - k - 6 : x + 6; var m = minh ? new Color32(0xbf, 0xe8, 0xcf, 255) : Pal.White;
            u.c.Fill(bx + 1, y, k - 2, h, m); u.c.Fill(bx, y + 1, k, h - 2, m); for (int i = 0; i < ls.Count; i++) u.c.Text(u.F10, ls[i], bx + 6, y + 1 + i * 13, Pal.Outline); return y + h + 7;
        }

        static void App(Ui u, int x, int y, Color32 k, string ten, int hinh)
        {
            var c = u.c; var d = new Color32((byte)(k.r * 7 / 10), (byte)(k.g * 7 / 10), (byte)(k.b * 7 / 10), 255); var w = Pal.White; const int S = 36;
            for (int j = 0; j < S; j++) { int a = j == 0 || j == S - 1 ? 3 : j == 1 || j == S - 2 ? 1 : 0; c.Fill(x + a, y + j, S - 2 * a, 1, j >= S - 3 ? d : k); }
            switch (hinh)
            {
                case 0: c.Fill(x + 8, y + 12, 13, 12, w); c.Fill(x + 23, y + 16, 2, 4, w); c.Fill(x + 25, y + 14, 2, 8, w); c.Fill(x + 27, y + 12, 2, 12, w); break; // máy quay
                case 1: c.Fill(x + 7, y + 10, 10, 15, w); c.Fill(x + 19, y + 10, 10, 15, w); c.Fill(x + 17, y + 12, 2, 15, w); for (int j = 0; j < 4; j++) { c.Fill(x + 9, y + 13 + j * 3, 6, 1, k); c.Fill(x + 21, y + 13 + j * 3, 6, 1, k); } break; // cuốn sách mở
                case 2: for (int j = 0; j < 15; j++) c.Fill(x + 13, y + 10 + j, 1 + (j < 8 ? j : 14 - j) * 3 / 2, 1, w); break; // nút phát
                case 3: c.Fill(x, y + 3, S, 8, new Color32(0xd9, 0x40, 0x40, 255)); c.Text(u.F12, "12", x + S / 2, y + 13, Pal.Outline, 1); break; // tờ lịch
                case 4: c.Fill(x + 7, y + 12, 22, 14, w); c.Fill(x + 13, y + 9, 10, 3, w); Tron(c, x + 18, y + 19, 4, k); break; // máy chụp hình
                case 5: Nghe(c, x + 12, y + 11, w); break;
            }
            c.TextOutlined(u.F10, u.Fit(u.F10, ten, 62), x + S / 2, y + S + 2, Pal.White, 1);
        }
    }
}
