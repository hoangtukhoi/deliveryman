// Ăn uống, nhà thuốc, tạp hóa (PLAN_DOISONG.md mục 4–6) và các điểm ghé được trên bản đồ.
// Thực đơn đọc từ data/food.json (export_unity.py chép sang Resources/Data).
// Dừng xe gần cửa: hiện nút nhỏ trên đầu chỗ đó, click vào (hoặc phím E) để vào.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class FoodItem
    {
        public string name, buff, take, cure, icon;
        public int furn; // 1 thùng xốp, 2 tủ lạnh: chở về phòng trọ (Kitchen.boxLv)
        public int price;
        public float full, hp;
        public bool onceDay;
    }

    public class FoodPlace
    {
        public string id, name;
        public float open, close;
        public readonly List<FoodItem> menu = new List<FoodItem>();
        public bool IsOpen(float h) { h %= 24; return h >= open && h < close; }
        public bool Meds => id == "med";
    }

    // một chỗ ghé được trên bản đồ
    public class Stop
    {
        public string kind;   // "food", "gas", "home"
        public FoodPlace place;
        public string id;     // kind "spot": mã toà nhà (Spots.cs); kind "friend": mã khách quen
        public string name;   // tên hiện trên bản đồ điện thoại
        public Vector2 pos;   // chỗ đứng (cửa)
        public float labelY;  // đặt nhãn cao bao nhiêu (toạ độ bản đồ)
        public string verb;   // chữ nút riêng (Góp xóm)
        public string Verb => verb != null ? verb : kind == "spot" ? Spots.Verb(id) : kind == "fest" ? Lang.T("Xem sạp") : kind == "fair" ? (id == "prize" ? Lang.T("Đổi vé") : Lang.T("Chơi")) : kind == "friend" ? Lang.T("Ghé thăm") : kind == "race" ? Lang.T("Đua") : kind == "metro" ? Lang.T("Đi tàu điện") : kind == "cat" ? Lang.T("Ghé mèo") : kind == "shell" ? Lang.T("Lượm") : kind == "vend" ? Lang.T("Mua nước 12k") : kind == "gacha" ? Gacha.Verb : kind == "bench" ? Lang.T("Ngồi nghỉ") : kind == "m6" ? DoiMa.Verb(id) : kind == "m7" ? HoTrang.Verb(id) : kind == "m8" ? PhoNoel.Verb(id) : kind == "fish" ? Lang.T("Câu cá") : kind == "hap" ? Lang.T("Ghé xem") : kind == "soon" ? Lang.T("Xem") : kind == "gas" ? Lang.T("Đổ xăng") : kind == "home" ? Lang.T("Về nhà") : kind == "market" ? Lang.T("Đi chợ") : place.Meds ? Lang.T("Mua thuốc") : place.id == "parcel" ? Lang.T("Vào tạp hóa") : place.id.StartsWith("cart") ? Lang.T("Mua") : Lang.T("Vào quán");
    }

    public static class Food
    {
        public const float RANGE = 34;      // đứng cách cửa bao nhiêu px thì ghé được
        public const float EAT_MIN = 20;    // ăn ở quán mất bao nhiêu phút game

        public static readonly Dictionary<string, FoodPlace> places = new Dictionary<string, FoodPlace>();
        public static readonly List<Stop> stops = new List<Stop>();
        public static RectInt tagRect;      // nút đang hiện trên màn hình (Ui đặt)
        public static Stop tagStop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { places.Clear(); stops.Clear(); tagStop = null; }

        public static void Init(World w)
        {
            places.Clear(); stops.Clear(); tagStop = null;
            var ta = Resources.Load<TextAsset>("Data/food");
            if (ta == null) { Debug.LogWarning(Lang.T("Thiếu Resources/Data/food.json")); return; }
            var root = Lang.Json(ta.text);
            var ps = MiniJson.D(root, "places");
            if (ps == null) return;
            foreach (var kv in ps)
            {
                var d = kv.Value as Dictionary<string, object>;
                var p = new FoodPlace { id = kv.Key, name = MiniJson.S(d, "name", kv.Key), open = (float)MiniJson.N(d, "open", 0), close = (float)MiniJson.N(d, "close", 24) };
                foreach (var o in MiniJson.L(d, "menu") ?? new List<object>())
                {
                    if (Web.NoItem(MiniJson.S(o, "take"))) continue;
                    p.menu.Add(new FoodItem
                    {
                        name = MiniJson.S(o, "name", "?"), price = (int)MiniJson.N(o, "price"), full = (float)MiniJson.N(o, "full"), hp = (float)MiniJson.N(o, "hp"),
                        buff = MiniJson.S(o, "buff"), take = MiniJson.S(o, "take"), icon = MiniJson.S(o, "icon"), cure = MiniJson.S(o, "cure"), onceDay = MiniJson.B(o, "once_day"), furn = (int)MiniJson.N(o, "furn"),
                    });
                }
                places[p.id] = p;
            }

            foreach (var it in Data.Items)
                if (it.lot != null && places.TryGetValue(it.id, out var fp)) Add("food", fp, it.lot);
            if (w.named.TryGetValue("cafe_song_ao", out var cafe) && places.TryGetValue("cafe", out var cp)) Add("food", cp, cafe);
            // thị trấn Hội Phố
            if (w.named.TryGetValue("cafe_hoi_pho", out var cafe2) && places.TryGetValue("cafe", out var cp2)) Add("food", cp2, cafe2);
            if (w.named.TryGetValue("quan_hoi_pho", out var quan) && places.TryGetValue("com", out var qp)) Add("food", qp, quan);
            if (w.named.TryGetValue("gara_hoi_pho", out var gara)) Add("garage", null, gara);
            if (w.named.TryGetValue("shop_quan_ao", out var qa)) Add("clothes", null, qa);
            if (w.named.TryGetValue("shop_gia_dung", out var gd)) Add("household", null, gd);
            if (w.named.TryGetValue("tiem_dung_cu", out var dc)) Add("tools", null, dc);
            if (w.named.TryGetValue("vua_thu_mua", out var vt)) Add("buyback", null, vt);
            if (w.riverPoint.x > 0) stops.Add(new Stop { kind = "river", name = Lang.T("Bãi Sông Lau"), pos = w.riverPoint, labelY = w.riverPoint.y - 40 });
            foreach (var (name, pos) in w.carts)
                if (places.TryGetValue(name, out var cart)) stops.Add(new Stop { kind = "food", place = cart, name = cart.name, pos = pos + new Vector2(0, 10), labelY = pos.y - 34 });
            stops.Add(new Stop { kind = "gas", name = Lang.T("Cây xăng"), pos = w.gasPoint, labelY = (w.gasBlock.oy + 2) * World.T - 14 });
            if (w.home != null) Add("home", null, w.home);
            if (w.rent != null) Add("rent", null, w.rent);
            if (w.named.TryGetValue("cho_ba_chieu", out var mk)) Add("market", null, mk);
            foreach (var id in new[] { "tiem_thuoc_bac", "cafe_bo_song", "kem_oc_que" }) // thực đơn riêng trong food.json
                if (w.named.TryGetValue(id, out var fl) && places.TryGetValue(id, out var fpl)) Add("food", fpl, fl);
            foreach (var id in Spots.Ids)
                if (w.named.TryGetValue(id, out var sl)) { Add("spot", null, sl); stops[stops.Count - 1].id = id; }
            if (Game.I != null && Game.I.story != null && !Game.I.challenge)
                foreach (var f in Friends.All)
                {
                    var h = f.Known ? Friends.House(f) : null;
                    if (h == null || h == w.home || h == w.rent) continue;
                    Add("friend", null, h);
                    stops[stops.Count - 1].id = f.key; stops[stops.Count - 1].name = Lang.T("Nhà ") + f.name;
                }
            // toà nhà có tên mà chưa làm chức năng (tháp đồng hồ, tiệm thuốc bắc...): vẫn có mũi tên, bấm vào thì nhân vật nói chờ cập nhật
            foreach (var l in w.lots)
            {
                if (l.place == null || l == w.home || l == w.rent) continue;
                bool has = false;
                foreach (var s in stops) if (Vector2.Distance(s.pos, l.door) < 2) { has = true; break; }
                if (!has) Add("soon", null, l);
            }
            Race.AddStop(w);
            Metro.AddStop(w);
            Cats.AddStops();
            Shells.AddStops(); // vỏ sò ở Biển Hạnh Phúc
            Vending.AddStop(); // máy bán nước ga Sao Mai
            Gacha.AddStop(); // máy trứng nhựa ga Sao Mai
            Bench.AddStop(); // ghế đá công viên
            Xom.AddStops(); // bảng góp xóm và mấy món đã xong trong công viên
            DoiMa.AddStops();
            HoTrang.AddStops();
            WorldFish.AddStops(w); // chỗ câu cá ngoài phố (Fishing.cs)
            PhoNoel.AddStops();
            Season.AddStops(w); // sạp lễ, hội chợ đêm ở công viên thị trấn
        }

        static void Add(string kind, FoodPlace p, Lot l) =>
            stops.Add(new Stop { kind = kind, place = p, name = l.place ?? p?.name, pos = l.door, labelY = l.bottom - Art.Tex("buildings/" + l.shell).height - 26 });

        // chỗ ghé gần nhất quanh xe (null nếu không có)
        public static Stop Near(Game g)
        {
            Stop best = null;
            float bd = RANGE;
            var pp = new Vector2(g.P.x, g.P.y);
            foreach (var s in stops)
            {
                if (s.kind == "home" || s.kind == "river") continue; // về nhà, xuống bãi sông: chạy thẳng vào, không cần nút
                if (s.kind == "gas") { if (g.world.TileAt(g.P.x, g.P.y) == World.GS) return s; continue; }
                float d = Vector2.Distance(pp, s.pos);
                if (s.kind == "m6" && s.id == "snap") d *= .3f; // ma đang hiện: đứng xa vẫn chụp được
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public static void Enter(Game g, Stop s)
        {
            if (Mathf.Abs(g.P.sp) > 15) { g.ui.Toast(Lang.T("Dừng xe lại đã")); return; }
            if (Season.Closed(s)) { g.ui.Toast((s.name ?? "") + Lang.T(" nghỉ Tết, mùng Hai mở lại")); return; }
            if (s.kind == "fish") { WorldFish.Start(g, s.id); return; }
            if (s.kind == "fest") { Season.Stall(g); return; }
            if (s.kind == "fair") { Fair.Enter(g, s.id); return; }
            if (s.kind == "treo") { Treo.Vao(g, s.id); return; }
            if (s.kind == "lam") { Lam.Enter(g); return; }
            if (s.kind == "khu") { LeKhu.Vao(g, s.id); return; }
            if (s.kind == "race") { Race.Booth(g); return; }
            if (s.kind == "metro") { Metro.Enter(g); return; }
            if (s.kind == "cat") { Cats.Enter(g, s.id); return; }
            if (s.kind == "shell") { Shells.Pick(g, s.id); return; }
            if (s.kind == "vend") { Vending.Buy(g); return; }
            if (s.kind == "gacha") { Gacha.Use(g); return; }
            if (s.kind == "bench") { Bench.Sit(g); return; }
            if (s.kind == "xom") { Xom.Use(g, s.id); return; }
            if (s.kind == "m6") { DoiMa.Poke(g, s.id); return; }
            if (s.kind == "m7") { HoTrang.Poke(g, s.id); return; }
            if (s.kind == "m8") { PhoNoel.Poke(g, s.id); return; }
            if (s.kind == "hap") { Happenings.Enter(g, s.id); return; }
            if (s.kind == "gas") g.GasStation();
            else if (s.kind == "home") g.EnterHome();
            else if (s.kind == "market") Kitchen.Market(g);
            else if (s.kind == "rent") g.RentRoom();
            else if (s.kind == "garage") Town.Garage(g);
            else if (s.kind == "clothes") Town.Clothes(g);
            else if (s.kind == "household") Town.Household(g);
            else if (s.kind == "tools") SongLau.ToolShop(g);
            else if (s.kind == "buyback") SongLau.Buyback(g);
            else if (s.kind == "river") g.EnterRiver();
            else if (s.kind == "spot") Spots.Enter(g, s.id);
            else if (s.kind == "friend") Friends.Visit(g, s.id);
            else if (s.kind == "soon") g.ui.Say(() => new Vector2(g.P.x, g.P.y - 30), Lang.T("Chờ cập nhật nha bạn"));
            else Menu(g, s.place);
        }

        public static string BuffName(string b) => b == "am" ? Lang.T("ấm bụng") : b == "nolau" ? Lang.T("no lâu") : b == "tinh" ? Lang.T("tỉnh táo") : b == "vui" ? Lang.T("vui vẻ") : b == "sung" ? Lang.T("sung sức") : null;

        static string Desc(FoodItem f)
        {
            var parts = new List<string>();
            if (f.full > 0) parts.Add("+" + Mathf.RoundToInt(f.full) + Lang.T(" no"));
            if (f.hp > 0) parts.Add("+" + Mathf.RoundToInt(f.hp) + Lang.T(" sức khỏe"));
            if (f.cure == "stomach") parts.Add(Lang.T("khỏi đau bụng"));
            if (f.cure == "cold") parts.Add(Lang.T("khỏi cảm"));
            if (f.take != null)
            {
                var bd = System.Array.Find(Bag.Defs, d => d.id == f.take);
                if (f.full <= 0 && bd != null) return bd.desc + Lang.T(", bỏ túi");
                parts.Add(Lang.T("bỏ túi"));
            }
            if (f.furn > 0) return Kitchen.FurnDesc(f.furn);
            string b = f.buff == "am" ? Lang.T("ấm bụng") : f.buff == "nolau" ? Lang.T("no lâu") : f.buff == "tinh" ? Lang.T("tỉnh táo") : f.buff == "vui" ? Lang.T("vui vẻ") : f.buff == "sung" ? Lang.T("sung sức") : null;
            if (b != null) parts.Add(b);
            return string.Join(", ", parts);
        }

        public static void Menu(Game g, FoodPlace p)
        {
            float h = g.Hour;
            if (!p.IsOpen(h))
            {
                g.ui.Toast(p.name + Lang.T(" đang đóng cửa (mở ") + p.open + "h–" + p.close + "h)");
                return;
            }
            g.ui.minigame = new GridShop(g, p.name, p.Meds ? Lang.T("Mua uống") : Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                foreach (var f in p.menu)
                {
                    if (f.furn > 0) continue; // thùng xốp, tủ lạnh: giờ bán ở Đồ gia dụng Nhà Vui (thị trấn)
                    var ff = f;
                    bool used = f.onceDay && Needs.vitaminDay == g.day || f.furn > 0 && Kitchen.boxLv >= f.furn;
                    l.Add(new GridItem { icon = f.icon, name = f.name, desc = Desc(f) + (used ? (f.furn > 0 ? Lang.T(" · phòng có rồi") : Lang.T(" · hôm nay uống rồi")) : ""), price = f.price, off = used, act = () => Buy(g, p, ff) });
                    int bi = f.take != null ? Bag.Find(f.take) : -1;
                    if (bi >= 0)
                    {
                        var it = l[l.Count - 1];
                        it.many = q => Buy(g, p, ff, q); it.most = () => Bag.MaxBuy(g, bi, ff.price);
                        if (Bag.n[bi] > 0) it.desc += Lang.T(" · trong túi có ") + Bag.n[bi];
                        if (Cats.IsFood(f.take) && Cats.Adopted > 0) it.desc += Lang.T(" · nhà có ") + Cats.Adopted + Lang.T(" con, mỗi ngày hết ") + Cats.Adopted + Lang.T(" phần");
                    }
                }
                return l;
            });
        }

        // trả về lỗi, null nếu mua được
        static string Buy(Game g, FoodPlace p, FoodItem f, int q = 1)
        {
            if (g.money < f.price * q) return Lang.T("Không đủ tiền");
            if (f.furn > 0)
            {
                if (Kitchen.boxLv >= f.furn) return Lang.T("Phòng có rồi");
                g.money -= f.price; g.dayS.food += f.price; Kitchen.boxLv = f.furn;
                Sfx.Play("cash");
                g.ui.Toast(Lang.T("Đã chở ") + f.name.ToLower() + Lang.T(" về phòng trọ"));
                return null;
            }
            if (f.take != null)
            {
                int bi = System.Array.FindIndex(Bag.Defs, d => d.id == f.take);
                if (bi < 0) return Lang.T("Lỗi dữ liệu: không có món ") + f.take;
                string e = Bag.BuyAt(g, bi, f.price, q);
                if (e != null) return e;
                g.dayS.food += f.price * q;
                g.ui.Toast(Lang.T("Bỏ túi ") + (q > 1 ? q + " " : "") + f.name.Replace(Lang.T(" (mang theo)"), "").ToLower());
                return null;
            }
            if (f.onceDay && Needs.vitaminDay == g.day) return Lang.T("Hôm nay uống rồi");
            if (f.full > 0)
            {
                string e = Needs.Eat(f.full, f.hp, f.buff);
                if (e != null) return e;
            }
            else { Needs.Heal(f.hp); Needs.Buff(f.buff); }
            if (f.cure == "stomach") Needs.stomach = 0;
            if (f.cure == "cold") Needs.cold = 0;
            if (f.onceDay) Needs.vitaminDay = g.day;
            g.money -= f.price;
            if (p.Meds) g.dayS.med += f.price; else g.dayS.food += f.price;
            Sfx.Play("cash");
            if (p.Meds) g.ui.Toast(Lang.T("Uống ") + f.name.ToLower() + Lang.T(". Sức khỏe ") + Mathf.RoundToInt(Needs.hp));
            else
            {
                if (f.full >= 20) g.Skip(EAT_MIN);
                g.ui.Toast(Lang.T("Ăn ") + f.name.ToLower() + Lang.T(". Độ no ") + Mathf.RoundToInt(Needs.full));
            }
            return null;
        }
    }
}
