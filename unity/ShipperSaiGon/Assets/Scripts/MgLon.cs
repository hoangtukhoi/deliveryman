// Ném lon, hình mới: hội chợ đêm nhìn 3/4, mình đứng quay lưng trước quầy xanh, lon chồng trên bàn, cô giữ trò đứng cạnh, hai bên bà con đứng coi.
// Luật chơi ở Fair.cs (CanToss). Hình: make_mg_v22.py nem_lon(). Lon rớt xuống sàn quầy thì nằm lại đó tới hết lượt.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class CanToss
    {
        const int CHAN = 324, SAN = 262; // chân mình, sàn trong quầy phía trước bàn
        float nemT = 9, trungT = 9, bx, by, bvx, bvy; int phaTruoc, ngaTruoc, vuaNga; bool truocBan;
        class Rot { public float x, y; public bool nam, sau; }
        readonly Dictionary<Can, Rot> rot = new Dictionary<Can, Rot>();
        // khách đứng coi sát quầy: dải hình, chỗ đứng
        static readonly (int k, int x, int y)[] Coi = { (2, 34, 312), (0, 82, 320), (1, 126, 314), (3, 518, 312), (5, 560, 320), (4, 606, 314) };
        static readonly (int k, int x, int y)[] Xa = { (6, 62, 214), (7, 102, 218), (8, 546, 216), (9, 590, 212) };
        static readonly Color32 vach = new Color32(46, 40, 52, 255);

        protected override bool VeMoi(Ui u, float dt)
        {
            if (!Mg.Co("nl-nen")) return false;
            var c = u.c; nemT += dt; trungT += dt;
            if (phase == 2 && phaTruoc != 2) nemT = 0;
            if (phase == 3 && phaTruoc == 2) // banh vừa tới nơi: trúng thì dội ra, nhẹ quá thì đập cạnh bàn, mạnh quá thì đập vách rồi rớt sau bàn
            {
                vuaNga = Down - ngaTruoc; ngaTruoc = Down; trungT = 0; bx = aim; by = HitY; truocBan = by > SHELF - 6 || vuaNga > 0;
                bvx = (aim >= 320 ? 1 : -1) * (vuaNga > 0 ? 70 : 40); bvy = truocBan ? -90 : -40;
            }
            phaTruoc = phase;

            c.Nen2(Mg.Hinh("nl-nen"), 0, 0, Mg.Toi);
            foreach (var (k, x, y) in Xa) Nguoi(c, "nl-k" + k, k, x, y, 0);
            DayDen(c, 0, 168, 108); DayDen(c, 472, 640, 108);

            // cô giữ trò: thường đứng ngó ra, banh bay thì ngó theo, ngã lon thì nhún
            bool mung = trungT < 1.2f && vuaNga > 0; int coY = 250 - (mung ? Nhun(0) : 0);
            TopView.Person(c, "ped-thao", phase == 2 || trungT < .5f ? TopView.RIGHT : TopView.DOWN, 1, 200, coY);

            // ---------- lon với banh ----------
            foreach (var k in cans) if (k.down) VeRot(c, k, true, dt);
            if (phase == 3 && !truocBan) Banh(c, dt);
            Mg.Dan(c, "nl-ban", 320, 248);
            if (phase < 2 && !over) { int x = (int)(phase == 0 ? AimX : aim); c.Fill(x - 9, SHELF - 3, 18, 2, Pal.A(Pal.Outline, 90)); c.Fill(x - 6, SHELF - 5, 12, 6, Pal.A(Pal.Outline, 60)); } // bóng chỉ hướng trên mặt bàn
            foreach (var k in cans) if (!k.down && k.row == 0) TopView.Shadow(c, (int)k.x, (int)k.y - 1, 12);
            foreach (var k in cans) if (!k.down) Mg.Dan(c, "nl-lon", k.x, k.y); // hàng dưới trước, hàng trên đè lên miệng lon
            foreach (var k in cans) if (k.down) VeRot(c, k, false, dt);
            if (phase == 3 && truocBan) Banh(c, dt);
            if (phase == 2)
            {
                float y = Mathf.Lerp(CHAN - 46, HitY, fly) - Mathf.Sin(fly * Mathf.PI) * 60; int x = (int)Mathf.Lerp(338, aim, fly);
                Mg.Dan(c, fly < .55f ? "nl-banh" : "nl-banh-xa", x, y + (fly < .55f ? 8 : 6));
            }
            if (phase < 2 && !over)
            {
                int x = (int)(phase == 0 ? AimX : aim); // vạch ngắm
                for (int y = 132 + (phase == 0 ? (int)(veT * 20) % 10 : 0); y < SHELF - 6; y += 10) { c.Fill(x - 2, y - 1, 4, 6, Pal.A(Pal.Outline, 150)); c.Fill(x - 1, y, 2, 4, Pal.WallYLight); }
                Ui.Arrow(c, x, 112 + (phase == 0 ? 0 : (int)(veT * 6) % 2 * 2), false);
            }
            if (trungT < .22f && vuaNga > 0) TopView.Blit(c, Mg.Khung("fx/fx-splash/sheet", 24, 0), (int)aim, (int)HitY + 20, 2);
            Mg.Dan(c, "nl-mai", 320, 64); Mg.Dan(c, "nl-quay", 320, 304); DayDen(c, 176, 464, 66);
            for (int i = 0; i < (phase < 2 && !over ? balls - 1 : balls); i++) Mg.Dan(c, "nl-banh", 382 + i * 20, 284); // banh còn lại để trên quầy, một trái đang cầm trên tay

            // ---------- khách đứng coi, rồi tới mình ----------
            foreach (var (k, x, y) in Coi) Nguoi(c, "nl-k" + k, k, x, y, mung || over && tickets >= 3 && xongT < 3 ? Nhun(k) : 0);
            if (over) TopView.Person(c, "shipper", TopView.DOWN, 1, 320, CHAN - (tickets >= 3 && xongT < 1.6f ? Nhun(1) : 0));
            else
            {
                TopView.Shadow(c, 320, CHAN, 11); int f = phase == 1 ? 5 : nemT < .1f ? 5 : nemT < .22f ? 6 : nemT < .36f ? 3 : 0;
                if (phase == 1) Mg.Dan(c, "nl-banh", 337, CHAN - 32); // giơ banh lên lấy đà
                TopView.Blit(c, Mg.Khung("props/mg/nl-nem", 16, f), 320, CHAN, 2);
                if (phase == 0) Mg.Dan(c, "nl-banh", 337, CHAN - 10);
            }
            if (trungT < 1.3f && !over)
            {
                string e = vuaNga >= 3 ? "tim" : vuaNga > 0 ? "than" : "mo-hoi"; int f = (int)(veT * 5) % 2;
                TopView.Blit(c, Mg.Khung("props/mg/emo-" + e, 16, f), 82, 262, 2); TopView.Blit(c, Mg.Khung("props/mg/emo-" + e, 16, f), 606, 256, 2);
                TopView.Blit(c, Mg.Khung(vuaNga > 0 ? "props/mg/emo-than" : "props/mg/emo-cham", 16, f), 200, 190, 2);
            }
            if (over && tickets >= 3) foreach (int x in new[] { 82, 320, 560 }) TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, (int)(veT * 3) % 2), x, x == 320 ? CHAN - 60 : 262, 2);

            Mg.Bang(u, title, Lang.T("Ngã ") + Down + Lang.T("/6 lon")); Luc(u);
            u.HintBar(msg, Ui.SH - 30);
            if (over && KetThuc(u)) Xong();
            return true;
        }

        // lon ngã: đang bay thì lộn, tới sàn thì nằm; cứ ba cái có một cái rớt ra sau bàn
        void VeRot(Canvas32 c, Can k, bool sau, float dt)
        {
            if (!rot.TryGetValue(k, out var r)) rot[k] = r = new Rot { sau = (k.row * 2 + k.col) % 3 == 1 };
            if (r.sau != sau) return; int so = k.row * 3 + k.col;
            if (!r.nam) { r.x = Mathf.Clamp(k.x, 200, 440); r.y = k.y; if (r.y >= SAN + so % 3 * 4) { r.nam = true; r.y = SAN + so % 3 * 4; } }
            if (r.sau && k.y > SHELF + 6) return; // khuất sau bàn
            if (r.nam) { TopView.Shadow(c, (int)r.x, (int)r.y - 1, 15); Mg.Dan(c, "nl-lon-nam", r.x, r.y, so % 2 == 0); return; }
            int q = (int)(veT * 14 + so) % 4; Mg.Dan(c, q == 0 ? "nl-lon-lech" : q == 1 ? "nl-lon-bay" : q == 2 ? "nl-lon-nam" : "nl-lon-bay", r.x, r.y, (q == 3) != k.vx < 0);
        }

        void Banh(Canvas32 c, float dt)
        {
            bvy += 620 * dt; bx += bvx * dt; by += bvy * dt;
            if (truocBan) { if (by > SAN + 4) { by = SAN + 4; bvy *= -.45f; bvx *= .7f; } } else if (by > SHELF - 4) return;
            Mg.Dan(c, "nl-banh-xa", Mathf.Clamp(bx, 190, 450), by + 6);
        }

        // thanh lực trên bảng gỗ: cam là tạm, xanh là vừa, kim trắng chạy qua lại
        void Luc(Ui u)
        {
            var c = u.c; string s = Lang.T("Lực"); c.TextOutlined(u.F10, s, 20, 24, Pal.White, 0); int x = 20 + u.F10.Width(s) + 7, y = 27, w = 240, h = Ui.PILL_H;
            Ui.Pill(c, x, y, w, h, 0, vach); int a = x + (int)(w * .32f), b = x + (int)(w * .42f), d = x + (int)(w * .62f), e = x + (int)(w * .74f);
            c.Fill(a, y + 1, e - a, h - 2, Pal.Orange); c.Fill(a, y + 1, e - a, 2, Pal.OrangeLight); c.Fill(b, y + 1, d - b, h - 2, Pal.Leaf); c.Fill(b, y + 1, d - b, 3, Pal.LeafLight);
            if (phase == 0) return; int k = x + (int)((w - 4) * (phase == 1 ? Pow : power)); c.Fill(k - 1, y - 4, 6, h + 8, Pal.Outline); c.Fill(k, y - 3, 4, h + 6, Pal.White);
        }
    }
}
