// Leo 25 tầng, hình mới: cầu thang bộ chung cư nhìn 3/4 như trong nhà. Mỗi tầng một hành lang có cửa căn hộ, thang máy hư, đồ để trước cửa; vế thang so le trái phải.
// Luật chơi ở StairClimb.cs. Nền: make_mg_v22.py leo(), số đo dưới đây phải khớp với hàm đó.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class StairClimb
    {
        const int TH = 84, TREN = 60, GX = 160, DX = 27, MY = 236; // một tầng, phần sân thượng trên cùng, giữa buồng thang, vế thang lệch, chân mình trên màn hình
        Vector2 cho; bool coCho; float nhay, xongT;
        readonly Dictionary<int, int> qua = new Dictionary<int, int>(); // tầng đã bước qua đồ chắn: món đồ vẫn nằm đó

        static float Tuong(int f) => TREN + (FLOORS - f) * TH + 40;                 // chân tường tầng f, tính theo điểm của hình nền
        static float VeX(int f) => GX + (f % 2 == 1 ? DX : -DX);                      // vế thang đi từ tầng f lên f + 1
        static float TrongX(int f) => GX - (f % 2 == 1 ? DX : -DX) * 1f;              // mảng tường trống bên kia vế thang
        static Vector2 ChoDung(int i)
        {
            int f = i / PER + 1, k = i % PER;
            if (k < PER - 1) return new Vector2(VeX(f), Tuong(f) - 5 - k * 11);
            return f + 1 == FLOORS ? new Vector2(GX - 13, Tuong(FLOORS) + 27) : new Vector2(GX, Tuong(f + 1) + 25);
        }

        // hàng xóm gặp dọc đường: tầng, hình, chỗ đứng, quay mặt, ngồi, câu nói
        static (int f, string hinh, float x, float y, int huong, bool ngoi, string noi)[] Gap => _Gap.V;
        static readonly Tr<(int f, string hinh, float x, float y, int huong, bool ngoi, string noi)[]> _Gap = new Tr<(int f, string hinh, float x, float y, int huong, bool ngoi, string noi)[]>(() => new (int f, string hinh, float x, float y, int huong, bool ngoi, string noi)[]
        {
            (1, "ped-uncle", 250, 30, TopView.LEFT, false, null),
            (3, "ped-nhoc", 246, 30, TopView.LEFT, false, Lang.T("Thang máy hư rồi chú ơi!")),
            (7, "ped-thao", 60, 32, TopView.RIGHT, false, null),
            (10, "ped-coba", 248, 30, TopView.LEFT, false, Lang.T("Mới tầng mười à. Ráng lên con!")),
            (13, "ped-man", 58, 32, TopView.RIGHT, false, null),
            (16, "ped-bena", 250, 32, TopView.LEFT, false, null),
            (19, "ped-sau", 262, 26, TopView.DOWN, true, Lang.T("Bác cũng đang nghỉ nè con, leo từ từ thôi.")),
            (22, "ped-my", 60, 32, TopView.RIGHT, false, null),
        });

        void VeMoi(Ui u, float dt)
        {
            var c = u.c; var dich = ChoDung(step); if (!coCho) { cho = dich; coCho = true; }
            cho = Vector2.Lerp(cho, dich, Mathf.Clamp01(dt * 13)); if ((dich - cho).sqrMagnitude < .3f) cho = dich;
            nhay = Mathf.Max(0, nhay - dt); if (finished) xongT += dt;
            var nen = Mg.Hinh("leo"); int oy = Mathf.Min(Mathf.RoundToInt(cho.y * 2) - MY, nen.h * 2 - Ui.SH); c.Nen2(nen, 0, oy, Mg.Toi);
            int SY(float y) => Mathf.RoundToInt(y * 2) - oy;
            var troi = Mg.Troi(); bool nang = Mg.BanNgay; var ls = new List<(float y, Action ve)>();
            for (int f = 1; f <= FLOORS; f++)
            {
                float w = Tuong(f); int sy = SY(w); if (sy < -100 || sy > Ui.SH + 90) continue;
                c.Text(u.F12, f.ToString(), 198, sy - 50, Pal.Outline, 1); // bảng số tầng
                if (windows.Contains(f))
                {
                    float x = TrongX(f) * 2;
                    if (nang) for (int j = 0; j < 9; j++) c.Fill(Mathf.RoundToInt(x) - 30 - j * 2, sy + 2 + j * 2, 60, 2, new Color32(255, 244, 196, 70)); // nắng rọi xuống sàn
                    Mg.DanKinh(c, "cua-so", x, sy - 4, troi);
                }
                bool chan = blocks.TryGetValue(f, out int b);
                if (chan || qua.TryGetValue(f, out b)) { int k = b; float x = VeX(f - 1); ls.Add((w + 20, () => { TopView.Shadow(c, Mathf.RoundToInt(x * 2), SY(w + 20) - 2, 22); Mg.Dan(c, JunkImg[k], x * 2, SY(w + 20)); })); }
                if (f == FLOORS)
                {
                    int mo = Mathf.Clamp((int)(xongT * 12), 0, 7); TopView.Blit(c, Mg.Khung("props/le/cua", 22, won ? mo : 0), (GX + 14) * 2, sy + 2, 2);
                    if (won && mo > 4) ls.Add((w + 10, () => { TopView.Person(c, "ped-chimai", TopView.LEFT, 1, (GX + 14) * 2, SY(w + 11)); Mg.Dan(c, "chai-nuoc", (GX + 14) * 2 - 13, SY(w + 11) - 10); }));
                }
                foreach (var q in Gap)
                {
                    if (q.f != f) continue; var o = q;
                    ls.Add((w + o.y, () => { int x = Mathf.RoundToInt(o.x * 2), y = SY(w + o.y); if (o.ngoi) { TopView.Blit(c, Art.Img("props/ghe-dau"), x, y + 6, 2); TopView.Sit(c, o.hinh, o.huong, x, y); } else TopView.Person(c, o.hinh, o.huong, 1, x, y); }));
                }
            }
            ls.Add((cho.y, () => Minh(c, SY(cho.y), dich))); ls.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var o in ls) o.ve();
            int mx = Mathf.RoundToInt(cho.x * 2), my = SY(cho.y);
            if (heart > 75 && restT <= 0 && !finished && (int)(t * 6) % 2 == 0) { c.Fill(mx + 16, my - 44, 2, 4, Pal.Glass); c.Fill(mx - 20, my - 36, 2, 4, Pal.Glass); }
            if (restT > 0) c.TextOutlined(u.F10, Lang.T("hộc... hộc..."), mx, my - 72, Pal.White);
            bool gio = IsLanding(step) && windows.Contains(FloorOf(step)) && idleT > .6f && !finished;
            if (gio) for (int k = 0; k < 4; k++) { float q = (t * .9f + k * .27f) % 1; int x = Mathf.RoundToInt(TrongX(FloorOf(step)) * 2 + (mx - TrongX(FloorOf(step)) * 2) * q), y = my - 70 + k * 14; c.Fill(x, y, 14, 2, Pal.A(Pal.White, (byte)(170 * Mathf.Sin(q * Mathf.PI)))); }
            if (Blocked && !finished) Mg.Nhac(u, "SPACE", Mathf.RoundToInt(VeX(FloorOf(step + 1) - 1) * 2), SY(Tuong(FloorOf(step + 1)) + 20) - 74, t);
            foreach (var q in Gap)
            {
                if (q.noi == null || q.f > FloorOf(step) + 1 || q.f < FloorOf(step)) continue;
                int y = SY(Tuong(q.f) + q.y); if (y > 110 && y < 330) NhaScene.Bub(u, c, q.noi, Mathf.RoundToInt(q.x * 2), y - 54, 340);
            }
            if (phoneT > 0)
            {
                int w = Mathf.Max(u.F10.Width(phone), u.F10.Width(Lang.T("Chị Mai:"))) + 20, x = Ui.SW - 14 - w; // tin nhắn của khách
                c.Fill(x + 1, 48, w - 2, 34, Pal.Outline); c.Fill(x, 49, w, 32, Pal.Outline); c.Fill(x + 1, 49, w - 2, 32, Pal.White);
                c.Text(u.F10, Lang.T("Chị Mai:"), x + 10, 50, Pal.TealDark); c.Text(u.F10, phone, x + 10, 64, Pal.Outline);
            }
            Mg.Bang(u, Lang.T("Leo 25 tầng"), Mg.Giay(LIMIT - t), t > LIMIT - 10);
            int k2 = Mg.Thanh(u, 20, 24, Lang.T("Tầng ") + FloorOf(step) + "/" + FLOORS, 150, FloorOf(step) / (float)FLOORS, Pal.TealLight);
            Mg.Thanh(u, k2 + 40, 24, Lang.T("Nhịp tim"), 150, heart / 100f, heart > 75 ? Pal.RedLight : Pal.OrangeLight);
            u.HintBar(msg, Ui.SH - 30);
            if (finished && Mg.TiepTuc(u, Ui.SH - 58)) onEnd(won);
        }

        void Minh(Canvas32 c, int y, Vector2 dich)
        {
            int x = Mathf.RoundToInt(cho.x * 2) + (stumbleT > 0 ? (int)(t * 30) % 2 * 4 - 2 : 0); var d = dich - cho;
            if (nhay > 0) y -= Mathf.RoundToInt(Mathf.Sin((1 - nhay / .3f) * Mathf.PI) * 9) * 2;
            if (restT > 0 || finished && !won) { TopView.Sit(c, "shipper", TopView.DOWN, x, y); return; }
            if (finished) { TopView.Person(c, "shipper", d.sqrMagnitude > 9 ? TopView.UP : TopView.RIGHT, d.sqrMagnitude > 9 ? leg * 2 : 1, x, y); return; }
            bool di = d.sqrMagnitude > 9, buoc = idleT < .3f && step > 0;
            TopView.Person(c, "shipper", di && Mathf.Abs(d.x) > Mathf.Abs(d.y) * .9f ? TopView.Dir(d.x, 0) : TopView.UP, di || buoc ? leg * 2 : 1, x, y);
        }
    }
}
