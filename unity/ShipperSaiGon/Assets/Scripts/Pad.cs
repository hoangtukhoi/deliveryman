// Nút cảm ứng cho điện thoại, máy tính bảng (bản web; thử trên Windows: AnhShipper.exe -touch, chuột giả làm một ngón tay).
// Cần lái bên trái, nút bấm bên phải. Mỗi nút giả một phím (K) nên game và minigame không phải biết có cảm ứng.
// Bản 2.0: nút hay dùng (PHANH, Máy, Túi, VÀO) xếp vòng cung quanh ngón cái phải; máy dài hơn 16:9 thì cần lái và nút lấn ra hai dải đen
// hai bên khung game (Bar), nên mở máy, mở túi không phải với tay ra giữa màn hình.
// Ngón tay chạm ngoài các nút thì tính là click chuột tại chỗ đó.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Pad
    {
        class Btn
        {
            public K k; public string label; public RectInt r; public bool round, on, down, shown;
            public int finger = -1;
        }

        public static bool On;                 // đang dùng ngón tay
        public static readonly bool Touch = Web.TouchDevice; // máy cảm ứng: luôn lái kiểu Dễ, chọn cần xoay hoặc mũi tên
        static int arrows = -1;                // 4 nút mũi tên thay cần xoay (Cài đặt > Kiểu lái)
        public static bool Arrows
        {
            get { if (arrows < 0) arrows = Array.IndexOf(Environment.GetCommandLineArgs(), "-arrows") >= 0 ? 1 : PlayerPrefs.GetInt("shipper-arrows", 0); return arrows == 1; }
            set { arrows = value ? 1 : 0; PlayerPrefs.SetInt("shipper-arrows", arrows); PlayerPrefs.Save(); Lang.ver++; } // ver: câu hướng dẫn đọc lại
        }
        public static bool Click { get; private set; }       // vừa chạm ngoài các nút
        public static bool Pressed => freeId >= 0;           // ngón tay ngoài các nút còn đang giữ
        public static Vector2Int At { get; private set; } = new Vector2Int(-999, -999);

        /// <summary>nhiều ngón cùng lúc (đàn, trống): Taps = mấy chỗ vừa chạm khung này, Downs = mấy ngón còn đang đè, không tính ngón đang bấm nút</summary>
        public static readonly List<Vector2Int> Taps = new List<Vector2Int>(), Downs = new List<Vector2Int>();

        static readonly List<Btn> all = new List<Btn>();
        static bool stick;                     // màn này có cần lái
        static int Bar;                        // bề ngang mỗi dải đen hai bên khung game (đơn vị canvas), 0 nếu màn hình 16:9
        static int S => Mathf.Min(Bar / 2, 44); // cụm nút dời ra mép chừng này
        static Vector2Int center => new Vector2Int(72 - S, 284); // giữa cần xoay / cụm mũi tên
        static Vector2Int knob;
        static int stickId = -1, freeId = -1;
        static readonly bool[] dir = new bool[4], dirWas = new bool[4]; // lên, xuống, trái, phải
        static float lastTouch = -99;
        static bool mouseTest, inited;

        struct Finger { public int id; public Vector2Int p; public bool began, ended; }
        static readonly List<Finger> fingers = new List<Finger>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { all.Clear(); left = right = null; sent = 0; inited = false; On = false; stickId = freeId = -1; lastTouch = -99; }

        static Vector2Int ToView(Vector2 m)
        {
            var v = Inp.view;
            return v.width < 1 ? new Vector2Int(-999, -999) : new Vector2Int(Mathf.FloorToInt((m.x - v.x) / v.width * Ui.SW), Mathf.FloorToInt((Screen.height - m.y - v.y) / v.height * Ui.SH));
        }

        static void Read()
        {
            fingers.Clear();
#if !ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                fingers.Add(new Finger { id = t.fingerId, p = ToView(t.position), began = t.phase == TouchPhase.Began, ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled });
            }
            if (mouseTest && fingers.Count == 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
                fingers.Add(new Finger { id = 99, p = ToView(Input.mousePosition), began = Input.GetMouseButtonDown(0), ended = Input.GetMouseButtonUp(0) });
            if (fingers.Count > 0) { lastTouch = Time.unscaledTime; On = true; }
            else if (On && !mouseTest && Time.unscaledTime - lastTouch > 1 && Input.anyKeyDown) On = false; // quay lại dùng phím, chuột
#endif
        }

        // đầu mỗi khung, trước khi game đọc phím
        public static void Update(Game g)
        {
            if (!inited) { inited = true; mouseTest = !Web.Build && !Web.Phone && Web.TouchDevice; if (Web.TouchDevice) On = true; }
            Click = false; Taps.Clear(); Downs.Clear();
            var vw = Inp.view; Bar = vw.width < 1 ? 0 : Mathf.Clamp(Mathf.FloorToInt(vw.x / (vw.width / Ui.SW)), 0, 130);
            foreach (var b in all) b.down = false;
            Array.Copy(dir, dirWas, 4);
            Read();
            Layout(g);
            foreach (var b in all) if (!b.shown) { b.on = false; b.finger = -1; }
            if (!stick) stickId = -1;

            bool freeSeen = false, stickSeen = false;
            foreach (var b in all) if (b.finger >= 0 && !fingers.Exists(f => f.id == b.finger && !f.ended)) { b.finger = -1; b.on = false; }
            foreach (var f in fingers)
            {
                if (f.began) Begin(f);
                if (f.id == stickId && !f.ended) { stickSeen = true; knob = f.p; }
                if (f.id == freeId) { At = f.p; freeSeen = !f.ended; }
            }
            foreach (var f in fingers) if (!f.ended && f.id != stickId && !all.Exists(b => b.finger == f.id)) Downs.Add(f.p);
            if (!freeSeen) freeId = -1;
            if (!stickSeen) stickId = -1;

            for (int i = 0; i < 4; i++) dir[i] = false;
            if (stickId >= 0)
            {
                Vector2 d = knob - center; float len = d.magnitude, min = Arrows ? .58f : .38f; // mũi tên: gần như chỉ 4 hướng, đè giữa hai nút mới đi chéo
                if (len > 8)
                {
                    d /= len;
                    dir[0] = d.y < -min; dir[1] = d.y > min; dir[2] = d.x < -min; dir[3] = d.x > min;
                }
            }
        }

        static void Begin(Finger f)
        {
            foreach (var b in all)
            {
                if (!b.shown || b.finger >= 0) continue;
                int m = b.round ? 6 : 4;
                if (!new RectInt(b.r.x - m, b.r.y - m, b.r.width + 2 * m, b.r.height + 2 * m).Contains(f.p)) continue;
                b.finger = f.id; b.on = b.down = true;
                return;
            }
            // cụm di chuyển đứng yên một chỗ; chạm quanh nó hoặc ra tận góc dưới bên trái đều ăn
            if (stick && stickId < 0 && (Mathf.Abs(f.p.x - center.x) < 78 && Mathf.Abs(f.p.y - center.y) < 78 || f.p.x < center.x && f.p.y > center.y - 78))
            {
                stickId = f.id; knob = f.p;
                return;
            }
            freeId = f.id; At = f.p; Click = true; Taps.Add(f.p);
        }

        public static bool Held(K k)
        {
            if (!On) return false;
            if ((int)k < 4 && dir[(int)k]) return true;
            foreach (var b in all) if (b.k == k && b.on) return true;
            return false;
        }

        public static bool Down(K k)
        {
            if (!On) return false;
            if ((int)k < 4 && dir[(int)k] && !dirWas[(int)k]) return true;
            foreach (var b in all) if (b.k == k && b.down) return true;
            return false;
        }

        // ---------- màn nào có nút gì ----------
        static void Put(K k, string label, int x, int y, int w, int h, bool round)
        {
            var b = all.Find(o => o.k == k && o.round == round);
            if (b == null) all.Add(b = new Btn { k = k, round = round });
            b.label = label; b.r = new RectInt(x, y, w, h); b.shown = true;
        }
        static void Round(K k, string label, int cx, int cy, int r) => Put(k, label, cx - r, cy - r, 2 * r, 2 * r, true);
        static void Stick() => stick = true;
        // tạm dừng: ít bấm, để lên góc trên dải đen bên trái; máy 16:9 thì nằm ở đáy như cũ
        static void Pause() { if (Bar >= 44) Put(K.P, "II", -Bar / 2 - 18, 10, 36, 28, false); else Put(K.P, "II", 150, Ui.SH - 32, 34, 28, false); }

        static void Layout(Game g)
        {
            foreach (var b in all) b.shown = false;
            stick = false; badge = ripe = 0;
            if (!On || g.atTitle || g.ui == null || Web.Busy) return;
            var m = g.ui.minigame is MinigameTest mt ? mt.inner : g.ui.minigame; // chơi thử ở menu: trò nằm trong vỏ bọc
            if (g.ui.modal != null) return; // hộp thoại: chạm thẳng vào nút, chạm đâu cũng qua trang
            if (m != null)
            {
                const int R = 34; int q = S;
                bool end = Done(m);
                if (end) return;
                if (ArcadeScreen.Playing) Round(K.Esc, Lang.T("Thoát"), Bar >= 44 ? Ui.SW + Bar / 2 : 24, 30, Bar >= 44 ? Mathf.Min(24, Bar / 2 - 3) : 20); // chơi máy ở nhà thì nghỉ ngang lúc nào cũng được
                if (m is CatchChicken) { Stick(); Round(K.Brake, "SPACE", 590 + q, 284, R); Round(K.Enter, "ENTER", 590 + q, 204, 26); }
                else if (m is CrowdWeave || m is FireHose) { Stick(); Round(K.Brake, "SPACE", 596 + q, 300, R); }
                else if (m is ChaseEscape || m is StairClimb) { Round(K.Left, "←", 48 - q, 290, R); Round(K.Right, "→", 130 - q, 290, R); Round(K.Brake, "SPACE", 592 + q, 290, R); }
                else if (m is PotSmash ps) { if (ps.Di) { Round(K.Left, "←", 48 - q, 290, R); Round(K.Right, "→", 130 - q, 290, R); Round(K.Brake, Lang.T("Đập"), 592 + q, 290, R + 2); } }
                else if (m is DanceTrend) // bốn mũi tên cùng bên trái, mỗi nút một ngón riêng để bấm nhanh
                {
                    Round(K.Up, "↑", center.x, center.y - 42, 24); Round(K.Down, "↓", center.x, center.y + 42, 24);
                    Round(K.Left, "←", center.x - 46, center.y, 24); Round(K.Right, "→", center.x + 46, center.y, 24);
                }
                else if (m is GridShop gs && (Bar >= 56 || gs.IsBag)) // túi, cửa hàng: Mua / Dùng / Bán và Đóng nằm dưới ngón cái; máy 16:9 thì bên phải tiệm là khung túi, không còn chỗ
                {
                    int bx = Bar >= 56 ? Ui.SW + Bar / 2 : 584;
                    if (gs.PadAct != null) Round(K.Enter, gs.PadAct, bx, 306, Bar >= 56 ? Mathf.Min(36, Bar / 2 - 3) : 36);
                    Round(K.Esc, Lang.T("Đóng"), bx, 228, 25);
                }
                else if (m is IPadBook || m is FishBookScreen || m is FriendsScreen || m is GachaBookScreen || m is AlbumScreen || m is PhotoAlbumScreen || m is ShellBookScreen || m is CookScreen)
                { // màn sổ, album, bếp: nút đóng ngay dưới ngón cái (bạn bè và bếp có nút Đóng riêng trong khung, máy 16:9 khỏi vẽ thêm)
                    if (Bar >= 56) Round(K.Esc, Lang.T("Đóng"), Ui.SW + Bar / 2, 306, Mathf.Min(36, Bar / 2 - 3));
                    else if (!(m is FriendsScreen || m is CookScreen || m is LiveScreen)) Round(K.Esc, Lang.T("Đóng"), Ui.SW - 27, 328, 24);
                }
                else if (m is TreoScene || m is LamScene) Round(K.Esc, Lang.T("Thôi"), 608 + q, 224, 25); // phụ treo đồ: kéo bằng ngón tay, chỉ cần nút bỏ ngang
                else if (m is FlowerPhoto fp) { if (fp.TestCho) { Round(K.Brake, Lang.T("Chụp"), 592 + q, 290, R + 2); Round(K.Enter, Lang.T("Kêu"), 606 + q, 214, 25); } }
                else if (m is BeachVolley) { Stick(); Round(K.Brake, Lang.T("Đập"), 592 + q, 290, R + 2); }
                else if (m is CakeCut cc) { if (cc.TestCho) Round(K.Brake, Lang.T("Cắt"), 592 + q, 296, R); }
                else if (m is FestScene fs) { if (fs.PadNgang) { Round(K.Left, "←", 48 - q, 290, R); Round(K.Right, "→", 130 - q, 290, R); } if (fs.PadNut != null) Round(K.Brake, fs.PadNut, 592 + q, 290, R + 2); } // chuyện lễ: chỉ lúc đang chơi trò nhỏ mới cần nút
                else if (m is StealthPhoto) Round(K.Brake, "SPACE", 592 + q, 290, R);
                else if (m is HauntHouse hh) { Stick(); if (hh.PadVerb is string v) Round(K.E, v, 594 + q, 300, 36); } // nhà ma, nhà nguyện: đi lại, xem đồ
                else if (m is NhaScene ns) { if (ns.viec == null || !ns.viec.Lock) Stick(); if (ns.PadVerb is string v2) Round(K.E, v2, 594 + q, 300, 36); Round(K.Esc, ns.viec != null ? Lang.T("Thôi") : Lang.T("Về"), 608 + q, 224, 25); } // nhà hàng xóm: đi lại, xem đồ, ngồi chơi
                else if (m is LiftRush) { Round(K.Up, "↑", 48 - q, 212, R); Round(K.Down, "↓", 48 - q, 290, R); Round(K.Brake, Lang.T("Mở cửa"), 592 + q, 290, R + 2); }
                else if (m is StreetSell)
                {
                    Round(K.Brake, "SPACE", 592 + q, 286, R); Round(K.Enter, "ENTER", 48 - q, 286, R - 4);
                    Round(K.N1, "1", 122 - q, 296, 22); Round(K.N2, "2", 176 - q, 296, 22); Round(K.N3, "3", 230 - q, 296, 22);
                }
                return;
            }
            // vòng cung quanh ngón cái phải: nút to ở (px, 306), hai nút hay bấm ngay phía trên
            bool ph = PhoneUI.Left < Ui.SW, col = ph && Bar >= 56; // điện thoại trong game đang mở; col: máy dài thì xếp nút thành cột trong dải đen, khỏi đụng điện thoại
            int px = col ? Ui.SW + Bar / 2 : ph && g.river == null ? PhoneUI.Left - 46 : Ui.SW - 46 + S;
            void Big(K k, string t) => Round(k, t, px, 306, col ? Mathf.Min(36, Bar / 2 - 3) : 36);
            void B1(K k, string t) => Round(k, t, col ? px : px + 14, col ? 232 : 224, 25); // trên nút to
            void B2(K k, string t) => Round(k, t, col ? px : px - 50, col ? 176 : 240, 25); // chéo trái
            void B3(K k, string t) => Round(k, t, col ? px : px + 14, col ? 120 : 166, 25); // cao nhất
            void B4(K k, string t) => Round(k, t, px - 46, 182, 25); // chéo trái, trên Túi
            if (g.home == null || !g.home.edit && !g.home.feed) Pause();
            if (g.home != null)
            {
                if (g.home.edit) { Big(K.R, Lang.T("Xong")); if (g.home.look < 0) B1(K.B, Lang.T("Về chỗ cũ")); return; }
                if (g.home.feed) { Big(K.Esc, Lang.T("Xong")); return; }
                Stick();
                string v = g.home.Verb;
                if (v != null) Big(K.E, v);
                B1(K.Tab, ph ? Lang.T("Cất máy") : Lang.T("Máy")); if (g.home.Top == null) B2(K.Q, Lang.T("Túi")); // cùng chỗ với lúc ở ngoài đường; trên sân thượng thì khỏi, để chừa chỗ cho mấy chậu cây
                if (ph) return;
                if (g.home.Top != null) { B3(K.H, Lang.T("Xuống phòng")); return; }
                if (g.home.CanRoof) { Round(K.H, Lang.T("Sân thượng"), center.x + 28, 184, 25); ripe = Roof.RipeN; }
                if (g.home.CanEdit) B3(K.R, Lang.T("Kê đồ"));
                if (CatBowl.On) { B4(K.F, Lang.T("Cho mèo ăn")); badge = CatBowl.HungryN; }
                return;
            }
            if (g.river != null) { Stick(); { string v = g.river.Verb; if (v != null) Big(K.E, v); } B2(K.Q, Lang.T("Túi")); B1(K.B, Lang.T("Sổ cá")); return; }
            Stick();
            if (Race.On) { Big(K.Brake, Lang.T("THẮNG")); Round(K.H, Lang.T("Còi"), px + 14, 224, 22); return; } // đang đua: chỉ lái, phanh, bấm còi
            B1(K.Tab, ph ? Lang.T("Cất máy") : Lang.T("Máy")); B2(K.Q, Lang.T("Túi"));
            if (WorldFish.On) { Big(K.E, Lang.T("CÂU")); if (!ph || col) B3(K.B, Lang.T("Sổ cá")); return; } // câu cá: cần lái bên trái (đi là thu cần), chạm chỗ trống nào cũng câu được
            // ngoài đường
            bool near = Food.Near(g) != null; // đi bộ thì không có phanh, nút to thành nút vào quán
            if (g.P.NoBike) { if (near) Big(K.E, Lang.T("VÀO")); }
            else { Big(K.Brake, Lang.T("THẮNG")); if (near) Round(K.E, Lang.T("VÀO"), col ? PhoneUI.Left - 40 : px - 84, 300, 28); }
            if (!ph && Life.CanReroll(g)) Round(K.R, Lang.T("Đổi đơn"), px - 106, 234, 22);
            if (!g.P.NoBike) Round(K.H, Lang.T("Còi"), center.x - 26, 188, 20); Round(K.F, g.P.onFoot ? Lang.T("Lên xe") : Lang.T("Xuống xe"), center.x + 28, 184, 24);
        }
        static int badge, ripe; // số mèo đang đói, hiện ở góc nút Cho mèo ăn; số chậu cây chín, ở góc nút Sân thượng

        // trò chỉ cần Space: chạm đâu cũng được
        public static bool TapIsSpace(IMinigame m) => (m is MinigameTest t ? t.inner : m) is IMinigame k && (k is BrickStack || k is PoemRhythm || k is CanToss || k is FestScene f && !f.TrongTro && !f.PadNgang || k is HoopShot);

        // minigame đã xong, chờ bấm "Tiếp tục": cất nút để chạm được vào bảng kết quả
        static bool Done(IMinigame m) => m is IPadDone d && d.PadDone;

        // ---------- vẽ ----------
        static Canvas32 left, right; static int stripW; static long sent; // hai dải đen hai bên, chỉ vẽ lại khi nút đổi
        public static void Draw(Ui u)
        {
            if (!On) { sent = 0; return; }
            Paint(u, u.c, 0);
            if (Bar < 8) return;
            if (left == null || stripW != Bar)
            {
                foreach (var o in new[] { left, right }) if (o != null) { UnityEngine.Object.Destroy(o.tex); UnityEngine.Object.Destroy(o.hiTex); }
                stripW = Bar; left = new Canvas32(Bar, Ui.SH); right = new Canvas32(Bar, Ui.SH); sent = 0;
            }
            long h = 17 + Lang.ver * 7 + badge + ripe * 1009L + PhoneUI.unread * 101L;
            void Mix(long v) => h = h * 1000003 + v;
            Mix(stick ? 1 : 0); Mix(stickId >= 0 ? knob.x * 512 + knob.y : -1); Mix(Arrows ? 1 : 0); for (int i = 0; i < 4; i++) Mix(dir[i] ? 1 : 0);
            foreach (var b in all) if (b.shown) { Mix((int)b.k * 4 + (b.on ? 1 : 0)); Mix(b.r.x * 4096 + b.r.y); Mix(b.r.width); Mix(b.label.GetHashCode()); }
            Mix(u.c.scale);
            if (h == sent) return;
            sent = h;
            left.SetScale(u.c.scale); left.Clear(); Paint(u, left, Bar); left.Apply();
            right.SetScale(u.c.scale); right.Clear(); Paint(u, right, -Ui.SW); right.Apply();
        }

        /// <summary>vẽ hai dải ngoài khung game (Game.OnGUI); r = khung game trên màn hình</summary>
        public static void Gui(Rect r)
        {
            if (!On || Bar < 8) return;
            float k = r.width / Ui.SW;
            GUI.color = new Color32(24, 21, 31, 255); // hai dải bên: nền tím than thay cho đen kịt, nút trong nổi lên được
            GUI.DrawTexture(new Rect(0, 0, r.x, Screen.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(r.xMax, 0, Screen.width - r.xMax, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (left == null || sent == 0) return;
            foreach (var (c, x) in new[] { (left, r.x - Bar * k), (right, r.xMax) })
            {
                var q = new Rect(x, r.y, Bar * k, r.height);
                GUI.DrawTexture(q, c.tex, ScaleMode.StretchToFill, true);
                c.hiTex.filterMode = Mathf.Approximately(k % c.scale, 0) ? FilterMode.Point : FilterMode.Bilinear;
                GUI.DrawTexture(q, c.hiTex, ScaleMode.StretchToFill, true);
            }
        }

        // ox: khung vẽ này lệch bao nhiêu so với khung game
        static void Paint(Ui u, Canvas32 c, int ox)
        {
            if (stick && Arrows)
            {
                int ax = center.x + ox;
                Arrow(c, ax, center.y - 42, K.Up, dir[0]); Arrow(c, ax, center.y + 42, K.Down, dir[1]);
                Arrow(c, ax - 42, center.y, K.Left, dir[2]); Arrow(c, ax + 42, center.y, K.Right, dir[3]);
            }
            else if (stick)
            {
                int sx = center.x + ox, sy = center.y;
                Disc(c, sx, sy, 40, Pal.A(Pal.Outline, 90)); RingLine(c, sx, sy, 40, Pal.A(Pal.White, 150));
                Vector2 d = stickId >= 0 ? (Vector2)(knob - center) : Vector2.zero;
                if (d.magnitude > 26) d = d.normalized * 26;
                Disc(c, sx + (int)d.x, sy + (int)d.y, 17, Pal.A(Pal.White, (byte)(stickId >= 0 ? 210 : 140)));
            }
            foreach (var b in all)
            {
                if (!b.shown || b.r.xMax + ox < 0 || b.r.x + ox > c.w) continue;
                var br = new RectInt(b.r.x + ox, b.r.y, b.r.width, b.r.height);
                int cx = br.x + br.width / 2, cy = br.y + br.height / 2;
                if (b.round)
                {
                    int r = br.width / 2;
                    Disc(c, cx, cy, r, b.on ? Pal.A(Pal.Orange, 220) : Pal.A(Pal.Outline, 130)); RingLine(c, cx, cy, r, Pal.A(Pal.White, 190));
                    if (b.k == K.Left || b.k == K.Right || b.k == K.Up || b.k == K.Down) Tri(c, cx, cy, b.k);
                    else Label(u, c, b.label, cx, cy, r);
                    int bn = b.k == K.F && b.label == Lang.T("Cho mèo ăn") ? badge : b.k == K.Tab && b.label == Lang.T("Máy") ? Mathf.Min(99, PhoneUI.unread) : b.k == K.H && b.label == Lang.T("Sân thượng") ? ripe : 0; // mèo đói, tin chưa đọc
                    if (bn > 0)
                    {
                        c.Fill(cx + r - 14, cy - r - 1, 15, 15, Pal.Outline); c.Fill(cx + r - 13, cy - r, 13, 13, Pal.RedLight); c.Text(u.F10, bn.ToString(), cx + r - 6, cy - r - 1, Pal.White, 1);
                    }
                }
                else
                {
                    GridShop.WoodBtn(c, br, b.on);
                    if (b.k == K.P) { c.Fill(cx - 5, cy - 5, 3, 10, Pal.White); c.Fill(cx + 2, cy - 5, 3, 10, Pal.White); }
                    else c.TextOutlined(u.F10, b.label, cx, cy - 8, Pal.White, 1);
                }
            }
        }

        // chữ trong nút tròn: dài quá thì ngắt làm hai dòng ở khoảng trắng gần giữa
        static void Label(Ui u, Canvas32 c, string t, int cx, int cy, int r)
        {
            int cut = -1;
            if (u.F10.Width(t) > 2 * r - 10)
                for (int i = 1; i < t.Length - 1; i++) if (t[i] == ' ' && (cut < 0 || Mathf.Abs(i - t.Length / 2) < Mathf.Abs(cut - t.Length / 2))) cut = i;
            if (cut < 0) { c.TextOutlined(u.F10, t, cx, cy - 7, Pal.White, 1); return; }
            c.TextOutlined(u.F10, t.Substring(0, cut), cx, cy - 13, Pal.White, 1); c.TextOutlined(u.F10, t.Substring(cut + 1), cx, cy - 1, Pal.White, 1);
        }

        static void Arrow(Canvas32 c, int cx, int cy, K k, bool on)
        {
            const int H = 20;
            var edge = Pal.A(Pal.White, 190);
            c.Fill(cx - H + 1, cy - H + 1, 2 * H - 2, 2 * H - 2, on ? Pal.A(Pal.Orange, 220) : Pal.A(Pal.Outline, 130));
            c.Fill(cx - H + 2, cy - H, 2 * H - 4, 1, edge); c.Fill(cx - H + 2, cy + H - 1, 2 * H - 4, 1, edge); // viền, bo góc
            c.Fill(cx - H, cy - H + 2, 1, 2 * H - 4, edge); c.Fill(cx + H - 1, cy - H + 2, 1, 2 * H - 4, edge);
            c.Fill(cx - H + 1, cy - H + 1, 1, 1, edge); c.Fill(cx + H - 2, cy - H + 1, 1, 1, edge); c.Fill(cx - H + 1, cy + H - 2, 1, 1, edge); c.Fill(cx + H - 2, cy + H - 2, 1, 1, edge);
            Tri(c, cx, cy, k);
        }

        static void Disc(Canvas32 c, int cx, int cy, int r, Color32 col)
        {
            for (int y = -r; y <= r; y++) { int w = (int)Mathf.Sqrt(r * r - y * y); c.Fill(cx - w, cy + y, 2 * w + 1, 1, col); }
        }
        static void RingLine(Canvas32 c, int cx, int cy, int r, Color32 col)
        {
            for (int y = -r; y <= r; y++)
            {
                int w = (int)Mathf.Sqrt(r * r - y * y), q = r - 2, v = Mathf.Abs(y) <= q ? (int)Mathf.Sqrt(q * q - y * y) : -1;
                if (v < 0) { c.Fill(cx - w, cy + y, 2 * w + 1, 1, col); continue; }
                c.Fill(cx - w, cy + y, w - v, 1, col); c.Fill(cx + v + 1, cy + y, w - v, 1, col);
            }
        }
        static void Tri(Canvas32 c, int x, int y, K k)
        {
            for (int i = 0; i < 12; i++)
            {
                if (k == K.Left) c.Fill(x - 7 + i, y - i, 1, 2 * i + 1, Pal.White);
                else if (k == K.Right) c.Fill(x + 7 - i, y - i, 1, 2 * i + 1, Pal.White);
                else if (k == K.Up) c.Fill(x - i, y - 7 + i, 2 * i + 1, 1, Pal.White);
                else c.Fill(x - i, y + 7 - i, 2 * i + 1, 1, Pal.White);
            }
        }
    }

    public interface IPadDone { bool PadDone { get; } }
    /// <summary>màn sổ sách phủ kín, bấm Esc là đóng: điện thoại hiện nút Đóng ở dải bên phải</summary>
    public interface IPadBook { }
}
