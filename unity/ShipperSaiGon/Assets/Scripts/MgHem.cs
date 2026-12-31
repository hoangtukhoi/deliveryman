// Cắt đuôi trong hẻm, hình mới: hẻm nhìn 3/4 như trong phố, hai bên là nhà với sân trước có xe dựng, bàn ghế, hàng xóm ngồi coi. Hẻm rẽ lát gạch tàu đỏ như ở Hẻm Rối.
// Luật chơi ở ChaseEscape.cs. Hình: make_mg_v22.py hem(), mỗi đoạn dãy nhà cao đúng SEG; con chó: make_cho.py.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class ChaseEscape
    {
        const int DW = 114, LECH = 18; // bề ngang một đoạn nhà; chân đoạn thấp hơn tâm miệng hẻm bao nhiêu thì mép dưới miệng hẻm vừa khít
        float veT, reS = -1, vao, xongT; int doiHem; readonly Dictionary<int, int> moHem = new Dictionary<int, int>(); // đoạn có miệng hẻm: bên nào
        static readonly string[] Xom = { "ped-coba", "ped-uncle", "ped-thao", "ped-chunam", "ped-nhoc", "ped-my", "ped-sau", "ped-duy", "ped-be", "ped-nonla" };
        // chỗ đứng trong sân từng đoạn: cách mép đường, cách chân đoạn (điểm), 0 đứng, 1 ngồi quay phải, 2 ngồi quay trái, 3 ngồi quay ra
        static readonly (int d, int b, int kieu)[][] ChoTrai = { new[] { (58, 4, 0) }, new[] { (70, 9, 1), (46, 9, 2) }, new[] { (42, 13, 3) }, new[] { (52, 5, 0) }, new[] { (64, 5, 0) }, new[] { (46, 9, 1), (22, 9, 2) } };
        static readonly (int d, int b, int kieu)[][] ChoPhai = { new[] { (56, 5, 0) }, new[] { (84, 5, 0) }, new[] { (32, 9, 1), (56, 9, 2) }, new[] { (40, 5, 0) }, new[] { (50, 5, 0) }, new[] { (86, 13, 3) } };
        static string[] CauXom => _CauXom.V;
        static readonly Tr<string[]> _CauXom = new Tr<string[]>(() => new[] { Lang.T("Chạy gì dữ vậy trời!"), Lang.T("Coi chừng con nít!"), Lang.T("Ủa, chuyện gì vậy?") });

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; veT += dt; if (finished) xongT += dt; if (vao > 0) vao -= dt;
            bool dem = !Mg.BanNgay && Art.Has("props/mg/hem-dem-duong"); string bo = dem ? "hem-dem-" : "hem-"; bool re = turnT > 0; if (openActive) moHem[openK] = openSide;
            if (re) { if (reS < 0) { reS = scroll; moHem[openK] = openSide; } }                       // đang quẹo: đứng khung lại, xe chạy ngang vô miệng hẻm
            else if (reS >= 0) { reS = -1; vao = .5f; moHem.Clear(); doiHem += 5; }                    // qua hẻm mới: đổi nhà hai bên, sáng dần lên
            float sc = re ? reS : scroll;

            // ---------- mặt đường, hai dãy nhà từ xa tới gần, hàng xóm trong sân ----------
            c.Fill(0, 0, SW, SH, Mg.Toi); var duong = Mg.Hinh(bo + "duong"); for (int y = (int)(sc % SEG); y < SH + SEG; y += SEG) TopView.Blit(c, duong, CX, y, 2);
            var noi = new List<Action>(); int kTren = Mathf.FloorToInt((sc + LECH) / SEG) + 1;
            for (int k = kTren; ; k--)
            {
                int chan = Mathf.RoundToInt(sc) + LECH - k * SEG + SEG; if (chan - SEG - 48 > SH) break; if (chan < 0) continue;
                for (int ben = -1; ben <= 1; ben += 2)
                {
                    bool mo = moHem.TryGetValue(k, out int phia) && phia == ben; int h = Hash(k * (ben < 0 ? 7 : 13) + doiHem * 31 + 3), v = (((ben < 0 ? k : -k * 5 + 2) + doiHem) % 6 + 6) % 6; // sáu mẫu xoay vòng, không có hai nhà giống nhau nằm sát
                    TopView.Blit(c, Mg.Hinh(bo + (ben < 0 ? "t" : "p") + (mo ? "m" : v.ToString())), ben < 0 ? DW : SW - DW, chan, 2);
                    if (mo) { BienHem(u, chan, ben); continue; } if (dem) TopView.nhuom = ToiSan;
                    var cho = ben < 0 ? ChoTrai[v] : ChoPhai[v];
                    for (int i = 0; i < cho.Length; i++)
                    {
                        var p = cho[i]; int hp = Hash(h + i * 17 + 5); if (cho.Length == 1 && hp % 5 == 0) continue;
                        int x = ben < 0 ? (DW - p.d) * 2 : SW - DW * 2 + p.d * 2, y = chan - p.b * 2; string ai = Xom[(h / 7 + i * 3) % Xom.Length];
                        if (p.kieu == 0) TopView.Person(c, ai, ben < 0 ? TopView.RIGHT : TopView.LEFT, 1, x, y); else TopView.Sit(c, ai, p.kieu == 1 ? TopView.RIGHT : p.kieu == 2 ? TopView.LEFT : TopView.DOWN, x, y);
                        if (finished || re || y < PY - 40 || y > SH - 24) continue;
                        if (h % 3 == 0) { if (i > 0) continue; string cau = CauXom[h / 3 % CauXom.Length]; noi.Add(() => Mg.Loi(u, cau, x, y - 52, 150, 6, SW - 6)); }
                        else noi.Add(() => TopView.Blit(c, Mg.Khung(hp % 3 == 1 ? "props/mg/emo-hoi" : "props/mg/emo-than", 16, (int)(veT * 5) % 2), x, y - 50, 2));
                    }
                    TopView.nhuom = null;
                }
            }
            if (openActive && (int)(t * 4) % 4 != 3) Ui.ExitArrow(c, (int)LaneX(openSide < 0 ? 0 : 2) + openSide * 6, (int)openY, openSide < 0 ? 2 : 3, 2); // mũi tên dưới đường, ngay miệng hẻm

            // ---------- đồ dưới đường với mấy chiếc xe, món nào ở dưới thì vẽ sau ----------
            var ls = new List<(float y, Action ve)>(); if (!re) foreach (var o in obs) { var q = o; ls.Add((q.kind == 3 ? -999 : q.y, () => VeDo(c, q))); }
            float ty = PY + 30 + gap * 2.2f; bool bat = finished && !won; if (bat) { tuanX = Mathf.Lerp(tuanX, px < CX ? px + 40 : px - 40, dt * 6); ty = Mathf.Lerp(PY + 30, PY + 6, Mathf.Clamp01(xongT * 2)); }
            if (ty < SH + 40 && !won && !re) ls.Add((ty, () => Xe(c, "vehicles/moto/npc-5", 6, (int)tuanX, (int)ty)));
            int jx = stumble > 0 && !finished ? (int)(t * 30) % 2 == 0 ? 2 : -2 : 0, huong = re ? openSide < 0 ? 4 : 0 : Mathf.Abs(px - LaneX(lane)) < 5 || finished ? 6 : px > LaneX(lane) ? 5 : 7;
            ls.Add((PY, () =>
            {
                if (boosting && !finished) for (int i = 0; i < 3; i++) TopView.Blit(c, Mg.Khung("fx/fx-exhaust/sheet", 16, (i + (int)(veT * 12)) % 3), (int)px - 6 + i * 5, PY + 56 + i * 9, 2); // khói pô
                Xe(c, "anim/" + Upgrades.BikeArt + "-moto", huong, (int)px + jx, PY);
            }));
            ls.Sort((a, b) => a.y.CompareTo(b.y)); if (dem) TopView.nhuom = ToiDuong; foreach (var o in ls) o.ve(); TopView.nhuom = null; if (dem) Den(c, re, huong, ty < SH + 40 && !won && !re ? (int)ty : -1);
            foreach (var o in obs) if (o.kind == 3 && o.hit && veT - o.va < .45f) TopView.Blit(c, Mg.Khung("fx/fx-splash/sheet", 24, Mathf.Min(3, (int)((veT - o.va) * 9))), (int)px, PY + 50, 2);
            foreach (var o in noi) o();
            if (stumble > 0 && !finished) TopView.Blit(c, Mg.Khung("props/mg/emo-than", 16, (int)(veT * 6) % 2), (int)px, PY - 40, 2);
            if (finished && won) TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, (int)(veT * 3) % 2), (int)px, PY - 40, 2);
            if (bat || gap < 30 && !finished && !re) Mg.Loi(u, bat || (int)(t * 1.2f) % 2 == 0 ? Lang.T("Đứng lại!") : Lang.T("Mày chạy đâu!"), (int)tuanX + 18, (int)ty - 32, 150);
            else if (ty >= SH + 40 && !finished && !re) c.TextOutlined(u.F10, Lang.T("↓ SH còn cách ") + Mathf.RoundToInt(gap * .6f) + "m", CX, SH - 48, Pal.WallYLight);

            if (re) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(Mathf.Clamp01(1 - turnT / .6f) * 255))); else if (vao > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(Mathf.Clamp01(vao / .5f) * 255)));

            Mg.Bang(u, Lang.T("Cắt đuôi trong hẻm"), Lang.T("Hẻm ") + turns + "/" + NEED);
            int m = Mg.Thanh(u, 20, 24, Lang.T("Khoảng cách"), 150, gap / 100f, gap < 25 ? Pal.RedLight : Pal.TealLight); Mg.Thanh(u, m + 40, 24, Lang.T("Ga"), 150, gas / 100f, Pal.OrangeLight);
            u.HintBar(msg, SH - 30); if (finished && Mg.TiepTuc(u, SH - 58)) onEnd(won);
        }

        // tấm biển số hẻm gắn trên vách nhà, sát miệng hẻm
        void BienHem(Ui u, int chan, int ben)
        {
            var c = u.c; string s = Lang.T("HẺM ") + (42 + (turnT > 0 ? turns - 1 : turns) * 17); int w = u.F10.Width(s) + 12, x = ben < 0 ? RL - 34 - w : RR + 34, y = chan - 122;
            c.Fill(x, y - 1, w, 20, Pal.Outline); c.Fill(x - 1, y, w + 2, 18, Pal.Outline); c.Fill(x, y, w, 18, Pal.White); c.Fill(x + 1, y + 1, w - 2, 16, new Color32(0x2b, 0x5f, 0xa8, 255)); c.Text(u.F10, s, x + w / 2, y + 1, Pal.White, 1);
        }

        // xe trong dải 8 hướng 56x48: tâm hình nằm đúng (x, y)
        static void Xe(Canvas32 c, string dai, int huong, int x, int y)
        {
            var im = Art.Img(dai); if (TopView.nhuom != null) im = TopView.nhuom(im); int cy = huong == 6 ? 24 : huong == 2 ? 22 : 23; TopView.Shadow(c, x, y + (huong == 0 || huong == 4 ? 24 : 32), huong == 0 || huong == 4 ? 28 : 12);
            for (int j = 0; j < 48; j++) for (int i = 0; i < 56; i++) { var p = im.px[j * im.w + huong * 56 + i]; if (p.a > 0) c.Fill(x + (i - 28) * 2, y + (j - cy) * 2, 2, 2, p); }
        }

        void VeDo(Canvas32 c, Ob o)
        {
            if (o.hit && o.va < 0) o.va = veT; int x = (int)o.x, y = (int)o.y; float ht = o.hit ? veT - o.va : 9; int rung = ht < .4f ? (int)(veT * 26) % 2 * 4 - 2 : 0; o.so = o.so < 0 ? Hash((int)(veT * 977)) % 97 : o.so;
            switch (o.kind)
            {
                case 0: case 1: TopView.Shadow(c, x, y + 26, 18); TopView.Blit(c, Art.Img(o.kind == 0 ? "props/cart-banhmi" : "props/cart-mia"), x + rung, y + 28, 2); break;
                case 2: // chồng ghế nhựa: tông thì văng ra ba phía
                    var g = Art.Img("props/ghe-dau"); if (!o.hit) TopView.Shadow(c, x, y + 11, 13);
                    for (int i = 0; i < 4; i++) { float k = o.hit ? Mathf.Clamp01(ht * 3) : 0, a = i * 1.7f + 4; TopView.Blit(c, g, x + Mathf.RoundToInt(Mathf.Cos(a) * 34 * k), y + 12 - Mathf.RoundToInt((1 - k) * i * 8 + Mathf.Sin(k * Mathf.PI) * 24 - Mathf.Sin(a) * 18 * k), 2); }
                    break;
                case 3: var nuoc = Mg.Khung("tiles/decals-road21", 16, 2); TopView.Blit(c, nuoc, x - 7, y + 18, 2); TopView.Blit(c, nuoc, x + 9, y + 24, 2, true); break;
                case 4: TopView.Shadow(c, x, y + 10, 16); TopView.Blit(c, Art.Img("anim/cho/f" + (int)(o.anim * 9) % 2), x, y + 14, 2, o.vx < 0); break;
                case 5: Xe(c, "vehicles/moto/npc-" + new[] { 1, 2, 3, 4, 6, 7, 8 }[o.so % 7], 2, x + rung, y); break;
                case 6: Xe(c, "vehicles/moto/thief", 6, x, y); break;
            }
        }

        // ---------- ban đêm: nhà với mặt đường có sẵn hình đêm (hem-dem-*), người với xe tô tối một lần rồi nhớ, mỗi khung chỉ còn vẽ mấy vệt đèn pha ----------
        static readonly Dictionary<(Img, int), Img> toi = new Dictionary<(Img, int), Img>();
        static Img ToiSan(Img im) => Nhuom(im, 0, 200, 184, 196);     // trong sân: có đèn hiên
        static Img ToiDuong(Img im) => Nhuom(im, 1, 150, 150, 190);   // dưới đường
        static Img Nhuom(Img im, int muc, int r, int g, int b)
        {
            if (toi.TryGetValue((im, muc), out var o)) return o;
            o = new Img(im.w, im.h); for (int i = 0; i < im.px.Length; i++) { var p = im.px[i]; o.px[i] = new Color32((byte)(p.r * r >> 8), (byte)(p.g * g >> 8), (byte)(p.b * b >> 8), p.a); }
            return toi[(im, muc)] = o;
        }

        // đèn pha: xe mình, xe đuổi theo sau, xe ngược chiều với đồng bọn
        void Den(Canvas32 c, bool re, int huong, int ty)
        {
            if (re) Pha(c, (int)px + (huong == 4 ? -34 : 34), PY + 4, huong == 4 ? -1 : 1, 0, 170); else Pha(c, (int)px, PY - 44, 0, -1, 160);
            if (ty > 0) Pha(c, (int)tuanX, ty - 44, 0, -1, 110); if (!re) foreach (var o in obs) if (o.kind == 5 && !o.hit) Pha(c, (int)o.x, (int)o.y + 34, 0, 1, 110); else if (o.kind == 6) Pha(c, (int)o.x, (int)o.y - 44, 0, -1, 90);
        }

        // vệt sáng loe ra từ (x, y) theo hướng (dx, dy), dài len
        static void Pha(Canvas32 c, int x, int y, int dx, int dy, int len)
        {
            for (int d = 0; d < len; d += 2)
            {
                int nua = 9 + d * 5 / 16; float k = 1 - d / (float)len; k *= Mathf.Min(1, d / 12f + .3f);
                for (int e = -nua; e < nua; e += 2)
                {
                    float q = e / (float)nua, m = k * (1 - q * q); int X = x + (dx != 0 ? dx * d : e), Y = y + (dy != 0 ? dy * d : e); if (X < 0 || Y < 0 || X + 1 >= Ui.SW || Y + 1 >= Ui.SH) continue;
                    int nhan = 256 + (int)(m * 150), r = (int)(m * 92), g = (int)(m * 72), b = (int)(m * 18);
                    for (int j = 0; j < 4; j++) { int i = (Y + (j >> 1)) * Ui.SW + X + (j & 1); var p = c.buf[i]; c.buf[i] = new Color32((byte)Mathf.Min(255, (p.r * nhan >> 8) + r), (byte)Mathf.Min(255, (p.g * nhan >> 8) + g), (byte)Mathf.Min(255, (p.b * nhan >> 8) + b), 255); }
                }
            }
        }
    }
}
