// Tiến trình: gợi ý cho người mới (ngày đầu), kết thúc cuối tháng (ngày 30), chế độ thử thách "10 đơn trong bão".
using UnityEngine;

namespace Shipper
{
    public static class Tutorial
    {
        static int step;
        static float stepT;
        static bool rainTold, fuelTold, storyTold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();

        public static void Reset() { step = 0; stepT = 0; rainTold = fuelTold = storyTold = false; }

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt("shipper-hints", 1) == 1;
            set => PlayerPrefs.SetInt("shipper-hints", value ? 1 : 0);
        }

        static bool Any(Game g, int stage) { foreach (var o in g.orders.active) if (o.stage >= stage) return true; return false; }

        // gợi ý hiện tại (null = không có)
        public static string Hint(Game g, float dt)
        {
            if (!Enabled || g.challenge || Maps.Cur.NoOrders) return null;
            stepT += dt;
            if (g.day == 1 && step < 6)
            {
                switch (step)
                {
                    case 0: if (g.orders.active.Count > 0) Next(); else return Lang.T("Đơn mới hiện ở cột bên phải. Click vào đơn để nhận."); break;
                    case 1: if (Any(g, Order.COOK)) Next(); else return Lang.T("Chạy theo mũi tên tới quán (điểm cam). Gần tới thì đi chậm lại."); break;
                    case 2: if (Any(g, Order.DELIVER)) Next(); else return Lang.T("Đứng yên trước cửa quán, chờ vòng tròn chạy đủ là lấy được hàng."); break;
                    case 3: if (g.dayS.del > 0) Next(); else return Lang.T("Giao tới nhà khách (điểm xanh). Thắng gấp hay ổ gà làm đổ hàng, mất sao."); break;
                    case 4: if (stepT > 8) Next(); else return Lang.T("Giỏi lắm! Giữ được 2 đơn cùng lúc. Điện thoại có bản đồ nhỏ."); break;
                    case 5: if (stepT > 8) Next(); else return Lang.T("Xăng tụt dần: dừng ở cây xăng (chấm đỏ trên bản đồ) rồi bấm nút Vào."); break;
                }
                return null;
            }
            if (!rainTold && g.weather.Raining) { rainTold = true; stepT = 0; }
            if (rainTold && stepT < 7 && g.weather.Raining && !Upgrades.Tarp) return Lang.T("Trời mưa: hàng dễ ướt. Mua bạt ở tiệm hoặc áo mưa giấy ở cây xăng.");
            if (!fuelTold && g.P.fuel < 30) { fuelTold = true; stepT = 0; }
            if (fuelTold && stepT < 6 && g.P.fuel < 30) return Lang.T("Xăng còn ít. Chấm đỏ trên bản đồ nhỏ là cây xăng.");
            if (!storyTold && g.orders.offers.Exists(o => o.title != null)) { storyTold = true; stepT = 0; }
            if (storyTold && stepT < 6) return Lang.T("Đơn \"đặc biệt\" có câu chuyện riêng: lựa chọn của bạn có hậu quả.");
            return null;
        }

        static void Next() { step++; stepT = 0; Sfx.Play("toast"); }
    }

    public static class Endings
    {
        public const int LAST_DAY = 30;

        // ---------- bản giờ thật ----------
        // Không có bảng hết ngày 30, mà ngày phố trôi cả lúc tắt game nên cũng không tính theo ngày phố được: đếm số ngày có chạy đơn (Life "ngaycong"), đủ 30 ngày là hết một tháng.
        // Tháng đầu luôn hiện màn kết như bản thường. Mấy tháng sau chỉ hiện khi ra một kết thúc chưa thấy trong ván này, nên chơi một ván dài vẫn gom được đủ 5 cái.
        public static int Days => Life.N("ngaycong", Mathf.Min(LAST_DAY - 1, Life.N("del") / 6)); // bản lưu cũ chưa đếm: ước sáu đơn một ngày
        /// <summary>vừa giao xong một đơn</summary>
        public static void Worked(Game g)
        {
            if (!RealTime.On || g.challenge || Life.Today("ngaycong")) return;
            Life.Set("ngaycong", Days + 1); Life.Mark("ngaycong");
        }
        /// <summary>về tới phòng: đủ tháng thì tổng kết</summary>
        public static bool Month(Game g)
        {
            int m = Days / LAST_DAY; if (m <= Life.N("ketthuc")) return false;
            Life.Set("ketthuc", m); string id = Which(g).id; if (m > 1 && Life.Has("kt:" + id)) return false;
            Life.Set("kt:" + id, 1); g.ui.Open(Make(g, () => { })); return true;
        }
        // ở bản giờ thật ai cũng sắm đồ cho căn phòng: cạn túi vì mua bàn mua ghế thì chưa phải là hết đường, khỏi về quê
        static int Things()
        {
            if (!RealTime.On) return 0;
            int v = 0; foreach (var f in Town.All) if (!f.gift && Town.Has(f.id)) v += f.price;
            for (int i = 0; i < Upgrades.lv.Length; i++) for (int k = 0; k < Upgrades.lv[i]; k++) v += Upgrades.Defs[i].price[k];
            return v;
        }

        static (string id, string name, string txt, string face) Which(Game g)
        {
            string id, name, txt, face = "people/portraits/portrait-shipper";
            int net = g.money - g.loan + Rent.Paid; // tiền thật sau khi trừ nợ chị Hai, không tính tiền trọ đã đóng
            if (net >= 6000000 && g.rep >= 75)
            {
                id = "company"; name = Lang.T("Mở công ty ship riêng");
                txt = Lang.T("Một tháng chạy không nghỉ, cả quận biết tên. Bạn thuê thêm ba đứa em, sơn logo lên thùng: \"Giao Lẹ Hơn Giao Lẹ\".");
            }
            else if (net >= 4000000 && g.soul < 35)
            {
                id = "cold"; name = Lang.T("Giàu nhưng lạnh");
                txt = Lang.T("Tiền nhiều lên, nhưng trong hẻm ít ai chào bạn nữa. Bà Tư nhờ gì bạn cũng lắc đầu.");
                face += "-sad";
            }
            else if (g.soul >= 70 && g.rep >= 65)
            {
                id = "loved"; name = Lang.T("Cả phố thương");
                txt = Lang.T("Không giàu, nhưng đi đâu cũng có người gọi \"con ơi vô uống miếng nước\". Đơn nào khó, khách cũng kêu đúng tên bạn.");
            }
            else if (net + Things() < 300000)
            {
                id = "home"; name = Lang.T("Về quê");
                txt = Lang.T("Tiền xăng, tiền phạt, tiền đền hàng... cuối tháng trong túi còn đúng vé xe về quê. Má nói: \"Thôi về đây phụ má bán tạp hoá.\"");
                face += "-sad";
            }
            else
            {
                id = "normal"; name = Lang.T("Shipper bình thường");
                txt = Lang.T("Một tháng trôi qua như mọi tháng: nắng, mưa, khách dễ, khách khó. Mai lại chạy tiếp.");
            }
            return (id, name, txt, face);
        }

        // bản thường: gọi ở cuối ngày LAST_DAY. Bản giờ thật: xem Month
        public static Modal Make(Game g, System.Action keepPlaying)
        {
            var (id, name, txt, face) = Which(g); int month = RealTime.On ? Life.N("ketthuc") : 1;
            var seen = PlayerPrefs.GetString("shipper-endings", "");
            if (!seen.Contains(id + ";")) seen += id + ";"; // lưu mã chứ không lưu tên, để đổi ngôn ngữ không bị đếm hai lần
            if (!Shot.On) { PlayerPrefs.SetString("shipper-endings", seen); PlayerPrefs.Save(); }
            int count = seen.Split(';').Length - 1;

            var m = new Modal { title = (month > 1 ? string.Format(Lang.T("Hết tháng thứ {0} · "), month) : Lang.T("Hết tháng đầu tiên · ")) + name, portrait = face };
            m.lines.Add(("", txt));
            m.table.Add((Lang.T("Tiền"), Data.K(g.money)));
            m.table.Add((Lang.T("Danh tiếng"), g.rep.ToString()));
            m.table.Add((Lang.T("Lương tâm"), g.soul.ToString()));
            m.table.Add((Lang.T("Đã mở kết thúc"), count + "/5"));
            Sfx.Play("win");
            if (RealTime.On) { m.buttons.Add(Lang.T("Chạy tiếp")); m.cb = _ => keepPlaying(); return m; }
            m.buttons.Add(Lang.T("1. Chạy tiếp (chơi không giới hạn)"));
            m.buttons.Add(Lang.T("2. Về menu chính"));
            m.cb = c => { keepPlaying(); if (c != 0) g.ToTitle(); }; // về menu vẫn sang ngày 31 và lưu trước
            return m;
        }
    }

    // Thử thách: giao 10 đơn trong 4 phút giữa trời bão, không lưu. Kỷ lục = thời gian còn dư.
    public static class Challenge
    {
        public const int GOAL = 10;
        public const float LIMIT = 240;

        public static Modal Result(Game g, bool won, float left)
        {
            var m = new Modal { title = won ? Lang.T("Thử thách hoàn thành!") : Lang.T("Hết giờ thử thách"), portrait = "people/portraits/portrait-shipper" + (won ? "" : "-sad") };
            m.table.Add((Lang.T("Đơn đã giao"), g.dayS.del + "/" + GOAL));
            m.table.Add((Lang.T("Đánh giá trung bình"), g.ratings > 0 ? (g.starsSum / (float)g.ratings).ToString("0.0") + " ★" : "–"));
            if (won)
            {
                int best = PlayerPrefs.GetInt("shipper-best-storm", -1);
                int l = Mathf.FloorToInt(left);
                m.table.Add((Lang.T("Thời gian còn dư"), Data.MMSS(l)));
                if (l > best) { PlayerPrefs.SetInt("shipper-best-storm", l); m.lines.Add(("", Lang.T("Kỷ lục mới!"))); }
                else m.table.Add((Lang.T("Kỷ lục"), Data.MMSS(best)));
            }
            else m.lines.Add(("", Lang.T("Bão vẫn còn đó. Thử lại, chọn đơn gần và tránh chỗ ngập nha.")));
            m.buttons.Add(Lang.T("1. Chơi lại thử thách"));
            m.buttons.Add(Lang.T("2. Về menu chính"));
            m.cb = c => { if (c == 0) g.Restart(Game.Boot2.Challenge); else g.ToTitle(); };
            Sfx.Play(won ? "win" : "lose");
            return m;
        }
    }
}
