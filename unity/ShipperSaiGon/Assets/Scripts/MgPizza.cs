// Bán pizza ven đường, hình mới: xe ba gác pizza đậu trên vỉa hè trước dãy tiệm, bàn chất hộp, khách xếp hàng, bà con đi qua đi lại, hai người ngồi uống trà, chị bán bông.
// Luật chơi ở StreetSell.cs, không đụng tới. Dọn hàng thì xe kéo cửa xuống, bàn che bạt. Khách mua được thì ôm hộp đi về. Gần hết giờ trời sập tối dần. Hình: make_mg_v22.py ban_pizza().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class StreetSell
    {
        static readonly string[] Dang = { "ped-man", "ped-girl", "ped-nonla", "ped-vendor", "ped-my", "ped-duy", "ped-coba", "ped-chunam", "ped-thao", "ped-phuc", "ped-bena", "ped-dinga", "ped-lan", "ped-nhoc", "ped-uncle", "ped-chimai" };
        static byte[] toi;
        readonly HashSet<Ped> mua = new HashSet<Ped>(), gian = new HashSet<Ped>(); // ai ôm hộp về, ai bực bỏ đi (chỉ để vẽ)
        float veT, xongT; bool raoTo;

        static string DangCua(Ped p) => Dang[(p.kind + Mathf.FloorToInt(p.lane * 13.7f) % 4 * 4) % Dang.Length]; // mỗi người giữ một dáng từ đầu tới cuối

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; veT += dt; if (finished) xongT += dt; bool dem = !Mg.BanNgay, thua = finished && !won, bat = thua && warns >= 2; int nhip = (int)(veT * 9), rung = shake > 0 ? nhip % 2 * 4 - 2 : 0;
            if (charging) raoTo = charge > LOUD;
            foreach (var p in peds) if (p.st == P.Leave && !mua.Contains(p) && !gian.Contains(p)) (p.bub == Lang.T("Ngon nha!") ? mua : gian).Add(p);

            c.Nen2(Mg.Hinh("bp-nen"), 0, 0, Mg.Toi);
            for (int k = 0; k < 2; k++) ChaseEscape.Blit2(c, Moto.Frame(k == 0 ? "vehicles/rival-bike" : "vehicles/npc-bike", 2), (int)Mathf.Repeat(veT * (k == 0 ? 150 : 105) + k * 420, SW + 260) - 100, 316 + k * 6, 0);
            if (charging && !finished) Vong(c, RadiusOf(charge), charge > LOUD ? Pal.RedLight : Pal.TealLight, 1);
            if (ring >= 0) Vong(c, ring / .45f * ringR, raoTo ? Pal.RedLight : Pal.White, 1 - ring / .45f);

            // ---------- người với đồ: xếp theo chân ----------
            var ls = new List<(int y, Action ve)>();
            ls.Add((178, () => { TopView.Shadow(c, 498, 172, 11); Dung(c, "ped-rau", TopView.DOWN, 498, 172, 1); }));                                 // chị bán bông
            ls.Add((186, () => { Dung(c, "ped-ongtam", TopView.RIGHT, 528, 190, 0, true); Dung(c, "ped-leu", TopView.LEFT, 578, 190, 3, true); }));      // hai người ngồi uống trà
            ls.Add((196, () => TopView.Blit(c, Mg.Hinh(packed ? "bp-xe1" : "bp-xe0"), 190 + rung, 196, 2)));
            int sx = STALL - 60 + rung, sy = STALLY - 2, nhay = won ? Nay(xongT * 6) : charging && !finished ? nhip % 2 * 2 : 0;
            ls.Add((sy, () => { TopView.Shadow(c, sx, sy, 11); Dung(c, "shipper", bat ? TopView.LEFT : TopView.DOWN, sx, sy - nhay, 0); }));
            ls.Add((STALLY + 3, () => TopView.Blit(c, boxes <= 0 ? Mg.Hinh("bp-ban") : Art.Img("props/mini/" + (packed ? "pizza-tarp" : boxes > 9 ? "pizza-many" : "pizza-few")), STALL + rung, STALLY + 4, 2)));
            if (!packed) ls.Add((STALLY + 8, () => { TopView.Blit(c, Art.Img("props/mini/sign-board"), 60, STALLY + 8, 2); c.Text(u.F10, "Pizza", 57, STALLY - 33, Pal.Red, 1); c.Text(u.F10, PRICE + "K", 57, STALLY - 22, Pal.Outline, 1); }));
            foreach (var p in peds) { var q = p; ls.Add((Mathf.RoundToInt(p.y), () => Nguoi(c, q))); }
            if (copWalking)
            {
                int x = (int)copX; ls.Add((COPY, () => TrucTu(c, x, COPY, 0))); ls.Add((COPY + 9, () => TrucTu(c, x - 40, COPY + 9, 3)));
            }
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();

            float muc = dem ? 1 : Mathf.Clamp01((t - 40) / 20) * .7f; // ban ngày thì hai chục giây cuối trời sập tối
            if (muc > .02f) Mg.Dem(c, toi ??= Mg.Den((74, 72, 60), (140, 88, 62), (10, 44, 46), (171, 44, 50), (222, 56, 44), (280, 60, 44), (190, 100, 70)), muc);

            // ---------- lấy hơi, ai nghe được ----------
            if (charging && !finished)
            {
                float r = RadiusOf(charge); var m = charge > LOUD ? Pal.RedLight : Pal.TealLight;
                foreach (var p in peds) if (CanHear(p, r)) { int x = (int)p.x & ~1, y = ((int)p.y - 62 - nhip % 2 * 2) & ~1; c.Fill(x - 6, y - 4, 12, 8, Pal.Outline); c.Fill(x - 4, y - 6, 8, 12, Pal.Outline); c.Fill(x - 4, y - 2, 8, 4, m); c.Fill(x - 2, y - 4, 4, 8, m); }
                Ui.Pill(c, sx - 42, 122, 84, Ui.PILL_H, charge, m); int v = sx - 42 + Mathf.RoundToInt(84 * LOUD); c.Fill(v - 2, 118, 5, 16, Pal.Outline); c.Fill(v - 1, 119, 3, 14, Pal.Red); // vạch đỏ: quá là trật tự nghe
            }

            // ---------- lời nói, cảm xúc ----------
            var dau = queue[0]; bool hoi = dau != null && dau.st == P.Wait && !finished;
            if (!finished) foreach (var p in peds)
            {
                if (p.st == P.Leave && p.bubT <= 0 && gian.Contains(p) && p.x > 20 && p.x < SW - 20) TopView.Blit(c, Mg.Khung("props/mg/emo-do-mat", 16, nhip / 3 % 2), (int)p.x, (int)p.y - 56, 1);
                if (p.bubT > 0 && p.bub != null) { if (p.bub == "...") TopView.Blit(c, Mg.Khung("props/mg/emo-cham", 16, nhip / 3 % 2), (int)p.x, (int)p.y - 54, 2); else if (ring < 0 || p.st != P.Come) Mg.Loi(u, p.bub, (int)p.x, (int)p.y - (p.st == P.Come && hoi ? 84 : 62), 120); }
            }
            if (ring >= 0) Mg.Loi(u, Lang.T("Pizza đâyyy!"), sx, sy - 62, 120);
            if (hoi)
            {
                int x = (int)dau.x; Mg.Loi(u, Lang.T("Cho ") + dau.want + Lang.T(" hộp"), x, STALLY - 66, 120); float con = Mathf.Clamp01(dau.pat / PATIENCE); Ui.Pill(c, x - 24, STALLY + 6, 48, Ui.PILL_H, con, dau.pat < 2 ? Pal.RedLight : Pal.TealLight);
            }
            if (copWalking && !bat)
            {
                int x = (int)copX; if (copCaught && copX < STALL + 140) TopView.Blit(c, Mg.Khung("props/mg/emo-than", 16, nhip / 2 % 2), x, COPY - 58, 2); else c.TextOutlined(u.F10, Lang.T("Trật tự đô thị"), Mathf.Clamp(x - 20, 50, SW - 50), COPY + 14, Pal.WallYLight);
            }
            if (warnT > 0 && !finished) Mg.Loi(u, Lang.T("LOA: trật tự đô thị sắp tới!"), 10, 282 + nhip / 2 % 2 * 2, 190);
            if (!finished && !charging && ring < 0)
            {
                if (copCaught && copWalking && copX < STALL + 140) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, nhip / 2 % 2), sx, sy - 54, 2);
                else if (warnT > 0) TopView.Blit(c, Mg.Khung("props/mg/emo-than", 16, nhip / 2 % 2), sx, sy - 54, 2);
                else if (packed && copWalking) TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, nhip / 3 % 2), sx, sy - 54, 2);
            }
            if (won) { TopView.Blit(c, Mg.Khung("props/mg/emo-lap-lanh", 16, nhip / 3 % 2), sx, sy - 58, 2); if (xongT > .3f) Mg.Loi(u, Lang.T("Mai bán nữa hông anh?"), 400, STALLY - 66, 170); }
            else if (thua) { TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, nhip / 2 % 2), sx, sy - 56, 2); if (bat && xongT > .3f) Mg.Loi(u, Lang.T("Lại là anh nữa hả?"), (int)copX - 46, COPY - 60, 150, 6, 196); }

            // ---------- bảng gỗ ----------
            Mg.Bang(u, Lang.T("Bán pizza ven đường"), Mg.Giay(LIMIT - t), t > LIMIT - 10); int e = Mg.Thanh(u, 20, 24, Lang.T("Giọng"), 170, voice / 100, voice < V0 ? Pal.RedLight : Pal.OrangeLight);
            string con2 = Lang.T("Còn ") + boxes + Lang.T(" hộp"); c.TextOutlined(u.F10, con2, e + 28, 24, Pal.WallYLight, 0); c.TextOutlined(u.F10, Lang.T("Nhắc nhở ") + warns + "/2", SW - 20, 24, warns > 0 ? Pal.RedLight : Pal.White, 2);
            string s = msg; if (u.F10.Width(s) > SW - 44) { var kh = s.Split(new[] { " · " }, StringSplitOptions.None); s = kh[(int)(veT / 2.5f) % kh.Length]; } // câu dài quá thanh (bản tiếng Anh) thì hiện từng khúc
            u.HintBar(s, SH - 30); if (finished && Mg.TiepTuc(u, SH - 54)) onEnd(won);
        }

        static int Nay(float p) => Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(p)) * 10);

        // người đứng thở (hoặc ngồi), lật khi nhìn trái
        static void Dung(Canvas32 c, string ai, int huong, int x, int y, int pha, bool ngoi = false)
        {
            if (ngoi) { TopView.Blit(c, Art.Img("props/ghe-dau"), x, y - 2, 2); TopView.Sit(c, ai, huong, x, y); return; }
            TopView.Blit(c, Art.Img("anim/" + ai + (huong == TopView.DOWN ? "-idle-down/f" : huong == TopView.UP ? "-idle/f" : "-idle-side/f") + Art.IdleF(6, pha)), x, y, 2, huong == TopView.LEFT);
        }

        void Nguoi(Canvas32 c, Ped p)
        {
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y); string ai = DangCua(p); bool di = p.st != P.Wait && !finished, trai = p.vx < 0; TopView.Shadow(c, x, y, 11);
            if (di) TopView.Blit(c, TopView.Frame(ai, trai ? TopView.LEFT : TopView.RIGHT, (int)(p.anim * 7) & 3), x, y, 2, trai);
            else Dung(c, ai, finished ? x > STALL ? TopView.LEFT : TopView.RIGHT : TopView.LEFT, x, y - (won ? Nay(xongT * 6 + p.lane) : 0), (int)p.lane % 6);
            if (mua.Contains(p)) TopView.Blit(c, Mg.Hinh("bp-hop"), x + (trai ? -10 : 10), y - 10 - (di ? (int)(p.anim * 7) % 2 * 2 : 0), 2);
        }

        void TrucTu(Canvas32 c, int x, int y, int pha)
        {
            TopView.Shadow(c, x, y, 11); TopView.Blit(c, Mg.Khung("props/mg/bp-tt", 16, finished ? Art.IdleF(6, pha) : ((int)(veT * 9) + pha) % 6, finished ? 1 : 0, 32), x, y, 2);
        }

        // tầm nghe: vòng tròn trên mặt vỉa hè, nét đứt chạy vòng, trong tô mờ
        void Vong(Canvas32 c, float r, Color32 m, float ro)
        {
            int cy = STALLY - 14, tren = TOP + 8, duoi = 330; var q = Pal.A(m, (byte)(30 * ro)); for (int y = Mathf.Max(tren, cy - (int)r) & ~1; y < Mathf.Min(duoi, cy + r); y += 2) { int w = (int)Mathf.Sqrt(Mathf.Max(0, r * r - (y - cy) * (y - cy))) & ~1; c.Fill(STALL - w, y, w * 2, 2, q); }
            int n = Mathf.Max(24, (int)(r * Mathf.PI)); var d = Pal.A(m, (byte)(235 * ro)); for (int k = 0; k < n; k++) { if ((k + (int)(veT * 30)) % 12 > 7) continue; float a = k * Mathf.PI * 2 / n; int x = (int)(STALL + Mathf.Cos(a) * r) & ~1, y = (int)(cy + Mathf.Sin(a) * r) & ~1; if (y >= tren && y < duoi) c.Fill(x, y, 4, 4, d); }
        }
    }
}
