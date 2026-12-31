// Minigame "Bán pizza ven đường" (street_sell, sự kiện pizza_tra_thu). Nhìn từ trên xuống: dãy nhà, vỉa hè, lòng đường.
// Bạn đứng bên trái bàn, khách xếp hàng bên phải bàn, người đi đường đi nhiều lối dưới mép vỉa hè.
// GIỮ SPACE lấy hơi rồi buông để rao "Pizza đâyyy!": giữ càng lâu tiếng càng xa nhưng càng tốn giọng (giọng tự hồi).
// Còn chỗ trong hàng và có người trong tầm thì chắc chắn ít nhất 1 người ghé. Hàng đầy thì không ai bị tính là đã nghe.
// Rao quá vạch đỏ: trật tự đô thị nghe thấy, tới sớm hơn. Khách đầu hàng nói muốn mấy hộp -> bấm đúng số 1/2/3.
// Trật tự đô thị đi tuần: nghe loa thì ENTER dọn hàng (che bạt), họ đi qua rồi ENTER bày lại. Bị bắt gặp 2 lần là bị đuổi.
// Thắng: bán hết 20 hộp. Thua: hết giờ hoặc bị đuổi.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class StreetSell : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        enum P { Walk, Come, Wait, Leave }
        class Ped { public P st; public float x, y, lane, vx, anim, pat, bubT, deaf; public int kind, want, slot = -1; public string bub; }

        const int STALL = 280, STALLY = 206, TOP = 140, CURB = 282, LANE0 = 226, LANE1 = 262, COPY = 244, TOTAL = 20, PRICE = 120;
        const float LIMIT = 60, PATIENCE = 5.5f;
        const float CHARGE = 1.1f, R0 = 90, R1 = 330, V0 = 14, V1 = 44, LOUD = .72f; // giây lấy hơi, tầm xa, giọng tốn, vạch đỏ
        static readonly string[] Kinds = { "ped-man", "ped-girl", "ped-nonla", "ped-vendor" };
        readonly Action<bool> onEnd;
        readonly List<Ped> peds = new List<Ped>();
        readonly Ped[] queue = new Ped[3];
        int boxes = TOTAL, sold, warns;
        float t, voice = 100, ring = -1, spawnT = .3f, patrolT = 13, warnT, copX = -999, shake, charge, ringR, alert;
        bool charging, packed, copWalking, copCaught, finished, won;
        string msg = Lang.T("GIỮ SPACE lấy hơi, buông để rao · khách nói mấy hộp thì bấm số đó · nghe loa thì ENTER dọn hàng!");

        Img bg;

        public StreetSell(Action<bool> onEnd) { this.onEnd = onEnd; }

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (n == -1) { TogglePack(); return; }
            if (packed) return;
            if (n == -2) StartShout();
            else if (n >= 0 && n <= 2) Serve(n + 1);
        }

        void TogglePack()
        {
            packed = !packed; charging = false;
            msg = packed ? Lang.T("Đã che bạt, đứng tỉnh bơ như người đi đường.") : Lang.T("Bày hàng lại. Rao tiếp thôi!");
        }

        static float RadiusOf(float ch) => Mathf.Lerp(R0, R1, ch);
        static float CostOf(float ch) => Mathf.Lerp(V0, V1, ch);

        void StartShout()
        {
            if (charging) return;
            if (voice < V0) { msg = Lang.T("Khàn cổ rồi, đợi chút..."); Sfx.Play("click", .6f, .7f); return; }
            charging = true; charge = 0;
        }

        bool CanHear(Ped p, float r) => p.st == P.Walk && p.deaf <= 0 && Dist(p) <= r;
        static float Dist(Ped p) { float dx = p.x - STALL, dy = p.y - STALLY; return Mathf.Sqrt(dx * dx + dy * dy); }

        void Shout()
        {
            charging = false;
            float r = RadiusOf(charge);
            bool loud = charge > LOUD;
            voice = Mathf.Max(0, voice - CostOf(charge)); ring = 0; ringR = r;
            Sfx.Play("horn", .5f, loud ? 1.1f : 1.5f);

            int come = 0;
            if (FreeSlot() < 0) msg = Lang.T("Hàng đang đầy, bán bớt rồi rao tiếp.");
            else
            {
                // gần quầy nghe trước; người đầu tiên chắc chắn ghé, những người sau may rủi
                var near = peds.FindAll(p => CanHear(p, r));
                near.Sort((a, b) => Dist(a).CompareTo(Dist(b)));
                foreach (var p in near)
                {
                    int slot = FreeSlot();
                    if (slot < 0) break; // hết chỗ: người còn lại chưa tính là đã nghe
                    if (come == 0 || UnityEngine.Random.value < .6f)
                    {
                        p.st = P.Come; p.slot = slot; queue[slot] = p; p.want = WantRoll(); come++;
                        p.bub = Lang.T("Pizza hả?"); p.bubT = 1;
                    }
                    else { p.bub = "..."; p.bubT = .8f; p.deaf = 3; }
                }
                msg = come > 0 ? Lang.T("\"Pizza đâyyy! Trăm hai một hộp!\" Có ") + come + Lang.T(" người ghé lại.")
                    : charge < .5f ? Lang.T("Chưa có ai trong tầm nghe. Giữ SPACE lâu hơn để rao xa hơn.") : Lang.T("Chưa có ai trong tầm nghe, đợi người tới gần đã.");
            }
            if (loud)
            {
                msg += Lang.T(" Rao lớn quá, trật tự nghe rồi!");
                if (copWalking) alert = Mathf.Min(6, alert + 3); // đang đi tuần: vòng sau quay lại sớm hơn
                else if (patrolT > 2.6f) patrolT = Mathf.Max(2.6f, patrolT - 4);
            }
        }

        int WantRoll()
        {
            float r = UnityEngine.Random.value;
            return r < .45f ? 1 : r < .8f ? 2 : 3;
        }

        int FreeSlot()
        {
            for (int i = 0; i < queue.Length; i++) if (queue[i] == null) return i;
            return -1;
        }

        void Serve(int n)
        {
            var p = queue[0];
            if (p == null || p.st != P.Wait) return;
            if (n == p.want)
            {
                int k = Mathf.Min(n, boxes);
                boxes -= k; sold += k; Sfx.Play("coin");
                p.bub = Lang.T("Ngon nha!"); p.bubT = 1;
                msg = Lang.T("Bán ") + k + Lang.T(" hộp. Còn ") + boxes + Lang.T(" hộp.");
            }
            else
            {
                p.bub = Lang.T("Tôi nói ") + p.want + Lang.T(" mà!"); p.bubT = 1.2f;
                msg = Lang.T("Nghe nhầm, khách bực bỏ đi.");
            }
            Leave(p);
        }

        void Leave(Ped p)
        {
            if (p.slot >= 0 && queue[p.slot] == p) queue[p.slot] = null;
            p.slot = -1; p.st = P.Leave;
            p.vx = p.x < STALL + 60 ? -70 : 70;
            // dồn hàng lên
            for (int i = 0; i < queue.Length - 1; i++)
                if (queue[i] == null && queue[i + 1] != null) { queue[i] = queue[i + 1]; queue[i + 1] = null; queue[i].slot = i; queue[i].st = P.Come; }
        }

        float SlotX(int i) => STALL + 66 + i * 34;

        void Tick(float dt)
        {
            if (ring >= 0) { ring += dt; if (ring > .45f) ring = -1; }
            shake = Mathf.Max(0, shake - dt);
            foreach (var p in peds) { p.bubT -= dt; p.deaf -= dt; }
            if (finished) return;
            t += dt;
            if (charging)
            {
                // không lấy hơi quá số giọng còn lại
                charge = Mathf.Min(charge + dt / CHARGE, Mathf.Clamp01((voice - V0) / (V1 - V0)));
                if (!Inp.Held(K.Brake)) Shout();
            }
            else voice = Mathf.Min(100, voice + 11 * dt);

            spawnT -= dt;
            if (spawnT <= 0)
            {
                spawnT = UnityEngine.Random.Range(.5f, 1.1f);
                int s = UnityEngine.Random.value < .5f ? -1 : 1;
                float ly = UnityEngine.Random.Range((float)LANE0, LANE1);
                peds.Add(new Ped { st = P.Walk, y = ly, lane = ly, x = s < 0 ? Ui.SW + 20 : -20, vx = s * UnityEngine.Random.Range(38f, 66f), kind = UnityEngine.Random.Range(0, Kinds.Length), anim = UnityEngine.Random.value });
            }

            for (int i = peds.Count - 1; i >= 0; i--)
            {
                var p = peds[i];
                p.anim += dt;
                switch (p.st)
                {
                    case P.Walk:
                    case P.Leave:
                        p.x += p.vx * dt;
                        p.y = Mathf.MoveTowards(p.y, p.lane, 50 * dt);
                        if (p.x < -40 || p.x > Ui.SW + 40) { peds.RemoveAt(i); continue; }
                        break;
                    case P.Come:
                        float tx = SlotX(p.slot);
                        p.vx = Mathf.Sign(tx - p.x) * 70;
                        p.x = Mathf.MoveTowards(p.x, tx, 70 * dt);
                        p.y = Mathf.MoveTowards(p.y, STALLY, 45 * dt);
                        if (Mathf.Abs(p.x - tx) < .5f && Mathf.Abs(p.y - STALLY) < .5f) { p.st = P.Wait; p.pat = PATIENCE; }
                        break;
                    case P.Wait:
                        p.pat -= dt * (packed ? 1.5f : 1f) * (p.slot == 0 ? 1f : .35f);
                        if (p.pat <= 0) { p.bub = packed ? Lang.T("Ủa dẹp rồi hả?") : Lang.T("Lâu quá!"); p.bubT = 1; Leave(p); }
                        break;
                }
            }

            // trật tự đô thị
            if (!copWalking)
            {
                patrolT -= dt;
                if (patrolT <= 2.6f && warnT <= 0) { warnT = 2.6f; msg = Lang.T("LOA: \"Đề nghị bà con không buôn bán lấn chiếm vỉa hè...\" (ENTER dọn hàng!)"); }
                if (warnT > 0) warnT -= dt;
                if (patrolT <= 0) { copWalking = true; copX = -30; copCaught = false; warnT = 0; }
            }
            else
            {
                copX += 62 * dt;
                if (!copCaught && copX > STALL - 50 && copX < STALL + 50 && !packed)
                {
                    copCaught = true; warns++; shake = .4f;
                    if (warns >= 2) { finished = true; won = false; msg = Lang.T("\"Lại là anh nữa hả?\" Bị mời về phường. Mới bán được ") + sold + Lang.T(" hộp."); return; }
                    msg = Lang.T("\"Anh kia! Lần đầu nhắc nhở, lần sau là mời về phường!\"");
                }
                if (copX > STALL + 80 && packed && copX < STALL + 90) msg = Lang.T("Họ đi qua rồi. ENTER bày hàng lại!");
                if (copX > Ui.SW + 40) { copWalking = false; patrolT = UnityEngine.Random.Range(12f, 17f) - alert; alert = 0; }
            }

            if (boxes <= 0) { finished = true; won = true; msg = Lang.T("Hết sạch 20 hộp! Có người còn hỏi mai bán nữa không."); }
            else if (t >= LIMIT) { finished = true; won = false; msg = Lang.T("Trời tối, người thưa dần. Bán được ") + sold + Lang.T("/20 hộp."); }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("bp-nen")) { VeMoi(u, dt); return; } // bản giờ thật: hình mới ở MgPizza.cs
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            int sx = shake > 0 ? (((int)(t * 40)) % 2 == 0 ? 2 : -2) : 0;

            if (bg == null) bg = TopView.Bake(SW, SH, TOP, CURB, 0, 1, 1, true, 2);
            c.Blit(bg, 0, 0);
            // xe chạy ngoài lòng đường
            for (int k = 0; k < 2; k++)
            {
                int bx = (int)Mathf.Repeat(t * (k == 0 ? 150 : 105) + k * 420, SW + 260) - 100;
                ChaseEscape.Blit2(c, Moto.Frame(k == 0 ? "vehicles/rival-bike" : "vehicles/npc-bike", 2), bx, 314 + k * 4, 0);
            }

            if (charging && !finished) RingAt(c, RadiusOf(charge), Pal.A(charge > LOUD ? Pal.RedLight : Pal.TealLight, 220));
            if (ring >= 0) RingAt(c, ring / .45f * ringR, Pal.A(Pal.White, (byte)(220 * (1 - ring / .45f))));

            // bạn đứng cạnh bàn; ai đứng thấp hơn vẽ sau
            TopView.Person(c, "shipper", TopView.DOWN, 1, STALL - 60 + sx, STALLY - 2);
            Stall(u, STALL + sx);
            peds.Sort((a, b) => a.y.CompareTo(b.y));
            bool copDrawn = !copWalking;
            foreach (var p in peds)
            {
                if (!copDrawn && p.y > COPY) { DrawCop(u, (int)copX); copDrawn = true; }
                DrawPed(u, p);
            }
            if (!copDrawn) DrawCop(u, (int)copX);

            if (charging && !finished)
            {
                // dấu trên đầu người sẽ nghe thấy + thanh lấy hơi
                float r = RadiusOf(charge);
                var col = charge > LOUD ? Pal.RedLight : Pal.TealLight;
                foreach (var p in peds) if (CanHear(p, r)) c.Fill((int)p.x - 2, (int)p.y - 54, 5, 5, col);
                c.Fill(STALL - 42, 120, 84, 10, Pal.Outline);
                c.Fill(STALL - 40, 122, Mathf.RoundToInt(80 * charge), 6, col);
                c.Fill(STALL - 40 + Mathf.RoundToInt(80 * LOUD), 118, 2, 14, Pal.Red);
            }
            if (warnT > 0 && ((int)(t * 4)) % 2 == 0) c.TextOutlined(u.F12, Lang.T("LOA: trật tự đô thị sắp tới!"), SW / 2, 44, Pal.RedLight);

            // khách đầu hàng: hộp thoại số hộp + thanh kiên nhẫn
            var q = queue[0];
            if (q != null && q.st == P.Wait)
            {
                int bx = (int)q.x - 34, by = STALLY - 78;
                u.Nine("panel", bx, by, 68, 26);
                c.Text(u.F12, Lang.T("Cho ") + q.want + Lang.T(" hộp"), (int)q.x, by + 5, Pal.Outline, 1);
                c.Fill(bx + 6, by + 22, 56, 2, Pal.Concrete);
                c.Fill(bx + 6, by + 22, Mathf.RoundToInt(56 * Mathf.Clamp01(q.pat / PATIENCE)), 2, q.pat < 2 ? Pal.RedLight : Pal.Teal);
            }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 240));
            c.Text(u.F12, Lang.T("Bán pizza ven đường"), 8, 4, Pal.White);
            c.Text(u.F10, Lang.T("Còn ") + boxes + Lang.T(" hộp"), 190, 8, Pal.WallYLight);
            Meter(u, 270, 6, Lang.T("Giọng"), voice, Pal.OrangeLight);
            c.Text(u.F10, Lang.T("Nhắc nhở ") + warns + "/2", 430, 8, warns > 0 ? Pal.RedLight : Pal.White);
            c.Text(u.F10, Mathf.Max(0, Mathf.CeilToInt(LIMIT - t)) + "s", SW - 10, 8, Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        static void RingAt(Canvas32 c, float r, Color32 col)
        {
            for (int a = 0; a < 96; a++)
            {
                float an = a * Mathf.PI * 2 / 96;
                int y = STALLY - 14 + Mathf.RoundToInt(Mathf.Sin(an) * r);
                if (y > TOP && y < 328) c.Fill(STALL + Mathf.RoundToInt(Mathf.Cos(an) * r), y, 3, 3, col);
            }
        }

        // props/mini/pizza-many, pizza-few, pizza-tarp (bàn trống thì còn pizza-few), sign-board
        void Stall(Ui u, int x)
        {
            var c = u.c;
            TopView.Blit(c, Art.Img("props/mini/" + (packed ? "pizza-tarp" : boxes > 9 ? "pizza-many" : "pizza-few")), x, STALLY + 4, 2);
            if (packed) return;
            TopView.Blit(c, Art.Img("props/mini/sign-board"), x - 102, STALLY + 4, 2);
            c.Text(u.F10, "Pizza", x - 105, STALLY - 37, Pal.Red, 1);
            c.Text(u.F10, PRICE + "K", x - 105, STALLY - 26, Pal.Outline, 1);
        }

        void DrawPed(Ui u, Ped p)
        {
            bool moving = p.st != P.Wait;
            int dir = moving ? p.vx < 0 ? TopView.LEFT : TopView.RIGHT : TopView.LEFT; // xếp hàng thì quay mặt về bàn
            TopView.Person(u.c, Kinds[p.kind], dir, moving ? ((int)(p.anim * 6)) % 4 : 1, (int)p.x, (int)p.y);
            if (p.bubT > 0 && p.bub != null) u.c.TextOutlined(u.F10, p.bub, (int)p.x, (int)p.y - 60, p.bub == "..." ? Pal.ConcreteLight : Pal.White);
        }

        void DrawCop(Ui u, int x)
        {
            TopView.Shadow(u.c, x, COPY, 11);
            TopView.Blit(u.c, Art.Img("people/police-stand"), x, COPY - ((int)(t * 6)) % 2 * 2, 2);
            u.c.TextOutlined(u.F10, Lang.T("Trật tự đô thị"), x, COPY - 56, Pal.WallYLight);
            if (copCaught && copX < STALL + 140) u.c.TextOutlined(u.F12, "!", x, COPY - 72, Pal.RedLight);
        }

        void Meter(Ui u, int x, int y, string label, float v, Color32 col)
        {
            var c = u.c;
            c.Text(u.F10, label, x, y - 2, Pal.White);
            c.Fill(x + 50, y + 3, 82, 8, Pal.Outline);
            c.Fill(x + 51, y + 4, Mathf.RoundToInt(80 * Mathf.Clamp01(v / 100f)), 6, col);
        }
    }
}
