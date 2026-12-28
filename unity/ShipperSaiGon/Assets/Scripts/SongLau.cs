// Bãi Sông Lau (PLAN_DOISONG.md mục 11): ngoại ô dưới Phường Bến Mới, không có đơn.
// Câu cá ở cầu gỗ, hái rau và xoài trong vườn (mọc lại sau vài ngày), nhặt phế liệu rơi rải rác khắp bãi (mọc thêm theo giờ), đặt lờ hôm sau thu tôm cua.
// Dụng cụ mua ở Tiệm dụng cụ Ba Tư, đồ kiếm được bán ở Vựa thu mua Ba Đồng (thị trấn Hội Phố).
// Nền: art/final/props/river-bank.png (art/src/make_river_bank.py), toạ độ trong RiverScene lấy từ art/work/river-bank-layout.json.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class SongLau
    {
        // dụng cụ: cần câu 0 chưa có / 1 cần tre / 2 cần máy; lờ 0 / 1 lờ tre (2 cái) / 2 lờ lớn (3 cái); 0 bao / 1 xe đẩy
        public static int rod, trap, cart;
        static readonly string[] Crops = { "rau-muong", "cai", "ca-chua", "kho-qua" };
        public static string Crop(int bed) { var l = RiverScene.Lay.bedBlock; return Crops[(bed < l.Count ? l[bed] : bed) % Crops.Length]; } // mỗi khu một loại
        // số luống / cây / cọc lấy theo bố cục map (RiverScene.Lay); Fit chỉnh độ dài mảng
        public static int[] bedDay = new int[0];  // ngày hái gần nhất (-99: chín sẵn)
        public static int[] treeDay = new int[0];
        public static int[] trapDay = new int[0]; // ngày đặt lờ, -1: chưa đặt
        // phế liệu rơi khắp bãi: đi ngang qua là nhặt. Mọc thêm theo giờ trong game (kể cả khi không ở bãi), có giới hạn.
        public class Loot { public string id; public int x, y, money; }
        public static readonly List<Loot> loot = new List<Loot>();
        public static float lootClock = -1;      // giờ tuyệt đối (ngày*24 + giờ) lần mọc gần nhất; -1: chưa tới bãi lần nào

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();

        public static void Reset()
        {
            rod = trap = cart = 0;
            bedDay = new int[0]; treeDay = new int[0]; trapDay = new int[0];
            loot.Clear(); lootClock = -1;
        }

        public static void Fit(int beds, int trees, int traps)
        {
            bedDay = Resize(bedDay, beds, -99); treeDay = Resize(treeDay, trees, -99); trapDay = Resize(trapDay, traps, -1);
        }

        static int[] Resize(int[] a, int n, int def)
        {
            if (a.Length == n) return a;
            var b = new int[n];
            for (int i = 0; i < n; i++) b[i] = i < a.Length ? a[i] : def;
            return b;
        }

        public static int Regrow(string id) => id == "rau-muong" || id == "cai" ? 2 : 3;
        public const int TREE_REGROW = 4;
        public static int Traps => trap == 0 ? 0 : trap == 1 ? 3 : 5;
        public static int LootCap => cart > 0 ? 18 : 12;           // tối đa bao nhiêu món nằm trên bãi
        public static float LootEvery => cart > 0 ? .7f : 1f;      // mấy tiếng mọc thêm 1 món

        // mọc thêm phế liệu theo thời gian đã trôi; free: chỗ đó đi tới được không
        public static void Refill(Game g, Func<float, float, bool> free, RiverScene.Layout ly)
        {
            float now = g.day * 24 + g.Hour;
            int add;
            if (lootClock < 0) { add = LootCap; lootClock = now; }
            else
            {
                add = Mathf.FloorToInt((now - lootClock) / LootEvery);
                if (add > 0) lootClock += add * LootEvery;
            }
            add = Mathf.Min(add, LootCap - loot.Count);
            for (int k = 0; k < add; k++) Spawn(free, ly);
            if (loot.Count >= LootCap) lootClock = Mathf.Max(lootClock, now);
        }

        static void Spawn(Func<float, float, bool> free, RiverScene.Layout ly)
        {
            var r = new System.Random();
            for (int tries = 0; tries < 40; tries++)
            {
                float x, y;
                if (r.NextDouble() < .45) // quanh đống phế liệu
                {
                    float a = (float)(r.NextDouble() * Mathf.PI * 2), k = 1.08f + (float)r.NextDouble() * .3f;
                    x = ly.junk.x + Mathf.Cos(a) * ly.junk.z * k; y = ly.junk.y + Mathf.Sin(a) * ly.junk.w * k;
                }
                else { x = 20 + (float)r.NextDouble() * (ly.w - 40); y = 20 + (float)r.NextDouble() * (ly.h - 40); }
                if (ly.garden.Contains(new Vector2Int((int)x, (int)y))) continue; // trong vườn
                if (!free(x, y) || !free(x, y + 6)) continue;
                bool near = false;
                foreach (var o in loot) if (Mathf.Abs(o.x - x) < 44 && Mathf.Abs(o.y - y) < 36) { near = true; break; }
                if (near) continue;
                double v = r.NextDouble(), rare = cart > 0 ? .14 : .09;
                var l = new Loot { x = Mathf.RoundToInt(x), y = Mathf.RoundToInt(y) };
                if (v < .1) { l.id = "tien"; l.money = new[] { 10000, 20000, 20000, 50000 }[r.Next(4)]; }
                else if (v < .1 + rare) l.id = "linh-kien";
                else if (v < .4) l.id = "day-dong";
                else l.id = "ve-chai";
                loot.Add(l);
                return;
            }
        }
        public static bool BedRipe(Game g, int i) => g.day - bedDay[i] >= Regrow(Crop(i));
        public static bool TreeRipe(Game g, int i) => g.day - treeDay[i] >= TREE_REGROW;

        // bỏ k món id vào túi, được bao nhiêu thì bỏ bấy nhiêu; trả về số đã bỏ
        public static int Give(Game g, string id, int k)
        {
            int i = Bag.Find(id), got = 0;
            if (i < 0) return 0;
            for (int j = 0; j < k; j++) if (Bag.Put(g, i, 1) == null) got++; else break;
            return got;
        }

        public static string Name(string id) { int i = Bag.Find(id); return i < 0 ? id : Bag.Defs[i].name; }

        // ---------- Tiệm dụng cụ Ba Tư ----------
        class Tool { public string name; public string[] lvName, icon, desc; public int[] price; public Func<int> get; public Action<int> set; }

        static Tool[] Tools => _Tools.V;
        static readonly Tr<Tool[]> _Tools = new Tr<Tool[]>(() => new Tool[]
        {
            new Tool { name = Lang.T("Cần câu"), lvName = new[] { Lang.T("Chưa có"), Lang.T("Cần tre"), Lang.T("Cần máy") }, icon = new[] { "can-tre", "can-tre", "can-may" },
                price = new[] { 120000, 650000 }, desc = new[] { Lang.T("câu cá ở cầu gỗ Bãi Sông Lau"), Lang.T("giật được cá lóc to, không đứt dây") },
                get = () => rod, set = v => rod = v },
            new Tool { name = Lang.T("Lờ bắt tôm cua"), lvName = new[] { Lang.T("Chưa có"), Lang.T("3 lờ tre"), Lang.T("5 lờ lớn") }, icon = new[] { "lo", "lo", "lo-lon" },
                price = new[] { 150000, 500000 }, desc = new[] { Lang.T("đặt 3 lờ ven sông, hôm sau thu tôm cua"), Lang.T("5 lờ, mỗi lờ được nhiều hơn") },
                get = () => trap, set = v => trap = v },
            new Tool { name = Lang.T("Đồ nhặt phế liệu"), lvName = new[] { Lang.T("Cái bao"), Lang.T("Xe đẩy") }, icon = new[] { "bao", "xe-day" },
                price = new[] { 400000 }, desc = new[] { Lang.T("phế liệu ở bãi sông mọc nhanh hơn, nằm sẵn tới 18 món, dễ gặp linh kiện") },
                get = () => cart, set = v => cart = v },
        });

        public static void ToolShop(Game g)
        {
            var gs = new GridShop(g, Lang.T("Tiệm dụng cụ Ba Tư"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                foreach (var t0 in Tools)
                {
                    var t = t0;
                    int lv = t.get();
                    bool max = lv >= t.price.Length;
                    l.Add(new GridItem
                    {
                        icon = t.icon[max ? lv : lv + 1], name = max ? t.lvName[lv] : t.lvName[lv + 1],
                        desc = max ? t.name + Lang.T(": loại tốt nhất rồi.") : t.name + Lang.T(" · đang có: ") + t.lvName[lv] + Lang.T(". Mua ") + t.lvName[lv + 1] + ": " + t.desc[lv] + ".",
                        price = max ? -1 : t.price[lv], off = max,
                        act = () =>
                        {
                            int cur = t.get();
                            if (cur >= t.price.Length) return Lang.T("Loại tốt nhất rồi");
                            int p = t.price[cur];
                            if (g.money < p) return Lang.T("Không đủ tiền");
                            g.money -= p; t.set(cur + 1);
                            Sfx.Play("cash");
                            g.ui.Toast(Lang.T("Đã mua ") + t.lvName[cur + 1].ToLower() + Lang.T(". Ra Bãi Sông Lau (mép dưới Phường Bến Mới) mà dùng."));
                            return null;
                        },
                    });
                }
                return l;
            });
            g.ui.minigame = gs;
            Sfx.Play("select");
        }

        // ---------- Vựa thu mua Ba Đồng: bán cá, rau, ve chai ----------
        public static void Buyback(Game g)
        {
            g.ui.minigame = new GridShop(g, Lang.T("Vựa thu mua Ba Đồng"), Lang.T("Bán"), () =>
            {
                var l = new List<GridItem>();
                int all = 0;
                for (int i = 0; i < Bag.Defs.Length; i++)
                {
                    var d = Bag.Defs[i];
                    if (d.sell <= 0 || Bag.n[i] <= 0) continue;
                    int ii = i;
                    all += d.sell * Bag.n[i];
                    l.Add(new GridItem
                    {
                        icon = Icons.OfBag(d.id), name = d.name + " · " + Data.K(d.sell), count = Bag.n[i], price = d.sell,
                        desc = Lang.T("Vựa mua ") + Data.K(d.sell) + Lang.T(" một ") + (d.kind == "loot" ? Lang.T("món") : Lang.T("phần")) + Lang.T(". Trong túi có ") + Bag.n[ii] + ".",
                        many = q => Sell(g, ii, q), most = () => Bag.n[ii],
                    });
                }
                if (l.Count == 0)
                    l.Add(new GridItem { icon = "ve-chai", name = Lang.T("Chưa có gì để bán"), desc = Lang.T("Vựa mua cá, tôm cua, rau trái, ve chai, dây đồng, linh kiện. Kiếm ở Bãi Sông Lau, mép dưới Phường Bến Mới."), off = true });
                else
                    l.Add(new GridItem
                    {
                        icon = "ve-chai", name = Lang.T("Bán hết"), price = all, desc = Lang.T("Bán hết mọi thứ vựa mua trong túi: ") + Data.K(all) + ".",
                        act = () =>
                        {
                            for (int i = 0; i < Bag.Defs.Length; i++) if (Bag.Defs[i].sell > 0 && Bag.n[i] > 0) Sell(g, i, Bag.n[i], false);
                            Sfx.Play("cash");
                            g.ui.Toast(Lang.T("Bán hết, được ") + Data.K(all));
                            return null;
                        },
                    });
                return l;
            }) { buyback = true };
            Sfx.Play("select");
        }

        static string Sell(Game g, int i, int k, bool fx = true)
        {
            k = Mathf.Min(k, Bag.n[i]);
            if (k <= 0) return Lang.T("Hết rồi");
            int money = Bag.Defs[i].sell * k;
            Bag.n[i] -= k;
            g.money += money;
            g.dayS.bonus += money;
            if (fx) { Sfx.Play("cash"); g.ui.Toast(Lang.T("Bán ") + Bag.Defs[i].name.ToLower() + ": +" + Data.K(money)); }
            return null;
        }

        // ---------- lưu ----------
        public static void Export(SaveData s)
        {
            s.rod = rod; s.trap = trap; s.cart = cart;
            s.beds = (int[])bedDay.Clone(); s.trees = (int[])treeDay.Clone(); s.traps = (int[])trapDay.Clone();
            s.lootClock = lootClock;
            s.loot = new List<string>();
            foreach (var l in loot) s.loot.Add(l.id + "," + l.x + "," + l.y + "," + l.money);
        }

        public static void Import(SaveData s)
        {
            Reset();
            rod = s.rod; trap = s.trap; cart = s.cart;
            if (s.beds != null) bedDay = (int[])s.beds.Clone();
            if (s.traps != null) trapDay = (int[])s.traps.Clone();
            if (s.trees != null) treeDay = (int[])s.trees.Clone();
            if (s.loot != null)
            {
                lootClock = s.lootClock;
                foreach (var str in s.loot)
                {
                    var p = str.Split(',');
                    if (p.Length == 4) loot.Add(new Loot { id = p[0], x = int.Parse(p[1]), y = int.Parse(p[2]), money = int.Parse(p[3]) });
                }
            }
        }
    }

    // ---------- màn Bãi Sông Lau: map cuộn theo người, đi bộ như trong phòng trọ ----------
    // Bố cục: Resources/Art/props/river-map.json (art/src/make_river_map.py), chỗ đi được: props/river-map-walk.png (1 px = mask px màn).
    // Bản giờ thật dùng map dựng lại props/song21.json, phần riêng của nó nằm trong Song21.cs.
    public partial class RiverScene
    {
        class Thing { public string name, verb; public RectInt rect; public Vector2 stand; public Action act; public int arrowY, bed = -1; }

        readonly Game g;
        readonly List<Thing> things = new List<Thing>();
        static Img bg, walk;
        const int PS = 2; // cỡ điểm: mọi thứ trong cảnh phóng 2 lần (Art Bible: px art 1x, cảnh phóng to x2)
        static Layout L;
        float x, y, animT;
        int dir = TopView.DOWN;
        Vector2? goal;
        Thing pending;
        float stuckT;
        int camX, camY;

        public class Layout
        {
            public int w = 640, h = 360, mask = 4;
            public Vector2Int exit, spawn, dock, bobber;
            public RectInt garden;
            public Vector4 junk; // tâm x, y, bán trục x, y
            public readonly List<int> bedBlock = new List<int>(); // ô thứ i thuộc khu nào
            public readonly List<bool> stake = new List<bool>();  // cọc lờ game tự vẽ
            public class Prop { public string img; public int x, y, f = 1, fps, tree; public bool sway, flat, night, got; public Img im; }  // chân ở (x, y), vẽ xen theo chiều sâu; f trở đi: map mới
            public readonly List<Prop> props = new List<Prop>();
            public readonly List<RectInt> beds = new List<RectInt>(), solids = new List<RectInt>();
            public readonly List<Vector2Int> trees = new List<Vector2Int>(), traps = new List<Vector2Int>();
            public int one; public Vector2Int seat, fire, tu, door, sign; // map mới (one = 1): nền lưu cỡ 1x
            public readonly List<Vector3Int> edge = new List<Vector3Int>(); // ô bờ có sóng: cột, hàng, miếng thứ mấy
        }

        public static Layout Lay
        {
            get
            {
                if (L != null) return L;
                L = new Layout();
                string ta = (RealTime.On ? Art.Text("Art/props/song21") : null) ?? Art.Text("Art/props/river-map");
                if (ta == null) { Debug.LogError(Lang.T("Thiếu Art/props/river-map.json")); return L; }
                var o = MiniJson.Parse(ta);
                Vector2Int V(string k) { var l = MiniJson.L(o, k); return new Vector2Int(Convert.ToInt32(l[0]), Convert.ToInt32(l[1])); }
                RectInt R(List<object> l) => new RectInt(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]), Convert.ToInt32(l[2]), Convert.ToInt32(l[3]));
                var sz = MiniJson.L(o, "size"); L.w = Convert.ToInt32(sz[0]); L.h = Convert.ToInt32(sz[1]);
                L.mask = (int)MiniJson.N(o, "mask", 4);
                L.exit = V("exit"); L.spawn = V("spawn"); L.dock = V("dock"); L.bobber = V("bobber");
                L.garden = R(MiniJson.L(o, "garden"));
                var j = MiniJson.L(o, "junk"); L.junk = new Vector4(Convert.ToSingle(j[0]), Convert.ToSingle(j[1]), Convert.ToSingle(j[2]), Convert.ToSingle(j[3]));
                // vườn: khu "plot" chia ô vuông "cell" (mỗi ô một cây, như ô ruộng), chừa khe 2 px
                int cell = (int)MiniJson.N(o, "cell", 28), blk = 0;
                foreach (var po in MiniJson.L(o, "plots"))
                {
                    var pl = R(po as List<object>);
                    for (int r = 0; r < pl.height / cell; r++)
                        for (int k = 0; k < pl.width / cell; k++) { L.beds.Add(new RectInt(pl.x + k * cell + 1, pl.y + r * cell + 1, cell - 2, cell - 2)); L.bedBlock.Add(blk); }
                    blk++;
                }
                foreach (var b in MiniJson.L(o, "solids")) L.solids.Add(R(b as List<object>));
                foreach (var b in MiniJson.L(o, "trees")) { var l = b as List<object>; L.trees.Add(new Vector2Int(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]))); }
                var pr = MiniJson.L(o, "props");
                if (pr != null)
                    foreach (var b in pr)
                        L.props.Add(new Layout.Prop { img = MiniJson.S(b, "img"), x = (int)MiniJson.N(b, "x"), y = (int)MiniJson.N(b, "y"), f = (int)MiniJson.N(b, "f", 1), fps = (int)MiniJson.N(b, "fps", 5), sway = MiniJson.N(b, "sway", 0) > 0, flat = MiniJson.N(b, "flat", 0) > 0, night = MiniJson.N(b, "night", 0) > 0 });
                foreach (var b in MiniJson.L(o, "traps")) { var l = b as List<object>; L.traps.Add(new Vector2Int(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]))); L.stake.Add(l.Count > 2 && Convert.ToInt32(l[2]) == 1); }
                L.one = (int)MiniJson.N(o, "one", 0);
                if (L.one == 1)
                {
                    L.seat = V("seat"); L.fire = V("fire"); L.tu = V("tu"); L.door = V("door"); L.sign = V("sign");
                    foreach (var b in MiniJson.L(o, "edge")) { var l = b as List<object>; L.edge.Add(new Vector3Int(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]), Convert.ToInt32(l[2]))); }
                }
                return L;
            }
        }

        public RiverScene(Game g)
        {
            this.g = g;
            if (bg == null)
            {
                string map = New ? "props/song21" : "props/river-map";
                bg = Art.Has(map) ? Art.Img(map) : new Img(Lay.w, Lay.h);
                walk = Art.Has(map + "-walk") ? Art.Img(map + "-walk") : null;
            }
            var ly = Lay;
            x = ly.spawn.x; y = ly.spawn.y;
            SongLau.Fit(ly.beds.Count, ly.trees.Count, ly.traps.Count);
            for (int i = 0; i < ly.beds.Count; i++)
            {
                int ii = i;
                var b = ly.beds[i];
                things.Add(new Thing { name = SongLau.Name(SongLau.Crop(i)), rect = b, stand = new Vector2(b.x + b.width / 2, b.yMax - 2), act = () => Harvest(ii), arrowY = b.y - 40, bed = i });
            }
            for (int i = 0; i < ly.trees.Count; i++)
            {
                int ii = i;
                var t = ly.trees[i];
                things.Add(new Thing { name = Lang.T("Cây xoài"), rect = new RectInt(t.x - 46, t.y - 96, 92, 96), stand = StandBelow(t.x, t.y + 8), act = () => Mango(ii), arrowY = t.y - 108 });
            }
            things.Add(new Thing { name = Lang.T("Cầu câu"), rect = new RectInt(ly.dock.x - 32, ly.dock.y - 60, 64, 80), stand = new Vector2(ly.dock.x, ly.dock.y), act = Fish, arrowY = ly.dock.y - 64 });
            for (int i = 0; i < ly.traps.Count; i++)
            {
                int ii = i;
                var t = ly.traps[i];
                things.Add(new Thing { name = Lang.T("Cọc đặt lờ"), rect = new RectInt(t.x - 16, t.y - 26, 32, 34), stand = StandAbove(t.x, t.y), act = () => Trap(ii), arrowY = t.y - 42 });
            }
            SongLau.Refill(g, Free, ly);
            if (New) Init21();
            Cam();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bg = null; walk = null; L = null; wet = null; mini = null; }

        public void TestAt(float tx, float ty) { x = tx; y = ty; Cam(); } // Shot
        public void TestBite() { var d = Lay.dock; x = d.x; y = d.y; dir = TopView.DOWN; if (frod == null) frod = new FishRod(g, FishBook.RIVER); frod.TestBite(); Cam(); }

        Vector2 StandBelow(int sx, int sy) { for (int k = 0; k < 80; k += 2) if (Free(sx, sy + k)) return new Vector2(sx, sy + k); return new Vector2(sx, sy); }
        Vector2 StandAbove(int sx, int sy) { for (int k = 0; k < 140; k += 2) if (Free(sx, sy - k)) return new Vector2(sx, sy - k); return new Vector2(sx, sy); }

        public bool Free(float px, float py)
        {
            var ly = Lay;
            if (px < 8 || py < 4 || px > ly.w - 8 || py > ly.h - 4) return false;
            if (walk != null)
            {
                int mx = (int)px / ly.mask, my = (int)py / ly.mask;
                if (mx < 0 || my < 0 || mx >= walk.w || my >= walk.h) return false;
                if (walk.px[my * walk.w + mx].r < 128) return false;
            }
            foreach (var r in ly.solids) if (px >= r.x && px < r.xMax && py >= r.y && py < r.yMax) return false;
            return !New || !Blocks21(px, py);
        }

        void Cam()
        {
            var ly = Lay;
            camX = Mathf.Clamp(Mathf.RoundToInt(x) - Ui.SW / 2, 0, Mathf.Max(0, ly.w - Ui.SW));
            camY = Mathf.Clamp(Mathf.RoundToInt(y) - Ui.SH / 2 - 10, 0, Mathf.Max(0, ly.h - Ui.SH));
        }

        // ---------- hành động ----------
        void Busy(int minutes) { g.Skip(minutes); Sfx.Play("select"); }

        void Harvest(int i)
        {
            string id = SongLau.Crop(i);
            var b = Lay.beds[i];
            if (!SongLau.BedRipe(g, i))
            {
                int left = SongLau.Regrow(id) - (g.day - SongLau.bedDay[i]);
                g.ui.Toast(SongLau.Name(id) + Lang.T(" đang lên, ") + left + Lang.T(" ngày nữa mới hái được"));
                return;
            }
            int got = SongLau.Give(g, id, 1); // mỗi ô một phần, hái từng ô
            if (got == 0) { g.ui.Toast(Lang.T("Túi đầy rồi, không bỏ thêm ") + SongLau.Name(id).ToLower() + Lang.T(" được")); return; }
            SongLau.bedDay[i] = g.day;
            Busy(3);
            Act("harvest");
            Float(b.x + b.width / 2, b.y - 16, "+1 " + SongLau.Name(id).ToLower(), Pal.LeafLight);
        }

        void Mango(int i)
        {
            if (!SongLau.TreeRipe(g, i)) { g.ui.Toast(Lang.T("Xoài còn non, ") + (SongLau.TREE_REGROW - (g.day - SongLau.treeDay[i])) + Lang.T(" ngày nữa mới chín")); return; }
            int got = SongLau.Give(g, "xoai", 3);
            if (got == 0) { g.ui.Toast(Lang.T("Túi đầy rồi")); return; }
            SongLau.treeDay[i] = g.day;
            Busy(15);
            var t = Lay.trees[i];
            Float(t.x, t.y - 60, "+" + got + Lang.T(" xoài"), Pal.WallYLight);
            g.ui.Toast(Lang.T("Trèo hái được ") + got + Lang.T(" trái xoài chín. Ăn liền hoặc đem bán."));
        }

        void Trap(int i)
        {
            if (i >= SongLau.Traps)
            {
                g.ui.Toast(SongLau.trap == 0 ? Lang.T("Chưa có lờ. Mua ở Tiệm dụng cụ Ba Tư (thị trấn Hội Phố)") : Lang.T("Mới có ") + SongLau.Traps + Lang.T(" lờ. Lờ lớn bán ở tiệm dụng cụ"));
                return;
            }
            int d = SongLau.trapDay[i];
            if (d < 0)
            {
                SongLau.trapDay[i] = g.day;
                Busy(5);
                g.ui.Toast(Lang.T("Thả lờ xuống nước. Mai quay lại thu."));
                return;
            }
            if (d >= g.day) { g.ui.Toast(Lang.T("Lờ mới thả hôm nay, mai mới có tôm cua")); return; }
            int n = SongLau.trap >= 2 ? UnityEngine.Random.Range(2, 5) : UnityEngine.Random.Range(1, 3);
            int tom = 0, cua = 0;
            for (int k = 0; k < n; k++) { if (UnityEngine.Random.value < .6f) tom++; else cua++; }
            int gt = SongLau.Give(g, "tom", tom), gc = SongLau.Give(g, "cua", cua);
            if (gt + gc == 0 && n > 0) { g.ui.Toast(Lang.T("Túi đầy, chưa kéo lờ lên được")); return; }
            SongLau.trapDay[i] = -1;
            Busy(5);
            string got = (gt > 0 ? gt + Lang.T(" tôm") : "") + (gt > 0 && gc > 0 ? ", " : "") + (gc > 0 ? gc + Lang.T(" cua") : "");
            var p = Lay.traps[i];
            Float(p.x, p.y - 30, "+" + got, Pal.OrangeLight);
            g.ui.Toast(Lang.T("Kéo lờ lên được ") + got + (gt + gc < n ? Lang.T(" (túi đầy, thả bớt lại)") : "") + Lang.T(". Bấm lần nữa để thả lại."));
        }

        // chữ bay theo toạ độ map bãi sông (Ui.Float dùng toạ độ thành phố)
        readonly List<(float x, float y, string s, Color32 c, float t)> floats = new List<(float, float, string, Color32, float)>();
        void Float(float fx, float fy, string s, Color32 col) => floats.Add((fx, fy, s, col, 1.4f));

        float fullT;

        // đi ngang qua phế liệu là nhặt (túi đầy thì báo, mấy giây báo một lần)
        void PickUp(float dt)
        {
            fullT -= dt;
            for (int i = SongLau.loot.Count - 1; i >= 0; i--)
            {
                var l = SongLau.loot[i];
                if (Mathf.Abs(l.x - x) > 14 || Mathf.Abs(l.y - y) > 12) continue;
                if (l.id == "tien")
                {
                    g.money += l.money; g.dayS.bonus += l.money;
                    Float(l.x, l.y - 20, "+" + Data.K(l.money), Pal.WallYLight);
                    Sfx.Play("coin");
                }
                else
                {
                    if (SongLau.Give(g, l.id, 1) == 0)
                    {
                        if (fullT <= 0) { g.ui.Toast(Lang.T("Túi đầy rồi, đem ra vựa bán bớt hoặc mở rộng túi (ô dấu cộng)")); fullT = 4; }
                        continue;
                    }
                    Float(l.x, l.y - 20, "+1 " + SongLau.Name(l.id).ToLower(), l.id == "linh-kien" ? Pal.TealLight : Pal.White);
                    Sfx.Play("click");
                }
                SongLau.loot.RemoveAt(i);
                Act("pick");
                g.Skip(2);
            }
        }

        // câu cá (Fishing.cs): đứng ở cầu câu thì chạm bất kỳ đâu là quăng / giật, đi là thu cần
        FishRod frod;
        bool Fishing => frod != null && frod.state != FishRod.READY;
        public bool AtDock => Vector2.Distance(new Vector2(x, y), new Vector2(Lay.dock.x, Lay.dock.y)) < 30;

        void Fish()
        {
            if (frod == null) frod = new FishRod(g, FishBook.RIVER);
            if (!Fishing) { var d = Lay.dock; x = d.x; y = d.y; dir = TopView.DOWN; }
            frod.Tap();
        }

        Thing NearThing()
        {
            Thing best = null;
            float bd = 30;
            foreach (var t in things)
            {
                float d = Vector2.Distance(new Vector2(x, y), t.stand);
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        public void Update(float dt)
        {
            g.AdvanceClock(dt);
            Needs.Update(g, dt, false);
            var ly = Lay;
            if (actT > 0) actT -= dt;

            frod?.Update(dt);
            if (New) Tick21(dt);
            for (int i = floats.Count - 1; i >= 0; i--) { var f = floats[i]; f.t -= dt; f.y -= 18 * dt; if (f.t <= 0) floats.RemoveAt(i); else floats[i] = f; }

            int mx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), my = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            Vector2 v = new Vector2(mx, my);
            if (v.sqrMagnitude > 0) { goal = null; pending = null; way.Clear(); seat = -1; if (Fishing) { if (frod.Out) g.ui.Toast(Lang.T("Thu cần")); frod.Cancel(); } }
            else if (goal != null)
            {
                var d = goal.Value - new Vector2(x, y);
                if (d.magnitude < 3) { if (way.Count > 0) { goal = way[0]; way.RemoveAt(0); } else { goal = null; var p = pending; pending = null; p?.act(); } }
                else v = d;
            }
            if (v.sqrMagnitude > 0)
            {
                v = v.normalized * (New ? 130 : 110) * dt;
                dir = TopView.Dir(v.x, v.y);
                bool moved = false;
                if (Free(x + v.x, y)) { x += v.x; moved = true; }
                if (Free(x, y + v.y)) { y += v.y; moved = true; }
                animT += dt;
                if (!moved && goal != null && (stuckT += dt) > .6f) { goal = null; pending = null; way.Clear(); }
                else if (moved) stuckT = 0;
            }
            else animT = 0;
            Cam();

            SongLau.Refill(g, Free, ly);
            PickUp(dt);
            if (y < ly.exit.y + 10 && Mathf.Abs(x - ly.exit.x) < 40) { g.LeaveRiver(); return; } // đi lên đường đất là về phố
            bool key = Inp.Down(K.E) || Inp.Down(K.Enter) || Inp.Down(K.Brake);
            if (Inp.Down(K.B)) { FishBook.Open(g); return; }
            if (key) { if (Fishing) Fish(); else if (seat >= 0) { SeatKey(); return; } else NearThing()?.act(); }
            if (Inp.Click)
            {
                var m0 = Inp.Mouse2;
                if (Fishing) { Fish(); return; }
                if (seat >= 0) { if (tTu != null && tTu.rect.Contains(new Vector2Int(m0.x + camX, m0.y + camY))) TalkTu(); else seat = -1; return; } // đang ngồi: chạm là đứng dậy
                if (Inp.Hit(labelRect, m0) && labelThing != null) { labelThing.act(); return; }
                if (AtDock) { Fish(); return; } // đứng ở cầu câu: chạm chỗ nào cũng quăng, khỏi với tay ra giữa màn hình
                var m = new Vector2Int(m0.x + camX, m0.y + camY);
                foreach (var t in things)
                    if (t.rect.Contains(m))
                    {
                        if (Vector2.Distance(new Vector2(x, y), t.stand) < 30) t.act();
                        else Go(t.stand, t);
                        return;
                    }
                if (New || Free(m.x, m.y)) Go(new Vector2(m.x, m.y), null);
            }
        }

        RectInt labelRect;
        Thing labelThing;

        // ---------- vẽ ----------
        Ui curU;
        public void Draw(Ui u)
        {
            if (New) { Draw21(u); return; }
            curU = u;
            var c = u.c;
            var ly = Lay;
            int ox = -camX, oy = -camY;
            c.Blit(bg, camX, camY, Mathf.Min(Ui.SW, bg.w), Mathf.Min(Ui.SH, bg.h), 0, 0);
            float t = Film.Now;
            Glints(c, t);

            // ô đất trồng: mỗi ô một cây, đất xới trước rồi tới cây (mầm / đang lớn / chín)
            for (int i = 0; i < ly.beds.Count; i++)
            {
                var b = ly.beds[i];
                if (b.xMax + ox < 0 || b.x + ox > Ui.SW || b.yMax + oy < 0 || b.y + oy > Ui.SH) continue;
                Soil(c, b.x + ox, b.y + oy, b.width, b.height);
            }
            for (int i = 0; i < ly.beds.Count; i++)
            {
                var b = ly.beds[i];
                if (b.xMax + ox < 0 || b.x + ox > Ui.SW || b.yMax + oy < -24 || b.y + oy > Ui.SH) continue;
                string id = SongLau.Crop(i);
                int age = g.day - SongLau.bedDay[i], need = SongLau.Regrow(id);
                int stage = age >= need ? 2 : age + 1 >= need ? 1 : 0;
                Plant(c, id, stage, b.x + ox + b.width / 2, b.yMax + oy - 3);
            }
            for (int i = 0; i < ly.traps.Count; i++)
            {
                var p = ly.traps[i];
                int px = p.x + ox, py = p.y + oy;
                if (ly.stake[i]) Spr(c, "props/river/stakes", px, py + 6);  // 2 cọc tre cắm dưới nước
            }
            for (int i = 0; i < ly.traps.Count; i++)
            {
                if (SongLau.trapDay[i] < 0) continue;
                var p = ly.traps[i];
                int px = p.x + ox, py = p.y + oy;
                int bob = Mathf.RoundToInt(Mathf.Sin(t * 2 + i) * 1.5f);
                if (!Spr(c, "props/river/lo", px, py + 8 + bob))
                {
                    c.Fill(px - 13, py - 7 + bob, 26, 12, Pal.Outline);
                    c.Fill(px - 12, py - 6 + bob, 24, 10, Pal.WallYDark);
                }
                c.Fill(px - 16, py + 6 + bob, 32, 2, Pal.Glass); // gợn nước quanh lờ
                if (SongLau.trapDay[i] < g.day && ((int)(t * 2)) % 2 == 0) c.TextOutlined(u.F12, "!", px, py - 30, Pal.WallYLight, 1);
            }
            // phế liệu rơi trên bãi
            for (int i = 0; i < SongLau.loot.Count; i++)
            {
                var l = SongLau.loot[i];
                int lx = l.x + ox, lyy = l.y + oy;
                if (lx < -20 || lx > Ui.SW + 20 || lyy < -20 || lyy > Ui.SH + 20) continue;
                c.Fill(lx - 6, lyy + 1, 13, 2, Pal.A(Pal.Outline, 70));
                string ls = l.id == "ve-chai" && (l.x + l.y) % 3 == 0 ? "lon" : l.id; // ve chai: chai nhựa hoặc lon
                if (!Spr(c, "props/river/loot-" + ls, lx, lyy + 2)) Icons.DrawSmall(u, Icons.OfBag(l.id), lx - 8, lyy - 14);
                if (((int)(t * 2.5f) + i) % 5 == 0) { c.Fill(lx + 4, lyy - 16, 5, 1, Pal.White); c.Fill(lx + 6, lyy - 18, 1, 5, Pal.White); }
            }

            var hover = Inp.Mouse2;
            var hw = new Vector2Int(hover.x + camX, hover.y + camY);
            foreach (var th in things)
                if (th.rect.Contains(hw)) Outline(c, new RectInt(th.rect.x + ox, th.rect.y + oy, th.rect.width, th.rect.height), Pal.WallYLight);

            // đồ vật và người vẽ theo chân từ trên xuống: đi sau cây thì bị tán che, như map phố
            bool meDrawn = false;
            foreach (var pr in ly.props)
            {
                if (!meDrawn && pr.y > y) { DrawMe(c, ox, oy); meDrawn = true; }
                DrawProp(c, pr, ox, oy, t);
            }
            if (!meDrawn) DrawMe(c, ox, oy);

            foreach (var f in floats) c.TextOutlined(u.F10, f.s, Mathf.RoundToInt(f.x) + ox, Mathf.RoundToInt(f.y) + oy, Pal.A(f.c, (byte)(255 * Mathf.Clamp01(f.t / .4f))), 1);

            float dark = g.Dark() * .6f;
            if (dark > 0) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, (byte)(dark * 255)));
            if (Fishing) frod.DrawCard(u);
            else if (AtDock && SongLau.rod > 0) c.TextOutlined(u.F10, Lang.T("Chạm bất kỳ đâu để quăng câu · B: sổ cá"), Ui.SW / 2, Ui.SH - 54, Pal.WallYLight, 1);

            labelThing = !Fishing && !AtDock ? NearThing() : null;
            labelRect = new RectInt(-99, -99, 0, 0);
            if (labelThing != null)
            {
                var tr = labelThing.rect;
                int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4f)) * -3);
                int cx = tr.x + tr.width / 2 + ox, ty = Mathf.Max(4, labelThing.arrowY + oy);
                labelRect = new RectInt(cx - 8, ty + ab - 2, 16, 16);
                Ui.Arrow(c, cx, ty + ab, labelRect.Contains(hover));
                c.TextOutlined(u.F10, labelThing.name, cx, ty + ab - 14, Pal.White, 1);
            }
            if (ly.exit.y + oy > -40 && ly.exit.y + oy < Ui.SH + 20)
            {
                int ay = Mathf.Max(64, ly.exit.y + oy + 30);
                Ui.ExitArrow(c, ly.exit.x + ox, ay, 0, 2);
                c.TextOutlined(u.F10, Lang.T("Về Phường Bến Mới"), ly.exit.x + ox + 26, ay - 6, Pal.WallYLight, 0);
            }

            // bản đồ nhỏ góc phải: khung đang nhìn, chấm phế liệu, chấm mình
            int mw = 96, mh = mw * ly.h / ly.w, mx0 = Ui.SW - mw - 8, my0 = 8;
            c.Fill(mx0 - 2, my0 - 2, mw + 4, mh + 4, Pal.Outline);
            for (int j = 0; j < mh; j++)
                for (int i = 0; i < mw; i++)
                    c.Put(mx0 + i, my0 + j, bg.px[(j * ly.h / mh) * bg.w + i * ly.w / mw]);
            int vx0 = mx0 + camX * mw / ly.w, vy0 = my0 + camY * mh / ly.h, vw = Ui.SW * mw / ly.w, vh = Ui.SH * mh / ly.h;
            c.Fill(vx0, vy0, vw, 1, Pal.White); c.Fill(vx0, vy0 + vh, vw, 1, Pal.White);
            c.Fill(vx0, vy0, 1, vh, Pal.White); c.Fill(vx0 + vw, vy0, 1, vh + 1, Pal.White);
            foreach (var l in SongLau.loot) c.Fill(mx0 + l.x * mw / ly.w - 1, my0 + l.y * mh / ly.h - 1, 2, 2, l.id == "tien" ? Pal.WallYLight : Pal.OrangeLight);
            if (((int)(t * 4)) % 2 == 0) c.Fill(mx0 + (int)x * mw / ly.w - 1, my0 + (int)y * mh / ly.h - 1, 3, 3, Pal.Red);

            c.TextOutlined(u.F12, Lang.T("Bãi Sông Lau"), Ui.SW / 2, 8, Pal.White, 1);
            u.StatsPanel(g, 6, 6);
        }

        // ảnh câu cá vẽ cần chĩa sang phải: phao nằm bên trái người thì lật ảnh cho cần chĩa về phía phao
        bool RodLeft => Lay.bobber.x < x;

        void DrawMe(Canvas32 c, int ox, int oy)
        {
            int fr = animT > 0 ? (int)(animT * 8) % 4 : 1;
            int px = Mathf.RoundToInt(x) + ox, py = Mathf.RoundToInt(y) + oy;
            // hoạt cảnh (art/final/anim/shipper-act): câu cá lắc cần, cá cắn thì giật; nhặt đồ / hái rau chạy 4 frame
            string act = null;
            if (Fishing || AtDock && animT == 0 && SongLau.rod > 0)
            {
                if (frod == null) frod = new FishRod(g, FishBook.RIVER);
                frod.Draw(curU, new Vector2Int(px, py), new Vector2Int(Lay.bobber.x + ox, Lay.bobber.y + oy), PS, !RodLeft, false);
                return;
            }
            if (actT > 0) act = actName + "-" + Mathf.Min(3, (int)((1 - actT / ACT_LEN) * 4));
            if (act != null && Art.Has("anim/shipper-act/" + act))
            {
                TopView.Shadow(c, px, py, 11);
                TopView.Blit(c, Art.Img("anim/shipper-act/" + act), px, py, PS, act.StartsWith("fish") && RodLeft);
            }
            else TopView.Person(c, "shipper", dir, fr, px, py, PS);
        }

        static readonly Dictionary<string, Img> propImg = new Dictionary<string, Img>();
        const float ACT_LEN = .5f;
        float actT; string actName;
        void Act(string n) { actName = n; actT = ACT_LEN; }

        // vẽ sprite cảnh (px 1x, phóng PS), chân ở (x, feet). Trả false nếu thiếu ảnh.
        static bool Spr(Canvas32 c, string path, int x, int feet)
        {
            if (!propImg.TryGetValue(path, out var im)) propImg[path] = im = Art.Has(path) ? Art.Img(path) : null;
            if (im == null) return false;
            TopView.Blit(c, im, x, feet, PS);
            return true;
        }

        void DrawProp(Canvas32 c, Layout.Prop pr, int ox, int oy, float t)
        {
            int px = pr.x + ox, py = pr.y + oy;
            if (px < -140 || px > Ui.SW + 140 || py < -20 || py > Ui.SH + 160) return;
            if (pr.img.EndsWith("/reeds")) { Reeds(c, px, py, t, pr.x); return; }
            string path = pr.img;
            var trs = Lay.trees;
            for (int i = 0; i < trs.Count; i++)
                if (trs[i].x == pr.x && trs[i].y == pr.y && SongLau.TreeRipe(g, i) && Art.Has(path + "-ripe")) path += "-ripe"; // xoài chín
            if (!propImg.TryGetValue(path, out var im)) propImg[path] = im = Art.Has(path) ? Art.Img(path) : null;
            if (im == null) return;
            bool flat = path.Contains("lily") || path.Contains("loot") || path.Contains("/lz/") || path.Contains("tree-mango"); // ảnh LimeZu có sẵn bóng
            if (!flat) TopView.Shadow(c, px + 2, py, im.w * PS / 3);
            TopView.Blit(c, im, px, py, PS);
        }

        // khóm lau sậy vẽ bằng code (theo bảng màu), ngọn bông lay theo gió
        static void Reeds(Canvas32 c, int px, int py, float t, int seed)
        {
            for (int k = 0; k < 9; k++)
            {
                int h = 26 + (seed * 7 + k * 13) % 18;
                int bx = px - 18 + k * 4 + (seed + k) % 3;
                float sway = Mathf.Sin(t * 1.6f + k * .7f + seed * .01f) * 3;
                for (int j = 0; j < h; j += 2)
                {
                    int sx = bx + Mathf.RoundToInt(sway * j / h);
                    c.Fill(sx - 1, py - j - 2, 4, 2, Pal.Outline);
                    c.Fill(sx, py - j - 2, 2, 2, j < h / 3 ? Pal.LeafDark : Pal.Leaf);
                }
                if (k % 2 == 0)
                {
                    int tx = bx + Mathf.RoundToInt(sway);
                    // bông lau: chùm nhỏ thuôn, nghiêng theo gió
                    int lean = sway > 1 ? 2 : sway < -1 ? -2 : 0;
                    c.Fill(tx - 2 + lean, py - h - 8, 6, 8, Pal.Outline);
                    c.Fill(tx + lean, py - h - 6, 2, 6, new Color32(0xf5, 0xcf, 0xa8, 255));
                    c.Fill(tx + lean, py - h - 6, 2, 2, Pal.White);
                }
            }
            for (int k = 0; k < 4; k++) c.Fill(px - 16 + k * 9, py - 6, 6, 6, Pal.LeafDark); // gốc rậm
        }

        // mặt nước lấp lánh: vài vệt sáng chớp tắt trên ô nước đang thấy
        void Glints(Canvas32 c, float t)
        {
            if (walk == null) return;
            int step = 12, phase = (int)(t * 3);
            for (int sy = -(camY % step); sy < Ui.SH; sy += step)
                for (int sx = -(camX % step); sx < Ui.SW; sx += step)
                {
                    int wx = sx + camX, wy = sy + camY;
                    int mx = wx / Lay.mask, my = wy / Lay.mask;
                    if (mx < 0 || my < 0 || mx >= walk.w || my >= walk.h || walk.px[my * walk.w + mx].r >= 128) continue;
                    int hsh = ((wx / step) * 73856093) ^ ((wy / step) * 19349663) ^ (phase * 83492791);
                    if ((hsh & 31) != 0) continue;
                    c.Fill(sx, sy, 6, 2, Pal.Glass);
                    c.Fill(sx + 2, sy - 2, 2, 2, Pal.White);
                }
        }

        static readonly Color32 SoilEdge = Pal.Outline, SoilFill = new Color32(0x6b, 0x41, 0x30, 255),
            SoilLight = new Color32(0xa5, 0x6b, 0x4b, 255), SoilDark = new Color32(0x6e, 0x2e, 0x26, 255);

        // ô đất xới: viền tối, mặt nâu, 2 rãnh
        static void Soil(Canvas32 c, int x, int y, int w, int h)
        {
            c.Fill(x, y, w, h, SoilEdge);
            c.Fill(x + 2, y + 2, w - 4, h - 4, SoilFill);
            c.Fill(x + 2, y + 2, w - 4, 2, SoilLight);
            c.Fill(x + 4, y + h / 3 + 1, w - 8, 2, SoilDark);
            c.Fill(x + 4, y + 2 * h / 3 + 1, w - 8, 2, SoilDark);
        }

        // cây vẽ bằng chuỗi 10x10, mỗi điểm PS x PS (cùng cỡ điểm với người). Gốc ở giữa đáy (bx, by).
        static readonly string[] Sprout = { "..........", "..........", "..........", "..........", "..........",
            "..oo..oo..", ".ollooglo.", "..ooggoo..", "....oo....", ".........." };
        static readonly string[] Young = { "..........", "..........", "....oo....", "..oolgoo..", ".olglggglo",
            ".oglggggo.", "..oggGgo..", "...oGGo...", "....oo....", ".........." };
        static readonly Dictionary<string, string[]> Ripe = new Dictionary<string, string[]>
        {
            ["rau-muong"] = new[] { ".o..o..o..", "olooglolo.", "oglgglggo.", ".oggglggo.", "olgglgglgo",
                "ogglgggGgo", ".oGggggGo.", "..oGGGGo..", "...oooo...", ".........." },
            ["cai"] = new[] { "..........", "...oooo...", "..ollllo..", ".olllclllo", "olcllllclo",
                "oglcllclgo", "ogglcclggo", ".oggllggo.", "..oGGGGo..", "...oooo..." },
            ["ca-chua"] = new[] { "..........", "...oooo...", "..ogglgo..", ".ogrrgggo.", "oglrRgrrgo",
                "ogggglrRgo", "orRgggggo.", "orrGgrrGo.", ".oGGGorRo.", "..oooo.oo." },
            ["kho-qua"] = new[] { "..........", "..oooooo..", ".ogglgglo.", "oglggGgglo", ".ooGgggoo.",
                ".opo.oopo.", ".opo.opco.", ".oco.opo..", ".opo..oo..", "..o......." },
        };

        static Color32 PlantCol(char ch) => ch switch
        {
            'o' => Pal.Outline, 'g' => Pal.Leaf, 'G' => Pal.LeafDark, 'l' => Pal.LeafLight,
            'c' => new Color32(0xe9, 0xe6, 0xdf, 255), 'r' => Pal.Red, 'R' => new Color32(0xec, 0x6a, 0x50, 255),
            'p' => Pal.LeafLight, _ => Pal.Leaf,
        };

        static void Plant(Canvas32 c, string id, int stage, int bx, int by)
        {
            if (Spr(c, "props/river/crop-" + id + "-" + stage, bx, by + 1)) return; // sprite Gemini (art/raw/props/river/crops_v1.png)
            var px = stage == 0 ? Sprout : stage == 1 ? Young : Ripe.TryGetValue(id, out var r) ? r : Young;
            int x0 = bx - 5 * PS, y0 = by - 10 * PS;
            for (int j = 0; j < 10; j++)
                for (int i = 0; i < 10; i++)
                {
                    char ch = px[j][i];
                    if (ch != '.') c.Fill(x0 + i * PS, y0 + j * PS, PS, PS, PlantCol(ch));
                }
        }

        static void Line(Canvas32 c, int x0, int y0, int x1, int y1, Color32 col)
        {
            int n = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= n; i++) c.Put(x0 + (x1 - x0) * i / Mathf.Max(1, n), y0 + (y1 - y0) * i / Mathf.Max(1, n), col);
        }

        static void Outline(Canvas32 c, RectInt r, Color32 col)
        {
            c.Fill(r.x - 2, r.y - 2, r.width + 4, 2, col); c.Fill(r.x - 2, r.yMax, r.width + 4, 2, col);
            c.Fill(r.x - 2, r.y, 2, r.height, col); c.Fill(r.xMax, r.y, 2, r.height, col);
        }
    }
}
