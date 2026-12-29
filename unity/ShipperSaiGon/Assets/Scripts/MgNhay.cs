// Nhảy theo trend, hình mới: sân khấu gỗ trên bãi biển nhìn 3/4. DJ đứng sau bàn nhạc, bốn bạn nhảy phụ mỗi khúc một bài khác nhau, khán giả đứng ngoài rào, mũi tên là biển báo tuột xuống màn LED treo trong giàn thép.
// Luật chơi ở DanceTrend.cs: tốc độ rơi FALL, vạch HITY giữ nguyên, chỉ dời làn sang phải (LXM). Hình: make_mg_v22.py nhay().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class DanceTrend
    {
        const int LXM = 488, SX = 224, SY = 256, SAN0 = 48, SAN1 = 400; // giữa làn đầu; chỗ mình đứng; hai mép sân khấu
        readonly List<(int x, int y, int so)> queSang = new List<(int x, int y, int so)>(); float veT, xongT, noiT = -9, cuaT = -9; string noi; int veMv = -1, veCombo; byte[] toiDem; static Img[] nen;
        static readonly Color32[] MauLan = { new Color32(224, 74, 74, 255), new Color32(54, 178, 160, 255), new Color32(240, 200, 92, 255), new Color32(238, 140, 56, 255) };
        static readonly (string ai, int x, int y)[] Phu = { ("my", 104, 242), ("duy", 164, 230), ("thao", 284, 230), ("long", 344, 242) };
        static readonly string[] AiXem = { "coba", "man", "girl", "uncle", "thao", "phuc", "chimai", "rau", "my", "long", "duy" };

        // mỗi bài bốn nhịp: dáng (xem nhay() trong make_mg_v22.py), quay mặt (1 phải, -1 trái), bước ngang, nhún lên
        static readonly (int dang, int mat, int dx, int cao)[][] Bai =
        {
            new[] { (1, 1, 0, 0), (0, 1, 0, 0), (1, -1, 0, 0), (4, 1, 0, 0) },          // robot: khựng từng nhịp
            new[] { (2, 1, 0, 6), (4, 1, 0, 0), (2, -1, 0, 6), (3, 1, 0, 0) },          // trái tim cơ bắp
            new[] { (8, 1, 12, 2), (0, 1, 12, 0), (8, -1, -12, 2), (0, 1, -12, 0) },    // chiều mưa: lướt qua lướt lại
            new[] { (5, 1, 0, 8), (6, 1, 0, 0), (5, -1, 0, 8), (7, 1, 0, 0) },          // pháo giấy: xoay lưng, bật lên
            new[] { (4, 1, 0, 0), (4, 1, 0, 0), (3, 1, 0, 14), (3, -1, 0, 0) },         // bá khí: dồn xuống rồi bật
            new[] { (1, 9, 10, 0), (8, 9, 4, 3), (1, 9, 10, 0), (4, 1, 0, 0) },         // níu kéo: chìa tay về phía mình (mặt 9)
        };

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; veT += dt; if (finished) xongT += dt; bool on = t > LEAD && !finished, thang = finished && won, thua = finished && !won, dem = !Mg.BanNgay;
            int bt = Mathf.FloorToInt(t / STEP), k = bt - (int)(LEAD / STEP), mv = Mathf.Clamp(k, 0, BARS * 8 - 1) / 8; float ph = t / STEP - bt, nhip = finished ? veT * 2 % 1 : ph; int sung = thang ? 8 : thua ? 0 : combo;
            if (on && mv != veMv) { veMv = mv; cuaT = veT; } if (thang && xongT <= dt) cuaT = veT;

            // ---------- biển, sân khấu, màn sau lưng DJ ----------
            if (nen == null) nen = GhepNen();
            c.Nen2(nen[(int)(veT * 6) % 8], 0, 0, Mg.Toi); ManSau(u, on, k, mv, nhip);
            int dap = nhip < .25f && (on || thang) ? 2 : 0; TopView.Shadow(c, 80, 204, 30); TopView.Shadow(c, 368, 204, 30); Mg.Dan(c, "nt-loa", 80, 205 - dap); Mg.Dan(c, "nt-loa", 368, 205 - dap, true);
            TopView.Blit(c, Mg.Khung("props/mg/nt-dj", 48, (int)(veT * (on || thang ? 9 : 4)) % 12), SX, 204, 2);
            foreach (var x in new[] { 66, 382 }) { TopView.Shadow(c, x, 233, 12); Mg.Dan(c, "nt-may-khoi", x, 234); if (veT - cuaT < 1.8f) Suong(c, x, 262, veT - cuaT); }

            foreach (var x in new[] { 144, 304 }) Laze(c, x, 208, 0, 255, true);

            // ---------- người nhảy ----------
            for (int i = 0; i < Phu.Length; i++)
            {
                var p = Phu[i]; int q = finished ? (int)(veT * 2) & 3 : k & 3; var d = thang ? Bai[3][(q + i) & 3] : on ? Bai[mv % Bai.Length][q] : (dang: 0, mat: 1, dx: 0, cao: 0);
                int trong = p.x < SX ? 1 : -1, mat = d.mat == 9 ? trong : d.mat, dx = d.mat == 9 ? d.dx * trong : d.dx; if (thua) { d.dang = 1; mat = trong; } // nhìn mình cười
                Nhay(c, "props/mg/nt-mua-" + p.ai, d.dang, mat, p.x + dx, p.y, Mathf.RoundToInt(d.cao * Mathf.Sin(Mathf.Min(1, nhip * 1.6f) * Mathf.PI)));
            }
            VeMinh(c, on, thang, thua, k, nhip);
            KhanGia(c, bt, nhip, sung, thua);
            if (dem) TroiToi(c);
            foreach (var q in queSang) for (int lop = 0; lop < 2; lop++) for (int j = 0; j < 13; j++) { int x = q.x + (int)(Mathf.Sin(veT * 6 + q.so) * j * .7f) / 2 * 2, y = q.y - j * 2; if (lop == 0) c.Fill(x - 2, y - 2, 6, 6, Pal.Outline); else c.Fill(x, y, 2, 2, j < 4 ? Pal.MetalLight : MauLan[q.so % 4]); if (lop == 1 && j >= 4) c.Fill(x - 1, y, 1, 2, Pal.White); } // que sáng khán giả vẫy

            // ---------- đèn rọi, tia laze, giấy màu ----------
            for (int i = 0; i < 4; i++)
            {
                float lac = Mathf.Sin(veT * 1.7f + i * 1.3f) * (thua ? 10 : 46); int x0 = new[] { 134, 198, 249, 313 }[i], x1 = Mathf.RoundToInt(new[] { 118, 190, 262, 334 }[i] + lac); Den(c, x0, 88, x1, 246, MauLan[(i + Mathf.Max(0, bt)) % 4], dem ? 62 : 34);
            }
            if (sung >= 5) foreach (var x in new[] { 144, 304 }) Laze(c, x, 208, (int)(veT * 9) % 20, dem ? (byte)190 : (byte)120, false);
            if (sung >= 8) for (int i = 0; i < 46; i++)
            {
                float roi = (veT * (46 + i % 5 * 9) + i * 61) % 330; int x = (i * 97 + (int)(Mathf.Sin(veT * 3 + i) * 9)) % 430; bool nghieng = (int)(veT * 7 + i) % 2 == 0; c.Fill(x, (int)roi, nghieng ? 6 : 4, nghieng ? 4 : 6, MauLan[i % 4]);
            }

            Bieu(c, bt, sung, thang, thua); ManLan(u, on);
            LoiDJ(on, mv); if (noi != null) Mg.Loi(u, noi, 262, 135, 130, 256, 432);

            // ---------- bảng gỗ, lời nhắc ----------
            GridShop.Wood(c, 8, 3, 424, 25); string s = Lang.T("Nhảy theo trend"); c.TextOutlined(u.F12, s, 20, 7, Pal.White, 0); int m = 20 + u.F12.Width(s) + 18; float ti = score / (float)max;
            s = Lang.T("Điểm ").Trim(); int bx = m + u.F10.Width(s) + 7; Mg.Thanh(u, m, 8, s, 150, ti, ti >= .6f ? Pal.TealLight : Pal.OrangeLight); c.Fill(bx + 89, 8, 4, Ui.PILL_H + 6, Pal.Outline); c.Fill(bx + 90, 9, 2, Ui.PILL_H + 4, Pal.White); // vạch trắng: mức thắng
            if (combo >= 3 && !finished) c.TextOutlined(u.F12, "x" + combo, 420, 7, combo >= 8 ? Pal.WallYLight : Pal.White, 2);
            u.HintBar(finished ? won ? Lang.T("Nổ sân khấu!") : Lang.T("Lệch nhịp mà vui!") : Lang.T("Mũi tên hoặc WASD: bấm khi mũi tên rơi đúng vạch"), SH - 30);
            if (finished && Mg.TiepTuc(u, SH - 58)) onEnd(won);
        }

        static Img[] GhepNen() // khúc trên có sóng biển tám khung, khúc dưới đứng yên: ghép sẵn tám tấm
        {
            var g = Mg.Hinh("nt-nen"); var b = Mg.Hinh("nt-bien"); int cao = b.h / 8; var r = new Img[8];
            for (int f = 0; f < 8; f++) { r[f] = new Img(g.w, g.h); Array.Copy(g.px, r[f].px, g.px.Length); Array.Copy(b.px, f * cao * g.w, r[f].px, 0, cao * g.w); }
            return r;
        }

        static void Nhay(Canvas32 c, string bo, int dang, int mat, int x, int y, int cao) { TopView.Shadow(c, x, y, cao > 5 ? 9 : 11); TopView.Blit(c, Mg.Khung(bo, 16, dang), x, y - cao / 2 * 2, 2, mat < 0); }

        void VeMinh(Canvas32 c, bool on, bool thang, bool thua, int k, float nhip)
        {
            int x = SX, d = 0, mat = 1, cao = 0; float p = Mathf.Clamp01(pose / .25f);
            if (thang) { int q = (int)(veT * 2) & 3; d = q % 2 == 0 ? 2 : 3; mat = q < 2 ? 1 : -1; cao = (int)(12 * Mathf.Sin(nhip * Mathf.PI)); }
            else if (thua) d = xongT < 1 ? 4 : 0;
            else if (pose > 0) // động tác theo mũi tên vừa bấm
            {
                if (dir == TopView.LEFT || dir == TopView.RIGHT) { d = 1; mat = dir == TopView.LEFT ? -1 : 1; x += Mathf.RoundToInt(mat * 5 * p) * 2; } else if (dir == TopView.UP) { d = 2; mat = k % 2 == 0 ? 1 : -1; cao = (int)(16 * Mathf.Sin(p * Mathf.PI)); } else d = 4;
            }
            else if (on) { d = (k & 1) == 0 ? 6 : 7; cao = nhip < .5f ? 2 : 0; }
            TopView.Shadow(c, x, SY, cao > 5 ? 9 : 11); TopView.Blit(c, Art.Img("anim/shipper-nhay/f" + d), x, SY - cao / 2 * 2, 2, mat < 0);
        }

        // màn LED sau lưng DJ: tên bài đang nhảy, cột nhạc nhảy theo trống
        void ManSau(Ui u, bool on, int k, int mv, float nhip)
        {
            var c = u.c; const int x = 122, y = 91, w = 204, h = 56; var nen1 = new Color32(24, 22, 34, 255); var mau = MauLan[(mv + 1) % 4];
            c.Fill(x + 14, y + h, 6, 8, Pal.Outline); c.Fill(x + w - 20, y + h, 6, 8, Pal.Outline); c.Fill(x, y, w, h, Pal.Outline); c.Fill(x + 2, y + 2, w - 4, h - 4, new Color32(62, 60, 82, 255)); c.Fill(x + 4, y + 4, w - 8, h - 8, nen1);
            for (int i = 0; i < 24; i++)
            {
                float v = on || finished && won ? (1 - nhip * .7f) * (.35f + .65f * Mathf.Abs(Mathf.Sin(i * 1.9f + (k + (finished ? (int)(veT * 2) : 0)) * 2.3f))) : .12f; int o = Mathf.Max(1, Mathf.RoundToInt(v * 7));
                for (int j = 0; j < o; j++) c.Fill(x + 7 + i * 8, y + h - 8 - j * 4, 6, 2, Pal.A(j > 4 ? Pal.WallYLight : mau, 200));
            }
            string s = finished ? score + "/" + max : t < LEAD ? Mathf.CeilToInt((LEAD - t) / STEP).ToString() : Moves[mv % Moves.Length]; c.TextOutlined(u.F12, s, x + w / 2, y + 5, Pal.WallYLight);
        }

        void KhanGia(Canvas32 c, int bt, float nhip, int sung, bool thua)
        {
            queSang.Clear(); for (int i = 0; i < 8; i++) Mg.Dan(c, "nt-rao", 27 + i * 54, 308);
            for (int hang = 0; hang < 2; hang++) for (int i = 0; i < 12; i++)
            {
                int so = i * 7 + hang * 5, x = 18 + i * 36 + (hang == 1 ? 14 : 0) + so % 3 * 2, y = 328 + hang * 26; if (hang == 0 && (i == 5 || i == 10)) continue; // chừa một lỗ cho thấy sân khấu, một chỗ đặt máy quay
                bool vay = sung >= 8 || sung >= 5 && so % 3 != 0 || sung >= 3 && so % 3 == 1; int cao = vay && (bt + i + hang) % 2 == 0 ? (int)(6 * Mathf.Sin(nhip * Mathf.PI)) : 0;
                string bo = "props/mg/nt-mua-" + AiXem[(i * 4 + hang * 3) % AiXem.Length]; int lat = (bt + i) % 2 == 0 ? 1 : -1;
                if (hang == 0 && (i == 2 || i == 8)) TopView.Person(c, "ped-nonla", TopView.UP, 1, x, y - cao / 2 * 2); else Nhay(c, bo, thua && so % 4 == 1 ? 1 : vay ? 5 : 9, lat, x, y, cao);
                if (vay && so % 5 < 3) queSang.Add((x + 12, y - 30 - cao / 2 * 2, so));
            }
            TopView.Shadow(c, 386, 318, 12); Mg.Dan(c, "nt-may-quay", 386, 318); if ((int)(veT * 2) % 2 == 0) c.Fill(394, 276, 4, 4, Pal.RedLight); Nhay(c, "props/mg/nt-mua-man", 9, 1, 386, 330, 0); // người quay clip
        }

        void Bieu(Canvas32 c, int bt, int sung, bool thang, bool thua)
        {
            void B(string ten, int x, int y) => TopView.Blit(c, Mg.Khung("props/mg/emo-" + ten, 16, (int)(veT * 5) % 2), x, y, 2);
            if (thua) { B("mo-hoi", SX, SY - 50); B("nhac", 104, 192); B("tim", 344, 192); B("nhac", 132, 280); return; }
            if (thang) { B("lap-lanh", SX, SY - 54); B("tim", 60, 280); B("tim", 312, 280); return; }
            if (flash > 0 && judge != Lang.T("Chuẩn!") && judge != Lang.T("Được")) B("mo-hoi", SX, SY - 50);
            if (sung >= 3) { int q = bt / 3 % 4; B(q % 2 == 0 ? "tim" : "nhac", new[] { 60, 276, 132, 348 }[q], 280); }
        }

        // DJ khuấy động: có chuyện mới nói, mỗi câu hai giây
        void LoiDJ(bool on, int mv)
        {
            string s = finished ? xongT < .1f ? won ? Lang.T("Cho một tràng pháo tay!") : Lang.T("Nhảy vậy mới chất!") : null : !on ? veT < .1f ? Lang.T("Lên nhạc nè!") : null : combo >= 8 && veCombo < 8 ? Lang.T("Cháy quá trời!") : veCombo >= 5 && combo == 0 ? Lang.T("Bắt nhịp lại nha!") : null; veCombo = combo;
            if (s != null) { noi = s; noiT = veT; } else if (veT - noiT > (finished ? 3.5f : 1.8f)) noi = null;
        }

        // ---------- màn LED mũi tên ----------
        void ManLan(Ui u, bool on)
        {
            var c = u.c; TopView.Shadow(c, 454, 340, 16); TopView.Shadow(c, 630, 340, 16); Mg.Dan(c, "nt-man", 542, 344); int nhip = (int)(t / STEP);
            if (finished)
            {
                var ls = u.F12.Wrap(won ? Lang.T("Nổ sân khấu!") : Lang.T("Lệch nhịp mà vui!"), 128); int y = 104; foreach (var l in ls) { c.TextOutlined(u.F12, l, 540, y, won ? Pal.WallYLight : Pal.White); y += 17; }
                y += 12; for (int l = 0; l < 4; l++) Bien(c, l, won ? 0 : 1, LXM + l * LW, y + 8 + (won ? Mathf.RoundToInt(Mathf.Sin(veT * 6 + l) * 2) * 2 : 0));
                y += 34; c.TextOutlined(u.F12, Lang.T("Điểm ") + score + "/" + max, 540, y, Pal.White); c.TextOutlined(u.F10, Lang.T("liên hoàn ") + best, 540, y + 20, Pal.TealLight); return;
            }
            for (int l = 0; l < 4; l++) // làn sáng lên khi giữ phím, sáng nhẹ theo trống
            {
                bool giu = Inp.Held(Keys[l]); int x = LXM + l * LW; if (giu) for (int j = 0; j < 10; j++) c.Fill(x - 16, HITY - 14 - (j + 1) * 12, LW - 2, 12, Pal.A(MauLan[l], (byte)(70 - j * 7)));
                Bien(c, l, giu ? 0 : 1, x, HITY); bool trung = flash > .1f && DirOf[l] == dir && (judge == Lang.T("Chuẩn!") || judge == Lang.T("Được")); Khung(c, x, HITY, trung ? 16 + (int)((.25f - flash) * 30) : 14, trung ? Pal.White : on && nhip % 2 == 0 ? Pal.MetalLight : new Color32(92, 88, 116, 255));
            }
            foreach (var n in notes)
            {
                if (n.res > 0) continue; int y = HITY - Mathf.RoundToInt((n.at - t) * FALL); if (y < -14 || y > 334) continue;
                if (n.res < 0) for (int j = 1; j < 4; j++) c.Fill(LXM + n.lane * LW - 10 + j * 2, y - 12 - j * 6, 20 - j * 4, 4, Pal.A(MauLan[n.lane], (byte)(120 - j * 32))); // vệt sáng phía trên
                Bien(c, n.lane, n.res == 0 ? 2 : 0, LXM + n.lane * LW, y);
            }
            if (flash > 0) c.TextOutlined(u.F12, judge, 540, HITY + 17, judge == Lang.T("Chuẩn!") ? Pal.WallYLight : judge == Lang.T("Được") ? Pal.White : Pal.RedLight);
            else if (combo >= 3) c.TextOutlined(u.F12, "x" + combo, 540, HITY + 17, Pal.TealLight);
        }

        static readonly Img[] bien = new Img[12];
        static void Bien(Canvas32 c, int lan, int kieu, int x, int y) { int i = kieu * 4 + lan; var im = bien[i] ?? (bien[i] = Mg.Hinh("nt-mui").Sub(lan * 12, kieu * 12, 12, 12)); TopView.Blit(c, im, x, y + 12, 2); }
        static void Khung(Canvas32 c, int x, int y, int r, Color32 k) { c.Fill(x - r, y - r, r * 2, 2, k); c.Fill(x - r, y + r - 2, r * 2, 2, k); c.Fill(x - r, y - r + 2, 2, r * 2 - 4, k); c.Fill(x + r - 2, y - r + 2, 2, r * 2 - 4, k); }

        // ---------- đèn ----------
        static void Den(Canvas32 c, int x0, int y0, int x1, int y1, Color32 mau, int dam)
        {
            for (int y = y0; y < y1; y += 2) { float p = (y - y0) / (float)(y1 - y0); int w = 3 + (int)(p * 30), x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, p)), a = Mathf.Max(SAN0 - 20, x - w), b = Mathf.Min(SAN1 + 20, x + w); if (b > a) c.Fill(a, y, b - a, 2, Pal.A(mau, (byte)(dam * (1 - p * .55f)))); }
            for (int j = -10; j <= 10; j += 2) { int w = (int)(38 * Mathf.Sqrt(1 - j * j / 121f)), a = Mathf.Max(SAN0, x1 - w), b = Mathf.Min(SAN1, x1 + w); if (b > a) c.Fill(a, y1 + j, b - a, 2, Pal.A(mau, (byte)(dam + 26))); } // vũng sáng dưới sàn
        }

        static void Laze(Canvas32 c, int x, int y, int khung, byte dam, bool may) // may: chỉ vẽ cái máy, không thì chỉ vẽ tia
        {
            var im = Mg.Khung("props/mg/nt-laze", 128, khung); int x0 = x - im.w, y0 = y - im.h * 2;
            for (int j = 0, i = 0; j < im.h; j++) for (int q = 0; q < im.w; q++, i++) { var p = im.px[i]; if (p.a == 0 || x0 + q * 2 > 436 || j >= im.h - 11 != may) continue; if (!may) p.a = dam; c.Fill(x0 + q * 2, y0 + j * 2, 2, 2, p); }
        }

        void Suong(Canvas32 c, int x, int y, float tuoi)
        {
            var im = Mg.Khung("props/mg/nt-suong", 96, (int)(veT * 8) % 6); float v = Mathf.Min(1, tuoi * 4) * Mathf.Clamp01((1.8f - tuoi) * 1.4f); byte a = (byte)(84 * v); int x0 = x - im.w, y0 = y - im.h;
            for (int j = 0, i = 0; j < im.h; j++) for (int q = 0; q < im.w; q++, i++) if (im.px[i].a > 0 && x0 + q * 2 >= SAN0 && x0 + q * 2 < SAN1) c.Fill(x0 + q * 2, y0 + j, 2, 1, Pal.A(Pal.White, a)); // ép dẹt nằm sát sàn
        }

        // trời tối: khuôn tối tính sẵn một lần, sáng ở sân khấu với màn LED
        void TroiToi(Canvas32 c)
        {
            const int W = Ui.SW / 2, H = Ui.SH / 2;
            if (toiDem == null)
            {
                toiDem = new byte[W * H]; var den = new[] { (112, 104, 96), (70, 112, 60), (156, 112, 60), (272, 100, 80) };
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float s = 0; foreach (var (lx, ly, r) in den) { float q = 1 - ((x - lx) * (x - lx) + (y - ly) * (y - ly) * 1.6f) / (r * r); if (q > 0) s += q * q; } toiDem[y * W + x] = (byte)(158 * (1 - .8f * Mathf.Min(1, s))); }
            }
            var n = Pal.Night;
            for (int y = 0, i = 0; y < H * 2; y++) for (int x = 0, r = (y >> 1) * W; x < W * 2; x++, i++) { int A = toiDem[r + (x >> 1)], ia = 256 - A; var d = c.buf[i]; c.buf[i] = new Color32((byte)((n.r * A + d.r * ia) >> 8), (byte)((n.g * A + d.g * ia) >> 8), (byte)((n.b * A + d.b * ia) >> 8), 255); }
        }
    }
}
