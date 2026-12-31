// Phím T (chỉ trong Unity Editor, Game.TEST_KEYS): menu thử cho người làm game. Build ra exe / APK thì tự tắt.
// Mở hết map, full tiền, full nâng cấp, sơn, quần áo, đồ phòng, khách quen, nhảy tới mùa lễ, thử minigame, đi thẳng tới đường đua.
using System;
using UnityEngine;

namespace Shipper
{
    public class TestMenu : MenuScreen
    {
        public TestMenu(Game g)
        {
            title = "TEST (chỉ có ở bản thử)";
            sub = "Enter: chọn · Esc: đóng. Bấm FULL HẾT là có đủ mọi thứ.";
            onBack = () => g.ui.minigame = null;
            if (RealTime.On) Add("Sang nhà hàng xóm, nằm giường ...", () => g.ui.minigame = new TestMenu25(g), "Bản 2.1.1: vô thẳng từng nhà, khỏi chờ quen");
            if (Market.On(g)) Add("Đồ mới bản 2.1 ...", () => g.ui.minigame = new TestMenu21(g), "Chợ Đồ Cũ, đồ theo bộ, kỷ vật, thuê thêm phòng, mèo đi lạc");
            if (Market.On(g)) Add("Đồ xài được, nhạc, tranh, cá, mèo ghé ...", () => g.ui.minigame = new TestMenu22(g), "Bản 2.1 đợt hai: thử từng món, khỏi chờ");
            if (Roof.On(g)) Add("Sân thượng, ngắm sao, cúp điện ...", () => g.ui.minigame = new TestMenu23(g), "Bản 2.1 đợt bốn: trồng cây, bà con, bầu trời");
            if (Guests.On(g)) Add("Đồ mới bản 2.0 ...", () => g.ui.minigame = new TestMenu20(g), "Khách ghé, góp xóm, sổ làm quen, pháo bông");
            Add("FULL HẾT", () => { All(g); Close(g, "Đã full: tiền, cấp 6, hết map, xe xịn, sơn, đồ, khách quen 5 tim"); }, "Cả mấy dòng dưới cộng lại");
            Add("+10 triệu", () => { g.money += 10000000; Close(g, "+10 triệu"); });
            Add("Cấp 6 + mở hết map", () => { MaxLevel(); Close(g, "Cấp 6, qua cầu thoải mái"); });
            Add("Xe xịn nhất + hết sơn", () => { Bike(g); Close(g, "Đã lắp hết nâng cấp, có đủ 10 màu sơn"); });
            Add("Quần áo + đồ phòng + vé", () => { Stuff(); Close(g, "Có hết quần áo, đồ phòng, 99 vé"); });
            Add("Khách quen 5 tim", () => { Friends5(g); Close(g, "5 khách quen đủ 5 tim"); });
            Add("No, khỏe, hết bệnh, đầy xăng", () => { Heal(g); Close(g, "Khỏe re"); });
            if (RealTime.On)
            {
                Add("Giờ giả +1 giờ", () => { RealTime.offsetH += 1; Close(g, "Giờ máy giả: " + RealTime.Now.ToString("dd/MM HH:mm")); }, "Bản thời gian thực: cộng giờ để thử");
                Add("Giờ giả +1 ngày thật", () => { RealTime.offsetH += 24; Close(g, "Giờ máy giả: " + RealTime.Now.ToString("dd/MM HH:mm")); }, "Ngày thật mới lúc 4h (lễ, cá hiếm)");
                Add("Sang ngày phố kế", () => { g.ui.minigame = null; TestMenu21.NextDay(g); g.ui.Toast("(test) Ngày phố " + g.day); }, "Tiền trọ, độ đói, mèo, hàng ở chợ tính theo ngày phố");
                Add("Giờ phố +3 tiếng", () => { RealTime.offsetH += RealTime.RealMinPerGameHour * 3 / 60.0; Close(g, "Giờ phố: " + g.Hhmm()); }, "1 giờ phố ≈ 14 phút thật");
            }
            Add("Nhảy tới mùa lễ kế tiếp", () => { NextFest(g); }, "Đổi ngày sang ngày đầu lễ kế, dựng lại phố");
            Add("Tới đường đua map này", () => { ToRace(g); }, "Đứng sẵn cạnh cờ caro");
            var mp = Add("Sang map", null, "← →: chọn map, Enter: đi");
            int pick = Maps.cur;
            mp.value = () => Maps.All[pick].name;
            mp.adj = d => pick = (pick + Maps.All.Length + (d > 0 ? 1 : -1)) % Maps.All.Length;
            mp.act = () => Go(g, pick);
            Add("Thử minigame", () => g.ui.minigame = new MinigameMenu(g, () => g.ui.minigame = null));
        }

        public override void Draw(Ui u, float dt) // 11 dòng: kéo lên cao cho vừa màn 360
        {
            Nav();
            u.c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170));
            DrawList(u, Ui.SW / 2 - 150, Scroll(68, dt), 300);
        }

        public static void Close(Game g, string s) { g.SkipGap(); g.ui.minigame = null; g.ui.Toast("(test) " + s); Sfx.Play("coin"); }

        public static void All(Game g) { g.money += 10000000; MaxLevel(); Bike(g); Stuff(); Friends5(g); Heal(g); }

        static void MaxLevel() { Level.lv = Level.MAX; Level.xp = 0; Maps.AllOpen = true; }

        static void Bike(Game g)
        {
            for (int i = 0; i < Upgrades.lv.Length; i++) Upgrades.lv[i] = Upgrades.Defs[i].price.Length;
            foreach (var p in Race.Paints) if (p.id != "") Race.Own(p.id);
            g.P.Reskin();
        }

        static void Stuff()
        {
            for (int s = 0; s < 3; s++) foreach (var k in Town.Skins) Town.skins.Add(s + ":" + k.id);
            foreach (var f in Town.Furn) if (!f.id.StartsWith("meo-")) Town.furn.Add(f.id); // mèo phải tự đi tìm (Cats.cs)
            Kitchen.boxLv = 2;
            Season.AddTickets(99 - Season.Tickets);
        }

        static void Friends5(Game g) { foreach (var f in Friends.All) { Life.Set("fr:" + f.key, 1); g.story.rel[f.key] = 100; } Food.Init(g.world); }

        static void Heal(Game g) { Needs.full = 100; Needs.hp = 100; Needs.stomach = 0; Needs.cold = 0; g.P.fuel = 100; }

        static void NextFest(Game g)
        {
            if (RealTime.On) // giờ thật: cộng ngày giả tới lễ kế; đang trong lễ thì qua ngày kế
            {
                RealTime.offsetH += 24 * Mathf.Max(1, RealTime.NextFest().left); g.day = RealTime.Day; g.SkipGap();
                g.ui.minigame = null; g.SwitchMap(Maps.cur, 0); g.mapTitleT = 0; g.ui.Toast("(test) " + RealTime.Now.ToString("dd/MM") + ": " + Season.Countdown(g.day));
                return;
            }
            var (f, n) = Season.Next(g.day + 1);
            int to = g.day + 1 + n;
            to -= Season.DayIn0(to);
            g.day = Mathf.Max(g.day + 1, to);
            Rent.Due = Mathf.Max(Rent.Due, g.day + 7);
            g.weather.Plan(g.day); Trends.Plan(g.day); Missions.Plan(g.day); Kitchen.Plan(g.day);
            g.ui.minigame = null;
            g.SwitchMap(Maps.cur, 0); g.mapTitleT = 0;
            g.ui.Toast("(test) Ngày " + g.day + ": " + f.name);
        }

        static void ToRace(Game g)
        {
            g.ui.minigame = null;
            if (Race.course == null) { g.ui.Toast("(test) Map này không có đường đua"); return; }
            g.orders.active.Clear();
            g.P.ParkMount();
            var p = Race.Stand;
            g.P.x = p.x - 20; g.P.y = p.y + 4; g.P.sp = g.P.vx = g.P.vy = 0;
            g.SnapCamera();
        }

        static void Go(Game g, int i)
        {
            g.ui.minigame = null;
            g.orders.active.Clear();
            MaxLevel();
            g.SwitchMap(i, 1);
        }
    }
    // Menu thử cho đồ mới của bản 2.1
    public class TestMenu21 : MenuScreen
    {
        static int si, ki;
        public TestMenu21(Game g)
        {
            title = "TEST · đồ mới bản 2.1"; sub = "Enter: chọn · Esc: quay lại";
            onBack = () => g.ui.minigame = new TestMenu(g);
            Add("Mở Chợ Đồ Cũ", () => MarketScreen.Open(g), "Trong máy: biểu tượng Chợ đồ cũ");
            Add("Hàng đang chở: tới liền", () => { foreach (var f in Market.Queue()) Life.Set("mkq:" + f.id, RealTime.Min - 1); Market.Step(g); TestMenu.Close(g, "Có " + Market.Boxes().Count + " kiện trước cửa phòng"); });
            Add("Chợ đổi lứa hàng khác", () => { Life.Set("mkd", -1); Market.Plan(g); MarketScreen.Open(g); });
            Add("Gửi tới nguyên bộ kế tiếp", () =>
            {
                var s = Market.Sets[si++ % Market.Sets.Length]; foreach (var f in Market.OfSet(s.id)) if (!Town.Has(f.id)) Life.Set("mkq:" + f.id, RealTime.Min - 1);
                Market.Step(g); TestMenu.Close(g, "Bộ " + s.name + " để trước cửa phòng, vô khui");
            }, "Bấm nhiều lần để đi hết 15 bộ");
            Add("Kỷ vật kế tiếp gửi tới", () => { var k = Market.Keeps[ki++ % Market.Keeps.Length]; Life.Set("kv:" + k.id, 1); Life.Set("mkq:" + k.id, RealTime.Min - 1); Market.Step(g); TestMenu.Close(g, k.who + " gửi tặng, vô phòng khui"); });
            Add("Thuê thêm một phòng (miễn phí)", () => { if (Market.Rooms < 3) Life.Set("rooms", Market.Rooms + 1); g.home?.Refresh(); TestMenu.Close(g, "Có " + (Market.Rooms + 1) + " phòng"); });
            Add("Có hết 90 món + 32 kỷ vật", () => { foreach (var f in Town.All) if (f.set != null && Town.furn.Add(f.id)) Room.AutoPlace(f.id); foreach (var s in Market.Sets) Life.Set("mkset:" + s.id, 1); foreach (var k in Market.Keeps) Life.Set("kv:" + k.id, 1); g.home?.Refresh(); TestMenu.Close(g, "Bày kín phòng, dư thì trong thùng: " + Room.Crate().Count); }, "Mở đủ 4 phòng trước thì bày được nhiều hơn");
            Add("Một con mèo bỏ đi", () =>
            {
                var c = Array.Find(Cats.All, Cats.Home); if (c == null) { TestMenu.Close(g, "Chưa nuôi con nào"); return; }
                g.ui.minigame = null; CatStray.Leave(g, new System.Collections.Generic.List<CatDef> { c }, g.day, Maps.cur); Cats.Respawn(g); g.home?.Refresh();
                g.ui.Toast("(test) " + c.name + " bỏ đi rồi, ra phố tìm (điện thoại, Hôm nay)");
            }, "Đúng như lúc bỏ đói hai ngày phố");
        }
        /// <summary>nhảy qua đúng một ngày phố</summary>
        public static void NextDay(Game g) { RealTime.offsetH += RealTime.MinutesUntil(28) / 60.0 + .02; g.SkipGap(); }
    }
    // Menu thử cho đợt hai của bản 2.1: đồ xài được, nhạc cụ, tranh, hồ cá, mèo hàng xóm, ô ăn quan
    public class TestMenu22 : MenuScreen
    {
        static int ni, ai, vi, ci, oi;
        /// <summary>Shot "test22": chạy thử từng dòng</summary>
        public static void RunAll(Game g)
        {
            for (int i = 0, n = new TestMenu22(g).items.Count; i < n; i++)
            {
                var m = new TestMenu22(g); g.ui.modal = null; g.ui.minigame = m; string l = m.items[i].label; m.items[i].act(); for (int k = 0; k < 3; k++) { g.home?.Update(.05f); g.ui.minigame?.Draw(g.ui, .02f); }
                Debug.Log("TEST dat menu 2.1b: " + l + " -> " + (g.ui.minigame?.GetType().Name ?? "-") + ", phòng " + (g.home != null) + ", tranh " + Gallery.HungN + ", cá " + Tank.Count("kv-hoca") + ", mèo ghé " + (CatGuest.SeatKey ?? "-") + ", bài " + Songs.Known);
            }
        }
        public TestMenu22(Game g)
        {
            title = "TEST · đồ xài được, bản 2.1"; sub = "Enter: chọn · Esc: quay lại"; onBack = () => g.ui.minigame = new TestMenu(g);
            Add("Có hết đồ + bốn phòng, về phòng", () => { Life.Set("rooms", 3); foreach (var f in Town.All) if (f.set != null && Gallery.IndexOf(f.id) < 0 && Town.furn.Add(f.id)) Room.AutoPlace(f.id); foreach (var s in Market.Sets) Life.Set("mkset:" + s.id, 1); foreach (var k in Market.Keeps) Life.Set("kv:" + k.id, 1); Inside(g); TestMenu.Close(g, "Bấm vô món nào là xài món đó. Món dư nằm trong thùng đồ (Kê đồ)"); });
            Add("Nhạc cụ kế tiếp", () => { string id = NhacScreen.Ids[ni++ % NhacScreen.Ids.Length]; Own(g, id); NhacScreen.Open(g, id); }, "8 món, bấm nhiều lần");
            Add("Thuộc hết 14 bài", () => { foreach (var s in Songs.All) Life.Set("sg:" + s.id, 2); TestMenu.Close(g, "Thuộc hết 14 bài, chọn làm chuông được"); });
            Add("Máy game kế tiếp", () => { string id = ArcadeScreen.Ids[ai++ % ArcadeScreen.Ids.Length]; Own(g, id); ArcadeScreen.Open(g, id); }, "Thùng game, ghế đua, TV, bóng rổ, bida");
            Add("Giá vẽ, bảng phấn, vườn đá kế tiếp", () => { string id = PaintScreen.Ids[vi++ % PaintScreen.Ids.Length]; Own(g, id); PaintScreen.Open(g, id); });
            Add("Có sẵn 3 bức tranh, Dì Nga đang chờ", () => { for (int i = 0; i < 3; i++) Sketch(i, i * 3 + 1, new[] { 24, 16, 28 }[i]); Own(g, "ve-gia"); for (int i = 0; i < 2; i++) if (!Gallery.Hung(i)) Gallery.Hang(g, i); Life.Set("gs:nga", 2); Guests.Test(g, "nga"); TestMenu.Close(g, "Bấm vô Dì Nga: khen tranh, tặng tranh"); });
            Add("Hồ đầy cá lớn", () => { Fill(g); TankScreen.Open(g, "kv-hoca"); });
            Add("Hồ có cá con", () => { Fill(g); if (Tank.Count("kv-hoca") >= Tank.Cap("kv-hoca")) Tank.Take(g, "kv-hoca", 0); var b = Tank.Breed(g, "kv-hoca", 0); if (b == null) TestMenu.Close(g, "Bữa nay đẻ rồi, sang ngày phố kế"); else TankScreen.Open(g, "kv-hoca"); });
            Add("Mèo hàng xóm kế tiếp tới liền", () =>
            {
                Inside(g); var c = CatGuest.All[ci++ % CatGuest.All.Length]; string need = c.id == "them" ? "be-ca" : c.set != null ? CatGuest.Fav(c, 0).Count > 0 ? null : Market.OfSet(c.set)[0].id : null; if (need != null) Own(g, need); if (c.id == "giam-khao") for (int i = 0; i < 3; i++) { Sketch(i, i * 3 + 1, 24); if (!Gallery.Hung(i)) Gallery.Hang(g, i); }
                g.home.Refresh(); g.home.Update(.01f); bool ok = CatGuest.TestCome(g, c.id, false, g.home.TestFree); TestMenu.Close(g, ok ? c.name + " đang bước vô cửa" : c.name + " chưa có chỗ nằm, dọn bớt đồ rồi thử lại");
            }, "20 con, bấm nhiều lần");
            Add("Sổ mèo ghé: thân hết 20 con", () => { foreach (var c in CatGuest.All) { Life.Set("mg:" + c.id, 12); Life.Set("mgn:" + c.id, 6); Life.Set("mgd:" + c.id, g.day); Life.Set("mgs:" + c.id, 1); } CatBook.Open(g, null); });
            Add("Ô ăn quan với người kế tiếp", () => { Inside(g); Guest t; do t = Guests.All[oi++ % Guests.All.Length]; while (!OQuanScreen.Can(t.key)); OQuanScreen.Open(g, t); });
            Add("Ô ăn quan với mèo", () => { Own(g, "kv-husoi"); OQuanScreen.OpenCat(g); });
            Add("Đài: nghe lá thư kế tiếp", () => { if (!Dai.Night(g)) RealTime.offsetH += RealTime.MinutesUntil(20) / 60.0 + .02; Life.Del("dk_d"); Own(g, "kv-dai"); RadioScreen.Open(g); }, "Bấm nhiều lần, giờ phố nhảy tới tối");
            Add("Đài: người quen ngoài đường gửi thư", () => { foreach (var (h, k) in new[] { ("vi_roi", 1), ("qua_duong", 1), ("anh_cuoi", 1), ("bong_bong", 2), ("meo_duong", 1), ("ong_nuoc", 2), ("den_mac", 1), ("cau_hon", 1), ("ao_trang", 1) }) Life.Set("hapc:" + h + "." + k, Mathf.Max(1, g.day - 1)); if (Life.N("cat_found") == 0) Life.Set("cat_found", 1); TestMenu.Close(g, "Xong, giờ bấm dòng trên để nghe"); });
            Add("Loa phường đọc câu kế tiếp", () => { Inside(g); int d = Life.N("lp_d"); if (g.Hour < 17 || g.Hour >= 19) RealTime.offsetH += RealTime.MinutesUntil(17.2f) / 60.0 + .02; Life.Set("lp_d", -1); if (g.day < 2) g.day = 2; Dai.Tick(g); });
            Add("Hộp vòng cổ mèo", () => { if (Cats.Adopted == 0) foreach (var id in new[] { "muop", "mun", "dai-ca" }) { Town.furn.Add("meo-" + id); Life.Mark("catate:" + id); } Own(g, "kv-vongco"); CollarScreen.Open(g); });
            Add("Đăng hình phòng lên Góc Phố", () => { Inside(g); Life.Del("cm_d"); g.home.Snap(); }, "Bỏ giới hạn mỗi ngày một tấm");
            Add("Bé Na, Tít vẽ ké lên bảng phấn", () => { Own(g, "truong-bang"); foreach (var k in new[] { "bena", "tit" }) { if (Life.N("gs:" + k) < 2) Life.Set("gs:" + k, 2); Doodle.Visit(k); } Life.Del("vk_say:tit"); Guests.Test(g, "bena"); TestMenu.Close(g, "Bấm vô Bé Na nói chuyện, bấm cái bảng để coi"); });
            Add("Tối liền (22 giờ phố)", () => { RealTime.offsetH += RealTime.MinutesUntil(22) / 60.0 + .02; Inside(g); TestMenu.Close(g, "Coi đèn trong phòng"); });
        }
        static void Inside(Game g) { g.ui.minigame = null; g.orders.active.Clear(); if (Maps.cur != Maps.homeMap) g.SwitchMap(Maps.homeMap, 0); if (g.home == null) g.EnterHome(); g.home.Refresh(); }
        static void Own(Game g, string id) { if (Town.furn.Add(id)) Room.AutoPlace(id); Inside(g); if (Room.Stored(id) || Room.Of(id) != Room.cur) Room.TakeOut(id); g.home.Refresh(); }
        static void Sketch(int slot, int k, int bg)
        {
            var im = Art.Img("props/phac21"); var px = Gallery.all[slot].px; if (!Gallery.all[slot].Empty) return;
            for (int y = 0; y < 16; y++) for (int x = 0; x < 24; x++) px[y * 24 + x] = (byte)(im.px[y * im.w + k % (im.w / 24) * 24 + x].a > 0 ? 4 : y > 10 ? 13 : bg); Gallery.all[slot].frame = slot % 4;
        }
        static void Fill(Game g) { Own(g, "kv-hoca"); foreach (var f in new[] { "ca-tre", "chep-vang", "ca-tra", "ca-loc", "tom-cang", "chep-vang", "ca-ro" }) { if (Tank.Count("kv-hoca") >= 7) break; int b = Bag.Find(f); Bag.n[b]++; if (Tank.Put(g, "kv-hoca", f) != null) Bag.n[b]--; } for (int i = 0; i < 8; i++) if (Life.N("hc:kv-hoca:" + i) > 0) Life.Set("hca:kv-hoca:" + i, 13); Life.Set("hcf:kv-hoca", g.day); g.home?.Refresh(); }

        public override void Draw(Ui u, float dt) { Nav(); u.c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170)); DrawList(u, Ui.SW / 2 - 150, Scroll(68, dt), 300); }
    }

    // Menu thử cho đợt bốn của bản 2.1: sân thượng, ngắm sao, cúp điện
    public class TestMenu23 : MenuScreen
    {
        static int fi, si, ni;
        /// <summary>Shot "test23": chạy thử từng dòng</summary>
        public static void RunAll(Game g)
        {
            for (int i = 0, n = new TestMenu23(g).items.Count; i < n; i++)
            {
                var m = new TestMenu23(g); g.ui.modal = null; g.ui.minigame = m; string l = m.items[i].label; m.items[i].act(); for (int k = 0; k < 3; k++) { if (g.ui.minigame == null && g.ui.modal == null) g.home?.Update(.05f); g.home?.Draw(g.ui); g.ui.minigame?.Draw(g.ui, .02f); }
                Debug.Log("TEST dat menu 2.1d: " + l + " -> " + (g.ui.minigame?.GetType().Name ?? "-") + ", sân thượng " + (g.home?.Top != null) + ", giờ " + g.Hour.ToString("0.0") + ", chín " + Roof.RipeN + "/" + Roof.Pots + ", người " + (g.home?.Top?.TestFolk ?? -1) + ", sao " + Sky.Count + ", cúp điện " + CupDien.On);
            }
        }
        public TestMenu23(Game g)
        {
            title = "TEST · sân thượng, sao, cúp điện, anh Chín"; sub = "Enter: chọn · Esc: quay lại"; onBack = () => g.ui.minigame = new TestMenu(g);
            Add("Anh Chín Chắn đứng lề đường", () => { if (ChinChan.Window(g) != 0 || g.Hour < 7 || g.Hour > 23) Go(9); g.ui.minigame = null; g.LeaveHome(); if (g.day < 2) g.day = 2; Life.Del("d:hap:" + ChinChan.ID); Happenings.Spawn(g, Happenings.Of(ChinChan.ID), new Vector2(g.P.x + 46, g.P.y - 14)); TestMenu.Close(g, "Lại gần rồi bấm E"); }, "Bình thường mỗi ngày phố gặp nhiều nhất một lần");
            Add("Anh Chín live buổi trưa", () => Live(g, 12)); Add("Anh Chín live buổi tối", () => Live(g, 20), "Mỗi buổi 6 câu, buổi sau câu khác");
            Add("Nghe hết câu của anh Chín, mở app Góc Phố", () => { if (ChinChan.Window(g) != 0) Go(15); foreach (var c in ChinChan.All) if (Life.N("ch:" + c.key) == 0) { Life.Set("ch:" + c.key, 1); Life.Set("chd:" + c.key, Mathf.Max(1, g.day)); } LiveScreen.Open(g); });
            Add("Lên sân thượng", () => Up(g), "Bình thường: từ ngày phố thứ hai, trong phòng bấm H");
            Add("Tám chậu cây lớn dở dang", () => { Pots(); for (int i = 0; i < Roof.POTS; i++) { var c = Roof.All[(fi + i) % Roof.All.Length]; Life.Set("vc" + i, c.row + 1); Life.Set("vg" + i, c.min * (i + 1)); Life.Set("vu" + i, RealTime.Min); Life.Set("vw" + i, i % 2 == 0 ? RealTime.Min + 200 : 0); } fi += Roof.POTS; Up(g); }, "Bấm nữa thì đổi cây khác");
            Add("Cây chín hết liền", () => { Pots(); for (int i = 0; i < Roof.POTS; i++) { if (Roof.At(i) == null) Life.Set("vc" + i, Roof.All[(fi + i) % Roof.All.Length].row + 1); Life.Set("vg" + i, 99999); Life.Set("vu" + i, RealTime.Min); } Up(g); });
            Add("Mở hết hạt giống, chậu trống trơn", () => { Pots(); for (int i = 0; i < Roof.POTS; i++) Life.Del("vc" + i); Up(g); SeedScreen.Open(g); });
            Add("Bà con khác lên hóng mát", () => { Up(g); g.home.Top.TestCrowd(true); }, "Ai lên là tùy giờ phố");
            Add("Người kế tiếp đang bước lên", () => { Up(g); g.home.Top.TestCome(Roof.Folk[ni++ % Roof.Folk.Length].key); }, "17 người, bấm nhiều lần");
            Add("Đồ phơi khô liền", () => { Life.Set("gd", 1); Life.Set("gd_k", 1 + Life.N("gd_n") % 3); Life.Set("gd_at", RealTime.Min - 60); Up(g); });
            Add("Mưa / tạnh mưa", () => { bool on = !g.weather.Raining; g.weather.planned = on; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = on ? 29 : 0; g.weather.rain = on ? .8f : 0; Up(g); });
            Add("Chiều (5 giờ rưỡi)", () => { Go(17.5f); Up(g); });
            Add("Tối, nằm ngắm sao", () => { Dry(g); if (!Sky.Night(g.Hour % 24)) Go(20.5f); Up(g); SkyScreen.Open(g); });
            Add("Sao sa liền", () => { Dry(g); if (!Sky.Night(g.Hour % 24)) Go(20.5f); Up(g); Life.Del("sao:sa"); SkyScreen.Open(g); ((SkyScreen)g.ui.minigame).TestMeteor(); });
            Add("Nhận ra chòm kế tiếp", () => { Dry(g); if (!Sky.Night(g.Hour % 24)) Go(20.5f); Up(g); var s = Sky.All[si++ % Sky.All.Length]; Life.Del("sao:" + s.id); SkyScreen.Open(g); ((SkyScreen)g.ui.minigame).TestLines(s.id); }, "16 chòm, coi nối hình và nghe kể");
            Add("Nhớ hết 16 chòm, mở Sổ sao", () => { Dry(g); if (!Sky.Night(g.Hour % 24)) Go(20.5f); foreach (var s in Sky.All) if (!s.Found) Life.Set("sao:" + s.id, Mathf.Max(1, g.day)); Up(g); SkyScreen.Open(g); ((SkyScreen)g.ui.minigame).TestBook(); });
            Add("Cúp điện liền", () => { Dry(g); if (g.Hour < 19 || g.Hour > 21.7f) Go(19.5f); Up(g, false); Life.Del("cd_on"); CupDien.Start(g); TestMenu.Close(g, "Coi trong phòng rồi bấm H lên sân thượng"); }, "Kéo dài 12 tới 16 phút thật");
            Add("Có điện lại liền", () => { Life.Set("cd_end", RealTime.Min); TestMenu.Close(g, "Có điện"); });
        }
        /// <summary>Shot "dump-21": một ván có đủ thứ của 2.1, để thử tắt máy rồi mở lại</summary>
        public static void Everything(Game g)
        {
            void Do(MenuScreen m, params string[] heads) { foreach (var h in heads) { g.ui.modal = null; g.ui.minigame = m; var it = m.items.Find(z => z.label.StartsWith(h)); if (it == null) { Debug.Log("TEST HONG khong co dong " + h); continue; } it.act(); g.ui.modal = null; g.ui.minigame = null; } }
            foreach (var c in Cats.All) if (c.id != "boss") { Town.furn.Add("meo-" + c.id); Life.Mark("catate:" + c.id); }
            Do(new TestMenu22(g), "Có hết đồ", "Thuộc hết 14 bài", "Có sẵn 3 bức tranh", "Hồ đầy cá lớn", "Sổ mèo ghé"); Do(new TestMenu23(g), "Nghe hết câu", "Nhớ hết 16 chòm", "Tám chậu cây"); if (g.home?.Top != null) g.home.LeaveRoof();
            g.money = 4321000; Life.Set("vc:mun", 3); Life.Set("cm_n", 9); Life.Set("cm_f", 187); Life.Set("oq_w", 5); foreach (var l in Dai.All) Life.Set("dk:" + l.id, 1); Guests.TestAll(2); PhoneUI.Say("Dì Nga", "Tin nhắn thử còn lưu"); g.ui.minigame = null; g.ui.modal = null;
        }
        static void Dry(Game g) { g.weather.planned = false; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = 0; g.weather.rain = 0; }
        static void Live(Game g, float h) { Go(h); if (g.day < 2) g.day = 2; Life.Del("lv_s"); LiveScreen.Open(g); }
        static void Pots() { Life.Set("vp", Roof.POTS - Roof.FREE); if (Life.N("vh_n") < 18) Life.Set("vh_n", 18); }
        static void Go(float h) => RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02;
        static void Up(Game g, bool top = true) { g.ui.minigame = null; g.orders.active.Clear(); Life.Set("st", 1); if (Maps.cur != Maps.homeMap) g.SwitchMap(Maps.homeMap, 0); if (g.home == null) g.EnterHome(); if (g.home.Top != null) g.home.LeaveRoof(); g.home.Go(0); g.home.Refresh(); if (top) g.home.GoRoof(); g.ui.modal = null; }
        public override void Draw(Ui u, float dt) { Nav(); u.c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170)); DrawList(u, Ui.SW / 2 - 150, Scroll(68, dt), 300); }
    }

    // Menu thử cho bản 2.1.1: vô thẳng nhà hàng xóm, nằm giường
    public class TestMenu25 : MenuScreen
    {
        static readonly string[] Nha = { "ba_tu", "be_na", "lan_nguoi_yeu", "chu_nam_ga", "chi_mai_chung_cu", "tu_rau" }, Xong = { "kq_ba_tu_3", "kq_be_na_3", "kq_lan_1", "kq_lan_3", "kq_chu_nam_3", "kq_chi_mai_3" };
        /// <summary>Shot "test25": chạy thử từng dòng</summary>
        public static void RunAll(Game g)
        {
            for (int i = 0, n = new TestMenu25(g).items.Count; i < n; i++)
            {
                var m = new TestMenu25(g); g.ui.modal = null; g.ui.minigame = m; string l = m.items[i].label; m.items[i].act(); for (int k = 0; k < 3; k++) { g.home?.Draw(g.ui); g.ui.minigame?.Draw(g.ui, .02f); }
                Debug.Log("TEST dat menu 2.1.1: " + l + " -> " + (g.ui.minigame is NhaScene s ? "nhà " + s.House : g.ui.minigame?.GetType().Name ?? "-") + ", phòng " + (g.home != null) + ", giờ " + g.Hour.ToString("0.0") + ", nằm " + (g.home?.Lying ?? false) + ", buồn ngủ " + Needs.Sleepy);
            }
        }
        public TestMenu25(Game g)
        {
            title = "TEST · sang nhà hàng xóm, nằm giường"; sub = "Enter: chọn · Esc: quay lại"; onBack = () => g.ui.minigame = new TestMenu(g);
            foreach (var k in Nha) { string key = k; if (NhaScene.Has(key)) Add("Vô " + Loi.Of(key).title, () => Vo(g, key), key == "tu_rau" ? "Bình thường: ra Bãi Sông Lau, trưa ngồi thềm hoặc mưa" : "Bình thường: gõ cửa, từ 2 tim"); }
            Add("Năm nhà: xong chuyện / chưa xong", () => { bool co = g.story.done.Contains(Xong[0]); foreach (var e in Xong) if (co) g.story.done.Remove(e); else g.story.done.Add(e); TestMenu.Close(g, co ? "Trở lại lúc chưa làm nhiệm vụ" : "Xong hết chuyện riêng, vô nhà coi có gì khác"); }, "Trong nhà đổi theo chuyện của từng người");
            Add("Tặng tranh cho cả sáu nhà", () => { foreach (var k in Nha) Tranh(Loi.Of(k).gift); TestMenu.Close(g, "Vô nhà nào cũng thấy tranh treo trên tường"); });
            Add("Sang buổi kế (sáng, trưa, chiều, tối)", () => { float h = g.Hour % 24; Toi(h < 8 ? 8.1f : h < 12 ? 12.2f : h < 16 ? 16.1f : h < 20 ? 20.1f : 8.1f); TestMenu.Close(g, "Giờ phố: " + g.Hhmm()); }, "Chủ nhà mỗi buổi ở một chỗ");
            Add("Mưa / tạnh mưa", () => { bool on = !g.weather.Raining; g.weather.planned = on; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = on ? 29 : 0; g.weather.rain = on ? .8f : 0; TestMenu.Close(g, on ? "Mưa rồi" : "Tạnh rồi"); });
            Add("Một giờ sáng, đang buồn ngủ, đứng trong phòng", () => { Phong(g); Toi(1.1f); Life.Del("du_giac"); Life.Del("d:rtsleep"); TestMenu.Close(g, "Bấm vô giường là nằm được"); });
            Add("Đang nằm: qua 3 tiếng phố", () => { RealTime.offsetH += 3 * RealTime.RealMinPerGameHour / 60; TestMenu.Close(g, "Bấm hai lần là đủ 6 tiếng"); });
        }
        static void Toi(float h) => RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02;
        static void Phong(Game g) { g.ui.minigame = null; g.orders.active.Clear(); if (Maps.cur != Maps.homeMap) g.SwitchMap(Maps.homeMap, 0); if (g.home == null) g.EnterHome(); g.ui.modal = null; }
        static void Vo(Game g, string key) { g.ui.minigame = null; g.orders.active.Clear(); if (Life.N("fr:" + key) == 0) Life.Set("fr:" + key, 1); if (!g.story.rel.ContainsKey(key) || g.story.rel[key] < 60) g.story.rel[key] = 60; NhaScene.Open(g, key); }
        static void Tranh(string who)
        {
            if (who == null || Gallery.given.Exists(z => z.who == who)) return; var p = new Gallery.Pic(); if (p.px == null || p.px.Length == 0) return;
            for (int i = 0; i < p.px.Length; i++) p.px[i] = (byte)(i / 24 < 5 ? 5 : i / 24 < 10 ? 3 : 4); Gallery.given.Add(new Gallery.Gift { who = who, day = 1, pic = p });
        }
        public override void Draw(Ui u, float dt) { Nav(); u.c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170)); DrawList(u, Ui.SW / 2 - 150, Scroll(68, dt), 300); }
    }

    // Menu thử cho đồ mới của bản 2.0: khỏi phải chờ giờ thật
    public class TestMenu20 : MenuScreen
    {
        static int gi;
        /// <summary>Shot "test20": chạy thử từng dòng</summary>
        public static void RunAll(Game g)
        {
            for (int i = 0; i < 9; i++)
            {
                var m = new TestMenu20(g); g.ui.modal = null; g.ui.minigame = m;
                string l = m.items[i].label; m.items[i].act();
                Debug.Log("TEST dat menu 2.0: " + l + " -> " + (g.ui.minigame?.GetType().Name ?? "-") + ", phòng " + (g.home != null) + ", khách " + (Guests.Now?.name ?? "-") + ", xóm " + Xom.DoneCount + ", sổ " + Quen.Count);
            }
        }
        public TestMenu20(Game g)
        {
            title = "TEST · đồ mới bản 2.0"; sub = "Enter: chọn · Esc: quay lại";
            onBack = () => g.ui.minigame = new TestMenu(g);
            Add("Khách kế tiếp ngồi chờ trong phòng", () => Seat(g, false), "Bấm nhiều lần để gặp đủ 19 người");
            Add("Khách kế tiếp, ghé lần thứ ba", () => Seat(g, true), "Nói chuyện xong thì được tặng quà");
            Add("Tắt game 6 tiếng rồi mở lại", () => Away(g, 6), "Coi bảng \"lúc bạn vắng\"");
            Add("Tắt game 2 ngày rồi mở lại", () => Away(g, 48));
            Add("App sống ngầm 9 tiếng rồi mở lại", () => { g.ui.minigame = null; g.TestResume(9); }, "Điện thoại: không về phòng, đơn đang chở còn nguyên");
            Add("Góp xóm: xong món kế ở map này", () =>
            {
                if (Maps.cur >= Xom.MAPS) { TestMenu.Close(g, "Map này không có góp xóm, qua Bến Mới hay Hội Phố"); return; }
                foreach (var p in Xom.All) if (Xom.State(Maps.cur, p) != 2) { Xom.Test(g, Maps.cur, p.id, 2); TestMenu.Close(g, "Xong " + p.name + ", ra công viên coi"); return; }
                TestMenu.Close(g, "Công viên này đủ 5 món rồi");
            });
            Add("Góp xóm: xong hết 25 món", () => { for (int m = 0; m < Xom.MAPS; m++) Xom.Test(g, m, "*", 2); TestMenu.Close(g, "Đủ 5 công viên"); });
            Add("Sổ làm quen: xong thêm 4 việc", () => { foreach (var it in Quen.Next(4)) Life.Set("qn:" + it.id, 1); Quen.TestTick(g); TestMenu.Close(g, "Sổ làm quen " + Quen.Count + "/" + Quen.All.Length); });
            Add("Pháo bông 31/12", () => { g.ui.minigame = null; if (g.home == null) g.EnterHome(); FestScene.Play(g, FestScene.SOLAR); });
        }

        static void Seat(Game g, bool third)
        {
            g.ui.minigame = null; g.orders.active.Clear();
            if (Maps.cur != Maps.homeMap) g.SwitchMap(Maps.homeMap, 0);
            if (g.home == null) g.EnterHome();
            var t = Guests.All[gi++ % Guests.All.Length];
            if (third) Life.Set("gs:" + t.key, 2);
            Guests.Test(g, t.key);
            TestMenu.Close(g, t.name + " ngồi trong phòng");
        }

        static void Away(Game g, float h)
        {
            g.ui.minigame = null; g.orders.active.Clear();
            string a = JsonUtility.ToJson(Save.Make(g));
            RealTime.offsetH += h; RealTime.botAway = h;
            g.StartContinue(JsonUtility.FromJson<SaveData>(a));
            RealTime.botAway = -1;
        }
    }
}
