#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra và cảnh chụp thử của bản 2.1 (gọi từ Shot.cs: -shot selftest3 ...). Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Test21
    {
        static int bad;
        static void Ok(string n, bool b, string more = "") { if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        static void Click(Game g, int i) { var m = g.ui.modal; g.ui.modal = null; m?.cb?.Invoke(i); }
        static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        static void CloseAll(Game g) { for (int k = 0; k < 8 && g.ui.modal != null; k++) Click(g, 0); g.ui.minigame = null; }
        static void Fresh(Game g) { Life.Import(null); Gallery.Reset(); Town.furn.Clear(); Clear(g); g.money = 100000000; Life.Set("rent_city", 1); Life.Set("v20", 1); Life.Set("v21", 1); }
        // qua n ngày phố trong lúc đang chơi (từng ngày một, như thật)
        static void PlayDays(Game g, int n, int sec = 900)
        {
            for (int i = 0; i < n; i++) { Life.Set("catsec", sec); RealTime.offsetH += RealTime.CYCLE_MIN / 60; g.SkipGap(); Clear(g); g.TestSleep(0); Clear(g); }
        }
        // tắt game h giờ thật rồi mở lại (đi qua đúng đường lưu và nạp)
        public static void Reopen(Game g, double h)
        {
            string a = JsonUtility.ToJson(Save.Make(g));
            RealTime.offsetH += h; RealTime.botAway = h; g.home = null;
            g.StartContinue(JsonUtility.FromJson<SaveData>(a));
            RealTime.botAway = -1;
        }
        // ---------- Chợ Đồ Cũ ----------
        static void Arrive(Game g) { foreach (var f in Market.Queue()) Life.Set("mkq:" + f.id, RealTime.Min - 1); Market.Step(g); }
        static void Unbox(Game g, bool show = true) { Clear(g); UnboxScreen.Open(g); for (int k = 0; k < 40 && g.ui.minigame is UnboxScreen u; k++) { u.TestSkip(); u.TestAct(show); } g.ui.modal = null; }
        static void Shops(Game g)
        {
            Fresh(g); Life.Set("del", 5); Life.Set("kv:kv-dai", 1); // đài của ông Sáu tới từ ngày 3, để riêng cho khỏi lẫn với hàng đang đếm
            Ok("90 mon, 15 bo, moi bo 6 mon", Market.Items.Length == 90 && Market.Sets.Length == 15 && Array.TrueForAll(Market.Sets, s => Market.OfSet(s.id).Length == 6));
            int noArt = 0, noText = 0; var ids = new HashSet<string>(); bool dup = false;
            foreach (var f in Town.All) { if (f.set == null) continue; if (!Art.Has("props/room2-" + f.id)) noArt++; if (string.IsNullOrEmpty(f.desc) || string.IsNullOrEmpty(f.name)) noText++; dup |= !ids.Add(f.id); }
            Ok("mon nao cung co hinh, co chu, khong trung ma", noArt == 0 && noText == 0 && !dup, noArt + " " + noText); Ok("32 ky vat deu co mon", Array.TrueForAll(Market.Keeps, k => Town.Def(k.id) != null) && Market.OfSet("kv").Length == Market.Keeps.Length && Market.Keeps.Length == 32);
            // lứa hàng: đủ 6, không trùng, có món rẻ, sang ngày thì đổi
            int same = 0, cheap = 0, mid = 0; bool ok = true; var last = new List<string>(); var seen = new HashSet<string>();
            for (int d = 0; d < 40; d++)
            {
                g.day++; Market.Plan(g); var now = new List<string>(); int ch = 0, md = 0;
                for (int i = 0; i < Market.SIZE; i++) { var f = Market.Slot(i); ok &= f != null && !now.Contains(f.id); if (f == null) continue; now.Add(f.id); seen.Add(f.id); if (f.price <= 150000) ch++; else if (f.price <= 350000) md++; if (last.Contains(f.id)) same++; }
                if (ch >= 2) cheap++; if (md >= 2) mid++; last = now;
            }
            Ok("40 ngay: ngay nao cung du 6 mon, khong trung", ok); Ok("ngay nao cung co hai mon re, hai mon vua", cheap == 40 && mid == 40, cheap + " " + mid); Debug.Log("TEST do cho: mon lap lai hom sau " + same + "/234, da thay " + seen.Count + "/90 mon trong 40 ngay");
            // mua: trừ tiền, món đầu 3 phút, sau 14 phút, đồ lớn 28 phút
            int m0 = g.money; var a = Market.Slot(0); Ok("mua duoc", Market.Buy(g, a) == null && g.money == m0 - a.price && Market.Left(a.id) == Market.WAIT_FIRST); Ok("mua hai lan khong duoc", Market.Buy(g, a) != null && g.money == m0 - a.price);
            var b = Market.Slot(1); Market.Buy(g, b); Ok("mon sau cho 14 hay 28 phut", Market.Left(b.id) == (b.price >= Market.BIG ? Market.WAIT_BIG : Market.WAIT)); Ok("chua toi thi chua co kien", Market.Boxes().Count == 0 && Market.Queue().Count == 2);
            g.money = 1000; Ok("thieu tien thi khong mua duoc", Market.Buy(g, Market.Slot(2)) != null && g.money == 1000); g.money = 100000000;
            if (g.home != null) { g.LeaveHome(); Clear(g); } RealTime.offsetH += 4 / 60.0; g.SkipGap(); int mail = Mail(Market.Carrier); Market.Step(g); Ok("toi noi: nhan tin mot lan", Market.Boxes().Count == 1 && Mail(Market.Carrier) == mail + 1); Market.Step(g); Ok("khong nhan lai", Mail(Market.Carrier) == mail + 1);
            RealTime.offsetH -= 30 / 60.0; Ok("chinh lui gio may: khong bat cho qua lau", Market.Left(b.id) <= Market.WAIT_BIG + 2, Market.Left(b.id) + ""); RealTime.offsetH += 1; g.SkipGap(); Clear(g);
            Life.Set("kv:kv-dai", 1); g.EnterHome(); Clear(g); Market.Step(g); Ok("ve phong thay hai kien", Market.Boxes().Count == 2); Unbox(g); Ok("khui xong thanh cua minh, bay ra phong (het cho tuong thi vo thung)", Town.Has(a.id) && Town.Has(b.id) && (Room.Shown(a.id) || a.wall) && (Room.Shown(b.id) || b.wall) && !Market.Coming(a.id) && !Market.Coming(b.id), a.id + " " + Town.Has(a.id) + " cat " + Room.Stored(a.id) + ", " + b.id + " " + Town.Has(b.id) + " cat " + Room.Stored(b.id) + ", con " + Market.Queue().Count + " mua " + Life.N("mk_n"));
            // dặn tìm
            var w = Array.Find(Market.Items, f => !Town.Has(f.id) && f.id == "baotang-codai"); Market.SetWish(w); g.day++; Market.Plan(g); bool In() { for (int i = 0; i < 6; i++) if (Market.Slot(i) == w) return true; return false; }
            Ok("dan tim: hom sau co lien", In() && Mail(w.name) > 0); int again = 0; for (int d = 0; d < 6; d++) { g.day++; Market.Plan(g); if (In()) again++; } Ok("chua mua thi ngay nao cung con", again == 6); Market.Buy(g, w); Ok("mua xong thoi dan", Market.Wish == null); g.day++; Market.Plan(g); Ok("dang cho thi khong rao nua", !In());
            // đủ bộ
            Arrive(g); Unbox(g); int look = Market.SetIdx("tra") + 1; Ok("chua du bo: giay dan con khoa", !Market.OwnLook(false, look) && Market.LookLock(true, look) != null);
            foreach (var f in Market.OfSet("tra")) if (!Town.Has(f.id)) Market.Send(f.id, 0); Arrive(g); Unbox(g); Ok("du bo tra: mo giay dan, gach, da ghi nhan", Market.Full("tra") && Market.OwnLook(false, look) && Market.OwnLook(true, look) && Life.N("mkset:tra") == 1); Ok("dan thu lien: phong doi giay", Market.Wall(0) == look && Market.Floor(0) == look);
            // lưu, mở lại
            Market.SetWish(Market.OfSet("ma")[0]); Market.Buy(g, Market.Slot(0) == null || Town.Has(Market.Slot(0).id) || Market.Coming(Market.Slot(0).id) ? Market.Slot(1) : Market.Slot(0)); int own = Market.Owned, qn = Market.Queue().Count; string sl = ""; for (int i = 0; i < 6; i++) sl += Life.N("mk" + i) + ",";
            Reopen(g, .05); CloseAll(g); string s2 = ""; for (int i = 0; i < 6; i++) s2 += Life.N("mk" + i) + ","; Ok("luu, mo lai: con nguyen do, hang dang cho, lua hang, mon dan tim, giay dan", Market.Owned == own && Market.Queue().Count == qn && sl == s2 && Market.Wish == Market.OfSet("ma")[0] && Market.Wall(0) == look);
            Reopen(g, 6); bool row = g.ui.minigame is AwayBoard; CloseAll(g); Ok("vang 6 tieng: hang toi, nam trong bang luc di vang", row && Market.Boxes().Count == qn && Life.N("mkn:" + Market.Boxes()[0].id) == 1);
            // mua hết: chợ trống không lỗi
            foreach (var f in Market.Items) { Town.furn.Add(f.id); Life.Set("mkq:" + f.id, 0); } g.day++; Market.Plan(g); Ok("co het 90 mon: cho trong, khong loi", Market.Slot(0) == null && Market.SetsDone == 15); g.home = null; g.EnterHome(); Clear(g);
        }

        // ---------- phòng, kê đồ, giấy dán ----------
        static void Houses(Game g)
        {
            Fresh(g); Ok("nen ghep mac dinh giong het phong cu", HomeScene.TestBase() == 0, HomeScene.TestBase() + " diem khac");
            g.EnterHome(); Clear(g); Ok("chua thue: mot phong", Market.Rooms == 0 && Room.cur == 0); g.home.Go(1); Ok("chua thue thi khong qua duoc", Room.cur == 0);
            for (int k = 1; k <= 3; k++) { int m = g.money; Market.AskRoom(g); Click(g, 0); Ok("thue phong " + (k + 1), Market.Rooms == k && g.money == m - Market.RoomPrice[k]); } g.ui.modal = null; Market.AskRoom(g); Ok("du bon phong thi thoi", g.ui.modal == null);
            foreach (var id in new[] { "ban-ghe", "quat", "giuong", "meo-muop" }) Town.furn.Add(id); g.home.Refresh();
            for (int k = 1; k <= 3; k++) { g.home.Go(k); Ok("qua phong " + (k + 1), Room.cur == k && Room.Items().Count == 0 && g.home.TestThings().Contains(Lang.T("Ra ngoài"))); }
            g.home.Go(0); g.home.TestCarry("quat", 2); Ok("khieng quat qua phong 3", Room.Of("quat") == 2 && !Room.Items(0).Exists(z => z.key == "quat") && Room.Items(2).Exists(z => z.key == "quat")); g.home.TestCarry("giuong", 1); Ok("giuong khong khieng duoc", Room.Items(0).Exists(z => z.key == "giuong"));
            Room.Store("quat"); g.home.Go(3); Room.TakeOut("quat"); Ok("lay trong thung ra dung phong dang dung", Room.Of("quat") == 3 && Room.Items(3).Exists(z => z.key == "quat")); Ok("khach chi tinh ban o phong chinh", Room.Here("ban-ghe")); g.LeaveHome(); Ok("ra khoi phong: ve phong chinh", Room.cur == 0);
            // giấy dán
            g.EnterHome(); Clear(g); g.home.TestLook(0, 19); Ok("mau ban le chua mua: xem thu thoi", Market.Wall(0) == 0); int m1 = g.money; Ok("mua giay dan", Market.BuyLook(g, false, 19) && g.money == m1 - 120000 && Market.OwnLook(false, 19) && !Market.OwnLook(true, 19)); g.home.TestLook(0, 19); Ok("mua roi thi dan duoc", Market.Wall(0) == 19); g.home.edit = false;
            // bày hết 108 món trong 4 phòng: không món nào nằm chồng, dư thì vô thùng
            Fresh(g); Life.Set("rooms", 3); g.home = null; g.EnterHome(); Clear(g); foreach (var id in new[] { "giuong", "ban-ghe", "ban", "tham" }) Town.furn.Add(id); Kitchen.boxLv = 2;
            foreach (var f in Town.All) if (f.set != null) { Town.furn.Add(f.id); Room.AutoPlace(f.id); }
            int over = 0; string who = ""; string cnt = "";
            for (int k = 0; k < 4; k++)
            {
                var l = Room.Items(k); cnt += l.Count + " ";
                foreach (var x in l) foreach (var y in l) if (string.CompareOrdinal(x.key, y.key) < 0 && x.wall == y.wall && !x.under && !y.under && Town.Def(x.key)?.set != null && Town.Def(y.key)?.set != null)
                { RectInt F(Room.Item i) { var r = i.Rect; int h = i.wall ? r.height : Mathf.Min(r.height, 48); return new RectInt(r.x, r.yMax - h, r.width, h); } if (F(x).Overlaps(F(y))) { over++; who += k + ":" + x.key + "/" + y.key + " "; } }
            }
            Ok("bay 108 mon trong bon phong: khong mon nao de len nhau", over == 0, over + " " + who); Debug.Log("TEST do bay: moi phong " + cnt + "mon, trong thung " + Room.Crate().Count);
            string nospot = ""; foreach (var f in Room.Crate()) nospot += f.id + " "; Debug.Log("TEST do trong thung: " + nospot);
            Room.Tidy(1); Ok("ve cho cu: phong 2 van du mon", Room.Items(1).Count > 5);
            // tốc độ: gọi danh sách nhiều lần không tính lại
            Room.Items(0); int b0 = Room.builds; for (int i = 0; i < 2000; i++) Room.Items(0); Ok("goi 2000 lan khong tinh lai danh sach mon lan nao", Room.builds == b0, Room.builds - b0 + "");
            Reopen(g, .05); CloseAll(g); int sum = 0; for (int k = 0; k < 4; k++) sum += Room.Items(k).Count; Ok("luu, mo lai: bon phong con nguyen", Market.Rooms == 3 && sum + Room.Crate().Count >= 108); g.LeaveHome(); Clear(g);
            // món nào đặt ở phòng trống cũng vừa, kể cả phòng chính còn trải chiếu
            string bad0 = ""; foreach (var f in Town.All) if (f.set != null) { Fresh(g); Town.furn.Add(f.id); Kitchen.boxLv = 0; Room.AutoPlace(f.id); if (Room.Stored(f.id)) bad0 += f.id + " "; } Ok("phong moi thue, mua mon dau tien nao cung bay ra duoc", bad0 == "", bad0);
            string bad1 = ""; foreach (var f in Town.All) if (f.set != null) { Fresh(g); Life.Set("rooms", 1); Town.furn.Add(f.id); Kitchen.boxLv = 0; if (!Room.Carry(f.id, 1)) bad1 += f.id + " "; } Ok("mon nao cung dat duoc o phong trong", bad1 == "", bad1);
        }

        // ---------- kỷ vật ----------
        static void Gifts(Game g)
        {
            Fresh(g); int day0 = g.day; g.day = 1; Kitchen.known.Clear(); Life.Set("mk_hi", 1); Market.Step(g); int n0 = 0; foreach (var k in Market.Keeps) n0 += Life.N("kv:" + k.id);
            Ok("chua lam gi: chua ai gui ky vat", n0 == 0, string.Join(",", Array.ConvertAll(Market.Keeps, k => k.id + k.have())));
            Life.Set("del", 100); Life.Set("metro_rides", 15); Market.Step(g); Ok("hai mon cung toi han: gui tung mon mot", Life.N("kv:kv-cup100") == 1 && Life.N("kv:kv-tau") == 0); Market.Step(g); Ok("lan sau gui mon ke", Life.N("kv:kv-tau") == 1); Ok("co tin nhan kem loi", Mail(Market.Keep("kv-cup100").say) == 1);
            Life.Set("fish_total", 30); Life.Set("cat_found", 1); Life.Set("photo_spots", 10); Life.Set("camp_nights", 2); Life.Set("rent_good", 4); Life.Set("hoa", 8); Life.Set("hc_choi", 15); Life.Set("d:santa_photo", 3); Life.Set("del", 1000); for (int i = 0; i < 3; i++) Life.Set("rc_medal:" + Maps.All[i].id, 1);
            g.day = Mathf.Max(5, day0); Guests.TestAll(1); foreach (var f in Market.Items) Town.furn.Add(f.id); for (int i = 0; i < 20; i++) Market.Step(g); string miss = ""; foreach (var k in Market.Keeps) if (Life.N("kv:" + k.id) == 0) miss += k.id + " ";
            Ok("du dieu kien thi gui (tru so ca, mon nau, anh ma can choi that)", miss == "kv-duoica kv-chao kv-ma kv-hoca kv-danhac kv-thammeo kv-cuccu kv-tranhbien kv-hopnhac kv-husoi kv-vongco kv-denquay kv-ongnhom kv-tranhsao kv-binhtuoi kv-dendong ", miss); Arrive(g); g.EnterHome(); Unbox(g); Ok("khui ky vat: co trong phong", Market.KeepsOwned == 16, Market.KeepsOwned + ""); g.LeaveHome(); Clear(g);
        }

        static int Mail(string has) { var s = new SaveData(); PhoneUI.Export(s); int n = 0; if (s.mail != null) foreach (var m in s.mail) if (m.Contains(has)) n++; return n; }

        public static void Run(Game g)
        {
            bad = 0; Shot.At(g, 10f);
            Rents(g); Hunger(g); Strays(g); Shops(g); Houses(g); Gifts(g);
            Debug.Log("TEST xong bản 2.1, hỏng " + bad);
        }

        static void Rents(Game g)
        {
            Fresh(g); g.EnterHome(); Clear(g);
            Rent.Due = g.day + 28; int d0 = g.day, m0 = g.money;
            Ok("tien tro: 28 ngay pho moi toi han", Rent.Status(g).Contains("28"));
            PlayDays(g, 24); Ok("con 4 ngay: chua nhac", Life.N("rent_rem") == 0 && g.day == d0 + 24, "ngay " + g.day);
            PlayDays(g, 1); Ok("con 3 ngay: nhac mot lan", Life.N("rent_rem") == Rent.Due);
            int c0 = Mail("Dì nhắc trước"); PlayDays(g, 1); Ok("hom sau khong nhac lai", Mail("Dì nhắc trước") == c0);
            // tới hạn lúc đang ngoài đường: chưa gõ cửa, về phòng mới gõ
            g.LeaveHome(); PlayDays(g, 2); g.ui.modal = null;
            Ok("toi han luc ngoai duong: khong hien bang giua duong", Life.N("rent_knock", -99) < Rent.Due && Rent.Due == g.day, "han " + Rent.Due + " ngay " + g.day);
            g.EnterHome(); Ok("ve phong thi go cua", g.ui.modal != null && g.ui.modal.title == Lang.T("Ngày đóng trọ"));
            Click(g, 1); CloseAll(g); g.LeaveHome(); g.EnterHome(); Ok("khat roi thi trong tuan khong hoi lai", g.ui.modal == null);
            PlayDays(g, 6); g.LeaveHome(); g.EnterHome(); Ok("6 ngay sau van chua hoi", g.ui.modal == null);
            PlayDays(g, 1); g.LeaveHome(); Clear(g); Life.Set("rent_knock", g.day - 7); g.EnterHome(); Ok("7 ngay sau hoi lai mot lan", g.ui.modal != null);
            Click(g, 0); CloseAll(g); Ok("dong tre: ky sau tinh tu hom dong, tru dung mot thang", Rent.Due == g.day + 28 && g.money == m0 - Rent.Price, "han " + Rent.Due + " ngay " + g.day);
            // đóng sớm thì cộng nối tiếp
            Rent.Due = g.day + 5; int due = Rent.Due; Rent.Pay(g); CloseAll(g); Ok("dong som: cong noi tiep, khong mat ngay nao", Rent.Due == due + 28);
            // đi vắng cả tháng thật: về đóng một lần, không dồn
            Rent.Due = g.day + 10; m0 = g.money; Reopen(g, 24 * 30); bool ask = g.ui.modal != null && g.ui.modal.title == Lang.T("Ngày đóng trọ"); CloseAll(g); // bấm nút đầu: gửi tiền
            Ok("vang 30 ngay that: mo lai co hoi, dong mot lan la con 28 ngay", ask && Rent.Due == g.day + 28 && g.money == m0 - Rent.Price, "han " + Rent.Due + " ngay " + g.day);
            Ok("gio that khong bao gio cup dien", !Rent.Cut);
            // bản lưu 2.0: hạn đếm theo ngày thật
            Fresh(g); Life.Set("rent_city", 0); Rent.Due = RealTime.RDay + 2; Rent.Migrate(g); Ok("ban luu cu con 2 ngay that -> 8 ngay pho", Rent.Due == g.day + 8, Rent.Due - g.day + "");
            Life.Set("rent_city", 0); Rent.Due = RealTime.RDay + 20; Rent.Migrate(g); Ok("ban luu cu con 20 ngay that -> 28 ngay pho", Rent.Due == g.day + 28, Rent.Due - g.day + "");
            int keep = Rent.Due; Rent.Migrate(g); Ok("doi han dung mot lan", Rent.Due == keep);
        }

        static void Hunger(Game g)
        {
            Fresh(g); Needs.full = 90; Needs.hp = 90; Needs.longH = 0;
            float per = (float)RealTime.CYCLE_MIN * 60 / 24; // 1 giờ phố
            for (int i = 0; i < 100; i++) Needs.Update(g, per / 100, false);
            Ok("do no: 1 gio pho mat 5", Mathf.Abs(Needs.full - 85) < .1f, Needs.full + "");
            Needs.full = 100; float left = 0; for (int i = 0; i < 2400; i++) { Needs.Update(g, per / 100, false); if (Needs.full <= 0) { left = i / 100f; break; } }
            Ok("day cay di het sau 20 gio pho (chua toi mot ngay)", Mathf.Abs(left - 20) < .3f, left + "");
            Needs.full = 90; Needs.hp = 50; Reopen(g, 9); Ok("tat game 9 tieng: doi con 40, khong mat suc", Mathf.Abs(Needs.full - 40) < 1.5f && Needs.hp > 60, Needs.full + " / " + Needs.hp);
            CloseAll(g); Needs.full = 90; Reopen(g, 1); Ok("tat game 1 tieng: mat ~21", Mathf.Abs(Needs.full - 68.8f) < 1.5f, Needs.full + "");
            CloseAll(g); Needs.full = 25; Reopen(g, 30); Ok("dang doi 25 ma vang 30 tieng: giu nguyen, khong tut nua", Mathf.Abs(Needs.full - 25) < 1.5f, Needs.full + "");
            CloseAll(g);
        }

        static void Strays(Game g)
        {
            CatDef muop = Cats.Of("muop"), mun = Cats.Of("mun");
            void Own(params string[] ids) { foreach (var i in ids) { Town.furn.Add("meo-" + i); Life.Mark("catate:" + i); } }
            Fresh(g); g.EnterHome(); Clear(g); Own("muop", "mun");
            PlayDays(g, 1); Ok("hom qua co an: khong sao", Life.N("catmiss:muop") == 0 && Cats.Home(muop));
            PlayDays(g, 1); Ok("nhin 1 ngay: chua di, co nhac", Life.N("catmiss:muop") == 1 && Cats.Home(muop) && CatStray.Risk("muop") && Mail("quên cho") + Mail("forgot to feed") > 0, Life.N("catmiss:muop") + "");
            CatBowl.Ate("mun", "hat-meo"); PlayDays(g, 1);
            Ok("nhin 2 ngay: Muop bo di, Mun da an thi o lai", !Cats.Home(muop) && CatStray.Lost(muop) && Cats.Home(mun) && !CatStray.Lost(mun));
            Ok("co tin nhan chi dung khu", Mail(Maps.All[CatStray.MapOf(muop)].name) > 0);
            Ok("khu nao mo roi moi di toi", Maps.Open(CatStray.MapOf(muop)));
            // tắt game thì không tính
            Fresh(g); Own("muop"); PlayDays(g, 1); Clear(g); Life.Set("catsec", 60); Reopen(g, 24 * 20); CloseAll(g);
            Ok("tat game 20 ngay that: meo van con", Cats.Home(muop), "miss " + Life.N("catmiss:muop"));
            Life.Set("catsec", 900); Reopen(g, 24 * 3); CloseAll(g); Ok("ngay co choi ma quen, roi vang 3 ngay: moi tinh 1 bua", Cats.Home(muop) && Life.N("catmiss:muop") == 1, Life.N("catmiss:muop") + "");
            Life.Set("catsec", 900); Reopen(g, 24 * 3); Ok("lan choi ke tiep cung quen: di", CatStray.Lost(muop));
            Ok("mo lai game: phong khong con Muop", RoomCats.First(out _) == false); CloseAll(g);
            // cả đàn đi một lượt thì về cùng một khu
            Fresh(g); Own("muop", "mun", "bong", "boss", "sushi"); PlayDays(g, 3); var l = CatStray.All(); bool same = l.Count == 5; foreach (var c in l) same &= CatStray.MapOf(c) == CatStray.MapOf(l[0]);
            Ok("bo doi ca dan: di chung mot khu", same, l.Count + "");
            // đi tìm về
            int map = CatStray.MapOf(l[0]); if (g.home != null) g.LeaveHome(); g.SwitchMap(map, 0); Clear(g);
            bool all = true; foreach (var c in l) all &= Cats.Where(c.id, out _); Ok("ra dung khu do thi thay du ca dan", all);
            for (int o = 0; o < 5; o++) if (o != map) { g.SwitchMap(o, 0); bool none = true; foreach (var c in l) none &= !Cats.Where(c.id, out _); Ok("khu khac (" + Maps.All[o].id + ") khong co con nao", none); }
            g.SwitchMap(map, 0); Clear(g); int h = Bag.Find("hat-meo"), p = Bag.Find("pate"); for (int i = 0; i < Bag.n.Length; i++) Bag.n[i] = 0;
            var first = l[0]; Cats.Enter(g, first.id); int nb = g.ui.modal.buttons.Count; Click(g, 0); CloseAll(g); Ok("khong co do an: chua ve", CatStray.Lost(first) && nb == 2, nb + "");
            Bag.n[h] = 2; Cats.Enter(g, first.id); Click(g, 0); Ok("cho an mot bua: ve lien, tru 1 phan, co deo day", Cats.Home(first) && !CatStray.Lost(first) && Bag.n[h] == 1 && CatPet.Cur == first && !CatBowl.Hungry(first.id)); CloseAll(g);
            Ok("tim ve roi thi khong con ngoai pho", !Cats.Where(first.id, out _));
            // đang dắt theo ngoài đường: cho ăn từ túi đồ
            RealTime.offsetH += RealTime.CYCLE_MIN / 60; g.SkipGap(); Clear(g); g.TestSleep(0); Clear(g); CatPet.Take(first); CatPet.Sync(g, .02f, true); Bag.n[h] = 1;
            bool can = CatPet.CanFeed(g); Bag.Use(g, h); Ok("dang dat meo ngoai duong: cho an tu tui do", can && Bag.n[h] == 0 && !CatBowl.Hungry(first.id) && !CatPet.CanFeed(g));
            // thưởng đủ 10 con chỉ một lần
            Fresh(g); foreach (var c in Cats.All) Own(c.id); PlayDays(g, 1); Ok("ban luu cu du 10 con: coi nhu da thuong", Life.N("cat_all") == 1);
            var one = new List<CatDef> { mun }; CatStray.Leave(g, one, g.day, Maps.cur); Cats.Respawn(g); Bag.n[h] = 1; int cash = g.money; Cats.Enter(g, "mun"); Click(g, 0); CloseAll(g);
            Ok("di lac roi tim ve: khong thuong lai 300k", Cats.Adopted == 10 && g.money == cash, g.money - cash + "");
            // lưu rồi nạp lại vẫn nhớ con nào đang lạc, ở đâu
            CatStray.Leave(g, one, g.day, 2); Reopen(g, 1); CloseAll(g); Ok("luu va nap: van nho Mun dang o " + Maps.All[2].name, CatStray.Lost(mun) && CatStray.MapOf(mun) == 2);
        }

        // ảnh: mèo đi lạc
        /// <summary>cảnh chụp thử của Chợ Đồ Cũ, phòng thuê thêm (Shot.cs, mã bắt đầu bằng m21-)</summary>
        public static void Scene(Game g, string s)
        {
            Shot.At(g, 10f); Fresh(g); g.money = 3450000; Life.Set("mk_hi", 1); Life.Set("del", 37);
            void Have(string set, int n) { int i = 0; foreach (var f in Market.OfSet(set)) if (i++ < n) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } }
            void Home() { if (g.home == null) g.EnterHome(); Clear(g); }
            foreach (var id in new[] { "giuong", "ban-ghe", "tham", "meo-muop" }) Town.furn.Add(id);
            UnityEngine.Random.InitState(7);
            string k = s.Substring(4); MarketScreen M(int tab, int a = 0, int b = -1) { MarketScreen.Open(g, tab); var m = (MarketScreen)g.ui.minigame; m.TestPick(a, b); return m; }
            if (k.StartsWith("set-")) { Life.Set("rooms", 1); Home(); g.home.Go(1); Have(k.Substring(4), 6); int w = Market.SetIdx(k.Substring(4)) + 1; Market.SetLook(1, false, w); Market.SetLook(1, true, w); g.home.Refresh(); return; }
            switch (k)
            {
                case "today": Have("tra", 3); Market.Plan(g); Market.Buy(g, Market.Slot(1)); Home(); M(0, 0); break;
                case "today-big": Life.Set("mkd", g.day); int q = 1; foreach (var id in new[] { "baotang-codai", "game-tv", "baotang-tranh", "mo-daytim", "song-can", "caphe-quay" }) Life.Set("mk" + (q++ - 1), Array.FindIndex(Market.Items, f => f.id == id) + 1); Home(); M(0, 0); break;
                case "sets": Have("tra", 3); Have("nhac", 6); Have("vuon", 1); Home(); M(1, 1); break;
                case "set-miss": break;
                case "sets-miss": Have("tra", 3); Home(); M(1, 1, 4); break;
                case "sets-own": Have("tra", 3); Home(); M(1, 1, 0); break;
                case "sets-done": Have("choi", 6); Home(); M(1, 11); break;
                case "keeps": Town.furn.Add("kv-cup100"); Town.furn.Add("kv-toroi"); Home(); M(2, 5); break;
                case "keeps-no": Home(); M(2, 0); break;
                case "rooms": Life.Set("rooms", 1); Have("tra", 6); Have("mo", 6); Home(); g.home.Go(1); foreach (var f in Market.OfSet("game")) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } g.home.Go(0); M(3, 2); break;
                case "rooms-out": M(3, 0); break;
                case "box": Life.Set("mk_n", 3); Market.Send("nhac-piano", 0); Market.Send("mo-thubong", 0); Home(); g.home.TestAt(420, 316); break;
                case "unbox0": case "unbox": Market.Send("nhac-piano", 0); Market.Send("mo-thubong", 0); Home(); UnboxScreen.Open(g); if (k == "unbox") ((UnboxScreen)g.ui.minigame).TestSkip(); break;
                case "unbox-big": Market.Send("baotang-codai", 0); Home(); UnboxScreen.Open(g); ((UnboxScreen)g.ui.minigame).TestSkip(); break;
                case "unbox-kv": Market.Send("kv-camap", 0); Home(); UnboxScreen.Open(g); ((UnboxScreen)g.ui.minigame).TestSkip(); break;
                case "unbox-kv2": Market.Send("kv-diorama", 0); Home(); UnboxScreen.Open(g); ((UnboxScreen)g.ui.minigame).TestSkip(); break;
                case "full": Have("truong", 5); Market.Send(Market.OfSet("truong")[5].id, 0); Home(); UnboxScreen.Open(g); ((UnboxScreen)g.ui.minigame).TestSkip(); ((UnboxScreen)g.ui.minigame).TestAct(true); break;
                case "shine": Market.Send("nhac-piano", 0); Home(); UnboxScreen.Open(g); ((UnboxScreen)g.ui.minigame).TestSkip(); ((UnboxScreen)g.ui.minigame).TestAct(true); break;
                case "look": Life.Set("rooms", 1); Have("caphe", 6); Home(); g.home.TestLook(0, 19); break;
                case "look-floor": Life.Set("rooms", 1); Have("caphe", 6); Home(); g.home.TestLook(1, 10); break;
                case "edit": Life.Set("rooms", 2); Have("caphe", 6); Home(); g.home.Go(1); Have("ngoai", 6); g.home.edit = true; g.home.Refresh(); break;
                case "note": Have("song", 6); Home(); g.home.TestNote("song-ca"); break;
                case "note-old": Town.furn.Add("dong-ho"); Home(); g.home.TestNote("dong-ho"); break;
                case "room1": case "room2": case "room3": Life.Set("rooms", 3); Home(); g.home.Go(k[4] - '0'); break;
                case "wall": Home(); g.home.TestAt(588, 228); break;
                case "ask": Home(); Market.AskRoom(g); break;
                case "ask3": Life.Set("rooms", 2); Home(); Market.AskRoom(g); break;
                case "photo": Life.Set("rooms", 1); Have("ngoai", 6); Home(); g.home.Go(0); Photo.openAfter = false; g.home.Snap(); break;
                case "album": Life.Set("rooms", 1); Have("ngoai", 6); Home(); Photo.openAfter = true; g.home.Snap(); break;
                case "phone": Market.Plan(g); Home(); Market.Send("nhac-piano", 0); PhoneUI.app = PhoneUI.HOME; g.ui.phoneOpen = true; break;
                case "phone-today": Home(); Market.Send("nhac-piano", 12); Market.Send("nhac-loa", 5); PhoneUI.app = PhoneUI.TODAY; g.ui.phoneOpen = true; break;
                case "book": Have("tra", 6); Have("nhac", 2); Home(); StreetBook.Open(g); break;
                case "crowd": Life.Set("rooms", 3); Home(); foreach (var f in Town.All) if (f.set != null) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } g.home.Refresh(); break;
                case "crowd1": Life.Set("rooms", 3); Home(); foreach (var f in Town.All) if (f.set != null) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } g.home.Go(1); break;
                case "menu": g.ui.minigame = new TestMenu21(g); break;
            }
        }

        public static void LostScene(Game g, string scene)
        {
            Shot.At(g, 10f); Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("rent_city", 1); g.orders.offers.Clear();
            var c = Cats.Of("muop"); Town.furn.Add("meo-muop"); CatStray.Leave(g, new List<CatDef> { c }, g.day, Maps.cur); Cats.Respawn(g);
            g.ui.ClearToasts();
            Cats.Where("muop", out var p);
            bool far = scene == "cat-lost";
            var at = p + (far ? new Vector2(-300, 40) : new Vector2(-24, 6));
            for (int k = 0; k < 40 && g.world.HitsAt(at.x, at.y, 8); k++) at += new Vector2(far ? -8 : 4, 4);
            g.P.x = at.x; g.P.y = at.y; g.SnapCamera();
            Bag.n[Bag.Find("hat-meo")] = 4; Bag.n[Bag.Find("pate")] = 1;
            if (scene == "cat-lost-meet") Cats.Enter(g, "muop");
            if (scene == "cat-lost-back") { Cats.Enter(g, "muop"); Click(g, 0); }
        }
    }
}
#endif
