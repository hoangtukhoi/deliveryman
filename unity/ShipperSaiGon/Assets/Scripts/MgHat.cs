// Lên hát với ban nhạc của Duy (tuần âm nhạc, LeKhu.cs), chỉ bản giờ thật. Vẽ 2x.
// Nốt của bài chạy trên màn LED sau lưng, tới ngay chỗ mình đứng thì hát: rê chuột (kéo tay) lên xuống cho giọng ngang với vạch nốt, giữ để ngân, thả ra lấy hơi.
// Lệch chưa tới một cung vẫn tính là đúng, gần nốt thì giọng tự hút vô. Hát dở vẫn được hát hết bài. Bài là dân ca trong Songs (Nhac.cs), chỉ có nốt, không hiện lời. Giọng hát là Synth.Hat.
// nghe = true: ngồi dưới coi Duy hát, đứng dậy lúc nào cũng được. Toạ độ theo nền 320 x 180. Hình: art/src/make_mg_le_v23.py hat().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class SongStage : FairGame
    {
        const int X = 124, M0 = 58, M1 = 262, TR = 43, DU = 87;                 // chỗ mình đứng, cũng là chỗ nốt chạy tới; hai mép màn LED; hàng của nốt cao nhất, thấp nhất
        const float V = 36, DAO = 3.6f, DUOC = .62f;                             // nốt chạy mấy điểm một giây; dạo đầu mấy giây; ngân đúng chừng này của nốt là trọn điểm
        public const float LECH = 1.7f;                                         // lệch mấy nửa cung vẫn tính là đúng
        public static readonly (string id, int bpm)[] Bai = { ("kimthang", 116), ("cola", 134), ("caybong", 106), ("trongcom", 140) }; // chậm hơn lúc đánh đàn cho kịp luyến

        class Not { public float a, b, dung; public int midi, cau; public bool cuoi; public readonly List<Vector2> an = new List<Vector2>(); } // từ giây a tới giây b; ngân đúng được mấy giây; câu thứ mấy, có phải nốt cuối câu; mấy khúc ngân đúng
        readonly List<Not> nots = new List<Not>(); readonly List<(float t, int loai, int midi, float vol)> tieng = new List<(float, int, int, float)>(); // tiếng đàn, tiếng trống xếp sẵn theo giờ (loai từ 100: trống)
        readonly List<(float t, float midi, bool dung)> vet = new List<(float, float, bool)>(); // vệt giọng trên màn
        public bool chuyen; readonly bool nghe; readonly float lo, hi, nhip; float T, cao, keu, phim, vui = .5f, vetT, diem, tong, cauD, cauT; int ti, ni; bool hat, chuot, keo, dich, dichHat; Vector2Int chuotCu; float keoY, keoCao; // cao: cao độ tay đang chỉ; keu: cao độ nghe được
        string noi; int noiAi; float noiT; readonly int khac = Random.Range(0, 99);

        class Khach { public string ai, hay, duoc, chua; } // khách đứng dưới: câu nói sau một câu hát hay, hát được, hát trật
        static readonly Tr<Khach[]> _Khach = new Tr<Khach[]>(() => new[]
        {
            new Khach { ai = "ped-girl", hay = Lang.T("Anh hát hay ghê!"), duoc = Lang.T("Hát nữa đi anh!"), chua = Lang.T("Anh cứ hát lớn lên, tụi em hát theo cho.") },
            new Khach { ai = "ped-long", hay = Lang.T("Trời, ông hát được dữ ta!"), duoc = Lang.T("Cũng được đó chớ, hát tiếp đi ông."), chua = Lang.T("Kệ, trật thì trật, hát tiếp đi ông!") },
            new Khach { ai = "ped-coba", hay = Lang.T("Giọng con ấm ghê, nghe đã quá trời."), duoc = Lang.T("Nghe được lắm đó con."), chua = Lang.T("Từ từ thôi con, đừng run.") },
            new Khach { ai = "ped-my", hay = Lang.T("Anh hát khúc này hay quá trời!"), duoc = Lang.T("Em quay lại hết rồi đó!"), chua = Lang.T("Không sao đâu anh, bài này khó mà.") },
            new Khach { ai = "ped-uncle", hay = Lang.T("Đó, hát vầy mới hay chớ!"), duoc = Lang.T("Khúc sau lấy hơi kỹ chút nha con."), chua = Lang.T("Lên giọng chút nữa con ơi.") },
            new Khach { ai = "ped-thao", hay = Lang.T("Hay quá em ơi!"), duoc = Lang.T("Bài này hồi nhỏ chị cũng hay hát nè."), chua = Lang.T("Em nghe tiếng đàn rồi hát theo, từ từ thôi.") },
            new Khach { ai = "ped-man", hay = Lang.T("Bữa sau lên hát nữa nha em!"), duoc = Lang.T("Được đó em, tiếp đi."), chua = Lang.T("Hồi nãy anh lên hát còn trật hơn em nữa.") },
            new Khach { ai = "ped-be", hay = Lang.T("Chú hát hay hơn ba con luôn á!"), duoc = Lang.T("Bài này cô giáo có dạy tụi con nè."), chua = Lang.T("Khúc đó con cũng hay hát trật lắm chú.") },
            new Khach { ai = "ped-phuc", hay = Lang.T("Cứ hát đi, để anh chụp cho một tấm!"), duoc = Lang.T("Ổn đó em, cứ vậy đi."), chua = Lang.T("Cứ hát tiếp đi em, không sao đâu.") },
            new Khach { ai = "ped-tit", hay = Lang.T("Hay quá anh ơi!"), duoc = Lang.T("Hát tiếp đi anh, em vỗ tay cho."), chua = Lang.T("Ráng lên anh ơi, sắp hết bài rồi!") },
            new Khach { ai = "ped-nhoc", hay = Lang.T("Chú hát nữa đi chú!"), duoc = Lang.T("Con thuộc bài này luôn đó."), chua = Lang.T("Chú hát giống con hồi mới tập ghê.") },
            new Khach { ai = "ped-rau", hay = Lang.T("Nghe đã lỗ tai thiệt chớ!"), duoc = Lang.T("Ừ, vô nhịp rồi đó con."), chua = Lang.T("Con nghe tiếng trống mà vô, đừng gấp.") },
        });
        static readonly Tr<string[]> _Nghe = new Tr<string[]>(() => new[] { Lang.T("Bài này hồi nhỏ chú nghe hoài."), Lang.T("Ngồi gió mát vầy mà nghe đàn, khỏi muốn về."), Lang.T("Thằng nhỏ này đàn có hồn ghê."), Lang.T("Để em bật đèn điện thoại quơ theo nhịp.") }); // lúc ngồi nghe: chú, cô, chú, em gái
        static readonly int[] _NgheAi = { 4, 2, 11, 0 };

        public SongStage(int bai, bool nghe, Action<int> done) : base(Songs.All[TimBai(bai)].name, "", done)
        {
            toiDa = 3; this.nghe = nghe; var s = Songs.All[TimBai(bai)]; nhip = 60f / Bai[bai % Bai.Length].bpm; float at = DAO; lo = 999;
            for (int i = 0; i < s.notes.Count; i++)
            {
                var (m, len) = s.notes[i]; float d = len * nhip; int cau = 0; for (int r = 0; r < s.rows.Count; r++) if (s.rows[r] <= i) cau = r; bool cuoi = i + 1 == s.notes.Count || s.rows.Contains(i + 1);
                nots.Add(new Not { a = at, b = at + d - (cuoi ? Mathf.Min(.5f, d * .35f) : .05f), midi = m, cau = cau, cuoi = cuoi }); lo = Mathf.Min(lo, m); hi = Mathf.Max(hi, m); // cuối câu chừa một khúc lấy hơi
                tieng.Add((at, Synth.GUITAR, m, nghe ? .34f : .22f)); at += d;
            }
            lo -= 2; hi += 2; cao = keu = nots[0].midi; float het = at;
            for (int i = 0; i < 4; i++) tieng.Add((DAO - (4 - i) * nhip * (s.cb >= 4 ? 2 : 1) * .5f, 107, 0, .4f)); Quat(s.chords[0] == "-" ? "Am" : s.chords[0], .5f, .3f); // dạo đầu: quạt một hợp âm, gõ dùi bốn cái
            for (int k = 0; k < s.chords.Length; k++)
            {
                float t0 = DAO + (s.pick + k * s.cb) * nhip; if (t0 >= het - .1f) break; if (s.chords[k] == "-") continue; Quat(s.chords[k], t0, .3f); Quat(s.chords[k], t0 + s.cb * .5f * nhip, .15f, 3); tieng.Add((t0, 102, 0, .4f)); tieng.Add((t0 + s.cb * .5f * nhip, 101, 0, .16f));
            }
            for (float q = DAO; q < het; q += nhip) tieng.Add((q, 108, 0, .22f));
            string cuoiBai = s.chords[s.chords.Length - 1]; Quat(cuoiBai, het + .05f, .3f); tieng.Add((het + .05f, 100, 0, .3f)); tieng.Sort((p, q) => p.t.CompareTo(q.t));
        }
        static int TimBai(int bai) => Array.FindIndex(Songs.All, x => x.id == Bai[bai % Bai.Length].id);
        public static string Ten(int bai) => Songs.All[TimBai(bai)].name;
        /// <summary>quạt một hợp âm, sáu dây kêu lệch nhau một chút; tu: bỏ mấy dây trầm</summary>
        void Quat(string ch, float t, float vol, int tu = 0) { var d = GuitarScreen.The(ch); int k = 0; for (int i = tu; i < d.Length; i++) if (d[i] > 0) tieng.Add((t + k++ * .024f, Synth.GUITAR, d[i], vol)); }

        // cho bài tự thử, máy tự hát
        public (float a, float b, int midi) TestNot(float sau) { foreach (var n in nots) if (n.b > T + sau) return (n.a - T, n.b - T, n.midi); return (99, 99, 60); } public void TestHat(bool on, float midi) { dich = true; dichHat = on; den = midi; }
        public float TestDung => tong > 0 ? diem / tong : 0; public int TestSo => nots.Count; public float TestDai => nots[nots.Count - 1].b; public float TestGio => T; public float TestCao => cao; public bool TestNoi => noiT > 0; float den;
        public static int Ve(float dung) => dung >= .72f ? 3 : dung >= .42f ? 2 : 1;

        void Noi(int ai, string s, float t = 2.6f) { noiAi = ai; noi = s; noiT = t; }
        float PX => (DU - TR) * 2 / (hi - lo); // một nửa cung cao mấy điểm màn hình

        protected override void Step(float dt)
        {
            T += dt; noiT -= dt; while (ti < tieng.Count && tieng[ti].t <= T) { var e = tieng[ti++]; if (e.loai >= 100) Synth.Drum(e.loai - 100, e.vol); else Synth.Note(e.loai, e.midi, e.vol); }
            while (ni < nots.Count && nots[ni].b <= T) Het(nots[ni++]);
            var n = ni < nots.Count ? nots[ni] : null; bool trong = n != null && T >= n.a, sap = n != null && n.a - T < .2f; float d = n == null ? 0 : n.midi - cao, hut = 0;
            if (nghe) { hat = trong; if (n != null && n.a - T < .12f) cao = Mathf.MoveTowards(cao, n.midi, dt * 60); keu = cao; }
            else
            {
                DieuKhien(dt); d = n == null ? 0 : n.midi - cao; hut = (trong || sap) && hat ? Mathf.Clamp01(1 - (Mathf.Abs(d) - .6f) / 1.6f) : 0;
                if (!chuot) { float k = d * hut * Mathf.Min(1, dt * 4); cao += k; keoCao += k; } // kéo tay, bấm phím: ngân trúng thì chỗ tay chỉ cũng dời về đúng nốt, câu sau khỏi lệch dồn
                keu = Mathf.Lerp(keu, cao + d * hut, 1 - Mathf.Exp(-dt * 26));
            }
            bool dung = trong && hat && Mathf.Abs(n.midi - cao) <= LECH;
            if (dung) { n.dung += dt; int m = n.an.Count - 1; if (m >= 0 && T - n.an[m].y < dt * 1.5f + .001f) n.an[m] = new Vector2(n.an[m].x, T); else n.an.Add(new Vector2(T - dt, T)); }
            if (hat && (vetT -= dt) <= 0) { vetT = .028f; vet.Add((T, keu, dung || !trong)); if (vet.Count > 80) vet.RemoveAt(0); }
            Synth.Hat(keu - 12, hat ? .5f : 0);
            if (nghe) { if ((int)(T / 8) != (int)((T - dt) / 8)) { int k = ((int)(T / 8) + khac) % _NgheAi.Length; Noi(_NgheAi[k], _Nghe.V[k], 3.4f); } vui = .7f; if (space || enter || T > nots[nots.Count - 1].b + 3) Dung(); space = enter = false; return; }
            space = enter = false; if (ni >= nots.Count && T > nots[nots.Count - 1].b + 1.1f) End(Ve(diem / tong));
        }
        /// <summary>đang ngồi nghe mà đứng dậy: nghe được chừng nửa bài trở lên mới tính vô sổ</summary>
        void Dung() { over = true; t = 1; tickets = T >= 14 ? 1 : 0; Xong(); }
        void Het(Not n)
        {
            float f = Mathf.Min(1, n.dung / ((n.b - n.a) * DUOC)), w = Mathf.Max(.3f, n.b - n.a); diem += f * w; tong += w; cauD += f * w; cauT += w; vui = Mathf.Lerp(vui, f, .22f); if (nghe || !n.cuoi) return;
            float k = cauD / cauT; cauD = cauT = 0; if (ni >= nots.Count - 1) return; int i = (n.cau * 5 + khac) % _Khach.V.Length; var q = _Khach.V[i]; Noi(i, k >= .72f ? q.hay : k >= .42f ? q.duoc : q.chua);
        }

        void DieuKhien(float dt)
        {
            if (dich) { cao = Mathf.MoveTowards(cao, den, dt * 34); hat = dichHat; return; }
            float v = (Inp.Held(K.Up) ? 1 : 0) - (Inp.Held(K.Down) ? 1 : 0); phim = Mathf.MoveTowards(phim, v * 15, dt * 70); if (v != 0) chuot = false; cao += phim * dt; var m = Inp.Mouse2;
            if (Pad.On)
            {
                chuot = false; if (Inp.Click || !keo && Inp.MouseHeld) { keo = true; keoY = m.y; keoCao = cao; } else if (!Inp.MouseHeld) keo = false; // kéo từ chỗ nào trên màn hình cũng được, tay khỏi che nốt
                if (keo) cao = keoCao + (keoY - m.y) / (PX * 1.6f);
            }
            else { if (m != chuotCu) { if (chuotCu.x > 0) chuot = true; chuotCu = m; } if (chuot) cao = Mathf.Lerp(cao, Mathf.Lerp(hi, lo, (m.y * .5f - TR) / (DU - TR)), 1 - Mathf.Exp(-dt * 24)); }
            cao = Mathf.Clamp(cao, lo, hi); hat = t > .3f && (Inp.Held(K.Brake) || Inp.MouseHeld);
        }

        protected override void Paint(Ui u, Canvas32 c) { }
        static readonly Color32 Ke = new Color32(58, 47, 98, 255), Tim = new Color32(146, 124, 216, 255), TimS = new Color32(188, 168, 242, 255), TimT = new Color32(108, 88, 172, 255), Mo = new Color32(78, 66, 122, 255), Vang = new Color32(255, 196, 88, 255), VangS = new Color32(255, 232, 160, 255), VangT = new Color32(222, 142, 62, 255), Trat = new Color32(236, 112, 128, 255), Kem = new Color32(255, 248, 222, 255);
        float Y(float midi) => Mathf.Lerp(DU, TR, (midi - lo) / (hi - lo));
        static void O(Canvas32 c, int x0, int x1, int y, int h, Color32 m) { x0 = Mathf.Max(x0, M0); x1 = Mathf.Min(x1, M1); if (x1 > x0) c.Fill(x0 * 2, y * 2, (x1 - x0) * 2, h * 2, m); }
        static void Vach(Canvas32 c, int x0, int x1, int y, Color32 sang, Color32 mau, Color32 toi) { if (x1 - x0 < 3) { O(c, x0, x1, y - 1, 3, mau); return; } O(c, x0 + 1, x1 - 1, y - 2, 1, sang); O(c, x0, x1, y - 1, 3, mau); O(c, x0 + 1, x1 - 1, y + 2, 1, toi); }
        int Xt(float s) => Mathf.RoundToInt(X + (s - T) * V);

        void Man(Canvas32 c)
        {
            for (int i = 0; i < 5; i++) O(c, M0, M1, Mathf.RoundToInt(Mathf.Lerp(TR + 4, DU - 4, i / 4f)), 1, Ke);
            for (int y = 34; y < 92; y += 4) O(c, X, X + 1, y, 2, TimT);
            foreach (var n in nots)
            {
                int a = Xt(n.a), b = Xt(n.b), y = Mathf.RoundToInt(Y(n.midi)); if (b <= M0 || a >= M1) continue; bool qua = b <= X; if (qua) Vach(c, a, b, y, Mo, Mo, Mo); else Vach(c, a, b, y, TimS, Tim, TimT);
                foreach (var q in n.an) Vach(c, Mathf.Max(a, Xt(q.x)), Mathf.Min(b, Xt(q.y)), y, VangS, Vang, VangT);
            }
            foreach (var q in vet) { int x = Xt(q.t); O(c, x, x + 1, Mathf.RoundToInt(Y(q.midi)), 1, q.dung ? Kem : Trat); }
            int yy = Mathf.RoundToInt(Y(keu)); if (!hat) { O(c, X - 1, X + 2, yy - 1, 3, TimS); return; }
            var nn = ni < nots.Count ? nots[ni] : null; bool lech = !nghe && nn != null && T >= nn.a && Mathf.Abs(nn.midi - cao) > LECH; c.Fill((X - 4) * 2, (yy - 4) * 2, 18, 18, Pal.A(lech ? Trat : Vang, 70)); O(c, X - 1, X + 2, yy - 2, 5, lech ? Trat : Kem); O(c, X - 2, X + 3, yy - 1, 3, lech ? Trat : Kem);
            if (lech) { int s = nn.midi > cao ? -1 : 1; for (int i = 0; i < 3; i++) O(c, X - i, X + 1 + i, yy + s * (9 - i), 1, VangS); } // mũi tên nhỏ: giọng phải lên hay xuống
        }

        protected override bool VeMoi(Ui g, float dt)
        {
            var c = g.c; c.Nen2(Mg.Hinh(Mg.BanNgay ? "ht-nen" : "ht-nen-dem"), 0, 0, Mg.Toi); Man(c); int nh = (int)(veT * 6); float ph = (T + xongT) / nhip;
            TopView.Person(c, "ped-drum", TopView.DOWN, 1, 464, 200 - (int)ph % 2 * 2, 2); Mg.Dan(c, "ht-trong", 464, 232);
            int dx = nghe ? X : 80; if (nghe) { TopView.Shadow(c, (X + 16) * 2, 244, 7); Mg.Dan(c, "ht-mic", (X + 16) * 2, 244, true); }
            TopView.Shadow(c, dx * 2, 244, 11); TopView.Blit(c, Mg.Khung("props/mg/ht-duy", 32, nh % 12), dx * 2, 248, 2);
            if (!nghe) { TopView.Shadow(c, X * 2, 252, 11); TopView.Blit(c, Mg.Khung("props/mg/ht-minh", 16, hat ? (int)ph % 2 * 2 : nh % 6), X * 2, 254, 2); }
            var ks = _Khach.V; bool gio = over ? tickets >= 2 : vui > .64f; float dua = Mathf.Sin(ph * Mathf.PI / 2);
            for (int h = 0; h < 2; h++) for (int i = h; i < ks.Length; i += 2)
                {
                    bool minh = nghe && i == 5; string ai = minh ? "shipper" : ks[i].ai; int x = (22 + i * 25 + Mathf.RoundToInt(dua * (gio ? 1.4f : .6f))) * 2, y = (171 + h * 5) * 2; string mua = "nt-mua-" + ai.Substring(4);
                    if (gio && !minh && Art.Has("props/mg/" + mua) && ((int)(ph / 2) + i) % 3 != 0) TopView.Blit(c, Mg.Khung("props/mg/" + mua, 16, 5), x, y, 2, i % 4 == 0); else TopView.Person(c, ai, TopView.UP, 1, x, y - (gio && !minh ? ((int)ph + i) % 2 * 4 : 0), 2);
                }
            if (over && tickets == 3) for (int i = 0; i < 26; i++) { float r = Mathf.Repeat(xongT * (.32f + i % 5 * .05f) + i * .137f, 1); c.Fill(((i * 53 + 20) % 300 + Mathf.RoundToInt(Mathf.Sin(r * 9 + i) * 4)) * 2, Mathf.RoundToInt(24 + r * 140) * 2, 4, 2 + i % 2 * 2, new[] { Vang, Trat, TimS, Pal.TealLight }[i % 4]); } // giấy màu
            if (noiT > 0 && noi != null && !over) Mg.Loi(g, noi, (22 + noiAi * 25) * 2, 290 + noiAi % 2 * 6, 190);
            Mg.Bang(g, title, over || nghe || tong < .1f ? null : string.Format(Lang.T("Đúng tông {0}%"), Mathf.RoundToInt(diem / tong * 100)));
            if (!over) g.HintBar(nghe ? Lang.T("Space: đứng dậy") : Lang.T("Giữ chuột hoặc Space: hát · rê lên xuống theo nốt"), Ui.SH - 24);
            if (nghe && !over && Inp.Click && t > .6f) space = true;
            if (over && chuyen) { if (xongT > 1.8f) Xong(); return true; } // hát trong chuyện lễ thì không có vé, hết bài là chuyện đi tiếp
            if (over && !nghe && KetThuc(g)) Xong();
            return true;
        }
    }
}
