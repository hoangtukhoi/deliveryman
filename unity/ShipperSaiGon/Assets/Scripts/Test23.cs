#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra và cảnh chụp thử của bản 2.1 đợt 4: sân thượng, ngắm sao, cúp điện (gọi từ Shot.cs: -shot selftest5, m23-*). Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Test23
    {
        static int bad, all;
        static void Ok(string n, bool b, string more = "") { all++; if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        static void Fresh(Game g) { if (g.home != null) g.LeaveHome(); Toys.Leave(); Life.Import(null); Gallery.Reset(); Town.furn.Clear(); Bag.Reset(); Clear(g); g.weather.planned = false; g.weather.rain = 0; g.money = 100000000; g.day = Mathf.Max(g.day, 9); Life.Set("rent_city", 1); Life.Set("rent_due", g.day + 20); Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("mk_hi", 1); Life.Set("del", 37); Life.Set("st", 1); Life.Set("st_n", 1); }
        static void Hour(float h) { RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02; }
        static RoofScene Top(Game g) { if (g.home == null) g.EnterHome(); Clear(g); if (g.home.Top == null) g.home.GoRoof(); Clear(g); return g.home.Top; }
        static void CatsIn(params string[] ids) { foreach (var id in ids) { Town.furn.Add("meo-" + id); Life.Mark("catate:" + id); } }
        static void Met(int n = 2) { foreach (var t in Guests.All) Life.Set("gs:" + t.key, n); }
        static void Give(params (string id, int n)[] l) { foreach (var (id, n) in l) Bag.Put(Game.I, Bag.Find(id), n); }
        static void Grow(int i, int row, float frac, bool wet = true) { Life.Set("vc" + i, row + 1); Life.Set("vg" + i, Mathf.RoundToInt(Roof.ByRow(row).min * 10 * frac)); Life.Set("vu" + i, RealTime.Min); Life.Set("vw" + i, wet ? RealTime.Min + 200 : 0); }
        static void Black(Game g) { Life.Set("cd_n", 1); CupDien.Start(g); g.ui.modal = null; }

        static float Gap(double a, double b) => Mathf.Abs(Mathf.DeltaAngle((float)a, (float)b));
        static float Sep(Vector3 a, Vector3 b) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a.normalized, b.normalized), -1, 1)) * Mathf.Rad2Deg;
        static DateTime At(int y, int m, int d, double h) => new DateTime(y, m, d).AddHours(h);
        static void Later(float min) { RealTime.offsetH += min / 60.0; Roof.Sync(); }
        static void Steps(Game g, int n = 12) { for (int i = 0; i < n; i++) Market.Step(g); }
        static int Mail(string from) { int n = 0; foreach (var m in PhoneUI.inbox) if (m.from == from) n++; return n; }
        static void Click(Game g, int i) { var m = g.ui.modal; g.ui.modal = null; m?.cb?.Invoke(i); }
        static void Wet(Game g, bool on) { g.weather.planned = on; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = on ? 29 : 0; g.weather.rain = on ? .8f : 0; }

        /// <summary>selftest5: hết các phần; selftest5-troi, -sao, -vuon, -xom, -cup, -hop: chạy riêng một phần cho lẹ</summary>
        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f);
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } SkyScreen.TestNow = null; }
            Part("troi", "bau troi", SkyMath); Part("sao", "nhan sao", () => Stars(g)); Part("vuon", "trong cay", () => Garden(g)); Part("xom", "ba con, day phoi", () => Folks(g)); Part("cup", "cup dien", () => Power(g)); Part("hop", "chu vua khung, ve le", () => Fit(g)); Part("chin", "anh Chin Chan", () => Chin(g));
            Debug.Log("TEST XONG 2.1d " + part + " hong=" + bad + " tong=" + all);
        }

        // vị trí mặt trời, mặt trăng, sao so với lịch thiên văn ngoài đời (giờ Việt Nam)
        static void SkyMath()
        {
            Sky.Load(); double Deg(double r) => r * 180 / Math.PI; Ok("gio sao luc J2000", Gap(Deg(Sky.Lst(At(2000, 1, 1, 19))), 280.4606 + Sky.LON) < .1f, Deg(Sky.Lst(At(2000, 1, 1, 19))) % 360 + "");
            var t = At(2026, 12, 27, 20); var p = Sky.Hor(Sky.Named("Pls").e, Sky.Lst(t)); Ok("sao Bac Cuc o huong bac, cao gan 11 do", Mathf.Abs(Sky.Alt(p) - 10.8f) < 1.2f && Gap(Sky.Az(p), 0) < 1.2f, Sky.Alt(p) + " " + Sky.Az(p));
            p = Sky.Hor(Sky.Named("Aln").e, Sky.Lst(t)); Ok("20h ngay 27/12: Sao Cay o huong dong", Sky.Alt(p) > 28 && Sky.Alt(p) < 45 && Gap(Sky.Az(p), 95) < 12, Sky.Alt(p) + " " + Sky.Az(p));
            float top = -90; for (double h = 11; h < 13; h += .05) top = Mathf.Max(top, Sky.SunAlt(At(2026, 3, 21, h))); Ok("xuan phan: mat troi trua cao 79 do", Mathf.Abs(top - 79.3f) < .8f, top + "");
            float a = Sky.SunAlt(At(2026, 12, 27, 17.62)), b = Sky.SunAlt(At(2026, 12, 27, 6.15)); Ok("27/12: moc 6h09, lan 17h37", Mathf.Abs(a + .8f) < 1.2f && Mathf.Abs(b + .8f) < 1.2f, a + " " + b);
            float Ph(DateTime d) { Sky.Planets(d); return Sky.moonPhase; } float full = Ph(At(2026, 3, 3, 18.55)), dark = Ph(At(2026, 8, 13, .77)); Ok("3/3/2026 nguyet thuc: dung ram; 13/8/2026 nhat thuc: dung mung mot", Mathf.Abs(full - .5f) < .015f && Mathf.Min(dark, 1 - dark) < .015f, full + " " + dark);
            float El(DateTime d) { Sky.Planets(d); return Sep(Sky.Kim.e, Sky.SunE(d)); } float e1 = El(At(2026, 8, 15, 12)), e2 = El(At(2027, 1, 3, 12)), e3 = El(At(2026, 10, 24, 12)); Ok("sao Kim: xa mat troi nhat 15/8/2026 va 3/1/2027, sat nhat 24/10/2026", Mathf.Abs(e1 - 45.9f) < 1.5f && Mathf.Abs(e2 - 47) < 1.5f && e3 < 9, e1 + " " + e2 + " " + e3);
            // tuổi trăng tính theo sao trời với lịch âm trong game phải khớp nhau suốt ba năm
            float worst = 0; string when = ""; for (var d = new DateTime(2026, 1, 1); d.Year < 2029; d = d.AddDays(1)) { var l = RealTime.Lunar(d); float want = (l.d - 1 + .35f) / 29.53f, got = Ph(d.AddHours(20)), gap = Mathf.Abs(Mathf.DeltaAngle(want * 360, got * 360)) / 360; if (gap > worst) { worst = gap; when = d.ToString("d/M/yyyy") + " am " + l.d; } } Ok("trang tren troi khop lich am", worst < .075f, worst + " " + when); Debug.Log("TEST lech trang nhieu nhat " + worst + " " + when);
            string never = "", list = ""; foreach (var s in Sky.All) { if (s.keys.Length == 0) continue; string mo = ""; for (int m = 1; m <= 12; m++) if (Sky.Tonight(s, new DateTime(2027, m, 15)).a >= 0) mo += m + " "; if (mo == "") never += s.id + " "; list += s.id + ": " + mo + "| "; } Ok("chom nao cung co thang thay duoc", never == "", never); Debug.Log("TEST thang thay duoc: " + list);
            Ok("ban ngay khong co sao", !Sky.Night(10) && Sky.Night(20) && Sky.Night(2) && !Sky.Night(6)); string noStar = ""; foreach (var s in Sky.All) { foreach (var k in s.keys) if (Sky.Named(k) == null) noStar += k; foreach (var (x, y) in s.lines) if (Sky.Named(x) == null || Sky.Named(y) == null) noStar += x + y; } Ok("hinh nao cung du sao", noStar == "" && Sky.All.Length == 16, noStar);
        }

        static void Stars(Game g)
        {
            Fresh(g); Met(); CatsIn("muop", "mun"); Town.furn.Add("giuong"); Hour(21); Top(g); string never = "", miss = "", off = "", stuck = ""; int soul = g.home != null ? Life.N("soul") : 0;
            foreach (var s in Sky.All)
            {
                if (s.keys.Length == 0) continue; DateTime at = default; for (int m = 1; m <= 12 && at == default; m++) { var d = new DateTime(2027, m, 15); var (a, b) = Sky.Tonight(s, d); if (a >= 0) at = d.AddHours((a + b) / 2); } if (at == default) { never += s.id + " "; continue; }
                Clear(g); SkyScreen.TestNow = at; SkyScreen.Open(g); var w = (SkyScreen)g.ui.minigame; w.Draw(g.ui, .02f); if (!w.TestSeen(s.id)) off += s.id + " "; if (!w.TestSolve(s.id)) { miss += s.id + "(" + w.TestCur + ") "; continue; }
                for (int i = 0; i < 6; i++) w.Draw(g.ui, .02f); w.TestNext(); if (s.id == "meo") { if (w.TestSt != 3) stuck += "meo:" + w.TestSt; w.Draw(g.ui, .02f); w.TestPick(1); } w.Draw(g.ui, .02f); if (w.TestSt != 0 || !s.Found) stuck += s.id + ":" + w.TestSt + " ";
            }
            Ok("chom nao cung co luc ngam duoc", never == "", never); Ok("ca hinh lot trong man, the go khong che", off == "", off); Ok("cham du ngoi la nhan ra", miss == "", miss); Ok("nghe xong thi ve lai ngam sao", stuck == "", stuck); Ok("dat ten con meo cho chom sao", Life.N("sao_meo") > 0 && Sky.Of("meo").Name.Contains(Cats.All[Life.N("sao_meo") - 1].name), Sky.Of("meo").Name); Ok("con lai song Ngan voi sao sa", Sky.Count == 14, Sky.Count + "");
            // sông Ngân: chỉ lúc cúp điện
            SkyScreen.TestNow = At(2027, 8, 5, 21); Clear(g); SkyScreen.Open(g); var v = (SkyScreen)g.ui.minigame; v.Draw(g.ui, .02f); void Milky() { Vector3 best = default; double l = Sky.Lst(At(2027, 8, 5, 21)); foreach (var (e, k) in Sky.Milk) { var h = Sky.Hor(e, l); if (Sky.OffMilk(e) < 2 && Mathf.Abs(Sky.Alt(h) - 50) < 4) { best = h; break; } } v.TestLook(Sky.Az(best), Sky.Alt(best)); v.TestTapSky(new Vector2(160, 76)); }
            Milky(); Ok("co dien thi khong thay song Ngan", v.TestCur == null && !Sky.Of("ngan").Found, v.TestCur); Black(g); v.Draw(g.ui, .02f); Milky(); Ok("cup dien thi thay", v.TestCur == "ngan", v.TestCur); v.TestNext(); Life.Set("cd_end", 0); CupDien.Tick(g, .1f);
            // sao sa + điều ước
            v.TestMeteor(); for (int i = 0; i < 80 && v.TestCur == null; i++) v.Draw(g.ui, .02f); Ok("sao sa chay ngang", v.TestCur == "sa", v.TestCur + " " + v.TestSt); v.TestNext(); Ok("hoi uoc gi", v.TestSt == 3); v.TestPick(2); Ok("nho dieu uoc", Life.N("sao_uoc") == 3); Ok("du 16 chom", Sky.Count == 16, Sky.Count + ""); v.Draw(g.ui, .02f); Ok("het chom de chi", v.TestTar == null, v.TestTar);
            v.TestBook(); v.Draw(g.ui, .02f); v.Key(0); Ok("mo so sao roi dong lai", v.TestSt == 0, v.TestSt + ""); v.TestStory("cay"); v.Draw(g.ui, .02f); v.TestNext(); Ok("nghe lai tu so thi ve lai so", v.TestSt == 4, v.TestSt + ""); Clear(g);
            // kỷ vật
            foreach (var s in Sky.All) Life.Del("sao:" + s.id); for (int i = 0; i < 4; i++) Life.Set("sao:" + Sky.All[i].id, 9); Steps(g); Ok("4 chom thi chua co ong nhom", Life.N("kv:kv-ongnhom") == 0); Life.Set("sao:" + Sky.All[4].id, 9); Steps(g, 1); Ok("5 chom: Chu Nam Leu gui ong nhom", Life.N("kv:kv-ongnhom") == 1); for (int i = 5; i < 12; i++) Life.Set("sao:" + Sky.All[i].id, 9); Steps(g, 1); Ok("12 chom: anh Phuc gui tranh sao", Life.N("kv:kv-tranhsao") == 1);
            // sổ ghi trước lúc thấy được
            SkyScreen.TestNow = At(2026, 12, 27, 20); SkyScreen.TestForget(); foreach (var s in Sky.All) Life.Del("sao:" + s.id); SkyScreen.Open(g); v = (SkyScreen)g.ui.minigame; v.TestBook(); var moon0 = Sky.Moon.e; v.Draw(g.ui, .02f); Ok("coi so xong trang khong chay cho khac", Sep(moon0, Sky.Moon.e) < .01f, Sep(moon0, Sky.Moon.e) + ""); string say = ""; foreach (var s in Sky.All) { string x = v.TestWhen(s.id); if (string.IsNullOrEmpty(x) || x.Contains("{")) say += s.id + " "; Debug.Log("TEST so sao " + s.id + ": " + x); } Ok("chua thay thi ghi chung nao thay", say == "", say); Clear(g);
        }

        static void Garden(Game g)
        {
            Fresh(g); Hour(8); Ok("ba chau dau tien", Roof.Pots == 3 && Roof.EmptyN == 3 && Roof.Empty == 0); var cai = Roof.ByRow(0); int m0 = g.money, b = Bag.Find("cai");
            Ok("gieo cai: tru tien, dat am", Roof.Plant(g, 0, cai) && g.money == m0 - cai.seed && Roof.Wet(0) && Roof.Stage(0) == 0); Ok("chau dang trong thi khong gieo de len", !Roof.Plant(g, 0, cai)); m0 = g.money; Ok("hat chua mo thi khong gieo, khong mat tien", !Roof.Plant(g, 1, Roof.ByRow(12)) && g.money == m0);
            int left = Roof.LeftMin(0); Ok("co nuoc: 360 phut con 225", left == 225, left + ""); Later(100); left = Roof.LeftMin(0); Ok("dem lui dung", Mathf.Abs(left - 125) <= 1, left + ""); Ok("lon dan len", Roof.Stage(0) == 2, Roof.Stage(0) + " " + Roof.Frac(0)); Ok("chua chin thi khong hai duoc", Roof.Pick(g, 0) == null); Later(127); Ok("dung gio thi chin", Roof.Ripe(0) && Roof.Stage(0) == 3, Roof.Frac(0) + "");
            var l = Soon.List(g, 20); Ok("chin roi thi khong nam trong Lat nua co gi", !l.Exists(z => z.text.Contains(cai.name.ToLower()))); int n0 = Bag.n[b]; string s = Roof.Pick(g, 0); Ok("hai duoc hai bo cai vo tui", s != null && Bag.n[b] == n0 + cai.get && Roof.At(0) == null && Life.N("vh_n") == 1, s);
            // khô rồi mới tưới
            Life.Set("vh_n", 2); var ca = Roof.ByRow(5); Roof.Plant(g, 0, ca); left = Roof.LeftMin(0); Ok("ca chua 600 phut, am 340 phut dau: con 396", left == 396, left + ""); Later(342); Ok("dat kho", !Roof.Wet(0) && Roof.DryN == 1); int w = Roof.Water(); left = Roof.LeftMin(0); Ok("tuoi lai thi le len", w == 1 && left >= 32 && left <= 36, w + " " + left); Later(40); for (int i = 0; i < 3; i++) { Ok("ca chua lua " + (i + 1), Roof.Ripe(0) && Roof.Pick(g, 0) != null); if (i < 2) Ok("con goc, ra lua nua", Roof.At(0) == ca && !Roof.Ripe(0) && Roof.Frac(0) > .3f); Later(700); } Ok("het ba lua thi trong chau", Roof.At(0) == null);
            // không tưới, vắng lâu, chỉnh lùi giờ
            Life.Set("vh_n", 18); Roof.Plant(g, 0, Roof.ByRow(12)); Life.Set("vw0", 0); Later(1199); Ok("khong tuoi van lon, chi cham hon", !Roof.Ripe(0) && Roof.Frac(0) > .98f, Roof.Frac(0) + ""); Later(60 * 24 * 400); Ok("vang hon mot nam: cay dung cho, khong hu", Roof.Ripe(0) && Life.N("vg0") <= 99999); RealTime.offsetH -= 60 * 24 * 400 / 60.0; Roof.Sync(); Ok("chinh lui gio may khong lam cay bien mat", Roof.Ripe(0)); Life.Del("vc0"); Roof.Plant(g, 0, cai); float f0 = Roof.Frac(0); RealTime.offsetH -= 5; Roof.Sync(); Ok("lui gio thi cay dung yen", Mathf.Approximately(Roof.Frac(0), f0) && Roof.LeftMin(0) > 0); RealTime.offsetH += 5;
            // mưa
            Life.Set("vw0", 0); Wet(g, true); Roof.Tick(g); Ok("mua thi khoi tuoi", Roof.Wet(0)); Wet(g, false);
            // mở hạt giống
            string bad2 = ""; foreach (var c in Roof.All) { Life.Set("vh_n", c.need); if (!Roof.CanSeed(c)) bad2 += c.id + " "; if (c.need > 0) { Life.Set("vh_n", c.need - 1); if (Roof.CanSeed(c)) bad2 += c.id + "! "; } if (c.Flower ? Town.Def(c.id) == null || !Art.Has("props/room2-" + c.id) || Toys.Of(c.id) == null : Bag.Find(c.id) < 0) bad2 += c.id + "? "; } Ok("13 loai hat: mo dung luc, co mon that", bad2 == "" && Roof.All.Length == 13, bad2);
            // bông
            Life.Set("vh_n", 0); Life.Del("vc0"); Grow(0, 7, 1); s = Roof.Pick(g, 0); Ok("bong tro lan dau: dem chau ve phong", Town.Has("st-vantho") && s != null && !s.Contains("{"), s); Grow(0, 7, 1); m0 = g.money; s = Roof.Pick(g, 0); Ok("lan sau thi ban cho sap hoa", g.money == m0 + Roof.ByRow(7).seed * 3, s); int st = 0; for (int r = 7; r < 13; r++) { Grow(0, r, 1); Roof.Pick(g, 0); if (Town.Has(Roof.ByRow(r).id)) st++; } Ok("du sau chau bong", st == 6); g.LeaveHome(); g.EnterHome(); Clear(g); g.home.Refresh(); string no = ""; for (int r = 7; r < 13; r++) { string id = Roof.ByRow(r).id; if (Room.Stored(id)) Room.TakeOut(id); g.home.Refresh(); if (!g.home.TestUse(id)) no += id + " "; } Ok("chau bong trong phong bam duoc", no == "", no);
            // túi đầy
            Bag.Reset(); for (int i = 0; i < Bag.Defs.Length && Bag.FreeCells > 0; i++) if (i != b) Bag.Put(g, i, 1); Grow(1, 0, 1); Ok("tui day thi khong hai, cay con nguyen", Bag.FreeCells == 0 && Roof.Pick(g, 1) == null && Roof.Ripe(1), Bag.FreeCells + ""); Bag.Reset();
            // mua chậu
            m0 = g.money; int k = 0; while (Roof.BuyPot(g) && k < 20) k++; Ok("mua them duoc nam chau, het 250k", k == 5 && Roof.Pots == 8 && m0 - g.money == 250000, k + " " + (m0 - g.money)); for (int i = 0; i < 8; i++) Life.Del("vc" + i); Life.Set("vh_n", 18); for (int i = 0; i < 8; i++) Roof.Plant(g, Roof.Empty, Roof.All[i]); Ok("gieo kin tam chau", Roof.EmptyN == 0 && Roof.Empty == -1);
            // cảnh: bấm từng chậu
            var top = Top(g); for (int i = 0; i < 8; i++) Life.Set("vg" + i, 99999); Life.Set("vu0", RealTime.Min); int h0 = Life.N("vh_n"); top.TestDo("chau0"); Ok("bam mot chau la hai het", Life.N("vh_n") == h0 + 8, Life.N("vh_n") - h0 + ""); for (int i = 0; i < 8; i++) Life.Del("vc" + i); top.TestDo("chau3"); Ok("chau trong thi mo bang hat giong", g.ui.minigame is SeedScreen); var ss = (SeedScreen)g.ui.minigame; for (int i = 0; i < 4; i++) ss.Draw(g.ui, .02f); for (int i = 0; i < 8; i++) ss.TestSow(0); Ok("gieo het chau thi tu dong bang", g.ui.minigame == null && Roof.EmptyN == 0, Roof.EmptyN + ""); for (int i = 0; i < 8; i++) Life.Set("vw" + i, 0); top.TestDo("thung"); Ok("mot lan mua nuoc tuoi het", Roof.DryN == 0); Clear(g);
            Life.Set("vh_n", 19); Life.Del("kv:kv-binhtuoi"); Town.furn.Remove("kv-binhtuoi"); Market.Step(g); bool early = Life.N("kv:kv-binhtuoi") > 0; Life.Set("vh_n", 20); Market.Step(g); Ok("hai 20 lan: co Ut cho binh tuoi", !early && Life.N("kv:kv-binhtuoi") == 1);
            for (int i = 0; i < 8; i++) Life.Set("vg" + i, 99999); var row = Roof.AwayRow(g); Ok("mo lai game thi bao cay chin", row != null && !row.text.Contains("{") && Art.Has(row.icon), row?.text); for (int i = 0; i < 8; i++) Life.Del("vc" + i); Ok("khong co gi thi khoi bao", Roof.AwayRow(g) == null);
        }

        static void Folks(Game g)
        {
            // chìa khóa
            Fresh(g); Life.Del("st"); Life.Del("st_n"); g.day = 1; PhoneUI.inbox.Clear(); Roof.Tick(g); bool d1 = Roof.Open; g.EnterHome(); Clear(g); bool can = g.home.CanRoof; g.day = 2; Roof.Tick(g); Ok("ngay hai Di Nga dua chia khoa", !d1 && !can && Roof.Open && Mail(Lang.T("Dì Nga")) == 1 && g.home.CanRoof, d1 + " " + can + " " + Mail(Lang.T("Dì Nga"))); g.home.GoRoof(); Ok("len lan dau co nguoi dan", g.home.Top != null && g.ui.modal != null); Clear(g); g.home.LeaveRoof(); Ok("xuong lai phong", g.home.Top == null); g.LeaveHome(); Ok("roi nha thi khong con o tren", g.home == null);
            // đường đi
            foreach (int n in new[] { 0, 5 }) { Fresh(g); Life.Set("vp", n); var r = Top(g); Ok("cho dung nao cung dung duoc (" + (3 + n) + " chau)", r.TestStand() == "", r.TestStand()); Ok("tu cua di toi cho nao cung duoc (" + (3 + n) + " chau)", r.TestWay() == "", r.TestWay()); g.home.LeaveRoof(); }
            // ai lên lúc nào
            Fresh(g); Met(); g.day = 9; string who = "", miss = ""; var seen = new HashSet<string>(); foreach (var n in Roof.Folk) if (n.G == null) miss += n.key + " "; Ok("nguoi nao cung co trong so khach", miss == "" && Roof.Folk.Length == 17, miss + Roof.Folk.Length); float keepH = 0; for (float h = 4.3f; h < 28; h += .5f) { Hour(h); var a = Roof.Around(g, false); who += Mathf.FloorToInt(g.Hour) + ":" + a.Count + " "; foreach (var n in a) { seen.Add(n.key); if (Roof.Until(n, g.Hour) <= g.Hour) keepH++; } } Debug.Log("TEST so nguoi theo gio: " + who); Ok("ai cung co luc len (tru Chu Nam Leu cho ram)", seen.Count >= 16 && keepH == 0, seen.Count + "");
            Hour(20); var dk = Roof.Around(g, true); Ok("cup dien thi ca xom len", dk.Count >= 16, dk.Count + ""); foreach (var t in Guests.All) Life.Del("gs:" + t.key); dk = Roof.Around(g, true); Ok("van moi: gap duoc may nguoi o gan, khong gap nguoi la", dk.Count == 6 && !dk.Exists(n => n.key == "tu" || n.key == "lan"), dk.Count + "");
            // nói chuyện, cho rau
            Fresh(g); Met(); Hour(17); var top = Top(g); Give(("cai", 2), ("ca-chua", 1), ("kho-qua", 1)); top.TestFolks("ut"); int cb = Bag.Find("cai"), gp = Life.N("gp:ut"); top.TestTalk(0); Ok("noi chuyen co moi cho rau", g.ui.modal != null && g.ui.modal.buttons.Count == 3 && top.TestTalked(0), (g.ui.modal?.buttons.Count ?? -1) + ""); Click(g, 0); Ok("cho cai: bot mot bo, co cam on", Bag.n[cb] == 1 && Life.N("gp:ut") == gp + 1 && g.ui.modal != null); Clear(g); top.TestTalk(0); Ok("mot ngay cho mot lan", g.ui.modal != null && g.ui.modal.buttons.Count == 1); Clear(g); string s1 = Roof.Folk[3].say[0]; Ok("noi ba cau roi moi lap lai", Life.N("sn:ut") == 2);
            top.TestFolks("ut", "sau", "tit"); top.TestCome("nga"); for (int i = 0; i < 400; i++) top.Update(.05f); Ok("nguoi moi di tu cua toi cho dung", top.TestFolk == 4 || top.TestFolk == 3, top.TestFolk + ""); Clear(g);
            // dây phơi
            Fresh(g); Hour(10); top = Top(g); Ok("ban ngay thi phoi duoc", Roof.CanHang(g) && top.TestVerb("day") != null); top.TestDo("day"); Ok("phoi len day", Roof.Hung && !Roof.DryNow && Roof.DryLeft == 40, Roof.DryLeft + ""); Later(20); Wet(g, true); Roof.Tick(g); Ok("mua thi phoi lai tu dau", Roof.DryLeft == 40); Ok("mua: rut giup Di Nga", top.TestVerb("daynga") != null && top.TestDo("daynga") && Life.N("gdnga_n") == 1 && g.ui.modal != null); Clear(g); Ok("rut mot lan thoi", top.TestVerb("daynga") == null); Wet(g, false); Later(41); Ok("bon chuc phut thi kho", Roof.DryNow); top.TestDo("day"); Ok("rut vo", !Roof.Hung && Life.N("gd_r") == 1); Ok("mot ngay phoi mot lan", !Roof.CanHang(g));
            Hour(20); Life.Del("d:gd"); Ok("toi thi khong phoi", !Roof.CanHang(g)); Hour(9); int cash0 = g.money; for (int i = 0; i < 8; i++) { Life.Set("gd", 1); Life.Set("gd_at", RealTime.Min - 60); top.TestDo("day"); if (g.home.TestNoteText == null || g.home.TestNoteText.Contains("{")) Ok("cau trong tui quan", false, g.home.TestNoteText); } Ok("tam cau trong tui, hai lan co tien", Life.N("gd_r") == 9 && g.money > cash0 && g.money - cash0 <= 40000, Life.N("gd_r") + " " + (g.money - cash0));
            // chiếu, ghế, đèn, mèo
            Fresh(g); CatsIn("muop", "mun", "ba-tam", "sushi"); Hour(10); top = Top(g); Ok("ba con meo di theo", top.TestCats == 3); top.TestDo("chieu"); Ok("ban ngay nam ngo may", g.ui.minigame == null && top.Verb == Lang.T("Ngồi dậy"), top.Verb); g.home.LeaveRoof(); Hour(21); top = Top(g); top.TestDo("chieu"); Ok("ban dem nam ngam sao", g.ui.minigame is SkyScreen); Clear(g); top.TestFolks(); top.TestDo("ghe0"); Ok("ngoi ghe", top.Verb == Lang.T("Đứng dậy"), top.Verb); g.home.Snap(); int ph = Life.N("roofshot"); top.Draw(g.ui); Ok("chup hinh san thuong", Life.N("roofshot") == ph + 1); Clear(g);
            for (int i = 0; i < 1200; i++) top.Update(.05f); Ok("de mot phut khong loi", g.home.Top == top); // mèo leo lan can, bồ câu bay, bà con đi lên đi xuống
        }

        static void Power(Game g)
        {
            Fresh(g); Met(); Hour(20); Top(g); g.home.LeaveRoof(); Black(g); Ok("cup dien 12 toi 16 phut", CupDien.On && CupDien.Left >= CupDien.SHORT - 1 && CupDien.Left <= CupDien.LONG, CupDien.Left + ""); Ok("mon cam dien thi khong len, dai pin van nghe", CupDien.Block("quat") != null && CupDien.Block("den") != null && CupDien.Block("kv-dai") == null && CupDien.Block("den-bao") == null && CupDien.Block("guitar") == null);
            Town.furn.Add("quat"); g.home.Refresh(); g.home.TestUse("quat"); var top = Top(g); Ok("len san thuong gap ba nguoi", top.TestFolk == 3, top.TestFolk + ""); Ok("dem mot bua cup dien tren san thuong", Life.N("cd_roof") == 1); g.home.LeaveRoof(); Top(g); Ok("len lai trong cung bua thi khong dem them", Life.N("cd_roof") == 1); g.home.LeaveRoof(); Later(18); Ok("het gio thi co dien", !CupDien.On && CupDien.Block("quat") == null); CupDien.Tick(g, .1f); Ok("da don dep", Life.N("cd_on") == 0);
            // đang ngồi trên sân thượng thì cúp
            top = Top(g); top.TestFolks(); CupDien.Start(g); Clear(g); for (int i = 0; i < 700; i++) { top.Update(.05f); if (g.ui.modal != null) Clear(g); } Ok("dang o tren thi cup: dem luon, ba con keo len", Life.N("cd_roof") == 2 && top.TestFolk >= 2, Life.N("cd_roof") + " " + top.TestFolk); Steps(g); Ok("hai bua cup dien: Di Nga cho cay den bao", Life.N("kv:kv-dendong") == 1);
            // tự cúp: 6 ngày một lần, không quá dồn
            Later(30); CupDien.Tick(g, .1f); Fresh(g); Met(); g.EnterHome(); Clear(g); Hour(19.6f); g.day = 3; for (int i = 0; i < 60; i++) CupDien.Tick(g, 1); Ok("ba ngay dau khong cup", !CupDien.On); g.day = 9; Life.Del("st"); for (int i = 0; i < 60; i++) CupDien.Tick(g, 1); Ok("chua co chia khoa san thuong thi khong cup", !CupDien.On); Life.Set("st", 1); Wet(g, true); for (int i = 0; i < 60; i++) CupDien.Tick(g, 1); Ok("mua thi khong cup", !CupDien.On); Wet(g, false); for (int i = 0; i < 60; i++) CupDien.Tick(g, 1); Ok("lan dau chac chan co", CupDien.On && Life.N("cd_n") == 1);
            int hits = 0, tries = 0, near = 0; for (int d = 10; d < 1210; d++) { g.day = d; Life.Del("cd_on"); Life.Set("cd_end", 0); bool wait = d - Life.N("cd_d", -99) < CupDien.GAP; int n0 = Life.N("cd_n"); for (int i = 0; i < 48; i++) CupDien.Tick(g, 1); bool hit = Life.N("cd_n") > n0; if (wait) { if (hit) near++; } else { tries++; if (hit) hits++; } } float rate = hits / (float)Mathf.Max(1, tries); Ok("cach nhau it nhat 6 ngay pho, moi toi 35%", near == 0 && rate > .27f && rate < .43f, near + " " + rate); Debug.Log("TEST cup dien: " + hits + " lan trong 1200 ngay pho"); PhoneUI.inbox.Clear();
            Fresh(g); g.EnterHome(); Clear(g); Hour(19.6f); g.day = 9; Life.Set("cd_n", 1); CupDien.Start(g); Life.Set("cd_end", RealTime.Min - 600); PhoneUI.inbox.Clear(); CupDien.Tick(g, .1f); Ok("tat may qua bua cup: mo lai co dien san", !CupDien.On && Life.N("cd_on") == 0);
        }

        static void Fit(Game g)
        {
            Fresh(g); Met(); var u = g.ui; string x = SkyScreen.TestFit(u); Ok("chuyen sao, cau chi vua khung", x == "", x); x = ""; foreach (var c in Roof.All) { if (u.F10.Wrap(c.say, 400).Count > 2) x += c.id + " "; if (u.F10.Width(c.name) > 74) x += c.id + "! "; } Ok("the hat giong vua khung", x == "", x);
            x = ""; foreach (var it in Quen.All) { if (u.F10.Width(it.text) > 240) x += it.id + " "; if (u.F10.Width(it.how) > 540) x += it.id + "? "; } Ok("so lam quen 20 viec vua khung", x == "" && Quen.All.Length == 20 && Quen.Gifts.Length * Quen.STEP == 20, x);
            int L(string t, int w) => string.IsNullOrEmpty(t) ? 0 : u.F10.Wrap(t, w).Count;
            x = ""; foreach (var f in Town.Furn) { bool mk = f.set != null && f.set != "kv" && f.set != "st"; if (L(f.desc, mk ? 294 : 332) > 3) x += f.id + ":phong "; if (mk && (L(f.desc, 476) > 3 || L(f.desc, 206) > 6)) x += f.id + ":cho "; if (mk && L(Market.CarrierSays(f), 258) > 3) x += f.id + ":cho-hang "; }
            foreach (var b in Market.Sets) if (L(b.done, 206) > 6 || L(b.done, 258) > 7 || L(b.intro, 206) > 6) x += b.id + ":bo "; foreach (var k in Market.Keeps) if (L(k.say, 396) > 4 || L(k.say, 258) > 4) x += k.id + ":ky-vat "; Ok("chuyen mon do, loi nguoi ban vua khung", x == "", x);
            // đo thời gian vẽ
            float Ms(Action draw, int n) { draw(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < n; i++) draw(); return (float)w.Elapsed.TotalMilliseconds / n; }
            CatsIn("muop", "mun", "ba-tam"); Life.Set("vp", 5); for (int i = 0; i < 8; i++) Grow(i, i, 1); Hour(10); g.EnterHome(); Clear(g); g.home.Refresh(); float room = Ms(() => g.home.Draw(u), 40); var top = Top(g); top.TestFolks("ut", "sau"); float day = Ms(() => top.Draw(u), 40); Hour(21); float dem = Ms(() => top.Draw(u), 40); Clear(g); SkyScreen.TestNow = At(2027, 8, 5, 21); SkyScreen.Open(g); var s = (SkyScreen)u.minigame; float sky = Ms(() => { s.TestSpin(1); s.Draw(u, .001f); }, 40); Black(g); float milk = Ms(() => { s.TestSpin(1); s.Draw(u, .001f); }, 40), still = Ms(() => s.Draw(u, .001f), 40);
            Debug.Log("TEST mili giay moi khung: phong " + room + ", san thuong ngay " + day + ", dem " + dem + ", sao " + sky + ", song Ngan luc keo " + milk + ", nam yen " + still); Ok("ve khong nang hon phong qua ba lan", Mathf.Max(day, dem, sky, milk) < room * 3 + 1, room + " " + day + " " + dem + " " + sky + " " + milk);
        }

        // anh Chín Chắn: ngoài đường và màn live
        static string Said(Game g) => g.ui.modal == null || g.ui.modal.lines.Count == 0 ? "" : g.ui.modal.lines[0].text;
        static ChinChan.Cau Line(string key) => Array.Find(ChinChan.All, c => c.key == key);
        static void Chin(Game g)
        {
            Fresh(g); Met(); Happenings.Clear(); g.EnterHome(); g.LeaveHome(); Clear(g); string x = ""; foreach (var (h, w) in new[] { (8f, 0), (11.4f, 0), (12f, 1), (13.7f, 0), (18.8f, 0), (19.1f, 2), (21.8f, 2), (22.2f, 0), (2f, 0) }) { Hour(h); if (ChinChan.Window(g) != w || ChinChan.Outside(g) != (w == 0)) x += h + ">" + ChinChan.Window(g) + " "; } Ok("gio live trua, toi; ngoai gio thi dung duong", x == "", x);
            var keys = new HashSet<string>(); foreach (var c in ChinChan.All) if (!keys.Add(c.key) || string.IsNullOrEmpty(c.text) || c.text.Contains("{")) x += c.key + " "; Ok("cau nao cung co ma rieng", x == "" && ChinChan.Total == 63, x + ChinChan.Total); for (int m = 0; m < 4; m++) if (!Art.Has("people/portraits/portrait-" + ChinChan.Face(m))) x += ChinChan.Face(m); Ok("du bon khuon mat", x == "", x);
            // gặp ngoài đường
            var hd = Happenings.Of(ChinChan.ID); Hour(9); Ok("co trong chuyen ben duong", hd != null && hd.open != null && hd.can(g)); Hour(12); Ok("dang live thi khong dung duong", !hd.can(g)); Hour(9);
            Ok("dung ngay le duong", Happenings.Spawn(g, hd, new Vector2(g.P.x + 70, g.P.y - 20)) && Food.stops.Exists(z => z.kind == "hap" && z.id == ChinChan.ID)); Happenings.Enter(g, ChinChan.ID); Ok("lan dau tu gioi thieu", Said(g).Contains(Lang.T("Anh tên Chín")) || Said(g) == Said(g) && Life.N("chin_n") == 1 && Said(g) != "", Said(g)); Ok("moi ngay gap mot lan", Life.Today("hap:" + ChinChan.ID));
            int heard = 0; string all = ""; for (int i = 0; i < 6 && g.ui.modal != null && g.ui.modal.buttons.Count > 1; i++) { int b = g.ui.modal.buttons.FindIndex(q => q.Contains(Lang.T("Nghe thêm câu nữa"))); if (b < 0) break; Click(g, b); if (g.ui.modal == null) break; all += Said(g).Substring(0, Mathf.Min(14, Said(g).Length)) + "| "; if (g.ui.modal.buttons.Count > 1) heard++; } Ok("nghe them hai cau roi anh duoi di giao hang", heard == 2 && g.ui.modal != null && g.ui.modal.buttons.Count == 1, heard + " " + all); Clear(g); Ok("ghi lai cau da nghe", ChinChan.HeardN == 2 && ChinChan.Book.Count == 2, ChinChan.HeardN + "");
            void Meet(string want, string what) { Clear(g); ChinChan.Meet(g); Ok(what, Said(g) == Line(want).text, Said(g)); Clear(g); } void NewDay() { foreach (var c in ChinChan.All) Life.Del("d:chn:" + c.key); g.day++; }
            NewDay(); Life.Del("chd:ga"); Wet(g, true); Meet("mua", "mua thi noi chuyen mua"); NewDay(); Life.Del("chd:ga"); Wet(g, false); Hour(22.6f); foreach (var k in new[] { "kinh" }) Life.Mark("chn:" + k); Meet("khuya", "khuya thi duoi ve ngu"); NewDay(); Life.Del("chd:ga"); Hour(8); g.money = 20000; Meet("het", "het tien thi an ui"); g.money = 1000000;
            // trà đá
            NewDay(); Hour(9); Clear(g); ChinChan.Meet(g); int tb = g.ui.modal.buttons.FindIndex(q => q.Contains(Lang.T("Mời ảnh ly trà đá (3k)"))); Ok("co nut moi tra da", tb >= 0); Click(g, tb); Ok("tra da 3k, co cam on", g.money == 997000 && Said(g) != "", g.money + ""); Clear(g); g.money = 2000; ChinChan.Meet(g); Ok("khong du 3k thi khong moi", !g.ui.modal.buttons.Exists(q => q.Contains(Lang.T("Mời ảnh ly trà đá (3k)")))); Clear(g); g.money = 1000000;
            // khoe con gà
            Life.Set("ch:ga", 1); Life.Set("chd:ga", g.day - 1); bool had = Kitchen.known.Contains("ga-luoc"); Kitchen.known.Remove("ga-luoc"); NewDay(); Hour(9); Meet("ga2", "chua luoc ga thi hoi tham con ga"); ChinChan.Meet(g); Ok("chua luoc thi chua khoe duoc", !g.ui.modal.buttons.Exists(q => q.Contains(Lang.T("Khoe con gà mới luộc")))); Clear(g); Kitchen.known.Add("ga-luoc"); ChinChan.Meet(g); int gb = g.ui.modal.buttons.FindIndex(q => q.Contains(Lang.T("Khoe con gà mới luộc"))); Ok("luoc roi thi khoe", gb >= 0); Click(g, Mathf.Max(0, gb)); Ok("khoe xong co cau rieng, mot lan thoi", Life.N("chin_ga") == 1 && Said(g) != ""); Clear(g); ChinChan.Meet(g); Ok("khong khoe lai", !g.ui.modal.buttons.Exists(q => q.Contains(Lang.T("Khoe con gà mới luộc")))); Clear(g); if (!had) Kitchen.known.Remove("ga-luoc");
            Happenings.Clear(); Hour(9); int seen = 0; for (int i = 0; i < 40; i++) { Life.Del("d:hap:" + ChinChan.ID); string sh = ChinChan.Shout(g); if (sh.Length > 4) seen++; } Ok("cau goi", seen == 40);
            // live
            Fresh(g); Met(); g.day = 1; Hour(12); Ok("ngay dau chua live", !ChinChan.LiveNow(g)); g.day = 2; Ok("ngay hai co live", ChinChan.LiveNow(g)); PhoneUI.inbox.Clear(); Steps(g, 3); Ok("Long ru coi, mot tin thoi", Life.N("lv_hi") == 1 && Mail("Long") == 1, Mail("Long") + ""); Clear(g);
            LiveScreen.Open(g); var v = g.ui.minigame as LiveScreen; Ok("mo dung luc thi vo live", v != null && v.TestSt == 0 && v.TestSaid == ChinChan.Hi.V[0]); for (int i = 0; i < 4; i++) v.Draw(g.ui, .02f); for (int i = 0; i < 12; i++) v.TestKey(0); Ok("muoi hai tim thi cam on", v.TestHearts == 12 && v.TestSoon == 1, v.TestHearts + " " + v.TestSoon); v.TestNext(); Ok("cau cam on tim", v.TestSaid == ChinChan.Tim);
            for (int i = 0; i < 3; i++) { v.TestKey(1); int n = v.TestAskN; v.TestKey(0); v.TestNext(); if (n != 3) Ok("ba cau de chon", false, n + ""); } v.TestKey(1); Ok("hoi ba lan roi nhuong nguoi khac", v.TestAskN == 0); int cash = g.money; v.TestKey(2); Ok("tang tra 3k", v.TestTea && g.money == cash - 3000); v.TestNext(); v.TestKey(2); v.TestNext(); Ok("ly thu hai anh khong nhan, khong tru tien", g.money == cash - 3000 && v.TestSaid == ChinChan.Enough, v.TestSaid);
            v.TestKey(3); v.TestKey(3); Ok("theo doi mot lan, anh cam on", Life.N("lv_fl") == 1 && v.TestSoon == 1); v.TestNext(); Ok("cau cam on theo doi", v.TestSaid == ChinChan.Thanks); int hb = v.TestHearts; v.TestTap(90, 150); Ok("cham vo hinh la tha tim", v.TestHearts == hb + 1); v.TestRun(12); Ok("binh luan chay deu", v.TestChat > 8, v.TestChat + ""); int guard = 0; while (v.TestSt == 0 && guard++ < 40) v.TestNext(); Ok("sau sau cau thi het buoi", v.TestSt == 1 && v.TestStep == 6 && v.TestFresh == 6 && ChinChan.HeardN == 6, v.TestStep + " " + v.TestFresh + " " + ChinChan.HeardN); for (int i = 0; i < 3; i++) v.Draw(g.ui, .3f); v.TestKey(-1); Ok("dong lai", g.ui.minigame == null && Life.N("lv_n") == 1); Ok("coi roi thi thoi live", !ChinChan.LiveNow(g)); PhoneUI.inbox.Clear(); Steps(g, 3); Ok("khong nhac lai", PhoneUI.inbox.Count == 0, PhoneUI.inbox.Count + "");
            LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; Ok("mo lai thi vo trang cua anh", v.TestSt == 2); for (int p = 0; p * LiveScreen.PER < ChinChan.Total; p++) { v.TestPage(p); v.Draw(g.ui, .02f); } int first = Array.FindIndex(ChinChan.All, c => Life.N("ch:" + c.key) > 0), none = Array.FindIndex(ChinChan.All, c => Life.N("ch:" + c.key) == 0); v.TestOpen(none); Ok("cau chua nghe thi khong mo duoc", v.TestSt == 2); v.TestOpen(first); v.Draw(g.ui, .02f); Ok("bam mot o thi coi lai cau do", v.TestSt == 3 && v.TestClip == first && v.TestSaid == ChinChan.All[first].text); var went = new HashSet<int>(); for (int i = 0; i < 6; i++) { went.Add(v.TestClip); v.TestStepClip(1); v.Draw(g.ui, .02f); } Ok("qua lai du sau clip roi vong ve", went.Count == 6 && v.TestClip == first, went.Count + " " + v.TestClip); v.TestBack(); Ok("lui ve trang", v.TestSt == 2); v.TestBack(); Ok("dong trang", g.ui.minigame == null); Clear(g); Hour(20); Ok("toi lai co buoi moi", ChinChan.LiveNow(g)); LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; guard = 0; while (v.TestSt == 0 && guard++ < 40) v.TestNext(); Ok("buoi thu hai het pin", v.TestDark && v.TestSt == 1); Clear(g);
            // vào giữa chừng rồi thoát: vô lại vẫn còn live
            g.day++; Hour(12); LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; v.TestNext(); v.TestNext(); Clear(g); Ok("thoat giua chung thi vo lai duoc", ChinChan.LiveNow(g)); LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; Ok("vo lai thi anh chao kieu khac", v.TestSaid == ChinChan.Again); Clear(g);
            // nghe hết được không
            Fresh(g); Met(); Town.furn.Add("meo-muop"); g.day = 3; Life.Set("gs:long", 2); float[] road = { 9, 10.6f, 14.2f, 16, 22.7f }; int days = 0; for (; days < 90 && ChinChan.HeardN < ChinChan.Total; days++) { g.day++; foreach (var c in ChinChan.All) Life.Del("d:chn:" + c.key); foreach (float h in new[] { road[days % 5], days % 2 == 0 ? 12f : 20 }) { Hour(h); Wet(g, days % 4 == 1 && h == 9); g.money = days % 5 == 2 ? 30000 : 900000; if (ChinChan.Window(g) > 0) { LiveScreen.Open(g); v = g.ui.minigame as LiveScreen; for (int i = 0; v != null && v.TestSt == 0 && i < 40; i++) v.TestNext(); } else { ChinChan.Meet(g); for (int i = 0; i < 3 && g.ui.modal != null; i++) { int b = g.ui.modal.buttons.FindIndex(q => q.Contains(Lang.T("Nghe thêm câu nữa"))); if (b < 0) break; Click(g, b); } } Clear(g); } } string left = ""; foreach (var c in ChinChan.All) if (Life.N("ch:" + c.key) == 0) left += c.key + " "; Ok("nghe het duoc 63 cau", left == "" && days > 4, days + " ngay, con: " + left); Debug.Log("TEST nghe het sau " + days + " ngay pho"); Wet(g, false);
            x = LiveScreen.TestFit(g.ui); Ok("cau nao cung vua khung", x == "", x); x = ""; foreach (var c in ChinChan.All) if (Art.F13.Wrap(c.text, 430).Count > 6) x += c.key + " "; Ok("khung thoai khong qua hai trang", x == "", x);
            Hour(12); Life.Del("lv_s"); g.EnterHome(); Clear(g); LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; v.TestRun(5); v.Draw(g.ui, .02f); var w0 = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) v.Draw(g.ui, .001f); float ms = (float)w0.Elapsed.TotalMilliseconds / 40; Debug.Log("TEST mili giay moi khung: live " + ms); Ok("ve live khong nang", ms < 14, ms + ""); Clear(g);
            // chữ chạy có nghỉ ở dấu câu, bấm một cái là hiện hết; câu "mười chín người" thì phòng im thiệt cho tới khi có người đáp
            Life.Del("lv_s"); LiveScreen.Open(g); v = (LiveScreen)g.ui.minigame; v.TestLine("diaga", 0); v.TestRun(2); float t0 = v.TestTy; Ok("cau dai nhat van nam gon trong khung", v.TestLines <= 7 && v.TestTyping, v.TestLines + ""); Ok("toi dau cau thi nghi mot nhip", t0 > 20 && t0 < 66, t0 + ""); v.TestSkip(); Ok("bam thi hien het cau", !v.TestTyping && v.TestSaid == Line("diaga").text); v.TestLine("diaga", 0); v.TestRun(8); Ok("de yen cung tu chay het cau", !v.TestTyping && v.TestSaid == Line("diaga").text);
            v.TestLine("muoichin"); int cn = v.TestChat; v.TestRun(.7f); Ok("muoi chin nguoi coi, khong ai noi gi", v.TestViewers == 19 && v.TestHush && v.TestChat == cn, v.TestViewers + " " + v.TestChat); v.TestRun(3); Ok("co nguoi dap thi phong noi lai", !v.TestHush && v.TestChat > cn, v.TestChat + ""); Clear(g);
            Life.Del("lv_s"); Hour(12); Ok("cau live moi toi chi noi buoi toi", !Line("hu").can(g)); Hour(20); Ok("toi thi noi duoc", Line("hu").can(g)); foreach (var c in new[] { "diaga", "muoichin", "dungsai", "hu", "bamuoi", "baoviec", "truocsau" }) if (Line(c).at != ChinChan.LIVE) x += c; Ok("cau nhac mam com thi chi noi tren live", x == "", x);
            // Long hay nói theo
            var lg = Array.Find(Roof.Folk, n => n.key == "long"); Ok("Long co them cau", lg.say.Length == 5 && lg.gifts.Length == 2); var tl = Array.Find(Guests.All, t => t.key == "long"); Ok("Long ghe phong co them cau", tl.chat.Length == 5 && tl.note.Length == 3);
            Fresh(g); Met(); Hour(14); var top = Top(g); var th = new HashSet<string>(); for (int i = 0; i < 3; i++) { Give(("cai", 1)); Life.Del("d:stcho:long"); top.TestFolks("long"); top.TestTalk(0); Click(g, 0); th.Add(Said(g)); Clear(g); } Ok("cho rau ba lan, ba cau khac nhau", th.Count == 3, th.Count + "");
        }

        public static void Scene(Game g, string s)
        {
            string k = s.Substring(4); Shot.At(g, 10f); Fresh(g); g.money = 3450000; UnityEngine.Random.InitState(7); Met(); Town.furn.Add("giuong"); Town.furn.Add("den-cay");
            if (k == "may-giao")
            {
                g.EnterHome(); g.LeaveHome(); Clear(g); for (int n = 0; n < 3; n++) { Order far = null; for (int i = 0; i < 40; i++) { var o = g.orders.NewOffer(); if (o != null && (far == null || (o.name + o.c.addr + o.From).Length > (far.name + far.c.addr + far.From).Length)) far = o; } g.orders.offers.Clear(); g.orders.offers.Add(far); g.orders.Accept(0); } for (int i = 0; i < g.orders.active.Count; i++) if (i < 2) g.orders.active[i].stage = Order.DELIVER; return;
            }
            if (k == "may-lac" || k == "may-album")
            {
                CatsIn("muop", "mun"); Life.Set("cm_n", 4); Life.Set("cm_f", 187); if (k == "may-lac") CatStray.Leave(g, new List<CatDef>(Array.FindAll(Shipper.Cats.All, c => c.id == "muop" || c.id == "mun")), g.day, Maps.cur); g.EnterHome(); Clear(g); g.ui.phoneOpen = true; PhoneUI.app = k == "may-lac" ? PhoneUI.TODAY : PhoneUI.ALBUM; return;
            }
            if (k.StartsWith("live"))
            {
                CatsIn("muop"); Hour(k.Contains("toi") || k.Contains("pin") ? 20.2f : k.Contains("nghi") ? 15 : 12.1f); if (k.Contains("pin")) Life.Set("lv_n", 1); int hn = 0; foreach (var c in ChinChan.All) { if (k.Contains("moi") || hn++ > 6) break; Life.Set("ch:" + c.key, 1); Life.Set("chd:" + c.key, g.day - hn); } g.EnterHome(); Clear(g);
                if (k.Contains("phone")) { g.ui.phoneOpen = true; PhoneUI.app = PhoneUI.HOME; return; }
                LiveScreen.Open(g); var v = (LiveScreen)g.ui.minigame; if (v.TestSt != 0) { if (k.Contains("clip")) { v.TestOpen(0); v.TestType(); } return; } if (k.Contains("theo")) Life.Set("lv_fl", 1); v.TestRun(k.Contains("dau") ? 2 : 14); if (k.Contains("dau")) return;
                if (k.Contains("dai")) v.TestLine("diaga", k.Contains("nua") ? .4f : 1); else if (k.Contains("muoichin")) { v.TestLine("muoichin"); if (k.Contains("dap")) v.TestRun(3.4f); } else if (k.Contains("trua")) { v.TestLine("ga"); v.TestRun(1.4f); for (int i = 0; i < 4; i++) v.TestKey(0); } else if (k.Contains("toi")) { v.TestLine("kinh"); v.TestRun(1.4f); for (int i = 0; i < 6; i++) v.TestKey(0); } else if (k.Contains("hoi")) { v.TestLine("ngheo"); v.TestKey(1); } else if (k.Contains("dap")) { v.TestKey(1); v.TestKey(1); v.TestNext(); v.TestType(); } else if (k.Contains("tra")) { v.TestKey(2); v.TestNext(); v.TestType(); v.TestTeaT(k.Contains("sau") ? 5 : 1.2f); } else for (int i = 0; i < 40 && v.TestSt == 0; i++) v.TestNext();
                return;
            }
            if (k.StartsWith("sao"))
            {
                CatsIn("muop", "mun"); if (k.Contains("cup")) Black(g); foreach (var id in new[] { "cay", "lang", "m" }) if (k != "sao" && !k.Contains("cay")) Life.Set("sao:" + id, 5); Top(g); SkyScreen.Open(g); var w = (SkyScreen)g.ui.minigame; w.Draw(g.ui, .02f);
                switch (k)
                {
                    case "sao-dong": w.TestLook(95, 30); break; case "sao-bac": w.TestLook(0, 20); break; case "sao-nam": w.TestLook(180, 26); break; case "sao-tay": w.TestLook(270, 24); break; case "sao-dinh": w.TestLook(90, 70); break; case "sao-cup": w.TestLook(300, 40); break; case "sao-cup-dong": w.TestLook(95, 34); break;
                    case "sao-cay": w.TestLookAt("cay"); break; case "sao-noi": w.TestLookAt("cay"); w.TestLines("cay"); break; case "sao-ke": w.TestLookAt("rua"); w.TestStory("rua"); break; case "sao-so": foreach (var id in new[] { "rua", "bac", "thap", "meo", "ngan", "sa", "vit", "chuc" }) Life.Set("sao:" + id, 3); w.TestBook(); break;
                    case "sao-uoc": Life.Del("sao:sa"); w.TestMeteor(); break; case "sao-ten": w.TestLines("meo"); w.TestNext(); w.TestNext(); break;
                    case string z when z.StartsWith("sao-ngo-"): w.TestLookAt(z.Substring(8)); break;
                }
                return;
            }
            if (k == "hat") { Life.Set("vh_n", 7); Life.Set("vh:3", 3); Life.Set("vh:7", 1); Grow(0, 3, .5f); Top(g); SeedScreen.Open(g); ((SeedScreen)g.ui.minigame).TestSel(3); return; }
            CatsIn("muop", "mun", "ba-tam"); Life.Set("vp", k == "it" ? 0 : 5); int[] rows = { 0, 1, 2, 3, 4, 5, 6, 7 }; if (k == "bong") rows = new[] { 7, 8, 9, 10, 11, 12, 5, 2 };
            if (k != "it") for (int i = 0; i < 8; i++) Grow(i, rows[i], k == "lon" ? .15f + i * .11f : i % 3 == 2 ? .6f : 1, i % 2 == 0); else Grow(0, 0, .5f);
            if (k.StartsWith("mua")) { g.weather.planned = true; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = 29; g.weather.rain = .6f; }
            Life.Set("gd", 1); Life.Set("gd_k", 2); Life.Set("gd_at", RealTime.Min - 60); if (k == "cup") Black(g);
            if (k == "phong-cup") { Black(g); g.EnterHome(); Clear(g); return; } if (k == "phong") { g.EnterHome(); Clear(g); return; }
            var r = Top(g); r.TestCat(0, 418, 138, Cats.SIT, true); r.TestCat(1, 300, 250, Cats.LICK, false); r.TestCat(2, 90, 262, Cats.SLEEP, false);
            switch (k)
            {
                case "dem": case "toi": r.TestFolks("duy", "my", "thao"); r.TestAt(300, 306); break; case "cup": r.TestFolks("sau", "nga", "bena", "long", "tit"); r.TestAt(300, 306); break; case "ngay": Hour(14); r = Top(g); r.TestFolks("long"); r.TestAt(370, 248); break; case "chieu": r.TestFolks("sau", "phuc", "bena"); r.TestAt(456, 251); break;
                case "noi": Give(("cai", 2), ("ca-chua", 3)); r.TestFolks("ut"); r.TestTalk(0); break; case "mua": r.TestFolks(); r.TestAt(290, 250); break; case "nam": r.TestDo("chieu"); break; case "ngoi": r.TestFolks("nga"); r.TestDo("ghe1"); break; case "hai": r.TestDo("chau0"); break; case "tuoi": r.TestDo("thung"); break; case "len": r.TestFolks(); r.TestCome("ut"); r.TestAt(240, 250); break;
                case "anh": g.home.Snap(); break; default: r.TestAt(222, 308); break;
            }
        }
    }
}
#endif
