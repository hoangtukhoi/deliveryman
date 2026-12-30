// Chức năng của các tòa nhà có tên trên bản đồ (PLAN_1.2 phần D). Food.cs đặt điểm ghé kind "spot", bấm vào thì gọi Spots.Enter.
// Việc có tiền làm mỗi ngày một lần (Life.Today / Life.Mark). Số đếm lưu qua Life nên không phải đổi cấu trúc bản lưu.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Spots
    {
        public static readonly string[] Ids =
        {
            "thap_dong_ho", "nha_tho_nho", "chung_cu_cao_tang", "chung_cu_cu", "buu_dien_hem_roi", "cong_an_phuong", "tram_cuu_hoa", "tiem_kim_khi",
            "cong_trinh", "tram_bien_ap", "nha_kho_ven_song", "hai_dang", "biet_thu_bien", "nha_tren_cay", "san_khau_bien",
            "cao_oc_sao_mai", "khach_san_hoang_hon", "truong_sao_mai", "ga_sao_mai", // map 5 (M5.cs)
            "biet_thu_ma", "nha_nguyen_doi", "tiem_bi_ngo", // map 6 (M6.cs)
            "trai_truong", "sap_den_troi", // map 7 (M7.cs)
            "nha_tho_noel", "cacao_nong", "tiem_goi_qua", // map 8 (M8.cs)
        };

        public static string Verb(string id) => Array.IndexOf(DoiMa.Ids, id) >= 0 ? DoiMa.SpotVerb(id) : Array.IndexOf(HoTrang.Ids, id) >= 0 ? HoTrang.SpotVerb(id) : Array.IndexOf(PhoNoel.Ids, id) >= 0 ? PhoNoel.SpotVerb(id) : Array.IndexOf(SaoMai.Ids, id) >= 0 ? SaoMai.Verb(id) : id == "tiem_kim_khi" || id == "chung_cu_cu" || id == "nha_kho_ven_song" ? Lang.T("Vào xem đồ")
            : id == "buu_dien_hem_roi" || id == "cong_trinh" || id == "chung_cu_cao_tang" || id == "tram_cuu_hoa" ? Lang.T("Vào làm việc") : Lang.T("Ghé vào");

        static (string, string) N(string s) => ("", s);
        static (string label, Action act) Bye => (Lang.T("Chào rồi đi"), null);

        // việc tốn thời gian: không nhận khi còn chở đơn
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

        public static void Enter(Game g, string id)
        {
            Sfx.Play("select");
            switch (id)
            {
                case "thap_dong_ho": Clock(g); break;
                case "nha_tho_nho": Chapel(g); break;
                case "chung_cu_cao_tang": Water(g); break;
                case "chung_cu_cu": FleaMarket(g); break;
                case "buu_dien_hem_roi": Post(g); break;
                case "cong_an_phuong": Police(g); break;
                case "tram_cuu_hoa": Fire(g); break;
                case "tiem_kim_khi": Hardware(g); break;
                case "cong_trinh": Site(g); break;
                case "tram_bien_ap": Power(g); break;
                case "nha_kho_ven_song": Blind(g); break;
                case "hai_dang": Lighthouse(g); break;
                case "biet_thu_bien": Villa(g); break;
                case "nha_tren_cay": TreeHouse(g); break;
                case "san_khau_bien": Stage(g); break;
                default: if (Array.IndexOf(DoiMa.Ids, id) >= 0) DoiMa.Enter(g, id); else if (Array.IndexOf(HoTrang.Ids, id) >= 0) HoTrang.Enter(g, id); else if (Array.IndexOf(PhoNoel.Ids, id) >= 0) PhoNoel.Enter(g, id); else SaoMai.Enter(g, id); break;
            }
        }

        // ---------- Tháp đồng hồ ----------
        static void Clock(Game g)
        {
            Life.Ask(g, Lang.T("Tháp đồng hồ"), "ong-cu", new[] { (Lang.T("Ông giữ tháp"), Lang.T("Đồng hồ này chạy nhanh bốn phút, mà cả thị trấn quen rồi nên thành ra đúng. Ngồi nghỉ chân không con?")) },
                (Lang.T("Ngồi nghỉ một tiếng (+6 sức khỏe)"), () =>
                {
                    if (!Free(g)) return;
                    g.Skip(60); Needs.Heal(6); Needs.Buff("tinh");
                    Life.Say(g, Lang.T("Tháp đồng hồ"), "shipper", "", Lang.T("Dựa lưng vô chân tháp, nghe tích tắc một hồi. Chuông đổ, mở mắt ra thấy người nhẹ hẳn."));
                }),
                (Lang.T("Đọc bảng tin"), () => Board(g)), Bye);
        }

        static void Board(Game g)
        {
            int known = 0, hearts = 0;
            foreach (var f in Friends.All) if (f.Known) { known++; hearts += f.Hearts; }
            var m = new Modal { title = Lang.T("Bảng tin thị trấn"), escClose = true };
            m.table.Add((Lang.T("Trời hôm nay"), g.weather.Forecast()));
            m.table.Add((Lang.T("Tiền trọ"), Rent.Status(g)));
            m.table.Add((Lang.T("Đơn đã giao từ trước tới nay"), Life.N("del").ToString()));
            m.table.Add((Lang.T("Khách quen"), known + "/5 · " + hearts + Lang.T(" tim")));
            m.table.Add((Lang.T("Túi mù"), ToyCount + "/8"));
            m.table.Add((Lang.T("Cấp shipper"), Level.lv + " · " + (Level.lv >= Level.MAX ? Lang.T("Lão làng") : Level.xp + "/" + Level.Need + " XP")));
            m.table.Add((Lang.T("Lời nhắn dán trên bảng"), Notes[g.day % Notes.Length]));
            m.buttons.Add(Lang.T("Đóng"));
            g.ui.Open(m);
        }
        static string[] Notes => _Notes.V;
        static readonly Tr<string[]> _Notes = new Tr<string[]>(() => new[]
        {
            Lang.T("Tìm dép, chiếc bên trái"), Lang.T("Dạy hát, hát được mới lấy tiền"), Lang.T("Nhà có gà, đừng chạy ẩu"), Lang.T("Cho thuê chỗ ngồi hóng gió"),
            Lang.T("Ai lấy cái ghế trả lại giùm"), Lang.T("Không ai hỏi nhưng tôi vẫn khỏe"), Lang.T("Hồi chiều trời mưa, ướt hết bánh tráng"),
        });

        // ---------- Nhà thờ nhỏ ----------
        static void Chapel(Game g)
        {
            Life.Ask(g, Lang.T("Nhà thờ nhỏ"), "ong-cu", new[] { (Lang.T("Ông Tám"), Lang.T("Vô ngồi chơi con. Ở đây có thùng quyên góp, có tủ cơm cho người lỡ đường, ai có gì để nấy.")) },
                (Lang.T("Bỏ thùng quyên góp 50k"), () =>
                {
                    if (!Once(g, "chapel") || !Life.Spend(g, 50000)) return;
                    Life.Mark("chapel"); Life.Soul(g, 4);
                    Life.Say(g, Lang.T("Nhà thờ nhỏ"), "ong-cu", Lang.T("Ông Tám"), Lang.T("Cảm ơn con. Mấy đứa nhỏ xóm dưới có thêm mớ tập vở rồi đó. (Lương tâm +4)"));
                }),
                (Lang.T("Để một món nhà nấu vô tủ cơm"), () =>
                {
                    if (!Once(g, "chapel_food")) return;
                    var d = Kitchen.dishes.Find(x => x.q > 0 && x.rid != "fail");
                    if (d == null) { g.ui.Toast(Lang.T("Trong túi chưa có món nấu nào ăn được")); return; }
                    string nm = Kitchen.DishName(d);
                    if (--d.n <= 0) Kitchen.dishes.Remove(d);
                    Life.Mark("chapel_food"); Life.Soul(g, 5); Life.Rep(g, 2);
                    Life.Say(g, Lang.T("Nhà thờ nhỏ"), "ong-cu", Lang.T("Ông Tám"), nm + Lang.T(" hả? Chút nữa có người ghé ăn liền. Con tốt bụng ghê. (Lương tâm +5, danh tiếng +2)"));
                }),
                (Lang.T("Ngồi yên một lát"), () =>
                {
                    if (!Free(g)) return;
                    g.Skip(30); Needs.Buff("vui"); Needs.Heal(2);
                    Life.Say(g, Lang.T("Nhà thờ nhỏ"), "shipper", "", Lang.T("Không chuông app, không còi xe. Nửa tiếng trôi qua, tự nhiên thấy vui."));
                }),
                (Lang.T("Thử kết ấn cầu tài học trên mạng"), () =>
                {
                    if (!Once(g, "seal")) return;
                    Life.Mark("seal");
                    bool hit = UnityEngine.Random.value < .4f;
                    if (hit) Life.Pay(g, 2000);
                    Life.Say(g, Lang.T("Kết ấn"), "ong-cu", Lang.T("Ông Tám"), hit ? Lang.T("Múa tay đẹp đó con. Mà con làm rớt hai ngàn kìa, lượm lên đi. Linh thiệt ha!") : Lang.T("Con bị chuột rút hả? Ông đi lấy dầu nghen."));
                }), Bye);
        }

        // ---------- Chung cư Cao Tầng: vác nước lên lầu 25 ----------
        static void Water(Game g)
        {
            Life.Ask(g, Lang.T("Chung cư Cao Tầng"), "khach-nam", new[] { (Lang.T("Anh bảo vệ"), Lang.T("Thang máy lại nằm im nữa rồi em, nghe nói sắp sửa từ năm ngoái. Trên lầu 25 có nhà đặt bình nước, em vác nổi không? Trả trăm hai.")) },
                (Lang.T("Vác luôn! (được trả 120k)"), () =>
                {
                    if (!Once(g, "water") || !Free(g)) return;
                    Life.Mark("water");
                    g.ui.minigame = new StairClimb(w =>
                    {
                        g.ui.minigame = null; g.Skip(40);
                        Life.Pay(g, w ? 120000 : 40000);
                        Life.Say(g, Lang.T("Chung cư Cao Tầng"), "khach-nam", Lang.T("Anh bảo vệ"), w ? Lang.T("Lên tới nơi còn thở là giỏi rồi! Nè, trăm hai.") : Lang.T("Thôi để thang dây kéo tiếp. Công em vác nửa đường, cầm bốn chục uống nước."));
                    });
                }), Bye);
        }

        // ---------- Chung cư Cũ: chợ đồ cũ hành lang ----------
        static void FleaMarket(Game g)
        {
            if (g.Hour < 8 || g.Hour >= 21) { g.ui.Toast(Lang.T("Chợ đồ cũ mở 8h–21h")); return; }
            g.ui.minigame = new GridShop(g, Lang.T("Chợ đồ cũ Chung cư Cũ"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                var r = new System.Random(g.day * 37 + 5);
                var pool = new List<FurnDef>();
                foreach (var f in Town.Furn) if (!f.gift && !Town.Owned(f)) pool.Add(f);
                while (pool.Count > 5) pool.RemoveAt(r.Next(pool.Count));
                foreach (var f in pool)
                {
                    var ff = f;
                    int p = Mathf.RoundToInt(f.price * .6f / 1000f) * 1000;
                    l.Add(new GridItem { icon = f.id, name = f.name + Lang.T(" (đồ cũ)"), price = p, desc = f.desc + Lang.T(" · rẻ hơn tiệm 40%, mỗi ngày bày món khác"), act = () =>
                    {
                        if (g.money < p) return Lang.T("Không đủ tiền");
                        g.money -= p;
                        if (ff.box > 0) Kitchen.boxLv = ff.box; else Town.furn.Add(ff.id);
                        Sfx.Play("cash");
                        g.ui.Toast(Lang.T("Đã chở ") + ff.name + Lang.T(" về phòng trọ"));
                        return null;
                    } });
                }
                if (l.Count == 0) l.Add(new GridItem { icon = "sach", name = Lang.T("Hết đồ hợp"), desc = Lang.T("Bạn mua sạch chợ rồi. Cô bán hàng nhìn bạn trân trân."), off = true });
                return l;
            });
        }

        // ---------- Bưu điện ----------
        static void Post(Game g)
        {
            Life.Ask(g, Lang.T("Bưu điện Hẻm Rối"), "khach-nu", new[] { (Lang.T("Cô bưu tá"), Lang.T("Xóm này có người còn viết thư tay đó em. Năm lá, năm nhà, mỗi nhà có giờ. Xong hết đúng giờ cô thưởng thêm.")) },
                (Lang.T("Nhận túi thư (mỗi lá 18k, đủ 5 thưởng 50k)"), () =>
                {
                    if (!Once(g, "mail") || !Free(g)) return;
                    if (g.Hour >= 19) { g.ui.Toast(Lang.T("Trễ rồi, bưu điện phát thư trước 19h")); return; }
                    Life.Mark("mail");
                    MailRun.Begin(g);
                }),
                (Lang.T("Gửi 100k về cho má"), () =>
                {
                    if (!Once(g, "mama") || !Life.Spend(g, 100000)) return;
                    Life.Mark("mama"); Life.Soul(g, 5); int n = Life.Add("mama");
                    Life.Say(g, Lang.T("Gửi tiền về quê"), "shipper", "", n % 3 == 0
                        ? Lang.T("Má gọi lại: \"Gửi hoài vậy con có ăn uống gì không? Má để dành đó, về cưới vợ.\" Bạn dạ một tiếng, cúp máy rồi ngồi cười một mình. (Lương tâm +5)")
                        : Lang.T("Má nhắn: \"má nhan dc roi con, giu suc khoe\". Không dấu, mà đọc rõ từng chữ. (Lương tâm +5)"));
                }), Bye);
        }

        // ---------- Công an phường: thi luật giao thông ----------
        static void Police(Game g)
        {
            Life.Ask(g, Lang.T("Công an phường"), "cong-an", new[] { (Lang.T("Anh công an"), Lang.T("Phường đang mở thi luật giao thông cho anh em shipper. Đúng cả ba câu thì lần phạt tới được giảm nửa. Cứ bình tĩnh, có phải hỏi cung đâu.")) },
                (Lang.T("Thi luôn (3 câu)"), () =>
                {
                    if (!Once(g, "quiz")) return;
                    if (Life.N("half_fine") > 0) { g.ui.Toast(Lang.T("Đang có sẵn phiếu giảm phạt, xài xong rồi thi tiếp")); return; }
                    Life.Mark("quiz");
                    Quiz(g, Lang.T("Thi luật giao thông"), "cong-an", Lang.T("Anh công an"), Laws, 3, ok =>
                    {
                        if (ok == 3) { Life.Set("half_fine", 1); Life.Rep(g, 2); Sfx.Play("win"); }
                        Life.Say(g, Lang.T("Thi luật giao thông"), "cong-an", Lang.T("Anh công an"), ok == 3 ? Lang.T("Ba trên ba! Phiếu giảm phạt đây, mà tốt nhất là đừng có dịp xài. (Danh tiếng +2)")
                            : ok + Lang.T(" trên 3. Về đọc thêm nha, mai thi lại. Không ai phạt em vì thi rớt đâu."));
                    });
                }), Bye);
        }

        // phiếu giảm nửa tiền phạt (dùng một lần): gọi ở chỗ CSGT phạt
        public static void LawQuiz(Game g, string title, string face, string who, int count, Action<int> done) => Quiz(g, title, face, who, Laws, count, done);

        public static int Fine(int amount)
        {
            amount = SaoMai.Fine(amount);
            if (Life.N("half_fine") <= 0) return amount;
            Life.Set("half_fine", 0);
            Game.I.ui.Toast(Lang.T("Dùng phiếu giảm phạt của phường: giảm nửa tiền phạt"));
            return amount / 2;
        }

        // ---------- Trạm cứu hỏa ----------
        static void Fire(Game g)
        {
            Life.Ask(g, Lang.T("Trạm cứu hỏa"), "khach-nam", new[] { (Lang.T("Đội trưởng"), Lang.T("Hôm nay diễn tập ở dãy nhà mẫu, đội thiếu người cầm vòi. Lửa thiệt, nhà giả, có đồ bảo hộ đàng hoàng. Phụ anh một tay?")) },
                (Lang.T("Cầm vòi liền! (được trả 100k)"), () =>
                {
                    if (!Once(g, "fire") || !Free(g)) return;
                    Life.Mark("fire");
                    g.ui.minigame = new FireHose(w =>
                    {
                        g.ui.minigame = null; g.Skip(40);
                        Life.Pay(g, w ? 100000 : 30000); if (w) Life.Rep(g, 3);
                        Life.Say(g, Lang.T("Trạm cứu hỏa"), "khach-nam", Lang.T("Đội trưởng"), w ? Lang.T("Dập gọn! Khéo tay ghê. Bồi dưỡng trăm ngàn, cảm ơn em. (Danh tiếng +3)") : Lang.T("May là nhà giả. Không sao, tập vài bữa là quen. Cầm ba chục."));
                    });
                }), Bye);
        }

        // ---------- Tiệm kim khí ----------
        static void Hardware(Game g)
        {
            if (g.Hour < 7 || g.Hour >= 20) { g.ui.Toast(Lang.T("Tiệm kim khí mở 7h–20h")); return; }
            g.ui.minigame = new GridShop(g, Lang.T("Tiệm kim khí"), Lang.T("Mua"), () =>
            {
                var l = new List<GridItem>();
                int lk = Bag.Find("linh-kien"), tune = Life.N("tune");
                bool on = tune > 0 && tune >= g.day;
                l.Add(new GridItem { icon = "do-nghe", name = Lang.T("Độ xe bằng linh kiện cũ"), price = 20000, off = Bag.n[lk] < 2,
                    desc = Lang.T("Cần 2 linh kiện cũ (lượm ở bãi phế liệu Bãi Sông Lau), đang có ") + Bag.n[lk] + Lang.T(". Xe nhanh thêm 6% trong 4 ngày.") + (on ? Lang.T(" Đang dùng tới hết ngày ") + tune + "." : ""),
                    act = () =>
                    {
                        if (Bag.n[lk] < 2) return Lang.T("Chưa đủ 2 linh kiện cũ");
                        if (g.money < 20000) return Lang.T("Không đủ tiền");
                        g.money -= 20000; Bag.n[lk] -= 2; Life.Set("tune", Mathf.Max(g.day - 1, tune) + 4);
                        Sfx.Play("rev"); g.ui.Toast(Lang.T("Nổ máy nghe khác liền! Nhanh thêm 6%"));
                        return null;
                    } });
                foreach (var id in new[] { "kit", "can" })
                {
                    int i = Bag.Find(id);
                    var d = Bag.Defs[i];
                    int p = Mathf.RoundToInt(d.price * .8f / 1000f) * 1000;
                    l.Add(new GridItem { icon = Icons.OfBag(id), name = d.name, price = p, count = Bag.n[i] > 0 ? Bag.n[i] : -1, desc = d.desc + Lang.T(" · rẻ hơn gara 20%"), off = Bag.RoomFor(i) < 1, many = q => Bag.BuyAt(g, i, p, q), most = () => Bag.MaxBuy(g, i, p) });
                }
                return l;
            });
        }

        // ---------- Công trình ----------
        static void Site(Game g)
        {
            if (g.Hour < 6 || g.Hour >= 18) { g.ui.Toast(Lang.T("Công trình làm từ 6h tới 18h")); return; }
            Life.Ask(g, Lang.T("Công trình đang xây"), "chu-bay", new[] { (Lang.T("Bác cai thầu"), Lang.T("Thiếu thợ xếp gạch đây! Mười ngàn một lớp, xếp tới đâu trả tới đó. Người chịu khó như con là hợp nghề này.")) },
                (Lang.T("Xếp gạch (mỗi lớp được 10k)"), () =>
                {
                    if (!Once(g, "brick") || !Free(g)) return;
                    Life.Mark("brick");
                    g.ui.minigame = new BrickStack((w, n) =>
                    {
                        g.ui.minigame = null; g.Skip(60);
                        if (n > 0) Life.Pay(g, n * 10000);
                        if (n > Life.N("brick_best")) Life.Set("brick_best", n);
                        Life.Say(g, Lang.T("Công trình đang xây"), "chu-bay", Lang.T("Bác cai thầu"), n + Lang.T(" lớp, ") + Data.K(n * 10000) + ". " + (w ? Lang.T("Thẳng thớm vậy là có tương lai đó con!") : n >= 5 ? Lang.T("Cũng được, mà hơi nghiêng rồi đó.") : Lang.T("Có làm thì mới có ăn, mà làm vậy thì ăn ít thôi con.")));
                    });
                }), Bye);
        }

        // ---------- Trạm biến áp ----------
        static void Power(Game g)
        {
            var l = new List<(string, Action)>();
            if (Rent.Cut) l.Add((Lang.T("Nối điện tạm 3 ngày (100k)"), () =>
            {
                if (!Life.Spend(g, 100000)) return;
                Life.Set("rent_tmp", g.day + 2);
                Life.Say(g, Lang.T("Trạm biến áp"), "khach-nam", Lang.T("Anh thợ điện"), Lang.T("Có điện lại rồi đó, tới hết ngày ") + (g.day + 2) + Lang.T(". Mà lo đóng trọ đi, dì Nga nhắc tên em hoài."));
            }));
            if (Upgrades.Bike >= 3) l.Add((Lang.T("Sạc đầy xe điện (10k)"), () =>
            {
                if (g.P.fuel > 95) { g.ui.Toast(Lang.T("Bình còn gần đầy")); return; }
                if (!Free(g) || !Life.Spend(g, 10000)) return;
                g.P.fuel = 100; g.dayS.fuel += 10000; g.Skip(20);
                g.ui.Toast(Lang.T("Sạc nhanh 20 phút, đầy bình"));
            }));
            l.Add((Lang.T("Hỏi chuyện nghề"), () => Life.Say(g, Lang.T("Trạm biến áp"), "khach-nam", Lang.T("Anh thợ điện"), Trivia[UnityEngine.Random.Range(0, Trivia.Length)])));
            l.Add(Bye);
            Life.Ask(g, Lang.T("Trạm biến áp"), "khach-nam", new[] { (Lang.T("Anh thợ điện"), Rent.Cut ? Lang.T("Phòng em bị cúp điện hả? Anh nối tạm cho ba ngày, đừng la lớn.") : Lang.T("Đứng ngoài vạch vàng nha em. Xe điện thì sạc ở đây được, rẻ hơn đổ xăng nhiều.")) }, l.ToArray());
        }
        static string[] Trivia => _Trivia.V;
        static readonly Tr<string[]> _Trivia = new Tr<string[]>(() => new[]
        {
            Lang.T("Diều mắc dây điện thì đừng có leo lấy, gọi anh. Anh có nguyên bộ sưu tập diều ở trỏng."),
            Lang.T("Trời mưa ngập mà thấy dây điện rớt xuống nước thì quay đầu xe liền, đơn trễ cũng được."),
            Lang.T("Anh leo cột mười năm rồi. Trên cao ngó xuống, shipper tụi em chạy như kiến."),
        });

        // ---------- Nhà kho: túi mù ----------
        public static string[] ToyIds = { "tm-ech", "tm-truc", "tm-cam", "tm-heo", "tm-tuoc", "tm-map", "tm-robot", "tm-vang" };
        public static string[] ToyNames => _ToyNames.V;
        static readonly Tr<string[]> _ToyNames = new Tr<string[]>(() => new[] { Lang.T("Ếch Ngủ Gật"), Lang.T("Gấu Trúc Deadline"), Lang.T("Gấu Cam Hết Tiền"), Lang.T("Heo Đất Rỗng"), Lang.T("Tước Nốt Hôm Nay"), Lang.T("Cá Mập Hiền"), Lang.T("Robot Múa"), Lang.T("Shipper Vàng (bản ẩn)") });
        public static int ToyCount { get { int n = 0; foreach (var t in ToyIds) if (Life.N(t) > 0) n++; return n; } }
        public static bool ToySet { get { for (int i = 0; i < 7; i++) if (Life.N(ToyIds[i]) <= 0) return false; return true; } }

        static void Blind(Game g)
        {
            Life.Ask(g, Lang.T("Nhà kho bến cảng"), "tit", new[] { (Lang.T("Tít"), Lang.T("Túi mù nè anh! Ba mươi lăm ngàn một túi, bảy con thường, một con ẩn. Em xé ba trăm túi rồi mà toàn ếch. Anh mua thử đi.")) },
                (Lang.T("Xé túi mù"), () => g.ui.minigame = new BlindBox(g)), Bye);
        }

        // ---------- Hải đăng ----------
        static void Lighthouse(Game g)
        {
            Life.Ask(g, Lang.T("Hải đăng"), "ong-cu", new[] { (Lang.T("Ông gác đèn"), Lang.T("Từ trên này nhìn thấy hết: đường nào kẹt, mây nào mưa, đứa nào vượt đèn đỏ. Muốn lên không?")) },
                (Lang.T("Ngắm hoàng hôn (17h–19h)"), () =>
                {
                    if (g.Hour < 17 || g.Hour >= 19) { g.ui.Toast(Lang.T("Giờ này chưa có hoàng hôn, 17h–19h ghé lại")); return; }
                    if (!Once(g, "sunset") || !Free(g)) return;
                    Life.Mark("sunset"); g.Skip(20); Needs.Buff("vui"); Needs.Heal(5); Life.Soul(g, 2);
                    Life.Say(g, Lang.T("Hải đăng"), "shipper", "", Lang.T("Mặt trời lặn xuống biển. Bạn tính chụp hình, rồi thôi, đứng coi cho hết. (Vui vẻ, +5 sức khỏe, lương tâm +2)"));
                }),
                (Lang.T("Mượn ống nhòm coi tình hình hôm nay"), () =>
                {
                    float h = g.inc.NextHour;
                    Life.Say(g, Lang.T("Hải đăng"), "ong-cu", Lang.T("Ông gác đèn"), Lang.T("Trời: ") + g.weather.Forecast() + ". " + (h < 0 ? Lang.T("Đường sá hôm nay yên, hết chuyện rồi.") : Lang.T("Đường sá thì ông thấy sắp có chuyện, tầm ") + Mathf.FloorToInt(h) + Lang.T("h. Chạy để ý nghe con.")));
                }), Bye);
        }

        // ---------- Biệt thự biển: Anh Hai Hoa Giấy ----------
        const int COURSE = 500000;
        static void Villa(Game g)
        {
            bool grad = Life.N("course") > 0;
            string who = Lang.T("Anh Hai Hoa Giấy");
            var l = new List<(string, Action)>();
            if (!grad) l.Add((Lang.T("Mua khóa học làm giàu (500k)"), () =>
            {
                if (!Life.Spend(g, COURSE)) return;
                Life.Set("course", 1);
                Life.Ask(g, Lang.T("Khóa học làm giàu"), "anh-hai", new[]
                {
                    (who, Lang.T("Bài một: có làm thì mới có ăn.")), (who, Lang.T("Bài hai: xem lại bài một.")),
                    (who, Lang.T("Bài ba: đừng bao giờ khinh thường một bông hoa giấy chưa nở. Hết khóa.")),
                    N(Lang.T("Bạn nhận tấm bằng in màu. Từ giờ nhiệm vụ hệ thống trả thêm 40k.")),
                }, (Lang.T("Tiếp tục"), null));
            }));
            if (!Life.Today("sys_done"))
            {
                bool on = Life.Today("sys");
                int left = 5 - Life.N("sys_n");
                l.Add((on ? Lang.T("Hỏi nhiệm vụ hệ thống (còn ") + left + Lang.T(" đơn)") : Lang.T("Nhận nhiệm vụ hệ thống hôm nay"), () =>
                {
                    if (!on) { Life.Mark("sys"); Life.Set("sys_n", 0); }
                    Life.Say(g, Lang.T("Nhiệm vụ hệ thống"), "anh-hai", who, on ? Lang.T("Hệ thống báo: ký chủ còn lười. Giao cho xong đi rồi tiền tự nổ.")
                        : Lang.T("Ting! Hệ thống kích hoạt: giao 5 đơn trong hôm nay, thưởng ") + Data.K(SysPay) + Lang.T(". Không làm cũng không sao, mà hệ thống buồn á."));
                }));
            }
            l.Add((Lang.T("Xin chụp hình với bộ ghế gỗ"), () =>
            {
                bool first = !Life.Today("chair"); Life.Mark("chair");
                if (first) Life.Rep(g, 1);
                Life.Say(g, Lang.T("Biệt thự biển"), "anh-hai", who, first ? Lang.T("Dạ gỗ xà cừ ạ. Ngồi nhẹ thôi em, cái này anh trả góp. (Danh tiếng +1)") : Lang.T("Chụp hoài vậy em? Ngồi nghỉ xíu đi."));
            }));
            l.Add(Bye);
            Life.Ask(g, Lang.T("Biệt thự biển"), "anh-hai", new[] { (who, grad ? Lang.T("Học trò cưng tới! Dạo này chạy xe lên tay rồi đó nha.") : Lang.T("Chào em, anh là Anh Hai Hoa Giấy, nhà này anh mướn theo giờ để quay clip. Em có muốn giàu không? Có thì chuyển khoản.")) }, l.ToArray());
        }
        static int SysPay => Life.N("course") > 0 ? 140000 : 100000;

        public static void OnDelivered(Game g)
        {
            if (!Life.Today("sys") || Life.Today("sys_done")) return;
            if (Life.Add("sys_n") < 5) return;
            Life.Mark("sys_done");
            g.money += SysPay; g.dayS.bonus += SysPay;
            g.ui.Toast(Lang.T("Ting! Nhiệm vụ hệ thống hoàn thành: +") + Data.K(SysPay));
            Sfx.Play("win");
        }

        // ---------- Nhà trên cây ----------
        static void TreeHouse(Game g)
        {
            Life.Ask(g, Lang.T("Nhà trên cây"), "tit", new[] { (Lang.T("Tít"), Lang.T("Dừng lại! Muốn qua đây phải trả lời ba câu đố. Trả lời đúng hết tụi em cho xoài, sai thì... cũng không sao, tụi em cũng hay sai.")) },
                (Lang.T("Chơi đố vui"), () =>
                {
                    if (!Once(g, "riddle")) return;
                    Life.Mark("riddle");
                    Quiz(g, Lang.T("Đố vui trên cây"), "tit", Lang.T("Tít"), Riddles, 3, ok =>
                    {
                        Life.Soul(g, ok);
                        int xo = Bag.Find("xoai");
                        bool got = ok == 3 && Bag.Put(g, xo, 3) == null;
                        if (ok == 3) Needs.Buff("vui");
                        Life.Say(g, Lang.T("Nhà trên cây"), ok == 3 ? "tit" : "tit-sad", Lang.T("Tít"), ok == 3 ? Lang.T("Đúng ba câu luôn! Anh học lớp mấy vậy? ") + (got ? Lang.T("Cho anh ba trái xoài nè!") : Lang.T("Túi anh đầy rồi, để tụi em ăn giùm xoài cho.")) : Lang.T("Đúng ") + ok + Lang.T("/3 câu. Anh trả lời trật lất rồi! Mai lên chơi nữa nha."));
                    });
                }), Bye);
        }

        // ---------- Sân khấu biển ----------
        static void Stage(Game g)
        {
            Life.Ask(g, Lang.T("Sân khấu biển"), "tram", new[] { (Lang.T("Trâm"), Lang.T("Tối nào tụi mình cũng mở nhạc nhảy theo trend, từ 16h tới 22h. Ai lên cũng có quà, nhảy dở thì khán giả càng vui.")) },
                (Lang.T("Lên sân khấu nhảy (được trả 80k)"), () =>
                {
                    if (g.Hour < 16 || g.Hour >= 22) { g.ui.Toast(Lang.T("Sân khấu sáng đèn 16h–22h")); return; }
                    if (!Once(g, "dance") || !Free(g)) return;
                    Life.Mark("dance");
                    g.ui.minigame = new DanceTrend(w =>
                    {
                        g.ui.minigame = null; g.Skip(30);
                        Life.Pay(g, w ? 80000 : 20000); Life.Rep(g, w ? 4 : 1); Needs.Buff("vui");
                        int n = w ? Life.Add("dance_win") : 0;
                        bool prize = n >= 3 && Town.furn.Add("loa-keo");
                        Life.Say(g, Lang.T("Sân khấu biển"), "tram", Lang.T("Trâm"), prize ? Lang.T("Ba lần làm nổ sân khấu rồi đó! Cái loa kéo này tặng bạn, mở nhỏ thôi không Dì Nga la.")
                            : w ? Lang.T("Nhảy vui quá trời! Ai cũng vỗ tay. (Danh tiếng +4)") : Lang.T("Nhảy lệch hết mà mặt tỉnh bơ, khán giả cười xỉu. (Danh tiếng +1)"));
                    });
                }), Bye);
        }

        // ---------- hỏi đáp trắc nghiệm: đáp án đầu tiên là đúng, lúc hiện thì xáo ----------
        static void Quiz(Game g, string title, string face, string who, (string q, string[] a)[] pool, int count, Action<int> done)
        {
            var ids = new List<int>();
            for (int i = 0; i < pool.Length; i++) ids.Add(i);
            int ok = 0, asked = 0;
            void Next()
            {
                if (asked == count) { done(ok); return; }
                int k = ids[UnityEngine.Random.Range(0, ids.Count)];
                ids.Remove(k); asked++;
                var (q, a) = pool[k];
                var order = new List<int>();
                for (int i = 0; i < a.Length; i++) order.Insert(UnityEngine.Random.Range(0, order.Count + 1), i);
                var ch = new (string, Action)[a.Length];
                for (int i = 0; i < a.Length; i++)
                {
                    int real = order[i];
                    ch[i] = (a[real], () =>
                    {
                        bool right = real == 0;
                        if (right) ok++;
                        Sfx.Play(right ? "coin" : "lose", .7f);
                        Life.Say(g, title + " " + asked + "/" + count, right || !Art.Has("people/portraits/portrait-" + face + "-sad") ? face : face + "-sad", who, right ? Lang.T("Đúng rồi!") : Lang.T("Sai mất rồi. Đáp án là: ") + a[0] + ".", Next);
                    });
                }
                Life.Ask(g, title + " " + asked + "/" + count, face, new[] { (who, q) }, ch);
            }
            Next();
        }

        static (string q, string[] a)[] Laws => _Laws.V;
        static readonly Tr<(string q, string[] a)[]> _Laws = new Tr<(string q, string[] a)[]>(() => new (string, string[])[]
        {
            (Lang.T("Đèn vàng vừa bật, xe em còn cách vạch dừng một đoạn. Em làm gì?"), new[] { Lang.T("Giảm tốc, dừng trước vạch"), Lang.T("Rồ ga cho kịp"), Lang.T("Bấm còi rồi đi tiếp") }),
            (Lang.T("Chở hàng cồng kềnh che mất tầm nhìn phía sau thì sao?"), new[] { Lang.T("Xếp lại cho gọn rồi mới chạy"), Lang.T("Chạy chậm là được"), Lang.T("Nhờ người ngồi sau nhìn giùm") }),
            (Lang.T("Uống một lon bia rồi chạy xe được không?"), new[] { Lang.T("Không, đã uống là không lái"), Lang.T("Được, có một lon mà"), Lang.T("Được, nếu chạy trong hẻm") }),
            (Lang.T("App báo đơn mới lúc đang chạy. Em làm gì?"), new[] { Lang.T("Tấp vô lề rồi mới coi"), Lang.T("Vừa chạy vừa coi cho lẹ"), Lang.T("Đưa điện thoại cho gió đọc") }),
            (Lang.T("Xe cứu thương hú còi phía sau, em làm gì?"), new[] { Lang.T("Giảm tốc, nép vô nhường đường"), Lang.T("Bám theo sau cho thoáng"), Lang.T("Chạy nhanh hơn nó") }),
            (Lang.T("Đội nón bảo hiểm sao cho đúng?"), new[] { Lang.T("Đội ngay ngắn, cài quai vừa khít"), Lang.T("Đội là được, khỏi cài quai"), Lang.T("Treo ở tay lái cho mát đầu") }),
            (Lang.T("Muốn quẹo trái ở ngã tư đông xe, việc đầu tiên là gì?"), new[] { Lang.T("Ngó kiếng, bật xi nhan sớm"), Lang.T("Quẹo rồi mới bật xi nhan"), Lang.T("Đưa chân ra hiệu") }),
            (Lang.T("Trời mưa to đường ngập, chạy sao cho an toàn?"), new[] { Lang.T("Chạy chậm, giữ khoảng cách xa hơn"), Lang.T("Chạy nhanh cho khỏi ướt"), Lang.T("Thắng gấp liên tục cho chắc") }),
        });

        static (string q, string[] a)[] Riddles => _Riddles.V;
        static readonly Tr<(string q, string[] a)[]> _Riddles = new Tr<(string q, string[] a)[]>(() => new (string, string[])[]
        {
            (Lang.T("Con gì sáng đi bốn chân, trưa đi hai chân, chiều đi ba chân?"), new[] { Lang.T("Con người"), Lang.T("Con gà của chú Năm"), Lang.T("Con robot hết pin") }),
            (Lang.T("Cái gì càng kéo càng ngắn?"), new[] { Lang.T("Điếu thuốc"), Lang.T("Dây thun"), Lang.T("Deadline") }),
            (Lang.T("Cái gì của mình mà người ta xài nhiều hơn mình?"), new[] { Lang.T("Cái tên"), Lang.T("Cái ví"), Lang.T("Cái bàn chải") }),
            (Lang.T("Bỏ ngoài nướng trong, ăn ngoài bỏ trong là trái gì?"), new[] { Lang.T("Trái bắp"), Lang.T("Trái xoài"), Lang.T("Trái đất") }),
            (Lang.T("Một ký bông với một ký sắt, cái nào nặng hơn?"), new[] { Lang.T("Bằng nhau"), Lang.T("Ký sắt"), Lang.T("Ký bông, tại nó bự") }),
            (Lang.T("Xe nào không bao giờ giảm đi?"), new[] { Lang.T("Xe tăng"), Lang.T("Xe ba gác"), Lang.T("Xe anh đang chạy") }),
            (Lang.T("Cái gì đen khi mua, đỏ khi xài, xám khi bỏ?"), new[] { Lang.T("Cục than"), Lang.T("Áo mưa"), Lang.T("Trái thanh long") }),
            (Lang.T("Anh shipper có năm đơn, giao ba đơn, hỏi còn mấy đơn?"), new[] { Lang.T("Hai đơn"), Lang.T("Năm đơn, tại bị boom"), Lang.T("Không biết, app sập rồi") }),
            (Lang.T("Lịch nào dài nhất?"), new[] { Lang.T("Lịch sử"), Lang.T("Lịch treo tường"), Lang.T("Lịch deadline") }),
        });
    }

    // Phát thư cho Bưu điện Hẻm Rối: 5 nhà, mỗi nhà có giờ; chạy ngoài đường thật. Lúc phát thư thì app không có đơn mới.
    public static class MailRun
    {
        const int STOPS = 5, PER = 18000, BONUS = 50000;
        static readonly List<Lot> lots = new List<Lot>();
        static int at, good;
        static float t, hold;
        public static bool On => lots.Count > 0;
        public static Vector2 Target => lots[at].door;
        public static string Addr => lots[at].addr;
        public static string Text => Lang.T("Phát thư ") + (at + 1) + "/" + STOPS + " · " + (t >= 0 ? Data.MMSS(t) : Lang.T("trễ"));

        public static void Stop() { lots.Clear(); at = good = 0; t = hold = 0; }

        static float Dist(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        public static void Begin(Game g)
        {
            Stop();
            var pos = new Vector2(g.P.x, g.P.y);
            var all = g.world.custLots;
            for (int i = 0; i < STOPS; i++)
            {
                Lot best = null;
                for (int k = 0; k < 80; k++)
                {
                    var l = all[UnityEngine.Random.Range(0, all.Count)];
                    float d = Dist(l.door, pos);
                    if (lots.Contains(l) || d < 260) continue;
                    if (best == null || Mathf.Abs(d - 620) < Mathf.Abs(Dist(best.door, pos) - 620)) best = l; // mỗi chặng vừa phải
                    if (d < 800) { best = l; break; }
                }
                if (best == null) best = all[UnityEngine.Random.Range(0, all.Count)];
                lots.Add(best); pos = best.door;
            }
            g.orders.offers.Clear();
            Clock(g);
            g.ui.Toast(Lang.T("Chạy theo mũi tên vàng, dừng trước cửa để bỏ thư. Nhà đầu tiên: ") + Addr);
        }

        static void Clock(Game g) { t = Dist(Target, new Vector2(g.P.x, g.P.y)) / 61f + 12; hold = 0; }

        public static void Update(Game g, float dt)
        {
            if (!On) return;
            t -= dt;
            if (Mathf.Abs(g.P.sp) > 22 || g.P.Crashing || Vector2.Distance(Target, new Vector2(g.P.x, g.P.y)) > 32) { hold = 0; return; }
            if ((hold += dt) < .5f) return;
            bool ok = t >= 0;
            if (ok) good++;
            Life.Pay(g, ok ? PER : PER / 2);
            Sfx.Play("pick");
            if (++at < STOPS)
            {
                if (!ok) g.ui.Toast(Lang.T("Trễ giờ, lá này trả nửa công"));
                Clock(g);
                return;
            }
            bool all = good == STOPS;
            int n = good;
            Stop();
            if (all) { g.money += BONUS; g.dayS.bonus += BONUS; Life.Rep(g, 2); }
            Sfx.Play("win");
            g.ui.Toast(all ? Lang.T("Đủ 5 lá đúng giờ! Thưởng thêm 50k, danh tiếng +2") : Lang.T("Phát xong thư, đúng giờ ") + n + "/5");
        }
    }

    // Xé túi mù: lắc túi, bung ra một con. Kệ dưới đáy màn cho thấy con nào đã có.
    public class BlindBox : IMinigame
    {
        const int PRICE = 35000, DUP = 15000;
        readonly Game g;
        int frames, got = -1;
        float anim = -1;  // đang xé: 0..1.4 giây
        bool dup;
        string msg = Lang.T("Space: xé một túi (35k)");
        static readonly Color32 Cream = new Color32(255, 238, 212, 255);
        public BlindBox(Game g) { this.g = g; }

        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2 || n == 0)) Open(); }

        void Open()
        {
            if (anim >= 0) return;
            if (!Life.Spend(g, PRICE)) return;
            int i = UnityEngine.Random.value < .06f ? 7 : UnityEngine.Random.Range(0, 7);
            // xé nhiều mà chưa đủ bộ thì nghiêng về con còn thiếu, để không ai phải xé ba trăm túi như Tít
            if (i < 7 && Life.N(Spots.ToyIds[i]) > 0 && UnityEngine.Random.value < .35f) { var miss = new List<int>(); for (int k = 0; k < 7; k++) if (Life.N(Spots.ToyIds[k]) == 0) miss.Add(k); if (miss.Count > 0) i = miss[UnityEngine.Random.Range(0, miss.Count)]; }
            got = i; anim = 0;
            msg = Lang.T("Lắc lắc...");
        }

        void Reveal()
        {
            string id = Spots.ToyIds[got];
            dup = Life.N(id) > 0;
            Life.Add(id);
            Sfx.Play(dup ? "coin" : "win");
            if (dup) { g.money += DUP; g.dayS.bonus += DUP; msg = Spots.ToyNames[got] + Lang.T(": có rồi. Tít đổi lại cho 15k."); }
            else msg = (got == 7 ? Lang.T("BẢN ẨN! ") : Lang.T("Con mới! ")) + Spots.ToyNames[got];
            if (!dup && Spots.ToySet && Town.furn.Add("ke-do-choi")) { Life.Pay(g, 100000); g.ui.Toast(Lang.T("Đủ bộ 7 con! Tít tặng cái kệ trưng bày, đã chở về phòng trọ, kèm 100k tiền thưởng")); }
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && anim < 0 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { g.ui.minigame = null; Sfx.Play("click"); return; }
            if (anim >= 0 && (anim += dt) > 1.4f) { anim = -1; Reveal(); }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 90, 14, 460, 330);
            c.TextOutlined(u.F12, Lang.T("Túi mù của Tít"), 106, 20, Pal.White, 0);
            c.TextOutlined(u.F10, Lang.T("Tiền: ") + Data.K(g.money), 534, 22, Pal.WallYLight, 2);
            GridShop.Slot(c, new RectInt(250, 48, 140, 120), false);
            int shake = anim >= 0 ? Mathf.RoundToInt(Mathf.Sin(anim * 46) * 5 * Mathf.Min(1, anim)) : 0;
            if (anim >= 0 || got < 0) Icons.DrawBig(u, "tui-mu", 272 + shake, 60, 3);
            else
            {
                if (!dup) for (int k = 0; k < 10; k++) { float a = k * .628f + Film.Now * .8f; c.Fill(320 + (int)(Mathf.Cos(a) * 62), 108 + (int)(Mathf.Sin(a) * 50), 3, 3, got == 7 ? Pal.WallYLight : Pal.White); }
                Icons.DrawBig(u, Spots.ToyIds[got], 272, 60, 3);
            }
            c.TextOutlined(u.F12, msg, 320, 176, got == 7 && anim < 0 ? Pal.WallYLight : Pal.White);
            for (int i = 0; i < 8; i++)
            {
                var r = new RectInt(104 + i * 54, 206, 50, 50);
                GridShop.Slot(c, r, i == got && anim < 0);
                int n = Life.N(Spots.ToyIds[i]);
                if (n > 0) Icons.DrawBig(u, Spots.ToyIds[i], r.x + 9, r.y + 8, 1);
                else c.TextOutlined(u.F12, "?", r.x + 25, r.y + 16, Pal.ConcreteLight);
                if (n > 1) c.TextOutlined(u.F10, "x" + n, r.x + 46, r.y + 34, Cream, 2);
            }
            c.TextOutlined(u.F10, Lang.T("Có ") + Spots.ToyCount + Lang.T("/8 con · đủ 7 con thường được tặng kệ trưng bày"), 320, 264, Cream);
            var b1 = new RectInt(180, 292, 150, 24); var b2 = new RectInt(344, 292, 116, 24);
            GridShop.WoodBtn(c, b1, Inp.Over(b1)); GridShop.WoodBtn(c, b2, Inp.Over(b2));
            c.TextOutlined(u.F10, Lang.T("Xé túi (Space) 35k"), b1.x + 75, b1.y + 4, anim >= 0 ? Pal.ConcreteLight : Pal.White);
            c.TextOutlined(u.F10, Lang.T("Đóng (Esc)"), b2.x + 58, b2.y + 4, Pal.White);
            if (frames > 1 && Inp.ClickIn(b1)) Open();
            else if (frames > 1 && anim < 0 && Inp.ClickIn(b2)) { g.ui.minigame = null; Sfx.Play("click"); }
        }
    }
}
