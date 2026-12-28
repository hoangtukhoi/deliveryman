// Bản 2.1: màn hình Chợ Đồ Cũ (Hôm nay, Bộ sưu tập, Kỷ vật, Nhà mình) và màn khui hàng. Số liệu, luật: Market.cs. Kê đồ, giấy dán: Home.cs, RoomEdit.cs.
// Người bán: Character Generator của LimeZu, props/ban21 (mỗi người một hàng 6 khung đứng thở), art/src/make_items_v21.py.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class MarketUi
    {
        public static readonly Color32 Paper = new Color32(255, 238, 212, 255), Dim = new Color32(0x5c, 0x22, 0x2e, 255), Bar = new Color32(214, 186, 150, 255);
        static readonly Dictionary<int, Img[]> men = new Dictionary<int, Img[]>();
        static readonly Dictionary<int, Img> heads = new Dictionary<int, Img>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { men.Clear(); heads.Clear(); }

        /// <summary>người bán thứ row (theo Market.Sets), 15 = anh Bảy ba gác; (x, feet) giữa chân</summary>
        public static void Person(Canvas32 c, int row, int x, int feet, int s)
        {
            if (!men.TryGetValue(row, out var fr))
            {
                var im = Art.Img("props/ban21"); fr = men[row] = new Img[6];
                for (int i = 0; i < 6; i++) fr[i] = im.Sub(i * 16, row * 32, 16, 32);
            }
            TopView.Shadow(c, x, feet, 4 * s + 2);
            TopView.Blit(c, fr[(int)(Film.Now * 5) % 6], x, feet, s);
        }
        /// <summary>mặt người bán 32x32, giữa đáy ở (x, bottom)</summary>
        public static void Head(Canvas32 c, int row, int x, int bottom)
        {
            if (!heads.TryGetValue(row, out var im)) im = heads[row] = Art.Img("props/ban21").Sub(0, row * 32 + 8, 16, 16);
            TopView.Blit(c, im, x, bottom, 2);
        }

        /// <summary>hình món đồ nằm giữa khung r, phóng to nhất có thể; dark = chưa có, chỉ thấy bóng</summary>
        public static void Pic(Canvas32 c, string id, RectInt r, bool dark = false, int max = 3)
        {
            string art = "props/room2-" + id; if (!Art.Has(art)) return;
            var im = Art.Img(art); int s = max; while (s > 1 && (im.w * s > r.width || im.h * s > r.height)) s--;
            int w = Mathf.Min(im.w, r.width / s), h = Mathf.Min(im.h, r.height / s), ox = (im.w - w) / 2, oy = (im.h - h) / 2;
            int x0 = r.x + (r.width - w * s) / 2, y0 = r.y + (r.height - h * s) / 2;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                var p = im.px[(j + oy) * im.w + i + ox]; if (p.a == 0) continue;
                c.Fill(x0 + i * s, y0 + j * s, s, s, dark ? new Color32((byte)(p.r * 3 / 10 + Dim.r * 5 / 10), (byte)(p.g * 3 / 10 + Dim.g * 5 / 10), (byte)(p.b * 3 / 10 + Dim.b * 5 / 10), 255) : p);
            }
        }

        /// <summary>bong bóng thoại trắng, đuôi bên trái chỉ về người nói; trả về đáy bong bóng</summary>
        public static int Speak(Ui u, Canvas32 c, int x, int y, int w, string who, string text, int maxLines, int tail = 0)
        {
            var ls = u.F10.Wrap(text, w - 18); int n = Mathf.Min(maxLines, ls.Count), h = n * 13 + (who != null ? 14 : 0) + 8;
            c.Fill(x + 1, y, w - 2, h, Pal.Outline); c.Fill(x, y + 1, w, h - 2, Pal.Outline); c.Fill(x + 1, y + 1, w - 2, h - 2, Pal.White);
            if (tail >= 0) { int ty = y + (tail == 0 ? h / 2 : tail); for (int i = 0; i < 6; i++) c.Fill(x - 6 + i, ty - i - 1, 1, 2 * i + 3, Pal.Outline); for (int i = 0; i < 6; i++) c.Fill(x - 5 + i, ty - i, 1, 2 * i + 1, Pal.White); }
            int yy = y + 3; if (who != null) { c.Text(u.F10, u.Fit(u.F10, who, w - 18), x + 9, yy, Pal.TealDark, 0); yy += 14; }
            for (int i = 0; i < n; i++) c.Text(u.F10, i == n - 1 && ls.Count > n ? u.Fit(u.F10, ls[i] + "...", w - 18) : ls[i], x + 9, yy + i * 13, Pal.Outline, 0);
            return y + h;
        }

        /// <summary>n ô nhỏ, have ô đầu tô màu: tiến độ của một bộ</summary>
        public static void Pips(Canvas32 c, int x, int y, int have, int n, int s = 7)
        {
            for (int i = 0; i < n; i++) { c.Fill(x + i * (s + 2), y, s, s, Pal.Outline); c.Fill(x + i * (s + 2) + 1, y + 1, s - 2, s - 2, i < have ? (have >= n ? Pal.TealLight : Pal.WallY) : Dim); }
        }
    }

    public class MarketScreen : IMinigame, IPadBook
    {
        readonly Game g; int tab, frames, sel, setSel, itemSel = -1, keepSel, roomSel;
        readonly Img[] rooms = new Img[4]; float hour;
        const int X = 24, Y = 8, W = 592, H = 344;
        static readonly RectInt Board = new RectInt(X, Y, W, H);
        static readonly Tr<string[]> _Tabs = new Tr<string[]>(() => new[] { Lang.T("Hôm nay"), Lang.T("Bộ sưu tập"), Lang.T("Kỷ vật"), Lang.T("Nhà mình") });
        public static int seenDay = -1;

        public MarketScreen(Game g, int tab) { this.g = g; this.tab = tab; Market.Plan(g); roomSel = Room.cur; for (int i = 0; i < Market.Sets.Length; i++) { int o = Market.Own(Market.Sets[i].id); if (o > 0 && o < 6) { setSel = i; break; } } }
        public static void Open(Game g, int tab = 0, int set = -1)
        {
            Sfx.Play("select"); var m = new MarketScreen(g, tab); if (set >= 0) m.setSel = set;
            Life.Set("mk_seen", g.day); g.ui.phoneOpen = false; g.ui.minigame = m;
        }
        /// <summary>có lứa hàng mới chưa coi: chấm đỏ trên biểu tượng app</summary>
        public static bool Fresh(Game g) => Market.On(g) && Life.N("mk_seen", -1) != g.day;
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n)
        {
            if (frames < 2) return;
            if (n == -1) { if (tab == 0) BuySel(); else if (tab == 1) WishSel(); else if (tab == 3) RoomAct(); }
            else if (n >= 0 && n < 4) SetTab(n);
        }
        void SetTab(int t) { if (t == tab) return; tab = t; itemSel = -1; for (int i = 0; i < 4; i++) rooms[i] = null; Sfx.Play("click"); }
        public void TestPick(int a, int b = -1) { if (tab == 0) sel = a; else if (tab == 1) { setSel = a; itemSel = b; } else if (tab == 2) keepSel = a; else roomSel = a; }

        public void Draw(Ui u, float dt)
        {
            frames++; var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            if (frames > 1 && Inp.Down(K.Tab)) SetTab((tab + 1) % 4);
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, X, Y, W, H);
            c.TextOutlined(u.F12, tab == 3 ? Lang.T("Nhà mình") : Market.App, 40, 13, Pal.White, 0);
            c.TextOutlined(u.F10, Data.K(g.money), 600, 15, Pal.WallYLight, 2);
            for (int i = 0; i < 4; i++)
            {
                var r = new RectInt(150 + i * 96, 12, 92, 20); bool hv = r.Contains(ms);
                GridShop.WoodBtn(c, r, hv || i == tab);
                c.TextOutlined(u.F10, _Tabs.V[i], r.x + 46, r.y + 4, i == tab ? Pal.WallYLight : Pal.White, 1);
                if (click && hv) { SetTab(i); return; }
            }
            if (tab == 0) Today(u, c, ms, click); else if (tab == 1) Sets(u, c, ms, click); else if (tab == 2) Keeps(u, c, ms, click); else Rooms(u, c, ms, click);
            if (g.ui.minigame == this && click && !Board.Contains(ms)) Close();
        }

        static int Step(int n, int cols, int cur)
        {
            int d = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? cols : Inp.Down(K.Up) ? -cols : 0;
            if (d == 0 || cur + d < 0 || cur + d >= n) return cur;
            Sfx.Play("click"); return cur + d;
        }

        // ---------- trang 1: sáu món đang rao ----------
        static RectInt Card(int i) => new RectInt(38 + i % 3 * 189, 40 + i / 3 * 98, 185, 94);
        static RectInt CardBtn(int i) { var r = Card(i); return new RectInt(r.x + 91, r.yMax - 27, 88, 22); }
        void BuySel() => Buy(Market.Slot(sel));
        void Buy(FurnDef f)
        {
            if (f == null) return;
            string why = Market.Buy(g, f);
            if (why != null) { g.ui.Toast(why); Sfx.Play("lose", .5f); return; }
            int m = Market.Left(f.id); g.ui.Toast(string.Format(Lang.T("Đã mua {0}. Anh Bảy sẽ chở tới trong {1}."), Market.Low(f.name), Soon.Span(m)));
        }
        void Today(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            sel = Step(Market.SIZE, 3, sel);
            for (int i = 0; i < Market.SIZE; i++)
            {
                var f = Market.Slot(i); if (f == null) continue;
                var r = Card(i); bool hv = r.Contains(ms), own = Town.Has(f.id), way = Market.Coming(f.id);
                if (click && CardBtn(i).Contains(ms) && !own && !way) { sel = i; Buy(f); return; }
                if (click && hv) { sel = i; Sfx.Play("click"); }
                c.Fill(r.x, r.y, r.width, r.height, i == sel ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, MarketUi.Paper);
                var pr = new RectInt(r.x + 4, r.y + 4, 84, 86); GridShop.Slot(c, pr, false);
                MarketUi.Pic(c, f.id, new RectInt(pr.x + 5, pr.y + 5, pr.width - 10, pr.height - 10), false, 2);
                int tx = r.x + 92; var ls = u.F10.Wrap(f.name, 90);
                for (int k = 0; k < Mathf.Min(2, ls.Count); k++) c.Text(u.F10, ls[k], tx, r.y + 4 + k * 12, Pal.Outline, 0);
                int have = Market.Own(f.set); c.Text(u.F10, u.Fit(u.F10, Market.Sets[Market.SetIdx(f.set)].name, 90), tx, r.y + 30, Pal.OrangeDark, 0);
                MarketUi.Pips(c, tx, r.y + 46, have, 6);
                if (Market.Wish == f) c.Text(u.F10, "★", r.xMax - 12, r.y + 44, Pal.OrangeDark, 0);
                var b = CardBtn(i);
                if (own || way) c.Text(u.F10, own ? Lang.T("Có rồi") : Lang.T("Đang chở tới"), b.x + 44, b.y + 6, Pal.TealDark, 1);
                else { GridShop.WoodBtn(c, b, b.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Mua ") + Data.K(f.price), b.x + 44, b.y + 5, g.money >= f.price ? Pal.WallYLight : Pal.MetalLight, 1); }
            }
            var s = Market.Slot(sel);
            if (s != null)
            {
                int si = Market.SetIdx(s.set); MarketUi.Person(c, si, 62, 316, 2);
                MarketUi.Speak(u, c, 90, 244, 494, Market.Sets[si].who + " · " + Market.Low(s.name), s.desc, 3, 34);
            }
            else c.TextOutlined(u.F12, Market.Owned >= Market.Items.Length ? Lang.T("Mua hết đồ của bà con rồi đó") : Lang.T("Hôm nay chưa ai đăng gì"), 320, 262, Pal.White, 1);
            var q = Market.Queue(); int wait = 0, near = 9999; foreach (var f in q) { int m = Market.Left(f.id); if (m > 0) { wait++; near = Mathf.Min(near, m); } }
            c.TextOutlined(u.F10, Lang.T("Hàng mới sau ") + Soon.Span(RealTime.MinutesUntil(28)), 92, 316, Pal.WallYLight, 0);
            string right = wait == 1 ? string.Format(Lang.T("Đang chở 1 món, {0} nữa tới nơi"), Soon.Span(near)) : wait > 1 ? string.Format(Lang.T("Đang chở {0} món, món gần nhất sẽ tới trong {1}."), wait, Soon.Span(near)) : q.Count > 0 ? string.Format(Lang.T("Có {0} kiện để trước cửa phòng chờ khui"), q.Count) : Lang.T("Món nào chưa mua thì bữa khác lại có người đăng");
            c.TextOutlined(u.F10, right, 92, 331, Pal.White, 0);
        }

        // ---------- trang 2: mười lăm bộ ----------
        static RectInt Tile(int i) => new RectInt(38 + i % 3 * 96, 40 + i / 3 * 60, 92, 56);
        static RectInt Cell(int i) => new RectInt(334 + i % 3 * 90, 58 + i / 3 * 78, 86, 74);
        static readonly RectInt WishBtn = new RectInt(454, 288, 128, 22);
        void WishSel()
        {
            var its = Market.OfSet(Market.Sets[setSel].id); if (itemSel < 0 || itemSel >= its.Length) return; var f = its[itemSel];
            if (Town.Has(f.id) || Market.Coming(f.id)) return;
            for (int i = 0; i < Market.SIZE; i++) if (Market.Slot(i) == f) { SetTab(0); sel = i; return; }
            if (Market.Wish == f) { Market.SetWish(null); Sfx.Play("click"); return; }
            Market.SetWish(f); Sfx.Play("select"); g.ui.Toast(string.Format(Lang.T("Đã dặn chợ tìm {0}. Qua ngày phố mới sẽ có người đăng."), Market.Low(f.name)));
        }
        void Sets(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            var all = Market.Sets; int ns = Step(all.Length, 3, setSel); if (ns != setSel) { setSel = ns; itemSel = -1; }
            for (int i = 0; i < all.Length; i++)
            {
                var r = Tile(i); int have = Market.Own(all[i].id); bool hv = r.Contains(ms);
                if (click && hv) { setSel = i; itemSel = -1; Sfx.Play("click"); }
                c.Fill(r.x, r.y, r.width, r.height, i == setSel ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, have >= 6 ? new Color32(214, 236, 206, 255) : MarketUi.Paper);
                var ls = u.F10.Wrap(all[i].name, 82); for (int k = 0; k < Mathf.Min(2, ls.Count); k++) c.Text(u.F10, ls[k], r.x + 46, r.y + (ls.Count > 1 ? 4 : 10) + k * 12, Pal.Outline, 1);
                MarketUi.Pips(c, r.x + 19, r.y + 38, have, 6);
            }
            var s = all[setSel]; var its = Market.OfSet(s.id); int own = Market.Own(s.id);
            c.TextOutlined(u.F12, s.name, 334, 38, Pal.WallYLight, 0); c.TextOutlined(u.F10, own + "/6", 600, 40, Pal.White, 2);
            for (int i = 0; i < its.Length; i++)
            {
                var r = Cell(i); bool has = Town.Has(its[i].id), hv = r.Contains(ms);
                GridShop.Slot(c, r, hv || i == itemSel);
                MarketUi.Pic(c, its[i].id, new RectInt(r.x + 5, r.y + 5, r.width - 10, r.height - 10), !has, 2);
                if (!has && Market.Coming(its[i].id)) c.TextOutlined(u.F10, Lang.T("đang chở"), r.x + 43, r.yMax - 17, Pal.WallYLight, 1);
                else if (Market.Wish == its[i]) c.TextOutlined(u.F10, "★", r.xMax - 12, r.y + 5, Pal.WallYLight, 1);
                if (click && hv) { itemSel = i; Sfx.Play("click"); }
            }
            MarketUi.Person(c, setSel, 352, 308, 2);
            if (itemSel >= 0 && itemSel < its.Length)
            {
                var f = its[itemSel]; bool has = Town.Has(f.id), way = Market.Coming(f.id);
                if (has) { MarketUi.Speak(u, c, 376, 216, 224, f.name, f.desc, 6, 40); return; }
                int ty = 222; c.TextOutlined(u.F10, f.name + " · " + Data.K(f.price), 376, ty, Pal.WallYLight, 0); ty += 15; // lời của chợ, không phải của người bán: chữ trên gỗ, không có bong bóng
                foreach (var (l, i) in Lines(u, way ? Lang.T("Anh Bảy đang chở món này tới phòng.") : Lang.T("Chưa có món này. Muốn có sớm thì dặn chợ tìm giùm, có người đăng là chợ giữ lại cho."), 224)) c.TextOutlined(u.F10, l, 376, ty + i * 13, Pal.White, 0);
                if (way) return;
                bool sale = false; for (int i = 0; i < Market.SIZE; i++) sale |= Market.Slot(i) == f;
                GridShop.WoodBtn(c, WishBtn, WishBtn.Contains(ms)); c.TextOutlined(u.F10, sale ? Lang.T("Đang rao, qua mua") : Market.Wish == f ? Lang.T("Đang dặn (bấm để thôi)") : Lang.T("Dặn tìm món này"), WishBtn.x + 64, WishBtn.y + 5, Pal.WallYLight, 1);
                if (click && WishBtn.Contains(ms)) WishSel();
                return;
            }
            if (own >= 6) MarketUi.Speak(u, c, 376, 214, 224, s.who, s.done, 6, 40);
            else
            {
                int ty = 222; c.TextOutlined(u.F10, s.who, 376, ty, Pal.WallYLight, 0); ty += 15;
                foreach (var (l, i) in Lines(u, s.intro, 224)) c.TextOutlined(u.F10, l, 376, ty + i * 13, Pal.White, 0);
                foreach (var (l, i) in Lines(u, own == 0 ? Lang.T("Đủ sáu món thì được tặng giấy dán tường và gạch nền.") : string.Format(Lang.T("Còn {0} món nữa là đủ bộ, được tặng giấy dán tường và gạch nền."), 6 - own), 224)) c.TextOutlined(u.F10, l, 376, 296 + i * 13, Pal.WallYLight, 0);
            }
        }

        // ---------- trang 3: kỷ vật ----------
        const int KPER = 20; static readonly RectInt KPage = new RectInt(462, 314, 122, 22);
        static RectInt KCell(int i) => new RectInt(41 + i % 10 * 56, 40 + i / 10 * 66, 54, 62);
        void Keeps(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            var all = Market.Keeps; keepSel = Step(all.Length, 10, keepSel); int pages = (all.Length + KPER - 1) / KPER, pg = keepSel / KPER;
            if (click && KPage.Contains(ms)) { pg = (pg + 1) % pages; keepSel = pg * KPER; Sfx.Play("click"); }
            for (int i = pg * KPER; i < Mathf.Min(all.Length, (pg + 1) * KPER); i++)
            {
                var r = KCell(i % KPER); bool has = Town.Has(all[i].id), hv = r.Contains(ms);
                if (click && hv) { keepSel = i; Sfx.Play("click"); }
                GridShop.Slot(c, r, hv || i == keepSel);
                MarketUi.Pic(c, all[i].id, new RectInt(r.x + 4, r.y + 5, r.width - 8, r.height - 10), !has, 2);
            }
            var k = all[keepSel]; var f = Town.Def(k.id); bool own = Town.Has(k.id), way = Market.Coming(k.id); int n = Mathf.Min(k.have(), k.need); if (own || way) n = k.need;
            var pr = new RectInt(41, 180, 116, 128); GridShop.Slot(c, pr, false); MarketUi.Pic(c, k.id, new RectInt(pr.x + 6, pr.y + 6, pr.width - 12, pr.height - 12), !own, 4);
            c.TextOutlined(u.F12, f.name, 170, 180, Pal.WallYLight, 0);
            c.TextOutlined(u.F10, k.how, 170, 198, Pal.White, 0);
            c.Fill(170, 216, 300, 9, Pal.Outline); c.Fill(171, 217, 298, 7, MarketUi.Bar); if (n > 0) c.Fill(171, 217, Mathf.Max(1, 298 * n / k.need), 7, n >= k.need ? Pal.TealLight : Pal.Orange);
            c.TextOutlined(u.F10, n + "/" + k.need, 480, 213, Pal.White, 0);
            if (own) MarketUi.Speak(u, c, 170, 236, 414, k.who, k.say, 4, -1);
            else c.TextOutlined(u.F10, way ? Lang.T("Đang giao tới phòng, con về là thấy.") : Lang.T("Món này không bán, chỉ có người ta tặng thôi."), 170, 240, Pal.White, 0);
            c.TextOutlined(u.F10, string.Format(Lang.T("Đang giữ {0}/{1} kỷ vật"), Market.KeepsOwned, all.Length), 41, 320, Pal.WallYLight, 0);
            GridShop.WoodBtn(c, KPage, KPage.Contains(ms)); c.TextOutlined(u.F10, string.Format(Lang.T("Trang {0}/{1} →"), pg + 1, pages), KPage.x + KPage.width / 2, KPage.y + 5, Pal.WallYLight, 1);
        }

        // ---------- trang 4: bốn phòng ----------
        static RectInt RCell(int i) => new RectInt(38 + i % 2 * 221, 40 + i / 2 * 146, 217, 142);
        static readonly RectInt ActBtn = new RectInt(490, 172, 112, 24), PicBtn = new RectInt(490, 202, 112, 24);
        void RoomAct()
        {
            int k = roomSel;
            if (k <= Market.Rooms) { if (g.home != null) { g.ui.minigame = null; g.home.Go(k); } else { g.ui.Toast(Lang.T("Về phòng rồi mới qua được")); Sfx.Play("lose", .5f); } return; }
            if (k > Market.Rooms + 1) { g.ui.Toast(string.Format(Lang.T("Thuê {0} trước đã"), Market.Low(Market.RoomName(Market.Rooms + 1)))); Sfx.Play("lose", .5f); return; }
            g.ui.minigame = null; Market.AskRoom(g);
        }
        void Rooms(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            roomSel = Step(4, 2, roomSel); if (hour == 0) hour = Mathf.Clamp(g.Hour % 24, 7.5f, 17);
            for (int k = 0; k < 4; k++)
            {
                var r = RCell(k); bool mine = k <= Market.Rooms, hv = r.Contains(ms);
                if (rooms[k] == null) rooms[k] = HomeScene.Thumb(k, hour);
                c.Fill(r.x, r.y, r.width, r.height, hv || k == roomSel ? Pal.WallYLight : Pal.Outline); c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, MarketUi.Paper);
                c.Blit(rooms[k], r.x + 2, r.y + 2);
                if (!mine) c.Fill(r.x + 2, r.y + 2, 213, 120, Pal.A(Pal.Outline, 170));
                c.Text(u.F10, Market.RoomName(k), r.x + 6, r.y + 125, Pal.Outline, 0);
                c.Text(u.F10, mine ? string.Format(Lang.T("{0} món"), Room.Items(k).Count) : Data.K(Market.RoomPrice[k]), r.xMax - 6, r.y + 125, mine ? Pal.TealDark : Pal.OrangeDark, 2);
                if (!mine) c.TextOutlined(u.F12, k == Market.Rooms + 1 ? Lang.T("Còn trống") : Lang.T("Chưa mở"), r.x + 108, r.y + 54, Pal.White, 1);
                if (click && hv) { if (roomSel == k && mine && g.home != null && Room.cur != k) { RoomAct(); return; } roomSel = k; Sfx.Play("click"); }
            }
            Guests.Avatar(c, "di-nga", 524, 42);
            string say = roomSel <= Market.Rooms ? (Room.Items(roomSel).Count < 4 ? Lang.T("Phòng còn trống quá con. Sắm từ từ, có nhiêu bày nhiêu.") : Lang.T("Ấm cúng dữ ha. Dì đi ngang là muốn ghé vô ngồi.")) : Lang.T("Tiền trổ cửa trả một lần thôi, tiền trọ dì tính như cũ. Dì kêu thợ trổ cửa thông qua cho.");
            MarketUi.Speak(u, c, 486, 92, 118, null, say, 5, -1);
            bool own = roomSel <= Market.Rooms; string t = own ? (g.home != null ? Room.cur == roomSel ? null : Lang.T("Qua phòng này") : null) : roomSel == Market.Rooms + 1 ? Lang.T("Thuê ") + Data.K(Market.RoomPrice[roomSel]) : null;
            if (t != null) { GridShop.WoodBtn(c, ActBtn, ActBtn.Contains(ms)); c.TextOutlined(u.F10, t, ActBtn.x + 56, ActBtn.y + 6, Pal.WallYLight, 1); if (click && ActBtn.Contains(ms)) { RoomAct(); return; } }
            if (own && g.home != null)
            {
                GridShop.WoodBtn(c, PicBtn, PicBtn.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Chụp hình"), PicBtn.x + 56, PicBtn.y + 6, Pal.White, 1);
                if (click && PicBtn.Contains(ms)) { g.ui.minigame = null; g.home.Go(roomSel); g.home.Snap(); return; }
            }
            else if (own) foreach (var (s, i) in Lines(u, Lang.T("Về phòng thì chụp hình được."), 112)) c.TextOutlined(u.F10, s, 545, 180 + i * 13, Pal.White, 1);
            c.TextOutlined(u.F10, string.Format(Lang.T("{0} món đồ cũ, {1} bộ đủ, đã xài thử {2}/{3} món"), Market.Owned, Market.SetsDone, Toys.Tried, Toys.Ids.Count), 38, 333, Pal.WallYLight, 0);
        }
        static IEnumerable<(string, int)> Lines(Ui u, string s, int w) { var l = u.F10.Wrap(s, w); for (int i = 0; i < l.Count; i++) yield return (l[i], i); }
    }

    // khui kiện hàng: hộp rung, mở nắp, món đồ hiện ra; bày liền hay cất. Nhiều kiện thì khui nối nhau.
    public class UnboxScreen : IMinigame, IPadBook
    {
        readonly Game g; readonly List<FurnDef> l; int i, frames; float t; SetDef full; bool popped; string where;
        static readonly RectInt A = new RectInt(206, 320, 134, 24), B = new RectInt(350, 320, 134, 24), Bd = new RectInt(140, 6, 360, 348);
        const float SHAKE = .55f;
        UnboxScreen(Game g) { this.g = g; l = Market.Boxes(); }
        public static void Open(Game g) { var s = new UnboxScreen(g); if (s.l.Count == 0) return; Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = s; }
        FurnDef F => l[i];
        public void TestSkip() { t = 2; popped = true; }
        public void TestAct(bool show) => Act(show);
        public void TestFull(SetDef s) { full = s; t = 2; }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; g.home?.Refresh(); }
        public void Key(int n) { if (frames < 2 || t < SHAKE) return; if (n == -1 || n == 0) Act(true); else if (n == 1) Act(false); }

        void Act(bool show)
        {
            if (full != null) // đủ bộ: dán thử hay để sau
            {
                if (show) { int k = Market.SetIdx(full.id) + 1; Market.SetLook(Room.cur, false, k); Market.SetLook(Room.cur, true, k); Life.Add("giaydan"); Sfx.Play("win", .7f); }
                full = null; Next(); return;
            }
            var f = F; Market.Take(f);
            if (show) { Room.AutoPlace(f.id); if (!Room.Stored(f.id) && Room.Of(f.id) == Room.cur) g.home?.Shine(f.id); else g.ui.Toast(f.name + ":" + Room.GiftNote(f.id)); }
            else Room.Store(f.id);
            g.home?.Refresh(); Sfx.Play("pick");
            if (f.set != "kv" && Market.Full(f.set) && Life.N("mkset:" + f.set) == 0) { Life.Set("mkset:" + f.set, 1); full = Market.Sets[Market.SetIdx(f.set)]; t = SHAKE; Sfx.Play("win"); return; }
            Next();
        }
        void Next() { i++; t = 0; popped = false; if (i >= l.Count) Close(); }

        public void Draw(Ui u, float dt)
        {
            frames++; t += dt; var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { if (full != null) { full = null; Next(); } else Close(); return; }
            if (i >= l.Count) { Close(); return; }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 180));
            GridShop.Wood(c, Bd.x, Bd.y, Bd.width, Bd.height);
            if (full != null) { DrawFull(u, c, ms, click); return; }
            var f = F; bool kv = f.set == "kv";
            c.TextOutlined(u.F12, kv ? Lang.T("Có người gửi tặng") : Lang.T("Hàng tới rồi"), 320, 11, Pal.WallYLight, 1);
            if (l.Count > 1) c.TextOutlined(u.F10, (i + 1) + "/" + l.Count, Bd.xMax - 14, 14, Pal.White, 2);
            var pr = new RectInt(180, 28, 280, 172); GridShop.Slot(c, pr, false);
            if (t < SHAKE)
            {
                int k = Mathf.RoundToInt(Mathf.Sin(t * 42) * 3 * Mathf.Clamp01(t * 3));
                TopView.Blit(c, Art.Img("props/kien21"), 320 + k, 172, 6);
                if (click) t = SHAKE;
                return;
            }
            if (!popped) { popped = true; Sfx.Play(f.price >= 1000000 || kv ? "win" : "coin"); }
            float p = Mathf.Clamp01((t - SHAKE) / .25f), rise = 1 - (1 - p) * (1 - p);
            if (p < 1) TopView.Blit(c, Art.Img("props/kien-mo21"), 320, 184, 5);
            var ir = new RectInt(pr.x + 6, pr.y + 6 + Mathf.RoundToInt((1 - rise) * 26), pr.width - 12, pr.height - 12);
            MarketUi.Pic(c, f.id, ir, false, p < .5f ? 2 : 4);
            if (t < SHAKE + .8f) for (int k = 0; k < 10; k++) // giấy vụn bay ra
                {
                    float a = k * .63f, d = (t - SHAKE) * 150 * (.6f + k % 3 * .25f); int sx = 320 + (int)(Mathf.Cos(a) * d), sy = 124 + (int)(Mathf.Sin(a) * d * .5f + (t - SHAKE) * (t - SHAKE) * 90);
                    if (sx > pr.x + 5 && sx < pr.xMax - 8 && sy > pr.y + 5 && sy < pr.yMax - 8) c.Fill(sx, sy, 3, 3, k % 3 == 0 ? Pal.WallYLight : k % 3 == 1 ? Pal.TealLight : Pal.OrangeLight);
                }
            c.TextOutlined(u.F12, f.name, 320, 204, Pal.White, 1);
            if (kv)
            {
                var k = Market.Keep(f.id);
                c.TextOutlined(u.F10, k.how, 320, 221, Pal.WallYLight, 1);
                if (k.face != null) { Guests.Avatar(c, k.face, 154, 242); MarketUi.Speak(u, c, 210, 240, 276, k.who, k.say, 4, 24); }
                else if (k.id == "kv-diorama") { MarketUi.Person(c, 14, 176, 306, 2); MarketUi.Speak(u, c, 210, 240, 276, k.who, k.say, 4, 24); }
                else MarketUi.Speak(u, c, 156, 240, 330, k.who, k.say, 4, -1);
            }
            else
            {
                int own = Market.Own(f.set) + 1; string sn = Market.Sets[Market.SetIdx(f.set)].name; int w = u.F10.Width(sn);
                c.TextOutlined(u.F10, sn, 320 - 32, 221, Pal.WallYLight, 1); MarketUi.Pips(c, 320 - 32 + w / 2 + 8, 224, own, 6);
                MarketUi.Person(c, Market.CARRIER_ROW, 176, 306, 2);
                MarketUi.Speak(u, c, 210, 244, 276, Market.Carrier, Market.CarrierSays(f), 3, 24);
            }
            Btn(u, c, A, Lang.T("Bày ra phòng"), ms); Btn(u, c, B, Lang.T("Cất vô thùng"), ms);
            if (click && A.Contains(ms)) Act(true); else if (click && B.Contains(ms)) Act(false);
        }

        void DrawFull(Ui u, Canvas32 c, Vector2Int ms, bool click)
        {
            int k = Market.SetIdx(full.id);
            c.TextOutlined(u.F12, Lang.T("Đủ bộ: ") + full.name, 320, 11, Pal.WallYLight, 1);
            var its = Market.OfSet(full.id);
            for (int j = 0; j < its.Length; j++) { var r = new RectInt(152 + j * 56, 32, 54, 54); GridShop.Slot(c, r, false); MarketUi.Pic(c, its[j].id, new RectInt(r.x + 5, r.y + 5, 44, 44), false, 1); }
            // giấy dán và gạch tặng kèm, ghép thử một khúc phòng
            Img wall = Art.Img("props/wall21"), fl = Art.Img("props/floor21"); int x0 = 200, y0 = 94;
            c.Fill(x0 - 2, y0 - 2, 244, 84, Pal.Outline);
            for (int y = 0; y < 40; y++) for (int x = 0; x < 120; x++)
            {
                var p = y < 24 ? wall.px[(y + 11) * wall.w + (k + 1) * 16 + x % 16] : fl.px[(y - 24) * fl.w + (k + 1) * 48 + x % 48];
                c.Fill(x0 + x * 2, y0 + y * 2, 2, 2, p);
            }
            c.TextOutlined(u.F10, Lang.T("Tặng kèm giấy dán tường và gạch nền"), 320, 181, Pal.White, 1);
            MarketUi.Person(c, k, 176, 282, 2);
            MarketUi.Speak(u, c, 210, 202, 276, full.who, full.done, 7, 44);
            Btn(u, c, A, Lang.T("Dán thử liền"), ms); Btn(u, c, B, Lang.T("Để sau"), ms);
            if (click && A.Contains(ms)) Act(true); else if (click && B.Contains(ms)) Act(false);
        }
        static void Btn(Ui u, Canvas32 c, RectInt r, string s, Vector2Int ms) { GridShop.WoodBtn(c, r, r.Contains(ms)); c.TextOutlined(u.F10, s, r.x + r.width / 2, r.y + 6, Pal.White, 1); }
    }
}
