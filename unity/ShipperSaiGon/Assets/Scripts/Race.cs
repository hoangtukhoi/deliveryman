// Bản 1.4 "Đường đua" (PLAN_1.4.md): mỗi map một đường đua chạy qua phố thật, xe cộ vẫn chạy, đèn đỏ vẫn có CSGT.
// Hai kiểu: chạy tính giờ (có xe ma của lần chạy nhanh nhất) và đấu tay đôi với tay đua của map đó.
// Đồng hồ trong game đứng yên lúc đua (đua xong tua 15 phút), không đói, không ra đơn.
// Phần thưởng: tiền lần đầu đạt huy chương, sơn xe hiếm (Art.paint). Số đếm để trong Life, không đổi cấu trúc bản lưu:
//   rc_best:<map> (phần trăm giây), rc_medal:<map> (0..3), rc_win:<map>, rc_day:<map>, paint (đang sơn), paint:<id> (đã có)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Course
    {
        public string map, name;
        public Vector2Int[] nodes;                     // các ngã tư góc cua (k, j), vòng kín, bắt đầu ở nodes[0]
        public readonly List<Vector2> gates = new List<Vector2>(); // tâm từng cổng: GIỮA mỗi đoạn đường (không đặt ở ngã tư, chỗ đó hay kẹt), cổng cuối = vạch đích ở cổng xuất phát
        public readonly List<Vector2> gateDir = new List<Vector2>(); // hướng chạy qua từng cổng
        public readonly List<float> gateS = new List<float>();       // quãng đường từ chỗ xuất phát tới từng cổng
        public Vector2 start, dir;                     // chỗ đứng xuất phát, hướng chạy đoạn đầu
        public float len;
        public readonly HashSet<int> segs = new HashSet<int>(); // các đoạn đường thuộc vòng đua (Race.Seg)
        public float Gold => Mathf.Round(len / 84f);   // giây
        public float Silver => Mathf.Round(len / 72f);
        public float Bronze => Mathf.Round(len / 60f);
    }

    public class RivalDef
    {
        public string map, name, face, bike, hi, lose, win, paint;
        public float speed;
    }

    public class PaintDef
    {
        public string id, name, how;
        public int price;      // > 0: mua ở gara; 0: phải giành được
        public Color32[] ramp;
    }

    public static class Race
    {
        // --- chỉnh ở đây ---
        public const float COUNT = 3, RED_PEN = 3, GATE_R = 46, FIN_R = 34, SKIP_MIN = 15;
        static readonly int[] MedalPay = { 0, 60000, 100000, 200000 }; // lần đầu đạt đồng / bạc / vàng (đạt thẳng vàng thì nhận cả ba)
        public const int REMATCH_PAY = 30000;

        static Color32 H(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8 & 255), (byte)(v & 255), 255);
        static Color32[] R(int l, int m, int d) => new[] { H(l), H(m), H(d) };

        public static PaintDef[] Paints => _Paints.V;
        static readonly Tr<PaintDef[]> _Paints = new Tr<PaintDef[]>(() => new[]
        {
            new PaintDef { id = "", name = Lang.T("Sơn zin"), how = Lang.T("Màu gốc của xe.") },
            new PaintDef { id = "do", name = Lang.T("Đỏ lửa"), price = 300000, ramp = R(0xff6a4a, 0xe0301c, 0x9a1c14) },
            new PaintDef { id = "la", name = Lang.T("Xanh lá chuối"), price = 300000, ramp = R(0x9ae06a, 0x56b03a, 0x2e7028) },
            new PaintDef { id = "chanh", name = Lang.T("Vàng chanh"), price = 400000, ramp = R(0xfff07a, 0xf0c43a, 0xb08420) },
            new PaintDef { id = "hong", name = Lang.T("Hồng phấn"), price = 400000, ramp = R(0xffb8d8, 0xf07aa8, 0xa84470) },
            new PaintDef { id = "cam", name = Lang.T("Cam đua"), how = Lang.T("Thắng Tí Bốc Đầu ở Thị trấn Hội Phố."), ramp = R(0xffb060, 0xf07820, 0xa84a14) },
            new PaintDef { id = "tim", name = Lang.T("Tím đêm"), how = Lang.T("Thắng Bà Sáu Cub ở Phường Bến Mới."), ramp = R(0xc8a0ff, 0x8a5ad8, 0x4e2e8a) },
            new PaintDef { id = "dien", name = Lang.T("Xanh điện"), how = Lang.T("Thắng Long Hẻm ở Xóm Hẻm Rối."), ramp = R(0x9af8ff, 0x30c8e8, 0x1a7898) },
            new PaintDef { id = "ninja", name = Lang.T("Đen nhám"), how = Lang.T("Thắng Chị Ninja Lead ở Biển Hạnh Phúc."), ramp = R(0x5a5a66, 0x3a3a44, 0x24242c) },
            new PaintDef { id = "bac", name = Lang.T("Bạc ánh kim"), how = Lang.T("Huy chương bạc trở lên ở mọi đường đua."), ramp = R(0xf4f6fc, 0xc0c6d6, 0x7c8296) },
            new PaintDef { id = "vang", name = Lang.T("Vàng 24K"), how = Lang.T("Huy chương vàng ở mọi đường đua."), ramp = R(0xfff2a0, 0xe8b830, 0x9a6a10) },
            // bản 1.5: thêm ở cuối, màu đang dùng lưu theo số thứ tự
            new PaintDef { id = "neon", name = Lang.T("Hồng neon"), how = Lang.T("Thắng Cậu Ba Siêu Xe ở Phố Mới Sao Mai."), ramp = R(0xff9cf0, 0xff3cc8, 0x9a1a80) },
            // bản 1.7
            new PaintDef { id = "matroi", name = Lang.T("Xanh ma trơi"), how = Lang.T("Thắng shipper ma Tư Đèn trên Đồi Sương Mù."), ramp = R(0xc8ffe0, 0x7ae0b0, 0x2e8a68) },
        });

        public static RivalDef[] Rivals => _Rivals.V;
        static readonly Tr<RivalDef[]> _Rivals = new Tr<RivalDef[]>(() => new[]
        {
            new RivalDef { map = "hoi_pho", name = Lang.T("Tí Bốc Đầu"), face = "con-trai", bike = "vehicles/moto/rival-1", speed = 86, paint = "cam",
                hi = Lang.T("Anh shipper hả? Chạy một vòng với em đi. Thua thì bao em ly trà tắc nha!"),
                lose = Lang.T("Ủa, xe chở hàng mà chạy dữ vậy? Thôi, trà tắc em bao. Nước sơn cam này em để dành, cho anh luôn."),
                win = Lang.T("Về tập thêm đi anh! Ở thị trấn này em chưa thua ai đâu nha.") },
            new RivalDef { map = "ben_moi", name = Lang.T("Bà Sáu Cub"), face = "ba-cu", bike = "vehicles/moto/npc-4", speed = 94, paint = "tim",
                hi = Lang.T("Con Cub năm chục của bà chạy từ hồi con chưa đẻ. Phường này hẻm nào bà cũng thuộc. Đua không con?"),
                lose = Lang.T("Trời đất, bà già rồi, mắt kém. Thôi bà phục. Lon sơn tím này hồi xưa bà tính sơn xe, giờ cho con."),
                win = Lang.T("Hì hì, gừng càng già càng cay con ơi. Mai mốt ghé đua tiếp nha con.") },
            new RivalDef { map = "hem_roi", name = Lang.T("Long Hẻm"), face = "long", bike = "vehicles/moto/npc-5", speed = 104, paint = "dien",
                hi = Lang.T("Xóm này là sân nhà anh. Ổ gà chỗ nào, mèo nằm chỗ nào anh biết hết. Dám chạy không?"),
                lose = Lang.T("Được, có nghề. Từ nay hẻm này chia đôi. Cầm lon sơn xanh điện của anh đi, sơn lên cho ngầu."),
                win = Lang.T("Hẻm Rối đâu phải chỗ để chạy dạo. Luyện thêm rồi quay lại.") },
            new RivalDef { map = "nuoc_len", name = Lang.T("Chị Ninja Lead"), face = "ninja-lead", bike = "vehicles/moto/npc-2", speed = 114, paint = "ninja",
                hi = Lang.T("Áo chống nắng, bao tay, khẩu trang, kiếng đen. Đường biển này chị thuộc như lòng bàn tay."),
                lose = Lang.T("Em chạy giỏi thiệt. Chị tặng em màu đen nhám, kiểu ninja đó. Nhớ đội nón đàng hoàng nghen."),
                win = Lang.T("Gió biển thổi bay luôn em rồi. Về đổi xe xịn hơn đi rồi tính.") },
            new RivalDef { map = "sao_mai", name = Lang.T("Cậu Ba Siêu Xe"), face = "cau-ba", bike = "vehicles/moto/rival-2", speed = 122, paint = "neon",
                hi = Lang.T("Xe anh độ hết ba chục triệu, pô kêu như máy bay. Phố mới đường rộng, chạy cho đã. Em dám làm một vòng không?"),
                lose = Lang.T("Ủa... xe zin mà chạy vậy hả? Thôi được, anh phục. Màu hồng neon này anh tính sơn, mà sợ ba la, cho em luôn."),
                win = Lang.T("Thấy chưa, tiền nào của nấy. Em chạy cũng khá đó, độ thêm xe rồi quay lại.") },
            new RivalDef { map = "doi_suong_mu", name = Lang.T("Shipper ma Tư Đèn"), face = "anh-tu", bike = "vehicles/moto/npc-4", speed = 108, paint = "matroi",
                hi = Lang.T("Ba chục năm anh chạy vòng vòng cái đồi này, nhắm mắt cũng thuộc. Đua một vòng hông em? Anh hông chạy xuyên bia mộ đâu, hứa."),
                lose = Lang.T("Trời, thua người sống! Ma cả đồi cười anh cho coi. Nè, lon sơn xanh ma trơi, sơn lên chạy đêm ai cũng tưởng em là ma."),
                win = Lang.T("Hehe, đường này anh chạy ba chục năm rồi em ơi. Mà em chạy hay đó, hồi đó mà có em giao giùm thì Bà Bảy đâu có chờ.") },
        });

        // vòng đua của từng map (ngã tư góc cua, theo khối nhà). Đoạn đầu luôn chạy dọc để cổng xuất phát căng ngang đường.
        static readonly Dictionary<string, int[]> Plans = new Dictionary<string, int[]>
        {
            { "hoi_pho", new[] { 0,0, 0,3, 4,3, 4,1, 2,1, 2,0 } },
            { "ben_moi", new[] { 1,1, 1,4, 0,4, 0,5, 4,5, 4,2, 2,2, 2,1 } },
            { "hem_roi", new[] { 1,0, 1,3, 3,3, 3,5, 5,5, 5,1, 3,1, 3,0 } },
            { "nuoc_len", new[] { 2,0, 2,3, 0,3, 0,4, 5,4, 5,1, 3,1, 3,0 } },
            { "sao_mai", new[] { 0,0, 0,4, 2,4, 2,2, 5,2, 5,0 } },
            { "doi_suong_mu", new[] { 0,0, 0,3, 2,3, 2,1, 4,1, 4,0 } },
        };
        static string NameOf(string map) => map == "hoi_pho" ? Lang.T("Vòng Hội Phố") : map == "ben_moi" ? Lang.T("Vòng Bến Mới") : map == "hem_roi" ? Lang.T("Vòng Hẻm Rối") : map == "sao_mai" ? Lang.T("Vòng Đại Lộ Kính") : map == "doi_suong_mu" ? Lang.T("Vòng Nghĩa Trang Đêm") : Lang.T("Vòng Ven Biển");

        // ---------- trạng thái ----------
        public static Course course;      // đường đua của map đang đứng (null nếu không có)
        public static bool On, Duel;
        static int next;                  // cổng kế tiếp
        static float t, count, pen, recT, msgT;
        static string msg;
        static RivalDef rival;
        static float rS, rSp; static bool rDone; static float rTime; // xe đối thủ: quãng đường đã chạy trên vòng, tốc độ
        static readonly List<Vector3> rec = new List<Vector3>(), ghost = new List<Vector3>();
        static SpriteRenderer rivalSr, ghostSr;
        static Sprite[] rivalSet, ghostSet;
        static readonly List<GameObject> cones = new List<GameObject>();
        static Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; course = null; cones.Clear(); }

        static Game G => Game.I;
        public static float Time => t;
        public static bool Counting => On && count > 0;
        public static RivalDef RivalHere => course == null ? null : Array.Find(Rivals, r => r.map == course.map);
        static string Map => Maps.Cur.id;

        // ---------- dựng đường đua khi dựng map ----------
        static Vector2 Node(int k, int j) => new Vector2(k * World.BP + World.RW * World.T / 2f, j * World.BP + World.RW * World.T / 2f);

        const float LEAD = 74, ARCH = 50; // chỗ xuất phát và cổng gỗ cách tâm ngã tư đầu bao xa

        // số hiệu một đoạn đường: ngang = từ ngã tư (k, j) sang (k+1, j); dọc = từ (k, j) xuống (k, j+1)
        static int Seg(bool ew, int k, int j) => (ew ? 10000 : 0) + k * 100 + j;

        // đang đua: đoạn đường này cấm xe 4 bánh (Traffic hỏi trước khi rẽ, d = hướng ra khỏi ngã tư k, j)
        public static bool ClosedTo(int d, int k, int j) => On && course != null && course.segs.Contains(Seg(d % 2 == 0, d == 2 ? k - 1 : k, d == 3 ? j - 1 : j));

        // điểm này nằm trên vòng đua (kể cả ngã tư dọc vòng)
        public static bool OnCourse(float x, float y)
        {
            if (course == null) return false;
            for (int i = 0; i < course.nodes.Length; i++)
            {
                var a = course.nodes[i]; var b = course.nodes[(i + 1) % course.nodes.Length];
                Vector2 p = Node(a.x, a.y), q = Node(b.x, b.y);
                if (x > Mathf.Min(p.x, q.x) - 60 && x < Mathf.Max(p.x, q.x) + 60 && y > Mathf.Min(p.y, q.y) - 60 && y < Mathf.Max(p.y, q.y) + 60) return true;
            }
            return false;
        }

        static bool RoadLine(World w, Vector2 a, Vector2 b)
        {
            float d = Vector2.Distance(a, b);
            for (float s = 0; s <= d; s += 12)
            {
                var p = Vector2.Lerp(a, b, s / Mathf.Max(1, d));
                byte tl = w.TileAt(p.x, p.y);
                if (tl != World.RD && tl != World.GS) return false;
            }
            return true;
        }

        public static void Build(World w)
        {
            On = false; course = null; cones.Clear();
            if (G != null && G.challenge) return;
            var m = w.map;
            if (!Plans.TryGetValue(m.id, out var pl)) return;
            var c = new Course { map = m.id, name = NameOf(m.id) };
            var k = pl;
            int n = k.Length / 2;
            c.nodes = new Vector2Int[n];
            for (int i = 0; i < n; i++) c.nodes[i] = new Vector2Int(Mathf.Clamp(k[2 * i], 0, m.nbx), Mathf.Clamp(k[2 * i + 1], 0, m.nby));
            bool ok = true;
            for (int i = 0; i < n && ok; i++)
            {
                var a = c.nodes[i]; var b = c.nodes[(i + 1) % n];
                if (a.x != b.x && a.y != b.y || !RoadLine(w, Node(a.x, a.y), Node(b.x, b.y))) ok = false;
            }
            if (!ok) // vòng đặt sẵn vướng chỗ không phải đường: chạy vòng ngoài cùng của map
            {
                Debug.LogWarning("Race: vòng " + m.id + " không hợp lệ, dùng vòng ngoài");
                c.nodes = new[] { new Vector2Int(0, 0), new Vector2Int(0, m.nby), new Vector2Int(m.nbx, m.nby), new Vector2Int(m.nbx, 0) };
            }
            var n0 = Node(c.nodes[0].x, c.nodes[0].y);
            c.dir = (Node(c.nodes[1].x, c.nodes[1].y) - n0).normalized;
            c.start = n0 + c.dir * LEAD;
            // cổng ở giữa mỗi đoạn đường; giữa hai cổng liền nhau luôn có đúng một ngã tư nên không lạc được
            for (int i = 0; i < c.nodes.Length; i++)
            {
                var a = c.nodes[i]; var b = c.nodes[(i + 1) % c.nodes.Length];
                int steps = Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y);
                var st = new Vector2Int(Math.Sign(b.x - a.x), Math.Sign(b.y - a.y));
                for (int s = 0; s < steps; s++)
                {
                    int k0 = a.x + st.x * s, j0 = a.y + st.y * s;
                    c.gates.Add(Node(k0, j0) + new Vector2(st.x, st.y) * (World.BP / 2f));
                    c.gateDir.Add(st);
                    c.gateS.Add(c.len + s * World.BP + World.BP / 2f - LEAD);
                    c.segs.Add(Seg(st.x != 0, Mathf.Min(k0, k0 + st.x), Mathf.Min(j0, j0 + st.y)));
                }
                c.len += steps * World.BP;
            }
            c.gates.Add(n0 + c.dir * ARCH); c.gateDir.Add(c.dir); c.gateS.Add(c.len + ARCH - LEAD);
            course = c;
            root = new GameObject("Race").transform;
            root.SetParent(w.root, false);
            if (Art.Has("race/arch"))
            {
                var ap = n0 + c.dir * ARCH;
                Art.SR("RaceArch", Art.Spr("race/arch", Art.Bottom), ap.x, ap.y, 20003, root);
                var fp = Stand;
                Art.SR("RaceFlag", Art.Spr("race/flag", Art.Bottom), fp.x + 10, fp.y - 2, Art.Sort(fp.y - 2), root);
            }
        }

        // trạm đăng ký: trên vỉa hè cạnh chân cổng
        public static Vector2 Stand => course.start - course.dir * 24 + new Vector2(Mathf.Abs(course.dir.y), Mathf.Abs(course.dir.x)) * 52;

        public static void AddStop(World w)
        {
            if (course == null || G == null || G.challenge) return;
            var p = Stand;
            Food.stops.Add(new Stop { kind = "race", name = Lang.T("Đường đua"), pos = p, labelY = p.y - 50 });
        }

        // ---------- trạm đăng ký ----------
        public static void Booth(Game g)
        {
            if (course == null || g.challenge) return;
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, giao xong rồi hãy đua")); return; }
            if (g.P.onFoot) { g.ui.Toast(Lang.T("Lên xe rồi mới đua được")); return; }
            var rv = RivalHere;
            int medal = Life.N("rc_medal:" + Map), best = Life.N("rc_best:" + Map);
            bool won = Life.N("rc_win:" + Map) > 0;
            string who = Lang.T("Anh Tư Cờ Caro");
            string info = course.name + ": " + course.gates.Count + Lang.T(" cổng. ")
                + Lang.T("Vàng ") + Data.MMSS(course.Gold) + Lang.T(" · Bạc ") + Data.MMSS(course.Silver) + Lang.T(" · Đồng ") + Data.MMSS(course.Bronze) + ". "
                + (best > 0 ? Lang.T("Kỷ lục của em: ") + Clock(best / 100f) + ". " : "")
                + Lang.T("Đường đua cấm xe hơi, xe máy vẫn chạy. Vượt đèn đỏ bị cộng ") + (int)RED_PEN + Lang.T(" giây.");
            var opts = new List<(string, Action)>
            {
                (Lang.T("Chạy tính giờ") + (best > 0 ? Lang.T(" (có xe ma)") : ""), () => Begin(g, false)),
            };
            if (rv != null) opts.Add(((won ? Lang.T("Đấu lại với ") : Lang.T("Thách đấu ")) + rv.name, () => Challenge(g, rv)));
            opts.Add((Lang.T("Bảng kỷ lục"), () => g.ui.Open(Records())));
            opts.Add((Lang.T("Thôi"), null));
            Life.Ask(g, Lang.T("Đường đua · ") + Maps.Cur.name, "khach-nam", new[] { (who, info) }, opts.ToArray());
        }

        static void Challenge(Game g, RivalDef rv)
        {
            Life.Ask(g, rv.name, rv.face, new[] { (rv.name, rv.hi) },
                (Lang.T("Chơi luôn"), () => Begin(g, true)),
                (Lang.T("Để bữa khác"), null));
        }

        // ---------- bắt đầu / kết thúc ----------
        static void Begin(Game g, bool duel)
        {
            if (course == null) return;
            Stop();
            On = true; Duel = duel; next = 0; t = 0; pen = 0; count = COUNT; recT = 0; msg = null;
            rec.Clear();
            g.orders.offers.Clear();
            g.ui.phoneOpen = false;
            var c = course;
            var right = new Vector2(-c.dir.y, c.dir.x);
            g.P.x = c.start.x + right.x * 12; g.P.y = c.start.y + right.y * 12;
            g.P.a = Mathf.Atan2(c.dir.y, c.dir.x);
            g.P.sp = g.P.vx = g.P.vy = 0;
            g.SnapCamera();
            root = root != null ? root : g.world.root;
            g.inc.ClearRoad();       // dẹp rạp cưới, trâu bò, công trường đang chắn đường
            g.traffic.ClearCourse(); // ô tô, xe buýt trên vòng đua tạm cất, đua xong trả lại
            // cọc tiêu hai bên mỗi cổng
            if (Art.Has("race/cone"))
            {
                var sp = Art.Spr("race/cone", Art.Bottom);
                for (int i = 0; i < c.gates.Count; i++)
                {
                    var gp = c.gates[i]; var d = c.gateDir[i];
                    var nr = new Vector2(-d.y, d.x);
                    for (int s = -1; s <= 1; s += 2) { var p = gp + nr * 30 * s; cones.Add(Art.SR("Cone", sp, p.x, p.y, Art.Sort(p.y), root).gameObject); }
                }
            }
            rival = duel ? RivalHere : null;
            rS = -20; rSp = 0; rOff = rWant = -12; rDone = false; rTime = 0;
            if (rival != null)
            {
                rivalSet = Moto.Load(rival.bike);
                if (rivalSet != null) rivalSr = Art.SR("Rival", rivalSet[0], g.P.x, g.P.y, 0, root);
                if (rivalSr != null && Maps.Cur.haunt) rivalSr.color = new Color(.7f, 1f, .85f, .6f); // xe ma: mờ, ánh xanh
            }
            if (rivalSr != null) { rPos = RivalAt(out var rd); ShowRival(rd); }
            ghost.Clear();
            if (!duel) LoadGhost();
            if (ghost.Count > 0)
            {
                ghostSet = Moto.Load("anim/" + Upgrades.BikeArt + "-moto");
                if (ghostSet != null) { ghostSr = Art.SR("Ghost", ghostSet[0], g.P.x, g.P.y, 0, root); ghostSr.color = new Color(.75f, .95f, 1f, .45f); }
            }
            if (rival != null) Say(g, Lang.T("Ba, hai, một... Dzô!"));
            Sfx.Play("select");
        }

        // cảnh chụp thử (Shot.cs): vào đua, bỏ đếm ngược, đặt mình ở cổng gate, đối thủ chạy trước một chút
        public static void Test(Game g, bool duel, int gate, float lead)
        {
            Begin(g, duel);
            count = 0; t = 20; next = gate;
            var c = course;
            var d = c.gateDir[gate];
            g.P.x = c.gates[gate].x - d.x * 90 + d.y * 12; g.P.y = c.gates[gate].y - d.y * 90 - d.x * 12; g.P.a = Mathf.Atan2(d.y, d.x); g.P.sp = 60;
            g.SnapCamera();
            rS = Progress(g) + lead; rSp = 80; if (rivalSr != null) rPos = RivalAt(out _);
        }

        // sáng ra: báo một lần là có đường đua (bản lưu cũ lẫn ván mới, từ ngày 2)
        public static void Morning(Game g)
        {
            if (g.challenge || g.trial || g.day < 2 || Life.N("rc_hello") > 0) return;
            Life.Set("rc_hello", 1);
            g.ui.Toast(Lang.T("Mỗi khu có một đường đua, tìm lá cờ caro trên bản đồ điện thoại (Tab)"));
        }

        public static void Stop()
        {
            foreach (var o in cones) if (o != null) UnityEngine.Object.Destroy(o);
            cones.Clear();
            if (rivalSr != null) UnityEngine.Object.Destroy(rivalSr.gameObject);
            if (ghostSr != null) UnityEngine.Object.Destroy(ghostSr.gameObject);
            rivalSr = ghostSr = null;
            if (On) G?.traffic?.Restore();
            On = false;
        }

        public static void Quit(Game g)
        {
            Life.Ask(g, Lang.T("Bỏ cuộc?"), "shipper", new[] { (Lang.T("Mình"), Lang.T("Đang đua mà. Bỏ ngang thì lần này không tính.")) },
                (Lang.T("Đua tiếp"), null),
                (Lang.T("Bỏ cuộc"), () => { Stop(); g.ui.Toast(Lang.T("Đã bỏ cuộc")); g.orders.offerTimer = 1; }),
                (Lang.T("Tạm dừng game"), () => g.ui.minigame = new PauseMenu(g)));
        }

        // vượt đèn đỏ lúc đua: không phạt tiền, cộng giây (Player.cs)
        public static void RedLight(Game g)
        {
            pen += RED_PEN;
            Flash(Lang.T("Vượt đèn đỏ +") + (int)RED_PEN + "s");
            g.ui.Float(g.P.x, g.P.y - 30, "+" + (int)RED_PEN + "s", Pal.RedLight);
        }

        static void Flash(string s) { msg = s; msgT = 1.6f; }
        static void Say(Game g, string s) { var rv = rivalSr; if (rv != null) g.ui.Say(() => Ui.PosOf(rv) + new Vector2(0, -34), s); }

        // ---------- mỗi khung ----------
        public static void Update(Game g, float dt)
        {
            if (!On) return;
            msgT -= dt;
            if (count > 0)
            {
                int before = Mathf.CeilToInt(count);
                count -= dt;
                g.P.hold = Mathf.Max(g.P.hold, .05f);
                if (Mathf.CeilToInt(count) != before) Sfx.Play(count <= 0 ? "select" : "click", 1, count <= 0 ? 1.4f : 1f);
                if (count > 0) return;
                g.P.hold = 0;
            }
            t += dt;
            // ghi lại để làm xe ma
            if ((recT -= dt) <= 0) { recT = .1f; rec.Add(new Vector3(g.P.x, g.P.y, g.P.a)); }
            // qua cổng
            var c = course;
            if (Vector2.Distance(new Vector2(g.P.x, g.P.y), c.gates[next]) < (next == c.gates.Count - 1 ? FIN_R : GATE_R))
            {
                next++;
                if (next >= c.gates.Count) { Finish(g); return; }
                Sfx.Play("pick", .6f, 1 + next * .02f);
            }
            UpdateRival(g, dt);
            UpdateGhost();
        }

        // vị trí (tim đường) trên vòng theo quãng đường s tính từ chỗ xuất phát; quá một vòng thì đi tiếp đoạn đầu
        static Vector2 At(float s, out Vector2 dir)
        {
            var c = course;
            s = Mathf.Repeat(s + LEAD, c.len);
            for (int i = 0; i < c.nodes.Length; i++)
            {
                var n = c.nodes[i]; var m = c.nodes[(i + 1) % c.nodes.Length];
                Vector2 a = Node(n.x, n.y), b = Node(m.x, m.y);
                float d = Vector2.Distance(a, b);
                dir = (b - a).normalized;
                if (s <= d) return a + dir * s;
                s -= d;
            }
            dir = c.dir;
            return c.start;
        }

        // còn bao xa tới góc cua kế tiếp (để đối thủ giảm tốc)
        static float ToCorner(float s)
        {
            float acc = -LEAD;
            var c = course;
            Vector2 a = Node(c.nodes[0].x, c.nodes[0].y);
            for (int i = 1; i <= c.nodes.Length; i++)
            {
                var b = c.nodes[i % c.nodes.Length];
                var bp = Node(b.x, b.y);
                acc += Vector2.Distance(a, bp);
                if (acc > s) return acc - s;
                a = bp;
            }
            return 9999;
        }

        // ---------- đối thủ: né xe cho đẹp mắt nhưng không bao giờ phải dừng: kẹt thì chạy xuyên, không chờ đèn đỏ (user chốt 2026-12-25) ----------
        static readonly float[] Lanes = { 12, 0, -12, 22, -22 }; // lệch khỏi tim đường, dương = bên phải (đúng chiều)
        const float HALF_L = 11, HALF_W = 6, LOOK = 150;
        static float rOff, rWant; // đang lệch bao nhiêu, muốn lệch bao nhiêu
        static Vector2 rPos;

        static Vector2 RivalAt(out Vector2 d)
        {
            var p = At(rS, out d);
            return p + new Vector2(-d.y, d.x) * rOff;
        }

        // khoảng trống trước mũi xe nếu chạy ở làn off; follow = tốc độ của xe chắn trước (cùng chiều), side = xét cả xe đang ở ngang hông
        static float Clear(Game g, Vector2 mid, Vector2 d, float off, bool side, out float follow)
        {
            float best = LOOK, fl = 0;
            var r = new Vector2(-d.y, d.x);
            void Test(Vector2 o, float hl, float hw, float along)
            {
                var q = o - mid;
                float al = Vector2.Dot(q, d), lat = Vector2.Dot(q, r) - off;
                if (al < (side ? -(hl + HALF_L) : 0) || Mathf.Abs(lat) > hw + HALF_W) return;
                float gap = Mathf.Max(0, al - hl - HALF_L);
                if (gap < best) { best = gap; fl = Mathf.Max(0, along); }
            }
            foreach (var v in g.traffic.list)
            {
                var p = v.Pos;
                if (Mathf.Abs(p.x - mid.x) > 220 || Mathf.Abs(p.y - mid.y) > 220) continue;
                var dv = Traffic.DV[v.dir];
                bool same = Mathf.Abs(dv.x * d.x + dv.y * d.y) > .5f;
                Test(p, same ? v.L / 2 : v.Wd / 2, same ? v.Wd / 2 : v.L / 2, (dv.x * d.x + dv.y * d.y) * v.sp);
            }
            var P = g.P;
            Test(new Vector2(P.x, P.y), 12, 7, P.vx * d.x + P.vy * d.y);
            follow = fl;
            return best;
        }

        static void UpdateRival(Game g, float dt)
        {
            if (rival == null || rivalSr == null) return;
            float end = course.gateS[course.gateS.Count - 1];
            if (!rDone)
            {
                float want = rival.speed * (g.weather.rain > .3f ? .9f : 1);
                float tc = ToCorner(rS);
                if (tc < 46) want = Mathf.Min(want, 48);
                else if (tc < 120) want = Mathf.Min(want, 48 + (tc - 46) * .8f);
                var mid = At(rS, out var d);
                // chọn làn thoáng nhất, ưu tiên làn đang chạy và bên phải đường
                float score = -1e9f;
                foreach (var o in Lanes)
                {
                    bool cur = Mathf.Abs(o - rOff) < 4;
                    float cl = Clear(g, mid, d, o, !cur, out float f);
                    float sc = Mathf.Min(LOOK, cl + f * .8f) - Mathf.Abs(o - rOff) * .5f - (o < -5 ? 12 : 0);
                    if (sc > score) { score = sc; rWant = o; }
                }
                rOff = Mathf.MoveTowards(rOff, rWant, 45 * dt);
                rSp = rSp < want ? Mathf.Min(want, rSp + 82 * dt) : Mathf.Max(want, rSp - 220 * dt);
                rS += rSp * dt;
                if (rS >= end) { rS = end; rDone = true; rTime = t; Say(g, Lang.T("Về nhất rồi nha!")); }
            }
            var p = RivalAt(out var dir);
            rPos = Vector2.MoveTowards(rPos, p, (rSp * 1.6f + 60) * dt); // ôm cua mượt, không nhảy làn
            ShowRival(dir);
            if (Shot.On) Probe(g, end);
        }

        // chỉ lúc chạy thử bằng Shot: đếm số khung đối thủ chồng lên xe khác, số xe 4 bánh lọt vào vòng đua, thời gian đứng im
        static float pT, pStill; static int pHit, pCar, pFrames;
        static void Probe(Game g, float end)
        {
            if (rDone && pT < 0) return;
            pFrames++; if (rSp < 5) pStill += UnityEngine.Time.deltaTime;
            bool hit = false; int cars = 0;
            foreach (var v in g.traffic.list)
            {
                var q = v.Pos; bool hz = v.dir % 2 == 0;
                float hx = (hz ? v.L : v.Wd) / 2 + 3, hy = (hz ? v.Wd : v.L) / 2 + 3;
                if (Mathf.Abs(q.x - rPos.x) < hx - 2 && Mathf.Abs(q.y - rPos.y) < hy - 2) hit = true;
                if (v.kind != "bike" && v.kind != "rival" && OnCourse(q.x, q.y) && !System.Array.Exists(course.nodes, n => { var c = Node(n.x, n.y); return Mathf.Abs(c.x - q.x) < 75 && Mathf.Abs(c.y - q.y) < 75; })) { cars++; if (pFrames % 300 == 1) Debug.Log("RACE oto " + v.kind + " " + q + " huong " + v.dir); }
            }
            if (hit) pHit++; pCar = Mathf.Max(pCar, cars);
            if ((pT -= UnityEngine.Time.deltaTime) <= 0 || rDone)
            {
                pT = rDone ? -1 : 5;
                Debug.Log("RACE t=" + t.ToString("0") + " rS=" + rS.ToString("0") + "/" + end.ToString("0") + " chong=" + pHit + "/" + pFrames + " oto=" + pCar + " dung=" + pStill.ToString("0.0") + "s" + (rDone ? " XONG" : ""));
            }
        }

        static void ShowRival(Vector2 d)
        {
            rivalSr.transform.localPosition = Art.W(rPos.x, rPos.y);
            rivalSr.sortingOrder = Art.Sort(rPos.y);
            Moto.Show(rivalSr, rivalSet, Mathf.Atan2(d.y, d.x));
        }

        static void UpdateGhost()
        {
            if (ghostSr == null || ghost.Count == 0) return;
            float f = t / .1f;
            int i = Mathf.Min((int)f, ghost.Count - 1);
            var a = ghost[i]; var b = ghost[Mathf.Min(i + 1, ghost.Count - 1)];
            var p = Vector3.Lerp(a, b, f - i);
            ghostSr.transform.localPosition = Art.W(p.x, p.y);
            ghostSr.sortingOrder = Art.Sort(p.y) - 1;
            ghostSr.sprite = ghostSet[Moto.Dir(a.z)];
            ghostSr.gameObject.SetActive(i < ghost.Count - 1);
        }

        public static string Clock(float s) => (int)(s / 60) + ":" + (s % 60).ToString("00.0").Replace(',', '.');

        // ---------- về đích ----------
        static void Finish(Game g)
        {
            float total = t + pen;
            string map = Map;
            var c = course;
            var rv = rival;
            bool duel = Duel;
            bool beat = duel && (!rDone || total < rTime); // giây phạt tính cho mình, đối thủ không bị phạt
            float rvT = rDone ? rTime : -1;
            var recCopy = new List<Vector3>(rec);
            Stop();
            g.Skip(SKIP_MIN);
            Needs.Buff("vui");
            Life.Add("rc_runs");
            var m = new Modal { title = (duel ? Lang.T("Đấu với ") + rv.name : c.name) + " · " + Lang.T("Về đích!"), portrait = duel ? "people/portraits/portrait-" + rv.face : "people/portraits/portrait-shipper" };
            m.table.Add((Lang.T("Thời gian"), Clock(t) + (pen > 0 ? " + " + (int)pen + Lang.T("s phạt") : "")));
            m.table.Add((Lang.T("Tổng"), Clock(total)));
            int pay = 0;
            if (!duel)
            {
                int medal = total <= c.Gold ? 3 : total <= c.Silver ? 2 : total <= c.Bronze ? 1 : 0;
                int had = Life.N("rc_medal:" + map);
                m.table.Add((Lang.T("Huy chương"), MedalName(medal)));
                for (int k = had + 1; k <= medal; k++) pay += MedalPay[k];
                if (medal > had) Life.Set("rc_medal:" + map, medal);
                int best = Life.N("rc_best:" + map);
                int cs = Mathf.RoundToInt(total * 100);
                if (best == 0 || cs < best)
                {
                    Life.Set("rc_best:" + map, cs);
                    m.table.Add((Lang.T("Kỷ lục"), Lang.T("MỚI! ") + (best > 0 ? Lang.T("nhanh hơn ") + ((best - cs) / 100f).ToString("0.0") + "s" : "")));
                    SaveGhost(map, recCopy);
                    Sfx.Play("win");
                }
                else { m.table.Add((Lang.T("Kỷ lục"), Clock(best / 100f) + " (" + Lang.T("chậm hơn ") + ((cs - best) / 100f).ToString("0.0") + "s)")); Sfx.Play(medal > 0 ? "coin" : "lose"); }
                if (medal < 3) m.lines.Add(("", medal == 0 ? Lang.T("Chưa có huy chương. Đồng là ") + Data.MMSS(c.Bronze) + Lang.T(". Mẹo: ôm cua sát góc, nhả ga trước ngã tư, canh đèn xanh.") : Lang.T("Huy chương kế tiếp: ") + MedalName(medal + 1) + " " + Data.MMSS(medal == 1 ? c.Silver : c.Gold) + "."));
                var np = PaintsUnlockedByMedals();
                if (np != null) m.lines.Add(("", Lang.T("Mở được sơn ") + np + Lang.T("! Ra gara Hội Phố để sơn.")));
            }
            else
            {
                m.table.Add((rv.name, rvT > 0 ? Clock(rvT) : Lang.T("chưa về")));
                bool first = beat && Life.N("rc_win:" + map) == 0;
                if (beat)
                {
                    m.lines.Add((rv.name, rv.lose));
                    if (first)
                    {
                        Life.Set("rc_win:" + map, 1);
                        Own(rv.paint);
                        pay += 100000 + 50000 * Array.IndexOf(Rivals, rv);
                        m.lines.Add(("", Lang.T("Được sơn ") + PaintOf(rv.paint).name + Lang.T(". Ra gara Hội Phố để sơn.")));
                    }
                    else if (Life.N("rc_day:" + map, -1) != g.day) { Life.Set("rc_day:" + map, g.day); pay += REMATCH_PAY; }
                    Life.Rep(g, first ? 3 : 1);
                    Sfx.Play("win");
                }
                else { m.lines.Add((rv.name, rv.win)); Sfx.Play("lose"); }
            }
            if (pay > 0) { Life.Pay(g, pay); g.dayS.bonus += pay; m.table.Add((Lang.T("Thưởng"), "+" + Data.K(pay))); }
            m.buttons.Add(Lang.T("1. Chạy lại"));
            m.buttons.Add(Lang.T("2. Xong"));
            m.cb = k => { if (k == 0) Begin(g, duel); else g.orders.offerTimer = 1; };
            g.ui.Open(m);
        }

        public static string MedalName(int m) => m == 3 ? Lang.T("Vàng") : m == 2 ? Lang.T("Bạc") : m == 1 ? Lang.T("Đồng") : Lang.T("Không có");

        static string PaintsUnlockedByMedals()
        {
            int lo = 3;
            foreach (var k in Plans.Keys) lo = Mathf.Min(lo, Life.N("rc_medal:" + k));
            string got = null;
            if (lo >= 2 && !Owns("bac")) { Own("bac"); got = PaintOf("bac").name; }
            if (lo >= 3 && !Owns("vang")) { Own("vang"); got = (got != null ? got + Lang.T(" và ") : "") + PaintOf("vang").name; }
            return got;
        }

        // ---------- bảng kỷ lục ----------
        public static Modal Records()
        {
            var m = new Modal { title = Lang.T("Bảng kỷ lục đường đua"), escClose = true };
            foreach (var md in Maps.All)
            {
                if (!Plans.ContainsKey(md.id)) continue;
                int best = Life.N("rc_best:" + md.id), medal = Life.N("rc_medal:" + md.id);
                var rv = Array.Find(Rivals, r => r.map == md.id);
                bool open = Maps.Open(Array.IndexOf(Maps.All, md));
                string right = !open ? Lang.T("cần cấp ") + md.needLv
                    : (best > 0 ? Clock(best / 100f) + " · " + MedalName(medal) : Lang.T("chưa chạy")) + (rv != null ? " · " + (Life.N("rc_win:" + md.id) > 0 ? Lang.T("đã thắng ") : Lang.T("chưa thắng ")) + rv.name : "");
                m.table.Add((NameOf(md.id), right));
            }
            int n = 0; foreach (var p in Paints) if (p.id != "" && Owns(p.id)) n++;
            m.table.Add((Lang.T("Sơn xe đã có"), n + "/" + (Paints.Length - 1)));
            m.buttons.Add(Lang.T("Đóng"));
            return m;
        }

        // ---------- xe ma (lưu file riêng cạnh bản lưu, không đụng bản lưu) ----------
        static string GhostPath(string map) => System.IO.Path.Combine(Application.persistentDataPath, "ghost_" + map + ".txt");

        static void SaveGhost(string map, List<Vector3> r)
        {
            if (G.trial || Shot.On || Bot.On) return;
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (var v in r) sb.Append((int)v.x).Append(',').Append((int)v.y).Append(',').Append(Mathf.RoundToInt(v.z * 100)).Append(';');
                System.IO.File.WriteAllText(GhostPath(map), sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("ghost: " + e.Message); }
        }

        static void LoadGhost()
        {
            ghost.Clear();
            if (Life.N("rc_best:" + Map) == 0) return;
            try
            {
                var p = GhostPath(Map);
                if (!System.IO.File.Exists(p)) return;
                foreach (var it in System.IO.File.ReadAllText(p).Split(';'))
                {
                    var f = it.Split(',');
                    if (f.Length == 3) ghost.Add(new Vector3(int.Parse(f[0]), int.Parse(f[1]), int.Parse(f[2]) / 100f));
                }
            }
            catch (Exception e) { Debug.LogWarning("ghost: " + e.Message); ghost.Clear(); }
        }

        // ---------- sơn xe ----------
        public static PaintDef PaintOf(string id) => Array.Find(Paints, p => p.id == id) ?? Paints[0];
        public static bool Owns(string id) => id == "" || Life.N("paint:" + id) > 0;
        public static void Own(string id) => Life.Set("paint:" + id, 1);
        public static int CurPaint => Mathf.Clamp(Life.N("paint"), 0, Paints.Length - 1);

        public static void ApplyPaint()
        {
            var p = Paints[CurPaint];
            Art.paint = p.ramp; Art.paintId = p.ramp == null ? "" : p.id;
        }

        public static void SetPaint(Game g, int i)
        {
            Life.Set("paint", i);
            ApplyPaint();
            g.P?.Reskin();
        }

        // ô sơn trong gara
        public static void GarageItems(Game g, List<GridItem> l)
        {
            for (int i = 0; i < Paints.Length; i++)
            {
                int k = i;
                var p = Paints[i];
                bool own = Owns(p.id), on = CurPaint == i;
                string desc = on ? Lang.T("Đang sơn màu này.") : own ? Lang.T("Đã có. Bấm để sơn lại, không tốn tiền.") : p.price > 0 ? Lang.T("Sơn lại thân xe, đời xe nào cũng sơn được.") : Lang.T("Hàng hiếm, không bán. ") + p.how;
                l.Add(new GridItem
                {
                    icon = "#paint:" + i, name = p.name, tag = p, desc = desc,
                    price = own || p.price <= 0 ? -1 : p.price, off = on || !own && p.price <= 0,
                    verb = on ? Lang.T("Đang dùng") : own ? Lang.T("Sơn") : p.price > 0 ? Lang.T("Mua") : Lang.T("Chưa có"),
                    act = () =>
                    {
                        if (CurPaint == k) return Lang.T("Đang dùng màu này");
                        if (!Owns(p.id))
                        {
                            if (p.price <= 0) return p.how;
                            if (!Life.Spend(g, p.price)) return Lang.T("Không đủ tiền");
                            Own(p.id);
                        }
                        SetPaint(g, k);
                        Sfx.Play("cash");
                        g.ui.Toast(Lang.T("Đã sơn xe: ") + p.name);
                        return null;
                    },
                });
            }
        }

        // icon ô sơn: hộp sơn có vệt màu
        public static void Icon(Ui u, int i, int x, int y)
        {
            var c = u.c;
            var p = Paints[Mathf.Clamp(i, 0, Paints.Length - 1)];
            var r = p.ramp ?? new[] { Pal.ConcreteLight, Pal.Concrete, Pal.Outline };
            c.Fill(x + 7, y + 9, 18, 19, Pal.Outline);
            c.Fill(x + 8, y + 10, 16, 17, Pal.MetalLight);
            c.Fill(x + 8, y + 15, 16, 8, r[1]); c.Fill(x + 8, y + 15, 16, 2, r[0]); c.Fill(x + 8, y + 21, 16, 2, r[2]);
            c.Fill(x + 6, y + 7, 20, 4, Pal.Outline); c.Fill(x + 7, y + 8, 18, 2, Pal.ConcreteLight);
            c.Fill(x + 11, y + 4, 10, 2, Pal.Outline); c.Fill(x + 10, y + 5, 2, 3, Pal.Outline); c.Fill(x + 20, y + 5, 2, 3, Pal.Outline); // quai
            c.Fill(x + 18, y + 7, 4, 6, r[1]); c.Fill(x + 18, y + 12, 2, 3, r[2]); // sơn chảy
        }

        // ---------- vẽ: cổng kế tiếp, đồng hồ ----------
        static int frames;
        public static void Draw(Ui u, Game g, Func<float, float, Vector2Int> S)
        {
            if (!On) return;
            frames++;
            var c = u.c;
            var cr = course;
            // vòng sáng ở cổng kế tiếp và cổng sau đó
            for (int k = 1; k >= 0; k--)
            {
                int i = next + k;
                if (i >= cr.gates.Count) continue;
                var q = S(cr.gates[i].x, cr.gates[i].y);
                if (q.x < -60 || q.y < -60 || q.x > Ui.SW + 60 || q.y > Ui.SH + 60) continue;
                bool fin = i == cr.gates.Count - 1;
                Color32 col = fin ? Pal.White : k == 0 ? Pal.WallYLight : Pal.A(Pal.WallYLight, 90);
                // mốc giao hàng sẵn có của game (ui/marker-*): chỉ cổng kế tiếp, nhún nhảy; đích dùng mốc giao
                if (k == 0)
                {
                    int bob = k == 0 ? Mathf.RoundToInt(Mathf.Sin(Film.Now * 6) * 2) : 0;
                    c.Blit(Art.Img(fin ? "ui/marker-dropoff" : "ui/marker-pickup"), q.x - 8, q.y - 16 + bob);
                }
                if (k == 0) c.TextOutlined(u.F10, fin ? Lang.T("ĐÍCH") : (i + 1) + "/" + cr.gates.Count, q.x, q.y - 34, col);
            }
            // mũi tên chỉ cổng khi cổng ngoài màn hình
            {
                var q = S(cr.gates[next].x, cr.gates[next].y);
                const int m = 18;
                if (q.x < m || q.y < m || q.x > Ui.SW - m || q.y > Ui.SH - m) u.PointArrow(cr.gates[next].x, cr.gates[next].y, Pal.WallYLight);
            }
            // bảng đồng hồ giữa trên
            int bw = 196, bx = Ui.SW / 2 - bw / 2;
            u.DarkBox(bx, 4, bw, 40);
            c.TextOutlined(u.F12, Clock(t + pen), Ui.SW / 2, 6, pen > 0 ? Pal.OrangeLight : Pal.White);
            string sub = Lang.T("Cổng ") + Mathf.Min(next + 1, cr.gates.Count) + "/" + cr.gates.Count;
            if (Duel && rival != null) sub += " · " + (rDone ? rival.name + Lang.T(" đã về") : rS > Progress(g) ? rival.name + Lang.T(" dẫn trước") : Lang.T("Mình dẫn trước"));
            else if (ghost.Count > 0) sub += " · " + (ghost.Count * .1f > t ? Lang.T("đua với xe ma") : Lang.T("xe ma đã về"));
            c.TextOutlined(u.F10, sub, Ui.SW / 2, 26, Pal.WallYLight);
            if (msg != null && msgT > 0) c.TextOutlined(u.F12, msg, Ui.SW / 2, 54, Pal.RedLight);
            if (count > 0)
            {
                string s = Mathf.CeilToInt(count).ToString();
                c.TextOutlined(Art.F24 ?? u.F12, s, Ui.SW / 2, Ui.SH / 2 - 60, Pal.WallYLight);
            }
            else if (t < .8f) c.TextOutlined(Art.F24 ?? u.F12, Lang.T("CHẠY!"), Ui.SW / 2, Ui.SH / 2 - 60, Pal.LeafLight);
        }

        // quãng đường người chơi đã chạy trên vòng (ước theo cổng kế tiếp; đường vuông góc nên đo ngang + dọc)
        static float Progress(Game g)
        {
            var c = course;
            int i = Mathf.Min(next, c.gates.Count - 1);
            float left = Mathf.Abs(g.P.x - c.gates[i].x) + Mathf.Abs(g.P.y - c.gates[i].y);
            return Mathf.Max(c.gateS[i] - left, i > 0 ? c.gateS[i - 1] - GATE_R : -LEAD);
        }
    }
}
