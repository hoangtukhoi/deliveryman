// Nhiều map (PLAN_DOISONG.md mục 2, 3): mỗi map giao hàng là một thành phố riêng dựng bằng code, nối nhau bằng cầu ở rìa trái/phải.
// Đứng map nào thì app chỉ phát đơn trong map đó; map xa trả nhiều tiền hơn. Map mở theo cấp shipper (XP mỗi đơn 1–5).
// Địa điểm hot trend (data/locations.json): mỗi ngày 1–2 chỗ lên trend, đơn tới đó nhiều hơn, có phụ phí, đường quanh đó kẹt.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class MapDef
    {
        public string id, name, desc;
        public int nbx = 4, nby = 5, seed, needLv, rent;
        public bool town; // thị trấn: không có đơn, không thuê trọ; có gara, shop, quán
        public bool haunt; // bản 1.7: Đồi Sương Mù. Không cầu nối (chỉ đi tàu đêm), không đơn, không trọ; nhà thưa, sân cỏ, nghĩa trang thay công viên
        public bool camp; // bản 1.7b: Hồ Trăng Rằm. Bãi cắm trại chỉ mở đêm rằm và mùa Trung Thu, đi tàu đêm
        public bool noel; // bản 1.7c: Phố Noel. Chỉ mở nửa đầu tháng Giáng Sinh (tới hết mùa lễ), đi tàu chiều tối
        public bool Remote => haunt || camp || noel; // map tách rời: không cầu, không đơn, không trọ, nhà thưa
        public bool NoOrders => town || Remote;
        public float pay = 1, flood = 1;
        public Vector2Int gas, park;
    }

    public static class Maps
    {
        // thứ tự trái -> phải: thị trấn ở rìa trái Phường Bến Mới
        public const int TOWN = 0, FIRST = 1; // FIRST: map giao hàng đầu tiên (có phòng trọ lúc mới chơi)
        public static MapDef[] All => _All.V;
        static readonly Tr<MapDef[]> _All = new Tr<MapDef[]>(() => new MapDef[]
        {
            new MapDef { id = "hoi_pho", name = Lang.T("Thị trấn Hội Phố"), nbx = 4, nby = 3, seed = 20261207, town = true, gas = new Vector2Int(2, 2), park = new Vector2Int(0, 2),
                desc = Lang.T("Gara, shop quần áo, đồ gia dụng, quán ăn. Không có đơn giao.") },
            new MapDef { id = "ben_moi", name = Lang.T("Phường Bến Mới"), nbx = 4, seed = 20261208, rent = 1200000, pay = 1f, gas = new Vector2Int(1, 2), park = new Vector2Int(3, 1),
                desc = Lang.T("Đường lớn, nhiều quán, đông xe.") },
            new MapDef { id = "hem_roi", name = Lang.T("Xóm Hẻm Rối"), nbx = 6, nby = 6, seed = 20261209, needLv = 2, rent = 1600000, pay = 1.15f, flood = 1.2f, gas = new Vector2Int(2, 3), park = new Vector2Int(0, 1),
                desc = Lang.T("Hẻm chằng chịt, chung cư cũ. Tiền ship +15%, XP +1 mỗi đơn.") },
            new MapDef { id = "nuoc_len", name = Lang.T("Biển Hạnh Phúc"), nbx = 6, nby = 4, seed = 20261210, needLv = 3, rent = 2000000, pay = 1.3f, flood = 1.8f, gas = new Vector2Int(1, 1), park = new Vector2Int(2, 3),
                desc = Lang.T("Phố biển nắng gió, triều lên là ngập. Tiền ship +30%, XP +1 mỗi đơn.") },
            // bản 1.5 (PLAN_1.5.md): thêm ở cuối để bản lưu cũ không lệch số thứ tự map
            new MapDef { id = "sao_mai", name = Lang.T("Phố Mới Sao Mai"), nbx = 5, nby = 4, seed = 20261219, needLv = 4, rent = 2400000, pay = 1.45f, flood = .4f, gas = new Vector2Int(3, 1), park = new Vector2Int(1, 2),
                desc = Lang.T("Khu đô thị mới bên kia cầu vượt biển: cao ốc, siêu thị, ga tàu điện. Tiền ship +45%, XP +1 mỗi đơn.") },
            // bản 1.7 (PLAN_1.7.md): không nối cầu với ai, chỉ đi bằng chuyến tàu đêm (Metro)
            new MapDef { id = "doi_suong_mu", name = Lang.T("Đồi Sương Mù"), nbx = 4, nby = 3, seed = 20261220, needLv = 5, haunt = true, gas = new Vector2Int(3, 2), park = new Vector2Int(0, 2),
                desc = Lang.T("Ngọn đồi lúc nào cũng mù sương, nhà cổ bỏ hoang, nghĩa trang cũ. Không có sóng điện thoại nên không có đơn. Chỉ có chuyến tàu đêm lên tới.") },
            new MapDef { id = "ho_trang_ram", name = Lang.T("Hồ Trăng Rằm"), nbx = 4, nby = 3, seed = 20261221, needLv = 4, camp = true, gas = new Vector2Int(3, 2), park = new Vector2Int(0, 2),
                desc = Lang.T("Bãi cắm trại bên hồ trong rừng thông. Chỉ mở đêm rằm (ngày 7, 14, 21...) và mùa Trung Thu. Lửa trại, thả đèn trời, ngắm trăng.") },
            new MapDef { id = "pho_noel", name = Lang.T("Phố Noel"), nbx = 4, nby = 3, seed = 20261222, needLv = 3, noel = true, gas = new Vector2Int(3, 2), park = new Vector2Int(1, 1),
                desc = Lang.T("Khu phố trang trí Giáng Sinh, cây thông khổng lồ giữa quảng trường. Chỉ mở nửa đầu tháng Giáng Sinh. Săn quà giấu khắp phố, chụp hình với ông già Noel.") },
        });
        public static int cur = FIRST, homeMap = FIRST;
        public static MapDef Cur => All[cur];
        /// <summary>lời tả map đang đứng. Bản giờ thật tính rằm theo lịch âm, và hồ mở thêm đợt cắm trại</summary>
        public static string CurDesc => RealTime.On && Cur.camp ? HoTrang.Trai ? Lang.T("Đợt cắm trại cuối hè. Lửa trại, chèo xuồng, câu cá, ngủ lều.") : Lang.T("Bãi cắm trại bên hồ trong rừng thông. Lửa trại, thả đèn trời, ngắm trăng.") : Cur.desc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cur = homeMap = FIRST; Level.Reset(); }

        public static bool Open(int i) => i >= 0 && i < All.Length && (AllOpen || Level.lv >= All[i].needLv || LeKhu.Mo(i)); // mùa lễ: chỗ chơi chính của lễ mở cho mọi cấp

        // nút test trong Cài đặt (chỉ có khi Game.TEST_KEYS bật): qua cầu sang mọi map không cần đủ cấp (lưu PlayerPrefs)
        public static bool AllOpen
        {
            get => Game.TEST_KEYS && UnityEngine.PlayerPrefs.GetInt("test_all_maps", 0) == 1;
            set { UnityEngine.PlayerPrefs.SetInt("test_all_maps", value ? 1 : 0); UnityEngine.PlayerPrefs.Save(); }
        }

        // map bên trái / phải (-1 = không có)
        public static int Left => All[cur].Remote ? -1 : cur - 1;
        public static int Right => cur + 1 < All.Length && !All[cur].Remote && !All[cur + 1].Remote ? cur + 1 : -1;
        public static string NameOf(int i) => i >= 0 && i < All.Length ? All[i].name : "?";

        // tương thích chỗ cũ: mọi chỗ trong map đang đứng đều giao được
        public static MapDef At(float x) => Cur;
        public static bool IsOpen(float x) => true;
        public static List<Lot> OpenLots(World w) => w.custLots;
    }

    // Cấp shipper: tối đa cấp 6 (PLAN_1.2 phần B), mỗi cấp mở một thứ rõ ràng (Life.Perks).
    public static class Level
    {
        public static int lv = 1, xp;
        public const int MAX = 6;
        static readonly int[] NeedOf = { 0, 43, 46, 100, 150, 200 };
        public static int Need => lv < MAX ? NeedOf[Mathf.Max(1, lv)] : 0;
        public static void Reset() { lv = 1; xp = 0; }

        // XP một đơn giao xong: 1 + đúng giờ + 5 sao + đơn khó + map xa
        public static int Of(Order o, bool onTime, int stars)
        {
            bool hard = o.it.urgent || o.it.frag >= .6f || o.it.spill >= .8f || o.title != null;
            return 1 + (onTime ? 1 : 0) + (stars >= 5 ? 1 : 0) + (hard ? 1 : 0) + (Maps.cur > Maps.FIRST ? 1 : 0);
        }

        public static void Add(Game g, int n)
        {
            if (lv >= MAX) { xp = 0; return; }
            xp += n;
            while (lv < MAX && xp >= Need)
            {
                xp -= Need;
                lv++;
                string extra = "";
                for (int i = 0; i < Maps.All.Length; i++)
                    if (Maps.All[i].needLv == lv) if (!Maps.All[i].camp && !Maps.All[i].noel) extra = Maps.All[i].haunt ? Lang.T(" · Chuyến tàu đêm lên ") + Maps.All[i].name + Lang.T(" đã chạy!") : Lang.T(" · Cầu sang ") + Maps.All[i].name + Lang.T(" đã mở!");
                g.ui.Toast(Lang.T("Lên cấp ") + lv + "!" + extra);
                g.ui.Float(g.P.x, g.P.y - 40, Lang.T("Cấp ") + lv + "!", Pal.TealLight);
                Sfx.Play("win");
                Life.LeveledUp(lv);
            }
            if (lv >= MAX) xp = 0;
        }
    }

    public class Place
    {
        public string id, name, type;
        public float weight = 3;
        public int surge = 10000, radius = 5;
        public Lot lot;
    }

    public static class Trends
    {
        public static readonly List<Place> places = new List<Place>();
        public static readonly List<Place> hot = new List<Place>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { places.Clear(); hot.Clear(); }

        public static int StableHash(string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }

        public static void Init(World w)
        {
            places.Clear();
            var ta = Resources.Load<TextAsset>("Data/locations");
            if (ta == null) return;
            var root = Lang.Json(ta.text) as Dictionary<string, object>;
            var list = MiniJson.L(root, "locations");
            if (list == null) return;
            foreach (var o in list)
            {
                var d = o as Dictionary<string, object>;
                string id = MiniJson.S(d, "id");
                if (id == null || id.StartsWith("vi_du")) continue;
                var tr = MiniJson.D(d, "trend");
                var p = new Place
                {
                    id = id, name = MiniJson.S(d, "name", id), type = MiniJson.S(d, "type", "house"),
                    weight = (float)MiniJson.N(tr, "order_weight_bonus", 3), surge = (int)MiniJson.N(tr, "surge_pay", 10000),
                    radius = (int)MiniJson.N(tr, "traffic_radius", 5),
                };
                // cùng cách chọn nhà với Story: điểm giao có tên trong events.json trùng id sẽ trùng chỗ
                p.lot = w.named.TryGetValue(id, out var own) ? own : w.custLots[StableHash(id) % w.custLots.Count];
                places.Add(p);
            }
        }

        // mỗi sáng (và khi qua map): 1–2 địa điểm trong map lên trend
        public static void Plan(int day)
        {
            hot.Clear();
            if (Maps.Cur.NoOrders) return; // thị trấn, đồi ma: không có đơn
            var pool = new List<Place>(places);
            var r = new System.Random(day * 7919 + 13 + Maps.cur * 101);
            int n = Mathf.Min(pool.Count, day <= 1 ? 1 : 1 + r.Next(2));
            for (int i = 0; i < n; i++)
            {
                var p = pool[r.Next(pool.Count)];
                pool.Remove(p);
                hot.Add(p);
            }
        }

        public static bool IsHot(string id) => hot.Exists(p => p.id == id);

        public static string Today() => hot.Count == 0 ? "–" : string.Join(", ", hot.ConvertAll(p => p.name));

        // chọn điểm giao là địa điểm hot (xác suất theo order_weight_bonus)
        public static Place RollDest()
        {
            foreach (var p in hot) if (Random.value < p.weight * .07f) return p;
            return null;
        }

        // hệ số tốc độ xe NPC quanh địa điểm hot (kẹt xe)
        public static float Slow(float x, float y)
        {
            float k = 1;
            foreach (var p in hot)
            {
                float r = p.radius * World.T, d = Vector2.Distance(new Vector2(x, y), p.lot.door);
                if (d < r) k = Mathf.Min(k, .45f + .55f * d / r);
            }
            return k;
        }
    }
}
