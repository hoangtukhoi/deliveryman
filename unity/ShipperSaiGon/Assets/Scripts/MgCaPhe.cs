// Chụp lén ở quán cà phê, hình mới: cả quán nhìn 3/4, hai người ngồi quay lưng ở bàn khăn ca rô, mình ngồi bàn trước giả vờ coi thực đơn.
// Giơ máy thì điện thoại nằm ngang trượt lên, trong màn là hình phóng to đúng cảnh trong quán, mờ ô vuông rồi rõ dần. Luật chơi ở StealthPhoto.cs, nền: make_mg_v22.py ca_phe().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class StealthPhoto
    {
        const int TX = 300, GX2 = 344, BY = 268, MX = 84, MY2 = 306; // anh Tuấn, cô gái, chân ghế của hai người; chỗ mình ngồi
        const int DTX = 420, DTY = 206, DTW = 208, DTH = 116;       // điện thoại nằm ngang
        float veT, len, xongT; Img tam; bool chup; static readonly Color32 may = new Color32(0x14, 0x16, 0x1b, 255);

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW; veT += dt; if (finished) xongT += dt; bool gio = raised && !finished; len = Mathf.MoveTowards(len, gio ? 1 : 0, dt * 6);
            var troi = Mg.Troi(); c.Nen2(Mg.Hinh("cp-nen"), 0, 0, Mg.Toi); Mg.DanKinh(c, "cua-so", 320, 120, troi); Mg.DanKinh(c, "cua-so", 508, 120, troi);
            TopView.Person(c, "ped-my", TopView.DOWN, 1, 158, 152); Mg.Dan(c, "cp-quay", 144, 186);
            TopView.Sit(c, "ped-thao", TopView.RIGHT, 54, 242); TopView.Sit(c, "ped-long", TopView.LEFT, 146, 242);

            // hai người: bị lộ thì anh Tuấn đứng dậy đi tới bàn mình, hết giờ thì cả hai ra về
            bool lo = finished && !won && sus >= 100, ve = finished && !won && !lo; float di = Mathf.Max(0, xongT - .3f); int buoc = (int)(veT * 8) % 2 * 2;
            var ls = new List<(int y, Action v)>();
            if (ve)
            {
                int x = Mathf.RoundToInt(di * 90); ls.Add((BY + 2, () => TopView.Person(c, "ped-man", TopView.RIGHT, buoc, TX + x, BY + 2))); ls.Add((BY + 1, () => TopView.Person(c, "ped-girl", TopView.RIGHT, 2 - buoc, GX2 + x, BY + 1)));
            }
            else
            {
                string kieu = won ? "-idle-side/f" : st == S.Look ? "-idle-down/f" : st == S.Warn && !fake ? "-idle-side/f" : "-idle/f"; int f = (int)(veT * 6) % 6, dx = st == S.Warn && !fake && (int)(t * 14) % 2 == 0 ? 2 : 0;
                if (lo) { float k = Mathf.Clamp01(di * .7f); int x = Mathf.RoundToInt(Mathf.Lerp(TX, MX + 90, k)), y = Mathf.RoundToInt(Mathf.Lerp(BY, MY2 - 4, k)); ls.Add((y, () => TopView.Person(c, "ped-man", k < 1 ? TopView.LEFT : TopView.DOWN, k < 1 ? buoc : 1, x, y))); }
                else ls.Add((BY - 1, () => TopView.Blit(c, Art.Img("anim/ped-man" + kieu + f), TX + dx, BY - 12, 2)));
                ls.Add((BY - 1, () => TopView.Blit(c, Art.Img("anim/ped-girl" + (lo || won ? "-idle-side/f" : "-idle/f") + (f + 3) % 6), GX2, BY - 12, 2, lo || won))); // vừa quay qua nói chuyện với nhau thì mình bấm máy
            }
            ls.Add((BY, () => { TopView.Shadow(c, TX, BY - 1, 10); TopView.Shadow(c, GX2, BY - 1, 10); Mg.Dan(c, "cp-ghe", TX, BY); Mg.Dan(c, "cp-ghe", GX2, BY); }));
            // mình: cầm thực đơn che mặt, giơ máy, hoặc bỏ chạy
            if (lo) ls.Add((MY2, () => TopView.Person(c, "shipper", TopView.LEFT, buoc, MX - Mathf.RoundToInt(di * 130), MY2)));
            else ls.Add((MY2, () => TopView.Blit(c, Art.Img(gio || len > .5f ? "anim/shipper-dt/f" + (len < 1 ? 7 : (int)(veT * 6) % 6) : "anim/shipper-doc/f" + (int)(veT * 6) % 6), MX, MY2 - 6, 2)));
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.v();

            // hình trong máy lấy thẳng từ cảnh vừa vẽ
            if (!won && len > 0 || won && !chup) Lay(c, won ? 1 : focus < 15 ? 8 : focus < 32 ? 6 : focus < 50 ? 4 : focus < 68 ? 3 : focus < 85 ? 2 : 1); chup = won;
            int dy = BY - 74; if (!finished && st == S.Warn) TopView.Blit(c, Mg.Khung(fake ? "props/mg/emo-cham" : "props/mg/emo-hoi", 16, (int)(veT * 5) % 2), TX - 4, dy, 2);
            if (caughtT > 0 || lo) TopView.Blit(c, Mg.Khung("props/mg/emo-than", 16, (int)(veT * 5) % 2), lo ? MX - Mathf.RoundToInt(di * 130) : TX - 4, lo ? MY2 - 62 : dy, 2);

            int tut = Mathf.RoundToInt(len * 150); // thực đơn tụt xuống thì máy trượt lên
            if (len < 1 && !finished)
            {
                int x = 452, y = 196 + tut; GridShop.Wood(c, x, y, 176, 124); c.Fill(x + 9, y + 9, 158, 106, Pal.Outline); c.Fill(x + 10, y + 10, 156, 104, MarketUi.Paper); c.Text(u.F12, Lang.T("THỰC ĐƠN"), x + 88, y + 15, MarketUi.Dim, 1); c.Fill(x + 22, y + 34, 132, 1, MarketUi.Bar);
                Mon(u, x + 18, y + 42, Lang.T("Cà phê sữa đá"), "25k"); Mon(u, x + 18, y + 62, Lang.T("Bạc xỉu"), "29k"); Mon(u, x + 18, y + 82, Lang.T("Trà đá"), Lang.T("miễn phí"));
            }
            if (len > 0 && !finished)
            {
                int x = DTX, y = DTY + 150 - tut; Than(c, x, y); c.Blit(tam, x + 16, y + 10); bool net = focus > 85; var k = net ? Pal.WallYLight : Pal.White; int pad = Mathf.RoundToInt((100 - focus) / 100f * 14);
                Bracket(c, x + 29 - pad / 2, y + 17 - pad / 2, 62 + pad, 58 + pad, k); c.TextOutlined(u.F10, "x8", x + DTW - 22, y + 12, Pal.White, 2); Ui.Pill(c, x + 46, y + 92, 116, Ui.PILL_H, focus / 100f, Pal.TealLight);
            }
            Mg.Bang(u, Lang.T("Chụp lén ở quán cà phê"), Mg.Giay(LIMIT - t), t > LIMIT - 10);
            int m = Mg.Thanh(u, 20, 24, Lang.T("Lấy nét"), 150, focus / 100f, Pal.TealLight); Mg.Thanh(u, m + 40, 24, Lang.T("Nghi ngờ"), 150, sus / 100f, sus > 50 ? Pal.RedLight : Pal.OrangeLight);
            if (finished && won && tam != null) // tấm hình vừa chụp
            {
                float k = Mathf.Clamp01(xongT * 3); int w = tam.w + 16, h = tam.h + 30, x = SW / 2 - w / 2, y = Mathf.RoundToInt(Mathf.Lerp(Ui.SH, 76, 1 - (1 - k) * (1 - k)));
                c.Fill(x + 3, y + 3, w, h, Pal.A(Pal.Outline, 120)); c.Fill(x - 1, y - 1, w + 2, h + 2, Pal.Outline); c.Fill(x, y, w, h, Pal.White); c.Blit(tam, x + 8, y + 8);
            }
            u.HintBar(msg, Ui.SH - 30); if (shutter > 0) c.Fill(0, 0, SW, Ui.SH, Pal.A(Pal.White, (byte)(shutter / .5f * 230)));
            if (finished && Mg.TiepTuc(u, Ui.SH - 58)) onEnd(won);
        }

        static void Mon(Ui u, int x, int y, string ten, string gia) { u.c.Text(u.F10, ten, x, y, Pal.Outline); int a = x + u.F10.Width(ten) + 4, b = x + 140 - u.F10.Width(gia) - 4; for (int i = a; i < b; i += 4) u.c.Fill(i, y + 9, 2, 1, MarketUi.Bar); u.c.Text(u.F10, gia, x + 140, y, MarketUi.Dim, 2); }

        static void Than(Canvas32 c, int x, int y)
        {
            for (int j = 0; j < DTH; j++) { int a = j < 5 ? new[] { 5, 3, 2, 1, 1 }[j] : DTH - 1 - j < 5 ? new[] { 5, 3, 2, 1, 1 }[DTH - 1 - j] : 0; c.Fill(x + a, y + j, DTW - 2 * a, 1, Pal.Outline); if (j > 1 && j < DTH - 2) c.Fill(x + a + 2, y + j, DTW - 2 * a - 4, 1, may); }
            c.Fill(x + 6, y + DTH / 2 - 12, 3, 24, new Color32(0x4a, 0x50, 0x5e, 255)); c.Fill(x + DTW - 11, y + DTH / 2 - 4, 6, 8, new Color32(0x2f, 0x34, 0x40, 255));
        }

        // vùng 88x48 điểm quanh hai cái đầu, phóng 2 lần; k: cỡ ô vuông lúc chưa nét
        void Lay(Canvas32 c, int k)
        {
            const int W = 88, H = 48; if (tam == null) tam = new Img(W * 2, H * 2); int x0 = (TX + GX2) / 2 - W / 2, y0 = BY - 66, rung = k > 3 ? (int)(veT * 16) % 3 - 1 : 0;
            for (int j = 0; j < H * 2; j++) for (int i = 0; i < W * 2; i++) { int sx = x0 + i / 2 / k * k + k / 2 + rung, sy = y0 + j / 2 / k * k + k / 2; var p = c.buf[Mathf.Clamp(sy, 0, Ui.SH - 1) * Ui.SW + Mathf.Clamp(sx, 0, Ui.SW - 1)]; p.a = 255; tam.px[j * W * 2 + i] = p; }
        }
    }
}
