// Phụ bà con treo đồ lễ (PLAN_LE.md mục 4), chỉ bản giờ thật.
// Xóm treo đồ dần từ đầu mùa tới ngày chính. Mỗi khu mỗi ngày có ba nhà đang treo dở: chủ nhà đứng trước cửa với thùng đồ, mình ghé phụ thì màn hình phóng gần vô mặt nhà, kéo từng món lên chỗ in bóng mờ.
// Phụ xong thì nhà đó lên đèn liền, được một tem. Không phụ thì bữa sau chủ nhà cũng tự treo xong, chẳng mất gì.
// Lưu trong Life: "treo<map>" = ngày << 3 | nhà thứ mấy đã phụ. Món trước mỗi nhà: Season.Items. Hình: art/src/make_le_treo_v23.py.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Treo
    {
        public const int CHO = 3;                  // mỗi khu mỗi ngày mấy nhà nhờ
        const float DAU = .35f, DU = .78f;         // bữa đầu mùa mấy phần nhà treo rồi, tới ngày chính thì mấy phần
        static readonly string[] Ai = { "ped-ba", "ped-uncle", "ped-thao", "ped-man" };

        public class Nha { public Lot l; public int i, ai, ben; public Vector2 at; public SpriteRenderer chu, thung, thang; public Sprite[] fr; public Stop stop; public float noi; public bool[] het, day; } // het, day: đang treo dở tới đâu (TreoScene)
        /// <summary>nhà đã treo xong hôm nay (Season.Decorate vẽ đồ lên)</summary>
        public static readonly List<Lot> Da = new List<Lot>();
        static readonly List<Nha> cho = new List<Nha>();
        static World world; static bool mo;
        public static List<Nha> Cho => cho; // bài tự thử, chụp hình

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Da.Clear(); cho.Clear(); world = null; mo = false; }

        /// <summary>lễ này nhà nhà có treo đồ</summary>
        public static bool Co(int f) => RealTime.On && f >= 0 && Array.Exists(Town.All, x => x.set == "le-" + Season.All[f].key) || RealTime.On && f >= 0 && f <= Season.TET;
        /// <summary>còn nhà cần phụ không: qua giao thừa là nhà nào cũng xong rồi</summary>
        public static bool Con => Co(Season.Now) && !(Season.Now == Season.TET && Season.DayIn >= 2);

        // ---------- nhà nào treo rồi, nhà nào đang treo dở ----------
        static int Ngay(DateTime t) => (int)(t - new DateTime(2020, 1, 1)).TotalDays;
        static string Khoa => "treo" + Maps.cur;
        /// <summary>khu này hôm nay phụ mấy nhà rồi (mỗi nhà một bit)</summary>
        static int Bit(DateTime t) { int v = Life.N(Khoa); return v >> 3 == Ngay(t) ? v & 7 : 0; }

        // nhà của người quen (kể cả người chưa gặp) thì chừa ra: chạm vô đó là ghé thăm
        static HashSet<Lot> NhaQuen(World w)
        {
            var s = new HashSet<Lot>();
            foreach (var f in Friends.All) if (f.map == Maps.cur) { if (w.named.TryGetValue(f.house, out var l)) s.Add(l); else if (w.custLots.Count > 0) s.Add(w.custLots[Trends.StableHash(f.house) % w.custLots.Count]); }
            return s;
        }

        /// <summary>ngày t của lễ f: nhà nào treo xong rồi (da), ba nhà nào đang treo dở (nho). Chỉ tuỳ ngày với map, không tuỳ mình đã phụ hay chưa</summary>
        public static void Tinh(World w, int f, DateTime t, List<Lot> da, List<Lot> nho)
        {
            da.Clear(); nho.Clear();
            int d = 0; while (Le.On(t.AddDays(-d - 1)).f == f) d++; int chinh = d - Le.On(t).k; // bữa thứ mấy của mùa, bữa nào là ngày chính đầu tiên
            var xep = new List<Lot>(w.lots); xep.Sort((a, b) => { int x = Season.Hash(a), y = Season.Hash(b); return x % 100 != y % 100 ? (x % 100).CompareTo(y % 100) : x != y ? x.CompareTo(y) : a.left.CompareTo(b.left); });
            var xong = new HashSet<Lot>(); var hop = Hop(w); int con = hop.Count; // con: mấy nhà nhờ được mà chưa treo
            int het = w.map.town ? 0 : f == Season.TET ? chinh + 2 : chinh + 3; // mấy bữa có nhà nhờ. Thị trấn chỉ có mấy căn nhà to, lại có hội chợ rồi; Tết thì từ mùng Một nhà nào cũng xong
            void Them(Lot l) { if (!xong.Add(l)) return; da.Add(l); if (hop.Contains(l)) con--; }
            for (int i = 0; i <= d; i++)
            {
                foreach (var l in nho) Them(l); nho.Clear(); // bữa trước treo dở, qua đêm là xong
                int muc = Mathf.RoundToInt(xep.Count * Mathf.Lerp(DAU, DU, chinh <= 0 ? 1 : i / (float)chinh)), chua = Mathf.Max(0, het - i) * CHO; // chừa đủ nhà cho mấy bữa còn lại
                foreach (var l in xep) if (da.Count < muc && (con > chua || !hop.Contains(l))) Them(l);
                if (i >= het) continue;
                foreach (int day in new[] { 60, 1 }) // ba nhà cách nhau ra; cuối mùa còn ít nhà thì hai nhà đối diện qua hẻm cũng được
                    foreach (var l in xep) if (nho.Count < CHO && !xong.Contains(l) && hop.Contains(l) && !nho.Exists(o => o == l || Mathf.Abs(o.door.x - l.door.x) < 130 && Mathf.Abs(o.bottom - l.bottom) < day || Vector2.Distance(ChoThung(o), ChoThung(l)) < 110)) nho.Add(l);
            }
        }
        /// <summary>chủ nhà đứng bên nào cửa: phía giữa khối, khỏi lấn ra góc đường</summary>
        static int Ben(Lot l) => l.door.x < (l.block.ox + 9) * World.T ? 1 : -1;
        const int CHU = 47, THUNG = 66; // chủ nhà, thùng đồ đứng cách cửa bao xa
        public static Vector2 ChoChu(Lot l) => new Vector2(l.door.x + Ben(l) * CHU, l.bottom + 13);
        public static Vector2 ChoThung(Lot l) => new Vector2(l.door.x + Ben(l) * THUNG, l.bottom + 13);
        // nhà nhờ được: nhà thường, đủ rộng để dựng thang, và chỗ bày thùng đồ không nằm trước cửa quán, cửa nhà người quen (chạm vô là ghé quán rồi)
        static HashSet<Lot> Hop(World w)
        {
            var quen = NhaQuen(w); var ten = new HashSet<Lot>(w.named.Values); var ban = new List<(Lot l, int xa)>(); var s = new HashSet<Lot>();
            foreach (var l in w.lots) if (ten.Contains(l)) ban.Add((l, 80)); else if (l.shop != null || l.place != null || l == w.home || l == w.rent || quen.Contains(l)) ban.Add((l, 44));
            foreach (var l in w.lots)
                if (l.w >= 70 && !ban.Exists(o => o.l == l) && !ban.Exists(o => Mathf.Abs(o.l.bottom - l.bottom) < 40 && Mathf.Abs(o.l.door.x - l.door.x - Ben(l) * THUNG) < o.xa)) s.Add(l);
            return s;
        }

        // ---------- dựng ngoài phố ----------
        public static void Clear() { foreach (var n in cho) Food.stops.Remove(n.stop); cho.Clear(); Da.Clear(); world = null; }

        /// <summary>gọi trong Season.Decorate, lúc dựng map hoặc treo lại</summary>
        public static void Build(World w, int f, Transform root)
        {
            var g = Game.I; var t = RealTime.DateOf(g.day); var nho = new List<Lot>(); Tinh(w, f, t, Da, nho); int bit = Bit(t); world = w; mo = Ngoai(g);
            var nguoi = new List<int>();
            for (int i = 0; i < nho.Count; i++)
            {
                var l = nho[i]; int h = Season.Hash(l) / 100, ai = Season.CoDay(l) ? 0 : 1 + h / 3 % 3; while (ai > 0 && nguoi.Contains(ai)) ai = 1 + ai % 3; nguoi.Add(ai); // ba nhà thì ba người khác nhau (bà cụ chỉ ở nhà có sợi dây)
                if ((bit >> i & 1) != 0) { Da.Add(l); continue; }
                var n = new Nha { l = l, i = i, ai = ai, ben = Ben(l) };
                n.at = ChoChu(l); var th = ChoThung(l);
                n.fr = new Sprite[6]; for (int k = 0; k < 6; k++) n.fr[k] = Art.Spr("anim/" + Ai[n.ai] + "-idle-down/f" + k, Art.Bottom);
                n.chu = Art.SR("treo-chu", n.fr[0], n.at.x, n.at.y, Art.Sort(n.at.y), root);
                n.thung = Art.SR("treo-thung", Art.Spr("fest/treo-thung-" + Season.All[f].key, Art.Bottom), th.x, th.y + 1, Art.Sort(th.y + 1), root);
                n.thang = Art.SR("treo-thang", Art.Spr("fest/treo-thang", Art.Bottom), l.door.x - n.ben * Mathf.Min(l.w / 2 - 9, 44), l.bottom + 4, Art.Sort(l.bottom) + 1, root);
                n.stop = new Stop { kind = "treo", id = i.ToString(), name = Lang.T("Nhà đang trang trí"), verb = Lang.T("Phụ treo"), pos = th, labelY = n.at.y - 30 }; // mũi tên chỉ vô thùng đồ, để bong bóng của chủ nhà khỏi đè lên
                cho.Add(n); Hien(n, mo);
            }
        }
        /// <summary>gọi ở cuối Food.Init</summary>
        public static void AddStops() { if (mo) foreach (var n in cho) if (!Food.stops.Contains(n.stop)) Food.stops.Add(n.stop); }
        static void Hien(Nha n, bool on) { n.chu.enabled = n.thung.enabled = on; } // tối khuya, trời mưa: người với thùng đồ vô nhà, cái thang để đó
        static bool Ngoai(Game g) => g.Hour >= 6.5f && g.Hour < 22 && !g.weather.Raining;

        static void Lai(Game g) { Season.Decorate(g.world); AddStops(); }
        /// <summary>sang ngày mà phố không phải dựng lại: treo thêm nhà mới</summary>
        public static void NewDay(Game g, int old) { if (Co(Season.Now) && Le.Here(g.world) && !g.world.map.Remote && RealTime.DateOf(old) != RealTime.DateOf(g.day)) Lai(g); }

        public static void Tick(Game g)
        {
            if (TreoScene.dang != null) TreoScene.dang.Dong(); // màn phụ bị bảng khác chen ngang: trả phố lại như cũ
            if (cho.Count == 0 || g.world != world) return;
            bool on = Ngoai(g);
            if (on != mo) { mo = on; foreach (var n in cho) { Hien(n, on); if (!on) Food.stops.Remove(n.stop); } AddStops(); }
            if (!on) return;
            Nhip();
            foreach (var n in cho)
                if ((n.noi -= Film.Dt) <= 0 && Mathf.Abs(g.P.x - n.at.x) < 120 && Mathf.Abs(g.P.y - n.at.y) < 70) { var q = n; n.noi = 24; g.ui.Say(() => q.at + new Vector2(0, -34), Nho(n.ai)); }
        }
        /// <summary>chủ nhà đứng thở</summary>
        public static void Nhip() { foreach (var n in cho) if (n.chu != null) n.chu.sprite = n.fr[Art.IdleF(6, n.i * 1.7f)]; }

        // bà (nhà có sợi dây phải giăng), chú, chị, anh
        public static string Nho(int ai) => ai == 0 ? Lang.T("Con coi giùm bà sợi dây này treo chỗ nào cho cân, bà đứng dưới ngó không ra.") : ai == 1 ? Lang.T("Chú với không tới, con cao con treo giùm chú nghen.")
            : ai == 2 ? Lang.T("Thang này chị mượn, treo lẹ rồi còn trả người ta em ơi.") : Lang.T("Điện kéo rồi, còn mấy món này treo đâu cho đẹp ta?");
        public static string CamOn(int ai) => ai == 0 ? Lang.T("Đẹp rồi đó con. Vô uống miếng nước đi.") : ai == 1 ? Lang.T("Được rồi đó, cảm ơn con nghen. Năm nay nhà chú ngó sáng ghê.")
            : ai == 2 ? Lang.T("Xong rồi ha. Để chị đem thang trả người ta, cảm ơn em nghen.") : Lang.T("Ngon lành rồi. Lát ghé uống ly cà phê nha.");

        public static void Vao(Game g, string id)
        {
            var n = cho.Find(x => x.stop.id == id); if (n == null) return;
            g.ui.minigame = new TreoScene(g, n, Season.Now); Sfx.Play("select");
        }
        /// <summary>treo đủ rồi: nhà lên đèn, cộng tem</summary>
        public static void Xong(Game g, Nha n)
        {
            var t = RealTime.DateOf(g.day); Life.Set(Khoa, Ngay(t) << 3 | Bit(t) | 1 << n.i); Lai(g);
            Life.Soul(g, 1); if (Le.Earn(g, Le.TREO) == 0) Needs.Buff("vui");
        }
    }

    /// <summary>màn phụ treo: phố thật phóng hai lần vô mặt nhà, đồ treo lên là đồ thật ngoài phố, chỉ khay đồ với bóng mờ vẽ trên lớp giao diện</summary>
    public class TreoScene : IMinigame, IPadDone
    {
        const int CHAN = 212, KHAY = 268, O = 74, RONG = 77; // chân tường nằm ở hàng nào trên màn, mép trên khay đồ, cỡ ô, khoảng cách hai ô
        const float VAO = .45f, RA = .35f, BAY = .45f;
        public static TreoScene dang;

        readonly Game g; readonly Treo.Nha n; readonly List<Season.Mon> mon; readonly Img[] hinh, trongO; readonly byte[][] vien; // trongO: hình trong ô khay, sợi dây dài quá thì chỉ thấy khúc giữa
        readonly bool[] het, day;                 // het[i]: món thứ i trong khay đem treo rồi; day[j]: chỗ thứ j có đồ rồi. Hai món giống nhau thì chỗ nào cũng được
        int phase, treo, chon, cam = -1, bayI = -1, bayJ; float k, t, xongT, bayT, giu; bool noi, dauTien; // phase: 0 đang phụ, 1 xong rồi, 2 lui ra
        Vector2 tay, bayTu; readonly List<Vector3> sao = new List<Vector3>(); // chỗ vừa treo xong: x, y, giây
        int cx, cy; float z = 1;
        readonly Transform goc; readonly SpriteRenderer sr, thang, xe; readonly Sprite[] ngang, len, dung, ngo; float sx, cao, buoc; int huong = 1; readonly GameObject[] an;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => dang = null;

        public TreoScene(Game g, Treo.Nha n, int f)
        {
            this.g = g; this.n = n; mon = Season.Items(n.l, f); int m = mon.Count; hinh = new Img[m]; trongO = new Img[m]; vien = new byte[m][];
            het = n.het ??= new bool[m]; day = n.day ??= new bool[m]; // bỏ ngang rồi quay lại thì treo tiếp mấy món còn lại
            for (int i = 0; i < m; i++) { var im = hinh[i] = Art.Img("fest/" + mon[i].id); trongO[i] = im.w > 33 ? im.Sub(im.w / 2 - 16, 0, 33, im.h) : im; vien[i] = Bong(im); if (day[i]) treo++; }
            while (chon < m - 1 && het[chon]) chon++;
            noi = n.noi > 18; // vừa nhờ xong ngoài đường thì khỏi nhờ lại
            goc = new GameObject("TreoCanh").transform; goc.SetParent(g.world.root, false);
            ngang = Kh("walk-side", 4); len = Kh("walk-cycle", 4); ngo = Kh("idle-down", 6); dung = Kh("idle-cycle", 6);
            sx = n.thang.transform.localPosition.x; thang = Art.SR("thang", n.thang.sprite, sx, n.l.bottom + 4, Art.Sort(n.l.bottom) + 5, goc); n.thang.enabled = false;
            sr = Art.SR("minh", ngo[0], sx, n.l.bottom + 9, Art.Sort(n.l.bottom + 9), goc);
            if (!g.P.onFoot) { xe = Art.SR("xe", g.P.XeTrong(n.ben > 0 ? 0 : Mathf.PI), 0, 0, 0, goc); float bx = n.l.door.x - n.ben * (n.l.w / 2 + 16), by = n.l.bottom + 14; xe.transform.localPosition = Art.W(bx, by); xe.sortingOrder = Art.Sort(by); }
            g.P.An(true); CatPet.An(true); Season.CatDay(true);
            var l = new List<GameObject>(); foreach (Transform c in g.world.root.parent) if ((c.name == "Traffic" || c.name == "Peds" || c.name == "Incidents") && c.gameObject.activeSelf) { l.Add(c.gameObject); c.gameObject.SetActive(false); } an = l.ToArray(); // phố đứng yên trong lúc này: xe với người đi đường cất tạm
            dang = this;
        }
        static Sprite[] Kh(string bo, int so) { var a = new Sprite[so]; for (int i = 0; i < so; i++) { string p = "anim/shipper-" + bo + "/f" + i; var t = Art.Tex(p); a[i] = Art.Spr(p, Art.Anchor(t.width / 2, t.height - 2, t.width, t.height)); } return a; }
        // bóng mờ của một món: 1 trong lòng, 2 đường viền
        static byte[] Bong(Img im)
        {
            var o = new byte[im.w * im.h]; bool Co(int x, int y) => x >= 0 && y >= 0 && x < im.w && y < im.h && im.px[y * im.w + x].a > 200;
            for (int y = 0; y < im.h; y++) for (int x = 0; x < im.w; x++) if (Co(x, y)) o[y * im.w + x] = (byte)(Co(x - 1, y) && Co(x + 1, y) && Co(x, y - 1) && Co(x, y + 1) ? 1 : 2);
            return o;
        }

        /// <summary>đóng màn, trả phố lại như cũ. Treo đủ rồi thì tính cho nhà đó luôn</summary>
        public void Dong()
        {
            if (dang != this) return; dang = null;
            foreach (var o in an) if (o != null) o.SetActive(true);
            g.P.An(false); CatPet.An(false); Season.CatDay(false); if (goc != null) UnityEngine.Object.Destroy(goc.gameObject); if (n.thang != null) n.thang.enabled = true;
            if (g.ui.minigame == this) g.ui.minigame = null;
            if (Con == 0) Treo.Xong(g, n);
        }

        public bool PadDone => phase != 0;
        // ---------- máy quay ----------
        /// <summary>Game.UpdateCamera gọi: đẩy máy tới trước mặt nhà</summary>
        public void Cam(ref float x, ref float y, out float zoom)
        {
            float q = Mathf.SmoothStep(0, 1, k); zoom = z = 1 + q; x = Mathf.Lerp(x, Mathf.Round(n.l.door.x), q); y = Mathf.Lerp(y, n.l.bottom - (CHAN - Ui.SH / 2) / 2, q); cx = Mathf.RoundToInt(x); cy = Mathf.RoundToInt(y);
        }
        int X(float wx) => Mathf.RoundToInt((wx - cx) * z) + Ui.SW / 2;
        int Y(float wy) => Mathf.RoundToInt((wy - cy) * z) + Ui.SH / 2;
        // giữa món thứ j, tính trên màn
        Vector2 Giua(int j) => new Vector2(X(n.l.door.x + mon[j].dx), Y(n.l.bottom + mon[j].dy) - hinh[j].h);
        RectInt OKhay(int i) => new RectInt(Ui.SW / 2 - mon.Count * RONG / 2 + i * RONG + 1, KHAY + 7, O, O);
        static Vector2 GiuaO(RectInt r) => new Vector2(r.x + r.width / 2, r.y + r.height / 2);

        // ---------- treo ----------
        public int Con => mon.Count - treo; // bài tự thử
        int ChoTrong(int i) { for (int j = 0; j < mon.Count; j++) if (!day[j] && mon[j].id == mon[i].id) return j; return -1; }
        // chỗ trống gần điểm p nhất mà món i treo vô được
        int Gan(int i, Vector2 p, float r) { int o = -1; for (int j = 0; j < mon.Count; j++) if (!day[j] && mon[j].id == mon[i].id && Vector2.Distance(Giua(j), p) < r) { r = Vector2.Distance(Giua(j), p); o = j; } return o; }
        void Dat(int i, int j)
        {
            het[i] = day[j] = true; treo++; cam = bayI = -1; giu = .5f; Season.Hang(n.l, mon[j]); var p = Giua(j); sao.Add(new Vector3(p.x, p.y, 0)); Sfx.Play("pick", .8f, 1 + treo * .06f);
            for (int q = 1; q <= mon.Count && het[chon]; q++) chon = (chon + 1) % mon.Count;
            if (Con == 0) { phase = 1; xongT = 0; Sfx.Play("win", .6f); }
        }
        void Bay(int i, int j) { if (i < 0 || j < 0) return; bayI = i; bayJ = j; bayT = 0; bayTu = GiuaO(OKhay(i)); cam = -1; Sfx.Play("click"); }
        void Doi(int d) { for (int q = 0; q < mon.Count; q++) { chon = (chon + d + mon.Count) % mon.Count; if (!het[chon]) break; } Sfx.Play("click"); }
        public void Key(int p)
        {
            if (phase == 1 && xongT > .8f) { phase = 2; return; }
            if (phase != 0 || k < 1 || cam >= 0 || bayI >= 0) return;
            if (p >= 0) { if (p < mon.Count && !het[p]) chon = p; } else Bay(chon, ChoTrong(chon));
        }

        void Tay()
        {
            if (bayI >= 0 || testGiu) return;
            if (Inp.Down(K.Esc)) { Sfx.Play("click"); cam = -1; phase = 2; return; }
            if (Inp.Down(K.Left)) Doi(-1); if (Inp.Down(K.Right)) Doi(1);
            var p = Inp.Mouse2;
            if (cam < 0)
            {
                if (!Inp.Click) return;
                for (int i = 0; i < mon.Count; i++) if (!het[i] && OKhay(i).Contains(p)) { cam = chon = i; tay = p; Sfx.Play("click"); return; }
                int j = Gan(chon, p, 40); if (!het[chon] && j >= 0) Bay(chon, j); // chạm thẳng vô chỗ trống: treo món đang chọn
                return;
            }
            if (Inp.MouseHeld)
            {
                if (p.x > -900) tay = p; int j = Gan(cam, tay, 9); if (j >= 0) Dat(cam, j); // kéo tới ngay chỗ là hít vô
            }
            else { int j = Gan(cam, tay, 36); if (j >= 0) Dat(cam, j); else cam = -1; }
        }

        // mình với cái thang chạy theo món đang cầm: món treo cao thì leo lên, món để dưới đất thì đứng cạnh
        void Nguoi(float dt)
        {
            float bot = n.l.bottom, toi = sx, leo = 0; bool ban = false; int m = cam >= 0 ? cam : bayI;
            if (phase == 0 && m >= 0 && tay.y < KHAY || bayI >= 0)
            {
                float wx = Mathf.Clamp((tay.x - Ui.SW / 2) / z + cx, n.l.door.x - n.l.w / 2, n.l.door.x + n.l.w / 2), wy = (tay.y - Ui.SH / 2) / z + cy;
                toi = wx - n.ben * (hinh[m].w / 2 + 9); if (mon[m].lop >= 0) leo = Mathf.Clamp(bot - wy - 14, 0, 30); ban = true; giu = .4f;
            }
            else if (phase == 0 && (giu -= dt) > 0) { leo = cao; ban = true; }
            else if (phase != 0) toi = n.l.door.x - n.ben * 6;
            float d = toi - sx; bool di = Mathf.Abs(d) > 1.5f; if (di) leo = 0;
            cao = Mathf.MoveTowards(cao, leo, dt * (leo < cao ? 130 : 80));
            if (di && cao < 3) { sx = Mathf.MoveTowards(sx, toi, dt * 125); huong = d < 0 ? -1 : 1; buoc += dt; }
            di &= cao < 3; bool treoLen = cao > .5f; float y = bot + (phase != 0 && !di ? 12 : 9) - cao;
            if (phase == 1 && !di && xongT < 1.6f) y -= Mathf.Abs(Mathf.Sin(xongT * 9)) * 4; // xong rồi, nhảy lên mừng
            sr.sprite = di ? ngang[(int)(buoc * 9) % 4] : treoLen && Mathf.Abs(leo - cao) > .5f ? len[(int)(t * 9) % 4] : ban ? dung[Art.IdleF(6)] : ngo[Art.IdleF(6)]; sr.flipX = di && huong < 0;
            sr.transform.localPosition = Art.W(sx, y); sr.sortingOrder = treoLen ? Art.Sort(bot) + 7 : Art.Sort(bot + 9);
            if (phase == 0) { thang.transform.localPosition = Art.W(di ? sx - huong * 3 : sx, bot + (di ? 5 : 4)); thang.sortingOrder = Art.Sort(bot) + 6; }
        }

        // ---------- vẽ ----------
        public void Draw(Ui u, float dt)
        {
            if (dang != this) return;
            var c = u.c; c.Clear(); t += dt; Treo.Nhip();
            if (phase == 2) { k -= dt / RA; if (k <= 0) { Dong(); return; } } else k = Mathf.Min(1, k + dt / VAO);
            if (phase == 1 && ((xongT += dt) > 3.6f || xongT > .8f && Inp.Click)) phase = 2;
            if (bayI >= 0) { bayT += dt / BAY; float q = Mathf.SmoothStep(0, 1, bayT); tay = Vector2.Lerp(bayTu, Giua(bayJ), q) - new Vector2(0, Mathf.Sin(q * Mathf.PI) * 18); if (bayT >= 1) Dat(bayI, bayJ); }
            if (phase == 0 && k >= 1) Tay();
            if (phase != 2) Nguoi(dt);

            float toi = g.Dark();
            if (toi > 0)
            {
                c.NightOverlay(toi, 0, 0, 0); foreach (var l in Season.Lights) Den(c, toi, l); if (g.world.canh != null) foreach (var l in g.world.canh.Lights) Den(c, toi, l);
                Den(c, toi, new Vector3(n.l.door.x, n.l.bottom - 22, 58)); // chủ nhà bật đèn hiên cho dễ thấy
            }
            if (k < 1) return;
            int m = cam >= 0 ? cam : bayI;
            if (phase == 0) for (int j = 0; j < mon.Count; j++) if (!day[j]) VeBong(c, j, m >= 0 ? mon[m].id == mon[j].id : mon[chon].id == mon[j].id);
            for (int i = sao.Count - 1; i >= 0; i--) { var s = sao[i]; s.z += dt; sao[i] = s; if (s.z > .5f) { sao.RemoveAt(i); continue; } for (int q = 0; q < 8; q++) { float a = q * Mathf.PI / 4, r = 14 + s.z * 60; int e = q % 2 == 0 ? 4 : 2; c.Fill((int)(s.x + Mathf.Cos(a) * r) / 2 * 2, (int)(s.y + Mathf.Sin(a) * r) / 2 * 2, e, e, q % 2 == 0 ? Pal.WallYLight : Pal.White); } }
            Khay(u, m);
            Mg.Bang(u, Lang.T("Phụ trang trí"), treo + "/" + mon.Count + Lang.T(" món"), false, 24);
            if (phase == 0 && !noi && t < 5.2f) Loi(u, Treo.Nho(n.ai));
            if (phase == 1 && xongT > .5f) { Loi(u, Treo.CamOn(n.ai)); if (xongT < 2.6f) TopView.Blit(c, Mg.Khung("props/mg/emo-tim", 16, (int)(t * 5) % 2), X(sx), Y(n.l.bottom - 24), 2); }
            if (phase == 0 && treo == 0 && m < 0) c.TextOutlined(u.F10, Lang.T("Kéo từng món vô đúng chỗ có bóng mờ, hoặc ← → chọn, Space treo"), Ui.SW / 2, KHAY - 16, Pal.White);
            if (m >= 0) TopView.Blit(c, hinh[m], Mathf.RoundToInt(tay.x), Mathf.RoundToInt(tay.y) + hinh[m].h, 2); // món đang cầm nằm trên cùng
        }
        void Loi(Ui u, string s) { int x = X(n.at.x); Mg.Loi(u, s, x, Y(n.at.y - 34), 200, n.ben > 0 ? x - 34 : 6, n.ben > 0 ? Ui.SW - 6 : x + 34); } // bong bóng ngả ra phía ngoài, khỏi che mặt nhà
        void Den(Canvas32 c, float toi, Vector3 l) { int x = X(l.x), y = Y(l.y); float r = l.z * z; if (x > -r && y > -r && x < Ui.SW + r && y < Ui.SH + r) c.NightLight(toi, x, y, r); }

        // chỗ chưa treo: bóng trắng mờ của đúng món đó. Món đang cầm treo được ở đâu thì chỗ đó sáng hơn
        void VeBong(Canvas32 c, int j, bool hop)
        {
            var im = hinh[j]; var v = vien[j]; int x0 = X(n.l.door.x + mon[j].dx) - im.w, y0 = Y(n.l.bottom + mon[j].dy) - im.h * 2; float nh = .5f + .5f * Mathf.Sin(t * 4);
            Color32 long_ = Pal.A(Pal.Outline, (byte)(hop ? 130 - 50 * nh : 100)), mep = hop ? Pal.WallYLight : Pal.A(Pal.White, 200);
            for (int y = 0; y < im.h; y++) for (int x = 0; x < im.w; x++) { int a = v[y * im.w + x]; if (a > 0) c.Fill(x0 + x * 2, y0 + y * 2, 2, 2, a == 2 ? mep : long_); }
        }
        // khay đồ: bảng gỗ, mỗi món một ô, món đang chọn thì nhún nhẹ
        void Khay(Ui u, int m)
        {
            var c = u.c; int ha = phase == 0 ? 0 : (int)(Mathf.Min(1, xongT * 3) * 96); if (ha >= 92) return; var a = OKhay(0);
            GridShop.Wood(c, a.x - 7, KHAY + ha, mon.Count * RONG + 11, 88);
            for (int i = 0; i < mon.Count; i++)
            {
                var r = OKhay(i); r.y += ha; GridShop.Slot(c, r, false); if (het[i] || i == m) continue;
                int nhun = i == chon && m < 0 ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4)) * 2) * 2 : 0; TopView.Blit(c, trongO[i], r.x + O / 2, r.y + O / 2 + hinh[i].h - nhun, 2);
            }
        }

        // ---------- chụp hình, bài tự thử ----------
        bool testGiu; public void TestCam(int i, int x, int y) { k = 1; cam = chon = i; tay = new Vector2(x, y); testGiu = true; }
        public void TestTreo(int so) { k = 1; for (int i = 0; i < mon.Count && so > 0; i++) if (!het[i]) { Dat(i, ChoTrong(i)); so--; } }
        public Vector2 TestCho(int j) => Giua(j); public Vector2 TestO(int i) => GiuaO(OKhay(i)); public List<Season.Mon> TestMon => mon; public int TestPhase => phase; public bool TestSan => k >= 1;
        public void TestTha(int i, Vector2 p) { int j = Gan(i, p, 36); if (j >= 0) Dat(i, j); }
    }
}
