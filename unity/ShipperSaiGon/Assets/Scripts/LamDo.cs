// Bàn làm đồ mùa lễ (PLAN_LE.md mục 5), chỉ bản giờ thật.
// Công viên bốn khu phố mỗi nơi kê một cái bàn, lễ nào làm món nấy. Tết: cắm bình bông. Kéo từng cành cắm vô bình, cao thấp nghiêng ngả tuỳ mình, không ai chấm điểm, không tốn tiền.
// Xong thì đem về phòng (món đồ trong phòng hiện đúng như mình cắm) hoặc gói lại đem tặng người quen (lần sau vô nhà họ thấy bày ra). Mỗi ngày món đầu tiên được hai tem.
// Lưu: SaveData.lam, mỗi món một dòng "<chỗ>|<lễ>|<ngày phố>|<kiểu bình>|<cành.x.y;...>", chỗ: p bày trong phòng, q gói rồi chưa tặng, còn lại là mã người được tặng. Hình: art/src/make_lam_v23.py.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static partial class Lam
    {
        public const int MAX = 9, MIN = 3, GIU = 3;   // một bình nhiều nhất, ít nhất mấy cành; giữ nhiều nhất mấy bình chưa tặng
        public const int R = 23, CAO = 16, DAU = 19;  // nửa bề ngang của món; chân cành cao hơn miệng bình nhiều nhất mấy điểm; bông cao nhất mấy điểm
        const int MO = 9, DONG = 22;

        /// <summary>cành thứ m trong khay, lệch khỏi giữa bình x điểm, chân cành cao hơn miệng bình y điểm</summary>
        public struct Canh { public int m, x, y; }
        /// <summary>một món đã làm xong</summary>
        public class Mon
        {
            public string cho, le; public int ngay, de; public List<Canh> l = new List<Canh>(); Img im;
            public Img Im => im ??= Gon(Ghep(Cua(le), de, l));
        }
        /// <summary>lễ nào làm món gì</summary>
        public class Do
        {
            public string le, ten, ban, nut, tua, dem;                  // mã lễ, tên món, tên cái bàn, chữ trên nút ghé, tựa bảng, "{0}/{1} cành"
            public string ai, be;                                       // người đứng bàn, đứa nhỏ đứng coi
            public int de, mieng, nau;                                  // mấy kiểu bình, miệng bình cao mấy điểm, mấy thứ đầu trong khay là cành cây (cuống nâu)
            public int[] cuong;                                         // cuống nằm ở cột nào của hình
            public (int x, int y)[] cho;                                // chạm chứ không kéo thì cắm lần lượt vô mấy chỗ này
            public string moi, chao, meo, it, day, xong, ve, goi;       // lời người đứng bàn: mời ngoài đường, lúc vô, sau ba cành, còn ít quá, đầy bình, xong, đem về, gói tặng
            // món không cắm cành mà đặt từng miếng lên mặt đế (LeBo.cs): kieu 1. r, cao: vùng đặt; tran: không miếng nào cao quá mức này; loe: gốc cuống xoè tới đâu
            public int kieu, r = R, cao = CAO, dau = DAU, tran = 999, loe = 4, rt = -1; // rt: nửa bề ngang ở trên cùng (cây thông nhọn dần)
            public string ngan, nhac, tiep;                             // tên viết thường, câu nhắc cách làm, chữ trên nút sửa thêm
            public int So => cuong?.Length ?? 8;
            public int C(int m) => cuong != null ? cuong[m] : Art.Img(Hinh(m)).w / 2;
            public string De(int k) => "props/lam/" + le + "-de" + k;
            public string Hinh(int i) => "props/lam/" + le + "-m" + i;
        }

        static readonly Tr<Do[]> _Tat = new Tr<Do[]>(() => new[]
        {
            new Do
            {
                le = "tet", ten = Lang.T("Bình bông tự cắm"), ban = Lang.T("Bàn cắm bông"), nut = Lang.T("Cắm bông"), tua = Lang.T("Cắm bình bông"), ngan = Lang.T("bình bông"), tiep = Lang.T("Cắm tiếp"), nhac = Lang.T("Kéo cành cắm vô bình, chạm bình để đổi màu, hoặc ← → chọn, Space cắm, ↓ gỡ"), dem = Lang.T("{0}/{1} cành"), ai = "ped-nonla", be = "ped-be",
                de = 3, mieng = 13, nau = 2, cuong = new[] { 11, 11, 6, 4, 6, 5, 3, 5 }, // mai, đào, cúc vàng, lay ơn, hướng dương, bông trắng, bông hồng, cành lá
                cho = new[] { (0, 15), (-10, 10), (10, 10), (-5, 4), (6, 4), (-15, 3), (15, 3), (0, 8), (0, 0) },
                moi = Lang.T("Vô cắm bình bông chơi đi con, không tốn tiền đâu."), chao = Lang.T("Bông đầy rổ đó con, thích cành nào thì lấy cắm vô bình."), meo = Lang.T("Cành cao để phía sau, cành thấp cắm quanh miệng bình là đẹp."),
                it = Lang.T("Cắm thêm vài cành nữa đi con, còn trống quá."), day = Lang.T("Đầy bình rồi đó con."), xong = Lang.T("Đẹp quá ta! Con đem về phòng chưng hay gói tặng ai?"),
                ve = Lang.T("Nhớ thay nước mỗi ngày nghen con, bông tươi lâu lắm."), goi = Lang.T("Đợi cô gói miếng giấy kiếng cho khỏi dập nghen."),
            },
        }.Concat(Them()).ToArray());
        public static Do[] Tat => _Tat.V;
        public static Do Cua(string le) => Array.Find(Tat, d => d.le == le);
        /// <summary>mùa này làm món gì; null là lễ chưa có bàn</summary>
        public static Do Nay => RealTime.On && Season.Now >= 0 ? Cua(Season.Cur.key) : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ds.Clear(); nhap = null; co = null; noi = 0; }

        // ---------- mấy món đã làm ----------
        static readonly List<Mon> ds = new List<Mon>();
        public static Mon nhap;                       // đang cắm dở mà bỏ ngang: lần sau ghé làm tiếp (không lưu)
        public static string Id(string le) => "le-lam-" + le;
        public static Mon Phong(string le) => ds.Find(m => m.cho == "p" && m.le == le);
        public static List<Mon> Goi => ds.FindAll(m => m.cho == "q");
        /// <summary>món mình tặng đang bày trong nhà người này</summary>
        public static Mon O(string ai) => ds.FindLast(m => m.cho == ai);
        static string Hom(Mon m) => Le.Date(RealTime.DateOf(m.ngay));
        public static string Ta(string le) { var m = Phong(le); if (le != "tet") return m == null ? Lang.T("Tự làm ở công viên.") : string.Format(Lang.T("Tự làm ở công viên hôm {0}."), Hom(m)); return m == null ? Lang.T("Mình cắm ngoài công viên.") : string.Format(Lang.T("Mình cắm ngoài công viên hôm {0}."), Hom(m)); }

        public static string TaGoi(Mon m) => m.le != "tet" ? string.Format(Lang.T("Làm hôm {0}, gói sẵn rồi."), Hom(m)) : string.Format(Lang.T("Cắm hôm {0}, gói giấy kiếng sẵn rồi."), Hom(m));
        public static string TaNha(Mon m) => m.le != "tet" ? string.Format(Lang.T("{0} mình làm hôm {1}."), Cua(m.le).ten, Hom(m)) : string.Format(Lang.T("Bình bông mình cắm hôm {0}. Nước trong bình chắc mới thay."), Hom(m));

        /// <summary>đem về phòng. Mỗi lễ chỉ bày một món, làm món mới thì thay món cũ</summary>
        public static void VePhong(Mon m)
        {
            ds.RemoveAll(q => q.cho == "p" && q.le == m.le); m.cho = "p"; ds.Add(m); string id = Id(m.le); bool moi = Town.furn.Add(id); Refresh();
            if (moi) Room.AutoPlace(id);
        }
        public static void GoiLai(Mon m) { m.cho = "q"; ds.Add(m); }
        public static void Tang(Mon m, string ai) { ds.RemoveAll(q => q.cho == ai); m.cho = ai; }
        /// <summary>người quen nhận bình bông</summary>
        public static string Nhan(string ai, string le = "tet") => le != "tet" && le != "p8" ? NhanMon(ai) : ai == "ba_tu" ? Lang.T("Con tự cắm hả? Khéo tay quá chừng. Để bà chưng ngay phòng khách cho sáng nhà.") : ai == "be_na" ? Lang.T("Trời ơi đẹp quá chú ơi! Con để ngay bàn học cho thơm.")
            : ai == "lan_nguoi_yeu" ? Lang.T("Anh tự cắm thiệt hả? Đẹp ghê. Để tui chưng trên bàn.") : ai == "chu_nam_ga" ? Lang.T("Con biết cắm bông nữa hả? Để chú kiếm chỗ nào con Đại Ca không mổ tới.")
            : Lang.T("Đẹp dữ em! Để chị chưng ngay cửa sổ, làm mệt thì ngó chút cho đỡ mỏi mắt.");

        /// <summary>hình đang dùng cho món đồ trong phòng; null: hình bày sẵn</summary>
        public static string Live(string id) { string le = id.Substring(7), p = "props/lam-live-" + le; return Phong(le) != null && Art.Has(p) ? p : null; }
        static void Refresh()
        {
            foreach (var d in Tat) { var m = Phong(d.le); if (m != null) Art.Put("props/lam-live-" + d.le, m.Im); var f = Town.Def(Id(d.le)); if (f != null) f.desc = Ta(d.le); }
            Life.Touch();
        }

        public static void Export(SaveData s) => s.lam = ds.Count == 0 ? null : Export1();
        internal static List<string> Export1() => ds.ConvertAll(m => m.cho + "|" + m.le + "|" + m.ngay + "|" + m.de + "|" + string.Join(";", m.l.ConvertAll(c => c.m + "." + c.x + "." + c.y)));
        public static void Import(SaveData s)
        {
            ds.Clear(); nhap = null;
            if (s?.lam != null) foreach (var t in s.lam)
            {
                var a = (t ?? "").Split('|'); var d = a.Length == 5 ? Cua(a[1]) : null; if (d == null || a[0] == "" || !int.TryParse(a[2], out int ngay) || !int.TryParse(a[3], out int de)) continue;
                var m = new Mon { cho = a[0], le = d.le, ngay = ngay, de = Mathf.Clamp(de, 0, d.de - 1) };
                foreach (var c in a[4].Split(';')) { var b = c.Split('.'); if (m.l.Count < MAX && b.Length == 3 && int.TryParse(b[0], out int i) && int.TryParse(b[1], out int x) && int.TryParse(b[2], out int y) && i >= 0 && i < d.So) m.l.Add(Ep(d, i, x, y)); }
                if (m.l.Count > 0) ds.Add(m);
            }
            Refresh();
        }

        // ---------- ghép hình ----------
        /// <summary>ép cành vô vùng cắm được, để cả món không rộng quá 2R</summary>
        public static Canh Ep(Do d, int m, int x, int y) { var im = Art.Img(d.Hinh(m)); y = Mathf.Clamp(y, 0, Mathf.Clamp(d.tran - d.mieng - im.h, 0, d.cao)); int xa = d.kieu != 1 ? d.r - (im.w - 1 - d.C(m)) : d.rt < 0 ? d.r : Mathf.RoundToInt(Mathf.Lerp(d.r, d.rt, y / (float)d.cao)); return new Canh { m = m, x = Mathf.Clamp(x, -xa, xa), y = y }; }
        /// <summary>góc trên trái của bông so với gốc cuống; cành ngả qua trái thì lật hình</summary>
        public static Vector2Int Goc(Do d, Canh c) { var im = Art.Img(d.Hinh(c.m)); return new Vector2Int(-(c.x < 0 ? im.w - 1 - d.C(c.m) : d.C(c.m)), 1 - im.h); }
        /// <summary>thứ tự vẽ: cành cao nằm sau, cành thấp nằm trước</summary>
        public static List<Canh> Xep(List<Canh> l) { var o = new List<Canh>(); foreach (var c in l) { int i = o.Count; while (i > 0 && o[i - 1].y < c.y) i--; o.Insert(i, c); } return o; }
        static readonly Color32[] Xanh = { new Color32(28, 92, 76, 255), new Color32(76, 170, 48, 255) }, Nau = { new Color32(74, 44, 48, 255), new Color32(132, 72, 62, 255) };
        /// <summary>màu cuống: mép, giữa</summary>
        public static Color32[] MauCuong(Do d, int m) => m < d.nau ? Nau : Xanh;
        /// <summary>cả món: bình, cuống, phần trước của bình, rồi bông. Giữa cạnh đáy hình là giữa đáy bình</summary>
        public static Img Ghep(Do d, int de, List<Canh> l)
        {
            var b = Art.Img(d.De(de)); int W = d.kieu == 1 ? Mathf.Max(2 * d.r + 22, b.w / 2 * 2 + 2) : 2 * d.r + 2, H = Mathf.Max(b.h, d.mieng + d.cao + d.dau), cx = W / 2, my = H - d.mieng; var o = new Img(W, H); var x = Xep(l);
            Dan(o, b, cx - b.w / 2, H - b.h, false);
            if (d.kieu == 0) foreach (var c in x)
            {
                var mau = MauCuong(d, c.m); int hx = cx + c.x, hy = my - c.y, tx = cx + Mathf.Clamp(Mathf.RoundToInt(c.x * (d.loe > 4 ? .6f : .3f)), -d.loe, d.loe);
                for (int j = hy; j <= my; j++) { int q = Mathf.RoundToInt(tx + (hx - tx) * Mathf.Pow((my - j) / (float)Mathf.Max(1, my - hy), 1.5f)); for (int i = -1; i <= 1; i++) if (q + i >= 0 && q + i < W) o.px[j * W + q + i] = mau[i == 0 ? 1 : 0]; }
            }
            if (d.kieu == 0) Dan(o, Art.Img(d.De(de) + "-t"), cx - b.w / 2, H - b.h, false);
            foreach (var c in x) { var g = Goc(d, c); Dan(o, Art.Img(d.Hinh(c.m)), cx + c.x + g.x, my - c.y + g.y, c.x < 0); }
            return o;
        }
        static void Dan(Img o, Img im, int x, int y, bool lat)
        {
            for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + (lat ? im.w - 1 - i : i)]; int a = x + i, b = y + j; if (p.a > 0 && a >= 0 && b >= 0 && a < o.w && b < o.h) o.px[b * o.w + a] = p; }
        }
        // cắt bớt chỗ trống, hai bên bằng nhau để cái bình vẫn nằm giữa
        static Img Gon(Img o)
        {
            int cx = o.w / 2, e = 1, y0 = o.h - 1; for (int y = 0; y < o.h; y++) for (int x = 0; x < o.w; x++) if (o.px[y * o.w + x].a > 0) { y0 = Mathf.Min(y0, y); e = Mathf.Max(e, x < cx ? cx - x : x + 1 - cx); }
            return o.Sub(cx - e, y0, 2 * e, o.h - y0);
        }
        /// <summary>hình nhỏ trong ô túi 40x40: đứng sát đáy ô, bông cao quá thì khuất phía trên</summary>
        public static void Icon(Ui u, int i, int x, int y)
        {
            var l = Goi; if (i < 0 || i >= l.Count) return; var im = l[i].Im; int w = Mathf.Min(36, im.w), h = Mathf.Min(36, im.h);
            TopView.Blit(u.c, im.Sub((im.w - w) / 2, im.h - h, w, h), x + 16, y + 34, 1);
        }

        // ---------- cái bàn ngoài công viên ----------
        static SpriteRenderer co; static Sprite[] fr; static Vector2 at; static float noi;
        public static bool Co(World w) => Nay is Do d && !w.map.town && Le.Here(w) && Season.Park(w) != null && Art.Has("fest/ban-" + d.le);
        public static Vector2 Cho(World w) { var b = Season.Park(w); return w.map.camp ? new Vector2((b.ox + 11.6f) * World.T, (b.oy + 12.05f) * World.T) : new Vector2((b.ox + 2.6f) * World.T, (b.oy + 9.8f) * World.T); }
        /// <summary>người đứng sau bàn; cái bàn thì Season.Town đặt</summary>
        public static void Build(World w, Transform root)
        {
            var p = Cho(w); at = new Vector2(p.x - 17, p.y - 33); fr = new Sprite[6]; for (int i = 0; i < 6; i++) fr[i] = Art.Spr("anim/" + Nay.ai + "-idle-down/f" + i, Art.Bottom);
            co = Art.SR("ban-co", fr[0], at.x, at.y, Art.Sort(at.y), root); co.enabled = Mo(Game.I);
        }
        public static void AddStops(World w) { if (!Co(w)) return; var p = Cho(w); Food.stops.Add(new Stop { kind = "lam", id = Nay.le, name = Nay.ban, verb = Nay.nut, pos = p, labelY = p.y - 66 }); }
        static bool Mo(Game g) => g.Hour >= MO && g.Hour < DONG;
        public static void Tick(Game g)
        {
            if (co == null) return; bool on = Mo(g); if (co.enabled != on) co.enabled = on; if (!on) return;
            co.sprite = fr[Art.IdleF(6, 2.3f)];
            if ((noi -= Film.Dt) <= 0 && Nay is Do d && g.ui.minigame == null && Mathf.Abs(g.P.x - at.x) < 110 && Mathf.Abs(g.P.y - at.y) < 80) { noi = 60; g.ui.Say(() => at + new Vector2(0, -34), d.moi); }
        }
        public static void Enter(Game g)
        {
            var d = Nay; if (d == null) return;
            if (!Mo(g)) { g.ui.Toast(string.Format(Lang.T("Quầy mở {0}h–{1}h"), MO, DONG)); return; }
            Sfx.Play("select"); g.ui.minigame = new LamScene(g, d);
        }
    }

    /// <summary>màn cắm bông: cảnh phóng ba lần, bằng cỡ đồ trong phòng trọ</summary>
    public class LamScene : IMinigame, IPadDone
    {
        const int Z = 3, X0 = -1, GIUA = 107, CHAN = 70, KHAY = 268; // cỡ phóng, mép trái của cảnh, giữa bình, chân bình; mép trên khay bông
        readonly RectInt BINH; static readonly RectInt NXONG = new RectInt(527, KHAY + 10, 100, 34), NGO = new RectInt(527, KHAY + 50, 100, 28);
        readonly Game g; readonly Lam.Do d; readonly Img[] hinh; readonly RectInt[] o;
        List<Lam.Canh> l = new List<Lam.Canh>(); int de, phase, chon, lua; float t, pt; bool meo; // phase: 0 đang cắm, 1 cắm xong chọn đem về hay gói tặng, 2 cầm bình lên
        int cam = -1, cuI; bool tuKhay, keo; Lam.Canh cu; Vector2 tay, goc, lech;                // đang cầm cành nào; lech: gốc cuống nằm cách ngón tay bao nhiêu
        class Bay { public int m; public Vector2 tu; public Lam.Canh toi; public float t; } readonly List<Bay> bay = new List<Bay>(); // cành đang bay từ khay vô bình
        class La { public float x, y, vx, vy, t; public Color32 c; } readonly List<La> la = new List<La>();                            // cánh hoa rớt
        string noi; float noiT; Img anh; bool goi, thay; Lam.Mon mon;

        public LamScene(Game g, Lam.Do d)
        {
            this.g = g; this.d = d; int n = d.So, x = 0; var b0 = Art.Img(d.De(0)); BINH = new RectInt(X0 + (GIUA - b0.w / 2 - 1) * Z, (CHAN - b0.h - 1) * Z, (b0.w + 2) * Z, (b0.h + 2) * Z); hinh = new Img[n]; o = new RectInt[n];
            for (int i = 0; i < n; i++) { hinh[i] = Art.Img(d.Hinh(i)); int w = Mathf.Max(48, hinh[i].w * Z + 14); o[i] = new RectInt(x, KHAY + 9, w, 70); x += w + 4; }
            int lui = (520 - (x - 4)) / 2 + 2; for (int i = 0; i < n; i++) o[i].x += lui;
            if (Lam.nhap != null && Lam.nhap.le == d.le) { l = new List<Lam.Canh>(Lam.nhap.l); de = Lam.nhap.de; meo = l.Count >= 3; } else Noi(d.chao, 6);
            Ve();
        }
        public bool PadDone => phase != 0;
        void Noi(string s, float sec = 4.5f) { noi = s; noiT = sec; }
        void Ve(Lam.Canh? them = null) { var q = l; if (them != null) { q = new List<Lam.Canh>(l) { them.Value }; } anh = Lam.Ghep(d, de, q); }

        // ---------- cắm, gỡ ----------
        static Vector2 Man(Lam.Canh c, Lam.Do d) => new Vector2(X0 + (GIUA + c.x) * Z + 1, (CHAN - d.mieng - c.y) * Z + 1); // gốc cuống nằm ở đâu trên màn
        Vector2 GocKhay(int i) => new Vector2(o[i].x + o[i].width / 2, o[i].yMax - 9);
        void Dat(Lam.Canh c)
        {
            l.Add(c); Ve(); Sfx.Play("pick", .8f, 1 + l.Count * .05f); var im = hinh[c.m]; var p = Man(c, d);
            for (int i = 0; i < 6; i++) { Color32 k = default; for (int q = 0; q < 12 && k.a == 0; q++) k = im.px[Random.Range(0, im.h * 2 / 3) * im.w + Random.Range(0, im.w)]; if (k.a > 0) la.Add(new La { x = p.x + Random.Range(-im.w, im.w) * Z * .4f, y = p.y - im.h * Z * .5f, vx = Random.Range(-26f, 26f), vy = Random.Range(-50f, 5f), c = k }); }
            if (l.Count == 3 && !meo) { meo = true; Noi(d.meo, 5); }
        }
        bool Day() { if (l.Count + bay.Count < Lam.MAX) return false; Noi(d.day, 3); Sfx.Play("click", .6f, .7f); return true; }
        static bool Gan(Lam.Canh a, Lam.Canh b) => Mathf.Abs(a.x - b.x) < 4 && Mathf.Abs(a.y - b.y) < 4;
        /// <summary>chạm chứ không kéo: cành tự bay vô chỗ trống kế tiếp</summary>
        void Cham(int m)
        {
            if (Day()) return; var toi = Lam.Ep(d, m, Random.Range(-d.r * 2 / 3, d.r * 2 / 3 + 1), Random.Range(0, d.cao - 2));
            foreach (var (x, y) in d.cho) { var c = Lam.Ep(d, m, x, y); if (l.Exists(q => Gan(q, c)) || bay.Exists(q => Gan(q.toi, c))) continue; toi = c; break; }
            bay.Add(new Bay { m = m, tu = GocKhay(m), toi = toi }); Sfx.Play("click");
        }
        void GoCuoi() { if (l.Count == 0) return; l.RemoveAt(l.Count - 1); Ve(); Sfx.Play("click", .6f, .8f); }
        void GoHet() { if (l.Count == 0 && bay.Count == 0) return; l.Clear(); bay.Clear(); Ve(); Sfx.Play("select", .6f, .8f); }
        void DoiBinh() { de = (de + 1) % d.de; Ve(); Sfx.Play("select", .7f, 1.2f); }
        void Xong()
        {
            foreach (var b in bay) Dat(b.toi); bay.Clear();
            if (l.Count < Lam.MIN) { Noi(d.it); Sfx.Play("click", .6f, .7f); return; }
            phase = 1; pt = 0; lua = 0; Noi(d.xong, 99); Sfx.Play("win", .6f);
        }
        void Thoi() { foreach (var b in bay) l.Add(b.toi); if (cam >= 0 && !tuKhay) l.Add(cu); Lam.nhap = l.Count == 0 ? null : new Lam.Mon { le = d.le, de = de, l = l }; g.ui.minigame = null; Sfx.Play("click"); }

        /// <summary>chọn xong: 0 đem về phòng, 1 gói đem tặng, 2 sửa thêm</summary>
        void Chon(int i)
        {
            if (i == 2) { phase = 0; noiT = 0; Sfx.Play("click"); return; }
            if (i == 1 && Lam.Goi.Count >= Lam.GIU) { Sfx.Play("click", .6f, .7f); return; }
            goi = i == 1; thay = Lam.Phong(d.le) != null; mon = new Lam.Mon { le = d.le, ngay = g.day, de = de, l = l }; if (goi) Lam.GoiLai(mon); else Lam.VePhong(mon);
            Lam.nhap = null; phase = 2; pt = 0; Noi(goi ? d.goi : d.ve, 99); Sfx.Play("select");
        }
        void Dong()
        {
            g.ui.minigame = null; string id = Lam.Id(d.le);
            g.ui.Toast(goi ? Lang.T("Gói xong rồi, ghé nhà người quen thì bấm Tặng món.") : string.Format(thay ? Lang.T("Đã thay {0} mới trong phòng.") : Lang.T("Đã đem {0} về phòng."), d.ngan) + (Room.Stored(id) ? Room.GiftNote(id) : ""));
            if (!Life.Today("lam")) { Life.Mark("lam"); Life.Soul(g, 1); }
            if (Le.Earn(g, Le.LAM, 2) == 0) Needs.Buff("vui"); LeKhu.Xong(g, "lam", false);
        }

        // ---------- chuột, ngón tay, phím ----------
        public void Key(int p)
        {
            if (phase == 2) { if (pt > 1) Dong(); return; }
            if (phase == 1) { if (pt > .3f) Chon(p >= 0 ? Mathf.Min(p, 2) : lua); return; }
            if (cam >= 0) return; if (p >= 0) { if (p < hinh.Length) { chon = p; Cham(p); } } else if (p == -2) Cham(chon); else Xong();
        }
        // cành đã cắm nào nằm dưới ngón tay: xét từ cành nằm trước ra sau
        int Trung(Vector2 p)
        {
            var x = Lam.Xep(l); int no = Pad.On ? 3 : 1, sx = Mathf.FloorToInt((p.x - X0) / Z), sy = Mathf.FloorToInt(p.y / Z);
            for (int k = x.Count - 1; k >= 0; k--)
            {
                var c = x[k]; var im = hinh[c.m]; var q = Lam.Goc(d, c); int ix = sx - (GIUA + c.x + q.x), iy = sy - (CHAN - d.mieng - c.y + q.y);
                for (int j = -no; j <= no; j++) for (int i = -no; i <= no; i++) { int a = ix + i, b = iy + j; if (a >= 0 && b >= 0 && a < im.w && b < im.h && im.px[b * im.w + (c.x < 0 ? im.w - 1 - a : a)].a > 0) return l.FindIndex(z => z.Equals(c)); }
            }
            return -1;
        }
        // thả ngay lúc này thì cành cắm vô đâu; null: ngoài bình
        Lam.Canh? Toi()
        {
            if (!keo) return tuKhay ? (Lam.Canh?)null : cu; var n = tay + lech; float x = (n.x - X0) / Z - GIUA, y = CHAN - d.mieng - n.y / Z;
            return Mathf.Abs(x) > d.r + 7 || y < -13 || y > d.cao + 13 ? (Lam.Canh?)null : Lam.Ep(d, cam, Mathf.RoundToInt(x), Mathf.RoundToInt(y));
        }
        void Tay(float dt)
        {
            if (testGiu) { Ve(Toi()); return; } if (Inp.Down(K.Esc)) { Thoi(); return; }
            var m = Inp.Mouse2; var p = new Vector2(m.x, m.y);
            if (cam < 0)
            {
                if (Inp.Down(K.Left)) { chon = (chon + hinh.Length - 1) % hinh.Length; Sfx.Play("click", .5f); } if (Inp.Down(K.Right)) { chon = (chon + 1) % hinh.Length; Sfx.Play("click", .5f); }
                if (Inp.Down(K.Down)) GoCuoi(); if (Inp.Down(K.Up)) DoiBinh(); if (!Inp.Click) return;
                if (NXONG.Contains(m)) { Xong(); return; } if (NGO.Contains(m)) { GoHet(); return; }
                for (int i = 0; i < o.Length; i++) if (o[i].Contains(m)) { Cam(i, p, GocKhay(i) - p); tuKhay = true; chon = i; return; }
                int k = Trung(p); if (k >= 0) { cu = l[k]; cuI = k; Cam(cu.m, p, Man(cu, d) - p); tuKhay = false; l.RemoveAt(k); return; }
                if (BINH.Contains(m)) DoiBinh(); return;
            }
            if (Inp.MouseHeld)
            {
                if (p.x > -900) tay = p; if (Vector2.Distance(tay, goc) > 5) keo = true;
                if (keo) lech = Vector2.MoveTowards(lech, new Vector2(0, Pad.On ? -18 : 6), dt * 300); // cầm ở cuống, bông nằm trên ngón tay
                Ve(Toi()); return;
            }
            var q = Toi(); int c = cam; cam = -1;
            if (!keo) { if (tuKhay) Cham(c); else { l.Insert(Mathf.Min(cuI, l.Count), cu); Ve(); } return; } // chạm rồi buông
            if (q == null || Day()) { Ve(); Sfx.Play("click", .5f, .8f); return; }                                // thả ra ngoài: bỏ lại vô khay
            Dat(q.Value);
        }
        void Cam(int i, Vector2 p, Vector2 le) { cam = i; tay = goc = p; lech = le; keo = false; Sfx.Play("click"); }

        // ---------- vẽ ----------
        static void Hinh(Canvas32 c, Img im, int x, int y, bool lat = false) { for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + (lat ? im.w - 1 - i : i)]; if (p.a > 0) c.Fill(x + i * Z, y + j * Z, Z, Z, p); } }
        // cành cầm trên tay: bông với một khúc cuống. (x, y): gốc cuống trên màn
        void CanhRoi(Canvas32 c, int m, Vector2 p, bool lat)
        {
            var im = hinh[m]; var g0 = Lam.Goc(d, new Lam.Canh { m = m, x = lat ? -1 : 0 }); int x = Mathf.RoundToInt(p.x) - 1, y = Mathf.RoundToInt(p.y) - 1; var mau = Lam.MauCuong(d, m);
            if (d.kieu == 0) for (int i = -1; i <= 1; i++) c.Fill(x + i * Z, y, Z, 8 * Z, mau[i == 0 ? 1 : 0]);
            Hinh(c, im, x + g0.x * Z, y + g0.y * Z, lat);
        }
        static bool Nut(Ui u, RectInt r, string s, bool sang, bool on = true) { GridShop.WoodBtn(u.c, r, on && (sang || Inp.Over(r))); u.c.TextOutlined(u.F10, s, r.x + r.width / 2, r.y + (r.height - 14) / 2, on ? Pal.White : Pal.ConcreteLight); return on && Inp.ClickIn(r); }

        public void Draw(Ui u, float dt)
        {
            var c = u.c; t += dt; pt += dt; if (noiT > 0) noiT -= dt;
            if (phase == 0) { Tay(dt); if (g.ui.minigame != this) return; }
            for (int i = bay.Count - 1; i >= 0; i--) if ((bay[i].t += dt / .3f) >= 1) { var b = bay[i]; bay.RemoveAt(i); Dat(b.toi); if (cam >= 0) Ve(Toi()); }

            // cảnh: góc công viên, dây cờ, cô bán bông với đứa nhỏ đứng coi, cái bàn
            c.Nen3(Mg.Hinh(Mg.BanNgay ? "lam-nen" : "lam-nen-dem"), -X0); string day = "fest/" + d.le + "-string"; if (Art.Has(day)) { var im = Art.Img(day); for (int i = 0; i * im.w < 214; i++) Hinh(c, im, X0 + i * im.w * Z, 9 * Z); }
            float vui = phase > 0 && pt < 1.4f ? Mathf.Abs(Mathf.Sin(pt * 7)) * 2 : 0; int nh = Mathf.RoundToInt(vui) * Z;
            TopView.Person(c, d.ai, TopView.DOWN, 1, X0 + 64 * Z, 49 * Z, Z); TopView.Person(c, d.be, TopView.DOWN, 1, X0 + 148 * Z, 50 * Z - nh, Z);
            var ban = Mg.Hinh("lam-ban-" + d.le); Hinh(c, ban, X0 + (GIUA - ban.w / 2) * Z, (93 - ban.h) * Z);

            if (phase < 2)
            {
                Hinh(c, anh, X0 + (GIUA - anh.w / 2) * Z, (CHAN - anh.h) * Z); TopView.Person(c, "shipper", TopView.RIGHT, 1, X0 + 13 * Z, 88 * Z, Z);
            }
            else // bước ra trước bàn, giơ bình bông lên
            {
                float di = Mathf.Clamp01(pt / .6f), len = Mathf.SmoothStep(0, 1, (pt - .6f) / .35f); int x = X0 + Mathf.RoundToInt(Mathf.Lerp(13, GIUA, di) * Z), chan = Mathf.RoundToInt(Mathf.Lerp(88, 108, di) * Z), y = Mathf.RoundToInt(Mathf.Lerp(CHAN * Z, 108 * Z - 26 * Z, len));
                if (len <= 0) Hinh(c, anh, X0 + (GIUA - anh.w / 2) * Z, y - anh.h * Z);
                TopView.Person(c, "shipper", di < 1 ? TopView.RIGHT : TopView.DOWN, di < 1 ? (int)(pt * 10) % 4 : 1, x, chan, Z); if (len > 0) Hinh(c, anh, X0 + (GIUA - anh.w / 2) * Z, y - anh.h * Z);
                if (len >= 1) for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + .4f, r = 64 + Mathf.Repeat(t * 26 + i * 9, 34); int e = i % 2 == 0 ? 6 : 3; c.Fill(X0 + GIUA * Z + (int)(Mathf.Cos(a) * r), 168 + (int)(Mathf.Sin(a) * r), e, e, i % 2 == 0 ? Pal.WallYLight : Pal.White); } // lấp lánh quanh bình
                if (pt > 4 || pt > 1 && Inp.Click) { Dong(); return; }
            }
            for (int i = la.Count - 1; i >= 0; i--) { var q = la[i]; q.t += dt; q.vy = Mathf.Min(46, q.vy + 150 * dt); q.x += (q.vx + Mathf.Sin(q.t * 6 + i) * 16) * dt; q.y += q.vy * dt; if (q.t > 1.3f || q.y > 74 * Z) { la.RemoveAt(i); continue; } c.Fill(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), Z, Z, q.c); }

            Mg.Bang(u, d.tua, phase < 2 ? string.Format(d.dem, l.Count, Lam.MAX) : null, false, 24);
            int ha = phase == 0 ? 0 : (int)(Mathf.Min(1, pt * 4) * 96);
            if (ha < 92) Khay(u, ha);
            if (phase == 1 && pt > .25f)
            {
                int co = Lam.Goi.Count; var ten = new[] { Lam.Phong(d.le) != null ? Lang.T("Thay món ở phòng") : Lang.T("Đem về phòng"), Lang.T("Gói đem tặng") + (co > 0 ? " (" + co + "/" + Lam.GIU + ")" : ""), d.tiep };
                if (Inp.Down(K.Left)) lua = (lua + 2) % 3; if (Inp.Down(K.Right)) lua = (lua + 1) % 3; bool esc = Inp.Down(K.Esc);
                for (int i = 0; i < 3; i++) if (Nut(u, new RectInt(83 + i * 162, 304, 150, 32), ten[i], !Pad.On && lua == i, i != 1 || co < Lam.GIU)) { Chon(i); return; }
                if (esc) Chon(2);
            }
            if (noiT > 0 && (phase != 2 || pt > .9f)) Mg.Loi(u, noi, X0 + 64 * Z, 22 * Z, 190, 6, 250);
            if (phase == 0 && l.Count == 0 && cam < 0 && bay.Count == 0) c.TextOutlined(u.F10, d.nhac, Ui.SW / 2, 230, Pal.White);
            foreach (var b in bay) { float q = Mathf.SmoothStep(0, 1, b.t); CanhRoi(c, b.m, Vector2.Lerp(b.tu, Man(b.toi, d), q) - new Vector2(0, Mathf.Sin(q * Mathf.PI) * 26), b.toi.x < 0); }
            if (cam >= 0 && Toi() == null) CanhRoi(c, cam, tay + lech, false);
        }
        // khay gỗ: mỗi thứ bông một ô, cành đang chọn bằng phím thì nhún nhẹ
        void Khay(Ui u, int ha)
        {
            var c = u.c; GridShop.Wood(c, 4, KHAY + ha, Ui.SW - 8, 88);
            for (int i = 0; i < o.Length; i++)
            {
                var r = o[i]; r.y += ha; GridShop.Slot(c, r, false); if (cam == i && tuKhay) continue; int nhun = !Pad.On && i == chon && cam < 0 ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4)) * 1.6f) * Z : 0;
                Hinh(c, hinh[i], r.x + (r.width - hinh[i].w * Z) / 2, r.yMax - 7 - hinh[i].h * Z - nhun);
            }
            var a = NXONG; a.y += ha; var b = NGO; b.y += ha; Nut(u, a, Pad.On ? Lang.T("Xong") : Lang.T("Xong (Enter)"), false); Nut(u, b, Lang.T("Gỡ hết"), false);
        }

        // ---------- chụp hình, bài tự thử ----------
        public void TestDat(int m, int x, int y) => Dat(Lam.Ep(d, m, x, y)); public void TestCam(int i, int x, int y) { Cam(i, new Vector2(x, y), new Vector2(0, 6)); tuKhay = keo = true; testGiu = true; } bool testGiu;
        public List<Lam.Canh> TestL => l; public int TestDe => de; public int TestPhase => phase; public Vector2 TestO(int i) => new Vector2(o[i].x + o[i].width / 2, o[i].y + 40); public Vector2 TestBong(int i) { var q = Lam.Goc(d, l[i]); return Man(l[i], d) + new Vector2(q.x + hinh[l[i].m].w / 2f, q.y + hinh[l[i].m].h / 2f) * Z; }
        public Vector2 TestTam => new Vector2(X0 + GIUA * Z, (CHAN - 8) * Z); public Vector2 TestMieng => new Vector2(X0 + GIUA * Z + 1, (CHAN - d.mieng) * Z); public RectInt TestXong => NXONG; public RectInt TestGo => NGO; public void TestBayHet() { foreach (var b in bay) b.t = 1; }
    }
}
