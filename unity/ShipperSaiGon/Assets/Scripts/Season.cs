// Bản 1.3 (PLAN_1.3.md phần A): lịch năm 112 ngày, 4 mùa lễ rơi vào giữa tháng, lặp lại mỗi năm.
// Ở đây: hôm nay lễ gì, treo trang trí lên phố, đơn lễ, sạp lễ ở thị trấn, vé hội chợ, chúc Tết, chơi thử mùa lễ.
// Số đếm để trong Life ("ve" = vé đang có), không đổi cấu trúc bản lưu. Hội chợ: Fair.cs. Cảnh chuyện: FestScene.cs. Sự cố: RoadShows3.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Fest
    {
        public string key, name, dish, skin, rare; // dish: món nấu theo lễ; skin, rare: quà đổi vé chỉ có mùa này
        public string hello;                       // Dì Nga nói sáng ngày đầu
        public string open, mua;                   // giờ thật (Le.cs): Dì Nga nói bữa đầu cả đợt; tên gọi cả đợt
        public string Mua => mua ?? name;
        public string sap; public string Sap => sap ?? Lang.T("Sạp ") + name; // tên sạp
        public (string baseId, string name)[] items; // đơn lễ: mượn quán của món nào, tên món
        public (string kind, string id, int price)[] stall; // kind: furn, bag, dish
    }

    public static class Season
    {
        public const int YEAR = 112, MONTH = 28, TT = 0, HW = 1, XM = 2, TET = 3;
        public const float FEST_PAY = 1.3f, TET_PAY = 1.5f;
        const int FIRST_DAY = 12; // ngày đầu của lễ trong tháng (kéo dài 3 ngày, ngày cuối là Chủ nhật)

        public static Fest[] All => RealTime.On ? _AllRt.V : _All.V;
        static readonly Tr<Fest[]> _AllRt = new Tr<Fest[]>(() => { var l = new List<Fest>(_All.V); l.AddRange(Le.More()); return l.ToArray(); });
        static readonly Tr<Fest[]> _All = new Tr<Fest[]>(() => new Fest[]
        {
            new Fest { key = "tt", name = Lang.T("Trung Thu"), mua = Lang.T("dịp Trung Thu"), open = Lang.T("Vô tháng Tám ta rồi đó con, ngoài công viên bán lồng đèn đông nghẹt. Tụi nhỏ trong xóm đứa nào cũng đòi mua."), dish = "banh-trung-thu", skin = "trung-thu", rare = "den-ong-sao",
                hello = Lang.T("Trung Thu rồi đó con! Mấy bữa nay ai cũng đặt bánh với lồng đèn. Tối ra thị trấn chơi hội chợ nghen, có sạp bán đồ làm bánh nữa đó."),
                items = new[] { ("cake", Lang.T("Hộp bánh trung thu")), ("parcel", Lang.T("Lồng đèn ông sao")), ("cake", Lang.T("Bánh dẻo nhân đậu xanh")) },
                stall = new[] { ("furn", "den-ca-chep", 120000), ("bag", "bot-mi", 12000), ("bag", "dau-xanh", 10000), ("bag", "keo", 10000), ("dish", "banh-trung-thu", 60000) } },
            new Fest { key = "hw", name = "Halloween", mua = Lang.T("dịp Halloween"), open = Lang.T("Sắp tới lễ ma quỷ gì của tụi nhỏ rồi đó con. Nay thấy mấy đứa trong xóm bày mặt nạ, đồ hóa trang ra chơi quá trời."), dish = "sup-bi-do", skin = "bi-ngo", rare = "dau-bi",
                hello = Lang.T("Xóm mình giờ cũng chơi Halloween, tối qua con nít qua xin kẹo quá trời luôn. Nhớ thủ sẵn ít kẹo, tụi nó chặn xe đó."),
                items = new[] { ("parcel", Lang.T("Bộ đồ hóa trang")), ("parcel", Lang.T("Túi kẹo ma quái")), ("cake", Lang.T("Bánh bí đỏ")) },
                stall = new[] { ("furn", "ma-treo", 120000), ("bag", "keo", 10000), ("bag", "bi-do", 15000), ("bag", "toi", 8000), ("dish", "sup-bi-do", 70000) } },
            new Fest { key = "xm", name = Lang.T("Giáng Sinh"), mua = Lang.T("dịp Giáng Sinh"), open = Lang.T("Nhà thờ bên kia đường treo đèn rồi con, xóm mình cũng bắt đầu treo theo. Dì mới lôi cây thông nhựa trong kho ra, bụi không."), dish = "banh-khuc-cay", skin = "noel", rare = "cay-thong",
                hello = Lang.T("Noel tới nơi rồi con. Trời Sài Gòn ba mươi hai độ mà ai cũng choàng khăn, dì nhìn mà dì nực giùm. Nay ngoài đường đông, chạy xe cẩn thận nha con."),
                items = new[] { ("parcel", Lang.T("Hộp quà bí mật")), ("cake", Lang.T("Bánh khúc cây")), ("flower", Lang.T("Cây thông mini")) },
                stall = new[] { ("furn", "vong-noel", 150000), ("bag", "bot-mi", 12000), ("bag", "socola", 20000), ("bag", "keo", 10000), ("dish", "banh-khuc-cay", 70000) } },
            new Fest { key = "tet", name = Lang.T("Tết"), mua = Lang.T("dịp Tết"), dish = "banh-chung", skin = "ngay-tet", rare = "cay-mai",
                hello = Lang.T("Hăm chín Tết rồi con! Hai bữa nay ai cũng gửi quà, tiền ship gấp rưỡi. Tối mai giao thừa, ráng về phòng trước nửa đêm nghen. Còn mùng Một phố nghỉ hết, đi chúc Tết người ta cho có tụ."),
                items = new[] { ("parcel", Lang.T("Giỏ quà Tết")), ("flower", Lang.T("Chậu mai mini")), ("parcel", Lang.T("Cặp bánh tét")) },
                stall = new[] { ("furn", "cau-doi", 150000), ("bag", "gao-nep", 20000), ("bag", "dau-xanh", 10000), ("bag", "la-dong", 8000), ("dish", "banh-chung", 95000) } },
        });

        // ---------- lịch ----------
        static int InYear(int day) => (day - 1) % YEAR + 1;
        public static int Of(int day)
        {
            if (RealTime.On) return RealTime.Fest(Mathf.Max(1, day)).f; // lịch thật
            int d = InYear(Mathf.Max(1, day)), m = (d - 1) / MONTH, k = (d - 1) % MONTH + 1;
            return k >= FIRST_DAY && k < FIRST_DAY + 3 ? m : -1;
        }
        public static int FirstDay(int f) => f * MONTH + FIRST_DAY;
        static Game G => Game.I;
        public static int Now => G == null || G.challenge || G.atTitle ? -1 : Of(G.day);
        public static Fest Cur => Now < 0 ? null : All[Now];
        public static int DayIn => DayIn0(G.day);   // 0, 1, 2 trong mùa lễ
        public static int DayIn0(int day) => RealTime.On ? RealTime.Fest(day).k : (InYear(day) - 1) % MONTH + 1 - FIRST_DAY;
        public static bool IsNewYear(int day) => RealTime.On ? RealTime.Fest(day) == (TET, 2) : Of(day) == TET && (InYear(day) - 1) % MONTH + 1 == FIRST_DAY + 2;
        public static bool NewYear => Now == TET && DayIn == 2;                   // mùng Một
        /// <summary>ngày chính của lễ. Bản thường: cả ba ngày lễ. Giờ thật: lễ dài một hai tuần, chỉ ba ngày chính là đơn dày, tiền cao</summary>
        public static bool Main => Now >= 0 && (!RealTime.On || DayIn >= 0 && DayIn <= 2);
        public static int YearNo => RealTime.On ? Le.Year(G) : (G.day - 1) / YEAR; // giờ thật: năm dương lịch, vì đếm ngày phố thì chưa đầy một tháng đã sang "năm" mới

        // lễ kế tiếp và còn mấy ngày (0 = đang lễ)
        public static (Fest f, int left) Next(int day)
        {
            if (RealTime.On && Game.I != null && day == Game.I.day) // giờ thật: tìm theo ngày lịch cho nhanh, trả về số ngày phố (~4 ngày phố một ngày thật)
            {
                var (rf, rk) = RealTime.NextFest();
                if (rf >= 0 && rk == 0) return (All[rf], 0);
                if (rf >= 0) for (int k = Mathf.Max(1, rk * 4 - 4); k <= rk * 5 + 8; k++) if (Of(day + k) == rf) return (All[rf], k);
            }
            for (int k = 0, n = RealTime.On ? 1700 : YEAR; k <= n; k++) { int f = Of(day + k); if (f >= 0) return (All[f], k); }
            return (All[0], 0);
        }
        public static string Countdown(int day)
        {
            if (RealTime.On) return Le.Countdown(); // đếm bằng ngày thật
            var (f, n) = Next(day);
            return n == 0 ? Lang.T("Đang lễ ") + f.name : n == 1 ? Lang.T("Mai là ") + f.name : Lang.T("Còn ") + n + Lang.T(" ngày tới ") + f.name;
        }

        // ---------- vé ----------
        public static int Tickets => Life.N("ve");
        public static void AddTickets(int n) { Life.Add("ve", n); if (n > 0) Life.Add("ve_all", n); }

        // ---------- đơn lễ ----------
        // NewOffer vừa chọn một món thường: mùa lễ thì có lúc đổi thành món lễ (mượn quán của món gốc)
        public static ItemDef Roll(ItemDef it)
        {
            var f = Cur;
            if (f == null || UnityEngine.Random.value > (!Main ? .4f : Now == TET ? .7f : .5f) && !NewYear) return null;
            var (b, name) = f.items[UnityEngine.Random.Range(0, f.items.Length)];
            var o = Array.Find(Data.Items, x => x.id == b);
            if (o == null || o.lot == null) return null;
            return new ItemDef { id = o.id, name = name, shopName = o.shopName, shell = o.shell, icon = o.icon, spill = o.spill, frag = o.frag, pay = o.pay, wet = o.wet, hot = false, urgent = false, lot = o.lot };
        }
        public static float Pay(bool fest) => !Main ? 1 : (fest ? FEST_PAY : 1) * (Now == TET && !NewYear ? TET_PAY : 1);

        public static void Delivered(Game g, Order o)
        {
            if (!o.fest) return;
            AddTickets(1);
            g.ui.Float(g.P.x, g.P.y - 50, Lang.T("+1 vé hội chợ"), Pal.OrangeLight);
            Le.Earn(g, Le.DON);
        }

        // mùng Một: quán xá nghỉ, chỉ còn hàng rong, tạp hóa, nhà thuốc, cây xăng, nhà người quen
        static readonly HashSet<string> Work = new HashSet<string> { "cong_trinh", "buu_dien_hem_roi", "tiem_kim_khi", "nha_kho_ven_song" };
        public static bool Closed(Stop s)
        {
            if (!NewYear) return false;
            if (s.kind == "food") return !s.place.id.StartsWith("cart") && s.place.id != "parcel" && s.place.id != "med";
            return s.kind == "garage" || s.kind == "clothes" || s.kind == "household" || s.kind == "tools" || s.kind == "buyback" || s.kind == "market" || s.kind == "spot" && Work.Contains(s.id);
        }

        // ---------- sang ngày ----------
        // trả về true nếu phải dựng lại map (đổi trang trí, đổi người đi đường, phố vắng mùng Một)
        public static bool Changed(int day) => Of(day) != Of(day - 1) || IsNewYear(day) || IsNewYear(day - 1);

        // sáng ra ở phòng trọ: Dì Nga báo lễ; Chủ nhật thường thì nhắc có hội chợ
        public static void Morning(Game g)
        {
            if (g.challenge) return;
            if (RealTime.On) { Le.Morning(g); return; }
            var f = Cur;
            if (f == null)
            {
                if (Fair.Day(g.day)) g.ui.Notify(Lang.T("Chủ nhật: tối nay thị trấn có hội chợ, 17h–22h"));
                else { var (nf, n) = Next(g.day); if (n == 3) g.ui.Notify(Lang.T("Còn 3 ngày tới ") + nf.name); }
                return;
            }
            string t = DayIn == 0 ? f.hello : NewYear ? Lang.T("Mùng Một, năm mới vui vẻ nghen con! Quán xá nghỉ hết rồi, app cũng vắng. Đi một vòng chúc Tết người quen đi, ai cũng chờ.") : null;
            if (t == null) return;
            if (g.ui.modal != null) { g.ui.Notify(Lang.T("Hôm nay là ") + f.name); return; }
            if (NewYear) Life.Say(g, Lang.T("Mùng Một Tết"), "di-nga", Lang.T("Dì Nga"), t, () => { Life.Pay(g, 50000); g.ui.Toast(Lang.T("Dì Nga lì xì 50k")); });
            else Life.Say(g, Lang.T("Mùa lễ: ") + f.name, "di-nga", Lang.T("Dì Nga"), t, () => g.ui.Notify(Lang.T("Đơn lễ trả thêm 30%, mỗi đơn kèm một vé hội chợ. Hội chợ ở thị trấn mở 17h–22h.")));
        }

        // ---------- trang trí ----------
        static int Hash(float a, float b) { unchecked { int h = (int)a * 73856093 ^ (int)b * 19349663; h ^= h >> 13; h *= 0x5bd1e99; return (h ^ h >> 15) & 0x7fffffff; } }
        static Transform deco;
        static World decoWorld;

        public static readonly List<Vector3> Lights = new List<Vector3>(); // đồ phát sáng: x, y, bán kính (khoét vào lớp phủ đêm)
        static readonly List<Vector3> mine = new List<Vector3>();          // trong đó đèn nào của đồ lễ: treo lại thì chỉ gỡ mấy cái này

        internal static void Put(string name, float x, float y, int order = int.MinValue, bool top = false)
        {
            string p = "fest/" + name;
            if (!Art.Has(p)) return;
            float gr = name.StartsWith("stall") || name.StartsWith("fair-") || name.StartsWith("ban-") ? 46 : name.EndsWith("-string") ? 40 : name.StartsWith("lantern") || name.StartsWith("star") || name == "carp" ? 20 : name.StartsWith("hw-pump") ? 18 : name.StartsWith("xm-tree") || name == "trai-lua" ? 26 : name == "trai-den" ? 18 : name.StartsWith("kl-") ? name.Contains("-xe") ? 44 : name.Contains("-lo") ? 28 : 0 : 0;
            if (gr > 0) { var v = new Vector3(x, top ? y + 14 : y - (gr > 40 ? 22 : name.Contains("-coc") ? 24 : 9), gr); Lights.Add(v); mine.Add(v); } // cọc đèn thì đèn nằm trên cao
            Art.SR(name, Art.Spr(p, top ? new Vector2(.5f, 1f) : Art.Bottom), x, y, order == int.MinValue ? Art.Sort(y) : order, deco);
        }

        // treo lên mặt tiền và vỉa hè, không cái nào chặn đường
        public static void Decorate(World w)
        {
            if (deco != null && decoWorld == w) { UnityEngine.Object.Destroy(deco.gameObject); foreach (var v in mine) Lights.Remove(v); } // treo lại giữa chừng: đèn của công viên (Xom.cs) để yên
            else Lights.Clear();
            mine.Clear();
            deco = new GameObject("Fest").transform;
            deco.SetParent(w.root, false);
            decoWorld = w; Treo.Clear();
            int f = Now;
            if (w.map.town || Le.Here(w)) Town(w, f);
            LeKhu.Build(w, deco); // chỗ chơi chính của lễ (LeKhu.cs); hết lễ cũng gọi để dọn
            if (f < 0) return;
            if (Le.Here(w) && !w.map.Remote && Treo.Co(f)) { Treo.Build(w, f, deco); foreach (var l in Treo.Da) House(l, f); } // giờ thật: xóm treo dần từng bữa, nhà nào đang treo dở thì nhờ mình phụ (Treo.cs)
            else foreach (var l in w.lots) if (Hash(l) % 100 < 78) House(l, f);
            if (!w.map.town) foreach (var b in w.blocks) if (b.Normal) Strings(b, f);
        }

        public static int Hash(Lot l) => Hash(l.door.x, l.bottom);
        public static bool CoDay(Lot l) => RealTime.On && !l.north && l.w >= 78 && Hash(l) / 100 % 3 == 0;
        /// <summary>một món đồ lễ trước nhà: chân món nằm lệch bao nhiêu so với giữa chân tường. lop: -1 đứng dưới đất, 0 và 1 dán trên tường</summary>
        public struct Mon { public string id; public float dx, dy; public int lop; }
        /// <summary>nhà này mùa này bày mấy món gì, ở đâu (giờ thật: ít nhất ba món, để có cái mà phụ treo)</summary>
        public static List<Mon> Items(Lot l, int f)
        {
            var o = new List<Mon>(); int h = Hash(l) / 100; float side = Mathf.Min(l.w / 2 - 7, 19); int flip = h % 2 == 0 ? 1 : -1; bool rt = RealTime.On;
            void Tuong(string id, float dx, float dy, int lop = 0) => o.Add(new Mon { id = id, dx = dx, dy = dy, lop = lop }); // dán trên tường, trước mặt nhà
            void Dat(string id, float dx, float dy = 3) => o.Add(new Mon { id = id, dx = dx, dy = dy, lop = -1 });              // đứng trên vỉa hè, sát tường
            bool day = CoDay(l); // nhà mặt đường, rộng: giăng thêm sợi dây cờ, dây đèn ngang mặt tiền
            switch (f)
            {
                case TT:
                    Tuong(h % 5 == 0 ? "lantern-yellow" : "lantern-red", -side, -16); Tuong(h % 5 == 0 ? "lantern-yellow" : "lantern-red", side, -16);
                    if (day) Tuong("tt-string", 0, -20, 1);
                    if (h % 3 == 1 && l.w > 60) Tuong("carp", flip * (side + 12), -30);
                    else if (h % 3 == 0 || rt && !day) Tuong(h % 2 == 0 ? "star-red" : h % 7 < 3 ? "star-green" : "star-yellow", 0, -30, 1);
                    break;
                case HW:
                    Dat(h % 3 == 0 ? "hw-pumpkins" : "hw-pumpkin", flip * side);
                    if (h % 3 != 1 || rt) Dat("hw-pumpkin", -flip * side);
                    if (h % 4 == 0 || rt && h % 4 == 2) Tuong(rt ? "hw-ma" : "hw-ghost", -flip * (side + 2), rt ? -21 : -14); // giờ thật: con ma treo tường, bỏ cái bóng dưới đất
                    else if (h % 4 == 1 || rt) Tuong("hw-web", flip * side, -24);
                    if (day) Tuong("hw-string", 0, -44, 1);
                    break;
                case XM:
                    Tuong("xm-wreath", 0, -26);
                    if (h % 3 == 0) Dat("xm-tree2", flip * (side + 8), 6);
                    else if (h % 3 == 1 || rt) Dat(h % 2 == 0 ? "xm-gifts" : "xm-gifts2", flip * side);
                    if (h % 7 == 2 || rt && h % 7 < 5) Dat("xm-nut", -flip * side);
                    else if (rt) Dat(h % 2 == 0 ? "xm-gifts2" : "xm-gifts", -flip * side);
                    if (day) Tuong("xm-string", 0, -45, 1);
                    break;
                case TET:
                    Tuong("tet-doi-l", -14, -4); Tuong("tet-doi-r", 14, -4);
                    string a = rt && h % 5 > 2 ? h % 5 == 3 ? "tet-cuc" : "tet-van-tho" : h % 3 == 0 ? "tet-mai" : h % 3 == 1 ? "tet-dao" : "tet-quat";
                    Dat(a, -side - 4, 5); if (h % 5 != 0) Dat(a, side + 4, 5);
                    if (day) Tuong("tet-string", 0, -30, 1);
                    break;
                default: Le.Truoc(f, h, side, flip, day, Tuong, Dat); break; // bảy lễ một tuần (LeBo.cs)
            }
            return o;
        }
        /// <summary>cất mấy sợi dây giăng ngang hẻm trong lúc phụ treo, khỏi che mặt nhà</summary>
        public static void CatDay(bool cat) { if (deco != null) foreach (var r in deco.GetComponentsInChildren<SpriteRenderer>()) if (r.sortingOrder == 20003) r.forceRenderingOff = cat; }
        static void House(Lot l, int f) { foreach (var m in Items(l, f)) Hang(l, m); }
        /// <summary>treo một món lên nhà (đèn đóm sáng luôn)</summary>
        public static void Hang(Lot l, Mon m) => Put(m.id, l.door.x + m.dx, l.bottom + m.dy, m.lop < 0 ? int.MinValue : Art.Sort(l.bottom) + 2 + m.lop);

        // dây treo ngang miệng hẻm, dưới dây điện
        static void Strings(Block b, int f)
        {
            string s = All[f].key + "-string";
            float top = (b.oy + 8) * World.T - 42, x = (b.ox + 9) * World.T;
            for (int i = -1; i <= 1; i++) Put(s, x + i * 84, top, 20003, true);
        }

        // công viên thị trấn: sạp lễ ở lối vào, hội chợ ở lối ngang
        public static Block Park(World w) => w.blocks.Find(b => b.park);
        static void Town(World w, int f)
        {
            var b = Park(w);
            if (b == null) return;
            const int T = World.T;
            if (f >= 0 && Art.Has("fest/stall-" + All[f].key))
            {
                var p = StallPos(w);
                Put("stall-" + All[f].key, p.x, p.y - 10);
                if (RealTime.On && (f == TT || f == TET)) // bày trên cỏ, trước sạp: Trung Thu cắm cọc lồng đèn, Tết để mai đào chậu lớn, chậu bông nhỏ đứng trước (bên phải có cửa tàu điện ngầm nên chỉ còn chừng 55 điểm)
                {
                    float y = p.y - 6;
                    foreach (var (n, dx, dy) in f == TT ? new[] { ("lantern-coc-do", -34, 12), ("star-coc", -54, 15), ("trong-to", -76, 15), ("lantern-coc-vang", 30, 12), ("star-coc", 49, 15) }
                        : new[] { ("tet-mai-to", -46, 9), ("tet-dua", -29, 21), ("tet-van-tho", -60, 21), ("trong-to", -78, 15), ("tet-dao-to", 42, 9), ("tet-cuc", 27, 21), ("tet-van-tho", 53, 21) }) Put(n, p.x + dx, y + dy);
                }
                else if (f > TET) { if (!w.map.camp) foreach (var (n, dx, dy) in Le.CanhSap(f)) Put(n, p.x + dx, p.y + dy); } // bên hồ chật, chỉ để cái sạp
                else
                {
                    string a = f == TT ? "lantern-yellow" : f == HW ? "hw-pumpkins2" : f == XM ? "xm-tree" : "tet-mai";
                    bool xm = RealTime.On && f == XM; // cây thông bên trái đứng sau tán cây công viên thì bị che gần hết: kéo ra trước tán
                    Put(a, p.x - (xm ? 34 : 40), p.y + (xm ? 16 : -6)); Put(f == TET ? "tet-dao" : a, p.x + (xm ? 34 : 40), p.y + (xm ? 16 : -6));
                }
            }
            if (Lam.Co(w)) { var p = Lam.Cho(w); Put("ban-" + All[f].key, p.x, p.y - 12); Lam.Build(w, deco); } // bàn làm đồ (LamDo.cs)
            if (!Fair.Here(w)) return;
            foreach (var (id, p) in Fair.Stalls(w)) Put("fair-" + id, p.x, p.y - 12);
            if (!w.map.town) return;
            string s = f >= 0 ? All[f].key + "-string" : "tt-string";
            for (int i = 0; i < 4; i++) Put(s, (b.ox + 9) * T + (i - 1.5f) * 70, (b.oy + (LeKhu.Nay != null ? 5.5f : 9.6f)) * T - 78, 20003, true); // có khu lễ thì dây đèn treo sát hàng rào phía trên, khỏi che người chơi
        }
        public static Vector2 StallPos(World w) { var b = Park(w); return w.map.camp ? new Vector2((b.ox + 5.6f) * World.T, (b.oy + 9.9f) * World.T) : new Vector2((b.ox + 9) * World.T, (b.oy + 15.2f) * World.T); }

        public static void AddStops(World w)
        {
            if (!w.map.town && !Le.Here(w) || G == null || G.challenge || Park(w) == null) return;
            Treo.AddStops(); Lam.AddStops(w); LeKhu.AddStops(w);
            if (Now >= 0 && Art.Has("fest/stall-" + Cur.key)) { var p = StallPos(w); Food.stops.Add(new Stop { kind = "fest", name = Cur.Sap, pos = p, labelY = p.y - 62 }); }
            if (Fair.Here(w))
                foreach (var (id, p) in Fair.Stalls(w)) Food.stops.Add(new Stop { kind = "fair", id = id, name = Fair.NameOf(id), pos = p, labelY = p.y - 62 });
        }

        // ---------- sạp lễ ----------
        public static void Stall(Game g)
        {
            var f = Cur;
            if (f == null) return;
            if (RealTime.On) { Le.Stall(g); return; }
            g.ui.minigame = new GridShop(g, f.Sap, Lang.T("Mua"), () => Buys(g, f));
            Sfx.Play("select");
        }
        /// <summary>đồ lễ bán bằng tiền: món trang trí cũ, nguyên liệu, món làm sẵn</summary>
        public static List<GridItem> Buys(Game g, Fest f)
        {
                var l = new List<GridItem>();
                foreach (var (kind, id, price) in f.stall)
                {
                    int p = price;
                    if (kind == "furn")
                    {
                        var d = Array.Find(Shipper.Town.Furn, x => x.id == id);
                        bool own = Shipper.Town.Has(id);
                        l.Add(new GridItem { icon = id, name = d.name, desc = d.desc + (own ? Lang.T(" · phòng có rồi") : Lang.T(" · chỉ bán mùa này, mua xong chở thẳng về phòng trọ")), price = own ? -1 : p, off = own, act = () =>
                        {
                            if (own) return Lang.T("Phòng có rồi");
                            if (!Life.Spend(g, p)) return Lang.T("Không đủ tiền");
                            Shipper.Town.furn.Add(id);
                            g.ui.Toast(Lang.T("Đã chở ") + d.name + Lang.T(" về phòng trọ"));
                            return null;
                        } });
                    }
                    else if (kind == "bag")
                    {
                        int i = Bag.Find(id);
                        l.Add(new GridItem { icon = id, name = Bag.Defs[i].name, desc = Bag.Defs[i].desc, price = p, most = () => Bag.MaxBuy(g, i, p), many = q =>
                        {
                            string e = Bag.BuyAt(g, i, p, q);
                            if (e == null) g.dayS.food += p * q;
                            return e;
                        } });
                    }
                    else
                    {
                        var r = Kitchen.Get(id);
                        if (r == null) continue;
                        l.Add(new GridItem { icon = "d-" + id, name = r.name, desc = Lang.T("Món lễ làm sẵn. Đem tặng ai cũng thích. Tự nấu thì ngon và bán được giá hơn: ") + Recipe(r) + ".", price = p, most = () => Mathf.Min(g.money / p, Kitchen.DishRoom(g, id, 1)), many = q =>
                        {
                            if (g.money < p * q) return Lang.T("Không đủ tiền");
                            string e = Kitchen.StoreDish(g, id, 1, q);
                            if (e != null) return e;
                            g.money -= p * q; g.dayS.food += p * q;
                            Kitchen.known.Add(id);
                            Sfx.Play("cash");
                            return null;
                        } });
                    }
                }
                return l;
        }
        static string Recipe(Recipe r)
        {
            var n = new List<string>();
            foreach (var i in r.items) { int k = Bag.Find(i); if (k >= 0) n.Add(Bag.Defs[k].name.ToLower()); }
            return string.Join(", ", n);
        }
        public static bool IsDish(string rid) { var f = Cur; return f != null && f.dish == rid; }

        // ---------- ghé khách quen mùa lễ ----------
        public const int SCENE_HEARTS = 3;
        static string[] Hosts(int f) => f == TT ? new[] { "be_na" } : f == HW ? new[] { "chu_nam_ga" } : f == XM ? new[] { "lan_nguoi_yeu", "chi_mai_chung_cu" } : new string[0];
        public static bool HasScene(Friend f) => Now >= 0 && Array.IndexOf(Hosts(Now), f.key) >= 0 && !G.story.done.Contains("le_" + Cur.key);
        public static string SceneHint(Friend f) => !HasScene(f) ? null : f.Hearts >= SCENE_HEARTS ? Lang.T("★ Chuyện mùa lễ, ghé nhà sau 17h nha") : Lang.T("Mùa lễ có chuyện muốn nhờ, cần ") + SCENE_HEARTS + Lang.T(" tim");
        static bool CanGreet(Friend f) => (NewYear || RealTime.On && Now == TET && DayIn > 2 && DayIn <= 4) && Life.N("chuc:" + f.key, -1) != YearNo; // giờ thật: chúc được tới mùng Ba

        public static void VisitOptions(Game g, Friend f, List<(string, Action)> opts)
        {
            if (HasScene(f) && f.Hearts >= SCENE_HEARTS)
                opts.Add(("★ " + FestScene.TitleOf(Now), () =>
                {
                    if (g.Hour < 17) { Life.Say(g, f.name, f.face, f.name, Lang.T("Chiều tối hãy ghé nghen, chuyện này phải trời sụp tối mới làm được.")); return; }
                    FestScene.Play(g, Now);
                }));
            if (CanGreet(f)) opts.Add(("★ " + Lang.T("Chúc Tết"), () => Greet(g, f)));
        }

        static void Greet(Game g, Friend f)
        {
            Life.Set("chuc:" + f.key, YearNo);
            string[] t =
            {
                Lang.T("Ừ, bà chúc con chân cứng đá mềm, chạy xe bình an. Bao nhỏ thôi, mà bà gói từ hôm qua lận."),
                Lang.T("Chúc chú năm mới giao bánh sinh nhật cho con tiếp! Con cũng có bao lì xì nè, tiền heo đất của con đó."),
                Lang.T("Chúc anh năm mới đường thông, đèn xanh. Trong bao có bài thơ hai câu, đừng đọc trước mặt tui."),
                Lang.T("Năm mới mạnh giỏi nghen! Đại Ca nhà chú gáy mừng tuổi con từ bốn giờ sáng, nghe chưa?"),
                Lang.T("Chúc em năm mới không gặp khách bom hàng. Chị thì mong không ai kêu sửa lần cuối."),
            };
            int i = Array.IndexOf(Friends.All, f), v = 20000 + 10000 * f.Hearts;
            Life.Say(g, Lang.T("Chúc Tết"), f.face, f.name, t[Mathf.Clamp(i, 0, t.Length - 1)], () =>
            {
                Life.Pay(g, v); Needs.Buff("vui"); Friends.Add(g, f, 5); Le.Earn(g, Le.TANG);
                g.ui.Toast(f.name + Lang.T(" lì xì ") + Data.K(v));
            });
        }

        // ---------- 31/12 dương lịch (bản 2.0) ----------
        // hai ngày 31/12 với 1/1 thật, tối phố đang ở phòng thì Dì Nga rủ lên sân thượng coi pháo bông. Mỗi tối phố hỏi một lần, không đi cũng không sao.
        public static bool Solar { get { if (!RealTime.On) return false; var n = RealTime.Now; return n.Month == 12 && n.Day == 31 || n.Month == 1 && n.Day == 1; } }
        public static int SolarYear { get { var n = RealTime.Now; return n.Month == 12 ? n.Year + 1 : n.Year; } }
        /// <summary>còn mấy phút thật nữa có pháo bông; -1: chưa tới gần hoặc coi rồi</summary>
        public static float SolarIn(Game g)
        {
            var n = RealTime.Now;
            if (Life.N("rf") == SolarYear || !Solar && (n.Month != 12 || n.Day < 21)) return -1;
            if (!Solar) return (float)(new DateTime(n.Year, 12, 31) - n).TotalMinutes;
            return g.Hour >= 19 && g.Hour < 27 ? 0 : RealTime.MinutesUntil(19);
        }
        static float roofT;
        public static void RoofTick(Game g, float dt)
        {
            if (g.home == null || g.home.edit || g.home.feed || g.ui.modal != null || g.ui.minigame != null || g.ui.phoneOpen || g.challenge || g.trial || g.Hour < 19 || g.Hour >= 27 || !Solar || Life.Today("roof") || Life.N("rf") == SolarYear) { roofT = 0; return; }
            if ((roofT += dt) < 1.5f) return;
            Life.Mark("roof");
            Life.Ask(g, FestScene.TitleOf(FestScene.SOLAR), "di-nga", new[] { (Lang.T("Dì Nga"), RealTime.Now.Month == 12 ? Lang.T("Nay ba mươi mốt tây rồi con. Ngoài sông sắp bắn pháo bông, lên sân thượng coi với dì cho vui.") : Lang.T("Hôm qua con bận hả? Nay ngoài sông bắn thêm một đợt nữa đó. Lên sân thượng coi với dì.")) },
                (Lang.T("Dạ, con lên liền"), () => FestScene.Play(g, FestScene.SOLAR)), (Lang.T("Thôi con nằm nghỉ chút"), null));
        }

        // ---------- đêm giao thừa ----------
        // tối ngày thứ hai của mùa Tết, bước vào phòng sau 19h hoặc lên giường là tới cảnh này; true = đang mở cảnh, khoan ngủ
        public static bool Eve(Game g, Action then = null)
        {
            if (g.challenge || Now != TET || DayIn != 1 || g.Hour < 19 || Life.N("giaothua", -1) == YearNo) return false;
            Life.Set("giaothua", YearNo);
            FestScene.Play(g, TET, then);
            return true;
        }

        // ---------- chơi thử một mùa lễ (menu chính), không đụng bản lưu ----------
        public static void Trial(Game g, int f)
        {
            g.trial = true; g.atTitle = false;
            g.ui.minigame = null; g.ui.modal = null;
            g.day = FirstDay(f) + (f == TET ? 1 : 0);
            g.money = 2000000; g.rep = 75; g.soul = 70; Level.lv = 4; Level.xp = 0;
            Rent.Due = g.day + 14; Rent.asked = g.day;
            foreach (var x in Friends.All) { Life.Set("fr:" + x.key, 1); g.story.rel[x.key] = 70; }
            AddTickets(15);
            Kitchen.Load();
            foreach (var x in All) if (x.dish != null) Kitchen.known.Add(x.dish);
            g.weather.Plan(g.day); Trends.Plan(g.day); Missions.Plan(g.day); Kitchen.Plan(g.day);
            g.dayT = (15.5f - Game.START_H) / (Game.END_H - Game.START_H) * Game.DAY_LEN;
            g.SwitchMap(Maps.homeMap, 0);
            g.mapTitleT = 0;
            g.inc.PlanFest(g.dayT + 18);
            var m = new Modal { title = Lang.T("Chơi thử: ") + All[f].name };
            m.lines.Add(("", Lang.T("Bạn vào thẳng 15h30 ngày ") + g.day + Lang.T(", quen đủ 5 người và có sẵn 15 vé hội chợ. Bản lưu thật không bị đụng tới, chơi xong bấm Esc rồi Về menu chính.")));
            m.lines.Add(("", f == TET ? Lang.T("Nên thử: chạy vài đơn Tết, ra thị trấn coi hội chợ, rồi về phòng trước nửa đêm để đón giao thừa. Ngủ dậy là mùng Một, đi chúc Tết.")
                : Lang.T("Nên thử: chạy vài đơn lễ, ghé nhà khách quen có chuyện mùa lễ sau 17h (bấm trái tim trên điện thoại để xem là ai), rồi qua cầu bên trái ra thị trấn chơi hội chợ 17h–22h.")));
            m.buttons.Add(Lang.T("Bắt đầu (Enter)"));
            g.ui.Open(m);
        }
    }

    public class FestMenu : MenuScreen
    {
        public FestMenu(Game g, Action back)
        {
            title = Lang.T("Chơi thử mùa lễ");
            sub = Lang.T("Vào thẳng một ngày lễ, không ảnh hưởng bản lưu");
            onBack = back;
            string[] hint = { Lang.T("Múa lân, rước đèn với Bé Na"), Lang.T("Con nít đòi kẹo, con ma trên mái nhà Chú Năm"), Lang.T("Ông già Noel giành đơn, quà bí mật ở chung cư"), Lang.T("Đêm giao thừa ở phòng trọ, mùng Một đi chúc Tết") };
            for (int i = 0; i < hint.Length; i++) { int k = i; Add(Season.All[i].name, () => Season.Trial(g, k), hint[i]); }
            Add(Lang.T("Quay lại"), back);
        }
    }
}
