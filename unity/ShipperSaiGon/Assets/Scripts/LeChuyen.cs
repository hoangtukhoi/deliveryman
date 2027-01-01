// Chỗ ghé ngoài phố để coi chuyện của bảy lễ một tuần (ChuyenLe.cs), chỉ bản giờ thật, với bảy món để dành sau mỗi chuyện.
// Mỗi năm coi một lần: Life "lechuyen:<lễ>" = năm đã coi (Le.Story). Chưa coi thì có chỗ bấm "★ tên chuyện" với người đứng chờ, coi xong thì dọn đi.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static partial class LeKhu
    {
        public class Chuyen { public string le, hen, nut; public int f; public float h0, h1; } // hen: ở đâu, lúc nào; ngoài khung h0 tới h1 thì chưa có gì để coi
        static readonly Tr<Chuyen[]> _Chuyen = new Tr<Chuyen[]>(() => new[]
        {
            new Chuyen { le = "p8", f = Le.P8, h0 = 14, h1 = 19, nut = Lang.T("Hỏi chuyện Duy"), hen = Lang.T("Duy đứng chờ trước dãy trọ, từ 14h tới 19h.") },
            new Chuyen { le = "hoa", f = Le.HOA, h0 = 6, h1 = 11, nut = Lang.T("Chào hai ông bà"), hen = Lang.T("Ông Tám với Bà Tám đứng ở cổng bông, từ 6h tới 11h.") },
            new Chuyen { le = "sn", f = Le.SN, h0 = 17, h1 = 21, nut = Lang.T("Hỏi chuyện Long"), hen = Lang.T("Long đứng cạnh xe bên đường, gần công viên thị trấn, từ 17h tới 21h.") },
            new Chuyen { le = "he", f = Le.HE, h0 = 14, h1 = 18, nut = Lang.T("Hỏi chuyện Tít"), hen = Lang.T("Tít ngồi coi dép ở bãi cát Biển Hạnh Phúc, phía dưới cái lâu đài cát, từ 14h tới 18h.") },
            new Chuyen { le = "nhac", f = Le.NHAC, h0 = 17, h1 = 22, nut = Lang.T("Hỏi chú tài xế"), hen = Lang.T("Có chú tài xế đứng gần sân khấu của Duy, từ 17h tới 22h.") },
            new Chuyen { le = "trai", f = Le.TRAI, h0 = 19, h1 = 23, nut = Lang.T("Đứng hóng gió"), hen = Lang.T("Ra cầu ván Hồ Trăng Rằm hóng gió, từ 19h tới 23h.") },
            new Chuyen { le = "an", f = Le.AN, h0 = 15, h1 = 20, nut = Lang.T("Coi thùng phiếu"), hen = Lang.T("Thùng phiếu món ngon để giữa dãy xe ở công viên thị trấn, từ 15h tới 20h.") },
        });
        public static Chuyen ChuyenNay => Le.Live ? Array.Find(_Chuyen.V, x => x.f == Season.Now) : null;
        /// <summary>năm nay chưa coi chuyện của lễ này</summary>
        public static bool ChuaCoi(Chuyen c) => c != null && Life.N("lechuyen:" + c.le) != Le.Year(Game.I);
        static bool Trong(Chuyen c, float h) { h %= 24; return h >= c.h0 && h < c.h1; }

        static Chuyen dangHen; // chuyện đang có chỗ ghé ở map này
        /// <summary>tuần đón hè: Tít đang ngồi coi dép chờ mình ghé, chưa ra sân bóng chuyền được</summary>
        static bool TitBan(Game g) => dangHen != null && dangHen.f == Le.HE && Trong(dangHen, g.Hour);
        /// <summary>dựng chỗ ghé với người đứng chờ. Gọi cuối Build, lúc đó world, goc, g0 đã đặt xong</summary>
        static void DungChuyen(World w)
        {
            dangHen = null; var c = ChuyenNay; if (!ChuaCoi(c)) return; dangHen = c; foreach (var n in ng) if (c.f == Le.HE && n.ten == "tit" || c.f == Le.SN && n.ten == "long") { n.b0 = c.h0; n.b1 = c.h1; } // một người không đứng hai chỗ
            Vector2 O(Vector2 p) => (p - g0) / World.T; // từ điểm trên map ra ô tính theo góc công viên
            if (c.f == Le.P8) { var p = O(w.home.door); N("duy", "idle-down", p.x + 1.5f, p.y + .35f, c.h0, c.h1, false, Lang.T("Anh ơi, lại đây em nói cái này!"), Lang.T("Dì đang ở trong nhà, nói nhỏ thôi nha anh.")); Hen(c, p.x + 1.7f, p.y + .7f, 40); }
            else if (c.f == Le.HOA) { N("ongtam", "idle-side", 7.5f, 7.1f, c.h0, c.h1, false, Lang.T("Bà đứng bên kia kìa, hồi đó bà đứng bên kia mà."), Lang.T("Ai rảnh chụp giùm ông tấm hình coi.")); N("batam", "idle-side", 8.6f, 7.1f, c.h0, c.h1, true, Lang.T("Ông coi lại tóc tui có rối không."), Lang.T("Sáng sớm vầy mới vắng, lát nữa đông khỏi chụp.")); Hen(c, 8f, 7.6f, 44); }
            else if (c.f == Le.SN) { N("long", "idle-side", 11.2f, 16.6f, c.h0, c.h1, true, Lang.T("Trời ơi, sao cán đinh ngay lúc này vậy trời."), Lang.T("Ông ơi, ghé lại tui nhờ chút!")); Dat("props/cl/xe-long", 9.4f, 16.9f); Hen(c, 11f, 17f, 44); }
            else if (c.f == Le.HE) { N("tit", "sit-down", 1.7f, 21.3f, c.h0, c.h1, false, Lang.T("Đôi nào của đứa nào em nhớ hết á."), Lang.T("Sóng lên tới đây là em phải dời dép nữa.")); for (int i = 0; i < 5; i++) Dat("props/cl/dep" + i, .5f + i * .8f, 22.2f); Hen(c, -.3f, 21.8f, 40); }
            else if (c.f == Le.NHAC) { N("baduy", "idle-side", 7.9f, 6.5f, c.h0, c.h1, true, Lang.T("Đứng đây nghe được rồi, lên gần chi cho nó thấy."), Lang.T("Thằng ôm đàn đó đàn được quá chớ.")); Hen(c, 7.9f, 7.1f, 44); }
            else if (c.f == Le.TRAI) { N("bena", "idle-down", 5.9f, 12.2f, c.h0, c.h1, false, Lang.T("Kẹo này nướng cháy cháy mới ngon đó chú."), Lang.T("Con còn nguyên bịch kẹo, nướng tới khuya luôn.")); Hen(c, 9f, 7.9f, 40); }
            else if (c.f == Le.AN) { Dat("props/cl/thung-phieu", 8.9f, 5f); Hen(c, 8.9f, 5.7f, 40); }
        }
        static void Hen(Chuyen c, float x, float y, float cao) => D("chuyen", "★ " + FestScene.TitleOf(c.f), c.nut, x, y, cao, null);
        /// <summary>chuyện này nằm ở map nào: 8/3 ở trước phòng trọ, mấy lễ khác ở chỗ chơi chính</summary>
        static bool OMap(World w) { var c = ChuyenNay; return c != null && c.f == Le.P8 && w.home != null; }

        static void VaoChuyen(Game g)
        {
            var c = ChuyenNay; if (!ChuaCoi(c)) return;
            if (!Trong(c, g.Hour)) { g.ui.Toast(c.hen); return; }
            FestScene.Play(g, c.f, () => Lai(g));
        }
        /// <summary>coi xong thì dựng lại khu lễ cho người với chỗ bấm dọn đi</summary>
        static void Lai(Game g) { Season.Decorate(g.world); Food.stops.RemoveAll(s => s.kind == "khu"); AddStops(g.world); }

        // ---------- bảy món để dành (LeTem.Goods nối ở cuối, đừng đổi thứ tự) ----------
        public static FurnDef[] DoKy()
        {
            FurnDef D(string id, string ten, string ta, bool tuong = false) => new FurnDef { id = "le-ky-" + id, name = ten, desc = ta, wall = tuong };
            return new[]
            {
                D("p8", Lang.T("Ly bông của Dì Nga"), Lang.T("Dì chia ra mỗi phòng một bông, cái ly này là ly trong bếp của dì.")),
                D("hoa", Lang.T("Hình ông bà Tám"), Lang.T("Ông Tám rửa dư một tấm, cho mình giữ."), true),
                D("sn", Lang.T("Hình bữa giao bánh"), Lang.T("Mình với Long chụp chung với ổ bánh kem hai đứa chở tới."), true),
                D("he", Lang.T("Chiếc dép lẻ"), Lang.T("Năm đôi dép tụi nhỏ lấy về hết rồi, không biết chiếc này của ai.")),
                D("nhac", Lang.T("Tờ giấy yêu cầu"), Lang.T("Tờ giấy đầu tiên, ghi \"Yêu cầu bài Bắc kim thang\". Tờ thứ hai Duy giữ rồi."), true),
                D("trai", Lang.T("Que kẹo dẻo"), Lang.T("Bé Na chừa cho mình một que.")),
                D("an", Lang.T("Thùng phiếu cũ"), Lang.T("Phường bỏ cái thùng, mình xin về đựng đồ lặt vặt. Dưới đáy còn ba lá phiếu dính dơ.")),
            };
        }
        /// <summary>bấm vô món để dành trong phòng (LeBo.Choi)</summary>
        public static (string, string, char, string)[] ChoiKy() => new[]
        {
            ("le-ky-p8", Lang.T("Thay nước"), 'n', Lang.T("Thay nước xong bông tươi lại được chút.")),
            ("le-ky-hoa", Lang.T("Coi hình"), 't', Lang.T("Mặt sau ông Tám ghi tên chợ bông với năm nay, chữ y chang tấm cũ.")),
            ("le-ky-sn", Lang.T("Coi hình"), 't', Lang.T("Nhìn tấm này là nhớ cái bánh suýt rớt giữa đường.")),
            ("le-ky-he", Lang.T("Cầm lên coi"), 't', Lang.T("Hỏi hết sáu đứa, đứa nào cũng nói không phải dép con.")),
            ("le-ky-nhac", Lang.T("Đọc lại"), 't', Lang.T("Chữ nắn nót quá trời, chắc chú viết đi viết lại mấy lần.")),
            ("le-ky-trai", Lang.T("Ngửi thử"), 't', Lang.T("Kẹo cứng ngắc rồi, mà ngửi còn thơm mùi khói.")),
            ("le-ky-an", Lang.T("Mở nắp coi"), 't', Lang.T("Bụi than, bột nghệ, nước lèo. Ngó là biết của ai liền.")),
        };
    }
}
