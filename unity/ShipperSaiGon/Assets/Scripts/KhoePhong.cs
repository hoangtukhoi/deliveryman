// Bản 2.1 đợt 3: khoe phòng. Chụp phòng xong (Home.Shoot) thì được đăng lên trang Góc Phố, mỗi ngày phố một tấm. Bấm Cất thì hình chỉ nằm trong album như trước.
// Ai bình luận là tuỳ trong hình có gì: người bán nhận ra món cũ của họ, hàng xóm đã từng ghé phòng, chủ con mèo đang ở chơi, người lạ.
//   Câu nào xài rồi thì để dành, hết câu mới mới lặp lại.
// Người theo dõi: đăng món mới, phòng khác, giờ khác thì được thêm nhiều hơn. Chỉ là con số cho vui; đủ 200 thì Duy tặng cây đèn quay (kỷ vật kv-denquay).
// Lưu trong Life: "cm_d" ngày đăng gần nhất, "cm_n" số tấm đã đăng, "cm_f" người theo dõi, "cm:<câu>" đã xài mấy lần, "cms:<món>" món đã lên hình, "cmb:<phòng>.<buổi>".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class PostLine { public string key, who, face, icon, text; public int row = -1; }

    public static class RoomPost
    {
        public const int FANS = 200;
        /// <summary>những gì thấy trong tấm hình</summary>
        public class Cx
        {
            public Game g; public int room, bucket, plants, wall, n; public float h; public bool rain, lamp, paint; public List<FurnDef> old = new List<FurnDef>(); public HashSet<string> has = new HashSet<string>(); public List<CatDef> cats = new List<CatDef>(); public CatDef collar; public VisitCat visit; public Guest guest;
            public bool Night => h >= 18.5f || h < 5; public bool Met(string k) => Life.N("gs:" + k) > 0; public bool Any(string set) => old.Exists(f => f.set == set);
        }
        public static bool Can(Game g) => Market.On(g) && g.home != null && Life.N("cm_d", -1) != g.day;
        public static int Fans => Life.N("cm_f");
        public static int Posts => Life.N("cm_n");

        public static Cx Look(Game g)
        {
            float h = g.Hour % 24; var x = new Cx { g = g, room = Room.cur, h = h, bucket = h >= 5 && h < 11 ? 0 : h >= 11 && h < 17 ? 1 : h >= 17 && h < 21 ? 2 : 3, rain = g.weather.Raining, visit = CatGuest.Now, guest = Room.cur == 0 ? Guests.Now : null };
            foreach (var it in Room.Items())
            {
                var f = Town.Def(it.key); if (f == null || it.key.StartsWith("meo-")) continue; x.has.Add(it.key); x.n++; if (it.wall) x.wall++; if (f.set != null && f.set != "kv" && f.price > 0) x.old.Add(f);
                if (Toys.IsPlant(it.key)) x.plants++; if (Toys.IsLamp(it.key) && Toys.Lit(it.key)) x.lamp = true; if (Gallery.IndexOf(it.key) >= 0) x.paint = true;
            }
            foreach (var c in Cats.All) if (Cats.Home(c)) { x.cats.Add(c); if (Collar.Of(c.id) > 0 && (x.collar == null || UnityEngine.Random.value < .4f)) x.collar = c; }
            return x;
        }

        // ---------- người bán đồ cũ: {0} tên món (đầu câu viết thường), {1} tên món (đầu câu) ----------
        static readonly Tr<Dictionary<string, string[]>> _Sell = new Tr<Dictionary<string, string[]>>(() => new Dictionary<string, string[]>
        {
            { "nhac", new[] { Lang.T("Thấy {0} có người xài là thầy mừng rồi. Em nhớ lau bụi giùm thầy."), Lang.T("Đừng để {0} sát cửa sổ nha em, nắng rọi vô mau hư lắm.") } },
            { "tra", new[] { Lang.T("Bà nhận ra {0} liền. Hồi đó ông nhà bà hay ngồi kế bên."), Lang.T("Con dọn phòng gọn quá. Bữa nào bà ghé uống miếng trà.") } },
            { "truong", new[] { Lang.T("{1} của cô đó mà. Nhìn nhớ trường ghê."), Lang.T("Phòng ngăn nắp vầy cô cho mười điểm.") } },
            { "ve", new[] { Lang.T("Ủa {0} của em nè. Nhìn là nhớ mùi sơn liền."), Lang.T("Anh để chỗ đó sáng đẹp á. Hồi đó em để trong góc, vẽ mỏi mắt luôn.") } },
            { "song", new[] { Lang.T("{1} của bác nè. Con giữ kỹ ghê."), Lang.T("Phòng con mát ghê. Dưới ghe mùa này muỗi dữ lắm.") } },
            { "game", new[] { Lang.T("{1} còn ngon hả em? Tụi nhỏ trong xóm hỏi anh hoài."), Lang.T("Nhìn hình nhớ tiệm ghê. Cảm ơn em nha.") } },
            { "ngoai", new[] { Lang.T("Chị gửi hình cho cả nhà coi rồi. Ai cũng nhận ra {0}."), Lang.T("Má chị coi hình xong ngồi cười hoài. Cảm ơn em nha.") } },
            { "mo", new[] { Lang.T("{1} của em! Ở ký túc xá em nhớ nó ghê."), Lang.T("Phòng anh xinh quá trời. Mấy đứa chung phòng em đòi dọn qua ở.") } },
            { "vuon", new[] { Lang.T("Anh thấy {0} rồi. Tươi hơn hồi ở nhà anh nữa đó."), Lang.T("Vợ anh coi hình xong chê anh trồng cây nào héo cây đó.") } },
            { "caphe", new[] { Lang.T("Anh Hậu ơi vô coi {0} nè! Để phòng bạn này hợp ghê."), Lang.T("Cho mình một ly bạc xỉu, ngồi bàn trong góc nha."), Lang.T("Hồi cưới anh Hậu nói chỉ cần một bộ quần áo là cõng mình đi hết. Bữa dọn quán mới khiêng cái quầy ra tới cửa là ảnh thở rồi.") } },
            { "kem", new[] { Lang.T("{1} để trong phòng coi cũng được quá chớ. Nóng vầy nhìn hình thấy mát."), Lang.T("Con bé coi tiệm thấy hình, hỏi chú mở chi nhánh hả.") } },
            { "choi", new[] { Lang.T("Thằng nhỏ nhà anh thấy {0} trong hình, giờ nó đòi mua lại."), Lang.T("Đi trong phòng nhớ ngó dưới chân nha em. Anh đạp trúng đồ chơi mười mấy năm rồi.") } },
            { "tap", new[] { Lang.T("{1} sạch bóng vậy là em cũng không tập, đúng không?"), Lang.T("Nhìn hình anh cũng muốn tập lại. Để mai.") } },
            { "ma", new[] { Lang.T("Để {0} ngay đó là đúng bài rồi. Vô cửa là giật mình."), Lang.T("Phòng vầy mà em ngủ ngon được thì chị phục em.") } },
            { "baotang", new[] { Lang.T("Con nhớ làm cái bảng tên cho {0}, không thôi người ta hỏi hoài."), Lang.T("Ông coi rồi, trong hình {0} là quý nhất đó con.") } },
        });

        class Say { public string key, guest, who, icon, text; public Func<Cx, bool> can; }
        // hàng xóm: phải từng ghé phòng (guest = mã trong Guests), riêng Dì Nga thì lúc nào cũng coi. {2} mèo đeo vòng, {3} màu vòng
        static readonly Tr<Say[]> _Near = new Tr<Say[]>(() => new[]
        {
            new Say { key = "nga0", guest = "nga", text = Lang.T("Dì đang tập chơi Góc Phố. Bấm trái tim này có mất tiền không con?"), can = x => Posts == 0 },
            new Say { key = "nga1", guest = "nga", text = Lang.T("Phòng đẹp vầy dì có nên tăng tiền trọ không ta? Dì nói chơi thôi."), can = x => Posts > 2 && x.n >= 8 },
            new Say { key = "nga2", guest = "nga", text = Lang.T("Dì đi ngang hoài mà coi hình mới biết trong phòng con bày biện sao."), can = x => Posts > 0 },
            new Say { key = "my1", guest = "my", text = Lang.T("Anh cho em xin hình gốc nha. Em cắt lấy mỗi mấy bé mèo thôi."), can = x => x.cats.Count > 0 },
            new Say { key = "my2", guest = "my", text = Lang.T("{2} đeo vòng {3} hợp ghê anh ơi."), can = x => x.collar != null },
            new Say { key = "rau", guest = "rau", text = Lang.T("Cá trong hồ lội khỏe đó con. Bữa nào chú qua ngó ké."), can = x => Array.Exists(Tank.Ids, t => x.has.Contains(t) && Tank.Count(t) > 0) },
            new Say { key = "phuc1", guest = "phuc", text = Lang.T("Nắng xiên vô đúng lúc, hình này khỏi cần chỉnh màu."), can = x => x.h >= 14 && x.h < 17.5f && !x.rain },
            new Say { key = "phuc2", guest = "phuc", text = Lang.T("Tranh em tự vẽ hả? Treo lên nhìn được lắm đó."), can = x => x.paint },
            new Say { key = "thao1", guest = "thao", text = Lang.T("Có cây đèn vậy ngồi đọc sách quên giờ luôn. Chị còn đang ở công ty nè."), can = x => x.Night && x.lamp },
            new Say { key = "thao2", guest = "thao", text = Lang.T("Chị thấy kệ sách rồi nha. Bữa nào cho chị mượn một cuốn."), can = x => x.has.Contains("ke-sach") },
            new Say { key = "ut1", guest = "ut", text = Lang.T("Cây xanh tốt quá con. Lâu lâu nhớ xoay cái chậu, không nó nghiêng hết ra cửa sổ."), can = x => x.plants > 1 },
            new Say { key = "ut2", guest = "ut", text = Lang.T("Cô ngó cái bếp trước. Sạch, được đó con."), can = x => x.room == 0 },
            new Say { key = "tit", guest = "tit", text = Lang.T("Anh ơi bữa nào cho em qua chơi nha. Em hứa không làm bể gì hết."), can = x => x.Any("choi") || x.Any("game") },
            new Say { key = "bena", guest = "bena", text = Lang.T("Con mượn máy của mẹ nè chú. Cho con lên coi phòng với."), can = x => true },
            new Say { key = "sau", guest = "sau", text = Lang.T("Phòng có chút xíu mà để được chừng đó đồ, giỏi thiệt. Rồi tối con ngủ chỗ nào?"), can = x => x.n >= 13 },
            new Say { key = "long1", guest = "long", text = Lang.T("Phòng trống vậy đá banh được đó ông."), can = x => x.n <= 5 },
            new Say { key = "long2", guest = "long", text = Lang.T("Ông chạy đơn cả ngày mà phòng còn gọn hơn phòng tui ở không."), can = x => x.n > 5 },
            new Say { key = "long3", guest = "long", text = Lang.T("Đại Ca ngồi oai dữ. Làm anh phải đáng nên anh."), can = x => x.cats.Exists(c => c.id == "dai-ca") },
            new Say { key = "long4", guest = "long", text = Lang.T("Con mèo ngồi góc đó im re mà ngó hết. Sợ nhất là mấy đứa âm thầm."), can = x => x.cats.Count > 0 },
            new Say { key = "duy", guest = "duy", text = Lang.T("Anh đứng im ru vậy. Lần sau tạo dáng đi anh."), can = x => true },
            new Say { key = "leu", guest = "leu", text = Lang.T("Dựng lều trong phòng thì khỏi lo mưa, có điều không nghe được tiếng dế."), can = x => x.has.Contains("kv-leu") },
            new Say { key = "noel", guest = "noel", text = Lang.T("Hô hô, cái ghế của ông để đó coi cũng sang."), can = x => x.has.Contains("kv-ghenoel") },
            new Say { key = "coba", guest = "coba", text = Lang.T("Cô nhờ thằng cháu bấm giùm. Phòng con sạch, ngó đã con mắt."), can = x => true },
            new Say { key = "lan", guest = "lan", text = Lang.T("Trên kệ có cuốn thơ của tui kìa. Anh còn giữ hả, vui ghê."), can = x => x.has.Contains("ke-sach") },
            new Say { key = "nam", guest = "nam", text = Lang.T("Chú tính gửi con gà qua ở nhờ, mà ngó hình thấy đông mèo quá nên thôi."), can = x => x.cats.Count > 1 },
            new Say { key = "mai", guest = "mai", text = Lang.T("Chung cư chị cấm khoan tường, nhìn em treo đồ mà ham."), can = x => x.wall > 2 },
            new Say { key = "batu", guest = "batu", text = Lang.T("Bà đeo kiếng lão vô coi nè. Con ốm hơn bữa trước đó, ăn nhiều vô."), can = x => true },
            new Say { key = "tu", guest = "tu", who = Lang.T("(không có tên)"), icon = "", text = Lang.T("Góc bên trái đẹp. Tối anh hay đứng đó."), can = x => true },
        });
        // người lạ trên mạng: hình đại diện là món đồ. {0} tên món, {4} số món trong hình
        static readonly Tr<Say[]> _Net = new Tr<Say[]>(() => new[]
        {
            new Say { key = "x1", who = "banhmi.khong.ot", icon = "banhmi-thit", text = Lang.T("Phòng trọ mà được vầy hả trời."), can = x => x.n > 5 },
            new Say { key = "x2", who = Lang.T("Đồ Cũ Mà Mê"), icon = "ve-chai", text = Lang.T("Cho hỏi {0} mua ở đâu vậy bạn?"), can = x => x.old.Count > 0 },
            new Say { key = "x3", who = Lang.T("Sinh Viên Năm Cuối"), icon = "migoi", text = Lang.T("Chủ phòng có cho thuê lại không?"), can = x => true },
            new Say { key = "x4", who = Lang.T("Thợ Điện Khu 3"), icon = "light", text = Lang.T("Đẹp đó, mà ổ điện nằm đâu? Nhìn hoài không thấy."), can = x => true },
            new Say { key = "x5", who = "xoai.muoi.ot", icon = "xoai", text = Lang.T("Ngó ba lần mới thấy trong hình còn một con mèo nữa."), can = x => x.cats.Count > 1 },
            new Say { key = "x6", who = "caphe.mot.minh", icon = "cafe-sua", text = Lang.T("Mèo ngó thẳng vô máy luôn kìa, cưng ghê."), can = x => x.cats.Count > 0 },
            new Say { key = "x7", who = Lang.T("Sinh Viên Năm Cuối"), icon = "migoi", text = Lang.T("Phòng mình cũng chừng đó mà ở bốn người lận."), can = x => x.n > 6 },
            new Say { key = "x8", who = Lang.T("Nhà Có Hai Con"), icon = "gau-bong", text = Lang.T("Nhà mình mà bày vầy thì nửa tiếng sau không còn món nào đứng yên."), can = x => x.n > 8 },
            new Say { key = "x9", who = "khuya.chua.ngu", icon = "d-mi-goi-nau", text = Lang.T("Khuya rồi còn ngồi chụp phòng. Mà mình cũng có ngủ đâu."), can = x => x.h >= 22.5f || x.h < 4 },
            new Say { key = "x10", who = Lang.T("Hội Dọn Phòng"), icon = "box", text = Lang.T("Phòng gọn đó, mà đôi dép ngoài cửa lộn xộn kìa."), can = x => x.room == 0 },
            new Say { key = "x11", who = "cam.tu.cau", icon = "hoa-bo", text = Lang.T("Mưa vầy mà có phòng này thì khỏi đi đâu hết."), can = x => x.rain },
            new Say { key = "x12", who = Lang.T("Đồ Cũ Mà Mê"), icon = "ve-chai", text = Lang.T("Phòng có chút xíu mà bày được quá trời đồ luôn hả?"), can = x => x.n > 5 },
            new Say { key = "x13", who = "banhmi.khong.ot", icon = "banhmi-thit", text = Lang.T("Coi xong ngó qua phòng mình, thôi tắt máy đi dọn."), can = x => true },
            new Say { key = "x14", who = "cam.tu.cau", icon = "hoa-bo", text = Lang.T("Giấy dán tường này mua ở đâu chỉ mình với."), can = x => Life.Has("wp:" + x.room) },
            new Say { key = "x15", who = Lang.T("Thợ Điện Khu 3"), icon = "light", text = Lang.T("Cây đèn đó treo khéo quá, mình làm điện nhìn còn thích."), can = x => x.Night && x.lamp },
            new Say { key = "x16", who = Lang.T("Nhà Có Hai Con"), icon = "gau-bong", text = Lang.T("Chồng mình coi hình xong đi mua sơn rồi. Cảm ơn bạn."), can = x => true },
            new Say { key = "x17", who = "xoai.muoi.ot", icon = "xoai", text = Lang.T("Gần chỗ bạn còn phòng nào trống không?"), can = x => true },
            new Say { key = "x18", who = "caphe.mot.minh", icon = "cafe-sua", text = Lang.T("Sáng dậy mà thấy cái phòng này chắc mình dậy nổi."), can = x => x.bucket == 0 },
            new Say { key = "x19", who = Lang.T("Đồ Cũ Mà Mê"), icon = "ve-chai", text = Lang.T("Hèn gì dạo này lên Chợ Đồ Cũ không còn gì để mua."), can = x => x.old.Count > 4 },
            new Say { key = "x20", who = Lang.T("Sinh Viên Năm Cuối"), icon = "migoi", text = Lang.T("Hỏi thiệt nha, tiền trọ nhiêu một tháng vậy?"), can = x => true },
            new Say { key = "x21", who = Lang.T("Hội Dọn Phòng"), icon = "box", text = Lang.T("Mới có mấy món mà nhìn gọn ghê."), can = x => x.n <= 6 },
            new Say { key = "x22", who = "khuya.chua.ngu", icon = "d-mi-goi-nau", text = Lang.T("Tấm này nhìn hoài không chán luôn."), can = x => x.Night },
        });
        static readonly Tr<string[]> _Cap = new Tr<string[]>(() => new[]
        {
            Lang.T("Phòng trọ của mình nè."), Lang.T("Mới dọn xong, đau lưng quá."), Lang.T("Ai ghé thì gõ cửa, đừng gọi, máy hay hết pin."), Lang.T("Nhìn vậy chớ hôm qua bừa lắm."), Lang.T("Chụp gửi má, đăng ở đây luôn."),
            Lang.T("Chụp lẹ trước khi mèo phá."), Lang.T("Đố ai đếm được trong hình mấy con mèo."), Lang.T("Mưa, nghỉ chạy một bữa."), Lang.T("Khuya rồi mà chưa buồn ngủ."), Lang.T("Tiền bay hết vô Chợ Đồ Cũ rồi."), Lang.T("Mới khiêng thêm một món về."), Lang.T("Trong túi còn đúng tiền mua ổ bánh mì."),
            Lang.T("Mâm cơm nhỏ, hạnh phúc to."), Lang.T("Túi hết tiền mà ra đường vẫn ngậm tăm, ai biết mình đói."), Lang.T("Mình đắp cái mền thì cũng phải cho con mèo đắp cái chiếu."),
        });
        static bool CapOk(Cx x, int i) => i switch { 5 => x.cats.Count > 0, 6 => x.cats.Count > 1, 7 => x.rain, 8 => x.bucket == 3, 9 => x.old.Count > 2, 10 => x.old.Exists(f => Life.N("cms:" + f.id) == 0), 11 => x.g.money < 60000, 12 => Life.Today("nau"), 13 => x.g.money < 60000, 14 => x.cats.Count > 0, _ => true };
        /// <summary>ba câu để chọn: ưu tiên câu hợp lúc này và chưa xài</summary>
        public static List<int> Captions(Cx x)
        {
            var l = new List<int>(); for (int i = 0; i < _Cap.V.Length; i++) if (CapOk(x, i)) l.Add(i);
            var rnd = l.ConvertAll(_ => UnityEngine.Random.value); var key = new Dictionary<int, float>(); for (int i = 0; i < l.Count; i++) key[l[i]] = Life.N("cmc:" + l[i]) * 10 - (l[i] > 4 ? 2 : 0) + rnd[i];
            l.Sort((a, b) => key[a].CompareTo(key[b])); return l.GetRange(0, 3);
        }
        public static string Caption(int i) => _Cap.V[i]; public static int CapN => _Cap.V.Length;

        // ---------- chọn bình luận ----------
        static int New(Cx x) { int n = 0; foreach (var k in x.has) if (Life.N("cms:" + k) == 0) n++; return n; }
        static int Used(string k) => Life.N("cm:" + k);
        static PostLine Of(Cx x, Say s, string item)
        {
            var gu = s.guest == null ? null : Array.Find(Guests.All, z => z.key == s.guest);
            return new PostLine { key = s.key, who = s.who ?? gu?.name, face = s.icon == null ? gu?.face : null, icon = s.icon, text = string.Format(s.text, item == null ? "" : Market.Low(item), item, x.collar?.name, x.collar == null ? "" : Collar.Name(Collar.Of(x.collar.id)), x.n) };
        }
        static readonly Tr<string> _Sold = new Tr<string>(() => Lang.T("Chợ Đồ Cũ đó bạn. Mà đồ cũ nên có một cái thôi, người này lấy rồi."));

        /// <summary>bốn, năm bình luận cho một tấm hình: người bán trước, rồi hàng xóm, rồi người lạ; câu chưa xài thì lên trước</summary>
        public static List<PostLine> Comments(Cx x)
        {
            var sell = new List<(float k, PostLine p)>(); var near = new List<(float k, PostLine p)>(); var net = new List<(float k, PostLine p)>(); float R() => UnityEngine.Random.value;
            foreach (var kv in _Sell.V)
            {
                var own = x.old.FindAll(f => f.set == kv.Key); if (own.Count == 0) continue; var fresh = own.FindAll(f => Life.N("cms:" + f.id) == 0); var it = (fresh.Count > 0 ? fresh : own)[UnityEngine.Random.Range(0, fresh.Count > 0 ? fresh.Count : own.Count)];
                int i = 0, row = Market.SetIdx(kv.Key); for (int j = 1; j < kv.Value.Length; j++) if (Used("b:" + kv.Key + j) < Used("b:" + kv.Key + i)) i = j;
                sell.Add((Used("b:" + kv.Key + i) * 10 - (fresh.Count > 0 ? 3 : 0) + R(), new PostLine { key = "b:" + kv.Key + i, row = row, who = Market.Sets[row].who, text = string.Format(kv.Value[i], Market.Low(it.name), it.name) }));
            }
            foreach (var s in _Near.V) if ((s.guest == "nga" || x.Met(s.guest)) && s.can(x)) near.Add((Used(s.key) * 10 + R() - (s.key == "nga0" ? 5 : 0), Of(x, s, null)));
            if (x.guest != null) near.Add((Used("comat") * 10 + 2 + R(), new PostLine { key = "comat", who = x.guest.name, face = x.guest.face, text = Lang.T("Ủa, dính mặt trong hình luôn kìa. Chụp mà không kêu một tiếng.") }));
            if (x.visit != null) near.Add((Used("lac") * 6 - 4 + R(), x.visit.set != null ? new PostLine { key = "lac", who = x.visit.Owner, row = Market.SetIdx(x.visit.set), text = string.Format(Lang.T("Ủa, con {0} đây nè! Kiếm nó từ trưa tới giờ."), x.visit.name) } : new PostLine { key = "lac", who = "banhmi.khong.ot", icon = "banhmi-thit", text = Lang.T("Con mèo đó sáng nay nằm trước cửa nhà mình mà.") }));
            string any = x.old.Count > 0 ? x.old[UnityEngine.Random.Range(0, x.old.Count)].name : null; foreach (var s in _Net.V) if (s.can(x)) net.Add((Used(s.key) * 10 + R(), Of(x, s, any)));
            var o = new List<PostLine>(); void Take(List<(float k, PostLine p)> l, int n) { l.Sort((a, b) => a.k.CompareTo(b.k)); foreach (var (_, p) in l) { if (n <= 0) return; if (o.Exists(q => q.who == p.who || q.key == p.key)) continue; o.Add(p); n--; } }
            Take(sell, 2); Take(near, sell.Count > 1 ? 2 : 3); Take(net, Mathf.Max(1, 4 - o.Count)); if (o.Count < 4) Take(near, 4 - o.Count);
            for (int i = o.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (o[i], o[j]) = (o[j], o[i]); }
            int q2 = o.FindIndex(p => p.key == "x2"); if (q2 >= 0) o.Insert(q2 + 1, new PostLine { key = "x2b", who = "xoai.muoi.ot", icon = "xoai", text = _Sold.V });
            return o;
        }
        /// <summary>đăng: ghi lại, trả về số người theo dõi mới</summary>
        public static int Post(Game g, Cx x, int cap, List<PostLine> l)
        {
            int gain = 2 + Mathf.Min(8, New(x)) * 3; string b = "cmb:" + x.room + "." + x.bucket; if (Life.N(b) == 0) { Life.Set(b, 1); gain += 4; }
            foreach (var c in x.cats) if (Life.N("cms:meo-" + c.id) == 0) { Life.Set("cms:meo-" + c.id, 1); gain += 2; }
            foreach (var k in x.has) if (Life.N("cms:" + k) == 0) Life.Set("cms:" + k, 1); foreach (var p in l) Life.Add("cm:" + p.key); Life.Add("cmc:" + cap);
            Life.Set("cm_d", g.day); Life.Add("cm_n"); Life.Add("cm_f", gain); return gain;
        }

        // ---------- bài tự thử ----------
        public static int TestLines { get { int n = _Near.V.Length + _Net.V.Length + 3; foreach (var kv in _Sell.V) n += kv.Value.Length; return n; } }
        public static List<PostLine> TestAll() // mọi câu với tên món dài nhất, để đo khung
        {
            var l = new List<PostLine>(); foreach (var kv in _Sell.V) { string w = ""; foreach (var f in Market.OfSet(kv.Key)) if (f.name.Length > w.Length) w = f.name; foreach (var s in kv.Value) l.Add(new PostLine { key = kv.Key, who = Market.Sets[Market.SetIdx(kv.Key)].who, text = string.Format(s, Market.Low(w), w) }); }
            string big = ""; foreach (var f in Market.Items) if (f.name.Length > big.Length) big = f.name; foreach (var a in new[] { _Near.V, _Net.V }) foreach (var s in a) l.Add(new PostLine { key = s.key, who = s.who ?? s.guest, text = string.Format(s.text, big, big, Cats.All[4].name, Collar.Name(5), 30) });
            l.Add(new PostLine { key = "x2b", who = "", text = _Sold.V }); return l;
        }
    }

    public class PostScreen : IMinigame, IPadBook
    {
        readonly Game g; readonly RoomPost.Cx x; readonly Img pic; readonly List<int> caps; List<PostLine> cm; int frames, st, cap, gain, hearts, shown; float T, t; // st 0 chọn câu, 1 đã đăng
        static readonly RectInt Pic = new RectInt(36, 36, 320, 180), Side = new RectInt(370, 36, 234, 266), Keep = new RectInt(36, 314, 320, 24), Done = new RectInt(370, 312, 206, 26);
        static RectInt CapBox(int i) => new RectInt(36, 226 + i * 28, 320, 24);
        const int AV = 40, TW = 234 - 40 - 26;

        PostScreen(Game g, Img pic) { this.g = g; this.pic = pic; x = RoomPost.Look(g); caps = RoomPost.Captions(x); }
        public static void Open(Game g, Img pic) { g.ui.phoneOpen = false; g.ui.minigame = new PostScreen(g, pic); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        static int High(Ui u, PostLine p) => Mathf.Max(AV + 6, 15 + u.F10.Wrap(p.text, TW).Count * 13 + 6);
        void Send(Ui u, int i)
        {
            cap = caps[i]; cm = RoomPost.Comments(x); int y = 0; for (int k = 0; k < cm.Count; k++) { y += High(u, cm[k]); if (y > Side.height - 10) { cm.RemoveRange(k, cm.Count - k); break; } } // dài quá thì bớt câu cuối, câu đó để dành lần sau
            gain = RoomPost.Post(g, x, cap, cm); hearts = 7 + x.n + RoomPost.Fans / 4 + UnityEngine.Random.Range(0, 9); st = 1; t = 0; shown = 0; Sfx.Play("select"); if (cm.Count > 3) Needs.Buff("vui");
        }
        public void Key(int n)
        {
            if (frames < 3) return; if (st == 0) { if (n >= 0 && n < 3) Send(g.ui, n); else if (n == 3) Close(); return; }
            if (n == -1 || n == -2) { if (shown < cm.Count) t = .9f + shown * 1.3f; else Close(); }
        }
        static void Frame(Canvas32 c, int x, int y) { c.Fill(x - 1, y, AV + 2, AV, Pal.Outline); c.Fill(x, y - 1, AV, AV + 2, Pal.Outline); c.Fill(x, y, AV, AV, new Color32(196, 226, 242, 255)); }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; g.home?.Idle(dt); if (frames > 2 && Inp.Down(K.Esc)) { Close(); return; }
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Lang.T("Góc Phố"), 38, 14, Pal.White, 0);
            int fans = RoomPost.Fans - (st == 1 ? Mathf.RoundToInt(gain * (1 - Mathf.Clamp01(t / 5))) : 0); c.TextOutlined(u.F10, string.Format(Lang.T("Trang của bạn: {0} người theo dõi"), fans), 602, 16, Pal.WallYLight, 2);
            c.Fill(Pic.x - 2, Pic.y - 2, Pic.width + 4, Pic.height + 4, Pal.Outline); c.Blit(pic, Pic.x, Pic.y); c.Fill(Side.x - 1, Side.y - 1, Side.width + 2, Side.height + 2, Pal.Outline); c.Fill(Side.x, Side.y, Side.width, Side.height, MarketUi.Paper);
            if (st == 0)
            {
                int y = Side.y + 12; void Para(string s, Color32 col) { foreach (var l in u.F10.Wrap(s, Side.width - 24)) { c.Text(u.F10, l, Side.x + 12, y, col, 0); y += 14; } y += 8; }
                Para(Lang.T("Viết gì dưới tấm hình?"), Pal.OrangeDark); Para(Lang.T("Chọn một câu bên trái là đăng luôn. Mỗi ngày đăng được một tấm."), Pal.Outline); if (RoomPost.Posts == 0) Para(Lang.T("Trong hình có món gì, có ai, thì người biết món đó hay vô nói chuyện."), Pal.Outline); else Para(string.Format(Lang.T("Đã đăng {0} tấm. Có món mới, phòng khác hay giờ khác thì đông người coi hơn."), RoomPost.Posts), Pal.TealDark);
                for (int i = 0; i < 3; i++) { var r = CapBox(i); bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv); c.TextOutlined(u.F10, u.Fit(u.F10, (i + 1) + ". " + RoomPost.Caption(caps[i]), 300), r.x + 10, r.y + 6, Pal.White, 0); if (click && hv) { Send(u, i); return; } }
                bool kv = Keep.Contains(ms); GridShop.WoodBtn(c, Keep, kv); c.TextOutlined(u.F10, Lang.T("4. Cất vô album, khỏi đăng"), Keep.x + 10, Keep.y + 6, Pal.WallYLight, 0); if (click && kv) Close(); return;
            }
            t += dt; int now = 0; for (int i = 0; i < cm.Count; i++) if (t >= .9f + i * 1.3f) now = i + 1; if (now > shown) { shown = now; Sfx.Play("select", .35f); }
            int dy; { var cl = u.F12.Wrap(RoomPost.Caption(cap), 318); dy = cl.Count > 1 ? 9 : 0; for (int i = 0; i < cl.Count; i++) c.TextOutlined(u.F12, cl[i], 36, (cl.Count > 1 ? 219 : 224) + i * 16, Pal.White, 0); } Toys.EmoAt(c, Toys.HEART, 54, 280 + dy, t < 5 ? T : 0); c.TextOutlined(u.F12, Mathf.RoundToInt(hearts * Mathf.Clamp01(t / 5)) + "", 76, 256 + dy, Pal.White, 0);
            if (t > 1) c.TextOutlined(u.F10, string.Format(Lang.T("+{0} người theo dõi"), gain), 122, 257 + dy, Pal.WallYLight, 0); RoomCats.Row(c, 60, 42, 344, 4, T);
            int yy = Side.y + 8; for (int i = 0; i < shown; i++)
            {
                var p = cm[i]; int ax = Side.x + 8; if (p.face != null) Guests.Avatar(c, p.face, ax, yy, AV); else { Frame(c, ax, yy); if (p.row >= 0) MarketUi.Head(c, p.row, ax + AV / 2, yy + AV - 1); else if (p.icon != "") Icons.Draw(u, p.icon, "", ax + 4, yy + 4); }
                c.Text(u.F10, u.Fit(u.F10, p.who, TW), ax + AV + 8, yy, Pal.OrangeDark, 0); int ty = yy + 14; foreach (var s in u.F10.Wrap(p.text, TW)) { c.Text(u.F10, s, ax + AV + 8, ty, Pal.Outline, 0); ty += 13; } yy += High(u, p);
            }
            bool end = shown >= cm.Count; if (end) { GridShop.WoodBtn(c, Done, Done.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Xong"), Done.x + Done.width / 2, Done.y + 7, Pal.WallYLight, 1); }
            if (click) { if (!end) t = Mathf.Max(t, .9f + shown * 1.3f); else if (Done.Contains(ms)) Close(); }
        }
        // ---------- bài tự thử ----------
        public void TestCap(int i) { for (int k = 0; k < caps.Count; k++) caps[k] = i; } public void TestSend(int i) => Send(g.ui, i); public void TestTime(float s) => t = s; public List<PostLine> TestCm => cm; public int TestSt => st; public int TestGain => gain;
        public static string TestFit(Ui u) { string bad = ""; foreach (var p in RoomPost.TestAll()) if (u.F10.Wrap(p.text, TW).Count > (Lang.En ? 5 : 4)) bad += p.key + " "; for (int i = 0; i < RoomPost.CapN; i++) if (u.F12.Wrap(RoomPost.Caption(i), 318).Count > 2 || u.F10.Width("3. " + RoomPost.Caption(i)) > 300) bad += "cap" + i + ":" + u.F10.Width("3. " + RoomPost.Caption(i)) + " "; return bad; }
    }
}
