// Bản 2.1 đợt 2: mèo ghé phòng. Đồ cũ mua về còn mùi nhà cũ, nên mèo của người bán tìm tới nằm ké: 15 con theo 15 bộ của Chợ Đồ Cũ, 5 con hoang tới theo trời (mưa, khuya, đêm rằm), theo hồ cá, theo tranh mình vẽ.
//   Mỗi lần một con, nằm chơi vài phút rồi về. Đi vắng thì có khi nó cũng ghé, bảng "Trong lúc bạn đi vắng" ghi lại. Vuốt, cho ăn thì mau quen hơn; bỏ qua cũng không mất gì.
//   Sổ mèo ghé (mở từ Album, Sổ khách ghé): gợi ý con chưa gặp, hình chụp với món nó mê, lời nhắn của chủ.
// Lưu trong Life: "mg:<mã>" điểm quen, "mgn:<mã>" số lần ghé, "mgd:<mã>" ngày gặp đầu (tính từ 1/1/2026), "mgs:<mã>" đã gặp tận mặt, "mgi:<mã>" món nằm lần chót (thứ tự trong Town.All + 1),
//   "mgm:<mã>" chủ đã nhắn, "mgq:<mã>" lần chót tha quà (ngày phố), "mg_next" phút thật con kế ghé được.
// Hình: art/src/make_cats_v21.py (dáng mèo bản 2.0, pha màu lông mới).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class VisitCat { public string id, set, name, hint, first, row, msg, from; public string[] also; public string Owner => set == null ? null : Market.Sets[Market.SetIdx(set)].who; }

    public static class CatGuest
    {
        public static bool On(Game g) => Market.On(g);
        public const int KNOW = 4, PAL = 9;                  // điểm quen: chịu đứng yên chụp hình, thành bạn
        const int GAP0 = 12, GAP1 = 30;                      // phút thật giữa hai lần ghé
        public static VisitCat[] All => _All.V;
        static VisitCat V(string id, string set, string name, string hint, string first, string row, string msg, string from = null, params string[] also) => new VisitCat { id = id, set = set, name = name, hint = hint, first = first, row = row, msg = msg, from = from, also = also };
        // {0} = món nó nằm kế bên
        static readonly Tr<VisitCat[]> _All = new Tr<VisitCat[]>(() => new[]
        {
            V("do-re", "nhac", Lang.T("Đô Rê"), Lang.T("Hồi trước ở lớp đàn của thầy Khôi."), Lang.T("Con mèo đen trắng đi một vòng quanh phòng rồi tới nằm kế {0}. Nó ngó bạn, kêu một tiếng ngắn."), Lang.T("Nằm kế {0} tới trưa. Dưới hẻm có người dạo đàn, nó vểnh tai nghe hết bài mới về."),
                Lang.T("Em ơi, con Đô Rê hay qua chỗ em phải không? Hồi còn ở lớp, cứ có học trò đàn là nó nằm ngủ. Em cho nó nằm ké nghen."), null, "guitar", "trong", "loa-keo"),
            V("tra-lai", "tra", Lang.T("Trà Lài"), Lang.T("Mèo nhà bà Hai Sen, sáng nào cũng ngồi coi pha trà."), Lang.T("Con mèo màu kem rón rén đi vô, ngửi {0} rồi ngồi xuống, hai chân trước chụm lại ngay ngắn."), Lang.T("Ngồi kế {0} cả buổi sáng, nghe Dì Nga rót nước là ngó qua."),
                Lang.T("Con Trà Lài qua chơi với con hả? Hồi ông còn, ông pha trà là nó ngồi kế bên. Bà dọn đi, nó cứ kiếm chỗ cũ. Cảm ơn con nghen."), null, "ban-tra", "binh-bong"),
            V("phan", "truong", Lang.T("Phấn"), Lang.T("Mèo của trường cũ, quen ngủ trong lớp."), Lang.T("Con mèo trắng tai đen đi dọc bờ tường, ngó hết phòng một lượt rồi mới chịu ngồi kế {0}."), Lang.T("Ngủ kế {0}. Năm giờ chiều nó dậy đi về, đúng giờ tan học."),
                Lang.T("Em ơi, Phấn nó qua bên em hả? Nó ở trường từ hồi nhỏ xíu, học trò thay phiên nhau cho ăn. Trường dời đi, cô đem nó về nhà mà nó cứ đi kiếm."), null, "ke-sach", "dia-cau", "giay-khen"),
            V("lem", "ve", Lang.T("Lem"), Lang.T("Mèo nhà Nhật, hay đạp lên tranh chưa khô."), Lang.T("Con mèo tam thể tới ngửi {0}, nhảy mũi một cái rồi nằm xuống. Lông nó chỗ cam chỗ đen, nhìn như ai vẩy cọ."), Lang.T("Nằm ngủ kế {0}, lúc về để lại mấy dấu chân trên sàn."),
                Lang.T("Anh ơi, con Lem qua phòng anh đúng không? Hồi trước nó hay đạp lên tranh em. Có bức em phải vẽ mấy dấu chân đó thành bông hoa luôn."), null, "tranh", "tranh-be-na"),
            V("tep", "song", Lang.T("Tép"), Lang.T("Theo bác Ba dưới ghe tám năm, lên bờ ngủ không được."), Lang.T("Con mèo vằn nâu vô phòng, ngửi {0} thiệt lâu rồi nằm xuống, quay mặt ra cửa."), Lang.T("Nằm kế {0}, gió lùa vô là ngủ liền."),
                Lang.T("Con Tép theo bác dưới ghe tám năm đó con. Lên bờ nó ngủ không được, cứ đi lòng vòng. Nó chịu nằm chỗ con thì con để nó nằm nghen."), null, "ca-go", "anh-chieu", "hu-dua"),
            V("so-tam", "game", Lang.T("Số Tám"), Lang.T("Canh tiệm game của anh Tín, con nít trong hẻm đứa nào cũng biết."), Lang.T("Con mèo đen ngực trắng ngồi trước {0}, ngó bạn rồi ngó món đồ, chờ coi bạn có chơi không."), Lang.T("Ngồi trước {0} chờ người chơi. Chờ hoài không ai chơi nên đi về."),
                Lang.T("Con Số Tám nhà anh ghé em hoài phải không? Hồi tiệm còn mở, đứa nào chơi máy là nó đứng dậy ngó liền. Giờ tiệm đóng cửa rồi, nó rảnh nên cứ đi chơi suốt."), null, "poster", "van-truot"),
            V("ba-cu", "ngoai", Lang.T("Bà Cụ"), Lang.T("Mèo của ngoại chị Hòa, mười sáu tuổi, đi đâu cũng chậm."), Lang.T("Con mèo già lông xám đi chậm rì vô phòng, tới {0} thì nằm xuống, thở ra một cái."), Lang.T("Ngủ kế {0} từ sáng tới chiều, ngáy nghe rõ lắm."),
                Lang.T("Bà Cụ nhà chị mười sáu tuổi rồi đó em. Hồi ngoại còn, tối nào nó cũng nằm dưới chân ngoại. Nó chịu qua nằm chỗ em, chị mừng lắm."), null, "dong-ho", "den-bao"),
            V("may", "mo", Lang.T("Mây"), Lang.T("Mèo của Thư, ngủ một ngày gần hai chục tiếng."), Lang.T("Con mèo xám nhạt chui vô êm ru, lăn một vòng kế {0} rồi ngủ luôn."), Lang.T("Ngủ kế {0} quên giờ về. Trời tối, mẹ Thư phải đi kiếm."),
                Lang.T("Anh ơi, mẹ em nói Mây đi chơi cả ngày, hóa ra nó qua phòng anh. Em ở ký túc xá nhớ nó quá. Bữa nào anh chụp nó gửi em một tấm nha."), null, "gau-bong", "den", "day-sao"),
            V("rau-ma", "vuon", Lang.T("Rau Má"), Lang.T("Mèo nhà anh Lâm, thấy lá là gặm."), Lang.T("Con mèo vằn đi thẳng tới {0}, gặm thử một miếng rồi nhả ra, nằm xuống làm như không có gì."), Lang.T("Nằm dưới {0} tránh nắng. Có cái lá bị gặm mất một góc."),
                Lang.T("Rau Má nhà anh qua gặm cây của em hả? Anh trồng cây gì nó gặm cây đó, vợ anh cản không nổi. Em để chậu xương rồng ra ngoài là nó chừa."), null, "cay-canh", "cay-sanh", "cay-mai"),
            V("bac-xiu", "caphe", Lang.T("Bạc Xỉu"), Lang.T("Hồi trước trực quán của Trinh với Hậu, khách nào cũng vuốt."), Lang.T("Con mèo nâu sữa nhảy vô phòng, ngồi kế {0} ngoe nguẩy cái đuôi, giống đang chờ khách."), Lang.T("Ngồi trực kế {0} nguyên buổi. Không có khách nào, nó ngủ."),
                Lang.T("Bạn ơi, Bạc Xỉu nhà Trinh hay qua bạn phải không? Hồi còn quán, có người ngày nào cũng tới, kêu một ly đá chanh rồi ngồi chơi với nó tới chiều."), null, "ban-ghe"),
            V("oc-que", "kem", Lang.T("Ốc Quế"), Lang.T("Mèo tiệm kem chú Phước, thèm kem mà không được ăn."), Lang.T("Con mèo vàng liếm mép đi vô, ngửi quanh {0} coi có gì ăn không. Không có, nó nằm xuống chờ."), Lang.T("Nằm chờ kế {0}. Dì Nga đem ra miếng cá khô, nó ngửi rồi mới chịu ăn."),
                Lang.T("Thằng Ốc Quế mò qua con hả? Nó thèm kem lắm mà ăn vô là đau bụng. Nó có xin thì con làm lơ giùm chú nghen."), null, "quat"),
            V("bi-ve", "choi", Lang.T("Bi Ve"), Lang.T("Mèo nhà anh Quân, cái gì lăn được là nó rượt."), Lang.T("Con mèo mắt xanh tròn vo khều {0} một cái, nhảy lùi lại, rồi khều thêm cái nữa."), Lang.T("Chơi một mình với {0}. Cục bi của ai lăn tuốt vô gầm giường."),
                Lang.T("Con Bi Ve nó qua em chơi hả? Hồi hai đứa nhà anh còn nhỏ, tụi nó giành nhau ôm con này hoài. Giờ tụi nó lớn rồi, còn nó vẫn ham chơi."), null, "robot-tit", "linh-go", "ke-do-choi"),
            V("cuc-ta", "tap", Lang.T("Cục Tạ"), Lang.T("Bảy ký, nhà anh Hùng, chưa tập bữa nào."), Lang.T("Con mèo mập đi vô, nằm phịch xuống kế {0}. Ngó kỹ mới thấy nó ngủ rồi."), Lang.T("Nằm kế {0} cả buổi, trở mình đúng một lần."),
                Lang.T("Cục Tạ nhà anh bảy ký đó em. Anh mua máy về cho hai anh em cùng tập, nó leo lên máy ngủ, anh thấy vậy cũng đi ngủ luôn."), null, "tham"),
            V("khoi", "ma", Lang.T("Khói"), Lang.T("Mèo đoàn kịch chị Kiều, đi không nghe tiếng."), Lang.T("Không biết con mèo xám khói vô hồi nào. Quay lại đã thấy nó ngồi kế {0}, ngó bạn trân trân."), Lang.T("Không ai thấy nó vô. Chỉ có lông xám dính trên {0}."),
                Lang.T("Con Khói qua em hả? Hồi diễn kịch ma, có bữa nó đi ngang sân khấu, khán giả hét to hơn lúc con ma ra. Chị tính trả lương cho nó luôn đó."), null, "ma-treo", "dau-bi", "den-bi-ngo-lon", "vac-xanh", "mang-nhen"),
            V("co-vat", "baotang", Lang.T("Cổ Vật"), Lang.T("Ở bảo tàng ông Tám Cổ, ngồi im tới nỗi khách tưởng là tượng."), Lang.T("Con mèo vàng đốm bước vô thong thả, ngồi thẳng lưng kế {0}, nãy giờ chưa nhúc nhích."), Lang.T("Ngồi kế {0} im re. Dì Nga quét bụi suýt quét luôn nó."),
                Lang.T("Con Cổ Vật nhà ông đó con. Hồi bảo tàng còn mở, khách hay sờ thử coi nó thiệt hay giả. Nó ghé thì con cứ để nó ngồi, nó không phá đâu."), null, "cup-dai-ca"),
            V("mua", null, Lang.T("Mưa"), Lang.T("Mèo hoang. Trời mưa mới thấy mặt."), Lang.T("Trời mưa, con mèo xám trắng ướt nhẹp chui vô đứng sát cửa. Bạn lấy khăn lau, nó đứng yên cho lau."), Lang.T("Mưa lớn, nó vô trú tới lúc tạnh. Trước cửa còn mấy dấu chân ướt."),
                Lang.T("Con mèo hay tới lúc mưa đó, dì để sẵn cái khăn cũ ở cửa cho nó rồi. Nó tới thì con lau giùm dì nghen."), Lang.T("Dì Nga")),
            V("cu-dem", null, Lang.T("Cú Đêm"), Lang.T("Mèo hoang. Khuya, người ta ngủ hết nó mới ra."), Lang.T("Khuya rồi mà có hai con mắt vàng ngó ra từ góc phòng. Lại gần mới thấy là con mèo nâu đen."), Lang.T("Khuya nó tới, ngồi một mình tới gần sáng mới đi."),
                Lang.T("Con mèo mắt vàng đó khuya nào cũng ngồi trên đầu tường. Dì đi khóa cổng, có nó ngồi đó dì cũng đỡ sợ."), Lang.T("Dì Nga")),
            V("them", null, Lang.T("Thèm"), Lang.T("Mèo hoang. Nhà nào nuôi cá là nó biết."), Lang.T("Con mèo trắng đuôi cam ngồi trước {0}, mắt dõi theo từng con cá. Thỉnh thoảng nó lại liếm mép."), Lang.T("Ngồi ngó {0} cả buổi. Đếm lại thì cá còn đủ."),
                Lang.T("Con mèo trắng đuôi cam đó hay ngồi với ông ngoài bãi. Ông câu được con nào nó ngó con đó, mà chưa ăn vụng bao giờ. Con yên tâm."), Lang.T("Ông Sáu Câu")),
            V("giam-khao", null, Lang.T("Giám Khảo"), Lang.T("Mèo hoang. Phòng treo từ ba bức tranh tự vẽ thì nó tới coi."), Lang.T("Con mèo trắng có khoang xám quanh một mắt đi coi từng bức tranh, rồi ngồi xuống ngó hoài một bức."), Lang.T("Đi coi hết tranh trên tường rồi về, không chê bức nào."),
                Lang.T("Anh ơi, con mèo có khoang xám ở mắt hồi trước hay vô phòng tranh trường em. Nó ngồi trước tranh đứa nào là cả lớp bắt đứa đó khao."), "Nhật"),
            V("trang", null, Lang.T("Trăng"), Lang.T("Mèo hoang. Đêm rằm mới tới."), Lang.T("Đêm rằm, con mèo vàng nhạt ngồi dưới cửa sổ, ngửa mặt ngó trăng. Bạn tới gần nó cũng không quay lại."), Lang.T("Đêm qua trăng sáng, nó ngồi bên cửa sổ tới khi trăng lặn."),
                Lang.T("Rằm nào dì cũng thấy con mèo vàng đó trên nóc nhà. Hồi nhỏ dì cũng thấy một con giống y vậy. Chắc con cháu nó."), Lang.T("Dì Nga")),
        });
        public static VisitCat Of(string id) => Array.Find(All, c => c.id == id);
        public static int Pts(VisitCat c) => Life.N("mg:" + c.id);
        public static int N(VisitCat c) => Life.N("mgn:" + c.id);
        public static int Met { get { int n = 0; foreach (var c in All) if (N(c) > 0) n++; return n; } }
        public static int Pals { get { int n = 0; foreach (var c in All) if (Pts(c) >= PAL) n++; return n; } }
        static int Min => RealTime.Min;
        static float Rnd(float a, float b) => UnityEngine.Random.Range(a, b);

        // ---------- con nào ghé được ----------
        static bool Set(VisitCat c, string key) { var f = Town.Def(key); return c.set != null && f != null && f.set == c.set || Array.IndexOf(c.also, key) >= 0; }
        /// <summary>mấy món nó mê đang bày ở phòng này</summary>
        public static List<Room.Item> Fav(VisitCat c, int room) => Room.Items(room).FindAll(it => c.id == "them" ? it.key == "kv-hoca" && Tank.Count(it.key) > 0 || it.key == "be-ca" : c.id == "giam-khao" ? Gallery.IndexOf(it.key) >= 0 : Set(c, it.key));
        /// <summary>lúc này nó chịu tới phòng này không</summary>
        public static bool Can(Game g, VisitCat c, int room)
        {
            float h = g.Hour % 24;
            switch (c.id)
            {
                case "mua": return room == 0 && g.weather.Raining;
                case "cu-dem": return room == 0 && (h >= 22 || h < 4.5f);
                case "trang": return room == 0 && (h >= 18.5f || h < 4.5f) && DoiMa.FullMoon(g);
                case "giam-khao": return Gallery.HungN >= 3 && Fav(c, room).Count > 0;
                default: return Fav(c, room).Count > 0;
            }
        }
        // ưu tiên con chưa gặp, rồi tới con còn ít điểm; con mới ghé xong thì nhường con khác
        static VisitCat Pick(Game g, int room)
        {
            var l = new List<(VisitCat c, float w)>(); float sum = 0;
            foreach (var c in All) { if (!Can(g, c, room)) continue; float w = (N(c) == 0 ? 3 : Pts(c) < PAL ? 1.6f : 1) * (c.set == null ? 1.6f : 1) * (Life.N("mg_last") == Array.IndexOf(All, c) + 1 ? .1f : 1); l.Add((c, w)); sum += w; }
            float r = UnityEngine.Random.value * sum; foreach (var (c, w) in l) if ((r -= w) <= 0) return c; return l.Count > 0 ? l[l.Count - 1].c : null;
        }
        static string Low(string key) => Market.Low(Town.Def(key)?.name ?? "");

        /// <summary>thêm một lần ghé: ghi sổ, tới mức bạn thì chủ nhắn</summary>
        static void Count(Game g, VisitCat c, string item)
        {
            Life.Set("mg_last", Array.IndexOf(All, c) + 1); if (Life.Add("mgn:" + c.id) == 1) Life.Set("mgd:" + c.id, (int)(RealTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays);
            if (item != null) Life.Set("mgi:" + c.id, Array.FindIndex(Town.All, f => f.id == item) + 1); Bond(g, c, 1);
        }
        public static void Bond(Game g, VisitCat c, int n)
        {
            Life.Add("mg:" + c.id, n); if (Pts(c) < PAL || Life.N("mgm:" + c.id) > 0) return;
            if (c.set != null && !Array.Exists(Market.OfSet(c.set), f => Town.Has(f.id))) return; // chưa mua món nào của người ta thì chưa quen chủ
            Life.Set("mgm:" + c.id, 1); g.ui.Notify(c.msg, c.set != null ? c.Owner : c.from); Life.Soul(g, 1);
        }

        // ---------- lúc đi vắng ----------
        public static Guests.Row AwayRow(Game g, double h, float luck)
        {
            if (!On(g) || h < 2 || luck > .7f) return null;
            var l = new List<(VisitCat c, int room)>(); for (int r = 0; r <= Market.Rooms; r++) foreach (var c in All) if (c.set != null || c.id == "them" || c.id == "giam-khao" || h >= 6) if (c.id == "cu-dem" || c.id == "mua" ? r == 0 && h >= 6 : Can(g, c, r)) l.Add((c, r));
            if (l.Count == 0) return null; l.Sort((a, b) => N(a.c).CompareTo(N(b.c))); var p = l[UnityEngine.Random.Range(0, Mathf.Max(1, (l.Count + 1) / 2))];
            var fav = Fav(p.c, p.room); string it = fav.Count > 0 ? fav[UnityEngine.Random.Range(0, fav.Count)].key : null; Count(g, p.c, it); Rest(20);
            return new Guests.Row { icon = "props/cath-" + p.c.id, title = p.c.name + (p.c.set != null ? string.Format(Lang.T(" · mèo nhà {0}"), p.c.Owner) : Lang.T(" · mèo hoang")), text = string.Format(p.c.row, it == null ? "" : Low(it)) };
        }

        // ---------- con đang ở trong phòng ----------
        class Vis
        {
            public VisitCat c; public string item; public Vector2 p, spot, from, dst; public List<Vector2> way; public int wi, st, room; // st 0 đi vô, 1 ở chơi, 2 đi ra
            public Toys.Seat seat; public bool up, flip, pet, fed; public float hop = -1, stay, t, eat; public int row = Cats.SIT; public Cats.Mind m = new Cats.Mind(); public Img[] fr;
        }
        static Vis now; static float wait = 20;
        static readonly Dictionary<string, Img[]> cache = new Dictionary<string, Img[]>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { now = null; wait = 20; cache.Clear(); }
        static Img[] Load(string id) { if (cache.TryGetValue(id, out var fr)) return fr; var im = Art.Img("props/cath-" + id); int cw = im.h, n = im.w / cw; fr = new Img[n]; for (int i = 0; i < n; i++) fr[i] = im.Sub(i * cw, 0, cw, im.h); return cache[id] = fr; }
        public static Img Face(string id, int row = Cats.SIT, int f = 0) => Load(id)[row * Cats.NF + f % Cats.NF];
        public static VisitCat Now => now != null && now.room == Room.cur ? now.c : null;
        /// <summary>món nó đang nằm lên, để mèo nhà mình khỏi giành</summary>
        public static string SeatKey => now != null && now.room == Room.cur && now.seat != null ? now.seat.key : null;
        static Vector2 Gate(int room) => room == 0 ? new Vector2(336, 326) : new Vector2(40, 228);
        static Vector2 Head() => now == null ? Vector2.zero : new Vector2(now.p.x, now.p.y - 66);
        static void Rest(int min) { int n = min + UnityEngine.Random.Range(0, GAP1 - GAP0); if (Room.Shown("kv-thammeo")) n = n * 2 / 3; Life.Set("mg_next", Min + n); }

        /// <summary>vô phòng: tới giờ thì có khi đã thấy nó nằm sẵn, không thì lát nữa nó đi vô</summary>
        public static void Enter(Game g, Func<float, float, bool> free)
        {
            now = null; wait = Rnd(18, 50); if (!On(g) || Min < Life.N("mg_next") || UnityEngine.Random.value > .45f) return;
            var c = Pick(g, Room.cur); if (c != null) Arrive(g, c, true, free);
        }
        public static void Leave() { if (now != null) Rest(GAP0); now = null; }

        static bool Arrive(Game g, VisitCat c, bool inside, Func<float, float, bool> free, string want = null)
        {
            if (!Art.Has("props/cath-" + c.id)) return false;
            var v = new Vis { c = c, fr = Load(c.id), room = Room.cur, stay = Rnd(110, 200), p = Gate(Room.cur) }; var fav = Fav(c, Room.cur); if (want != null) fav.RemoveAll(z => z.key != want);
            for (int i = fav.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (fav[i], fav[j]) = (fav[j], fav[i]); }
            bool Go(Vector2 to) { if (!free(to.x, to.y)) return false; var w = RoomWalk.Path(v.p, to, free, false); if (w == null) return false; v.way = w; v.wi = 0; v.spot = to; return true; }
            bool ok = false;
            if (c.id != "them" && c.id != "giam-khao") foreach (var it in fav) { var s = Toys.FindSeat(RoomCats.Taken, free, it.key); if (s != null && Go(s.front)) { v.seat = s; v.item = it.key; ok = true; break; } }
            // đừng ngồi khuất sau món khác: lượt đầu chỉ chọn chỗ thấy rõ, hết chỗ mới chịu khuất
            bool Hid(Vector2 q) { var a = new RectInt((int)q.x - 30, (int)q.y - 66, 60, 66); foreach (var it in Room.Items()) { if (it.wall || it.under || it.Pos.y <= q.y) continue; var b = it.Rect; int w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.x, b.x), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.y, b.y); if (w > 0 && h > 0 && w * h > 1100) return true; } return false; }
            for (int pass = 0; pass < 2 && !ok; pass++) foreach (var it in fav) // không leo lên được thì nằm kế bên
            {
                float w = it.im.w * 1.5f + 30, y = Mathf.Max(it.Pos.y, 150); foreach (float dy in new[] { 34f, 6, -8, 60, -24, 84 }) { foreach (float dx in new[] { 0f, w, -w, w + 30, -w - 30 }) { var q = new Vector2(it.Pos.x + dx, y + dy); if ((dx != 0 || dy > 30) && (pass > 0 || !Hid(q)) && Go(q)) { ok = true; break; } } if (ok) break; }
                if (ok) { v.item = it.key; break; }
            }
            for (int pass = 0; pass < 2 && !ok && fav.Count == 0; pass++) foreach (var q in c.id == "mua" ? new[] { new Vector2(408, 312), new Vector2(264, 312), new Vector2(420, 290) } : c.id == "trang" ? new[] { new Vector2(384, 168), new Vector2(276, 168), new Vector2(330, 192), new Vector2(330, 216), new Vector2(276, 216), new Vector2(384, 240) } : new[] { new Vector2(576, 312), new Vector2(66, 312), new Vector2(570, 210), new Vector2(200, 168) }) if ((pass > 0 || !Hid(q)) && Go(q)) { ok = true; break; }
            if (!ok) return false;
            now = v; if (inside) { v.st = 1; if (v.seat != null) Up(v); else { v.p = v.spot; v.row = v.m.st = Cats.SIT; v.m.left = 6; } } else { v.m.st = Cats.SIDE; Sfx.Play("click", .25f, .8f); }
            g.ui.Toast(N(c) == 0 ? inside ? Lang.T("Có con mèo lạ đang nằm trong phòng.") : Lang.T("Có con mèo lạ đi vô phòng.") : string.Format(inside ? Lang.T("{0} qua chơi, nằm chờ sẵn trong phòng.") : Lang.T("{0} ghé chơi."), c.name)); Count(g, c, v.item); if (inside) Settle(g);
            return true;
        }
        static void Up(Vis v) { v.up = true; v.hop = -1; v.p = v.seat.at; v.flip = false; v.m.t = 0; v.m.st = v.row = UnityEngine.Random.value < .5f ? Cats.SLEEP : Cats.SIT; v.m.left = 6 + UnityEngine.Random.value * 10; }
        static void Jump(Vis v, bool up) { v.from = v.p; v.dst = up ? v.seat.at : v.seat.front; v.up = up; v.hop = 0; v.flip = v.dst.x > v.from.x; v.row = Cats.SIDE; Sfx.Play("click", .25f, .7f); }
        // tới chỗ rồi: lần đầu gặp thì tả nó, bạn thân thì có khi tha quà, mèo nhà mình lại ngửi
        static void Settle(Game g)
        {
            var v = now; var c = v.c; if (Life.N("mgs:" + c.id) == 0) { Life.Set("mgs:" + c.id, 1); g.home?.Say(c.name, string.Format(c.first, v.item == null ? "" : Low(v.item)), 11); Life.Soul(g, 1); Toys.Emo(Toys.ASK, Head, 2); }
            else if (Pts(c) >= PAL && g.day - Life.N("mgq:" + c.id, -99) >= 2 && UnityEngine.Random.value < .45f)
            {
                int bi = Bag.Find(new[] { "ca-ro", "ca-diec", "ca-ro", "ca-bong", "ve-chai", "linh-kien" }[UnityEngine.Random.Range(0, 6)]);
                if (bi >= 0 && Bag.Put(g, bi, 1) == null) { Life.Set("mgq:" + c.id, g.day); g.home?.Say(c.name, string.Format(Lang.T("{0} tha tới để kế chân bạn: {1}. Nó ngó bạn, chờ khen."), c.name, Bag.Defs[bi].name.ToLower()), 9); Toys.Emo(Toys.HEART, Head, 2); Sfx.Play("pick"); }
            }
            RoomCats.Watch(new Vector2Int((int)v.spot.x, (int)v.spot.y), 7, 1);
        }

        public static void Update(Game g, float dt, Func<float, float, bool> free, bool busy)
        {
            if (!On(g)) return;
            if (now == null)
            {
                if ((wait -= dt) > 0) return; wait = 3; if (busy || g.ui.modal != null || g.ui.minigame != null || Min < Life.N("mg_next")) return;
                var c = Pick(g, Room.cur); if (c == null || !Arrive(g, c, false, free)) wait = 12; return;
            }
            var v = now; v.t += dt; v.m.t += dt; v.stay -= dt; if (v.room != Room.cur) { if (v.stay <= 0) Leave(); return; }
            if (v.hop >= 0)
            {
                v.hop += dt / .34f; float u = Mathf.Min(1, v.hop); v.p = Vector2.Lerp(v.from, v.dst, u) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 24); if (v.hop < 1) return;
                v.hop = -1; v.p = v.dst; if (v.up) { Up(v); if (v.st == 0) { v.st = 1; Settle(g); } } else { v.seat = null; v.row = v.m.st = Cats.SIT; v.m.t = 0; v.m.left = 1; if (v.st == 1 && v.stay > 0) { v.spot = v.p; } } return;
            }
            if (v.st == 1)
            {
                if (v.eat > 0) { v.row = Cats.EAT; v.flip = false; if ((v.eat -= dt) <= 0) { v.m.st = v.row = Cats.LICK; v.m.t = 0; v.m.left = 4; Toys.Emo(Toys.HEART, Head, 1.6f); } return; }
                if (v.up && !Toys.Holds(v.seat)) { Jump(v, false); return; }
                if (v.stay <= 0) { if (v.up) { Jump(v, false); return; } v.st = 2; v.way = RoomWalk.Path(v.p, Gate(v.room), free, false); v.wi = 0; if (v.way == null) { Leave(); return; } v.m.st = Cats.SIDE; v.m.t = 0; return; }
                if (!v.up && !free(v.p.x, v.p.y)) { v.stay = 0; return; } // chỗ nằm bị kê đồ lên: đi về
                v.row = v.m.st; if ((v.m.left -= dt) > 0) return;
                float r = UnityEngine.Random.value; v.m.t = 0; v.m.st = v.m.st == Cats.SIT ? r < .4f ? Cats.LICK : Cats.SLEEP : Cats.SIT; v.m.left = v.m.st == Cats.SLEEP ? 12 + r * 18 : 4 + r * 6; if (v.m.st == Cats.SLEEP) Toys.Emo(Toys.ZZZ, Head, 2, 1.5f); return;
            }
            // đi vô, đi ra
            var d = v.way[v.wi] - v.p;
            if (d.magnitude < 3)
            {
                if (v.wi + 1 < v.way.Count) { v.wi++; return; }
                if (v.st == 2) { Leave(); return; }
                if (v.seat != null && Toys.Holds(v.seat)) { Jump(v, true); return; }
                v.seat = null; v.st = 1; v.p = v.spot; v.row = v.m.st = Cats.SIT; v.m.t = 0; v.m.left = 6; Settle(g); return;
            }
            var e = Mathf.Abs(d.x) > 2 ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y)); v.p += e * Mathf.Min((v.c.id == "ba-cu" ? 34 : 52) * dt, e.x != 0 ? Mathf.Abs(d.x) : Mathf.Abs(d.y)); v.row = e.x != 0 ? Cats.SIDE : e.y > 0 ? Cats.DOWN : Cats.UP; v.flip = e.x > 0;
            if (v.t > 60 && v.st == 0) Leave(); // lỡ kẹt thì thôi
        }

        public static void Layers(List<(float y, Action draw)> l, Action<Img, float, float, bool> blit, Action<float, float> shadow)
        {
            var v = now; if (v == null || v.room != Room.cur) return; float y = v.hop >= 0 ? Mathf.Max(v.seat.front.y, v.seat.layer) : v.up ? v.seat.layer + .2f : v.p.y; bool sh = v.hop < 0 && !v.up;
            l.Add((y, () => { if (sh) shadow(v.p.x, v.p.y); blit(v.fr[v.m.Frame(v.row)], v.p.x, v.p.y, v.flip && v.row == Cats.SIDE); }));
        }
        public static bool Near(Vector2 p, float r) => now != null && now.room == Room.cur && Vector2.Distance(now.p + new Vector2(0, -30), p) < r;
        public static Vector2 At => now == null ? Vector2.zero : now.p;

        // ---------- vuốt, cho ăn ----------
        public static void Menu(Game g)
        {
            var v = now; if (v == null) return; var c = v.c; int p = Pts(c); var ch = new List<(string, Action)>();
            ch.Add((Lang.T("Vuốt thử"), () => Pet(g))); if (!v.fed) Cats.FeedChoices(ch, i => Feed(g, i)); ch.Add((Lang.T("Coi sổ mèo ghé"), () => CatBook.Open(g, c.id))); ch.Add((Lang.T("Thôi"), null));
            string s = p >= PAL ? string.Format(Lang.T("{0} cọ đầu vô chân bạn, nằm tỉnh bơ như ở nhà nó."), c.name) : p >= KNOW ? string.Format(Lang.T("{0} nhận ra bạn rồi, đuôi dựng lên."), c.name) : c.set != null ? string.Format(Lang.T("Trên vòng cổ khắc chữ {0}. Nó ngó bạn, chưa chịu lại gần."), c.name) : string.Format(Lang.T("Bà con trong xóm kêu nó là {0}. Nó ngó bạn, chưa chịu lại gần."), c.name);
            Life.Ask(g, c.name, "shipper", new[] { ("", s) }, ch.ToArray());
        }
        public static void Pet(Game g)
        {
            var v = now; if (v == null) return; var c = v.c; int p = Pts(c);
            if (v.pet) { g.home?.Say(c.name, Lang.T("Vuốt nữa là nó ngồi dậy liếm lại lông. Thôi, cho nó nằm."), 6); Sfx.Play("click", .5f); return; }
            v.pet = true; Bond(g, c, 1); if (p < KNOW) { g.home?.Say(c.name, Lang.T("Nó lùi lại hai bước, ngửi ngửi tay bạn. Bữa khác chắc nó chịu."), 7); Toys.Emo(Toys.DOTS, Head, 1.6f); Sfx.Play("click", .5f, .8f); return; }
            Needs.Buff("vui"); Sfx.Play("meo", .5f); Toys.Emo(Toys.HEART, Head, 2); g.home?.Say(c.name, p < PAL ? Lang.T("Nó đứng yên cho vuốt, mắt lim dim.") : Lang.T("Nó lăn ra đưa cái bụng. Vuốt được ba cái thì nó ôm tay cắn nhẹ."), 7);
        }
        public static void Feed(Game g, int i)
        {
            var v = now; if (v == null || v.fed || i < 0 || Bag.n[i] <= 0) return; Bag.n[i]--; v.fed = true; v.stay = Mathf.Max(v.stay, 40);
            if (v.st == 1 && !v.up) { v.eat = 3.2f; v.m.t = 0; } Bond(g, v.c, 2); Sfx.Play("pick"); g.home?.Say(v.c.name, Lang.T("Nó ăn sạch, liếm mép rồi ngó bạn, coi còn nữa không."), 7); if (v.up) Toys.Emo(Toys.HEART, Head, 2, .6f);
        }

        // ---------- bài tự thử, menu thử ----------
        public static bool TestCome(Game g, string id, bool inside, Func<float, float, bool> free, string want = null) { now = null; return Arrive(g, Of(id), inside, free, want); }
        public static string TestState => now == null ? "khong" : now.c.id + " st" + now.st + (now.up ? " up" : "") + " p" + now.p + " item=" + now.item + " stay" + now.stay.ToString("0");
        public static void TestStay(float s) { if (now != null) now.stay = s; }
        public static void TestSleep() { if (now != null) { now.m.st = now.row = Cats.SLEEP; now.m.left = 99; } }
    }

    // ---------- sổ mèo ghé ----------
    public class CatBook : IMinigame, IPadBook
    {
        readonly Game g; int sel, frames; float T;
        public static readonly RectInt Swap = new RectInt(186, 12, 130, 21); // nút đổi qua lại giữa sổ khách ghé với sổ mèo ghé
        public CatBook(Game g, string id) { this.g = g; sel = id == null ? 0 : Mathf.Max(0, Array.FindIndex(CatGuest.All, c => c.id == id)); if (id == null) for (int i = 0; i < CatGuest.All.Length; i++) if (CatGuest.N(CatGuest.All[i]) > 0) { sel = i; break; } }
        public static void Open(Game g, string id = null) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new CatBook(g, id); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        static void Clip(Canvas32 c, Img im, int x, int feet, RectInt r, bool dark = false)
        {
            int x0 = x - im.w, y0 = feet - im.h * 2; for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; int a = x0 + i * 2, b = y0 + j * 2; if (p.a == 0 || a < r.x || b < r.y || a + 2 > r.xMax || b + 2 > r.yMax) continue; c.Fill(a, b, 2, 2, dark ? MarketUi.Dim : p); }
        }
        // hình chụp: con mèo với món nó mê
        void Snap(Ui u, Canvas32 c, VisitCat k, int x, int y)
        {
            c.Fill(x, y, 140, 118, Pal.Outline); c.Fill(x + 1, y + 1, 138, 116, MarketUi.Paper); var r = new RectInt(x + 7, y + 7, 126, 90); int pts = CatGuest.Pts(k); bool met = CatGuest.N(k) > 0;
            c.Fill(r.x - 1, r.y - 1, r.width + 2, r.height + 2, Pal.Outline);
            if (!met || pts < CatGuest.KNOW) { c.Fill(r.x, r.y, r.width, r.height, MarketUi.Bar); if (met) Clip(c, CatGuest.Face(k.id, Cats.SIT, (int)(T * 4)), r.x + 63, r.yMax - 14, r); else { Clip(c, CatGuest.Face(k.id), r.x + 63, r.yMax - 14, r, true); c.TextOutlined(Art.F24, "?", r.x + 63, r.y + 24, Pal.White, 1); } }
            else
            {
                c.Fill(r.x, r.y, r.width, 50, new Color32(240, 217, 150, 255)); c.Fill(r.x, r.y + 48, r.width, 3, new Color32(204, 160, 96, 255)); c.Fill(r.x, r.y + 51, r.width, 39, new Color32(214, 200, 186, 255));
                int ti = Life.N("mgi:" + k.id) - 1; var f = ti >= 0 && ti < Town.All.Length ? Town.All[ti] : null; string art = f == null ? null : Gallery.Live(f.id) ?? "props/room2-" + f.id; var im = art != null && Art.Has(art) ? Art.Img(art) : null; int cx = r.x + 63, feet = r.yMax - 12;
                var cat = CatGuest.Face(k.id, pts >= CatGuest.PAL ? Cats.SLEEP : Cats.SIT, (int)(T * (pts >= CatGuest.PAL ? 2.5f : 4))); int dx = 0, up = 0; bool on = im != null && Toys.CanPerch(f.id, out dx, out up);
                if (im == null) Clip(c, cat, cx, feet, r); else if (f.wall) { Clip(c, im, cx, r.y + 46, r); Clip(c, cat, cx, feet, r); } else if (on) { Clip(c, im, cx, feet, r); Clip(c, cat, cx + dx * 2, feet - up * 2, r); } else { Clip(c, im, cx - 22, feet - 6, r); Clip(c, cat, cx + 30, feet, r); }
            }
            c.Text(u.F10, met ? k.name : Lang.T("chưa gặp"), x + 70, y + 99, Pal.Outline, 1);
        }
        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            var all = CatGuest.All; const int COLS = 5; if (Inp.Down(K.Right)) sel = (sel + 1) % all.Length; if (Inp.Down(K.Left)) sel = (sel + all.Length - 1) % all.Length; if (Inp.Down(K.Down)) sel = Mathf.Min(all.Length - 1, sel + COLS); if (Inp.Down(K.Up)) sel = Mathf.Max(0, sel - COLS);
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click, hit = false; c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Sổ mèo ghé"), 40, 14, Pal.White, 0); int pal = CatGuest.Pals; c.TextOutlined(u.F10, string.Format(Lang.T("{0}/{1} con · {2} con thành bạn"), CatGuest.Met, all.Length, pal), 600, 16, Pal.WallYLight, 2);
            for (int i = 0; i < all.Length; i++)
            {
                var r = new RectInt(36 + i % COLS * 62, 36 + i / COLS * 66, 60, 64); bool met = CatGuest.N(all[i]) > 0, hv = r.Contains(ms); if (click && hv) { sel = i; hit = true; click = false; Sfx.Play("click"); }
                GridShop.Slot(c, r, hv || i == sel); Clip(c, CatGuest.Face(all[i].id, Cats.SIT, i == sel ? (int)(T * 4) : 0), r.x + 30, r.y + 58, r, !met);
                if (CatGuest.Pts(all[i]) >= CatGuest.PAL) c.TextOutlined(u.F10, "★", r.xMax - 5, r.y + 2, Pal.WallY, 2);
            }
            var k = all[sel]; int n = CatGuest.N(k), pts = CatGuest.Pts(k); const int X = 352, W = 252; c.Fill(X, 36, W, 262, Pal.Outline); c.Fill(X + 1, 37, W - 2, 260, MarketUi.Paper); Snap(u, c, k, X + 8, 44);
            int y = 46, tx = X + 154; void Side(string s, Color32 col) { foreach (var l in u.F10.Wrap(s, 92)) { c.Text(u.F10, l, tx, y, col, 0); y += 13; } y += 3; }
            if (n > 0) { Side(k.set != null ? string.Format(Lang.T("Mèo nhà {0}"), k.Owner) : Lang.T("Mèo hoang"), Pal.OrangeDark); Side(string.Format(Lang.T("Ghé {0} lần"), n), Pal.Outline); Side(new DateTime(2026, 1, 1).AddDays(Life.N("mgd:" + k.id)).ToString("dd/MM/yyyy"), Pal.TealDark); Side(pts >= CatGuest.PAL ? Lang.T("★ Bạn thân") : pts >= CatGuest.KNOW ? Lang.T("Quen mặt") : Lang.T("Còn lạ"), Pal.TealDark); }
            else if (k.set != null) Side(string.Format(Lang.T("Hay nằm gần mấy món trong bộ {0}."), Market.Sets[Market.SetIdx(k.set)].name), Pal.OrangeDark);
            y = 170; void Para(string head, string body) { c.Text(u.F10, head, X + 10, y, Pal.OrangeDark, 0); y += 13; foreach (var s in u.F10.Wrap(body, W - 20)) { if (y > 284) break; c.Text(u.F10, s, X + 10, y, Pal.Outline, 0); y += 13; } y += 5; }
            Para(Lang.T("Nghe nói"), k.hint); if (Life.N("mgm:" + k.id) > 0) Para(k.set != null ? k.Owner : k.from, k.msg); else if (n > 0) Para(Lang.T("Sao cho quen"), pts < CatGuest.KNOW ? Lang.T("Nó ghé thì vuốt thử, cho ăn một miếng. Quen rồi nó mới chịu đứng yên cho chụp hình.") : Lang.T("Nó chịu cho vuốt rồi. Ghé thêm vài lần nữa là thành bạn."));
            string tip = null; foreach (var a in all) if (CatGuest.N(a) == 0 && CatGuest.Can(g, a, 0)) { tip = Lang.T("Phòng đang có món con mèo lạ mê. Ngồi chơi một lát là nó tới."); break; }
            c.TextOutlined(u.F10, u.Fit(u.F10, tip ?? (CatGuest.Met == all.Length ? Lang.T("Gặp đủ hai mươi con rồi.") : Lang.T("Bày thêm đồ của bộ khác thì có con khác tới.")), 520), 40, 318, Pal.WallYLight, 0);
            GridShop.WoodBtn(c, Swap, Swap.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Sổ khách ghé"), Swap.x + Swap.width / 2, Swap.y + 5, Pal.WallYLight, 1); if (click && Swap.Contains(ms)) { GuestBook.Open(g); return; }
            if (click && !hit && !new RectInt(24, 8, 592, 344).Contains(ms)) Close();
        }
    }
}
