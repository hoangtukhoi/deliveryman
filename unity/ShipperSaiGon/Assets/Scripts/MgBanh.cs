// Cắt bánh sinh nhật Giao Lẹ (LeKhu.cs), chỉ bản giờ thật. Cận cảnh nên cả cảnh cùng phóng 4.
// Ổ bánh dài, khách tới lấy từng miếng từ trái qua phải. Người lớn đưa cái dĩa cỡ nào thì canh dao cắt miếng cỡ đó, tụi nhỏ thì xin một hay hai trái tim. Không tính giờ.
// Hình: art/src/make_mg_le_v23.py banh(); ổ bánh với trái tim lấy trong bàn nặn đất sét (props/lam/sn-*).
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class CakeCut : FairGame
    {
        const int Z = 4, L = 104, X0 = 200, DAY = 280, CAO = 28, KHACH = 5, CHUA = 13; // ổ bánh dài L điểm lớn, mép trái ở X0, đáy ở DAY; chừa cho mỗi khách sau ít nhất CHUA
        const float DI = 1.1f, NHAN = 3.2f;

        public class Ai { public string hinh, xin, xin2, ung, to, nho, be; } // người lớn: ung vừa dĩa, to dư ra ngoài, nho còn trống. Tụi nhỏ (be khác null): xin một trái tim, xin2 hai trái, to dư, nho thiếu, be cắt trúng trái tim
        static readonly Tr<Ai[]> _Lon = new Tr<Ai[]>(() => new[]
        {
            new Ai { hinh = "ped-long", xin = Lang.T("Bên app tui không có bánh nên tui qua ăn ké. Cắt miếng vừa cái dĩa này nha ông."), ung = Lang.T("Vừa khít luôn, tay ông cắt ngọt ghê."), to = Lang.T("Bự dữ, thôi tui gói theo ăn dọc đường."), nho = Lang.T("Có chút xíu vậy ông? Tui nhai cái là hết.") },
            new Ai { hinh = "ped-thao", xin = Lang.T("Em cắt cho chị miếng vừa cái dĩa này thôi, lát chị còn họp."), ung = Lang.T("Vừa y luôn, cảm ơn em nha."), to = Lang.T("Nhiều quá em ơi, tràn ra ngoài dĩa rồi."), nho = Lang.T("Hơi nhỏ đó em. Mà thôi, chị ăn cũng ít.") },
            new Ai { hinh = "ped-uncle", xin = Lang.T("Cho chú một miếng, vừa cái dĩa này là được rồi con."), ung = Lang.T("Rồi, vừa ăn. Cảm ơn con."), to = Lang.T("Miếng này chắc chú phải kiếm người ăn phụ."), nho = Lang.T("Con sợ hết bánh hay sao mà cắt mỏng vậy?") },
            new Ai { hinh = "ped-nonla", xin = Lang.T("Cô xin một miếng vừa cái dĩa này, đem về cho thằng nhỏ ở nhà."), ung = Lang.T("Khéo quá, cầm về là vừa."), to = Lang.T("Bự quá, đi đường sợ rớt hết con ơi."), nho = Lang.T("Nhỏ vậy về nó giận cô chết.") },
            new Ai { hinh = "ped-boss", xin = Lang.T("Em cắt cho anh miếng vừa cái dĩa này, để anh đứng chụp hình với bánh."), ung = Lang.T("Đẹp, lên hình coi được đó."), to = Lang.T("To vậy người ta tưởng anh tham ăn."), nho = Lang.T("Nhỏ quá, lên hình không thấy gì hết em ơi.") },
            new Ai { hinh = "ped-duy", xin = Lang.T("Em lấy miếng vừa cái dĩa này nha anh, ăn xong em còn đi tập đàn."), ung = Lang.T("Dạ đúng rồi, em cảm ơn anh."), to = Lang.T("Trời, nhiêu đây em ăn tới mai luôn á."), nho = Lang.T("Ủa, còn trống nửa cái dĩa nè anh.") },
        });
        static readonly Tr<Ai[]> _Nho = new Tr<Ai[]>(() => new[]
        {
            new Ai { hinh = "ped-be", xin = Lang.T("Con muốn miếng có một trái tim thôi chú."), xin2 = Lang.T("Chú cắt cho con miếng có hai trái tim nha."), ung = Lang.T("Có trái tim nè! Con cảm ơn chú."), nho = Lang.T("Thiếu trái tim rồi chú ơi."), to = Lang.T("Dư trái tim rồi, để con chia cho bạn con."), be = Lang.T("Trái tim bị cắt đôi rồi chú ơi.") },
            new Ai { hinh = "ped-nhoc", xin = Lang.T("Con ăn miếng có một trái tim thôi, mẹ dặn ăn ít."), xin2 = Lang.T("Con lấy hai trái tim, một trái con để dành cho em con."), ung = Lang.T("Đúng rồi chú, con cảm ơn chú!"), nho = Lang.T("Con đếm chưa đủ trái tim chú ơi."), to = Lang.T("Nhiều trái tim quá, mẹ con la chết."), be = Lang.T("Ủa, trái tim của con đâu mất một nửa rồi?") },
            new Ai { hinh = "ped-tit", xin = Lang.T("Cho em miếng có một trái tim đi anh."), xin2 = Lang.T("Em xin hai trái tim nha anh, em với nhỏ bạn mỗi đứa một trái."), ung = Lang.T("Đã quá, cảm ơn anh nha!"), nho = Lang.T("Anh ơi, đâu có đủ trái tim đâu."), to = Lang.T("Trời, nhiều vậy em ăn sâu răng luôn á."), be = Lang.T("Trái tim bể đôi rồi anh ơi. Mà thôi, ăn cũng vậy.") },
        });

        class Khach { public Ai ai; public int rong, tim, pha, diem; public float t; public string noi; public Img mieng; public int tu; } // rong: bề ngang cái dĩa; tim: xin mấy trái tim (0 là người lớn); tu: mép trái của miếng đã cắt
        readonly List<Ai> hang = new List<Ai>(); readonly List<int> tim = new List<int>(); readonly Img banh; Khach kh; int a, xong, tong; float dao = 12, chuT = 6.5f, keoX; int lastX = -999, keoTu; bool keo;

        public CakeCut(Action<int> done) : base(Lang.T("Cắt bánh"), "", done)
        {
            toiDa = 3; var lon = new List<Ai>(_Lon.V); var nho = new List<Ai>(_Nho.V); for (int i = 0; i < KHACH; i++) { var ds = i % 2 == 1 ? nho : lon; int k = Random.Range(0, ds.Count); hang.Add(ds[k]); ds.RemoveAt(k); }
            for (int x = 7 + Random.Range(0, 3); x + 5 < L; x += Random.Range(10, 13)) tim.Add(x);
            banh = Keo(Art.Img("props/lam/sn-de1"), 16, L); var q = Art.Img("props/lam/sn-m2"); foreach (int x in tim) for (int y = 0; y < q.h; y++) for (int i = 0; i < q.w; i++) if (q.px[y * q.w + i].a > 0) banh.px[(5 + y) * L + x - 3 + i] = q.px[y * q.w + i];
            Toi();
        }
        /// <summary>kéo hình ngang ra rong điểm: khúc giữa lặp lại cột thứ trai</summary>
        static Img Keo(Img im, int trai, int rong) { var o = new Img(rong, im.h); int phai = im.w - trai - 1; for (int x = 0; x < rong; x++) { int n = x < trai ? x : x >= rong - phai ? im.w - (rong - x) : trai; for (int y = 0; y < im.h; y++) o.px[y * rong + x] = im.px[y * im.w + n]; } return o; }
        /// <summary>khúc bánh từ x0 tới x1, chỗ dao cắt thì kẻ viền</summary>
        Img Khuc(int x0, int x1)
        {
            var o = banh.Sub(x0, 0, x1 - x0, CAO); var v = banh.px[10 * L]; for (int y = 0; y < CAO; y++) { if (x0 > 0) o.px[y * o.w] = v; if (x1 < L) o.px[y * o.w + o.w - 1] = v; } return o;
        }
        void Toi()
        {
            if (hang.Count == 0) { kh = null; return; }
            kh = new Khach { ai = hang[0] }; hang.RemoveAt(0); int moi = Toida - a; // còn cắt được tới đâu
            if (kh.ai.xin2 != null) { kh.tim = 1; if (Dich(2) > 0 && Random.value < .6f) kh.tim = 2; kh.rong = 24; } else kh.rong = Mathf.Min(Random.Range(13, 24), moi);
            dao = Mathf.Clamp(a + 9, a + 4, Toida); rest = null;
        }
        int Toida => L - hang.Count * CHUA; Img rest;
        /// <summary>cắt ở đâu thì được đúng k trái tim nguyên; 0 là không còn chỗ</summary>
        int Dich(int k) { int n = 0; for (int i = 0; i < tim.Count; i++) { if (tim[i] - 3 < a) continue; if (++n < k) continue; int b = tim[i] + 5, c = i + 1 < tim.Count ? tim[i + 1] - 3 : L; b = (b + c) / 2; return b <= Toida ? b : 0; } return 0; }
        /// <summary>khúc từ a tới b có mấy trái tim nguyên, dao có cắt trúng trái nào không</summary>
        (int n, bool be) Dem(int b) { int n = 0; bool be = false; foreach (int x in tim) { if (x - 3 >= a && x + 4 <= b) n++; else if (x - 3 < b && x + 4 > b) be = true; } return (n, be); }
        public static int Ve(int d) => d >= KHACH * 2 - 1 ? 3 : d >= KHACH ? 2 : 1;

        // cho bài tự thử, máy tự chơi
        public bool TestCho => !over && kh != null && kh.pha == 1; public int TestDich => kh.tim > 0 ? Dich(kh.tim) : a + kh.rong; public int TestTim => kh.tim; public int TestTong => tong; public int TestCon => L - a; public int TestDiem => kh?.diem ?? 0; public void TestDao(float x) { dao = Mathf.Clamp(x, a + 4, Toida); } public float TestDaoX => dao;

        public void Cat()
        {
            if (!TestCho || kh.t < .3f) return; int b = Mathf.Clamp(Mathf.RoundToInt(dao), a + 4, Toida);
            if (kh.tim > 0) { var (n, be) = Dem(b); kh.diem = n == kh.tim && !be ? 2 : n >= kh.tim ? 1 : 0; kh.noi = be ? kh.ai.be : n == kh.tim ? kh.ai.ung : n > kh.tim ? kh.ai.to : kh.ai.nho; }
            else { int lech = b - a - kh.rong; kh.diem = lech >= -2 && lech <= 3 ? 2 : lech >= -5 && lech <= 6 ? 1 : 0; kh.noi = kh.diem == 2 ? kh.ai.ung : lech > 0 ? kh.ai.to : kh.ai.nho; }
            kh.mieng = Khuc(a, b); kh.tu = a; a = b; rest = null; kh.pha = 2; kh.t = 0; tong += kh.diem; xong++; chuT = 0; Sfx.Play("click", .7f, .8f); Sfx.Play(kh.diem == 2 ? "coin" : kh.diem == 1 ? "pick" : "lose", .6f);
        }

        protected override void Step(float dt)
        {
            chuT -= dt; if (kh == null) { End(Ve(tong)); return; }
            kh.t += dt;
            if (kh.pha == 0) { if (kh.t >= DI) { kh.pha = 1; kh.t = 0; } }
            else if (kh.pha == 2) { if (kh.t >= NHAN || kh.t > .9f && (space || enter || Inp.Click)) { kh.pha = 3; kh.t = 0; } return; }
            else if (kh.pha == 3) { if (kh.t >= DI) Toi(); return; }
            float v = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0); dao += v * 24 * dt; var m = Inp.Mouse2;
            if (Pad.On) { if (Inp.Click) { keo = true; keoTu = m.x; keoX = dao; } else if (!Inp.MouseHeld) keo = false; if (keo) dao = keoX + (m.x - keoTu) / (float)Z; }
            else if (m.x != lastX) { if (lastX > -900 && m.x > 0) dao = (m.x - X0) / (float)Z; lastX = m.x; }
            dao = Mathf.Clamp(dao, a + 4, Toida); if (kh.pha == 1 && (space || enter || !Pad.On && Inp.Click)) Cat();
        }

        protected override void Paint(Ui u, Canvas32 c) { }
        static readonly Dictionary<int, Img> dia = new Dictionary<int, Img>();
        static Img Dia(int rong) => dia.TryGetValue(rong, out var d) && d != null ? d : dia[rong] = Keo(Mg.Hinh("bk-dia"), 7, rong + 4);

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; c.Nen2(Mg.Hinh(Mg.BanNgay ? "bk-nen" : "bk-nen-dem"), 0, 0, Mg.Toi);
            TopView.Person(c, "ped-girl", TopView.LEFT, 1, 596, 204, Z); // chị văn phòng đứng coi
            int dx = X0 + Mathf.RoundToInt(dao) * Z; bool cho = TestCho || kh != null && kh.pha == 0;
            TopView.Person(c, "shipper", TopView.DOWN, 1, Mathf.Clamp((kh != null && kh.pha >= 2 ? X0 + a * Z : dx) + 48, 236, 532), 204, Z);
            int lui = 0;
            if (kh != null)
            {
                float k = Mathf.Clamp01(kh.t / DI); bool di = kh.pha == 0 || kh.pha == 3; lui = kh.pha == 0 ? Mathf.RoundToInt((1 - k) * -240 / Z) * Z : kh.pha == 3 ? Mathf.RoundToInt(k * -260 / Z) * Z : 0;
                TopView.Person(c, kh.ai.hinh, !di ? TopView.RIGHT : kh.pha == 0 ? TopView.RIGHT : TopView.LEFT, di ? (int)(veT * 8) % 4 : 1, 48 + lui, 248 - (kh.pha == 2 && kh.diem == 2 ? Nhun(0) : 0), Z);
            }
            TopView.Blit(c, Mg.Hinh("bk-ban"), 320, 320, Z);
            if (a < L) { rest = rest ?? Khuc(a, L); TopView.Blit(c, rest, X0 + (a + L) * Z / 2, DAY, Z); }
            if (kh != null)
            {
                int px = 132 + lui; TopView.Blit(c, Dia(kh.rong), px, 288, Z);
                if (kh.mieng != null) { float r = kh.pha == 2 ? Mathf.Clamp01(kh.t * 2.2f) : 1; r = r * r * (3 - 2 * r); int mx = X0 + kh.tu * Z + kh.mieng.w * Z / 2; TopView.Blit(c, kh.mieng, Mathf.RoundToInt(Mathf.Lerp(mx, px, r)), Mathf.RoundToInt(Mathf.Lerp(DAY, 276, r) - Mathf.Sin(r * Mathf.PI) * 30), Z); }
            }
            if (cho) { for (int y = 172; y < 276; y += 12) c.Fill(dx - 2, y, 4, 6, Pal.White); TopView.Blit(c, Mg.Hinh("bk-dao"), dx + 14, 168 + (int)(veT * 2.2f) % 2 * 4, Z); } // đường dao sắp cắt
            if (kh != null && kh.pha == 1) Mg.Loi(u, kh.tim == 2 ? kh.ai.xin2 : kh.ai.xin, 52, 130, 176, 6, 330); else if (kh != null && kh.pha == 2 && kh.t > .5f) Mg.Loi(u, kh.noi, 52, 130, 176, 6, 330);
            if (chuT > 0 && !over) Mg.Loi(u, Lang.T("Khách đưa dĩa cỡ nào thì em cắt miếng cỡ đó nha. Tụi nhỏ thì nó xin trái tim."), 588, 92, 230, 330);
            Mg.Bang(u, title, over ? null : string.Format(Lang.T("Khách {0}/{1}"), Mathf.Min(KHACH, xong + (kh != null && kh.pha >= 2 ? 0 : 1)), KHACH));
            if (!over) u.HintBar(Lang.T("← →, chuột: đưa dao · Space: cắt"), Ui.SH - 24);
            if (over && KetThuc(u)) Xong();
            return true;
        }
    }
}
