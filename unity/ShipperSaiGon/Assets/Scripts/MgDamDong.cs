// Len qua đám đông 66B, hình mới: cả con hẻm nhìn 3/4, trên là dãy quán với sân khấu nhỏ và góc quay phim, cuối hẻm là sân nhà 66B đang đãi khách.
// Luật chơi ở CrowdWeave.cs, không đụng tới. Mọi thứ tính theo mặt đất: chân người ở (x, y + 20), quạt sáng ống kính nằm dưới đất, chân mình lọt vô là bị quay. Hình: make_mg_v22.py dam_dong().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class CrowdWeave
    {
        const int CHAN = 20, DAT0 = 100, DAT1 = 316, NENY = 60, NENW = 1692, CUAX = 1570, CUAY = 196; // chân thấp hơn tâm người bao nhiêu; mặt đường từ đâu tới đâu; hình nền lệch lên; chỗ cửa nhà 66B
        float veT, xongT, nhinY = -1; int cx0, cy0; Vector2 luc; readonly List<(Ped p, Vector2 tu, Vector2 toi)> vay = new List<(Ped, Vector2, Vector2)>();
        static readonly string[] Quay = { "ped-man", "ped-phuc", "ped-my", "ped-thao", "ped-ut", "ped-girl" }, San = { "ped-long", "ped-duy", "ped-dinga" },
            Khach = { "ped-coba", "ped-uncle", "ped-nonla", "ped-rau", "ped-sau", "ped-girl", "ped-vendor", "ped-leu", "ped-thao", "ped-chunam", "ped-my", "ped-bena", "ped-man", "ped-ut" };
        // người trên lề, tính theo điểm của hình nền: đứng giơ điện thoại quay; ngồi ăn (1 quay phải, 2 quay trái); đứng mua kem quay lưng
        static readonly (int x, int y, string ai)[] GioMay = { (62, 78, "my"), (164, 79, "duy"), (222, 78, "thao"), (238, 79, "long"), (326, 79, "uncle"), (371, 79, "girl"), (393, 79, "ut"), (408, 79, "phuc"), (440, 79, "dinga"), (548, 79, "coba"), (622, 79, "man"), (716, 79, "chunam"), (764, 152, "leu"), (834, 172, "sau") };
        static readonly (int x, int y, int k, string ai)[] Ngoi = { (124, 78, 1, "ped-uncle"), (152, 78, 2, "ped-nonla"), (268, 78, 1, "ped-girl"), (296, 78, 2, "ped-man"), (486, 78, 1, "ped-chunam"), (514, 78, 2, "ped-coba"), (770, 177, 1, "ped-rau"), (818, 177, 2, "ped-thao") };
        static readonly (string h, int cach)[] Chan = { ("xe", 26), ("ban", 42), ("thung", 28), ("rao", 26), ("loa", 40), ("bien", 26) }; // mỗi dãy chắn một kiểu đồ, cách nhau bao nhiêu

        static int So(Ped p) => (int)(p.phase * 997);
        static string Ai(Ped p) => p.hunter ? San[So(p) % San.Length] : p.cam ? Quay[So(p) % Quay.Length] : Khach[So(p) % Khach.Length];
        int GX(float x) => Mathf.RoundToInt(x) - cx0;
        int GY(float y) => Mathf.RoundToInt(y) + cy0;
        void DanNen(Canvas32 c, Img im, int x, int y, bool lat = false) => TopView.Blit(c, im, x * 2 - cx0, y * 2 - NENY + cy0, 2, lat); // món tính theo điểm của hình nền
        static bool Thay(int sx, int nua) => sx > -nua && sx < Ui.SW + nua;

        // người, pha thở nhún theo từng người chứ không theo chỗ đứng (màn cuộn thì TopView.Person bị giật khung)
        static Img Nguoi(string ai, int huong, int fr, int pha)
        {
            string sau = huong == TopView.UP ? "" : huong == TopView.DOWN ? "-down" : "-side";
            return Art.Img("anim/" + ai + (fr == 1 ? "-idle" : "-walk") + (sau == "" && ai == "shipper" ? "-cycle" : sau) + "/f" + (fr == 1 ? Art.IdleF(6, pha % 6) : fr));
        }
        static void VeNguoi(Canvas32 c, string ai, int huong, int fr, int x, int chan, int pha) { TopView.Shadow(c, x, chan, 11); TopView.Blit(c, Nguoi(ai, huong, fr, pha), x, chan, 2, huong == TopView.LEFT); }

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; veT += dt; if (finished) { if (xongT == 0) Xong(); xongT += dt; }
            // ---------- khung nhìn: ngang theo mình như cũ, dọc nhích lên khi mình đi sát dãy nhà để thấy được mặt tiền ----------
            float mx = px, my = py; int huong = face; bool di = moving && !finished;
            if (finished && won) { float k = Mathf.Clamp01(xongT / Mathf.Max(.2f, Vector2.Distance(luc, new Vector2(CUAX, CUAY - CHAN)) / 95)); mx = Mathf.Lerp(luc.x, CUAX, k); my = Mathf.Lerp(luc.y, CUAY - CHAN, k); di = k < 1; huong = TopView.RIGHT; }
            float muon = Mathf.Lerp(58, 10, Mathf.InverseLerp(TOP + 30, BOT - 50, my)); nhinY = nhinY < 0 ? muon : Mathf.Lerp(nhinY, muon, 1 - Mathf.Exp(-dt * 5));
            cx0 = Mathf.Clamp((int)mx - 250, 0, NENW - SW); cy0 = Mathf.RoundToInt(nhinY); camX = cx0; bool dem = !Mg.BanNgay;
            c.Nen2(Mg.Hinh("dd-nen"), cx0, NENY - cy0, Mg.Toi); if (dem) MoDem(mx, my);

            // ---------- trên lề: sân khấu, khách ngồi ăn, người đứng quay ----------
            int nhip = (int)(veT * 8);
            if (Thay(405 * 2 - cx0, 150))
            {
                if (dem) DanNen(c, Mg.Khung("props/mg/dd-laser", 116, nhip % 20), 405, 44);
                DanNen(c, Mg.Khung("props/mg/dd-dj", 44, nhip % 12), 405, 47); DanNen(c, Mg.Khung("props/mg/dd-trong", 16, nhip % 12), 441, 50); DanNen(c, Mg.Khung("props/mg/dd-dan", 21, nhip % 12), 368, 50);
                DanNen(c, Mg.Khung("props/mg/dd-ca1", 15, nhip % 6), 390, 57); DanNen(c, Mg.Khung("props/mg/dd-ca2", 16, (nhip + 3) % 6), 423, 57);
                TopView.Blit(c, Mg.Khung("props/mg/emo-nhac", 16, (int)(veT * 3) % 2), GX(441 * 2), GY(-24), 2);
            }
            for (int i = 0; i < Ngoi.Length; i++)
            {
                var n = Ngoi[i]; int x = n.x * 2 - cx0; if (n.y > 100 || !Thay(x, 40)) continue;
                TopView.Blit(c, Art.Img("anim/" + n.ai + "-sit-side/f" + Art.IdleF(6, i % 6)), x, n.y * 2 - NENY + cy0, 2, n.k == 2);
            }
            foreach (int x in new[] { 586, 602 }) if (Thay(x * 2 - cx0, 40)) VeNguoi(c, x == 586 ? "ped-be" : "ped-nhoc", TopView.UP, 1, x * 2 - cx0, 78 * 2 - NENY + cy0, x);

            // ---------- quạt sáng ống kính nằm trên mặt đường ----------
            if (swarmT <= 0 && !finished) foreach (var p in peds) if (p.cam && OnScreen(p, RANGE)) Quat(c, p, dem);
            if (!finished && Thay(DOORX - cx0, 60)) for (int k = 0; k < 2; k++) Ui.ExitArrow(c, GX(DOORX - 30 + k * 26), GY(DOORY + CHAN), 3, 1);

            // ---------- đồ chắn, máy quay, người: xếp theo chân ----------
            var ls = new List<(float y, Action ve)>(); for (int i = 0; i < WALLS; i++) XepChan(ls, c, i);
            foreach (var g in GioMay)
            {
                int x = g.x * 2 - cx0, i = g.x; var q = g; if (!Thay(x, 40)) continue;
                ls.Add((g.y * 2 - NENY, () => { int y = q.y * 2 - NENY + cy0; TopView.Shadow(c, x, y, 11); TopView.Blit(c, Mg.Khung("anim/gs/" + q.ai, 16, (int)(veT * 6 + i) % 6, 1, 32), x, y, 2); if ((nhip + i) % 23 == 0) Loe(c, x + 4, y - 15); }));
            }
            for (int i = 6; i < Ngoi.Length; i++) { var n = Ngoi[i]; int x = n.x * 2 - cx0, j = i; if (Thay(x, 40)) ls.Add((n.y * 2 - NENY, () => TopView.Blit(c, Art.Img("anim/" + n.ai + "-sit-side/f" + Art.IdleF(6, j % 6)), x, n.y * 2 - NENY + cy0, 2, n.k == 2))); }
            int chuX = GX(CUAX + 44); if (Thay(chuX, 40)) ls.Add((CUAY + 1, () =>
            {
                bool nhan = finished && won && !di; VeNguoi(c, "ped-coba", finished && won ? TopView.LEFT : TopView.DOWN, 1, chuX, GY(CUAY + 1), 2); if (nhan) TopView.Blit(c, Mg.Hinh("dd-hop"), chuX - 20, GY(CUAY - 6), 2);
            }));
            foreach (var o in vay) { float k = Mathf.Clamp01(xongT * 1.6f); var q = Vector2.Lerp(o.tu, o.toi, k); o.p.x = q.x; o.p.y = q.y; if (k >= 1) o.p.face = FaceOf(px - q.x, py - q.y); }
            foreach (var p in peds) if (OnScreen(p, 60)) { var q = p; ls.Add((p.y + CHAN, () => VeQuan(c, q))); if (p.cam && !p.hunter) ls.Add((p.y + CHAN + Mathf.Sin(p.ang) * 14, () => VeMay(c, q))); }
            ls.Add((my + CHAN, () => VeMinh(c, GX(mx), GY(my + CHAN), huong, di)));
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();

            // máy bay quay phim lượn trên nóc sân nhà 66B
            int bx = GX(1600 + Mathf.Sin(veT * .7f) * 60), by = GY(40 + Mathf.Sin(veT * 1.3f) * 8); if (Thay(bx, 40)) TopView.Blit(c, Mg.Khung("props/mg/dd-bay", 36, nhip % 3), bx, by, 2);
            if (dem) PhuDem(c); BangTen(u);

            // ---------- lời nói, dấu hiệu trên đầu ----------
            int dau = GY(my + CHAN) - 54; var keu = new List<Ped>(); bool xum = swarmT > 0 || vay.Count > 0 && xongT > .5f;
            foreach (var p in peds)
            {
                if (!OnScreen(p, 30)) continue; int x = GX(p.x), y = GY(p.y + CHAN) - 50;
                if (xum) { if (Dist(p.x, p.y, px, py) < 150) keu.Add(p); continue; }
                if (finished) continue;
                if (p.bubT > 0 && p.bub != null) Mg.Loi(u, p.bub, x, y, 130);
                else if (p.hunter)
                {
                    string ten = p.chasing ? "!!" : Lang.T("săn shipper"); int rong = u.F10.Width(ten) + 8; if (!p.chasing) c.Fill(x - rong / 2, y - 10, rong, 14, Pal.A(Pal.Outline, 190)); // lót nền tối, không thì chữ chìm vô máy quay phía sau
                    c.TextOutlined(u.F10, ten, x, y - 10, p.chasing ? Pal.RedLight : Pal.WallYLight);
                }
            }
            if (finished && won && !di) Mg.Loi(u, Lang.T("Vô ăn cơm đã con!"), chuX, dau, 150);
            else if (swarmT > 0 || finished && !won) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, (int)(veT * 5) % 2), GX(mx), dau, 2);
            if (xum) for (int i = 0; i < 2 && i < keu.Count; i++) // cả đám la cùng lúc thì chỉ hiện hai câu, mỗi bên giọt mồ hôi một câu
            {
                int x = GX(mx), trai = i == 0 ? 6 : x + 19, phai1 = i == 0 ? x - 19 : Ui.SW - 6; string cau = Shouts[(So(keu[0]) % Shouts.Length + i * 2) % Shouts.Length];
                if (phai1 - trai >= Mathf.Min(150, u.F10.Width(cau)) + 16) Mg.Loi(u, cau, x + (i == 0 ? -40 : 40), dau - 4, 150, trai, phai1); // đứng sát mép màn hình thì bên đó hết chỗ, bỏ câu đó chớ đừng chồng lên câu kia
            }
            else if (duck && !finished) c.TextOutlined(u.F10, Lang.T("(cúi đầu)"), GX(mx), dau - 6, Pal.TealLight);

            // ---------- bảng gỗ: giờ, thanh lên hình, số lần bị vây, quãng đường có vạch từng khe ----------
            float con = LIMIT - t; Mg.Bang(u, Lang.T("Len qua đám đông"), Mg.Giay(con), con < 10);
            int m = Mg.Thanh(u, 20, 24, Lang.T("Lên hình"), 130, expo / 100f, expo > 70 ? Pal.RedLight : Pal.OrangeLight);
            string sv = Lang.T("Bị vây ") + swarms + "/" + MAX_SWARM; c.TextOutlined(u.F10, sv, m + 24, 24, swarms > 0 ? Pal.WallYLight : Pal.White, 0); m += 24 + u.F10.Width(sv);
            string sc = Lang.T("Cổng 66B"); int w = SW - 20 - (m + 24 + u.F10.Width(sc) + 7); int phai = Mg.Thanh(u, m + 24, 24, sc, w, px / DOORX, Pal.TealLight); foreach (var q in walls) c.Fill(phai - w + w * q.x / DOORX, 29, 1, Ui.PILL_H - 4, Pal.WallYLight);
            u.HintBar(msg, SH - 30); if (finished && Mg.TiepTuc(u, SH - 58)) onEnd(won);
        }

        // vừa xong: thua thì mấy người gần nhất xúm thành vòng quanh mình
        void Xong()
        {
            luc = new Vector2(px, py); if (won) return;
            var gan = new List<Ped>(peds); gan.Sort((a, b) => Dist(a.x, a.y, px, py).CompareTo(Dist(b.x, b.y, px, py))); int n = Mathf.Min(8, gan.Count);
            for (int i = 0; i < n; i++)
            {
                var p = gan[i]; float g = Mathf.Atan2(p.y - py, p.x - px), a = Mathf.Round(g / (Mathf.PI / 4)) * Mathf.PI / 4; // vô chỗ trống gần nhất trong tám chỗ
                for (int k = 0; k < 8; k++) { float b = a + (k % 2 == 0 ? k / 2 : -(k + 1) / 2) * Mathf.PI / 4; var q = new Vector2(px + Mathf.Cos(b) * 46, Mathf.Clamp(py + Mathf.Sin(b) * (Mathf.Sin(b) > .1f ? 44 : 30), TOP + 4, BOT)); if (!vay.Exists(o => (o.toi - q).sqrMagnitude < 200)) { vay.Add((p, new Vector2(p.x, p.y), q)); break; } }
            }
        }

        void VeQuan(Canvas32 c, Ped p)
        {
            int x = GX(p.x), y = GY(p.y + CHAN); bool buoc = !finished && (p.walker || p.hunter || swarmT > 0) || finished && xongT < .6f && vay.Exists(o => o.p == p);
            VeNguoi(c, Ai(p), p.face, buoc ? (int)(p.anim * (p.chasing ? 9 : 6) + (finished ? xongT * 8 : 0)) % 4 : 1, x, y, So(p));
            if (p.hunter || p.cam && (swarmT > 0 || vay.Count > 0)) // cầm điện thoại quay
            {
                float a = swarmT > 0 || finished ? Mathf.Atan2(py - p.y, px - p.x) : CamAng(p); int fx = x + Mathf.RoundToInt(Mathf.Cos(a) * 15), fy = y - 18 + Mathf.RoundToInt(Mathf.Sin(a) * 7); if (a < -.5f && a > -2.6f) return; // quay lưng lại thì người che mất máy
                c.Fill(fx - 4, fy - 6, 8, 12, Pal.Outline); c.Fill(fx - 3, fy - 5, 6, 10, Pal.Night); c.Fill(fx - 2, fy - 4, 4, 7, Pal.Glass); if ((int)(veT * 3 + p.phase) % 2 == 0) c.Fill(fx + 1, fy - 5, 2, 2, Pal.RedLight);
                if (swarmT > 0 || vay.Count > 0) { if ((int)(veT * 9 + p.phase * 5) % 7 == 0) Loe(c, fx, fy); }
            }
        }

        // máy quay ba chân đặt trước mặt người quay phim, xoay đầu theo hướng đang quét
        void VeMay(Canvas32 c, Ped p)
        {
            float a = CamAng(p); int f = FaceOf(Mathf.Cos(a), Mathf.Sin(a)), x = GX(p.hx + Mathf.Cos(p.ang) * 24), y = GY(p.hy + CHAN + Mathf.Sin(p.ang) * 14);
            TopView.Shadow(c, x, y - 1, 11); TopView.Blit(c, Mg.Hinh(f == 0 ? "dd-ql" : f == 1 ? "dd-qx" : f == 2 ? "dd-qp" : "dd-qt"), x, y, 2); if ((int)(veT * 2 + p.phase) % 2 == 0) c.Fill(x - 1, y - 38, 4, 4, Pal.RedLight);
        }

        static void Loe(Canvas32 c, int x, int y) { c.Fill(x - 7, y - 1, 14, 2, Pal.White); c.Fill(x - 1, y - 7, 2, 14, Pal.White); c.Fill(x - 3, y - 3, 6, 6, Pal.White); }

        void VeMinh(Canvas32 c, int x, int y, int huong, bool di)
        {
            if (safeT > 0 && !finished && (int)(t * 10) % 2 == 0) return; // vừa thoát vây: nhấp nháy, chưa bị quay
            for (int a = 0; a < 28; a++) { float g = a * Mathf.PI / 14; c.Fill(x + Mathf.RoundToInt(Mathf.Cos(g) * 9) * 2 - 1, y + Mathf.RoundToInt(Mathf.Sin(g) * 5) * 2 - 2, 2, 2, Pal.TealLight); }
            var im = Nguoi("shipper", huong, di ? (int)((finished ? xongT : anim) * 7) % 4 : 1, 0); if (!duck || finished) { TopView.Shadow(c, x, y, 11); TopView.Blit(c, im, x, y, 2, huong == TopView.LEFT); return; }
            TopView.Shadow(c, x, y, 11); int cat = 13, x0 = x - im.w, y0 = y - im.h * 2, dx = huong == TopView.LEFT ? -2 : huong == TopView.RIGHT ? 2 : 0; // cúi đầu: phần đầu tụt xuống che mặt
            for (int luot = 0; luot < 2; luot++) for (int j = luot == 0 ? cat : 0; j < (luot == 0 ? im.h : cat); j++) for (int i = 0; i < im.w; i++)
            {
                var q = im.px[j * im.w + (huong == TopView.LEFT ? im.w - 1 - i : i)]; if (q.a > 0) c.Fill(x0 + i * 2 + (luot == 1 ? dx : 0), y0 + j * 2 + (luot == 1 ? 6 : 0), 2, 2, q);
            }
        }

        // dãy chắn: mỗi dãy một loại đồ xếp dọc qua đường, hai mép khe có cọc tiêu
        void XepChan(List<(float y, Action ve)> ls, Canvas32 c, int i)
        {
            var w = walls[i]; int x = w.x - cx0; if (!Thay(x, 40)) return; var (h, cach) = Chan[i]; int k = 0; var non = Mg.Hinh("dd-non");
            void Mon(int y) { int j = k++; ls.Add((y, () => { var im = Mg.Hinh("dd-" + h + (h == "xe" ? (j % 4).ToString() : h == "ban" ? (j % 3).ToString() : "")); TopView.Shadow(c, x, GY(y) - 1, h == "xe" ? 18 : 14); TopView.Blit(c, im, x, GY(y), 2); })); }
            void Coc(int y) => ls.Add((y, () => { TopView.Shadow(c, x, GY(y) - 1, 11); TopView.Blit(c, non, x, GY(y), 2); }));
            int tren = w.gap + CHAN - GAP, duoi = w.gap + CHAN + GAP; Coc(tren); for (int y = tren - 14; y >= DAT0 - 8; y -= cach) Mon(y);
            Coc(duoi + 12); for (int y = duoi + 12 + Mathf.Min(cach, 30); y <= DAT1 + 6; y += cach) Mon(y);
        }

        // biển số nhà với băng rôn trước nhà 66B
        void BangTen(Ui u)
        {
            var c = u.c; int x = GX(1584), y = GY(74); string s = "66B · " + Lang.T("Đến là đón!"); int w = u.F12.Width(s) + 20; if (!Thay(x, 100)) return;
            c.Fill(x - w / 2, y - 1, w, 22, Pal.Outline); c.Fill(x - w / 2 - 1, y, w + 2, 20, Pal.Outline); c.Fill(x - w / 2, y, w, 20, Pal.Red); c.Fill(x - w / 2 + 2, y + 2, w - 4, 1, Pal.WallYLight); c.Fill(x - w / 2 + 2, y + 17, w - 4, 1, Pal.WallYLight); c.TextOutlined(u.F12, s, x, y + 2, Pal.WallYLight);
        }

        // quạt sáng: đậm gần máy, nhạt dần ra xa, có viền. Đồ chắn che được như trong luật
        void Quat(Canvas32 c, Ped p, bool dem)
        {
            float a = CamAng(p), ca = Mathf.Cos(a), sa = Mathf.Sin(a), ch = Mathf.Cos(HALF), cr = Mathf.Cos(HALF - .05f); bool hot = p.chasing || InCone(p, px, py) && safeT <= 0; var mau = hot ? Pal.RedLight : Pal.WallYLight; int dam = hot ? 120 : 92;
            int x0 = Mathf.Max(cx0 & ~1, (int)(p.x - RANGE) & ~1), x1 = Mathf.Min(cx0 + Ui.SW, (int)(p.x + RANGE) + 1);
            for (int y = (int)Mathf.Max(DAT0 - CHAN, p.y - RANGE) & ~1; y < Mathf.Min(DAT1 - CHAN, p.y + RANGE); y += 2) for (int x = x0; x < x1; x += 2)
            {
                float ex = x - p.x, ey = y - p.y, d2 = ex * ex + ey * ey; if (d2 > RANGE * RANGE || d2 < 100) continue; float d = Mathf.Sqrt(d2), v = ex * ca + ey * sa; if (v < ch * d || !Clear(p.x, p.y, x, y)) continue;
                bool vien = v < cr * d || d > RANGE - 3; int A = vien ? dam + 40 : (int)(dam * (1.1f - .65f * d / RANGE)), sx = x - cx0, sy = y + CHAN + cy0; c.Fill(sx, sy, 2, 2, Pal.A(mau, (byte)Mathf.Min(255, A)));
                if (dem && sx >= 0 && sy >= 0 && sy < Ui.SH && sx < Ui.SW) { int o = (sy >> 1) * (Ui.SW / 2) + (sx >> 1); if (toi[o] > 3) toi[o] = 3; }
            }
        }

        // ---------- ban đêm: lưới ô 2x2, mỗi ô một mức tối 0..10, tính sẵn quầng đèn cho cả con hẻm nên mỗi khung chỉ còn tra bảng ----------
        static byte[] quang; static byte[][] bang; static int quangW, quangH; readonly byte[] toi = new byte[Ui.SW / 2 * (Ui.SH / 2)];
        static readonly (int x, int y, int r)[] Den = { (84, 74, 62), (254, 74, 62), (474, 74, 62), (660, 74, 62), (138, 60, 40), (296, 60, 40), (500, 60, 40), (606, 60, 56), (405, 56, 100), (784, 128, 74), (794, 176, 56), (24, 60, 40), (704, 60, 40) }; // điểm của hình nền
        void MoDem(float nx, float ny)
        {
            if (quang == null)
            {
                var im = Mg.Hinh("dd-nen"); quangW = im.w; quangH = im.h; quang = new byte[quangW * quangH];
                for (int y = 0, i = 0; y < quangH; y++) for (int x = 0; x < quangW; x++, i++)
                {
                    float s = 0; foreach (var d in Den) { float ex = x - d.x, ey = (y - d.y) * 1.3f, q = 1 - Mathf.Sqrt(ex * ex + ey * ey) / d.r; if (q > 0) s += q * 1.5f; }
                    quang[i] = (byte)Mathf.Clamp((1 - Mathf.Min(1, s)) * 10 + ((x + y & 1) == 0 ? .75f : .25f), 0, 10);
                }
                bang = new byte[33][]; var n = Pal.Night;
                for (int k = 0; k <= 10; k++) for (int m = 0; m < 3; m++) { int A = k * 14, v = m == 0 ? n.r : m == 1 ? n.g : n.b; var b = bang[k * 3 + m] = new byte[256]; for (int j = 0; j < 256; j++) b[j] = (byte)((j * (256 - A) + v * A) >> 8); }
            }
            int W = Ui.SW / 2, ox = cx0 >> 1, oy = NENY - cy0 >> 1, mx = GX(nx) >> 1, my = GY(ny + 6) >> 1;
            for (int y = 0, i = 0; y < Ui.SH / 2; y++) { int r = Mathf.Clamp(y + oy, 0, quangH - 1) * quangW; for (int x = 0; x < W; x++, i++) { int v = quang[r + Mathf.Min(x + ox, quangW - 1)], ex = x - mx, ey = y - my, d = ex * ex + ey * ey; if (d < 900 && v > 2 + d / 130) v = 2 + d / 130; toi[i] = (byte)v; } }
        }
        void PhuDem(Canvas32 c)
        {
            int W = Ui.SW; var buf = c.buf;
            for (int y = 0; y < Ui.SH; y++) for (int x = 0, i = y * W, o = (y >> 1) * (W / 2); x < W; x += 2, o++)
            {
                int k = toi[o] * 3; if (k == 0) { i += 2; continue; } var r = bang[k]; var g = bang[k + 1]; var b = bang[k + 2]; var p = buf[i]; buf[i++] = new Color32(r[p.r], g[p.g], b[p.b], 255); p = buf[i]; buf[i++] = new Color32(r[p.r], g[p.g], b[p.b], 255);
            }
        }
    }
}
