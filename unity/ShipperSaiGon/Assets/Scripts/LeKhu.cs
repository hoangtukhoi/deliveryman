// Khu chơi riêng của mỗi lễ một tuần và cuốn sổ chơi lễ (PLAN_LE.md mục 8), chỉ bản giờ thật.
// Mỗi lễ có một chỗ chơi chính, mở suốt đợt lễ cho mọi cấp (cắm trại: Hồ Trăng Rằm), có người đứng chơi, và một cuốn sổ tám việc nên thử.
// Làm việc nào thì sổ đánh dấu việc đó, không có hạn: chưa đủ thì năm sau chơi tiếp. Đủ tám việc được tấm hình chụp chung đem về treo phòng.
// Lưu trong Life: "so:<lễ>" mỗi việc một bit. Hình: art/src/make_le_khu_v23.py (props/so/<lễ>-<số>, props/room2-le-so-<lễ>, fest/kl-*).
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class LeKhu
    {
        public const int TAM = 8; // mỗi sổ tám việc

        public class Viec { public string id, ten, ta; }  // mã việc, tên ghi trong sổ, làm ở đâu làm sao
        public class So
        {
            public string le, cho, moi;                   // mã lễ, chỗ chơi chính (một câu trong sổ), câu báo lúc mở lễ
            public int map;                               // chỗ chơi chính nằm ở map nào
            public string hinh, ta, nut, coi, coi2;       // tấm hình thưởng: tên, lời tả, chữ trên nút với hai câu lúc bấm vô trong phòng
            public Viec[] v;
        }

        static Viec V(string id, string ten, string ta) => new Viec { id = id, ten = ten, ta = ta };
        static readonly Tr<So[]> _Tat = new Tr<So[]>(() => new[]
        {
            new So
            {
                le = "trai", map = 6, cho = Lang.T("Hồ Trăng Rằm mở suốt đợt này, ngày đêm gì cũng có tàu điện lên."), moi = Lang.T("Hồ Trăng Rằm mở suốt đợt cắm trại, đi tàu điện lên là tới."),
                hinh = Lang.T("Hình chụp ở trại"), ta = Lang.T("Mình với Tít ngồi cạnh đống lửa, chú Năm chụp giùm."), coi = Lang.T("Chú Năm bấm máy ngay lúc mình chưa kịp cười."), coi2 = Lang.T("Hình chụp gần đống lửa quá, coi lại còn nhớ nóng mặt."),
                v = new[]
                {
                    V("keo", Lang.T("Nướng kẹo dẻo"), Lang.T("Ngồi vô lửa trại bên hồ, ghim cục kẹo vô que rồi hơ.")),
                    V("hat", Lang.T("Hát bên lửa trại"), Lang.T("Ngồi quanh lửa, hát với cả trại một bài.")),
                    V("ke", Lang.T("Nghe chú Năm kể chuyện"), Lang.T("Sau 19h chú mới ra ngồi kể, ra lửa trại mà nghe.")),
                    V("xuong", Lang.T("Chèo xuồng"), Lang.T("Xuồng buộc ở cầu ván. Chèo một vòng rồi về cập bờ.")),
                    V("ca", Lang.T("Câu cá ở hồ"), Lang.T("Đứng trên cầu ván quăng câu, dính con gì cũng được.")),
                    V("cui", Lang.T("Lượm củi"), Lang.T("Hỏi chú Năm, chú đang cần người phụ.")),
                    V("leu", Lang.T("Ngủ lều"), Lang.T("Sau 20h ghé chú Năm thuê lều, ngủ lại một đêm.")),
                    V("lam", Lang.T("Làm bảng tên trại"), Lang.T("Bàn làm bảng kê ở bãi trại, công viên trong phố cũng có.")),
                }
            },
        });
        public static So[] Tat => _Tat.V;
        public static So Cua(string le) => Array.Find(Tat, s => s.le == le);
        /// <summary>sổ của lễ đang diễn ra; null là lễ không có sổ, hoặc ngoài mùa</summary>
        public static So Nay => Le.Live ? Cua(Season.Cur.key) : null;
        /// <summary>map i là chỗ chơi chính của lễ đang diễn ra: ai cũng tới được, khỏi cần đủ cấp</summary>
        public static bool Mo(int i) => i > 0 && Nay is So s && s.map == i;
        public static string Hinh(string le) => "le-so-" + le;

        // ---------- đánh dấu ----------
        static int Bit(So s) => Life.N("so:" + s.le);
        public static bool Co(So s, int i) => (Bit(s) >> i & 1) != 0;
        public static int Dem(So s) { int n = 0; for (int i = 0; i < TAM; i++) if (Co(s, i)) n++; return n; }

        /// <summary>vừa làm xong một việc. tro: việc này là trò chơi riêng của lễ, tính tem như chơi ở quầy</summary>
        public static void Xong(Game g, string id, bool tro = true)
        {
            var s = Nay; if (s == null) return;
            int i = Array.FindIndex(s.v, x => x.id == id); if (i < 0) return;
            if (tro) Le.Played(g, "k" + i);
            if (Co(s, i)) return;
            Life.Set("so:" + s.le, Bit(s) | 1 << i); int n = Dem(s);
            g.ui.Toast(string.Format(Lang.T("Sổ chơi: {0} ({1}/{2})"), s.v[i].ten, n, TAM));
            if (n < TAM || Town.Has(Hinh(s.le))) return;
            Town.furn.Add(Hinh(s.le)); Room.AutoPlace(Hinh(s.le)); Le.Cho(g, Le.STORY); Sfx.Play("win");
            g.ui.Notify(string.Format(Lang.T("Đủ tám việc trong sổ rồi! Tấm \"{0}\" đã treo trong phòng."), s.hinh) + Room.GiftNote(Hinh(s.le)));
        }

        // ---------- món đồ trong phòng (LeTem.Goods nối ở cuối: thêm sổ mới thì thêm vô cuối danh sách trên) ----------
        public static FurnDef[] Do() => Array.ConvertAll(Tat, s => new FurnDef { id = Hinh(s.le), name = s.hinh, desc = s.ta, wall = true });

        // ---------- trang sổ trong sạp, trong điện thoại (LeTem.Stall) ----------
        public static List<GridItem> Trang()
        {
            var l = new List<GridItem>(); var s = Nay; if (s == null) return l;
            for (int i = 0; i < s.v.Length; i++) { bool co = Co(s, i); l.Add(new GridItem { icon = "#so:" + s.le + "-" + i, name = s.v[i].ten, desc = s.v[i].ta, moc = co, under = co ? Lang.T("rồi") : null }); }
            return l;
        }
        static readonly Color32 Cream = new Color32(255, 238, 212, 255), Gone = new Color32(0xa3, 0x5a, 0x37, 255);
        /// <summary>khung bên phải: làm được mấy việc, tấm hình thưởng, chỗ chơi chính</summary>
        public static void Khung(Ui u, RectInt r, GridItem it)
        {
            var s = Nay; if (s == null) return;
            var c = u.c; int x = r.x + 14, w = r.width - 28, y = r.y + 34, n = Dem(s); bool du = n == TAM;
            c.TextOutlined(u.F12, Lang.T("Sổ chơi lễ"), r.x + 12, r.y + 6, Pal.White, 0); GridShop.Line(c, r.x + 8, r.y + 24, r.width - 16);
            foreach (var t in u.F10.Wrap(s.cho, w)) { c.TextOutlined(u.F10, t, x, y, Cream, 0); y += 14; }
            y += 5; c.Fill(x, y, w, 9, Pal.Outline); c.Fill(x + 1, y + 1, w - 2, 7, Gone); if (n > 0) c.Fill(x + 1, y + 1, (w - 2) * n / TAM, 7, Pal.Teal); y += 20;
            var im = Art.Img("props/room2-" + Hinh(s.le)); int cx = r.x + r.width / 2; c.Fill(cx - im.w - 8, y, im.w * 2 + 16, im.h * 2 + 14, Pal.A(Pal.Outline, 90)); // tường sau tấm hình
            TopView.Blit(c, im, cx, y + 7 + im.h * 2, 2); if (!du) c.Fill(cx - im.w + 6, y + 13, im.w * 2 - 12, im.h * 2 - 12, Pal.A(Pal.Outline, 120)); // chưa đủ thì lòng hình còn mờ
            y += im.h * 2 + 20; c.TextOutlined(u.F10, s.hinh, cx, y, du ? Pal.WallYLight : Pal.White, 1); y += 18;
            foreach (var q in new[] { du ? Lang.T("Đủ tám việc rồi, tấm hình đang ở trong phòng.") : Lang.T("Làm đủ tám việc thì được tấm hình này đem về treo phòng."), Le.Countdown() + ".", du ? null : Lang.T("Chưa làm hết thì năm sau làm tiếp.") })
                if (q != null) foreach (var t in u.F10.Wrap(q, w)) { if (y > r.yMax - 18) return; c.TextOutlined(u.F10, t, x, y, Cream, 0); y += 14; }
        }

        // ---------- người đứng chơi quanh khu ----------
        class Nguoi { public SpriteRenderer sr; public Sprite[] fr; public Vector2 at; public float h0, h1, noi, pha; public string[] cau; public int lan; }
        static readonly List<Nguoi> ng = new List<Nguoi>(); static float im; static World world;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ng.Clear(); im = 0; world = null; }

        static Transform goc; static Vector2 g0; // gốc đồ lễ của phố, góc khối công viên
        static Vector2 Cho(float x, float y) => g0 + new Vector2(x, y) * World.T;
        /// <summary>một người: đứng/ngồi kiểu nào, ở ô nào của công viên, từ mấy giờ tới mấy giờ, lâu lâu nói câu nào</summary>
        static void N(string ai, string dang, float x, float y, float h0, float h1, bool lat, params string[] cau)
        {
            string p = "anim/ped-" + ai + "-" + dang + "/f"; var fr = new List<Sprite>(); for (int i = 0; i < 6 && Art.Has(p + i); i++) fr.Add(Art.Spr(p + i, Art.Bottom)); if (fr.Count == 0) return;
            var n = new Nguoi { at = Cho(x, y), fr = fr.ToArray(), h0 = h0, h1 = h1, cau = cau, noi = 2 + ng.Count * 3, pha = ng.Count * 1.3f };
            n.sr = Art.SR("khu-" + ai, n.fr[0], n.at.x, n.at.y, Art.Sort(n.at.y), goc); n.sr.flipX = lat; n.sr.enabled = Ra(Game.I, n); ng.Add(n);
        }
        static SpriteRenderer Dat(string art, float x, float y) { if (!Art.Has(art)) return null; var p = Cho(x, y); return Art.SR("khu-do", Art.Spr(art, Art.Bottom), p.x, p.y, Art.Sort(p.y), goc); }
        static bool Ra(Game g, Nguoi n) => g.Hour % 24 >= n.h0 && g.Hour % 24 < n.h1 && !g.weather.Raining;

        /// <summary>gọi trong Season.Decorate, lúc dựng map hoặc treo lại</summary>
        public static void Build(World w, Transform root)
        {
            ng.Clear(); world = null; var s = Nay; var b = Season.Park(w); if (s == null || b == null || Maps.All[s.map] != w.map) return;
            world = w; im = 6; goc = root; g0 = new Vector2(b.ox, b.oy) * World.T;
            if (s.le == "trai") Trai();
        }
        // bãi trại bên hồ: Tít với cái nồi cơm điện, hai đứa nhỏ mê nước, ông Sáu câu cá; chiều tối thêm Duy ôm đàn với một chị ngồi quanh lửa
        static void Trai()
        {
            Dat("fest/kl-trai-noi", 9.5f, 13f);
            N("tit", "idle-down", 8.5f, 12.9f, 6, 21, false, Lang.T("Em đem nồi cơm điện lên mà ở đây không có ổ cắm anh ơi."), Lang.T("Tối nay em ngủ lều với tụi bạn, mẹ cho rồi đó!"));
            N("be", "idle-down", 12.4f, 8.7f, 7, 19, false, Lang.T("Nước mát ghê, mà cô hổng cho tụi con xuống tắm."), Lang.T("Hồi nãy con thấy con cá bự lắm, nó quẫy cái đùng luôn!"));
            N("nhoc", "idle-down", 13.4f, 8.9f, 7, 19, false, Lang.T("Con đếm được sáu cái lều rồi. Còn cái nào nữa hông chú?"));
            N("sau", "sit-side", 1.7f, 4.3f, 6, 18, false, Lang.T("Ngồi từ sáng tới giờ mới được hai con. Mà mát, thôi kệ."), Lang.T("Đi nhẹ thôi nghen con, cá nó nghe tiếng chân đó."));
            Dat("props/m7/fish_bucket_1", .9f, 4.5f);
            N("duy", "sit-side", 6.6f, 13.5f, 17, 24, true, Lang.T("Anh biết bài nào thì hát chung luôn nha."), Lang.T("Dây đàn em mới thay nên tiếng còn hơi gắt."));
            N("girl", "sit-down", 4.6f, 11.9f, 17, 24, false, Lang.T("Ngồi đây ấm ghê, khỏi muốn về luôn."));
            Dat("fest/nhac-dan", 7.6f, 13.4f);
        }

        public static void Tick(Game g)
        {
            if (world == null || g.world != world || ng.Count == 0) return;
            im -= Film.Dt;
            foreach (var n in ng)
            {
                if (n.sr == null) continue;
                bool on = Ra(g, n); if (n.sr.enabled != on) n.sr.enabled = on; if (!on) continue;
                n.sr.sprite = n.fr[Art.IdleF(n.fr.Length, n.pha)];
                if ((n.noi -= Film.Dt) > 0 || im > 0 || n.cau.Length == 0 || g.ui.minigame != null || g.ui.modal != null || Mathf.Abs(g.P.x - n.at.x) > 105 || Mathf.Abs(g.P.y - n.at.y) > 70) continue;
                n.noi = Random.Range(26f, 40f); im = 5; var q = n.at; g.ui.Say(() => q + new Vector2(0, -34), n.cau[n.lan++ % n.cau.Length]);
            }
        }
        /// <summary>bài tự thử, chụp hình: cho mọi người nói sớm, đếm người đang đứng ngoài khu</summary>
        public static int TestNguoi { get { int n = 0; foreach (var x in ng) if (x.sr != null && x.sr.enabled) n++; return n; } }
    }
}
