// Hội chợ đêm ở công viên thị trấn (PLAN_1.3.md phần B): mở 17h–22h trong 3 ngày lễ và mỗi Chủ nhật.
// Ba trò: ném lon, phóng phi tiêu bong bóng, vớt cá. Mỗi lượt 20k hoặc 1 vé, mỗi trò 3 lượt một tối, thắng được 1–5 vé.
// Quầy đổi vé: gấu bông, bể cá, còi lạ, bộ áo-mũ-thùng và đồ hiếm của đúng mùa lễ đang diễn ra.
// Bản giờ thật (PLAN_LE.md): trong mùa lễ, công viên bốn khu phố mỗi nơi có thêm một quầy riêng, mở từ sáng: ném vòng (MgVong.cs), lô tô (MgLoto.cs), đập niêu (MgNieu.cs), ném rổ. Mỗi quầy có một món quà đổi bằng vé.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class Fair
    {
        // --- chỉnh ở đây ---
        public const int OPEN = 17, CLOSE = 22, COST = 20000, PLAYS = 3, SKIN_COST = 50, RARE_COST = 30;
        static readonly (string id, int cost)[] Furn = { ("gau-bong", 45), ("be-ca", 60) };
        public static readonly string[] Horns = { "", "coi-vit", "coi-ga", "coi-tau" }; // Life "horn": còi đang gắn; "horn:<n>": đã đổi
        static readonly int[] HornCost = { 0, 15, 20, 25 };
        public static string HornName(int i) => i == 1 ? Lang.T("Còi vịt") : i == 2 ? Lang.T("Còi gà gáy") : i == 3 ? Lang.T("Còi tàu hỏa") : Lang.T("Còi zin");

        static readonly string[] Ids = { "can", "balloon", "prize", "fish" };
        static readonly float[] LX = { 2.6f, 6f, 11.9f, 15.3f };

        // quầy riêng của từng khu (chỉ số là map), món quà đổi vé ở quầy đó
        static readonly string[] Khu = { null, "vong", "loto", "nieu", "ro" };
        static readonly (string mon, int ve)[] Qua = { (null, 0), ("le-chai", 40), ("le-to", 40), ("le-nieu", 45), ("le-ro", 50) };
        const int MO_SOM = 9;
        public static bool OfTown(string id) => Array.IndexOf(Khu, id) < 1;

        public static bool Day(int day) => day % 7 == 0 || Season.Of(day) >= 0;
        public static string NameOf(string id) => id == "vong" ? Lang.T("Ném vòng") : id == "loto" ? Lang.T("Lô tô") : id == "nieu" ? Lang.T("Đập niêu") : id == "ro" ? Lang.T("Ném rổ") : id == "can" ? Lang.T("Ném lon") : id == "balloon" ? Lang.T("Phi tiêu bong bóng") : id == "fish" ? Lang.T("Vớt cá") : Lang.T("Quầy đổi vé");

        public static List<(string id, Vector2 pos)> Stalls(World w)
        {
            var l = new List<(string, Vector2)>();
            var b = Season.Park(w);
            if (b == null) return l;
            if (!w.map.town) { int m = Array.IndexOf(Maps.All, w.map); if (m > 0 && m < Khu.Length && Le.Here(w) && Season.Now >= 0) l.Add((Khu[m], new Vector2((b.ox + LX[3]) * World.T, (b.oy + 9.8f) * World.T))); return l; }
            for (int i = 0; i < 4; i++) l.Add((Ids[i], new Vector2((b.ox + LX[i]) * World.T, (b.oy + 9.8f) * World.T)));
            return l;
        }
        /// <summary>bữa nay công viên map này có quầy trò chơi không</summary>
        public static bool Here(World w) => w.map.town ? Day(Game.I.day) : Le.Here(w) && Season.Now >= 0;

        static int Played(string id) => Life.Today("hc:" + id) ? Life.N("hcn:" + id) : 0;

        public static void Enter(Game g, string id)
        {
            if (id == "prize") { Prizes(g); return; }
            if (!OfTown(id)) { Corner(g, id); return; }
            if (g.Hour < OPEN || g.Hour >= CLOSE) { g.ui.Toast(Lang.T("Hội chợ mở 17h–22h, tối quay lại nha")); return; }
            int left = PLAYS - Played(id);
            string t = NameOf(id), who = Lang.T("Cô giữ trò");
            if (left <= 0) { Life.Say(g, t, "khach-nu", who, Lang.T("Em chơi ba lượt rồi, nhường người khác nha. Tối khác lại ghé.")); return; }
            string how = id == "can" ? Lang.T("Ba trái banh, sáu cái lon. Bấm lần đầu chọn hướng, bấm lần nữa chọn lực. Ngã hết sáu lon là năm vé.")
                : id == "balloon" ? Lang.T("Tám mũi phi tiêu. Bóng bay lên dần, nhắm trước một chút rồi phóng. Trúng bảy trái trở lên là năm vé.")
                : Lang.T("Vợt bằng giấy thôi nghen. Nhúng xuống là giấy thấm nước, để lâu hay kéo mạnh là rách. Canh cá bơi vô giữa vợt rồi nhấc lên.");
            var opts = new List<(string, Action)>();
            if (g.money >= COST) opts.Add((Lang.T("Chơi một lượt") + " (" + Data.K(COST) + ")", () => { if (Life.Spend(g, COST)) { g.dayS.food += COST; Play(g, id); } }));
            if (Season.Tickets > 0) opts.Add((Lang.T("Trả bằng vé") + " (" + Lang.T("1 vé") + ")", () => { Season.AddTickets(-1); Play(g, id); }));
            opts.Add((Lang.T("Thôi, coi người ta chơi"), null));
            Life.Ask(g, t, "khach-nu", new[] { (who, how + " " + Lang.T("Tối nay em còn ") + left + Lang.T(" lượt.")) }, opts.ToArray());
        }

        // quầy riêng của bốn khu phố
        static void Corner(Game g, string id)
        {
            if (g.Hour < MO_SOM || g.Hour >= CLOSE) { g.ui.Toast(string.Format(Lang.T("Quầy mở {0}h–{1}h"), MO_SOM, CLOSE)); return; }
            int left = PLAYS - Played(id), k = Array.IndexOf(Khu, id); var (mon, ve) = Qua[k]; var d = Town.Def(mon); bool own = Town.Has(mon);
            string t = NameOf(id), who = id == "vong" ? Lang.T("Chú giữ trò") : id == "loto" ? Lang.T("Chị hô lô tô") : id == "nieu" ? Lang.T("Chị giữ trò") : Lang.T("Anh giữ trò"), face = id == "vong" || id == "ro" ? "khach-nam" : "khach-nu";
            string how = left <= 0 ? id == "vong" ? Lang.T("Con chơi ba lượt rồi, nhường người khác nghen. Bữa khác ghé chơi tiếp.") : Lang.T("Em chơi ba lượt rồi, nhường người khác nha. Bữa khác ghé chơi tiếp.")
                : id == "vong" ? Lang.T("Năm cái vòng nha con. Trúng hàng trước một điểm, hàng giữa hai, hàng trong cùng ba điểm.")
                : id == "loto" ? Lang.T("Lựa một tờ đi em. Đủ năm số hàng ngang thì la kinh liền nha, chậm là người ta ăn trước đó.")
                : id == "nieu" ? Lang.T("Nhắm kỹ mấy cái niêu đi rồi chị bịt mắt. Đi theo tiếng người lớn chỉ nha, đừng nghe tụi nhỏ nó chọc.")
                : Lang.T("Năm trái banh nha em. Vô trái nào tính vé trái đó.");
            var opts = new List<(string, Action)>();
            if (left > 0 && g.money >= COST) opts.Add((Lang.T("Chơi một lượt") + " (" + Data.K(COST) + ")", () => { if (Life.Spend(g, COST)) { g.dayS.food += COST; Play(g, id); } }));
            if (left > 0 && Season.Tickets > 0) opts.Add((Lang.T("Trả bằng vé") + " (" + Lang.T("1 vé") + ")", () => { Season.AddTickets(-1); Play(g, id); }));
            if (!own && d != null) opts.Add((string.Format(Lang.T("Đổi {0} ({1} vé, đang có {2})"), d.name, ve, Season.Tickets), () =>
            {
                if (!Trade(ve)) { g.ui.Toast(Lang.T("Chưa đủ vé")); Corner(g, id); return; }
                Town.furn.Add(mon); Room.AutoPlace(mon); g.ui.Toast(Lang.T("Đã chở ") + d.name + Lang.T(" về phòng trọ"));
            }));
            opts.Add((left > 0 ? Lang.T("Thôi, coi người ta chơi") : Lang.T("Để bữa khác"), null));
            Life.Ask(g, t, face, new[] { (who, how) }, opts.ToArray());
        }

        static void Play(Game g, string id)
        {
            int n = Played(id) + 1;
            Life.Mark("hc:" + id); Life.Set("hcn:" + id, n);
            g.ui.minigame = Make(id, t =>
            {
                g.ui.minigame = null;
                Season.AddTickets(t);
                Life.Add("hc_choi");
                g.Skip(10);
                Needs.Buff("vui");
                g.ui.Toast(Lang.T("Được ") + t + Lang.T(" vé hội chợ, đang có ") + Season.Tickets + Lang.T(" vé"));
                Le.Played(g, id); LeKhu.Xong(g, "tro", false);
                if (n < PLAYS && g.Hour < CLOSE) Enter(g, id);
            });
            Sfx.Play("select");
        }

        public static IMinigame Make(string id, Action<int> done) => id == "vong" ? new RingToss(done) : id == "loto" ? new LotoGame(done) : id == "nieu" ? new PotSmash(done) : id == "ro" ? new HoopShot(n => done(Mathf.Max(1, n))) : id == "can" ? new CanToss(done) : id == "balloon" ? new BalloonPop(done) : (FairGame)new FishScoop(done);

        // ---------- quầy đổi vé ----------
        static bool Trade(int cost)
        {
            if (Season.Tickets < cost) return false;
            Season.AddTickets(-cost);
            Sfx.Play("win");
            return true;
        }

        public static void Prizes(Game g)
        {
            g.ui.minigame = new GridShop(g, Lang.T("Quầy đổi vé"), Lang.T("Đổi"), () =>
            {
                var l = new List<GridItem>();
                var f = Season.Cur;
                string Cost(int c) => c + Lang.T(" vé (đang có ") + Season.Tickets + "). ";
                void AddFurn(string id, int cost, string extra)
                {
                    var d = Array.Find(Town.Furn, x => x.id == id);
                    if (d == null) return;
                    bool own = Town.Has(id);
                    l.Add(new GridItem { icon = id, name = d.name, off = own || Season.Tickets < cost, verb = own ? Lang.T("Phòng có rồi") : Lang.T("Đổi ") + cost + Lang.T(" vé"), desc = (own ? "" : Cost(cost)) + d.desc + extra, act = () =>
                    {
                        if (own) return Lang.T("Phòng có rồi");
                        if (!Trade(cost)) return Lang.T("Chưa đủ vé");
                        Town.furn.Add(id);
                        g.ui.Toast(Lang.T("Đã chở ") + d.name + Lang.T(" về phòng trọ"));
                        return null;
                    } });
                }
                if (f != null && f.rare != null)
                {
                    AddFurn(f.rare, RARE_COST, Lang.T(" Hàng hiếm, chỉ có mùa này."));
                    int si = Array.FindIndex(Town.Skins, x => x.id == f.skin);
                    bool own = Town.Owns(0, si);
                    l.Add(new GridItem { icon = "#cloth0:" + si, name = Lang.T("Bộ ") + Town.Skins[si].name, off = own || Season.Tickets < SKIN_COST, verb = own ? Lang.T("Có rồi") : Lang.T("Đổi ") + SKIN_COST + Lang.T(" vé"),
                        desc = (own ? "" : Cost(SKIN_COST)) + Lang.T("Đủ áo khoác, nón, thùng hàng. Đổi xong mặc liền, muốn thay thì ra shop Áo Mới. Chỉ có mùa này."), act = () =>
                    {
                        if (own) return Lang.T("Có rồi");
                        if (!Trade(SKIN_COST)) return Lang.T("Chưa đủ vé");
                        for (int k = 0; k < 3; k++) { Town.skins.Add(k + ":" + f.skin); Town.wear[k] = si; }
                        Town.Apply(); g.P?.Reskin();
                        g.ui.Toast(Lang.T("Đã mặc bộ ") + Town.Skins[si].name);
                        return null;
                    } });
                }
                foreach (var (id, cost) in Furn) AddFurn(id, cost, "");
                for (int i = 1; i < Horns.Length; i++)
                {
                    int k = i;
                    bool own = Life.N("horn:" + k) > 0, on = Life.N("horn") == k;
                    l.Add(new GridItem { icon = Horns[k], name = HornName(k), off = !own && Season.Tickets < HornCost[k], verb = on ? Lang.T("Tháo ra") : own ? Lang.T("Gắn vô") : Lang.T("Đổi ") + HornCost[k] + Lang.T(" vé"),
                        desc = (own ? "" : Cost(HornCost[k])) + Lang.T("Gắn lên xe, bấm H nghe thử. Đổi rồi thì tháo ra gắn vô thoải mái ở quầy này."), act = () =>
                    {
                        if (!own) { if (!Trade(HornCost[k])) return Lang.T("Chưa đủ vé"); Life.Set("horn:" + k, 1); }
                        Life.Set("horn", on ? 0 : k);
                        Sfx.Play(HornSfx);
                        return null;
                    } });
                }
                return l;
            });
            Sfx.Play("select");
        }
        public static string HornSfx { get { int h = Life.N("horn"); return h > 0 && h < Horns.Length ? Horns[h] : "horn"; } }
    }

    // khung chung của ba trò: quầy có mái sọc, dòng nhắc, bảng kết quả
    public abstract partial class FairGame : IMinigame, IPadDone
    {
        public bool PadDone => over;
        readonly Action<int> done;
        protected readonly string title;
        protected string msg;
        protected bool over, space, enter;
        protected float t;
        protected int tickets;
        protected float ax = 320, ay = 180; // con trỏ nhắm: phím mũi tên hoặc chuột
        Vector2Int lastMouse = new Vector2Int(-999, -999);
        static readonly Color32 Cloth = new Color32(0xd2, 0x3c, 0x3c, 255), ClothD = new Color32(0xa4, 0x28, 0x30, 255), Cream = new Color32(0xff, 0xf0, 0xd8, 255), CreamD = new Color32(0xe0, 0xc8, 0xa8, 255);

        protected FairGame(string title, string msg, Action<int> done) { this.title = title; this.msg = msg; this.done = done; }

        public void Key(int n)
        {
            if (over) { if (t > .4f && (n == -1 || n == -2 || n == 0)) done(tickets); return; }
            if (n == -2) space = true;
            if (n == -1) enter = true;
        }

        protected void End(int tk) { if (over) return; over = true; t = 0; tickets = Mathf.Clamp(tk, 1, 5); Sfx.Play((ketQua != null ? tickets == 5 : tickets * 2 > toiDa) ? "win" : "pick"); }

        protected void Aim(float dt, RectInt area, float speed)
        {
            var m = Inp.Mouse2;
            if ((m != lastMouse || Pad.On && Inp.Click) && area.Contains(m)) { if (lastMouse.x > -900 || Pad.On) { ax = m.x; ay = m.y; } }
            lastMouse = m;
            ax += ((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0)) * speed * dt;
            ay += ((Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0)) * speed * dt;
            ax = Mathf.Clamp(ax, area.x, area.xMax); ay = Mathf.Clamp(ay, area.y, area.yMax);
        }

        public void Draw(Ui u, float dt)
        {
            var c = u.c;
            t += dt;
            if (!over) Step(dt);
            space = enter = false;
            veT += dt; if (over) xongT += dt;
            if (VeMoi(u, dt)) return;
            Paint(u, c);
            // dây đèn hội chợ võng dưới mái, nhấp nháy luân phiên
            {
                var bulbs = new[] { new Color32(0xff, 0xd6, 0x5c, 255), new Color32(0xff, 0x7a, 0x6a, 255), new Color32(0x8f, 0xd3, 0xff, 255), new Color32(0x9c, 0xe0, 0x8a, 255) };
                int blink = (int)(t * 3);
                for (int x = 0; x < Ui.SW; x += 2)
                {
                    float f = (x % 160) / 160f; int y = 58 + Mathf.RoundToInt(Mathf.Sin(f * Mathf.PI) * 12);
                    c.Fill(x, y, 2, 1, Pal.Outline);
                    if (x % 20 == 10)
                    {
                        int k = x / 20; bool on = (k + blink) % 3 != 0;
                        c.Fill(x - 1, y + 1, 4, 2, Pal.Outline);
                        c.Fill(x - 1, y + 3, 4, 4, on ? bulbs[k % 4] : Pal.A(bulbs[k % 4], 110));
                        if (on) c.Fill(x, y + 3, 1, 1, Pal.White);
                    }
                }
            }
            // mái sọc, răng cưa bo tròn
            for (int i = 0; i * 32 < Ui.SW; i++)
            {
                Color32 a = i % 2 == 0 ? Cloth : Cream, b = i % 2 == 0 ? ClothD : CreamD;
                c.Fill(i * 32, 0, 32, 46, a); c.Fill(i * 32, 40, 32, 6, b);
                for (int k = 0; k < 8; k += 2) c.Fill(i * 32 + k, 46 + k, 32 - 2 * k, 2, k == 6 ? Pal.Outline : b);
                c.Fill(i * 32, 46, 1, 2, Pal.Outline);
            }
            GridShop.Wood(c, 140, 4, 360, 38);
            c.TextOutlined(u.F12, title, 320, 7, Pal.White);
            c.TextOutlined(u.F10, u.Fit(u.F10, msg, 346), 320, 24, Pal.WallYLight);
            if (!over) return;
            GridShop.Wood(c, 200, 130, 240, 92);
            c.TextOutlined(u.F12, tickets >= 5 ? Lang.T("Hay quá ta!") : tickets >= 3 ? Lang.T("Khá quá ta!") : Lang.T("Có còn hơn không!"), 320, 140, Pal.White);
            c.TextOutlined(u.F10, ArcadeScreen.Playing ? string.Format(Lang.T("{0}/5 điểm"), tickets) : Lang.T("Được ") + tickets + Lang.T(" vé hội chợ"), 320, 162, Pal.WallYLight);
            var r = new RectInt(250, 188, 140, 22);
            GridShop.WoodBtn(c, r, Inp.Over(r));
            c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), 320, 192, Pal.White);
            if (t > .4f && Inp.ClickIn(r)) done(tickets);
        }

        protected abstract void Step(float dt);
        protected abstract void Paint(Ui u, Canvas32 c);
        /// <summary>hình mới ở bản giờ thật (Mg*.cs): vẽ rồi thì trả về true, khỏi vẽ kiểu cũ</summary>
        protected virtual bool VeMoi(Ui u, float dt) => false;
        protected void Xong() { if (t > .4f) done(tickets); }

        protected static readonly Color32 WoodA = new Color32(0xb0, 0x6a, 0x42, 255), WoodB = new Color32(0x9c, 0x5a, 0x38, 255), WoodD = new Color32(0x74, 0x3e, 0x2a, 255), WoodL = new Color32(0xd0, 0x8a, 0x58, 255);
        // vách gỗ phía sau quầy
        protected static void Wall(Canvas32 c, int y0, int y1, Color32 a, Color32 b)
        {
            c.Fill(0, y0, Ui.SW, y1 - y0, a);
            for (int x = 0; x < Ui.SW; x += 40) { c.Fill(x, y0, 2, y1 - y0, b); c.Fill(x + 20, y0 + (x / 40 % 3) * 46, 2, 30, b); }
            // ván ngang: mép sáng/tối mỗi 24 px, mắt gỗ rải thưa
            var hi = new Color32((byte)Mathf.Min(255, a.r + 14), (byte)Mathf.Min(255, a.g + 14), (byte)Mathf.Min(255, a.b + 14), 255);
            for (int y = y0 + 23; y < y1; y += 24) { c.Fill(0, y, Ui.SW, 1, b); c.Fill(0, y + 1, Ui.SW, 1, hi); }
            for (int k = 0; k < 18; k++) { int kx = (k * 149 + 37) % Ui.SW, ky = y0 + 8 + (k * 61) % Mathf.Max(1, y1 - y0 - 16); c.Fill(kx, ky, 5, 2, b); c.Fill(kx + 1, ky + 2, 3, 1, b); }
        }
        protected static void Plank(Canvas32 c, int x, int y, int w, int h)
        {
            c.Fill(x, y, w, h, Pal.Outline); c.Fill(x + 2, y + 2, w - 4, h - 4, WoodA); c.Fill(x + 2, y + 2, w - 4, 2, WoodL); c.Fill(x + 2, y + h - 6, w - 4, 4, WoodD);
        }
    }

    // ---------- Ném lon: bấm lần một chọn hướng, lần hai chọn lực ----------
    public partial class CanToss : FairGame
    {
        const int THROWS = 3, SHELF = 224, S = 4; // lon vẽ phóng S lần
        class Can { public float x, y, vx, vy, rot; public int row, col; public bool down; }
        readonly List<Can> cans = new List<Can>();
        int balls = THROWS, phase; // 0 ngắm hướng, 1 chọn lực, 2 banh bay, 3 chờ lon rơi
        float ph, aim, power, fly;
        const float W = 24, H = 28;

        public CanToss(Action<int> done) : base(Lang.T("Ném lon"), Lang.T("Space: chọn hướng"), done)
        {
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 3 - r; i++)
                    cans.Add(new Can { row = r, col = i, x = 320 + (i - (2 - r) / 2f) * W, y = SHELF - r * H });
        }

        int Down { get { int n = 0; foreach (var k in cans) if (k.down) n++; return n; } }
        float AimX => 320 + Mathf.Sin(ph * 2.3f) * 74;
        float Pow => Mathf.PingPong(ph * 1.25f, 1);

        protected override void Step(float dt)
        {
            ph += dt;
            foreach (var k in cans) if (k.down) { k.vy += 620 * dt; k.x += k.vx * dt; k.y += k.vy * dt; }
            if (phase == 0 && space && t > .25f) { aim = AimX; phase = 1; ph = 0; Sfx.Play("click"); msg = Lang.T("Space: chọn lực, vạch xanh là vừa"); }
            else if (phase == 1 && space && ph > .12f) { power = Pow; phase = 2; fly = 0; balls--; Sfx.Play("select"); }
            else if (phase == 2 && (fly += dt * 2.6f) >= 1) { Hit(); phase = 3; ph = 0; }
            else if (phase == 3 && ph > 1.1f)
            {
                if (balls == 0 || Down == 6) { int d = Down; End(d >= 6 ? 5 : d >= 5 ? 4 : d >= 3 ? 3 : d >= 1 ? 2 : 1); msg = Lang.T("Ngã ") + d + Lang.T("/6 lon"); return; }
                phase = 0; ph = Random.value * 3; msg = Lang.T("Space: chọn hướng");
            }
        }

        // điểm rơi: lực yếu thì trúng kệ, mạnh quá thì bay qua đầu
        float HitY => SHELF - 14 - (power - .42f) * 190;
        void Hit()
        {
            float y = HitY;
            int n = 0;
            foreach (var k in cans)
                if (!k.down && Mathf.Abs(k.x - aim) < W / 2 + 7 && Mathf.Abs(k.y - H / 2 - y) < H / 2 + 7) { Fall(k, (k.x - aim) * 9); n++; }
            // lon mất chân thì đổ theo
            for (int pass = 0; pass < 2; pass++)
                foreach (var k in cans)
                {
                    if (k.down || k.row == 0) continue;
                    foreach (var q in cans)
                        if (q.down && q.row == k.row - 1 && (q.col == k.col || q.col == k.col + 1)) { Fall(k, (k.x - q.x) * 5); n++; break; }
                }
            msg = n == 0 ? (y > SHELF ? Lang.T("Nhẹ tay quá, trúng cái kệ!") : y < SHELF - 3 * H ? Lang.T("Mạnh quá, bay luôn ra ngoài!") : Lang.T("Hụt rồi!")) : Lang.T("Trúng ") + n + Lang.T(" lon!");
            Sfx.Play(n > 0 ? "crash" : "lose", n > 0 ? .5f : .4f, n > 0 ? 1.5f : 1.2f);
        }
        static void Fall(Can k, float vx) { k.down = true; k.vx = vx + Random.Range(-30f, 30f); k.vy = -120 - Random.value * 90; }

        protected override void Paint(Ui u, Canvas32 c)
        {
            Wall(c, 0, 300, new Color32(0x3c, 0x52, 0x7c, 255), new Color32(0x32, 0x44, 0x68, 255));
            for (int i = 0; i < 4; i++) { int x = 54 + i * 178 - (i > 1 ? 4 : 0); var im = Art.Img("fest/" + (i % 2 == 0 ? "lantern-red" : "lantern-yellow")); TopView.Blit(c, im, x, 110, 2); }
            Plank(c, 200, SHELF, 240, 18); c.Fill(216, SHELF + 18, 10, 58, WoodD); c.Fill(414, SHELF + 18, 10, 58, WoodD);
            var can = Art.Img("fest/can");
            foreach (var k in cans) if (k.y < 330) TopView.Blit(c, can, (int)k.x, (int)k.y + (k.down ? 0 : 1), S);
            if (phase == 0 || phase == 1)
            {
                int x = (int)(phase == 0 ? AimX : aim);
                for (int y = 128; y < SHELF; y += 10) c.Fill(x - 1, y, 2, 5, Pal.A(Pal.WallYLight, 200));
                Ui.Arrow(c, x, 112, false);
            }
            if (phase == 2)
            {
                float k = fly, y = Mathf.Lerp(330, HitY, k) - Mathf.Sin(k * Mathf.PI) * 70;
                int r = Mathf.RoundToInt(Mathf.Lerp(13, 6, k));
                Ball(c, (int)Mathf.Lerp(320, aim, k), (int)y, r);
            }
            Plank(c, 0, 288, Ui.SW, 72);
            for (int i = 0; i < balls; i++) Ball(c, 40 + i * 30, 322, 10);
            // thanh lực
            int bx = 220, bw = 200;
            c.Fill(bx - 3, 312, bw + 6, 20, Pal.Outline); c.Fill(bx, 315, bw, 14, new Color32(0x4a, 0x1c, 0x24, 255));
            c.Fill(bx + (int)(bw * .32f), 315, (int)(bw * .42f), 14, Pal.Orange); c.Fill(bx + (int)(bw * .42f), 315, (int)(bw * .2f), 14, Pal.LeafLight);
            float pv = phase == 1 ? Pow : phase >= 2 ? power : 0;
            if (phase > 0) c.Fill(bx + (int)(bw * pv) - 2, 309, 4, 26, Pal.White);
            c.TextOutlined(u.F10, Lang.T("Lực"), bx - 12, 314, Pal.White, 2);
            c.TextOutlined(u.F12, Down + "/6", 600, 314, Pal.White, 2);
        }

        static void Ball(Canvas32 c, int x, int y, int r)
        {
            for (int j = -r; j <= r; j++)
            {
                int w = Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j));
                c.Fill(x - w, y + j, 2 * w + 1, 1, Pal.Outline);
                if (w > 2 && Mathf.Abs(j) < r - 1) { c.Fill(x - w + 2, y + j, 2 * w - 3, 1, Pal.OrangeLight); if (j < 0) c.Fill(x - w / 2, y + j, w / 2, 1, Pal.WallYLight); }
            }
        }
    }

    // ---------- Phi tiêu bong bóng ----------
    public partial class BalloonPop : FairGame
    {
        const int DARTS = 8;
        const float TIME = 32;
        class Bal { public float x, y, v, ph; public int k; public float pop; }
        readonly List<Bal> bals = new List<Bal>();
        int darts = DARTS, hits;
        float time = TIME, spawn, fly = -1, fx, fy;
        static readonly RectInt Area = new RectInt(70, 70, 500, 200);
        public BalloonPop(Action<int> done) : base(Lang.T("Phi tiêu bong bóng"), Lang.T("Mũi tên hoặc chuột: nhắm · Space hoặc click: phóng"), done) { for (int i = 0; i < 5; i++) Add(120 + i * 30); }

        void Add(float y) => bals.Add(new Bal { x = Random.Range(100f, 540f), y = y, v = Random.Range(26f, 46f) + hits * 2, ph = Random.value * 6, k = Random.Range(0, 5) });

        protected override void Step(float dt)
        {
            time -= dt;
            Aim(dt, Area, 210);
            if ((spawn -= dt) <= 0) { spawn = .75f; if (bals.Count < 9) Add(312); }
            foreach (var b in bals)
            {
                if (b.pop > 0) { b.pop += dt; continue; }
                b.y -= b.v * dt; b.x += Mathf.Sin(t * 1.7f + b.ph) * 16 * dt;
            }
            bals.RemoveAll(b => b.y < 40 || b.pop > .25f);
            if (fly < 0 && darts > 0 && t > .3f && (space || Inp.Click && Area.Contains(Inp.Mouse2))) { fly = 0; fx = ax; fy = ay; darts--; Sfx.Play("select", .7f, 1.4f); }
            if (fly >= 0 && (fly += dt * 5.5f) >= 1)
            {
                fly = -1;
                Bal best = null;
                foreach (var b in bals) if (b.pop <= 0 && Mathf.Abs(b.x - fx) < 15 && Mathf.Abs(b.y - 16 - fy) < 19) best = b;
                if (best != null) { best.pop = .01f; hits++; Sfx.Play("crash", .35f, 2.2f); msg = Lang.T("Bụp! Trúng ") + hits + Lang.T(" trái"); }
                else { msg = Lang.T("Hụt! Nhắm trước đầu nó một chút"); Sfx.Play("click", .6f, .6f); }
            }
            if (time <= 0 || darts == 0 && fly < 0) { msg = Lang.T("Trúng ") + hits + "/" + DARTS; End(hits >= 7 ? 5 : hits >= 5 ? 4 : hits >= 3 ? 3 : hits >= 1 ? 2 : 1); }
        }

        protected override void Paint(Ui u, Canvas32 c)
        {
            Wall(c, 0, 300, new Color32(0x5a, 0x9a, 0x92, 255), new Color32(0x4c, 0x86, 0x80, 255));
            foreach (var b in bals)
            {
                int x = (int)b.x, y = (int)b.y;
                if (b.pop > 0) { for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, r = 6 + b.pop * 90; c.Fill(x + (int)(Mathf.Cos(a) * r) - 2, y - 16 + (int)(Mathf.Sin(a) * r) - 2, 4, 4, Pal.White); } continue; }
                for (int j = 0; j < 16; j++) c.Fill(x + (int)(Mathf.Sin(j * .5f + t * 3 + b.ph) * 2), y + j, 1, 1, Pal.Outline);
                TopView.Blit(c, Art.Img("fest/balloon" + b.k), x, y, 4);
            }
            if (fly >= 0)
            {
                int x = (int)Mathf.Lerp(320, fx, fly), y = (int)Mathf.Lerp(330, fy, fly);
                c.Fill(x - 2, y - 1, 4, 18, Pal.Outline); c.Fill(x - 1, y, 2, 12, Pal.White); c.Fill(x - 4, y + 12, 8, 6, Pal.RedLight);
            }
            Plank(c, 0, 288, Ui.SW, 72);
            int cx = (int)ax, cy = (int)ay;
            foreach (var (col, o) in new[] { (Pal.Outline, 1), (Pal.White, 0) })
            {
                c.Fill(cx - 12 - o, cy - 1 - o, 8 + 2 * o, 2 + 2 * o, col); c.Fill(cx + 4 - o, cy - 1 - o, 8 + 2 * o, 2 + 2 * o, col);
                c.Fill(cx - 1 - o, cy - 12 - o, 2 + 2 * o, 8 + 2 * o, col); c.Fill(cx - 1 - o, cy + 4 - o, 2 + 2 * o, 8 + 2 * o, col);
            }
            for (int i = 0; i < darts; i++) { int x = 40 + i * 14; c.Fill(x - 2, 309, 4, 22, Pal.Outline); c.Fill(x - 1, 310, 2, 14, Pal.White); c.Fill(x - 3, 322, 6, 8, Pal.RedLight); }
            c.TextOutlined(u.F12, Mathf.CeilToInt(Mathf.Max(0, time)) + "s", 320, 314, time < 8 ? Pal.RedLight : Pal.White);
            c.TextOutlined(u.F12, Lang.T("Trúng ") + hits, 600, 314, Pal.White, 2);
        }
    }

    // ---------- Vớt cá: giữ Space nhúng vợt, thả ra là nhấc lên ----------
    public partial class FishScoop : FairGame
    {
        const float TIME = 34, R = 25;
        class Fish { public float x, y, a, v, turn; public int k; public bool gone; }
        readonly List<Fish> fish = new List<Fish>();
        readonly List<int> got = new List<int>();
        float time = TIME, paper = 1, dip, shown;
        bool was;
        static readonly RectInt Pool = new RectInt(90, 76, 460, 196);
        static readonly string[] Art3 = { "fest/pondfish-orange", "fest/pondfish-red", "fest/pondfish-gold" };

        public FishScoop(Action<int> done) : base(Lang.T("Vớt cá"), Lang.T("Đưa vợt: mũi tên · giữ Space (hoặc chuột): nhúng · thả: nhấc lên"), done)
        { for (int i = 0; i < 11; i++) fish.Add(New(i < 2 ? 2 : i % 2)); }

        static Fish New(int k) => new Fish { x = Random.Range(Pool.x + 20f, Pool.xMax - 20), y = Random.Range(Pool.y + 20f, Pool.yMax - 20), a = Random.value * 6.28f, v = k == 2 ? 62 : Random.Range(22f, 38f), k = k };

        int Points { get { int p = 0; foreach (var k in got) p += k == 2 ? 2 : 1; return p; } }

        protected override void Step(float dt)
        {
            time -= dt; shown -= dt;
            float px = ax, py = ay;
            Aim(dt, Pool, 150);
            bool down = t > .3f && paper > 0 && (Inp.Held(K.Brake) || Inp.Click || was && MouseHeld());
            float speed = (new Vector2(ax, ay) - new Vector2(px, py)).magnitude / Mathf.Max(dt, .001f);
            foreach (var f in fish)
            {
                if ((f.turn -= dt) <= 0) { f.turn = Random.Range(.5f, 1.6f); f.a += Random.Range(-1.1f, 1.1f); }
                float d = Vector2.Distance(new Vector2(f.x, f.y), new Vector2(ax, ay));
                bool scared = down && dip < .12f && d < 60 && d > R; // nhúng cái ùm thì cá quanh đó né ra
                if (scared) f.a = Mathf.Atan2(f.y - ay, f.x - ax);
                float v = f.v * (scared ? 3 : down && d < R ? .5f : 1);
                f.x += Mathf.Cos(f.a) * v * dt; f.y += Mathf.Sin(f.a) * v * dt;
                if (f.x < Pool.x + 18 || f.x > Pool.xMax - 18) { f.a = Mathf.PI - f.a; f.x = Mathf.Clamp(f.x, Pool.x + 18, Pool.xMax - 18); }
                if (f.y < Pool.y + 16 || f.y > Pool.yMax - 16) { f.a = -f.a; f.y = Mathf.Clamp(f.y, Pool.y + 16, Pool.yMax - 16); }
            }
            if (down)
            {
                if (!was) { dip = 0; Sfx.Play("splash", .3f, 1.5f); }
                dip += dt;
                paper -= dt * (.11f + speed * .0022f);
                if (paper <= 0) { paper = 0; msg = Lang.T("Rách mất rồi!"); Sfx.Play("lose", .5f); }
            }
            else if (was && paper > 0) Lift();
            was = down && paper > 0;
            if (time <= 0 || paper <= 0 && shown < -.2f) { int p = Points; msg = Lang.T("Vớt được ") + got.Count + Lang.T(" con"); End(p >= 7 ? 5 : p >= 5 ? 4 : p >= 3 ? 3 : p >= 1 ? 2 : 1); }
        }

        static bool MouseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return !Shot.On && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
#else
            return !Shot.On && (Pad.On ? Pad.Pressed : Input.GetMouseButton(0));
#endif
        }

        void Lift()
        {
            int n = 0;
            foreach (var f in fish)
                if (Vector2.Distance(new Vector2(f.x, f.y), new Vector2(ax, ay)) < R - 3) { f.gone = true; got.Add(f.k); n++; paper -= f.k == 2 ? .1f : .05f; }
            fish.RemoveAll(f => f.gone);
            paper = Mathf.Max(0, paper - .03f);
            shown = .6f;
            msg = n == 0 ? Lang.T("Hụt, chờ nó bơi vô giữa vợt") : n == 1 ? Lang.T("Được một con!") : Lang.T("Một lần được ") + n + Lang.T(" con!");
            Sfx.Play(n > 0 ? "coin" : "splash", .6f);
            while (fish.Count < 8) fish.Add(New(Random.value < .2f ? 2 : Random.Range(0, 2)));
        }

        protected override void Paint(Ui u, Canvas32 c)
        {
            Wall(c, 0, Ui.SH, new Color32(0xb8, 0x7c, 0x50, 255), new Color32(0xa0, 0x68, 0x42, 255));
            c.Fill(Pool.x - 12, Pool.y - 12, Pool.width + 24, Pool.height + 24, Pal.Outline);
            c.Fill(Pool.x - 10, Pool.y - 10, Pool.width + 20, Pool.height + 20, new Color32(0x3f, 0x78, 0xb8, 255));
            c.Fill(Pool.x - 10, Pool.y - 10, Pool.width + 20, 3, new Color32(0x7f, 0xb0, 0xee, 255));
            c.Fill(Pool.x, Pool.y, Pool.width, Pool.height, new Color32(0x6c, 0xc4, 0xd8, 255));
            c.Fill(Pool.x, Pool.y, Pool.width, 4, new Color32(0x4e, 0xa2, 0xbe, 255));
            for (int i = 0; i < 18; i++) { int x = Pool.x + 14 + i * 97 % (Pool.width - 40) + (int)(Mathf.Sin(t * 1.3f + i) * 4), y = Pool.y + 14 + i * 53 % (Pool.height - 24); c.Fill(x, y, 14, 2, new Color32(0xa4, 0xe2, 0xec, 255)); }
            // sỏi đáy bể dọc mép dưới + vài cụm rong lay theo nước
            var peb = new[] { new Color32(0x8a, 0x9a, 0x9e, 255), new Color32(0xb8, 0xa8, 0x8a, 255), new Color32(0x6e, 0x82, 0x8a, 255) };
            for (int i = 0; i < 46; i++) { int px = Pool.x + 4 + (i * 71) % (Pool.width - 12), py = Pool.yMax - 6 - (i * 37) % 10; c.Fill(px, py, 5 + i % 3, 3 + i % 2, peb[i % 3]); c.Fill(px + 1, py, 2, 1, Pal.A(Pal.White, 90)); }
            var weed = new Color32(0x3e, 0x8a, 0x5e, 255); var weedL = new Color32(0x62, 0xb0, 0x72, 255);
            foreach (int wx in new[] { Pool.x + 18, Pool.x + 30, Pool.xMax - 40, Pool.xMax - 26, Pool.x + Pool.width / 2 + 60 })
                for (int j = 0; j < 40; j += 2) { int sx = wx + Mathf.RoundToInt(Mathf.Sin(t * 2f + j * .18f + wx) * (j / 12f)); c.Fill(sx, Pool.yMax - 4 - j, 3, 2, j % 6 == 0 ? weedL : weed); }
            if (was) Net(c, true);
            foreach (var f in fish)
            {
                bool left = Mathf.Cos(f.a) < 0;
                var im = Art.Img(Art3[f.k] + ((int)(t * (f.k == 2 ? 9 : 6) + f.v) & 1)); // vẫy đuôi
                int fx = (int)f.x, fy = (int)f.y;
                for (int i = 0; i < im.px.Length; i++)
                {
                    int sy = fy - 6 + i / im.w * 2;
                    if (im.px[i].a > 0 && sy < Pool.yMax - 1) c.Fill(fx - im.w + (left ? im.w - 1 - i % im.w : i % im.w) * 2 + 2, sy, 2, 2, new Color32(0x3a, 0x8a, 0xa8, 90));
                }
                TopView.Blit(c, im, fx, fy + 8, 2, left);
            }
            if (!was) Net(c, false);
            c.Fill(0, 296, Ui.SW, 64, Pal.Outline); c.Fill(0, 298, Ui.SW, 62, WoodD);
            c.TextOutlined(u.F10, Lang.T("Vợt giấy"), 24, 300, Pal.White, 0);
            Ui.Pill(c, 24, 318, 150, 12, paper, paper < .3f ? Pal.RedLight : Pal.White);
            for (int i = 0; i < got.Count; i++) TopView.Blit(c, Art.Img(Art3[got[i]] + "0"), 250 + i % 8 * 36, 324 + i / 8 * 22, 2);
            c.TextOutlined(u.F12, Mathf.CeilToInt(Mathf.Max(0, time)) + "s", 616, 310, time < 8 ? Pal.RedLight : Pal.White, 2);
            c.TextOutlined(u.F10, Lang.T("cá vàng tính 2"), 616, 328, Pal.WallYLight, 2);
        }

        void Net(Canvas32 c, bool under)
        {
            int x = (int)ax, y = (int)ay - (under ? 0 : 10), r = (int)R;
            if (!under) for (int j = -r; j <= r; j++) { int w = Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j)); c.Fill(x - w, y + 14 + j, 2 * w, 1, Pal.A(Pal.Outline, 46)); }
            // cán vợt: gắn vô vành ở góc dưới phải, chéo ra ngoài; vẽ trước để vành đè lên đầu cán
            int h0 = Mathf.RoundToInt((r + 1) * .7f) + 4;
            for (int k = 0; k <= 34; k += 2) c.Fill(x + h0 + k - 4, y + h0 + k - 4, 10, 10, Pal.Outline);
            for (int k = 0; k <= 34; k += 2) { c.Fill(x + h0 + k - 2, y + h0 + k - 2, 6, 6, WoodD); c.Fill(x + h0 + k, y + h0 + k - 2, 4, 4, WoodL); }
            for (int j = -r - 3; j <= r + 3; j++)
            {
                int o = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0, (r + 3) * (r + 3) - j * j))), k = Mathf.Abs(j) < r ? Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j)) : 0;
                if (paper > 0 && k > 0) c.Fill(x - k, y + j, 2 * k, 1, Pal.A(Pal.White, (byte)(under ? 70 : 120 + 80 * paper)));
                c.Fill(x - o, y + j, o - k, 1, j < 0 ? Pal.RedLight : Pal.Red); c.Fill(x + k, y + j, o - k, 1, j < 0 ? Pal.RedLight : Pal.Red);
            }
            if (paper < .5f && paper > 0) { c.Fill(x - 6, y - 8, 3, 10, Pal.Glass); c.Fill(x - 3, y, 9, 3, Pal.Glass); }
        }
    }
}
