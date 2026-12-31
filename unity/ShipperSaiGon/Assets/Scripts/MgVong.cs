// Ném vòng cổ chai (bản giờ thật): quầy ở công viên Phường Bến Mới trong mùa lễ. Năm cái vòng, ba dãy chai, dãy xa điểm cao.
// Đưa qua lại để nhắm, đè xuống thì bóng cái vòng trượt ra xa rồi lùi về, thả ra là ném. Rớt trúng cổ chai thì lọt xuống nằm luôn ở đó, lệch chút xíu thì dội miệng chai văng ra.
// Hình: art/src/make_mg_v23.py vong(). Mở từ Fair.cs, vé tính như mấy trò hội chợ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class RingToss : FairGame
    {
        const int RINGS = 5, CHAN = 322;
        const float GAN = 240, XA = 112, NHANH = .72f; // bóng vòng chạy từ dưới này tới trên kia, mấy lần một giây
        static readonly (int y, int n, int dx)[] Day = { (212, 5, 60), (172, 6, 52), (132, 5, 60) }; // dãy gần, giữa, xa: chân chai, mấy chai, cách nhau
        static readonly RectInt Area = new RectInt(168, 44, 304, 290); static readonly Color32 Dam = new Color32(0x9a, 0x24, 0x2c, 255);

        class Chai { public int x, y, day, k; public readonly List<int> vong = new List<int>(); public float lac = 9; }
        class Van { public float x, y, vx, vy, san; public int k, doi; } // vòng trật, văng xuống bàn
        readonly List<Chai> chai = new List<Chai>(); readonly List<Van> van = new List<Van>();
        int rings = RINGS, diem, kq = -1; bool de; float keo, fly = -1, fx, fy, nemT = 9, trungT = 9, cho, minhX = 320; Chai trung;
        // khách đứng coi hai bên: dải hình, chỗ đứng
        static readonly (string k, int i, int x, int y)[] Coi = { ("nl-k", 1, 34, 306), ("dp-k", 1, 80, 316), ("nl-k", 2, 124, 306), ("dp-k", 0, 518, 306), ("nl-k", 5, 562, 316), ("nl-k", 3, 608, 306) };

        public RingToss(Action<int> done) : base(Lang.T("Ném vòng"), Lang.T("Đưa qua lại để nhắm, giữ Space cho vòng đi xa, thả ra là ném"), done)
        {
            for (int d = 0; d < 3; d++) for (int i = 0; i < Day[d].n; i++) chai.Add(new Chai { x = 320 + (int)((i - (Day[d].n - 1) / 2f) * Day[d].dx), y = Day[d].y, day = d, k = (i * 3 + d) % 4 });
        }

        public int Diem => diem;
        public static int Ve(int d) => d >= 11 ? 5 : d >= 8 ? 4 : d >= 5 ? 3 : d >= 3 ? 2 : 1;
        static float Xa(float keo) => Mathf.Lerp(GAN, XA, Mathf.PingPong(keo * NHANH, 1));

        protected override void Step(float dt)
        {
            foreach (var q in chai) q.lac += dt;
            foreach (var v in van) if (v.doi < 3) { v.vy += 520 * dt; v.x += v.vx * dt; v.y += v.vy * dt; if (v.y >= v.san && v.vy > 0) { v.y = v.san; v.vy *= -.4f; v.vx *= .5f; v.doi++; } }
            Aim(dt, Area, 170);
            if (fly >= 0) { if ((fly += dt * 1.7f) >= 1) { fly = -1; Roi(); } return; }
            if (cho > 0) { if ((cho -= dt) <= 0 && rings == 0) { msg = string.Format(Lang.T("Được {0} điểm"), diem); End(Ve(diem)); } return; }
            bool giu = t > .35f && rings > 0 && (Inp.Held(K.Brake) || Inp.Click && Area.Contains(Inp.Mouse2) || de && Inp.MouseHeld);
            if (giu) { keo = de ? keo + dt : 0; if (!de) Sfx.Play("click", .5f, .8f); }
            else if (de) Nem(ax, Xa(keo));
            de = giu;
        }

        /// <summary>ném tới (x, y) trên mặt bàn</summary>
        public void Nem(float x, float y) { fx = x; fy = y; fly = 0; nemT = 0; rings--; de = false; Sfx.Play("select", .7f, 1.3f); }

        void Roi()
        {
            cho = .55f; trungT = 0; trung = null; Chai gan = null; float g = 99;
            foreach (var q in chai) { float d = Mathf.Max(Mathf.Abs(q.x - fx) / 13, Mathf.Abs(q.y - fy) / 10.5f); if (d < g) { g = d; gan = q; } }
            int k = RINGS - 1 - rings;
            if (g <= 1) { kq = 2; trung = gan; gan.vong.Add(k); gan.lac = 0; diem += gan.day + 1; msg = string.Format(Lang.T("Lọt cổ chai! Thêm {0} điểm"), gan.day + 1); Sfx.Play("coin"); Sfx.Play("cluck", .35f, 1.8f); return; }
            if (g <= 1.75f) // chạm miệng chai rồi dội ra
            {
                kq = 1; gan.lac = 0; float s = fx >= gan.x ? 1 : -1;
                van.Add(new Van { x = fx, y = gan.y - 18, vx = s * 62, vy = -110, san = gan.y + 6, k = k }); msg = Lang.T("Dội miệng chai rồi!"); Sfx.Play("cluck", .6f, 1.4f); return;
            }
            kq = 0; van.Add(new Van { x = fx, y = fy, vy = -46, san = Mathf.Min(fy + 4, 292), k = k });
            msg = fy > Day[0].y + 11 ? Lang.T("Nhẹ tay quá!") : fy < Day[2].y - 11 ? Lang.T("Lố tay rồi!") : Lang.T("Hụt rồi!"); Sfx.Play("lose", .35f, 1.3f);
        }

        protected override void Paint(Ui u, Canvas32 c) { }

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; nemT += dt; trungT += dt; bool mung = trungT < 1 && kq == 2;
            c.Nen2(Mg.Hinh(Mg.BanNgay ? "vg-nen" : "vg-nen-dem"), 0, 0, Mg.Toi); DayDen(c, 0, 176, 96); DayDen(c, 464, 640, 96);
            // chú giữ trò đứng cạnh bàn, vòng bay thì ngó theo
            TopView.Person(c, "ped-uncle", fly >= 0 ? TopView.RIGHT : TopView.DOWN, 1, 140, 244 - (mung ? Nhun(0) : 0));
            if (trungT < 1.1f && !over && kq >= 0) TopView.Blit(c, Mg.Khung("props/mg/emo-" + (kq == 2 ? "than" : "cham"), 16, (int)(veT * 5) % 2), 140, 184, 2);

            // ---------- ba dãy chai, xa trước gần sau ----------
            for (int d = 2; d >= 0; d--)
            {
                foreach (var v in van) if (Mathf.Abs(v.san - 6 - Day[d].y) < 21 && v.san <= Day[0].y + 24) Vong(c, v);
                foreach (var q in chai)
                {
                    if (q.day != d) continue; int lx = q.lac < .4f ? Mathf.RoundToInt(Mathf.Sin(q.lac * 40) * 2 * (1 - q.lac / .4f)) : 0;
                    TopView.Shadow(c, q.x, q.y - 1, 7); for (int i = 0; i < q.vong.Count; i++) Mg.Dan(c, "vg-vong-s" + q.vong[i], q.x, q.y + 6 - i * 4);
                    Mg.Dan(c, "vg-chai" + q.k, q.x + lx, q.y); for (int i = 0; i < q.vong.Count; i++) Mg.Dan(c, "vg-vong-t" + q.vong[i], q.x, q.y + 6 - i * 4);
                }
                string s = (d + 1) + Lang.T(" điểm"); c.Text(u.F10, s, 162, Day[d].y + 10, Dam, 0); c.Text(u.F10, s, 478, Day[d].y + 10, Dam, 2);
            }
            foreach (var v in van) if (v.san > Day[0].y + 24) Vong(c, v);
            if (mung && trung != null && !over) c.TextOutlined(u.F12, "+" + (trung.day + 1), trung.x, trung.y - 40 - (int)(trungT * 22), Pal.WallYLight);

            // ---------- khách, mình ----------
            foreach (var (k, i, x, y) in Coi) Nguoi(c, k + i, i, x, y, mung || over && tickets >= 3 && xongT < 3 ? Nhun(i + x) : 0);
            if (trungT < 1.1f && !over && kq >= 0) { var e = Mg.Khung("props/mg/emo-" + (kq == 2 ? "tim" : "mo-hoi"), 16, (int)(veT * 5) % 2); TopView.Blit(c, e, 80, 260, 2); TopView.Blit(c, e, 562, 260, 2); }
            float cu = minhX; minhX = Mathf.MoveTowards(minhX, over ? 320 : ax - 17, dt * 150); int mx = Mathf.RoundToInt(minhX); bool di = Mathf.Abs(minhX - cu) > dt * 70;
            if (!over && fly < 0 && cho <= 0) Nham(c);
            if (over) TopView.Person(c, "shipper", TopView.DOWN, 1, mx, CHAN - (tickets >= 3 && xongT < 1.6f ? Nhun(1) : 0));
            else if (di && !de && nemT > .4f) { if (rings > 0) Mg.Dan(c, "vg-vong" + (RINGS - rings), mx + 17, CHAN - 12); TopView.Person(c, "shipper", TopView.UP, (int)(veT * 8) % 2 * 2, mx, CHAN); }
            else
            {
                TopView.Shadow(c, mx, CHAN, 11); int f = de ? 5 : nemT < .1f ? 5 : nemT < .22f ? 6 : nemT < .36f ? 3 : 0;
                if (rings > 0 && nemT > .4f) Mg.Dan(c, "vg-vong" + (RINGS - rings), mx + 17, CHAN - (de ? 36 : 12));
                TopView.Blit(c, Mg.Khung("props/mg/nl-nem", 16, f), mx, CHAN, 2);
            }
            if (fly >= 0) // vòng bay vồng lên rồi rớt xuống bàn
            {
                float x = Mathf.Lerp(minhX + 17, fx, fly), y = Mathf.Lerp(CHAN - 44, fy, fly); TopView.Shadow(c, (int)x, (int)y, 10);
                Mg.Dan(c, "vg-vong" + (RINGS - 1 - rings), x, y + 7 - Mathf.Sin(fly * Mathf.PI) * 58);
            }
            if (over && tickets >= 3) foreach (int x in new[] { 80, mx, 562 }) TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, (int)(veT * 3) % 2), x, 260, 2);

            Mg.Bang(u, title, string.Format(Lang.T("Được {0} điểm"), diem)); for (int i = 0; i < rings; i++) Mg.Dan(c, "vg-vong" + (RINGS - rings + i), 34 + i * 30, 38);
            u.HintBar(msg, Ui.SH - 28);
            if (over && KetThuc(u)) Xong();
            return true;
        }

        void Vong(Canvas32 c, Van v) { TopView.Shadow(c, (int)v.x, (int)v.san, 10); Mg.Dan(c, "vg-vong" + v.k, v.x, v.y + 7); }

        // vạch ngắm từ tay ra dãy xa, chỗ vòng sẽ rớt là một bóng tròn dẹt viền vàng
        void Nham(Canvas32 c)
        {
            if (rings == 0) return; int x = Mathf.RoundToInt(ax); float y = de ? Xa(keo) : GAN;
            for (int q = 262 - (int)(veT * 20) % 10; q > XA + 6; q -= 10) { c.Fill(x - 2, q - 1, 4, 6, Pal.A(Pal.Outline, 120)); c.Fill(x - 1, q, 2, 4, Pal.A(Pal.WallYLight, (byte)(de && q < y ? 110 : 220))); }
            int cy = Mathf.RoundToInt(y);
            for (int j = -7; j <= 7; j++)
            {
                int w = Mathf.RoundToInt(14 * Mathf.Sqrt(1 - j * j / 56f)), v = Mathf.Abs(j) < 5 ? Mathf.RoundToInt(10 * Mathf.Sqrt(1 - j * j / 26f)) : 0;
                c.Fill(x - w, cy + j, 2 * w, 1, Pal.A(Pal.Outline, 90)); c.Fill(x - w, cy + j, w - v, 1, Pal.WallYLight); c.Fill(x + v, cy + j, w - v, 1, Pal.WallYLight);
            }
        }
    }
}
