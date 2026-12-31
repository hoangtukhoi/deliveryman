// Sự cố trên đường, xảy ra ngay trên bản đồ lúc đang chạy (không mở hộp thoại):
//  - Giật túi hàng: hai tên áp sát từ phía sau. Né được bằng cách rẽ hoặc leo lề. Bị giật thì rượt: tụi nó phóng bạt mạng
//    (vượt đèn đỏ, lách làn, leo lề, không bao giờ dừng). Húc đủ lực thì tụi nó ngã, rớt hàng, bỏ xe chạy bộ;
//  - Đám cưới: rạp chắn một đoạn đường. Đi vòng, hoặc bò qua khe hẹp và né mấy ông chú cầm ly; dính là bị kéo vô bàn, mừng 50k;
//  - Shipper khác hết xăng: dừng cạnh để chia xăng. Hôm nào mình cạn bình giữa đường thì người đó chạy tới cứu lại.
// Các sự cố đợt 2 (chốt CSGT, trâu bò, xe dưa hấu, livestream, công trường) nằm ở RoadShows.cs.
// Mỗi ngày 1-2 vụ (từ ngày 2), không trùng loại vừa gặp, không chen vào lúc đang chạy đơn cốt truyện.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class Incidents
    {
        // --- chỉnh ở đây ---
        const float TWO_CHANCE = .45f;         // khả năng một ngày có 2 vụ
        const int WEDDING_GIFT = 50000;        // tiền mừng cưới
        const float BEER_TIME = 4.5f, WEDDING_LIFE = 170, WEDDING_BONUS = 12; // ngồi bàn bao lâu; rạp tồn tại bao lâu; bù giờ cho đơn đang chạy
        // rượt cướp: tốc độ so với tốc độ tối đa của xe mình; bỏ xa hơn 120 px thì nhả ga bớt; lúc rượt mình máu nóng chạy nhanh hơn
        const float THIEF_SPEED = 1.1f, THIEF_EASE = .62f, CHASE_BOOST = 1.2f, CHASE_MAX = 90, LOST_DIST = 620;
        // mỗi cú húc làm tụi nó mất RAM_BASE + lực * RAM_K "thế đứng" (tối đa RAM_MAX); tự quẹt vào xe khác mất SCRAPE; hết 100 thì ngã
        const float RAM_BASE = 38, RAM_K = .7f, RAM_MAX = 60, SCRAPE = 14;
        const int GOODS_MUL = 2;               // mất hàng: đền bấy nhiêu lần tiền ship
        const float HELP_TIME = 2.5f, HELP_FUEL = 6, HELP_LIFE = 130, RETURN_FUEL = 35;
        const int HELP_SOUL = 4;

        public const int THIEF = 0, WEDDING = 1, STRANDED = 2;
        const float RW = 64, MID = 32;
        const int BP = World.BP;

        public int last = -1, favorDay; // lưu game: loại sự cố gần nhất; ngày đã giúp người hết xăng (0 = chưa ai nợ mình)

        readonly Transform root;
        readonly List<(float at, int kind)> plan = new List<(float, int)>();
        static Game G => Game.I;
        static float Rnd => Random.value;

        public Incidents(Transform parent)
        {
            root = new GameObject("Incidents").transform;
            root.SetParent(parent, false);
            thiefSpr = Set("thief", "vehicles/thief-bike", "vehicles/rival-bike");
            thiefBagSpr = Set("thief-bag", "vehicles/thief-bike-bag", "vehicles/thief-bike", "vehicles/rival-bike");
            rivalSpr = Set("rival-1", "vehicles/rival-bike");
            pushSpr = Set("rival-1", "vehicles/rival-push", "vehicles/rival-bike");
            thiefSr = Hidden("Thieves", thiefSpr[0]);
            bagSr = Hidden("StolenBag", null);
            fallSpr = Set("thief-fallen", "vehicles/thief-bike-fallen", "vehicles/thief-bike", "vehicles/rival-bike");
            for (int i = 0; i < 2; i++)
            {
                string n = i == 0 ? "thief-a" : "thief-b";
                var r = new Runner { look = LoadRun(n), down = Art.Has("people/" + n + "-fallen") ? Art.Spr("people/" + n + "-fallen", Art.Bottom) : null };
                r.sr = Hidden("Runner", null);
                runners[i] = r;
            }
            palSr = Hidden("Pal", pushSpr[0]);
        }

        // xe máy LimeZu 8 hướng (vehicles/moto/<tên>), thiếu thì ảnh cũ 1 khung
        static Sprite[] Set(string moto, params string[] old) => Moto.Load("vehicles/moto/" + moto) ?? new[] { Spr(old) };

        static Sprite Spr(params string[] paths)
        {
            foreach (var p in paths) if (Art.Has(p)) return Art.Spr(p, Art.Center);
            return Art.Spr(paths[paths.Length - 1], Art.Center);
        }

        SpriteRenderer Hidden(string name, Sprite s)
        {
            var sr = Art.SR(name, s, 0, 0, 0, root);
            sr.enabled = false;
            return sr;
        }

        // ---------- lịch trong ngày ----------
        public void Plan(int day)
        {
            Reset();
            if (day <= 1 || G.challenge) return;
            var kinds = new List<int>();
            for (int i = 0; i < KINDS; i++) kinds.Add(i);
            kinds.Remove(last);
            int a = kinds[Random.Range(0, kinds.Count)];
            plan.Add((Random.Range(45f, 140f), a));
            kinds.Remove(a);
            if (Rnd < TWO_CHANCE) plan.Add((Random.Range(215f, 320f), kinds[Random.Range(0, kinds.Count)]));
            PlanSeason();
        }

        public void Reset()
        {
            plan.Clear();
            thief = 0; chaseOrder = null; bagOn = false;
            pal = 0; drunkDay = 0;
            EndWedding();
            EndShow();
        }

        // vô đua: dẹp mọi thứ đang chắn đường
        public void ClearRoad() { EndWedding(); EndShow(); }

        public float NextHour => plan.Count == 0 ? -1 : Game.START_H + plan[0].at / Game.DAY_LEN * (Game.END_H - Game.START_H); // Hải đăng: sự cố kế tiếp lúc mấy giờ

        bool StoryOn() { foreach (var o in G.orders.active) if (o.story != null) return true; return false; }
        bool Busy => thief != 0 || bagOn || pal != 0;

        public void Update(float dt)
        {
            if (!Race.On && plan.Count > 0 && G.dayT >= plan[0].at) // đang đua: không mở sự cố mới
            {
                if (G.dayT > plan[0].at + 110) plan.RemoveAt(0); // chờ mãi không có dịp thì thôi
                else if (!Busy && !StoryOn() && !G.P.onFoot && Start(plan[0].kind)) plan.RemoveAt(0);
            }
            if (RealTime.On && !G.challenge && !Race.On) RtTick(dt);
            UpdateThief(dt);
            UpdateWedding(dt);
            UpdatePal(dt);
            UpdateShow(dt);
        }

        // Bản giờ thật: lịch theo giờ trong ngày chỉ ra 1-2 sự cố mỗi ngày thật. Thay bằng đồng hồ "đang chạy xe":
        // cứ chạy được 5-9 phút thì gặp một sự cố, không lặp lại loại vừa gặp, chốt CSGT hiếm (user không thích bị phạt).
        float rtRide, rtGap = -1;
        void RtTick(float dt)
        {
            if (rtGap < 0) rtGap = Random.Range(300f, 540f);
            if (!G.P.onFoot && Mathf.Abs(G.P.sp) > 20 && G.home == null && G.river == null) rtRide += dt;
            if (rtRide < rtGap || Busy || StoryOn() || G.P.onFoot || G.day <= 1 || show != 0 || weddingOn) return;
            var kinds = new List<int>();
            for (int i = 0; i < KINDS; i++) if (i != last && (i != CHECKPOINT || Rnd < .25f)) kinds.Add(i);
            int k = Season.Now >= 0 && Season.Now <= Season.TET && Rnd < (Season.Main ? .5f : .2f) ? LION + Season.Now : kinds[Random.Range(0, kinds.Count)];
            if (Start(k)) { rtRide = 0; rtGap = Random.Range(300f, 540f); }
            else rtRide = rtGap - 15; // chưa có chỗ trống: 15 giây nữa thử lại
        }

        bool Start(int kind)
        {
            bool ok = kind == THIEF ? StartThief() : kind == WEDDING ? StartWedding() : kind == STRANDED ? StartStranded() : StartShow(kind);
            if (ok) last = kind;
            return ok;
        }

        // chế độ chụp ảnh (Shot.cs): gọi thẳng một sự cố, bấm còi lịch sự với trâu bò
        public bool TestStart(int kind) => Start(kind);
        public void TestHonk() => HonkCattle(999);

        // phím N (thử nghiệm): gọi lần lượt từng sự cố
        int dbg;
        public void Debug()
        {
            if (Busy) { G.ui.Toast(Lang.T("Thử: đang có sự cố rồi, xong cái này đã")); return; }
            int k = new[] { CONVOY, KEOLOA, RUNNER, CHECKPOINT, ROADWORK, CATTLE, MELON, LIVE, THIEF, WEDDING, STRANDED, KINDS }[dbg % 12]; // KINDS: mình hết xăng
            if (show != 0) EndShow();
            if (k == KINDS)
            {
                dbg++;
                G.P.fuel = 0; favorDay = -1;
                G.ui.Toast(Lang.T("Thử: cạn xăng, đợi người quen tới cứu (đứng trên đường lớn nằm ngang)"));
                return;
            }
            if (k == THIEF && Target() == null)
            {
                if (G.orders.active.Count >= Upgrades.MaxActive) { G.ui.Toast(Lang.T("Thử: lấy hàng xong đã rồi bấm N")); return; }
                Order o = null;
                for (int i = 0; i < 8 && (o == null || o.story != null); i++) o = G.orders.NewOffer();
                if (o.story != null) return;
                o.t = G.orders.LimitOf(o) + 30; o.stage = Order.DELIVER;
                G.orders.active.Add(o);
            }
            if (k == WEDDING && weddingOn) EndWedding();
            string[] n = { Lang.T("Giật túi hàng"), Lang.T("Đám cưới chắn đường"), Lang.T("Shipper hết xăng"), Lang.T("Chốt CSGT"), Lang.T("Trâu bò chắn đường"), Lang.T("Xe dưa hấu đổ"), Lang.T("Livestream giữa đường"), Lang.T("Công trường đào đường"), Lang.T("Đoàn anh Sáu Ký"), Lang.T("Loa kẹo kéo"), Lang.T("Chạy quảng cáo") };
            if (Start(k)) { dbg++; G.ui.Toast(Lang.T("Thử: ") + n[k] + (show != 0 ? Lang.T(" ở đường ") + Street(sj) + Lang.T(" (Tab: vạch đỏ trên bản đồ)") : "")); }
            else if (k >= CHECKPOINT) { dbg++; G.ui.Toast(Lang.T("Thử: ") + n[k] + Lang.T(" chưa gọi được (thiếu ảnh hoặc chưa có đoạn đường trống), bấm N để qua cái kế")); }
            else G.ui.Toast(Lang.T("Thử: ") + n[k] + Lang.T(" chưa gọi được") + (k == THIEF ? Lang.T(", đang chạy nhanh trên đường lớn hãy bấm lại") : ""));
        }

        // Chọn một đoạn đường ngang nằm khuất màn hình, càng sát lộ trình đang chạy càng tốt.
        bool PickSegment(float clear, out int sk, out int sj)
        {
            sk = sj = 0;
            var pp = new Vector2(G.P.x, G.P.y);
            var view = Grow(G.View, 40);
            Vector2? goal = null;
            foreach (var o in G.orders.active) { goal = o.Target; break; }
            float best = float.MaxValue;
            for (int j = 1; j < World.NBY; j++)
                for (int k = 0; k < World.NBX; k++)
                {
                    var mid = new Vector2(k * BP + RW + (BP - RW) / 2, j * BP + MID);
                    if (!Maps.IsOpen(mid.x)) continue;
                    if (view.Overlaps(new Rect(k * BP + RW, j * BP - 16, BP - RW, RW + 32))) continue;
                    if (weddingOn && k == wk && j == wj || show != 0 && k == sk && j == sj) continue;
                    bool near = false;
                    foreach (var o in G.orders.active)
                        if (Vector2.Distance(o.shop.door, mid) < clear || Vector2.Distance(o.c.door, mid) < clear) near = true;
                    if (near) continue;
                    float s = Vector2.Distance(pp, mid) + (goal.HasValue ? Vector2.Distance(mid, goal.Value) : 0) + Rnd * 160;
                    if (s < best) { best = s; sk = k; sj = j; }
                }
            return best < float.MaxValue;
        }

        static Rect Grow(Rect r, float m) => new Rect(r.x - m, r.y - m, r.width + m * 2, r.height + m * 2);
        static string Street(int j) => Data.Streets[Mathf.Clamp(j, 0, Data.Streets.Length - 1)];

        // ================= 1. Giật túi hàng =================
        // thief: 0 không có, 1 áp sát, 2 bị rượt, 3 giật hụt phóng đi luôn, 4 đã ngã, bỏ xe chạy bộ
        int thief, tdir;
        float tx, ty, ta, tsp, tT, farT;
        bool warned, hasBag;
        Order chaseOrder;
        bool bagOn;
        Vector2 bag;
        readonly Sprite[] thiefSpr, thiefBagSpr;
        readonly SpriteRenderer thiefSr, bagSr;

        // lái lách: line = giữa lòng đường đang chạy, off = lệch ngang so với line (tới tận vỉa hè), lat = vận tốc ngang
        float line, off, lat, offWant, steerT, hp, ramCd, scrapeCd, lurch, wob, yellT;
        int lastNode;
        readonly Sprite[] fallSpr;

        class Runner { public float x, y, vx, vy; public int dir; public Sprite[][] look; public Sprite down; public SpriteRenderer sr; }
        readonly Runner[] runners = new Runner[2];

        // ảnh chạy bộ: mỗi hướng 2 khung (bên phải, đi xuống, đi lên); thiếu thì mượn người đi bộ
        static Sprite[][] LoadRun(string n)
        {
            if (Art.Has("anim/" + n + "-run/side0"))
            {
                Sprite[] P(string d) => new[] { Art.Spr("anim/" + n + "-run/" + d + "0", Art.Bottom), Art.Spr("anim/" + n + "-run/" + d + "1", Art.Bottom) };
                return new[] { P("side"), P("down"), P("up") };
            }
            var l = PedLook.Load("man");
            Sprite[] Q(Sprite[] a) => new[] { a[0], a[2] };
            return new[] { Q(l.side), Q(l.down), Q(l.up) };
        }

        public bool Chasing => thief == 2; // đơn đứng giờ, CSGT cho qua đèn đỏ
        public float ChaseBoost => thief == 2 ? CHASE_BOOST : 1;
        public Vector2 ThiefPos => new Vector2(tx, ty);

        static Order Target()
        {
            foreach (var o in G.orders.active) if (o.Carried && o.story == null) return o;
            return null;
        }

        // Người chơi đang chạy thẳng trên đường nào (không tính ngã tư)
        static bool OnStreet(out int dir)
        {
            var P = G.P;
            float mx = Mathf.Repeat(P.x, BP), my = Mathf.Repeat(P.y, BP);
            dir = 0;
            float fx = Mathf.Cos(P.a), fy = Mathf.Sin(P.a);
            if (my < RW && mx >= RW) { dir = fx >= 0 ? 0 : 2; return Mathf.Abs(fx) > .8f; }
            if (mx < RW && my >= RW) { dir = fy >= 0 ? 1 : 3; return Mathf.Abs(fy) > .8f; }
            return false;
        }

        bool StartThief()
        {
            var P = G.P;
            if (Target() == null || P.Crashing || P.sp < 45 || !OnStreet(out int d)) return false;
            var dv = Traffic.DV[d];
            float back = d % 2 == 0 ? 360 : 230;
            float x = P.x - dv.x * back, y = P.y - dv.y * back;
            if (d % 2 == 0) y = Mathf.Floor(P.y / BP) * BP + MID; else x = Mathf.Floor(P.x / BP) * BP + MID;
            if (x < 10 || y < 10 || x > World.WPX - 10 || y > World.HPX - 10) return false;
            if (weddingOn && d % 2 == 0 && Mathf.Abs(y - MID - wj * BP) < 1 && Mathf.Max(x, P.x) > tent.xMin && Mathf.Min(x, P.x) < tent.xMax) return false;
            thief = 1; tdir = d; tx = x; ty = y; ta = Traffic.DA[d];
            tsp = 130; tT = 0; warned = false; hasBag = false;
            return true;
        }

        void UpdateThief(float dt)
        {
            var P = G.P;
            var pp = new Vector2(P.x, P.y);
            if (bagOn && Vector2.Distance(pp, bag) < 22) PickBag();
            if (thief == 0) return;
            tT += dt;
            float dist = Vector2.Distance(pp, ThiefPos);
            if (thief == 1)
            {
                var dv = Traffic.DV[tdir];
                bool hz = tdir % 2 == 0;
                float along = (P.x - tx) * dv.x + (P.y - ty) * dv.y, side = hz ? P.y - ty : P.x - tx;
                if (!warned && dist < 190)
                {
                    warned = true;
                    Sfx.Play("rev", .8f);
                    G.ui.Toast(Lang.T("Xe lạ rú ga áp sát phía sau!"));
                }
                var o = Target();
                bool dodged = o == null || Mathf.Abs(side) > 52 || along < -20 || tT > 14 || P.Crashing || G.world.TileAt(P.x, P.y) != World.RD;
                if (dodged)
                {
                    thief = 3; tT = 0; SyncLine();
                    if (warned) { G.ui.Float(P.x, P.y - 24, Lang.T("Hụt rồi!"), Pal.TealLight); G.ui.Toast(Lang.T("Hai thằng đó giật hụt, rồ ga vọt mất.")); }
                    return;
                }
                tsp = Mathf.MoveTowards(tsp, Mathf.Max(120, Mathf.Abs(P.sp) + 48), 160 * dt);
                tx += dv.x * tsp * dt; ty += dv.y * tsp * dt;
                if (along < 70) { float m = Mathf.Clamp(side, -60 * dt, 60 * dt); if (hz) ty += m; else tx += m; }
                ta = Traffic.DA[tdir];
                if (dist < 19)
                {
                    thief = 2; tT = 0; farT = 0; hasBag = true;
                    SyncLine(); hp = 100; ramCd = 1.2f; scrapeCd = 0; lurch = 0; wob = 0;
                    chaseOrder = o; o.at = ThiefPos;
                    P.shake = .25f;
                    Sfx.Play("rev", 1, 1.15f);
                    G.ui.Float(P.x, P.y - 24, Lang.T("Cướp! Cướp!"), Pal.RedLight);
                    G.ui.Toast(Lang.T("Bị giật ") + o.it.name + Lang.T("! Rượt theo, tông tụi nó té! Đồng hồ đơn tạm dừng."));
                }
                return;
            }

            if (thief == 4) { RunAway(dt); return; }

            // phóng bạt mạng theo mạng đường, không biết đèn đỏ là gì
            float want = thief == 3 ? 150 : tT < .7f ? 135 * Upgrades.SpeedMul : 100 * Upgrades.SpeedMul * THIEF_SPEED;
            if (thief == 2 && dist > 120) want *= Grow(G.View, 20).Contains(ThiefPos) ? THIEF_EASE : .42f; // khuất màn hình: tưởng cắt đuôi được rồi
            if (lurch > 0) { lurch -= dt; want = Mathf.Max(want, Mathf.Abs(P.sp) + 12); }
            want *= 1 - .6f * G.flood.Depth(tx, ty);
            tsp = Mathf.MoveTowards(tsp, want, 130 * dt);
            Drive(dt, thief == 2 ? pp : (Vector2?)null);
            Scrape(dt);
            if (thief == 3)
            {
                if (!Grow(G.View, 30).Contains(ThiefPos) || tT > 20) thief = 0;
                return;
            }

            var ord = chaseOrder;
            if (ord == null || !G.orders.active.Contains(ord)) { thief = 3; tT = 0; hasBag = false; return; }
            ord.at = ThiefPos;
            Ram(dt);
            if (hp <= 0) { Fall(ord); return; }
            farT = dist > LOST_DIST ? farT + dt : 0;
            if (tT > CHASE_MAX || farT > 2) LoseGoods(ord);
        }

        // Mình húc vào xe tụi nó: lực tính theo vận tốc lao vào nhau
        void Ram(float dt)
        {
            var P = G.P;
            ramCd -= dt;
            if (P.Crashing) return;
            Vector2 tf = new Vector2(Mathf.Cos(ta), Mathf.Sin(ta)), pf = new Vector2(Mathf.Cos(P.a), Mathf.Sin(P.a));
            var tp = ThiefPos;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var d = tp + tf * (10 * j) - (new Vector2(P.x, P.y) + pf * (8 * i));
                    float m = d.magnitude;
                    if (m >= 12.5f) continue;
                    var n = m > .1f ? d / m : pf;
                    // đẩy mình lùi lại, đẩy tụi nó lệch sang bên
                    float back = 12.5f - m, side = tdir % 2 == 0 ? n.y : n.x;
                    if (!G.world.HitsWorld(P.x - n.x * back, P.y - n.y * back, P.a)) { P.x -= n.x * back; P.y -= n.y * back; }
                    if (ramCd > 0) return;
                    var dv = Traffic.DV[tdir];
                    float force = Vector2.Dot(new Vector2(P.vx, P.vy) - new Vector2(dv.x, dv.y) * tsp, n);
                    if (force < 4) return;
                    float dmg = Mathf.Min(RAM_MAX, RAM_BASE + force * RAM_K);
                    hp -= dmg;
                    ramCd = .7f; lurch = .7f; wob = .6f;
                    off = Mathf.Clamp(off + side * 8, -38, 38);
                    offWant = Mathf.Clamp(off + Mathf.Sign(side == 0 ? Rnd - .5f : side) * 22, -38, 38); steerT = .35f;
                    P.sp *= .84f; P.shake = Mathf.Max(P.shake, .16f);
                    var c = tp - n * 6;
                    G.fx.Spawn(G.fx.Impact, c.x, c.y);
                    Sfx.Play("crash", .45f + dmg / 100, Random.Range(1.05f, 1.25f));
                    G.ui.Float(tx, ty - 22, hp <= 0 ? Lang.T("RẦMMM!") : dmg > 38 ? Lang.T("Rầm!") : Lang.T("Cốp!"), Pal.OrangeLight);
                    return;
                }
        }

        // Tụi nó lách không kịp thì quẹt luôn vào xe khác: không dừng, chỉ loạng choạng rồi phóng tiếp
        void Scrape(float dt)
        {
            scrapeCd -= dt; yellT -= dt;
            foreach (var v in G.traffic.list)
            {
                var p = v.Pos;
                float dx = Mathf.Abs(p.x - tx), dy = Mathf.Abs(p.y - ty);
                if (dx > 90 || dy > 90) continue;
                bool hz = v.dir % 2 == 0;
                float hx = hz ? v.L / 2 : v.Wd / 2, hy = hz ? v.Wd / 2 : v.L / 2;
                if (yellT <= 0 && dx < hx + 22 && dy < hy + 22) { yellT = 1.6f; G.ui.Say(v.x, v.y - 16, Rnd < .5f ? Lang.T("Bíp bíííp!") : Lang.T("Chạy ẩu vậy ba!")); Sfx.Play("horn", .5f); }
                if (scrapeCd > 0 || dx > hx + 5 || dy > hy + 5) continue;
                scrapeCd = 1.1f;
                v.stopT = 1.5f; v.sp = 0;
                tsp *= .72f; wob = .5f;
                if (thief == 2) hp -= SCRAPE;
                G.fx.Spawn(G.fx.Impact, (p.x + tx) / 2, (p.y + ty) / 2);
                Sfx.Play("crash", .4f, 1.2f);
            }
            // người đi bộ né không kịp hết hồn
            if (yellT <= 0)
                foreach (var q in G.peds.peds)
                    if (Mathf.Abs(q.pos.x - tx) < 16 && Mathf.Abs(q.pos.y - ty) < 16) { yellT = 1.6f; G.ui.Say(q.pos.x, q.pos.y - 22, Lang.T("Trời ơi!")); break; }
        }

        void Fall(Order o)
        {
            thief = 4; tT = 0; hasBag = false;
            var dv = Traffic.DV[tdir];
            bool hz = tdir % 2 == 0;
            // túi hàng văng ra phía trước xe ngã, luôn nằm trên lòng đường
            off = Mathf.Clamp(off, -26, 26);
            if (hz) ty = line + off; else tx = line + off;
            bagOn = true; bag = ThiefPos + new Vector2(dv.x, dv.y) * 30;
            if (G.world.TileAt(bag.x, bag.y) != World.RD) bag = new Vector2(tx, ty); // cuối đường cụt
            o.at = bag;
            bagSr.sprite = Art.Spr("icons/cargo-icons-16", o.it.icon * 16, 0, 16, 16, Art.Center);
            for (int i = 0; i < 2; i++)
            {
                var r = runners[i];
                float k = i == 0 ? -1 : 1;
                r.x = tx + (hz ? -6 * k : 15 * k); r.y = ty + (hz ? 14 * k + 8 : 6 * k);
                r.vx = dv.x * (88 + 10 * i); r.vy = dv.y * (88 + 10 * i);
                r.dir = hz ? 0 : dv.y > 0 ? 1 : 2;
            }
            G.P.shake = .3f;
            G.fx.Spawn(G.fx.Impact, tx, ty);
            Sfx.Play("crash", 1, .85f);
            G.ui.Toast(Lang.T("Tông tụi nó té rồi! Lượm lại hàng đi."));
        }

        // ngồi choáng một chút rồi bỏ xe, co giò chạy
        const float DIZZY = 1.1f;
        void RunAway(float dt)
        {
            if (tT < DIZZY) return;
            if (tT - dt < DIZZY) G.ui.Say(tx, ty - 24, Lang.T("Chạy lẹ mày ơi!"));
            bool any = false;
            foreach (var r in runners)
            {
                r.x += r.vx * dt; r.y += r.vy * dt;
                if (Grow(G.View, 20).Contains(new Vector2(r.x, r.y))) any = true;
            }
            // chiếc xe nằm lại tới khi khuất màn hình
            if (!any && !Grow(G.View, 30).Contains(ThiefPos)) thief = 0;
        }

        void PickBag()
        {
            bagOn = false;
            var o = chaseOrder;
            chaseOrder = null;
            if (o == null) return;
            o.at = null;
            o.t += 8;
            o.cond = Mathf.Max(5, o.cond - 12);
            G.rep = Mathf.Clamp(G.rep + 2, 0, 100);
            Sfx.Play("win");
            G.ui.Float(G.P.x, G.P.y - 24, Lang.T("Lấy lại được rồi!"), Pal.TealLight);
            G.ui.Toast(Lang.T("Giành lại được ") + o.it.name + Lang.T(", hơi móp chút. Bà con vỗ tay: danh tiếng +2."));
        }

        void LoseGoods(Order o)
        {
            thief = 3; tT = 0;
            chaseOrder = null;
            G.orders.active.Remove(o);
            int paid = Debt.Charge(G, o.pay * GOODS_MUL);
            G.dayS.fines += paid; G.dayS.fail++;
            Sfx.Play("lose");
            G.ui.Float(G.P.x, G.P.y - 24, "-" + Data.K(paid), Pal.RedLight);
            G.ui.Toast(Lang.T("Mất dấu rồi... Đền tiền ") + o.it.name + " " + Data.K(paid) + ".");
        }

        void SyncLine()
        {
            float p = tdir % 2 == 0 ? ty : tx;
            line = Mathf.Floor(p / BP) * BP + MID;
            off = p - line; offWant = off; lat = 0; steerT = 0; lastNode = -1;
        }

        // Nhìn trước ~1 giây, chọn khe ngang trống nhất trong cả lòng đường lẫn vỉa hè; đường trống vẫn lạng qua lạng lại
        void Steer(float dt)
        {
            if ((steerT -= dt) <= 0)
            {
                steerT = .12f;
                var dv = Traffic.DV[tdir];
                bool hz = tdir % 2 == 0;
                float sg = hz ? dv.x : dv.y, me = hz ? tx : ty, weave = 20 * Mathf.Sin(tT * 2.3f), best = float.MaxValue;
                for (int i = -3; i <= 3; i++)
                {
                    float c = i * 12.6f, at = line + c;
                    if (at < 12 || at > (hz ? World.HPX : World.WPX) - 12) continue;
                    float cost = Mathf.Abs(c - weave) * .35f + Mathf.Abs(c - off) * .3f + (Mathf.Abs(i) == 3 ? 9 : 0);
                    foreach (var v in G.traffic.list)
                    {
                        var p = v.Pos;
                        float al = ((hz ? p.x : p.y) - me) * sg;
                        if (al < -40 || al > 190) continue;
                        var vd = Traffic.DV[v.dir];
                        // xe kia sẽ ở đâu khi mình tới nơi
                        bool same = v.dir % 2 == tdir % 2;
                        float closing = tsp - (same ? (hz ? vd.x : vd.y) * sg * v.sp : 0), tta = Mathf.Clamp(al / Mathf.Max(30, closing), 0, 1.3f);
                        float lt = (hz ? p.y + vd.y * v.sp * tta : p.x + vd.x * v.sp * tta) - at;
                        float wide = (same ? v.Wd : v.L) / 2 + 9, len = (same ? v.L : v.Wd) / 2 + 20;
                        if (al < -len || Mathf.Abs(lt) > wide) continue;
                        cost += 40 + 160 * (1 - Mathf.Clamp01(al / 190));
                    }
                    if (cost < best) { best = cost; offWant = c; }
                }
            }
            float o0 = off;
            off = Mathf.MoveTowards(off, offWant, (70 + tsp * .5f) * dt);
            lat = Mathf.Lerp(lat, (off - o0) / Mathf.Max(dt, .001f), Mathf.Min(1, dt * 12));
        }

        void Drive(float dt, Vector2? flee)
        {
            Steer(dt);
            var dv = Traffic.DV[tdir];
            bool hz = tdir % 2 == 0;
            float sg = hz ? dv.x : dv.y, p0 = hz ? tx : ty, p1 = p0 + sg * tsp * dt;
            int n = Mathf.FloorToInt(p1 / BP), ln = Mathf.FloorToInt(line / BP);
            float c = n * BP + MID;
            int k = hz ? n : ln, j = hz ? ln : n, node = World.Key(k, j);
            if (node != lastNode && (c - p0) * sg >= 0 && (c - p1) * sg <= 0)
            {
                lastNode = node;
                int bd = -1;
                float bs = float.MinValue;
                for (int d = 0; d < 4; d++)
                {
                    if (d == (tdir + 2) % 4 || !Traffic.Allowed(d, k, j)) continue;
                    var v = Traffic.DV[d];
                    float s = Rnd * 1.1f + (d == tdir ? .25f : 0);
                    if (flee.HasValue)
                    {
                        var away = new Vector2(k * BP + MID, j * BP + MID) - flee.Value;
                        s += Vector2.Dot(away.normalized, new Vector2(v.x, v.y));
                    }
                    if (s > bs) { bs = s; bd = d; }
                }
                if (bd < 0) bd = (tdir + 2) % 4;
                if (bd != tdir)
                {
                    float cross = line + off;       // chỗ đang đứng theo trục mới
                    if (bd % 2 != tdir % 2) { line = c; off = p1 - c; p1 = cross; }
                    offWant = off; steerT = 0;
                    tdir = bd; hz = tdir % 2 == 0;
                    if (thief == 2) tsp *= .85f;    // ôm cua gắt: cơ hội bắt kịp
                }
            }
            if (hz) { tx = p1; ty = line + off; } else { ty = p1; tx = line + off; }
            // đầu xe nghiêng theo cú lách, bị húc thì loạng choạng
            var h = Traffic.DV[tdir];
            float sgn = hz ? h.x : -h.y, lean = Mathf.Atan2(lat * sgn, Mathf.Max(60, tsp));
            wob = Mathf.Max(0, wob - dt);
            float goal = Traffic.DA[tdir] + lean + (wob > 0 ? Mathf.Sin(wob * 38) * .35f * wob / .6f : 0);
            float da = Mathf.DeltaAngle(ta * Mathf.Rad2Deg, goal * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            ta += da * Mathf.Min(1, dt * 14);
        }

        // ================= 2. Đám cưới dựng rạp =================
        class Uncle { public float x, y, lo, hi, v, pause, anim; public SpriteRenderer sr; }

        bool weddingOn, beer;
        int wk, wj;
        float wT, musicT, beerT, beerLen, dzoT;
        Rect tent; // khối không đi xuyên qua được
        SpriteRenderer tentSr;
        PedLook uncleLook;
        readonly List<Uncle> uncles = new List<Uncle>();

        public bool WeddingOn => weddingOn;
        public Vector2 WeddingPos => tent.center;

        // đoạn đường đi từ ngã tư (k, j) theo hướng d có bị rạp chắn không (xe khác dùng để tránh)
        public bool Blocks(int d, int k, int j) => weddingOn && j == wj && (d == 0 && k == wk || d == 2 && k == wk + 1)
            || ShowBlocks && j == sj && (d == 0 && k == sk || d == 2 && k == sk + 1);
        public bool InSegment(float x, float y) => weddingOn && y > wj * BP && y < wj * BP + RW && x > wk * BP + RW - 30 && x < (wk + 1) * BP + 30
            || ShowBlocks && y > sj * BP && y < sj * BP + RW && x > sk * BP + RW - 30 && x < (sk + 1) * BP + 30;

        bool StartWedding()
        {
            if (weddingOn || !Art.Has("props/wedding-tent") || !PickSegment(230, out int k, out int j)) return false;
            weddingOn = true; beer = false; wT = 0; musicT = 0; beerT = 0;
            wk = k; wj = j;
            var tex = Art.Tex("props/wedding-tent");
            float x = Mathf.Round(k * BP + RW + (BP - RW - tex.width) / 2f);
            // Rạp tràn từ vỉa hè trên xuống, chân rạp cách mép đường dưới 25 px: khe còn lại cộng vỉa hè dưới vừa một xe máy lách
            float foot = j * BP + RW - 25;
            float top = foot - Mathf.Min(tex.height, 46);
            tent = new Rect(x + 2, top, tex.width - 4, foot - top);
            if (tentSr == null) tentSr = Art.SR("Wedding", Art.Spr("props/wedding-tent", new Vector2(0, 0)), x, foot, 0, root);
            tentSr.transform.localPosition = Art.W(x, foot);
            tentSr.sortingOrder = Art.Sort(foot);
            tentSr.enabled = true;
            G.world.solids.Add(tent);
            FadeTrees();
            if (uncleLook == null) uncleLook = PedLook.Load(Art.Has("anim/ped-uncle-walk/sheet") ? "uncle" : "man");
            foreach (var u in uncles) Object.Destroy(u.sr.gameObject);
            uncles.Clear();
            float low = j * BP + RW + 18;
            AddUncle(x + tex.width * .3f, foot + 7, low, 15);
            AddUncle(x + tex.width * .72f, foot + 7, low, 19);
            AddUncle(x + tex.width * .5f, j * BP - 4, j * BP - 3, 1); // đứng chặn vỉa hè phía trên
            G.traffic.ClearSegment();
            foreach (var o in G.orders.active) o.t += WEDDING_BONUS;
            return true;
        }

        void AddUncle(float x, float lo, float hi, float v)
        {
            var u = new Uncle { x = x, y = Mathf.Lerp(lo, hi, Rnd), lo = lo, hi = hi, v = v, anim = Rnd * 3 };
            u.sr = Art.SR("Uncle", uncleLook.down[0], x, u.y, 0, root);
            uncles.Add(u);
        }

        void EndWedding()
        {
            weddingOn = false; beerT = 0;
            if (tentSr != null) tentSr.enabled = false;
            foreach (var u in uncles) u.sr.enabled = false;
            G.world.solids.Remove(tent);
            FadeTrees();
        }

        // cây trên vỉa hè che mất khe lách: làm mờ quanh rạp và quanh cảnh đang diễn ra
        void FadeTrees()
        {
            foreach (var t in G.world.treeSrs)
            {
                var p = t.transform.localPosition;
                bool by = weddingOn && p.x > tent.xMin - 40 && p.x < tent.xMax + 40 && -p.y > wj * BP && -p.y < wj * BP + RW + 40
                    || show != 0 && p.x > cx - 150 && p.x < cx + 150 && -p.y > ry && -p.y < ry + RW + 40;
                t.color = new Color(1, 1, 1, by ? .3f : 1);
            }
        }

        void UpdateWedding(float dt)
        {
            if (!weddingOn) return;
            var P = G.P;
            wT += dt;
            if (wT > WEDDING_LIFE && !G.View.Overlaps(Grow(tent, 40))) { EndWedding(); return; }
            float dist = Vector2.Distance(new Vector2(P.x, P.y), tent.center);
            if ((musicT -= dt) <= 0)
            {
                musicT = Sfx.WEDDING_LEN;
                float vol = Mathf.Clamp01(1 - dist / 480);
                if (vol > .03f) Sfx.Play("wedding", vol * .8f);
            }
            foreach (var u in uncles)
            {
                u.anim += dt;
                if (!beer && !P.Crashing && Mathf.Abs(u.x - P.x) < 13 && Mathf.Abs(u.y - 5 - P.y) < 9) Beer();
                if (u.pause > 0) { u.pause -= dt; continue; }
                u.y += u.v * dt;
                if (u.y > u.hi || u.y < u.lo)
                {
                    u.y = Mathf.Clamp(u.y, u.lo, u.hi);
                    u.v = -u.v;
                    u.pause = Random.Range(.6f, 1.2f);
                }
            }
            if (beerT > 0)
            {
                beerT -= dt;
                if ((dzoT -= dt) <= 0)
                {
                    dzoT = .9f;
                    G.ui.Say(tent.x + tent.width * Random.Range(.65f, .95f), tent.y + 14, Rnd < .5f ? Lang.T("Dzô!") : Lang.T("2, 3, dzô!"));
                }
                if (beerT <= 0) G.ui.Toast(Lang.T("Cô dâu chú rể cười tươi cảm ơn bạn. Đi giao hàng tiếp thôi, trễ rồi!"));
            }
        }

        void Beer()
        {
            beer = true; if (!Web.On) drunkDay = G.day; // mừng một lần là được đi qua thoải mái
            int paid = Debt.Charge(G, WEDDING_GIFT);
            G.dayS.gift += paid;
            beerT = beerLen = paid >= WEDDING_GIFT ? BEER_TIME : BEER_TIME + 2.5f;
            dzoT = 0;
            G.P.hold = beerT;
            G.ui.Float(G.P.x, G.P.y - 26, "-" + Data.K(paid) + Lang.T(" tiền mừng"), Pal.RedLight);
            var uc = uncles.Count > 0 ? uncles[uncles.Count - 1] : null;
            G.ui.Say(() => uc != null ? new Vector2(uc.x, uc.y - 30) : new Vector2(G.P.x, G.P.y - 30), paid >= WEDDING_GIFT ? Lang.T("Shipper hả? Vô làm ly bia mừng tụi nhỏ!") : Lang.T("Vô làm ly bia!"));
            G.ui.Toast(paid >= WEDDING_GIFT ? Lang.T("Không từ chối được, đành mừng ") + Data.K(paid) + "." : Lang.T("Không đủ tiền mừng, phải phụ bưng mâm một lúc."));
            Sfx.Play("cash");
        }

        // đi ngang rạp thì phải bò, được mừng cưới rồi thì người ta dẹp đường cho
        public float SpeedCap(float x, float y) =>
            weddingOn && x > tent.xMin - 14 && x < tent.xMax + 14 && y > wj * BP - 20 && y < wj * BP + RW + 18 ? (beer ? 48 : 30) : 999;

        // ================= 3. Shipper khác hết xăng =================
        // pal: 0 không có, 1 đang dắt xe chờ giúp, 2 chạy đi, 3 chạy tới cứu mình, 4 đang chiết xăng cho mình
        int pal, pdir = 1;
        float px, py, psp, palT, helpT, emptyT, palX0;
        bool palNag;
        readonly Sprite[] rivalSpr, pushSpr;
        readonly SpriteRenderer palSr;

        bool palSaid;
        public bool PalWaiting => pal == 1;
        public Vector2 PalPos => new Vector2(px, py);

        bool StartStranded()
        {
            if (pal != 0 || !PickSegment(60, out int k, out int j)) return false;
            pal = 1; pdir = -1;
            px = palX0 = (k + 1) * BP - 70; py = j * BP - 7; // dắt bộ trên vỉa hè phía trên (phía dưới có cây che)
            palT = 0; helpT = 0; palNag = false;
            palSaid = false;
            return true;
        }

        void UpdatePal(float dt)
        {
            var P = G.P;
            // mình cạn bình giữa đường: người từng được giúp chạy tới
            if (pal == 0)
            {
                emptyT = P.fuel <= 0 ? emptyT + dt : 0;
                bool onRow = Mathf.Repeat(P.y, BP) < RW && G.world.TileAt(P.x, P.y) == World.RD; // đang ở đường ngang
                if (emptyT > 3 && onRow && favorDay != 0 && G.day > favorDay && thief == 0 && !G.challenge)
                {
                    pal = 3; emptyT = 0;
                    py = Mathf.Floor(P.y / BP) * BP + MID;
                    pdir = P.x > 380 ? 1 : -1;
                    px = P.x - pdir * 370; psp = 125; palT = 0;
                    G.ui.Toast(Lang.T("Nghe tiếng còi quen quen... anh shipper bữa trước kìa!"));
                    Sfx.Play("horn");
                }
                return;
            }
            palT += dt;
            float dist = Vector2.Distance(new Vector2(P.x, P.y), PalPos);
            switch (pal)
            {
                case 1:
                    if (palT > HELP_LIFE && !Grow(G.View, 20).Contains(PalPos)) { pal = 0; return; }
                    bool here = dist < 46 && Mathf.Abs(P.sp) < 15 && !P.Crashing;
                    if (!palSaid && dist < 110) { palSaid = true; G.ui.Say(() => new Vector2(px, py - 30), Lang.T("Hết xăng mất rồi...")); }
                    if (!here && palX0 - px < 130) px -= 6 * dt;
                    if (here && P.fuel < HELP_FUEL * 2)
                    {
                        if (!palNag) { palNag = true; G.ui.Say(() => new Vector2(px, py - 30), Lang.T("Bình em cũng sắp cạn rồi kìa, thôi khỏi...")); }
                        return;
                    }
                    helpT = here ? helpT + dt : 0;
                    if (helpT >= HELP_TIME)
                    {
                        pal = 2; palT = 0; psp = 0; helpT = 0;
                        P.fuel -= HELP_FUEL;
                        G.soul = Mathf.Clamp(G.soul + HELP_SOUL, 0, 100);
                        favorDay = G.day;
                        Sfx.Play("win");
                        G.ui.Float(P.x, P.y - 24, Lang.T("Lương tâm +") + HELP_SOUL, Pal.TealLight);
                        G.ui.Say(() => new Vector2(px, py - 30), Lang.T("Cảm ơn nha! Bữa nào kẹt cứ hú anh!"));
                    }
                    break;
                case 2:
                    Leave(dt);
                    break;
                case 3:
                    if (P.fuel > 0 || palT > 15) { pal = 2; return; }
                    float gap = (P.x - px) * pdir;
                    psp = Mathf.MoveTowards(psp, gap < 26 ? 0 : Mathf.Min(125, (gap - 22) * 2.5f), 260 * dt);
                    px += pdir * psp * dt;
                    if (gap < 80) py = Mathf.MoveTowards(py, P.y, 45 * dt);
                    if (dist < 34) { pal = 4; palT = 0; P.hold = 1.8f; G.ui.Say(() => new Vector2(px, py - 30), Lang.T("Hết xăng hả? Có anh đây!")); }
                    break;
                case 4:
                    if (palT < 1.8f) return;
                    P.fuel = Mathf.Max(P.fuel, RETURN_FUEL);
                    favorDay = 0;
                    pal = 2; palT = 0; psp = 0;
                    Sfx.Play("win");
                    G.ui.Toast(Lang.T("Anh shipper bữa trước chiết cho mình ") + RETURN_FUEL + Lang.T("% bình. Ở hiền gặp lành!"));
                    break;
            }
        }

        void Leave(float dt)
        {
            psp = Mathf.MoveTowards(psp, 110, 70 * dt);
            px += pdir * psp * dt;
            py = Mathf.MoveTowards(py, Mathf.Floor(py / BP) * BP + MID, 30 * dt);
            if (!Grow(G.View, 30).Contains(PalPos) || px < -30 || px > World.WPX + 30) pal = 0;
        }

        // ---------- hình ----------
        public void Sync()
        {
            SyncShow();
            thiefSr.enabled = thief != 0;
            if (thief != 0) Place(thiefSr, thief == 4 ? fallSpr : hasBag ? thiefBagSpr : thiefSpr, tx, ty, ta);
            if (thief == 4) thiefSr.sortingOrder = -28000; // nằm bẹp dưới đất
            foreach (var r in runners)
            {
                r.sr.enabled = thief == 4;
                if (thief != 4) continue;
                bool sit = tT < DIZZY;
                r.sr.sprite = sit && r.down != null ? r.down : r.look[r.dir][sit ? 0 : (int)(tT * 9) % 2];
                r.sr.flipX = !sit && r.dir == 0 && r.vx < 0;
                r.sr.transform.localPosition = Art.W(r.x, r.y);
                r.sr.sortingOrder = Art.Sort(r.y);
            }
            bagSr.enabled = bagOn;
            if (bagOn)
            {
                bagSr.transform.localPosition = Art.W(bag.x, bag.y + Mathf.Sin(Film.Now * 6) * 1.5f);
                bagSr.sortingOrder = Art.Sort(bag.y) - 1;
            }
            palSr.enabled = pal != 0;
            if (pal != 0) Place(palSr, pal == 1 ? pushSpr : rivalSpr, px, py, pdir > 0 ? 0 : Mathf.PI);
            if (!weddingOn) return;
            foreach (var u in uncles)
            {
                bool still = u.pause > 0 || u.hi - u.lo < 2;
                u.sr.transform.localPosition = Art.W(u.x, u.y);
                u.sr.sortingOrder = Art.Sort(u.y);
                var set = u.v < 0 && !still ? uncleLook.up : uncleLook.down;
                u.sr.sprite = set[still ? 1 : (int)(u.anim * 6) % set.Length];
            }
        }

        static void Place(SpriteRenderer sr, Sprite[] s, float x, float y, float a)
        {
            Moto.Show(sr, s, a);
            sr.transform.localPosition = Art.W(x, y);
            sr.sortingOrder = Art.Sort(y);
        }

        // chữ và vòng tiến độ trên bản đồ
        public void DrawLabels(Ui u)
        {
            ShowLabels(u);
            bool blink = ((int)(Film.Now * 3)) % 2 == 0;
            if (thief == 1 && warned && blink) u.Mark(tx, ty - 30, "!!", Pal.RedLight);
            if (thief == 2)
            {
                u.Mark(tx, ty - 34, Lang.T("Đứng lại!"), Pal.RedLight);
                if (hp < 100) u.RingAt(tx + 24, ty - 20, 1 - hp / 100); // vòng đầy là ngã
            }
            if (bagOn) u.Mark(bag.x, bag.y - 24, Lang.T("Lượm lại hàng"), Pal.TealLight);
            if (pal == 1)
            {
                if (helpT > 0) u.Mark(px, py - 24, Lang.T("Đang chiết xăng…"), Pal.WallYLight);
                if (helpT > 0) u.RingAt(G.P.x, G.P.y - 28, helpT / HELP_TIME);
            }
            if (weddingOn)
            {
                u.Mark(tent.center.x, tent.yMin - 24, Lang.T("Đám cưới"), Pal.WallY);
                if (!beer)
                    foreach (var x in uncles) if (x.pause > 0 && x.hi - x.lo > 2) { var ux = x; u.Say(() => new Vector2(ux.x, ux.y - 30), Lang.T("Làm ly nè!")); }
                if (beerT > 0) u.RingAt(G.P.x, G.P.y - 28, beerT / beerLen);
            }
        }
    }
}
