// Mua bán và túi đồ dạng ô có icon (PLAN_DOISONG.md mục 12).
// Bên trái: các món của quán / túi đồ; bên phải: túi đồ của mình. Chuột: click ô để chọn, click nút để mua/dùng.
// Phím (tuỳ chọn): mũi tên chọn ô, Enter/Space mua, Esc đóng, 1..9 chọn nhanh.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Shipper
{
    // icon 32 x 32 trong art/final/icons/items-32.png (make_item_icons.py)
    public static class Icons
    {
        public const int S = 32;
        static Img sheet;
        static Dictionary<string, Vector2Int> at;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sheet = null; at = null; cut.Clear(); }

        static void Load()
        {
            at = new Dictionary<string, Vector2Int>();
            if (!Art.Has("icons/items-32")) return;
            sheet = Art.Img("icons/items-32");
            var ta = Resources.Load<TextAsset>("Art/icons/items-32");
            if (ta == null) return;
            foreach (Match m in Regex.Matches(ta.text, "\"([a-z0-9-]+)\":\\s*\\[\\s*(\\d+),\\s*(\\d+)"))
                at[m.Groups[1].Value] = new Vector2Int(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
        }

        public static bool Has(string id) { if (at == null) Load(); return id != null && at.ContainsKey(id); }
        static readonly Dictionary<string, Img> cut = new Dictionary<string, Img>();
        /// <summary>cắt riêng một icon ra thành hình 32x32, để phóng to chỗ khác (màn live)</summary>
        public static Img Of(string id) { if (!Has(id)) return null; if (!cut.TryGetValue(id, out var im)) { var p = at[id]; cut[id] = im = sheet.Sub(p.x, p.y, S, S); } return im; }

        // vẽ icon, góc trên trái (x, y); chưa có icon thì vẽ ô chữ cái đầu
        public static void Draw(Ui u, string id, string name, int x, int y)
        {
            if (at == null) Load();
            if (id != null && Art.Has("fish/" + id)) { TopView.Blit(u.c, Art.Img("fish/" + id), x + 16, y + 23, 1); return; } // cá câu: hình cá mới trước, không dùng icon cá rô/cá lóc cũ trong bảng icon; (Fishing.cs, 24x14)
            if (id != null && at.TryGetValue(id, out var p)) { u.c.Blit(sheet, p.x, p.y, S, S, x, y); return; }
            if (id == "#plus") { Plus(u, x, y); return; }
            if (id != null && id.StartsWith("#paint:")) { Race.Icon(u, int.Parse(id.Substring(7)), x, y); return; }
            if (id != null && id.StartsWith("#room:")) // món đồ phòng: nhỏ thì để nguyên cỡ đứng đáy ô, lớn hơn ô thì lấy khúc giữa
            {
                string art = "props/room2-" + id.Substring(6); if (!Art.Has(art)) return;
                var im = Art.Img(art); if (im.w > S || im.h > S) im = im.Sub(Mathf.Max(0, (im.w - S) / 2), 0, Mathf.Min(S, im.w), Mathf.Min(S, im.h));
                TopView.Blit(u.c, im, x + S / 2, y + (S + im.h) / 2, 1); return;
            }
            if (id != null && id.StartsWith("#so:")) { string art = "props/so/" + id.Substring(4); if (Art.Has(art)) { var im = Art.Img(art); TopView.Blit(u.c, im, x + S / 2, y + (S + im.h) / 2, 1); } return; }
            if (id != null && id.StartsWith("#lam:")) { Lam.Icon(u, int.Parse(id.Substring(5)), x, y); return; }
            if (id != null && id.StartsWith("#cloth")) { var pr = id.Substring(6).Split(':'); Cloth(u, int.Parse(pr[0]), Town.Skins[int.Parse(pr[1])], x, y); return; }
            if (id != null && Art.Has("icons/i-" + id)) { u.c.Blit(Art.Img("icons/i-" + id), 0, 0, S, S, x, y); return; } // icon để riêng từng file (hạt mèo, pate)
            u.c.Fill(x + 6, y + 6, 20, 20, Pal.Concrete);
            u.c.Fill(x + 7, y + 7, 18, 18, Pal.ConcreteLight);
            if (!string.IsNullOrEmpty(name)) u.c.Text(u.F12, name.Substring(0, 1).ToUpper(), x + 16, y + 8, Pal.Outline, 1);
        }

        // quần áo trong shop: 0 áo khoác (mặt trước, sọc phản quang), 1 mũ bảo hiểm (nhìn ngang, kính), 2 thùng hàng (nhìn nghiêng)
        static void Cloth(Ui u, int slot, SkinDef s, int x, int y)
        {
            var c = u.c;
            var O = Pal.Outline;
            if (slot == 0)
            {
                c.Fill(x + 4, y + 9, 6, 17, O); c.Fill(x + 5, y + 10, 5, 15, s.d);      // tay trái
                c.Fill(x + 22, y + 9, 6, 17, O); c.Fill(x + 22, y + 10, 5, 15, s.d);    // tay phải
                c.Fill(x + 9, y + 6, 14, 23, O); c.Fill(x + 10, y + 7, 12, 21, s.m);    // thân
                c.Fill(x + 10, y + 7, 12, 2, s.l); c.Fill(x + 5, y + 10, 2, 6, s.m); c.Fill(x + 25, y + 10, 2, 6, s.m);
                c.Fill(x + 12, y + 5, 8, 3, O); c.Fill(x + 13, y + 6, 6, 2, s.d);        // cổ áo
                c.Fill(x + 15, y + 8, 2, 19, s.d); c.Fill(x + 15, y + 9, 2, 1, Pal.MetalLight); // khoá kéo
                c.Fill(x + 5, y + 19, 5, 2, Pal.WallYLight); c.Fill(x + 10, y + 19, 5, 2, Pal.WallYLight);
                c.Fill(x + 17, y + 19, 5, 2, Pal.WallYLight); c.Fill(x + 22, y + 19, 5, 2, Pal.WallYLight); // sọc phản quang
                c.Fill(x + 5, y + 24, 5, 1, O); c.Fill(x + 22, y + 24, 5, 1, O);
                c.Fill(x + 10, y + 26, 12, 1, s.d);
            }
            else if (slot == 1)
            {
                const int cx = 15, cy = 19, rx = 11, ry = 11;
                for (int j = -ry; j <= 3; j++)
                    for (int i = -rx; i <= rx; i++)
                    {
                        if (!In(i, j, rx, ry)) continue;
                        bool edge = !In(i - 1, j, rx, ry) || !In(i + 1, j, rx, ry) || !In(i, j - 1, rx, ry) || j == 3;
                        var col = edge ? O : j < -6 && i < -1 ? s.l : i > 5 || j > 0 ? s.d : s.m;
                        c.Put(x + cx + i, y + cy + j, col);
                    }
                c.Fill(x + cx - 9, y + cy - 9, 3, 2, s.l);
                c.Fill(x + cx + 3, y + cy - 4, 9, 7, O); c.Fill(x + cx + 4, y + cy - 3, 7, 5, Pal.Glass); // kính
                c.Fill(x + cx + 5, y + cy - 3, 2, 1, Pal.White);
                c.Fill(x + cx - 2, y + cy + 4, 2, 5, O); c.Fill(x + cx - 2, y + cy + 8, 5, 1, O);       // quai
                c.Fill(x + cx - 10, y + cy, 13, 1, Pal.WallYLight);                                   // viền phản quang
            }
            else
            {
                for (int t = 0; t < 6; t++) // mặt trên
                {
                    c.Fill(x + 10 - t, y + 7 + t, 17, 1, s.l);
                    c.Put(x + 10 - t, y + 7 + t, O); c.Put(x + 26 - t, y + 7 + t, O);
                }
                c.Fill(x + 10, y + 6, 17, 1, O);
                c.Fill(x + 4, y + 13, 18, 15, O); c.Fill(x + 5, y + 14, 16, 13, s.m);   // mặt trước
                for (int t = 0; t < 6; t++) // mặt bên
                {
                    c.Fill(x + 22 + t, y + 13 - t, 1, 15, s.d);
                    c.Put(x + 22 + t, y + 28 - t, O);
                }
                c.Fill(x + 27, y + 7, 1, 16, O); c.Fill(x + 21, y + 13, 1, 15, O);
                c.Fill(x + 7, y + 18, 12, 4, s.l); c.Fill(x + 8, y + 19, 10, 2, Pal.White); // nhãn
                c.Fill(x + 5, y + 25, 16, 1, s.d);
            }
        }

        // dấu chữ thập xanh như biển nhà thuốc: ô mở rộng túi
        static void Plus(Ui u, int x, int y)
        {
            var c = u.c;
            var g1 = new Color32(0x2c, 0x96, 0x4f, 255);
            c.Fill(x + 12, y + 5, 10, 24, Pal.Outline); c.Fill(x + 5, y + 12, 24, 10, Pal.Outline);
            c.Fill(x + 13, y + 6, 8, 22, g1); c.Fill(x + 6, y + 13, 22, 8, g1);
            c.Fill(x + 13, y + 6, 8, 2, Pal.LeafLight); c.Fill(x + 6, y + 13, 7, 2, Pal.LeafLight); c.Fill(x + 21, y + 13, 7, 2, Pal.LeafLight);
        }

        static bool In(int i, int j, int rx, int ry) => j <= 3 && (float)i * i / (rx * rx) + (float)j * j / (ry * ry) <= 1f;

        // vẽ icon thu nhỏ một nửa (16 x 16): đồ rơi trên bãi sông
        public static void DrawSmall(Ui u, string id, int x, int y)
        {
            if (at == null) Load();
            if (id != null && !at.ContainsKey(id) && Art.Has("fish/" + id)) { TopView.Blit(u.c, Art.Img("fish/" + id), x + 8, y + 12, 1); return; }
            Img src = sheet; Vector2Int p = default;
            if (id != null && Art.Has("icons/i-" + id)) src = Art.Img("icons/i-" + id);
            else if (id == null || !at.TryGetValue(id, out p)) return;
            for (int j = 0; j < S / 2; j++)
                for (int i = 0; i < S / 2; i++)
                {
                    // lấy pixel đậm nhất trong ô 2x2 để giữ viền
                    Color32 best = default; int bs = -1;
                    for (int dj = 0; dj < 2; dj++)
                        for (int di = 0; di < 2; di++)
                        {
                            var c = src.px[(p.y + j * 2 + dj) * src.w + p.x + i * 2 + di];
                            if (c.a < 128) continue;
                            int sc = 1000 - (c.r + c.g + c.b) / 3 * (di + dj == 0 ? 1 : 1);
                            if (bs < 0 || (dj == 0 && di == 0)) { best = c; bs = sc; }
                        }
                    if (bs >= 0) u.c.Put(x + i, y + j, best);
                }
        }

        // vẽ icon phóng k lần (đồ đặt trong phòng)
        public static void DrawBig(Ui u, string id, int x, int y, int k)
        {
            if (at == null) Load();
            if (id == null || !at.TryGetValue(id, out var p)) return;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    var c = sheet.px[(p.y + j) * sheet.w + p.x + i];
                    if (c.a > 0) u.c.Fill(x + i * k, y + j * k, k, k, c);
                }
        }

        // mã icon cho vật phẩm trong túi (Bag.Defs)
        public static string OfBag(string id) => id == "banhmi" ? "banhmi-thit" : id;
    }

    public class GridItem
    {
        public string icon, name, desc;
        public int price = -1;  // -1: không ghi giá
        public int count = -1;  // -1: không ghi số lượng
        public bool off;        // mờ đi (hết hàng, đóng cửa...)
        public Func<string> act; // trả về lỗi, null nếu xong
        public object tag;       // dữ liệu riêng của màn (vd: món đồ để xem thử); "plus" = ô mở rộng túi
        public string verb;      // chữ trên nút thay cho chữ chung của màn
        public string under;     // chữ dưới ô thay cho giá tiền (giá tính bằng tem...)
        public bool moc;         // đóng con tem ở góc ô (việc đã làm trong sổ chơi lễ)
        public Func<int, string> many; // mua / bán nhiều cái một lần (có thì hiện nút - số + tối đa)
        public Func<int> most;         // nhiều nhất được bao nhiêu
        public bool Can => act != null || many != null;
        // một món nhiều hơn 99 cái thì nằm nhiều ô
        public static List<GridItem> Stacks(List<GridItem> l)
        {
            var r = new List<GridItem>();
            foreach (var it in l)
                for (int left = it.count; ; left -= Bag.STACK)
                {
                    var o = (GridItem)it.MemberwiseClone();
                    if (left > Bag.STACK) o.count = Bag.STACK; else o.count = left;
                    r.Add(o);
                    if (left <= Bag.STACK) break;
                }
            return r;
        }
    }

    // nút chọn số lượng: [-] 12 [+] [Tối đa]. Giữ nút thì chạy nhanh dần. Phím - và =. Dùng ở tiệm và ở bếp.
    public class Qty
    {
        public const int W = 128, H = 20;
        public int n = 1;
        int max = 1; float hold; RectInt minus, plus, most;
        static readonly RectInt None = new RectInt(-99, -99, 0, 0);
        // ngón tay to hơn con trỏ: nới chỗ bấm
        static bool In(RectInt r, Vector2Int p) { int m = Pad.On ? 6 : 0; return new RectInt(r.x - m / 3, r.y - m, r.width + m / 3 * 2, r.height + m * 2).Contains(p); }
        public void Off() { minus = plus = most = None; hold = 0; }

        public void Update(int m, float dt, bool on)
        {
            max = Mathf.Max(1, m); n = Mathf.Clamp(n, 1, max);
            if (!on) return;
            var mp = Inp.Mouse2;
            int d = In(plus, mp) && Inp.MouseHeld || Inp.Held(K.Plus) ? 1 : In(minus, mp) && Inp.MouseHeld || Inp.Held(K.Minus) ? -1 : 0;
            bool tap = Inp.Click && (In(plus, mp) || In(minus, mp)) || Inp.Down(K.Plus) || Inp.Down(K.Minus);
            if (Inp.Click && In(most, mp)) { n = max; Sfx.Play("click"); return; }
            if (tap) { if (d == 0) d = In(plus, mp) || Inp.Down(K.Plus) ? 1 : -1; hold = -.35f; Step(d); return; }
            if (d == 0) { hold = 0; return; }
            float was = hold; hold += dt;
            if (hold <= 0) return;
            const float R = .07f;
            if ((int)(hold / R) != (int)(Mathf.Max(0, was) / R)) Step(d * (hold > 1.6f ? 10 : hold > .8f ? 3 : 1));
        }

        void Step(int d) { int v = Mathf.Clamp(n + d, 1, max); if (v == n) return; n = v; Sfx.Play("click", .5f); }

        public void Draw(Ui u, int x, int y, Vector2Int mp)
        {
            var c = u.c;
            minus = new RectInt(x, y, 24, H); plus = new RectInt(x + 56, y, 24, H); most = new RectInt(x + 84, y, W - 84, H);
            Btn(minus, "-", n > 1); Btn(plus, "+", n < max); Btn(most, Lang.T("Tối đa"), n < max);
            c.Fill(x + 26, y, 28, H, Pal.A(Pal.Outline, 170));
            c.TextOutlined(u.F10, n.ToString(), x + 40, y + 3, Pal.White, 1);
            void Btn(RectInt r, string s, bool on) { GridShop.WoodBtn(c, r, on && r.Contains(mp)); c.Text(u.F10, s, r.x + r.width / 2, r.y + 2, on ? Pal.White : Pal.Concrete, 1); }
        }
    }

    public class GridShop : IMinigame
    {
        const int SLOT = 40;
        int COLS => isBag ? 8 : 6; // túi đồ tới 30 ô: 8 ô một hàng cho vừa màn
        readonly Game g;
        readonly string title, verb;
        readonly Func<List<GridItem>> build;
        readonly bool isBag;
        List<GridItem> items;
        int sel, frames;
        RectInt btn, closeBtn;
        readonly List<RectInt> slotRects = new List<RectInt>();
        int[] lastCells = new int[0]; // ô thứ j đang vẽ món nào (-1: ô trống)
        // tab (tuỳ chọn): đổi tab gọi onTab rồi dựng lại danh sách. Phím Tab chuyển tab.
        public string[] tabs;
        public int tab;
        public Action<int> onTab;
        readonly List<RectInt> tabRects = new List<RectInt>();
        // khung bên phải thay cho túi đồ (tuỳ chọn): vẽ món đang chọn, vd xem thử quần áo
        public Action<Ui, RectInt, GridItem> side;
        public Func<string> purse; // chữ góc phải tựa thay cho số tiền (sạp lễ: số tem)
        // bán đồ trong túi ở mọi cửa hàng (bấm đồ trong khung túi, hoặc phím B): món nấu đủ giá, đồ khác 80%.
        // buyback = vựa thu mua: đồ vựa mua (cá, rau, phế liệu) trả đủ giá.
        public bool buyback;
        bool bagFocus;
        int bagSel;
        List<GridItem> sellList;
        const int BC = 8; // số ô mỗi hàng của khung túi

        internal void ShotTab(int i) => SetTab(i);
        internal void ShotSell(int i) { bagFocus = true; bagSel = i; } // chụp ảnh kiểm tra (Shot.cs: sell)
        internal void Select(Predicate<GridItem> f) { int i = items.FindIndex(f); if (i >= 0) sel = i; } // chụp ảnh kiểm tra

        List<GridItem> SellItems()
        {
            var l = new List<GridItem>();
            for (int i = 0; i < Bag.Defs.Length; i++)
            {
                if (Bag.n[i] <= 0) continue;
                var d = Bag.Defs[i];
                int k = i, p = Bag.Resale(i, buyback);
                l.Add(new GridItem
                {
                    icon = Icons.OfBag(d.id), name = d.name, count = Bag.n[i], price = p, off = p <= 0, verb = Lang.T("Bán"),
                    desc = p <= 0 ? Lang.T("Món này không ai mua lại.") : (d.sell > 0 && buyback ? Lang.T("Vựa mua đủ giá: ") : Lang.T("Bán lại 80% giá: ")) + Data.K(p)
                        + (d.kind == "spice" ? Lang.T(" một lần dùng") : Lang.T(" một cái")) + Lang.T(". Trong túi có ") + Bag.n[i] + ".",
                    many = p <= 0 ? null : (Func<int, string>)(q => Bag.SellAt(g, k, p, q)), most = () => Bag.n[k],
                });
            }
            if (Game.I != null) l.AddRange(Kitchen.SellDishItems(g));
            return GridItem.Stacks(l);
        }

        // isBag: chính là túi đồ (ô trống vẫn vẽ, không vẽ thêm khung túi bên phải)
        public GridShop(Game g, string title, string verb, Func<List<GridItem>> build, bool isBag = false)
        {
            this.g = g; this.title = title; this.verb = verb; this.build = build; this.isBag = isBag;
            items = build();
        }

        void Refresh()
        {
            items = build();
            sel = Mathf.Clamp(sel, 0, Mathf.Max(0, items.Count - 1));
        }

        public void Key(int n)
        {
            if (n >= 0 && n < items.Count) { sel = n; Sfx.Play("click"); }
            else if (n == -1 || n == -2) Do();
        }

        void Do()
        {
            if (bagFocus && sellList != null && bagSel < sellList.Count)
            {
                var si = sellList[bagSel];
                if (!si.Can) return;
                string se = Run(si);
                if (se != null) { g.ui.Toast(se); Sfx.Play("click", .6f, .7f); }
                Refresh();
                return;
            }
            if (sel >= items.Count || !items[sel].Can) return;
            string e = Run(items[sel]);
            if (e != null) { g.ui.Toast(e); Sfx.Play("click", .6f, .7f); }
            Refresh();
        }

        // ---------- mua bán nhiều cái một lần ----------
        readonly Qty qty = new Qty();
        string qtyOf;
        public void ShotQty(int q) { shotQty = q; } int shotQty; // chụp ảnh kiểm tra
        GridItem Now => bagFocus && sellList != null && bagSel < sellList.Count ? sellList[bagSel] : sel < items.Count ? items[sel] : null;
        string Run(GridItem it) { if (it.many == null) return it.act(); string e = it.many(qty.n); if (e == null) qty.n = 1; return e; }

        void Close() { g.ui.minigame = null; Sfx.Play("click"); }
        // điện thoại (Pad.cs): nút to dưới ngón cái phải làm thay nút Mua / Dùng / Bán ở giữa màn hình
        public bool IsBag => isBag;
        public string PadAct { get { var it = Now; return it != null && it.Can && !it.off ? it.verb ?? verb : null; } }

        void SetTab(int i)
        {
            if (tabs == null || i == tab) return;
            tab = i; sel = 0;
            onTab?.Invoke(i);
            Refresh();
            Sfx.Play("click");
        }

        static List<GridItem> BagItems()
        {
            var l = new List<GridItem>();
            for (int i = 0; i < Bag.Defs.Length; i++)
                if (Bag.n[i] > 0) l.Add(new GridItem { icon = Icons.OfBag(Bag.Defs[i].id), name = Bag.Defs[i].name, desc = Bag.Defs[i].desc, count = Bag.n[i] });
            if (Game.I != null) l.AddRange(Kitchen.DishItems(Game.I));
            return GridItem.Stacks(l);
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            var c = u.c;
            var mp = Inp.Mouse2;
            sellList = side == null && !isBag ? SellItems() : null;
            if (sellList == null || sellList.Count == 0) bagFocus = false;
            else bagSel = Mathf.Clamp(bagSel, 0, sellList.Count - 1);
            var nw = Now;
            string key = nw == null ? "" : nw.icon + nw.name + bagFocus;
            if (key != qtyOf) { qtyOf = key; qty.n = 1; }
            if (nw?.many != null) { if (shotQty > 0) qty.n = shotQty; qty.Update(nw.most(), dt, frames > 1); } else qty.Off();
            if (frames > 1 && sellList != null && sellList.Count > 0 && Inp.Down(K.B)) { bagFocus = !bagFocus; Sfx.Play("click"); }
            if (frames > 1 && bagFocus)
            {
                int bn = sellList.Count;
                if (Inp.Down(K.Right)) { bagSel = (bagSel + 1) % bn; Sfx.Play("click"); }
                if (Inp.Down(K.Left)) { bagSel = (bagSel + bn - 1) % bn; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { bagSel = Mathf.Min(bn - 1, bagSel + BC); Sfx.Play("click"); }
                if (Inp.Down(K.Up)) { bagSel = Mathf.Max(0, bagSel - BC); Sfx.Play("click"); }
                if (Inp.Down(K.Esc)) { Close(); return; }
                if (Inp.Click)
                {
                    if (btn.Contains(mp)) Do();
                    else if (closeBtn.Contains(mp)) { Close(); return; }
                    for (int j = 0; j < slotRects.Count && j < lastCells.Length; j++)
                        if (slotRects[j].Contains(mp) && lastCells[j] >= 0) { bagFocus = false; sel = lastCells[j]; Sfx.Play("click"); }
                }
            }
            else if (frames > 1)
            {
                int n = Mathf.Max(1, items.Count);
                if (Inp.Down(K.Right)) { sel = (sel + 1) % n; Sfx.Play("click"); }
                if (Inp.Down(K.Left)) { sel = (sel + n - 1) % n; Sfx.Play("click"); }
                // lên/xuống: sang hàng kế (hàng dưới ngắn hơn thì về món cuối); chỉ một hàng thì đi như trái/phải
                if (Inp.Down(K.Down)) { sel = n <= COLS ? (sel + 1) % n : sel + COLS < n ? sel + COLS : sel / COLS < (n - 1) / COLS ? n - 1 : sel % COLS; Sfx.Play("click"); }
                if (Inp.Down(K.Up)) { sel = n <= COLS ? (sel + n - 1) % n : sel - COLS >= 0 ? sel - COLS : Mathf.Min(n - 1, (n - 1) / COLS * COLS + sel); Sfx.Play("click"); }
                if (Inp.Down(K.Esc) || (isBag && Inp.Down(K.Q))) { Close(); return; }
                if (tabs != null && Inp.Down(K.Tab)) SetTab((tab + 1) % tabs.Length);
                if (Inp.Click)
                {
                    for (int i = 0; i < tabRects.Count; i++)
                        if (tabRects[i].Contains(mp)) SetTab(i);
                    for (int j = 0; j < slotRects.Count && j < lastCells.Length; j++)
                        if (slotRects[j].Contains(mp) && lastCells[j] >= 0) { if (sel != lastCells[j]) Sfx.Play("click"); sel = lastCells[j]; }
                    if (btn.Contains(mp)) Do();
                    else if (closeBtn.Contains(mp)) { Close(); return; }
                }
            }

            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 150));

            // ----- khung chính -----
            // ô: mỗi món một ô; túi đồ thì vẽ đủ Bag.slots ô, ô dấu chữ thập (mở rộng túi) nằm cuối cùng
            bool plus = isBag && items.Count > 0 && items[items.Count - 1].tag as string == "plus";
            int real = plus ? items.Count - 1 : items.Count;
            int slots = isBag ? Mathf.Max(Bag.slots, real) + (plus ? 1 : 0) : items.Count;
            var cellItem = new int[slots];
            for (int j = 0; j < slots; j++) cellItem[j] = j < real ? j : -1;
            if (plus) cellItem[slots - 1] = items.Count - 1;
            int rows = Mathf.Max(1, (slots + COLS - 1) / COLS), step = isBag ? SLOT : SLOT + 12;
            int th = tabs != null ? 24 : 0;
            int px = isBag ? 160 : 24, py = 34, pw = COLS * SLOT + 24 + 8, ph = 32 + th + rows * step + 4 + 86 + 36;
            if (py + ph > Ui.SH - 8) py = Mathf.Max(4, (Ui.SH - ph) / 2); // bảng cao (shop quần áo có thêm bộ mùa lễ) thì kéo lên
            Wood(c, px, py, pw, ph);
            c.TextOutlined(u.F12, title, px + 12, py + 6, Pal.White, 0);
            c.TextOutlined(u.F10, purse != null ? purse() : Data.K(g.money), px + pw - 12, py + 7, Pal.WallYLight, 2);
            c.Fill(px + 8, py + 24, pw - 16, 1, WDark);

            tabRects.Clear();
            if (tabs != null)
            {
                int tx = px + 12;
                for (int i = 0; i < tabs.Length; i++)
                {
                    int tw = u.F10.Width(tabs[i]) + 18;
                    var r = new RectInt(tx, py + 30, tw, 20);
                    tabRects.Add(r);
                    WoodBtn(c, r, i == tab || r.Contains(mp));
                    c.Text(u.F10, tabs[i], r.x + tw / 2, r.y + 2, i == tab ? Pal.WallYLight : Pal.White, 1);
                    tx += tw + 4;
                }
            }
            int gx = px + 16, gy = py + 32 + th;
            slotRects.Clear();
            lastCells = cellItem;
            for (int j = 0; j < slots; j++)
            {
                int sx = gx + j % COLS * SLOT, sy = gy + j / COLS * step;
                var r = new RectInt(sx, sy, SLOT - 2, SLOT - 2);
                slotRects.Add(r);
                int i = cellItem[j];
                bool on = i >= 0, hv = r.Contains(mp);
                Slot(c, r, hv && on);
                if (i == sel && on && !bagFocus) Frame(c, r, Pal.WallYLight);
                if (!on) continue;
                var it = items[i];
                Icons.Draw(u, it.icon, it.name, r.x + 3, r.y + 3);
                if (it.off) c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Pal.A(WOut, 150));
                if (it.count > 1) c.TextOutlined(u.F10, it.count.ToString(), r.xMax - 3, r.yMax - 14, Pal.White, 2);
                if (it.moc) Le.Stamp(c, r.xMax - 15, r.yMax - 15, true);
                if (it.price >= 0) c.TextOutlined(u.F10, Data.K(it.price), r.x + r.width / 2, r.yMax + 0, it.off || it.price > g.money ? Pal.RedLight : Pal.White, 1);
                else if (it.under != null) c.TextOutlined(u.F10, it.under, r.x + r.width / 2, r.yMax, it.off ? Cream : Pal.WallYLight, 1);
            }

            // ----- món đang chọn -----
            int dy = gy + rows * step + 4;
            c.Fill(px + 8, dy, pw - 16, 1, WDark);
            btn = closeBtn = new RectInt(-99, -99, 0, 0);
            if (items.Count == 0 && !bagFocus)
                c.Text(u.F10, isBag ? Lang.T("Túi trống. Mua đồ ở quán, xe đẩy, tạp hóa, cây xăng.") : Lang.T("Hết hàng rồi."), px + 14, dy + 8, Cream);
            else
            {
                var it = bagFocus ? sellList[bagSel] : items[sel];
                bool multi = it.many != null && !it.off;
                c.TextOutlined(u.F12, u.Fit(u.F12, it.name, pw - 28 - (multi ? Qty.W + 6 : 0)), px + 14, dy + 6, Pal.White, 0);
                if (multi) qty.Draw(u, px + pw - 14 - Qty.W, dy + 4, mp); else qty.Off();
                var lines = Wrap(u.F10, it.desc ?? "", pw - 28);
                for (int i = 0; i < lines.Count && i < 3; i++) c.TextOutlined(u.F10, lines[i], px + 14, dy + 24 + i * 13, Cream, 0);
                if (it.Can)
                {
                    int q = multi ? qty.n : 1;
                    string s = (it.verb ?? verb) + (q > 1 ? " " + q : "") + (it.price > 0 ? " · " + Data.K(it.price * q) : "");
                    int bw = Mathf.Max(90, u.F10.Width(s) + 24);
                    btn = new RectInt(px + pw - 14 - bw, py + ph - 32, bw, 22);
                    bool hv = btn.Contains(mp);
                    if (it.off) WoodBtn(c, btn, false);
                    else u.Nine("button", btn.x, btn.y, btn.width, btn.height);
                    c.Text(u.F10, s, btn.x + bw / 2, btn.y + 3, it.off ? Pal.Concrete : hv ? Pal.WallYLight : Pal.White, 1);
                }
            }
            closeBtn = new RectInt(px + 14, py + ph - 32, 70, 22);
            bool ch = closeBtn.Contains(mp);
            WoodBtn(c, closeBtn, ch);
            c.Text(u.F10, Lang.T("Đóng"), closeBtn.x + 35, closeBtn.y + 3, Pal.White, 1);

            if (side != null)
            {
                int sx = px + pw + 10;
                var r = new RectInt(sx, py, Ui.SW - 24 - sx, ph);
                Wood(c, r.x, r.y, r.width, r.height);
                side(u, r, items.Count > 0 ? items[sel] : null);
            }
            else if (!isBag) DrawBag(u, px + pw + 10, py, mp);
        }

        // khung túi đồ bên phải: 8 ô, 6 ô một hàng
        void DrawBag(Ui u, int x, int y, Vector2Int mp)
        {
            var c = u.c;
            var bag = sellList ?? BagItems();
            int w = Ui.SW - 24 - x;
            bool plus = Bag.slots < Bag.MAX_SLOTS;
            int cells = Bag.slots + (plus ? 1 : 0), brows = (cells + BC - 1) / BC;
            int bh = 32 + brows * 38 + 24;
            Wood(c, x, y, w, bh);
            c.TextOutlined(u.F12, Lang.T("Túi đồ"), x + 12, y + 6, Pal.White, 0);
            c.Fill(x + 8, y + 24, w - 16, 1, WDark);
            int s = 38, gx = x + (w - BC * s) / 2 + 1, gy = y + 32;
            string tip = null;
            for (int i = 0; i < cells; i++)
            {
                var r = new RectInt(gx + i % BC * s, gy + i / BC * s, s - 2, s - 2);
                if (plus && i == cells - 1) // ô dấu chữ thập: click là mở rộng túi
                {
                    bool hv = r.Contains(mp);
                    Slot(c, r, hv);
                    Icons.Draw(u, "#plus", null, r.x + 2, r.y + 2);
                    if (hv) tip = Lang.T("Mở rộng túi +") + Bag.ExpandBy + Lang.T(" ô: ") + Data.K(Bag.ExpandPrice);
                    if (hv && Inp.Click && frames > 1) { string e = Bag.Expand(g); if (e != null) g.ui.Toast(e); }
                    continue;
                }
                bool hvb = i < bag.Count && r.Contains(mp);
                Slot(c, r, hvb);
                if (i >= bag.Count) continue;
                Icons.Draw(u, bag[i].icon, bag[i].name, r.x + 2, r.y + 2);
                if (bag[i].off) c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, Pal.A(WOut, 120));
                if (bag[i].count > 1) c.TextOutlined(u.F10, bag[i].count.ToString(), r.xMax - 3, r.yMax - 14, Pal.White, 2);
                if (bagFocus && i == bagSel) Frame(c, r, Pal.WallYLight);
                if (hvb) tip = bag[i].name + " x" + bag[i].count + (bag[i].price > 0 ? Lang.T(" · bán ") + Data.K(bag[i].price) : "");
                if (hvb && Inp.Click && frames > 1 && sellList != null) { bagFocus = true; bagSel = i; Sfx.Play("click"); }
            }
            c.TextOutlined(u.F10, tip ?? Bag.Used + "/" + Bag.slots + Lang.T(" ô") + (sellList == null || sellList.Count == 0 ? "" : bagFocus ? Lang.T(" · B: về hàng của tiệm") : Lang.T(" · bấm đồ (hoặc B) để bán")), x + 12, y + bh - 22, Cream, 0);

            // độ no, sức khỏe ngay dưới để biết có nên ăn không
            int ny = y + bh + 8;
            Wood(c, x, ny, w, 52);
            c.TextOutlined(u.F10, Lang.T("Độ no"), x + 12, ny + 8, Pal.White, 0);
            c.TextOutlined(u.F10, Lang.T("Sức khỏe"), x + 12, ny + 26, Pal.White, 0);
            MiniBar(c, x + 80, ny + 12, w - 130, Needs.full / 100f, Pal.Orange);
            MiniBar(c, x + 80, ny + 30, w - 130, Needs.hp / 100f, Pal.Teal);
            c.TextOutlined(u.F10, Mathf.RoundToInt(Needs.full).ToString(), x + w - 12, ny + 8, Pal.White, 2);
            c.TextOutlined(u.F10, Mathf.RoundToInt(Needs.hp).ToString(), x + w - 12, ny + 26, Pal.White, 2);
        }

        // màu gỗ cam (mẫu art/work/mock/bag-mock.png, art/src/make_bag_ui.py): viền, gỗ, mép sáng/tối, rãnh;
        // ô đỏ mận lõm trong khung gỗ nhỏ có vân sáng
        static readonly Color32 WOut = new Color32(0x4a, 0x1c, 0x24, 255), WBase = new Color32(0xc9, 0x7b, 0x4c, 255),
            WLight = new Color32(0xe3, 0x9a, 0x62, 255), WDark = new Color32(0xa3, 0x5a, 0x37, 255),
            WRim = new Color32(0xb5, 0x68, 0x3f, 255), WRimHi = new Color32(0xf0, 0xb2, 0x7a, 255),
            WSlot = new Color32(0x8c, 0x3d, 0x48, 255), WSlotD = new Color32(0x6c, 0x28, 0x34, 255), WSlotL = new Color32(0x9e, 0x4a, 0x55, 255),
            Cream = new Color32(255, 238, 212, 255);
        static readonly Color32 WFrame = WRim, WFrameHi = WLight, WFrameLo = WDark;

        // tấm bảng gỗ trơn: viền tối bo góc 1 px, mép trên sáng, mép dưới tối, một đường rãnh chạy quanh bên trong
        public static void Wood(Canvas32 c, int x, int y, int w, int h)
        {
            c.Fill(x + 2, y + 2, w, h, Pal.A(Pal.Outline, 120));          // bóng đổ dưới-phải
            c.Fill(x + 1, y, w - 2, h, WOut); c.Fill(x, y + 1, w, h - 2, WOut);
            c.Fill(x + 1, y + 1, w - 2, h - 2, WBase);
            c.Fill(x + 2, y + 1, w - 4, 2, WLight);
            c.Fill(x + 1, y + h - 3, w - 2, 2, WDark);
            // rãnh trong (cách mép 4 px)
            c.Fill(x + 4, y + 4, w - 8, 1, WDark); c.Fill(x + 4, y + h - 5, w - 8, 1, WDark);
            c.Fill(x + 4, y + 4, 1, h - 8, WDark); c.Fill(x + w - 5, y + 4, 1, h - 8, WDark);
        }

        // ô đựng đồ: khung gỗ nhỏ (vân sáng ở cạnh trên) ôm lòng ô đỏ mận lõm (bóng trên-trái, gờ sáng đáy)
        /// <summary>đường rãnh ngang trên bảng gỗ</summary>
        public static void Line(Canvas32 c, int x, int y, int w) => c.Fill(x, y, w, 1, WDark);
        public static void Slot(Canvas32 c, RectInt r, bool hv)
        {
            int x = r.x, y = r.y, w = r.width, h = r.height;
            c.Fill(x, y, w, h, WOut);
            c.Fill(x + 1, y + 1, w - 2, h - 2, WRim);
            for (int k = 4; k < w - 5; k += 6) c.Fill(x + k, y + 1, 3, 1, WRimHi);
            c.Fill(x + 1, y + h - 2, w - 2, 1, WDark);
            c.Fill(x + 3, y + 3, w - 6, h - 6, WOut);
            c.Fill(x + 4, y + 4, w - 8, h - 8, WSlot);
            c.Fill(x + 4, y + 4, w - 8, 2, WSlotD); c.Fill(x + 4, y + 4, 2, h - 8, WSlotD);
            c.Fill(x + 6, y + h - 6, w - 12, 1, WSlotL);
            if (hv) { c.Fill(x, y, w, 1, Pal.WallYLight); c.Fill(x, y + h - 1, w, 1, Pal.WallYLight); c.Fill(x, y, 1, h, Pal.WallYLight); c.Fill(x + w - 1, y, 1, h, Pal.WallYLight); }
        }

        // nút gỗ nổi: viền tối, mặt gỗ, mép trên sáng, đáy tối dày
        public static void WoodBtn(Canvas32 c, RectInt r, bool hv)
        {
            c.Fill(r.x + 1, r.y, r.width - 2, r.height, WOut); c.Fill(r.x, r.y + 1, r.width, r.height - 2, WOut);
            c.Fill(r.x + 1, r.y + 1, r.width - 2, r.height - 2, hv ? WLight : WBase);
            c.Fill(r.x + 2, r.y + 1, r.width - 4, 1, hv ? Pal.WallYLight : WLight);
            c.Fill(r.x + 1, r.yMax - 3, r.width - 2, 2, WDark);
        }

        static void MiniBar(Canvas32 c, int x, int y, int w, float f, Color32 col) => Ui.Pill(c, x, y - 1, w, Ui.PILL_H, f, col);

        static void Frame(Canvas32 c, RectInt r, Color32 col)
        {
            c.Fill(r.x - 1, r.y - 1, r.width + 2, 2, col); c.Fill(r.x - 1, r.yMax - 1, r.width + 2, 2, col);
            c.Fill(r.x - 1, r.y - 1, 2, r.height + 2, col); c.Fill(r.xMax - 1, r.y - 1, 2, r.height + 2, col);
        }

        static List<string> Wrap(PFont f, string s, int w)
        {
            var res = new List<string>();
            string line = "";
            foreach (var word in s.Split(' '))
            {
                string t = line.Length == 0 ? word : line + " " + word;
                if (f.Width(t) > w && line.Length > 0) { res.Add(line); line = word; }
                else line = t;
            }
            if (line.Length > 0) res.Add(line);
            return res;
        }

        // ----- các màn dùng khung này -----
        public static void OpenBag(Game g)
        {
            g.ui.minigame = new GridShop(g, Lang.T("Túi đồ"), Lang.T("Dùng"), () =>
            {
                var l = new List<GridItem>();
                for (int i = 0; i < Bag.Defs.Length; i++)
                {
                    if (Bag.n[i] == 0) continue;
                    int k = i;
                    var d = Bag.Defs[i];
                    l.Add(new GridItem { icon = Icons.OfBag(d.id), name = d.name, desc = d.desc + (d.kind == "spice" ? Lang.T(" · còn ") + Bag.n[i] + Lang.T(" lần") : ""), count = Bag.n[i],
                        act = d.kind != null && d.id != "migoi" ? null : (Func<string>)(() => { Bag.Use(g, k); return null; }) });
                }
                l.AddRange(Kitchen.DishItems(g));
                l = GridItem.Stacks(l);
                if (Bag.slots < Bag.MAX_SLOTS) l.Add(PlusItem(g));
                return l;
            }, true);
        }

        // ô dấu chữ thập: trả tiền mở rộng túi thêm 5 ô (tối đa 30), giá tăng dần
        public static GridItem PlusItem(Game g) => new GridItem
        {
            icon = "#plus", name = Lang.T("Mở rộng túi"), tag = "plus", verb = Lang.T("Mở rộng"), price = Bag.ExpandPrice,
            desc = Lang.T("Túi đang có ") + Bag.slots + Lang.T(" ô. Thêm ") + Bag.ExpandBy + Lang.T(" ô nữa (tối đa ") + Bag.MAX_SLOTS + Lang.T("). Mỗi lần mở rộng giá cao hơn."),
            act = () => Bag.Expand(g),
        };
    }
}
