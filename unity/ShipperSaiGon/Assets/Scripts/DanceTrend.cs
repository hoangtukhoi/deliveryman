// Minigame "Nhảy theo trend" (Sân khấu biển). Bốn làn mũi tên rơi xuống vạch, bấm đúng hướng đúng nhịp trống.
// Nhịp lấy theo clip "beat" (2 giây = 8 nhịp nhỏ). Cứ 8 nhịp to là một động tác có tên. Đủ 60% điểm là thắng.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class DanceTrend : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        public int Best => best; // liên hoàn dài nhất (kỷ lục trên máy game trong phòng)
        class Note { public float at; public int lane, res = -1; } // res: 0 hụt, 1 được, 2 chuẩn

        const float STEP = Sfx.BEAT_LEN / 4, LEAD = 2f, FALL = 120, PERFECT = .08f, GOOD = .17f; // FALL: px mỗi giây
        const int BARS = 6, HITY = 286, LX = 452, LW = 34;
        static readonly K[] Keys = { K.Left, K.Down, K.Up, K.Right };
        static readonly int[] DirOf = { TopView.LEFT, TopView.DOWN, TopView.UP, TopView.RIGHT };
        static string[] Moves => _Moves.V;
        static readonly Tr<string[]> _Moves = new Tr<string[]>(() => new[] { Lang.T("Vũ điệu robot"), Lang.T("Trái tim cơ bắp"), Lang.T("Hồi chiều trời mưa"), Lang.T("Pháo giấy bùm chát"), Lang.T("Bá khí ngút trời"), Lang.T("Níu kéo anh shipper") });

        readonly Action<bool> onEnd;
        readonly List<Note> notes = new List<Note>();
        float t, beatT = LEAD, flash, pose;
        int score, max, combo, best, dir = TopView.DOWN;
        string judge = "";
        bool finished, won;
        static Img stage;

        public DanceTrend(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            var r = new System.Random();
            int prev = -1;
            for (int b = 0; b < BARS; b++)
                for (int i = 0; i < 8; i++)
                {
                    if (i == 7 || i == 3 && r.NextDouble() < .4) continue; // chừa nhịp thở
                    int l = r.Next(4); if (l == prev && r.NextDouble() < .6) l = (l + 1 + r.Next(3)) % 4;
                    prev = l;
                    float at = LEAD + (b * 8 + i) * STEP;
                    notes.Add(new Note { at = at, lane = l });
                    if (b >= 3 && i % 4 == 1 && r.NextDouble() < .6) notes.Add(new Note { at = at + STEP / 2, lane = (l + 1 + r.Next(3)) % 4 });
                }
            max = notes.Count * 2;
        }

        public void Key(int n) { if (finished && (n == -1 || n == -2 || n == 0)) onEnd(won); }

        void Press(int lane)
        {
            dir = DirOf[lane]; pose = .25f;
            Note hit = null; float bd = GOOD;
            foreach (var x in notes) if (x.res < 0 && x.lane == lane && Mathf.Abs(x.at - t) <= bd) { bd = Mathf.Abs(x.at - t); hit = x; }
            flash = .25f;
            if (hit == null) { combo = 0; judge = Lang.T("Lệch!"); return; }
            hit.res = bd <= PERFECT ? 2 : 1;
            score += hit.res; combo++; best = Mathf.Max(best, combo);
            judge = hit.res == 2 ? Lang.T("Chuẩn!") : Lang.T("Được");
        }

        void Tick(float dt)
        {
            if (finished) return;
            t += dt; flash -= dt; pose -= dt;
            while (t >= beatT && beatT < LEAD + BARS * 8 * STEP) { Sfx.Play("beat", .8f); beatT += Sfx.BEAT_LEN; }
            for (int i = 0; i < 4; i++) if (Inp.Down(Keys[i])) Press(i);
            foreach (var x in notes) if (x.res < 0 && t - x.at > GOOD) { x.res = 0; combo = 0; judge = Lang.T("Hụt!"); flash = .25f; }
            if (t < LEAD + BARS * 8 * STEP + .5f) return;
            finished = true; won = score >= max * .6f;
            Sfx.Play(won ? "win" : "lose");
        }

        static void Arrow(Canvas32 c, int x, int y, int lane, Color32 col) // tâm (x, y), cao 15
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var k = pass == 0 ? Pal.Outline : col;
                int g = pass == 0 ? 1 : 0;
                for (int i = 0; i < 8; i++)
                {
                    int w = i < 7 ? i : 2;
                    for (int s = 0; s < (i == 7 ? 7 : 1); s++)
                    {
                        int a = -7 + i + s; // từ mũi ra đuôi
                        if (lane == 2) c.Fill(x - w - g, y + a - g, 2 * w + 1 + 2 * g, 1 + 2 * g, k);
                        else if (lane == 1) c.Fill(x - w - g, y - a - g, 2 * w + 1 + 2 * g, 1 + 2 * g, k);
                        else if (lane == 0) c.Fill(x + a - g, y - w - g, 1 + 2 * g, 2 * w + 1 + 2 * g, k);
                        else c.Fill(x - a - g, y - w - g, 1 + 2 * g, 2 * w + 1 + 2 * g, k);
                    }
                }
            }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("nt-nen")) { VeMoi(u, dt); return; } // bản giờ thật: hình mới ở MgNhay.cs
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            // biển đêm, cát, sân khấu gỗ
            c.Fill(0, 0, SW, 120, Pal.Night);
            for (int i = 0; i < 40; i++) c.Fill(i * 173 % SW, i * 61 % 90, 2, 2, Pal.A(Pal.White, (byte)(90 + i * 37 % 120)));
            c.Fill(0, 90, SW, 40, Pal.TealDark);
            for (int i = 0; i < 12; i++) c.Fill((i * 83 + (int)(Film.Now * 14)) % SW, 96 + i * 13 % 30, 26, 2, Pal.Teal);
            c.Fill(0, 130, SW, SH - 130, new Color32(0xd9, 0xb8, 0x7c, 255));
            for (int i = 0; i < 60; i++) c.Fill(i * 97 % SW, 134 + i * 53 % 220, 3, 1, new Color32(0xc2, 0x9c, 0x62, 255));
            if (stage == null) stage = Art.Img("buildings/m3-stage");
            TopView.Blit(c, stage, 212, 302, 2); // sân khấu nhỏ lại (trước x3 chiếm hơn nửa màn)
            // loa kéo hai bên + đèn vòng ở mép sân khấu (LimeZu)
            int bt0 = Mathf.FloorToInt(t / STEP), thump = bt0 % 2 == 0 && t > LEAD && !finished ? 1 : 0;
            if (Art.Has("props/loa-keo")) { var lo = Art.Img("props/loa-keo"); TopView.Blit(c, lo, 66, 302 + thump, 2); TopView.Blit(c, lo, 358, 302 + thump, 2, true); }
            if (Art.Has("props/ringlight")) { var rl = Art.Img("props/ringlight"); TopView.Blit(c, rl, 104, 150, 2); TopView.Blit(c, rl, 320, 150, 2, true); }
            if (Art.Has("props/m3-umbrella-blue")) TopView.Blit(c, Art.Img("props/m3-umbrella-blue"), 24, 196, 1);
            // đèn màu quét sàn theo nhịp
            int bt = Mathf.FloorToInt(t / STEP);
            var lights = new[] { Pal.RedLight, Pal.TealLight, Pal.WallYLight, Pal.OrangeLight };
            for (int k = 0; k < 4; k++) c.Fill(70 + k * 82, 40 + 34, 10, 6, lights[(k + bt + 4) % 4]);
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 12; j++) c.Fill(75 + k * 82 - j * 2, 82 + j * 8, 4 * j + 1, 8, Pal.A(lights[(k + bt + 4) % 4], 22));

            int bob = bt % 2 == 0 ? 2 : 0;
            bool on = t > LEAD && !finished;
            TopView.Person(c, "ped-girl", on && bt % 8 > 5 ? TopView.UP : TopView.DOWN, on ? (bt & 3) : 1, 120, 246 - (on ? bob : 0));
            TopView.Person(c, "ped-man", on && bt % 8 > 5 ? TopView.UP : TopView.DOWN, on ? (bt + 2 & 3) : 1, 304, 246 - (on ? bob : 0));
            TopView.Person(c, "shipper", pose > 0 || finished ? (finished ? TopView.DOWN : dir) : TopView.DOWN, pose > 0 ? 2 : on ? bt & 3 : 1, 212, 270 - (pose > 0 ? 6 : on ? bob : 0));
            string[] crowd = { "ped-nonla", "ped-uncle", "ped-girl", "ped-vendor", "ped-man", "ped-dinga" };
            string[] crowd2 = { "ped-man", "ped-chimai", "ped-nonla", "ped-bena", "ped-girl" };
            for (int i = 0; i < crowd2.Length; i++) TopView.Person(c, crowd2[i], TopView.UP, 1, 84 + i * 62, 332 - (combo >= 3 && (bt + i) % 2 == 1 ? 3 : 0));
            for (int i = 0; i < crowd.Length; i++) TopView.Person(c, crowd[i], TopView.UP, 1, 52 + i * 62, 356 - (combo >= 5 && (bt + i) % 2 == 0 ? 4 : 0));
            if (combo >= 8) for (int i = 0; i < 26; i++) c.Fill((i * 67 + bt * 11) % 420, (int)(Film.Now * 70 + i * 41) % 300, 3, 4, lights[i % 4]);

            // làn mũi tên
            c.Fill(LX - LW / 2 - 6, 0, LW * 4 + 12, SH, Pal.A(Pal.Outline, 205));
            for (int l = 0; l < 4; l++) { c.Fill(LX - LW / 2 + l * LW, HITY - 15, LW - 2, 30, Pal.A(Pal.White, (byte)(Inp.Held(Keys[l]) ? 110 : 40))); Arrow(c, LX + l * LW - 1, HITY, l, Pal.Concrete); }
            foreach (var x in notes)
            {
                if (x.res > 0) continue;
                int y = HITY - Mathf.RoundToInt((x.at - t) * FALL);
                if (y < -12 || y > SH + 12) continue;
                Arrow(c, LX + x.lane * LW - 1, y, x.lane, x.res == 0 ? Pal.Red : lights[x.lane]);
            }
            int mv = Mathf.Clamp(bt - (int)(LEAD / STEP), 0, BARS * 8 - 1) / 8;
            c.TextOutlined(u.F12, Moves[mv % Moves.Length], 212, 8, Pal.WallYLight);
            c.TextOutlined(u.F10, Lang.T("Mũi tên hoặc WASD: bấm khi mũi tên rơi đúng vạch"), 212, 26, Pal.White);
            if (flash > 0) c.TextOutlined(u.F12, judge, LX + LW * 3 / 2, HITY + 22, judge == Lang.T("Chuẩn!") ? Pal.WallYLight : judge == Lang.T("Được") ? Pal.White : Pal.RedLight);
            if (combo >= 3) c.TextOutlined(u.F12, "x" + combo, LX + LW * 3 / 2, HITY - 46, Pal.TealLight);
            // thanh điểm: vạch trắng là mức thắng
            c.Fill(12, 340 - 2, 4, 4, Pal.Clear);
            int bw = 180, done = Mathf.RoundToInt(bw * score / (float)max);
            c.Fill(121, 46, bw + 2, 10, Pal.Outline); c.Fill(122, 47, done, 8, score >= max * .6f ? Pal.TealLight : Pal.Orange); c.Fill(122 + bw * 6 / 10, 44, 2, 14, Pal.White);
            if (t < LEAD) c.TextOutlined(u.F12, Mathf.CeilToInt((LEAD - t) / STEP).ToString(), 212, 150, Pal.White);
            if (!finished) return;
            GridShop.Wood(c, 92, 120, 240, 74);
            c.TextOutlined(u.F12, won ? Lang.T("Nổ sân khấu!") : Lang.T("Lệch nhịp mà vui!"), 212, 128, new Color32(255, 238, 212, 255), 1);
            c.TextOutlined(u.F10, Lang.T("Điểm ") + score + "/" + max + " · " + Lang.T("liên hoàn ") + best, 212, 146, new Color32(255, 238, 212, 255), 1);
            u.Nine("button", 132, 166, 160, 20);
            c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), 212, 168, Pal.White, 1);
            if (Inp.ClickIn(new RectInt(132, 166, 160, 20))) onEnd(won);
        }
    }
}
