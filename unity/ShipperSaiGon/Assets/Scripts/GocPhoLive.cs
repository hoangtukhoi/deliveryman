// Góc Phố Live (bản 2.1): một phiên live thật, coi trên điện thoại cầm ngang nên phủ hết màn hình. Chữ của anh Chín Chắn nằm ở ChinChan.cs.
//   st 0 đang live, 1 vừa xong, 2 trang cá nhân lúc ảnh nghỉ (mỗi câu đã nghe là một clip), 3 coi lại một clip.
//   Trong khung video thì phố, bàn, đồ ăn với người đều phóng 3 lần, cùng một cỡ điểm. Ảnh nói trong khung thoại trắng cạnh mặt; chữ chạy như người ta nói, tới dấu chấm dấu phẩy thì nghỉ một nhịp (Roll).
//   Toạ độ trong file này tính từ góc trên trái màn hình máy (630x352). Vẽ bằng code: khung máy, nút tròn, con mắt, dấu X, trái tim, ảnh đại diện chữ cái.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class LiveScreen : IMinigame, IPadBook
    {
        const float CPS = 34; const int LINES = 6, PW = 640, PH = 360, VX = 5, VY = 4, VW = 630, VH = 352, MID = VW / 2;
        const int Z = 3, CX = 336, DESK = 252, SAYX = 396, SAYW = 206, SAYN = 7, CMW = 168, CMB = 317, CTOP = 130, HX = 601, HY = 312, SHW = 286, SHY = 222; // cỡ phóng, giữa người, mép bàn, khung thoại (mép trái, bề ngang chữ, nhiều nhất mấy dòng), bình luận (ngang, đáy, đỉnh), chỗ tim bay ra, bảng chọn câu hỏi
        public const int COLS = 7, PER = COLS * 5; // clip mỗi hàng, mỗi trang
        static Color32 C(int hex, byte a = 255) => new Color32((byte)(hex >> 16), (byte)(hex >> 8 & 255), (byte)(hex & 255), a);
        static readonly Color32 Screen = C(0x16181e), Card = C(0x2a2e38), Txt = C(0xf4f5f8), Sub = C(0xaab0bf), Blue = C(0x9fd9ff), Orange = C(0xffc98a), Gold = C(0xffe27a), Line = C(0x474d5c), Red = C(0xf0435f), Ink = C(0x0c0d12);
        static readonly Color32[] HeartCol = { C(0xff6f91), C(0xff5a4a), C(0xffa24a), C(0xff8fd0) }, FaceCol = { C(0x3f8fb5), C(0x8a6bc9), C(0xc9764a), C(0x4f9a6b), C(0xb5527c), C(0x6c7a94) };
        class Cmt { public string who; public List<string> l; public bool me, join; public float a; }
        class Fly { public float x, y, t, v; public int col, k; }
        readonly Game g; readonly int slot; bool night, bakedNight; int frames, st, mat, step, viewers, hearts, page, asked, fresh, bye = -1, clip = -1, sel = -1; float T, ty, hold = -1, gap, cmT = 1.2f, joinT = 3, teaT = -1, likes, slide, shut; bool tea, full, thanks, dark, hush;
        string said = ""; List<string> capL = new List<string>(); RectInt sayR; (string who, string text)[] react; Img back; List<int> pick;
        readonly List<Cmt> chat = new List<Cmt>(); readonly List<string> told = new List<string>(); readonly List<int> usedChat = new List<int>(), usedAsk = new List<int>(); readonly Queue<(string text, int mat)> soon = new Queue<(string, int)>(); readonly List<Fly> fly = new List<Fly>();
        static readonly Dictionary<string, Img> discs = new Dictionary<string, Img>(), bigs = new Dictionary<string, Img>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { discs.Clear(); bigs.Clear(); }

        LiveScreen(Game g)
        {
            this.g = g; slot = ChinChan.Slot(g); night = g.Hour >= 18 || g.Hour < 6; st = ChinChan.LiveNow(g) ? 0 : 2; int n = Life.N("lv_n"); likes = 41 + n * 63 + Random.Range(0, 24); if (st != 0) return;
            viewers = Random.Range(9, 24) + Mathf.Min(12, n); bool again = Life.N("lv_in", -1) == slot; Life.Set("lv_in", slot); Life.Set("lv_hi", 1);
            Talk(again ? ChinChan.Again : ChinChan.Hi.V[n == 0 ? 0 : 1 + (n - 1) % (ChinChan.Hi.V.Length - 1)], ChinChan.TALK);
        }
        public static void Open(Game g) { g.ui.phoneOpen = false; g.ui.minigame = new LiveScreen(g); }
        static bool Followed => Life.N("lv_fl") > 0;
        static int Fans => 11 + Life.N("lv_n") * 2 + (Followed ? 1 : 0);
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        void Back() { if (pick != null) { pick = null; Sfx.Play("click"); } else if (st == 3) { st = 2; T = 0; chat.Clear(); fly.Clear(); Sfx.Play("click"); } else Close(); }

        // ---------- diễn biến ----------
        void Talk(string s, int m, (string, string)[] cm = null) { said = s; mat = m; react = cm; ty = 0; hold = -1; gap = 0; hush = false; capL = Art.F13.Wrap(s, SAYW); }
        bool Typing => ty < said.Length;
        /// <summary>chữ chạy theo nhịp nói: hết câu thì nghỉ, dấu phẩy nghỉ ngắn, ba chấm nghỉ lâu hơn cho kịp cười. Trả về true khi cả câu đã hiện xong</summary>
        bool Roll(float dt)
        {
            if (!Typing) return true; if (gap > 0) { gap -= dt; return false; } int a = (int)ty; ty += dt * CPS;
            for (int i = a; i < (int)ty && i < said.Length - 1; i++) { char c = said[i]; if (said[i + 1] != ' ' || c != '.' && c != '?' && c != '!' && c != ',' && c != ':') continue; ty = i + 1; gap = c == ',' || c == ':' ? .13f : c == '.' && i > 0 && said[i - 1] == '.' ? .6f : .38f; break; } return false;
        }
        void Next()
        {
            if (soon.Count > 0) { var q = soon.Dequeue(); Talk(q.text, q.mat); return; }
            var c = step < LINES ? ChinChan.Next(g, ChinChan.LIVE, told) : null;
            if (c != null) { step++; if (Life.N("ch:" + c.key) == 0) fresh++; ChinChan.Hear(g, c); told.Add(c.key); Talk(c.text, c.mat, c.cm); if (hush = c.key == "muoichin") viewers = 19; return; }
            if (bye < 0) { bye = Life.N("lv_n") % 3; Talk(ChinChan.Bye.V[bye], bye == 2 ? ChinChan.GRIN : ChinChan.CALM); return; }
            End();
        }
        void End() { st = 1; dark = bye == 1; shut = T; T = 0; pick = null; Life.Set("lv_s", slot); Life.Add("lv_n"); Life.Soul(g, 1); Needs.Buff("vui"); Sfx.Play(dark ? "click" : "pick", .6f); }
        void Skip() { if (Typing) { ty = said.Length; gap = 0; } else if (st == 0) hold = 0; }
        void Push(string who, string text, bool me = false, bool join = false)
        {
            var m = new Cmt { who = who, me = me, join = join, l = join ? new List<string> { text } : g.ui.F10.Wrap(who + "  " + text, CMW) }; if (join && chat.Count > 0 && chat[chat.Count - 1].join) chat.RemoveAt(chat.Count - 1); else slide += High(m) + 2; chat.Add(m); if (chat.Count > 14) chat.RemoveAt(0);
        }
        void Run(float dt)
        {
            likes += dt * viewers * .07f;
            if (Roll(dt)) { if (hold < 0) hold = bye == 1 && soon.Count == 0 ? .5f : 1.5f + said.Length * .024f; hold -= dt; if (react != null && hold < 1.6f + said.Length * .012f) { foreach (var r in react) Push(r.who, r.text); react = null; hush = false; Sfx.Play("select", .2f); } if (hold <= 0) Next(); if (st != 0) return; }
            if (hush) return; // đang than không ai nói gì thì cả phòng im thiệt, đợi có người đáp
            if ((joinT -= dt) <= 0) { joinT = Random.Range(5f, 9f); viewers = Mathf.Clamp(viewers + 1, 7, 48); Push(null, string.Format(Lang.T("{0} vừa vào xem"), ChinChan.Someone), join: true); }
            if ((cmT -= dt) <= 0)
            {
                cmT = Random.Range(1.5f, 3.4f); var all = ChinChan.Chat.V; if (usedChat.Count > all.Length - 6) usedChat.RemoveRange(0, 8); int i; do i = Random.Range(0, all.Length); while (usedChat.Contains(i)); usedChat.Add(i); Push(all[i].who ?? ChinChan.Someone, all[i].text);
                viewers = Mathf.Clamp(viewers + Random.Range(-1, 2), 7, 48); if (Random.value < .6f) { Puff(HX, HY, 2); likes++; }
            }
        }

        // ---------- mấy nút ----------
        void Puff(int x, int y, int k) => fly.Add(new Fly { x = Mathf.Clamp(x + Random.Range(-6, 7), 14, VW - 16), y = y, k = k, col = Random.Range(0, HeartCol.Length), v = Random.Range(.85f, 1.2f) });
        void Heart(int x = HX, int y = HY)
        {
            hearts++; likes++; Sfx.Play("click", .3f, 1.5f); Puff(x, y, x == HX ? 2 : 3); if (x != HX) Puff(HX, HY, 2);
            if (st == 0 && hearts == 12 && !thanks) { thanks = true; soon.Enqueue((ChinChan.Tim, ChinChan.GRIN)); }
        }
        void AskList()
        {
            if (st != 0) return; if (pick != null) { pick = null; return; } if (asked >= 3) { g.ui.Toast(Lang.T("Để người khác hỏi với, lát nữa hỏi tiếp")); return; }
            var l = new List<int>(); for (int i = 0; i < ChinChan.Asks.V.Length; i++) { var a = ChinChan.Asks.V[i]; if (!usedAsk.Contains(i) && (a.can == null || a.can(g))) l.Add(i); }
            var rnd = new Dictionary<int, float>(); foreach (int i in l) rnd[i] = Life.N("lva:" + i) * 10 + Random.value * 9; l.Sort((a, b) => rnd[a].CompareTo(rnd[b])); pick = l.GetRange(0, Mathf.Min(3, l.Count)); Sfx.Play("select", .5f);
        }
        void Ask(int k) { if (pick == null || k >= pick.Count) return; int i = pick[k]; pick = null; asked++; usedAsk.Add(i); Life.Add("lva:" + i); var a = ChinChan.Asks.V[i]; Push(Lang.T("Bạn"), a.ask, true); Sfx.Play("pick", .6f); soon.Enqueue((a.say, a.mat)); }
        void Tea()
        {
            if (st != 0) return; if (tea) { if (!full) { full = true; soon.Enqueue((ChinChan.Enough, ChinChan.PEEK)); } else g.ui.Toast(Lang.T("Ảnh uống không nổi nữa đâu")); return; }
            if (!Life.Spend(g, ChinChan.TEA)) return; tea = true; teaT = 0; Life.Add("lv_tra"); Sfx.Play("coin", .6f); Push(Lang.T("Bạn"), Lang.T("tặng một ly trà đá"), true); soon.Enqueue((ChinChan.Tea3.V[(Life.N("lv_tra") - 1) % 3], ChinChan.GRIN));
        }
        void Follow() { if (Followed) return; Life.Set("lv_fl", 1); Sfx.Play("pick", .7f); if (st == 0) { Push(null, Lang.T("Bạn vừa theo dõi anh Chín"), join: true); soon.Enqueue((ChinChan.Thanks, ChinChan.GRIN)); } }
        void Clip(int i) { var l = ChinChan.All; if (i < 0 || i >= l.Length || Life.N("ch:" + l[i].key) == 0) { Sfx.Play("lose", .3f); return; } clip = sel = i; page = i / PER; st = 3; T = 0; chat.Clear(); fly.Clear(); slide = 0; var c = l[i]; night = Late(c.key); Talk(c.text, c.mat, c.cm); Sfx.Play("select", .5f); }
        static bool Late(string key) => key == "khuya" || key == "kinh" || key == "hu"; // mấy câu chỉ nói buổi tối thì clip cũng là buổi tối
        void Step(int d) { var l = ChinChan.All; for (int k = 1; k <= l.Length; k++) { int i = ((clip + d * k) % l.Length + l.Length) % l.Length; if (Life.N("ch:" + l[i].key) > 0) { Clip(i); return; } } }
        public void Key(int n)
        {
            if (frames < 3) return; if (st == 1) { if (n < 0 && T > .6f) Close(); return; }
            if (st == 2) { if (n >= 0 && n < PER) Clip(page * PER + n); else if (n < 0) { if (sel >= 0) Clip(sel); else Close(); } return; }
            if (st == 3) { if (n == 0) Heart(); else if (n < 0) { if (Typing) Skip(); else Step(1); } return; }
            if (pick != null) { if (n >= 0) Ask(n); return; }
            if (n == 0) Heart(); else if (n == 1) AskList(); else if (n == 2) Tea(); else if (n == 3) Follow(); else if (n < 0) Skip();
        }

        // ---------- cọ vẽ: tự cắt theo mép màn hình ----------
        static int Cut(int j, int h, int r) { int k = Mathf.Min(j, h - 1 - j); if (k >= r) return 0; float d = r - k - .5f; return Mathf.RoundToInt(r - Mathf.Sqrt(r * r - d * d)); }
        void F(int x, int y, int w, int h, Color32 col) { int x1 = Mathf.Min(VW, x + w), y1 = Mathf.Min(VH, y + h); x = Mathf.Max(0, x); y = Mathf.Max(0, y); if (x1 > x && y1 > y) g.ui.c.Fill(VX + x, VY + y, x1 - x, y1 - y, col); }
        void Pill(int x, int y, int w, int h, int r, Color32 col) { r = Mathf.Min(r, Mathf.Min(w, h) / 2); for (int j = 0; j < h; j++) { int a = Cut(j, h, r); F(x + a, y + j, w - 2 * a, 1, col); } }
        void Str(PFont f, string s, int x, int y, Color32 col, int al = 0) => g.ui.c.Text(f, s, VX + x, VY + y, col, al);
        static Color32 A(Color32 c, float k) => new Color32(c.r, c.g, c.b, (byte)(c.a * Mathf.Clamp01(k)));
        static Color32 Mul(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
        void Head(int x, int y, Color32 col) { F(x + 2, y, 4, 4, col); F(x + 1, y + 1, 6, 2, col); F(x + 1, y + 5, 6, 1, col); F(x, y + 6, 8, 2, col); }
        void Cross(int x, int y, int s, Color32 col) { for (int i = 0; i < s; i++) { F(x + i, y + i, 2, 1, col); F(x + s - 1 - i, y + i, 2, 1, col); } }
        void Tri(int x, int y, int s, bool right, Color32 col) { for (int i = 0; i < s; i++) F(right ? x + i : x + s - 1 - i, y + i, 2, s * 2 - 1 - 2 * i, col); }
        /// <summary>mặt người trong vòng tròn, thu nhỏ từ chân dung 80x80 bằng cách lấy trung bình</summary>
        static Img Disc(string face, int d, int sx, int sy, int s)
        {
            string k = face + "|" + d; if (discs.TryGetValue(k, out var im)) return im; var p = Art.Img("people/portraits/portrait-" + face); im = new Img(d, d);
            for (int y = 0; y < d; y++) { int a = Cut(y, d, d / 2); for (int x = a; x < d - a; x++) { int x0 = sx + x * s / d, x1 = Mathf.Max(x0 + 1, sx + (x + 1) * s / d), y0 = sy + y * s / d, y1 = Mathf.Max(y0 + 1, sy + (y + 1) * s / d), r = 0, gr = 0, b = 0, n = 0; for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { var q = i >= 0 && j >= 0 && i < p.w && j < p.h ? p.px[j * p.w + i] : default; if (q.a == 0) q = new Color32(190, 218, 232, 255); r += q.r; gr += q.g; b += q.b; n++; } im.px[y * d + x] = new Color32((byte)(r / n), (byte)(gr / n), (byte)(b / n), 255); } }
            return discs[k] = im;
        }
        void Ava(string who, bool me, int x, int y, int d)
        {
            string face = me ? "shipper" : Array.Find(Guests.All, t => t.name == who)?.face; if (face != null) { g.ui.c.Blit(Disc(face, d, 19, 10, 42), VX + x, VY + y); return; }
            int h = 0; foreach (char ch in who) h = h * 31 + ch; Pill(x, y, d, d, d / 2, FaceCol[(h & 0x7fffffff) % FaceCol.Length]); Str(g.ui.F10, who.Substring(0, 1).ToUpperInvariant(), x + d / 2, y + d / 2 - 8, Txt, 1);
        }

        // ---------- hình ----------
        static Img Big(string id) { if (bigs.TryGetValue(id, out var b)) return b; var p = Art.Img(id); b = new Img(p.w * Z, p.h * Z); for (int y = 0; y < b.h; y++) for (int x = 0; x < b.w; x++) b.px[y * b.w + x] = p.px[y / Z * p.w + x / Z]; return bigs[id] = b; }
        // phố sau lưng, mặt bàn, bóng tối trên dưới cho dễ đọc chữ: không đổi trong suốt buổi nên vẽ sẵn một lần
        void Bake()
        {
            if (back != null && bakedNight == night) return; bakedNight = night; const int floor = DESK + 6; back = new Img(VW, VH);
            void P(int x, int y, int w, int h, Color32 col) { int a = col.a, ia = 255 - a; for (int j = Mathf.Max(0, y); j < Mathf.Min(VH, y + h); j++) for (int i = Mathf.Max(0, x); i < Mathf.Min(VW, x + w); i++) { var d = back.px[j * VW + i]; back.px[j * VW + i] = a == 255 ? col : new Color32((byte)((col.r * a + d.r * ia) / 255), (byte)((col.g * a + d.g * ia) / 255), (byte)((col.b * a + d.b * ia) / 255), 255); } }
            void B(string id, int x) { var im = Art.Img("buildings/" + id); for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; if (p.a > 0) P(x + i * Z, floor - (im.h - j) * Z, Z, Z, p); } }
            P(0, 0, VW, VH, night ? C(0x2a2f57) : C(0xa7d8ea)); P(0, floor - 12, VW, VH, night ? C(0x4a4d66) : C(0xc4bcae)); B("shop-grocery", -67); B("shop-eatery", 145); B("shop-herbal", 397);
            if (night) { P(0, 0, VW, floor, new Color32(22, 24, 62, 118)); foreach (var r in new[] { new RectInt(0, 150, 112, 96), new RectInt(166, 140, 218, 106), new RectInt(424, 140, 182, 106) }) P(r.x, r.y, r.width, r.height, new Color32(255, 205, 120, 42)); }
            // khăn gốc của LimeZu cao 22 điểm (hàng 0-15 là mặt bàn): lặp lại mấy hàng ca rô ở giữa cho mặt bàn kéo tới hết khung
            var cloth = Art.Img("props/live-khan"); for (int y = DESK; y < VH; y++) for (int x = 0; x < VW; x++) { int cy = (y - DESK) / Z; cy = cy < 15 ? cy : 7 + (cy - 15) % 4; var p = cloth.Get(x / Z % cloth.w, cy); if (p.a > 0) back.px[y * VW + x] = Mul(p, night ? .8f : .97f); }
            for (int y = 0; y < 54; y++) P(0, y, VW, 1, A(Ink, .36f * (1 - y / 54f))); for (int y = DESK + 30; y < VH; y++) P(0, y, VW, 1, A(Ink, .32f * (y - DESK - 30) / (VH - DESK - 30f)));
        }
        void Video(Ui u, float dt)
        {
            var c = u.c; Bake(); c.Blit(back, VX, VY); int face = Typing && gap <= 0 ? ((int)(T * 7) % 2 == 0 ? ChinChan.TALK : mat == ChinChan.TALK ? ChinChan.CALM : mat) : mat == ChinChan.TALK ? ChinChan.CALM : mat, bob = Typing && gap <= 0 && (int)(T * 3.5f) % 2 == 0 ? 1 : 0;
            var big = Big("people/portraits/portrait-" + ChinChan.Face(face)); int top = DESK + 6 - big.h + bob; c.Blit(big, 0, 0, big.w, DESK - top, VX + CX - big.w / 2, VY + top); // mặt bàn che nửa dưới
            // y: đáy thật của cái đĩa; gap: số hàng trống dưới đáy icon
            void Dish(string id, int x, int y, int gap, int w, int up = 0) { if (!Icons.Has(id)) return; Pill(x - w / 2, y - 15 - up, w, 19, 9, A(Ink, .22f)); TopView.Blit(c, Icons.Of(id), VX + x, VY + y + gap * Z, Z); }
            Dish("d-rau-muong-luoc", 226, 306, 5, 66, 7); Dish("d-com-trang", 452, 303, 3, 42); Dish("d-ga-luoc", CX, 317, 5, 66);
            if (teaT >= 0) { teaT += dt; float k = Mathf.Clamp01((teaT - .5f) / .6f); if (k > 0) { k = 1 - (1 - k) * (1 - k); TopView.Blit(c, Art.Img("props/live-trada"), VX + Mathf.RoundToInt(Mathf.Lerp(560, 394, k)), VY + Mathf.RoundToInt(Mathf.Lerp(338, 320, k) - Mathf.Sin(k * Mathf.PI) * 34), Z); } }
        }
        /// <summary>khung thoại trắng viền đen như bong bóng của bà con ngoài phố, đuôi chỉ vô miệng. Khung lớn sẵn theo cả câu, chữ chạy ra bên trong</summary>
        void Captions(Ui u)
        {
            const int my = 152; int n = capL.Count, w = 0, left = (int)ty; foreach (var s in capL) w = Mathf.Max(w, Art.F13.Width(s)); w += 22; int h = n * 16 + 13, y = Mathf.Clamp(my - h * 3 / 5, 42, 212 - h), x = SAYX; sayR = new RectInt(x - 10, y - 2, w + 12, h + 4); var ink = Pal.Outline; var fill = Pal.White;
            Pill(x + 1, y + 3, w, h, 7, A(Ink, .28f)); Pill(x, y, w, h, 7, ink); Pill(x + 2, y + 2, w - 4, h - 4, 5, fill);
            for (int i = 0; i < 11; i++) { int t = Mathf.Min(i + 1, 11), a = my - t / 2, b = my + 1 + t / 2; F(x - 9 + i, a - 1, 1, b - a + 3, ink); F(x - 7 + i, a, 1, b - a + 1, fill); } // đuôi: tam giác nhọn về phía miệng
            for (int i = 0, ly = y + 6; i < n && left > 0; i++, ly += 16) { var s = capL[i]; Str(Art.F13, s.Length <= left ? s : s.Substring(0, left), x + 11, ly - 1, ink); left -= s.Length + 1; }
        }
        static int High(Cmt m) => m.l.Count * 13 + 3;
        void Chat(Ui u, float dt)
        {
            // câu cũ trôi dần lên rồi mờ đi, không đứng lưng chừng
            slide *= Mathf.Exp(-11 * dt); if (slide < .4f) slide = 0; int y = CMB + Mathf.RoundToInt(slide), rest = CMB;
            for (int i = chat.Count - 1; i >= 0; i--)
            {
                var m = chat[i]; int h = High(m); y -= h + 2; rest -= h + 2; m.a = Mathf.MoveTowards(m.a, rest >= CTOP ? Mathf.Lerp(.4f, 1, (rest - CTOP) / 70f) : 0, dt * 5); if (rest < CTOP - 60) break; float k = Mathf.Min(m.a, Mathf.Clamp01((CMB + 3 - y - h) / 6f)); if (k <= .05f) continue; int w = 0; foreach (var s in m.l) w = Mathf.Max(w, u.F10.Width(s));
                if (m.join) { Pill(6, y, w + 12, h, 7, A(Ink, .4f * k)); Str(u.F10, m.l[0], 12, y - 1, A(Sub, k)); continue; }
                if (k > .5f) Ava(m.who, m.me, 5, y, 16); Pill(24, y, w + 12, h, 7, A(m.me ? C(0x5a3a12) : Ink, .7f * k)); for (int j = 0; j < m.l.Count; j++) Str(u.F10, m.l[j], 30, y - 1 + j * 13, A(Txt, k)); Str(u.F10, m.who, 30, y - 1, A(m.me ? Gold : Known(m.who) ? Orange : Blue, k));
            }
        }
        static bool Known(string who) => Array.Exists(Guests.All, t => t.name == who);
        void Hearts(float dt)
        {
            for (int i = fly.Count - 1; i >= 0; i--) { var f = fly[i]; f.t += dt; if (f.t > 2.2f) { fly.RemoveAt(i); continue; } int k = f.t < .12f ? 1 : f.k; byte a = (byte)(255 * Mathf.Clamp01((2.2f - f.t) * 1.5f)); int x = Mathf.Clamp(Mathf.RoundToInt(f.x + Mathf.Sin(f.t * 4 + f.x) * 6 * Mathf.Min(1, f.t * 2)) - 3 * k, 2, VW - 7 * k - 2), y = Mathf.RoundToInt(f.y - f.t * 66 * f.v) - 3 * k; if (y > 34) PhoneUI.DrawHeart(g.ui.c, VX + x, VY + y, Pal.A(HeartCol[f.col], a), k); }
        }
        static string Num(float v) { int n = (int)v; return n < 1000 ? n + "" : (n / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "k"; }
        /// <summary>dấu X góc trên phải, chừa vùng bấm rộng cho ngón tay</summary>
        bool Shut(Vector2Int ms) { bool hv = new RectInt(VW - 40, 0, 40, 38).Contains(ms); Pill(VW - 33, 5, 26, 26, 13, A(hv ? Line : Ink, hv ? .9f : .55f)); Cross(VW - 25, 13, 10, hv ? Gold : Txt); return hv; }
        bool Dot(int x, int y, int d, Vector2Int ms) { bool hv = new RectInt(x - 2, y - 2, d + 4, d + 4).Contains(ms); Pill(x, y, d, d, d / 2, A(hv ? Line : Ink, hv ? .9f : .58f)); return hv; }

        /// <summary>hàng trên: ảnh đại diện, tên, số tim, nút theo dõi, LIVE, số người, dấu X. Trả về true nếu cú bấm đã có chỗ nhận</summary>
        bool Bar(Ui u, Vector2Int ms, bool click)
        {
            string nm = Lang.T("Chín Chắn"), lk = Num(likes), fs = Lang.T("Theo dõi"); int w = Mathf.Max(u.F10.Width(nm), 10 + u.F10.Width(lk)), fw = Followed ? 0 : u.F10.Width(fs) + 14, pw = 27 + w + (fw > 0 ? fw + 11 : 11); Pill(6, 5, pw, 26, 13, A(Ink, .62f)); g.ui.c.Blit(Disc("chin", 22, 17, 2, 46), VX + 8, VY + 7);
            Str(u.F10, nm, 33, 3, Txt); PhoneUI.DrawHeart(g.ui.c, VX + 33, VY + 20, HeartCol[0], 1); Str(u.F10, lk, 43, 15, Sub); var f = new RectInt(6 + pw - fw - 5, 9, fw, 18); if (fw > 0) { Pill(f.x, f.y, f.width, f.height, 9, f.Contains(ms) ? Mul(Red, 1.06f) : Red); Str(u.F10, fs, f.x + fw / 2, f.y + 1, Txt, 1); }
            bool x = Shut(ms); int at = 12 + pw; Pill(at, 11, 30, 14, 4, (int)(T * 1.4f) % 2 == 0 ? Red : Mul(Red, .84f)); Str(u.F10, "LIVE", at + 15, 10, Txt, 1); at += 33; string v = viewers + ""; int vw = u.F10.Width(v) + 23; Pill(at, 11, vw, 14, 7, A(Ink, .62f)); Head(at + 6, 14, Txt); Str(u.F10, v, at + 18, 10, Txt); at += vw + 3;
            string bk = string.Format(Lang.T("{0}/{1} câu"), ChinChan.HeardN, ChinChan.Total); Pill(at, 11, u.F10.Width(bk) + 14, 14, 7, A(Ink, .62f)); Str(u.F10, bk, at + 7, 10, Gold);
            if (!click) return false; if (x) { Close(); return true; } if (fw > 0 && f.Contains(ms)) { Follow(); return true; } return new RectInt(4, 4, pw + 4, 32).Contains(ms);
        }
        // nút tim: chung cho lúc live với lúc coi lại clip
        static readonly RectInt HeartR = new RectInt(582, 308, 48, 44), TeaR = new RectInt(536, 308, 46, 44), AskR = new RectInt(6, 321, 128, 25);
        void HeartBtn(Ui u, Vector2Int ms) { Dot(586, 317, 30, ms); int beat = (int)(T * 2) % 4 == 0 ? 1 : 0; PhoneUI.DrawHeart(u.c, VX + 594, VY + 326 - beat, HeartCol[0], 2); }
        void Live(Ui u, float dt, Vector2Int ms, bool click)
        {
            Video(u, dt); Chat(u, dt); Hearts(dt); Captions(u); Gift(u);
            // ô bình luận, nút tặng trà, nút tim
            bool hv = AskR.Contains(ms); Pill(AskR.x, AskR.y, AskR.width, AskR.height, 12, A(hv ? Line : Ink, hv ? .9f : .66f)); Str(u.F10, asked >= 3 ? Lang.T("Hỏi đủ rồi") : Lang.T("Bình luận..."), AskR.x + 13, AskR.y + 4, asked >= 3 ? Line : Sub);
            Dot(544, 317, 30, ms); var im = Art.Img("props/live-trada"); u.c.Blit(im, VX + 559 - im.w / 2, VY + 341 - im.h); u.c.TextOutlined(u.F10, tea ? "" : "3k", VX + 567, VY + 333, Gold, 1); HeartBtn(u, ms);
            if (pick != null) { Sheet(u, ms, click); return; }
            if (Bar(u, ms, click) || !click) return; if (hv) AskList(); else if (TeaR.Contains(ms)) Tea(); else if (HeartR.Contains(ms)) Heart(); else if (sayR.Contains(ms)) Skip(); else if (ms.x >= 0 && ms.x < VW && ms.y >= 0 && ms.y < VH) Heart(ms.x, ms.y);
        }
        static RectInt Row(int i) => new RectInt(8, SHY + 25 + i * 34, SHW - 16, 30);
        void Sheet(Ui u, Vector2Int ms, bool click)
        {
            F(0, 0, VW, VH, A(Ink, .3f)); Pill(-14, SHY, SHW + 14, VH - SHY + 14, 12, C(0x1e2129)); Str(u.F10, Lang.T("Hỏi anh Chín câu gì?"), 14, SHY + 5, Sub);
            for (int i = 0; i < pick.Count; i++) { var r = Row(i); bool hv = r.Contains(ms); Pill(r.x, r.y, r.width, r.height, 8, hv ? Line : Card); var l = u.F10.Wrap(ChinChan.Asks.V[pick[i]].ask, r.width - 18); for (int k = 0; k < l.Count && k < 2; k++) Str(u.F10, l[k], r.x + 9, r.y + (l.Count > 1 ? 1 : 7) + k * 12, Txt); if (click && hv) { Ask(i); return; } }
            if (click) { pick = null; Sfx.Play("click"); }
        }
        /// <summary>băng tặng quà chạy ra từ mép trái</summary>
        void Gift(Ui u)
        {
            if (teaT < 0 || teaT > 3.4f) return; string a = Lang.T("Bạn"), b = Lang.T("tặng trà đá"); int tw = Mathf.Max(u.F10.Width(a), u.F10.Width(b)), full = 30 + tw + 52; float k = Mathf.Min(Mathf.Clamp01(teaT / .3f), Mathf.Clamp01((3.4f - teaT) / .25f)); k = 1 - (1 - k) * (1 - k); int w = Mathf.RoundToInt(Mathf.Lerp(26, full, k)), y = 92;
            Pill(6, y, w, 26, 13, A(C(0x7a2c4a), .88f)); u.c.Blit(Disc("shipper", 22, 19, 10, 42), VX + 8, VY + y + 2); if (k < .97f) return; Str(u.F10, a, 34, y - 2, Gold); Str(u.F10, b, 34, y + 10, Txt); u.c.Blit(Art.Img("props/live-trada"), VX + 40 + tw, VY + y - 5); u.c.TextOutlined(u.F12, "x1", VX + 62 + tw, VY + y + 4, Gold, 0);
        }
        bool Button(Ui u, RectInt r, string s, Vector2Int ms, Color32 col, Color32 txt) { bool hv = r.Contains(ms); Pill(r.x, r.y, r.width, r.height, r.height / 2, hv ? Mul(col, .85f) : col); Str(u.F10, s, r.x + r.width / 2, r.y + r.height / 2 - 8, txt, 1); return hv; }
        void Ended(Ui u, Vector2Int ms, bool click)
        {
            if (dark && T < 1.8f) { F(0, 0, VW, VH, C(0x050608)); if (T > .5f) Str(u.F10, Lang.T("(điện thoại ảnh hết pin)"), MID, 166, Sub, 1); return; }
            if (dark) F(0, 0, VW, VH, C(0x101218)); else { Bake(); u.c.Blit(back, VX, VY); F(0, 0, VW, VH, A(C(0x101218), .82f)); }
            u.c.Blit(Disc("chin", 56, 12, 0, 56), VX + MID - 28, VY + 44); Str(u.F12, Lang.T("Chín Chắn"), MID, 104, Txt, 1); Str(Art.F13, Lang.T("Live đã kết thúc"), MID, 122, Txt, 1);
            int sec = (int)shut; var v = new[] { viewers + "", hearts + "", sec / 60 + ":" + (sec % 60).ToString("00") }; var n = new[] { Lang.T("người coi"), Lang.T("tim của bạn"), Lang.T("thời gian") }; for (int i = 0; i < 3; i++) { Str(u.F12, v[i], MID - 92 + i * 92, 152, Txt, 1); Str(u.F10, n[i], MID - 92 + i * 92, 168, Sub, 1); }
            F(MID - 140, 192, 280, 1, Line); if (fresh > 0) Str(u.F10, string.Format(Lang.T("Nghe được {0} câu mới"), fresh), MID, 200, Gold, 1); Str(u.F10, string.Format(Lang.T("Đã nghe {0}/{1} câu"), ChinChan.HeardN, ChinChan.Total), MID, fresh > 0 ? 214 : 200, Sub, 1);
            bool a = Button(u, new RectInt(MID - 160, 250, 152, 32), Lang.T("Coi lại mấy câu cũ"), ms, Card, Txt), b = Button(u, new RectInt(MID + 8, 250, 152, 32), Lang.T("Đóng"), ms, Red, Txt); if (!click || T < .4f) return; if (a) { st = 2; T = 0; page = 0; Sfx.Play("select"); } else if (b) Close();
        }

        // ---------- trang của ảnh: mỗi câu là một clip ----------
        static RectInt Tile(int i) => new RectInt(188 + i % COLS * 59, 8 + i / COLS * 68, 56, 62);
        void Profile(Ui u, Vector2Int ms, bool click)
        {
            // cột trái: ảnh là ai, giờ live, câu đang chỉ vô; bên phải: clip
            F(0, 0, VW, VH, Screen); var c = u.c; bool can = ChinChan.LiveNow(g); if (can) { Pill(10, 8, 60, 60, 30, Red); Pill(12, 10, 56, 56, 28, Screen); } c.Blit(Disc("chin", 52, 14, 0, 52), VX + 14, VY + 12); bool x = Shut(ms);
            Str(Art.F13, Lang.T("Chín Chắn"), 78, 13, Txt); string fs = Followed ? Lang.T("Đang theo dõi") : Lang.T("Theo dõi"); bool fh = Button(u, new RectInt(78, 37, u.F10.Width(fs) + 20, 20), fs, ms, Followed ? Card : Red, Followed ? Sub : Txt); Str(u.F10, string.Format(Lang.T("{0} theo dõi · {1} tim"), Fans, Num(likes)), 12, 74, Sub);
            string s = can ? Lang.T("Ảnh đang live, bấm vô hình của ảnh để coi.") : g.day < 2 ? Lang.T("Mai ảnh mới bắt đầu live.") : Lang.T("Ảnh lên live lúc 11 giờ rưỡi trưa với 7 giờ tối, giờ ở phố."); int y = 90; foreach (var l in u.F10.Wrap(s, 166)) { Str(u.F10, l, 12, y, can ? Gold : Sub); y += 13; }
            var all = ChinChan.All; int pages = (all.Length + PER - 1) / PER, show = sel; Str(u.F10, string.Format(Lang.T("Đã nghe {0}/{1} câu"), ChinChan.HeardN, ChinChan.Total), 12, y + 4, Gold); y += 24;
            for (int i = 0; i < PER; i++)
            {
                int k = page * PER + i; if (k >= all.Length) break; var r = Tile(i); var q = all[k]; bool got = Life.N("ch:" + q.key) > 0, hv = r.Contains(ms); if (hv) show = k; if (sel == k || hv) F(r.x - 2, r.y - 2, r.width + 4, r.height + 4, sel == k ? Gold : Line);
                if (!got) { F(r.x, r.y, r.width, r.height, C(0x23262e)); Str(Art.F24, "?", r.x + r.width / 2, r.y + 15, Line, 1); }
                else
                {
                    var bg = Late(q.key) ? C(0x343b6b) : q.key == "mua" ? C(0x7f90a6) : k % 3 == 0 ? C(0xa7d8ea) : k % 3 == 1 ? C(0xf0c98a) : C(0x9ed3b0); F(r.x, r.y, r.width, r.height, bg); var p = Art.Img("people/portraits/portrait-" + ChinChan.Face(q.mat)); for (int j = 0; j < r.height; j++) for (int m = 0; m < r.width; m++) { var o = p.px[(j + 4) * p.w + m + 12]; if (o.a > 0) c.Put(VX + r.x + m, VY + r.y + j, o); }
                    F(r.x, r.yMax - 15, r.width, 15, A(Ink, .55f)); Tri(r.x + 5, r.yMax - 12, 4, true, Txt); Str(u.F10, Life.N("ch:" + q.key) + "", r.x + 14, r.yMax - 16, Txt); if (Life.N("chd:" + q.key) == g.day) { Pill(r.x + 3, r.y + 3, u.F10.Width(Lang.T("mới")) + 10, 14, 4, Red); Str(u.F10, Lang.T("mới"), r.x + 8, r.y + 2, Txt); }
                }
                if (click && hv) { Clip(k); return; }
            }
            if (show >= 0 && show < all.Length && Life.N("ch:" + all[show].key) > 0) { var l = u.F10.Wrap(all[show].text, 152); Pill(8, y, 168, l.Count * 13 + 22, 7, Card); Str(u.F10, string.Format(Lang.T("Câu {0}/{1}"), show + 1, all.Length), 16, y + 3, Blue); for (int i = 0; i < l.Count; i++) Str(u.F10, l[i], 16, y + 17 + i * 13, Txt); }
            else if (!Pad.On) { Str(u.F10, "← →  " + Lang.T("Chọn câu"), 12, y + 2, A(Sub, .7f)); Str(u.F10, "Enter  " + Lang.T("Coi lại"), 12, y + 16, A(Sub, .7f)); }
            var pv = new RectInt(10, 318, 46, 26); var nx = new RectInt(128, 318, 46, 26); bool ph = Button(u, pv, "", ms, Card, Txt), nh = Button(u, nx, "", ms, Card, Txt); Tri(30, 326, 5, false, page > 0 ? Txt : Line); Tri(149, 326, 5, true, page < pages - 1 ? Txt : Line); Str(u.F10, string.Format(Lang.T("Trang {0}/{1}"), page + 1, pages), 92, 323, Sub, 1);
            if (Inp.Down(K.Right) || Inp.Down(K.Left) || Inp.Down(K.Down) || Inp.Down(K.Up)) { sel = sel < 0 ? page * PER : Mathf.Clamp(sel + (Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? COLS : -COLS), 0, all.Length - 1); page = sel / PER; Sfx.Play("click", .5f); return; }
            if (!click) return; if (x) Close(); else if (fh) Follow(); else if (nh && page < pages - 1) { page++; sel = -1; Sfx.Play("click"); } else if (ph && page > 0) { page--; sel = -1; Sfx.Play("click"); } else if (can && new RectInt(8, 6, 64, 64).Contains(ms)) { Sfx.Play("select"); g.ui.minigame = new LiveScreen(g); }
        }
        void Replay(Ui u, float dt, Vector2Int ms, bool click)
        {
            if (Roll(dt) && react != null && (hold = hold < 0 ? .8f : hold - dt) <= 0) { foreach (var r in react) Push(r.who, r.text); react = null; Sfx.Play("select", .2f); }
            Video(u, dt); Chat(u, dt); Hearts(dt); Captions(u); var c = ChinChan.All[clip];
            string s = string.Format(Lang.T("Câu {0}/{1}"), clip + 1, ChinChan.Total) + "  ·  " + Lang.T("Ngày ") + Life.N("chd:" + c.key); int w = u.F10.Width(s) + 34; Pill(6, 6, w, 24, 12, A(Ink, .6f)); Tri(15, 13, 5, false, Txt); Str(u.F10, s, 29, 10, Txt); bool bk = new RectInt(0, 0, w + 12, 36).Contains(ms), x = Shut(ms);
            bool ph = Button(u, new RectInt(6, 319, 56, 27), "", ms, C(0x2a2e38, 225), Txt), nh = Button(u, new RectInt(68, 319, 56, 27), "", ms, C(0x2a2e38, 225), Txt); Tri(31, 328, 5, false, Txt); Tri(94, 328, 5, true, Txt); HeartBtn(u, ms);
            if (Inp.Down(K.Right)) { Step(1); return; } if (Inp.Down(K.Left)) { Step(-1); return; } if (!click) return; if (x) Close(); else if (bk) Back(); else if (ph) Step(-1); else if (nh) Step(1); else if (HeartR.Contains(ms)) Heart(); else if (sayR.Contains(ms)) { if (Typing) Skip(); } else if (ms.x >= 0 && ms.x < VW && ms.y > 34 && ms.y < VH) Heart(ms.x, ms.y);
        }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2 - new Vector2Int(VX, VY); bool click = frames > 2 && Inp.Click; if (frames > 1 && Inp.Down(K.Esc)) { Back(); if (g.ui.minigame == null) return; } if (st == 0) Run(dt);
            int was = st; if (st == 0) Live(u, dt, ms, click); else if (st == 1) Ended(u, ms, click); else if (st == 2) Profile(u, ms, click); else Replay(u, dt, ms, click); if (was == st) Tips(u);
            // thân máy vẽ sau cùng để che góc hình; viền ngoài là màu ốp lưng đang xài
            var rim = PhoneUI.CaseNow; var body = C(0x101116); var none = C(0x07080a); for (int j = 0; j < PH; j++) { int a = Cut(j, PH, 15); if (a > 0) { c.Fill(0, j, a, 1, none); c.Fill(PW - a, j, a, 1, none); } int b = j < VY || j >= VY + VH ? PW / 2 : VX + Cut(j - VY, VH, 11); bool edge = j == 0 || j == PH - 1; for (int s = 0; s < 2; s++) { void Px(int o, int n, Color32 col) { if (n > 0) c.Fill(s == 0 ? o : PW - o - n, j, n, 1, col); } if (edge) { Px(a, b - a, rim); continue; } int ol = Mathf.Max(1, Cut(j < PH / 2 ? j - 1 : j + 1, PH, 15) - a); Px(a, ol, rim); Px(a + ol, b - a - ol, body); } }
        }
        // phím tắt trên máy tính: hiện mấy giây đầu rồi mờ đi cho màn live sạch
        void Tips(Ui u)
        {
            float k = Mathf.Clamp01((8 - T) * 1.4f); if (Pad.On || k <= 0 || st == 1 || st == 2) return;
            string s = st == 0 ? "1 " + Lang.T("Thả tim") + "  ·  2 " + Lang.T("Bình luận") + "  ·  3 " + Lang.T("Tặng trà đá (3k)") + (Followed ? "" : "  ·  4 " + Lang.T("Theo dõi")) + "  ·  Space " + Lang.T("Câu kế tiếp") + "  ·  Esc " + Lang.T("Thoát") : "1 " + Lang.T("Thả tim") + "  ·  ← → " + Lang.T("Câu khác") + "  ·  Esc " + Lang.T("Quay lại");
            Pill(6, 36, u.F10.Width(s) + 16, 16, 8, A(Ink, .55f * k)); Str(u.F10, s, 14, 36, A(Sub, k));
        }

        // ---------- bài tự thử ----------
        public int TestSt => st; public string TestSaid => said; public int TestHearts => hearts; public int TestChat => chat.Count; public int TestStep => step; public int TestAskN => pick?.Count ?? 0; public bool TestTea => tea; public int TestSoon => soon.Count; public int TestFresh => fresh; public bool TestDark => dark; public int TestClip => clip; public int TestPageN => page; public int TestLines => capL.Count; public bool TestTyping => Typing; public float TestTy => ty; public int TestViewers => viewers; public bool TestHush => hush;
        public void TestKey(int n) { frames = 9; T += 1; Key(n); } public void TestType() => ty = said.Length; public void TestNext() { TestType(); Next(); } public void TestSkip() => Skip(); public void TestRun(float s) { for (float t = 0; t < s && st == 0; t += .05f) { T += .05f; Run(.05f); slide *= .6f; } } public void TestPage(int p) => page = p; public void TestTap(int x, int y) => Heart(x, y); public void TestOpen(int i) => Clip(i); public void TestT(float t) => T = t; public void TestTeaT(float t) => teaT = t; public void TestBack() => Back(); public void TestStepClip(int d) => Step(d);
        public void TestLine(string key, float part = 1) { var c = Array.Find(ChinChan.All, x => x.key == key); Talk(c.text, c.mat, c.cm); ty = said.Length * part; if (hush = key == "muoichin") viewers = 19; }
        /// <summary>câu nào dài quá khung thì trả tên câu đó (kiểm cả bản tiếng Anh)</summary>
        public static string TestFit(Ui u)
        {
            string bad = ""; void One(string id, string s) { var l = Art.F13.Wrap(s, SAYW); int far = 0; foreach (var t in l) far = Mathf.Max(far, Art.F13.Width(t)); if (l.Count > SAYN || far > SAYW) bad += id + ":" + l.Count + " "; if (u.F10.Wrap(s, 152).Count > 11) bad += id + ":trang "; } void Say(string id, string who, string s) { if (u.F10.Wrap(who + "  " + s, CMW).Count > 4) bad += id + ":cm "; } foreach (var c in ChinChan.All) { One(c.key, c.text); if (c.cm != null) foreach (var r in c.cm) Say(c.key, r.who, r.text); }
            int k = 0; foreach (var s in ChinChan.Hi.V) One("hi" + k++, s); foreach (var s in ChinChan.Bye.V) One("bye" + k++, s); foreach (var s in ChinChan.Tea3.V) One("tea" + k++, s); One("again", ChinChan.Again); One("enough", ChinChan.Enough); One("tim", ChinChan.Tim); One("theo", ChinChan.Thanks); foreach (var m in ChinChan.Chat.V) Say("chat" + k++, m.who ?? "banhmi.khong.ot", m.text);
            foreach (var a in ChinChan.Asks.V) { One("say" + k, a.say); if (u.F10.Wrap(a.ask, SHW - 34).Count > 2) bad += "ask" + k + " "; k++; } int bar = 33 + Mathf.Max(u.F10.Width(Lang.T("Chín Chắn")), 40) + u.F10.Width(Lang.T("Theo dõi")) + 25 + 33 + 40 + u.F10.Width(string.Format(Lang.T("{0}/{1} câu"), 63, 63)) + 20; if (bar > 330) bad += "thanhtren:" + bar; if (u.F10.Width(Lang.T("Coi lại mấy câu cũ")) > 140) bad += "nut "; if (u.F10.Width(string.Format(Lang.T("{0} theo dõi · {1} tim"), 199, "12.5k")) > 168) bad += "trang "; if (78 + u.F10.Width(Lang.T("Đang theo dõi")) + 20 > 184) bad += "theo "; foreach (var s in new[] { Lang.T("người coi"), Lang.T("tim của bạn"), Lang.T("thời gian") }) if (u.F10.Width(s) > 88) bad += s; return bad;
        }
    }
}
