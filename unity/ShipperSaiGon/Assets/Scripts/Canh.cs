// Cảnh vật của các map thành phố, bản 2.1, chỉ bản giờ thật (bản thường giữ map cũ y nguyên).
// Map cũ chỉ có đường, nhà với cỏ trơn. File này phủ thêm: mặt đất ghép từ ô LimeZu, sông hai bên có bờ cong với sóng, vườn sau nhà, đồ đạc, con vật, người đứng chơi,
//   đèn đường với cửa sổ sáng ban đêm. Đường, nhà, cửa, số nhà KHÔNG đổi (đơn hàng, đua xe, bản lưu dựa vào đó).
// Dữ liệu: Art/map21/<mã map>.json + -o.png (ô nền) + -d.png (đồ vật), do art/src/make_map21.py dựng từ bố cục thật của map.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Canh
    {
        const int T = World.T, SIDE = World.MT; // dải sông mỗi bên rộng SIDE ô
        class Pic { public int x, y, w, h, f = 1; public float fps; public Sprite[] fr; }
        class Anim { public SpriteRenderer sr; public Sprite[] fr; public float fps, ph; public int last = -1; }
        class Mob { public SpriteRenderer sr; public Sprite[] idle, walk; public float x, y, tx, ty, wait, step, v, ph; public Rect home; public bool swim, left, face; public int from, to; public SpriteRenderer shade; }
        class Man { public SpriteRenderer sr; public Sprite[] fr; public float from, to, ph; public bool rain; }

        readonly string id;
        readonly object data;
        readonly int nx, ny;                 // số ô cả hai dải sông
        ushort[] cell;                       // ô thứ mấy trong tờ nền, 0 = giữ như cũ
        Img tiles;
        readonly Dictionary<string, Pic> pics = new Dictionary<string, Pic>();
        readonly Dictionary<int, string> shell = new Dictionary<int, string>();
        readonly List<Anim> anims = new List<Anim>();
        readonly List<Mob> mobs = new List<Mob>();
        readonly List<Man> men = new List<Man>();
        readonly List<(SpriteRenderer sr, float off)> wins = new List<(SpriteRenderer, float)>(); // cửa sổ sáng đèn: tắt lúc mấy giờ
        readonly List<Vector4> lamps = new List<Vector4>(); // x, y, bán kính, kiểu: 0 đèn đường, giờ tắt nếu > 0
        /// <summary>chỗ có đèn lúc này, để khoét vào lớp phủ đêm (Ui.cs)</summary>
        public readonly List<Vector3> Lights = new List<Vector3>();
        float litT;

        const string AB = "#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~";

        Canh(string id, object data)
        {
            this.id = id; this.data = data; nx = (int)MiniJson.N(data, "w"); ny = (int)MiniJson.N(data, "h");
            var rows = MiniJson.L(data, "o"); cell = new ushort[nx * ny]; var at = new int[128]; for (int i = 0; i < AB.Length; i++) at[AB[i]] = i;
            for (int y = 0; y < ny && y < rows.Count; y++) { var s = (string)rows[y]; for (int x = 0; x < nx; x++) cell[y * nx + x] = (ushort)(at[s[x * 2]] * AB.Length + at[s[x * 2 + 1]]); }
            tiles = Art.Img("map21/" + id + "-o");
            foreach (var kv in (Dictionary<string, object>)((Dictionary<string, object>)data)["hinh"]) { var l = Ints(kv.Value); pics[kv.Key] = new Pic { x = l[0], y = l[1], w = l[2], h = l[3], f = l.Length > 4 ? l[4] : 1, fps = l.Length > 5 ? l[5] / 10f : 0 }; }
            foreach (var o in L("vo")) { var l = (List<object>)o; shell[Convert.ToInt32(l[0])] = (string)l[1]; }
        }

        static int[] Ints(object o) { var l = (List<object>)o; var a = new int[l.Count]; for (int i = 0; i < a.Length; i++) a[i] = Convert.ToInt32(l[i]); return a; }
        List<object> L(string k) => ((Dictionary<string, object>)data).TryGetValue(k, out var v) ? (List<object>)v : new List<object>();

        public static bool Off; // chỉ để tự kiểm tra: dựng map cũ mà so
        /// <summary>null: map này chưa dựng cảnh, hoặc đang chơi bản thường</summary>
        public static Canh Load(MapDef m)
        {
            if (!RealTime.On || Off) return null;
            string t = Art.Text("Art/map21/" + m.id); if (t == null) return null;
            try { var c = new Canh(m.id, MiniJson.Parse(t)); return c.nx == World.W + SIDE * 2 && c.ny == World.H ? c : null; }
            catch (Exception e) { Debug.LogError("map21 " + m.id + ": " + e.Message); return null; }
        }

        // ---------- nền ----------
        /// <summary>phủ mấy ô nền lên ảnh g; x0: cột đầu của ảnh so với mép trái map (dải sông trái là -SIDE)</summary>
        public void Ground(Img g, int x0)
        {
            int cols = tiles.w / T;
            for (int ty = 0; ty < ny; ty++)
                for (int tx = 0; tx < g.w / T; tx++)
                {
                    int k = cell[ty * nx + tx + x0 + SIDE]; if (k == 0) continue;
                    int sx = k % cols * T, sy = k / cols * T;
                    for (int j = 0; j < T; j++)
                    {
                        int s = (sy + j) * tiles.w + sx, d = (ty * T + j) * g.w + tx * T;
                        for (int i = 0; i < T; i++) { var p = tiles.px[s + i]; if (p.a == 255) g.px[d + i] = p; else if (p.a > 0) { var q = g.px[d + i]; int a = p.a; g.px[d + i] = new Color32((byte)((p.r * a + q.r * (255 - a)) / 255), (byte)((p.g * a + q.g * (255 - a)) / 255), (byte)((p.b * a + q.b * (255 - a)) / 255), 255); } }
                    }
                }
        }
        /// <summary>xong phần nền thì bỏ tờ ô khỏi bộ nhớ</summary>
        public void Baked() { tiles = null; Art.Drop("map21/" + id + "-o"); }

        /// <summary>vỏ nhà thay cho căn thứ i (cùng bề ngang), để hai căn giống nhau khỏi đứng cạnh nhau</summary>
        public string Shell(int i, string s) => shell.TryGetValue(i, out var n) && Art.Has("buildings/" + n) && Art.Tex("buildings/" + n).width == Art.Tex("buildings/" + s).width ? n : s;

        Sprite[] Fr(string n)
        {
            var p = pics[n]; if (p.fr != null) return p.fr;
            p.fr = new Sprite[p.f]; for (int i = 0; i < p.f; i++) p.fr[i] = Art.Spr("map21/" + id + "-d", p.x + i * p.w, p.y, p.w, p.h, Art.Bottom);
            return p.fr;
        }

        // ---------- đồ vật ----------
        public void Props(World w)
        {
            var root = new GameObject("Canh").transform; root.SetParent(w.root, false);
            foreach (var o in L("an")) { int i = Convert.ToInt32(o); if (i < w.treeSrs.Count) w.treeSrs[i].enabled = false; } // cây cũ mọc trúng chỗ mới dựng
            int n = 0;
            foreach (var o in L("do"))
            {
                var l = (List<object>)o; string name = (string)l[0]; if (!pics.ContainsKey(name)) continue;
                float x = Convert.ToSingle(l[1]), y = Convert.ToSingle(l[2]); int k = l.Count > 3 ? Convert.ToInt32(l[3]) : 0, so = l.Count > 4 ? Convert.ToInt32(l[4]) : 0; var fr = Fr(name);
                var sr = Art.SR(name, fr[0], x, y, (k & 3) == 1 ? -29900 + n % 800 : (k & 3) == 2 ? 20002 : Art.Sort(y + so), root); // 1 nằm sát đất, 2 treo trên cao
                if ((k & 4) != 0) sr.flipX = true; if ((k & 3) != 2) vat.Add(sr);
                if ((k & 3) == 0 && pics[name].h > 26) posts.Add(new Vector2(x, y));
                if (fr.Length > 1) anims.Add(new Anim { sr = sr, fr = fr, fps = pics[name].fps, ph = n * 1.37f % 7 });
                n++;
            }
            foreach (var o in L("chan")) { var l = Ints(o); w.solids.Add(new Rect(l[0], l[1], l[2], l[3])); }
            // sóng ven bờ: mỗi ô bờ một hình 8 khung
            if (pics.TryGetValue("bo", out var bo))
            {
                var wave = new Sprite[40][]; // 0-19 bờ sông, 20-39 bờ biển
                foreach (var o in L("bo"))
                {
                    var l = Ints(o); int r = l[2]; if (wave[r] == null) { wave[r] = new Sprite[8]; for (int i = 0; i < 8; i++) wave[r][i] = Art.Spr("map21/" + id + "-d", bo.x + i * T, bo.y + r * T, T, T, Art.Bottom); }
                    anims.Add(new Anim { sr = Art.SR("bo", wave[r][0], l[0] * T + 8, l[1] * T + T, -29990, root), fr = wave[r], fps = 5 });
                }
            }
            foreach (var o in L("den")) { var l = Ints(o); lamps.Add(new Vector4(l[0], l[1], l[2], l.Length > 3 ? l[3] : 0)); }
            foreach (var o in L("cua")) // cửa sổ sáng: hình phủ lên mặt nhà
            {
                var l = (List<object>)o; string name = (string)l[0]; if (!pics.ContainsKey(name)) continue; float x = Convert.ToSingle(l[1]), y = Convert.ToSingle(l[2]);
                var sr = Art.SR("cua", Fr(name)[0], x, y, Art.Sort(Convert.ToSingle(l[4])) + 1, root); sr.color = new Color(1, 1, 1, 0); sr.enabled = false; wins.Add((sr, Convert.ToSingle(l[3])));
            }
            foreach (var o in L("con")) // con vật thả trong một khoảnh
            {
                var l = (List<object>)o; string name = (string)l[0]; if (!pics.ContainsKey(name + "-dung")) continue;
                var m = new Mob { home = new Rect(Convert.ToSingle(l[1]), Convert.ToSingle(l[2]), Convert.ToSingle(l[3]), Convert.ToSingle(l[4])), v = Convert.ToSingle(l[5]), swim = Convert.ToInt32(l[6]) == 1, from = Convert.ToInt32(l[7]), to = Convert.ToInt32(l[8]), idle = Fr(name + "-dung"), walk = Fr(pics.ContainsKey(name + "-di") ? name + "-di" : name + "-dung"), ph = mobs.Count * 1.7f };
                var r = new System.Random(mobs.Count * 31 + 5); m.x = m.home.x + (float)r.NextDouble() * m.home.width; m.y = m.home.y + (float)r.NextDouble() * m.home.height; m.wait = (float)r.NextDouble() * 4; Aim(m);
                m.sr = Art.SR(name, m.idle[0], m.x, m.y, Art.Sort(m.y), root); mobs.Add(m);
            }
            foreach (var o in L("nguoi")) // bà con đứng chơi: loại, x, y, hướng (0 trước 1 sau 2 phải 3 trái, cộng 4 là ngồi), từ giờ, tới giờ, mưa vẫn đứng
            {
                var l = (List<object>)o; string kind = (string)l[0]; int d = Convert.ToInt32(l[3]); bool ngoi = d >= 4; d &= 3; string set = "anim/" + kind + (ngoi ? d == 0 ? "-sit-down" : "-sit-side" : d == 1 ? "-idle" : d == 0 ? "-idle-down" : "-idle-side"); var fr = new List<Sprite>();
                for (int i = 0; i < 6 && Art.Has(set + "/f" + i); i++) fr.Add(Art.Spr(set + "/f" + i, Art.Bottom)); if (fr.Count == 0) continue;
                float x = Convert.ToSingle(l[1]), y = Convert.ToSingle(l[2]); var sr = Art.SR("nguoi", fr[0], x, y, Art.Sort(y + (l.Count > 7 ? Convert.ToSingle(l[7]) : 0)), root); sr.flipX = d == 3;
                men.Add(new Man { sr = sr, fr = fr.ToArray(), from = Convert.ToSingle(l[4]), to = Convert.ToSingle(l[5]), rain = l.Count > 6 && Convert.ToInt32(l[6]) == 1, ph = men.Count * 1.3f });
            }
            Tick(0); litT = 0;
        }
        readonly List<SpriteRenderer> vat = new List<SpriteRenderer>();
        /// <summary>cây cối, đồ đạc đứng hoặc nằm trên đất trong khung này: khu lễ cần chỗ thì cất tạm (LeKhu.cs)</summary>
        public void Trong(Rect r, List<SpriteRenderer> ra) { foreach (var s in vat) if (s != null && s.enabled && r.Contains(new Vector2(s.transform.localPosition.x, -s.transform.localPosition.y))) ra.Add(s); }
        readonly List<Vector2> posts = new List<Vector2>(); // chân cột đèn, cây, đồ cao: chuyện bên đường dựng thì né ra
        /// <summary>có mấy cột đèn, đồ cao đứng trong khung này</summary>
        public int Posts(float x, float y, float w, float h) { int n = 0; foreach (var p in posts) if (p.x >= x && p.x < x + w && p.y >= y && p.y < y + h) n++; return n; }
        public int Count => anims.Count + mobs.Count + men.Count + wins.Count;

        static void Aim(Mob m) { m.tx = m.home.x + UnityEngine.Random.value * m.home.width; m.ty = m.home.y + UnityEngine.Random.value * m.home.height; }

        // ---------- mỗi khung ----------
        public void Tick(float dt)
        {
            var g = Game.I; if (g == null) return; float t = Film.Now, h = g.Hour % 24, dark = g.Dark(); bool rain = g.weather != null && g.weather.Raining;
            foreach (var a in anims) { int f = (int)(t * a.fps + a.ph) % a.fr.Length; if (f != a.last) { a.last = f; a.sr.sprite = a.fr[f]; } }
            foreach (var m in mobs)
            {
                bool on = (m.from < m.to ? h >= m.from && h < m.to : h >= m.from || h < m.to) && (m.swim || !rain); if (m.sr.enabled != on) m.sr.enabled = on; if (!on) continue;
                bool mv = m.wait <= 0;
                if (!mv) m.wait -= dt;
                else
                {
                    float dx = m.tx - m.x, dy = m.ty - m.y, d = Mathf.Sqrt(dx * dx + dy * dy), k = m.v * dt; m.step += dt;
                    if (d <= k + .5f) { m.wait = UnityEngine.Random.Range(m.swim ? .4f : 1.5f, m.swim ? 3f : 7f); Aim(m); } else { m.x += dx / d * k; m.y += dy / d * k; if (Mathf.Abs(dx) > 1) m.left = dx < 0; }
                }
                var fr = mv ? m.walk : m.idle; m.sr.sprite = fr[(int)((mv ? m.step * 8 : t * 4 + m.ph)) % fr.Length]; m.sr.flipX = m.left;
                m.sr.transform.localPosition = Art.W(Mathf.Round(m.x), Mathf.Round(m.y + (m.swim ? Mathf.Sin(t * 2 + m.ph) * .6f : 0))); m.sr.sortingOrder = m.swim ? -29000 + (int)m.y % 900 : Art.Sort(m.y);
            }
            foreach (var p in men) { bool on = h >= p.from && h < p.to && (p.rain || !rain); if (p.sr.enabled != on) p.sr.enabled = on; if (on) p.sr.sprite = p.fr[Art.IdleF(p.fr.Length, p.ph)]; }
            if ((litT -= dt) > 0) return;
            litT = .5f; float k2 = Mathf.Clamp01((dark - .1f) * 4); bool night = k2 > 0; Lights.Clear();
            if (night) foreach (var q in lamps) if (q.w <= 0 || h >= 12 && h < q.w) Lights.Add(new Vector3(q.x, q.y, q.z));
            foreach (var (sr, off) in wins) { bool on = night && (h >= 12 ? h < off : off > 24 && h < off - 24 || h >= 4.6f && h < 6.5f); if (sr.enabled != on) sr.enabled = on; if (on) sr.color = new Color(1, 1, 1, k2); }
        }
    }
}
