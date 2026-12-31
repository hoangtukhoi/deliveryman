// Điện thoại nền tối (PLAN_DIEN_THOAI.md): chốt cùng Gemini + ChatGPT theo bản mock user đã duyệt.
// Hai trạng thái dùng chung một lớp: máy mở hết (màn chính + app) và thẻ bản đồ thu gọn lúc chạy xe.
// Ốp, biểu tượng app, hoạt ảnh bật máy: tự vẽ bằng code (không có trong LimeZu) — đã báo user.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class PhoneUI
    {
        // ---------- số đo (thang 640x360) ----------
        public const int W = 176, H = 300, BZ = 6, X = Ui.SW - W - 12, Y = 30;
        const int CW = 112, CH = 96; // thẻ thu gọn
        static int SX => X + BZ;            // màn hình trong
        static int SY => Y + BZ;
        const int CHIN = 14;                               // cằm máy: chỗ cho họa tiết, sticker của ốp
        const int SWID = W - 2 * BZ, SHEI = H - BZ - CHIN; // 164 x 280
        const int PAD = 6, CONT = SWID - 2 * PAD;     // vùng nội dung 152

        // ---------- màu ----------
        static readonly Color32 Screen = C(0x23262e), Card = C(0x2f3440), Txt = C(0xeef0f5), Sub = C(0xaab0bf),
            Blue = C(0x8fd3ff), Orange = C(0xffc98a), Gold = C(0xffe27a), Line = C(0x3a3f4b), Red = C(0xff5a4a);
        static Color32 C(int hex, byte a = 255) => new Color32((byte)(hex >> 16), (byte)(hex >> 8 & 255), (byte)(hex & 255), a);
        static Color32 Mul(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        // ---------- trạng thái ----------
        public const int HOME = 0, GIAOLE = 1, TODAY = 2, MAP = 3, ALBUM = 4, SETTINGS = 5, INBOX = 6;
        public static int app = HOME;
        static float slide = 1;      // 0 = đã lên hết, 1 = nằm dưới mép
        static float bootT = -1;     // >= 0: đang chạy hoạt ảnh bật máy
        static bool booted;          // phiên này đã bật máy lần đầu chưa
        static bool compact;         // đang chạy xe: thẻ bản đồ
        static float slowT;          // thời gian dưới 15 km/h (chống nhấp nháy giữa 2 trạng thái)
        static bool wasOpen;
        public static string Msg, MsgFrom; // tin nhắn mới nhất (bong bóng trắng ở màn chính)
        static readonly List<(RectInt r, Action a)> hits = new List<(RectInt, Action)>();

        public static bool FullShown => Game.I != null && Game.I.ui.phoneOpen && !compact && slide < .95f;
        public static int Left => Game.I == null || !Game.I.ui.phoneOpen ? Ui.SW : compact ? Ui.SW - CW - 12 : X;

        // hộp thư: tin nhắn (có người gửi) và thông báo (không người gửi), mới nhất ở đầu
        public class Note { public string from, text, time; }
        public static readonly List<Note> inbox = new List<Note>();
        public static int unread;
        public static void Notify(string text, string from = null)
        {
            if (inbox.Count > 0 && inbox[0].text == text) return;
            inbox.Insert(0, new Note { from = from, text = text, time = Game.I != null ? Game.I.Hhmm() : "" });
            if (inbox.Count > 40) inbox.RemoveAt(inbox.Count - 1);
            if (from != null) { MsgFrom = from; Msg = text; }
            unread++;
        }
        public static void Say(string from, string msg) => Notify(msg, from);
        // lưu 20 tin gần nhất: tắt game mở lại vẫn đọc được
        public static void Export(SaveData s)
        {
            s.mail = new List<string>();
            for (int i = 0; i < Mathf.Min(20, inbox.Count); i++) s.mail.Add((inbox[i].from ?? "") + "\t" + inbox[i].time + "\t" + inbox[i].text);
            s.mailNew = Mathf.Min(unread, s.mail.Count);
        }
        public static void Import(SaveData s)
        {
            inbox.Clear(); unread = 0; Msg = MsgFrom = null; inboxScroll = 0;
            if (s?.mail == null) return;
            foreach (var l in s.mail) { var p = l.Split(new[] { '\t' }, 3); if (p.Length == 3) inbox.Add(new Note { from = p[0] == "" ? null : p[0], time = p[1], text = p[2] }); }
            unread = Mathf.Clamp(s.mailNew, 0, inbox.Count);
        }

        // ---------- mỗi khung ----------
        public static void Update(Ui u, Game g, float dt)
        {
            bool open = u.phoneOpen;
            float sp = g.P.onFoot ? 0 : Mathf.Abs(g.P.Kmh); // km/h trên đồng hồ
            bool moving = sp > 20;
            if (moving) { compact = true; slowT = 0; }
            else if (compact) { if (sp < 15) slowT += dt; else slowT = 0; if (slowT > .5f) compact = false; }
            if (open && !wasOpen)
            {
                if (!compact && !booted) { bootT = 0; booted = true; Sfx.Play("select", .6f); }
                slide = compact ? 0 : 1;
            }
            wasOpen = open;
            slide = Mathf.MoveTowards(slide, open ? 0 : 1, dt / (bootT >= 0 ? .1f : .1f));
            if (bootT >= 0) { bootT += dt; if (bootT > .45f) bootT = -1; }
        }

        // ---------- vẽ ----------
        public static void Draw(Ui u, Game g)
        {
            hits.Clear();
            if (g.challenge) { if (u.phoneOpen) DrawCompact(u, g); return; }
            if (!u.phoneOpen && slide >= 1) return;
            if (compact) { if (u.phoneOpen) DrawCompact(u, g); return; }
            int dy = Mathf.RoundToInt(slide * (Ui.SH - Y + 4));
            var c = u.c;
            Case(u, X, Y + dy, W, H, true);
            c.Fill(SX, SY + dy, SWID, SHEI, Screen);
            if (bootT >= 0) { Boot(u, dy); return; }
            if (dy > 0) return;
            switch (app)
            {
                case GIAOLE: GiaoLe(u, g); break;
                case TODAY: Today(u, g); break;
                case MAP: MapApp(u, g); break;
                case ALBUM: Album(u, g); break;
                case SETTINGS: Settings(u, g); break;
                case INBOX: Inbox(u, g); break;
                default: Home(u, g); break;
            }
            // vạch "về màn chính" dưới đáy
            var home = new RectInt(SX + SWID / 2 - 30, SY + SHEI - 10, 60, 10);
            c.Fill(SX + SWID / 2 - 22, SY + SHEI - 6, 44, 2, app == HOME ? Line : Sub);
            if (Pad.On) home = new RectInt(SX, SY + SHEI - 12, SWID, 12 + CHIN + 8); // ngón tay: cả phần cằm máy đều ăn
            if (app != HOME) Hit(home, () => app = HOME);
        }

        // bật máy lần đầu: vạch sáng ngang nở ra rồi biểu tượng xe ship
        static void Boot(Ui u, int dy)
        {
            var c = u.c;
            float t = bootT;
            c.Fill(SX, SY + dy, SWID, SHEI, C(0x15161a));
            if (t < .1f) return;
            int cy = SY + dy + SHEI / 2;
            if (t < .22f)
            {
                float k = (t - .1f) / .12f;
                int hh = Mathf.Max(2, Mathf.RoundToInt(k * SHEI));
                int ww = Mathf.RoundToInt(Mathf.Lerp(20, SWID, Mathf.Min(1, k * 2)));
                c.Fill(SX + (SWID - ww) / 2, cy - hh / 2, ww, hh, k < .5f ? Txt : Screen);
                return;
            }
            c.Fill(SX, SY + dy, SWID, SHEI, Screen);
            Glyph(c, Scooter, SX + SWID / 2 - 8, cy - 14, Blue, 1);
            c.Text(u.F10, "Anh Shipper", SX + SWID / 2, cy + 6, Sub, 1);
        }

        // ---------- ốp ----------
        public static readonly string[] CaseIds = { "den", "xanh", "trong", "go", "trungthu", "noel", "tet", "p8", "hoa", "sn", "he", "nhac", "trai", "an", "chep", "hw", "thong" }; // bản lưu nhớ theo thứ tự: thêm thì nối ở cuối
        public static string CaseName(string id) => id == "xanh" ? Lang.T("Xanh Giao Lẹ") : id == "trong" ? Lang.T("Ốp trong dán sticker") : id == "go" ? Lang.T("Gỗ Sài Gòn") : id == "trungthu" ? Lang.T("Đêm Trung Thu") : id == "noel" ? Lang.T("Noel") : id == "tet" ? Lang.T("Hoa mai") : Le.Op(id).ten ?? Lang.T("Đen trơn");
        static string CaseHow(string id) => id == "xanh" ? Lang.T("Giao đủ 50 đơn") : id == "trong" ? Lang.T("Đặt trên app 80k") : id == "go" ? Lang.T("Đặt trên app 150k") : id == "trungthu" ? Lang.T("Quà mùa Trung Thu") : id == "noel" ? Lang.T("Quà mùa Noel") : id == "tet" ? Lang.T("Đủ bộ đồ Tết") : Le.Op(id).cach ?? "";
        static int CasePrice(string id) => id == "trong" ? 80000 : id == "go" ? 150000 : 0;
        public static bool Has(string id) => id == "den" || Life.N("case:" + id) > 0;
        public static string Cur { get { var s = CaseIds[Mathf.Clamp(Life.N("case_cur"), 0, CaseIds.Length - 1)]; return Has(s) ? s : "den"; } }
        public static void Give(Game g, string id)
        {
            if (Has(id)) return;
            Life.Set("case:" + id, 1);
            g.ui.Notify(Lang.T("Có ốp điện thoại mới: ") + CaseName(id) + Lang.T(" (đổi trong Cài đặt)"));
        }
        // mỗi sáng: quà lễ, mốc 50 đơn
        public static void Morning(Game g)
        {
            if (g.challenge) return;
            if (Life.N("del") >= 50) Give(g, "xanh");
            if (Season.Now == Season.TT) Give(g, "trungthu");
            if (Season.Now == Season.XM || PhoNoel.Open(g)) Give(g, "noel");
        }

        static Color32 CaseCol(string id) => id == "xanh" ? C(0x2f7d55) : id == "trong" ? C(0xb9c3cf) : id == "go" ? C(0x9a5b2e) : id == "trungthu" ? C(0x2b2450) : id == "noel" ? C(0x8a1f2a) : id == "tet" ? C(0xb3262a) : Le.Op(id).ten != null ? C((int)Le.Op(id).mau) : C(0x15161a);

        // viền máy bo góc 8 px theo kiểu pixel, họa tiết từng ốp, sticker góc
        /// <summary>màu ốp lưng đang xài (màn live, GocPhoLive.cs)</summary>
        public static Color32 CaseNow => CaseCol(Cur);
        static void Case(Ui u, int x, int y, int w, int h, bool big)
        {
            var c = u.c;
            string id = Cur;
            var col = CaseCol(id);
            var dark = Mul(col, .6f); var hi = Mul(col, 1.35f);
            int[] cut = big ? new[] { 5, 3, 2, 1, 1 } : new[] { 3, 1, 1 };
            for (int j = 0; j < h; j++)
            {
                int a = j < cut.Length ? cut[j] : h - 1 - j < cut.Length ? cut[h - 1 - j] : 0;
                c.Fill(x + a, y + j, w - 2 * a, 1, Pal.Outline);
                if (j == 0 || j == h - 1) continue;
                int b = a + 1;
                c.Fill(x + b, y + j, w - 2 * b, 1, j >= h - 3 ? dark : col);
            }
            c.Fill(x + cut[0] + 1, y + 1, w - 2 * cut[0] - 2, 1, hi); // viền sáng mép trên
            int cy = y + h - (big ? CHIN : 4); // cằm máy (thẻ thu gọn: viền dưới)
            switch (id)
            {
                case "xanh": // sọc chéo ở cằm
                    if (!big) break;
                    for (int i = 12; i < w - 12; i += 6) for (int j = 0; j < 8; j++) c.Fill(x + i + j / 2, cy + 3 + j, 1, 1, hi);
                    break;
                case "go": // vân gỗ
                    for (int j = 6; j < h - 6; j += 7) { c.Fill(x + 1, y + j, 3, 1, dark); c.Fill(x + w - 4, y + j + 3, 3, 1, dark); }
                    if (big) for (int i = 10; i < w - 10; i += 9) { c.Fill(x + i, cy + 4, 5, 1, dark); c.Fill(x + i + 4, cy + 8, 6, 1, dark); }
                    break;
                case "trong": // sticker tim + ngôi sao ở cằm
                    if (!big) break;
                    Sticker(c, x + w - 20, cy + 4, Heart, C(0xff6f91));
                    Sticker(c, x + 13, cy + 4, Star, Gold);
                    break;
                case "trungthu": // trăng vàng + lồng đèn đỏ ở cằm
                    if (!big) break;
                    for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++) if (i * i + j * j <= 10) c.Fill(x + w - 18 + i, cy + 7 + j, 1, 1, Gold);
                    c.Fill(x + w - 17, cy + 5, 2, 2, Mul(Gold, .8f));
                    c.Fill(x + 16, cy + 2, 1, 2, Gold); c.Fill(x + 13, cy + 4, 7, 7, Pal.Outline); c.Fill(x + 14, cy + 5, 5, 5, C(0xd94040)); c.Fill(x + 15, cy + 6, 1, 3, C(0xff8a6a)); c.Fill(x + 16, cy + 11, 1, 2, Gold);
                    break;
                case "noel": // tuyết phủ mép trên + kẹo gậy ở cằm
                    for (int i = cut[0]; i < w - cut[0]; i++) { int sh = 2 + ((i * 7) % 5 == 0 ? 1 : 0) + ((i / 6) % 2); c.Fill(x + i, y + 1, 1, Mathf.Min(sh, big ? 5 : 3), Txt); }
                    if (big) { for (int j = 0; j < 8; j++) c.Fill(x + 16, cy + 3 + j, 2, 1, j % 3 == 0 ? Txt : C(0xe04040)); c.Fill(x + 18, cy + 3, 2, 2, Txt); c.Fill(x + 20, cy + 4, 1, 2, C(0xe04040)); }
                    break;
                case "tet": // cành mai vàng ở cằm
                    if (!big) break;
                    for (int i = 10; i < w - 10; i++) if (i < w / 2 - 26 || i > w / 2 + 26) c.Fill(x + i, cy + 7 + (i / 5) % 2, 1, 1, dark);
                    foreach (int i in new[] { 16, 30, w - 31, w - 17 }) { c.Fill(x + i - 1, cy + 4, 3, 7, Gold); c.Fill(x + i - 3, cy + 6, 7, 3, Gold); c.Fill(x + i, cy + 7, 1, 1, C(0xb3262a)); }
                    break;
                default: if (big) Hoavan(c, id, x, cy, w, dark, hi); break;
            }
        }
        // ốp của bảy lễ một tuần: hình dán hai bên cằm máy
        static void Hoavan(Canvas32 c, string id, int x, int cy, int w, Color32 dark, Color32 hi)
        {
            foreach (int i in new[] { 12, 30, w - 37, w - 19 })
            {
                bool le = i == 12 || i == w - 37; int a = x + i;
                switch (id)
                {
                    case "p8": Sticker(c, a, cy + 4, Bong, le ? C(0xffc0d0) : C(0xff6f91)); break;
                    case "hoa": Sticker(c, a, cy + 4, Bong, le ? Gold : Txt); break;
                    case "sn": c.Fill(a, cy + 4, 7, 7, Pal.Outline); c.Fill(a + 1, cy + 5, 5, 5, le ? C(0xe04040) : C(0x3f78c8)); c.Fill(a + 3, cy + 5, 1, 5, Txt); c.Fill(a + 1, cy + 7, 5, 1, Txt); break;
                    case "he": for (int q = 0; q < 14; q++) c.Fill(a - 3 + q, cy + 6 + (q / 2 % 4 == 0 ? 1 : q / 2 % 4 == 2 ? -1 : 0), 1, 2, le ? Txt : hi); break;
                    case "nhac": c.Fill(a + 5, cy + 3, 1, 7, Txt); c.Fill(a + 5, cy + 3, 3, 2, Txt); c.Fill(a + 2, cy + 8, 4, 3, le ? C(0xf2a8dc) : Gold); break;
                    case "trai": for (int q = 0; q < 7; q++) { c.Fill(a + 5 - q / 2 - 1, cy + 4 + q, q / 2 * 2 + 2, 1, le ? C(0x9ccc65) : C(0xe8a03c)); } c.Fill(a + 4, cy + 8, 2, 3, dark); break;
                    case "chep": for (int q = 0; q < 6; q++) c.Fill(a + 2 + q, cy + 4 + Mathf.Abs(q - 2) / 2, 1, 6 - Mathf.Abs(q - 2) / 2 * 2, le ? Gold : Txt); c.Fill(a, cy + 4, 2, 2, Gold); c.Fill(a, cy + 8, 2, 2, Gold); c.Fill(a + 6, cy + 6, 1, 1, Pal.Outline); break;
                    case "hw": c.Fill(a, cy + 5, 9, 5, C(0xf08a24)); c.Fill(a + 1, cy + 4, 7, 7, C(0xf08a24)); c.Fill(a + 4, cy + 2, 1, 2, C(0x4f9a3a)); c.Fill(a + 2, cy + 6, 1, 1, dark); c.Fill(a + 6, cy + 6, 1, 1, dark); c.Fill(a + 2, cy + 8, 5, 1, dark); break;
                    case "thong": for (int q = 0; q < 7; q++) c.Fill(a + 4 - q / 2, cy + 3 + q, q / 2 * 2 + 1, 1, C(0x6cc06a)); c.Fill(a + 4, cy + 2, 1, 1, Gold); c.Fill(a + 3, cy + 7, 1, 1, C(0xe04040)); c.Fill(a + 5, cy + 9, 1, 1, Gold); c.Fill(a + 4, cy + 10, 1, 1, dark); break;
                }
            }
            if (id == "an") for (int j = 2; j < 13; j += 4) for (int q = 8; q < w - 8; q += 4) if ((q / 4 + j / 4) % 2 == 0) c.Fill(x + q, cy + j, 4, 4, Txt);
        }
        static readonly string[] Bong = { "..ooo..", ".oxxxo.", "oxxoxxo", "oxoooxo", "oxxoxxo", ".oxxxo.", "..ooo.." };
        static void Sticker(Canvas32 c, int x, int y, string[] g, Color32 col)
        {
            for (int j = 0; j < g.Length; j++) for (int i = 0; i < g[j].Length; i++) if (g[j][i] != '.') c.Fill(x + i, y + j, 1, 1, g[j][i] == 'o' ? Pal.Outline : col);
        }
        static readonly string[] Heart = { ".oo.oo.", "oxxoxxo", "oxxxxxo", ".oxxxo.", "..oxo..", "...o..." };
        /// <summary>trái tim bay trên màn live (ChinChan.cs), phóng k lần, col.a là độ mờ</summary>
        public static void DrawHeart(Canvas32 c, int x, int y, Color32 col, int k)
        {
            var o = Pal.A(Pal.Outline, col.a); for (int j = 0; j < Heart.Length; j++) for (int i = 0; i < Heart[j].Length; i++) if (Heart[j][i] != '.') c.Fill(x + i * k, y + j * k, k, k, Heart[j][i] == 'o' ? o : col);
        }
        static readonly string[] Star = { "...o...", "..oxo..", "ooxxxoo", ".oxxxo.", ".oxoxo.", "oo...oo" };

        // ---------- thẻ thu gọn lúc chạy xe ----------
        static void DrawCompact(Ui u, Game g)
        {
            var c = u.c;
            int x = Ui.SW - CW - 12, y = Ui.SH - CH - 12;
            Case(u, x, y, CW, CH, false);
            int sx = x + 4, sy = y + 4, sw = CW - 8, sh = CH - 8;
            c.Fill(sx, sy, sw, sh, Screen);
            bool line = g.orders.active.Count > 0;
            var clip = new RectInt(sx, sy, sw, sh - (line ? 13 : 0));
            var mini = g.world.mini;
            int px = (int)(g.P.x / World.T), py = (int)(g.P.y / World.T);
            int mx = clip.x + clip.width / 2 - px, my = clip.y + clip.height / 2 - py;
            mx = Mathf.Clamp(mx, clip.xMax - mini.w, clip.x); if (mini.w < clip.width) mx = clip.x + (clip.width - mini.w) / 2;
            my = Mathf.Clamp(my, clip.yMax - mini.h, clip.y); if (mini.h < clip.height) my = clip.y + (clip.height - mini.h) / 2;
            u.MiniMap(g, mx, my, clip, sx, sw);
            if (line)
            {
                var o = g.orders.active[0];
                c.Fill(sx, sy + sh - 13, sw, 13, Card);
                c.Text(u.F10, u.Fit(u.F10, o.it.name, sw - 6), sx + 3, sy + sh - 13, o.stage == Order.DELIVER ? Blue : Orange);
            }
            Hit(new RectInt(x, y, CW, CH), () => { compact = false; slowT = 1; app = MAP; });
        }

        // ---------- màn chính ----------
        static void Home(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = SY + 4;
            StatusBar(u, g, y);
            y += 20;
            // widget Hôm nay
            Box(c, x, y, CONT, 48, Card);
            string wx = g.weather.Raining ? g.weather.Name : g.Hour >= 18 || g.Hour < 6 ? Lang.T("Trời tối") : Lang.T("Trời đẹp");
            c.Text(u.F10, Lang.T("HÔM NAY"), x + 5, y + 2, Blue);
            c.Text(u.F10, wx, x + CONT - 5, y + 2, Sub, 2);
            var (ev, when) = NextEvent(g);
            c.Text(u.F10, u.Fit(u.F10, ev, CONT - 10), x + 5, y + 17, Txt);
            c.Text(u.F10, u.Fit(u.F10, when, CONT - 10), x + 5, y + 31, Orange);
            Hit(new RectInt(x, y, CONT, 48), () => app = TODAY);
            if (Market.On(g)) { Home9(u, g, x, y + 54); return; }
            y += 58;
            // lưới 3x2
            string[] names = { Lang.T("Giao Lẹ"), Lang.T("Hôm nay"), Lang.T("Bản đồ"), Lang.T("Danh bạ"), Lang.T("Album"), Lang.T("Cài đặt") };
            Color32[] cols = { C(0x2f9e6b), C(0xd9822b), C(0x3d7bd9), C(0xd94f7a), C(0x8a5ad9), C(0x59606e) };
            string[][] gl = { Bag, Cal, MapG, People, Photo, Gear };
            for (int i = 0; i < 6; i++)
            {
                int ix = x + (i % 3) * 54, iy = y + (i / 3) * 66;
                var r = new RectInt(ix, iy, 44, 58);
                bool over = Inp.Over(r);
                AppIcon(c, ix, iy, cols[i], gl[i], over);
                c.Text(u.F10, names[i], ix + 22, iy + 46, Txt, 1);
                int k = i;
                Hit(r, () => OpenApp(g, k));
                if (i == 0 && g.orders.offers.Count > 0) // chấm đỏ số đơn mới
                {
                    c.Fill(ix + 34, iy - 3, 13, 13, Pal.Outline); c.Fill(ix + 35, iy - 2, 11, 11, Red);
                    c.Text(u.F10, g.orders.offers.Count.ToString(), ix + 41, iy - 4, Pal.White, 1);
                }
            }
            y += 136;
            // tin nhắn mới: bong bóng trắng (bấm vào: mở hộp thư)
            var last = inbox.Count > 0 ? inbox[0] : null;
            if (Msg != null || last != null)
            {
                string head = unread > 0 ? Lang.T("Tin nhắn mới") + " (" + unread + ")" : Lang.T("Tin nhắn");
                c.Text(u.F10, head, x, y, unread > 0 ? Orange : Sub);
                string body = Msg != null ? (MsgFrom != null ? MsgFrom + ": " : "") + Msg : last.text;
                var lines = u.F10.Wrap(body, CONT - 12);
                int n = Mathf.Min(3, lines.Count), bh = n * 12 + 6;
                int by = Mathf.Min(y + 14, SY + SHEI - 14 - bh);
                Box(c, x, by, CONT, bh, Pal.White);
                for (int i = 0; i < n; i++) c.Text(u.F10, lines[i], x + 6, by + 1 + i * 12, Pal.Outline);
                Hit(new RectInt(x, y, CONT, by + bh - y), () => { app = INBOX; Sfx.Play("select"); });
            }
        }

        // bản giờ thật (2.1): lưới 3x3, thêm Chợ Đồ Cũ, Nhà mình, Chụp hình
        static void Home9(Ui u, Game g, int x, int y)
        {
            var c = u.c;
            string[] names = { Lang.T("Giao Lẹ"), Lang.T("Góc Phố"), Lang.T("Bản đồ"), Lang.T("Danh bạ"), Lang.T("Album"), Lang.T("Chợ đồ cũ"), Lang.T("Nhà mình"), Lang.T("Chụp hình"), Lang.T("Cài đặt") };
            if (Lang.En) { names[1] = "Corner"; names[5] = "Market"; names[7] = "Camera"; } // tên đầy đủ dài hơn 53 điểm
            Color32[] cols = { C(0x2f9e6b), C(0xd9822b), C(0x3d7bd9), C(0xd94f7a), C(0x8a5ad9), C(0xc9a227), C(0x2a9aa8), C(0xb8503f), C(0x59606e) };
            string[][] gl = { Bag, OnAir, MapG, People, Photo, Store, House, Camera, Gear };
            int[] act = { 0, 9, 2, 3, 4, 6, 7, 8, 5 }; // trang Hôm nay mở bằng thẻ ở trên
            int boxes = Market.Boxes().Count;
            for (int i = 0; i < 9; i++)
            {
                int cx = x + i % 3 * 51 + 25, iy = y + i / 3 * 50; // tâm cột
                var r = new RectInt(cx - 25, iy, 50, 47);
                AppIcon(c, cx - 17, iy, cols[i], gl[i], Inp.Over(r), 34);
                c.Text(u.F10, u.Fit(u.F10, names[i], 53), cx, iy + 34, Txt, 1);
                int k = act[i];
                Hit(r, () => OpenApp(g, k));
                int n = i == 0 ? g.orders.offers.Count : i == 6 ? boxes : 0; // số đơn mới, số kiện chờ khui
                bool dot = i == 5 && MarketScreen.Fresh(g);                   // chợ có lứa hàng mới chưa coi
                if (n > 0 || dot)
                {
                    c.Fill(cx + 9, iy - 3, 13, 13, Pal.Outline); c.Fill(cx + 10, iy - 2, 11, 11, Red);
                    if (n > 0) c.Text(u.F10, n.ToString(), cx + 16, iy - 4, Pal.White, 1); else c.Fill(cx + 14, iy + 2, 3, 3, Pal.White);
                }
                if (i == 1 && ChinChan.LiveNow(g)) { int lw = u.F10.Width("LIVE") + 7, lx = cx + 24 - lw; c.Fill(lx, iy - 4, lw, 14, Pal.Outline); c.Fill(lx + 1, iy - 3, lw - 2, 12, (int)(Time.unscaledTime * 1.5f) % 2 == 0 ? Red : Mul(Red, .82f)); c.Text(u.F10, "LIVE", lx + lw / 2, iy - 5, Pal.White, 1); }
            }
            y += 152;
            var last = inbox.Count > 0 ? inbox[0] : null;
            if (Msg == null && last == null) return;
            c.Text(u.F10, unread > 0 ? Lang.T("Tin nhắn mới") + " (" + unread + ")" : Lang.T("Tin nhắn"), x, y, unread > 0 ? Orange : Sub);
            string body = Msg != null ? (MsgFrom != null ? MsgFrom + ": " : "") + Msg : last.text;
            var lines = u.F10.Wrap(body, CONT - 12); int nl = Mathf.Min(2, lines.Count), bh = nl * 12 + 5, by = y + 14;
            Box(c, x, by, CONT, bh, Pal.White);
            for (int i = 0; i < nl; i++) c.Text(u.F10, i == 1 && lines.Count > 2 ? u.Fit(u.F10, lines[i] + "...", CONT - 12) : lines[i], x + 6, by + i * 12, Pal.Outline);
            Hit(new RectInt(x, y, CONT, by + bh - y), () => { app = INBOX; Sfx.Play("select"); });
        }

        // ---------- hộp thư ----------
        static int inboxScroll;
        static void Inbox(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = Header(u, g, Lang.T("Tin nhắn"));
            unread = 0;
            if (inbox.Count == 0) { c.Text(u.F10, Lang.T("Chưa có tin nào."), x, y, Sub); return; }
            int bottom = SY + SHEI - 14;
            var up = new RectInt(SX + SWID - 40, SY + 2, 18, 14); var dn = new RectInt(SX + SWID - 20, SY + 2, 18, 14);
            inboxScroll = Mathf.Clamp(inboxScroll, 0, Mathf.Max(0, inbox.Count - 1));
            for (int i = inboxScroll; i < inbox.Count; i++)
            {
                var n = inbox[i];
                var lines = u.F10.Wrap(n.text, CONT - (n.from != null ? 12 : 4));
                int nl = Mathf.Min(8, lines.Count), bh = nl * 12 + 18;
                if (y + bh > bottom) break;
                if (n.from != null) // tin nhắn của người quen: bong bóng trắng
                {
                    c.Text(u.F10, n.from, x, y, Blue); c.Text(u.F10, n.time, x + CONT, y, Sub, 2);
                    Box(c, x, y + 13, CONT, nl * 12 + 4, Pal.White);
                    for (int k = 0; k < nl; k++) c.Text(u.F10, lines[k], x + 6, y + 13 + k * 12, Pal.Outline);
                }
                else // thông báo của máy: thẻ tối
                {
                    Box(c, x, y, CONT, nl * 12 + 16, Card);
                    c.Text(u.F10, n.time, x + CONT - 4, y + 1, Sub, 2);
                    for (int k = 0; k < nl; k++) c.Text(u.F10, lines[k], x + 4, y + 13 + k * 12, Txt);
                }
                y += bh + 4;
            }
            if (inbox.Count > 1)
            {
                for (int k = 0; k < 5; k++) // tam giác lên / xuống
                {
                    c.Fill(up.x + 9 - k, up.y + 3 + k, 2 * k + 1, 1, inboxScroll > 0 ? Txt : Line);
                    c.Fill(dn.x + 9 - k, dn.y + 11 - k, 2 * k + 1, 1, inboxScroll < inbox.Count - 1 ? Txt : Line);
                }
                Hit(up, () => inboxScroll = Mathf.Max(0, inboxScroll - 1));
                Hit(dn, () => inboxScroll = Mathf.Min(inbox.Count - 1, inboxScroll + 1));
            }
        }

        static void OpenApp(Game g, int i)
        {
            Sfx.Play("select");
            switch (i)
            {
                case 0: app = GIAOLE; break;
                case 1: app = TODAY; break;
                case 2: app = MAP; break;
                case 3: g.ui.minigame = new FriendsScreen(g); break;
                case 4: app = ALBUM; break;
                case 5: app = SETTINGS; break;
                case 6: MarketScreen.Open(g); break;
                case 7: MarketScreen.Open(g, 3); break;
                case 8: Shipper.Photo.Request(g); break;
                case 9: LiveScreen.Open(g); break;
            }
        }

        static void StatusBar(Ui u, Game g, int y)
        {
            var c = u.c;
            c.Text(u.F10, g.Hhmm() + " · " + Lang.T("Ngày ") + g.day, SX + PAD, y, Sub);
            c.Text(u.F10, Data.K(g.money), SX + SWID - PAD, y, g.money < 0 ? Red : Gold, 2);
        }

        static int Header(Ui u, Game g, string title)
        {
            var c = u.c;
            int y = SY + 4;
            var back = new RectInt(SX, y - 2, 90, 16);
            c.Text(u.F10, "< " + title, SX + PAD, y, Inp.Over(back) ? Txt : Sub);
            if (app != INBOX) c.Text(u.F10, g.Hhmm(), SX + SWID - PAD, y, Sub, 2);
            Hit(Pad.On ? new RectInt(SX - 6, y - 8, 124, 26) : back, () => app = HOME);
            return y + 18;
        }

        // ---------- app Giao Lẹ ----------
        static void GiaoLe(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = Header(u, g, Lang.T("Giao Lẹ"));
            void Stat(int sx, int sy, string label, string val, Color32 col)
            {
                Box(c, sx, sy, 74, 28, Card);
                c.Text(u.F10, label, sx + 5, sy + 1, Sub);
                c.Text(u.F10, val, sx + 5, sy + 13, col);
            }
            Stat(x, y, Lang.T("Tiền"), Data.K(g.money), g.money < 0 ? Red : Gold);
            Stat(x + 78, y, Lang.T("Đánh giá"), (g.ratings > 0 ? (g.starsSum / (float)g.ratings).ToString("0.0") : "5.0") + " ★", Txt);
            Stat(x, y + 32, Lang.T("Danh tiếng"), g.rep.ToString(), Txt);
            Stat(x + 78, y + 32, Lang.T("Lương tâm"), g.soul.ToString(), Txt);
            y += 70;
            int done = 0; foreach (var ms in Missions.today) if (ms.done) done++;
            c.Text(u.F10, Lang.T("THƯỞNG CHUYẾN ") + done + "/" + Missions.today.Count, x, y, Blue);
            y += 14;
            foreach (var ms in Missions.today)
            {
                if (y > SY + SHEI - 60) break;
                var lines = u.F10.Wrap(ms.text, CONT - 10);
                int bh = Mathf.Min(2, lines.Count) * 12 + 16;
                Box(c, x, y, CONT, bh, Card);
                for (int i = 0; i < Mathf.Min(2, lines.Count); i++) c.Text(u.F10, lines[i], x + 5, y + 1 + i * 12, ms.done ? Sub : Txt);
                string st = ms.done ? Lang.T("xong") : ms.have + "/" + ms.goal + " · " + Data.K(ms.reward);
                c.Text(u.F10, st, x + CONT - 5, y + bh - 14, ms.done ? C(0x7fd89a) : Gold, 2);
                y += bh + 4;
            }
            string cd = Season.Countdown(g.day);
            if (cd != null) c.Text(u.F10, u.Fit(u.F10, cd, CONT), x, SY + SHEI - 26, Season.Now >= 0 ? Orange : Sub);
        }

        // ---------- app Hôm nay ----------
        static List<(float h, string what)> Schedule(Game g)
        {
            var l = new List<(float, string)>
            {
                (6, Lang.T("App Giao Lẹ mở, chợ sáng đông")),
                (11, Lang.T("Giờ cơm trưa: đơn nhiều hơn")),
            };
            if (Fair.Day(g.day)) l.Add((17, Lang.T("Hội chợ đêm mở")));
            if (HoTrang.Open(g) && !HoTrang.Trai) l.Add((17, Lang.T("Hồ Trăng Rằm mở, có tàu đêm")));
            l.Add((18, Lang.T("Lên đèn, tàu đêm chạy")));
            l.Add((21, Lang.T("Đồi Sương Mù nổi sương, ma ra")));
            l.Add((RealTime.On ? RealTime.APP_CLOSE : 22, Lang.T("App Giao Lẹ nghỉ")));
            l.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return l;
        }
        static string When(Game g, float h)
        {
            if (RealTime.On && !g.challenge)
            {
                int m = Mathf.CeilToInt(RealTime.MinutesUntil(h));
                return m <= 1 ? Lang.T("sắp tới") : Lang.T("sau ") + m + Lang.T(" phút");
            }
            return Lang.T("lúc ") + Mathf.FloorToInt(h) + "h";
        }
        static (string ev, string when) NextEvent(Game g)
        {
            float now = g.Hour;
            foreach (var (h, what) in Schedule(g)) if (h > now) return (what, Mathf.FloorToInt(h % 24).ToString("00") + ":" + Mathf.RoundToInt((h % 1) * 60).ToString("00") + " · " + When(g, h));
            return (Lang.T("Khuya rồi, phố sắp sang ngày mới"), RealTime.On && !g.challenge ? When(g, 28) : "");
        }

        static void Today(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = Header(u, g, Lang.T("Hôm nay"));
            c.Text(u.F10, Lang.T("Ngày ") + g.day + " · " + g.weather.Forecast(), x, y, Orange);
            y += 16;
            if (Xom.On(g)) { TodayRt(u, g, x, y); return; }
            float now = g.Hour;
            foreach (var (h, what) in Schedule(g))
            {
                bool past = h <= now;
                c.Text(u.F10, Mathf.FloorToInt(h % 24).ToString("00") + ":00", x, y, past ? Line : Blue);
                foreach (var l in u.F10.Wrap(what, CONT - 40)) { c.Text(u.F10, l, x + 38, y, past ? Sub : Txt); y += 12; }
                y += 2;
            }
            y += 4; c.Fill(x, y, CONT, 1, Line); y += 6;
            foreach (var f in FishBook.All)
                if (f.day && FishBook.RareDay(g, f) && y < SY + SHEI - 50)
                {
                    foreach (var l in u.F10.Wrap(Lang.T("Cá về hôm nay: ") + f.name + " · " + FishBook.SpotName(f.spot), CONT)) { c.Text(u.F10, l, x, y, Blue); y += 12; }
                }
            c.Text(u.F10, Lang.T("Tiền trọ: ") + u.Fit(u.F10, Rent.Status(g), CONT - 50), x, SY + SHEI - 28, Sub);
        }

        // bản giờ thật: giờ phố còn gì, lát nữa có gì, rảnh thì thử gì
        static void TodayRt(Ui u, Game g, int x, int y)
        {
            var c = u.c; int bottom = SY + SHEI - 30;
            void Head(string s) { c.Text(u.F10, s, x, y, Blue); y += 13; }
            bool le = Season.Now >= 0 && !g.challenge; var fe = Season.Cur;
            if (le) // đang lễ: còn mấy ngày. Lễ có bộ đồ thì thêm dòng có mấy tem, bấm vô coi sổ
            {
                bool tem = Le.Live; var ls = u.F10.Wrap(Season.Countdown(g.day), CONT - 12); int n = Mathf.Min(2, ls.Count), h = n * 12 + (tem ? 18 : 4);
                Box(c, x, y, CONT, h, Card); for (int i = 0; i < n; i++) c.Text(u.F10, ls[i], x + 6, y + 1 + i * 12, Orange);
                if (tem)
                {
                    c.Text(u.F10, u.Fit(u.F10, Le.Nt(Le.Tem) + " · " + Le.Own(fe) + "/" + Le.Set(fe).Length + Lang.T(" món"), CONT - 40), x + 6, y + h - 16, Txt); c.Text(u.F10, Lang.T("coi sổ"), x + CONT - 6, y + h - 16, Blue, 2);
                    Hit(new RectInt(x, y, CONT, h), () => Le.Stall(g, true));
                }
                y += h + 6;
            }
            var lost = CatStray.All();
            if (lost.Count > 0)
            {
                Head(Lang.T("MÈO ĐI LẠC"));
                for (int i = 0; i < Mathf.Min(3, lost.Count); i++) { c.Text(u.F10, u.Fit(u.F10, lost[i].name + " · " + Maps.All[CatStray.MapOf(lost[i])].name, CONT), x, y, Orange); y += 12; }
                if (lost.Count > 3) { c.Text(u.F10, Lang.T("và ") + (lost.Count - 3) + Lang.T(" con nữa"), x, y, Orange); y += 12; }
                y += 4;
            }
            Head(Lang.T("LÁT NỮA CÓ GÌ"));
            foreach (var e in Soon.List(g, lost.Count > 0 && le ? 2 : lost.Count > 0 || le ? 3 : 5))
            {
                c.Text(u.F10, e.min <= 1 ? Lang.T("Ngay bây giờ") : string.Format(Lang.T("{0} nữa"), Soon.Span(e.min)), x, y, Gold); y += 12;
                foreach (var l in u.F10.Wrap(Up(e.text), CONT - 8)) { c.Text(u.F10, l, x + 8, y, Txt); y += 12; }
                y += 2;
            }
            var nx = Quen.Next(2);
            if (nx.Count > 0 && y < bottom - 44)
            {
                y += 2; c.Fill(x, y, CONT, 1, Line); y += 5;
                Head(Lang.T("RẢNH THÌ THỬ"));
                foreach (var it in nx) foreach (var l in u.F10.Wrap("· " + it.text, CONT)) if (y < bottom - 8) { c.Text(u.F10, l, x, y, Txt); y += 12; }
            }
            foreach (var f in FishBook.All)
                if (f.day && FishBook.RareDay(g, f) && y < bottom - 26)
                {
                    y += 4;
                    foreach (var l in u.F10.Wrap(Lang.T("Cá về hôm nay: ") + f.name + " · " + FishBook.SpotName(f.spot), CONT)) { c.Text(u.F10, l, x, y, Blue); y += 12; }
                }
            c.Text(u.F10, Lang.T("Tiền trọ: ") + u.Fit(u.F10, Rent.Status(g), CONT - 50), x, SY + SHEI - 28, Sub);
        }
        static string Up(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ---------- app Bản đồ ----------
        static void MapApp(Ui u, Game g)
        {
            int y = Header(u, g, Lang.T("Bản đồ"));
            var mini = g.world.mini;
            int mx = SX + (SWID - mini.w) / 2, my = y + 2;
            u.MiniMap(g, mx, my, new RectInt(SX, y, SWID, SHEI - 40), SX, SWID);
            u.c.Text(u.F10, Maps.Cur.name, SX + SWID / 2, Mathf.Min(my + mini.h + 4, SY + SHEI - 26), Sub, 1);
        }

        // ---------- app Album ----------
        static void Album(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = Header(u, g, Lang.T("Album"));
            void Row(string t, string sub, Action a)
            {
                int rh = Xom.On(g) ? 26 : 34; // bản giờ thật có thêm 3 sổ nên hàng thấp lại cho đủ chỗ
                var r = new RectInt(x, y, CONT, rh);
                Box(c, x, y, CONT, rh, Inp.Over(r) ? Line : Card);
                if (rh < 30) { c.Text(u.F10, t, x + 6, y, Txt); c.Text(u.F10, u.Fit(u.F10, sub, CONT - 10), x + 6, y + 12, Sub); }
                else { c.Text(u.F10, t, x + 6, y + 3, Txt); c.Text(u.F10, sub, x + 6, y + 17, Sub); }
                Hit(r, a);
                y += rh < 30 ? 28 : 40;
            }
            if (Xom.On(g))
            {
                if (Quen.Count < Quen.All.Length) Row(Lang.T("Sổ làm quen phố"), Quen.Count + "/" + Quen.All.Length + Lang.T(" việc · Dì Nga ghi"), () => QuenBook.Open(g));
                else Row(Lang.T("Phố của tôi"), Lang.T("ở phố ") + g.day + Lang.T(" ngày, gom được gì"), () => StreetBook.Open(g));
                Row(Lang.T("Sổ khách ghé"), Guests.Met + (CatGuest.Met > 0 ? string.Format(Lang.T(" người, {0} con mèo đã ghé"), CatGuest.Met) : Lang.T(" người đã ghé phòng")), () => GuestBook.Open(g));
                Row(Lang.T("Góp xóm"), Xom.DoneCount + "/" + Xom.MAPS * Xom.All.Length + Lang.T(" món trong công viên"), () => Xom.Open(g, Maps.cur < Xom.MAPS ? Maps.cur : Maps.homeMap));
            }
            Row(Lang.T("Chụp một tấm"), Lang.T("đứng yên ngoài phố"), () => Shipper.Photo.Request(g));
            Row(Lang.T("Ảnh của tôi"), Shipper.Photo.All.Count + Lang.T(" tấm · góc phố ") + Life.N("photo_spots"), () => Shipper.Photo.Open(g));
            Row(Lang.T("Sổ cá"), FishBook.Count() + "/" + FishBook.Total() + Lang.T(" loài"), () => FishBook.Open(g));
            Row(Lang.T("Sổ vỏ sò"), Shells.Count + "/" + Shells.Kinds.Length + Lang.T(" loại · Biển Hạnh Phúc"), () => Shells.Open(g));
            Row(Lang.T("Trứng nhựa"), Gacha.Count + "/" + Gacha.Kinds.Length + Lang.T(" món · ga Sao Mai"), () => Gacha.Open(g));
            Row(Lang.T("Album ma"), Lang.T("ảnh chụp ở Đồi Sương Mù"), () => GhostAlbum.Open(g));
        }

        // ---------- app Cài đặt: ốp ----------
        public static int casePage;
        static void Settings(Ui u, Game g)
        {
            var c = u.c;
            int x = SX + PAD, y = Header(u, g, Lang.T("Cài đặt"));
            c.Text(u.F10, Lang.T("ỐP ĐIỆN THOẠI"), x, y, Blue);
            const int PER = 6; int pages = (CaseIds.Length + PER - 1) / PER; casePage = Mathf.Clamp(casePage, 0, pages - 1);
            if (pages > 1)
            {
                var ra = new RectInt(x + CONT - 58, y - 4, 58, 16); c.Text(u.F10, (casePage + 1) + "/" + pages, ra.x + 18, y, Sub, 1); c.Text(u.F10, Lang.T("tiếp"), ra.xMax, y, Orange, 2);
                Hit(ra, () => { casePage = (casePage + 1) % pages; Sfx.Play("click"); });
            }
            y += 14;
            for (int i = casePage * PER; i < Mathf.Min(CaseIds.Length, casePage * PER + PER); i++)
            {
                string id = CaseIds[i];
                bool has = Has(id), cur = Cur == id;
                var r = new RectInt(x, y, CONT, 32);
                Box(c, x, y, CONT, 32, cur ? Line : Card);
                c.Fill(x + 5, y + 5, 14, 22, Pal.Outline); c.Fill(x + 6, y + 6, 12, 20, has ? CaseCol(id) : Mul(CaseCol(id), .35f));
                c.Text(u.F10, CaseName(id), x + 26, y + 2, has ? Txt : Sub);
                c.Text(u.F10, cur ? Lang.T("đang dùng") : has ? Lang.T("bấm để đổi") : CaseHow(id), x + 26, y + 16, cur ? Blue : has ? Sub : Orange);
                int k = i;
                Hit(r, () =>
                {
                    if (Has(id)) { Life.Set("case_cur", k); Sfx.Play("select"); return; }
                    int p = CasePrice(id);
                    if (p <= 0) { g.ui.Toast(CaseHow(id)); return; }
                    if (g.money < p) { g.ui.Toast(Lang.T("Chưa đủ tiền: ") + Data.K(p)); return; }
                    g.money -= p; Life.Set("case:" + id, 1); Life.Set("case_cur", k); Sfx.Play("cash");
                    g.ui.Toast(Lang.T("Shipper khác giao ốp tới tận tay: ") + CaseName(id));
                });
                y += 36;
            }
        }

        // ---------- bấm ----------
        /// <summary>nút lui của Android: đang trong một app thì về màn chính; trả về false nếu đã ở màn chính</summary>
        public static bool Back() { if (app == HOME || compact) return false; app = HOME; return true; }
        static void Hit(RectInt r, Action a) => hits.Add((r, a));
        /// <summary>chuột / ngón tay đang nằm trên máy (đang mở to)</summary>
        public static bool Over(Vector2Int mp) => FullShown && new RectInt(X, Y, W, H).Contains(mp);
        public static bool Click(Game g, Vector2Int mp)
        {
            if (!g.ui.phoneOpen) return false;
            for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].r.Contains(mp)) { hits[i].a(); return true; }
            if (!compact && new RectInt(X, Y, W, H).Contains(mp)) return true; // bấm vào máy mà trúng chỗ trống: nuốt luôn
            return false;
        }

        // ---------- tiện ích vẽ ----------
        static void Box(Canvas32 c, int x, int y, int w, int h, Color32 col)
        {
            c.Fill(x + 1, y, w - 2, h, col); c.Fill(x, y + 1, 1, h - 2, col); c.Fill(x + w - 1, y + 1, 1, h - 2, col);
        }

        // biểu tượng app 44x44: bo góc cắt 2 px, viền sáng mép trên, bóng 2 px ở đáy, hình 16 px màu kem có bóng 1 px
        static void AppIcon(Canvas32 c, int x, int y, Color32 col, string[] g, bool over, int S = 44)
        {
            var dark = Mul(col, .7f);
            if (over) col = Mul(col, 1.15f);
            for (int j = 0; j < S; j++)
            {
                int a = j == 0 || j == S - 1 ? 2 : j == 1 || j == S - 2 ? 1 : 0;
                c.Fill(x + a, y + j, S - 2 * a, 1, j >= S - 3 ? dark : col);
            }
            c.Fill(x + 2, y + 1, S - 4, 1, Mul(col, 1.15f));
            int gx = x + (S - 16) / 2, gy = y + (S - 2 - 16) / 2;
            Glyph(c, g, gx + 1, gy + 1, dark, 1);
            Glyph(c, g, gx, gy, Txt, 1);
        }
        static void Glyph(Canvas32 c, string[] g, int x, int y, Color32 col, int k)
        {
            for (int j = 0; j < g.Length; j++) for (int i = 0; i < g[j].Length; i++) if (g[j][i] == 'x') c.Fill(x + i * k, y + j * k, k, k, col);
        }

        // hình 16x16 trong biểu tượng (tự vẽ)
        static readonly string[] Bag = {
            "................",
            ".....xxxxxx.....",
            "....x......x....",
            "....x......x....",
            ".xxxxxxxxxxxxxx.",
            ".x............x.",
            ".x..xxxxxxxx..x.",
            ".x............x.",
            ".x............x.",
            ".x.....xx.....x.",
            ".x.....xx.....x.",
            ".x............x.",
            ".x............x.",
            ".xxxxxxxxxxxxxx.",
            "................",
            "................" };
        static readonly string[] Cal = {
            "....x......x....",
            ".xxxxxxxxxxxxxx.",
            ".x..x......x..x.",
            ".xxxxxxxxxxxxxx.",
            ".x............x.",
            ".x.xx.xx.xx...x.",
            ".x.xx.xx.xx...x.",
            ".x............x.",
            ".x.xx.xx.xx.x.x.",
            ".x.xx.xx.xx...x.",
            ".x............x.",
            ".x.xx.xx......x.",
            ".x.xx.xx......x.",
            ".x............x.",
            ".xxxxxxxxxxxxxx.",
            "................" };
        static readonly string[] MapG = {
            "................",
            ".xxxx....xxxx...",
            ".x..xxxxxx..xxx.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".x..x..x..x...x.",
            ".xxxx..x..x...x.",
            "....xxxxxxx..xx.",
            "...........xx...",
            "................",
            "................" };
        static readonly string[] People = {
            "................",
            "....xx.....xx...",
            "...xxxx...xxxx..",
            "...xxxx...xxxx..",
            "....xx.....xx...",
            "................",
            "..xxxxxx.xxxxxx.",
            ".xxxxxxxxxxxxxxx",
            ".xxxxxxxxxxxxxxx",
            ".xxxxxxxxxxxxxxx",
            ".xxxxxxx.xxxxxxx",
            "................",
            "................",
            "................",
            "................",
            "................" };
        static readonly string[] Photo = {
            "................",
            ".xxxxxxxxxxxxxx.",
            ".x............x.",
            ".x.........xx.x.",
            ".x.........xx.x.",
            ".x............x.",
            ".x....x.......x.",
            ".x...xxx......x.",
            ".x..xxxxx..x..x.",
            ".x.xxxxxxxxxx.x.",
            ".xxxxxxxxxxxxxx.",
            ".x............x.",
            ".xxxxxxxxxxxxxx.",
            "................",
            "................",
            "................" };
        static readonly string[] OnAir = { // cột phát sóng: app Góc Phố
            "................",
            "...x........x...",
            "..x..........x..",
            ".x...x....x...x.",
            ".x..x......x..x.",
            "x...x..xx..x...x",
            "x...x..xx..x...x",
            ".x..x......x..x.",
            ".x...x.xx.x...x.",
            "..x....xx....x..",
            "...x...xx...x...",
            ".......xx.......",
            "......xxxx......",
            "......x..x......",
            ".....xxxxxx.....",
            "................" };
        static readonly string[] Store = { // sạp có mái hiên
            "................",
            ".xxxxxxxxxxxxxx.",
            ".x.xx.xx.xx.xxx.",
            "xx.xx.xx.xx.xx.x",
            "x..xx.xx.xx.xx.x",
            "x..xx.xx.xx.xx.x",
            ".xx..x..x..x.xx.",
            ".x............x.",
            ".x.xxxxx.xxxx.x.",
            ".x.x...x.x..x.x.",
            ".x.x...x.x..x.x.",
            ".x.xxxxx.x..x.x.",
            ".x.......x..x.x.",
            ".xxxxxxxxxxxxxx.",
            "................",
            "................" };
        static readonly string[] House = {
            "................",
            ".......xx.......",
            "......xxxx......",
            ".....xx..xx.....",
            "....xx....xx....",
            "...xx......xx...",
            "..xx........xx..",
            ".xxx........xxx.",
            "...x..xxxx..x...",
            "...x..x..x..x...",
            "...x..x..x..x...",
            "...x..x..x..x...",
            "...xxxxxxxxxx...",
            "................",
            "................",
            "................" };
        static readonly string[] Camera = {
            "................",
            "................",
            ".....xxxxxx.....",
            ".....x....x.....",
            ".xxxxx....xxxxx.",
            ".x....xxxx....x.",
            ".x...x....x...x.",
            ".x..x......x..x.",
            ".x..x..xx..x..x.",
            ".x..x..xx..x..x.",
            ".x...x....x...x.",
            ".x....xxxx....x.",
            ".xxxxxxxxxxxxxx.",
            "................",
            "................",
            "................" };
        static readonly string[] Gear = {
            "................",
            ".......xx.......",
            "...x..xxxx..x...",
            "..xxxxxxxxxxxx..",
            "...xxxxxxxxxx...",
            "...xxx....xxx...",
            ".xxxx......xxxx.",
            ".xxxx......xxxx.",
            "...xxx....xxx...",
            "...xxxxxxxxxx...",
            "..xxxxxxxxxxxx..",
            "...x..xxxx..x...",
            ".......xx.......",
            "................",
            "................",
            "................" };
        static readonly string[] Scooter = {
            "................",
            "...........xx...",
            "...........x....",
            "..xxxxx....x....",
            "..xxxxx...xx....",
            "..xxxxx..xxx....",
            "...xxxxxxxxx....",
            "..xxxxxxxxxxxx..",
            ".xxxxxxxxxxxxxx.",
            ".xx..xxxxxx..xx.",
            "x..x........x..x",
            "x..x........x..x",
            ".xx..........xx.",
            "................",
            "................",
            "................" };
    }
}
