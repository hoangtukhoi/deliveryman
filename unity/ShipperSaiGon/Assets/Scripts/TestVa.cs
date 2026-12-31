#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra mấy việc bản thường làm ở bảng hết ngày mà bản giờ thật từng bỏ sót (dò vé số, âm tiền mượn chị Hai, màn kết tháng, sáng ngủ lều), cùng bộ đọc JSON với cách làm tròn tiền.
// -shot selftest10, hoặc selftest10-<phần>; thêm -thuong thì thử đường của bản thường. Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class TestVa
    {
        static int bad, all;
        static void Ok(string n, bool b, string more = "") { all++; if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        static void Fresh(Game g)
        {
            if (g.home != null) g.LeaveHome();
            Life.Import(null); Town.furn.Clear(); Clear(g); PhoneUI.inbox.Clear(); g.orders.active.Clear(); g.orders.offers.Clear(); Array.Clear(Upgrades.lv, 0, Upgrades.lv.Length);
            g.money = 1000000; g.loan = 0; g.rep = 50; g.soul = 50; Life.Set("rent_city", 1); Life.Set("v20", 1); Life.Set("v21", 1); Rent.Due = g.day + 20; Bag.n[Vs] = 0; g.ui.phoneOpen = false;
        }
        static int Vs => Bag.Find("lotto");
        static int Mail(string from) { int n = 0; foreach (var m in PhoneUI.inbox) if (m.from == from) n++; return n; }
        static string Head(Game g) => g.ui.modal == null ? "" : g.ui.modal.title;
        static void Click(Game g, int i) { var m = g.ui.modal; g.ui.modal = null; m?.cb?.Invoke(i); }
        /// <summary>nhảy tới giờ phố h kế tiếp, giữ game mở (như đang chơi tới giờ đó)</summary>
        static void To(Game g, float h) { RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .005; g.SkipGap(); g.TestSleep(0); }
        static void Tick(Game g) { g.SkipGap(); g.TestSleep(0); }
        /// <summary>giao một đơn thường, trả về tiền vừa kiếm được</summary>
        static int Deliver(Game g)
        {
            Order o = null; for (int i = 0; i < 200 && (o == null || o.story != null); i++) o = g.orders.NewOffer();
            int e = g.dayS.earn; g.orders.active.Add(o); g.orders.Finish(o); g.orders.active.Clear(); return g.dayS.earn - e;
        }

        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f); double keep = RealTime.offsetH; int day = g.day;
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { Fresh(g); a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } if (RealTime.On) { RealTime.offsetH = keep; g.day = day; g.SkipGap(); } Clear(g); }
            Part("so", "lam tron tien", Money); Part("json", "doc json", Json); Part("tile", "ti le ve so", Odds);
            if (RealTime.On) { Part("ve", "ve so", () => Lotto(g)); Part("no", "am tien", () => Red(g)); Part("ket", "man ket", () => Month(g)); Part("leu", "ngu leu", () => Tent(g)); }
            else Part("thuong", "bang het ngay ban thuong", () => Old(g));
            Debug.Log("TEST XONG va " + part + " hong=" + bad + " tong=" + all);
        }

        // ---------- chụp hình: -shot va-no | va-ket[-<tháng>] | va-ve | va-may | va-lich ----------
        public static void Scene(Game g, string s)
        {
            var p = s.Split('-'); Fresh(g); Shot.At(g, RealTime.Hour); g.day = RealTime.Day; Rent.Due = g.day + 20; g.mapTitleT = 0; Town.furn.Add("giuong"); g.EnterHome(); Clear(g); g.fade = 0;
            switch (p[1])
            {
                case "no": g.money = -120000; Tick(g); Upgrades.lv[0] = 1; Clear(g); g.ui.Open(Debt.Rescue(g, () => { })); break;
                case "ket": int m = p.Length > 2 ? int.Parse(p[2]) : 1; if (m > 1) { g.money = 9000000; g.rep = 90; Life.Set("kt:normal", 1); } Life.Set("ngaycong", 30 * m); Tick(g); break;
                case "ve": Bag.n[Vs] = 5; Bag.Use(g, Vs); GridShop.OpenBag(g); break;
                case "may": Bag.LottoTick(g); Bag.n[Vs] = 5; g.ui.phoneOpen = true; PhoneUI.app = PhoneUI.TODAY; break;
                case "lich": Life.Set("ngaycong", 12); Rent.Calendar(g); break;
            }
        }

        static void Money()
        {
            string s = ""; foreach (var (v, k) in new[] { (0, "0k"), (499, "0k"), (500, "1k"), (1499, "1k"), (1500, "2k"), (2500, "3k"), (12500, "13k"), (25000, "25k"), (-400, "0k"), (-500, "-1k"), (-2500, "-3k"), (-120000, "-120k"), (2000000, "2000k") }) if (Data.K(v) != k) s += v + "=" + Data.K(v) + " ";
            Ok("nua ngan thi lam tron len, so am cung vay", s == "", s);
        }

        static void Json()
        {
            string s = "";
            foreach (var t in new[] { null, "", " ", "{", "[", "{\"a\"", "{\"a\":", "{\"a\":1", "{\"a\":1,", "{\"a\" 1}", "{\"a\":1 \"b\":2}", "{a:1}", "[1,2", "[1 2]", "[1,]", "\"abc", "\"a\\u12", "{\"a\":tru}", "{\"a\":}", "{\"a\":1}}", "{\"a\":1} x", "abc" })
                try { if (MiniJson.Parse(t) != null) s += "[" + t + "] "; } catch (Exception e) { s += "[" + t + "] nem " + e.GetType().Name + " "; }
            Ok("chuoi hong thi tra null, khong nem loi", s == "", s);
            var o = MiniJson.Parse("\uFEFF { \"a\" : [ 1 , -2.5e1 , true , false , null , \"x\\n\\\"\\u0041\" ] , \"b\" : { } , \"c\" : [ ] } "); var l = MiniJson.L(o, "a");
            Ok("chuoi dung thi doc du", l != null && l.Count == 6 && (double)l[0] == 1 && (double)l[1] == -25 && (bool)l[2] && !(bool)l[3] && l[4] == null && (string)l[5] == "x\n\"A" && MiniJson.D(o, "b").Count == 0 && MiniJson.L(o, "c").Count == 0);
            int n = 0; string hong = "";
            void One(string ten, string t) { t = t.TrimStart('\uFEFF', ' ', '\r', '\n'); if (t.Length == 0 || t[0] != '{' && t[0] != '[') return; n++; if (MiniJson.Parse(t) == null) hong += ten + " "; }
            var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-artdir");
            if (k >= 0) foreach (var f in System.IO.Directory.GetFiles(a[k + 1], "*.json", System.IO.SearchOption.AllDirectories)) One(System.IO.Path.GetFileName(f), System.IO.File.ReadAllText(f));
            else foreach (var t in Resources.LoadAll<TextAsset>("")) One(t.name, t.text);
            Ok("moi file du lieu trong game deu doc duoc", n > 100 && hong == "", n + " file, hong: " + hong);
        }

        static void Odds()
        {
            double sum = 0; int top = 0, mid = 0, low = 0; const int N = 1000000; for (int i = 0; i < N; i++) { int p = Bag.Prize((i + .5f) / N); sum += p; if (p >= 2000000) top++; else if (p >= 200000) mid++; else if (p > 0) low++; }
            Ok("mot to ve 10k lay lai trung binh 7k", Math.Abs(sum / N - 7000) < 50, (sum / N).ToString("0")); Ok("0,1% hai trieu, 1% hai tram, 15% hai chuc", Math.Abs(top - 1000) < 20 && Math.Abs(mid - 10000) < 20 && Math.Abs(low - 150000) < 20, top + " " + mid + " " + low);
        }

        static void Lotto(Game g)
        {
            string dv = Lang.T("Dò vé số"); To(g, 10); Clear(g); int m0 = g.money;
            Ok("mua 5 ve", Bag.Buy(g, Vs, 5) == null && Bag.Tickets == 5 && g.money == m0 - 50000); Ok("ve thu 6 thi thoi", Bag.Buy(g, Vs) != null && Bag.Tickets == 5);
            Bag.Use(g, Vs); Ok("bam dung thi noi gio xo, khong mat ve", Bag.Tickets == 5 && g.ui.TestToast.Contains(Lang.En ? "4:15" : "16h15"), g.ui.TestToast);
            Ok("lat nua co gi: co nhac gio xo", Soon.List(g, 99).Exists(e => e.text == Lang.T("đài xổ số, dò vé trong túi") && Mathf.Abs(e.min - RealTime.MinutesUntil(16.25f)) < 1));
            To(g, 16); Ok("chua toi gio thi chua do", Bag.Tickets == 5 && Mail(dv) == 0); m0 = g.money; To(g, 16.3f); Ok("16h15 la do het ve", Bag.Tickets == 0 && Mail(dv) == 1 && g.money >= m0, Bag.Tickets + " " + Mail(dv));
            Ok("het nhac gio xo", !Soon.List(g, 99).Exists(e => e.text == Lang.T("đài xổ số, dò vé trong túi"))); Tick(g); Ok("do mot lan thoi", Mail(dv) == 1);
            PhoneUI.inbox.Clear(); Ok("xo xong mua tiep duoc", Bag.Buy(g, Vs, 5) == null && Bag.Tickets == 5); To(g, 23); Ok("ve mua sau gio xo de ngay mai", Bag.Tickets == 5 && Mail(dv) == 0); To(g, 9); Ok("sang ra van con", Bag.Tickets == 5);
            To(g, 17); Ok("chieu hom sau moi do", Bag.Tickets == 0 && Mail(dv) == 1);
            // tắt game qua giờ xổ
            To(g, 10); PhoneUI.inbox.Clear(); Bag.Buy(g, Vs, 3); Test21.Reopen(g, 1); Clear(g); Ok("tat game mot tieng, chua toi gio", Bag.Tickets == 3 && RealTime.Hour < 16, RealTime.Hour.ToString("0.0")); Test21.Reopen(g, 2); Clear(g); Ok("tat game qua gio xo thi mo len do bu", Bag.Tickets == 0 && Mail(dv) == 1, RealTime.Hour.ToString("0.0") + " " + Bag.Tickets);
            // vắng nhiều ngày cũng chỉ dò một lần, vé ai cho lúc đi vắng thì để kỳ sau
            Bag.Buy(g, Vs, 2); PhoneUI.inbox.Clear(); Test21.Reopen(g, 70); Clear(g); Ok("vang ba ngay: do mot lan", Mail(dv) == 1 && Bag.Tickets <= 1, Mail(dv) + " " + Bag.Tickets); Bag.n[Vs] = 0; Bag.Put(g, Vs, 1); Tick(g); Ok("ve moi cho thi chua do lien", Bag.Tickets == 1);
            // bản lưu cũ kẹt 5 vé, chưa có mốc
            Bag.n[Vs] = 5; Life.Del("vs_ky"); PhoneUI.inbox.Clear(); Test21.Reopen(g, .1); Clear(g); Ok("ban luu cu ket 5 ve: mo len la do", Bag.Tickets == 0 && Mail(dv) == 1 && Life.Has("vs_ky"));
            Bag.Buy(g, Vs, 5); PhoneUI.inbox.Clear(); RealTime.offsetH -= 24; Tick(g); Ok("chinh lui dong ho: khong do, khong ket", Bag.Tickets == 5 && Mail(dv) == 0); RealTime.offsetH += 24; Tick(g); Ok("chinh lai thi do nhu thuong", Bag.Tickets == 0);
            int win = 0; for (int i = 0; i < 4000 && win == 0; i++) { Bag.n[Vs] = 5; Life.Del("vs_ky"); m0 = g.money; PhoneUI.inbox.Clear(); Bag.LottoTick(g); win = g.money - m0; } Ok("trung thi cong tien, co tin nhan", win > 0 && Mail(dv) == 1 && PhoneUI.inbox[0].text.Contains(Data.K(win)), win + "");
        }

        static void Red(Game g)
        {
            string no = Lang.T("Âm tiền: "); To(g, 10); g.money = -120000; Tick(g); Ok("ngoai duong thi khong hoi", g.ui.modal == null, Head(g)); g.EnterHome(); Clear(g); Tick(g); Ok("ve phong: hoi chuyen am tien", Head(g).StartsWith(no), Head(g));
            var b = g.ui.modal.buttons; Ok("khong co nut choi lai tu sang, khong noi tra moi ngay", b.Count == 2 && !b.Exists(x => x.Contains(Lang.T(" từ sáng"))) && b[0].Contains(Lang.T(" (mỗi đơn trích 30%)")), string.Join(" | ", b));
            Click(g, 1); Tick(g); Ok("de no: trong ngay khong hoi lai", g.ui.modal == null && g.money == -120000); To(g, 5); if (!Head(g).StartsWith(no)) { Clear(g); Tick(g); } Ok("hom sau hoi lai", Head(g).StartsWith(no), Head(g));
            Click(g, 0); Ok("muon chi Hai: con 100k chay tiep, no 220k", g.money == 100000 && g.loan == 220000, g.money + " " + g.loan); Ok("chi Hai nhan tin", Mail(Lang.T("Chị Hai")) == 1);
            g.LeaveHome(); Clear(g); int m = g.money, e = Deliver(g), take = Mathf.CeilToInt(e * .3f / 1000f) * 1000; Ok("giao xong trich 30%", e > 0 && g.loan == 220000 - take && g.money == m + e - take, e + " " + g.loan + " " + g.money);
            int k = 0; while (g.loan > 0 && k++ < 200) Deliver(g); Ok("tra dan cung het", g.loan == 0 && k > 5, k + " don"); m = g.money; e = Deliver(g); Ok("het no thi thoi trich", g.money == m + e);
            // sang ngày lúc tắt game cũng không mất phần trả góp, không trừ hai lần
            g.loan = 50000; m = g.money; Test21.Reopen(g, 6); Clear(g); Ok("tat game sang ngay: khong tru gi them", g.loan == 50000 && g.money >= m, g.loan + "");
        }

        static void Month(Game g)
        {
            string dau = Lang.T("Hết tháng đầu tiên · "); To(g, 10); Life.Set("ngaycong", 28); Life.Set("del", 170); Deliver(g); Deliver(g); Ok("mot ngay giao may don cung tinh mot ngay", Endings.Days == 29, Endings.Days + ""); g.EnterHome(); Clear(g); Tick(g); Ok("29 ngay: chua tong ket", g.ui.modal == null, Head(g)); g.LeaveHome();
            To(g, 10); Clear(g); Deliver(g); Tick(g); Ok("du 30 ngay ma con ngoai duong thi chua hien", Endings.Days == 30 && g.ui.modal == null, Endings.Days + " " + Head(g)); g.EnterHome(); Clear(g); Tick(g); Ok("ve phong: hien man ket thang dau", Head(g).StartsWith(dau), Head(g));
            Ok("mot nut chay tiep", g.ui.modal.buttons.Count == 1); int d = g.day; Click(g, 0); Ok("bam xong choi tiep binh thuong", g.day == d && g.home != null && g.ui.modal == null); Tick(g); Ok("hien dung mot lan", g.ui.modal == null, Head(g));
            void At(int n) { Life.Set("ngaycong", n); Clear(g); Tick(g); } At(60); Ok("thang thu hai y nhu cu: khong hien lai", g.ui.modal == null && Life.N("ketthuc") == 2, Head(g)); g.money = 9000000; g.rep = 90; At(90); Ok("thang thu ba ra ket thuc moi: hien", Head(g) == string.Format(Lang.T("Hết tháng thứ {0} · "), 3) + Lang.T("Mở công ty ship riêng"), Head(g)); Click(g, 0);
            // năm kết thúc đều tới được
            var seen = new HashSet<string>(); void Try(int money, int rep, int soul) { Life.Del("ketthuc"); g.money = money; g.loan = 0; g.rep = rep; g.soul = soul; At(30); seen.Add(Head(g)); Clear(g); } Try(9000000, 90, 50); Try(5000000, 50, 10); Try(500000, 70, 80); Try(100000, 50, 50); Try(1000000, 50, 50); Ok("du nam ket thuc", seen.Count == 5 && !seen.Contains(""), string.Join(" | ", seen));
            Life.Del("ketthuc"); g.money = 100000; Town.furn.Add("giuong"); Town.furn.Add("tu-lanh"); foreach (var f in Town.All) if (!f.gift && f.price >= 200000 && Town.furn.Count < 6) Town.furn.Add(f.id); At(30); Ok("can tui vi sam do thi khong bi ve que", Head(g) == dau + Lang.T("Shipper bình thường"), Head(g)); Clear(g);
            Life.Import(null); Life.Set("del", 300); Ok("ban luu cu: uoc 29 ngay", Endings.Days == 29); g.LeaveHome(); Clear(g); Deliver(g); Ok("giao them mot don la du thang", Endings.Days == 30); Life.Import(null); Ok("van moi: 0 ngay", Endings.Days == 0); Deliver(g); Ok("don dau tien: ngay 1", Endings.Days == 1, Endings.Days + "");
            Life.Set("rent_due", g.day + 20); Rent.Calendar(g); Ok("lich treo tuong co dong tong ket thang", g.ui.modal.table.Exists(r => r.Item1 == Lang.T("Tổng kết tháng") && r.Item2.StartsWith("1/30"))); Clear(g);
        }

        static void Tent(Game g)
        {
            int trai = Array.FindIndex(Maps.All, m => m.camp); To(g, 22); Clear(g); g.SwitchMap(trai, 1); Clear(g); Needs.full = 40; HoTrang.campWake = true; g.Sleep(false, 1); Ok("ngu leu: hop thoai chuc ngu ngon", g.ui.modal != null && Life.Has("leu") && !HoTrang.campWake);
            float f = Needs.full; Click(g, 1); Ok("ngoi day thi co tra voi bap nuong", Needs.full >= f + 11.9f && !Life.Has("leu") && g.ui.TestToast == Lang.T("Ngủ một giấc dậy, Chú Năm rót cho ly trà nóng, đưa thêm trái bắp nướng. (Ấm bụng)"), f + " " + Needs.full + " " + g.ui.TestToast); Ok("van o ben ho", Maps.Cur.camp);
            HoTrang.campWake = true; g.Sleep(false, 1); Ok("tat game thi con nho", Life.Has("leu")); Clear(g); Test21.Reopen(g, 8); Ok("mo len da an roi, khong an hai lan", !Life.Has("leu") && !Maps.Cur.camp && g.home != null); Clear(g);
            g.Sleep(false); Ok("ngu o phong thi khong co phan do", !Life.Has("leu")); Clear(g);
        }

        static void Old(Game g)
        {
            Bag.n[Vs] = 5; g.EnterHome(); Clear(g); Bag.Use(g, Vs); Ok("ban thuong: cuoi ngay moi do", Bag.Tickets == 5 && g.ui.TestToast == Lang.T("Vé số để cuối ngày mới dò được."), g.ui.TestToast); g.money = -120000; g.loan = 30000; g.dayS.earn = 0; g.day = 30; g.Sleep(false);
            Ok("bang het ngay co dong do ve", Head(g) == Lang.T("Hết ngày ") + 30 && Bag.Tickets == 0 && g.ui.modal.table.Exists(r => r.Item1 == Lang.T("Dò vé số")), Head(g)); g.money = -120000; Click(g, 0); Ok("am tien: noi tra moi ngay", Head(g).StartsWith(Lang.T("Âm tiền: ")) && g.ui.modal.buttons[0].Contains(Lang.T(" (trả 30% mỗi ngày)")), Head(g));
            Click(g, 0); Ok("ngay 30: man ket hai nut", Head(g).StartsWith(Lang.T("Hết tháng đầu tiên · ")) && g.ui.modal.buttons.Count == 2, Head(g)); Click(g, 0); Ok("sang ngay 31", g.day == 31, g.day + ""); Clear(g);
            int loan = g.loan; g.LeaveHome(); Clear(g); int e = Deliver(g); Ok("giao don khong trich lien", g.loan == loan && e > 0); int take = Mathf.CeilToInt(g.dayS.earn * .3f / 1000f) * 1000; g.EnterHome(); Clear(g); g.Sleep(false); Ok("het ngay moi trich", g.loan == loan - take, g.loan + " " + loan + " " + take); Clear(g); Ok("ban thuong khong dem ngay cong", !Life.Has("ngaycong"));
        }
    }
}
#endif
