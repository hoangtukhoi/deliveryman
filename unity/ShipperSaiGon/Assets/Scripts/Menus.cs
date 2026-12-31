// Các màn hình menu vẽ trên tấm UI (dùng chung khe IMinigame nên game tự dừng khi menu mở):
// menu chính, tạm dừng, thử minigame, cài đặt, hướng dẫn, tiệm (nâng cấp + vật phẩm).
// Phím: ↑/↓ chọn, ←/→ chỉnh giá trị hoặc đổi tab, Enter/Space chọn, Esc quay lại, phím số chọn nhanh.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class MenuItem
    {
        public string label, hint;
        public Func<string> value;
        public Action act;
        public Action<int> adj;
        public Func<bool> enabled;
        public bool On => enabled == null || enabled();
    }

    public abstract class MenuScreen : IMinigame
    {
        protected internal readonly List<MenuItem> items = new List<MenuItem>();
        protected int sel;
        protected string title = "", sub;
        int frames;
        Vector2Int lastMouse = new Vector2Int(-999, -999); // chuột phải nhúc nhích mới đổi dòng, để phím mũi tên không bị giành
        protected Action onBack;

        protected MenuItem Add(string label, Action act, string hint = null)
        {
            var it = new MenuItem { label = label, act = act, hint = hint };
            items.Add(it);
            return it;
        }

        public virtual void Key(int n)
        {
            if (frames < 2) return;
            if (n == -1 || n == -2) Activate();
            else if (n >= 0 && n < items.Count) { sel = n; Activate(); }
        }

        protected void Activate()
        {
            var it = items[sel];
            if (!it.On) { Sfx.Play("click", .6f, .7f); return; }
            Sfx.Play("select");
            if (it.act != null) it.act();
            else it.adj?.Invoke(1);
        }

        protected void Nav()
        {
            frames++;
            if (frames < 2) return; // bỏ phím của frame vừa mở menu
            if (Inp.Down(K.Up)) { sel = (sel + items.Count - 1) % items.Count; Sfx.Play("click"); }
            if (Inp.Down(K.Down)) { sel = (sel + 1) % items.Count; Sfx.Play("click"); }
            var it = items[sel];
            if (it.adj != null && it.On)
            {
                if (Inp.Down(K.Left)) { it.adj(-1); Sfx.Play("click"); }
                if (Inp.Down(K.Right)) { it.adj(1); Sfx.Play("click"); }
            }
            if (Inp.Down(K.Esc) && onBack != null) { Sfx.Play("click"); onBack(); }
        }

        float off;
        /// <summary>danh sách dài hơn màn hình: trôi theo phím lên xuống, hoặc rê chuột sát mép trên, mép dưới. Trả về y của dòng đầu (gọi sau Nav)</summary>
        protected int Scroll(int y, float dt)
        {
            var m = Inp.Mouse2; float row = y + sel * 26 - off;
            if (Inp.Down(K.Up) || Inp.Down(K.Down)) { if (row < 70) off -= 70 - row; else if (row > Ui.SH - 70) off += row - (Ui.SH - 70); }
            else if (m.y >= Ui.SH - 34 && m.y < Ui.SH) off += 240 * dt; else if (m.y < 34 && m.y >= 0) off -= 240 * dt;
            off = Mathf.Clamp(off, 0, Mathf.Max(0, y + items.Count * 26 + 8 - Ui.SH)); return y - (int)off;
        }

        public virtual void Draw(Ui u, float dt)
        {
            Nav();
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170));
            DrawList(u, Ui.SW / 2 - 140, 90, 280);
        }

        protected void DrawList(Ui u, int x, int y, int w)
        {
            var c = u.c;
            if (title != "") c.Text(Art.F24, title, Ui.SW / 2, y - 54, Pal.White, 1);
            if (sub != null) c.Text(u.F10, sub, Ui.SW / 2, y - 20, Pal.ConcreteLight, 1);
            var mouse = Inp.Mouse2;
            int hit = -1;
            MenuItem left = null;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                int yy = y + i * 26;
                bool s = i == sel;
                var r = new RectInt(x, yy, w, 22);
                if (frames >= 2 && mouse != lastMouse && r.Contains(mouse)) { sel = i; s = true; }
                if (frames >= 2 && Inp.Click && r.Contains(mouse))
                {
                    hit = i;
                    int vw = it.adj != null && it.value != null ? u.F10.Width("← " + it.value() + " →") : 0; // bấm mũi tên trái: giảm
                    if (vw > 0 && it.On && mouse.x >= x + w - 12 - vw - 8 && mouse.x < x + w - 12 - vw / 2) { hit = -1; left = it; }
                }
                GridShop.WoodBtn(c, r, s);
                if (s) c.Fill(x + 3, yy + 4, 3, 13, Pal.WallYLight);
                c.TextOutlined(u.F10, it.label, x + 14, yy + 4, it.On ? Pal.White : Pal.ConcreteLight, 0);
                if (it.value != null)
                {
                    string v = it.value();
                    c.TextOutlined(u.F10, (it.adj != null ? "← " : "") + v + (it.adj != null ? " →" : ""), x + w - 12, yy + 4, Pal.WallYLight, 2);
                }
            }
            lastMouse = mouse;
            var h = items[sel].hint;
            if (h != null) c.TextOutlined(u.F10, h, Ui.SW / 2, y + items.Count * 26 + 12, Pal.ConcreteLight);
            if (left != null) { left.adj(-1); Sfx.Play("click"); return; }
            if (hit >= 0) { sel = hit; Activate(); } // cuối cùng: có thể đổi sang màn khác
        }
    }

    public class TitleMenu : MenuScreen
    {
        readonly Game g;
        readonly SaveData sv;
        readonly Img logo;
        bool confirmNew;

        public TitleMenu(Game g)
        {
            this.g = g;
            logo = TitleScreen.Logo(Lang.T("ANH SHIPPER"), 420, 4);
            onBack = () => g.ui.minigame = new TitleScreen(g);
            sv = Save.Read();
            if (RealTime.On) // bản thời gian thực: một thế giới duy nhất, không chơi lại, không thử thách
            {
                Add(Lang.T("Vào phố"), () => { if (sv != null) g.StartContinue(sv); else g.StartNew(); }, sv != null ? Lang.T("Ngày ") + sv.day + Lang.T(" · tiền ") + Data.K(sv.money) : Lang.T("Bắt đầu với chiếc Wave cũ và 200k"));
                AddCommon(g);
                return;
            }
            if (sv != null) Add(Lang.T("Chơi tiếp · ngày ") + sv.day, () => Web.Break(() => g.StartContinue(sv)), Lang.T("Tiền ") + Data.K(sv.money) + Lang.T(" · danh tiếng ") + sv.rep);
            var nw = Add(Lang.T("Chơi mới"), null, Lang.T("Bắt đầu từ ngày 1 với chiếc Wave cũ và 200k"));
            nw.act = () =>
            {
                if (sv != null && !confirmNew) { confirmNew = true; nw.label = Lang.T("Bấm lần nữa để xoá bản lưu"); return; }
                Web.Break(g.StartNew);
            };
            int best = PlayerPrefs.GetInt("shipper-best-storm", -1);
            Add(Lang.T("Thử thách: 10 đơn trong bão"), g.StartChallenge, best >= 0 ? Lang.T("Kỷ lục: còn dư ") + Data.MMSS(best) : Lang.T("Giao 10 đơn trong 4 phút giữa trời bão. Không lưu."));
            Add(Lang.T("Chơi thử mùa lễ"), () => g.ui.minigame = new FestMenu(g, () => g.ui.minigame = this), Lang.T("Vào thẳng Trung Thu, Halloween, Giáng Sinh hoặc Tết. Không lưu."));
            AddCommon(g);
        }

        void AddCommon(Game g)
        {
            var lg = Add(Lang.T("Ngôn ngữ"), null);
            lg.value = () => Lang.En ? "English" : "Tiếng Việt";
            lg.adj = _ => g.SetLang(!Lang.En);
            Add(Lang.T("Cài đặt"), () => g.ui.minigame = new SettingsMenu(g, () => g.ui.minigame = this));
            Add(Lang.T("Hướng dẫn"), () => g.ui.minigame = new HelpScreen(() => g.ui.minigame = this));
            if (!Web.On) Add(Lang.T("Thoát game"), () => { Application.Quit(); g.ui.Toast(Lang.T("Đóng cửa sổ để thoát")); });
        }

        public override void Draw(Ui u, float dt)
        {
            Nav();
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, 160));
            c.Blit(logo, (Ui.SW - logo.w) / 2, 18);
            int h = items.Count * 26 + 20;
            GridShop.Wood(c, Ui.SW / 2 - 152, 96, 304, h);
            DrawList(u, Ui.SW / 2 - 140, 108, 280);
            // giấy phép bộ Modern Exteriors bắt buộc ghi credit
            c.TextOutlined(u.F10, Lang.T("Một phần đồ hoạ: LimeZu (limezu.itch.io)"), 8, Ui.SH - 16, Pal.ConcreteLight, 0);
            c.TextOutlined(u.F10, "v" + Application.version, Ui.SW - 8, Ui.SH - 16, Pal.ConcreteLight, 2);
            if (Music.On) c.TextOutlined(u.F10, Lang.T(Music.CREDIT), 8, Ui.SH - 44, Pal.ConcreteLight, 0); // CC BY 4.0 bắt buộc ghi tên
            if (RealTime.On) c.TextOutlined(u.F10, Lang.T("Bản thời gian thực · giờ máy ") + RealTime.Now.ToString("HH:mm dd/MM") + Lang.T(" · 1 ngày phố = 5 tiếng 40 phút thật"), 8, Ui.SH - 30, Pal.ConcreteLight, 0);
        }
    }

    public class PauseMenu : MenuScreen
    {
        public PauseMenu(Game g)
        {
            title = Lang.T("Tạm dừng");
            sub = Lang.T("Ngày ") + g.day + " · " + g.Hhmm() + " · " + Data.K(g.money);
            onBack = () => g.ui.minigame = null;
            Add(Lang.T("Tiếp tục chạy"), () => g.ui.minigame = null);
            Add(Lang.T("Túi đồ"), () => { g.ui.minigame = null; Bag.Open(g); }, Lang.T("Có ") + Bag.Total + Lang.T(" vật phẩm. Trong ca bấm Q để mở nhanh."));
            if (!g.challenge) Add(Lang.T("Hàng xóm"), () => g.ui.minigame = new FriendsScreen(g, () => g.ui.minigame = this), Lang.T("Khách quen, việc nhờ, tiền trọ"));
            Add(Lang.T("Cài đặt"), () => g.ui.minigame = new SettingsMenu(g, () => g.ui.minigame = this));
            Add(Lang.T("Hướng dẫn"), () => g.ui.minigame = new HelpScreen(() => g.ui.minigame = this));
            bool rt = RealTime.On && !g.challenge && !g.trial;
            if (!rt && !g.challenge && !g.trial && Save.Exists)
            {
                var re = Add(Lang.T("Chơi lại ngày ") + g.day + Lang.T(" từ đầu"), null, Lang.T("Quay về 6 giờ sáng hôm nay, tiền và danh tiếng như lúc đó"));
                bool sure = false;
                re.act = () =>
                {
                    if (!sure) { sure = true; re.label = Lang.T("Chơi lại ngày ") + g.day + Lang.T(": Enter lần nữa"); return; }
                    g.Restart(Game.Boot2.Continue);
                };
            }
            Add(Lang.T("Về menu chính"), g.ToTitle, g.challenge ? Lang.T("Bỏ thử thách.") : g.trial ? Lang.T("Bản lưu thật vẫn còn nguyên.") : rt ? Lang.T("Game tự lưu, lát vô lại chạy tiếp.") : Lang.T("Game tự lưu mỗi sáng: tiến độ trong ngày hôm nay sẽ mất."));
        }
    }

    // Chơi thử từng minigame (phím ẩn T trong ca, xem Game.TEST_KEYS). Làm minigame mới thì thêm một dòng vào All.
    public class MinigameMenu : MenuScreen
    {
        static (string name, string hint, Func<Action<bool>, IMinigame> make)[] All => _All.V;
        static readonly Tr<(string name, string hint, Func<Action<bool>, IMinigame> make)[]> _All = new Tr<(string name, string hint, Func<Action<bool>, IMinigame> make)[]>(() => new (string name, string hint, Func<Action<bool>, IMinigame> make)[]
        {
            (Lang.T("Chỉ bà dùng điện thoại"), Lang.T("Phím 1-3: chọn câu chỉ bà · 4: bấm giùm"), d => new GrandmaPhone(d)),
            (Lang.T("Đọc thơ dưới hiên nhà Lan"), Lang.T("Space đúng lúc nốt chạm vạch"), d => new PoemRhythm(d)),
            (Lang.T("Chụp lén ở quán cà phê"), Lang.T("Giữ Space: lấy nét · buông khi anh Tuấn quay lại"), d => new StealthPhoto(d)),
            (Lang.T("Cắt đuôi trong hẻm"), Lang.T("← →: đổi làn · giữ Space: rồ ga"), d => new ChaseEscape(d)),
            (Lang.T("Bán pizza ven đường"), Lang.T("Giữ Space rồi buông: rao · 1-3: số hộp · Enter: dọn / bày hàng"), d => new StreetSell(d)),
            (Lang.T("Len qua đám đông 66B"), Lang.T("Mũi tên: đi · giữ Space: cúi đầu · canh ống kính ở từng khe"), d => new CrowdWeave(d)),
            (Lang.T("Leo 25 tầng"), Lang.T("← → luân phiên: bước · Space: qua vật cản"), d => new StairClimb(d)),
            (Lang.T("Năn nỉ mua pizza"), Lang.T("Phím 1-4: chọn cách nói"), d => new Persuade(d)),
            (Lang.T("Bắt gà xổng"), Lang.T("Mũi tên: chạy · Space: chộp · Enter: rải lúa"), d => new CatchChicken(d)),
            (Lang.T("Nhảy theo trend"), Lang.T("Mũi tên đúng nhịp khi ô chạm vạch"), d => new DanceTrend(d)),
            (Lang.T("Xịt nước chữa cháy"), Lang.T("← →: lia vòi · giữ Space: xịt"), d => new FireHose(d)),
            (Lang.T("Xếp gạch"), Lang.T("Space: thả chồng gạch"), d => new BrickStack((w, n) => d(w))),
            (Lang.T("Ném lon"), Lang.T("Space: chọn hướng, rồi chọn lực"), d => new CanToss(n => d(n >= 3))),
            (Lang.T("Phi tiêu bong bóng"), Lang.T("Mũi tên: nhắm · Space: phóng"), d => new BalloonPop(n => d(n >= 3))),
            (Lang.T("Vớt cá"), Lang.T("Mũi tên: đưa vợt · giữ Space: nhúng"), d => new FishScoop(n => d(n >= 3))),
            (Lang.T("Thang máy giờ trưa"), Lang.T("↑ ↓: chạy thang · Space: mở cửa giao cơm"), d => new LiftRush(d)),
            (Lang.T("Ném rổ"), Lang.T("Space: ném khi kim nằm trong vùng xanh"), d => new HoopShot(n => d(n >= 3))),
            (Lang.T("Ném vòng"), Lang.T("Đưa qua lại để nhắm, giữ Space cho vòng đi xa, thả ra là ném"), d => new RingToss(n => d(n >= 3))),
            (Lang.T("Lô tô"), Lang.T("Bấm vô số vừa hô để đặt hột me"), d => new LotoGame(n => d(n >= 3))),
            (Lang.T("Đập niêu"), Lang.T("← →: đi qua lại · Space: đập"), d => new PotSmash(n => d(n >= 3))),
            (Lang.T("Nướng xiên"), Lang.T("← →: chọn phần · Space: lật, gắp ra"), d => new SkewerGrill(n => d(n >= 3))),
            (Lang.T("Nướng kẹo dẻo"), Lang.T("Đè Space: hạ que xuống gần lửa · thả ra: nhấc lên"), d => new MarshRoast(n => d(n == 5))),
            (Lang.T("Gói bông"), Lang.T("← →: chọn · Space: lấy bông, đổi giấy · ↓: rút bớt một bông · Enter: buộc nơ"), d => new BouquetWrap(n => d(n >= 3))),
            (Lang.T("Chụp hình giùm"), Lang.T("Mũi tên, chuột: rê máy · Enter: kêu nhìn máy · Space: chụp"), d => new FlowerPhoto(n => d(n >= 3))),
            (Lang.T("Cắt bánh"), Lang.T("← →, chuột: đưa dao · Space: cắt"), d => new CakeCut(n => d(n >= 3))),
            (Lang.T("Bóng chuyền bãi biển"), Lang.T("Mũi tên, giữ chuột: chạy tới vòng tròn · Space: nhảy đập"), d => new BeachVolley(n => d(n >= 3))),
            (Lang.T("Lên hát với ban nhạc"), Lang.T("Giữ chuột hoặc Space: hát · rê lên xuống theo nốt"), d => new SongStage(UnityEngine.Random.Range(0, SongStage.Bai.Length), false, n => d(n >= 3))),
        });
        static readonly string[] last = new string[All.Length]; // kết quả lần thử gần nhất, không lưu ra đĩa

        readonly Game g;

        public MinigameMenu(Game g, Action back)
        {
            this.g = g;
            title = Lang.T("Thử minigame");
            sub = Lang.T("Enter hoặc phím số: chơi · Esc: quay lại (đang chơi cũng thoát được)");
            onBack = back;
            for (int i = 0; i < All.Length; i++)
            {
                int k = i;
                var it = Add(All[k].name, () => Play(k), All[k].hint);
                it.value = () => last[k] ?? "";
            }
        }

        public static int Count => All.Length;
        // chụp thử: mở thẳng minigame thứ k (Shot "mini<k>")
        public static void Launch(Game g, int k) => g.ui.minigame = new MinigameTest(All[k].make, () => { }, w => { });

        void Play(int k)
        {
            g.ui.minigame = new MinigameTest(All[k].make, () => g.ui.minigame = this, w =>
            {
                last[k] = w ? Lang.T("thắng") : Lang.T("thua");
                g.ui.minigame = new MinigameResult(All[k].name, w, () => Play(k), () => g.ui.minigame = this);
            });
        }
    }

    // Bọc minigame đang thử để Esc thoát ngang được (trong cốt truyện thì không cho thoát).
    class MinigameTest : IMinigame
    {
        public readonly IMinigame inner;
        readonly Action quit;

        public MinigameTest(Func<Action<bool>, IMinigame> make, Action quit, Action<bool> done) { inner = make(done); this.quit = quit; }

        public void Key(int n) => inner.Key(n);

        public virtual void Draw(Ui u, float dt)
        {
            if (Inp.Down(K.Esc)) { Sfx.Play("click"); quit(); return; }
            inner.Draw(u, dt);
        }
    }

    class MinigameResult : MenuScreen
    {
        public MinigameResult(string name, bool win, Action again, Action back)
        {
            title = win ? Lang.T("Thắng!") : Lang.T("Thua!");
            sub = name;
            onBack = back;
            Add(Lang.T("Chơi lại"), again);
            Add(Lang.T("Chọn minigame khác"), back);
        }
    }

    public class SettingsMenu : MenuScreen
    {
        public SettingsMenu(Game g, Action back)
        {
            title = Lang.T("Cài đặt");
            onBack = back;
            var m = Add(Lang.T("Nhạc nền"), null, Music.On ? Lang.T(Music.CREDIT) : null); m.value = () => Mathf.RoundToInt(Sfx.musicVol * 100) + "%";
            m.adj = d => Sfx.SetVolumes(Sfx.musicVol + d * .1f, Sfx.fxVol);
            var f = Add(Lang.T("Hiệu ứng âm thanh"), null); f.value = () => Mathf.RoundToInt(Sfx.fxVol * 100) + "%";
            f.adj = d => { Sfx.SetVolumes(Sfx.musicVol, Sfx.fxVol + d * .1f); Sfx.Play("coin"); };
            if (Pad.Touch)
            {
                var ar = Add(Lang.T("Kiểu lái"), null, Lang.T("Cần xoay: kéo ngón tay theo hướng muốn chạy · Mũi tên: bấm 4 nút hướng"));
                ar.value = () => Pad.Arrows ? Lang.T("Mũi tên") : Lang.T("Cần xoay"); ar.adj = _ => Pad.Arrows = !Pad.Arrows;
            }
            else
            {
                var dr = Add(Lang.T("Kiểu lái"), null, Lang.T("Dễ: bấm hướng nào xe chạy hướng đó · Cổ điển: trái/phải xoay đầu xe"));
                dr.value = () => g.easy ? Lang.T("Dễ") : Lang.T("Cổ điển"); dr.adj = _ => g.SetDrive(!g.easy);
            }
            var hn = Add(Lang.T("Gợi ý cho người mới"), null); hn.value = () => Tutorial.Enabled ? Lang.T("Bật") : Lang.T("Tắt");
            hn.adj = _ => Tutorial.Enabled = !Tutorial.Enabled;
            if (!Web.On && !Web.Phone) // trang web có nút phóng to riêng
            {
                var fs = Add(Lang.T("Toàn màn hình"), null); fs.value = () => Screen.fullScreen ? Lang.T("Bật") : Lang.T("Tắt");
                fs.adj = _ => Screen.fullScreen = !Screen.fullScreen;
            }
            if (Game.TEST_KEYS)
            {
                var am = Add(Lang.T("Mở hết map (test)"), null, Lang.T("Bỏ giới hạn cấp khi qua cầu sang map khác, để thử đủ các map"));
                am.value = () => Maps.AllOpen ? Lang.T("Bật") : Lang.T("Tắt"); am.adj = _ => Maps.AllOpen = !Maps.AllOpen;
            }
            Add(Lang.T("Quay lại"), back);
        }
    }

    public class HelpScreen : MenuScreen
    {
        static string[] Lines => RealTime.On ? _Rt.V : _Lines.V;
        // bản giờ thật: luật khác bản thường (không có hết ngày, lễ theo lịch thật), kể đúng những gì đang có
        static readonly Tr<string[]> _Rt = new Tr<string[]>(() => new string[]
        {
            Lang.T("Phố chạy theo giờ thật, một ngày phố dài 5 tiếng 40 phút. Tắt game thì phố vẫn chạy. Đi vắng bao lâu cũng không bị phạt, chơi mười phút rồi nghỉ cũng được."),
            Lang.T("W A S D / mũi tên: lái xe · Space: thắng gấp"),
            Lang.T("Click đơn hoặc 1 2 3: nhận đơn · Tab: điện thoại, bản đồ nhỏ"),
            Lang.T("Điểm cam: quán lấy hàng (đứng yên chờ làm món) · điểm xanh: nhà khách"),
            Lang.T("Dừng gần quán thấy mũi tên vàng: Enter, E hoặc click mũi tên để vào quán, cây xăng · chạy xe vào cửa nhà là về phòng · Q: túi đồ · H: còi · F: xuống xe đi bộ / lên lại xe (xe dựng chỗ nào nằm yên chỗ đó, có chấm xanh trên bản đồ) · Esc/P: tạm dừng"),
            Lang.T("Về phòng có khi gặp khách ngồi chờ: mời ly nước, nói vài câu. Ghé nhiều lần thì người ta tặng đồ cho phòng."),
            Lang.T("Trong phòng bấm Kê đồ để dời món. Chật quá thì thả bớt vô thùng đồ, lúc nào lấy ra cũng được."),
            Lang.T("Điện thoại, mục Hôm nay: lát nữa phố có gì. Mục Album: sổ làm quen phố, sổ khách ghé, góp xóm, ảnh, sổ cá, sổ vỏ sò."),
            Lang.T("Dư tiền thì góp cho công viên ở cái bảng gỗ: đèn, bồn hoa, góc đọc sách, khu chơi con nít, đài phun nước. Đủ tiền là thợ làm, tính theo giờ thật."),
            Lang.T("Thắng gấp, ổ gà, va chạm làm đổ trà sữa, nát bánh. Đồ nóng để lâu sẽ nguội."),
            Lang.T("Mưa: đường trơn, hàng dễ ướt (bạt hoặc áo mưa giấy che được), đơn +30%. Bão: ngập, đơn x2."),
            Lang.T("Vượt đèn đỏ chỗ có CSGT là bị phạt. Hết xăng thì dắt xe rất chậm."),
            Lang.T("Độ no tụt dần: ăn ở quán hoặc nấu ở phòng. Đói lả thì app khoá đơn. Đau bụng, cảm: mua thuốc ở nhà thuốc. Ngủ ở phòng để hồi sức."),
            Lang.T("App Giao Lẹ nghỉ từ 23 giờ tới 6 giờ sáng giờ phố, chừng 1 tiếng 40 phút thật. Lúc đó đi câu, dạo phố, kê phòng hay nấu ăn đều được."),
            Lang.T("Mỗi đơn được 1–5 XP. Cấp 2 qua cầu sang Xóm Hẻm Rối, cấp 3 sang Biển Hạnh Phúc: chạy ra cầu ở rìa map. Map xa trả nhiều tiền hơn."),
            Lang.T("Cấp cao nhất là 6. Cấp 4: bấm R đổi bảng đơn mỗi ngày một lần. Cấp 5, 6: có đơn VIP, giao đạt 5 sao thì tiền ship nhân đôi."),
            Lang.T("Khách quen có tim: giao đúng giờ, ghé nhà nói chuyện, tặng món nấu. Bấm trái tim trên điện thoại để xem ai thích gì, ai đang nhờ việc."),
            Lang.T("Tiền trọ đóng 28 ngày thật một lần, Dì Nga nhắc trước 3 ngày. Trễ thì khất, dì không cúp điện."),
            Lang.T("Tòa nhà có tên trên bản đồ đều vào được: bưu điện, trạm cứu hỏa, công trình, sân khấu biển... có việc làm thêm và đồ để sưu tầm."),
            Lang.T("Lễ theo lịch thật: Trung Thu, Halloween, Giáng Sinh, Tết. Đêm 31/12 lên sân thượng coi pháo bông. Đơn lễ trả thêm 30% và tặng vé hội chợ."),
            Lang.T("Hội chợ đêm ở công viên thị trấn Hội Phố mở 17h–22h, 7 ngày phố một lần và cả mùa lễ: chơi lấy vé, đổi vé lấy đồ phòng, còi lạ, bộ đồ mùa lễ."),
            Lang.T("Đơn đặc biệt có câu chuyện, lựa chọn và minigame. Bạn chọn sao thì người ta nhớ vậy."),
            Lang.T("Bán đồ: vô tiệm nào cũng được, bấm đồ trong khung túi (hoặc B). Món tự nấu bán đủ giá, nấu ngon thì giá còn cao hơn; đồ khác bán lại 80%."),
        });
        static readonly Tr<string[]> _Lines = new Tr<string[]>(() => new string[]
        {
            Lang.T("W A S D / mũi tên: lái xe · Space: thắng gấp"),
            Lang.T("Click đơn hoặc 1 2 3: nhận đơn · Tab: điện thoại, bản đồ nhỏ"),
            Lang.T("Dừng gần quán thấy mũi tên vàng: Enter, E hoặc click mũi tên để vào quán, cây xăng · chạy xe vào cửa nhà là về phòng · Q: túi đồ · H: còi · F: xuống xe đi bộ / lên lại xe (xe dựng chỗ nào nằm yên chỗ đó, có chấm xanh trên bản đồ) · Esc/P: tạm dừng"),
            Lang.T("Điểm cam: quán lấy hàng (đứng yên chờ làm món) · điểm xanh: nhà khách"),
            Lang.T("Thắng gấp, ổ gà, va chạm làm đổ trà sữa, nát bánh. Đồ nóng để lâu sẽ nguội."),
            Lang.T("Mưa: đường trơn, hàng dễ ướt (bạt hoặc áo mưa giấy che được), đơn +30%. Bão: ngập, đơn x2."),
            Lang.T("Vượt đèn đỏ chỗ có CSGT là bị phạt. Hết xăng thì dắt xe rất chậm."),
            Lang.T("Mỗi đơn được 1–5 XP. Cấp 2 qua cầu sang Xóm Hẻm Rối, cấp 3 sang Biển Hạnh Phúc: chạy ra cầu ở rìa map. Map xa trả nhiều tiền hơn."),
            Lang.T("Cấp cao nhất là 6. Cấp 4: bấm R đổi bảng đơn mỗi ngày một lần. Cấp 5, 6: có đơn VIP, giao đạt 5 sao thì tiền ship nhân đôi."),
            Lang.T("Khách quen có tim: giao đúng giờ, ghé nhà nói chuyện, tặng món nấu. Bấm trái tim trên điện thoại để xem ai thích gì, ai đang nhờ việc."),
            Lang.T("Tiền trọ đóng 28 ngày một lần, Dì Nga nhắc trước 3 ngày. Khất quá 2 ngày thì bị cúp điện, không nấu ăn được."),
            Lang.T("Tòa nhà có tên trên bản đồ đều vào được: bưu điện, trạm cứu hỏa, công trình, sân khấu biển... có việc làm thêm và đồ để sưu tầm."),
            Lang.T("Một năm có 4 mùa lễ, mỗi mùa 3 ngày: Trung Thu (ngày 12), Halloween (ngày 40), Giáng Sinh (ngày 68), Tết (ngày 96). Đơn lễ trả thêm 30% và tặng vé hội chợ."),
            Lang.T("Hội chợ đêm ở công viên thị trấn, 17h–22h mỗi Chủ nhật và cả mùa lễ: chơi lấy vé, đổi vé lấy đồ phòng, còi lạ, bộ đồ mùa lễ. Sạp lễ bán nguyên liệu nấu món lễ."),
            Lang.T("Đơn đặc biệt có câu chuyện, lựa chọn và minigame. Lương tâm, danh tiếng quyết định kết thúc."),
            Lang.T("Độ no tụt dần: ăn ở quán hoặc nấu mì ở nhà. Đói lả thì app khoá đơn, mất sức khỏe."),
            Lang.T("Bán đồ: vô tiệm nào cũng được, bấm đồ trong khung túi (hoặc B). Món tự nấu bán đủ giá, nấu ngon thì giá còn cao hơn; đồ khác bán lại 80%."),
            Lang.T("Sức khỏe thấp thì chạy chậm. Đau bụng, cảm: mua thuốc ở nhà thuốc. Ngủ ở nhà để hồi sức."),
            Lang.T("Ngày chỉ hết khi đi ngủ. Thức quá khuya là gật gù, 2 giờ sáng sẽ ngất ngoài đường."),
        });

        const int PW = Ui.SW - 60, ROWS = 14;   // bề rộng bảng, số hàng chữ mỗi trang
        public int page;
        List<List<(string s, bool first)>> pages;

        public HelpScreen(Action back)
        {
            title = Lang.T("Hướng dẫn");
            onBack = back;
            Add(Lang.T("Quay lại"), back);
        }

        // ngắt dòng theo bề rộng bảng, mục nào không đủ chỗ thì sang trang
        void Layout(Ui u)
        {
            pages = new List<List<(string, bool)>> { new List<(string, bool)>() };
            foreach (var l in Lines)
            {
                var w = u.F10.Wrap(l, PW - 50);
                if (pages[pages.Count - 1].Count + w.Count > ROWS) pages.Add(new List<(string, bool)>());
                for (int i = 0; i < w.Count; i++) pages[pages.Count - 1].Add((w[i], i == 0));
            }
        }

        public override void Draw(Ui u, float dt)
        {
            Nav();
            if (pages == null) Layout(u);
            if (Inp.Down(K.Left) && page > 0) { page--; Sfx.Play("click"); }
            if (Inp.Down(K.Right) && page < pages.Count - 1) { page++; Sfx.Play("click"); }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            c.Text(Art.F24, title, Ui.SW / 2, 8, Pal.White, 1);
            GridShop.Wood(c, 30, 42, PW, 264);
            int y = 49;
            foreach (var (s, first) in pages[page])
            {
                if (first) c.Fill(42, y + 6, 3, 3, Pal.WallYLight);
                c.TextOutlined(u.F10, s, 52, y, Pal.White, 0);
                y += 15;
            }
            var br = new RectInt(Ui.SW / 2 - 70, 318, 140, 22);
            GridShop.WoodBtn(c, br, Inp.Over(br));
            c.TextOutlined(u.F10, Lang.T("Quay lại (Enter)"), Ui.SW / 2, 322, Pal.White);
            for (int d = -1; d <= 1; d += 2)
            {
                if (page + d < 0 || page + d >= pages.Count) continue;
                var ar = new RectInt(Ui.SW / 2 + (d < 0 ? -110 : 80), 318, 30, 22);
                GridShop.WoodBtn(c, ar, Inp.Over(ar));
                c.TextOutlined(u.F10, d < 0 ? "←" : "→", ar.x + 15, 322, Pal.White);
                if (Inp.ClickIn(ar)) { page += d; Sfx.Play("click"); return; }
            }
            c.TextOutlined(u.F10, (page + 1) + "/" + pages.Count, Ui.SW - 34, 322, Pal.ConcreteLight, 2);
            if (Inp.ClickIn(br)) Activate();
        }
    }

    // Tiệm cuối ngày: tab Nâng cấp / Vật phẩm. ←/→ đổi tab, ↑/↓ chọn, Enter mua, Esc xong.
    public class ShopScreen : IMinigame
    {
        readonly Game g;
        readonly Action onDone;
        int tab, sel, frames;
        string note;
        float noteT;

        public ShopScreen(Game g, Action onDone) { this.g = g; this.onDone = onDone; }

        int Count => tab == 0 ? Upgrades.Defs.Count : Bag.Defs.Length;

        public void Key(int n)
        {
            if (frames < 2) return;
            if (n == -1 || n == -2) Buy();
            else if (n >= 0 && n < Count) { sel = n; Buy(); }
        }

        void Say(string s) { note = s; noteT = 2.5f; }

        void Buy()
        {
            if (tab == 0)
            {
                int i = sel;
                var d = Upgrades.Defs[i];
                if (Upgrades.Maxed(i)) { Say(d.name + Lang.T(" đã là loại xịn nhất.")); Sfx.Play("click", .6f, .7f); return; }
                int p = d.price[Upgrades.lv[i]];
                if (g.money < p) { Say(Lang.T("Không đủ tiền mua ") + d.lvName[Upgrades.lv[i] + 1] + "."); Sfx.Play("click", .6f, .7f); return; }
                g.money -= p; Upgrades.lv[i]++;
                Sfx.Play("cash");
                Say(Lang.T("Đã mua ") + d.lvName[Upgrades.lv[i]] + "!");
            }
            else
            {
                string err = Bag.Buy(g, sel);
                if (err != null) { Say(err); Sfx.Play("click", .6f, .7f); }
                else Say(Lang.T("Bỏ vào túi: ") + Bag.Defs[sel].name + ".");
            }
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            noteT -= dt;
            if (frames >= 2)
            {
                if (Inp.Down(K.Left) || Inp.Down(K.Right) || Inp.Down(K.Tab)) { tab ^= 1; sel = 0; Sfx.Play("click"); }
                if (Inp.Down(K.Up)) { sel = (sel + Count - 1) % Count; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { sel = (sel + 1) % Count; Sfx.Play("click"); }
                if (Inp.Down(K.Esc)) { Sfx.Play("select"); onDone(); return; }
            }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, 215));
            c.Text(Art.F24, Lang.T("Tiệm Shipper"), 20, 10, Pal.WallYLight);
            c.Text(u.F12, Lang.T("Tiền: ") + Data.K(g.money), SW - 20, 16, g.money < 0 ? Pal.RedLight : Pal.White, 2);

            string[] tabs = { Lang.T("Nâng cấp xe"), Lang.T("Vật phẩm") };
            for (int i = 0; i < 2; i++)
            {
                u.Nine(i == tab ? "button" : "panel", 20 + i * 132, 46, 128, 22);
                c.Text(u.F10, tabs[i], 84 + i * 132, 50, i == tab ? Pal.White : Pal.Outline, 1);
            }
            c.Text(u.F10, Lang.T("← → đổi tab"), 290, 50, Pal.Concrete);

            int y = 76;
            string detail = "";
            for (int i = 0; i < Count; i++)
            {
                bool s = i == sel;
                string name, cur, price;
                bool dim;
                if (tab == 0)
                {
                    var d = Upgrades.Defs[i];
                    int lv = Upgrades.lv[i];
                    name = d.name; cur = d.lvName[lv];
                    dim = Upgrades.Maxed(i);
                    price = dim ? Lang.T("tối đa") : Data.K(d.price[lv]);
                    if (s) detail = dim ? d.name + ": " + cur + Lang.T(", đã là loại xịn nhất.") : Lang.T("Lên ") + d.lvName[lv + 1] + ": " + d.desc[lv] + ".";
                }
                else
                {
                    var d = Bag.Defs[i];
                    name = d.name; cur = Lang.T("có ") + Bag.n[i];
                    dim = Bag.RoomFor(i) < d.per;
                    price = Data.K(d.price);
                    if (s) detail = d.name + ": " + d.desc + Lang.T(". Dùng trong ca bằng phím Q.");
                }
                u.Nine(s ? "button" : "panel", 20, y, 420, 22);
                var col = s ? Pal.White : Pal.Outline;
                c.Text(u.F10, (i + 1) + ". " + name, 32, y + 4, col);
                c.Text(u.F10, cur, 200, y + 4, s ? Pal.WallYLight : Pal.TealDark);
                c.Text(u.F10, price, 428, y + 4, dim ? Pal.Concrete : s ? Pal.WallYLight : Pal.Red, 2);
                y += 25;
            }
            // khung mô tả
            u.Nine("panel", 452, 76, 168, 170);
            var lines = u.F10.Wrap(detail, 150);
            for (int i = 0; i < lines.Count && i < 10; i++) c.Text(u.F10, lines[i], 462, 84 + i * 14, Pal.Outline);
            if (noteT > 0) c.TextOutlined(u.F10, note, SW / 2, SH - 52, Pal.WallYLight);
            u.Nine("button", SW / 2 - 90, SH - 32, 180, 22);
            c.Text(u.F10, Lang.T("Xong, đi ngủ (Esc)"), SW / 2, SH - 28, Pal.White, 1);
            c.Text(u.F10, Lang.T("↑↓ chọn · Enter: mua"), 20, SH - 26, Pal.Concrete);
        }
    }
}
