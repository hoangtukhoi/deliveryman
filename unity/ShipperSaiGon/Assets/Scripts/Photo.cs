// Bản 1.8 (bàn với Gemini + ChatGPT 2026-12-20, "nên làm gì tiếp trong các map đã có"): máy ảnh trong điện thoại.
//   Đứng yên ở đâu cũng chụp được (app Album > "Chụp một tấm"). Ảnh là đúng khung hình phố lúc đó (hình thế giới + lớp đêm, mưa),
//   không dính giao diện. Lưu 320x180 vào thư mục photos, tối đa 60 tấm, cũ nhất bị xoá.
//   Chụp gần một địa danh (chỗ ghé có tên trong bán kính 90 px) ở một khung giờ chưa có (sáng/chiều/tối/đêm, mưa tính riêng)
//   thì trang "Góc Phố" mua ảnh: +15k, cộng vào Sổ góc phố. Không ép chạy: chỉ là lý do để ghé lại một chỗ vào giờ khác.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shipper
{
    public static class Photo
    {
        public const int W = 320, H = 180, MAX = 60, PAY = 15000;
        public class Shot { public string file, caption, key; public int day; public Img img; }
        static List<Shot> list;
        public static int delay; // chụp sau bao nhiêu khung (ảnh kiểm tra)
        public static bool pending, openAfter; // openAfter: chỉ cho ảnh kiểm tra (Shot.cs)
        public static float flash;
        static Game pg;

        static string Dir => Path.Combine(Application.persistentDataPath, Shipper.Shot.On ? "photos-test" : "photos"); // chụp thử thì không đụng album thật
        static string Index => Path.Combine(Dir, "index.txt");

        public static List<Shot> All { get { Load(); return list; } }

        static void Load()
        {
            if (list != null) return;
            list = new List<Shot>();
            try
            {
                if (!File.Exists(Index)) return;
                foreach (var line in File.ReadAllLines(Index))
                {
                    var p = line.Split('|');
                    if (p.Length < 4 || !File.Exists(Path.Combine(Dir, p[0]))) continue;
                    list.Add(new Shot { file = p[0], caption = p[1], key = p[2], day = int.TryParse(p[3], out int d) ? d : 0 });
                }
            }
            catch (Exception e) { Debug.LogWarning("Photo index: " + e.Message); }
        }

        static void SaveIndex()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var lines = new List<string>();
                foreach (var s in list) lines.Add(s.file + "|" + s.caption.Replace('|', '/') + "|" + s.key + "|" + s.day);
                File.WriteAllLines(Index, lines);
            }
            catch (Exception e) { Debug.LogWarning("Photo save: " + e.Message); }
        }

        public static Img Thumb(Shot s)
        {
            if (s.img != null) return s.img;
            try
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(File.ReadAllBytes(Path.Combine(Dir, s.file)));
                s.img = Img.FromTex(t);
                UnityEngine.Object.Destroy(t);
            }
            catch { s.img = new Img(W, H); }
            return s.img;
        }

        // bấm chụp: chờ khung vẽ kế tiếp (Ui.Draw gọi Grab ngay sau lớp đêm, mưa, trước giao diện)
        public static void Request(Game g)
        {
            if (Mathf.Abs(g.P.sp) > 15) { g.ui.Toast(Lang.T("Dừng xe lại rồi chụp cho nét")); return; }
            if (g.home != null && Market.On(g)) { g.home.Snap(); return; } // bản 2.1: ở trong phòng thì chụp phòng
            if (g.home != null || g.river != null) { g.ui.Toast(Lang.T("Ra phố rồi chụp nha")); return; }
            pg = g; pending = true;
            g.ui.phoneOpen = false; // cất máy cho thấy phố
        }

        public static void RequestLater(Game g, int frames) { pg = g; delay = frames; }
        public static void Tick() { if (delay > 0 && --delay == 0) pending = true; }

        public static string Bucket(float h) => h >= 5 && h < 11 ? Lang.T("buổi sáng") : h >= 11 && h < 17 ? Lang.T("buổi chiều") : h >= 17 && h < 21 ? Lang.T("buổi tối") : Lang.T("đêm khuya");
        static int BucketId(float h) => h >= 5 && h < 11 ? 0 : h >= 11 && h < 17 ? 1 : h >= 17 && h < 21 ? 2 : 3;

        // địa danh gần nhất (chỗ ghé có tên)
        static Stop Landmark(Game g)
        {
            Stop best = null; float bd = 90;
            var pp = new Vector2(g.P.x, g.P.y);
            foreach (var s in Food.stops)
            {
                if (string.IsNullOrEmpty(s.name) || s.kind == "home" || s.kind == "river" || s.kind == "gas") continue;
                float d = Vector2.Distance(pp, s.pos);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public static void Grab(Ui u, RenderTexture rt)
        {
            pending = false;
            var g = pg;
            if (g == null || rt == null) return;
            var prev = RenderTexture.active;
            var t = new Texture2D(Ui.SW, Ui.SH, TextureFormat.RGBA32, false);
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, Ui.SW, Ui.SH), 0, 0);
            RenderTexture.active = prev;
            var world = t.GetPixels32(); // hàng dưới cùng trước
            UnityEngine.Object.Destroy(t);
            // ghép lớp đêm/mưa đang có trên canvas (canvas: hàng trên cùng trước), lấy mỗi 2 điểm 1
            var img = new Img(W, H);
            var buf = u.c.buf;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int sx = x * 2, sy = y * 2;
                    var a = world[(Ui.SH - 1 - sy) * Ui.SW + sx];
                    var o = buf[sy * Ui.SW + sx];
                    float k = o.a / 255f;
                    img.px[y * W + x] = new Color32((byte)(a.r + (o.r - a.r) * k), (byte)(a.g + (o.g - a.g) * k), (byte)(a.b + (o.b - a.b) * k), 255);
                }
            flash = .35f;
            Sfx.Play("shutter");

            float h = g.Hour;
            var lm = Landmark(g);
            bool rain = g.weather.Raining;
            string place = lm != null ? lm.name : Lang.T("Góc phố");
            string caption = place + " · " + Maps.Cur.name + " · " + Bucket(h) + (rain ? Lang.T(" · mưa") : "");
            string key = lm != null ? Maps.Cur.id + ":" + (lm.id ?? lm.name) + ":" + BucketId(h) + (rain ? "m" : "") : null;

            if (!Write(g, img, caption, key)) return;
            Life.Add("photos");
            AfterShot(g);

            if (key != null && Life.N("pk:" + key) == 0)
            {
                Life.Add("pk:" + key);
                Life.Add("photo_spots");
                Life.Pay(g, PAY);
                g.ui.Notify(string.Format(Lang.T("Mua ảnh \"{0}\" {1}: +15k. Sổ góc phố: {2} khung."), place, Bucket(h) + (rain ? Lang.T(" trời mưa") : ""), Life.N("photo_spots")), Lang.T("Trang Góc Phố"));
            }
            else g.ui.Toast(Lang.T("Đã lưu ảnh vào Album") + (lm == null ? Lang.T(" (đứng gần chỗ có tên thì Góc Phố mua ảnh)") : ""));
        }

        /// <summary>chụp nguyên khung đang vẽ của một cảnh chuyện (FestScene), cất vào Album</summary>
        public static Img Keep(Game g, Canvas32 c, string caption)
        {
            var img = new Img(W, H);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { var o = c.buf[y * 2 * Ui.SW + x * 2]; o.a = 255; img.px[y * W + x] = o; }
            flash = .35f; Sfx.Play("shutter");
            if (!Write(g, img, caption, null)) return null; Life.Add("photos"); g.ui.Toast(Lang.T("Đã lưu ảnh vào Album")); return img;
        }

        static bool Write(Game g, Img img, string caption, string key)
        {
            Load();
            string file = "p" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
            try
            {
                Directory.CreateDirectory(Dir);
                var tx = new Texture2D(W, H, TextureFormat.RGBA32, false);
                var flip = new Color32[W * H];
                for (int y = 0; y < H; y++) Array.Copy(img.px, y * W, flip, (H - 1 - y) * W, W);
                tx.SetPixels32(flip); tx.Apply();
                File.WriteAllBytes(Path.Combine(Dir, file), tx.EncodeToPNG());
                UnityEngine.Object.Destroy(tx);
            }
            catch (Exception e) { Debug.LogWarning("Photo write: " + e.Message); g.ui.Toast(Lang.T("Máy hết bộ nhớ, chụp không được")); return false; }
            list.Add(new Shot { file = file, caption = caption, key = key ?? "", day = g.day, img = img });
            while (list.Count > MAX)
            {
                try { File.Delete(Path.Combine(Dir, list[0].file)); } catch { }
                list.RemoveAt(0);
            }
            SaveIndex();
            return true;
        }

        public static void AfterShot(Game g) { if (openAfter) { openAfter = false; flash = 0; Open(g); } }

        // flash trắng sau khi bấm
        public static void DrawFlash(Canvas32 c, float dt)
        {
            if (flash <= 0) return;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.White, (byte)(230 * flash / .35f)));
            flash -= dt;
        }

        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new PhotoAlbumScreen(g); }
    }

    // album ảnh tự chụp: 6 tấm một trang, mới nhất trước
    public class PhotoAlbumScreen : IMinigame
    {
        readonly Game g;
        int frames, page, sel = -1;
        static readonly Color32 Cream = new Color32(255, 238, 212, 255);
        public PhotoAlbumScreen(Game g) { this.g = g; }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new PhotoAlbumScreen(g); }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        public void Draw(Ui u, float dt)
        {
            frames++;
            var c = u.c;
            var all = Photo.All;
            int pages = Mathf.Max(1, (all.Count + 5) / 6);
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { if (sel >= 0) sel = -1; else { Close(); return; } }
            if (Inp.Down(K.Left)) { page = (page + pages - 1) % pages; sel = -1; Sfx.Play("click"); }
            if (Inp.Down(K.Right)) { page = (page + 1) % pages; sel = -1; Sfx.Play("click"); }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Ảnh của tôi"), 40, 14, Pal.White, 0);
            c.TextOutlined(u.F10, all.Count + Lang.T(" tấm · Sổ góc phố: ") + Life.N("photo_spots") + Lang.T(" khung") + (RoomPost.Fans > 0 ? string.Format(Lang.T(" · {0} người theo dõi"), RoomPost.Fans) : ""), 600, 16, Pal.WallYLight, 2);

            if (sel >= 0 && sel < all.Count) // xem lớn
            {
                var s = all[all.Count - 1 - sel];
                var im = Photo.Thumb(s);
                c.Fill(158, 38, 324, 184, Pal.Outline);
                c.Blit(im, 160, 40);
                c.TextOutlined(u.F10, u.Fit(u.F10, s.caption, 520), 320, 230, Cream, 1);
                c.TextOutlined(u.F10, Lang.T("Ngày ") + s.day, 320, 246, Pal.WallYLight, 1);
                c.TextOutlined(u.F10, Lang.T("Bấm hoặc Esc: quay lại"), 320, 336, Pal.White, 1);
                if (frames > 1 && Inp.Click) sel = -1;
                return;
            }
            if (all.Count == 0)
            {
                c.TextOutlined(u.F12, Lang.T("Chưa có tấm nào"), 320, 140, Cream, 1);
                c.TextOutlined(u.F10, Lang.T("Đứng yên ngoài phố, mở Album > Chụp một tấm."), 320, 164, Pal.WallYLight, 1);
                c.TextOutlined(u.F10, Lang.T("Chụp gần chỗ có tên, mỗi khung giờ khác nhau, trang Góc Phố mua 15k."), 320, 180, Pal.WallYLight, 1);
            }
            for (int i = 0; i < 6; i++)
            {
                int idx = page * 6 + i;
                if (idx >= all.Count) break;
                var s = all[all.Count - 1 - idx];
                int cx = 44 + (i % 3) * 186, cy = 40 + (i / 3) * 146;
                var r = new RectInt(cx, cy, 176, 136);
                c.Fill(cx, cy, 176, 136, Pal.Outline);
                c.Fill(cx + 2, cy + 2, 172, 132, Inp.Over(r) ? Pal.WallYLight : Cream);
                var im = Photo.Thumb(s);
                for (int y = 0; y < 99; y++) for (int x = 0; x < 168; x++) // thu nhỏ còn 168x99 (lấy điểm gần nhất)
                    c.Put(cx + 4 + x, cy + 4 + y, im.px[(y * Photo.H / 99) * Photo.W + x * Photo.W / 168]);
                c.Text(u.F10, u.Fit(u.F10, s.caption, 168), cx + 88, cy + 106, Pal.Outline, 1);
                c.Text(u.F10, Lang.T("Ngày ") + s.day, cx + 88, cy + 119, Pal.TealDark, 1);
                if (frames > 1 && Inp.ClickIn(r)) { sel = idx; Sfx.Play("select"); }
            }
            c.TextOutlined(u.F10, (page + 1) + "/" + pages + Lang.T(" · ←/→: lật trang · bấm ảnh: xem lớn · Esc: đóng"), 320, 336, Pal.White, 1);
            if (pages > 1)
                for (int d = -1; d <= 1; d += 2)
                {
                    var r = new RectInt(320 + d * 256 - 24, 330, 48, 20); // chừa góc phải cho nút Đóng trên điện thoại
                    GridShop.WoodBtn(c, r, Inp.Over(r));
                    c.TextOutlined(u.F12, d < 0 ? "←" : "→", r.x + 24, r.y + 3, Pal.White, 1);
                    if (frames > 1 && Inp.ClickIn(r)) { page = (page + d + pages) % pages; Sfx.Play("click"); }
                }
        }
    }
}
