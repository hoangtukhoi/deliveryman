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

        public string[] Look(Game g, string id) { var t = Thing(g, id); return t == null || t.Value.say.Length == 0 ? null : t.Value.say; }
        public string Name(string id) => id == "tranh" ? Lang.T("Bức tranh") : Thing(Game.I, id)?.name ?? "";
        public string Chat(Game g, NhaScene s) { var l = Lines(g, s.At); return l.Length == 0 ? "" : l[(Life.Add("nhac:" + key + ":" + s.At) - 1) % l.Length]; }

        protected static bool Done(Game g, string ev) => g.story.done.Contains(ev);
        protected static int Buoi(Game g) { float h = g.Hour % 24; return h < 11 ? 0 : h < 14 ? 1 : h < 18 ? 2 : 3; } // sáng, trưa, chiều, tối
        protected static bool Dark(Game g) { float h = g.Hour % 24; return h >= 18.5f || h < 5.5f; }
        /// <summary>làm chung một việc: thân thêm chút xíu, mỗi ngày một lần</summary>
        protected void Close(Game g) { if (Life.Today("nhav:" + key)) return; Life.Mark("nhav:" + key); Needs.Buff("vui"); var f = Array.Find(Friends.All, z => z.key == key); if (f != null) Friends.Add(g, f, 2, true); }

        /// <summary>tự thử: làm trọn việc nhỏ của nhà này, trả về lỗi, "" là chạy đúng</summary>
        public virtual string TestJob(Game g) => "";

        static readonly Dictionary<string, Loi> all = new Dictionary<string, Loi>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => all.Clear();
        public static Loi Of(string key) { if (all.TryGetValue(key, out var l)) return l; l = key == "ba_tu" ? new NhaBaTu() : key == "be_na" ? new NhaBeNa() : key == "lan_nguoi_yeu" ? new NhaLan() : (Loi)null; return all[key] = l; }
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
        public override string Hello(Game g) { int b = Buoi(g); return b == 0 ? Lang.T("Con ghé sớm vậy, ăn uống gì chưa?") : b == 1 ? Lang.T("Nắng vậy mà cũng chạy hả con? Vô đây, bà bật quạt rồi.") : b == 2 ? Lang.T("Tới hồi nào vậy? Bà lo ngó cây kim, không hay.") : Lang.T("Chạy xong rồi hả con? Ngồi nghỉ chút đi."); }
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
                case "hinh-ong": return (Lang.T("Hình ông Tư"), new[] { Lang.T("Hình ông Tư hồi trẻ, tóc chải ngược, áo sơ mi trắng.") });
                case "tu-bep": case "tu-bep-2": return (Lang.T("Tủ bếp"), new[] { Lang.T("Hũ nào cũng dán tên: quế, hồi, thảo quả. Chữ viết to đùng.") });
                case "bep": return (Lang.T("Bếp"), new[] { Lang.T("Nồi nước lèo còn nóng. Mới hé nắp ra đã muốn xin một tô.") });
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
                case "cua-so": return (Lang.T("Cửa sổ"), new[] { Dark(g) ? Lang.T("Đèn đường ngay cửa sổ, khỏi bật đèn cũng đọc được chữ.") : Lang.T("Gió vô mát. Giấy trên bàn phải lấy ly trà chặn lại.") });
                case "ke-sach": case "ke-sach-2": case "ke-nho": return (Lang.T("Kệ sách"), new[] { Lang.T("Kệ sách xếp theo màu gáy. Muốn kiếm cuốn nào phải nhớ nó màu gì.") });
                case "ban-viet": return (Lang.T("Bàn viết"), new[] { Lang.T("Trên bàn có ba cây bút, cây nào cũng bị cắn đầu."), Ke(g) ? Lang.T("Tập vở bìa dán hình con mèo, để ngay trên bàn.") : Lang.T("Ngăn bàn dưới cùng đóng chặt. Lan ngó mình một cái, thôi khỏi mở.") });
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
            new[] { Lang.T("Nửa đêm có tiếng xe qua"), Lang.T("Đèn đầu hẻm sáng, nhà nhà ngủ say"), Lang.T("Ai còn chở gió trên tay"), Lang.T("Thổi cho mát hết đêm nay rồi về."), Lang.T("Đem về trước cửa nhà này rồi đi."), Lang.T("Giao xong đơn cuối về ngay, trễ rồi.") },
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
}
