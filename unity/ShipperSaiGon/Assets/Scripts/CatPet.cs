// Bản 1.9: mèo đã nuôi thành pet, dắt theo đi ship. Có dây dắt, mèo chạy theo sau xe (đi theo đúng vệt xe vừa chạy nên không cắt ngang nhà),
// đứng lại thì ngồi, đứng lâu thì liếm lông; đi bộ cũng theo. Mỗi lần dắt 1 con, chọn ở phòng trọ (bấm vào mèo).
// Chỉ để vui: không cộng chỉ số, xe cộ không đụng mèo, không lạc được. Đang đua thì mèo ngồi chờ ở nhà (ẩn).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class CatPet
    {
        const float GAP = 30, GAP_STOP = 20, GAP_WALK = 16; // khoảng cách sau xe lúc chạy / lúc đứng / lúc đi bộ
        const int DOTS = 64;                                // dây vẽ bằng từng điểm ảnh cho hợp hình pixel

        static SpriteRenderer sr; static readonly List<SpriteRenderer> rope = new List<SpriteRenderer>();
        static Sprite[] fr; static string frId;
        static readonly List<Vector2> trail = new List<Vector2>(); // vệt người/xe, điểm mới nhất ở cuối
        static Vector2 pos; static bool placed; static int row = Cats.SIT; static bool flip;
        static float phase, still, talk = 12, spd, eatT;
        static Sprite dot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sr = null; rope.Clear(); fr = null; frId = null; trail.Clear(); placed = false; dot = null; talk = 12; eatT = 0; }

        // ---------- chọn mèo ----------
        // Life "pet" = thứ tự trong Cats.All + 1 (0 = không dắt con nào)
        public static CatDef Cur { get { int i = Life.N("pet") - 1; return i >= 0 && i < Cats.All.Length && Cats.Home(Cats.All[i]) ? Cats.All[i] : null; } }
        public static void Take(CatDef c) { Life.Set("pet", c == null ? 0 : Array.IndexOf(Cats.All, c) + 1); placed = false; }

        // bấm vào mèo trong phòng
        public static void Menu(Game g, string id)
        {
            var c = Cats.Of(id); if (c == null) return;
            bool mine = Cur == c, hungry = CatBowl.Hungry(id);
            var ch = new List<(string, Action)>();
            if (hungry) Cats.FeedChoices(ch, i => RoomCats.Feed(g, id, i));
            if (mine) ch.Add((Lang.T("Hôm nay cho nó ở nhà"), () => { Take(null); Sfx.Play("select"); g.ui.Toast(c.name + Lang.T(" ở nhà ngủ")); }));
            else ch.Add((Lang.T("Đeo dây, dắt theo đi ship"), () => { Take(c); Sfx.Play("select"); g.ui.Toast(c.name + Lang.T(" đứng sẵn ở cửa, đòi đi")); }));
            ch.Add((Lang.T("Vuốt ve một chút"), () => { Needs.Buff("vui"); g.Skip(5); g.ui.Toast(c.name + Lang.T(" kêu rừ rừ")); }));
            ch.Add((Lang.T("Thôi"), null));
            string s = mine ? Lang.T("Đang đeo dây, lát ra đường là chạy theo xe.") : CatStray.Risk(id) ? Lang.T("Nó ngồi xa xa, ngó cái tô trống. Nay mà nhịn nữa chắc nó bỏ đi.") : hungry ? Lang.T("Nó cọ đầu vô chân bạn. Hôm nay chưa ăn gì.") : Lang.T("Nó cọ đầu vô chân bạn, no bụng rồi.");
            if (hungry && Cats.FoodSlots().Count == 0) s += Lang.T(" (Hết đồ ăn cho mèo rồi, mua ở Tạp hóa Bảy.)");
            Life.Ask(g, c.name, "shipper", new[] { ("", s) }, ch.ToArray());
        }

        /// <summary>bản giờ thật: đang dắt mèo ngoài đường mà nó chưa ăn thì lấy đồ ăn trong túi cho ăn luôn, khỏi chạy về phòng</summary>
        public static bool CanFeed(Game g) => RealTime.On && g.home == null && g.river == null && !Race.On && sr != null && sr.enabled && Cur != null && CatBowl.Hungry(Cur.id);
        public static void FeedHere(Game g, int i)
        {
            var c = Cur; if (c == null || Bag.n[i] <= 0) return;
            Bag.n[i]--; CatBowl.Ate(c.id, Bag.Defs[i].id); eatT = 3.2f; phase = 0; talk = 5; Sfx.Play("pick"); Needs.Buff("vui");
            g.ui.Toast(c.name + Lang.T(" Nó ăn ngon lành. Hôm nay no rồi."));
        }

        // ---------- ngoài phố ----------
        public static void Build(World w)
        {
            sr = null; rope.Clear(); trail.Clear(); placed = false; frId = null;
            if (Game.I != null && Game.I.challenge) return;
            if (dot == null) { var im = new Img(1, 1); im.px[0] = new Color32(255, 255, 255, 255); dot = Art.FromImg(im, new Vector2(0, 0)); }
            sr = Art.SR("CatPet", dot, 0, 0, 0, w.root); sr.enabled = false;
            for (int i = 0; i < DOTS; i++) { var d = Art.SR("Leash" + i, dot, 0, 0, 0, w.root); d.color = Pal.RedLight; d.enabled = false; rope.Add(d); }
        }

        static void Hide() { if (sr != null) sr.enabled = false; foreach (var d in rope) d.enabled = false; placed = false; }

        // gọi mỗi khung hình sau Player.Sync
        /// <summary>cất hình con mèo đi theo với sợi dây (Treo.cs)</summary>
        public static void An(bool an) { if (sr != null) sr.forceRenderingOff = an; foreach (var r in rope) if (r != null) r.forceRenderingOff = an; }
        public static void Sync(Game g, float dt, bool run)
        {
            if (sr == null) return;
            var c = Cur; var P = g.P;
            if (c == null || Race.On || g.home != null || g.river != null || !Art.Has("props/catc-" + c.id)) { if (sr.enabled || placed) Hide(); return; }
            string key = c.id + Collar.Worn(c.id, true); if (frId != key) { fr = Collar.Strip(c.id, Collar.Worn(c.id, true)); frId = key; }
            var me = new Vector2(P.x, P.y); var fwd = new Vector2(Mathf.Cos(P.a), Mathf.Sin(P.a));
            if (!placed || (me - pos).magnitude > 160) // mới ra đường, qua map, đi tàu: đặt lại sau xe
            {
                trail.Clear(); placed = true;
                for (int i = 10; i >= 0; i--) trail.Add(me - fwd * i * 3);
                pos = Beside(g, me, fwd, me - fwd * GAP_STOP); row = Cats.SIT; still = 0; spd = 0;
            }
            if (run && dt > 0) Move(g, me, dt);

            sr.enabled = true;
            sr.transform.localPosition = Art.W(pos.x, pos.y);
            sr.flipX = row == Cats.SIDE && flip;
            sr.sortingOrder = Art.Sort(pos.y) + (P.boat ? 4 : 0);
            sr.sprite = fr[row * Cats.NF + (int)phase % Cats.NF];
            Rope(P, me, fwd);
        }

        static void Move(Game g, Vector2 me, float dt)
        {
            var P = g.P;
            if ((me - trail[trail.Count - 1]).sqrMagnitude > 4) { trail.Add(me); if (trail.Count > 120) trail.RemoveAt(0); }
            bool stop = P.onFoot ? (me - trail[trail.Count - 1]).sqrMagnitude < .01f && P.vx == 0 && P.vy == 0 : Mathf.Abs(P.sp) < 6;
            var want = Behind(me, P.boat ? RealTime.On ? -9 : 6 : P.onFoot ? GAP_WALK : stop ? GAP_STOP : GAP);
            if (stop && !P.boat) want = Beside(g, me, new Vector2(Mathf.Cos(P.a), Mathf.Sin(P.a)), want);
            var e = want - pos; float far = e.magnitude;
            // càng xa càng chạy nhanh, tới gần thì chậm lại
            float target = far < 1.5f ? 0 : Mathf.Max(24, far * 7);
            spd = Mathf.Lerp(spd, target, 1 - Mathf.Exp(-dt * 14));
            float step = eatT > 0 && far < 40 ? 0 : Mathf.Min(far, spd * dt);
            bool walk = far > 3 || !stop && far > 1.5f;
            if (step > 0 && far > .01f) pos += e / far * step;
            if (eatT > 0) eatT -= dt;
            if (eatT > 0 && far < 40) { still = 0; row = Cats.EAT; flip = false; phase += 5 * dt; return; } // đang ăn: đứng yên một chỗ
            if (walk)
            {
                still = 0;
                float ax = Mathf.Abs(e.x), ay = Mathf.Abs(e.y);
                bool side = row == Cats.SIDE ? ax * 1.4f > ay : ax > ay * 1.4f; // hơi lì, khỏi nhấp nháy khi đi chéo
                row = side ? Cats.SIDE : e.y > 0 ? Cats.DOWN : Cats.UP;
                if (side) flip = e.x > 0;
                phase += Mathf.Clamp(step / dt / 6f, 5, 20) * dt; // chạy nhanh thì chân guồng nhanh
            }
            else
            {
                still += dt;
                int want2 = still < 6 ? Cats.SIT : still % 14 < 5 ? Cats.LICK : Cats.SIT;
                if (still < .12f) want2 = row; // xe nhích từng chút: đừng ngồi xuống đứng lên liên tục
                if (want2 != row) { row = want2; phase = 0; }
                phase += (row == Cats.LICK ? 6 : row == Cats.SIT ? 4 : 0) * dt;
            }
            if ((talk -= dt) <= 0)
            {
                talk = UnityEngine.Random.Range(25f, 50f);
                g.ui.Say(() => new Vector2(pos.x, pos.y - 24), P.fishing ? Lang.T("Meo! (Cá đâu?)") : CatBowl.Hungry(Cur.id) && RealTime.On ? Lang.T("Meo... (đói)") : UnityEngine.Random.value < .6f ? Lang.T("Meo~") : Lang.T("Meo?"));
            }
        }

        // đứng lại mà mặt quay lên/xuống thì mèo ngồi bên hông (ngồi sau lưng là bị người che hoặc lọt vô nhà); chỗ đang ngồi được ưu tiên
        static Vector2 Beside(Game g, Vector2 me, Vector2 fwd, Vector2 back)
        {
            if (Mathf.Abs(fwd.y) < .5f && !g.world.HitsAt(back.x, back.y, 3)) return back;
            float s = placed && pos.x > me.x ? 1 : -1;
            foreach (var k in new[] { s, -s }) { var p = me + new Vector2(19 * k, 2); if (!g.world.HitsAt(p.x, p.y, 3)) return p; }
            return back;
        }

        // điểm nằm trên vệt, cách người/xe d (tính theo đường đã đi)
        static Vector2 Behind(Vector2 me, float d)
        {
            var a = me;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                float l = (a - trail[i]).magnitude;
                if (l >= d) return Vector2.Lerp(a, trail[i], d / l);
                d -= l; a = trail[i];
            }
            return a;
        }

        // chỗ móc dây trên vòng cổ, tính từ chân mèo (khớp với neck/CHEST/RUMP/SITB trong art/src/make_cats_v20.py); dx = người đứng lệch bên nào
        static Vector2 Ring(float dx)
        {
            if (row == Cats.SIDE)
            {
                bool ahead = flip ? dx > 0 : dx < 0; // người ở phía trước thì móc dưới cằm, ở phía sau thì móc trên gáy
                int x = ahead ? -7 : -1;
                return new Vector2(flip ? -x - 1 : x, ahead ? -9 : -11);
            }
            if (row == Cats.DOWN) return new Vector2(0, -8);
            if (row == Cats.UP) return new Vector2(-1, -12);
            return new Vector2(dx < 0 ? -6 : 1, -11); // ngồi, liếm lông: mép vòng cổ phía người đứng
        }

        // dây từ yên sau (hoặc tay người) tới vòng cổ mèo, chùng xuống khi gần, căng khi xa
        static void Rope(Player P, Vector2 me, Vector2 fwd)
        {
            var from = P.boat || P.onFoot ? me + new Vector2(0, -11) : me - fwd * 11 + new Vector2(0, -9);
            var to = pos + Ring(from.x - pos.x);
            if (P.Crashing) { foreach (var d in rope) d.enabled = false; return; }
            float len = (to - from).magnitude, sag = Mathf.Clamp((38 - len) * .35f, 1, 9);
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y)) + sag), 2, DOTS);
            float ground = Mathf.Max(me.y, pos.y);
            for (int i = 0; i < DOTS; i++)
            {
                var d = rope[i];
                if (i >= n) { d.enabled = false; continue; }
                float u = i / (float)(n - 1);
                var p = Vector2.Lerp(from, to, u); p.y = Mathf.Min(p.y + 4 * sag * u * (1 - u), ground);
                d.enabled = true;
                d.transform.localPosition = Art.W(Mathf.Round(p.x), Mathf.Round(p.y));
                d.sortingOrder = Art.Sort(Mathf.Lerp(me.y, pos.y, u)) + (row == Cats.UP ? -1 : 1); // mèo quay lưng thì dây nằm trước mặt nó
            }
        }
    }
}
