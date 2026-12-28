// Bản 2.0 (PLAN_2.0.md mục D): Góp xóm. Người chơi full đồ rồi thì tiền để làm gì? Góp cho công viên của phố.
//   Mỗi công viên ở 5 map thường có 5 món: đèn, bồn hoa, góc đọc sách, khu chơi con nít, đài phun nước. Góp bao nhiêu cũng được, không hạn, không ép.
//   Bà con cũng góp thêm mỗi ngày thật một ít (sau khi người chơi góp lần đầu). Đủ tiền thì thợ làm trong vài tiếng thật, xong rồi còn hoài trên phố.
//   Lưu trong Life: "x<map>:<món>" tiền đã góp, "xt..." phút xong (RealTime.Min), "xd..." ngày xong (số ngày từ 01/01/2026, +1), "xn" ngày thật bà con góp gần nhất.
//   Hình: cắt và ghép từ LimeZu Exteriors + Interiors (art/src/make_guests_v20.py).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Xom
    {
        public class Proj { public string id, name, desc, icon, who, face, done; public int cost, hours; public string[] act; public string verb; }
        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial;
        public const int MAPS = 5; // 5 map thường (thị trấn .. Sao Mai)
        static readonly float[] Mul = { 1f, 1f, 1.3f, 1.6f, 2f }; // chỉnh giá theo map ở đây
        const float NEIGHBOR = .04f; // mỗi ngày thật bà con góp thêm bao nhiêu phần

        public static Proj[] All => _All.V;
        static readonly Tr<Proj[]> _All = new Tr<Proj[]>(() => new Proj[]
        {
            new Proj { id = "den", icon = "props/xom/den", cost = 300000, hours = 4, name = Lang.T("Đèn công viên"), desc = Lang.T("Bốn cây đèn, tối bà con đi bộ khỏi vấp."),
                who = Lang.T("Ông Sáu"), face = "ong-sau", done = Lang.T("Đèn công viên sáng rồi con. Tối nay ông đi thử một vòng, khỏi cầm đèn pin.") },
            new Proj { id = "hoa", icon = "props/xom/hoa1", cost = 250000, hours = 4, name = Lang.T("Bồn hoa"), desc = Lang.T("Trồng dọc lối đi, ai ngang cũng tưới ké được."),
                who = Lang.T("Cô Út"), face = "co-ut", done = Lang.T("Bồn hoa trồng xong rồi nghen. Sáng cô tưới, chiều con rảnh thì phụ cô."), verb = Lang.T("Tưới hoa"),
                act = new[] { Lang.T("Đất khô hút nước cái rột. Mấy bông cúc ngóc đầu dậy."), Lang.T("Có tấm bảng nhỏ cắm giữa bồn: hoa đang lớn, đi vòng giùm."), Lang.T("Một con bướm đậu lên quai bình tưới, rồi bay qua bông khác.") } },
            new Proj { id = "doc", icon = "props/xom/tu-sach", cost = 500000, hours = 8, name = Lang.T("Góc đọc sách"), desc = Lang.T("Mái che, kệ sách, ghế ngồi. Ai có sách cũ đem ra để."),
                who = Lang.T("Chị Thảo"), face = "thao", done = Lang.T("Góc đọc sách mở rồi đó em. Chị để hai cuốn truyện trên kệ, rảnh ra ngồi."), verb = Lang.T("Đọc vài trang"),
                act = new[] { Lang.T("Trang đầu có người viết tay: đọc xong nhớ để lại chỗ cũ."), Lang.T("Truyện trinh thám, mới có tập một. Tập hai chưa ai trả."), Lang.T("Cuốn dạy nấu ăn, trang canh chua dính nước mắm thiệt."), Lang.T("Kẹp giữa sách là tờ vé xe đò cũ. Chủ nó chắc quên lâu rồi."), Lang.T("Cuốn thơ mỏng, trang nào cũng có mưa.") } },
            new Proj { id = "choi", icon = "props/xom/cautuot", cost = 900000, hours = 12, name = Lang.T("Khu chơi con nít"), desc = Lang.T("Cầu tuột với bập bênh cho tụi nhỏ trong xóm."),
                who = Lang.T("Tít"), face = "tit", done = Lang.T("Anh ơi cầu tuột xong rồi! Em tuột mười hai lần, mòn cả đít quần."), verb = Lang.T("Ngồi coi"),
                act = new[] { Lang.T("Con bé tuột xuống, chạy vòng lên, tuột tiếp. Bạn đếm được mười một lần."), Lang.T("Thằng nhỏ hỏi xin đi ké một vòng. Mẹ nó ngó qua nên thôi."), Lang.T("Hai đứa giành cái bập bênh, lát sau cũng ngồi chơi chung.") } },
            new Proj { id = "nuoc", icon = "props/xom/nuoc", cost = 1200000, hours = 16, name = Lang.T("Đài phun nước"), desc = Lang.T("Chỗ hẹn nhau của cả phố, trưa nắng đứng gần cho mát."),
                who = Lang.T("Anh Phúc"), face = "phuc", done = Lang.T("Đài nước chạy rồi em ơi. Chiều ra đứng cạnh, anh chụp cho một tấm."), verb = Lang.T("Thảy đồng xu"),
                act = new[] { Lang.T("Bạn ước mai khỏi ai bom đơn. Đồng xu chìm cái tõm."), Lang.T("Đồng xu trúng miệng ống phun, văng ngược ra. Thảy lại lần nữa."), Lang.T("Dưới đáy có mấy đồng xu với một cái nắp chai.") } },
        });

        // ---------- số liệu ----------
        static string K(string p, int map, Proj q) => p + map + ":" + q.id;
        static int Min => RealTime.Min;
        public static int Cost(int map, Proj p) => Mathf.RoundToInt(p.cost * Mul[map] / 10000f) * 10000;
        public static int Given(int map, Proj p) => Life.N(K("x", map, p));
        /// <summary>0 chưa đủ tiền, 1 đang làm, 2 xong</summary>
        public static int State(int map, Proj p) => Life.N(K("xd", map, p)) > 0 ? 2 : Life.N(K("xt", map, p)) > 0 ? 1 : 0;
        public static int LeftMin(int map, Proj p) => Mathf.Max(0, Life.N(K("xt", map, p)) - Min);
        public static DateTime DoneDate(int map, Proj p) => new DateTime(2026, 1, 1).AddDays(Life.N(K("xd", map, p)) - 1);
        public static int DoneCount { get { int n = 0; for (int m = 0; m < MAPS; m++) foreach (var p in All) if (State(m, p) == 2) n++; return n; } }
        public static int DoneIn(int map) { int n = 0; foreach (var p in All) if (State(map, p) == 2) n++; return n; }
        static bool Any(string id) { for (int m = 0; m < MAPS; m++) if (Life.N("xd" + m + ":" + id) > 0) return true; return false; }

        public static void Give(Game g, int map, Proj p, int v)
        {
            if (State(map, p) != 0) return;
            v = Mathf.Min(v, Cost(map, p) - Given(map, p));
            if (v <= 0 || !Life.Spend(g, v)) return;
            Life.Set(K("x", map, p), Given(map, p) + v);
            Life.Add("xom_all", v / 1000); // tính bằng ngàn cho khỏi tràn số
            if (Life.N("xn") == 0) Life.Set("xn", RealTime.RDay);
            Life.Soul(g, 1);
            if (Given(map, p) >= Cost(map, p)) Begin(g, map, p);
            else if (map == Maps.cur) Rebuild(g);
        }

        static void Begin(Game g, int map, Proj p)
        {
            Life.Set(K("xt", map, p), Min + p.hours * 60);
            g.ui.Toast(Lang.T("Đủ tiền rồi! Thợ bắt tay làm ") + p.name.ToLower() + Lang.T(", chừng ") + p.hours + Lang.T(" tiếng nữa xong."));
            Sfx.Play("win", .7f);
            if (map == Maps.cur) Rebuild(g);
        }

        /// <summary>bà con góp thêm theo ngày thật và mở khánh thành món đã xong. Trả về mấy câu để bảng "đi vắng" kể lại.</summary>
        public static List<Guests.Row> Sync(Game g, bool quiet = false)
        {
            var news = new List<Guests.Row>();
            if (!On(g)) return news;
            int rd = RealTime.RDay, last = Life.N("xn");
            if (last > 0 && rd > last)
            {
                int days = Mathf.Min(rd - last, 5); // vắng lâu vẫn chỉ tính 5 ngày: khỏi về nhà thấy bà con làm hết phần
                Life.Set("xn", rd);
                for (int m = 0; m < MAPS; m++)
                    foreach (var p in All)
                    {
                        int have = Given(m, p), cost = Cost(m, p);
                        if (State(m, p) != 0 || have <= 0) continue;
                        Life.Set(K("x", m, p), Mathf.Min(cost, have + Mathf.CeilToInt(cost * NEIGHBOR / 5000f) * 5000 * days));
                        if (Given(m, p) >= cost) Begin(g, m, p);
                    }
            }
            bool here = false;
            for (int m = 0; m < MAPS; m++)
                foreach (var p in All)
                {
                    if (State(m, p) != 1 || LeftMin(m, p) > 0) continue;
                    Life.Set(K("xd", m, p), (int)(RealTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays + 1);
                    here |= m == Maps.cur;
                    news.Add(new Guests.Row { icon = p.icon, title = p.name + " · " + Maps.All[m].name, text = p.done, face = p.face });
                    if (!quiet) { g.ui.Notify(p.done, p.who); g.ui.Toast(p.name + Lang.T(" ở ") + Maps.All[m].name + Lang.T(" làm xong rồi!")); Sfx.Play("win"); }
                    if (DoneIn(m) == All.Length && Town.furn.Add("giay-khen"))
                    {
                        Room.AutoPlace("giay-khen");
                        g.ui.Notify(Lang.T("Bà con làm tờ giấy khen gửi con nè. Treo lên tường cho dì nở mày nở mặt với xóm.") + (Room.Stored("giay-khen") ? Room.GiftNote("giay-khen") : ""), Lang.T("Dì Nga"));
                    }
                }
            if (here) Rebuild(g);
            return news;
        }

        // khách ghé phòng nhắc chuyện công viên: mỗi người mỗi món một lần
        static readonly Tr<Dictionary<string, string>> _Talk = new Tr<Dictionary<string, string>>(() => new Dictionary<string, string>
        {
            { "sau:den", Lang.T("Tối qua ông ra công viên, đèn sáng trưng. Ông đi được hai vòng lận.") },
            { "phuc:den", Lang.T("Công viên có đèn rồi, anh chụp đêm khỏi vác chân máy theo.") },
            { "long:den", Lang.T("Công viên có đèn, giờ tối tui ra đó ngồi chờ đơn luôn.") },
            { "ut:hoa", Lang.T("Bồn hoa ngoài công viên nở rồi đó. Cô tưới buổi sáng, buổi chiều nhường con.") },
            { "nga:hoa", Lang.T("Dì đi ngang công viên thấy bồn hoa đẹp, hỏi ra mới biết có phần con góp.") },
            { "coba:hoa", Lang.T("Cô ngồi nghỉ kế bồn hoa ngoài công viên, bữa đó bán chạy ghê.") },
            { "thao:doc", Lang.T("Chị mới để thêm một cuốn ra góc đọc sách ngoài công viên. Em ra coi thử.") },
            { "lan:doc", Lang.T("Góc đọc sách có ai để lại cuốn thơ, lật ra thấy chữ tui. Ngại muốn xỉu.") },
            { "mai:doc", Lang.T("Chị đem máy ra góc đọc sách ngồi làm. Gió mát, có điều không có ổ cắm.") },
            { "tit:choi", Lang.T("Cầu tuột ngoài công viên trơn ghê anh! Em rủ được năm đứa ra chơi.") },
            { "bena:choi", Lang.T("Chú ơi công viên có cầu tuột rồi! Mẹ con cho chơi tới năm giờ chiều luôn.") },
            { "batu:choi", Lang.T("Chiều nào bà cũng ra công viên ngồi, nghe con nít cười là hết đau lưng.") },
            { "rau:nuoc", Lang.T("Đài nước ngoài công viên chảy nghe mát tai. Chú tính thả cần mà sợ người ta cười.") },
            { "nam:nuoc", Lang.T("Đại Ca thấy đài nước là đứng uống hoài, chú phải xin lỗi bà con.") },
            { "duy:nuoc", Lang.T("Em ôm đàn ra ngồi cạnh đài nước hát thử, có người cho năm ngàn.") },
            { "leu:nuoc", Lang.T("Phố giờ có đài nước rồi hả? Đỡ nhớ hồ chút xíu.") },
        });
        public static string GuestLine(Guest t)
        {
            foreach (var p in All)
            {
                string k = t.key + ":" + p.id;
                if (!_Talk.V.TryGetValue(k, out var s) || Life.N("gx:" + k) > 0 || !Any(p.id)) continue;
                Life.Set("gx:" + k, 1);
                return s;
            }
            return null;
        }

        // ---------- dựng trong công viên ----------
        class Anim { public SpriteRenderer sr; public Sprite[] fr; public float fps, ph; public Func<Game, bool> show; public Vector2 at; public bool bird; public float fly; }
        static readonly List<Anim> anims = new List<Anim>();
        static readonly List<Rect> mySolids = new List<Rect>();
        static readonly List<Vector3> myLights = new List<Vector3>();
        static readonly List<Stop> myStops = new List<Stop>();
        static Transform root; static World world; static float syncT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { anims.Clear(); mySolids.Clear(); myLights.Clear(); myStops.Clear(); root = null; world = null; syncT = 0; }

        // chỗ đặt trong công viên (px tính từ góc trên trái), theo map: hội phố, bến mới, hẻm rối, biển, sao mai
        static readonly Vector2[][] LampAt =
        {
            new[] { new Vector2(120, 123), new Vector2(182, 123), new Vector2(120, 262), new Vector2(182, 262) },
            new[] { new Vector2(120, 123), new Vector2(168, 123), new Vector2(120, 262), new Vector2(182, 262) },
            new[] { new Vector2(120, 123), new Vector2(168, 123), new Vector2(120, 262), new Vector2(182, 262) },
            new[] { new Vector2(123, 124), new Vector2(262, 123), new Vector2(120, 262), new Vector2(182, 262) },
            new[] { new Vector2(120, 123), new Vector2(262, 123), new Vector2(120, 262), new Vector2(168, 262) },
        };
        static readonly (string n, float x, float y)[][] BedAt =
        {
            new[] { ("hoa1", 204f, 126f), ("hoa2", 252f, 126f), ("hoa3", 42f, 178f), ("hoa4", 92f, 178f) },
            new[] { ("hoa2", 200f, 126f), ("hoa3", 250f, 126f), ("hoa1", 42f, 178f), ("hoa5", 96f, 178f) },
            new[] { ("hoa3", 200f, 126f), ("hoa1", 250f, 126f), ("hoa2", 42f, 178f), ("hoa4", 98f, 178f) },
            new[] { ("hoa1", 206f, 126f), ("hoa3", 42f, 178f), ("hoa2", 98f, 178f) },
            new[] { ("hoa2", 214f, 126f), ("hoa3", 42f, 178f), ("hoa1", 98f, 178f), ("hoa1", 194f, 178f), ("hoa3", 246f, 178f) },
        };
        static readonly Vector2[] ReadAt = { new Vector2(230, 100), new Vector2(208, 100), new Vector2(208, 104), new Vector2(87, 98), new Vector2(218, 240) };
        static readonly Vector2[] PlayAt = { new Vector2(42, 258), new Vector2(42, 252), new Vector2(42, 260), new Vector2(66, 248), new Vector2(66, 248) };
        static readonly Vector2[] SwingAt = { new Vector2(98, 270), new Vector2(98, 264), new Vector2(96, 264), new Vector2(100, 268), new Vector2(100, 268) };
        static readonly Vector2[] WaterAt = { new Vector2(56, 84), new Vector2(56, 84), new Vector2(44, 98), new Vector2(38, 96), new Vector2(56, 84) };
        static readonly Vector2[] BoardAt = { new Vector2(112, 52), new Vector2(112, 52), new Vector2(113, 64), new Vector2(178, 200), new Vector2(112, 52) };
        static Vector2 org;

        public static void Build(World w)
        {
            anims.Clear(); mySolids.Clear(); myLights.Clear(); myStops.Clear(); root = null; world = w;
            var g = Game.I;
            if (!On(g) || Maps.cur >= MAPS || !Art.Has("props/xom/bang")) return;
            Block park = Season.Park(w);
            if (park == null) return;
            org = new Vector2(park.ox * World.T, park.oy * World.T);
            root = new GameObject("GopXom").transform; root.SetParent(w.root, false);
            int m = Maps.cur;
            Put("bang", BoardAt[m]); Solid(BoardAt[m], 26, 8);
            Stop("bang", Lang.T("Bảng góp xóm"), Lang.T("Xem bảng"), BoardAt[m] + new Vector2(m == 3 ? -8 : 10, 10), 46);
            foreach (var p in All)
            {
                int st = State(m, p);
                if (st == 1) Site(p, m);
                else if (st == 2) Done(p, m);
            }
        }

        static Vector2 P(Vector2 v) => org + v;
        static SpriteRenderer Put(string name, Vector2 at, bool flip = false, float sort = 0)
        {
            var q = P(at);
            var sr = Art.SR("xom-" + name, Art.Spr("props/xom/" + name, Art.Bottom), q.x, q.y, Art.Sort(q.y + sort), root);
            sr.flipX = flip;
            return sr;
        }
        static void Solid(Vector2 at, float w, float h) { var q = P(at); var r = new Rect(q.x - w / 2, q.y - h, w, h); mySolids.Add(r); world.solids.Add(r); }
        static void Light(Vector2 at, float r) { var q = P(at); var l = new Vector3(q.x, q.y, r); myLights.Add(l); Season.Lights.Add(l); }
        static void Stop(string id, string name, string verb, Vector2 at, float label) { var q = P(at); myStops.Add(new Stop { kind = "xom", id = id, name = name, verb = verb, pos = q, labelY = q.y - label }); }
        static Anim Loop(string name, Sprite[] fr, Vector2 at, float fps, Func<Game, bool> show = null)
        {
            var q = P(at);
            var a = new Anim { sr = Art.SR("xom-" + name, fr[0], q.x, q.y, Art.Sort(q.y), root), fr = fr, fps = fps, show = show, at = q, ph = anims.Count * 1.7f };
            anims.Add(a);
            return a;
        }
        static Sprite[] Walk(string kind) // đứng thở, quay mặt ra ngoài
        {
            var l = new List<Sprite>();
            for (int i = 0; i < 6 && Art.Has("anim/" + kind + "-idle-down/f" + i); i++) l.Add(Art.Spr("anim/" + kind + "-idle-down/f" + i, Art.Bottom));
            return l.Count > 0 ? l.ToArray() : new[] { Art.Spr("people/" + kind, Art.Bottom) };
        }
        static Sprite[] Pose(string kind, int row) { var l = new Sprite[6]; for (int i = 0; i < 6; i++) l[i] = Art.Spr("anim/gs/" + kind, i * 16, row * 32, 16, 32, Art.Bottom); return l; }
        static bool Day(Game g) => g.Hour >= 6.5f && g.Hour < 18.5f && !g.weather.Raining;
        static bool Evening(Game g) => g.Hour >= 6.5f && g.Hour < 20.5f && !g.weather.Raining;

        static Vector2 Center(Proj p, int m) => p.id == "den" ? LampAt[m][0] : p.id == "hoa" ? new Vector2(BedAt[m][0].x, BedAt[m][0].y) : p.id == "doc" ? ReadAt[m] : p.id == "choi" ? PlayAt[m] : WaterAt[m];

        // đang làm: rào, vật liệu, một chú thợ
        static void Site(Proj p, int m)
        {
            var at = Center(p, m);
            bool big = p.id == "doc" || p.id == "choi" || p.id == "nuoc";
            float w = big ? 48 : 16;
            if (big)
            {
                Put("gach", at + new Vector2(-12, -14)); Put("go", at + new Vector2(16, -14));
                for (float x = -16; x <= 16; x += 16) Put("rao2", at + new Vector2(x, 4));
                Put("xo", at + new Vector2(-31, 6));
            }
            else { Put("rao2", at + new Vector2(0, 2)); Put("do-nghe", at + new Vector2(-15, 2)); }
            Solid(at + new Vector2(0, 4), w, big ? 22 : 8);
            Loop("tho", Walk(p.id == "den" || p.id == "nuoc" ? "ped-uncle" : "ped-man"), at + new Vector2(big ? 34 : 16, 6), 5, g => g.Hour >= 6 && g.Hour < 22);
            Stop("lam:" + p.id, p.name, Lang.T("Coi thợ làm"), at + new Vector2(0, 14), 52);
        }

        static void Done(Proj p, int m)
        {
            switch (p.id)
            {
                case "den":
                    foreach (var v in LampAt[m]) { Put("den", v); Solid(v, 6, 5); Light(v + new Vector2(0, -44), 26); Light(v + new Vector2(0, -8), 46); }
                    break;
                case "hoa":
                    foreach (var (n, x, y) in BedAt[m]) Put(n, new Vector2(x, y));
                    Put("co1", new Vector2(24, 146 - 20)); Put("co2", new Vector2(264, 176)); Put("co3", new Vector2(150 - 34, 200)); Put("co4", new Vector2(176, 210));
                    Stop("hoa", p.name, p.verb, new Vector2(BedAt[m][0].x, BedAt[m][0].y + 12), 34);
                    break;
                case "doc":
                {
                    var at = ReadAt[m];
                    Put("gian", at); Solid(at + new Vector2(-28, 0), 6, 5); Solid(at + new Vector2(28, 0), 6, 5);
                    Put("tu-sach", at + new Vector2(-21, 3)); Put("tu-sach2", at + new Vector2(21, 3)); Solid(at + new Vector2(-21, 3), 16, 6); Solid(at + new Vector2(21, 3), 16, 6);
                    Put("ghe-vuong", at + new Vector2(0, 2));
                    Loop("doc", Pose(m == 1 ? "thao" : m == 3 ? "sau" : m == 0 ? "girl" : m == 2 ? "lan" : "phuc", 2), at + new Vector2(0, 5), 4, Evening);
                    Light(at + new Vector2(0, -26), 34);
                    Stop("doc", p.name, p.verb, at + new Vector2(0, 12), 78);
                    break;
                }
                case "choi":
                {
                    var at = PlayAt[m]; bool castle = m >= 3;
                    Put(castle ? "lau" : "cautuot", at); Solid(at, castle ? 74 : 40, 14);
                    if (castle) { Loop("loxo", Art.Strip("props/xom/loxo-anim", 32, Art.Bottom), SwingAt[m], 8, null); Solid(SwingAt[m], 18, 6); }
                    else { Put("xichdu", SwingAt[m]); Solid(SwingAt[m], 26, 6); }
                    Loop("nhoc", Walk("ped-nhoc"), at + new Vector2(castle ? 44 : 30, 8), 7, Day);
                    Loop("be", Walk("ped-be"), at + new Vector2(castle ? -20 : -14, 12), 7, Day);
                    Stop("choi", p.name, p.verb, at + new Vector2(6, 16), castle ? 78 : 80);
                    break;
                }
                case "nuoc":
                {
                    var at = WaterAt[m];
                    Loop("nuoc", Art.Strip("props/xom/nuoc", 32, Art.Bottom), at, 9); Solid(at, 32, 16);
                    foreach (var (n, dx, dy) in new[] { ("bocau", -26f, 6f), ("bocau2", 24f, 10f), ("bocau", 14f, 16f) })
                    {
                        var a = Loop(n, new[] { Art.Spr("props/xom/" + n, Art.Bottom) }, at + new Vector2(dx, dy), 1, Day);
                        a.bird = true; a.sr.flipX = dx > 0;
                    }
                    Light(at + new Vector2(0, -16), 30);
                    Stop("nuoc", p.name, p.verb, at + new Vector2(0, 14), 60);
                    break;
                }
            }
        }

        public static int Props => root == null ? 0 : root.childCount; // chụp thử: mấy món đang dựng trong công viên
        public static void AddStops() { foreach (var s in myStops) Food.stops.Add(s); }

        // có món mới xong hay mới khởi công lúc đang ở map đó: dựng lại riêng cụm này
        static void Rebuild(Game g)
        {
            if (world == null || g.world != world) return;
            foreach (var r in mySolids) world.solids.Remove(r);
            foreach (var l in myLights) Season.Lights.Remove(l);
            foreach (var s in myStops) Food.stops.Remove(s);
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            Build(world);
            AddStops();
        }

        public static void Tick(Game g, float dt)
        {
            if (!On(g)) return;
            syncT -= Film.Dt;
            if (syncT <= 0) { syncT = 2; if (g.ui.modal == null && g.ui.minigame == null) Sync(g); }
            if (root == null || g.home != null) return;
            foreach (var a in anims)
            {
                bool on = a.show == null || a.show(g);
                if (a.bird) // chim bồ câu: xe tới gần thì bay, lát sau mới đậu lại
                {
                    if (a.fly <= 0 && on && Mathf.Abs(g.P.x - a.at.x) < 24 && Mathf.Abs(g.P.y - a.at.y) < 20) a.fly = 14;
                    if (a.fly > 0)
                    {
                        a.fly -= dt; float t = 14 - a.fly;
                        on &= t < 1.4f; float s = a.sr.flipX ? 1 : -1;
                        a.sr.transform.localPosition = Art.W(a.at.x + s * t * 70, a.at.y - t * 90 - Mathf.Abs(Mathf.Sin(t * 16)) * 4);
                        a.sr.sortingOrder = 21000;
                        if (a.fly <= 0) { a.sr.transform.localPosition = Art.W(a.at.x, a.at.y); a.sr.sortingOrder = Art.Sort(a.at.y); }
                    }
                }
                if (a.sr.enabled != on) a.sr.enabled = on;
                if (on && a.fr.Length > 1) a.sr.sprite = a.fr[(int)(g.clock * a.fps + a.ph) % a.fr.Length];
            }
        }

        // ---------- bấm vào ----------
        public static void Use(Game g, string id)
        {
            int m = Maps.cur;
            if (id == "bang") { Open(g, m); return; }
            if (id.StartsWith("lam:"))
            {
                var q = Array.Find(All, x => x.id == id.Substring(4));
                string[] w = { Lang.T("Thợ đang trộn hồ, mồ hôi nhỏ giọt."), Lang.T("Chú thợ ngậm cây viết chì, đo đi đo lại."), Lang.T("Tiếng cưa rẹt rẹt. Bà con đứng coi chật cả lối.") };
                g.ui.Say(() => new Vector2(g.P.x, g.P.y - 30), w[UnityEngine.Random.Range(0, 3)] + Lang.T(" Còn ") + Soon.Span(LeftMin(m, q)) + "."); Sfx.Play("select");
                return;
            }
            var p = Array.Find(All, x => x.id == id);
            if (p == null || p.act == null) return;
            string s = p.act[UnityEngine.Random.Range(0, p.act.Length)];
            float h = g.Hour;
            if (id == "hoa" && g.weather.Raining) s = Lang.T("Trời mưa rồi, hoa khỏi cần bạn tưới.");
            if (id == "choi" && !Day(g)) s = g.weather.Raining ? Lang.T("Mưa rồi, tụi nhỏ chạy về hết. Cầu tuột còn đọng nước.") : Lang.T("Cầu tuột vắng hoe. Tụi nhỏ về ăn cơm hết rồi.");
            if (id == "nuoc") { if (g.money < 1000) { g.ui.Toast(Lang.T("Hết cả tiền lẻ để thảy")); return; } g.money -= 1000; Sfx.Play("splash", .5f); }
            else Sfx.Play(id == "hoa" ? "splash" : "select", .5f);
            string k = "xu:" + m + id;
            if (!Life.Today(k)) { Life.Mark(k); Life.Soul(g, 2); }
            g.ui.Say(() => new Vector2(g.P.x, g.P.y - 30), s);
        }

        public static void Open(Game g, int map) { Sfx.Play("select"); g.ui.minigame = new XomScreen(g, Mathf.Clamp(map, 0, MAPS - 1)); }

        // Shot: bật sẵn mấy món (state 1 đang làm, 2 xong)
        public static void Test(Game g, int map, string ids, int state)
        {
            foreach (var p in All)
            {
                if (ids != "*" && !("," + ids + ",").Contains("," + p.id + ",")) continue;
                Life.Set(K("x", map, p), Cost(map, p)); Life.Set(K("xt", map, p), state == 2 ? 1 : Min + 200); Life.Set(K("xd", map, p), state == 2 ? 360 : 0);
            }
            if (map == Maps.cur) Rebuild(g);
        }
        public static void TestGive(int map, string id, int v) { var p = Array.Find(All, x => x.id == id); Life.Set(K("x", map, p), v); }
        public static void TestEnd(int map, string id) => Life.Set("xt" + map + ":" + id, Min - 1);
    }

    // ---------- bảng góp ----------
    public class XomScreen : IMinigame, IPadBook
    {
        readonly Game g; int map, sel, frames; Action pend;
        static readonly Color32 Paper = new Color32(255, 238, 212, 255), Bar = new Color32(214, 186, 150, 255);
        public XomScreen(Game g, int map) { this.g = g; this.map = map; }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        void Give(Xom.Proj p, int v) { Xom.Give(g, map, p, v); }
        public void Key(int n)
        {
            if (frames < 2) return;
            var p = Xom.All[sel]; int left = Xom.Cost(map, p) - Xom.Given(map, p);
            if (n == 0) Give(p, 50000); else if (n == 1) Give(p, 200000); else if (n == 2) Give(p, left);
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            if (Inp.Down(K.Down)) sel = (sel + 1) % Xom.All.Length;
            if (Inp.Down(K.Up)) sel = (sel + Xom.All.Length - 1) % Xom.All.Length;
            for (int d = -1; d <= 1; d += 2)
                if (Inp.Down(d < 0 ? K.Left : K.Right)) for (int k = 1; k < Xom.MAPS; k++) { int m = (map + d * k + Xom.MAPS * 2) % Xom.MAPS; if (Maps.Open(m)) { map = m; break; } }
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 6, 592, 348);
            c.TextOutlined(u.F12, Lang.T("Góp xóm"), 40, 11, Pal.White, 0);
            c.TextOutlined(u.F10, Lang.T("Tiền của bạn: ") + Data.K(g.money), 600, 13, Pal.WallYLight, 2);
            // 5 công viên
            for (int m = 0; m < Xom.MAPS; m++)
            {
                var r = new RectInt(36 + m * 114, 30, 110, 24);
                bool open = Maps.Open(m);
                GridShop.WoodBtn(c, r, m == map);
                int dn = Xom.DoneIn(m);
                c.TextOutlined(u.F10, u.Fit(u.F10, open ? Maps.All[m].name.Replace(Lang.T("Thị trấn "), "") + (dn > 0 ? " " + dn + "/5" : "") : Lang.T("Chưa mở"), 104), r.x + 55, r.y + 6, open ? Pal.White : Pal.Concrete, 1);
                if (click && open && r.Contains(ms)) { map = m; Sfx.Play("click"); return; }
            }
            int y = 60;
            for (int i = 0; i < Xom.All.Length; i++, y += 51)
            {
                var p = Xom.All[i]; int cost = Xom.Cost(map, p), have = Mathf.Min(cost, Xom.Given(map, p)), st = Xom.State(map, p);
                var row = new RectInt(36, y, 568, 48);
                if (click && row.Contains(ms)) sel = i;
                c.Fill(row.x, row.y, row.width, row.height, i == sel ? Pal.WallYLight : Pal.Outline); c.Fill(row.x + 2, row.y + 2, row.width - 4, row.height - 4, Paper);
                Pic(c, p, row.x + 4, row.y + 4, st);
                int x = row.x + 58;
                c.Text(u.F12, p.name, x, y + 2, Pal.Outline, 0);
                c.Text(u.F10, u.Fit(u.F10, p.desc, 270), x, y + 18, Pal.TealDark, 0);
                if (st == 0)
                {
                    c.Fill(x, y + 34, 160, 9, Pal.Outline); c.Fill(x + 1, y + 35, 158, 7, Bar);
                    if (have > 0) c.Fill(x + 1, y + 35, Mathf.Max(2, (int)(158L * have / cost)), 7, Pal.Teal);
                    c.Text(u.F10, Data.K(have) + " / " + Data.K(cost), x + 168, y + 31, Pal.Outline, 0);
                    int left = cost - have, bx = row.xMax - 230;
                    var bs = new[] { (Lang.T("Góp 50k"), 50000), (Lang.T("Góp 200k"), 200000), (Lang.T("Góp đủ"), left) };
                    for (int k = 0; k < 3; k++)
                    {
                        var r = new RectInt(bx + k * 76, y + 9, 72, 30);
                        if (k < 2 && bs[k].Item2 >= left) continue; // còn ít hơn mức này: chỉ cần nút góp đủ
                        bool can = g.money >= bs[k].Item2;
                        GridShop.WoodBtn(c, r, can && r.Contains(ms));
                        c.TextOutlined(u.F10, bs[k].Item1, r.x + 36, k == 2 ? r.y + 3 : r.y + 9, can ? Pal.White : Pal.Concrete, 1);
                        if (k == 2) c.TextOutlined(u.F10, Data.K(left), r.x + 36, r.y + 15, can ? Pal.WallYLight : Pal.Concrete, 1);
                        if (click && r.Contains(ms)) { int v = bs[k].Item2; pend = () => Give(p, v); }
                    }
                }
                else
                {
                    string s = st == 1 ? Lang.T("Thợ đang làm, còn ") + Soon.Span(Xom.LeftMin(map, p)) : Lang.T("Xong ngày ") + Xom.DoneDate(map, p).ToString("dd/MM/yyyy");
                    c.Text(u.F10, s, x, y + 32, st == 1 ? Pal.OrangeDark : Pal.TealDark, 0);
                    if (st == 1) // thanh thợ làm
                    {
                        int all = p.hours * 60, done = Mathf.Clamp(all - Xom.LeftMin(map, p), 0, all);
                        c.Fill(row.xMax - 230, y + 19, 218, 10, Pal.Outline); c.Fill(row.xMax - 229, y + 20, 216, 8, Bar);
                        c.Fill(row.xMax - 229, y + 20, Mathf.Max(2, 216 * done / all), 8, Pal.OrangeLight);
                    }
                    else c.Text(u.F12, Lang.T("Có phần của bạn"), row.xMax - 12, y + 16, Pal.TealDark, 2);
                }
            }
            c.TextOutlined(u.F10, Lang.T("Bà con cũng góp thêm mỗi ngày một ít. Làm xong là ở lại phố luôn."), 40, 320, Pal.White, 0);
            c.TextOutlined(u.F10, Pad.On ? "" : Lang.T("1 2 3: góp · trái phải: đổi công viên · Esc: đóng"), 40, 334, Pal.WallYLight, 0);
            if (pend != null) { var a = pend; pend = null; a(); return; }
            if (click && !new RectInt(24, 6, 592, 348).Contains(ms)) Close();
        }

        // hình nhỏ của món trong ô 44x40 (cắt phần giữa cho vừa)
        static void Pic(Canvas32 c, Xom.Proj p, int x, int y, int st)
        {
            c.Fill(x, y, 48, 40, Pal.Outline); c.Fill(x + 1, y + 1, 46, 38, new Color32(150, 196, 110, 255));
            if (!Art.Has(p.icon)) return;
            var im = Art.Img(p.icon);
            if (p.id == "nuoc") im = im.Sub(0, 0, 32, im.h);
            if (im.h > 38 || im.w > 46) im = im.Sub(Mathf.Max(0, (im.w - 46) / 2), 0, Mathf.Min(46, im.w), Mathf.Min(38, im.h));
            TopView.Blit(c, im, x + 24, y + 39 - (im.h < 30 ? (38 - im.h) / 2 : 0), 1);
        }
    }
}
