// Câu cá bản mới (PLAN_CAU_CA.md, chốt với Gemini 2026-12-19): 3 chỗ câu, sổ cá 20 loại, cá hiếm có "ngày cá về".
//  - Chỗ câu: Bãi Sông Lau (SongLau.cs), bờ biển Biển Hạnh Phúc và đầu cầu ván Hồ Trăng Rằm (WorldFish bên dưới).
//  - Đứng ở chỗ câu thì chạm BẤT KỲ ĐÂU (hoặc E) là quăng / giật; di chuyển là thu cần. Không có minigame căng dây.
//  - Người câu: thân LimeZu (art/src/make_fishing.py), cần và dây vẽ bằng code từ điểm tay từng khung, cong khi cá kéo.
//  - Hình cá: art/final/fish/<mã>.png (tự vẽ theo style đã chốt: bảng màu LimeZu, viền màu viền nhân vật LimeZu).
//  - Lưu trong Life: "fish:<mã>" số con, "fishcm:<mã>" con dài nhất, "fish_spot:<chỗ>" đã thưởng đủ chỗ, "fish_all".
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class FishDef
    {
        public string id, name, spot, how;
        public int rare;            // 0 thường, 1 vừa, 2 hiếm, 3 rất hiếm (ngày cá về / đêm rằm)
        public int w;               // trọng số khi bốc
        public int cm0, cm1;
        public Func<Game, bool> ok; // điều kiện giờ, mưa...
        public string bag;          // món bỏ vào túi (null: thả lại)
        public bool day, moon;      // chỉ vào ngày cá về / chỉ đêm rằm
    }

    public static class FishBook
    {
        public const string RIVER = "song", SEA = "bien", LAKE = "ho";
        static float H(Game g) => ((g.Hour % 24f) + 24f) % 24f;
        static bool Day(Game g) { float h = H(g); return h >= 6 && h < 18; }
        static bool Night(Game g) => !Day(g);
        static bool Between(Game g, float a, float b) { float h = H(g); return a < b ? h >= a && h < b : h >= a || h < b; }
        static bool Rain(Game g) => g.weather != null && g.weather.Raining;

        public static FishDef[] All => _All.V;
        static readonly Tr<FishDef[]> _All = new Tr<FishDef[]>(() => new[]
        {
            // sông
            new FishDef { id = "ca-ro", name = Lang.T("Cá rô đồng"), spot = RIVER, how = Lang.T("Sông, lúc nào cũng có"), w = 30, cm0 = 8, cm1 = 20, ok = g => true, bag = "ca-ro" },
            new FishDef { id = "ca-tra", name = Lang.T("Cá tra"), spot = RIVER, how = Lang.T("Sông, ban ngày"), w = 22, cm0 = 25, cm1 = 70, ok = Day, bag = "ca-tra" },
            new FishDef { id = "ca-tre", name = Lang.T("Cá trê"), spot = RIVER, how = Lang.T("Sông, ban đêm"), w = 22, cm0 = 20, cm1 = 45, ok = Night, bag = "ca-tre" },
            new FishDef { id = "ca-loc", name = Lang.T("Cá lóc"), spot = RIVER, how = Lang.T("Sông, phải có cần máy"), rare = 1, w = 14, cm0 = 30, cm1 = 80, ok = g => true, bag = "ca-loc" },
            new FishDef { id = "tom-cang", name = Lang.T("Tôm càng xanh"), spot = RIVER, how = Lang.T("Sông, sáng sớm 5–10 giờ"), rare = 1, w = 18, cm0 = 12, cm1 = 30, ok = g => Between(g, 5, 10), bag = "tom-cang" },
            new FishDef { id = "ca-bong", name = Lang.T("Cá bống tượng"), spot = RIVER, how = Lang.T("Sông, chiều tối 16–20 giờ"), rare = 2, w = 7, cm0 = 15, cm1 = 40, ok = g => Between(g, 16, 20), bag = "ca-bong" },
            new FishDef { id = "luon", name = Lang.T("Lươn"), spot = RIVER, how = Lang.T("Sông, lúc trời mưa"), rare = 2, w = 8, cm0 = 30, cm1 = 70, ok = Rain, bag = "luon" },
            new FishDef { id = "chep-vang", name = Lang.T("Cá chép vàng"), spot = RIVER, how = Lang.T("Sông, chỉ vào ngày cá về"), rare = 3, cm0 = 30, cm1 = 60, ok = g => true, bag = "chep-vang", day = true },
            // biển
            new FishDef { id = "ca-nuc", name = Lang.T("Cá nục"), spot = SEA, how = Lang.T("Biển, lúc nào cũng có"), w = 30, cm0 = 12, cm1 = 25, ok = g => true, bag = "ca-nuc" },
            new FishDef { id = "ca-hong", name = Lang.T("Cá hồng"), spot = SEA, how = Lang.T("Biển, ban ngày"), w = 22, cm0 = 20, cm1 = 50, ok = Day, bag = "ca-hong" },
            new FishDef { id = "cua-bien", name = Lang.T("Cua biển"), spot = SEA, how = Lang.T("Biển, ban đêm"), rare = 1, w = 18, cm0 = 10, cm1 = 22, ok = Night, bag = "cua-bien" },
            new FishDef { id = "muc", name = Lang.T("Mực"), spot = SEA, how = Lang.T("Biển, ban đêm"), rare = 1, w = 16, cm0 = 15, cm1 = 40, ok = Night, bag = "muc" },
            new FishDef { id = "ca-mu", name = Lang.T("Cá mú"), spot = SEA, how = Lang.T("Biển, lúc trời mưa"), rare = 2, w = 7, cm0 = 25, cm1 = 70, ok = Rain, bag = "ca-mu" },
            new FishDef { id = "ca-duoi", name = Lang.T("Cá đuối"), spot = SEA, how = Lang.T("Biển, chiều 15–18 giờ"), rare = 2, w = 7, cm0 = 40, cm1 = 110, ok = g => Between(g, 15, 18), bag = "ca-duoi" },
            new FishDef { id = "rua-bien", name = Lang.T("Rùa biển"), spot = SEA, how = Lang.T("Biển, chỉ vào ngày cá về"), rare = 3, cm0 = 50, cm1 = 90, ok = g => true, bag = null, day = true },
            // hồ (chỉ mở đêm rằm và mùa Trung Thu)
            new FishDef { id = "ca-diec", name = Lang.T("Cá diếc"), spot = LAKE, how = Lang.T("Hồ, lúc nào cũng có"), w = 30, cm0 = 8, cm1 = 20, ok = g => true, bag = "ca-diec" },
            new FishDef { id = "ca-me", name = Lang.T("Cá mè"), spot = LAKE, how = Lang.T("Hồ, lúc nào cũng có"), w = 26, cm0 = 25, cm1 = 60, ok = g => true, bag = "ca-me" },
            new FishDef { id = "ca-lang", name = Lang.T("Cá lăng"), spot = LAKE, how = Lang.T("Hồ, ban đêm"), rare = 1, w = 16, cm0 = 30, cm1 = 70, ok = Night, bag = "ca-lang" },
            new FishDef { id = "ca-tram", name = Lang.T("Cá trắm"), spot = LAKE, how = Lang.T("Hồ, khuya 20–4 giờ"), rare = 2, w = 8, cm0 = 40, cm1 = 90, ok = g => Between(g, 20, 4), bag = "ca-tram" },
            new FishDef { id = "chep-rau", name = Lang.T("Cá chép râu dài"), spot = LAKE, how = Lang.T("Hồ, chỉ đêm rằm"), rare = 3, cm0 = 60, cm1 = 100, ok = g => true, bag = "chep-rau", moon = true },
        });

        public static FishDef Get(string id) => Array.Find(All, f => f.id == id);
        public static bool Has(string id) => Life.N("fish:" + id) > 0;
        public static int Count(string spot = null) { int n = 0; foreach (var f in All) if ((spot == null || f.spot == spot) && Has(f.id)) n++; return n; }
        public static int Total(string spot = null) { int n = 0; foreach (var f in All) if (spot == null || f.spot == spot) n++; return n; }
        public static string SpotName(string s) => s == RIVER ? Lang.T("Bãi Sông Lau") : s == SEA ? Lang.T("Biển Hạnh Phúc") : Lang.T("Hồ Trăng Rằm");

        // ngày cá về: mỗi loại "rất hiếm" khoảng 12 ngày có 1 ngày, tính theo số ngày nên chơi lại cũng ra như vậy
        public static bool RareDay(Game g, FishDef f)
        {
            if (!f.day || g == null) return false;
            uint h = 2166136261;
            foreach (char ch in f.id) { h ^= ch; h *= 16777619; }
            h ^= (uint)RealTime.RealDayOf(g) * 2654435761u; // bản giờ thật: theo ngày thật, cả ngày thật đó đều câu được
            h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12;
            return h % 12 == 0;
        }
        static bool Available(Game g, FishDef f) => f.ok(g) && (!f.day || RareDay(g, f)) && (!f.moon || DoiMa.FullMoon(g));

        // tỉ lệ cá rất hiếm cắn khi đang có: sông 1/12, biển 1/6 (rùa), hồ 1/10
        static float RareP(string spot) => spot == SEA ? 1f / 6 : spot == LAKE ? .1f : 1f / 12;

        // bốc một con khi cá cắn: null = rác
        public static FishDef Pick(Game g, string spot)
        {
            var rare = new List<FishDef>();
            var pool = new List<FishDef>();
            foreach (var f in All)
            {
                if (f.spot != spot || !Available(g, f)) continue;
                if (f.rare == 3) rare.Add(f); else pool.Add(f);
            }
            if (rare.Count > 0 && Random.value < RareP(spot)) return rare[Random.Range(0, rare.Count)];
            if (Random.value < .1f || pool.Count == 0) return null;
            int sum = 0; foreach (var f in pool) sum += f.w;
            int r = Random.Range(0, sum);
            foreach (var f in pool) { r -= f.w; if (r < 0) return f; }
            return pool[0];
        }

        public static int Cm(FishDef f) => Mathf.RoundToInt(f.cm0 + (f.cm1 - f.cm0) * Mathf.Pow(Random.value, 1.6f));

        // ghi sổ: trả (mới, kỷ lục)
        public static (bool fresh, bool rec) Record(Game g, FishDef f, int cm)
        {
            bool fresh = !Has(f.id);
            int best = Life.N("fishcm:" + f.id);
            Life.Add("fish:" + f.id);
            Life.Add("fish_total");
            bool rec = !fresh && cm > best;
            if (cm > best) Life.Set("fishcm:" + f.id, cm);
            if (fresh)
            {
                if (Count(f.spot) == Total(f.spot) && Life.N("fish_spot:" + f.spot) == 0)
                {
                    Life.Set("fish_spot:" + f.spot, 1);
                    Life.Pay(g, 100000);
                    g.ui.Toast(string.Format(Lang.T("Đủ cá {0}! Ông Sáu Câu gửi thưởng 100k"), SpotName(f.spot)));
                }
                if (Count() == Total() && Life.N("fish_all") == 0)
                {
                    Life.Set("fish_all", 1);
                    Life.Pay(g, 300000); Life.Rep(g, 3); Sfx.Play("win");
                    g.ui.Toast(Lang.T("Sổ cá đầy đủ 20 loại! Ông Sáu Câu tặng cúp cá vàng, +300k"));
                }
            }
            return (fresh, rec);
        }

        // sáng ra (hoặc lúc mở lại game): có cá rất hiếm về thì Ông Sáu Câu nhắn vào điện thoại, mỗi ngày một lần
        public static void Morning(Game g)
        {
            if (g == null || g.challenge) return;
            int rd = RealTime.RealDayOf(g); // bản giờ thật: mỗi ngày thật nhắn một lần, không nhắn lại mỗi ngày phố
            if (Life.N("fishnews_r", -1) == rd) return;
            Life.Set("fishnews_r", rd);
            foreach (var f in All)
                if (f.day && RareDay(g, f))
                {
                    Sfx.Play("toast", .8f);
                    g.ui.Notify(string.Format(Lang.T("Nghe nói hôm nay {0} về {1} đó con! Ông ngồi từ sáng chưa dính con nào, con ra thử coi."), f.name.ToLower(), SpotName(f.spot)), Lang.T("Ông Sáu Câu"));
                }
        }

        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new FishBookScreen(g); }
    }

    // Cần câu: dùng chung cho cả 3 chỗ. Người gọi truyền chân người câu và chỗ phao rơi (toạ độ màn hình) lúc vẽ.
    public class FishRod
    {
        public const int READY = 0, CAST = 1, WAIT = 2, BITE = 3, REEL = 4, SHOW = 5;
        public int state;
        public readonly string spot;
        readonly Game g;
        float t, waitT, nibT, nib, window;
        FishDef got; int cm; bool fresh, rec, dut; string junk;
        static Dictionary<string, Vector2Int> hands;
        const float CAST_LEN = .7f, REEL_LEN = 1f, SHOW_LEN = 2.4f;

        public FishRod(Game g, string spot) { this.g = g; this.spot = spot; }
        public bool Out => state == WAIT || state == BITE || state == CAST || state == REEL;

        public void Tap()
        {
            switch (state)
            {
                case READY:
                    if (SongLau.rod == 0) { g.ui.Toast(Lang.T("Chưa có cần câu. Mua ở Tiệm dụng cụ Ba Tư (thị trấn Hội Phố)")); return; }
                    state = CAST; t = 0; Sfx.Play("click");
                    if (Life.N("fish_tip") == 0) { Life.Set("fish_tip", 1); g.ui.Toast(Lang.T("Phao chìm hẳn thì chạm bất kỳ đâu (hoặc E) để giật. Đi chỗ khác là thu cần.")); }
                    break;
                case WAIT:
                    state = READY; g.ui.Toast(Lang.T("Giật sớm quá, cá chạy mất tiêu.")); break;
                case BITE: Hook(); break;
                case SHOW: state = READY; break;
            }
        }

        public void Cancel() { if (state != READY) { state = READY; } }

        void Hook()
        {
            var f = FishBook.Pick(g, spot);
            got = null; junk = null; dut = false;
            if (f == null)
            {
                string[] js = { Lang.T("Dính chiếc dép tổ ong... thả lại."), Lang.T("Dính cái lon nước ngọt. Bỏ vô túi rác đem về."), Lang.T("Dính cái chai, trong có mẩu giấy: \"Ai lượm được thì bỏ thùng rác giùm, cảm ơn\".") };
                junk = js[Random.Range(0, js.Length)];
            }
            else if (f.id == "ca-loc" && SongLau.rod < 2 && Random.value < .6f) { dut = true; junk = Lang.T("Cá lóc bự quá, cần tre đứt dây luôn! (cần máy mới giữ nổi)"); }
            else got = f;
            state = REEL; t = 0; Sfx.Play("splash");
        }

        void Land()
        {
            state = SHOW; t = 0;
            if (got == null) { g.ui.Toast(junk); if (dut) Sfx.Play("lose"); state = READY; return; }
            cm = FishBook.Cm(got);
            (fresh, rec) = FishBook.Record(g, got, cm); if (got.spot == FishBook.LAKE) LeKhu.Xong(g, "ca"); else if (got.spot == FishBook.SEA) LeKhu.Xong(g, "bien");
            Sfx.Play(got.rare >= 2 || fresh ? "win" : "coin");
            if (got.bag == null) { g.ui.Toast(Lang.T("Trời, rùa biển! Chụp tấm hình rồi thả nó về biển thôi. (Sổ ghi: đã gặp)")); return; }
            if (SongLau.Give(g, got.bag, 1) == 0) g.ui.Toast(Lang.T("Túi đầy, đành thả ") + got.name.ToLower() + Lang.T(" về nước"));
            else { string old = Tank.Meet(g, got); if (old != null) g.ui.Toast(old); } // gặp lại loài mình từng thả (HoCa.cs)
        }

        public void Update(float dt)
        {
            if (frozen) return;
            t += dt;
            switch (state)
            {
                case CAST:
                    if (t >= CAST_LEN) { state = WAIT; t = 0; waitT = Random.Range(3f, 10f); nibT = Random.Range(1f, 3f); Sfx.Play("splash", .5f); }
                    break;
                case WAIT:
                    nib = Mathf.Max(0, nib - dt);
                    if ((nibT -= dt) <= 0) { nib = .25f; nibT = Random.Range(1.2f, 3.5f); }
                    if ((waitT -= dt) <= 0)
                    {
                        state = BITE; t = 0;
                        window = .85f;
                        Sfx.Play("splash");
                    }
                    break;
                case BITE:
                    if (t >= window) { state = READY; g.ui.Toast(Lang.T("Trễ rồi, cá ăn mồi xong dông mất.")); }
                    break;
                case REEL:
                    if (t >= REEL_LEN) Land();
                    break;
                case SHOW:
                    if (t >= SHOW_LEN) state = READY;
                    break;
            }
        }

        // ---------- vẽ ----------
        static void LoadHands()
        {
            hands = new Dictionary<string, Vector2Int>();
            var ta = Resources.Load<TextAsset>("Art/anim/shipper-fish/fisher");
            if (ta == null) return;
            foreach (Match m in Regex.Matches(ta.text, "\"((?:idle|cast)-\\d+)\":\\s*\\[\\s*(-?\\d+),\\s*(-?\\d+)"))
                hands[m.Groups[1].Value] = new Vector2Int(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
        }

        string Frame()
        {
            switch (state)
            {
                case CAST: return "cast-" + Mathf.Min(13, (int)(t / CAST_LEN * 14));
                case REEL: return "cast-" + (((int)(t * 10)) % 2 == 0 ? 6 : 7);
                case SHOW: return got != null ? "cast-7" : "idle-0";
                default: return "idle-" + Art.IdleF(6);
            }
        }

        // góc cần (độ, 0 = chĩa ngang về phía nước, dương = chĩa lên) và độ cong
        (float ang, float bend) Rod()
        {
            switch (state)
            {
                case CAST:
                    {
                        float k = t / CAST_LEN;
                        if (k < .55f) return (Mathf.Lerp(70, 150, k / .55f), 0);           // vung ra sau vai
                        if (k < .7f) return (Mathf.Lerp(150, 15, (k - .55f) / .15f), -2);   // quất tới
                        return (Mathf.Lerp(15, 35, (k - .7f) / .3f), 0);
                    }
                case WAIT: return (35 + Mathf.Sin(Film.Now * 1.7f) * 2 - (nib > 0 ? 7 : 0), nib > 0 ? 1.5f : 0);
                case BITE: return (18, 3);
                case REEL: return (45 + Mathf.Sin(t * 22) * 8, 5);
                case SHOW: return (75, 0);
                default: return (70, 0);
            }
        }

        // feet: chân người câu, water: chỗ phao nằm (toạ độ màn hình); s: cỡ điểm; right: người quay mặt sang phải
        public void Draw(Ui u, Vector2Int feet, Vector2Int water, int s, bool right, bool card = true)
        {
            var c = u.c;
            if (hands == null) LoadHands();
            string fr = Frame();
            string path = "anim/shipper-fish/" + fr;
            TopView.Shadow(c, feet.x, feet.y, 9 * s / 2 + 4);
            if (Art.Has(path)) TopView.Blit(c, Art.Img(path), feet.x, feet.y, s, !right);
            else TopView.Person(c, "shipper", right ? TopView.RIGHT : TopView.LEFT, 1, feet.x, feet.y, s);

            int dir = right ? 1 : -1;
            var hd = hands.TryGetValue(fr, out var hv) ? hv : new Vector2Int(4, -6);
            var hand = new Vector2(feet.x + hd.x * s * dir, feet.y + hd.y * s);
            var (ang, bend) = Rod();
            float L = 15 * s, a = ang * Mathf.Deg2Rad;
            var tip = hand + new Vector2(Mathf.Cos(a) * L * dir, -Mathf.Sin(a) * L);
            if (bend > 0) tip += new Vector2(0, bend * s * .8f); // ngọn bị kéo trĩu xuống
            var mid = (hand + tip) / 2;
            var perp = new Vector2(Mathf.Sin(a) * dir, Mathf.Cos(a)); // vuông góc, hướng xuống phía nước
            var ctrl = mid - perp * bend * s + (tip - hand) * .12f * (bend > 0 ? 1 : 0); // cá kéo: cần vồng lên như cầu vồng, ngọn chúc xuống
            // cần: nửa gốc màu gỗ đậm, nửa ngọn sáng
            Color32 dk = new Color32(0x6b, 0x4a, 0x2e, 255), lt = new Color32(0xa8, 0x78, 0x4a, 255);
            int n = Mathf.CeilToInt(L / Mathf.Max(1, s) * 2);
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                var p = Bez(hand, ctrl, tip, k);
                c.Fill(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), s, s, k < .55f ? dk : lt);
            }
            c.Fill(Mathf.RoundToInt(hand.x), Mathf.RoundToInt(hand.y), s, s, new Color32(0xff, 0xcb, 0xb0, 255)); // tay nắm cán

            // phao và dây
            Vector2 bob = water;
            bool show = state == WAIT || state == BITE || state == CAST || state == REEL;
            if (state == CAST)
            {
                float k = t / CAST_LEN;
                if (k < .62f) show = false;
                else
                {
                    float f = Mathf.Clamp01((k - .62f) / .38f);
                    bob = Vector2.Lerp(tip, water, f) + Vector2.down * Mathf.Sin(f * Mathf.PI) * 22 * s;
                }
            }
            if (state == WAIT) bob += Vector2.up * (nib > 0 ? 2 * s : Mathf.Sin(Film.Now * 3f) * s * .5f);
            if (state == REEL) bob = Vector2.Lerp(water, (Vector2)feet + new Vector2(dir * 18 * s, 0), Mathf.SmoothStep(0, 1, t / REEL_LEN) * .5f);
            if (show)
            {
                float sag = state == WAIT ? 6 * s : state == CAST ? 2 * s : 0;
                var lc = (tip + bob) / 2 + new Vector2(0, sag);
                float len = Vector2.Distance(tip, bob);
                int m = Mathf.Max(4, Mathf.CeilToInt(len));
                var lineC = Pal.A(Pal.White, 190);
                for (int i = 0; i <= m; i++) { var p = Bez(tip, lc, bob, i / (float)m); c.Put(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), lineC); }
                int bx = Mathf.RoundToInt(bob.x), by = Mathf.RoundToInt(bob.y);
                if (state == REEL)
                {
                    // cá vùng vẫy dưới nước, kéo dần vào bờ
                    if (got != null && Art.Has("fish/" + got.id)) TopView.Blit(c, Art.Img("fish/" + got.id), bx, by + 4 * s, s, ((int)(t * 12)) % 2 == 0);
                    Ripple(c, bx, by + 3 * s, (t * 3) % 1, s);
                }
                else if (state == BITE)
                {
                    Ripple(c, bx, by + 2 * s, (t * 2) % 1, s);
                    c.TextOutlined(u.F12, "!", bx, by - 16 * s, Pal.WallYLight, 1);
                }
                else
                {
                    c.Fill(bx - s - 1, by - 3 * s - 1, 2 * s + 2, 4 * s + 2, Pal.Outline);
                    c.Fill(bx - s, by - 3 * s, 2 * s, 2 * s, Pal.Red);
                    c.Fill(bx - s, by - s, 2 * s, 2 * s, Pal.White);
                    if (state == WAIT && t < .5f) Ripple(c, bx, by + s, t * 2, s);
                    else c.Fill(bx - 3 * s, by + s, 6 * s, 1, Pal.A(Pal.White, 120));
                }
            }

            // câu được: giơ cá qua đầu + thẻ cá
            if (state == SHOW && got != null)
            {
                int hy = feet.y - 21 * s;
                if (Art.Has("fish/" + got.id)) TopView.Blit(c, Art.Img("fish/" + got.id), feet.x, hy + (int)(Mathf.Sin(t * 8) * s), s, !right);
                if (card) Card(u);
            }
        }

        public void DrawCard(Ui u) { if (state == SHOW && got != null) Card(u); }
        public void TestBite() { state = BITE; t = 0; window = 99; }
        public void TestCast() { state = CAST; t = CAST_LEN * .5f; frozen = true; }
        public void TestCatch(Game g, string id) { got = FishBook.Get(id); cm = 44; fresh = true; rec = false; state = SHOW; t = 0; frozen = true; }
        bool frozen; // chụp ảnh: đứng yên một khung

        void Card(Ui u)
        {
            var c = u.c;
            int w = 250, h = 50, x = (Ui.SW - w) / 2, y = 46;
            GridShop.Wood(c, x, y, w, h);
            if (Art.Has("fish/" + got.id)) TopView.Blit(c, Art.Img("fish/" + got.id), x + 28, y + 40, 2);
            string tag = fresh ? Lang.T("Mới!") : rec ? Lang.T("Kỷ lục!") : got.rare >= 2 ? Lang.T("Hiếm!") : "";
            c.TextOutlined(u.F12, u.Fit(u.F12, got.name, 140), x + 58, y + 8, Pal.White, 0);
            c.TextOutlined(u.F10, fresh ? string.Format(Lang.T("Vô sổ: {0}, {1} cm!"), got.name, cm) : rec ? string.Format(Lang.T("{0} cm! Con lớn nhất từ trước tới giờ."), cm) : cm + " cm", x + 58, y + 28, Pal.WallYLight, 0);
            if (tag != "") c.TextOutlined(u.F10, tag, x + w - 8, y + 8, Pal.TealLight, 2);
        }

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float k) => (1 - k) * (1 - k) * a + 2 * (1 - k) * k * b + k * k * c;

        static void Ripple(Canvas32 c, int x, int y, float k, int s)
        {
            int rx = Mathf.RoundToInt((3 + k * 8) * s), ry = Mathf.Max(1, rx / 3);
            var col = Pal.A(Pal.White, (byte)(200 * (1 - k)));
            for (int i = 0; i < 28; i++)
            {
                float an = i / 28f * Mathf.PI * 2;
                c.Put(x + Mathf.RoundToInt(Mathf.Cos(an) * rx), y + Mathf.RoundToInt(Mathf.Sin(an) * ry), col);
            }
        }
    }

    // Câu ngoài phố: bờ biển Biển Hạnh Phúc và đầu cầu ván Hồ Trăng Rằm. Dựng xe, đứng vào chỗ câu; người vẽ trên lớp giao diện.
    public static class WorldFish
    {
        public static FishRod rod;
        static Vector2 stand, body, water;
        static bool right;
        public static bool On => rod != null;
        class Spot { public Vector2 stand, body, water, park; public bool right; }
        static readonly Dictionary<string, Spot> spots = new Dictionary<string, Spot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { rod = null; spots.Clear(); }

        // Food.Build gọi: chỗ câu của map đang chơi. stand: chỗ người chơi đứng (bấm VÀO), body: chỗ vẽ người câu, water: chỗ phao rơi
        public static void AddStops(World w)
        {
            spots.Clear();
            const int T = World.T;
            if (Maps.Cur.id == "nuoc_len")
            {
                // bãi cát rìa phải: người đứng trên cát sát vỉa hè, quăng ra quá mép sóng; tránh cầu vượt biển
                float y = World.HPX * .32f;
                if (w.HasExit(1) && y > w.ExitY0 - 3 * T && y < w.ExitY1 + 3 * T) y = w.ExitY1 + 5 * T;
                Put(SEA, new Vector2(World.WPX - 7, y), new Vector2(World.WPX + 18, y + 2), new Vector2(World.WPX + 74, y + 6), true);
            }
            if (HoTrang.Here && HoTrang.lake0 != Vector2.zero)
            {
                var l = HoTrang.lake0;
                Put(LAKE, l + new Vector2(6.3f * T, 4.9f * T), l + new Vector2(6.3f * T, 4.9f * T), l + new Vector2(3.4f * T, 2.6f * T), false);
                spots[LAKE].park = l + new Vector2(7.6f * T, 7.7f * T); // xe đậu ở chân cầu ván, không dựng trên cầu
            }
        }
        const string SEA = FishBook.SEA, LAKE = FishBook.LAKE;

        static void Put(string id, Vector2 st, Vector2 bd, Vector2 wt, bool r)
        {
            spots[id] = new Spot { stand = st, body = bd, water = wt, right = r };
            Food.stops.Add(new Stop { kind = "fish", id = id, name = Lang.T("Chỗ câu cá"), pos = st, labelY = bd.y - 34 });
        }

        public static void Start(Game g, string id)
        {
            if (!spots.TryGetValue(id, out var sp)) return;
            if (id == LAKE && !HoTrang.Open(g)) { g.ui.Toast(Lang.T("Hồ chỉ cho câu đêm rằm và mùa Trung Thu")); return; }
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, câu cá sau nha")); return; }
            if (!g.P.onFoot) { var err = g.P.ToggleBike(); if (err != null) { g.ui.Toast(err); return; } if (sp.park != Vector2.zero) { g.P.bx = sp.park.x; g.P.by = sp.park.y; } }
            stand = sp.stand; body = sp.body; water = sp.water; right = sp.right;
            rod = new FishRod(g, id);
            g.P.fishing = true; g.P.x = stand.x; g.P.y = stand.y;
            Sfx.Play("select");
            g.ui.Toast(Life.N("fish_world") == 0 ? Lang.T("Chạm bất kỳ đâu (hoặc E) để quăng câu. Đi chỗ khác là thu cần. Phím B: xem sổ cá.") : Lang.T("Quăng câu nào"));
            Life.Add("fish_world");
        }

        public static void Stop(Game g)
        {
            if (rod == null) return;
            rod = null;
            if (g?.P != null) g.P.fishing = false;
        }

        // gọi trong Game.Update thay cho phím ngoài phố; trả true nếu đã xử lý
        public static void Input(Game g)
        {
            if (rod == null) return;
            if (Inp.Held(K.Left) || Inp.Held(K.Right) || Inp.Held(K.Up) || Inp.Held(K.Down)) { if (rod.Out) g.ui.Toast(Lang.T("Thu cần")); Stop(g); return; }
            if (Inp.Down(K.B)) { FishBook.Open(g); return; }
            if (Inp.Down(K.E) || Inp.Down(K.Enter) || Inp.Down(K.Brake)) { rod.Tap(); return; }
            if (Inp.Click && !g.ui.phoneOpen && g.ui.OfferAt(Inp.Mouse2) < 0) rod.Tap();
        }

        public static void Update(Game g, float dt) { if (rod != null) rod.Update(dt); }

        public static void Draw(Ui u)
        {
            if (rod == null) return;
            rod.Draw(u, u.S(body.x, body.y), u.S(water.x, water.y), 1, right);
        }
    }

    // Sổ cá: 20 ô, chưa câu được thì bóng đen + gợi ý
    public class FishBookScreen : IMinigame
    {
        readonly Game g;
        int frames;
        static readonly Color32 Card = new Color32(255, 238, 212, 255), Dim = new Color32(58, 58, 80, 255), Water = new Color32(70, 130, 170, 255);
        public FishBookScreen(Game g) { this.g = g; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.B) || Inp.Click)) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Sổ cá"), 40, 14, Pal.White, 0);
            c.TextOutlined(u.F10, FishBook.Count() + "/" + FishBook.Total() + Lang.T(" loại · đã câu ") + Life.N("fish_total") + Lang.T(" con"), 600, 16, Pal.WallYLight, 2);
            var all = FishBook.All;
            for (int i = 0; i < all.Length; i++)
            {
                var f = all[i];
                int cx = 36 + (i % 5) * 114, cy = 32 + (i / 5) * 76;
                bool has = FishBook.Has(f.id);
                c.Fill(cx, cy, 110, 72, Pal.Outline);
                c.Fill(cx + 2, cy + 2, 106, 68, has ? Card : Dim);
                c.Fill(cx + 4, cy + 4, 52, 30, has ? Water : new Color32(40, 40, 58, 255));
                if (Art.Has("fish/" + f.id))
                {
                    var im = Art.Img("fish/" + f.id);
                    if (has) TopView.Blit(c, im, cx + 30, cy + 32, 2);
                    else Silhouette(c, im, cx + 30 - im.w, cy + 32 - im.h * 2);
                }
                if (has)
                {
                    c.Text(u.F10, "x" + Life.N("fish:" + f.id), cx + 60, cy + 6, Pal.TealDark, 0);
                    c.Text(u.F10, Life.N("fishcm:" + f.id) + " cm", cx + 60, cy + 20, Pal.TealDark, 0);
                }
                var ink = has ? Pal.Outline : Pal.ConcreteLight;
                c.Text(u.F10, u.Fit(u.F10, has ? f.name : "???", 100), cx + 6, cy + 34, ink, 0);
                int cut = f.how.IndexOf(", ");
                string where = cut > 0 ? f.how.Substring(0, cut) : f.how, when = cut > 0 ? f.how.Substring(cut + 2) : "";
                c.Text(u.F10, u.Fit(u.F10, when, 100), cx + 6, cy + 45, ink, 0);
                c.Text(u.F10, where, cx + 6, cy + 56, ink, 0);
                if (f.rare >= 2) c.Text(u.F10, f.rare == 3 ? Lang.T("rất hiếm") : Lang.T("hiếm"), cx + 104, cy + 56, has ? (f.rare == 3 ? Pal.Red : Pal.TealDark) : (f.rare == 3 ? Pal.OrangeLight : Pal.WallYLight), 2);
                if (f.day && FishBook.RareDay(g, f)) c.TextOutlined(u.F10, Lang.T("hôm nay về!"), has ? cx + 30 : cx + 104, has ? cy + 24 : cy + 6, Pal.WallYLight, has ? 1 : 2);
            }
            c.TextOutlined(u.F10, Lang.T("Enter / Esc / B: đóng · đủ mỗi chỗ +100k, đủ sổ +300k"), Ui.SW / 2, 336, Pal.White, 1);
        }

        static void Silhouette(Canvas32 c, Img im, int x, int y)
        {
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                    if (im.px[j * im.w + i].a > 0) c.Fill(x + i * 2, y + j * 2, 2, 2, new Color32(24, 24, 34, 255));
        }
    }
}
