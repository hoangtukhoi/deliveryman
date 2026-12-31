// Shop nâng cấp (mở ở màn tổng kết cuối ngày) và lưu/tải game.
// Mỗi món có vài cấp; hệ số của từng cấp được Player / Orders đọc qua các thuộc tính của Upgrades.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class UpDef
    {
        public string id, name;
        public string[] lvName; // tên mỗi cấp (cấp 0 = chưa mua)
        public int[] price;     // giá lên cấp 1, 2, ...
        public string[] desc;   // mô tả hiệu quả khi lên cấp tương ứng
    }

    public static class Upgrades
    {
        public static List<UpDef> Defs => _Defs.V;
        static readonly Tr<List<UpDef>> _Defs = new Tr<List<UpDef>>(() => new List<UpDef>
        {
            new UpDef { id = "bike", name = Lang.T("Xe máy"),
                lvName = new[] { Lang.T("Wave cũ"), Lang.T("Wave đời mới"), "Exciter", Lang.T("Xe điện") },
                price = new[] { 1500000, 4000000, 7000000 },
                desc = new[] { Lang.T("+12% tốc độ"), Lang.T("+25% tốc độ"), Lang.T("+30% tốc độ, đỡ hao hơn xe xăng 60%") } },
            new UpDef { id = "rack", name = Lang.T("Giá chống đổ"),
                lvName = new[] { Lang.T("Không có"), Lang.T("Giá thường"), Lang.T("Giá lò xo") },
                price = new[] { 300000, 900000 },
                desc = new[] { Lang.T("thắng gấp đổ ít hơn 40%"), Lang.T("thắng gấp đổ ít hơn 65%") } },
            new UpDef { id = "shock", name = Lang.T("Phuộc xe"),
                lvName = new[] { Lang.T("Phuộc zin"), Lang.T("Phuộc êm") },
                price = new[] { 450000 },
                desc = new[] { Lang.T("ổ gà, va chạm hư hàng -45%") } },
            new UpDef { id = "box", name = Lang.T("Thùng giữ nhiệt"),
                lvName = new[] { Lang.T("Không có"), Lang.T("Thùng giữ nhiệt") },
                price = new[] { 400000 },
                desc = new[] { Lang.T("đồ nóng nguội chậm gấp 3") } },
            new UpDef { id = "tank", name = Lang.T("Bình xăng"),
                lvName = new[] { Lang.T("Bình zin"), Lang.T("Bình tiết kiệm") },
                price = new[] { 500000 },
                desc = new[] { Lang.T("hao xăng ít hơn 25%") } },
            new UpDef { id = "tarp", name = Lang.T("Bạt trùm thùng"),
                lvName = new[] { Lang.T("Không có"), Lang.T("Bạt + áo mưa") },
                price = new[] { 250000 },
                desc = new[] { Lang.T("hàng không bị ướt khi mưa") } },
            // thêm mới ở cuối để bản lưu cũ vẫn đúng thứ tự
            new UpDef { id = "phone", name = Lang.T("Điện thoại"),
                lvName = new[] { Lang.T("Điện thoại cùi"), Lang.T("Điện thoại xịn") },
                price = new[] { 1200000 },
                desc = new[] { Lang.T("nhận 3 đơn cùng lúc") } },
            new UpDef { id = "light", name = Lang.T("Đèn pha"),
                lvName = new[] { Lang.T("Đèn zin"), Lang.T("Đèn LED") },
                price = new[] { 350000 },
                desc = new[] { Lang.T("chạy đêm thấy xa gấp rưỡi") } },
        });

        public static int[] lv = new int[Defs.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => lv = new int[Defs.Count];

        static int L(string id) => lv[Defs.FindIndex(d => d.id == id)];
        public static int Bike => L("bike");
        // hình xe theo đời xe đang chạy (art/src/make_bike_models.py)
        public static string BikeArt => BikeArtOf(Bike);
        public static string BikeArtOf(int l) => new[] { "shipper-bike", "shipper-bike-wave", "shipper-bike-exciter", "shipper-bike-dien" }[Mathf.Clamp(l, 0, 3)];

        public static float SpeedMul => new[] { 1f, 1.12f, 1.25f, 1.3f }[L("bike")] * Bag.Boost * (Life.N("tune") >= (Game.I?.day ?? 0) && Life.N("tune") > 0 ? 1.06f : 1f); // tune: độ xe ở tiệm kim khí
        public static float AccelMul => new[] { 1f, 1.15f, 1.3f, 1.45f }[L("bike")] * Bag.Boost;
        public static float SpillMul => new[] { 1f, .6f, .35f }[L("rack")];
        public static float BumpMul => L("shock") > 0 ? .55f : 1f;
        public static float CoolMul => L("box") > 0 ? 1 / 3f : 1f;
        public static float FuelMul => (L("tank") > 0 ? .75f : 1f) * (L("bike") >= 3 ? .4f : 1f);
        public static bool Tarp => L("tarp") > 0 || Bag.PonchoOn;
        public static int MaxActive => L("phone") > 0 ? 3 : 2;
        public static float LightR => L("light") > 0 ? 108 : 72;

        public static bool Maxed(int i) => lv[i] >= Defs[i].price.Length;

        public static void Reset() => lv = new int[Defs.Count];
    }

    // Vật phẩm dùng một lần (mua ở tiệm hoặc cây xăng, dùng bằng phím Q trong ca)
    public class BagDef
    {
        public string id, name, desc;
        public int price, max;
        public string kind;   // nguyên liệu: dam (đạm), rau, bot (tinh bột), spice (gia vị); null = vật phẩm thường
        public int per = 1;   // mua 1 lần được bao nhiêu (gia vị: 1 chai dùng 5 lần)
        public int sell;      // vựa thu mua Ba Đồng trả bao nhiêu một cái (0 = không mua); kind "loot": chỉ để bán
        public bool Fresh => kind == "dam" || kind == "rau";
    }

    public static class Bag
    {
        public static BagDef[] Defs => _Defs.V;
        static readonly Tr<BagDef[]> _Defs = new Tr<BagDef[]>(() => new BagDef[]
        {
            new BagDef { id = "energy", name = Lang.T("Nước tăng lực"), desc = Lang.T("+18% tốc độ trong 20 giây"), price = 25000, max = 5 },
            new BagDef { id = "can", name = Lang.T("Can xăng dự phòng"), desc = Lang.T("đổ thêm 35% bình ngay giữa đường"), price = 70000, max = 2 },
            new BagDef { id = "poncho", name = Lang.T("Áo mưa giấy"), desc = Lang.T("che hàng khỏi ướt tới hết ngày"), price = 15000, max = 3 },
            new BagDef { id = "kit", name = Lang.T("Bộ cứu hàng"), desc = Lang.T("băng keo, ly mới: hồi 30% tình trạng hàng đang giao"), price = 35000, max = 3 },
            new BagDef { id = "lotto", name = Lang.T("Vé số"), desc = Lang.T("tới giờ xổ thì dò, biết đâu trúng"), price = 10000, max = 5 },
            // thêm mới ở cuối để bản lưu cũ vẫn đúng thứ tự
            new BagDef { id = "banhmi", name = Lang.T("Bánh mì"), desc = Lang.T("ăn liền: +30 no"), price = 15000, max = 20 },
            new BagDef { id = "migoi", name = Lang.T("Mì gói"), desc = Lang.T("về nhà nấu +20 no; bẻ ăn sống +12 no"), price = 5000, max = 20, kind = "bot" },
            // nguyên liệu nấu ăn (PLAN_DOISONG.md mục 7), công thức ở data/cooking.json
            new BagDef { id = "gao", name = Lang.T("Gạo"), desc = Lang.T("1 bịch nấu được 1 nồi cơm"), price = 15000, max = 20, kind = "bot" },
            new BagDef { id = "banh-pho", name = Lang.T("Bánh phở"), desc = Lang.T("nấu phở"), price = 12000, max = 20, kind = "bot" },
            new BagDef { id = "trung", name = Lang.T("Trứng"), desc = Lang.T("chiên, luộc, kho, nấu canh"), price = 12000, max = 20, kind = "dam" },
            new BagDef { id = "thit-heo", name = Lang.T("Thịt heo"), desc = Lang.T("kho, chiên, nấu canh"), price = 35000, max = 20, kind = "dam" },
            new BagDef { id = "thit-bo", name = Lang.T("Thịt bò"), desc = Lang.T("xào, kho, nấu phở"), price = 55000, max = 20, kind = "dam" },
            new BagDef { id = "ga", name = Lang.T("Thịt gà"), desc = Lang.T("chiên, kho, luộc, nấu phở"), price = 45000, max = 20, kind = "dam" },
            new BagDef { id = "ca", name = Lang.T("Cá"), desc = Lang.T("chiên, kho, nấu canh chua"), price = 30000, max = 20, kind = "dam", sell = 15000 },
            new BagDef { id = "tom", name = Lang.T("Tôm"), desc = Lang.T("luộc, rim, xào, rang"), price = 40000, max = 20, kind = "dam", sell = 20000 },
            new BagDef { id = "cua", name = Lang.T("Cua"), desc = Lang.T("luộc, nấu canh, rang"), price = 50000, max = 20, kind = "dam", sell = 25000 },
            new BagDef { id = "dau-hu", name = Lang.T("Đậu hũ"), desc = Lang.T("chiên, kho, nấu canh"), price = 8000, max = 20, kind = "dam" },
            new BagDef { id = "rau-muong", name = Lang.T("Rau muống"), desc = Lang.T("luộc, xào tỏi, nấu canh"), price = 8000, max = 20, kind = "rau", sell = 4000 },
            new BagDef { id = "cai", name = Lang.T("Cải"), desc = Lang.T("luộc, xào, nấu canh"), price = 10000, max = 20, kind = "rau", sell = 5000 },
            new BagDef { id = "ca-chua", name = Lang.T("Cà chua"), desc = Lang.T("nấu canh, xào trứng"), price = 10000, max = 20, kind = "rau", sell = 5000 },
            new BagDef { id = "kho-qua", name = Lang.T("Khổ qua"), desc = Lang.T("nhồi thịt, xào trứng"), price = 12000, max = 20, kind = "rau", sell = 6000 },
            new BagDef { id = "dau-an", name = Lang.T("Dầu ăn"), desc = Lang.T("chiên, xào · 1 chai dùng 5 lần"), price = 20000, max = 20, kind = "spice", per = 5 },
            new BagDef { id = "nuoc-mam", name = Lang.T("Nước mắm"), desc = Lang.T("kho · 1 chai dùng 5 lần"), price = 18000, max = 20, kind = "spice", per = 5 },
            new BagDef { id = "duong", name = Lang.T("Đường"), desc = Lang.T("kho, rim, rang · 1 bịch dùng 5 lần"), price = 12000, max = 20, kind = "spice", per = 5 },
            new BagDef { id = "toi", name = Lang.T("Tỏi"), desc = Lang.T("xào · 1 túi dùng 5 lần"), price = 8000, max = 20, kind = "spice", per = 5 },
            new BagDef { id = "gung", name = Lang.T("Gừng"), desc = Lang.T("kho gừng, nấu phở · dùng 5 lần"), price = 8000, max = 20, kind = "spice", per = 5 },
            new BagDef { id = "me", name = Lang.T("Me"), desc = Lang.T("canh chua, rang me · dùng 5 lần"), price = 10000, max = 20, kind = "spice", per = 5 },
            // Bãi Sông Lau (SongLau.cs): kiếm được, không bán ở tiệm, đem ra vựa thu mua
            new BagDef { id = "ca-ro", name = Lang.T("Cá rô đồng"), desc = Lang.T("câu ở Bãi Sông Lau · vựa mua 25k"), max = 20, kind = "loot", sell = 25000 },
            new BagDef { id = "ca-loc", name = Lang.T("Cá lóc"), desc = Lang.T("cá to, câu bằng cần máy · vựa mua 70k"), max = 20, kind = "loot", sell = 70000 },
            // câu cá bản mới (Fishing.cs): cá ở 3 chỗ câu, chỉ để bán ở vựa
            new BagDef { id = "ca-bong", name = Lang.T("Cá bống tượng"), desc = Lang.T("câu ở sông, chiều tối · vựa mua 60k"), max = 20, kind = "loot", sell = 60000 },
            new BagDef { id = "luon", name = Lang.T("Lươn"), desc = Lang.T("câu ở sông, trời mưa · vựa mua 45k"), max = 20, kind = "loot", sell = 45000 },
            new BagDef { id = "chep-vang", name = Lang.T("Cá chép vàng"), desc = Lang.T("câu ở sông, ngày cá về · vựa mua 300k"), max = 20, kind = "loot", sell = 300000 },
            new BagDef { id = "ca-hong", name = Lang.T("Cá hồng"), desc = Lang.T("câu ở biển, ban ngày · vựa mua 35k"), max = 20, kind = "loot", sell = 35000 },
            new BagDef { id = "cua-bien", name = Lang.T("Cua biển"), desc = Lang.T("câu ở biển, ban đêm · vựa mua 50k"), max = 20, kind = "loot", sell = 50000 },
            new BagDef { id = "muc", name = Lang.T("Mực"), desc = Lang.T("câu ở biển, ban đêm · vựa mua 40k"), max = 20, kind = "loot", sell = 40000 },
            new BagDef { id = "ca-mu", name = Lang.T("Cá mú"), desc = Lang.T("câu ở biển, trời mưa · vựa mua 70k"), max = 20, kind = "loot", sell = 70000 },
            new BagDef { id = "ca-duoi", name = Lang.T("Cá đuối"), desc = Lang.T("câu ở biển, buổi chiều · vựa mua 60k"), max = 20, kind = "loot", sell = 60000 },
            new BagDef { id = "ca-lang", name = Lang.T("Cá lăng"), desc = Lang.T("câu ở hồ, ban đêm · vựa mua 50k"), max = 20, kind = "loot", sell = 50000 },
            new BagDef { id = "ca-tram", name = Lang.T("Cá trắm"), desc = Lang.T("câu ở hồ, về khuya · vựa mua 60k"), max = 20, kind = "loot", sell = 60000 },
            new BagDef { id = "chep-rau", name = Lang.T("Cá chép râu dài"), desc = Lang.T("câu ở hồ, đêm rằm · vựa mua 400k"), max = 20, kind = "loot", sell = 400000 },
            new BagDef { id = "xoai", name = Lang.T("Xoài chín"), desc = Lang.T("ăn liền: +12 no · vựa mua 10k"), max = 20, sell = 10000 },
            new BagDef { id = "ve-chai", name = Lang.T("Ve chai"), desc = Lang.T("chai lọ, lon nhôm · vựa mua 6k"), max = 99, kind = "loot", sell = 6000 },
            new BagDef { id = "day-dong", name = Lang.T("Dây đồng"), desc = Lang.T("lột từ dây điện cũ · vựa mua 30k"), max = 99, kind = "loot", sell = 30000 },
            new BagDef { id = "linh-kien", name = Lang.T("Linh kiện cũ"), desc = Lang.T("món hiếm trong bãi phế liệu · vựa mua 80k"), max = 99, kind = "loot", sell = 80000 },
            // bản 1.3: nguyên liệu món lễ, chỉ bán ở sạp lễ (Season.cs), để lâu không ôi
            new BagDef { id = "bot-mi", name = Lang.T("Bột mì"), desc = Lang.T("bánh trung thu, bánh khúc cây"), price = 12000, max = 20, kind = "bot" },
            new BagDef { id = "dau-xanh", name = Lang.T("Đậu xanh"), desc = Lang.T("nhân bánh trung thu, bánh tét"), price = 10000, max = 20, kind = "bot" },
            new BagDef { id = "bi-do", name = Lang.T("Bí đỏ"), desc = Lang.T("nấu súp bí đỏ"), price = 15000, max = 20, kind = "bot" },
            new BagDef { id = "socola", name = Lang.T("Sô cô la"), desc = Lang.T("phủ bánh khúc cây"), price = 20000, max = 20, kind = "bot" },
            new BagDef { id = "gao-nep", name = Lang.T("Gạo nếp"), desc = Lang.T("gói bánh tét"), price = 20000, max = 20, kind = "bot" },
            new BagDef { id = "la-dong", name = Lang.T("Lá chuối"), desc = Lang.T("gói bánh tét"), price = 8000, max = 20, kind = "bot" },
            new BagDef { id = "keo", name = Lang.T("Gói kẹo"), desc = Lang.T("ăn liền: +5 no, vui vẻ; để dành cho con nít"), price = 10000, max = 20 },
            // bản 1.8: cá câu được mỗi loại một ô riêng, hình cá mới (trước đây cá tra, trê, nục, diếc, mè gộp vào "Cá" chợ, tôm càng vào "Tôm").
            // Thêm ở CUỐI danh sách: túi lưu theo thứ tự, chèn giữa là lệch save cũ.
            new BagDef { id = "ca-tra", name = Lang.T("Cá tra"), desc = Lang.T("câu ở sông, ban ngày · vựa mua 20k"), max = 20, kind = "loot", sell = 20000 },
            new BagDef { id = "ca-tre", name = Lang.T("Cá trê"), desc = Lang.T("câu ở sông, ban đêm · vựa mua 20k"), max = 20, kind = "loot", sell = 20000 },
            new BagDef { id = "tom-cang", name = Lang.T("Tôm càng xanh"), desc = Lang.T("câu ở sông, sáng sớm · vựa mua 25k"), max = 20, kind = "loot", sell = 25000 },
            new BagDef { id = "ca-nuc", name = Lang.T("Cá nục"), desc = Lang.T("câu ở biển · vựa mua 15k"), max = 20, kind = "loot", sell = 15000 },
            new BagDef { id = "ca-diec", name = Lang.T("Cá diếc"), desc = Lang.T("câu ở hồ · vựa mua 15k"), max = 20, kind = "loot", sell = 15000 },
            new BagDef { id = "ca-me", name = Lang.T("Cá mè"), desc = Lang.T("câu ở hồ · vựa mua 20k"), max = 20, kind = "loot", sell = 20000 },
            // bản 1.9.2: đồ ăn cho mèo (Cats.cs), mỗi con 1 phần một ngày, mua ở Tạp hóa Bảy
            new BagDef { id = "hat-meo", name = Lang.T("Hạt cho mèo"), desc = Lang.T("1 gói cho 1 con ăn 1 ngày · bấm vào mèo để cho ăn"), price = 5000, max = 99 },
            new BagDef { id = "pate", name = Lang.T("Pate cho mèo"), desc = Lang.T("1 hộp cho 1 con ăn 1 ngày · mèo khoái lắm, hay tha đồ về trả ơn"), price = 15000, max = 99 },
        });

        public static int[] n = new int[Defs.Length];
        public static int[] day = new int[Defs.Length]; // ngày mua mẻ cũ nhất (đồ tươi để lâu thì ôi)
        // ô túi đồ: bắt đầu 8, mở rộng mỗi lần 5 ô (ô dấu chữ thập trong túi), tối đa 30
        public static int slots = 8;
        public const int MAX_SLOTS = 30;
        static readonly int[] ExpandPrices = { 100000, 250000, 500000, 900000, 1400000 };
        public static int ExpandBy => Mathf.Min(5, MAX_SLOTS - slots);
        public static int ExpandPrice => ExpandPrices[Mathf.Clamp((slots - 8) / 5, 0, ExpandPrices.Length - 1)];
        public static string Expand(Game g)
        {
            if (slots >= MAX_SLOTS) return Lang.T("Túi lớn hết cỡ rồi (") + MAX_SLOTS + Lang.T(" ô)");
            int p = ExpandPrice;
            if (g.money < p) return Lang.T("Không đủ tiền mở rộng túi (") + Data.K(p) + ")";
            g.money -= p;
            int add = ExpandBy;
            slots += add;
            Sfx.Play("cash");
            g.ui.Toast(Lang.T("Túi rộng thêm ") + add + Lang.T(" ô, giờ có ") + slots + Lang.T(" ô"));
            return null;
        }

        // mỗi ô chồng tới 99; đầy thì tự nhảy qua ô kế nếu túi còn ô trống
        public const int STACK = 99;
        public static int Cells(int k) => (k + STACK - 1) / STACK;
        public static int Used { get { int u = 0; foreach (var d in Kitchen.dishes) u += Cells(d.n); foreach (var k in n) u += Cells(k); return u; } }
        public static int FreeCells => Mathf.Max(0, slots - Used);
        static int Cap(int i) => Defs[i].id == "lotto" ? Defs[i].max : int.MaxValue; // vé số giữ giới hạn mỗi ngày, không thì thành máy in tiền
        // còn nhét thêm được bao nhiêu cái nữa
        public static int RoomFor(int i) => Mathf.Max(0, Mathf.Min((Cells(n[i]) + FreeCells) * STACK, Cap(i)) - n[i]);
        // mua được nhiều nhất bao nhiêu lần với giá này (theo tiền và theo chỗ trống)
        public static int MaxBuy(Game g, int i, int price) => Mathf.Min(price > 0 ? g.money / price : 999, RoomFor(i) / Defs[i].per);
        public static int Find(string id) => System.Array.FindIndex(Defs, d => d.id == id);

        // thêm vào túi (không trả tiền); trả về lỗi
        public static string Put(Game g, int i, int k)
        {
            var d = Defs[i];
            if (n[i] + k > Cap(i)) return Lang.T("Mỗi ngày chỉ giữ được ") + Cap(i) + " " + d.name.ToLower();
            if (k > RoomFor(i)) return Lang.T("Túi đầy ") + slots + Lang.T(" ô rồi");
            // ngày của cả chồng: tính trung bình theo số lượng, để mua thêm đồ tươi không bị ôi oan theo mẻ cũ
            day[i] = n[i] == 0 ? g.day : Mathf.CeilToInt((day[i] * (float)n[i] + g.day * (float)k) / (n[i] + k));
            n[i] += k;
            return null;
        }
        public static float boostT;
        static int ponchoDay = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();

        public static void Reset() { n = new int[Defs.Length]; day = new int[Defs.Length]; boostT = 0; ponchoDay = -1; slots = 8; }

        public static float Boost => boostT > 0 ? 1.18f : 1f;
        public static bool PonchoOn => Game.I != null && ponchoDay == Game.I.day;
        public static int Total { get { int t = 0; foreach (var k in n) t += k; return t; } }

        public static void Update(float dt) => boostT = Mathf.Max(0, boostT - dt);

        // trả về chuỗi lỗi, null nếu mua được
        public static string Buy(Game g, int i, int q = 1)
        {
            var d = Defs[i];
            return BuyAt(g, i, d.price, q);
        }

        // Bán lại ở cửa hàng: đồ vựa mua (sell > 0) thì vựa trả đủ, tiệm khác 80%; đồ mua được thì 80% giá mua (gia vị tính theo lần dùng)
        public static int Resale(int i, bool atBuyback)
        {
            var d = Defs[i];
            float v = d.sell > 0 ? d.sell * (atBuyback ? 1f : .8f) : d.price > 0 ? d.price / (float)d.per * .8f : 0;
            return v <= 0 ? 0 : Mathf.Max(1000, Mathf.RoundToInt(v / 1000f) * 1000);
        }

        public static string SellAt(Game g, int i, int price, int q = 1)
        {
            q = Mathf.Min(q, n[i]);
            if (q <= 0) return Lang.T("Hết ") + Defs[i].name.ToLower();
            n[i] -= q;
            g.money += price * q;
            g.dayS.bonus += price * q;
            Sfx.Play("cash");
            g.ui.Toast(Lang.T("Bán ") + (q > 1 ? q + " " : "") + Defs[i].name.ToLower() + ": +" + Data.K(price * q));
            return null;
        }

        public static string BuyAt(Game g, int i, int price, int q = 1)
        {
            var d = Defs[i];
            if (g.money < price * q) return Lang.T("Không đủ tiền mua ") + d.name.ToLower();
            string e = Put(g, i, d.per * q);
            if (e != null) return e;
            g.money -= price * q;
            Sfx.Play("cash");
            return null;
        }

        public static void Use(Game g, int i)
        {
            if (n[i] <= 0) { g.ui.Toast(Lang.T("Hết ") + Defs[i].name.ToLower()); return; }
            if (Defs[i].kind == "loot") { g.ui.Toast(Defs[i].name + Lang.T(": đem ra Vựa thu mua Ba Đồng (thị trấn) bán")); return; }
            if (Defs[i].kind != null && Defs[i].id != "migoi") { g.ui.Toast(Defs[i].name + Lang.T(": nguyên liệu, về phòng trọ nấu ở bếp")); return; }
            switch (Defs[i].id)
            {
                case "energy": boostT = 20; g.ui.Toast(Lang.T("Tu một hơi nước tăng lực! Tốc độ +18% trong 20 giây.")); break;
                case "can":
                    if (g.P.fuel > 90) { g.ui.Toast(Lang.T("Bình còn gần đầy")); return; }
                    g.P.fuel = Mathf.Min(100, g.P.fuel + 35); g.ui.Toast(Lang.T("Đổ can xăng dự phòng: bình ") + Mathf.RoundToInt(g.P.fuel) + "%"); break;
                case "poncho":
                    if (PonchoOn) { g.ui.Toast(Lang.T("Đã trùm áo mưa rồi")); return; }
                    ponchoDay = g.day; g.ui.Toast(Lang.T("Trùm áo mưa giấy lên thùng hàng.")); break;
                case "kit":
                    int k = 0;
                    foreach (var o in g.orders.active) if (o.stage == Order.DELIVER && o.cond < 100) { o.cond = Mathf.Min(100, o.cond + 30); k++; }
                    if (k == 0) { g.ui.Toast(Lang.T("Không có hàng nào cần cứu")); return; }
                    g.ui.Toast(Lang.T("Dán băng keo, thay ly mới: hàng tươi tắn hơn.")); break;
                case "hat-meo": case "pate": if (CatPet.CanFeed(g)) { CatPet.FeedHere(g, i); return; } g.ui.Toast(Cats.Adopted > 0 ? Lang.T("Về phòng trọ, bấm vào từng con mèo để cho ăn") : Lang.T("Để dành cho mèo ngoài phố: gặp con nào thì lại gần cho nó ăn")); return;
                case "lotto": g.ui.Toast(RealTime.On && !g.challenge ? string.Format(Lang.T("16h15 đài mới xổ, còn {0} nữa."), Soon.Span(RealTime.MinutesUntil(XO))) : Lang.T("Vé số để cuối ngày mới dò được.")); return;
                case "keo":
                    { string e = Needs.Eat(5, 0, "vui"); if (e != null) { g.ui.Toast(e); return; } g.ui.Toast(Lang.T("Ngậm viên kẹo cho ngọt miệng.")); break; }
                case "xoai":
                    { string e = Needs.Eat(12); if (e != null) { g.ui.Toast(e); return; } g.ui.Toast(Lang.T("Gọt trái xoài chín ăn. Độ no ") + Mathf.RoundToInt(Needs.full)); break; }
                case "banhmi":
                    { string e = Needs.Eat(30); if (e != null) { g.ui.Toast(e); return; } g.ui.Toast(Lang.T("Gặm ổ bánh mì. Độ no ") + Mathf.RoundToInt(Needs.full)); break; }
                case "migoi":
                    { string e = Needs.Eat(12); if (e != null) { g.ui.Toast(e); return; } Needs.Noodle(g, true); g.ui.Toast(Lang.T("Bẻ gói mì ăn sống. Độ no ") + Mathf.RoundToInt(Needs.full)); break; }
            }
            n[i]--;
            Sfx.Play("select");
        }

        // ---------- dò vé số ----------
        // Bản thường dò trong bảng hết ngày (Game.EndDay). Bản giờ thật không có bảng đó: 16h15 giờ phố ngày nào đài cũng xổ (LottoTick).
        public const float XO = 16.25f;
        public static int Tickets => n[Find("lotto")];
        /// <summary>r từ 0 tới 1. Trung bình một tờ 10k lấy lại 7k (0,1% hai triệu, 1% hai trăm ngàn, 15% hai chục ngàn): mua cho vui, mua hoài thì lỗ.</summary>
        public static int Prize(float r) => r < .001f ? 2000000 : r < .011f ? 200000 : r < .161f ? 20000 : 0;
        /// <summary>dò hết vé trong túi, cộng tiền trúng. Trả về số vé vừa dò</summary>
        static int Draw(Game g, out int win)
        {
            int i = Find("lotto"), cnt = n[i]; win = 0;
            for (int k = 0; k < cnt; k++) win += Prize(UnityEngine.Random.value);
            n[i] = 0; g.money += win;
            return cnt;
        }
        // bản thường: dòng "Dò vé số" trong bảng hết ngày
        public static string Lottery(Game g)
        {
            int cnt = Draw(g, out int win);
            return cnt == 0 ? null : cnt + Lang.T(" vé: ") + (win > 0 ? Lang.T("trúng ") + Data.K(win) + "!" : Lang.T("trật hết."));
        }
        /// <summary>bản giờ thật: vừa qua giờ xổ thì dò. Tắt game qua giờ xổ thì mở lên dò bù; bản lưu cũ kẹt vé trong túi (chưa có "vs_ky") thì dò ngay lần đầu.</summary>
        public static void LottoTick(Game g)
        {
            int ky = (int)RealTime.WIndex + (RealTime.Hour >= XO ? 1 : 0), co = Life.N("vs_ky", -1); // kỳ xổ sắp tới, và kỳ mà vé trong túi đang chờ
            if (co == ky) return;
            Life.Set("vs_ky", ky); if (co > ky) return; // đồng hồ máy bị chỉnh lùi: chờ kỳ tới
            int cnt = Draw(g, out int win); if (cnt == 0) return;
            if (win > 0) Sfx.Play("win");
            g.ui.Notify(win > 0 ? string.Format(Lang.T("Trúng {0} rồi!"), Data.K(win)) : cnt > 1 ? string.Format(Lang.T("{0} tờ trật hết."), cnt) : Lang.T("Tờ này trật rồi."), Lang.T("Dò vé số"));
        }

        // hộp thoại túi đồ (phím Q)
        public static void Open(Game g)
        {
            GridShop.OpenBag(g);
        }

        // bản chữ cũ (không dùng nữa, giữ để so)
        static void OpenText(Game g)
        {
            var m = new Modal { title = Lang.T("Túi đồ"), escClose = true };
            var idx = new List<int>();
            for (int i = 0; i < Defs.Length; i++)
            {
                if (n[i] == 0) continue;
                idx.Add(i);
                m.buttons.Add(idx.Count + ". " + Defs[i].name + " x" + n[i] + " · " + Defs[i].desc);
            }
            if (idx.Count == 0) { m.lines.Add(("", Lang.T("Túi trống. Mua đồ ở tiệm cuối ngày, cây xăng, xe bánh mì hoặc tạp hóa."))); m.buttons.Add(Lang.T("Đóng")); }
            m.cb = c => { if (c < idx.Count) Use(g, idx[c]); };
            g.ui.Open(m);
        }
    }

    // Dữ liệu lưu: ghi vào PlayerPrefs dạng JSON sau mỗi ngày (lúc bắt đầu ngày mới).
    [Serializable]
    public class SaveData
    {
        public int ver = 5, day, money, loan, rep, soul, starsSum, ratings, districts = 1;
        public int[] bag;
        public float fuel;
        public int[] up;
        public bool easy;
        public List<string> usedEvents = new List<string>();
        public List<string> flags, done, rel, lastDay, sched, free; // Story (events.json)
        public int incLast = -1, favorDay; // Incidents
        public float full = 80, hp = 100, stomach, cold; // đời sống (Needs)
        public bool tiredNight;
        public int noodleDay = -1, noodles, vitaminDay = -1;
        public int boxLv;                             // ver 3: thùng xốp / tủ lạnh
        public int[] bagDay;                          // ver 3: nấu ăn
        public List<string> dishes, known;
        public int lv = 1, xp, homeMap;
        public int skin;                              // ver 5: thị trấn (Town)
        public List<string> skins, furn;              // ver 4: cấp shipper, map có phòng trọ
        public int[] wear;                            // ver 5: màu áo khoác, mũ, thùng (Town.wear)
        public bool onFoot;                           // đang đi bộ, xe dựng ở (bx, by) trên map nhà
        public int rod, trap, cart; // Bãi Sông Lau (SongLau)
        public float lootClock = -1;
        public List<string> loot;
        public int[] beds, traps, trees;
        public int bagSlots = 8;                      // ô túi đồ đã mở rộng
        public float bx, by, ba;
        public List<string> life;                     // bản 1.2: số đếm của Life.cs (tiền trọ, khách quen, việc mỗi ngày...)
        public List<string> mail; public int mailNew; // bản 2.0: 20 tin gần nhất trong máy, bao nhiêu tin chưa đọc
        public List<string> ve;                       // bản 2.1: tranh, bảng phấn, vườn đá người chơi vẽ (Ve.cs, Gallery)
        public List<string> lam;                      // bản 2.1.1: món tự làm mùa lễ (LamDo.cs)
        public List<string> mis; public int misDay, misRun; // bản 2.0: tiến độ thưởng chuyến trong ngày (trước đây tắt game là mất)
    }

    public static class Save
    {
        static string KEY => RealTime.On ? "shipper-save-rt" : "shipper-save"; // bản thời gian thực lưu riêng

        public static bool Exists => PlayerPrefs.HasKey(KEY);

        public static void Write(Game g)
        {
            if (Shot.On || g.trial) return; // chế độ chụp ảnh, chơi thử mùa lễ không đụng tới bản lưu thật
            PlayerPrefs.SetString(KEY, JsonUtility.ToJson(Make(g)));
            PlayerPrefs.Save();
        }

        public static SaveData Make(Game g)
        {
            var s = new SaveData
            {
                day = g.day, money = g.money, loan = g.loan, rep = g.rep, soul = g.soul, starsSum = g.starsSum, ratings = g.ratings,
                fuel = g.P.fuel, up = (int[])Upgrades.lv.Clone(), easy = g.easy, usedEvents = g.orders.UsedEvents(),
                lv = Level.lv, xp = Level.xp, homeMap = Maps.homeMap, bag = (int[])Bag.n.Clone(),
            };
            s.incLast = g.inc.last; s.favorDay = g.inc.favorDay;
            s.bagSlots = Bag.slots;
            s.onFoot = g.P.onFoot; s.bx = g.P.bx; s.by = g.P.by; s.ba = g.P.ba;
            s.full = Needs.full; s.hp = Needs.hp; s.stomach = Needs.stomach; s.cold = Needs.cold; s.tiredNight = Needs.tiredNight;
            s.noodleDay = Needs.noodleDay; s.noodles = Needs.noodles; s.vitaminDay = Needs.vitaminDay;
            s.bagDay = (int[])Bag.day.Clone();
            Kitchen.Export(s);
            Town.Export(s);
            SongLau.Export(s);
            g.story.Export(s);
            s.life = Life.Export();
            PhoneUI.Export(s); Missions.Export(s); Gallery.Export(s); Lam.Export(s);
            return s;
        }

        public static SaveData Read()
        {
            if (!Exists) return null;
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KEY)); }
            catch (Exception) { return null; }
        }

        public static void Apply(Game g, SaveData s)
        {
            g.day = s.day; g.money = s.money; g.loan = s.loan; g.rep = s.rep; g.soul = s.soul; g.starsSum = s.starsSum; g.ratings = s.ratings;
            g.P.fuel = s.fuel;
            Upgrades.lv = new int[Upgrades.Defs.Count];
            if (s.up != null)
                for (int i = 0; i < Mathf.Min(s.up.Length, Upgrades.lv.Length); i++)
                    Upgrades.lv[i] = Mathf.Clamp(s.up[i], 0, Upgrades.Defs[i].price.Length);
            Level.lv = Mathf.Clamp(s.lv, 1, Level.MAX); Level.xp = Level.lv >= Level.MAX ? 0 : Mathf.Clamp(s.xp, 0, Level.Need - 1); Maps.homeMap = Mathf.Clamp(s.ver < 5 ? s.homeMap + 1 : s.homeMap, Maps.FIRST, Maps.All.Length - 1); // ver 5: thêm thị trấn ở đầu danh sách map
            Bag.n = new int[Bag.Defs.Length];
            if (s.bag != null) for (int i = 0; i < Mathf.Min(s.bag.Length, Bag.n.Length); i++) Bag.n[i] = s.bag[i];
            Bag.day = new int[Bag.Defs.Length];
            if (s.bagDay != null) for (int i = 0; i < Mathf.Min(s.bagDay.Length, Bag.day.Length); i++) Bag.day[i] = s.bagDay[i];
            for (int i = 0; i < Bag.n.Length; i++) if (Bag.n[i] > 0 && (s.bagDay == null || i >= s.bagDay.Length)) Bag.day[i] = s.day;
            Kitchen.Import(s);
            Town.Import(s); g.P?.Reskin();
            SongLau.Import(s);
            Bag.slots = Mathf.Clamp(s.bagSlots, 8, Bag.MAX_SLOTS);
            g.orders.MarkUsed(s.usedEvents);
            g.inc.last = s.incLast; g.inc.favorDay = s.favorDay;
            if (s.ver >= 2)
            {
                Needs.full = s.full; Needs.hp = s.hp; Needs.stomach = s.stomach; Needs.cold = s.cold; Needs.tiredNight = s.tiredNight;
                Needs.noodleDay = s.noodleDay; Needs.noodles = s.noodles; Needs.vitaminDay = s.vitaminDay;
            }
            g.story.Import(s);
            Life.Import(s.life);
            PhoneUI.Import(s); Missions.Import(s); Gallery.Import(s); Lam.Import(s);
            Race.ApplyPaint(); g.P?.Reskin();
        }

        public static void Delete() { if (Shot.On) return; PlayerPrefs.DeleteKey(KEY); PlayerPrefs.Save(); }
    }
}
