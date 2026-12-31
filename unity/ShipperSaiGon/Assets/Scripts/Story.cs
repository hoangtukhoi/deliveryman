// Bộ quản lý sự kiện cốt truyện, đọc data/events.json (chép sang Resources/Data bởi art/src/export_unity.py).
//  - trigger.type "order": xuất hiện như một đơn đặc biệt trong app (random theo weight, đủ điều kiện mới ra).
//  - trigger.type "scheduled": chỉ xảy ra khi sự kiện khác hẹn qua "schedule" (delay_days). Có "order" thì thành đơn,
//    không có thì hiện tin nhắn / gặp giữa đường vào một lúc ngẫu nhiên trong ngày.
//  - trigger.type "delivery": xảy ra ở cửa nhà khách khi giao đơn thường (Orders.RunEvent bốc chung với sự kiện có sẵn);
//    trigger.items giới hạn món. speaker "random" là chính khách của đơn.
//  - Lựa chọn: requires.money_min; minigame (chưa làm: tính may rủi 55%); outcomes theo chance và condition success/fail, cargo_ok/cargo_bad, on_time/late;
//    effects money/rating/conscience/reputation/time/fuel/bike_hp/relationship; set_flags/clear_flags; schedule; follow_up_choices.
//  - Lúc nào nói: "pickup_dialogue" hiện khi lấy hàng; "dialogue" + "choices" hiện khi tới nơi, trừ khi "choose_at": "pickup".
//    Chọn lúc lấy hàng: lựa chọn có "resolve_at": "dropoff" thì tới nơi mới ra kết quả; outcome có "continue_delivery" thì
//    vẫn chở đi giao (effects cộng khi giao xong); còn lại chốt đơn ngay tại quán.
//  - cargo.special "escape": qua ổ gà hoặc phanh gấp có 15% gà sổng -> minigame CatchChicken.
//  - Lưu: flag, quan hệ, sự kiện đã xảy ra, ngày gần nhất (cooldown), lịch hẹn.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Story
    {
        class Sched { public string ev; public int day; public float at = -1; }

        readonly Dictionary<string, object> npcs = new Dictionary<string, object>();
        readonly List<Dictionary<string, object>> evs = new List<Dictionary<string, object>>();
        readonly Dictionary<string, Dictionary<string, object>> byId = new Dictionary<string, Dictionary<string, object>>();
        public readonly HashSet<string> flags = new HashSet<string>(), done = new HashSet<string>();
        public readonly Dictionary<string, int> rel = new Dictionary<string, int>(), lastDay = new Dictionary<string, int>();
        readonly List<Sched> sched = new List<Sched>();
        public readonly HashSet<string> freeNext = new HashSet<string>(); // lần tới đơn này không tính tiền ship (bà nhờ)

        // Đã có bản dựng sẵn (có hành vi riêng như đổi địa chỉ) trong Orders.BuildEvents, không lặp lại.
        static readonly HashSet<string> Skip = new HashSet<string> { "khach_doi_dia_chi", "khach_dua_nham_tien" };

        // mã quán trong events.json -> món trong Data.Items
        static readonly Dictionary<string, string> Pickup = new Dictionary<string, string>
        {
            { "pho_hoa", "pho" }, { "tiem_thuoc_bac", "med" }, { "tiem_banh_ngot", "cake" }, { "nha_kho_ven_song", "parcel" },
            { "tiem_hoa", "flower" }, { "pizza_shop", "pizza" }, { "che_cau_nguyet_fake", "com" }, { "cho_ba_chieu", "parcel" },
            { "cafe_district_3", "tea" }, { "tap_hoa_bay", "parcel" }, { "nha_thuoc", "med" },
        };
        static readonly string[] Food = { "tea", "com", "pho", "pizza", "cake" };

        public Story()
        {
            string txt = Art.Text("Data/events");
            if (txt == null) { Debug.LogWarning(Lang.T("Thiếu Resources/Data/events.json (chạy art/src/export_unity.py)")); return; }
            var root = Lang.Json(txt) as Dictionary<string, object>;
            if (MiniJson.D(root, "npcs") is Dictionary<string, object> n) foreach (var kv in n) npcs[kv.Key] = kv.Value;
            foreach (var o in MiniJson.L(root, "events") ?? new List<object>())
            {
                var e = o as Dictionary<string, object>;
                string id = MiniJson.S(e, "id");
                if (id == null || Skip.Contains(id) || Web.Skip(id)) continue;
                evs.Add(e);
                byId[id] = e;
            }
        }

        static Game G => Game.I;
        static string Id(Dictionary<string, object> e) => MiniJson.S(e, "id");

        // Font pixel không có emoji: bỏ các cặp surrogate.
        static string Clean(string s)
        {
            if (s == null) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char c in s) if (!char.IsSurrogate(c) && c != '️') sb.Append(c);
            return sb.ToString().Trim();
        }

        string NpcName(string id, Order od = null)
        {
            if (id == null || id == "system") return "";
            if (id == "random" && od != null) return od.name; // khách của chính đơn này
            if (id == "random") return Data.Names[Random.Range(0, Data.Names.Length)];
            return npcs.TryGetValue(id, out var o) ? MiniJson.S(o, "name", id) : id;
        }

        static string Tod(float h) => h < 11 ? "morning" : h < 13 ? "noon" : h < 17 ? "afternoon" : h < 20 ? "evening" : "night";

        bool Ok(Dictionary<string, object> e, bool scheduled)
        {
            var t = MiniJson.D(e, "trigger");
            string id = Id(e);
            if (MiniJson.B(t, "once") && done.Contains(id)) return false;
            if (G.day < (int)MiniJson.N(t, "min_day", 1)) return false;
            int cd = (int)MiniJson.N(t, "cooldown_days", 0);
            if (cd > 0 && lastDay.TryGetValue(id, out int ld) && G.day - ld < cd) return false;
            var rf = MiniJson.L(t, "requires_flags");
            if (rf != null) foreach (var f in rf) if (!flags.Contains((string)f)) return false;
            var xf = MiniJson.L(t, "excludes_flags");
            if (xf != null) foreach (var f in xf) if (flags.Contains((string)f)) return false;
            string fs = MiniJson.S(t, "fest"); // đơn chỉ có trong một mùa lễ: "tt", "hw", "xm", "tet"
            if (fs != null && (Season.Cur == null || Season.Cur.key != fs)) return false;
            if (scheduled) return true;
            string loc = MiniJson.S(t, "location");
            if (loc != null && !Trends.IsHot(loc)) return false; // sự kiện gắn địa điểm: chỉ khi nơi đó đang hot
            var tod = MiniJson.L(t, "time_of_day");
            if (tod != null && !tod.Contains(Tod(G.Hour))) return false;
            string w = MiniJson.S(t, "weather", "any");
            var wt = G.weather;
            if (w == "clear" && wt.Raining || w == "rain" && !wt.Raining || w == "storm" && !(wt.Raining && wt.storm)) return false;
            return true;
        }

        bool StoryBusy(Orders ord)
        {
            foreach (var o in ord.offers) if (o.story != null) return true;
            foreach (var o in ord.active) if (o.story != null) return true;
            return false;
        }

        // Gọi từ Orders.NewOffer: có thể thay đơn thường bằng một đơn cốt truyện (mỗi lúc chỉ 1 đơn đặc biệt).
        public Order TryOffer(Orders ord)
        {
            if (StoryBusy(ord)) return null;
            var pool = new List<Dictionary<string, object>>();
            double tw = 0;
            foreach (var e in evs)
            {
                var t = MiniJson.D(e, "trigger");
                if (MiniJson.S(t, "type") != "order" || !MiniJson.Has(e, "order") || !Ok(e, false)) continue;
                pool.Add(e);
                tw += MiniJson.N(t, "weight", 5);
            }
            if (pool.Count == 0 || Random.value * (tw + 100) >= tw) return null; // đơn thường có weight ~100
            double r = Random.value * tw;
            foreach (var e in pool)
            {
                r -= MiniJson.N(MiniJson.D(e, "trigger"), "weight", 5);
                if (r <= 0) return MakeOrder(e);
            }
            return MakeOrder(pool[pool.Count - 1]);
        }

        /// <summary>trigger.who có hợp với khách tên này không: 0 = không, số khác = hệ số bù (ít người hợp thì khi hợp phải hay gặp hơn,
        /// để cả năm chơi các chuyện vẫn ra đều như nhau)</summary>
        static int Fit(Dictionary<string, object> e, string name)
        {
            var who = MiniJson.L(MiniJson.D(e, "trigger"), "who");
            if (who == null) return 1;
            string w = Data.Who(name);
            if (w == null || !who.Contains(w)) return 0;
            int n = 0;
            foreach (var c in Data.Customers) if (who.Contains(c.who)) n++;
            return Mathf.Max(1, Mathf.RoundToInt((float)Data.Customers.Length / n));
        }

        // Sự kiện ở cửa nhà khách, dùng cho đơn thường.
        public List<(int w, System.Action run)> DeliveryEvents(Order o)
        {
            var l = new List<(int, System.Action)>();
            foreach (var e in evs)
            {
                var t = MiniJson.D(e, "trigger");
                if (MiniJson.S(t, "type") != "delivery" || !Ok(e, false)) continue;
                var items = MiniJson.L(t, "items");
                if (items != null && !items.Contains(o.it.id)) continue;
                int fit = Fit(e, o.name);
                if (fit == 0) continue; // chuyện này không hợp với khách (vd. "công chúa phòng trọ" mà khách là chú Tư)
                var ev = e;
                l.Add(((int)MiniJson.N(t, "weight", 3) * fit, () => Run(ev, o)));
            }
            return l;
        }

        static int StableHash(string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }

        Order MakeOrder(Dictionary<string, object> e)
        {
            var od = MiniJson.D(e, "order");
            string pk = MiniJson.S(od, "pickup", "random_food"), dr = MiniJson.S(od, "dropoff", "random_house");
            string itemId = Pickup.TryGetValue(pk, out var m) ? m : Food[Random.Range(0, Food.Length)];
            var it = System.Array.Find(Data.Items, x => x.id == itemId);
            if (it == null || it.lot == null) it = System.Array.Find(Data.Items, x => x.lot != null);
            if (!G.world.named.TryGetValue(pk, out var from)) from = it.lot; // chợ, nhà kho, tiệm thuốc bắc… có tòa nhà riêng
            var custs = Maps.OpenLots(G.world);
            Lot c;
            if (dr == "none") c = from; // không có chỗ giao: sự kiện xảy ra ngay tại quán
            else if (dr == "random_house")
            {
                int n = 0;
                do { c = custs[Random.Range(0, custs.Count)]; n++; } while (Vector2.Distance(c.door, from.door) < 300 && n < 50);
            }
            else if (G.world.named.TryGetValue(dr, out var to)) c = to;
            else c = G.world.custLots[StableHash(dr) % G.world.custLots.Count]; // địa điểm có tên: cố định trong một màn chơi (nhà bà Tư luôn ở một chỗ)
            float d = Mathf.Abs(c.door.x - from.door.x) + Mathf.Abs(c.door.y - from.door.y);
            int normal = Mathf.RoundToInt((13 + d * .011f) * it.pay) * 1000;
            int pay = Mathf.Max(normal, (int)MiniJson.N(od, "base_pay", 0));
            pay = Mathf.RoundToInt(pay * G.weather.PayMul / 1000f) * 1000;
            string ttl = Clean(MiniJson.S(e, "title"));
            // chuyện lặp lại: thẻ đơn hiện như đơn thường, tới nơi mới biết
            var tr = MiniJson.D(e, "trigger");
            bool plain = MiniJson.S(tr, "type") == "order" && (!MiniJson.B(tr, "once") || MiniJson.B(tr, "disguise"));
            if (plain) ttl = null;
            if (freeNext.Remove(Id(e))) { pay = 0; ttl += Lang.T(" (bà nhờ)"); }
            return new Order
            {
                it = it, shop = from, c = c, d = d, name = NpcName(MiniJson.S(od, "customer", "random")), ttl = plain ? 24 : 40,
                pay = pay, rain = G.weather.PayMul, story = Id(e), title = ttl,
            };
        }

        public void Update(float dt)
        {
            var g = G;
            var ord = g.orders;
            escapeCd -= dt;
            for (int i = sched.Count - 1; i >= 0; i--)
            {
                var s = sched[i];
                if (s.day > g.day || !byId.TryGetValue(s.ev, out var e)) continue;
                if (!Ok(e, true)) { sched.RemoveAt(i); continue; } // điều kiện không còn (vd. mất flag)
                if (MiniJson.Has(e, "order"))
                {
                    // hẹn có đơn: đưa vào danh sách đơn khi còn chỗ
                    if (!StoryBusy(ord) && ord.offers.Count < 3 && g.ui.modal == null)
                    {
                        var o = MakeOrder(e);
                        o.id = ++ord.oid;
                        ord.offers.Add(o);
                        g.ui.Toast(Lang.T("Đơn đặc biệt: ") + o.title);
                        sched.RemoveAt(i);
                    }
                    continue;
                }
                if (s.at < 0) s.at = Mathf.Min(g.dayT + Random.Range(15f, 60f), Game.DAY_LEN - 20);
                if (g.dayT >= s.at && g.ui.modal == null && !g.P.Crashing)
                {
                    sched.RemoveAt(i);
                    Run(e, null);
                    return; // mỗi lần một sự kiện
                }
            }
        }

        // Giao tới nơi một đơn cốt truyện (Orders gọi thay cho sự kiện ngẫu nhiên).
        public void RunOrder(Order o)
        {
            if (!byId.TryGetValue(o.story, out var e)) { G.orders.Finish(o); return; }
            if (o.pending != null) Choose(e, o, o.pending, Face(e, "dialogue", o), Clean(MiniJson.S(e, "title")), o.acc ?? new EvRes());
            else Run(e, o);
        }

        // Khách quen (Friends.cs): chuyện riêng mở khi ghé nhà
        public string TitleOf(string id) => byId.TryGetValue(id, out var e) ? Clean(MiniJson.S(e, "title")) : id;
        public void Play(string id) { if (byId.TryGetValue(id, out var e)) { done.Add(id); Run(e, null); } }
        /// <summary>chụp duyệt: mở sự kiện với một đơn cho sẵn (null = lấy khách thường hợp với sự kiện)</summary>
        public void TestRun(string id, Order o = null)
        {
            if (!byId.TryGetValue(id, out var e)) { Debug.LogError("khong co su kien " + id); return; }
            if (o == null) { o = G.orders.offers[0]; var c = System.Array.Find(Data.Customers, x => Fit(e, x.name) > 0); if (c != null) o.name = c.name; }
            Run(e, o);
        }
        /// <summary>tự kiểm tra: sự kiện ở cửa nào không có khách nào hợp</summary>
        public List<(string id, string title)> TestTitles() => evs.ConvertAll(e => (Id(e), Clean(MiniJson.S(e, "title"))));
        public List<string> TestNobody()
        {
            var l = new List<string>();
            foreach (var e in evs)
                if (MiniJson.S(MiniJson.D(e, "trigger"), "type") == "delivery" && !System.Array.Exists(Data.Customers, x => Fit(e, x.name) > 0)) l.Add(Id(e));
            return l;
        }

        // Vừa lấy hàng xong: lời dặn của người gửi, hoặc cả lựa chọn. Trả về true nếu có mở hộp thoại.
        public bool RunPickup(Order o)
        {
            if (!byId.TryGetValue(o.story, out var e)) return false;
            if (MiniJson.S(e, "choose_at") == "pickup") { Run(e, o); return true; }
            var dl = MiniJson.L(e, "pickup_dialogue");
            if (dl == null) return false;
            var m = new Modal { title = Clean(MiniJson.S(e, "title")), portrait = Pic(e, "pickup_portrait", Face(e, "pickup_dialogue", o)) };
            foreach (var x in dl) m.lines.Add((NpcName(MiniJson.S(x, "speaker"), o), Clean(MiniJson.S(x, "text"))));
            m.buttons.Add(Lang.T("Nhận hàng, đi giao"));
            m.cb = _ => { };
            G.ui.Open(m);
            return true;
        }

        // ảnh chỉ định trong events.json; không có (hoặc thiếu file) thì dùng def
        static string Pic(Dictionary<string, object> d, string key, string def)
        {
            string p = MiniJson.S(d, key);
            return p != null && Art.Has("people/portraits/portrait-" + p) ? "people/portraits/portrait-" + p : def;
        }
        static string Sad(string face) => Art.Has(face + "-sad") ? face + "-sad" : face;

        string Face(Dictionary<string, object> e, string key, Order o)
        {
            var dl = MiniJson.L(e, key);
            if (dl != null) foreach (var x in dl) { string who = NpcName(MiniJson.S(x, "speaker"), o); if (who != "") return Data.FaceOf(who); }
            return Data.FaceOf("");
        }

        // ---------- gà sổng ----------
        const float ESCAPE = .15f, ESCAPE_REST = 6; // tỉ lệ mỗi lần xóc, giây yên tâm sau khi cột lại
        const int CHICKEN_PRICE = 500000;
        float escapeCd;

        // Player gọi khi cán ổ gà hoặc phanh gấp.
        public void Jolt()
        {
            var g = G;
            if (escapeCd > 0 || g.ui.modal != null || g.ui.minigame != null) return;
            var o = g.orders.active.Find(x => x.stage == Order.DELIVER && x.story != null && byId.TryGetValue(x.story, out var e) && MiniJson.S(MiniJson.D(e, "cargo"), "special") == "escape");
            if (o == null || Random.value >= ESCAPE) return;
            escapeCd = ESCAPE_REST;
            g.P.sp = 0;
            Sfx.Play("cluck");
            var m = new Modal { title = Lang.T("Gà xổng rồi!"), portrait = Data.FaceOf("") };
            m.lines.Add(("", Lang.T("Xe xóc một cái, dây bung. Con gà đá của chú Năm nhảy xuống đường, chạy tọt vô sân chợ.")));
            m.buttons.Add(Lang.T("Bắt nó lại!"));
            m.cb = _ => g.ui.minigame = new CatchChicken(w =>
            {
                g.ui.minigame = null;
                var r = new Modal { title = w ? Lang.T("Bắt được gà") : Lang.T("Mất gà"), portrait = Data.FaceOf(Lang.T("Chú Năm")) + (w ? "" : "-sad") };
                if (w) r.lines.Add(("", Lang.T("Con gà lại nằm gọn sau xe, dây cột hai vòng. Chạy tiếp thôi.")));
                else
                {
                    r.lines.Add((Lang.T("Chú Năm"), Lang.T("Trời đất ơi con gà của tôi! Đã dặn cột kỹ rồi mà!")));
                    r.lines.Add(("", Lang.T("Bạn phải đền ") + Data.K(CHICKEN_PRICE) + "."));
                }
                r.buttons.Add(Lang.T("Tiếp tục"));
                r.cb = __ =>
                {
                    if (w) return;
                    rel["chu_nam_ga"] = (rel.TryGetValue("chu_nam_ga", out int v) ? v : 0) - 10;
                    flags.Remove("dang_cho_ga");
                    g.orders.Finish(o, new EvRes { money = -CHICKEN_PRICE, cancel = true });
                };
                g.ui.Open(r);
            });
            g.ui.Open(m);
        }

        void Run(Dictionary<string, object> e, Order o)
        {
            var g = G;
            string id = Id(e);
            if (MiniJson.B(MiniJson.D(e, "trigger"), "once")) done.Add(id);
            lastDay[id] = g.day;

            var m = new Modal { title = Clean(MiniJson.S(e, "title")) };
            string face = "";
            var dl = MiniJson.L(e, "dialogue");
            if (dl != null)
                foreach (var x in dl)
                {
                    string who = NpcName(MiniJson.S(x, "speaker"), o);
                    if (face == "" && who != "") face = who;
                    m.lines.Add((who, Clean(MiniJson.S(x, "text"))));
                }
            else if (o != null) m.lines.Add(("", Lang.T("Bạn tới nơi giao đơn của ") + o.name + "."));
            string own = Data.FaceOf(face);
            m.portrait = Pic(e, "portrait", own);
            if (MiniJson.B(e, "chat")) m.tag = Lang.T("nhắn tin");

            var chs = new List<Dictionary<string, object>>();
            foreach (var c in MiniJson.L(e, "choices"))
            {
                var ch = c as Dictionary<string, object>;
                var rq = MiniJson.D(ch, "requires");
                if (rq != null && g.money < MiniJson.N(rq, "money_min", 0)) continue;
                chs.Add(ch);
            }
            if (chs.Count == 0) chs.Add(MiniJson.L(e, "choices")[0] as Dictionary<string, object>);
            for (int i = 0; i < chs.Count; i++) m.buttons.Add((i + 1) + ". " + Clean(MiniJson.S(chs[i], "text")));
            var acc = new EvRes();
            m.cb = k => Choose(e, o, chs[k], own, m.title, acc);
            g.ui.Open(m);
        }

        void Choose(Dictionary<string, object> e, Order o, Dictionary<string, object> ch, string face, string title, EvRes acc)
        {
            var g = G;
            if (o != null && o.pending == null && MiniJson.S(ch, "resolve_at") == "dropoff")
            {
                o.pending = ch; // chọn xong cứ chở đi, tới nơi mới biết kết quả
                o.acc = acc;
                return;
            }
            string mg = MiniJson.S(ch, "minigame");
            if (mg == "teach_grandma_phone")
            {
                GrandmaPhone gp = null;
                gp = new GrandmaPhone(w =>
                {
                    g.ui.minigame = null;
                    if (gp.Helped)
                    {
                        // bấm giùm thì bà chưa biết làm: 5 ngày sau lại đặt đơn nhờ, không có tiền ship
                        sched.Add(new Sched { ev = Id(e), day = g.day + 5 });
                        freeNext.Add(Id(e));
                    }
                    Resolve(e, o, ch, face, title, acc, w, gp.Helped ? Lang.T("(Bạn bấm giùm) ") : "");
                });
                g.ui.minigame = gp;
                return;
            }
            if (mg == "stealth_photo")
            {
                g.ui.minigame = new StealthPhoto(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "persuade_dialogue")
            {
                g.ui.minigame = new Persuade(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "stair_climb")
            {
                g.ui.minigame = new StairClimb(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "crowd_weave")
            {
                g.ui.minigame = new CrowdWeave(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "street_sell")
            {
                g.ui.minigame = new StreetSell(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "chase_escape")
            {
                g.ui.minigame = new ChaseEscape(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); }, MiniJson.S(ch, "chaser", Lang.T("Anh Tuấn")));
                return;
            }
            if (mg == "poem_rhythm")
            {
                g.ui.minigame = new PoemRhythm(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            if (mg == "dance_trend")
            {
                g.ui.minigame = new DanceTrend(w => { g.ui.minigame = null; Resolve(e, o, ch, face, title, acc, w, ""); });
                return;
            }
            bool? win = null;
            string pre = "";
            if (mg != null) // minigame chưa làm: tính may rủi
            {
                win = Random.value < .55f;
                pre = (win.Value ? Lang.T("(Thành công) ") : Lang.T("(Thất bại) "));
            }
            Resolve(e, o, ch, face, title, acc, win, pre);
        }

        void Resolve(Dictionary<string, object> e, Order o, Dictionary<string, object> ch, string face, string title, EvRes acc, bool? win, string pre)
        {
            var g = G;
            // chọn kết quả
            Dictionary<string, object> oc = ch;
            var ocs = MiniJson.L(ch, "outcomes");
            if (ocs != null)
            {
                var pool = new List<Dictionary<string, object>>();
                foreach (var x in ocs)
                {
                    var d = x as Dictionary<string, object>;
                    string cond = MiniJson.S(d, "condition");
                    if (Cond(cond, win, o)) pool.Add(d);
                }
                if (pool.Count == 0) pool.Add(ocs[0] as Dictionary<string, object>);
                double tot = 0;
                foreach (var d in pool) tot += MiniJson.N(d, "chance", 1);
                double r = Random.value * tot;
                oc = pool[pool.Count - 1];
                foreach (var d in pool) { r -= MiniJson.N(d, "chance", 1); if (r <= 0) { oc = d; break; } }
            }
            face = Pic(oc, "portrait", face);
            string txt = pre + Clean(MiniJson.S(oc, "text"));
            txt += Apply(oc, acc, o);
            string nmg = MiniJson.S(oc, "next_minigame");
            if (nmg == "chase_escape")
            {
                // kết quả kéo theo màn rượt đuổi: báo tin trước, chạy xong mới chốt
                var mc = new Modal { title = title, portrait = Sad(face) };
                mc.lines.Add(("", txt));
                mc.buttons.Add(Lang.T("Chạy!"));
                mc.cb = _ => g.ui.minigame = new ChaseEscape(w =>
                {
                    g.ui.minigame = null;
                    string end;
                    if (w) end = Lang.T("Bạn lách qua mấy con hẻm, cắt đuôi được.");
                    else { acc.money -= 120000; end = Lang.T("Bị đuổi kịp. Xe bị đạp ngã, sửa hết 120.000đ."); }
                    Final(o, face, title, acc, txt + " " + end);
                }, MiniJson.S(oc, "chaser", Lang.T("Anh Tuấn")));
                g.ui.Open(mc);
                return;
            }
            if (nmg != null) txt += Lang.T(" (Màn chơi phụ sẽ có ở bản sau.)");

            var fu = MiniJson.L(oc, "follow_up_choices");
            if (fu != null && fu.Count > 0)
            {
                var m2 = new Modal { title = title, portrait = face };
                if (txt != "") m2.lines.Add(("", txt));
                for (int i = 0; i < fu.Count; i++) m2.buttons.Add((i + 1) + ". " + Clean(MiniJson.S(fu[i], "text")));
                m2.cb = k => Choose(e, o, fu[k] as Dictionary<string, object>, face, title, acc);
                g.ui.Open(m2);
                return;
            }

            Final(o, face, title, acc, txt, MiniJson.B(oc, "continue_delivery"), MiniJson.Has(oc, "portrait"));
        }

        void Final(Order o, string face, string title, EvRes acc, string txt, bool go = false, bool exact = false)
        {
            var g = G;
            // tốn tiền hay mất đơn mà được lòng người ta thì không phải mặt buồn
            bool glad = acc.stars >= 4 || acc.soul > 0 || acc.rep > 0;
            bool bad = (acc.stars > 0 && acc.stars <= 2) || acc.rep < 0 || acc.soul < 0 || (acc.cancel || acc.money < 0) && !glad;
            var m = new Modal { title = title, portrait = bad && !exact ? Sad(face) : face };
            m.lines.Add(("", txt == "" ? "..." : txt));
            m.buttons.Add(Lang.T("Tiếp tục"));
            m.cb = _ =>
            {
                if (o != null && go) { o.acc = acc; o.evDone = true; }
                else if (o != null) g.orders.Finish(o, acc);
                else ApplyFree(acc);
            };
            g.ui.Open(m);
        }

        // outcomes[].condition: theo minigame, theo hàng còn nguyên hay nát, theo đúng giờ hay trễ
        static bool Cond(string cond, bool? win, Order o)
        {
            switch (cond)
            {
                case null: return true;
                case "cargo_ok": return o == null || o.cond >= CARGO_OK;
                case "cargo_bad": return o != null && o.cond < CARGO_OK;
                case "on_time": return o == null || o.t >= 0;
                case "late": return o != null && o.t < 0;
                default: return win == null || (cond == "success") == win.Value;
            }
        }
        const float CARGO_OK = 60;

        // Cộng effects vào acc (áp dụng lúc đóng hộp thoại); flag, quan hệ, lịch hẹn ghi ngay. Trả về chữ ghi chú thêm.
        string Apply(Dictionary<string, object> oc, EvRes acc, Order o)
        {
            var g = G;
            string note = "";
            var ef = MiniJson.D(oc, "effects");
            if (ef != null)
            {
                acc.money += (int)MiniJson.N(ef, "money");
                acc.soul += (int)MiniJson.N(ef, "conscience");
                acc.rep += (int)MiniJson.N(ef, "reputation");
                acc.fuel += (float)MiniJson.N(ef, "fuel");
                if (MiniJson.Has(ef, "rating"))
                {
                    int r = (int)MiniJson.N(ef, "rating");
                    if (r <= 0) acc.cancel = true; else acc.stars = Mathf.Clamp(r, 1, 5);
                }
                double t = MiniJson.N(ef, "time");
                if (t != 0)
                {
                    // giây trong game -> giây thật: một ngày 16 tiếng = DAY_LEN giây
                    float real = (float)t * Game.DAY_LEN / (16 * 3600f);
                    g.dayT = Mathf.Min(Game.DAY_LEN - 1, g.dayT + real);
                    foreach (var a in g.orders.active) if (a != o) a.t -= real;
                    acc.time += real;
                    note += Lang.T(" (Mất ") + Mathf.RoundToInt((float)t / 60) + Lang.T(" phút.)");
                }
                int hp = (int)MiniJson.N(ef, "bike_hp");
                if (hp < 0) { int cost = -hp * 3000; acc.money -= cost; note += Lang.T(" Sửa xe hết ") + Data.K(cost) + "."; }
                if (MiniJson.D(ef, "relationship") is Dictionary<string, object> rl)
                    foreach (var kv in rl)
                        rel[kv.Key] = (rel.TryGetValue(kv.Key, out int v) ? v : 0) + (int)(double)kv.Value;
            }
            var sf = MiniJson.L(oc, "set_flags");
            if (sf != null) foreach (var f in sf) flags.Add((string)f);
            var cf = MiniJson.L(oc, "clear_flags");
            if (cf != null) foreach (var f in cf) flags.Remove((string)f);
            var sc = MiniJson.L(oc, "schedule");
            if (sc != null)
                foreach (var x in sc)
                    sched.Add(new Sched { ev = MiniJson.S(x, "event"), day = g.day + (int)MiniJson.N(x, "delay_days") });
            return note;
        }

        // Sự kiện không gắn đơn: áp dụng thẳng vào chỉ số.
        static void ApplyFree(EvRes e)
        {
            var g = G;
            if (e.money != 0) { g.money += e.money; if (e.money > 0) g.dayS.earn += e.money; }
            if (e.soul != 0) g.soul = Mathf.Clamp(g.soul + e.soul, 0, 100);
            if (e.rep != 0) g.rep = Mathf.Clamp(g.rep + e.rep, 0, 100);
            if (e.fuel != 0) g.P.fuel = Mathf.Clamp(g.P.fuel + e.fuel, 0, 100);
            if (e.money != 0) g.ui.Float(g.P.x, g.P.y - 26, (e.money > 0 ? "+" : "") + Data.K(e.money), e.money > 0 ? Pal.WallY : Pal.RedLight);
        }

        // ---------- lưu ----------
        public void Export(SaveData s)
        {
            s.flags = new List<string>(flags);
            s.done = new List<string>(done);
            s.rel = new List<string>(); foreach (var kv in rel) s.rel.Add(kv.Key + "=" + kv.Value);
            s.lastDay = new List<string>(); foreach (var kv in lastDay) s.lastDay.Add(kv.Key + "=" + kv.Value);
            s.sched = new List<string>(); foreach (var x in sched) s.sched.Add(x.ev + "@" + x.day);
            s.free = new List<string>(freeNext);
        }

        public void Import(SaveData s)
        {
            flags.Clear(); done.Clear(); rel.Clear(); lastDay.Clear(); sched.Clear(); freeNext.Clear();
            if (s.free != null) foreach (var f in s.free) freeNext.Add(f);
            if (s.flags != null) foreach (var f in s.flags) flags.Add(f);
            if (s.done != null) foreach (var f in s.done) done.Add(f);
            void KV(List<string> l, Dictionary<string, int> d)
            {
                if (l == null) return;
                foreach (var x in l) { int i = x.LastIndexOf('='); if (i > 0 && int.TryParse(x.Substring(i + 1), out int v)) d[x.Substring(0, i)] = v; }
            }
            KV(s.rel, rel);
            KV(s.lastDay, lastDay);
            if (s.sched != null)
                foreach (var x in s.sched)
                {
                    int i = x.LastIndexOf('@');
                    if (i > 0 && int.TryParse(x.Substring(i + 1), out int d)) sched.Add(new Sched { ev = x.Substring(0, i), day = d });
                }
        }
    }
}
