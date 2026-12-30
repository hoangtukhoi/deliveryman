// Minigame "Len qua đám đông" (crowd_weave, sự kiện dai_ban_doanh_66b "Đến là đón"). Nhìn từ trên xuống.
// Hẻm dài cuộn ngang, chia thành nhiều khoang bởi dãy xe đậu / sạp hàng, mỗi dãy chỉ chừa một khe hở lúc trên lúc dưới.
// Mỗi khe có một người quay phim quét ống kính qua lại: phải canh nhịp. Vật chắn che được ống kính.
// Vài YouTuber "săn shipper" đi lùng trong khoang, thấy bạn là đuổi theo (ra khỏi khoang là thoát).
// Mũi tên: đi. Giữ SPACE: cúi đầu (chậm, lên hình chậm hơn, thợ săn phải tới gần mới nhận ra).
// "Lên hình" đầy -> bị vây và bị đẩy lùi. Bị vây 3 lần hoặc hết giờ là thua. Thắng: tới cổng 66B.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class CrowdWeave : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        class Ped
        {
            public float x, y, hx, hy, tx, ty, anim, ang, sweep, spd, phase, bubT, lost, lo, hi; // lo..hi: khoang được đi
            public int kind, face; public bool cam, walker, hunter, chasing; public string bub;
        }

        struct Wall { public int x, gap; } // dãy chắn dọc tại x, khe hở quanh gap

        const int TOP = 66, BOT = 296, LEN = 1500, DOORX = LEN - 36, DOORY = 181;
        const int WALLS = 6, WALL0 = 200, WSTEP = 215, WHALF = 16, GAP = 30; // GAP: nửa bề rộng khe
        // --- chỉnh độ khó ở đây ---
        const float LIMIT = 50, RANGE = 110, HALF = .42f, SWARM = 2.6f, PUSH = 60;
        const float EXPO = 130, EXPO_DUCK = 50, EXPO_COOL = 9, CHASE = 72, DUCK_SEEN = 55;
        const int MAX_SWARM = 3;
        static readonly string[] Kinds = { "ped-man", "ped-girl", "ped-nonla", "ped-vendor" };
        static string[] Shouts => _Shouts.V;
        static readonly Tr<string[]> _Shouts = new Tr<string[]>(() => new string[] { Lang.T("Đến là đón!"), Lang.T("Ủa shipper kìa!"), Lang.T("Quay lại đi anh!"), Lang.T("Live nè live nè!"), Lang.T("Chào cả nhà!") });
        readonly Action<bool> onEnd;
        readonly List<Ped> peds = new List<Ped>();
        readonly Wall[] walls = new Wall[WALLS];
        float px = 26, py = DOORY, t, expo, swarmT, safeT, anim, bumpT;
        Img bg;
        int face = 2, swarms, camX;
        bool duck, moving, finished, won;
        string msg = Lang.T("Canh lúc ống kính quay đi rồi lách qua khe · giữ SPACE cúi đầu · bị vây 3 lần là thua!");

        public CrowdWeave(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            var R = new System.Random();
            float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a);
            bool up = R.Next(2) == 0;
            for (int i = 0; i < WALLS; i++, up = !up)
                walls[i] = new Wall { x = WALL0 + i * WSTEP, gap = (int)(up ? Rnd(TOP + 40, TOP + 75) : Rnd(BOT - 75, BOT - 40)) };

            // người quay phim canh khe: đứng phía sau dãy chắn, lệch vào giữa hẻm
            for (int i = 0; i < WALLS; i++)
            {
                var w = walls[i];
                var p = NewPed(R, w.x + 74, w.gap + (w.gap < DOORY ? 46 : -46), i + 1);
                p.cam = true;
                p.ang = Mathf.Atan2(w.gap - p.y, w.x - p.x);
                p.sweep = 1f; p.spd = Rnd(1.1f, 1.5f);
                peds.Add(p);
            }
            // thợ săn: khoang 3, 5, 6 (đếm từ 1)
            foreach (int ch in new[] { 2, 4, 5 })
            {
                var p = NewPed(R, (walls[ch - 1].x + walls[ch].x) / 2 + 20, DOORY, ch);
                p.cam = p.hunter = true; p.ang = Rnd(0, 6.28f);
                peds.Add(p);
            }
            // người đứng xem / đi qua lại, chừa trống quanh khe và cổng
            for (int ch = 0; ch <= WALLS; ch++)
                for (int k = 0, tries = 0; k < 3 && tries < 200; tries++)
                {
                    float lo = ch == 0 ? 70 : walls[ch - 1].x + 40, hi = ch == WALLS ? LEN - 80 : walls[ch].x - 40;
                    float x = Rnd(lo, hi), y = Rnd(TOP + 16, BOT - 16);
                    bool ok = true;
                    foreach (var q in peds) if (Dist(q.x, q.y, x, y) < 44) { ok = false; break; }
                    foreach (var w in walls) if (Dist(w.x, w.gap, x, y) < 62) { ok = false; break; }
                    if (!ok) continue;
                    var p = NewPed(R, x, y, ch);
                    p.walker = k == 0; p.face = R.Next(4);
                    peds.Add(p); k++;
                }
        }

        Ped NewPed(System.Random R, float x, float y, int ch) => new Ped
        {
            x = x, y = y, hx = x, hy = y, tx = x, ty = y, kind = R.Next(Kinds.Length), anim = (float)R.NextDouble() * 3, phase = (float)R.NextDouble() * 6,
            lo = ch == 0 ? 12 : walls[ch - 1].x + WHALF + 10, hi = ch == WALLS ? DOORX - 20 : walls[ch].x - WHALF - 10,
        };

        // dãy chắn có chặn điểm này không (r = bán kính người)
        bool Blocked(float x, float y, float r)
        {
            foreach (var w in walls)
                if (Mathf.Abs(x - w.x) < WHALF + r && Mathf.Abs(y - w.gap) > GAP - r) return true;
            return false;
        }

        // dãy chắn che ống kính
        bool Clear(float ax, float ay, float bx, float by)
        {
            foreach (var w in walls)
            {
                if ((ax - w.x) * (bx - w.x) >= 0) continue;
                float y = ay + (by - ay) * (w.x - ax) / (bx - ax);
                if (Mathf.Abs(y - w.gap) > GAP) return false;
            }
            return true;
        }

        void Move(float dx, float dy)
        {
            float nx = Mathf.Clamp(px + dx, 10, DOORX + 10), ny = Mathf.Clamp(py + dy, TOP + 10, BOT - 10);
            if (!Blocked(nx, py, 8)) px = nx;
            if (!Blocked(px, ny, 8)) py = ny;
        }

        public void Key(int n)
        {
            if (finished && (n == -1 || n == 0)) onEnd(won);
        }

        float CamAng(Ped p) => p.hunter ? p.ang : p.ang + Mathf.Sin(t * p.spd + p.phase) * p.sweep;

        static int FaceOf(float dx, float dy) // 0 lên, 1 xuống, 2 phải, 3 trái (giống ChaseEscape.Blit2)
            => Mathf.Abs(dx) > Mathf.Abs(dy) ? (dx > 0 ? 2 : 3) : (dy < 0 ? 0 : 1);

        void Tick(float dt)
        {
            foreach (var p in peds) p.bubT -= dt;
            if (finished) return;
            t += dt;
            if (swarmT > 0)
            {
                swarmT -= dt;
                PushBack(PUSH * dt);
                if (swarmT <= 0) { swarmT = 0; safeT = 1.5f; }
            }
            else safeT = Mathf.Max(0, safeT - dt);
            bumpT = Mathf.Max(0, bumpT - dt);

            // người chơi
            duck = Inp.Held(K.Brake);
            float dx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0);
            float dy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            moving = (dx != 0 || dy != 0) && swarmT <= 0;
            if (moving)
            {
                float l = Mathf.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l;
                float sp = (duck ? 48 : 88) * (bumpT > 0 ? .5f : 1f);
                Move(dx * sp * dt, dy * sp * dt);
                face = FaceOf(dx, dy);
                anim += dt;
            }

            // đám đông
            foreach (var p in peds)
            {
                p.anim += dt;
                if (swarmT > 0)
                {
                    float d = Dist(p.x, p.y, px, py);
                    if (d < 150 && d > 24) Step(p, px, py, 70 * dt);
                }
                else if (p.hunter) Hunt(p, dt);
                else if (p.walker)
                {
                    if (Dist(p.x, p.y, p.tx, p.ty) < 2) { p.tx = Mathf.Clamp(p.hx + UnityEngine.Random.Range(-50f, 50f), p.lo + 14, p.hi - 14); p.ty = Mathf.Clamp(p.hy + UnityEngine.Random.Range(-40f, 40f), TOP + 14, BOT - 14); }
                    Step(p, p.tx, p.ty, 22 * dt);
                }
                else if (Dist(p.x, p.y, p.hx, p.hy) > 1) Step(p, p.hx, p.hy, 40 * dt);
                p.x = Mathf.Clamp(p.x, p.lo, p.hi);
                if (p.cam && swarmT <= 0) p.face = FaceOf(Mathf.Cos(CamAng(p)), Mathf.Sin(CamAng(p)));
            }

            // va chạm: đẩy người chơi ra khỏi người khác
            foreach (var p in peds)
            {
                float ex = px - p.x, ey = py - p.y, d = Mathf.Sqrt(ex * ex + ey * ey);
                if (d < 17 && d > .01f)
                {
                    Move(ex / d * (17 - d), ey / d * (17 - d));
                    if (bumpT <= 0 && moving && swarmT <= 0) { bumpT = .4f; p.bub = Lang.T("Ê chen gì vậy!"); p.bubT = .8f; }
                }
            }

            // ống kính
            bool seen = false;
            if (swarmT <= 0 && safeT <= 0)
                foreach (var p in peds)
                    if (p.cam && InCone(p, px, py)) { seen = true; break; }
            if (seen) expo += (duck ? EXPO_DUCK : EXPO) * dt; else expo = Mathf.Max(0, expo - EXPO_COOL * dt);
            if (seen && swarmT <= 0) msg = duck ? Lang.T("Cúi gằm mặt đi qua ống kính...") : Lang.T("Bạn đang lọt vào camera!");
            else if (swarmT <= 0 && peds.Exists(p => p.chasing)) msg = Lang.T("Thợ săn shipper thấy bạn rồi! Chạy qua khe kế tiếp để cắt đuôi.");
            else if (swarmT <= 0 && t > 4) msg = Lang.T("Canh lúc ống kính quay đi rồi lách qua khe, tới cổng 66B.");
            if (expo >= 100)
            {
                expo = 0; swarmT = SWARM; swarms++;
                Sfx.Play("shutter");
                foreach (var p in peds) p.chasing = false;
                msg = Lang.T("\"Ủa shipper kìa! Đến là đón!\" Cả đám xúm lại, bạn bị đẩy lùi. (") + swarms + "/" + MAX_SWARM + ")";
                int n = 0;
                foreach (var p in peds)
                    if (Dist(p.x, p.y, px, py) < 150 && n < 6) { p.bub = Shouts[UnityEngine.Random.Range(0, Shouts.Length)]; p.bubT = SWARM; n++; }
            }

            if (swarms >= MAX_SWARM) { finished = true; won = false; msg = Lang.T("Lên sóng trực tiếp ba lần, cả hẻm vây kín. Hết đường tới cổng."); return; }
            if (px >= DOORX - 6 && Mathf.Abs(py - DOORY) < 30) { finished = true; won = true; msg = Lang.T("Giao tận tay ở cổng 66B, quay lưng đi luôn. Không ai kịp quay mặt bạn."); }
            else if (t >= LIMIT) { finished = true; won = false; msg = Lang.T("Kẹt giữa đám đông, hộp đồ ăn nguội ngắt."); }
        }

        // Bị đám đông đẩy ngược về: lùi về khe vừa qua rồi qua khe sang khoang trước.
        void PushBack(float d)
        {
            float gx = 26, gy = py;
            for (int i = WALLS - 1; i >= 0; i--)
            {
                var w = walls[i];
                if (px <= w.x - WHALF - 10) continue;
                gy = w.gap;
                gx = Mathf.Abs(py - gy) > 3 && px > w.x + WHALF + 9 ? w.x + WHALF + 12 : w.x - WHALF - 60;
                break;
            }
            float ex = gx - px, ey = gy - py, l = Mathf.Sqrt(ex * ex + ey * ey);
            if (l < 1) return;
            d = Mathf.Min(d, l);
            Move(ex / l * d, ey / l * d);
        }

        // Thợ săn: đi lùng trong khoang; thấy bạn thì đuổi, mất dấu 1,2 giây hoặc bạn ra khỏi khoang thì thôi.
        void Hunt(Ped p, float dt)
        {
            bool here = px > p.lo - 10 && px < p.hi + 10;
            bool sees = safeT <= 0 && here && InCone(p, px, py) && (!duck || Dist(p.x, p.y, px, py) < DUCK_SEEN);
            if (sees)
            {
                if (!p.chasing) { p.chasing = true; p.bub = Lang.T("Shipper kìa!"); p.bubT = 1.2f; Sfx.Play("toast", .6f); }
                p.lost = 1.2f;
            }
            else if (p.chasing && ((p.lost -= dt) <= 0 || !here)) { p.chasing = false; p.bub = Lang.T("Đâu rồi ta?"); p.bubT = 1; }

            float gx, gy, sp;
            if (p.chasing) { gx = px; gy = py; sp = CHASE; }
            else
            {
                if (Dist(p.x, p.y, p.tx, p.ty) < 3) { p.tx = UnityEngine.Random.Range(p.lo + 10, p.hi - 10); p.ty = UnityEngine.Random.Range(TOP + 24f, BOT - 24f); }
                gx = p.tx; gy = p.ty; sp = 34;
            }
            float want = Mathf.Atan2(gy - p.y, gx - p.x);
            float diff = Mathf.Repeat(want - p.ang + Mathf.PI, Mathf.PI * 2) - Mathf.PI;
            p.ang += Mathf.Clamp(diff, -2.2f * dt, 2.2f * dt); // quay người từ từ, có thể vòng ra sau lưng
            if (Dist(p.x, p.y, gx, gy) > (p.chasing ? 26 : 1)) Step(p, gx, gy, sp * dt);
        }

        bool InCone(Ped p, float x, float y)
        {
            float ex = x - p.x, ey = y - p.y, d = Mathf.Sqrt(ex * ex + ey * ey);
            if (d > RANGE || d < 6) return false;
            float a = CamAng(p);
            return (ex * Mathf.Cos(a) + ey * Mathf.Sin(a)) / d > Mathf.Cos(HALF) && Clear(p.x, p.y, x, y);
        }

        static float Dist(float ax, float ay, float bx, float by) => Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        static void Step(Ped p, float tx, float ty, float d)
        {
            float ex = tx - p.x, ey = ty - p.y, l = Mathf.Sqrt(ex * ex + ey * ey);
            if (l < .01f) return;
            if (d > l) d = l;
            p.x += ex / l * d; p.y += ey / l * d;
            p.face = FaceOf(ex, ey);
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("dd-nen")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;

            camX = Mathf.Clamp((int)px - 250, 0, LEN - SW);

            // hai dãy nhà + mặt hẻm
            if (bg == null) bg = TopView.Bake(LEN, SH, TOP, BOT, 6, 7, 1, false, 1);
            c.Blit(bg, camX, 0, SW, SH, 0, 0);

            // cổng 66B
            int door = DOORX - camX;
            if (door < SW + 40)
            {
                c.Fill(door + 4, DOORY - 34, 32, 68, Pal.Outline);
                c.Fill(door + 6, DOORY - 32, 28, 64, Pal.Red);
                c.Fill(door + 18, DOORY - 32, 2, 64, Pal.Outline);
                c.TextOutlined(u.F12, "66B", door + 6, DOORY - 56, Pal.WallYLight);
                if (((int)(t * 3)) % 2 == 0) c.TextOutlined(u.F10, "→", door - 10, DOORY - 8, Pal.WallYLight);
            }

            for (int i = 0; i < WALLS; i++) DrawWall(c, i);

            // vùng ống kính
            foreach (var p in peds) if (p.cam && swarmT <= 0 && OnScreen(p, RANGE)) Cone(c, p);

            // người: vẽ từ trên xuống dưới cho đúng lớp
            peds.Sort((a, b) => a.y.CompareTo(b.y));
            bool playerDrawn = false;
            foreach (var p in peds)
            {
                if (!playerDrawn && p.y > py) { DrawPlayer(u); playerDrawn = true; }
                if (!OnScreen(p, 40)) continue;
                int sx = (int)p.x - camX;
                TopView.Person(c, Kinds[p.kind], p.face, p.walker || p.hunter || swarmT > 0 ? ((int)(p.anim * (p.chasing ? 9 : 6))) % 4 : 1, sx, (int)p.y + 20);
                if (p.cam)
                {
                    float a = swarmT > 0 ? Mathf.Atan2(py - p.y, px - p.x) : CamAng(p);
                    int fx = (int)(sx + Mathf.Cos(a) * 14), fy = (int)(p.y + Mathf.Sin(a) * 14);
                    c.Fill(fx - 3, fy - 3, 7, 7, Pal.Outline); c.Fill(fx - 2, fy - 2, 5, 5, p.hunter ? Pal.Red : Pal.Night);
                    if (((int)(t * 2 + p.phase)) % 2 == 0) c.Fill(fx, fy, 1, 1, Pal.RedLight);
                }
            }
            if (!playerDrawn) DrawPlayer(u);
            foreach (var p in peds)
            {
                if (!OnScreen(p, 60)) continue;
                int sx = (int)p.x - camX;
                if (p.bubT > 0 && p.bub != null) c.TextOutlined(u.F10, p.bub, sx, (int)p.y - 40, Pal.White);
                else if (p.hunter) c.TextOutlined(u.F10, p.chasing ? "!!" : Lang.T("săn shipper"), sx, (int)p.y - 38, p.chasing ? Pal.RedLight : Pal.WallYLight);
            }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 240));
            c.Text(u.F12, Lang.T("Len qua đám đông"), 8, 4, Pal.White);
            Meter(u, 150, 6, Lang.T("Lên hình"), expo, expo > 70 ? Pal.RedLight : Pal.OrangeLight);
            c.Text(u.F10, Lang.T("Bị vây ") + swarms + "/" + MAX_SWARM, 306, 8, swarms > 0 ? Pal.RedLight : Pal.White);
            // quãng đường tới cổng, vạch nhỏ là các khe
            c.Text(u.F10, Lang.T("Cổng 66B"), 388, 8, Pal.White);
            c.Fill(448, 10, 132, 8, Pal.Outline);
            c.Fill(449, 11, Mathf.RoundToInt(130 * Mathf.Clamp01(px / DOORX)), 6, Pal.Teal);
            foreach (var w in walls) c.Fill(449 + 130 * w.x / DOORX, 10, 1, 8, Pal.WallYLight);
            float left = LIMIT - t;
            c.Text(u.F10, Mathf.Max(0, Mathf.CeilToInt(left)) + "s", SW - 10, 8, left < 10 ? Pal.RedLight : Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        bool OnScreen(Ped p, float m) => p.x > camX - m && p.x < camX + Ui.SW + m;

        // dãy chắn: xen kẽ dãy xe máy đậu và sạp che bạt sọc
        void DrawWall(Canvas32 c, int i)
        {
            var w = walls[i];
            int x = w.x - camX - WHALF;
            if (x < -40 || x > Ui.SW) return;
            for (int part = 0; part < 2; part++)
            {
                int y0 = part == 0 ? TOP : w.gap + GAP, y1 = part == 0 ? w.gap - GAP : BOT;
                if (y1 - y0 < 4) continue;
                bool bikes = i % 3 != 1 && y1 - y0 >= 70;
                c.Fill(x, y0, WHALF * 2, y1 - y0, Pal.Outline);
                if (!bikes)
                {
                    for (int y = y0 + 1; y < y1 - 1; y++) c.Fill(x + 1, y, WHALF * 2 - 2, 1, (y - y0) / 8 % 2 == 0 ? (i % 2 == 0 ? Pal.Red : Pal.Teal) : Pal.White);
                    c.Fill(x + WHALF - 1, y0 + 1, 2, y1 - y0 - 2, Pal.A(Pal.Outline, 90));
                    continue;
                }
                c.Fill(x + 1, y0 + 1, WHALF * 2 - 2, y1 - y0 - 2, Pal.AsphaltLight);
                int n = (y1 - y0) / 68, pad = (y1 - y0) / n;
                for (int k = 0; k < n; k++) ChaseEscape.Blit2(c, Moto.Frame(Bikes[(i + k) % Bikes.Length], k % 2), x + WHALF, y0 + pad * k + pad / 2, 0);
            }
        }

        static readonly string[] Bikes = { "vehicles/npc-bike", "vehicles/rival-bike", "vehicles/bike-electric" };

        void DrawPlayer(Ui u)
        {
            var c = u.c;
            int sx = (int)px - camX;
            if (safeT > 0 && ((int)(t * 10)) % 2 == 0) return; // vừa thoát vây: nhấp nháy, chưa bị quay
            // vòng sáng dưới chân để không lẫn với đám đông
            for (int a = 0; a < 32; a++)
            {
                float an = a * Mathf.PI / 16;
                c.Fill(sx - 1 + Mathf.RoundToInt(Mathf.Cos(an) * 20), (int)py - 1 + Mathf.RoundToInt(Mathf.Sin(an) * 20), 2, 2, Pal.TealLight);
            }
            int fr = moving ? ((int)(anim * 7)) % 4 : 1;
            TopView.Person(c, "shipper", face, fr, sx, (int)py + 20);
            if (duck) c.TextOutlined(u.F10, Lang.T("(cúi đầu)"), sx, (int)py - 40, Pal.TealLight);
            if (swarmT > 0) c.TextOutlined(u.F12, "!", sx + 14, (int)py - 30, Pal.RedLight);
        }

        // quạt sáng của ống kính, tô cách 2 px cho nhẹ
        void Cone(Canvas32 c, Ped p)
        {
            float a = CamAng(p), ca = Mathf.Cos(a), sa = Mathf.Sin(a), ch = Mathf.Cos(HALF);
            bool hot = InCone(p, px, py);
            var col = Pal.A(hot || p.chasing ? Pal.RedLight : Pal.WallYLight, (byte)(hot || p.chasing ? 90 : 60));
            int x0 = (int)(p.x - RANGE), y0 = (int)(p.y - RANGE);
            for (int y = Mathf.Max(TOP, y0 & ~1); y < Mathf.Min(BOT, p.y + RANGE); y += 2)
                for (int x = x0 & ~1; x < p.x + RANGE; x += 2)
                {
                    float ex = x - p.x, ey = y - p.y, d2 = ex * ex + ey * ey;
                    if (d2 > RANGE * RANGE || d2 < 100) continue;
                    if ((ex * ca + ey * sa) < ch * Mathf.Sqrt(d2)) continue;
                    if (!Clear(p.x, p.y, x, y)) continue;
                    c.Fill(x - camX, y, 2, 2, col);
                }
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
