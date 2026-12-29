// Minigame "Xịt nước chữa cháy" (Trạm cứu hỏa, diễn tập). Dãy nhà mẫu có 8 ô cháy, lửa lớn dần và lan sang ô bên.
// Mũi tên đổi ô đang nhắm, giữ Space để xịt. Nước trong bình có hạn, không xịt thì tự châm lại.
// Thắng: dập hết trong 45 giây. Thua: hết giờ hoặc lửa trùm quá 6 ô lớn.
using System;
using UnityEngine;

namespace Shipper
{
    public partial class FireHose : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        const float LIMIT = 45;
        const int COL = 4, ROWS = 2;
        readonly Action<bool> onEnd;
        readonly float[] fire = new float[COL * ROWS]; // 0 tắt, 1 cháy to
        readonly float[] steam = new float[COL * ROWS];
        float t, water = 1, spread = 4, splashT;
        int sel = 1, frames;
        bool finished, won, spraying, empty;
        string msg = Lang.T("Mũi tên: nhắm · giữ Space: xịt. Dập đám to trước!");
        static Img wall;

        public FireHose(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            var r = new System.Random();
            for (int i = 0; i < 5; i++) { int k; do k = r.Next(fire.Length); while (fire[k] > 0); fire[k] = .35f + (float)r.NextDouble() * .4f; }
        }

        public void Key(int n) { if (finished && (n == -1 || n == -2 || n == 0)) onEnd(won); }

        static int PX(int i) => 136 + i % COL * 122;
        static int PY(int i) => i < COL ? 112 : 214;

        void Move(int dx, int dy)
        {
            int x = Mathf.Clamp(sel % COL + dx, 0, COL - 1), y = Mathf.Clamp(sel / COL + dy, 0, ROWS - 1);
            if (y * COL + x != sel) { sel = y * COL + x; Sfx.Play("click", .5f); }
        }

        void Tick(float dt)
        {
            if (finished || ++frames < 3) return;
            t += dt;
            if (Inp.Down(K.Left)) Move(-1, 0);
            if (Inp.Down(K.Right)) Move(1, 0);
            if (Inp.Down(K.Up)) Move(0, -1);
            if (Inp.Down(K.Down)) Move(0, 1);
            if (water <= 0) { empty = true; msg = Lang.T("Hết nước! Thả Space chờ bơm lại."); }
            if (empty && water > .3f) { empty = false; msg = Lang.T("Có nước rồi, xịt tiếp!"); }
            spraying = Inp.Held(K.Brake) && !empty;
            water = Mathf.Clamp01(water + dt * (spraying ? -.16f : .3f));
            if (spraying)
            {
                if ((splashT -= dt) <= 0) { splashT = .3f; Sfx.Play("splash", .35f, 1.4f); }
                if (fire[sel] > 0)
                {
                    fire[sel] -= dt * .55f; steam[sel] = .5f;
                    if (fire[sel] <= 0) { fire[sel] = 0; Sfx.Play("pick", .7f); msg = Lang.T("Dập được một ô!"); }
                }
            }
            int big = 0, on = 0;
            for (int i = 0; i < fire.Length; i++)
            {
                steam[i] -= dt;
                if (fire[i] <= 0) continue;
                on++;
                if (!(spraying && i == sel)) fire[i] = Mathf.Min(1, fire[i] + dt * .03f);
                if (fire[i] >= .8f) big++;
            }
            if ((spread -= dt) <= 0)
            {
                spread = 4.2f;
                for (int tries = 0; tries < 12; tries++) // đám to thì văng tàn sang ô bên
                {
                    int i = UnityEngine.Random.Range(0, fire.Length);
                    if (fire[i] < .6f) continue;
                    int x = i % COL + UnityEngine.Random.Range(-1, 2), y = i / COL + UnityEngine.Random.Range(-1, 2);
                    if (x < 0 || x >= COL || y < 0 || y >= ROWS || fire[y * COL + x] > 0 || steam[y * COL + x] > -3) continue;
                    fire[y * COL + x] = .2f; msg = Lang.T("Tàn lửa văng sang ô bên!");
                    break;
                }
            }
            if (on == 0) End(true); else if (t >= LIMIT || big >= 6) End(false);
        }

        void End(bool w) { finished = true; won = w; spraying = false; Sfx.Play(w ? "win" : "lose"); }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("cc-nen")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.AsphaltLight);
            c.Fill(0, 0, SW, 60, Pal.Glass);
            if (wall == null) wall = Art.Img("buildings/m2-shop-21");
            for (int k = 0; k < 4; k++) TopView.Blit(c, Art.Img("buildings/m2-shop-" + (21 + k)), 112 + k * 112 * 2 - 100, 262, 2);
            c.Fill(0, 262, SW, 14, Pal.Concrete); c.Fill(0, 276, SW, 2, Pal.Outline);
            for (int x = 10; x < SW; x += 70) c.Fill(x, 316, 34, 4, Pal.Line);

            int fr = (int)(Film.Now * 9);
            for (int i = 0; i < fire.Length; i++)
            {
                int x = PX(i), y = PY(i);
                if (fire[i] > 0)
                {
                    c.Fill(x - 22, y - 8, 44, 10, Pal.A(Pal.Outline, 120));
                    if (fire[i] > .6f) TopView.Blit(c, Art.Img("anim/flame-l/f" + (fr + i) % 5), x, y + 2, 2);
                    TopView.Blit(c, Art.Img("anim/flame-s/f" + (fr + i * 2) % 5), x, y + 2, fire[i] > .3f ? 2 : 1);
                    // khói
                    for (int s = 0; s < 3; s++) { int yy = (int)(Film.Now * 26 + s * 18 + i * 9) % 54; c.Fill(x - 6 + s * 5 + yy / 9, y - 40 - yy, 5, 5, Pal.A(Pal.Asphalt, (byte)(140 - yy * 2))); }
                    c.Fill(x - 21, y + 6, 42, 5, Pal.Outline); c.Fill(x - 20, y + 7, Mathf.RoundToInt(40 * fire[i]), 3, fire[i] >= .8f ? Pal.RedLight : Pal.Orange);
                }
                else if (steam[i] > 0) for (int s = 0; s < 4; s++) c.Fill(x - 14 + s * 8, y - 16 - (int)((.5f - steam[i]) * 40) - s % 2 * 5, 5, 5, Pal.A(Pal.White, 150));
            }
            // khung nhắm
            int bx = PX(sel), by = PY(sel) - 18, o = (int)(Film.Now * 4) % 2;
            for (int k = 0; k < 4; k++) { int sx = k % 2 == 0 ? -1 : 1, sy = k < 2 ? -1 : 1; c.Fill(bx + sx * (28 + o) - (sx > 0 ? 8 : 0), by + sy * (28 + o), 9, 2, Pal.WallYLight); c.Fill(bx + sx * (28 + o), by + sy * (28 + o) - (sy > 0 ? 8 : 0), 2, 9, Pal.WallYLight); }
            // lính cứu hỏa thiệt và mình cùng cầm vòi
            int hx = Mathf.RoundToInt(Mathf.Lerp(150, 490, (sel % COL) / 3f));
            TopView.Shadow(c, hx, 340, 12);
            TopView.Blit(c, Art.Img("anim/firefighter/f" + fr / 2 % 6), hx, 342, 2);
            TopView.Person(c, "shipper", TopView.UP, spraying ? (fr / 2 & 3) : 1, hx - 34, 344);
            if (spraying)
            {
                float x0 = hx + 12, y0 = 306, x1 = bx, y1 = by + 10;
                for (int k = 0; k < 46; k++)
                {
                    float p = (k / 46f + Film.Now * 2.4f) % 1f;
                    float wx = Mathf.Lerp(x0, x1, p) + Mathf.Sin(k * 7.3f) * 5 * p, wy = Mathf.Lerp(y0, y1, p) - Mathf.Sin(p * Mathf.PI) * 34 + Mathf.Cos(k * 5.1f) * 5 * p;
                    int s = 3 + k % 3;
                    c.Fill((int)wx, (int)wy, s, s, k % 3 == 0 ? Pal.White : Pal.Glass);
                }
            }
            c.TextOutlined(u.F12, Lang.T("Diễn tập chữa cháy"), SW / 2, 5, Pal.White);
            c.TextOutlined(u.F10, msg, SW / 2, 22, Pal.WallYLight);
            c.TextOutlined(u.F10, Lang.T("Còn ") + Mathf.CeilToInt(Mathf.Max(0, LIMIT - t)) + "s", SW - 14, 6, t > LIMIT - 10 ? Pal.RedLight : Pal.White, 2);
            c.TextOutlined(u.F10, Lang.T("Nước"), 14, 6, Pal.White, 0);
            c.Fill(13, 23, 102, 10, Pal.Outline); c.Fill(14, 24, Mathf.RoundToInt(100 * water), 8, empty ? Pal.RedLight : Pal.Glass);
            if (!finished) return;
            GridShop.Wood(c, SW / 2 - 130, 120, 260, 70);
            c.TextOutlined(u.F12, won ? Lang.T("Dập xong hết lửa!") : Lang.T("Lửa lan quá rồi, đội vào thay!"), SW / 2, 130, new Color32(255, 238, 212, 255), 1);
            u.Nine("button", SW / 2 - 80, 160, 160, 20);
            c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, 162, Pal.White, 1);
            if (Inp.ClickIn(new RectInt(SW / 2 - 80, 160, 160, 20))) onEnd(won);
        }
    }
}
