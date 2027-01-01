// Tem lễ, sạp lễ, sổ lễ (PLAN_LE.md mục 3), chỉ bản giờ thật.
// Trong mùa lễ, giao đơn lễ, chơi trò, tặng quà... đều được tem, mỗi việc mỗi ngày thật chỉ tính mấy lần đầu. Tem đem ra sạp ở công viên (năm map đều có) đổi bộ đồ của lễ đó về bày phòng.
// Không có hạn, không có quay số: tem xài chưa hết thì năm sau xài tiếp, đồ của lễ nào năm nào cũng quay lại.
// Lưu trong Life: "tem:<lễ>" số tem đang có, "ld:<việc>" = ngày thật << 5 | số lần hôm nay, "ldt" = ngày thật << 16 | trò nào tính rồi, "lebo:<lễ>" năm gom đủ bộ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static partial class Le
    {
        // ---------- tem ----------
        public const int DON = 0, TRO = 1, TREO = 2, LAM = 3, TANG = 4, STORY = 5; // STORY: mấy tem cho chuyện mùa lễ, mỗi năm một lần
        static readonly string[] Jobs = { "don", "tro", "treo", "lam", "tang" };
        public static readonly int[] Cap = { 3, 3, 4, 2, 2 }; // nhiều nhất mấy tem một ngày thật
        const int DISH = 3; // mấy tem một món ăn lễ

        /// <summary>đang mùa lễ có phát tem (lễ nào chưa có bộ đồ thì chưa phát)</summary>
        public static bool Live => RealTime.On && Season.Now >= 0 && Game.I != null && !Game.I.challenge && Array.Exists(Town.All, x => x.set == "le-" + Season.Cur.key);
        /// <summary>map có sạp lễ: thị trấn và bốn khu phố, đợt cắm trại thêm bãi trại bên hồ (đồi, phố Noel thì không)</summary>
        public static bool Here(World w) => RealTime.On && (!w.map.Remote || w.map.camp && HoTrang.Trai);
        public static int Tem => Season.Now < 0 ? 0 : Life.N("tem:" + Season.Cur.key);
        /// <summary>việc này hôm nay được mấy tem rồi</summary>
        public static int Done(int k) { int v = Life.N("ld:" + Jobs[k]); return v >> 5 == RealTime.RDay ? v & 31 : 0; }

        /// <summary>xong một việc lễ: cộng tem, hết lượt hôm nay thì thôi. Trả về số tem được</summary>
        public static int Earn(Game g, int k, int n = 1)
        {
            if (!Live) return 0;
            if (k == DON || k == TREO || k == TANG) LeKhu.Xong(g, Jobs[k], false); // sổ chơi (LeKhu.cs)
            int had = Done(k); n = Mathf.Min(n, Cap[k] - had);
            if (n <= 0) return 0;
            Life.Set("ld:" + Jobs[k], RealTime.RDay << 5 | had + n);
            Give(g, n);
            return n;
        }
        /// <summary>"3 tem"</summary>
        public static string Nt(int n) => n + (Lang.En && n == 1 ? " stamp" : Lang.T(" tem"));
        static void Give(Game g, int n)
        {
            string key = "tem:" + Season.Cur.key; Life.Set(key, Life.N(key) + n);
            string s = "+" + Nt(n);
            if (g.home == null && g.ui.minigame == null && g.ui.modal == null) g.ui.Float(g.P.x, g.P.y - 64, s, Pal.WallYLight);
            else g.ui.Toast(string.Format(Lang.T("{0} lễ, đang có {1}"), s, Tem));
            if (Life.N("temhd") == 0) { Life.Set("temhd", 1); g.ui.Notify(Lang.T("Vừa nhận được tem lễ! Đem ra sạp trong công viên đổi quà. Sổ tem nằm ở mục Hôm nay.")); }
        }
        /// <summary>chơi xong một trò ở công viên: mỗi trò khác nhau chỉ tính một lần một ngày</summary>
        public static void Played(Game g, string id)
        {
            if (!Live) return;
            int bit = 1 << Mathf.Max(0, Array.IndexOf(Games, id)), v = Life.N("ldt"), had = v >> 16 == RealTime.RDay ? v & 0xffff : 0;
            if ((had & bit) != 0) return;
            Life.Set("ldt", RealTime.RDay << 16 | had | bit);
            Earn(g, TRO);
        }
        static readonly string[] Games = { "can", "balloon", "fish", "vong", "loto", "nieu", "ro", "k0", "k1", "k2", "k3", "k4", "k5", "k6", "k7" }; // k0 tới k7: tám việc trong sổ chơi (LeKhu.cs)
        internal static void Cho(Game g, int n) { if (Live) Give(g, n); }
        /// <summary>coi xong chuyện riêng của mùa lễ</summary>
        public static void Story(Game g)
        {
            if (!Live || Life.N("lechuyen:" + Season.Cur.key) == Year(g)) return;
            Life.Set("lechuyen:" + Season.Cur.key, Year(g)); Give(g, STORY);
        }

        // ---------- bộ đồ mỗi lễ ----------
        // Town.All nhớ theo thứ tự (chỗ mèo ghé nằm): lễ nào làm sau thì nối ở cuối, đừng chen vô giữa.
        public static FurnDef[] Goods()
        {
            var l = new List<FurnDef>();
            void Bo(string key, params FurnDef[] a) { foreach (var f in a) { f.set = "le-" + key; f.gift = true; l.Add(f); } }
            FurnDef D(string id, int tem, string name, string desc, bool wall = false) => new FurnDef { id = "le-" + id, tem = tem, name = name, desc = desc, wall = wall };
            Bo("tet",
                D("cuc", 5, Lang.T("Chậu cúc Tết"), Lang.T("Tết nhà nào cũng để một cặp trước cửa.")),
                D("dua", 7, Lang.T("Cặp dưa hấu"), Lang.T("Dán giấy đỏ rồi, để trưng tới mùng Bảy mới xẻ.")),
                D("den", 9, Lang.T("Lồng đèn cây"), Lang.T("Dựng góc phòng, tối bật lên đỏ rực.")),
                D("tac", 10, Lang.T("Chậu tắc"), Lang.T("Ra Giêng hái trái ngâm mật ong được.")),
                D("day", 12, Lang.T("Dây cờ Tết"), Lang.T("Giăng ngang tường ngó cũng ra không khí Tết."), true),
                D("banh", 13, Lang.T("Khay bánh chưng"), Lang.T("Bánh mới luộc còn thơm mùi lá, để ăn dần mấy bữa Tết.")),
                D("mam", 14, Lang.T("Mâm ngũ quả"), Lang.T("Mãng cầu, dừa, đu đủ, xoài, cầu vừa đủ xài là được rồi.")),
                D("trong", 15, Lang.T("Trống hội"), Lang.T("Cái trống này gõ nhẹ thôi, vách phòng trọ mỏng lắm.")),
                D("dao", 17, Lang.T("Cây đào lớn"), Lang.T("Đào ngoài Bắc chở vô, bông hồng đầy cành.")),
                D("lan", 18, Lang.T("Con lân nhồi bông"), Lang.T("Bằng cỡ con lân thật, ôm muốn không hết.")));
            // quà ở quầy trò chơi bốn khu phố, đổi bằng vé (Fair.cs)
            Bo("ve",
                D("chai", 0, Lang.T("Chai cắm đèn"), Lang.T("Chai ném vòng bỏ dây đèn vô, tối bật lên xanh cả góc phòng.")),
                D("to", 0, Lang.T("Tờ lô tô lồng kiếng"), Lang.T("Tờ trúng bữa đó, đem ra tiệm lồng kiếng luôn."), true),
                D("nieu", 0, Lang.T("Niêu trồng cây"), Lang.T("Cái niêu nứt miệng, bỏ đất vô trồng cây vẫn được.")),
                D("ro", 0, Lang.T("Kệ banh"), Lang.T("Bốn trái banh cũ của quầy ném rổ, có một trái hơi mềm.")));
            // món tự làm ở bàn trong công viên (LamDo.cs)
            Bo("lam", D("lam-tet", 0, Lang.T("Bình bông tự cắm"), Lam.Ta("tet")));
            Bay(l, Bo, D); // bảy lễ một tuần (LeBo.cs)
            Bo("so", LeKhu.Do()); // tấm hình thưởng khi đủ sổ chơi (LeKhu.cs)
            Bo("ky", LeKhu.DoKy()); // món để dành sau mỗi chuyện lễ (LeChuyen.cs)
            return l.ToArray();
        }
        public static FurnDef[] Set(Fest f) => Array.FindAll(Town.All, x => x.set == "le-" + f.key);
        public static int Own(Fest f) { int n = 0; foreach (var x in Set(f)) if (Town.Has(x.id)) n++; return n; }
        public static bool Full(Fest f) { var s = Set(f); return s.Length > 0 && Array.TrueForAll(s, x => Town.Has(x.id)); }
        public static bool IsSet(string set) => set != null && set.StartsWith("le-");
        /// <summary>tên bộ, ghi trong phòng khi bấm vô món đồ</summary>
        public static string SetName(string set) { if (set == "le-lam") return Lang.T("Đồ tự làm"); if (set == "le-ky") return Lang.T("Đồ kỷ niệm"); if (set == "le-so") return Lang.T("Hình kỷ niệm"); var f = Array.Find(Season.All, x => "le-" + x.key == set); return f == null ? Lang.T("Quà đổi vé") : string.Format(Lang.T("Bộ đồ {0}"), f.name); }
        /// <summary>ốp điện thoại thưởng khi đủ bộ</summary>
        public static string CaseOf(Fest f) => f.key == "tt" ? "chep" : f.key == "xm" ? "thong" : f.key;

        // ---------- sạp lễ và sổ lễ ----------
        static int tab;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => tab = 0;

        /// <summary>book: mở từ điện thoại, chỉ coi, muốn đổi thì ra sạp</summary>
        public static void Stall(Game g, bool book = false)
        {
            var f = Season.Cur;
            if (f == null) return;
            // tab: đổi tem, mua đồ lễ (bốn lễ lớn), sổ chơi (lễ một tuần, LeKhu.cs)
            var ten = new List<string> { book ? Lang.T("Bộ đồ") : Lang.T("Đổi tem") }; int mua = -1, so = -1; if (!book && f.stall != null) { mua = ten.Count; ten.Add(Lang.T("Mua đồ lễ")); } if (LeKhu.Nay != null) { so = ten.Count; ten.Add(Lang.T("Sổ chơi")); }
            if (tab >= ten.Count) tab = 0;
            var gs = new GridShop(g, book ? string.Format(Lang.T("Bộ đồ {0}"), f.name) : f.Sap, Lang.T("Mua"), () => tab == so ? LeKhu.Trang() : tab == mua ? Season.Buys(g, f) : SetItems(g, f, book));
            void Panel() { gs.side = tab == mua ? (Action<Ui, RectInt, GridItem>)null : tab == so ? LeKhu.Khung : (u, r, it) => Board(u, r, f); gs.purse = tab == mua ? (Func<string>)null : tab == so ? () => LeKhu.Dem(LeKhu.Nay) + "/" + LeKhu.TAM : () => Nt(Tem); }
            if (ten.Count > 1) { gs.tabs = ten.ToArray(); gs.tab = tab; gs.onTab = i => { tab = i; Panel(); }; }
            Panel();
            g.ui.minigame = gs;
            Sfx.Play("select");
        }

        static string Gia(int n) => Lang.En ? n.ToString() : n + Lang.T(" tem"); // chữ "stamps" dài hơn ô, đè qua ô kế bên
        static List<GridItem> SetItems(Game g, Fest f, bool book)
        {
            var l = new List<GridItem>();
            foreach (var d in Set(f))
            {
                var x = d; bool own = Town.Has(x.id);
                l.Add(new GridItem
                {
                    icon = "#room:" + x.id, name = x.name, desc = x.desc + (book && !own ? Lang.T(" Đổi ở sạp trong công viên.") : ""), under = own ? Lang.T("có rồi") : Gia(x.tem),
                    off = book ? !own : own || Tem < x.tem, verb = own ? Lang.T("Phòng có rồi") : string.Format(Lang.T("Đổi {0} tem"), x.tem), act = book ? null : (Func<string>)(() => Trade(g, f, x)),
                });
            }
            if (!book && f.dish != null && Kitchen.Get(f.dish) is Recipe r)
                l.Add(new GridItem
                {
                    icon = "d-" + f.dish, name = r.name, desc = Lang.T("Đồ ăn ngày lễ, đem tặng ai cũng thích."), under = Gia(DISH), off = Tem < DISH, verb = string.Format(Lang.T("Đổi {0} tem"), DISH), act = () =>
                    {
                        if (Tem < DISH) return string.Format(Lang.T("Còn thiếu {0} tem"), DISH - Tem);
                        string e = Kitchen.StoreDish(g, f.dish, 1, 1);
                        if (e != null) return e;
                        Life.Set("tem:" + f.key, Tem - DISH); Kitchen.known.Add(f.dish); Sfx.Play("pick");
                        return null;
                    }
                });
            return l;
        }

        internal static string Trade(Game g, Fest f, FurnDef x)
        {
            if (Town.Has(x.id)) return Lang.T("Phòng có rồi");
            if (Tem < x.tem) return string.Format(Lang.T("Còn thiếu {0} tem"), x.tem - Tem);
            Life.Set("tem:" + f.key, Tem - x.tem);
            Town.furn.Add(x.id); Room.AutoPlace(x.id);
            Sfx.Play("win");
            g.ui.Toast(Lang.T("Đã chở ") + x.name + Lang.T(" về phòng trọ") + Room.GiftNote(x.id));
            if (Full(f) && Life.N("lebo:" + f.key) == 0)
            {
                Life.Set("lebo:" + f.key, Year(g));
                g.ui.Toast(string.Format(Lang.T("Đủ bộ đồ {0} rồi!"), f.name));
                PhoneUI.Give(g, CaseOf(f));
            }
            return null;
        }

        // khung bên phải: con tem đang có, hôm nay còn việc nào được tem, gom được mấy món
        static string JobName(int k) => k == DON ? Lang.T("Giao đơn lễ") : k == TRO ? Lang.T("Chơi trò ở công viên") : k == TREO ? Lang.T("Phụ bà con trang trí") : k == LAM ? Lam.Nay?.tua ?? "" : Lang.T("Tặng quà người quen");
        static bool Ready(int k) => k == TREO ? Treo.Con : k != LAM || Lam.Nay != null;
        static readonly Color32 Cream = new Color32(255, 238, 212, 255), Red = new Color32(0xc8, 0x2f, 0x34, 255), Gone = new Color32(0xa3, 0x5a, 0x37, 255);
        static void Board(Ui u, RectInt r, Fest f)
        {
            var c = u.c; int x = r.x + 14, w = r.width - 28, y = r.y + 34;
            c.TextOutlined(u.F12, Lang.T("Tem hôm nay"), r.x + 12, r.y + 6, Pal.White, 0);
            GridShop.Line(c, r.x + 8, r.y + 24, r.width - 16);
            int left = 0;
            for (int k = 0; k < Jobs.Length; k++)
            {
                if (!Ready(k)) continue;
                int n = Done(k); left += Cap[k] - n;
                c.TextOutlined(u.F10, u.Fit(u.F10, JobName(k), w - Cap[k] * 15 - 6), x, y, n >= Cap[k] ? Pal.WallYLight : Cream, 0);
                for (int i = 0; i < Cap[k]; i++) Stamp(c, r.xMax - 14 - (Cap[k] - i) * 15 + 2, y + 1, i < n);
                y += 21;
            }
            c.TextOutlined(u.F10, left == 0 ? Lang.T("Đủ tem bữa nay rồi, mai làm tiếp.") : Lang.T("Qua 4h sáng là tính lượt ngày mới."), x, y + 1, Cream, 0);
            y += 22; GridShop.Line(c, r.x + 8, y, r.width - 16); y += 9;
            int own = Own(f), all = Set(f).Length;
            c.TextOutlined(u.F10, string.Format(Lang.T("Bộ đồ {0}"), f.name), x, y, Pal.White, 0); c.TextOutlined(u.F10, own + "/" + all + Lang.T(" món"), r.xMax - 14, y, Pal.WallYLight, 2);
            y += 17; c.Fill(x, y, w, 9, Pal.Outline); c.Fill(x + 1, y + 1, w - 2, 7, Gone); if (own > 0) c.Fill(x + 1, y + 1, (w - 2) * own / Mathf.Max(1, all), 7, Pal.Teal);
            y += 15;
            foreach (var s in new[] { own == all ? string.Format(Lang.T("Đủ bộ rồi, ốp \"{0}\" có sẵn trong Cài đặt của điện thoại."), PhoneUI.CaseName(CaseOf(f))) : string.Format(Lang.T("Đủ bộ thì có thêm cái ốp điện thoại \"{0}\"."), PhoneUI.CaseName(CaseOf(f))), Countdown() + ".", Lang.T("Tem xài chưa hết thì năm sau xài tiếp.") })
                foreach (var t in u.F10.Wrap(s, w)) { if (y > r.yMax - 18) return; c.TextOutlined(u.F10, t, x, y, Cream, 0); y += 14; }
        }
        // con tem: giấy răng cưa màu kem, trong đỏ, giữa có ngôi sao. Chưa có thì chỉ là ô lõm
        static readonly string[] StampPx = { ".x.x.x.x.x.x.", "xwwwwwwwwwwwx", ".wrrrrrrrrrw.", "xwrrrryrrrrwx", ".wrrrryrrrrw.", "xwryyyyyyyrwx", ".wrryyyyyrrw.", "xwrrryyyrrrwx", ".wrryyryyrrw.", "xwrryrrryrrwx", ".wrrrrrrrrrw.", "xwwwwwwwwwwwx", ".x.x.x.x.x.x." };
        public static void Stamp(Canvas32 c, int x, int y, bool on)
        {
            for (int j = 0; j < 13; j++) for (int i = 0; i < 13; i++)
            {
                char p = StampPx[j][i]; if (p == '.') continue;
                c.Fill(x + i, y + j, 1, 1, !on ? p == 'w' || p == 'x' ? Gone : Pal.A(Pal.Outline, 70) : p == 'r' ? Red : p == 'y' ? Pal.WallYLight : Cream);
            }
        }
    }
}
