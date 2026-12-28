// Nạp ảnh từ Assets/Resources/Art (chép từ art/final bằng art/src/export_unity.py).
// 1 pixel ảnh = 1 đơn vị thế giới (PPU = 1). Mọi toạ độ cắt ảnh tính từ góc TRÊN-trái như file PNG.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Art
    {
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Img> imgCache = new Dictionary<string, Img>();
        static readonly Dictionary<string, Sprite> sprCache = new Dictionary<string, Sprite>();
        public static PFont F10, F12, F24, F13; // chữ mịn: thường, đậm, tiêu đề to
        public static PixelFont Logo;

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        // Unity 6 mặc định không nạp lại code khi bấm Play: phải tự xoá bộ nhớ đệm,
        // vì sprite/vật liệu tạo ở lần Play trước đã bị huỷ khi dừng.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            texCache.Clear();
            imgCache.Clear();
            sprCache.Clear();
            mat = null;
            matTried = false;
            F10 = F12 = F24 = F13 = null;
            Logo = null;
        }

        public static void Init()
        {
            F10 = new PFont("ui10");
            F12 = new PFont("ui12");
            F24 = new PFont("ui24");
            F13 = new PFont("ui13");
            Logo = new PixelFont(Tex("fonts/font12"), Resources.Load<TextAsset>("Art/fonts/font12").text);
        }

        public static void TextScale(int s)
        {
            F10.Use(s); F12.Use(s); F24.Use(s); F13.Use(s);
        }

        // quần áo (shop quần áo): 3 món áo khoác / mũ bảo hiểm / thùng hàng, mỗi món một bộ 3 màu thay cho xanh ngọc.
        // Ảnh gốc đánh dấu món bằng kênh xanh dương: áo = màu gốc, mũ = +1, thùng = +2 (art/src/mark_outfit_slots.py).
        public static readonly Color32[][] outfit = new Color32[3][]; // null = giữ màu gốc
        public static string outfitId = "";                           // "" = đồng phục gốc cả 3 món
        static readonly Color32[] TealSet = { new Color32(0x0f, 0x5a, 0x58, 255), new Color32(0x1b, 0x9a, 0x8a, 255), new Color32(0x62, 0xd0, 0xb7, 255) };
        static bool Skinned(string p) => outfitId != "" && p.StartsWith("anim/shipper");
        static string Key(string p) => (Skinned(p) ? p + "#" + outfitId : p) + (Painted(p) ? "#p" + paintId : "");

        // sơn xe (bản 1.4, Race.cs): thay 3 tông màu thân xe của từng đời xe (art/src/make_moto_limezu.py, BODY) bằng bộ sơn mới
        public static Color32[] paint;          // sáng, vừa, tối; null = sơn zin
        public static string paintId = "";
        static bool Painted(string p) => paintId != "" && paint != null && p.StartsWith("anim/shipper-bike");
        static Color32 H(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8 & 255), (byte)(v & 255), 255);
        static readonly Color32[][] BodyRamp = // cub đỏ, wave xanh, exciter đen, xe điện trắng (bỏ trắng tinh vì trùng tròng mắt)
        {
            new[] { H(0xff7a64), H(0xd8463a), H(0x98282a) }, new[] { H(0x7ab4ff), H(0x3f78d8), H(0x2a4c98) },
            new[] { H(0x6a6a7c), H(0x44445a), H(0x2c2c3c) }, new[] { H(0xdfe2ea), H(0xa8acbc), H(0x8a8ea0) },
        };
        static int BodyOf(string p) => p.Contains("-wave") ? 1 : p.Contains("-exciter") ? 2 : p.Contains("-dien") ? 3 : 0;
        public static Color32[] Repaint(Color32[] px, string path, Color32[] pr)
        {
            if (pr == null) return px;
            var src = BodyRamp[BodyOf(path)];
            bool white = BodyOf(path) == 3; // xe điện: tông sáng thành vừa, tông vừa thành tối (thân trắng không có tông tối)
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a == 0) continue;
                for (int k = 0; k < 2 + (white ? 0 : 1); k++)
                    if (c.r == src[k].r && c.g == src[k].g && c.b == src[k].b) { px[i] = pr[white ? k + 1 : k]; px[i].a = c.a; break; }
            }
            return px;
        }

        // thay màu 3 món theo bộ đồ o (o[món] null = giữ nguyên)
        static Color32[] Recolor(Color32[] src, Color32[][] o)
        {
            var px = (Color32[])src.Clone();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a == 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int d = c.b - TealSet[k].b;
                    if (c.r != TealSet[k].r || c.g != TealSet[k].g || d < 0 || d > 2) continue;
                    if (o[d] != null) px[i] = o[d][k];
                    break;
                }
            }
            return px;
        }

        public static Texture2D Tex(string path)
        {
            string key = Key(path);
            if (texCache.TryGetValue(key, out var t)) return t;
            if (key != path) // bản đổi màu: chép ảnh gốc, thay màu từng món
            {
                var src = Tex0(path);
                t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var px = Skinned(path) ? Recolor(src.GetPixels32(), outfit) : src.GetPixels32();
                if (Painted(path)) px = Repaint(px, path, paint);
                t.SetPixels32(px); t.Apply();
                texCache[key] = t;
                return t;
            }
            return Tex0(path);
        }

        // ảnh với một bộ đồ bất kỳ (xem thử trong shop quần áo); id: mã bộ đồ để nhớ đệm
        public static Img Outfitted(string path, Color32[][] o, string id) => Outfitted(path, o, id, Painted(path) ? paint : null, paintId);
        public static Img Outfitted(string path, Color32[][] o, string id, Color32[] pr, string pid)
        {
            string key = path + "#try" + id + (pr != null ? "#p" + pid : "");
            if (imgCache.TryGetValue(key, out var im)) return im;
            im = Shipper.Img.FromTex(Tex0(path));
            im.px = Repaint(Recolor(im.px, o), path, pr);
            imgCache[key] = im;
            return im;
        }

        static Texture2D Tex0(string path)
        {
            if (texCache.TryGetValue(path, out var t)) return t;
            t = DevTex(path) ?? Resources.Load<Texture2D>("Art/" + path);
            if (t == null)
            {
                Debug.LogError(Lang.T("Thiếu ảnh: Art/") + path);
                t = new Texture2D(8, 8);
            }
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            texCache[path] = t;
            return t;
        }

        // Có ảnh này không (không báo lỗi nếu thiếu; dùng cho ảnh tuỳ chọn như hướng đi của người).
        public static bool Has(string path) => imgCache.ContainsKey(path) || texCache.ContainsKey(path) || DevFile("Art/" + path + ".png") != null || Resources.Load<Texture2D>("Art/" + path) != null;

        // Chỉ để thử nhanh trên máy tính: thêm -artdir <Assets/Resources> thì đọc ảnh + dữ liệu thẳng từ ổ đĩa, khỏi build lại Unity.
        static string devDir; static bool devTried;
        static string DevFile(string rel)
        {
#if UNITY_STANDALONE_WIN
            if (!devTried)
            {
                devTried = true;
                var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-artdir");
                if (Shot.On && i >= 0 && i + 1 < a.Length) devDir = a[i + 1];
            }
            if (devDir != null && System.IO.File.Exists(devDir + "/" + rel)) return devDir + "/" + rel;
#endif
            return null;
        }
        static Texture2D DevTex(string path)
        {
            string f = DevFile("Art/" + path + ".png"); if (f == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            return ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(f)) ? t : null;
        }
        // chữ (json) trong Resources
        public static string Text(string path)
        {
            string f = DevFile(path + ".json"); if (f != null) return System.IO.File.ReadAllText(f);
            var ta = Resources.Load<TextAsset>(path); return ta == null ? null : ta.text;
        }

        /// <summary>hình vẽ lúc đang chơi (tranh của người chơi, Ve.cs), dùng như hình có sẵn. Chỉ cho màn vẽ bằng Canvas32</summary>
        public static void Put(string path, Img im) => imgCache[path] = im;
        /// <summary>bỏ một ảnh to khỏi bộ nhớ (ảnh dựng nền chỉ dùng một lần)</summary>
        public static void Drop(string path)
        {
            imgCache.Remove(path); if (!texCache.TryGetValue(path, out var t)) return;
            texCache.Remove(path); if (DevFile("Art/" + path + ".png") != null) Object.Destroy(t); else Resources.UnloadAsset(t);
        }
        public static Img Img(string path)
        {
            string key = Key(path);
            if (imgCache.TryGetValue(key, out var im)) return im;
            im = Shipper.Img.FromTex(Tex(path));
            imgCache[key] = im;
            return im;
        }

        // Cắt một vùng (toạ độ trên-trái) thành Sprite. pivot tính theo tỉ lệ 0..1 (0,0 = dưới-trái).
        public static Sprite Spr(string path, int x, int y, int w, int h, Vector2 pivot)
        {
            string key = Key(path) + "|" + x + "," + y + "," + w + "," + h + "|" + pivot.x + "," + pivot.y;
            if (sprCache.TryGetValue(key, out var s)) return s;
            var t = Tex(path);
            s = Sprite.Create(t, new Rect(x, t.height - y - h, w, h), Snap(pivot, w, h), 1f, 0, SpriteMeshType.FullRect);
            s.name = key;
            sprCache[key] = s;
            return s;
        }

        public static Sprite Spr(string path, Vector2 pivot)
        {
            var t = Tex(path);
            return Spr(path, 0, 0, t.width, t.height, pivot);
        }

        public static Sprite Spr(string path) => Spr(path, Center);

        // Sheet nằm ngang các frame cùng cỡ.
        public static Sprite[] Strip(string path, int fw, Vector2 pivot)
        {
            var t = Tex(path);
            int n = t.width / fw;
            var arr = new Sprite[n];
            for (int i = 0; i < n; i++) arr[i] = Spr(path, i * fw, 0, fw, t.height, pivot);
            return arr;
        }

        public static Sprite[] Strip(string path, int fw) => Strip(path, fw, Center);

        public static Sprite FromImg(Img im, Vector2 pivot)
        {
            var t = im.ToTex();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Snap(pivot, t.width, t.height), 1f, 0, SpriteMeshType.FullRect);
        }

        // Pivot phải rơi đúng mép pixel, nếu không ảnh cỡ lẻ sẽ bị lệch nửa pixel và méo khi vẽ.
        static Vector2 Snap(Vector2 p, int w, int h) => new Vector2(Mathf.Floor(p.x * w + 0.01f) / w, Mathf.Floor(p.y * h + 0.01f) / h);

        // Pivot từ điểm neo (ax, ay) tính theo toạ độ trên-trái của frame, như trong sheet.json.
        public static Vector2 Anchor(int ax, int ay, int fw, int fh) => new Vector2((float)ax / fw, 1f - (float)ay / fh);

        // Đứng thở nhún kiểu LimeZu: people/<tên>-idle.png là 6 khung nằm ngang cùng cỡ ảnh <tên>.png, neo đáy-giữa.
        // Thiếu sheet thì trả về 1 khung tĩnh.
        public static Sprite[] Idle(string path)
        {
            if (!Has(path + "-idle")) return new[] { Spr(path, Bottom) };
            var t = Tex(path + "-idle");
            int fw = t.width / 6;
            return Sheet(path + "-idle", fw, t.height, fw / 2, t.height);
        }

        // khung đứng thở theo giờ; phase để mỗi người nhún lệch nhau một chút
        public const float IDLE_FPS = 6;
        public static int IdleF(int n, float phase = 0) => n <= 1 ? 0 : (int)(Time.time * IDLE_FPS + phase) % n;

        // Sheet nằm ngang, mỗi frame có điểm neo riêng.
        public static Sprite[] Sheet(string path, int fw, int fh, int ax, int ay)
        {
            var t = Tex(path);
            int n = t.width / fw;
            var arr = new Sprite[n];
            for (int i = 0; i < n; i++) arr[i] = Spr(path, i * fw, 0, fw, fh, Anchor(ax, ay, fw, fh));
            return arr;
        }

        static Material mat;
        static bool matTried;

        // Vật liệu sprite không chịu ánh sáng (chạy cả Built-in lẫn URP).
        public static Material Mat
        {
            get
            {
                if (!matTried)
                {
                    matTried = true;
                    var sh = Shader.Find("Sprites/Default");
                    if (sh != null) mat = new Material(sh);
                }
                return mat;
            }
        }

        // Toạ độ bản đồ (y xuống) -> vị trí Unity (y lên).
        public static Vector3 W(float x, float y) => new Vector3(Mathf.Round(x), -Mathf.Round(y), 0f);

        // Thứ tự vẽ theo chân vật: càng xuống dưới bản đồ càng vẽ sau.
        public static int Sort(float y) => Mathf.Clamp(Mathf.RoundToInt(y * 4f), -30000, 30000);

        public static SpriteRenderer SR(string name, Sprite s, float x, float y, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = W(x, y);
            var sr = go.AddComponent<SpriteRenderer>();
            if (Mat != null) sr.sharedMaterial = Mat;
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        // Góc lái (radian, 0 = sang phải, y xuống) -> góc quay Unity cho sprite vẽ hướng lên.
        public static Quaternion Rot(float a) => Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg - 90f);
    }
}
