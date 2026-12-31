// Giao diện vẽ bằng CPU lên tấm 640x360 (Canvas32), phủ lên hình thế giới ở OnGUI của Game.
// Gồm: lớp tối ban đêm, marker + nhãn trên bản đồ, chữ nổi, HUD, thẻ đơn, điện thoại (Tab), toast, bảng sự kiện, tạm dừng.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Modal
    {
        public string title;
        public string portrait; // đường dẫn Resources/Art, null = không có chân dung
        public readonly List<(string who, string text)> lines = new List<(string who, string text)>();
        public readonly List<(string label, string value)> table = new List<(string label, string value)>();
        public readonly List<string> buttons = new List<string>();
        public bool escClose; // Esc đóng hộp thoại, không chọn gì
        public Action<int> cb;
        public Action skip;   // khác null: Esc bỏ qua cả đoạn (Prologue)
        public bool dark;     // khung hội thoại trên nền đen, không thấy phố
        public string tag;    // chữ nhỏ cạnh bảng tên, vd "nhắn tin"
        public Talk talk;     // trạng thái khung hội thoại (Talk.cs), tạo lúc mở
        public int sel;       // nút đang chọn bằng phím mũi tên (Enter bấm nút này)
        public bool IsTalk => portrait != null && table.Count == 0 && !escClose; // có mặt người thì dùng khung hội thoại, còn lại là bảng
    }

    public class Ui
    {
        public const int SW = 640, SH = 360;
        public readonly Canvas32 c = new Canvas32(SW, SH);
        public Texture2D Tex => c.tex;
        public Texture2D TextTex => c.hiTex;
        public Modal modal;
        Vector2Int lastMp;
        public IMinigame minigame; // màn chơi phụ: phủ toàn màn hình, nhận phím số
        public bool phoneOpen;

        class ToastMsg { public string msg; public float t; }
        class Floater { public float x, y, t; public string txt; public Color32 col; }
        class Bubble { public Func<Vector2> at; public string txt; public float t, life; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        // NPC nói: bong bóng nền tối viền đen, chữ trắng, đuôi chỉ xuống đầu người nói. at = đỉnh đầu (toạ độ bản đồ), đi theo người nói.
        public void Say(Func<Vector2> at, string txt)
        {
            var np = at();
            foreach (var b in bubbles) if (b.txt == txt && Vector2.Distance(b.at(), np) < 40) { b.at = at; b.t = Mathf.Max(b.t, Mathf.Min(b.life, 1.2f)); return; } // cùng người nói lại: giữ bong bóng
            float life = Mathf.Clamp(1.4f + txt.Length * .055f, 1.8f, 4.5f);
            bubbles.Add(new Bubble { at = at, txt = txt, t = life, life = life });
            if (bubbles.Count > 4) bubbles.RemoveAt(0);
        }

        public void Say(float x, float y, string txt) => Say(() => new Vector2(x, y), txt);
        public void ClearToasts() => toasts.Clear();
        public bool Toasting => toasts.Count > 0;
        public void ClearBubbles() => bubbles.Clear(); // qua map: NPC cũ bị xoá

        public static Vector2 PosOf(Component c) { var p = c.transform.localPosition; return new Vector2(p.x, -p.y); }

        void Bubbles()
        {
            foreach (var b in bubbles)
            {
                var a = b.at();
                var p = S(a.x, a.y);
                var lines = new List<string>();
                string line = "";
                foreach (var w in b.txt.Split(' '))
                {
                    string t2 = line.Length == 0 ? w : line + " " + w;
                    if (F10.Width(t2) > 140 && line.Length > 0) { lines.Add(line); line = w; } else line = t2;
                }
                lines.Add(line);
                int tw = 0; foreach (var l in lines) tw = Mathf.Max(tw, F10.Width(l));
                int bw = tw + 12, bh = lines.Count * 12 + 6;
                int bx = Mathf.Clamp(p.x - bw / 2, 2, SW - bw - 2), by = p.y - 6 - bh;
                if (by < 2) by = 2;
                byte al = (byte)(255 * Mathf.Clamp01(b.t / .25f) * Mathf.Clamp01((b.life - b.t) / .12f));
                var edge = Pal.A(Pal.Outline, al);
                var fill = Pal.A(Pal.White, al);                                                   // nền trắng, chữ đen, viền đen
                c.Fill(bx + 1, by, bw - 2, bh, edge); c.Fill(bx, by + 1, bw, bh - 2, edge);           // viền đen, góc bo 1 px
                c.Fill(bx + 2, by + 1, bw - 4, bh - 2, fill); c.Fill(bx + 1, by + 2, bw - 2, bh - 4, fill);
                int tx = Mathf.Clamp(p.x, bx + 5, bx + bw - 6);                                    // đuôi nhọn chỉ xuống
                for (int i = 0; i < 4; i++) { c.Fill(tx - 3 + i, by + bh - 1 + i, 7 - 2 * i, 1, edge); if (i < 3) c.Fill(tx - 2 + i, by + bh - 1 + i, 5 - 2 * i, 1, fill); }
                for (int i = 0; i < lines.Count; i++) c.Text(F10, lines[i], bx + bw / 2, by + 1 + i * 12, Pal.A(Pal.Outline, al), 1);
            }
        }
        readonly List<ToastMsg> toasts = new List<ToastMsg>();
        public string TestToast => toasts.Count > 0 ? toasts[toasts.Count - 1].msg : "";
        readonly List<Floater> floats = new List<Floater>();

        readonly Img kit, phone, hud, bar, arrow, mPick, mDrop, cargo;
        readonly Dictionary<string, (RectInt r, int l, int t, int rr, int b)> P = new Dictionary<string, (RectInt, int, int, int, int)>
        {
            { "card", (new RectInt(0, 0, 16, 16), 4, 4, 4, 5) },
            { "order-pickup", (new RectInt(18, 0, 16, 16), 5, 4, 4, 5) },
            { "order-deliver", (new RectInt(36, 0, 16, 16), 5, 4, 4, 5) },
            { "button", (new RectInt(54, 0, 16, 16), 4, 4, 4, 5) },
            { "button-alt", (new RectInt(108, 0, 16, 16), 4, 4, 4, 5) },
            { "key-badge", (new RectInt(0, 18, 14, 14), 4, 4, 4, 5) },
            { "tag", (new RectInt(16, 18, 10, 10), 3, 3, 3, 3) },
            { "header", (new RectInt(28, 18, 16, 18), 4, 4, 4, 4) },
            { "panel", (new RectInt(0, 38, 24, 24), 7, 7, 7, 8) },
        };

        static readonly Color32 Ink = Pal.Outline, Muted = Pal.Concrete;
        public PFont F10 => Art.F10;
        public PFont F12 => Art.F12;
        int viewL, viewT;
        RectInt cardsRect = new RectInt(SW - 156, 0, 156, 120);
        static readonly RectInt hudRect = new RectInt(0, 0, 164, 112);
        readonly List<RectInt> offerRects = new List<RectInt>(), btnRects = new List<RectInt>();

        // ô đơn mới dưới chuột (-1 nếu không có)
        public int OfferAt(Vector2Int p) { for (int i = 0; i < offerRects.Count; i++) if (offerRects[i].Contains(p)) return i; return -1; }
        // nút hộp thoại dưới chuột (-1 nếu không có)
        public int ButtonAt(Vector2Int p) { for (int i = 0; i < btnRects.Count; i++) if (btnRects[i].Contains(p)) return i; return -1; }

        public Ui()
        {
            kit = Art.Img("ui/phone/ui-kit");
            phone = Art.Img("ui/phone/phone-frame");
            hud = Art.Img("ui/hud-icons");
            bar = Art.Img("ui/bar-frame");
            arrow = Art.Img("ui/arrow-guide");
            mPick = Art.Img("ui/marker-pickup");
            mDrop = Art.Img("ui/marker-dropoff");
            cargo = Art.Img("icons/cargo-icons-16");
        }

        public void Open(Modal m) => modal = m;

        public void Toast(string s) => Toast(s, true);
        void Toast(string s, bool beep)
        {
            if (Bot.On) Bot.Heard(s);
            toasts.Add(new ToastMsg { msg = s, t = 3.2f });
            if (beep) Sfx.Play("toast", .5f);
            while (toasts.Count > 3) toasts.RemoveAt(0);
        }

        // thông báo: hiện toast như cũ và lưu vào điện thoại (Tin nhắn nếu có người gửi, Thông báo nếu không)
        // thanh hướng dẫn ở đáy minigame: dải gỗ cam (trắng chỉ dành cho bong bóng chat)
        static readonly Color32 HOut = new Color32(0x4a, 0x1c, 0x24, 255), HBase = new Color32(0xc9, 0x7b, 0x4c, 255),
            HLight = new Color32(0xe3, 0x9a, 0x62, 255), HDark = new Color32(0xa3, 0x5a, 0x37, 255), HCream = new Color32(255, 238, 212, 255);
        public void HintBar(string msg, int y)
        {
            int x = 8, w = SW - 16, h = 24;
            c.Fill(x + 2, y + 2, w, h, Pal.A(Pal.Outline, 120));
            c.Fill(x + 1, y, w - 2, h, HOut); c.Fill(x, y + 1, w, h - 2, HOut);
            c.Fill(x + 1, y + 1, w - 2, h - 2, HBase);
            c.Fill(x + 2, y + 1, w - 4, 2, HLight);
            c.Fill(x + 1, y + h - 3, w - 2, 2, HDark);
            for (int k = x + 12; k < x + w - 20; k += 37) c.Fill(k, y + 8 + (k / 37) % 3 * 3, 9, 1, HDark); // vân gỗ
            c.TextOutlined(F10, Fit(F10, msg, w - 24), SW / 2, y + 5, HCream, 1);
        }
        public void Notify(string s, string from = null)
        {
            bool ring = from != null && Songs.PlayRing(); // tự chế chuông trên đàn trong phòng (Nhac.cs)
            Toast(from != null ? from + ": " + s : s, !ring);
            PhoneUI.Notify(s, from);
        }

        public void Float(float x, float y, string txt, Color32 col) => floats.Add(new Floater { x = x, y = y, txt = txt, col = col, t = 1.3f });

        // mũi tên pixel chỉ xuống, đỉnh trên giữa tại (cx, y): 11 x 12 px
        static readonly string[] ArrowPx = {
            "..#######..", "..#yyyyy#..", "..#yyyyy#..", "..#yyyyy#..", "..#yyyyy#..",
            "###yyyyy###", "#yyyyyyyyy#", ".#yyyyyyy#.", "..#yyyyy#..", "...#yyy#...", "....#y#....", ".....#....." };
        // mũi tên tam giác xanh lá ở lối sang map khác, nhấp nhô theo hướng chỉ. dir: 0 lên, 1 xuống, 2 trái, 3 phải; tâm (cx, cy)
        public static void ExitArrow(Canvas32 c, int cx, int cy, int dir, int s = 1)
        {
            int bob = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4f)) * 3 * s);
            int H = 8, W = 8; // nửa đáy W, cao H (điểm), mỗi điểm s x s
            Color32 hi = new Color32(0xa8, 0xf0, 0x78, 255), mid = new Color32(0x5c, 0xc8, 0x4c, 255), lo = new Color32(0x34, 0x8c, 0x3c, 255);
            for (int pass = 0; pass < 2; pass++)
                for (int v = -1; v <= H + 1; v++)
                    for (int u = -W - 2; u <= W + 2; u++)
                    {
                        // tam giác đỉnh v = 0, đáy v = H
                        float half = v * (float)W / H;
                        bool inside = v >= 0 && v <= H && Mathf.Abs(u) <= half;
                        bool edge = v >= -1 && v <= H + 1 && Mathf.Abs(u) <= (v + 1) * (float)W / H + 1;
                        if (pass == 0 ? !edge : !inside) continue;
                        Color32 col = pass == 0 ? Pal.Outline : (v >= H - 1 ? lo : u < 0 && Mathf.Abs(u) > half - 2 ? hi : mid);
                        int lx = u, ly = v - H / 2;
                        int px, py, bx = 0, by = 0;
                        switch (dir)
                        {
                            case 1: px = -lx; py = -ly; by = bob; break;
                            case 2: px = ly; py = -lx; bx = -bob; break;
                            case 3: px = -ly; py = lx; bx = bob; break;
                            default: px = lx; py = ly; by = -bob; break;
                        }
                        c.Fill(cx + px * s + bx, cy + py * s + by, s, s, col);
                    }
        }

        public static void Arrow(Canvas32 c, int cx, int y, bool hv)
        {
            Color32 fill = hv ? Pal.White : Pal.WallYLight, shade = hv ? Pal.ConcreteLight : Pal.WallY;
            int x0 = cx - 5;
            for (int j = 0; j < ArrowPx.Length; j++)
                for (int i = 0; i < ArrowPx[j].Length; i++)
                {
                    char ch = ArrowPx[j][i];
                    if (ch == '.') continue;
                    var col = ch == '#' ? Pal.Outline : (i >= 6 ? shade : fill);
                    c.Put(x0 + i, y + j, col);
                }
        }

        // ---------- tiện ích vẽ ----------
        public void Nine(string piece, int x, int y, int w, int h)
        {
            var p = P[piece];
            c.Nine(kit, p.r, p.l, p.t, p.rr, p.b, x, y, w, h);
        }

        public void DarkBox(int x, int y, int w, int h) => c.Nine(bar, new RectInt(0, 0, 8, 8), 2, 2, 2, 2, x, y, w, h);

        void Icon(int i, int x, int y) => c.Blit(hud, i * 8, 0, 8, 8, x, y);

        void Bar(int x, int y, int w, float frac, Color32 col) => Pill(c, x, y, w, PILL_H, frac, col);

        void CardBar(int x, int y, int w, float frac, Color32 col) // thanh tình trạng hàng trên thẻ đơn (thấp, kiểu cũ)
        {
            DarkBox(x, y, w, 8);
            c.Fill(x + 2, y + 2, Mathf.RoundToInt((w - 4) * Mathf.Clamp01(frac)), 4, col);
        }

        public const int PILL_H = 9; // thanh độ no, sức khỏe, xăng: cao 9 px, hai đầu bo tròn

        // thanh bo tròn hai đầu kiểu pixel: viền tối, lòng tối, phần đầy có một dải sáng ở trên
        public static void Pill(Canvas32 c, int x, int y, int w, int h, float frac, Color32 col)
        {
            int In(int j) { int d = Mathf.Min(j, h - 1 - j); return d == 0 ? 2 : d == 1 ? 1 : 0; }
            var back = new Color32(46, 40, 52, 255);
            var hi = Color32.Lerp(col, Pal.White, .35f);
            int fw = Mathf.RoundToInt((w - 2) * Mathf.Clamp01(frac));
            for (int j = 0; j < h; j++)
            {
                int a = In(j);
                c.Fill(x + a, y + j, w - 2 * a, 1, Pal.Outline);
                if (j == 0 || j == h - 1) continue;
                int b = a + (a == 0 ? 1 : 0) + (j == 1 || j == h - 2 ? 1 : 0); // lòng thanh, đầu cũng bo
                b = Mathf.Max(b, 1);
                int x0 = x + b, x1 = x + w - b;
                c.Fill(x0, y + j, x1 - x0, 1, back);
                int fx1 = Mathf.Min(x1, x + 1 + fw);
                if (fx1 > x0) c.Fill(x0, y + j, fx1 - x0, 1, j == 2 ? hi : col);
            }
        }

        public string Fit(PFont f, string s, int maxW)
        {
            if (f.Width(s) <= maxW) return s; Shot.Cut(s);
            while (s.Length > 1 && f.Width(s + "…") > maxW) s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        public Vector2Int S(float x, float y) => new Vector2Int(Mathf.RoundToInt(x) - viewL, Mathf.RoundToInt(y) - viewT);
        static bool OnScreen(Vector2Int p, int m) => p.x > -m && p.y > -m && p.x < SW + m && p.y < SH + m;

        // Vẽ ảnh xoay quanh tâm (lấy pixel gần nhất). ang: radian, theo chiều kim đồng hồ trên màn hình.
        void BlitRot(Img src, int cx, int cy, float ang)
        {
            float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
            int r = Mathf.CeilToInt(Mathf.Max(src.w, src.h) * .75f);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    float sx = dx * cs + dy * sn + src.w / 2f, sy = -dx * sn + dy * cs + src.h / 2f;
                    int ix = Mathf.FloorToInt(sx), iy = Mathf.FloorToInt(sy);
                    if (ix < 0 || iy < 0 || ix >= src.w || iy >= src.h) continue;
                    c.Put(cx + dx, cy + dy, src.px[iy * src.w + ix]);
                }
        }

        void Ring(int cx, int cy, float frac)
        {
            for (int i = 0; i < 64; i++)
            {
                float an = i / 64f * Mathf.PI * 2;
                for (float rr = 5.5f; rr <= 8.5f; rr += 1f)
                    c.Put(cx + Mathf.RoundToInt(Mathf.Sin(an) * rr), cy - Mathf.RoundToInt(Mathf.Cos(an) * rr), Pal.Outline);
            }
            int n = Mathf.RoundToInt(64 * Mathf.Clamp01(frac));
            for (int i = 0; i < n; i++)
            {
                float an = i / 64f * Mathf.PI * 2;
                for (float rr = 6.5f; rr <= 7.5f; rr += 1f)
                    c.Put(cx + Mathf.RoundToInt(Mathf.Sin(an) * rr), cy - Mathf.RoundToInt(Mathf.Cos(an) * rr), Pal.WallY);
            }
        }

        // ---------- vẽ mỗi frame ----------
        public void Draw(float dt, bool running, int camX, int camY)
        {
            var g = Game.I;
            var pl = g.P;
            viewL = camX - SW / 2;
            viewT = camY - SH / 2;
            int ts = Canvas32.force > 0 ? Canvas32.force : Canvas32.Pick(Mathf.Min(Screen.width / (float)SW, Screen.height / (float)SH));
            c.SetScale(ts); Art.TextScale(ts);
            c.Clear();

            for (int i = toasts.Count - 1; i >= 0; i--) if ((toasts[i].t -= dt) <= 0) toasts.RemoveAt(i);
            if (running) for (int i = floats.Count - 1; i >= 0; i--) if ((floats[i].t -= dt) <= 0) floats.RemoveAt(i);
            if (running) for (int i = bubbles.Count - 1; i >= 0; i--) if ((bubbles[i].t -= dt) <= 0) bubbles.RemoveAt(i);
            btnRects.Clear();

            // trong phòng trọ: vẽ phòng thay cho thành phố
            if (g.home != null || g.river != null)
            {
                if (g.home != null) g.home.Draw(this); else g.river.Draw(this);
                if (g.home != null) { PhoneUI.Update(this, g, dt); if (minigame == null && modal == null && !g.home.edit && !g.home.feed) PhoneUI.Draw(this, g); }
                if (minigame != null) { minigame.Draw(this, dt); OverScene(dt); }
                else if (modal != null)
                {
                    if (modal.IsTalk) { if (modal.talk == null) modal.talk = new Talk(this, modal); modal.talk.Draw(dt); }
                    else DrawModal(modal);
                }
                Toasts();
                Pad.Draw(this);
                c.Apply();
                return;
            }

            // đêm: phủ tối, chừa quầng đèn pha trước mũi xe
            float dark = g.Dark();
            if (Maps.Cur.haunt) // sương mù: phủ một lớp xám tím, dày mỏng chậm theo thời gian
                c.Fill(0, 0, SW, SH, Pal.A(new Color32(150, 156, 196, 255), (byte)(34 + 14 * Mathf.Sin(g.clock * .21f))));
            if (dark > 0)
            {
                float ahead = pl.NoBike ? 0 : 36; // đi bộ: tắt đèn pha; đang chèo thuyền: đèn bão treo trên thuyền, sáng quanh mình
                var hp = S(pl.x + Mathf.Cos(pl.a) * ahead, pl.y + Mathf.Sin(pl.a) * ahead);
                c.NightOverlay(dark, hp.x, hp.y, !pl.NoBike ? Upgrades.LightR : pl.boat ? 48 : 0);
                foreach (var l in Season.Lights)
                {
                    var q = S(l.x, l.y);
                    if (q.x > -l.z && q.x < SW + l.z && q.y > -l.z && q.y < SH + l.z) c.NightLight(dark, q.x, q.y, l.z);
                }
                if (g.world.canh != null)
                    foreach (var l in g.world.canh.Lights)
                    {
                        var q = S(l.x, l.y);
                        if (q.x > -l.z && q.x < SW + l.z && q.y > -l.z && q.y < SH + l.z) c.NightLight(dark, q.x, q.y, l.z);
                    }
            }
            g.weather.Draw(c, g.clock, camX, camY);
            Photo.Tick();
            if (Photo.pending) Photo.Grab(this, g.WorldRT); // máy ảnh: lấy khung phố + lớp đêm/mưa, chưa dính giao diện
            if (Needs.Blink > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(230 * Mathf.Clamp01(Needs.Blink / .25f))));

            if (minigame == null && modal != null && modal.IsTalk)
            {
                // đang nói chuyện: cất HUD, thẻ đơn, điện thoại cho thoáng
                if (modal.talk == null) modal.talk = new Talk(this, modal);
                modal.talk.Draw(dt);
                Toasts();
                Pad.Draw(this);
                c.Apply();
                return;
            }

            if (g.atTitle)
            {
                if (minigame != null) minigame.Draw(this, dt);
                Toasts();
                Pad.Draw(this);
                c.Apply();
                return;
            }

            if (Film.clean && minigame == null && modal == null) { Bubbles(); c.Apply(); return; } // quay phim: chỉ chừa bong bóng thoại

            WorldFish.Draw(this); // người câu cá ngoài phố (vẽ trên lớp giao diện)
            WorldLabels(g);
            EdgeArrows(g);
            Hud(g);
            Race.Draw(this, g, S);
            if (g.mapTitleT > 0 && !g.challenge) // tên map giữa màn hình sau khi qua cầu
            {
                c.TextOutlined(F12, Maps.Cur.name, SW / 2, 70, Pal.WallYLight, 1);
                c.TextOutlined(F10, Maps.CurDesc, SW / 2, 90, Pal.White, 1);
            }
            PhoneUI.Update(this, g, dt);
            int cardsX = PhoneUI.FullShown ? PhoneUI.X - 158 : SW - 156;
            if (!Race.On) Cards(g, cardsX); // đang đua: không có đơn, cất thẻ đơn cho thoáng
            PhoneUI.Draw(this, g);
            Toasts();
            if (running && !Film.On && !Race.On)
            {
                string hint = Tutorial.Hint(g, dt);
                if (hint != null)
                {
                    int hw = Pad.On ? 260 : 300;
                    var hl = F10.Wrap(hint, hw - 20);
                    int hh = hl.Count * 13 + 10;
                    int hx = Pad.On ? 142 : 6, hy = Pad.On ? SH - hh - 40 : SH - hh - 22; // có cần lái ở góc dưới thì dời lên trên
                    Nine("panel", hx, hy, hw, hh);
                    for (int i = 0; i < hl.Count; i++) c.Text(F10, hl[i], hx + 10, hy + 4 + i * 13, Ink);
                }
            }
            if (minigame != null) { minigame.Draw(this, dt); OverScene(dt); }
            else if (modal != null) DrawModal(modal);
            Pad.Draw(this);
            Photo.DrawFlash(c, dt);
            c.Apply();
        }

        // cảnh ngày lễ (FestScene): hộp thoại và lời báo nằm trên cảnh
        void OverScene(float dt)
        {
            if (!(minigame is FestScene || minigame is ITalkScene)) return;
            if (modal != null)
            {
                if (modal.IsTalk) { if (modal.talk == null) modal.talk = new Talk(this, modal); modal.talk.Draw(dt); }
                else DrawModal(modal);
            }
            if (g0 == null) Toasts();
        }
        static HomeScene g0 => Game.I.home; // trong phòng trọ thì Draw tự vẽ lời báo

        // Nhãn trên bản đồ: bỏ qua nếu chạm cột thẻ đơn hoặc ô HUD (trước đây "Cây xăng · bấm E" đè lên chữ của thẻ).
        void Label(string s, Vector2Int p, Color32 col)
        {
            int w = F10.Width(s) + 4;
            var r = new RectInt(p.x - w / 2, p.y - 2, w, 14);
            if (r.Overlaps(cardsRect) || r.Overlaps(hudRect)) return;
            c.TextOutlined(F10, s, p.x, p.y, col);
        }

        // nhãn và vòng tiến độ theo toạ độ bản đồ, cho Incidents
        public void Mark(float x, float y, string s, Color32 col)
        {
            var p = S(x, y);
            if (OnScreen(p, 60)) Label(s, p, col);
        }

        public void RingAt(float x, float y, float frac)
        {
            var p = S(x, y);
            Ring(p.x, p.y, frac);
        }

        void WorldLabels(Game g)
        {
            g.inc.DrawLabels(this);
            var pl = g.P;
            // tên quán
            foreach (var it in Data.Items)
            {
                var l = it.lot;
                if (l == null) continue;
                float top = l.bottom - Art.Tex("buildings/" + l.shell).height;
                var p = S(l.door.x, top - 12);
                if (OnScreen(p, 60)) Label(it.shopName, p, Pal.White);
            }
            foreach (var l in g.world.lots)
            {
                if (l.place == null) continue;
                var p = S(l.door.x, l.bottom - Art.Tex("buildings/" + l.shell).height - 12);
                if (OnScreen(p, 60)) Label(l.place, p, Pal.White);
            }
            foreach (var hp in Trends.hot)
            {
                var tp = S(hp.lot.door.x, hp.lot.door.y - 58);
                if (OnScreen(tp, 60) && ((int)(Film.Now * 2)) % 2 == 0) Label("HOT · " + hp.name, tp, Pal.OrangeLight);
            }
            var gp = S(g.world.gasPoint.x, (g.world.gasBlock.oy + 2) * World.T - 14);
            if (OnScreen(gp, 60)) Label(Lang.T("Cây xăng"), gp, Pal.WallY);
            // biển xuống Bãi Sông Lau ở cuối đường mép dưới
            if (g.world.riverPoint.x > 0)
            {
                var rp = S(g.world.riverPoint.x, g.world.riverPoint.y - 76);
                if (OnScreen(rp, 60)) { Label(Lang.T("Xuống Bãi Sông Lau"), rp, Pal.LeafLight); ExitArrow(c, rp.x, rp.y + 30, 1); }
            }
            // biển ở cầu sang map bên cạnh
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (g.challenge || !g.world.HasExit(sd)) continue;
                int to = sd < 0 ? Maps.Left : Maps.Right;
                var ep = S(sd < 0 ? 104 : World.WPX - 104, g.world.ExitY0 - 8);
                if (!OnScreen(ep, 80)) continue;
                bool open = Maps.Open(to);
                string txt = (sd < 0 ? "<< " : "") + Lang.T("Cầu sang ") + Maps.NameOf(to) + (sd > 0 ? " >>" : "");
                Label(txt, ep, open ? Pal.WallYLight : Pal.ConcreteLight);
                if (open) ExitArrow(c, ep.x + (sd < 0 ? -40 : 40), ep.y + 30, sd < 0 ? 2 : 3);
                if (!open) Label(to < 0 ? Lang.T("Sắp mở") : Lang.T("Cần cấp ") + Maps.All[to].needLv, new Vector2Int(ep.x, ep.y + 13), Pal.OrangeLight);
            }

            // xe đang dựng: nhãn trên xe (gần thì nhắc phím F)
            if (pl.onFoot)
            {
                var bp = S(pl.bx, pl.by - 22);
                if (OnScreen(bp, 30) && !pl.fishing) Label(pl.NearBike ? Lang.T("F: lên xe") : Lang.T("Xe của mình"), bp, pl.NearBike ? Pal.WallYLight : Pal.TealLight);
            }

            // nút ghé quán / nhà / cây xăng khi dừng gần
            Food.tagStop = null;
            var near = Mathf.Abs(pl.sp) < 30 && !pl.Crashing && !Race.On ? Food.Near(g) : null;
            // đang có đơn lấy/giao ngay chỗ này thì để marker đơn nói chuyện, không hiện mũi tên
            if (near != null) foreach (var o in g.orders.active) if (Vector2.Distance(o.Target, near.pos) < 40) { near = null; break; }
            if (near != null)
            {
                // mũi tên nhún chỉ xuống cửa quán: Enter hoặc click để vào
                var tp = S(near.pos.x, near.labelY);
                int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4f)) * -3);
                var r = new RectInt(tp.x - 8, tp.y - 10 + ab, 16, 16); // vùng click rộng hơn mũi tên chút
                Arrow(c, tp.x, r.y + 2, r.Contains(Inp.Mouse2));
                Food.tagStop = near; Food.tagRect = r;
            }

            // marker điểm lấy / giao
            int bob = Mathf.RoundToInt(Mathf.Sin(Film.Now * 5f) * 1.5f);
            foreach (var o in g.orders.active)
            {
                bool del = o.stage == Order.DELIVER;
                if (o.at != null) continue; // đang bị giật: Incidents tự vẽ nhãn
                var p = S(o.Target.x, o.Target.y);
                if (!OnScreen(p, 20)) continue;
                c.Blit(del ? mDrop : mPick, p.x - 8, p.y - 16 + bob);
                c.TextOutlined(F10, del ? o.name : o.From, p.x, p.y - 32, del ? Pal.TealLight : Pal.OrangeLight);
                if (del) c.TextOutlined(F10, o.c.addr, p.x, p.y - 45, Pal.White);
            }

            // vòng tiến độ: quán đang làm / chờ khách ra nhận
            foreach (var o in g.orders.active)
            {
                float pr = o.stage == Order.COOK ? o.cook / o.cookNeed : o.stage == Order.DELIVER && o.wait > 0 ? o.wait / .9f : -1;
                if (pr < 0) continue;
                var p = S(pl.x, pl.y - 28);
                Ring(p.x, p.y, pr);
                if (o.stage == Order.COOK) c.TextOutlined(F10, Lang.T("Quán đang làm…"), p.x, p.y - 22, Pal.White);
                break;
            }

            foreach (var f in floats)
            {
                var p = S(f.x, f.y - (1.3f - f.t) * 18);
                c.TextOutlined(F10, f.txt, p.x, p.y - 7, f.col);
            }
            Bubbles();
        }

        void EdgeArrows(Game g)
        {
            const int m = 16;
            if (MailRun.On)
            {
                var q = S(MailRun.Target.x, MailRun.Target.y);
                if (q.x > m && q.y > m && q.x < SW - m && q.y < SH - m)
                {
                    c.Blit(mDrop, q.x - 8, q.y - 16 + Mathf.RoundToInt(Mathf.Sin(Film.Now * 5f) * 1.5f));
                    c.TextOutlined(F10, MailRun.Addr, q.x, q.y - 32, Pal.WallYLight);
                }
                else PointArrow(MailRun.Target.x, MailRun.Target.y, Pal.WallYLight);
            }
            foreach (var o in g.orders.active)
            {
                var p = S(o.Target.x, o.Target.y);
                if (p.x > m && p.y > m && p.x < SW - m && p.y < SH - m) continue;
                PointArrow(o.Target.x, o.Target.y, o.stage == Order.DELIVER ? Pal.TealLight : Pal.OrangeLight);
            }
        }

        // mũi tên chỉ đường: xoay quanh người chơi (cách ~58 px), không dính mép màn hình để khỏi bị thẻ đơn, bảng chỉ số che
        public const float POINT_R = 58;
        public void PointArrow(float wx, float wy, Color32 col)
        {
            var pl = Game.I.P;
            var pp = S(pl.x, pl.y - 10); // tâm hình xe, không phải bánh
            var q = S(wx, wy);
            float a = Mathf.Atan2(q.y - pp.y, q.x - pp.x);
            int ex = pp.x + Mathf.RoundToInt(Mathf.Cos(a) * POINT_R), ey = pp.y + Mathf.RoundToInt(Mathf.Sin(a) * POINT_R * .8f);
            BlitRot(arrow, ex, ey, a + Mathf.PI / 2);
            c.Fill(ex - 2, ey - 2, 4, 4, col);
        }

        // độ no, sức khỏe (dùng cả trong phòng trọ)
        void NeedRows(Game g, int x, int y)
        {
            Bowl(x + 6, y);
            Bar(x + 18, y, 70, Needs.full / 100f, Needs.full <= 0 ? Pal.RedLight : Needs.full < 20 ? Pal.OrangeLight : Pal.Orange);
            c.Text(F10, Mathf.RoundToInt(Needs.full).ToString(), x + 92, y - 7, Needs.full < 20 ? Pal.OrangeLight : Pal.White);
            Heart(x + 6, y + 13);
            Bar(x + 18, y + 13, 70, Needs.hp / 100f, Needs.hp < 25 ? Pal.RedLight : Needs.hp < 50 ? Pal.Orange : Pal.Teal);
            c.Text(F10, Mathf.RoundToInt(Needs.hp).ToString(), x + 92, y + 6, Needs.hp < 25 ? Pal.RedLight : Pal.White);
        }

        void Bowl(int x, int y)
        {
            c.Fill(x, y + 3, 8, 1, Pal.Outline); c.Fill(x + 1, y + 4, 6, 2, Pal.White); c.Fill(x + 1, y + 6, 6, 1, Pal.Outline); c.Fill(x + 2, y + 7, 4, 1, Pal.Outline);
            c.Fill(x + 1, y + 1, 6, 2, Pal.Line); c.Fill(x + 2, y, 4, 1, Pal.Line);
        }

        void Heart(int x, int y)
        {
            c.Fill(x + 1, y + 1, 2, 1, Pal.RedLight); c.Fill(x + 5, y + 1, 2, 1, Pal.RedLight);
            c.Fill(x, y + 2, 8, 2, Pal.RedLight); c.Fill(x + 1, y + 4, 6, 1, Pal.Red); c.Fill(x + 2, y + 5, 4, 1, Pal.Red); c.Fill(x + 3, y + 6, 2, 1, Pal.Red);
        }

        // bảng nhỏ trong phòng trọ: giờ, tiền, độ no, sức khỏe, bệnh
        public void StatsPanel(Game g, int x, int y)
        {
            DarkBox(x, y, 172, 50);
            Icon(2, x + 6, y + 6);
            c.Text(F10, g.Hhmm() + Lang.T(" · Ngày ") + g.day, x + 18, y - 1, Pal.White);
            c.Text(F10, Data.K(g.money), x + 166, y - 1, g.money < 0 ? Pal.RedLight : Pal.WallYLight, 2);
            NeedRows(g, x, y + 20);
            c.Text(F10, LvFit(54), x + 166, y + 19, Pal.TealLight, 2);
            string st = Needs.State();
            if (st != "") c.TextOutlined(F10, st, x + 2, y + 54, Pal.RedLight, 0);
        }

        static string LvText => Level.lv >= Level.MAX ? "Lv.6 " + Lang.T("Lão làng") : "Lv." + Level.lv + " " + Level.xp + "/" + Level.Need;

        /// <summary>chữ cấp vừa bề ngang w: không đủ chỗ thì chỉ còn "Lv.6"</summary>
        string LvFit(int w) => F10.Width(LvText) <= w ? LvText : "Lv." + Mathf.Min(Level.lv, Level.MAX);

        void Hud(Game g)
        {
            var pl = g.P;
            DarkBox(6, 6, 172, Needs.On ? 74 : 46);
            Icon(2, 12, 12);
            string clk = g.Hhmm() + Lang.T(" · Ngày ") + g.day;
            c.Text(F10, clk, 24, 5, Pal.White);
            c.Text(F10, LvFit(142 - F10.Width(clk)), 172, 5, Pal.TealLight, 2); // chơi lâu, số ngày ba chữ số: bỏ bớt chữ cho khỏi đè
            Icon(0, 12, 25);
            c.Text(F10, Data.K(g.money), 24, 18, g.money < 0 ? Pal.RedLight : Pal.WallYLight);
            Icon(1, 88, 25);
            c.Text(F10, (g.ratings > 0 ? (g.starsSum / (float)g.ratings).ToString("0.0") : "5.0"), 100, 18, Pal.White);
            Icon(4, 12, 38);
            bool blink = pl.fuel < 20 && ((int)(Film.Now * 3)) % 2 == 0;
            Bar(24, 38, 70, pl.fuel / 100f, blink ? Pal.RedLight : Pal.Red);
            c.Text(F10, Mathf.RoundToInt(pl.Kmh) + " km/h", 172, 31, Pal.White, 2);
            int ly = 54;
            if (Needs.On) { NeedRows(g, 6, 50); ly = 82; }
            void Line(string s, Color32 col) { c.TextOutlined(F10, s, 8, ly, col, 0); ly += 12; }
            if (pl.fuel < 15) Line(pl.fuel <= 0 ? Lang.T("HẾT XĂNG! Dắt xe tới cây xăng") : Lang.T("Sắp hết xăng!"), Pal.RedLight);
            if (Season.Now >= 0) Line(Season.NewYear ? Lang.T("Mùng Một Tết") : RealTime.On ? Le.Up(Season.Cur.Mua) : Lang.T("Mùa lễ: ") + Season.Cur.name, Pal.WallYLight);
            if (g.inc.SantaLine is string sl) Line(sl, Pal.White);
            Line(Maps.Cur.name + (g.weather.Raining ? " · " + g.weather.Name : "") + (Bag.boostT > 0 ? Lang.T(" · tăng lực ") + Mathf.CeilToInt(Bag.boostT) + "s" : ""), Pal.ConcreteLight);
            string st = Needs.State();
            if (st != "") Line(st, Pal.RedLight);
            string bf = Needs.Buffs();
            if (bf != "") Line(bf, Pal.TealLight);
            if (MailRun.On) Line(MailRun.Text, Pal.WallYLight);
            if (Rent.Cut) Line(Lang.T("Phòng bị cúp điện, đóng trọ cho Dì Nga"), Pal.OrangeLight);
            string ms = g.challenge || Maps.Cur.NoOrders ? null : Missions.Line(g);
            if (ms != null) Line(ms, Pal.WallYLight);
            if (g.challenge)
            {
 Nine("panel", 6, ly + 4, 172, 22);
                c.Text(F10, Lang.T("Bão: ") + g.dayS.del + "/" + Challenge.GOAL + Lang.T(" đơn · ") + Data.MMSS(Mathf.Max(0, g.challengeT)), 92, ly + 8, g.challengeT < 30 ? Pal.Red : Ink, 1);
            }
        }

        // giờ thật: tên đơn không lọt thẻ thì bớt dần cho tới khi lọt: tên ngắn, bỏ khúc tiền, rồi tên ngắn không kèm tiền
        string Ten(Order o, int w, string them = "")
        {
            if (!RealTime.On || F10.Width(o.Label + them) <= w) return o.Label + them;
            foreach (var s in new[] { o.Ngan + them, o.Label, o.Ngan }) if (F10.Width(s) <= w) return s;
            return o.Ngan;
        }

        void Cards(Game g, int x0)
        {
            const int cw = 150;
            int y = 6;
            var ord = g.orders;
            c.TextOutlined(F10, Lang.T("Đơn mới"), x0 + 2, y - 3, Pal.White, 0);
            y += 12;
            offerRects.Clear();
            string wait = g.challenge ? Lang.T("Đang chờ đơn…") : Maps.Cur.haunt ? Lang.T("Trên đồi không có sóng") : Maps.Cur.town ? Lang.T("Thị trấn không có đơn") : Maps.Cur.NoOrders ? Lang.T("Ở đây không có đơn") : Needs.Starving ? Lang.T("Đói lả: app khoá nhận đơn") : MailRun.On ? Lang.T("Đang phát thư") : (RealTime.On ? g.Hour >= RealTime.APP_CLOSE || g.Hour < Game.START_H : g.Hour >= 22) ? RealTime.On ? Lang.T("App nghỉ tới 6 giờ sáng") : Lang.T("App nghỉ, mai chạy tiếp") : Lang.T("Đang chờ đơn…");
            if (ord.offers.Count == 0) { c.TextOutlined(F10, wait, x0 + 2, y - 2, wait == Lang.T("Đang chờ đơn…") ? Pal.ConcreteLight : Pal.OrangeLight, 0); y += 14; }
            for (int i = 0; i < ord.offers.Count; i++)
            {
                var o = ord.offers[i];
                var cr = new RectInt(x0, y, cw, 30);
                offerRects.Add(cr);
                Nine("card", x0, y, cw, 30);
                if (cr.Contains(Inp.Mouse2)) { c.Fill(x0 + 2, y + 2, 2, 24, Pal.Teal); c.Fill(x0 + cw - 4, y + 2, 2, 24, Pal.Teal); }
                Nine("key-badge", x0 + 4, y + 7, 14, 14);
                c.Text(F10, (i + 1).ToString(), x0 + 11, y + 5, Pal.White, 1);
                string pay = Data.K(o.pay);
                int pw = F10.Width(pay);
                c.Text(F10, Fit(F10, Ten(o, cw - 30 - pw), cw - 30 - pw), x0 + 22, y, Ink);
                c.Text(F10, pay, x0 + cw - 5, y, Pal.TealDark, 2);
                string tag = o.vip ? "VIP x2" : o.fest ? Lang.T("đơn lễ +vé") : o.friend != null ? Lang.T("khách quen") : o.title != null ? Lang.T("đặc biệt") : o.trend != null ? "HOT" : o.it.urgent ? Lang.T("gấp") : o.rain > 1 ? (o.rain >= 2 ? Lang.T("bão x2") : Lang.T("mưa +30%")) : o.rush ? Lang.T("cao điểm") : o.it.spill >= .8f ? Lang.T("dễ đổ") : o.it.frag >= .6f ? Lang.T("dễ vỡ") : o.it.hot ? Lang.T("giữ nóng") : "";
                string sub = (o.d / 700f).ToString("0.0") + " km · " + ord.LimitOf(o) + "s";
                c.Text(F10, sub, x0 + 22, y + 13, Muted);
                if (tag != "") c.Text(F10, tag, x0 + cw - 5, y + 13, Pal.Orange, 2);
                // vạch hết hạn đơn
                c.Fill(x0 + 4, y + 27, Mathf.RoundToInt((cw - 8) * Mathf.Clamp01(o.ttl / 24f)), 1, Pal.ConcreteLight);
                y += 32;
            }
            y += 4;
            c.TextOutlined(F10, Lang.T("Đang giao"), x0 + 2, y - 3, Pal.White, 0);
            y += 12;
            if (ord.active.Count == 0) foreach (var ln in F10.Wrap(Maps.Cur.noel ? Lang.T("Săn quà giấu quanh phố, ghé ông già Noel") : Maps.Cur.camp ? HoTrang.Trai ? Lang.T("Chèo xuồng, câu cá, tối ngồi quanh lửa") : Lang.T("Ngồi quanh lửa, thả đèn, ngắm trăng") : Maps.Cur.haunt ? Lang.T("Dạo chơi, gặp chuyện lạ thì ghé") : Maps.Cur.town || RealTime.On && ord.offers.Count == 0 && (g.Hour >= RealTime.APP_CLOSE || g.Hour < Game.START_H) ? Lang.T("Đi dạo, ghé chơi thôi") : Lang.T("Click đơn mới để nhận"), cw - 2)) { c.TextOutlined(F10, ln, x0 + 2, y - 2, Pal.ConcreteLight, 0); y += 12; } // câu dài (nhất là bản tiếng Anh) thì xuống dòng
            foreach (var o in ord.active)
            {
                bool del = o.stage == Order.DELIVER;
                int h = del ? 36 : 30;
                Nine(del ? "order-deliver" : "order-pickup", x0, y, cw, h);
                c.Blit(cargo, o.it.icon * 16, 0, 16, 16, x0 + 7, y + 7);
                string tm = o.t < 0 ? Lang.T("Trễ ") + Data.MMSS(o.t) : Data.MMSS(o.t);
                int tw = F10.Width(tm);
                c.Text(F10, Fit(F10, Ten(o, cw - 34 - tw, " · " + Data.K(o.pay)), cw - 34 - tw), x0 + 27, y, Ink);
                c.Text(F10, tm, x0 + cw - 5, y, o.t < 10 ? Pal.Red : Ink, 2);
                string sub = o.at != null ? Lang.T("BỊ GIẬT! Lấy lại mau!") : del ? Lang.T("Giao ") + o.name + " · " + o.c.addr : o.stage == Order.COOK ? (o.shop.place != null ? Lang.T("Đang chuẩn bị hàng…") : Lang.T("Quán đang làm món…")) : Lang.T("Lấy ở ") + o.From;
                if (o.at == null && o.stage != Order.COOK && F10.Width(sub) > cw - 32) { sub = del ? o.name + " · " + o.c.addr : o.From; if (del && F10.Width(sub) > cw - 32) sub = o.c.addr; } // dài quá: bỏ chữ "Giao", rồi bỏ tên, giữ số nhà với tên đường
                c.Text(F10, Fit(F10, sub, cw - 32), x0 + 27, y + 13, Muted);
                if (del)
                {
                    Icon(3, x0 + 27, y + 26);
                    CardBar(x0 + 37, y + 26, cw - 43, o.cond / 100f, o.cond < 50 ? Pal.Red : o.cond < 80 ? Pal.Orange : Pal.Teal);
                }
                y += h + 2;
            }
            cardsRect = new RectInt(x0 - 4, 0, SW - x0 + 4, y + 12);
        }

        // bản đồ nhỏ (1 px = 1 ô), dùng chung cho app Bản đồ và thẻ thu gọn lúc chạy xe (PLAN_DIEN_THOAI.md)
        // mx, my: góc bản đồ; clip: khung được vẽ; sx, sw: khung màn hình điện thoại (để chữ tên chỗ không lòi ra ngoài)
        public void MiniMap(Game g, int mx, int my, RectInt clip, int sx, int sw)
        {
            // bản đồ nhỏ: 1 px = 1 ô
            var mini = g.world.mini;
            { // chỉ vẽ phần bản đồ nằm trong khung (thẻ thu gọn chỉ thấy quanh mình)
                int x0 = Mathf.Max(mx, clip.x), y0 = Mathf.Max(my, clip.y), x1 = Mathf.Min(mx + mini.w, clip.xMax), y1 = Mathf.Min(my + mini.h, clip.yMax);
                if (x1 > x0 && y1 > y0) c.Blit(mini, x0 - mx, y0 - my, x1 - x0, y1 - y0, x0, y0);
            }
            bool In(int px, int py) => px >= clip.x + 2 && py >= clip.y + 2 && px < clip.xMax - 2 && py < clip.yMax - 2;
            if (g.flood.level > .2f) // chỗ ngập trên bản đồ nhỏ
                foreach (var z in g.flood.zones)
                    if (In(mx + (int)(z.x / World.T), my + (int)(z.y / World.T))) c.Fill(mx + (int)(z.x / World.T), my + (int)(z.y / World.T), Mathf.Max(1, (int)(z.width / World.T)), Mathf.Max(1, (int)(z.height / World.T)), new Color32(0x4e, 0x93, 0xc2, 255));
            // sự cố không đánh dấu trên bản đồ: phải bất ngờ (PLAN_DOISONG.md mục 12)
            // chỗ ghé được: biểu tượng từng loại cửa hàng; toà nhà chờ cập nhật là chấm xám. Rê chuột vào thì hiện tên
            var spots = MapIcons.Layout(Food.stops, mini.w, mini.h);
            int hov = -1;
            for (int i = 0; i < spots.Length; i++)
            {
                int r = MapIcons.Small(Food.stops[i]) ? 3 : MapIcons.R;
                if (Food.stops[i].kind == "cat" && Life.N("cat:" + Food.stops[i].id) == 0) continue;
                if (In(mx + (int)spots[i].x, my + (int)spots[i].y) && new RectInt(mx + (int)spots[i].x - r, my + (int)spots[i].y - r, 2 * r + 1, 2 * r + 1).Contains(Inp.Mouse2) || (MapIcons.shotHover != null && Food.stops[i].place?.id == MapIcons.shotHover)) hov = i;
            }
            for (int i = 0; i < spots.Length; i++)
            {
                if (Food.stops[i].kind == "river") continue; // vẽ mũi tên riêng ở dưới
                if (Food.stops[i].kind == "m8" && Food.stops[i].id.StartsWith("gift")) continue; // quà giấu: phải tự chạy lòng vòng mà tìm
                if (Food.stops[i].kind == "cat" && Life.N("cat:" + Food.stops[i].id) == 0) continue; // mèo chưa quen: phải tự chạy lòng vòng mà gặp
                int qx = mx + (int)spots[i].x, qy = my + (int)spots[i].y;
                if (!In(qx, qy)) continue;
                if (MapIcons.Draw(c, Food.stops[i], qx, qy, i == hov)) continue;
                c.Fill(qx - 2, qy - 2, 5, 5, i == hov ? Pal.White : Pal.Outline); c.Fill(qx - 1, qy - 1, 3, 3, Pal.ConcreteLight);
            }
            // chấm đơn hàng / chỗ hot: trùng cửa hàng thì nằm ở góc biểu tượng để không che hình
            void Dot(Vector2 at, Color32 col)
            {
                int dx = mx + (int)(at.x / World.T), dy = my + (int)(at.y / World.T);
                for (int i = 0; i < spots.Length; i++)
                    if (Vector2.Distance(Food.stops[i].pos, at) < 2) { dx = mx + (int)spots[i].x + 4; dy = my + (int)spots[i].y - 4; break; }
                if (!In(dx, dy)) return;
                c.Fill(dx - 2, dy - 2, 5, 5, Pal.Outline); c.Fill(dx - 1, dy - 1, 3, 3, col);
            }
            foreach (var hp in Trends.hot) Dot(hp.lot.door, Pal.Orange);
            // công an đứng ngã tư (PLAN_HUONG_MOI.md "Giao thông" mục 3): đèn còi đỏ xanh, để chọn đường vòng nếu muốn
            foreach (var key in g.world.police.Keys)
            {
                int k = key % (World.NBX + 1), j = key / (World.NBX + 1);
                int px = mx + (k * World.BP + World.RW * World.T / 2) / World.T, py = my + (j * World.BP + World.RW * World.T / 2) / World.T;
                if (!In(px, py)) continue;
                c.Fill(px - 4, py - 3, 9, 6, Pal.Outline);
                bool blink = ((int)(g.clock * 3)) % 2 == 0;
                c.Fill(px - 3, py - 2, 3, 4, blink ? Pal.RedLight : Pal.Red);
                c.Fill(px + 1, py - 2, 3, 4, blink ? new Color32(0x4e, 0x93, 0xc2, 255) : new Color32(0x8f, 0xd3, 0xff, 255));
            }
            // lối sang map khác: mũi tên ở mép (vàng = đã mở, xám = chưa đủ cấp)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (g.challenge || !g.world.HasExit(sd)) continue;
                int to = sd < 0 ? Maps.Left : Maps.Right;
                Color32 ac = Maps.Open(to) ? Pal.WallYLight : Pal.ConcreteLight;
                int ey = my + (int)(g.world.ExitY0 / World.T) + World.RW / 2, ex = sd < 0 ? mx + 1 : mx + mini.w - 2;
                if (!In(ex, ey)) continue;
                for (int k = 0; k < 4; k++) c.Fill(ex - sd * k, ey - k, 1, 2 * k + 1, ac); // tam giác chĩa ra ngoài
            }
            if (g.world.riverPoint.x > 0) // lối xuống Bãi Sông Lau: tam giác chĩa xuống
            {
                int rx = mx + (int)(g.world.riverPoint.x / World.T), ry = my + mini.h - 2;
                if (In(rx, ry))
                for (int k = 0; k < 4; k++) c.Fill(rx - k, ry - k, 2 * k + 1, 1, Pal.Glass);
            }
            if (MailRun.On) Dot(MailRun.Target, Pal.WallYLight);
            foreach (var o in g.orders.active)
                Dot(o.Target, o.stage == Order.DELIVER ? Pal.TealLight : Pal.OrangeLight);
            if (g.P.onFoot) // xe đang dựng: ô xanh ngọc viền tối
            {
                int bxm = mx + (int)(g.P.bx / World.T), bym = my + (int)(g.P.by / World.T);
                if (In(bxm, bym)) c.Fill(bxm - 2, bym - 2, 5, 5, Pal.Outline); c.Fill(bxm - 1, bym - 1, 3, 3, Pal.TealLight);
            }
            if (((int)(Film.Now * 4)) % 2 == 0) // mình: ô trắng viền tối, nổi trên các biểu tượng
            {
                int ux = mx + Mathf.Clamp((int)(g.P.x / World.T), 3, mini.w - 4), uy = my + Mathf.Clamp((int)(g.P.y / World.T), 3, mini.h - 4); // trên cầu thì nằm ở mép
                c.Fill(ux - 3, uy - 3, 7, 7, Pal.Outline); c.Fill(ux - 2, uy - 2, 5, 5, Pal.White);
            }
            if (hov >= 0 && Food.stops[hov].name != null) // tên chỗ đang rê chuột
            {
                string nm = Food.stops[hov].name;
                int nw = F10.Width(nm) + 8, hx = Mathf.Clamp(mx + (int)spots[hov].x - nw / 2, sx + 1, sx + sw - nw - 1), hy = my + (int)spots[hov].y - 22;
                c.Fill(hx, hy, nw, 15, Pal.Outline);
                c.Text(F10, nm, hx + 4, hy, Pal.White);
            }

        }

        void Toasts()
        {
            int y = 6;
            foreach (var t in toasts)
            {
                var lines = F10.Wrap(t.msg, 268); // vừa khoảng giữa khung bên trái và cột đơn bên phải
                int w = 0;
                foreach (var l in lines) w = Mathf.Max(w, F10.Width(l));
                int h = lines.Count * 13 + 6, x = (SW - w) / 2 - 8;
                c.Fill(x, y, w + 16, h, Pal.A(Pal.Outline, 225));
                for (int i = 0; i < lines.Count; i++) c.Text(F10, lines[i], SW / 2, y + i * 13, Pal.White, 1);
                y += h + 3;
            }
        }

        void DrawModal(Modal m)
        {
            c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, 140));
            Img face = m.portrait != null && Art.Has(m.portrait) ? Art.Img(m.portrait) : null;
            const int FB = 90; // khung chân dung: 80 + viền thẻ (4/4/4/5) + lề
            int pw = face != null ? 400 : 340, inner = pw - 28;
            int indent = face != null ? FB + 10 : 0, textW = inner - indent;
            var title = F12.Wrap(m.title, inner);
            var body = new List<(string s, Color32 col)>();
            foreach (var (who, text) in m.lines)
            {
                if (who != "") body.Add((who + ":", Pal.TealDark));
                foreach (var l in F10.Wrap(text, textW)) body.Add((l, Ink));
                body.Add(("", Ink));
            }
            int bodyH = Mathf.Max(body.Count * 13, face != null ? FB + 6 : 0);
            int h = 12 + title.Count * 16 + 6 + bodyH + m.table.Count * 14 + 6 + m.buttons.Count * 22 + 8;
            int x = (SW - pw) / 2, y = Mathf.Max(4, (SH - h) / 2);
            Nine("panel", x, y, pw, h);
            int cy = y + 9;
            foreach (var l in title) { c.Text(F12, l, x + 14, cy - 2, Ink); cy += 16; }
            cy += 6;
            int by = cy;
            if (face != null)
            {
                Nine("card", x + 14, by, FB, FB);
                c.Blit(face, x + 14 + (FB - face.w) / 2, by + FB - 5 - face.h);
            }
            foreach (var (s, col) in body) { c.Text(F10, s, x + 14 + indent, cy - 3, col); cy += 13; }
            cy = by + bodyH;
            foreach (var (label, value) in m.table)
            {
                c.Text(F10, label, x + 14, cy - 3, Ink);
                c.Text(F10, value, x + pw - 14, cy - 3, Ink, 2);
                c.Fill(x + 14, cy + 11, inner, 1, Pal.MetalLight);
                cy += 14;
            }
            cy += 6;
            var mp = Inp.Mouse2;
            for (int i = 0; i < m.buttons.Count; i++)
            {
                var br = new RectInt(x + 14, cy, inner, 20);
                btnRects.Add(br);
                Nine(i == 0 ? "button" : "button-alt", x + 14, cy, inner, 20);
                if (br.Contains(mp) && mp != lastMp) m.sel = i; // rê chuột cũng đổi nút đang chọn
                if (i == m.sel) { c.Fill(x + 16, cy + 17, inner - 4, 1, Pal.WallY); c.Fill(x + 16, cy + 2, 2, 14, Pal.WallY); }
                // nút chính nền teal -> chữ trắng; nút phụ nền trắng -> chữ mực (trước đây trắng trên trắng)
                c.Text(F10, Fit(F10, m.buttons[i], inner - 12), x + 20, cy + 2, i == 0 ? Pal.White : Ink);
                cy += 22;
            }
            lastMp = mp;
        }
    }
}
