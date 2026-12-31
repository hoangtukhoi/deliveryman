// Bản 1.2: đời sống dài hạn. Số đếm và "hôm nay làm chưa" của mọi tính năng mới, tiền trọ theo tháng, phần thưởng lên cấp.
// Lưu gọn thành danh sách "mã=số" (SaveData.life), thêm tính năng mới không phải đổi cấu trúc bản lưu.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Life
    {
        static readonly Dictionary<string, int> num = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();
        public static int ver; // tăng mỗi khi có số nào đổi: chỗ nào tính sẵn (Room.Items) thì so số này
        public static void Reset() { ver++; num.Clear(); Rent.asked = -1; levelShown = 0; MailRun.Stop(); Friends.ResetDay(); }

        public static int N(string k, int def = 0) => num.TryGetValue(k, out int v) ? v : def;
        public static bool Has(string k) => num.ContainsKey(k);
        public static void Set(string k, int v) { if (num.TryGetValue(k, out int o) && o == v) return; num[k] = v; ver++; }
        /// <summary>có gì đó đổi mà không nằm trong đây (tranh, vườn đá): để Room.Items tính lại</summary>
        public static void Touch() => ver++;
        public static int Add(string k, int d = 1) { int v = N(k) + d; Set(k, v); return v; }
        public static void Del(string k) { if (num.Remove(k)) ver++; }
        /// <summary>có mã nào bắt đầu bằng chữ này (khác 0) không</summary>
        public static bool Any(string pre) { foreach (var kv in num) if (kv.Value != 0 && kv.Key.StartsWith(pre, StringComparison.Ordinal)) return true; return false; }

        // việc mỗi ngày một lần: khoá "d:<mã>" giữ ngày làm gần nhất
        public static bool Today(string k) => Game.I != null && N("d:" + k, -1) == Game.I.day;
        public static void Mark(string k) => Set("d:" + k, Game.I.day);

        public static List<string> Export()
        {
            var l = new List<string>();
            foreach (var kv in num) l.Add(kv.Key + "=" + kv.Value);
            return l;
        }

        public static void Import(List<string> l)
        {
            Reset();
            if (l == null) return;
            foreach (var x in l)
            {
                int i = x.LastIndexOf('=');
                if (i > 0 && int.TryParse(x.Substring(i + 1), out int v)) num[x.Substring(0, i)] = v;
            }
        }

        // ---------- hộp thoại ngắn: người nói, vài câu, các lựa chọn ----------
        public static void Ask(Game g, string title, string face, (string who, string text)[] lines, params (string label, Action act)[] ch)
        {
            var m = new Modal { title = title, portrait = "people/portraits/portrait-" + Data.FaceFor(face, lines) };
            foreach (var l in lines) m.lines.Add(l);
            for (int i = 0; i < ch.Length; i++) m.buttons.Add((i + 1) + ". " + ch[i].label);
            m.cb = c => { if (c >= 0 && c < ch.Length) ch[c].act?.Invoke(); };
            g.ui.Open(m);
        }

        public static void Say(Game g, string title, string face, string who, string text, Action then = null) =>
            Ask(g, title, face, new[] { (who, text) }, (Lang.T("Tiếp tục"), then));

        public static void Pay(Game g, int v)
        {
            g.money += v; g.dayS.bonus += v;
            if (g.home == null) g.ui.Float(g.P.x, g.P.y - 26, "+" + Data.K(v), Pal.WallY);
            Sfx.Play("cash");
        }
        public static void Soul(Game g, int d) => g.soul = Mathf.Clamp(g.soul + d, 0, 100);
        public static void Rep(Game g, int d) => g.rep = Mathf.Clamp(g.rep + d, 0, 100);

        public static bool Spend(Game g, int v)
        {
            if (g.money < v) { g.ui.Toast(Lang.T("Không đủ tiền")); Sfx.Play("lose", .6f); return false; }
            g.money -= v;
            Sfx.Play("cash");
            return true;
        }

        // ---------- lên cấp ----------
        static int levelShown; // cấp vừa đạt, chờ lúc rảnh tay mới mở bảng
        public static void LeveledUp(int lv) => levelShown = lv;

        public static string[] Perks => _Perks.V;
        static readonly Tr<string[]> _Perks = new Tr<string[]>(() => new string[]
        {
            "", Lang.T("Tân binh: chạy đơn ở Phường Bến Mới."),
            Lang.T("Mở cầu sang Xóm Hẻm Rối: tiền ship +15%."),
            Lang.T("Mở cầu sang Biển Hạnh Phúc: tiền ship +30%."),
            Lang.T("Mở cầu vượt biển sang Phố Mới Sao Mai: tiền ship +45%. Bấm R để đổi cả bảng đơn mới (mỗi ngày 1 lần). Thắng gấp đổ ít hơn 15%."),
            Lang.T("Đơn VIP: giao đạt 5 sao thì tiền ship nhân đôi, mỗi ngày tối đa 2 đơn. Chuyến tàu đêm lên Đồi Sương Mù bắt đầu chạy."),
            Lang.T("Lão làng: đồ màu vàng kim ở shop quần áo, quán làm nhanh hơn 20%, mỗi ngày 3 đơn VIP."),
        });

        // gọi mỗi khung khi đang chạy ngoài đường
        public static void Tick(Game g, float dt)
        {
            MailRun.Update(g, dt);
            Friends.Tick(g);
            if (levelShown == 0 || g.ui.modal != null || g.ui.minigame != null || g.P.Crashing) return;
            int lv = levelShown; levelShown = 0;
            var m = new Modal { title = Lang.T("Lên cấp ") + lv + (lv >= Level.MAX ? Lang.T(" · cấp cao nhất") : "") };
            m.lines.Add(("", Perks[lv]));
            m.lines.Add(("", lv < Level.MAX ? Lang.T("Cấp kế cần ") + Level.Need + " XP. " + Perks[lv + 1] : Lang.T("Hết cấp rồi. Giờ cả phố kêu bạn là Lão làng.")));
            m.buttons.Add(Lang.T("Tiếp tục"));
            g.ui.Open(m);
            Sfx.Play("win");
        }

        // đổi bảng đơn (cấp 4, phím R)
        public static bool CanReroll(Game g) => Level.lv >= 4 && !Today("reroll") && g.orders.offers.Count > 0;
        public static void Reroll(Game g)
        {
            if (Level.lv < 4) { g.ui.Toast(Lang.T("Lên cấp 4 mới được đổi bảng đơn")); return; }
            if (Today("reroll")) { g.ui.Toast(Lang.T("Hôm nay đổi bảng đơn rồi, mai đổi tiếp")); return; }
            if (g.orders.offers.Count == 0) { g.ui.Toast(Lang.T("Chưa có đơn nào để đổi")); return; }
            Mark("reroll");
            int n = g.orders.offers.Count;
            g.orders.offers.RemoveAll(o => o.title == null); // đơn có chuyện thì giữ lại
            while (g.orders.offers.Count < n) g.orders.offers.Add(g.orders.NewOffer());
            g.ui.Toast(Lang.T("Đã đổi bảng đơn mới"));
            Sfx.Play("select");
        }

        // đơn VIP
        public static int VipMax => (Level.lv >= 6 ? 3 : Level.lv >= 5 ? 2 : 0) + (Game.I.story.flags.Contains("unlock_vip_chuoi_cafe") ? 1 : 0);
        public static bool RollVip()
        {
            if (Game.I.challenge) return false;
            int used = Today("vip") ? N("vip") : 0;
            if (used >= VipMax || UnityEngine.Random.value > .14f) return false;
            Mark("vip"); Set("vip", used + 1);
            return true;
        }
    }

    // Tiền trọ: 28 ngày TRONG GAME đóng một lần, Dì Nga (chủ trọ) nhắc trước 3 ngày. Bản thường: trễ quá hạn khất thì bị cúp điện, không bị đuổi.
    // Bản giờ thật (2.1): cũng đếm ngày phố (28 ngày phố = khoảng 6 ngày rưỡi thật). Không cúp điện, không dồn nợ: đi vắng về đóng một lần là tính lại từ hôm đóng.
    public static class Rent
    {
        public const int MONTH = 28, REMIND = 3, GRACE = 2;
        public static int asked = -1; // ngày Dì Nga đã gõ cửa (không hỏi lại trong ngày)
        public static int Price => Maps.All[Maps.homeMap].rent;
        public static int Due { get => Life.N("rent_due", MONTH); set => Life.Set("rent_due", value); }
        public static bool Late => Game.I != null && !Game.I.challenge && D(Game.I) > Due + GRACE;
        public static bool Cut => !RealTime.On && Late && Life.N("rent_tmp", -1) < D(Game.I); // rent_tmp: nối điện tạm ở Trạm biến áp tới hết ngày này
        public static int Paid => Life.N("rent_paid"); // tổng đã đóng, để màn kết tính lại cho công bằng
        static string Who => Lang.T("Dì Nga");
        static int D(Game g) => g.day; // ngày trong game, bản nào cũng vậy

        // bản lưu cũ chưa có tiền trọ: hạn đầu là mốc 28 ngày kế tiếp, gần quá thì lùi thêm một tháng
        public static void Migrate(Game g)
        {
            // bản 2.0 trở về trước đếm hạn trọ theo ngày thật: đổi số ngày còn lại sang ngày phố (1 lần), còn ít nhất 7, nhiều nhất 28
            if (RealTime.On && !g.challenge && Life.N("rent_city") == 0)
            {
                Life.Set("rent_city", 1);
                if (Life.N("rent_due") > 0) Due = g.day + Mathf.Clamp(Mathf.RoundToInt((Due - RealTime.RDay) * 1440f / (float)RealTime.CYCLE_MIN), 7, MONTH);
            }
            if (Life.N("rent_due") > 0) return;
            int d = (D(g) + MONTH - 1) / MONTH * MONTH;
            if (d - D(g) < 7) d += MONTH;
            Due = d;
        }

        public static string Status(Game g)
        {
            int k = Due - D(g);
            return k > 0 ? Lang.T("còn ") + k + Lang.T(" ngày") + " · " + Data.K(Price) : k == 0 ? Lang.T("hôm nay") + " · " + Data.K(Price) : Late && !RealTime.On ? Lang.T("quá hạn, bị cúp điện") : Lang.T("đang khất nợ");
        }

        public static void Pay(Game g)
        {
            if (g.money < Price) { g.ui.Toast(Lang.T("Không đủ tiền trọ (") + Data.K(Price) + ")"); return; }
            bool good = D(g) <= Due;
            g.money -= Price;
            Life.Add("rent_paid", Price);
            Due = Mathf.Max(Due, RealTime.On ? D(g) : D(g) - MONTH + 1) + MONTH; // giờ thật: trễ bao lâu cũng tính lại từ hôm đóng, khỏi đóng xong mai lại tới hạn
            if (good) Life.Add("rent_good"); else Life.Set("rent_good", 0);
            Sfx.Play("cash");
            if (good && Life.N("rent_good") >= 2 && Town.furn.Add("guitar"))
            {
                Life.Say(g, Lang.T("Tiền trọ"), "di-nga", Who, Lang.T("Hai tháng liền đóng đúng hẹn, hiếm à nghen. Cây đàn này của thằng con dì để lại, con lấy mà khảy cho đỡ buồn."));
                return;
            }
            Life.Say(g, Lang.T("Tiền trọ"), "di-nga", Who, good ? Lang.T("Đủ rồi nghen. Con ở sạch sẽ, dì quý.") : RealTime.On ? Lang.T("Ừ, có là được rồi. Dì gạch sổ cho con nghen.") : Lang.T("Ừ, có là được rồi. Lát dì kêu người mở điện lại cho."));
        }

        // đầu ngày, lúc vừa vào phòng trọ
        public static void Morning(Game g)
        {
            if (RealTime.On && !g.challenge) { RtMorning(g); return; }
            if (g.challenge || asked == D(g)) return;
            asked = D(g);
            int k = Due - D(g);
            if (k == REMIND)
                g.ui.Notify(Lang.T("Còn 3 bữa nữa tới ngày đóng trọ nghen con. Dì nhắc trước để con liệu: ") + Data.K(Price) + ".", Who); // nhắn điện thoại, không gõ cửa
            else if (k <= 0) Knock(g);
        }

        // Bản giờ thật: phố sang ngày lúc nào cũng được, có khi đang chạy ngoài đường, có khi đang tắt game. Nhắc trước thì nhắn vào máy đúng một lần;
        // tới hạn thì chờ lúc ở trong phòng mới gõ cửa, khất rồi thì mỗi 7 ngày phố mới hỏi lại một lần. Gọi lúc sang ngày, lúc mở game và lúc bước vào phòng.
        const int AGAIN = 7;
        public static void RtMorning(Game g)
        {
            int k = Due - g.day;
            if (k > 0)
            {
                if (k > REMIND || Life.N("rent_rem") == Due) return;
                Life.Set("rent_rem", Due);
                g.ui.Notify(k == 1 ? Lang.T("Mai tới ngày đóng tiền trọ rồi nghen con: ") + Data.K(Price) + "." : Lang.T("Còn ") + k + Lang.T(" bữa nữa tới ngày đóng tiền trọ nghen con. Dì nhắc trước để con liệu: ") + Data.K(Price) + ".", Who);
                return;
            }
            if (g.home == null || g.home.edit || g.home.feed || g.ui.modal != null || g.ui.minigame != null) return;
            int last = Life.N("rent_knock", -99);
            if (last >= Due && g.day - last < AGAIN) return;
            Life.Set("rent_knock", g.day);
            Knock(g, last >= Due);
        }

        static void Knock(Game g, bool again = false)
        {
            int late = D(g) - Due;
            string txt = RealTime.On && late > 0 ? (again ? Lang.T("Dì đâu có hối. Mà để lâu dì già dì quên, có thì gửi dì nghen: ") : Lang.T("Mấy bữa dì qua mà con đi vắng. Tới ngày đóng tiền trọ rồi nghen con: ")) + Data.K(Price) + "."
                : late <= 0 ? Lang.T("Dì đây, mở cửa con. Tới ngày đóng trọ rồi: ") + Data.K(Price) + "."
                : late <= GRACE ? Lang.T("Bữa trước con xin khất, nay có chưa? Tiền trọ: ") + Data.K(Price) + "."
                : Lang.T("Dì đâu có đuổi con, mà điện thì dì phải cúp. Có tiền thì đóng, dì mở liền: ") + Data.K(Price) + ".";
            string yes = Lang.T("Dạ con gửi dì") + " (" + Data.K(Price) + ")";
            if (RealTime.On || late < GRACE)
                Life.Ask(g, Lang.T("Ngày đóng trọ"), "di-nga", new[] { (Who, txt) },
                    (yes, () => { if (g.money >= Price) Pay(g); else Life.Say(g, Lang.T("Tiền trọ"), "di-nga", Who, Lang.T("Đếm lại coi, thiếu rồi con. Thôi ráng chạy thêm, dì chờ.")); }),
                    (Lang.T("Dạ cho con khất thêm ít bữa"), () => Life.Say(g, Lang.T("Tiền trọ"), "di-nga-sad", Who, RealTime.On ? Lang.T("Ừ, vậy bữa nào có rồi gửi dì. Lo ăn uống trước đi.") : Lang.T("Quá ngày này là dì cúp điện thiệt đó nghen: ngày ") + (Due + GRACE) + ".")));
            else
                Life.Ask(g, Lang.T("Ngày đóng trọ"), "di-nga-sad", new[] { (Who, txt) },
                    (yes, () => Pay(g)), (Lang.T("Con chưa có..."), null));
        }

        // lịch treo tường
        public static void Calendar(Game g)
        {
            var m = new Modal { title = Lang.T("Lịch treo tường"), escClose = true };
            m.table.Add((Lang.T("Hôm nay"), Lang.T("Ngày ") + g.day));
            m.table.Add((Lang.T("Ngày đóng trọ"), Lang.T("Ngày ") + Due + " · " + Status(g)));
            m.table.Add((Lang.T("Trời hôm nay"), g.weather.Forecast()));
            var nf = Season.Next(g.day);
            m.table.Add((Lang.T("Lễ kế tiếp"), RealTime.On ? Le.Row() : nf.left == 0 ? nf.f.name + Lang.T(", đang diễn ra") : nf.f.name + " · " + Lang.T("Ngày ") + (g.day + nf.left)));
            if (RealTime.On && !g.challenge) { float fi = Soon.FairIn(g); m.table.Add((Lang.T("Hội chợ đêm"), fi <= 0 ? Lang.T("đang mở, tới 22h") : Lang.T("còn ") + Soon.Span(fi))); }
            else m.table.Add((Lang.T("Hội chợ đêm"), Fair.Day(g.day) ? Lang.T("tối nay, 17h–22h") : Lang.T("Ngày ") + Mathf.Min((g.day + 6) / 7 * 7, g.day + nf.left)));
            if (!RealTime.On) m.table.Add((Lang.T("Tổng kết tháng đầu"), Lang.T("Ngày ") + Endings.LAST_DAY));
            else if (!g.challenge) m.table.Add((Lang.T("Tổng kết tháng"), string.Format(Lang.T("{0}/{1} ngày có chạy đơn"), Endings.Days % Endings.LAST_DAY, Endings.LAST_DAY)));
            bool pay = Due - D(g) <= 7;
            if (pay) m.buttons.Add(Lang.T("1. Gọi Dì Nga, đóng trọ luôn") + " (" + Data.K(Price) + ")");
            m.buttons.Add((m.buttons.Count + 1) + ". " + Lang.T("Đóng lịch"));
            m.cb = c => { if (pay && c == 0) Pay(g); };
            g.ui.Open(m);
        }
    }
}
