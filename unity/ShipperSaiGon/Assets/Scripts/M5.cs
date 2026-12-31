// Bản 1.5 (PLAN_1.5.md): map 5 Phố Mới Sao Mai + tàu điện nối các map.
// Metro: mỗi map có một cửa ga ở góc công viên (map 5 thì là Ga tàu điện Sao Mai). 15k, 20 phút, tới thẳng cửa ga map đã mở.
// Các tòa nhà riêng của map 5 đi qua Spots.Enter -> SaoMai.Enter. Số đếm lưu qua Life như mọi thứ khác.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Metro
    {
        public const int FARE = 15000, RIDE = 20;
        static Vector2? gate; // cửa ga của map hiện tại

        public static void Build(World w)
        {
            gate = null;
            if (Game.I != null && Game.I.challenge) return;
            if (w.named.TryGetValue("ga_sao_mai", out var st)) { gate = st.door; return; }
            Block park = null;
            foreach (var b in w.blocks) if (b.park) park = b;
            if (park == null || !Art.Has("race/metro")) return;
            float x = (park.ox + 14f) * World.T, y = (park.oy + 16.8f) * World.T; // cầu thang xuống ga nằm gọn trong góc cỏ, không lấn ra vỉa hè/đường
            Art.SR("Metro", Art.Spr("race/metro", Art.Bottom), x, y, Art.Sort(y), w.root);
            w.solids.Add(new Rect(x - 22, y - 46, 44, 42)); // cửa ga là một khối, không đi xuyên; chừa mép dưới để đứng ở cửa bấm vào
            gate = new Vector2(x, y + 6);
        }

        public static void AddStop(World w)
        {
            if (gate == null || (Game.I != null && Game.I.challenge) || w.named.ContainsKey("ga_sao_mai")) return;
            var p = gate.Value;
            Food.stops.Add(new Stop { kind = "metro", name = Lang.T("Ga tàu điện"), pos = p, labelY = p.y - 98 });
        }

        public static void Enter(Game g)
        {
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, tàu điện không chở hàng giao gấp đâu")); return; }
            var ch = new List<(string, Action)>();
            for (int i = 0; i < Maps.All.Length; i++)
            {
                if (i == Maps.cur) continue;
                int to = i;
                var m = Maps.All[i];
                if (m.noel && Maps.Open(i) && !PhoNoel.Open(g)) { ch.Add((m.name + Lang.T(" · chỉ mở nửa đầu tháng Giáng Sinh"), () => g.ui.Toast(Lang.T("Phố Noel chỉ mở từ đầu tháng Giáng Sinh tới hết mùa lễ (ngày ") + PhoNoel.FirstDay(g) + "-" + (PhoNoel.FirstDay(g) + 13) + Lang.T(" mỗi năm). Hôm nay là ngày ") + g.day + "."))); continue; }
                if (m.noel && Maps.Open(i) && !PhoNoel.Train(g)) { ch.Add((m.name + Lang.T(" · tàu chạy từ 16h"), () => g.ui.Toast(Lang.T("Phố Noel lên đèn lúc chiều tối, tàu chạy từ 16h.")))); continue; }
                if (m.camp && Maps.Open(i) && !HoTrang.Open(g)) { ch.Add((m.name + Lang.T(" · chỉ mở đêm rằm và mùa Trung Thu"), () => g.ui.Toast(RealTime.On ? Lang.T("Tàu lên Hồ Trăng Rằm chỉ chạy đêm rằm, mùa Trung Thu với đợt cắm trại tháng 8.") : Lang.T("Tàu lên Hồ Trăng Rằm chỉ chạy đêm rằm (ngày 7, 14, 21...) và mùa Trung Thu. Hôm nay là ngày ") + g.day + "."))); continue; }
                if (m.camp && Maps.Open(i) && !HoTrang.Train(g)) { ch.Add((m.name + Lang.T(" · đêm nay mở, tàu chạy từ 17h"), () => g.ui.Toast(Lang.T("Đêm nay hồ mở trại! Tàu chạy từ 17h, lên kịp ngắm hoàng hôn.")))); continue; }
                if (m.haunt && Maps.Open(i) && !DoiMa.NightTrain(g)) ch.Add((m.name + Lang.T(" · chỉ có chuyến đêm, từ 18h"), () => g.ui.Toast(Lang.T("Tàu lên Đồi Sương Mù chỉ chạy ban đêm, từ 18h. Ban ngày không có chuyến đâu."))));
                else if (Maps.Open(i)) ch.Add((m.name + (m.haunt ? Lang.T(" · chuyến đêm") : m.camp ? HoTrang.Trai ? Lang.T(" · cắm trại") : Lang.T(" · đêm rằm") : m.noel ? Lang.T(" · mùa Noel") : "") + " (" + Data.K(FARE) + ")", () => Ride(g, to)));
                else ch.Add((m.name + Lang.T(" · cần cấp ") + m.needLv, () => g.ui.Toast(Lang.T("Ga đó chưa mở với bạn: lên cấp ") + m.needLv + Lang.T(" đã"))));
            }
            ch.Add((Lang.T("Thôi, chạy xe cho mát"), null));
            Life.Ask(g, Lang.T("Ga tàu điện"), "khach-nu", new[] { (Lang.T("Chị bán vé"), Lang.T("Tàu điện chạy vòng qua hết các phường, ") + RIDE + Lang.T(" phút là tới. Xe máy gửi theo toa hàng, xuống ga là có xe chạy liền. Đi đâu em?")) }, ch.ToArray());
        }

        static void Ride(Game g, int to)
        {
            if (!Maps.Open(to) || !Life.Spend(g, FARE)) return;
            Sfx.Play("select");
            g.Skip(RIDE);
            g.SwitchMap(to, 1);
            if (gate != null) { g.P.x = gate.Value.x; g.P.y = gate.Value.y + 14; g.P.a = Mathf.PI / 2; g.SnapCamera(); }
            int n = Life.Add("metro_rides");
            if (Maps.Cur.haunt && DoiMa.FullMoon(g) && Life.N("d:moon") != g.day) { Life.Set("d:moon", g.day); g.ui.Toast(Lang.T("Đêm nay trăng tròn: ma trên đồi ra đông lắm, nhớ cầm máy chụp!")); }
            if (Maps.Cur.noel && Life.N("noel_arrive") == 0) { Life.Set("noel_arrive", 1); g.ui.Toast(Lang.T("Ga Phố Noel: chuông leng keng, đèn nhấp nháy, ba mươi hai độ mà ai cũng choàng khăn.")); return; }
            if (Maps.Cur.camp && Life.N("camp_arrive") == 0) { Life.Set("camp_arrive", 1); g.ui.Toast(HoTrang.Trai ? Lang.T("Ga Hồ Trăng Rằm: mới bước xuống đã nghe mùi khói củi thông, tụi nhỏ chạy rần rần quanh mấy cái lều.") : Lang.T("Ga Hồ Trăng Rằm: mùi khói củi thông, tiếng đàn ghi-ta, trăng tròn vành vạnh trên mặt hồ.")); return; }
            if (Maps.Cur.haunt && Life.N("haunt_arrive") == 0) { Life.Set("haunt_arrive", 1); g.ui.Toast(Lang.T("Ga cuối: Đồi Sương Mù. Cửa tàu mở ra toàn sương, có ai đó vẫy tay chào...")); return; }
            g.ui.Toast(n == 1 ? Lang.T("Chuyến tàu điện đầu tiên! Mát lạnh, êm ru, xe máy chờ sẵn ở cửa ga") : Lang.T("Tới ga ") + Maps.Cur.name);
            if (Maps.Cur.Remote && !Life.Today("train_tale") && UnityEngine.Random.value < .4f) { Life.Mark("train_tale"); TrainTale(g); }
        }

        // bản 1.7b: chuyến tàu đêm lên đồi / lên hồ, lâu lâu ngồi chung toa với hành khách lạ (mỗi ngày tối đa một chuyện)
        public static void TrainTale(Game g)
        {
            const string T = "Chuyến tàu đêm";
            int k = Life.Add("train_tales") % 5;
            (string, Action) Bye = (Lang.T("Gật đầu chào, xuống tàu"), null);
            switch (k)
            {
                case 0:
                    Life.Ask(g, Lang.T(T), "khach-nu", new[] { (Lang.T("Cô soát vé"), Lang.T("Toa cuối chỉ có mình bạn. Cô soát vé đi ngang, bấm lỗ vé, rồi khựng lại: \"Ủa, toa này đâu có chạy chuyến đêm... Thôi, chắc tui nhớ lộn.\" Cô bước qua toa sau. Cửa thông toa vẫn đóng.")) },
                        (Lang.T("Mở cửa toa sau ra coi"), () => { Life.Soul(g, 1); Life.Say(g, Lang.T(T), "shipper", "", Lang.T("Toa sau trống trơn, ghế còn ấm. Trên ghế có cái kẹp vé, kèm tờ giấy: \"Đi đường bình an.\" Bạn cất vô túi.")); }), Bye);
                    break;
                case 1:
                    Life.Ask(g, Lang.T(T), "ma-xanh", new[] { (Lang.T("Hành khách mặc đồ xanh"), Lang.T("Ông khách ngồi đối diện xanh lè từ đầu tới chân, ôm bó nhang chưa đốt. \"Con đi đâu giờ này? Tui đi thăm nhà, mỗi rằm về một lần. Tàu này êm hơn hồi tui còn đi xe đò nhiều lắm.\"")) },
                        (Lang.T("Hỏi nhà ông ở đâu"), () => { Needs.Buff("vui"); Life.Say(g, Lang.T(T), "ma-xanh", Lang.T("Hành khách mặc đồ xanh"), Lang.T("\"Nhà tui ở trên đồi, ngay hàng mộ thứ ba, cái bia có con quạ đậu. Rảnh ghé chơi, tui mời trà. Trà hơi nguội.\" (Vui vẻ)")); }),
                        (Lang.T("Mời ông cái bánh"), () => { Life.Soul(g, 2); Life.Say(g, Lang.T(T), "ma-xanh", Lang.T("Hành khách mặc đồ xanh"), Lang.T("Ông cầm bánh, ngửi một hơi dài rồi trả lại: \"Cảm ơn con. Tụi tui ngửi mùi là no rồi.\" Cái bánh vẫn nguyên, mà hết thơm.")); }));
                    break;
                case 2:
                    Life.Ask(g, Lang.T(T), "be-na", new[] { (Lang.T("Bé gái ôm đèn"), Lang.T("Một bé gái ôm cái đèn lồng giấy ngồi kế bên, chân đung đưa không chạm sàn. \"Anh ơi, lồng đèn em tắt mất rồi. Tới ga mà đèn không sáng là ba em không thấy em.\"")) },
                        (Lang.T("Lấy hột quẹt thắp giùm"), () => { Life.Soul(g, 2); Life.Rep(g, 1); Life.Say(g, Lang.T(T), "be-na", Lang.T("Bé gái ôm đèn"), Lang.T("Đèn sáng lên, vàng ấm cả toa. Tới ga, bé chạy xuống trước, một người đàn ông ẵm bé lên quay vòng vòng. Bạn chớp mắt cái thì sân ga trống trơn, chỉ còn cái đèn đỏ treo ở cột. (Danh tiếng +1)")); }),
                        Bye);
                    break;
                case 3:
                    Life.Ask(g, Lang.T(T), "ong-cu", new[] { (Lang.T("Ông lái tàu"), Lang.T("Loa toa kêu rè rè: \"Đây là chuyến tàu đêm. Hành khách đi ga cuối vui lòng... ờ... vui lòng đừng ngó ra cửa sổ đoạn qua hầm. Cảm ơn.\"")) },
                        (Lang.T("Ngó ra cửa sổ"), () => { Needs.Hurt(1); Life.Say(g, Lang.T(T), "shipper", "", Lang.T("Ngoài cửa sổ tối thui, chỉ có bóng bạn phản chiếu. Bóng bạn ngó lại, nháy mắt. Bạn không có nháy mắt. (-1 sức khỏe vì giật mình)")); }),
                        (Lang.T("Nghe lời, nhắm mắt"), () => { Needs.Buff("tinh"); Life.Say(g, Lang.T(T), "shipper", "", Lang.T("Bạn nhắm mắt chợp một giấc ngắn. Tỉnh dậy đã tới ga, người nhẹ hều. (Tỉnh táo)")); }));
                    break;
                default:
                    Life.Ask(g, Lang.T(T), "khach-nam", new[] { (Lang.T("Anh shipper khác"), Lang.T("Một anh shipper áo cam ngồi gục đầu ngủ, thùng hàng ôm trong lòng ghi \"Giao trước 12h\". Không biết 12h trưa hay 12h đêm, cũng không biết năm nào.")) },
                        (Lang.T("Gọi anh ta dậy"), () => { Life.Pay(g, 30000); Life.Say(g, Lang.T(T), "khach-nam", Lang.T("Anh shipper khác"), Lang.T("Anh ta giật mình: \"Chết, trễ đơn!\" rồi dúi cho bạn 30k: \"Cảm ơn đồng nghiệp! Tui ngủ quên trên tàu này lâu lắm rồi.\" Anh ta bước xuống ga, đi xuyên qua cái cột. (+30k)")); }),
                        Bye);
                    break;
            }
        }
    }

    public static class SaoMai
    {
        public static readonly string[] Ids = { "cao_oc_sao_mai", "khach_san_hoang_hon", "truong_sao_mai", "ga_sao_mai" };

        public static string Verb(string id) => id == "cao_oc_sao_mai" ? Lang.T("Vào làm việc") : id == "ga_sao_mai" ? Lang.T("Đi tàu điện") : id == "khach_san_hoang_hon" ? Lang.T("Vào sảnh") : Lang.T("Ghé vào");

        public static void Enter(Game g, string id)
        {
            switch (id)
            {
                case "cao_oc_sao_mai": Office(g); break;
                case "khach_san_hoang_hon": Hotel(g); break;
                case "truong_sao_mai": School(g); break;
                case "ga_sao_mai": Metro.Enter(g); break;
            }
        }

        static (string, Action) Bye => (Lang.T("Chào rồi đi"), null);

        static bool Free(Game g)
        {
            if (g.orders.active.Count == 0) return true;
            g.ui.Toast(Lang.T("Còn đơn đang giao, giao xong rồi hãy làm việc khác"));
            Sfx.Play("lose", .6f);
            return false;
        }
        static bool Once(Game g, string key)
        {
            if (!Life.Today(key)) return true;
            g.ui.Toast(Lang.T("Hôm nay làm rồi, mai ghé lại"));
            return false;
        }

        // ---------- Cao ốc Sao Mai: thang máy giờ trưa ----------
        static void Office(Game g)
        {
            Life.Ask(g, Lang.T("Cao ốc Sao Mai"), "khach-nam", new[] { (Lang.T("Anh lễ tân"), Lang.T("Trưa nào cũng vậy: cả tòa đặt cơm cùng lúc, shipper không được lên lầu, thang máy thì ai cũng bấm. Em chạy thang giùm anh, chia cơm cho từng tầng được không? Trả 150k.")) },
                (Lang.T("Chạy thang giờ trưa (11h–13h)"), () =>
                {
                    if (g.Hour < 11 || g.Hour >= 13) { g.ui.Toast(Lang.T("Giờ cơm trưa mới cần người chạy thang: 11h–13h")); return; }
                    if (!Once(g, "lift") || !Free(g)) return;
                    Life.Mark("lift");
                    g.ui.minigame = new LiftRush(w =>
                    {
                        g.ui.minigame = null; g.Skip(35);
                        Life.Pay(g, w ? 150000 : 50000); Life.Rep(g, w ? 3 : 0);
                        Life.Say(g, Lang.T("Cao ốc Sao Mai"), "khach-nam", Lang.T("Anh lễ tân"), w ? Lang.T("Mười hai phần cơm, không phần nào nguội! Cả tòa khen rần rần trong nhóm chat. 150k nè, mai trưa ghé nữa. (Danh tiếng +3)")
                            : Lang.T("Còn vài phần chưa tới, tầng trên gọi xuống hỏi quá trời. Thôi cũng cảm ơn em, cầm 50k uống nước."));
                    });
                }),
                (Lang.T("Lên sân thượng hóng gió"), () =>
                {
                    if (!Once(g, "rooftop") || !Free(g)) return;
                    Life.Mark("rooftop"); g.Skip(15); Needs.Buff("tinh"); Needs.Heal(3);
                    Life.Say(g, Lang.T("Sân thượng cao ốc"), "shipper", "", Lang.T("Từ tầng 30 nhìn xuống, mấy con đường mình chạy mỗi ngày nhỏ xíu như sợi chỉ. Gió biển thổi tạt qua cầu, mát rượi. (Tỉnh táo)"));
                }), Bye);
        }

        // ---------- Khách sạn Hoàng Hôn: ngủ trưa ----------
        public const int NAP = 80000;
        static void Hotel(Game g)
        {
            Life.Ask(g, Lang.T("Khách sạn Hoàng Hôn"), "khach-nu", new[] { (Lang.T("Chị lễ tân"), Lang.T("Phòng nghỉ trưa có máy lạnh, rèm kín, gối êm. Hai tiếng thôi, đúng giờ chị gọi dậy. Shipper hay ghé lắm.")) },
                (Lang.T("Nghỉ trưa 2 tiếng (") + Data.K(NAP) + Lang.T(", +25 sức khỏe)"), () =>
                {
                    if (!Once(g, "nap") || !Free(g)) return;
                    if (!Life.Spend(g, NAP)) return;
                    Life.Mark("nap");
                    g.Skip(120); Needs.Heal(25); Needs.Buff("tinh");
                    Life.Say(g, Lang.T("Khách sạn Hoàng Hôn"), "shipper", "", Lang.T("Vừa đặt lưng xuống là ngủ. Tỉnh dậy nghe tiếng sóng ngoài cửa sổ, người nhẹ tênh. (+25 sức khỏe, tỉnh táo)"));
                }),
                (Lang.T("Hỏi giá phòng qua đêm"), () => Life.Say(g, Lang.T("Khách sạn Hoàng Hôn"), "khach-nu", Lang.T("Chị lễ tân"), Lang.T("Qua đêm thì hai triệu rưỡi, view biển. Mà em ở trọ có một triệu mấy một tháng, ngủ ở đây một đêm bằng hai tháng tiền nhà đó em."))), Bye);
        }

        // ---------- Trường Sao Mai: lớp lái xe an toàn + sân bóng rổ ----------
        public const int CLASS = 50000;
        static void School(Game g)
        {
            bool cert = Life.N("school_cert") > 0;
            Life.Ask(g, Lang.T("Trường Sao Mai"), "ong-cu", new[] { (Lang.T("Thầy Ba"), cert ? Lang.T("Ồ, học trò lái xe giỏi của thầy! Giấy khen còn đó chứ? Rảnh thì xuống sân chơi bóng rổ với tụi nhỏ.")
                : Lang.T("Buổi tối trường mở lớp lái xe an toàn cho anh em shipper. Thi đúng năm câu, thầy cấp giấy khen: từ đó về sau, đi đâu bị phạt cũng được giảm.")) },
                (cert ? Lang.T("Đã có giấy khen lái xe an toàn") : Lang.T("Học lớp lái xe (") + Data.K(CLASS) + Lang.T(", thi 5 câu)"), () =>
                {
                    if (cert) { g.ui.Toast(Lang.T("Giấy khen có rồi: tiền phạt luôn giảm 30%")); return; }
                    if (!Once(g, "class") || !Free(g)) return;
                    if (!Life.Spend(g, CLASS)) return;
                    Life.Mark("class"); g.Skip(30);
                    Spots.LawQuiz(g, Lang.T("Lớp lái xe an toàn"), "ong-cu", Lang.T("Thầy Ba"), 5, ok =>
                    {
                        if (ok == 5) { Life.Set("school_cert", 1); Life.Rep(g, 3); Sfx.Play("win"); }
                        Life.Say(g, Lang.T("Lớp lái xe an toàn"), "ong-cu", Lang.T("Thầy Ba"), ok == 5 ? Lang.T("Năm trên năm! Giấy khen đây. Từ giờ bị phạt thì đưa giấy ra, các anh giảm cho 30%. Mà thầy mong em khỏi phải đưa. (Danh tiếng +3)")
                            : ok + Lang.T(" trên 5. Mai tới học lại, thầy thu thêm 50k tiền điện thôi."));
                    });
                }),
                (Lang.T("Ném rổ với tụi nhỏ"), () =>
                {
                    if (!Once(g, "hoop") || !Free(g)) return;
                    Life.Mark("hoop");
                    g.ui.minigame = new HoopShot(n =>
                    {
                        g.ui.minigame = null; g.Skip(25);
                        bool w = n >= 3;
                        Needs.Buff(w ? "vui" : "sung"); Needs.Hurt(4);
                        if (w) Life.Pay(g, 40000);
                        int best = Mathf.Max(Life.N("hoop_best"), n); Life.Set("hoop_best", best); Le.Played(g, "ro");
                        Life.Say(g, Lang.T("Sân bóng rổ"), "tit", Lang.T("Tụi nhỏ"), w ? Lang.T("Vô ") + n + Lang.T("/5 trái! Anh shipper ném như thiệt! Tụi em hùn tiền mời anh ly trà sữa nè (40k).")
                            : Lang.T("Vô ") + n + Lang.T("/5... Anh chạy xe giỏi chứ ném rổ thì để tụi em dạy. Mai ra chơi tiếp nha!"));
                    });
                }), Bye);
        }

        // giấy khen của trường: mọi khoản phạt giảm 30% (sau phiếu giảm nửa của phường nếu có)
        public static int Fine(int amount) => Life.N("school_cert") > 0 ? Mathf.RoundToInt(amount * .7f / 1000f) * 1000 : amount;
    }

    // ---------- Minigame: chạy thang máy giờ trưa ----------
    // Hình toàn LimeZu (art/src/make_lz_mini_v15.py): hành lang từng tầng, cửa thang máy động, người chờ là sprite người đi đường.
    // ↑ ↓ chạy thang từng tầng (camera theo thang), SPACE mở cửa: giao hết phần cơm của tầng đó. Có người bấm thang chen ngang.
    public class LiftRush : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        const int FLOORS = 12, BAGS = 12, S = 2, FH = 56 * S, VX = 16, VY = 46;
        const float LIMIT = 45, MOVE = .32f;
        static readonly string[] Peds = { "ped-man", "ped-girl", "ped-boss", "ped-chimai", "ped-lan", "ped-uncle", "ped-bena", "ped-chunam", "ped-batu", "ped-dinga" };
        readonly Action<bool> onEnd;
        readonly int[] want = new int[FLOORS + 1];  // số phần cơm còn phải giao ở mỗi tầng
        readonly float[] wait = new float[FLOORS + 1];
        readonly System.Random R = new System.Random();
        int floor = 1, target = 1, left = BAGS, frames;
        float t, moveT, doorT, stuckT;
        string msg = Lang.T("↑ ↓ chạy thang · SPACE mở cửa giao cơm · có người bấm thang thì phải dừng");
        bool finished, won;

        public LiftRush(Action<bool> onEnd)
        {
            this.onEnd = onEnd;
            for (int i = 0; i < BAGS; i++) want[2 + R.Next(FLOORS - 1)]++;
        }

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(won); return; }
            if (n == -2) Door();
        }

        void Door()
        {
            if (moveT > 0 || doorT > 0) return;
            doorT = 1f; Sfx.Play("select", .5f);
            if (want[floor] > 0)
            {
                left -= want[floor]; Sfx.Play("coin", .7f);
                msg = Lang.T("Tầng ") + floor + Lang.T(": giao ") + want[floor] + Lang.T(" phần. Còn ") + left + Lang.T(" phần.");
                want[floor] = 0;
            }
            else msg = Lang.T("Tầng ") + floor + Lang.T(" không ai đặt. Người ta nhìn bạn khó hiểu.");
        }

        void Tick(float dt)
        {
            if (finished) return;
            t += dt;
            for (int f = 1; f <= FLOORS; f++) if (want[f] > 0) wait[f] += dt;
            if (doorT > 0) doorT -= dt;
            if (stuckT > 0) { stuckT -= dt; return; }
            if (moveT > 0)
            {
                moveT -= dt;
                if (moveT <= 0)
                {
                    floor = target;
                    // giờ trưa: thỉnh thoảng có người bấm gọi thang, thang dừng lại mở cửa vô ích
                    if (R.NextDouble() < .13 && want[floor] == 0) { stuckT = 1.2f; doorT = 1.2f; Sfx.Play("click"); msg = Lang.T("Ai bấm thang ở tầng ") + floor + Lang.T("... rồi đi thang bộ. Mất 1 giây."); }
                }
            }
            else if (doorT <= 0)
            {
                if (Inp.Held(K.Up) && floor < FLOORS) { target = floor + 1; moveT = MOVE; }
                else if (Inp.Held(K.Down) && floor > 1) { target = floor - 1; moveT = MOVE; }
            }
            if (left <= 0) { finished = won = true; Sfx.Play("win"); msg = Lang.T("Giao hết 12 phần! Cả tòa ăn cơm còn nóng."); }
            else if (t >= LIMIT) { finished = true; Sfx.Play("lose"); msg = Lang.T("Hết giờ cơm trưa, còn ") + left + Lang.T(" phần chưa tới tay."); }
        }

        float Shown => moveT > 0 ? Mathf.Lerp(target, floor, moveT / MOVE) : floor;

        // khung cửa thang: 14 khung đóng -> mở -> đóng; doorT chạy 1 -> 0
        Img DoorFrame(int f)
        {
            int k = f == floor && doorT > 0 ? Mathf.Clamp((int)((1 - doorT) * 14), 0, 13) : 0;
            return Art.Img("props/mini/lift-door").Sub(k * 32, 5, 32, 27); // bỏ mép đỉnh tường trắng của cửa
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            Tick(dt);
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.Outline);
            float sf = Shown;
            var strip = Art.Img("props/mini/lift-floor");
            int midY = VY + (SH - VY - 30) / 2 - FH / 2;
            float cam = Mathf.Max(sf, 1.77f); // tầng 1 nằm sát đáy, không chừa khoảng trống bên dưới
            for (int f = Mathf.Max(1, Mathf.FloorToInt(cam) - 2); f <= Mathf.Min(FLOORS, Mathf.CeilToInt(cam) + 2); f++)
            {
                int y = Mathf.RoundToInt(midY + (cam - f) * FH);
                if (y > SH || y + FH < VY) continue;
                TopView.Blit(c, strip, VX + strip.w * S / 2, y + FH, S);
                TopView.Blit(c, DoorFrame(f), VX + 40 * S, y + 32 * S, S);
                c.TextOutlined(u.F12, Lang.T("Tầng ") + f, VX + 104 * S, y + 14, Pal.White, 0);
                if (f == floor && moveT <= 0 && doorT > .2f && doorT < .8f) TopView.Person(c, "shipper", TopView.DOWN, 1, VX + 40 * S, y + 46 * S);
                // người chờ cơm đứng trước cửa thang
                for (int k = 0; k < want[f]; k++)
                {
                    int px = VX + (72 + k * 18) * S, py = y + (48 + (k % 2) * 4) * S;
                    TopView.Person(c, Peds[(f * 3 + k) % Peds.Length], TopView.DOWN, 1, px, py);
                    if (k == 0 && wait[f] > 25 && (frames / 10) % 2 == 0) c.TextOutlined(u.F12, "!", px, py - 60, Pal.RedLight);
                }
            }
            c.Fill(0, VY - 2, SW, 2, Pal.Outline);
            // bảng gỗ: tiêu đề + giờ + tầng còn đơn
            GridShop.Wood(c, 8, 4, SW - 16, 40);
            c.TextOutlined(u.F12, Lang.T("Thang máy giờ trưa"), 20, 8, Pal.White, 0);
            c.TextOutlined(u.F12, Mathf.Max(0, Mathf.CeilToInt(LIMIT - t)) + "s", SW - 20, 8, t > LIMIT - 10 ? Pal.RedLight : Pal.White, 2);
            var sb = new System.Text.StringBuilder();
            for (int f = FLOORS; f >= 1; f--) if (want[f] > 0) sb.Append(Lang.T("T.")).Append(f).Append(" x").Append(want[f]).Append("   ");
            c.TextOutlined(u.F10, Lang.T("Còn ") + left + "/" + BAGS + Lang.T(" phần: ") + sb, 20, 26, Pal.WallYLight, 0);
            c.TextOutlined(u.F12, Lang.T("Thang ở tầng ") + Mathf.RoundToInt(sf), SW - 20, 26, Pal.White, 2);
            u.HintBar(msg, SH - 28);
            if (finished)
            {
                GridShop.Wood(c, SW / 2 - 120, 130, 240, 84);
                c.TextOutlined(u.F12, won ? Lang.T("Giao đủ cả tòa!") : Lang.T("Hết giờ cơm trưa"), SW / 2, 142, Pal.White);
                c.TextOutlined(u.F10, (BAGS - left) + "/" + BAGS + Lang.T(" phần cơm tới tay"), SW / 2, 162, Pal.WallYLight);
                var r = new RectInt(SW / 2 - 70, 184, 140, 22);
                GridShop.WoodBtn(c, r, Inp.Over(r));
                c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), SW / 2, 188, Pal.White);
                if (frames > 1 && Inp.ClickIn(r)) onEnd(won);
            }
        }
    }

    // ---------- Minigame: ném rổ ----------
    // Sân bóng rổ trường học LimeZu nhìn từ trên xuống, shipper đứng ở vạch ném phạt quay lưng về màn hình, tụi nhỏ đứng hai bên.
    // Thanh lực chạy qua lại; SPACE dừng đúng vùng xanh là vô rổ. Mỗi trái vùng xanh hẹp lại và thanh chạy nhanh hơn.
    public class HoopShot : IMinigame, IPadDone
    {
        public bool PadDone => finished;
        const int SHOTS = 5, S = 2, CX = 112, CY = 50;     // sân phóng 2 lần, góc trên trái
        const int RIMX = 96, RIMY = 34, FEETY = 128;        // vành rổ và chỗ đứng ném, toạ độ trên ảnh sân
        static readonly string[] Kids = { "ped-girl", "ped-bena", "ped-chimai", "ped-batu" };
        readonly Action<int> onEnd;
        int shot, made, frames;
        float bar, dir = 1, fly = -1; // fly: bóng đang bay 0..1
        bool hit, finished;
        string msg = Lang.T("SPACE: ném khi kim nằm trong vùng xanh");

        public HoopShot(Action<int> onEnd) { this.onEnd = onEnd; }

        float Speed => 1.1f + shot * .3f;
        float Half => .14f - shot * .018f;
        float Center => .62f;

        public void Key(int n)
        {
            if (finished) { if (n == -1 || n == 0) onEnd(made); return; }
            if (n == -2 && fly < 0)
            {
                hit = Mathf.Abs(bar - Center) <= Half;
                fly = 0; Sfx.Play("click");
            }
        }

        void Tick(float dt)
        {
            if (finished) return;
            if (fly >= 0)
            {
                fly += dt * 1.2f;
                if (fly >= 1)
                {
                    fly = -1; shot++;
                    if (hit) { made++; Sfx.Play("coin"); msg = Lang.T("Vô! Tụi nhỏ la ầm lên."); }
                    else { Sfx.Play("lose", .5f); msg = bar < Center ? Lang.T("Ngắn quá, trái banh chạm vành rớt ra.") : Lang.T("Mạnh quá, bóng bay qua luôn bảng rổ."); }
                    if (shot >= SHOTS) { finished = true; msg = Lang.T("Xong 5 trái: vô ") + made + Lang.T(" trái."); if (made >= 3) Sfx.Play("win"); }
                }
                return;
            }
            bar += dir * Speed * dt;
            if (bar > 1) { bar = 1; dir = -1; } else if (bar < 0) { bar = 0; dir = 1; }
        }

        static int X(float x) => CX + Mathf.RoundToInt(x * S);
        static int Y(float y) => CY + Mathf.RoundToInt(y * S);

        public void Draw(Ui u, float dt)
        {
            frames++;
            Tick(dt);
            var c = u.c;
            int SW = Ui.SW, SH = Ui.SH;
            c.Fill(0, 0, SW, SH, Pal.LeafDark);
            for (int i = 0; i < 160; i++) { int gx = (i * 137) % SW, gy = (i * 89) % SH; c.Fill(gx, gy, 2, 1, Pal.Leaf); c.Fill(gx + 1, gy - 1, 1, 1, Pal.LeafLight); } // cỏ lấm tấm
            // hàng cây hai bên sân (LimeZu, phóng x2)
            foreach (var (tn, tx, ty) in new[] { ("m5-tree-2", 46, 150), ("m5-tree-9", 590, 140), ("m5-tree-4", 60, 352), ("m2-tree-3", 586, 356) })
                if (Art.Has("props/" + tn)) TopView.Blit(c, Art.Img("props/" + tn), tx, ty, 2);
            var court = Art.Img("props/mini/hoop-court");
            TopView.Blit(c, court, X(court.w / 2f), Y(court.h), S);
            // tụi nhỏ đứng coi hai bên sân, ném vô thì nhảy lên
            for (int k = 0; k < Kids.Length; k++)
            {
                bool left = k < 2, cheer = fly < 0 && shot > 0 && hit && ((frames / 8) + k) % 2 == 0;
                int kx = left ? CX - 40 - k * 34 : CX + court.w * S + 40 + (k - 2) * 34, ky = 200 + (k % 2) * 40;
                TopView.Person(c, Kids[k], left ? TopView.RIGHT : TopView.LEFT, 1, kx, ky - (cheer ? 6 : 0));
            }
            // shipper ở vạch ném, quay lưng
            TopView.Person(c, "shipper", TopView.UP, 1, X(RIMX), Y(FEETY));
            // trái bóng: bay theo đường thẳng trên sân, nảy lên theo vòng cung (bóng phồng to khi lên cao)
            var ball = Art.Img("props/mini/hoop-ball");
            float bx = RIMX, by = FEETY - 20, h = 0;
            if (fly >= 0)
            {
                float ey = hit ? RIMY : bar < Center ? RIMY + 16 : RIMY - 22, ex = hit ? RIMX : RIMX + (bar < Center ? -8 : 10);
                bx = Mathf.Lerp(RIMX, ex, fly); by = Mathf.Lerp(FEETY - 20, ey, fly); h = Mathf.Sin(fly * Mathf.PI) * 40;
                TopView.Shadow(c, X(bx), Y(by + 4), 6);
            }
            if (fly >= 0 || !finished) TopView.Blit(c, ball, X(bx), Y(by - h), h > 20 ? 3 : S);

            GridShop.Wood(c, 140, 4, 360, 38);
            c.TextOutlined(u.F12, Lang.T("Ném rổ với tụi nhỏ"), 320, 7, Pal.White);
            c.TextOutlined(u.F10, u.Fit(u.F10, msg, 346), 320, 24, Pal.WallYLight);
            int bx0 = 170, bw = 300, byy = SH - 22;
            GridShop.Wood(c, bx0 - 50, byy - 10, bw + 100, 28);
            c.Fill(bx0 - 2, byy - 2, bw + 4, 14, Pal.Outline);
            c.Fill(bx0, byy, bw, 10, new Color32(0x4a, 0x1c, 0x24, 255));
            c.Fill(bx0 + Mathf.RoundToInt((Center - Half) * bw), byy, Mathf.RoundToInt(Half * 2 * bw), 10, Pal.LeafLight);
            c.Fill(bx0 + Mathf.RoundToInt(bar * bw) - 2, byy - 4, 4, 18, Pal.White);
            c.TextOutlined(u.F10, Lang.T("Lực"), bx0 - 10, byy - 2, Pal.White, 2);
            c.TextOutlined(u.F12, made + "/" + SHOTS, bx0 + bw + 40, byy - 4, Pal.White, 2);
            for (int i = 0; i < SHOTS - shot - 1; i++) TopView.Blit(c, ball, 20 + i * 20, SH - 6, 1); // trái còn lại, không tính trái đang cầm
            if (finished)
            {
                GridShop.Wood(c, 200, 130, 240, 92);
                c.TextOutlined(u.F12, made >= 5 ? Lang.T("Năm trên năm!") : made >= 3 ? Lang.T("Ném hay quá anh ơi!") : Lang.T("Thôi lần sau gỡ!"), 320, 140, Pal.White);
                c.TextOutlined(u.F10, Lang.T("Vô ") + made + "/" + SHOTS + Lang.T(" trái"), 320, 162, Pal.WallYLight);
                var r = new RectInt(250, 188, 140, 22);
                GridShop.WoodBtn(c, r, Inp.Over(r));
                c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), 320, 192, Pal.White);
                if (frames > 1 && Inp.ClickIn(r)) onEnd(made);
            }
        }
    }
}
