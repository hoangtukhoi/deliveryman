// Xe của người chơi: vật lý chuyển từ prototype, chọn frame nghiêng / phanh / đứng chờ / ngã xe.
// Va chạm có 2 mức (ASSETS "Nhịp va chạm"): thường = rung + lắc ±15 độ; mạnh (lực >= 130) = cảnh ngã xe ~1.2 giây.
using UnityEngine;

namespace Shipper
{
    public class Player
    {
        public float x, y, a = -Mathf.PI / 2, vx, vy, sp, fuel = 100;
        public bool brk;
        public float bumpCd, hitCd, wallCd, shake;
        public float hold; // đứng yên một lúc (bị kéo vô bàn tiệc, chờ chiết xăng)
        // xuống xe đi bộ (phím F): xe dựng lại ở (bx, by) hướng ba, tới gần bấm F để lên lại.
        // Đi bộ thì sp = 0 (với các hệ thống khác là đang đứng), tốc độ đi bộ riêng ở walkSp.
        public bool onFoot;
        public bool fishing; // đang câu ngoài phố (Fishing.cs WorldFish): đứng yên, người vẽ trên lớp giao diện
        public bool boat; // bản 1.7b: đang chèo thuyền trên Hồ Trăng Rằm (M7.cs lái, người đứng yên trên thuyền)
        public float bx, by, ba;
        float walkSp, walkT;
        int inX = -1;
        bool inPud;

        const float StrongHit = 130f;
        float omega, prevA, stillT, wobble, animT, exhaustT, skidT, lastSp;
        float crashT = -1, fallT = -1;
        bool crashFlip;
        int whistleKey = -1;
        float stallT, stallCd, sprayT; // chết máy khi lội nước sâu
        float whistleT;

        readonly SpriteRenderer sr, fallSr, bikeSr;
        Sprite[] walkUp, walkDown, walkSide, idleUp, idleDown, idleSide, rowSide;
        Sprite bikeEmpty;
        Sprite[] fallen;
        // bộ thường và bộ áo mưa (mặc khi đã mua "Bạt + áo mưa" và trời đang mưa)
        // xe máy LimeZu 8 hướng (Moto): chạy, dừng thở nhún, đổ xe; null = bộ cũ xoay theo góc
        Sprite[] mRide, mIdle, mCrash, mEmpty;
        Sprite[][] mNormal, mCoat;

        public bool Crashing => crashT >= 0;
        /// <summary>cất hình mình với xe đi (Treo.cs vẽ riêng). Xe dựng sẵn chỗ khác thì để yên</summary>
        public void An(bool an) => sr.forceRenderingOff = fallSr.forceRenderingOff = an;
        public Sprite XeTrong(float goc) => mEmpty[mEmpty.Length == 8 ? Moto.Dir(goc) : 0];
        public float Kmh => Mathf.Abs(sp) * .32f;

        public Player(Transform parent, float x, float y)
        {
            this.x = x; this.y = y; prevA = a;
            LoadSprites();
            sr = Art.SR("Player", mRide[0], x, y, 0, parent);
            fallSr = Art.SR("PlayerFallen", fallen[0], x, y, 0, parent);
            fallSr.gameObject.SetActive(false);
            bikeSr = Art.SR("ParkedBike", bikeEmpty, x, y, 0, parent);
            bikeSr.gameObject.SetActive(false);
        }

        static Sprite[] Walk(string n, int cnt = 4)
        {
            if (cnt != 4 && !Art.Has("anim/" + n + "/f0")) return null;
            var a = new Sprite[cnt];
            for (int i = 0; i < cnt; i++)
            {
                string p = "anim/" + n + "/f" + i;
                var t = Art.Tex(p);
                a[i] = Art.Spr(p, Art.Anchor(t.width / 2, t.height - 2, t.width, t.height));
            }
            return a;
        }

        void LoadSprites()
        {
            string b = Upgrades.BikeArt;
            if (!Art.Has("anim/" + b + "-moto")) b = "shipper-bike";
            string k = DoiMa.Masked ? "shipperbn" : "shipper", back = DoiMa.Masked ? "" : "-cycle"; // bản 1.7: đội mặt nạ bí ngô trên đồi
            walkUp = Walk(k + "-walk" + back); walkDown = Walk(k + "-walk-down"); walkSide = Walk(k + "-walk-side");
            idleUp = Walk(k + "-idle" + back, 6) ?? new[] { walkUp[1] };
            idleDown = Walk(k + "-idle-down", 6) ?? new[] { walkDown[1] };
            idleSide = Walk(k + "-idle-side", 6) ?? new[] { walkSide[1] };
            rowSide = RealTime.On ? Walk("shipper-row", 6) : null; // đứng sau lái chèo thuyền (art/src/make_dang_v22.py)
            { var ft = Art.Tex("anim/shipper-fallen/sheet"); int fs = ft.height; fallen = Art.Sheet("anim/shipper-fallen/sheet", fs, fs, fs / 2, fs / 2); }
            string mb = "anim/" + b + "-moto";
            bool bn = DoiMa.Masked && Moto.Load(mb + "-bn") != null; // đội mặt nạ bí ngô cả lúc chạy xe (make_moto_limezu.py)
            mNormal = new[] { Moto.Load(mb + (bn ? "-bn" : "")), Moto.Load(mb + (bn ? "-bn-idle" : "-idle")), Moto.Load(mb + "-crash") };
            mCoat = !bn && Moto.Load(mb + "-coat") != null ? new[] { Moto.Load(mb + "-coat"), Moto.Load(mb + "-coat-idle"), mNormal[2] } : mNormal;
            mEmpty = Moto.Load(mb + "-empty");
            mRide = mNormal[0]; mIdle = mNormal[1]; mCrash = mNormal[2];
            bikeEmpty = mEmpty[0];
        }

        // đổi quần áo (shop quần áo) hoặc đổi xe (gara): nạp lại bộ hình
        public void Reskin()
        {
            LoadSprites();
            sr.sprite = mRide[0];
            if (bikeSr != null) bikeSr.sprite = bikeEmpty;
        }

        // chèo thuyền: 6 khung một nhịp, người nhích tới mấy điểm theo mái chèo; rowT do M7 cộng lúc thuyền đang chạy
        public float rowT; public int RowK => (int)(rowT * 4.5f) % 6; public static int Reach(int k) => k == 2 || k == 3 ? 2 : k == 1 || k == 4 ? 1 : 0;
        /// <summary>bản giờ thật: xuống xe đi bộ thì không có đèn pha, không có còi</summary>
        public bool NoBike => onFoot && RealTime.On;
        public bool NearBike => onFoot && (x - bx) * (x - bx) + (y - by) * (y - by) < 24 * 24;

        // phím F: xuống xe / lên xe. Trả về lỗi (null nếu được).
        public string ToggleBike()
        {
            var g = Game.I;
            if (Crashing || hold > 0) return Lang.T("Chưa xuống được");
            if (boat) return Lang.T("Đang ở trên xuồng, chèo vô cầu ván cập bờ đã");
            if (!onFoot)
            {
                if (Mathf.Abs(sp) > 8) return Lang.T("Dừng xe lại đã rồi mới xuống");
                if (g.inc.Chasing) return Lang.T("Đang rượt mà, xuống sao kịp!");
                bx = x; by = y; ba = a;
                onFoot = true;
                sp = vx = vy = 0; brk = false;
                // bước xuống bên hông xe, chỗ nào trống thì đứng
                float lx = Mathf.Sin(a), ly = -Mathf.Cos(a);
                foreach (var k in new[] { 12f, -12f, 0f })
                    if (!g.world.HitsAt(bx + lx * k, by + ly * k, 3)) { x = bx + lx * k; y = by + ly * k; break; }
                Sfx.Play("click");
                return null;
            }
            if (!NearBike) return Lang.T("Xe đang dựng chỗ khác, đi bộ lại gần xe (chấm xanh trên bản đồ) rồi bấm F");
            ParkMount();
            Sfx.Play("select");
            return null;
        }

        // lên lại xe đang dựng (hoặc dắt xe theo khi sang map khác / ngày mới)
        public void ParkMount()
        {
            if (!onFoot) return;
            x = bx; y = by; a = ba;
            onFoot = false;
            sp = vx = vy = walkSp = 0;
        }

        void WalkUpdate(float dt)
        {
            var g = Game.I;
            var w = g.world;
            float ix = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), iy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            float m = Mathf.Sqrt(ix * ix + iy * iy);
            sp = 0; brk = false;
            if (m < .1f || boat || fishing) { walkSp = vx = vy = 0; return; }
            ix /= m; iy /= m;
            a = Mathf.Atan2(iy, ix);
            walkSp = 44 * Needs.SpeedMul * (1 - .55f * g.flood.Depth(x, y));
            vx = ix * walkSp; vy = iy * walkSp;
            float nx = x + vx * dt, ny = y + vy * dt;
            if (!w.HitsAt(nx, y, 3.5f)) x = nx;
            if (!w.HitsAt(x, ny, 3.5f)) y = ny;
            // xe cộ chạy ngang: bị đẩy ra, lỡ va thì đau
            foreach (var v in g.traffic.list)
            {
                var p = v.Pos;
                bool hz = v.dir % 2 == 0;
                float hx = (hz ? v.L / 2 : v.Wd / 2) + 4, hy = (hz ? v.Wd / 2 : v.L / 2) + 4;
                float dx = x - p.x, dy = y - p.y;
                if (Mathf.Abs(dx) > hx || Mathf.Abs(dy) > hy) continue;
                if (hx - Mathf.Abs(dx) < hy - Mathf.Abs(dy)) x = p.x + Mathf.Sign(dx == 0 ? 1 : dx) * hx; else y = p.y + Mathf.Sign(dy == 0 ? 1 : dy) * hy;
                if (hitCd <= 0 && v.sp > 20)
                {
                    hitCd = 1.5f; shake = .15f;
                    if (Needs.On) Needs.Hurt(2);
                    g.ui.Float(x, y - 24, Lang.T("Ui da!"), Pal.RedLight);
                    g.ui.Toast(Lang.T("Đi bộ giữa đường bị xe quẹt! Đi trên lề cho an toàn."));
                    v.stopT = 1;
                }
            }
        }

        static float Ang(float d) => Mathf.Atan2(Mathf.Sin(d), Mathf.Cos(d));

        public void Update(float dt)
        {
            var g = Game.I;
            var w = g.world;
            bumpCd -= dt; hitCd -= dt; wallCd -= dt;
            shake = Mathf.Max(0, shake - dt);
            wobble = Mathf.Max(0, wobble - dt);
            if (whistleT > 0 && (whistleT -= dt) <= 0) w.Whistle(whistleKey, false);
            if (Crashing) { UpdateCrash(dt); return; }
            if (onFoot) { WalkUpdate(dt); return; }

            if (hold > 0)
            {
                hold -= dt;
                sp = vx = vy = 0; brk = false;
                return;
            }

            byte tile = w.TileAt(x, y);
            bool up = Inp.Held(K.Up), dn = Inp.Held(K.Down), hb = Inp.Held(K.Brake);
            int steer = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0);
            float max = tile == World.RD ? 100 : tile == World.AL ? 73 : tile == World.SW || tile == World.PZ || tile == World.YD ? 57 : tile == World.GS ? 47 : 40;
            max *= Upgrades.SpeedMul * g.inc.ChaseBoost * Needs.SpeedMul;
            // ngập: chậm theo độ sâu, nước bắn, hàng ướt, chạy nhanh chỗ sâu dễ chết máy
            float depth = g.flood.Depth(x, y);
            stallCd -= dt;
            if (depth > 0)
            {
                max *= 1 - .6f * depth;
                g.orders.Soak(dt * depth * 2.5f);
                if (Mathf.Abs(sp) > 15 && (sprayT -= dt) <= 0) { sprayT = .14f; g.fx.Spawn(g.fx.Splash, x - Mathf.Cos(a) * 10, y - Mathf.Sin(a) * 10); }
                if (stallT <= 0 && stallCd <= 0 && depth > .5f && Mathf.Abs(sp) > 40 && Random.value < dt * .7f)
                {
                    stallT = 2.5f; stallCd = 6; sp *= .3f; shake = .2f;
                    Sfx.Play("splash");
                    g.ui.Float(x, y - 22, Lang.T("Chết máy!"), Pal.RedLight);
                    g.ui.Toast(Lang.T("Xe chết máy vì lội nước nhanh quá! Đợi đề lại..."));
                }
            }
            if (stallT > 0)
            {
                max = 0;
                if ((stallT -= dt) <= 0) g.ui.Float(x, y - 22, Lang.T("Đề được rồi!"), Pal.TealLight);
            }
            if (fuel <= 0) max = 20;
            max = Mathf.Min(max, g.inc.SpeedCap(x, y));
            bool slowing = false;
            float wantA = float.NaN;

            if (g.easy)
            {
                float ix = steer, iy = (dn ? 1 : 0) - (up ? 1 : 0);
                float mag = Mathf.Min(1, Mathf.Sqrt(ix * ix + iy * iy));
                if (mag > .25f)
                {
                    wantA = Mathf.Atan2(iy, ix);
                    float d = Ang(wantA - a), rate = sp < 25 ? 7.5f : 4.6f;
                    a += Mathf.Clamp(d, -rate * dt, rate * dt);
                    if (Mathf.Abs(d) < 1.7f) sp += 90 * Upgrades.AccelMul * Needs.AccelMul * mag * dt;
                    else { sp -= Mathf.Min(Mathf.Max(sp, 0), 300 * dt); slowing = sp > 2; }
                }
                else sp -= Mathf.Sign(sp) * Mathf.Min(Mathf.Abs(sp), 75 * dt);
            }
            else
            {
                if (up) sp += (sp < 0 ? 200 : 90 * Upgrades.AccelMul * Needs.AccelMul) * dt;
                else if (dn) sp -= (sp > 5 ? 280 : 70) * dt;
                else sp -= Mathf.Sign(sp) * Mathf.Min(Mathf.Abs(sp), 55 * dt);
                a += steer * 2.6f * Mathf.Clamp01(Mathf.Abs(sp) / 37) * (sp >= 0 ? 1 : -1) * (hb ? 1.25f : 1) * dt;
                slowing = dn && sp > 2;
            }
            float wet = g.weather.rain;
            if (hb) sp -= Mathf.Sign(sp) * Mathf.Min(Mathf.Abs(sp), 380 * (1 - .35f * wet) * dt);
            if (sp > max) sp = Mathf.Max(max, sp - 150 * dt);
            if (stallT > 0 && sp < 0) sp = 0;
            if (sp < -30) sp = -30;

            // tự nắn thẳng theo đường khi không bẻ lái
            bool straight = g.easy ? float.IsNaN(wantA) || Mathf.Abs(Mathf.Sin(2 * wantA)) < .05f : steer == 0;
            if (!hb && (tile == World.RD || tile == World.AL) && straight)
            {
                float c = Mathf.Round(a / (Mathf.PI / 2)) * (Mathf.PI / 2), d = Ang(c - a);
                if (Mathf.Abs(d) < .22f) a += d * Mathf.Min(1, dt * 6);
            }

            float fx = Mathf.Cos(a), fy = Mathf.Sin(a), k = Mathf.Min(1, (hb ? 3.5f : 11) * (inPud ? .55f : 1) * (1 - .5f * wet) * dt); // mưa: bám đường kém, trượt dài
            vx += (fx * sp - vx) * k;
            vy += (fy * sp - vy) * k;
            if (hb && !brk && sp > 120) Sfx.Play("skid", .6f);
            if (hb && !brk && sp > 70) g.story.Jolt();
            brk = hb || slowing;
            if (brk && sp > 53) g.orders.Damage("brake", dt * (hb ? 40 : 18));

            float nx = x + vx * dt, ny = y + vy * dt;
            if (!w.HitsWorld(nx, y, a)) x = nx;
            else
            {
                float s = Slide(nx, y, true);
                if (!float.IsNaN(s) && Mathf.Abs(vx) > Mathf.Abs(vy)) { x = nx; y += s * .5f; }
                else Wall(Mathf.Abs(vx), true, fx, fy);
            }
            if (!w.HitsWorld(x, ny, a)) y = ny;
            else
            {
                float s = Slide(x, ny, false);
                if (!float.IsNaN(s) && Mathf.Abs(vy) > Mathf.Abs(vx)) { y = ny; x += s * .5f; }
                else Wall(Mathf.Abs(vy), false, fx, fy);
            }
            if (w.HitsWorld(x, y, a))
            {
                var outs = new[] { new Vector2(0, -3), new Vector2(0, 3), new Vector2(-3, 0), new Vector2(3, 0) };
                foreach (var o in outs)
                    if (!w.HitsWorld(x + o.x, y + o.y, a)) { x += o.x; y += o.y; break; }
            }
            fuel = Mathf.Max(0, fuel - Mathf.Abs(sp) * dt * .0045f * Upgrades.FuelMul);

            // ổ gà, vũng nước
            if (Mathf.Abs(sp) > 20 && bumpCd <= 0)
                foreach (var h in w.holes)
                    if (Dist(h.x, h.y) < h.r + 3)
                    {
                        sp *= .72f; shake = .18f; bumpCd = .7f;
                        g.orders.Damage("bump", 10);
                        g.story.Jolt();
                        g.ui.Float(x, y - 20, Lang.T("Ổ gà!"), Pal.White);
                        break;
                    }
            bool inP = false;
            foreach (var p in w.puddles) if (Dist(p.x, p.y) < p.r * (1 + g.weather.rain * .8f) + 2) { inP = true; break; }
            if (inP)
            {
                sp *= 1 - .9f * dt;
                if (!inPud && Mathf.Abs(sp) > 33)
                {
                    g.ui.Float(x, y - 20, Lang.T("Ào!"), Pal.Glass);
                    g.orders.Damage("bump", 3);
                    g.fx.Spawn(g.fx.Splash, x, y);
                }
            }
            inPud = inP;

            // đụng xe khác
            if (!Film.On) foreach (var v in g.traffic.list)
            {
                var p = v.Pos;
                bool hz = v.dir % 2 == 0;
                float hx = hz ? v.L / 2 : v.Wd / 2, hy = hz ? v.Wd / 2 : v.L / 2;
                if (Mathf.Abs(p.x - x) > hx + 20 || Mathf.Abs(p.y - y) > hy + 20) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    float cx = x + fx * 8 * s, cy = y + fy * 8 * s;
                    float qx = Mathf.Clamp(cx, p.x - hx, p.x + hx), qy = Mathf.Clamp(cy, p.y - hy, p.y + hy);
                    float dx = cx - qx, dy = cy - qy, d2 = dx * dx + dy * dy;
                    if (d2 >= 36) continue;
                    float d = Mathf.Sqrt(d2);
                    if (d < .01f) { dx = -fx; dy = -fy; d = 1; }
                    float push = 6 - d;
                    x += dx / d * push; y += dy / d * push;
                    // xe kia lao vô mình (chạm ở mũi xe nó, nó chạy nhanh hơn mình): lỗi của nó, mình không mất gì
                    var vd = Traffic.DV[v.dir];
                    if ((x - p.x) * vd.x + (y - p.y) * vd.y > v.L / 2 - 5 && v.sp > 8 && Mathf.Abs(sp) < v.sp)
                    {
                        if (hitCd <= 0)
                        {
                            string[] sorry = { Lang.T("Xin lỗi em, anh không để ý!"), Lang.T("Trời, xin lỗi bạn nha!"), Lang.T("Chết, xin lỗi, có sao hông?") };
                            g.ui.Say(p.x, p.y - 16, sorry[Random.Range(0, sorry.Length)]); wobble = .2f; hitCd = 1.5f;
                        }
                        v.stopT = Mathf.Max(v.stopT, 1.2f); v.sp = 0;
                        break;
                    }
                    // PLAN_HUONG_MOI.md "Giao thông" mục 1: quẹt nhẹ (dưới 75) không phạt: chậm lại, câu thoại cho vui, không trừ danh tiếng, không hư hàng
                    if (hitCd <= 0 && Mathf.Abs(sp) > 24 && Mathf.Abs(sp) <= SCRAPE)
                    {
                        string[] lines = { Lang.T("Á, xin lỗi anh!"), Lang.T("Sượt nhẹ thôi, hai bên cười trừ."), Lang.T("Quẹt kiếng chút xíu, không sao."), Lang.T("Chú kia: \"Từ từ thôi con!\"") };
                        if (wallCd <= 0) { g.ui.Float(x, y - 30, lines[Random.Range(0, lines.Length)], Pal.White); wallCd = 2.5f; }
                        wobble = .2f; sp *= .7f; vx *= .7f; vy *= .7f;
                        v.stopT = Mathf.Max(v.stopT, .4f);
                        hitCd = .8f;
                    }
                    else if (hitCd <= 0 && Mathf.Abs(sp) > SCRAPE)
                    {
                        Crash((Mathf.Abs(sp) * 1.5f + v.sp * .5f) * (g.inc.Chasing ? .6f : 1), // đang rượt cướp: gồng xe, chỉ loạng choạng chứ không ngã
                             "", qx, qy);
                        g.ui.Toast(v.kind == "bus" ? Lang.T("Quẹt trúng xe buýt! Tài xế chửi một tràng.")
                            : v.kind == "ambulance" ? Lang.T("Quẹt trúng xe cứu thương! Người ta đang đi cấp cứu đó!")
                            : v.kind == "fire" ? Lang.T("Đụng xe cứu hoả! Mấy anh lính cứu hoả trợn mắt.")
                            : v.kind == "bike" || v.kind == "rival" ? Lang.T("Va quẹt xe máy, hai bên liếc nhau")
                            : Lang.T("Đụng xe! Phải xin lỗi rối rít."));
                        if (!g.inc.Chasing) g.rep = Mathf.Clamp(g.rep - 2, 0, 100);
                        v.stopT = 1.5f;
                        hitCd = 1.2f;
                    }
                    if (hitCd > .9f) { sp *= .5f; vx *= .5f; vy *= .5f; }
                    break;
                }
            }

            // vượt đèn đỏ
            bool ew = Mathf.Abs(fx) > Mathf.Abs(fy);
            float mx = ((x % World.BP) + World.BP) % World.BP, my = ((y % World.BP) + World.BP) % World.BP;
            int kk = Mathf.FloorToInt(x / World.BP), jj = Mathf.FloorToInt(y / World.BP);
            int key = mx < 64 && my < 64 ? World.Key(kk, jj) : -1;
            if (key >= 0 && key != inX && Mathf.Abs(sp) > 17 && w.LightAt(kk, jj, ew, g.clock) == 'r')
            {
                if (Race.On) { Race.RedLight(g); if (w.police.ContainsKey(key)) { var pp = Ui.PosOf(w.police[key]); g.ui.Say(pp.x, pp.y - 30, Lang.T("Tuýt! Đua thì đua, đèn đỏ phải dừng!")); w.Whistle(key, true); Sfx.Play("whistle"); whistleKey = key; whistleT = 2.5f; } }
                else if (g.inc.Chasing) { if (w.police.ContainsKey(key)) { var pp = Ui.PosOf(w.police[key]); g.ui.Say(pp.x, pp.y - 30, Lang.T("Rượt lẹ đi em!")); } }
                else if (w.police.ContainsKey(key))
                {
                    int ask = Spots.Fine(200000), fine = Debt.Charge(g, ask);
                    g.dayS.fines += fine;
                    g.rep = Mathf.Clamp(g.rep - (fine < ask ? 6 : 3), 0, 100);
                    var cop = Ui.PosOf(w.police[key]);
                    g.ui.Say(cop.x, cop.y - 30, fine < ask ? Lang.T("Nợ ngập đầu rồi hả? Thu ") + Data.K(fine) + "!" : Lang.T("Tuýt! Vượt đèn đỏ, phạt ") + Data.K(fine) + "!");
                    if (fine < ask) g.ui.Toast(Lang.T("Bị nhắc tên trên loa phường."));
                    g.ui.Float(x, y - 24, "-" + Data.K(fine), Pal.RedLight);
                    w.Whistle(key, true);
                    Sfx.Play("whistle");
                    whistleKey = key; whistleT = 2.5f;
                }
                else g.ui.Toast(Lang.T("Vượt đèn đỏ... may mà không có CSGT"));
            }
            inX = key;

            // khói xe khi rồ ga, vệt phanh khi phanh gấp
            if (sp > 4 && sp > lastSp + .2f && (exhaustT -= dt) <= 0)
            {
                g.fx.Spawn(g.fx.Exhaust, x - fx * 20, y - fy * 20, a);
                exhaustT = .3f;
            }
            if (hb && Mathf.Abs(sp) > 40 && (skidT -= dt) <= 0)
            {
                g.fx.Spawn(g.fx.Skid, x - fx * 8, y - fy * 8, a);
                skidT = .1f;
            }
            lastSp = sp;
        }

        float Dist(float px, float py) => Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));

        float Slide(float px, float py, bool alongX)
        {
            foreach (var o in new[] { 3f, -3f, 6f, -6f })
                if (!Game.I.world.HitsWorld(alongX ? px : px + o, alongX ? py + o : py, a)) return o;
            return float.NaN;
        }

        void Wall(float imp, bool axisX, float fx, float fy)
        {
            if (imp > SCRAPE) Crash(imp * 1.5f, Lang.T("Rầm! Tông vô nhà dân"), x + fx * 14, y + fy * 14); // dưới 75: chỉ dội lại, không tính tai nạn
            if (axisX) vx *= imp > 47 ? -.2f : 0; else vy *= imp > 47 ? -.2f : 0;
            sp *= imp > 47 ? .4f : .85f;
        }

        const float SCRAPE = 75; // nhanh hơn mức này mới tính là đâm (trừ danh tiếng, hư hàng)

        public void Crash(float imp, string msg, float px, float py)
        {
            var g = Game.I;
            if (onFoot) { shake = .15f; return; } // đang đi bộ: chỉ giật mình
            shake = Mathf.Min(.45f, imp / 300);
            g.orders.Damage("crash", imp * .14f);
            if (imp > 40) Sfx.Play("crash", Mathf.Clamp01(imp / 200f) + .3f, Random.Range(.9f, 1.1f));
            if (msg != "" && wallCd <= 0) { g.ui.Toast(msg); wallCd = 2.5f; }
            g.fx.Spawn(g.fx.Impact, px, py);
            if (imp >= StrongHit && !Crashing)
            {
                if (Needs.On) { Needs.Hurt(4); g.ui.Float(x, y - 34, Lang.T("-4 sức khỏe"), Pal.RedLight); }
                crashT = 0; fallT = -1;
                crashFlip = omega > 0;
                sp = 0;
            }
            else wobble = .35f;
        }

        // Cảnh ngã: xe trượt (f0-f1), đổ (f2), người văng sang trái rồi ngồi dậy, ôm mũ, đứng lên.
        void UpdateCrash(float dt)
        {
            var w = Game.I.world;
            crashT += dt;
            float k = Mathf.Max(0, 1 - 5 * dt);
            vx *= k; vy *= k;
            if (!w.HitsWorld(x + vx * dt, y, a)) x += vx * dt;
            if (!w.HitsWorld(x, y + vy * dt, a)) y += vy * dt;
            if (crashT >= .12f && fallT < 0) fallT = 0;
            if (fallT >= 0)
            {
                fallT += dt;
                bool any = Inp.Held(K.Up) || Inp.Held(K.Down) || Inp.Held(K.Left) || Inp.Held(K.Right) || Inp.Held(K.Brake);
                if (any && fallT > .32f && fallT < .77f) fallT = .77f; // bấm phím thì bỏ qua đoạn ôm mũ
                if (fallT >= 1.02f)
                {
                    crashT = -1; fallT = -1;
                    sp = 0; vx = 0; vy = 0;
                    hitCd = 1f;
                }
            }
        }

        // Cập nhật hình ảnh mỗi frame (kể cả lúc tạm dừng).
        public void Sync(float dt, bool running)
        {
            { var ms = Upgrades.Tarp && Game.I.weather.Raining ? mCoat : mNormal; mRide = ms[0]; mIdle = ms[1]; mCrash = ms[2]; }
            if (running && dt > 0)
            {
                omega = Mathf.Lerp(omega, Ang(a - prevA) / dt, Mathf.Min(1, dt * 10));
                animT += dt;
            }
            prevA = a;
            if (onFoot)
            {
                bikeSr.gameObject.SetActive(true);
                bikeSr.sprite = mEmpty[Moto.Dir(ba)];
                bikeSr.transform.localPosition = Art.W(bx, by);
                bikeSr.transform.localRotation = Quaternion.identity;
                bikeSr.sortingOrder = Art.Sort(by);
                fallSr.gameObject.SetActive(false);
                sr.transform.localPosition = Art.W(x, y);
                sr.transform.localRotation = Quaternion.identity;
                sr.sortingOrder = Art.Sort(y) + (boat ? 3 : 1);
                sr.enabled = !fishing;
                if (running && walkSp > 1) walkT += dt;
                int f = walkSp > 1 ? (int)(walkT * 8) % 4 : 1;
                float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                bool side = Mathf.Abs(cx) > Mathf.Abs(cy) + .1f;
                if (walkSp > 1) sr.sprite = (side ? walkSide : cy < 0 ? walkUp : walkDown)[f];
                else { var id = side ? idleSide : cy < 0 ? idleUp : idleDown; sr.sprite = id[Art.IdleF(id.Length)]; } // đứng thở nhún
                sr.flipX = side && cx < 0;
                if (boat && rowSide != null) { sr.sprite = rowSide[RowK]; sr.flipX = cx < 0; sr.transform.localPosition = Art.W(x + (cx < 0 ? 13 : -13), y); }
                return;
            }
            bikeSr.gameObject.SetActive(false);
            sr.transform.localPosition = Art.W(x, y);
            sr.sortingOrder = Art.Sort(y);
            float wob = wobble > 0 ? 15f * Mathf.Sin(wobble * 40f) * (wobble / .35f) : 0f;
            SyncMoto(dt, running, wob);
        }

        // xe máy LimeZu: chọn hình theo hướng (8 hướng), không xoay; va quẹt thì lắc nhẹ
        void SyncMoto(float dt, bool running, float wob)
        {
            int d = Moto.Dir(a);
            sr.flipX = false;
            sr.transform.localRotation = Quaternion.Euler(0, 0, wob * .5f);
            if (Crashing)
            {
                int f = crashT < .06f ? 0 : crashT < .12f ? 1 : crashT < .19f ? 2 : 3;
                sr.sprite = mCrash[d * 4 + f];
                if (fallT >= 0)
                {
                    fallSr.gameObject.SetActive(true);
                    int ff = fallT < .2f ? 0 : fallT < .32f ? 1 : fallT < .77f ? 2 : 3;
                    fallSr.sprite = fallen[ff];
                    fallSr.flipX = crashFlip;
                    float side = crashFlip ? -1 : 1, off = 8 + 12 * Mathf.Clamp01(fallT / .2f);
                    float lx = Mathf.Sin(a) * side, ly = -Mathf.Cos(a) * side;
                    fallSr.transform.localPosition = Art.W(x + lx * off, y + ly * off);
                    fallSr.transform.localRotation = Quaternion.identity;
                    fallSr.sortingOrder = Art.Sort(y) + 2;
                }
                return;
            }
            fallSr.gameObject.SetActive(false);
            if (Mathf.Abs(sp) < 2 && !brk)
            {
                if (running) stillT += dt;
                sr.sprite = stillT > 1 ? mIdle[d * 6 + Art.IdleF(6)] : mRide[d]; // dừng lâu: người lái thở nhún
                return;
            }
            stillT = 0;
            sr.sprite = mRide[d];
        }
    }
}
