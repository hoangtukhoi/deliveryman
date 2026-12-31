// Nhạc nền bản giờ thật (2026-12-24, user chọn nhạc free): mỗi khung cảnh vài bài, hết bài thì nghỉ 30-60 giây chỉ còn tiếng phố.
// File: Resources/Music/*.ogg (art/src/make_music_v19.py). Nguồn, giấy phép: art/music/nghe-thu/NGUON.txt.
// Purrple Cat là CC BY 4.0: BẮT BUỘC giữ dòng ghi tên (CREDIT) ở màn hình đầu và trong Cài đặt.
// Bản thường và lúc quay phim vẫn dùng vòng nhạc tạo bằng code trong Sfx.cs.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Music
    {
        // --- chỉnh ở đây ---
        const float GAP_MIN = 30, GAP_MAX = 60;  // nghỉ giữa hai bài (giây)
        const float SETTLE = 4;                  // đổi cảnh phải giữ chừng này giây mới đổi nhạc (ghé vào nhà rồi ra ngay thì thôi)
        const float FADE_IN = 2.5f, FADE_OUT = 2;

        static readonly string[] Title = { "purrple-indigo-dreams" };
        static readonly string[] Home = { "purrple-opening-the-window", "tad-a-cup-of-tea" };
        static readonly string[] Haunt = { "purrple-im-lost" };
        static readonly string[] Lake = { "purrple-indigo-dreams" };
        static readonly string[] Rain = { "tad-rainy-forest", "tad-morning-rain" };
        static readonly string[] Sea = { "tad-oceanside", "purrple-cloud-watching" };
        static readonly string[] Morning = { "purrple-saturday-morning", "tad-countryside" };
        static readonly string[] Noon = { "purrple-cloud-watching", "tad-countryside" };
        static readonly string[] Evening = { "purrple-this-feeling", "purrple-cloud-watching" };
        static readonly string[] Night = { "purrple-park-3am", "purrple-indigo-dreams" };

        public const string CREDIT = "Nhạc: Purrple Cat (purrplecat.com), CC BY 4.0, có chỉnh âm lượng · TAD";

        public static bool On => RealTime.On && !Film.On;
        public static string Now => song ?? "";
        public static float gapTest = -1; // Shot "music": rút ngắn khoảng nghỉ

        static AudioSource src;
        static AudioClip clip;
        static string song, last;          // bài đang phát, bài vừa phát
        static string[] want;              // danh sách hợp cảnh hiện tại
        static float wait, off, fade, duck = 1, at;
        static readonly Dictionary<string, float> left = new Dictionary<string, float>(); // bài bị cắt ngang: lần sau phát tiếp từ đó

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { src = null; clip = null; song = last = null; want = null; left.Clear(); gapTest = -1; wait = off = fade = at = 0; duck = 1; }

        public static void Init(AudioSource s)
        {
            Drop(true); // Game cũ vừa huỷ: nhớ chỗ đang nghe
            src = s; src.loop = false; src.volume = 0;
            want = null; wait = .3f; off = 0; duck = 1;
        }

        // ---------- loa trong phòng (Toys.cs): bấm một cái qua bài kế, hết danh sách thì để nhạc tự chạy ----------
        static readonly (string file, string title)[] Disc =
        {
            ("purrple-opening-the-window", "Opening the Window"), ("tad-a-cup-of-tea", "A Cup of Tea"), ("purrple-saturday-morning", "Saturday Morning"), ("tad-countryside", "Countryside"), ("purrple-cloud-watching", "Cloud Watching"),
            ("tad-oceanside", "Oceanside"), ("purrple-this-feeling", "This Feeling"), ("tad-morning-rain", "Morning Rain"), ("purrple-park-3am", "Park, 3AM"), ("tad-rainy-forest", "Rainy Forest"), ("purrple-indigo-dreams", "Indigo Dreams"), ("purrple-im-lost", "I'm Lost"),
        };
        static readonly string[][] one = new string[Disc.Length][]; // mỗi bài một danh sách riêng, giữ nguyên một bản vì Update so theo địa chỉ
        static int Chosen { get { int k = Life.N("bai"); return k > 0 && k <= Disc.Length && (Room.Shown("nhac-loa") || Room.Shown("loa-keo")) ? k : 0; } }
        static string[] InRoom() { int k = Chosen; return k == 0 ? Home : one[k - 1] ?? (one[k - 1] = new[] { Disc[k - 1].file }); }
        /// <summary>qua bài kế; trả về tên bài kèm tên người viết nhạc, null = về lại nhạc tự chạy</summary>
        public static string RoomNext()
        {
            int k = (Life.N("bai") + 1) % (Disc.Length + 1); if (k == 0) Life.Del("bai"); else Life.Set("bai", k);
            want = InRoom(); off = 0; wait = .2f; fade = Mathf.Min(fade, .5f); // khỏi chờ, đổi liền
            return k == 0 ? null : Disc[k - 1].title + " · " + (Disc[k - 1].file.StartsWith("tad") ? "TAD" : "Purrple Cat");
        }

        // theo nơi chốn trước, rồi tới mưa, rồi tới giờ phố
        static string[] Pick(Game g)
        {
            if (g.atTitle) return Title;
            if (g.home != null) return InRoom();
            if (g.ui != null && g.ui.minigame is NhaScene) return Home; // trong nhà hàng xóm: mấy bài êm của phòng trọ
            if (g.river == null)
            {
                if (Maps.Cur.haunt) return Haunt;
                if (Maps.Cur.camp) return Lake;
            }
            if (g.weather.Raining) return Rain;
            float h = g.Hour;
            if (h >= 22 || h < 4) return Night;
            if (g.river == null && Maps.Cur.id == "nuoc_len") return Sea;
            return h < 10 ? Morning : h < 17 ? Noon : Evening;
        }

        // hai danh sách chỉ khác nhau vì giờ trôi: để bài đang phát chạy hết rồi mới đổi
        static bool ByHour(string[] l) => l == Morning || l == Noon || l == Evening || l == Night || l == Sea;

        // gọi mỗi khung hình từ Sfx.Update
        public static void Update(Game g)
        {
            if (src == null) return;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            var w = Pick(g);
            if (want == null) want = w;
            if (w == want) off = 0;
            else if (ByHour(w) && ByHour(want)) { want = w; off = 0; }
            else if ((off += dt) >= SETTLE) { want = w; off = 0; wait = Mathf.Min(wait, 1); }

            if (song == null)
            {
                if ((wait -= dt) <= 0) Start();
                return;
            }
            bool fits = System.Array.IndexOf(want, song) >= 0 || ByHour(want) && (System.Array.IndexOf(Morning, song) >= 0 || System.Array.IndexOf(Noon, song) >= 0
                || System.Array.IndexOf(Evening, song) >= 0 || System.Array.IndexOf(Night, song) >= 0 || System.Array.IndexOf(Sea, song) >= 0);
            fade = Mathf.MoveTowards(fade, fits ? 1 : 0, dt / (fits ? FADE_IN : FADE_OUT));
            // minigame nhảy, đọc thơ, hát có nhịp riêng, đứng gần sân khấu của tuần âm nhạc cũng vậy: nhạc nền im
            var mg = g.ui.minigame is MinigameTest mt ? mt.inner : g.ui.minigame; duck = Mathf.MoveTowards(duck, mg is DanceTrend || mg is PoemRhythm || mg is NhacBase || mg is SongStage || LeKhu.GanSan(g) ? 0 : 1, dt * 2);
            src.volume = fade * duck * Sfx.musicVol * .55f;
            if (!fits && fade <= 0) { Drop(true); wait = .5f; return; }
            if (src.isPlaying) { at = src.time; return; }
            if (at < clip.length - 1.5f) { src.time = at; src.Play(); return; } // máy tắt tiếng giữa chừng (thu nhỏ, có cuộc gọi): phát tiếp
            Drop(false);
            wait = gapTest >= 0 ? gapTest : g.home != null && Chosen > 0 ? 5 : Random.Range(GAP_MIN, GAP_MAX);
        }

        static void Start()
        {
            string s = want[Random.Range(0, want.Length)];
            if (s == last && want.Length > 1) s = want[(System.Array.IndexOf(want, s) + 1) % want.Length]; // không lặp liền một bài
            clip = Resources.Load<AudioClip>("Music/" + s);
            if (clip == null) { Debug.LogWarning("Thiếu nhạc: " + s); wait = 30; return; }
            song = s; fade = 0;
            at = left.TryGetValue(s, out float t) && t < clip.length - 15 ? t : 0;
            left.Remove(s);
            src.clip = clip; src.volume = 0; src.time = at; src.Play();
            Debug.Log("Nhạc: " + s + " từ giây " + at.ToString("0"));
        }

        static void Drop(bool keep)
        {
            if (song != null) { last = song; if (keep) left[song] = at; }
            song = null; at = 0;
            if (src != null) { src.Stop(); src.clip = null; }
            if (clip != null) Resources.UnloadAsset(clip);
            clip = null;
        }

        public static void TestEnd() { if (song != null) { src.time = at = clip.length - 6; } } // Shot "music": nhảy tới gần cuối bài
    }
}
