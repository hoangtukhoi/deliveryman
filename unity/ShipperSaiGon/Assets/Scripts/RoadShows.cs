// Sự cố trên đường, đợt 2 (phần tiếp của Incidents.cs). Mỗi lúc chỉ có một cảnh, chiếm một đoạn đường ngang:
//  - Chốt CSGT: chạy từ từ qua thì thôi; chạy nhanh hoặc quay đầu bỏ chạy thì bị thổi: dừng lại phạt nhẹ, chạy luôn phạt nặng;
//  - Trâu bò chắn đường: bấm còi (H) từ từ thì tụi nó tránh, bấm dồn dập hoặc tông vào thì bị rượt. Rẽ khỏi đường là thoát;
//  - Xe ba gác đổ dưa hấu: cán trúng thì trượt bánh và phải đền; dừng lại nhặt giúp thì được tặng quà;
//  - Nhóm livestream: đi vòng sau lưng thì yên thân; chạy ngang ống kính thì lên clip, khen hay chê tùy mình chạy;
//  - Công trường đào đường: chỉ còn một làn hẹp, đợi cờ xanh mới qua; cờ đỏ là máy xúc chắn ngang làn.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class Incidents
    {
        // --- chỉnh ở đây ---
        const float SHOW_LIFE = 150;                          // cảnh tồn tại bao lâu (hết giờ và khuất màn hình mới dọn)
        const int BLOCK_BONUS = 10;                           // bù giờ cho đơn đang chạy khi đường bị chắn
        const float CP_LIMIT = 66, CP_STOP = 4;               // chốt: tốc độ tối đa (66 = khoảng 20 km/h trên đồng hồ); số giây để dừng xe
        const int CP_FINE = 100000, CP_BEER = 150000, CP_RUN = 300000;
        const float HONK_GAP = 1.3f, BULL_SPEED = 100, BULL_TIME = 6; // còi cách nhau dưới HONK_GAP giây là chọc giận trâu
        const int BULL_ANGER = 3;
        const float DIG_GO = 6.5f, DIG_STOP = 6;              // công trường: cờ xanh, cờ đỏ kéo dài bao nhiêu giây
        const int MELONS = 16, MELON_NEED = 6, MELON_PRICE = 10000;
        const float CLIP_SLOW = 50, CLIP_STAY = 3;            // đi ngang ống kính dưới tốc độ này là lịch sự; đứng lại bấy nhiêu giây là nhảy chung

        public const int CHECKPOINT = 3, CATTLE = 4, MELON = 5, LIVE = 6, ROADWORK = 7, CONVOY = 8, KEOLOA = 9, RUNNER = 10, KINDS = 11;

        int show;                  // 0 = không có, không thì là một trong các loại trên
        int sk, sj;                // đoạn đường
        float sT, cx, ry;          // đã mở bao lâu; tâm đoạn đường; mép trên lòng đường
        readonly List<SpriteRenderer> props = new List<SpriteRenderer>();

        public bool ShowOn => show != 0;
        public Vector2 ShowPos => new Vector2(cx, ry + MID);
        bool ShowBlocks => show == CATTLE || show == MELON || show == LIVE || show == ROADWORK || show == CONVOY || show == LION || show == KIDS;
        Rect ShowRect => new Rect(cx - 135, ry - 16, 270, RW + 32);

        SpriteRenderer Prop(string name, Sprite s, float x, float y)
        {
            var sr = Art.SR(name, s, x, y, Art.Sort(y), root);
            props.Add(sr);
            return sr;
        }

        bool OpenShow(int kind)
        {
            if (show != 0 || !PickSegment(150, out int k, out int j)) return false;
            show = kind; sk = k; sj = j; sT = 0;
            cx = Mathf.Round(k * BP + RW + (BP - RW) / 2f); ry = j * BP;
            FadeTrees();
            if (ShowBlocks)
            {
                G.traffic.ClearSegment();
                foreach (var o in G.orders.active) o.t += BLOCK_BONUS;
            }
            return true;
        }

        static string Bonus => G.orders.active.Count > 0 ? Lang.T(" App cộng ") + BLOCK_BONUS + Lang.T(" giây.") : "";

        void EndShow()
        {
            show = 0;
            foreach (var p in props) Object.Destroy(p.gameObject);
            workers.Clear(); digger = null;
            foreach (var r in blocks) G.world.solids.Remove(r);
            blocks.Clear();
            props.Clear(); beasts.Clear(); melons.Clear(); dancers.Clear(); cops.Clear(); EndShow2(); EndShow3();
            if (cartOn) { G.world.solids.Remove(cart); cartOn = false; }
            FadeTrees();
        }

        bool StartShow(int kind) => kind >= LION ? StartShow3(kind) : kind == CHECKPOINT ? StartCheckpoint() : kind == CATTLE ? StartCattle() : kind == MELON ? StartMelon() : kind == LIVE ? StartLive() : kind == ROADWORK ? StartRoadwork() : StartShow2(kind);

        void UpdateShow(float dt)
        {
            honkT += dt;
            if (show == 0) return;
            sT += dt;
            bool busy = Grow(G.View, 40).Overlaps(ShowRect) || show == CHECKPOINT && (cp == 2 || cp == 3);
            foreach (var b in beasts) if (b.charge > 0) busy = true;
            if (sT > SHOW_LIFE && !busy) { EndShow(); return; }
            if (sT < 5 && ShowBlocks && !Grow(G.View, 40).Overlaps(ShowRect)) G.traffic.ClearSegment(); // xe đang qua ngã tư lúc cảnh vừa mở còn lọt vào
            if (show == CHECKPOINT) UpdateCheckpoint(dt);
            else if (show == CATTLE) UpdateCattle(dt);
            else if (show == MELON) UpdateMelon(dt);
            else if (show == LIVE) UpdateLive(dt);
            else if (show == ROADWORK) UpdateRoadwork(dt);
            else if (show >= LION) UpdateShow3(dt);
            else UpdateShow2(dt);
        }

        // đang ở trên con đường có cảnh (m = tính thêm bao nhiêu px vỉa hè)
        bool InRow(float m = 16) => G.P.y > ry - m && G.P.y < ry + RW + m;

        static void Rep(int d) => G.rep = Mathf.Clamp(G.rep + d, 0, 100);
        static void Soul(int d) => G.soul = Mathf.Clamp(G.soul + d, 0, 100);
        static int Fine(int amount)
        {
            int paid = Debt.Charge(G, amount);
            G.dayS.fines += paid;
            G.ui.Float(G.P.x, G.P.y - 26, "-" + Data.K(paid), Pal.RedLight);
            return paid;
        }

        // Đẩy xe mình ra khỏi một khối chữ nhật (tâm ox, oy); trả về lực đụng, -1 nếu không chạm
        static float Push(float ox, float oy, float hx, float hy)
        {
            var P = G.P;
            if (P.Crashing || Mathf.Abs(ox - P.x) > hx + 20 || Mathf.Abs(oy - P.y) > hy + 20) return -1;
            float fx = Mathf.Cos(P.a), fy = Mathf.Sin(P.a);
            for (int s = -1; s <= 1; s += 2)
            {
                float ax = P.x + fx * 8 * s, ay = P.y + fy * 8 * s;
                var n = new Vector2(ax - Mathf.Clamp(ax, ox - hx, ox + hx), ay - Mathf.Clamp(ay, oy - hy, oy + hy));
                float d = n.magnitude;
                if (d >= 6) continue;
                if (d < .01f) n = new Vector2(-fx * s, -fy * s); else n /= d;
                float force = Mathf.Max(0, -(P.vx * n.x + P.vy * n.y));
                float tx0 = P.x + n.x * (6 - d), ty0 = P.y + n.y * (6 - d);
                if (!G.world.HitsWorld(tx0, ty0, P.a)) { P.x = tx0; P.y = ty0; }
                P.vx += n.x * force; P.vy += n.y * force;
                if (force > 1) P.sp *= .6f;
                return force;
            }
            return -1;
        }

        // ---------- còi xe (phím H) ----------
        float honkT = 9;
        public void Honk()
        {
            if (honkT < .2f) return;
            float gap = honkT;
            honkT = 0;
            Sfx.Play(Fair.HornSfx);
            G.ui.Float(G.P.x, G.P.y - 24, Lang.T("Bíp bíp!"), Pal.White);
            G.traffic?.YieldTo(G.P);
            if (show == 0 || !InRow() || Mathf.Abs(G.P.x - cx) > 190) return;
            if (show == CATTLE) HonkCattle(gap);
            else if (show == LIVE) HonkLive();
            else if (show >= LION) HonkShow3();
            else if (show > ROADWORK) HonkShow2(gap);
        }

        // ================= 4. Chốt CSGT =================
        int cp, cpSide;            // 0 chưa tới, 1 đang trong chốt, 2 bị thổi phải dừng, 3 đang làm việc, 4 xong
        float cpT;
        bool cpPraised;
        string cpWhy;
        int cpFine, drunkDay;      // drunkDay: ngày vừa uống bia ở đám cưới
        readonly List<SpriteRenderer> cops = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> workers = new List<SpriteRenderer>();
        Sprite[] copBaton, copStop, copDesk;
        SpriteRenderer deskSr;

        bool StartCheckpoint()
        {
            if (!Art.Has("props/police-umbrella") || !OpenShow(CHECKPOINT)) return false;
            cp = 0; cpPraised = false;
            copBaton = Art.Idle("people/cop-baton"); copStop = Art.Idle("people/cop-stop"); copDesk = Art.Idle("people/cop-desk");
            // trên vỉa hè: dù vàng che bàn lập biên bản, ghế xếp, mô tô trắng; dưới đường: hai anh cầm gậy
            var chair = Art.Spr("props/police-chair", Art.Bottom);
            deskSr = Prop("Desk", copDesk[0], cx - 22, ry - 1);
            Prop("Umbrella", Art.Spr("props/police-umbrella", Art.Bottom), cx - 40, ry - 4);
            Prop("Chair", chair, cx + 4, ry - 1); Prop("Chair", chair, cx + 18, ry - 2);
            Prop("PoliceBike", Art.Spr("props/police-bike", Art.Bottom), cx + 50, ry - 1);
            Prop("Cone", Art.Spr("props/cone", Art.Bottom), cx - 66, ry + 6);
            Prop("Cone", Art.Spr("props/cone", Art.Bottom), cx + 78, ry + 6);
            cops.Add(Prop("Cop", copBaton[0], cx, ry + MID + 5));
            cops.Add(Prop("Cop", copBaton[0], cx + 30, ry + RW + 12));
            return true;
        }

        void UpdateCheckpoint(float dt)
        {
            var P = G.P;
            float dx = P.x - cx;
            bool row = InRow(8);
            for (int i = 0; i < cops.Count; i++) { var c = cops[i]; var a = cp == 2 || cp == 3 ? copStop : copBaton; c.sprite = a[Art.IdleF(a.Length, i * 2.5f)]; c.flipX = dx < 0; }
            if (deskSr != null) deskSr.sprite = copDesk[Art.IdleF(copDesk.Length, 1.3f)]; // gậy chỉ về phía mình
            if (Chasing) { cp = 4; return; } // đang rượt cướp: CSGT cho qua
            switch (cp)
            {
                case 0:
                    if (row && Mathf.Abs(dx) < 95) { cp = 1; cpSide = dx < 0 ? -1 : 1; }
                    break;
                case 1:
                    if (P.Crashing) return;
                    if (row && Mathf.Abs(dx) < 70 && Mathf.Abs(P.sp) > CP_LIMIT) Whistled(Lang.T("Chạy quá tốc độ"), CP_FINE);
                    else if (row && Mathf.Abs(dx) < 24 && drunkDay == G.day) { drunkDay = 0; Whistled(Lang.T("Thổi nồng độ cồn, có mùi bia"), CP_BEER); }
                    else if (dx * cpSide < -40)
                    {
                        cp = 4;
                        if (cpPraised) return;
                        cpPraised = true;
                        Rep(1);
                        G.ui.Say(cx, ry + MID - 22, Lang.T("Đi đàng hoàng, tốt!"));
                    }
                    else if (dx * cpSide > 115 || !InRow(20)) Whistled(Lang.T("Thấy chốt là quay đầu"), CP_FINE);
                    break;
                case 2:
                    cpT -= dt;
                    if (P.Crashing) return;
                    if (Mathf.Abs(P.sp) < 8) { cp = 3; cpT = 2.5f; P.hold = 2.5f; G.ui.Say(cx, ry + MID - 22, Lang.T("Cho xem giấy tờ!")); }
                    else if (cpT <= 0)
                    {
                        cp = 4;
                        int paid = Fine(Spots.Fine(CP_RUN));
                        Rep(-5);
                        Sfx.Play("lose");
                        G.ui.Toast(Lang.T("Bỏ chạy khỏi chốt! Camera ghi lại biển số, phạt nguội ") + Data.K(paid) + Lang.T(", danh tiếng -5."));
                    }
                    break;
                case 3:
                    if ((cpT -= dt) > 0) return;
                    cp = 4;
                    int p2 = Fine(Spots.Fine(cpFine));
                    Sfx.Play("cash");
                    G.ui.Say(cx, ry + MID - 22, cpWhy + Lang.T(", phạt ") + Data.K(p2) + Lang.T(". Lần sau nhớ nghe em."));
                    break;
                case 4:
                    if (Mathf.Abs(dx) > 170 || !InRow(60)) cp = 0;
                    break;
            }
        }

        void Whistled(string why, int fine)
        {
            cp = 2; cpT = CP_STOP; cpWhy = why; cpFine = fine;
            Sfx.Play("whistle");
            G.ui.Say(cx, ry + MID - 22, Lang.T("Tuýt! ") + why + Lang.T(". Dừng xe lại!"));
        }

        // ================= 5. Trâu bò chắn đường =================
        class Beast { public float x, y, hx, hy, home, vx, vy, anim, charge, pause; public int i, face = 1; public bool aside, moving; public Sprite[] look; public SpriteRenderer sr; public bool Bull => i % 2 == 1; }
        readonly List<Beast> beasts = new List<Beast>();
        int anger;
        bool cattleClear;
        float hurtCd;

        bool StartCattle()
        {
            if (!Art.Has("anim/buffalo-walk/f0") || !Art.Has("anim/cow-walk/f0") || !OpenShow(CATTLE)) return false;
            anger = 0; cattleClear = false; hurtCd = 0;
            float[] oy = { -2, 21, 45, 69 }, ox = { -34, 12, -12, 34 }; // bốn con chắn kín từ vỉa hè này sang vỉa hè kia
            for (int i = 0; i < 4; i++)
            {
                string n = "anim/" + (i % 2 == 1 ? "buffalo" : "cow") + "-walk/f";
                var b = new Beast { i = i, x = cx + ox[i], y = ry + oy[i], home = cx + ox[i], face = i < 2 ? 1 : -1, anim = i * .7f, pause = Rnd * 3, look = new Sprite[4] };
                for (int f = 0; f < 4; f++) b.look[f] = Art.Spr(n + f, Art.Bottom);
                b.hx = b.x; b.hy = b.y;
                b.sr = Prop("Beast", b.look[0], b.x, b.y);
                beasts.Add(b);
            }
            return true;
        }

        void HonkCattle(float gap)
        {
            if (gap < HONK_GAP)
            {
                if (++anger >= BULL_ANGER) Charge();
                else { var b1 = beasts[1]; G.ui.Say(() => new Vector2(b1.x, b1.y - 30), Lang.T("Phì phì...!")); }
                return;
            }
            anger = Mathf.Max(0, anger - 1);
            Beast best = null;
            float bd = float.MaxValue;
            foreach (var b in beasts)
            {
                if (b.aside || b.charge > 0) continue;
                float d = Mathf.Abs(b.y - G.P.y) + (b.i == 0 || b.i == 3 ? 200 : 0); // hai con giữa đường tránh trước
                if (d < bd) { bd = d; best = b; }
            }
            if (best == null) return;
            MoveAside(best);
            Sfx.Play("moo", .7f, Random.Range(.9f, 1.1f));
            var bb = best; G.ui.Say(() => new Vector2(bb.x, bb.y - 30), best.Bull ? Lang.T("Nghé ọ...") : Lang.T("Ụm bò..."));
            if (cattleClear || !beasts[1].aside || !beasts[2].aside) return;
            cattleClear = true;
            Rep(1);
            G.ui.Toast(Lang.T("Tụi nó tránh rồi, đường thông! Danh tiếng +1."));
        }

        void MoveAside(Beast b)
        {
            b.aside = true;
            b.hy = b.i < 2 ? ry - 4 : ry + RW + 13;
        }

        void Charge()
        {
            anger = 0;
            var pp = new Vector2(G.P.x, G.P.y);
            Beast p = beasts[1], q = beasts[3];
            var b = Vector2.Distance(new Vector2(p.x, p.y), pp) < Vector2.Distance(new Vector2(q.x, q.y), pp) ? p : q;
            if (b.charge > 0) return;
            b.charge = BULL_TIME + .8f; b.vx = b.vy = 0;
            G.P.shake = .25f;
            Sfx.Play("moo", 1, .7f);
            G.ui.Say(() => new Vector2(b.x, b.y - 30), Lang.T("ỤM BÒÒÒ!!!"));
            G.ui.Toast(Lang.T("Trâu điên rồi! Chạy lẹ, quẹo đường khác là thoát!"));
        }

        void UpdateCattle(float dt)
        {
            var P = G.P;
            hurtCd -= dt;
            bool mad = false;
            foreach (var b in beasts)
            {
                float ox = b.x, oy = b.y;
                b.anim += dt;
                if (b.charge > 0)
                {
                    b.charge -= dt;
                    var to = new Vector2(P.x - b.x, P.y - b.y);
                    if (!InRow(22) || P.Crashing) b.charge = 0;
                    var v = to.normalized * BULL_SPEED * Mathf.Clamp01((BULL_TIME - b.charge) * 1.6f); // cào đất một nhịp rồi mới lấy đà
                    float k = Mathf.Min(1, dt * 4);
                    b.vx = Mathf.Lerp(b.vx, v.x, k); b.vy = Mathf.Lerp(b.vy, v.y, k);
                    b.x += b.vx * dt;
                    b.y = Mathf.Clamp(b.y + b.vy * dt, ry - 6, ry + RW + 14);
                    if (b.charge > 0 && to.magnitude < 23 && hurtCd <= 0)
                    {
                        hurtCd = 2; b.charge = 0;
                        P.vx += b.vx; P.vy += b.vy;
                        P.Crash(150, "", (P.x + b.x) / 2, (P.y + b.y) / 2);
                        G.ui.Toast(Lang.T("Bị trâu húc té rồi! Lần sau bấm còi nhẹ thôi."));
                    }
                    if (b.charge <= 0) { b.charge = 0; b.pause = 1.5f; b.vx = b.vy = 0; MoveAside(b); }
                }
                else if (b.pause > 0 && !(b.aside && Mathf.Abs(b.hy - b.y) > 1 && b.pause < 1)) b.pause -= dt;
                else
                {
                    // về chỗ của mình, tới nơi thì lững thững qua lại
                    float far = Mathf.Max(Mathf.Abs(b.hx - b.x), Mathf.Abs(b.hy - b.y)), sp = far > 40 ? 45 : far > 8 ? 24 : 6;
                    b.x = Mathf.MoveTowards(b.x, b.hx, sp * dt); b.y = Mathf.MoveTowards(b.y, b.hy, sp * dt);
                    if (far < .5f) { b.hx = b.home + Random.Range(-7f, 7f); b.pause = Random.Range(1.5f, 4f); }
                }
                b.moving = Mathf.Abs(b.x - ox) + Mathf.Abs(b.y - oy) > .01f;
                if (Mathf.Abs(b.x - ox) > .02f) b.face = b.x > ox ? 1 : -1;
                if (b.charge > 0) continue;
                float f = Push(b.x, b.y - 4, 15, 9);
                if (f <= 45 || hurtCd > 0) continue;
                hurtCd = 1.5f;
                P.Crash(Mathf.Min(125, f * 1.3f), "", (P.x + b.x) / 2, (P.y + b.y) / 2);
                anger += 2;
                if (anger >= BULL_ANGER) { mad = true; continue; }
                var bh = b; G.ui.Say(() => new Vector2(bh.x, bh.y - 30), Lang.T("Phì phì...!"));
                G.ui.Toast(Lang.T("Tông trúng ") + (b.Bull ? Lang.T("trâu") : Lang.T("bò")) + Lang.T("! Nó nhìn mình thấy ghê..."));
            }
            if (mad) Charge();
        }

        // ================= 6. Xe ba gác đổ dưa hấu =================
        class Fruit { public float x, y, vx, vy, rot, fly; public int st; public SpriteRenderer sr; } // st: 0 lăn, 1 bẹp, 2 bay về xe
        readonly List<Fruit> melons = new List<Fruit>();
        Rect cart;
        bool cartOn, melonPaid, melonDone;
        int picked;
        float pickT;

        bool StartMelon()
        {
            if (!Art.Has("props/melon-cart") || !OpenShow(MELON)) return false;
            melonPaid = melonDone = false; picked = 0; pickT = 0;
            var tex = Art.Tex("props/melon-cart");
            Prop("MelonCart", Art.Spr("props/melon-cart", Art.Bottom), cx, ry + 12);
            cart = new Rect(cx - tex.width / 2f + 3, ry - 8, tex.width - 6, 17);
            G.world.solids.Add(cart); cartOn = true;
            Prop("Owner", PedLook.Load("vendor").down[0], cx + tex.width / 2f + 9, ry + 8);
            var spr = Art.Spr("props/melon", Art.Center);
            for (int i = 0; i < MELONS; i++)
            {
                var m = new Fruit { x = cx + Random.Range(-115f, 115f), y = ry + Random.Range(20f, 60f), vx = Random.Range(-9f, 9f), vy = Random.Range(7f, 17f) * (Rnd < .5f ? 1 : -1), rot = Rnd * 360 };
                m.sr = Prop("Melon", spr, m.x, m.y);
                melons.Add(m);
            }
            G.ui.Say(cart.xMax + 12, ry - 22, Lang.T("Trời ơi dưa của tui! Ai phụ nhặt với!"));
            return true;
        }

        void UpdateMelon(float dt)
        {
            var P = G.P;
            var f = new Vector2(Mathf.Cos(P.a), Mathf.Sin(P.a)) * 8;
            var pp = new Vector2(P.x, P.y);
            float bd = 50;
            Fruit near = null;
            foreach (var m in melons)
            {
                if (m.st == 1) continue;
                if (m.st == 2)
                {
                    m.fly += dt * 1.8f;
                    float k = Mathf.Min(1, dt * 7);
                    m.x = Mathf.Lerp(m.x, cx, k); m.y = Mathf.Lerp(m.y, ry + 2, k);
                    m.rot += 500 * dt;
                    if (m.fly >= 1) m.sr.enabled = false;
                    continue;
                }
                m.x += m.vx * dt; m.y += m.vy * dt;
                m.rot -= (m.vx + m.vy) * dt * 11;
                float top = m.x > cart.xMin - 6 && m.x < cart.xMax + 6 ? ry + 17 : ry + 4;
                if (m.y < top && m.vy < 0 || m.y > ry + RW - 4 && m.vy > 0) m.vy = -m.vy;
                if (Mathf.Abs(m.x - cx) > 125 && m.vx * (m.x - cx) > 0) m.vx = -m.vx;
                if (Mathf.Abs(m.vy) > 17) m.vy *= 1 - dt;
                if (Mathf.Abs(m.vx) > 9) m.vx *= 1 - dt;
                if (P.Crashing) continue;
                var mp = new Vector2(m.x, m.y);
                float d = Mathf.Min(Vector2.Distance(mp, pp + f), Vector2.Distance(mp, pp - f));
                if (d < 10)
                {
                    if (Mathf.Abs(P.sp) > 35) { Squash(m); continue; }
                    var n = (mp - pp).normalized; // đi chậm thì chỉ đẩy trái dưa lăn đi
                    m.vx = n.x * 28; m.vy = n.y * 28;
                }
                if (d < bd) { bd = d; near = m; }
            }
            if (near == null || Mathf.Abs(P.sp) > 12 || P.Crashing) { pickT = 0; return; }
            if ((pickT += dt) < .5f) return;
            pickT = 0;
            near.st = 2; picked++;
            Sfx.Play("pick", .7f);
            if (melonDone || picked < MELON_NEED) { G.ui.Float(P.x, P.y - 24, melonDone ? Lang.T("Thêm trái nữa!") : Lang.T("Nhặt ") + picked + "/" + MELON_NEED, Pal.TealLight); return; }
            melonDone = true;
            Soul(4); Rep(2);
            foreach (var o in G.orders.active) o.t += 8;
            bool room = Bag.RoomFor(0) > 0;
            if (room) Bag.n[0]++;
            Sfx.Play("win");
            G.ui.Float(P.x, P.y - 24, Lang.T("Lương tâm +4"), Pal.TealLight);
            G.ui.Say(cart.xMax + 12, ry - 22, Lang.T("Trời ơi cảm ơn con nhiều lắm!"));
            G.ui.Toast((room ? Lang.T("Cô dúi cho ly nước ép dưa: nhận thêm 1 Nước tăng lực (Q).") : Lang.T("Cô bổ dưa mời ăn tại chỗ, ngọt thiệt.")) + Lang.T(" Danh tiếng +2."));
        }

        void Squash(Fruit m)
        {
            var P = G.P;
            m.st = 1;
            m.sr.sprite = Art.Spr("props/melon-smashed", Art.Center);
            float side = Rnd < .5f ? -55 : 55;
            P.vx -= Mathf.Sin(P.a) * side; P.vy += Mathf.Cos(P.a) * side; // trượt bánh sang một bên
            P.sp *= .75f; P.shake = Mathf.Max(P.shake, .18f);
            G.orders.Damage("bump", 6);
            G.fx.Spawn(G.fx.Splash, m.x, m.y);
            Sfx.Play("splash", .9f, 1.3f);
            int paid = Fine(MELON_PRICE);
            if (melonPaid) return;
            melonPaid = true;
            G.ui.Say(cart.xMax + 12, ry - 22, Lang.T("Dưa của tui!!! Đền đây!"));
            G.ui.Toast(Lang.T("Bẹp! Đền ") + Data.K(paid) + Lang.T(" một trái."));
        }

        // ================= 7. Livestream giữa đường =================
        class Dancer { public float x, y, hy, down, t; public PedLook look; public SpriteRenderer sr; }
        readonly List<Dancer> dancers = new List<Dancer>();
        bool clipDone, inClip, clipHit;
        float clipMax, clipT, cutT, beatT, liveHitCd;
        int liveHonks;

        bool StartLive()
        {
            if (!Art.Has("props/ringlight") || !OpenShow(LIVE)) return false;
            clipDone = inClip = clipHit = false; cutT = beatT = liveHitCd = 0; liveHonks = 0;
            PedLook girl = PedLook.Load("girl"), man = PedLook.Load("man"), nonla = PedLook.Load("nonla");
            var set = new[] { girl, man, girl };
            for (int i = 0; i < 3; i++)
            {
                var d = new Dancer { x = cx + (i - 1) * 24, y = ry + 15, hy = ry + 15, look = set[i], t = i * .13f };
                d.sr = Prop("Dancer", d.look.down[0], d.x, d.y);
                dancers.Add(d);
            }
            Prop("RingLight", Art.Spr("props/ringlight", Art.Bottom), cx, ry + RW + 13);
            Prop("Host", man.up[0], cx - 15, ry + RW + 14);
            Prop("Crowd", nonla.up[0], cx + 18, ry + RW + 14);
            Prop("Crowd", girl.up[0], cx + 32, ry + RW + 12);
            return true;
        }

        void HonkLive()
        {
            if (++liveHonks == 1)
            {
                cutT = 7;
                G.ui.Say(cx - 15, ry + RW - 16, Lang.T("Cắt! Né cho ảnh qua!"));
                G.ui.Toast(Lang.T("Nhóm quay clip ngưng lại, né vô lề cho mình qua. Lẹ lên!"));
            }
            else if (cutT <= 0)
            {
                Rep(-1);
                G.ui.Say(cx - 15, ry + RW - 16, Lang.T("Bóp còi hoài vậy trời?"));
            }
        }

        void UpdateLive(float dt)
        {
            var P = G.P;
            float dx = P.x - cx, dy = P.y - ry;
            cutT = Mathf.Max(0, cutT - dt); liveHitCd -= dt;
            if ((beatT -= dt) <= 0)
            {
                beatT = Sfx.BEAT_LEN;
                float vol = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(P.x, P.y), ShowPos) / 400);
                if (vol > .03f && cutT <= 0) Sfx.Play("beat", vol * .7f);
            }
            foreach (var d in dancers)
            {
                d.t += dt;
                if (d.down > 0) { d.down -= dt; continue; }
                d.y = Mathf.MoveTowards(d.y, cutT > 0 ? ry - 4 : d.hy, 34 * dt);
                float f = Push(d.x, d.y - 3, 4, 4);
                if (f < 30 || liveHitCd > 0) continue;
                liveHitCd = 2; d.down = 2.2f; clipHit = true;
                G.orders.Damage("crash", 8);
                Sfx.Play("crash", .5f);
                int paid = Fine(50000);
                Rep(-4);
                G.ui.Toast(Lang.T("Tông trúng người đang quay clip! Đền ") + Data.K(paid) + Lang.T(" tiền thuốc, danh tiếng -4."));
            }
            if (clipDone) return;
            // khung hình: khoảng giữa nhóm nhảy và điện thoại
            if (cutT <= 0 && Mathf.Abs(dx) < 40 && dy > 22 && dy < RW + 4)
            {
                if (!inClip) { inClip = true; clipMax = clipT = 0; Sfx.Play("shutter", .6f); }
                clipMax = Mathf.Max(clipMax, Mathf.Abs(P.sp));
                clipT = Mathf.Abs(P.sp) < 12 && !P.Crashing ? clipT + dt : 0;
                if (clipT < CLIP_STAY) return;
                clipDone = true; inClip = false;
                Rep(5); Soul(1);
                Sfx.Play("win");
                G.ui.Float(P.x, P.y - 24, Lang.T("Danh tiếng +5"), Pal.TealLight);
                G.ui.Toast(Lang.T("Shipper xuống xe nhảy chung, clip lên triệu view! Danh tiếng +5."));
            }
            else if (inClip)
            {
                inClip = false;
                if (cutT > 0) return;   // đã cắt máy giữa chừng
                clipDone = true;
                if (clipHit) return;    // đã bị phạt vì tông người
                bool slow = clipMax < CLIP_SLOW, good = Rnd < (slow ? .8f : .25f);
                Rep(good ? 3 : -3);
                Sfx.Play(good ? "win" : "lose", .8f);
                G.ui.Float(P.x, P.y - 24, Lang.T("Danh tiếng ") + (good ? "+3" : "-3"), good ? Pal.TealLight : Pal.RedLight);
                G.ui.Toast(good
                    ? slow ? Lang.T("Lên clip: \"Anh shipper dễ thương đi ngang\". Mọi người thả tim tới tấp, danh tiếng +3.")
                           : Lang.T("Lên clip: \"Shipper chạy như phim hành động\". May mà ai cũng khen, danh tiếng +3.")
                    : slow ? Lang.T("Lên clip đúng lúc đang ngáp, bị đem ra chế ảnh khắp nơi. Danh tiếng -3.")
                           : Lang.T("Lên clip: \"Shipper phóng ẩu suýt tông người\". Dân mạng mắng quá trời, danh tiếng -3."));
            }
        }

        // ================= 8. Công trường đào đường =================
        readonly List<Rect> blocks = new List<Rect>();
        SpriteRenderer digger;
        Sprite[] flagGo, flagStop;
        float digT, digY;
        bool digPraised, digScold;
        int digSide;               // đang qua làn hẹp từ phía nào (0 = chưa vào)

        bool DigGo => digT < DIG_GO;

        void Block(float x, float y, float w, float h)
        {
            var r = new Rect(x, y, w, h);
            blocks.Add(r); G.world.solids.Add(r);
        }

        bool StartRoadwork()
        {
            if (!Art.Has("props/trench") || !OpenShow(ROADWORK)) return false;
            digT = Rnd * DIG_GO; digPraised = digScold = false; digSide = 0; digY = ry + 36; hurtCd = 0;
            Sprite bar = Art.Spr("props/barrier", Art.Bottom), cone = Art.Spr("props/cone", Art.Bottom);
            flagGo = Art.Idle("people/worker-go"); flagStop = Art.Idle("people/worker-stop");
            // hố đào và máy xúc chiếm nửa trên đường, chỉ chừa một làn khoảng 26 px phía dưới
            Prop("Trench", Art.Spr("props/trench", Art.Bottom), cx - 28, ry + 38).sortingOrder = -28000;
            Block(cx - 78, ry - 16, 158, 54);
            Block(cx - 78, ry + RW + 2, 158, 14);
            Prop("Barrier", bar, cx - 64, ry - 1); Prop("Barrier", bar, cx - 20, ry - 1);
            for (int i = 0; i < 5; i++) Prop("Cone", cone, cx - 76 + i * 38, ry + RW + 11);
            Prop("Cone", cone, cx - 76, ry + 18); Prop("Cone", cone, cx - 76, ry + 38); Prop("Cone", cone, cx + 78, ry + 18);
            digger = Prop("Digger", Art.Spr("props/excavator", Art.Bottom), cx + 46, digY);
            workers.Add(Prop("Worker", flagGo[0], cx - 92, ry + 34));
            workers.Add(Prop("Worker", flagGo[0], cx + 94, ry + 34));
            return true;
        }

        void UpdateRoadwork(float dt)
        {
            var P = G.P;
            hurtCd -= dt;
            bool was = DigGo;
            digT = (digT + dt) % (DIG_GO + DIG_STOP);
            if (was != DigGo) digScold = false;
            // cờ đỏ phất trước hơn một giây rồi máy xúc mới lùi ra làn, và rút về trước khi có cờ xanh
            float red = digT - DIG_GO, y0 = digY;
            digY = Mathf.MoveTowards(digY, red > 1.3f && red < DIG_STOP - 1.2f ? ry + RW + 2 : ry + 36, 34 * dt);
            float f = Push(cx + 46, digY - 6, 17, 8);
            if (f >= 0 && hurtCd <= 0 && (digY > y0 || f > 45))
            {
                hurtCd = 2;
                P.Crash(Mathf.Max(90, Mathf.Min(125, f * 1.3f)), "", P.x, P.y - 6);
                Rep(-1);
                G.ui.Say(cx + (P.x < cx ? -92 : 94), ry + 6, Lang.T("Cờ đỏ mà cũng ráng lách hả?"));
                G.ui.Toast(Lang.T("Đụng máy xúc! Danh tiếng -1."));
            }
            float dx = P.x - cx;
            bool lane = Mathf.Abs(dx) < 72 && P.y > ry + 34 && P.y < ry + RW + 6;
            if (lane && digSide == 0)
            {
                digSide = dx < 0 ? -1 : 1;
                if (!DigGo && red > .6f && !digScold) { digScold = true; G.ui.Say(cx + digSide * 93, ry + 6, Lang.T("Ê ê, cờ đỏ kìa!")); Sfx.Play("whistle", .6f); }
            }
            else if (!lane && digSide != 0)
            {
                bool through = dx * digSide < 0 && Mathf.Abs(dx) >= 72;
                digSide = 0;
                if (!through || digPraised || digScold || hurtCd > 0) return;
                digPraised = true;
                Rep(1);
                G.ui.Float(P.x, P.y - 24, Lang.T("Danh tiếng +1"), Pal.TealLight);
                G.ui.Say(cx + (P.x < cx ? -92 : 94), ry + 6, Lang.T("Cảm ơn chú em chịu đợi nha!"));
            }
        }

        // ---------- hình và chữ ----------
        void SyncShow()
        {
            if (show >= LION) SyncShow3(); else SyncShow2();
            if (digger != null)
            {
                digger.transform.localPosition = Art.W(cx + 46, digY + (DigGo ? 0 : (int)(Film.Now * 12) % 2)); // nổ máy thì rung
                digger.sortingOrder = Art.Sort(digY);
                for (int i = 0; i < workers.Count; i++) { var a = DigGo ? flagGo : flagStop; workers[i].sprite = a[Art.IdleF(a.Length, i * 3)]; }
            }
            foreach (var b in beasts)
            {
                b.sr.sprite = b.look[b.moving ? (int)(b.anim * (b.charge > 0 ? 14 : 5)) % 4 : 0];
                b.sr.flipX = b.face < 0;
                b.sr.transform.localPosition = Art.W(b.x, b.y);
                b.sr.sortingOrder = Art.Sort(b.y);
            }
            foreach (var m in melons)
            {
                float up = m.st == 2 ? Mathf.Sin(Mathf.Clamp01(m.fly) * Mathf.PI) * 24 : 0;
                m.sr.transform.localPosition = Art.W(m.x, m.y - up);
                m.sr.transform.localRotation = m.st == 1 ? Quaternion.identity : Quaternion.Euler(0, 0, Mathf.Round(m.rot / 45) * 45);
                m.sr.sortingOrder = m.st == 1 ? -28000 : Art.Sort(m.y + (m.st == 2 ? 40 : 0));
            }
            foreach (var d in dancers)
            {
                bool lie = d.down > 0, dance = cutT <= 0 && !lie;
                int beat = (int)(d.t * 5);
                bool spin = dance && beat % 8 >= 6; // nhún theo nhịp, cứ 8 nhịp thì xoay một vòng
                var set = spin ? beat % 2 == 0 ? d.look.side : d.look.up : d.look.down;
                d.sr.sprite = set[lie ? 1 : beat % set.Length];
                d.sr.flipX = dance && !spin && beat / 2 % 2 == 1;
                d.sr.transform.localPosition = Art.W(d.x, d.y - (dance && beat % 2 == 0 ? 2 : 0));
                d.sr.transform.localRotation = Quaternion.Euler(0, 0, lie ? 90 : 0);
                d.sr.sortingOrder = Art.Sort(d.y);
            }
        }

        void ShowLabels(Ui u)
        {
            if (show == 0) return;
            var P = G.P;
            bool blink = ((int)(Film.Now * 3)) % 2 == 0, close = InRow(30) && Mathf.Abs(P.x - cx) < 200;
            if (show == CHECKPOINT)
            {
                u.Mark(cx, ry - 68, Lang.T("Chốt CSGT · tối đa 20 km/h"), Pal.WallYLight);
                if (cp == 1 && Mathf.Abs(P.sp) > CP_LIMIT && blink) u.Mark(P.x, P.y - 36, Lang.T("Chậm lại!"), Pal.RedLight);
                if (cp != 2) return;
                u.RingAt(P.x, P.y - 28, Mathf.Clamp01(cpT / CP_STOP));
            }
            else if (show == CATTLE)
            {
                if (!blink) return;
                foreach (var b in beasts) if (b.charge > 0) u.Mark(b.x, b.y - 36, "!!", Pal.RedLight);
                if (anger > 0) u.Mark(beasts[1].x, beasts[1].y - 36, anger > 1 ? "!!" : "!", Pal.OrangeLight);
            }
            else if (show == MELON)
            {
                if (close && !melonDone) u.Say(cart.xMax + 12, ry - 22, Lang.T("Trời ơi dưa của tui! Ai phụ nhặt với!"));
                if (pickT > 0) u.RingAt(P.x, P.y - 28, pickT / .5f);
            }
            else if (show == ROADWORK)
            {
                u.Mark(cx, ry - 32, Lang.T("Đào đường"), Pal.WallYLight);
                if (close) foreach (var w in workers) u.Say(w.transform.localPosition.x, ry + 4, DigGo ? Lang.T("Qua đi!") : Lang.T("Dừng!"));
            }
            else if (show >= LION) Labels3(u, close);
            else if (show > ROADWORK) Labels2(u, close);
            else
            {
                if (cutT <= 0) u.Mark(cx, ry - 32, "LIVE", blink ? Pal.White : Pal.RedLight);
                if (close && !clipDone && !inClip && cutT <= 0) u.Mark(cx, ry + RW + 20, Lang.T("Ống kính: chạy chậm hoặc dừng lại nhảy chung"), Pal.White);
                if (inClip && clipT > 0) u.RingAt(P.x, P.y - 28, clipT / CLIP_STAY);
            }
        }
    }
}
