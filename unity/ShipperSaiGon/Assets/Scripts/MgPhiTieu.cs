// Phi tiêu bong bóng, hình mới: quầy hồng ở hội chợ đêm nhìn 3/4, bong bóng bay từ sau mặt quầy lên khuất sau mái, mình đứng quay lưng phóng phi tiêu.
// Luật chơi ở Fair.cs (BalloonPop). Hình: make_mg_v22.py phi_tieu(). Trúng thì bong bóng nổ, miếng xẹp rớt xuống; hụt thì phi tiêu ghim lại trên vách.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class BalloonPop
    {
        const int CHAN = 324, QUAY = 272; // chân mình, mép trên mặt quầy
        float nemT = 9, trungT = 9, minhX = 320, nemX; int trungTruoc; bool dangBay, trung;
        class Xep { public float x, y, vy, ph, cho = .16f; public int k; }
        readonly List<Xep> xep = new List<Xep>(); readonly List<Vector2Int> ghim = new List<Vector2Int>();
        // khách đứng coi sát quầy: dải hình, chỗ đứng
        static readonly (int k, int x, int y)[] Coi = { (0, 36, 316), (1, 88, 322), (2, 140, 316), (3, 526, 316), (4, 572, 322), (5, 614, 316) };

        protected override bool VeMoi(Ui u, float dt)
        {
            if (!Mg.Co("dp-nen")) return false;
            var c = u.c; nemT += dt; trungT += dt;
            if (fly >= 0 && !dangBay) { nemT = 0; nemX = minhX + 16; }
            if (fly < 0 && dangBay) // phi tiêu vừa tới nơi
            {
                trung = hits > trungTruoc; trungTruoc = hits; trungT = 0; if (!trung) ghim.Add(new Vector2Int((int)fx, (int)fy));
                else { Bal no = null; foreach (var b in bals) if (b.pop > 0 && (no == null || b.pop < no.pop)) no = b; if (no != null) xep.Add(new Xep { x = no.x, y = no.y, vy = -60, ph = no.ph, k = no.k }); }
            }
            dangBay = fly >= 0;

            c.Nen2(Mg.Hinh("dp-nen"), 0, 0, Mg.Toi); DayDen(c, 0, 70, 116); DayDen(c, 570, 640, 116);
            foreach (var g in ghim) if (g.y < 196) { c.Fill(g.x + 2, g.y + 2, 4, 8, Pal.A(Pal.Outline, 70)); Mg.Dan(c, "dp-tieu-xa", g.x, g.y + 12); }
                else { TopView.Shadow(c, g.x, 236, 6); Mg.Dan(c, "dp-tieu-xa", g.x, 238); } // hụt thấp quá thì rớt xuống sàn

            // người bơm bóng cặm cụi bên bình hơi, cô giữ trò ngó theo
            bool mung = trungT < 1 && trung; int nhip = (int)(veT * 3) % 4;
            TopView.Person(c, "ped-duy", TopView.LEFT, 1, 222, 232 + (nhip == 1 ? 2 : 0)); Mg.Dan(c, "dp-xep" + (int)(veT / 3) % 5, 204, 226 - (nhip == 1 ? 2 : 0));
            TopView.Person(c, "ped-thao", fly >= 0 ? TopView.LEFT : TopView.DOWN, 1, 420, 232 - (mung ? Nhun(0) : 0));
            if (trungT < 1.1f && !over) TopView.Blit(c, Mg.Khung(trung ? "props/mg/emo-than" : "props/mg/emo-cham", 16, (int)(veT * 5) % 2), 420, 172, 2);

            // ---------- bong bóng: chỗ nào thấp hơn mặt quầy thì khuất ----------
            if (over) { foreach (var b in bals) if (b.pop > 0) b.pop += dt; else b.y -= b.v * dt; bals.RemoveAll(b => b.y < 40 || b.pop > .25f); } // xong trò rồi thì mấy trái còn lại bay nốt lên
            foreach (var b in bals)
            {
                int x = (int)b.x, y = (int)b.y;
                if (b.pop > 0) { Che(c, "dp-no" + b.k, x, y + 6); continue; }
                for (int j = 0; j < 11 && y + 6 + j * 2 < QUAY + 16; j++) c.Fill(x - 1 + Mathf.RoundToInt(Mathf.Sin(j * .7f + t * 3 + b.ph)) * 2, y + 4 + j * 2, 2, 2, j < 1 ? Pal.Outline : Pal.ConcreteLight);
                Che(c, "dp-tron" + b.k, x, y + 4);
            }
            foreach (var q in xep) { if ((q.cho -= dt) > 0) continue; q.vy = Mathf.Min(q.vy + 420 * dt, 190); q.y += q.vy * dt; Che(c, "dp-xep" + q.k, (int)(q.x + Mathf.Sin(veT * 9 + q.ph) * 4), (int)q.y); }
            xep.RemoveAll(q => q.y > QUAY + 50);
            Mg.Dan(c, "dp-mai", 320, 64); Mg.Dan(c, "dp-quay", 320, 304); DayDen(c, 68, 572, 66);
            for (int i = 0; i < (over || fly >= 0 ? darts : darts - 1); i++) Mg.Dan(c, "dp-tieu", 418 + i * 12, 292); // phi tiêu còn lại để trên quầy, một cây cầm trên tay

            // ---------- khách, rồi tới mình: đi dọc quầy theo chỗ đang nhắm ----------
            foreach (var (k, x, y) in Coi) Nguoi(c, "dp-k" + k, k, x, y, mung || over && tickets >= 3 && xongT < 3 ? Nhun(k) : 0);
            if (trungT < 1.1f && !over) { string e = "props/mg/emo-" + (trung ? "tim" : "mo-hoi"); int f = (int)(veT * 5) % 2; TopView.Blit(c, Mg.Khung(e, 16, f), 88, 266, 2); TopView.Blit(c, Mg.Khung(e, 16, f), 572, 266, 2); }
            float toi = over ? minhX : 320 + (ax - 320) * .35f, cu = minhX; minhX = Mathf.MoveTowards(minhX, toi, dt * 110); int mx = Mathf.RoundToInt(minhX); bool di = Mathf.Abs(minhX - cu) > dt * 60;
            if (over) TopView.Person(c, "shipper", TopView.DOWN, 1, mx, CHAN - (tickets >= 3 && xongT < 1.6f ? Nhun(1) : 0));
            else if (nemT < .4f || !di)
            {
                TopView.Shadow(c, mx, CHAN, 11); int f = nemT < .08f ? 5 : nemT < .2f ? 6 : nemT < .34f ? 3 : 5; if (darts == 0) f = nemT < .34f ? f : 0;
                if (darts > 0 && nemT > .34f) Mg.Dan(c, "dp-tieu", mx + 17, CHAN - 26); TopView.Blit(c, Mg.Khung("props/mg/nl-nem", 16, f), mx, CHAN, 2);
            }
            else { if (darts > 0) Mg.Dan(c, "dp-tieu", mx + 17, CHAN - 8); TopView.Person(c, "shipper", TopView.UP, (int)(veT * 8) % 2 * 2, mx, CHAN); }

            if (fly >= 0) // bay từ tay tới vách, xa thì nhỏ lại
            {
                int x = (int)Mathf.Lerp(nemX, fx, fly), y = (int)(Mathf.Lerp(CHAN - 44, fy, fly) - Mathf.Sin(fly * Mathf.PI) * 18); Mg.Dan(c, fly < .5f ? "dp-tieu" : "dp-tieu-xa", x, y + (fly < .5f ? 24 : 14));
            }
            if (!over) Tam(c, (int)ax, (int)ay);
            else if (tickets >= 3) foreach (int x in new[] { 88, mx, 572 }) TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, (int)(veT * 3) % 2), x, 264, 2);

            Mg.Bang(u, title, Mg.Giay(time), time < 8); string diem = Lang.T("Đã trúng ") + hits + "/" + DARTS;
            c.TextOutlined(u.F10, diem, 20, 24, Pal.WallYLight, 0); u.HintBar(over ? diem : msg, Ui.SH - 30);
            if (over && KetThuc(u)) Xong();
            return true;
        }

        // dán hình nhưng bỏ phần nằm dưới mặt quầy
        static void Che(Canvas32 c, string ten, int x, int day)
        {
            var im = Mg.Hinh(ten); int x0 = x - im.w, y0 = day - im.h * 2;
            for (int j = 0; j < im.h && y0 + j * 2 < QUAY + 16; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; if (p.a > 0) c.Fill(x0 + i * 2, y0 + j * 2, 2, 2, p); }
        }

        // tâm ngắm: bốn vạch trắng viền tối với chấm đỏ
        static void Tam(Canvas32 c, int x, int y)
        {
            foreach (var (col, o) in new[] { (Pal.Outline, 2), (Pal.White, 0) })
            {
                c.Fill(x - 15 - o, y - 1 - o, 8 + 2 * o, 2 + 2 * o, col); c.Fill(x + 7 - o, y - 1 - o, 8 + 2 * o, 2 + 2 * o, col);
                c.Fill(x - 1 - o, y - 15 - o, 2 + 2 * o, 8 + 2 * o, col); c.Fill(x - 1 - o, y + 7 - o, 2 + 2 * o, 8 + 2 * o, col);
            }
            c.Fill(x - 2, y - 2, 4, 4, Pal.Outline); c.Fill(x - 1, y - 1, 2, 2, Pal.RedLight);
        }
    }
}
