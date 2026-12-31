// Bản 2.1 đợt 2: nhạc cụ trong phòng đánh được (Toys.cs mở). Đàn piano, organ, đàn đồ chơi, đàn hạc: NhacScreen. Dàn trống, trống nhỏ: DrumScreen. Guitar: GuitarScreen.
//   Đánh tự do lúc nào cũng được. "Nghe mẫu" thì đàn tự đánh; "Tập theo" thì sáng phím kế tiếp, sai không sao, không tính giờ. Đánh hết bài là thuộc ("sg:<mã>" số lần).
//   "Thu bài": ghi lại tối đa 24 nốt tự nghĩ, đặt làm chuông báo tin của điện thoại được ("tnn" số nốt, "tn<i>" = nốt * 10000 + chờ (1/100 giây), "tni" loại đàn, "tnring").
//   Mèo ngồi trên nắp đàn nghe, khách đang ghé thì khen một câu.
// Bài: nhạc cổ điển và dân ca hết hạn bản quyền, chỉ có nốt, không có lời. Dân ca Việt đối chiếu hai nguồn cảm âm (camamviet.com, hocthoisao.com, saotrucviet.com, topcamam.net, khaithieugia.blogspot.com),
//   nhịp tự chia lại cho dễ tập.
// Tiếng đàn tạo bằng code, từng nốt một, lúc bấm lần đầu (Synth).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Synth
    {
        const int SR = 22050;
        public const int PIANO = 0, ORGAN = 1, FLUTE = 2, BELL = 3, TOY = 4, HARP = 5, GUITAR = 6, ELEC = 7;
        class Voice { public AudioSource s; public float vol, rel = -1, relLen; public int tag; }
        static readonly List<Voice> pool = new List<Voice>(); static int turn;
        static readonly Dictionary<string, (AudioClip c, float rate)> clips = new Dictionary<string, (AudioClip, float)>();
        static System.Random rng = new System.Random(11);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { pool.Clear(); clips.Clear(); turn = 0; played = 0; giong = null; gVol = gDich = 0; gKhung = -99; }
        public static int played; // bài tự thử: đã phát bao nhiêu tiếng

        static Voice Take(int tag)
        {
            var go = Game.I == null ? null : Game.I.gameObject; if (go == null) return null;
            if (pool.Count == 0 || pool[0].s == null) { pool.Clear(); for (int i = 0; i < 12; i++) pool.Add(new Voice { s = go.AddComponent<AudioSource>() }); }
            if (tag != 0) foreach (var v in pool) if (v.tag == tag) { v.tag = 0; v.rel = .06f; v.relLen = .06f; } // cùng phím bấm lại: tiếng cũ tắt nhanh
            foreach (var v in pool) if (!v.s.isPlaying) return v;
            turn = (turn + 1) % pool.Count; return pool[turn];
        }
        static void Go((AudioClip c, float rate) k, float vol, int tag, bool loop = false, float fade = -1)
        {
            played++; var v = Take(tag); if (v == null || k.c == null) return;
            v.tag = tag; v.vol = vol; v.rel = v.relLen = fade; v.s.clip = k.c; v.s.loop = loop; v.s.pitch = k.rate; v.s.volume = vol * Sfx.fxVol; v.s.Play();
        }
        /// <summary>nhấc phím: tiếng tắt dần trong sec giây</summary>
        public static void Release(int tag, float sec) { foreach (var v in pool) if (v.tag == tag && tag != 0 && v.rel < 0) { v.rel = v.relLen = sec; v.tag = 0; } }
        public static void StopAll() { foreach (var v in pool) if (v.s != null && v.s.isPlaying && v.rel < 0) { v.rel = v.relLen = .25f; v.tag = 0; } }
        public static void Tick(float dt)
        {
            HatTick(dt); foreach (var v in pool)
            {
                if (v.s == null || v.rel < 0) continue;
                v.rel -= dt; if (v.rel <= 0) { v.s.Stop(); v.s.loop = false; v.rel = -1; } else v.s.volume = v.vol * Sfx.fxVol * v.rel / v.relLen;
            }
        }

        public static float Hz(int midi) => 440 * Mathf.Pow(2, (midi - 69) / 12f);
        public static bool Holds(int kind) => kind == ORGAN || kind == FLUTE;
        /// <summary>một nốt; tag khác 0 thì nhấc phím được (Release)</summary>
        public static void Note(int kind, int midi, float vol = .8f, int tag = 0) => Go(Clip(kind, midi), vol, tag, Holds(kind) && tag != 0, Holds(kind) && tag == 0 ? .95f : -1); // tiếng organ, sáo ngân hoài: không ai nhấc phím thì tự tắt dần
        /// <summary>tạo sẵn một nốt chưa có; false nếu có rồi (gọi mỗi khung một nốt lúc mới mở đàn)</summary>
        public static bool Warm(int kind, int midi) { if (clips.ContainsKey(kind + ":" + midi)) return false; Clip(kind, midi); return true; }

        static (AudioClip, float) Clip(int kind, int midi)
        {
            string id = kind + ":" + midi; if (clips.TryGetValue(id, out var k)) return k;
            float f = Hz(midi), rate = 1; float[] d;
            switch (kind)
            {
                case ORGAN: d = Loop(f, new[] { (1, 1f), (2, .55f), (3, .32f), (4, .2f), (6, .1f), (8, .06f) }, 0, 5, .06f, out rate); break;
                case FLUTE: d = Loop(f, new[] { (1, 1f), (2, .16f), (3, .05f) }, .0045f, 5, .1f, out rate); break;
                case BELL: d = new float[(int)(SR * 1.6f)]; Add(d, f, .7f, 3.2f); Add(d, f * 2.76f, .25f, 6); Add(d, f * 5.4f, .12f, 12); Shape(d, .55f, .002f); break;
                case TOY: d = new float[(int)(SR * .9f)]; Add(d, f * 2, .6f, 6); Add(d, f * 2 * 2.76f, .3f, 13); Add(d, f, .2f, 9); Click(d, .25f, 90); Shape(d, .55f, .001f); break;
                case HARP: d = Pluck(f, 2.4f, .9985f, 3, out rate); Shape(d, .62f, .001f); break;
                case GUITAR: d = Pluck(f, 2, .9965f, 1, out rate); Shape(d, .6f, .001f); break;
                case ELEC:
                    d = Pluck(f, 2.2f, .9982f, 1, out rate); float lp = 0;
                    for (int i = 0; i < d.Length; i++) { lp += ((float)Math.Tanh(d[i] * 9) - lp) * .42f; d[i] = lp; }
                    Shape(d, .34f, .002f); break;
                default:
                    d = new float[(int)(SR * (midi < 60 ? 2.6f : 2.1f))]; var amp = new[] { 1f, .6f, .33f, .24f, .12f, .09f, .05f, .03f };
                    for (int n = 1; n <= amp.Length; n++) { float fk = f * n * Mathf.Sqrt(1 + .0005f * n * n); if (fk > SR * .45f) break; float dec = 1.2f + f / 800 + n * .45f; Add(d, fk, amp[n - 1] * .6f, dec * 3.2f, n); Add(d, fk, amp[n - 1] * .4f, dec, n); }
                    Click(d, .1f, 160); Shape(d, .62f, .003f); break;
            }
            return clips[id] = (Wave(id, d), rate);
        }
        static AudioClip Wave(string id, float[] d) { var c = AudioClip.Create("syn-" + id, d.Length, 1, SR, false); c.SetData(d, 0); return c; }

        // hình sin tắt dần, tính bằng truy hồi cho lẹ
        static void Add(float[] d, float f, float a, float dec, int ph = 0)
        {
            double w = 2 * Math.PI * f / SR, k = 2 * Math.Cos(w), y1 = Math.Sin(ph - w), y2 = Math.Sin(ph - 2 * w), e = a, r = Math.Exp(-dec / SR);
            for (int i = 0; i < d.Length; i++) { double y = k * y1 - y2; y2 = y1; y1 = y; d[i] += (float)(y * e); e *= r; }
        }
        static void Click(float[] d, float a, float dec) { float lp = 0; for (int i = 0; i < Mathf.Min(d.Length, SR / 20); i++) { lp += ((float)rng.NextDouble() * 2 - 1 - lp) * .35f; d[i] += lp * a * Mathf.Exp(-dec * i / SR); } }
        // chuẩn âm lượng, vô êm, ra êm
        static void Shape(float[] d, float peak, float attack)
        {
            float m = .0001f; foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v)); int a = Mathf.Max(1, (int)(attack * SR)), o = Mathf.Min(d.Length / 4, SR / 12);
            for (int i = 0; i < d.Length; i++) d[i] *= peak / m * Mathf.Min(1, i / (float)a) * Mathf.Min(1, (d.Length - i) / (float)o);
        }
        // một giây, số chu kỳ nguyên nên lặp không vấp; vib: độ rung cao độ, trem: độ rung to nhỏ
        static float[] Loop(float f, (int n, float a)[] part, float vib, int hz, float trem, out float rate)
        {
            float fi = Mathf.Round(f); rate = f / fi; var d = new float[SR]; float sum = 0; foreach (var p in part) sum += p.a;
            for (int i = 0; i < SR; i++)
            {
                double t = i / (double)SR, ph = 2 * Math.PI * fi * t - vib * fi / hz * Math.Cos(2 * Math.PI * hz * t); double v = 0;
                foreach (var (n, a) in part) if (fi * n < SR * .45f) v += Math.Sin(ph * n) * a;
                d[i] = (float)(v / sum * .42 * (1 - trem * .5 + trem * .5 * Math.Sin(2 * Math.PI * hz * t)));
            }
            return d;
        }
        // dây gảy (Karplus-Strong); soft: lọc tiếng gảy cho êm mấy lần
        static float[] Pluck(float f, float sec, float damp, int soft, out float rate)
        {
            int L = Mathf.Max(8, Mathf.RoundToInt(SR / f - .5f)); rate = f / (SR / (L + .5f)); var d = new float[(int)(sec * SR)];
            var b = new float[L]; for (int i = 0; i < L; i++) b[i] = (float)rng.NextDouble() * 2 - 1;
            for (int s = 0; s < soft; s++) for (int i = 0; i < L; i++) b[i] = (b[i] + b[(i + 1) % L]) * .5f;
            float avg = 0; foreach (var v in b) avg += v / L; for (int i = 0; i < L; i++) b[i] -= avg;
            float prev = b[L - 1]; for (int i = 0, j = 0; i < d.Length; i++) { float x = b[j]; d[i] = x; b[j] = (x + prev) * .5f * damp; prev = x; j = j + 1 == L ? 0 : j + 1; }
            return d;
        }

        /// <summary>tiếng cào kéo trên cát: tiếng ồn lọc trầm, lên xuống nhẹ</summary>
        public static void Sand(float vol = .5f)
        {
            string id = "cat" + played % 3; if (!clips.TryGetValue(id, out var cl))
            {
                var d = new float[SR / 4]; float a = 0, b = 0; for (int i = 0; i < d.Length; i++) { a += ((float)rng.NextDouble() * 2 - 1 - a) * .55f; b += (a - b) * .12f; d[i] = (a - b) * Mathf.Sin(Mathf.PI * i / d.Length); }
                Shape(d, .22f, .03f); clips[id] = cl = (Wave(id, d), 1);
            }
            Go(cl, vol, 0);
        }

        // ---------- trống ----------
        public static readonly string[] Drums = { "chap1", "con", "cai", "tom1", "tom2", "chap2", "tung", "cac", "lac" };
        public static void Drum(int k, float vol = .9f)
        {
            string id = "d:" + Drums[k]; if (!clips.TryGetValue(id, out var cl)) clips[id] = cl = (Wave(id, DrumWave(Drums[k])), 1);
            Go(cl, vol, 0);
        }
        static float[] Sweep(float sec, float f0, float f1, float dec, float noise, float nd)
        {
            var d = new float[(int)(sec * SR)]; double ph = 0; float lp = 0;
            for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; ph += 2 * Math.PI * (f1 + (f0 - f1) * Math.Exp(-t * 18)) / SR; lp += ((float)rng.NextDouble() * 2 - 1 - lp) * .5f; d[i] = (float)Math.Sin(ph) * Mathf.Exp(-t * dec) + lp * noise * Mathf.Exp(-t * nd); }
            return d;
        }
        static float[] DrumWave(string k)
        {
            float[] d;
            if (k == "chap1" || k == "chap2" || k == "lac")
            {
                float sec = k == "chap1" ? 1.3f : k == "chap2" ? .7f : .07f, dec = k == "chap1" ? 3.2f : k == "chap2" ? 6 : 60; d = new float[(int)(sec * SR)]; float p = 0;
                for (int i = 0; i < d.Length; i++) { float n = (float)rng.NextDouble() * 2 - 1, t = i / (float)SR; d[i] = (n - p) * .5f * Mathf.Exp(-t * dec); p = n; }
                if (k != "lac") { Add(d, k == "chap1" ? 5210 : 6400, .1f, dec * 1.4f); Add(d, k == "chap1" ? 3170 : 4300, .08f, dec); }
                Shape(d, k == "lac" ? .22f : .42f, .0005f); return d;
            }
            d = k == "con" ? Sweep(.28f, 260, 185, 16, 1.1f, 17) : k == "cai" ? Sweep(.4f, 150, 48, 9, .12f, 90) : k == "tom1" ? Sweep(.45f, 250, 165, 8, .1f, 60) : k == "tom2" ? Sweep(.6f, 160, 92, 6.5f, .1f, 60)
                : k == "tung" ? Sweep(.75f, 170, 96, 5.5f, .25f, 55) : Sweep(.09f, 1250, 880, 48, .5f, 80);
            if (k == "tung") Add(d, 152, .35f, 9);
            Shape(d, k == "cac" ? .5f : .8f, .0008f); return d;
        }

        // ---------- giọng hát (MgHat.cs): một nguyên âm ngân liên tục, luyến lên xuống theo cao độ ----------
        static AudioSource giong; static float gDich, gVol, gMidi = 57; static int gKhung = -99;
        /// <summary>gọi mỗi khung lúc đang hát; vol 0, hay thôi gọi, thì tiếng tắt dần</summary>
        public static void Hat(float midi, float vol)
        {
            var go = Game.I == null ? null : Game.I.gameObject; if (go == null) return; gDich = vol; gMidi = midi; gKhung = Time.frameCount; if (giong != null) return;
            giong = go.AddComponent<AudioSource>(); giong.loop = true; giong.volume = 0; giong.clip = Wave("giong", Loop(220, new[] { (1, .8f), (2, 1f), (3, .8f), (4, .42f), (5, .34f), (6, .13f), (7, .06f), (8, .04f), (11, .05f), (12, .05f), (13, .03f) }, .008f, 5, .12f, out _));
        }
        static void HatTick(float dt)
        {
            if (giong == null) return; if (Time.frameCount - gKhung > 1) gDich = 0; gVol = Mathf.MoveTowards(gVol, gDich, dt * (gDich > gVol ? 7 : 4));
            if (gVol <= .001f) { if (giong.isPlaying) giong.Stop(); return; } giong.pitch = Mathf.Pow(2, (gMidi - 57) / 12f); giong.volume = gVol * Sfx.fxVol; if (!giong.isPlaying) giong.Play();
        }

        // ---------- tiếng của mấy món khác trong phòng ----------
        static void One(string id, float vol, Func<float[]> make) { if (!clips.TryGetValue(id, out var k)) clips[id] = k = (Wave(id, make()), 1); Go(k, vol, 0); }
        /// <summary>đồng hồ quả lắc, chum gốm</summary>
        public static void Bell(float f) => One("bell" + (int)f, .6f, () => { var d = new float[(int)(SR * 2.4f)]; foreach (var (m, a, e) in new[] { (.5f, .25f, .9f), (1f, 1f, 1.5f), (1.19f, .35f, 2.2f), (1.5f, .2f, 2.4f), (2f, .4f, 2.8f), (2.74f, .2f, 4f), (4.1f, .1f, 7f) }) Add(d, f * m, a, e); Shape(d, .6f, .002f); return d; });
        /// <summary>đồng hồ cúc cu: hai nốt sáo, nốt sau thấp hơn</summary>
        public static void Cuckoo() => One("cuccu", .32f, () =>
        {
            var d = new float[(int)(SR * .8f)]; void N(float at, float len, float f) { int a = (int)(at * SR), n = (int)(len * SR); double p = 0; for (int i = 0; i < n && a + i < d.Length; i++) { float t = i / (float)SR, u = i / (float)n; p += 2 * Math.PI * f * (1 + .01f * Mathf.Exp(-t * 30)) / SR; d[a + i] += (float)(Math.Sin(p) + .18 * Math.Sin(2 * p) + .06 * Math.Sin(3 * p) + ((float)rng.NextDouble() * 2 - 1) * .05) * Mathf.Min(1, t * 60) * Mathf.Min(1, (1 - u) * 5); } }
            N(0, .2f, 784); N(.29f, .42f, 622); Shape(d, .5f, .004f); return d;
        });
        /// <summary>micro đứng gần loa</summary>
        public static void Screech() => One("hu", .3f, () => { var d = new float[(int)(SR * .9f)]; double p = 0; for (int i = 0; i < d.Length; i++) { float u = i / (float)d.Length; p += 2 * Math.PI * (1080 + 170 * u) / SR; d[i] = (float)(Math.Sin(p) + .4 * Math.Sin(p * 2.01)) * Mathf.Min(1, u * 5) * Mathf.Min(1, (1 - u) * 7); } Shape(d, .5f, .01f); return d; });
        /// <summary>TV sọc nhiễu</summary>
        public static void Static() => One("xe", .3f, () => { var d = new float[(int)(SR * 1.8f)]; float lp = 0; for (int i = 0; i < d.Length; i++) { lp += ((float)rng.NextDouble() * 2 - 1 - lp) * .6f; float t = i / (float)SR; d[i] = lp * (.6f + .4f * Mathf.Sin(t * 21)) * Mathf.Exp(-t * 1.6f) + Mathf.Sin(t * 120 * 6.2832f) * .1f * Mathf.Exp(-t * 2); } Shape(d, .5f, .01f); return d; });
        /// <summary>đồ ăn chạm vỉ nóng kêu xèo</summary>
        public static void Xeo(float vol = .3f) => One("xeo", vol, () => { var d = new float[(int)(SR * .9f)]; float p = 0; for (int i = 0; i < d.Length; i++) { float n = (float)rng.NextDouble() * 2 - 1, t = i / (float)SR; d[i] = (n - p) * Mathf.Exp(-t * 4.2f) * (.55f + .45f * Mathf.Sin(t * 47) * Mathf.Sin(t * 31)); p = n; } Shape(d, .34f, .006f); return d; });
        /// <summary>máy pha cà phê xì hơi</summary>
        public static void Steam() => One("xi", .4f, () => { var d = new float[(int)(SR * 1.7f)]; float a = 0, b = 0; for (int i = 0; i < d.Length; i++) { float n = (float)rng.NextDouble() * 2 - 1; a += (n - a) * .7f; b += (a - b) * .2f; float u = i / (float)d.Length; d[i] = (a - b) * Mathf.Min(1, u * 8) * (u < .75f ? 1 : (1 - u) * 4) * (.8f + .2f * Mathf.Sin(u * 90)); } Shape(d, .5f, .01f); return d; });
        /// <summary>tiếng hù ma rẻ tiền trong đoàn kịch</summary>
        public static void Spook() => One("ma", .4f, () => { var d = new float[(int)(SR * 1.3f)]; double p = 0; for (int i = 0; i < d.Length; i++) { float u = i / (float)d.Length, t = i / (float)SR; p += 2 * Math.PI * (330 + 260 * Mathf.Sin(u * Mathf.PI) + 14 * Mathf.Sin(t * 38)) / SR; d[i] = (float)(Math.Sin(p) + .2 * Math.Sin(2 * p)) * Mathf.Min(1, u * 6) * Mathf.Min(1, (1 - u) * 4); } Shape(d, .5f, .01f); return d; });
    }

    public class Song
    {
        public string id, name; public int bpm; public float pick, cb; // bpm: số đơn vị mỗi phút; pick: nốt lấy đà; cb: mỗi hợp âm dài mấy đơn vị
        public readonly List<(int midi, float len)> notes = new List<(int, float)>(); public readonly List<int> rows = new List<int>(); public string[] chords;
        public bool Known => Life.N("sg:" + id) > 0;
        public float Len { get { float s = 0; foreach (var n in notes) s += n.len; return s; } }
    }

    public static class Songs
    {
        static readonly Tr<Song[]> _All = new Tr<Song[]>(() => new[]
        {
            S("sao", Lang.T("Ngôi sao nhỏ"), 110, "c c g g a a g2 | f f e e d d c2 | g g f f e e d2 | g g f f e e d2 | c c g g a a g2 | f f e e d d c2", 2, "C C F C F C G C C F C G C F C G C C F C F C G C"),
            S("buom", Lang.T("Kìa con bướm vàng"), 120, "g a b g g a b g | b C D2 b C D2 | D.5 E.5 D.5 C.5 b g D.5 E.5 D.5 C.5 b g | g d g2 g d g2", 4, "G G G G G G G G"),
            S("hoanca", Lang.T("Khúc hoan ca (Beethoven)"), 120, "e e f g g f e d | c c d e e1.5 d.5 d2 | e e f g g f e d | c c d e d1.5 c.5 c2", 2, "C C G G C C C G C C G G C C G C"),
            S("kimthang", Lang.T("Bắc kim thang"), 210, "E D C2 g C D a | a C g2 g g C a | E E g2 a g a E | E E E2 a a C D | D D D2 E E a g | C g a2 C g E C g2 C2", 4, "C Am C Am C Am C Dm G C Am C C"),
            S("sinhnhat", Lang.T("Chúc mừng sinh nhật"), 110, "g.75 g.25 a g C b2 | g.75 g.25 a g D C2 | g.75 g.25 G E C b a | F.75 F.25 E C D C3", 3, "C G G C C F C C", 1),
            S("chuong", Lang.T("Chuông ngân (Jingle Bells)"), 170, "e e e2 e e e2 e g c1.5 d.5 e4 | f f f1.5 f.5 f e e e.5 e.5 e d d e d2 g2 | e e e2 e e e2 e g c1.5 d.5 e4 | f f f1.5 f.5 f e e e.5 e.5 g g f d c4", 4, "C C C C F C G G C C C C F C G C"),
            S("caybong", Lang.T("Lý cây bông"), 170, "D.5 C.5 D D C.5 D.5 F a C a C2 D.5 C.5 a.5 C.5 D4 | D D C f C2 a.5 C.5 D.5 C.5 a.5 C.5 D3 | g a.5 C.5 a g.5 f.5 d2 f c d.5 f.5 g.5 a.5 g2 | g a.5 C.5 a g.5 f.5 d2 f c d.5 f.5 g.5 a.5 g2", 4, "Dm F C Dm Dm C Dm C Dm C C Dm C"),
            S("cola", Lang.T("Cò lả"), 150, "C2 g2 g C a2 a C a2 | g2 f2 c f g C g2 a2 a C f2 | f C a2 g.5 a.5 C f2 g f f2 a.5 g.5 f g2 | c f.5 g.5 a2 C a.5 g.5 f2 c f.5 g.5 a2 C a.5 g.5 f2", 4, "C F F F F C F F F C C F F F F"),
            S("trongcom", Lang.T("Trống cơm"), 220, "g g C C C2 g2 g g C C | C C g f g g3 C C g f g g3 | C C D C D E3 C C D C D E3 | E E g a.5 g.5 a.5 g.5 a C2 C C a g.5 a.5 g a C a g4 | g g C2 C C g.5 a.5 C g g C2 C C g.5 a.5 C5", 4, "C C C C G C G C C C C C F F C G C Am C F C"),
            S("demthanh", Lang.T("Đêm thánh vô cùng"), 96, "g1.5 a.5 g e3 g1.5 a.5 g e3 | D2 D b3 C2 C g3 | a2 a C1.5 b.5 a g1.5 a.5 g e3 | a2 a C1.5 b.5 a g1.5 a.5 g e3 | D2 D F1.5 D.5 b C3 E3 | C1.5 g.5 e g1.5 f.5 d c6", 3, "C C C C G G C C F F C C F F C C G G C C C G C C"),
            S("tambiet", Lang.T("Tạm biệt (Auld Lang Syne)"), 100, "g C1.5 C.5 C E D1.5 C.5 D E | C1.5 C.5 E G A3 A | G1.5 E.5 E C D1.5 C.5 D E | C1.5 a.5 a g C4", 4, "C G C F C G F C", 1),
            S("tayao", Lang.T("Tay áo xanh (Greensleeves)"), 150, "a C2 D E1.5 F.5 E D2 b g1.5 a.5 b | C2 a a1.5 g#.5 a b2 g# e2 a | C2 D E1.5 F.5 E D2 b g1.5 a.5 b | C1.5 b.5 a g#1.5 f#.5 g# a3 a3", 3, "Am Am G G Am Am E E Am Am G G Am E Am Am", 1),
            S("elise", Lang.T("Thư gửi Elise (Beethoven)"), 230, "E D# E D# E b D C | a3 c e a b3 e g# b | C3 e E D# E D# E b D C | a3 c e a b3 e C b a6", 6, "- Am E Am - Am E Am", 2),
            S("canon", Lang.T("Canon (Pachelbel)"), 170, "E4 D4 C4 b4 a4 g4 a4 b4 | G E.5 F.5 G E.5 F.5 G.5 g.5 a.5 b.5 C.5 D.5 E.5 F.5 | E C.5 D.5 E e.5 f.5 g.5 a.5 g.5 f.5 g.5 e.5 f.5 g.5 | f a.5 g.5 f e.5 d.5 e.5 d.5 c.5 d.5 e.5 f.5 g.5 a.5 | f a.5 g.5 a b.5 C.5 g.5 a.5 b.5 C.5 D.5 E.5 F.5 G.5 E4", 4, "C G Am Em F C F G C G Am Em F C F G C"),
        });
        public static Song[] All => _All.V;
        public static int Known { get { int n = 0; foreach (var s in All) if (s.Known) n++; return n; } }

        /// <summary>hộp nhạc tự đánh một bài, cao hơn một quãng, chậm dần về cuối như sắp hết dây cót. alive đổi giá trị thì thôi. Trả về số giây</summary>
        public static float Auto(string id, float wait, Func<int> alive)
        {
            var s = Array.Find(All, x => x.id == id); int tok = alive(); float t = wait, all = s.Len, at = 0;
            foreach (var n in s.notes) { int m = n.midi + 12; Toys.After(t, () => { if (alive() == tok) Synth.Note(Synth.BELL, m, .34f); }); at += n.len; float u = Mathf.Max(0, at / all - .7f) / .3f; t += n.len * 60f / s.bpm * (1.1f + u * u * .7f); }
            return t + .6f;
        }

        // chữ thường: quãng thấp (Đô 60), chữ hoa: quãng cao (Đô 72); # thăng; số: độ dài; |: qua hàng mới trên bảng
        static Song S(string id, string name, int bpm, string mel, float cb, string chords, float pick = 0)
        {
            var s = new Song { id = id, name = name, bpm = bpm, cb = cb, pick = pick, chords = chords.Split(' ') }; s.rows.Add(0);
            foreach (var t in mel.Split(' '))
            {
                if (t == "|") { s.rows.Add(s.notes.Count); continue; }
                int m = 60 + "c d ef g a b".IndexOf(char.ToLower(t[0])) + (char.IsUpper(t[0]) ? 12 : 0), i = 1; if (t.Length > 1 && t[1] == '#') { m++; i++; }
                s.notes.Add((m, i < t.Length ? float.Parse(t.Substring(i), System.Globalization.CultureInfo.InvariantCulture) : 1));
            }
            return s;
        }

        static readonly Tr<string[]> _Do = new Tr<string[]>(() => new[] { Lang.T("Đô"), Lang.T("Đô#"), Lang.T("Rê"), Lang.T("Rê#"), "Mi", "Fa", Lang.T("Fa#"), "Sol", Lang.T("Sol#"), "La", Lang.T("La#"), Lang.T("Si") });
        public static string Name(int midi) => _Do.V[midi % 12];
        static readonly Color32[] Cols = { Pal.RedLight, Pal.RedLight, Pal.Orange, Pal.Orange, Pal.WallY, Pal.LeafLight, Pal.LeafLight, Pal.TealLight, Pal.TealLight, new Color32(120, 170, 232, 255), new Color32(120, 170, 232, 255), new Color32(186, 146, 222, 255) };
        public static Color32 Col(int midi) => Cols[midi % 12];

        /// <summary>nốt nền của một hợp âm "Am": gốc ở quãng 3, thứ hay trưởng</summary>
        public static int[] Chord(string s) { if (s == "-") return new int[0]; int r = 48 + "c d ef g a b".IndexOf(char.ToLower(s[0])); if (r > 55) r -= 12; return new[] { r, r + 7, r + (s.EndsWith("m") ? 15 : 16) }; }

        // ---------- bài tự chế, chuông điện thoại ----------
        public const int MAX = 24;
        public static int MineN => Life.N("tnn");
        public static int MineKind => Life.N("tni");
        public static (int midi, float wait) MineAt(int i) { int v = Life.N("tn" + i); return (v / 10000, v % 10000 / 100f); }
        public static void Keep(List<(int midi, float wait)> l, int kind)
        {
            for (int i = 0; i < MAX; i++) if (i < l.Count) Life.Set("tn" + i, l[i].midi * 10000 + Mathf.Clamp(Mathf.RoundToInt(l[i].wait * 100), 0, 9999)); else Life.Del("tn" + i);
            Life.Set("tnn", l.Count); Life.Set("tni", kind);
        }
        public static bool Ring { get => RealTime.On && Life.N("tnring") > 0 && MineN > 0; set { if (value) Life.Set("tnring", 1); else Life.Del("tnring"); } }
        /// <summary>điện thoại báo tin: đánh mấy nốt đầu của bài tự chế, dài nhất 2 giây</summary>
        public static bool PlayRing()
        {
            if (!Ring) return false;
            float t = 0; for (int i = 0; i < Mathf.Min(8, MineN); i++) { var (m, w) = MineAt(i); if (i > 0) t += Mathf.Min(w, .5f); if (t > 2) break; int mm = m; Toys.After(t, () => Synth.Note(MineKind, mm, .5f)); }
            return true;
        }
    }

    // khung chung: bảng gỗ, nút, mèo với khách ngồi nghe, thuộc bài
    public abstract class NhacBase : IMinigame, IPadBook
    {
        protected readonly Game g; protected readonly string id; protected int frames; protected float T; float cheer; string say; float sayT; int won;
        protected NhacBase(Game g, string id) { this.g = g; this.id = id; var it = Room.Items().Find(z => z.key == id); if (it != null) RoomCats.Watch(it.Pos, 900, 4); }
        public virtual void Key(int n) { }
        public abstract void Draw(Ui u, float dt);
        protected void Close() { Synth.StopAll(); Sfx.Play("click"); g.ui.minigame = null; g.home?.PeekAt(null); g.home?.EndDoing(); RoomCats.Unwatch(); if (won > 0) RoomCats.Love(); }
        protected bool Begin(Ui u, float dt, string right, out Vector2Int ms, out bool click)
        {
            frames++; T += dt; cheer -= dt; sayT -= dt; g.home?.Idle(dt); ms = Inp.Mouse2; click = frames > 2 && Inp.Click; var c = u.c;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return false; }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Town.Def(id)?.name ?? "", 38, 14, Pal.White, 0); c.TextOutlined(u.F10, right, 602, 16, Pal.WallYLight, 2);
            return true;
        }
        protected static bool Btn(Ui u, Canvas32 c, RectInt r, string s, bool on, Vector2Int ms, bool click)
        {
            bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv || on); c.TextOutlined(u.F10, u.Fit(u.F10, s, r.width - 6), r.x + r.width / 2, r.y + (r.height - 14) / 2, on ? Pal.WallYLight : Pal.White, 1); return click && hv;
        }
        protected static void Panel(Canvas32 c, int x, int y, int w, int h) { c.Fill(x, y, w, h, Pal.Outline); c.Fill(x + 1, y + 1, w - 2, h - 2, MarketUi.Paper); }

        /// <summary>mình ra ngồi (đứng) sau món đồ, màn hiện một khung nhìn vô phòng quanh món đó</summary>
        protected static void Behind(Game g, string id, int up, int w, int h, bool sit)
        {
            var it = Room.Items().Find(z => z.key == id); if (it == null || g.home == null) return; var p = it.Pos;
            g.home.Begin(new HomeScene.Doing { at = new Vector2(p.x, p.y - up * 3 + (sit ? 21 : 0)), layer = p.y - 1, dir = TopView.DOWN, len = 1e9f, sit = sit }); g.home.PeekAt(id, w, h);
        }

        static readonly Tr<string[]> _Praise = new Tr<string[]>(() => new[] { Lang.T("Ủa, nghe hay à nghen."), Lang.T("Đánh thêm bài nữa đi."), Lang.T("Khúc giữa nghe quen ghê."), Lang.T("Tập hồi nào mà lẹ dữ vậy?"), Lang.T("Ngồi nghe mà quên giờ về luôn.") });
        /// <summary>mèo ngồi thành hàng trên nắp đàn, khách đứng kế bên; x: mép phải</summary>
        protected void Crowd(Ui u, Canvas32 c, int x, int feet, int max = 4)
        {
            if (g.home == null) { for (int i = 0; i < Mathf.Min(max, 2); i++) { int q = x - 16 - i * 40; TopView.Shadow(c, q, feet, 9); TopView.Person(c, i == 0 ? "ped-my" : "ped-nhoc", TopView.DOWN, cheer > 0 ? (int)(T * 6) % 4 : 1, q, feet); if (cheer > 0) Toys.EmoAt(c, Toys.HEART, q, feet - 60 - (int)(T * 3 + i) % 2 * 2, T); } return; } // cây organ ngoài công viên (LeKhu.cs): người đi ngang đứng nghe
            var gs = Room.cur == 0 ? Guests.Now : null; int xx = x - 16;
            if (gs != null && (max > 1 || sayT > 0)) { TopView.Shadow(c, xx, feet, 9); TopView.Person(c, gs.kind, TopView.DOWN, cheer > 0 ? (int)(T * 6) % 4 : 1, xx, feet); if (sayT > 0) MarketUi.Speak(u, c, xx - 200, feet - 74, 172, null, say, 2, -1); xx -= 44; }
            int n = RoomCats.Row(c, xx, -40, feet, gs != null ? max - 1 : max, T);
            if (cheer > 0) for (int i = 0; i < n; i++) Toys.EmoAt(c, Toys.HEART, xx - i * 40, feet - 46 - (int)(T * 3 + i) % 2 * 2, T);
        }
        /// <summary>đánh trọn một bài: lần đầu là thuộc bài mới</summary>
        protected void Finish(string key, string name)
        {
            int k = Life.Add(key); won++; cheer = 4; Needs.Buff("vui"); Sfx.Play("win", .5f);
            if (Room.cur == 0 && Guests.Now != null) { say = _Praise.V[(Life.N("khen") + g.day) % _Praise.V.Length]; Life.Add("khen"); sayT = 5; }
            if (k > 1) return;
            Life.Soul(g, 1); g.ui.Toast(Lang.T("Thuộc thêm một bài: ") + name);
            int all = Songs.Known + DrumScreen.Known + GuitarScreen.Known;
            if (all == 5) g.ui.Notify(g.home != null ? Lang.T("Anh ơi, em nghe qua vách nè. Bài hồi nãy anh đánh không sai nốt nào luôn. Bữa nào ban nhạc em thiếu người em kêu anh nha.") : Lang.T("Anh ơi, em đứng trên sân khấu mà nghe anh đánh bên này không sai nốt nào luôn. Bữa nào ban nhạc em thiếu người em kêu anh nha."), "Duy");
        }
    }

    // đàn phím: piano, organ, đàn đồ chơi, đàn hạc
    public class NhacScreen : NhacBase
    {
        public static readonly string[] Ids = { "nhac-piano", "nhac-organ", "choi-dan", "kv-danhac", "nhac-trong", "trong", "guitar", "nhac-dien" };
        static bool IsDrum(string id) => id == "nhac-trong" || id == "trong";
        static bool IsGuitar(string id) => id == "guitar" || id == "nhac-dien";
        public static string Verb(string id) => IsDrum(id) ? Lang.T("Đánh trống") : IsGuitar(id) || id == "kv-danhac" ? Lang.T("Gảy đàn") : id == "choi-dan" ? Lang.T("Bấm thử") : Lang.T("Đánh đàn");
        public static void Open(Game g, string id) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = IsDrum(id) ? new DrumScreen(g, id) : IsGuitar(id) ? new GuitarScreen(g, id) : (IMinigame)new NhacScreen(g, id); }

        static readonly int[] White = { 60, 62, 64, 65, 67, 69, 71, 72, 74, 76, 77, 79, 81 };
        static readonly (int left, int midi)[] Black = { (0, 61), (1, 63), (3, 66), (4, 68), (5, 70), (7, 73), (8, 75), (10, 78), (11, 80) };
        static readonly KeyCode[] WK = { KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.Semicolon, KeyCode.Quote, KeyCode.None, KeyCode.None };
        static readonly KeyCode[] WD = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.Minus, KeyCode.Equals, KeyCode.Backspace };
        static readonly KeyCode[] BK = { KeyCode.W, KeyCode.E, KeyCode.T, KeyCode.Y, KeyCode.U, KeyCode.O, KeyCode.P, KeyCode.RightBracket, KeyCode.None };
        const string WKN = "ASDFGHJKL;'", WDN = "1234567890-=";
        const int KX = 36, KY = 242, KW = 42, KH = 98, BW = 26, BH = 58;

        readonly bool toy, organ, harp; int tone; bool beat; float beatT; int beatK = -1;
        int sel, page, mode; // mode: 0 tự do, 1 nghe mẫu, 2 tập theo, 3 thu bài
        int at; float pt, wrong; int chordAt; // nốt đang tới, giờ của bài mẫu
        readonly float[] lit = new float[128]; readonly bool[] held = new bool[128]; int warm;
        readonly List<(int midi, float wait)> rec = new List<(int, float)>(); float recT; string note; float noteT; int toyAt;
        Song Cur => sel < Songs.All.Length ? Songs.All[sel] : null; // dòng cuối: bài tự chế
        int Kind => toy ? Synth.TOY : harp ? Synth.HARP : organ ? (tone == 1 ? Synth.FLUTE : tone == 2 ? Synth.BELL : Synth.ORGAN) : Synth.PIANO;

        public NhacScreen(Game g, string id) : base(g, id)
        {
            toy = id == "choi-dan"; organ = id == "nhac-organ"; harp = id == "kv-danhac";
            for (int i = 0; i < Songs.All.Length; i++) if (!Songs.All[i].Known) { sel = i; break; }
            page = sel / PER; if (toy) { sel = 1; mode = 0; Behind(g, id, 8, 330, 160, true); }
        }
        const int PER = 7;
        int Rows => Songs.All.Length + (Songs.MineN > 0 ? 1 : 0);

        public override void Key(int n) { if (frames > 1 && !toy && n == -1) SetMode(mode == 2 ? 0 : 2); else if (frames > 1 && !toy && n == -2) SetMode(mode == 1 ? 0 : 1); }
        void SetMode(int m) { if (Cur == null && m == 2) m = 1; Synth.StopAll(); mode = m; at = 0; pt = -.4f; chordAt = 0; wrong = 0; if (m == 3) { rec.Clear(); recT = -1; } Sfx.Play("click"); }
        void Pick(int i) { sel = Mathf.Clamp(i, 0, Rows - 1); page = sel / PER; if (mode == 3) mode = 0; SetMode(mode); }
        void Say(string s) { note = s; noteT = 5; }

        // người chơi bấm một phím
        void Hit(int midi)
        {
            if (toy) { var s = Songs.All[1]; Synth.Note(Synth.TOY, s.notes[toyAt].midi, .8f); lit[midi] = .25f; if (++toyAt >= s.notes.Count) { toyAt = 0; Finish("sg-toy", s.name); Say(Lang.T("Hết bài. Bấm nữa là nó đánh lại từ đầu, cũng bài đó.")); } return; }
            bool stiff = id == "nhac-piano" && midi == 65; // phím Fa hơi cứng
            if (stiff) { Sfx.Play("click", .5f, .5f); if (Life.N("fa_cung") == 0) { Life.Set("fa_cung", 1); Say(Lang.T("Phím Fa cứng thiệt, thầy Khôi nói đúng.")); } }
            Synth.Note(Kind, midi, stiff ? .5f : .8f, midi); held[midi] = true; lit[midi] = .2f;
            if (mode == 1) { mode = 0; return; }
            if (mode == 3)
            {
                rec.Add((midi, recT < 0 ? 0 : Mathf.Min(recT, 3))); recT = 0;
                if (rec.Count >= Songs.MAX) StopRec();
            }
            else if (mode == 2 && Cur != null)
            {
                if (Cur.notes[at].midi % 12 != midi % 12) { wrong = .4f; return; }
                if (++at >= Cur.notes.Count) { at = 0; mode = 0; Finish("sg:" + Cur.id, Cur.name); }
            }
        }
        void StopRec()
        {
            mode = 0; if (rec.Count < 2) { Say(Lang.T("Chưa có nốt nào, bấm Thu bài rồi đánh thử một câu.")); return; }
            Songs.Keep(rec, Kind); sel = Songs.All.Length; page = sel / PER; Say(string.Format(Lang.T("Ghi được {0} nốt. Bấm Nghe mẫu để nghe lại."), rec.Count)); Sfx.Play("pick");
        }

        void Auto(float dt)
        {
            if (Cur == null) // bài tự chế
            {
                pt += dt; if (at >= Songs.MineN) { if (pt > 1.2f) mode = 0; return; }
                var (m, w) = Songs.MineAt(at); if (at == 0 ? pt >= 0 : pt >= w) { pt = 0; at++; Synth.Note(Songs.MineKind, m, .8f); lit[m] = .3f; }
                return;
            }
            pt += dt * Cur.bpm / 60f; float st = 0; for (int i = 0; i < at; i++) st += Cur.notes[i].len;
            while (at < Cur.notes.Count && pt >= st) { var n = Cur.notes[at]; float sec = n.len * 60 / Cur.bpm; Synth.Note(Kind, n.midi, .75f, n.midi); if (Synth.Holds(Kind)) Toys.After(sec * .8f, () => Synth.Release(n.midi, .12f)); lit[n.midi] = Mathf.Max(.12f, sec * .8f); st += n.len; at++; }
            while (chordAt < Cur.chords.Length && pt >= Cur.pick + chordAt * Cur.cb) { var ch = Songs.Chord(Cur.chords[chordAt]); for (int i = 0; i < ch.Length; i++) { int m = ch[i]; float w = i * Cur.cb * .25f * 60 / Cur.bpm; if (i == 0) Synth.Note(Kind, m, .34f); else Toys.After(w, () => { if (g.ui.minigame == this && mode == 1) Synth.Note(Kind, m, .22f); }); } chordAt++; }
            if (at >= Cur.notes.Count && pt > st + 1.5f) mode = 0;
        }

        // nhịp bolero của đàn organ
        void Beat(float dt)
        {
            if (!beat) { beatK = -1; beatT = 0; return; }
            beatT += dt; int k = (int)(beatT / .33f); if (k == beatK) return; beatK = k; k %= 8;
            Synth.Drum(8, .5f); if (k == 0 || k == 5) Synth.Drum(2, .55f); if (k == 2 || k == 3 || k == 6) Synth.Drum(7, .3f); if (k == 4 || k == 7) Synth.Drum(4, .3f);
        }

        static RectInt WR(int i) => new RectInt(KX + i * KW, KY, KW, KH);
        static RectInt BR(int i) => new RectInt(KX + (Black[i].left + 1) * KW - BW / 2, KY, BW, BH);
        int KeyAt(Vector2Int p)
        {
            if (!harp && !toy) for (int i = 0; i < Black.Length; i++) if (BR(i).Contains(p)) return Black[i].midi;
            for (int i = 0; i < White.Length; i++) if (WR(i).Contains(p)) return White[i];
            return -1;
        }
        int drag = -1;
        void Keys(bool click, Vector2Int ms)
        {
            if (frames < 3) return;
            for (int i = 0; i < White.Length; i++) if (Inp.Raw(WK[i]) || Inp.Raw(WD[i])) Hit(White[i]);
            if (!harp && !toy) for (int i = 0; i < Black.Length; i++) if (Inp.Raw(BK[i])) Hit(Black[i].midi);
            if (Pad.On) { foreach (var p in Pad.Taps) { int k = KeyAt(p); if (k >= 0) Hit(k); } }
            else if (click) { int k = KeyAt(ms); if (k >= 0) { Hit(k); drag = k; } }
            // rê chuột (hay một ngón tay) qua phím khác: đàn hạc nghe như nước chảy
            if (Inp.MouseHeld) { int k = KeyAt(ms); if (k >= 0 && k != drag) { if (drag >= 0) Hit(k); drag = k; } } else drag = -1;
            // phím nào không còn ai đè thì nhả
            for (int m = 60; m <= 81; m++)
            {
                if (!held[m]) continue; bool on = false; int wi = Array.IndexOf(White, m), bi = Array.FindIndex(Black, b => b.midi == m);
                if (wi >= 0) on = Inp.RawHeld(WK[wi]) || Inp.RawHeld(WD[wi]); else if (bi >= 0) on = Inp.RawHeld(BK[bi]);
                if (Pad.On) { foreach (var p in Pad.Downs) on |= KeyAt(p) == m; } else on |= Inp.MouseHeld && KeyAt(ms) == m;
                if (on) { lit[m] = Mathf.Max(lit[m], .05f); continue; }
                held[m] = false; if (Synth.Holds(Kind)) Synth.Release(m, .18f); else if (!harp) Synth.Release(m, .9f);
            }
        }
        public void TestHit(int midi) => Hit(midi);
        public int TestState(int m) { if (m >= 0) SetMode(m); return mode * 1000 + at; }
        public void TestSel(int i) => Pick(i);
        public int TestNext => Cur == null ? -1 : Cur.notes[at].midi;

        public override void Draw(Ui u, float dt)
        {
            int total = Songs.All.Length;
            if (!Begin(u, dt, toy ? Lang.T("Đàn này biết đúng một bài") : string.Format(Lang.T("Thuộc {0}/{1} bài"), Songs.Known, total), out var ms, out bool click)) return;
            var c = u.c; wrong -= dt; noteT -= dt; for (int i = 0; i < lit.Length; i++) lit[i] -= dt;
            if (warm < White.Length + Black.Length) { int m = warm < White.Length ? White[warm] : Black[warm - White.Length].midi; Synth.Warm(Kind, m); warm++; }
            if (mode == 1) Auto(dt); if (mode == 3 && recT >= 0 && (recT += dt) > 4) StopRec();
            Beat(dt); Keys(click, ms);
            if (toy) { DrawToy(u, c); return; }

            // danh sách bài
            int pages = (Rows + PER - 1) / PER;
            for (int i = page * PER; i < Mathf.Min(Rows, (page + 1) * PER); i++)
            {
                var r = new RectInt(34, 36 + (i - page * PER) * 20, 168, 19); bool hv = r.Contains(ms), mine = i >= total;
                c.Fill(r.x, r.y, r.width, r.height, Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, i == sel ? Pal.WallYLight : hv ? Pal.White : MarketUi.Paper);
                c.Text(u.F10, u.Fit(u.F10, mine ? Lang.T("Bài tự chế") : Songs.All[i].name, r.width - 22), r.x + 6, r.y + 3, Pal.Outline, 0);
                if (!mine && Songs.All[i].Known) c.Text(u.F10, "★", r.xMax - 5, r.y + 3, Pal.OrangeDark, 2);
                if (click && hv) { Pick(i); return; }
            }
            if (pages > 1 && Btn(u, c, new RectInt(34, 178, 168, 17), string.Format(Lang.T("Trang {0}/{1}, bấm để sang trang"), page + 1, pages), false, ms, click)) { page = (page + 1) % pages; Sfx.Play("click"); return; }
            int d = Inp.Down(K.Down) ? 1 : Inp.Down(K.Up) ? -1 : 0; if (d != 0 && !Inp.Raw(KeyCode.W) && !Inp.Raw(KeyCode.S)) { Pick((sel + d + Rows) % Rows); return; }
            Sheet(u, c);

            int bx = 34; bool B(string s, bool on, int w) { bool k = Btn(u, c, new RectInt(bx, 201, w, 22), s, on, ms, click); bx += w + 4; return k; }
            if (B(mode == 1 ? Lang.T("Dừng") : Lang.T("Nghe mẫu"), mode == 1, 70)) { SetMode(mode == 1 ? 0 : 1); return; }
            if (Cur != null && B(Lang.T("Tập theo"), mode == 2, 70)) { SetMode(mode == 2 ? 0 : 2); return; }
            if (B(mode == 3 ? string.Format(Lang.T("Đang thu {0}/{1}"), rec.Count, Songs.MAX) : Lang.T("Thu bài"), mode == 3, mode == 3 ? 92 : 64)) { if (mode == 3) StopRec(); else SetMode(3); return; }
            if (Cur == null && B(Songs.Ring ? Lang.T("Thôi làm chuông") : Lang.T("Làm chuông báo tin"), Songs.Ring, 118)) { Songs.Ring = !Songs.Ring; Sfx.Play("select"); if (Songs.Ring) { Songs.PlayRing(); Say(Lang.T("Từ giờ có tin nhắn là máy kêu câu này.")); } return; }
            if (organ)
            {
                if (B(Lang.T("Điệu bolero"), beat, 78)) { beat = !beat; Sfx.Play("click"); }
                if (B(tone == 1 ? Lang.T("Tiếng sáo") : tone == 2 ? Lang.T("Tiếng chuông") : Lang.T("Tiếng organ"), false, 84)) { tone = (tone + 1) % 3; warm = 0; Synth.StopAll(); Sfx.Play("click"); }
            }
            string tip = noteT > 0 ? note : mode == 3 ? (rec.Count == 0 ? Lang.T("Đánh đi, bấm nốt đầu tiên là máy bắt đầu ghi.") : null) : null;
            Board(u, c); Crowd(u, c, 596, KY);
            if (tip != null) { int w = u.F10.Width(tip) + 16; c.Fill(38, 225, w, 16, Pal.A(Pal.Outline, 215)); c.TextOutlined(u.F10, tip, 46, 226, Pal.WallYLight, 0); }
        }

        // bảng nốt: mỗi nốt một ô màu, dài ngắn theo độ dài; nốt đang tới thì nhún
        void Sheet(Ui u, Canvas32 c)
        {
            const int PX = 208, PY = 36, PW = 398, PH = 159; Panel(c, PX, PY, PW, PH);
            if (Cur == null)
            {
                c.Text(u.F12, Lang.T("Bài tự chế"), PX + 12, PY + 8, Pal.Outline, 0); int x = PX + 12, y = PY + 34;
                for (int i = 0; i < Songs.MineN; i++) { var (m, w) = Songs.MineAt(i); if (x + 28 > PX + PW - 8) { x = PX + 12; y += 24; } Tile(u, c, x, y, 28, m, mode == 1 && i == at - 1 ? 1 : 0); x += 31; }
                return;
            }
            var s = Cur; int rows = s.rows.Count; float max = 0; int most = 0;
            for (int r = 0; r < rows; r++) { int a = s.rows[r], b = r + 1 < rows ? s.rows[r + 1] : s.notes.Count; float sum = 0; for (int i = a; i < b; i++) sum += s.notes[i].len; max = Mathf.Max(max, sum); most = Mathf.Max(most, b - a); }
            int gap = Mathf.Min(26, (PH - 12) / rows), y0 = PY + (PH - gap * rows) / 2 + 2; float k = Mathf.Min(26, (PW - 16) / max);
            for (int r = 0; r < rows; r++)
            {
                int a = s.rows[r], b = r + 1 < rows ? s.rows[r + 1] : s.notes.Count, n = b - a, x = PX + 8; const int MIN = 19;
                // nốt ngắn thì giữ đủ chỗ cho chữ, phần dư chia cho nốt dài
                float q = k, sum; do { sum = 0; for (int i = a; i < b; i++) sum += Mathf.Max(MIN, (int)(s.notes[i].len * q)) + 1; q -= .5f; } while (sum > PW - 14 && q > 2); q += .5f; wide = Mathf.Max(wide, sum);
                for (int i = a; i < b; i++) { int w = Mathf.Max(MIN, (int)(s.notes[i].len * q)); int st = mode == 2 ? (i < at ? 2 : i == at ? 1 : 0) : mode == 1 ? (i == at - 1 ? 1 : 0) : 0; Tile(u, c, x, y0 + r * gap, w, s.notes[i].midi, st); x += w + 1; }
            }
        }
        float wide; public bool TestFit => wide <= 384; // bài tự thử: hàng nốt dài nhất còn nằm trong khung giấy
        // st: 0 thường, 1 đang tới, 2 đánh rồi
        void Tile(Ui u, Canvas32 c, int x, int y, int w, int midi, int st)
        {
            int up = st == 1 ? 1 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 6)) * 2) : 0; y -= up; var col = Songs.Col(midi); if (st == 2) col = new Color32(214, 202, 186, 255);
            c.Fill(x, y, w, 18, st == 1 ? Pal.Red : Pal.Outline); c.Fill(x + 1, y + 1, w - 2, 16, col);
            if (midi >= 72) c.Fill(x + w / 2 - 1, y + 2, 3, 2, Pal.Outline); // chấm trên: quãng cao
            string nm = Songs.Name(midi); c.Text(u.F10, nm, x + w / 2, y + 4, st == 2 ? Pal.Concrete : Pal.Outline, 1);
        }

        int Want => mode == 2 && Cur != null ? Cur.notes[at].midi : -1;
        void Board(Ui u, Canvas32 c)
        {
            int want = Want; if (harp) { Strings(u, c, want); return; }
            for (int i = 0; i < White.Length; i++)
            {
                var r = WR(i); int m = White[i]; bool on = lit[m] > 0; int dn = on ? 3 : 0;
                c.Fill(r.x, r.y, r.width, r.height, Pal.Outline); c.Fill(r.x + 1, r.y + 1 + dn, r.width - 2, r.height - 2 - (on ? 3 : 6), on ? Tint(Songs.Col(m)) : Pal.White); if (!on) c.Fill(r.x + 1, r.yMax - 5, r.width - 2, 4, Pal.MetalLight);
                c.Fill(r.x + 9, r.yMax - 36 + dn, r.width - 18, 3, Songs.Col(m)); c.Text(u.F10, Songs.Name(m), r.x + r.width / 2, r.yMax - 31 + dn, Pal.Outline, 1);
                if (!Pad.On && !Web.Phone) c.Text(u.F10, i < WKN.Length ? WKN[i].ToString() : i < WDN.Length ? WDN[i].ToString() : "←", r.x + r.width / 2, r.yMax - 19 + dn, Pal.ConcreteLight, 1);
            }
            for (int i = 0; i < Black.Length; i++) { var r = BR(i); int m = Black[i].midi; bool on = lit[m] > 0; c.Fill(r.x, r.y, r.width, r.height, Pal.Outline); c.Fill(r.x + 2, r.y, r.width - 4, r.height - (on ? 4 : 8), on ? Songs.Col(m) : Pal.Asphalt); if (!on) c.Fill(r.x + 4, r.y + 2, 2, r.height - 16, Pal.AsphaltLight); }
            if (want >= 0) { int wi = Array.IndexOf(White, want); var r = wi >= 0 ? WR(wi) : BR(Array.FindIndex(Black, b => b.midi == want)); int sh = wrong > 0 ? Mathf.RoundToInt(Mathf.Sin(T * 50) * 2) : 0; Ui.Arrow(c, r.x + r.width / 2 + sh, r.y + (wi >= 0 ? 24 : 10) - Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 5)) * 4), true); }
        }
        static Color32 Tint(Color32 a) => new Color32((byte)((a.r + 255) / 2), (byte)((a.g + 255) / 2), (byte)((a.b + 255) / 2), 255);

        // đàn hạc: mười ba dây, rê tay qua là kêu
        void Strings(Ui u, Canvas32 c, int want)
        {
            c.Fill(KX - 2, KY, KW * 13 + 4, KH, Pal.Outline); c.Fill(KX, KY + 2, KW * 13, KH - 4, new Color32(74, 48, 46, 255));
            for (int i = 0; i < White.Length; i++)
            {
                int m = White[i], x = KX + i * KW + KW / 2; float a = Mathf.Max(0, lit[m] + .3f) * 5;
                for (int y = KY + 4; y < KY + KH - 20; y++) { int o = lit[m] > -.3f ? Mathf.RoundToInt(Mathf.Sin(y * .16f + T * 60) * a * Mathf.Sin((y - KY) / (float)(KH - 20) * Mathf.PI)) : 0; c.Fill(x + o, y, 2, 1, i % 7 == 0 ? Pal.RedLight : i % 7 == 3 ? Pal.TealLight : Pal.WallYLight); }
                c.TextOutlined(u.F10, Songs.Name(m), x, KY + KH - 18, m == want ? Pal.WallYLight : Pal.White, 1);
                if (m == want) Ui.Arrow(c, x, KY + 16 - Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 5)) * 4), true);
            }
        }

        // đàn đồ chơi: bấm phím nào cũng ra đúng bài đó
        void DrawToy(Ui u, Canvas32 c)
        {
            g.home?.PeekDraw(c, 155, 36);
            var s = Songs.All[1]; c.TextOutlined(u.F10, noteT > 0 ? note : string.Format(Lang.T("Bấm phím nào cũng ra bài đó. Tới nốt {0}/{1}."), toyAt, s.notes.Count), 320, 202, Pal.WallYLight, 1);
            for (int i = 0; i < White.Length; i++)
            {
                var r = WR(i); int m = White[i]; bool on = lit[m] > 0; var col = Songs.Col(m);
                c.Fill(r.x, r.y - 20, r.width, r.height + 20, Pal.Outline); c.Fill(r.x + 1, r.y - 19 + (on ? 4 : 0), r.width - 2, r.height + 18 - (on ? 4 : 7), col); if (!on) c.Fill(r.x + 1, r.yMax - 6, r.width - 2, 5, new Color32((byte)(col.r * 7 / 10), (byte)(col.g * 7 / 10), (byte)(col.b * 7 / 10), 255));
                c.Fill(r.x + 6, r.y - 12 + (on ? 4 : 0), 4, 40, Tint(col));
            }
            Crowd(u, c, 596, KY - 20, 1);
        }
    }

    // dàn trống, trống nhỏ
    public class DrumScreen : NhacBase
    {
        class Pattern { public string id, name; public int[] hit; public int step; } // -1: nghỉ một nhịp; step: mili giây mỗi nhịp
        static readonly Tr<Pattern[]> _Kit = new Tr<Pattern[]>(() => new[]
        {
            new Pattern { id = "cham", name = Lang.T("Nhịp chậm"), step = 300, hit = new[] { 2, 0, 1, 0, 2, 2, 1, 0, 2, 0, 1, 0, 2, 2, 1, 5 } },
            new Pattern { id = "bolero", name = "Bolero", step = 260, hit = new[] { 2, -1, 1, 1, 3, 2, 1, -1, 2, -1, 1, 1, 3, 4, 1, -1 } },
            new Pattern { id = "don", name = Lang.T("Dồn trống"), step = 170, hit = new[] { 1, 1, 1, 1, 3, 3, 3, 3, 4, 4, 4, 4, 2, 2, 5, -1 } },
        });
        static readonly Tr<Pattern[]> _Lan = new Tr<Pattern[]>(() => new[]
        {
            new Pattern { id = "lan", name = Lang.T("Trống lân"), step = 200, hit = new[] { 0, -1, 0, -1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, -1 } },
            new Pattern { id = "truong", name = Lang.T("Trống trường"), step = 260, hit = new[] { 0, -1, -1, 0, -1, -1, 0, -1, 0, 0, 0, 0, 0, 0, 0, -1 } },
        });
        public static int Total => _Kit.V.Length + _Lan.V.Length;
        public static int Known { get { int n = 0; foreach (var l in new[] { _Kit.V, _Lan.V }) foreach (var p in l) if (Life.N("dr:" + p.id) > 0) n++; return n; } }

        readonly bool kit; readonly Pattern[] pats; readonly string[] names; readonly RectInt[] zones; int sel, mode, at, loop; float pt; readonly float[] lit = new float[6];
        static readonly KeyCode[] Ks = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6 }, Ks2 = { KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K, KeyCode.L };
        public DrumScreen(Game g, string id) : base(g, id)
        {
            kit = id == "nhac-trong"; pats = kit ? _Kit.V : _Lan.V;
            names = kit ? new[] { Lang.T("Chập chõa"), Lang.T("Trống con"), Lang.T("Trống cái"), Lang.T("Trống cao"), Lang.T("Trống trầm"), Lang.T("Chập chõa nhỏ") } : new[] { Lang.T("Tùng (mặt trống)"), Lang.T("Cắc (vành trống)") };
            zones = kit ? new[] { new RectInt(1, 0, 14, 9), new RectInt(0, 12, 10, 11), new RectInt(13, 18, 16, 10), new RectInt(10, 9, 7, 9), new RectInt(26, 9, 14, 17), new RectInt(26, 3, 16, 9) } : new[] { new RectInt(0, 0, 18, 10), new RectInt(1, 10, 16, 8) };
            for (int i = 0; i < pats.Length; i++) if (Life.N("dr:" + pats[i].id) == 0) { sel = i; break; }
            Behind(g, id, kit ? 15 : 9, 392, 198, kit);
        }
        const int Z = 2; RectInt O; // chỗ dàn trống nằm trong khung nhìn vô phòng
        Img Im => Art.Img("props/room2-" + id);
        void Set(int m) { mode = m; at = 0; loop = 0; pt = -.3f; Sfx.Play("click"); }
        public override void Key(int n) { if (frames > 1 && n == -1) Set(mode == 2 ? 0 : 2); else if (frames > 1 && n == -2) Set(mode == 1 ? 0 : 1); }
        void Sound(int k, float v = .9f) { lit[k] = .16f; Synth.Drum(kit ? k : 6 + k, v); Toys.Hop(id, 1, .12f); }
        void Hit(int k)
        {
            if (k >= names.Length) return; Sound(k); if (mode == 1) { mode = 0; return; }
            if (mode != 2) return; var p = pats[sel]; if (p.hit[at] != k) return;
            do at++; while (at < p.hit.Length && p.hit[at] < 0);
            if (at < p.hit.Length) return;
            at = 0; if (++loop < 2) return; mode = 0; Finish("dr:" + p.id, p.name);
        }
        public void TestHit(int k) => Hit(k);
        public void TestMode(int m, int s) { sel = s; Set(m); }
        public int TestNext => pats[sel].hit[at];

        public override void Draw(Ui u, float dt)
        {
            if (!Begin(u, dt, string.Format(Lang.T("Thuộc {0}/{1} điệu trống"), Known, Total), out var ms, out bool click)) return;
            var c = u.c; for (int i = 0; i < lit.Length; i++) lit[i] -= dt; var pt0 = pats[sel];
            if (mode == 1) { pt += dt * 1000 / pt0.step; while (mode == 1 && pt >= at) { if (at >= pt0.hit.Length * 2) { mode = 0; break; } int h = pt0.hit[at % pt0.hit.Length]; if (h >= 0) Sound(h, .8f); at++; } }
            for (int i = 0; i < pats.Length; i++)
            {
                var r = new RectInt(34, 38 + i * 26, 156, 23); if (Btn(u, c, r, pats[i].name + (Life.N("dr:" + pats[i].id) > 0 ? " ★" : ""), i == sel, ms, click)) { sel = i; Set(mode); return; }
            }
            int by = 38 + pats.Length * 26 + 8;
            if (Btn(u, c, new RectInt(34, by, 76, 22), mode == 1 ? Lang.T("Dừng") : Lang.T("Nghe mẫu"), mode == 1, ms, click)) { Set(mode == 1 ? 0 : 1); return; }
            if (Btn(u, c, new RectInt(114, by, 76, 22), Lang.T("Tập theo"), mode == 2, ms, click)) { Set(mode == 2 ? 0 : 2); return; }

            // trống to ngay giữa, bấm thẳng vô mặt trống cũng kêu
            int want = mode == 2 ? pt0.hit[at] : -1; if (g.home != null) O = g.home.PeekDraw(c, 208, 38); var im = Im;
            for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { int z = Zone(i, j); if (z >= 0 && lit[z] > 0 && im.px[j * im.w + i].a != 0) c.Fill(O.x + i * Z, O.y + j * Z, Z, Z, Pal.A(Pal.White, 110)); } // mặt nào vừa đánh thì sáng lên
            if (want >= 0) { var r = PadR(want, names.Length, Mathf.Min(160, 552 / names.Length)); arrow = new Vector2Int(r.x + r.width / 2, r.y - 8); }
            Crowd(u, c, 190, 240, 1);

            // dãy nhịp của điệu đang chọn
            int n = pt0.hit.Length, tw = 24, tx = 320 - n * tw / 2; Panel(c, tx - 4, 244, n * tw + 7, 26);
            for (int i = 0; i < n; i++)
            {
                int h = pt0.hit[i]; if (h < 0) { c.Fill(tx + i * tw + 9, 256, 5, 2, Pal.ConcreteLight); continue; }
                bool now = mode == 2 && i == at || mode == 1 && at > 0 && i == (at - 1) % n, past = mode == 2 && i < at; int up = now ? 2 : 0;
                c.Fill(tx + i * tw, 248 - up, tw - 2, 18, now ? Pal.Red : Pal.Outline); c.Fill(tx + i * tw + 1, 249 - up, tw - 4, 16, past ? new Color32(214, 202, 186, 255) : Cols[h]); c.Text(u.F10, (h + 1).ToString(), tx + i * tw + 11, 250 - up, Pal.Outline, 1);
            }
            int np = names.Length, pw = Mathf.Min(160, 552 / np);
            for (int i = 0; i < np; i++)
            {
                var r = PadR(i, np, pw); bool on = lit[i] > 0;
                c.Fill(r.x, r.y, r.width, r.height, i == want ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 2, r.y + 2 + (on ? 3 : 0), r.width - 4, r.height - 4 - (on ? 3 : 6), on ? Pal.White : Cols[i]);
                var ls = u.F10.Wrap(names[i], r.width - 8); for (int k = 0; k < Mathf.Min(2, ls.Count); k++) c.Text(u.F10, ls[k], r.x + r.width / 2, r.y + 26 - ls.Count * 6 + k * 12 + (on ? 3 : 0), Pal.Outline, 1);
                if (!Web.Phone) c.Text(u.F10, (i + 1).ToString(), r.x + 8, r.y + 4 + (on ? 3 : 0), Pal.Outline, 0);
            }
            if (want >= 0) Ui.Arrow(c, arrow.x, arrow.y - Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 5)) * 4), true);
            if (frames < 3) return;
            for (int i = 0; i < np; i++) if (Inp.Raw(Ks[i]) || Inp.Raw(Ks2[i])) Hit(i);
            if (Pad.On) foreach (var p in Pad.Taps) Tap(p, np, pw); else if (click) Tap(ms, np, pw);
        }
        static readonly Color32[] Cols = { Pal.WallY, Pal.RedLight, Pal.TealLight, Pal.LeafLight, new Color32(120, 170, 232, 255), Pal.OrangeLight };
        static RectInt PadR(int i, int n, int w) => new RectInt(312 - n * w / 2 + i * w, 276, w - 4, 62);
        Vector2Int arrow;
        int Zone(int x, int y) { for (int i = zones.Length - 1; i >= 0; i--) if (zones[i].Contains(new Vector2Int(x, y))) return i; return -1; }
        void Tap(Vector2Int p, int np, int pw)
        {
            for (int i = 0; i < np; i++) if (PadR(i, np, pw).Contains(p)) { Hit(i); return; }
            if (!O.Contains(p)) return; int z = Zone((p.x - O.x) / Z, (p.y - O.y) / Z); if (z >= 0) Hit(z);
        }
    }

    // guitar thùng, guitar điện: bấm hợp âm là quạt cả sáu dây, hoặc rê tay qua từng dây
    public class GuitarScreen : NhacBase
    {
        static readonly string[] Ch = { "C", "Dm", "Em", "F", "G", "Am", "E7" };
        static readonly int[][] Tab = { new[] { 0, 48, 52, 55, 60, 64 }, new[] { 0, 0, 50, 57, 62, 65 }, new[] { 40, 47, 52, 55, 59, 64 }, new[] { 41, 48, 53, 57, 60, 65 }, new[] { 43, 47, 50, 55, 59, 67 }, new[] { 0, 45, 52, 57, 60, 64 }, new[] { 40, 47, 50, 56, 59, 64 } };
        /// <summary>sáu dây của một hợp âm (0: dây không gảy), cho Duy đệm đàn ở MgHat.cs</summary>
        public static int[] The(string ch) { int i = Array.IndexOf(Ch, ch == "E" ? "E7" : ch); return Tab[i < 0 ? 0 : i]; }
        class Loop { public string id, name; public int[] seq; }
        static readonly Tr<Loop[]> _Loops = new Tr<Loop[]>(() => new[]
        {
            new Loop { id = "vong1", name = Lang.T("Vòng dễ nhất"), seq = new[] { 0, 5, 3, 4, 0, 5, 3, 4, 0 } },
            new Loop { id = "vong2", name = "Bolero", seq = new[] { 5, 1, 4, 0, 3, 1, 6, 5 } },
            new Loop { id = "vong3", name = Lang.T("Nhạc trẻ"), seq = new[] { 5, 3, 0, 4, 5, 3, 0, 4, 5 } },
            new Loop { id = "vong4", name = "Canon", seq = new[] { 0, 4, 5, 2, 3, 0, 3, 4, 0 } },
        });
        public static int Total => _Loops.V.Length;
        public static int Known { get { int n = 0; foreach (var l in _Loops.V) if (Life.N("gt:" + l.id) > 0) n++; return n; } }

        readonly bool elec; int cur, sel, mode, at; float pt; readonly float[] lit = new float[7], ring = new float[6]; int lastStr = -1, warm;
        int Kind => elec ? Synth.ELEC : Synth.GUITAR;
        public GuitarScreen(Game g, string id) : base(g, id) { elec = id == "nhac-dien"; for (int i = 0; i < _Loops.V.Length; i++) if (Life.N("gt:" + _Loops.V[i].id) == 0) { sel = i; break; } }
        void Set(int m) { mode = m; at = 0; pt = -.3f; Sfx.Play("click"); }
        public override void Key(int n) { if (frames > 1 && n == -1) Set(mode == 2 ? 0 : 2); else if (frames > 1 && n == -2) Strum(cur, 1); else if (frames > 1 && n >= 0 && n < 7) Press(n); }
        void Str(int s, float vol) { int m = Tab[cur][s]; if (m == 0) return; Synth.Note(Kind, m, vol, 200 + s); ring[s] = 1; }
        void Strum(int ch, float vol) { cur = ch; lit[ch] = .25f; int k = 0; for (int s = 0; s < 6; s++) { if (Tab[ch][s] == 0) continue; int ss = s; Toys.After(k++ * .022f, () => { if (g.ui.minigame == this) Str(ss, vol * .55f); }); } }
        void Press(int ch)
        {
            Strum(ch, 1); if (mode == 1) { mode = 0; return; }
            var l = _Loops.V[sel]; if (mode != 2 || l.seq[at] != ch) return;
            if (++at >= l.seq.Length) { at = 0; mode = 0; Finish("gt:" + l.id, l.name); }
        }
        public void TestHit(int k) => Press(k);
        public void TestMode(int m, int s) { sel = s; Set(m); }
        public int TestNext => _Loops.V[sel].seq[at];
        const int SX0 = 206, SX1 = 586, SY = 112, SG = 20;
        static int StrAt(Vector2Int p) { if (p.x < SX0 || p.x > SX1 || p.y < SY - 10 || p.y > SY + 5 * SG + 10) return -1; return Mathf.Clamp((p.y - SY + SG / 2) / SG, 0, 5); }
        static RectInt PadR(int i) => new RectInt(36 + i * 78, 252, 74, 84);

        public override void Draw(Ui u, float dt)
        {
            if (!Begin(u, dt, string.Format(Lang.T("Thuộc {0}/{1} vòng hợp âm"), Known, Total), out var ms, out bool click)) return;
            var c = u.c; for (int i = 0; i < 7; i++) lit[i] -= dt; for (int i = 0; i < 6; i++) ring[i] = Mathf.Max(0, ring[i] - dt * .8f);
            if (warm < 42) { int m = Tab[warm / 6][warm % 6]; if (m > 0) Synth.Warm(Kind, m); warm++; }
            var l = _Loops.V[sel];
            if (mode == 1) { pt += dt; if (pt >= at * .95f) { if (at >= l.seq.Length) mode = 0; else { Strum(l.seq[at], 1); int ch = l.seq[at]; Toys.After(.48f, () => { if (g.ui.minigame == this && mode == 1) Strum(ch, .6f); }); at++; } } }
            for (int i = 0; i < _Loops.V.Length; i++) if (Btn(u, c, new RectInt(34, 38 + i * 26, 156, 23), _Loops.V[i].name + (Life.N("gt:" + _Loops.V[i].id) > 0 ? " ★" : ""), i == sel, ms, click)) { sel = i; Set(mode); return; }
            if (Btn(u, c, new RectInt(34, 146, 76, 22), mode == 1 ? Lang.T("Dừng") : Lang.T("Nghe mẫu"), mode == 1, ms, click)) { Set(mode == 1 ? 0 : 1); return; }
            if (Btn(u, c, new RectInt(114, 146, 76, 22), Lang.T("Tập theo"), mode == 2, ms, click)) { Set(mode == 2 ? 0 : 2); return; }

            Panel(c, 200, 38, 406, 42); int n = l.seq.Length;
            for (int i = 0; i < n; i++)
            {
                bool now = mode == 2 && i == at || mode == 1 && i == at - 1, past = mode == 2 && i < at; int x = 403 - n * 21 + i * 42, up = now ? 2 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 6)) * 2) : 0;
                c.Fill(x, 47 - up, 39, 24, now ? Pal.Red : Pal.Outline); c.Fill(x + 1, 48 - up, 37, 22, past ? new Color32(214, 202, 186, 255) : Cols[l.seq[i]]); c.Text(u.F12, Ch[l.seq[i]], x + 20, 50 - up, Pal.Outline, 1);
            }
            // sáu dây: rê tay ngang qua là gảy
            c.Fill(200, 92, 406, 144, Pal.Outline); c.Fill(202, 94, 402, 140, elec ? new Color32(40, 66, 82, 255) : new Color32(122, 74, 46, 255)); for (int i = 0; i < 4; i++) c.Fill(286 + i * 84, 94, 3, 140, elec ? new Color32(96, 122, 134, 255) : new Color32(176, 128, 76, 255));
            for (int s = 0; s < 6; s++)
            {
                int y = SY + s * SG, th = s < 2 ? 3 : s < 4 ? 2 : 1; bool mute = Tab[cur][s] == 0; float a = ring[s] * 3.4f; var col = mute ? Pal.Concrete : s < 3 ? Pal.WallY : Pal.MetalLight;
                for (int x = SX0; x < SX1; x += 2) { int o = a > .3f ? Mathf.RoundToInt(Mathf.Sin(x * .05f + T * 70 + s) * a * Mathf.Sin((x - SX0) / (float)(SX1 - SX0) * Mathf.PI)) : 0; c.Fill(x, y + o, 2, th, col); }
            }
            TopView.Blit(c, Art.Img("props/room2-" + id), 62, 238, 2); Crowd(u, c, 196, 240, 2);
            int want = mode == 2 ? l.seq[at] : -1;
            for (int i = 0; i < 7; i++)
            {
                var r = PadR(i); bool on = lit[i] > 0; c.Fill(r.x, r.y, r.width, r.height, i == want ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 2, r.y + 2 + (on ? 3 : 0), r.width - 4, r.height - 4 - (on ? 3 : 7), on ? Pal.White : Cols[i]);
                c.Text(Art.F24, Ch[i], r.x + r.width / 2, r.y + 20 + (on ? 3 : 0), Pal.Outline, 1); if (!Web.Phone) c.Text(u.F10, (i + 1).ToString(), r.x + 8, r.y + 4 + (on ? 3 : 0), Pal.Outline, 0);
                if (i == want) Ui.Arrow(c, r.x + r.width / 2, r.y - 8 - Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 5)) * 4), true);
            }
            if (frames < 3) return;
            if (Pad.On) foreach (var p in Pad.Taps) Tap(p); else if (click) Tap(ms);
            if (Inp.MouseHeld) { int s = StrAt(ms); if (s >= 0 && lastStr >= 0 && s != lastStr) for (int k = lastStr; k != s;) { k += s > k ? 1 : -1; Str(k, .6f); } lastStr = s; } else lastStr = -1;
        }
        static readonly Color32[] Cols = { Pal.RedLight, Pal.Orange, Pal.WallY, Pal.LeafLight, Pal.TealLight, new Color32(120, 170, 232, 255), new Color32(186, 146, 222, 255) };
        void Tap(Vector2Int p) { for (int i = 0; i < 7; i++) if (PadR(i).Contains(p)) { Press(i); return; } int s = StrAt(p); if (s >= 0) { Str(s, .65f); lastStr = s; } }
    }
}
