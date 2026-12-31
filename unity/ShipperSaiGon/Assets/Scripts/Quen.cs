// Bản 2.0 (PLAN_2.0.md mục B, C): hai thứ nhỏ giúp người chơi biết còn gì để làm mà không bị ép.
//   Soon: "Lát nữa có gì", đọc sẵn mấy thứ đang chạy theo giờ thật (cây lớn, thợ làm xong, hội chợ, đêm rằm, lễ). Hiện ở app Hôm nay và lúc đi ngủ.
//   Quen: "Sổ làm quen phố" của Dì Nga, 20 việc thử một lần cho biết (bản 2.1 thêm 4). Tự đánh dấu, không hạn, không theo thứ tự. Quà ở mốc 4, 8, 12, 16, 20.
// Lưu trong Life: "qn" số việc đã báo, "qn:<mã>" đã xong, "qq" số mốc quà đã nhận.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Soon
    {
        /// <summary>"35 phút", "2 tiếng 10 phút", "3 ngày"</summary>
        public static string Span(float min)
        {
            int m = Mathf.Max(1, Mathf.CeilToInt(min));
            if (m < 60) return m + Lang.T(" phút");
            int h = m / 60, r = m % 60;
            if (h >= 48) return h / 24 + Lang.T(" ngày");
            return h + (h == 1 && Lang.En ? " hour" : Lang.T(" tiếng")) + (h < 6 && r >= 10 ? " " + r + Lang.T(" phút") : "");
        }

        /// <summary>mấy việc sắp tới theo giờ thật, gần nhất trước</summary>
        public static List<(float min, string text)> List(Game g, int max)
        {
            var l = new List<(float, string)>();
            if (!RealTime.On || g == null || g.challenge) return l;
            float dawn = RealTime.MinutesUntil(28); // sang ngày phố mới
            if (Xom.On(g))
                for (int m = 0; m < Xom.MAPS; m++)
                    foreach (var p in Xom.All)
                        if (Xom.State(m, p) == 1) l.Add((Xom.LeftMin(m, p), char.ToLower(p.name[0]) + p.name.Substring(1) + Lang.T(" ở ") + Maps.All[m].name + Lang.T(" làm xong")));
            if (Market.On(g)) { int near = 9999, cnt = 0; foreach (var q in Market.Queue()) { int m = Market.Left(q.id); if (m > 0) { cnt++; near = Mathf.Min(near, m); } } if (cnt > 0) l.Add((near, cnt > 1 ? string.Format(Lang.T("hàng Chợ Đồ Cũ tới phòng ({0} món)"), cnt) : Lang.T("hàng Chợ Đồ Cũ tới phòng"))); }
            if (Roof.On(g) && Roof.Open) { int best = 99999; string nm = null; Roof.Sync(); for (int i = 0; i < Roof.Pots; i++) { var k = Roof.At(i); if (k == null || Roof.Ripe(i)) continue; int m = Roof.LeftMin(i); if (m < best) { best = m; nm = k.name.ToLower(); } } if (nm != null) l.Add((best, string.Format(Lang.T("{0} trên sân thượng hái được"), nm))); if (Roof.Hung && !Roof.DryNow) l.Add((Roof.DryLeft, Lang.T("đồ phơi trên sân thượng khô"))); }
            if (Pot.Stage < Pot.BLOOM && Pot.WateredToday) l.Add((dawn, Pot.Stage == Pot.BLOOM - 1 ? Lang.T("hoa trong phòng nở") : Lang.T("cây trong phòng lớn thêm")));
            foreach (int d in SongLau.trapDay) if (d == g.day) { l.Add((dawn, Lang.T("lờ ngoài bãi sông có tôm cua"))); break; }
            float fair = FairIn(g); if (fair <= 1440) l.Add((fair, Lang.T("hội chợ đêm ở Hội Phố mở")));
            if (g.Hour >= RealTime.APP_CLOSE || g.Hour < 6) l.Add((RealTime.MinutesUntil(6), Lang.T("app Giao Lẹ mở lại")));
            if (Bag.Tickets > 0) l.Add((RealTime.MinutesUntil(Bag.XO), Lang.T("đài xổ số, dò vé trong túi")));
            int moon = RealTime.MoonIn();
            if (moon > 0 && moon <= 12) l.Add((moon * 1440, Lang.T("đêm rằm, trại bên Hồ Trăng Rằm mở")));
            var (f, left) = RealTime.NextFest();
            if (f >= 0 && left > 0 && left <= 60) l.Add((left * 1440, Season.All[f].Mua));
            float sol = Season.SolarIn(g);
            if (sol >= 0) l.Add((sol, sol > 1440 ? Lang.T("bắn pháo bông đầu năm") : Lang.T("bắn pháo bông, về phòng Dì Nga rủ lên sân thượng coi")));
            int rent = Rent.Due - g.day; // ngày phố
            if (rent > 0 && rent <= 5) l.Add((dawn + (rent - 1) * (float)RealTime.CYCLE_MIN, Lang.T("tới ngày đóng trọ")));
            l.Add((dawn, Market.On(g) ? Lang.T("phố sang ngày mới, chợ có hàng mới") : Lang.T("phố sang ngày mới, trend với thời tiết đổi")));
            l.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            if (l.Count > max) l.RemoveRange(max, l.Count - max);
            return l;
        }
        /// <summary>còn mấy phút thật nữa hội chợ đêm mở (0 = đang mở)</summary>
        public static float FairIn(Game g)
        {
            for (int k = 0; k < 9; k++)
            {
                if (!Fair.Day(g.day + k) || k == 0 && g.Hour >= Fair.CLOSE) continue;
                return k == 0 ? (g.Hour >= Fair.OPEN ? 0 : RealTime.MinutesUntil(Fair.OPEN)) : RealTime.MinutesUntil(28) + (k - 1) * (float)RealTime.CYCLE_MIN + (Fair.OPEN - RealTime.DAY_START) * RealTime.RealMinPerGameHour;
            }
            return 9999;
        }
        public static string Line((float min, string text) e) => e.min <= 1 ? Lang.T("Ngay bây giờ ") + e.text : string.Format(Lang.T("{0} nữa {1}"), Span(e.min), e.text);
    }

    public static class Quen
    {
        public class Item { public string id, text, how; public Func<Game, bool> ok; public int lv; }
        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial;
        public static readonly string[] Gifts = { "cay-canh", "den", "tham", "bang-ghim", "quat" };
        public const int STEP = 4;

        public static Item[] All => _All.V;
        static readonly Tr<Item[]> _All = new Tr<Item[]>(() => new Item[]
        {
            new Item { id = "don", text = Lang.T("Giao xong ba đơn"), how = Lang.T("Nhận đơn ở cột bên phải rồi chạy theo mũi tên."), ok = g => Life.N("del") >= 3 },
            new Item { id = "moi", text = Lang.T("Mời khách ghé phòng ly nước"), how = Lang.T("Đi về thấy có người ngồi chờ trong phòng thì mời."), ok = g => Life.N("gs_serve") > 0 },
            new Item { id = "cay", text = Lang.T("Tưới chậu cây bên cửa sổ"), how = Lang.T("Trong phòng, đứng gần chậu cây."), ok = g => Life.N("pot_w", -1) >= 0 || Pot.Stage > 0 || Life.N("hoa") > 0 },
            new Item { id = "ghe", text = Lang.T("Ngồi ghế đá công viên"), how = Lang.T("Công viên khu nào cũng có một cái."), ok = g => Life.Any("d:bench:") },
            new Item { id = "bep", text = Lang.T("Nấu một món ở phòng"), how = Lang.T("Nấu tô mì gói cũng được. Đồ nấu mua ở chợ."), ok = g => Kitchen.known.Count > 0 || Life.N("cook_n") > 0 },
            new Item { id = "do", text = Lang.T("Sắm món đồ đầu tiên"), how = Lang.T("Chợ Đồ Cũ trong điện thoại, hoặc tiệm gia dụng ở Hội Phố."), ok = g => Life.N("mk_n") > 0 || Array.Exists(Town.Furn, f => !f.gift && Town.Has(f.id)) || Kitchen.boxLv > 0 },
            new Item { id = "ke", text = Lang.T("Kê lại phòng theo ý mình"), how = Lang.T("Trong phòng bấm Kê đồ rồi kéo."), ok = g => Life.N("kedo") > 0 || Life.Any("fx:") && Life.N("fxauto") == 0 },
            new Item { id = "hinh", text = Lang.T("Chụp một tấm hình phố"), how = Lang.T("Điện thoại, mục Album, Chụp một tấm."), ok = g => Life.N("photos") > 0 },
            new Item { id = "meo", text = Lang.T("Làm quen một con mèo"), how = Lang.T("Khu nào cũng có mèo. Nó đói thì cho ăn, lần sau nó nhớ mặt."), ok = g => Life.Any("cat:") || Life.Any("catlove:") },
            new Item { id = "quen", text = Lang.T("Có một khách quen"), how = Lang.T("Giao đàng hoàng vài bữa là có người nhớ mặt."), ok = g => Array.Exists(Friends.All, f => f.Known) },
            new Item { id = "cau", text = Lang.T("Câu được con cá đầu tiên"), how = Lang.T("Mua cần ở tiệm dụng cụ Hội Phố, ra bãi sông mà câu."), ok = g => Life.N("fish_total") > 0 },
            new Item { id = "qua", text = Lang.T("Qua cầu sang khu khác"), how = Lang.T("Chạy hết đường lớn là tới cầu."), ok = g => Life.Any("vis:") || Level.lv >= 4 },
            new Item { id = "gop", text = Lang.T("Góp một khoản cho công viên"), how = Lang.T("Coi cái bảng gỗ trong công viên. Góp 50k cũng quý."), ok = g => Life.N("xom_all") > 0 },
            new Item { id = "tau", text = Lang.T("Đi thử tàu điện"), how = Lang.T("Cửa ga nằm trong công viên."), ok = g => Life.N("metro_rides") > 0 },
            new Item { id = "cho", text = Lang.T("Chơi một trò ở hội chợ đêm"), how = Lang.T("Thị trấn Hội Phố, 7 ngày phố mở một đêm. Coi giờ trong mục Hôm nay."), ok = g => Life.N("hc_choi") > 0 },
            new Item { id = "dua", text = Lang.T("Chạy thử một vòng đua"), how = Lang.T("Kiếm quầy có cờ ca rô. Thua cũng không mất gì."), ok = g => Life.N("rc_runs") > 0 },
            new Item { id = "nha", text = Lang.T("Lên sân thượng hóng gió"), how = Lang.T("Dì Nga treo chìa khóa ở cửa phòng. Trong phòng bấm nút Sân thượng."), ok = g => Life.N("st_n") > 0 },
            new Item { id = "chau", text = Lang.T("Hái chậu cây tự tay trồng"), how = Lang.T("Gieo hạt trong chậu đất trên sân thượng, vài tiếng sau quay lại hái."), ok = g => Life.N("vh_n") > 0 },
            new Item { id = "sao", text = Lang.T("Nhận ra một chòm sao"), how = Lang.T("Tối lên sân thượng, nằm xuống chiếu ngó trời rồi chạm từng ngôi sao."), ok = g => Sky.Count > 0 },
            new Item { id = "khoe", text = Lang.T("Đăng một tấm hình phòng"), how = Lang.T("Trong phòng, mở điện thoại, vô mục Album chụp một tấm rồi chọn câu để đăng."), ok = g => RoomPost.Posts > 0 },
        });

        public static bool Done(Item it) => Life.N("qn:" + it.id) > 0;
        public static int Count { get { int n = 0; foreach (var it in All) if (Done(it)) n++; return n; } }

        static float t;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => t = 0;

        public static void Tick(Game g)
        {
            if (!On(g) || g.ui.modal != null || g.ui.minigame != null) return;
            t -= Film.Dt;
            if (t > 0) return;
            t = 1.5f;
            var fresh = new List<Item>();
            foreach (var it in All) if (!Done(it) && it.ok(g)) { Life.Set("qn:" + it.id, 1); fresh.Add(it); }
            if (fresh.Count == 0) return;
            int n = Count;
            if (fresh.Count >= 4) // bản lưu cũ: gộp hết vào một tin, khỏi dội cả chục dòng
            {
                Life.Set("qn", n); string got = ""; int cash = 0;
                while (Life.N("qq") < Gifts.Length && n >= (Life.N("qq") + 1) * STEP)
                {
                    string id = Gifts[Life.Add("qq") - 1]; var f = Array.Find(Town.Furn, x => x.id == id);
                    if (f != null && Town.furn.Add(id)) { Room.AutoPlace(id); got += (got == "" ? "" : ", ") + f.name.ToLower(); } else { cash += 100000; g.money += 100000; }
                }
                g.ui.Notify(Lang.T("Dì mở cuốn sổ ghi cho con, coi lại thấy con làm được ") + n + Lang.T(" việc rồi đó. Coi trong điện thoại, mục Album.") + (got != "" ? Lang.T(" Dì cho thêm: ") + got + "." : "") + (cash > 0 ? Lang.T(" Đồ dì tính cho thì phòng con có rồi, thôi lì xì ") + Data.K(cash) + Lang.T(" nghen.") : ""), Lang.T("Dì Nga"));
                Sfx.Play("win", .7f); g.home?.Refresh(); return;
            }
            if (fresh.Count > 1) g.ui.Toast(Lang.T("Sổ làm quen: thêm ") + fresh.Count + Lang.T(" việc") + " (" + n + "/" + All.Length + ")");
            else foreach (var it in fresh) g.ui.Toast(Lang.T("Sổ làm quen: ") + it.text.ToLower() + " (" + n + "/" + All.Length + ")");
            Life.Set("qn", n);
            while (Life.N("qq") < Gifts.Length && n >= (Life.N("qq") + 1) * STEP) Gift(g, Life.Add("qq") - 1);
        }

        public static void TestTick(Game g) { g.ui.modal = null; g.ui.minigame = null; int n = Count; while (Life.N("qq") < Gifts.Length && n >= (Life.N("qq") + 1) * STEP) Gift(g, Life.Add("qq") - 1); }
        static void Gift(Game g, int i)
        {
            string id = Gifts[i];
            var f = Array.Find(Town.Furn, x => x.id == id);
            Sfx.Play("win", .7f);
            if (f != null && Town.furn.Add(id)) { Room.AutoPlace(id); g.ui.Notify(Lang.T("Con quen phố lẹ ghê, ") + (i + 1) * STEP + Lang.T(" việc rồi. Dì cho cái này để trong phòng nè: ") + f.name.ToLower() + "." + (Room.Stored(id) ? Room.GiftNote(id) : ""), Lang.T("Dì Nga")); }
            else { g.money += 100000; g.ui.Notify(Lang.T("Con quen phố lẹ ghê, ") + (i + 1) * STEP + Lang.T(" việc rồi. Dì tính cho đồ mà phòng con có rồi, thôi lì xì 100k nghen."), Lang.T("Dì Nga")); }
            g.home?.Refresh();
        }

        /// <summary>vài việc chưa làm để gợi ý (theo thứ tự trong sổ, dễ trước)</summary>
        public static List<Item> Next(int max) { var l = new List<Item>(); foreach (var it in All) if (l.Count < max && !Done(it)) l.Add(it); return l; }
    }

    // ---------- Sổ làm quen phố ----------
    public class QuenBook : IMinigame, IPadBook
    {
        readonly Game g; int sel, frames;
        static readonly Color32 Paper = new Color32(255, 238, 212, 255), Bar = new Color32(214, 186, 150, 255);
        public QuenBook(Game g) { this.g = g; for (int i = 0; i < Quen.All.Length; i++) if (!Quen.Done(Quen.All[i])) { sel = i; break; } }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new QuenBook(g); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            int N = Quen.All.Length, half = N / 2;
            if (Inp.Down(K.Down)) sel = (sel + 1) % N; if (Inp.Down(K.Up)) sel = (sel + N - 1) % N;
            if (Inp.Down(K.Left) || Inp.Down(K.Right)) sel = (sel + half) % N;
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Sổ làm quen phố"), 40, 13, Pal.White, 0);
            var sb = new RectInt(500, 12, 100, 18); GridShop.WoodBtn(c, sb, sb.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Phố của tôi"), 550, 15, Pal.White, 1);
            if (click && sb.Contains(ms)) { StreetBook.Open(g); return; }
            c.TextOutlined(u.F10, Lang.T("Dì Nga ghi: rảnh thì thử, không gấp"), 488, 16, Pal.WallYLight, 2);
            // thanh tiến độ và 4 món quà
            int n = Quen.Count, bx = 44, bw = 500;
            c.Fill(bx, 48, bw, 10, Pal.Outline); c.Fill(bx + 1, 49, bw - 2, 8, Bar); if (n > 0) c.Fill(bx + 1, 49, (bw - 2) * n / N, 8, Pal.Teal);
            c.TextOutlined(u.F12, n + "/" + N, 600, 45, Pal.White, 2);
            for (int i = 0; i < Quen.Gifts.Length; i++)
            {
                int x = bx + bw * (i + 1) * Quen.STEP / N; bool got = Life.N("qq") > i;
                c.Fill(x - 15, 38, 30, 30, Pal.Outline); c.Fill(x - 14, 39, 28, 28, got ? Pal.WallYLight : Paper);
                string art = "props/room2-" + Quen.Gifts[i];
                if (Art.Has(art)) { var im = Art.Img(art); if (im.w > 26 || im.h > 26) im = im.Sub(Mathf.Max(0, (im.w - 26) / 2), 0, Mathf.Min(26, im.w), Mathf.Min(26, im.h)); TopView.Blit(c, im, x, 53 + im.h / 2, 1); }
                if (got) Tick(c, x + 5, 57);
            }
            for (int i = 0; i < N; i++)
            {
                var it = Quen.All[i]; bool ok = Quen.Done(it);
                var r = new RectInt(40 + i / half * 284, 78 + i % half * 20, 276, 18);
                if (click && r.Contains(ms)) { sel = i; Sfx.Play("click"); }
                c.Fill(r.x, r.y, r.width, r.height, i == sel ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Paper);
                c.Fill(r.x + 6, r.y + 3, 12, 12, Pal.Outline); c.Fill(r.x + 7, r.y + 4, 10, 10, Pal.White);
                if (ok) Tick(c, r.x + 7, r.y + 4);
                c.Text(u.F10, u.Fit(u.F10, it.text, 240), r.x + 25, r.y + 3, ok ? Pal.TealDark : Pal.Outline, 0);
            }
            var s = Quen.All[sel];
            c.Fill(40, 284, 560, 44, Pal.Outline); c.Fill(41, 285, 558, 42, Paper);
            c.Text(u.F12, s.text, 50, 287, Pal.OrangeDark, 0);
            c.Text(u.F10, Quen.Done(s) ? Lang.T("Xong rồi. ") + s.how : s.how, 50, 306, Pal.Outline, 0);
            c.TextOutlined(u.F10, Pad.On ? Lang.T("Bấm vào từng dòng để xem cách làm") : Lang.T("Phím hướng: chọn · Esc: đóng"), 600, 333, Pal.WallYLight, 2);
            if (click && !new RectInt(24, 8, 592, 344).Contains(ms)) Close();
        }
        static void Tick(Canvas32 c, int x, int y)
        {
            for (int k = 0; k < 3; k++) c.Fill(x + 1 + k, y + 4 + k, 2, 3, Pal.TealDark);
            for (int k = 0; k < 5; k++) c.Fill(x + 4 + k, y + 6 - k, 2, 3, Pal.TealDark);
        }
    }

    // ---------- Phố của tôi ----------
    // Trang tổng kết cho người đã đủ cấp, đủ đồ: ở phố bao lâu, quen được ai, gom được gì. Chỉ để ngắm và biết còn gì chưa thử, không có thưởng, không có hạn.
    public class StreetBook : IMinigame, IPadBook
    {
        class Row { public string name, icon, sub; public int n, all; public Action open; }
        readonly Game g; readonly List<Row> rows = new List<Row>(); int sel, frames; readonly float pct;
        static readonly Color32 Paper = new Color32(255, 238, 212, 255), Bar = new Color32(214, 186, 150, 255);
        public StreetBook(Game g)
        {
            this.g = g;
            int hearts = 0, know = 0; foreach (var f in Friends.All) { hearts += Mathf.Min(5, f.Hearts); if (f.Known) know++; }
            int furn = 0, furnAll = 0; foreach (var f in Town.Furn) if (f.box == 0 && f.bed == 0 && !f.id.StartsWith("meo-")) { furnAll++; if (Town.Has(f.id)) furn++; }
            Kitchen.Load(); int dish = 0; foreach (var r in Kitchen.recipes) if (Kitchen.known.Contains(r.id)) dish++;
            void Add(string name, string icon, int n, int all, string sub, Action open = null) => rows.Add(new Row { name = name, icon = icon, n = Mathf.Min(n, all), all = all, sub = sub, open = open });
            Add(Lang.T("Thân với khách quen"), "heart", hearts, Friends.All.Length * 5, know + Lang.T(" người quen, mỗi người 5 tim"));
            Add(Lang.T("Khách ghé phòng"), "chat", Guests.Met, Guests.All.Length, Guests.Visits + Lang.T(" lượt ghé, bấm để mở sổ"), () => GuestBook.Open(g));
            Add(Lang.T("Góp xóm"), "park", Xom.DoneCount, Xom.MAPS * Xom.All.Length, Lang.T("5 công viên, mỗi cái 5 món, bấm để xem"), () => Xom.Open(g, Maps.cur < Xom.MAPS ? Maps.cur : Maps.homeMap));
            Add(Lang.T("Mèo về ở chung"), "cat", Cats.Adopted, Cats.All.Length, Lang.T("làm quen lâu ngày thì nó theo về"));
            Add(Lang.T("Món ăn biết nấu"), "pot", dish, Kitchen.recipes.Count, Lang.T("nấu thử là nhớ công thức"));
            Add(Lang.T("Đồ trong phòng"), "bed", furn, furnAll, Lang.T("tính luôn món đang cất trong thùng"));
            if (Market.On(g)) { Add(Lang.T("Đồ cũ sưu tầm"), "bed", Market.Owned, Market.Items.Length, string.Format(Lang.T("đủ {0}/15 bộ, bấm để coi"), Market.SetsDone), () => MarketScreen.Open(g, 1)); Add(Lang.T("Kỷ vật"), "bed", Market.KeepsOwned, Market.Keeps.Length, Lang.T("có người gửi tặng, bấm để coi"), () => MarketScreen.Open(g, 2)); }
            Add(Lang.T("Sổ cá"), "fish", FishBook.Count(), FishBook.Total(), Lang.T("bấm để mở sổ"), () => FishBook.Open(g));
            Add(Lang.T("Sổ vỏ sò"), "shell", Shells.Count, Shells.Kinds.Length, Lang.T("bãi Biển Hạnh Phúc, bấm để mở sổ"), () => Shells.Open(g));
            Add(Lang.T("Trứng nhựa"), "egg", Gacha.Count, Gacha.Kinds.Length, Lang.T("máy ở ga Sao Mai, bấm để mở"), () => Gacha.Open(g));
            Add(Lang.T("Album ma"), "ghost", GhostAlbum.Count, GhostAlbum.Slots.Length, Lang.T("ảnh chụp ở Đồi Sương Mù, bấm để mở"), () => GhostAlbum.Open(g));
            float s = 0; foreach (var r in rows) s += r.all > 0 ? r.n / (float)r.all : 0; pct = s / rows.Count;
        }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new StreetBook(g); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }

        string Say() => pct < .15f ? Lang.T("Mới tới mà, từ từ rồi quen con.") : pct < .35f ? Lang.T("Xóm này nhiều người nhớ mặt con rồi đó.") : pct < .6f ? Lang.T("Dì đi chợ, ai cũng hỏi thăm con hết trơn.")
            : pct < .85f ? Lang.T("Con quen mặt hết xóm rồi đó.") : pct < 1 ? Lang.T("Dì kể con nghe gần hết chuyện xóm này rồi đó.") : Lang.T("Con chạy riết rồi rành xóm này hơn dì nữa đó.");

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            int N = rows.Count, half = (N + 1) / 2;
            if (Inp.Down(K.Down)) sel = (sel + 1) % N; if (Inp.Down(K.Up)) sel = (sel + N - 1) % N;
            if (Inp.Down(K.Left) || Inp.Down(K.Right)) sel = (sel + half) % N;
            if (frames > 2 && (Inp.Down(K.Enter) || Inp.Down(K.E)) && rows[sel].open != null) { rows[sel].open(); return; }
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Phố của tôi"), 40, 13, Pal.White, 0);
            c.TextOutlined(u.F10, Lang.T("Ở phố ") + g.day + Lang.T(" ngày · giao ") + Life.N("del") + Lang.T(" đơn · ") + Maps.All[Maps.homeMap].name, 600, 16, Pal.WallYLight, 2);
            // Dì Nga nói một câu, kèm thanh chung
            Guests.Avatar(c, "di-nga", 44, 38);
            c.Fill(98, 40, 500, 40, Pal.Outline); c.Fill(99, 41, 498, 38, Pal.White);
            c.Text(u.F10, "\"" + Say() + "\"", 108, 45, Pal.Outline, 0);
            c.Fill(108, 63, 420, 9, Pal.Outline); c.Fill(109, 64, 418, 7, Bar); if (pct > 0) c.Fill(109, 64, Mathf.Max(1, Mathf.RoundToInt(418 * pct)), 7, Pal.Teal);
            c.Text(u.F10, Mathf.FloorToInt(pct * 100 + .01f) + "%", 590, 61, Pal.TealDark, 2);
            int ph = half > 5 ? 39 : 46, k2 = half > 5 ? 2 : 0; // 12 dòng: ép thấp lại cho vừa
            for (int i = 0; i < N; i++)
            {
                var w = rows[i]; var r = new RectInt(40 + i / half * 284, 92 + i % half * ph, 276, ph - 4 + k2 / 2);
                if (r.Contains(ms) && ms.x > -900 && !Pad.On) sel = i;
                if (click && r.Contains(ms)) { sel = i; if (w.open != null) { w.open(); return; } Sfx.Play("click"); }
                bool full = w.n >= w.all;
                c.Fill(r.x, r.y, r.width, r.height, i == sel ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Paper);
                c.Text(u.F10, w.name, r.x + 8, r.y + 3 - k2, Pal.Outline, 0);
                c.Text(u.F10, w.n + "/" + w.all, r.xMax - 8, r.y + 3 - k2, full ? Pal.TealDark : Pal.OrangeDark, 2);
                int by = r.y + 18 - k2 * 2; c.Fill(r.x + 8, by, r.width - 16, 6, Pal.Outline); c.Fill(r.x + 9, by + 1, r.width - 18, 4, Bar);
                if (w.n > 0) c.Fill(r.x + 9, by + 1, Mathf.Max(1, (r.width - 18) * w.n / w.all), 4, full ? Pal.Teal : Pal.Orange);
                c.Text(u.F10, u.Fit(u.F10, w.sub, r.width - 16), r.x + 8, by + 8 - k2 / 2, Pal.TealDark, 0);
            }
            c.TextOutlined(u.F10, Lang.T("Không có hạn, không có thưởng. Coi cho biết còn chỗ nào chưa thử."), 40, 333, Pal.White, 0);
            c.TextOutlined(u.F10, Pad.On ? Lang.T("Bấm vào ô để mở sổ") : Lang.T("Enter: mở sổ · Esc: đóng"), 600, 333, Pal.WallYLight, 2);
            if (click && !new RectInt(24, 8, 592, 344).Contains(ms)) Close();
        }
    }
}
