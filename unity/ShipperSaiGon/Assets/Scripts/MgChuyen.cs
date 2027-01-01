// Bóng chuyền bãi biển (tuần đón hè, LeKhu.cs), chỉ bản giờ thật. Vẽ 2x.
// Mình với Tít một bên lưới, hai đứa nhỏ bên kia. Vòng tròn trên cát là chỗ banh sắp rơi, chạy tới đó là đỡ được; canh lúc banh tới mà nhảy đập thì banh đi mạnh, tụi nhỏ hay đỡ hụt.
// Không tính giờ: rớt ba trái, hay đánh qua lưới đủ NGHI cái thì nghỉ. Toạ độ tính theo nền 320 x 180. Nền: art/src/make_mg_le_v23.py chuyen().
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class BeachVolley : FairGame
    {
        const int LUOI = 104; const float CHAY = 86, TX = 13, TY = 11, TAY = 17;     // chân lưới; mình chạy mấy điểm một giây; với tới bao xa; banh cao ngang tay
        const float X0 = 74, X1 = 246, Y0 = 118, Y1 = 158, KY0 = 80, KY1 = 100;      // nửa sân bên mình, bên tụi nhỏ
        public const int ROT = 3, NGHI = 30, CANH = 32;                              // rớt mấy trái là nghỉ; đủ mấy cái là nghỉ; đứng canh lúc banh còn cách mấy phần trăm giây thì đập được

        class Nguoi { public string hinh; public float x, y, nx, ny, nhay, buoc; public bool di; public int huong; } // nx, ny: chỗ đứng chờ
        readonly Nguoi me = new Nguoi { hinh = "shipper", x = 124, y = 146, nx = 124, ny = 146 }, tit = new Nguoi { hinh = "ped-tit", x = 214, y = 138, nx = 214, ny = 138 };
        readonly Nguoi[] be = { new Nguoi { hinh = "ped-be", x = 114, y = 98, nx = 114, ny = 98 }, new Nguoi { hinh = "ped-nhoc", x = 206, y = 98, nx = 206, ny = 98 } };

        int pha, qua, rot, ai, mang; Vector2 a, b; float u, lau, dinh, cho = 1.6f; bool tuiTit, dap, hut; // pha: 0 tụi nhỏ sắp phát, 1 banh bay qua bên mình, 2 banh bay qua bên kia, 3 banh rớt; ai: đứa nào đánh; tuiTit: trái này của Tít; dap: mình vừa nhảy đập; hut: bên kia đỡ hụt
        string noi; Nguoi noiAi; float noiT; bool dich; Vector2 den; readonly List<(float x, float y, float t)> cat = new List<(float, float, float)>(); // cát văng

        public BeachVolley(Action<int> done) : base(Lang.T("Bóng chuyền bãi biển"), "", done) { toiDa = 3; ai = Random.Range(0, 2); Noi(be[ai], Lang.T("Con phát trước nha chú!")); }
        void Noi(Nguoi n, string s) { noiAi = n; noi = s; noiT = 2.2f; }
        public static int Ve(int qua) => qua >= 18 ? 3 : qua >= 7 ? 2 : 1;

        // cho bài tự thử, máy tự chơi
        public int TestQua => qua; public int TestRot => rot; public bool TestTui => pha == 1 && !tuiTit && !over; public Vector2 TestRoi => b; public float TestCon => (1 - u) * lau; public Vector2 TestMe => new Vector2(me.x, me.y); public void TestDi(Vector2 p) { dich = true; den = p; }

        Vector2 Banh => Vector2.Lerp(a, b, u); float Cao => pha == 0 ? TAY + 5 : TAY + 4 * dinh * u * (1 - u);
        /// <summary>đánh trái banh từ tay người n tới chỗ d, bay trong s giây, vồng cao thêm h</summary>
        void Danh(Nguoi n, Vector2 d, float s, float h, int p) { a = new Vector2(n.x, n.y); b = d; u = 0; lau = s; dinh = h; pha = p; n.nhay = .3f; Sfx.Play("drum", dap && n == me ? .9f : .55f, dap && n == me ? 1.5f : 1.9f); }
        void Phat() // tụi nhỏ đánh qua: càng về sau banh đi càng lẹ, càng xa chỗ mình đứng, nhưng lúc nào cũng chạy tới kịp
        {
            float k = Mathf.Min(1, qua / 22f), s = Mathf.Lerp(2.1f, 1.12f, k), tam = CHAY * (s - .28f) * Mathf.Lerp(.55f, 1, k); tuiTit = qua > 1 && Random.value < .24f; dap = false; mang++;
            var d = new Vector2(Random.Range(206f, X1), Random.Range(Y0, Y1 - 6)); if (!tuiTit) { d = new Vector2(me.x, me.y); for (int i = 0; i < 40; i++) { var q = new Vector2(Random.Range(X0, 208f), Random.Range(Y0, Y1)); float r = (q - new Vector2(me.x, me.y)).magnitude; if (r > tam) continue; d = q; if (r > tam * .45f) break; } }
            else Noi(tit, Lang.T("Để em!"));
            Danh(be[ai], d, s, Random.Range(34f, 48f), 1);
        }
        void QuaKia(Nguoi n) // bên mình đánh qua lưới
        {
            qua++; if (qua % 10 == 0 && qua < NGHI) Noi(qua == 10 ? tit : be[1], qua == 10 ? Lang.T("Mười trái rồi đó anh!") : Lang.T("Hai mươi trái rồi! Tụi con chưa bao giờ được nhiều vậy.")); bool m = n == me && dap; hut = m && Random.value < .5f;
            var d = new Vector2(Random.Range(X0 + 14, X1 - 14), m ? Random.Range(KY0, KY1 - 8) : Random.Range(KY0 + 6, KY1)); ai = Mathf.Abs(d.x - be[0].x) < Mathf.Abs(d.x - be[1].x) ? 0 : 1; Danh(n, d, m ? .75f : 1.35f, m ? 16 : 42, 2); Pop(n);
        }
        void Pop(Nguoi n) { for (int i = 0; i < 4; i++) cat.Add((n.x + Random.Range(-7f, 7f), n.y + Random.Range(-2f, 2f), .35f)); }

        static void Chay(Nguoi n, Vector2 d, float v, float dt)
        {
            var q = d - new Vector2(n.x, n.y); float r = q.magnitude; n.di = r > 1.5f; if (!n.di) return; q /= r; float b = Mathf.Min(r, v * dt); n.x += q.x * b; n.y += q.y * b; n.huong = Mathf.Abs(q.x) > .5f ? (q.x > 0 ? TopView.RIGHT : TopView.LEFT) : q.y < 0 ? TopView.UP : TopView.DOWN; n.buoc += dt * 9;
        }

        protected override void Step(float dt)
        {
            noiT -= dt; for (int i = cat.Count - 1; i >= 0; i--) { var q = cat[i]; q.t -= dt; cat[i] = q; if (q.t <= 0) cat.RemoveAt(i); }
            foreach (var n in new[] { me, tit, be[0], be[1] }) if (n.nhay > 0) n.nhay -= dt;
            // mình chạy: phím, cần gạt, hay giữ chuột chỉ chỗ
            float vx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), vy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0); var m = Inp.Mouse2; bool chuot = !Pad.On && Inp.MouseHeld && m.y > 44;
            var toi = new Vector2(me.x, me.y); if (vx != 0 || vy != 0) toi += new Vector2(vx, vy).normalized * 40; else if (chuot) toi = new Vector2(m.x / 2f, m.y / 2f + 8); else if (dich) toi = den;
            Chay(me, new Vector2(Mathf.Clamp(toi.x, X0 - 4, X1 + 4), Mathf.Clamp(toi.y, Y0 - 6, Y1 + 4)), CHAY * (me.nhay > 0 ? .35f : 1), dt); if (!me.di) me.huong = TopView.UP;
            if ((space || enter) && me.nhay <= 0) { me.nhay = .34f; if (pha == 1 && !tuiTit && (1 - u) * lau <= CANH / 100f) dap = true; else Sfx.Play("click", .3f, .8f); } space = enter = false;
            // ba đứa kia tự chạy tới chỗ banh rơi, không có banh thì về chỗ
            float con = Mathf.Max(.05f, (1 - u) * lau); void Toi(Nguoi n, Vector2 d) => Chay(n, d, Mathf.Clamp((d - new Vector2(n.x, n.y)).magnitude / con, 40, 170), dt);
            if (pha == 1 && tuiTit) Toi(tit, b); else Chay(tit, new Vector2(tit.nx, tit.ny), 60, dt); if (!tit.di) tit.huong = TopView.UP;
            for (int i = 0; i < 2; i++) { if (pha == 2 && i == ai && !hut) Toi(be[i], b); else if (pha == 2 && i == ai) Chay(be[i], b, 26, dt); else if (pha != 0 || i != ai) Chay(be[i], new Vector2(be[i].nx, be[i].ny), 50, dt); else be[i].di = false; if (!be[i].di) be[i].huong = TopView.DOWN; }

            if (pha == 0) { a = b = new Vector2(be[ai].x, be[ai].y); u = 0; if ((cho -= dt) <= 0) Phat(); return; }
            if (pha == 3) { if ((cho -= dt) > 0) return; if (rot >= ROT) { End(Ve(qua)); return; } pha = 0; cho = .9f; return; }
            u += dt / lau; if (u < 1) return; u = 1;
            if (pha == 1)
            {
                if (tuiTit) { QuaKia(tit); return; }
                if (Mathf.Abs(me.x - b.x) <= TX && Mathf.Abs(me.y - b.y) <= TY) { QuaKia(me); return; }
                rot++; Rot(); Noi(rot >= ROT ? tit : rot == 1 ? be[1] : tit, rot >= ROT ? Lang.T("Thôi nghỉ uống nước đi anh, mệt quá.") : rot == 1 ? Lang.T("Hụt rồi chú ơi!") : Lang.T("Không sao, trái sau anh đứng lui lại chút."));
                return;
            }
            if (qua >= NGHI) { pha = 3; cho = 1.7f; rot = ROT; Noi(be[ai], Lang.T("Con mỏi tay quá rồi, nghỉ đi chú!")); return; }
            if (hut) { hut = false; qua++; Rot(); Sfx.Play("coin"); Noi(be[ai], ai == 0 ? Lang.T("Mạnh quá, con đỡ không nổi!") : Lang.T("Trời ơi, chú đập ghê vậy!")); return; }
            Phat();
        }
        void Rot() { pha = 3; cho = 1.7f; Sfx.Play("pick", .7f, .6f); for (int i = 0; i < 7; i++) cat.Add((b.x + Random.Range(-6f, 6f), b.y + Random.Range(-2f, 2f), .5f)); }

        protected override void Paint(Ui u, Canvas32 c) { }
        static readonly Dictionary<string, Img[]> nen = new Dictionary<string, Img[]>();
        static Img Nen(bool ngay, int f) // ghép tám khung sóng vào nền
        {
            string k = ngay ? "" : "-dem"; if (nen.TryGetValue(k, out var r) && r[0] != null) return r[f]; var g = Mg.Hinh("bv-nen" + k); var s = Mg.Hinh("bv-bien" + k); int cao = s.h / 8; r = new Img[8];
            for (int i = 0; i < 8; i++) { r[i] = new Img(g.w, g.h); Array.Copy(g.px, r[i].px, g.px.Length); Array.Copy(s.px, i * cao * s.w, r[i].px, 0, cao * s.w); }
            nen[k] = r; return r[f];
        }
        static void Ve(Canvas32 c, Nguoi n) { int nhay = n.nhay > 0 ? Mathf.RoundToInt(Mathf.Sin(Mathf.Clamp01(n.nhay / .34f) * Mathf.PI) * (n.hinh == "shipper" ? 9 : 6)) * 2 : 0, x = Mathf.RoundToInt(n.x) * 2, y = Mathf.RoundToInt(n.y) * 2; TopView.Shadow(c, x, y, 11); TopView.Blit(c, TopView.Frame(n.hinh, n.huong, n.di ? (int)n.buoc % 4 : 1), x, y - nhay, 2, n.huong == TopView.LEFT); }
        static void Vong(Canvas32 c, float x, float y, float r, Color32 m, int bo) // vòng tròn chấm trên cát, dẹt theo góc nhìn
        {
            for (int i = 0; i < 28; i++) { if (i % bo == bo - 1) continue; float g = i * Mathf.PI * 2 / 28; c.Fill(Mathf.RoundToInt(x + Mathf.Cos(g) * r) * 2, Mathf.RoundToInt(y + Mathf.Sin(g) * r * .62f) * 2, 2, 2, m); }
        }

        protected override bool VeMoi(Ui g, float dt)
        {
            var c = g.c; c.Nen2(Nen(Mg.BanNgay, (int)(veT * 5) % 8), 0, 0, Mg.Toi);
            TopView.Sit(c, "ped-thao", TopView.RIGHT, 56, 262); TopView.Sit(c, "ped-ongtam", TopView.LEFT, 584, 250); // khán giả
            var p = Banh; float h = Cao, y0 = p.y; if (pha == 3) { float r = 1 - Mathf.Clamp01(cho / 1.7f); h = rot >= ROT && qua >= NGHI ? TAY : Mathf.Max(0, TAY * (1 - r * 7)) + (r > .15f && r < .4f ? Mathf.Sin((r - .15f) / .25f * Mathf.PI) * 7 : 0); p.x += Mathf.Min(r, .5f) * (b.x > a.x ? 16 : -16); }
            void Bong() => TopView.Shadow(c, Mathf.RoundToInt(p.x) * 2, Mathf.RoundToInt(y0) * 2, h > 30 ? 5 : 7); void Banh2() => TopView.Blit(c, Mg.Hinh("bv-banh"), Mathf.RoundToInt(p.x) * 2, Mathf.RoundToInt(y0 - h) * 2 + 8, 2, (int)(veT * 6) % 2 == 0);
            bool xa = y0 < LUOI; if (xa) Bong(); foreach (var n in be[0].y < be[1].y ? new[] { be[0], be[1] } : new[] { be[1], be[0] }) Ve(c, n); if (xa) Banh2();
            TopView.Blit(c, Mg.Hinh("bv-luoi"), 320, LUOI * 2 + 4, 2);
            if (pha == 1) { float con = (1 - u) * lau; bool gan = con * 100 <= CANH; Vong(c, b.x, b.y, 8 + 14 * (1 - u), tuiTit ? new Color32(120, 116, 128, 255) : gan ? Pal.Red : new Color32(24, 104, 112, 255), 4); if (!tuiTit) Vong(c, b.x, b.y, 7, Pal.White, 7); }
            foreach (var q in cat) c.Fill(Mathf.RoundToInt(q.x) * 2, Mathf.RoundToInt(q.y - Mathf.Sin(Mathf.Clamp01(q.t / .5f) * Mathf.PI) * 6) * 2, 2, 2, new Color32(196, 150, 92, 255));
            if (!xa) Bong(); foreach (var n in me.y < tit.y ? new[] { me, tit } : new[] { tit, me }) Ve(c, n); if (!xa) Banh2();
            if (noiT > 0 && noi != null && !over) Mg.Loi(g, noi, Mathf.RoundToInt(noiAi.x) * 2, Mathf.RoundToInt(noiAi.y) * 2 - 56, 190);
            Mg.Bang(g, title, over ? null : string.Format(Lang.T("Qua lưới {0} · rớt {1}/{2}"), qua, Mathf.Min(rot, ROT), ROT));
            if (!over) g.HintBar(Lang.T("Mũi tên, giữ chuột: chạy tới vòng tròn · Space: nhảy đập"), Ui.SH - 24);
            if (over && KetThuc(g)) Xong();
            return true;
        }
    }
}
