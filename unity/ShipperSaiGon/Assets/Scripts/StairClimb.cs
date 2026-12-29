// Minigame "Leo 25 tầng" (stair_climb, sự kiện chung_cu_thang_may_hong). Nhìn ngang cầu thang bộ.
// ← / → luân phiên = chân trái / chân phải bước lên một bậc. Bấm trùng chân = hụt chân.
// Mỗi bước tăng "Nhịp tim"; đứng nghỉ thì tim hạ nhanh. Tim chạm 100 -> thở không ra hơi, bắt buộc ngồi nghỉ.
// Có chiếu nghỉ bị chắn (túi rác, xe đạp trẻ con...): bấm SPACE để bước qua, bấm chân là vấp.
// Thắng: lên tới tầng 25 trong 50 giây. Thua: hết giờ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class StairClimb : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        const int SLAB = 26, PER = 5, FLOORS = 25, STEPS = (FLOORS - 1) * PER - 1, SW_ = 34, SH_ = 17, LAND = 54;
        static float LIMIT => RealTime.On ? 65 : 50; // bản giờ thật nới ra cho leo thong thả (bấm 2,3 cái một giây vẫn kịp)
        static string[] Junk => _Junk.V;
        static readonly Tr<string[]> _Junk = new Tr<string[]>(() => new string[] { Lang.T("túi rác"), Lang.T("xe đạp con nít"), Lang.T("chậu cây"), Lang.T("đôi dép to đùng"), Lang.T("thùng các-tông") });
        static readonly string[] JunkImg = { "bag", "bicycle", "plant", "sandals", "box" };
        readonly Action<bool> onEnd;
        readonly Dictionary<int, int> blocks = new Dictionary<int, int>(); // tầng -> loại vật chắn
        readonly HashSet<int> windows = new HashSet<int>();
        int step, lastFoot = -1, leg; // leg: chân đang ở bậc trên, 0 chân gần (phải), 1 chân xa (trái)
        float t, heart, restT, stumbleT, idleT, shownX, shownY, phoneT;
        string phone;
        bool finished, won;
        string msg = Lang.T("← → luân phiên để bước · đứng yên cho tim hạ · gặp vật chắn bấm SPACE bước qua");

        public StairClimb(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            var R = new System.Random();
            for (int f = 3; f < FLOORS; f++)
            {
                double r = R.NextDouble();
                if (r < .28) blocks[f] = R.Next(Junk.Length);
                else if (r < .45) windows.Add(f);
            }
            shownX = X(0); shownY = Y(0);
        }

        // toạ độ thế giới của bậc i (mép trái mặt bậc); bậc cuối mỗi tầng là chiếu nghỉ dài hơn
        static float X(int i) => i * SW_ + (i / PER) * LAND;
        static float Y(int i) => -i * SH_;
        static int FloorOf(int i) => (i + 1) / PER + 1;          // bậc 0 = tầng 1, chiếu nghỉ bậc 4 = tầng 2...
        static bool IsLanding(int i) => i % PER == PER - 1;
        // bậc kế tiếp là chiếu nghỉ có đồ chắn -> phải bước qua bằng SPACE
        bool Blocked => IsLanding(step + 1) && blocks.ContainsKey(FloorOf(step + 1));

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (n == -2) Jump();
        }

        void Jump()
        {
            if (restT > 0 || stumbleT > 0) return;
            if (Blocked)
            {
                qua[FloorOf(step + 1)] = blocks[FloorOf(step + 1)]; nhay = .3f; // chỉ để vẽ
                blocks.Remove(FloorOf(step + 1));
                Advance();
                heart += 6;
                msg = Lang.T("Nhấc chân bước qua. Ai để đồ ngay cầu thang vậy trời...");
            }
        }

        void Foot(int f)
        {
            if (restT > 0 || stumbleT > 0) return;
            if (Blocked)
            {
                stumbleT = 1f; heart += 14;
                msg = Lang.T("Vấp phải ") + Junk[blocks[FloorOf(step + 1)]] + Lang.T("! (SPACE để bước qua)");
                return;
            }
            if (f == lastFoot) { stumbleT = .55f; heart += 5; msg = Lang.T("Hụt chân! Phải luân phiên trái - phải."); return; }
            lastFoot = f;
            Advance();
            leg = f == 1 ? 0 : 1;
            heart += 4.2f;
        }

        void Advance()
        {
            step++; leg ^= 1; idleT = 0;
            int fl = FloorOf(step);
            if (IsLanding(step))
            {
                if (fl == 8) Phone(Lang.T("e tới chưa e?"));
                else if (fl == 15) Phone(Lang.T("nhanh nha e, c sắp vào họp lại rồi"));
                else if (fl == 21) Phone(Lang.T("căn 2508 nha e, cửa màu nâu"));
            }
        }

        void Phone(string s) { phone = s; phoneT = 3f; }

        void Tick(float dt)
        {
            phoneT -= dt;
            if (finished) return;
            t += dt;
            stumbleT = Mathf.Max(0, stumbleT - dt);
            idleT += dt;

            if (restT > 0)
            {
                restT -= dt;
                heart = Mathf.Max(50, heart - 18 * dt);
                if (restT <= 0) msg = Lang.T("Đỡ hơn rồi. Leo tiếp!");
            }
            else
            {
                if (Inp.Down(K.Left)) Foot(0);
                else if (Inp.Down(K.Right)) Foot(1);
                bool win = IsLanding(step) && windows.Contains(FloorOf(step));
                float decay = idleT > .6f ? (win ? 32 : 20) : 8;
                heart = Mathf.Max(0, heart - decay * dt);
                if (win && idleT > .6f && heart > 20) msg = Lang.T("Cửa sổ chiếu nghỉ có gió mát... hít một hơi.");
                if (heart >= 100) { heart = 100; restT = 4f; msg = Lang.T("Thở không ra hơi, phải ngồi bệt xuống bậc thang..."); }
            }

            shownX = Mathf.Lerp(shownX, X(step), dt * 14);
            shownY = Mathf.Lerp(shownY, Y(step), dt * 14);

            if (step >= STEPS) { finished = true; won = true; msg = Lang.T("Tầng 25! Gõ cửa căn 2508, chị Mai mở cửa, tay cầm sẵn chai nước."); }
            else if (t >= LIMIT) { finished = true; won = false; msg = Lang.T("Tới tầng ") + FloorOf(step) + Lang.T(" thì bạn ngồi bệt xuống. Hết sức rồi."); }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("leo")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            // camera: người chơi ở khoảng (250, 250)
            float cx = shownX - 250, cy = shownY - 250;

            // tường cầu thang: ô tường sơn cũ của LimeZu (art/src/make_lz_stair_v18.py), phóng x2, trôi theo camera
            if (Art.Has("props/mini/stair-wall"))
            {
                var wt = Art.Img("props/mini/stair-wall");
                int ox = -(((int)cx % 32) + 32) % 32, oy = -(((int)cy % 32) + 32) % 32;
                for (int yy = 34 + oy - 32; yy < SH; yy += 32)
                    for (int xx = ox; xx < SW; xx += 32) TopView.Blit(c, wt, xx + 16, yy + 32, 2);
            }
            else c.Fill(0, 34, SW, SH - 34, Pal.ConcreteLight);
            // sơn chân tường xanh chạy theo cầu thang (kiểu chung cư cũ), mép trên có chỉ sáng
            var paint = new Color32(0x5e, 0x80, 0x6e, 255); var paintHi = new Color32(0x86, 0xa8, 0x8e, 255);
            for (int i = step - 14; i <= step + 18; i++)
            {
                if (i < 0) continue;
                int x = Mathf.RoundToInt(X(i) - cx), y = Mathf.RoundToInt(Y(i) - cy);
                int w = SW_ + (IsLanding(i) ? LAND : 0);
                c.Fill(x, y - 60, w, 60, paint);
                c.Fill(x, y - 62, w, 2, paintHi);
            }

            // bậc thang
            for (int i = step - 14; i <= step + 18; i++)
            {
                if (i < 0 || i > STEPS) continue;
                int x = Mathf.RoundToInt(X(i) - cx), y = Mathf.RoundToInt(Y(i) - cy);
                bool land = IsLanding(i);
                int w = SW_ + (land ? LAND : 0);
                if (x > SW || x + w < 0) continue;
                // bản bê tông dày 26 px, gầm cầu thang là bóng tối phủ lên tường
                if (i == 0 && x > 0) // sàn tầng 1 kéo sang trái tới mép màn hình
                {
                    c.Fill(0, y - 60, x, 60, paint); c.Fill(0, y - 62, x, 2, paintHi);
                    c.Fill(0, y + SLAB, x, Mathf.Max(0, SH - y - SLAB), Pal.A(Pal.Outline, 150));
                    c.Fill(0, y, x, SLAB, Pal.Concrete); c.Fill(0, y + SLAB - 3, x, 3, Pal.AsphaltLight); c.Fill(0, y, x, 3, Pal.Outline);
                }
                c.Fill(x, y + SLAB, w, Mathf.Max(0, SH - y - SLAB), Pal.A(Pal.Outline, 150));
                c.Fill(x, y, w, SLAB, Pal.Concrete);
                c.Fill(x, y + SLAB - 3, w, 3, Pal.AsphaltLight);
                c.Fill(x, y, w, 3, Pal.Outline);
                c.Fill(x, y + 3, w, 2, Pal.AsphaltLight);
                c.Fill(x, y, 2, SH_ + 2, Pal.Outline);
                if (land)
                {
                    int fl = FloorOf(i);
                    // biển số tầng + cửa
                    int dx = x + w - 46;
                    string dn = fl == FLOORS ? "props/mini/stair-door2" : "props/mini/stair-door";
                    if (Art.Has(dn)) TopView.Blit(c, Art.Img(dn), dx + 15, y, 2);
                    else
                    {
                        c.Fill(dx, y - 64, 30, 64, Pal.Outline);
                        c.Fill(dx + 2, y - 62, 26, 62, fl == FLOORS ? Wood : Pal.MetalLight);
                    }
                    c.TextOutlined(u.F12, "T." + fl, x + 16, y - 100, fl == FLOORS ? Pal.WallYLight : Pal.White);
                    if (windows.Contains(fl))
                    {
                        c.Fill(x + 6, y - 82, 26, 22, Pal.Outline); c.Fill(x + 8, y - 80, 22, 18, Pal.Glass);
                        c.Fill(x + 18, y - 80, 2, 18, Pal.Outline); c.Fill(x + 10, y - 78, 5, 2, Pal.White);
                    }
                    if (blocks.TryGetValue(fl, out int b)) Junkie(c, b, x + 8, y);
                }
            }
            // tay vịn
            for (int i = step - 14; i <= step + 18; i++)
            {
                if (i < 0 || i > STEPS) continue;
                int x = Mathf.RoundToInt(X(i) - cx), y = Mathf.RoundToInt(Y(i) - cy);
                // lan can sắt: tay vịn sơn nâu đỏ có mép sáng, chấn song sắt tối mỗi bậc
                var rail = new Color32(0x7a, 0x3b, 0x2e, 255); var railHi = new Color32(0xb0, 0x5e, 0x45, 255); var bar = new Color32(0x3a, 0x3a, 0x50, 255);
                if (IsLanding(i)) { c.Fill(x, y - 45, SW_ + LAND, 3, rail); c.Fill(x, y - 45, SW_ + LAND, 1, railHi); for (int k = 4; k < SW_ + LAND; k += 12) c.Fill(x + k, y - 42, 2, 42, bar); }
                else
                {
                    for (int k = 0; k < SW_; k += 2) { int ry = y - 45 - k * SH_ / SW_; c.Fill(x + k, ry, 2, 3, rail); c.Fill(x + k, ry, 2, 1, railHi); }
                    c.Fill(x + 4, y - 43 - 4 * SH_ / SW_, 2, 43 + 4 * SH_ / SW_, bar);
                    c.Fill(x + 21, y - 43 - 21 * SH_ / SW_, 2, 43 + 21 * SH_ / SW_, bar);
                }
            }

            // người chơi đứng giữa mặt bậc
            int px = Mathf.RoundToInt(shownX - cx) + 16, py = Mathf.RoundToInt(shownY - cy);
            Figure(c, px + (stumbleT > 0 ? ((int)(t * 30) % 2) * 2 - 1 : 0), py, won ? 3 : restT > 0 || finished ? 2 : -1);
            if (heart > 75 && restT <= 0 && ((int)(t * 6)) % 2 == 0) c.Fill(px + 30, py - 84, 2, 4, Pal.Glass); // mồ hôi
            if (restT > 0) c.TextOutlined(u.F10, Lang.T("hộc... hộc..."), px, py - 114, Pal.White);
            if (Blocked && ((int)(t * 4)) % 2 == 0) c.TextOutlined(u.F12, "SPACE", px + 40, py - 114, Pal.WallYLight);

            // tin nhắn khách
            if (phoneT > 0)
            {
                u.Nine("panel", SW - 250, 44, 240, 34);
                c.Text(u.F10, Lang.T("Chị Mai:"), SW - 240, 48, Pal.TealDark);
                c.Text(u.F10, u.Fit(u.F10, phone, 220), SW - 240, 61, Pal.Outline);
            }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 200));
            c.Text(u.F12, Lang.T("Leo 25 tầng"), 8, 4, Pal.White);
            c.Text(u.F12, Lang.T("Tầng ") + FloorOf(step) + "/" + FLOORS, 130, 4, Pal.WallYLight);
            Meter(u, 260, 6, Lang.T("Nhịp tim"), heart, heart > 75 ? Pal.RedLight : Pal.OrangeLight);
            c.Text(u.F10, Mathf.Max(0, Mathf.CeilToInt(LIMIT - t)) + "s", SW - 10, 8, Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        static readonly Color32 Wood = new Color32(0xa5, 0x6b, 0x4b, 255);

        // vật chắn trên chiếu nghỉ, đáy tại y
        static void Junkie(Canvas32 c, int kind, int x, int y)
        {
            var im = Art.Img("props/mini/" + JunkImg[kind]);
            c.Blit(im, x, y - im.h);
        }

        // shipper nhìn nghiêng, quay phải. (x, y) là giữa chân, phóng 2 lần.
        // anim/stair-steps: 0 chân gần ở trên, 1 hai chân lướt qua nhau, 2 chân xa ở trên, 3 lướt qua nhau. anim/stair-climber: 2 chống gối thở, 3 ăn mừng.
        void Figure(Canvas32 c, int x, int y, int pose)
        {
            string p = "anim/stair-climber/f" + pose;
            if (pose < 0)
            {
                bool pass = step > 0 && idleT < .07f; // vừa nhấc chân: hai chân lướt qua nhau rồi mới đặt lên bậc
                p = "anim/stair-steps/f" + (leg == 0 ? (pass ? 3 : 0) : pass ? 1 : 2);
                if (!Art.Has(p)) p = "anim/stair-climber/f" + leg;
            }
            TopView.Blit(c, Art.Img(p), x, y, 2);
        }

        void Meter(Ui u, int x, int y, string label, float v, Color32 col)
        {
            var c = u.c;
            c.Text(u.F10, label, x, y - 2, Pal.White);
            c.Fill(x + 56, y + 3, 82, 8, Pal.Outline);
            c.Fill(x + 57, y + 4, Mathf.RoundToInt(80 * Mathf.Clamp01(v / 100f)), 6, col);
        }
    }
}
