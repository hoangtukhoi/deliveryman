// Bản 2.1 đợt 2: hồ cá trong phòng (bể cá vàng hội chợ "be-ca", hồ kiếng của Ông Sáu Câu "kv-hoca"). Mở từ Toys.cs, chỉ bản giờ thật.
//   Thả cá sông, cá hồ câu được trong túi vô nuôi (cá biển thì không, nước ngọt). Mỗi ngày phố rải thức ăn một lần, cá lớn lên từng chút, không cho ăn thì thôi, không con nào chết.
//   Lớn hết cỡ thì vớt ra túi hoặc thả về sông. Hai con cùng loài ở chung, ăn đều thì có khi có thêm cá con. Bể hội chợ có sẵn ba con cá vàng, không tính vô chỗ.
//   Cá lội cả trong màn này lẫn trong món đồ ngoài phòng (DrawRoom).
// Hình: art/src/make_hoca_v21.py (đồ dưới đáy, cá nhỏ), fish/*.png của sổ câu. Nước với cát tô bằng màu lấy từ bể cá LimeZu.
// Lưu trong Life: "hc:<hồ>:<ô>" loài (+1), "hcs:" dài mấy ly, "hcn:" tên, "hcd:" ngày thả vô, "hca:" ăn mấy bữa; "hcf:<hồ>" ngày cho ăn gần nhất, "hcx:<hồ>" cảnh đáy,
//   "hcb:<hồ>" ngày có cá con gần nhất, "hc_ngay" ngày đã xét cá con, "hc_tha" thả về sông mấy con, "hct:<loài>" đã thả loài này, "hc_nuoi" đã nuôi mấy con.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    /// <summary>số liệu hai hồ cá</summary>
    public static class Tank
    {
        public static readonly string[] Ids = { "be-ca", "kv-hoca" };
        public static readonly string[] Kind = { "ca-ro", "ca-tra", "ca-tre", "ca-loc", "tom-cang", "ca-bong", "luon", "chep-vang", "ca-diec", "ca-me", "ca-lang", "ca-tram", "chep-rau" }; // thứ tự hàng trong props/ca-nho21
        public static bool Bottom(int k) => k == 2 || k == 4 || k == 5 || k == 6 || k == 10; // trê, tôm, bống, lươn, lăng: hay nằm dưới đáy
        public static int Cap(string t) => t == "kv-hoca" ? 8 : 4;

        public struct Fish { public int kind, mm, name, day, fed; public bool On => kind >= 0; public FishDef Def => FishBook.Get(Kind[kind]); public bool Small => On && mm < Def.cm0 * 10; public bool Full => On && mm >= Def.cm1 * 10; public string Name => Tank.NameAt(name); public string Cm => (mm / 10f).ToString(mm % 10 == 0 ? "0" : "0.0", Lang.Num); }
        static readonly Dictionary<string, Fish[]> cache = new Dictionary<string, Fish[]>(); static int ver = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); ver = -1; tiny = null; wait = 0; watch = 20; }
        /// <summary>các ô của một hồ, ô trống thì kind = -1</summary>
        public static Fish[] Of(string t)
        {
            if (ver != Life.ver) { cache.Clear(); ver = Life.ver; }
            if (cache.TryGetValue(t, out var a)) return a;
            a = new Fish[Cap(t)]; for (int i = 0; i < a.Length; i++) { string k = t + ":" + i; a[i] = new Fish { kind = Mathf.Min(Life.N("hc:" + k), Kind.Length) - 1, mm = Life.N("hcs:" + k), name = Life.N("hcn:" + k), day = Life.N("hcd:" + k), fed = Life.N("hca:" + k) }; }
            return cache[t] = a;
        }
        public static int Count(string t) { int n = 0; foreach (var f in Of(t)) if (f.On) n++; return n; }
        static int Room0(string t) { var a = Of(t); for (int i = 0; i < a.Length; i++) if (!a[i].On) return i; return -1; }

        static readonly Tr<string[]> _Names = new Tr<string[]>(() => new[]
        {
            Lang.T("Mập"), Lang.T("Tèo"), Lang.T("Nhí"), Lang.T("Lì"), Lang.T("Hủ Tiếu"), Lang.T("Chả Giò"), Lang.T("Mít"), Lang.T("Sầu Riêng"), Lang.T("Ổi"), Lang.T("Cơm Nguội"), Lang.T("Bảy"), Lang.T("Út"),
            Lang.T("Bánh Tét"), Lang.T("Đậu Hũ"), Lang.T("Cà Na"), Lang.T("Chôm Chôm"), Lang.T("Lé"), Lang.T("Giám Đốc"), Lang.T("Trà Đá"), Lang.T("Bột Chiên"), Lang.T("Ngố"), Lang.T("Dưa Leo"), Lang.T("Tía Tô"), Lang.T("Khách Quen"),
        });
        public static string NameAt(int i) => _Names.V[(i % _Names.V.Length + _Names.V.Length) % _Names.V.Length];
        /// <summary>tên kế tiếp chưa con nào xài</summary>
        static int FreeName(int from)
        {
            int n = _Names.V.Length; for (int k = 0; k < n; k++) { int c = (from + k) % n; bool used = false; foreach (var t in Ids) foreach (var f in Of(t)) used |= f.On && f.name % n == c; if (!used) return c; }
            return from % n;
        }
        public static void Rename(string t, int s) { int nx = FreeName(Of(t)[s].name + 1); Life.Set("hcn:" + t + ":" + s, nx); }

        static void Write(Game g, string t, int s, int kind, int mm) { string k = t + ":" + s; Life.Set("hc:" + k, kind + 1); Life.Set("hcs:" + k, mm); Life.Set("hcd:" + k, g.day); Life.Set("hca:" + k, 0); Life.Set("hcn:" + k, FreeName((Life.Add("hc_nuoi") * 7 + kind) % _Names.V.Length)); }
        static void Clear(string t, int s) { foreach (var p in new[] { "hc:", "hcs:", "hcn:", "hcd:", "hca:" }) Life.Del(p + t + ":" + s); }

        /// <summary>thả một con trong túi vô hồ; trả về câu báo nếu không được</summary>
        public static string Put(Game g, string t, string fish)
        {
            int bi = Bag.Find(fish); if (bi < 0 || Bag.n[bi] <= 0) return Lang.T("Trong túi hết con này rồi.");
            int k = Array.IndexOf(Kind, fish); if (k < 0) return Lang.T("Cá biển bỏ vô nước ngọt là nó chịu không nổi. Con này để bán thôi.");
            int s = Room0(t); if (s < 0) return Lang.T("Hồ chật rồi. Vớt bớt ra hay thả một con về sông đây?");
            var d = FishBook.Get(fish); Bag.n[bi]--; int mm = Mathf.RoundToInt((d.cm0 + (d.cm1 - d.cm0) * UnityEngine.Random.value * .35f) * 10); Write(g, t, s, k, mm); return null;
        }
        /// <summary>vớt ra lại túi</summary>
        public static string Take(Game g, string t, int s)
        {
            var f = Of(t)[s]; if (!f.On) return null; if (f.Small) return Lang.T("Cá con mà vớt cái gì. Để nó lớn chút đã.");
            string e = Bag.Put(g, Bag.Find(Kind[f.kind]), 1); if (e != null) return e; Clear(t, s); return null;
        }
        /// <summary>thả về sông: lớn hết cỡ mới thả</summary>
        public static bool Release(Game g, string t, int s)
        {
            var f = Of(t)[s]; if (!f.Full) return false;
            Clear(t, s); Life.Set("hct:" + Kind[f.kind], 1); Life.Soul(g, 2);
            if (Life.Add("hc_tha") == 1) g.ui.Notify(Lang.T("Nghe nói con mới thả cá về sông hả? Hồi trẻ ông toàn bắt, già rồi mới biết thả nó đi cũng sướng tay."), Lang.T("Ông Sáu Câu"));
            return true;
        }
        public static bool FedToday(Game g, string t) => Life.N("hcf:" + t, -1) == g.day;
        /// <summary>rải thức ăn: mỗi ngày phố một lần, cả hồ lớn thêm một chút</summary>
        public static bool Feed(Game g, string t)
        {
            if (FedToday(g, t)) return false; Life.Set("hcf:" + t, g.day);
            var a = Of(t); for (int i = 0; i < a.Length; i++) { var f = a[i]; if (!f.On) continue; var d = f.Def; string k = t + ":" + i; Life.Add("hca:" + k); int up = f.Small ? Mathf.CeilToInt(d.cm0 * 10 * .65f / 5) : Mathf.CeilToInt((d.cm1 - d.cm0) * 10 / 12f); Life.Set("hcs:" + k, Mathf.Min(d.cm1 * 10, f.mm + up)); }
            return true;
        }
        public static int Scene(string t) => Mathf.Clamp(Life.N("hcx:" + t), 0, 3);
        public static void NextScene(string t) => Life.Set("hcx:" + t, (Scene(t) + 1) % 4);

        /// <summary>sang ngày: hai con cùng loài ở chung đủ lâu thì có khi có thêm một con nhỏ. Trả về loài của cá con, null: không có gì</summary>
        public static FishDef Breed(Game g, string t, float luck)
        {
            var a = Of(t); if (Room0(t) < 0 || g.day - Life.N("hcf:" + t, -99) > 1 || Life.Has("hcb:" + t) && g.day - Life.N("hcb:" + t) < 6) return null;
            for (int i = 0; i < a.Length; i++) for (int j = i + 1; j < a.Length; j++)
                if (a[i].On && a[j].On && a[i].kind == a[j].kind && !a[i].Small && !a[j].Small && a[i].fed >= 3 && a[j].fed >= 3 && luck < .4f)
                { var d = a[i].Def; Life.Set("hcb:" + t, g.day); Write(g, t, Room0(t), a[i].kind, Mathf.RoundToInt(d.cm0 * 3.5f)); return d; }
            return null;
        }

        // gọi mỗi khung lúc ở trong phòng (Toys.Tick)
        static float wait, watch = 20;
        public static void Tick(Game g, float dt)
        {
            if ((watch -= dt) <= 0) { watch = 45; var w = Room.Items().Find(z => Array.IndexOf(Ids, z.key) >= 0); if (w != null && g.ui.minigame == null && UnityEngine.Random.value < .5f && (w.key == "be-ca" || Count(w.key) > 0)) RoomCats.Watch(w.Pos, 12, 1); } // lâu lâu có con mèo tới ngồi ngó cá
            if ((wait -= dt) > 0) return; wait = 1; if (Life.N("hc_ngay", -1) == g.day || g.ui.minigame != null) return;
            Life.Set("hc_ngay", g.day);
            foreach (var t in Ids) if (Town.Has(t)) { var d = Breed(g, t, UnityEngine.Random.value); if (d == null) continue; g.ui.Toast(string.Format(Lang.T("Trong hồ có thêm một con {0} nhỏ xíu, hổng biết đẻ hồi nào."), d.name.ToLower())); Sfx.Play("pick", .6f, 1.4f); }
        }

        /// <summary>câu ở sông, hồ mà gặp lại loài mình từng thả: lâu lâu có con lội sát bờ ngó (Fishing.cs). null: không gặp</summary>
        public static string Meet(Game g, FishDef f)
        {
            if (!RealTime.On || f == null || Life.N("hct:" + f.id) == 0 || Life.Today("hc_gap") || UnityEngine.Random.value > .15f) return null;
            Life.Mark("hc_gap"); Life.Soul(g, 1); return string.Format(Lang.T("Có con {0} lội sát bờ, ngó một cái rồi đi. Nhìn giống con mình thả bữa trước."), f.name.ToLower());
        }

        // ---------- cá nhỏ lội trong món đồ ngoài phòng ----------
        static Img[] tiny;
        /// <summary>cá nhỏ 9x6, hàng k (13 loài rồi 3 cá vàng), hai khung</summary>
        public static Img Tiny(int k, int fr) { if (tiny == null) { var im = Art.Img("props/ca-nho21"); tiny = new Img[im.h / 6 * 2]; for (int i = 0; i < tiny.Length; i++) tiny[i] = im.Sub(i % 2 * 9, i / 2 * 6, 9, 6); } return tiny[k * 2 + fr]; }
        static readonly List<int> show = new List<int>();
        public static void DrawRoom(Canvas32 c, string t, int x, int feet, Img im)
        {
            show.Clear(); if (t == "be-ca") for (int i = 0; i < 3; i++) show.Add(Kind.Length + i); foreach (var f in Of(t)) if (f.On) show.Add(f.kind);
            int x0 = x - im.w, y0 = feet - im.h * 2, wx = 5, ww = im.w - 10, n = Mathf.Min(show.Count, t == "be-ca" ? 6 : 7); float T = Film.Now;
            for (int i = 0; i < n; i++)
            {
                int k = show[i]; float sp = .16f + i * 7 % 5 * .035f, u = T * sp + i * 1.7f, s = Mathf.Sin(u) * .5f + Mathf.Sin(u * .43f + i) * .5f, d = Mathf.Cos(u) * sp * .5f + Mathf.Cos(u * .43f + i) * sp * .215f;
                int px = wx + Mathf.RoundToInt((s * .5f + .5f) * (ww - 9)), lane = k < Kind.Length && Bottom(k) ? 10 : 5 + i * 3 % 5, py = lane + (Mathf.Sin(u * 1.9f + i) > .4f ? 1 : 0);
                var fr = Tiny(k, (int)(T * 5 + i) % 2);
                for (int b = 0; b < 6; b++) for (int a = 0; a < 9; a++) { var p = fr.px[b * 9 + a]; if (p.a == 0 || py + b > 15) continue; int qx = px + (d > 0 ? 8 - a : a); if (qx < 5 || qx > im.w - 6) continue; c.Fill(x0 + qx * 2, y0 + (py + b) * 2, 2, 2, p); }
            }
        }
    }

    /// <summary>ngồi ngó hồ cá</summary>
    public class TankScreen : IMinigame, IPadBook
    {
        public static readonly string[] Ids = Tank.Ids;
        public static void Open(Game g, string id) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new TankScreen(g, id); }

        const int TX = 38, TY = 40, W = 204, H = 103, SAND = 13; // lòng hồ trên màn, cỡ tính bằng điểm ảnh (mỗi điểm 2x2)
        class Mv { public int slot, row; public Img[] fr; public Vector2 p, v, to; public float t, scare, chew; public bool left = true; public int W2 => fr[0].w; }
        class Bit { public Vector2 p; public float t; }
        readonly Game g; readonly string id; int frames, sel = -1, page; float T, sayT; string say; bool adding; int life = -1; readonly bool[] gold;
        readonly List<Mv> fish = new List<Mv>(); readonly List<Bit> food = new List<Bit>(), bub = new List<Bit>(); readonly System.Random R = new System.Random(); readonly List<string> bag = new List<string>();

        public TankScreen(Game g, string id)
        {
            this.g = g; this.id = id; gold = new bool[id == "be-ca" ? 3 : 0]; var it = Room.Items().Find(z => z.key == id); if (it != null) RoomCats.Watch(it.Pos, 900, 3);
            Sync(); var a = Tank.Of(id); for (int i = 0; i < a.Length; i++) if (a[i].On) { sel = i; break; }
        }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; g.home?.Refresh(); RoomCats.Unwatch(); }
        void Say(string s) { say = s; sayT = 6; }
        float Rnd(float a, float b) => a + (b - a) * (float)R.NextDouble();
        Vector2 Spot(Mv m) { bool low = m.row < Tank.Kind.Length && Tank.Bottom(m.row), hungry = !low && !Tank.FedToday(g, id) && R.Next(10) < 7; return new Vector2(Rnd(14, W - 14), low ? Rnd(H - SAND - 14, H - SAND - 3) : hungry ? Rnd(12, 26) : Rnd(16, H - SAND - 16)); } // chưa ăn thì hay lảng vảng trên mặt nước

        // đồng bộ đàn cá trên màn với số liệu (thả thêm, vớt ra, lớn lên)
        void Sync()
        {
            if (life == Life.ver) return; life = Life.ver; var a = Tank.Of(id);
            fish.RemoveAll(m => m.slot >= 0 && (!a[m.slot].On || a[m.slot].kind != m.row));
            for (int i = 0; i < gold.Length; i++) if (!gold[i]) { gold[i] = true; Add(-1 - i, Tank.Kind.Length + i, true); }
            for (int i = 0; i < a.Length; i++) { if (!a[i].On) continue; var m = fish.Find(z => z.slot == i); if (m == null) Add(i, a[i].kind, a[i].Small); else m.fr = Frames(a[i].kind, a[i].Small); }
            if (sel >= 0 && !a[sel].On) sel = -1;
        }
        static Img[] Frames(int row, bool small) => small ? new[] { Tank.Tiny(row, 0), Tank.Tiny(row, 1) } : new[] { Art.Img("fish/" + Tank.Kind[row]) };
        void Add(int slot, int row, bool small) { var m = new Mv { slot = slot, row = row, fr = Frames(row, small), t = Rnd(0, 9) }; m.p = Spot(m); m.to = Spot(m); fish.Add(m); }

        public void Key(int n)
        {
            if (frames < 2) return;
            if (adding && n >= 0 && n < bag.Count) { Drop(bag[n]); return; }
            if (n == 0 || n == -1) Feed(); else if (n == 1) Toggle(); else if (n == 2) Next();
        }
        void Toggle() { adding = !adding; page = 0; Sfx.Play("click"); }
        void Next() { Tank.NextScene(id); Sfx.Play("splash", .4f, 1.2f); }
        void Feed()
        {
            if (!Tank.Feed(g, id)) { Sfx.Play("click", .5f); Say(Lang.T("Bữa nay cho ăn rồi. Rải nữa là đục nước.")); return; }
            float x = Rnd(50, W - 50); for (int i = 0; i < 16; i++) food.Add(new Bit { p = new Vector2(Mathf.Clamp(x + Rnd(-34, 34), 8, W - 8), 7), t = -Rnd(0, 1.2f) }); Sfx.Play("splash", .4f, 1.7f);
            int full = 0; foreach (var f in Tank.Of(id)) if (f.Full) full++;
            Say(full > 0 ? Lang.T("Đớp sạch trơn. Có con lớn hết cỡ rồi, thả về sông là được đó.") : Tank.Count(id) == 0 ? Lang.T("Mấy con cá vàng ăn hết phần, bụng tròn vo.") : Lang.T("Cả đám nhào tới. Rải một nhúm mà hết trong một phút."));
        }
        public void Drop(string f) { string e = Tank.Put(g, id, f); if (e != null) { Say(e); Sfx.Play("lose", .5f); return; } Sfx.Play("splash", .8f); Sync(); var nw = fish[fish.Count - 1]; nw.p = new Vector2(Rnd(40, W - 40), 8); nw.to = Spot(nw); sel = nw.slot; Say(string.Format(Lang.T("Đặt tên nó là {0} nha. Nó lội một vòng coi nhà mới."), Tank.Of(id)[sel].Name)); }

        void Step(float dt)
        {
            dt = Mathf.Min(dt, .05f);
            foreach (var m in fish)
            {
                m.t += dt; m.scare -= dt; m.chew -= dt; Bit eat = null; float bd = 1e9f;
                if (m.scare <= 0) foreach (var b in food) if (b.t >= 0) { float d = (b.p - m.p).sqrMagnitude; if (d < bd) { bd = d; eat = b; } }
                var to = eat != null ? eat.p : m.to; var dv = to - m.p; float sp = m.scare > 0 ? 70 : eat != null ? 34 : 9 + (m.row * 5 + (m.slot + 4) * 3) % 9;
                if (eat != null && dv.magnitude < 6) { food.Remove(eat); m.chew = .5f; if (R.Next(4) == 0) Sfx.Play("pick", .15f, 1.8f); break; }
                if (eat == null && dv.magnitude < 5) { m.to = Spot(m); if (R.Next(3) == 0) m.to = m.p + new Vector2(Rnd(-6, 6), Rnd(-3, 3)); }
                m.v = Vector2.Lerp(m.v, dv.normalized * sp, dt * (m.scare > 0 ? 8 : 2.2f)); m.p += m.v * dt; float hw = m.W2 / 2f; m.p.x = Mathf.Clamp(m.p.x, hw + 2, W - hw - 2); m.p.y = Mathf.Clamp(m.p.y, 10, H - SAND - 1);
                if (Mathf.Abs(m.v.x) > 2) m.left = m.v.x < 0;
            }
            for (int i = food.Count - 1; i >= 0; i--) { var b = food[i]; b.t += dt; if (b.t < 0) continue; b.p.y += dt * 9; b.p.x += Mathf.Sin(b.t * 3 + i) * dt * 4; if (b.p.y > H - SAND + 1 && b.t > 14) food.RemoveAt(i); else b.p.y = Mathf.Min(b.p.y, H - SAND + 2); }
            if (bub.Count < 9 && R.Next(40) == 0) bub.Add(new Bit { p = new Vector2(R.Next(3) == 0 || fish.Count == 0 ? Rnd(10, W - 10) : fish[R.Next(fish.Count)].p.x, H - SAND - 2), t = Rnd(0, 6) });
            for (int i = bub.Count - 1; i >= 0; i--) { var b = bub[i]; b.t += dt; b.p.y -= dt * 17; if (b.p.y < 6) bub.RemoveAt(i); }
        }

        // ---------- vẽ ----------
        static readonly Color32 Ink = C(0x3a3a50), Steel = C(0xacafbf), SteelD = C(0x565972), Air = C(0xc4d7e3), Top = C(0xb7ffee), Wat1 = C(0x50a7e8), Wat2 = C(0x4aa8e8), Sand0 = C(0xd8c294), Sand1 = C(0xc9ad7c), Deep = C(0x3f97dc);
        static Color32 C(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        static void Bar(Canvas32 c, int x, int y, int w, int h, Color32 k) => c.Fill(TX + x * 2, TY + y * 2, w * 2, h * 2, k);
        // bốn cảnh đáy: (món, giữa đáy x, vùi xuống cát mấy điểm, đứng trước đàn cá)
        static readonly (string n, int x, int sink, bool front)[][] Sets =
        {
            new[] { ("rong1", 14, 2, false), ("rong2", 23, 3, true), ("rong3", 31, 4, true), ("da1", 172, 5, false), ("rong2", 188, 2, false), ("oc1", 62, 6, true), ("sao1", 118, 7, true), ("oc3", 148, 8, true) },
            new[] { ("da2", 52, 3, false), ("da3", 72, 4, false), ("da1", 36, 7, true), ("rong1", 180, 2, false), ("rong2", 190, 4, true), ("da4", 150, 5, false), ("oc4", 104, 7, true), ("sao2", 164, 8, true) },
            new[] { ("laudai", 104, 6, false), ("rong2", 18, 2, false), ("rong3", 27, 4, true), ("rong1", 190, 2, false), ("oc2", 158, 7, true), ("sao1", 44, 7, true) },
            new[] { ("laudai2", 152, 5, false), ("vom", 60, 4, false), ("rong1", 40, 2, false), ("rong3", 80, 5, true), ("rong2", 184, 3, true), ("oc1", 108, 7, true), ("oc2", 121, 8, true) },
        };
        void Decor(Canvas32 c, bool front)
        {
            foreach (var d in Sets[Tank.Scene(id)])
            {
                if (d.front != front) continue; var im = Art.Img("props/hc-" + d.n); int x0 = d.x - im.w / 2, y0 = H - SAND + d.sink - im.h; bool sway = d.n.StartsWith("rong");
                for (int y = 0; y < im.h; y++) { int s = sway ? Mathf.RoundToInt(Mathf.Sin(T * 1.5f + y * .16f + d.x) * 2.2f * (im.h - y) / im.h) : 0; for (int x = 0; x < im.w; x++) { var p = im.px[y * im.w + x]; if (p.a > 0) Bar(c, x0 + x + s, y0 + y, 1, 1, p); } }
            }
        }
        static void Flip(Canvas32 c, Img im, int x, int y, bool left) { for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + (left ? i : im.w - 1 - i)]; if (p.a > 0) Bar(c, x + i, y + j, 1, 1, p); } }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; sayT -= dt; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            Sync(); Step(dt); var a = Tank.Of(id); int have = Tank.Count(id);
            int kd = Inp.Down(K.Right) || Inp.Down(K.Down) ? 1 : Inp.Down(K.Left) || Inp.Down(K.Up) ? -1 : 0; if (kd != 0 && have > 0) { int s = sel; do s = (s + kd + a.Length) % a.Length; while (!a[s].On); sel = s; Sfx.Play("click"); }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Town.Def(id)?.name ?? "", 38, 14, Pal.White, 0); c.TextOutlined(u.F10, string.Format(Lang.T("{0}/{1} con"), have, a.Length), 602, 16, Pal.WallYLight, 2);

            // khung kiếng, nước
            c.Fill(TX - 6, TY - 6, W * 2 + 12, H * 2 + 12, Ink); c.Fill(TX - 5, TY - 5, W * 2 + 10, H * 2 + 10, Steel); c.Fill(TX - 2, TY - 2, W * 2 + 4, H * 2 + 4, SteelD);
            Bar(c, 0, 0, W, 4, Air); Bar(c, 0, 4, W, 1, Top); Bar(c, 0, 5, W, 12, Wat1); Bar(c, 0, 17, W, 40, Wat2); Bar(c, 0, 57, W, H - 57, Deep);
            for (int x = 0; x < W; x += 6) { if (Mathf.Sin(x * .35f + T * 1.4f) > .35f) Bar(c, x, 5, 4, 1, Top); if ((x / 6 + (int)(T * .8f)) % 5 == 0) Bar(c, x, 56, 6, 1, Wat2); }
            Bar(c, 0, H - SAND, W, SAND, Sand0); for (int x = 0; x < W; x += 3) { int hx = x * 37 % 11; if (hx < 4) Bar(c, x, H - SAND - 1, 3 + hx % 2, 1, Sand0); if (hx > 6) Bar(c, x, H - SAND + 3 + hx % 7, 2, 1, Sand1); }
            Decor(c, false);
            foreach (var b in food) if (b.t >= 0) Bar(c, (int)b.p.x, (int)b.p.y, 1, 1, Pal.OrangeDark);
            fish.Sort((p, q) => p.slot - q.slot);
            foreach (var m in fish)
            {
                var im = m.fr[(int)(m.t * (m.scare > 0 ? 12 : 5)) % m.fr.Length]; int x = Mathf.RoundToInt(m.p.x - im.w / 2f), y = Mathf.RoundToInt(m.p.y - im.h / 2f + Mathf.Sin(m.t * 2.1f) * 1.3f);
                Flip(c, im, x, y, m.left); if (m.slot >= 0 && m.slot == sel) { int cx = TX + x * 2 + im.w, cy = TY + y * 2 - 8 + (int)(T * 3) % 2; for (int i = 0; i < 4; i++) c.Fill(cx - 3 + i, cy + i, 7 - 2 * i, 1, Pal.WallYLight); }
            }
            foreach (var b in bub) { int x = (int)(b.p.x + Mathf.Sin(b.t * 3) * 2), y = (int)b.p.y; Bar(c, x, y, 1, 1, Top); if (b.t % 6 > 3) Bar(c, x + 1, y + 1, 1, 1, Pal.A(Top, 120)); }
            Decor(c, true);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 40 - i * 9; k++) Bar(c, 16 + i * 5 + (40 - k) / 2, 9 + k, 1, 1, Pal.A(Pal.White, (byte)(46 - i * 10))); // vệt bóng trên mặt kiếng

            var tank = new RectInt(TX, TY, W * 2, H * 2);
            if (click && tank.Contains(ms))
            {
                click = false; var q = new Vector2((ms.x - TX) / 2f, (ms.y - TY) / 2f); Mv hit = null; float bd = 1e9f; foreach (var m in fish) { float d = Vector2.Distance(q, m.p); if (d < Mathf.Max(11, m.W2 / 2f + 3) && d < bd) { bd = d; hit = m; } }
                if (hit != null && hit.slot >= 0) { sel = hit.slot; Sfx.Play("click"); }
                else if (hit != null) { Say(new[] { Lang.T("Con cam này hồi ở hội chợ nhỏ bằng ngón tay út."), Lang.T("Con vàng ăn lẹ nhất đám."), Lang.T("Con đỏ hay đứng im một góc, tưởng nó ngủ.") }[-1 - hit.slot]); Sfx.Play("click"); }
                else { Sfx.Play("click", .8f, .5f); foreach (var m in fish) if (Vector2.Distance(q, m.p) < 70) { m.scare = .9f; m.to = m.p + (m.p - q).normalized * 60; m.to = new Vector2(Mathf.Clamp(m.to.x, 14, W - 14), Mathf.Clamp(m.to.y, 14, H - SAND - 8)); } if (sayT <= 0) Say(Lang.T("Gõ kiếng cái cộp, cả đám giật mình. Thôi đừng gõ nữa.")); }
            }

            Info(u, c, ms, click, a, have);
            if (Btn(u, c, new RectInt(34, 256, 136, 26), Lang.T("Rải thức ăn"), false, ms, click)) Feed();
            if (Btn(u, c, new RectInt(174, 256, 136, 26), Lang.T("Thả cá vô"), adding, ms, click)) Toggle();
            if (Btn(u, c, new RectInt(314, 256, 136, 26), Lang.T("Đổi cảnh"), false, ms, click)) Next();
            if (adding) Pick(u, c, ms, click);
            else
            {
                c.Fill(34, 290, 416, 50, Pal.Outline); c.Fill(35, 291, 414, 48, MarketUi.Paper); var ls = u.F10.Wrap(sayT > 0 ? say : Idle(a, have), 398); for (int i = 0; i < Mathf.Min(3, ls.Count); i++) c.Text(u.F10, ls[i], 43, 291 + (48 - Mathf.Min(3, ls.Count) * 14) / 2 + i * 14, Pal.Outline, 0);
            }
            RoomCats.Row(c, 484, 40, 342, 3, T);
        }
        string Idle(Tank.Fish[] a, int have)
        {
            if (have == 0) return id == "be-ca" ? Lang.T("Ba con cá vàng lội vòng vòng. Còn chỗ thả thêm cá câu ở sông, ở hồ.") : Lang.T("Hồ mới có nước với cát. Câu được con nào thấy thương thì đem về thả vô đây.");
            var l = new List<Tank.Fish>(); foreach (var f in a) if (f.On) l.Add(f); int k = (int)(T / 12) % 4; var x = l[(int)(T / 12) % l.Count];
            if (!Tank.FedToday(g, id) && k == 0) return Lang.T("Cả đám ngoi lên mặt nước, chắc đang ngóng đồ ăn.");
            if (have == 1) return string.Format(Lang.T("{0} lội một mình. Kiếm thêm bạn cho nó đi."), x.Name);
            if (k == 1) return string.Format(Lang.T("{0} rượt theo bọt nước, rượt hoài hổng trúng."), x.Name);
            if (k == 2) { var y = l[((int)(T / 12) + 1) % l.Count]; return string.Format(Lang.T("{0} với {1} lội sát nhau, chắc quen rồi."), x.Name, y.Name); }
            return Lang.T("Ngó cá lội một hồi, quên mất nãy tính làm gì.");
        }
        void Info(Ui u, Canvas32 c, Vector2Int ms, bool click, Tank.Fish[] a, int have)
        {
            c.Fill(458, 34, 146, 216, Pal.Outline); c.Fill(459, 35, 144, 214, MarketUi.Paper);
            if (sel < 0 || !a[sel].On) { int y = 44; foreach (var s in u.F10.Wrap(have > 0 ? Lang.T("Bấm vô con nào thì coi con đó.") : Lang.T("Bấm Thả cá vô rồi chọn cá trong túi. Cá sông, cá hồ thôi, cá biển không chịu nước ngọt."), 130)) { c.Text(u.F10, s, 466, y, Pal.Outline, 0); y += 14; } return; }
            var f = a[sel]; var d = f.Def; var pr = new RectInt(501, 39, 60, 40); GridShop.Slot(c, pr, false); var im = f.Small ? Tank.Tiny(f.kind, 0) : Art.Img("fish/" + Tank.Kind[f.kind]); TopView.Blit(c, im, pr.x + 30, pr.y + 21 + im.h, 2);
            c.Text(u.F12, u.Fit(u.F12, f.Name, 134), 531, 81, Pal.Outline, 1); c.Text(u.F10, u.Fit(u.F10, f.Small ? string.Format(Lang.T("{0} con"), d.name) : d.name, 136), 531, 97, Pal.TealDark, 1);
            int days = g.day - f.day; c.Text(u.F10, u.Fit(u.F10, days <= 0 ? string.Format(Lang.T("{0} cm · mới về"), f.Cm) : string.Format(Lang.T("{0} cm · ở {1} ngày"), f.Cm, days), 140), 531, 111, Pal.Outline, 1);
            float p = Mathf.InverseLerp(f.Small ? d.cm0 * 3.5f : d.cm0 * 10, f.Small ? d.cm0 * 10 : d.cm1 * 10, f.mm); c.Fill(471, 128, 120, 8, Pal.Outline); c.Fill(472, 129, 118, 6, MarketUi.Dim); c.Fill(472, 129, Mathf.RoundToInt(118 * p), 6, f.Full ? Pal.TealLight : Pal.WallY);
            c.Text(u.F10, f.Full ? Lang.T("Lớn hết cỡ rồi") : f.Small ? Lang.T("Còn nhỏ xíu") : Lang.T("Đang lớn"), 531, 138, f.Full ? Pal.TealDark : Pal.OrangeDark, 1);
            if (Btn(u, c, new RectInt(464, 156, 134, 28), Lang.T("Đổi tên"), false, ms, click)) { Tank.Rename(id, sel); Sfx.Play("click"); }
            if (Btn(u, c, new RectInt(464, 187, 134, 28), Lang.T("Vớt ra túi"), false, ms, click)) { string n = f.Name, e = Tank.Take(g, id, sel); if (e != null) { Say(e); Sfx.Play("lose", .5f); } else { Sfx.Play("splash", .7f, 1.2f); Say(string.Format(Lang.T("Vớt {0} ra rồi. Nó quẫy ướt hết tay áo."), n)); sel = -1; } }
            if (Btn(u, c, new RectInt(464, 218, 134, 28), Lang.T("Thả về sông"), f.Full, ms, click)) Free();
        }
        public void Free()
        {
            var f = Tank.Of(id)[sel]; if (!f.Full) { Say(Lang.T("Để nó lớn hết cỡ rồi hãy thả. Ra sông nhỏ quá, mấy con lớn ăn hiếp.")); Sfx.Play("lose", .5f); return; }
            string n = f.Name; Tank.Release(g, id, sel); sel = -1; Sfx.Play("splash"); Sfx.Play("win", .4f); Say(string.Format(Lang.T("Chở {0} ra bãi, nghiêng cái xô. Nó lội một vòng quanh chân rồi đi thẳng."), n));
        }
        // chọn cá trong túi
        void Pick(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            bag.Clear(); foreach (var k in Tank.Kind) { int bi = Bag.Find(k); if (bi >= 0 && Bag.n[bi] > 0) bag.Add(k); }
            c.Fill(34, 290, 416, 50, Pal.Outline); c.Fill(35, 291, 414, 48, MarketUi.Paper);
            if (bag.Count == 0) { var ls = u.F10.Wrap(Lang.T("Trong túi không có con cá sông, cá hồ nào. Ra bãi câu một con rồi đem về, nhớ đừng bán hết."), 398); for (int i = 0; i < ls.Count; i++) c.Text(u.F10, ls[i], 43, 300 + i * 14, Pal.Outline, 0); return; }
            int per = 6, n = Mathf.Min(per, bag.Count - page * per);
            for (int i = 0; i < n; i++)
            {
                string k = bag[page * per + i]; var r = new RectInt(38 + i * 62, 293, 60, 44); bool hv = r.Contains(ms); GridShop.Slot(c, r, hv); TopView.Blit(c, Art.Img("fish/" + k), r.x + 30, r.y + 36, 2); c.TextOutlined(u.F10, "x" + Bag.n[Bag.Find(k)], r.xMax - 5, r.yMax - 16, Pal.White, 2);
                if (click && hv) { Drop(k); return; }
            }
            if (bag.Count > per && Btn(u, c, new RectInt(412, 293, 34, 44), "→", false, ms, click)) { page = (page + 1) % ((bag.Count + per - 1) / per); Sfx.Play("click"); }
        }
        static bool Btn(Ui u, Canvas32 c, RectInt r, string s, bool on, Vector2Int ms, bool click)
        {
            bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv || on); c.TextOutlined(u.F10, u.Fit(u.F10, s, r.width - 6), r.x + r.width / 2, r.y + (r.height - 14) / 2, on ? Pal.WallYLight : Pal.White, 1); return click && hv;
        }
        // bài tự thử, cảnh chụp
        public int TestFish => fish.Count; public int TestSel { get => sel; set => sel = value; } public void TestFeed() => Feed(); public void TestAdd() => Toggle(); public int TestFood => food.Count;
        public void TestRun(float sec) { for (float t = 0; t < sec; t += .05f) { T += .05f; Sync(); Step(.05f); } }
        public bool TestInside { get { foreach (var m in fish) if (m.p.x < 0 || m.p.y < 0 || m.p.x > W || m.p.y > H || float.IsNaN(m.p.x)) return false; return true; } }
    }
}
