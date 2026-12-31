// Lô tô (bản giờ thật): gánh lô tô ở công viên Xóm Hẻm Rối trong mùa lễ. Lựa một trong ba tờ, chị hô số ngâm hai câu lục bát rồi mới xướng số, có trong tờ thì bấm vô ô đó đặt hột me.
// Đủ năm số một hàng ngang thì bấm KINH, chậm quá thì có người kinh trước. Bấm "Hô tiếp" hoặc bấm vô chị hô số để khỏi chờ.
// Số từ 1 tới 30, mỗi ván chỉ bỏ 24 trái vô rổ cho lẹ xong (số nào không có trong rổ thì không nằm trên tờ nào). Hình: art/src/make_mg_v23.py loto().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class LotoGame : FairGame
    {
        public const int SO = 30, COT = 10;
        const float CAU2 = .7f, XUONG = 1.5f, KE_TIEP = 3.9f, KIP = 1.4f; // giây: ra câu thứ hai, xướng số, qua số kế; sau khi xướng bao lâu thì người khác la kinh
        // 30 câu hò, câu thứ n cho số n; " / " là chỗ xuống dòng
        static readonly Tr<string[]> _Ho = new Tr<string[]>(() => new[]
        {
            Lang.T("Sáng ra làm một ly trà, / Ngồi coi xe cộ chạy qua trước nhà."),
            Lang.T("Mưa rơi đường hẻm còn dài, / Áo mưa một cái che hai đứa mình."),
            Lang.T("Nhà em có mấy chậu hoa, / Sáng nay mèo phá bể ba cái rồi."),
            Lang.T("Bàn tròn bốn ghế bốn ông, / Ông nào cũng nói là không có say."),
            Lang.T("Chiều qua về ngoại ghé thăm, / Ngoại cho chục trứng, bể năm trái rồi."),
            Lang.T("Sáu giờ tan sở kẹt xe, / Nhích lên chút xíu rồi nghe bóp còi."),
            Lang.T("Tháng này bảy bữa ăn mì, / Lương chưa lãnh được còn gì mà ăn."),
            Lang.T("Sáng ra bà Tám bán xôi, / Bán chưa hết nửa mà ngồi tám luôn."),
            Lang.T("Xoài nhà hàng xóm chín cây, / Rụng qua bên dãy trọ này thì ăn."),
            Lang.T("Khách quen mở cửa tươi cười, / Kêu em khỏi thối, cho mười ngàn luôn."),
            Lang.T("Đêm nay mười một giờ hơn, / Xóm còn ai thức mà đờn nỉ non."),
            Lang.T("Trưa nay đứng bóng mười hai, / Chờ giao hộp bún mà ai đâu rồi."),
            Lang.T("Đêm qua trăng sáng mười ba, / Ra hiên ngồi hát cả nhà cùng nghe."),
            Lang.T("Thằng em mười bốn tuổi thôi, / Mà cao hơn cái tủ rồi bà con."),
            Lang.T("Bánh mì ổ nhỏ mười lăm, / Ăn xong kiếm võng mà nằm nghỉ trưa."),
            Lang.T("Trăng đêm mười sáu tròn vo, / Con mèo trên mái nằm co ngó hoài."),
            Lang.T("Hôm nay mười bảy đơn hàng, / Giao xong ngó lại phố đang lên đèn."),
            Lang.T("Leo lên mười tám bậc thang, / Khách kêu đi lộn, nhà đàng sau lưng."),
            Lang.T("Số nhà mười chín ở đâu, / Đi hoài mới thấy nằm sâu cuối đường."),
            Lang.T("Mì xe đầu hẻm hai mươi, / Xin thêm nước béo cô cười cho luôn."),
            Lang.T("Mưa luôn hăm mốt bữa rồi, / Đồ phơi trong bếp toàn hôi mùi hành."),
            Lang.T("Tháng này mới bữa hăm hai, / Mà lương đã hết, còn xài chi đây."),
            Lang.T("Hăm ba ông Táo về trời, / Cưỡi con cá chép, khỏi mời cũng đi."),
            Lang.T("Mỗi ngày hăm bốn giờ tròn, / Mà anh ngủ miết vẫn còn chưa xong."),
            Lang.T("Phòng em ở số hăm lăm, / Nóng như cái bếp, ai thăm cũng về."),
            Lang.T("Eo em hăm sáu hồi xưa, / Giờ ăn bún mắm hết vừa quần luôn."),
            Lang.T("Đón xe hăm bảy về nhà, / Ngủ quên một giấc xe ra bến rồi."),
            Lang.T("Tháng Hai hăm tám ngày thôi, / Lương chưa xài hết tới hồi lãnh thêm."),
            Lang.T("Phòng trên hăm chín có ai, / Nửa đêm kéo ghế lai rai tới giờ."),
            Lang.T("Xong xuôi tới tối ba mươi, / Nhà nào cũng có tiếng cười tới khuya."),
        });
        public static string[] Ho => _Ho.V;

        readonly int[][] to = new int[3][]; // mỗi tờ 3 hàng x 10 ô, 0 là ô trống
        readonly bool[] hot = new bool[3 * COT], ra = new bool[SO + 1]; readonly List<int> ro = new List<int>(); // hột me đã đặt; số đã xướng; trái cầu trong rổ, bốc từ đầu
        int phase, chon = 1, n, khac, ke, con; float hoT, saiT = 9, ketT; bool trung; // 0 lựa tờ, 1 đang hô, 2 có người kinh; n: đang hô trái thứ mấy (từ 1); khac: tới trái này thì người khác kinh; ke: người đó đứng chỗ nào; con: ô đang chỉ bằng phím
        static readonly (string k, int i, int x, int y)[] Coi = { ("nl-k", 0, 26, 252), ("nl-k", 4, 72, 258), ("dp-k", 1, 118, 252), ("nl-k", 2, 164, 258), ("dp-k", 0, 474, 258), ("nl-k", 5, 520, 252), ("nl-k", 1, 566, 258), ("nl-k", 3, 612, 252) };
        static readonly (Color32 dam, Color32 lot)[] Mau = { (new Color32(0xd2, 0x3c, 0x3c, 255), new Color32(0xee, 0x7c, 0x6c, 255)), (new Color32(0x2f, 0x8a, 0x5a, 255), new Color32(0x74, 0xc0, 0x86, 255)), (new Color32(0x2f, 0x66, 0xb0, 255), new Color32(0x78, 0xae, 0xe6, 255)) };
        static readonly Color32 Giay = new Color32(0xff, 0xf6, 0xe2, 255), Mo = new Color32(0x8a, 0x4c, 0x30, 255);
        static readonly RectInt Kinh = new RectInt(532, 238, 104, 64), Tiep = new RectInt(532, 310, 104, 26);

        public LotoGame(Action<int> done) : base(Lang.T("Lô tô"), "", done)
        {
            var bo = new HashSet<int>(); while (bo.Count < 6) { int c = Random.Range(0, COT); if (!bo.Contains(c)) bo.Add(c); } // sáu cột, mỗi cột bớt một số
            var co = new List<int>[COT]; for (int c = 0; c < COT; c++) { co[c] = new List<int> { 3 * c + 1, 3 * c + 2, 3 * c + 3 }; if (bo.Contains(c)) co[c].RemoveAt(Random.Range(0, 3)); ro.AddRange(co[c]); }
            Tron(ro); for (int i = 0; i < 3; i++) to[i] = InTo(co); khac = Random.Range(16, 23); ke = Random.Range(0, Coi.Length);
        }
        static void Tron<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }

        // một tờ: mỗi hàng năm số, mỗi cột một hoặc hai số, trong cột số nhỏ nằm trên
        static int[] InTo(List<int>[] co)
        {
            var cot = new List<int>(); for (int c = 0; c < COT; c++) cot.Add(c); Tron(cot);
            var hang = new List<List<int>> { cot.GetRange(0, 5), cot.GetRange(5, 5) }; Tron(cot); hang.Add(cot.GetRange(0, 5)); Tron(hang);
            var o = new int[3 * COT];
            for (int c = 0; c < COT; c++)
            {
                var h = new List<int>(); for (int r = 0; r < 3; r++) if (hang[r].Contains(c)) h.Add(r);
                var s = new List<int>(co[c]); Tron(s); s = s.GetRange(0, h.Count); s.Sort(); for (int i = 0; i < h.Count; i++) o[h[i] * COT + c] = s[i];
            }
            return o;
        }

        int[] To => to[chon];
        int Dang => n > 0 ? ro[n - 1] : 0; // số đang hô
        int Dem(int r) { int k = 0; for (int c = 0; c < COT; c++) if (To[r * COT + c] > 0 && hot[r * COT + c]) k++; return k; }
        int Nhat { get { int m = 0; for (int r = 0; r < 3; r++) m = Mathf.Max(m, Dem(r)); return m; } }
        public static int Ve(int hang) => hang >= 5 ? 5 : hang == 4 ? 3 : hang == 3 ? 2 : 1;

        static RectInt OTo(int i) => new RectInt(12 + i * 208, 258, 200, 74);       // ba tờ để lựa
        static RectInt O(int k) => new RectInt(120 + k % COT * 40, 254 + k / COT * 32, 40, 32); // ô trên tờ của mình

        protected override void Step(float dt)
        {
            saiT += dt;
            if (phase == 0)
            {
                if (Inp.Down(K.Left)) { chon = (chon + 2) % 3; Sfx.Play("click"); } if (Inp.Down(K.Right)) { chon = (chon + 1) % 3; Sfx.Play("click"); }
                if (t > .35f) for (int i = 0; i < 3; i++) if (Inp.ClickIn(OTo(i))) { Lua(i); return; }
                if (t > .35f && (space || enter)) Lua(chon);
                return;
            }
            if (phase == 2) { if ((ketT += dt) > 2.4f) End(trung ? 5 : Ve(Mathf.Min(4, Nhat))); return; }
            float cu = hoT; hoT += dt;
            if (cu < XUONG && hoT >= XUONG) Xuong();
            if (n >= khac && hoT > XUONG + KIP) { trung = false; phase = 2; ketT = 0; Sfx.Play("cheer", .6f); return; }
            int dx = (Inp.Down(K.Right) ? 1 : 0) - (Inp.Down(K.Left) ? 1 : 0), dy = (Inp.Down(K.Down) ? 1 : 0) - (Inp.Down(K.Up) ? 1 : 0); if (dx != 0 || dy != 0) { con = (con + dx + dy * COT + 3 * COT) % (3 * COT); Sfx.Play("click", .4f); }
            for (int k = 0; k < 3 * COT; k++) if (Inp.ClickIn(O(k))) { Dat(k); return; }
            if (space) { Dat(con); return; }
            if (enter || Inp.ClickIn(Kinh)) { LaKinh(); return; }
            if (hoT > KE_TIEP || Inp.ClickIn(Tiep) || Inp.ClickIn(new RectInt(230, 60, 220, 150))) HoTiep();
        }

        public void Lua(int i) { if (phase != 0) return; chon = i; phase = 1; for (con = 0; To[con] == 0; con++) { } Sfx.Play("pick"); n = 1; hoT = -1.6f; }
        void Xuong() { ra[Dang] = true; Sfx.Play("drum", .8f, 1.2f); }
        /// <summary>chưa xướng thì xướng liền, xướng rồi thì qua số kế</summary>
        public void HoTiep()
        {
            if (phase != 1) return; if (hoT < XUONG) { hoT = XUONG; Xuong(); return; }
            if (n >= khac || n >= ro.Count) return; n++; hoT = 0;
        }
        public void Dat(int k)
        {
            if (To[k] == 0 || hot[k]) return; con = k;
            if (!ra[To[k]]) { saiO = k; saiT = 0; Sfx.Play("lose", .3f, 1.4f); return; }
            hot[k] = true; Sfx.Play("pick", .8f, 1.2f);
        }
        int saiO = -1; // ô vừa bấm mà số chưa hô, hoặc -2: la kinh hụt
        public void LaKinh()
        {
            if (phase != 1) return; if (Nhat < 5) { saiO = -2; saiT = 0; Sfx.Play("lose", .5f); return; }
            trung = true; phase = 2; ketT = 0; Sfx.Play("win"); Sfx.Play("cheer", .7f);
        }
        // cho bài tự thử
        public int TestSo => hoT >= XUONG ? Dang : 0; public int TestLuot => n; public int TestKhac => khac; public int[] TestTo => To; public bool TestXong => phase == 2; public bool TestTrung => trung; public int TestNhat => Nhat; public List<int> TestRo => ro;

        protected override void Paint(Ui u, Canvas32 c) { }

        protected override bool VeMoi(Ui u, float dt)
        {
            var c = u.c; bool vui = phase == 2 && ketT < 2.2f || over && xongT < 2; float now = veT;
            c.Nen2(Mg.Hinh(Mg.BanNgay ? "lt-nen" : "lt-nen-dem"), 0, 0, Mg.Toi); DayDen(c, 0, 144, 92); DayDen(c, 496, 640, 92);
            // trên sân khấu: rổ cầu, chị hô số, micro, bảng số
            Mg.Dan(c, "lt-ro", 252, 208); bool boc = phase == 1 && hoT < .45f; TopView.Person(c, "ped-girl", boc ? TopView.LEFT : TopView.DOWN, 1, 326, 206 - (phase == 1 && hoT > XUONG && hoT < XUONG + .5f || vui && trung ? Nhun(0) : 0)); Mg.Dan(c, "lt-mic", 352, 210);
            GridShop.Wood(c, 398, 138, 66, 50); c.Fill(404, 144, 54, 38, Pal.Outline); c.Fill(405, 145, 52, 36, Giay);
            if (phase > 0 && (hoT >= XUONG || phase == 2)) { bool bat = phase == 1 && hoT < XUONG + .16f; c.Text(Art.F24, Dang.ToString(), 431, 149 - (bat ? 3 : 0), Mau[0].dam, 1); }
            else if (phase == 1 && n > 1) c.Text(u.F12, ro[n - 2].ToString(), 431, 156, Pal.ConcreteLight, 1);

            // ---------- bà con đứng dưới, mỗi người một tờ ----------
            for (int i = 0; i < Coi.Length; i++) { var p = Coi[i]; bool no = phase == 2 && !trung && i == ke; Nguoi(c, p.k + p.i, p.i, p.x, p.y, no || vui && trung ? Nhun(i) : 0); }
            if (phase == 1 && n >= khac - 2 && hoT > XUONG + .3f) Mg.Loi(u, Lang.T("Chờ có một số nữa thôi!"), Coi[ke].x, Coi[ke].y - 68, 160);
            if (phase == 2 && !trung) Mg.Loi(u, Lang.T("Kinh!!!"), Coi[ke].x, Coi[ke].y - 68 - Nhun(ke), 90);

            // ---------- chị hô số nói ----------
            string noi = phase == 2 ? trung ? Lang.T("Trúng rồi bà con ơi! Đưa tờ đây chị dò lại coi.") : Lang.T("Có người kinh rồi! Bà con gom hột me lại, mình qua ván khác.") : saiO == -2 && saiT < 2.4f ? Lang.T("Khoan, dò lại đi em, chưa đủ hàng mà.") : null;
            if (over) { }
            else if (noi != null) Mg.Loi(u, noi, 326, 138, 230);
            else if (phase == 1 && hoT < 0) Mg.Loi(u, Lang.T("Cờ ra con mấy, con mấy gì ra?"), 326, 138, 230);
            else if (phase == 0) Mg.Loi(u, Lang.T("Lựa tờ đi bà con ơi, chọn số đẹp lấy hên nha!"), 326, 138, 230);
            else
            {
                var h = Ho[Dang - 1].Split(new[] { " / " }, StringSplitOptions.None); var ls = new List<string> { h[0] }; if (hoT > CAU2 && h.Length > 1) ls.Add(h[1]); if (hoT > XUONG) ls.Add(string.Format(Lang.T("Số {0}!"), Dang));
                Mg.Bong(u, ls, 326, 138, Mathf.Max(u.F10.Width(h[0]), h.Length > 1 ? u.F10.Width(h[1]) : 0));
            }

            if (phase == 0) VeLua(u); else VeTo(u);
            Mg.Bang(u, title, phase == 0 ? Lang.T("Lựa một tờ") : string.Format(Lang.T("Đã hô {0} số"), hoT >= XUONG ? n : n - 1));
            if (over && KetThuc(u)) Xong();
            return true;
        }

        void VeLua(Ui u)
        {
            var c = u.c; GridShop.Wood(c, 4, 234, 632, 122); c.TextOutlined(u.F12, Lang.T("Bấm vô tờ muốn lấy"), 320, 238, Pal.White);
            for (int i = 0; i < 3; i++) { var r = OTo(i); if (i == chon) c.Fill(r.x - 3, r.y - 3, r.width + 6, r.height + 6, Pal.WallYLight); Tam(u, to[i], i, r.x, r.y, 20, 24, u.F10, false); c.TextOutlined(u.F10, (i + 1).ToString(), r.x + r.width / 2, r.yMax + 5, i == chon ? Pal.WallYLight : Pal.White); }
        }

        // tờ lô tô: ô trống tô màu của tờ, ô có số nền giấy
        void Tam(Ui u, int[] o, int mau, int x, int y, int w, int h, PFont f, bool cua)
        {
            var c = u.c; var (dam, lot) = Mau[mau]; c.Fill(x - 1, y - 1, w * COT + 2, h * 3 + 2, Pal.Outline);
            for (int k = 0; k < 3 * COT; k++)
            {
                int a = x + k % COT * w, b = y + k / COT * h; bool co = o[k] > 0, du = cua && Dem(k / COT) == 5; c.Fill(a, b, w, h, dam);
                bool sai = cua && saiO == k && saiT < .5f;
                c.Fill(a + 1, b + 1, w - 2, h - 2, !co ? lot : sai ? Pal.RedLight : du && (int)(veT * 4) % 2 == 0 ? Pal.WallYLight : Giay);
                if (!co) { c.Fill(a + 3, b + 3, w - 6, 1, Pal.A(Pal.White, 60)); continue; }
                if (!cua) { c.Text(f, o[k].ToString(), a + w / 2, b + h / 2 - 7, Pal.Outline, 1); continue; }
                c.Text(f, o[k].ToString(), a + (hot[k] ? 13 : w / 2), b + (hot[k] ? 3 : 8), hot[k] ? Pal.Concrete : Pal.Outline, 1);
                if (hot[k]) Mg.Dan(c, "lt-hot" + k % 3, a + 26, b + 27);
            }
        }

        void VeTo(Ui u)
        {
            var c = u.c;
            // số đã hô
            GridShop.Wood(c, 4, 234, 106, 122); c.TextOutlined(u.F10, Lang.T("Số đã hô"), 57, 237, Pal.White); GridShop.Line(c, 10, 253, 94);
            for (int i = 0; i < SO; i++) { int x = 9 + i % 6 * 16, y = 257 + i / 6 * 19; bool co = ra[i + 1], moi = co && i + 1 == Dang; if (moi) c.Fill(x, y - 1, 16, 16, Pal.Outline); c.TextOutlined(u.F10, (i + 1).ToString(), x + 8, y, moi ? Pal.White : co ? Pal.WallYLight : Mo); }
            // tờ của mình
            GridShop.Wood(c, 114, 234, 412, 122); int thieu = 5 - Nhat;
            string s = saiO >= 0 && saiT < 1.6f ? string.Format(Lang.T("Số {0} chưa hô mà"), To[saiO]) : phase == 2 ? "" : thieu == 0 ? Lang.T("Đủ hàng rồi, la kinh đi!") : n <= 3 ? Lang.T("Bấm vô số vừa hô để đặt hột me") : thieu == 1 ? Lang.T("Chờ một số nữa thôi") : "";
            if (s != "") c.TextOutlined(u.F10, s, 320, 237, thieu == 0 ? Pal.WallYLight : Pal.White); else c.TextOutlined(u.F10, Lang.T("Tờ của mình"), 320, 237, Pal.White);
            Tam(u, To, chon, 120, 254, 40, 32, u.F12, true);
            if (!Pad.On && !over && phase == 1) { var r = O(con); c.Fill(r.x, r.y, r.width, 2, Pal.Orange); c.Fill(r.x, r.yMax - 2, r.width, 2, Pal.Orange); c.Fill(r.x, r.y, 2, r.height, Pal.Orange); c.Fill(r.xMax - 2, r.y, 2, r.height, Pal.Orange); }
            // nút KINH, nút hô tiếp
            bool du = Nhat == 5 && phase == 1, hv = Inp.Over(Kinh); int nay = du ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(veT * 6)) * 3) : 0; var q = new RectInt(Kinh.x, Kinh.y - nay, Kinh.width, Kinh.height);
            c.Fill(q.x + 2, Kinh.y + 3, q.width, q.height, Pal.A(Pal.Outline, 120)); c.Fill(q.x + 1, q.y, q.width - 2, q.height, Pal.Outline); c.Fill(q.x, q.y + 1, q.width, q.height - 2, Pal.Outline);
            c.Fill(q.x + 2, q.y + 2, q.width - 4, q.height - 4, hv || du ? Pal.RedLight : Mau[0].dam); c.Fill(q.x + 2, q.y + 2, q.width - 4, 3, Mau[0].lot); c.Fill(q.x + 2, q.yMax - 7, q.width - 4, 5, new Color32(0x9a, 0x24, 0x2c, 255));
            c.TextOutlined(Art.F24, Lang.T("KINH!"), q.x + q.width / 2, q.y + 16, du ? Pal.WallYLight : Pal.White);
            GridShop.WoodBtn(c, Tiep, Inp.Over(Tiep)); c.TextOutlined(u.F10, Lang.T("Hô tiếp"), Tiep.x + Tiep.width / 2, Tiep.y + 6, Pal.White);
        }
    }
}
