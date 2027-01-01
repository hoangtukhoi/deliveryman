// Bảy chuyện của bảy lễ một tuần (PLAN_CHUYEN_LE.md), chỉ bản giờ thật. Khung chạy cảnh nằm ở FestScene.cs, chỗ ghé ngoài phố ở LeChuyen.cs.
// Mỗi năm coi một lần, chừng hai phút, có một đoạn tự tay làm, làm dở cũng qua được. Quà: 5 tem, một món để dành trong phòng, không có tiền.
//   8/3: bó bông của Dì Nga · Đường hoa: tấm hình chụp lại · Sinh nhật app: hai shipper một cái bánh · Đón hè: Tít coi dép · Âm nhạc: tờ giấy yêu cầu · Cắm trại: mẹ Bé Na gọi · Ẩm thực: thùng phiếu.
// Hình: art/src/make_chuyen_le_v24.py (props/cl/*). Cảnh thường vẽ 2x, cảnh cận vẽ 4x, trong một cảnh chỉ một cỡ điểm.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public partial class FestScene
    {
        static string TenMoi(int f) => f == Le.P8 ? Lang.T("Bó bông của Dì Nga") : f == Le.HOA ? Lang.T("Tấm hình chụp lại") : f == Le.SN ? Lang.T("Hai shipper một cái bánh") : f == Le.HE ? Lang.T("Tít coi dép") : f == Le.NHAC ? Lang.T("Tờ giấy yêu cầu") : f == Le.TRAI ? Lang.T("Mẹ Bé Na gọi") : Lang.T("Thùng phiếu món ngon");
        IEnumerator Moi7(int f) => f == Le.P8 ? BoBong() : f == Le.HOA ? TamHinh() : f == Le.SN ? ChoBanh() : f == Le.HE ? CoiDep() : f == Le.NHAC ? ToGiay() : f == Le.TRAI ? MeGoi() : ThungPhieu();

        // ---------- đồ nghề chung cho bảy chuyện ----------
        IMinigame trong;             // trò có sẵn đang chơi giữa chuyện (SongStage)
        Action<float> tick;          // trò nhỏ đang chơi: chạy mỗi khung, song song với kịch bản
        Action<Ui> tro;              // vẽ thêm phần có chữ, có nút của trò nhỏ
        int so;                      // vừa bấm phím số mấy
        float dung;                  // kịch bản với người khác đứng lại mấy giây, mình vẫn đi được
        string chu;                  // chữ giữa màn đen lúc đổi cảnh
        public static int bot;       // bài tự thử: 1 máy chơi khéo, 2 máy chơi dở
        /// <summary>nút cảm ứng lúc đang chơi trò nhỏ: có cần hai nút trái phải không, nút bên phải ghi gì (Pad.cs)</summary>
        public bool PadNgang { get; private set; } public string PadNut { get; private set; } public bool TrongTro => trong != null; public bool DangChoi => tick != null || tro != null || trong != null; public IMinigame Trong => trong;

        static string Cl(string ten) => "props/cl/" + ten;
        static Img Hcl(string ten) => Art.Img("props/cl/" + ten);
        /// <summary>phông nền một cảnh, tối thì lấy tấm ban đêm nếu có</summary>
        static void Phong(Canvas32 c, string duong, bool dem = false) { string d = duong + "-dem"; c.Nen2(Art.Img((dem || !Mg.BanNgay) && Art.Has(d) ? d : duong), 0, 0, Mg.Toi); }
        /// <summary>nền 160x90 phóng bốn lần, chạy ngang vòng lại</summary>
        static void Nen4(Canvas32 c, Img im, int ox) { for (int y = 0; y < im.h; y++) for (int i = 0, x = ((ox % im.w) + im.w) % im.w; i < SW / 4; i++) c.Fill(i * 4, y * 4, 4, 4, im.px[y * im.w + (x + i) % im.w]); }
        static void Ve4(Canvas32 c, string ten, float x, float day, bool lat = false) => TopView.Blit(c, Hcl(ten), Mathf.RoundToInt(x / 4) * 4, Mathf.RoundToInt(day / 4) * 4, 4, lat);
        Act Do(string ten, float x, float y, int z = 2) { var a = Add(null, x, y); a.img = Cl(ten); a.z = z; return a; }
        /// <summary>bắt đầu một trò nhỏ: bỏ hết phím bấm dư, hiện nút cảm ứng</summary>
        void Vo(string nhac, bool ngang, string nut) { note = nhac; PadNgang = ngang; PadNut = nut; space = false; so = 0; }
        void Ra() { note = null; PadNgang = false; PadNut = null; tick = null; tro = null; space = false; so = 0; noi.Clear(); foreach (var a in acts) { a.di = false; a.tx = a.x; a.ty = a.y; } }
        /// <summary>trái phải: bấm phím, đè nút cảm ứng, hay đè chuột bên nửa màn nào thì qua bên đó. khon: máy thì bấm gì</summary>
        float Ngang(float khon)
        {
            if (auto || bot == 1) return khon; if (bot == 2) return -khon;
            float v = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0); return v;
        }
        bool Bam(bool khon) { if (auto || bot > 0) return khon; bool b = space; space = false; return b; }

        // bong bóng thoại trong lúc đang chơi, không chặn tay
        readonly List<(Func<Vector2Int> cho, string s, float het)> noi = new List<(Func<Vector2Int>, string, float)>();
        void Noi(Act a, string s, float dai = 2.6f) => Noi(() => new Vector2Int(Mathf.RoundToInt(a.x) - camX, Mathf.RoundToInt(a.y) - camY - 34 * a.z), s, dai);
        void Noi(Func<Vector2Int> cho, string s, float dai = 2.6f) { if (noi.Count > 1) noi.RemoveAt(0); noi.Add((cho, s, t + dai)); }
        void VeNoi(Ui u) { noi.RemoveAll(q => q.het < t); foreach (var q in noi) { var p = q.cho(); Mg.Loi(u, q.s, p.x, p.y, 200); } }

        Func<bool> Doi(string caption) { chu = caption; fadeTo = 1; float t0 = -1; return () => { if (fade < 1) return false; if (t0 < 0) t0 = t; if (t - t0 < (caption == null ? .1f : 1.5f)) return false; chu = null; return true; }; } // màn đen, có chữ thì để đủ lâu mà đọc
        void Dep() { acts.Clear(); noteY = 318; camX = camY = 0; back = front = hud = null; noi.Clear(); }
        /// <summary>hết chuyện: 5 tem, một món để dành đem về phòng</summary>
        void Ket(string key, int phut, string mon)
        {
            Finish(key, phut); Life.Soul(g, 4); if (Town.Has(mon)) return;
            Town.furn.Add(mon); Room.AutoPlace(mon); var d = Town.Def(mon); g.ui.Toast(string.Format(Lang.T("Được để dành: {0}."), d.name) + Room.GiftNote(mon));
        }

        // ================= 8/3: bó bông của Dì Nga =================
        int thay; // bị thấy mấy lần
        IEnumerator BoBong()
        {
            string dn = Lang.T("Dì Nga"); lift = 82;
            Act me = Add("shipper", 326, 300, TopView.RIGHT), duy = Add("ped-duy", 386, 304, TopView.LEFT), di = Add("ped-dinga", 488, 174); di.hide = true; di.sp = 62;
            Act day = Do("tro-phoi0", 190, 254), phuy = Do("tro-phuy", 520, 256);
            back = c => Phong(c, Cl("tro-nen")); yield return Light();
            yield return Say("duy", "Duy", Lang.T("Anh ơi, mấy phòng mình góp tiền mua bó bông tặng Dì Nga nè. Chờ đủ mặt rồi đưa luôn."));
            duy.dir = TopView.UP; yield return .5f; duy.dir = TopView.LEFT;
            yield return Ask("duy", "Duy", Lang.T("Chết, dì ra kìa! Anh cầm giùm em, giấu đi anh!"), Lang.T("Đưa đây"), Lang.T("Sao lại đưa anh?"));
            me.sau = Cl("bo-bong"); Sfx.Play("pick"); duy.dir = TopView.UP;
            yield return Tell(Lang.T("Duy nhét bó bông vô tay mình rồi đứng ngó lên trời."));

            // dì đi theo đường có sẵn, mình chỉ lo đứng chỗ khuất với quay mặt về phía dì cho bó bông nằm sau lưng
            Vo(Lang.T("←/→ để đi và quay người. Quay mặt về phía dì thì bó bông khuất sau lưng."), true, null);
            float lo = 0, yen = 1.2f; int cu = 1; thay = 0; var chua = new[] { Lang.T("Dạ, bịch rau con nhờ ảnh mua giùm đó dì."), Lang.T("Dạ, đồ ăn khuya của ảnh đó dì."), Lang.T("Dạ đâu có gì đâu dì.") };
            tick = dt =>
            {
                float dx = di.x - me.x, v = Ngang(Mathf.Abs(dx) < 18 ? 0 : Mathf.Sign(dx) == cu ? 0 : Mathf.Sign(dx)); if (bot == 2 && v == 0) v = -cu * .001f;
                if (v != 0) { cu = v > 0 ? 1 : -1; me.x = me.tx = Mathf.Clamp(me.x + v * 112 * dt, 46, 594); me.anim += dt; } me.di = Mathf.Abs(v) > .5f; me.dir = cu > 0 ? TopView.RIGHT : TopView.LEFT;
                yen -= dt; if (dung > 0 || di.hide) { lo = 0; return; }
                bool ngo = di.dir == TopView.DOWN || di.dir == TopView.RIGHT && dx < 0 || di.dir == TopView.LEFT && dx > 0, khuat = Mathf.Abs(dx) < 18 || Mathf.Sign(dx) == cu || phoi == 0 && Mathf.Abs(me.x - day.x) < 52 || Mathf.Abs(me.x - phuy.x) < 34 && Mathf.Abs(di.x - phuy.x) > 60;
                lo = ngo && !khuat && yen <= 0 ? lo + dt : Mathf.Max(0, lo - dt * 2); if (lo < .4f) return;
                lo = 0; yen = 4.4f; dung = 2.9f; Sfx.Play("lose", .4f); Noi(di, Lang.T("Cái gì đó?"), 1.5f); int k = thay++ % chua.Length; choNoi = (t + 1.1f, () => Noi(duy, chua[k], 1.9f));
            };
            yield return 1f; di.hide = false; Sfx.Play("select", .5f); Go(di, 488, 212); yield return Arrived(di); yield return .5f;
            Go(di, 190, 226, TopView.DOWN); yield return Arrived(di); yield return 1.6f; // lấy cái mền xuống là hết chỗ núp
            phoi = 1; day.img = Cl("tro-phoi1"); di.carry = Cl("tro-gio"); Sfx.Play("pick", .5f); yield return .7f;
            Go(di, 520, 222, TopView.DOWN); yield return Arrived(di); Sfx.Play("splash", .4f, 1.2f); yield return 1.6f;
            di.dir = TopView.LEFT; yield return 1.1f; Go(di, 190, 226, TopView.DOWN); yield return Arrived(di); yield return 1.3f;
            phoi = 2; day.img = Cl("tro-phoi2"); Sfx.Play("pick", .5f); yield return .5f; di.dir = TopView.LEFT; yield return .8f; di.dir = TopView.RIGHT; yield return 1f;
            Ra(); me.sp = 110; Go(me, 326, 300, TopView.LEFT); Go(duy, 386, 304, TopView.LEFT); Go(di, 250, 292, TopView.RIGHT); yield return Arrived(di, me);

            yield return Say("di-nga", dn, Lang.T("Hai đứa bây làm gì đứng xớ rớ ngoài này hoài vậy?"));
            yield return Say("duy", "Duy", Lang.T("Dạ, tụi con hóng gió."));
            yield return Say("di-nga", dn, Lang.T("Hóng gió mà giấu cái gì sau lưng đó? Làm bể đồ của dì phải không?"));
            yield return Say("duy", "Duy", Lang.T("Dạ đâu có bể gì đâu dì."));
            yield return Say("di-nga", dn, Lang.T("Vậy hụt tiền phòng hả? Nói đi, dì cho thiếu."));
            float roi = t; front = c => { float k = Mathf.Min(1, (t - roi) / 1.1f); int x = (int)(338 + Mathf.Sin(k * 7) * 8 * (1 - k)) / 2 * 2, y = (int)Mathf.Lerp(262, 302, k) / 2 * 2; c.Fill(x, y, 6, 2, Pal.Red); c.Fill(x + 2, y + 2, 4, 2, Pal.RedLight); };
            yield return 1.3f; di.dir = TopView.DOWN;
            yield return Ask("shipper", "", Lang.T("Một cánh bông rớt xuống chân mình. Dì Nga ngó xuống."), Lang.T("Dạ, tụi con tặng dì nè"), Lang.T("Dạ, nay tám tháng Ba mà dì"));
            me.sau = null; me.carry = Cl("bo-bong"); di.dir = TopView.RIGHT; yield return .7f;
            yield return Tell(Lang.T("Dì Nga vắt mớ đồ lên vai rồi mới cầm bó bông."));
            me.carry = null; di.carry = Cl("bo-bong"); Sfx.Play("coin", .7f);
            yield return Say("di-nga", dn, Lang.T("Bày đặt quá. Bó này hết nhiêu tiền?"));
            yield return Say("duy", "Duy", Lang.T("Dạ trăm hai."));
            yield return Say("di-nga", dn, Lang.T("Trăm hai! Trăm hai dì nấu được nồi thịt kho cho cả dãy ăn hai ngày."));

            yield return Doi(Lang.T("Sáng hôm sau")); Dep();
            back = c => Phong(c, Cl("tro-nen")); day = Do("tro-phoi2", 190, 254); phuy = Do("tro-phuy", 520, 256);
            for (int i = 0; i < 3; i++) Do("ly-bong" + i, 138 + i * 192, 180);
            me = Add("shipper", 296, 176); di = Add("ped-dinga", 420, 226, TopView.LEFT); yield return Light();
            Go(me, 318, 206, TopView.UP); yield return Arrived(me); yield return .3f;
            yield return Tell(Lang.T("Trước cửa mỗi phòng có một cái ly, trong ly cắm một bông."));
            me.dir = TopView.RIGHT; Go(di, 376, 212, TopView.LEFT); yield return Arrived(di);
            yield return Ask("di-nga", dn, Lang.T("Cắm chung một bình nó chật, dì chia ra mỗi phòng một bông."), Lang.T("Vậy dì còn mấy bông?"), Lang.T("Dạ, con cảm ơn dì"));
            yield return Say("di-nga", dn, pick == 0 ? Lang.T("Khỏi lo, dì lựa ba bông bự nhất rồi.") : Lang.T("Cảm ơn gì, bông của tụi bây mua mà."));
            yield return Say("di-nga", dn, Lang.T("Nhớ thay nước đó, để héo là uổng lắm."));
            yield return Doi(null); Ket("p8", 30, "le-ky-p8");
        }
        int phoi; // trên dây còn gì: 0 cái mền, 1 mớ đồ nhỏ, 2 hết
        (float luc, Action lam) choNoi; // câu nói kế tiếp, tới giờ thì nói

        // ================= đường hoa: tấm hình chụp lại =================
        static readonly int[] Cach = { 34, 56, 82 };            // hai ông bà đứng cách nhau: sát vai, cách một gang tay như hồi đó, xa hơn nữa
        static readonly int[] Ngo = { TopView.DOWN, TopView.RIGHT, TopView.LEFT };
        bool ongTrai; int cach, ngo, hinhCu, bamMay; Img hinhMoi; // hinhCu: 1 đang cầm tấm hình cũ trên góc màn; bamMay: 1 vừa bấm, khung này chụp lại
        static void Tam(Canvas32 c, Img im, int x, int y) { c.Fill(x - 8, y - 8, im.w * 2 + 16, im.h * 2 + 16, Pal.Outline); c.Fill(x - 6, y - 6, im.w * 2 + 12, im.h * 2 + 12, Pal.White); for (int j = 0, k = 0; j < im.h; j++) for (int i = 0; i < im.w; i++, k++) c.Fill(x + i * 2, y + j * 2, 2, 2, im.px[k]); }
        IEnumerator TamHinh()
        {
            string ot = Lang.T("Ông Tám"), bt = Lang.T("Bà Tám"); lift = 82; const int G = 320, CHAN = 252;
            Act me = Add("shipper", 120, 292, TopView.RIGHT), ong = Add("ped-ongtam", 286, CHAN, TopView.LEFT), ba = Add("ped-batam", 342, CHAN); ba.dir = TopView.DOWN;
            back = c => Phong(c, "props/mg/ch-nen");
            hud = c =>
            {
                if (hinhCu == 1) Tam(c, Hcl("hinh-cu"), 22, 46);
                if (bamMay == 1) { bamMay = 2; hinhMoi = new Img(116, 84); for (int y = 0; y < 84; y++) for (int x = 0; x < 116; x++) { var o = c.buf[(y + 50) * 2 * SW + (x + 102) * 2]; o.a = 255; hinhMoi.px[y * 116 + x] = o; } if (!auto && bot == 0) Photo.Keep(g, c, TitleOf(fest)); }
                if (hinhMoi != null && bamMay == 3) Tam(c, hinhMoi, 204, 32);
            };
            yield return Light(); Go(me, 172, 292, TopView.RIGHT); yield return Arrived(me);
            yield return Say("ong-cu", ot, Lang.T("Con rảnh không, chụp giùm ông tấm hình. Bả đòi chụp cho bằng được."));
            ba.dir = TopView.LEFT; yield return Say("ba-tam", bt, Lang.T("Ai đòi? Ông kêu tui thay đồ từ năm giờ sáng mà."));
            ong.dir = TopView.DOWN; hinhCu = 1; Sfx.Play("pick");
            yield return Tell(Lang.T("Ông Tám móc trong bóp ra tấm hình trắng đen nhỏ xíu, mặt sau ghi \"Chợ bông, Tết 1979\"."));
            yield return Say("ong-cu", ot, Lang.T("Con coi theo đây rồi chỉ cho ông bà đứng y vầy."));

            // trong hình cũ bà đứng bên trái, ông bên phải, cách nhau một gang tay, bà ngó máy còn ông ngó qua phải
            ba.dir = TopView.DOWN; ongTrai = true; cach = 0; ngo = 0; ong.sp = ba.sp = 60; Vo(Lang.T("Chỉ cho hai ông bà đứng y như trong hình cũ"), false, null);
            void Cho() { float d = Cach[cach] / 2f; Go(ong, G + (ongTrai ? -d : d), CHAN, Ngo[ngo]); Go(ba, G + (ongTrai ? d : -d), CHAN, TopView.DOWN); if (!ong.Moving) ong.dir = Ngo[ngo]; }
            Cho(); float nghi = 0; var nut = new[] { Lang.T("Đổi chỗ"), Lang.T("Xích vô"), Lang.T("Dang ra"), Lang.T("Ông quay mặt") };
            void Lam(int i) { nghi = .25f; Sfx.Play("select", .6f); if (i == 0) ongTrai = !ongTrai; else if (i == 1) cach = Mathf.Max(0, cach - 1); else if (i == 2) cach = Mathf.Min(2, cach + 1); else ngo = (ngo + 1) % 3; Cho(); }
            tro = u =>
            {
                for (int i = 0; i < 4; i++) { var r = new RectInt(486, 62 + i * 38, 138, 28); GridShop.WoodBtn(u.c, r, Inp.Over(r)); u.c.TextOutlined(u.F10, (i + 1) + ". " + nut[i], r.x + r.width / 2, r.y + 7, Pal.White); if (nghi <= 0 && Inp.Click && Inp.Hit(r, Inp.Mouse2)) Lam(i); }
            };
            tick = dt =>
            {
                nghi -= dt; if (nghi > 0 || ong.Moving || ba.Moving) { so = 0; return; }
                if (bot == 2) { if (so == 0 && nghi < -.15f) so = 1 + Random.Range(0, 4); } else if (auto || bot == 1) so = ongTrai ? 1 : cach < 1 ? 3 : cach > 1 ? 2 : ngo != 1 ? 4 : 0;
                int s = so; so = 0; if (s >= 1 && s <= 4) Lam(s - 1);
            };
            yield return (Func<bool>)(() => !ongTrai && cach == 1 && ngo == 1 && !ong.Moving && !ba.Moving && nghi <= 0);
            Ra(); Sfx.Play("coin"); yield return .6f;
            yield return Say("ba-tam", bt, Lang.T("Con coi đi, ổng có ngó vô máy đâu. Tui hỏi hoài, có phải ngó con nhỏ bán bông bên kia không mà ổng không chịu nói."));
            yield return Say("ong-cu", ot, Lang.T("Bông gì mà bông. Tui ngó chừng chiếc xe đạp. Xe mượn của anh Hai tui, mất là khỏi về nhà luôn."));
            ba.dir = TopView.RIGHT; yield return Say("ba-tam", bt, Lang.T("Trời đất, có vậy mà không chịu nói sớm."));
            ong.dir = TopView.LEFT; yield return Say("ong-cu", ot, Lang.T("Bà hỏi con nhỏ nào, chớ bà có hỏi chiếc xe đâu."));

            Vo(Lang.T("Space: bấm máy"), false, Lang.T("Chụp")); hinhCu = 0; float cuoi = t;
            tick = _ => { ba.cao = ong.cao = 0; float n = Mathf.Abs(Mathf.Sin((t - cuoi) * 7)); ba.y = CHAN - Mathf.RoundToInt(n) * 2; ong.y = CHAN - Mathf.RoundToInt(1 - n) * 2; ba.ty = ba.y; ong.ty = ong.y; }; // hai ông bà cười, vai nhún nhún
            yield return .8f; space = false; yield return (Func<bool>)(() => Bam(t - cuoi > 2));
            bamMay = 1; Sfx.Play("shutter"); yield return (Func<bool>)(() => bamMay == 2); Ra(); ba.y = ba.ty = ong.y = ong.ty = CHAN; yield return .9f; bamMay = 3; yield return .8f;
            yield return Ask("shipper", "", Lang.T("Trong tấm mới hai người đứng y chỗ cũ, mà đang cười, không ai ngó vô máy."), Lang.T("Để con chụp lại nha"), Lang.T("Tấm này đẹp nè bà"));
            yield return Say("ba-tam", bt, pick == 0 ? Lang.T("Thôi khỏi con. Tấm này được rồi.") : Lang.T("Ờ, vậy lấy tấm này đi con."));

            yield return Doi(Lang.T("Mấy bữa sau")); Dep(); bamMay = 0; back = c => Phong(c, "props/mg/ch-nen");
            me = Add("shipper", 200, 270, TopView.RIGHT); ong = Add("ped-ongtam", 420, 266, TopView.LEFT); ong.sp = 56; yield return Light(); Go(me, 284, 270, TopView.RIGHT); Go(ong, 344, 266, TopView.LEFT); yield return Arrived(me, ong);
            yield return Say("ong-cu", ot, Lang.T("Hình rửa xong rồi đó con. Bả treo ngay phòng khách, ai tới chơi cũng lôi chuyện chiếc xe đạp ra kể."));
            yield return Doi(null); Ket("hoa", 30, "le-ky-hoa");
        }

        // ================= sinh nhật app: hai shipper một cái bánh =================
        /// <summary>giờ trong phố nói theo miệng, tròn nửa tiếng: "sáu rưỡi", "bảy giờ"</summary>
        static string GioNoi(float h)
        {
            int n = Mathf.RoundToInt(h * 2), k = n / 2 % 24; if (Lang.En) return (k + 11) % 12 + 1 + (n % 2 == 1 ? ":30" : ":00");
            var s = new[] { "mười hai", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín", "mười", "mười một" }[k % 12]; return s + (n % 2 == 1 ? " rưỡi" : " giờ");
        }
        float ng, ngV; bool meo;                               // hộp bánh nghiêng từ -1 (trái) tới 1 (phải); đã móp chưa
        IEnumerator ChoBanh()
        {
            string lo = "Long", cv = Lang.T("Chị văn phòng"); lift = 82; float h = g.Hour % 24;
            string nen = Cl(Mg.BanNgay ? "pho-nen" : "pho-nen-dem"); int ox = 0; back = c => Nen4(c, Art.Img(nen), ox);
            Act me = Add("shipper", 40, 236, TopView.RIGHT), lg = Add("ped-long", 372, 236, TopView.LEFT), xe = Do("xe-long", 500, 252, 4); me.z = lg.z = 4; me.sp = 150;
            yield return Light(); Go(me, 226, 236, TopView.RIGHT); yield return Arrived(me);
            yield return Say("long", lo, Lang.T("Ông ơi, cứu tui cái! Xe tui cán đinh rồi."));
            yield return Ask("long", lo, string.Format(Lang.T("Bánh này {0} phải giao tới, mà giờ {1} rồi."), GioNoi(h + .5f), GioNoi(h)), Lang.T("Lên tui chở cho"), Lang.T("Giao đi đâu vậy?"));
            yield return Say("long", lo, pick == 0 ? Lang.T("Mà ông biết giao đi đâu không? Tiệc sinh nhật app ông đó. Tiệm bánh kêu trúng app tui.") : Lang.T("Tiệc sinh nhật app ông đó. Tiệm bánh kêu trúng app tui."));
            yield return Tell(Lang.T("Long gửi xe cho cô bán nước, ôm hộp bánh leo lên ngồi sau."));

            // chạy xe: hộp bánh tự nghiêng dần, gặp ổ gà thì nghiêng mạnh. Mình chỉ giữ thăng bằng, xe tự chạy
            yield return Doi(null); Dep(); const float DAI = 23, V = 240; const int XE = 250, DAT = 372; float[] oGa = { 6, 12.5f, 18.6f }; float chay = 0, nay = 0, yen = 0, la = 0; ng = ngV = 0; meo = false; int qua = 0;
            back = c =>
            {
                ox = (int)(chay * V / 4); Nen4(c, Art.Img(nen), ox);
                foreach (float o in oGa) Ve4(c, "o-ga", XE + 60 + (o - chay) * V, 340);
                int nhun = (int)(chay * 7) % 2 * 4 * (fade > .5f ? 0 : 1), y = DAT - Mathf.RoundToInt(nay / 4) * 4; Ve4(c, "xe-ba" + (int)(chay * 9) % 2, XE, y - nhun); Ve4(c, "banh" + Mathf.Clamp(Mathf.RoundToInt(ng * 4 + 4), 0, 8), XE - 28 * 4 + 16 * 4, y - nhun - 17 * 4);
            };
            Func<Vector2Int> mieng = () => new Vector2Int(XE - 44, DAT - 196); Vo(Lang.T("←/→ giữ hộp bánh cho ngay"), true, null); noteY = 12;
            tick = dt =>
            {
                chay += dt; yen -= dt; la -= dt; nay = Mathf.Max(0, nay - dt * 90); float v = Ngang(ng > .08f ? -1 : ng < -.08f ? 1 : 0); if (bot == 2 && v == 0) v = .4f;
                ngV += (ng * 1.5f + Mathf.Sin(chay * 1.3f + 1) * .45f + v * 3.6f) * dt; ngV *= 1 - 1.1f * dt; if (fade < .1f) ng += ngV * dt;
                while (qua < oGa.Length && chay >= oGa[qua]) { nay = 16; ngV += (qua % 2 == 0 ? 1 : -1) * 1.15f; Sfx.Play("bump", .8f); qua++; }
                if (Mathf.Abs(ng) > .62f && la <= 0 && yen <= 0) { la = 5; Noi(mieng, Lang.T("Nghiêng rồi ông ơi!"), 1.5f); }
                if (Mathf.Abs(ng) < 1) return; ng = Mathf.Sign(ng) * .3f; ngV = 0; yen = 2; if (!meo) Noi(mieng, Lang.T("Chết, móp một góc rồi!"), 2.2f); meo = true; Sfx.Play("lose", .5f);
            };
            yield return Light(); yield return (Func<bool>)(() => chay > oGa[0] - 2.4f); Noi(mieng, Lang.T("Chậm lại ông ơi, có ổ gà!"), 2.3f);
            yield return (Func<bool>)(() => chay > 8.4f); Noi(mieng, Lang.T("Tui ôm chắc rồi, ông cứ chạy đi."), 2.6f);
            yield return (Func<bool>)(() => chay > 14.6f); Noi(mieng, Lang.T("Đói bụng quá, từ trưa giờ tui chưa ăn gì."), 2.8f);
            yield return (Func<bool>)(() => chay > DAI); note = null; yield return Doi(null); Ra();

            // tới công viên: mấy người văn phòng đứng chờ ở bàn bánh
            Dep(); back = c => Phong(c, "props/mg/bk-nen"); var ban = Add(null, 356, 316); ban.img = "props/mg/bk-ban"; ban.z = 4;
            Act chi = Add("ped-gl0", 548, 236, TopView.LEFT), a1 = Add("ped-gl1", 440, 228, TopView.LEFT), a2 = Add("ped-gl2", 352, 228, TopView.LEFT); me = Add("shipper", -150, 244, TopView.RIGHT); lg = Add("ped-long", -60, 244, TopView.RIGHT); lg.carry = Cl("banh4"); foreach (var a in new[] { chi, a1, a2, me, lg }) { a.z = 4; a.sp = 150; }
            yield return Light(); Go(me, 84, 244, TopView.RIGHT); Go(lg, 204, 244, TopView.RIGHT); yield return Arrived(me, lg);
            yield return Ask("khach-nu", cv, Lang.T("Bánh tới rồi! Ủa, sao em chở luôn bạn bên app kia tới vậy?"), Lang.T("Xe ổng cán đinh giữa đường"), Lang.T("Bánh này hai đứa em giao chung"));
            yield return Say("khach-nu", cv, Lang.T("Vậy hai đứa vô luôn đi, sắp thổi đèn cầy rồi nè."));
            lg.carry = null; var ke = Do("banh-kem", 356, 317, 4); ke.cao = 42; Sfx.Play("pick");
            if (meo) yield return Say("khach-nu", cv, Lang.T("Méo có một góc, xoay góc đó ra sau là xong."));
            yield return Doi(Lang.T("Thổi đèn cầy xong, mọi người đứng lại chụp hình")); foreach (var (a, x) in new[] { (a2, 236f), (a1, 332f), (chi, 428f) }) { a.x = a.tx = x; a.y = a.ty = 228; a.dir = TopView.DOWN; }
            me.x = me.tx = 524; me.y = me.ty = 228; me.dir = TopView.DOWN; lg.x = lg.tx = 92; lg.y = lg.ty = 250; lg.dir = TopView.RIGHT; yield return Light();
            yield return Ask("long", lo, Lang.T("Thôi mọi người chụp đi. Tui mặc áo này đứng vô kỳ lắm."), Lang.T("Đứng vô đi, ai để ý đâu"), Lang.T("Vậy ông chụp giùm đi")); bool vo = pick == 0;
            yield return Say("long", lo, vo ? Lang.T("Vậy có ai hỏi thì nói tui mặc lộn áo nha.") : Lang.T("Xích vô chút coi, mất nửa cái đầu kìa."));
            if (vo) { Go(lg, 138, 228, TopView.DOWN); yield return Arrived(lg); } else { lg.hide = true; foreach (var a in new[] { a2, a1, chi, me }) a.x = a.tx = a.x - 40; }
            yield return .5f; bool roi = false; hud = c => { if (!vo) Ve4(c, "ngon-tay", 24, 356); if (!roi) { roi = true; if (!auto && bot == 0) Photo.Keep(g, c, TitleOf(fest)); } }; Sfx.Play("shutter"); yield return 1.6f;
            yield return Tell(vo ? Lang.T("Trong hình cả đám áo xanh, có mình Long áo cam.") : Lang.T("Trong hình cả đám áo xanh, dưới góc có ngón tay cái của Long."));

            yield return Doi(null); Dep(); ox = 300; back = c => Nen4(c, Art.Img(nen), ox);
            me = Add("shipper", 236, 240, TopView.RIGHT); lg = Add("ped-long", 340, 240, TopView.LEFT); me.z = lg.z = 4; yield return Light();
            yield return Ask("long", lo, Lang.T("Tui tính nay trả ông tô hủ tiếu, mà giờ phải để tiền vá xe rồi."), Lang.T("Thôi bữa nay tui bao"), Lang.T("Vậy đi vá xe trước đi"));
            yield return Say("long", lo, pick == 0 ? Lang.T("Vậy là tui thiếu ông hai tô rồi đó.") : Lang.T("Ông chở tui ra lại chỗ cô bán nước nha. Nay tui quá giang ông hơi nhiều."));
            yield return Doi(null); Ket("sn", 40, "le-ky-sn");
        }
    }
}
