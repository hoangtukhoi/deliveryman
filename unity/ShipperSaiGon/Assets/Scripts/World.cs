// Bản đồ thành phố: lưới ô, nền nướng sẵn thành 1 ảnh lớn, nhà cửa, cây, đèn giao thông, CSGT, dây điện.
// Toạ độ bản đồ: pixel, x sang phải, y xuống dưới (giống prototype). Art.W() đổi sang toạ độ Unity.
//
// Mỗi khối nhà rộng 18 ô (lx, ly = 0..17), viền vỉa hè ở 0 và 17:
//   ly 1..7   dãy nhà phía bắc, quay mặt xuống hẻm
//   ly 8..9   hẻm ngang, nối hai vỉa hè dọc
//   ly 10..16 dãy nhà phía nam, cửa mở ra vỉa hè ly 17 (mặt đường lớn)
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Lot
    {
        public float left, w, bottom;
        public Vector2 door;
        public string shell, addr, place; // place: tên tòa nhà riêng (chợ, nhà kho…), null với nhà và quán thường
        public ItemDef shop;
        public bool north;
        public int street;
        public Block block;
    }

    public class Block
    {
        public int bx, by, ox, oy;
        public bool gas, park;
        public bool Normal => !gas && !park;
        public readonly List<Vector2> trees = new List<Vector2>(); // gốc cây trong công viên (chỗ trú mưa)
    }

    public class Spot
    {
        public float x, y, r;
    }

    public class TrafficLight
    {
        public SpriteRenderer sr;
        public int k, j;
        public bool ew;
    }

    public class World
    {
        public const int T = 16, BS = 22, RW = 4, BP = BS * T;
        // cỡ map đang dựng (mỗi map một cỡ, xem Maps): chỉ có một World tại một thời điểm
        public static int NBX = 4, NBY = 5, W = NBX * BS + RW, H = NBY * BS + RW, WPX = W * T, HPX = H * T;
        public const int EXIT_J = 2; // hàng đường ngang có cầu sang map bên cạnh (ở rìa trái và phải)
        public const int MT = 7, MPX = MT * T; // dải sông ngoài rìa trái/phải map (cầu bắc qua ở hàng EXIT_J)
        public const byte B = 0, RD = 1, SW = 2, AL = 3, GS = 4, PZ = 5, YD = 6; // YD: đất trong khối không có nhà phủ (đi được)

        public readonly byte[] grid;
        public readonly MapDef map;
        public readonly List<Block> blocks = new List<Block>();
        public readonly List<Lot> lots = new List<Lot>();
        public readonly List<Lot> custLots = new List<Lot>();
        public readonly List<Spot> holes = new List<Spot>();
        public readonly List<Spot> puddles = new List<Spot>();
        public readonly List<TrafficLight> lights = new List<TrafficLight>();
        public readonly Dictionary<int, SpriteRenderer> police = new Dictionary<int, SpriteRenderer>();
        public readonly float[] lightOff;
        public readonly Dictionary<string, Lot> named = new Dictionary<string, Lot>(); // mã địa điểm trong events.json / locations.json -> tòa nhà riêng
        public readonly List<Rect> solids = new List<Rect>(); // vật cản tạm thời trên đường (rạp cưới)
        public readonly List<SpriteRenderer> treeSrs = new List<SpriteRenderer>();
        public readonly List<(string name, Vector2 pos)> carts = new List<(string, Vector2)>(); // xe đẩy hàng rong (mua đồ ăn được)
        public Lot home; // phòng trọ của mình (không nhận đơn tới đây)
        public Lot rent; // phòng cho thuê ở map chưa ở (thuê thì chuyển nhà sang)
        public readonly GameObject[] exitBar = new GameObject[2]; // rào ở cầu trái / phải khi map bên kia chưa mở
        public Block gasBlock;
        public Vector2 gasPoint;
        public Vector2 riverPoint = new Vector2(-1, -1); // cuối đường mép dưới: xuống Bãi Sông Lau (chỉ Phường Bến Mới)
        public Img mini; // bản đồ nhỏ 1 px = 1 ô
        public Transform root;
        public readonly Canh canh; // cảnh vật dựng thêm ở bản 2.1 (Canh.cs), null = map cũ y nguyên

        readonly System.Random rng;
        public float R() => (float)rng.NextDouble();
        public int Ri(int a, int b) => a + rng.Next(b - a + 1);

        public byte TAt(int tx, int ty)
        {
            if (ty < 0 || ty >= H) return B;
            if (tx >= 0 && tx < W) return grid[ty * W + tx];
            // mặt cầu ngoài rìa: chạy được nếu map bên kia đã mở (chưa mở thì rào chắn ngay đầu cầu)
            int side = tx < 0 ? -1 : 1;
            bool deck = ty >= EXIT_J * BS && ty < EXIT_J * BS + RW && (side < 0 ? tx >= -MT : tx < W + MT) && HasExit(side);
            return deck && Maps.Open(side < 0 ? Maps.Left : Maps.Right) ? RD : B;
        }
        public byte TileAt(float x, float y) => TAt(Mathf.FloorToInt(x / T), Mathf.FloorToInt(y / T));
        public static bool IsRoad(int tx, int ty) => tx >= 0 && ty >= 0 && tx < W && ty < H && (tx % BS < RW || ty % BS < RW);
        public static bool Solid(byte v) => v == B;
        public static int Key(int k, int j) => j * (NBX + 1) + k;

        // Đèn: chu kỳ 12 giây. Trả về 'g', 'y' hoặc 'r'.
        // PLAN_HUONG_MOI.md "Giao thông": chỉ ngã tư trên 2 trục chính (một dọc, một ngang, giữa map) có đèn; các ngã tư khác không đèn.
        bool OnAxis(int k, int j)
        {
            int mk = NBX / 2, mj = NBY / 2;
            return (k == mk && j >= 1 && j <= NBY - 1) || (j == mj && k >= 1 && k <= NBX - 1);
        }
        // chỉ ngã tư THỰC SỰ có cột đèn mới tính đèn đỏ (map Giáng sinh / đồi ma / ngã tư không vỉa hè: không đèn thì không dừng)
        readonly HashSet<int> litSet = new HashSet<int>();
        public bool Lit(int k, int j) => litSet.Contains(Key(k, j));
        static (float x, float y, bool ew)[] LightSpots(float x0, float y0) => new (float x, float y, bool ew)[]
        {
            (x0 - 40, y0 + 76, true),   // xe đi sang đông (làn dưới), đèn ở vỉa hè phía nam
            (x0 + 104, y0 - 4, true),   // xe đi sang tây (làn trên), đèn ở vỉa hè phía bắc
            (x0 - 6, y0 - 36, false),   // xe đi xuống nam (làn trái), đèn ở vỉa hè phía tây
            (x0 + 70, y0 + 108, false), // xe đi lên bắc (làn phải), đèn ở vỉa hè phía đông
        };
        // chu kỳ 7 giây: mỗi hướng đỏ 3,5 giây (trước là 12 giây, đỏ 6–7 giây)
        public char LightAt(int k, int j, bool ew, float clock)
        {
            if (!Lit(k, j)) return 'g';
            float t = (clock + lightOff[Key(k, j)]) % 7f;
            if (ew) return t < 3 ? 'g' : t < 3.5f ? 'y' : 'r';
            return t < 3.5f ? 'r' : t < 6.5f ? 'g' : 'y';
        }

        public World(Transform parent, MapDef m)
        {
            map = m;
            NBX = m.nbx; NBY = m.nby; W = NBX * BS + RW; H = NBY * BS + RW; WPX = W * T; HPX = H * T;
            grid = new byte[W * H];
            lightOff = new float[(NBX + 1) * (NBY + 1)];
            rng = new System.Random(m.seed);
            canh = Canh.Load(m);
            root = new GameObject("World").transform;
            root.SetParent(parent, false);
            BuildGrid();
            BuildLots();
            PickHome();
            BuildSpots();
            BakeGround();
            BuildProps();
            BakeRiver(-1); BakeRiver(1);
            if (canh != null) { canh.Baked(); canh.Props(this); }
            BuildExits();
            BuildMini();
            if (map.haunt) foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>()) if (sr.name != "Ground") sr.color = new Color(.78f, .8f, .92f); // nhà, cây ngả màu sương
        }

        // ---------- Lưới ô ----------
        void BuildGrid()
        {
            var m = map;
            for (int by = 0; by < NBY; by++)
                for (int bx = 0; bx < NBX; bx++)
                {
                    var b = new Block { bx = bx, by = by, ox = bx * BS + RW, oy = by * BS + RW, gas = bx == m.gas.x && by == m.gas.y, park = bx == m.park.x && by == m.park.y };
                    blocks.Add(b);
                    if (b.gas) gasBlock = b;
                    for (int ly = 0; ly < 18; ly++)
                        for (int lx = 0; lx < 18; lx++)
                        {
                            byte v;
                            if (lx == 0 || lx == 17 || ly == 0 || ly == 17) v = SW;
                            else if (b.park) v = PZ;
                            else if (b.gas && ly <= 9) v = (ly >= 2 && ly <= 3 && lx >= 7 && lx <= 10) ? B : GS;
                            else if ((ly == 8 || ly == 9) && !m.town && !m.Remote) v = AL; // thị trấn, đồi: khối liền, không hẻm giữa
                            else v = YD; // nhà đặt xong mới đóng dấu ô B theo hình (Stamp)
                            grid[(b.oy + ly) * W + b.ox + lx] = v;
                        }
                }
            for (int ty = 0; ty < H; ty++)
                for (int tx = 0; tx < W; tx++)
                    if (IsRoad(tx, ty)) grid[ty * W + tx] = RD;
            gasPoint = new Vector2((gasBlock.ox + 9) * T, (gasBlock.oy + 6.5f) * T);
            if (map.id == "ben_moi") riverPoint = new Vector2((2 * BS + RW / 2f) * T, (NBY * BS + RW / 2f) * T + 10);
        }

        // ---------- Nhà, quán, địa chỉ ----------
        class Special { public string shell, alt, place; public string[] ids; public int bx0, bx1, by; } // alt: vỏ tạm khi chưa có ảnh riêng

        // Tòa nhà riêng của sự kiện: đứng ở dãy mặt đường, trong quận đã cho, gần hàng khối `by` nhất. Thiếu ảnh thì bỏ qua.
        // mỗi map vài tòa nhà riêng; chợ sáng map nào cũng có (cùng mã cho_ba_chieu để Food/Kitchen tìm thấy)
        static Dictionary<string, Special[]> SpecialsOf => _SpecialsOf.V;
        static readonly Tr<Dictionary<string, Special[]>> _SpecialsOf = new Tr<Dictionary<string, Special[]>>(() => new Dictionary<string, Special[]>
        {
            { "hoi_pho", new[] { // thị trấn: vỏ LimeZu (art/src/make_lz_town.py), alt = vỏ cũ
                new Special { shell = "town-garage", alt = "shop-garage", place = Lang.T("Gara Hội Phố"), ids = new[] { "gara_hoi_pho" }, bx0 = 0, bx1 = 0, by = 0 },
                new Special { shell = "town-clothes", alt = "shop-clothes", place = Lang.T("Shop quần áo Áo Mới"), ids = new[] { "shop_quan_ao" }, bx0 = 1, bx1 = 1, by = 0 },
                new Special { shell = "town-household", alt = "shop-household", place = Lang.T("Đồ gia dụng Nhà Vui"), ids = new[] { "shop_gia_dung" }, bx0 = 2, bx1 = 2, by = 0 },
                new Special { shell = "town-eatery", alt = "shop-eatery", place = Lang.T("Quán cơm Hội Phố"), ids = new[] { "quan_hoi_pho" }, bx0 = 1, bx1 = 1, by = 1 },
                new Special { shell = "town-cafe", alt = "shop-cafe", place = Lang.T("Cà phê Đèn Lồng"), ids = new[] { "cafe_hoi_pho" }, bx0 = 0, bx1 = 0, by = 1 },
                new Special { shell = "town-market", alt = "market", place = Lang.T("Chợ Hội Phố"), ids = new[] { "cho_ba_chieu" }, bx0 = 2, bx1 = 2, by = 1 },
                new Special { shell = "town-tools", alt = "shop-glass", place = Lang.T("Tiệm dụng cụ Ba Tư"), ids = new[] { "tiem_dung_cu" }, bx0 = 3, bx1 = 3, by = 0 },
                new Special { shell = "town-scrap", alt = "warehouse", place = Lang.T("Vựa thu mua Ba Đồng"), ids = new[] { "vua_thu_mua" }, bx0 = 3, bx1 = 3, by = 1 },
                new Special { shell = "town-clock", place = Lang.T("Tháp đồng hồ"), ids = new[] { "thap_dong_ho" }, bx0 = 1, bx1 = 1, by = 2 },
                new Special { shell = "town-chapel", place = Lang.T("Nhà thờ nhỏ"), ids = new[] { "nha_tho_nho" }, bx0 = 3, bx1 = 3, by = 2 },
            } },
            { "ben_moi", new[] {
                new Special { shell = "market", place = Lang.T("Chợ Bến Mới"), ids = new[] { "cho_ba_chieu" }, bx0 = 0, bx1 = 1, by = 1 },
                new Special { shell = "shop-herbal", place = Lang.T("Tiệm thuốc bắc"), ids = new[] { "tiem_thuoc_bac" }, bx0 = 2, bx1 = 3, by = 3 },
                new Special { shell = "apartment", place = Lang.T("Chung cư Cao Tầng"), ids = new[] { "chung_cu_cao_tang" }, bx0 = 2, bx1 = 3, by = 0 },
            } },
            { "hem_roi", new[] { // map 2: phố LimeZu
                new Special { shell = "m2-coffee-kiosk", alt = "shop-cafe", place = Lang.T("Cà phê Sống Ảo"), ids = new[] { "cafe_district_3", "cafe_song_ao" }, bx0 = 1, bx1 = 2, by = 1 },
                new Special { shell = "m2-market", alt = "market", place = Lang.T("Chợ Hẻm Rối"), ids = new[] { "cho_ba_chieu" }, bx0 = 3, bx1 = 4, by = 4 },
                new Special { shell = "m2-apartment", alt = "apartment", place = Lang.T("Chung cư Cũ"), ids = new[] { "chung_cu_cu" }, bx0 = 0, bx1 = 1, by = 4 },
                new Special { shell = "m2-post-office", place = Lang.T("Bưu điện Hẻm Rối"), ids = new[] { "buu_dien_hem_roi" }, bx0 = 4, bx1 = 5, by = 1 },
                new Special { shell = "m2-police", place = Lang.T("Công an phường"), ids = new[] { "cong_an_phuong" }, bx0 = 2, bx1 = 3, by = 2 },
                new Special { shell = "m2-fire-station", place = Lang.T("Trạm cứu hỏa"), ids = new[] { "tram_cuu_hoa" }, bx0 = 5, bx1 = 5, by = 3 },
                new Special { shell = "m2-hardware", place = Lang.T("Tiệm kim khí"), ids = new[] { "tiem_kim_khi" }, bx0 = 0, bx1 = 1, by = 2 },
                new Special { shell = "m2-worksite", place = Lang.T("Công trình đang xây"), ids = new[] { "cong_trinh" }, bx0 = 2, bx1 = 3, by = 5 },
                new Special { shell = "m2-power-house", place = Lang.T("Trạm biến áp"), ids = new[] { "tram_bien_ap" }, bx0 = 4, bx1 = 5, by = 5 },
            } },
            { "sao_mai", new[] { // map 5 (bản 1.5): khu đô thị mới, art/src/make_lz_map5.py
                new Special { shell = "m5-mall", alt = "market", place = Lang.T("Siêu thị Sao Mai"), ids = new[] { "cho_ba_chieu" }, bx0 = 0, bx1 = 1, by = 1 },
                new Special { shell = "m5-office", place = Lang.T("Cao ốc Sao Mai"), ids = new[] { "cao_oc_sao_mai" }, bx0 = 2, bx1 = 3, by = 0 },
                new Special { shell = "m5-hotel", place = Lang.T("Khách sạn Hoàng Hôn"), ids = new[] { "khach_san_hoang_hon" }, bx0 = 4, bx1 = 4, by = 2 },
                new Special { shell = "m5-school", place = Lang.T("Trường Sao Mai"), ids = new[] { "truong_sao_mai" }, bx0 = 2, bx1 = 3, by = 3 },
                new Special { shell = "m5-station", place = Lang.T("Ga tàu điện Sao Mai"), ids = new[] { "ga_sao_mai" }, bx0 = 0, bx1 = 1, by = 3 },
            } },
            { "doi_suong_mu", new[] { // map 6 (bản 1.7): đồi ma, art/src/make_lz_map6.py
                new Special { shell = "m6-haunted", place = Lang.T("Biệt thự Bà Bảy"), ids = new[] { "biet_thu_ma" }, bx0 = 1, bx1 = 2, by = 0 },
                new Special { shell = "m6-chapel", place = Lang.T("Nhà nguyện trên đồi"), ids = new[] { "nha_nguyen_doi" }, bx0 = 1, bx1 = 1, by = 2 },
                new Special { shell = "m6-shop", place = Lang.T("Tiệm Bí Đỏ"), ids = new[] { "tiem_bi_ngo" }, bx0 = 3, bx1 = 3, by = 0 },
            } },
            { "ho_trang_ram", new[] { // map 7 (bản 1.7b): bãi cắm trại đêm rằm, art/src/make_lz_map7.py
                new Special { shell = "m7-leader", place = Lang.T("Nhà xe Trưởng Trại"), ids = new[] { "trai_truong" }, bx0 = 1, bx1 = 2, by = 0 },
                new Special { shell = "m7-lantern-stall", place = Lang.T("Sạp Đèn Trời"), ids = new[] { "sap_den_troi" }, bx0 = 1, bx1 = 1, by = 2 },
            } },
            { "pho_noel", new[] { // map 8 (bản 1.7c): phố Giáng Sinh, vỏ nhà thị trấn
                new Special { shell = "town-chapel", place = Lang.T("Nhà thờ Giáng Sinh"), ids = new[] { "nha_tho_noel" }, bx0 = 2, bx1 = 2, by = 0 },
                new Special { shell = "town-cafe", alt = "shop-cafe", place = Lang.T("Quán Cacao Nóng"), ids = new[] { "cacao_nong" }, bx0 = 0, bx1 = 0, by = 2 },
                new Special { shell = "town-household", alt = "shop-household", place = Lang.T("Tiệm Gói Quà"), ids = new[] { "tiem_goi_qua" }, bx0 = 2, bx1 = 3, by = 2 },
            } },
            { "nuoc_len", new[] { // map 3: phố biển
                new Special { shell = "m3-market", alt = "market", place = Lang.T("Chợ Hải Sản"), ids = new[] { "cho_ba_chieu" }, bx0 = 0, bx1 = 1, by = 2 },
                new Special { shell = "m3-junk-shack", alt = "warehouse", place = Lang.T("Nhà kho bến cảng"), ids = new[] { "nha_kho_ven_song" }, bx0 = 5, bx1 = 5, by = 3 },
                new Special { shell = "m3-ship-bar", alt = "shop-cafe", place = Lang.T("Cà phê Bờ Biển"), ids = new[] { "cafe_bo_song" }, bx0 = 2, bx1 = 3, by = 0 },
                new Special { shell = "m3-lighthouse", place = Lang.T("Hải đăng"), ids = new[] { "hai_dang" }, bx0 = 5, bx1 = 5, by = 0 },
                new Special { shell = "m3-villa", place = Lang.T("Biệt thự biển"), ids = new[] { "biet_thu_bien" }, bx0 = 3, bx1 = 4, by = 2 },
                new Special { shell = "m3-icecream-kiosk", place = Lang.T("Kem ốc quế"), ids = new[] { "kem_oc_que" }, bx0 = 1, bx1 = 2, by = 1 },
                new Special { shell = "m3-tree-house", place = Lang.T("Nhà trên cây"), ids = new[] { "nha_tren_cay" }, bx0 = 0, bx1 = 0, by = 0 },
                new Special { shell = "m3-stage", place = Lang.T("Sân khấu biển"), ids = new[] { "san_khau_bien" }, bx0 = 3, bx1 = 4, by = 3 },
            } },
        });
        Special[] Specials => SpecialsOf.TryGetValue(map.id, out var a) ? a : new Special[0];

        void BuildLots()
        {
            // 8 quán nhận đơn, mỗi quán một khối khác nhau
            var cand = new List<(Block b, bool north)>();
            foreach (var b in blocks)
                if (b.Normal) { cand.Add((b, true)); cand.Add((b, false)); }
            for (int i = cand.Count - 1; i > 0; i--) { int r = rng.Next(i + 1); var t = cand[i]; cand[i] = cand[r]; cand[r] = t; }
            var forced = new Dictionary<string, ItemDef>();
            var usedB = new HashSet<Block>();
            int ci = 0;
            foreach (var it in Data.Items) it.lot = null; // quán của map trước
            if (!map.NoOrders) foreach (var it in Data.Items)
            {
                while (usedB.Contains(cand[ci].b)) ci++;
                usedB.Add(cand[ci].b);
                forced[cand[ci].b.bx + "," + cand[ci].b.by + "," + cand[ci].north] = it;
                ci++;
            }

            // khối không có quán, mỗi khối tối đa một tòa nhà riêng (không gọi rng để bố cục còn lại giữ nguyên)
            var special = new Dictionary<Block, Special>();
            foreach (var sp0 in Specials)
            {
                var sp = sp0;
                if (!Art.Has("buildings/" + sp.shell))
                {
                    if (sp.alt == null || !Art.Has("buildings/" + sp.alt)) continue;
                    sp = new Special { shell = sp.alt, place = sp.place, ids = sp.ids, bx0 = sp.bx0, bx1 = sp.bx1, by = sp.by };
                }
                Block best = null;
                foreach (var b in blocks)
                    if (b.Normal && b.bx >= sp.bx0 && b.bx <= sp.bx1 && !usedB.Contains(b) && !special.ContainsKey(b)
                        && (best == null || Mathf.Abs(b.by - sp.by) < Mathf.Abs(best.by - sp.by))) best = b;
                if (best != null) special[best] = sp;
            }

            foreach (var b in blocks)
            {
                if (b.park) continue;
                foreach (var north in new[] { true, false })
                {
                    if (north && (!b.Normal || map.town || map.Remote)) continue; // thị trấn, đồi: chỉ một dãy nhà to mỗi khối
                    // tòa nhà riêng cao (hải đăng, bưu điện…) đứng dãy phía nam, chiếm luôn chỗ dãy phía bắc
                    if (north && special.TryGetValue(b, out var tall) && Art.Tex("buildings/" + tall.shell).height > 150) continue;
                    forced.TryGetValue(b.bx + "," + b.by + "," + north, out var it);
                    Special sp = null;
                    if (!north) special.TryGetValue(b, out sp);
                    Row(b, north, it, sp);
                }
            }

            // Số nhà: mặt đường lớn đánh số chẵn theo từng đường; nhà trong hẻm là "số hẻm/số nhà".
            var byStreet = new Dictionary<int, List<Lot>>();
            foreach (var l in lots)
                if (!l.north)
                {
                    if (!byStreet.TryGetValue(l.street, out var lst)) byStreet[l.street] = lst = new List<Lot>();
                    lst.Add(l);
                }
            var alleyNo = new Dictionary<Block, int>();
            foreach (var kv in byStreet)
            {
                kv.Value.Sort((a, c) => a.door.x.CompareTo(c.door.x));
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    var l = kv.Value[i];
                    int n = (i + 1) * 2;
                    l.addr = n + " " + Data.Streets[l.street];
                    float mid = (l.block.ox + 9) * T;
                    if (!alleyNo.ContainsKey(l.block) || l.door.x < mid) alleyNo[l.block] = n + 1;
                }
            }
            foreach (var b in blocks)
            {
                if (!b.Normal) continue;
                var row = lots.FindAll(l => l.block == b && l.north);
                row.Sort((a, c) => a.door.x.CompareTo(c.door.x));
                int an = alleyNo.TryGetValue(b, out var v) ? v : 1;
                for (int i = 0; i < row.Count; i++) row[i].addr = an + "/" + (i + 1) + " " + Data.Streets[row[i].street];
            }
            foreach (var l in lots) if (l.shop == null && l.place == null) custLots.Add(l);
        }

        // Phòng trọ: căn nhà trong hẻm gần giữa map (không gọi rng để bố cục giữ nguyên).
        // Map đang ở thì là "Nhà mình"; map khác thì cùng căn đó là phòng cho thuê.
        void PickHome()
        {
            var start = new Vector2((NBX / 2) * BP - BP / 2 + 48, 2 * BP + 170);
            Lot pick = null;
            foreach (var l in custLots)
            {
                if (!l.north || !l.block.Normal) continue;
                if (pick == null || Vector2.Distance(l.door, start) < Vector2.Distance(pick.door, start)) pick = l;
            }
            if (pick == null || map.NoOrders) return;
            custLots.Remove(pick);
            if (Maps.homeMap == Maps.cur) { home = pick; pick.place = Lang.T("Nhà mình"); }
            else { rent = pick; pick.place = Lang.T("Phòng cho thuê"); }
        }

        void Row(Block b, bool north, ItemDef forced, Special special)
        {
            const int span = 16 * T;
            int forcedAt = forced != null ? Ri(0, 2) : -1;
            var picks = new List<(string shell, ItemDef shop, int sign)>();
            int used = 0;
            while (true)
            {
                string shell;
                ItemDef shop = null;
                int sign = -1;
                if (picks.Count == forcedAt)
                {
                    shop = forced;
                    var lzShops = Data.ShopsFor(map.id);
                    shell = lzShops != null ? lzShops[Ri(0, lzShops.Length - 1)] : forced.shell + (forced.shell != "shop-eatery" && R() < .5f ? "-tile" : "");
                    string own = (map.id == "hem_roi" ? "m2" : map.id == "sao_mai" ? "m5" : "m3") + "-q-" + forced.id; // mỗi món một mặt tiền đúng loại (art/src/make_lz_shops_v12.py)
                    if (lzShops != null && Art.Has("buildings/" + own)) shell = own;
                    sign = lzShops != null ? -1 : forced.signCol; // map 2/3: tiệm LimeZu đã có biển riêng, không gắn icon món
                }
                else if (Data.ShopsFor(map.id) == null && !map.NoOrders && R() < .12f) { shell = "shop-eatery"; sign = 2; } // quán chè cho vui mắt
                else { var hs = map.town && !b.Normal ? Data.TownSmall : map.haunt && !b.Normal ? Data.M6Small : map.camp && !b.Normal ? Data.M7Small : map.noel && !b.Normal ? Data.TownSmall : Data.HousesFor(map.id); shell = hs[Ri(0, hs.Length - 1)]; } // thị trấn: khối cây xăng chỉ đủ chỗ nhà thấp
                int w = Art.Tex("buildings/" + shell).width;
                if (used + w > span)
                {
                    // nhà rộng (nhà lưu động, tiệm 112 px) lấp hết dãy trước lượt của quán: bỏ bớt căn cuối cho quán chen vào
                    if (shop != null)
                        while (picks.Count > 0 && used + w > span) { used -= Art.Tex("buildings/" + picks[picks.Count - 1].shell).width; picks.RemoveAt(picks.Count - 1); }
                    if (shop == null || used + w > span) break;
                }
                picks.Add((shell, shop, sign));
                used += w;
                if (shop != null) forcedAt = -1; // quán đã đặt (kể cả khi chen lùi chỗ)
            }
            int at = -1; // vị trí của tòa nhà riêng: thế chỗ vài căn nhà thường
            if (special != null)
            {
                int w = Art.Tex("buildings/" + special.shell).width;
                while (picks.Count > 0 && used + w > span)
                {
                    used -= Art.Tex("buildings/" + picks[picks.Count - 1].shell).width;
                    picks.RemoveAt(picks.Count - 1);
                }
                at = picks.Count / 2;
                picks.Insert(at, (special.shell, null, -1));
                used += w;
            }
            float x = (b.ox + 1) * T + (span - used) / 2;
            float bottom = north ? (b.oy + 8) * T : (b.oy + 17) * T;
            for (int i = 0; i < picks.Count; i++)
            {
                var p = picks[i];
                if (canh != null && i != at && (p.shop == null || p.sign < 0)) { p.shell = canh.Shell(lots.Count, p.shell); } // quán có biển liền vỏ thì thay được, gắn icon rời thì không
                var tex = Art.Tex("buildings/" + p.shell);
                int w = tex.width;
                var lot = new Lot
                {
                    left = x, w = w, bottom = bottom, shell = p.shell, shop = p.shop, north = north, street = b.by + 1, block = b,
                    door = new Vector2(x + w / 2, north ? (b.oy + 8.5f) * T : (b.oy + 17.5f) * T),
                };
                if (p.shop != null) p.shop.lot = lot;
                if (i == at)
                {
                    lot.place = special.place;
                    foreach (var id in special.ids) named[id] = lot;
                }
                lots.Add(lot);
                Art.SR(p.shell, Art.Spr("buildings/" + p.shell, Art.Bottom), x + w / 2, bottom, Art.Sort(bottom), root);
                Stamp(x, bottom, p.shell);
                if (p.shell == "m5-station") solids.Add(new Rect(x + w / 2 - 23, bottom - 80, 46, 70)); // cầu thang xuống ga là một khối, không đi xuyên; chừa mép dưới để đứng ở cửa
                if (p.sign >= 0)
                {
                    int fromBottom = p.shop != null ? p.shop.signFromBottom : 49;
                    Art.SR("sign", Art.Spr("ui/sign-icons", p.sign * 16, 0, 16, 16, Art.Center), x + w / 2, bottom - fromBottom, Art.Sort(bottom) + 1, root);
                }
                x += w;
            }
        }

        Vector2 RoadSpot()
        {
            while (true)
            {
                int tx = Ri(0, W - 1), ty = Ri(0, H - 1);
                bool hr = ty % BS < RW, vr = tx % BS < RW;
                if (hr == vr) continue; // bỏ ngã tư và khối nhà
                int m = hr ? tx % BS : ty % BS;
                if (m < 7 || m > BS - 3) continue; // tránh vạch qua đường
                return new Vector2((tx + .2f + R() * .6f) * T, (ty + .2f + R() * .6f) * T);
            }
        }

        void BuildSpots()
        {
            for (int i = 0; i < 46; i++) { var p = RoadSpot(); holes.Add(new Spot { x = p.x, y = p.y, r = 5 }); }
            for (int i = 0; i < 14; i++) { var p = RoadSpot(); puddles.Add(new Spot { x = p.x, y = p.y, r = 7 }); }
            for (int i = 0; i < lightOff.Length; i++) lightOff[i] = R() * 12f;
        }

        // ---------- Nền ----------
        Img tilesImg, decalImg, parkImg;
        readonly Dictionary<string, Img> tcache = new Dictionary<string, Img>();
        static readonly Dictionary<string, Vector2Int> TILE = new Dictionary<string, Vector2Int>
        {
            { "road-0", new Vector2Int(0, 0) }, { "road-1", new Vector2Int(1, 0) }, { "road-2", new Vector2Int(2, 0) },
            { "road-3", new Vector2Int(3, 0) }, { "road-center-a", new Vector2Int(4, 0) }, { "road-center-b", new Vector2Int(5, 0) },
            { "road-crosswalk", new Vector2Int(6, 0) }, { "road-stop-line", new Vector2Int(7, 0) },
            { "sidewalk-brick-0", new Vector2Int(0, 1) }, { "sidewalk-brick-1", new Vector2Int(1, 1) }, { "curb-edge", new Vector2Int(2, 1) },
            { "curb-outer", new Vector2Int(3, 1) }, { "curb-inner", new Vector2Int(4, 1) }, { "sidewalk-grey", new Vector2Int(5, 1) },
            { "alley-0", new Vector2Int(6, 1) }, { "alley-1", new Vector2Int(7, 1) },
        };

        // bộ ô đường riêng của map (art/src/make_lz_road_tiles.py, LimeZu): có bó vỉa đủ 4 hướng, không lật ô
        Dictionary<string, Vector2Int> tileIdx = TILE;
        bool lzRoad;

        void LoadTiles()
        {
            string p = "tiles/tiles-road-" + (map.Remote ? "hoi_pho" : map.id); // đồi ma: đường đá thị trấn
            if (RealTime.On && Art.Has("tiles/tiles-road21-" + map.id)) p = "tiles/tiles-road21-" + map.id; // bản giờ thật: mấy map cũ thay mặt đường tự vẽ
            var idx = Art.Has(p) ? MiniJson.D(MiniJson.Parse(Art.Text("Art/" + p)), "tiles") : null;
            if (idx == null) { tilesImg = Art.Img("tiles/tiles-road"); return; } // map chưa có bộ riêng, hoặc bảng ô bị hỏng: xài bộ chung
            tilesImg = Art.Img(p);
            lzRoad = true;
            tileIdx = new Dictionary<string, Vector2Int>();
            foreach (var kv in idx)
            {
                var l = kv.Value as List<object>;
                tileIdx[kv.Key] = new Vector2Int(System.Convert.ToInt32(l[0]), System.Convert.ToInt32(l[1]));
            }
        }

        Img Tile(string name, string xf = "")
        {
            string key = name + "|" + xf;
            if (tcache.TryGetValue(key, out var im)) return im;
            var c = tileIdx[name];
            im = tilesImg.Sub(c.x * T, c.y * T, T, T).Xf(xf);
            tcache[key] = im;
            return im;
        }

        // Chuyển từ compose_sample_scene.ground(): vạch giữa, vạch qua đường, bó vỉa tự nối.
        // chụp kiểm tra va chạm (ShipperSaiGon.exe -shot ... -solid): ô tường tô đỏ
        public static readonly bool DebugSolid = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-solid") >= 0;
        Img redTile;

        Img Ground(int x, int y)
        {
            if (DebugSolid && Solid(TAt(x, y)))
            {
                if (redTile == null) { redTile = new Img(T, T); for (int i = 0; i < T * T; i++) redTile.px[i] = new Color32(220, 40, 40, 255); }
                return redTile;
            }
            if (IsRoad(x, y))
            {
                bool hr = y % BS < RW, vr = x % BS < RW, inter = hr && vr;
                if (hr && !inter)
                {
                    int m = x % BS;
                    if (m == 4 || m == 5 || m == BS - 2 || m == BS - 1) return Tile("road-crosswalk");
                    if (y % BS == 1) return Tile("road-center-a");
                    if (y % BS == 2) return Tile("road-center-b");
                }
                if (vr && !inter)
                {
                    int m = y % BS;
                    if (m == 4 || m == 5 || m == BS - 2 || m == BS - 1) return Tile("road-crosswalk", "t");
                    if (x % BS == 1) return Tile("road-center-a", "t");
                    if (x % BS == 2) return Tile("road-center-b", "t");
                }
                return Tile("road-" + ((x * 7 + y * 3) % 4));
            }
            bool n = IsRoad(x, y - 1), s = IsRoad(x, y + 1), w = IsRoad(x - 1, y), e = IsRoad(x + 1, y);
            if (lzRoad)
            {
                if (s && e) return Tile("outer-se");
                if (s && w) return Tile("outer-sw");
                if (n && e) return Tile("outer-ne");
                if (n && w) return Tile("outer-nw");
                if (s) return Tile("edge-s");
                if (n) return Tile("edge-n");
                if (e) return Tile("edge-e");
                if (w) return Tile("edge-w");
                if (IsRoad(x + 1, y + 1)) return Tile("inner-se");
                if (IsRoad(x - 1, y + 1)) return Tile("inner-sw");
                if (IsRoad(x + 1, y - 1)) return Tile("inner-ne");
                if (IsRoad(x - 1, y - 1)) return Tile("inner-nw");
            }
            else
            {
            if (s && e) return Tile("curb-outer");
            if (s && w) return Tile("curb-outer", "h");
            if (n && e) return Tile("curb-outer", "v");
            if (n && w) return Tile("curb-outer", "hv");
            if (s) return Tile("curb-edge");
            if (n) return Tile("curb-edge", "v");
            if (e) return Tile("curb-edge", "t");
            if (w) return Tile("curb-edge", "th");
            if (IsRoad(x + 1, y + 1)) return Tile("curb-inner");
            if (IsRoad(x - 1, y + 1)) return Tile("curb-inner", "h");
            if (IsRoad(x + 1, y - 1)) return Tile("curb-inner", "v");
            if (IsRoad(x - 1, y - 1)) return Tile("curb-inner", "hv");
            }
            byte v = TAt(x, y);
            if (v == AL) return Tile("alley-" + ((x + y) % 2));
            if (v == PZ && parkImg != null)
            {
                // cỏ công viên, chừa viền 1 ô và lối đi chữ thập 2 ô lát gạch xám
                int lx = x % BS - RW, ly = y % BS - RW;
                bool path = lx <= 0 || ly <= 0 || lx >= BS - RW - 1 || ly >= BS - RW - 1 || lx == 8 || lx == 9 || ly == 8 || ly == 9;
                if (!path)
                {
                    int k = (x * 5 + y * 3 + (x * y) % 7) % 4;
                    string key = "grass-" + k;
                    if (!tcache.TryGetValue(key, out var gi)) tcache[key] = gi = parkImg.Sub(k * T, 0, T, T);
                    return gi;
                }
            }
            if ((v == B || v == YD) && (map.town || map.Remote) && parkImg != null) // thị trấn: sau và giữa các nhà là sân cỏ
            {
                int k = (x * 5 + y * 3 + (x * y) % 7) % 4;
                string key = "grass-" + k;
                if (!tcache.TryGetValue(key, out var gi)) tcache[key] = gi = parkImg.Sub(k * T, 0, T, T);
                return gi;
            }
            if (v == GS || v == PZ) return Tile("sidewalk-grey");
            return Tile("sidewalk-brick-" + ((x + y) % 2));
        }

        void BakeGround()
        {
            LoadTiles();
            parkImg = Art.Has("tiles/tiles-park") ? Art.Img("tiles/tiles-park") : null;
            decalImg = Art.Img(canh == null ? "tiles/decals-road" : Art.Has("tiles/decals-road21-" + map.id) ? "tiles/decals-road21-" + map.id : "tiles/decals-road21"); // bản giờ thật: ổ gà, miếng vá ăn theo màu mặt đường mới
            var g = new Img(WPX, HPX);
            for (int ty = 0; ty < H; ty++)
                for (int tx = 0; tx < W; tx++)
                {
                    var t = Ground(tx, ty);
                    for (int j = 0; j < T; j++)
                        System.Array.Copy(t.px, j * T, g.px, (ty * T + j) * WPX + tx * T, T);
                }
            canh?.Ground(g, 0);
            void Decal(int col, float cx, float cy)
            {
                int x0 = Mathf.RoundToInt(cx) - 8, y0 = Mathf.RoundToInt(cy) - 8;
                for (int j = 0; j < 16; j++)
                    for (int i = 0; i < 16; i++)
                    {
                        var c = decalImg.px[j * decalImg.w + col * 16 + i];
                        int x = x0 + i, y = y0 + j;
                        if (c.a > 0 && x >= 0 && y >= 0 && x < WPX && y < HPX) g.px[y * WPX + x] = c;
                    }
            }
            foreach (var h in holes) Decal(0, h.x, h.y);
            foreach (var p in puddles) Decal(2, p.x, p.y);
            for (int i = 0; i < 30; i++) { var p = RoadSpot(); Decal(1, p.x, p.y); } // miếng vá chỉ để trang trí

            if (map.haunt) Fog(g);
            var tex = g.ToTex();
            var spr = Sprite.Create(tex, new Rect(0, 0, WPX, HPX), new Vector2(0f, 1f), 1f, 0, SpriteMeshType.FullRect);
            Art.SR("Ground", spr, 0, 0, -30000, root);
        }

        // ---------- Cây, đèn, CSGT, dây điện, cây xăng ----------
        void Tree(float x, float baseY)
        {
            var ts = Data.TreesFor(map.id);
            var name = ts[Ri(0, ts.Length - 1)];
            treeSrs.Add(Art.SR(name, Art.Spr("props/" + name, Art.Bottom), x, baseY, Art.Sort(baseY), root));
        }

        // Bản giờ thật: vỉa hè mép trên mỗi khối nằm sát mặt đường, cây cao 41-64 điểm trồng ở đó thì tán trùm nửa đường, che mất xe với đèn.
        // Thay hình bằng bụi, chậu, bồn bông thấp (LimeZu, art/src/make_bui_v23.py), mỗi khối một kiểu. Chỗ trồng, số thứ tự, số lần bốc ngẫu nhiên giữ y cũ để map không xê dịch.
        static readonly string[][] BuiTown = { new[] { "tron", "rao", "tron-hoa" }, new[] { "rao-hoa", "tron-la", "rao" }, new[] { "tron-hoa2", "nho-hoa", "tron" } };
        static readonly string[][] BuiPho = { new[] { "bon-hong", "chau-cao", "bon-trang" }, new[] { "chau2", "bon-cam", "chau" }, new[] { "chau-tang", "rao-hoa", "chau-tang" }, new[] { "nho", "bon-hong", "nho-hoa" } };
        static readonly string[][] BuiBien = { new[] { "bon-cam", "nho-hoa", "bon-trang" }, new[] { "rao-hoa", "bon-hong", "nho" } };
        static readonly string[][] BuiMoi = { new[] { "chau-cao", "rao", "chau-cao" }, new[] { "chau-tang", "bon-trang", "chau-tang" }, new[] { "rao-hoa", "chau2", "rao" } };
        void EdgeTree(Block b, int lx)
        {
            float x = (b.ox + lx + .5f) * T, y = (b.oy + 1) * T - 1;
            if (!RealTime.On || map.Remote) { Tree(x, y); return; }
            Ri(0, Data.TreesFor(map.id).Length - 1);
            var set = map.town ? BuiTown : map.id == "nuoc_len" ? BuiBien : map.id == "sao_mai" ? BuiMoi : BuiPho;
            var name = "bui/" + set[(b.ox / BS * 2 + b.oy / BS) % set.Length][lx / 5];
            treeSrs.Add(Art.SR(name, Art.Spr("props/" + name, Art.Bottom), x, y, Art.Sort(y), root));
        }

        // ---------- Cầu sang map bên cạnh ----------
        // Lối ra ở hàng đường ngang EXIT_J, sát rìa trái / phải. Map bên kia chưa mở thì có rào chắn (bật tắt theo cấp, xem Game.ExitCheck).
        public float ExitY0 => EXIT_J * BP;
        public float ExitY1 => EXIT_J * BP + RW * T;
        public bool HasExit(int side) => side < 0 ? Maps.Left >= 0 : Maps.Right >= 0;

        // đồi ma: nền phai màu, ngả xám tím như chìm trong sương
        static void Fog(Img g)
        {
            for (int i = 0; i < g.px.Length; i++)
            {
                var c = g.px[i]; if (c.a == 0) continue;
                int l = (c.r * 3 + c.g * 5 + c.b * 2) / 10;
                g.px[i] = new Color32((byte)((c.r + l) * 36 / 100 + 18), (byte)((c.g + l) * 36 / 100 + 18), (byte)((c.b + l) * 40 / 100 + 30), 255);
            }
        }

        // sông ngoài rìa map: kè đá sát đường, nước có sóng, bờ cỏ phía xa; có lối ra thì bắc cầu (mặt đường, lan can, bóng đổ)
        void BakeRiver(int side)
        {
            var img = new Img(MPX, HPX);
            Color32 C(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
            Color32 deep = C(0x2f5f86), mid = C(0x3f78a3), lite = C(0x6fa9cf), kè = Pal.ConcreteLight, kèD = Pal.Concrete;
            bool bridge = HasExit(side);
            bool beach = map.id == "nuoc_len" && (side > 0 || !bridge); // map biển: rìa phải là bãi cát + biển (bản 1.5: có cầu vượt biển bắc ngang)
            int y0 = EXIT_J * BP, y1 = y0 + RW * T; // mặt cầu
            Img own = null; if (canh != null) { own = new Img(MPX, HPX); canh.Ground(own, side < 0 ? -MT : W); if (map.haunt) Fog(own); }
            for (int y = 0; y < HPX; y++)
                for (int x = 0; x < MPX; x++)
                {
                    int d = side < 0 ? MPX - 1 - x : x; // khoảng cách tới mép map
                    Color32 c;
                    if (own != null && own.px[y * MPX + x].a > 0) c = own.px[y * MPX + x];
                    else if (beach) c = BeachPx(d, y, deep, mid, lite);
                    else if (d < 7) c = d == 6 ? Pal.Outline : ((y / 6 + (d < 3 ? 0 : 1)) % 2 == 0 ? kè : kèD); // kè
                    else if (d >= MPX - 9) c = d == MPX - 9 ? Pal.Outline : ((x * 7 + y * 3) % 11 == 0 ? Pal.LeafLight : Pal.Leaf); // bờ bên kia
                    else
                    {
                        float w = Mathf.Sin(y * .19f + d * .55f) + Mathf.Sin(y * .07f - d * .31f);
                        c = w > 1.75f ? lite : w > -.3f ? mid : deep;
                        if (d == 7 || d == MPX - 10) c = deep; // mép nước tối
                    }
                    if (bridge)
                    {
                        if (y >= y0 && y < y1) c = GroundPx(10 * T + (x % T), y); // mặt đường nối tiếp (giữa khối: không vạch qua đường)
                        else if (y >= y0 - 6 && y < y0 || y >= y1 && y < y1 + 6) // lan can
                        {
                            int ry = y < y0 ? y - (y0 - 6) : y - y1;
                            bool post = x % 14 < 3;
                            c = ry == 0 || ry == 5 || (post && (x % 14 == 0 || x % 14 == 2)) ? Pal.Outline : post ? Pal.White : ry == 2 ? Pal.ConcreteLight : Pal.Concrete;
                        }
                        else if (y >= y1 + 6 && y < y1 + 11 && d >= 7 && d < MPX - 9) c = Pal.A(deep, 255); // bóng cầu trên mặt nước
                    }
                    img.px[y * MPX + x] = c;
                }
            var spr = Sprite.Create(img.ToTex(), new Rect(0, 0, MPX, HPX), new Vector2(0f, 1f), 1f, 0, SpriteMeshType.FullRect);
            Art.SR("River", spr, side < 0 ? -MPX : WPX, 0, -30000, root);
        }

        // bãi biển: cát khô sát đường -> cát ướt -> bọt sóng lượn -> nước nông xanh ngọc -> biển sâu
        Color32 BeachPx(int d, int y, Color32 deep, Color32 mid, Color32 lite)
        {
            Color32 C(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
            Color32 sand = C(0xe8d3a0), sandD = C(0xd8bd85), wet = C(0xc9a872), foam = C(0xf4f8f6), shal = C(0x4fb8c4), shalL = C(0x7fd3d6);
            int shore = 40 + Mathf.RoundToInt(Mathf.Sin(y * .045f) * 5 + Mathf.Sin(y * .13f + 1f) * 2); // mép nước lượn
            if (d < 2) return d == 0 ? Pal.Outline : sandD; // viền vỉa hè
            if (d < shore - 6)
            {
                uint h = (uint)(d * 73856093 ^ y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h % 23 == 0 ? sandD : h % 41 == 0 ? Pal.White : sand; // lấm tấm hạt cát, vỏ sò
            }
            if (d < shore) return wet;
            if (d < shore + 2) return foam;
            float w = Mathf.Sin(y * .21f + d * .5f) + Mathf.Sin(y * .05f - d * .27f);
            if (d < shore + 22)
            {
                if (d == shore + 9 + Mathf.RoundToInt(Mathf.Sin(y * .09f) * 2)) return foam; // con sóng thứ 2
                return w > 1.4f ? shalL : shal;
            }
            if (d < shore + 30) return w > 1.2f ? shalL : mid;
            return w > 1.7f ? lite : w > -.4f ? mid : deep;
        }

        // Ô nào bị phần đặc của hình nhà che quá nửa thì thành tường (B); chỗ trống quanh nhà vẫn đi được, khỏi "tường ẩn".
        void Stamp(float left, float bottom, string shell)
        {
            var im = Art.Img("buildings/" + shell);
            int x0 = Mathf.RoundToInt(left), y0 = Mathf.RoundToInt(bottom) - im.h;
            var cnt = new Dictionary<int, int>();
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++)
                {
                    if (im.px[j * im.w + i].a < 128) continue;
                    int tx = Mathf.FloorToInt((x0 + i) / (float)T), ty = Mathf.FloorToInt((y0 + j) / (float)T);
                    if (tx < 0 || ty < 0 || tx >= W || ty >= H) continue;
                    int k = ty * W + tx;
                    cnt[k] = cnt.TryGetValue(k, out var n) ? n + 1 : 1;
                }
            foreach (var kv in cnt)
                if (kv.Value >= T * T / 2 && grid[kv.Key] == YD) grid[kv.Key] = B; // che quá nửa ô mới chặn: mép tường lệch hình tối đa 8 px
        }

        Color32 GroundPx(int x, int y)
        {
            var t = Ground(x / T, y / T);
            return t.px[(y % T) * T + x % T];
        }

        void BuildExits()
        {
            if (!Art.Has("props/barrier")) return;
            for (int s = 0; s < 2; s++)
            {
                if (!HasExit(s == 0 ? -1 : 1)) continue;
                float x = s == 0 ? -10 : WPX + 10;
                var holder = new GameObject("exit-bar").transform;
                holder.SetParent(root, false);
                for (int i = 0; i < 3; i++)
                {
                    float y = ExitY0 + 22 + i * 19;
                    Art.SR("barrier", Art.Spr("props/barrier", Art.Bottom), x, y, Art.Sort(y), holder);
                }
                exitBar[s] = holder.gameObject;
            }
        }

        void BuildProps()
        {
            foreach (var b in blocks)
            {
                if (b.park && map.haunt) { DoiMa.Graveyard(this, b); continue; }
                if (b.park && map.camp) { HoTrang.Campsite(this, b); continue; }
                if (b.park && map.noel) { PhoNoel.Plaza(this, b); continue; } // phố Noel: công viên là quảng trường cây thông (M8.cs) // hồ trăng: công viên là bãi cắm trại (M7.cs)
                if (b.park)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float tx = 2.5f + R() * 13, ty = 3.5f + R() * 13;
                        if ((int)tx == 8 || (int)tx == 9 || (int)ty == 8 || (int)ty == 9 || (int)ty == 10) continue; // không mọc giữa lối đi
                        if (tx > 10.5f && ty > 10.5f) continue; // góc đông nam: cầu thang xuống ga tàu điện (M5.cs)
                        if (tx > 1.5f && tx < 7.5f && ty > 5 && ty < 10) continue; // ghế đá cạnh lối đi (Bench.cs)
                        Tree((b.ox + tx) * T, (b.oy + ty) * T);
                        b.trees.Add(new Vector2((b.ox + tx) * T, (b.oy + ty) * T));
                    }
                    continue;
                }
                if ((map.town || map.Remote) && b.Normal) // sân vườn sau nhà: cây lấp chỗ trống quanh nhà thấp
                    for (int i = 0; i < 5; i++) Tree((b.ox + 2.5f + R() * 13) * T, (b.oy + 3.5f + R() * 5) * T);
                foreach (var lx in new[] { 3, 9, 14 }) if (R() < .55f) EdgeTree(b, lx);
                foreach (var lx in new[] { 0, 17 })
                    foreach (var ly in new[] { 4, 14 })
                        if (R() < .35f) Tree((b.ox + lx + .5f) * T, (b.oy + ly + 1) * T - 1);
                if (b.Normal && !map.town && !map.Remote) Wires(b); // dây điện giăng ngang miệng hẻm
                // xe đẩy hàng rong đứng ở góc vỉa hè phía nam (mặt đường lớn), tránh cửa nhà ở giữa dãy
                if (R() < .35f && !map.Remote)
                {
                    string cart = R() < .5f ? "cart-banhmi" : "cart-mia";
                    float cx = (b.ox + (R() < .5f ? 1.6f : 16.4f)) * T, cy = (b.oy + 18) * T - 2;
                    if (Art.Has("props/" + cart)) { Art.SR(cart, Art.Spr("props/" + cart, Art.Bottom), cx, cy, Art.Sort(cy), root); carts.Add((cart, new Vector2(cx, cy))); }
                }
            }

            // cây xăng: mái che đè lên xe đi phía sau ki-ốt
            float gx = (gasBlock.ox + 9) * T, gy = (gasBlock.oy + 2) * T;
            var gsr = Art.SR("gas-station", Art.Spr("buildings/gas-station", new Vector2(.5f, 1f)), gx, gy, Art.Sort(gy + 30), root);
            gsr.name = "gas-station";

            // đèn giao thông ở 4 góc mỗi ngã tư (giống prototype)
            { // đèn LimeZu: 4 khung nằm ngang (tắt, đỏ, vàng, xanh), neo đáy-giữa
                var lt = Art.Tex("props/traffic-light"); int lw = lt.width / 4, lh = lt.height;
                for (int i = 0; i < 4; i++) lightSpr[i] = Art.Spr("props/traffic-light", i * lw, 0, lw, lh, Art.Anchor(lw / 2, lh - 1, lw, lh));
            }
            polSpr[0] = Art.Idle("people/cop-baton"); polSpr[1] = Art.Idle("people/cop-stop");
            litSet.Clear();
            if (!map.Remote)
                for (int k = 1; k <= NBX - 1; k++) for (int j = 1; j <= NBY - 1; j++)
                    if (OnAxis(k, j)) foreach (var s in LightSpots(k * BP, j * BP)) if (TileAt(s.x, s.y - 2) == SW) { litSet.Add(Key(k, j)); break; }
            var polKeys = new List<int>();
            int nPol = map.Remote ? 0 : Mathf.Min(3, (NBX - 1) * (NBY - 1)); // ít hơn trước (5), đứng cố định ở ngã tư có đèn // map nhỏ (thị trấn) ít ngã tư; đồi ma không có CSGT
            { // CSGT chỉ đứng ở ngã tư có đèn; bốc bằng rng riêng để không làm lệch phần còn lại của map
                var lit = new List<int>();
                for (int k = 1; k <= NBX - 1; k++) for (int j = 1; j <= NBY - 1; j++) if (Lit(k, j)) lit.Add(Key(k, j));
                var pr = new System.Random(map.seed * 31 + 7);
                while (polKeys.Count < nPol && lit.Count > 0) { int i = pr.Next(lit.Count); polKeys.Add(lit[i]); lit.RemoveAt(i); }
            }
            for (int k = 0; k <= NBX; k++)
                for (int j = 0; j <= NBY; j++)
                {
                    float x0 = k * BP, y0 = j * BP;
                    // Mỗi hướng xe tới có 1 đèn, đặt trên vỉa hè BÊN PHẢI làn, ngay trước vạch qua đường:
                    // đèn đứng sát làn mình đang chạy là đèn của mình.
                    var spots = LightSpots(x0, y0);
                    foreach (var s in spots)
                    {
                        if (TileAt(s.x, s.y - 2) != SW || map.Remote || !Lit(k, j)) continue; // đồi ma, ngã tư nhỏ: không đèn
                        var sr = Art.SR("light", lightSpr[0], s.x, s.y, Art.Sort(s.y), root);
                        lights.Add(new TrafficLight { sr = sr, k = k, j = j, ew = s.ew });
                    }
                    int key = Key(k, j);
                    if (polKeys.Contains(key) && TileAt(x0 - 12, y0 - 10) == SW)
                        police[key] = Art.SR("police", polSpr[0][0], x0 - 14, y0 - 6, Art.Sort(y0 - 6), root);
                }
        }

        readonly Sprite[] lightSpr = new Sprite[4];
        readonly Sprite[][] polSpr = new Sprite[2][];
        readonly HashSet<int> whistling = new HashSet<int>();

        void Wires(Block b)
        {
            float xa = (b.ox + .5f) * T, xb = (b.ox + 17.5f) * T, baseY = (b.oy + 8) * T + 2;
            var pole = Art.Spr("props/wires", 100, 0, 18, 52, Art.Anchor(9, 50, 18, 52));
            Art.SR("pole", pole, xa, baseY, 20001, root);
            Art.SR("pole", pole, xb, baseY, 20001, root);
            float top = baseY - 50 + 3;
            var span = Art.Spr("props/wires", 0, 0, 64, 20, new Vector2(0f, 1f));
            var knot = Art.Spr("props/wires", 66, 0, 32, 24, new Vector2(0f, 1f));
            // 4 đoạn dây + 1 nút rối, dàn đều giữa hai cột
            float total = 4 * 64 + 32, x = xa - (total - (xb - xa)) / 2;
            int knotAt = Ri(1, 3);
            for (int i = 0; i < 5; i++)
            {
                bool isKnot = i == knotAt;
                Art.SR("wire", isKnot ? knot : span, x, isKnot ? top - 1 : top, 20000, root);
                x += isKnot ? 32 : 64;
            }
        }

        public void UpdateLights(float clock)
        {
            canh?.Tick(Time.deltaTime);
            foreach (var l in lights)
            {
                char c = LightAt(l.k, l.j, l.ew, clock);
                l.sr.sprite = lightSpr[c == 'r' ? 1 : c == 'y' ? 2 : 3];
            }
            foreach (var kv in police) // CSGT ngã tư đứng thở nhún
            {
                var a = polSpr[whistling.Contains(kv.Key) ? 1 : 0];
                kv.Value.sprite = a[Art.IdleF(a.Length, (kv.Key % 7) * .9f)];
            }
        }

        public void Whistle(int key, bool on)
        {
            if (!police.TryGetValue(key, out var sr)) return;
            if (on) whistling.Add(key); else whistling.Remove(key);
            sr.sprite = polSpr[on ? 1 : 0][0];
        }

        void BuildMini()
        {
            mini = new Img(W, H);
            for (int ty = 0; ty < H; ty++)
                for (int tx = 0; tx < W; tx++)
                {
                    byte v = grid[ty * W + tx];
                    Color32 c = v == RD ? Pal.Concrete : v == AL ? Pal.AsphaltLight : v == GS ? Pal.Orange : v == PZ ? Pal.Leaf : v == SW ? new Color32(0x6e, 0x2e, 0x26, 255) : Pal.AsphaltDeep;
                    mini.px[ty * W + tx] = c;
                }
        }

        // ---------- Va chạm ----------
        // Xe là 2 hình tròn bán kính 5.5 ở đầu và đuôi (±8 px theo hướng xe).
        public bool HitsWorld(float x, float y, float a)
        {
            float fx = Mathf.Cos(a), fy = Mathf.Sin(a);
            for (int s = -1; s <= 1; s += 2)
                if (HitsAt(x + fx * 8 * s, y + fy * 8 * s, 5.5f)) return true;
            return false;
        }

        // một điểm tròn bán kính r có đụng nhà, rào, mép bản đồ không (xe dùng 2 điểm đầu/đuôi, người đi bộ 1 điểm)
        public bool HitsAt(float cx, float cy, float r)
        {
            // ngoài rìa trái/phải chỉ có mặt cầu (TAt trả RD khi map bên kia đã mở), còn lại là sông
            if (cy < r || cy > HPX - r || cx < -MPX + r || cx > WPX + MPX - r) return true;
            foreach (var q in solids)
            {
                float qx = cx - Mathf.Clamp(cx, q.xMin, q.xMax), qy = cy - Mathf.Clamp(cy, q.yMin, q.yMax);
                if (qx * qx + qy * qy < r * r) return true;
            }
            for (int ty = Mathf.FloorToInt((cy - r) / T); ty <= Mathf.FloorToInt((cy + r) / T); ty++)
                for (int tx = Mathf.FloorToInt((cx - r) / T); tx <= Mathf.FloorToInt((cx + r) / T); tx++)
                {
                    if (!Solid(TAt(tx, ty))) continue;
                    float nx = Mathf.Clamp(cx, tx * T, tx * T + T), ny = Mathf.Clamp(cy, ty * T, ty * T + T);
                    if ((cx - nx) * (cx - nx) + (cy - ny) * (cy - ny) < r * r) return true;
                }
            return false;
        }
    }
}
