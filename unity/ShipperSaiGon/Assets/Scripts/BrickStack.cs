// Minigame "Xếp gạch" (Công trình đang xây). Cần cẩu đưa chồng gạch qua lại, Space thả xuống.
// Phần chìa ra ngoài lớp dưới bị rớt; hụt hẳn là hết lượt. Tối đa 15 lớp, từ 10 lớp trở lên tính là thắng.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class BrickStack : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        const int MAX = 15, WIN = 10, H = 14, BASE = 300, W0 = 130;
        readonly Action<bool, int> onEnd;
        readonly List<(int x, int w)> rows = new List<(int, int)> { (320 - W0 / 2, W0) };
        class Bit { public float x, y, vx, vy; public int w; }
        readonly List<Bit> bits = new List<Bit>();
        float t, drop = -1, camY, flash;
        int cur, curX, side = 1;
        string msg = Lang.T("Space: thả gạch xuống cho khớp lớp dưới");
        bool finished, perfect;

        public BrickStack(Action<bool, int> onEnd) { this.onEnd = onEnd; cur = W0; }
        int Done => rows.Count - 1;

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == -2 || n == 0) onEnd(Done >= WIN, Done); return; }
            if (n == -2 && drop < 0 && t > .2f) { drop = 0; Sfx.Play("click"); }
        }

        void Land()
        {
            var (px, pw) = rows[rows.Count - 1];
            int l = Mathf.Max(curX, px), r = Mathf.Min(curX + cur, px + pw);
            int top = BASE - rows.Count * H;
            if (r - l < 4)
            {
                bits.Add(new Bit { x = curX, y = top, w = cur, vy = 20, vx = curX < px ? -30 : 30 });
                finished = true; msg = Lang.T("Rớt hết rồi!"); Sfx.Play("crash", .6f);
                return;
            }
            perfect = Mathf.Abs(curX - px) <= 3 && cur == pw;
            if (perfect) { l = px; r = px + pw; msg = Lang.T("Khít rịt!"); Sfx.Play("coin"); }
            else
            {
                if (curX < l) bits.Add(new Bit { x = curX, y = top, w = l - curX, vx = -40, vy = -20 });
                if (curX + cur > r) bits.Add(new Bit { x = r, y = top, w = curX + cur - r, vx = 40, vy = -20 });
                msg = r - l > 60 ? Lang.T("Được đó!") : Lang.T("Cẩn thận, hẹp dần rồi!");
                Sfx.Play("pick", .7f);
            }
            flash = .2f;
            rows.Add((l, r - l)); cur = r - l; side = -side; t = .2f;
            if (Done >= MAX) { finished = true; msg = Lang.T("Đủ 15 lớp, bác cai thầu gật gù!"); Sfx.Play("win"); }
        }

        static readonly Color32 Br = new Color32(0xc2, 0x5c, 0x3e, 255), BrD = new Color32(0x93, 0x3e, 0x30, 255), BrL = new Color32(0xe0, 0x85, 0x5c, 255), Mo = new Color32(0xd8, 0xc8, 0xb0, 255);
        static void Bricks(Canvas32 c, int x, int y, int w, int seed)
        {
            c.Fill(x - 1, y - 1, w + 2, H + 1, Pal.Outline);
            c.Fill(x, y, w, H - 1, Mo);
            for (int r = 0; r < 2; r++)
                for (int bx = -(seed + r) % 2 * 9; bx < w; bx += 18)
                {
                    int a = Mathf.Max(0, bx), b = Mathf.Min(w, bx + 17);
                    if (b <= a) continue;
                    c.Fill(x + a, y + r * 7, b - a, 6, Br); c.Fill(x + a, y + r * 7, b - a, 1, BrL); c.Fill(x + a, y + r * 7 + 5, b - a, 1, BrD);
                }
        }

        public void Draw(Ui u, float dt)
        {
            if (!finished) t += dt;
            flash -= dt;
            float speed = 1.5f + Done * .14f;
            int top = BASE - rows.Count * H;
            if (drop < 0 && !finished) curX = Mathf.RoundToInt(320 - cur / 2 + side * Mathf.Cos(t * speed) * 170);
            else if (drop >= 0) { drop += dt * 520; if (drop >= 70) { drop = -1; Land(); top = BASE - rows.Count * H; } }
            foreach (var b in bits) { b.vy += 420 * dt; b.x += b.vx * dt; b.y += b.vy * dt; }
            camY = Mathf.Lerp(camY, Mathf.Max(0, (rows.Count - 7) * H), Mathf.Min(1, dt * 5));
            int cy = Mathf.RoundToInt(camY);
            if (Mg.Co("xg-nen")) { VeMoi(u, dt, top, cy & ~1); return; } // hình mới, chỉ bản giờ thật: MgGach.cs

            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.Glass);
            for (int i = 0; i < 5; i++) { int x = (i * 151 + (int)(Film.Now * 6)) % (SW + 120) - 60, y = 40 + i * 37 % 90 + cy / 3; c.Fill(x, y, 60, 10, Pal.White); c.Fill(x + 12, y - 7, 32, 8, Pal.White); }
            TopView.Blit(c, Art.Img("buildings/m2-worksite"), 96, BASE + 4 + cy, 2);
            TopView.Blit(c, Art.Img("buildings/m2-worksite"), 560, BASE + 4 + cy, 2);
            c.Fill(0, BASE + cy, SW, SH, new Color32(0xb9, 0x90, 0x5e, 255)); c.Fill(0, BASE + cy, SW, 3, new Color32(0x8a, 0x64, 0x3e, 255));
            TopView.Person(c, "shipper", TopView.UP, 1, 216, BASE + 42 + cy);
            TopView.Person(c, "ped-uncle", TopView.LEFT, 1, 440, BASE + 40 + cy);
            for (int i = 0; i < rows.Count; i++) Bricks(c, rows[i].x, BASE - (i + 1) * H + cy, rows[i].w, i);
            if (flash > 0) { var (fx, fw) = rows[rows.Count - 1]; c.Fill(fx, top + H + cy, fw, 2, perfect ? Pal.WallYLight : Pal.White); }
            foreach (var b in bits) if (b.y < SH + 40) Bricks(c, (int)b.x, (int)b.y + cy, b.w, 0);
            if (!finished)
            {
                int y = top - 70 + (drop >= 0 ? (int)Mathf.Min(70, drop) : 0) + cy;
                int hook = top - 78 + cy;
                c.Fill(curX + cur / 2 - 1, 0, 2, hook, Pal.Outline);
                if (drop < 0) { c.Fill(curX, y - 6, cur, 2, Pal.Outline); c.Fill(curX + cur / 2 - 3, hook - 2, 6, 6, Pal.WallY); }
                Bricks(c, curX, y, cur, rows.Count);
            }
            c.Fill(0, 0, SW, 40, Pal.Outline);
            c.TextOutlined(u.F12, Lang.T("Xếp gạch"), SW / 2, 5, Pal.White);
            c.TextOutlined(u.F10, msg, SW / 2, 22, Pal.WallYLight);
            c.TextOutlined(u.F12, Done + "/" + MAX, SW - 16, 6, Pal.White, 2);
            if (!ArcadeScreen.Playing) c.TextOutlined(u.F10, "+" + Data.K(Done * 10000), SW - 16, 24, Pal.WallYLight, 2);
            if (!finished) return;
            GridShop.Wood(c, SW / 2 - 120, 110, 240, 70);
            c.TextOutlined(u.F12, Lang.T("Xếp được ") + Done + Lang.T(" lớp"), SW / 2, 120, new Color32(255, 238, 212, 255), 1);
            u.Nine("button", SW / 2 - 80, 150, 160, 20);
            c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, 152, Pal.White, 1);
            if (Inp.ClickIn(new RectInt(SW / 2 - 80, 150, 160, 20))) onEnd(Done >= WIN, Done);
        }
    }
}
