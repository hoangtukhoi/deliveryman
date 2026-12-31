// Bản 1.8 (bàn với Gemini + ChatGPT 2026-12-20: "nhặt đồ ven nước"): Sổ vỏ sò ở Biển Hạnh Phúc.
//   Mỗi ngày phố có 4 vỏ sò / sao biển dạt lên dải cát sát đường bên phải map (chỗ nào, loại gì: gieo theo ngày).
//   Dừng gần, bấm "Nhặt". 25 loại (7 màu x 3 dáng vỏ + 4 sao biển), hình cắt từ LimeZu bộ Beach (art/src/make_lz_shells_v18.py).
//   Loại mới: báo vào điện thoại. Đủ 25 loại: +100k, Danh tiếng +2. Không hết hạn, không phạt bỏ lỡ: mai lại có vỏ khác.
//   Đếm trong Life: "sh:<mã>" số lần nhặt, "shp:<ngày>:<i>" đã nhặt vỏ thứ i của ngày đó.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Shells
    {
        public class Kind { public string id, name; public int w; }
        public static Kind[] Kinds => _K.V;
        static readonly Tr<Kind[]> _K = new Tr<Kind[]>(() =>
        {
            var l = new List<Kind>();
            var cols = new (string id, string name, int w)[] { ("brown", Lang.T("nâu"), 10), ("grey", Lang.T("xám"), 10), ("white", Lang.T("trắng"), 9), ("pink", Lang.T("hồng"), 6), ("ice_white", Lang.T("trắng ngà"), 4), ("gold", Lang.T("vàng"), 2), ("gold_blue", Lang.T("vàng xanh"), 1) };
            var shapes = new[] { Lang.T("Ốc xoắn"), Lang.T("Ốc mặt trăng"), Lang.T("Sò điệp") };
            foreach (var c in cols)
                for (int s = 0; s < 3; s++) l.Add(new Kind { id = c.id + "-" + (s + 1), name = shapes[s] + " " + c.name, w = c.w });
            foreach (var (id, name) in new[] { ("blue", Lang.T("xanh dương")), ("green", Lang.T("xanh lá")), ("purple", Lang.T("tím")), ("yellow", Lang.T("vàng")) })
                l.Add(new Kind { id = "star-" + id, name = Lang.T("Sao biển ") + name, w = 3 });
            return l.ToArray();
        });

        public const int PER_DAY = 4;
        class Live { public int i; public Kind k; public Vector2 pos; public SpriteRenderer sr; }
        static readonly List<Live> live = new List<Live>();

        public static int Count { get { int n = 0; foreach (var k in Kinds) if (Life.N("sh:" + k.id) > 0) n++; return n; } }

        public static void Build(World w)
        {
            live.Clear();
            var g = Game.I;
            if (g == null || g.challenge || Maps.Cur.id != "nuoc_len") return;
            int total = 0; foreach (var k in Kinds) total += k.w;
            var r = new System.Random(g.day * 7919 + 31);
            for (int i = 0; i < PER_DAY; i++)
            {
                int pick = r.Next(total); Kind kind = Kinds[0];
                foreach (var k in Kinds) { if (pick < k.w) { kind = k; break; } pick -= k.w; }
                float y;
                do y = 60 + (float)r.NextDouble() * (World.HPX - 120); while (y > w.ExitY0 - 30 && y < w.ExitY1 + 30 || LeKhu.TrenCat(w, y)); // tránh chân cầu
                var pos = new Vector2(World.WPX + 9 + (float)r.NextDouble() * 12, y);
                if (Life.N("shp:" + g.day + ":" + i) > 0) continue; // hôm nay nhặt rồi
                string path = "props/shells/" + kind.id;
                if (!Art.Has(path)) continue;
                var sr = Art.SR("Shell", Art.Spr(path, Art.Bottom), pos.x, pos.y, Art.Sort(pos.y), w.root);
                live.Add(new Live { i = i, k = kind, pos = pos, sr = sr });
            }
        }

        public static void AddStops()
        {
            foreach (var l in live)
                Food.stops.Add(new Stop { kind = "shell", id = l.i.ToString(), name = Lang.T("Vỏ sò"), pos = l.pos, labelY = l.pos.y - 16 });
        }

        // lấp lánh nhẹ cho dễ thấy trên cát
        public static void Update(float t)
        {
            foreach (var l in live)
                if (l.sr != null) { float k = .82f + .18f * Mathf.Sin(t * 3f + l.i * 1.7f); l.sr.color = new Color(1, 1, k, 1); }
        }

        public static void Pick(Game g, string id)
        {
            var l = live.Find(z => z.i.ToString() == id);
            if (l == null) return;
            if (l.sr != null) Object.Destroy(l.sr.gameObject);
            live.Remove(l);
            Food.stops.RemoveAll(s => s.kind == "shell" && s.id == id);
            Life.Add("shp:" + g.day + ":" + l.i);
            bool first = Life.N("sh:" + l.k.id) == 0;
            Life.Add("sh:" + l.k.id);
            Life.Add("shells"); LeKhu.Xong(g, "so");
            Sfx.Play("pick");
            int n = Count;
            if (first)
            {
                g.ui.Notify(string.Format(Lang.T("Sổ vỏ sò: thêm {0} ({1}/{2})"), l.k.name, n, Kinds.Length));
                if (n == Kinds.Length) { Life.Pay(g, 100000); Life.Rep(g, 2); Sfx.Play("win"); g.ui.Notify(Lang.T("Đủ bộ 25 loại! Tiệm đồ lưu niệm mua bộ ảnh vỏ sò: +100k, Danh tiếng +2"), Lang.T("Biển Hạnh Phúc")); }
            }
            else g.ui.Toast(string.Format(Lang.T("Lượm được {0} (có rồi, x{1})"), l.k.name, Life.N("sh:" + l.k.id)));
        }

        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new ShellBookScreen(g); }
    }

    public class ShellBookScreen : IMinigame
    {
        readonly Game g;
        int frames;
        static readonly Color32 Card = new Color32(255, 238, 212, 255), Dim = new Color32(58, 58, 80, 255), Sand = new Color32(0xe8, 0xd3, 0xa0, 255);
        public ShellBookScreen(Game g) { this.g = g; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab) || Inp.Click)) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Sổ vỏ sò · Biển Hạnh Phúc"), 40, 14, Pal.White, 0);
            c.TextOutlined(u.F10, Shells.Count + "/" + Shells.Kinds.Length + Lang.T(" loại · đã lượm ") + Life.N("shells"), 600, 16, Pal.WallYLight, 2);
            var ks = Shells.Kinds;
            for (int i = 0; i < ks.Length; i++)
            {
                var k = ks[i];
                int cx = 40 + (i % 7) * 80, cy = 40 + (i / 7) * 74;
                bool has = Life.N("sh:" + k.id) > 0;
                c.Fill(cx, cy, 74, 68, Pal.Outline);
                c.Fill(cx + 2, cy + 2, 70, 64, has ? Card : Dim);
                c.Fill(cx + 6, cy + 6, 62, 34, has ? Sand : new Color32(40, 40, 58, 255));
                if (has && Art.Has("props/shells/" + k.id)) TopView.Blit(c, Art.Img("props/shells/" + k.id), cx + 37, cy + 34, 3);
                else c.TextOutlined(u.F12, "?", cx + 37, cy + 14, Pal.ConcreteLight, 1);
                c.Text(u.F10, u.Fit(u.F10, has ? k.name : "???", 68), cx + 37, cy + 42, has ? Pal.Outline : Pal.ConcreteLight, 1);
                if (has) c.Text(u.F10, "x" + Life.N("sh:" + k.id), cx + 37, cy + 53, Pal.TealDark, 1);
            }
            c.TextOutlined(u.F10, Lang.T("Mỗi ngày có vỏ mới dạt vào dải cát sát đường bên phải map · đủ bộ +100k"), Ui.SW / 2, 336, Pal.White, 1);
        }
    }
}
