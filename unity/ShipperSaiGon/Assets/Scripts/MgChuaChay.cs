// Chữa cháy, hình mới: buổi diễn tập trước trạm cứu hỏa. Xe chữa cháy đậu bên trái, hai căn nhà mẫu có tám ô cháy, vòi kéo từ xe ra tận tay hai người, bà con đứng coi bên lề.
// Luật chơi ở FireHose.cs, không đụng tới. Chỗ cháy lan khói ám dần, dập xong vẫn còn đen. Thua thì cả đội chạy vô xịt thay. Hình: make_mg_v22.py chua_chay().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class FireHose
    {
        const int CHAN = 312, XE = 0;                               // chân hai người cầm vòi; giữa xe chữa cháy
        static int OX(int i) => 204 + i % COL * 112;                 // giữa ô cháy
        static int OY(int i) => i < COL ? 130 : 234;                 // bậu cửa
        static float DungX(int cot) => Mathf.Lerp(226, 536, cot / 3f); // chỗ đứng để xịt cột đó
        static readonly Color32 nuocVien = new Color32(0x2b, 0x6f, 0x96, 255), nuocGiua = new Color32(0x3f, 0xa3, 0xb8, 255), nuocSang = new Color32(0x9a, 0xec, 0xe6, 255), ongSang = new Color32(0xd8, 0xd4, 0xe4, 255), ongToi = new Color32(0xa3, 0x9c, 0xb8, 255);
        static readonly int[] Bay = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static readonly (int x, int y, string ai)[] Coi = { (588, 292, "ped-uncle"), (622, 288, "ped-coba"), (590, 322, "ped-nhoc"), (622, 318, "ped-my") };
        float veT, xongT, hx = -1; int huongDi; readonly float[] am = new float[COL * ROWS]; static List<int> coi;

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; veT += dt; if (finished) xongT += dt; bool thua = finished && !won, dem = !Mg.BanNgay; int nhip = (int)(veT * 9);
            float muon = DungX(sel % COL); if (hx < 0) hx = muon; huongDi = finished || Mathf.Abs(muon - hx) < 2 ? 0 : muon > hx ? 1 : -1; if (!finished) hx = Mathf.MoveTowards(hx, muon, dt * 420);
            float con = thua ? Mathf.Clamp01(1 - (xongT - 1.6f) * .3f) : 1; float Lua(int i) => fire[i] * con; // thua: đội vô xịt, lửa lụi dần (chỉ là hình)
            int to = 0; for (int i = 0; i < fire.Length; i++) { am[i] = Mathf.Max(am[i], Mathf.Min(1, fire[i] * 1.3f)); if (fire[i] >= .8f) to++; }

            // ---------- nền, khói ám trên tường ----------
            c.Nen2(Mg.Hinh("cc-nen"), 0, 0, Mg.Toi); for (int i = 0; i < fire.Length; i++) if (am[i] > 0) Am(c, i);

            // ---------- lửa, khói ----------
            for (int i = 0; i < fire.Length; i++)
            {
                float f = Lua(i); int x = OX(i), y = OY(i);
                if (f > .02f)
                {
                    Quang(c, x, y - 22, 30 + (int)(f * 26), f);
                    if (f > .5f) { TopView.Blit(c, Art.Img("anim/flame-s/f" + (nhip + i * 2 + 1) % 5), x - 22, y - 22, 2); TopView.Blit(c, Art.Img("anim/flame-s/f" + (nhip + i * 2 + 3) % 5), x + 24, y - 18, 2, true); }
                    if (f > .6f) TopView.Blit(c, Art.Img("anim/flame-l/f" + (nhip + i) % 5), x, y + 2, 2);
                    TopView.Blit(c, Art.Img("anim/flame-s/f" + (nhip + i * 2) % 5), x, y + 2, f > .3f ? 2 : 1);
                }
            }
            for (int i = 0; i < fire.Length; i++) // khói vẽ sau để trùm lên lửa ô trên
            {
                float f = Lua(i); int x = OX(i), y = OY(i); bool uot = spraying && i == sel && f > 0;
                if (f > .02f) for (int s = 0; s < 4; s++) { float p = (veT * .45f + s * .25f + i * .37f) % 1; Cum(c, x + (s % 2 * 2 - 1) * 9 + p * 16, y - 34 - p * 62, (4 + p * 9) * (.6f + f * .6f), uot ? Pal.White : Pal.Outline, (1 - p) * (uot ? 170 : 165)); }
                else if (steam[i] > -2.2f && am[i] > 0 && t > 0 && fire[i] <= 0) for (int s = 0; s < 3; s++) { float p = (veT * .5f + s * .33f) % 1; Cum(c, x - 12 + s * 12 + p * 8, y - 14 - p * 44, 4 + p * 6, Pal.White, (1 - p) * 150 * Mathf.Clamp01((steam[i] + 2.2f) / 2)); }
            }

            // ---------- xe chữa cháy, người, vòi: xếp theo chân ----------
            var ls = new List<(int y, Action ve)>(); int cx = Mathf.RoundToInt(hx);
            ls.Add((306, () => VeXe(c, dem)));
            ls.Add((290, () => { Linh(c, 156, 290, thua ? 3 : won ? 3 : 0, false, 0); }));               // đội trưởng đứng đầu xe
            ls.Add((322, () => Linh(c, 34, 324, 1, false, 3)));                                          // người coi máy bơm
            ls.Add((304, () => { TopView.Blit(c, Mg.Hinh("cc-non"), 164, 326, 2); TopView.Blit(c, Mg.Hinh("cc-non"), 564, 296, 2); }));
            foreach (var g in Coi) { var q = g; ls.Add((g.y, () => { int nhay = won ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(xongT * 7 + q.x)) * 8) : 0; TopView.Shadow(c, q.x, q.y, 11); TopView.Blit(c, Art.Img("anim/" + q.ai + "-idle-side/f" + Art.IdleF(6, q.x % 6)), q.x, q.y - nhay, 2, true); })); }
            int lui = thua ? Mathf.RoundToInt(Mathf.Clamp01(xongT * 1.2f) * 14) : 0;
            ls.Add((CHAN - 1, () => Voi(c, new Vector2(10, 294), new Vector2(16, 316), new Vector2(Mathf.Min(90, cx - 90), 326), new Vector2(cx - 46, 318), new Vector2(cx + 2, 326), new Vector2(cx + 17, 318), new Vector2(cx + 13, 298), new Vector2(cx + 13, 280))));
            ls.Add((CHAN, () =>
            {
                if (won) Linh(c, cx, CHAN, 3, false, 2); else { TopView.Shadow(c, cx, CHAN, 11); TopView.Blit(c, Art.Img("anim/firefighter/f" + nhip / 2 % 6), cx, CHAN, 2); }
                TopView.Blit(c, Mg.Hinh("cc-voi"), cx + 13, 284, 2);
                TopView.Person(c, "shipper", won ? TopView.DOWN : thua ? TopView.LEFT : TopView.UP, huongDi != 0 || thua && xongT < .8f ? nhip / 2 & 3 : 1, cx - 32 - lui, CHAN + 2);
            }));
            if (thua) for (int k = 0, m = 0; k < COL; k++) // cả đội chạy vô, mỗi người một cột
            {
                if (k == sel % COL) continue; float x = Mathf.Min(DungX(k), -30 - m * 36 + xongT * 330); m++; bool toi = x >= DungX(k); int X = Mathf.RoundToInt(x), so = k;
                ls.Add((CHAN + 1, () => { if (!toi) { Linh(c, X, CHAN + 1, 0, true, so); return; } Voi(c, new Vector2(X - 24, 336), new Vector2(X, 326), new Vector2(X + 17, 318), new Vector2(X + 13, 298), new Vector2(X + 13, 280)); TopView.Shadow(c, X, CHAN, 11); TopView.Blit(c, Art.Img("anim/firefighter/f" + (nhip / 2 + so) % 6), X, CHAN, 2); TopView.Blit(c, Mg.Hinh("cc-voi"), X + 13, 284, 2); }));
            }
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();

            // ---------- tia nước ----------
            if (spraying) Tia(c, cx + 13, 268, OX(sel), OY(sel) - 14, 0);
            if (thua && con > 0) for (int k = 0, m = 0; k < COL; k++)
            {
                bool minh = k == sel % COL; if (!minh) { if (-30 - m++ * 36 + xongT * 330 < DungX(k)) continue; } else if (xongT < .6f) continue;
                int tren = k, duoi = k + COL, o = fire[tren] <= 0 ? duoi : fire[duoi] <= 0 ? tren : (int)(xongT * .8f + k * .5f) % 2 == 0 ? tren : duoi; if (fire[o] > 0) Tia(c, Mathf.RoundToInt(minh ? hx : DungX(k)) + 13, 268, OX(o), OY(o) - 14, k);
            }
            if (dem) Dem(c, Lua);

            // ---------- khung nhắm, thanh lửa ----------
            for (int i = 0; i < fire.Length && !finished; i++) if (fire[i] > 0) Ui.Pill(c, OX(i) - 24, OY(i) + 5, 48, Ui.PILL_H, fire[i], fire[i] >= .8f ? Pal.RedLight : Pal.OrangeLight);
            if (!finished)
            {
                int o = (int)(veT * 4) % 2 * 2, X = OX(sel), Y = OY(sel) - 22;
                for (int k = 0; k < 4; k++) { int sx = k % 2 * 2 - 1, sy = k / 2 * 2 - 1, gx = X + sx * (42 + o), gy = Y + sy * (30 + o); Goc(c, gx, gy, sx, sy, 2, Pal.Outline); Goc(c, gx, gy, sx, sy, 0, Pal.WallYLight); }
            }

            // ---------- lời nói, cảm xúc ----------
            if (!finished && t < 3.2f) Mg.Loi(u, Lang.T("Xịt vô gốc lửa nha!"), 156, 236, 130, 6, 204); else if (won && xongT > .3f) Mg.Loi(u, Lang.T("Hay quá ta!"), 156, 236, 130, 6, 204);
            if (!finished && to >= 4) TopView.Blit(c, Mg.Khung("props/mg/emo-than", 16, nhip / 2 % 2), 604, 248, 2);
            if (won) { TopView.Blit(c, Mg.Khung("props/mg/emo-tim", 16, nhip / 3 % 2), 604, 240, 2); TopView.Blit(c, Mg.Khung("props/mg/emo-lap-lanh", 16, nhip / 3 % 2), cx - 32, CHAN - 54, 2); }
            if (thua || empty && !finished) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, nhip / 2 % 2), cx - 32 - lui, CHAN - 54, 2);

            // ---------- bảng gỗ ----------
            Mg.Bang(u, Lang.T("Diễn tập chữa cháy"), Mg.Giay(LIMIT - t), t > LIMIT - 10);
            int e = Mg.Thanh(u, 20, 24, Lang.T("Nước"), 190, water, empty ? Pal.RedLight : Pal.TealLight); c.TextOutlined(u.F10, Lang.T("Đám cháy lớn ") + to + "/6", e + 30, 24, to >= 4 ? Pal.WallYLight : Pal.White, 0);
            u.HintBar(!finished ? msg : won ? Lang.T("Dập xong hết lửa!") : Lang.T("Lửa lan quá rồi, đội vào thay!"), SH - 30); if (finished && Mg.TiepTuc(u, SH - 54)) onEnd(won);
        }

        static void Goc(Canvas32 c, int x, int y, int sx, int sy, int v, Color32 m) { c.Fill((sx > 0 ? x - 12 : x) - v / 2, y - (sy > 0 ? 2 : 0) - v / 2, 12 + v, 2 + v, m); c.Fill(x - (sx > 0 ? 2 : 0) - v / 2, (sy > 0 ? y - 12 : y) - v / 2, 2 + v, 12 + v, m); }

        // lính cứu hỏa: h 0 phải, 1 lên, 2 trái, 3 xuống
        void Linh(Canvas32 c, int x, int y, int h, bool chay, int pha) { TopView.Shadow(c, x, y, 11); TopView.Blit(c, Mg.Khung("props/mg/cc-linh", 16, h * 6 + (chay ? (int)(veT * 11) + pha : (int)(veT * 6) + pha) % 6, chay ? 1 : 0, 32), x, y, 2); }

        void VeXe(Canvas32 c, bool dem)
        {
            var im = Mg.Hinh("cc-xe"); TopView.Blit(c, im, XE, 306, 2); int x0 = XE - im.w, y0 = 306 - im.h * 2;
            if (coi == null) { coi = new List<int>(); for (int k = 0; k < im.w * 34; k++) { var p = im.px[k]; if (p.a > 0 && p.g > p.r + 50 && p.b > p.r + 70) coi.Add(k); } } // mấy cục đèn chớp trên nóc
            int pha = (int)(veT * 5) % 2; foreach (int k in coi) { int x = k % im.w; c.Fill(x0 + x * 2, y0 + k / im.w * 2, 2, 2, x / 12 % 2 == pha ? Pal.White : Pal.TealLight); }
        }

        // khói ám: hình tối dán lên tường, ô nào cháy lâu thì ám dày
        void Am(Canvas32 c, int i)
        {
            var im = Mg.Hinh("cc-den"); int x = OX(i) / 2, y = OY(i) / 2; float v = am[i];
            for (int Y = Mathf.Max(0, y - 44); Y < y + 6; Y++) for (int X = x - 28; X < x + 28; X++)
            {
                var p = im.px[Y * im.w + X]; if (p.a == 0) continue; float ex = (X - x) / 28f, ey = (Y - y + 16) / 26f, d = ex * ex + ey * ey;
                if (d < v * 1.3f - Bay[(Y & 3) * 4 + (X & 3)] / 40f) c.Fill(X * 2, Y * 2, 2, 2, p);
            }
        }

        // ánh lửa hắt lên tường
        void Quang(Canvas32 c, int x, int y, int r, float f)
        {
            float lay = .85f + .15f * Mathf.Sin(veT * 13 + x);
            for (int j = -r; j < r; j += 2) for (int i = -r; i < r; i += 2) { float d = 1 - Mathf.Sqrt(i * i + j * j) / r; if (d > 0) c.Fill(x + i, y + j, 2, 2, Pal.A(Pal.Orange, (byte)(Mathf.Min(1, d * 1.6f) * (70 + 80 * f) * lay))); }
        }

        // cụm khói tròn theo điểm to
        static void Cum(Canvas32 c, float x, float y, float r, Color32 m, float a)
        {
            if (a < 8) return; int R = Mathf.RoundToInt(r / 2), X = Mathf.RoundToInt(x / 2) * 2, Y = Mathf.RoundToInt(y / 2) * 2; var q = Pal.A(m, (byte)a);
            for (int j = -R; j <= R; j++) { int w = Mathf.RoundToInt(Mathf.Sqrt(R * R + .5f - j * j)); c.Fill(X - w * 2, Y + j * 2, w * 4 + 2, 2, q); }
        }

        // ống vòi: đường cong qua các điểm, viền tối, thân sáng như ống LimeZu
        static void Voi(Canvas32 c, params Vector2[] P)
        {
            for (int luot = 0; luot < 3; luot++) for (int k = 0; k < P.Length - 1; k++)
            {
                Vector2 a = P[Mathf.Max(0, k - 1)], b = P[k], d = P[k + 1], e = P[Mathf.Min(P.Length - 1, k + 2)]; int n = Mathf.Max(2, (int)((d - b).magnitude / 2));
                for (int i = 0; i <= n; i++)
                {
                    float s = i / (float)n; var q = .5f * (2 * b + (d - a) * s + (2 * a - 5 * b + 4 * d - e) * s * s + (3 * b - a - 3 * d + e) * s * s * s); int x = Mathf.RoundToInt(q.x / 2) * 2, y = Mathf.RoundToInt(q.y / 2) * 2;
                    if (luot == 0) c.Fill(x - 4, y - 4, 10, 10, Pal.Outline); else if (luot == 1) c.Fill(x - 2, y - 2, 6, 6, ongToi); else c.Fill(x - 2, y - 2, 4, 4, ongSang);
                }
            }
        }

        // tia nước vồng: viền đậm, lõi sáng chạy theo dòng, đụng tường thì tóe
        void Tia(Canvas32 c, float x0, float y0, float x1, float y1, int so)
        {
            int n = (int)(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / 2);
            for (int luot = 0; luot < 3; luot++) for (int i = 0; i <= n; i++)
            {
                float p = i / (float)n, vong = Mathf.Sin(p * Mathf.PI) * 18; int x = Mathf.RoundToInt((Mathf.Lerp(x0, x1, p) + Mathf.Sin(p * 9 - veT * 22) * 2 * p) / 2) * 2, y = Mathf.RoundToInt((Mathf.Lerp(y0, y1, p) - vong) / 2) * 2, r = p < .25f ? 2 : p < .7f ? 4 : 6;
                if (luot == 0) c.Fill(x - r, y - r, r * 2 + 2, r * 2 + 2, nuocVien); else if (luot == 1) c.Fill(x - r + 2, y - r + 2, r * 2 - 2, r * 2 - 2, nuocGiua); else if ((i - (int)(veT * 190)) % 16 > -9) c.Fill(x - (i / 16 % 2) * 2, y - 2, 2, 4, nuocSang);
            }
            TopView.Blit(c, Mg.Khung("props/mg/cc-toe", 46, ((int)(veT * 12) + so) % 4), (int)x1, (int)y1 + 24, 2);
            for (int k = 0; k < 9; k++) { float p = (veT * 1.8f + k * .137f) % 1, g = k * 2.4f; int x = (int)(x1 + Mathf.Cos(g) * 46 * p) & ~1, y = (int)(y1 + Mathf.Sin(g) * 16 * p + p * p * 50) & ~1; c.Fill(x, y, k % 3 == 0 ? 4 : 2, 4, k % 2 == 0 ? nuocSang : nuocGiua); }
        }

        // ---------- ban đêm: mỗi ô 2x2 một mức tối 0..8, chỗ nào có lửa thì sáng ----------
        static byte[] quang; static byte[][] bang; readonly byte[] toi = new byte[Ui.SW / 2 * (Ui.SH / 2)];
        static readonly (int x, int y, int r)[] Den = { (74, 126, 60), (186, 150, 50), (310, 110, 46), (300, 158, 40), (36, 168, 50) };
        void Dem(Canvas32 c, Func<int, float> lua)
        {
            int W = Ui.SW / 2, H = Ui.SH / 2;
            if (quang == null)
            {
                quang = new byte[W * H]; for (int y = 0, i = 0; y < H; y++) for (int x = 0; x < W; x++, i++) { float s = 0; foreach (var d in Den) { float ex = x - d.x, ey = (y - d.y) * 1.2f, q = 1 - Mathf.Sqrt(ex * ex + ey * ey) / d.r; if (q > 0) s += q; } quang[i] = (byte)Mathf.Clamp((1 - Mathf.Min(1, s)) * 8 + Bay[(y & 3) * 4 + (x & 3)] / 16f, 0, 8); }
                bang = new byte[27][]; var n = Pal.Night; for (int k = 0; k <= 8; k++) for (int m = 0; m < 3; m++) { int A = k * 17, v = m == 0 ? n.r : m == 1 ? n.g : n.b; var b = bang[k * 3 + m] = new byte[256]; for (int j = 0; j < 256; j++) b[j] = (byte)((j * (256 - A) + v * A) >> 8); }
            }
            Buffer.BlockCopy(quang, 0, toi, 0, toi.Length);
            for (int i = 0; i < fire.Length; i++)
            {
                float f = lua(i); if (f <= .02f) continue; int x0 = OX(i) / 2, y0 = OY(i) / 2 - 8, r = (int)(30 + f * 34 + Mathf.Sin(veT * 11 + i * 2) * 2);
                for (int y = Mathf.Max(0, y0 - r); y < Mathf.Min(H, y0 + r); y++) for (int x = Mathf.Max(0, x0 - r); x < Mathf.Min(W, x0 + r); x++) { int d = (x - x0) * (x - x0) + (y - y0) * (y - y0); if (d >= r * r) continue; int v = d * 9 / (r * r), o = y * W + x; if (toi[o] > v) toi[o] = (byte)v; }
            }
            var buf = c.buf; int w = Ui.SW;
            for (int y = 0; y < Ui.SH; y++) for (int x = 0, i = y * w, o = (y >> 1) * W; x < w; x += 2, o++)
            {
                int k = toi[o] * 3; if (k == 0) { i += 2; continue; } var r = bang[k]; var g = bang[k + 1]; var b = bang[k + 2]; var p = buf[i]; var q = new Color32(r[p.r], g[p.g], b[p.b], 255); buf[i++] = q; p = buf[i]; buf[i++] = new Color32(r[p.r], g[p.g], b[p.b], 255);
            }
        }
    }
}
