// Bản 2.1.1: phố ngó từ cửa kính tầng 25 nhà Chị Mai (Nha.cs). Hình thu nhỏ theo phối cảnh từ chính bản đồ khu Hẻm Rối, dựng bằng art/src/make_pho_cao.py
//   -> props/nha/pho-to.png (cảnh trọn màn hình), pho-nho.png (khung kính trong phòng), pho-xe.png (xe, xuồng bảy cỡ), pho.json (phối cảnh, mấy con đường).
// Trời, nắng chiều, đèn đêm đổi theo giờ; xe chạy đúng làn, tối thì một hàng đèn trắng, một hàng đèn đỏ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class PhoCao
    {
        public readonly int W, H; readonly int hz; readonly float s1, d0, yn, xc, K, song; readonly float[] doc, ngang, co; readonly Img hinh; Img nen; long sig = -1;
        static List<(sbyte x, sbyte y, Color32 c)>[] xe; static int soCo;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => xe = null;

        public PhoCao(string ten)
        {
            var all = (Dictionary<string, object>)MiniJson.Parse(Art.Text("Art/props/nha/pho")); var d = all[ten]; float F(string k) => (float)MiniJson.N(d, k); float[] L(object o, string k) { var l = MiniJson.L(o, k); var a = new float[l.Count]; for (int i = 0; i < a.Length; i++) a[i] = Convert.ToSingle(l[i]); return a; }
            W = (int)F("W"); H = (int)F("H"); hz = (int)F("hz"); s1 = F("s1"); d0 = F("d0"); yn = F("yn"); xc = F("xc"); doc = L(d, "doc"); ngang = L(d, "ngang"); co = L(all, "co"); song = (float)MiniJson.N(all, "song"); K = s1 * (H - hz + d0); hinh = Art.Img("props/nha/pho-" + ten);
            if (xe != null) return; const int O = 26; var sh = Art.Img("props/nha/pho-xe"); soCo = co.Length; int cot = sh.w / O, hang = sh.h / O; var a2 = new List<(sbyte, sbyte, Color32)>[cot * hang];
            for (int j = 0; j < hang; j++) for (int i = 0; i < cot; i++) { var l = a2[j * cot + i] = new List<(sbyte, sbyte, Color32)>(); for (int y = 0; y < O; y++) for (int x = 0; x < O; x++) { var p = sh.px[(j * O + y) * sh.w + i * O + x]; if (p.a > 0) l.Add(((sbyte)(x - O / 2), (sbyte)(y - O + 1), p)); } }
            xe = a2;
        }

        /// <summary>chỗ này của bản đồ nằm ở đâu trong hình. d: cách chân trời mấy hàng, s: một điểm hình bằng mấy điểm bản đồ</summary>
        void Cho(float X, float Y, out float x, out float d, out float s) { d = (H - hz + d0) * Mathf.Exp(-(yn - Y) / K) - d0; s = K / Mathf.Max(1, d + d0); x = W * .5f + (X - xc) / s; }
        internal static Color32 Nhan(Color32 c, float r, float g, float b) => new Color32((byte)Mathf.Min(255, c.r * r), (byte)Mathf.Min(255, c.g * g), (byte)Mathf.Min(255, c.b * b), 255);
        static float Toi(Game g) => Mathf.Clamp01(g.Dark() / .5f);
        float Mo(float d) => d < 0 ? .5f : .58f * Mathf.Exp(-d / (H * .13f));      // càng xa càng lẫn vô màu chân trời

        /// <summary>trời với phố, chưa có xe. Giờ hoặc mưa đổi mới tính lại</summary>
        public Img Nen(Game g)
        {
            float h = g.Hour % 24, rain = Mathf.Round(g.weather.rain * 6) / 6; long k = Mathf.RoundToInt(h * 20) * 16L + Mathf.RoundToInt(rain * 6); if (nen != null && k == sig) return nen; sig = k; nen = nen ?? new Img(W, H);
            RoofScene.SkyAt(h, out var top, out var low); float toi = Toi(g), chieu = Mathf.Clamp01(1 - Mathf.Abs(h - 17.5f) / 1.4f) * (1 - rain); var xam = Color32.Lerp(new Color32(138, 150, 166, 255), new Color32(40, 44, 66, 255), toi); top = Color32.Lerp(top, xam, rain * .8f); low = Color32.Lerp(low, xam, rain * .75f);
            for (int y = 0; y < H; y++)
            {
                var troi = Color32.Lerp(top, low, Mathf.Round(Mathf.Clamp01(y / (float)hz) * 10) / 10); float mo = Mathf.Clamp01(Mo(y - hz) * (1 - toi * .35f) + rain * .3f);
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; var a = hinh.px[i]; if (a.a == 0) { nen.px[i] = troi; continue; }
                    var c = Color32.Lerp(chieu > 0 ? Color32.Lerp(a, Nhan(a, 1.16f, .92f, .72f), chieu * .75f) : a, hinh.px[i + W * H], toi); nen.px[i] = Color32.Lerp(c, low, mo);
                }
            }
            return nen;
        }

        static int Bam(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= (h >> 13) & 0x7ffff; h *= 0x5bd1e995; h ^= (h >> 15) & 0x1ffff; return h & 0x7fffffff; } }

        /// <summary>xe cộ lúc t giây, chấm từng điểm qua put(x, y, màu)</summary>
        public void Xe(Game g, float t, Action<int, int, Color32> put)
        {
            float h = g.Hour % 24, gap = h >= 22 || h < 5 ? 900 : h >= 6.5f && h < 9 || h >= 16.5f && h < 19.5f ? 230 : 340, toi = Toi(g); bool den = g.Dark() > .12f || g.weather.rain > .5f; float y0 = yn - K * Mathf.Log((H - hz + d0) / (d0 + 1)); RoofScene.SkyAt(h, out _, out var low);
            void Ve(int hang, int huong, float X, float Y)
            {
                Cho(X, Y, out float x, out float d, out float s); if (d < 1 || x < -14 || x > W + 14) return; int k = 0; for (int i = 1; i < soCo; i++) if (Mathf.Abs(co[i] - s) < Mathf.Abs(co[k] - s)) k = i;
                var l = xe[hang * soCo * 4 + huong * soCo + k]; int px = Mathf.RoundToInt(x), py = hz + Mathf.RoundToInt(d), x0 = 99, x1 = -99; float mo = Mo(d); foreach (var q in l) { if (q.x < x0) x0 = q.x; if (q.x > x1) x1 = q.x; put(px + q.x, py + q.y, Color32.Lerp(toi > 0 ? Color32.Lerp(q.c, Nhan(q.c, .32f, .38f, .62f), toi) : q.c, low, mo)); }
                if (!den || hang == 10 && huong > 1) return; var trang = Color32.Lerp(new Color32(255, 246, 206, 255), low, mo * .5f); var do_ = Color32.Lerp(new Color32(255, 72, 58, 255), low, mo * .5f);
                if (hang == 10) { if (toi > .3f) put(px, py - 2, new Color32(255, 206, 120, 255)); return; }                                  // xuồng treo cái đèn
                if (huong > 1) { put(px + (huong == 2 ? x0 : x1), py - 1, trang); put(px + (huong == 2 ? x1 : x0), py - 1, do_); return; }
                var m = huong == 0 ? trang : do_; put(px + x0, py, m); if (x1 > x0 + 1) put(px + x1, py, m); if (huong == 0 && s < 9 && toi > .3f) { var v = Nhan(trang, .62f, .6f, .5f); put(px + x0, py + 1, v); put(px + x1, py + 1, v); }
            }
            // một làn: xe cách nhau không đều, chạy cùng tốc độ nên không đè lên nhau
            void Lan(int ma, float a, float b, float v, float cach, Action<int, float> ve) { float o = v * t; int i0 = Mathf.FloorToInt((a - o) / cach) - 1, i1 = Mathf.CeilToInt((b - o) / cach); for (int i = i0; i <= i1; i++) { int r = Bam(i, ma); float p = i * cach + o + r % 1000 / 1000f * cach * .55f; if (p >= a && p <= b) ve(r, p); } }
            int Loai(int r) { int k = r / 1000 % 40; return k < 24 ? 7 + k % 3 : k < 39 ? k % 6 : 6; }
            for (int r = 0; r < ngang.Length; r++) for (int l = 0; l < 2; l++)
            {
                float Y = ngang[r] + (l == 0 ? -8 : 24); if (Y > yn || Y < y0) continue; Cho(xc, Y, out _, out _, out float s); float nua = W * .5f * s + 80; int hu = l == 0 ? 2 : 3;
                Lan(r * 2 + l, xc - nua, xc + nua, (l == 0 ? -1 : 1) * (52 + r * 5 % 17), gap, (q, p) => Ve(Loai(q), hu, p, Y));
            }
            for (int r = 0; r < doc.Length; r++) for (int l = 0; l < 2; l++)
            {
                float X = doc[r] + (l == 0 ? -16 : 16); Cho(X, yn, out float xa, out _, out _); Cho(X, y0, out float xb, out _, out _); if (Mathf.Max(xa, xb) < 0 || Mathf.Min(xa, xb) > W) continue; int hu = l; // bên trái đường: chạy về phía mình; bên phải: chạy ra xa
                Lan(100 + r * 2 + l, y0, yn + 60, (l == 0 ? 1 : -1) * (50 + r * 7 % 19), gap, (q, p) => Ve(Loai(q), hu, X, p));
            }
            for (int l = 0; l < 2; l++) { float X = song + (l == 0 ? -34 : 30); int hu = l; Lan(900 + l, y0, yn + 60, l == 0 ? 9 : -8, 620, (q, p) => Ve(10, hu, X, p)); }
        }
    }

    /// <summary>đứng ngó xuống phố: cảnh trọn màn hình, không có gì để làm, ngó chán thì thôi</summary>
    public class NgamPho : INhaViec
    {
        readonly PhoCao pho = new PhoCao("to"); readonly List<(string ai, string cau)> l; readonly string dau; float t; bool end; public float TestT { set => t = value; }
        const float DAU = 1.6f, HIEN = 5.6f, NGHI = 3.2f;
        /// <param name="l">ai nói (rỗng: lời kể), câu gì; lần lượt hiện ra rồi thôi</param>
        public NgamPho(string dau, List<(string ai, string cau)> l) { this.dau = dau; this.l = l; }
        public string Verb => null; public bool Lock => true; public bool HideHost => false; public string VerbFor(string id) => null; public void Use(NhaScene s, string id) { } public int Shake(string id) => 0; public void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }
        public bool Press(NhaScene s) { if (t > .5f) end = true; return true; }
        public bool Tick(NhaScene s, float dt) { t += dt; if (Inp.Click && t > .8f) end = true; return !end; }
        public void Over(NhaScene s, Ui u)
        {
            var c = u.c; var g = s.G; var n = pho.Nen(g); c.Fill(0, 0, Ui.SW, Ui.SH, Pal.Outline); var buf = c.buf; // phủ kín trước cho chữ của lớp dưới khỏi lòi ra
            for (int y = 0; y < n.h; y++) for (int x = 0; x < n.w; x++) { int o = (y * 2) * Ui.SW + x * 2; buf[o] = buf[o + 1] = buf[o + Ui.SW] = buf[o + Ui.SW + 1] = n.px[y * n.w + x]; }
            pho.Xe(g, t, (x, y, m) => { if (x >= 0 && y >= 0 && x < n.w && y < n.h) c.Fill(x * 2, y * 2, 2, 2, m); }); if (g.weather.rain > .05f) Mua(c, g.weather.rain); Khung(c);
            float k = t - DAU; int i = Mathf.FloorToInt(k / (HIEN + NGHI)); if (k >= 0 && i < l.Count && k - i * (HIEN + NGHI) < HIEN) { var q = l[i]; if (q.ai == "") NhaScene.Board(u, c, dau, q.cau); else NhaScene.Bub(u, c, q.cau, 132, Ui.SH - 14); }
            c.TextOutlined(u.F10, Pad.On ? Lang.T("Chạm để thôi ngó") : Lang.T("Esc: thôi ngó"), Ui.SW - 22, 14, Pal.White, 2); if (t < .35f) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, (byte)((1 - t / .35f) * 255)));
        }
        // mưa tạt lên kính: giọt đọng đứng yên, vài giọt lăn xuống
        void Mua(Canvas32 c, float rain)
        {
            var r = new System.Random(11); int n = (int)(rain * 90); for (int i = 0; i < n; i++) { int x = r.Next(320) * 2, y = r.Next(180) * 2, dai = 2 + r.Next(3) * 2; float v = r.Next(4) == 0 ? 30 + r.Next(50) : 0; if (v > 0) { y = (int)((y + t * v) % 372) / 2 * 2 - 8; dai += 6; } c.Fill(x, y, 2, dai, Pal.A(Pal.White, 110)); c.Fill(x, y + dai, 2, 2, Pal.A(Pal.White, 190)); }
        }
        // khung kính: màu lấy từ vách kính LimeZu trong phòng
        static readonly Color32 V0 = new Color32(0x3a, 0x3a, 0x50, 255), V1 = new Color32(0x6c, 0x6e, 0x85, 255), V2 = new Color32(0x46, 0x46, 0x5e, 255), V3 = new Color32(0x8b, 0x8b, 0xab, 255);
        static void Khung(Canvas32 c)
        {
            foreach (int x in new[] { 212, 424 }) { c.Fill(x, 0, 2, Ui.SH, V2); c.Fill(x + 2, 0, 4, Ui.SH, V1); c.Fill(x + 6, 0, 2, Ui.SH, V2); }
            c.Fill(0, 0, 4, Ui.SH, V1); c.Fill(4, 0, 2, Ui.SH, V2); c.Fill(Ui.SW - 4, 0, 4, Ui.SH, V1); c.Fill(Ui.SW - 6, 0, 2, Ui.SH, V2); c.Fill(0, 0, Ui.SW, 2, V3); c.Fill(0, 2, Ui.SW, 4, V1); c.Fill(0, 6, Ui.SW, 2, V2); c.Fill(0, Ui.SH - 8, Ui.SW, 2, V2); c.Fill(0, Ui.SH - 6, Ui.SW, 4, V1); c.Fill(0, Ui.SH - 2, Ui.SW, 2, V0);
        }
    }
}
