#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Chế độ chụp ảnh để duyệt giao diện: ShipperSaiGon.exe -shot <cảnh> <file.png>
// Dựng sẵn một cảnh, đợi vài frame, chụp màn hình rồi thoát. Không ghi đè bản lưu thật.
// Cảnh: hud, home, home-night, eat, med, bag, gas, summary, bridge, cross, rent, walk, ride, clothes ...
using System;
using UnityEngine;

namespace Shipper
{
    public static class Shot
    {
        public static bool On { get; private set; }
        static readonly System.Collections.Generic.HashSet<string> cuts = new System.Collections.Generic.HashSet<string>();
        /// <summary>câu bị cắt bớt vì quá dài: ghi ra log một lần để sửa (chỉ lúc chụp, lúc tự thử)</summary>
        public static void Cut(string s) { if (On && cuts.Add(s)) Debug.Log("CAT CHU: " + s); }
        /// <summary>-tro x,y: rê chuột (hay ngón tay vừa chạm) để yên ở đó mà không bấm, chụp coi món dưới con trỏ hiện ra sao</summary>
        public static Vector2Int? Tro { get { if (!troRead) { troRead = true; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tro"); if (i >= 0 && i + 1 < a.Length) { var p = a[i + 1].Split(','); tro = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); } } return tro; } }
        static Vector2Int? tro; static bool troRead;
        /// <summary>phím giả đang được giữ (chụp nhiều cảnh minigame một lần: ShotMg.cs); null thì đọc bàn phím thật</summary>
        public static System.Collections.Generic.HashSet<K> Gia;
        static string scene, file;
        static int frame;
        static int capAt = -1;
        static int CapAt { get { if (capAt < 0) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-shotframe"); capAt = i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int f) ? f : 40; } return capAt; } } // -shotframe 200: chụp muộn hơn (minigame đang chạy)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-shot");
            On = i >= 0 && i + 2 < a.Length;
            if (Array.IndexOf(a, "-film") >= 0 || Array.IndexOf(a, "-bot") >= 0) { On = true; return; } // quay phim: Film.cs, máy tự chơi: Bot.cs
            if (!On) return;
            AudioListener.volume = 0; // chụp thử, tự kiểm tra thì im lặng
            Application.runInBackground = true; // mở hai cửa sổ thử một lúc, hoặc đang chụp mà bấm qua cửa sổ khác thì vẫn chạy tiếp, không đứng im tới hết giờ
            scene = a[i + 1];
            file = a[i + 2];
            frame = 0;
        }

        // tự kiểm tra số lượng: túi chồng 99, mua / bán / nấu nhiều, cho từng con mèo ăn. Kết quả ở log, dòng "TEST"
        static void SelfTest(Game g)
        {
            void Ok(string n, bool b) => Debug.Log("TEST " + (b ? "dat " : "HONG ") + n);
            At(g, 10f); Bag.Reset(); Kitchen.dishes.Clear(); g.money = 10000000; Bag.slots = 3;
            int h = Bag.Find("hat-meo"), m = Bag.Find("migoi"), d = Bag.Find("dau-an"), v = Bag.Find("lotto"), t = Bag.Find("thit-heo");
            Ok("mua 99 vao 1 o", Bag.Buy(g, h, 99) == null && Bag.Used == 1 && g.money == 10000000 - 99 * 5000);
            Ok("cai thu 100 qua o 2", Bag.Buy(g, h) == null && Bag.n[h] == 100 && Bag.Used == 2);
            Ok("mon khac vao o 3", Bag.Buy(g, m, 5) == null && Bag.Used == 3);
            Ok("het o thi chi lap day chong", Bag.RoomFor(h) == 98 && Bag.RoomFor(m) == 94 && Bag.RoomFor(t) == 0);
            int cash = g.money; Ok("qua cho thi bao loi, khong tru tien", Bag.Buy(g, h, 99) != null && Bag.n[h] == 100 && g.money == cash);
            Ok("lap day dung 98", Bag.Buy(g, h, 98) == null && Bag.n[h] == 198 && Bag.Used == 3 && Bag.RoomFor(h) == 0);
            cash = g.money; Ok("ban 150", Bag.SellAt(g, h, 4000, 150) == null && Bag.n[h] == 48 && g.money == cash + 600000 && Bag.Used == 2);
            Bag.slots = 13; Ok("gia vi 1 chai = 5 lan", Bag.Buy(g, d, 3) == null && Bag.n[d] == 15);
            Ok("ve so giu gioi han 5", Bag.MaxBuy(g, v, 10000) == 5 && Bag.Buy(g, v, 6) != null);
            Bag.n[t] = 10; Bag.day[t] = g.day - 4; Bag.Put(g, t, 30); Ok("ngay cua chong do tuoi tinh trung binh", Bag.day[t] == g.day - 1);
            g.money = 12000; Ok("toi da theo tien", Bag.MaxBuy(g, h, 5000) == 2);
            Kitchen.Load(); var r = Kitchen.Get("thit-kho"); foreach (var id in r.items) Bag.n[Bag.Find(id)] = 12;
            Kitchen.known.Add(r.id); Ok("so noi nau duoc", Kitchen.PotsOf(r) == 12);
            var cs = new CookScreen(g); Ok("nau 8 noi ra 16 phan, tru 8 moi thu", cs.TestMany(r, 8) == 16 && Bag.n[t] == 4 && Kitchen.dishes.Exists(x => x.rid == r.id && x.n == 16));
            Bag.slots = Bag.Used; Kitchen.dishes[0].n = 90; Ok("cat mon khi tui gan day", Kitchen.DishRoom(g, r.id, Kitchen.dishes[0].q) == 9 && Kitchen.StoreDish(g, r.id, Kitchen.dishes[0].q, 10) != null);
            Bag.slots = 30; foreach (var f in new[] { "meo-muop", "meo-sushi", "meo-boss" }) Town.furn.Add(f);
            g.EnterHome(); int had = Bag.n[h];
            Ok("3 con doi", CatBowl.HungryN == 3);
            Ok("cho 1 con: tru dung 1", RoomCats.Feed(g, "muop", h) && Bag.n[h] == had - 1 && CatBowl.HungryN == 2);
            Ok("con no khong an them", !RoomCats.Feed(g, "muop", h) && Bag.n[h] == had - 1);
            Ok("ca dan het 3 phan", RoomCats.Feed(g, "sushi", h) && RoomCats.Feed(g, "boss", h) && Bag.n[h] == had - 3 && CatBowl.HungryN == 0);
            g.day++; Ok("hom sau doi lai", CatBowl.HungryN == 3);
            foreach (var c in Data.Customers) Ok("khach " + c.name + " co du mat", Art.Has(Data.FaceOf(c.name)) && Data.FaceOf(c.name).EndsWith("-" + c.face) && Art.Has(Data.FaceOf(c.name) + "-sad"));
            Ok("su kien nao cung co khach hop", g.story.TestNobody().Count == 0);
            Ok("khach ten rieng khong gap chuyen cua loai nguoi khac", Data.Who("Lan") == null && Data.Who(Data.Customers[0].name) == "nut");
            Life.Set("catbowl", 7); had = Bag.n[h]; CatBowl.Migrate(); Ok("tra hat trong to ban cu", Bag.n[h] == had + 7 && Life.N("catbowl") == 0);
        }

        // bản 2.0: khách ghé, góp xóm, sổ làm quen, "lát nữa có gì", đếm ngày tới lễ, lưu tin nhắn + thưởng chuyến
        static void SelfTest2(Game g)
        {
            void Ok(string n, bool b, string more = "") => Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more));
            void Click(int i) { var m = g.ui.modal; g.ui.modal = null; m?.cb?.Invoke(i); }
            void Fresh() { Life.Import(null); Town.furn.Clear(); g.ui.modal = null; g.ui.minigame = null; g.money = 100000000; }
            void SkipTo(float h) { RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0; }
            var S = new System.Collections.Generic.HashSet<string>();

            // --- khách ghé phòng ---
            foreach (var t in Guests.All)
            {
                bool items = true; if (t.item != null) foreach (var (id, _) in t.item) items &= Array.Exists(Town.All, f => f.id == id);
                Ok("khach " + t.key + ": du mat, chu, mon do", Art.Has("people/portraits/portrait-" + t.face) && t.chat.Length > 1 && t.note.Length > 0 && !string.IsNullOrEmpty(t.first) && !string.IsNullOrEmpty(t.likes) && items
                    && (t.gift == null || Array.Exists(Town.Furn, f => f.id == t.gift) && !string.IsNullOrEmpty(t.giftText)) && (t.dish == null || Kitchen.Get(t.dish) != null) && S.Add(t.key));
            }
            SkipTo(12);
            Fresh(); Ok("vang 1 tieng: khong ai ghe", Guests.Away(g, 1).Count == 0 && Guests.Now == null);
            bool first = true, many = true, dup = true, leak = true; int none = 0, wait = 0, two = 0;
            for (int i = 0; i < 400; i++)
            {
                Fresh(); Guests.Away(g, 6); first &= Guests.Now != null && Guests.Now.key == "nga" && Guests.Met == 1;
                Fresh(); foreach (var t in Guests.All) Life.Set("gs:" + t.key, 1);
                int v0 = Guests.Visits; var rows = Guests.Away(g, 30); int came = rows.Count + (Guests.Now != null ? 1 : 0);
                many &= came >= 1 && came <= 2; if (came == 2) two++; if (Guests.Now != null) wait++;
                dup &= rows.Count < 2 || rows[0].title != rows[1].title; dup &= Guests.Now == null || !rows.Exists(r => r.title == Guests.Now.name);
                leak &= Guests.Visits - v0 == came;
                Fresh(); foreach (var t in Guests.All) Life.Set("gs:" + t.key, 1);
                var rs = Guests.Away(g, 3); if (rs.Count + (Guests.Now != null ? 1 : 0) == 0) none++;
            }
            Ok("nguoi dau tien luon la Di Nga", first);
            Ok("vang lau toi da 2 nguoi, it nhat 1", many);
            Ok("khong ai ghe hai lan trong mot buoi", dup);
            Ok("so luot ghe dem dung", leak);
            Ok("vang 3 tieng: gan nua so lan khong ai ghe", none > 120 && none < 240, none + "/400");
            Debug.Log("TEST do khach vang 30 tieng: hai nguoi " + two + "/400, co nguoi ngoi cho " + wait + "/400");
            // quà lần thứ ba, không cho lại lần nữa
            foreach (var key in new[] { "sau", "duy", "tit" })
            {
                Fresh(); var t = Array.Find(Guests.All, z => z.key == key); int got = 0;
                for (int n = 1; n <= 5; n++)
                {
                    bool had = Town.Has(t.gift); Guests.Test(g, key); Guests.Talk(g); Click(0); for (int k = 0; k < 6 && g.ui.modal != null; k++) Click(0);
                    if (!had && Town.Has(t.gift)) { got++; Ok("khach " + key + " tang qua dung lan thu ba", n == 3, "lan " + n); }
                }
                Ok("khach " + key + " chi tang mot lan", got == 1, got + "");
            }
            Fresh(); Guests.Test(g, "nga"); g.EnterHome(); g.home.Refresh(); Guests.Talk(g); Click(0); while (g.ui.modal != null) Click(0);
            Ok("noi chuyen xong roi ra khoi phong thi khach ve", Guests.Now != null); g.LeaveHome(); Ok("khach da ve", Guests.Now == null);

            // --- góp xóm ---
            Fresh(); var den = Xom.All[0]; int c0 = Xom.Cost(0, den);
            g.money = 10000; Xom.Give(g, 0, den, 50000); Ok("khong du tien thi khong gop duoc", Xom.Given(0, den) == 0 && g.money == 10000);
            g.money = 5000000; Xom.Give(g, 0, den, 50000); Ok("gop 50k", Xom.Given(0, den) == 50000 && g.money == 4950000);
            Xom.Sync(g, true); Ok("cung ngay thi ba con chua gop them", Xom.Given(0, den) == 50000);
            RealTime.offsetH += 24; Xom.Sync(g, true); int per = Xom.Given(0, den) - 50000; Ok("hom sau ba con gop them chung 4%", per >= c0 * .04f && per < c0 * .06f, per + "");
            RealTime.offsetH += 24 * 30; Xom.Sync(g, true); Ok("vang 30 ngay chi tinh 5 ngay", Xom.Given(0, den) == 50000 + per * 6, Xom.Given(0, den) + "");
            int m0 = g.money, g0 = Xom.Given(0, den); Xom.Give(g, 0, den, 99000000); Ok("gop du thi dung, khong tru lo", g.money == m0 - (c0 - g0) && Xom.State(0, den) == 1);
            m0 = g.money; Xom.Give(g, 0, den, 50000); Ok("dang lam thi khong nhan them tien", g.money == m0);
            Xom.Sync(g, true); Ok("chua het gio thi chua xong", Xom.State(0, den) == 1 && Xom.LeftMin(0, den) > 0);
            RealTime.offsetH += den.hours + .1; Ok("het gio thi xong", Xom.Sync(g, true).Count == 1 && Xom.State(0, den) == 2 && Xom.DoneCount == 1);
            Ok("bao xong dung mot lan", Xom.Sync(g, true).Count == 0);
            g.money = 100000000; for (int i = 1; i < Xom.All.Length; i++) Xom.Give(g, 0, Xom.All[i], 99000000); RealTime.offsetH += 17; Xom.Sync(g, true);
            Ok("du nam mon trong mot cong vien: co giay khen", Xom.DoneIn(0) == 5 && Town.Has("giay-khen"));
            for (int m = 1; m < Xom.MAPS; m++) for (int i = 0; i < Xom.All.Length; i++) Ok("gia map " + m + " mon " + Xom.All[i].id + " khong re hon map truoc", Xom.Cost(m, Xom.All[i]) >= Xom.Cost(m - 1, Xom.All[i]));

            // --- lát nữa có gì ---
            Ok("chu thoi gian", Soon.Span(35) == Lang.T("35 phút") || Soon.Span(35) == "35" + Lang.T(" phút")); Ok("chu 2 tieng 10", Soon.Span(130) == "2" + Lang.T(" tiếng") + " 10" + Lang.T(" phút"), Soon.Span(130)); Ok("chu 3 ngay", Soon.Span(3 * 1440) == "3" + Lang.T(" ngày"));
            bool sorted = true, full = true; double keep = RealTime.offsetH;
            for (int i = 0; i < 300; i++)
            {
                RealTime.offsetH += 7.3; g.day = RealTime.Day; At(g, RealTime.Hour); var l = Soon.List(g, 5); float last = -1; full &= l.Count >= 1 && l.Count <= 5;
                foreach (var e in l) { sorted &= e.min >= last - .01f && e.min >= -.01f; last = e.min; full &= !string.IsNullOrWhiteSpace(e.text); }
            }
            Ok("danh sach sap toi: dung thu tu, 1 toi 5 dong (300 thoi diem)", sorted && full);

            // --- đếm ngày tới lễ, dò nguyên một năm ---
            bool fest = true, says = true; int prev = -1, pf = -2; string bad = "";
            for (int d = 0; d < 366; d++)
            {
                RealTime.offsetH = keep + d * 24; g.day = RealTime.Day; var (f, left) = RealTime.NextFest();
                if (f < 0 || left > 250) { fest = false; bad = d + ":" + f + "," + left; }
                if (prev > 0 && pf == f && left != prev - 1 && left != prev) { fest = false; bad = d + ":" + prev + "->" + left; }
                bool now = RealTime.Fest(g.day).f >= 0; string cdn = Season.Countdown(g.day); if (now == (cdn.StartsWith(Lang.T("Mai bắt đầu ")) || cdn.EndsWith(Lang.T(" ngày tới ") + Season.All[f].Mua))) { says = false; bad += " noi sai " + RealTime.Now.ToString("dd/MM"); }
                prev = left; pf = f;
            }
            Ok("dem ngay toi le chay lui deu ca nam", fest, bad); Ok("chi noi dang mua le dung ngay le", says, bad);
            RealTime.offsetH = keep; g.day = RealTime.Day;

            // --- sổ làm quen + quà tự tìm chỗ ---
            Fresh(); int gifts = 0;
            for (int i = 0; i < Quen.All.Length; i++) { Life.Set("qn:" + Quen.All[i].id, 1); Quen.TestTick(g); if (Town.furn.Count > gifts) { gifts++; Ok("qua so lam quen o moc " + (i + 1), (i + 1) % Quen.STEP == 0); } }
            Ok("so lam quen du 5 mon qua", gifts == 5 && Life.N("qq") == 5, gifts + ""); int mq = g.money; Quen.TestTick(g); Ok("khong nhan qua lan hai", Life.N("qq") == 5 && g.money == mq);
            Fresh(); foreach (var q in new[] { "giuong", "ban", "ke-bep" }) Town.furn.Add(q);
            string[] keep16 = { "binh-bong", "ban-tra", "hu-dua", "ca-go", "day-sao", "trong", "van-truot", "anh-chieu", "den-cay", "moc-ao", "robot-tit", "den-bao", "dia-cau", "linh-go", "giay-khen", "bang-ghim" };
            foreach (var q in keep16) { Town.furn.Add(q); Room.AutoPlace(q); }
            var its = Room.Items(); int over = 0; string who = "";
            for (int i = 0; i < its.Count; i++) for (int j = i + 1; j < its.Count; j++)
            {
                var a = its[i]; var b = its[j]; if (a.wall != b.wall || a.under || b.under || a.key.StartsWith("meo-") || b.key.StartsWith("meo-")) continue;
                if (Array.IndexOf(keep16, a.key) < 0 && Array.IndexOf(keep16, b.key) < 0) continue;
                RectInt F(Room.Item z) { var r = z.Rect; return z.wall || r.height <= 48 ? r : new RectInt(r.x, r.yMax - 48, r.width, 48); }
                if (F(a).Overlaps(F(b))) { over++; who += a.key + "/" + b.key + " "; }
            }
            if (over > 0) foreach (var z in its) if (z.wall) Debug.Log("TEST do tuong " + z.key + " " + z.Rect);
            Ok("du 16 mon qua trong phong: khong mon nao de len nhau", over == 0, over + ": " + who);
            Ok("qua tu tim cho khong tinh la minh ke phong", !Quen.All[6].ok(g) && Quen.All[6].id == "ke"); Life.Add("kedo"); Ok("keo tay thi tinh", Quen.All[6].ok(g));

            // --- thùng đồ ---
            Fresh(); foreach (var f in Town.Furn) if (f.box == 0 && f.bed != 1 && !f.id.StartsWith("meo-") && Array.IndexOf(keep16, f.id) < 0) Town.furn.Add(f.id);
            Kitchen.boxLv = 2; int stored = 0; foreach (var q in keep16) { Town.furn.Add(q); Room.AutoPlace(q); if (Room.Stored(q)) stored++; }
            Ok("phong chat: qua khong con cho thi nam trong thung", stored > 0 && Room.Crate().Count == stored, stored + ""); Debug.Log("TEST do phong chat cung: " + stored + "/16 mon qua phai nam thung");
            its = Room.Items(); bool hid = true; foreach (var f in Room.Crate()) hid &= !its.Exists(z => z.key == f.id) && Town.Has(f.id) && !Room.Shown(f.id); Ok("mon trong thung khong ve ra phong, van la cua minh", hid);
            g.EnterHome(); g.home.TestStore("guitar"); Ok("cat duoc dan guitar", Room.Stored("guitar") && !Room.Items().Exists(z => z.key == "guitar"));
            foreach (var q in new[] { Room.BOX, Room.POT, "giuong" }) { g.home.TestStore(q); Ok("khong cat duoc " + q, !Room.Stored(q)); }
            Room.TakeOut("guitar"); Ok("lay dan ra lai", Room.Shown("guitar") && Room.Items().Exists(z => z.key == "guitar"));
            foreach (var f in Town.Furn) if (Town.Has(f.id) && f.bed == 0 && f.box == 0) Room.Store(f.id); g.home.Refresh(); g.LeaveHome(); g.EnterHome();
            Guests.Test(g, "sau"); Ok("cat het do thi khach van co cho ngoi", Guests.Now != null); foreach (var f in Room.Crate()) Room.TakeOut(f.id); g.LeaveHome(); g.ui.modal = null;

            // --- lưu rồi nạp lại ---
            PhoneUI.Notify("thu 1", "Dì Nga"); PhoneUI.Notify("thu\t2 \"x\""); int un = PhoneUI.unread, nb = PhoneUI.inbox.Count;
            Missions.Plan(g.day); Missions.today[0].have = 2; Missions.today[1].have = Missions.today[1].goal; Missions.today[1].done = true;
            string js = JsonUtility.ToJson(Save.Make(g)); PhoneUI.Import(null); Missions.Import(null); Missions.Plan(g.day);
            Ok("van moi: hop thu trong, thuong chuyen lam lai", PhoneUI.inbox.Count == 0 && PhoneUI.unread == 0 && Missions.today.TrueForAll(m => m.have == 0 && !m.done));
            Save.Apply(g, JsonUtility.FromJson<SaveData>(js)); Missions.Plan(g.day);
            Ok("nap lai: con tin nhan", PhoneUI.inbox.Count == Mathf.Min(20, nb) && PhoneUI.inbox[0].text == "thu\t2 \"x\"" && PhoneUI.inbox[0].from == null && PhoneUI.inbox[1].from == "Dì Nga" && PhoneUI.unread == Mathf.Min(un, 20), PhoneUI.inbox.Count + "/" + nb + " " + PhoneUI.unread + "/" + un);
            Ok("nap lai: con tien do thuong chuyen", Missions.today[0].have == 2 && Missions.today[1].done && !Missions.today[0].done);
            string j2 = JsonUtility.ToJson(Save.Make(g)); Ok("luu, nap, luu lai y het", js == j2);
            RealTime.offsetH += 24; g.day = RealTime.Day; Missions.Plan(g.day); Ok("qua ngay that: thuong chuyen moi", Missions.today.TrueForAll(m => m.have == 0 && !m.done));
            Debug.Log("TEST xong");
        }

        // dời máy quay từng khung 640x360 khắp map rồi ghép lại
        static void Whole(Game g, string file)
        {
            var cam = (Camera)typeof(Game).GetField("cam", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g);
            int X0 = -World.MPX, W = World.WPX + World.MPX * 2, H = World.HPX, SW = Ui.SW, SH = Ui.SH; var big = new Texture2D(W, H, TextureFormat.RGB24, false); var t = new Texture2D(SW, SH, TextureFormat.RGB24, false);
            var at = cam.transform.localPosition; var prev = RenderTexture.active;
            for (int y = 0; y < H; y += SH)
                for (int x = 0; x < W; x += SW)
                {
                    cam.transform.localPosition = new Vector3(X0 + x + SW / 2, -(y + SH / 2), at.z); cam.Render(); RenderTexture.active = g.WorldRT; t.ReadPixels(new Rect(0, 0, SW, SH), 0, 0); t.Apply();
                    int cw = Mathf.Min(SW, W - x), ch = Mathf.Min(SH, H - y); big.SetPixels(x, H - y - ch, cw, ch, t.GetPixels(0, SH - ch, cw, ch));
                }
            RenderTexture.active = prev; cam.transform.localPosition = at; System.IO.File.WriteAllBytes(file, big.EncodeToPNG());
            // bố cục map để art/src/make_map21.py dựng cảnh: lưới ô, nhà, cây, xe đẩy, điểm bấm được, vật chặn
            var w = g.world; var j = new System.Text.StringBuilder(); string F(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            j.Append("{\"id\":\"" + w.map.id + "\",\"W\":" + World.W + ",\"H\":" + World.H + ",\"grid\":["); for (int y = 0; y < World.H; y++) { j.Append(y > 0 ? ",\"" : "\""); for (int x = 0; x < World.W; x++) j.Append((char)('0' + w.grid[y * World.W + x])); j.Append("\""); }
            j.Append("],\n\"lots\":["); for (int i = 0; i < w.lots.Count; i++) { var l = w.lots[i]; j.Append((i > 0 ? "," : "") + "[\"" + l.shell + "\"," + F(l.left) + "," + F(l.w) + "," + F(l.bottom) + "," + (l.north ? 1 : 0) + ",\"" + (l.place ?? "") + "\"," + (l.shop != null ? 1 : 0) + "," + l.block.bx + "," + l.block.by + "," + F(l.door.x) + "," + F(l.door.y) + "]"); }
            j.Append("],\n\"trees\":["); for (int i = 0; i < w.treeSrs.Count; i++) { var t0 = w.treeSrs[i]; j.Append((i > 0 ? "," : "") + "[\"" + t0.name + "\"," + F(t0.transform.localPosition.x) + "," + F(-t0.transform.localPosition.y) + "]"); }
            j.Append("],\n\"carts\":["); for (int i = 0; i < w.carts.Count; i++) j.Append((i > 0 ? "," : "") + "[\"" + w.carts[i].name + "\"," + F(w.carts[i].pos.x) + "," + F(w.carts[i].pos.y) + "]");
            j.Append("],\n\"stops\":["); for (int i = 0; i < Food.stops.Count; i++) { var q = Food.stops[i]; j.Append((i > 0 ? "," : "") + "[\"" + q.kind + ":" + q.id + "\"," + F(q.pos.x) + "," + F(q.pos.y) + "]"); }
            j.Append("],\n\"solids\":["); for (int i = 0; i < w.solids.Count; i++) { var q = w.solids[i]; j.Append((i > 0 ? "," : "") + "[" + F(q.x) + "," + F(q.y) + "," + F(q.width) + "," + F(q.height) + "]"); }
            j.Append("],\n\"blocks\":["); for (int i = 0; i < w.blocks.Count; i++) { var q = w.blocks[i]; j.Append((i > 0 ? "," : "") + "[" + q.bx + "," + q.by + "," + (q.gas ? 1 : q.park ? 2 : 0) + "]"); }
            j.Append("]}"); System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(file, ".json"), j.ToString());
        }

        internal static void At(Game g, float hour) => g.dayT = (hour - Game.START_H) / (Game.END_H - Game.START_H) * Game.DAY_LEN;

        static Stop StopOf(string id) => Food.stops.Find(s => s.place != null && s.place.id == id);

        public static void Begin(Game g)
        {
            if (Web.TouchDevice) Pad.On = true; // chụp bản cảm ứng: bật trước khi dựng cảnh để câu nhắc phím đổi đúng như trên máy thật
            if (Film.On) { Film.Begin(g); return; }
            if (Bot.On) { Bot.Begin(g); return; }
            g.StartNew();
            g.ui.modal = null;
            g.FirstOffers();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cleanhud") >= 0) Film.clean = true; // chụp nền sạch để làm mock giao diện
            if (scene.StartsWith("ev-")) { At(g, 10f); g.story.TestRun(scene.Substring(3)); return; } // ev-tr_mo_hon: một sự kiện trong events.json
            if (scene == "shells" || scene == "shellbook") // Sổ vỏ sò: đứng cạnh vỏ sò trên bãi Biển Hạnh Phúc / mở sổ
            {
                g.SwitchMap(3, 1); g.mapTitleT = 0;
                var sh = Food.stops.Find(z => z.kind == "shell");
                if (sh != null) { g.P.x = sh.pos.x - 22; g.P.y = sh.pos.y; g.P.sp = 0; g.SnapCamera(); }
                if (scene == "shellbook") { foreach (var k in new[] { "brown-1", "grey-2", "pink-3", "gold-1", "star-blue", "white-2", "ice_white-1" }) Life.Add("sh:" + k); Shells.Open(g); }
                return;
            }
            if (scene == "photo") // máy ảnh: đứng ở cửa ga tàu điện Bến Mới, chụp rồi mở album
            {
                var ms = Food.stops.Find(z => z.kind == "metro");
                if (ms != null) { g.P.x = ms.pos.x; g.P.y = ms.pos.y + 24; g.P.sp = 0; g.SnapCamera(); }
                Photo.openAfter = true; Photo.RequestLater(g, 25); return;
            }
            if (scene == "mgs") { ShotMg.Begin(g, file); return; }
            if (scene.StartsWith("chuyen-")) { ShotChuyen.Begin(g, scene, file); return; }
            if (scene == "mini2-raise") { StealthPhoto.ShotRaise = true; MinigameMenu.Launch(g, 2); return; } // chụp lén: ép giơ máy để xem đoạn chụp
            if (scene.StartsWith("mini") && int.TryParse(scene.Substring(4), out int mk)) { MinigameMenu.Launch(g, mk); return; } // mini0..mini16
            switch (scene)
            {
                case "ending": // hết ngày 30: bảng tổng kết rồi tới kết thúc
                {
                    g.day = Endings.LAST_DAY; g.soul = 80; g.rep = 70; g.money = 1500000; At(g, 21.5f);
                    g.EnterHome(); g.Sleep(false);
                    var cb = g.ui.modal.cb; g.ui.modal = null; cb(0);
                    break;
                }
                case "ending-next": // chọn chạy tiếp: phải sang ngày 31
                    scene = "ending"; Begin(g); scene = "ending-next";
                    { var cb = g.ui.modal.cb; g.ui.modal = null; cb(0); }
                    break;
                case "title": g.atTitle = true; g.ui.minigame = new TitleScreen(g); break;
                case "rt-day": RealTime.offsetH += 1; break; // bản thời gian thực: chạy với -fakeclock 03:30, một giờ sau là sang ngày mới
                case "rt-sleep": g.EnterHome(); g.Sleep(false); break;
                case "menu": g.atTitle = true; g.ui.minigame = new TitleMenu(g); break;
                case "settings": g.ui.minigame = new SettingsMenu(g, null); break;
                case "help": g.ui.minigame = new HelpScreen(null); break;
                case "help2": { var hs = new HelpScreen(null); hs.page = 1; g.ui.minigame = hs; break; }
                case string pr when pr.StartsWith("prologue"): // prologue0, prologue1...: đoạn thứ mấy của phần mở đầu
                    Prologue.Play(g, () => { });
                    for (int k = int.Parse(pr.Substring(8)); k > 0 && g.ui.modal != null; k--) { var cb = g.ui.modal.cb; g.ui.modal = null; cb(0); }
                    break;
                case "home":
                    At(g, 9.5f); Needs.full = 62; Needs.hp = 88;
                    g.EnterHome();
                    break;
                case "home-fridge":
                    At(g, 9.5f); Needs.full = 62; Needs.hp = 88; Kitchen.boxLv = 2;
                    g.EnterHome(); g.home.TestAt(428, 200);
                    break;
                case "taphoa":
                case "sell":
                    At(g, 10f); g.money = 1000000; Kitchen.boxLv = 1;
                    if (scene == "sell")
                    {
                        foreach (var (id, k) in new[] { ("migoi", 3), ("ve-chai", 12), ("dau-an", 5) }) Bag.n[Array.FindIndex(Bag.Defs, d => d.id == id)] = k;
                        Kitchen.dishes.Add(new Dish { rid = "thit-kho", q = 2, day = g.day, n = 4 });
                    }
                    Food.Menu(g, Food.places["parcel"]);
                    if (scene == "sell" && g.ui.minigame is GridShop gs) gs.ShotSell(3);
                    break;
                case "shop-arrow":
                {
                    At(g, 12f);
                    var st = Food.stops.Find(z => z.kind == "food" && z.place.id != "parcel");
                    g.P.x = st.pos.x; g.P.y = st.pos.y + 6; g.P.sp = 0;
                    break;
                }
                case "home-night":
                    At(g, 21.2f); Needs.full = 30; Needs.hp = 71; Needs.stomach = 2;
                    g.EnterHome();
                    break;
                case "hud":
                case "eat":
                case "med":
                {
                    At(g, 12.1f); Needs.full = 34; Needs.hp = 58; Needs.cold = 3;
                    g.orders.offers.Add(g.orders.NewOffer());
                    var s = StopOf(scene == "med" ? "med" : "com") ?? Food.stops.Find(x => x.kind == "food");
                    g.P.x = s.pos.x; g.P.y = s.pos.y; g.P.sp = g.P.vx = g.P.vy = 0;
                    if (scene == "eat" || scene == "med") Food.Menu(g, s.place);
                    break;
                }
                case "chicken":
                case "chicken-fall":
                {
                    var cc = new CatchChicken(_ => { });
                    if (scene == "chicken-fall") cc.ShotFallen();
                    g.ui.minigame = cc;
                    break;
                }
                case "bag":
                case "gas":
                {
                    At(g, 15f); Needs.full = 55; Needs.hp = 74;
                    foreach (var (id, k) in new[] { ("energy", 2), ("banhmi", 1), ("migoi", 4), ("lotto", 3), ("poncho", 1) })
                        Bag.n[Array.FindIndex(Bag.Defs, d => d.id == id)] = k;
                    if (scene == "bag")
                    {
                        foreach (var rid in new[] { "pho-bo-nha", "tom-rang-me", "canh-chua-ca" }) Kitchen.dishes.Add(new Dish { rid = rid, q = 1, day = g.day, n = 1 });
                        GridShop.OpenBag(g);
                    }
                    else { g.P.x = g.world.gasPoint.x; g.P.y = g.world.gasPoint.y; g.P.fuel = 22; g.GasStation(); }
                    break;
                }
                case "drive-in": // ra đường, frame 20 cho xe chạy vào cửa nhà
                    At(g, 18f);
                    g.EnterHome(); g.LeaveHome();
                    g.P.y += 40;
                    break;
                case "melon":
                case "cattle":
                case "checkpoint": // chốt CSGT
                case "roadwork":   // công nhân cầm cờ, máy xúc
                case "convoy":
                case "keoloa":
                case "runner":
                {
                    At(g, 9f);
                    g.FirstOffers();
                    int kind = scene == "melon" ? Incidents.MELON : scene == "cattle" ? Incidents.CATTLE : scene == "checkpoint" ? Incidents.CHECKPOINT : scene == "convoy" ? Incidents.CONVOY : scene == "keoloa" ? Incidents.KEOLOA : scene == "runner" ? Incidents.RUNNER : Incidents.ROADWORK;
                    bool ok = g.inc.TestStart(kind);
                    if (!ok) Debug.LogWarning("Shot: không gọi được sự cố " + scene);
                    var sp = g.inc.ShowPos;
                    g.P.x = sp.x - 70; g.P.y = sp.y + 30; g.P.sp = g.P.vx = g.P.vy = 0;
                    break;
                }
                case "market":
                {
                    At(g, 7.5f); Needs.full = 50;
                    var st = Food.stops.Find(x => x.kind == "market");
                    g.P.x = st.pos.x; g.P.y = st.pos.y; g.P.sp = 0;
                    Bag.n[Bag.Find("migoi")] = 2; Bag.n[Bag.Find("nuoc-mam")] = 5;
                    Kitchen.Market(g);
                    break;
                }
                case "cook":
                case "cook-many": case "cook-idle":
                case "cook-click": // bấm nút Nấu bằng chuột: phải ra thanh canh lửa, không được ra món luôn
                case "flame":
                case "result":
                case "book":
                {
                    At(g, 18.5f); Needs.full = 30;
                    foreach (var (id, k) in new[] { ("thit-heo", 2), ("trung", 2), ("nuoc-mam", 5), ("duong", 4), ("rau-muong", 1), ("toi", 5), ("gao", 1), ("ca-chua", 1) })
                        Bag.n[Bag.Find(id)] = k;
                    foreach (var r in new[] { "com-trang", "trung-chien", "rau-muong-xao", "thit-kho", "canh-ca-chua-trung" }) Kitchen.known.Add(r);
                    g.EnterHome();
                    var cs = new CookScreen(g);
                    g.ui.minigame = cs;
                    if (scene == "cook-many") { foreach (var id in new[] { "thit-heo", "trung", "nuoc-mam", "duong", "gao" }) Bag.n[Bag.Find(id)] = 12; cs.ShotPots(8); Kitchen.known.Add(Kitchen.Match(new System.Collections.Generic.List<string> { "thit-heo", "trung", "nuoc-mam", "duong" }).id); }
                    if (scene == "cook-idle") break;
                    cs.Test(scene, "thit-heo", "trung", "nuoc-mam", "duong");
                    break;
                }
                case string ms when ms.StartsWith("m0-") || ms.StartsWith("m2-") || ms.StartsWith("m3-") || ms.StartsWith("m4-"): // map 2/3: đứng trước tòa nhà riêng <mã>, hoặc ô (bx,by) dạng m2-b3x2
                {
                    At(g, 10f); Level.lv = 40;
                    g.SwitchMap(ms[1] - '0', 1);
                    string id = ms.Substring(3);
                    if (g.world.named.TryGetValue(id, out var lot)) { g.P.x = lot.door.x; g.P.y = lot.door.y + 30; }
                    else if (id.StartsWith("b"))
                    {
                        var p = id.Substring(1).Split('x');
                        g.P.x = (int.Parse(p[0]) * World.BS + World.RW / 2f) * World.T; g.P.y = (int.Parse(p[1]) * World.BS + World.RW / 2f) * World.T;
                    }
                    g.P.sp = 0; g.P.a = 0;
                    break;
                }
                case "phone":      // bản đồ điện thoại ở Bến Mới
                case "phone-town":
                case "phone-m2":
                case "phone-m3":
                case "phone-m4":
                case "phone-case-xanh": case "phone-case-trong": case "phone-case-go": case "phone-case-trungthu": case "phone-case-noel":
                case "phone-home": case "phone-giaole": case "phone-today": case "phone-album": case "phone-settings": case "phone-drive": case "phone-inbox":
                case "soon":       // đứng trước toà nhà chưa làm, bấm vào: nhân vật nói chờ cập nhật
                {
                    At(g, 10f); g.LeaveHome(); g.P.y += 30;
                    if (scene != "phone") g.SwitchMap(scene == "phone-m2" ? 2 : scene == "phone-m3" ? 3 : scene == "phone-m4" ? 4 : Maps.TOWN, 1);
                    if (scene == "soon")
                    {
                        var st = Food.stops.Find(z => z.kind == "soon");
                        if (st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 6; g.P.sp = 0; Food.Enter(g, st); }
                    }
                    else
                    {
                        g.ui.phoneOpen = true; MapIcons.shotHover = "med";
                        PhoneUI.app = scene == "phone-home" ? PhoneUI.HOME : scene == "phone-giaole" ? PhoneUI.GIAOLE : scene == "phone-today" ? PhoneUI.TODAY : scene == "phone-album" ? PhoneUI.ALBUM : scene == "phone-settings" ? PhoneUI.SETTINGS : PhoneUI.MAP;
                        if (scene.StartsWith("phone-case-")) { string id = scene.Substring(11); Life.Set("case:" + id, 1); Life.Set("case_cur", System.Array.IndexOf(PhoneUI.CaseIds, id)); PhoneUI.app = PhoneUI.HOME; }
                        if (scene == "phone-home") PhoneUI.Say(Lang.T("Dì Nga"), Lang.T("Chiều mưa nhớ mang áo mưa nha con."));
                        if (scene == "phone-drive") { g.P.y -= 30; g.P.sp = 160; }
                        if (scene == "phone-inbox")
                        {
                            PhoneUI.Notify(Lang.T("Sáng nay chợ có cá lóc giá hời."), Lang.T("Ông Sáu Câu"));
                            PhoneUI.Notify(Lang.T("Còn 3 ngày nữa tới hạn tiền trọ."));
                            PhoneUI.Notify(Lang.T("Chiều mưa nhớ mang áo mưa nha con."), Lang.T("Dì Nga"));
                            PhoneUI.app = PhoneUI.INBOX;
                        }
                    }
                    break;
                }
                case "town":       // thị trấn, đứng trước gara
                case "garage":
                case "clothes":
                case "household":
                {
                    At(g, 10f); g.money = 3000000;
                    g.SwitchMap(Maps.TOWN, 1);
                    string k = scene == "town" || scene == "garage" ? "garage" : scene;
                    var st = Food.stops.Find(z => z.kind == k);
                    if (st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 6; g.P.sp = 0; }
                    if (scene == "town") g.P.y += 40;
                    if (scene == "garage") Town.Garage(g);
                    if (scene == "clothes") { Town.skins.Add("0:red"); Wear(g, 1, 4, 0); Town.Clothes(g); }
                    if (scene == "household") Town.Household(g);
                    break;
                }
                case "tu-ao": At(g, 10f); Town.skins.Add("0:red"); Town.skins.Add("0:blue"); Wear(g, 1, 0, 0); g.EnterHome(); Town.Wardrobe(g); break; // tủ áo trong phòng
                case "testmenu": g.ui.minigame = new TestMenu(g); break;
                // ---- bản 1.5 ----
                case "lift": g.ui.minigame = new LiftRush(_ => { }); break;
                case "minis": g.ui.minigame = new MinigameMenu(g, null); break;
                // ---- bản 1.6 ----
                case "pet-ride":  // đang chạy xe, mèo đeo dây chạy theo
                case "pet-ride-l": case "pet-ride-u": case "pet-ride-d":
                case "pet-stop":
                case "pet-foot":
                case "pet-menu":
                    At(g, 10f); g.LeaveHome(); Town.furn.Add("meo-muop"); CatPet.Take(Cats.Of("muop"));
                    if (scene == "pet-foot") g.P.ToggleBike();
                    if (scene == "pet-menu") { g.EnterHome(); CatPet.Menu(g, "muop"); }
                    break;
                case "cat-lick":  // mèo ngồi liếm lông
                case "cat-walk":  // mèo đi ngang
                case "cat-down":
                case "cat-up":
                {
                    At(g, 10f);
                    int cst = scene == "cat-lick" ? Cats.LICK : scene == "cat-walk" ? Cats.SIDE : scene == "cat-down" ? Cats.DOWN : Cats.UP;
                    if (Cats.Pose(cst, out var cp)) { g.P.x = cp.x - 30; g.P.y = cp.y + 10; g.P.sp = 0; g.SnapCamera(); }
                    break;
                }
                case "cat":       // Bến Mới: đứng cạnh con mèo đầu tiên
                case "cat-talk":  // bấm vào mèo (có cá trong túi, đã cho ăn 1 ngày)
                {
                    At(g, 10f);
                    var st = Food.stops.Find(z => z.kind == "cat");
                    if (st != null) { g.P.x = st.pos.x - 30; g.P.y = st.pos.y + 10; g.P.sp = 0; g.SnapCamera(); }
                    if (scene == "cat-talk" && st != null) { Life.Set("cat:" + st.id, 1); Bag.Put(g, Bag.Find("ca-ro"), 2); Food.Enter(g, st); }
                    break;
                }
                case string hs when hs.StartsWith("hap-"): // chuyện bên đường <mã>: dựng ngay trước mặt; "hap-<mã>-open" thì ghé vào luôn
                {
                    At(g, 12f); g.LeaveHome(); g.P.y += 30;
                    string hid = hs.Substring(4).Replace("-open", "").Replace("-that", "");
                    var hd = Happenings.Of(hid);
                    if (hs.EndsWith("-that")) { if (hd.map != null) g.SwitchMap(Array.FindIndex(Maps.All, m => m.id == hd.map), 1); g.fade = 0; g.mapTitleT = 0; if (Happenings.Spawn(g, hd)) { g.P.x = Happenings.At.x - 74; g.P.y = Happenings.At.y + 30; g.P.a = 0; g.SnapCamera(); } break; } // đúng chỗ game tự chọn ngoài phố
                    if (hd != null && Happenings.Spawn(g, hd, new Vector2(g.P.x + 70, g.P.y - 20)) && hs.EndsWith("-open"))
                    { var st = Food.stops.Find(z => z.kind == "hap"); if (st != null) Happenings.Enter(g, hid); }
                    break;
                }
                // ---- bản 1.7: Đồi Sương Mù ----
                case string m6 when m6.StartsWith("m6-") || m6.StartsWith("hap6-"): // m6-gate|house|chapel|shop|tree|yard|mamo|tree-talk|ongtu|metro, hap6-<mã>[-open]
                {
                    At(g, 20f); Level.lv = 40; g.money = 800000; g.LeaveHome();
                    g.SwitchMap(5, 1); g.mapTitleT = 0;
                    string k = m6.StartsWith("hap6-") ? "gate" : m6.Substring(3);
                    Stop st = k == "house" ? Food.stops.Find(z => z.id == "biet_thu_ma") : k == "chapel" ? Food.stops.Find(z => z.id == "nha_nguyen_doi") : k == "shop" ? Food.stops.Find(z => z.id == "tiem_bi_ngo")
                        : k.StartsWith("tree") ? Food.stops.Find(z => z.id == "tree0") : k == "ongtu" ? Food.stops.Find(z => z.id == "ongtu") : Food.stops.Find(z => z.id == "mamo");
                    if (st != null) { g.P.x = st.pos.x + (k.StartsWith("tree") ? -40 : 0); g.P.y = st.pos.y + 22; }
                    if (k == "yard" && st != null) { g.P.x -= 150; g.P.y -= 120; }
                    g.P.sp = 0; g.P.a = -Mathf.PI / 2; g.SnapCamera();
                    if ((k == "mamo" || k == "tree-talk" || k == "ongtu") && st != null) { Life.Set("mamo_met", 1); Food.Enter(g, st); }
                    if (k == "snap") DoiMa.TestRise(g);
                    if (k == "mask") { Life.Set("mask_own", 1); Life.Set("mask_on", 1); g.P.Reskin(); g.P.sp = 0; g.P.ToggleBike(); g.SnapCamera(); }
                    if (k == "train") Metro.TrainTale(g);
                    if (k == "maskbike") { Life.Set("mask_own", 1); Life.Set("mask_on", 1); g.P.Reskin(); g.P.x += 30; g.SnapCamera(); }
                    if (k == "follow") { Life.Set("mamo_met", 1); DoiMa.follow = true; g.P.x += 40; g.P.y -= 60; g.SnapCamera(); }
                    if (k == "metro") { var ms = Food.stops.Find(z => z.kind == "metro"); if (ms != null) Food.Enter(g, ms); }
                    if (k == "shop" && st != null) Food.Enter(g, st);
                    if (m6.StartsWith("hap6-"))
                    {
                        string hid = m6.Substring(5).Replace("-open", "");
                        var hd = Happenings.Of(hid);
                        g.P.x += 120; g.SnapCamera();
                        if (hd != null && Happenings.Spawn(g, hd, new Vector2(g.P.x + 70, g.P.y - 20)) && m6.EndsWith("-open")) Happenings.Enter(g, hid);
                    }
                    break;
                }
                case string m8 when m8.StartsWith("m8-") || m8.StartsWith("hap8-"): // m8-plaza|santa|gift|church|cacao|giftshop|metro, hap8-<mã>[-open]
                {
                    string k = m8.StartsWith("hap8-") ? "plaza" : m8.Substring(3);
                    At(g, 19f); Level.lv = 40; g.money = 800000; g.LeaveHome();
                    g.day = Season.XM * Season.MONTH + 5; g.SwitchMap(7, 1); g.mapTitleT = 0;
                    PhoNoel.TestPlace(g, k == "gift" ? "gift" : k == "plaza" ? "plaza" : "santa");
                    if (k == "santa") { var st = Food.stops.Find(z => z.kind == "m8" && z.id == "santa"); if (st != null) Food.Enter(g, st); }
                    if (k == "gift") { var st = Food.stops.Find(z => z.kind == "m8" && z.id.StartsWith("gift")); if (st != null) Food.Enter(g, st); }
                    if (k == "church" || k == "cacao" || k == "giftshop")
                    {
                        var st = Food.stops.Find(z => z.id == (k == "church" ? "nha_tho_noel" : k == "cacao" ? "cacao_nong" : "tiem_goi_qua"));
                        if (st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 22; g.SnapCamera(); Food.Enter(g, st); }
                    }
                    if (m8.StartsWith("hap8-"))
                    {
                        string hid = m8.Substring(5).Replace("-open", "");
                        var hd = Happenings.Of(hid);
                        g.P.x += 160; g.SnapCamera();
                        if (hd != null && Happenings.Spawn(g, hd, new Vector2(g.P.x + 70, g.P.y - 20)) && m8.EndsWith("-open")) Happenings.Enter(g, hid);
                    }
                    break;
                }
                case string m7 when m7.StartsWith("m7-") || m7.StartsWith("hap7-"): // m7-camp|fire|chief|scope|stall|lantern|leader|metro|day, hap7-<mã>[-open]
                {
                    string k = m7.StartsWith("hap7-") ? "camp" : m7.Substring(3);
                    At(g, k == "day" ? 10f : 20.5f); Level.lv = 40; g.money = 800000; g.LeaveHome();
                    if (k == "day") { g.day = 14; g.SwitchMap(1, 1); g.mapTitleT = 0; var ms0 = Food.stops.Find(z => z.kind == "metro"); if (ms0 != null) { g.P.x = ms0.pos.x; g.P.y = ms0.pos.y + 20; g.SnapCamera(); Food.Enter(g, ms0); } break; }
                    g.day = 14; g.SwitchMap(6, 1); g.mapTitleT = 0;
                    g.P.sp = 0; g.P.a = -Mathf.PI / 2;
                    if (k == "camp" || k == "fire" || k == "chief" || k == "lantern") HoTrang.TestPlace(g, k == "lantern" ? "lantern" : "fire");
                    if (k == "scope") HoTrang.TestPlace(g, "scope");
                    if (k == "boat") HoTrang.TestPlace(g, "boat");
                    if (k == "wake") { At(g, 22f); HoTrang.campWake = true; Life.Add("camp_nights"); g.Sleep(false, 1); var cb = g.ui.modal.cb; g.ui.modal = null; cb(0); }
                    if (k == "parade") { At(g, 20f); HoTrang.TestParade(g); }
                    if (k == "stall" || k == "leader")
                    {
                        var st = Food.stops.Find(z => z.id == (k == "stall" ? "sap_den_troi" : "trai_truong"));
                        if (st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 22; g.SnapCamera(); Food.Enter(g, st); }
                    }
                    if (k == "fire" || k == "chief" || k == "scope") { var st = Food.stops.Find(z => z.kind == "m7" && z.id == k); if (st != null) Food.Enter(g, st); }
                    if (k == "metro") { var ms = Food.stops.Find(z => z.kind == "metro"); if (ms != null) { g.P.x = ms.pos.x; g.P.y = ms.pos.y + 20; g.SnapCamera(); } }
                    if (m7.StartsWith("hap7-"))
                    {
                        string hid = m7.Substring(5).Replace("-open", "");
                        var hd = Happenings.Of(hid);
                        g.P.x += 160; g.SnapCamera();
                        if (hd != null && Happenings.Spawn(g, hd, new Vector2(g.P.x + 70, g.P.y - 20)) && m7.EndsWith("-open")) Happenings.Enter(g, hid);
                    }
                    break;
                }
                case string hh when hh.StartsWith("hh-"): // trong Biệt thự Bà Bảy: hh-hall|lib|kitchen|bed|cellar|seek|follow|scare|done|knock
                {
                    At(g, 21f); Level.lv = 40; g.LeaveHome(); g.SwitchMap(5, 1); g.mapTitleT = 0;
                    string k = hh.Substring(3);
                    if (k == "knock") { HauntHouse.Knock(g); break; }
                    if (k == "done") { Life.Set("haunt_done", 1); }
                    if (k == "mask") { Life.Set("mask_own", 1); Life.Set("mask_on", 1); }
                    else if (k != "hall") { Life.Set("haunt_q", 1); Life.Set("haunt_muong", 1); }
                    string room = k == "seek" || k == "follow" || k == "done" || k == "scare" || k == "mask" ? "hall" : k;
                    var h = HauntHouse.Test(g, room, k == "cellar" ? 200 : 150, k == "cellar" ? 112 : k == "hall" ? 120 : 100);
                    if (k == "seek") h.TestSeek();
                    if (k == "follow") h.TestFollow();
                    if (k == "scare") h.TestScare();
                    break;
                }
                case "album": // bản 1.7: album ảnh ma, có 6/10 ô
                {
                    At(g, 21f); Level.lv = 40; g.LeaveHome(); g.SwitchMap(5, 1); g.mapTitleT = 0;
                    foreach (var id in new[] { "rise", "fly", "mamo", "tree", "choir", "tuden" }) Life.Set("alb:" + id, 2);
                    Life.Set("ghost_pics", 14);
                    GhostAlbum.Open(g);
                    break;
                }
                case "street-mamo": // bản 1.7: Ma Mỡ theo xuống phố đêm, hù người đi đường
                    At(g, 20f); Level.lv = 40; g.mapTitleT = 0; g.LeaveHome();
                    DoiMa.TestStreet(g);
                    break;
                case "room-mamo": // bản 1.7: Ma Mỡ ở phòng trọ, đứng cạnh nói chuyện
                {
                    At(g, 21f); Life.Set("mamo_home", 1);
                    g.EnterHome();
                    break;
                }
                case "room-mamo-cat": // Ma Mỡ bay qua chơi với mèo
                {
                    At(g, 21f); Life.Set("mamo_home", 1); Town.furn.Add("meo-muop"); HomeScene.mamoOfs = 6 - Film.Now;
                    g.EnterHome();
                    break;
                }
                case "room-cats":
                    At(g, 20f);
                    foreach (var f in Town.Furn) if (f.id.StartsWith("meo-") || f.id == "giuong" || f.id == "ban-ghe" || f.id == "quat") Town.furn.Add(f.id);
                    g.EnterHome();
                    break;
                case "hoop": g.ui.minigame = new HoopShot(_ => { }); break;
                case "seabridge": // Biển Hạnh Phúc, rìa phải: bãi cát + cầu vượt biển sang Sao Mai
                    At(g, 10f); Level.lv = 40; g.SwitchMap(3, 1);
                    g.P.x = World.WPX - 40; g.P.y = g.world.ExitY0 + 44; g.P.a = 0; g.P.sp = 0; g.mapTitleT = 0;
                    break;
                case "metro":      // Bến Mới: đứng ở cửa ga tàu điện, bấm vào
                case "metro-ride": // đi tàu sang Sao Mai
                {
                    At(g, 10f); Level.lv = 40; g.money = 500000;
                    var st = Food.stops.Find(z => z.kind == "metro");
                    if (st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 4; g.P.sp = 0; g.SnapCamera(); }
                    if (scene == "metro" && st != null) Food.Enter(g, st);
                    if (scene == "metro-ride") { g.SwitchMap(4, 1); var gst = Food.stops.Find(z => z.id == "ga_sao_mai"); if (gst != null) { g.P.x = gst.pos.x; g.P.y = gst.pos.y + 14; } g.mapTitleT = 0; g.SnapCamera(); }
                    break;
                }
                case "yield": // bóp còi sau một xe máy bot: nó nép vào lề phải
                {
                    At(g, 10f); g.mapTitleT = 0;
                    var bk = g.traffic.list.Find(z => z.kind == "bike" && z.dir == 0 && z.x > 300 && z.x < World.WPX - 400);
                    if (bk != null)
                    {
                        foreach (var o in g.traffic.list) if (o != bk && Mathf.Abs(o.x - bk.x) < 260 && Mathf.Abs(o.y - bk.y) < 80) o.x += 900; // dọn chỗ cho dễ nhìn
                        g.P.x = bk.x - 46; g.P.y = bk.y + bk.off; g.P.a = 0; g.P.sp = 0; bk.sp = 0; bk.stopT = 9;
                        g.traffic.YieldTo(g.P); bk.yieldT = 9; g.SnapCamera();
                    }
                    break;
                }
                case "floodjunk": // Hẻm Rối đang bão ngập, đồ trôi trên đường
                {
                    At(g, 15f); Level.lv = 40; g.SwitchMap(2, 1); g.mapTitleT = 0;
                    var wt = g.weather; wt.planned = true; wt.storm = true; wt.startH = 10; wt.endH = 20; wt.rain = 1;
                    g.flood.level = 1;
                    if (g.flood.zones.Count > 0)
                    {
                        var z = g.flood.zones[0];
                        bool hz = z.width > z.height;
                        g.P.x = hz ? z.x + 6 : z.center.x; g.P.y = hz ? z.center.y : z.y + 6; g.P.a = hz ? 0 : Mathf.PI / 2; g.P.sp = 0;
                        for (int k = 0; k < 3; k++) { FloodJunk.Test(g); }
                        g.SnapCamera();
                    }
                    break;
                }
                case string cp when cp.StartsWith("cho-pho"): // cho-pho<map>: chó ngoài phố ở ngã tư gần nhất, đủ dáng: ngồi, sủa, rượt theo xe từ bốn phía
                {
                    At(g, 10f); Level.lv = 40; g.LeaveHome(); g.SwitchMap(cp.Length > 7 ? cp[7] - '0' : 1, 1); g.mapTitleT = 0; g.orders.offers.Clear();
                    var bl = g.world.blocks.Find(b => b.Normal && b.ox > 10 && b.oy > 10) ?? g.world.blocks.Find(b => b.Normal);
                    g.P.x = (bl.ox + 20) * World.T; g.P.y = (bl.oy + 20) * World.T; g.P.sp = 0; g.SnapCamera(); g.peds.TestDogs(g.P.x, g.P.y);
                    break;
                }
                case "park-0": case "park-1": case "park-2": case "park-3": case "park-4": // công viên từng map (Góp xóm)
                {
                    At(g, 10f); Level.lv = 40; g.LeaveHome(); g.SwitchMap(scene[5] - '0', 1); g.mapTitleT = 0;
                    var pk = g.world.blocks.Find(b => b.park);
                    g.P.x = (pk.ox + 9) * World.T; g.P.y = (pk.oy + 9.5f) * World.T; g.P.sp = 0; g.SnapCamera();
                    foreach (var t in pk.trees) Debug.Log("CAY " + scene + " " + (t.x - pk.ox * World.T) + " " + (t.y - pk.oy * World.T));
                    foreach (var z in Food.stops) if (z.pos.x > pk.ox * World.T && z.pos.x < (pk.ox + 18) * World.T && z.pos.y > pk.oy * World.T && z.pos.y < (pk.oy + 18) * World.T) Debug.Log("DIEM " + scene + " " + z.kind + " " + (z.pos.x - pk.ox * World.T) + " " + (z.pos.y - pk.oy * World.T));
                    break;
                }
                // ---------- bản 2.0 ----------
                case "guest-nga": case "guest-sau": case "guest-ut": case "guest-duy": case "guest-long": case "guest-thao": case "guest-my": case "guest-phuc": case "guest-rau": case "guest-coba":
                case "guest-tit": case "guest-tu": case "guest-leu": case "guest-noel": case "guest-batu": case "guest-bena": case "guest-lan": case "guest-nam": case "guest-mai":
                case "guest-talk": case "guest-serve": case "guest-gift": case "guest-in": case "guest-gifts": case "guest-first":
                {
                    float gh = g.Hour; At(g, gh);
                    foreach (var f in new[] { "giuong", "ban-ghe", "cay-canh", "tham", "den", "ke-sach", "meo-muop" }) Town.furn.Add(f);
                    if (scene == "guest-gifts") foreach (var f in Town.Furn) { bool nw = System.Array.Exists(Guests.All, t => t.gift == f.id) || f.id == "giay-khen" || f.id == "bang-ghim"; if (nw) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } }
                    string key = scene == "guest-talk" ? "sau" : scene == "guest-serve" ? "ut" : scene == "guest-gift" ? "duy" : scene == "guest-in" ? "thao" : scene == "guest-gifts" ? "nga" : scene == "guest-first" ? "nga" : scene.Substring(6);
                    if (scene == "guest-gift") Life.Set("gs:duy", 2);
                    if (scene == "guest-first") { Town.furn.Clear(); }
                    if (scene != "guest-in") Guests.Test(g, key);
                    Kitchen.dishes.Add(new Dish { rid = "canh-chua-ca", q = 2, day = g.day, n = 2 });
                    g.EnterHome();
                    if (scene == "guest-in") Guests.Test(g, key, true);
                    g.home.TestAt(scene == "guest-in" ? 250 : Guests.seat.x - 20, scene == "guest-in" ? 210 : Mathf.Min(312, Guests.seat.y + 46));
                    if (scene == "guest-talk" || scene == "guest-serve" || scene == "guest-gift") Guests.Talk(g);
                    if (scene == "guest-serve" || scene == "guest-gift") { var md = g.ui.modal; g.ui.modal = null; md.cb(scene == "guest-serve" ? 1 : 0); }
                    break;
                }
                case "guest-book": case "guest-book-few":
                    At(g, 10f); if (scene == "guest-book") { Guests.TestAll(3); foreach (var t in Guests.All) if (t.gift != null) Town.furn.Add(t.gift); } else { Life.Set("gs:nga", 2); Life.Set("gd:nga", 359); Life.Set("gs:sau", 1); Life.Set("gd:sau", 360); }
                    g.EnterHome(); GuestBook.Open(g); break;
                case "away-board":
                {
                    At(g, 10f); foreach (var f in new[] { "giuong", "ban-ghe", "meo-muop" }) Town.furn.Add(f);
                    var l = new System.Collections.Generic.List<Guests.Row>();
                    foreach (var k in new[] { "sau", "my" }) { var t = System.Array.Find(Guests.All, x => x.key == k); l.Add(new Guests.Row { face = t.face, title = t.name, text = t.note[1] }); }
                    l.Add(new Guests.Row { icon = "props/xom/nuoc", face = "phuc", title = Lang.T("Đài phun nước") + " · " + Maps.All[0].name, text = Xom.All[4].done });
                    l.Add(new Guests.Row { icon = "item:tom", title = Lang.T("Bãi Sông Lau"), text = Lang.T("Mấy cái lờ thả dưới sông có tôm cua rồi. Rảnh thì ra kéo.") });
                    l.Add(Guests.CatRow(g));
                    g.EnterHome(); g.ui.minigame = new AwayBoard(g, l, 9.3); break;
                }
                case "xom-0": case "xom-1": case "xom-2": case "xom-3": case "xom-4": case "xoml-0": case "xoml-1": case "xoml-2": case "xoml-3": case "xoml-4": // xom: xong hết 5 món; xoml: thợ đang làm
                {
                    float gh = g.Hour; At(g, gh); Level.lv = 40; g.LeaveHome(); int xm = scene[scene.Length - 1] - '0'; Xom.Test(g, xm, "*", scene[3] == 'l' ? 1 : 2);
                    g.SwitchMap(xm, 1); g.mapTitleT = 0; g.orders.offers.Clear();
                    var pk = g.world.blocks.Find(b => b.park);
                    g.P.x = (pk.ox + 9) * World.T; g.P.y = (pk.oy + 9.5f) * World.T; g.P.sp = 0; g.SnapCamera();
                    break;
                }
                case "xom-board":
                    At(g, 10f); Level.lv = 3; g.money = 640000; g.LeaveHome(); g.SwitchMap(0, 1); g.mapTitleT = 0;
                    Xom.Test(g, 0, "den", 2); Xom.Test(g, 0, "hoa", 1); Xom.TestGive(0, "doc", 460000); Xom.TestGive(0, "choi", 120000); Xom.Open(g, 0); break;
                case "quen-book": case "phone-soon": case "phone-album2":
                {
                    At(g, 10f); foreach (var k in new[] { "del", "gs_serve", "fish_total", "photos", "metro_rides" }) Life.Set(k, 5); Life.Set("pot_w", g.day);
                    Xom.Test(g, 1, "den", 1); for (int i = 0; i < 6; i++) Life.Set("qn:" + Quen.All[i].id, 1); Life.Set("qq", 1); Town.furn.Add("cay-canh");
                    if (scene == "quen-book") QuenBook.Open(g); else { g.EnterHome(); g.ui.phoneOpen = true; PhoneUI.app = scene == "phone-soon" ? PhoneUI.TODAY : PhoneUI.ALBUM; }
                    break;
                }
                case "rt-sleep2": At(g, 21f); Town.furn.Add("giuong"); Life.Set("pot_w", g.day); Xom.Test(g, 1, "nuoc", 1); g.EnterHome(); g.Sleep(false); break;
                case "bench": // Bến Mới: ngồi nghỉ ghế đá công viên
                {
                    At(g, 17.5f); Needs.hp = 60;
                    var bs = Food.stops.Find(z => z.kind == "bench");
                    if (bs != null) { g.P.x = bs.pos.x; g.P.y = bs.pos.y + 4; g.P.sp = 0; g.SnapCamera(); Food.Enter(g, bs); }
                    break;
                }
                case "station-solid": // ga Sao Mai: chạy thẳng lên từ cửa, phải bị chặn
                {
                    At(g, 10f); Level.lv = 40; g.SwitchMap(4, 1); g.mapTitleT = 0;
                    var st = g.world.named["ga_sao_mai"];
                    g.P.x = st.door.x; g.P.y = st.door.y + 10; g.P.sp = 0; g.SnapCamera();
                    bool mid = g.world.HitsAt(st.door.x, st.bottom - 30, 5.5f), door = g.world.HitsAt(st.door.x, st.door.y + 6, 5.5f);
                    g.ui.Toast("giữa ga chặn: " + mid + " · cửa trống: " + !door);
                    break;
                }
                case "manners": // đo xe cộ có nhường người chơi không (Traffic.Manners), kết quả ra file .txt
                case "jam": // đo kẹt xe: để phố chạy một lúc (SHOT_EXTRA="-shotframe N"), báo số lần xe kẹt quá 6 giây
                    At(g, 10f); Traffic.jams = 0;
                    break;
                case "bag-fish": // túi đồ: mỗi loại cá câu một ô, hình cá mới
                {
                    At(g, 10f); Bag.slots = 16;
                    foreach (var (id, k) in new[] { ("ca-ro", 3), ("ca-loc", 1), ("ca-tra", 2), ("ca-tre", 1), ("tom-cang", 2), ("ca-nuc", 4), ("ca-hong", 1), ("ca-diec", 2), ("ca-me", 1), ("ca", 1) }) Bag.n[Bag.Find(id)] = k;
                    Bag.Open(g);
                    break;
                }
                case "gacha": // máy trứng nhựa ga Sao Mai: đứng trước máy, quay 1 lượt
                case "gachabook": // sổ trứng nhựa đã có vài món
                {
                    At(g, 10f); Level.lv = 40; g.money = 500000; g.SwitchMap(4, 1); g.mapTitleT = 0;
                    var gcs = Food.stops.Find(z => z.kind == "gacha");
                    if (gcs != null) { g.P.x = gcs.pos.x; g.P.y = gcs.pos.y + 6; g.P.sp = 0; g.SnapCamera(); }
                    if (scene == "gacha") { if (gcs != null) Food.Enter(g, gcs); }
                    else { foreach (var id in new[] { "bear", "wbear_pink", "car_red", "globe", "cup", "ball", "bear_red" }) Life.Add("gc:" + id); Life.Add("gc:bear"); Gacha.Open(g); }
                    break;
                }
                case "vend": // máy bán nước ga Sao Mai: đứng trước máy, mua 1 lon
                {
                    At(g, 10f); Level.lv = 40; g.money = 500000; g.SwitchMap(4, 1); g.mapTitleT = 0;
                    var vs = Food.stops.Find(z => z.kind == "vend");
                    if (vs != null) { g.P.x = vs.pos.x; g.P.y = vs.pos.y + 6; g.P.sp = 0; g.SnapCamera(); Food.Enter(g, vs); }
                    break;
                }
                case "race5":
                    At(g, 16f); Level.lv = 40; g.SwitchMap(4, 1); g.mapTitleT = 0; Race.Test(g, true, 2, 40);
                    break;
                case "race6": // bản 1.7: đua đêm với shipper ma Tư Đèn
                    At(g, 21f); Level.lv = 40; g.SwitchMap(5, 1); g.mapTitleT = 0; Race.Test(g, true, 2, 40);
                    break;
                case "arrows": // nhận 2 đơn: mũi tên chỉ đường quanh người chơi
                    At(g, 10f); g.orders.Accept(0); g.orders.Accept(0);
                    break;
                case "race-booth": // Bến Mới: đứng ở trạm đăng ký đường đua, bấm vào
                case "race":       // đang chạy tính giờ
                case "race-duel":  // thị trấn, đấu với Tí Bốc Đầu
                case "race-paint": // gara: ô sơn xe, đang xem thử Vàng 24K
                case "race-records":
                {
                    At(g, 16f); g.money = 3000000;
                    if (scene == "race-duel" || scene == "race-paint") g.SwitchMap(Maps.TOWN, 1);
                    var st = Food.stops.Find(z => z.kind == "race");
                    if (scene == "race-booth" && st != null) { g.P.x = st.pos.x; g.P.y = st.pos.y + 4; g.P.sp = 0; g.SnapCamera(); Race.Booth(g); }
                    if (scene == "race") Race.Test(g, false, 3, 0);
                    if (scene == "race-duel") Race.Test(g, true, 2, 40);
                    if (scene == "race-records") { Life.Set("rc_best:ben_moi", 7123); Life.Set("rc_medal:ben_moi", 2); Life.Set("rc_win:hoi_pho", 1); Race.Own("cam"); g.ui.Open(Race.Records()); }
                    if (scene == "race-paint")
                    {
                        Race.Own("cam"); Race.Own("vang"); Race.SetPaint(g, 5); Upgrades.lv[0] = 2; g.P.Reskin();
                        var gs0 = Food.stops.Find(z => z.kind == "garage");
                        if (gs0 != null) { g.P.x = gs0.pos.x; g.P.y = gs0.pos.y + 6; g.P.sp = 0; }
                        Town.garageTab = 1; Town.Garage(g);
                        if (g.ui.minigame is GridShop gsh) gsh.Select(it => it.tag is PaintDef pd && pd.id == "vang");
                    }
                    break;
                }
                case "room-furn":
                    At(g, 20f); Needs.full = 62; Needs.hp = 88; Kitchen.boxLv = 2;
                    foreach (var f in new[] { "giuong", "quat", "ban-ghe", "lich", "tranh", "poster", "long-den", "cay-canh", "den", "tham", "bep-doi" }) Town.furn.Add(f);
                    Wear(g, 3, 3, 3);
                    g.EnterHome();
                    break;
                case "room-bowl":      // mèo đói, tô đầy: chụp lúc đang ăn (đợi vài giây)
                case "room-bowl-ask":
                    At(g, 12f); foreach (var f in new[] { "giuong", "meo-muop", "meo-sushi", "meo-boss" }) Town.furn.Add(f);
                    if (scene == "room-bowl") { Bag.n[Bag.Find("hat-meo")] = 24; Bag.n[Bag.Find("pate")] = 3; Bag.n[Bag.Find("ca-ro")] = 2; }
                    g.EnterHome(); g.home.TestAt(336, 250); g.home.StartFeed();
                    if (scene == "room-bowl") RoomCats.Feed(g, "sushi", Bag.Find("pate"));
                    break;
                case "selftest": SelfTest(g); break;
                case "selftest2": SelfTest2(g); break;
                case "selftest3": Test21.Run(g); break; // bản 2.1
                case string st4 when st4.StartsWith("selftest4"): Test22.Go(g, st4.Length > 10 ? st4.Substring(10) : ""); break; // bản 2.1 đợt 2: đồ xài được
                case string pho when pho.StartsWith("pho-"): // pho-<số map>-<x>-<y>: đứng ở một chỗ trên map (px), soi cảnh vật ngày đêm
                {
                    var pa = pho.Split('-'); g.weather.planned = false; g.weather.rain = 0; g.SwitchMap(int.Parse(pa[1]), 1); g.P.x = int.Parse(pa[2]); g.P.y = int.Parse(pa[3]); g.P.a = 0; g.P.sp = 0; g.fade = 0; g.mapTitleT = 0; if (pa.Length > 4 && pa[4] == "bo") { g.P.ToggleBike(); g.P.x += 22; } g.SnapCamera(); break; // thêm "-bo": xuống xe đi bộ
                }
                case string st6 when st6.StartsWith("selftest6"): Test24.Go(g, st6.Length > 10 ? st6.Substring(10) : ""); break; // bản 2.1 đợt 5: Bãi Sông Lau, các map
                case string va when va.StartsWith("va-"): TestVa.Scene(g, va); break;
                case string s10 when s10.StartsWith("selftest10"): TestVa.Go(g, s10.Length > 11 ? s10.Substring(11) : ""); break; // việc cuối ngày ở bản giờ thật: vé số, âm tiền, màn kết (TestVa.cs)
                case string st9 when st9.StartsWith("selftest9"): TestLe.Go(g, st9.Length > 10 ? st9.Substring(10) : ""); break; // lễ mỗi tháng (Le.cs)
                case string le when le.StartsWith("le-"): TestLe.Scene(g, le); break; // chụp mùa lễ (TestLe.cs)
                case "selftest8": Test25.Rest(g); break; // bản 2.1.1: nằm giường hết buồn ngủ
                case string ng when ng.StartsWith("ngu-") || ng.StartsWith("moi-"): Test25.SleepScene(g, ng); break;
                case string st7 when st7.StartsWith("selftest7"): Test25.Go(g, st7.Length > 10 ? st7.Substring(10) : ""); break; // bản 2.1.1: nhà hàng xóm
                case string nh when nh.StartsWith("nha-"): Test25.Scene(g, nh); break;
                case string st5 when st5.StartsWith("selftest5"): Test23.Go(g, st5.Length > 10 ? st5.Substring(10) : ""); break; // bản 2.1 đợt 4: sân thượng
                case string m22 when m22.StartsWith("m22-"): Test22.Scene(g, m22); break;
                case string m23 when m23.StartsWith("m23-"): Test23.Scene(g, m23); break;
                case string m21 when m21.StartsWith("m21-"): Test21.Scene(g, m21); break;
                case "cat-lost": case "cat-lost-near": case "cat-lost-meet": case "cat-lost-back": Test21.LostScene(g, scene); break;
                case "street": case "street-new": // Phố của tôi: người chơi lâu / mới chơi
                    if (scene == "street")
                    {
                        foreach (var f in Town.Furn) if (f.x % 3 != 0 || f.price > 0) Town.furn.Add(f.id); foreach (var gk in Guests.All) if (gk.w >= 9) Life.Set("gs:" + gk.key, 4);
                        foreach (var fr in Friends.All) g.story.rel[fr.key] = 70; foreach (var r in Kitchen.recipes) if (r.id.Length % 3 != 0) Kitchen.known.Add(r.id);
                        Xom.Test(g, 0, "den,hoa,doc,choi,nuoc", 2); Xom.Test(g, 1, "den,hoa", 2); Life.Set("del", 412); foreach (var k in Shells.Kinds) if (k.id.Length % 2 == 0) Life.Set("sh:" + k.id, 1);
                    }
                    g.EnterHome(); g.ui.modal = null; StreetBook.Open(g); break;
                case string so when so.StartsWith("solar-"): // solar-<đã bấm qua mấy hộp thoại>: pháo bông 31/12 (CLK=2026-12-31T20:00 GH=20)
                {
                    int sn = int.Parse(so.Substring(6)); foreach (var gk in new[] { "sau", "bena", "duy", "my", "ut", "tit" }) if (sn < 50) Life.Set("gs:" + gk, 2);
                    g.EnterHome(); if (sn == 99) break; // 99: chờ Dì Nga rủ
                    FestScene.Play(g, FestScene.SOLAR); if (g.ui.minigame is FestScene sv) sv.Test(sn % 50, sn == 48 ? 200 : 2.5f);
                    g.fade = 0; break;
                }
                case "crate-edit": case "crate-open": case "crate-empty": case "crate-hold": // thùng đồ trong Kê đồ
                    At(g, 10f); foreach (var f in Town.Furn) if (f.box == 0 && f.bed != 1 && !f.id.StartsWith("meo-")) Town.furn.Add(f.id);
                    Kitchen.boxLv = 2; g.EnterHome(); g.home.edit = true;
                    if (scene != "crate-empty") foreach (var k in new[] { "cay-thong", "gau-bong", "dau-bi", "ma-treo", "cau-doi", "vong-noel", "den-ca-chep", "vac-xanh", "den-bi-ngo-lon", "cay-mai", "trong", "van-truot", "den-cay", "moc-ao", "robot-tit", "dia-cau", "linh-go", "hu-dua", "ban-tra", "loa-keo" }) Room.Store(k);
                    g.home.Refresh();
                    if (scene == "crate-open" || scene == "crate-empty") CrateScreen.Open(g);
                    if (scene == "crate-hold") g.home.TestMove("cup-dai-ca", 420, 320, false);
                    break;
                case "reload": // mở lại game từ đầu: phố trong Awake dựng lúc chưa có bản lưu, nạp xong phải có công viên đã góp, mèo đã nuôi không còn ngoài phố
                {
                    At(g, 10f); Level.lv = 6; Xom.Test(g, 1, "*", 2); int want = Xom.Props;
                    var cd = Array.Find(Cats.All, z => z.map == Maps.All[1].id); Town.furn.Add("meo-" + cd.id);
                    string js = JsonUtility.ToJson(Save.Make(g));
                    g.ui.modal = null; g.ui.minigame = null; Life.Reset(); Town.Reset(); g.SwitchMap(Maps.FIRST, 0);
                    Debug.Log("TEST do luc chua nap: cong vien " + Xom.Props + " mon, " + cd.id + " ngoai pho: " + Cats.Street(cd.id));
                    g.StartContinue(JsonUtility.FromJson<SaveData>(js));
                    Debug.Log("TEST " + (want > 5 && Xom.Props == want ? "dat " : "HONG ") + "mo lai game: cong vien da gop con nguyen (" + Xom.Props + "/" + want + ")");
                    Debug.Log("TEST " + (!Cats.Street(cd.id) ? "dat " : "HONG ") + "mo lai game: " + cd.id + " da ve nha thi khong con ngoai pho");
                    g.ui.minigame = null; g.ui.modal = null; g.LeaveHome(); Block pk = Season.Park(g.world); g.P.x = (pk.ox + 9) * World.T; g.P.y = (pk.oy + 9) * World.T;
                    break;
                }
                case "resume-road": case "resume-room": // điện thoại: app sống ngầm 9 tiếng rồi mở lại
                {
                    At(g, 10f); Life.Set("gs:nga", 1); Xom.Test(g, 1, "nuoc", 1); bool road = scene == "resume-road";
                    if (!road) g.EnterHome(); else { g.orders.offers.Clear(); g.orders.offers.Add(g.orders.NewOffer()); g.orders.Accept(0); }
                    g.ui.modal = null; g.ui.minigame = null;
                    var p0 = new Vector2(g.P.x, g.P.y); int n0 = g.orders.active.Count, d0 = g.day, pr = Xom.Props;
                    g.TestResume(.5f); Debug.Log("TEST " + (g.ui.minigame == null ? "dat " : "HONG ") + "an app nua tieng: khong co bang");
                    g.TestResume(9);
                    Debug.Log("TEST " + (g.ui.minigame is AwayBoard ? "dat " : "HONG ") + "app song ngam 9 tieng: co bang di vang");
                    Debug.Log("TEST " + (n0 == g.orders.active.Count && n0 == (road ? 1 : 0) && (p0 - new Vector2(g.P.x, g.P.y)).magnitude < 1 && (g.home != null) != road ? "dat " : "HONG ") + "don dang cho con nguyen (" + n0 + "), dung nguyen cho, ngay " + d0 + " -> " + g.day);
                    Debug.Log("TEST " + (Xom.State(1, Array.Find(Xom.All, z => z.id == "nuoc")) == 2 ? "dat " : "HONG ") + "dai nuoc lam xong trong luc vang, cong vien dung lai (" + pr + " -> " + Xom.Props + " mon)");
                    var bd = g.ui.minigame; int v0 = Guests.Visits; g.TestSleep(1); int v1 = Guests.Visits; g.TestSleep(6);
                    Debug.Log("TEST " + (v1 == v0 && Guests.Visits > v0 ? "dat " : "HONG ") + "gap laptop 1 tieng khong tinh, 6 tieng van tinh la di vang (" + v0 + " -> " + v1 + " -> " + Guests.Visits + ")"); g.ui.minigame = bd;
                    break;
                }
                case "late": // mở game lúc quá nửa đêm giờ phố thì không bị trừ sức, thức thật thì vẫn trừ; đứng mép thảm vẫn có nút ra ngoài
                {
                    At(g, 10f); g.EnterHome();
                    void Clr() { g.ui.modal = null; g.ui.minigame = null; }
                    void To(float hh) { RealTime.offsetH += RealTime.MinutesUntil(hh) / 60.0; Clr(); g.TestSleep(0); Clr(); Needs.hp = 90; Needs.full = 80; }
                    int Lost() { float hp0 = Needs.hp; Needs.Update(g, .02f, false); return Mathf.RoundToInt(hp0 - Needs.hp); }
                    To(23.5f); int l0 = Lost(); for (int q = 0; q < 3; q++) { g.TestSleep(.07f); Clr(); } int l1 = Lost(), l2 = Lost();
                    Debug.Log("TEST " + (l0 == 0 && l1 == 8 && l2 == 0 && g.Hour >= 24 ? "dat " : "HONG ") + "thuc that qua nua dem: tru 8, mot lan (" + l0 + "," + l1 + "," + l2 + " luc " + g.Hour.ToString("0.0") + ")");
                    To(12); To(23.5f); g.TestSleep(1); Clr(); l0 = Lost();
                    Debug.Log("TEST " + (l0 == 0 && g.Hour >= 24 ? "dat " : "HONG ") + "gap may 1 tieng, mo lai qua nua dem: khong tru (" + l0 + " luc " + g.Hour.ToString("0.0") + ")");
                    To(12); g.TestResume((RealTime.MinutesUntil(25.5f) + (float)RealTime.CYCLE_MIN) / 60f); Clr(); g.TestSleep(0); Clr(); l0 = Lost();
                    Debug.Log("TEST " + (l0 == 0 && g.Hour >= 24 ? "dat " : "HONG ") + "vang hon mot ngay pho, mo lai qua nua dem: khong tru (" + l0 + " luc " + g.Hour.ToString("0.0") + ")");
                    To(12); To(23.5f); for (int q = 0; q < 3; q++) { g.TestSleep(.07f); Clr(); } l0 = Lost();
                    Debug.Log("TEST " + (l0 == 8 ? "dat " : "HONG ") + "dem sau thuc nua thi van tru (" + l0 + ")");
                    string v1s = g.home.TestVerb(290, 304), v2s = g.home.TestVerb(382, 304), v3s = g.home.TestVerb(336, 304), v4s = g.home.TestVerb(336, 240);
                    Debug.Log("TEST " + (v3s != null && v1s == v3s && v2s == v3s && v4s != v3s ? "dat " : "HONG ") + "nut ra ngoai o hai mep tham (" + v1s + " | " + v3s + " | " + v2s + " | xa cua: " + v4s + ")");
                    g.home.TestVerb(290, 304);
                    break;
                }
                case "pause-rt": At(g, 10f); g.ui.minigame = new PauseMenu(g); break;
                case "test20": At(g, 12f); g.EnterHome(); TestMenu20.RunAll(g); break;
                case "test22": At(g, 12f); g.EnterHome(); TestMenu22.RunAll(g); break;
                case "test22-menu": At(g, 12f); g.ui.minigame = new TestMenu22(g); break;
                case "test23": At(g, 12f); g.EnterHome(); TestMenu23.RunAll(g); break;
                case "test25": At(g, 12f); g.EnterHome(); TestMenu25.RunAll(g); break;
                case "test25-menu": At(g, 12f); g.ui.minigame = new TestMenu25(g); break;
                case "test23-menu": At(g, 12f); g.ui.minigame = new TestMenu23(g); break;
                case "test20-menu": At(g, 12f); g.ui.minigame = new TestMenu20(g); break;
                case "dump-21": // ghi ra một bản lưu có đủ đồ của 2.1 (bốn phòng đầy đồ, tranh, cá, cây, sao, thư, câu anh Chín...); lần sau nạp bằng filesave -saveso
                    At(g, 10f); Level.lv = 6; g.day = 40; TestMenu23.Everything(g); System.IO.File.WriteAllText(file + ".json", JsonUtility.ToJson(Save.Make(g))); Debug.Log("TEST do ghi " + Town.furn.Count + " mon"); break;
                case "dump-rich": // ghi ra một bản lưu có đủ đồ mới của 2.0; lần chạy sau nạp bằng filesave / filesave-park, y như người chơi tắt máy mở lại
                {
                    At(g, 10f); Level.lv = 6; g.money = 3210000;
                    Xom.Test(g, 1, "*", 2); Xom.Test(g, 0, "den,hoa", 2); Xom.Test(g, 2, "doc", 1);
                    foreach (var f in new[] { "giuong", "ban-ghe", "quat", "cay-canh", "tham", "meo-mun", "meo-muop" }) Town.furn.Add(f);
                    Room.Store("quat"); Life.Set("gs:nga", 3); Life.Set("gs:duy", 2); Guests.Test(g, "sau");
                    foreach (var it in Quen.Next(5)) Life.Set("qn:" + it.id, 1);
                    PhoneUI.Say("Dì Nga", "Tin nhắn thử còn lưu");
                    System.IO.File.WriteAllText(file + ".json", JsonUtility.ToJson(Save.Make(g))); Debug.Log("TEST do ghi: cong vien " + Xom.Props + " mon, so " + Quen.Count);
                    break;
                }
                case "filesave-park": // như filesave, rồi ra công viên coi
                case "filesave": // -savefile <json>: nạp thử một bản lưu cũ
                case "realsave": // nạp thử đúng bản lưu đang có trên máy (chỉ đọc), chép ra file .json cạnh ảnh
                {
                    var av = Environment.GetCommandLineArgs(); int si = Array.IndexOf(av, "-savefile");
                    var sd = scene != "realsave" ? JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(av[si + 1])) : Save.Read();
                    if (sd == null) { Debug.Log("TEST HONG khong co ban luu"); break; }
                    if (scene == "realsave") System.IO.File.WriteAllText(file + ".json", JsonUtility.ToJson(sd));
                    int gm = sd.money, gl = sd.lv, gd = sd.day; string lf = string.Join("|", sd.life ?? new System.Collections.Generic.List<string>());
                    g.StartContinue(sd);
                    var ot = Save.Make(g);
                    Debug.Log("TEST " + (ot.money == gm && ot.lv == gl ? "dat " : "HONG ") + "ban luu cu: tien, cap giu nguyen (ngay " + gd + " -> " + g.day + ", cap " + gl + ")");
                    // so từng ô của bản lưu: trước khi nạp với sau khi nạp (khác vì giờ trôi qua thì bình thường, mất đồ thì không)
                    if (Array.IndexOf(av, "-saveso") >= 0) { var goc = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(av[si + 1])); foreach (var fi in typeof(SaveData).GetFields()) { if (fi.GetValue(goc) is System.Collections.Generic.List<string> a0 && fi.GetValue(ot) is System.Collections.Generic.List<string> b0) { var mat = a0.FindAll(z => !b0.Contains(z)); var them = b0.FindAll(z => !a0.Contains(z)); if (mat.Count + them.Count > 0) Debug.Log("TEST khac " + fi.Name + ": mat " + mat.Count + " [" + string.Join(" ; ", mat.GetRange(0, Mathf.Min(40, mat.Count))) + "] them " + them.Count + " [" + string.Join(" ; ", them.GetRange(0, Mathf.Min(40, them.Count))) + "]"); else Debug.Log("TEST giong " + fi.Name + " " + a0.Count); } else if (fi.FieldType != typeof(int[]) && !Equals(fi.GetValue(goc), fi.GetValue(ot))) Debug.Log("TEST khac " + fi.Name + ": " + fi.GetValue(goc) + " -> " + fi.GetValue(ot)); } }
                    int lost = 0; foreach (var s0 in lf.Split('|')) if (s0 != "" && !ot.life.Exists(z => z.Split('=')[0] == s0.Split('=')[0])) lost++;
                    Debug.Log("TEST " + (lost == 0 ? "dat " : "HONG ") + "ban luu cu: khong mat so dem nao (" + lost + ")");
                    var outs = new System.Collections.Generic.List<string>(); foreach (var z in Cats.All) if (Cats.Home(z) && Cats.Street(z.id)) outs.Add(z.id);
                    Debug.Log("TEST " + (outs.Count == 0 ? "dat " : "HONG ") + "meo da nuoi khong con ngoai pho " + string.Join(",", outs));
                    Debug.Log("TEST do nap: map " + Maps.cur + ", cong vien " + Xom.Props + " mon, xong " + Xom.DoneCount + ", khach " + (Guests.Now?.name ?? "-") + ", da gap " + Guests.Met + ", thung do " + Room.Crate().Count + ", so " + Quen.Count + ", tin " + (ot.mail == null ? 0 : ot.mail.Count));
                    if (scene == "filesave-park") { g.ui.minigame = null; g.ui.modal = null; g.LeaveHome(); Block pk = Season.Park(g.world); g.P.x = (pk.ox + 9) * World.T; g.P.y = (pk.oy + 9) * World.T; }
                    break;
                }
                case "cat-menu-feed":
                    At(g, 12f); foreach (var f in new[] { "giuong", "meo-muop", "meo-sushi", "meo-boss" }) Town.furn.Add(f);
                    Bag.n[Bag.Find("hat-meo")] = 24; Bag.n[Bag.Find("pate")] = 3; g.EnterHome(); CatPet.Menu(g, "boss");
                    break;
                case "qty-shop": case "qty-sell": case "qty-bag": case "qty-market": // mua, bán nhiều cái; túi có chồng hơn 99
                    At(g, scene == "qty-market" ? 7.5f : 10f); g.money = 2000000; Bag.slots = 18; Town.furn.Add("meo-muop"); Town.furn.Add("meo-boss");
                    Bag.n[Bag.Find("hat-meo")] = 150; Bag.n[Bag.Find("migoi")] = 7; Bag.n[Bag.Find("ve-chai")] = 230;
                    Kitchen.dishes.Add(new Dish { rid = "thit-kho", q = 2, day = g.day, n = 104 });
                    if (scene == "qty-bag") GridShop.OpenBag(g); else if (scene == "qty-market") Kitchen.Market(g); else Food.Menu(g, Food.places["parcel"]);
                    if (g.ui.minigame is GridShop qs) { if (scene == "qty-shop") qs.Select(z => z.icon == "hat-meo"); if (scene == "qty-sell") qs.ShotSell(3); if (scene != "qty-bag") qs.ShotQty(scene == "qty-market" ? 4 : 25); }
                    break;
                case "room-edit":      // đang cầm cái giường
                case "room-edit-put":  // đã dời giường, tủ, rồi thử một chỗ chắn cửa (phải bị từ chối)
                    At(g, 20f); Needs.full = 62; Needs.hp = 88;
                    foreach (var f in new[] { "giuong", "quat", "ban-ghe", "cay-canh", "tham", "meo-muop", "meo-sushi", "meo-mun" }) Town.furn.Add(f);
                    g.EnterHome();
                    if (scene == "room-edit") g.home.TestMove("giuong", 320, 250, false);
                    else
                        foreach (var (k, tx, ty) in new[] { ("giuong", 480, 250), (Room.BOX, 200, 230), ("ban-ghe", 336, 300), ("giuong", 336, 320) })
                            Debug.Log("KE DO " + k + " " + tx + "," + ty + " -> " + (g.home.TestMove(k, tx, ty, true) ?? "duoc"));
                    break;
                case "home-pot": // chậu cây đã nở, đứng cạnh chậu
                case "home-pot0":
                    At(g, 9f); Needs.full = 80; Needs.hp = 90;
                    if (scene == "home-pot") { Life.Set("pot_st", 3); Life.Set("pot_c", 5); } else { Life.Set("pot_st", 1); }
                    g.EnterHome();
                    g.home.TestAt(292, 144);
                    break;
                case "bridge-open": // cấp 10, đang chạy trên cầu
                    At(g, 10f); Level.lv = 10;
                    g.P.x = World.WPX + 30; g.P.y = g.world.ExitY0 + 44; g.P.a = 0; g.P.sp = 0;
                    break;
                case "bridge": // rìa phải map 1, cầu còn rào (cấp 1)
                case "cross":  // cấp 10, chạy qua cầu sang Xóm Hẻm Rối
                    At(g, 10f);
                    if (scene == "cross") Level.lv = 10;
                    g.P.x = World.WPX - 70; g.P.y = g.world.ExitY0 + 44; g.P.a = 0; g.P.sp = 0;
                    break;
                case "rent":
                    At(g, 10f); Level.lv = 10; g.money = 800000;
                    g.SwitchMap(2, -1);
                    g.P.x = g.world.rent.door.x; g.P.y = g.world.rent.door.y; g.P.sp = 0;
                    g.RentRoom();
                    break;
                case "walk": // xe Exciter dựng bên đường, shipper áo đỏ mũ vàng đi bộ ra xa
                case "ride": // cùng bộ đồ, đang chạy xe
                    At(g, 10f);
                    Upgrades.lv[0] = 2; Wear(g, 1, 4, 3);
                    g.LeaveHome();
                    g.P.y += 30; g.P.a = 0;
                    if (scene == "walk") { g.P.ToggleBike(); g.P.x += 26; g.P.y += 6; }
                    Debug.Log("[shot] cầu phải (cấp 1) chặn: " + g.world.HitsWorld(World.WPX + 50, g.world.ExitY0 + 44, 0));
                    break;
                case "river":      // Bãi Sông Lau: rau chín, luống đang lên, lờ chờ thu
                case "river-fish": // đang câu, cá cắn
                case "river-exit": // đầu đường đất, mũi tên về phố
                case "river-junk": // bãi phế liệu, người đi sau đồ vật
                    At(g, 9.5f);
                    { var ly = RiverScene.Lay; SongLau.Fit(ly.beds.Count, ly.trees.Count, ly.traps.Count); }
                    SongLau.rod = 1; SongLau.trap = 2;
                    SongLau.trapDay[0] = 0; SongLau.trapDay[1] = 1;
                    SongLau.bedDay[2] = 0; SongLau.bedDay[4] = 1;
                    Wear(g, 1, 4, 0);
                    g.EnterRiver();
                    if (RiverScene.Lay.one == 1) { if (scene == "river") g.river.TestAt(600, 560); else if (scene == "river-exit") g.river.TestAt(724, 90); else if (scene == "river-junk") g.river.TestAt(1000, 330); else g.river.TestBite(); }
                    else if (scene == "river") g.river.TestAt(332, 500); else if (scene == "river-exit") g.river.TestAt(724, 90); else if (scene == "river-junk") g.river.TestAt(1000, 380); else g.river.TestBite();
                    for (int i = 12; i < 30; i += 3) SongLau.bedDay[i] = 1; // vài ô mới hái: mầm
                    break;
                case string tc when tc.StartsWith("toancanh"): // chụp cả map thành một tấm (toancanh0..7), để soi bố cục
                    At(g, 10f); Level.lv = 40; g.LeaveHome(); { int mi = tc[8] - '0'; if (Maps.All[mi].noel) g.day = Season.XM * Season.MONTH + 5; if (Maps.All[mi].camp) g.day = 14; g.SwitchMap(mi, 1); } g.mapTitleT = 0; break;
                case "s21-cong": case "s21-vuon": case "s21-phelieu": case "s21-nha": case "s21-cau": case "s21-bo": case "s21-trau": case "s21-noi": case "s21-ngoi": case "s21-ghe": case "s21-bang": case "s21-cu": case "s21-vo": case "s21-mua": // Bãi Sông Lau dựng lại (Song21.cs), giờ theo -gamehour
                    { var ly = RiverScene.Lay; SongLau.Fit(ly.beds.Count, ly.trees.Count, ly.traps.Count); }
                    SongLau.rod = 1; SongLau.trap = 2; SongLau.trapDay[0] = 0; SongLau.trapDay[1] = 1; SongLau.bedDay[2] = 0; SongLau.bedDay[4] = 1; Wear(g, 1, 4, 0);
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mua") >= 0) g.weather.ForceStorm(); else { g.weather.planned = false; g.weather.rain = 0; }
                    if (scene == "s21-cu") { SongLau.loot.Clear(); for (int i = 0; i < 12; i++) SongLau.loot.Add(new SongLau.Loot { id = "ve-chai", x = 1500 - i * 40, y = 900 + i * 25 }); SongLau.lootClock = g.day * 24 + g.Hour; }
                    g.EnterRiver(); g.river.Test21(scene.Substring(4)); g.fade = 0;
                    for (int i = 12; i < 30; i += 3) SongLau.bedDay[i] = 1;
                    break;
                case "fish-sea":   // câu ở bãi biển Biển Hạnh Phúc: cá cắn
                case "fish-catch": // vừa kéo lên: giơ cá + thẻ "Mới!"
                case "fish-lake":  // đầu cầu ván Hồ Trăng Rằm, đêm rằm
                case "fish-cast":  // đang quăng (khung giữa)
                {
                    bool lake = scene == "fish-lake";
                    At(g, lake ? 20f : 9.5f); Level.lv = 40; g.LeaveHome();
                    SongLau.rod = 2; Wear(g, 1, 4, 0);
                    if (lake) for (g.day = 2; g.day < 400 && !HoTrang.Open(g); g.day++) { } // ngày đầu tiên hồ mở (rằm / Trung Thu)
                    g.SwitchMap(Array.FindIndex(Maps.All, m => m.id == (lake ? "ho_trang_ram" : "nuoc_len")), 1); g.mapTitleT = 0;
                    var st = Food.stops.Find(z => z.kind == "fish");
                    if (st == null) { Debug.Log("[shot] không thấy chỗ câu"); break; }
                    g.P.x = st.pos.x; g.P.y = st.pos.y;
                    WorldFish.Start(g, st.id); g.SnapCamera();
                    if (WorldFish.rod == null) { Debug.Log("[shot] không vào câu được: hồ mở? " + HoTrang.Open(g) + " mùa " + Season.Now); break; }
                    if (scene == "fish-catch") WorldFish.rod.TestCatch(g, "ca-hong");
                    else if (scene == "fish-cast") WorldFish.rod.TestCast();
                    else WorldFish.rod.TestBite();
                    break;
                }
                case "fish-book":
                    At(g, 10f);
                    foreach (var (id, n, cm) in new[] { ("ca-ro", 12, 18), ("ca-tra", 4, 61), ("ca-loc", 2, 74), ("tom-cang", 5, 22), ("ca-nuc", 7, 21), ("ca-hong", 1, 44), ("muc", 2, 33), ("rua-bien", 1, 80), ("ca-diec", 3, 15) })
                    { Life.Set("fish:" + id, n); Life.Set("fishcm:" + id, cm); }
                    g.ui.minigame = new FishBookScreen(g);
                    break;
                case "river-entry": // cuối đường mép dưới Bến Mới
                    At(g, 10f);
                    g.EnterRiver(); g.LeaveRiver();
                    break;
                case "tools":
                case "buyback":
                    At(g, 10f); g.money = 3000000;
                    g.SwitchMap(Maps.TOWN, 1);
                    foreach (var (id, k) in new[] { ("ca-loc", 2), ("ve-chai", 7), ("day-dong", 1), ("tom", 2), ("xoai", 3) }) Bag.n[Bag.Find(id)] = k;
                    if (scene == "tools") SongLau.ToolShop(g); else SongLau.Buyback(g);
                    break;
                case "friends":    // trang Hàng xóm
                case "visit":      // ghé nhà Bà Tư
                    At(g, 10f); g.day = 12;
                    Life.Set("fr:ba_tu", 1); Life.Set("fr:be_na", 1); Life.Set("fr:chu_nam_ga", 1);
                    g.story.rel["ba_tu"] = 46; g.story.rel["be_na"] = 62; g.story.rel["chu_nam_ga"] = 15;
                    Food.Init(g.world);
                    if (scene == "friends") g.ui.minigame = new FriendsScreen(g);
                    else
                    {
                        var fs = Food.stops.Find(z => z.kind == "friend");
                        g.P.x = fs.pos.x; g.P.y = fs.pos.y + 6; g.P.sp = 0;
                        Friends.Visit(g, fs.id);
                    }
                    break;
                case "dance": g.ui.minigame = new DanceTrend(_ => { }); break;
                case "fire": g.ui.minigame = new FireHose(_ => { }); break;
                case "brick": g.ui.minigame = new BrickStack((a, b) => { }); break;
                case "blind":
                    g.money = 900000; foreach (var t in new[] { "tm-ech", "tm-cam", "tm-vang" }) Life.Set(t, 1);
                    g.ui.minigame = new BlindBox(g); g.ui.minigame.Key(-2); g.ui.minigame.Key(-2);
                    break;
                case "calendar":
                    At(g, 9f); g.day = 23; g.money = 3000000; Town.furn.Add("lich"); Rent.Due = 28; g.EnterHome(); Rent.Calendar(g);
                    break;
                case "knock":
                    At(g, 6.2f); g.day = 28; g.money = 3000000; Rent.Due = 28; g.EnterHome(); Rent.Morning(g);
                    break;
                case "levelup":
                    At(g, 9f); g.LeaveHome(); g.P.y += 30; Level.lv = 4; Level.Add(g, 150);
                    break;
                case "room-gifts":
                    At(g, 10f); Kitchen.boxLv = 2;
                    foreach (var f in Town.Furn) if (f.box == 0 && f.id != "nem") Town.furn.Add(f.id);
                    g.EnterHome();
                    break;
                case "mail":
                    At(g, 10f); g.SwitchMap(2, 1); MailRun.Begin(g); g.P.x = MailRun.Target.x - 60; g.P.y = MailRun.Target.y + 20;
                    break;
                case string sp when sp.StartsWith("spot-"): // spot-<map>-<mã>: mở luôn toà nhà đó
                {
                    At(g, 17.5f); g.money = 900000; g.SwitchMap(sp[5] - '0', 1);
                    var st = Food.stops.Find(z => z.id == sp.Substring(7));
                    g.P.x = st.pos.x; g.P.y = st.pos.y + 6; g.P.sp = 0;
                    Spots.Enter(g, st.id);
                    break;
                }
                case "bubble":
                    At(g, 10f); g.LeaveHome(); g.P.y += 30;
                    g.ui.Say(g.P.x + 40, g.P.y - 40, "Tuýt! Vượt đèn đỏ, phạt 200k nha em!");
                    break;
                case string fs when fs.StartsWith("fest"): // bản 1.3: fest<mùa 0-3>-<cảnh>, vd fest0-street, fest2-town, fest3-scene12
                    Fest(g, fs[4] - '0', fs.Substring(6));
                    break;
                case "menu-fest": g.atTitle = true; g.ui.minigame = new FestMenu(g, () => { }); break;
                case "room-fest":
                    At(g, 10f); foreach (var f in Town.Furn) if (f.id == "giuong" || f.x > 0 && Array.IndexOf(new[] { "den-ca-chep", "den-ong-sao", "ma-treo", "dau-bi", "vong-noel", "cau-doi", "cay-thong", "cay-mai", "gau-bong", "be-ca", "lich", "tranh", "poster", "long-den", "ban-ghe" }, f.id) >= 0) Town.furn.Add(f.id);
                    g.EnterHome();
                    break;
                case "summary":
                    At(g, 21.5f); Needs.full = 40; Needs.hp = 80;
                    g.dayS.del = 9; g.dayS.bonus = 80000; g.dayS.food = 55000; g.dayS.med = 18000;
                    g.EnterHome();
                    g.Sleep(false);
                    break;
            }
        }

        static void Fest(Game g, int f, string what)
        {
            At(g, 9.5f); g.ui.modal = null;
            Season.Trial(g, f); g.trial = false; g.ui.modal = null; g.inc.Reset();
            if (RealTime.On) { g.day = RealTime.Day; g.SwitchMap(Maps.homeMap, 0); g.mapTitleT = 0; } // giờ thật: lễ theo ngày giả (CLK), xem art/work/v22/soi2/le.sh
            int n = 0;
            string key = what.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (key.Length < what.Length) n = int.Parse(what.Substring(key.Length));
            switch (key)
            {
                case "street": At(g, n > 0 ? n : 10); g.P.y += 34; g.P.x += 30; break;
                case "first": g.day = Season.FirstDay(f) - 1; At(g, 21.5f); g.EnterHome(); g.Sleep(false); { var cb = g.ui.modal.cb; g.ui.modal = null; cb(0); } break;
                case "phone": At(g, 10); g.P.y += 34; g.ui.phoneOpen = true; break;
                case "mapb": At(g, 16); g.SwitchMap(2, 1); g.mapTitleT = 0; g.P.x = (1 * World.BS + World.RW + 9) * World.T; g.P.y = (1 * World.BS + World.RW + 9) * World.T; break;
                case "town":
                case "fair":
                case "stall":
                case "prize":
                case "play":
                {
                    At(g, key == "town" ? 16 : 18.5f);
                    g.SwitchMap(Maps.TOWN, 1); g.mapTitleT = 0;
                    var p = key == "town" ? Season.StallPos(g.world) : Fair.Stalls(g.world)[key == "prize" ? 2 : n].pos;
                    g.P.x = p.x + (key == "fair" ? 40 : 0); g.P.y = p.y + (key == "fair" ? 22 : 14); g.P.sp = 0;
                    if (key == "stall") Season.Stall(g); else if (key == "prize") { Life.Set("horn:1", 1); Life.Set("ve", 64); Fair.Prizes(g); } else if (key == "play") Fair.Enter(g, "fish");
                    break;
                }
                case "can": g.ui.minigame = Fair.Make("can", _ => { }); g.ui.minigame.Key(-2); break;
                case "balloon": g.ui.minigame = Fair.Make("balloon", _ => { }); break;
                case "fish": g.ui.minigame = Fair.Make("fish", _ => { }); break;
                case "fishdip": g.ui.minigame = Fair.Make("fish", _ => { }); Inp.fake = new Vector2Int(400, 200); break; // đang nhúng vợt
                case "quiz": g.ui.minigame = new Interrogate(_ => { }); break;
                case "road":
                {
                    At(g, n > 0 ? n : 9.5f); g.P.y += 34;
                    if (!g.inc.TestStart(Incidents.LION + f)) Debug.LogWarning("Shot: không gọi được sự cố lễ " + f);
                    var sp = g.inc.ShowPos; g.P.x = sp.x - 80; g.P.y = sp.y + 34; g.P.sp = g.P.vx = g.P.vy = 0;
                    break;
                }
                case "visit":
                {
                    At(g, 17.5f);
                    var fr = Array.Find(Friends.All, x => Season.HasScene(x)) ?? Friends.All[0];
                    if (fr.map != Maps.cur) g.SwitchMap(fr.map, 1);
                    Friends.Visit(g, fr.key);
                    break;
                }
                case "solo":   // giao thừa không quen ai
                case "duo":    // quen một người
                case "scene":  // n = đã bấm qua mấy hộp thoại
                    At(g, 20);
                    if (key != "scene") { foreach (var x in Friends.All) g.story.rel[x.key] = 0; if (key == "duo") g.story.rel["chu_nam_ga"] = 60; }
                    if (f == Season.TET) g.EnterHome(); else FestScene.Play(g, f);
                    if (g.ui.minigame is FestScene sc) sc.Test(n, n > 100 ? 200 : 2.5f);
                    break;
            }
            g.fade = 0;
        }

        static void Wear(Game g, int ao, int mu, int thung)
        {
            Town.wear[0] = ao; Town.wear[1] = mu; Town.wear[2] = thung;
            Town.Apply(); g.P.Reskin();
        }

        static int musicStep;
        public static void Tick(Game g)
        {
            if (Film.On || Bot.On || scene == null) return;
            if (scene == "mgs") { ShotMg.Tick(g); return; }
            if (scene.StartsWith("chuyen-")) { ShotChuyen.Tick(g); return; }
            frame++;
            if (scene == "music") // nghe thử bộ phát nhạc, xem log "Nhạc:": ngoài phố -> tua gần hết bài -> bài kế -> vào nhà -> ra lại
            {
                float t = Time.timeSinceLevelLoad;
                Music.gapTest = 2;
                if (musicStep == 0 && t > 5) { musicStep = 1; Music.TestEnd(); }
                if (musicStep == 1 && t > 18) { musicStep = 2; g.EnterHome(); g.ui.modal = null; }
                if (musicStep == 2 && t > 30) { musicStep = 3; g.LeaveHome(); }
                if (musicStep == 3 && t > 42) { Debug.Log("Nhạc cuối: " + Music.Now); Application.Quit(); }
                return;
            }
            if (scene.StartsWith("pet-ride") && frame < CapAt)
            {
                if (frame == 5 && scene.Length > 8) { g.P.x = 2 * World.BP + World.RW * World.T / 2f; g.P.y = 2 * World.BP + World.RW * World.T / 2f; g.SnapCamera(); }
                g.P.a = scene == "pet-ride-l" ? Mathf.PI : scene == "pet-ride-u" ? -Mathf.PI / 2 : scene == "pet-ride-d" ? Mathf.PI / 2 : 0; g.P.sp = 110;
            } // ép xe chạy thẳng cho mèo đuổi theo
            if (scene == "cattle" && frame == 25) g.inc.TestHonk();
            if (scene == "drive-in" && frame == 20 && g.world.home != null) { g.P.x = g.world.home.door.x; g.P.y = g.world.home.door.y; }
            if (scene == "cross" && frame == 8) g.P.x = World.WPX + World.MPX - 20;
            if (scene == "cook-click") Inp.fake = frame == 25 ? new Vector2Int(450, 278) : (Vector2Int?)null;
            if (scene == "jam" && (g.home != null || g.river != null) && frame < CapAt - 2) { if (g.home != null) g.LeaveHome(); Traffic.jams = Traffic.jams; } // đo kẹt xe: luôn đứng ngoài phố
            if (scene == "manners" && frame == 20) { if (g.home != null) g.LeaveHome(); System.IO.File.WriteAllText(file.Replace(".png", ".txt"), g.traffic.Manners()); }
            if (scene == "jam" && frame == CapAt - 2) { System.IO.File.WriteAllText(file.Replace(".png", ".txt"), "jams=" + Traffic.jams + " xe=" + g.traffic.list.Count + " giay=" + Time.timeSinceLevelLoad.ToString("0")); g.ui.Toast("kẹt quá 6 giây: " + Traffic.jams + " lần"); }
            if (scene.StartsWith("toancanh")) { if (frame == CapAt) Whole(g, file); if (frame == CapAt + 5) Application.Quit(); return; }
            if (frame == CapAt) ScreenCapture.CaptureScreenshot(file);
            if (frame == 52 && Array.IndexOf(Environment.GetCommandLineArgs(), "-shotb") >= 0) // ảnh thứ hai để so khung động (đứng thở nhún...)
                ScreenCapture.CaptureScreenshot(file.Replace(".png", "-b.png"));
            if (frame == CapAt + 20) Application.Quit();
        }
    }
}

#endif
