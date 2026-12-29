// Chuyện ngày lễ (PLAN_1.3.md phần C): bốn cảnh có nhân vật đi lại, lời thoại mở bằng khung Talk quen thuộc đè lên cảnh.
// Kịch bản viết như một dãy bước (IEnumerator): yield số giây để chờ, yield điều kiện để chờ tới khi đúng, Say/Ask thì tự chờ bấm xong.
//   Trung Thu: rước đèn với Bé Na · Halloween: rình ma với Chú Năm · Giáng Sinh: giao quà bí mật với Lan, chị Mai · Tết: đêm giao thừa.
// Game.HandleInput và Ui.Draw nhường phím, nhường chỗ cho hộp thoại khi minigame đang mở là FestScene.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class FestScene : IMinigame
    {
        const int SW = Ui.SW, SH = Ui.SH;
        readonly Game g;
        readonly int fest;
        readonly Action then;
        readonly IEnumerator run;
        float wait, t, dts;
        Func<bool> until;
        bool space, closing;
        float fade = 1, fadeTo;      // màn đen giữa hai cảnh
        public static bool auto;     // Shot.cs, kiểm tra: tự bấm qua các đoạn phải bấm đúng lúc

        class Act
        {
            public string kind; public float x, y, tx, ty, sp = 70, anim; public int dir = TopView.DOWN, face = -1; public string carry; public bool hide;
            public bool Moving => Mathf.Abs(x - tx) > 1 || Mathf.Abs(y - ty) > 1;
        }
        readonly List<Act> acts = new List<Act>();

        public const int SOLAR = 9; // 31/12 dương lịch (bản 2.0)
        public static string TitleOf(int f) => f == SOLAR ? Lang.T("Pháo bông đầu năm") : f == Season.TT ? Lang.T("Rước đèn với Bé Na") : f == Season.HW ? Lang.T("Con ma trên mái nhà") : f == Season.XM ? Lang.T("Quà bí mật ở chung cư") : Lang.T("Đêm giao thừa");

        public static void Play(Game g, int f, Action then = null) { g.ui.minigame = new FestScene(g, f, then); Sfx.Play("select"); }

        FestScene(Game g, int f, Action then)
        {
            this.g = g; fest = f; this.then = then;
            run = f == SOLAR ? SolarEve() : f == Season.TT ? MidAutumn() : f == Season.HW ? Ghost() : f == Season.XM ? Secret() : NewYearEve();
        }

        public void Key(int n) { if (n == -2 || n == -1 || n == 0) space = true; }

        // ---------- máy chạy kịch bản ----------
        void Step(float dt)
        {
            t += dt; dts = dt;
            fade = Mathf.MoveTowards(fade, fadeTo, dt * 2.5f);
            foreach (var a in acts)
            {
                if (!a.Moving) { a.anim = 0; continue; }
                a.anim += dt;
                var d = new Vector2(a.tx - a.x, a.ty - a.y);
                a.dir = TopView.Dir(d.x, d.y);
                var m = d.normalized * Mathf.Min(d.magnitude, a.sp * dt);
                a.x += m.x; a.y += m.y;
                if (!a.Moving && a.face >= 0) a.dir = a.face;
            }
            foreach (var s in sparks) { s.t += dt; s.vy += 34 * dt; s.x += s.vx * dt; s.y += s.vy * dt; s.vx *= 1 - .9f * dt; }
            sparks.RemoveAll(s => s.t > s.life);
            if (g.ui.modal != null || closing) return;
            if (wait > 0) { wait -= dt; return; }
            if (until != null) { if (!until()) return; until = null; }
            if (!run.MoveNext()) { closing = true; End(); return; }
            if (run.Current is float f) wait = f;
            else if (run.Current is Func<bool> u) until = u;
            space = false;
        }

        void End()
        {
            g.ui.minigame = null;
            g.fade = 1;
            then?.Invoke();
        }

        // Shot.cs: chạy nhanh qua n hộp thoại rồi dừng ở hộp kế tiếp (opt = luôn chọn dòng đầu), thêm vài giây cảnh
        public void Test(int n, float more)
        {
            auto = true;
            for (int i = 0; i < 40000 && n > 0 && g.ui.minigame == this; i++)
            {
                if (g.ui.modal != null) { var m = g.ui.modal; g.ui.modal = null; m.cb?.Invoke(0); n--; }
                Step(1 / 30f);
            }
            for (float s = 0; s < more && g.ui.minigame == this; s += 1 / 30f) { if (g.ui.modal != null && more > 50) { var m = g.ui.modal; g.ui.modal = null; m.cb?.Invoke(0); } Step(1 / 30f); }
            auto = false;
        }

        object Say(string face, string who, string text) { Life.Say(g, TitleOf(fest), face, who, text); return null; }
        object Tell(string text) => Say("shipper", "", text);
        int pick;
        object Ask(string face, string who, string text, params string[] ch)
        {
            var o = new (string, Action)[ch.Length];
            for (int i = 0; i < ch.Length; i++) { int k = i; o[i] = (ch[i], () => pick = k); }
            Life.Ask(g, TitleOf(fest), face, new[] { (who, text) }, o);
            return null;
        }
        Act Add(string kind, float x, float y, int dir = TopView.DOWN) { var a = new Act { kind = kind, x = x, y = y, tx = x, ty = y, dir = dir }; acts.Add(a); return a; }
        static void Go(Act a, float x, float y, int face = -1) { a.tx = x; a.ty = y; a.face = face; }
        Func<bool> Arrived(params Act[] l) => () => { foreach (var a in l) if (a.Moving) return false; return true; };
        Func<bool> Black() { fadeTo = 1; return () => fade >= 1; }
        Func<bool> Light() { fadeTo = 0; return () => fade <= 0; }

        // ---------- vẽ ----------
        Action<Canvas32> back, front; // phông nền; lớp đè lên người (đèn, hiệu ứng)
        string note;
        public void Draw(Ui u, float dt)
        {
            Step(dt);
            if (g.ui.minigame != this) return;
            var c = u.c;
            if (back != null) back(c); else c.Fill(0, 0, SW, SH, Pal.Outline);
            acts.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var a in acts) if (!a.hide) Person(c, a);
            front?.Invoke(c);
            if (lampsRoom) c.ShiftUp(62, Pal.Outline); // kéo phòng lên cho khung thoại khỏi che mâm cơm
            if (plain && RealTime.On) { rise = Mathf.MoveTowards(rise, g.ui.modal != null ? 82 : 0, dt * 280); if (rise >= 1) c.ShiftUp((int)rise, Pal.Outline); } // đêm Halloween: Đại Ca lòi mặt thì sân nhích lên khỏi khung thoại
            if (note != null && g.ui.modal == null)
            {
                int w = u.F10.Width(note) + 28;
                GridShop.Wood(c, SW / 2 - w / 2, 318, w, 24);
                c.TextOutlined(u.F10, note, SW / 2, 323, Pal.White);
            }
            if (fade > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.Outline, (byte)(255 * Mathf.Clamp01(fade))));
        }

        int camX; float rise;
        void Person(Canvas32 c, Act a)
        {
            int x = Mathf.RoundToInt(a.x) - camX, y = Mathf.RoundToInt(a.y);
            if (x < -40 || x > SW + 40) return;
            TopView.Person(c, a.kind, a.dir, a.Moving ? (int)(a.anim * 8) % 4 : 1, x, y);
            if (a.carry == null) return;
            var im = Art.Img(a.carry);
            int s = im.h > 20 ? 1 : 2, side = a.dir == TopView.LEFT ? -1 : 1;
            TopView.Blit(c, im, x + side * 20, y - 14 + (a.Moving ? (int)(a.anim * 8) % 2 : 0), s);
        }

        // phủ đêm, chừa quầng đèn; tính theo ô 2x2 cho cùng cỡ điểm với hình
        readonly List<(float x, float y, float r)> lamps = new List<(float, float, float)>();
        void Night(Canvas32 c, float dark)
        {
            for (int y = 0; y < SH; y += 2)
                for (int x = 0; x < SW; x += 2)
                {
                    float a = dark;
                    foreach (var l in lamps)
                    {
                        float dx = x - l.x, dy = (y - l.y) * 1.15f, q = (dx * dx + dy * dy) / (l.r * l.r);
                        if (q < 1) a = Mathf.Min(a, dark * q);
                    }
                    if (((x + y) >> 1 & 1) == 0) a += .04f;
                    a = Mathf.Min(dark, Mathf.Round(a * 14) / 14);
                    if (a > .02f) c.Fill(x, y, 2, 2, Pal.A(Pal.Night, (byte)(a * 255)));
                }
        }

        static void Spr(Canvas32 c, string p, float x, float y, int s = 2, bool flip = false) { if (Art.Has(p)) TopView.Blit(c, Art.Img(p), Mathf.RoundToInt(x), Mathf.RoundToInt(y), s, flip); }
        static void Glow(Canvas32 c, float x, float y, int r, Color32 col)
        {
            for (int j = -r; j <= r; j += 2) { int w = Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j)) / 2 * 2; c.Fill((int)x - w, (int)y + j, w * 2, 2, col); }
        }

        void Finish(string key, int skip)
        {
            g.story.done.Add("le_" + key);
            g.Skip(skip);
            Needs.Buff("vui");
            Sfx.Play("win");
        }
        static Friend Fr(string key) => Array.Find(Friends.All, x => x.key == key);

        // ================= Trung Thu: rước đèn =================
        const int ALLEY = 2240, GROUND = 214;
        static Img alley, yard, roofs;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { alley = null; yard = null; roofs = null; auto = false; }

        int candles;
        bool windOn; float windT; int windRes; // 0 đang chờ, 1 che kịp, 2 tắt
        IEnumerator MidAutumn()
        {
            if (alley == null) alley = TopView.Bake(ALLEY, SH, GROUND, SH, 5, 5, 1, false, 9);
            Act me = Add("shipper", 120, 306, TopView.RIGHT), na = Add("ped-bena", 178, 312, TopView.LEFT);
            float follow = 0;
            var door = new[] { 560f, 980f, 1400f, 1820f };
            back = c =>
            {
                follow = Mathf.Lerp(follow, Mathf.Clamp(me.x - 250, 0, ALLEY - SW), .08f);
                camX = Mathf.RoundToInt(follow) / 2 * 2;
                c.Blit(alley, camX, 0, SW, SH, 0, 0);
                for (int x = 60; x < ALLEY; x += 140)
                    if (x - camX > -60 && x - camX < SW + 60) Spr(c, x / 140 % 3 == 0 ? "fest/star-red" : x / 140 % 3 == 1 ? "fest/lantern-yellow" : "fest/lantern-red", x - camX, GROUND - 60 + Mathf.Sin(t * 1.4f + x) * 2);
            };
            front = c =>
            {
                lamps.Clear();
                for (int x = 60; x < ALLEY; x += 140) if (x - camX > -90 && x - camX < SW + 90) lamps.Add((x - camX, GROUND - 70, 66));
                float fl = windOn && windRes == 0 ? .55f + .3f * Mathf.Sin(t * 30) : 1;
                lamps.Add((na.x - camX + (na.dir == TopView.LEFT ? -20 : 20), na.y - 26, (70 + candles * 18) * fl));
                Night(c, .62f);
                for (int i = 0; i < 4; i++)
                {
                    int x = 22 + i * 18;
                    c.Fill(x - 4, 22, 8, 20, Pal.Outline); c.Fill(x - 2, 24, 4, 16, i < candles ? Pal.White : Pal.Asphalt);
                    if (i < candles) { int k = (int)(t * 8 + i) % 2; c.Fill(x - 2, 14 + k, 4, 8 - k, Pal.OrangeLight); c.Fill(x - 1, 18, 2, 4, Pal.WallYLight); }
                }
            };
            yield return Light();
            yield return Say("be-na", Lang.T("Bé Na"), Lang.T("Chú shipper ơi! Tối nay lớp con rước đèn mà mẹ con kẹt ca làm rồi. Mấy bạn đi hết trơn, còn mình con."));
            yield return Ask("be-na", Lang.T("Bé Na"), Lang.T("Con làm được cái đèn ông sao nè, mà chưa có nến. Chú dẫn con đi một vòng hẻm nha?"), Lang.T("Đi! Chú là đội trưởng"), Lang.T("Đi, mà đi chậm thôi nghen"));
            na.carry = "fest/star-yellow";
            yield return Say("be-na", Lang.T("Bé Na"), pick == 0 ? Lang.T("Dạ, đội trưởng! Con là đội phó. Đội mình có hai người à.") : Lang.T("Dạ, con đi chậm được mà. Con đi chậm nhất lớp luôn."));
            var who = new[]
            {
                (kind: "ped-batu", face: "ba-cu", name: Lang.T("Bà Tư"), say: Lang.T("Trời đất, đèn đẹp dữ! Hồi xưa bà cũng cầm đèn lon sữa bò đi hết xóm này đó đa. Nè, cho con ngọn nến.")),
                (kind: "ped-lan", face: "lan", name: "Lan", say: Lang.T("Để chị đọc câu này cho nghe: trăng tròn như cái bánh, mà bánh thì hết rồi. Hay hông? Thôi lấy cây nến đi.")),
                (kind: "ped-uncle", face: "chu-bay", name: Lang.T("Chú Bảy"), say: Lang.T("Tạp hóa hết sạch nến, mà đèn này phải có nến mới ra đèn. Chú để dành cây cuối cùng nè, không lấy tiền.")),
                (kind: "ped-chunam", face: "chu-nam", name: Lang.T("Chú Năm"), say: Lang.T("Đại Ca nhà chú thấy đèn tưởng trời sáng, gáy nãy giờ. Cầm cây nến này đi lẹ giùm chú, cho nó ngủ.")),
            };
            for (int i = 0; i < 4; i++)
            {
                Go(me, door[i] - 70, 306, TopView.RIGHT); Go(na, door[i] - 16, 312, TopView.UP);
                na.sp = me.sp = 92;
                if (i > 0) // giữa đường có gió
                {
                    float mid = (door[i - 1] + door[i]) / 2;
                    yield return (Func<bool>)(() => na.x > mid);
                    windOn = true; windT = 0; windRes = 0;
                    Go(me, me.x, me.y, TopView.RIGHT); Go(na, na.x, na.y, TopView.RIGHT);
                    note = Lang.T("Gió lùa! Bấm Space khi ngọn nến chao mạnh nhất");
                    Sfx.Play("skid", .25f, .5f);
                    yield return (Func<bool>)Gust;
                    note = null; windOn = false;
                    if (windRes == 1) { Sfx.Play("coin"); yield return Say("be-na", Lang.T("Bé Na"), i == 1 ? Lang.T("Chú che kịp rồi! Tay chú che gió hay ghê!") : i == 2 ? Lang.T("Không tắt! Đèn của đội mình lì thiệt.") : Lang.T("Suýt nữa! Con nín thở luôn đó chú.")); }
                    else
                    {
                        candles = Mathf.Max(0, candles - 1); Sfx.Play("lose", .5f);
                        yield return Say("be-na", Lang.T("Bé Na"), Lang.T("Tắt một cây rồi... Không sao, mấy cây kia vẫn sáng. Đi tiếp nha chú."));
                    }
                    Go(me, door[i] - 70, 306, TopView.RIGHT); Go(na, door[i] - 16, 312, TopView.UP);
                }
                yield return Arrived(me, na);
                var h = Add(who[i].kind, door[i], GROUND + 14); h.sp = 46;
                Go(h, door[i], GROUND + 46, TopView.DOWN);
                yield return Arrived(h);
                yield return Say(who[i].face, who[i].name, who[i].say);
                candles++; Sfx.Play("pick");
                yield return .6f;
                Go(h, door[i], GROUND + 14, TopView.DOWN);
            }
            Go(me, 2010, 306, TopView.RIGHT); Go(na, 2070, 312, TopView.LEFT);
            yield return Arrived(me, na);
            var mom = Add("ped-girl", 2230, 300, TopView.LEFT); mom.sp = 130; Go(mom, 2120, 306, TopView.LEFT);
            yield return Arrived(mom);
            yield return Say("me-be-na", Lang.T("Mẹ bé Na"), Lang.T("Na ơi! Mẹ xin về sớm được mười lăm phút... Trời, ai thắp cho con cái đèn sáng dữ vậy?"));
            yield return Say("be-na", Lang.T("Bé Na"), candles >= 4 ? Lang.T("Cả xóm đó mẹ! Bốn nhà bốn ngọn, không tắt cây nào. Mẹ ơi, đội con giờ có ba người rồi.") : Lang.T("Cả xóm đó mẹ! Gió thổi tắt bớt mà tụi con vẫn đi tới nơi. Mẹ ơi, đội con giờ có ba người rồi."));
            yield return Tell(Lang.T("Ba người đi nốt đoạn hẻm. Đèn ông sao lắc lư, bóng đổ lên tường to như ông sao thiệt."));
            yield return Black();
            Finish("tt", 45);
            Friends.Add(g, Fr("be_na"), 10, true);
            Season.AddTickets(2 + candles); Life.Soul(g, 5);
            g.ui.Toast(Lang.T("Bé Na +10 điểm thân thiết, +") + (2 + candles) + Lang.T(" vé hội chợ"));
        }

        bool Gust()
        {
            windT += dts;
            float k = Wind;
            if (auto) { windRes = 1; return true; }
            if (space) { windRes = k > .72f ? 1 : 2; space = false; return true; }
            if (windT > 4.2f) { windRes = 2; return true; }
            return false;
        }
        float Wind => Mathf.Abs(Mathf.Sin(windT * 1.9f));

        // ================= Halloween: rình ma =================
        float lightX = 320, ghostX, ghostHold; int seen; bool hunting, plain;
        IEnumerator Ghost()
        {
            if (yard == null)
            {
                yard = TopView.Bake(SW, SH, 236, SH, 5, 5, 1, false, 4);
                for (int i = 0; i < 4; i++) TopView.Stamp(yard, new[] { "tube-house-a", "shop-grocery", "tube-house-b", "tube-house-a-tile" }[i], 80 + i * 160, 236);
            }
            Act me = Add("shipper", 250, 330, TopView.RIGHT), nam = Add("ped-chunam", 306, 326, TopView.LEFT);
            ghostX = -60;
            float dirG = 1, scare = 0;
            back = c =>
            {
                c.Blit(yard, 0, 0);
                Spr(c, "fest/hw-pumpkins", 60, 262); Spr(c, "fest/hw-pumpkin", 560, 260);
                if (plain) return;
                if (hunting)
                {
                    scare -= Film.Dt;
                    ghostX += dirG * (60 + seen * 26) * Mathf.Min(.033f, Film.Dt) * (scare > 0 ? 2.2f : 1);
                    if (ghostX > 600) dirG = -1; if (ghostX < 40) dirG = 1;
                }
                Spr(c, "fest/hw-ghost", ghostX, 96 + Mathf.Sin(t * 5) * 3 + RoofY(ghostX), 2, dirG < 0);
            };
            front = c =>
            {
                lamps.Clear();
                if (hunting)
                {
                    float d = Mathf.Min(.033f, Film.Dt);
                    lightX = Mathf.Clamp(lightX + ((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0)) * 260 * d, 30, 610);
                    var mp = Inp.Mouse2; if (Inp.Click || mouseAim) { mouseAim = true; lightX = Mathf.MoveTowards(lightX, Mathf.Clamp(mp.x, 30, 610), 420 * d); }
                    lamps.Add((lightX, 84 + RoofY(lightX), 58));
                    for (int i = 0; i < 12; i++) { float k = i / 12f; lamps.Add((Mathf.Lerp(me.x + 14, lightX, k), Mathf.Lerp(292, 110, k), 9 + k * 26)); }
                }
                else if (plain) lamps.Add((320, 250, 190));
                lamps.Add((60, 244, 54)); lamps.Add((560, 246, 44)); lamps.Add((280, 300, 60));
                Night(c, plain ? .5f : .78f);
                if (!hunting) return;
                int bw = 160;
                GridShop.Wood(c, SW / 2 - bw / 2 - 10, 6, bw + 20, 24);
                c.Fill(SW / 2 - bw / 2, 13, bw, 10, Pal.Outline); c.Fill(SW / 2 - bw / 2 + 2, 15, (int)((bw - 4) * Mathf.Clamp01((seen + ghostHold / .7f) / 3f)), 6, Pal.WallYLight);
            };
            yield return Light();
            yield return Say("chu-nam", Lang.T("Chú Năm"), Lang.T("Nói nhỏ thôi. Ba đêm nay trên mái nhà chú có cái gì trắng toát, bay qua bay lại. Bà con đồn là ma."));
            yield return Ask("chu-nam", Lang.T("Chú Năm"), Lang.T("Chú đâu có sợ. Chú rủ con đi cùng là để... có người làm chứng thôi."), Lang.T("Để con rọi đèn cho"), Lang.T("Chú đứng sát con quá đó chú"));
            yield return Say("chu-nam", Lang.T("Chú Năm"), pick == 0 ? Lang.T("Được, con cầm đèn pin đi trước nha.") : Lang.T("Chú đứng sát vậy cho ấm. Đêm nay lạnh quá hà."));
            hunting = true; ghostX = 40;
            note = Lang.T("← → (hoặc chuột): rọi đèn, giữ ánh sáng trên con ma");
            for (seen = 0; seen < 3;)
            {
                yield return (Func<bool>)(() =>
                {
                    if (auto) return true;
                    bool on = Mathf.Abs(ghostX - lightX) < 40;
                    ghostHold = on ? ghostHold + dts : Mathf.Max(0, ghostHold - dts * .6f);
                    return ghostHold >= .7f;
                });
                seen++; ghostHold = 0; scare = .8f;
                dirG = lightX > 320 ? -1 : 1;
                Sfx.Play("cluck", .7f, 1 + seen * .1f);
                if (seen == 1) { note = null; yield return Say("chu-nam-sad", Lang.T("Chú Năm"), Lang.T("Thấy chưa! Thấy chưa! Mà khoan... con ma này sao nó kêu cục ta cục tác?")); note = Lang.T("Nó chạy nhanh hơn rồi, rọi tiếp!"); }
                if (seen == 2) { note = null; yield return Say("chu-nam", Lang.T("Chú Năm"), Lang.T("Ma gì mà có hai cái chân vàng khè vậy con?")); note = Lang.T("Lần cuối nè!"); }
            }
            note = null; hunting = false;
            Sfx.Play("crash", .5f); g.ui.Toast(Lang.T("Bịch!"));
            yield return Black();
            plain = true;
            var keep = back;
            back = c => { keep(c); Spr(c, "fest/hw-garland", 392, 330, 2); Spr(c, "anim/ga-nho/f0", 374, 326 - (int)(t * 4) % 2 * 2, 2, true); };
            Go(me, 250, 330, TopView.RIGHT); nam.x = nam.tx = 310; nam.dir = TopView.RIGHT;
            yield return Light();
            yield return Say("chu-nam", Lang.T("Chú Năm"), Lang.T("Đại Ca! Trời ơi là trời. Cái khăn trải bàn của thím mày, hèn chi ba bữa nay kiếm không ra."));
            yield return Tell(Lang.T("Đại Ca đứng giữa sân, mào dính sợi ren trắng."));
            yield return Ask("chu-nam", Lang.T("Chú Năm"), Lang.T("Con đừng kể ai nghe nha. Xóm này mà biết Đại Ca nhà chú đi hù ma, mất mặt nó lắm."), Lang.T("Dạ, con không thấy gì hết"), Lang.T("Đóng cửa bán vé coi ma đi chú"));
            yield return Say("chu-nam", Lang.T("Chú Năm"), pick == 0 ? Lang.T("Thằng này được. Nè, cầm bịch kẹo, hồi chiều chú mua để cúng... à để đãi con nít.") : Lang.T("Ê, ý hay. Vé người lớn hai chục, con nít mười ngàn nha."));
            yield return Black();
            Finish("hw", 60);
            Friends.Add(g, Fr("chu_nam_ga"), 10, true);
            Season.AddTickets(5); Life.Soul(g, 3);
            Bag.Put(g, Bag.Find("keo"), 3);
            g.ui.Toast(Lang.T("Chú Năm +10 điểm thân thiết, +5 vé hội chợ, 3 gói kẹo"));
        }
        bool mouseAim;
        static float RoofY(float x) => Mathf.Sin(x * .021f) * 10;

        // ================= Giáng Sinh: quà bí mật =================
        IEnumerator Secret()
        {
            string[] names = { Lang.T("Nhà 12A: ông Tám mê cờ"), Lang.T("Nhà 12B: cô giáo Hoa"), Lang.T("Nhà 12C: anh Phát mới có con") };
            string[] gift = { "fest/xm-gifts", "fest/xm-gifts2", "fest/xm-sack" };
            int opened = -1, cur = -1;
            float[] dx = { 110, 320, 530 };
            back = c => Hall(c, dx, opened);
            front = c =>
            {
                lamps.Clear(); lamps.Add((110, 150, 170)); lamps.Add((320, 150, 170)); lamps.Add((530, 150, 170)); lamps.Add((40, 260, 120));
                Night(c, .34f);
                if (cur >= 0 && g.ui.modal == null) Spr(c, gift[cur], 320, 90, 2);
            };
            Act me = Add("shipper", 250, 320, TopView.RIGHT), lan = Add("ped-lan", 320, 300, TopView.LEFT), mai = Add("ped-chimai", 372, 312, TopView.LEFT);
            yield return Light();
            yield return Say("chi-mai", Lang.T("Chị Mai"), Lang.T("Cả tầng chị chơi tặng quà bí mật, ai cũng bốc thăm một người. Mà ai cũng mắc cỡ, không ai chịu tự đi đưa."));
            yield return Say("lan", "Lan", Lang.T("Nên tụi này nghĩ ngay tới anh. Đi giao hàng mà không được nói người gửi là ai, có làm nổi hông?"));
            yield return Ask("chi-mai", Lang.T("Chị Mai"), Lang.T("Khổ cái là thang máy rung quá, rớt hết thẻ tên. Trên hộp chỉ còn mấy dòng ghi chú. Em đoán giùm chị hộp nào nhà nào nha."), Lang.T("Để em, nghề của em mà"), Lang.T("Đoán sai có bị một sao hông chị?"));
            yield return Say("lan", "Lan", pick == 0 ? Lang.T("Nghe chưa, dân chuyên nghiệp đó.") : Lang.T("Sai thì tui chê anh hết tuần luôn đó."));
            Go(lan, 60, 316, TopView.RIGHT); Go(mai, 30, 330, TopView.RIGHT); Go(me, 320, 316, TopView.UP);
            yield return Arrived(me, lan, mai);
            var clue = new[]
            {
                (Lang.T("Hộp thứ nhất ghi: \"Uống chậm thôi, nóng. Tách in hình con tốt đã qua sông.\""), 0),
                (Lang.T("Hộp thứ hai nhẹ hều, ghi: \"Cho người thức ba giờ sáng mỗi đêm mà vẫn cười. Nó nhỏ nhưng ồn lắm hả?\""), 2),
                (Lang.T("Hộp thứ ba nặng tay, ghi: \"Bốn mươi ba cây bút đỏ. Em biết chị chấm hết trong một tháng.\""), 1),
            };
            var thanks = new[]
            {
                (face: "ong-cu", who: Lang.T("Ông Tám"), say: Lang.T("Con tốt qua sông! Chà, đứa nào biết ý ghê. Vô làm ván không con?")),
                (face: "khach-nu", who: Lang.T("Cô Hoa"), say: Lang.T("Bút đỏ hả? Trời ơi, học trò cũ của chị ở tầng này phải không? Thôi, chị không hỏi.")),
                (face: "khach-nam", who: Lang.T("Anh Phát"), say: Lang.T("Suỵt... nó mới ngủ. Ủa, nút tai hả? Cảm ơn người ta giùm anh. Nói nhỏ thôi nha.")),
            };
            int right = 0;
            for (int i = 0; i < 3; i++)
            {
                cur = i;
                yield return Tell(clue[i].Item1);
                for (int tries = 0; ; tries++)
                {
                    yield return Ask("shipper", Lang.T("Mình"), Lang.T("Hộp này đưa nhà nào đây ta?"), names);
                    int k = auto ? clue[i].Item2 : pick;
                    Go(me, dx[k], 262, TopView.UP);
                    yield return Arrived(me);
                    yield return .25f;
                    Sfx.Play("toast");
                    opened = k;
                    yield return .5f;
                    if (k == clue[i].Item2)
                    {
                        if (tries == 0) right++;
                        cur = -1;
                        yield return Say(thanks[k].face, thanks[k].who, thanks[k].say);
                        Sfx.Play("pick"); opened = -1;
                        break;
                    }
                    yield return Say(thanks[k].face, thanks[k].who, k == 0 ? Lang.T("Đâu phải của ông. Ông đọc ghi chú mà ông cũng thấy hổng giống ông.") : k == 1 ? Lang.T("Chắc nhầm nhà rồi em ơi. Mà hộp dễ thương ghê.") : Lang.T("Suỵt! Không phải của anh, đi nhẹ giùm, cháu mới ngủ."));
                    opened = -1;
                    Go(me, 320, 316, TopView.UP);
                    yield return Arrived(me);
                }
                Go(me, 320, 316, TopView.LEFT);
                yield return Arrived(me);
            }
            Go(lan, 250, 312, TopView.RIGHT); Go(mai, 210, 326, TopView.RIGHT);
            yield return Arrived(lan, mai);
            yield return Say("chi-mai", Lang.T("Chị Mai"), right == 3 ? Lang.T("Ba hộp trúng cả ba! Mà khoan, còn hộp này nữa nè. Không có ghi chú gì hết.") : Lang.T("Xong hết rồi! Mà khoan, còn hộp này nữa nè. Không có ghi chú gì hết."));
            yield return Ask("shipper", Lang.T("Mình"), Lang.T("Vậy đưa cho ai bây giờ?"), Lang.T("Lật đáy hộp coi thử"), Lang.T("Lắc lắc coi"));
            yield return Tell(Lang.T("Dưới đáy hộp có dòng chữ nhỏ xíu: \"Cho người sáng nào cũng mang đồ tới cho người khác. Từ cả tầng 12.\""));
            yield return Say("lan", "Lan", Lang.T("Ngó tụi này làm gì. Quà bí mật mà, ai biết đâu."));
            yield return Say("chi-mai", Lang.T("Chị Mai"), Lang.T("Mở đi em. Đôi găng tay đó, thằng Phát chọn, cô Hoa gói. Chị thì... góp ý màu."));
            yield return Black();
            Finish("xm", 60);
            Friends.Add(g, Fr("lan_nguoi_yeu"), 8, true); Friends.Add(g, Fr("chi_mai_chung_cu"), 8, true);
            Season.AddTickets(3 + right); Life.Soul(g, 5); Life.Pay(g, 100000);
            g.ui.Toast(Lang.T("Lan, chị Mai +8 điểm thân thiết, 100k lì xì nhét trong găng tay, +") + (3 + right) + Lang.T(" vé hội chợ"));
        }

        static readonly Color32 HWall = new Color32(0xe2, 0xc9, 0x9c, 255), HWallD = new Color32(0xc6, 0xa6, 0x78, 255), HBase = new Color32(0x9a, 0x5c, 0x46, 255),
            Door1 = new Color32(0x4a, 0x7a, 0x8c, 255), Door2 = new Color32(0x36, 0x5c, 0x70, 255), FA = new Color32(0xd9, 0xcf, 0xbe, 255), FB = new Color32(0xc4, 0xb6, 0xa4, 255);
        void Hall(Canvas32 c, float[] dx, int opened)
        {
            c.Fill(0, 0, SW, 226, HWall);
            for (int x = 0; x < SW; x += 32) c.Fill(x, 0, 2, 200, HWallD);
            c.Fill(0, 0, SW, 26, HWallD); c.Fill(0, 26, SW, 2, Pal.Outline);
            c.Fill(0, 204, SW, 22, HBase); c.Fill(0, 202, SW, 2, Pal.Outline); c.Fill(0, 226, SW, 2, Pal.Outline);
            for (int y = 228; y < SH; y += 32)
                for (int x = 0; x < SW; x += 32) { c.Fill(x, y, 32, 32, ((x + y - 228) / 32 & 1) == 0 ? FA : FB); c.Fill(x, y, 32, 2, Pal.A(Pal.White, 60)); }
            for (int i = 0; i < 3; i++)
            {
                int x = (int)dx[i];
                c.Fill(x - 38, 96, 76, 132, Pal.Outline); c.Fill(x - 36, 98, 72, 130, HBase);
                c.Fill(x - 30, 104, 60, 124, Pal.Outline);
                if (opened == i) { c.Fill(x - 28, 106, 56, 122, new Color32(0xf6, 0xd9, 0x8c, 255)); c.Fill(x - 28, 106, 10, 122, Door2); }
                else
                {
                    c.Fill(x - 28, 106, 56, 122, Door1); c.Fill(x - 22, 114, 44, 46, Door2); c.Fill(x - 22, 170, 44, 50, Door2); c.Fill(x - 20, 116, 40, 2, Door1);
                    c.Fill(x + 16, 164, 6, 6, Pal.WallY);
                    Spr(c, "fest/xm-wreath", x, 156);
                }
                c.Fill(x - 16, 78, 32, 14, Pal.Outline); c.Fill(x - 14, 80, 28, 10, Pal.White);
                c.Text(Art.F10, "12" + (char)('A' + i), x, 77, Pal.Outline, 1);
            }
            for (int i = 0; i < 5; i++) Spr(c, "fest/xm-string", 64 + i * 128, 56);
            Spr(c, "fest/xm-tree", 215, 250); Spr(c, "fest/xm-tree2", 425, 250); Spr(c, "fest/xm-gifts2", 605, 262);
        }

        // ================= Tết: đêm giao thừa =================
        class Spark { public float x, y, vx, vy, t, life; public Color32 col; }
        readonly List<Spark> sparks = new List<Spark>();
        static readonly Color32[] FireCol = { new Color32(0xff, 0xd2, 0x4a, 255), new Color32(0xff, 0x6a, 0x5a, 255), new Color32(0x7a, 0xe0, 0xc8, 255), new Color32(0xf2, 0x9a, 0xc0, 255), new Color32(0x9a, 0xc0, 0xff, 255), new Color32(0xff, 0xff, 0xff, 255) };
        void Fire()
        {
            float x = Random.Range(60f, 580f), y = Random.Range(34f, 92f), v = Random.Range(40f, 72f);
            var a = FireCol[Random.Range(0, FireCol.Length)]; var b = FireCol[Random.Range(0, FireCol.Length)];
            int n = Random.Range(22, 34);
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 2; k++)
                {
                    float an = i * Mathf.PI * 2 / n, s = v * (k == 0 ? 1 : .55f);
                    sparks.Add(new Spark { x = x, y = y, vx = Mathf.Cos(an) * s, vy = Mathf.Sin(an) * s - 8, life = Random.Range(1.1f, 1.7f), col = k == 0 ? a : b });
                }
            Sfx.Play("boom", .5f, Random.Range(.8f, 1.2f));
        }

        IEnumerator NewYearEve()
        {
            var guests = Friends_();
            back = c => HomeScene.PaintRoom(c, 20.5f, guests.Count > 0 || diNga ? 1 : 0);
            Act me = Add("shipper", 320, 250, TopView.DOWN);
            lampsRoom = true;
            front = c => { lamps.Clear(); lamps.Add((320, 190, 250)); Night(c, .38f); Table(c); };
            yield return Light();
            yield return Tell(Lang.T("Ba mươi Tết. Chạy ráng thêm mấy đơn, tới lúc ngó lại thì chuyến xe cuối về quê đã chạy từ ba giờ chiều."));
            yield return Say("shipper-sad", Lang.T("Má (gọi điện)"), Lang.T("Không về được hả con? Ừ... không sao. Má nấu nồi thịt kho rồi, để tủ lạnh, mùng mấy về cũng còn. Ráng ăn uống nghen."));
            yield return Tell(Lang.T("Cúp máy. Phòng trọ im re. Ngoài kia nhà nào cũng sáng đèn, có tiếng ai hát karaoke lạc tông."));
            yield return .8f;
            Sfx.Play("toast"); yield return .25f; Sfx.Play("toast");
            yield return Tell(Lang.T("Cốc cốc cốc."));
            float[,] seat = { { 238, 236 }, { 402, 236 }, { 226, 272 }, { 414, 272 }, { 270, 292 } };
            if (guests.Count == 0)
            {
                var nga = Come("ped-dinga", 392, 244, TopView.LEFT);
                Go(me, 290, 250, TopView.RIGHT);
                yield return Arrived(nga, me);
                yield return Say("di-nga", Lang.T("Dì Nga"), Lang.T("Dì coi camera thấy phòng con còn sáng đèn. Giao thừa mà ngồi một mình vậy con?"));
                diNga = true; Sfx.Play("pick");
                yield return Say("di-nga", Lang.T("Dì Nga"), Lang.T("Bánh chưng dì gói, hơi méo, mà ngon. Dì cũng có một mình à, cho dì ngồi ké tới lúc bắn pháo hoa."));
                yield return Ask("di-nga", Lang.T("Dì Nga"), Lang.T("Mà nè, năm nay xóm này ai cũng nhắc con đó. Ghé nhà người ta chơi nhiều vô, sang năm khỏi ngồi một mình."), Lang.T("Dạ, năm sau con rủ cả xóm"), Lang.T("Có dì là vui rồi"));
                yield return Say("di-nga", Lang.T("Dì Nga"), pick == 0 ? Lang.T("Ừ, rủ đi. Mà nhớ dọn phòng trước, dì nói thiệt.") : Lang.T("Nói nghe mát ruột. Tiền trọ tháng sau vẫn vậy nghen."));
            }
            else
            {
                Go(me, 320, 226, TopView.DOWN);
                for (int i = 0; i < guests.Count; i++)
                {
                    var f = guests[i];
                    var a = Come(KindOf(f.key), seat[i, 0], seat[i, 1], seat[i, 0] < 320 ? TopView.RIGHT : TopView.LEFT);
                    yield return Arrived(a);
                    yield return Say(f.face, f.name, EveLine(f.key, i == 0));
                    dishes.Add("d-" + f.fav); Sfx.Play("pick");
                    yield return .3f;
                }
                var nga = Come("ped-dinga", 352, 298, TopView.UP);
                yield return Arrived(nga);
                yield return Say("di-nga", Lang.T("Dì Nga"), guests.Count >= 4 ? Lang.T("Ồn gì mà ồn dữ vậy? Phòng này cho thuê một người, tính ra nay bảy mạng. Thôi, xích ra cho dì để cái bánh chưng.") : Lang.T("Dì nghe tiếng cười mà tưởng nhầm phòng. Xích ra cho dì để cái bánh chưng coi."));
                diNga = true; Sfx.Play("pick");
                if (guests.Count >= 3) yield return Say(guests[1].face, guests[1].name, Lang.T("Bàn này hết chỗ để chén luôn rồi. Ai để chân lên giường tui coi như không thấy nha."));
                yield return Ask(guests[0].face, guests[0].name, Lang.T("Nói một câu đi chớ, chủ nhà!"), Lang.T("Con tưởng năm nay ăn Tết một mình"), Lang.T("Ăn lẹ đi, nguội hết bây giờ!"));
                yield return Tell(pick == 0 ? Lang.T("Không ai nói gì một lúc. Rồi ai đó gắp cho bạn miếng to nhất.") : Lang.T("Cả phòng cười ồ. Tiếng chén đũa át luôn cái loa karaoke hàng xóm."));
            }
            yield return Black();
            // lên sân thượng coi pháo hoa
            if (roofs == null) roofs = Roof();
            acts.Clear(); dishes.Clear(); diNga = false; lampsRoom = false;
            back = c => c.Blit(roofs, 0, 0);
            float flash = 0, next = 0; bool shooting = false; int count = -1;
            front = c =>
            {
                if (shooting && (next -= Film.Dt) <= 0) { next = Random.Range(.35f, .9f); Fire(); flash = .25f; }
                flash -= Film.Dt;
                foreach (var s in sparks)
                {
                    float k = s.t / s.life;
                    if (k > .75f && (int)(s.t * 20) % 2 == 0) continue;
                    var col = k > .6f ? (Color32)Color32.Lerp(s.col, Pal.Night, (k - .6f) * 1.5f) : s.col;
                    c.Fill((int)s.x / 2 * 2, (int)s.y / 2 * 2, 2, 2, col);
                    c.Fill((int)(s.x - s.vx * .05f) / 2 * 2, (int)(s.y - s.vy * .05f) / 2 * 2, 2, 2, Pal.A(col, 130));
                }
                if (flash > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.WallYLight, 18));
                if (count > 0) c.TextOutlined(Art.F24, count.ToString(), SW / 2, 60, Pal.WallYLight);
            };
            var line = new List<string> { "shipper", "ped-dinga" };
            foreach (var f in guests) line.Insert(line.Count / 2 + (line.Count & 1), KindOf(f.key));
            for (int i = 0; i < line.Count; i++) Add(line[i], 320 + (i - (line.Count - 1) / 2f) * 48, 238 + (i & 1) * 6, TopView.UP);
            yield return Light();
            yield return .5f;
            for (count = 5; count > 0; count--) { Sfx.Play("click", 1, .8f); yield return .7f; }
            shooting = true; Sfx.Play("win");
            yield return 3.2f;
            yield return Tell(Lang.T("Giao thừa. Cả thành phố sáng lên một lượt, tiếng nổ dội qua mấy dãy nhà tới tận tầng thượng này."));
            yield return Ask("shipper", Lang.T("Mình"), Lang.T("Năm mới, ước gì đây ta?"), Lang.T("Ước đường khô, đèn xanh, khách ở nhà"), Lang.T("Ước sang năm vẫn đủ từng này người"), Lang.T("Ước trúng số"));
            int wish = pick;
            yield return Say(guests.Count > 0 ? guests[guests.Count - 1].face : "di-nga", guests.Count > 0 ? guests[guests.Count - 1].name : Lang.T("Dì Nga"),
                wish == 0 ? Lang.T("Ước vậy mà cũng nói ra! Nói ra là hổng linh nữa đâu.") : wish == 1 ? Lang.T("Vậy thì khỏi ước. Sang năm ai không tới thì qua tận nhà lôi.") : Lang.T("Trúng thì chia nha. Cả sân thượng này nghe thấy hết rồi đó."));
            yield return 2.2f;
            yield return Say("di-nga", Lang.T("Dì Nga"), Lang.T("Năm mới bình an nghen cả nhà!"));
            yield return 1.6f;
            yield return Black();
            // quà: tiền mừng tuổi, no bụng, một phần bánh chưng để dành, thân thiết
            foreach (var f in guests) Friends.Add(g, f, 4, true);
            int lixi = 50000 + 30000 * guests.Count;
            Life.Pay(g, lixi); Life.Soul(g, 5); Life.Add("giaothua_khach", guests.Count);
            Needs.full = 100; Needs.Heal(20); Needs.Buff("vui");
            Kitchen.StoreDish(g, "banh-chung", 2, 2); Kitchen.known.Add("banh-chung");
            if (wish == 2 && !Web.On) Bag.Put(g, Bag.Find("lotto"), 1);
            if (g.Hour < 24.1f) g.dayT = (24.1f - Game.START_H) / (Game.END_H - Game.START_H) * Game.DAY_LEN;
            g.ui.Toast(Lang.T("Lì xì ") + Data.K(lixi) + Lang.T(", no bụng, có 2 phần bánh chưng. Khuya rồi, ngủ thôi!"));
            Sfx.Play("win");
        }

        // ================= 31/12 dương lịch: coi pháo bông trên sân thượng với mấy khách đã quen (bản 2.0) =================
        static string RoofLine(string k) =>
            k == "sau" ? Lang.T("Hồi xưa muốn coi phải đạp xe ra tận bến. Giờ già rồi, leo mấy bậc thang cũng coi được.")
            : k == "ut" ? Lang.T("Cô có luộc bịch đậu phộng nè, chuyền tay nhau ăn đi.")
            : k == "duy" ? Lang.T("Em có đem đàn mà lạnh tay quá. Coi xong em đàn cho nghe.")
            : k == "long" ? Lang.T("Tui mới tắt app đó. Đêm nay khỏi chạy.")
            : k == "thao" ? Lang.T("Chị bỏ dở cái báo cáo chạy qua nè. Mai tính.")
            : k == "my" ? Lang.T("Mấy con mèo chui gầm giường hết rồi, tội ghê.")
            : k == "phuc" ? Lang.T("Để anh canh máy cho. Lát pháo bông nổ thì mọi người cười tươi nha.")
            : k == "rau" ? Lang.T("Đứng trên này gió mát y như ngoài bến sông.")
            : k == "coba" ? Lang.T("Cô bán hết xấp vé rồi mới qua đó.")
            : k == "tit" ? Lang.T("Anh ơi cõng em với, em hổng thấy gì hết!")
            : k == "tu" ? Lang.T("Anh giao xong chuyến chót là chạy thẳng qua đây.")
            : k == "leu" ? Lang.T("Trên hồ coi trăng, dưới này coi pháo bông. Vậy là vui rồi.")
            : k == "batu" ? Lang.T("Leo thang mệt quá. Đứa nào kéo giùm bà cái ghế coi.")
            : k == "bena" ? Lang.T("Chú ơi chừng nào nổ? Con bịt tai sẵn rồi nè.")
            : k == "lan" ? Lang.T("Tui đang viết dở, ra coi pháo bông chút rồi vô viết tiếp.")
            : k == "nam" ? Lang.T("Đại Ca nhà chú mà nghe nổ là nó gáy tới sáng cho coi.")
            : k == "mai" ? Lang.T("Chị tắt máy tính rồi, đêm nay không đụng tới việc nữa.") : null;

        IEnumerator SolarEve()
        {
            if (roofs == null) roofs = Roof();
            var met = new List<Guest>();
            foreach (var x in Guests.All) if (x.N > 0 && RoofLine(x.key) != null) met.Add(x);
            met.Sort((a, b) => b.N - a.N);
            if (met.Count > 6) met.RemoveRange(6, met.Count - 6);
            int year = Season.SolarYear, count = -1; bool shooting = false, snap = false; float flash = 0, next = 0;
            back = c => c.Blit(roofs, 0, 0);
            front = c =>
            {
                if (shooting && (next -= Film.Dt) <= 0) { next = Random.Range(.3f, .7f); Fire(); flash = .25f; }
                flash -= Film.Dt;
                foreach (var s in sparks)
                {
                    float k = s.t / s.life;
                    if (k > .75f && (int)(s.t * 20) % 2 == 0) continue;
                    var col = k > .6f ? (Color32)Color32.Lerp(s.col, Pal.Night, (k - .6f) * 1.5f) : s.col;
                    c.Fill((int)s.x / 2 * 2, (int)s.y / 2 * 2, 2, 2, col);
                    c.Fill((int)(s.x - s.vx * .05f) / 2 * 2, (int)(s.y - s.vy * .05f) / 2 * 2, 2, 2, Pal.A(col, 130));
                }
                if (flash > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.WallYLight, 18));
                if (count > 0) c.TextOutlined(Art.F24, count.ToString(), SW / 2, 60, Pal.WallYLight);
                if (snap) { snap = false; Photo.Keep(g, c, Lang.T("Giao thừa ") + year + Lang.T(" · sân thượng nhà trọ")); }
            };
            // mình đứng giữa, Dì Nga kế bên, khách đứng dạt ra hai bên
            var line = new List<string> { "shipper", "ped-dinga" };
            foreach (var x in met) line.Insert((line.Count & 1) == 0 ? 0 : line.Count, x.kind);
            for (int i = 0; i < line.Count; i++) Add(line[i], 320 + (i - (line.Count - 1) / 2f) * 48, 238 + (i & 1) * 6, TopView.UP);
            yield return Light();
            yield return Say("di-nga", Lang.T("Dì Nga"), met.Count >= 3 ? Lang.T("Đứng sát vô cho đỡ gió. Mà bớt nhảy nghen, sập sân thượng là dì bắt đền cả xóm.") : met.Count > 0 ? Lang.T("Chỗ này coi rõ nhất xóm đó. Đứng sát vô cho đỡ gió.") : Lang.T("Có hai dì cháu mình hà. Chỗ này coi rõ nhất xóm đó con."));
            for (int i = 0; i < Mathf.Min(2, met.Count); i++) yield return Say(met[i].face, met[i].name, RoofLine(met[i].key));
            for (count = 5; count > 0; count--) { Sfx.Play("click", 1, .8f); yield return .7f; }
            shooting = true; Sfx.Play("win");
            yield return 2.4f;
            for (int i = 0; i < 5; i++) Fire(); // nổ một loạt rồi mới bấm máy, cho tấm hình có pháo bông
            yield return .55f;
            snap = true;
            yield return 1.2f;
            yield return Tell(Lang.T("Pháo bông nổ đỏ cả mặt sông. Ngoài cảng mấy chiếc tàu kéo còi một lượt."));
            yield return Ask("di-nga", Lang.T("Dì Nga"), Lang.T("Vậy là qua năm ") + year + Lang.T(" rồi. Năm nay con tính sao?"), Lang.T("Con chạy chậm lại chút"), Lang.T("Con ghé chơi với bà con nhiều hơn"), Lang.T("Con vẫn vậy thôi dì"));
            yield return Say("di-nga", Lang.T("Dì Nga"), pick == 0 ? Lang.T("Ừ, chạy chậm chút. Về tới nhà là được.") : pick == 1 ? Lang.T("Nhớ ghé thiệt nghen, đừng có hứa lèo.") : Lang.T("Vậy cũng được. Thấy con vậy là dì yên bụng."));
            yield return 1.5f;
            if (met.Count > 0) { var m = met[met.Count - 1]; yield return Say(m.face, m.name, Lang.T("Chúc mừng năm mới nghen cả nhà!")); }
            else yield return Say("di-nga", Lang.T("Dì Nga"), Lang.T("Năm mới bình an nghen con!"));
            yield return 1.4f;
            yield return Black();
            Life.Set("rf", year); Life.Soul(g, 5);
            foreach (var x in met) Life.Add("gp:" + x.key);
        }

        readonly List<string> dishes = new List<string>();
        bool diNga, lampsRoom;
        static List<Friend> Friends_() { var l = new List<Friend>(); foreach (var f in Friends.All) if (f.Known && f.Hearts >= 2) l.Add(f); return l; }
        Act Come(string kind, float x, float y, int face) { var a = Add(kind, 331, 316, TopView.UP); a.sp = 90; Go(a, x, y, face); return a; }
        static string KindOf(string k) => k == "ba_tu" ? "ped-batu" : k == "be_na" ? "ped-bena" : k == "lan_nguoi_yeu" ? "ped-lan" : k == "chu_nam_ga" ? "ped-chunam" : "ped-chimai";
        static string EveLine(string k, bool first) =>
            k == "ba_tu" ? Lang.T("Thằng Hiếu nhà bà tối nay trực, bà nấu phở mà không ai ăn. Bưng qua đây cho nó có tụ, được hông con?")
            : k == "be_na" ? Lang.T("Chú ơi con tới nè! Mẹ chở con qua, mẹ đi gửi xe. Cơm chiên này con tự đập trứng đó, có miếng vỏ thì chú đừng nói.")
            : k == "lan_nguoi_yeu" ? Lang.T("Tui tính ở nhà mà đói quá nên mang đồ qua. Tôm rang me nè, tui ăn hết một nửa dọc đường rồi.")
            : k == "chu_nam_ga" ? (first ? Lang.T("Chú đi ngang thấy đèn sáng. Nồi canh chua này cá miệt vườn gửi lên, một mình chú ăn sao hết.") : Lang.T("Ủa đông dữ! Chú tưởng có mình chú nhớ tới mày chớ. Canh chua cá đây, né ra coi chừng phỏng."))
            : Lang.T("Canh khổ qua nha em, ăn cho cái khổ nó qua. Chị nấu một nồi, deadline để mai tính.");

        // mâm giữa phòng: chiếu, các món đem tới
        void Table(Canvas32 c)
        {
            if (!lampsRoom || dishes.Count == 0 && !diNga) return;
            int x = 320, y = 262;
            for (int j = -16; j <= 16; j += 2) { int w = Mathf.RoundToInt(Mathf.Sqrt(1 - j * j / 272f) * 58) / 2 * 2; c.Fill(x - w - 2, y + j, w * 2 + 4, 2, Pal.Outline); if (Mathf.Abs(j) < 15) c.Fill(x - w, y + j, w * 2, 2, j < -8 ? Pal.MetalLight : Pal.ConcreteLight); }
            for (int i = 0; i < dishes.Count; i++) Icons.DrawBig(g.ui, dishes[i], x - 56 + i * 17 + (dishes.Count < 4 ? 20 : 0), y - 24 + (i & 1) * 7, 1);
            if (diNga) Icons.DrawBig(g.ui, "d-banh-chung", x + (dishes.Count == 0 ? -16 : 20), y - 20, 1);
        }

        // trời đêm, nhà cửa dưới chân, lan can sân thượng
        static Img Roof()
        {
            var bg = new Img(SW, SH);
            Color32 top = new Color32(0x10, 0x12, 0x32, 255), low = new Color32(0x3c, 0x2c, 0x5a, 255);
            for (int y = 0; y < SH; y++)
                for (int x = 0; x < SW; x++) bg.px[y * SW + x] = Color32.Lerp(top, low, Mathf.Round(y / 260f * 10) / 10);
            var r = new System.Random(8);
            for (int i = 0; i < 90; i++) { int x = r.Next(SW / 2) * 2, y = r.Next(80) * 2; for (int j = 0; j < 4; j++) bg.px[(y + j / 2) * SW + x + j % 2] = i % 4 == 0 ? Pal.White : new Color32(0x8a, 0x88, 0xb8, 255); }
            string[] n = { "lz-house-2", "tube-house-a", "lz-store-3", "tube-house-b", "lz-house-1", "tube-house-a-tile", "lz-store-9", "tube-house-b-tile" };
            for (int i = 0, x = 20; x < SW + 60; i++) { if (Art.Has("buildings/" + n[i % n.Length])) { TopView.Stamp(bg, n[i % n.Length], x, 318 + (i * 37 % 4) * 12); x += Art.Img("buildings/" + n[i % n.Length]).w * 2 - 4; } else x += 60; }
            // nhà ở xa nên tối lại, chừa vài ô cửa sáng
            for (int y = 0; y < SH; y++)
                for (int x = 0; x < SW; x++)
                {
                    var p = bg.px[y * SW + x];
                    if (y > 90 && (p.r + p.g + p.b > 250 || p.b < p.r)) bg.px[y * SW + x] = new Color32((byte)(p.r * 2 / 5 + 8), (byte)(p.g * 2 / 5 + 8), (byte)(p.b * 2 / 5 + 34), 255);
                }
            Color32 a = new Color32(0x6e, 0x5c, 0x66, 255), b = new Color32(0x62, 0x50, 0x5c, 255), rail = new Color32(0x94, 0x7c, 0x80, 255);
            for (int y = 196; y < SH; y++)
                for (int x = 0; x < SW; x++) bg.px[y * SW + x] = y < 198 ? Pal.Outline : y < 206 ? rail : y < 208 ? Pal.Outline : ((x / 32 + (y - 208) / 32) & 1) == 0 ? a : b;
            return bg;
        }
    }
}
