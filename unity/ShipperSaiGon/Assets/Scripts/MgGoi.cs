// Gói bông giùm chị Thảo (tuần lễ 8/3, LeKhu.cs), chỉ bản giờ thật. Cận cảnh nên cả cảnh cùng phóng 4.
// Mỗi lượt ba khách, khách nói muốn bó bông ra sao thì mình lấy bông trong xô, đổi giấy, rồi buộc nơ giao. Không tính giờ, lỡ tay thì rút bông ra.
// Đúng hết lời dặn thì khách ưng, trật một điều thì khách lấy tạm, trật nữa thì khách buồn. Hình: art/src/make_mg_le_v23.py goi().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class BouquetWrap : FairGame
    {
        const int Z = 4, BAN = 296, BO = 320, DAYBO = 244, KX = 180, KY = 232, KHACH = 3; // đáy bàn; bó bông ở giữa bàn; chỗ khách đứng; cả lượt mấy khách
        public const int NHIEU = 7, DO = 0, HONG = 1, TRANG = 2, XANH = 3, VANG = 4, TIM = 5; // bó nhiều nhất bảy bông; màu bông theo thứ tự xô
        const float DI = 1.2f, NHAN = 3.4f;                                  // khách đi vô, đi về; nhận bông rồi nói một câu mới về
        static int XX(int i) => 116 + i * 76;                                // sáu xô bông
        static int GX(int k) => 412 + k * 48;                                // bốn xấp giấy
        static readonly (int x, int y)[] Cam = { (0, 18), (-7, 19), (7, 19), (-4, 25), (4, 25), (-11, 23), (11, 23) }; // bông thứ mấy cắm ở đâu, tính từ đỉnh giấy
        static readonly RectInt Nut = new RectInt(532, 296, 100, 28);

        /// <summary>một bó bông: màu từng bông, loại giấy (0 trắng, 1 hồng, 2 nâu, 3 xanh)</summary>
        public class Bo { public readonly List<int> h = new List<int>(); public int giay = 1; public int Dem(int m) { int n = 0; foreach (var x in h) if (x == m) n++; return n; } public int Mau { get { int b = 0, n = 0; foreach (var x in h) b |= 1 << x; for (; b > 0; b >>= 1) n += b & 1; return n; } } public int N => h.Count; }
        public class Ai { public string hinh, dan, ung; public (Func<Bo, bool> dung, string sai)[] y; public Bo mau; } // lời dặn, câu khen, từng điều khách đòi với câu nói khi trật; mau: một bó vừa ý (máy tự chơi)
        static Bo B(int giay, params int[] h) { var b = new Bo { giay = giay }; b.h.AddRange(h); return b; }
        static readonly Tr<Ai[]> _Ds = new Tr<Ai[]>(() => new[]
        {
            new Ai { hinh = "ped-man", dan = Lang.T("Gói cho anh ba bông hồng đỏ, giấy trắng nha em. Vợ anh thích đơn giản."), ung = Lang.T("Gọn gàng vậy là vợ anh thích rồi. Cảm ơn em nha."), mau = B(0, DO, DO, DO), y = new (Func<Bo, bool>, string)[] { (b => b.N == 3 && b.Dem(DO) == 3, Lang.T("Anh dặn ba bông hồng đỏ thôi mà em. Thôi kệ, cũng đẹp.")), (b => b.giay == 0, Lang.T("Anh thích giấy trắng hơn. Mà thôi, vầy cũng được.")) } },
            new Ai { hinh = "ped-nhoc", dan = Lang.T("Chú gói cho con một bông hướng dương thôi, con có mười ngàn à."), ung = Lang.T("Dạ con cảm ơn chú! Con đem về cho mẹ liền."), mau = B(2, VANG), y = new (Func<Bo, bool>, string)[] { (b => b.N == 1, Lang.T("Nhiều bông quá, con không đủ tiền đâu chú.")), (b => b.Dem(VANG) > 0, Lang.T("Mẹ con thích bông hướng dương mà chú.")) } },
            new Ai { hinh = "ped-girl", dan = Lang.T("Em tặng cô giáo, cô thích màu tím. Anh gói năm bông nha."), ung = Lang.T("Đúng màu cô em thích luôn, em cảm ơn anh nha!"), mau = B(1, TIM, TIM, TIM, TRANG, TRANG), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(TIM) >= 3, Lang.T("Cô em thích màu tím mà anh gói ít bông tím quá.")), (b => b.N == 5, Lang.T("Em nhờ năm bông mà anh. Thôi cũng được, cảm ơn anh.")) } },
            new Ai { hinh = "ped-uncle", dan = Lang.T("Vợ chú kỵ màu trắng. Con gói sao cũng được, miễn đừng có bông trắng, giấy trắng nghen."), ung = Lang.T("Đẹp lắm con, vợ chú chắc thích lắm."), mau = B(1, DO, DO, HONG, HONG), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(TRANG) == 0, Lang.T("Chết, có bông trắng kìa con. Để về chú rút ra.")), (b => b.giay != 0, Lang.T("Giấy trắng thì vợ chú không chịu đâu con.")), (b => b.N >= 3, Lang.T("Có nhiêu đây bông thôi hả con? Coi hơi trống.")) } },
            new Ai { hinh = "ped-boss", dan = Lang.T("Công ty anh tặng chị em văn phòng. Em gói bó bự bự, đủ bốn màu cho vui nha."), ung = Lang.T("Đẹp đó em, để anh đem lên công ty tặng liền."), mau = B(3, DO, HONG, XANH, VANG, TIM), y = new (Func<Bo, bool>, string)[] { (b => b.Mau >= 4, Lang.T("Anh dặn bốn màu lận mà em.")), (b => b.N >= 5, Lang.T("Bó này hơi nhỏ đó em, văn phòng anh đông lắm.")) } },
            new Ai { hinh = "ped-ongtam", dan = Lang.T("Bà xã ông thích màu hồng với màu trắng. Con gói mỗi thứ hai bông nghen."), ung = Lang.T("Đúng rồi đó con. Mấy chục năm rồi bả vẫn thích hai màu này."), mau = B(1, HONG, HONG, TRANG, TRANG), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(HONG) == 2 && b.Dem(TRANG) == 2, Lang.T("Hồng với trắng, mỗi thứ hai bông mà con.")), (b => b.N == b.Dem(HONG) + b.Dem(TRANG), Lang.T("Sao có màu khác lẫn vô đây con?")) } },
            new Ai { hinh = "ped-chimai", dan = Lang.T("Bó này chị mua tự tặng mình. Cho chị hướng dương với bông xanh, gói giấy nâu nha em."), ung = Lang.T("Đẹp quá em, chị đem về để ngay bàn làm việc."), mau = B(2, VANG, VANG, XANH, XANH), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(VANG) > 0 && b.Dem(XANH) > 0 && b.N == b.Dem(VANG) + b.Dem(XANH), Lang.T("Chị chọn hướng dương với bông xanh thôi mà em.")), (b => b.giay == 2, Lang.T("Chị thích giấy nâu hơn. Thôi cũng được em.")) } },
            new Ai { hinh = "ped-be", dan = Lang.T("Con tặng bà ngoại. Bà thích màu hồng, mà chú đừng bỏ bông đỏ nha, bà chê đỏ chói quá."), ung = Lang.T("Dạ đẹp quá, bà ngoại con thích lắm đó chú!"), mau = B(3, HONG, HONG, TRANG), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(HONG) >= 2, Lang.T("Bà ngoại con thích màu hồng mà chú.")), (b => b.Dem(DO) == 0, Lang.T("Có bông đỏ kìa chú, bà ngoại con không chịu đâu.")) } },
            new Ai { hinh = "ped-nonla", dan = Lang.T("Cô đem về cúng má. Con gói bảy bông, vàng với trắng thôi nghen."), ung = Lang.T("Được rồi đó con. Hồi còn sống má cô cũng thích bông vàng."), mau = B(0, VANG, VANG, VANG, VANG, TRANG, TRANG, TRANG), y = new (Func<Bo, bool>, string)[] { (b => b.N == 7, Lang.T("Cô đếm chưa đủ bảy bông con ơi.")), (b => b.Dem(VANG) > 0 && b.Dem(TRANG) > 0 && b.N == b.Dem(VANG) + b.Dem(TRANG), Lang.T("Đồ cúng nên cô lấy vàng với trắng thôi con.")) } },
            new Ai { hinh = "ped-duy", dan = Lang.T("Lớp em tặng mấy bạn nữ. Tụi nó chê màu hồng sến, anh cho nhiều bông đỏ vô nha."), ung = Lang.T("Bó này đẹp nè, cảm ơn anh nha!"), mau = B(0, DO, DO, DO, DO, VANG), y = new (Func<Bo, bool>, string)[] { (b => b.Dem(DO) >= 3, Lang.T("Em xin nhiều bông đỏ mà anh.")), (b => b.Dem(HONG) == 0 && b.giay != 1, Lang.T("Có màu hồng rồi, lát em bị tụi nó chọc cho coi.")) } },
        });

        class Khach { public Ai ai; public int pha, diem; public float t; public string noi; public Bo bo; } // pha: 0 đi vô, 1 đứng chờ, 2 nhận bông, 3 đi về
        readonly List<Khach> hang = new List<Khach>(); Khach kh; Bo bo = new Bo(); readonly List<(int mau, float t)> bay = new List<(int, float)>(); // bông đang bay từ xô vô bó
        int sel, xong, tong; float thaoT = 7, noT; string thao;

        public BouquetWrap(Action<int> done) : base(Lang.T("Gói bông"), "", done)
        {
            toiDa = 3; var ds = new List<Ai>(_Ds.V); for (int i = 0; i < KHACH; i++) { int k = Random.Range(0, ds.Count); hang.Add(new Khach { ai = ds[k] }); ds.RemoveAt(k); }
            thao = Lang.T("Bông trong xô, giấy trên bàn. Gói xong em cột nơ rồi đưa khách nha."); Toi();
        }
        void Toi() { kh = hang.Count > 0 ? hang[0] : null; if (kh != null) hang.RemoveAt(0); bo = new Bo { giay = bo.giay }; }

        /// <summary>khách ưng cỡ nào: 2 đúng hết, 1 trật một điều, 0 trật từ hai điều</summary>
        public static int Cham(Ai a, Bo b, out string noi) { int sai = 0; noi = a.ung; foreach (var (dung, cau) in a.y) if (!dung(b)) { if (sai++ == 0) noi = cau; } return sai == 0 ? 2 : sai == 1 ? 1 : 0; }
        public static int Ve(int d) => d >= KHACH * 2 ? 3 : d >= KHACH ? 2 : 1;
        public static Ai[] TestDs => _Ds.V; public Ai TestAi => kh?.ai; public bool TestCho => !over && kh != null && kh.pha == 1; public Bo TestBo => bo; public int TestTong => tong; // bài tự thử

        public void Them(int mau) { if (!TestCho) return; if (bo.N >= NHIEU) { Noi(Lang.T("Bảy bông là đầy rồi đó em, thêm nữa gói không hết đâu.")); return; } bo.h.Add(mau); bay.Add((mau, 0)); Sfx.Play("pick", .5f, 1 + bo.N * .04f); }
        public void Rut() { if (!TestCho || bo.N == 0) return; bo.h.RemoveAt(bo.N - 1); bay.Clear(); Sfx.Play("click", .5f, .8f); }
        public void Giay(int k) { if (!TestCho) return; if (bo.giay != k) Sfx.Play("click", .6f, 1.3f); bo.giay = k; }
        public void Giao()
        {
            if (!TestCho || kh.t < .3f) return; if (bo.N == 0) { Noi(Lang.T("Chưa có bông nào hết mà em.")); return; }
            kh.diem = Cham(kh.ai, bo, out kh.noi); kh.bo = bo; kh.pha = 2; kh.t = noT = 0; tong += kh.diem; xong++; bay.Clear(); thaoT = 0; Sfx.Play(kh.diem == 2 ? "coin" : kh.diem == 1 ? "pick" : "lose", .7f);
        }
        void Noi(string s) { thao = s; thaoT = 2.6f; Sfx.Play("click", .4f, .7f); }

        protected override void Step(float dt)
        {
            thaoT -= dt; for (int i = bay.Count - 1; i >= 0; i--) { var b = bay[i]; b.t += dt * 4.5f; if (b.t >= 1) bay.RemoveAt(i); else bay[i] = b; }
            if (kh == null) { End(Ve(tong)); return; }
            kh.t += dt;
            if (kh.pha == 0) { if (kh.t >= DI) { kh.pha = 1; kh.t = 0; } }
            else if (kh.pha == 2) { if (kh.t >= NHAN || kh.t > .8f && (space || Inp.Click)) { kh.pha = 3; kh.t = 0; } return; }
            else if (kh.pha == 3) { if (kh.t >= DI) Toi(); return; }
            if (Inp.Down(K.Left)) Doi(-1); if (Inp.Down(K.Right)) Doi(1); if (Inp.Down(K.Down)) Rut();
            if (enter || Inp.ClickIn(Nut)) { Giao(); return; }
            if (space) { if (sel < 6) Them(sel); else Giay(sel - 6); }
            else if (Inp.Click)
            {
                var m = Inp.Mouse2; for (int i = 0; i < 6; i++) if (new RectInt(XX(i) - 38, 246, 76, 90).Contains(m)) { sel = i; Them(i); return; }
                for (int k = 0; k < 4; k++) if (new RectInt(GX(k) - 24, 180, 48, 66).Contains(m)) { sel = 6 + k; Giay(k); return; }
                if (new RectInt(BO - 66, 110, 132, 134).Contains(m)) Rut();
            }
        }
        void Doi(int d) { int s = Mathf.Clamp(sel + d, 0, 9); if (s != sel) { sel = s; Sfx.Play("click", .4f); } }

        protected override void Paint(Ui u, Canvas32 c) { }

        /// <summary>vẽ một bó bông, đuôi giấy ở (x, đáy)</summary>
        static void VeBo(Canvas32 c, Bo b, int x, int day, int bot, bool no)
        {
            int d = day - 3 * Z; TopView.Blit(c, Mg.Hinh("gb-sau-" + b.giay), x, d, Z);
            for (int v = 3; v >= 0; v--) for (int i = 0; i < b.N - bot; i++) if ((i >= 5 ? 2 : i >= 3 ? 3 : i >= 1 ? 1 : 0) == v) TopView.Blit(c, Mg.Hinh("gb-hoa-" + b.h[i]), x + Cam[i].x * Z, d - Cam[i].y * Z, Z); // bông cắm cao vẽ trước
            TopView.Blit(c, Mg.Hinh("gb-giay-" + b.giay), x, day, Z); if (no) TopView.Blit(c, Mg.Hinh("gb-no"), x, d, Z);
        }

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; noT += dt; c.Nen2(Mg.Hinh(Mg.BanNgay ? "gb-nen" : "gb-nen-dem"), 0, 0, Mg.Toi);
            for (int i = 0; i < hang.Count; i++) TopView.Person(c, hang[i].ai.hinh, TopView.LEFT, 1, 456 + i * 76, 204, Z); // khách đang chờ tới lượt
            if (kh != null)
            {
                float k = Mathf.Clamp01(kh.t / DI); bool di = kh.pha == 0 || kh.pha == 3; int x = kh.pha == 0 ? Mathf.RoundToInt(Mathf.Lerp(xong == 0 ? -40 : 456, KX, k)) : kh.pha == 3 ? Mathf.RoundToInt(Mathf.Lerp(KX, -90, k)) : KX;
                TopView.Person(c, kh.ai.hinh, !di ? TopView.DOWN : kh.pha == 0 && xong == 0 ? TopView.RIGHT : TopView.LEFT, di ? (int)(veT * 8) % 4 : 1, x, KY - (kh.pha == 2 && kh.diem == 2 ? Nhun(0) : 0), Z);
                if (kh.pha == 3) VeBo(c, kh.bo, x - 52, KY + 24, 0, true); // ôm bó bông đi về
            }
            TopView.Blit(c, Mg.Hinh("gb-ban"), 328, BAN, Z);
            for (int k = 0; k < 4; k++) TopView.Blit(c, Mg.Hinh("gb-to-" + k), GX(k), 248 - (k == bo.giay && kh != null && kh.pha == 1 ? 8 : 0), Z); // giấy đang dùng thì kéo nhích lên
            if (kh != null && kh.pha < 3) { float r = kh.pha == 2 ? Mathf.Clamp01((kh.t - .5f) * 2.4f) : 0; VeBo(c, kh.pha == 2 ? kh.bo : bo, Mathf.RoundToInt(Mathf.Lerp(BO, KX + 92, r) / Z) * Z, DAYBO, bay.Count, kh.pha == 2 && kh.t > .15f); }
            TopView.Person(c, "ped-thao", TopView.RIGHT, 1, 40, 316, Z); TopView.Person(c, "shipper", TopView.LEFT, 1, 604, 284, Z);
            for (int i = 0; i < 6; i++) TopView.Blit(c, Mg.Hinh("gb-xo-" + i), XX(i), 334, Z);
            for (int i = 0; i < bay.Count; i++) // bông bay từ xô vô bó
            {
                var (mau, r) = bay[i]; var g = Cam[Mathf.Clamp(bo.N - bay.Count + i, 0, NHIEU - 1)]; float e = 1 - (1 - r) * (1 - r);
                TopView.Blit(c, Mg.Hinh("gb-hoa-" + mau), Mathf.RoundToInt(Mathf.Lerp(XX(mau), BO + g.x * Z, e)), Mathf.RoundToInt(Mathf.Lerp(270, DAYBO - 12 - g.y * Z, e) - Mathf.Sin(e * Mathf.PI) * 26), Z);
            }
            bool cho = TestCho; if (cho && !Pad.On) Ui.Arrow(c, sel < 6 ? XX(sel) : GX(sel - 6), (sel < 6 ? 224 : 180) + (int)(veT * 2.2f) % 2 * 2, false);
            if (kh != null && kh.pha == 1) Mg.Loi(u, kh.ai.dan, KX, 110, 250); else if (kh != null && kh.pha == 2 && kh.t > .5f) Mg.Loi(u, kh.noi, KX, 110, 230);
            if (thaoT > 0 && !over) Mg.Loi(u, thao, 40, 196, 132, 6, 170);
            Mg.Bang(u, title, over ? null : string.Format(Lang.T("Khách {0}/{1}"), Mathf.Min(KHACH, xong + (kh != null && kh.pha >= 2 ? 0 : 1)), KHACH));
            if (cho) { GridShop.WoodBtn(c, Nut, Inp.Over(Nut)); c.TextOutlined(u.F10, Pad.On ? Lang.T("Cột nơ") : Lang.T("Cột nơ (Enter)"), Nut.x + Nut.width / 2, Nut.y + 7, Pal.White); }
            if (!over) u.HintBar(Lang.T("← →: chọn · Space: lấy bông, đổi giấy · ↓: rút bớt một bông · Enter: cột nơ"), Ui.SH - 24);
            if (over && KetThuc(u)) Xong();
            return true;
        }
    }
}
