// Hai trò nướng của bản giờ thật, cận cảnh nên cả cảnh cùng phóng 4.
// Nướng xiên (lễ ẩm thực, LeKhu.cs): hai cái lò, mỗi lò hai phần cho một khách. Mặt úp xuống than chín dần, bấm là lật, hai mặt chín rồi thì bấm nữa là gắp ra. Người thích vàng đều, người thích cháy cạnh. Không tính giờ, để lâu thì khét.
// Kẹo dẻo (lửa trại Hồ Trăng Rằm, M7.cs): đè thì hạ que xuống gần lửa, thả thì nhấc lên. Lửa lâu lâu bùng cao, để kẹo trong lửa là cháy.
// Hình: art/src/make_mg_le_v23.py nuong(), keo().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    /// <summary>độ chín chung cho hai trò: 0 sống, 1 vàng đều, 1.5 cháy cạnh, từ 1.95 là khét</summary>
    static class Chin
    {
        public const float SONG = .7f, SEM = 1.28f, KHET = 1.95f, HET = 2.2f;
        static readonly (float toi, Color32 mau)[] Mau = { (SONG, new Color32(0xf2, 0xa0, 0x97, 255)), (.85f, new Color32(0xf6, 0xd8, 0xa0, 255)), (SEM, new Color32(0xf2, 0xb8, 0x4c, 255)), (KHET, new Color32(0xa8, 0x60, 0x34, 255)), (9, new Color32(0x4c, 0x38, 0x3c, 255)) };
        /// <summary>thanh đo độ chín, khung trắng là khoảng vừa ý, mũi tên chỉ chỗ đang tới</summary>
        public static void Thanh(Canvas32 c, int cx, int y, int w, float v, float a, float b)
        {
            int x = cx - w / 2, x0 = x; c.Fill(x - 2, y - 2, w + 4, 10, Pal.Outline);
            foreach (var (toi, mau) in Mau) { int x1 = x + Mathf.RoundToInt(Mathf.Min(HET, toi) / HET * w); c.Fill(x0, y, x1 - x0, 6, mau); x0 = x1; }
            int xa = x + Mathf.RoundToInt(a / HET * w), xb = x + Mathf.RoundToInt(b / HET * w); c.Fill(xa - 1, y - 4, xb - xa + 2, 2, Pal.White); c.Fill(xa - 1, y + 8, xb - xa + 2, 2, Pal.White); c.Fill(xa - 2, y - 4, 2, 14, Pal.White); c.Fill(xb, y - 4, 2, 14, Pal.White);
            int m = x + Mathf.RoundToInt(Mathf.Clamp(v, 0, HET) / HET * w); for (int i = 0; i < 4; i++) c.Fill(m - 4 + i, y - 11 + i, 8 - 2 * i, 1, Pal.Outline); c.Fill(m - 1, y - 9, 2, 17, Pal.Outline);
        }
        /// <summary>khói bốc lên từ (x, y): muc 0 không có, 1 mỏng, 2 vừa, 3 đen đặc</summary>
        public static void Khoi(Canvas32 c, int x, int y, int muc, float t)
        {
            if (muc <= 0) return; int n = 2 + muc * 2; var m = muc >= 3 ? new Color32(70, 62, 74, 255) : new Color32(226, 224, 232, 255);
            for (int i = 0; i < n; i++)
            {
                float k = (t * (.34f + muc * .06f) + i / (float)n + i * .13f) % 1; int s = 4 * (k < .3f ? 1 : k < .7f ? 2 : 3), px = x + Mathf.RoundToInt((Mathf.Sin(i * 2.3f + k * 5) * (4 + k * 12)) / 4) * 4, py = y - Mathf.RoundToInt(k * (50 + muc * 12) / 4) * 4;
                c.Fill(px - s / 2, py - s / 2, s, s, Pal.A(m, (byte)((muc >= 3 ? 190 : 80 + muc * 30) * (1 - k))));
            }
        }
    }

    public class SkewerGrill : FairGame
    {
        const int Z = 4, DAY = 298, CHAN = 222, KHACH = 4;                 // đáy lò, chân khách, cả lượt mấy khách
        const float MOT = 5.8f, DI = 1.3f, AN = 2.7f;                      // vàng một mặt mất mấy giây; khách đi vô; ăn thử rồi mới về
        static readonly int[] LX = { 212, 428 };                           // giữa hai cái lò

        class Phan { public float a, b, xoay = 9, cho, ra = -1; public bool lat; public bool On => cho <= 0 && ra < 0; public float Duoi => lat ? b : a; public float Tren => lat ? a : b; }
        class Khach { public Ai ai; public bool sem; public readonly Phan[] p = { new Phan { cho = .3f }, new Phan { cho = 2.1f } }; public int pha; public float t, diem; } // pha: 0 đi vô, 1 đứng chờ, 2 ăn thử, 3 đi về
        public class Ai { public string hinh, vang, sem, ngon, tam, khet; }
        static readonly Tr<Ai[]> _Ds = new Tr<Ai[]>(() => new[]
        {
            new Ai { hinh = "ped-chimai", vang = Lang.T("Cho chị hai xiên chín vàng nha em."), sem = Lang.T("Của chị em nướng cháy cạnh chút nha."), ngon = Lang.T("Ngon quá, lát chị mua thêm đem về."), tam = Lang.T("Ăn cũng được đó em."), khet = Lang.T("Khét quá em ơi, để chị gỡ bớt ra.") },
            new Ai { hinh = "ped-uncle", vang = Lang.T("Vàng đều hai mặt cho chú nghen con."), sem = Lang.T("Để lửa lâu chút nghen, chú thích cháy cạnh."), ngon = Lang.T("Đúng ý chú rồi đó con."), tam = Lang.T("Được rồi, bữa sau canh kỹ hơn chút nghen."), khet = Lang.T("Đen thui rồi con ơi.") },
            new Ai { hinh = "ped-girl", vang = Lang.T("Em ăn chín vàng thôi nha, đừng để khét."), sem = Lang.T("Anh nướng hơi cháy cháy cho em nha."), ngon = Lang.T("Thơm quá trời, cảm ơn anh nha!"), tam = Lang.T("Dạ được rồi anh, em ăn luôn cho nóng."), khet = Lang.T("Trời, khét hết rồi anh ơi.") },
            new Ai { hinh = "ped-nonla", vang = Lang.T("Cô ăn vàng đều thôi, đừng để khét nghen con."), sem = Lang.T("Nướng kỹ kỹ cho cô, cháy cạnh ăn mới thơm."), ngon = Lang.T("Khéo tay dữ ha, ngon lắm con."), tam = Lang.T("Được rồi con, cô ăn hết mà."), khet = Lang.T("Thôi để cô lột lớp cháy ra, bỏ thì uổng.") },
            new Ai { hinh = "ped-man", vang = Lang.T("Anh lấy một phần, chín vàng nha em."), sem = Lang.T("Nướng già lửa giùm anh nha."), ngon = Lang.T("Ngon đó em, để anh kêu mấy đứa kia ra ăn."), tam = Lang.T("Ổn rồi em."), khet = Lang.T("Hơi khét rồi em ơi.") },
        });

        readonly Khach[] kh = new Khach[2]; readonly List<Khach> hang = new List<Khach>(); readonly float[] nong = new float[4];
        int sel, ve; float tong, utT; string ut;

        public SkewerGrill(Action<int> done) : base(Lang.T("Nướng xiên"), "", done)
        {
            toiDa = 3;             var ds = new List<Ai>(_Ds.V); int s0 = Random.Range(0, 2);
            for (int i = 0; i < KHACH; i++) { int k = Random.Range(0, ds.Count); hang.Add(new Khach { ai = ds[k], sem = (i + s0) % 2 == 1 }); ds.RemoveAt(k); }
            for (int i = 0; i < 4; i++) nong[i] = Random.Range(.88f, 1.14f); // than chỗ nóng chỗ nguội
            hang[1].t = -1.6f; Ut(Lang.T("Mặt dưới vàng thì con lật lại. Hai mặt vàng rồi thì gắp ra cho khách nghen."), 6);
            kh[0] = hang[0]; kh[1] = hang[1]; hang.RemoveRange(0, 2);
        }

        /// <summary>một mặt được mấy điểm: vừa ý 1, hơi lệch nửa, còn lại không</summary>
        public static float Cham(float v, bool sem) { var (a, b) = Khoang(sem); return v >= a && v <= b ? 1 : v >= a - .2f && v <= b + .22f ? .5f : 0; }
        static (float a, float b) Khoang(bool sem) => sem ? (1.3f, 1.72f) : (.85f, 1.25f);
        public static int Ve(float d) => d >= 14 ? 3 : d >= 8 ? 2 : 1; // tổng 16 mặt
        void Ut(string s, float giay) { ut = s; utT = giay; }
        Phan P(int i) => kh[i / 2]?.p[i % 2];
        static int X(int i) => LX[i / 2] + (i % 2 * 2 - 1) * 20;
        bool Co(int i) => kh[i / 2] is Khach k && k.pha == 1 && k.p[i % 2].On;

        // cho bài tự thử
        public int TestVe => ve; public float TestTong => tong; public bool TestCo(int i) => Co(i); public float TestDuoi(int i) => P(i).Duoi; public bool TestSem(int i) => kh[i / 2].sem; public bool TestLat(int i) => P(i).lat;

        /// <summary>bấm vô phần thứ i: mặt dưới còn sống thì thôi, chưa lật thì lật, lật rồi thì gắp ra</summary>
        public void Bam(int i)
        {
            if (over || i < 0 || i > 3 || !Co(i)) return; sel = i; var p = P(i);
            if (p.xoay < .3f) return;
            if (p.Duoi < Chin.SONG) { Ut(p.lat ? Lang.T("Khoan con, mặt dưới còn sống đó.") : Lang.T("Chưa chín mà con, để thêm chút."), 1.8f); Sfx.Play("click", .4f, .7f); return; }
            if (!p.lat) { p.lat = true; p.xoay = 0; Synth.Xeo(); return; }
            p.ra = 0; Sfx.Play("pick", .7f);
        }

        protected override void Step(float dt)
        {
            utT -= dt; bool khet = false;
            for (int i = 0; i < 2; i++)
            {
                var k = kh[i]; if (k == null) { if (hang.Count > 0) { kh[i] = hang[0]; hang.RemoveAt(0); } continue; }
                k.t += dt;
                if (k.pha == 0) { if (k.t >= DI) { k.pha = 1; k.t = 0; } continue; }
                if (k.pha == 3) { if (k.t >= DI) kh[i] = null; continue; }
                if (k.pha == 2) { if (k.t >= AN) { k.pha = 3; k.t = 0; } continue; }
                bool het = true;
                for (int j = 0; j < 2; j++)
                {
                    var p = k.p[j]; p.xoay += dt; if (p.ra >= 0) { p.ra += dt; if (p.ra < .5f) het = false; continue; }
                    het = false; if (p.cho > 0) { if ((p.cho -= dt) <= 0) Synth.Xeo(); continue; }
                    float v = dt / MOT * nong[i * 2 + j]; if (p.lat) p.b += v; else p.a += v; if (p.Duoi > Chin.SEM + .32f && !(k.sem && p.Duoi < 1.72f)) khet = true;
                }
                if (!het) continue;
                k.pha = 2; k.t = 0; ve++; foreach (var p in k.p) k.diem += Cham(p.a, k.sem) + Cham(p.b, k.sem); tong += k.diem; Sfx.Play(k.diem >= 3 ? "coin" : k.diem >= 1.5f ? "pick" : "lose", .6f);
            }
            if (khet && utT <= -1.5f) Ut(Lang.T("Coi chừng khét con ơi!"), 1.6f);
            if (ve >= KHACH && kh[0] == null && kh[1] == null) { End(Ve(tong)); return; }
            if (Inp.Down(K.Left)) Doi(-1); if (Inp.Down(K.Right)) Doi(1); if (!Co(sel)) { for (int i = 1; i < 4; i++) { int a = sel + i, b = sel - i; if (a < 4 && Co(a)) { sel = a; break; } if (b >= 0 && Co(b)) { sel = b; break; } } }
            if (space) Bam(sel); else if (Inp.Click) for (int i = 0; i < 4; i++) if (new RectInt(X(i) - 26, DAY - 120, 52, 146).Contains(Inp.Mouse2)) { Bam(i); break; }
        }
        void Doi(int d) { for (int i = sel + d; i >= 0 && i < 4; i += d) if (Co(i)) { sel = i; Sfx.Play("click", .4f); return; } }

        protected override void Paint(Ui u, Canvas32 c) { }
        static string Hinh(float v) => "nx-xien-" + (v < Chin.SONG ? "song" : v < Chin.SEM ? "vang" : v < Chin.KHET ? "sem" : "khet");

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; c.Nen2(Mg.Hinh(Mg.BanNgay ? "nx-nen" : "nx-nen-dem"), 0, 0, Mg.Toi);
            float qua = (veT * 46 + 120) % 1500; if (qua < 760) TopView.Person(c, (int)((veT * 46 + 120) / 1500) % 2 == 0 ? "ped-lan" : "ped-tit", TopView.RIGHT, (int)(veT * 6) % 4, (int)qua - 60, 200, Z); // người đi ngang phía sau
            for (int i = 0; i < 2; i++) // khách đứng bên kia lò
            {
                if (!(kh[i] is Khach k)) continue; int ben = i == 0 ? -1 : 1; float d = k.pha == 0 ? 1 - Mathf.Clamp01(k.t / DI) : k.pha == 3 ? Mathf.Clamp01(k.t / DI) : 0; int x = LX[i] + Mathf.RoundToInt(ben * d * 300); bool di = k.pha == 0 || k.pha == 3;
                TopView.Person(c, k.ai.hinh, !di ? TopView.DOWN : ben < 0 == (k.pha == 0) ? TopView.RIGHT : TopView.LEFT, di ? (int)(veT * 8) % 4 : 1, x, CHAN - (k.pha == 2 && k.diem >= 3 ? Nhun(i) : 0), Z);
            }
            TopView.Person(c, "ped-ut", TopView.RIGHT, 1, 66, 264, Z); TopView.Blit(c, Mg.Hinh("nx-ban"), 34, 330, Z);
            for (int i = 0; i < 2; i++) // hai cái lò, xiên nằm trên vỉ
            {
                TopView.Shadow(c, LX[i], DAY, 46); TopView.Blit(c, Mg.Hinh("nx-lo"), LX[i], DAY, Z);
                if (!(kh[i] is Khach k)) continue;
                for (int j = 0; j < 2; j++)
                {
                    var p = k.p[j]; int q = i * 2 + j, x = X(q); if (p.cho > 0 || k.pha == 0 || k.pha >= 2) continue;
                    if (p.ra >= 0) { if (p.ra < .5f) { float r = p.ra * 2; TopView.Blit(c, Mg.Hinh(Hinh(p.Tren)), Mathf.RoundToInt(Mathf.Lerp(x, LX[i], r)), Mathf.RoundToInt(Mathf.Lerp(DAY - 34, CHAN - 24, r) - Mathf.Sin(r * Mathf.PI) * 26), Z); } continue; }
                    float nhay = p.xoay < .3f ? Mathf.Sin(p.xoay / .3f * Mathf.PI) * 24 : 0; float tren = p.xoay < .15f ? p.Duoi : p.Tren;
                    TopView.Blit(c, Mg.Hinh(Hinh(tren)), x, DAY - 34 - Mathf.RoundToInt(nhay / 4) * 4, Z, p.lat);
                    Chin.Khoi(c, x, DAY - 88, p.Duoi < Chin.SONG ? 0 : p.Duoi < Chin.SEM ? 1 : p.Duoi < Chin.KHET - .2f ? 2 : 3, veT + q * .7f);
                }
            }
            int cam = (int)(veT * 2.2f) % 2; TopView.Person(c, "shipper", TopView.LEFT, 1, 566, 322, Z); // mình đứng đầu lò
            for (int i = 0; i < 4; i++)
            {
                if (!Co(i)) continue; var p = P(i); var (a, b) = Khoang(kh[i / 2].sem); Chin.Thanh(c, X(i), DAY + 10, 36, p.Duoi, a, b);
                if (i == sel && !over && !Pad.On) Ui.Arrow(c, X(i), DAY - 104 + cam * 2, false);
            }
            for (int i = 0; i < 2; i++)
            {
                if (!(kh[i] is Khach k)) continue; string s = k.pha == 1 && k.t < 4.2f ? k.sem ? k.ai.sem : k.ai.vang : k.pha == 2 && k.t > .25f ? k.diem >= 3 ? k.ai.ngon : k.diem >= 1.5f ? k.ai.tam : k.ai.khet : null;
                if (s != null) Mg.Loi(u, s, LX[i], CHAN - 98, 170, i == 0 ? 146 : 6);
            }
            if (utT > 0 && !over) Mg.Loi(u, ut, 66, 166, 118, 6, 142);
            Mg.Bang(u, title, over ? null : string.Format(Lang.T("Khách {0}/{1}"), Mathf.Min(KHACH, ve + 1), KHACH));
            if (!over) u.HintBar(Lang.T("← →: chọn phần · Space: lật, gắp ra"), Ui.SH - 24);
            if (over && KetThuc(u)) Xong();
            return true;
        }
    }

    public class MarshRoast : FairGame
    {
        const int Z = 4, LX = 320, LY = 342;                                 // chỗ đống lửa
        const float XA = 1, SAT = 0;                                          // que nhấc cao nhất, hạ thấp nhất
        float cao = XA, chin, bung, bungT = 3.2f, trong, chay, xongLa = -1; bool de; readonly string noi;

        /// <summary>done nhận mức chín: 1 còn trắng, 2 ngả màu, 5 vàng đều, 3 quá lửa, 4 cháy đen</summary>
        public MarshRoast(Action<int> done) : base(Lang.T("Nướng kẹo dẻo"), "", done) { noi = Random.value < .5f ? Lang.T("Anh hơ từ từ thôi, để sát quá là cháy đó.") : Lang.T("Chừng nào nó vàng thì anh lấy ra liền nha."); }

        /// <summary>ngọn lửa đang cao tới đâu, cùng thước với que</summary>
        public float Lua => .2f + .05f * Mathf.Sin(t * 3.1f) + .04f * Mathf.Sin(t * 7.3f) + (bung > 0 ? Mathf.Sin(Mathf.Clamp01(bung / .9f) * Mathf.PI) * .42f : 0);
        public float Do => chin; public float Cao => cao; public bool Chay => chay > 0; public float Bung => bungT; // bài tự thử
        public static int Muc(float v) => v < .4f ? 1 : v < .85f ? 2 : v <= Chin.SEM ? 5 : v < Chin.KHET ? 3 : 4;
        public void LayRa() { if (!over && xongLa < 0 && t > .5f) { xongLa = 0; Sfx.Play("pick"); } }
        static readonly RectInt Nut = new RectInt(520, 292, 112, 30);

        protected override void Step(float dt)
        {
            if (xongLa >= 0) { cao = Mathf.MoveTowards(cao, 1.25f, dt * 1.6f); if ((xongLa += dt) > .7f) { int m = Muc(chin); ketQua = m == 5 ? Lang.T("Vàng đều rồi!") : m == 1 ? Lang.T("Còn trắng bóc") : m == 2 ? Lang.T("Mới ngả màu") : m == 3 ? Lang.T("Hơi quá lửa") : Lang.T("Cháy đen thui"); End(m); } return; }
            if (enter || Inp.ClickIn(Nut)) { LayRa(); return; }
            de = t > .3f && (Inp.Held(K.Brake) || Inp.MouseHeld && !Nut.Contains(Inp.Mouse2)); cao = Mathf.Clamp(cao + (de ? -.95f : .8f) * dt, SAT, XA);
            if (bung > 0) bung -= dt; else if ((bungT -= dt) <= 0) { bung = .9f; bungT = Random.Range(3.4f, 6f); Synth.Xeo(.4f); }
            float g = cao - Lua; // hở ngọn lửa bao nhiêu
            if (chay > 0) { chin += dt * .5f; if (cao > .75f) { if ((chay -= dt * 1.6f) <= 0) { trong = 0; Sfx.Play("splash", .25f, 1.7f); } } else chay = 1; }
            else { chin += dt * .16f * Mathf.Clamp01(1 - g / .5f); trong = g < 0 ? trong + dt : Mathf.Max(0, trong - dt * 2); if (trong > .5f) { chay = 1; Sfx.Play("boom", .25f, 1.6f); } }
            if (chin > 2.6f) LayRa();
        }

        protected override void Paint(Ui u, Canvas32 c) { }
        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; bool ngay = Mg.BanNgay; c.Nen2(Mg.Hinh(ngay ? "kd-nen" : "kd-nen-dem"), 0, 0, Mg.Toi);
            TopView.Person(c, "ped-be", TopView.RIGHT, 1, 118, 316, Z); TopView.Person(c, "ped-tit", TopView.RIGHT, 1, 196, 330, Z);
            Lua1(c); // đống lửa
            int kx = LX + 4, ky = Mathf.RoundToInt(Mathf.Lerp(LY - 70, LY - 178, cao) / 4) * 4;
            TopView.Person(c, "shipper", TopView.LEFT, 1, 470, 326, Z); // mình cầm que
            for (int v = 0; v < 2; v++) for (int x = kx + 12; x < 452; x += 4) { float k = (x - kx - 12) / (452f - kx - 12); int y = Mathf.RoundToInt((Mathf.Lerp(ky + 2, 292, k) - Mathf.Sin(k * Mathf.PI) * 6) / 4) * 4; if (v == 0) c.Fill(x, y - 4, 4, 12, Pal.Outline); else c.Fill(x, y, 4, 4, x / 4 % 7 == 3 ? new Color32(0x92, 0x5c, 0x42, 255) : new Color32(0xce, 0x96, 0x60, 255)); }
            int muc = chin < .4f ? 0 : chin < .85f ? 1 : chin <= Chin.SEM ? 2 : chin < Chin.KHET ? 3 : 4; TopView.Blit(c, Mg.Hinh("kd-keo-" + muc), kx, ky + 18, Z);
            if (chay > 0) TopView.Blit(c, Mg.Khung("props/m7-campfire", 16, (int)(veT * 12) % KH).Sub(2, 0, 12, 14), kx, ky + 14, Z); // kẹo bắt lửa
            else Chin.Khoi(c, kx, ky - 14, chin < .85f ? 0 : chin <= Chin.SEM ? 1 : chin < Chin.KHET ? 2 : 3, veT);
            if (t < 4.6f && !over) Mg.Loi(u, noi, 196, 224, 170); else if (chay > 0 && !over) Mg.Loi(u, Lang.T("Cháy kìa anh, nhấc lên, thổi đi!"), 196, 224, 170);
            Mg.Bang(u, title); if (!over) { u.c.TextOutlined(u.F10, Lang.T("Độ chín"), 392, 13, Pal.White, 2); Chin.Thanh(c, 510, 18, 220, chin, .85f, Chin.SEM); }
            if (!over && xongLa < 0) { GridShop.WoodBtn(c, Nut, Inp.Over(Nut)); c.TextOutlined(u.F12, Pad.On ? Lang.T("Lấy ra") : Lang.T("Lấy ra (Enter)"), Nut.x + Nut.width / 2, Nut.y + 6, Pal.White); u.HintBar(Lang.T("Đè Space: hạ que xuống gần lửa · thả ra: nhấc lên"), Ui.SH - 24); }
            if (over && KetThuc(u)) Xong();
            return true;
        }
        static int KH => Mathf.Max(1, Art.Img("props/m7-campfire").w / 16);
        void Lua1(Canvas32 c)
        {
            float l = Lua; int k = (int)(veT * 10) % KH; TopView.Shadow(c, LX, LY, 34);
            if (bung > 0) TopView.Blit(c, Mg.Khung("props/m7-campfire", 16, (k + 3) % KH).Sub(0, 0, 16, 18), LX, LY - 20 - Mathf.RoundToInt((l - .2f) * 80 / 4) * 4, Z); // lửa bùng: thêm một ngọn phía trên
            TopView.Blit(c, Mg.Khung("props/m7-campfire", 16, k), LX, LY, Z);
            if (bungT < .45f && bung <= 0) for (int i = 0; i < 6; i++) c.Fill(LX - 30 + (i * 37 + (int)(veT * 40)) % 60 / 4 * 4, LY - 60 - (i * 23 + (int)(veT * 90)) % 70 / 4 * 4, 4, 4, i % 2 == 0 ? Pal.WallYLight : Pal.OrangeLight); // sắp bùng thì tia lửa bắn lên trước
        }
    }
}
