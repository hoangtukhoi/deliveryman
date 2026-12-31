// Đời sống shipper (PLAN_DOISONG.md mục 5): độ no, sức khỏe, bệnh vặt, hiệu ứng món ăn.
// Mọi thứ tính theo GIỜ GAME (1 giờ game ≈ 26 giây thật), nên đứng yên vẫn đói.
// Chế độ thử thách không dùng phần này.
using UnityEngine;

namespace Shipper
{
    public static class Needs
    {
        // --- chỉnh ở đây ---
        public const float FULL_AWAKE = 2.5f;   // độ no tụt mỗi giờ thức (đầy cây hết sau ~2 ngày)
        public const float FULL_RT_H = 5f;      // bản giờ thật (2.1): độ no tụt mỗi GIỜ PHỐ, tức 120 mỗi ngày phố: cỡ 3 bữa một ngày trong game (khoảng 3 phút thật mất 1)
        public const float FULL_RT_AWAY = 40f;  // bản giờ thật: tắt game thì phố vẫn sang ngày nên vẫn đói dần, nhưng dừng ở mức này: mở lại là vừa bữa, không bao giờ mất sức khỏe vì đi vắng
        public const float FULL_SLEEP = 1f;     // mỗi giờ ngủ
        public const float STARVE_HP = 4f;      // đói (no = 0): sức khỏe mất mỗi giờ
        public const float SICK_HP = 1f;        // mỗi bệnh: sức khỏe mất mỗi giờ
        public const float COLD_CHANCE = .15f;  // mỗi giờ dầm mưa không áo mưa
        public const int FAINT_FEE = 300000;

        public static float full = 80, hp = 100;
        public static float stomach, cold;                    // số giờ bệnh còn lại (0 = khoẻ)
        public static bool tiredNight;                       // đêm trước ngủ sau 24h -> sáng ra buồn ngủ
        public static float warmH, longH, awakeH, happyH, strongH; // hiệu ứng món ăn còn bao nhiêu giờ
        public static int noodleDay = -1, noodles, vitaminDay = -1;
        static bool lateHit, warned;
        static float jerkT = 6, sneezeT = 9, blinkT = 14, blink;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();

        public static void Reset()
        {
            full = 80; hp = 100; stomach = cold = 0; tiredNight = false;
            warmH = longH = awakeH = happyH = strongH = 0;
            noodleDay = vitaminDay = -1; noodles = 0; lateHit = warned = false; blink = 0;
        }

        public static bool On => Game.I != null && !Game.I.challenge;
        public static bool Starving => On && full <= 0;
        public static bool Sleepy => On && awakeH <= 0 && !Fresh && (tiredNight || Game.I.Hour >= 23);
        public static float SpeedMul => !On ? 1 : (hp < 25 ? .8f : 1f) * (strongH > 0 ? 1.05f : 1f);
        public static float AccelMul => !On ? 1 : hp < 50 ? .9f : 1f;
        public static int MaxActive(int normal) => On && hp < 25 ? 1 : normal;
        public static float TipBonus => On && happyH > 0 ? .2f : 0;
        public static float Blink => blink; // 0..1 màn hình sập tối khi buồn ngủ

        // ---------- nằm giường (bản giờ thật) ----------
        // Giờ phố không tua được nên nằm là nằm thiệt: tính từ lúc lên giường tới lúc ngồi dậy, tắt game vẫn tính. Đủ REST_H giờ phố (85 phút thật) thì hết buồn ngủ, và tỉnh thêm FRESH_H giờ phố.
        // Bản thường không cần: ngủ là tua tới 6 giờ sáng, nằm hơn 6 tiếng thì tiredNight vốn đã tắt.
        public const float REST_H = 6, FRESH_H = 16;
        const string BED = "nam_tu", FRESH = "du_giac"; // Life: phút thật tính từ mốc (RealTime.Min)
        static bool slept; // đã báo đủ giấc trong lần nằm này
        public static bool InBed => RealTime.On && Life.Has(BED);
        public static bool Fresh => RealTime.On && Life.N(FRESH) > RealTime.Min;
        public static float LieH => InBed ? Mathf.Max(0, RealTime.Min - Life.N(BED)) / RealTime.RealMinPerGameHour : 0;
        public static void LieDown() { if (RealTime.On && !InBed) { slept = false; Life.Set(BED, RealTime.Min); } }
        static void LieTick(Game g)
        {
            if (!InBed) return;
            if (LieH >= REST_H)
            {
                tiredNight = false; Life.Set(FRESH, RealTime.Min + Mathf.RoundToInt(FRESH_H * RealTime.RealMinPerGameHour));
                if (!slept) { slept = true; g.ui.Toast(Lang.T("Ngủ đủ giấc rồi, hết buồn ngủ.")); }
            }
            if (g.home == null || !g.home.Lying) Life.Del(BED); // ngồi dậy rồi
        }

        // bản giờ thật: sang ngày phố thì đêm sau lại nhắc thức khuya. Lúc nửa đêm không có trong game (mới mở lại, máy ngủ) hay đã nằm ngủ rồi thì không tính là thức khuya.
        public static void RtDay() { lateHit = Game.I.Hour >= 24; }
        public static float HoursPerSec => RealTime.On && Game.I != null && !Game.I.challenge ? 24f / (float)(RealTime.CYCLE_MIN * 60) : (Game.END_H - Game.START_H) / Game.DAY_LEN; // bản thời gian thực: theo giờ phố (1 giờ game ≈ 14 phút thật), tắt game thì đứng yên

        // mỗi frame khi thế giới đang chạy (hoặc ở trong nhà)
        public static void Update(Game g, float dt, bool driving)
        {
            if (!On) return;
            LieTick(g);
            CatStray.Tick(g, dt);
            float h = dt * HoursPerSec;
            full = Mathf.Max(0, full - h * (RealTime.On ? FULL_RT_H : FULL_AWAKE) * (longH > 0 ? .7f : 1f));
            warmH = Mathf.Max(0, warmH - h); longH = Mathf.Max(0, longH - h); awakeH = Mathf.Max(0, awakeH - h);
            happyH = Mathf.Max(0, happyH - h); strongH = Mathf.Max(0, strongH - h);
            if (full <= 0) Hurt(h * STARVE_HP);
            if (stomach > 0) { stomach = Mathf.Max(0, stomach - h); Hurt(h * SICK_HP); }
            if (cold > 0) { cold = Mathf.Max(0, cold - h * (warmH > 0 ? 2 : 1)); Hurt(h * SICK_HP); }
            // dầm mưa không áo mưa: dễ cảm (đang ở ngoài đường)
            if (driving && g.weather.Raining && !Upgrades.Tarp && warmH <= 0 && cold <= 0 && Random.value < h * COLD_CHANCE * Mathf.Clamp01(g.weather.rain * 1.5f))
            {
                cold = 18;
                g.ui.Toast(Lang.T("Dầm mưa lâu quá, nhảy mũi liên tục: bị cảm rồi."));
            }
            if (g.Hour >= 24 && !lateHit) { lateHit = true; Hurt(8); g.ui.Toast(Lang.T("Quá nửa đêm rồi, thức khuya hại sức lắm.")); }
            if (full < 20 && full > 0 && !warned) { warned = true; g.ui.Toast(Lang.T("Bụng kêu ọc ọc... sắp đói lả rồi, kiếm gì ăn thôi.")); Sfx.Play("toast"); }
            if (full >= 25) warned = false;

            // tác dụng lên xe
            if (driving)
            {
                var P = g.P;
                if (stomach > 0 && (jerkT -= dt) <= 0)
                {
                    jerkT = Random.Range(10f, 20f);
                    if (Mathf.Abs(P.sp) > 20) { P.sp *= .25f; P.shake = .2f; g.ui.Float(P.x, P.y - 22, Lang.T("Quặn bụng!"), Pal.RedLight); }
                }
                if (cold > 0 && (sneezeT -= dt) <= 0)
                {
                    sneezeT = Random.Range(9f, 18f);
                    if (Mathf.Abs(P.sp) > 20) { P.a += (Random.value < .5f ? -1 : 1) * .35f; g.ui.Float(P.x, P.y - 22, Lang.T("Hắt xì!"), Pal.White); }
                }
            }
            if (Sleepy && !InBed)
            {
                if ((blinkT -= dt) <= 0) { blinkT = Random.Range(16f, 24f); blink = .5f; }
            }
            blink = Mathf.Max(0, blink - dt);
            if (hp <= 0) g.Faint();
        }

        /// <summary>bản giờ thật: vừa vắng bấy nhiêu giờ thật (tắt game, máy ngủ): đói theo giờ phố, không tụt quá mức FULL_RT_AWAY</summary>
        public static void Away(double realHours)
        {
            if (!On || !RealTime.On || full <= FULL_RT_AWAY) return;
            full = Mathf.Max(FULL_RT_AWAY, full - (float)(realHours * 60) / RealTime.RealMinPerGameHour * FULL_RT_H);
        }

        public static void Hurt(float v) => hp = Mathf.Clamp(hp - v, 0, 100);
        public static void Heal(float v) => hp = Mathf.Clamp(hp + v, 0, 100);

        // ăn: trả về lỗi (null nếu ăn được)
        public static string Eat(float add, float heal = 0, string buff = null)
        {
            if (!On) return null;
            if (full >= 90 && add > 5) return Lang.T("No căng rồi, ăn không nổi nữa.");
            full = Mathf.Min(100, full + add);
            Heal(heal);
            Buff(buff);
            return null;
        }

        public static void Buff(string b)
        {
            switch (b)
            {
                case "am": warmH = 6; if (cold > 0) cold *= .5f; break;   // ấm bụng
                case "nolau": longH = 4; break;                           // no lâu
                case "tinh": awakeH = 3; tiredNight = false; break;       // tỉnh táo
                case "vui": happyH = 3; break;                            // vui vẻ
                case "sung": strongH = 4; break;                          // sung sức
            }
        }

        // mì gói: quá 2 gói một ngày thì hại người
        public static void Noodle(Game g, bool raw)
        {
            if (noodleDay != g.day) { noodleDay = g.day; noodles = 0; }
            noodles++;
            if (noodles > 2) { Hurt(3); g.ui.Toast(Lang.T("Gói mì thứ ") + noodles + Lang.T(" trong ngày... người hơi uể oải.")); }
            if (raw && Random.value < .15f) { stomach = Mathf.Max(stomach, 10); g.ui.Toast(Lang.T("Mì sống bẻ ăn... bụng bắt đầu khó chịu.")); }
        }

        // ngủ: hồi sức khỏe chậm, qua đêm vẫn đói. bed: giờ lên giường (có thể > 24)
        public static void Sleep(float bed, float wake, int bedLv)
        {
            float hours = Mathf.Max(0, wake + 24 - bed);
            full = Mathf.Max(0, full - hours * FULL_SLEEP);
            float gain = new[] { 10f, 14f, 18f }[Mathf.Clamp(bedLv, 0, 2)];
            if (bed < 23) gain += 5;
            if (bed >= 24) gain *= .5f;
            Heal(gain);
            tiredNight = bed >= 24 && !Fresh;
            lateHit = false; warned = false;
            warmH = longH = awakeH = happyH = strongH = 0;
        }

        // nhãn trạng thái để hiện trên HUD
        public static string State()
        {
            if (!On) return "";
            var s = new System.Collections.Generic.List<string>();
            if (full <= 0) s.Add(Lang.T("Đói"));
            if (hp < 25) s.Add(Lang.T("Bệnh")); else if (hp < 50) s.Add(Lang.T("Mệt"));
            if (stomach > 0) s.Add(Lang.T("Đau bụng"));
            if (cold > 0) s.Add(Lang.T("Cảm"));
            if (Sleepy) s.Add(Lang.T("Buồn ngủ"));
            return string.Join(" · ", s);
        }

        public static string Buffs()
        {
            if (!On) return "";
            var s = new System.Collections.Generic.List<string>();
            if (warmH > 0) s.Add(Lang.T("Ấm bụng"));
            if (longH > 0) s.Add(Lang.T("No lâu"));
            if (awakeH > 0) s.Add(Lang.T("Tỉnh táo"));
            if (happyH > 0) s.Add(Lang.T("Vui vẻ"));
            if (strongH > 0) s.Add(Lang.T("Sung sức"));
            return string.Join(" · ", s);
        }
    }
}
