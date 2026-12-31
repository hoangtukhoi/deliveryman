// Ngập đường khi bão: vài đoạn đường giữa hai ngã tư bị nước dâng (mực nước 0..1 lên từ từ khi bão to, rút khi tạnh).
// Trong vùng ngập: xe chậm hẳn, nước bắn tung, hàng dễ ướt hỏng nhanh, chạy nhanh qua chỗ sâu dễ CHẾT MÁY (đứng 2.5 giây).
// Nước là sprite nằm ngay trên mặt đất (dưới xe, người), 2 frame gợn sóng đổi nhau; độ đậm theo mực nước.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Flood
    {
        public readonly List<Rect> zones = new List<Rect>(); // pixel, y hướng xuống
        readonly List<SpriteRenderer> srs = new List<SpriteRenderer>();
        readonly List<Sprite[]> frames = new List<Sprite[]>();
        public float level;
        bool announced;
        float animT;

        public Flood(Transform parent)
        {
            var root = new GameObject("Flood").transform;
            root.SetParent(parent, false);
            var used = new HashSet<int>();
            int T = World.T;
            for (int n = 0, nz = Mathf.RoundToInt(8 * Maps.Cur.flood); n < nz; n++)
            {
                bool horiz = Random.value < .5f;
                int i = Random.Range(0, horiz ? World.NBX : World.NBY), j = Random.Range(0, horiz ? World.NBY + 1 : World.NBX + 1);
                int key = (horiz ? 1000 : 0) + i * 10 + j;
                if (!used.Add(key)) continue;
                int span = World.BS - World.RW, len = Random.Range(5, 9), a = Random.Range(3, span - len - 2);
                // đường ngang j: hàng ô [j*BS, j*BS+RW), đoạn nằm giữa đường dọc i và i+1
                Rect r = horiz
                    ? new Rect((i * World.BS + World.RW + a) * T, j * World.BS * T, len * T, World.RW * T)
                    : new Rect(j * World.BS * T, (i * World.BS + World.RW + a) * T, World.RW * T, len * T);
                zones.Add(r);
                var fr = new[] { Art.FromImg(Water((int)r.width, (int)r.height, 0), new Vector2(0, 1)), Art.FromImg(Water((int)r.width, (int)r.height, 1), new Vector2(0, 1)) };
                frames.Add(fr);
                var sr = Art.SR("Flood" + n, fr[0], r.x, r.y, -29990, root);
                sr.color = new Color(1, 1, 1, 0);
                srs.Add(sr);
            }
        }

        // Ảnh nước: nền xanh, mép bo tròn và loang lổ, gợn sóng sáng là các vạch ngắn (frame 1 dịch đi)
        static Img Water(int w, int h, int phase)
        {
            var im = new Img(w, h);
            var deep = new Color32(0x2d, 0x5c, 0x8c, 255); // palette blue-dark
            var mid = new Color32(0x4e, 0x93, 0xc2, 255);  // palette blue
            var rip = Pal.Glass;
            uint seed = 12345;
            float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }
            float cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // hình bầu dục méo: ra mép thì thưa dần (loang)
                    float dx = (x - cx) / cx, dy = (y - cy) / cy, d = dx * dx * dx * dx + dy * dy * dy * dy;
                    float edge = Mathf.PerlinNoise(x * .15f, y * .15f) * .45f;
                    if (d > .75f + edge) continue;
                    im.px[y * w + x] = d > .55f + edge ? mid : deep;
                }
            for (int k = 0; k < w * h / 60; k++)
            {
                int x = (int)(Rnd() * w), y = (int)(Rnd() * h);
                x = (x + phase * 2) % w;
                for (int q = 0; q < 3; q++)
                {
                    int xx = x + q;
                    if (xx < w && im.px[y * w + xx].a > 0) im.px[y * w + xx] = rip;
                }
            }
            return im;
        }

        public void Update(Game g, float dt)
        {
            var wt = g.weather;
            float target = wt.storm && wt.rain > .8f ? 1 : 0;
            level = Mathf.MoveTowards(level, target, dt * (target > level ? .025f : .04f));
            if (level > .35f && !announced) { announced = true; g.ui.Toast(Lang.T("Đường ngập rồi! Qua chỗ ngập nhớ đi chậm, chạy nhanh là chết máy.")); }
            if (level <= 0) announced = false;
        }

        public void Sync(float dt)
        {
            animT += dt;
            int f = ((int)(animT * 2.5f)) % 2;
            for (int i = 0; i < srs.Count; i++)
            {
                srs[i].sprite = frames[i][f];
                srs[i].color = new Color(1, 1, 1, Mathf.Clamp01(level) * .8f);
                srs[i].enabled = level > .02f;
            }
        }

        // Độ sâu tại điểm (0 = khô, 1 = ngập sâu nhất): sâu nhất ở giữa vùng, cạn dần ra mép
        public float Depth(float x, float y)
        {
            if (level <= .02f) return 0;
            foreach (var r in zones)
                if (r.Contains(new Vector2(x, y)))
                {
                    float ex = Mathf.Min(x - r.xMin, r.xMax - x) / (r.width / 2), ey = Mathf.Min(y - r.yMin, r.yMax - y) / (r.height / 2);
                    return level * Mathf.Clamp01(Mathf.Min(ex, ey) * 1.6f);
                }
            return 0;
        }
    }
}
