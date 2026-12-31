// Bản 1.9: kê đồ trong phòng trọ. Phím R hoặc nút "Kê đồ": bấm vào món, kéo tới chỗ mới rồi thả (hoặc bấm lần nữa).
// Chỗ đặt lưu trong Life ("fx:<mã>", "fy:<mã>": giữa đáy ảnh, toạ độ phòng 640x360), không đổi cấu trúc bản lưu. Chưa kê thì dùng chỗ mặc định.
// Bản 2.1 (chỉ bản giờ thật): thuê thêm tới 3 phòng thông nhau (Market.Rooms), "rm:<mã>" = món đó nằm phòng nào.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Room
    {
        public class Item
        {
            public string key, name; public Img im; public int dx, dy; // dx, dy: chỗ mặc định
            public bool wall, under, solid;
            public string kx, ky; // khoá chỗ đặt, ghép sẵn cho khỏi nối chuỗi mỗi khung
            public Vector2Int Pos => key == holdKey ? hold : new Vector2Int(Life.N(kx, dx), Life.N(ky, dy));
            public RectInt Rect { get { var p = Pos; return new RectInt(p.x - im.w * 3 / 2, p.y - im.h * 3, im.w * 3, im.h * 3); } }
        }

        static readonly HashSet<string> Wall = new HashSet<string> { "lich", "tranh", "poster", "long-den", "den-ca-chep", "den-ong-sao", "ma-treo", "vong-noel", "cau-doi", "mang-nhen", "ca-go", "day-sao", "anh-chieu", "giay-khen", "bang-ghim" };
        public const string BOX = "tu", POT = "chau"; // tủ lạnh / thùng xốp, chậu cây tưới hằng ngày

        // đang cầm món nào: chỗ tạm, chưa lưu
        public static string holdKey; public static Vector2Int hold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { holdKey = null; cur = 0; foreach (var k in cache) k.l = null; }

        // ---------- phòng nào ----------
        /// <summary>đang đứng (hoặc đang kê đồ) ở phòng nào: 0 = phòng chính, 1..3 = phòng thuê thêm. Ngoài phòng trọ thì luôn là 0</summary>
        public static int cur;
        public static int Of(string id) => RealTime.On ? Mathf.Clamp(Life.N("rm:" + id), 0, Market.Rooms) : 0;
        public static void SetRoom(string id, int room) { if (room == 0) Life.Del("rm:" + id); else Life.Set("rm:" + id, room); }
        /// <summary>đang bày ở phòng chính (khách chỉ ngồi phòng chính)</summary>
        public static bool Here(string id) => Shown(id) && Of(id) == 0;
        /// <summary>tâm cửa sổ của từng phòng (điểm ảnh của phòng, khớp art/src/make_items_v21.py WINS)</summary>
        public static readonly int[][] Wins = { new[] { 110 }, new[] { 58, 150 }, new[] { 106 }, new[] { 40, 106, 172 } };

        public static Vector2Int At(string key, int dx, int dy) => key == holdKey ? hold : new Vector2Int(Life.N("fx:" + key, dx), Life.N("fy:" + key, dy));
        public static Vector2Int At(FurnDef f) => At(f.id, f.x, f.y);
        public static void Save(string key, Vector2Int p) { Life.Set("fx:" + key, p.x); Life.Set("fy:" + key, p.y); }

        // mọi món dời được (bếp gắn liền tường và mèo thì không). Danh sách tính sẵn cho từng phòng, chỉ tính lại khi có gì đổi (điện thoại yếu khỏi giật)
        class Cache { public int life = -1, box, lang, day; public FurnDef[] own; public string pot, bowl, hk; public Vector2Int h; public List<Item> l; }
        static readonly Cache[] cache = { new Cache(), new Cache(), new Cache(), new Cache() };
        static readonly List<string> ownIds = new List<string>(); static int ownVer = -1, ownLang = -1; static FurnDef[] ownDefs = new FurnDef[0];
        // các món đang có, theo thứ tự trong Town.All
        static FurnDef[] Own()
        {
            if (ownVer == Town.furn.Count && ownLang == Lang.ver) { bool same = true; foreach (var id in ownIds) if (!Town.furn.Contains(id)) { same = false; break; } if (same) return ownDefs; }
            ownVer = Town.furn.Count; ownLang = Lang.ver; ownIds.Clear(); ownIds.AddRange(Town.furn);
            return ownDefs = System.Array.FindAll(Town.All, f => Town.furn.Contains(f.id));
        }

        public static List<Item> Items(int room = -1)
        {
            if (room < 0) room = cur;
            string pot = room == 0 ? Pot.ArtPath : null, bowl = room == 0 && CatBowl.On ? CatBowl.Art1 : null;
            int day = Game.I == null ? 0 : Game.I.day;
            var k = cache[room]; var own = Own();
            if (k.l != null && k.life == Life.ver && k.own == own && k.box == Kitchen.boxLv && k.lang == Lang.ver && k.day == day && k.pot == pot && k.bowl == bowl && k.hk == holdKey && (holdKey == null || k.h == hold)) return k.l;
            k.life = Life.ver; k.own = own; k.box = Kitchen.boxLv; k.lang = Lang.ver; k.day = day; k.pot = pot; k.bowl = bowl; k.hk = holdKey; k.h = hold;
            return k.l = Build(room, own, pot, bowl);
        }

        public static int builds; // đếm số lần tính lại (bài tự thử)
        static List<Item> Build(int room, FurnDef[] own, string pot, string bowl)
        {
            builds++;
            var l = new List<Item>();
            void Add(Item it) { it.kx = "fx:" + it.key; it.ky = "fy:" + it.key; l.Add(it); }
            foreach (var f in own)
            {
                if (f.box > 0 || Stored(f.id) || f.id == "bep-doi" || f.id.StartsWith("meo-") || f.bed == 1 && Town.Has("giuong")) continue;
                if ((f.bed > 0 ? 0 : Of(f.id)) != room || f.set != null && !RealTime.On) continue;
                string art = Gallery.Live(f.id) ?? "props/room2-" + f.id;
                if (Art.Has(art)) Add(new Item { key = f.id, name = f.name, im = Art.Img(art), dx = f.x, dy = f.y, wall = f.wall || Wall.Contains(f.id), under = f.under, solid = f.bed > 0 });
            }
            if (Kitchen.boxLv > 0 && room == 0)
            {
                string art = Kitchen.boxLv == 1 ? "props/room2-box" : "props/room2-fridge";
                if (Art.Has(art)) Add(new Item { key = BOX, name = Kitchen.BoxName[Kitchen.boxLv], im = Art.Img(art), dx = 438, dy = 156, solid = true });
            }
            if (pot != null && Art.Has(pot)) Add(new Item { key = POT, name = Lang.T("Chậu cây"), im = Art.Img(pot), dx = 330, dy = 150, solid = true });
            if (bowl != null) Add(new Item { key = CatBowl.KEY, name = Lang.T("Tô của mèo"), im = Art.Img(bowl), dx = 270, dy = 165 });
            // thứ tự vẽ: thảm, đồ treo tường, rồi đồ trên sàn từ xa tới gần
            int Layer(Item i) => i.under ? 0 : i.wall ? 1 : 2;
            var ord = new Dictionary<Item, int>(); for (int i = 0; i < l.Count; i++) ord[l[i]] = i;
            l.Sort((a, b) => Layer(a) != Layer(b) ? Layer(a) - Layer(b) : Layer(a) == 2 && a.Pos.y != b.Pos.y ? a.Pos.y - b.Pos.y : ord[a] - ord[b]);
            return l;
        }

        // ép vào trong phòng, bước 3 (một điểm ảnh của phòng); đồ tường ở trên tường, đồ sàn ở dưới sàn
        // ---------- thùng đồ (bản 2.0): phòng chật thì cất bớt, lúc nào cũng lấy ra lại được. Cất rồi vẫn tính là có món đó. ----------
        public static bool Stored(string id) => Life.N("fz:" + id) > 0;
        public static bool Shown(string id) => Town.Has(id) && !Stored(id); // có và đang bày trong phòng
        public static List<FurnDef> Crate() { var l = new List<FurnDef>(); foreach (var f in Own()) if (Stored(f.id)) l.Add(f); return l; }
        public static void Store(string id) => Life.Set("fz:" + id, 1);
        /// <summary>lấy ra phòng đang đứng: về chỗ cũ, bị chiếm thì chỗ trống gần đó. false: phòng hết chỗ, đành đặt chồng ở chỗ cũ</summary>
        public static bool TakeOut(string id) { Life.Set("fz:" + id, 0); if (Of(id) != cur) SetRoom(id, cur); return Place(id, cur); }
        /// <summary>khiêng qua phòng khác, giữ nguyên chỗ nếu bên đó còn trống</summary>
        public static bool Carry(string id, int room) { SetRoom(id, room); return Place(id, room); }
        public static string WhyKeep(Item it) => it.key == BOX || it.key == POT || it.key == CatBowl.KEY ? Lang.T("Món này xài mỗi ngày, cất sao được") : it.solid ? Lang.T("Cất giường rồi tối ngủ đâu") : null;

        /// <summary>vừa được tặng món này: chỗ mặc định bị đồ khác chiếm thì dời qua chỗ trống gần nhất, phòng này hết chỗ thì qua phòng kế (nếu có thuê), hết nữa thì để trong thùng đồ</summary>
        public static void AutoPlace(string id)
        {
            if (Life.N("fx:" + id, -1) >= 0) return;
            for (int i = 0, n = Market.Rooms + 1; i < n; i++) { int k = (cur + i) % n; SetRoom(id, k); if (Place(id, k)) return; }
            SetRoom(id, 0); Store(id);
        }
        public static string GiftNote(string id) => Stored(id) ? Lang.T(" Phòng chật quá nên để tạm trong thùng đồ, bấm Kê đồ là thấy.") : Of(id) != cur ? string.Format(Lang.T(" Phòng này hết chỗ nên để bên {0}."), Market.Low(Market.RoomName(Of(id)))) : Lang.T(" Bấm Kê đồ để đặt chỗ khác.");

        /// <summary>đồ của Chợ Đồ Cũ không có chỗ cố định: xếp lại từ đầu cho khỏi đè nhau (nút Về chỗ cũ)</summary>
        public static void Tidy(int room)
        {
            var mk = new List<Item>(); foreach (var it in Items(room)) { var d = Town.Def(it.key); if (d != null && d.set != null) mk.Add(it); else Save(it.key, new Vector2Int(it.dx, it.dy)); }
            foreach (var it in mk) { Life.Del("fx:" + it.key); Life.Del("fy:" + it.key); Life.Set("fz:" + it.key, 1); } // cất hết rồi bày lại từng món, món lớn trước
            mk.Sort((a, b) => b.im.w * b.im.h - a.im.w * a.im.h);
            foreach (var it in mk) { Life.Set("fz:" + it.key, 0); Place(it.key, room); }
        }

        static bool Place(string id, int room)
        {
            var it = Items(room).Find(z => z.key == id);
            if (it == null) return true;
            var at = it.Pos;
            var all = Items(room); int w = it.im.w * 3, h = it.im.h * 3;
            bool mk = Town.Def(id)?.set != null, f2 = room > 0; // phòng thuê thêm không có bếp, giường: đồ đứng sát tường sau được
            bool wide = mk && !it.wall && !it.under; // vòng đầu: tìm chỗ không che món nào; hết chỗ mới chịu đứng sát trước mặt nhau
            bool Bad(int x, int y)
            {
                if (wide) { var full = new RectInt(x - w / 2, y - h, w, h); foreach (var o in all) if (o.key != id && !o.under && !o.wall && !o.key.StartsWith("meo-") && full.Overlaps(o.Rect)) return true; }
                var r = it.wall || it.under ? new RectInt(x - w / 2, y - h, w, h) : new RectInt(x - w / 2, y - Mathf.Min(h, 48), w, Mathf.Min(h, 48));
                if (r.x < 44 || r.xMax > 592) return true;
                if (it.under) // thảm: chỉ tránh thảm khác với tấm chùi chân ở cửa, nằm dưới bàn ghế thì được
                {
                    if (!mk) return false;
                    if (r.y < 126 || y > 330 || r.Overlaps(new RectInt(280, 306, 112, 40))) return true;
                    foreach (var o in all) if (o.under && o.key != id && o.Rect.Overlaps(r)) return true;
                    return false;
                }
                if (mk && room == 0 && Town.BedLv == 0 && r.Overlaps(new RectInt(42, 114, 102, 120))) return true; // chiếu ngủ trải sẵn
                if (it.wall)
                {
                    if (r.y < (h > 84 ? 15 : 34) || y > 122) return true;
                    foreach (int cx in Wins[room]) if (r.Overlaps(new RectInt(cx * 3 - 68, 20, 136, 100))) return true; // cửa sổ
                    if (mk && room == 0 && r.Overlaps(new RectInt(456, 78, 152, 46))) return true; // sau bếp
                }
                else if (y < (f2 ? 150 : 172) || y > 330 || r.Overlaps(new RectInt(276, 270, 120, 80)) || room == 0 && (r.Overlaps(new RectInt(456, 84, 152, 104)) || r.Overlaps(new RectInt(290, 150, 80, 40)))) return true; // lối cửa, trước bếp, trước chậu cây
                else if (room > 0 && r.Overlaps(new RectInt(28, 180, 40, 84)) || room < Market.Rooms && r.Overlaps(new RectInt(568, 180, 40, 84))) return true; // khe cửa sang phòng bên
                foreach (var o in all)
                {
                    if (o.key == id || o.under || o.wall != it.wall || o.key.StartsWith("meo-")) continue;
                    var q = o.Pos; int ow = o.im.w * 3, oh = o.im.h * 3, fh = it.wall ? oh : Mathf.Min(oh, o.solid ? oh : 60);
                    if (r.Overlaps(new RectInt(q.x - ow / 2 - 3, q.y - fh - 3, ow + 6, fh + 6))) return true;
                }
                return false;
            }
            if (!Bad(at.x, at.y)) return true;
            int bx = 0, by = 0, bd = int.MaxValue;
            for (int k = wide ? 0 : 1; k < 2 && bd == int.MaxValue; k++)
            {
                wide = k == 0;
                for (int y = it.wall ? 60 : f2 ? 150 : 174; y <= (it.wall ? 120 : 330); y += 6)
                    for (int x = 48; x <= 588; x += 6)
                    {
                        int d = (x - at.x) * (x - at.x) + (y - at.y) * (y - at.y);
                        if (d < bd && !Bad(x, y)) { bd = d; bx = x; by = y; }
                    }
            }
            if (bd == int.MaxValue) return false;
            if (Life.N("qn:ke") == 0) Life.Set("fxauto", 1); // món này tự tìm chỗ, chưa tính là người chơi kê phòng (Quen)
            Save(id, new Vector2Int(bx, by));
            return true;
        }
        public static Vector2Int Clamp(Item it, int x, int y)
        {
            int hw = it.im.w * 3 / 2, h = it.im.h * 3;
            x = Mathf.Clamp(x, Mathf.Min(30 + hw, 318), Mathf.Max(606 - hw, 318));
            y = it.wall ? Mathf.Clamp(y, Mathf.Min(h + 18, 120), 120) : Mathf.Clamp(y, it.under ? 120 + h : 129, 333);
            return new Vector2Int(x / 3 * 3, y / 3 * 3);
        }
    }

    // thùng đồ: bấm vào món nào là lấy món đó ra phòng
    public class CrateScreen : IMinigame, IPadBook
    {
        readonly Game g; int page, sel = -1, frames;
        const int COLS = 6, ROWS = 3, S = 72, BX = 92, BY = 34, BW = 456, BH = 292;
        public CrateScreen(Game g) { this.g = g; }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new CrateScreen(g); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }

        void Out(FurnDef f)
        {
            bool ok = Room.TakeOut(f.id); g.home?.Refresh(); Sfx.Play("pick");
            g.ui.Toast(Lang.T("Lấy ra: ") + f.name + (ok ? "" : Lang.T(". Phòng hết chỗ trống nên nó nằm chồng lên món khác, kéo đi giùm.")));
            sel = -1;
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            var l = Room.Crate(); int per = COLS * ROWS, pages = Mathf.Max(1, (l.Count + per - 1) / per); page = Mathf.Clamp(page, 0, pages - 1);
            if (frames > 1)
            {
                if (Inp.Down(K.Esc) || Inp.Down(K.Tab) || Inp.Down(K.X)) { Close(); return; }
                if (l.Count > 0)
                {
                    int d = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? COLS : Inp.Down(K.Up) ? -COLS : 0;
                    if (d != 0) { sel = sel < 0 ? page * per : Mathf.Clamp(sel + d, 0, l.Count - 1); page = sel / per; }
                    if (sel >= 0 && sel < l.Count && (Inp.Down(K.Enter) || Inp.Down(K.E))) { Out(l[sel]); return; }
                }
            }
            var c = u.c; var ms = Inp.Mouse2;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170));
            GridShop.Wood(c, BX, BY, BW, BH);
            c.TextOutlined(u.F12, Lang.T("Thùng đồ"), BX + 14, BY + 6, Pal.White, 0);
            c.TextOutlined(u.F10, l.Count + Lang.T(" món"), BX + BW - 14, BY + 8, Pal.WallYLight, 2);
            string tip = l.Count == 0 ? null : Lang.T("Bấm vào món để bày lại trong phòng");
            if (l.Count == 0)
            {
                TopView.Blit(c, Art.Img("props/thung-do"), 320, 178, 3);
                c.TextOutlined(u.F12, Lang.T("Thùng trống"), 320, 196, Pal.White, 1);
                c.TextOutlined(u.F10, Lang.T("Phòng chật thì kéo bớt đồ thả vô thùng."), 320, 218, Pal.WallYLight, 1);
                c.TextOutlined(u.F10, Lang.T("Món đã cất vẫn là của bạn, tác dụng còn nguyên."), 320, 233, Pal.WallYLight, 1);
            }
            for (int i = page * per; i < Mathf.Min(l.Count, (page + 1) * per); i++)
            {
                int k = i - page * per; var r = new RectInt(BX + 12 + k % COLS * S, BY + 30 + k / COLS * S, S - 4, S - 4);
                bool hv = r.Contains(ms) || i == sel;
                GridShop.Slot(c, r, hv);
                string art = Gallery.Live(l[i].id) ?? "props/room2-" + l[i].id;
                if (Art.Has(art))
                {
                    var im = Art.Img(art); int s = im.w * 2 <= 60 && im.h * 2 <= 60 ? 2 : 1;
                    if (im.w > 62 || im.h > 62) im = im.Sub(Mathf.Max(0, (im.w - 62) / 2), Mathf.Max(0, im.h - 62), Mathf.Min(62, im.w), Mathf.Min(62, im.h));
                    TopView.Blit(c, im, r.x + r.width / 2, r.y + r.height / 2 + im.h * s / 2, s);
                }
                if (hv) tip = l[i].name;
                if (frames > 1 && Inp.Click && r.Contains(ms)) { Out(l[i]); return; }
            }
            if (tip != null) c.TextOutlined(u.F10, tip, 320, BY + BH - 34, Pal.White, 1);
            if (pages > 1)
            {
                RectInt a = new RectInt(BX + 12, BY + BH - 26, 60, 18), b = new RectInt(BX + BW - 72, BY + BH - 26, 60, 18);
                GridShop.WoodBtn(c, a, a.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Trước"), a.x + 30, a.y + 3, Pal.White, 1);
                GridShop.WoodBtn(c, b, b.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Sau"), b.x + 30, b.y + 3, Pal.White, 1);
                c.TextOutlined(u.F10, (page + 1) + "/" + pages, 320, BY + BH - 19, Pal.WallYLight, 1);
                if (frames > 1 && Inp.Click && a.Contains(ms)) { page = (page + pages - 1) % pages; sel = -1; Sfx.Play("click"); return; }
                if (frames > 1 && Inp.Click && b.Contains(ms)) { page = (page + 1) % pages; sel = -1; Sfx.Play("click"); return; }
            }
            if (frames > 2 && Inp.Click && !new RectInt(BX, BY, BW, BH).Contains(ms)) Close();
        }
    }
}
