// Hình dùng chung cho minigame nhìn từ trên xuống: cùng kiểu với bản đồ thành phố.
// Người và gà luôn đứng thẳng, mỗi hướng đi có bộ ảnh riêng (không xoay ảnh, xoay thì trông như nằm bò).
// Nền: gạch, hẻm, đường từ tiles-road và nhà từ buildings, phóng 2 lần cho bằng người.
using UnityEngine;

namespace Shipper
{
    public static class TopView
    {
        public const int UP = 0, DOWN = 1, RIGHT = 2, LEFT = 3;

        public static int Dir(float dx, float dy) => Mathf.Abs(dx) >= Mathf.Abs(dy) ? (dx >= 0 ? RIGHT : LEFT) : dy < 0 ? UP : DOWN;

        // kind: "ped-man"... hoặc "shipper". fr: 0-3 bước đi, 1 là đứng yên.
        internal static Img Frame(string kind, int dir, int fr)
        {
            string back = kind == "shipper" ? "anim/shipper-walk-cycle/f" : "anim/" + kind + "-walk/f";
            string set = dir == UP ? back : "anim/" + kind + (dir == DOWN ? "-walk-down/f" : "-walk-side/f");
            string p = set + fr;
            if (fr == 1) // đứng yên: chạy 6 khung thở nhún (anim/<kind>-idle..., cùng khung với bộ đi)
            {
                string ip = set.Replace("-walk", "-idle") + Art.IdleF(6, idlePhase);
                if (Art.Has(ip)) return Art.Img(ip);
            }
            if (Art.Has(p)) return Art.Img(p);
            p = back + fr;
            return Art.Img(Art.Has(p) ? p : "people/" + kind);
        }

        // (x, feet): giữa hai chân. Phóng 2 lần.
        static float idlePhase;

        public static void Person(Canvas32 c, string kind, int dir, int fr, int x, int feet, int s = 2)
        {
            idlePhase = (x * 7 + feet * 3) % 6;
            Shadow(c, x, feet, 11 * s / 2);
            Blit(c, Frame(kind, dir, fr), x, feet, s, dir == LEFT);
        }

        /// <summary>ngồi, có chân (hình: art/src/make_dang_v22.py): nhìn ngang thì chân duỗi ra trước, nhìn thẳng thì chân thòng xuống trước ghế. (x, feet): chỗ gót chân chạm đất</summary>
        public static void Sit(Canvas32 c, string kind, int dir, int x, int feet, int s = 2)
        {
            idlePhase = (x * 7 + feet * 3) % 6; string p = "anim/" + kind + (dir == DOWN ? "-sit-down/f" : "-sit-side/f") + Art.IdleF(6, idlePhase);
            Blit(c, dir != UP && Art.Has(p) ? Art.Img(p) : Frame(kind, dir, 1), x, feet, s, dir == LEFT);
        }

        /// <summary>mình nằm ngửa, đầu bên trái, lâu lâu chớp mắt. (x, bottom): giữa cạnh dưới của người</summary>
        public static void Lie(Canvas32 c, int x, int bottom) => Blit(c, Art.Img("anim/shipper-lie/f" + (Film.Now % 4.2f < .22f ? 1 : 0)), x, bottom, 2);

        public static void Shadow(Canvas32 c, int x, int y, int r)
        {
            for (int j = -3; j <= 3; j++)
            {
                int w = Mathf.RoundToInt(r * Mathf.Sqrt(1 - j * j / 12f));
                c.Fill(x - w, y - 1 + j, w * 2, 1, Pal.A(Pal.Outline, 60));
            }
        }

        // phóng s lần, (x, feet) là giữa cạnh đáy ảnh
        internal static System.Func<Img, Img> nhuom; // trò nào vẽ cảnh đêm thì đặt hàm tô tối hình vào đây rồi trả lại null (MgHem.cs)
        public static void Blit(Canvas32 c, Img im, int x, int feet, int s, bool flip = false)
        {
            if (nhuom != null) im = nhuom(im);
            int x0 = x - im.w * s / 2, y0 = feet - im.h * s;
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                {
                    var col = im.px[j * im.w + (flip ? im.w - 1 - i : i)];
                    if (col.a == 0) continue;
                    if (s == 1) c.Put(x0 + i, y0 + j, col);
                    else c.Fill(x0 + i * s, y0 + j * s, s, s, col);
                }
        }

        // ---------- nền nướng sẵn một lần ----------
        static readonly string[] Houses = { "tube-house-a", "shop-grocery", "tube-house-b", "shop-eatery", "tube-house-a-tile", "shop-glass", "tube-house-b-tile", "shop-pharmacy", "shop-milktea", "tube-house-a", "shop-flower", "lz-store-3", "lz-house-2", "lz-store-9", "lz-house-1" };

        // Dãy nhà trên (mặt tiền, đáy tại top), mặt sân từ top tới bot lát ô (tx, ty) của tiles-road, dưới là mái dãy nhà đối diện,
        // hoặc lòng đường nếu road = true.
        public static Img Bake(int w, int h, int top, int bot, int tx0, int tx1, int ty, bool road, int seed, string first = null)
        {
            var bg = new Img(w, h);
            for (int i = 0; i < bg.px.Length; i++) bg.px[i] = Pal.AsphaltDeep;
            var tiles = Art.Img("tiles/tiles-road");
            for (int y = top; y < bot; y += 32)
                for (int x = 0; x < w; x += 32) Tile(bg, tiles, ((x + y - top) / 32) % 2 == 0 ? tx0 : tx1, ty, x, y, bot);
            if (road)
            {
                for (int x = 0; x < w; x += 32)
                {
                    Tile(bg, tiles, 2, 1, x, bot - 32, bot); // bó vỉa
                    for (int y = bot; y < h; y += 32) Tile(bg, tiles, (x / 32 * 7 + y / 32 * 3) % 4, 0, x, y, h);
                }
            }
            else Row(bg, seed + 5, bot + 212, bot, h, null); // chỉ thấy mái
            Row(bg, seed, top, 0, top, first);
            // bóng dưới chân tường
            for (int y = top; y < top + 6; y++)
                for (int x = 0; x < w; x++) bg.px[y * w + x] = Color32Mix(bg.px[y * w + x], 70 - (y - top) * 10);
            return bg;
        }

        static Color32 Color32Mix(Color32 a, int k) => new Color32((byte)(a.r * (255 - k) / 255), (byte)(a.g * (255 - k) / 255), (byte)(a.b * (255 - k) / 255), 255);

        static void Tile(Img bg, Img t, int tx, int ty, int x, int y, int yMax)
        {
            for (int j = 0; j < 32 && y + j < yMax; j++)
                for (int i = 0; i < 32 && x + i < bg.w; i++)
                    if (y + j >= 0) bg.px[(y + j) * bg.w + x + i] = t.px[(ty * 16 + j / 2) * t.w + tx * 16 + i / 2];
        }

        // đóng một căn nhà (phóng 2 lần) lên nền: cx giữa nhà, bottom chân nhà
        public static void Stamp(Img bg, string name, int cx, int bottom)
        {
            var im = Art.Img("buildings/" + name);
            for (int j = 0; j < im.h * 2; j++)
            {
                int y = bottom - im.h * 2 + j;
                if (y < 0 || y >= bg.h) continue;
                for (int i = 0; i < im.w * 2; i++)
                {
                    int x = cx - im.w + i;
                    if (x < 0 || x >= bg.w) continue;
                    var col = im.px[(j / 2) * im.w + i / 2];
                    if (col.a != 0) bg.px[y * bg.w + x] = col;
                }
            }
        }

        // nền lát một loại ô (tx, ty) của tiles-road
        public static Img Floor(int w, int h, int tx0, int tx1, int ty)
        {
            var bg = new Img(w, h);
            for (int y = 0; y < h; y += 32)
                for (int x = 0; x < w; x += 32) Tile(bg, Art.Img("tiles/tiles-road"), ((x + y) / 32) % 2 == 0 ? tx0 : tx1, ty, x, y, h);
            return bg;
        }

        static void Row(Img bg, int seed, int bottom, int clip0, int clip1, string first)
        {
            int x = -(seed * 17 % 40);
            for (int k = 0; x < bg.w; k++)
            {
                string name = k == 2 && first != null && Art.Has("buildings/" + first) ? first : Houses[(seed + k * 3) % Houses.Length];
                var im = Art.Img("buildings/" + name);
                for (int j = 0; j < im.h * 2; j++)
                {
                    int y = bottom - im.h * 2 + j;
                    if (y < clip0 || y >= clip1) continue;
                    for (int i = 0; i < im.w * 2; i++)
                    {
                        if (x + i < 0 || x + i >= bg.w) continue;
                        var col = im.px[(j / 2) * im.w + i / 2];
                        if (col.a != 0) bg.px[y * bg.w + x + i] = col;
                    }
                }
                x += im.w * 2;
            }
        }
    }
}
