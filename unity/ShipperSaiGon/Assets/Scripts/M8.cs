// Bản 1.7c: map 8 Phố Noel. Khu phố trang trí Giáng Sinh, chỉ mở nửa đầu tháng Giáng Sinh (ngày 1–14 của tháng lễ thứ 3 trong năm 112 ngày,
// gồm cả 3 ngày mùa lễ). Tàu điện lên từ 16h. Không có đơn.
//   - Công viên là quảng trường cây thông: rừng thông nhỏ đầy đèn, lính kẹp hạt dẻ đứng hai bên lối đi, đống quà, tuần lộc.
//   - Ông Noel Bảy Râu ngồi ghế đỏ: chụp hình, gửi thư ước, nghe chuyện (ông già Noel của Sài Gòn, 32 độ vẫn mặc đồ nỉ).
//   - Săn quà: mỗi ngày 8 hộp quà giấu trước sân nhà khắp phố (không hiện trên bản đồ điện thoại), mở hết được thưởng.
//   - Nhà thờ Giáng Sinh (thắp nến, lễ đêm), Quán Cacao Nóng, Tiệm Gói Quà (gói quà cho Ma Mỡ, Dì Nga).
//   - Chuyện lạ riêng: mảng Noel trong Happenings.cs.
// Hình: art/src/make_lz_map8.py (bộ 15_Christmas của LimeZu Modern Interiors). Nhà, cây dùng lại bộ thị trấn LimeZu.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class PhoNoel
    {
        public const string MAP = "pho_noel";
        public static bool Here => Maps.Cur.noel;
        const int OPEN_DAYS = 14;

        static int DayInYear(int day) => (day - 1) % Season.YEAR;
        public static bool Open(Game g) => g != null && RealTime.On ? RealTime.NoelOpen(g.day) : g != null && DayInYear(g.day) / Season.MONTH == Season.XM && DayInYear(g.day) % Season.MONTH < OPEN_DAYS;
        public static bool Train(Game g) => Open(g) && g.Hour >= 16;
        // ngày mở cửa gần nhất (để báo ở ga)
        public static int FirstDay(Game g)
        {
            if (RealTime.On) return RealTime.NoelFirst(g.day);
            int y0 = (g.day - 1) / Season.YEAR * Season.YEAR, d = y0 + Season.XM * Season.MONTH + 1;
            return d + OPEN_DAYS - 1 < g.day ? d + Season.YEAR : d;
        }

        class Gift { public int i; public string kind; public SpriteRenderer sr; public Vector2 pos; public Stop stop; }
        static readonly List<Gift> gifts = new List<Gift>();
        static readonly List<Vector3> glow = new List<Vector3>();
        static SpriteRenderer santaSr;
        static Sprite[] santaFr;
        static Vector2 santa;
        static bool built;
        static float santaTalk = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { gifts.Clear(); glow.Clear(); santaSr = null; built = false; santa = Vector2.zero; }

        static SpriteRenderer Put(World w, string name, float x, float y, bool flip = false)
        {
            string p = "props/m8/" + name;
            if (!Art.Has(p)) return null;
            var sr = Art.SR(name, Art.Spr(p, Art.Bottom), x, y, Art.Sort(y), w.root);
            sr.flipX = flip;
            return sr;
        }

        // ---------- quảng trường cây thông (World.BuildProps gọi thay cho cây công viên) ----------
        public static void Plaza(World w, Block b)
        {
            glow.Clear();
            const int T = World.T;
            float X(float t) => (b.ox + t) * T;
            float Y(float t) => (b.oy + t) * T;
            // cụm thông giữa ngã tư lối đi, cây có sao ở giữa
            foreach (var (tx, ty, n) in new[] { (7.4f, 8.4f, "tree-1"), (10.6f, 8.4f, "tree-2"), (9f, 9.6f, "tree-4"), (7.6f, 11.2f, "tree-3"), (10.4f, 11.2f, "tree-s4") })
            {
                Put(w, n, X(tx), Y(ty));
                glow.Add(new Vector3(X(tx), Y(ty) - 20, 30));
            }
            Put(w, "gifts-1", X(8.3f), Y(10.3f)); Put(w, "gifts-2", X(9.8f), Y(10.4f)); Put(w, "globe", X(9f), Y(10.6f));
            // lính kẹp hạt dẻ đứng gác hai bên lối đi phía nam
            int k = 0;
            foreach (float ty in new[] { 12.8f, 14.6f, 16.4f })
            {
                Put(w, "nut-" + (1 + k % 6), X(7.5f), Y(ty)); k++;
                Put(w, "nut-" + (1 + k % 6), X(10.5f), Y(ty), true); k++;
            }
            // góc tây bắc: ghế ông Noel, bao quà, tuần lộc
            santa = new Vector2(X(4.4f), Y(5.2f));
            Put(w, "throne", X(4.4f), Y(4.6f));
            Put(w, "sack-full", X(5.9f), Y(5.0f));
            Put(w, "deer-1", X(2.6f), Y(5.4f)); Put(w, "deer-2", X(6.9f), Y(5.6f), true);
            Put(w, "candle", X(3.2f), Y(4.2f)); Put(w, "candle", X(5.6f), Y(4.2f));
            glow.Add(new Vector3(X(4.4f), Y(4.4f) - 14, 36));
            // rải thêm thông nhỏ và quà ở ba góc còn lại (chừa góc đông nam: cửa ga)
            foreach (var (tx, ty, n) in new[] { (13f, 3.6f, "tree-s1"), (15.4f, 5.4f, "tree-s2"), (12.6f, 6.4f, "gifts-2"), (3f, 13.4f, "tree-s3"), (5.2f, 15.6f, "tree-plain"), (2.6f, 16.2f, "gifts-1"), (14.6f, 2.6f, "deer-1") })
            {
                Put(w, n, X(tx), Y(ty));
                if (n.StartsWith("tree-s")) glow.Add(new Vector3(X(tx), Y(ty) - 16, 22));
            }
        }

        // ---------- dựng: ông Noel, quà giấu ----------
        public static void Build(World w)
        {
            gifts.Clear(); santaSr = null; built = false;
            if (!w.map.noel || (Game.I != null && Game.I.challenge)) return;
            built = true;
            foreach (var gl in glow) Season.Lights.Add(gl);
            // vòng hoa trước cửa mấy toà riêng
            foreach (var kv in w.named) { var l = kv.Value; Season.Lights.Add(new Vector3(l.door.x, l.bottom - 30, 30)); }
            if (santa != Vector2.zero)
            {
                santaFr = Idle("ped-santa");
                santaSr = Art.SR("Santa", santaFr[0], santa.x - 18, santa.y, Art.Sort(santa.y), w.root);
            }
            SpawnGifts(w);
        }

        static Sprite[] Idle(string kind)
        {
            var l = new List<Sprite>();
            for (int i = 0; i < 6 && Art.Has("anim/" + kind + "-idle-down/f" + i); i++) l.Add(Art.Spr("anim/" + kind + "-idle-down/f" + i, Art.Bottom));
            return l.Count > 0 ? l.ToArray() : new[] { Art.Spr("people/" + kind, Art.Bottom) };
        }

        static readonly string[] GiftKinds = { "gift-1", "gift-2", "gift-3", "gift-4", "gift-1", "gift-3" };
        const int GIFTS = 8;

        // mỗi ngày 8 hộp ở 8 sân nhà khác nhau (chọn theo hạt giống map + ngày); hộp đã mở hôm nay thì thôi
        static void SpawnGifts(World w)
        {
            var g = Game.I;
            if (g == null) return;
            var R = new System.Random(w.map.seed ^ (g.day * 7919));
            var pool = w.lots.FindAll(l => l.place == null);
            for (int i = 0; i < GIFTS && pool.Count > 0; i++)
            {
                var l = pool[R.Next(pool.Count)]; pool.Remove(l);
                if (Life.N("d:noelgift" + i, -1) == g.day) continue;
                var p = new Vector2(l.left + 10 + R.Next(Mathf.Max(1, (int)l.w - 20)), l.north ? l.bottom + 8 : l.bottom + 8);
                string k = GiftKinds[R.Next(GiftKinds.Length)];
                var sr = Put(w, k, p.x, p.y);
                if (sr == null) continue;
                var st = new Stop { kind = "m8", id = "gift" + i, name = Lang.T("Hộp quà"), pos = p, labelY = p.y - 22 };
                gifts.Add(new Gift { i = i, kind = k, sr = sr, pos = p, stop = st });
            }
        }

        public static void AddStops()
        {
            if (!Here || !built) return;
            if (santa != Vector2.zero) Food.stops.Add(new Stop { kind = "m8", id = "santa", name = Lang.T("Ông Noel Bảy Râu"), pos = santa + new Vector2(0, 12), labelY = santa.y - 46 });
            foreach (var gf in gifts) Food.stops.Add(gf.stop);
        }

        public static string Verb(string id) => id == "santa" ? Lang.T("Ghé ông Noel") : Lang.T("Mở quà");

        static string[] SantaChatter => new[] { Lang.T("Hô hô hô! Nóng quá hô hô..."), Lang.T("Ai ngoan thì lại đây ông cho kẹo!"), Lang.T("Tuần lộc của ông nghỉ phép rồi."), Lang.T("Quà giấu quanh phố đó, đi kiếm đi con!") };

        public static void Update(Game g, float dt)
        {
            if (!Here || !built || g.world == null) return;
            float t = Time.time;
            if (santaSr != null)
            {
                santaSr.sprite = santaFr[(int)(t * 6) % santaFr.Length];
                if ((santaTalk -= dt) <= 0 && Vector2.Distance(new Vector2(g.P.x, g.P.y), santa) < 140)
                {
                    santaTalk = Random.Range(10f, 18f);
                    g.ui.Say(santa.x - 18, santa.y - 40, SantaChatter[Random.Range(0, SantaChatter.Length)]);
                }
            }
            foreach (var gf in gifts) if (gf.sr != null) gf.sr.transform.localPosition = Art.W(gf.pos.x, gf.pos.y - Mathf.Abs(Mathf.Sin(t * 2.2f + gf.i)) * 1.5f); // nhún nhẹ cho dễ thấy
        }

        public static void Clear() { gifts.Clear(); }

        // ---------- ghé ----------
        static (string, Action) Bye => (Lang.T("Thôi, đi dạo tiếp"), null);

        public static void Poke(Game g, string id)
        {
            Sfx.Play("select");
            if (id == "santa") Santa(g);
            else if (id.StartsWith("gift")) OpenGift(g, id);
        }

        static void OpenGift(Game g, string id)
        {
            var gf = gifts.Find(z => z.stop.id == id);
            if (gf == null) return;
            gifts.Remove(gf);
            Food.stops.Remove(gf.stop);
            if (gf.sr != null) UnityEngine.Object.Destroy(gf.sr.gameObject);
            Life.Set("d:noelgift" + gf.i, g.day);
            Sfx.Play("coin");
            int today = 0; for (int i = 0; i < GIFTS; i++) if (Life.N("d:noelgift" + i, -1) == g.day) today++;
            int total = Life.Add("noel_gifts");
            float r = Random.value;
            string txt;
            if (r < .45f) { int v = Random.Range(1, 4) * 10000; Life.Pay(g, v); txt = Lang.T("Trong hộp có bao lì xì Noel: ") + Data.K(v) + Lang.T(". Ghi chữ \"Chúc bạn ship đâu cũng đèn xanh\"."); }
            else if (r < .65f) { int k = Bag.Find("keo"); bool ok = k >= 0 && Bag.Put(g, k, 2) == null; txt = ok ? Lang.T("Hai thanh kẹo gậy sọc đỏ trắng. Cất vô túi. (+2 kẹo)") : Lang.T("Hai thanh kẹo gậy, mà túi đầy rồi. Bạn ăn tại chỗ, ngọt muốn sâu răng."); }
            else if (r < .85f) { Needs.Buff("vui"); txt = Lang.T(GiftNotes[Random.Range(0, GiftNotes.Length)]) + Lang.T(" (Vui vẻ)"); }
            else { Life.Soul(g, 1); txt = Lang.T("Hộp trống, chỉ có tờ giấy: \"Quà đã được bé hàng xóm lấy trước. Bé xin lỗi. Bé để lại cục kẹo singum.\" Cục kẹo đã nhai rồi."); }
            string tail = today >= GIFTS ? "" : Lang.T(" (Hôm nay đã mở ") + today + "/" + GIFTS + ")";
            Life.Say(g, Lang.T("Săn quà Noel"), "shipper", "", txt + tail, () =>
            {
                if (today >= GIFTS)
                {
                    Life.Pay(g, 100000); Sfx.Play("win");
                    Life.Say(g, Lang.T("Săn quà Noel"), "shipper", "", Lang.T("Mở đủ 8 hộp quà hôm nay! Ông Noel Bảy Râu gửi tin nhắn: \"Giỏi! Thưởng 100k, mai ông giấu kỹ hơn.\" (+100k)"));
                }
                else if (total == 30) { Life.Rep(g, 2); g.ui.Toast(Lang.T("30 hộp quà! Cả phố gọi bạn là \"thợ săn quà Noel\". Danh tiếng +2")); }
            });
        }

        static readonly string[] GiftNotes =
        {
            "Một quả cầu tuyết nhỏ xíu, lắc lên tuyết rơi trên cái chợ Bến Thành tí hon. Ủa, không phải, cái nhà thờ. Thôi cũng đẹp.",
            "Một đôi vớ len đỏ. Trời ba mươi hai độ. Bạn cảm ơn rồi cất vô túi.",
            "Tấm thiệp tay viết: \"Chúc anh shipper Giáng Sinh vui, đừng chạy nhanh quá nha.\" Nét chữ con nít.",
            "Một cái nón ông Noel mini đội cho mèo. Về nhà thử coi mèo có chịu không.",
            "Một hộp bánh quy gừng hình người. Hình người đã bị cắn mất cái chân.",
        };

        static void Santa(Game g)
        {
            bool pal = DoiMa.StreetWalk(g);
            Life.Ask(g, Lang.T("Quảng trường cây thông"), "ong-cu", new[] { (Lang.T("Ông Noel Bảy Râu"), pal
                ? Lang.T("Hô hô hô! Ủa, con dắt theo cái khăn trải bàn biết bay hả? À, bạn ma. Ông làm Noel ba chục năm, gặp ma lần đầu. Cũng dễ thương.")
                : Lang.T("Hô hô hô! Lại đây con! Ông là Noel Bảy Râu, ông già Noel của Sài Gòn. Ba mươi hai độ mà ông vẫn mặc đồ nỉ, vì nghề nó vậy.")) },
                (Lang.T("Chụp hình chung (20k)"), () =>
                {
                    if (!Life.Spend(g, 20000)) return;
                    Needs.Buff("vui");
                    if (!Life.Today("santa_photo")) { Life.Mark("santa_photo"); Life.Rep(g, 1); }
                    Life.Say(g, Lang.T("Quảng trường cây thông"), "ong-cu", Lang.T("Ông Noel Bảy Râu"), pal
                        ? Lang.T("Tách! Trong hình có ông, có con, có một vệt sáng xanh xanh giơ hai ngón tay chữ V. Ông Bảy dụi mắt: \"Máy ảnh lỗi hả?\" (Vui vẻ)")
                        : Lang.T("Tách! Ông Bảy cười tít, râu dính mồ hôi. \"Đăng lên mạng nhớ tag ông nghen, ông cũng có trang cá nhân.\" (Vui vẻ)"));
                }),
                (Lang.T("Gửi thư ước cho ông Noel"), () =>
                {
                    if (Life.Today("santa_wish")) { g.ui.Toast(Lang.T("Hôm nay gửi thư rồi, mai gửi tiếp")); return; }
                    Life.Ask(g, Lang.T("Thư gửi ông Noel"), "shipper", new[] { ("", Lang.T("Viết gì vào thư đây?")) },
                        (Lang.T("Một chiếc xe mới"), () => Wish(g, Lang.T("Ông Bảy đọc, gật gù: \"Xe mới thì ông không có. Ông có cái bơm xe đạp.\" Ông đưa bạn 30k: \"Tiền vá xe.\" (+30k)"), 30000)),
                        (Lang.T("Khách nào cũng cho 5 sao"), () => Wish(g, Lang.T("\"Cái này ông lo được!\" Ông Bảy rút điện thoại ra... đánh giá bạn 5 sao trên trang của ổng. Danh tiếng +1."), 0, 1)),
                        (Lang.T("Ma Mỡ có quà Noel"), () => Wish(g, Lang.T("Ông Bảy nhét vô tay bạn cây kẹo gậy: \"Đem về cho bạn ma của con. Ma ăn kẹo được hông? Thôi kệ, cứ đem.\" (+1 kẹo)"), 0, 0, true)));
                }),
                (Lang.T("Hỏi ông làm Noel bao lâu rồi"), () =>
                {
                    Life.Say(g, Lang.T("Quảng trường cây thông"), "ong-cu", Lang.T("Ông Noel Bảy Râu"), Lang.T("Ba chục năm. Hồi trước ông chạy xe ôm, Noel thì đội nón đỏ chở khách cho vui. Khách thích quá, đặt ông đi phát quà. Riết rồi nghỉ xe ôm luôn. Tuần lộc thì không có, ông có con chó vàng, đeo sừng nhựa."));
                }),
                Bye);
        }

        static void Wish(Game g, string text, int money, int rep = 0, bool candy = false)
        {
            Life.Mark("santa_wish");
            if (money > 0) Life.Pay(g, money);
            if (rep > 0) Life.Rep(g, rep);
            if (candy) { int k = Bag.Find("keo"); if (k >= 0) Bag.Put(g, k, 1); }
            Life.Soul(g, 1);
            Life.Say(g, Lang.T("Thư gửi ông Noel"), "ong-cu", Lang.T("Ông Noel Bảy Râu"), text);
        }

        // ---------- toà riêng ----------
        public static readonly string[] Ids = { "nha_tho_noel", "cacao_nong", "tiem_goi_qua" };
        public static string SpotVerb(string id) => id == "nha_tho_noel" ? Lang.T("Vào nhà thờ") : id == "cacao_nong" ? Lang.T("Vào quán") : Lang.T("Gói quà");

        public static void Enter(Game g, string id)
        {
            const string CH = "Nhà thờ Giáng Sinh";
            switch (id)
            {
                case "nha_tho_noel":
                    if (g.Hour >= 22)
                    {
                        if (Life.Today("noel_mass")) { g.ui.Toast(Lang.T("Đêm nay dự lễ rồi")); return; }
                        Life.Mark("noel_mass"); g.Skip(30); Needs.Buff("vui"); Life.Soul(g, 3);
                        Life.Say(g, Lang.T(CH), "shipper", "", Lang.T("Lễ đêm. Chuông đổ, cả nhà thờ hát \"Đêm thánh vô cùng\". Bạn không thuộc lời, chỉ ư ử theo. Đứng cuối nhà thờ, áo shipper còn mùi xăng, mà thấy nhẹ lòng. (Vui vẻ)"));
                    }
                    else
                        Life.Ask(g, Lang.T(CH), "shipper", new[] { ("", Lang.T("Nhà thờ nhỏ, hang đá đèn nhấp nháy, cả trăm cây đèn cầy. Ca đoàn đang tập cho lễ đêm (22 giờ).")) },
                            (Lang.T("Thắp một cây đèn cầy (10k)"), () =>
                            {
                                if (Life.Today("noel_candle")) { g.ui.Toast(Lang.T("Hôm nay thắp rồi")); return; }
                                if (!Life.Spend(g, 10000)) return;
                                Life.Mark("noel_candle"); Needs.Buff("tinh"); Needs.Heal(3);
                                Life.Say(g, Lang.T(CH), "shipper", "", Lang.T("Cây đèn cầy của bạn nhỏ xíu giữa cả trăm cây khác. Bạn ước cho mình một năm đường thông, khách vui. (Tỉnh táo, +3 sức khỏe)"));
                            }), Bye);
                    break;
                case "cacao_nong":
                    Life.Ask(g, Lang.T("Quán Cacao Nóng"), "khach-nu", new[] { (Lang.T("Chị chủ quán"), Lang.T("Cacao nóng đây em! Ba mươi hai độ mà uống cacao nóng mới đúng không khí Noel. Hay em lấy đá?")) },
                        (Lang.T("Cacao nóng (25k)"), () => Drink(g, 25000, 10, "am", Lang.T("Nóng hổi, ngọt đậm, uống xong mồ hôi ra như tắm. Mà vui. (Ấm bụng)"))),
                        (Lang.T("Cacao đá (25k)"), () => Drink(g, 25000, 10, "tinh", Lang.T("Mát lạnh, chị chủ lắc đầu: \"Không có không khí gì hết trơn.\" Nhưng bạn thì tỉnh hẳn. (Tỉnh táo)"))),
                        (Lang.T("Bánh quy gừng (20k)"), () => Drink(g, 20000, 14, "vui", Lang.T("Bánh quy hình người đội nón shipper, chị chủ nặn riêng. Bạn ăn từ chân lên cho người ta khỏi đau. (Vui vẻ)"))),
                        Bye);
                    break;
                default:
                    GiftShop(g);
                    break;
            }
        }

        static void Drink(Game g, int price, float full, string buff, string text)
        {
            if (!Life.Spend(g, price)) return;
            string err = Needs.Eat(full, 1, buff);
            if (err != null) { g.ui.Toast(err); return; }
            Life.Say(g, Lang.T("Quán Cacao Nóng"), "khach-nu", Lang.T("Chị chủ quán"), text);
        }

        static void GiftShop(Game g)
        {
            var ch = new List<(string, Action)>();
            if (Life.N("mamo_home") > 0)
                ch.Add((Life.N("mamo_noel") > 0 ? Lang.T("Quà cho Ma Mỡ (tặng rồi)") : Lang.T("Gói quà cho Ma Mỡ (40k)"), () =>
                {
                    if (Life.N("mamo_noel") > 0) { g.ui.Toast(Lang.T("Ma Mỡ đã có quà rồi, đang khoe khắp phòng")); return; }
                    if (!Life.Spend(g, 40000)) return;
                    Life.Set("mamo_noel", 1); Life.Soul(g, 3);
                    Life.Say(g, Lang.T("Tiệm Gói Quà"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("(Về tới phòng trọ) Quà cho em hả?! Lần đầu tiên em có quà Noel! Cái khăn choàng đỏ! Em choàng nè... nó rớt xuyên qua người em. Hông sao! Em treo lên tường ngó cũng được!"));
                }));
            ch.Add((Lang.T("Gói quà cho Dì Nga (50k)"), () =>
            {
                if (Life.Today("nga_noel")) { g.ui.Toast(Lang.T("Hôm nay gửi rồi")); return; }
                if (!Life.Spend(g, 50000)) return;
                Life.Mark("nga_noel"); Life.Rep(g, 1); Life.Soul(g, 1);
                Life.Say(g, Lang.T("Tiệm Gói Quà"), "di-nga", Lang.T("Dì Nga"), Lang.T("(Tin nhắn) Quà gì đây con? Hộp mứt gừng hả? Trời ơi dì cảm động. Tháng này trễ tiền trọ một bữa dì không nói gì đâu. Một bữa thôi nghen."));
            }));
            ch.Add((Lang.T("Gói quà tặng người lạ trên phố (30k)"), () =>
            {
                if (!Life.Spend(g, 30000)) return;
                Life.Rep(g, 1); Needs.Buff("vui");
                Life.Say(g, Lang.T("Tiệm Gói Quà"), "shipper", "", Lang.T("Cô bán quà gói một hộp kẹo, thắt nơ đỏ. Bạn đem ra đưa cho chú bảo vệ đứng gác ngoài trời nãy giờ. Chú ngớ ra, rồi cười, nói cả năm nay mới có người tặng quà. (Vui vẻ, Danh tiếng +1)"));
            }));
            ch.Add(Bye);
            Life.Ask(g, Lang.T("Tiệm Gói Quà"), "khach-nu", new[] { (Lang.T("Cô bán quà"), Lang.T("Gói quà đây! Giấy đỏ, nơ vàng, thiệp viết tay. Gói cho ai nè con?")) }, ch.ToArray());
        }

        // ---------- test (Shot.cs) ----------
        public static void TestPlace(Game g, string what)
        {
            Vector2 at = santa + new Vector2(30, 36);
            if (what == "gift" && gifts.Count > 0) at = gifts[0].pos + new Vector2(20, 18);
            if (what == "plaza") at = santa + new Vector2(70, 90);
            g.P.x = at.x; g.P.y = at.y; g.P.sp = 0; g.P.a = -Mathf.PI / 2; g.SnapCamera();
        }
    }
}
