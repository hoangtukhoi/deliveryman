// Bản 1.6 "Dạo phố" (PLAN_1.6.md): mèo phố. Mỗi map có 2 con đi lang thang quanh vỉa hè một khối nhà, không hiện trên bản đồ điện thoại:
// phải chạy lòng vòng mới gặp. Cho ăn mỗi ngày 1 lần (hạt, pate mua ở tạp hóa, hoặc cá trong túi), đủ 3 ngày thì mèo theo về phòng trọ.
// Ảnh: bản 2.0 vẽ lại từng điểm ảnh đúng cỡ (art/src/make_cats_v20.py), màu lông theo bộ Gemini vẽ: props/catw-<mã> dải 42 khung (7 hàng x 6): đi ngang (nhìn trái), đi xuống, đi lên, ngồi, liếm lông, ngủ, cúi ăn (nhìn trái). Số đếm lưu qua Life, mèo về phòng lưu qua Town.furn ("meo-<mã>").
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class CatDef { public string id, name, coat, map, look; }

    public static class Cats
    {
        public const int ADOPT = 3;
        internal static readonly string[] Fish = { "ca-ro", "ca-nuc", "ca-diec", "ca-tra", "ca-tre", "ca-me", "ca-loc", "ca", "tom", "tom-cang" };

        public static CatDef[] All => _All.V;
        static readonly Tr<CatDef[]> _All = new Tr<CatDef[]>(() => new[]
        {
            new CatDef { id = "muop", name = Lang.T("Mướp"), coat = "cam", map = "hoi_pho", look = Lang.T("Con mèo mướp cam đi dọc vỉa hè, đuôi dựng đứng, thấy người là kêu.") },
            new CatDef { id = "ba-tam", name = Lang.T("Bà Tám"), coat = "trang", map = "hoi_pho", look = Lang.T("Con mèo trắng già, đi tuần quanh xóm như bà tổ trưởng. Ai đi ngang nó cũng nhìn từ đầu tới chân.") },
            new CatDef { id = "mun", name = Lang.T("Mun"), coat = "mun", map = "ben_moi", look = Lang.T("Mèo mun đen thui, chỉ thấy hai con mắt vàng. Nó hay ngồi thu lu một góc nhìn ra đường.") },
            new CatDef { id = "tro", name = Lang.T("Xám Tro"), coat = "xam", map = "ben_moi", look = Lang.T("Con mèo xám vằn, đi được mấy bước lại ngồi xuống, mắt lim dim.") },
            new CatDef { id = "dai-ca", name = Lang.T("Đại Ca Hẻm"), coat = "xam", map = "hem_roi", look = Lang.T("Con mèo xám to bự, tai sứt một miếng. Mấy con mèo khác trong hẻm đi ngang đều cúi đầu.") },
            new CatDef { id = "bong", name = Lang.T("Bông"), coat = "trang", map = "hem_roi", look = Lang.T("Mèo trắng lông xù như cục bông gòn, chốc chốc lại ngồi xuống liếm lông cho sạch.") },
            new CatDef { id = "ca-kho", name = Lang.T("Cá Khô"), coat = "cam", map = "nuoc_len", look = Lang.T("Con mèo cam ốm nhom, mũi đánh hơi về phía chợ cá. Gió biển thổi lông dựng ngược.") },
            new CatDef { id = "muoi", name = Lang.T("Muối"), coat = "kem", map = "nuoc_len", look = Lang.T("Mèo màu kem, lông dính cát. Chắc mới lăn lộn ngoài bãi biển về.") },
            new CatDef { id = "sushi", name = Lang.T("Sushi"), coat = "kem", map = "sao_mai", look = Lang.T("Mèo Xiêm đeo vòng cổ có chuông, chắc của nhà giàu đi lạc. Đi đứng chảnh lắm.") },
            new CatDef { id = "boss", name = Lang.T("Boss"), coat = "mun", map = "sao_mai", look = Lang.T("Con mèo đen ngực trắng như mặc vest, hay đi tới đi lui trước tiệm.") },
        });

        // hàng khung trong dải ảnh
        public const int SIDE = 0, DOWN = 1, UP = 2, SIT = 3, LICK = 4, SLEEP = 5, EAT = 6, NF = 6;
        // tính nết chung cho mèo ngoài phố lẫn mèo trong phòng: đi một đoạn, ngồi, liếm lông, có khi ngủ
        public class Mind
        {
            public int st = SIT; public float left = 2, t;
            public bool Walking => st == SIDE;
            public void Next(float r, float len)
            {
                t = 0;
                if (st == SIDE) { st = SIT; left = 1.5f + r * 3; }
                else if (st == SIT) { st = r < .45f ? LICK : r < .55f ? SLEEP : SIDE; left = st == LICK ? 3 + r * 5 : st == SLEEP ? 12 + r * 20 : len; }
                else if (st == LICK) { st = r < .5f ? SIT : SIDE; left = st == SIT ? 1.5f + r * 2 : len; }
                else { st = SIT; left = 2; }
            }
            // khung trong hàng: đi 9 khung/giây, ngồi vẫy đuôi 4, liếm 6, ngủ thở 2,5
            public int Frame(int row) => row * NF + (int)(t * (row <= UP ? 9 : row == SIT ? 4 : row == LICK ? 6 : row == EAT ? 5 : 2.5f)) % NF;
        }

        class Live { public CatDef d; public SpriteRenderer sr; public Sprite[] fr; public float ph, meowT, s, sgn = 1; public bool lost; public Vector2 pos; public Block b; public Stop stop; public Mind m = new Mind(); }
        static readonly List<Live> live = new List<Live>();
        static float t;

        public static bool Home(CatDef c) => Town.furn.Contains("meo-" + c.id);
        public static int Adopted { get { int n = 0; foreach (var c in All) if (Home(c)) n++; return n; } }
        public static CatDef Of(string id) => Array.Find(All, c => c.id == id);

        // ---------- dựng khi dựng map: chọn nhà theo hạt giống của map, mèo nằm bên phải cửa ----------
        public static void Build(World w)
        {
            live.Clear();
            if (Game.I != null && Game.I.challenge) return;
            var mine = new List<CatDef>();
            foreach (var c in All) if (c.map == Maps.Cur.id && !Home(c) && !(RealTime.On && CatStray.Lost(c))) mine.Add(c);
            var away = new List<CatDef>(); // con nhà mình đi lạc (CatStray.cs): ở map nó bỏ tới, còn đeo vòng cổ
            foreach (var c in CatStray.All()) if (CatStray.MapOf(c) == Maps.cur) away.Add(c);
            if (mine.Count + away.Count == 0) return;
            var pool = new List<Block>();
            foreach (var b in w.blocks) if (b.Normal) pool.Add(b);
            if (pool.Count == 0) return;
            var R = new System.Random(Maps.Cur.seed ^ 0x6d656f);
            mine.AddRange(away);
            foreach (var c in mine)
            {
                bool lost = away.Contains(c);
                string art = (lost ? "props/catc-" : "props/catw-") + c.id;
                if (!Art.Has(art)) continue;
                if (lost) R = new System.Random(Maps.Cur.seed ^ Trends.StableHash(c.id) ^ Life.N("catlost:" + c.id) * 7919); // mỗi lần đi lạc một chỗ khác
                var b = pool[R.Next(pool.Count)];
                if (pool.Count > 1) pool.Remove(b);
                var l = new Live { d = c, fr = lost ? Collar.Strip(c.id, Collar.Worn(c.id, true)) : Strip(art), ph = (float)R.NextDouble() * 5, b = b, s = (float)R.NextDouble() * PER, sgn = R.Next(2) == 0 ? 1 : -1, lost = lost };
                l.pos = Ring(l, out _);
                l.sr = Art.SR("Cat-" + c.id, l.fr[SIT * NF], l.pos.x, l.pos.y, Art.Sort(l.pos.y), w.root);
                l.m.left = 1 + l.ph;
                live.Add(l);
            }
        }

        /// <summary>vừa có con bỏ đi hoặc được tìm về lúc đang ở ngoài phố: dựng lại mèo của map này</summary>
        public static void Respawn(Game g)
        {
            foreach (var l in live) if (l.sr != null) UnityEngine.Object.Destroy(l.sr.gameObject);
            Build(g.world);
            Food.stops.RemoveAll(s => s.kind == "cat"); AddStops();
        }
        public static void TakeOff(CatDef c)
        {
            foreach (var l in live) if (l.d == c && l.sr != null) { UnityEngine.Object.Destroy(l.sr.gameObject); l.sr = null; }
            Food.stops.RemoveAll(s => s.kind == "cat" && s.id == c.id);
        }
        /// <summary>chụp thử, máy tự chơi: con này đang ở đâu trên phố</summary>
        public static bool Where(string id, out Vector2 p) { p = default; foreach (var l in live) if (l.d.id == id && l.sr != null) { p = l.pos; return true; } return false; }

        public static bool Street(string id) { foreach (var l in live) if (l.d.id == id) return true; return false; } // chụp thử
        public static Sprite[] Strip(string art)
        {
            var tex = Art.Tex(art);
            int cw = tex.height, n = tex.width / cw;
            var fr = new Sprite[n];
            for (int i = 0; i < n; i++) fr[i] = Art.Spr(art, i * cw, 0, cw, tex.height, Art.Anchor(cw / 2, tex.height - 1, cw, tex.height));
            return fr;
        }

        // vòng vỉa hè quanh khối nhà (như người đi bộ, Peds.cs), mèo đi sát phía nhà hơn 4 px
        const float LEN = 17 * World.T - 8, PER = LEN * 4;
        static Vector2 Ring(Live l, out Vector2 d)
        {
            float x0 = (l.b.ox + .5f) * World.T + 4, y0 = (l.b.oy + .5f) * World.T + 4, s = Mathf.Repeat(l.s, PER);
            Vector2 v;
            if (s < LEN) { v = new Vector2(x0 + s, y0); d = Vector2.right; }
            else if (s < LEN * 2) { v = new Vector2(x0 + LEN, y0 + s - LEN); d = Vector2.up; }
            else if (s < LEN * 3) { v = new Vector2(x0 + LEN - (s - LEN * 2), y0 + LEN); d = Vector2.left; }
            else { v = new Vector2(x0, y0 + LEN - (s - LEN * 3)); d = Vector2.down; }
            d *= l.sgn; // y của phố hướng xuống: Vector2.up = đi xuống màn hình
            return v;
        }

        public static void AddStops()
        {
            foreach (var l in live)
            {
                l.stop = new Stop { kind = "cat", id = l.d.id, name = l.d.name, pos = l.pos + new Vector2(0, 6), labelY = l.pos.y - 26 };
                Food.stops.Add(l.stop);
            }
        }

        // đi lang thang quanh khối nhà, lâu lâu ngồi, liếm lông, ngủ một giấc; người chơi lại gần thì ngồi xuống nhìn và kêu meo
        public static void Update(float dt)
        {
            t += dt;
            var g = Game.I;
            foreach (var l in live)
            {
                if (l.sr == null) continue;
                float d = 9999;
                if (g != null && g.P != null) d = Mathf.Abs(g.P.x - l.pos.x) + Mathf.Abs(g.P.y - l.pos.y);
                bool near = d < 70 && Mathf.Abs(g.P.sp) < 40;
                l.m.t += dt;
                if (near && l.m.Walking) { l.m.st = SIT; l.m.t = 0; l.m.left = 3; }
                else if ((l.m.left -= dt) <= 0)
                {
                    if (near && l.m.st == SIT) { l.m.st = LICK; l.m.t = 0; l.m.left = 4; }
                    else l.m.Next(UnityEngine.Random.value, UnityEngine.Random.Range(4f, 11f));
                    if (l.m.Walking && UnityEngine.Random.value < .3f) l.sgn = -l.sgn;
                }
                int row = l.m.st;
                if (l.m.Walking)
                {
                    l.s += l.sgn * 17 * dt;
                    l.pos = Ring(l, out var dir);
                    row = Mathf.Abs(dir.x) > .5f ? SIDE : dir.y > 0 ? DOWN : UP;
                    l.sr.flipX = row == SIDE && dir.x > 0; // ảnh gốc nhìn sang trái
                    l.sr.transform.localPosition = Art.W(l.pos.x, l.pos.y);
                    l.sr.sortingOrder = Art.Sort(l.pos.y);
                    if (l.stop != null) { l.stop.pos = l.pos + new Vector2(0, 6); l.stop.labelY = l.pos.y - 26; }
                }
                l.sr.sprite = l.fr[l.m.Frame(row)];
                if (l.lost)
                {
                    if (d < CatStray.HEAR && !Race.On && (l.meowT -= dt) <= 0)
                    {
                        var ll = l; g.ui.Say(() => CatStray.Ear(g, ll.pos), d < 120 ? Lang.T("Meo meo meo~!") : Lang.T("Meo... meo..."));
                        Sfx.Play("meo", Mathf.Lerp(.7f, .15f, d / CatStray.HEAR)); l.meowT = d < 120 ? 7 : 4.5f;
                    }
                    continue;
                }
                if (d < 120 && l.m.st != SLEEP && (l.meowT -= dt) <= 0)
                {
                    int fed = Life.N("cat:" + l.d.id);
                    g.ui.Say(l.pos.x, l.pos.y - 24, fed == 0 ? Lang.T("Meo?") : fed == 1 ? Lang.T("Meo~") : Lang.T("Meo meo meo~!"));
                    l.meowT = 7 + l.ph;
                }
            }
        }

        // Shot.cs: bắt con đầu tiên vào tư thế st để chụp
        public static bool Pose(int st, out Vector2 p)
        {
            p = default;
            if (live.Count == 0) return false;
            foreach (var l in live) { l.m.st = st; l.m.left = 99; }
            p = live[0].pos;
            return true;
        }

        // đồ ăn cho mèo đang có trong túi (chỉ số Bag.Defs): hạt, pate, rồi tới cá tôm
        public static List<int> FoodSlots()
        {
            var l = new List<int>();
            foreach (var f in new[] { "hat-meo", "pate" }) { int i = Bag.Find(f); if (Bag.n[i] > 0) l.Add(i); }
            foreach (var f in Fish) { int i = Bag.Find(f); if (i >= 0 && Bag.n[i] > 0) l.Add(i); }
            return l;
        }
        public static bool IsFood(string id) => id == "hat-meo" || id == "pate";

        // các nút "Cho ăn ..." cho hộp thoại: hạt, pate và một loại cá
        public static void FeedChoices(List<(string, Action)> ch, Action<int> feed)
        {
            bool fish = false;
            foreach (int i in FoodSlots())
            {
                int k = i;
                if (!IsFood(Bag.Defs[i].id)) { if (fish) continue; fish = true; }
                string nm = Bag.Defs[i].id == "hat-meo" ? Lang.T("hạt") : Bag.Defs[i].id == "pate" ? "pate" : Bag.Defs[i].name.ToLower();
                ch.Add((Lang.T("Cho ăn ") + nm + Lang.T(" (có ") + Bag.n[i] + ")", () => feed(k)));
            }
        }

        // ---------- ghé mèo ----------
        public static void Enter(Game g, string id)
        {
            var c = Of(id);
            if (c == null || Home(c)) return;
            if (RealTime.On && CatStray.Lost(c)) { CatStray.Meet(g, c); return; }
            int fed = Life.N("cat:" + id);
            bool today = Life.Today("catfed:" + id);
            string mood = fed == 0 ? Lang.T("Nó nhìn bạn chằm chằm, chưa tin lắm.")
                : fed == 1 ? Lang.T("Nó nhận ra bạn rồi, kêu meo một tiếng rồi lăn ra.")
                : Lang.T("Thấy bạn là nó đứng dậy cọ đầu vô chân, đuôi dựng đứng.");
            var ch = new List<(string, Action)>();
            if (!today)
            {
                FeedChoices(ch, i => { if (Bag.n[i] <= 0) return; Bag.n[i]--; Feed(g, c, Bag.Defs[i].id); });
            }
            ch.Add((Lang.T("Vuốt ve một chút"), () => Pet(g, c, fed)));
            ch.Add((Lang.T("Đi tiếp"), null));
            Life.Ask(g, c.name, "shipper", new[] { ("", c.look + " " + mood + (today ? Lang.T(" (Hôm nay nó ăn no rồi.)") : FoodSlots().Count == 0 ? Lang.T(" (Trong túi không có gì cho mèo ăn. Hạt với pate bán ở Tạp hóa Bảy.)") : "")) }, ch.ToArray());
        }

        static void Feed(Game g, CatDef c, string food)
        {
            Life.Mark("catfed:" + c.id);
            int fed = Life.Add("cat:" + c.id);
            g.Skip(10); Needs.Buff("vui"); Sfx.Play("coin", .6f);
            foreach (var l in live) if (l.d == c) g.ui.Float(l.pos.x, l.pos.y - 16, Lang.T("thân +1"), Pal.RedLight);
            if (fed >= ADOPT)
            {
                Town.furn.Add("meo-" + c.id);
                TakeOff(c);
                CatPet.Take(c);
                if (RealTime.On) CatBowl.Ate(c.id, food); // bữa vừa rồi tính luôn cho hôm nay
                int n = Adopted;
                Life.Say(g, c.name, "shipper", "", c.name + Lang.T(" ăn xong không chịu đi, cứ lẽo đẽo theo xe. Thôi thì đeo cho nó sợi dây, từ nay dắt theo đi ship luôn. Mỗi ngày nó ăn 1 phần, nhớ mua sẵn hạt. Muốn cho nó ở nhà thì về phòng trọ bấm vào nó. (Đã nuôi ") + n + "/" + All.Length + Lang.T(" con mèo)") + (RealTime.On ? Lang.T(" Bỏ đói hai ngày là nó bỏ đi mất đó.") : ""));
                AllHome(g);
                return;
            }
            // mèo quen rồi thì hay tha đồ về "trả ơn": đồ lụm bán được ở vựa
            string gift = null;
            if (fed >= 2 && UnityEngine.Random.value < (food == "pate" ? .8f : .5f))
            {
                string[] pool = { "ve-chai", "ve-chai", "day-dong", "linh-kien" };
                int gi = Bag.Find(pool[UnityEngine.Random.Range(0, pool.Length)]);
                if (gi >= 0 && Bag.Put(g, gi, 1) == null) gift = Bag.Defs[gi].name.ToLower();
            }
            Life.Say(g, c.name, "shipper", "", (food == "pate" ? Lang.T("Nó ăn hết hộp pate, còn liếm cái hộp.") : food == "hat-meo" ? Lang.T("Nó nhai hạt rôm rốp, không sót hột nào.") : Lang.T("Nó ăn sạch sẽ, liếm mép ba lần."))
                + " " + Lang.T("Thân thiết ") + fed + "/" + ADOPT + "."
                + (gift != null ? Lang.T(" Rồi nó chạy vô hẻm, tha ra một món ") + gift + Lang.T(" đặt trước chân bạn.") : "")
                + (fed == ADOPT - 1 ? Lang.T(" Mai cho ăn nữa chắc nó theo bạn về luôn.") : ""));
        }

        /// <summary>đủ cả đàn ở nhà: thưởng một lần duy nhất (con đi lạc rồi tìm về thì không thưởng lại)</summary>
        public static void AllHome(Game g)
        {
            if (Adopted < All.Length || Life.N("cat_all") > 0) return;
            Life.Set("cat_all", 1); Life.Pay(g, 300000);
            g.ui.Toast(Lang.T("Đủ cả 10 con mèo phố! Phòng trọ thành quán cà phê mèo. Thưởng 300k"));
        }

        static void Pet(Game g, CatDef c, int fed)
        {
            if (fed == 0 && UnityEngine.Random.value < .35f)
            {
                Needs.Hurt(1); Sfx.Play("lose", .5f);
                Life.Say(g, c.name, "shipper", "", Lang.T("Chưa quen mà đòi vuốt: ") + c.name + Lang.T(" cào một phát rồi nhảy lên mái tôn nhìn xuống. Cho ăn trước đã."));
                return;
            }
            Needs.Buff("vui"); g.Skip(5);
            Life.Say(g, c.name, "shipper", "", c.name + Lang.T(" kêu rừ rừ như máy xe đề nổ. Bạn ngồi xổm vuốt một hồi, quên luôn mình đang làm gì. (Vui vẻ)"));
        }

    }

    // mèo đã nuôi: đi lại trong phòng trọ (HomeScene vẽ), chỗ bắt đầu theo FurnDef
    public static class RoomCats
    {
        class C
        {
            public string id; public float meow; public int food = -1; public string say; public float sayT; public Vector2 p, to; public Cats.Mind m = new Cats.Mind(); public bool flip; public int row = Cats.SIT; public Img[] fr;
            // leo lên đồ nằm (bản 2.1, Toys.FindSeat): seat = món đang nhắm hoặc đang nằm, up = đã ở trên đó, hop 0..1 = đang nhảy lên / xuống
            public Toys.Seat seat; public bool up; public float hop = -1, stay, rest, run, watch; public Vector2 from, dst; public List<Vector2> way; public int wi;
        }
        static readonly List<C> cats = new List<C>();
        static readonly Dictionary<string, Img[]> cache = new Dictionary<string, Img[]>();
        static Func<float, float, bool> ok = (x, y) => true; // chỗ đi được trong phòng (HomeScene.Free)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cats.Clear(); cache.Clear(); }

        // ---------- mèo leo lên đồ ----------
        public static bool Taken(string key) { foreach (var c in cats) if (c.seat != null && c.seat.key == key) return true; return CatGuest.SeatKey == key; } // con hàng xóm đang nằm (MeoGhe.cs) thì cũng nhường
        static void Settle(C c) { c.up = true; c.p = c.seat.at; c.stay = 25 + UnityEngine.Random.value * 50; c.m.t = 0; c.m.st = UnityEngine.Random.value < .6f ? Cats.SLEEP : Cats.SIT; c.m.left = 6 + UnityEngine.Random.value * 14; c.row = c.m.st; c.flip = false; }
        static void Jump(C c, bool up) { c.from = c.p; c.dst = up ? c.seat.at : c.seat.front; c.up = up; c.hop = 0; c.flip = c.dst.x > c.from.x; c.row = Cats.SIDE; Sfx.Play("click", .25f, .7f); }
        static void Off(C c) { c.seat = null; c.up = false; c.hop = -1; c.way = null; c.rest = 20 + UnityEngine.Random.value * 40; }
        // nhắm một chỗ: tìm đường vòng qua đồ. false: không tới được
        static bool Route(C c, Vector2 to) { c.way = RoomWalk.Path(c.p, to, ok, false); c.wi = 0; if (c.way == null) return false; c.to = to; return true; }
        // chạy vụt ra chỗ xa
        static void Bolt(C c)
        {
            c.run = 1.8f; c.watch = 0; c.m.st = Cats.SIDE; c.m.t = 0; c.m.left = 2; var best = c.p; float bd = 0;
            for (int k = 0; k < 14; k++) { var q = Spot(); float d = Vector2.Distance(q, c.p); if (d > bd && ok(q.x, q.y)) { bd = d; best = q; } }
            c.to = best; c.way = null;
        }
        static Vector2 Head(C c) => new Vector2(c.p.x, c.p.y - 66);
        /// <summary>giật mình: dựng lông rồi chạy, con đang nằm trên đồ thì nhảy xuống</summary>
        public static void Startle()
        {
            foreach (var c in cats)
            {
                if (c.m.st == Cats.EAT || c.hop >= 0) continue;
                var k = c; Toys.Emo(Toys.BANG, () => Head(k), 1.1f);
                if (c.up) { Jump(c, false); c.run = 1.8f; } else { c.seat = null; Bolt(c); }
            }
        }
        /// <summary>có cái gì hay: tối đa n con đang ở dưới sàn chạy lại ngồi coi trong sec giây</summary>
        public static void Watch(Vector2Int at, float sec, int n)
        {
            var l = cats.FindAll(c => !c.up && c.hop < 0 && c.m.st != Cats.EAT); l.Sort((a, b) => Vector2.Distance(a.p, at).CompareTo(Vector2.Distance(b.p, at)));
            var side = new[] { new Vector2(-54, 12), new Vector2(54, 12), new Vector2(0, 34), new Vector2(-80, 26), new Vector2(80, 26) }; int s = 0;
            foreach (var c in l)
            {
                if (n <= 0) return;
                while (s < side.Length && !ok(at.x + side[s].x, at.y + side[s].y)) s++;
                if (s >= side.Length) return;
                if (!Route(c, at + side[s])) continue;
                s++; c.seat = null; c.watch = sec; c.m.st = Cats.SIDE; c.m.t = 0; c.m.left = 12; n--;
            }
        }
        public static void Unwatch() { foreach (var c in cats) { c.watch = 0; if (!c.up && c.m.left > 30) c.m.left = 2 + UnityEngine.Random.value * 6; } }
        /// <summary>con nào đang nằm trên món này (tên), null: chỗ còn trống</summary>
        public static string On(string key) { foreach (var c in cats) if (c.up && c.hop < 0 && c.seat != null && c.seat.key == key) return Cats.Of(c.id)?.name; return null; }
        /// <summary>nghe đàn xong: ba con đầu thả tim</summary>
        public static void Love() { for (int i = 0; i < Mathf.Min(3, cats.Count); i++) { var k = cats[i]; Toys.Emo(Toys.HEART, () => Head(k), 2, i * .3f); } }
        /// <summary>mèo của mình ngồi thành hàng nghe đàn (Nhac.cs), toạ độ màn; trả về số con đã vẽ</summary>
        public static int Row(Canvas32 c, int x, int step, int feet, int max, float t)
        {
            int n = 0;
            foreach (var k in cats) { if (n >= max) break; if (k.m.st == Cats.EAT) continue; TopView.Shadow(c, x + n * step, feet, 9); TopView.Blit(c, Fr(k)[Cats.SIT * Cats.NF + (int)(t * 4 + n * 2) % Cats.NF], x + n * step, feet, 2); n++; }
            return n;
        }
        /// <summary>bài tự thử: con thứ i đang nằm trên món nào</summary>
        public static string SeatOf(string id) { var c = cats.Find(z => z.id == id); return c != null && c.up && c.hop < 0 ? c.seat.key : null; }
        public static string TestInfo(string id) { var c = cats.Find(z => z.id == id); return c == null ? "khong co" : "p" + c.p + " to" + c.to + " seat=" + (c.seat == null ? "-" : c.seat.key + c.seat.front) + " st" + c.m.st + " left" + c.m.left.ToString("0.0") + " hop" + c.hop.ToString("0.0") + (ok(c.p.x, c.p.y) ? "" : " (cho dung khong trong)"); }
        public static void TestOff() { foreach (var c in cats) { if (c.up || c.hop >= 0) c.p = c.seat.front; Off(c); c.m.st = c.row = Cats.SIT; c.m.t = 0; c.m.left = 5; } }
        public static bool TestSeat(string id, string key) { var c = cats.Find(z => z.id == id); if (c == null) return false; Off(c); c.seat = Toys.FindSeat(Taken, ok, key); if (c.seat == null) return false; Settle(c); return true; }
        public static bool TestGo(string id, string key) { var c = cats.Find(z => z.id == id); if (c == null) return false; Off(c); c.seat = Toys.FindSeat(Taken, ok, key); if (c.seat == null || !Route(c, c.seat.front)) return false; c.m.st = Cats.SIDE; c.m.t = 0; c.m.left = 30; return true; }

        public static void Enter(Func<float, float, bool> free)
        {
            cats.Clear();
            foreach (var f in Town.Furn)
            {
                if (!f.id.StartsWith("meo-") || !Town.Has(f.id)) continue;
                string id = f.id.Substring(4), art = "props/catw-" + id;
                if (!Art.Has(art)) continue;
                var c = new C { id = id, fr = Load(art), p = new Vector2(f.x, f.y) };
                c.m.left = 1 + UnityEngine.Random.value * 6;
                cats.Add(c);
            }
            CatBowl.Migrate(); ok = free;
            Unstick(free);
            foreach (var c in cats) // về tới phòng: có con nằm sẵn trên đồ rồi
            {
                c.rest = 4 + UnityEngine.Random.value * 30;
                if (UnityEngine.Random.value < .5f && !CatBowl.Hungry(c.id) && (c.seat = Toys.FindSeat(Taken, free)) != null) Settle(c);
            }
            CatBowl.Gifts();
        }

        /// <summary>mình bước qua phòng bên: cả đàn đi theo, hiện ra sau lưng rồi tản ra</summary>
        public static void Follow(Vector2 at, Func<float, float, bool> free)
        {
            foreach (var c in cats)
            {
                Off(c); c.p = at + new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-16f, 16f)); c.to = c.p;
                if (c.m.st != Cats.EAT) { c.m.st = Cats.SIT; c.m.t = 0; c.m.left = UnityEngine.Random.value * 1.2f; c.row = Cats.SIT; }
            }
            Unstick(free);
        }

        /// <summary>có con vừa bỏ đi: bỏ khỏi phòng</summary>
        public static void Drop() => cats.RemoveAll(c => { var d = Cats.Of(c.id); return d == null || !Cats.Home(d); });

        /// <summary>khung hình của một con đang nuôi, đeo đúng cái vòng của nó (sân thượng)</summary>
        public static Img[] FramesOf(string id) { int k = Collar.Worn(id, CatPet.Cur?.id == id); string art = "props/catw-" + id; return k > 0 ? Collar.Frames(id, k) : Art.Has(art) ? Load(art) : null; }
        static Img[] Load(string art)
        {
            if (cache.TryGetValue(art, out var fr)) return fr;
            var im = Art.Img(art); int cw = im.h, n = im.w / cw;
            fr = new Img[n];
            for (int i = 0; i < n; i++) fr[i] = im.Sub(i * cw, 0, cw, im.h);
            return cache[art] = fr;
        }

        // vòng cổ đang đeo (VongCo.cs); con đang được dắt theo thì lúc nào cũng có vòng
        static Img[] Fr(C c) { int k = Collar.Worn(c.id, CatPet.Cur?.id == c.id); return k == 0 ? c.fr : Collar.Frames(c.id, k); }

        public static void Unstick(Func<float, float, bool> free)
        {
            ok = free;
            foreach (var c in cats)
                for (int k = 0; k < 60 && !c.up && c.hop < 0 && !free(c.p.x, c.p.y); k++) c.p = Spot();
        }

        static Vector2 Spot() => new Vector2(UnityEngine.Random.Range(50f, 590f), UnityEngine.Random.Range(140f, 324f));
        public static bool First(out Vector2 p) { p = cats.Count > 0 ? cats[0].p : default; return cats.Count > 0; }

        // calm: đang ở chế độ cho ăn, con đói thì ngồi yên chờ cho dễ bấm
        public static void Update(float dt, Func<float, float, bool> free, bool calm)
        {
            ok = free;
            foreach (var c in cats)
            {
                c.m.t += dt;
                c.sayT -= dt; c.meow -= dt; c.rest -= dt; c.run -= dt;
                bool hungry = CatBowl.Hungry(c.id);
                if (c.hop >= 0) // đang nhảy lên hoặc xuống
                {
                    c.hop += dt / .34f; float u = Mathf.Min(1, c.hop); c.p = Vector2.Lerp(c.from, c.dst, u) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 24);
                    if (c.hop < 1) continue;
                    c.hop = -1; c.p = c.dst;
                    if (c.up) { Settle(c); Keys(c, 2); continue; }
                    bool bolt = c.run > 0; Off(c); c.m.st = c.row = Cats.SIT; c.m.t = 0; c.m.left = 1.5f;
                    for (int k = 0; k < 60 && !free(c.p.x, c.p.y); k++) c.p = Spot();
                    if (bolt) Bolt(c);
                    continue;
                }
                if (c.up)
                {
                    if (!Toys.Holds(c.seat) || calm && hungry || (c.stay -= dt) <= 0) { Jump(c, false); continue; }
                    c.row = c.m.st;
                    if ((c.m.left -= dt) > 0) continue;
                    float r = UnityEngine.Random.value; c.m.t = 0; c.m.st = c.m.st == Cats.SLEEP ? Cats.SIT : r < .5f ? Cats.SLEEP : r < .8f ? Cats.LICK : Cats.SIT; c.m.left = c.m.st == Cats.SLEEP ? 12 + r * 24 : 3 + r * 4;
                    if (r > .75f) Keys(c, 1);
                    continue;
                }
                if (c.m.st == Cats.EAT)
                {
                    c.row = Cats.EAT; c.flip = false;
                    if ((c.m.left -= dt) > 0) continue;
                    c.say = Lang.T("Meo~"); c.sayT = 2; c.food = -1; Sfx.Play("pick", .35f);
                    c.m.st = Cats.LICK; c.m.t = 0; c.m.left = 3 + UnityEngine.Random.value * 3; // ăn xong liếm mép
                    continue;
                }
                if (hungry && calm) { if (c.m.st != Cats.SIT) { c.m.st = Cats.SIT; c.m.t = 0; } c.m.left = 1; c.row = Cats.SIT; continue; }
                if (c.m.Walking && c.seat != null && !Toys.Holds(c.seat)) { c.seat = null; c.m.left = 0; } // món đang nhắm bị dời mất
                if (hungry && c.meow <= 0 && c.m.st != Cats.SLEEP) // đói thì lâu lâu kêu đòi
                { c.meow = 9 + UnityEngine.Random.value * 14; c.say = Lang.T("Meo?"); c.sayT = 2; }
                if ((c.m.left -= dt) <= 0)
                {
                    c.m.Next(UnityEngine.Random.value, 20);
                    c.seat = c.rest <= 0 && !hungry ? Toys.FindSeat(Taken, free) : null;
                    c.way = null; if (c.seat != null && !Route(c, c.seat.front)) c.seat = null;
                    if (c.seat != null) { c.rest = 30; c.m.st = Cats.SIDE; c.m.t = 0; c.m.left = 25; }
                    else if (c.m.Walking) { c.to = c.p; for (int k = 0; k < 12; k++) { var q = Spot(); if (free(q.x, q.y)) { c.to = q; break; } } }
                }
                c.row = c.m.st;
                if (!c.m.Walking) continue;
                var d = (c.way != null ? c.way[c.wi] : c.to) - c.p;
                if (d.magnitude < 3)
                {
                    if (c.way != null && c.wi + 1 < c.way.Count) { c.wi++; continue; }
                    c.way = null;
                    if (c.seat != null) { Jump(c, true); continue; }
                    c.m.left = 0; c.row = Cats.SIT; if (c.watch > 0) { c.m.st = Cats.SIT; c.m.t = 0; c.m.left = c.watch; c.watch = 0; } continue;
                }
                // đi thẳng từng trục cho hợp hình 4 hướng
                var v = Mathf.Abs(d.x) > 2 ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y));
                var n = c.p + v * Mathf.Min((c.run > 0 ? 150 : c.watch > 0 ? 84 : 42) * dt, v.x != 0 ? Mathf.Abs(d.x) : Mathf.Abs(d.y));
                if (!free(n.x, n.y) && c.way == null) { c.m.left = 0; c.row = Cats.SIT; c.seat = null; continue; } // vướng đồ: thôi ngồi xuống
                c.p = n;
                c.row = v.x != 0 ? Cats.SIDE : v.y > 0 ? Cats.DOWN : Cats.UP;
                c.flip = v.x > 0;
            }
        }

        // giẫm lên phím đàn: kêu mấy nốt
        static void Keys(C c, int n)
        {
            if (c.seat == null || c.seat.key != "nhac-piano" && c.seat.key != "nhac-organ") return;
            var k = c; int kind = c.seat.key == "nhac-organ" ? Synth.ORGAN : Synth.PIANO, m = 60 + UnityEngine.Random.Range(0, 12);
            for (int i = 0; i < n + 1; i++) { int mm = m + i * 2; Toys.After(i * .16f, () => Synth.Note(kind, mm, .3f)); }
            Toys.Emo(Toys.NOTE, () => Head(k), 1.4f);
        }

        // cho đúng một con ăn món i trong túi (1 phần). false = không cho được
        public static bool Feed(Game g, string id, int i)
        {
            var c = cats.Find(x => x.id == id);
            if (c == null || c.m.st == Cats.EAT) return false;
            if (CatBowl.Hungry(id) && (c.up || c.hop >= 0) && c.seat != null) { c.p = c.seat.front; Off(c); }
            if (!CatBowl.Hungry(id)) { c.say = Lang.T("(no rồi)"); c.sayT = 1.5f; Sfx.Play("click", .5f); return false; }
            if (i < 0 || Bag.n[i] <= 0) return false;
            Bag.n[i]--;
            CatBowl.Ate(id, Bag.Defs[i].id);
            c.food = i; c.m.st = Cats.EAT; c.m.t = 0; c.m.left = 3.2f; c.row = Cats.EAT; c.flip = false; c.sayT = 0;
            Sfx.Play("pick");
            if (CatBowl.HungryN == 0)
            {
                Needs.Buff("vui");
                g.ui.Toast(Lang.T("Cả đàn no bụng. Hôm nay hết ") + Cats.Adopted + Lang.T(" phần đồ ăn."));
            }
            return true;
        }

        // từng con đang ở đâu, đói hay không, đang ăn món nào (Home.cs vẽ dấu trên đầu)
        public static void Each(Action<string, Vector2, bool, int> f) { foreach (var c in cats) f(c.id, c.p, CatBowl.Hungry(c.id), c.m.st == Cats.EAT ? c.food : -1); }

        // mèo gần điểm này nhất (toạ độ phòng), null nếu không có con nào trong tầm r
        public static string Near(Vector2 p, float r, out Vector2 at)
        {
            string id = null; at = default;
            foreach (var c in cats) { float d = Vector2.Distance(c.p + new Vector2(0, -30), p); if (d < r) { r = d; id = c.id; at = c.p; } }
            return id;
        }

        // Home.cs vẽ chữ (kêu đòi ăn, tim) trên đầu mèo, sau lớp tối
        public static void Says(Action<string, float, float> say) { foreach (var c in cats) if (c.sayT > 0) say(c.say, c.p.x, c.p.y - 96); }

        public static void Layers(List<(float y, Action draw)> l, Action<Img, float, float, bool> blit, Action<float, float> shadow)
        {
            foreach (var c in cats)
            {
                var cc = c;
                float y = c.hop >= 0 ? Mathf.Max(c.seat.front.y, c.seat.layer) : c.up ? c.seat.layer : c.p.y; bool sh = c.hop < 0 && !c.up;
                l.Add((y, () => { if (sh) shadow(cc.p.x, cc.p.y); blit(Fr(cc)[cc.m.Frame(cc.row == Cats.EAT && cc.fr.Length <= Cats.EAT * Cats.NF ? Cats.LICK : cc.row)], cc.p.x, cc.p.y, cc.flip && cc.row == Cats.SIDE); }));
            }
        }
    }

    // Mèo ở phòng trọ ăn uống: mỗi con 1 phần mỗi ngày, cho từng con một (Home.cs, chế độ cho ăn). Nuôi nhiều thì tốn nhiều.
    // Bỏ bữa: bản thường mèo chỉ kêu đòi. Bản giờ thật (2.1): bỏ đói 2 ngày trong game là nó bỏ đi, phải đi tìm (CatStray.cs). Cái tô trong phòng: bấm vào là bắt đầu cho ăn.
    public static class CatBowl
    {
        public const string KEY = "to-meo";
        public static bool On => Cats.Adopted > 0 && Art.Has("props/room2-to-meo");
        public static string Art1 => HungryN == 0 ? "props/room2-to-meo-day" : "props/room2-to-meo";
        public static bool Hungry(string id) => On && !Life.Today("catate:" + id);
        public static Vector2Int Pos => Room.At(KEY, 270, 165);
        public static int HungryN { get { int n = 0; foreach (var c in Cats.All) if (Cats.Home(c) && Hungry(c.id)) n++; return n; } }
        // túi còn bao nhiêu phần đồ ăn mèo (hạt + pate, không tính cá)
        public static int Stock => Bag.n[Bag.Find("hat-meo")] + Bag.n[Bag.Find("pate")];

        public static void Ate(string id, string food)
        {
            Life.Mark("catate:" + id); Life.Add("catlove:" + id); Life.Set("catmiss:" + id, 0);
            if (food == "pate") Life.Mark("catpate");
        }

        // bản 1.9.1 đổ hạt chung vô tô: hạt còn trong tô thì trả lại vô túi (1 lần)
        public static void Migrate()
        {
            int k = Life.N("catbowl"); if (k <= 0) return;
            int i = Bag.Find("hat-meo"); k = Mathf.Min(k, Bag.RoomFor(i)); if (k <= 0) return;
            Bag.Put(Game.I, i, k); Life.Set("catbowl", 0);
            Game.I.ui.Toast(Lang.T("Gom hạt trong tô cất vô túi: ") + k + Lang.T(" phần"));
        }

        // hôm qua có ăn thì hôm nay có khi tha một món về tặng (mỗi ngày nhiều nhất 1 lần); hôm qua ăn pate thì hay tha hơn
        public static void Gifts()
        {
            var g = Game.I;
            if (g == null || !On || Life.Today("catgift")) return;
            CatDef who = null;
            foreach (var c in Cats.All) if (Cats.Home(c) && Life.N("d:catate:" + c.id, -9) == g.day - 1 && (who == null || UnityEngine.Random.value < .4f)) who = c;
            if (who == null) return;
            Life.Mark("catgift");
            if (UnityEngine.Random.value > (Life.N("d:catpate", -9) == g.day - 1 ? .7f : .35f)) return;
            string[] pool = { "ve-chai", "ve-chai", "day-dong", "linh-kien" };
            int i = Bag.Find(pool[UnityEngine.Random.Range(0, pool.Length)]);
            if (i >= 0 && Bag.Put(g, i, 1) == null) g.ui.Toast(who.name + Lang.T(" tha về tặng bạn: ") + Bag.Defs[i].name.ToLower());
        }
    }
}
