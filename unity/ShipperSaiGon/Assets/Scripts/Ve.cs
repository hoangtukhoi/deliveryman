// Bản 2.1 đợt 2: vẽ tranh, viết bảng, cào vườn đá (chỉ bản giờ thật, mở từ Toys.cs).
//   Giá vẽ (ve-gia, ve-dodang): tranh 24x16 ô, 32 màu, 8 bức. Vẽ xong đóng khung treo lên tường: "tranh-ve-1".."tranh-ve-8" là đồ treo tường bình thường, kê hay cất đều được.
//     Hai bức Nhật vẽ dở kẹp sẵn trên giá, vẽ tiếp rồi treo lên thì Nhật nhắn (mỗi bức một lần).
//   Bảng phấn (truong-bang): 20x10 ô, năm màu phấn. Vườn đá (tra-vuonda): cào cát 26x30 ô, sáng sáng có khi mèo đi ngang để lại dấu chân.
//   Vẽ gì thì món đồ trong phòng hiện đúng cái đó (Live, Art.Put): cùng cỡ điểm ảnh với phòng.
// Hình: art/src/make_ve_v21.py (khung, giá trống, nét phác, hai bức vẽ dở: cắt từ LimeZu).
// Lưu: SaveData.ve = 8 tranh + bảng + vườn đá, mỗi ô một chữ. Life: "ve_at:<giá>" giá đang kẹp bức nào (+1), "ve_s:<giá>" bức vẽ dở của Nhật nằm ô nào (+1),
//   "ve_ok:<giá>" 1 = chờ Nhật nhắn, 2 = nhắn rồi, "ve_d<i>" ngày treo, "ve_n" đã treo mấy lần, "cat_ngay" ngày coi dấu chân mèo,
//   "ve_c:<khách>" khách đã khen tranh trên tường, "ve_g:<khách>" 1 = mới được tặng tranh, 2 = đã kể treo ở đâu. Tranh đã tặng nằm ở cuối SaveData.ve: "<khách>|<ngày>|<tranh>".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class PaintScreen
    {
        public static readonly string[] Ids = { "ve-gia", "ve-dodang", "truong-bang", "tra-vuonda" };
        public static string Verb(string id) => id == "tra-vuonda" ? Lang.T("Cào cát") : id == "truong-bang" ? Lang.T("Viết bảng") : Lang.T("Vẽ tranh");
        public static void Open(Game g, string id) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = id == "tra-vuonda" ? new SandScreen(g) : id == "truong-bang" ? new ChalkScreen(g) : (IMinigame)new EaselScreen(g, id); }
    }

    /// <summary>mọi thứ người chơi vẽ: tranh, bảng phấn, vườn đá</summary>
    public static class Gallery
    {
        public const int N = 8, W = 24, H = 16, BW = 20, BH = 10, BX = 6, BY = 3, SW = 26, SH = 30, SX = 3, SY = 5;
        public const byte NO = 255; // ô chưa vẽ
        public class Pic
        {
            public byte[] px = Blank(W * H); public int frame, title;
            public float Filled { get { int n = 0; foreach (var b in px) if (b != NO) n++; return n / (float)px.Length; } }
            public bool Empty => Filled == 0;
        }
        public static Pic[] all = Fresh();
        public class Gift { public string who; public int day; public Pic pic; }
        public static readonly List<Gift> given = new List<Gift>(); // tranh đã tặng khách ghé phòng
        public static byte[] board, sand; // null: chưa đụng tới, giữ y hình LimeZu
        static readonly string[] Easels = { "ve-gia", "ve-dodang" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all = Fresh(); board = sand = sand0 = null; colors = null; given.Clear(); }
        static Pic[] Fresh() { var a = new Pic[N]; for (int i = 0; i < N; i++) a[i] = new Pic(); return a; }
        public static byte[] Blank(int n) { var a = new byte[n]; for (int i = 0; i < n; i++) a[i] = NO; return a; }
        static Color32 C(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        static Color32[] colors;
        /// <summary>32 màu của bảng màu, props/mau21</summary>
        public static Color32[] Colors { get { if (colors == null) { colors = new Color32[32]; Array.Copy(Art.Img("props/mau21").px, colors, 32); } return colors; } }
        public static readonly Color32 Cloth = C(0xfdfcfd);

        // ---------- tên tranh, tên món đồ ----------
        static readonly Tr<string[]> _Titles = new Tr<string[]>(() => new[]
        {
            Lang.T("Không đề"), Lang.T("Đồi của Nhật"), Lang.T("Cô bán bông"), Lang.T("Mèo nhà mình"), Lang.T("Chiều trong hẻm"), Lang.T("Mưa đầu mùa"), Lang.T("Biển bữa đó"), Lang.T("Vẽ lúc đói"),
            Lang.T("Ba giờ sáng"), Lang.T("Đèn đỏ 90 giây"), Lang.T("Quán quen"), Lang.T("Tặng Dì Nga"), Lang.T("Vẽ đại"), Lang.T("Hổng giống lắm"), Lang.T("Ngày được nghỉ"), Lang.T("Bí mật"),
        });
        public static int TitleN => _Titles.V.Length;
        public static string Title(int i) => Title(all[i]);
        public static string Title(Pic p) => _Titles.V[Mathf.Clamp(p.title, 0, TitleN - 1)];
        public static string Id(int i) => "tranh-ve-" + (i + 1);
        public static int IndexOf(string id) => id != null && id.StartsWith("tranh-ve-") && int.TryParse(id.Substring(9), out int k) ? k - 1 : -1;
        static string Name(int i) => Lang.T("Tranh: ") + Title(i);
        static string Desc(int i) => string.Format(Lang.T("Mình vẽ, treo lên từ ngày phố thứ {0}."), Mathf.Max(1, Life.N("ve_d" + i)));
        /// <summary>tám món đồ treo tường, thêm vô Town.All (Market.With)</summary>
        public static List<FurnDef> Defs()
        {
            int[] x = { 195, 93, 447, 543, 195, 93, 447, 543 }; var l = new List<FurnDef>();
            for (int i = 0; i < N; i++) l.Add(new FurnDef { id = Id(i), gift = true, wall = true, name = Name(i), desc = Desc(i), x = x[i], y = 102 });
            return l;
        }
        static void Names() { for (int i = 0; i < N; i++) { var f = Town.Def(Id(i)); if (f != null) { f.name = Name(i); f.desc = Desc(i); } } }

        // ---------- hình đang vẽ hiện lên món đồ trong phòng ----------
        static readonly (int w, int h, int x, int y)[] Fr = { (28, 20, 2, 2), (32, 27, 4, 6), (32, 27, 4, 6), (32, 26, 4, 5) }; // bốn kiểu khung trong props/khung21: cỡ khung, góc lòng khung
        public static int Frames => Fr.Length;
        static readonly Tr<string[]> _FrameNames = new Tr<string[]>(() => new[] { Lang.T("nẹp gỗ"), Lang.T("gỗ dày"), Lang.T("vàng cũ"), Lang.T("chạm hoa") });
        public static string FrameName(int f) => _FrameNames.V[f];
        static Img Copy(string path, int x, int y, int w, int h) => Art.Img(path).Sub(x, y, w, h);
        static void Lay(Img o, byte[] px, int w, int h, int x, int y, Func<byte, Color32> col, Color32? bare = null)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { byte v = px[j * w + i]; if (v != NO) o.px[(y + j) * o.w + x + i] = col(v); else if (bare != null) o.px[(y + j) * o.w + x + i] = bare.Value; }
        }
        public static Img Framed(int i) => Framed(all[i]);
        public static Img Framed(Pic p) { var f = Fr[p.frame]; var o = Copy("props/khung21", p.frame * 40, 0, f.w, f.h); Lay(o, p.px, W, H, f.x, f.y, v => Colors[v], Cloth); return o; }
        static Img Easel(int i) { var o = Copy("props/gia-ve21", 0, 0, 26, 34); if (!Hung(i)) Lay(o, all[i].px, W, H, 1, 7, v => Colors[v]); return o; }
        static Img Board() { var o = Copy("props/room2-truong-bang", 0, 0, 32, 24); Lay(o, board, BW, BH, BX, BY, v => Colors[v]); return o; }
        public static Img Garden() { var o = Copy("props/room2-tra-vuonda", 0, 0, 32, 39); if (sand != null) Lay(o, sand, SW, SH, SX, SY, v => Tone[v]); return o; }

        /// <summary>món này đang có hình người chơi vẽ thì dùng hình nào; null: hình gốc</summary>
        public static string Live(string id)
        {
            if (id.StartsWith("le-lam-")) return Lam.Live(id); // bình bông tự cắm (LamDo.cs)
            if (id == "be-ca") return Toys.On && Art.Has("props/be-ca-trong") ? "props/be-ca-trong" : null; // cá vàng lội được (HoCa.cs)
            bool on = id == "truong-bang" ? board != null : id == "tra-vuonda" ? sand != null : (id == "ve-gia" || id == "ve-dodang") && Life.N("ve_at:" + id) > 0;
            return on && Art.Has("props/ve-live-" + id) ? "props/ve-live-" + id : null;
        }
        /// <summary>vẽ xong, treo, gỡ, mở bản lưu: dựng lại hình trong phòng</summary>
        public static void Refresh()
        {
            for (int i = 0; i < N; i++) if (Hung(i)) Art.Put("props/room2-" + Id(i), Framed(i));
            foreach (var e in Easels) { int k = Life.N("ve_at:" + e) - 1; if (k >= 0 && k < N) Art.Put("props/ve-live-" + e, Easel(k)); }
            if (board != null) Art.Put("props/ve-live-truong-bang", Board());
            if (sand != null) Art.Put("props/ve-live-tra-vuonda", Garden());
            Names(); Life.Touch();
        }

        // ---------- treo, gỡ ----------
        public static bool Hung(int i) => Town.Has(Id(i));
        public static int HungN { get { int n = 0; for (int i = 0; i < N; i++) if (Hung(i)) n++; return n; } }
        static void Forget(int i) { foreach (var k in new[] { "fx:", "fy:", "rm:", "fz:", "xt:" }) Life.Del(k + Id(i)); }
        public static bool Hang(Game g, int i)
        {
            if (all[i].Empty || Hung(i)) return false;
            Forget(i); Life.Set("ve_d" + i, g.day); Town.furn.Add(Id(i)); Refresh(); Room.AutoPlace(Id(i));
            if (Life.Add("ve_n") == 1) Life.Soul(g, 1);
            foreach (var e in Easels) if (Life.N("ve_s:" + e) == i + 1 && Life.N("ve_ok:" + e) == 0 && all[i].Filled > .6f) Life.Set("ve_ok:" + e, 1);
            return true;
        }
        public static void TakeDown(int i) { Town.furn.Remove(Id(i)); Forget(i); Refresh(); }

        // ---------- tặng khách ghé phòng (Guests.cs) ----------
        // mỗi người một bức: câu lúc nhận, câu lần sau ghé kể treo ở đâu
        static readonly Tr<Dictionary<string, (string now, string later)>> _Say = new Tr<Dictionary<string, (string, string)>>(() => new Dictionary<string, (string, string)>
        {
            { "nga", (Lang.T("Con vẽ thiệt hả? Đưa dì, để dì đi kiếm cây đinh liền."), Lang.T("Bức con cho dì treo kế bảng nội quy. Người ta đứng coi tranh không à, nội quy có ai đọc đâu.")) },
            { "sau", (Lang.T("Cho ông thiệt hả con? Đó giờ có ai tặng tranh cho ông đâu."), Lang.T("Bức tranh ông để ngay đầu giường. Sáng dậy đeo kiếng vô là ngó nó trước.")) },
            { "ut", (Lang.T("Trời, khéo dữ. Cô đem ra sạp treo cho bà con coi với."), Lang.T("Có bà khách hỏi mua bức tranh của con, trả hai trăm ngàn lận. Cô không bán đâu.")) },
            { "duy", (Lang.T("Cho em hả? Vậy ban nhạc em có hình bìa rồi nha."), Lang.T("Em dán tranh của anh lên thùng đàn rồi. Bữa diễn có người xin chụp hình cái thùng, hổng ai xin chụp em.")) },
            { "long", (Lang.T("Ông biết vẽ luôn hả? Giấu kỹ dữ."), Lang.T("Tranh ông tui treo trong phòng, che đúng cái lỗ thủng trên vách. Vừa khít luôn.")) },
            { "thao", (Lang.T("Em vẽ tặng chị thiệt hả? Mai chị đem lên công ty để ngay bàn."), Lang.T("Sếp đi ngang bàn chị, đứng ngó bức tranh cả phút rồi hỏi mua ở đâu. Chị nói hàng đặt riêng.")) },
            { "my", (Lang.T("Dễ thương quá! Em đem về ký túc xá khoe liền."), Lang.T("Phòng em bốn đứa, đứa nào cũng đòi treo tranh của anh bên giường mình. Giờ tụi em chia mỗi đứa một tuần.")) },
            { "phuc", (Lang.T("Màu mạnh tay ghê. Cho anh hả? Anh xin nha."), Lang.T("Anh tính chụp lại bức tranh của em mà chụp kiểu gì cũng không đẹp bằng ở ngoài. Thôi anh treo luôn.")) },
            { "rau", (Lang.T("Vẽ cho chú hả? Khoan, để chú rửa tay đã, còn mùi cá."), Lang.T("Chú treo tranh của con trong chòi câu. Mấy ông bạn chú ngồi cãi nhau coi con vẽ cái gì, quên giựt cần luôn.")) },
            { "coba", (Lang.T("Cho cô thiệt hả con? Để cô gói lại, ra đường mưa ướt thì uổng."), Lang.T("Tranh của con cô kẹp sau xấp vé số. Có khách đứng coi một hồi rồi mua giùm cô hai tờ luôn.")) },
            { "tit", (Lang.T("Anh vẽ hả? Vẽ được khủng long hông? Thôi kệ, em lấy!"), Lang.T("Tranh của anh em treo trong nhà cây. Đứa nào muốn vô coi phải đưa em một cục kẹo.")) },
            { "tu", (Lang.T("Tặng anh hả? Để coi anh cầm được hông. Được nè!"), Lang.T("Tranh em cho anh treo ở biệt thự Bà Bảy. Mấy ông ma đi ngang nói dạo này nhà sáng sủa hẳn.")) },
            { "leu", (Lang.T("Chú ở lều mà cũng có người tặng tranh. Rồi, để chú kiếm chỗ treo."), Lang.T("Lều không có vách nên chú treo tranh lên cành thông. Sương xuống thì đem vô, sáng treo ra lại.")) },
            { "noel", (Lang.T("Hô hô, ông đi phát quà hoài, nay mới có người phát lại cho ông."), Lang.T("Bức tranh con cho, ông cất trong bao quà, xém nữa phát nhầm cho nhà người ta. May mà ngó lại.")) },
            { "batu", (Lang.T("Mắt bà kém rồi mà còn thấy đẹp. Vậy là đẹp thiệt đó con."), Lang.T("Bà treo tranh của con kế bên hình ông nhà đó. Tối ngồi nghe cải lương, ngó lên thấy cũng vui.")) },
            { "bena", (Lang.T("Chú vẽ cho con hả! Con chấm mười điểm, trừ một điểm vì tô lem."), Lang.T("Con đem tranh của chú vô lớp, cô khen quá trời. Con nói của bạn thân con vẽ đó.")) },
            { "lan", (Lang.T("Cho tui hả? Coi chừng tui làm bài thơ tặng lại anh đó."), Lang.T("Tui lấy bức tranh của anh làm bìa tập thơ in thử. In có hai cuốn, anh một cuốn, tui một cuốn.")) },
            { "nam", (Lang.T("Đẹp đó con. Bữa nào vẽ cho Đại Ca một bức nữa nghen."), Lang.T("Tranh của con chú treo trước chuồng gà. Đại Ca đứng ngó một hồi rồi gáy một tràng, chắc là khen.")) },
            { "mai", (Lang.T("Đẹp rồi em, khỏi sửa gì hết. Phải chi khách chị cũng nói vậy."), Lang.T("Chị treo tranh em ngay bàn làm việc. Khách gọi video thấy, hỏi ai vẽ đẹp vậy đó.")) },
        });
        static readonly Tr<Dictionary<string, string>> _Praise = new Tr<Dictionary<string, string>>(() => new Dictionary<string, string>
        {
            { "duy", Lang.T("Ủa, tranh kia anh tự vẽ hả? Vậy mà em tưởng anh mua.") }, { "my", Lang.T("Ủa, tranh kia anh tự vẽ hả? Vậy mà em tưởng anh mua.") }, { "long", Lang.T("Tranh kia ông vẽ hả? Tui ngó nãy giờ, cũng có nét đó.") },
            { "lan", Lang.T("Bức kia anh vẽ hả? Nhìn cũng có hồn đó.") }, { "thao", Lang.T("Bức trên tường em vẽ hả? Đẹp đó chớ.") }, { "phuc", Lang.T("Bức trên tường em vẽ hả? Đẹp đó chớ.") }, { "mai", Lang.T("Bức trên tường em vẽ hả? Đẹp đó chớ.") },
            { "tit", Lang.T("Bức đó anh vẽ hả? Em vẽ đẹp hơn. Mà của anh cũng được.") }, { "bena", Lang.T("Chú vẽ hả chú? Chỗ này tô lem ra ngoài nè, mà con thích.") }, { "tu", Lang.T("Có tranh mới hả em? Hồi xưa phòng này treo có mỗi cái áo mưa.") },
        });
        /// <summary>khách mở lời chuyện tranh: kể bức được tặng treo ở đâu, hoặc khen bức trên tường (mỗi chuyện một lần). null: không có gì để nói</summary>
        public static string GuestLine(string who)
        {
            if (Life.N("ve_g:" + who) == 1 && _Say.V.TryGetValue(who, out var s)) { Life.Set("ve_g:" + who, 2); return s.later; }
            if (HungN == 0 || Life.N("ve_c:" + who) > 0 || Life.N("ve_g:" + who) > 0) return null;
            bool here = false; for (int i = 0; i < N; i++) here |= Room.Here(Id(i)); if (!here) return null; // khách ngồi phòng chính, thấy tranh phòng chính thôi
            Life.Set("ve_c:" + who, 1); return _Praise.V.TryGetValue(who, out var p) ? p : Lang.T("Tranh trên tường là con vẽ đó hả? Ngó vui con mắt ghê.");
        }
        public static string GiftLine(string who) => _Say.V.TryGetValue(who, out var s) ? Life.N("ve_g:" + who) == 2 ? s.later : s.now : "";
        public static bool CanGive(string who) { if (!RealTime.On || Life.N("ve_g:" + who) > 0 || !_Say.V.ContainsKey(who)) return false; foreach (var p in all) if (!p.Empty) return true; return false; }
        public static void Give(Game g, int i, string who)
        {
            given.Add(new Gift { who = who, day = g.day, pic = all[i] }); foreach (var e in Easels) if (Life.N("ve_s:" + e) == i + 1) Life.Set("ve_s:" + e, 99);
            if (Hung(i)) { Town.furn.Remove(Id(i)); Forget(i); } all[i] = new Pic(); Life.Set("ve_g:" + who, 1); Life.Soul(g, 1); Refresh();
        }

        // ---------- giá nào kẹp bức nào ----------
        static int Spare { get { for (int i = 0; i < N; i++) if (all[i].Empty && !Hung(i)) return i; return -1; } }
        public static int SlotOf(string easel)
        {
            int k = Life.N("ve_at:" + easel) - 1;
            if (Life.N("ve_s:" + easel) == 0) // lần đầu mở giá này: còn kẹp bức Nhật vẽ dở
            {
                int row = easel == "ve-gia" ? 0 : 1, want = all[row].Empty && !Hung(row) ? row : Spare;
                if (want >= 0)
                {
                    var im = Art.Img("props/ve-goc21"); for (int j = 0; j < W * H; j++) { var p = im.px[row * W * H + j]; all[want].px[j] = p.a == 0 ? NO : (byte)Array.FindIndex(Colors, z => z.r == p.r && z.g == p.g && z.b == p.b); }
                    all[want].title = row + 1; Life.Set("ve_s:" + easel, want + 1); k = want;
                }
            }
            else if (k >= 0 && Hung(k) && Spare >= 0) k = Spare; // bức trước treo rồi: kẹp giấy mới
            k = Mathf.Clamp(k, 0, N - 1); Hold(easel, k); return k;
        }
        public static void Hold(string easel, int i) { Life.Set("ve_at:" + easel, i + 1); Refresh(); }
        /// <summary>bức này Nhật vẽ dở để lại: 1 đồi, 2 cô bán bông, 0 không phải</summary>
        public static int FromNhat(int i) { for (int e = 0; e < 2; e++) if (Life.N("ve_s:" + Easels[e]) == i + 1) return e + 1; return 0; }

        // ---------- vườn đá ----------
        public static readonly Color32[] Tone = { C(0xbccdd7), C(0xadb6bd), C(0x96a2b2), C(0x808c9c), C(0x7a8594) }; // năm màu cát trong hình LimeZu, sáng tới tối
        static byte[] sand0;
        /// <summary>cát y như hình LimeZu; NO: đá, rêu, bóng đá</summary>
        public static byte[] Sand0
        {
            get
            {
                if (sand0 != null) return sand0; var im = Art.Img("props/room2-tra-vuonda"); sand0 = Blank(SW * SH);
                for (int y = 0; y < SH; y++) for (int x = 0; x < SW; x++) { var p = im.Get(x + SX, y + SY); int k = Array.FindIndex(Tone, z => z.r == p.r && z.g == p.g && z.b == p.b); if (k >= 0) sand0[y * SW + x] = (byte)k; }
                return sand0;
            }
        }
        public static bool IsSand(int x, int y) => x >= 0 && y >= 0 && x < SW && y < SH && Sand0[y * SW + x] != NO;
        /// <summary>một hàng dấu chân mèo băng ngang: đệm 2x2, bốn ngón phía trước</summary>
        public static void Paws(int seed)
        {
            if (sand == null) sand = (byte[])Sand0.Clone(); var r = new System.Random(seed);
            void Dot(int x, int y) { if (IsSand(x, y)) sand[y * SW + x] = 4; }
            void Soft(int x, int y) { if (IsSand(x, y)) sand[y * SW + x] = 1; }
            float px = 0, py = 6 + r.Next(16), vy = (float)r.NextDouble() * .7f - .35f; int side = 1;
            for (int n = 0; px < SW && n < 8; n++, side = -side)
            {
                int x = Mathf.RoundToInt(px), y = Mathf.RoundToInt(py + side * 2.6f); for (int j = -2; j <= 3; j++) for (int i = -1; i <= 4; i++) Soft(x + i, y + j);
                Dot(x, y); Dot(x + 1, y); Dot(x, y + 1); Dot(x + 1, y + 1); Dot(x + 2, y - 1); Dot(x + 3, y); Dot(x + 3, y + 1); Dot(x + 2, y + 2); px += 5.2f; py = Mathf.Clamp(py + vy * 5.2f, 5, SH - 7);
            }
        }

        // gọi mỗi khung lúc ở trong phòng (Toys.Tick)
        static float wait;
        public static void Tick(Game g, float dt)
        {
            if ((wait -= dt) > 0) return; wait = 1;
            foreach (var e in Easels) if (Life.N("ve_ok:" + e) == 1 && g.ui.minigame == null && g.ui.modal == null)
            {
                Life.Set("ve_ok:" + e, 2);
                g.ui.Notify(e == "ve-gia" ? Lang.T("Anh vẽ xong bức đồi của em rồi hả? Em để dở hai năm mà không biết vẽ gì tiếp. Coi hình anh gửi thấy đẹp ghê.")
                    : Lang.T("Anh ơi em gặp lại cô bán bông rồi! Em đưa cô coi hình bức anh vẽ tiếp, cô cười quá trời, nói ngoài đời cô đẹp hơn."), "Nhật");
                return;
            }
            if (Life.N("cat_ngay", -1) == g.day) return;
            var it = Room.Items().Find(z => z.key == "tra-vuonda"); if (it == null) return;
            Life.Set("cat_ngay", g.day);
            if (!RoomCats.First(out _) || Life.N("xt:tra-vuonda") == 0 || (g.day * 7919 + 13) % 100 >= 35) return;
            Paws(g.day); Refresh(); Life.Set("cat_chan", g.day);
        }

        // ---------- lưu ----------
        static string Str(byte[] px) { var c = new char[px.Length]; for (int i = 0; i < c.Length; i++) c[i] = px[i] == NO ? '.' : (char)('0' + px[i]); return new string(c); }
        static byte[] Un(string s, int at, int n, int max)
        {
            if (s == null || s.Length < at + n) return null; var a = new byte[n];
            for (int i = 0; i < n; i++) { int v = s[at + i] - '0'; a[i] = v < 0 || v >= max ? NO : (byte)v; }
            return a;
        }
        public static void Export(SaveData s)
        {
            var l = new List<string>(); bool any = board != null || sand != null;
            foreach (var p in all) { bool e = p.Empty && p.frame == 0 && p.title == 0; any |= !e; l.Add(e ? "" : "" + (char)('0' + p.frame) + (char)('A' + p.title) + Str(p.px)); }
            l.Add(board == null ? "" : Str(board)); l.Add(sand == null ? "" : Str(sand)); foreach (var t in given) l.Add(t.who + "|" + t.day + "|" + (char)('0' + t.pic.frame) + (char)('A' + t.pic.title) + Str(t.pic.px));
            s.ve = any || given.Count > 0 ? l : null;
        }
        public static void Import(SaveData s)
        {
            all = Fresh(); board = sand = null; given.Clear(); var l = s?.ve; string At(int i) => l != null && i < l.Count ? l[i] : null;
            Pic One(string t) { var px = Un(t, 2, W * H, 32); return px == null ? null : new Pic { px = px, frame = Mathf.Clamp(t[0] - '0', 0, Fr.Length - 1), title = Mathf.Clamp(t[1] - 'A', 0, TitleN - 1) }; }
            for (int i = 0; i < N; i++) all[i] = One(At(i)) ?? all[i];
            for (int i = N + 2; l != null && i < l.Count; i++) { var a = (l[i] ?? "").Split('|'); if (a.Length != 3 || !int.TryParse(a[1], out int d)) continue; var p = One(a[2]); if (p != null) given.Add(new Gift { who = a[0], day = d, pic = p }); }
            board = Un(At(N), 0, BW * BH, 32); sand = Un(At(N + 1), 0, SW * SH, Tone.Length);
            if (sand != null) for (int i = 0; i < sand.Length; i++) if (Sand0[i] == NO) sand[i] = NO; else if (sand[i] == NO) sand[i] = Sand0[i]; // hình gốc có đổi thì đá vẫn là đá
            Refresh();
        }
        public static void Reset() => Import(null);
    }

    /// <summary>tấm vẽ từng ô: cọ, đổ màu, tẩy, lấy màu, hoàn tác. Chuột, ngón tay kéo; bàn phím thì mũi tên với phím cách</summary>
    public abstract class PixelPad : IMinigame, IPadBook
    {
        protected const int PEN = 0, FILL = 1, ERASE = 2, PICK = 3;
        protected readonly Game g; protected readonly string id; protected int frames; protected float T;
        protected int W, H, Z, X0, Y0, tool; protected byte color; protected bool big, stamped;
        readonly List<byte[]> undo = new List<byte[]>(), redo = new List<byte[]>();
        Vector2Int at, last, mouse; bool kb, stroke, kbStroke, gap; float rep; string say; float sayT;
        protected PixelPad(Game g, string id) { this.g = g; this.id = id; var it = Room.Items().Find(z => z.key == id); if (it != null) RoomCats.Watch(it.Pos, 900, 4); }

        protected abstract byte[] Px { get; }
        protected abstract Color32 Bare(int x, int y);
        protected abstract string Hint { get; }
        public abstract void Draw(Ui u, float dt);
        public virtual void Key(int n) { }
        protected virtual void Leaving() { }
        protected void Close() { Sfx.Play("click"); Leaving(); Gallery.Refresh(); g.ui.minigame = null; g.home?.Refresh(); RoomCats.Unwatch(); }
        protected void Say(string s) { say = s; sayT = 6; }

        protected bool Begin(Ui u, float dt, string right, out Vector2Int ms, out bool click)
        {
            frames++; T += dt; sayT -= dt; g.home?.Idle(dt); ms = Inp.Mouse2; click = frames > 2 && Inp.Click; var c = u.c;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return false; }
            if (Inp.Raw(KeyCode.Z)) Undo(); else if (Inp.Raw(KeyCode.Y)) Redo();
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Town.Def(id)?.name ?? "", 38, 14, Pal.White, 0); c.TextOutlined(u.F10, right, 602, 16, Pal.WallYLight, 2);
            return true;
        }
        protected static bool Btn(Ui u, Canvas32 c, RectInt r, string s, bool on, Vector2Int ms, bool click)
        {
            bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv || on); c.TextOutlined(u.F10, u.Fit(u.F10, s, r.width - 4), r.x + r.width / 2, r.y + (r.height - 14) / 2, on ? Pal.WallYLight : Pal.White, 1); return click && hv;
        }
        /// <summary>mẩu giấy hai dòng dưới đáy, chừa chỗ nút Đóng tròn của điện thoại</summary>
        protected void Note(Ui u, Canvas32 c, int y = 308)
        {
            c.Fill(34, y, 548, 36, Pal.Outline); c.Fill(35, y + 1, 546, 34, MarketUi.Paper);
            var ls = u.F10.Wrap(sayT > 0 ? say : Hint, 530); int n = Mathf.Min(2, ls.Count);
            for (int i = 0; i < n; i++) c.Text(u.F10, ls[i], 43, y + (n == 1 ? 11 : 4) + i * 14, Pal.Outline, 0);
        }

        // ---------- tấm vẽ ----------
        protected void Sheet(Canvas32 c)
        {
            c.Fill(X0 - 2, Y0 - 2, W * Z + 4, H * Z + 4, Pal.Outline); var px = Px;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                byte v = px[y * W + x]; int sx = X0 + x * Z, sy = Y0 + y * Z; if (v != Gallery.NO) { c.Fill(sx, sy, Z, Z, Gallery.Colors[v]); continue; }
                var b = Bare(x, y); var l = new Color32((byte)(b.r * 15 / 16), (byte)(b.g * 15 / 16), (byte)(b.b * 15 / 16), 255); // ô trống có đường kẻ mờ cho dễ canh
                c.Fill(sx, sy, Z - 1, Z - 1, b); c.Fill(sx + Z - 1, sy, 1, Z, l); c.Fill(sx, sy + Z - 1, Z - 1, 1, l);
            }
        }
        bool Cell(Vector2Int m, out Vector2Int p) { p = new Vector2Int(Mathf.FloorToInt((m.x - X0) / (float)Z), Mathf.FloorToInt((m.y - Y0) / (float)Z)); return p.x >= 0 && p.y >= 0 && p.x < W && p.y < H; }
        int Size => big && (tool == PEN || tool == ERASE) ? 2 : 1;
        protected void Cursor(Canvas32 c, Vector2Int ms)
        {
            Vector2Int p; if (kb) p = at; else if (!Cell(ms, out p) || Pad.On && !stroke) return;
            int s = Mathf.Min(Size, W - p.x) * Z, h = Mathf.Min(Size, H - p.y) * Z, x = X0 + p.x * Z, y = Y0 + p.y * Z;
            void Box(int o, Color32 k) { c.Fill(x - o, y - o, s + 2 * o, 1, k); c.Fill(x - o, y + h - 1 + o, s + 2 * o, 1, k); c.Fill(x - o, y - o, 1, h + 2 * o, k); c.Fill(x + s - 1 + o, y - o, 1, h + 2 * o, k); }
            Box(1, Pal.Outline); Box(0, Pal.White);
        }
        /// <summary>chuột, ngón tay, bàn phím trên tấm vẽ; true nếu cú bấm này trúng tấm vẽ</summary>
        protected bool Brush(float dt, Vector2Int ms, bool click)
        {
            bool inn = Cell(ms, out var p); if (inn && ms != mouse) kb = false; mouse = ms;
            if (click && inn) { at = p; Press(p); }
            else if (stroke && Inp.MouseHeld)
            {
                if (inn) { if (gap) { last = p; gap = false; Dot(p); } else Line(last, p); last = at = p; }
                else if (!gap && ms.x > -900) { Line(last, new Vector2Int(Mathf.Clamp(p.x, 0, W - 1), Mathf.Clamp(p.y, 0, H - 1))); gap = true; } // kéo ra ngoài mép: vẽ tới mép rồi thôi
            }
            else if (stroke) stroke = false;
            int dx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), dy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            if (dx != 0 || dy != 0)
            {
                bool go = true; if (Inp.Down(K.Right) || Inp.Down(K.Left) || Inp.Down(K.Down) || Inp.Down(K.Up)) rep = .24f; else if ((rep -= dt) <= 0) rep = .06f; else go = false;
                if (go) { kb = true; var q = new Vector2Int(Mathf.Clamp(at.x + dx, 0, W - 1), Mathf.Clamp(at.y + dy, 0, H - 1)); if (kbStroke) Line(at, q); at = q; }
            }
            if (kb && Inp.Down(K.Brake)) { Press(at); kbStroke = stroke; stroke = false; } else if (kbStroke && !Inp.Held(K.Brake)) kbStroke = false;
            return click && inn;
        }
        void Press(Vector2Int p)
        {
            stroke = false; gap = false;
            if (tool == PICK) { byte v = Px[p.y * W + p.x]; if (v != Gallery.NO) { color = v; tool = PEN; } Sfx.Play("click"); return; }
            if (tool == FILL && Px[p.y * W + p.x] == color) return;
            Push(); if (tool == FILL) { Flood(p); Sfx.Play("splash", .3f, 1.7f); return; }
            stroke = true; last = p; Dot(p); Sfx.Play("click", .3f, 1.5f);
        }
        void Dot(Vector2Int p)
        {
            var px = Px; int s = Size; byte v = tool == ERASE ? Gallery.NO : color;
            for (int j = 0; j < s; j++) for (int i = 0; i < s; i++) if (p.x + i < W && p.y + j < H) px[(p.y + j) * W + p.x + i] = v;
        }
        void Line(Vector2Int a, Vector2Int b)
        {
            int n = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)); for (int k = 1; k <= n; k++) Dot(new Vector2Int(Mathf.RoundToInt(a.x + (b.x - a.x) * k / (float)n), Mathf.RoundToInt(a.y + (b.y - a.y) * k / (float)n)));
        }
        void Flood(Vector2Int p)
        {
            var px = Px; byte from = px[p.y * W + p.x]; if (from == color) return; var q = new Stack<int>(); q.Push(p.y * W + p.x);
            while (q.Count > 0)
            {
                int i = q.Pop(); if (px[i] != from) continue; px[i] = color; int x = i % W, y = i / W;
                if (x > 0) q.Push(i - 1); if (x < W - 1) q.Push(i + 1); if (y > 0) q.Push(i - W); if (y < H - 1) q.Push(i + W);
            }
        }
        protected void Push() { undo.Add((byte[])Px.Clone()); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); stamped = false; }
        protected void Forget() { undo.Clear(); redo.Clear(); stamped = false; stroke = kbStroke = false; }
        void Swap(List<byte[]> a, List<byte[]> b) { if (a.Count == 0) return; b.Add((byte[])Px.Clone()); var p = a[a.Count - 1]; a.RemoveAt(a.Count - 1); Array.Copy(p, Px, p.Length); stamped = stroke = kbStroke = false; }
        protected void Undo() { Sfx.Play("click", .6f, .8f); Swap(undo, redo); }
        protected void Redo() { Sfx.Play("click", .6f, 1.2f); Swap(redo, undo); }
        protected void Wipe() { bool any = false; foreach (var b in Px) any |= b != Gallery.NO; if (!any) return; Push(); var px = Px; for (int i = 0; i < px.Length; i++) px[i] = Gallery.NO; Sfx.Play("pick", .5f, .7f); }

        // bài tự thử, cảnh chụp
        public void TestDrag(int x0, int y0, int x1, int y1) { Press(new Vector2Int(x0, y0)); if (stroke) Line(new Vector2Int(x0, y0), new Vector2Int(x1, y1)); stroke = false; }
        public void TestTool(int t, int col = -1, bool b = false) { tool = t; big = b; if (col >= 0) color = (byte)col; }
        public void TestUndo(bool back) { if (back) Undo(); else Redo(); }
        public byte TestAt(int x, int y) => Px[y * W + x];
        public void TestCursor(int x, int y) { kb = true; at = new Vector2Int(x, y); }
    }

    /// <summary>giá vẽ: tám bức tranh</summary>
    public class EaselScreen : PixelPad
    {
        int slot, sk; Img view; int viewT;
        static readonly Tr<string[]> _Tools = new Tr<string[]>(() => new[] { Lang.T("Cọ nhỏ"), Lang.T("Cọ to"), Lang.T("Đổ màu"), Lang.T("Tẩy"), Lang.T("Lấy màu"), Lang.T("Hoàn tác"), Lang.T("Làm lại"), Lang.T("Xóa hết") });
        public EaselScreen(Game g, string id) : base(g, id) { W = Gallery.W; H = Gallery.H; Z = 14; X0 = 34; Y0 = 36; color = 10; slot = Gallery.SlotOf(id); }
        Gallery.Pic Cur => Gallery.all[slot];
        protected override byte[] Px => Cur.px;
        protected override Color32 Bare(int x, int y) => Gallery.Cloth;
        protected override string Hint
        {
            get
            {
                int nhat = Gallery.FromNhat(slot);
                if (Gallery.Hung(slot)) return Lang.T("Bức này đang treo trong phòng. Vẽ thêm gì thì bức trên tường cũng đổi theo.");
                if (nhat == 1) return Lang.T("Nhật ghi sau tấm vải: Em vẽ tới đây thì bí. Còn chỗ trống anh muốn vẽ gì vẽ.");
                if (nhat == 2) return Lang.T("Nhật ghi sau tấm vải: Bông xong rồi, còn cô bán bông. Cô đội nón lá, hay cười.");
                if (Cur.Empty) return Lang.T("Vải trắng tinh. Bí thì bấm Phác thảo, có sẵn nét chì, đổ màu vô là ra hình.");
                return Pad.On ? Lang.T("Kéo ngón tay là vẽ. Ưng rồi thì đóng khung treo lên tường.") : Lang.T("Giữ chuột kéo là vẽ, bấm Z để hoàn tác. Dùng bàn phím thì mũi tên với phím cách. Ưng rồi thì treo lên tường.");
            }
        }

        public override void Key(int n)
        {
            if (frames < 2) return;
            if (n >= 0 && n < 8) Act(n); else if (n == -1) Hang();
        }
        void Act(int i)
        {
            if (i < 2) { tool = PEN; big = i == 1; } else if (i == 2) tool = FILL; else if (i == 3) tool = ERASE; else if (i == 4) tool = PICK;
            else if (i == 5) { Undo(); return; } else if (i == 6) { Redo(); return; } else { Wipe(); return; }
            Sfx.Play("click");
        }
        bool On(int i) => i == 0 ? tool == PEN && !big : i == 1 ? tool == PEN && big : i == 2 ? tool == FILL : i == 3 ? tool == ERASE : i == 4 && tool == PICK;
        public void Pick(int i) { slot = i; Forget(); Gallery.Hold(id, i); viewT = 0; Sfx.Play("click"); }
        public void Sketch()
        {
            if (stamped) { Undo(); sk = (sk + 1) % 12; } else if (!Cur.Empty) sk = (sk + 1) % 12;
            Push(); var im = Art.Img("props/phac21"); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (im.px[y * im.w + sk * W + x].a > 0) Px[y * W + x] = 4;
            stamped = true; if (tool == PEN) tool = FILL; Sfx.Play("pick", .5f);
        }
        public void Hang()
        {
            if (Gallery.Hung(slot)) { Gallery.TakeDown(slot); Sfx.Play("pick", .7f, .8f); Say(Lang.T("Gỡ xuống rồi, để lại trên giá.")); g.home?.Refresh(); return; }
            if (!Gallery.Hang(g, slot)) { Sfx.Play("lose", .5f); Say(Lang.T("Chưa vẽ gì hết, treo tấm vải trắng lên thì kỳ lắm.")); return; }
            Sfx.Play("drum", .5f, 1.6f); Toys.After(.25f, () => Sfx.Play("drum", .5f, 1.6f)); string id2 = Gallery.Id(slot); g.home?.Refresh();
            Say(Room.Stored(id2) ? Lang.T("Đóng khung rồi mà tường hết chỗ, tạm để trong thùng đồ. Bấm Kê đồ là thấy.")
                : Life.N("ve_n") == 1 ? Lang.T("Đóng hai cây đinh, treo lên. Hơi lệch, thôi kệ, tranh đầu tay mà.")
                : string.Format(Lang.T("Treo ở {0} rồi. Muốn dời thì bấm Kê đồ."), Market.Low(Market.RoomName(Room.Of(id2)))));
        }

        public override void Draw(Ui u, float dt)
        {
            int gv = Gallery.given.Count; if (!Begin(u, dt, gv > 0 ? "" : string.Format(Lang.T("Đang treo {0} bức"), Gallery.HungN), out var ms, out bool click)) return; var c = u.c;
            if (gv > 0 && Btn(u, c, new RectInt(494, 12, 106, 19), string.Format(Lang.T("Đã tặng {0} bức"), gv), false, ms, click)) { Leaving(); Gallery.Refresh(); g.ui.minigame = new GivenScreen(g, this); Sfx.Play("select"); return; }
            if (Brush(dt, ms, click)) click = false;
            Sheet(c); Cursor(c, ms);
            for (int i = 0; i < 32; i++)
            {
                var r = new RectInt(384 + i % 8 * 27, 34 + i / 8 * 27, 26, 26); bool on = i == color; c.Fill(r.x, r.y, 26, 26, on ? Pal.WallYLight : Pal.Outline); int k = on ? 3 : 1;
                if (on) c.Fill(r.x + 2, r.y + 2, 22, 22, Pal.Outline); c.Fill(r.x + k, r.y + k, 26 - 2 * k, 26 - 2 * k, Gallery.Colors[i]);
                if (click && r.Contains(ms)) { color = (byte)i; if (tool == ERASE || tool == PICK) tool = PEN; Sfx.Play("click"); }
            }
            for (int i = 0; i < 8; i++) if (Btn(u, c, new RectInt(384 + i % 4 * 54, 146 + i / 4 * 25, 53, 23), _Tools.V[i], On(i), ms, click)) Act(i);

            // coi thử trong khung, đúng cỡ điểm trong phòng
            var pv = new RectInt(384, 200, 74, 64); GridShop.Slot(c, pv, false); if (view == null || --viewT <= 0) { view = Gallery.Framed(slot); viewT = 6; }
            TopView.Blit(c, view, pv.x + pv.width / 2, pv.y + (pv.height + view.h * 2) / 2, 2);
            if (Btn(u, c, new RectInt(462, 200, 138, 20), Lang.T("Khung: ") + Gallery.FrameName(Cur.frame), false, ms, click)) { Cur.frame = (Cur.frame + 1) % Gallery.Frames; viewT = 0; Sfx.Play("click"); }
            if (Btn(u, c, new RectInt(462, 222, 138, 20), Lang.T("Phác thảo"), stamped, ms, click)) Sketch();
            if (Btn(u, c, new RectInt(462, 244, 138, 20), Gallery.Title(slot), false, ms, click)) { Cur.title = (Cur.title + 1) % Gallery.TitleN; Sfx.Play("click"); }

            // tám bức
            for (int i = 0; i < Gallery.N; i++)
            {
                var r = new RectInt(34 + i * 56, 268, 52, 36); bool hv = r.Contains(ms); var p = Gallery.all[i];
                c.Fill(r.x, r.y, 52, 36, i == slot ? Pal.WallYLight : hv ? Pal.White : Pal.Outline); c.Fill(r.x + 1, r.y + 1, 50, 34, Pal.Outline);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { byte v = p.px[y * W + x]; c.Fill(r.x + 2 + x * 2, r.y + 2 + y * 2, 2, 2, v == Gallery.NO ? Gallery.Cloth : Gallery.Colors[v]); }
                if (Gallery.Hung(i)) c.TextOutlined(u.F10, "★", r.xMax - 7, r.y - 3, Pal.WallYLight, 1);
                if (click && hv && i != slot) Pick(i);
            }
            if (Btn(u, c, new RectInt(486, 270, 114, 30), Gallery.Hung(slot) ? Lang.T("Gỡ xuống") : Lang.T("Treo lên tường"), false, ms, click)) Hang();
            Note(u, c);
        }
        public int TestSlot => slot;
    }

    /// <summary>khung tranh nhỏ, tên bên dưới: màn chọn tranh tặng khách và màn tranh đã tặng dùng chung</summary>
    static class PicCard
    {
        static readonly Dictionary<Gallery.Pic, Img> cache = new Dictionary<Gallery.Pic, Img>();
        public static void Clear() => cache.Clear();
        public static bool Draw(Ui u, Canvas32 c, RectInt r, Gallery.Pic p, string under, bool on, Vector2Int ms, bool click)
        {
            bool hv = r.Contains(ms); c.Fill(r.x, r.y, r.width, r.height, on ? Pal.WallYLight : hv ? Pal.White : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, MarketUi.Paper);
            if (!cache.TryGetValue(p, out var im)) cache[p] = im = Gallery.Framed(p); TopView.Blit(c, im, r.x + r.width / 2, r.y + 4 + (54 + im.h * 2) / 2, 2);
            c.Text(u.F10, u.Fit(u.F10, under, r.width - 6), r.x + r.width / 2, r.yMax - 16, Pal.Outline, 1); return click && hv;
        }
    }

    /// <summary>chọn một bức tặng người khách đang ngồi chơi</summary>
    public class GiveScreen : IMinigame, IPadBook
    {
        readonly Game g; readonly string who, name; readonly Action<int> done; readonly List<int> l = new List<int>(); int sel, frames;
        public GiveScreen(Game g, string who, string name, Action<int> done) { this.g = g; this.who = who; this.name = name; this.done = done; PicCard.Clear(); for (int i = 0; i < Gallery.N; i++) if (!Gallery.all[i].Empty) l.Add(i); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames < 2) return; if (n >= 0 && n < l.Count) sel = n; else if (n == -1) Give(); }
        public void Give() { if (sel >= l.Count) return; g.ui.minigame = null; done(l[sel]); }
        public void Draw(Ui u, float dt)
        {
            frames++; var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click; if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            int d = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? 4 : Inp.Down(K.Up) ? -4 : 0; if (d != 0 && sel + d >= 0 && sel + d < l.Count) { sel += d; Sfx.Play("click"); }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 104, 46, 432, 262); c.TextOutlined(u.F12, string.Format(Lang.T("Tặng {0} bức nào?"), name), 118, 54, Pal.White, 0);
            for (int k = 0; k < l.Count; k++) if (PicCard.Draw(u, c, new RectInt(118 + k % 4 * 102, 78 + k / 4 * 84, 98, 80), Gallery.all[l[k]], Gallery.Title(l[k]), k == sel, ms, click)) { sel = k; Sfx.Play("click"); }
            var b = new RectInt(118, 252, 200, 32); bool hb = b.Contains(ms); GridShop.WoodBtn(c, b, hb); c.TextOutlined(u.F12, Lang.T("Tặng bức này"), b.x + 100, b.y + 7, Pal.WallYLight, 1);
            var q = new RectInt(324, 252, 200, 32); bool hq = q.Contains(ms); GridShop.WoodBtn(c, q, hq); c.TextOutlined(u.F12, Lang.T("Thôi, để bữa khác"), q.x + 100, q.y + 7, Pal.White, 1);
            c.TextOutlined(u.F10, Lang.T("Tặng rồi thì bức đó về nhà người ta, mình coi lại được ở giá vẽ."), 320, 288, Pal.White, 1);
            if (click && hb) Give(); else if (click && (hq || !new RectInt(104, 46, 432, 262).Contains(ms))) Close();
        }
    }

    /// <summary>tranh đã tặng, ai giữ, treo ở đâu</summary>
    public class GivenScreen : IMinigame, IPadBook
    {
        readonly Game g; readonly IMinigame back; int sel, page, frames; const int PER = 16;
        public GivenScreen(Game g, IMinigame back) { this.g = g; this.back = back; PicCard.Clear(); sel = Gallery.given.Count - 1; page = sel / PER; }
        void Close() { Sfx.Play("click"); g.ui.minigame = back; }
        public void TestSel(int i) => sel = i;
        public void Key(int n) { }
        public void Draw(Ui u, float dt)
        {
            frames++; var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click; if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; } var l = Gallery.given;
            int d = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? 4 : Inp.Down(K.Up) ? -4 : 0; if (d != 0 && sel + d >= 0 && sel + d < l.Count) { sel += d; page = sel / PER; Sfx.Play("click"); }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Lang.T("Tranh đã tặng"), 38, 14, Pal.White, 0);
            for (int k = page * PER; k < Mathf.Min(l.Count, page * PER + PER); k++) { int j = k - page * PER; if (PicCard.Draw(u, c, new RectInt(34 + j % 4 * 88, 36 + j / 4 * 77, 84, 74), l[k].pic, Guests.NameOf(l[k].who), k == sel, ms, click)) { sel = k; Sfx.Play("click"); } }
            if (l.Count > PER) { var r = new RectInt(494, 12, 106, 19); bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv); c.TextOutlined(u.F10, string.Format(Lang.T("Trang {0}/{1}"), page + 1, (l.Count + PER - 1) / PER), r.x + 53, r.y + 3, Pal.White, 1); if (click && hv) { page = (page + 1) % ((l.Count + PER - 1) / PER); sel = page * PER; Sfx.Play("click"); } }
            if (sel >= 0 && sel < l.Count)
            {
                var t = l[sel]; c.Fill(394, 36, 206, 262, Pal.Outline); c.Fill(395, 37, 204, 260, MarketUi.Paper); Guests.Avatar(c, Guests.FaceOf(t.who), 404, 46);
                c.Text(u.F12, Guests.NameOf(t.who), 458, 46, Pal.Outline, 0); c.Text(u.F10, string.Format(Lang.T("Tặng ngày phố {0}"), t.day), 458, 64, Pal.TealDark, 0); c.Text(u.F10, u.Fit(u.F10, Gallery.Title(t.pic), 136), 458, 78, Pal.OrangeDark, 0);
                int y = 106; foreach (var s in u.F10.Wrap(Gallery.GiftLine(t.who), 186)) { c.Text(u.F10, s, 404, y, Pal.Outline, 0); y += 14; }
                if (Life.N("ve_g:" + t.who) == 1) foreach (var s in u.F10.Wrap(Lang.T("Bữa sau ghé lại, hỏi coi treo ở đâu."), 186)) { y += 4; c.Text(u.F10, s, 404, y, Pal.TealDark, 0); y += 10; }
            }
            if (click && !new RectInt(24, 8, 592, 344).Contains(ms)) Close();
        }
    }

    /// <summary>bảng phấn cô giáo</summary>
    public class ChalkScreen : PixelPad
    {
        static readonly byte[] Chalk = { 0, 16, 28, 24, 19 }; // trắng, vàng, hồng, xanh dương, xanh lá
        readonly Img art = Art.Img("props/room2-truong-bang"); bool drew;
        public ChalkScreen(Game g) : base(g, "truong-bang") { W = Gallery.BW; H = Gallery.BH; Z = 22; X0 = 100; Y0 = 40; color = 0; if (Gallery.board == null) Gallery.board = Gallery.Blank(W * H); }
        protected override byte[] Px => Gallery.board;
        protected override Color32 Bare(int x, int y) => art.Get(x + Gallery.BX, y + Gallery.BY);
        protected override string Hint => drew ? Lang.T("Viết xong cứ để đó. Mai mốt ai ghé phòng cũng thấy.") : Lang.T("Viết chữ, vẽ hình gì cũng được. Phấn còn nguyên hộp, cô Hạnh dặn đừng ăn.");
        protected override void Leaving() { bool any = false; foreach (var b in Gallery.board) any |= b != Gallery.NO; if (!any) Gallery.board = null; }
        public override void Key(int n) { if (frames < 2) return; if (n >= 0 && n < 5) Take(n); else if (n == 5) { tool = ERASE; big = true; Sfx.Play("click"); } else if (n == 6) Undo(); else if (n == 7) Wipe(); }
        void Take(int i) { color = Chalk[i]; tool = PEN; big = false; Sfx.Play("click"); }

        public override void Draw(Ui u, float dt)
        {
            if (!Begin(u, dt, "", out var ms, out bool click)) return; var c = u.c;
            c.Fill(X0 - 10, Y0 - 9, W * Z + 20, H * Z + 26, Pal.Outline); c.Fill(X0 - 9, Y0 - 8, W * Z + 18, H * Z + 24, art.Get(7, 2)); // khung bảng, máng phấn: màu lấy từ hình
            if (Brush(dt, ms, click)) { click = false; drew = true; }
            Sheet(c); Cursor(c, ms);
            for (int i = 0; i < 5; i++)
            {
                var r = new RectInt(100 + i * 46, 280, 42, 25); bool on = tool != ERASE && color == Chalk[i], hv = r.Contains(ms); GridShop.WoodBtn(c, r, on || hv);
                c.Fill(r.x + 8, r.y + 8, 26, 9, Pal.Outline); c.Fill(r.x + 9, r.y + 9, 24, 7, Gallery.Colors[Chalk[i]]); if (on) c.Fill(r.x + 8, r.y + 20, 26, 2, Pal.WallYLight);
                if (click && hv) Take(i);
            }
            if (Btn(u, c, new RectInt(334, 280, 64, 25), Lang.T("Lau"), tool == ERASE, ms, click)) { tool = ERASE; big = true; Sfx.Play("click"); }
            if (Btn(u, c, new RectInt(402, 280, 66, 25), Lang.T("Hoàn tác"), false, ms, click)) Undo();
            if (Btn(u, c, new RectInt(472, 280, 68, 25), Lang.T("Xóa bảng"), false, ms, click)) Wipe();
            Note(u, c);
        }
    }

    /// <summary>vườn đá: kéo cào trên cát, răng cào để lại rãnh tối, gờ sáng ở giữa</summary>
    public class SandScreen : IMinigame, IPadBook
    {
        const int W = Gallery.SW, H = Gallery.SH, Z = 9, X0 = 44, Y0 = 40;
        readonly Game g; int frames; float T; int teeth = 3, step; readonly int[] cut = new int[W * H]; readonly List<byte[]> undo = new List<byte[]>();
        bool stroke, kb; Vector2 last, dir, at = new Vector2(W / 2f, H / 2f); Vector2Int mouse; float len, noise; string say; float sayT; readonly bool paws; readonly string cat;

        public SandScreen(Game g)
        {
            this.g = g; if (Gallery.sand == null) Gallery.sand = (byte[])Gallery.Sand0.Clone();
            var it = Room.Items().Find(z => z.key == "tra-vuonda"); if (it != null) RoomCats.Watch(it.Pos, 900, 3);
            paws = Life.N("cat_chan", -1) == g.day; if (paws) Life.Del("cat_chan");
        }
        void Close()
        {
            Sfx.Play("click"); bool same = true; for (int i = 0; i < W * H; i++) if (Gallery.sand[i] != Gallery.Sand0[i]) { same = false; break; } if (same) Gallery.sand = null;
            Gallery.Refresh(); g.ui.minigame = null; g.home?.Refresh(); RoomCats.Unwatch();
            if (len < 60 || Life.Today("td:cao")) return;
            Life.Mark("td:cao"); Life.Soul(g, 1);
            var l = new[] { Lang.T("Cào xong một lượt. Nãy giờ quên coi điện thoại."), Lang.T("Đường cào hơi lượn, mà ngó một hồi thấy lượn vậy mới đẹp."), Lang.T("Cát êm ru. Ngoài hẻm có ai rú ga, nghe xa hẳn."), Lang.T("Cào ba vòng quanh hòn đá, vòng nào cũng đều.") };
            g.home?.Tell("tra-vuonda", l[(Life.Add("cao_n") - 1) % l.Length], 6);
        }
        public void Key(int n) { if (frames < 2) return; if (n == 0) teeth = 3; else if (n == 1) teeth = 5; else if (n == 2) Flat(); else if (n == 3) Back(); else if (n == 4) Undo(); }
        void Push() { undo.Add((byte[])Gallery.sand.Clone()); if (undo.Count > 30) undo.RemoveAt(0); }
        void Undo() { if (undo.Count == 0) return; Array.Copy(undo[undo.Count - 1], Gallery.sand, W * H); undo.RemoveAt(undo.Count - 1); Sfx.Play("click", .6f, .8f); }
        void Flat() { Push(); for (int i = 0; i < W * H; i++) if (Gallery.sand[i] != Gallery.NO) Gallery.sand[i] = 1; Synth.Sand(); Say(Lang.T("Gạt một cái, cát phẳng lì.")); }
        void Back() { Push(); Array.Copy(Gallery.Sand0, Gallery.sand, W * H); Synth.Sand(); Say(Lang.T("Cào lại theo đường Bà Hai Sen để lại.")); }
        void Say(string s) { say = s; sayT = 6; }

        // kéo cào tới một điểm (đơn vị: ô)
        void Rake(Vector2 to)
        {
            var d = to - last; float m = d.magnitude; if (m < .35f) return; d /= m; dir = dir == Vector2.zero ? d : Vector2.Lerp(dir, d, .4f).normalized; len += m;
            var n = new Vector2(-dir.y, dir.x); int half = teeth / 2, k = Mathf.CeilToInt(m / .5f);
            for (int i = 1; i <= k; i++)
            {
                var p = last + (to - last) * (i / (float)k); step++;
                for (int j = -half * 2 - 1; j <= half * 2 + 1; j += 2) Set(p + n * j, 0); // gờ cát dồn lên hai bên răng
                for (int j = -half; j <= half; j++) Set(p + n * (j * 2), 4);
            }
            last = to;
        }
        void Set(Vector2 p, byte v)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y); if (!Gallery.IsSand(x, y)) return; int i = y * W + x;
            if (v == 4) { cut[i] = step; Gallery.sand[i] = 4; } else if (Gallery.sand[i] != 4 || cut[i] == 0 || step - cut[i] > 5) { Gallery.sand[i] = v; cut[i] = 0; } // gờ không lấp mất rãnh vừa cào
        }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; sayT -= dt; noise -= dt; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            if (Inp.Raw(KeyCode.Z)) Undo();
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Town.Def("tra-vuonda")?.name ?? "", 38, 14, Pal.White, 0);
            // cát, đá: phóng từng điểm của hình trong phòng
            var im = Gallery.Garden(); c.Fill(X0 - 6, Y0 - 6, W * Z + 12, H * Z + 12, im.Get(0, 1)); c.Fill(X0 - 4, Y0 - 4, W * Z + 8, H * Z + 8, im.Get(2, 1)); c.Fill(X0 - 1, Y0 - 1, W * Z + 2, H * Z + 2, im.Get(0, 1));
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) c.Fill(X0 + x * Z, Y0 + y * Z, Z, Z, im.Get(x + Gallery.SX, y + Gallery.SY));

            var pt = new Vector2((ms.x - X0) / (float)Z, (ms.y - Y0) / (float)Z); bool inn = pt.x >= 0 && pt.y >= 0 && pt.x < W && pt.y < H; if (inn && ms != mouse) kb = false; mouse = ms;
            if (click && inn) { Push(); stroke = true; last = at = pt; dir = Vector2.zero; click = false; }
            else if (stroke && !kb && Inp.MouseHeld) { if (ms.x > -900) { at = new Vector2(Mathf.Clamp(pt.x, -2, W + 2), Mathf.Clamp(pt.y, -2, H + 2)); Pull(at); } } else if (!kb) stroke = false;
            var mv = new Vector2((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0));
            if (mv != Vector2.zero) { kb = true; at += mv.normalized * dt * 13; at = new Vector2(Mathf.Clamp(at.x, 0, W - .1f), Mathf.Clamp(at.y, 0, H - .1f)); }
            if (kb) { if (Inp.Down(K.Brake)) { Push(); stroke = true; last = at; dir = Vector2.zero; } else if (stroke && !Inp.Held(K.Brake)) stroke = false; else if (stroke) Pull(at); }
            if (kb || inn && (!Pad.On || stroke)) Tool(c, kb || stroke ? at : pt);

            int rx = 306; var pv = new RectInt(rx, 42, 84, 98); GridShop.Slot(c, pv, false); TopView.Blit(c, im, pv.x + 42, pv.y + 88, 2);
            string t = sayT > 0 ? say : paws ? Lang.T("Trên cát có một hàng dấu chân mèo, băng từ mép này qua mép kia. Hỏi thì đứa nào cũng ngó chỗ khác.") : Lang.T("Bà Hai Sen dặn: cào chậm thôi con. Đường nào lệch thì cào lại.");
            c.Fill(398, 42, 202, 98, Pal.Outline); c.Fill(399, 43, 200, 96, MarketUi.Paper); var ls = u.F10.Wrap(t, 184); for (int i = 0; i < Mathf.Min(6, ls.Count); i++) c.Text(u.F10, ls[i], 407, 50 + i * 14, Pal.Outline, 0);
            if (Btn(u, c, new RectInt(rx, 150, 144, 26), Lang.T("Cào ba răng"), teeth == 3, ms, click)) { teeth = 3; Sfx.Play("click"); }
            if (Btn(u, c, new RectInt(rx + 150, 150, 144, 26), Lang.T("Cào năm răng"), teeth == 5, ms, click)) { teeth = 5; Sfx.Play("click"); }
            if (Btn(u, c, new RectInt(rx, 182, 144, 26), Lang.T("San phẳng"), false, ms, click)) Flat();
            if (Btn(u, c, new RectInt(rx + 150, 182, 144, 26), Lang.T("Trả lại như cũ"), false, ms, click)) Back();
            if (Btn(u, c, new RectInt(rx, 214, 144, 26), Lang.T("Hoàn tác"), false, ms, click)) Undo();
            c.TextOutlined(u.F10, Pad.On ? Lang.T("Lấy ngón tay kéo trên cát") : Lang.T("Giữ chuột kéo trên cát"), rx, 252, Pal.WallYLight, 0);
            RoomCats.Row(c, rx + 24, 44, 330, 5, T);
        }
        void Pull(Vector2 to) { float l0 = len; Rake(to); if (len > l0 && noise <= 0) { noise = .16f; Synth.Sand(.35f); } }
        // cây cào: màu gỗ lấy từ bảng màu
        void Tool(Canvas32 c, Vector2 p)
        {
            var d = dir == Vector2.zero ? Vector2.right : dir; var n = new Vector2(-d.y, d.x); int half = teeth / 2;
            void Px(Vector2 q, int s, Color32 k) { int x = X0 + Mathf.RoundToInt(q.x * Z), y = Y0 + Mathf.RoundToInt(q.y * Z); c.Fill(x - s / 2, y - s / 2, s, s, k); }
            for (int pass = 0; pass < 2; pass++) for (float j = -half * 2 - .6f; j <= half * 2 + .6f; j += .2f) Px(p + n * j, pass == 0 ? 7 : 5, pass == 0 ? Pal.Outline : Gallery.Colors[14]);
        }
        static bool Btn(Ui u, Canvas32 c, RectInt r, string s, bool on, Vector2Int ms, bool click)
        {
            bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv || on); c.TextOutlined(u.F10, u.Fit(u.F10, s, r.width - 6), r.x + r.width / 2, r.y + (r.height - 14) / 2, on ? Pal.WallYLight : Pal.White, 1); return click && hv;
        }
        // bài tự thử, cảnh chụp
        public void TestDrag(params float[] xy) { Push(); last = new Vector2(xy[0], xy[1]); dir = Vector2.zero; for (int i = 2; i + 1 < xy.Length; i += 2) { var a = last; var b = new Vector2(xy[i], xy[i + 1]); int k = Mathf.CeilToInt((b - a).magnitude); for (int j = 1; j <= k; j++) Rake(a + (b - a) * (j / (float)k)); } at = last; }
        public void TestFlat() => Flat();
        public void TestTeeth(int n) => teeth = n;
        public float TestLen => len;
        public void TestClose() => Close();
    }
}
