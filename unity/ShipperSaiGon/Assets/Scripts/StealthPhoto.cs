// Minigame "Chụp lén ở quán cà phê" (stealth_photo, sự kiện bat_ghen_quan_cafe), kiểu game lén lút sau lưng.
// Anh Tuấn ngồi quay lưng với cô gái lạ. GIỮ Space = giơ điện thoại lấy nét (thanh lấy nét đầy dần);
// buông = cầm thực đơn che mặt giả vờ đọc. Anh Tuấn định kỳ quay lại: có dấu hiệu trước (đầu giật + "?"),
// đôi khi chỉ giật rồi thôi (bẫy người buông sớm). Bị bắt gặp đang giơ máy: nghi ngờ tăng vọt, mất một phần lấy nét.
// Thắng: lấy nét đủ -> "Tách!". Thua: nghi ngờ đầy (anh ta đứng dậy) hoặc hết 45 giây (họ tính tiền đi về).
using System;
using UnityEngine;

namespace Shipper
{
    public partial class StealthPhoto : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        public static bool ShotRaise; // chỉ dùng khi chụp ảnh kiểm tra (Shot.cs)
        enum S { Away, Warn, Look }

        const float LIMIT = 45, FILL = 22, CATCH = 45, DECAY = 4;
        readonly Action<bool> onEnd;
        S st = S.Away;
        float stT, t, focus, sus, shutter, caughtT;
        bool fake, caughtThisLook, finished, won, raised;
        string msg = Lang.T("Giữ SPACE để giơ máy lấy nét. Thấy anh ta động đậy thì buông ra!");

        public StealthPhoto(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            stT = UnityEngine.Random.Range(2.2f, 3.5f);
        }

        public void Key(int n)
        {
            if (finished && (n == -1 || n == 0)) onEnd(won);
        }

        void Tick(float dt)
        {
            if (finished) { shutter = Mathf.Max(0, shutter - dt); return; }
            t += dt;
            raised = Inp.Held(K.Brake) || ShotRaise;
            caughtT = Mathf.Max(0, caughtT - dt);
            stT -= dt;
            switch (st)
            {
                case S.Away:
                    if (stT <= 0) { st = S.Warn; fake = UnityEngine.Random.value < .3f; stT = fake ? .45f : .6f; }
                    break;
                case S.Warn:
                    if (stT <= 0)
                    {
                        if (fake) { st = S.Away; stT = UnityEngine.Random.Range(1.2f, 3f); }
                        else { st = S.Look; stT = UnityEngine.Random.Range(1f, 1.7f); caughtThisLook = false; }
                    }
                    break;
                case S.Look:
                    if (stT <= 0) { st = S.Away; stT = UnityEngine.Random.Range(1.5f, 4f); }
                    break;
            }
            if (raised)
            {
                if (st == S.Look)
                {
                    if (!caughtThisLook)
                    {
                        caughtThisLook = true; caughtT = 1f;
                        sus += CATCH; focus = Mathf.Max(0, focus - 30);
                        msg = sus >= 100 ? "" : Lang.T("Anh ta nhìn thẳng vào bạn! Bạn vội cười trừ...");
                    }
                }
                else focus += FILL * dt;
            }
            else sus = Mathf.Max(0, sus - DECAY * dt);
            if (st == S.Warn && !fake) msg = Lang.T("Anh ta ngừng khuấy cà phê...");
            else if (st == S.Away && caughtT <= 0) msg = raised ? Lang.T("Lấy nét... giữ tay cho chắc.") : Lang.T("Đang giả vờ đọc thực đơn.");

            if (focus >= 100) { finished = true; won = true; shutter = .5f; Sfx.Play("shutter"); msg = Lang.T("Tách! Ảnh rõ mặt cả hai người. Bạn cất máy, gọi thêm ly trà đá."); }
            else if (sus >= 100) { finished = true; won = false; msg = Lang.T("Anh ta đứng dậy, đi thẳng về phía bàn bạn. Bạn bỏ chạy ra xe."); }
            else if (t >= LIMIT) { finished = true; won = false; msg = Lang.T("Hai người tính tiền, đi mất. Ảnh toàn là... cái lưng."); }
        }

        public void Draw(Ui u, float dt)
        {
            Tick(dt);
            if (Mg.Co("cp-nen")) { VeMoi(u, dt); return; }
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            // quán cà phê: nền ghép từ LimeZu (art/src/make_lz_cafe_v18.py), phóng x2
            if (Art.Has("props/mini/cafe-room")) TopView.Blit(c, Art.Img("props/mini/cafe-room"), SW / 2, SH, 2);
            else c.Fill(0, 0, SW, SH, new Color32(0x5a, 0x3d, 0x2b, 255));

            // cặp đôi ngồi quay lưng ở bàn giữa: anh Tuấn bên trái, cô gái bên phải
            int fr = ((int)(t * 6)) % 6;
            int tx = 384, ty = 282;
            if (st == S.Warn && !fake) tx += ((int)(t * 14)) % 2 == 0 ? 1 : -1;
            string tuan = st == S.Look ? "anim/ped-man-idle-down/f" : st == S.Warn && !fake ? "anim/ped-man-idle-side/f" : "anim/ped-man-idle/f";
            TopView.Blit(c, Art.Img(tuan + (st == S.Look ? 0 : fr)), tx, ty, 2);
            TopView.Blit(c, Art.Img("anim/ped-girl-idle/f" + (fr + 3) % 6), 424, 282, 2);
            int hy = ty - 58;
            if (st == S.Warn && !fake) c.TextOutlined(u.F12, "?", tx, hy, Pal.WallYLight);
            if (st == S.Warn && fake) c.TextOutlined(u.F12, "?", tx, hy, Pal.ConcreteLight);
            if (caughtT > 0) c.TextOutlined(u.F12, "!", tx, hy, Pal.RedLight);

            // khung ngắm quanh anh Tuấn khi giơ máy: góc khung khép dần theo độ nét
            if (raised && !finished)
            {
                int pad = 30 - Mathf.RoundToInt(22 * focus / 100f);
                var col = focus > 70 ? Pal.WallYLight : Pal.White;
                Bracket(c, tx - 18 - pad, ty - 50 - pad, 36 + pad * 2, 54 + pad * 2, col);
            }

            // tay người chơi: giơ điện thoại (máy nền tối như điện thoại trong game) hoặc cầm thực đơn gỗ
            if (raised && !finished)
            {
                int px = 470, py = 196;
                var bez = new Color32(0x14, 0x16, 0x1b, 255);
                c.Fill(px + 1, py, 90, 150, bez); c.Fill(px, py + 1, 92, 148, bez);
                c.Fill(px + 5, py + 8, 82, 126, new Color32(0x23, 0x26, 0x2e, 255));
                c.Fill(px + 9, py + 13, 5, 5, Pal.RedLight); c.Text(u.F10, "REC", px + 17, py + 10, Pal.RedLight);
                c.Text(u.F10, "x8", px + 70, py + 10, new Color32(0xee, 0xf0, 0xf5, 255));
                // khung xem trước: mờ dần thành nét
                int fb = Mathf.RoundToInt(focus / 100f * 74);
                c.Fill(px + 9, py + 28, 74, 74, new Color32(0x2f, 0x34, 0x40, 255));
                // ống kính phóng x3 vào anh Tuấn (và nửa vai cô gái), chưa nét thì hình rung nhòe
                {
                    var room = Art.Has("props/mini/cafe-room") ? Art.Img("props/mini/cafe-room") : null;
                    int shake = Mathf.RoundToInt((100 - focus) / 25f);
                    int jx = shake > 0 ? ((int)(t * 20) % (shake * 2 + 1)) - shake : 0;
                    var clip = new RectInt(px + 9, py + 28, 74, 74);
                    if (room != null) // nền quán quanh bàn, phóng x3, cắt trong khung
                        for (int yy = 0; yy < 25; yy++) for (int xx = 0; xx < 25; xx++)
                        {
                            int sx = 180 + xx, sy = 112 + yy; var col = room.px[sy * room.w + sx];
                            c.Fill(clip.x + xx * 3 + jx, clip.y + yy * 3, 3, 3, col);
                        }
                    var ti = Art.Img(tuan + (st == S.Look ? 0 : fr));
                    for (int yy = 0; yy < ti.h; yy++) for (int xx = 0; xx < ti.w; xx++)
                    {
                        var col = ti.px[yy * ti.w + xx]; if (col.a < 128) continue;
                        int dx = clip.x + 13 + xx * 3 + jx, dy = clip.y + 6 + yy * 3;
                        if (dx >= clip.x && dx + 3 <= clip.xMax && dy + 3 <= clip.yMax) c.Fill(dx, dy, 3, 3, col);
                    }
                    if (shake > 1) c.Fill(clip.x, clip.y, clip.width, clip.height, Pal.A(new Color32(0x23, 0x26, 0x2e, 255), (byte)(shake * 30)));
                }
                Bracket(c, px + 20, py + 38, 52, 54, focus > 70 ? Pal.WallYLight : new Color32(0xaa, 0xb0, 0xbf, 255));
                c.Fill(px + 9, py + 118, 74, 4, new Color32(0x2f, 0x34, 0x40, 255)); c.Fill(px + 9, py + 118, fb, 4, new Color32(0x8f, 0xd3, 0xff, 255));
                c.Fill(px - 10, py + 70, 16, 40, Pal.Outline); c.Fill(px - 8, py + 72, 12, 36, new Color32(0xe0, 0xa4, 0x7c, 255) /* skin */); // tay
            }
            else
            {
                int mx = 20, my = 248;
                var cream = new Color32(255, 238, 212, 255);
                GridShop.Wood(c, mx, my, 232, 74);
                c.TextOutlined(u.F12, Lang.T("THỰC ĐƠN"), mx + 116, my + 8, Pal.WallYLight, 1);
                c.TextOutlined(u.F10, Lang.T("Cà phê sữa đá ........ 25k"), mx + 116, my + 28, cream, 1);
                c.TextOutlined(u.F10, Lang.T("Bạc xỉu ................ 29k"), mx + 116, my + 42, cream, 1);
                c.TextOutlined(u.F10, Lang.T("Trà đá ............ miễn phí"), mx + 116, my + 56, cream, 1);
            }

            // thanh trạng thái
            c.Fill(0, 0, SW, 34, Pal.A(Pal.Outline, 200));
            c.Text(u.F12, Lang.T("Chụp lén ở quán cà phê"), 8, 4, Pal.White);
            Meter(u, 250, 6, Lang.T("Lấy nét"), focus, Pal.TealLight);
            Meter(u, 400, 6, Lang.T("Nghi ngờ"), sus, Pal.RedLight);
            c.Text(u.F10, Mathf.Max(0, Mathf.CeilToInt(LIMIT - t)) + "s", SW - 10, 8, Pal.White, 2);
            u.HintBar(msg, SH - 30);
            if (shutter > 0) c.Fill(0, 0, SW, SH, Pal.A(Pal.White, (byte)(shutter / .5f * 230)));
            if (finished)
            {
                u.Nine("button", SW / 2 - 80, SH - 60, 160, 20);
                c.Text(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, SH - 58, Pal.White, 1);
                if (Inp.ClickIn(new RectInt(SW / 2 - 80, SH - 62, 160, 24))) onEnd(won);
            }
        }

        void Meter(Ui u, int x, int y, string label, float v, Color32 col)
        {
            var c = u.c;
            c.Text(u.F10, label, x, y - 2, Pal.White);
            c.Fill(x + 60, y + 3, 82, 8, Pal.Outline);
            c.Fill(x + 61, y + 4, Mathf.RoundToInt(80 * Mathf.Clamp01(v / 100f)), 6, col);
        }

        static void Window(Canvas32 c, int x, int y)
        {
            c.Fill(x, y, 80, 90, Pal.Outline);
            c.Fill(x + 3, y + 3, 74, 84, Pal.Glass);
            c.Fill(x + 39, y + 3, 2, 84, Pal.Outline);
            c.Fill(x + 3, y + 44, 74, 2, Pal.Outline);
            c.Fill(x + 8, y + 8, 10, 3, Pal.White);
        }

        static void Cup(Canvas32 c, int x, int y)
        {
            var im = Art.Img("props/mini/coffee"); // ly cà phê sữa đá, đáy chạm mặt bàn
            c.Blit(im, x, y + 11 - im.h);
        }

        static void Bracket(Canvas32 c, int x, int y, int w, int h, Color32 col)
        {
            int L = 10;
            c.Fill(x, y, L, 2, col); c.Fill(x, y, 2, L, col);
            c.Fill(x + w - L, y, L, 2, col); c.Fill(x + w - 2, y, 2, L, col);
            c.Fill(x, y + h - 2, L, 2, col); c.Fill(x, y + h - L, 2, L, col);
            c.Fill(x + w - L, y + h - 2, L, 2, col); c.Fill(x + w - 2, y + h - L, 2, L, col);
        }
    }
}
