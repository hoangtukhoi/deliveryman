// Thị trấn Hội Phố (PLAN_DOISONG.md mục 10): gara (nâng cấp xe, đồ cho xe), shop quần áo (áo khoác, mũ, thùng: mỗi món một màu), đồ gia dụng (đồ cho phòng trọ).
// Màn mua dùng chung GridShop (bảng gỗ cam). Đồ phòng trọ vẽ trong Home.cs, ảnh props/room-<mã> (Gemini, art/src/make_room_props.py).
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class SkinDef
    {
        public string id, name;
        public int price;
        public bool fest; // bộ mùa lễ, không bán bằng tiền
        public Color32 d, m, l; // thay 3 màu xanh ngọc (đậm, vừa, sáng) của một món
        public Color32[] Set => new[] { d, m, l };
    }

    public class FurnDef
    {
        public string id, name, desc;
        public int price, bed, box; // bed: 1 nệm, 2 giường; box: 1 thùng xốp, 2 tủ lạnh (Kitchen.boxLv)
        public int x, y;            // chỗ đặt trong phòng: giữa đáy ảnh (toạ độ phòng 640x360)
        public bool under;          // nằm dưới chân người (thảm)
        public bool gift;           // không bán: được tặng hoặc tự kiếm
        public string set;          // bản 2.1: thuộc bộ nào của Chợ Đồ Cũ ("kv" = kỷ vật), null = đồ của các bản trước
        public bool wall;           // treo tường (đồ bản 2.1; đồ cũ xem Room.Wall)
    }

    public static class Town
    {
        static Color32 H(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        public static SkinDef[] Skins => _Skins.V;
        static readonly Tr<SkinDef[]> _Skins = new Tr<SkinDef[]>(() => new SkinDef[]
        {
            new SkinDef { id = "teal", name = Lang.T("xanh ngọc"), price = 0, d = H(0x0f5a58), m = H(0x1b9a8a), l = H(0x62d0b7) },
            new SkinDef { id = "red", name = Lang.T("đỏ cờ"), price = 250000, d = H(0x6e1f22), m = H(0xc23b3b), l = H(0xec6a50) },
            new SkinDef { id = "orange", name = Lang.T("cam cháy"), price = 250000, d = H(0x7a3812), m = H(0xdf7a2c), l = H(0xf6ab48) },
            new SkinDef { id = "blue", name = Lang.T("xanh biển"), price = 300000, d = H(0x1d3f73), m = H(0x3a6fc4), l = H(0x7fb0ee) },
            new SkinDef { id = "yellow", name = Lang.T("vàng chanh"), price = 300000, d = H(0x7d5f12), m = H(0xd9b23a), l = H(0xf6df92) },
            new SkinDef { id = "green", name = Lang.T("xanh lá"), price = 300000, d = H(0x24502a), m = H(0x4c9649), l = H(0x8dc65c) },
            new SkinDef { id = "purple", name = Lang.T("tím mộng mơ"), price = 450000, d = H(0x3d2357), m = H(0x7048a0), l = H(0xa985d6) },
            new SkinDef { id = "pink", name = Lang.T("hồng phấn"), price = 450000, d = H(0x7a2a4f), m = H(0xd0558f), l = H(0xf29ac0) },
            new SkinDef { id = "black", name = Lang.T("đen ngầu"), price = 600000, d = H(0x2e2c35), m = H(0x45434d), l = H(0x7d7b84) },
            new SkinDef { id = "gold", name = Lang.T("vàng kim Lão làng"), price = 0, d = H(0x8a5a10), m = H(0xf2b21c), l = H(0xffec8a) }, // chỉ cấp 6 mới mặc được
            // bộ mùa lễ: đổi vé ở hội chợ (Fair.cs), có rồi mới hiện trong shop
            new SkinDef { id = "trung-thu", name = Lang.T("đêm trăng"), fest = true, d = H(0x1c2350), m = H(0x34448a), l = H(0xffe08a) },
            new SkinDef { id = "bi-ngo", name = Lang.T("bí đỏ"), fest = true, d = H(0x3a1d52), m = H(0xe0701c), l = H(0xffb84a) },
            new SkinDef { id = "noel", name = Lang.T("ông già Noel"), fest = true, d = H(0x8a1520), m = H(0xd23a3a), l = H(0xffffff) },
            new SkinDef { id = "ngay-tet", name = Lang.T("ngày Tết"), fest = true, d = H(0xa01818), m = H(0xd8262a), l = H(0xffd24a) },
        });
        public static bool Locked(int i) => Skins[i].id == "gold" && Level.lv < Level.MAX;

        public static FurnDef[] Furn => _Furn.V;
        /// <summary>mọi món bày được trong phòng: Furn rồi tới đồ Chợ Đồ Cũ và kỷ vật (Market.cs)</summary>
        public static FurnDef[] All => _All.V;
        static readonly Tr<FurnDef[]> _All = new Tr<FurnDef[]>(() => Market.With(Furn));
        public static FurnDef Def(string id) => System.Array.Find(All, f => f.id == id);
        static readonly Tr<FurnDef[]> _Furn = new Tr<FurnDef[]>(() => new FurnDef[]
        {
            new FurnDef { id = "nem", name = Lang.T("Nệm mút"), price = 350000, bed = 1, x = 93, y = 228, desc = Lang.T("Thay chiếu. Ngủ hồi 14 sức khỏe (chiếu 10).") },
            new FurnDef { id = "giuong", name = Lang.T("Giường gỗ"), price = 1200000, bed = 2, x = 93, y = 234, desc = Lang.T("Ngủ hồi 18 sức khỏe.") },
            new FurnDef { id = "quat", name = Lang.T("Quạt đứng"), price = 250000, x = 246, y = 168, desc = Lang.T("Ngủ mát: hồi thêm 4 sức khỏe.") },
            new FurnDef { id = "bep-doi", name = Lang.T("Bếp ga đôi"), price = 600000, x = 582, y = 159, desc = Lang.T("Nấu nhanh hơn: 20 phút một nồi thay vì 30.") },
            new FurnDef { id = "ban-ghe", name = Lang.T("Bàn xếp, ghế nhựa"), price = 200000, x = 354, y = 258, desc = Lang.T("Ăn món nhà nấu ở bàn: thêm 5 độ no.") },
            new FurnDef { id = "thung-xop", name = Lang.T("Thùng xốp đá"), price = 60000, box = 1, desc = Lang.T("Giữ đồ tươi thêm 1 đêm, rau 2 đêm.") },
            new FurnDef { id = "tu-lanh", name = Lang.T("Tủ lạnh cũ"), price = 900000, box = 2, desc = Lang.T("Đồ tươi 3 đêm, rau 4 đêm, món nấu để được tới mai.") },
            new FurnDef { id = "lich", name = Lang.T("Lịch treo tường"), price = 40000, x = 246, y = 90, desc = Lang.T("Đứng gần bấm E: xem ngày đóng trọ, đóng sớm được.") },
            new FurnDef { id = "tranh", name = Lang.T("Tranh phong cảnh"), price = 180000, x = 108, y = 90, desc = Lang.T("Trang trí phòng.") },
            new FurnDef { id = "poster", name = Lang.T("Poster xe máy"), price = 60000, x = 506, y = 92, desc = Lang.T("Trang trí phòng.") },
            new FurnDef { id = "long-den", name = Lang.T("Lồng đèn đỏ"), price = 80000, x = 51, y = 78, desc = Lang.T("Trang trí phòng.") },
            new FurnDef { id = "cay-canh", name = Lang.T("Chậu cây"), price = 120000, x = 582, y = 330, desc = Lang.T("Trang trí phòng.") },
            new FurnDef { id = "den", name = Lang.T("Đèn ngủ"), price = 150000, x = 162, y = 192, desc = Lang.T("Trang trí phòng.") },
            new FurnDef { id = "tham", name = Lang.T("Thảm tròn"), price = 220000, x = 354, y = 282, under = true, desc = Lang.T("Trang trí phòng.") },
            // đồ tặng: khách quen, Dì Nga, sân khấu biển, túi mù
            new FurnDef { id = "tranh-be-na", gift = true, name = Lang.T("Tranh Bé Na vẽ"), x = 60, y = 306, desc = Lang.T("Bé Na vẽ chú shipper có áo choàng.") },
            new FurnDef { id = "dong-ho", gift = true, name = Lang.T("Đồng hồ quả lắc"), x = 198, y = 150, desc = Lang.T("Đồng hồ cũ của Bà Tư, chạy vẫn đúng.") },
            new FurnDef { id = "ke-sach", gift = true, name = Lang.T("Kệ sách của Lan"), x = 570, y = 252, desc = Lang.T("Có tập thơ Lan ký tặng.") },
            new FurnDef { id = "cup-dai-ca", gift = true, name = Lang.T("Cúp Đại Ca"), x = 252, y = 330, desc = Lang.T("Gà đẹp trai nhất xóm.") },
            new FurnDef { id = "cay-sanh", gift = true, name = Lang.T("Chậu cây của chị Mai"), x = 420, y = 330, desc = Lang.T("Sống khỏe, không cần thang máy.") },
            new FurnDef { id = "guitar", gift = true, name = Lang.T("Đàn guitar"), x = 474, y = 330, desc = Lang.T("Dì Nga cho vì đóng trọ đúng hẹn.") },
            new FurnDef { id = "loa-keo", gift = true, name = Lang.T("Loa kéo"), x = 528, y = 330, desc = Lang.T("Phần thưởng sân khấu biển.") },
            new FurnDef { id = "ke-do-choi", gift = true, name = Lang.T("Kệ túi mù"), x = 126, y = 324, desc = Lang.T("Đủ bộ túi mù, đáng tự hào.") },
            // bản 1.3: sạp lễ và quầy đổi vé hội chợ
            new FurnDef { id = "den-ca-chep", gift = true, name = Lang.T("Lồng đèn cá chép"), x = 441, y = 72, desc = Lang.T("Cá chép giấy kiếng, thắp lên vảy lấp lánh.") },
            new FurnDef { id = "den-ong-sao", gift = true, name = Lang.T("Đèn ông sao"), x = 177, y = 96, desc = Lang.T("Năm cánh, treo đầu giường cho mơ đẹp.") },
            new FurnDef { id = "ma-treo", gift = true, name = Lang.T("Con ma treo tường"), x = 582, y = 96, desc = Lang.T("Nửa đêm nó đung đưa, chắc tại quạt.") },
            new FurnDef { id = "dau-bi", gift = true, name = Lang.T("Đầu bí đỏ"), x = 198, y = 324, desc = Lang.T("Cười cả ngày không mỏi miệng.") },
            new FurnDef { id = "vong-noel", gift = true, name = Lang.T("Vòng nguyệt quế"), x = 330, y = 84, desc = Lang.T("Treo cửa sổ cho ra dáng Noel.") },
            new FurnDef { id = "cau-doi", gift = true, name = Lang.T("Câu đối đỏ"), x = 330, y = 120, desc = Lang.T("Một vế chúc tiền vô, một vế chúc đường thông.") },
            new FurnDef { id = "cay-thong", gift = true, name = Lang.T("Cây thông Noel"), x = 216, y = 258, desc = Lang.T("Đèn nháy quanh năm, Dì Nga hỏi tiền điện hoài.") },
            new FurnDef { id = "cay-mai", gift = true, name = Lang.T("Chậu mai vàng"), x = 516, y = 264, desc = Lang.T("Nở đúng mùng Một, y như trong quảng cáo.") },
            new FurnDef { id = "gau-bong", gift = true, name = Lang.T("Gấu bông lớn"), x = 93, y = 180, desc = Lang.T("Chiếm nửa cái giường mà không trả tiền trọ.") },
            new FurnDef { id = "be-ca", gift = true, name = Lang.T("Hồ cá vàng"), x = 420, y = 208, desc = Lang.T("Mấy con vớt ở hội chợ, giờ mập ú.") },
            // bản 1.6: mèo phố theo về (Cats.cs), chỗ nằm theo Cats.RoomSpots
            new FurnDef { id = "meo-muop", gift = true, name = Lang.T("Mèo Mướp"), x = 235, y = 172, desc = Lang.T("Mèo cam ở Hội Phố, ngủ trên nồi cơm điện cho ấm.") },
            new FurnDef { id = "meo-ba-tam", gift = true, name = Lang.T("Mèo Bà Tám"), x = 430, y = 170, desc = Lang.T("Bà chủ thật sự của phòng trọ này.") },
            new FurnDef { id = "meo-mun", gift = true, name = Lang.T("Mèo Mun"), x = 476, y = 204, desc = Lang.T("Từ hồi về đây, bạn thấy đỡ xui hẳn.") },
            new FurnDef { id = "meo-tro", gift = true, name = Lang.T("Mèo Xám Tro"), x = 160, y = 252, desc = Lang.T("Ngáp nhiều hơn cả bạn.") },
            new FurnDef { id = "meo-dai-ca", gift = true, name = Lang.T("Mèo Đại Ca Hẻm"), x = 214, y = 284, desc = Lang.T("Giải nghệ giang hồ, giờ chỉ đòi pate.") },
            new FurnDef { id = "meo-bong", gift = true, name = Lang.T("Mèo Bông"), x = 262, y = 226, desc = Lang.T("Rụng lông khắp nệm, mà dễ thương nên thôi.") },
            new FurnDef { id = "meo-ca-kho", gift = true, name = Lang.T("Mèo Cá Khô"), x = 404, y = 252, desc = Lang.T("Ốm nhom ngày xưa, giờ tròn quay.") },
            new FurnDef { id = "meo-muoi", gift = true, name = Lang.T("Mèo Muối"), x = 478, y = 284, desc = Lang.T("Thỉnh thoảng còn rơi ra hạt cát.") },
            new FurnDef { id = "meo-sushi", gift = true, name = Lang.T("Mèo Sushi"), x = 504, y = 240, desc = Lang.T("Chê pate rẻ tiền. Vẫn ăn hết.") },
            // bản 1.7: Đồi Sương Mù (Tiệm Bí Ngô, Biệt thự Bà Bảy), hình từ bộ Halloween LimeZu
            new FurnDef { id = "den-bi-ngo-lon", gift = true, name = Lang.T("Đèn bí đỏ Bà Bảy"), x = 306, y = 330, desc = Lang.T("Cười toe toét, đêm nào cũng tự sáng dù không cắm điện.") },
            new FurnDef { id = "vac-xanh", gift = true, name = Lang.T("Vạc canh xanh"), x = 546, y = 306, desc = Lang.T("Sôi lục bục không cần lửa. Dì Nga hỏi nấu gì, bạn nói canh rau má.") },
            new FurnDef { id = "mang-nhen", gift = true, name = Lang.T("Mạng nhện giăng góc"), x = 600, y = 66, desc = Lang.T("Giăng sẵn, khỏi chờ nhện thật.") },
            // bản 2.0: khách ghé phòng tặng (Guests.cs), giấy khen của xóm (Xom.cs), sổ làm quen (Quen.cs)
            new FurnDef { id = "binh-bong", gift = true, name = Lang.T("Bình bông xanh"), x = 300, y = 196, desc = Lang.T("Dì Nga đem qua cho sáng phòng.") },
            new FurnDef { id = "ban-tra", gift = true, name = Lang.T("Bàn trà thấp"), x = 372, y = 190, desc = Lang.T("Ông Sáu ngồi uống trà ở bàn này ba chục năm.") },
            new FurnDef { id = "hu-dua", gift = true, name = Lang.T("Hũ dưa cải"), x = 480, y = 216, desc = Lang.T("Cô Út muối. Dưa hết rồi, cái hũ thì còn.") },
            new FurnDef { id = "ca-go", gift = true, name = Lang.T("Cá gỗ treo tường"), x = 414, y = 96, desc = Lang.T("Chú Tư Râu đẽo bằng gỗ mít, hết một mùa mưa.") },
            new FurnDef { id = "day-sao", gift = true, name = Lang.T("Dây đèn sao"), x = 141, y = 66, desc = Lang.T("My cho. Mấy con mèo ngồi ngó cả tối.") },
            new FurnDef { id = "trong", gift = true, name = Lang.T("Trống nhỏ"), x = 60, y = 264, desc = Lang.T("Duy gửi giữ giùm, trống đánh lân hồi cấp hai.") },
            new FurnDef { id = "van-truot", gift = true, name = Lang.T("Ván trượt cũ"), x = 60, y = 330, desc = Lang.T("Của Long hồi mười sáu tuổi.") },
            new FurnDef { id = "anh-chieu", gift = true, name = Lang.T("Ảnh chiều bến sông"), x = 456, y = 60, desc = Lang.T("Anh Phúc chụp lúc bạn vừa chạy khỏi khung hình.") },
            new FurnDef { id = "den-cay", gift = true, name = Lang.T("Đèn cây"), x = 150, y = 288, desc = Lang.T("Chị Thảo dọn nhà cho lại, ánh sáng vàng dịu.") },
            new FurnDef { id = "moc-ao", gift = true, name = Lang.T("Cây móc áo"), x = 222, y = 186, desc = Lang.T("Cô Ba vé số cho, treo áo mưa mau khô hẳn.") },
            new FurnDef { id = "robot-tit", gift = true, name = Lang.T("Robot của Tít"), x = 170, y = 234, desc = Lang.T("Gãy tay một lần, dán lại rồi, chắc lắm.") },
            new FurnDef { id = "den-bao", gift = true, name = Lang.T("Đèn bão đỏ"), x = 162, y = 156, desc = Lang.T("Theo anh Tư từ hồi đi giao đêm năm 1995.") },
            new FurnDef { id = "dia-cau", gift = true, name = Lang.T("Quả địa cầu"), x = 516, y = 210, desc = Lang.T("Chú Năm Lều chấm bút đỏ mấy chỗ đã tới.") },
            new FurnDef { id = "linh-go", gift = true, name = Lang.T("Lính gỗ"), x = 270, y = 150, desc = Lang.T("Ông Noel để lại canh cửa quanh năm.") },
            new FurnDef { id = "giay-khen", gift = true, name = Lang.T("Giấy khen của xóm"), x = 200, y = 60, desc = Lang.T("Bà con cùng ký tên, có chữ ai cũng nắn nót.") },
            new FurnDef { id = "bang-ghim", gift = true, name = Lang.T("Bảng ghim hình"), x = 540, y = 60, desc = Lang.T("Dì Nga cho để ghim hình phố.") },
            new FurnDef { id = "meo-boss", gift = true, name = Lang.T("Mèo Boss"), x = 380, y = 212, desc = Lang.T("Ngồi ghế đẹp nhất phòng, họp với ai không biết.") },
        });

        // quần áo: 3 món, mỗi món chọn 1 màu trong Skins (0 = đồng phục xanh ngọc, có sẵn)
        public static string[] SlotName => _SlotName.V;
        static readonly Tr<string[]> _SlotName = new Tr<string[]>(() => new string[] { Lang.T("Áo khoác"), Lang.T("Nón bảo hiểm"), Lang.T("Thùng hàng") });
        static readonly float[] SlotMul = { 1f, .6f, .5f };
        static string[] SlotDesc => _SlotDesc.V;
        static readonly Tr<string[]> _SlotDesc = new Tr<string[]>(() => new string[]
        {
            Lang.T("Áo khoác shipper có sọc phản quang. Thấy rõ trên lưng khi chạy xe và khi đi bộ."),
            Lang.T("Nón bảo hiểm nửa đầu có kiếng. Đội cả lúc chạy xe lẫn đi bộ."),
            Lang.T("Thùng hàng sau xe, sơn lại màu. Thấy cả khi dựng xe."),
        });
        public static readonly int[] wear = new int[3];
        static int clothTab;
        public static readonly HashSet<string> skins = new HashSet<string>(), furn = new HashSet<string>(); // skins: "món:màu" đã mua

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();

        public static void Reset() { for (int i = 0; i < 3; i++) wear[i] = 0; skins.Clear(); furn.Clear(); clothTab = 0; Apply(); }

        public static bool Has(string id) => furn.Contains(id);
        public static int BedLv => Has("giuong") ? 2 : Has("nem") ? 1 : 0;
        public static float CookMul => Has("bep-doi") ? 2f / 3f : 1f;

        // ---------- gara: nâng cấp xe và đồ đi đường (đồ ăn, vé số bán ở tạp hóa) ----------
        static readonly string[] GarageBag = { "can", "kit", "poncho" };
        public static int garageTab;
        public static void Garage(Game g)
        {
            var gs = new GridShop(g, Lang.T("Gara Hội Phố"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                if (garageTab == 1) { Race.GarageItems(g, l); return l; } // bản 1.4: tab sơn xe
                for (int i = 0; i < Upgrades.Defs.Count; i++)
                {
                    int ii = i;
                    var d = Upgrades.Defs[i];
                    bool max = Upgrades.Maxed(i);
                    int lv = Upgrades.lv[i];
                    l.Add(new GridItem
                    {
                        icon = d.id, name = max ? d.lvName[lv] : d.lvName[lv + 1], tag = d.id,
                        desc = max ? d.name + Lang.T(": đang dùng loại xịn nhất.") : d.name + Lang.T(" · đang có: ") + d.lvName[lv] + Lang.T(". Nâng lên ") + d.lvName[lv + 1] + ": " + d.desc[lv] + ".",
                        price = max ? -1 : d.price[lv], off = max,
                        act = () =>
                        {
                            if (Upgrades.Maxed(ii)) return Lang.T("Loại xịn nhất rồi");
                            int p = d.price[Upgrades.lv[ii]];
                            if (g.money < p) return Lang.T("Không đủ tiền");
                            g.money -= p; Upgrades.lv[ii]++;
                            Sfx.Play("cash");
                            if (d.id == "bike") g.P.Reskin(); // đổi hình xe
                            g.ui.Toast(Lang.T("Đã lắp ") + d.lvName[Upgrades.lv[ii]] + "!");
                            return null;
                        },
                    });
                }
                for (int i = 0; i < Bag.Defs.Length; i++)
                {
                    int ii = i;
                    var b = Bag.Defs[i];
                    if (b.price <= 0 || System.Array.IndexOf(GarageBag, b.id) < 0) continue; // gara chỉ bán đồ cho xe
                    l.Add(new GridItem { icon = Icons.OfBag(b.id), name = b.name, desc = b.desc, price = b.price, count = Bag.n[i] > 0 ? Bag.n[i] : -1, many = q => Bag.Buy(g, ii, q), most = () => Bag.MaxBuy(g, ii, b.price) });
                }
                return l;
            });
            gs.side = BikeView;
            gs.tabs = new[] { Lang.T("Nâng cấp"), Lang.T("Sơn xe") }; gs.tab = garageTab;
            gs.onTab = t => garageTab = t;
            g.ui.minigame = gs;
            Sfx.Play("select");
        }

        // khung bên phải của gara: xe đang chạy; chọn ô xe máy thì thấy thêm xe sau khi nâng
        static void BikeView(Ui u, RectInt r, GridItem it)
        {
            var c = u.c;
            var cream = new Color32(255, 238, 212, 255);
            int cur = Upgrades.Bike, bi = Upgrades.Defs.FindIndex(d => d.id == "bike");
            var names = Upgrades.Defs[bi].lvName;
            bool next = it?.tag as string == "bike" && !Upgrades.Maxed(bi);
            int feet = r.y + 40 + 36 * 3 + 8;
            c.TextOutlined(u.F12, Lang.T("Xe của mình"), r.x + 12, r.y + 6, Pal.White, 0);
            var o = new Color32[3][];
            for (int k = 0; k < 3; k++) o[k] = Art.outfit[k];
            string key = Art.outfitId;
            int x0 = next ? r.x + r.width / 4 : r.x + r.width / 2;
            if (it?.tag is PaintDef pd) // ô sơn xe: xem thử màu đó
            {
                TopView.Blit(c, Art.Outfitted(BikeView(cur), o, key, pd.ramp, pd.id), x0, feet, 3);
                c.TextOutlined(u.F10, pd.name, x0, feet + 8, Pal.WallYLight, 1);
            }
            else
            {
                TopView.Blit(c, Art.Outfitted(BikeView(cur), o, key), x0, feet, 3);
                c.TextOutlined(u.F10, names[cur], x0, feet + 8, cream, 1);
            }
            if (next)
            {
                int x1 = r.x + r.width * 3 / 4;
                c.TextOutlined(u.F12, ">>", r.x + r.width / 2, feet - 60, Pal.WallYLight, 1);
                TopView.Blit(c, Art.Outfitted(BikeView(cur + 1), o, key), x1, feet, 3);
                c.TextOutlined(u.F10, names[cur + 1], x1, feet + 8, Pal.WallYLight, 1);
            }
            int ty = feet + 30;
            c.TextOutlined(u.F10, Lang.T("Xăng: ") + Mathf.RoundToInt(Game.I.P.fuel) + Lang.T("% · Túi đồ: ") + Bag.Used + Lang.T("/8 ô"), r.x + 14, ty, cream, 0);
        }

        // ---------- shop quần áo: áo khoác, mũ bảo hiểm, thùng hàng, mỗi món đổi màu riêng ----------
        public static int Price(int slot, int i) => Mathf.RoundToInt(Skins[i].price * SlotMul[slot] / 10000f) * 10000;
        public static bool Owns(int slot, int i) => i == 0 || Skins[i].id == "gold" && !Locked(i) || skins.Contains(slot + ":" + Skins[i].id);
        public static string ItemName(int slot, int i) => SlotName[slot] + " " + Skins[i].name + (i == 0 ? Lang.T(" (đồng phục)") : "");

        public static void Clothes(Game g)
        {
            var gs = new GridShop(g, Lang.T("Shop quần áo Áo Mới"), Lang.T("Mua / Mặc"), () => ClothItems(g, clothTab));
            gs.tabs = SlotName; gs.tab = clothTab;
            gs.onTab = t => clothTab = t;
            gs.side = TryOn;
            g.ui.minigame = gs;
            Sfx.Play("select");
        }

        /// <summary>tủ áo trong phòng: chỉ mấy món đã có, thay tại chỗ</summary>
        public static void Wardrobe(Game g)
        {
            var gs = new GridShop(g, Lang.T("Tủ áo của mình"), Lang.T("Ông ơi, cái chuyện đó... Tô hủ tiếu bữa trước tui còn thiếu ông đó. Mà nay tui lại quên bóp ở nhà rồi."), () => ClothItems(g, clothTab).FindAll(i => i.price < 0));
            gs.tabs = SlotName; gs.tab = clothTab; gs.onTab = t => clothTab = t; gs.side = TryOn;
            g.ui.minigame = gs; Sfx.Play("select");
        }

        static List<GridItem> ClothItems(Game g, int slot)
        {
            var l = new List<GridItem>();
            for (int i = 0; i < Skins.Length; i++)
            {
                int ii = i;
                bool own = Owns(slot, i), on = wear[slot] == i;
                if (Skins[i].fest && !own) continue;
                l.Add(new GridItem
                {
                    icon = "#cloth" + slot + ":" + i, name = ItemName(slot, i), tag = new[] { slot, i },
                    desc = (Locked(i) ? Lang.T("Lên cấp 6 mới mặc được. ") : on ? Lang.T("Đang mặc. ") : own ? Lang.T("Đã có, bấm để mặc. ") : "") + SlotDesc[slot],
                    price = own ? -1 : Price(slot, i), off = on,
                    act = () =>
                    {
                        if (Locked(ii)) return Lang.T("Đồ này dành cho Lão làng cấp 6");
                        if (wear[slot] == ii) return Lang.T("Đang mặc món này");
                        if (!Owns(slot, ii))
                        {
                            int p = Price(slot, ii);
                            if (g.money < p) return Lang.T("Không đủ tiền");
                            g.money -= p; skins.Add(slot + ":" + Skins[ii].id);
                            Sfx.Play("cash");
                        }
                        wear[slot] = ii;
                        Apply();
                        g.P?.Reskin();
                        g.ui.Toast(Lang.T("Đã mặc ") + ItemName(slot, ii).ToLower());
                        return null;
                    },
                });
            }
            return l;
        }

        // khung xem thử: shipper trên xe và đi bộ, mặc món đang chọn cùng các món đang mặc
        static void TryOn(Ui u, RectInt r, GridItem it)
        {
            var c = u.c;
            c.TextOutlined(u.F12, Lang.T("Xem thử"), r.x + 12, r.y + 6, Pal.White, 0);
            var o = new Color32[3][];
            var id = new int[3];
            for (int k = 0; k < 3; k++) id[k] = wear[k];
            if (it?.tag is int[] t) id[t[0]] = t[1];
            for (int k = 0; k < 3; k++) o[k] = id[k] == 0 ? null : Skins[id[k]].Set;
            string key = id[0] + "," + id[1] + "," + id[2];
            int feet = r.y + 40 + 36 * 3 + 8;
            TopView.Blit(c, Art.Outfitted("anim/" + Upgrades.BikeArt + "-moto-view", o, key), r.x + r.width / 3, feet, 3);
            TopView.Shadow(c, r.x + r.width * 3 / 4, feet - 2, 14);
            TopView.Blit(c, Art.Outfitted("anim/shipper-walk-down/f1", o, key), r.x + r.width * 3 / 4, feet, 3);
            int ty = feet + 12;
            for (int k = 0; k < 3; k++)
            {
                c.TextOutlined(u.F10, SlotName[k] + ":", r.x + 14, ty + k * 15, Pal.White, 0);
                c.TextOutlined(u.F10, Skins[id[k]].name, r.x + 110, ty + k * 15, id[k] != wear[k] ? Pal.WallYLight : new Color32(255, 238, 212, 255), 0);
            }
        }

        // đặt màu cho Art (ảnh shipper đổi màu theo từng món)
        public static void Apply()
        {
            var ids = new string[3];
            for (int k = 0; k < 3; k++)
            {
                wear[k] = Mathf.Clamp(wear[k], 0, Skins.Length - 1);
                Art.outfit[k] = wear[k] == 0 ? null : Skins[wear[k]].Set;
                ids[k] = Skins[wear[k]].id;
            }
            Art.outfitId = wear[0] == 0 && wear[1] == 0 && wear[2] == 0 ? "" : string.Join(",", ids);
        }

        // ---------- đồ gia dụng: đồ cho phòng trọ ----------
        public static void Household(Game g)
        {
            g.ui.minigame = new GridShop(g, Lang.T("Đồ gia dụng Nhà Vui"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                foreach (var f in Furn)
                {
                    if (f.gift) continue;
                    var ff = f;
                    bool own = Owned(f);
                    l.Add(new GridItem
                    {
                        icon = f.id, name = f.name, desc = f.desc + (own ? Lang.T(" · phòng có rồi") : Lang.T(" · mua xong chở thẳng về phòng trọ")),
                        price = own ? -1 : f.price, off = own,
                        act = () =>
                        {
                            if (Owned(ff)) return Lang.T("Phòng có rồi");
                            if (g.money < ff.price) return Lang.T("Không đủ tiền");
                            g.money -= ff.price;
                            if (ff.box > 0) Kitchen.boxLv = ff.box;
                            else furn.Add(ff.id);
                            Sfx.Play("cash");
                            g.ui.Toast(Lang.T("Đã chở ") + ff.name + Lang.T(" về phòng trọ"));
                            return null;
                        },
                    });
                }
                return l;
            });
            Sfx.Play("select");
        }

        public static bool Owned(FurnDef f) => f.box > 0 ? Kitchen.boxLv >= f.box : f.bed > 0 ? BedLv >= f.bed : Has(f.id);

        // ---------- vẽ đồ trong phòng ----------
        public static void DrawRoom(Ui u, bool under)
        {
            foreach (var f in Furn)
            {
                if (f.box > 0 || f.under != under || !Has(f.id)) continue;
                if (f.bed == 1 && Has("giuong")) continue; // giường thay nệm
                string art = "props/room-" + f.id;
                if (Art.Has(art))
                {
                    var im = Art.Img(art);
                    u.c.Blit(im, f.x - im.w / 2, f.y - im.h);
                }
                else Icons.DrawBig(u, f.id, f.x - 16, f.y - 32, 1);
            }
        }

        // phòng trọ v2: đồ đạc ở px art 1x (toạ độ /3), ảnh props/room2-<mã> (art/src/make_home_room_v2.py)
        // ảnh xe ở gara: xe máy LimeZu nhìn chéo, thiếu thì ảnh cũ
        static string BikeView(int lv)
        {
            string b = "anim/" + Upgrades.BikeArtOf(lv);
            return b + "-moto-view";
        }

        // còn mỗi bếp đôi là gắn cố định; các món khác theo chỗ người chơi kê (RoomEdit.cs)
        // live: đang vẽ phòng thật, món nào đang rung, đang chạy hình động thì để Home.cs vẽ riêng (Toys.Draw)
        public static void DrawRoom2(Img dst, int room = 0, bool live = false)
        {
            if (room == 0) foreach (var f in Furn)
                if (f.id == "bep-doi" && Has(f.id) && Art.Has("props/room2-" + f.id)) { var im = Art.Img("props/room2-" + f.id); Paste(dst, im, f.x / 3 - im.w / 2, f.y / 3 - im.h); }
            foreach (var it in Room.Items(room)) { if (live && Toys.Busy(it.key)) continue; var p = it.Pos; Paste(dst, it.im, p.x / 3 - it.im.w / 2, p.y / 3 - it.im.h); }
        }

        public static void Paste(Img dst, Img im, int x0, int y0)
        {
            for (int j = 0; j < im.h; j++)
            {
                int y = y0 + j;
                if (y < 0 || y >= dst.h) continue;
                for (int i = 0; i < im.w; i++)
                {
                    int x = x0 + i;
                    if (x < 0 || x >= dst.w) continue;
                    var p = im.px[j * im.w + i];
                    if (p.a > 128) dst.px[y * dst.w + x] = p;
                }
            }
        }

        // ---------- lưu ----------
        public static void Export(SaveData s)
        {
            s.wear = (int[])wear.Clone();
            s.skins = new List<string>(skins);
            s.furn = new List<string>(furn);
        }

        public static void Import(SaveData s)
        {
            Reset();
            if (s.skins != null) foreach (var x in s.skins) skins.Add(x.Contains(":") ? x : "0:" + x);
            if (s.furn != null) foreach (var x in s.furn) furn.Add(x);
            if (s.wear != null && s.wear.Length == 3) for (int k = 0; k < 3; k++) wear[k] = s.wear[k];
            else if (s.skin > 0) // bản lưu cũ: 1 bộ cùng màu cho cả áo, mũ, thùng
                for (int k = 0; k < 3; k++) { wear[k] = s.skin; if (s.skin < Skins.Length) skins.Add(k + ":" + Skins[s.skin].id); }
            Apply();
        }
    }
}
