// Minigame "Đọc thơ dưới hiên nhà Lan" (poem_rhythm, sự kiện cupid_doc_tho).
// Bài lục bát 4 câu của Minh: mỗi tiếng là một nốt trôi từ phải sang trái, bấm Space đúng lúc nốt chạm vạch.
// Tiếng chẵn (2-4-6-8) là nhịp nhấn của lục bát: nốt to, điểm gấp đôi. Lệch nhịp hoặc bỏ lỡ = "vấp".
// Thắng khi đủ 55% điểm và vấp không quá 4 lần. Tim của Lan lên xuống theo từng tiếng; hết mỗi câu Lan phản ứng.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class PoemRhythm : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        class Note { public string w; public float at; public bool stress; public int line; public int res = -1; } // res: -1 chưa, 0 vấp, 1 được, 2 hay

        static string[] Poem => _Poem.V;
        static readonly Tr<string[]> _Poem = new Tr<string[]>(() => new string[]
        {
            Lang.T("Em là nắng sớm sân trường"),
            Lang.T("Anh là cơn gió lạc đường tìm em"),
            Lang.T("Gió qua phố nhỏ êm đềm"),
            Lang.T("Chỉ mong nắng ghé bên thềm nhà anh"),
        });
        const float BEAT = .46f, LINE_GAP = .9f, LEAD = 2.2f; // LEAD: giây đếm ngược trước tiếng đầu
        const float PERFECT = .09f, GOOD = .18f;
        const int HITX = 150, SPEED = 150;               // vạch bấm và tốc độ trôi (px/giây)

        readonly List<Note> notes = new List<Note>();
        readonly Action<bool> onEnd;
        float t, heart = 50, flash;
        int misses, score, max, lineShown = -1;
        string judge = "", bubble = Lang.T("(Lan mở cửa, nhìn bạn và bó hoa)");
        bool finished, won;

        public PoemRhythm(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            float at = LEAD;
            for (int l = 0; l < Poem.Length; l++)
            {
                var ws = Poem[l].Split(' ');
                for (int i = 0; i < ws.Length; i++)
                {
                    bool st = i % 2 == 1; // tiếng 2, 4, 6, 8
                    notes.Add(new Note { w = ws[i], at = at, stress = st, line = l });
                    max += st ? 4 : 2;
                    at += BEAT;
                }
                at += LINE_GAP;
            }
        }

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == -2 || n == 0) onEnd(won); return; }
            if (n != -2 || t < LEAD - GOOD) return; // chưa tới tiếng đầu: bỏ qua
            // nốt gần nhất chưa chấm trong cửa sổ GOOD
            Note best = null;
            float bd = GOOD;
            foreach (var x in notes)
                if (x.res < 0 && Mathf.Abs(x.at - t) <= bd) { bd = Mathf.Abs(x.at - t); best = x; }
            if (best == null) { Stumble(null); return; } // bấm lúc không có nốt: vấp
            best.res = bd <= PERFECT ? 2 : 1;
            int pts = (best.res == 2 ? 2 : 1) * (best.stress ? 2 : 1);
            score += pts;
            heart = Mathf.Min(100, heart + (best.res == 2 ? 4 : 2) * (best.stress ? 1.5f : 1));
            judge = best.res == 2 ? Lang.T("Hay!") : Lang.T("Được");
            flash = .25f;
        }

        void Stumble(Note n)
        {
            if (n != null) n.res = 0;
            misses++;
            heart = Mathf.Max(0, heart - 7);
            judge = Lang.T("Vấp!");
            flash = .25f;
        }

        void Tick(float dt)
        {
            if (finished) return;
            t += dt;
            foreach (var x in notes)
                if (x.res < 0 && t - x.at > GOOD) Stumble(x);
            // phản ứng của Lan khi đọc xong một câu
            for (int l = lineShown + 1; l < Poem.Length; l++)
            {
                var last = notes.FindLast(x => x.line == l);
                if (last.res < 0) break;
                lineShown = l;
                int ok = 0, all = 0;
                foreach (var x in notes) if (x.line == l) { all++; if (x.res > 0) ok++; }
                float r = ok / (float)all;
                string[] good = { Lang.T("(Lan bụm miệng cười)"), Lang.T("(Lan đỏ mặt, cúi xuống nhìn bó hoa)"), Lang.T("(Lan ngẩn người một chút)"), Lang.T("(Lan cười tủm tỉm)") };
                string[] bad = { Lang.T("(Lan nhíu mày)"), Lang.T("(Hàng xóm ló đầu ra nhìn)"), Lang.T("(Lan cố nhịn cười)"), Lang.T("(Có tiếng ai đó bấm quay video)") };
                bubble = r >= .75f ? good[l % good.Length] : bad[l % bad.Length];
            }
            if (notes[notes.Count - 1].res >= 0 && t > notes[notes.Count - 1].at + .6f)
            {
                finished = true;
                won = score >= max * .55f && misses <= 4;
                bubble = won ? Lang.T("Lan cầm bó hoa, im lặng một lúc lâu...") : Lang.T("Lan cười sặc. Bạn đọc vấp ") + misses + Lang.T(" lần.");
            }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            flash = Mathf.Max(0, flash - dt);
            if (Mg.Co("tho")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.A(Pal.Night, 225));
            c.TextOutlined(u.F12, Lang.T("Đọc thơ dưới hiên nhà Lan"), SW / 2, 6, Pal.White);
            c.TextOutlined(u.F10, Lang.T("Bấm SPACE đúng lúc chữ chạm vạch · chữ to là nhịp nhấn"), SW / 2, 22, Pal.ConcreteLight);

            // hiên nhà Lan: mặt trước nhà LimeZu (lz-house-1, phần tầng trệt) phóng x2, phủ màu đêm, cửa hắt đèn vàng
            if (Art.Has("buildings/lz-house-1"))
            {
                var hs = Art.Img("buildings/lz-house-1");
                var front = hs.Sub(0, hs.h - 46, hs.w, 46);
                int hx0 = SW / 2 - front.w; // phóng x2: rộng 192
                c.Fill(hx0 - 30, 140, front.w * 2 + 60, 6, new Color32(0x3a, 0x3a, 0x50, 255)); // vỉa hè
                TopView.Blit(c, front, SW / 2, 142, 2);
                c.Fill(hx0, 50, front.w * 2, 92, Pal.A(Pal.Night, 80));
                c.Fill(hx0 + 60, 96, 34, 46, Pal.A(Pal.WallYLight, 50)); // đèn trong nhà hắt ra cửa
                int fr = ((int)(t * 6)) % 6;
                TopView.Blit(c, Art.Img("anim/ped-lan-idle-down/f" + fr), hx0 + 77, 146, 2);
                TopView.Blit(c, Art.Img("anim/shipper-idle-side/f" + fr), hx0 + 30, 150, 2);
            }

            // shipper (trái) và Lan (phải)
            u.Nine("card", 16, 44, 90, 90);
            c.Blit(Art.Img(misses >= 3 ? "people/portraits/portrait-shipper-sad" : "people/portraits/portrait-shipper"), 21, 49);
            u.Nine("card", SW - 106, 44, 90, 90);
            c.Blit(Art.Img(heart < 35 ? "people/portraits/portrait-lan-sad" : "people/portraits/portrait-lan"), SW - 101, 49);
            c.Text(u.F10, "Lan", SW - 61, 136, Pal.White, 1);
            // tim của Lan
            int hx = SW - 220, hy = 60;
            c.Text(u.F10, Lang.T("Tim Lan"), hx, hy - 14, Pal.White);
            c.Fill(hx, hy, 100, 8, Pal.Outline);
            c.Fill(hx + 1, hy + 1, Mathf.RoundToInt(98 * heart / 100f), 6, heart > 66 ? Pal.RedLight : heart > 33 ? Pal.Orange : Pal.Concrete);
            c.Text(u.F10, Lang.T("Vấp: ") + misses + "/4", hx, hy + 14, misses > 4 ? Pal.RedLight : Pal.White);

            // bài thơ: câu hiện tại, tiếng đã đọc tô màu
            int cur = 0;
            foreach (var x in notes) if (x.at <= t + BEAT * .5f) cur = x.line;
            int py = 160;
            for (int l = Mathf.Max(0, cur - 1); l <= Mathf.Min(Poem.Length - 1, cur + 1); l++)
            {
                int lx = SW / 2 - u.F10.Width(Poem[l]) / 2;
                foreach (var x in notes)
                {
                    if (x.line != l) continue;
                    var col = x.res == 2 ? Pal.WallYLight : x.res == 1 ? Pal.White : x.res == 0 ? Pal.RedLight : l == cur ? Pal.ConcreteLight : Pal.Concrete;
                    lx += c.Text(u.F10, x.w, lx, py, col) + u.F10.Width(" ");
                }
                py += 14;
            }

            // làn nốt
            int ly = 210, lh = 44;
            c.Fill(0, ly, SW, lh, Pal.A(Pal.Outline, 200));
            c.Fill(HITX - 1, ly - 4, 3, lh + 8, flash > 0 ? Pal.WallYLight : Pal.TealLight);
            foreach (var x in notes)
            {
                if (x.res >= 0 && x.res != 0) continue; // đã bấm trúng thì biến mất
                int nx = HITX + Mathf.RoundToInt((x.at - t) * SPEED);
                if (nx < -40 || nx > SW + 40) continue;
                int w = u.F10.Width(x.w) + (x.stress ? 12 : 8), h = x.stress ? 26 : 18;
                int ny = ly + (lh - h) / 2;
                var bg = x.res == 0 ? Pal.Red : x.stress ? Pal.Orange : Pal.Teal;
                c.Fill(nx - w / 2 - 1, ny - 1, w + 2, h + 2, Pal.Outline);
                c.Fill(nx - w / 2, ny, w, h, bg);
                c.Text(u.F10, x.w, nx, ny + (h - 13) / 2 - 1, Pal.White, 1);
            }
            if (flash > 0) c.TextOutlined(u.F12, judge, HITX, ly - 22, judge == Lang.T("Vấp!") ? Pal.RedLight : Pal.WallYLight);
            if (t < LEAD) c.TextOutlined(u.F12, Mathf.CeilToInt(LEAD - t).ToString(), SW / 2, ly - 18, Pal.White);

            // lời dẫn / phản ứng
            u.Nine("panel", 120, 270, SW - 240, 40);
            c.Text(u.F10, u.Fit(u.F10, bubble, SW - 264), SW / 2, 281, Pal.Outline, 1);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, 318, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, 320, Pal.White, 1);
                c.TextOutlined(u.F10, Lang.T("Điểm ") + score + "/" + max, SW / 2, 344, Pal.ConcreteLight);
            }
        }
    }
}
