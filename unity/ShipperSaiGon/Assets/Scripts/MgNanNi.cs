// Năn nỉ mua pizza, hình mới: sân trước nhà người khách nhìn 3/4, mỗi khách một chỗ ở (sân có đồ con nít, khu nhà phố, dãy trọ, sân kiểng có bàn cờ), hàng xóm vẫn sinh hoạt chung quanh.
// Cửa mở ra thật, 20 hộp pizza chồng đủ 20 hộp; lời khách nằm cạnh chân dung, lời mình nằm trên đầu mình. Luật chơi ở Persuade.cs, nền: make_mg_v22.py nan_ni().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class Persuade
    {
        const int CX = 298, CY = 188, MX = 374, MY = 200, HX = 412, HY = 208; // khách (cửa ở ngay sau lưng), mình, chồng hộp đầu tiên
        float veT, xongT, noiT, cuaT; int veTurn, nhaSo = -1; byte[] toiDem; Img phong; string veMine; readonly List<Action> noi = new List<Action>(); // noi: bong bóng, vẽ sau cùng

        class Hx { public string ai; public int x, y, kieu, mat; } // hàng xóm. kieu: 0 đứng, 1 ngồi ghế đẩu, 2 cầm điện thoại, 3 đi qua đi lại, 4 con nít nhảy chơi
        static readonly Hx[][] XOM =
        {
            new[] { new Hx { ai = "ped-chimai", x = 512, y = 212, mat = TopView.RIGHT }, new Hx { ai = "ped-be", x = 566, y = 186, kieu = 4 }, new Hx { ai = "ped-tit", x = 602, y = 190, kieu = 4 } },
            new[] { new Hx { ai = "ped-chunam", x = 596, y = 210, kieu = 1, mat = TopView.LEFT }, new Hx { ai = "ped-duy", x = 546, y = 214, kieu = 3 }, new Hx { ai = "ped-my", x = 486, y = 196, kieu = 2 } },
            new[] { new Hx { ai = "ped-phuc", x = 494, y = 204, kieu = 2 }, new Hx { ai = "ped-duy", x = 542, y = 218, kieu = 1, mat = TopView.RIGHT }, new Hx { ai = "ped-long", x = 604, y = 218, kieu = 1, mat = TopView.LEFT } },
            new[] { new Hx { ai = "ped-coba", x = 570, y = 194, mat = TopView.DOWN }, new Hx { ai = "ped-ongtam", x = 540, y = 218, kieu = 1, mat = TopView.RIGHT }, new Hx { ai = "ped-sau", x = 602, y = 218, kieu = 1, mat = TopView.LEFT } },
        };

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW, SH = Ui.SH; if (nhaSo < 0) nhaSo = who.face.EndsWith("khach-nu") ? 0 : who.face.EndsWith("vy") ? 1 : who.face.EndsWith("bao") ? 2 : 3;
            veT += dt; noiT += dt; if (finished) xongT += dt; if (turn != veTurn || mine != veMine) { veTurn = turn; veMine = mine; noiT = 0; } noi.Clear(); bool thua = finished && !won;

            c.Nen2(Mg.Hinh("nn-nen" + nhaSo), 0, 0, Mg.Toi);
            cuaT = Mathf.MoveTowards(cuaT, thua && xongT > .7f ? 0 : 1, dt * (thua ? 7 : 2.2f)); int rung = thua && xongT > .82f && xongT < 1.1f ? (int)(xongT * 50) % 2 * 2 : 0; // cửa đóng cái rầm
            if (cuaT > 0) TopView.Blit(c, Mg.Khung("props/mg/nn-cua", 16, Mathf.RoundToInt(cuaT * 7)), CX, 172, 2); else TopView.Blit(c, Mg.Khung("props/mg/nn-cua", 16, 0), CX + rung, 172, 2);

            var ls = new List<(float y, Action ve)>(); HangXom(u, ls, thua); Khach(u, ls, thua); Minh(u, ls, thua);
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();
            if (!Mg.BanNgay) TroiToi(c); foreach (var o in noi) o();
            if (mine != "" && (!finished || xongT < .1f) && noiT < 7) Mg.Loi(u, mine, MX + 30, MY - 54, 250, 322);
            else if (finished && xongT > .9f) Mg.Loi(u, won ? Lang.T("Dạ em cảm ơn nhiều lắm ạ!") : Lang.T("Dạ... em xin lỗi đã làm phiền."), MX + 20, MY - (won ? 66 : 54), 200, 322);

            // ---------- khung gỗ dưới: chân dung, lời khách, bốn cách nói ----------
            GridShop.Wood(c, 8, 230, SW - 16, 99); ChanDung(u);
            var dong = u.F10.Wrap(theirs, 408); int h = Mathf.Max(2, dong.Count) * 13 + 7, by = 272 - h; c.Fill(195, by - 1, 426, h + 2, Pal.Outline); c.Fill(194, by, 428, h, Pal.Outline); c.Fill(195, by, 426, h, Pal.White);
            for (int i = 0; i < 7; i++) c.Fill(188 + i, by + 14 - i, 1, 2 * i + 1, Pal.Outline); for (int i = 0; i < 6; i++) c.Fill(190 + i, by + 14 - i, 1, 2 * i + 1, Pal.White); // đuôi chỉ về chân dung
            int ty = by + (h - dong.Count * 13) / 2; for (int i = 0; i < dong.Count; i++) c.Text(u.F10, dong[i], 206, ty + i * 13, Pal.Outline);
            if (!finished) Chon(u);

            // ---------- bảng gỗ một hàng ----------
            GridShop.Wood(c, 8, 3, SW - 16, 25); string ten = Lang.T("Năn nỉ mua pizza"); c.TextOutlined(u.F12, ten, 20, 7, Pal.White, 0);
            int m = Mg.Thanh(u, 20 + u.F12.Width(ten) + 26, 8, Lang.T("Thiện cảm"), 130, favor / 100f, Pal.RedLight); ten = Lang.T("Kiên nhẫn"); m = SW - 22 - 5 * 14 - 7 - u.F10.Width(ten); c.TextOutlined(u.F10, ten, m, 8, Pal.White, 0);
            for (int i = 0; i < 5; i++) { int x = SW - 22 - (5 - i) * 14, y = 11 - (patience == 1 && i == 0 && (int)(veT * 5) % 2 == 0 ? 1 : 0); c.Fill(x, y - 1, 5, 4, Pal.Outline); c.Fill(x + 5, y - 1, 5, 4, Pal.Outline); c.Fill(x - 1, y + 1, 12, 5, Pal.Outline); c.Fill(x, y + 5, 10, 3, Pal.Outline); c.Fill(x + 2, y + 7, 6, 3, Pal.Outline); Heart(c, x, y, i < patience); }
            u.HintBar(u.F10.Width(msg) > SW - 40 ? Lang.T("Nghe câu trả lời mà đoán tính, bấm 1-4. Đừng lặp một chiêu hai lần liền!") : msg, SH - 30);
            if (finished) { var r = new RectInt(328, 288, 160, 22); GridShop.WoodBtn(c, r, Inp.Over(r)); c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), 408, 292, Pal.White); if (Inp.ClickIn(r)) onEnd(won); }
        }

        void Chon(Ui u)
        {
            var c = u.c; if (Inp.Down(K.Left) || Inp.Down(K.Right)) { sel ^= 1; Sfx.Play("click"); } if (Inp.Down(K.Up) || Inp.Down(K.Down)) { sel ^= 2; Sfx.Play("click"); }
            var mo = new Color32(0xf0, 0xc8, 0xa0, 255); int tap = -1; bool cho = reactT > 0;
            for (int i = 0; i < 4; i++)
            {
                var r = new RectInt(194 + i % 2 * 217, 276 + i / 2 * 23, 211, 21); bool dung = i == last, tro = i == sel && !cho; GridShop.WoodBtn(c, r, tro || !cho && Inp.Over(r)); if (cho || dung && !tro) c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Pal.A(Pal.Outline, (byte)(cho ? 50 : 40)));
                string s = (i + 1) + ". " + Ways[i]; int w = u.F10.Width(s); var mau = cho || dung ? mo : Pal.White; int x = r.x + r.width / 2; string vua = dung ? Lang.T("(vừa nói)") : ""; int w2 = dung ? u.F10.Width(vua) + 6 : 0;
                c.TextOutlined(u.F10, s, x - (w + w2) / 2, r.y + 3, mau, 0); if (dung) c.TextOutlined(u.F10, vua, x - (w + w2) / 2 + w + 6, r.y + 3, mo, 0);
                if (tro) for (int k = 0; k < 5; k++) c.Fill(r.x + 8 + k + (int)(veT * 3) % 2, r.y + 5 + k, 1, 9 - 2 * k, Pal.White); // mũi tên chỉ ô đang trỏ
                if (Inp.ClickIn(r)) tap = i;
            }
            if (tap >= 0) Key(tap); if (reactT > 0) return;
            c.Fill(194, 322, 428, 5, Pal.Outline); c.Fill(195, 323, Mathf.RoundToInt(426 * Mathf.Clamp01(waitT / TURN)), 3, waitT < 3 ? Pal.RedLight : Pal.TealLight);
        }

        // chân dung to, phía sau là chính cái cửa nhà người ta
        void ChanDung(Ui u)
        {
            var c = u.c; int x = 14 + (shake > 0 ? (int)(shake * 60) % 2 * 4 - 2 : 0), y = 157; GridShop.Wood(c, x, y, 170, 170); c.Fill(x + 4, y + 4, 162, 162, Pal.Outline);
            if (phong == null)
            {
                phong = new Img(160, 160); var n = Mg.Hinh("nn-nen" + nhaSo); var cua = Mg.Khung("props/mg/nn-cua", 16, 7); var t = Pal.Night;
                for (int j = 0; j < 160; j++) for (int i = 0; i < 160; i++) { int a = 109 + i / 2, b = 26 + j / 2; var p = n.px[b * n.w + a]; if (a >= 141 && a < 157 && b >= 51 && b < 86 && cua.px[(b - 51) * 16 + a - 141].a > 0) p = cua.px[(b - 51) * 16 + a - 141]; phong.px[j * 160 + i] = new Color32((byte)((p.r * 5 + t.r * 3) / 8), (byte)((p.g * 5 + t.g * 3) / 8), (byte)((p.b * 5 + t.b * 3) / 8), 255); }
            }
            c.Blit(phong, x + 5, y + 5); string face = who.face + (sad ? "-sad" : ""); if (!Art.Has(face)) face = who.face; Blit2x(c, Art.Img(face), x + 5, y + 5);
            int w = Mathf.Min(160, u.F10.Width(who.name) + 18); GridShop.WoodBtn(c, new RectInt(x + 85 - w / 2, y + 150, w, 18), false); c.TextOutlined(u.F10, who.name, x + 85, y + 151, Pal.White);
        }

        void Bieu(Canvas32 c, string ten, int x, int y) => TopView.Blit(c, Mg.Khung("props/mg/emo-" + ten, 16, (int)(veT * 5) % 2), x, y, 2);

        // ---------- người mở cửa ----------
        void Khach(Ui u, List<(float y, Action ve)> ls, bool thua)
        {
            var c = u.c; float ra = Mathf.Clamp01((veT - .45f) * 2), vo = thua ? Mathf.Clamp01((xongT - .15f) * 2.2f) : 0; if (veT < .35f || vo >= 1) return;
            int y = Mathf.RoundToInt(Mathf.Lerp(Mathf.Lerp(172, CY, ra), 172, vo)), x = CX, tho = (int)(veT * 6) % 6, k; // đi từ trong nhà ra, giận thì quay vô
            bool nghe = reactT > 0; if (vo > 0) k = 12 + (int)(veT * 9) % 6; else if (ra < 1) k = 26 + (int)(veT * 9) % 6; else if (won) k = xongT < 1.1f ? 6 + tho : (int)(veT * 2.4f) % 2 == 0 ? 24 : tho; else if (nghe && sad && reactT > .9f) k = 25; else if (!nghe && nhaSo == 1) k = 18 + tho; else k = 6 + tho;
            if (shake > 0) x += (int)(shake * 60) % 2 * 2; bool om = won && xongT > 1; if (om) k = tho;
            ls.Add((y, () =>
            {
                TopView.Shadow(c, x, y, 11); TopView.Blit(c, Mg.Khung("props/mg/nn-khach" + nhaSo, 16, k), x, y, 2);
                if (om) { Mg.Dan(c, "nn-hop", x, y - 6); Mg.Dan(c, "nn-hop", x, y - 12); TopView.Shadow(c, x - 27, y + 3, 13); for (int i = 0; i < 3; i++) Mg.Dan(c, "nn-hop", x - 27, y + 4 - i * 6); } // ôm hai hộp, ba hộp để dưới chân
            }));
            if (vo > 0) noi.Add(() => Bieu(c, "cau", x, y - 52)); else if (nghe || won) noi.Add(() => Bieu(c, sad ? "than" : "tim", x, y - 52 - (int)(anim * 8) % 3)); else if (waitT < 3.5f && ra >= 1 && !finished) noi.Add(() => Bieu(c, "cham", x, y - 52));
            if (nhaSo == 0 && nghe && sad) noi.Add(() => Mg.Loi(u, Lang.T("Oe oe oe!"), 246, 108, 90)); // con chị Hạnh giật mình
        }

        // ---------- mình với 20 hộp pizza ----------
        void Minh(Ui u, List<(float y, Action ve)> ls, bool thua)
        {
            var c = u.c; float g = REACT - reactT; bool vuaNoi = reactT > 0 && mine != "..." && last >= 0 && g < 1.2f; int d = 0, cao = 0; string bieu = null; bool lat = false;
            if (won) { if (xongT > .8f) { d = (int)(veT * 3) % 2 == 0 ? 2 : 1; cao = (int)(Mathf.Abs(Mathf.Sin(veT * 7)) * 5) * 2; bieu = "lap-lanh"; } }
            else if (thua) { d = xongT > 1 ? 4 : 0; bieu = "mo-hoi"; }
            else if (vuaNoi) // mỗi cách nói một điệu bộ
            {
                if (last == 0) { d = 4; bieu = "mo-hoi"; } else if (last == 1) { d = (int)(g * 6) % 2 + 1; lat = (int)(g * 3) % 2 == 0; bieu = "nhac"; } else if (last == 2) d = (int)(g * 4) % 2 == 0 ? 3 : 1; else { d = 2; bieu = "lap-lanh"; }
            }
            ls.Add((MY, () =>
            {
                if (d == 0 && cao == 0) { TopView.Person(c, "shipper", TopView.LEFT, 1, MX, MY); return; }
                TopView.Shadow(c, MX, MY, cao > 5 ? 9 : 11); TopView.Blit(c, Art.Img("anim/shipper-nhay/f" + d), MX, MY - cao, 2, lat);
            }));
            if (bieu != null && (won || thua ? xongT > .8f && xongT < .9f : mine == "")) noi.Add(() => Bieu(c, bieu, MX, MY - 52)); else if (bieu != null) noi.Add(() => Bieu(c, bieu, MX - 34, MY - 34)); // bên cạnh cho khỏi đụng bong bóng
            ls.Add((HY, () =>
            {
                int con = won ? 15 : 20, moi = won ? 5 : 7; for (int k = 0; k < 3; k++) { TopView.Shadow(c, HX + k * 24, HY - 1, 13); int n = Mathf.Min(moi, con); con -= n; for (int i = 0; i < n; i++) Mg.Dan(c, "nn-hop", HX + k * 24, HY - i * 6); }
                if (won && xongT < 1) for (int i = 0; i < 5; i++) { float q = Mathf.Clamp01((xongT - .1f - i * .12f) * 2.4f); int ox = i < 3 ? CX - 27 : CX, oy = i < 3 ? CY + 4 - i * 6 : CY + 12 - i * 6; Mg.Dan(c, "nn-hop", Mathf.Lerp(HX, ox, q), Mathf.Lerp(HY - 34, oy, q) - Mathf.Sin(q * Mathf.PI) * 34); } // năm hộp bay qua tay khách
            }));
            ls.Add((212, () => { TopView.Shadow(c, 216, 211, 20); Mg.Dan(c, "nn-xe", 216, 212); })); // xe mình dựng trước nhà
        }

        // ---------- hàng xóm: không dính tới luật, chốt được rồi thì kéo nhau qua coi pizza ----------
        void HangXom(Ui u, List<(float y, Action ve)> ls, bool thua)
        {
            var c = u.c; var xom = XOM[nhaSo]; float di = won ? Mathf.Clamp01((xongT - 1.4f) / 1.3f) : 0; int bieu = (int)(veT / 2.1f) % 6;
            for (int i = 0; i < xom.Length; i++)
            {
                var p = xom[i]; int x = p.x, y = p.y, mat = p.mat, b = 1, tren = 50; bool cam = p.kieu == 2, ngoi = p.kieu == 1;
                if (p.kieu == 3 && di <= 0) { float q = Mathf.PingPong(veT * 26, 72); bool qua = Mathf.Repeat(veT * 26, 144) < 72; x += (int)q - 40; mat = qua ? TopView.RIGHT : TopView.LEFT; b = (int)(veT * 6) % 4; }
                int nhay = p.kieu == 4 && di <= 0 ? (int)(Mathf.Abs(Mathf.Sin(veT * 5 + i)) * 5) * 2 : 0; if (p.kieu == 4) { mat = i % 2 == 0 ? TopView.LEFT : TopView.RIGHT; tren = 44; }
                if (di > 0) { int dx = 486 + i * 27, dy = 212 + i % 2 * 8; x = Mathf.RoundToInt(Mathf.Lerp(x, dx, di)); y = Mathf.RoundToInt(Mathf.Lerp(y, dy, di)); mat = di < 1 && dx > p.x ? TopView.RIGHT : TopView.LEFT; b = di < 1 ? (int)(veT * 8) % 4 : 1; cam = ngoi = false; }
                int X = x, Y = y, B = b, M = mat;
                if (p.kieu == 1) ls.Add((p.y - 1, () => { TopView.Shadow(c, p.x, p.y - 3, 9); TopView.Blit(c, Art.Img("props/ghe-dau"), p.x, p.y - 2, 2); }));
                ls.Add((y, () =>
                {
                    if (ngoi) TopView.Sit(c, p.ai, M, X, Y); else if (cam) { TopView.Shadow(c, X, Y, 11); TopView.Blit(c, Mg.Khung("anim/gs/" + p.ai.Substring(4), 16, (int)(veT * 6) % 6, 1, 32), X, Y, 2); }
                    else { if (nhay > 0) { TopView.Shadow(c, X, Y, 8); TopView.Blit(c, TopView.Frame(p.ai, M, 1), X, Y - nhay, 2, M == TopView.LEFT); } else TopView.Person(c, p.ai, M, B, X, Y); }
                }));
                string e = null; if (di >= 1) e = i == 1 ? "hoi" : "tim"; else if (won || thua) e = xongT > .8f && xongT < 2.2f ? thua ? "do-mat" : "than" : null; else if (reactT > 0 && !sad && last == 1 && mine != "..." && p.kieu != 4) e = "nhac"; else if (bieu == i * 2) e = p.kieu == 4 ? "nhac" : p.kieu == 2 ? "tim" : "cham";
                if (X - 16 < (finished ? 466 : MX + 210) && Y - tren - 32 < MY - 54 && (finished ? xongT > .9f : mine != "" && noiT < 7)) e = null; // đang có bong bóng của mình che chỗ đó
                if (e != null) noi.Insert(0, () => Bieu(c, e, X, Y - tren - nhay));
            }
            if (nhaSo == 3) { ls.Add((219, () => { TopView.Shadow(c, 571, 217, 22); TopView.Blit(c, Art.Img("props/co-tuong"), 571, 219, 2); })); } // bàn cờ tướng
            if (nhaSo == 2) { ls.Add((219, () => { TopView.Shadow(c, 573, 217, 16); TopView.Blit(c, Mg.Hinh("nn-ban"), 573, 219, 2); })); }
            if (nhaSo == 1 && di <= 0) { float q = Mathf.PingPong(veT * 26, 72); bool qua = Mathf.Repeat(veT * 26, 144) < 72; int x = 506 + (int)q + (qua ? 34 : -34); ls.Add((217, () => { TopView.Shadow(c, x, 217, 12); TopView.Blit(c, Art.Img("anim/cho/f" + (int)(veT * 7) % 2), x, 218, 2, !qua); })); } // dắt chó đi dạo
            if (nhaSo == 3 && di <= 0) { float q = veT % 6; bool mo = q > 2 && q < 4; int x = 492 + (q < 2 ? (int)(q * 12) : q < 4 ? 24 : (int)(24 - (q - 4) * 12)); ls.Add((214, () => { TopView.Shadow(c, x, 214, 9); TopView.Blit(c, Art.Img("anim/ga-nho/f" + (mo ? (int)(veT * 5) % 2 + 4 : (int)(veT * 7) % 4)), x, 215, 2, q >= 4); })); } // gà mổ thóc
        }

        // trời tối: khuôn tối tính sẵn một lần, sáng trước cửa đang mở với mấy ô cửa sổ, đèn đường
        void TroiToi(Canvas32 c)
        {
            const int W = Ui.SW / 2, H = Ui.SH / 2;
            if (toiDem == null)
            {
                toiDem = new byte[W * H]; var den = new[] { (150, 88, 78), (186, 62, 36), (124, 62, 26), (90, 62, 34), (nhaSo == 1 ? 208 : 246, nhaSo == 1 ? 52 : 92, 62), (286, 98, 56) };
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float s = 0; foreach (var (lx, ly, r) in den) { float q = 1 - ((x - lx) * (x - lx) + (y - ly) * (y - ly) * 1.4f) / (r * r); if (q > 0) s += q * q; } toiDem[y * W + x] = (byte)(150 * (1 - .85f * Mathf.Min(1, s))); }
            }
            var n = Pal.Night;
            for (int y = 0, i = 0; y < H * 2; y++) for (int x = 0, r = (y >> 1) * W; x < W * 2; x++, i++) { int A = toiDem[r + (x >> 1)], ia = 256 - A; var d = c.buf[i]; c.buf[i] = new Color32((byte)((n.r * A + d.r * ia) >> 8), (byte)((n.g * A + d.g * ia) >> 8), (byte)((n.b * A + d.b * ia) >> 8), 255); }
        }
    }
}
