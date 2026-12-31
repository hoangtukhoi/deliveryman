// Dữ liệu cố định: món hàng, quán, tên khách, tên đường. Chuyển từ prototype/index.html.
namespace Shipper
{
    public class ItemDef
    {
        public string id, name, shopName, shell; // shell = ảnh vỏ quán trong Art/buildings
        public int signCol = -1;                 // cột icon trong ui/sign-icons.png (-1 = vỏ đã có icon)
        public int signFromBottom;               // tâm biển hiệu cách đáy ảnh bao nhiêu px
        public int icon;                         // cột trong icons/cargo-icons-16.png và -32.png
        public float spill, frag, pay, wet; // wet: mức hỏng khi dính mưa
        public bool hot, urgent;
        public Lot lot;
    }

    public static class Data
    {
        public static ItemDef[] Items => _Items.V;
        static readonly Tr<ItemDef[]> _Items = new Tr<ItemDef[]>(() => new ItemDef[]
        {
            new ItemDef { id = "tea", name = Lang.T("Trà sữa"), shopName = Lang.T("Trà sữa Mây"), shell = "shop-milktea", icon = 0, spill = 1f, frag = .3f, pay = 1f, wet = .1f },
            new ItemDef { id = "com", name = Lang.T("Cơm tấm"), shopName = Lang.T("Cơm tấm Cô Sáu"), shell = "shop-eatery", signCol = 0, signFromBottom = 49, icon = 1, spill = .2f, frag = .2f, hot = true, pay = 1f, wet = .3f },
            new ItemDef { id = "pho", name = Lang.T("Phở"), shopName = Lang.T("Phở Hẻm"), shell = "shop-eatery", signCol = 1, signFromBottom = 49, icon = 2, spill = .8f, frag = .2f, hot = true, pay = 1.1f, wet = .2f },
            new ItemDef { id = "cake", name = Lang.T("Bánh kem"), shopName = Lang.T("Tiệm bánh Mèo"), shell = "shop-glass", signCol = 3, signFromBottom = 49, icon = 3, spill = .1f, frag = 1f, pay = 1.3f, wet = .8f },
            new ItemDef { id = "flower", name = Lang.T("Hoa"), shopName = Lang.T("Hoa tươi Lan"), shell = "shop-flower", signCol = 7, signFromBottom = 51, icon = 4, spill = 0f, frag = .6f, pay = 1.2f, wet = .2f },
            new ItemDef { id = "pizza", name = "Pizza", shopName = Lang.T("Pizza Xóm"), shell = "shop-glass", signCol = 4, signFromBottom = 49, icon = 7, spill = .1f, frag = .3f, hot = true, pay = 1.2f, wet = .6f },
            new ItemDef { id = "med", name = Lang.T("Thuốc"), shopName = Lang.T("Nhà thuốc An Tâm"), shell = "shop-pharmacy", signCol = 5, signFromBottom = 42, icon = 8, spill = 0f, frag = .1f, pay = 1.4f, urgent = true, wet = .5f },
            new ItemDef { id = "parcel", name = Lang.T("Gói hàng"), shopName = Lang.T("Tạp hóa Bảy"), shell = "shop-grocery", signCol = 6, signFromBottom = 56, icon = 5, spill = 0f, frag = .15f, pay = .9f, wet = .7f },
        });

        // Khách thường (bản 2.0): tên, chân dung và loại người đi chung một bảng, để mặt - tên - lời thoại luôn khớp.
        // who: nut nữ trẻ, nat nam trẻ, chi, anh, co, chu, ong. Sự kiện trong events.json ghi "who" để chọn đúng khách.
        // Chân dung: art/src/make_portrait_variants_v20.py (đổi màu áo, tóc từ chân dung có sẵn).
        public class Customer { public string name, face, who; }
        public static Customer[] Customers => _Customers.V;
        static readonly Tr<Customer[]> _Customers = new Tr<Customer[]>(() => new[]
        {
            new Customer { name = Lang.T("Em Trúc"), face = "truc", who = "nut" }, new Customer { name = "Ngân", face = "ngan", who = "nut" }, new Customer { name = "My", face = "my", who = "nut" },
            new Customer { name = "Duy", face = "duy", who = "nat" }, new Customer { name = "Bảo", face = "bao", who = "nat" }, new Customer { name = "Long", face = "long", who = "nat" },
            new Customer { name = Lang.T("Chị Thảo"), face = "thao", who = "chi" }, new Customer { name = Lang.T("Chị Vy"), face = "vy", who = "chi" }, new Customer { name = Lang.T("Chị Loan"), face = "loan", who = "chi" },
            new Customer { name = Lang.T("Anh Khoa"), face = "khoa", who = "anh" }, new Customer { name = Lang.T("Anh Phúc"), face = "phuc", who = "anh" }, new Customer { name = Lang.T("Anh Dũng"), face = "dung", who = "anh" },
            new Customer { name = Lang.T("Cô Út"), face = "co-ut", who = "co" }, new Customer { name = Lang.T("Cô Ba"), face = "co-ba", who = "co" },
            new Customer { name = Lang.T("Chú Tư Râu"), face = "tu-rau", who = "chu" }, new Customer { name = Lang.T("Ông Sáu"), face = "ong-sau", who = "ong" },
        });
        public static string[] Names => _Names.V;
        static readonly Tr<string[]> _Names = new Tr<string[]>(() => System.Array.ConvertAll(Customers, c => c.name));
        static Customer CustomerOf(string name) { foreach (var c in Customers) if (c.name == name) return c; return null; }
        /// <summary>loại người của khách, null nếu là nhân vật riêng (khách quen, nhân vật cốt truyện)</summary>
        public static string Who(string name) => CustomerOf(name)?.who;

        // nhân vật có chân dung riêng
        static System.Collections.Generic.Dictionary<string, string> Faces => _Faces.V;
        static readonly Tr<System.Collections.Generic.Dictionary<string, string>> _Faces = new Tr<System.Collections.Generic.Dictionary<string, string>>(() => new System.Collections.Generic.Dictionary<string, string>
        {
            [Lang.T("Chú Năm")] = "chu-nam", ["Minh"] = "minh", [Lang.T("Chị Hằng")] = "chi-hang", [Lang.T("Chị Mai")] = "chi-mai", [Lang.T("Khách ẩn danh")] = "an-danh",
            [Lang.T("Người áo đen")] = "an-danh", ["Khang"] = "khang", [Lang.T("Ngọc")] = "ngoc", [Lang.T("Trâm")] = "tram",
            [Lang.T("Mẹ bé Na")] = "me-be-na", [Lang.T("Dì Nga")] = "di-nga", [Lang.T("Anh Hai Hoa Giấy")] = "anh-hai", [Lang.T("Sáu Ký")] = "sau-ky", [Lang.T("Tít")] = "tit", [Lang.T("Chú Bảy")] = "chu-bay", [Lang.T("Anh công an")] = "cong-an",
        });

        // nhân vật phụ gặp ngoài phố: trước 2.0 ai cũng dùng chung mặt "khach-nam"/"khach-nu"/"ong-cu", giờ mỗi người một mặt
        static System.Collections.Generic.Dictionary<string, string> NameFaces => _NameFaces.V;
        static readonly Tr<System.Collections.Generic.Dictionary<string, string>> _NameFaces = new Tr<System.Collections.Generic.Dictionary<string, string>>(() => new System.Collections.Generic.Dictionary<string, string>
        {
            [Lang.T("Chị bán vé")] = "loan", [Lang.T("Chị bán xoài")] = "thao", [Lang.T("Cô Hoa")] = "co-ut", [Lang.T("Cô dâu")] = "co-dau", [Lang.T("Cô bưu tá")] = "vy", [Lang.T("Cô Út họ")] = "co-ut",
            [Lang.T("Cô Tư Bí Đỏ")] = "co-tu", [Lang.T("Chị lễ tân")] = "ngan", [Lang.T("Cô bán đèn")] = "co-den", [Lang.T("Cô bán quà")] = "co-qua", [Lang.T("Chị chủ quán")] = "loan",
            [Lang.T("Cô bán bánh mì")] = "co-ut", [Lang.T("Cô soát vé")] = "truc", [Lang.T("Cô giữ trò")] = "co-ba", [Lang.T("Chú giữ trò")] = "chu-ba", [Lang.T("Chị giữ trò")] = "thao", [Lang.T("Chị hô lô tô")] = "loan", [Lang.T("Anh giữ trò")] = "duy", [Lang.T("Cô kẹo kéo")] = "co-ut", [Lang.T("Chị dắt chó")] = "thao",
            [Lang.T("Chị trại bên")] = "loan", [Lang.T("Chú hàng xóm")] = "tu-rau", [Lang.T("Chú Năm Lều")] = "nam-leu", [Lang.T("Anh thanh niên")] = "duy", [Lang.T("Chủ shop")] = "dung",
            [Lang.T("Shipper mới")] = "bao", [Lang.T("Anh bảo vệ")] = "khoa", [Lang.T("Anh thợ điện")] = "dung", [Lang.T("Chú chở cá")] = "tu-rau", [Lang.T("Khách hồi nãy")] = "khoa",
            [Lang.T("Anh shipper khác")] = "long", [Lang.T("Anh lễ tân")] = "con-trai", [Lang.T("Đội trưởng")] = "cuu-hoa", [Lang.T("Ông Noel lạ")] = "noel", [Lang.T("Ông Noel Bảy Râu")] = "noel",
            [Lang.T("Anh Phát")] = "phuc", [Lang.T("Anh chàng run tay")] = "bao", [Lang.T("Chú bán kem")] = "chu-ba", [Lang.T("Anh chủ loa")] = "phuc", [Lang.T("Thằng nhỏ")] = "tit", ["Lan"] = "lan",
            [Lang.T("Bé gái")] = "be-gai", [Lang.T("Bé gái ôm đèn")] = "be-gai", [Lang.T("Bé cắm trại")] = "be-gai", [Lang.T("Ông lái tàu")] = "ong-tau", [Lang.T("Ông Từ")] = "ong-tu",
            [Lang.T("Ông gác đèn")] = "ong-tau", [Lang.T("Ông giữ tháp")] = "ong-sau", [Lang.T("Ông câu đêm")] = "ong-sau", [Lang.T("Ông bán chim")] = "ong-sau", [Lang.T("Anh Tư Cờ Caro")] = "phuc",
        });
        /// <summary>mặt của người nói trong Life.Ask: có tên trong bảng trên thì lấy mặt riêng (giữ đuôi -sad), không thì dùng mặt được đưa vào</summary>
        public static string FaceFor(string face, (string who, string text)[] lines)
        {
            string who = "";
            foreach (var l in lines) if (!string.IsNullOrEmpty(l.who)) { who = l.who; break; }
            if (!NameFaces.TryGetValue(who, out var f)) return face;
            if (face.EndsWith("-sad")) f += "-sad";
            return Art.Has("people/portraits/portrait-" + f) ? f : face;
        }

        // Chân dung hội thoại (art/final/people/portraits, 80×80) theo tên người nói.
        public static string FaceOf(string who)
        {
            string f;
            if (who != null && Faces.TryGetValue(who, out var own) && Art.Has("people/portraits/portrait-" + own)) f = own;
            else if (string.IsNullOrEmpty(who)) f = "shipper";
            else if (CustomerOf(who) is Customer cu && Art.Has("people/portraits/portrait-" + cu.face)) f = cu.face;
            else if (who == Lang.T("Bé Na")) f = "be-na";
            else if (who.StartsWith(Lang.T("Bà"))) f = "ba-cu";
            else if (who.StartsWith(Lang.T("Ông"))) f = "ong-cu";
            else if (who.StartsWith(Lang.T("Chị")) || who.StartsWith(Lang.T("Cô"))) f = "khach-nu";
            else if (who.StartsWith(Lang.T("Anh")) || who.StartsWith(Lang.T("Chú")) || who.StartsWith(Lang.T("Ông")) || who == "Minh") f = "khach-nam";
            else f = "co-gai";
            return "people/portraits/portrait-" + f;
        }

        // tên đường ngang theo hàng đường j = 0..NBY, mỗi map một bộ (tên bịa, không dùng tên đường thật)
        static string[][] StreetSets => _StreetSets.V;
        static readonly Tr<string[][]> _StreetSets = new Tr<string[][]>(() => new string[][]
        {
            new[] { Lang.T("Hội Phố"), Lang.T("Đèn Lồng"), Lang.T("Gánh Hát"), Lang.T("Bến Xe"), Lang.T("Cổng Chợ"), Lang.T("Đình Làng") },
            new[] { Lang.T("Cây Sao"), Lang.T("Hoa Giấy"), Lang.T("Me Tây"), Lang.T("Bờ Kè"), Lang.T("Ông Lái"), Lang.T("Chợ Cá") },
            new[] { Lang.T("Dây Leo"), Lang.T("Giếng Cũ"), Lang.T("Mái Ngói"), Lang.T("Hẻm Trúc"), Lang.T("Lò Bánh"), Lang.T("Bà Hai"), Lang.T("Bưu Cục"), Lang.T("Ống Khói") },
            new[] { Lang.T("Mé Nước"), Lang.T("Cột Đèn"), Lang.T("Bến Đò"), Lang.T("Rạch Lá"), Lang.T("Thuyền Nan"), Lang.T("Cây Bần"), Lang.T("Hải Đăng"), Lang.T("Sóng Vỗ") },
            new[] { Lang.T("Sao Mai"), Lang.T("Đại Lộ Kính"), Lang.T("Công Viên"), Lang.T("Nhà Ga"), Lang.T("Ánh Dương"), Lang.T("Cầu Biển"), Lang.T("Thương Mại"), Lang.T("Trường Học") },
            new[] { Lang.T("Sương Mù"), Lang.T("Quạ Kêu"), Lang.T("Nến Tắt"), Lang.T("Cây Cười"), Lang.T("Gió Hú") },
            new[] { Lang.T("Trăng Rằm"), Lang.T("Lửa Trại"), Lang.T("Bến Đèn"), Lang.T("Thông Reo"), Lang.T("Sóng Hồ") },
            new[] { Lang.T("Thông Xanh"), Lang.T("Chuông Ngân"), Lang.T("Tuần Lộc"), Lang.T("Quà Đỏ"), Lang.T("Sao Bắc") },
        });
        public static string[] Streets => StreetSets[UnityEngine.Mathf.Clamp(Maps.cur, 0, StreetSets.Length - 1)];

        // nhà ống tự vẽ (lặp 2 lần cho đủ chất Sài Gòn) + nhà LimeZu Modern Exteriors (art/src/make_limezu_buildings.py, nhớ ghi credit LimeZu)
        public static readonly string[] Houses = { "tube-house-a", "tube-house-a-tile", "tube-house-b", "tube-house-b-tile",
            "tube-house-a", "tube-house-a-tile", "tube-house-b", "tube-house-b-tile",
            "lz-home-1", "lz-home-2", "lz-home-3", "lz-home-4", "lz-home-5", "lz-home-6",
            "lz-house-1", "lz-house-2", "lz-house-1", "lz-house-2" };
        public static readonly string[] Trees = { "tree-round", "tree-yellow", "tree-young", "tree-flame" };

        // map 2 / map 3 dựng hoàn toàn bằng LimeZu Modern Exteriors (art/src/make_lz_maps23.py)
        static readonly string[] M2Houses = { "m2-home-1", "m2-home-2", "m2-home-3", "m2-home-4", "m2-home-5", "m2-home-6", "m2-home-7", "m2-home-8", "m2-home-9", "m2-home-10", "m2-home-11", "m2-home-12", "m2-home-2", "m2-home-3", "m2-home-6", "m2-home-7", "m2-home-10", "m2-home-1", "m2-home-5", "m2-home-9", "m2-shop-5", "m2-shop-8", "m2-shop-13", "m2-shop-4", "m2-container", "m2-junk-shack" };
        static readonly string[] M3Houses = { "m3-mobile-small-1", "m3-mobile-small-2", "m3-mobile-small-3", "m3-mobile-small-4", "m3-mobile-small-5", "m3-mobile-small-6", "m3-mobile-small-7", "m3-mobile-small-8", "m3-mobile-medium-1", "m3-mobile-medium-2", "m3-mobile-medium-3", "m3-mobile-medium-4", "m3-mobile-medium-5", "m3-mobile-medium-6", "m3-mobile-medium-7", "m3-mobile-medium-8", "m3-shop-1", "m3-shop-3", "m3-shop-10", "m2-home-5", "m2-home-6", "m2-home-9", "m2-home-10", "m2-home-7", "m2-home-11", "m3-mobile-small-5", "m3-mobile-small-7", "m3-mobile-medium-6", "m3-container" };
        static readonly string[] M2Shops = { "m2-shop-1", "m2-shop-2", "m2-shop-3", "m2-shop-4", "m2-shop-5", "m2-shop-6", "m2-shop-7", "m2-shop-8", "m2-shop-9", "m2-shop-10", "m2-shop-11", "m2-shop-12", "m2-shop-13", "m2-shop-14", "m2-shop-15", "m2-shop-16", "m2-shop-17", "m2-shop-18", "m2-shop-19", "m2-shop-20" };
        static readonly string[] M3Shops = { "m3-shop-1", "m3-shop-2", "m3-shop-3", "m3-shop-4", "m3-shop-5", "m3-shop-6", "m3-shop-7", "m3-shop-8", "m3-shop-9", "m3-shop-10", "m3-shop-11", "m3-shop-12" };
        static readonly string[] M2Trees = { "m2-tree-1", "m2-tree-2", "m2-tree-3", "m2-tree-4", "m2-tree-5", "m2-tree-6", "m2-tree-7", "m2-tree-8", "m2-tree-9", "m2-tree-10", "m2-tree-11", "m2-tree-12", "m2-tree-13", "m2-tree-14", "m2-tree-15" };
        static readonly string[] M3Trees = { "m3-palm-1", "m3-palm-2", "m3-palm-3", "m3-palm-4", "m3-palm-1", "m3-palm-2", "m3-umbrella-blue", "m3-umbrella-yellow", "m3-umbrella-green", "m3-umbrella-lightblue" };
        // thị trấn: mỗi khối một dãy nhà LimeZu to (art/src/make_lz_town.py); khối cây xăng dùng nhà thấp
        static readonly string[] TownHouses = { "town-house-1", "town-house-2", "town-house-3", "town-house-4", "town-house-5", "town-house-6", "town-house-7", "town-house-8", "town-house-9", "town-house-10", "town-house-7", "town-house-9" };
        public static readonly string[] TownSmall = { "town-home-1", "town-home-2", "town-home-3", "town-home-4", "town-home-5" };
        // map 6 (bản 1.7): nhà Victoria cắt mái + nhà hoang, art/src/make_lz_map6.py
        static readonly string[] M6Houses = { "m6-vic-1", "m6-vic-2", "m6-vic-3", "m6-vic-4", "m6-vic-5", "m6-vic-6", "m6-vic-7", "m6-vic-2", "m6-vic-3", "m6-vic-7", "m6-shack-1", "m6-shack-2" };
        public static readonly string[] M6Small = { "m6-shack-1", "m6-shack-2" };
        static readonly string[] M6Trees = { "m6-tree-big", "m6-tree-pump", "m6-tree-med1", "m6-tree-med2", "m6-tree-med3", "m6-tree-small", "m6-tree-med1", "m6-tree-med2" };
        // map 7 (bản 1.7b): bãi cắm trại, art/src/make_lz_map7.py
        static readonly string[] M7Houses = { "m7-trailer-1", "m7-trailer-2", "m7-trailer-3", "m7-trailer-4", "m7-tent-1", "m7-tent-2", "m7-tent-3", "m7-tent-4", "m7-tent-5", "m7-tent-6", "m7-trailer-2", "m7-tent-3", "m3-mobile-medium-2", "m3-mobile-medium-5" };
        public static readonly string[] M7Small = { "m7-tent-1", "m7-tent-2", "m7-tent-4", "m7-tent-5" };
        static readonly string[] M7Trees = { "m7-tree-1", "m7-tree-2", "m7-tree-3", "m7-tree-4", "m7-tree-5", "m7-tree-6" };
        public static string[] HousesFor(string map) => map == "pho_noel" ? TownHouses : map == "ho_trang_ram" ? M7Houses : map == "doi_suong_mu" ? M6Houses : map == "hem_roi" ? M2Houses : map == "nuoc_len" ? M3Houses : map == "sao_mai" ? M5Houses : map == "hoi_pho" ? TownHouses : Houses;
        public static string[] ShopsFor(string map) => map == "hem_roi" ? M2Shops : map == "nuoc_len" ? M3Shops : map == "sao_mai" ? M5Shops : null; // null: vỏ quán riêng của từng món
        public static string[] TreesFor(string map) => map == "pho_noel" ? M2Trees : map == "ho_trang_ram" ? M7Trees : map == "doi_suong_mu" ? M6Trees : map == "hem_roi" || map == "hoi_pho" ? M2Trees : map == "nuoc_len" ? M3Trees : map == "sao_mai" ? M5Trees : Trees;
        // map 5 Phố Mới Sao Mai (art/src/make_lz_map5.py): chung cư mới xen tiệm kính
        static readonly string[] M5Houses = { "m5-condo-1", "m5-condo-2", "m5-condo-3", "m5-condo-4", "m5-condo-5", "m5-condo-6", "m5-condo-7", "m5-condo-8", "m5-condo-1", "m5-condo-3", "m5-condo-5", "m5-condo-7", "m5-store-1", "m5-store-2", "m5-store-3", "m5-store-4", "m5-store-5", "m5-store-6", "m5-store-7", "m5-store-8", "m5-store-9", "m5-store-10", "m5-store-11", "m5-store-12" };
        static readonly string[] M5Shops = { "m5-store-1", "m5-store-2", "m5-store-3", "m5-store-4", "m5-store-5", "m5-store-6", "m5-store-7", "m5-store-8", "m5-store-9", "m5-store-10", "m5-store-11", "m5-store-12", "m5-market-1", "m5-market-2", "m5-market-3", "m5-market-4", "m5-market-5", "m5-market-6", "m5-market-7", "m5-market-8", "m5-market-9", "m5-market-10", "m5-market-11", "m5-market-12" };
        static readonly string[] M5Trees = { "m5-palm-1", "m5-palm-2", "m5-palm-3", "m5-tree-2", "m5-tree-4", "m5-tree-6", "m5-tree-9", "m5-tree-11" };

        /// <summary>12.500 thành "13k": nửa ngàn thì làm tròn lên (Mathf.RoundToInt làm tròn về số chẵn: 500 thành "0k", 2.500 thành "2k")</summary>
        public static string K(int v) { int k = (UnityEngine.Mathf.Abs(v) + 500) / 1000; return (v < 0 && k > 0 ? "-" : "") + k + "k"; }

        public static string MMSS(float s)
        {
            int a = UnityEngine.Mathf.Abs(UnityEngine.Mathf.RoundToInt(s));
            return (a / 60) + ":" + (a % 60).ToString("00");
        }
    }
}
