// Đơn hàng: đơn mới hiện trên app, nhận tối đa 2 đơn, tới quán chờ làm món, giao tới nhà khách. Kèm sự kiện khách ngẫu nhiên.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class Order
    {
        public const int PICKUP = 0, COOK = 1, DELIVER = 2;
        public int id, pay, stage;
        public ItemDef it;
        public Lot shop, c;
        public float d, ttl, t, cond = 100, cook, cookNeed, wait, held, rain = 1; // rain: hệ số tiền khi đặt lúc mưa
        public string name;
        public bool rush, evDone, moved;
        public string friend;       // mã khách quen (Friends.cs)
        public bool fest;           // đơn mùa lễ (Season.cs): +30% tiền ship, tặng 1 vé hội chợ
        public bool vip;            // đơn VIP: 5 sao thì x2 tiền ship
        public string trend;        // tên địa điểm hot nếu giao tới đó
        public string story, title; // đơn cốt truyện (events.json): id sự kiện và tên hiển thị
        public Dictionary<string, object> pending; // lựa chọn chốt lúc lấy hàng, tới nơi mới ra kết quả
        public EvRes acc;           // kết quả lúc lấy hàng, cộng vào khi giao xong
        public string Label => title ?? it.name;
        /// <summary>tên ngắn cho thẻ đơn hẹp; đơn nào tên vốn đã ngắn thì như cũ</summary>
        public string Ngan => title != null && story != null && TenGon.Bang.TryGetValue(story, out var t) ? (Lang.En ? t.en : t.vi) ?? Label : Label;
        public string From => shop.place ?? it.shopName; // tên nơi lấy hàng
        public Vector2? at; // hàng đang bị giật: vị trí túi hàng ngoài đường
        public bool Carried => stage == DELIVER && at == null; // hàng đang nằm trên xe mình
        public Vector2 Target => at ?? (stage == DELIVER ? c.door : shop.door);
    }

    public class EvRes
    {
        public string txt;
        public int money, soul, rep, stars;
        public float time, fuel;
        public bool cancel, cont;
    }

    public class EvDef
    {
        public int w;
        public bool once, used;
        public Func<Order, bool> ok;
        public string title;
        public Func<Order, List<(string who, string text)>> lines;
        public List<(string label, Func<Order, EvRes> fn)> ch;
    }

    public class Orders
    {
        public readonly List<Order> offers = new List<Order>();
        public readonly List<Order> active = new List<Order>();
        public float offerTimer = 1;
        public int oid;
        List<EvDef> events;

        static float Rnd => Random.value;
        static T Pick<T>(IList<T> a) => a[Random.Range(0, a.Count)];
        static float Man(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        static Game G => Game.I;

        public Orders() { BuildEvents(); }

        public Order NewOffer()
        {
            var so = Season.NewYear ? null : G.story?.TryOffer(this);
            if (so != null) { so.id = ++oid; return so; }
            var it = Pick(Data.Items);
            var fest = Season.Roll(it);
            if (fest != null) it = fest;
            var custs = Maps.OpenLots(G.world); // app chỉ giao trong map đang đứng
            Lot c;
            int n = 0;
            do { c = Pick(custs); n++; } while (Man(c.door, it.lot.door) < 380 && n < 50);
            var hot = Trends.RollDest();
            if (hot != null && hot.lot != it.lot) c = hot.lot;
            var fr = Friends.Roll();
            var fh = fr == null ? null : Friends.House(fr);
            if (fh != null && fh != it.lot) { c = fh; hot = null; } else fr = null;
            float d = Man(c.door, it.lot.door);
            bool rush = G.IsRush();
            float rm = G.weather.PayMul;
            float dm = Maps.Cur.pay;
            return new Order
            {
                id = ++oid, it = it, shop = it.lot, c = c, d = d, name = fr != null ? fr.name : Pick(Data.Names), friend = fr?.key, vip = fr == null && Life.RollVip(), rush = rush, ttl = 24, rain = rm,
                pay = Mathf.RoundToInt((13 + d * .011f) * it.pay * (rush ? 1.3f : 1) * rm * dm * Season.Pay(fest != null)) * 1000 + (hot != null ? hot.surge : 0),
                trend = hot?.name, fest = fest != null,
            };
        }

        public int LimitOf(Order o)
        {
            var P = G.P;
            return Mathf.RoundToInt((Man(new Vector2(P.x, P.y), o.shop.door) + o.d) / 61f + (o.it.urgent ? 10 : 24));
        }

        public void Accept(int i)
        {
            if (G.home != null) { G.ui.Toast(Lang.T("Ra cửa lấy xe rồi hãy nhận đơn")); return; }
            if (i < 0 || i >= offers.Count) return;
            if (Needs.Starving) { G.ui.Toast(Lang.T("Đói lả rồi, app khoá nhận đơn. Ăn gì đã!")); return; }
            int max = Needs.MaxActive(Upgrades.MaxActive);
            if (active.Count >= max) { G.ui.Toast(max < Upgrades.MaxActive ? Lang.T("Đang bệnh, chỉ kham nổi 1 đơn") : Lang.T("Tối đa ") + max + Lang.T(" đơn cùng lúc") + (max < 3 ? Lang.T(" (điện thoại xịn nhận được 3)") : "")); return; }
            var o = offers[i];
            offers.RemoveAt(i);
            o.t = LimitOf(o);
            o.stage = Order.PICKUP;
            o.cookNeed = (2 + Rnd * 3.5f) * (Level.lv >= 6 ? .8f : 1);
            active.Add(o);
            G.ui.Toast(Lang.T("Nhận đơn ") + o.Label + Lang.T(": lấy ở ") + o.From);
            Sfx.Play("select");
        }

        // sự kiện "once" đã xảy ra, để lưu game (khoá theo tiêu đề)
        public List<string> UsedEvents()
        {
            var l = new List<string>();
            foreach (var e in events) if (e.once && e.used) l.Add(e.title);
            return l;
        }

        public void MarkUsed(List<string> titles)
        {
            if (titles == null) return;
            foreach (var e in events) if (titles.Contains(e.title)) e.used = true;
        }

        // Lội nước ngập: hàng dễ ướt hỏng dần; có bạt thì chỉ thấm 40%
        public void Soak(float amt)
        {
            foreach (var o in active)
                if (o.Carried) o.cond = Mathf.Max(0, o.cond - amt * o.it.wet * (Upgrades.Tarp ? .4f : 1f));
        }

        public void Damage(string kind, float amt)
        {
            amt *= kind == "brake" ? Upgrades.SpillMul * (Level.lv >= 4 ? .85f : 1) : Upgrades.BumpMul;
            foreach (var o in active)
            {
                if (!o.Carried) continue;
                float s = kind == "brake" ? o.it.spill : kind == "bump" ? Mathf.Max(o.it.spill, o.it.frag) : o.it.frag + o.it.spill * .5f;
                float d = amt * s;
                if (d <= 0) continue;
                o.cond = Mathf.Max(0, o.cond - d);
                if (d > 4)
                {
                    G.ui.Float(G.P.x, G.P.y - 22, "-" + Mathf.RoundToInt(d) + "% " + o.it.name, Pal.RedLight);
                    G.fx.Spawn(G.fx.Spill, G.P.x, G.P.y - 6);
                }
            }
        }

        public static int StarsOf(Order o)
        {
            float late = -o.t, c = o.cond;
            int s = late <= 0 ? (c >= 85 ? 5 : c >= 60 ? 4 : c >= 35 ? 3 : 2) : late < 20 ? (c >= 60 ? 4 : 3) : late < 60 ? (c >= 50 ? 3 : 2) : 1;
            if (c < 15) s = 1;
            return s;
        }

        public void Finish(Order o, EvRes e = null)
        {
            var g = G;
            e = e ?? new EvRes();
            active.Remove(o);
            if (e.money != 0) { g.money += e.money; g.dayS.earn += e.money; }
            if (e.soul != 0) g.soul = Mathf.Clamp(g.soul + e.soul, 0, 100);
            if (e.rep != 0) g.rep = Mathf.Clamp(g.rep + e.rep, 0, 100);
            if (e.fuel != 0) g.P.fuel = Mathf.Max(0, g.P.fuel + e.fuel);
            if (e.cancel) { g.dayS.fail++; Missions.OnCancel(); g.ui.Toast(Lang.T("Đơn ") + o.it.name + Lang.T(" bị huỷ")); Sfx.Play("lose"); return; }
            if (e.time != 0) o.t -= e.time;
            int s = e.stars > 0 ? e.stars : StarsOf(o);
            float late = -o.t;
            int pay = Mathf.RoundToInt(o.pay * (late > 30 ? .5f : late > 0 ? .75f : 1) / 1000f) * 1000;
            bool vip = o.vip && s == 5;
            if (vip) pay *= 2;
            int tip = s == 5 && Rnd < .35f + Needs.TipBonus ? Random.Range(1, 5) * 5000 : 0;
            g.money += pay + tip;
            g.dayS.earn += pay + tip;
            g.dayS.del++;
            g.starsSum += s;
            g.ratings++;
            g.rep = Mathf.Clamp(g.rep + (s >= 5 ? 2 : s >= 4 ? 1 : s <= 2 ? -3 : 0), 0, 100);
            g.ui.Float(g.P.x, g.P.y - 26, "+" + Data.K(pay + tip) + " " + new string('★', s), Pal.WallY);
            g.fx.Spawn(g.fx.Delivered, g.P.x, g.P.y - 14, float.NaN, 12f);
            Sfx.Play("coin");
            Missions.OnDelivered(g, o, late <= 0);
            int xp = Level.Of(o, late <= 0, s);
            g.ui.Toast(Lang.T("Giao xong ") + o.it.name + Lang.T(" cho ") + o.name + ": " + new string('★', s) + new string('☆', 5 - s) + " · +" + Data.K(pay)
                + (tip > 0 ? " · tip " + Data.K(tip) : "") + (late > 0 ? Lang.T(" (trễ ") + Data.MMSS(late) + ")" : "") + " · +" + xp + " XP");
            if (vip) g.ui.Toast(Lang.T("Đơn VIP 5 sao: tiền ship nhân đôi!"));
            Season.Delivered(g, o);
            if (Life.Today("sticker")) { Life.Set("d:sticker", -1); g.money += 10000; g.dayS.earn += 10000; g.ui.Toast(Lang.T("Khách thấy thùng hàng dán đầy sticker con ma, cười bể bụng, bo thêm 10k")); }
            if (!g.challenge) { Level.Add(g, xp); Friends.Delivered(g, o, late > 0, s); Endings.Worked(g); Life.Add("del"); Spots.OnDelivered(g); Debt.Earned(g, pay + tip + Mathf.Max(0, e.money)); }
        }

        void Relocate(Order o)
        {
            Lot c;
            int n = 0;
            do { c = Pick(G.world.custLots); n++; } while ((c == o.c || Man(c.door, o.c.door) > 700) && n < 80);
            o.c = c; o.t += 40; o.moved = true;
        }

        public void Update(float dt)
        {
            var g = G;
            var P = g.P;
            offerTimer -= dt;
            bool closed = !g.challenge && (g.Hour >= (RealTime.On ? RealTime.APP_CLOSE : 22) || g.Hour < Game.START_H || Needs.Starving || Maps.Cur.NoOrders || MailRun.On || Race.On); // 22h app ngừng; đói lả thì app khoá
            if (closed) offers.Clear();
            else if (offerTimer <= 0 && offers.Count < (Season.NewYear ? 1 : 3))
            {
                var no = NewOffer();
                offers.Add(no);
                if (RealTime.On && !g.challenge) { offerTimer = RealTime.OfferGap(g); no.ttl = RealTime.OfferTtl; Sfx.Play("toast", .8f); } // nhịp như app thật: vài phút một đơn, đơn chờ 1–2 phút
                else offerTimer = Season.NewYear ? 45 : g.IsRush() ? 3 : 6;
            }
            for (int i = offers.Count - 1; i >= 0; i--)
            {
                offers[i].ttl -= dt;
                if (offers[i].ttl <= 0) offers.RemoveAt(i);
            }
            bool slow = Mathf.Abs(P.sp) < 22 && !P.Crashing;
            var pp = new Vector2(P.x, P.y);
            foreach (var o in active.ToArray())
            {
                if (!g.inc.Chasing) o.t -= dt; // đang rượt cướp thì đồng hồ đứng
                if (o.at != null) continue;
                if (o.stage == Order.PICKUP)
                {
                    if (slow && Vector2.Distance(pp, o.shop.door) < 30) o.stage = Order.COOK;
                }
                else if (o.stage == Order.COOK)
                {
                    if (Vector2.Distance(pp, o.shop.door) < 34)
                    {
                        o.cook += dt;
                        if (o.cook >= o.cookNeed)
                        {
                            o.stage = Order.DELIVER;
                            Sfx.Play("pick");
                            g.ui.Toast(Lang.T("Đã lấy ") + o.it.name + Lang.T(". Giao cho ") + o.name + Lang.T(" ở ") + o.c.addr);
                            if (o.story != null && G.story.RunPickup(o)) return;
                        }
                    }
                    else o.stage = Order.PICKUP;
                }
                else
                {
                    o.held += dt;
                    if (o.it.hot && o.held > 50) o.cond = Mathf.Max(0, o.cond - dt * .6f * Upgrades.CoolMul);
                    if (g.weather.Raining && !Upgrades.Tarp) o.cond = Mathf.Max(0, o.cond - dt * .5f * g.weather.rain * o.it.wet); // hàng ướt
                    if (slow && Vector2.Distance(pp, o.c.door) < 30)
                    {
                        o.wait += dt;
                        if (o.wait > .9f)
                        {
                            if (o.story != null && !o.evDone) { o.evDone = true; G.story.RunOrder(o); return; }
                            if (!o.evDone && Rnd < .3f) { o.evDone = true; RunEvent(o); return; }
                            Finish(o, o.acc);
                        }
                    }
                    else o.wait = 0;
                }
            }
        }

        // ---------- Sự kiện ----------
        void RunEvent(Order o)
        {
            var pool = events.FindAll(x => x.ok(o) && !(x.once && x.used));
            var more = G.story != null ? G.story.DeliveryEvents(o) : new List<(int w, Action run)>(); // viết trong events.json
            if (pool.Count + more.Count == 0) { Finish(o); return; }
            int tw = 0;
            foreach (var e in pool) tw += e.w;
            foreach (var e in more) tw += e.w;
            float r = Rnd * tw;
            foreach (var e in more) { r -= e.w; if (r <= 0) { e.run(); return; } }
            var ev = pool[0];
            foreach (var e in pool) { r -= e.w; if (r <= 0) { ev = e; break; } }

            var m = new Modal { title = ev.title };
            m.lines.AddRange(ev.lines(o));
            string speaker = "";
            foreach (var (who, _) in m.lines) if (who != "") { speaker = who; break; }
            m.portrait = Data.FaceOf(speaker);
            for (int i = 0; i < ev.ch.Count; i++) m.buttons.Add((i + 1) + ". " + ev.ch[i].label);
            m.cb = c =>
            {
                if (ev.once) ev.used = true;
                var res = ev.ch[c].fn(o);
                bool bad = (res.stars > 0 && res.stars <= 2) || res.cancel || res.money < 0 || res.rep < 0 || res.soul < 0;
                var m2 = new Modal { title = ev.title, portrait = bad ? m.portrait + "-sad" : m.portrait };
                m2.lines.Add(("", res.txt));
                m2.buttons.Add(Lang.T("Tiếp tục"));
                m2.cb = _ =>
                {
                    if (res.cont)
                    {
                        if (res.money != 0) G.money += res.money;
                        o.wait = 0;
                    }
                    else Finish(o, res);
                };
                G.ui.Open(m2);
            };
            G.ui.Open(m);
        }

        void BuildEvents()
        {
            events = new List<EvDef>
            {
                new EvDef
                {
                    w = 3, ok = o => true, title = Lang.T("Tờ 500 hay tờ 20?"),
                    lines = o => new List<(string, string)> { ("", Lang.T("Khách dúi vội tờ tiền rồi đóng cửa. Nhìn lại thì là tờ 500 ngàn, không phải 20.")) },
                    ch = new List<(string, Func<Order, EvRes>)>
                    {
                        (Lang.T("Gõ cửa trả lại"), o => Rnd < .8f
                            ? new EvRes { txt = Lang.T("\"Trời ơi cảm ơn em!\" Khách cho thêm 50k."), money = 50000, soul = 5, stars = 5 }
                            : new EvRes { txt = Lang.T("Khách cầm lại tiền, đóng cửa cái rầm."), soul = 5 }),
                        (Lang.T("Lặng lẽ đi luôn"), o => Rnd < .75f
                            ? new EvRes { txt = Lang.T("Không ai phát hiện ra."), money = 480000, soul = -15 }
                            : new EvRes { txt = Lang.T("Tối đó khách đăng lên group khu phố, kèm hình bạn từ camera cổng."), money = 480000, soul = -15, rep = -25 }),
                    },
                },
                new EvDef
                {
                    w = 4, ok = o => !o.moved && Data.Who(o.name) is "chi" or "co", title = Lang.T("Chị ơi chị đang ở đâu?"),
                    lines = o => new List<(string, string)> { (o.name, Lang.T("e ơi c ra quán cf đầu đường rồi, e giao qua đây nha")) },
                    ch = new List<(string, Func<Order, EvRes>)>
                    {
                        (Lang.T("Chạy theo địa chỉ mới"), o => { Relocate(o); return new EvRes { txt = Lang.T("Địa chỉ mới đã cập nhật trên app (") + o.c.addr + Lang.T("). Khách cho thêm 40 giây."), cont = true }; }),
                        (Lang.T("\"Em giao đúng địa chỉ trên app nha\""), o => Rnd < .5f
                            ? new EvRes { txt = Lang.T("\"ok e\", khách tự đi bộ về lấy."), stars = 4 }
                            : new EvRes { txt = Lang.T("Khách cho 1 sao: \"shipper thái độ\"."), stars = 1 }),
                    },
                },
                new EvDef
                {
                    w = 4, ok = o => Data.Who(o.name) is "chi" or "co", title = Lang.T("Khách bắt chờ"),
                    lines = o => new List<(string, string)> { (o.name, Lang.T("e đợi c xíu c xuống liền nha")) },
                    ch = new List<(string, Func<Order, EvRes>)>
                    {
                        (Lang.T("Đứng chờ"), o => Rnd < .7f
                            ? new EvRes { txt = Lang.T("Khách chạy xuống, xin lỗi rối rít và tip 15k."), money = 15000, stars = 5, time = 10 }
                            : new EvRes { txt = Lang.T("Chờ hết 25 giây khách mới xuống, không tip."), time = 25, stars = 4 }),
                        (Lang.T("Gọi điện hối"), o => Rnd < .5f
                            ? new EvRes { txt = Lang.T("Khách xuống liền."), stars = 4 }
                            : new EvRes { txt = Lang.T("Khách bực: \"hối gì hối hoài\", 2 sao."), stars = 2 }),
                    },
                },
                new EvDef
                {
                    w = 2, ok = o => true, title = Lang.T("Thuê bao không liên lạc được"),
                    lines = o => new List<(string, string)> { ("", Lang.T("Gọi 6 cuộc không ai nghe. Hàng xóm ra nói: \"Nhà đó đi Đà Lạt từ hôm qua rồi.\"")) },
                    ch = new List<(string, Func<Order, EvRes>)>
                    {
                        (Lang.T("Đem hàng về trả shop"), o => new EvRes { txt = Lang.T("Bị bom hàng. Mất công chạy, không có tiền ship."), cancel = true, fuel = -3 }),
                        (Lang.T("Gửi nhờ hàng xóm"), o => Rnd < .5f
                            ? new EvRes { txt = Lang.T("Tối khách nhắn cảm ơn, chuyển tiền đủ."), stars = 4 }
                            : new EvRes { txt = Lang.T("Khách nói không nhận được hàng. Bạn phải đền tiền hàng."), money = -o.pay * 3, cancel = true, rep = -5 }),
                    },
                },
            };
        }
    }

    /// <summary>tên rút gọn của đơn đặc biệt, theo mã sự kiện trong events.json: (tiếng Việt, tiếng Anh); null là tên đầy đủ vừa thẻ rồi. Rộng nhất 97 điểm (art/work/v23/ngan.py)</summary>
    static class TenGon
    {
        internal static readonly Dictionary<string, (string vi, string en)> Bang = new Dictionary<string, (string, string)>
        {
            ["bat_ghen_quan_cafe"] = (null, "Cheating spouse"), ["anh_tuan_chan_duong"] = ("Người chặn đầu xe", "A man in the way"), ["ba_tu_pho_1"] = (null, "Phở for Grandma"), ["ba_tu_pho_2"] = (null, "Grandma Tư again"),
            ["be_na_banh_sinh_nhat"] = ("Bánh kem của bé Na", null), ["me_be_na_cam_on"] = ("Mẹ bé Na cảm ơn", "Na's mom's thanks"), ["goi_hang_dang_ngo"] = ("Hàng không được mở", "Do not open"),
            ["khach_doi_dia_chi"] = ("Chị ơi, chị ở đâu?", "Where are you?"), ["pizza_tra_thu"] = ("Pizza không ai đặt", "20 stray pizzas"), ["chung_cu_thang_may_hong"] = ("Leo bộ lên lầu 25", "25 floors on foot"),
            ["che_cau_nguyet_lien_tinh"] = ("Chè Cầu Nguyệt", null), ["con_ga_song"] = ("Giao con gà sống", "A live rooster"), ["nguoi_ao_den_quay_lai"] = ("Người áo đen", "The man in black"),
            ["giay_moi_len_phuong"] = ("Mời lên phường", "The ward office"), ["to_ve_so_trung"] = ("Vé số của cô Sáu", "Lottery tickets"), ["mac_ca_phi_ship"] = (null, "Knock a bit off"),
            ["boom_hang_tai_cua"] = (null, "Didn't order this"), ["don_thuoc_trong_mua"] = ("Thuốc gấp trong mưa", "Rainy day medicine"), ["thung_do_nguoi_yeu_cu"] = ("Đồ người yêu cũ", null),
            ["cay_mai_ngay_tet"] = (null, "Apricot blossoms"), ["kq_be_na_3"] = (null, "Burnt dinner"), ["kq_lan_1"] = ("Tập thơ trong hộc", null), ["kq_lan_2"] = (null, "Six at the cafe"),
            ["kq_chi_mai_1"] = (null, "8 months of stairs"), ["kq_chi_mai_2"] = ("120 chữ ký", "120 signatures"), ["tr_hoi_chieu_mua"] = (null, "Afternoon rain"), ["tr_mo_hon"] = (null, "Room princess"),
            ["tr_khong_ai_hoi"] = ("Không ai hỏi", "Nobody asked"), ["tr_da_tan"] = (null, "Until the ice melts"), ["tr_xoai_van_don"] = ("Trái xoài dán mã", "A labeled mango"), ["tr_ferrari"] = (null, "An old bike"),
            ["tr_cau_tai"] = ("Kết ấn cầu tài", "Money hand signs"), ["tr_2016"] = ("2016 nhắn 2026", null), ["le_tt_mooncake"] = (null, "Lost mooncakes"), ["le_tt_concept"] = ("Chụp hình lồng đèn", null),
            ["le_hw_ma_that"] = ("Hóa trang shipper", "Shipper costume"), ["le_tet_mut"] = (null, "Candied coconut"),
        };
    }
}
