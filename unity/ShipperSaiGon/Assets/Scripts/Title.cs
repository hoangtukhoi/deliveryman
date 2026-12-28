// Màn hình đầu tiên: chỉ có tên game và một nút tròn hình tam giác. Bấm nút (click, Enter, Space) thì vào menu chính (TitleMenu).
// Chữ và nút nướng một lần thành ảnh pixel, mỗi khung chỉ dán ra.
using UnityEngine;

namespace Shipper
{
    public class TitleScreen : IMinigame
    {
        const int R = 46, CX = Ui.SW / 2, CY = 236; // bán kính và tâm nút
        readonly Game g;
        readonly Img name, btn, btnHot;
        int frames;
        float t;

        public TitleScreen(Game g)
        {
            this.g = g;
            name = Logo(Lang.T("ANH SHIPPER"), Ui.SW - 60, 6);
            btn = Button(false); btnHot = Button(true);
        }

        public void Key(int n) { if (frames >= 2 && n < 0) Go(); }

        void Go()
        {
            Sfx.Play("select");
            g.ui.minigame = new TitleMenu(g);
        }

        static bool Hover { get { var m = Inp.Mouse2; int x = m.x - CX, y = m.y - CY; return x * x + y * y <= R * R; } }

        public void Draw(Ui u, float dt)
        {
            frames++; t += dt;
            bool hot = Hover;
            if (frames >= 2 && hot && Inp.Click) { Go(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, 130));
            int bob = Mathf.RoundToInt(Mathf.Sin(t * 2) * 2);
            c.Blit(name, (Ui.SW - name.w) / 2, 104 - name.h / 2 + bob);
            c.Blit(hot ? btnHot : btn, CX - btn.w / 2, CY - btn.h / 2 + (hot ? 1 : 0));
        }

        // tên game: chữ pixel phóng to nhất có thể, nửa trên vàng nhạt, nửa dưới vàng đậm, viền tối dày, bóng đổ
        public static Img Logo(string s, int maxW, int maxSc)
        {
            var f = Art.Logo;
            int sc = maxSc;
            while (sc > 2 && f.Width(s) * sc > maxW) sc--;
            int b = Mathf.Max(2, sc / 2), w = f.Width(s) * sc + b * 2, h = f.lh * sc + b * 3;
            var im = new Img(w, h);
            for (int pass = 0; pass < 2; pass++)
            {
                int x = b;
                foreach (var ch in s)
                {
                    var gl = f.Glyph(ch);
                    for (int j = 0; j < f.lh; j++)
                        for (int i = 0; i < f.cw; i++)
                        {
                            if (f.atlas.px[(gl.y + j) * f.atlas.w + gl.x + i].a == 0) continue;
                            if (pass == 0) Rect(im, x + i * sc - b, b + j * sc - b, sc + b * 2, sc + b * 3, Pal.Outline);
                            else for (int k = 0; k < sc; k++)
                                Rect(im, x + i * sc, b + j * sc + k, sc, 1, j * 2 + (k * 2 >= sc ? 1 : 0) > f.lh + f.top ? Pal.WallY : Pal.WallYLight);
                        }
                    x += gl.z * sc;
                }
            }
            return im;
        }

        static void Rect(Img im, int x, int y, int w, int h, Color32 c)
        {
            for (int j = Mathf.Max(0, y); j < Mathf.Min(im.h, y + h); j++)
                for (int i = Mathf.Max(0, x); i < Mathf.Min(im.w, x + w); i++) im.px[j * im.w + i] = c;
        }

        // vành gỗ nâu, mặt kính xanh nhạt có vệt bóng, tam giác xanh đậm ở giữa
        static Img Button(bool hot)
        {
            int S = R * 2 + 5, m = S / 2;
            var im = new Img(S, S + 3);
            Color32 wood = new Color32(0x7a, 0x48, 0x2c, 255), woodHi = new Color32(0xa3, 0x68, 0x40, 255), woodLo = new Color32(0x55, 0x30, 0x20, 255),
                face = hot ? new Color32(0xc6, 0xf0, 0xf6, 255) : new Color32(0xaa, 0xe2, 0xee, 255), faceLo = new Color32(0x7c, 0xc4, 0xd6, 255), tri = new Color32(0x12, 0x3a, 0x56, 255);
            for (int y = 0; y < S + 3; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x - m, dy = y - m, d = Mathf.Sqrt(dx * dx + dy * dy), d2 = Mathf.Sqrt(dx * dx + (dy - 3) * (dy - 3));
                    Color32 c;
                    if (d > R) { if (d2 > R) continue; c = Pal.Outline; }        // đáy dày
                    else if (d > R - 2) c = Pal.Outline;
                    else if (d > R - 10) c = d > R - 4 && dy < 0 ? woodHi : d < R - 8 ? woodLo : dy > R * .55f ? woodLo : wood;
                    else if (d > R - 12) c = Pal.Outline;
                    else c = d > R - 15 && dy > 8 ? faceLo : face;
                    // vệt bóng trên-trái: cung mảnh
                    if (d < R - 15 && d > R - 20 && dx < -8 && dy < -8) c = Pal.White;
                    // tam giác: cạnh đứng bên trái, đỉnh bên phải, dịch phải 3 px cho cân mắt
                    float tx = dx + 11;
                    if (tx >= 0 && tx <= 29 && Mathf.Abs(dy) <= 17 - tx * 17 / 30f && !(tx < 1 && Mathf.Abs(dy) > 16)) c = tri;
                    im.px[y * S + x] = c;
                }
            return im;
        }
    }
}
