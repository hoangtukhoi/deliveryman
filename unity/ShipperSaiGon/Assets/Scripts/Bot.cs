#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Máy tự chơi để bắt lỗi và đo con số: AnhShipper.exe -bot <số ngày> <file nhật ký> [-seed n] [-save bản_lưu.json] [-fuzz] [-from ngày]
// Chạy tua nhanh, không vẽ, không đụng bản lưu thật (dùng chung cờ Shot.On). Xe dời thẳng tới đích theo tốc độ người thường chạy.
// Mặc định: chăm giao đơn, mỗi ngày ghé 1-3 nơi. -fuzz: vào mọi nơi, bấm loạn phím trong bảng và minigame.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class Bot
    {
        public static bool On { get; private set; }
        const float DT = 1 / 30f, SPEED = 74; // px mỗi giây, đã trừ hao đèn đỏ
        static int days, stuck, uiSteps, steps, visits, errors, startDay, from;
        static string file, savePath;
        static bool fuzz;
        static float now;
        static Stop goal;
        static readonly HashSet<K> held = new HashSet<K>(), last = new HashSet<K>();
        static readonly StringBuilder log = new StringBuilder();
        static readonly Dictionary<string, int> seen = new Dictionary<string, int>();
        static string lastUi = "";
        static int lastDay = -1, money0;

        public static float Dt => DT;
        public static float Now => now;
        public static bool Held(K k) => held.Contains(k);
        public static bool Down(K k) => held.Contains(k) && !last.Contains(k);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-bot");
            On = i >= 0 && i + 2 < a.Length;
            if (!On) return;
            days = int.Parse(a[i + 1]); file = a[i + 2];
            int k = Array.IndexOf(a, "-seed"); Random.InitState(k >= 0 ? int.Parse(a[k + 1]) : 1);
            k = Array.IndexOf(a, "-save"); savePath = k >= 0 ? a[k + 1] : null;
            k = Array.IndexOf(a, "-from"); from = k >= 0 ? int.Parse(a[k + 1]) : 0;
            fuzz = Array.IndexOf(a, "-fuzz") >= 0;
            Application.runInBackground = true;
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                errors++;
                if (errors < 40) Log("LỖI " + msg + " | " + lastUi + "\n" + st);
            };
        }

        // bản giờ thật: chơi một phiên rồi tắt máy vài tiếng, mở lại bằng đúng bản lưu vừa ghi
        static float sessEnd = -1; static int sess; static float saidT;
        public static void Heard(string s) { if (sess <= 2) Log((now / 60).ToString("0.0", CultureInfo.InvariantCulture) + "ph  " + s); }
        static bool Session(Game g)
        {
            if (!RealTime.On) return false;
            if (sessEnd < 0) sessEnd = now + 60 * Random.Range(20f, 45f);
            if (now < sessEnd || g.ui.modal != null || g.ui.minigame != null || g.river != null || g.orders.active.Count > 0) return false;
            if (g.home == null) { if (Maps.cur != Maps.homeMap) g.SwitchMap(Maps.homeMap, 0); g.EnterHome(); return true; }
            sess++; sessEnd = now + 60 * Random.Range(20f, 45f);
            string a = Json(g); float h = sess % 9 == 8 ? 70 : Random.Range(2f, 14f);
            RealTime.offsetH += h; RealTime.botAway = h;
            g.StartContinue(JsonUtility.FromJson<SaveData>(a));
            RealTime.botAway = -1;
            var bo = g.ui.minigame as AwayBoard;
            Log("PHIÊN " + sess + " vắng " + h.ToString("0.0", CultureInfo.InvariantCulture) + "h, ngày thật " + RealTime.RDay + ", khách " + (Guests.Now?.key ?? "-") + ", đã quen " + Guests.Met + "/" + Guests.Visits + " lượt, bảng " + (bo != null ? "có" : "không") + ", quen phố " + Quen.Count + "/" + Quen.All.Length + ", xóm " + Xom.DoneCount + "/25, tiền " + g.money / 1000 + "k, cấp " + Level.lv + ", đồ " + Town.furn.Count + ", hộp thư " + PhoneUI.inbox.Count);
            return true;
        }
        // có tiền dư thì góp xóm như người chơi rảnh rỗi
        static void GiveXom(Game g)
        {
            if (!Xom.On(g) || g.money < 1500000 || Random.value > .3f) return;
            foreach (var p in Xom.All) if (Xom.State(Maps.homeMap, p) == 0) { Xom.Give(g, Maps.homeMap, p, 200000); return; }
        }

        static void Log(string s) => log.Append(Game.I != null ? "[" + Game.I.day + " " + Game.I.Hhmm() + " m" + Maps.cur + "] " : "").Append(s).Append('\n');
        static void Count(string k) { seen.TryGetValue(k, out int n); seen[k] = n + 1; }
        static string Json(Game g) => JsonUtility.ToJson(Save.Make(g));

        public static void Begin(Game g)
        {
            AudioListener.volume = 0;
            if (savePath != null)
            {
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
                g.StartContinue(s);
                Log("nạp bản lưu: ngày " + g.day + " tiền " + g.money + " cấp " + Level.lv + "/" + Level.xp + " hạn trọ " + Rent.Due + " đồ " + string.Join(",", Town.furn) + "\n" + Json(g));
            }
            else g.StartNew();
            if (from > 0) g.day = from;
            quen = Array.IndexOf(Environment.GetCommandLineArgs(), "-quen") >= 0; if (quen) foreach (var f in Friends.All) { Life.Set("fr:" + f.key, 1); g.story.rel[f.key] = 60; } // quen sẵn 3 tim: vô được nhà người ta (Nha.cs)
            startDay = g.day; money0 = g.money;
        }

        // một nhịp; Game.Update gọi nhiều lần mỗi khung. Trả về false khi xong.
        public static bool Step(Game g)
        {
            now += DT; steps++;
            last.Clear(); foreach (var k in held) last.Add(k);
            held.Clear();
            if (g.day != lastDay) NewDay(g);
            if (g.day - startDay >= days || errors > 200) { Quit(g); return false; }
            if (g.ui.modal != null) { DoModal(g); return true; }
            if (g.ui.minigame != null) { DoGame(g); return true; }
            uiSteps = 0;
            if (Session(g)) return true;
            if (g.home != null) { DoHome(g); return true; }
            if (g.river != null) { if (fuzz) { Keys(); if (Random.value < .0008f) g.LeaveRiver(); } else g.LeaveRiver(); return true; }
            Street(g);
            return true;
        }

        static readonly K[] pool = { K.Up, K.Down, K.Left, K.Right, K.Brake, K.Enter, K.E, K.N1, K.N2, K.N3 };
        static void Keys() { if (Random.value < .35f) held.Add(pool[Random.Range(0, pool.Length)]); if (Random.value < .5f) foreach (var k in last) if ((int)k < 4) held.Add(k); }

        static void DoModal(Game g)
        {
            var m = g.ui.modal;
            lastUi = "modal " + m.title;
            if (uiSteps++ < 2) return;
            uiSteps = 0;
            Count(m.title);
            int n = m.buttons.Count == 0 ? 0 : Random.Range(0, m.buttons.Count);
            if (m.title != null && m.title.StartsWith(Lang.T("Hết ngày "))) n = 0;
            if (m.title == Lang.T("Chúc ngủ ngon")) n = 1; // đừng tắt game thiệt
            if (m.buttons.Count > 1 && m.buttons[m.buttons.Count - 1].EndsWith(Lang.T("2. Về menu chính"))) n = 0; // màn kết tháng đầu: chơi tiếp
            g.ui.modal = null;
            m.cb?.Invoke(n);
        }

        static void DoGame(Game g)
        {
            var m = g.ui.minigame;
            string id = m.GetType().Name;
            if (uiSteps == 0) { Count(id); lastUi = id; }
            uiSteps++;
            bool shop = m is GridShop || m is ShopScreen || m is BlindBox || m is FriendsScreen || m is MenuScreen || m is XomScreen;
            if (shop && (!fuzz && uiSteps > 3 || uiSteps > 60)) { g.ui.minigame = null; uiSteps = 0; return; }
            if (m is NhaScene nha && uiSteps > 30 * 20) { Count("về từ nhà " + nha.House); nha.TestLeave(); uiSteps = 0; return; } // ngồi chơi nhà hàng xóm hai mươi giây rồi về
            if (uiSteps > 30 * 240) { Log("KẸT minigame " + id); g.ui.minigame = null; uiSteps = 0; return; }
            if (!shop || fuzz) Keys();
            int d = Inp.DigitDown();
            if (d != -1) m.Key(d);
            if (g.ui.minigame == m && Inp.Down(K.Enter)) m.Key(-1);
            if (g.ui.minigame == m && Inp.Down(K.Brake)) m.Key(-2);
            if (g.ui.minigame == m) m.Draw(g.ui, DT);
        }

        static float homeT, homeNext;
        static void DoHome(Game g)
        {
            if (RealTime.On)
            {
                if (homeT == 0) { homeT = now + Random.Range(5f, 25f); if (Random.value < .3f && !g.home.Lying) { Count("nằm giường"); g.Sleep(false); return; } } // ngồi trong phòng chút rồi mới đi, lâu lâu nằm một giấc
                if (Guests.Now != null && !Guests.Talked) { Count("mời khách"); Guests.Talk(g); return; }
                if (now < homeT) return;
                homeT = 0; if (Needs.full < 55) Feed(g); if (Needs.hp < 30) Needs.Heal(40); GiveXom(g); g.LeaveHome(); homeNext = now + 60 * Random.Range(6f, 14f); return;
            }
            if (g.Hour >= 21 || Needs.hp < 15) { if (Needs.full < 55) Feed(g); g.Sleep(false); return; }
            if (fuzz && Random.value < .99f) { Keys(); return; }
            g.LeaveHome();
        }

        static void Feed(Game g) { int c = 35000; if (g.money < c) c = 5000; g.money -= c; g.dayS.food += c; Needs.Eat(c > 5000 ? 45 : 20, 3); }

        static void Street(Game g)
        {
            var P = g.P;
            P.hitCd = 9; P.hold = 0;
            if (Needs.full < 25) Feed(g);
            if (P.fuel < 15) { int c = Mathf.Min(g.money, 60000); P.fuel = Mathf.Min(100, P.fuel + c / 800f + 5); g.money -= c; g.dayS.fuel += c; }
            if (!P.onFoot && P.Crashing) return;
            if (P.onFoot) { P.ParkMount(); return; }
            var o = g.orders;
            if (o.active.Count > 0)
            {
                Order best = null; float bd = 1e9f;
                foreach (var x in o.active) { float d = Vector2.Distance(x.Target, new Vector2(P.x, P.y)); if (d < bd) { bd = d; best = x; } }
                if (o.active.Count < 2 && best.stage == Order.PICKUP && o.offers.Count > 0 && Random.value < .02f) o.Accept(Random.Range(0, o.offers.Count));
                Go(g, best.Target, best.id + best.stage * 100000);
                if (best.Carried && Random.value < .0009f) o.Damage("brake", 12);
                return;
            }
            if (RealTime.On ? now > homeNext && homeNext > 0 || Needs.hp < 15 : g.Hour >= 21.6f || Needs.hp < 15)
            {
                if (Maps.cur != Maps.homeMap) { g.SwitchMap(Maps.homeMap, 0); return; }
                g.EnterHome(); return;
            }
            if (goal == null && visits > 0 && Food.stops.Count > 0 && Random.value < .004f)
            {
                visits--;
                var l = Food.stops.FindAll(s => s.kind != "home" && s.kind != "gas" && (fuzz || s.kind == "friend" || s.kind == "spot" || s.kind == "fest" || s.kind == "fair"));
                if (l.Count > 0) goal = l[Random.Range(0, l.Count)];
            }
            if (goal != null)
            {
                if (!Food.stops.Contains(goal)) { goal = null; return; }
                if (Vector2.Distance(goal.pos, new Vector2(P.x, P.y)) < 20)
                {
                    var s = goal; goal = null; stuck = 0; P.sp = P.vx = P.vy = 0;
                    lastUi = "ghé " + s.kind + " " + (s.id ?? s.place?.id); Count(lastUi);
                    if (s.kind == "friend") Bribe(g);
                    Food.Enter(g, s);
                }
                else Go(g, goal.pos, 1);
                return;
            }
            if (MailRun.On) { Go(g, MailRun.Target, 2); return; }
            if (quen && RealTime.On && nhaN < 4 && Random.value < .003f) { nhaN++; NhaScene.Open(g, nhaKeys[Random.Range(0, nhaKeys.Length)]); return; } // -quen: hay ghé nhà người ta chơi, khỏi phải chạy tới cửa
            // ngày có hội chợ: 17h ra thị trấn chơi tới 20h30
            bool fair = Fair.Day(g.day) && g.Hour >= 17 && g.Hour < 20.5f && Maps.Open(Maps.TOWN);
            if (fair && !Maps.Cur.town && fairDay != g.day) { fairDay = g.day; visits = 14; g.SwitchMap(Maps.TOWN, 1); goal = null; return; }
            if (fair && Maps.Cur.town && visits > 0 && Random.value < .999f) return;
            if (Maps.Cur.NoOrders || Random.value < .0004f && visits > 0)
            {
                int to = Maps.Cur.NoOrders ? Maps.homeMap : Random.Range(0, Maps.All.Length);
                if (to != Maps.cur && Maps.Open(to) && !Maps.All[to].Remote && !MailRun.On) { g.SwitchMap(to, 1); goal = null; return; }
            }
            if (o.offers.Count > 0 && Random.value < .05f) { o.Accept(Random.Range(0, o.offers.Count)); stuck = 0; }
        }

        // người chơi bình thường có nấu ăn đem tặng: cho máy sẵn một món
        static void Bribe(Game g)
        {
            if (Random.value < .5f && Kitchen.dishes.Count < 2) { Kitchen.dishes.Add(new Dish { rid = "trung-chien", q = 1, n = 1, day = g.day }); g.money -= 15000; }
        }

        static bool quen; static int nhaN; static readonly string[] nhaKeys = { "ba_tu", "be_na", "lan_nguoi_yeu", "chu_nam_ga", "chi_mai_chung_cu", "tu_rau" };
        static int goKey, fairDay = -1;
        static Vector2 at;
        static void Go(Game g, Vector2 to, int key)
        {
            var P = g.P;
            if (key != goKey) { goKey = key; stuck = 0; }
            if (++stuck > 30 * 200) { Log("KẸT đường tới " + to + " đơn " + (g.orders.active.Count > 0 ? g.orders.active[0].Label + "/" + g.orders.active[0].stage : "-") + " lastUi " + lastUi); stuck = 0; g.orders.active.Clear(); MailRun.Stop(); return; }
            if (Vector2.Distance(at, new Vector2(P.x, P.y)) > 80) at = new Vector2(P.x, P.y); // vừa qua map, ra khỏi nhà
            P.x = at.x; P.y = at.y; // đi xuyên nhà cho gọn: bỏ qua việc va chạm đẩy xe ra
            float dx = to.x - P.x, dy = to.y - P.y, s = SPEED * (1 + .08f * Upgrades.lv[0]) * DT;
            P.sp = P.vx = P.vy = 0;
            if (Mathf.Abs(dx) > 1) P.x += Mathf.Clamp(dx, -s, s);
            else if (Mathf.Abs(dy) > 1) P.y += Mathf.Clamp(dy, -s, s);
            at = new Vector2(P.x, P.y);
            if (Mathf.Abs(dx) + Mathf.Abs(dy) > 4) P.fuel = Mathf.Max(0, P.fuel - DT * .22f);
        }

        static void NewDay(Game g)
        {
            lastDay = g.day;
            visits = fuzz ? 12 : Random.Range(1, 4); nhaN = 0;
            goal = null;
            var h = new StringBuilder();
            foreach (var f in Friends.All) h.Append(f.Hearts);
            Log("NGÀY " + g.day + " tiền " + g.money / 1000 + "k nợ " + g.loan / 1000 + "k cấp " + Level.lv + "/" + Level.xp + " tim " + h + " giao " + Life.N("del") + " tiếng " + g.rep + " tâm " + g.soul + " trọ " + Rent.Due + (Rent.Cut ? " CÚP" : "") + " chuyện " + g.story.done.Count + " vé " + Life.N("ve") + "/" + Life.N("ve_all") + " lỗi " + errors);
            // lưu rồi nạp lại phải ra y như cũ
            if (g.home != null && g.ui.modal == null && g.day % 5 == 0)
            {
                string a = Json(g);
                Save.Apply(g, JsonUtility.FromJson<SaveData>(a));
                string b = Json(g);
                if (a != b) Log("LỆCH BẢN LƯU\n" + a + "\n" + b);
            }
            // mua nâng cấp khi dư tiền như người chơi thường
            if (!fuzz) for (int i = 0; i < Upgrades.Defs.Count; i++) { int lv = Upgrades.lv[i]; if (lv < Upgrades.Defs[i].price.Length && g.money > Upgrades.Defs[i].price[lv] + 900000) { g.money -= Upgrades.Defs[i].price[lv]; Upgrades.lv[i]++; break; } }
            Flush();
        }

        static void Flush() => File.WriteAllText(file, log.ToString());

        static void Quit(Game g)
        {
            log.Append("XONG lỗi=" + errors + " nhịp=" + steps + " giây=" + Time.realtimeSinceStartup.ToString("0", CultureInfo.InvariantCulture) + "\n");
            var l = new List<string>(seen.Keys); l.Sort();
            foreach (var k in l) log.Append(seen[k] + "\t" + k + "\n");
            Flush();
            On = false;
            Application.Quit();
        }
    }
}

#endif
