// Xếp gạch, hình mới: công trường nhìn 3/4, nhà đang xây với thợ đội nón đứng từng tầng, cần cẩu tháp đưa lớp gạch qua lại, mình với bác thợ cả đứng trên xe nâng, xe nâng cao dần theo chồng gạch. Leo cao thì thấy phố phía sau.
// Luật chơi ở BrickStack.cs, toạ độ giữ y. Nền: make_mg_v22.py gach(), cao hơn khung hình TREN điểm vì camera leo lên.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class BrickStack
    {
        const int TREN = 128, XE_X = 586, XE_Y = 334, MONG = 324; // phần nền nằm trên khung hình lúc đầu; chân xe nâng; mặt đất chỗ gạch rớt
        class Vun { public int kieu; public float x, y, cao, vx, vc, t, song; public bool lat; } // 0 bụi, 1-3 cục gạch văng, 4-5 đống gạch vỡ nằm lại
        readonly List<Vun> vun = new List<Vun>(); readonly HashSet<Bit> daRot = new HashSet<Bit>();
        float veT, xongT, datT = 9, nang; int lopTruoc = 1, bitTruoc; bool hutLop;
        // thợ trên ba tầng nhà đang xây với dưới đất: hình, x, chân, nhìn hướng nào, đi tới đâu (0 là đứng yên)
        static readonly (string ai, int x, int y, int huong, int toi)[] Tho = { ("tho1", 60, 98, TopView.RIGHT, 0), ("tho0", 40, 162, TopView.RIGHT, 150), ("tho2", 146, 228, TopView.RIGHT, 0) };

        void VeMoi(Ui u, float dt, int top, int cy)
        {
            var c = u.c; veT += dt; datT += dt; if (finished) xongT += dt; string dem = Mg.BanNgay ? "" : "-dem"; TheoLuat(dt); bool mung = finished && Done >= WIN;
            nang = Mathf.MoveTowards(nang, Done * H, 60 * dt); int xe = Mathf.RoundToInt(nang / 2) * 2;

            // ---------- phố phía sau hàng rào ----------
            c.Nen2(Mg.Hinh("xg-nen" + dem), 0, TREN - cy, Mg.Toi);
            if (cy > 10)
            {
                Mg.Dao(c, veT, "ped-lan", -30, 670, -34 + cy, 36, 3); Mg.Dao(c, veT, "ped-dinga", 670, -30, -30 + cy, 30, 9);
                Mg.Dan(c, "xg-oto1", 760 - (veT * 70 + 380) % 1300, -8 + cy); Mg.Dan(c, "xg-oto0", (veT * 90 + 420) % 1100 - 120, 14 + cy);
                foreach (var (ai, x) in new[] { ("ped-nhoc", 300), ("ped-coba", 398), ("ped-tit", 494) }) TopView.Person(c, ai, TopView.DOWN, 1, x, 44 + cy - (mung ? Nhay(x) : 0));
            }
            Mg.Dan(c, "xg-san" + dem, 320, 360 + cy);

            // ---------- thợ làm việc ----------
            for (int i = 0; i < Tho.Length; i++) VeTho(c, i, cy, mung);
            VacGach(c, cy);

            // ---------- chồng gạch, từ dưới lên ----------
            TopView.Shadow(c, rows[0].x + rows[0].w / 2, BASE - 1 + cy, rows[0].w / 2 + 4);
            for (int i = 0; i < rows.Count; i++) Lop(c, rows[i].x, BASE - (i + 1) * H + cy, rows[i].w, i);
            if (flash > 0 && rows.Count > 1)
            {
                var (fx, fw) = rows[rows.Count - 1]; int y = BASE - rows.Count * H + cy; c.Fill(fx & ~1, y + H - 2, fw & ~1, 2, perfect ? Pal.WallYLight : Pal.White);
                if (perfect) for (int k = 0; k < 2; k++) TopView.Blit(c, Mg.Khung("props/mg/emo-lap-lanh", 16, (int)(veT * 8) % 2), k == 0 ? fx - 14 : fx + fw + 14, y + 14, 2);
            }
            foreach (var v in vun) if (v.kieu >= 4) VeVun(c, v, cy);
            XucVua(c, cy);
            foreach (var b in bits) if (!daRot.Contains(b)) Lop(c, (int)b.x, (int)b.y + cy, b.w, 0);
            foreach (var v in vun) if (v.kieu < 4) VeVun(c, v, cy);

            // ---------- mình với bác thợ cả trên xe nâng ----------
            VeXe(c, cy, xe, mung);
            int dau = XE_Y - 78 - xe - 52 + cy;
            if (finished) Mg.Loi(u, mung ? Lang.T("Đẹp! Thợ lành nghề đó!") : Lang.T("Thôi, dọn gạch rồi xây lại!"), XE_X + 18, dau, 150);
            else if (datT < 1.1f) TopView.Blit(c, Mg.Khung(perfect ? "props/mg/emo-nhac" : hutLop ? "props/mg/emo-mo-hoi" : "props/mg/emo-cham", 16, (int)(veT * 5) % 2), XE_X + 18, dau, 2);

            // ---------- cần cẩu: giàn ngang trên cao, xe con chạy trên giàn, cáp, móc, lớp gạch ----------
            int gian = -56 + cy; Mg.Dan(c, "xg-can", 320, gian);
            int giua = (curX + cur / 2) & ~1, moc = top - 90 + cy; if (finished) { giua = Mathf.RoundToInt(giua / 2) * 2; moc = Mathf.Max(moc - Mathf.RoundToInt(Mathf.Min(1, xongT) * 20) * 2, gian + 50); }
            c.Fill(giua - 16, gian - 6, 32, 10, Pal.Outline); c.Fill(giua - 14, gian - 4, 28, 6, new Color32(0x6c, 0x6e, 0x85, 255)); c.Fill(giua - 14, gian - 4, 28, 2, new Color32(0x9d, 0xa3, 0xb7, 255));
            c.Fill(giua - 2, gian + 4, 2, Mathf.Max(0, moc - 34 - gian - 4), Pal.Outline); c.Fill(giua + 2, gian + 4, 2, Mathf.Max(0, moc - 34 - gian - 4), Pal.Outline); Mg.Dan(c, "xg-moc", giua, moc);
            if (!finished)
            {
                int y = top - 70 + (drop >= 0 ? (int)Mathf.Min(70, drop) : 0) + cy, x0 = curX & ~1, x1 = (curX + cur) & ~1; Lop(c, curX, y, cur, rows.Count);
                if (drop < 0) // bốn sợi dây với hai đai quấn lớp gạch
                {
                    int lui = Mathf.Min(16, (x1 - x0) / 4); for (int k = 0; k < 2; k++) { int dx = k == 0 ? x0 + lui : x1 - lui - 2; Day(c, giua, moc - 6, dx, y - 8); c.Fill(dx, y - 10, 2, 24, Pal.Outline); }
                }
                else { Day(c, giua, moc - 6, giua - 10, moc + 10); Day(c, giua, moc - 6, giua + 10, moc + 8); } // vừa tuột dây
            }

            // ---------- bảng trên: số lớp, vạch đủ thắng ----------
            string ten = Lang.T("Xếp gạch"); Mg.Bang(u, ten, null, false, 24); int bx = 20 + u.F12.Width(ten) + 18, cuoi = Mg.Thanh(u, bx, 10, Done + "/" + MAX, 180, Done / (float)MAX, Done >= WIN ? Pal.LeafLight : Pal.Orange);
            int vach = cuoi - 180 + 180 * WIN / MAX; c.Fill(vach - 1, 10, 3, 14, Pal.Outline); c.Fill(vach, 11, 1, 12, Pal.WallYLight);
            if (!ArcadeScreen.Playing) c.TextOutlined(u.F12, "+" + Data.K(Done * 10000), Ui.SW - 22, 8, Pal.WallYLight, 2);
            u.HintBar(finished ? msg + " · " + Lang.T("Xếp được ") + Done + Lang.T(" lớp") : msg, Ui.SH - 26);
            if (finished && Mg.TiepTuc(u, Ui.SH - 54)) onEnd(Done >= WIN, Done);
        }

        int Nhay(int i) => Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(veT * 9 + i * 1.3f)) * (xongT < 5 ? 3 : 0)) * 2;

        // coi luật vừa làm gì để rắc bụi, gạch vụn
        void TheoLuat(float dt)
        {
            foreach (var v in vun)
            {
                if (v.kieu >= 4) continue; v.t += dt; v.x += v.vx * dt; if (v.kieu == 0) continue;
                v.cao += v.vc * dt; v.vc -= 420 * dt; if (v.cao < 0) { v.cao = 0; v.vc = v.vc < -60 ? -v.vc * .4f : 0; v.vx *= .5f; }
            }
            vun.RemoveAll(v => v.kieu < 4 && v.t > v.song);
            if (rows.Count > lopTruoc) // lớp mới vừa đáp xuống
            {
                var (x, w) = rows[rows.Count - 1]; datT = 0; hutLop = bits.Count > bitTruoc; float y = BASE - Done * H;
                for (int i = 0; i < 4; i++) vun.Add(new Vun { x = i < 2 ? x : x + w, y = y - i % 2 * 5, vx = (i < 2 ? -1 : 1) * (18 + i % 2 * 20), song = .4f });
            }
            lopTruoc = rows.Count; bitTruoc = bits.Count;
            foreach (var b in bits)
            {
                if (b.y < MONG - H || !daRot.Add(b)) continue; int n = Mathf.Max(1, Mathf.RoundToInt(b.w / 30f)); // chạm đất thì bể ra
                for (int i = 0; i < n; i++) { float x = b.x + b.w * (i + .5f) / n; vun.Add(new Vun { kieu = 4 + (i + daRot.Count) % 2, x = x, y = MONG + 2 + (i * 5 + daRot.Count * 3) % 9, lat = i % 3 == 1 }); }
                for (int i = 0; i < n * 3 + 2; i++) vun.Add(new Vun { kieu = 1 + i % 3, x = b.x + b.w * (i + .5f) / (n * 3 + 2), y = MONG + i % 4 * 3, cao = 4, vx = Mathf.Sin(i * 2.4f) * 70, vc = 70 + i % 3 * 35, song = 1.2f + i % 3 * .3f });
                for (int i = 0; i < n + 2; i++) vun.Add(new Vun { x = b.x + b.w * i / (n + 1f), y = MONG + 4, vx = Mathf.Cos(i * 2.1f) * 30, song = .5f });
                if (!finished) Sfx.Play("crash", .25f);
            }
            var dong = vun.FindAll(v => v.kieu >= 4); if (dong.Count > 14) vun.Remove(dong[0]);
        }

        static readonly Color32 Bui = new Color32(222, 196, 150, 255), BuiT = new Color32(150, 116, 76, 255);
        static void VeVun(Canvas32 c, Vun v, int cy)
        {
            int x = Mathf.RoundToInt(v.x / 2) * 2, y = Mathf.RoundToInt((v.y - v.cao) / 2) * 2 + cy;
            if (v.kieu >= 4) { Mg.Dan(c, "xg-vo" + (v.kieu - 4), x, y, v.lat); return; }
            float k = v.t / v.song; if (v.kieu > 0) { if (k < .8f || (int)(v.t * 20) % 2 == 0) Mg.Dan(c, "xg-cuc" + (v.kieu - 1), x, y); return; }
            int r = k < .35f ? 4 : k < .75f ? 6 : 4; y -= Mathf.RoundToInt(k * 5) * 2; c.Fill(x - r / 2, y - r, r, r + 2, BuiT); c.Fill(x - r / 2 - 2, y - r + 2, r + 4, r - 2, BuiT); c.Fill(x - r / 2, y - r + (k > .75f ? 2 : 0), r, r - 1, Bui);
        }

        // một lớp gạch: mặt trước cao H điểm có viền, mặt trên lùi ra sau 12 điểm. Hàng so le theo số lớp
        static void Lop(Canvas32 c, int x, int y, int w, int seed)
        {
            int x0 = x & ~1, n = Mathf.Max(1, ((x + w) & ~1) - x0 >> 1), lech = seed * 5 % 8; y &= ~1; if (y > Ui.SH || y + H < 0) return;
            var tr = Mg.Hinh("xg-lop"); var mt = Mg.Hinh("xg-mat"); c.Fill(x0 - 2, y - 14, n * 2 + 4, H + 14, Pal.Outline);
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < mt.h; j++) c.Fill(x0 + i * 2, y - 12 + j * 2, 2, 2, mt.px[j * mt.w + (i + lech) % 88]);
                for (int j = 0; j < tr.h; j++) c.Fill(x0 + i * 2, y + j * 2, 2, 2, tr.px[j * tr.w + (i + lech) % 88]);
            }
        }

        static void Day(Canvas32 c, int x0, int y0, int x1, int y1)
        {
            int n = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) / 2); for (int i = 0; i <= n; i++) c.Fill(Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n) / 2) * 2, Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n) / 2) * 2, 2, 2, Pal.Outline);
        }

        // thợ đội nón: dải 10 khung, 0-3 bước đi, 4-9 đứng thở
        void Non(Canvas32 c, string ai, int huong, bool di, int x, int chan, int lech = 0, bool bong = true)
        {
            if (bong) TopView.Shadow(c, x, chan, 11); int f = di ? (int)(veT * 7 + lech) % 4 : 4 + (int)(veT * 6 + lech) % 6;
            TopView.Blit(c, Mg.Khung("props/mg/xg-" + ai + (huong == TopView.UP ? "-up" : huong == TopView.DOWN ? "-down" : "-side"), 16, f), x, chan, 2, huong == TopView.LEFT);
        }

        void VeTho(Canvas32 c, int i, int cy, bool mung)
        {
            var t = Tho[i]; int x = t.x, huong = t.huong; bool di = false;
            if (t.toi != 0 && !finished) { float dai = (t.toi - t.x) / 26f, k = (veT + i) % (dai * 2 + 5); bool ve = k > dai + 3; di = k < dai || ve && k < dai * 2 + 3; x = Mathf.RoundToInt(Mathf.Lerp(t.x, t.toi, ve ? 1 - (k - dai - 3) / dai : k / dai)); huong = di ? ve ? TopView.LEFT : TopView.RIGHT : TopView.DOWN; }
            if (finished) huong = TopView.DOWN; int y = t.y + cy - (mung ? Nhay(i) : 0); Non(c, t.ai, huong, di, x, y, i * 2);
            if (finished && !mung && i == 1) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, (int)(veT * 4) % 2), x, y - 52, 2);
        }

        // một người ôm gạch đi từ cổng vô chỗ để gạch rồi quay ra tay không
        void VacGach(Canvas32 c, int cy)
        {
            const float DAI = 7; float k = (veT + 2) % (DAI * 2); bool ve = k > DAI; float q = ve ? 2 - k / DAI : k / DAI; int x = Mathf.RoundToInt(Mathf.Lerp(230, 424, q)), y = 148 + cy;
            Non(c, "tho1", ve ? TopView.LEFT : TopView.RIGHT, true, x, y, 1); if (!ve) TopView.Blit(c, Mg.Hinh("xg-vo0"), x + 12, y - 10 - (int)(veT * 7) % 2 * 2, 2);
        }

        // một người trộn vữa bên trái móng
        void XucVua(Canvas32 c, int cy)
        {
            int nhip = (int)(veT * 3) % 4, x = 168, y = 332 + cy; if (y > Ui.SH + 50) return; Mg.Dan(c, "xg-xo", x + 34, y + 2); Non(c, "tho2", finished ? TopView.DOWN : TopView.RIGHT, false, x, y, 3);
            if (!finished) Mg.Dan(c, "xg-xeng", x + 24, y - 6 - (nhip == 1 ? 4 : nhip == 2 ? 8 : 0), true);
        }

        // xe nâng: đế dưới đất, khung chữ X kéo dài, giỏ có mình với bác thợ cả
        void VeXe(Canvas32 c, int cy, int cao, bool mung)
        {
            int de = XE_Y + cy, day = de - 38 - cao; TopView.Shadow(c, XE_X, de - 2, 46); for (int y = de - 40; y > day - 10; y -= 28) Mg.Dan(c, "xg-cheo", XE_X, y); Mg.Dan(c, "xg-de", XE_X, de);
            var gio = Mg.Hinh("xg-gio"); Mg.Dan(c, "xg-gio", XE_X, day); int chan = day - 28, nhay = mung ? Nhay(2) : 0;
            Non(c, "cai", finished ? TopView.DOWN : TopView.LEFT, false, XE_X + 18, chan - (mung ? Nhay(5) : 0), 2, false);
            TopView.Blit(c, Art.Img(finished ? "anim/shipper-idle-down/f" + (int)(veT * 6) % 6 : "anim/shipper-idle-side/f" + (int)(veT * 6) % 6), XE_X - 18, chan - nhay, 2, !finished);
            int x0 = XE_X - gio.w; for (int j = 19; j < gio.h; j++) for (int i = 0; i < gio.w; i++) { var p = gio.px[j * gio.w + i]; if (p.a != 0) c.Fill(x0 + i * 2, day - (gio.h - j) * 2, 2, 2, p); } // thành giỏ phía trước che chân
        }
    }
}
