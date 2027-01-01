// Bản 2.1 đợt 2: đồ trong phòng xài được. Bấm vào món nào (hay đứng gần bấm E, điện thoại bấm nút to) là lại đó xài. Chỉ có ở bản giờ thật.
//   Món có màn riêng: nhạc cụ (Nhac.cs), máy game (Arcade.cs), giá vẽ, bảng phấn, vườn đá (Ve.cs), hồ cá (HoCa.cs).
//   Món xài tại chỗ: rung, nhún, chạy hình động LimeZu (anim/toy, art/src/make_toys_v21.py), rồi nói một câu ở mẩu giấy gỗ dưới màn.
//   Đèn: trời tối là tự sáng, bấm vào thì tắt / bật. Ánh đèn khoét vào lớp tối của phòng (Night).
//   Mèo biết leo lên nằm trên mấy món trong bảng Perch (Cats.cs, RoomCats). Có từ ba chậu cây, tưới đều thì ban ngày có bướm bay vô.
// Không món nào cho sức mạnh: cà phê, trà, kem chỉ bằng đồ uống mua ngoài tiệm, mỗi ngày phố một lần.
// Lưu trong Life: "xt:<mã>" số lần đã xài, "tat:<mã>" đèn đang tắt, "d:td:<mã>" hôm nay đã pha / múc / ôm / tưới, "chay_m" số mét đã chạy, "dam" số cú đấm,
//   "kd" số tờ giấy trong ngăn kéo cô giáo đã đọc, "bai" bài đang mở ở loa (chỉ số + 1).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Toys
    {
        public class Toy { public string verb; public Func<string> dyn; public Action<Game, Room.Item> act; public string Verb => dyn != null ? dyn() : verb; }

        public static bool On => Market.On(Game.I);
        static readonly Tr<Dictionary<string, Toy>> _All = new Tr<Dictionary<string, Toy>>(Build);
        public static Toy Of(string key) => key != null && On && _All.V.TryGetValue(key, out var t) ? t : null;
        /// <summary>các món xài được, không kể tranh mình vẽ</summary>
        public static List<string> Ids { get { var l = new List<string>(); foreach (var k in _All.V.Keys) if (Gallery.IndexOf(k) < 0) l.Add(k); return l; } }
        /// <summary>đã xài thử bao nhiêu món</summary>
        public static int Tried { get { int n = 0; foreach (var k in Ids) if (Life.N("xt:" + k) > 0) n++; return n; } }

        public static void Use(Game g, string key)
        {
            var t = Of(key); var it = Room.Items().Find(z => z.key == key); if (t == null || it == null) return;
            var no = CupDien.Block(key); if (no != null) { Tell(g, key, no, 4); Sfx.Play("click", .5f, .7f); return; }
            Life.Add("xt:" + key);
            t.act(g, it);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Leave(); strips.Clear(); sig = 0; shade = null; pulls = 0; emoFr = null; flyFr = null; }
        /// <summary>ra khỏi phòng: dẹp hết hiệu ứng đang chạy</summary>
        public static void Leave() { fx.Clear(); emos.Clear(); pops.Clear(); later.Clear(); flies.Clear(); combo = 0; cooH = -1; box++; }

        // ---------- cảm xúc, chữ bay, hẹn giờ ----------
        public const int HEART = 0, BANG = 1, ASK = 2, ZZZ = 3, NOTE = 4, NOTE2 = 5, SHINE = 6, SUN = 7, MOON = 8, DOTS = 9, DROP = 10, ANGRY = 11, MONEY = 12, BLUSH = 13; // thứ tự trong props/emo21
        class Em { public int k; public float t, len; public Func<Vector2> at; }
        static readonly List<Em> emos = new List<Em>(); static Img[] emoFr;
        /// <summary>bong bóng cảm xúc 32x32 trên đầu (toạ độ phòng, đáy bong bóng)</summary>
        public static void Emo(int k, Func<Vector2> at, float len = 1.6f, float wait = 0) => emos.Add(new Em { k = k, at = at, len = len, t = -wait });
        class Pop { public string s; public Vector2 at; public float t; public Color32 col; }
        static readonly List<Pop> pops = new List<Pop>();
        public static void Text(string s, Vector2 at, Color32? col = null) => pops.Add(new Pop { s = s, at = at, col = col ?? Pal.WallYLight });
        static readonly List<(float t, Action a)> later = new List<(float, Action)>();
        public static void After(float sec, Action a) => later.Add((sec, a));

        // ---------- hiệu ứng trên món đồ ----------
        const int SHAKE = 0, HOP = 1, STRIP = 2, SLIDE = 3;
        class Fx { public string id; public int kind; public float t, len, pow; }
        static readonly List<Fx> fx = new List<Fx>();
        static void Start(string id, int kind, float len, float pow) { fx.RemoveAll(f => f.id == id && f.kind == kind); fx.Add(new Fx { id = id, kind = kind, len = len, pow = pow }); }
        /// <summary>nghiêng qua nghiêng lại, chân đứng yên; pow: điểm ảnh ở đỉnh</summary>
        public static void Shake(string id, float pow = 2.5f, float len = .6f) => Start(id, SHAKE, len, pow);
        public static void Hop(string id, float pow = 3, float len = .3f) => Start(id, HOP, len, pow);
        /// <summary>hình động LimeZu, fps khung mỗi giây</summary>
        public static void Strip(string id, float len, float fps = 8) => Start(id, STRIP, len, fps);
        /// <summary>chạy ra một đoạn rồi về chỗ cũ</summary>
        public static void Slide(string id, float px, float len) => Start(id, SLIDE, len, px);
        public static bool Running(string id) => fx.Exists(f => f.id == id && f.kind == STRIP);
        public static void Stop(string id) => fx.RemoveAll(f => f.id == id);
        static readonly Dictionary<string, Img[]> strips = new Dictionary<string, Img[]>();
        static Img[] StripOf(string id, int w)
        {
            if (strips.TryGetValue(id, out var fr)) return fr;
            string p = "anim/toy/" + id; if (!Art.Has(p)) return strips[id] = null;
            var im = Art.Img(p); int cw = Cell(id, w, im.w); fr = new Img[im.w / cw]; for (int i = 0; i < fr.Length; i++) fr[i] = im.Sub(i * cw, 0, cw, im.h);
            return strips[id] = fr;
        }
        static int Cell(string id, int w, int all) { for (int c = w; c <= all; c += 2) if (all % c == 0 && (id != "ma-tv" || all / c == 6)) return c; return all; }

        public static bool Busy(string id) { if (id == "be-ca" || id == "kv-hoca") return true; foreach (var f in fx) if (f.id == id) return true; return false; }
        /// <summary>vẽ một món kèm hiệu ứng đang chạy; (x, feet) như TopView.Blit, phóng 2 lần</summary>
        public static void Draw(Canvas32 c, Room.Item it, int x, int feet)
        {
            var im = it.im; float sk = 0; int up = 0, dx = 0;
            foreach (var f in fx)
            {
                if (f.id != it.key) continue;
                float u = f.t / f.len;
                if (f.kind == SHAKE) sk = Mathf.Sin(f.t * 26) * f.pow * (1 - u);
                else if (f.kind == HOP) up = Mathf.RoundToInt(Mathf.Sin(u * Mathf.PI) * f.pow);
                else if (f.kind == SLIDE) dx = Mathf.RoundToInt(Mathf.Sin(u * Mathf.PI * 2) * f.pow);
                else { var fr = StripOf(it.key, it.im.w); if (fr != null) im = fr[(int)(f.t * f.pow) % fr.Length]; }
            }
            if (Mathf.Abs(sk) < .3f) { TopView.Blit(c, im, x + dx * 2, feet - up * 2, 2); if (it.key == "be-ca" || it.key == "kv-hoca") Tank.DrawRoom(c, it.key, x + dx * 2, feet - up * 2, im); return; }
            int x0 = x - im.w + dx * 2, y0 = feet - im.h * 2 - up * 2;
            for (int j = 0; j < im.h; j++)
            {
                int s = Mathf.RoundToInt(sk * (im.h - j) / im.h) * 2;
                for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; if (p.a != 0) c.Fill(x0 + i * 2 + s, y0 + j * 2, 2, 2, p); }
            }
        }

        /// <summary>việc hẹn giờ: gọi mỗi khung dù đang ở đâu (Sfx.Update), vì chuông điện thoại, minigame nhạc cũng dùng</summary>
        public static void Timers(float dt)
        {
            for (int i = 0; i < later.Count; i++) { var l = later[i]; l.t -= dt; later[i] = l; }
            for (int k = 0; k < 40; k++) { int i = later.FindIndex(l => l.t <= 0); if (i < 0) return; var a = later[i].a; later.RemoveAt(i); a(); } // việc này có thể hẹn thêm việc khác
        }

        /// <summary>chỉ chạy bong bóng cảm xúc với chữ bay (sân thượng)</summary>
        public static void Emos(float dt)
        {
            for (int i = fx.Count - 1; i >= 0; i--) if ((fx[i].t += dt) >= fx[i].len) fx.RemoveAt(i);
            for (int i = emos.Count - 1; i >= 0; i--) if ((emos[i].t += dt) >= emos[i].len) emos.RemoveAt(i);
            for (int i = pops.Count - 1; i >= 0; i--) if ((pops[i].t += dt) >= 1.1f) pops.RemoveAt(i);
        }
        // gọi mỗi khung lúc ở trong phòng
        public static void Tick(Game g, float dt)
        {
            Emos(dt);
            if (comboT > 0 && (comboT -= dt) <= 0) combo = 0;
            Clock(g); Butterflies(g, dt); Gallery.Tick(g, dt); Tank.Tick(g, dt);
        }

        static bool LoadEmo()
        {
            if (emoFr != null) return true; if (!Art.Has("props/emo21")) return false;
            var im = Art.Img("props/emo21"); emoFr = new Img[im.w / 16]; for (int i = 0; i < emoFr.Length; i++) emoFr[i] = im.Sub(i * 16, 0, 16, 16); return true;
        }
        /// <summary>vẽ một bong bóng cảm xúc ở toạ độ màn (đáy bong bóng), dùng trong các màn nhạc cụ, hồ cá</summary>
        public static void EmoAt(Canvas32 c, int k, int x, int y, float t) { if (LoadEmo()) TopView.Blit(c, emoFr[k * 2 + (int)(t * 4) % 2], x, y, 2); }

        /// <summary>vẽ sau lớp tối: bong bóng cảm xúc, chữ bay</summary>
        public static void DrawTop(Ui u, Canvas32 c, Func<float, int> sx, Func<float, int> sy)
        {
            if (emos.Count > 0 && LoadEmo()) foreach (var e in emos)
            {
                if (e.t < 0) continue;
                var p = e.at(); float inn = Mathf.Min(1, e.t * 8); int rise = Mathf.RoundToInt((1 - inn) * 8);
                TopView.Blit(c, emoFr[e.k * 2 + (int)(e.t * 4) % 2], sx(p.x), sy(p.y) + rise, 2);
            }
            foreach (var p in pops) c.TextOutlined(u.F12, p.s, sx(p.at.x), sy(p.at.y) - Mathf.RoundToInt(p.t * 22), p.t > .8f ? Pal.A(p.col, (byte)(255 - (p.t - .8f) / .3f * 255)) : p.col, 1);
        }

        // ---------- đèn ----------
        struct Lamp { public int dx, up, r; public Color32 c; public Lamp(int dx, int up, int r, uint c) { this.dx = dx; this.up = up; this.r = r; this.c = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); } }
        const uint WARM = 0xffbe60, RED = 0xff7850, ORANGE = 0xff9632, YELLOW = 0xffd66e, GREEN = 0x78ff96, COOL = 0xaad2ff, PINK = 0xff96be, SEA = 0x6edce6;
        // tâm sáng tính theo điểm ảnh của món (lệch ngang, cao hơn đáy), bán kính theo điểm ảnh của phòng
        static readonly Dictionary<string, Lamp> Lamps = new Dictionary<string, Lamp>
        {
            { "den", new Lamp(0, 23, 40, WARM) }, { "den-cay", new Lamp(0, 25, 48, WARM) }, { "ngoai-den", new Lamp(0, 23, 50, WARM) }, { "den-bao", new Lamp(0, 8, 32, RED) },
            { "long-den", new Lamp(0, 11, 34, RED) }, { "den-ca-chep", new Lamp(0, 7, 30, ORANGE) }, { "den-ong-sao", new Lamp(0, 16, 36, YELLOW) }, { "day-sao", new Lamp(0, 11, 30, YELLOW) },
            { "den-bi-ngo-lon", new Lamp(0, 12, 38, ORANGE) }, { "dau-bi", new Lamp(0, 8, 28, ORANGE) }, { "ma-bi", new Lamp(0, 9, 32, ORANGE) }, { "cay-thong", new Lamp(0, 20, 38, YELLOW) },
            { "caphe-banh", new Lamp(0, 17, 28, WARM) }, { "caphe-open", new Lamp(0, 4, 26, GREEN) }, { "kem-quay", new Lamp(0, 17, 30, COOL) }, { "mo-daytim", new Lamp(0, 7, 28, PINK) },
            { "kv-denquay", new Lamp(-6, 30, 52, 0xfff0d2) }, { "kv-dendong", new Lamp(0, 8, 40, WARM) }, { "be-ca", new Lamp(0, 24, 30, SEA) }, { "kv-hoca", new Lamp(0, 24, 34, SEA) }, { "game-thung", new Lamp(0, 22, 22, COOL) }, { "game-dua", new Lamp(0, 18, 22, COOL) },
            { "le-den", new Lamp(0, 16, 40, RED) }, { "le-chai", new Lamp(0, 9, 34, SEA) }, { "le-dentim", new Lamp(0, 16, 36, PINK) }, { "le-giandn", new Lamp(0, 2, 44, WARM) },
            { "le-tt-vang", new Lamp(-4, 18, 34, YELLOW) }, { "le-tt-day", new Lamp(0, 14, 44, YELLOW) }, { "le-tt-sao", new Lamp(0, 20, 34, RED) }, { "le-tt-ban", new Lamp(0, 27, 46, 0xfff0d2) }, { "le-hw-nen", new Lamp(0, 37, 44, WARM) }, { "le-hw-cay", new Lamp(0, 20, 48, ORANGE) }, { "le-xm-nho", new Lamp(0, 9, 28, YELLOW) }, { "le-xm-lo", new Lamp(0, 8, 46, ORANGE) },
        };
        // mấy món này sáng mà không có nút tắt (đang có việc khác khi bấm vào)
        static readonly HashSet<string> Always = new HashSet<string> { "be-ca", "kv-hoca", "game-thung", "game-dua", "caphe-banh", "kem-quay" };
        /// <summary>tranh ảnh treo tường: đứng lùi ra mà ngắm, đừng áp sát che hết hình</summary>
        public static bool Afar(string id) => Gallery.IndexOf(id) >= 0 || id == "tranh" || id == "poster" || id == "anh-chieu" || id == "ve-tranh" || id == "baotang-tranh" || id == "giay-khen" || id == "kv-tranhbien" || id == "kv-tranhsao";
        public static bool IsLamp(string id) => Lamps.ContainsKey(id);
        public static bool Lit(string id) => Life.N("tat:" + id) == 0;
        static void Toggle(Game g, Room.Item it)
        {
            bool on = !Lit(it.key); if (on) Life.Del("tat:" + it.key); else Life.Set("tat:" + it.key, 1);
            Hop(it.key, 1, .15f); Sfx.Play("click", .8f, on ? 1.3f : .8f);
            if (on && g.Dark() < .1f && Life.N("xt:" + it.key) < 3) Tell(g, it.key, Lang.T("Trời còn sáng nên chưa thấy gì. Tối đèn này tự lên."));
        }

        const int RW = 213, RH = 120, RX = 107, RY = 60; // khung phòng trên màn (Home.cs: OX, OY), mỗi điểm ảnh của phòng là 2x2
        struct Px { public int r, g, b, nr, ng, nb; } // mỗi điểm phòng: nhân bao nhiêu phần 256 rồi cộng bao nhiêu màu đêm. Tổng không bao giờ quá 255 nên khỏi chặn
        static Px[] shade; static long sig;
        /// <summary>phủ tối lên cả màn, chừa quầng sáng quanh đèn đang bật trong phòng. Ngoài khung phòng chỉ có một màu nền nên tô thẳng cho lẹ</summary>
        public static readonly Vector2Int LampAt = new Vector2Int(264, 322); // chỗ cây đèn bão bữa cúp điện (toạ độ phòng)
        public static void Night(Canvas32 c, float dark)
        {
            int q = Mathf.RoundToInt(dark * 100); if (q <= 0) return;
            bool tv = Running("ma-tv") && !CupDien.On; int fl = tv ? (int)(Film.Now * 7) % 3 : 0;
            long s = ((((long)Life.ver * 131 + Town.furn.Count) * 131 + q) * 8 + Room.cur) * 8 + (tv ? 1 + fl : CupDien.On ? 5 : 0) + 1;
            if (s != sig || shade == null) { sig = s; Bake(q / 100f, tv, fl); }
            float k = q / 100f; byte L(byte x, byte y) => (byte)(x + (y - x) * k); var col = new Color32(L(Pal.Outline.r, Pal.Night.r), L(Pal.Outline.g, Pal.Night.g), L(Pal.Outline.b, Pal.Night.b), 255); var b = c.buf;
            c.Fill(0, 0, Ui.SW, RY, col); c.Fill(0, RY + RH * 2, Ui.SW, Ui.SH - RY - RH * 2, col); c.Fill(0, RY, RX, RH * 2, col); c.Fill(RX + RW * 2, RY, Ui.SW - RX - RW * 2, RH * 2, col);
            for (int j = 0; j < RH * 2; j++)
            {
                int o = (RY + j) * Ui.SW + RX, i = (j >> 1) * RW, end = i + RW;
                for (; i < end; i++)
                {
                    var t = shade[i]; var p = b[o]; b[o++] = new Color32((byte)((p.r * t.r >> 8) + t.nr), (byte)((p.g * t.g >> 8) + t.ng), (byte)((p.b * t.b >> 8) + t.nb), 255);
                    p = b[o]; b[o++] = new Color32((byte)((p.r * t.r >> 8) + t.nr), (byte)((p.g * t.g >> 8) + t.ng), (byte)((p.b * t.b >> 8) + t.nb), 255);
                }
            }
        }
        static void Bake(float dark, bool tv, int flick)
        {
            if (shade == null) shade = new Px[RW * RH];
            var lv = new float[RW * RH]; var add = new Vector4[RW * RH];
            void Put(int cx, int cy, Lamp l, float pow)
            {
                float k = 1f / (l.r * l.r);
                for (int y = Mathf.Max(5, cy - l.r); y < Mathf.Min(RH - 4, cy + l.r); y++) // sáng trong bốn bức vách thôi
                    for (int x = Mathf.Max(5, cx - l.r); x < Mathf.Min(RW - 5, cx + l.r); x++)
                    {
                        float d = ((x - cx) * (x - cx) + (y - cy) * (y - cy) * 1.25f) * k;
                        if (((x + y) & 1) == 0) d += .07f; // hai điểm kề nhau lệch nhau: viền quầng sáng ra điểm ảnh, không mượt
                        if (d >= 1) continue;
                        float v = Mathf.Ceil((1 - d) * 5) / 5 * pow; int o = y * RW + x;
                        if (v > lv[o]) lv[o] = v;
                        add[o] += new Vector4(l.c.r, l.c.g, l.c.b, 255) * v;
                    }
            }
            bool cut = CupDien.On; if (cut) Put(LampAt.x / 3, LampAt.y / 3 - 10, new Lamp(0, 0, 56, WARM), 1); // cúp điện: chỉ còn cây đèn bão Dì Nga để trước cửa
            foreach (var it in Room.Items())
            {
                if (cut && it.key != "den-bao" && it.key != "kv-dendong" && it.key != "be-ca" && it.key != "kv-hoca") continue;
                var p = it.Pos; int cx = p.x / 3, cy = p.y / 3;
                if (Lamps.TryGetValue(it.key, out var l) && (Always.Contains(it.key) || Lit(it.key))) Put(cx + l.dx, cy - l.up, l, 1);
                else if (tv && it.key == "ma-tv") Put(cx, cy - 6, new Lamp(0, 0, 30 + flick * 2, COOL), .8f + flick * .1f);
            }
            var n = Pal.Night;
            for (int i = 0; i < lv.Length; i++)
            {
                float a = dark * (1 - lv[i] * .92f), m = (1 - a) * 256, w = lv[i] * .5f * Mathf.Min(1, dark * 2); var t = add[i].w > 0 ? add[i] / add[i].w : Vector4.one; // ánh đèn vàng: bớt xanh đi chứ không cộng thêm trắng
                shade[i] = new Px { r = (int)(m * (1 - w * (1 - t.x))), g = (int)(m * (1 - w * (1 - t.y))), b = (int)(m * (1 - w * (1 - t.z))), nr = (int)(n.r * a), ng = (int)(n.g * a), nb = (int)(n.b * a) };
            }
        }

        // ---------- chỗ mèo leo lên nằm: lệch ngang, cao hơn đáy món đồ (điểm ảnh) ----------
        static readonly Dictionary<string, (int dx, int up)> Perch = new Dictionary<string, (int, int)>
        {
            { "nhac-piano", (0, 23) }, { "nhac-organ", (0, 14) }, { "nhac-loa", (-8, 26) }, { "tra-ban", (0, 11) }, { "ban-tra", (0, 11) }, { "tra-vuonda", (0, 14) }, { "tra-chieu", (0, 10) },
            { "truong-bancogiao", (0, 12) }, { "truong-tusach", (0, 34) }, { "ve-ban", (0, 8) }, { "song-thungda", (0, 15) }, { "song-ghe", (0, 10) }, { "game-bida", (0, 16) }, { "game-tv", (-19, 13) },
            { "game-luoi", (0, 6) }, { "ngoai-tuao", (0, 32) }, { "ngoai-tuchen", (0, 24) }, { "ngoai-khanren", (-5, 10) }, { "ngoai-ghe", (-8, 8) }, { "mo-tham", (0, 9) }, { "caphe-quay", (7, 13) },
            { "caphe-ban", (0, 10) }, { "caphe-banh", (0, 22) }, { "kem-quay", (0, 18) }, { "choi-tham", (0, 14) }, { "tap-ghe", (0, 11) }, { "ma-hom", (0, 7) }, { "baotang-basung", (-6, 4) },
            { "kv-leu", (0, 1) }, { "kv-ghenoel", (0, 9) }, { "kv-thammeo", (0, 9) }, { "gau-bong", (0, 3) }, { "tham", (0, 8) }, { "giuong", (0, 10) }, { "nem", (0, 8) }, { "ke-sach", (0, 27) }, { "choi-nha", (6, 25) },
        };
        public static bool CanPerch(string id, out int dx, out int up) { bool b = Perch.TryGetValue(id, out var p); dx = p.dx; up = p.up; return b; }
        public class Seat { public string key; public Vector2 front, at; public float layer; public Vector2Int pos; }
        /// <summary>một chỗ leo được trong phòng đang đứng, chưa con nào nằm; null nếu không có</summary>
        public static Seat FindSeat(Func<string, bool> taken, Func<float, float, bool> free, string want = null)
        {
            if (!On) return null;
            var l = new List<Seat>();
            foreach (var it in Room.Items())
            {
                if (want != null && it.key != want || !Perch.TryGetValue(it.key, out var p) || taken(it.key)) continue;
                var q = it.Pos; var fr = new Vector2(q.x + p.dx * 3, q.y + 10);
                if (!free(fr.x, fr.y)) { fr = new Vector2(q.x + it.im.w * 3 / 2 + 14, q.y); if (!free(fr.x, fr.y)) { fr.x = q.x - it.im.w * 3 / 2 - 14; if (!free(fr.x, fr.y)) continue; } }
                l.Add(new Seat { key = it.key, front = fr, at = new Vector2(q.x + p.dx * 3, q.y - p.up * 3), layer = it.under ? q.y - p.up * 3 : q.y + .5f, pos = q });
            }
            return l.Count == 0 ? null : l[UnityEngine.Random.Range(0, l.Count)];
        }
        /// <summary>món đó còn nằm đúng chỗ cũ không (dời đi, cất đi thì mèo nhảy xuống)</summary>
        public static bool Holds(Seat s) { foreach (var it in Room.Items()) if (it.key == s.key) return it.Pos == s.pos; return false; }

        // ---------- bướm: từ ba chậu cây, bữa nay hay hôm qua có tưới ----------
        class Fly { public int k; public float t, sp; public Vector2 c, r; public Vector2 At => c + new Vector2(Mathf.Sin(t * sp) * r.x + Mathf.Sin(t * sp * 2.3f) * 10, Mathf.Cos(t * sp * .8f) * r.y + Mathf.Sin(t * 5) * 3); }
        static readonly List<Fly> flies = new List<Fly>(); static Img[] flyFr; static float flyT;
        public static bool IsPlant(string id) => Array.IndexOf(Plants, id) >= 0;
        static readonly int[] HacNot = { 60, 64, 67, 72, 76, 79, 84, 88 }, PianoNot = { 64, 62, 60, 62, 64, 64, 64, 60 };
        static readonly string[] Plants = { "cay-canh", "cay-sanh", "cay-mai", "tra-bonsai", "vuon-co", "vuon-leo", "vuon-xuongrong", "vuon-kehoa", "vuon-cattron", "vuon-bang", "kv-bonghoa", "st-vantho", "st-lai", "st-maoga", "st-layon", "st-daubiec", "st-huongduong", "le-cuc", "le-tac", "le-dao", "le-nieu", "le-oaihuong", "le-xobong", "le-batang" };
        static List<Room.Item> PlantsHere() => Room.Items().FindAll(z => Array.IndexOf(Plants, z.key) >= 0);
        static bool Watered(int room, int day) => Life.N("d:tuoi" + room, -9) == day;
        static void Butterflies(Game g, float dt)
        {
            foreach (var f in flies) f.t += dt;
            if ((flyT -= dt) > 0) return; flyT = 1;
            bool day = g.Hour % 24 >= 6 && g.Hour % 24 < 17.5f; var pl = PlantsHere();
            int want = day && pl.Count >= 3 && (Watered(Room.cur, g.day) || Watered(Room.cur, g.day - 1)) ? Mathf.Min(6, pl.Count - 1) : 0;
            while (flies.Count > want) flies.RemoveAt(flies.Count - 1);
            if (flies.Count >= want) return;
            var h = pl[UnityEngine.Random.Range(0, pl.Count)]; var p = h.Pos;
            flies.Add(new Fly { k = (Trends.StableHash(h.key) & 0xffff + flies.Count) % 6, t = UnityEngine.Random.value * 20, sp = UnityEngine.Random.Range(.45f, .9f), c = new Vector2(Mathf.Clamp(p.x, 100, 540), Mathf.Clamp(p.y - h.im.h * 3, 90, 250)), r = new Vector2(UnityEngine.Random.Range(24, 70), UnityEngine.Random.Range(12, 30)) });
            if (Life.N("buom") == 0) { Life.Set("buom", 1); g.ui.Toast(Lang.T("Cây xanh tốt quá, có bướm bay vô phòng.")); }
        }
        public static int FlyCount => flies.Count;
        public static void Layers(List<(float y, Action draw)> l, Canvas32 c, Func<float, int> sx, Func<float, int> sy)
        {
            if (flies.Count == 0 || !Art.Has("props/buom21")) return;
            if (flyFr == null) { var im = Art.Img("props/buom21"); flyFr = new Img[48]; for (int i = 0; i < 48; i++) flyFr[i] = im.Sub(i % 8 * 16, i / 8 * 16, 16, 16); }
            foreach (var f in flies) { var ff = f; l.Add((f.c.y + 200, () => { var p = ff.At; TopView.Blit(c, flyFr[ff.k * 8 + (int)(ff.t * 9) % 4], sx(p.x), sy(p.y), 2); })); }
        }
        static void Water(Game g, Room.Item it)
        {
            int r = Room.cur; var l = PlantsHere();
            if (Watered(r, g.day)) { Shake(it.key, 1.5f, .4f); Sfx.Play("click", .5f); Tell(g, it.key, Lang.T("Đất còn ướt. Cây trong nhà chết vì tưới nhiều chứ ít khi chết khát.")); return; }
            Life.Mark("tuoi" + r); Life.Add("tuoi_n"); Sfx.Play("splash", .7f, 1.4f);
            for (int i = 0; i < l.Count; i++) { var p = l[i]; float w = i * .18f; After(w, () => { Shake(p.key, 1.5f, .5f); Sfx.Play("splash", .35f, 1.5f + UnityEngine.Random.value * .4f); }); Emo(DROP, () => new Vector2(p.Pos.x, p.Pos.y - p.im.h * 3 - 4), 1.2f, w); }
            Tell(g, it.key, l.Count == 1 ? Lang.T("Tưới một ca nước. Mai đất khô rồi tưới tiếp.") : string.Format(Lang.T("Tưới một lượt {0} chậu trong phòng. Mai đất khô rồi tưới tiếp."), l.Count));
        }

        // ---------- câu nói ----------
        static void Tell(Game g, string key, string s, float sec = 6) => g.home?.Tell(key, s, sec);
        /// <summary>lần lượt từng câu, hết thì quay lại câu đầu</summary>
        static void Turn(Game g, string key, string[] says) => Tell(g, key, says[(Life.N("xt:" + key, 1) - 1 + says.Length) % says.Length]);
        static bool Today(string id) => Life.Today("td:" + id);
        static bool Cat => RoomCats.First(out _);
        static float R(float a, float b) => UnityEngine.Random.Range(a, b);

        static int combo, pulls; static float comboT;
        static readonly HashSet<string> Seats = new HashSet<string> { "game-luoi", "song-ghe", "ngoai-ghe", "kv-ghenoel", "tap-ghe" }; // mèo nằm ngay chỗ mình ngồi

        static Dictionary<string, Toy> Build()
        {
            var d = new Dictionary<string, Toy>();
            void T(string id, string verb, Action<Game, Room.Item> act) => d[id] = new Toy { verb = verb, act = act };
            void Q(string id, string verb, Action<Game, Room.Item> f, params string[] says) => T(id, verb, (g, it) => { f?.Invoke(g, it); if (says.Length > 0) Turn(g, it.key, says); });
            Action<Game, Room.Item> Tap(float pow = 2, string snd = "click", float pitch = 1) => (g, it) => { Shake(it.key, pow, .5f); Sfx.Play(snd, .6f, pitch); };
            Action<Game, Room.Item> Jump(float pow = 3, string snd = "pick", float pitch = 1) => (g, it) => { Hop(it.key, pow, .3f); Sfx.Play(snd, .6f, pitch); };

            // đèn: chỉ tắt, bật
            foreach (var id in Lamps.Keys) if (!Always.Contains(id) && id != "caphe-open") { string k = id; d[id] = new Toy { dyn = () => Lit(k) ? Lang.T("Tắt đèn") : Lang.T("Mở đèn"), act = Toggle }; }
            d["caphe-open"] = new Toy { dyn = () => Lit("caphe-open") ? Lang.T("Tắt bảng") : Lang.T("Mở bảng"), act = (g, it) => { Toggle(g, it); Tell(g, it.key, Lit(it.key) ? Lang.T("Bảng sáng rồi. Bà con đi ngang thấy là ghé.") : Lang.T("Tắt bảng. Bữa nay nghỉ, khỏi ai ghé.")); } };
            // cây: một lần tưới là tưới hết chậu trong phòng
            foreach (var id in Plants) T(id, Lang.T("Tưới cây"), Water);

            // nhạc cụ
            foreach (var id in NhacScreen.Ids) { string k = id; T(id, NhacScreen.Verb(id), (g, it) => { Hop(k, 1, .2f); NhacScreen.Open(g, k); }); }
            foreach (var id in new[] { "nhac-loa", "loa-keo" }) T(id, Lang.T("Đổi bài"), (g, it) => { string s = Music.RoomNext(); Hop(it.key, 2, .25f); Sfx.Play("click"); Emo(NOTE2, () => Top(it), 2); Tell(g, it.key, s == null ? Lang.T("Tắt loa, để nhạc tự chạy như cũ.") : Lang.T("Đang mở: ") + s); });
            T("nhac-mic", Lang.T("Hát thử"), (g, it) =>
            {
                var sp = Room.Items().Find(z => z.key == "nhac-loa" || z.key == "loa-keo");
                if (sp != null && Vector2Int.Distance(sp.Pos, it.Pos) < 150)
                {
                    Shake(it.key, 3, .8f); Shake(sp.key, 2, .8f); Synth.Screech(); RoomCats.Startle(); Tell(g, it.key, Lang.T("Đứng gần loa quá, micro hú một tiếng muốn điếc tai.")); return;
                }
                Hop(it.key, 1, .2f); Sfx.Play("click"); Emo(NOTE, () => g.home == null ? Top(it) : g.home.Head, 1.8f); Emo(NOTE2, () => g.home == null ? Top(it) : g.home.Head, 1.6f, 1.8f);
                Turn(g, it.key, new[] { Lang.T("A lô, một hai ba bốn. Tiếng rõ, có điều không có ai nghe."), Lang.T("Hát thử một câu vọng cổ. Xuống hò không kịp hơi."), Lang.T("Hát nhỏ thôi, tường phòng trọ mỏng lắm.") });
            });

            // chơi được: máy game, rổ, giá vẽ, bảng phấn, vườn đá, hồ cá
            foreach (var id in ArcadeScreen.Ids) { string k = id; T(id, ArcadeScreen.Verb(id), (g, it) => { Hop(k, 1, .2f); ArcadeScreen.Open(g, k); }); }
            foreach (var id in PaintScreen.Ids) { string k = id; T(id, PaintScreen.Verb(id), (g, it) => { Hop(k, 1, .2f); PaintScreen.Open(g, k); }); }
            for (int i = 0; i < Gallery.N; i++) Q(Gallery.Id(i), Lang.T("Ngắm tranh"), null, Lang.T("Đứng ngắm một hồi. Vẽ vầy mà treo lên coi cũng được ghê."), Lang.T("Lùi ra hai bước coi cho hết bức. Đụng cái giường."), Lang.T("Có chỗ lem màu. Để vậy, mới biết là vẽ tay."), Lang.T("Ngó gần thì ra mấy ô màu, ngó xa thì ra hình."));
            foreach (var id in TankScreen.Ids) { string k = id; T(id, Lang.T("Coi hồ cá"), (g, it) => TankScreen.Open(g, k)); }

            // góc tập
            T("tap-chay", Lang.T("Chạy bộ"), (g, it) =>
            {
                var p = it.Pos; float m = 0; Strip("tap-chay", 999, 14); Sfx.Play("select");
                g.home.Begin(new HomeScene.Doing
                {
                    at = new Vector2(p.x, p.y - 24), layer = p.y + 1, dir = TopView.UP, walk = 11, len = 120, tick = t => m += t * 3.2f, label = () => Mathf.RoundToInt(m) + " m",
                    end = () =>
                    {
                        Stop("tap-chay"); int all = Life.Add("chay_m", Mathf.RoundToInt(m)); Emo(DROP, () => g.home == null ? Top(it) : g.home.Head, 1.6f);
                        Tell(g, "tap-chay", string.Format(Lang.T("Chạy được {0} mét mà người vẫn đứng y chỗ cũ. Cộng hết lại là {1} km."), Mathf.RoundToInt(m), (all / 1000f).ToString("0.0", Lang.Num)));
                    }
                });
            });
            T("tap-bao", Lang.T("Đấm"), (g, it) =>
            {
                combo = comboT > 0 ? combo + 1 : 1; comboT = 2.2f; int all = Life.Add("dam");
                Shake("tap-bao", 3 + Mathf.Min(3, combo * .15f), .8f); Sfx.Play("crash", .4f, R(1.3f, 1.7f)); g.home.Lunge(it.Pos);
                Text(combo + "", new Vector2(it.Pos.x + it.im.w * 1.5f + 18 + R(-6, 6), it.Pos.y - it.im.h * 2.4f), combo % 10 == 0 ? Pal.OrangeLight : Pal.WallYLight);
                if (combo == 30 && !Today("dam")) { Life.Mark("td:dam"); g.ui.Notify(Lang.T("Phòng con đóng đinh hả? Thình thịch nãy giờ, dì tưởng sập vách."), Lang.T("Dì Nga")); }
                if (all == 100 || all == 500 || all == 1000) Tell(g, "tap-bao", string.Format(Lang.T("Tổng cộng {0} cú rồi. Bao cát chưa hư, tay thì hơi đỏ."), all));
            });
            void Reps(string id, string verb, int n, float bob, params string[] says) => T(id, verb, (g, it) =>
            {
                int k = 0; var p = it.Pos; bool on = id == "tap-ghe"; string cat = on ? RoomCats.On(id) : null; if (cat != null) { Tell(g, id, string.Format(Lang.T("Ghế có chủ rồi. {0} mở một mắt ngó rồi ngủ tiếp."), cat)); return; }
                Sfx.Play("select");
                g.home.Begin(new HomeScene.Doing
                {
                    at = on ? new Vector2(p.x, p.y - 3) : g.home.Side(it), layer = on ? p.y + 1 : -1, sit = on, dir = TopView.DOWN, len = n * .55f + .2f, bob = t => Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t / .55f * Mathf.PI)) * bob),
                    tick = t => { int q = Mathf.Min(n, (int)(g.home.DoneFor / .55f)); if (q > k) { k = q; Hop(id, 2, .2f); Sfx.Play("click", .5f, .7f + k * .04f); Text(k + "", g.home.Head + new Vector2(0, -6)); } },
                    end = () => { if (k >= n) Turn(g, id, says); }
                });
            });
            Reps("tap-ta", Lang.T("Nâng tạ"), 10, 3, Lang.T("Nâng đủ mười cái. Cục một ký, mà mười cái là mười cái."), Lang.T("Nâng tới cái thứ bảy thì nhớ ra chưa ăn cơm."), Lang.T("Đổi qua cục năm ký. Mai chắc cầm ga không nổi."));
            Reps("tap-ghe", Lang.T("Đẩy tạ"), 8, 2, Lang.T("Đẩy được tám cái rồi nghỉ. Nghỉ lâu hơn đẩy."), Lang.T("Anh Hùng nói đúng, nằm đây coi điện thoại êm thiệt."));
            T("tap-bong", Lang.T("Nhún thử"), (g, it) => { for (int i = 0; i < 4; i++) { int k = i; After(i * .34f, () => { Hop("tap-bong", 6 - k * 1.3f, .32f); Sfx.Play("drum", .35f - k * .06f, 1.7f); }); } Turn(g, it.key, new[] { Lang.T("Nhún mấy cái rồi ngồi lên. Lưng thẳng được chừng một phút."), Lang.T("Trái banh lăn tuốt vô góc, phải đi lượm về.") }); });

            // đồ chơi
            foreach (var id in new[] { "choi-tau", "kv-tau" }) { string k = id; T(id, Lang.T("Cho tàu chạy"), (g, it) => { Slide(k, 12, 5); Shake(k, 1, 5); Sfx.Play("coi-tau", .35f, 1.5f); After(3.4f, () => Sfx.Play("coi-tau", .2f, 1.7f)); RoomCats.Watch(it.Pos, 7, 3); Turn(g, k, new[] { Lang.T("Tu tu! Tàu chạy một vòng rồi dừng ngay chỗ cũ."), Lang.T("Lấy hộp sữa làm thêm một toa. Chạy được nửa vòng thì rớt."), Lang.T("Tàu chạy ngang, bụi dưới gầm bàn bay ra một nùi.") }); }); }
            Q("choi-xe", Lang.T("Cho xe đua"), (g, it) => { Slide("choi-xe", 16, 1.6f); Sfx.Play("rev", .3f, 1.8f); RoomCats.Watch(it.Pos, 4, 2); }, Lang.T("Kéo lùi rồi thả. Chiếc đỏ chạy thẳng vô gầm giường."), Lang.T("Cho ba chiếc đua. Chiếc xanh lá về nhất, hai chiếc kia đụng nhau."));
            Q("choi-nha", Lang.T("Ngó vô trong"), Tap(1.5f), Lang.T("Bàn ăn trong nhà dọn sẵn ba cái chén, cái nào cũng bằng móng tay."), Lang.T("Có cái ghế ngã. Lấy đầu ngón tay dựng lại."));
            Q("choi-hiepsi", Lang.T("Hỏi thăm"), Jump(2), Lang.T("Hai ông đứng canh suốt đêm. Sáng nay không có con ma nào vô."), Lang.T("Đổi chỗ hai ông cho đỡ mỏi chân."));
            Q("robot-tit", Lang.T("Lên dây cót"), (g, it) => { Slide("robot-tit", 7, 2.4f); Shake("robot-tit", 1.5f, 2.4f); for (int i = 0; i < 6; i++) After(i * .38f, () => Sfx.Play("click", .5f, 1.4f)); RoomCats.Watch(it.Pos, 5, 2); }, Lang.T("Robot bước ba bước rồi quẹo vô chân bàn."), Lang.T("Cái tay dán lại vẫn chắc. Tít nói đúng."));
            Q("linh-go", Lang.T("Chào"), Jump(2, "click", .8f), Lang.T("Đứng nghiêm chào ông lính một cái. Ổng không chào lại."), Lang.T("Ông lính gác cả năm chưa xin nghỉ bữa nào."));
            void Hug(string id, params string[] says) => T(id, Lang.T("Ôm một cái"), (g, it) => { Hop(id, 2, .3f); Sfx.Play("pick", .5f, .8f); Emo(HEART, () => Top(it), 1.6f); if (!Today("om")) { Life.Mark("td:om"); Life.Soul(g, 1); } Turn(g, id, says); });
            Hug("mo-thubong", Lang.T("Ôm cả ba đứa một lượt. Vừa đủ hai cánh tay."), Lang.T("Con ở giữa bị rớt. Lượm lên phủi bụi rồi xin lỗi nó."));
            Hug("mo-bupbe", Lang.T("Vuốt lại mái tóc xanh. Cắt hơi lệch mà coi cũng có duyên."));
            Hug("gau-bong", Lang.T("Nó chiếm chỗ thiệt mà êm."), Lang.T("Ngồi dựa con gấu, ngủ gục hồi nào không hay."));
            T("mo-bongbay", Lang.T("Khều"), (g, it) => { Hop(it.key, 4, .9f); Shake(it.key, 2, 1.2f); Sfx.Play("click", .4f, 1.6f); RoomCats.Watch(it.Pos, 4, 2); });

            // góc nhà ma
            T("ma-tv", Lang.T("Mở TV"), (g, it) =>
            {
                Strip("ma-tv", 14, 9); Synth.Static(); RoomCats.Watch(it.Pos, 9, 2);
                Turn(g, it.key, new[] { Lang.T("Kênh 3 toàn sọc. Vỗ hông máy hai cái, vẫn sọc."), Lang.T("Kênh 5 nghe được tiếng dao thớt. Chắc ai nấu ăn, mà hình thì chịu."), string.Format(Lang.T("Kênh 7 báo thời tiết bữa nay: {0}. Nghe tới đó thì mất tiếng."), Market.Low(g.weather.Forecast())),
                    Lang.T("Kênh 9 chiếu đá banh. Không thấy trái banh đâu, nghe người ta la là biết vô."), Lang.T("Kênh 11 có cải lương. Nghe đúng khúc hay thì máy xẹt một cái."), Lang.T("Kênh 13 có ông nào đọc truyện ma. Tắt lẹ."), Lang.T("Xoay râu ăng ten qua trái thì có hình, buông tay ra là mất.") });
            });
            T("ma-sach", Lang.T("Lật sách"), (g, it) =>
            {
                Strip("ma-sach", 3.6f, 10); Sfx.Play("pick", .5f, .7f);
                Kitchen.Load(); var un = Kitchen.recipes.FindAll(r => !Kitchen.known.Contains(r.id));
                if (un.Count == 0) { Tell(g, it.key, Lang.T("Lật từ đầu tới cuối, món nào bác bảo vệ ghi cũng nấu được hết rồi.")); return; }
                var rc = un[(Life.N("xt:ma-sach") * 7 + g.day) % un.Count]; string s = ""; for (int i = 0; i < rc.items.Count; i++) { int bi = Bag.Find(rc.items[i]); s += (i > 0 ? ", " : "") + (bi >= 0 ? Bag.Defs[bi].name.ToLower() : rc.items[i]); }
                Tell(g, it.key, string.Format(Lang.T("Trang {0}, chữ bác bảo vệ: {1}. Gồm {2}. Nấu chung một nồi."), 3 + (Trends.StableHash(rc.id) & 63), rc.name, s), 12);
            });
            T("ma-guong", Lang.T("Soi gương"), (g, it) => { Strip("ma-guong", 2.4f, 5); Synth.Spook(); Turn(g, it.key, new[] { Lang.T("Trong gương thấy đủ giường, tủ, cửa sổ. Chỉ không thấy mình."), Lang.T("Gương nhe răng cười. Cười lại cho phải phép."), Lang.T("Hỏi gương ai giao hàng lẹ nhất xóm. Gương làm thinh.") }); });
            Q("ma-hom", Lang.T("Gõ nắp"), (g, it) => { for (int i = 0; i < 3; i++) After(i * .22f, () => { Sfx.Play("drum", .4f, 1.8f); Shake("ma-hom", 1.5f, .2f); }); for (int i = 0; i < 2; i++) After(1.3f + i * .22f, () => { Sfx.Play("drum", .25f, 1.4f); Hop("ma-hom", 1, .15f); }); After(1.4f, RoomCats.Startle); }, Lang.T("Gõ nắp ba cái. Bên trong gõ lại hai cái."), Lang.T("Bộ xương nằm khoanh tay trước bụng. Coi bộ đang nghỉ giữa hai suất diễn."), Lang.T("Hé ra coi. Có miếng giấy ghi: diễn viên đang ngủ."));
            Q("ma-matna", Lang.T("Đeo thử"), (g, it) => { Sfx.Play("whistle", .3f, .5f); RoomCats.Startle(); }, Lang.T("Đeo cái trắng. Chưa tới một phút đã đổ mồ hôi."), Lang.T("Đeo cái xanh vô soi gương, tự mình thấy hết hồn."));
            foreach (var id in new[] { "ma-treo", "kv-ma" }) { string k = id; T(id, Lang.T("Hù"), (g, it) => { Hop(k, 6, .5f); Synth.Spook(); After(.2f, RoomCats.Startle); Turn(g, k, new[] { Lang.T("Hù một cái. Con ma đứng yên, mình giật mình trước."), Lang.T("Hù lần nữa. Nó quen rồi.") }); }); }
            Q("vac-xanh", Lang.T("Khuấy"), (g, it) => { Shake("vac-xanh", 1.5f, 1.2f); for (int i = 0; i < 5; i++) After(i * .25f, () => Sfx.Play("splash", .25f, R(.6f, 1))); }, Lang.T("Khuấy ba vòng. Nó sôi lục bục thêm một hồi rồi thôi."), Lang.T("Nếm thử một muỗng. Vị y như rau má."));

            // trường học, sách vở
            T("truong-bancogiao", Lang.T("Kéo hộc bàn"), Drawer);
            Q("truong-tusach", Lang.T("Đọc thử"), Tap(1, "pick", .7f), Lang.T("Rút đại một cuốn. Trang đầu có chữ Lan Anh 4A, bút chì mờ rồi."), Lang.T("Trong cuốn địa lý có ép cái lá bàng. Khô queo mà còn đỏ."), Lang.T("Cuốn truyện mất ba trang cuối. Có đứa viết tay thêm: rồi ai cũng về nhà ăn cơm."), Lang.T("Có tờ giấy kẹp làm dấu: thứ sáu trả. Không ghi thứ sáu năm nào."));
            Q("ke-sach", Lang.T("Đọc thử"), Tap(1, "pick", .7f), Lang.T("Mở tập thơ của Lan. Trang có chữ ký quăn góc rồi, tại lật hoài."), Lang.T("Đọc được hai bài thơ thì buồn ngủ. Thơ hay, tại bữa nay chạy nhiều."), Lang.T("Có cuốn dạy sửa xe. Hình vẽ thì hiểu, chữ thì không."));
            Q("truong-tusat", Lang.T("Mở coi"), Tap(1.5f, "crash", 2), Lang.T("Trong tủ có một chiếc dép với trái banh xẹp. Dép bên trái."), Lang.T("Cánh tủ dán đầy hình cầu thủ, có ông giải nghệ lâu rồi."));
            Q("truong-ban", Lang.T("Ngồi thử"), Tap(1.5f, "drum", 1.8f), Lang.T("Ngồi vô, đầu gối đụng gầm bàn cái cốp."), Lang.T("Hộc bàn còn cục gôm, mòn bằng hột bắp."));
            Q("truong-bando", Lang.T("Kiếm phố mình"), null, Lang.T("Kiếm hoài mới ra phố mình. Có ai lấy bút bi chấm sẵn ở đó rồi."), Lang.T("Đo bằng lóng tay: từ đây ra biển chưa tới một lóng."));
            Q("dia-cau", Lang.T("Quay thử"), (g, it) => { Shake("dia-cau", 1, 1.2f); for (int i = 0; i < 6; i++) After(i * i * .04f, () => Sfx.Play("click", .35f, 1.5f)); }, Lang.T("Quay một vòng, lấy tay chặn lại. Trúng ngay giữa biển."), Lang.T("Chặn trúng Nhật Bản. Chú Năm chưa chấm đỏ chỗ này."), Lang.T("Chặn trúng sa mạc. Nghe thôi đã khát nước."), Lang.T("Quay trúng ngay nhà mình. Khỏi đi đâu hết."));
            T("dong-ho", Lang.T("Nghe gõ"), (g, it) => { int h = ((int)g.Hour % 24 + 11) % 12 + 1; for (int i = 0; i < h; i++) After(i * .75f, () => { Synth.Bell(196); Shake("dong-ho", .8f, .3f); }); Tell(g, it.key, string.Format(Lang.T("Đồng hồ gõ {0} tiếng, lẹ hơn điện thoại hai phút."), h), 4 + h * .5f); });

            // nhà ngoại
            T("ngoai-tuao", Lang.T("Thay đồ"), (g, it) => { Hop(it.key, 1, .2f); Town.Wardrobe(g); });
            T("moc-ao", Lang.T("Thay đồ"), (g, it) => { Hop(it.key, 1, .2f); Town.Wardrobe(g); });
            Q("ngoai-banphan", Lang.T("Soi gương"), Tap(1), Lang.T("Soi cái gương ố. Tóc xẹp lép vì đội nón cả ngày."), Lang.T("Chải đầu bảy cái, đội nón vô là như cũ."));
            Q("ngoai-tuchen", Lang.T("Mở tủ"), Tap(1.5f, "click", .8f), Lang.T("Mở tủ kiếm bánh. Có chén, có dĩa, không có bánh."), Lang.T("Lục tới ngăn dưới cùng, lòi ra cái muỗng cà phê cong queo."));

            // xưởng vẽ, bảo tàng
            T("ve-gom", Lang.T("Gõ nghe thử"), (g, it) => { int k = Life.N("xt:ve-gom"); for (int i = 0; i < 3; i++) { int n = i; After(i * .28f, () => { Synth.Bell(new[] { 330f, 262f, 392f }[(n + k) % 3]); Hop("ve-gom", 1, .15f); }); } Turn(g, it.key, new[] { Lang.T("Mỗi cái kêu một giọng. Cái giữa hơi méo mà kêu hay nhất."), Lang.T("Gõ ba cái chum, nghe na ná chuông xe đạp.") }); });
            Q("baotang-basung", Lang.T("Coi kỹ"), Tap(1, "click", .7f), Lang.T("Ông Tám ghi trên bảng: khủng long ba sừng dài chừng tám chín mét, ăn toàn cây cỏ."), Lang.T("Lấy miếng thạch cao dư ráp thử sau gáy. Hổng giống."));
            Q("baotang-codai", Lang.T("Coi kỹ"), Tap(1, "click", .7f), Lang.T("Ông Tám ghi trên bảng: loài cổ dài nặng bằng mấy con voi, sống bằng lá cây."), Lang.T("Ngước lên đếm đốt xương cổ. Đếm tới mười mấy thì mỏi cổ."));
            Q("kv-diorama", Lang.T("Coi kỹ"), Tap(1, "click", .7f), Lang.T("Hai con nhỏ đứng sát chân mẹ. Phía sau vẽ nguyên một cánh rừng."));
            Q("kv-khunglongbong", Lang.T("Đi rón rén"), (g, it) => Emo(ZZZ, () => Top(it), 2.4f), Lang.T("Rón rén đi ngang. Nó vẫn ngủ."), Lang.T("Nó ngáy nhỏ xíu, chắc tưởng tượng thôi."));
            Q("baotang-tranh", Lang.T("Ngó lại"), null, Lang.T("Bước qua trái, cổ dòm theo. Bước qua phải cũng vậy."), Lang.T("Làm mặt xấu với cổ. Cổ vẫn cười y vậy."));
            Q("baotang-binh", Lang.T("Nghe thử"), Tap(1), Lang.T("Kề tai vô miệng bình. Nghe ù ù, chắc tiếng xe ngoài hẻm."), Lang.T("Nói nhỏ vô bình một câu. Không thấy dội lại."));
            Q("baotang-buom", Lang.T("Coi kỹ"), null, Lang.T("Coi gần mới thấy con xanh xếp bằng giấy gói kẹo."), Lang.T("Đếm được bốn con. Ông Tám nói cháu xếp hư hết hai chục con mới được bốn."));
            Q("baotang-tuong", Lang.T("Đứng nghiêm"), Tap(.8f, "click", .6f), Lang.T("Đứng nghiêm kế bên coi ai lì hơn. Thua."), Lang.T("Phủi bụi trên vai ông tượng. Bữa nay coi ổng tỉnh táo hơn."));
            Q("kv-mayquay", Lang.T("Hô diễn"), (g, it) => { Sfx.Play("shutter"); Hop("kv-mayquay", 1, .2f); }, Lang.T("Đứng sau máy quay hô diễn. Có mình nghe."), Lang.T("Máy hết quay được mà ai đi ngang cũng đứng lại vuốt tóc."));
            T("kv-anhkhach", Lang.T("Coi sổ khách"), (g, it) => GuestBook.Open(g));
            T("bang-ghim", Lang.T("Coi hình phố"), (g, it) => PhotoAlbumScreen.Open(g));

            // ăn uống: mỗi ngày phố một lần
            T("caphe-quay", Lang.T("Pha cà phê"), (g, it) =>
            {
                if (Today("caphe")) { Shake(it.key, 1, .3f); Sfx.Play("click", .5f); Tell(g, it.key, Lang.T("Bữa nay uống rồi. Uống nữa là tối thức trắng.")); return; }
                Life.Mark("td:caphe"); Shake(it.key, 1.2f, 1.6f); Synth.Steam(); Needs.Buff("tinh"); g.Skip(5); After(1.5f, () => { Sfx.Play("pick", .7f); Emo(SUN, () => g.home == null ? Top(it) : g.home.Head, 1.8f); });
                Turn(g, it.key, new[] { Lang.T("Máy kêu ầm ầm mà cà phê thơm thiệt. Uống xong tỉnh hẳn."), Lang.T("Pha ly đen đá, khuấy leng keng nghe cho vui tai."), Lang.T("Lỡ tay hơi nhiều sữa. Thôi kệ, ngọt cũng ngon.") });
            });
            T("caphe-banh", Lang.T("Lấy thử"), (g, it) => { Shake(it.key, 1, .4f); Sfx.Play("click", .6f, 1.5f); Turn(g, it.key, new[] { Lang.T("Cầm thử một cái bánh mẫu. Nhẹ hều, gõ nghe cốc cốc."), Lang.T("Nhìn mấy cái bánh giả riết rồi thèm bánh thiệt.") }); });
            T("kem-quay", Lang.T("Múc kem"), (g, it) =>
            {
                if (Today("kem")) { Shake(it.key, 1, .3f); Sfx.Play("click", .5f); Tell(g, it.key, Lang.T("Bữa nay ăn rồi. Chừa bụng mai ăn vị khác.")); return; }
                Life.Mark("td:kem"); Hop(it.key, 1, .3f); Sfx.Play("pick", .7f); Needs.Buff("vui"); g.Skip(5); Emo(HEART, () => g.home == null ? Top(it) : g.home.Head, 1.8f);
                string v = new[] { Lang.T("dâu"), Lang.T("lá dứa"), Lang.T("xoài"), Lang.T("dừa") }[Life.Add("kem_n") % 4];
                Tell(g, it.key, string.Format(Life.N("kem_n") % 2 == 0 ? Lang.T("Múc một ly kem {0}. Ăn xong mới nhớ là chưa ăn cơm.") : Lang.T("Hai muỗng kem {0}, một muỗng rớt xuống tay, liếm luôn."), v));
            });
            foreach (var id in new[] { "tra-ban", "ban-tra" }) T(id, Lang.T("Pha trà"), (g, it) =>
            {
                if (Today("tra")) { Hop(it.key, 1, .2f); Sfx.Play("click", .5f); Tell(g, it.key, Lang.T("Ấm này pha từ hồi nãy, nước hai lạt nhách rồi.")); return; }
                Life.Mark("td:tra"); Sfx.Play("splash", .4f, 1.6f); Needs.Buff("am"); g.Skip(5); Emo(DOTS, () => g.home == null ? Top(it) : g.home.Head, 2);
                Turn(g, it.key, new[] { Lang.T("Rót ly trà nóng, ngồi không một chút. Điện thoại kêu cũng để đó."), Lang.T("Trà hơi chát. Uống xong ngồi một hồi thấy ngọt hậu.") });
            });
            Q("song-thungda", Lang.T("Mở nắp"), Jump(2, "click", .7f), Lang.T("Mở nắp ra còn mùi chợ nổi."), Lang.T("Trong thùng còn con dao nhỏ gọt trái cây. Để dành đó, bữa nào bác Ba hỏi thì đưa."));

            // ngồi thử: ngồi lên ghế, chiếu, thảm một lát; bấm hướng hay chạm là đứng dậy
            // dx, up: gót chân lệch mấy điểm so với giữa đáy món đồ; dir -1: nằm
            void Sit(string id, string verb, int dx, int up, int dir, params string[] says) => T(id, verb, (g, it) =>
            {
                var p = it.Pos; string cat = RoomCats.On(id); // ghế có mèo nằm thì nhường, thảm thì ngồi ké bên mép
                if (cat != null && !it.under && Seats.Contains(id)) { Hop(id, 1, .2f); Turn(g, id, new[] { string.Format(Lang.T("Ghế có chủ rồi. {0} mở một mắt ngó rồi ngủ tiếp."), cat), string.Format(Lang.T("{0} đang nằm, thôi mình đứng."), cat) }); return; }
                if (cat != null && it.under) dx = it.im.w / 2 - 5;
                Hop(id, 1, .25f); Sfx.Play("drum", .3f, 1.5f); bool told = false;
                g.home.Begin(new HomeScene.Doing { at = new Vector2(p.x + dx * 3, p.y - up * 3), layer = it.under ? p.y - up * 3 + 1 : p.y + 1, dir = dir < 0 ? TopView.DOWN : dir, len = 1e9f, sit = dir >= 0, lie = dir < 0, stop = Lang.T("Đứng dậy"), tick = t => { if (!told && g.home.DoneFor > .8f) { told = true; Turn(g, id, says); } if (told && g.home.DoneFor > 20 && g.home.DoneFor - t <= 20) RoomCats.Watch(Vector2Int.RoundToInt(g.home.Feet), 25, 1); }, end = () => { Hop(id, 1, .2f); if (!told) Turn(g, id, says); } });
            });
            Sit("game-luoi", Lang.T("Ngồi thử"), 0, 1, TopView.DOWN, Lang.T("Ngồi xuống cái là lún tới vai. Mất một hồi mới đứng dậy được."), Lang.T("Ngồi định nghỉ một phút. Ngó đồng hồ thì hơn một phút rồi."));
            Sit("song-ghe", Lang.T("Ngồi thử"), 0, 0, TopView.DOWN, Lang.T("Ngồi ghế xếp, gác chân lên thùng. Thiếu có con sông."), Lang.T("Ghế kêu cọt kẹt mỗi lần nhúc nhích. Ngồi yên thì nó cũng yên."));
            Sit("ngoai-ghe", Lang.T("Ngồi thử"), -8, 2, TopView.DOWN, Lang.T("Cái này cập kênh thiệt. Gấp miếng giấy chêm vô là êm."), Lang.T("Ngồi cái bên kia. Cái bên kia không cập kênh."));
            Sit("caphe-ban", Lang.T("Ngồi uống nước"), -19, 2, TopView.RIGHT, Lang.T("Ngồi thử cái bàn có cặp cầu hôn. Ngồi một mình thì rộng."), Lang.T("Ngồi ngó ra cửa sổ. Không ai kêu món gì hết, sướng."));
            Sit("kem-ban", Lang.T("Ngồi thử"), -14, 2, TopView.RIGHT, Lang.T("Mặt bàn có khắc hai cái tên với trái tim. Chữ mờ rồi."), Lang.T("Chân bàn dính cục kẹo singum. Thôi kệ, của ai để lại thì để đó."));
            Sit("kv-ghenoel", Lang.T("Ngồi thử"), 0, 3, TopView.DOWN, Lang.T("Ngồi ghế ông Noel. Chân không chạm đất, thấy mình nhỏ xíu."), Lang.T("Trong kẹt ghế có cây kẹo gậy còn nguyên. Chắc ổng để quên."));
            Sit("ban-ghe", Lang.T("Ngồi nghỉ"), -18, 2, TopView.DOWN, Lang.T("Ngồi ghế nhựa đỏ, chống cằm. Bàn có vết mì gói hình tròn."), Lang.T("Ngồi ghế xanh cho đổi gió. Cảnh cũng y vậy."));
            Sit("tra-chieu", Lang.T("Ngồi nghỉ"), 0, 9, TopView.RIGHT, Lang.T("Ngồi xếp bằng được chừng mười phút thì tê chân."), Lang.T("Nằm lăn ra chiếu, mát lưng, khỏi mở quạt."));
            Sit("mo-tham", Lang.T("Nằm lăn"), 0, 6, -1, Lang.T("Nằm lăn một vòng trên thảm. Êm, mà tóc dính lông."), Lang.T("Nằm ngửa ngó trần nhà. Có một vết ố hình con vịt."));
            Sit("kv-thammeo", Lang.T("Ngồi nghỉ"), 0, 9, TopView.LEFT, Lang.T("Ngồi ké một góc thảm. Phần còn lại là của mèo."), Lang.T("Đứng dậy thì quần dính lông đủ ba màu."));
            Sit("tham", Lang.T("Ngồi nghỉ"), 0, 8, TopView.RIGHT, Lang.T("Ngồi bệt xuống thảm cho mát chân."), Lang.T("Dưới mép thảm có đồng năm trăm. Để lại chỗ cũ lấy hên."));

            // xưởng vẽ, góc trà, nhà ngoại, quán cà phê, tiệm kem
            Q("tra-tranh", Lang.T("Ngắm tranh"), null, Lang.T("Đứng coi một hồi. Vẽ có mấy nét mà ra cành đào thiệt."), Lang.T("Lại gần thì thấy mực, lùi ra thì thấy hoa."));
            T("tra-binhphong", Lang.T("Núp phía sau"), (g, it) =>
            {
                var p = it.Pos; bool cat = Cat; Sfx.Play("pick", .4f, .7f); RoomCats.Watch(p, 6, 2);
                g.home.Begin(new HomeScene.Doing { at = new Vector2(p.x, p.y - 12), layer = p.y - 6, dir = TopView.DOWN, len = 5, end = () => Turn(g, "tra-binhphong", cat ? new[] { Lang.T("Núp sau bình phong. Con mèo đi vòng ra sau, ngó một cái rồi bỏ đi."), Lang.T("Núp kỹ lắm mà ló cái nón ra ngoài.") } : new[] { Lang.T("Phòng có một mình, không ai đi kiếm."), Lang.T("Núp kỹ lắm mà ló cái nón ra ngoài.") }) });
            });
            Q("ve-ban", Lang.T("Pha màu"), (g, it) => { Shake(it.key, 1, .4f); for (int i = 0; i < 3; i++) After(i * .2f, () => Sfx.Play("splash", .25f, 1.7f)); }, Lang.T("Trộn xanh với vàng ra màu lá chuối. Trộn thêm đỏ thì ra màu nước rửa cọ."), Lang.T("Trên bàn có vệt sơn khô hình bàn tay. Ướm thử, tay Nhật nhỏ hơn."));
            Q("ve-son", Lang.T("Nạy nắp"), Tap(2, "click", .6f), Lang.T("Nạy nắp bằng muỗng. Muỗng cong, nắp chưa ra."), Lang.T("Nắp bật ra, sơn còn đặc. Khuấy hai vòng rồi đậy lại."));
            Q("ve-tranh", Lang.T("Nhìn mặt nó"), Tap(.8f), Lang.T("Nhìn kỹ thì thấy nó cười chứ đâu có dữ."), Lang.T("Đếm được bảy cái răng, cái nào cũng tô màu khác nhau."));
            Q("ngoai-khanren", Lang.T("Coi khăn"), Tap(.6f, "pick", .8f), Lang.T("Rờ đường ren, mũi nào cũng đều. Móc tay chắc cả tháng mới xong."), Lang.T("Khăn còn mùi long não. Ngửi là nhớ tủ áo của ngoại."));
            Q("mo-hoahong", Lang.T("Ngửi thử"), Jump(1), Lang.T("Toàn mùi nhựa, mà nhìn thì đẹp."), Lang.T("Phủi bụi từng cánh. Bông này khỏi tưới, chỉ cần phủi."));
            Q("caphe-bang", Lang.T("Đọc bảng"), null, Lang.T("Cà phê sữa, bạc xỉu, trà đào. Hàng chữ nhỏ ở dưới: hôm nay bé Na sinh nhật, giảm nửa giá."), Lang.T("Góc bảng có ai vẽ con mèo đội nón. Vẽ bằng phấn mà không nỡ lau."));
            Q("caphe-giatreo", Lang.T("Treo lại ly"), (g, it) => { Shake(it.key, 1, .5f); for (int i = 0; i < 3; i++) { int n = i; After(i * .16f, () => Synth.Bell(new[] { 784f, 988f, 880f }[n])); } }, Lang.T("Treo lại hai cái ly cho ngay. Móc thứ ba gãy thiệt."), Lang.T("Gõ nhẹ cái ly, kêu keng. Ly thiệt chứ không phải đồ mẫu."));
            Q("kem-oc", Lang.T("Ngó lên"), Tap(1.2f), Lang.T("Nhìn một hồi thèm kem. Đầu hẻm có bán."), Lang.T("Cây kem này không chảy. Có điều cũng không ăn được."));
            Q("kem-bang", Lang.T("Đọc giá"), null, Lang.T("Giá năm 2012: kem dừa sáu ngàn, kem sầu riêng tám ngàn."), Lang.T("Có hàng bị gạch ngang, ghi thêm bằng bút: hết sầu riêng."));
            Q("kem-muong", Lang.T("Múc thử"), Jump(4, "click", .6f), Lang.T("Đong thử: một muỗng này bằng hai chén cơm."), Lang.T("Vác cái muỗng lên vai, đi một vòng. Nặng hơn thùng hàng."));
            T("kem-ke", Lang.T("Lấy thử"), (g, it) => { Shake(it.key, 1, .4f); Sfx.Play("click", .6f, 1.5f); Turn(g, it.key, Cat ? new[] { Lang.T("Hai cây ốc quế mẫu bằng nhựa. Cắn thử là biết liền."), Lang.T("Con mèo gặm một góc rồi, còn dấu răng.") } : new[] { Lang.T("Hai cây ốc quế mẫu bằng nhựa. Cắn thử là biết liền."), Lang.T("Để lại cho ngay ngắn. Nhìn vẫn thèm.") }); });

            // bến sông, tiệm game, nhà trẻ
            Q("song-can", Lang.T("Nhấc thử"), Tap(3, "whistle", 1.6f), Lang.T("Nhấc cây dưới cùng lên thử. Nặng tay, chắc kéo cá tám ký thiệt."), Lang.T("Quơ thử một cái, lưỡi câu móc vô tay áo."));
            Q("song-du", Lang.T("Đứng dưới dù"), Tap(1.5f, "pick", .7f), Lang.T("Che dù trong nhà. Dì Nga mà thấy chắc la liền, dì kiêng lắm."), Lang.T("Dù có lỗ thủng bằng ngón tay. Trong nhà thì khỏi lo."));
            Q("song-ca", Lang.T("Coi kỹ"), Tap(.8f), Lang.T("Dưới khung có ghi ngày với cân nặng: tám lạng. Chữ con nít."), Lang.T("Con cá trong khung há miệng to thiệt, đút lọt ngón tay cái."));
            T("song-xe", Lang.T("Đẩy thử"), (g, it) =>
            {
                Slide("song-xe", 18, 3); for (int i = 0; i < 5; i++) After(i * .5f, () => Sfx.Play("click", .3f, .7f)); bool cat = Cat; if (cat) RoomCats.Watch(it.Pos, 5, 2);
                Turn(g, it.key, cat ? new[] { Lang.T("Đẩy một vòng quanh phòng. Bánh trơn thiệt."), Lang.T("Đặt con mèo lên đẩy đi. Nó ngồi yên, mặt tỉnh bơ.") } : new[] { Lang.T("Đẩy một vòng quanh phòng. Bánh trơn thiệt."), Lang.T("Chở thử cái mền từ giường ra cửa. Rồi chở về.") });
            });
            Q("game-co", Lang.T("Lau cơ"), Tap(1), Lang.T("Chỗ cây thứ sáu vẫn trống. Chưa ai đem trả."), Lang.T("Xoa lơ đầu cơ cho xanh. Chưa đánh mà thấy mình đánh hay."));
            T("choi-tham", Lang.T("Lái xe trên thảm"), (g, it) => { Sfx.Play("rev", .2f, 2.2f); After(.9f, () => Sfx.Play("horn", .15f, 1.9f)); RoomCats.Watch(it.Pos, 6, 2); Turn(g, it.key, new[] { Lang.T("Lấy ngón tay chạy một vòng quanh bùng binh. Không kẹt xe."), Lang.T("Kiếm được cái nhà mái đỏ, y như phòng trọ mình nhìn từ trên xuống.") }); });

            // đồ cũ trong phòng, đồ khách tặng, kỷ vật
            Q("quat", Lang.T("Đổi số"), (g, it) => { Shake("quat", 1, 2.4f); Synth.Steam(); }, Lang.T("Bật số ba. Tờ lịch bay phần phật."), Lang.T("Nói \"a\" trước cánh quạt. Giọng nghe như robot."), Lang.T("Về số một. Vừa mát vừa êm tai."));
            Q("tranh", Lang.T("Ngắm tranh"), null, Lang.T("Núi, sông, một chiếc thuyền. Người trên thuyền chắc cũng đang nghỉ."), Lang.T("Chỉnh lại khung cho ngay. Lùi ra coi thì vẫn hơi lệch."));
            Q("poster", Lang.T("Coi xe"), null, Lang.T("Xe này một bánh bằng tiền trọ nửa năm."), Lang.T("Góc dưới ghi: hình ảnh chỉ mang tính minh họa."));
            Q("tranh-be-na", Lang.T("Coi tranh"), Tap(.8f), Lang.T("Áo choàng màu xanh, có tới ba chiếc giày. Bé Na nói chiếc kia để dành."), Lang.T("Góc tranh ghi tên mình, viết ngược chữ N."));
            Q("cup-dai-ca", Lang.T("Lau cúp"), Jump(1), Lang.T("Lau cúp cho gà. Chưa thấy ai lau cúp cho mình."), Lang.T("Trên cúp có dấu mỏ. Ảnh mổ thử coi vàng thiệt không."));
            Q("ke-do-choi", Lang.T("Xếp lại"), Tap(1), Lang.T("Đủ tám con, con ẩn đứng giữa. Xếp lại cho ngay hàng."), Lang.T("Con heo hồng cứ ngã qua trái. Kê thêm miếng giấy là đứng."));
            Q("vong-noel", Lang.T("Sửa lại nơ"), Tap(1), Lang.T("Thắt lại cái nơ đỏ. Bên dài bên ngắn, thôi vậy cũng đẹp."), Lang.T("Rung nhẹ thì chuông kêu leng keng."));
            Q("cau-doi", Lang.T("Đọc thử"), null, Lang.T("Một vế tiền vô, một vế đường thông. Bữa nào kẹt xe thì ngó vế hai."), Lang.T("Mép giấy hơi bong. Lấy hột cơm dán lại."));
            Q("mang-nhen", Lang.T("Thổi thử"), Tap(1.5f, "pick", 1.4f), Lang.T("Thổi một cái, con nhện nhựa đu qua đu lại."), Lang.T("Dì Nga đòi quét mấy lần. Phải nói là đồ trang trí."));
            Q("binh-bong", Lang.T("Thay nước"), (g, it) => { Hop(it.key, 1, .2f); Sfx.Play("splash", .4f, 1.6f); }, Lang.T("Thay nước, cắt bớt cuống. Bông ngóc đầu lên lại."), Lang.T("Một cánh rớt xuống bàn. Để đó, nhìn cũng hay."));
            Q("hu-dua", Lang.T("Mở nắp"), Jump(1, "click", .7f), Lang.T("Hết dưa rồi mà còn mùi. Đậy lại lẹ."), Lang.T("Dưới đáy còn một trái ớt. Không biết nằm đó từ hồi nào."));
            Q("ca-go", Lang.T("Coi kỹ"), Tap(1.2f), Lang.T("Vảy cá đẽo từng cái một. Có chỗ dao trượt, chú để vậy luôn."), Lang.T("Gõ vô nghe cộc cộc. Gỗ mít mà, chắc lắm."));
            Q("van-truot", Lang.T("Đứng thử"), (g, it) => { Slide("van-truot", 9, 1.1f); Sfx.Play("click", .5f, .6f); }, Lang.T("Đứng lên được hai giây. Long nói hồi đó đứng được cả con dốc."), Lang.T("Bánh trước kêu rẹt rẹt. Chắc còn dính cát ngoài công viên."));
            Q("anh-chieu", Lang.T("Ngắm hình"), null, Lang.T("Nắng chiều trên sông, góc trái có vệt mờ. Vệt mờ đó là mình."), Lang.T("Nhìn hình này là nghe được tiếng ghe."));
            Q("giay-khen", Lang.T("Đọc chữ ký"), null, Lang.T("Đếm được hơn hai chục chữ ký. Có một dấu tay chấm mực, nhỏ xíu."), Lang.T("Dì Nga ký to nhất, chiếm nguyên một góc."));
            Q("kv-cup100", Lang.T("Lau cúp"), Jump(1), Lang.T("Cúp một trăm đơn. Đế cúp ghi sai chính tả chữ \"xuất sắc\"."), Lang.T("Đổ nước vô uống thử được không ta. Thôi."));
            Q("kv-thang", Lang.T("Coi hình"), null, Lang.T("Hình chụp hồi mới vô làm. Hồi đó nón còn mới tinh."), Lang.T("Treo ngay giường, sáng mở mắt ra là thấy mình đang cười."));
            Q("kv-cup1000", Lang.T("Lau cúp"), Jump(1), Lang.T("Một ngàn đơn. Tính ra chắc leo cũng mấy trăm cái cầu thang."), Lang.T("Soi mặt vô cúp, thấy mặt mình dài thòng."));
            Q("kv-camap", Lang.T("Coi hình"), Tap(.8f), Lang.T("Con cá mập ngó thẳng mình. Né qua bên nào nó cũng ngó."), Lang.T("Sông mình không có nó. May thiệt."));
            Q("kv-duoica", Lang.T("Rờ thử"), Jump(1), Lang.T("Đúc đồng, mát tay. Ông Sáu nói rờ đuôi thì cá cắn câu."), Lang.T("Rờ thêm cái nữa cho chắc."));
            Q("kv-toroi", Lang.T("Đọc tờ rơi"), null, Lang.T("Mèo lạc, mập, hay ngủ, ai thấy kêu nó ăn cơm. Dì Nga tả đúng ghê."), Lang.T("Số điện thoại in thiếu một số. May mà chưa dán."));
            Q("kv-chao", Lang.T("Gõ thử"), (g, it) => { Shake(it.key, 1.5f, .6f); for (int i = 0; i < 3; i++) { int n = i; After(i * .2f, () => Synth.Bell(new[] { 420f, 520f, 350f }[n])); } }, Lang.T("Ba cái chảo ba giọng. Cô Út mà nghe là la."), Lang.T("Treo lên rồi mà lấy cái này vẫn rớt cái kia."));
            Q("kv-huychuong", Lang.T("Coi huy chương"), Tap(.8f), Lang.T("Anh Tư đóng khung hơi lệch. Thôi, để vậy luôn."), Lang.T("Muốn đeo thử mà đóng khung mất rồi."));
            Q("kv-chiakhoa", Lang.T("Lắc thử"), (g, it) => { Shake(it.key, 1.5f, .6f); for (int i = 0; i < 4; i++) { int n = i; After(i * .1f, () => Synth.Bell(new[] { 1319f, 1568f, 1397f, 1760f }[n])); } }, Lang.T("Có một chiếc không biết mở cửa nào. Dì Nga cũng quên rồi."), Lang.T("Kêu leng keng. Mèo ngóc đầu dậy, tưởng mình đi."));

            Q("kv-cuccu", Lang.T("Lên dây cót"), (g, it) => { Sfx.Play("click", .5f, 1.4f); After(.35f, () => Coo(1)); }, Lang.T("Lên dây cót. Kêu thì kêu đều, mà con chim chưa thấy thò mặt ra bao giờ."), Lang.T("Quả lắc đưa qua đưa lại. Ngó một hồi là buồn ngủ."), Lang.T("Ông Sáu dặn: nó chạy sớm hai phút, để vậy cho khỏi trễ."));
            Q("kv-tranhbien", Lang.T("Ngắm biển"), null, Lang.T("Mặt trời gần chạm nước. Ngó lâu tưởng nó lặn thiệt."), Lang.T("Treo tấm này lên, phòng như có thêm một cái cửa sổ."));
            Q("kv-tranhsao", Lang.T("Ngắm tranh"), null, Lang.T("Đếm được mười một ngôi. Bên ngoài cửa sổ bữa nay chắc đếm được ba."), Lang.T("Ngó một hồi thấy mấy vòng xanh như đang xoay."), Lang.T("Không có chòm nào quen hết. Chắc ổng vẽ trời xứ khác."));
            Q("kv-binhtuoi", Lang.T("Coi thử"), Tap(1), Lang.T("Vòi nghẹt một bên, tưới là nước xéo qua trái. Cô Út dặn cứ đứng lệch qua phải."), Lang.T("Trong bình còn chút nước. Đổ luôn vô chậu cây."));
            T("kv-ongnhom", Lang.T("Ngó thử"), (g, it) => { Hop(it.key, 1, .2f); Sfx.Play("click", .5f, 1.4f); bool dem = Sky.Night(g.Hour % 24); Turn(g, it.key, dem ? new[] { Lang.T("Ngó qua cửa sổ chỉ thấy nóc nhà. Đem lên sân thượng mới đã."), Lang.T("Trong phòng ngó ra vướng khung cửa. Lên sân thượng nằm chiếu ngó sướng hơn.") } : new[] { Lang.T("Ban ngày thì ngó được bảng hiệu cuối phố. Quán đó bữa nay nghỉ."), Lang.T("Ngó ngược đầu kia, con mèo nhỏ xíu bằng hột đậu.") }); });
            d["kv-dai"] = new Toy { dyn = () => Dai.Tonight(Game.I) != null ? Lang.T("Nghe Thư Khuya") : Lang.T("Mở đài"), act = (g, it) => { Hop(it.key, 1, .2f); RoomCats.Watch(it.Pos, 12, 3); RadioScreen.Open(g); } };
            T("kv-vongco", Lang.T("Đeo vòng cho mèo"), (g, it) => { Hop(it.key, 1, .2f); CollarScreen.Open(g); });
            T("kv-husoi", Lang.T("Chơi ô ăn quan"), (g, it) => { Hop(it.key, 1, .2f); OQuanScreen.OpenCat(g); });
            d["kv-hopnhac"] = new Toy
            {
                dyn = () => Running("kv-hopnhac") ? Lang.T("Đậy lại") : Lang.T("Vặn dây cót"), act = (g, it) =>
                {
                    box++; if (Running("kv-hopnhac")) { Stop("kv-hopnhac"); Sfx.Play("click", .6f, .8f); Tell(g, it.key, Lang.T("Đậy lại. Ngựa đứng yên, một chân còn co lên.")); return; }
                    var id = BoxSongs[(Life.N("xt:kv-hopnhac", 1) - 1) % BoxSongs.Length]; float len = 1 + Songs.Auto(id, 1, () => box); Strip("kv-hopnhac", len, 8); for (int i = 0; i < 3; i++) After(i * .22f, () => Sfx.Play("click", .35f, 1.5f));
                    Emo(NOTE, () => Top(it), 2, 1); Emo(NOTE2, () => Top(it), 2, len * .5f); RoomCats.Watch(it.Pos, Mathf.Min(14, len), 3); Turn(g, it.key, new[] { Lang.T("Vặn ba vòng. Ngựa chạy, nhạc kêu leng keng."), Lang.T("Trong hộp có bốn bài, hết bài này tới bài kia."), Lang.T("Gần hết dây cót là nó chậm dần, nghe buồn ngủ ghê.") });
                }
            };

            // đồ lễ (LeTem.cs), bình bông tự cắm (LamDo.cs)
            Q("le-dua", Lang.T("Gõ thử"), (g, it) => { for (int i = 0; i < 2; i++) { int n = i; After(i * .35f, () => { Shake("le-dua", 1, .25f); Sfx.Play("drum", .4f, 1.5f + n * .5f); }); } }, Lang.T("Gõ nghe bịch bịch, chắc ruột đỏ."), Lang.T("Gõ trái lớn rồi gõ trái nhỏ, kêu hai tiếng khác nhau."));
            Q("le-day", Lang.T("Vuốt cho ngay"), Tap(1.5f, "pick", .8f), Lang.T("Sợi dây bị xệ một bên, kéo bên này lên thì bên kia lại xệ xuống."));
            Q("le-banh", Lang.T("Ngửi thử"), Jump(1), Lang.T("Chưa lột lá mà đã nghe mùi thơm rồi."), Lang.T("Bánh để mấy bữa hơi cứng, đem chiên lên ăn ngon hơn."));
            Q("le-mam", Lang.T("Sửa mâm lại"), Tap(1, "click", .8f), Lang.T("Trái xoài cứ lăn qua một bên, kê lại hoài."), Lang.T("Xoài chín thơm cả phòng, mở cửa ra là nghe mùi."));
            Q("le-trong", Lang.T("Gõ trống"), (g, it) => { for (int i = 0; i < 2; i++) After(i * .4f, () => { Shake("le-trong", 1.5f, .3f); Sfx.Play("drum", .9f, .75f); }); After(.4f, RoomCats.Startle); }, Lang.T("Gõ có hai cái mà phòng kế bên ho lên một tiếng."), Lang.T("Để tay lên mặt trống, nghe rung tới cùi chỏ."));
            Hug("le-lan", Lang.T("Ôm không hết vòng tay, cái đầu nó nặng hơn cái mình nữa."), Lang.T("Bụi bám đầy râu, phải lấy ra giũ mới được."));
            Q("le-to", Lang.T("Dò lại"), null, Lang.T("Dò lại lần nữa. Đủ năm số thiệt."));
            Q("le-ro", Lang.T("Nhồi banh"), (g, it) => { for (int i = 0; i < 5; i++) After(i * .32f, () => { Hop("le-ro", 3, .26f); Sfx.Play("drum", .3f, 1.9f); }); RoomCats.Watch(it.Pos, 4, 2); }, Lang.T("Nhồi được mấy cái thì nhớ dưới lầu có người đang ngủ."), Lang.T("Bốn trái mà có một trái xì hơi, nhồi không lên."));
            Q("le-lam-tet", Lang.T("Thay nước"), (g, it) => { Hop(it.key, 1, .2f); Sfx.Play("splash", .4f, 1.6f); }, Lang.T("Thay nước mới rồi cắt xéo gốc cành một chút cho bông dễ hút nước."), Lang.T("Mấy cánh bông rụng xuống sàn, lượm bỏ vô chậu cây."));
            var choi = new List<(string, string, char, string)>(Le.Choi()); choi.AddRange(LeKhu.ChoiKy()); // món để dành sau chuyện lễ (LeChuyen.cs)
            foreach (var (id, nut, kieu, cau) in choi) // bộ đồ bảy lễ một tuần (LeBo.cs)
            {
                if (kieu == 'h') Hug(id, cau);
                else if (kieu == 'g') Sit(id, nut, 0, id == "le-ghecuuho" ? 13 : id == "le-ghebo" ? 5 : 4, id == "le-tuingu" || id == "le-ghenam" ? -1 : TopView.DOWN, cau);
                else if (kieu == 'n') Q(id, nut, (g, it) => { Hop(it.key, 1, .2f); Sfx.Play("splash", .4f, 1.6f); }, cau);
                else if (kieu == 'b') Q(id, nut, (g, it) => { for (int i = 0; i < 5; i++) { int n = i; After(i * .22f, () => { Hop(it.key, 1, .2f); Sfx.Play("drum", .5f, 1.1f + n % 3 * .35f); }); } }, cau);
                else if (kieu == 'a') Q(id, nut, (g, it) => { bool hac = it.key == "le-danhac"; for (int i = 0; i < 8; i++) { int n = i; After(i * (hac ? .09f : .3f), () => Synth.Note(hac ? Synth.HARP : Synth.PIANO, (hac ? HacNot : PianoNot)[n], .5f)); } }, cau);
                else Q(id, nut, kieu == 'j' ? Jump(2) : Tap(1.5f), cau);
            }

            foreach (var s in LeKhu.Tat) Q(LeKhu.Hinh(s.le), Lang.T("Coi hình"), Tap(.6f), s.coi, s.coi2); // tấm hình đủ sổ chơi lễ (LeKhu.cs)

            // lều: chui vô nằm một chút
            T("kv-leu", Lang.T("Chui vô nằm"), (g, it) =>
            {
                var p = it.Pos; Shake("kv-leu", 1.2f, .8f); Sfx.Play("pick", .5f, .7f); Emo(ZZZ, () => new Vector2(p.x, p.y - 100), 6, 1);
                bool rain = g.weather.Raining;
                g.home.Begin(new HomeScene.Doing { at = new Vector2(p.x, p.y + 6), layer = p.y + 1, dir = TopView.DOWN, len = 8, hide = true, stop = Lang.T("Chui ra"), end = () => { Shake("kv-leu", 1.2f, .5f); Turn(g, "kv-leu", rain ? new[] { Lang.T("Nằm trong lều nghe mưa ngoài cửa sổ. Kéo khóa lại là ấm liền.") } : new[] { Lang.T("Nằm nghe quạt kêu vù vù, tưởng tượng là gió trên hồ."), Lang.T("Chui ra thì tóc dựng đứng. Lều này ngủ ngon thiệt.") }); } });
            });
            return d;
        }

        // đồng hồ cúc cu: đầu mỗi giờ phố kêu đúng số giờ, khuya thì im
        static int cooH = -1, box; static readonly string[] BoxSongs = { "sao", "demthanh", "cola", "tayao" };
        static void Clock(Game g)
        {
            int h = (int)(g.Hour % 24); if (h == cooH) return; bool first = cooH < 0; cooH = h;
            if (!first && h >= 6 && h <= 21 && Room.Items().Exists(z => z.key == "kv-cuccu")) Coo(h % 12 == 0 ? 12 : h % 12);
        }
        static void Coo(int n) { Strip("kv-cuccu", n * .95f + .6f, 10); for (int i = 0; i < n; i++) After(i * .95f, Synth.Cuckoo); }
        public static int TestCoo { get { int n = 0; foreach (var l in later) if (l.a == (Action)Synth.Cuckoo) n++; return n; } }

        static Vector2 Top(Room.Item it) => new Vector2(it.Pos.x, it.Pos.y - it.im.h * 3 - 2);

        // ngăn kéo bàn cô giáo: kẹt, kéo tới lần thứ ba mới ra, mỗi lần mở được đọc một tờ
        static void Drawer(Game g, Room.Item it)
        {
            Shake(it.key, 2, .35f); Sfx.Play("drum", .4f, 1.6f);
            if (++pulls < 3) { Tell(g, it.key, pulls == 1 ? Lang.T("Hộc bàn kẹt cứng. Nhấc lên một chút rồi kéo lại coi.") : Lang.T("Nhúc nhích rồi, ráng cái nữa.")); return; }
            pulls = 0; Sfx.Play("pick");
            var l = new[]
            {
                Lang.T("Bản kiểm điểm: Hôm nay em ăn xôi trong giờ Toán. Lần sau em sẽ ăn xong trước giờ Toán. Ký tên: Tuấn 5B."),
                Lang.T("Đơn xin nghỉ học: Con tôi bị sốt, xin cô cho cháu nghỉ một ngày. Ký tên: Ba của em."),
                Lang.T("Tờ giấy xếp làm tư: Cô ơi con lỡ làm bể bình bông. Con dán lại rồi, cô đừng đụng vô nha cô."),
                Lang.T("Bài tập làm văn: Nhà em có một con mèo. Nó không làm gì hết. Em thương nó."),
                Lang.T("Thiệp tự cắt: Chúc cô Hạnh khỏe hoài, đừng bệnh. Cô khác dạy thế tụi em không quen. Lớp 3C."),
                Lang.T("Tờ dưới cùng là chữ cô Hạnh: Đọc lại thấy tụi nhỏ dễ thương quá, thôi khỏi mời phụ huynh."),
            };
            Tell(g, it.key, l[(Life.Add("kd") - 1) % l.Length], 14);
        }
    }
}
