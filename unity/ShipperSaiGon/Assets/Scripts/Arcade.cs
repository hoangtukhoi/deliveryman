// Bản 2.1 đợt 2: máy game trong phòng chơi được (Toys.cs mở). Máy game thùng, máy đua xe, dàn máy điện tử, rổ bóng: dùng lại các minigame có sẵn, chơi bao nhiêu ván cũng được,
// không tốn gì và không được tiền, chỉ ghi kỷ lục. Lưu trong Life: "gm:<mã>" kỷ lục (điểm, hoặc 1/100 giây), "gmn:<mã>" số ván đã chơi, "bo" = đã phá kỷ lục máy đua của thằng Bo.
// Bỏ mấy minigame dính cốt truyện (đọc thơ, chụp lén...) để khỏi lộ chuyện.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class ArcadeScreen : IMinigame, IPadBook
    {
        class Gm { public string id, name, hint, unit; public bool time; public Func<Action<int>, IMinigame> make; } // time: tính giờ, càng ít càng hay; ngược lại là điểm
        public static readonly string[] Ids = { "game-thung", "game-dua", "game-tv", "tap-ro", "game-bida" };
        public const int BO = 2150; // kỷ lục máy đua của thằng Bo: 21,5 giây
        public static bool Playing; // đang chơi trên máy: minigame khỏi ghi tiền, vé
        public static string Verb(string id) => id == "tap-ro" ? Lang.T("Ném bóng") : id == "game-dua" ? Lang.T("Chơi đua xe") : id == "game-bida" ? Lang.T("Đánh bi-da") : Lang.T("Chơi game");

        static Func<Action<int>, IMinigame> W(Func<Action<bool>, IMinigame> f) => d => f(w => d(w ? 1 : 0));
        static readonly Tr<Dictionary<string, Gm[]>> _All = new Tr<Dictionary<string, Gm[]>>(() =>
        {
            var hoop = new Gm { id = "hoop", name = Lang.T("Ném rổ"), hint = Lang.T("Space: ném khi kim nằm trong vùng xanh"), unit = Lang.T("{0}/5 trái"), make = d => new HoopShot(d) };
            return new Dictionary<string, Gm[]>
            {
                { "game-thung", new[] {
                    new Gm { id = "brick", name = Lang.T("Xếp gạch"), hint = Lang.T("Space: thả chồng gạch"), unit = Lang.T("{0} lớp"), make = d => new BrickStack((w, n) => d(n)) },
                    new Gm { id = "dance", name = Lang.T("Nhảy theo trend"), hint = Lang.T("Mũi tên đúng nhịp khi ô chạm vạch"), unit = Lang.T("liên hoàn {0}"), make = W(d => new DanceTrend(d)) },
                    new Gm { id = "ga", name = Lang.T("Bắt gà xổng"), hint = Lang.T("Space: chộp · Enter: rải lúa"), time = true, make = W(d => new CatchChicken(d)) },
                    new Gm { id = "lift", name = Lang.T("Thang máy giờ trưa"), hint = Lang.T("↑ ↓: chạy thang · Space: mở cửa giao cơm"), time = true, make = W(d => new LiftRush(d)) },
                    new Gm { id = "hose", name = Lang.T("Xịt nước chữa cháy"), hint = Lang.T("← →: lia vòi · giữ Space: xịt"), time = true, make = W(d => new FireHose(d)) },
                    new Gm { id = "stair", name = Lang.T("Leo 25 tầng"), hint = Lang.T("← → luân phiên: bước · Space: qua vật cản"), time = true, make = W(d => new StairClimb(d)) } } },
                { "game-dua", new[] { new Gm { id = "chase", name = Lang.T("Cắt đuôi trong hẻm"), hint = Lang.T("← →: đổi làn · giữ Space: rồ ga"), time = true, make = W(d => new ChaseEscape(d, Lang.T("Thằng Bo"))) } } },
                { "game-tv", new[] {
                    new Gm { id = "can", name = Lang.T("Ném lon"), hint = Lang.T("Space: chọn hướng, rồi chọn lực"), unit = Lang.T("{0}/5 điểm"), make = d => new CanToss(d) },
                    new Gm { id = "balloon", name = Lang.T("Phi tiêu bong bóng"), hint = Lang.T("Mũi tên: nhắm · Space: phóng"), unit = Lang.T("{0}/5 điểm"), make = d => new BalloonPop(d) },
                    new Gm { id = "scoop", name = Lang.T("Vớt cá"), hint = Lang.T("Mũi tên: đưa vợt · giữ Space: nhúng"), unit = Lang.T("{0}/5 điểm"), make = d => new FishScoop(d) }, hoop } },
                { "tap-ro", new[] { hoop } },
                { "game-bida", new[] { new Gm { id = "bida", name = Lang.T("Bi-da sáu trái"), hint = Lang.T("Kéo lùi từ trái cái rồi thả: càng xa càng mạnh"), unit = Lang.T("{0} cơ"), make = d => new Billiard(d) } } },
            };
        });
        static bool Low(Gm m) => m.time || m.id == "bida"; // càng ít càng hay
        static int Best(Gm m) => Life.N("gm:" + m.id, -1);
        static string Show(Gm m, int v) => m.time ? string.Format(Lang.T("{0} giây"), (v / 100f).ToString("0.0", Lang.Num)) : string.Format(m.unit, v);

        // minigame bọc lại: Esc thoát ngang, đếm giờ tới lúc xong
        class Run : MinigameTest
        {
            public float t; public Run(Func<Action<bool>, IMinigame> make, Action quit) : base(make, quit, w => { }) { }
            public override void Draw(Ui u, float dt) { if (!(inner is IPadDone d && d.PadDone)) t += dt; base.Draw(u, dt); }
        }

        readonly Game g; readonly string id; readonly Gm[] gs; int sel, frames; string res; bool record, first;
        ArcadeScreen(Game g, string id) { this.g = g; this.id = id; gs = _All.V[id]; }
        /// <summary>máy có đúng một trò thì vô chơi luôn, khỏi qua bảng chọn</summary>
        public static void Open(Game g, string id) { Sfx.Play("select"); g.ui.phoneOpen = false; var a = new ArcadeScreen(g, id); g.ui.minigame = a; if (a.gs.Length == 1 && id != "game-dua") { a.first = true; a.Play(0); } }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        void Play(int k)
        {
            var m = gs[k]; sel = k; res = null; Run run = null; Playing = true;
            run = new Run(_ => m.make(n => Done(m, n, run)), () => { Playing = false; if (first && gs.Length == 1) Close(); else g.ui.minigame = this; });
            g.ui.minigame = run; frames = 0;
        }
        void Done(Gm m, int n, Run run)
        {
            Playing = false; first = false; g.ui.minigame = this; frames = 0; Life.Add("gmn:" + m.id);
            bool win = !m.time || n > 0; int v = m.time ? Mathf.RoundToInt(run.t * 100) : m.id == "dance" && run.inner is DanceTrend dt ? dt.Best : n, old = Best(m);
            record = win && v > 0 && (old < 0 || (Low(m) ? v < old : v > old));
            res = win ? Show(m, v) : Lang.T("Thua ván này"); if (record) { Life.Set("gm:" + m.id, v); Sfx.Play("win", .7f); Needs.Buff("vui"); }
            if (m.id == "chase" && win && v < BO && Life.N("bo") == 0)
            {
                Life.Set("bo", 1); g.ui.Notify(string.Format(Lang.T("Anh nghe Dì Nga nói em chạy máy đua được {0} hả? Thằng Bo giữ kỷ lục hai năm rồi đó. Anh nhắn cho nó hay, nó im re."), Show(m, v)), Lang.T("Anh Tín"));
            }
        }
        public void Key(int n) { if (frames < 2) return; if (n == -1 || n == -2) Play(sel); else if (n >= 0 && n < gs.Length) Play(n); }
        public void TestDone(int k, int n, float sec) { var r = new Run(_ => gs[k].make(x => { }), () => { }) { t = sec }; Done(gs[k], n, r); }
        public static ArcadeScreen TestNew(Game g, string id) => new ArcadeScreen(g, id);

        public void Draw(Ui u, float dt)
        {
            frames++; var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            int d = Inp.Down(K.Down) ? 1 : Inp.Down(K.Up) ? -1 : 0; if (d != 0) { sel = (sel + d + gs.Length) % gs.Length; Sfx.Play("click"); }
            int top = res != null ? 62 : 38, h = top + gs.Length * 44 + 10; var bd = new RectInt(96, Mathf.Max(8, 180 - Mathf.Max(h, 190) / 2), 448, Mathf.Max(h, 190));
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, bd.x, bd.y, bd.width, bd.height);
            c.TextOutlined(u.F12, Town.Def(id).name, bd.x + 14, bd.y + 6, Pal.White, 0);
            var pr = new RectInt(bd.x + 14, bd.y + 32, 104, bd.height - 46); GridShop.Slot(c, pr, false); MarketUi.Pic(c, id, new RectInt(pr.x + 6, pr.y + 6, pr.width - 12, pr.height - 12), false, 4);
            if (res != null) c.TextOutlined(u.F12, record ? Lang.T("Kỷ lục mới: ") + res : res, bd.x + 282, bd.y + 36, record ? Pal.WallYLight : Pal.White, 1);
            for (int i = 0; i < gs.Length; i++)
            {
                var m = gs[i]; var r = new RectInt(bd.x + 128, bd.y + top + i * 44, bd.width - 142, 40); bool hv = r.Contains(ms); int b = Best(m);
                c.Fill(r.x, r.y, r.width, r.height, i == sel || hv ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, MarketUi.Paper);
                c.Text(u.F12, m.name, r.x + 8, r.y + 3, Pal.Outline, 0); c.Text(u.F10, u.Fit(u.F10, m.hint, r.width - 90), r.x + 8, r.y + 21, Pal.Concrete, 0);
                c.Text(u.F10, b < 0 ? Lang.T("chưa chơi") : Show(m, b), r.xMax - 8, r.y + 5, b < 0 ? Pal.Concrete : Pal.TealDark, 2);
                var br = new RectInt(r.xMax - 72, r.y + 20, 66, 17); GridShop.WoodBtn(c, br, hv); c.TextOutlined(u.F10, res != null && i == sel ? Lang.T("Chơi lại") : Lang.T("Chơi"), br.x + 33, br.y + 2, Pal.White, 1);
                if (click && hv) { Play(i); return; }
            }
            if (id == "game-dua") c.TextOutlined(u.F10, Life.N("bo") > 0 ? Lang.T("Đã qua mặt thằng Bo") : string.Format(Lang.T("Kỷ lục trên máy: thằng Bo, {0}"), Show(gs[0], BO)), bd.x + 282, bd.y + top + 52, Pal.WallYLight, 1);
            if (click && !bd.Contains(ms)) Close();
        }
    }

    // bi-da sáu trái: kéo lùi từ trái cái rồi thả (hoặc mũi tên xoay, giữ Space lấy lực). Lọt hết sáu trái là xong, đếm số cơ. Trái cái lọt lỗ thì đặt lại, tính thêm một cơ.
    public class Billiard : IMinigame, IPadDone
    {
        public bool PadDone => over;
        const int TX = 96, TY = 62, TW = 448, TH = 232, R = 9; // mặt nỉ
        class Ball { public Vector2 p, v; public int n; public bool inn; public float sink; }
        readonly List<Ball> balls = new List<Ball>(); readonly Action<int> done; int shots, frames; bool over, aiming; float t, ang, pow, overT; Vector2Int from; string msg = Lang.T("Kéo lùi từ bi cái rồi thả. Kéo càng xa, bi đi càng mạnh.");
        static readonly Vector2[] Pk = { new Vector2(TX, TY), new Vector2(TX + TW / 2, TY - 4), new Vector2(TX + TW, TY), new Vector2(TX, TY + TH), new Vector2(TX + TW / 2, TY + TH + 4), new Vector2(TX + TW, TY + TH) };
        static readonly Color32[] Col = { Pal.White, Pal.WallY, new Color32(63, 111, 190, 255), Pal.Red, new Color32(122, 78, 168, 255), Pal.Orange, Pal.Leaf };
        public Billiard(Action<int> done)
        {
            this.done = done; balls.Add(new Ball { p = new Vector2(TX + 104, TY + TH / 2) });
            int k = 1; for (int c = 0; c < 3; c++) for (int r = 0; r <= c; r++) balls.Add(new Ball { n = k++, p = new Vector2(TX + 300 + c * (R * 1.78f), TY + TH / 2 + (r - c / 2f) * (R * 2.06f)) });
        }
        Ball Cue => balls[0];
        bool Still { get { foreach (var b in balls) if (!b.inn && b.v.sqrMagnitude > 1) return false; return true; } }
        public int Left { get { int n = 0; foreach (var b in balls) if (b.n > 0 && !b.inn) n++; return n; } }
        public void Key(int n) { if (over && overT > .4f) done(shots); }
        public void Shoot(Vector2 v) { if (!Still || over) return; Cue.v = Vector2.ClampMagnitude(v, 620); shots++; Sfx.Play("click", .9f, .7f); }
        public void TestStep(float sec) { for (float s = 0; s < sec; s += 1 / 240f) Step(1 / 240f); }

        void Step(float dt)
        {
            foreach (var b in balls)
            {
                if (b.inn) { b.sink += dt; continue; }
                b.p += b.v * dt; float sp = b.v.magnitude; b.v = sp < 6 ? Vector2.zero : b.v * Mathf.Max(0, 1 - (.62f + 26 / sp) * dt);
                foreach (var q in Pk) if ((b.p - q).sqrMagnitude < 17 * 17) { b.inn = true; b.sink = 0; b.v = Vector2.zero; Sfx.Play("drum", .5f, 1.5f); }
                if (b.inn) continue;
                if (b.p.x < TX + R) { b.p.x = TX + R; b.v.x = Mathf.Abs(b.v.x) * .86f; Knock(sp); } if (b.p.x > TX + TW - R) { b.p.x = TX + TW - R; b.v.x = -Mathf.Abs(b.v.x) * .86f; Knock(sp); }
                if (b.p.y < TY + R) { b.p.y = TY + R; b.v.y = Mathf.Abs(b.v.y) * .86f; Knock(sp); } if (b.p.y > TY + TH - R) { b.p.y = TY + TH - R; b.v.y = -Mathf.Abs(b.v.y) * .86f; Knock(sp); }
            }
            for (int i = 0; i < balls.Count; i++) for (int j = i + 1; j < balls.Count; j++)
            {
                var a = balls[i]; var b = balls[j]; if (a.inn || b.inn) continue; var d = b.p - a.p; float l = d.magnitude; if (l >= R * 2 || l < .01f) continue;
                d /= l; float push = (R * 2 - l) / 2; a.p -= d * push; b.p += d * push; float rel = Vector2.Dot(a.v - b.v, d); if (rel <= 0) continue;
                a.v -= d * rel * .96f; b.v += d * rel * .96f; if (rel > 20) Sfx.Play("click", Mathf.Clamp01(rel / 300), 1.7f);
            }
        }
        static void Knock(float sp) { if (sp > 60) Sfx.Play("drum", Mathf.Clamp01(sp / 900), 2.2f); }

        public void Draw(Ui u, float dt)
        {
            frames++; t += dt; var c = u.c; var ms = Inp.Mouse2; var mv = new Vector2(ms.x, ms.y);
            if (over) overT += dt;
            else
            {
                for (int i = 0; i < 6; i++) Step(Mathf.Min(dt, .05f) / 6);
                if (Still)
                {
                    if (Cue.inn) { Cue.inn = false; Cue.p = new Vector2(TX + 104, TY + TH / 2); for (int k = 0; k < 40 && balls.Exists(b => b.n > 0 && !b.inn && (b.p - Cue.p).magnitude < R * 2.2f); k++) Cue.p.y = TY + 30 + k * 5; shots++; msg = Lang.T("Bi cái lọt lỗ thì đặt lại, tính thêm một cơ."); }
                    if (Left == 0) { over = true; Sfx.Play("win"); }
                }
            }
            bool can = !over && Still; Vector2 aim = Vector2.zero;
            if (can && frames > 2)
            {
                if (Inp.Click && (mv - Cue.p).magnitude < 200) { aiming = true; from = ms; }
                if (aiming) { aim = new Vector2(from.x - ms.x, from.y - ms.y) * 4; if (!Inp.MouseHeld) { aiming = false; if (aim.magnitude > 40) { ang = Mathf.Atan2(aim.y, aim.x); Shoot(aim); } } }
                else
                {
                    ang += ((Inp.Held(K.Right) || Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Left) || Inp.Held(K.Up) ? 1 : 0)) * dt * 1.3f;
                    if (Inp.Held(K.Brake)) { pow = Mathf.Min(620, pow + 420 * dt); aim = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * pow; }
                    else { if (pow > 60) Shoot(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * pow); pow = 0; if (!Pad.On) aim = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 90; }
                }
            }
            // bàn: thành gỗ, nỉ xanh
            c.Fill(0, 0, Ui.SW, Ui.SH, new Color32(58, 46, 58, 255)); GridShop.Wood(c, TX - 26, TY - 26, TW + 52, TH + 52);
            c.Fill(TX - 6, TY - 6, TW + 12, TH + 12, Pal.Outline); c.Fill(TX - 4, TY - 4, TW + 8, TH + 8, Pal.TealDark); c.Fill(TX, TY, TW, TH, Pal.Teal);
            for (int y = TY; y < TY + TH; y += 4) for (int x = TX + (y / 4 % 2) * 4; x < TX + TW; x += 8) c.Fill(x, y, 1, 1, new Color32(35, 166, 148, 255));
            foreach (var q in Pk) { Disc(c, (int)q.x, (int)q.y, 16, Pal.Outline); Disc(c, (int)q.x, (int)q.y, 14, Pal.OrangeDark); Disc(c, (int)q.x, (int)q.y, 12, Pal.Outline); }
            if (aim.sqrMagnitude > 1)
            {
                var dir = aim.normalized; float far = aim.magnitude * .28f + 30; for (float s = R + 6; s < far; s += 9) c.Fill((int)(Cue.p.x + dir.x * s), (int)(Cue.p.y + dir.y * s), 2, 2, Pal.White);
                float back = 14 + aim.magnitude * .07f; for (float s = back; s < back + 120; s += 1) { var q = Cue.p - dir * s; c.Fill((int)q.x, (int)q.y, 3, 3, s < back + 5 ? Pal.TealLight : s < back + 80 ? Pal.WallY : Pal.OrangeDark); }
            }
            foreach (var b in balls)
            {
                if (b.inn && b.sink > .2f) continue; int r = b.inn ? 6 : R, x = Mathf.RoundToInt(b.p.x), y = Mathf.RoundToInt(b.p.y);
                Disc(c, x + 2, y + 3, r, Pal.A(Pal.Outline, 90)); Disc(c, x, y, r, Pal.Outline); Disc(c, x, y, r - 1, Col[b.n]); if (b.n > 0 && !b.inn) { Disc(c, x, y, 4, Pal.White); c.Text(u.F10, b.n.ToString(), x + 1, y - 7, Pal.Outline, 1); }
                c.Fill(x - 4, y - 5, 2, 2, Pal.White);
            }
            c.TextOutlined(u.F12, Lang.T("Bi-da sáu trái"), 320, 6, Pal.White, 1); c.TextOutlined(u.F10, string.Format(Lang.T("{0} cơ · còn {1} trái"), shots, Left), TX + TW + 20, 8, Pal.WallYLight, 2);
            if (!over) { c.TextOutlined(u.F10, shots == 0 || Cue.inn ? msg : can ? Lang.T("Tới lượt bạn") : "", 320, 338, Pal.White, 1); return; }
            GridShop.Wood(c, 200, 130, 240, 92); c.TextOutlined(u.F12, string.Format(Lang.T("Dọn bàn trong {0} cơ"), shots), 320, 144, Pal.WallYLight, 1);
            var rr = new RectInt(250, 184, 140, 24); GridShop.WoodBtn(c, rr, rr.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), 320, 189, Pal.White, 1); if (overT > .4f && Inp.ClickIn(rr)) done(shots);
        }
        static void Disc(Canvas32 c, int cx, int cy, int r, Color32 col) { for (int y = -r; y <= r; y++) { int w = (int)Mathf.Sqrt(r * r - y * y + r * .6f); w = Mathf.Min(w, r); c.Fill(cx - w, cy + y, 2 * w + 1, 1, col); } }
    }
}
