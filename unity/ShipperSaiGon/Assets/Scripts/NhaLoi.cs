// Lời thoại, giờ giấc và việc nhỏ trong nhà hàng xóm (Nha.cs). Mỗi nhà một lớp.
// Lời đã qua Gemini soát ngày 2026-12-29 (bảng ở art/work/v22/thoai). Đồ vật thì lời kể tỉnh, ngắn; người lớn tuổi "nghen", người trẻ "nha".
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public abstract class Loi
    {
        public string key, kind, face, gift; // khách quen, hình người, mặt, mã người nhận tranh (Ve.cs)
        public abstract string title { get; } public abstract string who { get; } public abstract string first { get; } public abstract string refuse { get; } public abstract string picLine { get; } public abstract string leave { get; }
        public string[] pic => new[] { picLine };
        /// <summary>giờ này chủ nhà ở chỗ nào (tên chỗ trong make_nha_v22.py)</summary>
        public abstract string Where(Game g); public abstract string Hello(Game g);
        /// <summary>chuyện trò theo chỗ chủ nhà đang ở</summary>
        protected abstract string[] Lines(Game g, string at);
        /// <summary>xem đồ: tên món, các câu. null: món này không bấm được</summary>
        protected abstract (string name, string[] say)? Thing(Game g, string id);
        public virtual bool Show(Game g, string flag) => true;
        /// <summary>người khác trong nhà: (tên chỗ, hình người); lời nói lấy ở Thing</summary>
        public virtual IEnumerable<(string id, string kind)> Others(Game g) { yield break; }
        public virtual string Verb(Game g, string id) => Lang.T("Xem");
        public virtual Action<NhaScene> Act(Game g, string id) => null;
        /// <summary>việc rủ làm chung, hiện thành lựa chọn khi nói chuyện</summary>
        public virtual List<(string, Action)> Jobs(Game g, NhaScene s) => new List<(string, Action)>();
        public virtual string Bye => Lang.T("Thôi, con ngồi chơi vậy thôi");
        public virtual void Window(Game g, Img bg, List<int> glass, float t) { }
        public virtual void Enter(NhaScene s) { }
        public virtual void Tick(NhaScene s, float dt) { }
        public virtual void Extra(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }

        public string[] Look(Game g, string id) { if (id == "binh-bong") return Lam.O(key) is Lam.Mon q ? new[] { Lam.TaNha(q) } : null; var t = Thing(g, id); return t == null || t.Value.say.Length == 0 ? null : t.Value.say; }
        public string Name(string id) => id == "tranh" ? Lang.T("Bức tranh") : id == "binh-bong" ? Lang.T("Bình bông") : Thing(Game.I, id)?.name ?? "";
        public string Chat(Game g, NhaScene s) { var l = Lines(g, s.At); return l.Length == 0 ? "" : l[(Life.Add("nhac:" + key + ":" + s.At) - 1) % l.Length]; }

        protected static bool Done(Game g, string ev) => g.story.done.Contains(ev);
        protected static int Buoi(Game g) { float h = g.Hour % 24; return h < 11 ? 0 : h < 14 ? 1 : h < 18 ? 2 : 3; } // sáng, trưa, chiều, tối
        protected static bool Dark(Game g) { float h = g.Hour % 24; return h >= 18.5f || h < 5.5f; }
        /// <summary>làm chung một việc: thân thêm chút xíu, mỗi ngày một lần</summary>
        protected void Close(Game g) { if (Life.Today("nhav:" + key)) return; Life.Mark("nhav:" + key); Needs.Buff("vui"); var f = Array.Find(Friends.All, z => z.key == key); if (f != null) Friends.Add(g, f, 2, true); else if (gift != null) Life.Add("gp:" + gift); }

        /// <summary>tự thử: làm trọn việc nhỏ của nhà này, trả về lỗi, "" là chạy đúng</summary>
        public virtual string TestJob(Game g) => "";

        static readonly Dictionary<string, Loi> all = new Dictionary<string, Loi>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => all.Clear();
        public static Loi Of(string key) { if (all.TryGetValue(key, out var l)) return l; l = key == "ba_tu" ? new NhaBaTu() : key == "be_na" ? new NhaBeNa() : key == "lan_nguoi_yeu" ? new NhaLan() : key == "chu_nam_ga" ? new NhaChuNam() : key == "chi_mai_chung_cu" ? new NhaMai() : key == "tu_rau" ? new NhaTuRau() : (Loi)null; return all[key] = l; }
    }

    // ---------------- Bà Tư ----------------
    public class NhaBaTu : Loi
    {
        public NhaBaTu() { key = "ba_tu"; kind = "ped-batu"; face = "ba-cu"; gift = "batu"; }
        public override string title => Lang.T("Nhà Bà Tư"); public override string who => Lang.T("Bà Tư");
        public override string first => Lang.T("Vô đi con. Nhà bà nhỏ, cứ ngồi đại chỗ nào mát thì ngồi."); public override string refuse => Lang.T("Nhà bà đang bừa lắm, bữa khác con ghé nghen.");
        public override string picLine => Lang.T("Tranh mình tặng, bà treo kế bên hình ông."); public override string leave => Lang.T("Về hả con? Chạy xe từ từ nghen.");
        static bool Hieu(Game g) => Done(g, "kq_ba_tu_3"); // con trai về rồi: bàn dọn ba chén, đồng hồ quả lắc đã cho mình
        public override bool Show(Game g, string flag) => flag == "hieu" ? Hieu(g) : flag == "dong-ho" ? !Hieu(g) : true;
        public override string Where(Game g) { float h = g.Hour % 24; return h < 10.5f ? "bep" : h < 14 ? "an" : h < 18 ? "may" : "an"; }
        public override string Hello(Game g) { int b = Buoi(g); return b == 0 ? Lang.T("Con ghé sớm vậy, ăn uống gì chưa?") : b == 1 ? Lang.T("Nắng vậy mà cũng chạy hả con? Vô đây, bà mở quạt rồi.") : b == 2 ? Lang.T("Tới hồi nào vậy? Bà lo ngó cây kim, không hay.") : Lang.T("Chạy xong rồi hả con? Ngồi nghỉ chút đi."); }
        protected override string[] Lines(Game g, string at) => at == "bep"
            ? new[] { Lang.T("Nước lèo bà hầm từ khuya. Để lửa riu riu vậy nó mới trong."), Lang.T("Hồi gánh phở bà dậy ba giờ sáng. Giờ nghỉ rồi mà cứ ba giờ là mở mắt."), Lang.T("Bà nấu có chút xíu à. Nấu nhiều ăn tới chiều ngán lắm.") }
            : at == "may" ? new[] { Lang.T("Con mắt bà giờ kém quá, xỏ kim cứ đâm ra ngoài."), Lang.T("Áo này sút chỉ chút xíu, bỏ thì uổng. Bà vá lại bận ở nhà."), Lang.T("Áo con có rớt nút thì đem qua. Nút gì bà cũng có.") }
            : new[] { Lang.T("Ăn trái chuối đi con. Để tới mai là nó chín rục."), Hieu(g) ? Lang.T("Thằng Hiếu đòi ăn phở hoài. Bà nói để cuối tuần.") : Lang.T("Thằng Hiếu hay gọi về giờ này. Điện thoại bà bỏ sẵn trong túi nè."), Lang.T("Bữa nào rảnh thì qua ăn cơm với bà. Nấu cho một người khó nêm lắm.") };
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Ngoài hẻm tối rồi. Nghe được tiếng tivi nhà kế bên.") : Lang.T("Ngó ra là thấy nguyên con hẻm. Ai đi ngang bà cũng kêu tên được.") });
                case "tivi": return (Lang.T("Tivi cũ"), new[] { Lang.T("Tivi đời cũ, muốn đổi đài phải đứng dậy vặn."), Lang.T("Đang chiếu cải lương. Hình hơi muỗi mà tiếng còn rõ.") });
                case "dong-ho": return (Lang.T("Đồng hồ quả lắc"), new[] { Lang.T("Đồng hồ chạy trễ năm phút. Bà biết mà để vậy luôn.") });
                case "tu-tho": return (Lang.T("Tủ thờ"), new[] { Lang.T("Trên tủ thờ mới thay bông với trái cây.") });
                case "anh-bac": return (Lang.T("Ảnh Bác Hồ"), new[] { Lang.T("Ảnh Bác Hồ treo chỗ cao nhất nhà. Ngày nào bà cũng lau kiếng.") });
                case "la-co": return (Lang.T("Lá cờ"), new[] { Lang.T("Lá cờ đỏ sao vàng ủi thẳng nếp. Lễ nào bà cũng đem ra treo trước cửa.") });
                case "hinh-ong": return (Lang.T("Hình ông Tư"), new[] { Lang.T("Hình ông Tư hồi trẻ, tóc chải ngược, áo sơ mi trắng.") });
                case "tu-bep": case "tu-bep-2": return (Lang.T("Tủ bếp"), new[] { Lang.T("Hũ nào cũng dán tên: quế, hồi, thảo quả. Chữ viết to đùng.") });
                case "bep": return (Lang.T("Bếp"), new[] { Lang.T("Nồi nước lèo sôi lăn tăn. Mới đứng gần đã muốn xin một tô.") });
                case "lu-nuoc": return (Lang.T("Mấy cái hũ"), new[] { Lang.T("Ba cái hũ đựng gạo, nếp với đậu xanh.") });
                case "giuong": return (Lang.T("Giường"), new[] { Lang.T("Mền xếp vuông vức, đầu giường có chai dầu gió.") });
                case "quat": return (Lang.T("Quạt máy"), new[] { Lang.T("Quạt kêu lạch cạch mà mát thiệt.") });
                case "ban-an": return (Lang.T("Bàn ăn"), new[] { Hieu(g) ? Lang.T("Ba cái chén. Cái ở giữa là của anh Hiếu.") : Lang.T("Nhà có mình bà mà bàn dọn tới hai cái chén.") });
                case "ro-khau": return (Lang.T("Hộp kim chỉ"), new[] { Lang.T("Trong hộp có cả chục cái nút áo, không cái nào giống cái nào.") });
                case "trai-cay": return (Lang.T("Nải chuối"), new[] { Lang.T("Nải chuối chín vàng, có hai trái đã bẻ.") });
                case "cay": return (Lang.T("Chậu cây"), new[] { Lang.T("Chậu cây lá xanh mướt. Dưới đáy lót cái dĩa bể cho khỏi chảy nước.") });
            }
            return null;
        }
        public override List<(string, Action)> Jobs(Game g, NhaScene s)
        {
            var l = new List<(string, Action)>(); if (s.At == "may") l.Add((Lang.T("Để con xỏ kim cho"), () => Kim(g, s))); return l;
        }
        void Kim(Game g, NhaScene s) => s.viec = new CanhTay(Lang.T("Xỏ kim"), Pad.On ? Lang.T("Bấm nút lúc đầu chỉ nằm giữa vạch") : Lang.T("Bấm E lúc đầu chỉ nằm giữa vạch"), 1.05f, (sc, miss) =>
        {
            if (miss < 3) Close(g); sc.Tell(miss == 0 ? Lang.T("Lẹ dữ ta. Mắt thanh niên có khác.") : miss < 3 ? Lang.T("Được rồi hả? Bà mà ngồi xỏ chắc tới chiều.") : Lang.T("Thôi để đó đi con. Lát bà kêu con nhỏ kế bên qua xỏ."));
        });
        public override string TestJob(Game g)
        {
            RealTime.offsetH += RealTime.MinutesUntil(16) / 60.0 + .02; var s = NhaScene.Test(g, key); Life.Del("d:nhav:" + key); Kim(g, s); var c = s.viec as CanhTay; if (c == null) return "khong mo duoc viec"; c.TestCenter(); c.Tick(s, 0); s.viec.Press(s); if (!Life.Today("nhav:" + key)) return "xo trung ma khong tinh";
            Kim(g, s); c = (CanhTay)s.viec; int k = 0; for (; k < 400 && c.Tick(s, .05f); k++) if (Mathf.Abs(c.TestPos) > .8f) c.Press(s); return k < 400 ? "" : "xo truot hoai ma khong het viec";
        }
    }

    // ---------------- Bé Na ----------------
    public class NhaBeNa : Loi
    {
        public NhaBeNa() { key = "be_na"; kind = "ped-bena"; face = "be-na"; gift = "bena"; }
        public override string title => Lang.T("Nhà Bé Na"); public override string who => Lang.T("Bé Na");
        public override string first => Lang.T("Chú vô nhà con thiệt hả? Để con dẹp đồ chơi cái đã!"); public override string refuse => Lang.T("Mẹ dặn người quen mới được mở cửa. Đợi con quen chú thêm chút nha.");
        public override string picLine => Lang.T("Tranh mình tặng. Na đem vô lớp khoe rồi mới treo ở đây."); public override string Bye => Lang.T("Chú ngồi chơi chút thôi"); public override string leave => Lang.T("Mai chú qua nữa nha! Con chưa trốn hết chỗ đâu.");
        static bool MeVe(Game g) => Done(g, "kq_be_na_3"); // mẹ hết làm ca đêm: tối có mẹ ở nhà
        public override IEnumerable<(string id, string kind)> Others(Game g) { if (MeVe(g) && Dark(g)) yield return ("me", "ped-girl"); }
        public override string Where(Game g) { float h = g.Hour % 24; return h >= 11 && h < 18 ? "choi" : "ban"; }
        public override string Hello(Game g) { int b = Buoi(g); return b == 0 ? Lang.T("Chú tới sớm quá, con mới đánh răng xong à.") : b == 1 ? Lang.T("Chú vô lẹ đi, ngoài kia nắng lắm.") : b == 2 ? Lang.T("Chú tới rồi! Con làm bài tập xong hết rồi đó.") : Lang.T("Suỵt, nói nhỏ thôi chú. Nhà kế bên có em bé ngủ."); }
        protected override string[] Lines(Game g, string at)
        {
            if (at == "choi") return new[] { Lang.T("Chú làm khách nha, con làm shipper. Kính coong, có hàng!"), Lang.T("Đoàn tàu này mất một toa rồi. Con lấy hộp sữa thay vô."), Lang.T("Chú biết xếp máy bay giấy hông? Máy bay con xếp toàn cắm đầu.") };
            var l = new List<string> { Lang.T("Bài này khó quá chú. Bảy nhân tám là mấy vậy?"), Lang.T("Cô cho vẽ con vật con thích. Con vẽ con gà mà bạn Bin kêu con vịt."), Lang.T("Con viết chữ đẹp nhất tổ đó. Tổ có bốn bạn.") };
            if (Dark(g)) l.Insert(0, MeVe(g) ? Lang.T("Giờ tối nào mẹ cũng ở nhà. Mẹ đọc truyện mà toàn ngủ trước con.") : Lang.T("Mẹ con làm khuya mới về. Con tự khóa cửa được rồi.")); return l.ToArray();
        }
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "me": return (Lang.T("Mẹ Na"), new[] { Lang.T("Em ngồi chơi với Na đi, chị dọn chút xíu là xong."), Lang.T("Na kể chuyện em hoài à. Em ăn cơm chưa, trong nồi còn đó.") });
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Dưới sân tối rồi, còn có chú bảo vệ ngồi nghe radio.") : Lang.T("Dưới sân khu tập thể có mấy đứa nhỏ đang đá banh.") });
                case "giuong": return (Lang.T("Giường tầng"), new[] { Lang.T("Giường tầng. Mẹ nằm dưới, Na giành nằm trên.") });
                case "nha-do-choi": return (Lang.T("Nhà đồ chơi"), new[] { Lang.T("Nhà đồ chơi có đủ bàn ghế. Trong bếp có con khủng long đang đứng.") });
                case "tau": return (Lang.T("Xe lửa đồ chơi"), new[] { Lang.T("Đoàn tàu ba toa. Toa cuối là hộp sữa, vẽ thêm bốn cái bánh.") });
                case "ban-hoc": return (Lang.T("Bàn học"), new[] { Lang.T("Cuốn tập toán để mở, có một số sáu viết ngược.") });
                case "tranh-na": return (Lang.T("Tranh Na vẽ"), new[] { MeVe(g) ? Lang.T("Tranh mới vẽ ba người, xe có đủ hai bánh.") : Lang.T("Tranh vẽ xe máy sáu bánh, mình đứng kế bên, cao hơn cái nhà.") });
                case "gau": return (Lang.T("Gấu bông"), new[] { Lang.T("Con gấu bông sờn một bên tai. Na kêu nó là Đậu.") });
                case "tu-lanh": return (Lang.T("Tủ lạnh"), new[] { Lang.T("Cửa tủ lạnh dán thời khóa biểu với số điện thoại của mẹ.") });
                case "noi-com": return (Lang.T("Nồi cơm"), new[] { Lang.T("Cơm mẹ nấu để sẵn trong nồi, nắp đậy kín.") });
                case "tu-ao": return (Lang.T("Tủ quần áo"), new[] { Lang.T("Đồng phục của Na treo chung tủ với áo mẹ.") });
                case "thung": return (Lang.T("Thùng giấy"), new[] { Lang.T("Thùng giấy cũ. Bữa trước là tàu vũ trụ, bữa nay là cái hang.") });
            }
            return null;
        }
        public override List<(string, Action)> Jobs(Game g, NhaScene s) => new List<(string, Action)> { (Lang.T("Chơi trốn tìm với Na"), () => Tron(g, s)) };
        TronTim Tron(Game g, NhaScene s)
        {
            s.Tell(Lang.T("Chú nhắm mắt đếm tới mười nha. Hông được hé mắt!"), 2.4f);
            var v = new TronTim(Lang.T("Trốn tìm"), new[] { "giuong", "tu-ao", "gau", "thung", "nha-do-choi", "tu-lanh" }, Lang.T("Đếm xong. Trong phòng có tiếng cười khúc khích."),
                new[] { Lang.T("Không có ai. Có tiếng bụm miệng cười đâu đây."), Lang.T("Chỗ này trống trơn. Nghe có tiếng sột soạt bên trái."), Lang.T("Chỗ này trống trơn. Nghe có tiếng sột soạt bên phải.") },
                new[] { Lang.T("Á! Sao chú biết hay vậy? Con nín thở rồi mà!"), Lang.T("Thua rồi! Lần sau con trốn chỗ khác, chú kiếm không ra đâu.") }, Lang.T("Con ở đây nè! Chú tìm gì mà lâu quá trời."), (sc, ok) => Close(g));
            s.viec = v; return v;
        }
        public override string TestJob(Game g)
        {
            RealTime.offsetH += RealTime.MinutesUntil(16) / 60.0 + .02; var s = NhaScene.Test(g, key); string bad = "";
            for (int i = 0; i < 12; i++)
            {
                Life.Del("d:nhav:" + key); var v = Tron(g, s); if (!v.Lock || v.VerbFor("gau") != null) bad += "dang dem ma bam duoc; "; for (int k = 0; k < 200 && v.Lock; k++) v.Tick(s, .05f); if (v.Lock || !v.HideHost || v.VerbFor("gau") == null || v.VerbFor("ban-hoc") != null) bad += "dem xong khong vo tim; ";
                if (i % 3 == 2) { for (int k = 0; k < 9 && s.viec == v && v.Tick(s, .01f); k++) v.Use(s, v.TestAt == "gau" ? "thung" : "gau"); } else v.Use(s, v.TestAt); if (v.Tick(s, .01f)) bad += "tim ra ma chua xong; "; if (!Life.Today("nhav:" + key)) bad += "khong tinh; "; s.viec = null;
                if (Vector2.Distance(s.Me, s.Host) < 9) bad += "Na dung de len minh; ";
            }
            return bad;
        }
    }

    // ---------------- Lan ----------------
    public class NhaLan : Loi
    {
        public NhaLan() { key = "lan_nguoi_yeu"; kind = "ped-lan"; face = "lan"; gift = "lan"; }
        public override string title => Lang.T("Phòng Lan"); public override string who => Lang.T("Lan");
        public override string first => Lang.T("Vô đi anh, coi chừng đống sách dưới chân nha."); public override string refuse => Lang.T("Phòng tui giấy tờ đầy sàn. Để tui dọn xong rồi bữa khác anh ghé nha.");
        public override string picLine => Lang.T("Tranh mình tặng. Lan lấy làm bìa tập thơ in thử, bức gốc treo ở đây."); public override string Bye => Lang.T("Tui ngồi chơi chút thôi"); public override string leave => Lang.T("Về nha anh. Bữa nào có bài mới tui kêu.");
        static bool Ke(Game g) => Done(g, "kq_lan_1"); static bool Dem(Game g) => Done(g, "kq_lan_3"); // đã kể chuyện tập thơ; đã có đêm thơ, cho mình cái kệ nhỏ
        public override bool Show(Game g, string flag) => flag != "ke-nho" || !Dem(g);
        public override string Where(Game g) { float h = g.Hour % 24; return h < 11 ? "doc" : h < 14 ? "cua-so" : "viet"; }
        public override string Hello(Game g) { int b = Buoi(g); return b == 0 ? Lang.T("Anh ghé đúng lúc quá, tui mới pha bình trà.") : b == 1 ? Lang.T("Trưa nắng vậy mà anh cũng đi hả? Ngồi đi, uống miếng nước.") : b == 2 ? Lang.T("Nãy giờ tui viết được có hai chữ. Anh vô ngồi chơi cho đỡ chán.") : Lang.T("Tối tui hay thức viết. Anh cứ ngồi chơi, không phiền gì đâu."); }
        protected override string[] Lines(Game g, string at)
        {
            if (at == "doc") return new[] { Lang.T("Cuốn này tui mượn thư viện, trễ hạn một tuần rồi. Mai phải đem trả."), Lang.T("Anh có hay đọc sách không, hay cả ngày đọc bảng tên đường?"), Lang.T("Sách cũ hay có người ghi bên lề. Tui khoái đọc mấy chữ đó hơn.") };
            if (at == "cua-so") { var w = new List<string> { Lang.T("Đứng đây nghe tiếng xe là tui đoán được chiếc nào chở nặng.") }; if (Dem(g)) w.Add(Lang.T("Bữa đêm thơ xong có người hỏi mua thêm hai cuốn. Tui mừng muốn xỉu.")); return w.ToArray(); }
            var l = new List<string> { Lang.T("Viết câu đầu thì dễ. Tới câu cuối là tui ngồi cắn bút."), Lang.T("Câu này tui gạch ba lần rồi. Anh đọc thử coi có kỳ không?") };
            if (Ke(g)) l.Add(Lang.T("Tập thơ hồi đó tui giấu kỹ lắm. Giờ để luôn trên bàn rồi.")); if (Next < 0) l.Add(Lang.T("Mấy bài dở dang xong hết rồi. Có bài mới tui kêu anh.")); return l.ToArray();
        }
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Đèn đường ngay cửa sổ, khỏi mở đèn cũng đọc được chữ.") : Lang.T("Gió vô mát. Giấy trên bàn phải lấy ly trà chặn lại.") });
                case "ke-sach": case "ke-sach-2": case "ke-nho": return (Lang.T("Kệ sách"), new[] { Lang.T("Kệ sách xếp theo màu gáy. Muốn kiếm cuốn nào phải nhớ nó màu gì.") });
                case "ban-viet": return (Lang.T("Bàn viết"), new[] { Lang.T("Trên bàn có ba cây bút, cây nào cũng bị cắn đầu."), Ke(g) ? Lang.T("Tập vở bìa dán hình con mèo, để ngay trên bàn.") : Lang.T("Hộc bàn dưới cùng đóng chặt. Lan ngó mình một cái, thôi khỏi mở.") });
                case "giuong": return (Lang.T("Giường"), new[] { Lang.T("Trên gối còn úp một cuốn sách đang đọc dở.") });
                case "cay": return (Lang.T("Chậu cây"), new[] { Lang.T("Chậu cây nghiêng hết về phía nắng.") });
                case "tra": return (Lang.T("Bình trà"), new[] { Lang.T("Bình trà còn nóng. Ly thì toàn vết cà phê cũ.") });
                case "ghe-banh": return (Lang.T("Ghế bành"), new[] { Lang.T("Ghế bành lún một bên, nhìn là biết hay ngồi chỗ nào.") });
            }
            return null;
        }

        // ---------- ba bài lục bát thiếu câu cuối ----------
        static string[][] Tho => new[]
        {
            new[] { Lang.T("Nửa đêm có tiếng xe qua"), Lang.T("Đèn đầu hẻm sáng, nhà nhà ngủ say"), Lang.T("Ai còn chở gió trên tay"), Lang.T("Thổi cho mát hết đêm nay rồi về."), Lang.T("Ghé ngang trước cửa nhà này rồi đi."), Lang.T("Giao xong đơn cuối về ngay cho rồi.") },
            new[] { Lang.T("Mưa rơi ướt mái tôn già"), Lang.T("Con mèo nằm ngủ, ấm trà còn hơi"), Lang.T("Phố đông có mấy vạn người"), Lang.T("Áo mưa xanh đỏ nối đuôi chạy về."), Lang.T("Có người tấp lại, ngồi chơi với mèo."), Lang.T("Tui ngồi đếm giọt mưa rơi một mình.") },
            new[] { Lang.T("Thùng hàng gói ở quê nhà"), Lang.T("Má ghi tên, chữ nhòa nhòa mực xanh"), Lang.T("Bên trong có ký cam sành"), Lang.T("Với tờ giấy nhỏ: để dành nghe con."), Lang.T("Được năm sáu trái, chia quanh xóm này."), Lang.T("Ăn xong trái cuối, gọi nhanh về nhà.") },
        };
        static int Next { get { for (int i = 0; i < 3; i++) if (Life.N("lantho:" + i) == 0) return i; return -1; } }
        static void Bai(Ui u, RectInt p, int i, int ket)
        {
            var c = u.c; var t = Tho[i]; for (int k = 0; k < 4; k++) c.Fill(p.x + 12, p.y + 31 + k * 22, p.width - 24, 1, MarketUi.Bar);
            for (int k = 0; k < 4; k++) { string s = k < 3 ? t[k] : ket >= 0 ? t[3 + ket] : ""; c.Text(u.F12, s, p.x + (k % 2 == 0 ? 52 : 28), p.y + 15 + k * 22, k < 3 ? Pal.Outline : MarketUi.Dim, 0); }
        }
        public override List<(string, Action)> Jobs(Game g, NhaScene s)
        {
            var l = new List<(string, Action)>(); if (Next >= 0) l.Add((Lang.T("Kiếm câu kết giúp Lan"), () => Ket(g, s))); if (Life.N("lantho:0") > 0) l.Add((Lang.T("Đọc lại mấy bài đã chép"), () => Doc(s))); return l;
        }
        void Ket(Game g, NhaScene s)
        {
            if (Life.Today("lantho")) { s.Tell(Lang.T("Bữa nay vậy đủ rồi anh. Mai tui viết bài khác.")); return; }
            int i = Next; if (i < 0) return; s.Tell(Lang.T("Bài này còn thiếu câu cuối. Anh chọn giùm tui một câu đi."), 3); var t = Tho[i];
            s.viec = new TrangGiay(Lang.T("Thơ của Lan"), new[] { t[3], t[4], t[5] }, null, 1, (u, p, k) => Bai(u, p, i, k), (sc, k) =>
            {
                Life.Set("lantho:" + i, k + 1); Life.Mark("lantho"); Close(g); sc.Tell(k == 0 ? Lang.T("Ừ, câu này được nè. Tui chép liền.") : k == 1 ? Lang.T("Nghe êm tai ghê. Để tui ghi vô.") : Lang.T("Câu này nghe giống anh nói ghê. Lấy luôn."));
            });
        }
        void Doc(NhaScene s)
        {
            int n = 0; while (n < 3 && Life.N("lantho:" + n) > 0) n++; if (n == 0) return; if (s.T > 0) s.Tell(Lang.T("Đọc thì đọc thầm thôi nha anh."), 3);
            s.viec = new TrangGiay(Lang.T("Thơ của Lan"), null, null, n, (u, p, k) => Bai(u, p, k, Life.N("lantho:" + k) - 1), null);
        }
        public override string TestJob(Game g)
        {
            var s = NhaScene.Test(g, key); string bad = ""; for (int i = 0; i < 3; i++) Life.Set("lantho:" + i, 0);
            for (int i = 0; i < 3; i++)
            {
                Life.Del("d:lantho"); Life.Del("d:nhav:" + key); if (Next != i) bad += "bai ke sai; "; Ket(g, s); var v = s.viec as TrangGiay; if (v == null) return bad + "khong mo duoc bai " + i; for (int k = 0; k < 5; k++) v.Tick(s, .02f); v.sel = i; v.Press(s); if (v.Tick(s, .02f) || Life.N("lantho:" + i) != i + 1 || !Life.Today("nhav:" + key)) bad += "chon cau ma khong ghi; "; s.viec = null;
                Ket(g, s); if (s.viec != null) bad += "mot ngay chon hai bai; "; s.viec = null;
            }
            if (Next != -1) bad += "xong ba bai ma con; "; Doc(s); var d = s.viec as TrangGiay; if (d == null || !d.Reading) return bad + "khong doc lai duoc"; for (int k = 0; k < 5; k++) d.Tick(s, .02f); int turn = 0; while (turn < 9 && d.Tick(s, .02f)) { d.Press(s); turn++; } if (turn != 3) bad += "lat " + turn + " trang; "; s.viec = null; return bad;
        }
    }

    // ---------------- Chú Năm ----------------
    /// <summary>con Đại Ca: ban ngày đi lòng vòng, trưa mở quán thì đứng trên quầy, tối lên chuồng ngủ. Thấy thóc là chạy tới mổ</summary>
    public class GaNha
    {
        public class Nam { public Vector2 at, tu; public float con = 1, bay; public Vector2[] hat; } // một nắm thóc bay từ tay người rải (tu) xuống đất (at)
        public Vector2 p; public readonly List<Nam> thoc = new List<Nam>(); public int an; public string cho = ""; // cho: "" dưới đất, ga-ngu trong chuồng, ga-quay trên quầy
        bool left; List<Vector2> way; int wi; float wait = 2, mo, moNgh = 1, go, hop = 1, speed; Vector2 h0, h1; bool tuQuay; Nam den;
        static string Duoi(string c) => c == "ga-ngu" ? "ga-san" : "ga-xuong";
        public bool Bay => hop < 1; public string Dung => cho == "" ? null : Duoi(cho);

        public void Vo(NhaScene s, string muon) { cho = muon; p = s.Cho(muon == "" ? "ga-cua" : muon); left = muon == "ga-quay" || muon == "" && Random.value < .5f; }
        void Nhay(Vector2 b, bool quay) { h0 = p; h1 = b; hop = 0; tuQuay = quay; way = null; left = b.x < p.x || b.x == p.x && left; Sfx.Play("drum", .2f, 1.8f); }
        /// <summary>rải một nắm thóc xuống chỗ at</summary>
        public void Rai(Vector2 tu, Vector2 at) { var n = new Nam { at = at, tu = tu, hat = new Vector2[10] }; for (int i = 0; i < 10; i++) n.hat[i] = new Vector2(Random.Range(-7f, 7f), Random.Range(-3.5f, 3.5f)); thoc.Add(n); }

        public void Tick(NhaScene s, float dt, string muon)
        {
            foreach (var n in thoc) if (n.bay < 1) n.bay = Mathf.Min(1, n.bay + dt / .28f);
            if (hop < 1) { hop = Mathf.Min(1, hop + dt / .34f); p = Vector2.Lerp(h0, h1, hop); return; }
            if (thoc.Count > 0) muon = "";
            if (cho != "") { if (cho != muon) { string d = Duoi(cho); bool q = cho == "ga-quay"; cho = ""; wait = .2f; Nhay(s.Cho(d), q); } else if (cho == "ga-quay") Mo(dt); return; }
            if (muon != "")
            {
                var d = s.Cho(Duoi(muon)); if (Vector2.Distance(p, d) < 4) { cho = muon; mo = 0; Nhay(s.Cho(muon), muon == "ga-quay"); left = muon == "ga-quay"; return; }
                if (den != null || way == null) { den = null; way = s.Duong(p, d); wi = 0; speed = 34; if (way == null) { cho = muon; p = s.Cho(muon); return; } }
            }
            else if (thoc.Count > 0)
            {
                if (den == null || !thoc.Contains(den)) { den = null; float bd = 1e9f; foreach (var n in thoc) { float d = Vector2.Distance(n.at, p); if (n.bay >= .6f && d < bd) { bd = d; den = n; } } if (den == null) return; way = ToiThoc(s, den); wi = 0; speed = 56; }
                if (way == null) { if (Mathf.Abs(den.at.x - p.x) > 2) left = den.at.x < p.x; mo = 1; go += dt; den.con -= dt / 1.15f; if (den.con <= 0) { thoc.Remove(den); den = null; an++; mo = 0; wait = 1.4f; Sfx.Play("cluck", .3f, 1.2f); } return; }
            }
            else
            {
                den = null; float gan = Vector2.Distance(s.Me, p); if (s.Toi == "ga") { way = null; wait = Mathf.Max(wait, .8f); }
                if (way == null) { wait -= dt; Mo(dt); if (gan < 9 && s.Toi != "ga") wait = 0; if (wait > 0) return; Dao(s, gan < 9); if (way == null) { wait = 1; return; } }
            }
            var v = way[wi] - p; go += dt; if (v.magnitude < 1.5f) { if (++wi >= way.Count) { way = null; mo = 0; wait = Random.Range(2.5f, 6f); } return; }
            if (Mathf.Abs(v.x) > .6f) left = v.x < 0; p += v.normalized * Mathf.Min(speed * dt, v.magnitude);
        }
        /// <summary>đường tới nắm thóc; thóc rớt chỗ gà không chen vô được thì dời nắm thóc qua chỗ trống gần nhất, cùng lắm là tới tận chân gà (đừng cho gà đi xuyên đồ)</summary>
        List<Vector2> ToiThoc(NhaScene s, Nam n)
        {
            if (Vector2.Distance(n.at, p) < 7) return null; var w = s.Duong(p, n.at); if (w != null && w.Count > 0) return w;
            for (int i = 0; i < 24; i++) { float a = i % 8 * Mathf.PI / 4, r = 8 + i / 8 * 8; var q = n.at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .7f) * r; if (s.Di(q) && (w = s.Duong(p, q)) != null && w.Count > 0) { n.at = q; return w; } }
            n.at = p; return null;
        }
        // đứng yên thì lâu lâu cúi xuống mổ mấy cái
        void Mo(float dt) { go += dt; if (mo > 0) mo -= dt; else if ((moNgh -= dt) <= 0) { moNgh = Random.Range(1.6f, 4f); mo = Random.Range(.5f, 1.1f); } }
        // kiếm chỗ mới để đi; ai tới sát quá thì né lẹ
        void Dao(NhaScene s, bool ne)
        {
            var b = s.San; for (int i = 0; i < 14; i++)
            {
                float a = Random.value * Mathf.PI * 2, r = Random.Range(24f, 80f); var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .7f) * r; if (q.x < b.x + 12 || q.x > b.xMax - 12 || q.y < b.y + 12 || q.y > b.yMax - 6) continue;
                if (!s.Di(q) || Vector2.Distance(q, s.Me) < 20 || Vector2.Distance(q, s.Host) < 14) continue; way = s.Duong(p, q); wi = 0; speed = ne ? 48 : 19; if (way != null && way.Count > 0) return; way = null;
            }
        }
        public void Ve(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c)
        {
            bool dat = cho == "" || hop < 1, quay = cho == "ga-quay" || hop < 1 && tuQuay; int f = hop < 1 ? 1 : way != null && cho == "" ? (int)(go * (speed > 30 ? 12 : 7)) % 4 : mo > 0 ? (int)(go * 6) % 2 == 0 ? 4 : 5 : 5; float up = hop < 1 ? Mathf.Sin(hop * Mathf.PI) * 11 : 0; var im = Art.Img("anim/ga-nho/f" + f); var q = p; bool l = left;
            ls.Add((quay ? Mathf.Max(p.y, s.Cho("ga-xuong").y - 9) : p.y, () => { if (dat && hop >= 1) TopView.Shadow(c, s.SX(q.x), s.SY(q.y), 9); TopView.Blit(c, im, s.SX(q.x), s.SY(q.y - up), 2, l); }));
            foreach (var n in thoc) { var z = n; ls.Add((z.at.y - 6, () => { int k = Mathf.CeilToInt(z.con * z.hat.Length); for (int i = 0; i < k; i++) { var h = Vector2.Lerp(z.tu, z.at + z.hat[i], z.bay); c.Fill(s.SX(h.x), s.SY(h.y - Mathf.Sin(z.bay * Mathf.PI) * 7), 2, 2, i % 3 == 0 ? Pal.WallYLight : Hat); } })); }
        }
        static readonly Color32 Hat = new Color32(0xe8, 0xb8, 0x50, 255);
    }

    /// <summary>rải thóc cho gà: đi tới đâu rải tới đó, gà chạy theo mổ. Năm nắm là no</summary>
    public class RaiThoc : INhaViec
    {
        const int NAM = 5; readonly GaNha ga; readonly Action<NhaScene> done; int rai; readonly int an0; public int Con => NAM - rai;
        public RaiThoc(GaNha ga, Action<NhaScene> done) { this.ga = ga; this.done = done; an0 = ga.an; }
        public string Verb => rai < NAM ? Lang.T("Rải") : null; public string VerbFor(string id) => null; public void Use(NhaScene s, string id) { } public int Shake(string id) => 0; public bool Lock => false; public bool HideHost => false;
        static readonly Vector2[] Huong = { new Vector2(0, 11), new Vector2(17, 1), new Vector2(-17, 1), new Vector2(0, -9) };
        public bool Press(NhaScene s)
        {
            if (rai >= NAM) return true; int d = s.Dir == TopView.DOWN ? 0 : s.Dir == TopView.RIGHT ? 1 : s.Dir == TopView.LEFT ? 2 : 3; var at = s.Me; for (int i = 0; i < 8; i++) { var q = s.Me + Huong[i < 2 ? d : (i / 2 + d) % 4] * (i % 2 == 0 ? 1 : .6f); if (s.Di(q)) { at = q; break; } }
            rai++; ga.Rai(s.Me + new Vector2(0, -12), at); Sfx.Play("pick", .4f, 1.3f); return true;
        }
        public bool Tick(NhaScene s, float dt) { if (ga.an - an0 < NAM) return true; done(s); return false; }
        public void Layers(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) { }
        public void Over(NhaScene s, Ui u) { if (Con > 0) u.c.TextOutlined(u.F10, (Pad.On ? "" : Lang.T("E: rải lúa") + " · ") + string.Format(Lang.T("Còn {0} nắm lúa"), Con), Ui.SW / 2, Ui.SH - 16, Pal.WallYLight, 1); }
    }

    public class NhaChuNam : Loi
    {
        public NhaChuNam() { key = "chu_nam_ga"; kind = "ped-chunam"; face = "chu-nam"; gift = "nam"; }
        static bool Quan(Game g) => Done(g, "kq_chu_nam_3"); static float Gio(Game g) => g.Hour % 24; static bool Khach(Game g) { float h = Gio(g); return Quan(g) && (h >= 10.5f && h < 14 || h >= 17 && h < 20); } // mở quán chay rồi: có quầy, bảng, bàn khách
        static bool Ngu(Game g) { float h = Gio(g); return h >= 18 || h < 5.5f; }
        public override string title => Quan(Game.I) ? Lang.T("Quán chay Đại Ca") : Lang.T("Nhà Chú Năm"); public override string who => Lang.T("Chú Năm");
        public override string first => Lang.T("Vô đi con. Coi chừng đạp trúng Đại Ca, nó hay nằm ngay cửa."); public override string refuse => Lang.T("Nhà đang bày đồ đầy sàn, bữa khác ghé nghen con.");
        public override string picLine => Lang.T("Tranh mình tặng, treo ngay trên chuồng gà."); public override string leave => Lang.T("Về hả con? Ngó lại thùng xe coi có con Đại Ca trong đó không.");
        public override bool Show(Game g, string flag) => flag == "quan" ? Quan(g) : flag == "nha" ? !Quan(g) : true;
        public override string Where(Game g) { float h = Gio(g); return Quan(g) ? h < 10 ? "chuong" : h < 20 ? "quay" : "ban" : h < 10.5f ? "chuong" : h < 14 ? "ban" : h < 18 ? "chuong" : "ban"; }
        public override string Hello(Game g) { int b = Buoi(g); return b == 0 ? Lang.T("Tới sớm ha. Đại Ca gáy xong rồi, giờ nó đi kiếm ăn.") : b == 2 && !Life.Today("ga-an") ? Lang.T("Tới đúng lúc chú sắp cho gà ăn nè.") : b == 3 ? Lang.T("Đại Ca lên chuồng ngủ rồi, mình nói nhỏ thôi nghen.") : Lang.T("Vô uống miếng trà đá cho mát con."); }
        public override IEnumerable<(string id, string kind)> Others(Game g) { float h = Gio(g); if (Quan(g) && h >= 9 && h < 20) yield return ("co-nam", "ped-coba"); if (Khach(g)) { yield return ("khach", "ped-uncle"); yield return ("khach2", "ped-girl"); } }
        protected override string[] Lines(Game g, string at) => at == "chuong"
            ? new[] { Lang.T("Lúa của nó phải đãi cho sạch. Có sạn là nó bươi đổ hết."), Lang.T("Sáng nào nó cũng mổ cửa kêu chú dậy."), Lang.T("Con coi bộ lông nó kìa. Sáng nào chú cũng cho nó phơi nắng.") }
            : at == "quay" ? new[] { Lang.T("Bữa nay có đậu hũ sả ớt với canh chua chay. Vợ chú nấu đó."), Lang.T("Có khách hỏi sao quán chay mà để con gà đứng quầy. Chú nói nó là chủ."), Lang.T("Trưa đông khách là nó đứng ngó chừng. Ai quên trả tiền nó kêu liền.") }
            : new[] { Lang.T("Hồi dưới quê nhà chú nuôi cả bầy vịt. Lên đây có mình Đại Ca."), Lang.T("Trà này chú ướp lá dứa. Vợ chú chê mà uống hết nửa bình."), Lang.T("Cái bàn này cập kênh, chú kê đôi dép cũ. Bữa nào rảnh chú đóng lại.") };
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "co-nam": return (Lang.T("Cô Năm"), new[] { Lang.T("Con ăn gì cô làm cho. Canh chua bữa nay ngon lắm đó."), Lang.T("Hồi ổng còn mê đá gà, cô giận ba tháng trời. Giờ sáng nào ổng cũng dậy lặt rau.") });
                case "khach": return (Lang.T("Khách"), new[] { Lang.T("Đậu hũ ở đây ngon. Mà con gà cứ ngó hoài, ăn không dám chừa.") });
                case "khach2": return (Lang.T("Khách"), new[] { Lang.T("Chị ăn chay có ngày rằm thôi, mà thèm đậu hũ sả ớt là ghé.") });
                case "ga": return (Lang.T("Đại Ca"), new[] { Lang.T("Đại Ca nghiêng đầu ngó mình, kêu \"cục\" một tiếng.") });
                case "chuong": return (Lang.T("Chuồng gà"), new[] { Lang.T("Chuồng gà lót rơm, kế bên có cây quạt chĩa thẳng vô.") });
                case "cup": return (Lang.T("Mấy cái cúp"), new[] { Lang.T("Cúp vô địch đóng bụi. Chú để vậy luôn.") });
                case "ban-an": return (Lang.T("Bàn ăn"), new[] { Lang.T("Bàn gỗ, một chân kê chiếc dép.") });
                case "bep": return (Lang.T("Bếp"), new[] { Lang.T("Nồi canh chua thơm mùi ngò om.") });
                case "bang": return (Lang.T("Bảng thực đơn"), new[] { Lang.T("Bảng ghi bằng phấn: đậu hũ sả ớt, canh chua chay. Hàng cuối: không bán gà.") });
                case "quay": return (Lang.T("Quầy tính tiền"), new[] { Lang.T("Trên cuốn sổ có in dấu chân gà.") });
                case "hinh-ga": return (Lang.T("Hình Đại Ca"), new[] { Lang.T("Hình Đại Ca hồi trẻ, đứng ưỡn ngực ngó thẳng vô máy.") });
                case "tu-chen": return (Lang.T("Tủ chén"), new[] { Lang.T("Trong tủ có cái chén sứt miệng, ghi tên Đại Ca.") });
                case "bao-thoc": return (Lang.T("Bao lúa"), new[] { Lang.T("Bao lúa mở miệng sẵn, bên trong có cái lon sữa bò để đong.") });
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Sân sau tối thui, nghe tiếng dế kêu.") : Lang.T("Sân sau có cây khế với sợi dây phơi.") });
            }
            return null;
        }
        GaNha ga; static string Muon(Game g) { float h = Gio(g); return Ngu(g) ? "ga-ngu" : Quan(g) && h >= 10.5f && h < 14 ? "ga-quay" : ""; }
        public override void Enter(NhaScene s) { ga = new GaNha(); ga.Vo(s, Muon(s.G)); Bao(s); }
        void Bao(NhaScene s) => s.Dong("ga", ga.p, 16, 16, ga.cho == "" ? 0 : ga.cho == "ga-ngu" ? 9 : 16, ga.Dung);
        public override void Tick(NhaScene s, float dt) { ga.Tick(s, dt, Muon(s.G)); Bao(s); }
        public override void Extra(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c) => ga.Ve(s, ls, c);
        public override Action<NhaScene> Act(Game g, string id) { if (id != "ga") return null; return s => { Sfx.Play("cluck", .5f); if (Ngu(g)) s.Tell(Lang.T("Nó ngủ rồi con. Kêu dậy là nó quạu tới sáng.")); else s.Note(Name("ga"), Thing(g, "ga").Value.say[0]); }; }
        public override List<(string, Action)> Jobs(Game g, NhaScene s) { var l = new List<(string, Action)>(); if (!Ngu(g)) l.Add((Lang.T("Cho Đại Ca ăn"), () => ChoAn(g, s))); return l; }
        void ChoAn(Game g, NhaScene s)
        {
            if (Life.Today("ga-an")) { s.Tell(Lang.T("Nãy nó ăn no rồi. Cho nữa là nó mập, đi hết nổi.")); return; } s.Tell(Lang.T("Nắm lúa nè con. Rải từ từ, nó ăn tới đâu rải tới đó."), 4.5f);
            s.viec = new RaiThoc(ga, sc => { Life.Mark("ga-an"); Close(g); Sfx.Play("cluck", .6f); sc.Tell(Lang.T("No rồi đó. Nó đứng ngó con vậy là chịu rồi.")); });
        }
        // gà đứng lọt trong chân bàn, chân tủ quá 3 điểm là hỏng
        bool Ket(NhaScene s) { if (ga.cho != "" || ga.Bay) return false; foreach (var d in new[] { Vector2.zero, new Vector2(0, 3), new Vector2(0, -3), new Vector2(3, 0), new Vector2(-3, 0) }) if (s.Di(ga.p + d)) return false; return true; }
        public override string TestJob(Game g)
        {
            string bad = ""; foreach (float hr in new[] { 16f, 12f })
            {
                RealTime.offsetH += RealTime.MinutesUntil(hr) / 60.0 + .02; var s = NhaScene.Test(g, key); Life.Del("d:nhav:" + key); Life.Del("d:ga-an"); ChoAn(g, s); var v = s.viec as RaiThoc; if (v == null) return bad + "khong mo duoc viec"; int k = 0; bool xong = false;
                for (; k < 1600 && !xong; k++) { if (k % 35 == 5) { var q = s.Cho("ga-cua") + new Vector2(Random.Range(-60, 60), -Random.Range(0, 50)); if (s.Di(q)) s.TestAt(q.x, q.y); v.Press(s); } Tick(s, .05f); if (Ket(s)) bad += "ga lot vo do " + ga.p + "; "; xong = !v.Tick(s, .05f); }
                if (!xong || !Life.Today("nhav:" + key) || !Life.Today("ga-an")) bad += hr + "h rai hoai khong no; "; s.viec = null; ChoAn(g, s); if (s.viec != null) bad += "mot ngay cho an hai lan; ";
                s.TestAt(s.Cho("ga-cua").x, s.Cho("ga-cua").y); for (int i = 0; i < 1200; i++) { Tick(s, .05f); if (Ket(s)) { bad += "ga di lung tung " + ga.p + "; "; break; } } if (ga.cho != Muon(g)) bad += hr + "h ga khong ve cho, dang o [" + ga.cho + "]; ";
            }
            RealTime.offsetH += RealTime.MinutesUntil(19) / 60.0; var t = NhaScene.Test(g, key); if (Jobs(g, t).Count > 0 || ga.cho != "ga-ngu") bad += "toi ma ga chua ngu; "; return bad;
        }
    }

    // ---------------- Chị Mai ----------------
    public class NhaMai : Loi
    {
        public NhaMai() { key = "chi_mai_chung_cu"; kind = "ped-chimai"; face = "chi-mai"; gift = "mai"; }
        public override string title => Lang.T("Nhà Chị Mai"); public override string who => Lang.T("Chị Mai");
        public override string first => Lang.T("Vô đi em. Nhà chị được cái cửa sổ là đáng tiền nhất."); public override string refuse => Lang.T("Chị đang chạy deadline, nhà bừa lắm. Bữa sau nha em.");
        public override string picLine => Lang.T("Tranh mình tặng, treo ngay bàn làm việc."); public override string Bye => Lang.T("Em ngồi chơi chút thôi"); public override string leave => Lang.T("Về hả em? Kéo cửa lại giùm chị nha.");
        static bool Thang(Game g) => Done(g, "kq_chi_mai_3"); static bool Mua(Game g) => g.weather.Raining; // thang máy chạy lại rồi, cây sanh đã cho mình
        public override bool Show(Game g, string flag) => flag == "sanh" ? !Thang(g) : flag == "nhua" ? Thang(g) : true;
        public override string Where(Game g) { float h = g.Hour % 24; return h < 10.5f ? "may" : h < 13 ? "sofa" : h < 16.5f ? "may" : h < 19 ? "cua-so" : h < 20.5f ? "sofa" : "may"; }
        public override IEnumerable<(string id, string kind)> Others(Game g) { float h = g.Hour % 24; if (Thang(g) && h >= 15 && h < 18) yield return ("bac-sau", "ped-sau"); }
        public override string Hello(Game g)
        {
            if (Life.N("nha:" + key) % 2 == 0) return Thang(g) ? Lang.T("Đi thang máy lên đó hả? Chị đi cả tháng rồi mà vẫn thấy sướng.") : Lang.T("Leo hai mươi lăm tầng luôn hả? Ngồi nghỉ chút đi em.");
            int b = Buoi(g); return b == 0 ? Lang.T("Chị thức từ hôm qua tới giờ. Em cứ tự nhiên nha, chị gửi nốt cái file.") : b == 1 ? Lang.T("Chị đang tính đặt cơm. Em ăn chung không?") : b == 2 && !Mua(g) ? Lang.T("Vô đây em, nắng chiều ngoài kia đẹp lắm.") : b == 3 ? Lang.T("Tối ngồi đây ngó xuống phố đã lắm em.") : Lang.T("Vô đi em. Nhà chị được cái cửa sổ là đáng tiền nhất.");
        }
        protected override string[] Lines(Game g, string at)
        {
            if (at == "sofa") return new[] { Lang.T("Đặt lưng xuống là chị ngủ liền. Mà nghe tin nhắn kêu một tiếng là tỉnh queo."), Lang.T("Chị tính về quê mà năm tuần rồi chưa đi được."), Lang.T("Ly cà phê này chị pha hồi sáng. Giờ uống cho khỏi bỏ.") };
            if (at == "cua-so") return new[] { Lang.T("Bên kia sông là khúc em hay chạy đó, thấy không?"), Lang.T("Trời trong thì thấy tới cầu. Bữa nào mù sương là ngó toàn mái nhà.") };
            var l = new List<string> { Lang.T("Khách nói cho màu trẻ trung mà đừng trẻ quá. Em hiểu không, chứ chị chịu."), Lang.T("Chị dời chữ này qua một chút khách mới chịu. Nhìn đi nhìn lại thấy y chang."), Lang.T("Để chị lưu cái đã. Bữa trước máy treo, mất nguyên buổi chiều.") };
            if (Life.N("maimau") > 0 && !Life.Today("maimau")) l.Insert(0, Lang.T("Khách chịu màu em chọn bữa trước rồi đó, mà đòi sáng hơn chút xíu.")); return l.ToArray();
        }
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "bac-sau": return (Lang.T("Bác Sáu"), new[] { Lang.T("Có thang máy rồi, chiều nào bác cũng lên đây uống trà ké."), Lang.T("Hồi thang máy còn hư, bác xuống tới đất là quên luôn mình tính đi đâu.") });
                case "cua-so": return (Lang.T("Cửa kính"), new[] { Ngoai(g) });
                case "may": return (Lang.T("Bàn làm việc"), new[] { Lang.T("Hai màn hình, mở cả đống tab.") });
                case "ca-phe": return (Lang.T("Máy pha cà phê"), new[] { Lang.T("Máy pha cà phê còn nóng. Kế bên có sáu cái ly chưa rửa.") });
                case "ke": return (Lang.T("Kệ sách"), new[] { Lang.T("Trên kệ có mấy cuốn tạp chí với xấp bảng màu.") });
                case "sofa": return (Lang.T("Sofa"), new[] { Lang.T("Trên sofa có sẵn gối với mền.") });
                case "giuong": return (Lang.T("Giường"), new[] { Lang.T("Mền gối để nguyên, y như chưa ai đụng tới.") });
                case "cay": return (Lang.T("Chậu cây sanh"), new[] { Lang.T("Chậu cây sanh, lá nào cũng xanh bóng.") });
                case "cay-nhua": return (Lang.T("Chậu cây"), new[] { Lang.T("Chậu cây nhựa, lá có dính bụi.") });
                case "giay": return (Lang.T("Đôi giày"), new[] { Lang.T("Đôi giày thể thao mòn đế để ngay cửa.") });
                case "tu-lanh": return (Lang.T("Tủ lạnh"), new[] { Lang.T("Tủ lạnh có chai nước, nửa trái chanh với miếng mặt nạ.") });
                case "ap-phich": return (Lang.T("Tấm áp phích"), new[] { Lang.T("Tấm áp phích chị vẽ cho hội chợ, góc dưới ký tên nhỏ xíu.") });
            }
            return null;
        }
        static string Ngoai(Game g) => Mua(g) ? Lang.T("Mưa tạt vô cửa kính, phố phía dưới nhòe hết.") : Dark(g) ? Lang.T("Đèn xe nối đuôi nhau, một hàng trắng, một hàng đỏ.") : Lang.T("Từ tầng hai mươi lăm ngó xuống, xe máy nhỏ như hột mè.");
        public override string Verb(Game g, string id) => id == "cua-so" ? Lang.T("Ngó xuống phố") : base.Verb(g, id);
        public override Action<NhaScene> Act(Game g, string id) => id == "cua-so" ? s => Ngam(g, s) : (Action<NhaScene>)null;
        void Ngam(Game g, NhaScene s)
        {
            var l = new List<(string, string)> { ("", Ngoai(g)) }; if (!Mua(g)) l.Add((who, Lang.T("Bên kia sông là khúc em hay chạy đó, thấy không?"))); l.Add((who, Lang.T("Em kiếm nhà em hả? Ngó chỗ mấy cái mái tôn đó."))); l.Add(("", Lang.T("Kiếm một hồi ra nóc nhà trọ của mình, nhỏ xíu.")));
            Sfx.Play("click", .5f); s.viec = new NgamPho(Lang.T("Cửa kính"), l);
        }

        // ---------- cửa kính trong phòng: phố thu nhỏ, có xe chạy ----------
        PhoCao nho; bool[] kinh; int gx, gy;
        public override void Enter(NhaScene s) { nho = nho ?? new PhoCao("nho"); kinh = null; }
        public override void Window(Game g, Img bg, List<int> glass, float t)
        {
            if (kinh == null) { kinh = new bool[bg.px.Length]; gx = gy = 9999; foreach (int i in glass) { kinh[i] = true; gx = Mathf.Min(gx, i % bg.w); gy = Mathf.Min(gy, i / bg.w); } }
            var n = nho.Nen(g); foreach (int i in glass) { int x = i % bg.w - gx, y = i / bg.w - gy; if (x < n.w && y < n.h) bg.px[i] = n.px[y * n.w + x]; }
            nho.Xe(g, t, (x, y, c) => { int X = x + gx, Y = y + gy; if (x < 0 || y < 0 || X >= bg.w || Y >= bg.h) return; int i = Y * bg.w + X; if (kinh[i]) bg.px[i] = c; });
        }

        // ---------- chọn màu bảng hiệu ----------
        static readonly Color32[] Mau = { new Color32(0x6f, 0xb8, 0x5a, 255), new Color32(0xea, 0x98, 0xa4, 255), new Color32(0xf0, 0xbe, 0x4c, 255) };
        static Img[] quan; // mặt tiền quán trà sữa, bảng hiệu với mái hiên đổi theo màu đã chọn (thay đúng từng màu gốc, cái ly giữ nguyên)
        static readonly int[] Goc = { 0xea98a4, 0xf7c6cd, 0xb8607a, 0xec6a50, 0xcf7356, 0xc23b3b, 0xf6ab48, 0xdf7a2c, 0xa56b4b };
        static readonly int[][] Doi = { new[] { 0x6fb85a, 0xa8dc86, 0x3f7d44, 0x5aa551, 0x478a45, 0x2f6b3c, 0x8fce6e, 0x2f6b3c, 0x2f6b3c }, new[] { 0xea98a4, 0xf7c6cd, 0xb8607a, 0xe07a90, 0xc4627c, 0x9c4663, 0xf0a2b0, 0x9c4663, 0x9c4663 }, new[] { 0xf0be4c, 0xfbe08a, 0xb9803a, 0xe59a3c, 0xc77f35, 0xa0602c, 0xf6c25a, 0xa0602c, 0xa0602c } };
        static Img Quan(int k)
        {
            if (quan == null) quan = new Img[3]; if (quan[k] != null) return quan[k]; var im = Art.Img("buildings/shop-milktea").Sub(0, 39, 68, 56);
            for (int i = 0; i < im.w * 31; i++) { var p = im.px[i]; int j = p.a == 0 ? -1 : Array.IndexOf(Goc, p.r << 16 | p.g << 8 | p.b); if (j < 0) continue; int m = Doi[k][j]; im.px[i] = new Color32((byte)(m >> 16), (byte)(m >> 8), (byte)m, 255); }
            return quan[k] = im;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetQuan() => quan = null;
        public override List<(string, Action)> Jobs(Game g, NhaScene s) => new List<(string, Action)> { (Lang.T("Chọn màu giúp chị Mai"), () => ChonMau(g, s)) };
        void ChonMau(Game g, NhaScene s)
        {
            if (Life.Today("maimau")) { s.Tell(Lang.T("Bữa nay vậy đủ rồi em. Mai chắc khách lại đổi ý.")); return; } s.Tell(Lang.T("Khách mở quán trà sữa, cần một màu làm bảng hiệu. Em chọn đại một màu đi."), 4.5f);
            s.viec = new TrangGiay(Lang.T("Bảng hiệu quán trà sữa"), new[] { Lang.T("Màu xanh lá"), Lang.T("Màu hồng"), Lang.T("Màu vàng") }, Mau, 1, (u, p, k) => TopView.Blit(u.c, Quan(k), p.x + p.width / 2, p.yMax, 2), (sc, k) =>
            {
                Life.Set("maimau", k + 1); Life.Mark("maimau"); Close(g); sc.Tell(k == 0 ? Lang.T("Xanh lá hả? Ừ, nhìn mát. Để chị gửi thử.") : k == 1 ? Lang.T("Hồng thì dễ thương đó. Mà khách là ông chú năm mươi tuổi. Thôi kệ, gửi.") : Lang.T("Vàng nhìn từ xa thấy liền. Được, chị lấy màu này."));
            });
        }
        // màn hình bên phải mở sẵn cái bảng hiệu đang làm
        public override void Extra(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c)
        {
            int k = Life.N("maimau"); if (k < 1 || k > 3) return; var o = s.O("may"); if (o.width == 0) return; int x = s.SX(o.x + 33), y = s.SY(o.y + 4); var m = Mau[k - 1]; ls.Add((o.yMax + .5f, () => { c.Fill(x, y, 20, 12, Pal.White); c.Fill(x, y, 20, 8, m); c.Fill(x + 6, y + 3, 8, 2, Pal.White); }));
        }
        public override string TestJob(Game g)
        {
            string bad = ""; var s = NhaScene.Test(g, key); for (int k = 0; k < 3; k++)
            {
                Life.Del("d:maimau"); Life.Del("d:nhav:" + key); ChonMau(g, s); var v = s.viec as TrangGiay; if (v == null) return bad + "khong mo duoc bang mau"; for (int i = 0; i < 5; i++) v.Tick(s, .02f); v.sel = k; v.Press(s); if (v.Tick(s, .02f) || Life.N("maimau") != k + 1 || !Life.Today("nhav:" + key)) bad += "chon mau ma khong ghi; ";
                s.viec = null; ChonMau(g, s); if (s.viec != null) bad += "mot ngay chon hai lan; "; s.viec = null; var q = Quan(k); int doi = 0; var q0 = Art.Img("buildings/shop-milktea").Sub(0, 39, 68, 56); for (int i = 0; i < q.px.Length; i++) if (!q.px[i].Equals(q0.px[i])) doi++; if (doi < 400) bad += "bang hieu khong doi mau; ";
            }
            foreach (float h in new[] { 9f, 17.5f, 21f })
            {
                RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02; var p = new PhoCao("to"); var n = p.Nen(g); int cham = 0, ngoai = 0; for (int i = 0; i < 40; i++) p.Xe(g, i * 2.5f, (x, y, c) => { if (x >= 0 && y >= 0 && x < n.w && y < n.h) cham++; else ngoai++; }); if (cham < 4000) bad += h + "h duong vang tanh " + cham + "; "; if (ngoai > cham) bad += h + "h xe chay ngoai khung; ";
            }
            Ngam(g, s); var w = s.viec as NgamPho; if (w == null) return bad + "khong ngo xuong pho duoc"; if (!w.Tick(s, .1f)) bad += "moi mo da dong; "; w.Press(s); if (!w.Tick(s, .6f)) bad += "bam som ma dong; "; w.Press(s); if (w.Tick(s, .1f)) bad += "bam roi ma khong dong; "; s.viec = null; return bad;
        }
    }

    // ---------------- Chú Tư Râu ----------------
    // Không nằm trong danh bạ khách quen: nhà ở Bãi Sông Lau (Song21.cs), chú rủ vô lúc ngồi thềm buổi trưa, hoặc trời mưa thì gõ cửa.
    public class NhaTuRau : Loi
    {
        public NhaTuRau() { key = "tu_rau"; kind = "ped-rau"; face = "tu-rau"; gift = "rau"; }
        public override string title => Lang.T("Nhà Chú Tư"); public override string who => Lang.T("Chú Tư Râu");
        public override string first => Lang.T("Vô đi con. Sàn kêu cót két vậy chớ chắc lắm."); public override string refuse => Lang.T("Mưa vầy còn xuống đây chi con. Đứng dưới hiên đợi tạnh đi.");
        public override string picLine => Lang.T("Tranh mình tặng. Chú đem từ chòi câu về treo ở đây rồi."); public override string Bye => Lang.T("Dạ, con ngồi chơi chút thôi"); public override string leave => Lang.T("Về hả con? Bước coi chừng, tấm ván thứ ba nó lung lay.");
        static bool Mua(Game g) => g.weather.Raining; static bool Toi(Game g) => g.Dark() > .25f;
        // tấm lưới lành dần: ba bữa vá là xong, rồi tới tấm khác
        static int Lo(Game g) { int n = Life.N("valuoi"); return n % 3 == 0 && n > 0 && Life.Today("valuoi") ? 3 : n % 3; }
        public override bool Show(Game g, string flag) => flag == "ngay" ? !Toi(g) : flag == "toi" ? Toi(g) : flag.StartsWith("luoi") ? flag[4] - '0' == Lo(g) : true;
        bool qua; // mình ngỏ ý phụ lúc chú đang uống trà: chú qua chỗ tấm lưới ngồi
        public override void Enter(NhaScene s) { qua = false; song = null; }
        public override string Where(Game g) { float h = g.Hour % 24; return qua ? "luoi" : h < 10.5f ? "luoi" : h < 14 ? "tra" : h < 18 ? "luoi" : "tra"; }
        public override string Hello(Game g) => Dark(g) && (!Mua(g) || Life.N("nha:" + key) % 2 == 0) ? Lang.T("Tối dưới này toàn nghe ếch kêu. Ngồi chơi đi con.") : Mua(g) ? Lang.T("Mưa vầy cá không ăn đâu. Vô đây uống trà, tạnh rồi tính.") : Buoi(g) <= 1 ? Lang.T("Nhà tôn trưa hơi hầm. Con ngồi chỗ cửa sổ có gió.") : first;
        protected override string[] Lines(Game g, string at) => at == "tra"
            ? new[] { Lang.T("Trà khổ qua đó, hơi đắng. Uống quen là ghiền."), Lang.T("Hồi lũ năm 2000 nước lên nửa vách. Chú với con chó ở trên ghe ba bữa."), Lang.T("Radio này bắt được có hai đài, mà đài nào cũng rè.") }
            : new[] { Lang.T("Con cá tra nó đi rồi, để lại cho chú cái lỗ bằng cái thúng."), Lang.T("Chú làm tay thôi chứ vẫn nghe được. Con cứ nói chuyện đi."), Lang.T("Giờ ít đứa nào biết đan lưới. Con muốn học thì ngồi xuống đây.") };
        protected override (string name, string[] say)? Thing(Game g, string id)
        {
            switch (id)
            {
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Ngoài sông tối thui, có đốm đèn ghe đi ngang.") : Lang.T("Cửa sổ ngó thẳng ra sông, thấy luôn cái cầu ván.") });
                case "can-cau": return (Lang.T("Cần câu"), new[] { Lang.T("Ba cây cần câu dựng góc nhà, cây giữa quấn băng keo chỗ nứt.") });
                case "ca-go": return (Lang.T("Con cá gỗ"), new[] { Lang.T("Con cá gỗ treo trên vách, dưới có khắc chữ: 9 ký.") });
                case "tu": return (Lang.T("Tủ gỗ nhỏ"), new[] { Lang.T("Trong tủ có bịch trà, hũ muối ớt với cuộn cước mới.") });
                case "den-bao": return (Lang.T("Đèn bão"), new[] { Lang.T("Đèn bão mới thay tim. Dưới này hay cúp điện.") });
                case "bep": return (Lang.T("Bếp củi"), new[] { Lang.T("Bếp củi còn than đỏ, ấm nước đang sôi lụp bụp.") });
                case "lu": return (Lang.T("Phuy nước mưa"), new[] { Lang.T("Phuy nước mưa, trên nắp úp cái gáo dừa.") });
                case "chong": return (Lang.T("Chõng tre"), new[] { Lang.T("Chõng tre trải chiếu, có cái gối ôm cũ mèm.") });
                case "meo": return (Lang.T("Con mèo"), new[] { Lang.T("Con mèo ở đâu qua ngủ ké, chú cũng không đuổi.") });
                case "radio": return (Lang.T("Cái radio"), new[] { Lang.T("Radio gãy ăng ten, thay bằng khúc dây kẽm.") });
                case "luoi": return (Lang.T("Tấm lưới"), new[] { Lo(g) == 3 ? Lang.T("Tấm lưới vá xong rồi, đợi nắng lên đem phơi.") : Lang.T("Tấm lưới đang vá dở, cây kim đan làm bằng tre.") });
            }
            return null;
        }
        // ---------- phụ chú vá lưới ----------
        public override List<(string, Action)> Jobs(Game g, NhaScene s) => new List<(string, Action)> { (Lang.T("Thắt phụ chú mấy mắt lưới"), () => { if (Life.Today("valuoi")) s.Tell(Lang.T("Bữa nay vá vậy được rồi. Để mai làm tiếp.")); else if (s.At == "luoi" && s.HostYen) Va(g, s); else { qua = true; s.Tell(Lang.T("Giờ ít đứa nào biết đan lưới. Con muốn học thì ngồi xuống đây."), 3.6f); } }) };
        public override void Tick(NhaScene s, float dt) { if (qua && s.viec == null && s.At == "luoi" && s.HostYen && !Life.Today("valuoi") && Vector2.Distance(s.Me, s.Host) < 56) { qua = false; Va(s.G, s); } }
        void Va(Game g, NhaScene s)
        {
            s.Tell(Lang.T("Luồn qua, vòng lại, rồi siết. Vậy đó."), 4.5f);
            s.viec = new CanhTay(Lang.T("Thắt mắt lưới"), Pad.On ? Lang.T("Bấm lúc kim ngay giữa vạch") : Lang.T("Bấm E lúc kim ngay giữa vạch"), .95f, (sc, miss) =>
            {
                if (miss < 99) { Life.Add("valuoi"); Life.Mark("valuoi"); Close(g); s.Dung(); } sc.Tell(miss == 0 ? Lang.T("Được đó. Mắt này chắc hơn mắt chú thắt.") : miss < 99 ? Lang.T("Được rồi. Hồi mới học chú còn thắt dính luôn ngón tay.") : Lang.T("Thôi đưa chú gỡ. Mắt này lỏng quá, cá chui lọt hết."));
            }, 3);
        }

        // ---------- sông ngoài cửa sổ: props/nha/song.png gồm cảnh trọn, riêng mặt nước, chiếc xuồng (make_nha_v22.song_ngoai) ----------
        const int W = 58, H = 24, HZ = 11; Img song; bool[] kinh; int gx, gy;
        static int Bam(int n) { unchecked { int h = n * 0x5bd1e995; h ^= (h >> 13) & 0x7ffff; h *= 0x27d4eb2d; return (h >> 8) & 0xffff; } }
        public override void Window(Game g, Img bg, List<int> glass, float t)
        {
            if (song == null) { song = Art.Img("props/nha/song"); kinh = new bool[bg.px.Length]; gx = gy = 9999; foreach (int i in glass) { kinh[i] = true; gx = Mathf.Min(gx, i % bg.w); gy = Mathf.Min(gy, i / bg.w); } }
            float h = g.Hour % 24, toi = Mathf.Clamp01(g.Dark() / .5f), rain = g.weather.rain, chieu = Mathf.Clamp01(1 - Mathf.Abs(h - 17.5f) / 1.4f) * (1 - rain); RoofScene.SkyAt(h, out var top, out var low);
            var xam = Color32.Lerp(new Color32(138, 150, 166, 255), new Color32(40, 44, 66, 255), toi); top = Color32.Lerp(top, xam, rain * .8f); low = Color32.Lerp(low, xam, rain * .75f); var trang = Color32.Lerp(Pal.White, low, .45f);
            Color32 Mau(Color32 c) { if (chieu > 0) c = Color32.Lerp(c, PhoCao.Nhan(c, 1.16f, .92f, .72f), chieu * .75f); if (toi > 0) c = Color32.Lerp(c, PhoCao.Nhan(c, .32f, .38f, .62f), toi); return rain > 0 ? Color32.Lerp(c, low, rain * .3f) : c; }
            Color32 P(int x, int y) => song.px[y * song.w + x]; bool Nuoc(int x, int y) => y >= HZ && P(x, y).Equals(P(x, y + H)); // chỗ thấy mặt nước, không bị lau với cầu che
            foreach (int i in glass)
            {
                int x = i % bg.w - gx, y = i / bg.w - gy; if (x >= W || y >= H) continue; var p = P(x, y); if (p.a == 0) { bg.px[i] = Color32.Lerp(top, low, Mathf.Round(y * .5f) / 5); continue; }
                if (y > HZ + 1 && Nuoc(x, y)) p = P((x + (int)(t * (1.1f + y % 3 * .4f)) + W) % W, y + H); bg.px[i] = Mau(p);
            }
            void Cham(int x, int y, Color32 c) { if (x < 0 || y < 0 || x >= W || y >= H) return; int i = (y + gy) * bg.w + x + gx; if (kinh[i]) bg.px[i] = c; }
            float ky = toi > .5f ? 32 : 52, di = t % ky / 26; bool nguoc = (int)(t / ky) % 2 == 1; // lâu lâu có chiếc xuồng đi ngang, tối thì thấy đốm đèn
            if (di < 1) { int bx = Mathf.RoundToInt(-14 + di * (W + 16)); if (nguoc) bx = W - 14 - bx; for (int y = 0; y < 6; y++) for (int x = 0; x < 13; x++) { var p = P(nguoc ? 12 - x : x, H * 2 + y); int X = bx + x; if (p.a > 0 && X >= 0 && X < W && Nuoc(X, HZ + 2 + y)) Cham(X, HZ + 2 + y, Mau(p)); } int lx = bx + (nguoc ? 2 : 10); if (toi > .3f && lx >= 0 && lx < W) { var den = new Color32(255, 206, 120, 255); if (Nuoc(lx, HZ + 2)) { Cham(lx, HZ + 1, den); Cham(lx, HZ + 2, den); } for (int y = HZ + 8; y < H; y += 2) if (Nuoc(lx, y) && ((int)(t * 3) + y / 2) % 3 != 0) Cham(lx, y, Color32.Lerp(den, Mau(P(lx, y)), .45f)); } }
            for (int k = 0; k < (int)(rain * 24); k++) { int rx = Bam(k) % W, ry = (Bam(k + 99) + (int)(t * 70)) % (H + 6) - 3; for (int y = 0; y < 3; y++) Cham(rx, ry + y, trang); }
        }
        // đèn bão buổi tối: vách với sàn quanh đèn ấm lên
        public override void Extra(NhaScene s, List<(float y, Action draw)> ls, Canvas32 c)
        {
            if (!Toi(s.G)) return; var o = s.O("den-bao"); if (o.width == 0) return; int cx = s.SX(o.x + o.width / 2f), cy = s.SY(o.y + 10); var am = new Color32(255, 190, 96, 15); ls.Add((-.5f, () => { foreach (int r in new[] { 92, 66, 42, 22 }) for (int y = -r; y < r; y += 2) { int w = (int)Mathf.Sqrt(r * r - y * y) / 2 * 2; if (cy + y >= s.SY(7)) c.Fill(cx - w, cy + y, Mathf.Min(w * 2, s.SX(s.San.xMax) - cx + w), 2, am); } }));
        }
        public override string TestJob(Game g)
        {
            string bad = ""; foreach (float hr in new[] { 16f, 12f })
            {
                RealTime.offsetH += RealTime.MinutesUntil(hr) / 60.0 + .02; var s = NhaScene.Test(g, key); Life.Del("d:nhav:" + key); Life.Del("d:valuoi"); int n = Life.N("valuoi"), gp = Life.N("gp:rau"); s.TestQuiet(); Jobs(g, s)[0].Item2(); int k = 0;
                if (hr == 12f) { if (s.viec != null) bad += "chu dang uong tra ma vo viec lien; "; s.TestAt(s.Cho("luoi").x + 24, s.Cho("luoi").y + 8); for (; k < 900 && s.viec == null; k++) { s.TestTick(.05f); Tick(s, .05f); } if (k >= 900) return bad + "chu khong qua cho tam luoi"; }
                var v = s.viec as CanhTay; if (v == null) return bad + hr + "h khong mo duoc viec"; for (int i = 0; i < 3; i++) { if (!v.Tick(s, 0)) { bad += "chua du ba mat da xong; "; break; } v.TestCenter(); v.Tick(s, 0); v.Press(s); } if (v.Tick(s, .05f)) bad += "du ba mat ma chua xong; ";
                s.viec = null; if (Life.N("valuoi") != n + 1 || !Life.Today("valuoi") || Life.N("gp:rau") <= gp) bad += "va xong ma khong ghi; "; Jobs(g, s)[0].Item2(); if (s.viec != null) bad += "mot ngay va hai lan; "; if (hr == 12f) { s.TestQuiet(); for (k = 0; k < 900 && s.At != "tra"; k++) s.TestTick(.05f); if (k >= 900) bad += "va xong chu khong ve uong tra; "; }
            }
            for (int i = 0; i < 7; i++) { Life.Set("valuoi", i); Life.Del("d:valuoi"); int a = Lo(g); Life.Mark("valuoi"); int b = Lo(g); if (a != i % 3 || b != (i > 0 && i % 3 == 0 ? 3 : i % 3)) bad += "tam luoi sai hinh " + i + "; "; }
            var f = NhaScene.Test(g, key); Life.Del("d:valuoi"); int m = Life.N("valuoi"); Va(g, f); var u = f.viec as CanhTay; int z = 0; for (; z < 600 && u.Tick(f, .05f); z++) if (Mathf.Abs(u.TestPos) > .8f) u.Press(f); if (z >= 600) bad += "truot hoai ma khong het viec; "; if (Life.N("valuoi") != m || Life.Today("valuoi")) bad += "truot ma van tinh la va; "; f.viec = null; Life.Set("valuoi", 0); return bad;
        }
    }
}
