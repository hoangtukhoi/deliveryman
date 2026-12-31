// Điểm vào của game: tự tạo khi bấm Play ở bất kỳ scene nào (không cần kéo thả gì trong Editor).
// Thế giới vẽ vào RenderTexture 640x360 rồi phóng to nguyên lần ra màn hình; giao diện là tấm Canvas32 phủ lên trên.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class DayStats
    {
        public int del, earn, fuel, fines, fail, gift, food, med, bonus;
    }

    public class Game : MonoBehaviour
    {
        public static Game I;
        // phím ẩn để thử: chỉ bật trong Unity Editor, build ra exe / APK tự tắt.
        // T = menu TEST (full tiền, full map, full đồ...), N = sự cố trên đường, M = thời tiết, J, L, B, X; nút mở hết map trong Cài đặt
        public static bool TEST_KEYS => (Application.isEditor || TestBuild) && !Shot.On;
        static int testBuild = -1; // bản build thử (build/_test, build/_realtime) có file Resources/testkeys.txt: bật phím T và các phím thử
        static bool TestBuild { get { if (testBuild < 0) testBuild = Resources.Load<TextAsset>("testkeys") != null ? 1 : 0; return testBuild == 1; } }
        public const float DAY_LEN = 420, START_H = 6, END_H = 22;

        public World world;
        public Player P;
        public Traffic traffic;
        public Peds peds;
        public Orders orders;
        public Ui ui;
        public Fx fx;
        public readonly Weather weather = new Weather();
        public Flood flood;
        public Story story;
        public Incidents inc;
        public HomeScene home;          // đang ở trong phòng trọ (null = ngoài đường)
        public RiverScene river;        // đang ở Bãi Sông Lau (null = ngoài đường)
        bool wakeLate, fainting, nightTold;
        public float fade;   // màn đen mờ dần khi qua map (vào nhà, ra đường)
        bool homeLatch;      // đang đứng ở cửa nhà: phải chạy ra khỏi rồi mới vào lại được

        public float clock, dayT;
        public int day = 1, money = 200000, loan, rep = 50, soul = 50, starsSum, ratings;
        public DayStats dayS = new DayStats();
        public bool paused;
        public bool easy { get => easyPref || Pad.Touch; set => easyPref = value; } // kiểu lái Dễ; máy cảm ứng lúc nào cũng Dễ
        bool easyPref = true;
        public bool atTitle;            // đang ở màn hình đầu / menu chính: giấu HUD, nhãn, thẻ đơn
        public bool challenge;          // chế độ thử thách "10 đơn trong bão"
        public float challengeT;
        public bool trial;              // chơi thử mùa lễ (Season.Trial): không ghi bản lưu
        bool challengeDone, restartPending;
        Transform level;                // world, giao thông, người đi bộ, sự cố, ngập, hiệu ứng: dựng lại khi qua map
        bool exitLatch;                 // vừa chạm cầu: lùi ra khỏi rồi mới báo lại
        public float mapTitleT;         // tên map hiện giữa màn hình sau khi qua cầu

        public enum Boot2 { Title, Menu, Challenge, Continue }
        static Boot2 nextBoot = Boot2.Title;

        Camera cam;
        RenderTexture rt;
        public RenderTexture WorldRT => rt;
        float camFX, camFY;
        int camX, camY;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; nextBoot = Boot2.Title; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            new GameObject("AnhShipper").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            if (Web.Phone) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Lang.WindowTitle();
            Art.Init();
            SetupCameras();

            easy = PlayerPrefs.GetInt("shipper-drive", 1) == 1;
            // trạng thái tĩnh của màn chơi trước (khi về menu chính rồi chơi lại)
            Upgrades.Reset(); Bag.Reset(); Kitchen.Reset(); Maps.cur = Maps.homeMap = Maps.FIRST; Level.Reset(); Town.Reset(); SongLau.Reset(); Tutorial.Reset(); Needs.Reset(); Life.Reset(); Gallery.Reset(); Lam.Import(null); Race.ApplyPaint();
            BuildWorld();
            var hd = world.home != null ? world.home.door : new Vector2(World.WPX / 2, 2 * World.BP + 170);
            P = new Player(transform, hd.x, hd.y);
            BuildActors();
            orders = new Orders();
            story = new Story();
            ui = new Ui();
            camFX = P.x; camFY = P.y;
            Trends.Init(world);
            Food.Init(world);
            Sfx.Init(gameObject);

            var b = nextBoot;
            nextBoot = Boot2.Title;
            if (Shot.On) Shot.Begin(this);
            else if (b == Boot2.Challenge) StartChallenge();
            else if (b == Boot2.Continue && Save.Read() is SaveData again) StartContinue(again);
            else if (RealTime.On && b != Boot2.Menu) { if (Save.Read() is SaveData rs) StartContinue(rs); else StartNew(); } // bản thời gian thực: mở game là vào phố luôn, như Tsuki
            else { atTitle = true; ui.minigame = b == Boot2.Menu ? new TitleMenu(this) : (IMinigame)new TitleScreen(this); }
        }

        // điện thoại: có cuộc gọi, bấm ra màn hình chính thì tự tạm dừng
        public void OnApplicationPause(bool away)
        {
            bool rtOn = RealTime.On && !atTitle && !challenge && ui != null;
            if (away && rtOn) RtSave();
            if (Web.Phone && away && !atTitle && ui != null && ui.modal == null && ui.minigame == null) ui.minigame = new PauseMenu(this);
            if (away || !rtOn || Shot.On && RealTime.botAway < 0) return; // Windows gọi (false) một lần lúc mới mở: chụp thử thì bỏ qua
            double h = RealTime.AwayHours();
            if (h < 2) return;
            rtGone = h; RealTime.Touch();
            if (ui.minigame is PauseMenu) ui.minigame = null; // vắng lâu: thay menu tạm dừng bằng bảng "đi vắng"
        }
        /// <summary>menu T, chụp thử: app sống ngầm h tiếng rồi mở lại</summary>
        public void TestResume(float h) { OnApplicationPause(true); RealTime.offsetH += h; RealTime.botAway = h; OnApplicationPause(false); RealTime.botAway = -1; RtTick(); }
        public void TestSleep(float h) { ui.modal = null; ui.minigame = null; RtTick(); RealTime.offsetH += h; RtTick(); }
        double rtLast; public void SkipGap() { rtLast = 0; } // menu T cộng giờ giả: không tính là đi vắng
        double rtGone; // app sống ngầm mấy tiếng rồi mở lại (điện thoại): RtTick kể chuyện lúc vắng khi màn trống

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }

        // ---------- map (PLAN_DOISONG.md mục 2): mỗi map một World riêng, dựng lại khi qua cầu ----------
        void BuildWorld()
        {
            level = new GameObject("Level").transform;
            level.SetParent(transform, false);
            world = new World(level, Maps.Cur);
            Season.Decorate(world);
            Race.Build(world);
            Metro.Build(world);
            Cats.Build(world);
            CatPet.Build(world);
            Shells.Build(world);
            Vending.Build(world);
            Gacha.Build(world);
            Bench.Build(world);
            Xom.Build(world);
            DoiMa.Build(world);
            HoTrang.Build(world);
            PhoNoel.Build(world);
            fx = new Fx(level);
            flood = new Flood(level);
            FloodJunk.Build(level);
        }

        void BuildActors()
        {
            traffic = new Traffic(level);
            peds = new Peds(level);
            inc = new Incidents(level);
        }

        // sang map i (side: -1 = vào từ rìa trái, 1 = vào từ rìa phải, 0 = đứng ở cửa nhà)
        public void SwitchMap(int i, int side)
        {
            WorldFish.Stop(this);
            int incLast = inc != null ? inc.last : -1, favor = inc != null ? inc.favorDay : 0;
            if (i != Maps.cur) P.ParkMount(); // sang map khác thì dắt xe theo
            Race.Stop();
            Happenings.Clear();
            DoiMa.Clear();
            HoTrang.Clear();
            PhoNoel.Clear();
            Destroy(level.gameObject);
            MailRun.Stop();
            ui.ClearBubbles();
            if (i != Maps.cur) Life.Add("vis:" + Maps.All[i].id);
            Maps.cur = i;
            BuildWorld();
            BuildActors();
            inc.last = incLast; inc.favorDay = favor;
            if (!challenge && !Maps.Cur.NoOrders) inc.Plan(day);
            Trends.Init(world); Trends.Plan(day);
            Food.Init(world);
            orders.offers.Clear();
            if (!challenge && !Maps.Cur.NoOrders && ui.minigame == null && ui.modal == null) FirstOffers();
            float y = world.ExitY0 + World.RW * World.T * (side < 0 ? .3f : .7f); // làn đi đúng chiều
            if (side == 0 && world.home != null) { P.x = world.home.door.x; P.y = world.home.door.y; homeLatch = true; }
            else { P.x = side < 0 ? -World.MPX + 40 : World.WPX + World.MPX - 40; P.y = y; P.a = side < 0 ? 0 : Mathf.PI; } // xuất hiện trên cầu, chạy vào map
            P.sp = P.vx = P.vy = 0;
            camFX = P.x; camFY = P.y;
            exitLatch = true;
            fade = 1;
            mapTitleT = 2.6f;
        }

        // chạy xe ra rìa trái / phải ở hàng đường có cầu: qua map bên kia (đã mở, không chở đơn)
        void ExitCheck()
        {
            if (challenge) return;
            for (int s = 0; s < 2; s++)
                if (world.exitBar[s] != null) world.exitBar[s].SetActive(!Maps.Open(s == 0 ? Maps.Left : Maps.Right));
            if (Race.On) return; // đang đua: chạy ngang đầu cầu không qua map
            bool row = P.y > world.ExitY0 && P.y < world.ExitY1;
            int side = row && P.x < 14 ? -1 : row && P.x > World.WPX - 14 ? 1 : 0;
            if (side == 0) { if (P.x > 40 && P.x < World.WPX - 40) exitLatch = false; return; }
            if (exitLatch || !world.HasExit(side)) return;
            int to = side < 0 ? Maps.Left : Maps.Right;
            bool open = Maps.Open(to);
            // cầu đã mở: phải chạy gần hết cầu mới sang map kia; chưa mở thì báo ngay ở rào đầu cầu
            if (open && (side < 0 ? P.x > -World.MPX + 30 : P.x < World.WPX + World.MPX - 30)) return;
            exitLatch = true;
            if (to < 0) return;
            if (!Maps.Open(to)) { ui.Toast(Lang.T("Cần cấp ") + Maps.All[to].needLv + Lang.T(" mới qua ") + Maps.All[to].name + Lang.T(" được (đang cấp ") + Level.lv + ")"); Sfx.Play("lose"); return; }
            if (orders.active.Count > 0) { ui.Toast(Lang.T("Còn đơn đang giao, giao xong rồi hãy qua cầu")); return; }
            if (P.onFoot) { ui.Toast(Lang.T("Xe còn dựng bên này, quay lại lấy xe rồi hãy qua cầu")); return; }
            Sfx.Play("select");
            SwitchMap(to, -side);
        }

        // phòng cho thuê ở map khác: thuê thì chuyển nhà sang, đồ đạc mang theo, trả trước 1 tháng
        public void RentRoom()
        {
            var m = Maps.Cur;
            var md = new Modal { title = Lang.T("Phòng cho thuê · ") + m.name, portrait = "people/portraits/portrait-shipper", escClose = true };
            md.lines.Add(("", Lang.T("Phòng trọ nhỏ, tiền trọ ") + Data.K(m.rent) + Lang.T(" một tháng (28 ngày), trả trước tháng đầu. Thuê ở đây thì trả phòng cũ ở ") + Maps.All[Maps.homeMap].name + Lang.T(", đồ đạc chở hết qua.")));
            if (Market.Rooms > 0) md.lines.Add(("", string.Format(Lang.T("Bên này cũng có {0} phòng thông nhau, con khỏi phải trả thêm tiền thuê phòng."), Market.Rooms + 1)));
            md.buttons.Add(Lang.T("1. Thuê, trả ") + Data.K(m.rent));
            md.buttons.Add(Lang.T("2. Thôi"));
            md.cb = c =>
            {
                if (c != 0) return;
                if (money < m.rent) { ui.Toast(Lang.T("Không đủ tiền thuê phòng")); return; }
                if (orders.active.Count > 0) { ui.Toast(Lang.T("Còn đơn đang giao, giao xong đã rồi chuyển nhà")); return; }
                money -= m.rent;
                Life.Add("rent_paid", m.rent); Rent.Due = day + Rent.MONTH;
                Maps.homeMap = Maps.cur;
                SwitchMap(Maps.cur, 0);
                mapTitleT = 0;
                ui.Toast(Lang.T("Đã chuyển nhà về ") + world.home?.addr + ", " + m.name);
                Sfx.Play("coin");
            };
            ui.Open(md);
        }

        public void FirstOffers() { if (Season.NewYear || Maps.Cur.NoOrders || RealTime.On && !challenge && (Hour < START_H || Hour >= RealTime.APP_CLOSE)) return; for (int i = 0; i < 2; i++) orders.offers.Add(orders.NewOffer()); }

        // ---------- bắt đầu / kết thúc màn chơi ----------
        public void StartContinue(SaveData sv)
        {
            atTitle = false;
            ui.minigame = null; Room.cur = 0;
            Save.Apply(this, sv);
            double away = RtContinue();
            Food.Init(world); // khách quen trong bản lưu: hiện nhà trên bản đồ
            Rent.Migrate(this);
            SwitchMap(Maps.homeMap, 0); // luôn dựng lại: phố trong Awake dựng lúc chưa có bản lưu (công viên đã góp, mèo đã về nhà, trang trí lễ)
            if (sv.onFoot) { P.onFoot = true; P.bx = sv.bx; P.by = sv.by; P.ba = sv.ba; } // xe còn dựng chỗ cũ
            weather.Plan(day);
            Trends.Plan(day);
            inc.Plan(day);
            Missions.Plan(day); Kitchen.Plan(day);
            orders.offers.Clear();
            FirstOffers();
            mapTitleT = 0;
            var gone = AwayNews(away); // trước khi vào phòng: ai đang ngồi chờ thì thấy liền
            EnterHome();
            if (Needs.InBed) home?.LieInBed(); // tắt game lúc đang ngủ: mở lên vẫn còn nằm trên giường
            ui.Toast(Lang.T("Vô ca tiếp, ngày ") + day + (Trends.hot.Count > 0 ? Lang.T(" · Hot hôm nay: ") + Trends.Today() : ""));
            Rent.Morning(this);
            Season.Morning(this);
            Race.Morning(this);
            FishBook.Morning(this); // ngày cá về: Ông Sáu Câu nhắn vào điện thoại
            PhoneUI.Morning(this); // ốp quà lễ, mốc 50 đơn
            if (RealTime.On) RtWelcome(away, gone);
        }

        public void StartNew()
        {
            if (RealTime.On) RealTime.Begin(); // ngày 1 là hôm nay
            atTitle = false;
            ui.minigame = null;
            Save.Delete();
            PhoneUI.Import(null); Missions.Import(null); // ván mới: hộp thư trống, thưởng chuyến làm lại từ đầu
            Rent.Due = Rent.MONTH;
            weather.Plan(day);
            Trends.Plan(day);
            Missions.Plan(day); Kitchen.Plan(day);
            int mi = System.Array.FindIndex(Bag.Defs, d => d.id == "migoi");
            if (mi >= 0) Bag.n[mi] = 2; // trong phòng có sẵn 2 gói mì
            Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("rent_city", 1); // ván mới: khỏi nhắn "chuyện mới"; hạn trọ đã theo ngày phố
            Save.Write(this); // để ngày 1 cũng chơi lại được
            Prologue.Play(this, Intro);
        }

        public void StartChallenge()
        {
            atTitle = false;
            ui.minigame = null;
            challenge = true; challengeDone = false;
            challengeT = Challenge.LIMIT;
            dayT = DAY_LEN * .25f; // 10 giờ sáng
            weather.ForceStorm();
            Trends.Plan(1);
            var m = new Modal { title = Lang.T("Thử thách: 10 đơn trong bão"), portrait = "people/portraits/portrait-shipper" };
            m.lines.Add(("", Lang.T("Bão đổ suốt buổi, đơn nào cũng x2 tiền. Giao đủ ") + Challenge.GOAL + Lang.T(" đơn trong ") + Data.MMSS(Challenge.LIMIT) + Lang.T(". Đường trơn, chỗ trũng ngập nước làm xe chết máy.")));
            m.lines.Add(("", Lang.T("Mẹo: nhận 2 đơn gần nhau, tránh chỗ ngập, đi chậm khi gần nhà khách.")));
            m.buttons.Add(Lang.T("Bắt đầu (Enter)"));
            m.cb = _ => FirstOffers();
            ui.Open(m);
        }

        public void ToTitle() { if (RealTime.On && !atTitle && !challenge && !trial) RtSave(); Restart(Boot2.Menu); }

        // đổi ngôn ngữ: dựng lại game rồi mở lại menu chính, để mọi chữ đã ghép sẵn đều theo tiếng mới
        bool? nextLang;
        public void SetLang(bool english) { nextLang = english; Restart(Boot2.Menu); }

        // dựng lại toàn bộ game ở frame sau (thế giới mới, trạng thái sạch)
        public void Restart(Boot2 b) { nextBoot = b; restartPending = true; }

        void Intro()
        {
            var m = new Modal { title = Lang.T("Ca chạy đầu tiên") };
            m.lines.Add(("", Lang.T("Nhận đơn trên app, chạy tới quán (điểm cam) lấy hàng rồi giao tới nhà khách (điểm xanh) trước khi hết giờ.")));
            if (RealTime.On)
            {
                m.lines.Add(("", Lang.T("Đói bụng thì ghé quán, xe bánh mì hoặc nấu ở phòng. Mệt thì về phòng nghỉ, có khi gặp khách ngồi chờ.")));
                m.lines.Add(("", Lang.T("Phố chạy theo giờ thật. Tắt game thì phố vẫn chạy, mở lại là có chuyện mới. Bạn đi vắng thì Dì Nga ngó chừng phòng giùm.")));
            }
            else m.lines.Add(("", Lang.T("Đứng yên cũng đói. Đói quá thì mất sức khỏe và app không cho nhận đơn. Ghé quán, xe bánh mì hay tạp hóa mua đồ ăn; bệnh thì ghé nhà thuốc. Tối về phòng ngủ thì mới sang ngày mới.")));
            m.lines.Add(("", Lang.T("Phím điều khiển xem trong Hướng dẫn ở menu.")));
            m.buttons.Add(Lang.T("Bắt đầu"));
            m.cb = _ => { FirstOffers(); if (home == null) EnterHome(); };
            ui.Open(m);
        }

        void SetupCameras()
        {
            foreach (var c in Camera.allCameras) c.enabled = false; // camera có sẵn trong scene mẫu

            rt = new RenderTexture(Ui.SW, Ui.SH, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            rt.Create();
            cam = new GameObject("WorldCam").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.orthographic = true;
            cam.orthographicSize = Ui.SH / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.AsphaltDeep;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 100f;
            cam.targetTexture = rt;
            cam.depth = 0;

            // camera thứ hai chỉ để xoá màn hình thành viền đen; hình thật vẽ ở OnGUI
            var screen = new GameObject("ScreenCam").AddComponent<Camera>();
            screen.transform.SetParent(transform, false);
            screen.cullingMask = 0;
            screen.clearFlags = CameraClearFlags.SolidColor;
            screen.backgroundColor = Color.black;
            screen.depth = 1;
        }

        // khung nhìn hiện tại trên bản đồ (pixel)
        public Rect View => new Rect(camX - Ui.SW / 2, camY - Ui.SH / 2, Ui.SW, Ui.SH);

        public float Hour => RealTime.On && !challenge ? RealTime.Hour : START_H + dayT / DAY_LEN * (END_H - START_H);

        public string Hhmm()
        {
            float h = Hour % 24;
            int m = Mathf.FloorToInt((h % 1) * 60);
            return Mathf.FloorToInt(h).ToString("00") + ":" + m.ToString("00");
        }

        public bool IsRush()
        {
            float h = Hour;
            return (h >= 11 && h < 13) || (h >= 17 && h < 19.5f);
        }

        public float Dark()
        {
            float h = Hour;
            float night = h < 7 ? (7 - h) * .35f : h > 17.5f ? Mathf.Min(.55f, (h - 17.5f) * .28f) : 0;
            if (Maps.Cur.haunt) night = Mathf.Max(.42f, night * 1.25f); // đồi ma: sương mù, lúc nào cũng âm u, đêm tối hơn
            return Mathf.Max(night, weather.rain * .3f); // trời mưa âm u
        }

        void Update()
        {
            // Unity nạp lại code giữa lúc đang Play (sửa script khi chưa bấm Stop): mọi tham chiếu thành null -> dựng lại game
            if (ui == null || world == null) { restartPending = true; nextBoot = Boot2.Title; }
            if (restartPending)
            {
                restartPending = false;
                if (nextLang != null) { Lang.Set(nextLang.Value); Kitchen.recipes.Clear(); }
                if (ui != null) { ui.minigame = null; ui.modal = null; }
                Destroy(gameObject);
                I = null;
                new GameObject("AnhShipper").AddComponent<Game>();
                return;
            }
            Web.Tick(this);
            if (Web.Busy) return; // đang chiếu quảng cáo
            Pad.Update(this);
            if (RealTime.On && !challenge && !atTitle) RtTick();
            float dt = Mathf.Min(.033f, Film.Dt);
            bool busy = ui.modal != null || ui.minigame != null; // phím Enter vừa đóng hộp thoại thì frame này không tính tiếp
            if (Bot.On) // máy tự chơi: nhiều nhịp mỗi khung, chỉ vẽ một lần
            {
                for (int i = 0; i < 400 && !restartPending && I == this; i++)
                {
                    if (!Bot.Step(this)) return;
                    if (RealTime.On && !challenge && i % 30 == 0) RtTick();
                    if (ui.modal != null || ui.minigame != null) continue;
                    if (home != null) home.Update(dt); else if (river != null) river.Update(dt); else Sim(dt);
                    flood.Sync(dt);
                }
                traffic.Sync(); peds.Sync(); inc.Sync(); P.Sync(dt, true);
                ui.Draw(dt, true, camX, camY);
                return;
            }
            if (Film.On) Film.Step(this);
            HandleInput();
            bool run = !paused && !busy && ui.modal == null && ui.minigame == null;
            if (run) { if (home != null) home.Update(dt); else if (river != null) river.Update(dt); else Sim(dt); }
            fade = Mathf.Max(0, fade - Film.Dt * 2.2f);
            if (Shot.On) Shot.Tick(this);
            fx.Update(run ? dt : 0);
            world.UpdateLights(clock);
            flood.Sync(run ? dt : 0);
            P.Sync(dt, run);
            CatPet.Sync(this, dt, run);
            traffic.Sync();
            peds.Sync();
            inc.Sync();
            UpdateCamera(dt);
            Sfx.Update(this, run);
            ui.Draw(dt, run, camX, camY);
        }

        void HandleInput()
        {
            if (ui.minigame != null && !(ui.modal != null && (ui.minigame is FestScene || ui.minigame is ITalkScene))) // cảnh ngày lễ: hộp thoại nằm trên cảnh, nhận phím trước
            {
                int k = Inp.DigitDown();
                if (Inp.Down(K.Enter)) k = -1;
                if (k != -1 || Inp.Down(K.Enter)) ui.minigame.Key(k);
                if (Inp.Down(K.Brake) || Pad.On && Inp.Click && Pad.TapIsSpace(ui.minigame)) ui.minigame.Key(-2); // Space
                return;
            }
            if (ui.modal != null)
            {
                if (ui.modal.escClose && Inp.Down(K.Esc)) { ui.modal = null; return; }
                if (ui.modal.skip != null && (Inp.Down(K.Esc) || Inp.ClickIn(Talk.SkipRect))) { var sk = ui.modal.skip; ui.modal = null; Sfx.Play("select"); sk(); return; }
                int n = Inp.DigitDown();
                if (ui.modal.IsTalk) n = ui.modal.talk != null ? ui.modal.talk.Input(n) : -1;
                else
                {
                    int nb = ui.modal.buttons.Count;
                    if (nb > 1 && Inp.Down(K.Up)) { ui.modal.sel = (ui.modal.sel + nb - 1) % nb; Sfx.Play("click"); }
                    if (nb > 1 && Inp.Down(K.Down)) { ui.modal.sel = (ui.modal.sel + 1) % nb; Sfx.Play("click"); }
                    if (Inp.Down(K.Enter)) n = Mathf.Clamp(ui.modal.sel, 0, Mathf.Max(0, nb - 1)); // Enter: nút đang chọn
                    else if (Inp.Click) n = ui.ButtonAt(Inp.Mouse2);
                }
                if (n >= 0 && n < ui.modal.buttons.Count)
                {
                    var cb = ui.modal.cb;
                    ui.modal = null;
                    cb?.Invoke(n);
                }
                return;
            }
            if ((Inp.Down(K.P) || Inp.Down(K.Esc)) && Race.On) { Sfx.Play("select"); Race.Quit(this); return; }
            if (home != null && (home.edit || home.feed)) return; // cho mèo ăn, đang kê đồ: HomeScene tự đọc phím
            if ((Pad.On || home != null) && Inp.Down(K.Esc) && ui.phoneOpen && river == null && !Race.On) { if (!PhoneUI.Back()) ui.phoneOpen = false; Sfx.Play("select"); return; } // nút lui của Android
            if (Inp.Down(K.P) || Inp.Down(K.Esc)) { Sfx.Play("select"); ui.minigame = new PauseMenu(this); return; }
            if (Race.On) { if (Inp.Down(K.H)) inc.Honk(); return; } // đang đua: chỉ lái và bấm còi
            if (Inp.Click && PhoneUI.Click(this, Inp.Mouse2)) return; // bấm trong điện thoại (cả lúc ở nhà, ở sông, đang câu)
            if (WorldFish.On) { WorldFish.Input(this); if (Inp.Down(K.Q)) Bag.Open(this); if (Inp.Down(K.Tab)) ui.phoneOpen = !ui.phoneOpen; return; } // đang câu cá ngoài phố
            if (TEST_KEYS && Inp.Down(K.J)) { Needs.full = Mathf.Max(0, Needs.full - 40); ui.Toast(Lang.T("(thử) Độ no -40")); }
            if (TEST_KEYS && Inp.Down(K.L)) { Needs.Hurt(30); ui.Toast(Lang.T("(thử) Sức khỏe -30")); }
            if (home != null || river != null)
            {
                if (Inp.Down(K.Q)) Bag.Open(this);
                if (home != null && Inp.Down(K.Tab)) ui.phoneOpen = !ui.phoneOpen;
                return;
            }
            if (Inp.Down(K.R)) Life.Reroll(this);
            if (TEST_KEYS && Inp.Down(K.B)) { orders.active.Clear(); EnterHome(); return; }
            if (TEST_KEYS && Inp.Down(K.X)) { Level.Add(this, Level.Need - Level.xp); } // phím X (thử): lên 1 cấp
            if (Inp.Down(K.Tab)) ui.phoneOpen = !ui.phoneOpen;
            if (Inp.Down(K.C)) SetDrive(!easy);
            int d = Inp.DigitDown();
            if (d >= 0 && d < 3) orders.Accept(d);
            if (Inp.Click)
            {
                var mp = Inp.Mouse2;
                int ci = ui.OfferAt(mp);
                if (ci >= 0) orders.Accept(ci);
                else if (Food.tagStop != null && Inp.Hit(Food.tagRect, mp)) Food.Enter(this, Food.tagStop);
                else if (Pad.On && PhoneUI.FullShown && mp.x > 0 && mp.x < PhoneUI.X - 164) { ui.phoneOpen = false; Sfx.Play("select"); } // chạm ra ngoài thì cất máy
            }
            if (Inp.Down(K.E) || Inp.Down(K.Enter)) { var st = Food.Near(this); if (st != null) Food.Enter(this, st); }
            if (Inp.Down(K.Q)) Bag.Open(this);
            if (Inp.Down(K.H) && !P.NoBike) inc.Honk();
            if (Inp.Down(K.F))
            {
                string e = P.ToggleBike();
                if (e != null) ui.Toast(e);
                else ui.Toast(P.onFoot ? Lang.T("Đã dựng xe. Đi bộ bằng phím hướng; lại gần xe bấm F để lên lại") : Lang.T("Lên xe, chạy thôi!"));
            }
            if (TEST_KEYS && Inp.Down(K.M)) weather.Cycle(this);
            if (TEST_KEYS && Inp.Down(K.N)) inc.Debug(); // phím N (thử nghiệm): gọi sự cố trên đường
            // phím T (thử nghiệm): mở thẳng danh sách minigame
            if (TEST_KEYS && Inp.Down(K.T)) { Sfx.Play("select"); ui.minigame = new TestMenu(this); }
        }

        public void SetDrive(bool v)
        {
            easy = v;
            PlayerPrefs.SetInt("shipper-drive", v ? 1 : 0);
            ui.Toast(v ? Lang.T("Kiểu lái Dễ: bấm hướng nào xe chạy hướng đó") : Lang.T("Kiểu lái Cổ điển: trái/phải xoay theo đầu xe, lên/xuống là ga/lùi"));
        }

        void Sim(float dt)
        {
            if (!Race.On) { AdvanceClock(dt); Needs.Update(this, dt, true); } // đua: đồng hồ trong game đứng yên, đua xong tua 15 phút
            else clock += dt; // đèn giao thông vẫn đổi
            Race.Update(this, dt);
            Cats.Update(dt);
            Shells.Update(clock);
            Vending.Update(dt);
            Gacha.Update(dt);
            Happenings.Update(this, dt);
            DoiMa.Update(this, dt);
            HoTrang.Update(this, dt);
            WorldFish.Update(this, dt);
            PhoNoel.Update(this, dt);
            if (!challenge && Hour >= (RealTime.On ? RealTime.APP_CLOSE : 22) && !nightTold)
            {
                nightTold = true;
                ui.Toast(RealTime.On ? Lang.T("23 giờ rồi, app Giao Lẹ nghỉ tới 6 giờ sáng, chừng ") + Soon.Span(RealTime.MinutesUntil(6)) + Lang.T(" nữa mở lại. Phố đêm vẫn đi chơi được.") : Lang.T("22 giờ rồi: app ngừng phát đơn mới. Giao cho xong đơn đang chở rồi về nhà ngủ."));
            }
            P.Update(dt);
            DoorCheck();
            traffic.Update(dt);
            peds.Update(dt);
            inc.Update(dt);
            orders.Update(dt);
            weather.Update(this, dt);
            flood.Update(this, dt);
            FloodJunk.Update(this, dt);
            story.Update(dt);
            Life.Tick(this, dt);
            Xom.Tick(this, dt);
            Treo.Tick(this); Lam.Tick(this); LeKhu.Tick(this);
            Quen.Tick(this);
            Market.Tick(this);
            Bag.Update(dt);
            ExitCheck();
            mapTitleT = Mathf.Max(0, mapTitleT - dt);
            if (challenge)
            {
                if (challengeDone) return;
                challengeT -= dt;
                if (dayS.del >= Challenge.GOAL || challengeT <= 0)
                {
                    challengeDone = true;
                    ui.Open(Challenge.Result(this, dayS.del >= Challenge.GOAL, challengeT));
                }
                return;
            }
        }

        // ---------- thời gian, nhà, ngủ (PLAN_DOISONG.md) ----------
        public void AdvanceClock(float dt)
        {
            clock += dt;
            if (RealTime.On && !challenge) return; // giờ thật: dayT theo đồng hồ máy (RtTick), không ngủ gục
            dayT += dt;
            if (!challenge && Hour >= 26 && ui.modal == null && !fainting) PassOut();
        }

        // tua nhanh (ăn ở quán, nấu ăn): đơn đang chở cũng bị trừ chừng đó thời gian
        public void Skip(float minutes)
        {
            if (RealTime.On && !challenge) return; // bản thời gian thực không tua đồng hồ
            float sec = minutes / 60f / Needs.HoursPerSec;
            dayT += sec;
            if (Needs.On) Needs.full = Mathf.Max(0, Needs.full - minutes / 60f * Needs.FULL_AWAKE);
            foreach (var o in orders.active) o.t -= sec;
        }

        // chạy xe vào cửa nhà là vào phòng trọ, không cần bấm
        bool riverLatch;
        void DoorCheck()
        {
            // cuối đường mép dưới Bến Mới: chạy tới là xuống Bãi Sông Lau luôn
            if (Race.On) return;
            if (!challenge && world.riverPoint.x > 0)
            {
                bool atR = Vector2.Distance(new Vector2(P.x, P.y), world.riverPoint) < 22;
                if (!atR) riverLatch = false;
                else if (!riverLatch) { riverLatch = true; EnterRiver(); return; }
            }
            if (challenge || world.home == null) return;
            bool at = Vector2.Distance(new Vector2(P.x, P.y), world.home.door) < 14;
            if (!at) { homeLatch = false; return; }
            if (homeLatch) return;
            homeLatch = true;
            EnterHome();
        }

        public void EnterHome()
        {
            WorldFish.Stop(this);
            if (challenge) return;
            if (orders.active.Count > 0) { ui.Toast(Lang.T("Còn đơn đang giao, giao xong đã rồi về")); return; }
            Guests.OnEnterHome(this);
            home = new HomeScene(this);
            fade = 1;
            ui.phoneOpen = false;
            Sfx.Play("select");
            Season.Eve(this);
            if (RealTime.On) Rent.Morning(this); // tới hạn trọ lúc đang ở ngoài đường: về phòng Dì Nga mới gõ cửa
        }

        // Bãi Sông Lau: xuống từ cuối đường mép dưới Phường Bến Mới, dựng xe ở đầu bãi, đi bộ
        public void EnterRiver()
        {
            if (orders.active.Count > 0) { ui.Toast(Lang.T("Còn đơn đang giao, giao xong rồi hãy xuống bãi sông")); return; }
            river = new RiverScene(this);
            fade = 1;
            ui.phoneOpen = false;
            Sfx.Play("select");
        }

        public void LeaveRiver()
        {
            river = null;
            fade = 1;
            P.y = world.riverPoint.y - 30; P.x = world.riverPoint.x;
            P.sp = P.vx = P.vy = 0;
            P.a = -Mathf.PI / 2;
            Sfx.Play("select");
        }

        public void LeaveHome()
        {
            home = null; Room.cur = 0; Toys.Leave(); CatGuest.Leave();
            Guests.OnLeaveHome();
            fade = 1;
            homeLatch = true;
            if (world.home != null) { P.x = world.home.door.x; P.y = world.home.door.y; }
            P.sp = P.vx = P.vy = 0;
            P.a = Mathf.PI / 2;
            Sfx.Play("select");
        }

        // lên giường ngủ (hoặc ngủ gục lúc 2 giờ sáng)
        public void Sleep(bool passedOut, int bedLv = -1) // bedLv: chỗ ngủ khác phòng trọ (lều ở Hồ Trăng Rằm)
        {
            if (!passedOut && Season.Eve(this, () => Sleep(false, bedLv))) return; // chưa đón giao thừa thì đón đã rồi ngủ
            if (RealTime.On && !challenge) { RtSleep(bedLv); return; }
            float bed = Hour;
            Needs.Sleep(bed, passedOut ? 8 : 6, passedOut ? 0 : bedLv >= 0 ? bedLv : Town.BedLv);
            if (!passedOut && Town.Has("quat")) Needs.Heal(4);
            if (passedOut) Needs.Hurt(15);
            wakeLate = passedOut;
            EndDay(passedOut ? Lang.T("Ngủ gục lúc ") + Hhmm() + Lang.T(": -15 sức khỏe, mai dậy trễ") : null);
        }

        void PassOut()
        {
            fainting = true;
            dayS.fail += orders.active.Count;
            orders.active.Clear();
            var m = new Modal { title = Lang.T("Ngủ gục"), portrait = "people/portraits/portrait-shipper-sad" };
            m.lines.Add(("", Lang.T("2 giờ sáng. Mắt díp lại, gục luôn bên xe. Sáng ra có người lay dậy, đẩy xe về phòng trọ.")));
            m.buttons.Add(Lang.T("Tiếp tục"));
            m.cb = _ => { fainting = false; home = null; river = null; Sleep(true); };
            ui.Open(m);
        }

        // sức khỏe về 0: ngất, vào trạm y tế
        public void Faint()
        {
            if (fainting || challenge) return;
            fainting = true;
            Race.Stop();
            int fee = Debt.Charge(this, Needs.FAINT_FEE);
            dayS.med += fee;
            dayS.fail += orders.active.Count;
            orders.active.Clear();
            Missions.OnCancel();
            var m = new Modal { title = Lang.T("Ngất xỉu"), portrait = "people/portraits/portrait-shipper-sad" };
            m.lines.Add(("", Lang.T("Mắt tối sầm, xe ngã cái rầm. Tỉnh dậy đã nằm ở trạm y tế phường, tay đang vô nước biển.")));
            m.lines.Add(("", Lang.T("Viện phí ") + Data.K(fee) + Lang.T(". Bác sĩ dặn ăn uống đàng hoàng, nghỉ hết hôm nay. Đơn đang chở bị huỷ.")));
            m.buttons.Add(Lang.T("Tiếp tục"));
            if (RealTime.On) { m.cb = _ => RtWakeClinic(); Sfx.Play("lose"); ui.Open(m); return; } // giờ phố gắn đồng hồ thật: không nhảy ngày
            m.cb = _ =>
            {
                fainting = false; home = null; river = null;
                Needs.Sleep(Mathf.Max(Hour, 20), 6, 0);
                Needs.hp = 40; Needs.stomach = 0; Needs.cold = 0;
                wakeLate = false;
                EndDay(Lang.T("Ngất xỉu, nằm trạm y tế"));
            };
            Sfx.Play("lose");
            ui.Open(m);
        }

        public void SnapCamera() { camFX = P.x; camFY = P.y; UpdateCamera(1); } // Film.cs

        void UpdateCamera(float dt)
        {
            float k = 1 - Mathf.Pow(.88f, dt * 60);
            camFX += (P.x + P.vx * .35f - camFX) * k;
            camFY += (P.y + P.vy * .35f - camFY) * k;
            float cx = Mathf.Clamp(camFX, Ui.SW / 2 - World.MPX, World.WPX - Ui.SW / 2 + World.MPX), cy = Mathf.Clamp(camFY, Ui.SH / 2, World.HPX - Ui.SH / 2);
            if (P.shake > 0) { cx += (Random.value - .5f) * P.shake * 14; cy += (Random.value - .5f) * P.shake * 14; }
            float z = 1; if (ui.minigame is TreoScene ts) ts.Cam(ref cx, ref cy, out z); // phụ treo đồ lễ: đẩy máy tới trước mặt nhà
            camX = Mathf.RoundToInt(cx);
            camY = Mathf.RoundToInt(cy);
            cam.transform.localPosition = new Vector3(camX, -camY, -10); cam.orthographicSize = Ui.SH / 2f / z;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || rt == null || ui == null) return;
            float s = Mathf.Min(Screen.width / (float)Ui.SW, Screen.height / (float)Ui.SH);
            if (s >= 1 && !Web.Fill) s = Mathf.Floor(s); // web: phủ kín khung của trang
            float w = Ui.SW * s, h = Ui.SH * s;
            var r = new Rect(Mathf.Round((Screen.width - w) / 2), Mathf.Round((Screen.height - h) / 2), w, h);
            Inp.view = r; // chuột: đổi toạ độ màn hình sang canvas 640x360
            GUI.DrawTexture(r, Web.Fill ? Web.Up(rt, 0, s) : rt, ScaleMode.StretchToFill, false);
            GUI.DrawTexture(r, Web.Fill ? Web.Up(ui.Tex, 1, s) : ui.Tex, ScaleMode.StretchToFill, true);
            ui.TextTex.filterMode = Mathf.Approximately(s % ui.c.scale, 0) ? FilterMode.Point : FilterMode.Bilinear;
            GUI.DrawTexture(r, ui.TextTex, ScaleMode.StretchToFill, true);
            Pad.Gui(r);
            if (fade > 0) { GUI.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, fade)); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
        }

        // cây xăng: đổ xăng + bán vài vật phẩm
        public void GasStation()
        {
            if (P.onFoot) { ui.Toast(Lang.T("Dắt xe vào cây xăng mới đổ được")); return; }
            if (world.TileAt(P.x, P.y) != World.GS) { ui.Toast(Lang.T("Phải chạy vào trong cây xăng mới đổ được")); return; }
            if (Mathf.Abs(P.sp) > 15) { ui.Toast(Lang.T("Dừng xe lại đã")); return; }
            ui.minigame = new GridShop(this, Lang.T("Cây xăng"), Lang.T("Mua"), () =>
            {
                var l = new System.Collections.Generic.List<GridItem>();
                float need = 100 - P.fuel;
                l.Add(new GridItem { icon = "tank", name = Lang.T("Đổ đầy bình"), desc = need < 1 ? Lang.T("Bình đã đầy.") : Lang.T("Bình còn ") + Mathf.RoundToInt(P.fuel) + Lang.T("%. Đổ đầy hết ") + Data.K(Mathf.CeilToInt(need * .8f) * 1000) + ".",
                    price = need < 1 ? 0 : Mathf.CeilToInt(need * .8f) * 1000, off = need < 1, act = () => { Refuel(); return null; } });
                foreach (var i in new[] { 0, 1, 2 }) // nước tăng lực, can xăng, áo mưa giấy
                {
                    int k = i;
                    var d = Bag.Defs[i];
                    l.Add(new GridItem { icon = Icons.OfBag(d.id), name = d.name, desc = d.desc + Lang.T(" · trong túi có ") + Bag.n[i], price = d.price, off = Bag.RoomFor(i) < 1, most = () => Bag.MaxBuy(this, k, d.price),
                        many = q => { string err = Bag.Buy(this, k, q); if (err == null) ui.Toast(Lang.T("Đã mua ") + (q > 1 ? q + " " : "") + d.name.ToLower() + Lang.T(", bỏ vào túi đồ")); return err; } });
                }
                return l;
            });
        }

        void Refuel()
        {
            float need = 100 - P.fuel;
            if (need < 1) { ui.Toast(Lang.T("Bình đã đầy")); return; }
            int cost = Mathf.CeilToInt(need * .8f) * 1000;
            if (cost > money)
            {
                if (money < 1000)
                {
                    // hết tiền vẫn chạy được: cây xăng ghi sổ tới nửa bình
                    float give = Mathf.Min(need, Debt.CREDIT_FUEL - P.fuel);
                    if (give < 1) { ui.Toast(Lang.T("Hết tiền rồi. Xăng còn đủ chạy, kiếm vài đơn đã.")); return; }
                    int owe = Mathf.CeilToInt(give * .8f) * 1000;
                    P.fuel += give; money -= owe; dayS.fuel += owe;
                    ui.Toast(Lang.T("Cây xăng ghi sổ ") + Data.K(owe) + Lang.T(" · bình ") + Mathf.RoundToInt(P.fuel) + "%");
                    Sfx.Play("cash");
                    return;
                }
                cost = money / 1000 * 1000;
            }
            P.fuel = Mathf.Min(100, P.fuel + cost / 800f);
            money -= cost;
            dayS.fuel += cost;
            ui.Toast(Lang.T("Đổ xăng ") + Data.K(cost) + Lang.T(" · bình ") + Mathf.RoundToInt(P.fuel) + "%");
            Sfx.Play("cash");
        }

        // ---------- bản thời gian thực (RealTime.On) ----------
        float rtSaveT; int lateTold = -1;
        void RtTick()
        {
            dayT = RealTime.DayT;
            double now = RealTime.Hours;
            if (rtLast > 0 && now - rtLast >= 2 && rtGone <= 0) rtGone = now - rtLast; // máy ngủ, gập laptop: đồng hồ nhảy một khúc
            if (rtLast <= 0 || now - rtLast > .1) Needs.RtDay(); // vừa vô game lại, hoặc đồng hồ nhảy hơn 6 phút
            if (rtLast > 0 && now - rtLast > .1 && now - rtLast < 2) Needs.Away(now - rtLast); // máy ngủ chưa tới 2 tiếng: vẫn đói theo giờ phố
            rtLast = now;
            if (Idle) Bag.LottoTick(this); // 16h15 đài xổ. Trước RtBack: vé ai cho lúc mình đi vắng thì để dò kỳ sau
            if (Idle && RealTime.Day > day) RtNewDay();
            if (Idle && rtGone > 0) RtBack();
            if (Idle && goneRows != null) { ui.minigame = new AwayBoard(this, goneRows, goneH); goneRows = null; }
            if (Idle && home != null && !home.edit && !home.feed && !home.Busy && !home.Lying && !ui.phoneOpen && !Debt.Ask(this)) Endings.Month(this); // mấy việc bản thường làm ở bảng hết ngày: về tới phòng mới tính
            rtSaveT += Time.unscaledDeltaTime;
            if (rtSaveT > 60) RtSave(); // không có cuối ngày nên lưu mỗi phút
            if (Hour >= 25 && Hour < 27 && lateTold != day && ui.modal == null) { lateTold = day; ui.Toast(Lang.T("1 giờ sáng rồi. Mai còn chạy đơn, ngủ sớm đi anh shipper.")); }
        }

        bool Idle => ui.modal == null && ui.minigame == null && river == null && !fainting;
        void RtBack()
        {
            double h = rtGone; rtGone = 0;
            Rested(h);
            RtWelcome(h, AwayNews(h));
        }

        // ngất ở bản giờ thật: tỉnh ở trạm y tế ngay giờ này, máu về 40, không bảng hết ngày, không tua, không bắt chờ
        void RtWakeClinic()
        {
            fainting = false; river = null;
            if (home != null) LeaveHome();
            Needs.hp = Mathf.Max(Needs.hp, 40); Needs.stomach = 0; Needs.cold = 0;
            Needs.full = Mathf.Max(Needs.full, 30); // y tá cho hộp cháo
            P.sp = 0;
            RtSave();
            ui.Toast(Lang.T("Vô xong chai nước biển, y tá đưa hộp cháo rồi dặn: ăn uống đàng hoàng nghen. Đi tiếp được rồi."));
        }

        public void RtSave() { rtSaveT = 0; Save.Write(this); RealTime.Touch(); PlayerPrefs.Save(); }

        // 4h sáng: sang ngày mới tại chỗ, không có bảng hết ngày, không dịch chuyển (trừ khi đổi mùa lễ phải dựng lại phố)
        void RtNewDay()
        {
            int old = day;
            day = RealTime.Day;
            nightTold = false; wakeLate = false; Needs.RtDay();
            dayS = new DayStats();
            bool lost = CatStray.DayOver(this, old, day).Count > 0; // mèo bỏ đói hai ngày thì đi
            weather.Plan(day); Trends.Plan(day); inc.Plan(day);
            Missions.Plan(day); Kitchen.Plan(day);
            string spoil = Kitchen.NewDay(this);
            if (Season.Of(day) != Season.Of(old) || Season.IsNewYear(day) || Season.IsNewYear(old))
            {
                bool inHome = home != null;
                SwitchMap(Maps.homeMap, 0); mapTitleT = 0;
                if (inHome) EnterHome();
            }
            else { if (lost) { Cats.Respawn(this); home?.Refresh(); } Treo.NewDay(this, old); }
            RtSave();
            Rent.Morning(this);
            Season.Morning(this);
            Race.Morning(this);
            FishBook.Morning(this); // ngày cá về: Ông Sáu Câu nhắn vào điện thoại
            PhoneUI.Morning(this); // ốp quà lễ, mốc 50 đơn
            if (spoil != null) ui.Notify(spoil);
            ui.Notify(Lang.T("Phố sang ngày ") + day + (Trends.hot.Count > 0 ? Lang.T(" · Hot hôm nay: ") + Trends.Today() : ""));
        }

        // mở lại game: nhảy tới ngày thật, vắng lâu thì nghỉ ngơi khỏe lại (không phạt vắng mặt)
        double RtContinue()
        {
            if (!RealTime.On) return 0;
            RealTime.Ensure(day);
            double away = RealTime.AwayHours();
            if (RealTime.Day > day) { int old = day; day = RealTime.Day; dayS = new DayStats(); CatStray.DayOver(this, old, day); } // đồng hồ lùi thì giữ ngày cũ
            Rested(away);
            Bag.LottoTick(this); // dò trước khi coi ai ghé: vé cô Ba vừa nhét dưới cửa thì để kỳ sau
            return away;
        }
        static void Rested(double away)
        {
            Needs.Away(away);
            if (away >= 3) { Needs.Heal((float)System.Math.Min(away, 8) * 3); Needs.tiredNight = false; }
            if (away >= 8) { Needs.cold = 0; Needs.stomach = 0; }
        }

        // mở lại game sau khi vắng: ai ghé, cây lớn chưa, công viên có gì mới. Tối đa 5 dòng, không việc nào bắt làm liền.
        List<Guests.Row> AwayNews(double away)
        {
            var l = new List<Guests.Row>();
            if (!Guests.On(this)) return l;
            var xom = Xom.Sync(this, true);
            l.AddRange(Guests.Away(this, away));
            if (away < 2) { foreach (var r in xom) ui.Notify(r.text, r.title); return l; }
            foreach (var r in xom) if (l.Count < 5) l.Add(r); else ui.Notify(r.text, r.title);
            int st = Pot.Stage; Pot.Sync(this);
            if (l.Count < 5 && Pot.Stage > st) l.Add(new Guests.Row { icon = Pot.ArtPath, title = Lang.T("Chậu cây cửa sổ"), text = Pot.Stage >= Pot.BLOOM ? Lang.T("Hoa nở rồi. Để đó ngắm cũng được, hái bán cho sạp hoa cũng được.") : Lang.T("Cây lớn thêm một chút, có lá mới.") });
            if (l.Count < 5) foreach (int d in SongLau.trapDay) if (d >= 0 && d < day) { l.Add(new Guests.Row { icon = "item:tom", title = Lang.T("Bãi Sông Lau"), text = Lang.T("Mấy cái lờ thả dưới sông có tôm cua rồi. Rảnh thì ra kéo.") }); break; }
            var mk = Market.AwayRow(this); if (mk != null) { if (l.Count < 5) l.Add(mk); else ui.Notify(mk.text, mk.title); } // hàng Chợ Đồ Cũ tới lúc đi vắng
            if (l.Count < 5) { var rr = Roof.AwayRow(this); if (rr != null) l.Add(rr); } // chậu trên sân thượng chín rồi
            if (l.Count < 5) { var cr = CatGuest.AwayRow(this, away, UnityEngine.Random.value); if (cr != null) l.Add(cr); } // mèo hàng xóm qua nằm ké (MeoGhe.cs)
            if (l.Count > 0 && l.Count < 4 && Cats.Adopted > 0) l.Add(Guests.CatRow(this));
            return l;
        }

        List<Guests.Row> goneRows; double goneH; // bảng "đi vắng" đang chờ: có hộp thoại (tiền trọ, cảnh lễ) thì đóng xong mới hiện
        void RtWelcome(double away, List<Guests.Row> gone)
        {
            RealTime.Touch(); rtLast = 0;
            HoTrang.RtWake(this); // hôm bữa ngủ lều rồi tắt game
            if (Life.N("v20") == 0)
            {
                Life.Set("v20", 1);
                PhoneUI.Say(Lang.T("Dì Nga"), Lang.T("Xóm đang góp tiền sửa công viên. Con dư thì góp, không có cũng đâu sao. Coi trong máy, mục Album, Góp xóm."));
                PhoneUI.Say(Lang.T("Dì Nga"), Lang.T("Dạo này bà con hay ghé phòng con chơi. Ai tới thì mời ly nước nghen con."));
            }
            if (Life.N("v21") == 0)
            {
                Life.Set("v21", 1); Life.Set("mk_hi", 1);
                PhoneUI.Say(Lang.T("Dì Nga"), Lang.T("Tiền trọ từ nay dì tính theo ngày phố, 28 ngày một kỳ. Mèo thì nhớ cho ăn nghen, con có nhà mà để nó đói hai ngày là nó bỏ đi đó."));
                PhoneUI.Say(Lang.T("Dì Nga"), Lang.T("Trong máy con có cái Chợ Đồ Cũ đó. Bà con dọn nhà đăng bán đủ thứ, mua xong có người chở tới tận phòng."));
            }
            if (gone != null && gone.Count > 0) { goneRows = gone; goneH = away; if (Idle) { ui.minigame = new AwayBoard(this, gone, away); goneRows = null; } return; }
            if (away >= 3) ui.Toast(away >= 48 ? Lang.T("Đi vắng ") + (int)(away / 24) + (Cats.Adopted > 0 ? Lang.T(" ngày. Phòng trọ vẫn y nguyên, mèo thì Dì Nga cho ăn giùm.") : Lang.T(" ngày. Phòng trọ vẫn y nguyên.")) : Lang.T("Đi vắng ") + (int)away + Lang.T(" tiếng, nghỉ ngơi khỏe re."));
        }

        // đi ngủ: lưu game, hồi sức một lần mỗi ngày, ngày mới tự tới lúc 4h
        void RtSleep(int bedLv)
        {
            bool leu = HoTrang.campWake; HoTrang.campWake = false;
            if (leu) Life.Set("leu", 1); // phần trà với bắp nướng sáng dậy (HoTrang.RtWake)
            if (Life.N("d:rtsleep", -1) != day)
            {
                Life.Set("d:rtsleep", day);
                Needs.Sleep(Hour, Hour - 24, bedLv >= 0 ? bedLv : Town.BedLv); // không tua giờ: chỉ hồi sức
                Needs.RtDay();
                if (Town.Has("quat")) Needs.Heal(4);
            }
            Needs.LieDown(); home?.LieInBed();
            RtSave();
            var m = new Modal { title = Lang.T("Chúc ngủ ngon"), portrait = "people/portraits/portrait-shipper" };
            string nx = "";
            foreach (var e in Soon.List(this, 2)) nx += (nx == "" ? " " : ", ") + Soon.Line(e);
            m.lines.Add(("", Lang.T("Đã lưu game. Phố vẫn chạy tiếp lúc bạn ngủ, đủ 6 tiếng là tỉnh hẳn.") + (nx == "" ? "" : nx + ".")));
            m.buttons.Add(Lang.T("Tắt game (đã lưu)"));
            m.buttons.Add(Lang.T("Nằm nướng chút rồi chơi tiếp"));
            m.cb = c => { if (c != 0) { if (leu) HoTrang.RtWake(this); } else if (Application.isEditor) ToTitle(); else Application.Quit(); };
            ui.Open(m);
        }

        void NextDay()
        {
            day++;
            dayT = wakeLate ? 2f / (END_H - START_H) * DAY_LEN : 0; // ngủ gục thì 8 giờ mới dậy
            wakeLate = false; nightTold = false;
            dayS = new DayStats();
            // đổi mùa lễ thì dựng lại phố; ngủ gục ở map khác thì sáng dậy ở phòng trọ của mình
            bool camp = HoTrang.campWake && Maps.Cur.camp; HoTrang.campWake = false; // ngủ lều bên hồ: sáng dậy vẫn ở bãi trại
            if (camp) { if (Season.Changed(day)) { SwitchMap(Maps.cur, 1); mapTitleT = 0; } }
            else if (Season.Changed(day) || Maps.cur != Maps.homeMap) { SwitchMap(Maps.homeMap, 0); mapTitleT = 0; }
            orders.offers.Clear();
            orders.offerTimer = 1;
            Missions.Plan(day); Kitchen.Plan(day);
            FirstOffers();
            string spoil = challenge ? null : Kitchen.NewDay(this);
            Save.Write(this);
            inc.Plan(day);
            if (camp) HoTrang.WakeUp(this); else EnterHome();
            Rent.Morning(this);
            Season.Morning(this);
            Race.Morning(this);
            FishBook.Morning(this); // ngày cá về: Ông Sáu Câu nhắn vào điện thoại
            PhoneUI.Morning(this); // ốp quà lễ, mốc 50 đơn
            if (spoil != null) ui.Toast(spoil);
            ui.Toast(Lang.T("Đã lưu game · ngày ") + day + (Trends.hot.Count > 0 ? Lang.T(" · Hot hôm nay: ") + Trends.Today() : ""));
        }

        void EndDay(string note = null)
        {
            Race.Stop();
            dayS.fail += orders.active.Count;
            orders.active.Clear();
            inc.Reset();
            orders.offers.Clear();
            MailRun.Stop();
            string avg = ratings > 0 ? (starsSum / (float)ratings).ToString("0.0") : "–";
            var m = new Modal { title = Lang.T("Hết ngày ") + day };
            if (note != null) m.lines.Add(("", note));
            m.table.Add((Lang.T("Đơn đã giao"), dayS.del.ToString()));
            m.table.Add((Lang.T("Đơn hư, hủy"), dayS.fail.ToString()));
            m.table.Add((Lang.T("Thu nhập"), Data.K(dayS.earn)));
            m.table.Add((Lang.T("Tiền xăng"), Data.K(dayS.fuel)));
            m.table.Add((Lang.T("Tiền phạt"), Data.K(dayS.fines)));
            if (dayS.bonus > 0) m.table.Add((Lang.T("Thưởng chuyến"), Data.K(dayS.bonus)));
            m.table.Add((Lang.T("Tiền ăn · tiền thuốc"), Data.K(dayS.food) + " · " + Data.K(dayS.med)));
            m.table.Add((Lang.T("Sáng mai: độ no · sức khỏe"), Mathf.RoundToInt(Needs.full) + " · " + Mathf.RoundToInt(Needs.hp)));
            if (dayS.gift > 0) m.table.Add((Lang.T("Tiền mừng cưới"), Data.K(dayS.gift)));
            m.table.Add((Lang.T("Đánh giá trung bình"), avg + " ★"));
            m.table.Add((Lang.T("Danh tiếng"), rep.ToString()));
            m.table.Add((Lang.T("Lương tâm"), soul.ToString()));
            int repaid = Debt.Repay(this);
            if (repaid > 0) m.table.Add((Lang.T("Trả góp chị Hai"), "-" + Data.K(repaid) + (loan > 0 ? Lang.T(" · còn nợ ") + Data.K(loan) : Lang.T(" · hết nợ!"))));
            m.table.Add((Lang.T("Tổng tiền"), Data.K(money)));
            string lotto = Bag.Lottery(this);
            if (lotto != null) m.table.Add((Lang.T("Dò vé số"), lotto));
            m.table.Add((Lang.T("Cấp shipper"), Level.lv >= Level.MAX ? "6 · " + Lang.T("Lão làng") : Level.lv + " · " + Level.xp + "/" + Level.Need + " XP"));
            m.table.Add((Lang.T("Tiền trọ"), Rent.Status(this)));
            weather.Plan(day + 1);
            Trends.Plan(day + 1);
            m.table.Add((Lang.T("Dự báo ngày mai"), weather.Forecast()));
            if (Trends.hot.Count > 0) m.table.Add((Lang.T("Hot ngày mai"), Trends.Today()));
            m.buttons.Add(Lang.T("1. Sang ngày ") + (day + 1));
            m.cb = c =>
            {
                System.Action go = c == 1 ? () => ui.minigame = new ShopScreen(this, () => { ui.minigame = null; NextDay(); }) : (System.Action)NextDay;
                home = null; river = null;
                if (day == Endings.LAST_DAY) { var next = go; go = () => ui.Open(Endings.Make(this, next)); } // hết tháng đầu: hiện kết thúc rồi mới sang ngày mới
                if (money < 0) ui.Open(Debt.Rescue(this, go));
                else if (Web.Build) Web.Break(go);
                else go();
            };
            Sfx.Play("coin");
            ui.Open(m);
        }
    }
}
