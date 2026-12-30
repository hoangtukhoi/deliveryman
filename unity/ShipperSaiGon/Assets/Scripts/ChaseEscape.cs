// Minigame "Cắt đuôi trong hẻm" (chase_escape, sự kiện anh_tuan_chan_duong).
// Nhìn từ trên xuống, nhà và gạch lấy từ bản đồ thành phố (TopView). Hẻm cuộn dọc, xe bạn chạy lên. ←/→ đổi làn (3 làn), giữ SPACE rồ ga (thanh ga tự hồi).
// Anh Tuấn chạy SH phía sau: thanh "Khoảng cách" tụt dần nếu chạy thường, tụt mạnh khi tông vật cản.
// Thỉnh thoảng có hẻm rẽ bên trái/phải: ôm sát làn ngoài cùng phía đó khi tới ngang -> rẽ, cắt đuôi thêm.
// Thắng: qua 3 con hẻm hoặc bỏ xa hẳn. Thua: khoảng cách về 0.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class ChaseEscape : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        // 0 xe bánh mì, 1 xe mía, 2 ghế nhựa, 3 vũng nước, 4 chó chạy ngang, 5 xe ngược chiều, 6 đồng bọn
        class Ob { public int kind; public float x, y, vx, vy, anim, va = -1; public bool hit; public int so = -1; }

        const int CX = 320, LW = 56, RL = CX - 92, RR = CX + 92, PY = 214, SEG = 256, NEED = 3;
        const float SPD = 165, BOOST = 240, STUMBLE = 70, CHASE = 180;
        readonly Action<bool> onEnd;
        readonly List<Ob> obs = new List<Ob>();
        int lane = 1, turns, openSide;
        float px = CX, t, gap = 50, gas = 100, stumble, slow, spawnT = 1.4f, openT = 5.5f, scroll, flash, turnT, tuanX = CX, spd = SPD;
        float openY;
        bool openActive, boosting, finished, won;
        string msg = Lang.T("←/→ đổi làn · giữ SPACE rồ ga · thấy hẻm có mũi tên thì ôm sát làn đó để quẹo!");

        // mỗi bên vài đoạn dãy nhà cao SEG, nướng sẵn rồi nối tiếp nhau khi cuộn
        const int VAR = 4, FOOT = SEG - 6; // FOOT: chân nhà trong đoạn
        static readonly string[] Houses = { "tube-house-a", "tube-house-b-tile", "shop-eatery", "tube-house-b", "shop-grocery", "tube-house-a-tile", "shop-flower", "shop-milktea-tile", "shop-pharmacy", "shop-glass", "lz-house-1", "lz-store-5", "lz-house-2" };
        Img[] left, right;
        Img road, side, tuan;
        int openK; // đoạn nhà có hẻm rẽ ở chân

        readonly string who; // tên người đuổi

        public ChaseEscape(Action<bool> onEnd, string who = null) { this.onEnd = onEnd; this.who = who ?? Lang.T("Anh Tuấn"); }

        public void Key(int n)
        {
            if (finished && (n == -1 || n == 0)) onEnd(won);
        }

        float LaneX(int l) => CX + (l - 1) * LW;

        void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            if (finished) return;
            t += dt;

            // đang rẽ vào hẻm: xe lượn sang bên, màn tối dần rồi sang hẻm mới
            if (turnT > 0)
            {
                turnT -= dt;
                px += openSide * 260 * dt;
                scroll += SPD * .5f * dt;
                if (turnT <= 0)
                {
                    obs.Clear(); lane = 1; px = CX; tuanX = CX;
                    if (turns >= NEED) { finished = true; won = true; msg = Lang.T("Qua con hẻm thứ ba, không còn nghe tiếng pô SH nữa. Thoát rồi!"); }
                }
                return;
            }

            if (Inp.Down(K.Left)) lane = Mathf.Max(0, lane - 1);
            if (Inp.Down(K.Right)) lane = Mathf.Min(2, lane + 1);
            px = Mathf.MoveTowards(px, LaneX(lane), 280 * dt);

            stumble -= dt; slow -= dt;
            boosting = Inp.Held(K.Brake) && gas > 0 && stumble <= 0;
            if (boosting) gas = Mathf.Max(0, gas - 34 * dt); else gas = Mathf.Min(100, gas + 13 * dt);
            spd = stumble > 0 ? STUMBLE : boosting ? BOOST : SPD;
            if (slow > 0) spd *= .6f;
            gap += (spd - CHASE) / 10f * dt;     // chạy thường -1.5/s, rồ ga +6/s, loạng choạng -11/s
            scroll += spd * dt;
            tuanX = Mathf.Lerp(tuanX, px, dt * 1.5f);

            spawnT -= dt;
            if (spawnT <= 0) { Spawn(); spawnT = UnityEngine.Random.Range(.75f, 1.25f) * (turns >= 2 ? .8f : 1f); }

            // hẻm rẽ
            openT -= dt;
            if (!openActive && openT <= 0)
            {
                openActive = true;
                // hẻm nằm đúng khoảng hở giữa hai dãy nhà, đoạn gần nhất còn ngoài màn hình
                openK = Mathf.FloorToInt(scroll / SEG) + 2;
                if (OpenY() > -70) openK++;
                openY = OpenY();
                openSide = UnityEngine.Random.value < .5f ? -1 : 1;
                msg = openSide < 0 ? Lang.T("Có hẻm bên TRÁI phía trước! Ôm sát làn trái.") : Lang.T("Có hẻm bên PHẢI phía trước! Ôm sát làn phải.");
            }
            if (openActive)
            {
                float prev = openY;
                openY = OpenY();
                if (prev < PY && openY >= PY)
                {
                    bool inLane = (openSide < 0 && lane == 0) || (openSide > 0 && lane == 2);
                    if (inLane && stumble <= 0)
                    {
                        turns++; gap = Mathf.Min(100, gap + 22); turnT = .6f; flash = .6f; openActive = false;
                        openT = UnityEngine.Random.Range(5f, 7f);
                        msg = turns >= NEED ? Lang.T("Quẹo!") : Lang.T("Quẹo hẻm! (") + turns + "/" + NEED + Lang.T(") Anh ta chạy lố, phải quay xe lại.");
                        return;
                    }
                    msg = Lang.T("Lỡ mất con hẻm rồi! Chờ hẻm sau.");
                }
                if (openY > Ui.SH + 70) { openActive = false; openT = UnityEngine.Random.Range(3.5f, 5f); }
            }

            // vật cản
            for (int i = obs.Count - 1; i >= 0; i--)
            {
                var o = obs[i];
                o.anim += dt;
                o.y += (spd + o.vy) * dt;
                o.x += o.vx * dt;
                if (o.kind == 6) o.x = Mathf.MoveTowards(o.x, px, 45 * dt); // đồng bọn lấn sang chặn
                if (o.y > Ui.SH + 80 || o.x < -60 || o.x > Ui.SW + 60) { obs.RemoveAt(i); continue; }
                Size(o.kind, out int hw, out int hh);
                if (!o.hit && Mathf.Abs(o.x - px) < hw + 9 && Mathf.Abs(o.y - PY) < hh + 28) Hit(o);
            }

            if (gap <= 0) { gap = 0; finished = true; won = false; msg = who + Lang.T(" đuổi kịp, ép xe bạn vô lề..."); }
            else if (gap >= 100) { finished = true; won = true; msg = Lang.T("Ngoái lại chỉ còn con hẻm trống. Bạn bỏ xa anh ta rồi!"); }
        }

        float OpenY() => scroll - (openK - 1) * SEG - 26;

        void Hit(Ob o)
        {
            o.hit = true;
            Sfx.Play(o.kind == 3 ? "splash" : "crash", .7f);
            switch (o.kind)
            {
                case 3: slow = .6f; gap -= 3; msg = Lang.T("Ào! Cán vô vũng nước, xe chậm lại."); break;
                case 4: stumble = .5f; gap -= 9; msg = Lang.T("Con chó lao ra! Bạn thắng gấp."); break;
                case 2: stumble = .5f; gap -= 8; msg = Lang.T("Văng cả chồng ghế nhựa! \"Ê cái thằng kia!\""); break;
                case 5: stumble = .8f; gap -= 14; msg = Lang.T("Suýt đâm xe ngược chiều, bạn loạng choạng."); break;
                case 6: stumble = .8f; gap -= 16; msg = Lang.T("Đồng bọn của nó ép xe bạn!"); break;
                default: stumble = .7f; gap -= 12; msg = o.kind == 0 ? Lang.T("Rầm! Tông trúng xe bánh mì.") : Lang.T("Rầm! Tông trúng xe nước mía."); break;
            }
        }

        static void Size(int kind, out int hw, out int hh)
        {
            switch (kind)
            {
                case 0: case 1: hw = 17; hh = 26; break;
                case 2: hw = 14; hh = 10; break;
                case 3: hw = 18; hh = 8; break;
                case 4: hw = 18; hh = 9; break;
                default: hw = 13; hh = 30; break;
            }
        }

        void Spawn()
        {
            float r = UnityEngine.Random.value;
            int kind;
            if (turns >= 1 && r < .12f) kind = 6;
            else if (r < .3f) kind = UnityEngine.Random.value < .5f ? 0 : 1;
            else if (r < .48f) kind = 2;
            else if (r < .64f) kind = 3;
            else if (r < .78f) kind = 4;
            else kind = 5;
            int l = UnityEngine.Random.Range(0, 3);
            var o = new Ob { kind = kind, x = LaneX(l), y = -60 };
            if (kind == 4) { int s = UnityEngine.Random.value < .5f ? -1 : 1; o.x = s < 0 ? RL - 20 : RR + 20; o.vx = -s * 75; o.y = -30; }
            if (kind == 5) o.vy = 130;
            if (kind == 6) { o.vy = -70; o.y = -70; }
            obs.Add(o);
            // sau hẻm thứ nhất đôi khi hai vật cản cùng hàng, vẫn chừa một làn
            if (turns >= 1 && kind <= 3 && UnityEngine.Random.value < .3f)
            {
                int l2 = (l + UnityEngine.Random.Range(1, 3)) % 3;
                obs.Add(new Ob { kind = UnityEngine.Random.value < .5f ? 2 : 3, x = LaneX(l2), y = -60 });
            }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("hem-duong")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;

            if (road == null) Bake();
            // hai dãy nhà hai bên, cuộn theo quãng đường
            float off = scroll % SEG;
            int baseK = Mathf.FloorToInt(scroll / SEG);
            for (int s = -1; s <= SH / SEG + 1; s++)
            {
                int y0 = s * SEG + (int)off, k = baseK - s;
                c.Blit(left[Hash(k * 7 + 3) % VAR], 0, y0);
                c.Blit(right[Hash(k * 13 + 5) % VAR], RR, y0);
            }
            for (int y = (int)(scroll % 64) - 64; y < SH; y += 64) c.Blit(road, RL, y);

            if (openActive) Opening(u, (int)openY, openSide);

            foreach (var o in obs) DrawOb(c, o);

            // anh Tuấn phía sau
            int ty = PY + 30 + Mathf.RoundToInt(gap * 2.2f);
            if (ty < SH + 30)
            {
                Blit2(c, tuan, (int)tuanX, ty, 0);
                if (gap < 30 && !finished) c.TextOutlined(u.F10, ((int)(t * 1.5f)) % 2 == 0 ? Lang.T("Đứng lại!") : Lang.T("Mày chạy đâu!"), (int)tuanX + 22, ty - 8, Pal.RedLight, 0);
            }
            else c.TextOutlined(u.F10, Lang.T("↓ SH còn cách ") + Mathf.RoundToInt(gap * .6f) + "m", CX, SH - 46, Pal.WallYLight);

            // xe mình
            int jx = stumble > 0 ? (((int)(t * 30)) % 2 == 0 ? 2 : -2) : 0;
            if (boosting) for (int i = 0; i < 3; i++) c.Fill((int)px - 4 + (i * 5 + (int)(t * 40)) % 9, PY + 38 + i * 6, 6, 4, Pal.A(Pal.ConcreteLight, (byte)(180 - i * 50)));
            Blit2(c, Art.Img("vehicles/shipper-bike"), (int)px + jx, PY, 0);
            if (stumble > 0) c.TextOutlined(u.F12, "!", (int)px, PY - 56, Pal.RedLight);

            // rẽ hẻm: tối màn
            if (turnT > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(Mathf.Clamp01(1 - turnT / .6f) * 255)));
            else if (flash > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(flash / .6f * 255)));

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 240));
            c.Text(u.F12, Lang.T("Cắt đuôi trong hẻm"), 8, 4, Pal.White);
            Meter(u, 200, 6, Lang.T("Khoảng cách"), gap, gap < 25 ? Pal.RedLight : Pal.TealLight);
            Meter(u, 380, 6, Lang.T("Ga"), gas, Pal.OrangeLight);
            c.Text(u.F10, Lang.T("Hẻm ") + turns + "/" + NEED, SW - 10, 8, Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        // hẻm rẽ: khoảng trống tối trong dãy nhà + biển và mũi tên sơn trên mặt đường
        void Opening(Ui u, int y, int side)
        {
            var c = u.c;
            int x0 = side < 0 ? 0 : RR, w = side < 0 ? RL : Ui.SW - RR;
            // dãy nhà phía trên lùi lên 64 px, chừa hẻm rộng 88 px
            var v = side < 0 ? left[Hash(openK * 7 + 3) % VAR] : right[Hash(openK * 13 + 5) % VAR];
            c.Blit(v, 0, 0, w, FOOT, x0, y - 44 - FOOT);
            c.Blit(this.side, 0, 0, w, 88, x0, y - 44);
            for (int i = 0; i < 6; i++) c.Fill(x0, y - 44 + i, w, 1, Pal.A(Pal.Outline, (byte)(120 - i * 18)));
            int sx = side < 0 ? RL - 70 : RR + 10;
            c.Fill(sx, y - 70, 60, 20, Pal.Outline); c.Fill(sx + 2, y - 68, 56, 16, Pal.TealDark);
            c.Text(u.F10, Lang.T("HẺM ") + (42 + turns * 17), sx + 30, y - 67, Pal.White, 1);
            // mũi tên trên làn ngoài cùng, nhấp nháy
            if (((int)(t * 4)) % 2 == 0)
            {
                int ax = (int)LaneX(side < 0 ? 0 : 2), ay = y - 90;
                for (int i = 0; i < 12; i++)
                {
                    int len = 12 - i;
                    c.Fill(side < 0 ? ax - 3 - i : ax + 3 + i, ay - len, 1, len * 2, Pal.Orange); // đầu nhọn quay về phía hẻm
                }
                c.Fill(side < 0 ? ax - 2 : ax - 16, ay - 4, 19, 8, Pal.Orange);
            }
        }

        void Bake()
        {
            road = TopView.Floor(RR - RL, 64, 6, 7, 1);
            for (int y = 0; y < 64; y++)
                for (int i = 0; i < 4; i++)
                {
                    // mép cống hai bên
                    var col = i == 0 ? Pal.Outline : i == 3 ? Pal.Concrete : Pal.Asphalt;
                    road.px[y * road.w + i] = col; road.px[y * road.w + road.w - 1 - i] = col;
                }
            side = TopView.Floor(Mathf.Max(RL, Ui.SW - RR), 88, 6, 7, 1);
            left = new Img[VAR]; right = new Img[VAR];
            for (int v = 0; v < VAR; v++)
            {
                left[v] = Strip(RL, v * 5 + 1, true);
                right[v] = Strip(Ui.SW - RR, v * 7 + 4, false);
            }
            // anh Tuấn: cùng loại xe thể thao nhưng áo đỏ, thùng đen, để khỏi lẫn với shipper
            var src = Art.Img("vehicles/bike-sport");
            tuan = new Img(src.w, src.h);
            for (int i = 0; i < src.px.Length; i++)
            {
                var p = src.px[i];
                bool box = i / src.w > 22;
                if (Same(p, Pal.Teal)) p = box ? Pal.Asphalt : Pal.Red;
                else if (Same(p, Pal.TealDark)) p = box ? Pal.AsphaltDeep : new Color32(0x7a, 0x1f, 0x2b, 255); // red-dark
                else if (Same(p, Pal.TealLight)) p = box ? Pal.AsphaltLight : Pal.RedLight;
                tuan.px[i] = p;
            }
        }

        static bool Same(Color32 a, Color32 b) => a.a != 0 && a.r == b.r && a.g == b.g && a.b == b.b;

        // một đoạn dãy nhà: nhà sát mép hẻm trước, tới khi kín bề ngang
        static Img Strip(int w, int seed, bool leftSide)
        {
            var bg = TopView.Floor(w, SEG, 5, 5, 1);
            int at = 4;
            for (int k = 0; at < w; k++)
            {
                string n = Houses[(seed + k * 3) % Houses.Length];
                int hw = Art.Img("buildings/" + n).w; // nửa bề rộng sau khi phóng 2 lần
                TopView.Stamp(bg, n, leftSide ? w - at - hw : at + hw, FOOT);
                at += hw * 2;
            }
            return bg;
        }

        void DrawOb(Canvas32 c, Ob o)
        {
            int x = (int)o.x, y = (int)o.y;
            switch (o.kind)
            {
                case 0: Blit2(c, Art.Img("props/cart-banhmi"), x, y, 0); break;
                case 1: Blit2(c, Art.Img("props/cart-mia"), x, y, 0); break;
                case 2:
                    var st = Art.Img("props/mini/stool-top");
                    if (o.hit) { c.Blit(st, x - 26, y - 8); c.Blit(st, x + 8, y + 4); c.Blit(st, x - 8, y - 26); }
                    else
                    {
                        c.Blit(st, x - 11, y - 22); c.Blit(st, x - 11, y + 6);
                        var tb = Art.Img("props/mini/table-top"); c.Blit(tb, x - tb.w / 2, y - tb.h / 2); // bàn inox
                    }
                    break;
                case 3:
                    var dec = Art.Img("tiles/decals-road").Sub(32, 0, 16, 16);
                    Blit2(c, dec, x - 8, y + 2, 0); Blit2(c, dec, x + 8, y - 2, 0);
                    break;
                case 4:
                    var dog = Art.Img("anim/dog-anim/f" + (((int)(o.anim * 10)) % 4));
                    Blit2(c, dog, x, y, o.vx > 0 ? 2 : 3);
                    break;
                case 5: Blit2(c, Moto.Frame("vehicles/npc-bike", 1), x, y, 0); break;
                case 6: Blit2(c, Art.Img("vehicles/rival-bike"), x, y, 0); break;
            }
        }

        // vẽ ảnh phóng to 2 lần, tâm tại (cx, cy). rot: 0 giữ nguyên, 1 quay 180, 2 đầu hướng phải, 3 đầu hướng trái
        internal static void Blit2(Canvas32 c, Img im, int cx, int cy, int rot)
        {
            int w = rot >= 2 ? im.h : im.w, h = rot >= 2 ? im.w : im.h;
            int x0 = cx - w, y0 = cy - h;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int sx, sy;
                    switch (rot)
                    {
                        case 1: sx = im.w - 1 - i; sy = im.h - 1 - j; break;
                        case 2: sx = j; sy = im.h - 1 - i; break;
                        case 3: sx = im.w - 1 - j; sy = i; break;
                        default: sx = i; sy = j; break;
                    }
                    var col = im.px[sy * im.w + sx];
                    if (col.a == 0) continue;
                    int X = x0 + i * 2, Y = y0 + j * 2;
                    c.Put(X, Y, col); c.Put(X + 1, Y, col); c.Put(X, Y + 1, col); c.Put(X + 1, Y + 1, col);
                }
        }

        static int Hash(int k)
        {
            unchecked { uint x = (uint)k * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (int)(x & 0x7fffffff); }
        }

        void Meter(Ui u, int x, int y, string label, float v, Color32 col)
        {
            var c = u.c;
            c.Text(u.F10, label, x, y - 2, Pal.White);
            c.Fill(x + 76, y + 3, 82, 8, Pal.Outline);
            c.Fill(x + 77, y + 4, Mathf.RoundToInt(80 * Mathf.Clamp01(v / 100f)), 6, col);
        }
    }
}
