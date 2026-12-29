// Minigame "Bắt gà sổng" (sự kiện con_ga_song: qua ổ gà hoặc phanh gấp thì gà đá của chú Năm có thể sổng). Nhìn từ trên xuống.
// Mũi tên: chạy. SPACE: lao tới chộp theo hướng đang chạy; hụt thì té sấp một lúc.
// ENTER: rải một nắm thóc (có 3 nắm): gà ham ăn chạy lại mổ, lúc mổ nó lơ là nên lại gần được hơn.
// Gà chạy nhanh hơn người nhưng mau mệt (thanh "Sức gà"): rượt cho nó xỉu, dồn vào góc hoặc nhử thóc rồi chộp.
// Thắng: chộp trúng. Thua: hết giờ, gà bay qua tường mất.
using System;
using UnityEngine;

namespace Shipper
{
    public partial class CatchChicken : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        struct Ob { public float x, y, r; public int kind; } // 0 giỏ tre, 1 ghế nhựa, 2 xe máy

        const int TOP = 66, BOT = 296, L = 16, R = 624;
        // --- chỉnh độ khó ở đây ---
        const float LIMIT = 35, RUN = 96, FLEE = 165, TIRED = 55, DRAIN = 15, RECOVER = 11, PANT = 1.3f;
        const float SCARE = 92, SCARE_EAT = 52, GRAB = 17, DASH_V = 330, DASH_T = .22f, DOWN = .9f, EAT = 1.7f, STARTLE = .13f; // STARTLE: đang mổ mà giật mình thì khựng bấy lâu
        const int RICE = 3;

        readonly Action<bool> onEnd;
        readonly Ob[] obs;
        float px = 70, py = 180, dirX = 1, dirY, anim, dashT, downT;
        float cx = 420, cy = 180, cvx, cvy, stam = 100, pantT, thinkT, startleT, bubT, canim;
        float rx, ry, riceT, eatT, t;
        int rice = RICE, face = 2, misses;
        bool cLeft; // gà đang quay mặt sang trái
        Img bg;
        bool moving, fleeing, finished, won;
        string bub = "", msg = ArcadeScreen.Playing ? Lang.T("Mũi tên: chạy · SPACE: chộp · ENTER: rải thóc nhử gà") : Lang.T("Mũi tên: chạy · SPACE: chộp · ENTER: rải thóc nhử gà. Nó sổng là đi tong 500 ngàn!");

        // chụp ảnh kiểm tra (Shot.cs: chicken, chicken-fall): người nằm sấp sau cú vồ hụt về bên trái
        internal void ShotFallen() { downT = 999; dirX = -1; dirY = 0; }

        public CatchChicken(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            obs = new Ob[7];
            for (int i = 0, tries = 0; i < obs.Length && tries < 500; tries++)
            {
                var o = new Ob { x = UnityEngine.Random.Range(130f, 580f), y = UnityEngine.Random.Range(TOP + 40f, BOT - 40f), kind = i < 3 ? 0 : i < 6 ? 1 : 2 };
                o.r = o.kind == 0 ? 17 : o.kind == 1 ? 9 : 24;
                bool ok = Dist(o.x, o.y, cx, cy) > 60;
                for (int k = 0; k < i; k++) if (Dist(o.x, o.y, obs[k].x, obs[k].y) < o.r + obs[k].r + 36) ok = false;
                if (ok || tries > 400) obs[i++] = o;
            }
        }

        static float Dist(float ax, float ay, float bx, float by) => Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (dashT > 0 || downT > 0) return;
            if (n == -2) { dashT = DASH_T; Sfx.Play("click"); }
            else if (n == -1) Throw();
        }

        void Throw()
        {
            if (rice <= 0) { msg = Lang.T("Hết thóc rồi, rượt thôi!"); return; }
            rice--;
            rx = Mathf.Clamp(px + dirX * 44, L + 12, R - 12); ry = Mathf.Clamp(py + dirY * 44, TOP + 14, BOT - 14);
            riceT = 9; eatT = EAT;
            msg = Lang.T("Rải thóc rồi, lùi ra cho nó lại ăn, đừng đứng sát quá.");
        }

        // đẩy ra khỏi tường và vật cản
        void Solve(ref float x, ref float y, float rad)
        {
            foreach (var o in obs)
            {
                float ex = x - o.x, ey = y - o.y, d = Mathf.Sqrt(ex * ex + ey * ey), m = o.r + rad;
                if (d < m && d > .01f) { x = o.x + ex / d * m; y = o.y + ey / d * m; }
            }
            x = Mathf.Clamp(x, L, R); y = Mathf.Clamp(y, TOP + 10, BOT - 10);
        }

        bool Free(float x, float y)
        {
            if (x < L + 2 || x > R - 2 || y < TOP + 12 || y > BOT - 12) return false;
            foreach (var o in obs) if (Dist(x, y, o.x, o.y) < o.r + 8) return false;
            return true;
        }

        void Tick(float dt)
        {
            bubT -= dt; canim += dt;
            if (finished) return;
            t += dt;

            // người
            float dx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), dy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            moving = false;
            if (downT > 0) downT -= dt;
            else if (dashT > 0)
            {
                dashT -= dt;
                px += dirX * DASH_V * dt; py += dirY * DASH_V * dt;
                if (Dist(px, py, cx, cy) < GRAB)
                {
                    finished = true; won = true; bub = Lang.T("Quác quác!"); bubT = 99; Sfx.Play("cluck");
                    msg = Lang.T("Ụp! Chộp được rồi! Bạn cột nó lại thiệt chặt, lông gà dính đầy đầu.");
                    return;
                }
                if (dashT <= 0) { downT = DOWN; misses++; msg = Lang.T("Chộp hụt, té sấp mặt!"); bub = Lang.T("Cục tác!"); bubT = .9f; Sfx.Play("cluck", .8f, 1.2f); }
            }
            else if (dx != 0 || dy != 0)
            {
                float l = Mathf.Sqrt(dx * dx + dy * dy); dirX = dx / l; dirY = dy / l;
                px += dirX * RUN * dt; py += dirY * RUN * dt;
                face = Mathf.Abs(dx) >= Mathf.Abs(dy) ? (dx > 0 ? 2 : 3) : dy < 0 ? 0 : 1;
                moving = true; anim += dt;
            }
            Solve(ref px, ref py, 9);

            // gà
            riceT -= dt;
            float dp = Dist(px, py, cx, cy);
            bool seesRice = riceT > 0 && eatT > 0 && Dist(cx, cy, rx, ry) < 260;
            bool eating = seesRice && Dist(cx, cy, rx, ry) < 8;
            float scare = eating ? SCARE_EAT : fleeing ? SCARE + 30 : SCARE;
            if (pantT > 0)
            {
                pantT -= dt; stam = Mathf.Min(100, stam + 30 * dt);
                if (pantT <= 0) msg = Lang.T("Gà lại sức rồi!");
            }
            bool was = fleeing;
            fleeing = dp < scare && !(seesRice && !eating && dp > SCARE_EAT + 14);
            if (fleeing && !was) { if (eating) { startleT = STARTLE; riceT = 0; } bub = Lang.T("Cục tác!"); bubT = .7f; thinkT = 0; Sfx.Play("cluck", .5f, UnityEngine.Random.Range(.9f, 1.2f)); }

            thinkT -= dt;
            float sp;
            if (fleeing)
            {
                if (pantT <= 0)
                {
                    stam -= DRAIN * dt;
                    if (stam <= 0) { stam = 0; pantT = PANT; msg = Lang.T("Gà mệt xỉu rồi, chộp lẹ!"); bub = Lang.T("Hộc... hộc..."); bubT = PANT; }
                }
                sp = pantT > 0 ? TIRED : FLEE;
                if (thinkT <= 0) { thinkT = .12f; PickEscape(); }
            }
            else
            {
                if (pantT <= 0) stam = Mathf.Min(100, stam + RECOVER * dt);
                if (eating) { sp = 0; eatT -= dt; if (eatT <= 0) riceT = 0; }
                else if (seesRice) { float l = Mathf.Max(.1f, Dist(cx, cy, rx, ry)); cvx = (rx - cx) / l; cvy = (ry - cy) / l; sp = 72; }
                else
                {
                    if (thinkT <= 0)
                    {
                        thinkT = UnityEngine.Random.Range(.6f, 1.6f);
                        float a = UnityEngine.Random.Range(0, Mathf.PI * 2);
                        bool stop = UnityEngine.Random.value < .4f;
                        cvx = stop ? 0 : Mathf.Cos(a); cvy = stop ? 0 : Mathf.Sin(a);
                    }
                    sp = 30;
                }
            }
            if (startleT > 0) { startleT -= dt; sp = 0; }
            cx += cvx * sp * dt; cy += cvy * sp * dt;
            Solve(ref cx, ref cy, 6);

            if (t >= LIMIT) { finished = true; won = false; msg = ArcadeScreen.Playing ? Lang.T("Con gà nhảy lên nóc xe, bay qua tường mất tiêu.") : Lang.T("Con gà nhảy lên nóc xe, bay qua tường mất tiêu. Đi tong 500 ngàn."); }
        }

        // thử 16 hướng, chọn hướng xa người nhất mà không vướng; bị dồn góc thì luồn qua bên hông
        void PickEscape()
        {
            float best = -999, bx = cvx, by = cvy;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8, ax = Mathf.Cos(a), ay = Mathf.Sin(a);
                int open = 0;
                for (int s = 1; s <= 4 && Free(cx + ax * s * 16, cy + ay * s * 16); s++) open++;
                float nx = cx + ax * open * 16, ny = cy + ay * open * 16;
                float side = Dist(cx + ax * 16, cy + ay * 16, px, py);
                float sc = Dist(nx, ny, px, py) + open * 14 + (side < 24 ? -80 : 0) + (ax * cvx + ay * cvy) * 12 + UnityEngine.Random.Range(0f, 14f);
                if (sc > best) { best = sc; bx = ax; by = ay; }
            }
            cvx = bx; cvy = by;
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("bg-nen")) { VeMoi(u, dt); return; } // hình mới, chỉ bản giờ thật: MgGa.cs
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;

            // sân chợ giữa hai dãy nhà
            if (bg == null) bg = TopView.Bake(SW, SH, TOP, BOT, 5, 5, 1, false, 3, "market");
            c.Blit(bg, 0, 0);

            foreach (var o in obs) DrawOb(c, o);
            if (riceT > 0 && eatT > 0)
                for (int i = 0; i < 12; i++) c.Fill((int)rx - 9 + i * 7 % 19, (int)ry - 5 + i * 5 % 11, 2, 2, Pal.WallYLight);

            if (cy < py) { DrawChicken(u); DrawMan(u); } else { DrawMan(u); DrawChicken(u); }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 240));
            c.Text(u.F12, Lang.T("Bắt gà sổng"), 8, 4, Pal.White);
            c.Text(u.F10, Lang.T("Sức gà"), 170, 8, Pal.White);
            c.Fill(222, 10, 102, 8, Pal.Outline);
            c.Fill(223, 11, Mathf.RoundToInt(stam), 6, pantT > 0 || stam < 25 ? Pal.RedLight : Pal.LeafLight);
            c.Text(u.F10, Lang.T("Thóc (Enter): ") + rice, 360, 8, rice > 0 ? Pal.WallYLight : Pal.Concrete);
            float left = LIMIT - t;
            c.Text(u.F10, Mathf.Max(0, Mathf.CeilToInt(left)) + "s", SW - 10, 8, left < 10 ? Pal.RedLight : Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        static void DrawOb(Canvas32 c, Ob o)
        {
            int x = (int)o.x, y = (int)o.y;
            if (o.kind == 0) { if (Art.Has("props/mini/chick-basket")) ChaseEscape.Blit2(c, Art.Img("props/mini/chick-basket"), x, y, 0); else Blit1(c, Art.Img("props/mini/tray"), x, y, 0); } // thúng cà chua LimeZu x2
            else if (o.kind == 1) Blit1(c, Art.Img(Art.Has("props/mini/chick-crate") ? "props/mini/chick-crate" : "props/mini/stool-top"), x, y, 0); // thùng hoa LimeZu
            else ChaseEscape.Blit2(c, Moto.Frame("vehicles/npc-bike", 2), x, y, 0);
        }

        void DrawMan(Ui u)
        {
            var c = u.c;
            int x = (int)px, y = (int)py;
            if (downT > 0 && !finished)
            {
                // chộp hụt: nằm sấp theo hướng vồ (khung đi ngang của nhân vật mới, xoay 90°), lúc sắp dậy thì đứng lại
                if (downT > .3f)
                {
                    bool left = dirX < 0;
                    var im = Art.Img("anim/shipper-walk-side/f0");
                    ChaseEscape.Blit2(c, left ? im.Xf("h") : im, x, y + 10, left ? 3 : 2);
                }
                else TopView.Person(c, "shipper", face, 1, x, y + 20);
                c.TextOutlined(u.F10, Lang.T("Úi da!"), x, y - 38, Pal.White);
                return;
            }
            TopView.Person(c, "shipper", face, moving ? (int)(anim * 8) % 4 : dashT > 0 ? 0 : 1, x, y + 20);
            if (dashT > 0) for (int i = 1; i <= 3; i++) c.Fill(x - (int)(dirX * (16 + i * 8)) - 2, y - (int)(dirY * (16 + i * 8)) - 2, 4, 4, Pal.A(Pal.White, 160));
        }

        // Ảnh anim/rooster (Gemini, art/src/make_gemini_batch2.py), đầu hướng lên: 0-3 chạy, 4-5 vỗ cánh, 6 cúi mổ, 7 đứng.
        // Vẽ cỡ gốc (không phóng 2 lần) để gà thấp hơn người mà vẫn đủ nét.
        void DrawChicken(Ui u)
        {
            var c = u.c;
            int x = (int)cx, y = (int)cy;
            bool run = fleeing && pantT <= 0 && !finished;
            bool eat = !fleeing && riceT > 0 && eatT > 0 && Dist(cx, cy, rx, ry) < 8;
            bool walk = !eat && startleT <= 0 && pantT <= 0 && (cvx != 0 || cvy != 0);
            if (won) { x = (int)(px + dirX * 12); y = (int)(py + dirY * 12); }
            for (int i = -9; i <= 9; i++) c.Fill(x + i, y + 13, 1, 2, Pal.A(Pal.Outline, 70)); // bóng
            if (Mathf.Abs(cvx) > .15f) cLeft = cvx < 0;
            bool moving = run || walk;
            if (won || startleT > 0) // vỗ cánh: hình sau lưng xoè cánh
            {
                Blit1(c, Art.Img("anim/rooster/f" + (4 + (int)(canim * 12) % 2)), x, y, 0);
            }
            else if (moving && cvy < 0 && -cvy > Mathf.Abs(cvx)) // chạy lên (ra xa): hình sau lưng
            {
                int f = run ? (int)(canim * 16) % 4 : (int)(canim * 6) % 4;
                Blit1(c, Art.Img("anim/rooster/f" + f), x, y - (run && f % 2 == 1 ? 3 : 0), 0);
            }
            else // nhìn ngang (anim/rooster-side: 0-3 chạy, 4 cúi mổ, 5 đứng), lật khi quay trái
            {
                int f = eat ? ((int)(canim * 6) % 2 == 0 ? 4 : 5)
                    : moving ? (run ? (int)(canim * 16) % 4 : (int)(canim * 6) % 4) : 5;
                var im = Art.Img("anim/rooster-side/f" + f);
                TopView.Blit(c, im, x, y + 13, 1, cLeft);
            }
            if (bubT > 0) c.TextOutlined(u.F10, bub, x, y - 34, pantT > 0 ? Pal.TealLight : Pal.White);
        }

        // vẽ cỡ gốc, tâm tại (cx, cy); rot như ChaseEscape.Blit2
        static void Blit1(Canvas32 c, Img im, int cx, int cy, int rot)
        {
            int w = rot >= 2 ? im.h : im.w, h = rot >= 2 ? im.w : im.h;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int sx = rot == 0 ? i : rot == 1 ? im.w - 1 - i : rot == 2 ? j : im.w - 1 - j;
                    int sy = rot == 0 ? j : rot == 1 ? im.h - 1 - j : rot == 2 ? im.h - 1 - i : i;
                    var col = im.px[sy * im.w + sx];
                    if (col.a != 0) c.Put(cx - w / 2 + i, cy - h / 2 + j, col);
                }
        }
    }
}
