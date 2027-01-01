// Chụp hình giùm bà con ở cổng bông (tuần đường hoa, LeKhu.cs), chỉ bản giờ thật. Vẽ 2x.
// Mỗi lượt ba nhóm khách, mỗi nhóm đứng một chỗ: con voi, cổng bông, con nai. Mình rê khung ngắm, đợi không ai đi ngang, mọi người nhìn máy rồi bấm.
// Tấm nào chưa đẹp thì được chụp lại một lần, lấy tấm đẹp hơn. Không tính giờ. Hình trong khung đúng là khúc cảnh vừa chụp. Nền: art/src/make_mg_le_v23.py chup().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class FlowerPhoto : FairGame
    {
        const int W = 232, H = 168, DAT = 121, NHOM = 3;                     // khung ngắm (điểm màn hình); chân khách đứng (theo nền 320x180); mấy nhóm
        const float DI = 1.5f, NOI = 5;                                      // đi vô, đi ra; lời nhờ hiện mấy giây
        public const int DU = 1, CANH = 2, TRONG = 4, NHIN = 8;             // bốn điều của một tấm hình đẹp
        // ba chỗ đứng: giữa, vùng phải lấy trọn vô hình (theo nền 320x180), tên trong lời nhờ, tên trong bảng
        static readonly (int x, RectInt r)[] Cho = { (54, new RectInt(27, 74, 54, 32)), (160, new RectInt(120, 50, 80, 64)), (250, new RectInt(231, 69, 38, 37)) };
        static readonly Tr<(string noi, string bang)[]> _Ten = new Tr<(string, string)[]>(() => new[] { (Lang.T("con voi"), Lang.T("Có con voi")), (Lang.T("cổng bông"), Lang.T("Có cổng bông")), (Lang.T("con nai"), Lang.T("Có con nai")) });
        static readonly RectInt NutKeu = new RectInt(470, 304, 162, 26);

        class Nhom { public string[] ai; public string nho, dep, lai, thoi; } // ai: người đầu là người nói
        static readonly Tr<Nhom[]> _Ds = new Tr<Nhom[]>(() => new[]
        {
            new Nhom { ai = new[] { "ped-man", "ped-be", "ped-lan" }, nho = Lang.T("Em chụp giùm nhà anh một tấm, lấy luôn {0} vô hình nha. Nhỏ này không chịu đứng yên đâu."), dep = Lang.T("Đẹp quá, để anh rửa ra treo phòng khách. Cảm ơn em!"), lai = Lang.T("Chụp lại giùm anh tấm nữa nha em."), thoi = Lang.T("Được rồi em, có tấm hình kỷ niệm là vui rồi.") },
            new Nhom { ai = new[] { "ped-uncle", "ped-nonla" }, nho = Lang.T("Con chụp giùm cô chú một tấm có {0} nghen. Lâu lắm rồi hai vợ chồng mới đi chơi chung."), dep = Lang.T("Đẹp đó con. Về cô chú rửa ra để đầu giường."), lai = Lang.T("Con bấm lại tấm nữa coi, chú thấy hình như chưa được."), thoi = Lang.T("Thôi vậy cũng được rồi, cảm ơn con nghen.") },
            new Nhom { ai = new[] { "ped-my", "ped-girl", "ped-duy" }, nho = Lang.T("Anh ơi, chụp giùm tụi em một tấm với {0} đi! Đứa nào cũng đòi đứng giữa hết."), dep = Lang.T("Trời ơi đẹp dữ! Anh gửi em liền nha."), lai = Lang.T("Hình như chưa được anh ơi, chụp lại tấm nữa nha."), thoi = Lang.T("Dạ được rồi anh, lát em cắt lại chút là xong.") },
            new Nhom { ai = new[] { "ped-ongtam", "ped-be" }, nho = Lang.T("Con chụp giùm hai ông cháu một tấm với {0}. Nó đòi đi coi bông từ hôm qua tới giờ."), dep = Lang.T("Rõ mặt quá ha. Cảm ơn con nghen."), lai = Lang.T("Con chụp lại giùm ông tấm nữa nghen."), thoi = Lang.T("Được rồi con. Mắt ông mờ, coi tấm nào cũng thấy đẹp.") },
            new Nhom { ai = new[] { "ped-tit", "ped-nhoc" }, nho = Lang.T("Anh chụp em với nó đứng chỗ {0} nha! Nó hay quay đi chỗ khác lắm, anh canh kỹ giùm em."), dep = Lang.T("Ha ha, coi mặt nó kìa! Đẹp quá anh ơi."), lai = Lang.T("Tấm này không tính nha anh, chụp lại đi!"), thoi = Lang.T("Dạ thôi, tại nó nhúc nhích hoài chớ không phải tại anh.") },
            new Nhom { ai = new[] { "ped-thao", "ped-chimai" }, nho = Lang.T("Ủa em cũng ở đây hả? Chụp giùm tụi chị một tấm có {0} nha."), dep = Lang.T("Tấm này để làm hình đại diện được nè, cảm ơn em nha."), lai = Lang.T("Chụp lại tấm nữa nha em, hồi nãy chị chưa kịp cười."), thoi = Lang.T("Được rồi em, coi cũng dễ thương mà.") },
        });
        static readonly string[] QuaLai = { "ped-coba", "ped-boss", "ped-vendor", "ped-ut", "ped-leu", "ped-phuc" };
        class Di { public string ai; public float x, y, v; }

        readonly List<int> cho = new List<int> { 0, 1, 2 }; readonly List<Nhom> hang = new List<Nhom>(); Nhom n; int o, lan, thu = -1, pha, mat, cao, tong; // pha: 0 đi vô, 1 chờ chụp, 2 coi hình, 3 đi về
        readonly float[] ngo = new float[3]; readonly int[] huong = new int[3]; readonly List<Di> di = new List<Di>(); float pt, diT = 2, keuT = -9, chopT; bool bam; Img hinh; Vector2Int keoTu; float keoX, keoY; bool keo;

        public FlowerPhoto(Action<int> done) : base(Lang.T("Chụp hình giùm"), "", done)
        {
            toiDa = 3; ax = 320; ay = 176; var ds = new List<Nhom>(_Ds.V); for (int i = 0; i < NHOM; i++) { int k = Random.Range(0, ds.Count); var a = ds[k]; hang.Add(a); ds.RemoveAll(x => x == a || Array.Exists(x.ai, q => Array.IndexOf(a.ai, q) >= 0)); }
            for (int i = 2; i > 0; i--) { int k = Random.Range(0, i + 1); (cho[i], cho[k]) = (cho[k], cho[i]); } Toi();
        }
        void Toi() { if (++thu >= NHOM) { n = null; return; } n = hang[thu]; o = cho[thu]; lan = cao = 0; pha = 0; pt = 0; for (int i = 0; i < 3; i++) { ngo[i] = Random.Range(.6f, 2.2f); huong[i] = TopView.DOWN; } }

        // ---------- bốn điều ----------
        int MX(int i) { int m = n.ai.Length; i = o < 2 ? m - 1 - i : i; return 2 * (Cho[o].x + (m == 2 ? i * 24 - 12 : i * 22 - 22)); } // người nói đứng phía trong, bong bóng thoại khỏi che con voi, con nai
        RectInt KhungNgam => new RectInt(Mathf.RoundToInt(ax / 2) * 2 - W / 2, Mathf.RoundToInt(ay / 2) * 2 - H / 2, W, H);
        static bool Lot(RectInt a, RectInt b, int cho) => b.x >= a.x - cho && b.y >= a.y - cho && b.xMax <= a.xMax + cho && b.yMax <= a.yMax + cho;
        /// <summary>tấm hình chụp ngay lúc này đạt mấy điều</summary>
        public int Dieu()
        {
            var k = KhungNgam; int d = DU | CANH | TRONG | NHIN; var c = Cho[o].r; if (!Lot(k, new RectInt(c.x * 2, c.y * 2, c.width * 2, c.height * 2), 6)) d &= ~CANH;
            for (int i = 0; i < n.ai.Length; i++) { if (!Lot(k, new RectInt(MX(i) - 13, DAT * 2 - 54, 26, 54), 3)) d &= ~DU; if (huong[i] != TopView.DOWN) d &= ~NHIN; }
            foreach (var q in di) if (q.x + 9 > k.x && q.x - 9 < k.xMax && q.y - 50 < k.yMax - 4) d &= ~TRONG;
            return d;
        }
        static int Bits(int v) { int k = 0; for (; v > 0; v >>= 1) k += v & 1; return k; }
        public static int Ve(int tong) => tong >= NHOM * 4 ? 3 : tong >= NHOM * 2 + 2 ? 2 : 1;

        // cho bài tự thử, máy tự chơi
        public bool TestCho => !over && n != null && pha == 1; public bool TestCoi => pha == 2; public int TestTong => tong; public int TestLan => lan; public Vector2 TestTam { get { var r = Cho[o].r; float y0 = Mathf.Min(r.y, DAT - 28); return new Vector2(Mathf.Clamp(Cho[o].x * 2, W / 2 + 4, Ui.SW - W / 2 - 4), y0 + DAT); } } public void TestDat(float x, float y) { ax = x; ay = y; }

        public void Chup() { if (!TestCho || pt < .3f) return; mat = Dieu(); bam = true; pha = 2; pt = 0; chopT = .28f; lan++; int d = Bits(mat); if (d > cao) { tong += d - cao; cao = d; } Sfx.Play("shutter"); }
        /// <summary>kêu mọi người nhìn máy: ngó vô chừng hai giây, kêu hoài thì phải đợi</summary>
        public void Keu() { if (!TestCho || keuT > -1.4f) return; keuT = 2.6f; Sfx.Play("click", .6f, 1.4f); }
        bool Het => cao == 4 || lan >= 2;
        void Qua() { if (pt < .7f) return; hinh = null; pha = Het ? 3 : 1; pt = 0; Sfx.Play("click", .5f); }

        protected override void Step(float dt)
        {
            pt += dt; keuT -= dt; if (chopT > 0) chopT -= dt;
            if (n == null) { End(Ve(tong)); return; }
            if (pha != 2) // coi hình thì cảnh đứng yên
            {
                for (int i = di.Count - 1; i >= 0; i--) { di[i].x += di[i].v * dt; if (di[i].x < -40 || di[i].x > Ui.SW + 40) di.RemoveAt(i); }
                if ((diT -= dt) <= 0 && di.Count < 2) { diT = Random.Range(4.2f, 6.4f); bool p = Random.value < .5f; di.Add(new Di { ai = QuaLai[Random.Range(0, QuaLai.Length)], x = p ? Ui.SW + 30 : -30, y = 2 * Random.Range(134, 147), v = Random.Range(88f, 118f) * (p ? -1 : 1) }); }
                for (int i = 0; i < n.ai.Length; i++) { if (keuT > 0 && keuT < 2.35f) { huong[i] = TopView.DOWN; ngo[i] = Random.Range(.5f, 2.4f); } else if ((ngo[i] -= dt) <= 0) { bool nhin = huong[i] == TopView.DOWN; huong[i] = !nhin ? TopView.DOWN : Random.value < .5f ? TopView.LEFT : TopView.RIGHT; ngo[i] = nhin ? Random.Range(.7f, 1.5f) : Random.Range(1.4f, 3f); } }
            }
            if (pha == 0) { if (pt >= DI) { pha = 1; pt = 0; } }
            else if (pha == 3) { if (pt >= DI) Toi(); return; }
            else if (pha == 2) { if (space || enter || Inp.Click) Qua(); return; }
            // rê khung ngắm: chuột trỏ đâu khung theo đó, ngón tay thì kéo
            var vung = new RectInt(W / 2 + 4, H / 2 + 44, Ui.SW - W - 8, 78);
            if (Pad.On) { if (Inp.Click) { keo = true; keoTu = Inp.Mouse2; keoX = ax; keoY = ay; } else if (!Inp.MouseHeld) keo = false; if (keo) { var m = Inp.Mouse2; ax = Mathf.Clamp(keoX + (m.x - keoTu.x) * 1.3f, vung.x, vung.xMax); ay = Mathf.Clamp(keoY + (m.y - keoTu.y) * 1.3f, vung.y, vung.yMax); } }
            else Aim(dt, vung, 230);
            if (pha != 1) return;
            if (enter || !Pad.On && Inp.ClickIn(NutKeu)) { Keu(); return; }
            if (space || !Pad.On && Inp.Click) Chup();
        }

        protected override void Paint(Ui u, Canvas32 c) { }
        static readonly byte[][] bang = { new byte[256], new byte[256], new byte[256] };
        /// <summary>làm tối khúc cảnh từ (x0, y0) tới (x1, y1), toạ độ chẵn. Cảnh vẽ 2x nên bốn điểm một lần cho nhẹ máy</summary>
        static void Mo(Canvas32 c, int x0, int y0, int x1, int y1, int a)
        {
            var o = Pal.Outline; for (int j = 0; j < 256; j++) { bang[0][j] = (byte)((j * (256 - a) + o.r * a) >> 8); bang[1][j] = (byte)((j * (256 - a) + o.g * a) >> 8); bang[2][j] = (byte)((j * (256 - a) + o.b * a) >> 8); }
            var r = bang[0]; var g = bang[1]; var b = bang[2]; var buf = c.buf; for (int y = y0; y < y1; y += 2) for (int x = x0, i = y * Ui.SW + x0; x < x1; x += 2, i += 2) { var p = buf[i]; p.r = r[p.r]; p.g = g[p.g]; p.b = b[p.b]; buf[i] = buf[i + 1] = buf[i + Ui.SW] = buf[i + Ui.SW + 1] = p; }
        }
        static void Vien(Canvas32 c, RectInt r, Color32 m) // bốn góc khung ngắm
        {
            foreach (int x in new[] { r.x, r.xMax - 26 }) foreach (int y in new[] { r.y, r.yMax - 3 }) c.Fill(x, y, 26, 3, m);
            foreach (int x in new[] { r.x, r.xMax - 3 }) foreach (int y in new[] { r.y, r.yMax - 26 }) c.Fill(x, y, 3, 26, m);
        }

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; c.Nen2(Mg.Hinh(Mg.BanNgay ? "ch-nen" : "ch-nen-dem"), 0, 0, Mg.Toi); var k = KhungNgam;
            if (n != null)
            {
                bool dang = pha == 0 || pha == 3; float e = pha == 0 ? 1 - Mathf.Clamp01(pt / DI) : pha == 3 ? Mathf.Clamp01(pt / DI) : 0; int ben = Cho[o].x < 160 ? -1 : 1; float xa = (ben < 0 ? Cho[o].x + 40 : 360 - Cho[o].x) * 2;
                for (int i = 0; i < n.ai.Length; i++) TopView.Person(c, n.ai[i], !dang ? huong[i] : ben < 0 == (pha == 0) ? TopView.RIGHT : TopView.LEFT, dang ? (int)(veT * 8 + i) % 4 : 1, MX(i) + Mathf.RoundToInt(ben * e * xa), DAT * 2 - (pha == 2 && cao == 4 ? Nhun(i) : 0));
            }
            di.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var q in di) TopView.Person(c, q.ai, q.v > 0 ? TopView.RIGHT : TopView.LEFT, (int)(veT * 7) % 4, Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y));
            if (bam) { bam = false; hinh = new Img(W, H); for (int y = 0; y < H; y++) Array.Copy(c.buf, (k.y + y) * Ui.SW + k.x, hinh.px, y * W, W); }
            if (pha == 1 || pha == 0)
            {
                Mo(c, 0, 42, Ui.SW, k.y, 84); Mo(c, 0, k.yMax, Ui.SW, Ui.SH - 24, 84); Mo(c, 0, k.y, k.x, k.yMax, 84); Mo(c, k.xMax, k.y, Ui.SW, k.yMax, 84);
                for (int i = 1; i < 3; i++) { c.Fill(k.x + W * i / 3, k.y + 4, 1, H - 8, Pal.A(Pal.White, 70)); c.Fill(k.x + 4, k.y + H * i / 3, W - 8, 1, Pal.A(Pal.White, 70)); }
                Vien(c, k, Pal.White);
            }
            TopView.Person(c, "shipper", TopView.UP, 1, Mathf.RoundToInt(Mathf.Lerp(320, ax, .7f)), 356); // mình đứng phía trước cầm máy
            if (n != null && pha == 1 && pt < NOI && lan == 0) Mg.Loi(u, string.Format(n.nho, _Ten.V[o].noi), MX(0), DAT * 2 - 58, 210, o < 2 ? MX(0) - 6 : 6, o < 2 ? Ui.SW - 6 : MX(0) + 6);
            if (keuT > .9f && pha == 1) Mg.Loi(u, Lang.T("Mọi người nhìn vô đây nha! Một, hai, ba!"), Mathf.RoundToInt(Mathf.Lerp(320, ax, .7f)), 300, 300);
            if (pha == 2 && hinh != null) CoiHinh(u, c);
            if (chopT > 0) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.White, (byte)(chopT / .28f * 230))); // đèn chớp
            Mg.Bang(u, title, over || n == null ? null : string.Format(Lang.T("Nhóm {0}/{1}"), thu + 1, NHOM));
            if (!over && n != null && pha != 2) { if (!Pad.On && pha == 1) { GridShop.WoodBtn(c, NutKeu, Inp.Over(NutKeu)); c.TextOutlined(u.F10, Lang.T("Kêu nhìn máy (Enter)"), NutKeu.x + NutKeu.width / 2, NutKeu.y + 6, Pal.White); } u.HintBar(Lang.T("Mũi tên, chuột: rê máy · Enter: kêu nhìn máy · Space: chụp"), Ui.SH - 24); }
            if (over && KetThuc(u)) Xong();
            return true;
        }

        // tấm hình vừa chụp với bốn điều đạt hay chưa, người trong nhóm nói một câu
        void CoiHinh(Ui u, Canvas32 c)
        {
            float r = Mathf.Clamp01((pt - .12f) * 4); if (r <= 0) return; Mo(c, 0, 42, Ui.SW, Ui.SH, (int)(120 * r));
            int x = 40, y = Mathf.RoundToInt(Mathf.Lerp(-220, 66, 1 - (1 - r) * (1 - r))); c.Fill(x + 3, y + 4, W + 20, H + 34, Pal.A(Pal.Outline, 120)); c.Fill(x - 1, y - 1, W + 22, H + 36, Pal.Outline); c.Fill(x, y, W + 20, H + 34, Pal.White); c.Fill(x + 9, y + 9, W + 2, H + 2, Pal.Outline); TopView.Blit(c, hinh, x + 10 + W / 2, y + 10 + H, 1);
            GridShop.Wood(c, 330, 66, 270, 112); var ds = new[] { (DU, Lang.T("Đủ người")), (CANH, _Ten.V[o].bang), (TRONG, Lang.T("Không ai đi ngang")), (NHIN, Lang.T("Ai cũng nhìn máy")) };
            for (int i = 0; i < 4; i++) { bool co = (mat & ds[i].Item1) != 0; int q = 78 + i * 24; Dau(c, 346, q, co); c.TextOutlined(u.F12, ds[i].Item2, 372, q - 1, co ? Pal.White : Pal.RedLight, 0); }
            TopView.Person(c, n.ai[0], TopView.DOWN, 1, 366, 318); Mg.Loi(u, cao == 4 ? n.dep : lan < 2 ? n.lai : n.thoi, 366, 256, 210, 330);
            if (pt > .7f) { var nut = new RectInt(430, 298, 160, 24); GridShop.WoodBtn(c, nut, Inp.Over(nut)); c.TextOutlined(u.F10, Het ? Lang.T("Tiếp tục (Enter)") : Lang.T("Chụp lại (Enter)"), nut.x + nut.width / 2, nut.y + 5, Pal.White); }
        }
        static void Dau(Canvas32 c, int x, int y, bool co) // dấu tích hay dấu gạch chéo, cỡ 14
        {
            var m = co ? Pal.TealLight : Pal.RedLight; for (int v = 0; v < 2; v++) { int o = v == 0 ? 1 : 0; var q = v == 0 ? Pal.Outline : m; if (co) { for (int i = 0; i < 5; i++) c.Fill(x + i - o, y + 7 + i - o, 3 + 2 * o, 3 + 2 * o, q); for (int i = 0; i < 9; i++) c.Fill(x + 4 + i - o, y + 11 - i - o, 3 + 2 * o, 3 + 2 * o, q); } else for (int i = 0; i < 11; i++) { c.Fill(x + i - o, y + 1 + i - o, 3 + 2 * o, 3 + 2 * o, q); c.Fill(x + 10 - i - o, y + 1 + i - o, 3 + 2 * o, 3 + 2 * o, q); } }
        }
    }
}
