// Âm thanh tạo bằng code lúc khởi động (không có file âm thanh): hiệu ứng ngắn, tiếng máy xe, tiếng mưa và một vòng nhạc nền lo-fi.
// Âm lượng nhạc / hiệu ứng lưu trong PlayerPrefs (Cài đặt).
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Sfx
    {
        const int SR = 22050;
        static AudioSource[] fx;
        static AudioSource music, engine, rainSrc;
        static int nextFx;
        public const float WEDDING_LEN = 3.2f, BEAT_LEN = 2f;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public static float musicVol = .5f, fxVol = .7f;
        public static IEnumerable<KeyValuePair<string, AudioClip>> All => clips;
        static System.Random rng = new System.Random(7);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { fx = null; music = engine = rainSrc = null; clips.Clear(); }

        public static void Init(GameObject go)
        {
            musicVol = PlayerPrefs.GetFloat("shipper-music", .5f);
            fxVol = PlayerPrefs.GetFloat("shipper-sfx", .7f);
            // một listener duy nhất, gắn vào Game (camera mẫu của scene hoặc Game cũ sắp huỷ có thể còn listener)
            foreach (var l in Object.FindObjectsByType<AudioListener>()) l.enabled = false;
            go.AddComponent<AudioListener>();
            fx = new AudioSource[6];
            for (int i = 0; i < fx.Length; i++) fx[i] = go.AddComponent<AudioSource>();
            music = go.AddComponent<AudioSource>(); music.loop = true;
            engine = go.AddComponent<AudioSource>(); engine.loop = true;
            rainSrc = go.AddComponent<AudioSource>(); rainSrc.loop = true;
            Build();
            if (Music.On) Music.Init(music); // bản giờ thật: nhạc thật (Music.cs)
            else { music.clip = clips["music"]; music.volume = musicVol * .55f; music.Play(); }
            engine.clip = clips["engine"]; engine.volume = 0; engine.Play();
            rainSrc.clip = clips["rain"]; rainSrc.volume = 0; rainSrc.Play();
        }

        public static void SetVolumes(float m, float f)
        {
            musicVol = Mathf.Clamp01(m); fxVol = Mathf.Clamp01(f);
            PlayerPrefs.SetFloat("shipper-music", musicVol); PlayerPrefs.SetFloat("shipper-sfx", fxVol);
            if (music != null && !Music.On) music.volume = musicVol * .55f;
        }

        public static void Play(string id, float vol = 1, float pitch = 1)
        {
            if (fx == null || !clips.TryGetValue(id, out var c)) return;
            Film.LogSound(id, vol, pitch);
            var s = fx[nextFx]; nextFx = (nextFx + 1) % fx.Length;
            s.pitch = pitch; s.volume = vol * fxVol; s.clip = c; s.Play();
        }

        // gọi mỗi frame: tiếng máy theo tốc độ, tiếng mưa theo cường độ
        public static void Update(Game g, bool running)
        {
            if (engine == null) return;
            Synth.Tick(Film.Dt); Toys.Timers(Film.Dt);
            if (Music.On) Music.Update(g);
            float sp = Mathf.Abs(g.P.sp) / 260f;
            bool on = running && g.P.fuel > 0;
            engine.volume = Mathf.MoveTowards(engine.volume, on ? (.10f + sp * .12f) * fxVol : 0, Film.Dt * .8f);
            engine.pitch = .75f + Mathf.Clamp01(sp) * 1.1f;
            rainSrc.volume = Mathf.MoveTowards(rainSrc.volume, g.weather.rain * .5f * fxVol, Film.Dt * .3f);
            if (Film.On) Film.LogLoop(engine.volume, engine.pitch, rainSrc.volume);
        }

        // ---------- tạo âm ----------
        static float Noise() => (float)rng.NextDouble() * 2 - 1;
        static float Sq(float ph) => (ph % 1f) < .5f ? 1 : -1;
        static float Tri(float ph) { float p = ph % 1f; return p < .5f ? p * 4 - 1 : 3 - p * 4; }

        static AudioClip Make(string id, float sec, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(sec * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1);
            var c = AudioClip.Create(id, n, 1, SR, false);
            c.SetData(d, 0);
            clips[id] = c;
            return c;
        }

        // nốt có bao (attack nhanh, tắt dần)
        static float Note(float t, float start, float len, float hz, int wave, float vol)
        {
            float x = t - start;
            if (x < 0 || x > len) return 0;
            float env = Mathf.Min(1, x * 200) * Mathf.Exp(-x * 5f / len);
            float ph = x * hz;
            float w = wave == 0 ? Mathf.Sin(ph * Mathf.PI * 2) : wave == 1 ? Sq(ph) * .5f : Tri(ph);
            return w * env * vol;
        }

        static void Build()
        {
            Make("coin", .35f, t => Note(t, 0, .08f, 988, 1, .5f) + Note(t, .07f, .28f, 1319, 1, .5f));
            Make("pick", .25f, t => Note(t, 0, .08f, 523, 2, .5f) + Note(t, .06f, .08f, 659, 2, .5f) + Note(t, .12f, .12f, 784, 2, .5f));
            Make("click", .04f, t => Mathf.Sin(t * 1200 * Mathf.PI * 2) * (1 - t / .04f) * .35f);
            Make("select", .08f, t => Sq(t * Mathf.Lerp(660, 990, t / .08f)) * .2f * (1 - t / .08f));
            Make("toast", .12f, t => Mathf.Sin(t * 880 * Mathf.PI * 2) * Mathf.Exp(-t * 30) * .4f);
            Make("win", .7f, t => Note(t, 0, .14f, 523, 1, .4f) + Note(t, .12f, .14f, 659, 1, .4f) + Note(t, .24f, .14f, 784, 1, .4f) + Note(t, .36f, .34f, 1047, 1, .45f));
            Make("lose", .7f, t => Note(t, 0, .2f, 392, 2, .5f) + Note(t, .18f, .2f, 330, 2, .5f) + Note(t, .36f, .34f, 262, 2, .55f));
            Make("cash", .45f, t => Noise() * Mathf.Exp(-t * 40) * .4f + Note(t, .05f, .35f, 1568, 1, .3f) + Note(t, .05f, .35f, 2093, 0, .3f));
            Make("horn", .32f, t => (Sq(t * 400) + Sq(t * 504)) * .16f * Mathf.Min(1, (.32f - t) * 30));
            // bản 1.3: trống lân, pháo hoa, ba loại còi lạ
            Make("drum", .45f, t => Mathf.Sin(t * (118 - t * 90) * Mathf.PI * 2) * Mathf.Exp(-t * 11) * .95f + Noise() * Mathf.Exp(-t * 70) * .3f);
            float fw = 0;
            Make("boom", 1.4f, t => { fw += (Noise() - fw) * .12f; return Mathf.Sin(t * (80 - t * 30) * Mathf.PI * 2) * Mathf.Exp(-t * 9) * .7f + fw * Mathf.Exp(-t * 4) * 1.2f + (t > .25f && rng.NextDouble() < .02 ? Noise() * .5f * Mathf.Exp(-t * 2) : 0); });
            float dk = 0;
            Make("coi-vit", .5f, t => { float x = t % .25f; dk += Mathf.Lerp(520, 330, x / .2f) / SR; return x > .2f ? 0 : (Sq(dk) * .25f + Tri(dk * 2.01f) * .25f) * Mathf.Min(1, (.2f - x) * 40) * (.7f + .3f * Mathf.Sin(t * 260)); });
            float rk = 0;
            Make("coi-ga", 1.15f, t =>
            {
                float hz = t < .14f ? 620 : t < .3f ? 780 : t < .75f ? Mathf.Lerp(900, 1080, (t - .3f) / .2f) : Mathf.Lerp(1000, 520, (t - .75f) / .4f);
                rk += hz * (1 + .02f * Mathf.Sin(t * 44)) / SR;
                bool gap = t > .12f && t < .15f || t > .27f && t < .3f;
                return gap ? 0 : (Sq(rk) * .18f + Tri(rk) * .3f) * Mathf.Min(1, (1.15f - t) * 8);
            });
            Make("coi-tau", 1.3f, t => (Tri(t * 277) + Tri(t * 330) + Tri(t * 415) + Tri(t * 494) * .6f) * .2f * Mathf.Min(1, t * 12) * Mathf.Min(1, (1.3f - t) * 5));
            float lp = 0;
            Make("crash", .5f, t => { lp += (Noise() - lp) * .25f; return lp * Mathf.Exp(-t * 7) * 1.3f + Mathf.Sin(t * 70 * Mathf.PI * 2) * Mathf.Exp(-t * 9) * .6f; });
            float lp2 = 0;
            Make("skid", .35f, t => { lp2 += (Noise() - lp2) * .5f; return (lp2 * .5f + Mathf.Sin(t * 1900 * Mathf.PI * 2 + Mathf.Sin(t * 37) * 3) * .12f) * Mathf.Min(1, (.35f - t) * 10); });
            float lp3 = 0;
            Make("splash", .35f, t => { lp3 += (Noise() - lp3) * .15f; return lp3 * Mathf.Exp(-t * 8) * 1.4f; });
            // bản 2.1: tiếng mèo kêu (mèo đi lạc gọi)
            float mk = 0, ml = 0;
            Make("meo", .62f, t =>
            {
                float u = t / .62f, hz = u < .25f ? Mathf.Lerp(520, 830, u / .25f) : u < .6f ? 830 : Mathf.Lerp(830, 560, (u - .6f) / .4f); // m-e-o: lên rồi xuống
                mk += hz * (1 + .012f * Mathf.Sin(t * 34)) / SR;
                float open = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI); // miệng mở ra rồi khép lại: nhiều hoạ âm ở giữa
                float s = Mathf.Sin(mk * Mathf.PI * 2) * .5f + Mathf.Sin(mk * Mathf.PI * 4) * .32f * open + Mathf.Sin(mk * Mathf.PI * 6) * .2f * open * open;
                ml += (s - ml) * .55f;
                return ml * .55f * Mathf.Min(1, t * 22) * Mathf.Min(1, (.62f - t) * 9);
            });
            Make("cluck", .3f, t => Sq(t * (620 + 500 * Mathf.Abs(Mathf.Sin(t * 21)))) * .22f * (t < .07f || t > .11f ? 1 : 0) * Mathf.Min(1, (.3f - t) * 12));
            Make("shutter", .18f, t => Noise() * (t < .03f ? 1 : t > .09f && t < .12f ? .8f : 0) * .5f);
            Make("whistle", .5f, t => Mathf.Sin(t * (2400 + Mathf.Sin(t * 60) * 120) * Mathf.PI * 2) * .25f * Mathf.Min(1, (.5f - t) * 20));

            // nhạc sống đám cưới: một câu nhạc vui nghe từ xa, kèm trống bập bùng; gọi lặp lại sau WEDDING_LEN giây
            float[] wed = { 523, 659, 784, 659, 880, 784, 659, 587, 523, 587, 659, 784, 659, 587, 523, 392 };
            Make("wedding", WEDDING_LEN, t =>
            {
                float v = 0, st = WEDDING_LEN / 16;
                int i = Mathf.Min(15, (int)(t / st));
                v += Note(t, i * st, st * .95f, wed[i], 1, .42f);
                float b = t % (st * 2);
                v += Mathf.Sin(b * (95 - b * 120) * Mathf.PI * 2) * Mathf.Exp(-b * 14) * .5f;
                if (i % 2 == 1) v += Noise() * Mathf.Exp(-(t - i * st) * 40) * .18f;
                return v;
            });
            // nhạc nhảy của nhóm livestream: trống dồn và câu nhạc ngắn lặp lại
            float[] hook = { 659, 0, 659, 784, 0, 988, 880, 784 };
            Make("beat", BEAT_LEN, t =>
            {
                float st = BEAT_LEN / 8, b = t % (st * 2);
                int i = Mathf.Min(7, (int)(t / st));
                float v = Mathf.Sin(b * (110 - b * 150) * Mathf.PI * 2) * Mathf.Exp(-b * 12) * .55f;
                if (hook[i] > 0) v += Note(t, i * st, st * .8f, hook[i], 1, .35f);
                if (i % 2 == 1) v += Noise() * Mathf.Exp(-(t - i * st) * 30) * .25f;
                return v;
            });
            // trâu bò rống: giọng trầm, lên rồi xuống
            float mph = 0;
            Make("moo", 1.1f, t =>
            {
                mph += (95 + 45 * Mathf.Sin(Mathf.Min(1, t / .9f) * Mathf.PI)) / SR;
                return (Tri(mph) * .5f + Sq(mph) * .22f) * Mathf.Min(1, t * 9) * Mathf.Min(1, (1.1f - t) * 4);
            });
            // xe độ rú ga
            float rph = 0;
            Make("rev", .9f, t =>
            {
                rph += Mathf.Lerp(70, 210, Mathf.Abs(Mathf.Sin(t * 6.5f))) / SR;
                return (Sq(rph) * .3f + Noise() * .1f) * Mathf.Min(1, (.9f - t) * 6) * Mathf.Min(1, t * 20);
            });

            // tiếng máy: 1 giây, số chu kỳ nguyên nên lặp không vấp
            Make("engine", 1f, t =>
            {
                float ph = t * 55;
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(ph * Mathf.PI)), 6);
                return (pulse * .7f + Mathf.Sin(ph * Mathf.PI * 4) * .15f) * .6f - .2f;
            });
            float r1 = 0, r2 = 0;
            Make("rain", 3f, t =>
            {
                r1 += (Noise() - r1) * .35f; r2 += (r1 - r2) * .35f;
                float edge = Mathf.Min(1, Mathf.Min(t, 3 - t) * 4); // mép mềm cho vòng lặp
                return (r1 - r2) * 1.4f * edge + (rng.NextDouble() < .0015 ? Noise() * .5f : 0);
            });
            BuildMusic();
        }

        // nhạc nền: 8 ô nhịp, 92 BPM, vòng hợp âm Am - F - C - G, giai điệu ngũ cung
        static void BuildMusic()
        {
            const float bpm = 92, beat = 60f / bpm;
            int bars = 8;
            float len = bars * 4 * beat;
            float[][] chords = { new[] { 220f, 261.6f, 329.6f }, new[] { 174.6f, 220f, 261.6f }, new[] { 261.6f, 329.6f, 392f }, new[] { 196f, 246.9f, 293.7f } };
            float[] bass = { 110f, 87.3f, 130.8f, 98f };
            float[] scale = { 440f, 523.3f, 587.3f, 659.3f, 784f, 880f };
            var rnd = new System.Random(2026);
            var mel = new List<(float st, float hz, float l)>();
            int idx = 2;
            for (int e = 0; e < bars * 8; e++)
            {
                if (rnd.NextDouble() < .35) continue;
                idx = Mathf.Clamp(idx + rnd.Next(-2, 3), 0, scale.Length - 1);
                mel.Add((e * beat / 2, scale[idx], beat * (rnd.NextDouble() < .3 ? 1f : .5f)));
            }
            int n = Mathf.CeilToInt(len * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                int bar = (int)(t / (4 * beat)) % 4;
                float inBeat = t % beat;
                float v = 0;
                // bass mỗi phách
                v += Mathf.Sin(inBeat * bass[bar] * Mathf.PI * 2) * Mathf.Exp(-inBeat * 3) * .22f;
                // pad hợp âm
                foreach (var hz in chords[bar]) v += Tri(t * hz * .5f) * .035f;
                // hi-hat phách lẻ
                float off = (t + beat / 2) % beat;
                if (off < .03f) v += Noise() * (1 - off / .03f) * .05f;
                d[i] = v;
            }
            foreach (var m in mel)
            {
                int a = (int)(m.st * SR), b = Mathf.Min(n, (int)((m.st + m.l) * SR));
                for (int i = a; i < b; i++)
                {
                    float x = (i - a) / (float)SR;
                    d[i] += Tri(x * m.hz) * Mathf.Min(1, x * 300) * Mathf.Exp(-x * 4) * .12f;
                }
            }
            // làm mềm chỗ nối vòng
            for (int i = 0; i < 400; i++) { float k = i / 400f; d[i] *= k; d[n - 1 - i] *= k; }
            var c = AudioClip.Create("music", n, 1, SR, false);
            c.SetData(d, 0);
            clips["music"] = c;
        }
    }
}
