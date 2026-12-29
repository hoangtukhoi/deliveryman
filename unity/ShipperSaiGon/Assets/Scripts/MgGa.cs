// Bắt gà sổng, hình mới: sân đất cạnh chợ nhìn 3/4, phía sau là dãy hàng rong với hàng gà, trước là rào gỗ có người dựa coi. Gà là con ga-nho như trong phố, biết vỗ cánh, rụng lông, mổ thóc.
// Luật chơi ở CatchChicken.cs, toạ độ giữ y; chân người, chân gà, chân đồ vẽ thấp hơn tâm CHAN điểm. Nền: make_mg_v22.py ga().
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class CatchChicken
    {
        const int CHAN = 24;
        class Hat { public int kieu; public float x, y, cao, vx, vc, t, song; } // 0 bụi, 1-2 lông gà, 3 hột thóc đang văng. cao: đang cách mặt đất bao nhiêu
        readonly List<Hat> hat = new List<Hat>();
        float veT, xongT, hoang = 9, rai = 9, noiT = 9, buiT; int thocTruoc = RICE, hutTruoc, noiAi, noiCau = -1; bool chayTruoc; string cauNoi = ""; float lui, luiT; readonly float[] thup = new float[6];
        // khách đứng trước dãy hàng: ai, x, chân
        static readonly (string ai, int x, int y)[] Khach = { ("ped-coba", 120, 98), ("ped-girl", 326, 100), ("ped-nhoc", 514, 98) };
        static readonly (string ai, int x, int y)[] Rao = { ("ped-man", 44, 340), ("ped-lan", 92, 340), ("ped-long", 186, 341), ("ped-dinga", 452, 340), ("ped-uncle", 504, 341), ("ped-tit", 594, 340) };
        static readonly Tr<string[]> CauCho = new Tr<string[]>(() => new[] { Lang.T("Nó chạy qua kìa!"), Lang.T("Dồn nó vô góc đi!"), Lang.T("Coi chừng con nít!"), Lang.T("Chạy gì dữ vậy trời!"), Lang.T("Rải thóc nhử nó!") });

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; veT += dt; hoang += dt; rai += dt; noiT += dt; if (finished) xongT += dt; string dem = Mg.BanNgay ? "" : "-dem"; int nhip = (int)(veT * 6);
            TheoLuat(dt); int gx = Mathf.RoundToInt(cx), gy = Mathf.RoundToInt(cy) + CHAN;

            // ---------- dãy hàng phía sau: người bán đứng sau xe, khách đứng trước ----------
            c.Nen2(Mg.Hinh("bg-nen" + dem), 0, 0, Mg.Toi);
            Coi(c, "ped-duy", 184, 77, 1); Coi(c, "ped-nonla", 266, 84, 2); Coi(c, "ped-thao", 402, 86, 3); Coi(c, "ped-ut", 442, 76, 1); Coi(c, "ped-my", 568, 77, 0);
            Mg.Dan(c, "bg-hang" + dem, 320, 360);
            for (int i = 0; i < Khach.Length; i++) { var k = Khach[i]; bool ngo = finished || fleeing || Mathf.Abs(gx - k.x) < 150; if (ngo) Coi(c, k.ai, k.x, k.y, i); else TopView.Person(c, k.ai, TopView.UP, 1, k.x, k.y); }
            Mg.Dao(c, veT, "ped-sau", -30, 350, 104, 30, 4);
            bool sua = !finished && Mathf.Abs(gx - 556) < 150 && gy < 220; TopView.Shadow(c, 556, 102, 12); TopView.Blit(c, Art.Img("anim/cho/f" + (sua ? 6 + nhip % 2 : 8)), 556, 104 - (sua && nhip % 2 == 0 ? 2 : 0), 2, gx < 556); // chó ngồi coi, gà lại gần thì đứng dậy sủa

            // ---------- thóc dưới đất ----------
            if (riceT > 0 && eatT > 0 && rai > .22f) Mg.Dan(c, "bg-thoc" + (eatT > EAT * .66f ? 0 : eatT > EAT * .33f ? 1 : 2), rx, ry + CHAN + 5);

            // ---------- trong sân: món nào thấp hơn thì vẽ sau ----------
            var ls = new List<(float y, Action ve)>();
            for (int i = 0; i < obs.Length; i++) { int j = i; ls.Add((obs[i].y + CHAN, () => VeDoMoi(c, j))); }
            foreach (var h in hat) { var q = h; if (q.kieu == 0) ls.Add((q.y - 1, () => VeHat(c, q))); }
            if (!won) ls.Add((finished ? 999 : gy, () => VeGa(c, gx, gy)));
            ls.Add((py + CHAN + (won ? 0 : .5f), () => VeMinh(c)));
            ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();
            foreach (var h in hat) if (h.kieu != 0) VeHat(c, h);

            // ---------- rào gỗ với mấy người dựa coi, lưng quay về phía mình ----------
            Mg.Dan(c, "bg-rao" + dem, 320, 360);
            for (int i = 0; i < Rao.Length; i++) 
            {
                float x = Rao[i].x; bool vuong = !won && gy > 272 && Mathf.Abs(gx - x) < 44 || py + CHAN > 286 && Mathf.Abs(px - x) < 44; thup[i] = Mathf.MoveTowards(thup[i], vuong ? 18 : 0, 90 * dt); // gà hay mình chạy sát rào thì người ta thụp xuống cho dễ thấy
                TopView.Person(c, Rao[i].ai, TopView.UP, 1, Rao[i].x, Rao[i].y + (int)thup[i] - Nhay(i, fleeing && !finished ? 2 : 0));
            }

            // ---------- lời nói ----------
            if (!finished && noiT < 1.7f) { var k = Khach[noiAi]; Mg.Loi(u, cauNoi, k.x, k.y - 50, 170); }
            if (downT > 0 && !finished) Mg.Loi(u, Lang.T("Úi da!"), (int)px, (int)py + CHAN - 30, 120);
            if (bubT > 0 && !(finished && !won) && !(won && xongT > 1.2f)) { bool tren = won; Mg.Loi(u, bub, tren ? (int)px + Huong * 22 : gx, (tren ? (int)py + CHAN - 50 : gy - 38), 120); }
            else if (!finished && stam < 40 && pantT <= 0) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, nhip % 2), gx, gy - 36, 2);
            if (finished && xongT > 1.3f) TopView.Blit(c, Mg.Khung(won ? "props/mg/emo-nhac" : "props/mg/emo-mo-hoi", 16, nhip % 2), (int)px - (won ? Huong * 14 : 0), (int)py + CHAN - 52, 2);

            // ---------- bảng trên: giờ, sức gà, thóc ----------
            float left = LIMIT - t; string ten = Lang.T("Bắt gà sổng"); Mg.Bang(u, ten, null, false, 24);
            int bx = 20 + u.F12.Width(ten) + 18; bx = Mg.Thanh(u, bx, 10, Mg.Giay(left), 96, Mathf.Clamp01(left / LIMIT), left < 10 ? Pal.RedLight : Pal.LeafLight) + 18;
            Mg.Thanh(u, bx, 10, Lang.T("Sức gà"), 96, stam / 100, pantT > 0 || stam < 25 ? Pal.RedLight : Pal.TealLight);
            c.TextOutlined(u.F10, Lang.T("Thóc (Enter): ") + rice, Ui.SW - 22, 10, rice > 0 ? Pal.WallYLight : Pal.Concrete, 2);
            u.HintBar(msg, Ui.SH - 26); if (finished && Mg.TiepTuc(u, Ui.SH - 52)) onEnd(won);
        }

        int Huong => dirX < 0 ? -1 : 1;
        int Nhay(int i, float lac) => Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(veT * 9 + i * 1.3f)) * (won && xongT < 4 ? 6 : lac));
        void Coi(Canvas32 c, string ai, int x, int y, int i) => TopView.Person(c, ai, TopView.DOWN, 1, x, y - Nhay(i, 0));

        // coi luật vừa làm gì để rắc bụi, lông, thóc, với cho người ta la lên
        void TheoLuat(float dt)
        {
            foreach (var h in hat)
            {
                h.t += dt; h.x += h.vx * dt; if (h.kieu == 0) continue;
                if (h.kieu == 3) { h.cao = Mathf.Max(0, h.cao + h.vc * dt); h.vc -= 420 * dt; }
                else if (h.cao > 0) { h.cao = Mathf.Max(0, h.cao + h.vc * dt); h.vc = Mathf.Max(-22, h.vc - 160 * dt); h.vx *= 1 - dt * 1.6f; } else h.vx = 0; // lông rớt lừ đừ rồi nằm lại
            }
            hat.RemoveAll(h => h.t > h.song); buiT -= dt;
            if (won && xongT <= dt * 1.5f) Long(px + Huong * 16, py + CHAN, 8, 2.4f);
            if (won && xongT < 1.2f && buiT <= 0) { buiT = .3f; Long(px + Huong * 16, py + CHAN, 1, 2.4f); }
            if (finished) return;
            if (rice < thocTruoc) { rai = 0; for (int i = 0; i < 9; i++) { float sx = px + dirX * 10; hat.Add(new Hat { kieu = 3, x = sx, y = ry + CHAN + i % 3 * 3, cao = 22 + i % 2 * 4, vc = 50, vx = (rx - 10 + i * 2.6f - sx) / .32f, song = .34f }); } }
            thocTruoc = rice;
            if (fleeing && !chayTruoc) { hoang = 0; Long(cx, cy + CHAN, 2); if (noiT > 5 && veT > 1) Noi(); }
            chayTruoc = fleeing;
            if (misses > hutTruoc) { Long(cx, cy + CHAN, 4); for (int i = -2; i <= 2; i++) Bui(px + i * 9, py + CHAN + 2, i * 26); }
            hutTruoc = misses;
            if (buiT <= 0 && (dashT > 0 || moving && downT <= 0)) { buiT = dashT > 0 ? .035f : .2f; Bui(px - dirX * 8, py + CHAN, -dirX * 14); }
            else if (buiT <= 0 && fleeing && pantT <= 0) { buiT = .13f; Bui(cx - cvx * 8, cy + CHAN, -cvx * 14); }
        }

        void Noi()
        {
            noiT = 0; noiAi = 0; for (int i = 1; i < Khach.Length; i++) if (Mathf.Abs(Khach[i].x - cx) < Mathf.Abs(Khach[noiAi].x - cx)) noiAi = i;
            var ds = CauCho.V; noiCau = (noiCau + 1) % ds.Length; if (noiCau == ds.Length - 1 && rice == 0) noiCau = 0; cauNoi = ds[noiCau];
        }
        void Bui(float x, float y, float vx) => hat.Add(new Hat { kieu = 0, x = x, y = y, vx = vx, song = .4f });
        void Long(float x, float y, int n, float xa = 1)
        {
            for (int i = 0; i < n; i++) { float g = veT * 7.3f + i * 2.4f; hat.Add(new Hat { kieu = 1 + i % 2, x = x + Mathf.Cos(g) * 8 * xa, y = y + Mathf.Sin(g * 1.7f) * 6 * xa, cao = 16 + i % 3 * 6, vx = Mathf.Cos(g) * 60 * xa, vc = 40 + i % 4 * 14, song = 2.6f + i % 3 * .5f }); }
        }
        static readonly Color32 Dat = new Color32(222, 196, 150, 255), DatT = new Color32(150, 116, 76, 255), Vang = new Color32(255, 214, 92, 255);
        static void VeHat(Canvas32 c, Hat h)
        {
            int x = Mathf.RoundToInt(h.x / 2) * 2, y = Mathf.RoundToInt((h.y - h.cao) / 2) * 2; float k = h.t / h.song;
            if (h.kieu == 3) { c.Fill(x, y, 2, 2, Vang); return; }
            if (h.kieu > 0) { if (k > .85f && (int)(h.t * 20) % 2 == 0) return; Mg.Dan(c, "bg-long" + (h.kieu - 1), x + (h.cao > 0 ? Mathf.RoundToInt(Mathf.Sin(h.t * 7) * 2) * 2 : 0), y, (int)(h.t * 5) % 2 == 0 && h.cao > 0); return; }
            int r = k < .35f ? 4 : k < .75f ? 6 : 4; y -= Mathf.RoundToInt(k * 5) * 2; c.Fill(x - r / 2, y - r, r, r + 2, DatT); c.Fill(x - r / 2 - 2, y - r + 2, r + 4, r - 2, DatT); c.Fill(x - r / 2, y - r + (k > .75f ? 2 : 0), r, r - 1, Dat); // cụm bụi
        }

        void VeDoMoi(Canvas32 c, int i)
        {
            var o = obs[i]; int x = (int)o.x, y = (int)o.y + CHAN + Mathf.RoundToInt(o.r * .4f);
            if (o.kind == 2) { TopView.Shadow(c, x, y - 1, 26); Mg.Dan(c, "bg-xe", x, y); return; }
            TopView.Shadow(c, x, y - 1, o.kind == 0 ? 20 : 12); if (o.kind == 1) { Mg.Dan(c, "bg-ghe", x, y); return; }
            bool ga = i == 1; int rung = ga && veT % 2.7f < .35f ? (int)(veT * 24) % 2 * 2 : 0; Mg.Dan(c, ga ? "bg-boi-ga" : "bg-boi", x + rung, y); // con gà mái trong bội lâu lâu cựa quậy
        }

        void VeMinh(Canvas32 c)
        {
            int x = Mathf.RoundToInt(px), y = Mathf.RoundToInt(py) + CHAN;
            if (won) // ôm con gà trước ngực: lúc đầu nó còn giãy, cột xong thì nằm im
            {
                int rung = xongT < 1.2f ? (int)(veT * 16) % 2 * 2 : 0; TopView.Person(c, "shipper", Huong < 0 ? TopView.LEFT : TopView.RIGHT, 1, x - rung, y);
                TopView.Blit(c, xongT < 1.2f ? Mg.Hinh("bg-ga-bay" + (int)(veT * 14) % 2) : Mg.Hinh("bg-ga-cot"), x + Huong * 22, y - 6 - rung, 2, Huong < 0); return;
            }
            if (finished) { TopView.Person(c, "shipper", TopView.UP, 1, x, y); return; }
            if (downT > .3f) { TopView.Shadow(c, x, y, 24); TopView.Blit(c, Art.Img("anim/shipper-lie/f1"), x, y + 4, 2, dirX > 0); return; } // chộp hụt: nằm dài theo hướng vồ
            if (downT > 0) { TopView.Blit(c, Art.Img("anim/shipper-act/harvest-1"), x, y, 2, dirX < 0); return; }                              // lồm cồm ngồi dậy
            if (dashT > 0) // chồm tới, chân rời đất
            {
                float k = 1 - dashT / DASH_T; TopView.Shadow(c, x, y, 14);
                if (k > .45f && Mathf.Abs(dirX) > .5f) TopView.Blit(c, Art.Img("anim/shipper-lie/f1"), x, y - 6, 2, dirX > 0);
                else TopView.Blit(c, Art.Img("anim/shipper-walk-" + (face == 0 ? "cycle" : face == 1 ? "down" : "side") + "/f0"), x, y - 4 - Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI) * 6), 2, face == 3);
                return;
            }
            if (rai < .3f && !moving && face >= 2) { TopView.Shadow(c, x, y, 11); TopView.Blit(c, Art.Img("anim/shipper-act/harvest-1"), x, y, 2, face == 3); return; } // khom người rải thóc
            TopView.Person(c, "shipper", face, moving ? (int)(anim * 8) % 4 : 1, x, y);
        }

        // anim/ga-nho: 0-3 đi, 4 cúi mổ, 5 đứng, 6 gáy; bg-ga-bay0, 1: vỗ cánh
        void VeGa(Canvas32 c, int x, int y)
        {
            if (Mathf.Abs(cvx) > .15f && !finished) cLeft = cvx < 0;
            if (finished) { BayMat(c, x, y); return; }
            bool chay = fleeing && pantT <= 0, mo = !fleeing && riceT > 0 && eatT > 0 && Dist(cx, cy, rx, ry) < 8, di = !mo && startleT <= 0 && (cvx != 0 || cvy != 0);
            lui = Mathf.MoveTowards(lui, mo ? 14 : 0, veT - luiT > .1f ? 14 : (veT - luiT) * 70); luiT = veT; x += Mathf.RoundToInt(cLeft ? lui : -lui); // đứng lùi lại một chút cho mỏ mổ trúng đống thóc
            TopView.Shadow(c, x, y, 13);
            if (startleT > 0 || chay && hoang < .4f) { TopView.Blit(c, Mg.Hinh("bg-ga-bay" + (int)(canim * 16) % 2), x, y - 4 - (int)(canim * 16) % 2 * 4, 2, cLeft); return; } // giật mình: nhảy dựng lên vỗ cánh
            int f, len = 0; float q = canim % 5;
            if (mo) f = (int)(canim * 6) % 2 == 0 ? 4 : 5;
            else if (pantT > 0) { f = 5; len = (int)(canim * 8) % 2 * -2; }
            else if (di) { f = (int)(canim * (chay ? 15 : 7)) % 4; if (chay && f % 2 == 1) len = 4; }
            else f = q < 2 ? (int)(canim * 5) % 3 == 0 ? 4 : 5 : q > 3.6f && q < 4.4f ? 6 : 5; // đứng chơi: mổ mổ mấy cái, lâu lâu vươn cổ gáy
            TopView.Blit(c, Art.Img("anim/ga-nho/f" + f), x, y - len, 2, cLeft);
        }

        // hết giờ: gà phóng lên yên xe, gáy một tiếng rồi bay qua nóc dãy hàng mất tiêu
        void BayMat(Canvas32 c, int x, int y)
        {
            var xe = obs[6]; float sx = xe.x - 6, sy = xe.y + CHAN + xe.r * .4f - 26, k = Mathf.Clamp01(xongT / .7f), b = Mathf.Clamp01((xongT - 1.5f) / 1.5f); bool trai = sx > 320; if (b >= 1) return;
            var bay = Mg.Hinh("bg-ga-bay" + (int)(veT * 12) % 2);
            if (k < 1) { TopView.Shadow(c, (int)Mathf.Lerp(x, sx, k), (int)Mathf.Lerp(y, sy + 26, k), 11); TopView.Blit(c, bay, Mathf.RoundToInt(Mathf.Lerp(x, sx, k)), Mathf.RoundToInt(Mathf.Lerp(y, sy, k) - Mathf.Sin(k * Mathf.PI) * 26), 2, sx < x); }
            else if (b <= 0) TopView.Blit(c, Art.Img("anim/ga-nho/f" + (xongT > .95f ? 6 : 5)), (int)sx, (int)sy, 2, trai);
            else TopView.Blit(c, bay, Mathf.RoundToInt(sx + (trai ? -1 : 1) * b * 190), Mathf.RoundToInt(Mathf.Lerp(sy, -30, b * b * .4f + b * .6f)), 2, trai);
        }
    }
}
