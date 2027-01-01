// Bốn chuyện sau của bảy lễ một tuần: đón hè, âm nhạc, cắm trại, ẩm thực. Đồ nghề chung nằm ở ChuyenLe.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public partial class FestScene
    {
        // ================= đón hè: Tít coi dép =================
        static Img[] song; static Img Song(int i) { if (song == null) { song = new Img[8]; for (int k = 0; k < 8; k++) song[k] = Hcl("cat-bien").Sub(0, k * 30, 160, 30); } return song[i & 7]; }
        void Bien(Canvas32 c) { Nen4(c, Hcl("cat-nen"), 0); var s = Song((int)(t * 6)); for (int y = 0; y < 30; y++) for (int x = 0; x < 160; x++) { var p = s.px[y * 160 + x]; if (p.a != 0) c.Fill(x * 4, y * 4, 4, 4, p); } }
        static readonly string[] TreNho = { "ped-nhoc", "ped-be", "ped-tre0", "ped-tre1", "ped-tre2" }; static readonly Vector2Int[] TreNuoc = { new Vector2Int(96, 96), new Vector2Int(184, 72), new Vector2Int(252, 104), new Vector2Int(330, 76), new Vector2Int(400, 100) };
        int nho; bool tam; // mấy đứa đang ngó lên bờ; cả đám còn tắm dưới nước
        void DuoiNuoc(Canvas32 c)
        {
            if (!tam) return;
            for (int i = 0; i < 5; i++)
            {
                var im = TopView.Frame(TreNho[i], i < nho ? TopView.DOWN : i % 2 == 0 ? TopView.LEFT : TopView.RIGHT, 1); im = im.Sub(0, 0, im.w, 15); int y = TreNuoc[i].y + Mathf.RoundToInt(Mathf.Sin(t * 2.2f + i * 1.7f)) * 4; // chỉ thấy từ vai trở lên
                TopView.Blit(c, im, TreNuoc[i].x, y, 4, i >= nho && i % 2 == 0); c.Fill(TreNuoc[i].x - 32, y - 2, 64, 4, new Color32(0x9a, 0xec, 0xe6, 255)); c.Fill(TreNuoc[i].x - 24, y + 4, 48, 4, new Color32(0x5c, 0xc4, 0xcc, 255));
            }
        }
        void Dep5(Canvas32 c, float x, float y) { for (int i = 0; i < 5; i++) Ve4(c, "dep" + i, x + i * 58, y); }

        IEnumerator CoiDep()
        {
            string ti = Lang.T("Tít"); lift = 82; tam = true; nho = 0; Func<Vector2Int> dua = () => new Vector2Int(TreNuoc[0].x, TreNuoc[0].y - 62);
            Act me = Add("shipper", 690, 312, TopView.LEFT), tit = Add("ped-tit", 74, 282, TopView.RIGHT); me.z = tit.z = 4; me.sp = 150; tit.sit = true;
            back = c => { Bien(c); DuoiNuoc(c); Dep5(c, 148, 272); }; yield return Light();
            yield return Tell(Lang.T("Tít ngồi một mình trên cát, trước mặt có năm đôi dép xếp hàng.")); Go(me, 452, 312, TopView.LEFT); yield return Arrived(me);
            yield return Ask("tit", ti, Lang.T("Em coi dép cho tụi nó đó anh. Không coi là sóng cuốn mất hết à."), Lang.T("Em không xuống tắm hả?"), Lang.T("Để anh coi cho, em xuống đi"));
            yield return Say("tit", ti, pick == 0 ? Lang.T("Hôm qua em té xe đạp, đầu gối chưa lành nè. Mẹ không cho em xuống nước.") : Lang.T("Em xuống đâu được. Hôm qua em té xe đạp, đầu gối chưa lành nè."));
            nho = 1; Noi(dua, Lang.T("Tít ơi, nước mát lắm!"), 2.2f); yield return 2.3f; Noi(tit, Lang.T("Biết rồi!"), 1.4f); yield return 1.5f; nho = 0;
            yield return Ask("tit", ti, Lang.T("Nãy giờ nó la câu đó hoài à."), Lang.T("Vậy mình chơi trên bờ"));
            tit.sit = false; yield return Say("tit", ti, Lang.T("Chơi vùi cát đi anh! Anh nằm xuống đây, em đắp lên cho."));

            // nằm yên cho Tít đắp: cát dày dần, còng bò tới sát mặt thì thổi, bấm lúc không có còng là cát nứt
            yield return Doi(null); Dep(); const int MX = 320, MY = 292; float dap = 0, nut = 0, yen = 1, cho = 1.6f, cong = 0; int huong = 0, xong = 0, lam = 0; // huong: 0 chưa có con nào, 1 đang bò tới, 2 chạy đi
            tit = Add("ped-tit", 226, 300, TopView.RIGHT); tit.z = 4; int lau = -1; bool chan = true;
            back = c =>
            {
                Bien(c); DuoiNuoc(c); Dep5(c, 424, 352); TopView.Blit(c, Hcl("xem-dung"), MX, MY, 4);
                int k = Mathf.Clamp(Mathf.FloorToInt(dap + .25f), -1, 4); if (dap > .05f) Ve4(c, "cat-dap" + Mathf.Max(0, k), MX, MY + 16); if (dap > .05f && chan) Ve4(c, "cat-chan", MX, MY + 28); if (nut > 0) Ve4(c, "cat-nut", MX + 8, MY - 12); if (lau >= 0) Ve4(c, "cat-dai" + lau, MX, MY + (lau < 2 ? -16 : 4));
                if (huong > 0) Ve4(c, "cong" + (int)(t * 9) % 10, cong, MY - 40);
            };
            Vo(Lang.T("Nằm yên. Còng bò tới sát mặt thì bấm Space để thổi."), false, Lang.T("Thổi"));
            tick = dt =>
            {
                yen -= dt; nut -= dt; if (fade > .1f) return; dap = Mathf.Min(4, dap + dt * (nut > 0 ? .08f : .27f)); tit.y = tit.ty = 300 - ((int)(t * 4) % 2) * 4; nho = dap > 3.2f ? 5 : dap > 2.3f ? 2 : dap > 1.3f ? 1 : 0;
                if (huong == 0 && (cho -= dt) <= 0 && dap < 3.6f) { huong = 1; cong = 680; }
                if (huong == 1) { cong -= dt * (cong > 440 ? 150 : 62); } else if (huong == 2) { cong += dt * 330; if (cong > 690) { huong = 0; cho = 1.4f + xong * .3f; } }
                bool sat = huong == 1 && cong < 404;
                if (Bam(bot == 2 ? yen <= 0 : sat && cong < 384) && yen <= 0)
                {
                    yen = .5f; if (sat) { huong = 2; xong++; Sfx.Play("whistle", .25f, 1.6f); Noi(tit, xong == 1 ? Lang.T("Nó chạy rồi kìa!") : Lang.T("Còng nó sợ anh luôn kìa."), 1.6f); } else Nut(Lang.T("Đừng nhúc nhích mà anh!"));
                }
                if (huong == 1 && cong < 356) { huong = 2; Nut(Lang.T("Trời, nó kẹp anh hả? Để em đắp lại.")); }
                void Nut(string s) { dap = Mathf.Max(0, dap - .35f / ++lam); /* càng nứt nhiều lần thì càng bể ít, bấm bậy hoài cũng đắp xong */ nut = 1.3f; yen = 2.2f; Sfx.Play("bump", .4f); Noi(tit, s, 1.8f); }
            };
            yield return Light(); yield return .4f; Noi(tit, Lang.T("Anh nằm im nha, nhúc nhích là nứt hết đó."), 2.6f);
            yield return (Func<bool>)(() => dap >= 4 && huong == 0); Ra(); nut = 0; nho = 5;

            yield return Say("tit", ti, Lang.T("Khoan, còn mấy ngón chân anh lòi ra kìa!")); chan = false; Sfx.Play("pick", .6f); yield return .5f;
            tam = false; var tre = new Act[5]; var toi = new[] { new Vector2(140, 250), new Vector2(428, 252), new Vector2(170, 344), new Vector2(246, 236), new Vector2(408, 330) };
            for (int i = 0; i < 5; i++) { tre[i] = Add(TreNho[i], TreNuoc[i].x, 140); tre[i].z = 4; tre[i].sp = 210; Go(tre[i], toi[i].x, toi[i].y, toi[i].x < MX ? TopView.RIGHT : TopView.LEFT); } Sfx.Play("splash", .6f); yield return Arrived(tre);
            yield return Say("be-gai", Lang.T("Bé gái"), Lang.T("Cho tao đắp với!"));
            Noi(tre[0], Lang.T("Đắp cái lâu đài trên bụng chú đi!"), 2.4f); yield return 2.5f;
            yield return Say("tit", ti, Lang.T("Từ từ, bể hết bây giờ! Đứa nào muốn đắp thì đi hốt cát lại đây."));
            foreach (var a in tre) Go(a, a.x + (a.x < MX ? -70 : 70), a.y + 6, a.x < MX ? TopView.RIGHT : TopView.LEFT); yield return 1.2f;
            for (int i = 0; i < 4; i++) { for (int k = 0; k < 5; k++) Go(tre[k], toi[k].x + (i % 2 == 0 ? 0 : k < 1 || k == 2 || k == 3 ? -26 : 26), toi[k].y, toi[k].x < MX ? TopView.RIGHT : TopView.LEFT); yield return .55f; lau = i; Sfx.Play("pick", .6f, .9f + i * .1f); yield return .5f; }
            yield return Arrived(tre); yield return Tell(Lang.T("Sáu đứa đắp một hồi, trên bụng mình có nguyên cái lâu đài."));
            Noi(tre[0], Lang.T("Mai chơi trên này nữa nha Tít, khỏi xuống nước."), 2.8f); yield return 2.9f;
            yield return Say("tit", ti, Lang.T("Ừ. Giờ đi ăn kem tụi bây ơi!"));
            tit.sp = 220; Go(tit, -90, 250); foreach (var a in tre) { a.sp = 200 + a.x % 40; Go(a, -80, 232 + a.y % 50); } yield return Arrived(tre); yield return .6f;
            yield return Tell(Lang.T("Tụi nhỏ chạy hết ra quầy kem. Mình còn nằm nguyên đó, kế bên năm đôi dép."));
            yield return Say("tit", ti, Lang.T("Anh coi dép giùm tụi em nha!")); yield return 1f;
            yield return Doi(null); Ket("he", 40, "le-ky-he");
        }

        // ================= âm nhạc: tờ giấy yêu cầu =================
        string giay; // tờ giấy đang mở ra đọc
        void VeGiay(Canvas32 c)
        {
            if (giay == null) return; var u = g.ui; var ls = u.F12.Wrap(giay, 230); int h = ls.Count * 18 + 30, x = SW / 2 - 138, y = 96 - h / 2; c.Fill(x - 2, y - 2, 280, h + 4, Pal.Outline); c.Fill(x, y, 276, h, new Color32(0xfb, 0xf8, 0xee, 255)); c.Fill(SW / 2 - 1, y, 2, h, new Color32(0xe2, 0xdd, 0xcf, 255)); c.Fill(x, y + h / 2, 276, 2, new Color32(0xe2, 0xdd, 0xcf, 255));
            for (int i = 0; i < ls.Count; i++) c.Text(u.F12, ls[i], SW / 2 - u.F12.Width(ls[i]) / 2, y + 14 + i * 18, new Color32(0x2c, 0x3e, 0x86, 255));
        }
        IEnumerator ToGiay()
        {
            string tx = Lang.T("Chú tài xế"); lift = 82; giay = null; hud = VeGiay;
            back = c => Phong(c, Cl("nhac-ngoai")); Act me = Add("shipper", 660, 290, TopView.LEFT), ba = Add("ped-baduy", 418, 262, TopView.RIGHT); me.carry = Cl("bich-nuoc");
            yield return Light(); Go(me, 520, 290, TopView.LEFT); yield return Arrived(me);
            yield return Tell(Lang.T("Duy nhờ mua giùm mấy chai nước suối. Mình xách bịch nước tới sân khấu thì có người kêu.")); Go(me, 474, 272, TopView.LEFT); yield return Arrived(me);
            yield return Ask("ba-duy", tx, Lang.T("Con ơi, con đem nước lên cho mấy đứa trên kia hả?"), Lang.T("Dạ, đem cho ban nhạc"), Lang.T("Dạ, có gì không chú?"));
            yield return Say("ba-duy", tx, Lang.T("Sẵn đưa giùm chú tờ giấy này cho thằng ôm đàn. Đừng nói chú đưa nghen."));
            Sfx.Play("pick"); giay = Lang.T("Yêu cầu bài Bắc kim thang"); yield return .5f; yield return Tell(Lang.T("Tờ giấy gấp làm tư, bên trong ghi: \"Yêu cầu bài Bắc kim thang\".")); giay = null;

            yield return Doi(null); acts.Clear(); back = c => Phong(c, Cl("nhac-sau")); me = Add("shipper", -30, 290, TopView.RIGHT); me.carry = Cl("bich-nuoc"); var duy = Add("ped-duy", 352, 286, TopView.LEFT); yield return Light(); Go(me, 292, 290, TopView.RIGHT); yield return Arrived(me);
            me.carry = null; duy.carry = Cl("to-giay"); Sfx.Play("pick"); yield return .4f;
            yield return Say("duy", "Duy", Lang.T("Bắc kim thang nữa hả? Hôm qua cũng có tờ giấy y vầy nè."));
            yield return Ask("duy", "Duy", Lang.T("Tụi em chơi nhạc trẻ mà anh. Ai mà kỳ vậy trời."), Lang.T("Một chú tài xế đưa"), Lang.T("Người ta dặn đừng nói")); duy.dir = TopView.DOWN;
            yield return Tell(Lang.T("Duy tính nhét tờ giấy vô túi thì thấy mặt sau có chữ. Phiếu giao hàng, đóng dấu vựa trái cây.")); duy.dir = TopView.LEFT;
            yield return Say("duy", "Duy", Lang.T("Phiếu của xe ba em mà. Hồi chiều gọi điện ổng còn nói ổng đang ở Cần Thơ."));
            yield return Ask("duy", "Duy", Lang.T("Hồi lớp bảy em thi văn nghệ, ngó xuống thấy ổng cái là em quên luôn bài. Từ đó ổng đi coi em toàn trốn."), Lang.T("Vậy có hát bài đó không?"));
            yield return Say("duy", "Duy", Lang.T("Hát chớ. Mà anh lên hát với em nha, hát bài đó một mình quê lắm."));
            yield return Doi(null); if (!auto) { trong = new SongStage(0, false, _ => trong = null) { chuyen = true }; yield return (Func<bool>)(() => trong == null); }

            // hát xong, còn đứng trên sân khấu: ba Duy vỗ tay lớn nhất mà trật nhịp, một đứa nhỏ đem lên tờ giấy thứ hai
            acts.Clear(); back = c => { Phong(c, "props/mg/ht-nen"); TopView.Person(c, "ped-drum", TopView.DOWN, 1, 464, 200, 2); Mg.Dan(c, "ht-trong", 464, 232); }; duy = Add("ped-duy", 292, 246); me = Add("shipper", 228, 248);
            var xem = new List<Act>(); string[] kx = { "ped-girl", "ped-long", "ped-coba", "ped-my", "ped-uncle", "ped-thao", "ped-baduy", "ped-man", "ped-be", "ped-phuc" }; for (int i = 0; i < kx.Length; i++) xem.Add(Add(kx[i], 62 + i * 58, 346 + i % 2 * 8, TopView.UP));
            float vt = 0, bt = 0; tick = dt => { vt += dt; for (int i = 0; i < xem.Count; i++) { var a = xem[i]; float n = a.kind == "ped-baduy" ? Mathf.Abs(Mathf.Sin(vt * 9.7f + 1.3f)) * 5 : Mathf.Abs(Mathf.Sin(vt * 6)) * 2; a.y = a.ty = 346 + i % 2 * 8 - Mathf.RoundToInt(n) * 2; } if ((bt -= dt) <= 0) { bt = .34f; Synth.Drum(8, .14f); } }; Sfx.Play("cheer", .5f); yield return Light(); yield return 1.2f;
            yield return Tell(Lang.T("Ở dưới có một người vỗ tay lớn nhất, mà vỗ trật nhịp.")); yield return .6f;
            var nho2 = Add("ped-nhoc", 560, 320, TopView.UP); nho2.sp = 110; nho2.carry = Cl("to-giay"); Go(nho2, 320, 292, TopView.UP); yield return Arrived(nho2); Go(duy, 312, 250, TopView.DOWN); yield return Arrived(duy); nho2.carry = null; Sfx.Play("pick"); yield return .3f;
            yield return Tell(Lang.T("Hát xong, có đứa nhỏ chạy lên đưa thêm một tờ giấy nữa.")); tick = null; giay = Lang.T("Hát lại đi con. Đàn chậm chút, ba vỗ tay theo không kịp."); yield return .5f;
            yield return Tell(Lang.T("\"Hát lại đi con. Đàn chậm chút, ba vỗ tay theo không kịp.\"")); giay = null; duy.dir = TopView.LEFT;
            yield return Say("duy", "Duy", Lang.T("Ổng ghi chữ \"ba\" luôn rồi nè anh.")); duy.dir = TopView.DOWN; Synth.Warm(Synth.GUITAR, 60); foreach (int n in new[] { 64, 62, 60, 67 }) { Synth.Note(Synth.GUITAR, n, .4f); yield return .42f; }
            yield return Doi(null); Ket("nhac", 30, "le-ky-nhac");
        }

        // ================= cắm trại: mẹ Bé Na gọi =================
        static readonly Vector2[] Duong = { new Vector2(226, 320), new Vector2(500, 320), new Vector2(500, 216), new Vector2(500, 82) }; // từ đống lửa ra tới cuối cầu ván
        static float DaiDuong { get { float d = 0; for (int i = 1; i < Duong.Length; i++) d += Vector2.Distance(Duong[i - 1], Duong[i]); return d; } }
        static Vector2 TrenDuong(float s, out int dir) { dir = TopView.RIGHT; for (int i = 1; i < Duong.Length; i++) { float d = Vector2.Distance(Duong[i - 1], Duong[i]); if (s <= d || i == Duong.Length - 1) { dir = i == 1 ? TopView.RIGHT : TopView.UP; return Vector2.Lerp(Duong[i - 1], Duong[i], s / d); } s -= d; } return Duong[0]; }
        float buoc; // đang đứng ở chỗ nào trên đường, 0 là đống lửa
        IEnumerator MeGoi()
        {
            string mn = Lang.T("Mẹ bé Na"), bn = Lang.T("Bé Na"), cn = Lang.T("Chú Năm Lều"); lift = 0; bool than = false; float dai = DaiDuong; buoc = dai;
            Act me = Add("shipper", 500, 82, TopView.UP), na = Add("ped-bena", 128, 306, TopView.RIGHT), ban = Add("ped-be", 176, 342, TopView.UP), leu = Add("ped-leu", 244, 282, TopView.LEFT), lua = Add(null, 176, 306); lua.hide = true; Act ngu = null;
            na.carry = Cl("keo-que");
            back = c => Phong(c, Cl("trai-nen"), true);
            front = c => { if (!than) TopView.Blit(c, Mg.Khung("props/m7-campfire", 16, (int)(t * 8) % 6), 176, 306, 2); else for (int i = 0; i < 7; i++) c.Fill(160 + i * 5 / 2 * 2, 298 + i % 3 * 2, 4, 2, (int)(t * 3 + i * 1.7f) % 3 == 0 ? Pal.OrangeLight : Pal.Red); };
            hud = c => // vạch sóng: chỉ gần cuối cầu mới có
            {
                int v = buoc > dai - 30 ? 4 : buoc > dai - 90 ? 2 : buoc > dai - 150 ? 1 : 0; c.Fill(566, 12, 60, 28, Pal.A(Pal.Outline, 190)); for (int i = 0; i < 4; i++) c.Fill(580 + i * 9, 32 - 4 - i * 4, 6, 4 + i * 4, i < v ? Pal.TealLight : Pal.Asphalt);
            };
            IEnumerable Di(bool vao) // chạy bộ: vao là vô đống lửa, không thì ra cầu
            {
                Vo(vao ? Lang.T("Giữ ← để chạy vô đống lửa") : Lang.T("Giữ → để chạy ra cuối cầu ván"), true, null);
                tick = dt => { float v = Ngang(vao ? -1 : 1); if (bot == 2) v *= Mathf.Sin(t * .9f) > -.6f ? -1 : .6f; if (v != 0) { buoc = Mathf.Clamp(buoc + v * 132 * dt, 0, dai); me.anim += dt; } me.di = v != 0; var p = TrenDuong(buoc, out int d); me.x = me.tx = p.x; me.y = me.ty = p.y; if (v != 0) me.dir = v > 0 ? d : d == TopView.RIGHT ? TopView.LEFT : TopView.DOWN; };
                yield return (Func<bool>)(() => vao ? buoc <= 0 : buoc >= dai); Ra(); me.dir = vao ? TopView.LEFT : TopView.UP; lift = vao ? 100 : 0; yield return .2f;
            }
            yield return Light();
            yield return Tell(Lang.T("Mình ra cuối cầu ván hóng gió. Điện thoại vừa có sóng là reng liền.")); Sfx.Play("toast", .8f); yield return .5f;
            yield return Ask("me-be-na", mn, Lang.T("A lô, em hả? Chị gọi chú Năm hoài không được. Em có thấy bé Na đâu không?"), Lang.T("Dạ, nó đang nướng kẹo"), Lang.T("Để em vô kêu nó ra nghe"));
            yield return Say("me-be-na", mn, pick == 0 ? Lang.T("Vậy em hỏi giùm chị nó ăn cơm chưa, với có mặc áo khoác không.") : Lang.T("Thôi khỏi, để nó chơi. Em hỏi giùm chị nó ăn cơm chưa, với có mặc áo khoác không."));
            foreach (var y in Di(true)) yield return y;
            string hoi = Lang.T("Mẹ nó dặn nói gì ta?"), noiLai = Lang.T("Sao em, nó nói gì?"), trat = Lang.T("Mẹ con nói vậy hả? Chú nhớ lộn rồi đó."), nghi = Lang.T("Thiệt không đó? Em nhớ lại coi.");
            do { yield return Ask("shipper", "", hoi, Lang.T("Con đánh răng chưa?"), Lang.T("Con ăn cơm chưa, có mặc áo khoác không?"), Lang.T("Mai mấy giờ con về?")); if (auto) pick = 1; if (pick != 1) yield return Say("be-na", bn, trat); } while (pick != 1);
            yield return Say("be-na", bn, Lang.T("Con ăn hai chén luôn. Còn áo khoác con cho bạn mượn rồi."));
            foreach (var y in Di(false)) yield return y;
            do { yield return Ask("me-be-na", mn, noiLai, Lang.T("Nó ăn hai chén, áo khoác cho bạn mượn rồi chị"), Lang.T("Nó ăn rồi, đang mặc áo khoác chị")); if (auto) pick = 0; if (pick != 0) yield return Say("me-be-na", mn, nghi); } while (pick != 0);
            yield return Say("me-be-na", mn, Lang.T("Trời, trên đó lạnh mà cho mượn. Em nói nó lấy áo mặc vô liền cho chị. Với nhắc nó đánh răng."));
            foreach (var y in Di(true)) yield return y;
            do { yield return Ask("shipper", "", hoi, Lang.T("Lấy áo khoác mặc vô, rồi đánh răng đi con"), Lang.T("Ăn thêm chén nữa đi con"), Lang.T("Rửa chân rồi đi ngủ đi con")); if (auto) pick = 0; if (pick != 0) yield return Say("be-na", bn, trat); } while (pick != 0);
            yield return Say("be-na", bn, Lang.T("Tụi con đắp chung cũng được mà. Để con ăn hết kẹo rồi đánh răng, giờ đánh uổng lắm."));
            yield return Say("nam-leu", cn, Lang.T("Con chạy ra chạy vô nãy giờ mấy vòng rồi đó."));
            foreach (var y in Di(false)) yield return y;
            do { yield return Ask("me-be-na", mn, noiLai, Lang.T("Nó đánh răng rồi, đang đi ngủ chị"), Lang.T("Hai đứa đắp chung áo, ăn hết kẹo rồi nó đánh răng chị")); if (auto) pick = 1; if (pick != 1) yield return Say("me-be-na", mn, nghi); } while (pick != 1);
            yield return Say("me-be-na", mn, Lang.T("Thôi em nói nó ngủ sớm đi, khuya rồi."));
            than = true; na.hide = ban.hide = leu.hide = true; ngu = Do("ngu-chung", 262, 276); // lúc mình đang nghe điện thoại thì hai đứa vô lều ngủ rồi
            foreach (var y in Di(true)) yield return y;
            yield return Tell(Lang.T("Chạy vô tới nơi thì đống lửa còn có mấy cục than. Bé Na ngủ trong lều từ hồi nào, tay còn dính kẹo, hai đứa đắp chung cái áo khoác."));
            foreach (var y in Di(false)) yield return y;
            yield return Ask("me-be-na", mn, Lang.T("Nó ngủ rồi hả? Nãy giờ nó có nhắc chị không em?"), Lang.T("Dạ có, nhắc hoài"), Lang.T("Dạ không, nó chơi mê luôn"));
            yield return Say("me-be-na", mn, pick == 0 ? Lang.T("Thôi em xạo. Nó mà nhắc.") : Lang.T("Chị biết mà. Vậy là chị yên tâm rồi."));
            yield return 1.2f; Sfx.Play("toast", .8f); yield return Tell(Lang.T("Cúp máy chưa được một phút thì có tin nhắn: \"Em nhớ coi nó đắp mền chưa nha.\""));
            yield return Doi(null); Friends.Add(g, Fr("be_na"), 10, true); Ket("trai", 30, "le-ky-trai");
        }

        // ================= ẩm thực: thùng phiếu món ngon =================
        static readonly int[] XeX = { 108, 320, 524 };         // lò cô Út, xe bánh xèo Dì Tám, xe hủ tiếu Anh Bảy
        Act[] DayXe(bool quay)
        {
            var o = new[] { Add("ped-ut", 108, 178), Add("ped-nonla", 300, 178), Add("ped-man", 506, 178) }; foreach (var a in o) if (quay) a.dir = TopView.UP;
            foreach (var (k, x, y) in new[] { ("fest/kl-an-lo0", 108, 208), ("fest/kl-an-xe0", 320, 216), ("fest/kl-an-xe1", 524, 216) }) { var a = Add(null, x, y); a.img = k; } Do("thung-phieu", 216, 262); return o;
        }
        IEnumerator ThungPhieu()
        {
            string cu = Lang.T("Cô Út"), dt8 = Lang.T("Dì Tám"), ab = Lang.T("Anh Bảy"); string[] mat = { "co-ut", "co-qua", "khoa" }, ai = { cu, dt8, ab }; lift = 60;
            back = c => Phong(c, Cl("an-nen")); var xe = DayXe(false); var me = Add("shipper", 264, 288, TopView.LEFT); yield return Light();
            IEnumerable Di(int i, string nhac) // đi qua xe thứ i
            {
                Vo(nhac, true, null); tick = dt => { float d = XeX[i] + (i == 0 ? 30 : 10) - me.x, v = Ngang(Mathf.Sign(d)); if (bot == 2) v *= Mathf.Sin(t * .9f) > -.6f ? -1 : .6f; if (v != 0) { me.x = me.tx = Mathf.Clamp(me.x + v * 126 * dt, 40, 600); me.anim += dt; me.dir = v > 0 ? TopView.RIGHT : TopView.LEFT; } me.di = v != 0; };
                yield return (Func<bool>)(() => Mathf.Abs(XeX[i] + (i == 0 ? 30 : 10) - me.x) < 12); Ra(); Go(me, me.x, 262, TopView.UP); yield return Arrived(me); me.dir = TopView.UP; yield return .15f;
            }
            yield return Tell(Lang.T("Phường để cái thùng ngay gốc cây, ai thấy món nào ngon nhất thì bỏ phiếu cho món đó."));
            foreach (var y in Di(0, Lang.T("←/→ để đi. Cô Út đang ngoắc mình."))) yield return y;
            yield return Ask(mat[0], cu, Lang.T("Con qua xe Dì Tám mua giùm cô cái bánh xèo. Mà đừng nói cô mua nghen."), Lang.T("Sao cô không qua mua?"), Lang.T("Dạ, để con đi cho"));
            yield return Say(mat[0], cu, pick == 0 ? Lang.T("Hai xe đang thi với nhau, cô qua mua kỳ lắm.") : Lang.T("Tiền nè. Nhớ xin thêm rau.")); me.y = me.ty = 288;
            foreach (var y in Di(1, Lang.T("Qua xe bánh xèo của Dì Tám"))) yield return y;
            yield return Ask(mat[1], dt8, Lang.T("Con mua cho ai đó?"), Lang.T("Dạ con mua con ăn"), Lang.T("Dạ, người ta dặn đừng nói")); me.carry = Cl("mon1"); Sfx.Play("pick");
            yield return Say(mat[1], dt8, pick == 0 ? Lang.T("Vậy sẵn con ghé thằng Bảy mua giùm dì tô hủ tiếu. Đừng nói dì mua nghen.") : Lang.T("Vậy hả. Sẵn con ghé thằng Bảy mua giùm dì tô hủ tiếu. Cũng đừng nói dì mua.")); me.y = me.ty = 288;
            foreach (var y in Di(2, Lang.T("Qua xe hủ tiếu của Anh Bảy"))) yield return y;
            me.carry = Cl("mon2"); Sfx.Play("pick"); yield return Say(mat[2], ab, Lang.T("Tô này giao xong, em qua chị Út lấy giùm anh hai xiên nha. Nói em mua ăn, đừng nói anh.")); me.y = me.ty = 288;
            foreach (var y in Di(0, Lang.T("Đem bánh xèo về cho Cô Út"))) yield return y;
            string bx = Lang.T("Bánh xèo"), ht = Lang.T("Hủ tiếu"), xn = Lang.T("Hai xiên nướng"), dua = Lang.T("Đang cầm hai món, đưa món nào đây ta?");
            do { yield return Ask("shipper", "", dua, ht, bx); if (auto) pick = 1; if (pick != 1) yield return Say(mat[0], cu, Lang.T("Cái này đâu phải của cô con.")); } while (pick != 1);
            me.carry = Cl("mon0"); Sfx.Play("pick"); yield return Say(mat[0], cu, Lang.T("Để dưới này nè, đừng cho ai thấy. Còn hai xiên của con đây.")); me.y = me.ty = 288;
            foreach (var y in Di(1, Lang.T("Đem hủ tiếu qua cho Dì Tám"))) yield return y;
            do { yield return Ask("shipper", "", dua, ht, xn); if (auto) pick = 0; if (pick != 0) yield return Say(mat[1], dt8, Lang.T("Dì đâu có kêu món này.")); } while (pick != 0);
            Sfx.Play("pick"); yield return Say(mat[1], dt8, Lang.T("Ờ, đưa đây cho dì. Con đi đi, đứng đây người ta ngó.")); me.y = me.ty = 288;
            foreach (var y in Di(2, Lang.T("Đem hai xiên cho Anh Bảy"))) yield return y;
            me.carry = null; Sfx.Play("coin"); yield return Say(mat[2], ab, Lang.T("Cảm ơn em nha. Ủa, chị Út có hỏi gì không?")); foreach (var a in xe) a.dir = TopView.UP; Go(me, 264, 292, TopView.UP); yield return Arrived(me); yield return .3f;
            yield return Tell(Lang.T("Giao đủ ba món. Ba người đứng quay lưng ra đường mà ăn."));
            yield return Say(mat[0], cu, Lang.T("Ăn được. Mà nước mắm hơi ngọt."));
            yield return Say(mat[1], dt8, Lang.T("Nước lèo này hầm xương thiệt con, không phải bột ngọt."));
            yield return Say(mat[2], ab, Lang.T("Chị Út ướp cái gì mà thơm dữ vậy ta."));

            // tối: mở thùng, xếp từng lá phiếu vô đúng ô. 0 xiên nướng, 1 bánh xèo, 2 hủ tiếu
            yield return Doi(Lang.T("Tối, tới giờ mở thùng phiếu")); Dep(); var la = new List<(int mon, bool dinh)>(); for (int i = 0; i < 12; i++) la.Add((i % 3, i / 3 == 2)); for (int i = 11; i > 0; i--) { int j = Random.Range(0, i + 1); (la[i], la[j]) = (la[j], la[i]); } if (la[0].dinh) { int j = la.FindIndex(q => !q.dinh); (la[0], la[j]) = (la[j], la[0]); }
            var dem = new int[3]; int dang = 0, bay = -1; float bayT = 0, lac = 0, nghi = .3f; bool keo = false; Vector2 vt = new Vector2(SW / 2, 312), tu = vt; var o3 = new RectInt[3]; for (int i = 0; i < 3; i++) o3[i] = new RectInt(28 + i * 200, 44, 184, 118); var ten = new[] { Lang.T("Xiên nướng"), bx, ht };
            back = c => { Nen4(c, Hcl("ban-dem"), 0); for (int i = 0; i < 3; i++) { var r = o3[i]; c.Fill(r.x - 2, r.y - 2, r.width + 4, r.height + 4, Pal.Outline); c.Fill(r.x, r.y, r.width, r.height, new Color32(0xee, 0xe0, 0xc4, 255)); c.Fill(r.x, r.yMax - 4, r.width, 4, new Color32(0xd2, 0xbc, 0x96, 255)); } };
            yield return Tell(Lang.T("Ba xe không ai chịu cho ai đếm, rốt cuộc kêu mình.")); // màn đen, chữ hiện trước
            yield return Light(); Vo(Lang.T("Kéo lá phiếu vô ô của món đó, hoặc bấm 1, 2, 3"), false, null);
            void Bo(int i) { if (dang >= la.Count || bay >= 0) return; tu = vt; if (la[dang].mon != i) { lac = .5f; nghi = .5f; vt = new Vector2(SW / 2, 312); Sfx.Play("lose", .35f); return; } bay = i; bayT = 0; }
            tro = u =>
            {
                var c = u.c; for (int i = 0; i < 3; i++)
                {
                    var r = o3[i]; c.TextOutlined(u.F12, (i + 1) + ". " + ten[i], r.x + r.width / 2, r.y - 22, Pal.White); int n = 0; for (int k = 0; k < dang; k++) if (la[k].mon == i) { Ve4(c, "phieu-" + i + (la[k].dinh ? "d" : ""), r.x + 50 + n * 28, r.y + 104 - n % 2 * 8); n++; }
                    c.TextOutlined(u.F12, dem[i].ToString(), r.xMax - 12, r.yMax - 20, Pal.WallYLight);
                }
                for (int k = Mathf.Min(la.Count - 1, dang + 3); k > dang; k--) Ve4(c, "phieu-" + la[k].mon + (la[k].dinh ? "d" : ""), SW / 2 + (k - dang) * 8, 312 - (k - dang) * 4);
                if (dang < la.Count) { var p = bay >= 0 ? Vector2.Lerp(tu, new Vector2(o3[bay].x + 50 + dem[bay] * 28, o3[bay].y + 104), bayT) : vt; if (lac > 0) p.x += Mathf.RoundToInt(Mathf.Sin(lac * 40)) * 4; Ve4(c, "phieu-" + la[dang].mon + (la[dang].dinh ? "d" : ""), p.x, p.y); }
            };
            tick = dt =>
            {
                lac -= dt; nghi -= dt; if (bay >= 0) { if ((bayT += dt * 5) >= 1) { dem[bay]++; dang++; bay = -1; vt = new Vector2(SW / 2, 312); nghi = .08f; Sfx.Play("pick", .6f); } so = 0; return; }
                if (dang >= la.Count || nghi > 0) { so = 0; return; }
                if (auto || bot > 0) { Bo(bot == 2 ? Random.Range(0, 3) : la[dang].mon); return; }
                if (so >= 1 && so <= 3) { int s = so; so = 0; Bo(s - 1); return; }
                var m = Inp.Mouse2; if (!keo && Inp.Click) { for (int i = 0; i < 3; i++) if (o3[i].Contains(m)) { Bo(i); return; } keo = new RectInt(SW / 2 - 64, 200, 128, 124).Contains(m); } // bấm thẳng vô ô cũng được
                if (!keo) return; if (Inp.MouseHeld) { vt = new Vector2(m.x, m.y + 44); return; } keo = false; for (int i = 0; i < 3; i++) if (o3[i].Contains(m)) { Bo(i); return; } vt = new Vector2(SW / 2, 312);
            };
            yield return (Func<bool>)(() => dang >= la.Count); tick = null; PadNut = null; note = null; yield return .5f;
            lift = 0; yield return Tell(Lang.T("Có ba lá khác mấy lá kia: lá bỏ cho bánh xèo dính bụi than, lá bỏ cho hủ tiếu dính bột nghệ, lá bỏ cho xiên nướng dính nước lèo.")); Sfx.Play("coin");
            yield return Tell(Lang.T("Đếm xong, ba xe huề phiếu.")); yield return Doi(null); Ra(); Dep(); lift = 60;
            back = c => Phong(c, Cl("an-nen"), true); xe = DayXe(false); me = Add("shipper", 264, 288, TopView.UP); xe[0].dir = TopView.RIGHT; xe[2].dir = TopView.LEFT; yield return Light();
            yield return Say(mat[0], cu, Lang.T("Huề hả? Ai mà bỏ cho bánh xèo dữ vậy ta."));
            yield return Say(mat[1], dt8, Lang.T("Người ta ăn ngon thì người ta bỏ chớ sao."));
            yield return Ask(mat[2], ab, Lang.T("Em cười gì vậy?"), Lang.T("Dạ đâu có gì")); me.dir = TopView.LEFT;
            yield return Tell(Lang.T("Mình nhét ba lá dính dơ xuống dưới chót."));
            yield return Doi(null); Ket("an", 40, "le-ky-an");
        }
    }
}
