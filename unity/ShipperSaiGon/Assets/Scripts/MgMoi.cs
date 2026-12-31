// Hình mới của các trò chơi phụ (bản 2.1.1, chỉ bản giờ thật). Nền và đồ ghép sẵn từ LimeZu (art/src/make_mg_v22.py) ở Resources/Art/props/mg.
// Luật chơi, cách tính điểm vẫn nằm trong file cũ của từng trò, ở đây với các file Mg*.cs chỉ có phần vẽ. Bản thường vẫn vẽ như cũ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Mg
    {
        public static readonly Color32 Toi = new Color32(31, 26, 36, 255);
        static readonly Color32 kinh = new Color32(15, 20, 55, 255); // màu kính đêm trong hình LimeZu, đổi theo trời

        /// <summary>có hình mới và đang chạy bản giờ thật thì vẽ kiểu mới</summary>
        public static bool Co(string ten) => RealTime.On && Art.Has("props/mg/" + ten);
        public static Img Hinh(string ten) => Art.Img("props/mg/" + ten);
        public static void Dan(Canvas32 c, string ten, float x, float day, bool lat = false) => TopView.Blit(c, Hinh(ten), Mathf.RoundToInt(x), Mathf.RoundToInt(day), 2, lat);

        /// <summary>khung thứ i của một dải khung ngang, mỗi khung rộng rong điểm</summary>
        static readonly Dictionary<(string, int, int), Img> khung = new Dictionary<(string, int, int), Img>();
        public static Img Khung(string duong, int rong, int i, int hang = 0, int cao = 0)
        {
            if (khung.TryGetValue((duong, i, hang), out var k)) return k;
            var im = Art.Img(duong); return khung[(duong, i, hang)] = im.Sub(i * rong, hang * cao, rong, cao > 0 ? cao : im.h);
        }

        /// <summary>màu trời theo giờ trong game, để tô ô kính</summary>
        public static Color32 Troi()
        {
            var g = Game.I; if (g == null) return Pal.Glass;
            float h = g.Hour % 24;
            return h < 5.5f || h >= 19 ? Pal.Night : h < 7 || h >= 17.5f ? Pal.OrangeLight : g.weather.Raining ? new Color32(0x8a, 0xa4, 0xb8, 255) : Pal.Glass;
        }
        public static bool BanNgay { get { var g = Game.I; float h = g == null ? 12 : g.Hour % 24; return h >= 7 && h < 17.5f; } }

        /// <summary>dán hình có ô kính, kính đổi theo màu trời</summary>
        public static void DanKinh(Canvas32 c, string ten, float x, float day, Color32 troi)
        {
            var im = Hinh(ten); int x0 = Mathf.RoundToInt(x) - im.w, y0 = Mathf.RoundToInt(day) - im.h * 2;
            for (int j = 0, k = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++, k++)
                {
                    var p = im.px[k]; if (p.a == 0) continue;
                    if (p.r == kinh.r && p.g == kinh.g && p.b == kinh.b) p = troi;
                    c.Fill(x0 + i * 2, y0 + j * 2, 2, 2, p);
                }
        }

        /// <summary>khách đi dạo: từ x0 tới x1, đứng ngó một chút rồi quay lại. t: đồng hồ của trò</summary>
        public static void Dao(Canvas32 c, float t, string ai, int x0, int x1, int y, float toc, float lech)
        {
            float dai = Mathf.Abs(x1 - x0) / toc, k = (t + dai * .7f + lech) % (dai * 2 + 3); bool ve = k > dai + 3, dung = k > dai && !ve; float q = ve ? 1 - (k - dai - 3) / dai : Mathf.Min(1, k / dai);
            TopView.Person(c, ai, dung ? TopView.DOWN : x1 > x0 != ve ? TopView.RIGHT : TopView.LEFT, dung ? 1 : (int)(t * 6) % 4, Mathf.RoundToInt(Mathf.Lerp(x0, x1, q)), y);
        }

        /// <summary>vé hội chợ bay từng tờ từ tay cô giữ trò (x0, y0) qua xếp hàng trên đầu mình (x1, y1). t: giây từ lúc bắt đầu đưa</summary>
        public static void VeBay(Canvas32 c, int so, float t, float x0, float y0, float x1, float y1)
        {
            for (int i = 0; i < so; i++)
            {
                float k = Mathf.Clamp01((t - i * .16f) * 2.2f); if (k <= 0) continue;
                Dan(c, "hc-ve", Mathf.Lerp(x0, x1 + (i - (so - 1) / 2f) * 25, k), Mathf.Lerp(y0, y1, k) - Mathf.Sin(k * Mathf.PI) * 14);
            }
        }

        // ---------- ban đêm: mỗi ô 2x2 một mức tối 0..8 ----------
        static readonly int[] bay = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        /// <summary>bảng mức tối, chỗ gần đèn thì sáng. Toạ độ đèn tính theo nền 320x180</summary>
        public static byte[] Den(params (int x, int y, int r)[] den)
        {
            int W = Ui.SW / 2, H = Ui.SH / 2; var o = new byte[W * H];
            for (int y = 0, i = 0; y < H; y++) for (int x = 0; x < W; x++, i++) { float s = 0; foreach (var d in den) { float ex = x - d.x, ey = (y - d.y) * 1.2f, q = 1 - Mathf.Sqrt(ex * ex + ey * ey) / d.r; if (q > 0) s += q * 1.3f; } o[i] = (byte)Mathf.Clamp((1 - Mathf.Min(1, s)) * 8 + bay[(y & 3) * 4 + (x & 3)] / 16f, 0, 8); }
            return o;
        }
        /// <summary>phủ tối cả màn theo bảng của Den. muc 0..1: đậm nhạt. Gọi sau khi vẽ người với đồ, trước bảng gỗ</summary>
        public static void Dem(Canvas32 c, byte[] toi, float muc = 1)
        {
            var bang = new byte[27][]; var n = Pal.Night;
            for (int k = 0; k <= 8; k++) for (int m = 0; m < 3; m++) { int A = (int)(k * 17 * muc), v = m == 0 ? n.r : m == 1 ? n.g : n.b; var b = bang[k * 3 + m] = new byte[256]; for (int j = 0; j < 256; j++) b[j] = (byte)((j * (256 - A) + v * A) >> 8); }
            var buf = c.buf; int w = Ui.SW, W = w / 2;
            for (int y = 0; y < Ui.SH; y++) for (int x = 0, i = y * w, o = (y >> 1) * W; x < w; x += 2, o++)
            {
                int k = toi[o] * 3; if (k == 0) { i += 2; continue; } var r = bang[k]; var g = bang[k + 1]; var b = bang[k + 2]; var p = buf[i]; buf[i++] = new Color32(r[p.r], g[p.g], b[p.b], 255); p = buf[i]; buf[i++] = new Color32(r[p.r], g[p.g], b[p.b], 255);
            }
        }

        // ---------- bảng gỗ trên đầu, thanh đo, bảng kết quả ----------
        public static void Bang(Ui u, string ten, string phai = null, bool gap = false, int cao = 38)
        {
            var c = u.c; GridShop.Wood(c, 8, 4, Ui.SW - 16, cao);
            c.TextOutlined(u.F12, ten, 20, 8, Pal.White, 0);
            if (phai != null) c.TextOutlined(u.F12, phai, Ui.SW - 20, 8, gap ? Pal.RedLight : Pal.White, 2);
        }
        public static string Giay(float con) => Mathf.Max(0, Mathf.CeilToInt(con)) + "s";

        /// <summary>nhãn chữ rồi tới thanh đo dài w, v từ 0 tới 1. Trả về mép phải</summary>
        public static int Thanh(Ui u, int x, int y, string nhan, int w, float v, Color32 mau)
        {
            u.c.TextOutlined(u.F10, nhan, x, y, Pal.White, 0); x += u.F10.Width(nhan) + 7;
            Ui.Pill(u.c, x, y + 3, w, Ui.PILL_H, v, mau); return x + w;
        }

        /// <summary>nút Tiếp tục bằng gỗ ở đúng chỗ nút cũ. Trả về true khi vừa bấm</summary>
        public static bool TiepTuc(Ui u, int y)
        {
            var r = new RectInt(Ui.SW / 2 - 80, y, 160, 22); GridShop.WoodBtn(u.c, r, Inp.Over(r));
            u.c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), Ui.SW / 2, y + 4, Pal.White);
            return Inp.ClickIn(r);
        }

        /// <summary>bảng gỗ kết quả giữa màn: một dòng to, một dòng nhỏ, nút Tiếp tục. Trả về true khi vừa bấm</summary>
        public static bool KetQua(Ui u, string to, string nho)
        {
            int w = Mathf.Clamp(Mathf.Max(u.F12.Width(to), nho == null ? 0 : u.F10.Width(nho)) + 40, 240, Ui.SW - 40), y = 128;
            GridShop.Wood(u.c, Ui.SW / 2 - w / 2, y, w, 84);
            u.c.TextOutlined(u.F12, to, Ui.SW / 2, y + 12, Pal.White); if (nho != null) u.c.TextOutlined(u.F10, nho, Ui.SW / 2, y + 32, Pal.WallYLight);
            return TiepTuc(u, y + 54);
        }

        /// <summary>bong bóng thoại trắng, rộng tối đa rong điểm, đuôi chỉ xuống (x, y)</summary>
        public static void Loi(Ui u, string s, int x, int y, int rong, int lo = 6, int hi = Ui.SW - 6)
        {
            var c = u.c; var ls = u.F10.Wrap(s, rong); for (int k = rong - 10; k >= 110; k -= 10) { var n = u.F10.Wrap(s, k); if (n.Count > ls.Count) break; ls = n; } // chia dòng cho đều
            Bong(u, ls, x, y, 0, lo, hi);
        }

        /// <summary>bong bóng thoại đã chia dòng sẵn, rộng ít nhất be điểm (để chữ hiện dần mà khung khỏi giật)</summary>
        public static void Bong(Ui u, List<string> ls, int x, int y, int be = 0, int lo = 6, int hi = Ui.SW - 6)
        {
            var c = u.c; int w = be; foreach (var q in ls) w = Mathf.Max(w, u.F10.Width(q)); w += 16; int h = ls.Count * 13 + 6, bx = Mathf.Clamp(x - w / 2, lo, hi - w), by = y - h - 3, tx = Mathf.Clamp(x, bx + 6, bx + w - 7);
            c.Fill(bx + 1, by, w - 2, h, Pal.Outline); c.Fill(bx, by + 1, w, h - 2, Pal.Outline); c.Fill(bx + 1, by + 1, w - 2, h - 2, Pal.White);
            c.Fill(tx - 2, by + h - 1, 5, 2, Pal.Outline); c.Fill(tx - 1, by + h - 1, 3, 1, Pal.White); c.Fill(tx - 1, by + h + 1, 3, 1, Pal.Outline);
            for (int i = 0; i < ls.Count; i++) c.Text(u.F10, ls[i], bx + 8, by + 2 + i * 13, Pal.Outline);
        }

        /// <summary>lời nhắc nhảy nhảy trên đầu món cần bấm: chữ với mũi tên chỉ xuống</summary>
        public static void Nhac(Ui u, string chu, int x, int y, float t)
        {
            int nhun = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 5)) * -3);
            Ui.Arrow(u.c, x, y + nhun, false); u.c.TextOutlined(u.F12, chu, x, y + nhun - 16, Pal.WallYLight);
        }
    }
}
