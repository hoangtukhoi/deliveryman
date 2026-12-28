// Đi chợ, nấu ăn (PLAN_DOISONG.md mục 7, 8).
// Chợ sáng 5–11h: mỗi ngày mỗi món có số lượng, giá dao động ±20%, một món hời -30%.
// Nấu ở bếp phòng trọ: bỏ 1–4 nguyên liệu vào nồi, khớp đúng bộ trong data/cooking.json thì ra món có tên, không thì ra món thất bại.
// 1 nồi = 2 phần. Canh lửa 3 giây: Ngon / Được / Khét. Sổ tay ghi món đã nấu được.
// Nấu nhiều nồi một lượt (món đã biết), bấm món trong hàng "Nấu được ngay" hoặc sổ tay là tự bỏ đủ nguyên liệu.
// Đồ tươi để qua đêm thì ôi (chưa có thùng xốp, tủ lạnh); món đã nấu để qua ngày cũng ôi.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Recipe
    {
        public string id, name, type, buff;
        public List<string> items = new List<string>();
        public float full, hp;
        public string Icon => Icons.Has("d-" + id) ? "d-" + id : type == Lang.T("Canh") ? "mon-canh" : "mon-canh";
    }

    public class Dish { public string rid; public int q, day, n; } // q: 0 khét, 1 được, 2 ngon; rid "fail" = món thất bại

    public static class Kitchen
    {
        public const int MARKET_OPEN = 5, MARKET_CLOSE = 11, POT = 4, COOK_MIN = 30, POTS = 20; // POTS: nấu nhiều nhất bao nhiêu nồi một lượt
        public static string[] QName => _QName.V;
        static readonly Tr<string[]> _QName = new Tr<string[]>(() => new string[] { Lang.T("Khét"), Lang.T("Được"), Lang.T("Ngon") });
        static readonly float[] QMul = { .6f, 1f, 1.2f }, QHp = { -3, 0, 3 };

        public static readonly List<Recipe> recipes = new List<Recipe>();
        public static readonly List<Dish> dishes = new List<Dish>();
        public static readonly HashSet<string> known = new HashSet<string>();
        public static int boxLv; // 0 chưa có, 1 thùng xốp, 2 tủ lạnh (mua ở Tạp hóa Bảy; giai đoạn E chuyển qua shop gia dụng ở thị trấn)
        public static string[] BoxName => _BoxName.V;
        static readonly Tr<string[]> _BoxName = new Tr<string[]>(() => new string[] { "", Lang.T("Thùng xốp đá"), Lang.T("Tủ lạnh cũ") });
        public static string FurnDesc(int lv) => lv == 1 ? Lang.T("Chở về phòng trọ. Đồ tươi giữ thêm 1 đêm, rau giữ 2 đêm.") : Lang.T("Chở về phòng trọ. Đồ tươi giữ 3 đêm, rau 4 đêm, món nấu rồi để được tới mai.");

        // chợ hôm nay: chỉ số trong Bag.Defs -> (còn bao nhiêu, giá)
        static readonly Dictionary<int, (int stock, int price)> market = new Dictionary<int, (int, int)>();
        static int bargain = -1, planDay = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { recipes.Clear(); Reset(); }

        public static void Reset() { dishes.Clear(); known.Clear(); market.Clear(); bargain = -1; planDay = -1; boxLv = 0; }

        public static void Load()
        {
            if (recipes.Count > 0) return;
            var ta = Resources.Load<TextAsset>("Data/cooking");
            if (ta == null) { Debug.LogWarning(Lang.T("Thiếu Resources/Data/cooking.json")); return; }
            foreach (var o in MiniJson.L(Lang.Json(ta.text), "recipes") ?? new List<object>())
            {
                var r = new Recipe { id = MiniJson.S(o, "id"), name = MiniJson.S(o, "name"), type = MiniJson.S(o, "type"), buff = MiniJson.S(o, "buff"),
                    full = (float)MiniJson.N(o, "full"), hp = (float)MiniJson.N(o, "hp") };
                foreach (var it in MiniJson.L(o, "items") ?? new List<object>()) r.items.Add(it as string);
                r.items.Sort(string.CompareOrdinal);
                recipes.Add(r);
            }
        }

        public static Recipe Get(string id) { Load(); return recipes.Find(r => r.id == id); }

        // nồi (mã nguyên liệu) khớp công thức nào; null = thất bại
        public static Recipe Match(List<string> pot)
        {
            Load();
            var s = new List<string>(pot);
            s.Sort(string.CompareOrdinal);
            foreach (var r in recipes)
                if (r.items.Count == s.Count && r.items.TrueForAll(x => s.Contains(x)) && new HashSet<string>(s).Count == s.Count) return r;
            return null;
        }

        // ---------- chợ ----------
        public static void Plan(int day)
        {
            if (planDay == day) return;
            planDay = day;
            market.Clear();
            var rng = new System.Random(day * 7919 + 17);
            var fresh = new List<int>();
            for (int i = 0; i < Bag.Defs.Length; i++) if (Bag.Defs[i].Fresh) fresh.Add(i);
            bargain = fresh[rng.Next(fresh.Count)];
            foreach (int i in fresh)
            {
                float f = .8f + (float)rng.NextDouble() * .4f;
                if (i == bargain) f = .7f;
                int price = Mathf.Max(1000, Mathf.RoundToInt(Bag.Defs[i].price * f / 1000f) * 1000);
                market[i] = (6 + rng.Next(10), price); // đủ cho người nấu nhiều nồi
            }
        }

        public static void Market(Game g)
        {
            float h = g.Hour % 24;
            if (h < MARKET_OPEN || h >= MARKET_CLOSE) { g.ui.Toast(Lang.T("Chợ sáng họp ") + MARKET_OPEN + "h–" + MARKET_CLOSE + Lang.T("h, giờ dọn hàng hết rồi")); return; }
            Plan(g.day);
            g.ui.minigame = new GridShop(g, Lang.T("Chợ Bến Mới · chợ sáng"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                foreach (var kv in market)
                {
                    int i = kv.Key;
                    var d = Bag.Defs[i];
                    var (stock, price) = kv.Value;
                    string note = stock == 0 ? Lang.T("Hết hàng rồi") : Lang.T("Còn ") + stock + Lang.T(" phần") + (i == bargain ? Lang.T(" · HỜI hôm nay -30%") : price > d.price ? Lang.T(" · hôm nay mắc") : price < d.price ? Lang.T(" · hôm nay rẻ") : "");
                    l.Add(new GridItem
                    {
                        icon = d.id, name = d.name + (i == bargain ? Lang.T(" (hời)") : ""), desc = d.desc + ". " + note + "." + Keep(d), price = price, off = stock == 0, most = () => Mathf.Min(market[i].stock, Bag.MaxBuy(g, i, price)),
                        many = q =>
                        {
                            if (market[i].stock < q) return Lang.T("Hết hàng rồi");
                            string e = Bag.BuyAt(g, i, price, q);
                            if (e != null) return e;
                            market[i] = (market[i].stock - q, price);
                            g.dayS.food += price * q;
                            g.ui.Toast(Lang.T("Mua ") + (q > 1 ? q + " " : "") + d.name.ToLower() + Lang.T(", bỏ vào túi"));
                            return null;
                        }
                    });
                }
                return l;
            });
        }

        static string Keep(BagDef d) => !d.Fresh ? "" : d.kind == "dam" ? (boxLv == 0 ? Lang.T(" Đồ tươi: nấu trong ngày, để qua đêm là ôi.") : boxLv == 1 ? Lang.T(" Thùng xốp giữ được 1 đêm.") : Lang.T(" Tủ lạnh giữ được 3 đêm.")) : (boxLv == 0 ? Lang.T(" Rau để được tới mai.") : boxLv == 1 ? Lang.T(" Thùng xốp giữ được 2 đêm.") : Lang.T(" Tủ lạnh giữ được 4 đêm."));

        // bản giờ thật: hạn giữ đồ tính theo ngày thật (1 ngày thật ≈ 4 ngày phố), mua sáng tối mở lại không hư sạch
        static int Span(Game g, int keep) => RealTime.On && !g.challenge ? keep * 4 + 3 : keep;

        // ---------- sáng ra: đồ để lâu bị ôi ----------
        public static string NewDay(Game g)
        {
            var gone = new List<string>();
            for (int i = 0; i < Bag.Defs.Length; i++)
            {
                var d = Bag.Defs[i];
                if (!d.Fresh || Bag.n[i] == 0) continue;
                int keep = d.kind == "dam" ? (boxLv == 0 ? 0 : boxLv == 1 ? 1 : 3) : (boxLv == 0 ? 1 : boxLv == 1 ? 2 : 4);
                if (g.day - Bag.day[i] > Span(g, keep)) { gone.Add(d.name.ToLower()); Bag.n[i] = 0; }
            }
            int keepDish = boxLv >= 2 ? 1 : 0;
            for (int k = dishes.Count - 1; k >= 0; k--)
                if (g.day - dishes[k].day > Span(g, keepDish)) { gone.Add(DishName(dishes[k]).ToLower()); dishes.RemoveAt(k); }
            return gone.Count == 0 ? null : Lang.T("Để qua đêm bị ôi, phải bỏ: ") + string.Join(", ", gone);
        }

        // ---------- món đã nấu ----------
        public static string DishName(Dish d) => d.rid == "fail" ? Lang.T("Món thất bại") : (Get(d.rid)?.name ?? d.rid);
        public static string DishIcon(Dish d) => d.rid == "fail" ? (Icons.Has("d-khet") ? "d-khet" : "mon-hong") : (Get(d.rid)?.Icon ?? "mon-canh");

        public static string DishDesc(Dish d)
        {
            if (d.rid == "fail") return Lang.T("Nấu hỏng. Ăn vào dễ đau bụng, mất sức khỏe.");
            var r = Get(d.rid);
            if (r == null) return "";
            string s = QName[d.q] + " · +" + Mathf.RoundToInt(r.full * QMul[d.q]) + Lang.T(" no");
            float hp = r.hp + QHp[d.q];
            if (hp != 0) s += ", " + (hp > 0 ? "+" : "") + Mathf.RoundToInt(hp) + Lang.T(" sức khỏe");
            return s + (r.buff != null ? ", " + Food.BuffName(r.buff) : "") + Lang.T(" · nấu ngày ") + d.day;
        }

        public static string StoreDish(Game g, string rid, int q, int k)
        {
            if (k > DishRoom(g, rid, q)) return Lang.T("Túi đầy ") + Bag.slots + Lang.T(" ô, không cất được");
            var d = dishes.Find(x => x.rid == rid && x.q == q && x.day == g.day);
            if (d == null) dishes.Add(d = new Dish { rid = rid, q = q, day = g.day });
            d.n += k;
            return null;
        }

        // còn cất thêm được bao nhiêu phần món này (nấu hôm nay, cùng độ ngon thì chồng chung ô)
        public static int DishRoom(Game g, string rid, int q)
        {
            int n = dishes.Find(x => x.rid == rid && x.q == q && x.day == g.day)?.n ?? 0;
            return Mathf.Max(0, (Bag.Cells(n) + Bag.FreeCells) * Bag.STACK - n);
        }

        // với đồ trong túi thì nấu được món này mấy nồi
        public static int PotsOf(Recipe r)
        {
            int m = POTS;
            foreach (var id in r.items) { int i = Bag.Find(id); m = Mathf.Min(m, i < 0 ? 0 : Bag.n[i]); }
            return m;
        }

        public static string Eat(Game g, string rid, int q)
        {
            if (rid == "fail")
            {
                string e0 = Needs.Eat(10);
                if (e0 != null) return e0;
                Needs.Hurt(8); Needs.stomach = Mathf.Max(Needs.stomach, 6);
                g.ui.Toast(Lang.T("Ăn món thất bại... bụng bắt đầu quặn lên. -8 sức khỏe, đau bụng."));
                Sfx.Play("lose");
                return null;
            }
            var r = Get(rid);
            if (r == null) return Lang.T("Lỗi dữ liệu món ") + rid;
            string e = Needs.Eat(r.full * QMul[q], Mathf.Max(0, r.hp + QHp[q]), r.buff);
            if (e != null) return e;
            if (r.hp + QHp[q] < 0) Needs.Hurt(-(r.hp + QHp[q]));
            if (r.items.Contains("migoi")) Needs.Noodle(g, false);
            if (g.home != null && Town.Has("ban-ghe")) Needs.full = Mathf.Min(100, Needs.full + 5); // ngồi bàn ăn
            g.Skip(15);
            Sfx.Play("pick");
            g.ui.Toast(Lang.T("Ăn ") + r.name.ToLower() + " (" + QName[q].ToLower() + Lang.T("). Độ no ") + Mathf.RoundToInt(Needs.full));
            return null;
        }

        // giá bán một phần: tiền nguyên liệu của nồi (2 phần) chia đôi, nhân theo độ ngon; món hỏng không ai mua
        static readonly float[] QSell = { .7f, 1.5f, 2f };
        public static int DishValue(Dish d)
        {
            var r = Get(d.rid);
            if (r == null) return 0;
            float cost = 0;
            foreach (var id in r.items) { int i = Bag.Find(id); if (i >= 0) cost += Bag.Defs[i].price / (float)Bag.Defs[i].per; }
            return Mathf.Max(5000, Mathf.RoundToInt(cost / 2 * QSell[d.q] * (Season.IsDish(d.rid) ? 1.5f : 1) / 1000f) * 1000);
        }

        // món đã nấu trong túi, để bán ở cửa hàng (cùng thứ tự với DishItems)
        public static List<GridItem> SellDishItems(Game g)
        {
            var l = new List<GridItem>();
            foreach (var d in dishes)
            {
                var dd = d;
                int v = DishValue(d);
                l.Add(new GridItem
                {
                    icon = DishIcon(d), name = DishName(d), count = d.n, price = v, off = v <= 0, verb = Lang.T("Bán"), most = () => dd.n,
                    desc = v <= 0 ? Lang.T("Món hỏng, không ai mua đâu.") : Lang.T("Món nhà nấu, bán ") + Data.K(v) + Lang.T(" một phần. ") + DishDesc(d),
                    many = v <= 0 ? null : (Func<int, string>)(q =>
                    {
                        q = Mathf.Min(q, dd.n);
                        if (q <= 0) return Lang.T("Hết món này rồi");
                        if ((dd.n -= q) <= 0) dishes.Remove(dd);
                        g.money += v * q; g.dayS.bonus += v * q;
                        Sfx.Play("cash");
                        g.ui.Toast(Lang.T("Bán ") + (q > 1 ? q + " " : "") + DishName(dd).ToLower() + ": +" + Data.K(v * q));
                        return null;
                    }),
                });
            }
            return l;
        }

        public static List<GridItem> DishItems(Game g)
        {
            var l = new List<GridItem>();
            foreach (var d in dishes)
            {
                var dd = d;
                l.Add(new GridItem
                {
                    icon = DishIcon(d), name = DishName(d), desc = DishDesc(d), count = d.n,
                    act = () => { string e = Eat(g, dd.rid, dd.q); if (e != null) return e; if (--dd.n <= 0) dishes.Remove(dd); return null; }
                });
            }
            return l;
        }

        // ---------- lưu ----------
        public static void Export(SaveData s)
        {
            s.dishes = new List<string>();
            foreach (var d in dishes) s.dishes.Add(d.rid + "|" + d.q + "|" + d.day + "|" + d.n);
            s.known = new List<string>(known);
            s.boxLv = boxLv;
        }

        public static void Import(SaveData s)
        {
            dishes.Clear(); known.Clear();
            if (s.dishes != null)
                foreach (var t in s.dishes)
                {
                    var p = t.Split('|');
                    if (p.Length == 4) dishes.Add(new Dish { rid = p[0], q = int.Parse(p[1]), day = int.Parse(p[2]), n = int.Parse(p[3]) });
                }
            if (s.known != null) foreach (var k in s.known) known.Add(k);
            boxLv = s.boxLv;
        }
    }

    // Bếp: chọn nguyên liệu bỏ vào nồi, canh lửa, ra món. Có sổ tay món ăn.
    public class CookScreen : IMinigame
    {
        const int SLOT = 40, COLS = 6;
        int cur = -1; // nguyên liệu đang trỏ bằng phím mũi tên (-1: chưa dùng phím)
        readonly Game g;
        readonly List<string> pot = new List<string>();
        int state; // 0 chọn đồ, 1 canh lửa, 2 ra món
        bool book; int page;
        int frames;
        float flameT;
        Recipe result;
        int quality;
        RectInt bCook, bBook, bClose, bSkip, bEat, bStore;
        readonly List<(RectInt r, int i)> ingRects = new List<(RectInt, int)>();
        readonly List<RectInt> potRects = new List<RectInt>();
        public bool startFlame; // Shot.cs
        readonly Qty pots = new Qty(); // số nồi nấu một lượt
        int made; bool dump;           // số phần vừa nấu ra; túi đầy, bấm lần nữa là đổ bỏ
        public int TestMany(Recipe r, int k) // Shot.SelfTest: nấu k nồi rồi cất hết, trả về số phần ra
        {
            Fill(r); pots.Update(MaxPots(), 0, false); pots.n = k; Cook(); flameT = .5f / 1.6f; StopFlame(); int m = made;
            Store(new Dish { rid = result.id, q = quality }); return m;
        }
        public void ShotPots(int q) { shotPots = q; } int shotPots;

        public CookScreen(Game g) { this.g = g; }

        // Shot.cs: dựng sẵn nồi / canh lửa / ra món / sổ tay
        public void Test(string stage, params string[] items)
        {
            pot.AddRange(items);
            if (stage == "book") book = true;
            if (stage == "flame" || stage == "result") { Cook(); flameT = .55f / 1.6f; }
            if (stage == "flame") startFlame = true;
            if (stage == "result") { state = 2; quality = 2; if (result != null) Kitchen.known.Add(result.id); }
        }

        int Need(string id) { int k = 0; foreach (var p in pot) if (p == id) k++; return k; } // mỗi nồi cần mấy cái
        int Left(int i) => Bag.n[i] - Need(Bag.Defs[i].id) * pots.n;

        // nhiều nhất mấy nồi: theo nguyên liệu; món chưa biết thì nấu thử 1 nồi trước cho khỏi phí
        int MaxPots()
        {
            var m = pot.Count > 0 ? Kitchen.Match(pot) : null;
            return m == null || !Kitchen.known.Contains(m.id) ? 1 : Mathf.Max(1, Kitchen.PotsOf(m));
        }

        // bấm món đã biết: tự bỏ đủ nguyên liệu vô nồi
        void Fill(Recipe r)
        {
            if (Kitchen.PotsOf(r) == 0)
            {
                var miss = r.items.FindAll(id => Bag.n[Bag.Find(id)] <= 0).ConvertAll(id => Bag.Defs[Bag.Find(id)].name.ToLower());
                g.ui.Toast(Lang.T("Còn thiếu: ") + string.Join(", ", miss)); Sfx.Play("click", .6f, .7f); return;
            }
            pot.Clear(); pot.AddRange(r.items); pots.n = 1; book = false; Sfx.Play("pick", .6f);
        }

        public void Key(int n)
        {
            if (state == 1 && (n == -1 || n == -2)) StopFlame();
            else if (state == 0 && n == -2 && cur >= 0 && cur < ingRects.Count) Add(ingRects[cur].i); // Space: bỏ nguyên liệu đang trỏ vô nồi
            else if (state == 0 && n == -1) Cook();
        }

        void Add(int i)
        {
            if (pot.Count >= Kitchen.POT) { g.ui.Toast(Lang.T("Nồi nhỏ, bỏ tối đa ") + Kitchen.POT + Lang.T(" thứ")); return; }
            if (Bag.n[i] - Need(Bag.Defs[i].id) <= 0) return;
            pots.n = 1;
            pot.Add(Bag.Defs[i].id);
            Sfx.Play("click");
        }

        void Cook()
        {
            if (pot.Count == 0) { g.ui.Toast(Lang.T("Nồi trống trơn, bỏ gì vô đã")); return; }
            int k = Mathf.Clamp(pots.n, 1, MaxPots());
            foreach (var id in pot) { int i = Bag.Find(id); Bag.n[i] = Mathf.Max(0, Bag.n[i] - k); }
            made = k * 2; dump = false;
            result = Kitchen.Match(pot);
            pot.Clear();
            g.Skip(Minutes(k)); pots.n = 1;
            state = 1; flameT = 0;
            Sfx.Play("select");
        }

        // nồi đầu 30 phút, mỗi nồi thêm 5 phút (nấu chung một lượt)
        static float Minutes(int k) => (Kitchen.COOK_MIN + (k - 1) * 5) * Town.CookMul;

        float Needle => Mathf.PingPong(flameT * 1.6f, 1f);

        void StopFlame(bool skip = false)
        {
            float d = Mathf.Abs(Needle - .5f);
            quality = skip || flameT >= 3 ? 1 : d < .1f ? 2 : d < .3f ? 1 : 0;
            if (result == null) quality = 1;
            if (result != null) { Kitchen.known.Add(result.id); Life.Mark("nau"); }
            state = 2;
            Sfx.Play(result == null ? "lose" : quality == 2 ? "win" : "pick");
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            var c = u.c;
            var mp = Inp.Mouse2;
            bool click = frames > 1 && Inp.Click;
            int was = state; // cú bấm nút Nấu không được tính luôn là cú dừng kim
            if (frames > 1 && Inp.Down(K.Esc) && state == 0) { g.ui.minigame = null; return; }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 150));

            // ----- trái: nguyên liệu trong túi -----
            int lx = 24, ly = 34, lw = COLS * SLOT + 32, lh = 292;
            GridShop.Wood(c, lx, ly, lw, lh);
            c.TextOutlined(u.F12, Lang.T("Nguyên liệu trong túi"), lx + 12, ly + 6, Pal.White, 0);
            int nIng = 0;
            for (int i = 0; i < Bag.Defs.Length; i++) if (Bag.Defs[i].kind != null && Bag.n[i] > 0) nIng++;
            if (state == 0 && nIng > 0 && frames > 1) // phím mũi tên trỏ nguyên liệu
            {
                int c0 = cur < 0 ? 0 : cur;
                if (Inp.Down(K.Right)) { cur = cur < 0 ? 0 : (c0 + 1) % nIng; Sfx.Play("click"); }
                if (Inp.Down(K.Left)) { cur = cur < 0 ? 0 : (c0 + nIng - 1) % nIng; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { cur = cur < 0 ? 0 : Mathf.Min(nIng - 1, c0 + COLS); Sfx.Play("click"); }
                if (Inp.Down(K.Up)) { cur = cur < 0 ? 0 : Mathf.Max(0, c0 - COLS); Sfx.Play("click"); }
            }
            if (cur >= nIng) cur = nIng - 1;
            ingRects.Clear();
            int k = 0;
            for (int i = 0; i < Bag.Defs.Length; i++)
            {
                var d = Bag.Defs[i];
                if (d.kind == null || Bag.n[i] == 0) continue;
                var r = new RectInt(lx + 16 + k % COLS * SLOT, ly + 32 + k / COLS * SLOT, SLOT - 2, SLOT - 2);
                ingRects.Add((r, i));
                bool hv = (r.Contains(mp) || k == cur) && state == 0;
                GridShop.Slot(c, r, hv);
                Icons.Draw(u, d.id, d.name, r.x + 3, r.y + 3);
                int left = Left(i);
                if (left <= 0) c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Pal.A(Pal.Outline, 150));
                if (left > 0) c.TextOutlined(u.F10, left.ToString(), r.xMax - 3, r.yMax - 14, Pal.White, 2);
                if (hv) c.TextOutlined(u.F10, d.name + (d.kind == "spice" ? Lang.T(" (còn ") + left + Lang.T(" lần)") : ""), lx + 14, ly + lh - 46, Pal.WallYLight, 0);
                if (hv && click) Add(i);
                k++;
            }
            if (k == 0) c.TextOutlined(u.F10, Lang.T("Túi không có nguyên liệu. Đi chợ sáng hoặc tạp hóa mua nha."), lx + 14, ly + 40, Pal.White, 0);
            if (state == 0) c.TextOutlined(u.F10, Lang.T("Click (hoặc mũi tên + Space) để bỏ vô nồi"), lx + 14, ly + lh - 26, Pal.WallYLight, 0);

            // ----- phải: nồi hoặc sổ tay -----
            int rx = lx + lw + 10, ry = 34, rw = Ui.SW - 24 - rx, rh = 292;
            GridShop.Wood(c, rx, ry, rw, rh);
            if (book) DrawBook(u, rx, ry, rw, rh, mp, click);
            else DrawPot(u, rx, ry, rw, rh, mp, click, dt);

            if (state == 1) DrawFlame(u, dt, mp, click && was == 1);
            else if (state == 2) DrawResult(u, mp, click);
        }

        void DrawPot(Ui u, int x, int y, int w, int h, Vector2Int mp, bool click, float dt)
        {
            var c = u.c;
            if (pot.Count > 0) { if (shotPots > 0) pots.n = shotPots; pots.Update(MaxPots(), dt, state == 0 && frames > 1); } else { pots.n = 1; pots.Off(); }
            c.TextOutlined(u.F12, Lang.T("Nồi"), x + 12, y + 6, Pal.White, 0);
            c.Fill(x + 8, y + 24, w - 16, 1, new Color32(0xa3, 0x5a, 0x37, 255));
            // cái nồi: miệng nồi tối, 4 ô đồ bên trong
            int px = x + (w - (Kitchen.POT * 44 + 12)) / 2, py = y + 40;
            c.Fill(px, py, Kitchen.POT * 44 + 12, 56, Pal.Outline);
            c.Fill(px + 2, py + 2, Kitchen.POT * 44 + 8, 52, Pal.MetalLight);
            c.Fill(px + 4, py + 6, Kitchen.POT * 44 + 4, 46, Pal.AsphaltLight);
            potRects.Clear();
            for (int i = 0; i < Kitchen.POT; i++)
            {
                var r = new RectInt(px + 6 + i * 44, py + 10, 40, 40);
                potRects.Add(r);
                GridShop.Slot(c, r, r.Contains(mp) && i < pot.Count && state == 0);
                if (i >= pot.Count) continue;
                int bi = Bag.Find(pot[i]);
                Icons.Draw(u, pot[i], Bag.Defs[bi].name, r.x + 4, r.y + 4);
                if (state == 0 && click && r.Contains(mp)) { pot.RemoveAt(i); pots.n = 1; Sfx.Play("click"); return; }
            }
            // đoán món: chỉ hiện tên nếu đã có trong sổ tay
            string guess = Lang.T("Bỏ 1–4 thứ. Gia vị quyết định kiểu món.");
            if (pot.Count > 0)
            {
                var m = Kitchen.Match(pot);
                guess = m != null && Kitchen.known.Contains(m.id) ? Lang.T("Sẽ ra: ") + m.name : Lang.T("Chưa biết ra món gì, nấu thử 1 nồi coi sao");
            }
            c.TextOutlined(u.F10, guess, x + w / 2, py + 66, Pal.WallYLight, 1);
            c.TextOutlined(u.F10, pot.Count == 0 ? Lang.T("1 nồi = 2 phần") : Lang.T("Nấu ") + Mathf.RoundToInt(Minutes(pots.n)) + Lang.T(" phút · được ") + pots.n * 2 + Lang.T(" phần"), x + w / 2, py + 82, Pal.White, 1);

            // hàng món nấu được ngay với đồ trong túi: bấm là tự bỏ đủ vô nồi
            Kitchen.Load();
            var can = Kitchen.recipes.FindAll(r => Kitchen.known.Contains(r.id) && Kitchen.PotsOf(r) > 0);
            can.Sort((a, b) => Kitchen.PotsOf(b) - Kitchen.PotsOf(a));
            c.Fill(x + 8, y + 140, w - 16, 1, new Color32(0xa3, 0x5a, 0x37, 255));
            string head = can.Count == 0 ? Lang.T("Nấu được món nào thì lần sau hiện ở đây, bấm là nấu") : Lang.T("Nấu được ngay:");
            for (int i = 0; i < can.Count && i < 7; i++)
            {
                var r = new RectInt(x + 15 + i * SLOT, y + 160, SLOT - 2, SLOT - 2);
                bool hv = r.Contains(mp) && state == 0;
                GridShop.Slot(c, r, hv);
                Icons.Draw(u, can[i].Icon, can[i].name, r.x + 3, r.y + 3);
                c.TextOutlined(u.F10, "x" + Kitchen.PotsOf(can[i]), r.xMax - 3, r.yMax - 14, Pal.White, 2);
                if (hv) head = can[i].name + Lang.T(": đủ đồ nấu ") + Kitchen.PotsOf(can[i]) + Lang.T(" nồi");
                if (hv && click) { Fill(can[i]); return; }
            }
            c.TextOutlined(u.F10, u.Fit(u.F10, head, w - 28), x + 14, y + 144, Pal.WallYLight, 0);
            if (pot.Count > 0)
            {
                c.TextOutlined(u.F10, Lang.T("Số nồi"), x + 14, y + h - 83, Pal.White, 0);
                pots.Draw(u, x + w - 14 - Qty.W, y + h - 86, mp);
            }

            bCook = new RectInt(x + 14, y + h - 60, w - 28, 22);
            bool on = pot.Count > 0 && state == 0;
            if (on) u.Nine("button", bCook.x, bCook.y, bCook.width, bCook.height); else GridShop.WoodBtn(c, bCook, false);
            c.Text(u.F10, pots.n > 1 ? Lang.T("Nấu ") + pots.n + Lang.T(" nồi") : Lang.T("Nấu"), bCook.x + bCook.width / 2, bCook.y + 3, on ? (bCook.Contains(mp) ? Pal.WallYLight : Pal.White) : Pal.Concrete, 1);
            Buttons(u, x, y, w, h, mp, Lang.T("Sổ tay món ăn"));
            if (state == 0 && click && on && bCook.Contains(mp)) Cook();
            if (state == 0 && click) Clicks(mp);
        }

        void Buttons(Ui u, int x, int y, int w, int h, Vector2Int mp, string bookLabel)
        {
            var c = u.c;
            int bw = (w - 34) / 2;
            bBook = new RectInt(x + 14, y + h - 32, bw, 22);
            bClose = new RectInt(x + w - 14 - bw, y + h - 32, bw, 22);
            GridShop.WoodBtn(c, bBook, bBook.Contains(mp));
            GridShop.WoodBtn(c, bClose, bClose.Contains(mp));
            c.Text(u.F10, bookLabel, bBook.x + bw / 2, bBook.y + 3, Pal.White, 1);
            c.Text(u.F10, Lang.T("Đóng"), bClose.x + bw / 2, bClose.y + 3, Pal.White, 1);
        }

        void Clicks(Vector2Int mp)
        {
            if (bBook.Contains(mp)) { book = !book; Sfx.Play("click"); }
            else if (bClose.Contains(mp)) { g.ui.minigame = null; Sfx.Play("click"); }
        }

        void DrawBook(Ui u, int x, int y, int w, int h, Vector2Int mp, bool click)
        {
            var c = u.c;
            Kitchen.Load(); var rs = Kitchen.recipes;
            c.TextOutlined(u.F12, Lang.T("Sổ tay món ăn · ") + Kitchen.known.Count + "/" + rs.Count, x + 12, y + 6, Pal.White, 0);
            c.Fill(x + 8, y + 24, w - 16, 1, new Color32(0xa3, 0x5a, 0x37, 255));
            const int per = 22, rows = 11;
            int pages = (rs.Count + per - 1) / per; page = Mathf.Clamp(page, 0, Mathf.Max(0, pages - 1));
            int col = (w - 24) / 2;
            string tip = null;
            for (int j = 0; j < per; j++)
            {
                int i = page * per + j; if (i >= rs.Count) break;
                var r = rs[i];
                int tx = x + 12 + j / rows * col, ty = y + 30 + j % rows * 13;
                bool kn = Kitchen.known.Contains(r.id);
                string s = kn ? r.name : "??? (" + r.type.ToLower() + ", " + r.items.Count + Lang.T(" thứ)");
                var rr = new RectInt(tx, ty, col - 4, 13);
                if (kn && rr.Contains(mp)) tip = r.name + ": " + string.Join(" + ", r.items.ConvertAll(id => Bag.Defs[Bag.Find(id)].name.ToLower()));
                bool ready = kn && Kitchen.PotsOf(r) > 0; // đủ đồ thì chữ vàng, bấm là bỏ vô nồi
                if (kn && rr.Contains(mp)) { c.Fill(rr.x - 2, rr.y, rr.width, 13, Pal.A(Pal.White, 50)); if (click && state == 0) { Fill(r); return; } }
                c.TextOutlined(u.F10, u.Fit(u.F10, s, col - 6), tx, ty, ready ? Pal.WallYLight : kn ? Pal.White : Pal.A(Pal.White, 150), 0);
            }
            if (pages > 1)
            {
                var bPrev = new RectInt(x + w - 92, y + 5, 18, 16); var bNext = new RectInt(x + w - 30, y + 5, 18, 16);
                GridShop.WoodBtn(c, bPrev, bPrev.Contains(mp)); GridShop.WoodBtn(c, bNext, bNext.Contains(mp));
                c.Text(u.F10, "<", bPrev.x + 9, bPrev.y + 1, Pal.White, 1); c.Text(u.F10, ">", bNext.x + 9, bNext.y + 1, Pal.White, 1);
                c.TextOutlined(u.F10, (page + 1) + "/" + pages, x + w - 52, y + 6, Pal.White, 1);
                if (click && bPrev.Contains(mp)) { page = (page + pages - 1) % pages; Sfx.Play("click"); }
                if (click && bNext.Contains(mp)) { page = (page + 1) % pages; Sfx.Play("click"); }
            }
            tip = tip ?? Lang.T("Chữ vàng là đủ đồ nấu. Bấm vào món để bỏ vô nồi.");
            c.TextOutlined(u.F10, u.Fit(u.F10, tip, w - 24), x + 12, y + h - 50, Pal.WallYLight, 0);
            Buttons(u, x, y, w, h, mp, Lang.T("Về nồi"));
            if (state == 0 && click) Clicks(mp);
        }

        void DrawFlame(Ui u, float dt, Vector2Int mp, bool click)
        {
            var c = u.c;
            flameT += dt;
            int w = 300, h = 110, x = (Ui.SW - w) / 2, y = 120;
            GridShop.Wood(c, x, y, w, h);
            c.TextOutlined(u.F12, Lang.T("Canh lửa!"), x + w / 2, y + 8, Pal.White, 1);
            int bx = x + 20, by = y + 36, bw = w - 40;
            c.Fill(bx - 1, by - 1, bw + 2, 16, Pal.Outline);
            c.Fill(bx, by, bw, 14, Pal.RedLight);                                     // khét
            c.Fill(bx + (int)(bw * .2f), by, (int)(bw * .6f), 14, Pal.WallY);          // được
            c.Fill(bx + (int)(bw * .4f), by, (int)(bw * .2f), 14, Pal.Leaf);           // ngon
            int nx = bx + Mathf.RoundToInt(Needle * bw);
            c.Fill(nx - 1, by - 4, 3, 22, Pal.White); c.Fill(nx - 2, by - 5, 5, 2, Pal.Outline);
            c.TextOutlined(u.F10, Lang.T("Click (hoặc Space) khi kim vào ô xanh"), x + w / 2, by + 20, Pal.White, 1);
            bSkip = new RectInt(x + w / 2 - 45, y + h - 28, 90, 20);
            GridShop.WoodBtn(c, bSkip, bSkip.Contains(mp));
            c.Text(u.F10, Lang.T("Bỏ qua"), bSkip.x + 45, bSkip.y + 2, Pal.White, 1);
            if (startFlame) { startFlame = false; return; }
            if (flameT >= 3) StopFlame(true);
            else if (click) StopFlame(bSkip.Contains(mp));
        }

        void DrawResult(Ui u, Vector2Int mp, bool click)
        {
            var c = u.c;
            int w = 320, h = 150, x = (Ui.SW - w) / 2, y = 100;
            GridShop.Wood(c, x, y, w, h);
            var d = new Dish { rid = result?.id ?? "fail", q = quality, day = g.day, n = made };
            var ir = new RectInt(x + 16, y + 16, 40, 40);
            GridShop.Slot(c, ir, false);
            Icons.Draw(u, Kitchen.DishIcon(d), Kitchen.DishName(d), ir.x + 4, ir.y + 4);
            c.TextOutlined(u.F12, Kitchen.DishName(d) + (result != null ? " · " + Kitchen.QName[quality] : ""), x + 66, y + 16, result == null ? Pal.RedLight : Pal.White, 0);
            c.TextOutlined(u.F10, result == null ? Lang.T("Bộ này không thành món. Ăn vào dễ đau bụng.") : result.type + " · " + (Kitchen.known.Count) + Lang.T(" món trong sổ tay"), x + 66, y + 34, Pal.WallYLight, 0);
            { int ly = y + 48; foreach (var l in u.F10.Wrap(Kitchen.DishDesc(d), w - 82)) { c.TextOutlined(u.F10, l, x + 66, ly, Pal.White, 0); ly += 11; } }
            int bw = (w - 40) / 2;
            bEat = new RectInt(x + 14, y + h - 34, bw, 22);
            bStore = new RectInt(x + w - 14 - bw, y + h - 34, bw, 22);
            u.Nine("button", bEat.x, bEat.y, bw, 22);
            GridShop.WoodBtn(c, bStore, bStore.Contains(mp));
            c.Text(u.F10, Lang.T("Ăn 1, cất ") + (made - 1), bEat.x + bw / 2, bEat.y + 3, bEat.Contains(mp) ? Pal.WallYLight : Pal.White, 1);
            c.Text(u.F10, result == null ? Lang.T("Đổ bỏ") : dump ? Lang.T("Bỏ phần dư") : Lang.T("Cất cả ") + made + Lang.T(" phần"), bStore.x + bw / 2, bStore.y + 3, Pal.White, 1);
            if (!click) return;
            if (bEat.Contains(mp))
            {
                string e = Kitchen.Eat(g, d.rid, d.q);
                if (e != null) { g.ui.Toast(e); return; }
                made--;
                Store(d);
            }
            else if (bStore.Contains(mp))
            {
                if (result == null) { g.ui.Toast(Lang.T("Đổ nồi hỏng đi, làm lại")); state = 0; return; }
                if (dump) { state = 0; return; }
                Store(d);
            }
        }

        // cất được bao nhiêu thì cất, còn dư (túi đầy) thì hỏi lại trước khi bỏ
        void Store(Dish d)
        {
            int k = Mathf.Min(made, Kitchen.DishRoom(g, d.rid, d.q));
            if (k > 0) { Kitchen.StoreDish(g, d.rid, d.q, k); made -= k; }
            if (made <= 0) { state = 0; if (k > 0) g.ui.Toast(Lang.T("Cất ") + k + Lang.T(" phần ") + Kitchen.DishName(d).ToLower() + Lang.T(" vào túi")); return; }
            dump = true; g.ui.Toast(Lang.T("Túi đầy, còn ") + made + Lang.T(" phần chưa có chỗ. Ăn bớt hoặc bỏ phần dư."));
        }
    }
}
