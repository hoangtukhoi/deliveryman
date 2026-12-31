// Lõi đồ hoạ pixel: ảnh trong RAM (Img), bảng màu (Pal), font pixel (PFont), tấm vẽ giao diện 640x360 (Canvas32).
// Quy ước toạ độ: x sang phải, y xuống dưới (giống ảnh PNG và prototype HTML). Unity lật lại khi hiển thị.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Img
    {
        public int w, h;
        public Color32[] px; // hàng trên cùng trước

        public Img(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }

        public static Img FromTex(Texture2D t)
        {
            var src = Readable(t).GetPixels32();
            var im = new Img(t.width, t.height);
            for (int y = 0; y < t.height; y++)
                System.Array.Copy(src, (t.height - 1 - y) * t.width, im.px, y * t.width, t.width);
            return im;
        }

        // Ảnh chưa bật "đọc được" thì chép qua RenderTexture (phòng khi importer chưa chạy).
        static Texture2D Readable(Texture2D t)
        {
            if (t.isReadable) return t;
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        public Color32 Get(int x, int y) => px[y * w + x];

        public Img Sub(int x, int y, int sw, int sh)
        {
            var o = new Img(sw, sh);
            for (int j = 0; j < sh; j++)
                for (int i = 0; i < sw; i++)
                    o.px[j * sw + i] = px[(y + j) * w + x + i];
            return o;
        }

        // h = lật ngang, v = lật dọc, t = đổi trục x/y (giống TileMap)
        public Img Xf(string ops)
        {
            var cur = this;
            foreach (var op in ops)
            {
                Img o = op == 't' ? new Img(cur.h, cur.w) : new Img(cur.w, cur.h);
                for (int y = 0; y < cur.h; y++)
                    for (int x = 0; x < cur.w; x++)
                    {
                        var c = cur.px[y * cur.w + x];
                        if (op == 'h') o.px[y * o.w + (cur.w - 1 - x)] = c;
                        else if (op == 'v') o.px[(cur.h - 1 - y) * o.w + x] = c;
                        else o.px[x * o.w + y] = c;
                    }
                cur = o;
            }
            return cur;
        }

        public Texture2D ToTex()
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var arr = new Color32[w * h];
            for (int y = 0; y < h; y++)
                System.Array.Copy(px, y * w, arr, (h - 1 - y) * w, w);
            t.SetPixels32(arr);
            t.Apply(false, false);
            return t;
        }
    }

    public static class Pal
    {
        static Color32 H(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        public static readonly Color32 Outline = H(0x1f1a24), AsphaltDeep = H(0x2e2c35), Asphalt = H(0x45434d),
            AsphaltLight = H(0x5e5c66), Concrete = H(0x7d7b84), ConcreteLight = H(0xa3a1a8), Line = H(0xe9e6df),
            White = H(0xf7f4ee), Red = H(0xc23b3b), RedLight = H(0xec6a50), Orange = H(0xdf7a2c), OrangeLight = H(0xf6ab48),
            WallY = H(0xe8c25a), WallYLight = H(0xf6df92), Leaf = H(0x4c9649), LeafLight = H(0x8dc65c), Teal = H(0x1b9a8a),
            TealDark = H(0x0f5a58), TealLight = H(0x62d0b7), Glass = H(0xa3d6e6), Night = H(0x0f1437), MetalLight = H(0xc3ccd3),
            WallYDark = H(0xb88a35), BlueDark = H(0x2d5c8c), SkinDark = H(0x6b4130), LeafDark = H(0x2c6340), OrangeDark = H(0x9c4a16);

        public static Color32 A(Color32 c, byte a) { c.a = a; return c; }
        public static Color ToColor(Color32 c) => c;
    }

    // Chữ mịn (Be Vietnam Pro) nướng sẵn ở vài mức phóng: thế giới vẫn pixel 640x360, riêng chữ vẽ ở độ nét màn hình.
    public class PFont
    {
        public class Gl { public float adv; public int ox, oy, w, h, at; }
        class Set { public byte[] raw; public Dictionary<int, Gl> g = new Dictionary<int, Gl>(); }
        readonly Dictionary<int, Set> sets = new Dictionary<int, Set>();
        Set cur;
        public byte[] Raw => cur.raw;

        public PFont(string name)
        {
            foreach (int s in Canvas32.Scales)
            {
                var d = Resources.Load<TextAsset>("Art/fonts/" + name + "x" + s).bytes;
                var set = new Set { raw = d };
                int p = 0;
                int I() { int v = (short)(d[p] | d[p + 1] << 8); p += 2; return v; }
                int n = I();
                for (int i = 0; i < n; i++)
                {
                    int code = I() & 0xffff;
                    var gl = new Gl { adv = I() / 64f, ox = I(), oy = I(), w = I(), h = I(), at = p };
                    p += gl.w * gl.h * 2;
                    set.g[code] = gl;
                }
                sets[s] = set;
            }
            Use(Canvas32.Scales[0]);
        }

        public void Use(int scale) => cur = sets[scale];
        public bool Has(char c) => cur.g.ContainsKey(c);
        public Gl Glyph(char c) => cur.g.TryGetValue(c, out var v) ? v : cur.g['?'];

        float W(string s, int a, int b)
        {
            float w = 0;
            for (int i = a; i < b; i++) w += Glyph(s[i]).adv;
            return w;
        }
        public int Width(string s) => Mathf.CeilToInt(W(s, 0, s.Length) - .01f);

        // Ngắt dòng theo bề rộng tối đa.
        public List<string> Wrap(string s, int maxW)
        {
            var res = new List<string>();
            foreach (var para in s.Split('\n'))
            {
                var cur = "";
                foreach (var word in para.Split(' '))
                {
                    var t = cur.Length == 0 ? word : cur + " " + word;
                    if (Width(t) <= maxW || cur.Length == 0) cur = t;
                    else { res.Add(cur); cur = word; }
                }
                res.Add(cur);
            }
            return res;
        }
    }

    // Font pixel cũ (Fusion Pixel), giữ cho logo ở menu chính.
    public class PixelFont
    {
        public int lh, cw, top; // top: số px chừa phía trên ô cho dấu cao
        public Img atlas;
        readonly Dictionary<int, Vector3Int> g = new Dictionary<int, Vector3Int>(); // x, y, bề rộng tiến

        public PixelFont(Texture2D tex, string meta)
        {
            atlas = Img.FromTex(tex);
            var lines = meta.Replace("\r", "").Split('\n');
            var head = lines[0].Split(' ');
            lh = int.Parse(head[0]); cw = int.Parse(head[1]); top = head.Length > 2 ? int.Parse(head[2]) : 0;
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                var p = lines[i].Split(' ');
                g[int.Parse(p[0])] = new Vector3Int(int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
            }
        }

        public bool Has(char c) => g.ContainsKey(c);
        public Vector3Int Glyph(char c) => g.TryGetValue(c, out var v) ? v : g['?'];

        public int Width(string s)
        {
            int w = 0;
            foreach (var c in s) w += Glyph(c).z;
            return w;
        }

        // Ngắt dòng theo bề rộng tối đa.
        public List<string> Wrap(string s, int maxW)
        {
            var res = new List<string>();
            foreach (var para in s.Split('\n'))
            {
                var cur = "";
                foreach (var word in para.Split(' '))
                {
                    var t = cur.Length == 0 ? word : cur + " " + word;
                    if (Width(t) <= maxW || cur.Length == 0) cur = t;
                    else { res.Add(cur); cur = word; }
                }
                res.Add(cur);
            }
            return res;
        }
    }

    // Tấm vẽ giao diện bằng CPU: HUD, điện thoại, bảng sự kiện, chữ nổi. Vẽ xong gọi Apply() để đưa lên GPU.
    public class Canvas32
    {
        public readonly int w, h;
        public readonly Color32[] buf;
        readonly Color32[] flip;
        public readonly Texture2D tex;

        public Canvas32(int w, int h)
        {
            this.w = w; this.h = h;
            buf = new Color32[w * h];
            flip = new Color32[w * h];
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            has = new bool[w * h];
            SetScale(Scales[0]);
        }

        // ---------- lớp chữ nét cao ----------
        // Chữ không vẽ vào buf mà vào hi (to gấp scale lần), phủ lên trên cùng. Vật vẽ SAU chữ vẫn phải che được chữ:
        // has[] đánh dấu ô 1x1 nào đang có chữ, Put vào ô đó thì Cover xoá / nhuộm phần chữ bên dưới.
#if (UNITY_WEBGL || UNITY_ANDROID) && !UNITY_EDITOR
        public static readonly int[] Scales = { 2 }; // bản web, điện thoại chỉ dùng một cỡ chữ cho nhẹ máy
#else
        public static readonly int[] Scales = { 2, 3, 4 };
#endif
        public static int force; // khác 0: ép mức này (bot chụp hình)
        public int scale;
        public Color32[] hi;        // đã lật sẵn (hàng 0 = đáy) để đưa thẳng lên GPU
        public Texture2D hiTex;
        readonly bool[] has;
        int row0 = int.MaxValue, row1 = -1; // khoảng hàng (1x) có chữ, để xoá cho nhanh

        // chọn mức nướng sẵn hợp với số lần phóng của màn hình
        public static int Pick(float s) { if (Scales.Length == 1) return Scales[0]; int k = Mathf.Max(1, Mathf.FloorToInt(s)); return k % 4 == 0 ? 4 : k % 3 == 0 ? 3 : k <= 2 ? 2 : 4; }

        public bool SetScale(int s)
        {
            if (s == scale) return false;
            scale = s;
            hi = new Color32[w * s * h * s];
            if (hiTex != null) Object.Destroy(hiTex);
            hiTex = new Texture2D(w * s, h * s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            System.Array.Clear(has, 0, has.Length);
            row0 = int.MaxValue; row1 = -1;
            sent = ulong.MaxValue;
            return true;
        }

        // dấu vân tay của lớp chữ khung này: giống khung trước thì khỏi đưa lên GPU lại (1920x1080 tốn vài ms)
        ulong sig, sent;
        void Mix(int v) => sig = (sig ^ (uint)v) * 1099511628211UL + 7;

        void Cover(int x, int y, Color32 c)
        {
            Mix(y * w + x); Mix(c.r | c.g << 8 | c.b << 16 | c.a << 24);
            int W = w * scale, o = (h * scale - 1 - y * scale) * W + x * scale;
            for (int j = 0; j < scale; j++, o -= W)
                for (int i = 0; i < scale; i++)
                {
                    if (c.a == 255) { hi[o + i] = default; continue; }
                    var d = hi[o + i];
                    if (d.a == 0) continue;
                    int a = c.a, ia = 255 - a;
                    hi[o + i] = new Color32((byte)((c.r * a + d.r * ia) / 255), (byte)((c.g * a + d.g * ia) / 255), (byte)((c.b * a + d.b * ia) / 255), d.a);
                }
            if (c.a == 255) has[y * w + x] = false;
        }

        // một chữ cái; cover = 0 nét, 1 viền
        void Glyph(PFont f, PFont.Gl g, float x, int y, Color32 col, int layer)
        {
            int s = scale, W = w * s, H = h * s;
            int x0 = Mathf.RoundToInt(x * s) + g.ox, y0 = y * s + g.oy, at = g.at + layer * g.w * g.h;
            int i0 = Mathf.Max(0, -x0), i1 = Mathf.Min(g.w, W - x0), j0 = Mathf.Max(0, -y0), j1 = Mathf.Min(g.h, H - y0);
            if (i0 >= i1 || j0 >= j1) return;
            for (int cy = (y0 + j0) / s; cy <= (y0 + j1 - 1) / s; cy++)
                for (int cx = (x0 + i0) / s; cx <= (x0 + i1 - 1) / s; cx++) has[cy * w + cx] = true;
            var raw = f.Raw;
            var hi = this.hi;
            for (int j = j0; j < j1; j++)
            {
                int o = (H - 1 - y0 - j) * W + x0, r = at + j * g.w;
                for (int i = i0; i < i1; i++)
                {
                    int a = raw[r + i];
                    if (a == 0) continue;
                    if (col.a != 255) a = a * col.a / 255;
                    int px = i;
                    var d = hi[o + px];
                    if (a == 255 || d.a == 0) { hi[o + px] = new Color32(col.r, col.g, col.b, (byte)a); continue; }
                    int da = d.a * (255 - a) / 255, t = a + da;
                    hi[o + px] = new Color32((byte)((col.r * a + d.r * da) / t), (byte)((col.g * a + d.g * da) / t), (byte)((col.b * a + d.b * da) / t), (byte)t);
                }
            }
            row0 = Mathf.Min(row0, Mathf.Max(0, y0 / s - 1)); row1 = Mathf.Max(row1, Mathf.Min(h - 1, (y0 + g.h) / s + 1));
        }

        int Line(PFont f, string s, int x, int y, Color32 col, int align, int layer)
        {
            int tw = f.Width(s);
            if (align == 1) x -= tw / 2; else if (align == 2) x -= tw;
            Mix(s.GetHashCode()); Mix(x * 4096 + y * 2 + layer); Mix(col.r | col.g << 8 | col.b << 16 | col.a << 24); Mix(f.GetHashCode());
            float fx = x;
            foreach (var ch in s)
            {
                var g = f.Glyph(ch);
                if (g.w > 0) Glyph(f, g, fx, y, col, layer);
                fx += g.adv;
            }
            return tw;
        }

        public void Clear()
        {
            System.Array.Clear(buf, 0, buf.Length);
            if (row1 >= row0)
            {
                int W = w * scale, n = row1 - row0 + 1;
                System.Array.Clear(has, row0 * w, n * w);
                System.Array.Clear(hi, (h - 1 - row1) * scale * W, n * scale * W);
            }
            row0 = int.MaxValue; row1 = -1;
            sig = 0;
        }

        public void Apply()
        {
            for (int y = 0; y < h; y++) System.Array.Copy(buf, y * w, flip, (h - 1 - y) * w, w);
            tex.SetPixels32(flip);
            tex.Apply(false, false);
            if (sig == sent) return;
            sent = sig;
            hiTex.SetPixelData(hi, 0);
            hiTex.Apply(false, false);
        }

        public void Put(int x, int y, Color32 c)
        {
            if ((uint)x >= (uint)w || (uint)y >= (uint)h || c.a == 0) return;
            int i = y * w + x;
            if (has[i]) Cover(x, y, c);
            if (c.a == 255) { buf[i] = c; return; }
            var d = buf[i];
            int a = c.a, ia = 255 - a;
            byte outA = (byte)Mathf.Min(255, a + d.a * ia / 255);
            buf[i] = new Color32((byte)((c.r * a + d.r * ia) / 255), (byte)((c.g * a + d.g * ia) / 255), (byte)((c.b * a + d.b * ia) / 255), outA);
        }

        public void Fill(int x, int y, int fw, int fh, Color32 c)
        {
            for (int j = 0; j < fh; j++)
                for (int i = 0; i < fw; i++) Put(x + i, y + j, c);
        }

        public void Blit(Img src, int sx, int sy, int sw, int sh, int dx, int dy)
        {
            for (int j = 0; j < sh; j++)
                for (int i = 0; i < sw; i++)
                {
                    var c = src.px[(sy + j) * src.w + sx + i];
                    if (c.a != 0) Put(dx + i, dy + j, c);
                }
        }

        public void Blit(Img src, int dx, int dy) => Blit(src, 0, 0, src.w, src.h, dx, dy);

        /// <summary>nền phóng 2 lần phủ kín màn: (ox, oy) là điểm của nền nằm ở góc trên trái, tính theo điểm màn hình; chỗ ngoài hình tô màu trong. Ghi thẳng một lượt và xoá luôn chữ cũ nên nhẹ hơn Fill rồi Blit</summary>
        public void Nen2(Img im, int ox, int oy, Color32 trong)
        {
            for (int y = 0, i = 0; y < h; y++)
            {
                int sy = y + oy, r = (sy >> 1) * im.w; bool ok = sy >= 0 && sy >> 1 < im.h;
                for (int x = 0; x < w; x++, i++)
                {
                    int sx = x + ox; var k = ok && sx >= 0 && sx >> 1 < im.w ? im.px[r + (sx >> 1)] : trong; if (k.a != 255) k = trong;
                    if (has[i]) Cover(x, y, k);
                    buf[i] = k;
                }
            }
        }

        /// <summary>nền đặc phóng 3 lần phủ kín màn, bỏ ox điểm màn hình ở mép trái</summary>
        public void Nen3(Img im, int ox)
        {
            for (int y = 0, i = 0; y < h; y++) { int r = Mathf.Min(y / 3, im.h - 1) * im.w; for (int x = 0; x < w; x++, i++) { var k = im.px[r + Mathf.Min((x + ox) / 3, im.w - 1)]; if (has[i]) Cover(x, y, k); buf[i] = k; } }
        }

        // Vẽ một vùng ảnh, kéo giãn kiểu "lấy pixel gần nhất" (dùng cho 9-slice).
        void Stretch(Img src, int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0) return;
            for (int j = 0; j < dh; j++)
                for (int i = 0; i < dw; i++)
                {
                    var c = src.px[(sy + j * sh / dh) * src.w + sx + i * sw / dw];
                    if (c.a != 0) Put(dx + i, dy + j, c);
                }
        }

        // 9-slice: rect = vùng mảnh trong ảnh (x, y, w, h); m = lề giữ nguyên (trái, trên, phải, dưới).
        public void Nine(Img src, RectInt r, int l, int t, int rr, int b, int x, int y, int dw, int dh)
        {
            int[] sxs = { r.x, r.x + l, r.x + r.width - rr, r.x + r.width };
            int[] sys = { r.y, r.y + t, r.y + r.height - b, r.y + r.height };
            int[] dxs = { x, x + l, x + dw - rr, x + dw };
            int[] dys = { y, y + t, y + dh - b, y + dh };
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    Stretch(src, sxs[i], sys[j], sxs[i + 1] - sxs[i], sys[j + 1] - sys[j],
                        dxs[i], dys[j], dxs[i + 1] - dxs[i], dys[j + 1] - dys[j]);
        }

        // align: 0 trái, 1 giữa, 2 phải. Trả về bề rộng chữ.
        public int Text(PFont f, string s, int x, int y, Color32 col, int align = 0) => Line(f, s, x, y, col, align, 0);

        // Chữ pixel phóng to s lần (logo menu).
        public int TextBig(PixelFont f, string s, int x, int y, Color32 col, int sc, int align = 1)
        {
            int tw = f.Width(s) * sc;
            y -= f.top * sc;
            if (align == 1) x -= tw / 2; else if (align == 2) x -= tw;
            foreach (var ch in s)
            {
                var gl = f.Glyph(ch);
                for (int j = 0; j < f.lh; j++)
                    for (int i = 0; i < f.cw; i++)
                        if (f.atlas.px[(gl.y + j) * f.atlas.w + gl.x + i].a > 0) Fill(x + i * sc, y + j * sc, sc, sc, col);
                x += gl.z * sc;
            }
            return tw;
        }

        // Chữ có viền 1 px (dùng trên bản đồ cho dễ đọc).
        public void TextOutlined(PFont f, string s, int x, int y, Color32 col, int align = 1)
        {
            Line(f, s, x, y, Pal.A(Pal.Outline, col.a), align, 1);
            Line(f, s, x, y, col, align, 0);
        }

        readonly Color32[] night = new Color32[256];

        // Phủ tối ban đêm, chừa vùng sáng đèn pha quanh (lx, ly). Gọi ngay sau Clear(): ghi thẳng, không trộn với gì bên dưới.
        public void ShiftUp(int n, Color32 fill)
        {
            System.Array.Copy(buf, n * w, buf, 0, (h - n) * w);
            for (int i = (h - n) * w; i < h * w; i++) buf[i] = fill;
        }

        // quầng sáng vàng ấm khoét vào lớp phủ đêm, gọi ngay sau NightOverlay
        public void NightLight(float dark, float lx, float ly, float radius)
        {
            // map mới có mấy chục ngọn đèn một khung hình: khuôn tròn tính sẵn theo bán kính, màu tính sẵn theo độ tối, vẽ chỉ còn tra bảng
            int R = Mathf.Max(1, Mathf.RoundToInt(radius)), D = R * 2 + 1, cx = Mathf.RoundToInt(lx), cy = Mathf.RoundToInt(ly);
            if (!stamp.TryGetValue(R, out var st))
            {
                st = new byte[D * D]; float k = 1f / (radius * radius);
                for (int j = 0, i = 0; j < D; j++) for (int u = 0; u < D; u++, i++) { float q = ((u - R) * (u - R) + (j - R) * (j - R)) * k; st[i] = q >= 1 ? (byte)255 : (byte)(q * 126); }
                stamp[R] = st;
            }
            if (litDark != dark)
            {
                litDark = dark; var n = Pal.Night;
                for (int i = 0; i < 256; i++)
                {
                    float q = (i & 127) / 126f + (i > 127 ? .1f : 0); if (q >= 1) { lit[i] = new Color32(0, 0, 0, 255); continue; }
                    float a = dark * (.25f + .75f * q), g = dark * .28f * (1 - q); // ám vàng
                    lit[i] = new Color32((byte)(n.r * a + 255 * g * .9f), (byte)(n.g * a + 178 * g * .9f), (byte)(n.b * a + 80 * g * .6f), (byte)((a + g * .4f) * 255)); cut[i] = (byte)(a * 255);
                }
            }
            int x0 = Mathf.Max(0, cx - R), x1 = Mathf.Min(w - 1, cx + R), y0 = Mathf.Max(0, cy - R), y1 = Mathf.Min(h - 1, cy + R);
            for (int y = y0; y <= y1; y++)
            {
                int i = (y - cy + R) * D + x0 - cx + R, o = y * w + x0, dy = y >> 1;
                for (int x = x0; x <= x1; x++, i++, o++)
                {
                    int t = st[i]; if (t == 255) continue;
                    if ((((x >> 1) + dy) & 1) == 0) t += 128;
                    var c = lit[t]; if (c.a == 255 || cut[t] >= buf[o].a) continue; // chỗ đã sáng hơn (đèn pha, đèn bên cạnh) thì giữ
                    buf[o] = c;
                }
            }
        }
        static readonly Dictionary<int, byte[]> stamp = new Dictionary<int, byte[]>(); static readonly Color32[] lit = new Color32[256]; static readonly byte[] cut = new byte[256]; static float litDark = -1;

        // như NightOverlay nhưng trộn lên hình đã vẽ (cảnh trong nhà vẽ hết bằng canvas), quầng sáng quanh (lx, ly)
        public void Darken(float dark, float lx, float ly, float radius)
        {
            var n = Pal.Night;
            float k = 1 / (radius * radius);
            for (int y = 0, o = 0; y < h; y++)
            {
                float dy = (y - ly) * (y - ly);
                for (int x = 0; x < w; x++, o++)
                {
                    float q = ((x - lx) * (x - lx) + dy) * k;
                    float a = q >= 1 ? dark : dark * q;
                    if ((((x >> 1) + (y >> 1)) & 1) == 0 && q < 1) a = Mathf.Min(dark, a + .04f);
                    var c = buf[o];
                    buf[o] = new Color32((byte)(c.r + (n.r - c.r) * a), (byte)(c.g + (n.g - c.g) * a), (byte)(c.b + (n.b - c.b) * a), c.a);
                }
            }
        }

        public void NightOverlay(float dark, float lx, float ly, float radius)
        {
            if (dark <= 0.01f) return;
            var n = Pal.Night;
            for (int a = 0; a < 256; a++) night[a] = new Color32((byte)(n.r * a / 255), (byte)(n.g * a / 255), (byte)(n.b * a / 255), (byte)a);
            float k = radius > 0 ? 1 / (radius * radius) : 1e9f, lift = Mathf.Min(dark, .04f);
            for (int y = 0, o = 0; y < h; y++)
            {
                float dy = (y - ly) * (y - ly);
                for (int x = 0; x < w; x++, o++)
                {
                    float q = ((x - lx) * (x - lx) + dy) * k;
                    float a = q >= 1 ? dark : dark * q;
                    // ô vuông 2x2 lệch nhau để quầng sáng có viền pixel thay vì mượt
                    if ((((x >> 1) + (y >> 1)) & 1) == 0) { a += lift; if (a > dark) a = dark; }
                    buf[o] = night[(byte)(a * 255)];
                }
            }
        }
    }
}
