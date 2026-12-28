// Bản 1.7: album ảnh ma trên Đồi Sương Mù. 10 ô, mỗi ô là một loại ma/chuyện lạ chụp được:
//   ma chui lên từ mộ, ma bay (bấm E lúc ma hiện), Ma Mỡ, Cây Cười (hỏi chuyện), Bà Bảy (xong nhà ma), ca đoàn (nhà nguyện sau 21h),
//   Tư Đèn, bộ xương, đám cưới ma, lũ nhỏ bí ngô (lựa chọn "Chụp một tấm" trong chuyện lạ).
// Lần đầu có ô mới: +30k; đủ 10 ô: +300k. Đếm trong Life: "alb:<id>". Hình trong album là sprite LimeZu có sẵn của game.
using System;
using UnityEngine;

namespace Shipper
{
    public static class GhostAlbum
    {
        public class Slot { public string id, name, how; public Action<Canvas32, int, int> draw; }

        static void Strip(Canvas32 c, string path, int fw, int k, int x, int feet, int s = 2)
        {
            if (!Art.Has(path)) return;
            var im = Art.Img(path);
            int n = Mathf.Max(1, im.w / fw);
            TopView.Blit(c, Trim(im.Sub(Mathf.Clamp(k, 0, n - 1) * fw, 0, fw, im.h)), x, feet, s);
        }

        // cắt sát phần có hình (khung LimeZu nhiều chỗ trống), để ma đứng giữa khung ảnh
        static Img Trim(Img im)
        {
            int x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                    if (im.px[j * im.w + i].a > 0) { x0 = Mathf.Min(x0, i); x1 = Mathf.Max(x1, i); y0 = Mathf.Min(y0, j); y1 = Mathf.Max(y1, j); }
            return x1 < 0 ? im : im.Sub(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
        static void One(Canvas32 c, string path, int x, int feet, int s = 2) { if (Art.Has(path)) TopView.Blit(c, Art.Img(path), x, feet, s); }

        public static Slot[] Slots => _Slots.V;
        static readonly Tr<Slot[]> _Slots = new Tr<Slot[]>(() => new[]
        {
            new Slot { id = "rise", name = Lang.T("Ma dưới mộ"), how = Lang.T("Nghĩa trang: ma chui lên thì bấm E"), draw = (c, x, y) => Strip(c, "props/m6-ghostrise", 32, 9, x, y - 10, 3) },
            new Slot { id = "fly", name = Lang.T("Ma bay"), how = Lang.T("Ma bay ngang màn hình: bấm E"), draw = (c, x, y) => Strip(c, "props/m6-ghostfly", 64, 3, x, y - 18, 2) },
            new Slot { id = "mamo", name = Lang.T("Bé Ma Mỡ"), how = Lang.T("Hỏi Ma Mỡ ở ga"), draw = (c, x, y) => Strip(c, "props/m6-mamo", 32, 0, x, y) },
            new Slot { id = "tree", name = Lang.T("Cây Cười"), how = Lang.T("Hỏi Cây Cười sau khi đố"), draw = (c, x, y) => { Strip(c, "props/m6-htree", 64, 0, x, y, 1); Strip(c, "props/m6-htree-laugh", 64, 2, x, y, 1); } },
            new Slot { id = "babay", name = Lang.T("Bà Bảy"), how = Lang.T("Xong chuyện nhà ma"), draw = (c, x, y) => TopView.Person(c, "ped-ghost", TopView.DOWN, 1, x, y) },
            new Slot { id = "choir", name = Lang.T("Ca đoàn ma"), how = Lang.T("Nhà nguyện sau 21h"), draw = (c, x, y) => { TopView.Person(c, "ped-ghost", TopView.DOWN, 1, x - 14, y); TopView.Person(c, "ped-ghostg", TopView.DOWN, 1, x + 14, y); } },
            new Slot { id = "tuden", name = Lang.T("Shipper Tư Đèn"), how = Lang.T("Chuyện lạ: chiếc Cub đỏ"), draw = (c, x, y) => TopView.Person(c, "ped-ghostship", TopView.DOWN, 1, x, y) },
            new Slot { id = "xuong", name = Lang.T("Bộ xương"), how = Lang.T("Chuyện lạ: bộ xương mất xương"), draw = (c, x, y) => One(c, "props/m6g/skeleton", x, y) },
            new Slot { id = "cuoima", name = Lang.T("Đám cưới ma"), how = Lang.T("Chuyện lạ: đám cưới trong sương"), draw = (c, x, y) => { TopView.Person(c, "ped-ghost", TopView.RIGHT, 1, x - 12, y); TopView.Person(c, "ped-ghostg", TopView.LEFT, 1, x + 12, y); } },
            new Slot { id = "bingo", name = Lang.T("Lũ nhỏ bí ngô"), how = Lang.T("Chuyện lạ: cho kẹo hay bị ghẹo"), draw = (c, x, y) => TopView.Person(c, "ped-pumpkin", TopView.DOWN, 1, x, y) },
        });

        public static bool Has(string id) => Life.N("alb:" + id) > 0;
        public static int Count { get { int n = 0; foreach (var s in Slots) if (Has(s.id)) n++; return n; } }

        // chụp được: ô mới thì thưởng, đủ ô thì thưởng lớn
        public static void Shoot(Game g, string id)
        {
            var s = Array.Find(Slots, z => z.id == id);
            if (s == null) return;
            bool first = !Has(id);
            Life.Add("alb:" + id);
            Sfx.Play("shutter");
            if (!first) return;
            Life.Pay(g, 30000);
            int n = Count;
            g.ui.Toast(string.Format(Lang.T("Album ảnh ma: thêm \"{0}\" ({1}/{2}) +30k"), s.name, n, Slots.Length));
            if (n == Slots.Length) { Life.Pay(g, 300000); Life.Rep(g, 3); Sfx.Play("win"); g.ui.Toast(Lang.T("Album ảnh ma đầy đủ! Kênh Săn Ma mua trọn bộ: +300k, Danh tiếng +3")); }
        }

        // id chụp được trong chuyện lạ trên đồi (null: chuyện này không có ô)
        public static string OfHap(string hap) => hap == "tu_den" ? "tuden" : hap == "bo_xuong" ? "xuong" : hap == "cuoi_ma" ? "cuoima" : hap == "xin_keo" ? "bingo" : null;

        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new AlbumScreen(g); }
    }

    public class AlbumScreen : IMinigame
    {
        readonly Game g;
        int frames;
        static readonly Color32 Card = new Color32(255, 238, 212, 255), Dim = new Color32(58, 58, 80, 255);
        public AlbumScreen(Game g) { this.g = g; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab) || Inp.Click)) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Album ảnh ma · Đồi Sương Mù"), 40, 14, Pal.White, 0);
            c.TextOutlined(u.F10, GhostAlbum.Count + "/" + GhostAlbum.Slots.Length + Lang.T(" loại · đã chụp ") + Life.N("ghost_pics") + Lang.T(" tấm"), 600, 16, Pal.WallYLight, 2);
            var sl = GhostAlbum.Slots;
            for (int i = 0; i < sl.Length; i++)
            {
                var s = sl[i];
                int cx = 40 + (i % 5) * 112, cy = 40 + (i / 5) * 150;
                bool has = GhostAlbum.Has(s.id);
                c.Fill(cx, cy, 104, 140, Pal.Outline);
                c.Fill(cx + 2, cy + 2, 100, 136, has ? Card : Dim);
                c.Fill(cx + 6, cy + 6, 92, 92, has ? new Color32(44, 48, 72, 255) : new Color32(40, 40, 58, 255)); // khung ảnh: nền đêm
                if (has) s.draw(c, cx + 52, cy + 92);
                else c.TextOutlined(u.F12, "?", cx + 52, cy + 40, Pal.ConcreteLight, 1);
                c.Text(u.F10, u.Fit(u.F10, has ? s.name : "???", 96), cx + 52, cy + 102, has ? Pal.Outline : Pal.ConcreteLight, 1);
                c.Text(u.F10, has ? "x" + Life.N("alb:" + s.id) : u.Fit(u.F10, s.how, 96), cx + 52, cy + 118, has ? Pal.TealDark : Pal.ConcreteLight, 1);
            }
            c.TextOutlined(u.F10, Lang.T("Enter / Esc: đóng · loại mới +30k, đủ bộ +300k"), Ui.SW / 2, 336, Pal.White, 1);
        }
    }
}
