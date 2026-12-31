// Bản giờ thật: tháng nào cũng có lễ, mỗi lễ kéo dài một tới hai tuần (PLAN_LE.md). Bản thường không đụng tới file này, vẫn 4 lễ cũ ở Season.cs.
// Ở đây: lịch cả năm, lời Dì Nga theo từng chặng của lễ.
//   k = ngày thứ mấy so với ngày chính đầu tiên: âm là mấy ngày trước đó, 0 1 2 là ngày chính (Tết: 2 là mùng Một), lớn hơn 2 là sau mùng Một.
//   Tiền ship cao hơn, đơn dày hơn: chỉ ngày chính. Trang trí, sạp lễ, hội chợ: cả đợt.
// Lưu trong Life: "lemo:<lễ>" năm Dì Nga đã báo mở lễ, "lechinh:<lễ>" năm đã báo ngày chính, "lixi" năm đã lì xì.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static partial class Le
    {
        // số thứ tự trong Season.All: 0 tới 3 là bốn lễ cũ
        public const int P8 = 4, HOA = 5, SN = 6, HE = 7, NHAC = 8, TRAI = 9, AN = 10;

        // lễ một tuần: tháng, ngày đầu (7 ngày, ba ngày cuối là ngày chính)
        static readonly (int f, int m, int d)[] Week = { (P8, 3, 2), (HOA, 4, 10), (SN, 5, 15), (HE, 6, 1), (NHAC, 7, 10), (TRAI, 8, 15), (AN, 11, 14) };

        /// <summary>hôm đó lễ gì, ngày thứ mấy; (-1, 0) là ngày thường</summary>
        public static (int f, int k) On(DateTime t)
        {
            var l = RealTime.Lunar(t);
            if (l.m == 8 && !l.leap && l.d >= 2 && l.d <= 15) return (Season.TT, l.d - 13);
            if (l.m == 1 && !l.leap && l.d <= 7) return (Season.TET, l.d + 1);
            if (l.m == 12 && !l.leap && l.d >= 23)
                for (int n = 1; n <= 8; n++) { var x = RealTime.Lunar(t.AddDays(n)); if (x.m == 1 && x.d == 1) return (Season.TET, 2 - n); } // tháng Chạp có năm 29, có năm 30 ngày
            if (t.Month == 10 && t.Day >= 18) return (Season.HW, t.Day - 29);
            if (t.Month == 12 && t.Day >= 12 && t.Day <= 25) return (Season.XM, t.Day - 23);
            foreach (var (f, m, d) in Week) if (t.Month == m && t.Day >= d && t.Day < d + 7) return (f, t.Day - d - 4);
            return (-1, 0);
        }

        /// <summary>năm của mùa lễ đang diễn ra (khoá "năm nay làm chưa")</summary>
        public static int Year(Game g) => RealTime.DateOf(g.day).Year;

        /// <summary>đúng ngày lễ thì gọi tên ngày đó (mùng Một, rằm, đêm Noel); null là ngày khác trong đợt</summary>
        static string DayName(int f, int k) => f == Season.TET && k > 2 ? string.Format(Lang.T("Mùng {0} Tết"), k - 1) : f == Season.TET && k == 2 ? Lang.T("Mùng Một Tết") : f == Season.TT && k == 2 ? Lang.T("Rằm Trung Thu")
            : f == Season.XM && k == 1 ? Lang.T("Đêm Noel") : f == Season.HW && k == 2 ? Lang.T("Đêm Halloween") : f == P8 && k == 2 ? Lang.T("Mùng 8 tháng 3") : null;
        /// <summary>còn mấy ngày nữa tới đúng ngày lễ; lễ không có ngày đó, hoặc qua rồi, thì nói đợt lễ tới hôm nào</summary>
        static string Left(int f, int k, DateTime t)
        {
            int n = f == Season.XM ? 1 - k : 2 - k; // Giáng Sinh đếm tới tối 24
            string to = n <= 0 ? null : f == Season.TET ? Lang.T("mùng Một") : f == Season.TT ? Lang.T("rằm") : f == Season.XM ? Lang.T("đêm Noel") : f == Season.HW ? Lang.T("đêm 31") : f == P8 ? Lang.T("ngày 8") : null;
            if (to != null) return n == 1 ? string.Format(Lang.T("mai là {0}"), to) : string.Format(Lang.T("còn {0} ngày tới {1}"), n, to);
            var e = Last(t);
            return e == t ? Lang.T("nay là bữa cuối") : string.Format(Lang.T("tới hết ngày {0}"), Date(e));
        }
        /// <summary>ngày cuối của đợt lễ đang diễn ra</summary>
        public static DateTime Last(DateTime t) { int f = On(t).f; while (On(t.AddDays(1)).f == f) t = t.AddDays(1); return t; }
        /// <summary>dòng ở app Giao Lẹ: đang mùa gì, còn mấy ngày</summary>
        public static string Countdown()
        {
            var (f, k) = RealTime.Fest(Game.I.day);
            if (f >= 0) return (DayName(f, k) ?? (f == Season.TET ? Lang.T("Cận Tết") : Up(Season.All[f].Mua))) + (DayName(f, k) != null && k == 2 && f != Season.TET ? "" : ", " + Left(f, k, RealTime.DateOf(Game.I.day)));
            var (rf, n) = RealTime.NextFest();
            return rf < 0 ? null : n == 1 ? Lang.T("Mai bắt đầu ") + Season.All[rf].Mua : Lang.T("Còn ") + n + Lang.T(" ngày tới ") + Season.All[rf].Mua;
        }
        /// <summary>lịch treo tường</summary>
        public static string Row() { var (f, n) = RealTime.NextFest(); return n == 0 ? Countdown() : Up(Season.All[f].Mua) + " · " + Date(RealTime.DateOf(RealTime.Day).AddDays(n)); }
        /// <summary>30/1; tiếng Anh thì Jan 30, để khỏi đọc nhầm ngày với tháng</summary>
        public static string Date(DateTime t) => Lang.En ? t.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture) : t.Day + "/" + t.Month;
        static string Low(string s) => string.IsNullOrEmpty(s) ? s : char.ToLower(s[0]) + s.Substring(1);
        public static string Up(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ---------- bảy lễ thêm ----------
        public static Fest[] More() => new[]
        {
            new Fest { key = "p8", hello = Chinh("p8"), name = Lang.T("Mùng 8 tháng 3"), mua = Lang.T("tuần lễ 8/3"), open = Lang.T("Sắp tám tháng Ba rồi đó con. Ngoài đầu hẻm người ta bày bông bán quá trời rồi."),
                items = new[] { ("flower", Lang.T("Bó hoa hồng")), ("cake", Lang.T("Bánh kem nhỏ")), ("parcel", Lang.T("Hộp quà thắt nơ")) } },
            new Fest { key = "hoa", hello = Chinh("hoa"), name = Lang.T("Đường hoa"), mua = Lang.T("tuần lễ đường hoa"), open = Lang.T("Phường làm đường hoa rồi con, mấy nhà trong xóm đem chậu kiểng ra trưng hết. Dì cũng đem chậu bông giấy ra góp vui."),
                items = new[] { ("flower", Lang.T("Chậu cúc vàng")), ("flower", Lang.T("Khay cây con")), ("parcel", Lang.T("Túi hạt giống")) } },
            new Fest { key = "sn", hello = Chinh("sn"), name = Lang.T("Sinh nhật Giao Lẹ"), mua = Lang.T("sinh nhật Giao Lẹ"), open = Lang.T("Nay bên Giao Lẹ làm sinh nhật hả con? Dì thấy ngoài công viên treo băng rôn, bong bóng quá trời."),
                items = new[] { ("cake", Lang.T("Bánh kem sinh nhật")), ("parcel", Lang.T("Bịch bong bóng")), ("parcel", Lang.T("Hộp quà tặng")) } },
            new Fest { key = "he", hello = Chinh("he"), name = Lang.T("Đón hè"), mua = Lang.T("tuần lễ đón hè"), open = Lang.T("Tụi nhỏ nghỉ hè rồi, từ sáng giờ ồn muốn chết. Ngoài công viên cũng bắt đầu bày đồ bơi, phao bơi ra bán rồi đó con."),
                items = new[] { ("parcel", Lang.T("Phao bơi con vịt")), ("parcel", Lang.T("Bộ đồ xúc cát")), ("cake", Lang.T("Hộp kem")) } },
            new Fest { key = "nhac", hello = Chinh("nhac"), name = Lang.T("Tuần lễ âm nhạc"), mua = Lang.T("tuần lễ âm nhạc"), open = Lang.T("Tuần này tối nào ngoài công viên cũng có đàn hát đó con. Tối nay rảnh thì ra nghe cho đỡ buồn."),
                items = new[] { ("parcel", Lang.T("Dây đàn guitar")), ("parcel", Lang.T("Cây lightstick")), ("parcel", Lang.T("Cặp áo thun")) } },
            new Fest { key = "trai", hello = Chinh("trai"), name = Lang.T("Cắm trại cuối hè"), mua = Lang.T("đợt cắm trại cuối hè"), open = Lang.T("Gần vô học rồi, phường cho tụi nhỏ lên Hồ Trăng Rằm cắm trại. Thằng Tít đòi đem theo cả cái nồi cơm điện của dì."),
                items = new[] { ("parcel", Lang.T("Đèn pin sạc")), ("parcel", Lang.T("Dây dựng lều")), ("cake", Lang.T("Bịch kẹo dẻo")) } },
            new Fest { key = "an", hello = Chinh("an"), name = Lang.T("Tuần lễ ẩm thực"), mua = Lang.T("tuần lễ ẩm thực"), open = Lang.T("Tuần này ngoài công viên toàn đồ ăn con ơi. Dì đi một vòng về khỏi nấu cơm luôn."),
                items = new[] { ("tea", Lang.T("Ly chè thập cẩm")), ("com", Lang.T("Hộp gỏi cuốn")), ("parcel", Lang.T("Hũ mắm bà Năm")) } },
        };

        // ---------- Dì Nga báo lễ ----------
        // Gọi mỗi lần sang ngày phố và mỗi lần mở lại game (một ngày thật có hơn 4 ngày phố), nên câu nào cũng chỉ nói một lần một năm.
        public static void Morning(Game g)
        {
            var f = Season.Cur; int now = Season.Now;
            if (f == null)
            {
                if (Fair.Day(g.day)) g.ui.Notify(Lang.T("Tối nay thị trấn Hội Phố có hội chợ, 17h–22h"));
                var (nf, n) = RealTime.NextFest();
                if (nf >= 0 && n <= 3 && Life.N("lenhac") != RealTime.RDay) { Life.Set("lenhac", RealTime.RDay); g.ui.Notify(Countdown()); }
                return;
            }
            int k = Season.DayIn, y = Year(g);
            bool busy = g.ui.modal != null || g.ui.minigame != null;
            string t = null, id = null, title = f.name; Action then = null;
            if (now == Season.TET && k >= 2 && Life.N("lixi") != y)
            {
                id = "lixi"; title = k == 2 ? Lang.T("Mùng Một Tết") : Lang.T("Lì xì");
                t = k == 2 ? Lang.T("Mùng Một, năm mới vui vẻ nghen con! Quán xá nghỉ hết rồi, app cũng vắng. Đi một vòng chúc Tết người quen đi, ai cũng chờ.")
                    : Lang.T("Mùng Một không thấy con, dì để dành cái bao lì xì cho con nè. Năm mới mạnh giỏi nghen.");
                then = () => { Life.Pay(g, 50000); g.ui.Toast(Lang.T("Dì Nga lì xì 50k")); };
            }
            else if (k == 0 && f.hello != null && Life.N("lechinh:" + f.key) != y) { id = "lechinh:" + f.key; t = now == Season.TET ? TetHello(g) : f.hello; then = () => { g.ui.Notify(Lang.T("Đơn lễ trả thêm 30%, mỗi đơn kèm một vé hội chợ. Hội chợ ở thị trấn mở 17h–22h.")); if (now == Season.TET) g.ui.Notify(Lang.T("Tiền ship gấp rưỡi tới hết ngày mai. Tối mai sau 19h nhớ về phòng trọ đón giao thừa.")); }; }
            else if (k < 0 && Life.N("lemo:" + f.key) != y)
            {
                id = "lemo:" + f.key; t = now == Season.TET ? TetOpen(g) : f.open;
                if (Live) then = () => { g.ui.Notify(Lam.Nay is Lam.Do d ? string.Format(Lang.T("Ngoài công viên đã mở sạp đổi tem, quầy trò chơi với {0}."), Low(d.ban)) : Lang.T("Ngoài công viên đã mở sạp đổi tem với quầy trò chơi.")); if (LeKhu.Nay is LeKhu.So s) g.ui.Notify(s.moi); };
            }
            if (t == null) return;
            if (busy) { g.ui.Notify(Up(f.Mua)); return; }
            Life.Set(id, y);
            Life.Say(g, title, "di-nga", Lang.T("Dì Nga"), t, then);
        }
        static string TetOpen(Game g) => RealTime.Lunar(RealTime.DateOf(g.day)).d == 23
            ? Lang.T("Nay hăm ba, dì mới cúng ông Táo xong. Xóm mình cũng bắt đầu dọn dẹp, treo đèn đón Tết rồi đó con.")
            : Lang.T("Qua ông Táo là thấy không khí Tết liền ha con. Mấy nhà trong xóm bắt đầu dọn dẹp, giăng đèn hết rồi.");
        // hai ngày trước mùng Một: 28 hoặc 29 tháng Chạp, tuỳ năm
        static string TetHello(Game g) => RealTime.Lunar(RealTime.DateOf(g.day)).d == 28
            ? Lang.T("Hăm tám Tết rồi đó con, hai bữa nay chắc đơn nhiều lắm ha. Tối mai giao thừa rồi, ráng về sớm nghỉ nghen. Mùng Một ở đây người ta cũng nghỉ hết.")
            : Lang.T("Hăm chín Tết rồi đó con, hai bữa nay chắc đơn nhiều lắm ha. Tối mai giao thừa rồi, ráng về sớm nghỉ nghen. Mùng Một ở đây người ta cũng nghỉ hết.");
        /// <summary>đêm giao thừa: năm tháng Chạp thiếu thì là 29</summary>
        public static bool Eve29(Game g) => RealTime.On && RealTime.Lunar(RealTime.DateOf(g.day)).d == 29;
    }
}
