// Bịt mắt đập niêu (bản giờ thật): quầy ở công viên Biển Hạnh Phúc trong mùa lễ. Năm cái niêu treo trên giàn tre, ba lượt.
// Coi chỗ treo xong thì bị bịt mắt, xoay mấy vòng. Màn hình tối thui, chỉ nghe người đứng ngoài chỉ: người lớn chỉ đúng (chậm một nhịp), con nít hay chỉ bậy. Đi tới chỗ thì đập.
// Hình: art/src/make_mg_v23.py nieu(). Mở từ Fair.cs, vé tính như mấy trò hội chợ.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class PotSmash : FairGame
    {
        const int LUOT = 3, CHAN = 294, XA = 130, TRAI = 112, PHAI = 528; // chân người, xà tre, đi tới đâu là đụng cột
        const float COI = 3.4f, XOAY = 1.7f, GIO = 16, MO_MAT = 2.5f, SAI = 18, TOC = 66;
        static readonly string[] Lon = { "ped-uncle", "ped-chimai", "ped-rau" }, Nho = { "ped-nhoc", "ped-be" };
        static readonly Vector2Int[] Cho = { new Vector2Int(116, 232), new Vector2Int(524, 232), new Vector2Int(320, 150) }; // ba chỗ đứng chỉ, mỗi lượt đổi

        class Nieu { public float x, beT = -1; public int trong, day; } // trong: 0 kẹo, 1 nước, 2 bột
        class Hat { public float x, y, vx, vy, san; public string hinh; public Color32 mau; public int to; } // miếng niêu, kẹo, giọt nước rớt xuống
        readonly Nieu[] nieu = new Nieu[5]; readonly List<Hat> hat = new List<Hat>(); readonly List<float> dau = new List<float>(); // dấu chân trên cát
        int phase, luot, trung, huong = TopView.UP, trungNao = -1; float pt, x = 320, buoc; // phase: 0 coi, 1 bịt mắt xoay vòng, 2 đi, 3 mở mắt coi trúng hụt
        readonly int[] dung = { 0, 1, 2 }; // người thứ i (0 người lớn, 1 2 con nít) đứng chỗ nào
        readonly string[] noi = new string[3]; readonly float[] noiT = { 9, 9, 9 }; int cu = 99, cho = 99; float choT, lauT, nhoT = 1; bool daToi;

        public PotSmash(Action<int> done) : base(Lang.T("Đập niêu"), "", done)
        {
            var tr = new List<int> { 0, 0, 0, 1, 2 }; for (int i = 0; i < 5; i++) { int k = Random.Range(0, tr.Count); nieu[i] = new Nieu { x = 160 + i * 80 + Random.Range(-14, 15), trong = tr[k], day = Random.Range(0, 3) * 4 }; tr.RemoveAt(k); }
        }

        public bool Di => phase == 2 && !over; // đang đi mò: màn cảm ứng hiện nút trái, phải, đập
        public static int Ve(int trung) => trung >= 3 ? 5 : trung == 2 ? 4 : trung == 1 ? 2 : 1;
        Nieu dich; // cái niêu mà người lớn đang chỉ tới: ở xa một chút, đi vài giây mới tới. Đập trúng cái khác cũng tính
        Nieu Gan { get { Nieu g = null; foreach (var q in nieu) if (q.beT < 0 && (g == null || Mathf.Abs(q.x - x) < Mathf.Abs(g.x - x))) g = q; return g; } }
        // cho bài tự thử
        public int TestTrung => trung; public int TestPhase => phase; public float TestLech => dich == null || dich.beT >= 0 ? 0 : dich.x - x; public void TestDat(float px) => x = px;

        void Qua(int p) { phase = p; pt = 0; }

        protected override void Step(float dt)
        {
            pt += dt; foreach (var q in nieu) if (q.beT >= 0) q.beT += dt; for (int i = 0; i < 3; i++) noiT[i] += dt;
            foreach (var h in hat) if (h.y < h.san) { h.vy += 640 * dt; h.x += h.vx * dt; h.y = Mathf.Min(h.san, h.y + h.vy * dt); }
            if (phase == 0) { if (pt > (luot == 0 ? COI : COI - 1) || pt > .5f && (space || enter)) { Qua(1); Sfx.Play("whistle", .5f); } return; }
            if (phase == 1)
            {
                huong = new[] { TopView.UP, TopView.RIGHT, TopView.DOWN, TopView.LEFT }[(int)(pt * 9) % 4]; if (pt < XOAY) return;
                do x = Random.Range(TRAI + 20, PHAI - 20); while (Mathf.Abs(Gan.x - x) < 30); // xoay xong đứng chỗ nào không biết, miễn đừng ngay dưới cái niêu
                dich = null; int co = 0; foreach (var q in nieu) { if (q.beT >= 0) continue; float a = Mathf.Abs(q.x - x); if (a >= 90 && Random.Range(0, ++co) == 0 || co == 0 && (dich == null || a > Mathf.Abs(dich.x - x))) dich = q; }
                for (int i = 2; i > 0; i--) { int j = Random.Range(0, i + 1); (dung[i], dung[j]) = (dung[j], dung[i]); }
                for (int i = 0; i < 3; i++) { noiT[i] = 9; noi[i] = null; } huong = TopView.UP; dau.Clear(); hat.Clear(); cu = cho = 99; choT = lauT = 0; nhoT = 1.2f; daToi = false; Qua(2); return;
            }
            if (phase == 3) { if (pt < MO_MAT) return; if (++luot >= LUOT) End(Ve(trung)); else { x = 320; huong = TopView.UP; Qua(0); } return; }

            float dx = ((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0)) * TOC * dt;
            if (dx != 0)
            {
                float nx = Mathf.Clamp(x + dx, TRAI, PHAI); huong = dx > 0 ? TopView.RIGHT : TopView.LEFT; buoc += Mathf.Abs(nx - x);
                if (buoc > 13) { buoc = 0; dau.Add(x); if (dau.Count > 40) dau.RemoveAt(0); Sfx.Play("click", .12f, .6f); }
                x = nx;
            }
            else huong = TopView.UP;
            Chi(dt, dx > 0 ? 1 : dx < 0 ? -1 : 0); if (space || pt > GIO) Dap();
        }

        // người lớn: đổi ý thì nửa nhịp sau mới la, đứng yên thì lâu lâu nhắc lại.
        // Đang đi tới (di: 1 qua phải, -1 qua trái) thì thấy sắp tới là la liền, vì mình nghe xong còn bước thêm một khúc nữa mới kịp đập.
        void Chi(float dt, int di)
        {
            float d = TestLech, a = Mathf.Abs(d); bool ngay = di == 0 ? a <= 15 : d * di >= -10 && d * di <= 42; if (ngay) daToi = true;
            int nay = ngay ? 0 : (a <= 60 ? 1 : 2) * (d < 0 ? -1 : 1); // 0 ngay đó, 1 chút nữa, 2 còn xa; âm là qua trái
            if (nay != cho) { cho = nay; choT = 0; }
            choT += dt; lauT += dt;
            if (choT >= .22f && nay != cu || lauT > 2.2f)
            {
                bool lo = cu != 99 && nay != 0 && Mathf.Abs(nay) == 1 && (daToi || cu * nay < 0); if (nay != 0) daToi = false; cu = nay; lauT = 0;
                Noi(0, nay == 0 ? Lang.T("Ngay đó, đập đi!") : lo ? Lang.T("Lố rồi, lui lại!") : nay == -1 ? Lang.T("Qua trái chút nữa!") : nay == 1 ? Lang.T("Qua phải chút nữa!") : nay < 0 ? Lang.T("Qua trái đi con!") : Lang.T("Qua phải đi con!"));
            }
            if ((nhoT -= dt) > 0) return; nhoT = Random.Range(1.1f, 1.9f);
            bool bay = Random.value < .7f, trai = d < 0 != bay; int ai = Random.Range(1, 3);
            Noi(ai, bay && Random.value < .35f ? ngay ? Lang.T("Sai rồi, quay lại!") : Lang.T("Tới rồi, đập đi chú!") : trai ? Lang.T("Bên trái kìa chú!") : Lang.T("Bên phải, bên phải!"));
        }
        void Noi(int ai, string s) { noi[ai] = s; noiT[ai] = 0; Sfx.Play("cluck", .22f, ai == 0 ? .8f : 1.7f); }

        public void Dap()
        {
            if (phase != 2) return; var g = Gan; Qua(3); huong = TopView.UP; trungNao = -1;
            if (g == null || Mathf.Abs(g.x - x) > SAI) { msg = Lang.T("Đập hụt rồi!"); Sfx.Play("select", .7f, .7f); return; }
            trungNao = Array.IndexOf(nieu, g); g.beT = 0; trung++; Sfx.Play("crash", .8f, 1.3f); Sfx.Play(g.trong == 1 ? "splash" : "cheer", .7f);
            msg = g.trong == 0 ? Lang.T("Trúng niêu kẹo!") : g.trong == 1 ? Lang.T("Trúng niêu nước, ướt nhẹp rồi!") : Lang.T("Trúng niêu bột rồi!");
            float y = XA + 50 + g.day;
            for (int i = 0; i < 7; i++) hat.Add(new Hat { x = g.x + Random.Range(-12, 13), y = y + Random.Range(-8, 8), vx = Random.Range(-80f, 80f), vy = Random.Range(-130f, -20f), san = CHAN + Random.Range(-14, 24), hinh = "nd-manh" + i % 3 });
            for (int i = 0; i < (g.trong == 0 ? 20 : 34); i++)
                hat.Add(new Hat { x = g.x + Random.Range(-10, 11), y = y + Random.Range(-10, 10), vx = Random.Range(-70f, 70f), vy = Random.Range(-150f, 30f), san = CHAN + Random.Range(-20, 34), hinh = g.trong == 0 ? "nd-keo" + i % 4 : null, mau = g.trong == 1 ? i % 3 == 0 ? Pal.White : Pal.Glass : i % 3 == 0 ? Pal.ConcreteLight : Pal.White, to = Random.Range(1, 3) * 2 });
        }

        protected override void Paint(Ui u, Canvas32 c) { }

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; bool toi = phase == 2 && !over;
            if (toi) VeToi(u); else VeSang(u);
            // mí mắt khép vô, mở ra quanh chỗ đứng
            if (phase == 1 && !over) Man(c, 320, 250, Mathf.Lerp(460, 0, Mathf.Clamp01((pt - .25f) / .8f))); else if (phase == 3 && pt < .35f) Man(c, (int)x, 230, pt / .35f * 620);
            Mg.Bang(u, title, over ? null : toi ? string.Format(Lang.T("Lượt {0}/{1}"), luot + 1, LUOT) + " · " + Mg.Giay(GIO - pt) : string.Format(Lang.T("Lượt {0}/{1}"), Mathf.Min(LUOT, luot + 1), LUOT), toi && GIO - pt < 4);
            for (int i = 0; i < LUOT; i++) if (i < trung) Mg.Dan(c, "nd-nieu", 150 + i * 34, 38); // niêu đã đập được
            if (!over) u.HintBar(phase == 0 ? Lang.T("Nhớ kỹ chỗ treo mấy cái niêu nha") : phase == 1 ? Lang.T("Xoay mấy vòng...") : phase == 2 ? Lang.T("← →: đi qua lại · Space: đập") : msg, Ui.SH - 28);
            if (over && KetThuc(u)) Xong();
            return true;
        }

        // ---------- lúc mở mắt: bãi biển, giàn niêu, bà con ----------
        void VeSang(Ui u)
        {
            var c = u.c; bool vui = phase == 3 && trungNao >= 0 || over && tickets >= 3 && xongT < 3;
            c.Nen2(Mg.Hinh(Mg.BanNgay ? "nd-nen" : "nd-nen-dem"), 0, 0, Mg.Toi);
            // bà con đứng coi hai bên với phía sau giàn
            foreach (var (k, d, q, x0, y0) in new[] { ("ped-uncle", TopView.RIGHT, 0, 44, 262), ("ped-nhoc", TopView.RIGHT, 1, 84, 272), ("ped-rau", TopView.DOWN, 2, 200, 236), ("ped-girl", TopView.DOWN, 3, 490, 236), ("ped-be", TopView.LEFT, 4, 560, 268), ("ped-chimai", TopView.LEFT, 5, 598, 260) })
                TopView.Person(c, k, d, 1, x0, y0 - (vui ? Nhun(q) : 0));
            Mg.Dan(c, "nd-gian", 320, 312);
            for (int i = 0; i < 5; i++)
            {
                var q = nieu[i]; bool be = q.beT >= 0; float lac = be ? Mathf.Sin(q.beT * 9) * 5 * Mathf.Exp(-q.beT * 1.4f) : Mathf.Sin(veT * 1.6f + i * 1.9f) * 1.6f; int day = XA + 62 + q.day;
                for (int y = XA + 12; y < day - (be ? 22 : 24); y += 2) { int lx = Mathf.RoundToInt(q.x + lac * (y - XA) / 62f); c.Fill(lx - 1, y, 2, 2, y % 4 == 0 ? new Color32(0xce, 0x96, 0x60, 255) : new Color32(0x92, 0x5c, 0x42, 255)); }
                Mg.Dan(c, be ? "nd-manh0" : "nd-nieu", q.x + lac, be ? day - 16 : day);
            }
            // chị giữ trò, mình
            bool xoay = phase == 1; int mx = Mathf.RoundToInt(phase == 3 || over ? x : 320);
            if (phase < 3 && !over) { TopView.Person(c, "ped-thao", TopView.LEFT, xoay ? (int)(pt * 6) % 4 : 1, mx + 34, CHAN); if (phase == 0) Mg.Loi(u, luot == 0 ? Lang.T("Nhắm kỹ mấy cái niêu đi rồi chị bịt mắt.") : string.Format(Lang.T("Còn {0} lượt nữa đó em."), LUOT - luot), mx + 34, CHAN - 66, 220); }
            foreach (var h in hat) if (h.san < CHAN) VeHat(c, h);
            int nhay = vui && (over || pt > .4f) ? Nhun(7) : 0; float dap = phase == 3 ? pt : 9;
            TopView.Person(c, "shipper", over || phase == 3 && pt > .5f ? TopView.DOWN : phase == 0 ? TopView.UP : huong, 1, mx, CHAN - nhay);
            if (xoay && pt > .3f) Khan(c, mx, CHAN);
            Mg.Dan(c, "nd-gay", mx + 15, dap < .3f ? CHAN - 58 - (int)(Mathf.Sin(dap / .3f * Mathf.PI) * 16) : CHAN - 6 - nhay);
            foreach (var h in hat) if (h.san >= CHAN) VeHat(c, h);
            if (phase == 3 && pt > .4f && !over) TopView.Blit(c, Mg.Khung("props/mg/emo-" + (trungNao < 0 ? "do-mat" : nieu[trungNao].trong == 0 ? "tim" : "mo-hoi"), 16, (int)(veT * 5) % 2), mx, CHAN - 62 - nhay, 2);
            if (phase == 3 && trungNao >= 0 && nieu[trungNao].trong == 2 && pt < 1.2f) // bột bay mù
                for (int i = 0; i < 9; i++) { int r = 6 + i % 3 * 4 + (int)(pt * 22); Tron(c, (int)(nieu[trungNao].x + Mathf.Sin(i * 2.4f) * (14 + pt * 46)), (int)(CHAN - 70 + Mathf.Cos(i * 1.7f) * (10 + pt * 26)), r, r * 3 / 4, Pal.A(Pal.White, (byte)(110 * (1 - pt / 1.2f)))); }
        }
        static void VeHat(Canvas32 c, Hat h) { if (h.hinh != null) Mg.Dan(c, h.hinh, h.x, h.y); else if (h.y < h.san) c.Fill((int)h.x, (int)h.y, h.to, h.to + 2, h.mau); }

        // khăn đỏ bịt mắt, cột sau ót
        static void Khan(Canvas32 c, int x, int y) { c.Fill(x - 11, y - 45, 22, 7, Pal.Outline); c.Fill(x - 10, y - 44, 20, 5, Pal.Red); c.Fill(x - 10, y - 44, 20, 1, Pal.RedLight); }

        // ---------- lúc bịt mắt: tối thui, chỉ thấy mình với mấy người đang la ----------
        void VeToi(Ui u)
        {
            var c = u.c; c.Fill(0, 0, Ui.SW, Ui.SH, Mg.Toi); const int MX = 320; int my = CHAN + 6;
            var cat = new[] { new Color32(0x3a, 0x30, 0x34, 255), new Color32(0x55, 0x45, 0x3c, 255), new Color32(0x78, 0x60, 0x48, 255) };
            for (int i = 0; i < 3; i++) Tron(c, MX, my, 96 - i * 24, 27 - i * 7, cat[i]);
            foreach (float d in dau) { int dx = Mathf.RoundToInt(d - x); if (Mathf.Abs(dx) < 80) { c.Fill(MX + dx - 3, my + 1, 6, 2, cat[1]); c.Fill(MX + dx - 3, my, 6, 1, cat[0]); } } // dấu chân trôi lại phía sau, biết là mình đang đi
            bool di = huong != TopView.UP; TopView.Person(c, "shipper", huong, di ? (int)(veT * 7) % 4 : 1, MX, my); Khan(c, MX, my); Mg.Dan(c, "nd-gay", MX + (huong == TopView.LEFT ? -15 : 15), my - 6);
            for (int i = 0; i < 3; i++)
            {
                var p = Cho[dung[i]]; bool la = noiT[i] < 1.5f; string k = i == 0 ? Lon[luot % Lon.Length] : Nho[i - 1];
                for (int j = 0; j < 2; j++) Tron(c, p.x, p.y, 40 - j * 14, 12 - j * 4, cat[j]);
                TopView.Person(c, k, p.x < 300 ? TopView.RIGHT : p.x > 340 ? TopView.LEFT : TopView.DOWN, 1, p.x, p.y - (la && noiT[i] < .4f ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(noiT[i] * 16)) * 3) * 2 : 0));
                if (la) Mg.Loi(u, noi[i], p.x, p.y - (i == 0 ? 68 : 60), 200);
            }
        }

        static void Tron(Canvas32 c, int x, int y, int rx, int ry, Color32 m) { for (int j = -ry; j <= ry; j++) { int w = Mathf.RoundToInt(rx * Mathf.Sqrt(1 - j * j / (float)((ry + 1) * (ry + 1)))); c.Fill(x - w, y + j, 2 * w, 1, m); } }
        // tối hết, chừa một vòng tròn bán kính r
        static void Man(Canvas32 c, int x, int y, float r)
        {
            for (int j = 0; j < Ui.SH; j += 2) { float d = j - y; if (Mathf.Abs(d) >= r) { c.Fill(0, j, Ui.SW, 2, Mg.Toi); continue; } int w = Mathf.RoundToInt(Mathf.Sqrt(r * r - d * d) / 2) * 2; if (x - w > 0) c.Fill(0, j, x - w, 2, Mg.Toi); if (x + w < Ui.SW) c.Fill(x + w, j, Ui.SW - x - w, 2, Mg.Toi); }
        }
    }
}
