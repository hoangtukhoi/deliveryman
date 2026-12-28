// Bản thời gian thực (PLAN_REALTIME.md): giờ phố chạy theo đồng hồ máy, 1 ngày phố = 5h40 thật (mục 12). Lễ, cá hiếm theo ngày thật; tiền trọ, độ no, bữa ăn của mèo theo ngày phố (2.1).
// Bật bằng file Resources/realtime.txt (lệnh BuildWindows.BuildRealtime tự tạo rồi xoá). Không có file đó thì là bản thường, mọi thứ y như cũ.
// Ngày mới bắt đầu lúc 4h sáng; từ 0h tới 4h giờ trong game là 24 + giờ (giữ quy ước "sau nửa đêm" của bản thường).
// Chụp thử: -fakeclock "2026-12-24T20:30" (giờ giả chạy tiếp từ mốc đó). Menu T có dòng cộng giờ giả.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class RealTime
    {
        static int on = -1; // chụp thử, máy tự chơi: thêm -thuong thì chạy bản thường bằng chính bản build này
        public static bool On
        {
            get { if (on < 0) on = Resources.Load<TextAsset>("realtime") != null && !(Shot.On && Array.IndexOf(Environment.GetCommandLineArgs(), "-thuong") >= 0) ? 1 : 0; return on == 1; }
        }
        public const float DAY_START = 4; // giờ sang ngày mới
        const string START_KEY = "shipper-rt-start", LAST_KEY = "shipper-rt-last";

        // ---------- đồng hồ (có giờ giả để chụp thử) ----------
        static bool fakeRead, ghPending;
        static DateTime fakeBase; static bool hasFake;
        public static double offsetH; // menu T: cộng giờ giả
        static readonly DateTime BOT0 = new DateTime(2026, 12, 28, 19, 30, 0); // máy tự chơi bắt đầu từ đây
        public static double botAway = -1; // máy tự chơi: vừa tắt game bao lâu
        public static DateTime Now
        {
            get
            {
                if (!fakeRead)
                {
                    fakeRead = true;
                    var a = Environment.GetCommandLineArgs();
                    int i = Array.IndexOf(a, "-fakeclock");
                    if (i >= 0 && i + 1 < a.Length && DateTime.TryParse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d))
                    { fakeBase = d.AddSeconds(-Time.realtimeSinceStartup); hasFake = true; }
                    ghPending = true;
                }
                var n = Bot.On ? BOT0.AddSeconds(Bot.Now) : hasFake ? fakeBase.AddSeconds(Time.realtimeSinceStartup) : DateTime.Now;
                if (ghPending) { ghPending = false; ApplyGameHour(); }
                return n.AddHours(offsetH);
            }
        }
        // ---------- đồng hồ phố (PLAN_REALTIME mục 12): 1 ngày phố = 5h40 thật, chứa trọn 24 giờ game ----------
        // 5h40 không chia hết 24h nên cùng một giờ thật, mỗi ngày giờ phố tiến thêm ~5,6 tiếng: người chỉ chơi 20h–21h vẫn lần lượt gặp sáng, trưa, tối, đêm.
        public const double CYCLE_MIN = 340;
        static readonly DateTime EPOCH = new DateTime(2026, 1, 1, 4, 0, 0); // mốc: 4h game
        static double WAbs { get { var n = Now; return ((n - EPOCH).TotalMinutes + Phase) / CYCLE_MIN; } } // số ngày phố tuyệt đối (có phần lẻ)
        // mỗi ván lệch giờ một khoảng riêng (0..340 phút thật) để ván mới luôn mở đầu lúc sáng sớm: trước 2.0 ai cài trúng lúc phố 23h–6h thì cả tiếng rưỡi không có đơn nào
        const string PHASE_KEY = "shipper-rt-phase";
        public const float NEW_H = 6.4f; // giờ phố lúc bấm Chơi mới; đọc xong mở đầu là vừa sát giờ đơn sáng (7h)
        static double phase; static bool hasPhase;
        static double Phase
        {
            get
            {
                if (!hasPhase)
                {
                    hasPhase = true; phase = 0;
                    if (!Shot.On) double.TryParse(PlayerPrefs.GetString(PHASE_KEY, "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out phase);
                }
                return phase;
            }
        }
        public static long WIndex => (long)Math.Floor(WAbs);
        // giờ trong game: 4..28 (0h–4h sáng là 24..28, giữ quy ước "sau nửa đêm" của bản thường)
        public static float Hour
        {
            get { double w = WAbs; return (float)(DAY_START + (w - Math.Floor(w)) * 24); }
        }
        public static double Hours => (Now - EPOCH).TotalHours;
        public static int Min => (int)(Now - EPOCH).TotalMinutes; // phút thật tính từ mốc (việc chạy theo giờ thật: thợ làm công viên, khách ghé)
        public static float RealMinPerGameHour => (float)(CYCLE_MIN / 24);
        // dayT tương ứng (để mấy chỗ đang so dayT vẫn chạy)
        public static float DayT => (Hour - Game.START_H) / (Game.END_H - Game.START_H) * Game.DAY_LEN;
        public static DateTime Today => Now.AddHours(-DAY_START).Date; // ngày thật, tính từ 4h sáng

        // ---------- số ngày ----------
        // g.day = ngày phố (đếm từ ván mới). RDay = ngày thật (đếm từ ván mới, sang ngày lúc 4h sáng thật).
        static DateTime start; static bool hasStart;
        static long wstart; static bool hasW;
        const string WSTART_KEY = "shipper-rt-wstart";
        public static DateTime Start
        {
            get
            {
                if (!hasStart)
                {
                    hasStart = true;
                    var s = PlayerPrefs.GetString(START_KEY, "");
                    if (!DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out start)) start = Today;
                }
                return start;
            }
        }
        static long WStart
        {
            get
            {
                if (!hasW)
                {
                    hasW = true;
                    if (!long.TryParse(PlayerPrefs.GetString(WSTART_KEY, ""), out wstart)) wstart = WIndex;
                }
                return wstart;
            }
        }
        // ván mới: ngày 1 là hôm nay
        public static void Begin()
        {
            start = Today; hasStart = true;
            if (!Shot.On || Bot.On) { phase = 0; hasPhase = true; phase = MinutesUntil(NEW_H); }
            wstart = WIndex; hasW = true;
            if (Shot.On) return;
            PlayerPrefs.SetString(PHASE_KEY, phase.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(START_KEY, start.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(WSTART_KEY, wstart.ToString());
            Touch(); // xoá dấu "lần ghé trước" của ván cũ
            PlayerPrefs.Save();
        }
        // bản lưu cũ chưa có mốc: lùi từ ngày trong save để số ngày không nhảy
        public static void Ensure(int day)
        {
            if (!PlayerPrefs.HasKey(START_KEY))
            {
                start = Today.AddDays(1 - day); hasStart = true;
                if (!Shot.On) PlayerPrefs.SetString(START_KEY, start.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            }
            if (!PlayerPrefs.HasKey(WSTART_KEY))
            {
                wstart = WIndex - Math.Max(0, day - 1); hasW = true;
                if (!Shot.On) PlayerPrefs.SetString(WSTART_KEY, wstart.ToString());
            }
        }
        public static int Day => (int)Math.Max(1, WIndex - WStart + 1);          // ngày phố
        public static int RDay => Math.Max(1, (int)(Today - Start).TotalDays + 1); // ngày thật
        // ngày dùng cho việc tính theo ngày thật (cá hiếm, nhiệm vụ): bản thường thì vẫn là g.day
        public static int RealDayOf(Game g) => On && g != null && !g.challenge ? RDay : g != null ? g.day : 1;
        // ngày thật (lịch) của một ngày phố: lấy giữa ngày phố, để lễ không đổi giữa chừng một ngày phố
        public static DateTime DateOf(int day) => EPOCH.AddMinutes((WStart + day - 1 + .5) * CYCLE_MIN - Phase).AddHours(-DAY_START).Date;
        // còn bao nhiêu phút thật tới khi giờ phố chạm h (4..28)
        public static float MinutesUntil(float h)
        {
            float d = h - Hour; if (d < 0) d += 24;
            return d * RealMinPerGameHour;
        }
        // chụp thử: -gamehour 20.5 dời giờ giả cho giờ phố đúng mốc đó
        static void ApplyGameHour()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-gamehour");
            if (i < 0 || i + 1 >= a.Length || !float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h)) return;
            if (h < DAY_START) h += 24;
            offsetH += MinutesUntil(h) / 60.0;
        }

        // lần ghé trước: để tính đã vắng bao lâu (không chống chỉnh giờ máy, chỉ chặn đồng hồ lùi)
        public static void Touch()
        {
            if (Shot.On) return;
            PlayerPrefs.SetString(LAST_KEY, Now.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
        }
        public static double AwayHours()
        {
            if (botAway >= 0) return botAway;
            var s = PlayerPrefs.GetString(LAST_KEY, "");
            if (!DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var last)) return 0;
            return Math.Max(0, (Now - last).TotalHours);
        }

        // ---------- nhịp phát đơn như app thật (PLAN 5b) ----------
        static readonly (float h, float a, float b)[] GAP =
        {
            (7, 5, 8), (9, 2, 4), (11, 4, 7), (13, 1.5f, 3), (17, 5, 7), (20, 1.5f, 3), (22, 3, 6), (23, 4, 6), // khung giờ là giờ phố, khoảng cách là phút thật
        };
        public static float OfferGap(Game g)
        {
            float h = g.Hour, a = 5, b = 8;
            foreach (var r in GAP) if (h < r.h) { a = r.a; b = r.b; break; }
            float k = 1;
            if (g.weather.rain > .3f) k *= .7f;
            if (Season.Now >= 0) k *= .8f;
            if (Life.N("del") < 6) k *= .5f; // sáu đơn đầu: người mới khỏi đứng chờ
            return UnityEngine.Random.Range(a, b) * 60 * k;
        }
        public const float APP_CLOSE = 23; // app nghỉ 23h–6h giờ phố (~1h40 thật mỗi chu kỳ), 22–23h còn đơn khuya
        public static float OfferTtl => UnityEngine.Random.Range(60f, 120f);

        // ---------- lịch thật ----------
        static readonly Dictionary<int, (int d, int m, bool leap)> lunarCache = new Dictionary<int, (int, int, bool)>();
        public static (int d, int m, bool leap) Lunar(DateTime t)
        {
            int key = t.Year * 400 + t.Month * 32 + t.Day;
            if (lunarCache.TryGetValue(key, out var r)) return r;
            var l = LunarCal.FromSolar(t.Day, t.Month, t.Year, 7);
            r = (l.d, l.m, l.leap);
            lunarCache[key] = r;
            return r;
        }
        // đêm rằm: 14, 15, 16 âm lịch (tháng nào cũng có, "đêm rằm nhỏ")
        public static bool FullMoon(int day) { var l = Lunar(DateOf(day)); return l.d >= 14 && l.d <= 16; }

        // mùa lễ theo lịch thật: trả về chỉ số lễ (Season.TT...) và ngày thứ mấy trong lễ (0, 1, 2; Tết: 2 là mùng Một)
        public static (int f, int k) Fest(int day) => FestOn(DateOf(day));
        // lễ kế tiếp tính bằng ngày thật (0 = đang lễ). Dò cả năm: sau Tết phải tới Trung Thu mới có lễ
        public static (int f, int left) NextFest()
        {
            var t = DateOf(Day);
            for (int k = 0; k < 400; k++) { var f = FestOn(t.AddDays(k)).f; if (f >= 0) return (f, k); }
            return (-1, 0);
        }
        /// <summary>còn mấy ngày thật nữa tới đêm rằm (0 = đang rằm)</summary>
        public static int MoonIn()
        {
            var t = DateOf(Day);
            for (int k = 0; k < 31; k++) { var l = Lunar(t.AddDays(k)); if (l.d >= 14 && l.d <= 16) return k; }
            return 0;
        }
        static (int f, int k) FestOn(DateTime t)
        {
            var l = Lunar(t);
            if (l.m == 8 && !l.leap && l.d >= 13 && l.d <= 15) return (Season.TT, l.d - 13);
            if (t.Month == 10 && t.Day >= 29) return (Season.HW, t.Day - 29);
            if (t.Month == 12 && t.Day >= 23 && t.Day <= 25) return (Season.XM, t.Day - 23);
            for (int k = 0; k < 3; k++)
            {
                var n = Lunar(t.AddDays(k));
                if (n.m == 1 && n.d == 1 && !n.leap) return (Season.TET, 2 - k);
            }
            return (-1, 0);
        }
        // Phố Noel: mở 1–26/12
        public static bool NoelOpen(int day) { var t = DateOf(day); return t.Month == 12 && t.Day <= 26; }
        public static int NoelFirst(int day)
        {
            for (int d = day; d < day + 1600; d++) if (NoelOpen(d)) return d; // ~4 ngày phố mỗi ngày thật
            return day;
        }
    }

    // Âm lịch Việt Nam (thuật toán của Hồ Ngọc Đức, múi giờ +7). Chạy hoàn toàn trên máy.
    public static class LunarCal
    {
        static int Jd(int dd, int mm, int yy)
        {
            int a = (14 - mm) / 12, y = yy + 4800 - a, m = mm + 12 * a - 3;
            int jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
            if (jd < 2299161) jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
            return jd;
        }
        static int NewMoon(int k, double tz)
        {
            double T = k / 1236.85, T2 = T * T, T3 = T2 * T, dr = Math.PI / 180;
            double Jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
            Jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * dr);
            double M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
            double Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
            double F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;
            double C1 = (0.1734 - 0.000393 * T) * Math.Sin(M * dr) + 0.0021 * Math.Sin(2 * dr * M);
            C1 = C1 - 0.4068 * Math.Sin(Mpr * dr) + 0.0161 * Math.Sin(dr * 2 * Mpr);
            C1 = C1 - 0.0004 * Math.Sin(dr * 3 * Mpr);
            C1 = C1 + 0.0104 * Math.Sin(dr * 2 * F) - 0.0051 * Math.Sin(dr * (M + Mpr));
            C1 = C1 - 0.0074 * Math.Sin(dr * (M - Mpr)) + 0.0004 * Math.Sin(dr * (2 * F + M));
            C1 = C1 - 0.0004 * Math.Sin(dr * (2 * F - M)) - 0.0006 * Math.Sin(dr * (2 * F + Mpr));
            C1 = C1 + 0.0010 * Math.Sin(dr * (2 * F - Mpr)) + 0.0005 * Math.Sin(dr * (2 * Mpr + M));
            double deltat = T < -11
                ? 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3
                : -0.000278 + 0.000265 * T + 0.000262 * T2;
            return (int)Math.Floor(Jd1 + C1 - deltat + 0.5 + tz / 24);
        }
        static int SunLong(int jdn, double tz)
        {
            double T = (jdn - 2451545.5 - tz / 24) / 36525, T2 = T * T, dr = Math.PI / 180;
            double M = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
            double L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
            double DL = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(dr * M);
            DL += (0.019993 - 0.000101 * T) * Math.Sin(dr * 2 * M) + 0.000290 * Math.Sin(dr * 3 * M);
            double L = (L0 + DL) * dr;
            L -= Math.PI * 2 * Math.Floor(L / (Math.PI * 2));
            return (int)Math.Floor(L / Math.PI * 6);
        }
        static int Month11(int yy, double tz)
        {
            int off = Jd(31, 12, yy) - 2415021;
            int k = (int)Math.Floor(off / 29.530588853);
            int nm = NewMoon(k, tz);
            if (SunLong(nm, tz) >= 9) nm = NewMoon(k - 1, tz);
            return nm;
        }
        static int LeapOffset(int a11, double tz)
        {
            int k = (int)Math.Floor((a11 - 2415021.076998695) / 29.530588853 + 0.5);
            int last, i = 1, arc = SunLong(NewMoon(k + i, tz), tz);
            do { last = arc; i++; arc = SunLong(NewMoon(k + i, tz), tz); } while (arc != last && i < 14);
            return i - 1;
        }
        public static (int d, int m, int y, bool leap) FromSolar(int dd, int mm, int yy, double tz)
        {
            int dayNumber = Jd(dd, mm, yy);
            int k = (int)Math.Floor((dayNumber - 2415021.076998695) / 29.530588853);
            int monthStart = NewMoon(k + 1, tz);
            if (monthStart > dayNumber) monthStart = NewMoon(k, tz);
            int a11 = Month11(yy, tz), b11 = a11, lunarYear;
            if (a11 >= monthStart) { lunarYear = yy; a11 = Month11(yy - 1, tz); }
            else { lunarYear = yy + 1; b11 = Month11(yy + 1, tz); }
            int lunarDay = dayNumber - monthStart + 1;
            int diff = (int)Math.Floor((monthStart - a11) / 29.0);
            bool leap = false;
            int lunarMonth = diff + 11;
            if (b11 - a11 > 365)
            {
                int ld = LeapOffset(a11, tz);
                if (diff >= ld) { lunarMonth = diff + 10; if (diff == ld) leap = true; }
            }
            if (lunarMonth > 12) lunarMonth -= 12;
            if (lunarMonth >= 11 && diff < 4) lunarYear -= 1;
            return (lunarDay, lunarMonth, lunarYear, leap);
        }
    }
}
