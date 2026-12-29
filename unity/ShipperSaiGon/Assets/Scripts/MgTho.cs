// Đọc thơ dưới hiên nhà Lan, hình mới: buổi tối, đèn hiên vàng, anh shipper cầm sách đọc, Lan ôm bó hoa đứng nghe, hàng xóm ló ra sau hàng rào quay clip.
// Nhịp với luật chấm ở PoemRhythm.cs. Nền: make_mg_v22.py tho(). Mỗi tiếng thơ là một mảnh giấy trôi trên rãnh gỗ.
using UnityEngine;

namespace Shipper
{
    public partial class PoemRhythm
    {
        const int LY = 276, LH = 40; // rãnh chữ
        static readonly (int x, int y, int cau)[] Hx = { (18, 110, 0), (62, 109, 2), (40, 108, 1), (276, 109, 0), (300, 110, 2) }; // hàng xóm: chỗ đứng (điểm nền), ló ra sau câu thứ mấy
        static readonly string[] Vui = { "nhac", "do-mat", "cham", "tim" }, Kem = { "cau", "than", "mo-hoi", "hoi" };
        static readonly Color32 giay = new Color32(255, 238, 212, 255), giayD = new Color32(214, 186, 150, 255), cam = new Color32(255, 206, 122, 255), camD = new Color32(222, 156, 78, 255), hong = new Color32(238, 150, 138, 255), hongD = new Color32(196, 98, 92, 255);
        readonly float[] lo = new float[5]; float veT, emoT; int emoL = -1; string emo; float nhun;

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; int SW = Ui.SW; veT += dt; nhun = Mathf.Max(0, nhun - dt); if (flash > .24f) nhun = .22f;
            c.Nen2(Mg.Hinh("tho"), 0, 0, Mg.Toi);
            for (int i = 0; i < Hx.Length; i++)
            {
                lo[i] = Mathf.MoveTowards(lo[i], lineShown >= Hx[i].cau ? 1 : 0, dt * 2.5f); if (lo[i] <= 0) continue;
                int y = Hx[i].y * 2 + Mathf.RoundToInt((1 - lo[i]) * (1 - lo[i]) * 22) * 2; TopView.Blit(c, Mg.Khung("props/mg/hx-" + i, 16, (int)(veT * 5 + i * 2) % 6), Hx[i].x * 2, y, 2);
            }
            Mg.Dan(c, "tho-truoc", SW / 2, 272);

            // Lan ôm bó hoa, quay qua nghe
            int lx = 330, ly = 226, cx = 280, cy = 238; bool sai = judge == Lang.T("Vấp!") && flash > 0;
            TopView.Person(c, "ped-lan", finished ? TopView.DOWN : TopView.LEFT, 1, lx, ly); Mg.Dan(c, "bo-hoa", finished ? lx : lx - 17, finished ? ly + 4 : ly - 2);
            // mình: đọc theo nhịp, trúng nhịp thì nhún, vấp thì giật mình
            int k = finished ? 0 : t < LEAD ? 6 + Mathf.Clamp((int)((t - LEAD + .9f) * 7), 0, 5) : (int)(veT * 6) % 6; TopView.Shadow(c, cx, cy, 11);
            TopView.Blit(c, Art.Img("anim/shipper-doc/f" + k), cx + (sai ? (int)(t * 40) % 2 * 4 - 2 : 0), cy - Mathf.RoundToInt(Mathf.Sin(nhun / .22f * Mathf.PI) * 3) * 2, 2);

            // biểu cảm của Lan sau mỗi câu
            if (lineShown != emoL) { emoL = lineShown; emoT = 2.4f; emo = VuaHay(lineShown) ? Vui[lineShown % 4] : Kem[lineShown % 4]; }
            if (finished) { emo = won ? "tim" : "nhac"; emoT = 1; }
            emoT -= dt; if (emoT > 0 && emo != null) TopView.Blit(c, Mg.Khung("props/mg/emo-" + emo, 16, (int)(veT * 3) % 2), lx + 20, ly - 48, 2);
            if (misses >= 3 && !finished) TopView.Blit(c, Mg.Khung("props/mg/emo-mo-hoi", 16, (int)(veT * 3) % 2), cx - 26, cy - 46, 2);

            // câu đang đọc: bong bóng của mình, tiếng nào đọc rồi thì đậm lên
            int cur = 0; foreach (var x in notes) if (x.at <= t + BEAT * .5f) cur = x.line;
            if (!finished)
            {
                int w = u.F10.Width(Poem[cur]) + 18, bx = Mathf.Clamp(cx - 60 - w / 2, 12, 312 - w), by = cy - 88; c.Fill(bx + 1, by, w - 2, 20, Pal.Outline); c.Fill(bx, by + 1, w, 18, Pal.Outline); c.Fill(bx + 1, by + 1, w - 2, 18, Pal.White);
                int tx = Mathf.Clamp(cx - 8, bx + 6, bx + w - 7); c.Fill(tx - 2, by + 19, 5, 2, Pal.Outline); c.Fill(tx - 1, by + 19, 3, 1, Pal.White); c.Fill(tx - 1, by + 21, 3, 1, Pal.Outline);
                int px = bx + 9; foreach (var x in notes) if (x.line == cur) px += c.Text(u.F10, x.w, px, by + 3, x.res > 0 ? Pal.TealDark : x.res == 0 ? Pal.Red : Pal.Concrete) + u.F10.Width(" ");
            }

            // khay gỗ dưới: rãnh chữ trôi, vạch bấm
            GridShop.Wood(c, -6, LY - 9, SW + 12, Ui.SH - LY + 20); c.Fill(0, LY - 1, SW, LH + 2, new Color32(0x4a, 0x1c, 0x24, 255)); c.Fill(0, LY, SW, LH, new Color32(0x8c, 0x3d, 0x48, 255)); c.Fill(0, LY, SW, 2, new Color32(0x6c, 0x28, 0x34, 255)); c.Fill(0, LY + LH - 2, SW, 1, new Color32(0x9e, 0x4a, 0x55, 255));
            int g = Mathf.RoundToInt(GOOD * SPEED); var sang = flash > 0 ? sai ? Pal.RedLight : Pal.WallYLight : giay;
            c.Fill(HITX - g, LY, g * 2, LH, Pal.A(giay, 34)); c.Fill(HITX - 1, LY - 3, 3, LH + 6, sang); c.Fill(HITX - 4, LY - 5, 9, 3, sang); c.Fill(HITX - 4, LY + LH + 2, 9, 3, sang);
            foreach (var x in notes)
            {
                if (x.res > 0) continue; // đọc trúng thì mảnh giấy biến mất
                int nx = HITX + Mathf.RoundToInt((x.at - t) * SPEED); if (nx < -40 || nx > SW + 40) continue;
                var f = x.stress ? u.F12 : u.F10; int w = f.Width(x.w) + (x.stress ? 16 : 12), h = x.stress ? 30 : 22, ny = LY + (LH - h) / 2, x0 = nx - w / 2;
                c.Fill(x0, ny + 2, w + 1, h, Pal.A(Pal.Outline, 90)); c.Fill(x0 - 1, ny, w + 2, h, Pal.Outline); c.Fill(x0, ny - 1, w, h + 2, Pal.Outline);
                c.Fill(x0, ny, w, h, x.res == 0 ? hong : x.stress ? cam : giay); c.Fill(x0, ny + h - 3, w, 3, x.res == 0 ? hongD : x.stress ? camD : giayD); c.Text(f, x.w, nx, ny + (h - 14) / 2 - 1, Pal.Outline, 1);
            }
            if (flash > 0) c.TextOutlined(u.F12, judge, HITX, LY - 30, sai ? Pal.RedLight : Pal.WallYLight);
            if (t < LEAD) c.TextOutlined(Art.F24, Mathf.CeilToInt(LEAD - t).ToString(), HITX, LY - 40, Pal.White);

            Mg.Bang(u, Lang.T("Đọc thơ dưới hiên nhà Lan"), Lang.T("Vấp: ") + misses + "/4", misses > 3);
            Mg.Thanh(u, 20, 24, Lang.T("Tim Lan"), 180, heart / 100f, heart > 66 ? Pal.RedLight : heart > 33 ? Pal.OrangeLight : Pal.ConcreteLight);
            c.TextOutlined(u.F10, u.Fit(u.F10, bubble + (finished ? "  " + Lang.T("Điểm ") + score + "/" + max : ""), SW - 40), SW / 2, LY + LH + 5, Pal.WallYLight);
            if (!finished) c.TextOutlined(u.F10, Lang.T("Bấm SPACE đúng lúc chữ chạm vạch · chữ to là nhịp nhấn"), SW / 2, LY + LH + 21, Pal.White);
            else if (Mg.TiepTuc(u, LY + LH + 21)) onEnd(won);
        }

        bool VuaHay(int l) { int ok = 0, all = 0; foreach (var x in notes) if (x.line == l) { all++; if (x.res > 0) ok++; } return all > 0 && ok / (float)all >= .75f; }
    }
}
