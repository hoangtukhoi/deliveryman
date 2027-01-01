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
    public static partial class LeKhu // chỗ ghé coi chuyện lễ nằm ở LeChuyen.cs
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
                hinh = Lang.T("Hình chụp ở trại"), ta = Lang.T("Mình với Tít ngồi cạnh đống lửa, chú Năm chụp giùm."), coi = Lang.T("Chú Năm bấm máy ngay lúc mình chưa kịp cười."), coi2 = Lang.T("Hình chụp gần đống lửa quá, nhớ lại vẫn thấy nóng mặt."),
                v = new[]
                {
                    V("keo", Lang.T("Nướng kẹo dẻo"), Lang.T("Ngồi bên lửa trại ở hồ, ghim cục kẹo vô que rồi hơ.")),
                    V("hat", Lang.T("Hát bên lửa trại"), Lang.T("Ngồi quanh lửa, hát với cả trại một bài.")),
                    V("ke", Lang.T("Nghe chú Năm kể chuyện"), Lang.T("Sau 19h chú mới kể, ra chỗ lửa trại nghe.")),
                    V("xuong", Lang.T("Chèo xuồng"), Lang.T("Xuồng cột ở cầu ván, chèo một vòng rồi quay lại.")),
                    V("ca", Lang.T("Câu cá ở hồ"), Lang.T("Đứng trên cầu ván quăng câu, dính con gì cũng được.")),
                    V("cui", Lang.T("Lượm củi"), Lang.T("Hỏi chú Năm, chú đang cần người phụ.")),
                    V("leu", Lang.T("Ngủ lều"), Lang.T("Sau 20h ghé chú Năm thuê lều, ngủ lại một đêm.")),
                    V("lam", Lang.T("Làm bảng tên trại"), Lang.T("Bàn làm bảng đặt ở bãi trại, công viên trong phố cũng có.")),
                }
            },
            new So
            {
                le = "an", map = 0, cho = Lang.T("Công viên thị trấn Hội Phố, mấy xe đồ ăn bán từ 9h tới 22h."), moi = Lang.T("Công viên thị trấn Hội Phố có lò nướng với mấy xe đồ ăn, bán từ 9h tới 22h."),
                hinh = Lang.T("Hình chụp bên lò nướng"), ta = Lang.T("Mình với cô Út đứng nướng xiên, khói bay mù mịt."), coi = Lang.T("Cô Út cười tươi, còn mình thì nhắm mắt vì khói."), coi2 = Lang.T("Nhìn hình mà nhớ mùi xiên nướng."),
                v = new[]
                {
                    V("nuong", Lang.T("Phụ cô Út nướng xiên"), Lang.T("Lò nướng ở thảm cỏ bên trái công viên thị trấn.")),
                    V("gioi", Lang.T("Nướng khéo như cô Út"), Lang.T("Nướng xiên được ba vé trong một lượt.")),
                    V("nem", Lang.T("Ăn thử ba món"), Lang.T("Bánh xèo, hủ tiếu với tàu hũ, bán quanh lò nướng.")),
                    V("lam", Lang.T("Bày mâm cơm đất sét"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("treo", Lang.T("Phụ bà con trang trí"), Lang.T("Coi trên bản đồ, nhà nào có hình cái đèn là đang cần người phụ.")),
                    V("tang", Lang.T("Tặng quà người quen"), Lang.T("Ghé nhà người quen rồi tặng một món quà.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
                }
            },
            new So
            {
                le = "p8", map = 0, cho = Lang.T("Công viên thị trấn Hội Phố, quầy bông của chị Thảo bán từ 9h tới 22h."), moi = Lang.T("Công viên thị trấn Hội Phố có quầy bông của chị Thảo, bán từ 9h tới 22h."),
                hinh = Lang.T("Hình chụp ở quầy bông"), ta = Lang.T("Mình với chị Thảo đứng sau mấy xô bông, khách chụp giùm."), coi = Lang.T("Lúc chụp tấm này tay mình còn dính băng keo gói bông."), coi2 = Lang.T("Bữa đó về tới phòng mà áo còn thơm mùi bông."),
                v = new[]
                {
                    V("goi", Lang.T("Phụ chị Thảo gói bông"), Lang.T("Quầy bông ở thảm cỏ bên trái công viên thị trấn.")),
                    V("y", Lang.T("Gói đúng ý cả ba khách"), Lang.T("Khách dặn sao thì gói vậy, trong một lượt ai cũng ưng.")),
                    V("chon", Lang.T("Chọn quà giùm Tít"), Lang.T("Tít đứng ở xe quà bên phải công viên thị trấn.")),
                    V("lam", Lang.T("Cắm giỏ bông"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("tang", Lang.T("Tặng quà người quen"), Lang.T("Ghé nhà người quen rồi tặng một món quà.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("treo", Lang.T("Phụ bà con trang trí"), Lang.T("Coi trên bản đồ, nhà nào có hình cái đèn là đang cần người phụ.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
                }
            },
            new So
            {
                le = "hoa", map = 0, cho = Lang.T("Công viên thị trấn Hội Phố có cổng bông với góc chụp hình, mở từ 9h tới 22h."), moi = Lang.T("Công viên thị trấn Hội Phố mới dựng cổng bông, có góc chụp hình, mở từ 9h tới 22h."),
                hinh = Lang.T("Hình chụp dưới cổng bông"), ta = Lang.T("Mình với Dì Nga đứng dưới cổng bông, anh Phúc bấm giùm."), coi = Lang.T("Dì Nga bắt chụp lại ba lần, tấm nào cũng kêu bị nhắm mắt."), coi2 = Lang.T("Chụp giùm người ta cả buổi, tới lượt mình lại không biết đứng sao."),
                v = new[]
                {
                    V("chup", Lang.T("Chụp hình giùm bà con"), Lang.T("Anh Phúc đứng ở cổng bông bên trái công viên thị trấn.")),
                    V("dep", Lang.T("Chụp ba nhóm đều đẹp"), Lang.T("Đủ người, đủ cảnh, không ai đi ngang, ai cũng nhìn máy.")),
                    V("tuoi", Lang.T("Tưới ba bồn bông"), Lang.T("Bồn bông bên phải công viên thị trấn, Dì Nga đang cần người phụ.")),
                    V("lam", Lang.T("Làm tiểu cảnh"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("treo", Lang.T("Phụ bà con trang trí"), Lang.T("Coi trên bản đồ, nhà nào có hình cái đèn là đang cần người phụ.")),
                    V("tang", Lang.T("Tặng quà người quen"), Lang.T("Ghé nhà người quen rồi tặng một món quà.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
                }
            },
            new So
            {
                le = "sn", map = 0, cho = Lang.T("Công viên thị trấn Hội Phố có bàn bánh với xe bong bóng của app, mở từ 9h tới 22h."), moi = Lang.T("Công viên thị trấn Hội Phố đang có tiệc sinh nhật app, mở từ 9h tới 22h."),
                hinh = Lang.T("Hình chụp bữa sinh nhật"), ta = Lang.T("Mình với một đứa nhỏ đứng cạnh ổ bánh kem, bong bóng đầy sau lưng."), coi = Lang.T("Chụp xong tấm này là tụi nhỏ bu vô, loáng cái hết sạch ổ bánh."), coi2 = Lang.T("Cắt bánh cả buổi, tới lượt mình thì hết sạch."),
                v = new[]
                {
                    V("cat", Lang.T("Cắt bánh mời bà con"), Lang.T("Bàn bánh dài ở thảm cỏ bên trái công viên thị trấn.")),
                    V("deu", Lang.T("Cắt miếng nào cũng vừa"), Lang.T("Vừa cái dĩa khách đưa, đủ số trái tim tụi nhỏ xin, được ba vé.")),
                    V("bong", Lang.T("Đem bong bóng cho ba đứa nhỏ"), Lang.T("Lấy ở xe bong bóng bên phải công viên, đứa nào thích màu nào thì hỏi nó.")),
                    V("lam", Lang.T("Làm bánh kem đất sét"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("treo", Lang.T("Phụ bà con trang trí"), Lang.T("Coi trên bản đồ, nhà nào có hình cái đèn là đang cần người phụ.")),
                    V("tang", Lang.T("Tặng quà người quen"), Lang.T("Ghé nhà người quen rồi tặng một món quà.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
                }
            },
            new So
            {
                le = "he", map = 3, cho = Lang.T("Bãi cát Biển Hạnh Phúc, ngang công viên, từ 9h tới 22h. Cấp nào cũng đi tàu điện tới được."), moi = Lang.T("Bãi cát Biển Hạnh Phúc có sân bóng chuyền với quầy kem, từ 9h tới 22h. Cấp nào cũng đi tàu điện tới được."),
                hinh = Lang.T("Hình chụp ngoài biển"), ta = Lang.T("Mình với hai đứa nhỏ bên kia lưới, trái banh còn dính cát."), coi = Lang.T("Hai đứa nhỏ giành nhau cầm trái banh, rốt cuộc mình phải ôm."), coi2 = Lang.T("Bữa đó về tới phòng, giũ giày ra còn cả nắm cát."),
                v = new[]
                {
                    V("banh", Lang.T("Đánh bóng chuyền bãi biển"), Lang.T("Sân ở bãi cát Biển Hạnh Phúc, chạy qua khỏi công viên là thấy.")),
                    V("lau", Lang.T("Giữ banh không rớt"), Lang.T("Đánh qua lại càng nhiều càng tốt, gom đủ ba vé trong một lượt.")),
                    V("mat", Lang.T("Ăn kem ngoài biển"), Lang.T("Quầy tre trên bãi cát, có kem với nước mía.")),
                    V("so", Lang.T("Lượm vỏ sò"), Lang.T("Dọc bãi cát Biển Hạnh Phúc, ngày nào cũng có vỏ mới.")),
                    V("bien", Lang.T("Câu cá biển"), Lang.T("Chỗ câu ở bãi cát, phía trên cầu vượt biển.")),
                    V("lam", Lang.T("Xây lâu đài cát"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
                }
            },
            new So
            {
                le = "nhac", map = 0, cho = Lang.T("Công viên thị trấn Hội Phố có sân khấu của ban nhạc Duy, chơi từ 9h tới 22h."), moi = Lang.T("Công viên thị trấn Hội Phố mới dựng sân khấu, ban nhạc của Duy chơi từ 9h tới 22h."),
                hinh = Lang.T("Hình chụp trên sân khấu"), ta = Lang.T("Mình cầm micro đứng cạnh Duy, đèn rọi chói muốn mở mắt không ra."), coi = Lang.T("Trong hình mình đang há miệng, chắc là khúc lên cao."), coi2 = Lang.T("Hát xong khàn tiếng hết hai bữa, đi giao hàng nói muốn không ra hơi."),
                v = new[]
                {
                    V("hat", Lang.T("Lên hát với ban nhạc"), Lang.T("Sân khấu ở thảm cỏ bên trái công viên thị trấn, Duy đang thiếu người hát.")),
                    V("hay", Lang.T("Hát trúng gần hết bài"), Lang.T("Giữ giọng theo mấy vạch nhạc trên màn hình, gom đủ ba vé trong một lượt.")),
                    V("nghe", Lang.T("Ngồi nghe Duy đàn"), Lang.T("Có tấm bạt trải trên cỏ bên phải công viên, ngồi nghe chừng nửa bài.")),
                    V("thu", Lang.T("Đánh thử cây organ"), Lang.T("Đàn để ngoài công viên thị trấn, ai đi ngang cũng đánh được.")),
                    V("lam", Lang.T("Dán áp phích"), Lang.T("Bàn làm đồ ở công viên bốn khu phố.")),
                    V("don", Lang.T("Giao một đơn lễ"), Lang.T("Đơn lễ hiện chung với đơn thường, coi tên món là biết.")),
                    V("treo", Lang.T("Phụ bà con trang trí"), Lang.T("Coi trên bản đồ, nhà nào có hình cái đèn là đang cần người phụ.")),
                    V("tro", Lang.T("Chơi một quầy trò chơi"), Lang.T("Quầy nào cũng được, thị trấn hay bốn khu phố đều có.")),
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
            var ch = ChuyenNay; if (ChuaCoi(ch)) foreach (var t in u.F10.Wrap("★ " + FestScene.TitleOf(ch.f) + ": " + ch.hen, w)) { c.TextOutlined(u.F10, t, x, y, Pal.WallYLight, 0); y += 14; }
            y += 5; c.Fill(x, y, w, 9, Pal.Outline); c.Fill(x + 1, y + 1, w - 2, 7, Gone); if (n > 0) c.Fill(x + 1, y + 1, (w - 2) * n / TAM, 7, Pal.Teal); y += 20;
            var im = Art.Img("props/room2-" + Hinh(s.le)); int cx = r.x + r.width / 2; c.Fill(cx - im.w - 8, y, im.w * 2 + 16, im.h * 2 + 14, Pal.A(Pal.Outline, 90)); // tường sau tấm hình
            TopView.Blit(c, im, cx, y + 7 + im.h * 2, 2); if (!du) c.Fill(cx - im.w + 6, y + 13, im.w * 2 - 12, im.h * 2 - 12, Pal.A(Pal.Outline, 120)); // chưa đủ thì lòng hình còn mờ
            y += im.h * 2 + 20; c.TextOutlined(u.F10, s.hinh, cx, y, du ? Pal.WallYLight : Pal.White, 1); y += 18;
            foreach (var q in new[] { du ? Lang.T("Đủ tám việc rồi, tấm hình đang ở trong phòng.") : Lang.T("Làm đủ tám việc thì được tấm hình này đem về treo phòng."), Le.Countdown() + ".", du ? null : Lang.T("Chưa làm hết thì năm sau làm tiếp.") })
                if (q != null) foreach (var t in u.F10.Wrap(q, w)) { if (y > r.yMax - 18) return; c.TextOutlined(u.F10, t, x, y, Cream, 0); y += 14; }
        }

        // ---------- chỗ bấm vô trong khu (lễ ở công viên thị trấn) ----------
        class Diem { public string id, ten, nut; public Vector2 at; public float cao; public Action<Game> vao; }
        static readonly List<Diem> diem = new List<Diem>();
        /// <summary>một chỗ ghé: mã, tên trên bản đồ, chữ trên nút, ô đứng, nhãn cao hơn chỗ đứng mấy điểm</summary>
        static void D(string id, string ten, string nut, float x, float y, float cao, Action<Game> vao) => diem.Add(new Diem { id = id, ten = ten, nut = nut, at = Cho(x, y), cao = cao, vao = vao });
        /// <summary>gọi trong Season.AddStops</summary>
        public static void AddStops(World w) { if (world == w) foreach (var d in diem) Food.stops.Add(new Stop { kind = "khu", id = d.id, name = d.ten, verb = d.nut, pos = d.at, labelY = d.at.y - d.cao }); }
        public static void Vao(Game g, string id)
        {
            var d = diem.Find(x => x.id == id); if (d == null) return; if (id == "chuyen") { VaoChuyen(g); return; }
            if (g.Hour % 24 < MO || g.Hour % 24 >= DONG) { g.ui.Toast(string.Format(Lang.T("Quầy mở {0}h–{1}h"), MO, DONG)); return; }
            Sfx.Play("select"); d.vao(g);
        }

        // trò riêng của lễ: không tốn tiền, mỗi ngày phố chơi ba lượt, chơi hay nhất được ba vé hội chợ
        public const int LUOT = 3, MO = 9, DONG = 22;
        static int Choi(string id) => Life.Today("kc:" + id) ? Life.N("kcn:" + id) : 0;
        /// <summary>người giữ chỗ rủ chơi. id: việc trong sổ; gioi: việc trong sổ khi chơi được ba vé (null là không có)</summary>
        static void Ru(Game g, string id, string gioi, string ten, string mat, string ai, string loi, string het, string nut, Func<Action<int>, IMinigame> tro) => Ru(g, id, gioi, ten, mat, ai, loi, het, (nut, tro));
        static void Ru(Game g, string id, string gioi, string ten, string mat, string ai, string loi, string het, params (string nut, Func<Action<int>, IMinigame> tro)[] ds)
        {
            if (Choi(id) >= LUOT) { Life.Say(g, ten, mat, ai, het); return; }
            void Vo(Func<Action<int>, IMinigame> tro)
            {
                int n = Choi(id) + 1; Life.Mark("kc:" + id); Life.Set("kcn:" + id, n); Sfx.Play("select");
                g.ui.minigame = tro(t =>
                {
                    g.ui.minigame = null; Season.AddTickets(t); Life.Add("hc_choi"); g.Skip(10); Needs.Buff("vui");
                    g.ui.Toast(Lang.T("Được ") + t + Lang.T(" vé hội chợ, đang có ") + Season.Tickets + Lang.T(" vé"));
                    Xong(g, id); if (gioi != null && t >= 3) Xong(g, gioi, false);
                });
            }
            var o = new List<(string, Action)>(); foreach (var (nut, tro) in ds) o.Add((nut, () => Vo(tro))); o.Add((Lang.T("Để lát nữa"), null)); Life.Ask(g, ten, mat, new[] { (ai, loi) }, o.ToArray());
        }

        // ---------- lễ ẩm thực: ba chỗ ăn thử ----------
        class Mon { public string id, ai, mat, ten, nut, chao, an, nem; public int gia; public float no; public string kem; }
        static readonly Tr<Mon[]> _An = new Tr<Mon[]>(() => new[]
        {
            new Mon { id = "xeo", ai = Lang.T("Dì Tám"), mat = "co-qua", ten = Lang.T("Xe bánh xèo"), nut = Lang.T("Ăn bánh xèo"), gia = 35000, no = 45, kem = "nolau", chao = Lang.T("Bánh mới đổ xong nè con, ăn liền cho nóng."),
                an = Lang.T("Vỏ bánh giòn rụm, nhân tôm với giá. Cuốn cải xanh ăn loáng cái hết sạch dĩa."), nem = Lang.T("Dì Tám bẻ cho miếng rìa bánh, giòn rụm, thơm mùi nước cốt dừa.") },
            new Mon { id = "tieu", ai = Lang.T("Anh Bảy"), mat = "khoa", ten = Lang.T("Xe hủ tiếu"), nut = Lang.T("Ăn hủ tiếu"), gia = 40000, no = 50, kem = "am", chao = Lang.T("Em ăn khô hay ăn nước? Nồi nước lèo này anh hầm từ ba giờ sáng tới giờ."),
                an = Lang.T("Nước lèo ngọt xương, có thêm mấy miếng tóp mỡ. Ăn sạch tô, không chừa miếng nước."), nem = Lang.T("Anh Bảy múc cho chén nước lèo với chút hủ tiếu, nóng hổi.") },
            new Mon { id = "hu", ai = Lang.T("Cô Mười"), mat = "co-tu", ten = Lang.T("Gánh tàu hũ"), nut = Lang.T("Ăn tàu hũ"), gia = 15000, no = 14, kem = "vui", chao = Lang.T("Tàu hũ nóng đây con. Nước đường cô thắng với gừng, ăn vô ấm bụng lắm."),
                an = Lang.T("Tàu hũ mềm, nước đường thơm mùi gừng. Ăn xong muốn kêu thêm chén nữa."), nem = Lang.T("Cô Mười hớt cho một miếng mỏng, chan chút nước đường. Bỏ vô miệng là tan.") },
        });
        const int NEM = 5000;
        static void Quan(Game g, int k)
        {
            var m = _An.V[k]; bool roi = (Life.N("anthu") >> k & 1) != 0; var o = new List<(string, Action)>();
            void An(bool phan)
            {
                if (g.money < (phan ? m.gia : NEM)) { g.ui.Toast(Lang.T("Không đủ tiền")); return; }
                string e = Needs.Eat(phan ? m.no : 3, 0, phan ? m.kem : null); if (e != null) { g.ui.Toast(e); return; }
                int gia = phan ? m.gia : NEM; Life.Spend(g, gia); g.dayS.food += gia; g.Skip(phan ? 15 : 3); Life.Set("anthu", Life.N("anthu") | 1 << k);
                Life.Say(g, m.ten, "shipper", "", phan ? m.an : m.nem, () => { if ((Life.N("anthu") & 7) == 7) Xong(g, "nem", false); else if (!roi) g.ui.Toast(string.Format(Lang.T("Ăn thử được {0}/3 món"), Bits(Life.N("anthu") & 7))); });
            }
            o.Add((Lang.T("Lấy một phần") + " (" + Data.K(m.gia) + ")", () => An(true))); o.Add((Lang.T("Nếm thử một miếng") + " (" + Data.K(NEM) + ")", () => An(false))); o.Add((Lang.T("Để lát nữa"), null));
            Life.Ask(g, m.ten, m.mat, new[] { (m.ai, m.chao) }, o.ToArray());
        }
        static int Bits(int v) { int n = 0; for (; v > 0; v >>= 1) n += v & 1; return n; }

        // ---------- người đứng chơi quanh khu ----------
        class Nguoi { public string ten; public float b0, b1; /* b0..b1: đang bận đứng ở chỗ chuyện lễ */ public SpriteRenderer sr; public Sprite[] fr; public Vector2 at; public float h0, h1, noi, pha; public string[] cau; public int lan; }
        static readonly List<Nguoi> ng = new List<Nguoi>(); static float im; static World world;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ng.Clear(); diem.Clear(); cat.Clear(); lo.Clear(); im = khoiT = 0; world = null; tuoiI = tay = beNoi = danP = -1; }

        static Transform goc; static Vector2 g0; // gốc đồ lễ của phố, góc khối công viên
        static Vector2 Cho(float x, float y) => g0 + new Vector2(x, y) * World.T;
        /// <summary>một người: đứng/ngồi kiểu nào, ở ô nào của công viên, từ mấy giờ tới mấy giờ, lâu lâu nói câu nào</summary>
        static void N(string ai, string dang, float x, float y, float h0, float h1, bool lat, params string[] cau)
        {
            string p = "anim/ped-" + ai + "-" + dang + "/f"; var fr = new List<Sprite>(); for (int i = 0; i < 6 && Art.Has(p + i); i++) fr.Add(Art.Spr(p + i, Art.Bottom)); if (fr.Count == 0) return;
            var n = new Nguoi { ten = ai, at = Cho(x, y), fr = fr.ToArray(), h0 = h0, h1 = h1, cau = cau, noi = 2 + ng.Count * 3, pha = ng.Count * 1.3f };
            n.sr = Art.SR("khu-" + ai, n.fr[0], n.at.x, n.at.y, Art.Sort(n.at.y), goc); n.sr.flipX = lat; n.sr.enabled = Ra(Game.I, n); ng.Add(n);
        }
        static SpriteRenderer Dat(string art, float x, float y) { if (!Art.Has(art)) return null; var p = Cho(x, y); return Art.SR("khu-do", Art.Spr(art, Art.Bottom), p.x, p.y, Art.Sort(p.y), goc); }
        static bool Ra(Game g, Nguoi n) => g.Hour % 24 >= n.h0 && g.Hour % 24 < n.h1 && !(g.Hour % 24 >= n.b0 && g.Hour % 24 < n.b1) && (!g.weather.Raining || n.h0 == MO && n.h1 == DONG); // mưa thì khách về, người giữ chỗ vẫn đứng đó

        /// <summary>gọi trong Season.Decorate, lúc dựng map hoặc treo lại</summary>
        public static void Build(World w, Transform root)
        {
            foreach (var r in cat) if (r != null) r.enabled = true; cat.Clear(); // hết lễ thì cây cối trở lại chỗ cũ
            ng.Clear(); diem.Clear(); lo.Clear(); world = null; dangHen = null; var s = Nay; var b = Season.Park(w); if (s == null) return;
            if (b == null || Maps.All[s.map] != w.map) { if (!OMap(w)) return; world = w; im = 6; goc = root; g0 = b == null ? Vector2.zero : new Vector2(b.ox, b.oy) * World.T; DungChuyen(w); return; } // chuyện lễ có khi nằm ngoài khu chơi (8/3 ở trước phòng trọ)
            world = w; im = 6; goc = root; g0 = new Vector2(b.ox, b.oy) * World.T;
            if (w.map.town) Don(w, 1.2f, 1.6f, 15.6f, 5.2f); // dọn cây trên hai thảm cỏ phía trên cho có chỗ bày
            if (s.le == "he") { g0.x = World.WPX; Don(w, -.4f, BIEN0, 5, BIEN1 - BIEN0); } // bãi cát ở mép phải map, ngang hàng với công viên
            if (s.le == "trai") Trai(); else if (s.le == "an") An(); else if (s.le == "p8") P8(); else if (s.le == "hoa") Hoa(); else if (s.le == "sn") Sn(); else if (s.le == "he") He(); else if (s.le == "nhac") Nhac();
            if (s.le != "p8" || w.home != null) DungChuyen(w);
        }
        static readonly List<Vector2> lo = new List<Vector2>(); static float khoiT; static int khoiI; // chỗ bốc khói
        static readonly List<SpriteRenderer> cat = new List<SpriteRenderer>(); // cây cối đang cất tạm
        static void Don(World w, float x, float y, float rong, float cao)
        {
            var o = Cho(x, y); var r = new Rect(o.x, o.y, rong * World.T, cao * World.T); int n = cat.Count; w.canh?.Trong(r, cat);
            foreach (var t in w.treeSrs) if (t.enabled && r.Contains(new Vector2(t.transform.localPosition.x, -t.transform.localPosition.y))) cat.Add(t);
            for (int i = n; i < cat.Count; i++) cat[i].enabled = false;
        }
        /// <summary>đồ có đèn: qua Season.Put để tối còn sáng</summary>
        static void Den(string art, float x, float y) { var p = Cho(x, y); Season.Put(art, p.x, p.y); }

        // công viên ẩm thực: bên trái là lò nướng của cô Út, bên phải xe bánh xèo với xe hủ tiếu, gánh tàu hũ ở giữa, khách ngồi ăn dưới dù
        static void An()
        {
            Den("kl-an-lo0", 2.7f, 5.1f); Den("kl-an-lo1", 4.4f, 5.1f); lo.Add(Cho(2.7f, 3.5f)); lo.Add(Cho(4.4f, 3.5f)); N("ut", "idle-down", 3.55f, 4.5f, MO, DONG, false, Lang.T("Con rảnh không, vô phụ cô nướng một tay với!"), Lang.T("Xiên này cô ướp từ tối qua, thơm lắm nghen."));
            Dat("fest/an-thung", 1.7f, 3.9f); Dat("fest/an-chum", 5.5f, 4.2f);
            N("uncle", "idle-side", 1.5f, 6.2f, 10, 21, false, Lang.T("Đứng đây nãy giờ, ngửi mùi thôi cũng đói."), Lang.T("Cho chú hai xiên, đừng để khét nghen Út."));
            N("be", "idle-down", 5.7f, 6.1f, 10, 20, false, Lang.T("Con ăn được năm xiên lận đó!"), Lang.T("Mẹ ơi, con muốn ăn xiên nữa."));
            D("nuong", Lang.T("Lò nướng của cô Út"), Lang.T("Phụ nướng xiên"), 3.6f, 6f, 56, g => Ru(g, "nuong", "gioi", Lang.T("Lò nướng của cô Út"), "co-ut", Lang.T("Cô Út"), Lang.T("Khách đông quá, con phụ cô canh hai cái lò này nghen. Khách dặn nướng sao thì mình làm vậy."), Lang.T("Nay con phụ cô nhiều rồi, đi vòng vòng chơi đi. Mai quay lại nghen."), Lang.T("Dạ, để con nướng cho"), d => new SkewerGrill(d)));
            Den("kl-an-xe0", 12.1f, 3.8f); N("nonla", "idle-down", 10.5f, 4f, MO, DONG, false, Lang.T("Bánh xèo nóng giòn đây bà con ơi!"), Lang.T("Đổ bánh phải nghe nó kêu xèo xèo mới ngon."));
            Den("kl-an-xe1", 15.1f, 3.8f); N("man", "idle-down", 16.7f, 4f, MO, DONG, false, Lang.T("Hủ tiếu nóng đây, ghé ăn đi em ơi!"), Lang.T("Hết tóp mỡ rồi, để anh chạy về lấy thêm."));
            D("xeo", _An.V[0].ten, _An.V[0].nut, 11.8f, 4.6f, 44, g => Quan(g, 0)); D("tieu", _An.V[1].ten, _An.V[1].nut, 15f, 4.6f, 44, g => Quan(g, 1));
            Dat("fest/kl-an-ban0", 12.2f, 6.8f); Dat("fest/kl-an-ban0", 15.4f, 6.8f); N("girl", "sit-down", 11.7f, 5.35f, 10, 22, false, Lang.T("Bánh xèo ở đây có tới mười mấy loại rau lận."), Lang.T("No quá rồi mà thấy tàu hũ vẫn muốn ăn thêm."));
            N("long", "sit-down", 12.75f, 5.35f, 11, 21, false, Lang.T("Ăn từ đầu dãy tới cuối dãy là khỏi ăn cơm luôn.")); N("coba", "sit-down", 15.4f, 5.35f, 9, 20, false, Lang.T("Tô hủ tiếu này nước ngọt xương thiệt, không phải bột ngọt."));
            N("vendor", "idle-down", 7.2f, 6.2f, MO, DONG, false, Lang.T("Ai tàu hũ nước đường hông?"), Lang.T("Gánh này cô gánh hơn hai chục năm rồi đó con.")); D("hu", _An.V[2].ten, _An.V[2].nut, 7.3f, 6.7f, 48, g => Quan(g, 2));
        }
        // tuần lễ 8/3: bên trái là quầy bông chị Thảo ra bán phụ bạn, bên phải là xe quà, Tít đứng lựa quà cho mẹ
        static void P8()
        {
            Den("kl-p8-xe0", 2.9f, 3.9f); Dat("fest/kl-p8-ke0", 5.9f, 4.1f); for (int i = 0; i < 6; i++) Dat("fest/kl-p8-xo" + i, i < 3 ? 1.7f + i * 1.15f : 5.2f + (i - 3) * 1.15f, i < 3 ? 4.85f : 5.05f);
            N("thao", "idle-down", 4.6f, 4.2f, MO, DONG, false, Lang.T("Ai lựa bông cứ coi thoải mái nha, không mua cũng không sao."), Lang.T("Nhỏ bạn chị đi chợ đầu mối từ hai giờ sáng mới có bông tươi vầy đó."));
            N("man", "idle-side", 2f, 6.3f, 9, 21, false, Lang.T("Cưới bảy năm rồi mà anh không nhớ vợ thích bông gì. Chết thiệt."), Lang.T("Năm ngoái tặng bông rồi, năm nay chẳng lẽ tặng bông nữa ta."));
            N("girl", "idle-side", 7.3f, 6.3f, 10, 22, true, Lang.T("Mua tặng mình luôn chớ đợi ai tặng."), Lang.T("Em lấy bó này nha chị Thảo, khỏi gói cũng được."));
            D("goi", Lang.T("Quầy bông của chị Thảo"), Lang.T("Phụ gói bông"), 4.6f, 5.9f, 66, g => Ru(g, "goi", "y", Lang.T("Quầy bông của chị Thảo"), "thao", Lang.T("Chị Thảo"), Lang.T("Quầy này của nhỏ bạn chị, mấy bữa nay đông quá nên chị ra phụ. Em phụ chị gói mấy bó nha?"), Lang.T("Nay em phụ chị nhiều rồi, đi chơi đi. Mai rảnh ghé nữa nha."), Lang.T("Dạ, để em gói cho"), d => new BouquetWrap(d)));
            Den("kl-p8-xe1", 12.3f, 3.9f); Dat("fest/kl-p8-ke1", 15.7f, 3.6f); N("chimai", "idle-down", 10.6f, 4.1f, MO, DONG, false, Lang.T("Quà 8 tháng 3 đây, ghé lựa đi mấy đứa ơi!"), Lang.T("Gấu bông còn đúng một con thôi đó."));
            N("tit", "idle-down", 13.9f, 5f, 9, 22, false, Lang.T("Mua gì giờ ta..."), Lang.T("Anh ơi, lại đây chỉ em cái này với!")); D("chon", Lang.T("Xe quà"), Lang.T("Lựa quà giùm Tít"), 13.7f, 5.6f, 38, QuaTit);
            Dat("fest/kl-p8-ghe", 15.7f, 6.5f); N("ongtam", "sit-down", 15.4f, 6.55f, 9, 20, false, Lang.T("Bà xã ông lựa bông nãy giờ chưa xong. Ông ngồi đây chờ, quen rồi."), Lang.T("Ngồi đây coi người ta mua bông cũng vui."));
            N("be", "idle-side", 11.2f, 5.9f, 9, 20, false, Lang.T("Con mua cho bà ngoại một bông thôi, mà phải là bông bự nhất."));
        }
        // Tít để dành tiền mua quà cho mẹ, mỗi năm mẹ nó cần một thứ khác. Mình chỉ giùm một lần, sau đó nó khoe đã mua rồi
        static void QuaTit(Game g)
        {
            string ten = Lang.T("Xe quà"), ai = Lang.T("Tít"); int nam = RealTime.Now.Year, k = nam % 3;
            if (Life.N("qua_tit") == nam) { Life.Say(g, ten, "tit", ai, Lang.T("Em mua rồi nè anh. Em giấu trong cặp, anh đừng nói mẹ em nghe nha.")); return; }
            string can = k == 0 ? Lang.T("Mẹ em rửa chén hoài nên tay khô nứt hết trơn, tối nào cũng than rát.") : k == 1 ? Lang.T("Mẹ em cột tóc bằng cọng thun không à, bữa nào gỡ ra cũng la đau.") : Lang.T("Đi ngang nhà nào có bông là mẹ em đứng lại khen, mà nhà em đâu có bông gì đâu.");
            void Lay(int c)
            {
                Life.Set("qua_tit", nam); Sfx.Play("select"); Needs.Buff("vui");
                string s = c != k ? Lang.T("Cái này hả anh? Dạ, em cũng thấy đẹp. Mẹ em nói em tặng gì mẹ cũng thích hết.") : k == 0 ? Lang.T("Ừ ha! Vậy mà nãy giờ em không nghĩ ra. Chắc mẹ em thích lắm.") : k == 1 ? Lang.T("Đúng rồi! Có cây kẹp này là mẹ em khỏi cột cọng thun nữa.") : Lang.T("Bó này vừa đủ tiền luôn nè! Tối em để lên bàn ăn cho mẹ thấy.");
                Life.Say(g, ten, "tit", ai, s, () => Xong(g, "chon", false));
            }
            Life.Ask(g, ten, "tit", new[] { (ai, Lang.T("Anh ơi, em để dành được bốn chục ngàn, tính mua quà cho mẹ mà không biết lựa cái nào. ") + can) }, (Lang.T("Tuýp kem thoa tay"), () => Lay(0)), (Lang.T("Cây kẹp tóc"), () => Lay(1)), (Lang.T("Bó cúc nhỏ"), () => Lay(2)), (Lang.T("Để lát nữa"), null));
        }
        // tuần đường hoa: bên trái là cổng bông, anh Phúc chụp hình giùm bà con; bên phải Dì Nga chăm ba bồn bông
        static readonly SpriteRenderer[] bon = new SpriteRenderer[3]; static SpriteRenderer binh; static int tuoiI = -1; static float tuoiT;
        static void Hoa()
        {
            Den("kl-hoa-xecong", 3.7f, 5f); N("my", "idle-down", 3.1f, 5.4f, 9, 21, false, Lang.T("Khoan chụp nha, để em vuốt lại tóc cái."), Lang.T("Đứng bên nào cho đẹp ta?")); N("girl", "idle-down", 4.4f, 5.4f, 9, 21, false, Lang.T("Chụp lẹ đi, em cười mỏi miệng rồi nè."));
            N("phuc", "idle-side", 6.2f, 6.2f, MO, DONG, true, Lang.T("Sáng giờ chụp mấy trăm tấm, toàn hình người ta không à."), Lang.T("Chờ nắng xiên xiên chụp bông mới lên màu."));
            D("chup", Lang.T("Góc chụp hình"), Lang.T("Chụp hình giùm"), 5.2f, 6.3f, 46, g => Ru(g, "chup", "dep", Lang.T("Góc chụp hình"), "phuc", Lang.T("Anh Phúc"), Lang.T("Ai đi ngang cũng nhờ chụp giùm, anh đứng từ sáng tới giờ rồi. Em bấm phụ anh mấy tấm nha?"), Lang.T("Nay em chụp giùm anh nhiều rồi đó. Đi coi bông đi, mai rảnh ghé lại nha."), Lang.T("Dạ, để em chụp cho"), d => new FlowerPhoto(d)));
            Dat("fest/kl-hoa-voi", 13.4f, 3.5f); Dat("fest/kl-hoa-gau", 10.7f, 3.4f); Dat("fest/kl-hoa-gau", 16.2f, 3.2f); N("dinga", "idle-down", 16.8f, 4.6f, MO, DONG, false, Lang.T("Con ơi, phụ dì tưới mấy bồn bông này nghen. Nắng quá nó héo hết trơn."), Lang.T("Bông này phường giao cho xóm mình lo đó."));
            for (int i = 0; i < 3; i++) { int k = i; float x = 11.3f + i * 2.1f; bon[i] = Dat("fest/kl-hoa-bon" + ((TuoiRoi >> i & 1) != 0 ? i + 1 : 0), x, 5.2f); D("tuoi" + i, Lang.T("Bồn bông"), Lang.T("Tưới bông"), x, 5.9f, 42, g => Tuoi(g, k)); }
            binh = Dat("fest/kl-hoa-binh", 11.3f, 4f); if (binh != null) { binh.enabled = false; binh.sortingOrder += 40; } tuoiI = -1; tuoiT = 0;
            N("be", "idle-side", 11.9f, 3.9f, 9, 20, false, Lang.T("Con voi này làm bằng cây thiệt luôn hả cô?")); N("uncle", "idle-side", 9.9f, 5.9f, 9, 21, false, Lang.T("Đi coi bông mà coi người nhiều hơn coi bông."));
        }
        static int TuoiRoi => Life.N("tuoi:n") == RealTime.Now.Year ? Life.N("tuoi:b") : 0; // bồn nào tưới rồi thì nở hết đợt lễ
        static void Tuoi(Game g, int i)
        {
            if (tuoiI >= 0) return; if ((TuoiRoi >> i & 1) != 0) { g.ui.Toast(Lang.T("Bồn này còn ướt, khỏi tưới thêm.")); return; }
            tuoiI = i; tuoiT = 1.6f; Sfx.Play("splash", .4f, 1.3f);
        }
        static void TuoiTick(Game g)
        {
            if (tuoiI < 0 || bon[tuoiI] == null) return; float cu = tuoiT; tuoiT -= Film.Dt; var p = Cho(11.3f + tuoiI * 2.1f, 5.2f);
            if (binh != null) { binh.enabled = tuoiT > 0; binh.transform.localPosition = new Vector3(p.x + 13, -(p.y - 24 - Mathf.Abs(Mathf.Sin(tuoiT * 5)) * 2), binh.transform.localPosition.z); binh.transform.localRotation = Quaternion.Euler(0, 0, 18); }
            if ((int)(cu * 5) != (int)(tuoiT * 5) && tuoiT > 0) g.fx.Spawn(g.fx.Splash, p.x + Random.Range(-9f, 5f), p.y - 9, 0);
            if (tuoiT > 0) return; int k = tuoiI, b = TuoiRoi | 1 << k; tuoiI = -1; Life.Set("tuoi:n", RealTime.Now.Year); Life.Set("tuoi:b", b); bon[k].sprite = Art.Spr("fest/kl-hoa-bon" + (k + 1), Art.Bottom); Sfx.Play("pick", .7f, 1.2f); g.Skip(3);
            if (b != 7) { g.ui.Toast(string.Format(Lang.T("Tưới được {0}/3 bồn"), Bits(b))); return; }
            Needs.Buff("vui"); Life.Say(g, Lang.T("Bồn bông"), "di-nga", Lang.T("Dì Nga"), Lang.T("Có nước vô cái là tươi liền ha con. Cảm ơn con nghen, nãy giờ dì xách nước muốn rụng tay."), () => Xong(g, "tuoi", false));
        }
        // sinh nhật Giao Lẹ: bên trái là bàn bánh dài, bên phải là xe bong bóng. Ba đứa nhỏ mỗi đứa thích một màu (mỗi năm đổi màu), mình lấy đúng trái đem qua cho từng đứa
        class Be { public string hinh, xin, lac, ung; public string[] doi, co; public float x, y; } // xin: hỏi thì nói màu; lac: đưa sai màu; ung: đúng màu; doi, co: câu nói chơi lúc chưa có, lúc có rồi
        static readonly Tr<Be[]> _Be = new Tr<Be[]>(() => new[]
        {
            new Be { hinh = "be", x = 14.6f, y = 5.2f, xin = Lang.T("Con thích trái màu {0} đó chú."), lac = Lang.T("Trái này cũng đẹp, mà con thích màu {0} hơn."), ung = Lang.T("Đúng màu con thích nè! Con cảm ơn chú."),
                doi = new[] { Lang.T("Con cũng muốn một trái mà đông quá, con chen không nổi."), Lang.T("Bong bóng kìa chú!") }, co = new[] { Lang.T("Chú coi nè, nó kéo tay con lên luôn á."), Lang.T("Tối nay con cột nó ở đầu giường.") } },
            new Be { hinh = "nhoc", x = 7.3f, y = 6.1f, xin = Lang.T("Cho con trái màu {0} nha chú, lần này con cột vô tay."), lac = Lang.T("Không phải màu này chú ơi, màu {0} mới đúng."), ung = Lang.T("A, đúng rồi! Con cảm ơn chú."),
                doi = new[] { Lang.T("Hồi nãy con làm bay mất một trái rồi."), Lang.T("Trái của con bay lên ngọn cây luôn rồi chú ơi.") }, co = new[] { Lang.T("Con cột hai vòng rồi, khỏi bay luôn.") } },
            new Be { hinh = "tit", x = 16.4f, y = 6.3f, xin = Lang.T("Em lấy trái màu {0} nha anh, để em cột vô ba lô."), lac = Lang.T("Màu này nhỏ bạn em có rồi, anh đổi giùm em trái màu {0} đi."), ung = Lang.T("Trái này đó! Cảm ơn anh nha."),
                doi = new[] { Lang.T("Em lớn rồi mà xin bong bóng có kỳ không anh?"), Lang.T("Anh ơi, xin giùm em một trái đi!") }, co = new[] { Lang.T("Cột vô ba lô rồi nè anh, đi đâu tụi bạn cũng thấy em liền."), Lang.T("Em ăn hai miếng bánh rồi, no quá trời luôn.") } },
        });
        static readonly Tr<string[]> _Mau = new Tr<string[]>(() => new[] { Lang.T("đỏ"), Lang.T("hồng"), Lang.T("xanh"), Lang.T("trắng") }); // cùng thứ tự với fest/kl-sn-bong0..3
        static readonly Nguoi[] beNg = new Nguoi[3]; static readonly SpriteRenderer[] beBong = new SpriteRenderer[3]; static SpriteRenderer tayBong; static int tay = -1; static float nghieng, tayX; // tay: đang cầm trái màu nào
        static int BongRoi => Life.N("bong:n") == RealTime.Now.Year ? Life.N("bong:b") : 0;
        static int MauBe(int i) => (RealTime.Now.Year + i) % 4;
        static void Sn()
        {
            Den("kl-sn-xebanh", 3.7f, 5.2f); Dat("fest/sn-qua", 1.5f, 4.1f); Dat("fest/sn-ech", 6.5f, 5.2f); N("girl", "idle-down", 5.3f, 4.2f, MO, DONG, false, Lang.T("Ai chưa có bánh thì lại đây nha, còn nhiều lắm."), Lang.T("Ổ bánh này đặt từ tuần trước, phải kêu xe tải chở tới lận."));
            N("long", "idle-side", 1.5f, 6.3f, 9, 21, false, Lang.T("Tui bên app kia mà nghe có bánh là tui qua liền."), Lang.T("Năm sau bên tui cũng làm tiệc, ông nhớ qua ăn nha.")); N("thao", "idle-side", 5.9f, 6.4f, 10, 21, true, Lang.T("Chị tính ăn một miếng thôi mà giờ miếng thứ ba rồi."), Lang.T("Trái tim trên bánh là sô cô la hả em? Chị để dành ăn sau cùng."));
            D("cat", Lang.T("Bàn bánh sinh nhật"), Lang.T("Phụ cắt bánh"), 3.7f, 6.1f, 56, g => Ru(g, "cat", "deu", Lang.T("Bàn bánh sinh nhật"), "khach-nu", Lang.T("Chị văn phòng"), Lang.T("Bánh dài vầy mà nãy giờ chưa ai dám cắt. Em phụ chị cắt mời bà con nha?"), Lang.T("Nay em cắt giùm chị nhiều rồi đó, đi ăn bánh đi. Mai rảnh lại ghé nha."), Lang.T("Dạ, để em cắt cho"), d => new CakeCut(d)));
            Den("kl-sn-xebong", 12f, 4.4f); N("man", "idle-down", 10.2f, 4.7f, MO, DONG, false, Lang.T("Bong bóng phát miễn phí nha mấy đứa!"), Lang.T("Anh bơm bong bóng từ sáng tới giờ, mỏi tay muốn chết.")); D("bong", Lang.T("Xe bong bóng"), Lang.T("Lấy bong bóng"), 11.8f, 5.2f, 60, LayBong);
            Dat("fest/kl-sn-ghe", 12.6f, 6.7f); N("dinga", "sit-down", 12.2f, 6.75f, 9, 21, false, Lang.T("Tụi nhỏ cầm bong bóng chạy vòng vòng, dì ngó theo mà chóng mặt."), Lang.T("Con cắt bánh chưa? Nhớ chừa cho dì một miếng nghen."));
            tay = -1; nghieng = 0; for (int i = 0; i < 3; i++)
            {
                int k = i; var b = _Be.V[i]; bool co = (BongRoi >> i & 1) != 0; N(b.hinh, "idle-down", b.x, b.y, MO, DONG, false, co ? b.co : b.doi); beNg[i] = ng[ng.Count - 1];
                beBong[i] = Dat("fest/kl-sn-bong" + MauBe(i), b.x + .62f, b.y - .42f); beBong[i].sortingOrder += 12; beBong[i].enabled = co; D("be" + i, b.hinh == "tit" ? Lang.T("Tít") : b.hinh == "be" ? Lang.T("Bé gái") : Lang.T("Thằng nhỏ"), Lang.T("Đưa bong bóng"), b.x, b.y + .4f, 38, g => DuaBong(g, k));
            }
            tayBong = Dat("fest/kl-sn-bong0", 0, 0); tayBong.enabled = false;
        }
        static void LayBong(Game g)
        {
            string ten = Lang.T("Xe bong bóng"), ai = Lang.T("Anh văn phòng"); var o = new List<(string, Action)>(); var mau = new[] { Lang.T("Trái đỏ"), Lang.T("Trái hồng"), Lang.T("Trái xanh"), Lang.T("Trái trắng") };
            for (int i = 0; i < 4; i++) { int k = i; if (k != tay) o.Add((mau[i], () => { tay = k; Sfx.Play("pick"); })); }
            o.Add((Lang.T("Để lát nữa"), null));
            Life.Ask(g, ten, "khoa", new[] { (ai, BongRoi == 7 ? Lang.T("Đứa nào cũng có bong bóng rồi, cảm ơn em nha. Còn dư mấy trái nè, em thích thì lấy một trái cầm chơi.") : tay >= 0 ? string.Format(Lang.T("Em đang cầm trái màu {0} đó. Muốn đổi trái khác hả?"), _Mau.V[tay]) : Lang.T("Còn ba đứa nhỏ chưa có bong bóng mà anh kẹt ở đây hoài. Em đem qua giùm anh nha? Nhớ hỏi màu trước, hồi nãy anh đưa trật màu là nó bắt đổi.")) }, o.ToArray());
        }
        static void DuaBong(Game g, int i)
        {
            var b = _Be.V[i]; int m = MauBe(i); bool co = (BongRoi >> i & 1) != 0; var n = beNg[i]; string noi = co ? b.co[0] : string.Format(tay < 0 ? b.xin : b.lac, _Mau.V[m]);
            if (!co && tay == m)
            {
                noi = b.ung; tay = -1; int k = BongRoi | 1 << i; Life.Set("bong:n", RealTime.Now.Year); Life.Set("bong:b", k); beBong[i].enabled = true; n.cau = b.co; n.lan = 0; Sfx.Play("coin", .7f); g.Skip(2);
                if (k == 7) { Needs.Buff("vui"); Xong(g, "bong", false); } else g.ui.Toast(string.Format(Lang.T("Đưa được {0}/3 trái bong bóng"), Bits(k)));
            }
            im = 6; n.noi = 14; g.ui.Say(() => n.at + new Vector2(0, -34), noi); beNoi = i;
        }
        static int beNoi = -1;
        static void BongTick(Game g)
        {
            if (tayBong == null || beBong[0] == null) return; float t = Time.time;
            for (int i = 0; i < 3; i++) { beBong[i].enabled = (BongRoi >> i & 1) != 0 && beNg[i].sr != null && beNg[i].sr.enabled; beBong[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.4f + i * 2) * 5); }
            bool cam = tay >= 0 && g.home == null && g.ui.minigame == null; tayBong.enabled = cam; if (!cam) return;
            float v = (g.P.x - tayX) / Mathf.Max(Film.Dt, .001f); tayX = g.P.x; nghieng = Mathf.Lerp(nghieng, Mathf.Clamp(v * .16f, -26, 26), Film.Dt * 5); string h = "fest/kl-sn-bong" + tay; if (!tayBong.sprite.name.Contains("bong" + tay + "|")) tayBong.sprite = Art.Spr(h, Art.Bottom);
            tayBong.transform.localPosition = new Vector3(g.P.x + 9, -(g.P.y - 8), tayBong.transform.localPosition.z); tayBong.transform.localRotation = Quaternion.Euler(0, 0, nghieng + Mathf.Sin(t * 1.7f) * 4); tayBong.sortingOrder = Art.Sort(g.P.y) + 12;
        }
        // đón hè: dải cát hẹp chừng ba ô ở mép phải Biển Hạnh Phúc. Trên là quầy kem, giữa là sân bóng chuyền ba đứa nhỏ đang chơi, dưới là dù của chị Thảo
        const float BIEN0 = 1, BIEN1 = 20; // khúc cát dành cho khu lễ (ô, tính từ hàng trên của công viên)
        /// <summary>khúc bãi cát đang có khu lễ, vỏ sò đừng nằm trong đó (Shells.cs)</summary>
        public static bool TrenCat(World w, float y) { if (Nay?.le != "he") return false; var b = Season.Park(w); return b != null && y > (b.oy + BIEN0 - 2) * World.T && y < (b.oy + BIEN1 + 2) * World.T; }
        static SpriteRenderer banh, banhBong; static float banhT; static int banhTu, banhToi; static readonly Vector2[] banhCho = { new Vector2(.8f, 7.6f), new Vector2(2.3f, 7.5f), new Vector2(2.3f, 11.1f), new Vector2(.7f, 11.2f) }; // bé gái, thằng nhỏ, Tít; chỗ trống cạnh Tít là của mình
        static void He()
        {
            Den("kl-he-xequay", 1.6f, 4.9f); N("uncle", "idle-down", 1.7f, 4.1f, MO, DONG, false, Lang.T("Kem đây, nước mía đây! Nắng vầy làm một ly cho đã bà con ơi!"), Lang.T("Nước đá chở ra từ sáng mà giờ chảy gần hết rồi."));
            D("mat", Lang.T("Quầy kem bãi biển"), Lang.T("Ăn kem"), -.3f, 3.4f, 40, Kem); // chỗ ghé hơi lệch lên trên: đứng ở mép phải map thì mấy thẻ đơn che góc trên màn hình
            Dat("fest/kl-he-luoi", 1.6f, 9.6f); N("be", "idle-down", banhCho[0].x, banhCho[0].y, MO, DONG, false, Lang.T("Chú vô chơi với tụi con đi, đang thiếu một người!"), Lang.T("Ai làm rớt banh xuống nước là phải đi lượm đó!")); N("nhoc", "idle-down", banhCho[1].x, banhCho[1].y, MO, DONG, false, Lang.T("Con đỡ giỏi lắm đó, chú chơi thử là biết."), Lang.T("Hồi nãy sóng cuốn trái banh ra xa thiệt xa luôn.")); N("tit", "idle", banhCho[2].x, banhCho[2].y, MO, DONG, false, Lang.T("Anh đứng bên trái đi, em canh bên phải cho."), Lang.T("Cát nóng quá, phải chạy hoài mới chịu nổi."));
            D("banh", Lang.T("Sân bóng chuyền"), Lang.T("Chơi bóng chuyền"), -.3f, 8.4f, 40, g => { if (TitBan(g)) { g.ui.Toast(Lang.T("Tít đang ngồi coi dép phía dưới kia, sân còn thiếu người.")); return; } Ru(g, "banh", "lau", Lang.T("Sân bóng chuyền"), "tit", Lang.T("Tít"), Lang.T("Anh ơi, bên em thiếu một người nè! Anh vô đứng với em đi. Hai đứa kia nhỏ vậy chớ đánh dữ lắm đó."), Lang.T("Thôi em mỏi tay quá rồi. Mai mình chơi tiếp nha anh."), Lang.T("Vô chơi"), d => new BeachVolley(d)); });
            banhBong = Dat("fest/kl-he-banh", 1, 8); banh = Dat("fest/kl-he-banh", 1, 8); if (banhBong != null) banhBong.color = new Color(.1f, .08f, .16f, .3f); banhTu = 0; banhToi = 2; banhT = 0;
            N("long", "sit-side", .6f, 12.9f, 10, 20, false, Lang.T("Tui giao đơn xuống đây rồi ngồi luôn từ nãy giờ. Ông đừng nói ai nghe nha."), Lang.T("Bữa nay sóng êm, ngồi nhìn hoài không chán."));
            Dat("fest/kl-he-du", 2.5f, 16.1f); var khan = Dat("fest/kl-he-khan", 1.1f, 17); if (khan != null) khan.sortingOrder -= 200; N("thao", "sit-down", 1.1f, 16.7f, 9, 18, false, Lang.T("Chị đem theo ba cuốn sách mà từ sáng tới giờ mới đọc được hai trang."), Lang.T("Gió mát quá, đọc một chút là buồn ngủ."));
            Dat("fest/kl-he-dai", 2.2f, 19.7f); Dat("fest/kl-he-xo", 3.6f, 19.9f); N("ongtam", "idle-side", .5f, 18.9f, 6, 19, false, Lang.T("Ông dắt bà xã ra đây hóng gió, ngoài này bả dễ thở hơn."), Lang.T("Bả đi dọc bãi kiếm vỏ sò rồi, ông đứng đây chờ."));
        }
        /// <summary>ba đứa nhỏ chuyền trái banh qua lại trên lưới</summary>
        static void BanhTick(Game g)
        {
            if (banh == null || banhBong == null) return; bool on = g.Hour % 24 >= MO && g.Hour % 24 < DONG; banh.enabled = banhBong.enabled = on; if (!on) return;
            banhT += Film.Dt / 1.35f; if (banhT >= 1) { banhT = 0; banhTu = banhToi; banhToi = banhTu == 2 ? Random.Range(0, 2) : !TitBan(g) && Random.value < .75f ? 2 : 1 - banhTu; }
            var p = Vector2.Lerp(Cho(banhCho[banhTu].x, banhCho[banhTu].y), Cho(banhCho[banhToi].x, banhCho[banhToi].y), banhT); float h = 15 + 4 * 30 * banhT * (1 - banhT);
            banhBong.transform.localPosition = new Vector3(p.x, -(p.y + 1), banhBong.transform.localPosition.z); banhBong.transform.localScale = new Vector3(1, .5f, 1); banhBong.sortingOrder = Art.Sort(p.y) - 40;
            banh.transform.localPosition = new Vector3(p.x, -(p.y - h), banh.transform.localPosition.z); banh.sortingOrder = Art.Sort(p.y) + 14; banh.flipX = (int)(Time.time * 6) % 2 == 0;
        }
        static void Kem(Game g)
        {
            string ten = Lang.T("Quầy kem bãi biển"), ai = Lang.T("Chú bán kem"); var o = new List<(string, Action)>();
            void An(int gia, float no, string noi)
            {
                if (g.money < gia) { g.ui.Toast(Lang.T("Không đủ tiền")); return; }
                string e = Needs.Eat(no, 2, "vui"); if (e != null) { g.ui.Toast(e); return; }
                Life.Spend(g, gia); g.dayS.food += gia; g.Skip(6); Life.Say(g, ten, "shipper", "", noi, () => Xong(g, "mat", false));
            }
            o.Add((Lang.T("Kem ốc quế") + " (" + Data.K(15000) + ")", () => An(15000, 4, Lang.T("Kem chảy nhanh quá, phải liếm vòng vòng cho kịp. Lạnh buốt hết răng."))));
            o.Add((Lang.T("Ly nước mía") + " (" + Data.K(12000) + ")", () => An(12000, 3, Lang.T("Nước mía ép với trái tắc, đá xay lạnh ngắt. Uống một hơi hết nửa ly."))));
            o.Add((Lang.T("Để lát nữa"), null)); Life.Ask(g, ten, "chu-ba", new[] { (ai, Lang.T("Nắng quá con ha. Ăn cây kem hay uống ly nước mía cho mát? Mía chú mới ép xong.")) }, o.ToArray());
        }
        // tuần âm nhạc: bên trái là sân khấu của Duy với anh đánh trống lân, đang thiếu người hát; bên phải có tấm trải ngồi nghe với cây organ ai đánh cũng được. Lại gần sân khấu thì nhạc nền nhỏ dần, nghe tiếng đàn của Duy
        const float SKX = 3.65f, SKY = 5.3f; static float danT; static int danI, danAm, danP = -1; // giữa mép trước sân khấu; Duy đang gảy tới tiếng thứ mấy; đã gảy sẵn mấy nốt vô bộ nhớ; ngồi xuống đánh organ lúc đã kêu bao nhiêu tiếng
        static void Nhac()
        {
            Den("kl-nhac-xeman", SKX, 2.8f); var san = Dat("fest/kl-nhac-san", SKX, SKY); if (san != null) san.sortingOrder = Art.Sort(Cho(0, 2.8f).y) + 1; danT = 0; danI = danAm = 0; danP = -1;
            N("drum", "idle-down", 4.9f, 3.35f, MO, DONG, false, Lang.T("Tui quen tay trống lân, đánh trống này phải nhẹ tay lại."), Lang.T("Đánh chung với ban nhạc khó hơn đánh trống lân nhiều.")); Dat("fest/kl-nhac-trong", 4.9f, 4.1f); Dat("fest/kl-nhac-mic", 3.7f, 4.7f);
            N("duy", "dan", 2.2f, 4.5f, MO, DONG, false, Lang.T("Có ai biết hát không, lên hát với tụi em cho vui!"), Lang.T("Bài này em mới tập hôm qua, sai chỗ nào bà con bỏ qua nha."), Lang.T("Anh shipper ơi, lên đây hát với em một bài đi!"));
            Dat("fest/nhac-loa", 1.3f, 5.7f); Dat("fest/nhac-loa", 6.1f, 5.7f); N("girl", "idle", 2.4f, 6.5f, 9, 22, false, Lang.T("Em đứng sát loa quá, giờ tai còn lùng bùng.")); N("uncle", "idle", 5f, 6.5f, 9, 21, false, Lang.T("Tui đi mua ổ bánh mì mà đứng đây nghe hết ba bài rồi.")); N("long", "idle", 1.2f, 6.4f, 17, 22, false, Lang.T("Hết ca rồi, đứng nghe chút rồi về ngủ.")); N("thao", "idle", 6.2f, 6.4f, 17, 22, false, Lang.T("Tan làm về nghe được mấy bài vầy là hết mệt liền."));
            D("hat", Lang.T("Sân khấu của Duy"), Lang.T("Lên hát"), 3.7f, 6.1f, 60, LenHat);
            var tham = Dat("fest/kl-nhac-tham", 11.8f, 6.2f); if (tham != null) tham.sortingOrder -= 200; N("ongtam", "sit-side", 11.1f, 5.3f, 9, 21, true, Lang.T("Hồi trẻ ông cũng ôm đàn hát cho bà xã nghe hoài."), Lang.T("Tai ông hơi lãng rồi, ngồi đây nghe là vừa.")); N("coba", "sit-side", 12.6f, 5.9f, 15, 22, true, Lang.T("Nhạc bây giờ cô không rành, mà nghe thằng Duy đàn cũng thấy đã."));
            D("nghe", Lang.T("Tấm bạt trên cỏ"), Lang.T("Ngồi nghe nhạc"), 11.8f, 6f, 46, NgoiNghe);
            Dat("fest/kl-nhac-organ", 15.4f, 4.3f); N("my", "idle-side", 16.8f, 4.5f, 9, 21, true, Lang.T("Em biết đánh đúng một bài, đánh hoài tụi bạn em bỏ đi hết rồi."), Lang.T("Đàn này để đây cho ai đánh cũng được đó anh.")); N("nhoc", "idle-side", 13.9f, 4.7f, 9, 20, false, Lang.T("Con bấm có một phím mà nó kêu lớn quá trời."), Lang.T("Chú đánh bài gì vui vui đi chú!"));
            D("thu", Lang.T("Cây organ công cộng"), Lang.T("Ngồi xuống đánh thử"), 15.4f, 4.9f, 44, g => { danP = Synth.played; NhacScreen.Open(g, "nhac-organ"); });
        }
        static void LenHat(Game g)
        {
            var ds = new (string, Func<Action<int>, IMinigame>)[SongStage.Bai.Length]; for (int i = 0; i < ds.Length; i++) { int k = i; ds[i] = (SongStage.Ten(k), d => new SongStage(k, false, d)); }
            Ru(g, "hat", "hay", Lang.T("Sân khấu của Duy"), "duy", "Duy", g.Hour % 24 < 17 ? Lang.T("Anh ơi, tối nay tụi em diễn mà đứa hát chính bị khàn tiếng rồi. Anh lên hát thử với tụi em một bài nha, chọn bài nào tụi em đệm cho.") : Lang.T("Anh tới đúng lúc quá! Đứa hát chính bên em bị khàn tiếng rồi. Anh lên hát giùm một bài nha, chọn bài nào tụi em đệm cho."), Lang.T("Nay anh hát giùm tụi em ba bài rồi, nghỉ cho đỡ rát cổ đi. Mai anh rảnh thì ra hát tiếp nha."), ds);
        }
        static void NgoiNghe(Game g)
        {
            int k = Life.N("nghebai"); Life.Set("nghebai", k + 1); Sfx.Play("select"); // mỗi lần ngồi xuống là bài khác
            g.ui.minigame = new SongStage(k, true, t => { g.ui.minigame = null; if (t <= 0) return; g.Skip(8); Needs.Buff("vui"); if (!Life.Today("ngheduy")) { Life.Mark("ngheduy"); Life.Soul(g, 1); } Xong(g, "nghe", false); });
        }
        /// <summary>đang ở gần sân khấu ngoài công viên, trong giờ chơi: nhạc nền nhường cho tiếng đàn của Duy (Music.cs)</summary>
        public static bool GanSan(Game g) => Xa(g) < 1;
        static float Xa(Game g) { if (world == null || g.world != world || g.home != null || g.ui.minigame != null || g.Hour % 24 < MO || g.Hour % 24 >= DONG || Nay?.le != "nhac") return 1; var q = Cho(SKX, SKY); return Mathf.Clamp01((Vector2.Distance(new Vector2(g.P.x, g.P.y), q) - 60) / 130); }
        static readonly string[] DanHop = { "C", "G", "Am", "Em", "F", "C", "F", "G" }; static readonly int[] DanDay = { 0, 3, 4, 5, 4, 3, 4, 3 }; // vòng hợp âm; mỗi hợp âm rải tám tiếng, 0 là dây trầm
        static void DanTick(Game g)
        {
            if (Nay?.le != "nhac") return; if (danP >= 0 && g.ui.minigame == null) { bool du = Synth.played - danP >= 8; danP = -1; if (du) Xong(g, "thu", false); } // đánh chừng tám tiếng mới tính là đã thử
            if (danAm < DanHop.Length * 6) { var t0 = GuitarScreen.The(DanHop[danAm / 6]); if (t0[danAm % 6] > 0) Synth.Warm(Synth.GUITAR, t0[danAm % 6]); danAm++; } // tạo sẵn tiếng, mỗi khung một nốt cho khỏi khựng
            float v = 1 - Xa(g); if (v <= 0) return; if ((danT -= Film.Dt) > 0) return; danT += .25f; if (danT < 0) danT = 0; var tab = GuitarScreen.The(DanHop[danI / 8 % DanHop.Length]); int k = DanDay[danI % 8], day = k > 0 ? k : Array.FindIndex(tab, x => x > 0);
            if (tab[day] > 0) Synth.Note(Synth.GUITAR, tab[day], (k == 0 ? .34f : .24f) * v); if (danI % 4 == 2) Synth.Drum(8, .16f * v); if (danI % 8 == 0) Synth.Drum(2, .2f * v); danI++;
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
            TuoiTick(g); BongTick(g); BanhTick(g); DanTick(g); im -= Film.Dt; bool mo = g.Hour % 24 >= MO && g.Hour % 24 < DONG;
            if (lo.Count > 0 && mo && (khoiT -= Film.Dt) <= 0) { khoiT = .34f; var k = lo[++khoiI % lo.Count]; if (Mathf.Abs(g.P.x - k.x) < 260 && Mathf.Abs(g.P.y - k.y) < 180) g.fx.Spawn(g.fx.Exhaust, k.x + Random.Range(-6f, 6f), k.y, float.NaN, 16); } // khói lò nướng
            foreach (var n in ng)
            {
                if (n.sr == null) continue;
                bool on = Ra(g, n); if (n.sr.enabled != on) n.sr.enabled = on; if (!on) continue;
                n.sr.sprite = n.fr[Art.IdleF(n.fr.Length, n.pha)];
                if ((n.noi -= Film.Dt) > 0 || im > 0 || n.cau.Length == 0 || g.ui.minigame != null || g.ui.modal != null || Mathf.Abs(g.P.x - n.at.x) > 105 || Mathf.Abs(g.P.y - n.at.y) > 70) continue;
                n.noi = Random.Range(26f, 40f); im = 5; var q = n.at; g.ui.Say(() => q + new Vector2(0, -34), n.cau[n.lan++ % n.cau.Length]);
            }
        }
        public static int TestBeNoi { get { int k = beNoi; beNoi = -1; return k; } } public static int TestMau(int i) => MauBe(i); public static int TestTay => tay; public static int TestBongBe { get { int n = 0; foreach (var b in beBong) if (b != null && b.enabled) n++; return n; } }
        public static bool TestTuoi => tuoiI >= 0; public static int TestBon { get { int n = 0; foreach (var b in bon) if (b != null && !b.sprite.name.Contains("bon0|")) n++; return n; } }
        public static Vector2 TestCho(string id) => diem.Find(d => d.id == id).at; public static List<string> TestDiem => diem.ConvertAll(d => d.id); public static List<SpriteRenderer> TestCat => new List<SpriteRenderer>(cat);
        /// <summary>bài tự thử, chụp hình: cho mọi người nói sớm, đếm người đang đứng ngoài khu</summary>
        /// <summary>ai đang đứng hai chỗ cùng lúc</summary>
        public static string TestTrung { get { var co = new HashSet<string>(); foreach (var x in ng) if (x.sr != null && x.sr.enabled && !co.Add(x.ten)) return x.ten; return ""; } }
        public static int TestNguoi { get { int n = 0; foreach (var x in ng) if (x.sr != null && x.sr.enabled) n++; return n; } }
    }
}
