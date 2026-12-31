// Vớt cá ở hội chợ, hình mới: hồ cá viền đá giữa công viên nhìn 3/4, mình đứng trước hồ cầm vợt cán dài, cá vớt được bỏ vô tô sắp trên thành hồ, người ta đứng coi quanh hồ.
// Luật chơi ở Fair.cs (FishScoop). Nhắm bằng chuột nên mặt nước dùng đúng toạ độ luật, vòng giấy của vợt đúng bằng vòng vớt. Nền: make_mg_v22.py ca().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class FishScoop
    {
        const int MINH_Y = 326, XONG_X = 556, CO_X = 606, CO_Y = 312, TO_Y = 288, NHAC = 8; // chỗ mình đứng, chỗ mình qua nhận vé, cô giữ hồ, hàng tô trên thành hồ, vợt nhấc khỏi nước bao nhiêu
        class Bay { public int k, o; public float t, dx, dy, x0, y0; } // con cá vừa vớt: nằm trên giấy một chút rồi nhảy vô tô thứ o
        class Vong { public float x, y, t; }                            // vòng nước loang
        readonly List<Bay> bay = new List<Bay>(); readonly List<Vong> vong = new List<Vong>();
        float minhX = 320, xTruoc = 320, vuiT = 9, hutT = 9, nhoGiot = 9; int coTruoc; bool nhungTruoc; Vector2 cho; // cho: chỗ vợt ở khung trước

        protected override bool VeMoi(Ui u, float dt)
        {
            if (!Mg.Co("vc-nen")) return false;
            var c = u.c; vuiT += dt; hutT += dt; nhoGiot += dt; if (over) BoiTiep(dt); string dem = Mg.BanNgay ? "" : "-dem"; int nhip = (int)(veT * 6), buoc = (int)(veT * 8) % 4;
            TheoLuat(dt); bool vui = vuiT < 1f || over && tickets >= 3, nhung = was && !over;

            // ---------- công viên với người đứng bên kia hồ ----------
            c.Nen2(Mg.Hinh("vc-nen" + dem), 0, 0, Mg.Toi);
            Mg.Dao(c, veT, "ped-dinga", -30, 330, 62, 34, 0); Mg.Dao(c, veT, "ped-sau", 670, 250, 60, 30, 6);
            TopView.Person(c, "ped-tit", TopView.UP, 1, 22, 142); TopView.Person(c, "ped-man", TopView.UP, 1, 58, 146);
            Coi(c, "ped-coba", TopView.DOWN, 118, 73, 0, vui); Coi(c, "ped-be", TopView.DOWN, 152, 77, 1, vui); Coi(c, "ped-duy", TopView.DOWN, 226, 73, 2, vui);
            Coi(c, "ped-chimai", TopView.DOWN, 404, 73, 3, vui); Coi(c, "ped-bena", TopView.DOWN, 440, 77, 0, vui); Coi(c, "ped-chunam", TopView.DOWN, 520, 73, 1, vui);

            // ---------- hồ, gợn nước, cá ----------
            Mg.Dan(c, "vc-ho" + dem, 320, 360);
            for (int i = 0; i < 9; i++) // gợn nước chớp lên rồi tắt, mỗi lần một chỗ
            {
                float q = veT * .45f + i * .37f; int lan = (int)q; if (q - lan > .62f) continue;
                Mg.Dan(c, "vc-gon" + (i + lan) % 3, Pool.x + 30 + (i * 173 + lan * 97) % (Pool.width - 60), Pool.y + 58 + (i * 61 + lan * 43) % (Pool.height - 66));
            }
            SuiBot(c);
            foreach (var v in vong) if (v.t >= 0) TrongHo(c, Mg.Hinh("vc-vong" + Mathf.Clamp((int)(v.t * 6), 0, 2)), v.x, v.y, false);
            string giay = "vc-vot" + (nhung ? "-n" : "") + (paper <= 0 ? 3 : paper < .3f ? 2 : paper < .6f ? 1 : 0);
            if (nhung) TrongHo(c, Mg.Hinh(giay), ax, ay, false);
            fish.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var f in fish)
            {
                bool trai = Mathf.Cos(f.a) < 0; var im = Ca(f.k, veT * (f.k == 2 ? 9 : 6) + f.v);
                TrongHo(c, im, f.x + 2, f.y + 6, trai, true); TopView.Blit(c, im, Mathf.RoundToInt(f.x), Mathf.RoundToInt(f.y) + 8, 2, trai);
                if (f.k == 2 && ((int)(veT * 3 + f.v * 7) & 7) == 0) { int sx = Mathf.RoundToInt(f.x) + 6, sy = Mathf.RoundToInt(f.y) - 12; c.Fill(sx - 2, sy, 6, 2, Pal.White); c.Fill(sx, sy - 2, 2, 6, Pal.White); } // cá vàng lấp lánh
            }

            // ---------- hai bên hồ: anh bán túi cá, cô giữ hồ ----------
            BanCa(c);
            Mg.Dan(c, "hc-bang", 632, 300); TopView.Person(c, "ped-thao", over || veT < 1.2f ? TopView.DOWN : TopView.LEFT, 1, CO_X, CO_Y - (vui && nhip % 2 == 0 ? 3 : 0));

            // ---------- tô cá trên thành hồ: con nào tô nấy, chừa sẵn một tô trống ----------
            for (int i = 0; i < Mathf.Min(got.Count + 1, 16); i++)
            {
                int n = i; while (n + 16 < got.Count) n += 16; bool toi = n < got.Count && !bay.Exists(b => b.o == n);
                Mg.Dan(c, toi ? "vc-to" + got[n] : "vc-to", ToX(i), TO_Y);
            }

            // ---------- người trước hồ với mình ----------
            int nhap = (int)(veT * .8f) % 3 == 0 ? 4 : 0; Mg.Dan(c, "vc-vot-nho", 108, 284 + nhap, true); Coi(c, "ped-nhoc", TopView.UP, 84, 322, 2, vui); Coi(c, "ped-long", TopView.UP, 520, 324, 1, vui);
            if (!over) { minhX = Mathf.MoveTowards(minhX, 344 + (ax - 320) * .58f, 150 * dt); xTruoc = minhX; }
            float di = Mathf.Clamp01((xongT - .8f) * .8f); bool dangDi = over && di > 0 && di < 1; int mx = Mathf.RoundToInt(over ? Mathf.Lerp(xTruoc, XONG_X, di) : minhX), nhun = nhung ? 0 : 2;
            if (!over || xongT < .8f) // vừa hết lượt thì còn cầm vợt một chút, thấy rõ giấy rách
            {
                float vy = ay - (nhung ? 0 : NHAC); if (!nhung) TrongHo(c, Mg.Hinh("vc-vot3"), ax, ay + NHAC, false, true);
                Can(c, mx + (ax > mx + 40 ? 16 : -16), MINH_Y - 16 - nhun, ax, vy);
                TopView.Person(c, "shipper", TopView.UP, !over && Mathf.Abs(ax - cho.x) > .5f ? buoc : 1, mx, MINH_Y - nhun);
                if (!nhung) TopView.Blit(c, Mg.Hinh(giay), Mathf.RoundToInt(ax), Mathf.RoundToInt(vy) + 28, 2);
                if (nhoGiot < .7f) for (int i = 0; i < 5; i++) { float g = nhoGiot * 60 + i * 9; if (g < 40) c.Fill((int)ax - 18 + i * 9, (int)vy + 14 + (int)g, 2, 4, Giot); } // nước nhỏ giọt khi nhấc vợt
            }
            else TopView.Person(c, "shipper", dangDi ? TopView.RIGHT : di >= 1 ? TopView.RIGHT : TopView.UP, dangDi ? buoc : 1, mx, MINH_Y);

            foreach (var b in bay)
            {
                float k = Mathf.Clamp01((b.t - .35f) * 2.2f), x = Mathf.Lerp(b.x0 + b.dx, ToX(b.o % 16), k), y = Mathf.Lerp(b.y0 + b.dy, TO_Y - 6, k) - Mathf.Sin(k * Mathf.PI) * 34 - (k <= 0 ? Mathf.Abs(Mathf.Sin(b.t * 18 + b.o)) * 5 : 0);
                TopView.Blit(c, Ca(b.k, b.t * 16), Mathf.RoundToInt(x), Mathf.RoundToInt(y) + 8, 2, (int)(b.t * 10) % 2 == 0);
            }

            if (over)
            {
                if (got.Count > 0 && xongT > 2f) { float k = Mathf.Clamp01((xongT - 2f) * 2.5f); int tot = got.Contains(2) ? 2 : got[0]; Mg.Dan(c, "vc-tui" + tot, Mathf.Lerp(CO_X - 14, XONG_X + 18, k), MINH_Y - 6 - Mathf.Sin(k * Mathf.PI) * 10); } // cô đưa túi cá đem về
                Mg.VeBay(c, tickets, xongT - 2.4f, CO_X, CO_Y - 16, XONG_X - 20, MINH_Y - 54);
                Mg.Loi(u, tickets >= 5 ? Lang.T("Hay quá ta!") : tickets >= 3 ? Lang.T("Khá quá ta!") : Lang.T("Có còn hơn không!"), CO_X, CO_Y - 50, 150);
            }
            else if (vuiT < .9f || hutT < .9f || paper <= 0) TopView.Blit(c, Mg.Khung(vuiT < .9f && paper > 0 ? "props/mg/emo-nhac" : "props/mg/emo-mo-hoi", 16, nhip % 2), CO_X, CO_Y - 52, 2);

            // ---------- bảng trên: giờ, giấy còn bao nhiêu, số cá ----------
            string so = string.Format(Lang.T("{0} con"), got.Count), hai = Lang.T("cá vàng tính 2"); Mg.Bang(u, title, so, false, 24);
            int bx = 20 + u.F12.Width(title) + 18; bx = Mg.Thanh(u, bx, 10, Mg.Giay(time), 96, Mathf.Clamp01(time / TIME), time < 8 ? Pal.RedLight : Pal.LeafLight) + 18;
            Mg.Thanh(u, bx, 10, Lang.T("Vợt giấy"), 96, paper, paper < .3f ? Pal.RedLight : Pal.White); c.TextOutlined(u.F10, hai, Ui.SW - 32 - u.F12.Width(so), 10, Pal.WallYLight, 2);
            u.HintBar(!over ? msg : msg + " · " + (ArcadeScreen.Playing ? string.Format(Lang.T("{0}/5 điểm"), tickets) : Lang.T("Được ") + tickets + Lang.T(" vé hội chợ")), Ui.SH - 26);
            if (over && Mg.TiepTuc(u, Ui.SH - 52) && t > .4f) Xong();
            cho = new Vector2(ax, ay); return true;
        }

        static readonly Color32 Giot = new Color32(0xb0, 0xe8, 0xec, 255), Bong = new Color32(0x1c, 0x60, 0x80, 110), Tre = new Color32(0xcd, 0x7a, 0x44, 255), TreL = new Color32(0xf0, 0xae, 0x6a, 255);
        static int ToX(int i) => 136 + i * 24;
        static Img Ca(int k, float nhip) => Art.Img(Art3[k] + ((int)nhip & 1));

        // coi luật vừa làm gì để vẽ theo: nhúng thì loang nước, vớt được thì cá nhảy vô tô
        void TheoLuat(float dt)
        {
            foreach (var v in vong) v.t += dt; vong.RemoveAll(v => v.t > .5f);
            foreach (var b in bay) { b.t += dt; if (b.t < .35f && !over) { b.x0 = ax; b.y0 = ay - NHAC; } } bay.RemoveAll(b => b.t > .82f);
            if (over) { was = false; return; }
            if (was && !nhungTruoc) { vong.Add(new Vong { x = ax, y = ay }); vong.Add(new Vong { x = ax, y = ay, t = -.18f }); }
            else if (was && (new Vector2(ax, ay) - cho).magnitude > 60 * dt && (vong.Count == 0 || vong[vong.Count - 1].t > .32f)) vong.Add(new Vong { x = ax, y = ay, t = .1f }); // kéo vợt dưới nước
            if (!was && nhungTruoc) { vong.Add(new Vong { x = ax, y = ay, t = .1f }); nhoGiot = 0; if (got.Count > coTruoc) vuiT = 0; else hutT = 0; }
            for (int i = coTruoc; i < got.Count; i++) { int j = i - coTruoc; bay.Add(new Bay { k = got[i], o = i, dx = j == 0 ? 0 : j % 2 == 0 ? 12 : -12, dy = j == 0 ? 0 : j < 3 ? 8 : -9, x0 = ax, y0 = ay - NHAC }); }
            coTruoc = got.Count; nhungTruoc = was;
        }

        // hết giờ thì luật đứng lại, cá trong hồ vẫn bơi thong thả
        void BoiTiep(float dt)
        {
            foreach (var f in fish)
            {
                f.a += Mathf.Sin(veT * .9f + f.v) * .6f * dt; f.x += Mathf.Cos(f.a) * f.v * .7f * dt; f.y += Mathf.Sin(f.a) * f.v * .7f * dt;
                if (f.x < Pool.x + 18 || f.x > Pool.xMax - 18) { f.a = Mathf.PI - f.a; f.x = Mathf.Clamp(f.x, Pool.x + 18, Pool.xMax - 18); }
                if (f.y < Pool.y + 16 || f.y > Pool.yMax - 16) { f.a = -f.a; f.y = Mathf.Clamp(f.y, Pool.y + 16, Pool.yMax - 16); }
            }
        }

        // dán hình ngay giữa (x, y), khúc nào ra khỏi mặt nước thì cắt. bong: chỉ đổ bóng xuống đáy hồ
        static void TrongHo(Canvas32 c, Img im, float x, float y, bool lat, bool bong = false)
        {
            int x0 = Mathf.RoundToInt(x) - im.w, y0 = Mathf.RoundToInt(y) - im.h;
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                {
                    var p = im.px[j * im.w + (lat ? im.w - 1 - i : i)]; int sx = x0 + i * 2, sy = y0 + j * 2;
                    if (p.a > 0 && sx >= Pool.x && sx < Pool.xMax && sy >= Pool.y + 8 && sy < Pool.yMax) c.Fill(sx, sy, 2, 2, bong ? Bong : p);
                }
        }

        // ống sủi bọt ở vách sau hồ
        void SuiBot(Canvas32 c)
        {
            for (int i = 0; i < 7; i++)
            {
                float k = (veT * .7f + i * .143f) % 1; int x = 484 + Mathf.RoundToInt(Mathf.Sin(i * 2.4f + veT * 2) * (3 + k * 7) / 2) * 2, y = 128 - Mathf.RoundToInt(k * 18) * 2, r = k < .5f ? 2 : 4;
                c.Fill(x, y, r, r, Giot); if (r == 4) c.Fill(x + 2, y + 2, 2, 2, new Color32(0x7c, 0xc8, 0xd4, 255));
            }
        }

        // cán vợt từ tay mình tới vành vợt: thanh tre dày ba điểm
        static void Can(Canvas32 c, float x0, float y0, float x1, float y1)
        {
            var d = new Vector2(x1 - x0, y1 - y0); float dai = d.magnitude; if (dai < 30) return; d /= dai; dai -= 27; int n = Mathf.CeilToInt(dai / 2); bool doc = Mathf.Abs(d.y) > Mathf.Abs(d.x);
            for (int lop = 0; lop < 2; lop++)
                for (int i = 0; i <= n; i++)
                {
                    int x = Mathf.RoundToInt((x0 + d.x * i * 2) / 2) * 2, y = Mathf.RoundToInt((y0 + d.y * i * 2) / 2) * 2;
                    if (lop == 0) c.Fill(doc ? x - 2 : x, doc ? y : y - 2, doc ? 8 : 2, doc ? 2 : 8, Pal.Outline);
                    else { c.Fill(x, y, 2, 2, TreL); c.Fill(doc ? x + 2 : x, doc ? y : y + 2, 2, 2, i % 12 == 0 ? Pal.Outline : Tre); }
                }
        }

        // bàn bán túi cá bên trái: anh bán cứ một lúc cột thêm một túi, đủ bốn túi thì có người mua hết
        void BanCa(Canvas32 c)
        {
            float q = veT / 2.6f; int lan = (int)q, so = 1 + lan % 4; float k = q - lan;
            TopView.Person(c, "ped-ut", TopView.DOWN, 1, 34, 262); Mg.Dan(c, "vc-ban", 34, 286);
            for (int i = 0; i < so; i++) Mg.Dan(c, "vc-tui" + (i + lan / 4) % 3, 12 + i * 15, 268 + i % 2 * 5 - (i == so - 1 && k < .15f ? Mathf.RoundToInt((.15f - k) * 80) : 0));
        }

        // người đứng coi: vớt được thì nhảy cẫng lên
        void Coi(Canvas32 c, string ai, int huong, int x, int y, int i, bool vui)
        {
            int cao = vui ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(veT * 9 + i * 1.3f)) * 5) : 0; TopView.Person(c, ai, huong, 1, x, y - cao);
        }
    }
}
