// Bản 2.1.1, chỉ bản giờ thật: sang nhà hàng xóm chơi. Gõ cửa, chọn "Vô nhà chơi" (từ 2 tim) là đi lại được trong nhà người ta:
//   xem đồ, ngồi ghế, nghe chủ nhà nói chuyện, thấy tranh mình tặng treo trên tường, mỗi nhà một việc nhỏ làm chung. Không tiền thưởng, không hối, muốn về thì về.
// Phòng dựng từ LimeZu bằng art/src/make_nha_v22.py -> props/nha/nha.json (đồ đứng ở đâu), do.png (đồ vật), <mã nhà>.png (tường, sàn). Lời thoại ở NhaLoi.cs.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class NhaScene : IMinigame, ITalkScene
    {
        class Obj { public string id, when; public int sx, sy, w, h, f, deep, wide; public float x, y, so; }
        class Spot { public Vector2 at; public int dir; public bool sit; }
        class Map { public int w, h, x0, x1, wb, fb, c0, c1; public readonly List<Obj> obj = new List<Obj>(); public readonly List<(string id, RectInt r)> wall = new List<(string, RectInt)>(); public readonly Dictionary<string, Spot> spot = new Dictionary<string, Spot>(); public Vector2Int pic; }
        class Thing { public string id; public RectInt r; public Vector2 stand; public Func<string> verb; public Action act; public bool wall; public float uu; }
        readonly Dictionary<string, float> vua = new Dictionary<string, float>(); // món nào vừa xem lúc nào: mấy món nằm sát nhau (tranh trên chuồng gà, hai tấm hình trên bàn thờ) thì lần bấm sau nhường món chưa xem

        const int S = 2; const float SPEED = 60, NG = 5.5f; // NG: người ngồi vẽ đè lên cái ghế dưới chân
        static Dictionary<string, Map> maps;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { maps = null; bubS = null; bubL = null; }

        static void Load()
        {
            if (maps != null) return; maps = new Dictionary<string, Map>();
            string t = Art.Text("Art/props/nha/nha"); if (t == null) return;
            foreach (var kv in MiniJson.Parse(t) as Dictionary<string, object> ?? new Dictionary<string, object>())
            {
                var d = kv.Value; int N(string k) => (int)MiniJson.N(d, k); var m = maps[kv.Key] = new Map { w = N("w"), h = N("h"), x0 = N("x0"), x1 = N("x1"), wb = N("wb"), fb = N("fb") };
                float F(object o) => Convert.ToSingle(o); int I(object o) => Convert.ToInt32(o);
                var cua = MiniJson.L(d, "cua"); m.c0 = I(cua[0]); m.c1 = I(cua[1]);
                foreach (var o in MiniJson.L(d, "do")) { var l = (List<object>)o; m.obj.Add(new Obj { id = (string)l[0], sx = I(l[1]), sy = I(l[2]), w = I(l[3]), h = I(l[4]), f = I(l[5]), x = F(l[6]), y = F(l[7]), deep = I(l[8]), wide = I(l[9]), so = F(l[10]), when = (string)l[11] }); }
                foreach (var o in MiniJson.L(d, "treo")) { var l = (List<object>)o; m.wall.Add(((string)l[0], new RectInt(I(l[1]), I(l[2]), I(l[3]), I(l[4])))); }
                foreach (var c in (Dictionary<string, object>)((Dictionary<string, object>)d)["cho"])
                {
                    var l = (List<object>)c.Value; if (c.Key == "tranh") { m.pic = new Vector2Int(I(l[0]), I(l[1])); continue; }
                    string h = (string)l[2]; m.spot[c.Key] = new Spot { at = new Vector2(F(l[0]), F(l[1])), dir = h == "len" ? TopView.UP : h == "xuong" ? TopView.DOWN : h == "trai" ? TopView.LEFT : TopView.RIGHT, sit = I(l[3]) == 1 };
                }
            }
        }
        public static bool Has(string key) { Load(); return maps.ContainsKey(key); }

        readonly Game g; readonly Loi l; readonly Map m; readonly string key; readonly Img bg; readonly List<int> glass = new List<int>(); readonly int OX, OY;
        readonly List<Thing> things = new List<Thing>(); readonly Dictionary<Obj, Img[]> imgs = new Dictionary<Obj, Img[]>();
        float x, y, animT, t; int dir = TopView.UP, frames, grass;
        Vector2? goal; List<Vector2> way; int wayI; Thing pending;       // chạm để đi
        Spot seat; Vector2 back;                                          // đang ngồi ghế
        // chủ nhà
        string spot; Vector2 h; int hdir; bool hsit; List<Vector2> hway; int hwayI; float hanim, chatT = 5; Thing host;
        class Other { public string id, kind; public Spot s; }
        readonly List<Other> others = new List<Other>();                  // người khác trong nhà (mẹ Bé Na, khách quán chay...)
        string say; float sayT; Vector2? sayAt; string noteHead, note; float noteT;
        public INhaViec viec;                                             // việc nhỏ đang làm (xỏ kim, trốn tìm...)

        NhaScene(Game g, string key)
        {
            this.g = g; this.key = key; Load(); m = CoBinh(maps[key]); l = Loi.Of(key); var src = Art.Img("props/nha/" + key); bg = new Img(src.w, src.h); Array.Copy(src.px, bg.px, src.px.Length);
            for (int i = 0; i < bg.px.Length; i++) if (bg.px[i].r == Pal.Night.r && bg.px[i].g == Pal.Night.g && bg.px[i].b == Pal.Night.b) glass.Add(i);
            OX = (Ui.SW - m.w * S) / 2; OY = (Ui.SH - m.h * S) / 2 + 4; x = (m.c0 + m.c1) / 2f; y = m.fb - 6;
            spot = l.Where(g); var s = m.spot[spot]; h = s.at; hdir = s.dir; hsit = s.sit; Build();
            bool first = Life.N("nha:" + key) == 0; Life.Add("nha:" + key); if (!Life.Today("nhad:" + key)) { Life.Mark("nhad:" + key); var f = Array.Find(Friends.All, z => z.key == key); if (f != null) Friends.Add(g, f, 2, true); else if (l.gift != null) Life.Add("gp:" + l.gift); }
            l.Enter(this); Tell(first ? l.first : l.Hello(g), 6);
        }

        // bình bông mình cắm tặng (LamDo.cs) thì bày thêm vô nhà
        static readonly Dictionary<string, Vector2> choBinh = new Dictionary<string, Vector2> { ["ba_tu"] = new Vector2(58, 63), ["be_na"] = new Vector2(88, 58), ["lan_nguoi_yeu"] = new Vector2(236, 60), ["chu_nam_ga"] = new Vector2(44, 60), ["chi_mai_chung_cu"] = new Vector2(86, 58) };
        Map CoBinh(Map a)
        {
            var q = Lam.O(key); if (q == null || !choBinh.TryGetValue(key, out var p)) return a;
            var b = new Map { w = a.w, h = a.h, x0 = a.x0, x1 = a.x1, wb = a.wb, fb = a.fb, c0 = a.c0, c1 = a.c1, pic = a.pic }; b.obj.AddRange(a.obj); b.wall.AddRange(a.wall); foreach (var kv in a.spot) b.spot[kv.Key] = kv.Value;
            var o = new Obj { id = "binh-bong", w = q.Im.w, h = q.Im.h, f = 1, x = p.x, y = p.y, deep = 6, wide = 16 }; b.obj.Add(o); imgs[o] = new[] { q.Im }; return b;
        }

        public static void Open(Game g, string key)
        {
            if (!Has(key)) return;
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, giao xong rồi ghé chơi")); return; }
            Sfx.Play("select"); g.ui.minigame = new NhaScene(g, key);
        }
        void Leave() { g.ui.minigame = null; Sfx.Play("click", .5f); viec = null; if (!Life.Today("nhab:" + key)) { Life.Mark("nhab:" + key); g.ui.Toast(l.who + ": " + l.leave); } }

        // ---------- đồ, chỗ ngồi, chủ nhà ----------
        bool On(Obj o) => string.IsNullOrEmpty(o.when) || l.Show(g, o.when);
        void Build()
        {
            things.Clear(); others.Clear();
            foreach (var (id, r) in m.wall) if (l.Look(g, id) != null) Add(id, r, Truoc(r), true);
            if (Pic() != null && m.pic != Vector2Int.zero) { var im = Pic(); var r = new RectInt(m.pic.x - im.w / 2, m.pic.y - im.h, im.w, im.h); Add("tranh", r, Truoc(r), true); }
            foreach (var o in m.obj) if (On(o) && (l.Look(g, o.id) != null || l.Act(g, o.id) != null)) { var r = new RectInt((int)(o.x - o.w / 2f), (int)o.y - o.h, o.w, o.h); if (o.so < -900) Add(o.id, r, Truoc(r), true); else Add(o.id, r, Vector2.zero, false, o); } // so -999: treo tường
            foreach (var kv in m.spot) if (kv.Key.StartsWith("ngoi")) { var s = kv.Value; things.Add(new Thing { id = kv.Key, r = new RectInt((int)s.at.x - 8, (int)s.at.y - 16, 16, 18), stand = Side(s.at + new Vector2(0, 4), 12, 10), verb = () => Lang.T("Ngồi"), act = () => Sit(s) }); }
            foreach (var (id, kind) in l.Others(g)) { var o = new Other { id = id, kind = kind, s = m.spot[id] }; others.Add(o); var a = o.s.at; things.Add(new Thing { id = id, r = new RectInt((int)a.x - 8, (int)a.y - 26, 16, 28), stand = Side(a, 15, 11), verb = () => Lang.T("Nói chuyện"), act = () => { var ls = l.Look(g, id); Tell(ls[(Life.Add("nhax:" + key + ":" + id) - 1) % ls.Length]); sayAt = a; Sfx.Play("select", .6f); } }); }
            host = new Thing { id = "host", verb = () => Lang.T("Nói chuyện"), act = Talk }; things.Add(host); Place();
        }
        void Add(string id, RectInt r, Vector2 stand, bool wall, Obj o = null)
        {
            if (o != null) stand = Side(new Vector2(o.x, o.y), o.wide / 2f + 7, Mathf.Max(8, o.deep + 5));
            things.Add(new Thing { id = id, r = r, stand = stand, wall = wall, uu = wall ? stand.y > Lui(r) + .5f ? 4 : 0 : o != null && o.deep == 0 && o.so > 0 ? 3 : 0, verb = () => l.Verb(g, id), act = () => Use(id) });
        }
        // đứng coi đồ treo tường: lùi ra cho cái nón khỏi che hình; có bàn tủ chắn thì đứng trước nó, không chui vô kẹt sau lưng đồ
        int Lui(RectInt r) => Mathf.Clamp(r.yMax + 27, m.wb + 9, m.wb + 24);
        Vector2 Truoc(RectInt r) { float cx = r.x + r.width / 2f; int y0 = Lui(r); for (int y = y0; y < m.wb + 64; y++) if (Free(cx, y) && !Ket(cx, y) && Path(new Vector2((m.c0 + m.c1) / 2f, m.fb - 6), new Vector2(cx, y)) != null) return new Vector2(cx, y == y0 ? y : y + 1); return new Vector2(cx, m.wb + 9); }
        bool Ket(float cx, float y) { foreach (var o in m.obj) if (o.deep > 0 && o.w > 15 && o.y > y && y - (o.y - o.h) > 6 && Mathf.Abs(cx - o.x) < o.wide / 2f && On(o)) return true; return false; }
        // đứng cạnh món đồ: phía trước, hai bên, rồi mới phía sau
        Vector2 Side(Vector2 p, float dx, float dy)
        {
            Vector2? tam = null; foreach (var q in new[] { new Vector2(p.x, p.y + 6), new Vector2(p.x + dx, p.y), new Vector2(p.x - dx, p.y), new Vector2(p.x, p.y - dy), new Vector2(p.x + dx, p.y - 6), new Vector2(p.x - dx, p.y - 6) }) if (Free(q.x, q.y)) { if (Khuat(q) == null) return q; tam ??= q; }
            return tam ?? p + new Vector2(0, 6);
        }
        /// <summary>đứng ở q thì món nào vẽ đè lên quá nửa người (kể cả lưng ghế, đồ nằm trên bàn)</summary>
        string Khuat(Vector2 q) { foreach (var o in m.obj) if (o.so > -900 && o.w > 13 && On(o) && o.y + o.so > q.y && q.y - (o.y - o.h) > 14 && Mathf.Abs(q.x - o.x) < o.w / 2f - 1) return o.id; return null; }
        void Place() { host.r = new RectInt((int)h.x - 8, (int)h.y - 26, 16, 28); host.stand = Side(h, 15, 11); }

        Img Pic() { if (l.gift == null) return null; var gv = Gallery.given.FindLast(z => z.who == l.gift); return gv == null ? null : framed ?? (framed = Gallery.Framed(gv.pic)); }
        Img framed;

        void Use(string id)
        {
            if (viec != null && viec.VerbFor(id) != null) { viec.Use(this, id); return; } vua[id] = t;
            var a = l.Act(g, id); if (a != null) { a(this); return; }
            var ls = id == "tranh" ? l.pic : l.Look(g, id); if (ls == null || ls.Length == 0) return;
            int n = Life.Add("nhax:" + key + ":" + id) - 1; Note(l.Name(id), ls[n % ls.Length]); Sfx.Play("click", .6f);
        }
        void Sit(Spot s) { back = new Vector2(x, y); seat = s; x = s.at.x; y = s.at.y; dir = s.dir; goal = null; way = null; pending = null; Sfx.Play("drum", .3f, 1.5f); chatT = Mathf.Min(chatT, 2.5f); }
        void Stand() { if (seat == null) return; seat = null; x = back.x; y = back.y; }

        /// <summary>chủ nhà nói (bong bóng trắng); dòng ngắm đồ (bảng gỗ)</summary>
        public void Tell(string s, float sec = 0) { if (string.IsNullOrEmpty(s)) return; say = s; sayAt = null; sayT = sec > 0 ? sec : Mathf.Clamp(2.6f + s.Length * .055f, 3.5f, 8); chatT = sayT + Random.Range(5f, 9f); }
        public void Note(string head, string s, float sec = 0) { noteHead = head; note = s; noteT = sec > 0 ? sec : Mathf.Clamp(3 + s.Length * .05f, 4, 8); }
        /// <summary>đồ trong nhà vừa đổi (tấm lưới lành thêm): xếp lại danh sách món bấm được</summary>
        public void Dung() => Build();
        /// <summary>món đồ này nằm ở x mấy</summary>
        public float Where(string id) { var th = things.Find(z => z.id == id); return th == null ? 0 : th.r.x + th.r.width / 2f; }
        /// <summary>khung hình của món đồ, tính theo điểm trong phòng</summary>
        public RectInt O(string id) { var th = things.Find(z => z.id == id); return th == null ? default : th.r; }
        /// <summary>con vật đi lòng vòng trong nhà (NhaLoi.cs lo đi đứng): mỗi khung báo đang ở đâu để bấm được</summary>
        public void Dong(string id, Vector2 p, int w, int hh, int them = 0, string dung = null) { var th = things.Find(z => z.id == id); if (th == null) { Add(id, default, p, false); th = things[things.Count - 1]; th.uu = 1.5f; } th.r = new RectInt((int)p.x - w / 2, (int)p.y - hh, w, hh + them); th.stand = dung != null ? Cho(dung) : Side(p, 15, 10); }
        /// <summary>đang đi tới món nào (chạm để đi)</summary>
        public string Toi => pending?.id; public int Dir => dir;
        public bool Di(Vector2 p) => Free(p.x, p.y); public List<Vector2> Duong(Vector2 a, Vector2 b) => Path(a, b); public Vector2 Cho(string id) => m.spot.TryGetValue(id, out var s) ? s.at : h; public RectInt San => new RectInt(m.x0, m.wb, m.x1 - m.x0, m.fb - m.wb);
        public Game G => g; public string House => key; public Vector2 Me => new Vector2(x, y); public Vector2 Host => h; public string At => spot; public float T => t; public bool HostYen => hway == null && spot != "?";

        void Talk()
        {
            if (viec != null) return; Face();
            var ch = l.Jobs(g, this); if (ch.Count == 0) { Tell(l.Chat(g, this)); Sfx.Play("select", .6f); return; }
            ch.Add((Lang.T("Nói chuyện chút"), () => Tell(l.Chat(g, this)))); ch.Add((l.Bye, null));
            string line = l.Chat(g, this); say = null; Life.Ask(g, l.title, l.face, new[] { (l.who, line) }, ch.ToArray());
        }
        void Face() { if (hsit || hway != null) return; hdir = TopView.Dir(x - h.x, y - h.y); }

        // ---------- đi lại ----------
        bool Free(float px, float py)
        {
            bool door = px > m.c0 + 3 && px < m.c1 - 3; if (px < m.x0 + 6 || px > m.x1 - 6 || py < m.wb + 5) return false;
            if (py > m.fb - 1 && !(door && py < m.fb + 8)) return false;
            foreach (var o in m.obj) if (o.deep > 0 && Mathf.Abs(px - o.x) < o.wide / 2f + 4 && py > o.y - o.deep - 1 && py < o.y + 3 && On(o) || Che(o, px, py) && On(o)) return false;
            return true;
        }
        /// <summary>đứng đây thì món này che mất quá nửa người</summary>
        static bool Che(Obj o, float px, float py) => o.deep > 0 && o.so > -900 && o.h > 16 && o.w > 13 && py < o.y && py > o.y - o.h + 14 && Mathf.Abs(px - o.x) < o.w / 2f - 1;
        bool Blocked(float px, float py) { if (!Free(px, py) || hway == null && !Hid && Bump(px, py, h)) return true; foreach (var o in others) if (Bump(px, py, o.s.at)) return true; return false; }
        bool Bump(float px, float py, Vector2 p) => Mathf.Abs(px - p.x) < 9 && Mathf.Abs(py - p.y) < 6 && !(Mathf.Abs(x - p.x) < 9 && Mathf.Abs(y - p.y) < 6); // đang dính nhau thì cho bước ra
        bool Hid => viec != null && viec.HideHost;
        List<Vector2> Path(Vector2 a, Vector2 b) { var p = RoomWalk.Path(a * S, b * S, (px, py) => Free(px / S, py / S), true); if (p == null) return null; for (int i = 0; i < p.Count; i++) p[i] /= S; return p; }

        void Move(float dt)
        {
            var v = new Vector2((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0));
            if (v.sqrMagnitude > 0) { if (seat != null) Stand(); way = null; pending = null; }
            else if (way != null)
            {
                var d = way[wayI] - new Vector2(x, y); if (d.magnitude < 1.6f) { if (++wayI >= way.Count) { way = null; animT = 0; var p = pending; pending = null; if (p != null) { dir = TopView.Dir(p.r.x + p.r.width / 2f - x, p.r.yMax - (p.wall ? 40 : 4) - y); p.act(); } return; } d = way[wayI] - new Vector2(x, y); }
                v = d;
            }
            if (v.sqrMagnitude == 0) { animT = 0; return; }
            if (seat != null) return;
            v = v.normalized * SPEED * dt; dir = TopView.Dir(v.x, v.y); float ox = x, oy = y;
            if (!Blocked(x + v.x, y)) x += v.x; if (!Blocked(x, y + v.y)) y += v.y; animT += dt;
            if (way != null && Mathf.Abs(ox - x) + Mathf.Abs(oy - y) < .01f) { way = null; pending = null; animT = 0; }
            if (y > m.fb + 5) Leave();
        }

        void Tap()
        {
            if (!Inp.Click) return; var p = new Vector2((Inp.Mouse2.x - OX) / (float)S, (Inp.Mouse2.y - OY) / (float)S); if (p.x < 0 || p.y < 0 || p.x > m.w || p.y > m.h + 6) return;
            if (seat != null) { Stand(); return; }
            Thing best = null; float bd = 1e9f; foreach (var th in things) { if (!Can(th)) continue; var r = th.r; if (p.x < r.x - 3 || p.x > r.xMax + 3 || p.y < r.y - 3 || p.y > r.yMax + 4) continue; float d = Mathf.Abs(p.x - r.x - r.width / 2f) + Mathf.Abs(p.y - r.yMax) * .4f + (th.id == "host" ? -6 : 0); if (d < bd) { bd = d; best = th; } }
            var to = best != null ? best.stand : new Vector2(Mathf.Clamp(p.x, m.x0 + 7, m.x1 - 7), Mathf.Clamp(p.y, m.wb + 6, m.fb + (p.x > m.c0 && p.x < m.c1 ? 7 : -2)));
            if (best != null && Vector2.Distance(to, Me) < 5) { best.act(); return; }
            way = Path(Me, to); wayI = 0; pending = way == null ? null : best; if (way != null && way.Count == 0) way = null;
        }

        // đang trốn tìm thì chỉ mấy chỗ kiếm được mới bấm được
        bool Can(Thing th) => viec == null || viec.VerbFor(th.id) != null;
        string VerbOf(Thing th) => th == null ? null : viec != null ? viec.VerbFor(th.id) : th.verb();
        Thing Near()
        {
            if (seat != null) return Can(host) && Vector2.Distance(Me, h) < 70 ? host : null; Thing best = null; float bd = 1e9f;
            foreach (var th in things)
            {
                if (!Can(th)) continue;
                float cx = Mathf.Clamp(x, th.r.x + 2, th.r.xMax - 2), cy = th.wall ? Mathf.Max(m.wb + 3, th.stand.y - 6) : Mathf.Clamp(y, th.r.yMax - 6, th.r.yMax + 2), d = Vector2.Distance(Me, new Vector2(cx, cy)) - (th.id == "host" ? 2 : th.uu);
                if (d >= 15) continue; if (vua.TryGetValue(th.id, out float v0) && t - v0 < 20) d += 7 + (20 - t + v0) * .3f; if (d < bd) { bd = d; best = th; }
            }
            return best;
        }
        public string PadVerb => viec?.Verb ?? VerbOf(Near());
        public bool Seated => seat != null;

        void HostTick(float dt)
        {
            if (viec != null && (viec.HideHost || viec.Lock)) return; string want = l.Where(g);
            if (want != spot && hway == null && sayT <= 0) { spot = want; hway = Path(h, m.spot[want].at); if (hway == null && m.spot[want].sit) hway = Path(h, Side(m.spot[want].at, 12, 9)); hwayI = 0; hsit = false; if (hway == null) Arrive(); }
            if (hway != null)
            {
                var d = hway[Mathf.Min(hwayI, hway.Count - 1)] - h; hanim += dt; if (d.magnitude < 1.4f && ++hwayI >= hway.Count) { Arrive(); return; }
                h += d.normalized * Mathf.Min(34 * dt, d.magnitude); if (d.magnitude > .5f) hdir = TopView.Dir(d.x, d.y);
            }
            Place();
        }
        void Arrive() { hway = null; hanim = 0; if (m.spot.TryGetValue(spot, out var s)) { h = s.at; hdir = s.dir; hsit = s.sit; } Place(); }
        /// <summary>chủ nhà hiện ra ngay cạnh một món đồ (trốn tìm), quay mặt về phía mình; xong chuyện thì tự đi về chỗ cũ</summary>
        public void HostPop(string id)
        {
            var th = things.Find(z => z.id == id); var c = th != null ? new Vector2(th.r.x + th.r.width / 2f, th.r.yMax) : Me; Vector2 best = h; float bd = 1e9f;
            for (int a = 0; a < 16; a++) for (int d = 12; d <= 30; d += 6) { var q = c + new Vector2(Mathf.Cos(a * Mathf.PI / 8), Mathf.Sin(a * Mathf.PI / 8) * .7f) * d; if (!Free(q.x, q.y) || Vector2.Distance(q, Me) < 15) continue; float k = Vector2.Distance(q, c) + Mathf.Abs(Vector2.Distance(q, Me) - 20) * .5f + (q.y < c.y + 1 ? 30 : 0); if (k < bd) { bd = k; best = q; } }
            h = best; hdir = TopView.Dir(x - h.x, y - h.y); hsit = false; hway = null; spot = "?"; Place();
        }

        // ---------- mỗi khung ----------
        public void Key(int n) { if (g.ui.modal != null || frames < 2) return; if (n == -1 || n == -2) Press(); }
        void Press() { if (viec != null && (viec.Press(this) || viec.Lock)) return; var th = Near(); if (th != null) { if (th.id != "host") dir = TopView.Dir(th.r.x + th.r.width / 2f - x, th.r.yMax - (th.wall ? 40 : 4) - y); th.act(); } else if (seat != null) Stand(); }

        public void Draw(Ui u, float dt)
        {
            frames++; bool live = u.modal == null; t += dt; if (sayT > 0) sayT -= dt; if (noteT > 0) noteT -= dt;
            if (live)
            {
                HostTick(dt); l.Tick(this, dt);
                if (viec == null || !viec.Lock) { Move(dt); if (u.minigame != this) return; if (frames > 2) Tap(); }
                if (frames > 2 && Inp.Down(K.E)) Press();
                if (frames > 2 && Inp.Down(K.Esc)) { if (viec != null) { if (!(viec is TrangGiay tg && tg.Reading)) Note(l.title, Lang.T("Thôi, để bữa khác."), 2.5f); viec = null; } else { Leave(); return; } }
                if (viec != null && !viec.Tick(this, dt)) viec = null;
                if (viec == null && hway == null && (chatT -= dt) <= 0) { if (Vector2.Distance(Me, h) < (seat != null ? 95 : 60)) Tell(l.Chat(g, this)); else chatT = 4; }
            }
            Paint(u, live);
        }

        Img[] Fr(Obj o)
        {
            if (imgs.TryGetValue(o, out var a)) return a; var sh = Art.Img("props/nha/do"); a = new Img[o.f]; for (int i = 0; i < o.f; i++) a[i] = sh.Sub(o.sx + i * o.w, o.sy, o.w, o.h); return imgs[o] = a;
        }
        public int SX(float v) => OX + Mathf.RoundToInt(v * S); public int SY(float v) => OY + Mathf.RoundToInt(v * S);

        void Paint(Ui u, bool live)
        {
            var c = u.c; if (viec is NgamPho) { viec.Over(this, u); return; } float hr = g.Hour % 24; Color32 sky = hr < 5.5f || hr >= 19 ? Pal.Night : hr < 7 || hr >= 17.5f ? Pal.OrangeLight : g.weather.Raining ? new Color32(0x8a, 0xa4, 0xb8, 255) : Pal.Glass;
            c.Fill(0, 0, Ui.SW, Ui.SH, new Color32(31, 26, 36, 255)); foreach (int i in glass) bg.px[i] = sky; l.Window(g, bg, glass, t);
            TopView.Blit(c, bg, OX + m.w, OY + m.h * S, S); var pic = Pic(); if (pic != null && m.pic != Vector2Int.zero) TopView.Blit(c, pic, SX(m.pic.x), SY(m.pic.y), S);
            var ls = new List<(float y, Action draw)>();
            foreach (var o in m.obj) { if (!On(o)) continue; var q = o; var fr = Fr(o); int dx = viec?.Shake(o.id) ?? 0; ls.Add((o.so < -900 ? -1 : o.y + o.so, () => TopView.Blit(c, fr[fr.Length > 1 ? (int)(t * 5) % fr.Length : 0], SX(q.x) + dx, SY(q.y), S))); }
            foreach (var o in others) { var q = o.s; string kd = o.kind; ls.Add((q.sit ? q.at.y + NG : q.at.y, () => { int od = sayT > 0 && sayAt == q.at && !q.sit ? TopView.Dir(x - q.at.x, y - q.at.y) : q.dir; if (q.sit) TopView.Sit(c, kd, od, SX(q.at.x), SY(q.at.y)); else TopView.Person(c, kd, od, 1, SX(q.at.x), SY(q.at.y)); })); }
            int f = animT > 0 ? (int)(animT * 8) % 4 : 1;
            ls.Add((seat != null ? y + NG : y, () => { if (seat != null) TopView.Sit(c, "shipper", dir, SX(x), SY(y)); else TopView.Person(c, "shipper", dir, f, SX(x), SY(y)); }));
            if (!Hid) ls.Add((hsit && hway == null ? h.y + NG : h.y, () => { if (hsit && hway == null) TopView.Sit(c, l.kind, hdir, SX(h.x), SY(h.y)); else TopView.Person(c, l.kind, hdir, hway != null ? (int)(hanim * 7) % 4 : 1, SX(h.x), SY(h.y)); }));
            l.Extra(this, ls, c); viec?.Layers(this, ls, c); ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var e in ls) e.draw();
            float dark = g.Dark() * .22f; if (dark > .01f) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, (byte)(dark * 255)));
            if (live) c.TextOutlined(u.F12, l.title, Ui.SW / 2, 6, Pal.White, 1);
            if (live && !Pad.On) c.TextOutlined(u.F10, Lang.T("Esc: về"), Ui.SW - 12, 8, Pal.ConcreteLight, 2);
            var near = live && (viec == null || !viec.Lock) && (seat == null || !Pad.On) ? Near() : null;
            if (near != null && !(sayT > 0 && (near == host || sayAt != null))) { int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4)) * -3), cx = SX(near.r.x + near.r.width / 2f), ty = Mathf.Max(38, SY(near.r.y) - 14); Ui.Arrow(c, cx, ty + ab, false); c.TextOutlined(u.F10, VerbOf(near), cx, ty + ab - 14, Pal.White, 1); }
            if (seat != null && live && viec == null && sayT <= 0 && noteT <= 0) c.TextOutlined(u.F10, Pad.On ? Lang.T("Chạm hoặc bước đi để đứng dậy") : Lang.T("Bước đi để đứng dậy"), Ui.SW / 2, Ui.SH - 16, Pal.WallYLight, 1);
            viec?.Over(this, u);
            if (sayT > 0 && say != null && live && !Hid) { var sp = sayAt ?? h; int bx = SX(sp.x), by = SY(sp.y) - (hsit && sayAt == null ? 60 : 56), lo = SX(m.x0 - 6), hi = SX(m.x1 + 6); if (viec is TrangGiay gi && !gi.Reading) gi.Ne(ref by, ref lo, ref hi); Bub(u, c, say, bx, by, lo, hi); }
            if (noteT > 0 && note != null && live && (viec == null || !viec.Lock)) Board(u, c, noteHead, note);
        }

        static string bubS; static List<string> bubL;
        /// <summary>bong bóng thoại trên đầu người nói, xuống dòng khi dài, không lọt ra ngoài màn hình</summary>
        public static void Bub(Ui u, Canvas32 c, string s, int x, int y, int lo = 6, int hi = Ui.SW - 6)
        {
            if (s != bubS) { bubS = s; bubL = u.F10.Wrap(s, 190); for (int k = 180; k >= 110; k -= 10) { var n = u.F10.Wrap(s, k); if (n.Count > bubL.Count) break; bubL = n; } } // chia dòng cho đều, khỏi rớt một chữ xuống dòng cuối
            var ls = bubL; int w = 0; foreach (var q in ls) w = Mathf.Max(w, u.F10.Width(q)); w += 12; int hh = ls.Count * 13 + 4, bx = Mathf.Clamp(x - w / 2, lo, hi - w), by = Mathf.Max(24, y - hh - 6);
            c.Fill(bx + 1, by, w - 2, hh, Pal.Outline); c.Fill(bx, by + 1, w, hh - 2, Pal.Outline); c.Fill(bx + 1, by + 1, w - 2, hh - 2, Pal.White); int tx = Mathf.Clamp(x, bx + 6, bx + w - 7);
            c.Fill(tx - 2, by + hh - 1, 5, 2, Pal.Outline); c.Fill(tx - 1, by + hh - 1, 3, 1, Pal.White); c.Fill(tx - 1, by + hh + 1, 3, 1, Pal.Outline);
            for (int i = 0; i < ls.Count; i++) c.Text(u.F10, ls[i], bx + w / 2 + 1, by + 1 + i * 13, Pal.Outline, 1);
        }
        public static void Board(Ui u, Canvas32 c, string head, string s)
        {
            const int W0 = 388; var ls = u.F10.Wrap(s, W0 - 24); int n = Mathf.Min(3, ls.Count), hh = 22 + n * 13, x0 = (Ui.SW - W0) / 2, y0 = Ui.SH - 6 - hh; GridShop.Wood(c, x0, y0, W0, hh);
            c.TextOutlined(u.F10, u.Fit(u.F10, head, W0 - 24), x0 + 12, y0 + 5, Pal.WallYLight, 0); for (int i = 0; i < n; i++) c.TextOutlined(u.F10, ls[i], x0 + 12, y0 + 18 + i * 13, Pal.White, 0);
        }

        // ---------- tự thử ----------
        public void TestLeave() => Leave();
        /// <summary>đang ngồi ghế mà nhận làm việc phụ: vẽ thử mấy khung, bấm thử, trả về chỗ bị lỗi</summary>
        public string TestNgoiLam(Ui u)
        {
            string s = "";
            foreach (var kv in m.spot)
            {
                if (!kv.Key.StartsWith("ngoi")) continue; int n = l.Jobs(g, this).Count;
                for (int i = 0; i < n; i++)
                {
                    viec = null; seat = null; x = (m.c0 + m.c1) / 2f; y = m.fb - 6; Sit(kv.Value); sayT = noteT = 0; frames = 5; var j = l.Jobs(g, this); if (i < j.Count) j[i].Item2(); g.ui.modal = null;
                    try { for (int k = 0; k < 4; k++) { sayT = 0; Draw(u, .02f); } Press(); g.ui.modal = null; Draw(u, .02f); } catch (Exception e) { s += kv.Key + ":" + i + " " + e.GetType().Name + "; "; }
                    if (g.ui.minigame != this) g.ui.minigame = this;
                }
            }
            viec = null; Stand(); return s;
        }
        public static NhaScene Test(Game g, string key) { Open(g, key); return g.ui.minigame as NhaScene; }
        public void TestAt(float a, float b) { x = a; y = b; } public void TestSit(string s) => Sit(m.spot[s]); public void TestSay(string s) => Tell(s, 99); public void TestUse(string id) => Use(id); public void TestQuiet() { sayT = 0; chatT = 99; } public void TestTick(float dt) { t += dt; if (sayT > 0) sayT -= dt; HostTick(dt); }
        /// <summary>chỗ nào không đi tới được, chỗ ngồi hay chỗ chủ nhà đứng bị kẹt</summary>
        public string TestWay() { string s = ""; var a = new Vector2((m.c0 + m.c1) / 2f, m.fb - 6); foreach (var th in things) if (Path(a, th.stand) == null) s += th.id + " "; foreach (var kv in m.spot) if (!kv.Value.sit && !kv.Key.StartsWith("ga-") && !Free(kv.Value.at.x, kv.Value.at.y)) s += "cho:" + kv.Key + " "; return s; }
        /// <summary>đứng xem món nào mà bị món khác che quá nửa người</summary>
        public string TestChe() { string s = ""; foreach (var th in things) { var o = Khuat(th.stand); if (o != null) s += th.id + "<" + o + " "; } return s; }
        public bool TestSitStand() { foreach (var kv in m.spot) { if (!kv.Key.StartsWith("ngoi")) continue; x = (m.c0 + m.c1) / 2f; y = m.fb - 6; Sit(kv.Value); if (seat == null) return false; Stand(); if (seat != null || !Free(x, y)) return false; } return true; }
        /// <summary>chụp hình: đứng sẵn chỗ nào, đang làm gì</summary>
        public void TestShot(string k)
        {
            string s0 = null; foreach (var kv in m.spot) if (kv.Key.StartsWith("ngoi") && s0 == null) s0 = kv.Key; x = h.x; y = Mathf.Min(m.fb - 8, h.y + 22); foreach (var q in new[] { new Vector2(26, 16), new Vector2(-26, 16), new Vector2(26, 6), new Vector2(-26, 6), new Vector2(0, 24) }) { var z = h + q; if (Free(z.x, z.y) && z.y < m.fb - 7) { x = z.x; y = z.y; break; } } dir = x > h.x ? TopView.LEFT : TopView.RIGHT;
            if (k == "ngoi") { TestSit(s0); Tell(l.Chat(g, this), 99); } else if (k == "noi") { TestQuiet(); Talk(); } else if (k == "viec") { TestQuiet(); var j = l.Jobs(g, this); if (j.Count > 0) j[0].Item2(); if (key == "tu_rau") TestSit("ngoi2"); if (viec is RaiThoc r) { x = 104; y = 116; dir = TopView.RIGHT; r.Press(this); x = 140; y = 122; r.Press(this); } } else if (k == "viec2") { TestQuiet(); var j = l.Jobs(g, this); if (j.Count > 0) j[j.Count - 1].Item2(); }
            else if (k == "tim" || k == "ra") { TestQuiet(); l.Jobs(g, this)[0].Item2(); var tt = viec as TronTim; if (tt != null) { tt.TestSkip(); tt.Tick(this, .01f); var a = things.Find(z => z.id == (k == "ra" ? tt.TestAt : tt.TestAt == "gau" ? "thung" : "gau")); x = a.stand.x; y = a.stand.y; dir = TopView.Dir(a.r.x + a.r.width / 2f - x, a.r.yMax - 4 - y); tt.Use(this, a.id); noteT = sayT = 99; } }
            else if (k == "pho" || k == "mua") { if (k == "mua") g.weather.rain = 1; TestQuiet(); Use("cua-so"); if (viec is NgamPho np) np.TestT = 3; } // ngó xuống phố nhà chị Mai
            else if (k == "ho") { TestQuiet(); foreach (var o in others) { x = o.s.at.x - 20; y = o.s.at.y + 8; dir = TopView.RIGHT; things.Find(z => z.id == o.id).act(); sayT = 99; break; } } // người khác trong nhà nói chuyện
            else if (k == "xem") { TestQuiet(); foreach (var th in things) if (th.id != "host" && !th.id.StartsWith("ngoi")) { x = th.stand.x; y = th.stand.y; Use(th.id); noteT = 99; break; } } else if (k == "tranh" || k == "sau") { TestQuiet(); var tr = things.Find(z => z.id == "tranh"); if (tr != null) { x = tr.stand.x; y = tr.stand.y; } dir = TopView.UP; Use("tranh"); noteT = 99; }
            else { x = (m.c0 + m.c1) / 2f; y = m.fb - 8; dir = TopView.UP; sayT = 99; }
        }
        public string TestLook(string id) => things.Exists(z => z.id == id) && l.Look(g, id) is string[] a && a.Length > 0 ? a[0] : null;
        public IEnumerable<string> TestIds() { foreach (var th in things) yield return th.id; } public int TestObjs => m.obj.Count;
    }

    /// <summary>việc nhỏ làm chung với chủ nhà</summary>
    public interface INhaViec
    {
        string Verb { get; }                                   // chữ trên nút to của điện thoại; null: theo món đứng gần
        string VerbFor(string id);                             // món này bấm được không, chữ gì; null: không
        void Use(NhaScene s, string id);
        int Shake(string id);                                  // món này đang rung rinh, lệch mấy điểm
        bool Lock { get; }                                     // đang làm thì đứng yên một chỗ
        bool HideHost { get; }                                 // chủ nhà đang trốn
        bool Press(NhaScene s);                                // bấm E; true: đã xử lý
        bool Tick(NhaScene s, float dt);                       // false: xong việc
        void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c);
        void Over(NhaScene s, Ui u);
    }

    /// <summary>trốn tìm: đếm tới mười, rồi kiếm từng chỗ. Chỗ đang trốn lâu lâu rung rinh một cái; kiếm hoài không ra thì tự chạy ra</summary>
    public class TronTim : INhaViec
    {
        readonly string[] spots; readonly string head, start; readonly string[] miss, found; readonly string late; readonly Action<NhaScene, bool> done;
        string at; float t, look, shake; int n, count = -1; bool end;
        public TronTim(string head, string[] spots, string start, string[] miss, string[] found, string late, Action<NhaScene, bool> done) { this.head = head; this.spots = spots; this.start = start; this.miss = miss; this.found = found; this.late = late; this.done = done; int k = Random.Range(0, spots.Length); if (k == Life.N("tron")) k = (k + 1) % spots.Length; Life.Set("tron", k); at = spots[k]; }
        static readonly string[] Dem = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }; const float COUNT = 4.4f; bool Counting => t < COUNT;
        public string Verb => null; public bool Lock => Counting; public bool HideHost => !end && t > .7f; public string VerbFor(string id) => !Counting && Array.IndexOf(spots, id) >= 0 ? Lang.T("Kiếm") : null;
        public string TestAt => at; public void TestSkip() => t = COUNT;
        public bool Press(NhaScene s) => false;
        public int Shake(string id) => id == at && shake > 0 && !Counting ? (int)(Mathf.Sin(shake * 50) * 2.4f) : 0;
        public void Use(NhaScene s, string id)
        {
            if (end) return; if (id == at) { Out(s, found[Random.Range(0, found.Length)], true); return; }
            n++; Sfx.Play("click", .7f); if (n >= 7) { Out(s, late, false); return; } bool left = s.Where(at) < s.Where(id); s.Note(head, n % 2 == 1 ? miss[0] : left ? miss[1] : miss[2], 3.5f);
        }
        void Out(NhaScene s, string line, bool ok) { end = true; s.HostPop(at); s.Note(null, null, .01f); s.Tell(line, 4.5f); Sfx.Play(ok ? "win" : "select", .7f); done(s, ok); }
        public bool Tick(NhaScene s, float dt)
        {
            if (end) return false; bool c0 = Counting; t += dt; if (Counting) { int k = (int)(t / COUNT * 11); if (k != count) { count = k; if (k > 0) Sfx.Play("click", .4f, 1 + k * .03f); } return true; }
            if (c0) { Sfx.Play("select", .6f); s.Note(head, start, 4); look = 5; }
            if (shake > 0) shake -= dt; else if ((look -= dt) <= 0) { look = Random.Range(5f, 8f); shake = .5f; Sfx.Play("drum", .16f, 1.9f); }
            if (t > COUNT + 100) { Out(s, late, false); return false; } return true;
        }
        public void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }
        public void Over(NhaScene s, Ui u) { if (!Counting) return; var c = u.c; c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, (byte)(Mathf.Clamp01(t / .6f) * 235))); if (count > 0) c.TextOutlined(u.F12, string.Join(" ", Dem, 0, Mathf.Min(10, count)), Ui.SW / 2, Ui.SH / 2 - 8, Pal.WallYLight, 1); }
    }

    /// <summary>tờ giấy giữa màn hình: chọn một trong mấy dòng (câu kết thơ, màu bảng hiệu), hoặc chỉ lật coi lại (opts = null)</summary>
    public class TrangGiay : INhaViec
    {
        readonly string head; readonly string[] opts; readonly Color32[] tone; readonly int pages; readonly Action<Ui, RectInt, int> page; readonly Action<NhaScene, int> done; public int sel; bool end; int age;
        public TrangGiay(string head, string[] opts, Color32[] tone, int pages, Action<Ui, RectInt, int> page, Action<NhaScene, int> done) { this.head = head; this.opts = opts; this.tone = tone; this.pages = pages; this.page = page; this.done = done; }
        public bool Reading => opts == null; const int W = 336, PH = 112, RH = 25; int X = (Ui.SW - W) / 2;
        int H => 30 + PH + (Reading ? 8 : opts.Length * RH + 8); int Y => Reading ? (Ui.SH - H) / 2 : 88; // chừa chỗ cho bong bóng của chủ nhà phía trên
        RectInt Row(int i) => new RectInt(X + 10, Y + 28 + PH + i * RH, W - 20, RH - 3);
        public string Verb => !Reading ? Lang.T("Chọn") : sel < pages - 1 ? Lang.T("Lật trang") : Lang.T("Cất"); public bool Lock => true; public bool HideHost => false; public string VerbFor(string id) => null; public void Use(NhaScene s, string id) { } public int Shake(string id) => 0;
        public bool Press(NhaScene s) { if (age < 3 || end) return true; if (Reading) { Sfx.Play("click", .6f); if (sel < pages - 1) sel++; else end = true; return true; } end = true; Sfx.Play("coin", .5f); done(s, sel); return true; }
        public bool Tick(NhaScene s, float dt)
        {
            if (age++ == 0 && !Reading) { int hx = s.SX(s.Host.x); if (hx > 380) X = 16; else if (hx < 260) X = Ui.SW - W - (Pad.On ? 46 : 16); } // né qua một bên, chừa chỗ cho bong bóng của chủ nhà (điện thoại thì chừa thêm hai nút tròn)
            if (end) return false; int n = Reading ? pages : opts.Length, d = (Inp.Down(K.Down) || Reading && Inp.Down(K.Right) ? 1 : 0) - (Inp.Down(K.Up) || Reading && Inp.Down(K.Left) ? 1 : 0); if (d != 0) { sel = Reading ? Mathf.Clamp(sel + d, 0, n - 1) : (sel + n + d) % n; Sfx.Play("click", .5f); }
            int k = Inp.DigitDown(); if (!Reading && k >= 1 && k <= n) { sel = k - 1; Press(s); return false; }
            if (Inp.Click && age > 3) { if (Reading) { if (new RectInt(X, Y, W, H).Contains(Inp.Mouse2)) Press(s); } else for (int i = 0; i < n; i++) if (Row(i).Contains(Inp.Mouse2)) { if (i == sel) Press(s); else { sel = i; Sfx.Play("click", .5f); } } } // chạm lần đầu là chọn thử, chạm lần nữa là chốt
            return !end;
        }
        public void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }
        /// <summary>bong bóng né tờ giấy: qua hẳn một bên, còn chủ nhà ở giữa thì lên phía trên</summary>
        public void Ne(ref int y, ref int lo, ref int hi) { if (X < 60) lo = X + W + 4; else if (X > 200) hi = X - 4; else y = Mathf.Min(y, Y - 2); }
        public void Over(NhaScene s, Ui u)
        {
            var c = u.c; GridShop.Wood(c, X, Y, W, H); c.TextOutlined(u.F12, head, X + W / 2, Y + 6, Pal.WallYLight, 1); var p = new RectInt(X + 10, Y + 24, W - 20, PH); c.Fill(p.x - 1, p.y - 1, p.width + 2, p.height + 2, Pal.Outline); c.Fill(p.x, p.y, p.width, p.height, MarketUi.Paper); page(u, p, sel);
            if (Reading) { if (pages > 1) c.TextOutlined(u.F10, (sel + 1) + "/" + pages, X + W - 12, Y + 7, Pal.White, 2); return; }
            for (int i = 0; i < opts.Length; i++) { var r = Row(i); GridShop.WoodBtn(c, r, i == sel); int tx = r.x + 10; if (tone != null) { c.Fill(tx - 1, r.y + 4, 22, 13, Pal.Outline); c.Fill(tx, r.y + 5, 20, 11, tone[i]); tx += 28; } c.TextOutlined(u.F12, opts[i], tx, r.y + 4, i == sel ? Pal.White : MarketUi.Paper, 0); if (!Pad.On) c.TextOutlined(u.F10, (i + 1) + "", r.xMax - 10, r.y + 5, Pal.WallYLight, 2); }
        }
    }

    /// <summary>canh tay: đầu chỉ (dấu đỏ) đưa qua đưa lại, bấm đúng lúc nó nằm giữa vạch. luot: làm mấy lượt liền (thắt ba mắt lưới)</summary>
    public class CanhTay : INhaViec
    {
        readonly string head, tip; readonly Action<NhaScene, int> done; float p, t, wait; int miss, xong; readonly int luot; readonly float speed; string msg; bool end;
        public CanhTay(string head, string tip, float speed, Action<NhaScene, int> done, int luot = 1) { this.head = head; this.tip = tip; this.speed = speed; this.done = done; this.luot = luot; }
        public string Verb => Lang.T("Bấm"); public bool Lock => true; public bool HideHost => false; public string VerbFor(string id) => null; public void Use(NhaScene s, string id) { } public int Shake(string id) => 0;
        public float TestPos => p; public void TestCenter() => t = 0;
        const float OK = .11f;
        public bool Press(NhaScene s)
        {
            if (wait > 0 || end) return true;
            if (Mathf.Abs(p) <= OK) { Sfx.Play("coin", .5f, 1 + xong * .08f); if (++xong < luot) { t = -Mathf.PI / 4 - xong * .3f; return true; } end = true; done(s, miss); return true; }
            miss++; Sfx.Play("lose", .35f, 1.3f); wait = .6f; msg = Mathf.Abs(p) < .35f ? Lang.T("Hụt chút xíu!") : p < 0 ? Lang.T("Sớm quá!") : Lang.T("Trễ rồi!"); if (miss >= 2 + luot) { end = true; done(s, 99); }
            return true;
        }
        public bool Tick(NhaScene s, float dt) { if (end) return false; if (wait > 0) { wait -= dt; return true; } t += dt * Mathf.Max(.6f, speed - miss * .08f); p = Mathf.Sin(t * 2); return true; }
        public void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }
        public void Over(NhaScene s, Ui u)
        {
            var c = u.c; const int W = 300, H = 58; int x0 = (Ui.SW - W) / 2, y0 = Ui.SH - H - 8, bx = x0 + 20, bw = W - 40, by = y0 + 36; GridShop.Wood(c, x0, y0, W, H);
            string dau = head + (luot > 1 ? " " + Mathf.Min(luot, xong + 1) + "/" + luot : ""), cau = wait > 0 ? msg : tip; bool dai = u.F10.Width(dau) + u.F10.Width(tip) > W - 36; // tiếng Anh dài thì câu chỉ dẫn xuống dòng dưới
            c.TextOutlined(u.F10, dau, x0 + 12, y0 + 5, Pal.WallYLight, 0); c.TextOutlined(u.F10, cau, dai ? x0 + 12 : x0 + W - 12, y0 + (dai ? 18 : 5), Pal.White, dai ? 0 : 2);
            c.Fill(bx - 1, by - 1, bw + 2, 10, Pal.Outline); c.Fill(bx, by, bw, 8, new Color32(0x6c, 0x3a, 0x34, 255)); int z = (int)(bw * OK / 2); c.Fill(bx + bw / 2 - z, by, z * 2, 8, Pal.WallYLight); c.Fill(bx + bw / 2 - z, by - 4, 2, 16, Pal.White); c.Fill(bx + bw / 2 + z - 2, by - 4, 2, 16, Pal.White);
            int px = bx + bw / 2 + (int)(p * bw / 2) - 2; c.Fill(px - 1, by - 5, 6, 18, Pal.Outline); c.Fill(px, by - 4, 4, 16, Pal.RedLight);
        }
    }
}
