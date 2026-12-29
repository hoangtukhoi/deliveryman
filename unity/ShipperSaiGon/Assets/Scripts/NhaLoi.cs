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
        public abstract string title { get; } public abstract string who { get; } public abstract string first { get; } public abstract string refuse { get; } public abstract string picLine { get; }
        public string[] pic => new[] { picLine };
        /// <summary>giờ này chủ nhà ở chỗ nào (tên chỗ trong make_nha_v22.py)</summary>
        public abstract string Where(Game g); public abstract string Hello(Game g);
        /// <summary>chuyện trò theo chỗ chủ nhà đang ở</summary>
        protected abstract string[] Lines(Game g, string at);
        /// <summary>xem đồ: tên món, các câu. null: món này không bấm được</summary>
        protected abstract (string name, string[] say)? Thing(Game g, string id);
        public virtual bool Show(Game g, string flag) => true;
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
        public static Loi Of(string key) { if (all.TryGetValue(key, out var l)) return l; l = key == "ba_tu" ? new NhaBaTu() : (Loi)null; return all[key] = l; }
    }

    // ---------------- Bà Tư ----------------
    public class NhaBaTu : Loi
    {
        public NhaBaTu() { key = "ba_tu"; kind = "ped-batu"; face = "ba-cu"; gift = "batu"; }
        public override string title => Lang.T("Nhà Bà Tư"); public override string who => Lang.T("Bà Tư");
        public override string first => Lang.T("Vô đi con. Nhà bà nhỏ, cứ ngồi đại chỗ nào mát thì ngồi."); public override string refuse => Lang.T("Nhà bà đang bừa lắm, bữa khác con ghé nghen.");
        public override string picLine => Lang.T("Tranh mình tặng, bà treo kế bên hình ông.");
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
}
