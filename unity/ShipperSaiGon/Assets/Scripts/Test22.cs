#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra và cảnh chụp thử của bản 2.1 đợt 2: đồ trong phòng xài được (gọi từ Shot.cs: -shot selftest4, m22-*). Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Test22
    {
        static int bad, all;
        static void Ok(string n, bool b, string more = "") { all++; if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        static void Fresh(Game g) { if (g.home != null) g.LeaveHome(); Toys.Leave(); Life.Import(null); Gallery.Reset(); Town.furn.Clear(); Clear(g); g.money = 100000000; Life.Set("rent_city", 1); Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("mk_hi", 1); Life.Set("del", 37); }
        static void Have(params string[] ids) { foreach (var id in ids) { Town.furn.Add(id); if (Town.Def(id)?.set != null) Room.AutoPlace(id); } }
        static void HaveSet(string set) { foreach (var f in Market.OfSet(set)) { Town.furn.Add(f.id); Room.AutoPlace(f.id); } }
        static void Home(Game g) { if (g.home == null) g.EnterHome(); Clear(g); g.home.Refresh(); }
        // chạy phòng n giây, không vẽ
        static void Run(Game g, float sec) { for (float t = 0; t < sec; t += .05f) { if (g.ui.modal != null) { Debug.Log("TEST (hop thoai mo ra: " + g.ui.modal.title + ")"); g.ui.modal = null; } if (g.home != null && g.ui.minigame == null) g.home.Update(.05f); Toys.Timers(.05f); } }

        /// <summary>selftest4: hết các phần; selftest4-nhac, -do, -den, -meo, -game, -ve, -ho: chạy riêng một phần cho lẹ</summary>
        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f);
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } }
            Part("oq", "o an quan", () => OQuan(g)); Part("nhac", "bai nhac", SongData); Part("nhac", "nhac cu", () => Instruments(g)); Part("do", "do xai duoc", () => Things(g)); Part("den", "den", () => Lights(g)); Part("meo", "meo", () => CatSeats(g)); Part("game", "may game", () => Arcade(g)); Part("den", "ky vat", () => Keep(g)); Part("ve", "ve tranh", () => Paint(g)); Part("ve", "tang tranh", () => GivePics(g)); Part("ho", "ho ca", () => Fishes(g)); Part("ghe", "meo ghe phong", () => Visitors(g)); Part("dai", "dai khuya", () => Radio(g)); Part("vong", "vong co", () => Collars(g)); Part("khoe", "khoe phong", () => Posts(g)); Part("veke", "ve ke bang phan", () => Doodles(g));
            Debug.Log("TEST XONG 2.1b " + part + " hong=" + bad + " tong=" + all);
        }

        static void SongData()
        {
            string s = ""; int lo = 999, hi = 0;
            foreach (var x in Songs.All)
            {
                float need = x.pick + x.chords.Length * x.cb; foreach (var n in x.notes) { lo = Mathf.Min(lo, n.midi); hi = Mathf.Max(hi, n.midi); if (n.len <= 0) s += x.id + ":do dai "; }
                if (Mathf.Abs(need - x.Len) > .01f) s += x.id + " giai dieu " + x.Len + " hop am " + need + "; "; if (x.rows.Count < 2 || x.rows.Count > 6) s += x.id + ":hang ";
            }
            Ok("14 bai, giai dieu khop hop am", Songs.All.Length == 14 && s == "", s); Ok("not nao cung co phim", lo >= 60 && hi <= 81, lo + ".." + hi);
        }

        static void Instruments(Game g)
        {
            Fresh(g); Have("nhac-piano", "nhac-organ", "choi-dan", "nhac-trong", "guitar", "nhac-dien", "trong"); Home(g);
            foreach (var id in NhacScreen.Ids) { NhacScreen.Open(g, id); Ok("mo duoc " + id, g.ui.minigame is NhacBase); g.ui.minigame.Draw(g.ui, .02f); g.ui.minigame.Draw(g.ui, .02f); g.ui.minigame.Draw(g.ui, .02f); }
            // tập theo: đánh đúng hết thì thuộc, đánh sai thì đứng yên
            NhacScreen.Open(g, "nhac-piano"); var p = (NhacScreen)g.ui.minigame; int n0 = Synth.played;
            for (int i = 0; i < Songs.All.Length; i++)
            {
                p.TestSel(i); p.TestState(2); int at = p.TestState(-1); p.TestHit(p.TestNext % 12 == 0 ? 62 : 60); if (p.TestState(-1) != at) Ok("bam sai thi dung yen", false, Songs.All[i].id);
                p.Draw(g.ui, .02f); for (int k = 0; k < Songs.All[i].notes.Count; k++) p.TestHit(Songs.All[i].notes[k].midi);
            }
            Ok("hang not nao cung nam trong khung", p.TestFit);
            Ok("danh het 14 bai: thuoc het", Songs.Known == 14, Songs.Known + ""); Ok("co phat tieng", Synth.played > n0 + 300, (Synth.played - n0) + "");
            Ok("thuoc nam bai thi Duy nhan mot lan", Mail("Duy") == 1, Mail("Duy") + "");
            // bài tự chế, làm chuông
            Songs.Keep(new List<(int, float)> { (60, 0), (64, .3f), (67, .25f), (72, 4) }, Synth.PIANO); Ok("bai tu che nho dung", Songs.MineN == 4 && Songs.MineAt(1).midi == 64 && Mathf.Abs(Songs.MineAt(1).wait - .3f) < .011f && Songs.MineAt(3).midi == 72);
            Ok("chua bat chuong thi khong keu", !Songs.PlayRing()); Songs.Ring = true; n0 = Synth.played; bool r = Songs.PlayRing(); for (int i = 0; i < 60; i++) Toys.Timers(.05f); Ok("chuong bao tin keu 4 not", r && Synth.played == n0 + 4, (Synth.played - n0) + ""); Songs.Ring = false;
            // nghe mẫu chạy hết rồi tự dừng
            p.TestSel(0); p.TestState(1); for (int i = 0; i < 1400 && p.TestState(-1) >= 1000; i++) { p.Draw(g.ui, .05f); Toys.Timers(.05f); } Ok("nghe mau: tu dung khi het bai", p.TestState(-1) < 1000, p.TestState(-1) + "");
            DrumScreen d = null; int dk = 0; foreach (var id in new[] { "nhac-trong", "trong" }) { NhacScreen.Open(g, id); d = (DrumScreen)g.ui.minigame; for (int s = 0; s < (id == "nhac-trong" ? 3 : 2); s++) { d.TestMode(2, s); for (int k = 0; k < 40 && DrumScreen.Known <= dk; k++) d.TestHit(d.TestNext); dk = DrumScreen.Known; } }
            Ok("thuoc het nam dieu trong", DrumScreen.Known == DrumScreen.Total, DrumScreen.Known + "/" + DrumScreen.Total);
            NhacScreen.Open(g, "guitar"); var gt = (GuitarScreen)g.ui.minigame; for (int s = 0; s < GuitarScreen.Total; s++) { gt.TestMode(2, s); int k0 = GuitarScreen.Known; for (int k = 0; k < 20 && GuitarScreen.Known == k0; k++) gt.TestHit(gt.TestNext); }
            Ok("thuoc het vong hop am", GuitarScreen.Known == GuitarScreen.Total); Clear(g);
            // loa: qua hết danh sách rồi về tự chạy
            Have("nhac-loa"); var seen = new HashSet<string>(); int nx = 0; for (; nx < 20; nx++) { string s = Music.RoomNext(); if (s == null) break; seen.Add(s); } Ok("loa: 12 bai roi ve tu chay", nx == 12 && seen.Count == 12, nx + " " + seen.Count);
        }
        static int Mail(string from) { int n = 0; foreach (var m in PhoneUI.inbox) if (m.from == from) n++; return n; }

        static void Things(Game g)
        {
            Fresh(g); string miss = "", noRoom = "", noSay = "", noStand = "", err = ""; int used = 0;
            foreach (var id in Toys.Ids) if (Town.Def(id) == null) miss += id + " "; Ok("mon nao trong bang cung co that", miss == "", miss);
            string left = ""; foreach (var f in Market.Items) if (Toys.Of(f.id) == null) left += f.id + " "; foreach (var k in Market.Keeps) if (Toys.Of(k.id) == null) left += k.id + " "; Ok("mon Cho Do Cu, ky vat nao cung co tro", left == "", left);
            left = ""; foreach (var f in Town.Furn) if (Toys.Of(f.id) == null && !f.id.StartsWith("meo-")) left += f.id + " "; Debug.Log("TEST mon cu khong bam xai duoc: " + left);
            Life.Set("rooms", 3); Life.Set("cat:muop", 3); Town.furn.Add("meo-muop"); Life.Mark("catate:muop"); g.EnterHome(); Clear(g);
            foreach (var id in new List<string>(Toys.Ids))
            {
                foreach (var f in Town.All) if (!f.id.StartsWith("meo-")) Town.furn.Remove(f.id); foreach (var k in new[] { "rm:", "fx:", "fy:", "fz:" }) Life.Del(k + id);
                Town.furn.Add(id); g.home.Go(1); g.home.Go(2); Room.TakeOut(id); g.home.Refresh(); if (Room.Items().Find(z => z.key == id) == null) { noRoom += id + " "; continue; }
                if (!g.home.TestStand(id)) noStand += id + " ";
                try
                {
                    for (int k = 0; k < 7; k++)
                    {
                        if (!g.home.TestUse(id)) { noRoom += id + "? "; break; }
                        used++; bool scr = g.ui.minigame != null; if (scr) { g.ui.minigame.Draw(g.ui, .02f); Clear(g); } else if (string.IsNullOrEmpty(g.home.TestNoteText) && !g.home.Busy && !Toys.IsLamp(id) && id != "tap-bao" && id != "mo-bongbay") noSay += id + " ";
                        Run(g, k == 0 ? 13 : .6f); g.home.EndDoing();
                    }
                }
                catch (Exception e) { err += id + ": " + e.Message + " " + e.StackTrace.Split('\n')[0] + "; "; Clear(g); }
            }
            Ok("mon nao cung bay ra, xai duoc", noRoom == "" && used > 400, noRoom + used); Ok("mon nao cung co cho dung", noStand == "", noStand); Ok("xai mon nao cung thay gi do", noSay == "", noSay); Ok("xai khong loi", err == "", err);
            Ok("dem du so mon da xai thu", Toys.Tried == Toys.Ids.Count, Toys.Tried + "/" + Toys.Ids.Count);
            // mỗi ngày phố một lần
            Town.furn.Clear(); Have("caphe-quay"); g.home.Refresh(); g.day++; Life.Del("xt:caphe-quay"); g.home.TestUse("caphe-quay"); string a = g.home.TestNoteText; g.home.TestUse("caphe-quay"); Ok("ca phe moi ngay mot ly", a != g.home.TestNoteText && (Lang.En || g.home.TestNoteText.Contains("Bữa nay uống rồi")), g.home.TestNoteText);
            g.day++; g.home.TestUse("caphe-quay"); Ok("sang ngay pha duoc nua", Lang.En || !g.home.TestNoteText.Contains("Bữa nay uống rồi"));
            // chạy bộ: đứng trên máy, thôi thì về chỗ cũ, cộng mét
            Have("tap-chay"); g.home.Refresh(); int m0 = Life.N("chay_m"); g.home.TestUse("tap-chay"); var at = g.home.Feet; bool busy = g.home.Busy; Run(g, 10); g.home.EndDoing(); Ok("chay bo 10 giay duoc chung 32 met", busy && Life.N("chay_m") - m0 >= 30 && Life.N("chay_m") - m0 <= 34 && g.home.Feet != at, (Life.N("chay_m") - m0) + "");
            // bản thường không có gì đổi
            g.challenge = true; Ok("che do thu thach: khong xai do", Toys.Of("nhac-piano") == null); g.challenge = false;
        }

        static void Lights(Game g)
        {
            Fresh(g); Have("den-cay", "be-ca"); Home(g); Shot.At(g, 22f);
            var c = g.ui.c; c.Fill(0, 0, Ui.SW, Ui.SH, new Color32(200, 180, 160, 255)); Toys.Night(c, .55f); int bri(int x, int y) { var p = c.buf[y * Ui.SW + x]; return p.r + p.g + p.b; }
            var it = Room.Items().Find(z => z.key == "den-cay"); int lx = 107 + it.Pos.x / 3 * 2, ly = 60 + (it.Pos.y / 3 - 25) * 2; int on = bri(lx, ly), far = bri(2, 2);
            Ok("quanh den sang hon ngoai ria", on > far + 120, on + " " + far); g.home.TestUse("den-cay"); Ok("bam la tat den", !Toys.Lit("den-cay")); c.Fill(0, 0, Ui.SW, Ui.SH, new Color32(200, 180, 160, 255)); Toys.Night(c, .55f); Ok("tat roi thi toi lai", bri(lx, ly) < on - 100, bri(lx, ly) + " " + on);
            g.home.TestUse("den-cay"); Ok("bam nua la sang", Toys.Lit("den-cay"));
            var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 60; i++) Toys.Night(c, .55f); Debug.Log("TEST phu toi co den: " + (sw.ElapsedMilliseconds / 60f).ToString("0.00") + " ms mot khung");
        }

        static void CatSeats(Game g)
        {
            Fresh(g); foreach (var id in new[] { "muop", "mun" }) { Town.furn.Add("meo-" + id); Life.Mark("catate:" + id); } Have("nhac-piano", "ke-sach", "mo-tham"); Home(g);
            RoomCats.TestOff(); Ok("meo di toi roi nhay len dan", RoomCats.TestGo("muop", "nhac-piano")); int got = 0; string why = ""; for (int sd = 0; sd < 12; sd++) { UnityEngine.Random.InitState(sd); RoomCats.TestOff(); RoomCats.TestGo("muop", "nhac-piano"); string last = ""; for (int i = 0; i < 900 && RoomCats.SeatOf("muop") == null; i++) { Run(g, .05f); string s = RoomCats.TestInfo("muop"); if (s.Contains("seat=-")) break; last = s; } if (RoomCats.SeatOf("muop") == "nhac-piano") got++; else why += sd + ": " + last + " => " + RoomCats.TestInfo("muop") + "; "; }
            Ok("di toi noi, nam duoc tren dan", got == 12, got + "/12 " + why); RoomCats.TestOff(); RoomCats.TestSeat("muop", "nhac-piano");
            Ok("con khac khong gianh cho", !RoomCats.TestSeat("mun", "nhac-piano")); var p = Room.Items().Find(z => z.key == "nhac-piano").Pos; Room.Save("nhac-piano", p + new Vector2Int(-60, 30)); Run(g, 1); Ok("doi dan di thi meo nhay xuong", RoomCats.SeatOf("muop") == null);
            Ok("nam ke sach", RoomCats.TestSeat("mun", "ke-sach")); RoomCats.Startle(); Run(g, 1); Ok("giat minh thi nhay xuong", RoomCats.SeatOf("mun") == null);
            int on = 0; for (int i = 0; i < 40; i++) { RoomCats.TestSeat("mun", null); if (RoomCats.SeatOf("mun") != null) on++; } Ok("luc nao cung kiem duoc cho nam", on == 40, on + "");
            Life.Del("d:catate:mun"); g.home.StartFeed(); Run(g, 1); Ok("toi bua an thi leo xuong", RoomCats.SeatOf("mun") == null); g.home.feed = false;
            // năm phút trong phòng: không lỗi, có lúc nằm trên đồ
            int up = 0; for (int i = 0; i < 6000; i++) { g.home.Update(.05f); Toys.Timers(.05f); if (i % 20 == 0 && (RoomCats.SeatOf("muop") != null || RoomCats.SeatOf("mun") != null)) up++; if (g.ui.modal != null) g.ui.modal = null; } Ok("nam phut: meo co leo len do", up > 20, up + "/300");
        }

        static void Arcade(Game g)
        {
            Fresh(g); Have("game-thung", "game-dua", "game-tv", "tap-ro", "game-bida"); Home(g); int money = g.money, tk = Season.Tickets;
            foreach (var id in ArcadeScreen.Ids) { ArcadeScreen.Open(g, id); for (int i = 0; i < 4; i++) g.ui.minigame.Draw(g.ui, .02f); Ok("mo duoc " + id, g.ui.minigame != null); Clear(g); ArcadeScreen.Playing = false; }
            var a = ArcadeScreen.TestNew(g, "game-thung"); a.TestDone(0, 8, 0); a.TestDone(0, 5, 0); Ok("xep gach: giu diem cao nhat", Life.N("gm:brick") == 8 && Life.N("gmn:brick") == 2); a.TestDone(2, 1, 21.3f); a.TestDone(2, 1, 25); a.TestDone(2, 0, 3); Ok("bat ga: giu gio it nhat, thua khong tinh", Life.N("gm:ga") == 2130, Life.N("gm:ga") + "");
            var r = ArcadeScreen.TestNew(g, "game-dua"); r.TestDone(0, 1, 24); Ok("chua qua thang Bo", Life.N("bo") == 0); r.TestDone(0, 1, 19.5f); Ok("qua mat thang Bo: anh Tin nhan mot lan", Life.N("bo") == 1 && Mail(Lang.T("Anh Tín")) == 1); r.TestDone(0, 1, 18); Ok("lan sau khong nhan nua", Mail(Lang.T("Anh Tín")) == 1);
            Ok("choi khong duoc tien, khong duoc ve", g.money == money && Season.Tickets == tk);
            // bi-da: máy đánh thử tới khi hết trái, trái không văng ra ngoài
            Clear(g); int shots = -1; var b = new Billiard(n => shots = n); var R = new System.Random(3); for (int i = 0; i < 400 && b.Left > 0; i++) { b.Shoot(new Vector2((float)R.NextDouble() - .5f, (float)R.NextDouble() - .5f).normalized * 600); b.TestStep(9); b.Draw(g.ui, 0); } Ok("bi-da danh hoai cung het trai", b.Left == 0, b.Left + ""); b.Draw(g.ui, 1); b.Key(-1); Ok("bi-da xong thi bao so co", shots > 0, shots + "");
        }

        static string Shot1(byte[] a) { var c = new char[a.Length]; for (int i = 0; i < c.Length; i++) c[i] = a[i] == Gallery.NO ? '.' : (char)('0' + a[i]); return new string(c); }
        static void Paint(Game g)
        {
            Fresh(g); Have("ve-gia", "ve-dodang", "truong-bang", "tra-vuonda"); Home(g); var gia = Room.Items().Find(z => z.key == "ve-gia"); int w0 = gia.im.w, soul = g.soul = 40;
            // lần đầu mở: bức Nhật vẽ dở; giá thứ hai bức thứ hai
            PaintScreen.Open(g, "ve-gia"); var e = (EaselScreen)g.ui.minigame; for (int i = 0; i < 4; i++) e.Draw(g.ui, .02f); Ok("mo gia: buc doi ve do", e.TestSlot == 0 && !Gallery.all[0].Empty && Gallery.all[0].Filled < .4f && Gallery.FromNhat(0) == 1, Gallery.all[0].Filled + "");
            Ok("gia ve trong phong doi hinh", Room.Items().Find(z => z.key == "ve-gia").im.w == 26 && w0 == 15, Room.Items().Find(z => z.key == "ve-gia").im.w + " " + w0);
            Clear(g); PaintScreen.Open(g, "ve-dodang"); Ok("gia thu hai: buc co ban bong", ((EaselScreen)g.ui.minigame).TestSlot == 1 && Gallery.FromNhat(1) == 2); Clear(g);
            // cọ, đổ màu, hoàn tác
            PaintScreen.Open(g, "ve-gia"); e = (EaselScreen)g.ui.minigame; e.Pick(2); Ok("o trong", Gallery.all[2].Empty); e.TestTool(0, 5); e.TestDrag(2, 2, 12, 2); e.TestDrag(12, 2, 12, 9); e.TestDrag(12, 9, 2, 9); e.TestDrag(2, 9, 2, 2); int n = 0; foreach (var b in Gallery.all[2].px) if (b == 5) n++; Ok("net co lien nhau", n == 34, n + "");
            e.TestTool(1, 20); e.TestDrag(5, 5, 5, 5); int f = 0; foreach (var b in Gallery.all[2].px) if (b == 20) f++; Ok("do mau khong tran ra ngoai", f == 9 * 6, f + ""); e.TestTool(1, 25); e.TestDrag(0, 0, 0, 0); Ok("do mau vung ngoai", e.TestAt(23, 15) == 25 && e.TestAt(5, 5) == 20);
            e.TestUndo(true); Ok("hoan tac", e.TestAt(23, 15) == Gallery.NO && e.TestAt(5, 5) == 20); e.TestUndo(false); Ok("lam lai", e.TestAt(23, 15) == 25); e.TestTool(2); e.TestDrag(5, 5, 7, 5); Ok("tay", e.TestAt(6, 5) == Gallery.NO); e.TestTool(3); e.TestDrag(23, 15, 23, 15); e.TestTool(0, -1, true); e.TestDrag(6, 6, 6, 6); Ok("lay mau roi ve co to", e.TestAt(6, 6) == 25 && e.TestAt(7, 7) == 25 && e.TestAt(8, 7) == 20);
            e.TestDrag(23, 15, 23, 15); Ok("co to sat mep khong loi", e.TestAt(23, 15) == 25);
            // phác thảo: bấm nữa là đổi hình, không chồng lên nhau
            e.Pick(3); var seen = new HashSet<string>(); for (int i = 0; i < 12; i++) { e.Sketch(); seen.Add(Shot1(Gallery.all[3].px)); } Ok("12 net phac khac nhau", seen.Count == 12, seen.Count + ""); int out1 = 0; foreach (var b in Gallery.all[3].px) if (b != Gallery.NO) out1++; Ok("net phac khong chong len nhau", out1 < 130, out1 + "");
            // treo: thành món đồ, sửa tranh thì hình trên tường đổi theo, gỡ thì mất
            e.Pick(4); e.Hang(); Ok("vai trang thi khong treo", !Gallery.Hung(4)); e.Pick(2); e.Hang(); var it = Room.Items().Find(z => z.key == "tranh-ve-3"); Ok("treo len tuong", Gallery.Hung(2) && it != null && it.wall && it.im.w == 28, it == null ? "khong thay" : it.im.w + ""); Ok("treo buc dau duoc mot diem tam hon", g.soul == soul + 1, g.soul + "");
            var p0 = it.im.px[(2 + 5) * it.im.w + 2 + 4]; e.TestTool(1, 9); e.TestDrag(4, 5, 4, 5); Gallery.all[2].frame = 2; Gallery.Refresh(); it = Room.Items().Find(z => z.key == "tranh-ve-3"); var p1 = it.im.px[(6 + 5) * it.im.w + 4 + 4]; Ok("sua tranh, doi khung thi tuong doi theo", it.im.w == 32 && p1.r == Gallery.Colors[9].r && p1.r != p0.r, it.im.w + " " + p1.r + " " + p0.r);
            Gallery.all[2].title = 7; Gallery.Refresh(); Ok("doi ten", Town.Def("tranh-ve-3").name.Contains(Gallery.Title(2)) && Room.Items().Find(z => z.key == "tranh-ve-3").name.Contains(Gallery.Title(2)));
            Clear(g); g.home.Refresh(); g.home.TestUse("tranh-ve-3"); Ok("ngam tranh", !string.IsNullOrEmpty(g.home.TestNoteText)); PaintScreen.Open(g, "ve-gia"); e = (EaselScreen)g.ui.minigame; Ok("mo lai gia: dung buc dang ve", e.TestSlot != 2 || !Gallery.Hung(2), e.TestSlot + "");
            e.Pick(2); e.Hang(); Ok("go xuong", !Gallery.Hung(2) && Room.Items().Find(z => z.key == "tranh-ve-3") == null && !Gallery.all[2].Empty);
            // Nhật nhắn khi hai bức dở được vẽ tiếp rồi treo
            for (int k = 0; k < 2; k++) { e.Pick(k); e.TestTool(1, 24 + k); for (int y = 0; y < 16; y++) for (int x = 0; x < 24; x++) if (e.TestAt(x, y) == Gallery.NO) e.TestDrag(x, y, x, y); e.Hang(); Clear(g); Run(g, 2.5f); Ok("Nhat nhan buc " + (k + 1), Mail("Nhật") == k + 1, Mail("Nhật") + ""); PaintScreen.Open(g, "ve-gia"); e = (EaselScreen)g.ui.minigame; }
            e.Pick(0); e.Hang(); e.Hang(); Clear(g); Run(g, 2.5f); Ok("treo lai thi khong nhan nua", Mail("Nhật") == 2);
            // treo cả tám bức, có thêm phòng
            Life.Set("rooms", 2); for (int i = 0; i < 8; i++) { if (Gallery.all[i].Empty) Gallery.all[i].px[0] = (byte)i; Gallery.all[i].frame = i % 4; if (!Gallery.Hung(i)) Gallery.Hang(g, i); } int vis = 0; string over = ""; for (int r = 0; r < 3; r++) { var l = Room.Items(r).FindAll(z => z.wall); vis += l.FindAll(z => Gallery.IndexOf(z.key) >= 0).Count; for (int a = 0; a < l.Count; a++) for (int b = a + 1; b < l.Count; b++) if (l[a].Rect.Overlaps(l[b].Rect)) over += l[a].key + "/" + l[b].key + " "; } Ok("tam buc treo khong de nhau", vis >= 7 && over == "", vis + " " + over);
            PaintScreen.Open(g, "ve-gia"); g.ui.minigame.Draw(g.ui, .02f); Clear(g); Ok("het vai trang van mo duoc gia", true);
            // bảng phấn
            PaintScreen.Open(g, "truong-bang"); var ch = (ChalkScreen)g.ui.minigame; for (int i = 0; i < 4; i++) ch.Draw(g.ui, .02f); ch.TestTool(0, 16); ch.TestDrag(3, 3, 9, 3); Gallery.Refresh(); var bi = Room.Items(Room.Of("truong-bang")).Find(z => z.key == "truong-bang"); var bp = bi.im.px[(3 + 3) * 32 + 6 + 4]; Ok("bang trong phong hien chu", bp.r == Gallery.Colors[16].r && bp.g == Gallery.Colors[16].g, bp.r + ""); Clear(g);
            // vườn đá
            PaintScreen.Open(g, "tra-vuonda"); var sa = (SandScreen)g.ui.minigame; for (int i = 0; i < 4; i++) sa.Draw(g.ui, .02f); sa.TestFlat(); int flat = 0, rock = 0; for (int i = 0; i < Gallery.sand.Length; i++) { if (Gallery.sand[i] == 1) flat++; if (Gallery.sand[i] == Gallery.NO) rock++; } Ok("san phang chua da ra", flat + rock == 780 && rock > 60 && rock < 330, flat + " " + rock);
            sa.TestDrag(0, 22, 25, 22); int dark = 0, lite = 0; foreach (var b in Gallery.sand) { if (b == 4) dark++; if (b == 0) lite++; } Ok("cao ba rang: ba ranh, bon go", dark >= 45 && dark <= 78 && lite >= 50, dark + " " + lite); sa.TestDrag(0, 1, 25, 28); for (int i = 0; i < 780; i++) if (Gallery.Sand0[i] == Gallery.NO && Gallery.sand[i] != Gallery.NO) { Ok("khong cao len da", false); break; }
            soul = g.soul; sa.TestDrag(1, 1, 24, 1, 24, 28, 1, 28); sa.TestClose(); Ok("cao xong duoc mot diem tam hon", g.soul == soul + 1 && Gallery.sand != null, g.soul + " " + soul); PaintScreen.Open(g, "tra-vuonda"); sa = (SandScreen)g.ui.minigame; sa.TestDrag(1, 1, 24, 1, 24, 28, 1, 28); sa.TestClose(); Ok("moi ngay mot lan", g.soul == soul + 1);
            // lưu, mở lại: y nguyên; bản lưu cũ, hỏng thì về trống
            var s = Save.Make(g); string a0 = ""; foreach (var p in Gallery.all) a0 += p.frame + "," + p.title + Shot1(p.px); a0 += Shot1(Gallery.board) + Shot1(Gallery.sand); var js = JsonUtility.ToJson(s); Debug.Log("TEST ban luu phan tranh: " + (s.ve == null ? 0 : string.Join("", s.ve).Length) + " chu, ca ban luu " + js.Length);
            Gallery.Reset(); Ok("choi moi thi trong", Gallery.all[2].Empty && Gallery.board == null && Gallery.sand == null); var s2 = JsonUtility.FromJson<SaveData>(js); Gallery.Import(s2); string a1 = ""; foreach (var p in Gallery.all) a1 += p.frame + "," + p.title + Shot1(p.px); a1 += Shot1(Gallery.board) + Shot1(Gallery.sand); Ok("luu roi mo lai y nguyen", a0 == a1);
            s2.ve = null; Gallery.Import(s2); Ok("ban luu cu khong co tranh", Gallery.all[0].Empty); s2.ve = new List<string> { "9z" + new string('~', 384), "00", null, "", "0A" + new string('5', 383), "", "", "", "??", new string('9', 780) }; Gallery.Import(s2); Ok("ban luu hong khong loi", Gallery.all[0].Empty && Gallery.all[0].frame == 3 && Gallery.board == null && Gallery.sand != null); Gallery.Reset();
            // mèo đi ngang vườn đá: trong hai trăm ngày có chừng một phần ba
            Fresh(g); Have("tra-vuonda"); Town.furn.Add("meo-muop"); Life.Mark("catate:muop"); Home(g); Life.Set("xt:tra-vuonda", 1); int cnt = 0, d0 = g.day; for (int i = 0; i < 200; i++) { g.day++; Life.Del("cat_chan"); Gallery.Tick(g, 2); if (Life.Has("cat_chan")) cnt++; } g.day = d0; Ok("dau chan meo", cnt >= 60 && cnt <= 80 && Gallery.sand != null, cnt + "/200");
        }

        // tặng tranh cho khách ghé phòng: khen, nhận, lần sau kể treo ở đâu
        static void GivePics(Game g)
        {
            Fresh(g); Life.Set("gs_all", 5); Home(g); for (int i = 0; i < 3; i++) Demo(i, i, 24, 10, 16, 20); Gallery.Hang(g, 0); string miss = "", same = ""; var seen = new HashSet<string>();
            foreach (var t in Guests.All) { string s = Gallery.GiftLine(t.key); if (string.IsNullOrEmpty(s)) miss += t.key + " "; else if (!seen.Add(s)) same += t.key + " "; } Ok("khach nao cung co cau nhan tranh rieng", miss == "" && same == "" && seen.Count == Guests.All.Length, miss + "/" + same);
            string Text() => g.ui.modal == null ? "" : g.ui.modal.lines[0].Item2; int Btn(string s) => g.ui.modal == null ? -1 : g.ui.modal.buttons.FindIndex(b => b.Contains(s)); void Click(int i) { var m = g.ui.modal; g.ui.modal = null; m.cb(i); }
            Life.Set("gs:nga", 1); Guests.Test(g, "nga"); Life.Set("gm:nga", 1); Life.Set("gs:nga", 3); Guests.Talk(g); Ok("khach khen tranh tren tuong", (Lang.En || Text().Contains("con vẽ đó hả")), Text()); int b0 = Btn(Lang.T("Tặng một bức tranh")); Ok("co nut tang tranh", b0 >= 0); int soul = g.soul = 40;
            Click(b0); Ok("mo man chon tranh", g.ui.minigame is GiveScreen); for (int i = 0; i < 4; i++) g.ui.minigame.Draw(g.ui, .02f); ((GiveScreen)g.ui.minigame).Give(); Ok("tang roi: tranh ve nha khach", !Gallery.Hung(0) && Gallery.all[0].Empty && Gallery.given.Count == 1 && Gallery.given[0].who == "nga" && g.soul == soul + 1, Gallery.given.Count + ""); Ok("khach noi cau cam on", Text().Contains(Lang.En ? "nail" : "đi kiếm cây đinh"), Text());
            Clear(g); Guests.Talk(g); Ok("moi nguoi mot buc", Btn(Lang.T("Tặng một bức tranh")) < 0); Clear(g); Life.Set("gs:nga", 4); Guests.Test(g, "nga"); Guests.Talk(g); Ok("lan sau ke treo o dau", Text().Contains(Lang.En ? "rules" : "bảng nội quy"), Text()); Clear(g); Guests.Test(g, "nga"); Guests.Talk(g); Ok("ke mot lan thoi", !Text().Contains(Lang.En ? "rules" : "bảng nội quy"), Text()); Clear(g);
            foreach (var t in Guests.All) if (t.key != "nga") { Demo(1, 5, 24, 9, 12); Gallery.Give(g, 1, t.key); } var s2 = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Save.Make(g))); Gallery.Import(s2); Ok("luu tranh da tang", Gallery.given.Count == 19 && Gallery.given[0].who == "nga" && !Gallery.given[18].pic.Empty, Gallery.given.Count + "");
            Have("ve-gia"); g.home.Refresh(); PaintScreen.Open(g, "ve-gia"); var gs = new GivenScreen(g, g.ui.minigame); g.ui.minigame = gs; for (int i = 0; i < 4; i++) gs.Draw(g.ui, .02f); Ok("coi tranh da tang", g.ui.minigame == gs); Clear(g);
        }

        static void Visitors(Game g)
        {
            Fresh(g); g.weather.rain = 0; g.weather.planned = false; string miss = ""; var names = new HashSet<string>(); foreach (var c in CatGuest.All) { if (!Art.Has("props/cath-" + c.id) || !names.Add(c.name) || Cats.Of(c.id) != null || string.IsNullOrEmpty(c.hint) || string.IsNullOrEmpty(c.first) || string.IsNullOrEmpty(c.row) || string.IsNullOrEmpty(c.msg)) miss += c.id + " "; foreach (var a in c.also) if (Town.Def(a) == null) miss += c.id + "?" + a + " "; }
            foreach (var s in Market.Sets) if (Array.FindAll(CatGuest.All, c => c.set == s.id).Length != 1) miss += "bo " + s.id + " "; Ok("20 con, moi bo mot con, hinh voi chu du", miss == "" && CatGuest.All.Length == 20, miss);
            Home(g); var free = g.home.TestFree; miss = ""; foreach (var c in CatGuest.All) if (CatGuest.Can(g, c, 0)) miss += c.id + " "; Ok("phong trong, troi nang ban ngay: khong con nao toi", miss == "", miss);
            // món nào của bộ nó cũng dụ được nó tới, nằm được
            string no = "", noWay = ""; Life.Set("rooms", 1); foreach (var c in CatGuest.All) { if (c.set == null) continue; var l = new List<string>(c.also); foreach (var f in Market.OfSet(c.set)) l.Add(f.id); foreach (var id in l) { foreach (var f in Town.All) Town.furn.Remove(f.id); foreach (var k in new[] { "rm:", "fx:", "fy:", "fz:" }) Life.Del(k + id); Town.furn.Add(id); g.home.Go(1); g.home.Go(0); Room.TakeOut(id); g.home.Refresh(); if (Room.Items().Find(z => z.key == id) == null) continue; if (!CatGuest.Can(g, c, 0)) no += c.id + ":" + id + " "; else if (!CatGuest.TestCome(g, c.id, false, free, id)) noWay += c.id + ":" + id + " "; } } Ok("bay mon nao meo cung thich", no == "", no); Ok("toi duoc cho nam", noWay == "", noWay);
            // một lượt ghé trọn vẹn
            void Go(float s) { for (float t = 0; t < s; t += .05f) { g.ui.modal = null; g.home.Update(.05f); } }
            Fresh(g); Have("nhac-piano"); Home(g); Life.Set("mg_next", RealTime.Min + 9999); Go(.1f); free = g.home.TestFree; Ok("Do Re di vo", CatGuest.TestCome(g, "do-re", false, free)); var dr = CatGuest.Of("do-re"); Go(12); Ok("nam tren dan, ta lan dau", CatGuest.SeatKey == "nhac-piano" && CatGuest.TestState.Contains(" up") && (Lang.En || (g.home.TestNoteText ?? "").Contains("đàn piano cũ")) && CatGuest.N(dr) == 1 && CatGuest.Pts(dr) == 1, CatGuest.TestState + " / " + g.home.TestNoteText);
            CatGuest.Pet(g); Ok("con la thi lui lai", (Lang.En || g.home.TestNoteText.Contains("lùi lại")) && CatGuest.Pts(dr) == 2, g.home.TestNoteText); CatGuest.Pet(g); Ok("vuot hoai khong tinh them", CatGuest.Pts(dr) == 2); Give("hat-meo", 3); CatGuest.Feed(g, Bag.Find("hat-meo")); CatGuest.Feed(g, Bag.Find("hat-meo")); Ok("cho an mot lan moi luot", CatGuest.Pts(dr) == 4 && Bag.n[Bag.Find("hat-meo")] == 2, CatGuest.Pts(dr) + ""); CatGuest.TestStay(1); Go(20); Ok("nam xong di ve", CatGuest.Now == null && Life.N("mg_next") > RealTime.Min, CatGuest.TestState + " " + Life.N("mg_next") + "/" + RealTime.Min);
            Life.Set("mg:do-re", CatGuest.PAL - 1); CatGuest.Bond(g, dr, 1); Ok("thanh ban thi chu nhan mot lan", Life.N("mgm:do-re") == 1); Life.Set("mg:tra-lai", 20); CatGuest.Bond(g, CatGuest.Of("tra-lai"), 1); Ok("chua mua mon cua ba Hai thi ba chua nhan", Life.N("mgm:tra-lai") == 0);
            // mèo hoang theo trời
            g.weather.rain = 1; Ok("Mua toi luc mua", CatGuest.Can(g, CatGuest.Of("mua"), 0)); g.weather.rain = 0; void Hour(float h) => RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02; Hour(23); Ok("Cu Dem toi luc khuya", CatGuest.Can(g, CatGuest.Of("cu-dem"), 0), g.Hour + ""); int d0 = g.day; bool full = false; for (int i = 0; i < 160 && !full; i++) { g.day++; full = DoiMa.FullMoon(g); } Ok("Trang toi dem ram", full && CatGuest.Can(g, CatGuest.Of("trang"), 0), full + " " + g.Hour); Hour(12); Ok("ban ngay thi khong", !CatGuest.Can(g, CatGuest.Of("trang"), 0) && !CatGuest.Can(g, CatGuest.Of("cu-dem"), 0), g.Hour + ""); g.day = d0;
            Town.furn.Add("be-ca"); g.home.Refresh(); Ok("Them toi khi co be ca", CatGuest.Can(g, CatGuest.Of("them"), 0) && CatGuest.TestCome(g, "them", true, free)); for (int i = 0; i < 3; i++) { Demo(i, i, 24, 10, 16); Gallery.Hang(g, i); } g.home.Refresh(); Ok("Giam Khao toi khi co ba buc tranh", CatGuest.Can(g, CatGuest.Of("giam-khao"), 0) && CatGuest.TestCome(g, "giam-khao", false, free)); foreach (var id in new[] { "mua", "cu-dem", "trang" }) Ok(id + " co cho dung", CatGuest.TestCome(g, id, false, free)); Go(14); Ok("dung toi noi", CatGuest.TestState.Contains("st1"), CatGuest.TestState);
            // qua phòng bên rồi về
            Life.Set("rooms", 1); g.home.Go(1); Ok("qua phong ben thi khong thay", CatGuest.Now == null); Go(3); g.home.Go(0); Ok("ve lai con do", CatGuest.Now != null); g.LeaveHome(); Ok("ra khoi phong", CatGuest.TestState == "khong"); g.EnterHome(); Clear(g);
            // đi vắng
            var row = CatGuest.AwayRow(g, 8, .1f); Ok("di vang co con ghe", row != null && row.icon.StartsWith("props/cath-") && !row.text.Contains("{"), row?.text); Ok("vang ngan thi thoi", CatGuest.AwayRow(g, 1, .1f) == null && CatGuest.AwayRow(g, 8, .9f) == null);
            // ngồi nhà một tiếng thật: chừng 2 tới 5 lượt
            Life.Del("mg_next"); Life.Set("mg_last", 0); int v0 = 0; foreach (var c in CatGuest.All) v0 += CatGuest.N(c); double off = RealTime.offsetH; for (int i = 0; i < 3600; i++) { RealTime.offsetH += 1 / 3600.0; g.ui.modal = null; for (int k = 0; k < 4; k++) g.home.Update(.25f); if (i % 300 == 0) Debug.Log("TEST (phut " + i / 60 + ": " + CatGuest.TestState + " ke " + (Life.N("mg_next") - RealTime.Min) + ")"); } int v1 = 0; foreach (var c in CatGuest.All) v1 += CatGuest.N(c); RealTime.offsetH = off; Ok("mot tieng o nha: 2 toi 5 luot ghe", v1 - v0 >= 2 && v1 - v0 <= 5, (v1 - v0) + "");
            // sổ
            foreach (var c in CatGuest.All) { Life.Set("mgn:" + c.id, 3); Life.Set("mg:" + c.id, 12); Life.Set("mgi:" + c.id, 1 + Array.FindIndex(Town.All, f => f.set == c.set)); } CatBook.Open(g); for (int i = 0; i < 22; i++) g.ui.minigame.Draw(g.ui, .02f); GuestBook.Open(g); for (int i = 0; i < 3; i++) g.ui.minigame.Draw(g.ui, .02f); Ok("mo hai cuon so", g.ui.minigame is GuestBook && CatGuest.Met == 20 && CatGuest.Pals == 20); Clear(g);
            g.challenge = true; Ok("che do thu thach khong co", !CatGuest.On(g)); g.challenge = false;
        }

        static void Give(string id, int n) => Bag.n[Bag.Find(id)] = n;
        static void Fishes(Game g)
        {
            Fresh(g); var names = new HashSet<string>(); for (int i = 0; i < 24; i++) names.Add(Tank.NameAt(i)); Ok("24 ten ca khac nhau", names.Count == 24, names.Count + "");
            string miss = ""; foreach (var k in Tank.Kind) { var d = FishBook.Get(k); if (d == null || Bag.Find(k) < 0 || !Art.Has("fish/" + k) || d.spot == "bien") miss += k + " "; } foreach (var d in FishBook.All) if (d.spot != "bien" && d.bag != null && Array.IndexOf(Tank.Kind, d.bag) < 0) miss += "thieu " + d.id + " "; Ok("ca nuoc ngot nao cung nuoi duoc", miss == "", miss);
            Town.furn.Add("be-ca"); Have("kv-hoca"); for (int i = 0; i < Bag.n.Length; i++) Bag.n[i] = 0; Home(g); Ok("be ca xai vo trong, ca loi duoc", Gallery.Live("be-ca") == "props/be-ca-trong");
            Ok("tui trong thi khong tha duoc", Tank.Put(g, "be-ca", "ca-ro") != null && Tank.Count("be-ca") == 0); string sea = null; foreach (var d in FishBook.All) if (d.spot == "bien" && d.bag != null && Bag.Find(d.bag) >= 0) { sea = d.bag; break; } Give(sea, 1); Ok("ca bien thi khong", Tank.Put(g, "be-ca", sea) != null && Bag.n[Bag.Find(sea)] == 1, sea); Give(sea, 0);
            Give("ca-ro", 6); int inn = 0; for (int i = 0; i < 6; i++) if (Tank.Put(g, "be-ca", "ca-ro") == null) inn++; Ok("be hoi cho chua 4 con", inn == 4 && Tank.Count("be-ca") == 4 && Bag.n[Bag.Find("ca-ro")] == 2, inn + ""); names.Clear(); foreach (var f in Tank.Of("be-ca")) names.Add(f.Name); Ok("khong trung ten", names.Count == 4); int nm = Tank.Of("be-ca")[1].name; Tank.Rename("be-ca", 1); Ok("doi ten", Tank.Of("be-ca")[1].name != nm);
            var ro = FishBook.Get("ca-ro"); int mm = Tank.Of("be-ca")[0].mm; Ok("ca moi tha chua lon het co", mm >= ro.cm0 * 10 && mm < ro.cm1 * 10, mm + ""); Ok("cho an moi ngay mot lan", Tank.Feed(g, "be-ca") && !Tank.Feed(g, "be-ca") && Tank.Of("be-ca")[0].mm > mm); int days = 1; while (!Tank.Of("be-ca")[0].Full && days < 40) { g.day++; days++; Tank.Feed(g, "be-ca"); } bool big = true; foreach (var f in Tank.Of("be-ca")) big &= f.mm <= ro.cm1 * 10; Ok("8 toi 13 bua thi lon het co", days >= 8 && days <= 13 && big, days + "");
            g.day += 40; Ok("bo doi 40 ngay khong con nao chet", Tank.Count("be-ca") == 4);
            int so = g.soul = 40; Ok("tha ve song", Tank.Release(g, "be-ca", 0) && Tank.Count("be-ca") == 3 && g.soul == so + 2 && Life.N("hct:ca-ro") == 1 && Life.N("hc_tha") == 1); Give("ca-tra", 1); Tank.Put(g, "be-ca", "ca-tra"); Ok("chua lon thi khong tha", !Tank.Release(g, "be-ca", 0)); int bc = Bag.n[Bag.Find("ca-tra")]; Ok("vot ra tui", Tank.Take(g, "be-ca", 0) == null && Bag.n[Bag.Find("ca-tra")] == bc + 1 && Tank.Count("be-ca") == 3);
            // cá con
            Life.Del("hcb:be-ca"); g.day++; Ok("lau khong cho an thi khong co ca con", Tank.Breed(g, "be-ca", 0) == null); Tank.Feed(g, "be-ca"); g.day++; Ok("hen xui", Tank.Breed(g, "be-ca", .9f) == null); var bb = Tank.Breed(g, "be-ca", 0); var a = Tank.Of("be-ca"); Ok("co ca con", bb == ro && Tank.Count("be-ca") == 4 && a[0].Small, a[0].mm + ""); Ok("ca con khong vot duoc", Tank.Take(g, "be-ca", 0) != null); days = 0; while (Tank.Of("be-ca")[0].Small && days < 20) { days++; Tank.Feed(g, "be-ca"); g.day++; } Ok("ca con lon", days >= 3 && days <= 8, days + ""); Ok("het cho thi khong de", Tank.Breed(g, "be-ca", 0) == null);
            // màn hồ cá
            foreach (var t in Tank.Ids) { TankScreen.Open(g, t); var s = (TankScreen)g.ui.minigame; for (int i = 0; i < 4; i++) s.Draw(g.ui, .02f); int n0 = s.TestFish; g.day++; s.TestFeed(); int fd = s.TestFood; s.TestRun(40); Ok("man " + t + ": ca o trong ho, an het do an", s.TestInside && fd == 16 && (n0 == 0 ? true : s.TestFood < 4), fd + " " + s.TestFood); if (t == "kv-hoca") { Give("chep-rau", 2); s.TestAdd(); s.Draw(g.ui, .02f); s.Drop("chep-rau"); s.Drop("chep-rau"); s.Drop("chep-rau"); s.TestRun(20); Ok("tha tu man hinh", s.TestFish == 2 && s.TestSel == 1 && s.TestInside, s.TestFish + " " + s.TestSel); } for (int i = 0; i < 4; i++) { s.Key(2); s.Draw(g.ui, .02f); } Clear(g); }
            // gặp lại loài đã thả
            int meet = 0; for (int i = 0; i < 400; i++) { if (Tank.Meet(g, ro) != null) meet++; if (i % 20 == 19) g.day++; } Ok("lau lau gap lai con da tha, moi ngay mot lan", meet > 8 && meet <= 20, meet + ""); Ok("loai chua tha thi khong", Tank.Meet(g, FishBook.Get("luon")) == null);
            var l = Life.Export(); Life.Import(null); Ok("xoa so thi ho trong", Tank.Count("be-ca") == 0); Life.Import(l); Ok("mo lai con du ca", Tank.Count("be-ca") == 4 && Tank.Count("kv-hoca") == 2);
            g.home.Refresh(); for (int i = 0; i < 6; i++) g.home.Draw(g.ui);
        }

        // ô ăn quan: luật, máy tính nước, một ván trọn vẹn với khách, hũ sỏi, đồng hồ, hộp nhạc
        static OQ Bd(string d, bool l, bool r) { var o = new OQ(); var a = d.Split(' '); for (int i = 0; i < 12; i++) { o.d[i] = int.Parse(a[i]); o.q[i] = i == 5 ? r : i == 11 && l; } return o; }
        static void OQuan(Game g)
        {
            var o = new OQ(); int got = o.Move(0, 2, 1); Ok("nuoc dau: boc o giua di phai an 6", got == 6 && o.pt[0] == 6 && o.Sum == 70 && o.d[2] == 0 && o.d[3] == 0 && o.d[8] == 0 && o.d[5] == 1 && o.d[11] == 1 && o.q[5], got + " " + string.Join(",", o.d));
            o = Bd("0 0 0 1 0 0 3 0 0 0 0 0", true, true); Ok("gap o quan thi het luot", o.Move(0, 3, 1) == 0 && o.d[4] == 1); o = Bd("1 0 0 0 0 0 3 0 0 0 0 0", true, true); Ok("hai o trong lien thi thoi", o.Move(0, 0, 1) == 0 && o.d[1] == 1);
            o = Bd("1 0 0 4 0 2 0 3 5 0 0 0", true, true); got = o.Move(0, 0, 1); Ok("an lien ba o, co o quan", got == 4 + 12 + 3 && !o.q[5] && o.d[8] == 5, got + ""); o = Bd("0 3 0 2 0 0 1 1 1 1 1 0", true, true); got = o.Move(0, 3, -1); Ok("di qua trai, gap soi thi boc di tiep", o.d[3] == 0 && o.Sum == 30, string.Join(",", o.d) + " " + got);
            o = Bd("0 0 0 0 0 1 2 0 0 0 0 0", true, true); Ok("ben minh trong tron", o.Bare(0) && !o.Bare(1)); o.Fill(0); Ok("vay nam vien rai ra", o.pt[0] == -5 && !o.Bare(0) && o.Sum == 23); o = Bd("0 2 0 0 1 0 4 0 0 0 0 0", false, false); Ok("hai o quan sach la xong", o.Over); o.Finish(); Ok("soi con lai ben nao ve ben do", o.pt[0] == 3 && o.pt[1] == 4);
            // máy đánh với máy: không mất viên nào, ván nào cũng xong
            var R = new System.Random(5); int most = 0, sum = 0, broke = 0, open = 0; string rate = ""; int[] win = new int[4];
            for (int lv = -1; lv <= 2; lv++) for (int k = 0; k < 150; k++)
            {
                o = new OQ(); int side = k % 2, n = 0; for (; n < 200 && !o.Over; n++) { if (o.Bare(side)) o.Fill(side); var (i, dir) = o.Think(side, side == 0 ? 1 : lv, R); if (i < 0) { broke++; break; } var ev = new List<OQ.Ev>(); var v = o.Copy(); o.Move(side, i, dir, ev); foreach (var e in ev) if (e.k == 0) v.d[e.i] = 0; else if (e.k == 1) v.d[e.i]++; else { v.d[e.i] = 0; v.q[e.i] = false; v.pt[side] += e.n; } for (int j = 0; j < 12; j++) if (v.d[j] != o.d[j] || v.q[j] != o.q[j] || v.pt[j & 1] != o.pt[j & 1]) broke++; if (o.Sum != 70) broke++; side = 1 - side; }
                if (!o.Over) open++; o.Finish(); if (o.pt[0] + o.pt[1] != 70 && o.Over) broke++; most = Mathf.Max(most, n); sum += n; if (o.pt[0] > o.pt[1]) win[lv + 1]++;
            }
            for (int i = 0; i < 4; i++) rate += " muc " + (i - 1) + ": " + win[i] * 100 / 150 + "%"; Debug.Log("TEST o an quan, nguoi biet tinh mot nuoc thang:" + rate + "; moi van " + sum / 600f + " nuoc, dai nhat " + most + ", chua xong " + open); Ok("600 van: khong mat vien nao", broke == 0, broke + ""); Ok("van nao cung xong", open <= 6, open + ""); Ok("thang meo de, thang nguoi gioi duoc", win[0] > 105 && win[1] > 75 && win[3] > 30, rate);
            // chơi trọn một ván trên màn với Dì Nga
            Fresh(g); Have("giuong"); Home(g); Life.Set("gs:nga", 1); Guests.Test(g, "nga"); Guests.Talk(g); int b = g.ui.modal == null ? -1 : g.ui.modal.buttons.FindIndex(x => x.Contains(Lang.T("Chơi ô ăn quan"))); Ok("khach nao cung ru duoc", b >= 0); int soul = g.soul = 40; var m = g.ui.modal; g.ui.modal = null; m.cb(b); var s = g.ui.minigame as OQuanScreen; Ok("mo ban co", s != null); if (s == null) return;
            for (int i = 0; i < 4; i++) s.Draw(g.ui, .02f); Ok("lan dau co luat choi", s.TestState == 0); s.Key(0); int gp = Life.N("gp:nga"), turns = 0; bool same = true; for (; turns < 400 && s.TestState != 3; turns++) { if (s.TestState == 0) { if (!s.TestSame) same = false; var (i, dir) = s.TestS.Think(0, 1, R); s.TestGo(i, dir); } s.TestStep(3); if (turns % 9 == 0) s.Draw(g.ui, .02f); }
            Ok("hinh dong dung voi so", same && s.TestSame); Ok("xong van", s.TestState == 3 && Life.N("oq_n") == 1, turns + ""); Ok("cong than, cong tam hon mot lan", g.soul == soul + 1 && Life.N("gp:nga") == gp + 1, g.soul + " " + Life.N("gp:nga")); Ok("Be Na gui hu soi", Life.N("kv:kv-husoi") == 1);
            s.Key(0); Ok("van nua", s.TestState != 3); s.TestEnd(40, 30); Ok("thang thi ghi so", Life.N("oq_w") >= 1 && Life.N("oq:nga") >= 1 && Life.N("oq_n") == 2 && g.soul == soul + 1); s.Key(0); s.TestEnd(20, 50); Ok("thua khong mat gi", Life.N("oq_n") == 3 && g.soul == soul + 1 && g.money == 100000000); for (int i = 0; i < 4; i++) s.Draw(g.ui, .02f); Clear(g);
            Guests.Test(g, "tu"); Guests.Talk(g); Ok("anh Tu khong cam duoc soi", g.ui.modal.buttons.FindIndex(x => x.Contains(Lang.T("Chơi ô ăn quan"))) < 0); Clear(g);
            Have("kv-husoi"); g.home.Refresh(); g.home.TestUse("kv-husoi"); Run(g, 1); Ok("hu soi: choi voi tay trai", g.ui.minigame is OQuanScreen); for (int i = 0; i < 4; i++) g.ui.minigame?.Draw(g.ui, .02f); Clear(g); Town.furn.Add("meo-mun"); Life.Mark("catate:mun"); g.home.Refresh(); OQuanScreen.OpenCat(g); for (int i = 0; i < 4; i++) g.ui.minigame.Draw(g.ui, .02f); Ok("co meo thi choi voi meo", g.ui.minigame is OQuanScreen); Clear(g);
            // đồng hồ cúc cu, hộp nhạc
            Fresh(g); Have("kv-cuccu", "kv-hopnhac", "kv-thammeo", "kv-tranhbien"); Home(g); RealTime.offsetH += RealTime.MinutesUntil(14.5f) / 60.0 + .02; Toys.Tick(g, .1f); Ok("moi vo thi chua keu", Toys.TestCoo == 0, Toys.TestCoo + ""); RealTime.offsetH += RealTime.MinutesUntil(15) / 60.0 + .02; Toys.Tick(g, .1f); Ok("ba gio keu ba tieng", Toys.TestCoo == 3, Toys.TestCoo + " " + g.Hour); Toys.Tick(g, .1f); Ok("khong keu lap", Toys.TestCoo == 3); RealTime.offsetH += RealTime.MinutesUntil(23) / 60.0 + .02; int c0 = Toys.TestCoo; Toys.Tick(g, .1f); Ok("khuya im", Toys.TestCoo == c0); RealTime.offsetH += RealTime.MinutesUntil(10) / 60.0 + .02; Toys.Leave();
            int p0 = Synth.played; g.home.TestUse("kv-hopnhac"); float w = 0; for (; w < 60 && Toys.Running("kv-hopnhac"); w += .05f) { Toys.Timers(.05f); Toys.Tick(g, .05f); } int notes = Array.Find(Songs.All, x => x.id == "sao").notes.Count; Ok("hop nhac danh het bai", Synth.played - p0 >= notes && w > 15 && w < 50, (Synth.played - p0) + "/" + notes + " " + w); g.home.TestUse("kv-hopnhac"); Ok("dang chay", Toys.Running("kv-hopnhac")); g.home.TestUse("kv-hopnhac"); p0 = Synth.played; for (int i = 0; i < 100; i++) Toys.Timers(.05f); Ok("day lai thi im", !Toys.Running("kv-hopnhac") && Synth.played == p0, (Synth.played - p0) + "");
            MarketScreen.Open(g, 2); ((MarketScreen)g.ui.minigame).TestPick(22, -1); for (int i = 0; i < 4; i++) g.ui.minigame.Draw(g.ui, .02f); Ok("trang ky vat thu hai", Market.Keeps.Length == 32 && Market.Keep("kv-husoi") != null); Clear(g);
        }

        static void Hour(float h) => RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02;
        // nghe hết lá thư đêm nay, trả về mã lá đó
        static string Listen(Game g) { RadioScreen.Open(g); var r = (RadioScreen)g.ui.minigame; string id = r.TestCur?.id; for (int i = 0; i < 4; i++) r.Draw(g.ui, .02f); for (int i = 0; i < 3 && r.TestSt > 0 && r.TestSt < 4; i++) { r.TestNext(); r.Draw(g.ui, .02f); } return id; }
        static void Radio(Game g)
        {
            Fresh(g); g.weather.rain = 0; g.day = 2; Market.Step(g); Ok("ngay 2 chua co dai", Life.N("kv:kv-dai") == 0); g.day = 3; Market.Step(g); Ok("ngay 3 ong Sau gui dai", Life.N("kv:kv-dai") == 1);
            Fresh(g); g.day = 5; Have("kv-dai"); Home(g); Hour(14); Ok("ban ngay khong co thu", Dai.Tonight(g) == null && !Dai.Night(g)); g.home.TestUse("kv-dai"); Run(g, 1); Ok("bam vo dai thi mo ra", g.ui.minigame is RadioScreen r0 && !r0.Reading); Clear(g);
            Hour(20); int soul = g.soul; string a = Listen(g); Ok("la dau la thu chung", a == "bun", a); Ok("nghe xong duoc ghi, cong tam hon", Life.N("dk:bun") == 5 && g.soul == soul + 1 && Dai.HeardN == 1); Clear(g); Ok("mot dem mot la", Dai.Tonight(g) == null); Ok("nua dem van la dem do", Late(g));
            bool Late(Game q) { Hour(25); bool n = Dai.Night(q) && Dai.Tonight(q) == null; return n; }
            // nghe dở rồi tắt: lá đó vẫn còn
            g.day++; Hour(21); RadioScreen.Open(g); var rs = (RadioScreen)g.ui.minigame; string half = rs.TestCur.id; rs.TestNext(); rs.TestType(1); rs.Draw(g.ui, .02f); Clear(g); Ok("nghe do roi tat thi la do van con", Dai.Tonight(g)?.id == half && Life.N("dk:" + half) == 0);
            // nghe hết thư chung, không gửi chuyện nào
            var got = new List<string> { a }; for (int i = 0; i < 60; i++) { g.day++; string id = Listen(g); if (id != null) got.Add(id); if (g.ui.minigame is RadioScreen q && q.TestSt == 4) q.TestPick(3); Clear(g); } int gen = 0; foreach (var l in Dai.All) if (l.kind == 0) gen++;
            Ok("nghe het thu chung, khong la nao lap", got.Count == gen && new HashSet<string>(got).Count == gen, got.Count + "/" + gen); Ok("thu tra loi toi sau thu goc", got.IndexOf("chuot2") > got.IndexOf("chuot") + 3 && got.IndexOf("banhtrang2") > got.IndexOf("banhtrang") + 2, string.Join(" ", got)); Ok("het thu thi noi het", Dai.Why(g) == Lang.T("Tối nay thùng thư trống. Diệu mở nhạc, ai có chuyện gì thì nhắn về."), Dai.Why(g));
            // thư riêng
            Fresh(g); g.day = 9; Have("kv-dai"); Home(g); Hour(20); Dai.Chose(g, "vi_roi", 1); Dai.Chose(g, "ong_nuoc", 2); Dai.Chose(g, "qua_duong", 2); a = Listen(g); Clear(g); g.day++; string b = Listen(g); Clear(g); g.day++; string c = Listen(g); Clear(g); g.day++; string d = Listen(g); Clear(g);
            Ok("thu rieng xen voi thu chung", a == "bun" && b == "vi" && c == "ngay" && d == "ongnuoc", a + " " + b + " " + c + " " + d); g.day += 3; bool ba = false; for (int i = 0; i < 40; i++) { g.day++; string id = Listen(g); ba |= id == "bacu"; if (g.ui.minigame is RadioScreen q && q.TestSt == 4) q.TestPick(3); Clear(g); } Ok("chon cau khac thi khong co thu do", !ba);
            Fresh(g); g.day = 9; Dai.Chose(g, "vi_roi", 1); Hour(20); Life.Set("dk:bun", 1); Ok("thu rieng phai cach mot ngay", Dai.Tonight(g)?.id == "ngay"); g.day++; Ok("hom sau thi co", Dai.Tonight(g)?.id == "vi");
            // chọn câu ngoài đường thì được nhớ
            foreach (var (hap, pick) in new[] { ("vi_roi", 0), ("bong_bong", 1) }) { Fresh(g); if (g.home != null) g.LeaveHome(); Clear(g); g.money = hap == "bong_bong" ? 0 : 500000; for (int turn = 0; turn < 2; turn++) { Happenings.Clear(); bool put = Happenings.Spawn(g, Happenings.Of(hap)); Happenings.Enter(g, hap); var md = g.ui.modal; g.ui.modal = null; md?.cb?.Invoke(pick); g.ui.modal = null; int n = Life.N("hapc:" + hap + "." + (pick + 1)); if (hap == "vi_roi") { Ok("nop vi thi duoc nho", put && n > 0, put + " " + n); break; } Ok(turn == 0 ? "khong du tien mua bong bong thi khong tinh" : "mua bong bong thi duoc nho", n > 0 == (turn == 1), n + ""); g.money = 500000; Life.Del("d:hap:" + hap); } } Happenings.Clear();
            // gửi chuyện của mình
            for (int k = 1; k <= 3; k++)
            {
                Fresh(g); g.day = 20; Have("kv-dai"); Home(g); Hour(20); for (int i = 0; i < 5; i++) { Listen(g); if (((RadioScreen)g.ui.minigame).TestSt == 4) Ok("chua du 6 la ma da hoi", false); Clear(g); g.day++; } Listen(g); var r = (RadioScreen)g.ui.minigame; bool ask = r.TestSt == 4; r.Key(k - 1); Ok("6 la thi duoc gui chuyen " + k, ask && r.TestSt == 0 && Life.N("dk_me") == k); Clear(g);
                Ok("dem do khong doc lien", Dai.Tonight(g) == null); g.day++; string m1 = Listen(g); Clear(g); g.day++; string m2 = Listen(g); Clear(g); g.day++; string m3 = Listen(g); Clear(g); Ok("hom sau doc chuyen cua minh, hai hom sau co nguoi tra loi", m1 == "me" + k && !m2.StartsWith("tl") && m3 == "tl" + k, m1 + " " + m2 + " " + m3); Ok("gui mot lan thoi", !Dai.CanSend);
            }
            Ok("la nao cung vua to giay", RadioScreen.TestFit(g.ui) == "", RadioScreen.TestFit(g.ui));
            // loa phường
            Fresh(g); g.day = 4; if (g.home != null) g.LeaveHome(); Hour(15); Dai.Tick(g); int m0 = Mail(Lang.T("Loa phường")); Hour(17.4f); Maps.cur = Maps.homeMap; Dai.Tick(g); Dai.Tick(g); Ok("17 gio loa doc mot lan", Mail(Lang.T("Loa phường")) - m0 == 1 && Life.N("lp") == 1); g.day++; int keep = Maps.cur; Maps.cur = (keep + 1) % 3; Dai.Tick(g); Ok("o khu khac thi khong nghe", Life.N("lp") == 1); Maps.cur = keep; for (int i = 0; i < 40; i++) { g.day++; Dai.Tick(g); } Ok("moi thong bao doc mot lan", Life.N("lp") == Dai.LoaN, Life.N("lp") + "/" + Dai.LoaN);
        }

        static void Collars(Game g)
        {
            Fresh(g); Have("kv-vongco"); Home(g); g.home.TestUse("kv-vongco"); Ok("chua co meo thi khong mo", g.ui.minigame == null && g.home.TestNoteText != null); Town.furn.Add("meo-mun"); Market.Step(g); Ok("mot con: chua tang", Life.N("kv:kv-vongco") == 0); Town.furn.Remove("kv-vongco"); Town.furn.Add("meo-sushi"); Market.Step(g); Ok("hai con: My tang hop vong", Life.N("kv:kv-vongco") == 1);
            // vòng đỏ dựng lúc chạy phải giống hệt tấm catc của bản 2.0, không đeo thì giống catw
            string diff = ""; foreach (var cc in Cats.All) foreach (var (k, art) in new[] { (0, "catw-"), (1, "catc-") }) { var a = Collar.Frames(cc.id, k); var im = Art.Img("props/" + art + cc.id); int n = 0; for (int f = 0; f < a.Length; f++) for (int y = 0; y < im.h; y++) for (int x = 0; x < im.h; x++) { var p = a[f].px[y * im.h + x]; var q = im.px[y * im.w + f * im.h + x]; if (p.a != q.a || p.a > 0 && (p.r != q.r || p.g != q.g || p.b != q.b)) n++; } if (n > 0) diff += cc.id + k + ":" + n + " "; } Ok("vong do giong het hinh cu", diff == "", diff);
            int like = 0; foreach (var cc in Cats.All) { int n = 0; for (int k = 1; k <= Collar.N; k++) if (Collar.Loves(cc.id, k)) n++; if (n == 1) like++; } Ok("con nao cung co dung mot mau ung", like == 10, like + "");
            Life.Mark("catate:mun"); Life.Mark("catate:sushi"); Home(g); CollarScreen.Open(g); var s = (CollarScreen)g.ui.minigame; for (int i = 0; i < 4; i++) s.Draw(g.ui, .02f); Ok("chi hien meo nha minh", s.TestOwn == 2); for (int k = 1; k <= 8; k++) { s.TestWear(k); s.Draw(g.ui, .02f); } Ok("thu het tam mau: trung mot lan", Collar.Liked == 1 && Collar.Of("mun") == 8 && Collar.Of("sushi") == 0); s.Key(8); Ok("phim 9 la go vong", Collar.Of("mun") == 0 && s.TestSay.Contains("Mun")); s.Key(2); Ok("phim 3 la vong vang", Collar.Of("mun") == 3); Clear(g);
            Ok("dat di thi luc nao cung co vong", Collar.Worn("sushi", true) == 1 && Collar.Worn("sushi", false) == 0 && Collar.Worn("mun", true) == 3); for (int i = 0; i < 40; i++) g.home.Update(.05f); g.home.Draw(g.ui); Ok("sprite ngoai pho du khung", Collar.Strip("mun", 3).Length == 42 && Collar.Strip("mun", 3)[5] != null);
        }

        static void Posts(Game g)
        {
            Fresh(g); g.day = 10; Home(g); Ok("trong phong thi dang duoc", RoomPost.Can(g)); g.home.Snap(); g.home.Draw(g.ui); Ok("chup phong xong hien trang dang", g.ui.minigame is PostScreen); var s = (PostScreen)g.ui.minigame; for (int i = 0; i < 4; i++) s.Draw(g.ui, .02f); s.TestSend(0); int first = s.TestCm.Count; bool nga = s.TestCm.Exists(p => p.key == "nga0"); for (int i = 0; i < 20; i++) s.Draw(g.ui, .5f);
            Ok("nguoi moi choi cung co it nhat 3 binh luan, Di Nga hoi cau dau", first >= 3 && nga, first + " " + string.Join(",", s.TestCm.ConvertAll(p => p.key))); Ok("ghi lai: mot tam, co nguoi theo doi", RoomPost.Posts == 1 && RoomPost.Fans == s.TestGain && s.TestGain >= 6, s.TestGain + ""); Clear(g);
            Ok("mot ngay mot tam", !RoomPost.Can(g)); g.home.Snap(); g.home.Draw(g.ui); Ok("chup them thi chi luu album", g.ui.minigame == null);
            // người chưa gặp thì không bình luận; món của ai thì người đó vô
            Fresh(g); g.day = 11; Home(g); for (int i = 0; i < 30; i++) foreach (var p in RoomPost.Comments(RoomPost.Look(g))) if (p.face != null && p.face != "di-nga") { Ok("chua gap ma da binh luan: " + p.who, false); i = 99; break; }
            Have("tra-ban"); g.home.Refresh(); var cx = RoomPost.Look(g); Ok("Ba Hai Sen nhan ra ban tra", cx.old.Count == 1 && RoomPost.Comments(cx).Exists(p => p.key.StartsWith("b:tra") && p.row == Market.SetIdx("tra")));
            // đăng 25 ngày: hết câu mới mới lặp lại, câu nào cũng điền đủ chữ
            Fresh(g); g.day = 30; Guests.TestAll(2); Life.Set("rooms", 3); foreach (var id in new[] { "meo-muop", "meo-mun", "ke-sach" }) Town.furn.Add(id); foreach (var st in new[] { "tra", "nhac", "vuon", "choi", "ma" }) HaveSet(st); Home(g); string empty = ""; int posts = 0, min = 99, max = 0; var seen = new Dictionary<string, int>(); var doc = new Dictionary<string, int>(); // seen: đếm theo mã câu, doc: đếm theo đúng câu người chơi đọc thấy (câu của người bán điền tên món khác nhau thì không tính là lặp)
            for (int d = 0; d < 25; d++) { g.day++; Hour(new[] { 8f, 14.5f, 19.5f, 23.5f }[d % 4]); g.home.Go(d % 4); var x = RoomPost.Look(g); var l = RoomPost.Comments(x); min = Mathf.Min(min, l.Count); max = Mathf.Max(max, l.Count); RoomPost.Post(g, x, 0, l); posts++; foreach (var p in l) { seen.TryGetValue(p.key, out int n); seen[p.key] = n + 1; doc.TryGetValue(p.text, out int m); doc[p.text] = m + 1; if (string.IsNullOrEmpty(p.who) || string.IsNullOrEmpty(p.text) || p.text.Contains("{") || p.text.StartsWith(" ")) empty += p.key + ":" + p.text + " | "; } var who = new HashSet<string>(); foreach (var p in l) if (!who.Add(p.who) && p.key != "x2b") empty += "hai lan " + p.who + " | "; }
            Ok("cau nao cung du chu, khong ai noi hai lan mot tam", empty == "", empty); Ok("4 toi 6 binh luan moi tam", min >= 4 && max <= 7, min + ".." + max); int top = 0; string topK = ""; foreach (var kv in doc) if (kv.Value > top) { top = kv.Value; topK = kv.Key; } Ok("25 tam: gap hon 40 cau khac nhau, khong cau nao lap qua 4 lan", seen.Count > 40 && top <= 4, seen.Count + " cau, nhieu nhat " + top + " (" + topK + ")"); Debug.Log("TEST do khoe phong: " + RoomPost.Fans + " nguoi theo doi sau " + posts + " tam, " + RoomPost.TestLines + " cau");
            Market.Step(g); for (int i = 0; i < 6; i++) Market.Step(g); Ok("200 nguoi theo doi thi Duy gui den", (Life.N("kv:kv-denquay") == 1) == (RoomPost.Fans >= RoomPost.FANS), RoomPost.Fans + ""); Ok("cau nao cung vua o", PostScreen.TestFit(g.ui) == "", PostScreen.TestFit(g.ui));
        }

        static void Doodles(Game g)
        {
            int Ink() { int n = 0; if (Gallery.board != null) foreach (var b in Gallery.board) if (b != Gallery.NO) n++; return n; }
            Fresh(g); Life.Set("gs:bena", 1); Doodle.Visit("bena"); Ok("khong co bang thi khong ve", Gallery.board == null && Doodle.Say("bena") == null); Have("truong-bang"); Doodle.Visit("bena"); Ok("lan dau ghe chua dam ve", Gallery.board == null);
            Life.Set("gs:bena", 2); Life.Set("gs:tit", 3); Doodle.Visit("bena"); int a = Ink(); Ok("ghe lan hai thi ve mot hinh", a > 15); string s = Doodle.Say("bena"); Ok("khoe mot lan thoi", s != null && (Lang.En || s.Contains("trái tim")) && Doodle.Say("bena") == null, s); Doodle.Visit("nga"); Ok("nguoi lon khong ve", Ink() == a);
            var keep = (byte[])Gallery.board.Clone(); Doodle.Visit("tit"); int b2 = Ink(); bool same = true; for (int i = 0; i < keep.Length; i++) if (keep[i] != Gallery.NO && keep[i] != Gallery.board[i]) same = false; Ok("Tit ve them, khong de len hinh cu", b2 > a && same, a + " " + b2); Ok("Tit khoe hinh khac Be Na", (Lang.En ? Doodle.Say("tit") != null : Doodle.Say("tit")?.Contains("Trăng") == true));
            for (int i = 0; i < 12; i++) { Doodle.Visit("bena"); Doodle.Visit("tit"); } int full = Ink(); Doodle.Visit("bena"); Ok("het cho thi thoi, noi la bang kin", Ink() == full && (Lang.En ? Doodle.Say("bena") != null : Doodle.Say("bena").Contains("kín")), full + ""); Gallery.board = null; string all = ""; Life.Del("vk:bena"); for (int i = 0; i < 6; i++) { Gallery.board = null; Doodle.Visit("bena"); if (Ink() < 15) all += i + " "; all += Doodle.Say("bena") == null ? i + "? " : ""; } Ok("du sau hinh", all == "", all);
            Doodle.Visit("bena"); Gallery.board = null; Ok("bang xoa roi thi khong khoe nua", Doodle.Say("bena") == null); Room.Store("truong-bang"); Doodle.Visit("tit"); Ok("bang cat trong thung thi khong ve", Gallery.board == null); Fresh(g); g.home = null; Home(g);
        }

        static void Demo(int slot, int sketch, int bg, params int[] fills) // tranh mẫu để chụp: nét phác đổ màu
        {
            var px = Gallery.all[slot].px; var im = Art.Img("props/phac21"); for (int i = 0; i < px.Length; i++) px[i] = Gallery.NO; for (int y = 0; y < 16; y++) for (int x = 0; x < 24; x++) if (im.px[y * im.w + sketch * 24 + x].a > 0) px[y * 24 + x] = 4;
            void Fill(int s, byte c) { if (px[s] != Gallery.NO) return; var q = new Stack<int>(); q.Push(s); while (q.Count > 0) { int i = q.Pop(); if (px[i] != Gallery.NO) continue; px[i] = c; int x = i % 24, y = i / 24; if (x > 0) q.Push(i - 1); if (x < 23) q.Push(i + 1); if (y > 0) q.Push(i - 24); if (y < 15) q.Push(i + 24); } }
            Fill(0, (byte)bg); Fill(23, (byte)bg); Fill(15 * 24, (byte)bg); Fill(383, (byte)bg); int k = 0; for (int i = 0; i < px.Length; i++) if (px[i] == Gallery.NO) Fill(i, (byte)fills[k++ % fills.Length]);
        }

        static void Keep(Game g)
        {
            Fresh(g); for (int i = 0; i < 10; i++) Life.Set("sg:" + Songs.All[i].id, 1); Market.Step(g); Ok("thuoc 10 bai: thay Khoi gui dan hac", Life.N("kv:kv-danhac") == 1); Ok("32 ky vat", Market.Keeps.Length == 32);
        }

        /// <summary>cảnh chụp thử (Shot.cs, mã bắt đầu bằng m22-)</summary>
        public static void Scene(Game g, string s)
        {
            string k = s.Substring(4); Shot.At(g, k.StartsWith("dem") ? 22f : 10f); Fresh(g); g.money = 3450000; UnityEngine.Random.InitState(7);
            Have("giuong"); void Cats(params string[] ids) { foreach (var id in ids) { Town.furn.Add("meo-" + id); Life.Mark("catate:" + id); } }
            void Use(string id) { g.home.TestUse(id); }
            string set = null; foreach (var x in Market.Sets) if (k == "bo-" + x.id) set = x.id;
            if (set != null) { Cats("muop", "mun"); Life.Set("rooms", 1); HaveSet(set); Home(g); return; }
            if (k.StartsWith("ngoi-")) { string id = k.Substring(5); Have(id); Home(g); Use(id); return; }
            if (k.StartsWith("bam-")) { string id = k.Substring(4); Life.Set("rooms", 1); Have(id); Home(g); g.home.Go(1); Room.TakeOut(id); g.home.Refresh(); Use(id); return; }
            if (k.StartsWith("say-")) { string id = k.Substring(4); Have(id); Home(g); Use(id); return; }
            switch (k)
            {
                case "piano": case "piano-play": case "piano-tap": case "piano-all": case "piano-mine": case "organ": case "dan": case "hac": case "trong": case "trong-tap": case "trongnho": case "guitar": case "dien": case "guitar-tap":
                {
                    Cats("muop", "mun", "ba-tam"); string id = k.StartsWith("piano") ? "nhac-piano" : k == "organ" ? "nhac-organ" : k == "dan" ? "choi-dan" : k == "hac" ? "kv-danhac" : k.StartsWith("trong") && k != "trongnho" ? "nhac-trong" : k == "trongnho" ? "trong" : k == "dien" ? "nhac-dien" : "guitar";
                    Have(id); Life.Set("sg:sao", 2); Life.Set("sg:buom", 1); if (k == "piano-mine") Songs.Keep(new List<(int, float)> { (60, 0), (64, .3f), (67, .25f), (72, 4), (71, .3f), (69, .3f), (67, .3f) }, 0); Home(g); NhacScreen.Open(g, id);
                    if (g.ui.minigame is NhacScreen n && id != "choi-dan") { n.TestSel(k == "piano-play" ? 3 : k == "piano-tap" ? 8 : k == "piano-mine" ? 14 : k == "hac" ? 13 : 6); if (k == "piano-play" || k == "hac") n.TestState(1); if (k == "piano-tap") { n.TestState(2); for (int i = 0; i < 9; i++) n.TestHit(n.TestNext); } }
                    if (k == "trong-tap") { var d = (DrumScreen)g.ui.minigame; d.TestMode(2, 1); d.TestHit(d.TestNext); d.TestHit(d.TestNext); } if (k == "guitar-tap") { var d = (GuitarScreen)g.ui.minigame; d.TestMode(2, 1); d.TestHit(d.TestNext); } break;
                }
                case "thung": case "thung-kq": Have("game-thung"); Home(g); Life.Set("gm:brick", 11); Life.Set("gm:ga", 1830); ArcadeScreen.Open(g, "game-thung"); if (k == "thung-kq") ((ArcadeScreen)g.ui.minigame).TestDone(3, 1, 22.4f); break;
                case "dua": Have("game-dua"); Home(g); { var a = ArcadeScreen.TestNew(g, "game-dua"); a.TestDone(0, 1, 24.6f); } break;
                case "dua-choi": Have("game-dua"); Home(g); ArcadeScreen.Open(g, "game-dua"); break;
                case "tv": Have("game-tv"); Home(g); ArcadeScreen.Open(g, "game-tv"); break;
                case "bida": case "bida-choi": Have("game-bida"); Home(g); ArcadeScreen.Open(g, "game-bida"); if (k == "bida-choi" && g.ui.minigame is MinigameTest mt && mt.inner is Billiard b) { b.Shoot(new Vector2(600, 14)); b.TestStep(.7f); } break;
                case "chay": Have("tap-chay", "tap-bao", "tap-ta"); Cats("muop"); Home(g); Use("tap-chay"); break;
                case "dam": Have("tap-chay", "tap-bao", "tap-ta"); Home(g); for (int i = 0; i < 6; i++) Use("tap-bao"); break;
                case "ta": Have("tap-ta"); Home(g); Use("tap-ta"); break;
                case "leu": Have("kv-leu"); Cats("muop"); Home(g); Use("kv-leu"); break;
                case "meo": Cats("muop", "mun", "ba-tam", "tro"); Have("nhac-piano", "ke-sach", "ngoai-ghe", "tra-ban"); Home(g); RoomCats.TestOff(); RoomCats.TestSeat("muop", "nhac-piano"); RoomCats.TestSeat("mun", "ke-sach"); RoomCats.TestSeat("ba-tam", "ngoai-ghe"); RoomCats.TestSeat("tro", "giuong"); break;
                case "buom": Have("cay-canh", "vuon-co", "vuon-leo", "vuon-kehoa"); Home(g); Use("vuon-co"); break;
                case "dem": Have("den-cay", "long-den", "day-sao", "be-ca", "caphe-open", "mo-daytim"); Cats("muop"); Home(g); break;
                case "dem-tv": Have("ma-tv", "ma-bi"); Cats("muop", "mun"); Home(g); Use("ma-tv"); break;
                case "dem-tat": Have("den-cay", "long-den"); Home(g); Life.Set("tat:den-cay", 1); Life.Set("tat:long-den", 1); break;
                case "tu": Have("ngoai-tuao"); Home(g); Use("ngoai-tuao"); break;
                case "thu": Have("truong-bancogiao"); Home(g); for (int i = 0; i < 3; i++) Use("truong-bancogiao"); break;
                case "sach": Have("ma-sach"); Home(g); Use("ma-sach"); break;
                case "ve": case "ve2": Cats("muop"); Have("ve-gia", "ve-dodang"); Home(g); PaintScreen.Open(g, k == "ve" ? "ve-gia" : "ve-dodang"); ((PixelPad)g.ui.minigame).TestCursor(16, 5); break;
                case "ve3": case "ve-tuong": case "ve-tuong2":
                    Have("ve-gia"); Gallery.SlotOf("ve-gia"); Demo(1, 4, 24, 13, 16, 13); Demo(2, 0, 25, 12, 0, 12); Demo(3, 7, 16, 10, 12, 9); Demo(4, 8, 28, 16, 9, 0); Demo(5, 11, 18, 26, 29, 12); Demo(6, 10, 22, 9, 0, 17); Demo(7, 6, 19, 28, 17, 28); for (int i = 0; i < 8; i++) { Gallery.all[i].frame = i % 4; Gallery.all[i].title = i; }
                    if (k == "ve-tuong2") Life.Set("rooms", 1); Home(g); if (k == "ve3") { Gallery.Hang(g, 1); PaintScreen.Open(g, "ve-gia"); ((EaselScreen)g.ui.minigame).Pick(2); break; }
                    if (k == "ve-tuong2") { g.home.Go(1); Room.TakeOut("ve-gia"); } for (int i = 1; i < 8; i++) Gallery.Hang(g, i); g.home.Refresh(); Use("tranh-ve-3"); break;
                case "ve-tang": case "ve-datang": case "ve-khen":
                    for (int i = 0; i < 8; i++) Demo(i, new[] { 4, 0, 7, 8, 11, 10, 6, 9 }[i], new[] { 24, 25, 16, 28, 18, 22, 19, 12 }[i], 13, 16, 10, 0); for (int i = 0; i < 8; i++) { Gallery.all[i].frame = i % 4; Gallery.all[i].title = i; } Have("ve-gia"); Life.Set("ve_s:ve-gia", 99); Home(g); Gallery.Hang(g, 0); Life.Set("gm:nga", 1);
                    if (k == "ve-datang") { var who = new[] { "nga", "tit", "mai", "sau", "duy", "tu" }; for (int i = 0; i < who.Length; i++) Gallery.Give(g, i, who[i]); Life.Set("ve_g:mai", 2); g.ui.minigame = new GivenScreen(g, null); ((GivenScreen)g.ui.minigame).TestSel(2); break; }
                    Life.Set("gs:nga", 2); Guests.Test(g, "nga"); if (k == "ve-khen") { Guests.Talk(g); break; } g.ui.minigame = new GiveScreen(g, "nga", Lang.T("Dì Nga"), i => { }); break;
                case "bang": case "bang-phong": Have("truong-bang"); Home(g); PaintScreen.Open(g, "truong-bang"); { var p = (PixelPad)g.ui.minigame; p.TestTool(0, 0); p.TestDrag(1, 2, 1, 7); p.TestDrag(4, 2, 4, 7); p.TestDrag(2, 4, 3, 4); p.TestTool(0, 16); p.TestDrag(7, 2, 7, 7); p.TestTool(0, 28); p.TestDrag(11, 3, 14, 6); p.TestDrag(14, 3, 11, 6); p.TestTool(0, 24); p.TestDrag(16, 8, 18, 8); } if (k == "bang-phong") { Clear(g); Gallery.Refresh(); } break;
                case "vuonda": case "vuonda-phong": case "vuonda-chan":
                    Cats("muop", "mun"); Have("tra-vuonda"); Home(g); if (k == "vuonda-chan") { Gallery.Paws(5); Life.Set("cat_chan", g.day); } PaintScreen.Open(g, "tra-vuonda"); if (k != "vuonda-chan") { var s2 = (SandScreen)g.ui.minigame; s2.TestFlat(); var l = new List<float>(); for (int i = 0; i <= 40; i++) { l.Add(5.5f + Mathf.Cos(i * .16f) * 5.2f); l.Add(6 + Mathf.Sin(i * .16f) * 5.5f); } s2.TestDrag(l.ToArray()); s2.TestDrag(12, 2.5f, 25, 2.5f); s2.TestTeeth(5); s2.TestDrag(0, 26, 8, 24, 16, 26, 25, 24); }
                    if (k == "vuonda-phong") { Clear(g); Gallery.Refresh(); } break;
                case "ho": case "ho-1": case "ho-2": case "ho-3": case "ho-tha": case "ho-trong": case "ho-be": case "ho-phong": case "ho-con":
                    Cats("muop", "mun"); Town.furn.Add("be-ca"); Have("kv-hoca"); if (k == "ho-phong") Have("cay-canh");
                    foreach (var f in new[] { "ca-tre", "chep-vang", "ca-tra", "ca-loc", "tom-cang", "chep-vang" }) { if (k == "ho-trong") break; Give(f, 1); Tank.Put(g, "kv-hoca", f); } Give("ca-diec", 1); Tank.Put(g, "be-ca", "ca-diec"); Give("ca-bong", 1); Tank.Put(g, "be-ca", "ca-bong"); for (int i = 0; i < 12; i++) { g.day++; if (k != "ho-tha") Tank.Feed(g, "kv-hoca"); } if (k == "ho-con") Tank.Breed(g, "kv-hoca", 0); Life.Set("hcf:kv-hoca", g.day - 1); if (k.Length == 4 && k[3] >= '1' && k[3] <= '3') Life.Set("hcx:kv-hoca", k[3] - '0');
                    Give("ca-ro", 3); Give("luon", 1); Give("ca-lang", 2); Give("ca-me", 1); Home(g); if (k == "ho-phong") break; TankScreen.Open(g, k == "ho-be" ? "be-ca" : "kv-hoca"); { var s3 = (TankScreen)g.ui.minigame; s3.TestRun(9); if (k == "ho-tha") s3.TestAdd(); if (k == "ho-2") { s3.TestSel = 1; s3.TestFeed(); s3.TestRun(1.6f); } if (k == "ho-con") s3.TestSel = 6; } break;
                case "ghe": case "ghe-lan": case "ghe-menu": case "ghe-hoang": case "ghe-ca": case "ghe-tranh":
                    Cats("muop"); Have("nhac-piano", "tra-ban", "cay-canh", "be-ca"); if (k == "ghe-tranh") for (int i = 0; i < 3; i++) { Demo(i, new[] { 4, 0, 7 }[i], 24, 13, 16, 10); Gallery.Hang(g, i); } Life.Set("mg_next", int.MaxValue); Home(g); g.home.Update(.01f); if (k != "ghe-lan") foreach (var cc in CatGuest.All) Life.Set("mgs:" + cc.id, 1); if (k == "ghe-menu") Life.Set("mg:do-re", 5);
                    { string who = k == "ghe-hoang" ? "trang" : k == "ghe-ca" ? "them" : k == "ghe-tranh" ? "giam-khao" : "do-re"; CatGuest.TestCome(g, who, k != "ghe", g.home.TestFree); if (k == "ghe-menu") CatGuest.Menu(g); } break;
                case "ghe-so": case "ghe-so2": case "ghe-so3": case "ghe-so4": case "ghe-sokhach":
                    Home(g); Guests.TestAll(2); { int i = 0; foreach (var cc in CatGuest.All) { if (i % 3 != 2) { Life.Set("mgn:" + cc.id, 1 + i % 5); Life.Set("mg:" + cc.id, new[] { 2, 5, 0, 12, 5, 0, 9 }[i % 7]); Life.Set("mgd:" + cc.id, 350 + i % 9); Life.Set("mgm:" + cc.id, i % 7 == 3 || i % 7 == 6 ? 1 : 0); Life.Set("mgi:" + cc.id, 1 + (cc.id == "them" ? Array.FindIndex(Town.All, f => f.id == "be-ca") : cc.set == null ? -1 : Array.FindIndex(Town.All, f => f.set == cc.set))); } i++; } }
                    if (k == "ghe-sokhach") GuestBook.Open(g); else CatBook.Open(g, k == "ghe-so" ? "phan" : k == "ghe-so2" ? "lem" : k == "ghe-so3" ? "them" : "so-tam"); break;
                case "ghe-vang": Have("nhac-piano", "vuon-co"); Home(g); { var l = new List<Guests.Row>(); for (int i = 0; i < 2; i++) l.Add(CatGuest.AwayRow(g, 8, 0)); g.ui.minigame = new AwayBoard(g, l, 8); } break;
                case "oq": case "oq-luat": case "oq-chon": case "oq-rai": case "oq-an": case "oq-thang": case "oq-thua": case "oq-meo": case "oq-tay": case "oq-moi": case "oq-benA":
                {
                    if (k != "oq-tay") Cats("mun", "muop"); Have("kv-husoi", "tham"); if (k != "oq-luat") { Life.Set("oq_n", 7); Life.Set("oq_w", 4); } Home(g); foreach (var t in Guests.All) Life.Set("gs:" + t.key, 2); if (k == "oq-moi") { Kitchen.dishes.Clear(); Demo(0, 4, 24, 13, 16, 13); Have("ve-gia"); Guests.Test(g, "bena"); Guests.Talk(g); break; }
                    if (k == "oq-meo" || k == "oq-tay") OQuanScreen.OpenCat(g); else OQuanScreen.TestNew(g, k == "oq" ? "sau" : k == "oq-benA" ? "bena" : k == "oq-thua" ? "tit" : "nga"); var s4 = (OQuanScreen)g.ui.minigame; if (k == "oq-luat" || k == "oq") break; var R = new System.Random(3);
                    if (k == "oq-thang") { s4.TestEnd(41, 29); break; } if (k == "oq-thua") { s4.TestEnd(22, 48); break; } for (int i = 0; i < 3; i++) { for (int j = 0; j < 40 && s4.TestState != 0; j++) s4.TestStep(.5f); var (a, d) = s4.TestS.Think(0, 1, R); s4.TestGo(a, d); if (i < 2) s4.TestStep(1); }
                    if (k == "oq-rai") s4.TestStep(.7f); else if (k == "oq-an") { for (int j = 0; j < 400 && s4.TestPop == 0; j++) s4.TestStep(.05f); s4.TestStep(.2f); } else { for (int j = 0; j < 60 && s4.TestState != 0; j++) s4.TestStep(.5f); for (int j = 0; j < 5; j++) if (s4.TestS.d[j] > 0) s4.TestSel(j); } break;
                }
                case "kv5": case "kv5-dem": Cats("muop", "mun"); Have("kv-thammeo", "kv-cuccu", "kv-tranhbien", "kv-hopnhac", "kv-husoi"); Home(g); Use(k == "kv5" ? "kv-hopnhac" : "kv-thammeo"); break;
                case "dai-phong": case "dai": case "dai-doc": case "dai-xong": case "dai-gui": case "dai-so": case "dai-so2": case "dai-ngay": case "dai-ma": case "loa": case "loa-pho":
                {
                    Cats("muop", "mun", "bong"); Have("kv-dai", "cay-canh", "tham"); g.day = 12; if (k == "loa-pho") { g.LeaveHome(); Clear(g); } else Home(g); if (k == "dai-phong") { Use("kv-dai"); Clear(g); break; }
                    if (k == "loa" || k == "loa-pho") { Life.Set("lp", 3); Dai.Tick(g); break; } if (k == "dai-ngay") { Life.Set("dk:bun", 3); RadioScreen.Open(g); break; } int cnt = 0; if (k != "dai") foreach (var l in Dai.All) if (l.kind < 2 && cnt++ < (k == "dai-so2" ? 99 : k == "dai-so" ? 7 : 5)) Life.Set("dk:" + l.id, cnt);
                    if (k == "dai-ma") { Life.Set("dk:ngay", 1); foreach (var l in Dai.All) if (l.kind == 1 && l.id != "aotrang") Life.Set("dk:" + l.id, 2); Dai.Chose(g, "ao_trang", 1); Life.Set("hapc:ao_trang.1", 3); } RadioScreen.Open(g); var rd = (RadioScreen)g.ui.minigame; if (k == "dai") break;
                    if (k.StartsWith("dai-so")) { rd.TestShow(k == "dai-so" ? "dongho" : "aotrang"); break; } rd.TestNext(); if (k == "dai-doc") { rd.TestType(2.6f); break; } rd.TestNext(); if (k == "dai-gui") rd.TestNext(); break;
                }
                case "vong": case "vong-ung": case "vong-10": case "vong-phong":
                {
                    var allc = Shipper.Cats.All; if (k == "vong-10" || k == "vong-phong") foreach (var cc in allc) Cats(cc.id); else Cats("muop", "mun", "dai-ca"); Have("kv-vongco", "cay-canh", "tham"); int i = 0; if (k != "vong") foreach (var cc in allc) if (Shipper.Cats.Home(cc)) Life.Set("vc:" + cc.id, i++ % 8 + 1); Home(g); if (k == "vong-phong") break; CollarScreen.Open(g); var cs = (CollarScreen)g.ui.minigame; if (k == "vong-ung") { cs.TestSel(2); cs.TestWear(7); } if (k == "vong-10") { cs.TestSel(8); cs.TestWear(4); } break;
                }
                case "khoe": case "khoe-dang": case "khoe-dau": case "khoe-toi": case "khoe-den": case "khoe-tam": case "khoe-men":
                {
                    g.day = 14; if (k != "khoe-dau") { Cats("muop", "mun", "ba-tam"); Guests.TestAll(2); foreach (var id in new[] { "tra-ban", "tra-binhphong", "vuon-co", "vuon-leo", "choi-tau", "ngoai-den", "ma-hom", "ke-sach" }) if (Town.Def(id) != null) Have(id); Life.Set("vc:mun", 3); Life.Set("cm_n", 4); Life.Set("cm_f", 87); } if (k == "khoe-den" || k == "khoe-toi") Have("kv-denquay"); Home(g); if (k == "khoe-den") break;
                    g.home.Snap(); g.home.Draw(g.ui); Photo.flash = 0; var ps = (PostScreen)g.ui.minigame; if (k == "khoe") break; if (k == "khoe-tam" || k == "khoe-men") ps.TestCap(k == "khoe-tam" ? 13 : 14); ps.TestSend(0); ps.TestTime(30); break;
                }
                case "veke": case "veke-bang": case "veke-tit":
                {
                    Cats("muop"); Have("truong-bang", "truong-bancogiao", "cay-canh"); Life.Set("gs:bena", 2); Life.Set("gs:tit", 2); Life.Set("vk:bena", k == "veke-bang" ? 2 : 0); Doodle.Visit("bena"); if (k != "veke") Doodle.Visit("tit"); Home(g); if (k == "veke-bang") { PaintScreen.Open(g, "truong-bang"); break; } Life.Del("vk_say:bena"); if (k == "veke") { Life.Set("vk_say:bena", 1); } Guests.Test(g, k == "veke" ? "bena" : "tit"); if (k == "veke") Life.Set("vk_say:bena", 1); Guests.Talk(g); break;
                }
                case "keeps2": Life.Set("oq_w", 3); Life.Set("hc_tha", 10); Have("kv-hoca", "kv-danhac", "kv-husoi", "kv-cuccu"); Home(g); MarketScreen.Open(g, 2); ((MarketScreen)g.ui.minigame).TestPick(21, -1); break;
                case "keeps": Life.Set("sg:sao", 1); Have("kv-hoca", "kv-danhac"); Home(g); MarketScreen.Open(g, 2); ((MarketScreen)g.ui.minigame).TestPick(18, -1); break;
            }
        }
    }
}
#endif
