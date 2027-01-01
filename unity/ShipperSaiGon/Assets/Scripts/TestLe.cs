#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra lễ mỗi tháng ở bản giờ thật (Le.cs): -shot selftest9, hoặc selftest9-<phần>. Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class TestLe
    {
        static int bad, all;
        static double keep;
        static void Ok(string n, bool b, string more = "") { all++; if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        static void Fresh(Game g) { if (g.home != null) g.LeaveHome(); Toys.Leave(); Life.Import(null); Lam.Import(null); Town.furn.Clear(); Clear(g); g.money = 100000000; Life.Set("rent_city", 1); Life.Set("v20", 1); Life.Set("v21", 1); Rent.Due = g.day + 20; PhoneUI.inbox.Clear(); PhoneUI.Msg = null; }
        /// <summary>nhảy tới giữa trưa một ngày thật; map giữ nguyên</summary>
        static void To(Game g, int y, int m, int d, float h = 12) { RealTime.offsetH += (new DateTime(y, m, d).AddHours(h) - RealTime.Now).TotalHours; g.day = RealTime.Day; g.SkipGap(); }

        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f); keep = RealTime.offsetH;
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { Fresh(g); a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } RealTime.offsetH = keep; g.day = RealTime.Day; Clear(g); }
            Part("lich", "lich le", () => Calendar(g)); Part("loi", "loi Di Nga", () => Words(g)); Part("tem", "tem le", () => Stamps(g)); Part("quay", "quay bon khu", () => Corners(g)); Part("tro", "luat ba tro", () => Rules(g)); Part("treo", "phu treo do", () => Hang(g)); Part("lam", "ban cam bong", () => Vase(g)); Part("ten", "ten don rut gon", () => ShortNames(g)); Part("bo", "bay le mot tuan", () => Weeks(g)); Part("so", "so choi le", () => Books(g)); Part("trai", "cam trai o ho", () => Camp(g)); Part("khu", "khu choi cua le", () => Areas(g)); Part("an", "le am thuc", () => Eats(g)); Part("p8", "le 8 thang 3", () => Flowers(g)); Part("hoa", "tuan duong hoa", () => Photos(g)); Part("sn", "sinh nhat Giao Le", () => Cakes(g)); Part("he", "tuan don he", () => Beach(g)); Part("nhac", "am nhac", () => Band(g)); foreach (var (k, _) in Hen) { string l = k; Part("chuyen_" + l, "chuyen le " + l, () => Chuyen(g, l)); }
            Debug.Log("TEST XONG le " + part + " hong=" + bad + " tong=" + all);
        }

        // ---------- chụp hình: -shot le-<cảnh>, ngày thật giả bằng -fakeclock ----------
        public static void Scene(Game g, string s)
        {
            Fresh(g); Shot.At(g, RealTime.Hour); g.day = RealTime.Day; g.mapTitleT = 0; Life.Set("temhd", 1); Level.lv = 4; var f = Season.Cur; var p = s.Split('-');
            void Have(int n) { foreach (var x in Le.Set(f)) if (n-- > 0) { Town.furn.Add(x.id); Room.AutoPlace(x.id); } }
            void At(int map) { g.SwitchMap(map, 1); g.mapTitleT = 0; var q = Season.StallPos(g.world); g.P.x = q.x + 70; g.P.y = q.y + 26; g.P.sp = 0; g.SnapCamera(); }
            Life.Set("tem:" + f.key, 23);
            switch (p[1])
            {
                case "sap": At(p.Length > 2 ? int.Parse(p[2]) : 1); break;                       // đứng gần sạp ở map n
                case "doi": At(1); Have(3); Le.Earn(g, Le.DON, 2); Le.Played(g, "can"); Le.Earn(g, Le.TANG); Le.Stall(g); if (p.Length > 2) ((GridShop)g.ui.minigame).Key(int.Parse(p[2])); break;
                case "mua": At(1); Le.Stall(g); ((GridShop)g.ui.minigame).ShotTab(1); break;
                case "quay": { g.SwitchMap(p.Length > 2 ? int.Parse(p[2]) : 1, 1); g.mapTitleT = 0; var (id, q) = Fair.Stalls(g.world)[0]; g.P.x = q.x - 62; g.P.y = q.y + 24; g.P.sp = 0; g.SnapCamera(); g.ui.modal = null; g.fade = 0; if (p.Length > 3) { Life.Set("ve", 64); Fair.Enter(g, id); } return; } // quầy riêng của khu; thêm -noi thì mở bảng hỏi
                case "treo": // le-treo-<map>[-<chặng>[-<nhà thứ mấy>]]: không ghi chặng thì đứng ngoài phố; 0 mới vô, 1 đang kéo món thứ hai, 2 còn một món, 3 xong
                {
                    int A(int i, int d) => p.Length > i ? int.Parse(p[i]) : d; int st = A(3, -1);
                    g.SwitchMap(A(2, 1), 1); g.mapTitleT = 0; var n = Treo.Cho[A(4, 0)]; g.P.x = n.at.x + n.ben * 8; g.P.y = n.l.bottom + 25; g.P.sp = 0; g.SnapCamera();
                    if (st == 9) { g.ui.phoneOpen = true; PhoneUI.app = PhoneUI.MAP; } // coi biểu tượng trên bản đồ
                    if (st < 0 || st > 3) break;
                    Treo.Vao(g, n.stop.id); var s0 = (TreoScene)g.ui.minigame; int co = s0.TestMon.Count; if (st == 1) { s0.TestTreo(1); var q = s0.TestCho(1); s0.TestCam(1, (int)q.x + 26, (int)q.y - 22); } else if (st == 2) s0.TestTreo(co - 1); else if (st == 3) s0.TestTreo(co);
                    break;
                }
                case "lam": // le-lam-<map>[-<chặng>]: không ghi chặng thì đứng ngoài công viên; 0 mới vô, 1 đang kéo, 2 cắm xong đang chọn, 3 đem về, 4 bày trong phòng, 5 đem tặng, 6 vô nhà người được tặng
                {
                    int A(int i, int d) => p.Length > i ? int.Parse(p[i]) : d; int st = A(3, -1); g.SwitchMap(A(2, 1), 1); g.mapTitleT = 0; var q = Lam.Cho(g.world); g.P.x = q.x + (st < 0 ? 20 : 46); g.P.y = q.y + (st < 0 ? 16 : 24); g.P.sp = 0; g.SnapCamera(); g.ui.modal = null; g.fade = 0; if (st < 0) return;
                    Lam.Enter(g); var s0 = (LamScene)g.ui.minigame; var mau = new[] { (0, -9, 14), (0, 10, 16), (2, 0, 7), (4, -8, 3), (3, 9, 4), (7, -14, 5), (7, 15, 7) }; if (st == 0) return;
                    for (int i = 0; i < (st == 1 ? 4 : mau.Length); i++) s0.TestDat(mau[i].Item1, mau[i].Item2, mau[i].Item3); if (st == 1) { s0.TestCam(A(4, 3), A(5, 360), A(6, 150)); return; }
                    s0.Key(-1); if (st == 2) return; s0.Draw(g.ui, .5f); s0.Key(A(4, st == 5 || st == 6 ? 1 : 0)); if (st == 3) return; s0.Draw(g.ui, .01f); s0.Draw(g.ui, 2); s0.Key(-1);
                    if (st == 4) { Town.furn.Add("giuong"); g.EnterHome(); g.home.TestNote("le-lam-" + Lam.Nay.le); return; }
                    var ban = Array.Find(Friends.All, x => x.key == (p.Length > 5 ? p[5] : "ba_tu")); g.story.done.Add(ban.intro); Friends.Add(g, ban, 60, true); if (st == 5) { Friends.TestGifts(g, ban); return; }
                    Lam.Tang(Lam.Goi[0], ban.key); NhaScene.Open(g, ban.key); return;
                }
                case "the": // thẻ đơn có tên dài: le-the
                {
                    var l = g.story.TestTitles(); var lot = g.world.custLots; Order D(string id, int pay, int st) => new Order { it = Data.Items[1], shop = Data.Items[1].lot, c = lot[7], d = 900, name = Data.Names[0], ttl = 40, pay = pay, story = id, title = l.Find(x => x.id == id).title, stage = st, t = 74, cookNeed = 9 };
                    At(1); g.orders.offers.Clear(); g.orders.active.Clear(); g.orders.offerTimer = 99; g.orders.offers.Add(D("tr_khong_ai_hoi", 25000, 0)); g.orders.offers.Add(D("anh_tuan_chan_duong", 120000, 0)); g.orders.active.Add(D("con_ga_song", 45000, 0)); g.orders.active.Add(D("be_na_banh_sinh_nhat", 60000, Order.DELIVER)); break;
                }
                case "choi": At(p.Length > 3 ? int.Parse(p[3]) : 1); Life.Set("so:" + f.key, p.Length > 2 ? int.Parse(p[2]) : 0); if (p.Length > 4) Le.Stall(g, true); else Le.Stall(g); { var gs = (GridShop)g.ui.minigame; gs.ShotTab(gs.tabs.Length - 1); } break; // le-choi-<bit>-<map>[-dt]: trang sổ chơi ở sạp, hay mở từ điện thoại
                case "khu": { int A(int i, int d) => p.Length > i ? int.Parse(p[i]) : d; g.SwitchMap(A(2, 0), 1); g.mapTitleT = 0; var b = Season.Park(g.world); g.P.x = (b.ox + A(3, 90) / 10f) * World.T; g.P.y = (b.oy + A(4, 60) / 10f) * World.T; g.P.sp = 0; g.SnapCamera(); break; } // le-khu-<map>-<x>-<y>: đứng trong công viên, toạ độ một phần mười ô
                case "cua": { g.SwitchMap(Maps.homeMap, 1); g.mapTitleT = 0; var d = g.world.home.door; g.P.x = d.x - 46; g.P.y = d.y + 34; g.P.sp = 0; g.SnapCamera(); break; } // le-cua: đứng trước nhà trọ
                case "vao": { g.SwitchMap(LeKhu.Nay.map, 1); g.mapTitleT = 0; var q = LeKhu.TestCho(p[2]); g.P.x = q.x; g.P.y = q.y + 6; g.P.sp = 0; g.SnapCamera(); g.fade = 0; g.ui.modal = null; if (p.Length < 4) return; LeKhu.Vao(g, p[2]); for (int i = 4; i < p.Length; i++) { var m = g.ui.modal; if (m != null) { g.ui.modal = null; m.cb?.Invoke(int.Parse(p[i])); } } return; } // le-vao-<chỗ>[-x[-<nút>...]]: đứng ngay chỗ ghé; thêm -x thì mở bảng hỏi, số sau là bấm nút thứ mấy
                case "hinh": Town.furn.Add("giuong"); Town.furn.Add(LeKhu.Hinh(f.key)); Room.AutoPlace(LeKhu.Hinh(f.key)); g.EnterHome(); g.home.TestNote(LeKhu.Hinh(f.key)); break; // tấm hình thưởng treo trong phòng
                case "so": Have(4); Le.Earn(g, Le.DON, 3); Le.Stall(g, true); break;
                case "ky": Town.furn.Clear(); Town.furn.Add("giuong"); foreach (var x in LeKhu.DoKy()) { Town.furn.Add(x.id); Room.AutoPlace(x.id); } g.EnterHome(); if (p.Length > 2) g.home.TestNote("le-ky-" + p[2]); break; // bảy món để dành sau bảy chuyện
                case "phong": Town.furn.Add("giuong"); Have(99); g.EnterHome(); if (p.Length > 2) g.home.TestNote("le-" + p[2]); break; // cả bộ bày trong phòng
                case "nay": At(1); Have(4); g.ui.phoneOpen = true; PhoneUI.app = PhoneUI.TODAY; break;
                case "op": At(1); Life.Set("case:" + Le.CaseOf(f), 1); Life.Set("case_cur", Array.IndexOf(PhoneUI.CaseIds, Le.CaseOf(f))); PhoneUI.casePage = 99; g.ui.phoneOpen = true; PhoneUI.app = p.Length > 2 ? PhoneUI.HOME : PhoneUI.SETTINGS; break;
            }
            g.ui.modal = null; g.fade = 0;
        }

        static void Calendar(Game g)
        {
            string gap = "", len = "", hole = "";
            for (int y = 2026; y <= 2035; y++)
            {
                var month = new HashSet<int>(); var run = new Dictionary<int, List<(DateTime t, int k)>>();
                for (var t = new DateTime(y, 1, 1); t.Year == y; t = t.AddDays(1)) { var (f, k) = Le.On(t); if (f < 0) continue; month.Add(t.Month); if (!run.TryGetValue(f, out var l)) run[f] = l = new List<(DateTime, int)>(); l.Add((t, k)); }
                foreach (var kv in run)
                {
                    int main = 0; for (int i = 0; i < kv.Value.Count; i++) { if (kv.Value[i].k >= 0 && kv.Value[i].k <= 2) main++; if (i > 0 && (kv.Value[i].t - kv.Value[i - 1].t).Days != 1) hole += y + ":" + kv.Key + " "; if (i > 0 && kv.Value[i].k != kv.Value[i - 1].k + 1) hole += y + ":k" + kv.Key + " "; }
                    int want = kv.Key == Season.TET ? -1 : kv.Key < 4 ? 14 : 7; int n = kv.Value.Count;
                    if (main != 3 || (want < 0 ? n < 14 || n > 15 : n != want)) len += y + ":" + kv.Key + "=" + n + "/" + main + " ";
                }
                if (run.Count != 11) len += y + ": co " + run.Count + " le ";
                // tháng nào cũng có lễ. Riêng tháng Giêng, tháng Hai (Tết sớm hay trễ) với tháng Chín (Trung Thu trễ) thì xét cả cụm: Tết không rơi vô tháng này thì rơi vô tháng kia, tháng Giêng còn có pháo bông đầu năm
                for (int m = 3; m <= 12; m++) if (!month.Contains(m)) gap += y + "/" + m + " ";
                if (!month.Contains(1) && !month.Contains(2)) gap += y + "/1-2 ";
            }
            Ok("moi nam 11 le, dai dung 1 hoac 2 tuan, le nao cung 3 ngay chinh", len == "", len); Ok("le khong dut quang", hole == "", hole); Ok("thang nao cung co le", gap == "", gap);
            string s = ""; void At(int y, int m, int d, int f, int k) { var r = Le.On(new DateTime(y, m, d)); if (r != (f, k)) s += d + "/" + m + "/" + y + "=" + r + " "; }
            At(2027, 1, 29, -1, 0); At(2027, 1, 30, 3, -5); At(2027, 2, 4, 3, 0); At(2027, 2, 5, 3, 1); At(2027, 2, 6, 3, 2); At(2027, 2, 12, 3, 8); At(2027, 2, 13, -1, 0); // Tết Đinh Mùi 2027: mùng Một là 6/2
            At(2027, 9, 1, -1, 0); At(2027, 9, 2, 0, -11); At(2027, 9, 15, 0, 2); At(2027, 9, 16, -1, 0); At(2028, 10, 3, 0, 2); At(2028, 1, 26, 3, 2);
            At(2027, 3, 8, 4, 2); At(2027, 10, 31, 1, 2); At(2027, 12, 25, 2, 2); At(2027, 12, 26, -1, 0);
            Ok("ngay am lich dung", s == "", s);
        }

        // ---------- tem và sạp (LeTem.cs) ----------
        static void Stamps(Game g)
        {
            To(g, 2027, 1, 18); Ok("ngoai mua thi khong co tem", Le.Earn(g, Le.DON) == 0 && Le.Tem == 0);
            To(g, 2027, 2, 1); int cap = 0, n = 0; foreach (int c in Le.Cap) cap += c; for (int k = 0; k < Le.Cap.Length; k++) for (int i = 0; i < 9; i++) n += Le.Earn(g, k);
            Ok("moi viec mot ngay chi toi muc", n == cap && Le.Tem == n, n + "/" + cap + " tem " + Le.Tem); Ok("lan dau duoc tem thi co loi nhan", Life.N("temhd") == 1);
            To(g, 2027, 2, 1, 27.8f); Ok("ba gio sang van la bua truoc", Le.Earn(g, Le.DON) == 0); To(g, 2027, 2, 1, 28.2f); Ok("qua bon gio sang thi tinh lai", Le.Earn(g, Le.DON) == 1 && Le.Done(Le.DON) == 1 && Le.Done(Le.TRO) == 0);
            Life.Import(null); To(g, 2027, 2, 3); Le.Played(g, "can"); Le.Played(g, "can"); int a = Le.Tem; Le.Played(g, "vong"); Le.Played(g, "ro"); int b = Le.Tem; Le.Played(g, "loto"); Ok("moi tro mot lan, nhieu nhat ba tro", a == 1 && b == 3 && Le.Tem == 3, a + " " + b + " " + Le.Tem);
            Life.Import(null); Le.Story(g); a = Le.Tem; Le.Story(g); Ok("chuyen mua le: mot lan mot nam", a > 0 && Le.Tem == a, a + " " + Le.Tem);
            // đổi trọn bộ
            var f = Season.Cur; var set = Le.Set(f); int sum = 0; string dup = ""; foreach (var x in set) { sum += x.tem; if (x.tem <= 0 || x.name == null || !Art.Has("props/room2-" + x.id)) dup += x.id + " "; }
            Ok("bo Tet 10 mon, 120 tem, mon nao cung co hinh", set.Length == 10 && sum == 120 && dup == "", set.Length + " " + sum + " " + dup);
            Life.Import(null); Town.furn.Clear(); Life.Set("tem:tet", set[0].tem - 1); string e = Le.Trade(g, f, set[0]); Ok("thieu tem thi khong doi duoc", e != null && !Town.Has(set[0].id) && Le.Tem == set[0].tem - 1, e);
            Life.Set("tem:tet", sum + 4); string bad2 = ""; foreach (var x in set) if (Le.Trade(g, f, x) != null || !Town.Has(x.id)) bad2 += x.id + " "; Ok("doi du bo, tru dung tem", bad2 == "" && Le.Tem == 4 && Le.Full(f) && Le.Own(f) == 10, bad2 + Le.Tem);
            Ok("du bo thi co op", Life.N("case:tet") == 1 && Life.N("lebo:tet") > 0); Ok("co roi thi khong doi nua", Le.Trade(g, f, set[0]) != null && Le.Tem == 4);
            var ex = Life.Export(); Life.Import(null); Life.Import(ex); Ok("luu roi mo lai van con tem", Le.Tem == 4 && Life.N("case:tet") == 1);
            To(g, 2027, 2, 14); Ok("het mua: khong hien tem", Le.Tem == 0 && !Le.Live); To(g, 2028, 1, 20); Ok("nam sau tem du con nguyen", Season.Now == Season.TET && Le.Tem == 4, Season.Now + " " + Le.Tem);
            // mấy màn mở được, hai tựa
            foreach (bool book in new[] { false, true }) { Clear(g); Le.Stall(g, book); var gs = g.ui.minigame as GridShop; for (int i = 0; i < 3; i++) gs?.Draw(g.ui, .02f); Ok("man sap mo duoc " + (book ? "tu dien thoai" : "o cong vien"), gs != null); }
        }

        /// <summary>tới giờ phố h kế tiếp</summary>
        static void Pho(Game g, float h) { RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .005; g.day = RealTime.Day; g.SkipGap(); }
        static void Click(Game g, int i) { var m = g.ui.modal; g.ui.modal = null; m?.cb?.Invoke(i); }
        // ---------- quầy riêng của bốn khu (Fair.cs) ----------
        static void Corners(Game g)
        {
            string s = ""; To(g, 2027, 2, 1); Pho(g, 10); int back = Array.IndexOf(Maps.All, g.world.map);
            for (int m = 0; m < Maps.All.Length; m++)
            {
                g.SwitchMap(m, 1); int need = m == 0 ? 4 : m < 5 ? 1 : 0, co = Food.stops.FindAll(x => x.kind == "fair").Count; bool sap = Food.stops.Exists(x => x.kind == "fest"); if (co != need || sap != m < 5) s += m + ":" + co + "," + sap + " "; if (m == 0 || m >= 5) continue;
                var st = Food.stops.Find(x => x.kind == "fair"); Fresh(g); To(g, 2027, 2, 1); Pho(g, 10); Fair.Enter(g, st.id); int nut = g.ui.modal == null ? -1 : g.ui.modal.buttons.Count, tien = g.money; Click(g, 0); var mg = g.ui.minigame; if (nut != 3 || mg == null || g.money != tien - Fair.COST) s += st.id + " mo " + nut + " " + (tien - g.money) + " "; // chơi, đổi quà, thôi
                Life.Set("ve", 60); g.ui.minigame = null; Fair.Enter(g, st.id); if (g.ui.modal.buttons.Count != 4) s += st.id + " nut co ve " + g.ui.modal.buttons.Count + " "; Click(g, 2); string qua = "le-" + (st.id == "vong" ? "chai" : st.id == "loto" ? "to" : st.id); if (!Town.Has(qua) || Life.N("ve") > 20) s += qua + " khong doi duoc, ve " + Life.N("ve") + " ";
                Clear(g); Pho(g, 23); Fair.Enter(g, st.id); if (g.ui.modal != null) s += st.id + " khuya van mo ";
            }
            Ok("moi khu mot quay, mot sap; doi, ho, pho Noel thi khong", s == "", s);
            // chơi trọn ba lượt ở quầy ném vòng: tiền, vé, tem
            Fresh(g); To(g, 2027, 2, 1); Pho(g, 10); g.SwitchMap(1, 1); int t0 = g.money, ve = 0; string l = ""; Fair.Enter(g, "vong");
            for (int i = 0; i < 3; i++)
            {
                Click(g, 0); if (!(g.ui.minigame is RingToss r)) { l += "luot " + i + " khong mo "; break; } for (int k = 0; k < 5; k++) { r.Nem(320, 212); for (int j = 0; j < 30; j++) Step(r, .05f); } r.Draw(g.ui, .5f); int cu = Season.Tickets; r.Key(-1); ve += Season.Tickets - cu;
            }
            Ok("ba luot: tru 60k, co ve, dung mot tem", l == "" && t0 - g.money == 3 * Fair.COST && ve >= 6 && Le.Tem == 1, l + (t0 - g.money) + " ve " + ve + " tem " + Le.Tem); Ok("het luot thi khong con nut choi", g.ui.modal == null || !g.ui.modal.buttons.Exists(x => x.Contains(Lang.T("Chơi một lượt"))));
            To(g, 2027, 2, 20); g.SwitchMap(1, 1); Ok("het mua thi don quay", !Food.stops.Exists(x => x.kind == "fair" || x.kind == "fest")); g.SwitchMap(back, 1);
        }
        // ---------- phụ bà con treo đồ (Treo.cs) ----------
        static int Nho() => Food.stops.FindAll(x => x.kind == "treo").Count;
        static bool Pho(Game g) { bool on = true; foreach (Transform c in g.world.root.parent) if (c.name == "Traffic" || c.name == "Peds" || c.name == "Incidents") on &= c.gameObject.activeSelf; return on; }
        static void Ve(Game g, float giay) { for (float t = 0; t < giay && g.ui.minigame is TreoScene s; t += .05f) s.Draw(g.ui, .05f); }
        static void Hang(Game g)
        {
            // lịch treo: mùa nào, khu nào, bữa nào cũng đủ ba nhà nhờ tới bữa cuối trước lễ, xóm treo dần chứ không gỡ bớt
            string s = "", tiLe = "", vuong = ""; var da = new List<Lot>(); var nho = new List<Lot>(); int back = Array.IndexOf(Maps.All, g.world.map), it = 99, nhieu = 0, gan = 999; To(g, 2027, 1, 25);
            for (int m = 0; m < 5; m++)
            {
                g.SwitchMap(m, 1); var w = g.world; var quen = new HashSet<Lot>(w.named.Values);
                foreach (var giua in new[] { new DateTime(2026, 9, 20), new DateTime(2026, 10, 25), new DateTime(2026, 12, 20), new DateTime(2027, 2, 1), new DateTime(2028, 1, 24), new DateTime(2029, 2, 10), new DateTime(2027, 3, 4), new DateTime(2027, 4, 12), new DateTime(2027, 5, 17), new DateTime(2027, 6, 3), new DateTime(2027, 7, 12), new DateTime(2027, 8, 17), new DateTime(2027, 11, 16) })
                {
                    int f = Le.On(giua).f, n = 0; var t = giua; while (Le.On(t.AddDays(-1)).f == f) t = t.AddDays(-1); var truoc = new HashSet<Lot>(); float dau = 0, cuoi = 0; string o = Maps.All[m].id + "/" + Season.All[f].key;
                    for (; Le.On(t).f == f; t = t.AddDays(1), n++)
                    {
                        Treo.Tinh(w, f, t, da, nho); int k = Le.On(t).k, can = w.map.town || f == Season.TET && k >= 2 ? 0 : Treo.CHO; if (nho.Count != can) s += o + n + ": " + nho.Count + " nha nho "; cuoi = da.Count / (float)w.lots.Count; if (n == 0) dau = cuoi;
                        foreach (var l in truoc) if (!da.Contains(l)) { s += o + n + ": go bot "; break; } if (new HashSet<Lot>(da).Count != da.Count) s += o + n + ": trung nha "; truoc = new HashSet<Lot>(da);
                        for (int i = 0; i < nho.Count; i++)
                        {
                            var l = nho[i]; truoc.Add(l); if (da.Contains(l) || l.w < 70 || l.shop != null || l.place != null || l == w.home || l == w.rent || quen.Contains(l)) s += o + n + ": nha " + i + " khong hop ";
                            for (int j = 0; j < i; j++) gan = Mathf.Min(gan, (int)Vector2.Distance(Treo.ChoThung(l), Treo.ChoThung(nho[j])));
                            var th = Treo.ChoThung(l); var ch = Treo.ChoChu(l); foreach (var b in Food.stops) if (Vector2.Distance(th, b.pos) < 30) vuong += o + n + " gan " + b.kind + ":" + b.id + b.name + " " + (int)Vector2.Distance(th, b.pos) + " ";
                            foreach (var r in w.solids) foreach (var q in new[] { th, ch }) if (new Rect(r.x - 6, r.y - 3, r.width + 12, r.height + 6).Contains(q)) vuong += o + n + " " + (q == th ? "thung" : "chu") + " de " + r + " nha " + (int)l.door.x + "," + (int)l.bottom + " ";
                            var mon = Season.Items(l, f); it = Mathf.Min(it, mon.Count); nhieu = Mathf.Max(nhieu, mon.Count); foreach (var x in mon) if (!Art.Has("fest/" + x.id)) s += o + " thieu hinh " + x.id + " ";
                        }
                    }
                    if (dau < .3f || dau > .42f || cuoi < .72f) s += o + " ti le " + dau.ToString("0.00") + ">" + cuoi.ToString("0.00") + " "; tiLe += o + " " + dau.ToString("0.00") + ">" + cuoi.ToString("0.00") + " ";
                }
            }
            Ok("cho thung do khong nam truoc cua quan, khong de len vat khac", vuong == "", vuong.Length > 600 ? vuong.Substring(0, 600) : vuong);
            Ok("mua nao, khu nao, bua nao cung ba nha nho, treo dan len", s == "", s.Length > 600 ? s.Substring(0, 600) : s); Ok("moi nha ba toi nam mon", it >= 3 && nhieu <= 5, it + ".." + nhieu); Ok("ba nha cach xa nhau", gan >= 100, gan.ToString()); Debug.Log("TEST treo " + it + ".." + nhieu + " mon, gan nhat " + gan + " | " + tiLe);

            // ngoài phố: map nào có, chỗ bấm không trùng chỗ khác
            s = ""; To(g, 2027, 2, 1); Pho(g, 10); g.weather.rain = 0; g.weather.planned = false;
            for (int m = 0; m < Maps.All.Length; m++)
            {
                g.SwitchMap(m, 1); if (Nho() != (m > 0 && m < 5 ? 3 : 0)) s += m + ": " + Nho() + " cho "; foreach (var a in Treo.Cho) foreach (var b in Treo.Cho) if (a != b && a.ai == b.ai && a.ai > 0) s += m + ": hai nha cung mot nguoi "; foreach (var a in Food.stops) if (a.kind == "treo") { foreach (var b in Food.stops) if (a != b && Vector2.Distance(a.pos, b.pos) < 18) s += m + ": sat " + b.kind + " "; if (World.Solid(g.world.TileAt(a.pos.x, a.pos.y + 14))) s += m + ": khong dung duoc "; }
            }
            Ok("bon khu co nha nho, thi tran voi cho xa thi khong", s == "", s);

            // phụ bằng phím: treo hết, nhà sáng đèn, một tem
            var cu = Shot.Gia; Shot.Gia = new HashSet<K>(); Fresh(g); To(g, 2027, 2, 1); Pho(g, 10); g.weather.rain = 0; g.SwitchMap(1, 1); s = "";
            var n0 = Treo.Cho[0]; var nha = n0.l; int denCu = 0; foreach (var v in Season.Lights) if (v.z > 0) denCu++; var truocDen = new List<Vector3>(Season.Lights);
            Treo.Vao(g, n0.stop.id); var sc = (TreoScene)g.ui.minigame; int mm = sc.TestMon.Count, bam = 0; if (Pho(g)) s += "xe voi nguoi con chay "; sc.Key(-1); if (sc.Con != mm) s += "chua toi noi da treo "; Ve(g, .6f);
            while (sc.TestPhase == 0 && bam < 9) { sc.Key(-1); bam++; Ve(g, .6f); } if (bam != mm || sc.TestPhase != 1) s += "bam " + bam + "/" + mm + " "; if (Le.Tem != 0) s += "chua dong man da co tem "; Ve(g, 9);
            Ok("phu bang phim: moi lan bam mot mon", s == "" && g.ui.minigame == null && TreoScene.dang == null && Pho(g), s + g.ui.minigame);
            Ok("treo xong: mot tem, nha do len do, bot mot cho bam", Le.Tem == 1 && Le.Done(Le.TREO) == 1 && Treo.Da.Contains(nha) && Nho() == 2 && Treo.Cho.Count == 2, Le.Tem + " " + Nho() + " " + Treo.Cho.Count);
            s = ""; foreach (var v in truocDen) if (!Season.Lights.Contains(v)) s += v + " "; Ok("treo lai thi den khac con nguyen", s == "", s);

            // phụ bằng chuột: kéo tới chỗ thì hít vô, thả gần cũng vô, thả xa thì về khay; bỏ ngang quay lại treo tiếp
            void Chuot(Vector2? p, bool de) { Inp.fake = p == null ? (Vector2Int?)null : new Vector2Int(Mathf.RoundToInt(p.Value.x), Mathf.RoundToInt(p.Value.y)); Inp.fakeHeld = de; if (g.ui.minigame is TreoScene z) z.Draw(g.ui, .02f); Inp.fake = null; Inp.fakeHeld = false; }
            s = ""; var n1 = Treo.Cho[0]; Treo.Vao(g, n1.stop.id); sc = (TreoScene)g.ui.minigame; mm = sc.TestMon.Count; Ve(g, .6f); int Cho(int i) { for (int j = 0; j < mm; j++) if (sc.TestMon[j].id == sc.TestMon[i].id) return j; return -1; }
            Chuot(sc.TestO(0), true); Chuot(new Vector2(320, 60), true); Chuot(new Vector2(320, 20), false); if (sc.Con != mm) s += "tha xa ma van treo "; Chuot(sc.TestO(0), true); Chuot(sc.TestCho(Cho(0)) + new Vector2(3, -4), true); if (sc.Con != mm - 1) s += "keo toi noi khong hit vo ";
            Shot.Gia.Add(K.Esc); Ve(g, .05f); Shot.Gia.Clear(); Ve(g, 2); if (g.ui.minigame != null || !Pho(g)) s += "bo ngang khong tra pho lai "; if (Le.Tem != 1 || Nho() != 2) s += "bo ngang ma tinh xong ";
            Treo.Vao(g, n1.stop.id); sc = (TreoScene)g.ui.minigame; Ve(g, .6f); if (sc.Con != mm - 1) s += "quay lai mat do da treo ";
            for (int i = 1; i < mm; i++) { int j0 = -1; for (int j = 0; j < mm; j++) if (!n1.day[j] && sc.TestMon[j].id == sc.TestMon[i].id) { j0 = j; break; } int con = sc.Con; Chuot(sc.TestO(i), true); Chuot(sc.TestCho(j0) + new Vector2(20, 14), true); Chuot(sc.TestCho(j0) + new Vector2(20, 14), false); if (sc.Con != con - 1) s += "tha gan mon " + i + " khong vo "; Ve(g, .1f); }
            Ve(g, 9); Ok("phu bang chuot: hit vo, tha gan, tha xa, bo ngang roi treo tiep", s == "" && g.ui.minigame == null && Le.Tem == 2, s + " tem " + Le.Tem);

            // màn bị bảng khác chen ngang: phố hiện lại đủ
            var n2 = Treo.Cho[0]; Treo.Vao(g, n2.stop.id); Ve(g, 1); g.ui.minigame = null; Treo.Tick(g); Ok("bi chen ngang thi pho hien lai", TreoScene.dang == null && Pho(g) && Nho() == 1);
            Treo.Vao(g, n2.stop.id); sc = (TreoScene)g.ui.minigame; sc.TestTreo(9); Ve(g, 9); Ok("phu du ba nha: het cho bam", Nho() == 0 && Le.Tem == 3, Nho() + " " + Le.Tem);
            g.SwitchMap(2, 1); for (int i = 0; i < 2; i++) { Needs.Buff("vui"); Treo.Vao(g, Treo.Cho[0].stop.id); ((TreoScene)g.ui.minigame).TestTreo(9); Ve(g, 9); } Ok("bon tem mot ngay la het", Le.Tem == 4 && Le.Done(Le.TREO) == 4 && Nho() == 1, Le.Tem + " " + Nho());
            var luu = Life.Export(); Life.Import(null); Life.Import(luu); g.SwitchMap(1, 1); int a1 = Nho(); g.SwitchMap(2, 1); Ok("di qua lai, tat mo game: nha da phu van xong", a1 == 0 && Nho() == 1, a1 + " " + Nho());

            // khuya, mưa thì vô nhà; sang ngày thì đổi nhà khác, nhà hôm qua treo xong
            Pho(g, 23); Treo.Tick(g); a1 = Nho(); Pho(g, 10); Treo.Tick(g); int a2 = Nho(); g.weather.rain = 1; Treo.Tick(g); int a3 = Nho(); g.weather.rain = 0; Treo.Tick(g); Ok("khuya voi mua thi vo nha", a1 == 0 && a2 == 1 && a3 == 0 && Nho() == 1, a1 + " " + a2 + " " + a3 + " " + Nho());
            var qua = Treo.Cho[0].l; int ngay = g.day; To(g, 2027, 2, 2); g.weather.rain = 0; Treo.NewDay(g, ngay); Treo.Tick(g); Pho(g, 10); Treo.Tick(g); Ok("sang ngay: ba nha khac, nha hom qua da xong", Nho() == 3 && Treo.Da.Contains(qua) && !Treo.Cho.Exists(x => x.l == qua), Nho().ToString());
            To(g, 2027, 2, 6); g.SwitchMap(1, 1); Ok("mung Mot: nha nao cung xong", Nho() == 0 && !Treo.Con && Treo.Da.Count > 0); To(g, 2027, 2, 20); g.SwitchMap(1, 1); Ok("het mua thi thoi", Nho() == 0 && !Treo.Con && Treo.Da.Count == 0);
            Shot.Gia = cu; g.SwitchMap(back, 1);
        }
        static void Step(FairGame m, float dt) => m.GetType().GetMethod("Step", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m, new object[] { dt });

        // ---------- bàn làm đồ: cắm bình bông (LamDo.cs) ----------
        static void Vase(Game g)
        {
            int Ban() => Food.stops.FindAll(x => x.kind == "lam").Count;
            LamScene S() { Clear(g); Lam.Enter(g); return g.ui.minigame as LamScene; }
            void Cho(float giay) { for (float t = 0; t < giay && g.ui.minigame is LamScene z; t += .05f) z.Draw(g.ui, .05f); }
            void Chuot(Vector2 p, bool de) { Inp.fake = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)); Inp.fakeHeld = de; (g.ui.minigame as LamScene)?.Draw(g.ui, .02f); Inp.fake = null; Inp.fakeHeld = false; }
            void Keo(Vector2 a, Vector2 b) { Chuot(a, true); for (int i = 1; i <= 16; i++) Chuot(Vector2.Lerp(a, b, i / 4f), true); Chuot(b, false); }
            void Phim(K k) { Shot.Gia.Add(k); (g.ui.minigame as LamScene)?.Draw(g.ui, .02f); Shot.Gia.Clear(); }
            Vector2 Goc(LamScene z, int x, int y) => z.TestMieng + new Vector2(x * 3, -y * 3 - 5); // tay ở đây thì gốc cuống nằm cách giữa miệng bình (x, y) điểm
            Vector2 Giua(RectInt r) => r.center;

            // chỗ kê bàn, giờ mở
            string s = ""; int back = Array.IndexOf(Maps.All, g.world.map); To(g, 2027, 2, 1); Pho(g, 10);
            for (int m = 0; m < Maps.All.Length; m++)
            {
                g.SwitchMap(m, 1); if (Ban() != (m > 0 && m < 5 ? 1 : 0)) s += m + ": " + Ban() + " ban ";
                foreach (var a in Food.stops) if (a.kind == "lam") foreach (var b in Food.stops) if (a != b && Vector2.Distance(a.pos, b.pos) < 30) s += m + ": sat " + b.kind + " " + b.id + " " + (int)Vector2.Distance(a.pos, b.pos) + " ";
            }
            Ok("bon khu moi khu mot cai ban, khong sat cho khac", s == "", s);
            s = ""; g.SwitchMap(1, 1); foreach (var (h, mo) in new[] { (8.8f, false), (9.2f, true), (21.8f, true), (22.2f, false) }) { Pho(g, h); if (S() != null != mo) s += h + " "; } Ok("ban mo tu 9h toi 22h", s == "", s);
            To(g, 2027, 2, 20); g.SwitchMap(1, 1); Ok("het Tet thi don ban", Ban() == 0 && Lam.Nay == null && S() == null);

            // cắm bằng chuột: kéo vô, dời, thả ra ngoài, chạm cho tự bay, đổi bình
            var cu = Shot.Gia; Shot.Gia = new HashSet<K>(); Fresh(g); To(g, 2027, 2, 1); Pho(g, 10); g.SwitchMap(1, 1); g.weather.rain = 0; s = "";
            var z = S(); Keo(z.TestO(2), Goc(z, -6, 9)); var l = z.TestL; if (l.Count != 1 || l[0].m != 2 || Mathf.Abs(l[0].x + 6) > 1 || Mathf.Abs(l[0].y - 9) > 1) s += "keo vo: " + l.Count + (l.Count > 0 ? " " + l[0].m + "," + l[0].x + "," + l[0].y : "") + " ";
            Chuot(z.TestO(4), true); Chuot(z.TestO(4), false); if (z.TestL.Count != 1) s += "cham thi phai bay da "; Cho(.5f); if (z.TestL.Count != 2 || z.TestL[1].m != 4) s += "cham khong cam " + z.TestL.Count + " ";
            Keo(z.TestO(0), new Vector2(560, 60)); if (z.TestL.Count != 2) s += "tha xa ma van cam "; Keo(z.TestBong(0), z.TestBong(0) + new Vector2(24, 0)); if (z.TestL.Count != 2) s += "doi cho bi mat canh " + z.TestL.Count + " ";
            Keo(z.TestBong(1), new Vector2(40, 60)); if (z.TestL.Count != 1) s += "keo ra ngoai khong go " + z.TestL.Count + " "; Chuot(z.TestTam, false); Chuot(z.TestTam, false); if (z.TestDe != 2) s += "doi binh " + z.TestDe + " ";
            Chuot(Giua(z.TestXong), false); if (z.TestPhase != 0) s += "mot canh ma cho xong "; Ok("cam bang chuot: keo, doi, go, cham, doi binh, it qua thi chua xong", s == "", s);
            s = ""; Chuot(Giua(z.TestGo), false); if (z.TestL.Count != 0) s += "go het con " + z.TestL.Count + " "; for (int i = 0; i < 12; i++) { z.Key(i % 8); Cho(.4f); } if (z.TestL.Count != Lam.MAX) s += "bam 12 cai duoc " + z.TestL.Count + " ";
            var o = new HashSet<(int, int)>(); foreach (var c in z.TestL) { o.Add((c.x, c.y)); if (Mathf.Abs(c.x) > Lam.R || c.y < 0 || c.y > Lam.CAO) s += "ngoai binh " + c.x + "," + c.y + " "; } if (o.Count != Lam.MAX) s += "chong len nhau " + o.Count + " ";
            Phim(K.Down); if (z.TestL.Count != 8) s += "phim go " + z.TestL.Count + " "; Phim(K.Up); if (z.TestDe != 0) s += "phim doi binh " + z.TestDe + " "; Phim(K.Right); z.Key(-2); Cho(.4f); if (z.TestL.Count != 9) s += "phim cam " + z.TestL.Count + " "; Ok("cam bang phim: day chin canh la het cho, khong canh nao trung cho", s == "", s);

            // bỏ ngang thì lần sau làm tiếp
            Phim(K.Down); Phim(K.Up); Phim(K.Esc); s = g.ui.minigame != null ? "chua dong " : ""; if (Le.Tem != 0) s += "bo ngang ma co tem "; z = S(); if (z.TestL.Count != 8 || z.TestDe != 1) s += "quay lai con " + z.TestL.Count + " binh " + z.TestDe + " "; Ok("bo ngang roi lam tiep", s == "", s);

            // đem về phòng: hai tem một ngày thật, món mới thay món cũ
            string id = Lam.Id("tet"); int hinh = 0; Img Im() => Lam.Phong("tet")?.Im; void Xong(int nut) { var q = g.ui.minigame as LamScene; q.Key(-1); Cho(.4f); q.Key(nut); Cho(1.2f); q.Key(-1); } void Nhanh(int so, int nut) { z = S(); for (int i = 0; i < so; i++) z.TestDat(i % 8, i * 5 - 10, i * 3 % 14); Xong(nut); }
            Xong(0); s = g.ui.minigame != null ? "chua dong man " : ""; if (!Town.Has(id) || Lam.Phong("tet")?.l.Count != 8 || Gallery.Live(id) == null || Lam.nhap != null) s += "khong ve phong "; if (Le.Tem != 2 || Le.Done(Le.LAM) != 2) s += "tem " + Le.Tem + " "; if (Im() == null || Im().w > 2 * Lam.R + 2 || Im().w < 20) s += "hinh " + Im()?.w + " "; hinh = Im()?.w * 100 + Im()?.h ?? 0;
            Nhanh(3, 0); if (Le.Tem != 2) s += "lam nua ma con tem "; if (Lam.Phong("tet").l.Count != 3 || Im().w * 100 + Im().h == hinh || Lam.Export1().Count != 1) s += "khong thay binh cu "; Ok("dem ve phong: hai tem, lam nua thi thay binh cu", s == "", s);
            To(g, 2027, 2, 2); Pho(g, 10); g.SwitchMap(1, 1); Nhanh(4, 0); Ok("bua sau lai duoc hai tem", Le.Tem == 4, Le.Tem.ToString());
            Town.furn.Add("giuong"); g.EnterHome(); var it = Room.Items().Find(x => x.key == id); Ok("trong phong hien dung binh minh cam", it != null && it.im.w == Im().w && it.im.h == Im().h && Toys.Of(id) != null, it == null ? "khong co" : it.im.w + "x" + it.im.h); if (it != null) for (int i = 0; i < 2; i++) Toys.Use(g, id); for (int i = 0; i < 5; i++) g.home.Draw(g.ui); g.LeaveHome();

            // gói tặng: giữ nhiều nhất ba bình, tặng ai thì nhà người đó bày ra
            for (int i = 0; i < 4; i++) { if (i < 3) Nhanh(3 + i, 1); else { z = S(); for (int j = 0; j < 3; j++) z.TestDat(j, j * 6, j * 4); z.Key(-1); Cho(.4f); z.Key(1); } } Ok("giu nhieu nhat ba binh chua tang", Lam.Goi.Count == 3 && z.TestPhase == 1, Lam.Goi.Count + " " + z.TestPhase); z.Key(2); Ok("bam cam tiep thi quay lai cam", z.TestPhase == 0 && z.TestL.Count == 3);
            s = ""; foreach (var f in Friends.All)
            {
                if (!NhaScene.Has(f.key)) continue; Lam.Import(null); Life.Del("d:gift:" + f.key); Nhanh(5, 1); Clear(g); g.story.done.Add(f.intro); int t0 = g.story.rel.TryGetValue(f.key, out var r0) ? r0 : 0; Friends.TestGifts(g, f); var gs = g.ui.minigame as GridShop; if (gs == null) { s += f.key + " khong mo man tang "; continue; } gs.Draw(g.ui, .02f); gs.Key(0); gs.Key(-1); int t1 = g.story.rel.TryGetValue(f.key, out var r1) ? r1 : 0;
                string noi = g.ui.modal == null ? null : g.ui.modal.lines[0].Item2; Clear(g); if (Lam.Goi.Count != 0 || Lam.O(f.key) == null || t1 - t0 != 6 || noi != Lam.Nhan(f.key)) s += f.key + " " + Lam.Goi.Count + " than " + (t1 - t0) + " noi " + noi + " ";
                NhaScene.Open(g, f.key); if (!(g.ui.minigame is NhaScene nha)) { s += f.key + " khong vo nha duoc "; continue; } for (int i = 0; i < 4; i++) nha.Draw(g.ui, .05f); var ta = nha.TestLook("binh-bong"); if (ta == null || !ta.Contains(Le.Date(RealTime.DateOf(g.day)))) s += f.key + " khong bay ra: " + ta + " "; Clear(g);
            }
            Ok("tang nam nguoi quen: them sau than, nha ho bay binh ra", s == "", s);

            // lưu rồi mở lại, bản lưu hỏng thì bỏ dòng hỏng
            Lam.Import(null); Nhanh(4, 0); Nhanh(6, 1); Nhanh(5, 1); Lam.Tang(Lam.Goi[1], "ba_tu"); var luu = string.Join("/", Lam.Export1()); var sd = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Save.Make(g))); Lam.Import(null); bool trong = Lam.Export1().Count == 0; Lam.Import(sd); Ok("luu roi mo lai y nguyen", trong && string.Join("/", Lam.Export1()) == luu && Lam.O("ba_tu")?.l.Count == 5 && Gallery.Live(id) != null, luu);
            Lam.Import(new SaveData { lam = new List<string> { null, "", "p|tet", "p|khongco|5|0|1.2.3", "p|tet|x|0|1.2.3", "q|tet|5|0|", "|tet|5|0|1.2.3", "p|tet|2600|99|1.999.-50;77.1.1;a.b.c;2.0.4" } }); var h1 = Lam.Phong("tet"); Ok("ban luu hong: bo dong hong, ep vo khuon", Lam.Export1().Count == 1 && h1 != null && h1.de == 2 && h1.l.Count == 2 && h1.l[0].x <= Lam.R && h1.l[0].y == 0, string.Join("/", Lam.Export1())); Lam.Import(new SaveData()); Ok("ban luu cu chua co binh bong", Lam.Export1().Count == 0 && Gallery.Live(id) == null);

            // điện thoại báo có bàn, đúng một lần sau lời Dì Nga
            Life.Import(null); PhoneUI.inbox.Clear(); To(g, 2027, 1, 30); Clear(g); Le.Morning(g); Click(g, 0); string ban = Lam.Cua("tet").ban.Substring(1); int Bao() => PhoneUI.inbox.FindAll(x => x.text.Contains(ban)).Count; int bao = Bao(); Clear(g); Le.Morning(g); Click(g, 0); Ok("mo le thi dien thoai bao mot lan", bao == 1 && Bao() == 1, bao + ": " + (PhoneUI.inbox.Count > 0 ? PhoneUI.inbox[0].text : "trong"));
            Shot.Gia = cu; g.SwitchMap(back, 1);
        }

        // ---------- bảy lễ một tuần (LeBo.cs) ----------
        static void Weeks(Game g)
        {
            int back = Array.IndexOf(Maps.All, g.world.map); var cu = Shot.Gia; Shot.Gia = new HashSet<K>(); var choi = Le.Choi(); g.weather.rain = 0;
            foreach (var (thang, ngay) in new[] { (3, 4), (4, 12), (5, 17), (6, 3), (7, 12), (8, 17), (11, 16), (9, 8), (10, 25), (12, 20) })
            {
                bool lon = thang == 9 || thang == 10 || thang == 12; Fresh(g); To(g, 2027, thang, ngay); Pho(g, 10); g.SwitchMap(1, 1); var f = Season.Cur; string k = f.key, s = ""; var set = Le.Set(f); int sum = 0;
                foreach (var x in set) { sum += x.tem; if (string.IsNullOrEmpty(x.name) || string.IsNullOrEmpty(x.desc) || !Art.Has("props/room2-" + x.id)) s += x.id + " thieu "; }
                if (set.Length != (lon ? 10 : 8) || sum != (lon ? 120 : 60)) s += "bo " + set.Length + " mon " + sum + " tem "; foreach (var h in new[] { "stall-" + k, "ban-" + k, k + "-string", "treo-thung-" + k }) if (!Art.Has("fest/" + h)) s += "thieu " + h + " ";
                if (!lon) foreach (var (id, _, _) in Le.CanhSap(Season.Now)) if (!Art.Has("fest/" + id)) s += "thieu " + id + " "; if (f.hello == null || !Le.Live || !Treo.Con) s += "chua mo mua ";
                Life.Set("tem:" + k, sum); foreach (var x in set) if (Le.Trade(g, f, x) != null) s += "khong doi duoc " + x.id + " "; if (Le.Tem != 0 || !Le.Full(f) || Life.N("case:" + Le.CaseOf(f)) != 1 || PhoneUI.CaseName(Le.CaseOf(f)) == PhoneUI.CaseName("den")) s += "du bo ma khong co op ";
                Ok(k + ": du mon, du tem, du hinh, du bo co op", s == "", s);

                // món tự làm: bấm chín món, món nào cũng nằm trong vùng đặt, đổi màu, đem về, gói tặng
                s = ""; Clear(g); var d = Lam.Nay; Lam.Enter(g); var z = g.ui.minigame as LamScene; if (d == null || z == null) { Ok(k + ": ban lam do", false, "khong mo"); continue; }
                void Cho(float giay) { for (float t = 0; t < giay && g.ui.minigame is LamScene q; t += .05f) q.Draw(g.ui, .05f); }
                for (int i = 0; i < 12; i++) { z.Key(i % 8); Cho(.4f); } if (z.TestL.Count != Lam.MAX) s += "dat duoc " + z.TestL.Count + " "; var im0 = Art.Img(d.De(0));
                foreach (var c in z.TestL) { int cao = d.mieng + c.y + Art.Img(d.Hinh(c.m)).h; if (Mathf.Abs(c.x) > d.r || c.y < 0 || c.y > d.cao || cao > d.tran && c.y > 0) s += "ngoai vung " + c.m + ":" + c.x + "," + c.y + " "; }
                for (int m = 0; m < 8; m++) for (int x = -60; x <= 60; x += 30) for (int y = -9; y <= 60; y += 23) { var c = Lam.Ep(d, m, x, y); if (Mathf.Abs(c.x) > d.r || d.rt >= 0 && c.y == d.cao && Mathf.Abs(c.x) > d.rt || c.y < 0 || c.y > d.cao) s += "ep hong " + m + " "; }
                for (int i = 0; i < d.de; i++) { if (!Art.Has(d.De(i))) s += "thieu de " + i + " "; Shot.Gia.Add(K.Up); z.Draw(g.ui, .02f); Shot.Gia.Clear(); } if (z.TestDe != 0) s += "doi mau " + z.TestDe + " ";
                z.Key(-1); Cho(.4f); z.Key(0); Cho(1.2f); z.Key(-1); string mon = Lam.Id(k); var p = Lam.Phong(k); if (!Town.Has(mon) || p == null || Gallery.Live(mon) == null || Le.Done(Le.LAM) != 2) s += "khong dem ve "; else if (p.Im.w > 56 || p.Im.h > 66 || p.Im.w < im0.w) s += "hinh " + p.Im.w + "x" + p.Im.h + " ";
                Lam.Enter(g); z = (LamScene)g.ui.minigame; for (int i = 0; i < 4; i++) z.TestDat(i, i * 6 - 9, i * 3); z.Key(-1); Cho(.4f); z.Key(1); Cho(1.2f); z.Key(-1); if (Lam.Goi.Count != 1) s += "khong goi "; else foreach (var ai in new[] { "ba_tu", "be_na", "lan_nguoi_yeu", "chu_nam_ga", "chi_khac" }) if (string.IsNullOrEmpty(Lam.Nhan(ai, k))) s += ai + " khong noi ";
                var luu = string.Join("/", Lam.Export1()); var sd = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Save.Make(g))); Lam.Import(null); Lam.Import(sd); if (string.Join("/", Lam.Export1()) != luu) s += "luu khong y nguyen "; Ok(k + ": mon tu lam", s == "", s);

                // bấm vô từng món trong phòng
                s = ""; Clear(g); foreach (var x in set) { Town.furn.Clear(); Town.furn.Add("giuong"); Town.furn.Add(x.id); foreach (var q in new[] { "fx:", "fy:", "fz:" }) Life.Del(q + x.id); Room.AutoPlace(x.id); g.EnterHome(); Clear(g); if (!Room.Items().Exists(i => i.key == x.id)) s += x.id + " khong bay ra "; else if (Toys.Of(x.id) == null) s += x.id + " khong co nut "; else { Toys.Use(g, x.id); for (int i = 0; i < 4; i++) g.home.Draw(g.ui); } Toys.Leave(); g.LeaveHome(); Clear(g); }
                Ok(k + ": mon nao trong phong cung bam duoc", s == "", s);
            }
            Shot.Gia = cu; g.SwitchMap(back, 1);
        }

        // ---------- tên đơn trên thẻ (TenGon trong Orders.cs) ----------
        // ---------- sổ chơi lễ (LeKhu.cs) ----------
        static readonly Dictionary<string, (int m, int d)> Hen = new Dictionary<string, (int, int)> { ["p8"] = (3, 4), ["hoa"] = (4, 12), ["sn"] = (5, 17), ["he"] = (6, 3), ["nhac"] = (7, 12), ["trai"] = (8, 20), ["an"] = (11, 16) };
        static void Books(Game g)
        {
            string s = ""; To(g, 2027, 1, 18); LeKhu.Xong(g, "keo"); Ok("ngoai mua khong co so", LeKhu.Nay == null && Life.N("so:trai") == 0);
            foreach (var b in LeKhu.Tat)
            {
                Fresh(g); var (m, d) = Hen[b.le]; To(g, 2027, m, d); if (LeKhu.Nay != b) { s += b.le + " khong thay so "; continue; }
                var ma = new HashSet<string>(); for (int i = 0; i < b.v.Length; i++) { var v = b.v[i]; if (!ma.Add(v.id) || string.IsNullOrEmpty(v.ten) || string.IsNullOrEmpty(v.ta) || !Art.Has("props/so/" + b.le + "-" + i)) s += b.le + "-" + i + " "; }
                if (b.v.Length != LeKhu.TAM || !Art.Has("props/room2-" + LeKhu.Hinh(b.le)) || Town.Def(LeKhu.Hinh(b.le)) == null || Toys.Of(LeKhu.Hinh(b.le)) == null || Town.Def(LeKhu.Hinh(b.le)).set != "le-so") s += b.le + " thieu mon ";
                var im = Art.Img("props/room2-" + LeKhu.Hinh(b.le)); if (im.w > 46 || im.h > 34) s += b.le + " hinh " + im.w + "x" + im.h + " ";
                for (int i = 0; i < 7; i++) { LeKhu.Xong(g, b.v[i].id); LeKhu.Xong(g, b.v[i].id); } int t7 = Le.Tem; if (LeKhu.Dem(b) != 7 || Town.Has(LeKhu.Hinh(b.le)) || t7 != Le.Cap[Le.TRO]) s += b.le + " bay viec: " + LeKhu.Dem(b) + "," + t7 + " ";
                LeKhu.Xong(g, b.v[7].id, false); int t8 = Le.Tem; LeKhu.Xong(g, b.v[7].id, false); if (LeKhu.Dem(b) != 8 || !Town.Has(LeKhu.Hinh(b.le)) || t8 != t7 + Le.STORY || Le.Tem != t8) s += b.le + " du so: " + LeKhu.Dem(b) + "," + t8 + " ";
                var ex = Life.Export(); Life.Import(null); if (LeKhu.Dem(b) != 0) s += b.le + " xoa "; Life.Import(ex); To(g, 2028, m, d); if (LeKhu.Dem(b) != 8) s += b.le + " nam sau mat dau ";
                To(g, 2027, m, d); int lv = Level.lv; Level.lv = 1; bool mo = b.map == 0 || Maps.Open(b.map); To(g, 2027, 1, 18); bool dong = b.map < 2 || !Maps.Open(b.map); Level.lv = lv; if (!mo || !dong) s += b.le + " mo map " + mo + dong + " "; To(g, 2027, m, d);
                foreach (bool dt in new[] { false, true }) { Clear(g); Le.Stall(g, dt); var gs = (GridShop)g.ui.minigame; gs.ShotTab(gs.tabs.Length - 1); for (int i = 0; i < 3; i++) gs.Draw(g.ui, .02f); if (LeKhu.Trang().Count != 8) s += b.le + " trang so "; gs.ShotTab(0); } Clear(g);
            }
            Ok("so choi: tam viec, du hinh, danh dau mot lan, du so co tam hinh", s == "", s);
        }
        static void Camp(Game g)
        {
            int back = Array.IndexOf(Maps.All, g.world.map), lv = Level.lv; Level.lv = 1; To(g, 2027, 8, 20); Pho(g, 10);
            Ok("dot cam trai: ho mo ban ngay, cap mot cung len duoc", HoTrang.Trai && HoTrang.Open(g) && HoTrang.Train(g) && Maps.Open(6) && !DoiMa.FullMoon(g));
            g.SwitchMap(6, 1); string s = ""; foreach (var k in new[] { "fest", "lam", "fish", "metro" }) if (!Food.stops.Exists(x => x.kind == k)) s += k + " "; if (!Food.stops.Exists(x => x.kind == "m7" && x.id == "boat") || Food.stops.Exists(x => x.kind == "fair" || x.kind == "treo")) s += "stop "; Ok("ben ho co sap, ban lam bang, xuong, cho cau", s == "", s);
            int ngay = LeKhu.TestNguoi; Pho(g, 19.5f); LeKhu.Tick(g); int toi = LeKhu.TestNguoi; Ok("co nguoi cam trai, toi thi ngoi quanh lua", ngay >= 4 && toi >= 3, ngay + " " + toi);
            // làm thật từng việc, sổ đánh dấu
            var so = LeKhu.Cua("trai"); int Co(string id) => LeKhu.Co(so, Array.FindIndex(so.v, v => v.id == id)) ? 1 : 0; s = ""; void Can(string id) { if (Co(id) == 0) s += id + " "; Clear(g); }
            HoTrang.Poke(g, "fire"); Click(g, 1); s += Keo(g, 1.02f, 5) ? "" : "keo vang "; Can("keo"); foreach (var (den, muc) in new[] { (.2f, 1), (.6f, 2), (1.5f, 3), (2.1f, 4) }) { HoTrang.Poke(g, "fire"); Click(g, 1); s += Keo(g, den, muc) ? "" : "keo muc " + muc + " "; Clear(g); } HoTrang.Poke(g, "fire"); Click(g, 2); Can("ke"); HoTrang.Poke(g, "fire"); Click(g, 3); Can("hat"); HoTrang.Poke(g, "chief"); Click(g, 1); Can("cui");
            HoTrang.Poke(g, "boat"); if (!HoTrang.boating) s += "len xuong "; HoTrang.Poke(g, "dock"); Can("xuong"); Ok("choi o ho thi so danh dau", s == "", s);
            // tháng 8 chưa tới Trung Thu: hỏi chú Năm, ghé sạp đèn thì không ai nói chuyện rằm sau, bánh trung thu
            s = ""; string Loi() { var m = g.ui.modal; if (m == null) return ""; string t = ""; foreach (var l in m.lines) t += l.Item2 + " "; return t + string.Join(" ", m.buttons); } void Soi(string o) { string t = Loi(); if (t == "" || t.Contains("Rằm sau") || t.Contains("ánh trung thu")) s += o + " "; Clear(g); }
            HoTrang.Poke(g, "chief"); Soi("chu Nam"); HoTrang.Poke(g, "chief"); Click(g, 0); Soi("hoi ho"); HoTrang.Poke(g, "fire"); Soi("lua trai"); HoTrang.Enter(g, "sap_den_troi"); Soi("sap den"); Life.Set("lantern_n", 4); HoTrang.Enter(g, "sap_den_troi"); Click(g, 0); Click(g, 0); Soi("du nam den"); Ok("dot cam trai khong nhac toi ram sau, banh trung thu", s == "", s);
            To(g, 2027, 8, 25); Pho(g, 10); Ok("het dot thi ho dong lai", !HoTrang.Trai && !HoTrang.Open(g) && !Maps.Open(6)); Level.lv = lv; g.SwitchMap(back, 1);
        }

        // hơ kẹo tới mức chín "toi" rồi lấy ra, coi có đúng kết quả không
        static bool Keo(Game g, float toi, int muc)
        {
            if (!(g.ui.minigame is MarshRoast m)) return false; var cu = Shot.Gia; Shot.Gia = new HashSet<K>();
            for (int i = 0; i < 9000 && !m.PadDone; i++) { Shot.Gia.Clear(); if (toi > 1.9f || m.Cao > m.Lua + .1f && m.Bung > .4f && !m.Chay) Shot.Gia.Add(K.Brake); if (m.Do >= toi) m.LayRa(); Step2(m, 1 / 60f); } Shot.Gia = cu;
            bool dung = m.PadDone && MarshRoast.Muc(m.Do) == muc; m.Draw(g.ui, .5f); m.Key(-1); return dung && g.ui.minigame == null && g.ui.modal != null;
        }
        static readonly System.Reflection.FieldInfo gioF = typeof(FairGame).GetField("t", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static void Step2(FairGame m, float dt) { gioF.SetValue(m, (float)gioF.GetValue(m) + dt); Step(m, dt); } // có tính giờ, như Draw mà khỏi vẽ
        static void Het(Game g) { var m = (FairGame)g.ui.minigame; m.Draw(g.ui, .5f); m.Key(-1); }

        // ---------- khu chơi của mỗi lễ (LeKhu.cs) ----------
        static void Areas(Game g)
        {
            int back = Array.IndexOf(Maps.All, g.world.map); string s = "";
            foreach (var b in LeKhu.Tat)
            {
                if (b.le == "trai") continue; Fresh(g); var (m, d) = Hen[b.le]; To(g, 2027, m, d); g.SwitchMap(b.map, 1); Pho(g, 12); LeKhu.Tick(g); var ds = LeKhu.TestDiem;
                if (ds.Count == 0 || LeKhu.TestNguoi < 5) s += b.le + " vang " + ds.Count + "/" + LeKhu.TestNguoi + " ";
                foreach (var id in ds)
                {
                    if (id == "chuyen") continue; // có bài riêng: Chuyen
                    var st = Food.stops.Find(x => x.kind == "khu" && x.id == id); if (st == null || string.IsNullOrEmpty(st.name) || string.IsNullOrEmpty(st.Verb)) { s += id + " khong co cho ghe "; continue; }
                    g.P.x = st.pos.x; g.P.y = st.pos.y; g.P.sp = 0; if (Food.Near(g) != st) s += id + " bi cho khac de len ";
                    Pho(g, 23.4f); LeKhu.Vao(g, id); if (g.ui.modal != null || g.ui.minigame != null) s += id + " khuya van mo "; Clear(g); Pho(g, 12); Food.Enter(g, st); if (g.ui.modal == null && g.ui.minigame == null && !LeKhu.TestTuoi && LeKhu.TestBeNoi < 0) s += id + " bam khong ra gi "; for (int i = 0; i < 4000 && LeKhu.TestTuoi; i++) LeKhu.Tick(g); Clear(g);
                }
            }
            Ok("khu le nao cung co nguoi, co cho choi, khuya thi nghi", s == "", s);
            To(g, 2027, 11, 16); g.SwitchMap(0, 1); Pho(g, 12); LeKhu.Tick(g); int nang = LeKhu.TestNguoi; Test24.Wet(g, true); LeKhu.Tick(g); int mua = LeKhu.TestNguoi; Test24.Wet(g, false); LeKhu.Tick(g); Ok("mua thi khach ve, nguoi giu cho van dung do", mua >= 4 && mua < nang && LeKhu.TestNguoi == nang, nang + " " + mua);
            // hết lễ thì cây cối trở lại
            To(g, 2027, 11, 16); g.SwitchMap(0, 1); var cay = LeKhu.TestCat; bool an = cay.Count > 4 && cay.TrueForAll(r => !r.enabled);
            RealTime.offsetH += 24 * 10; g.day = RealTime.Day; Season.Decorate(g.world); Ok("het le thi don sach, cay moc lai", an && LeKhu.TestDiem.Count == 0 && LeKhu.TestCat.Count == 0 && cay.TrueForAll(r => r.enabled), cay.Count + " " + an); g.SwitchMap(back, 1);
        }
        static bool CoSo(string le, string id) { var so = LeKhu.Cua(le); return LeKhu.Co(so, Array.FindIndex(so.v, v => v.id == id)); }
        /// <summary>ba việc chung ở mọi lễ: giao đơn lễ, phụ treo, tặng quà; rồi một quầy trò chơi</summary>
        static string Chung(Game g, string le)
        {
            string s = ""; foreach (var (k, id) in new[] { (Le.DON, "don"), (Le.TREO, "treo"), (Le.TANG, "tang") }) { if (Array.FindIndex(LeKhu.Cua(le).v, v => v.id == id) < 0) continue; Le.Earn(g, k); if (!CoSo(le, id)) s += id + " "; }
            Clear(g); Fair.Enter(g, "can"); Pho(g, 18); Clear(g); Fair.Enter(g, "can"); Click(g, 0); if (g.ui.minigame is FairGame m) { typeof(FairGame).GetMethod("End", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m, new object[] { 2 }); Het(g); } if (!CoSo(le, "tro")) s += "tro "; Clear(g); Pho(g, 12); return s;
        }

        // ---------- lễ ẩm thực: nướng xiên, ăn thử ----------
        static void Eats(Game g)
        {
            To(g, 2027, 11, 16); g.SwitchMap(0, 1); Pho(g, 10); string s = "";
            int Nuong(Func<SkewerGrill, int, bool> khi) { var sg = (SkewerGrill)g.ui.minigame; for (int i = 0; i < 20000 && !sg.PadDone; i++) { for (int j = 0; j < 4; j++) if (sg.TestCo(j) && khi(sg, j)) sg.Bam(j); Step2(sg, 1 / 30f); } int v = sg.PadDone ? SkewerGrill.Ve(sg.TestTong) : -1; Het(g); return v; }
            int ve = Season.Tickets; LeKhu.Vao(g, "nuong"); Click(g, 0); int a = Nuong((x, j) => x.TestDuoi(j) >= .72f && x.TestDuoi(j) < .8f || x.TestDuoi(j) > 2); bool gioi0 = CoSo("an", "gioi"), nuong = CoSo("an", "nuong");
            LeKhu.Vao(g, "nuong"); Click(g, 0); int b = Nuong((x, j) => x.TestDuoi(j) >= (x.TestSem(j) ? 1.45f : 1)); LeKhu.Vao(g, "nuong"); Click(g, 0); int c = Nuong((x, j) => x.TestDuoi(j) > 2.1f);
            if (a != 1 || b != 3 || c != 1 || gioi0 || !nuong || !CoSo("an", "gioi") || Season.Tickets != ve + a + b + c) s += "nuong " + a + b + c + " " + gioi0 + nuong + " "; LeKhu.Vao(g, "nuong"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 1) s += "van con luot "; Clear(g);
            RealTime.offsetH += 6; g.day = RealTime.Day; Pho(g, 10); LeKhu.Vao(g, "nuong"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 2) s += "qua ngay chua co luot "; Clear(g); Ok("nuong xien: kheo thi ba ve, moi ngay pho ba luot", s == "", s);
            s = ""; Needs.full = 40; int tien = g.money; foreach (var (id, i) in new[] { ("xeo", 1), ("tieu", 0), ("hu", 1) }) { LeKhu.Vao(g, id); Click(g, i); Click(g, 0); if (id == "tieu" && CoSo("an", "nem")) s += "moi hai mon "; }
            if (!CoSo("an", "nem") || tien - g.money != 5000 + 40000 + 5000 || Needs.full < 80) s += "nem " + (tien - g.money) + " " + Needs.full; g.money = 1000; LeKhu.Vao(g, "xeo"); Click(g, 1); if (g.money != 1000 || g.ui.modal != null) s += "het tien van an "; g.money = 1000000; Needs.full = 95; LeKhu.Vao(g, "hu"); Click(g, 0); if (g.money != 1000000) s += "no roi van an "; Clear(g); Ok("an thu ba mon", s == "", s);
            s = Chung(g, "an"); Ok("am thuc: giao don, phu treo, tang qua, choi quay deu vo so", s == "", s); g.SwitchMap(1, 1);
        }

        // ---------- lễ 8/3: gói bông, lựa quà giùm Tít ----------
        static void Flowers(Game g)
        {
            To(g, 2027, 3, 4); g.SwitchMap(0, 1); Pho(g, 10); string s = "";
            BouquetWrap.Bo Tim(BouquetWrap.Ai a, int diem) // dò một bó được đúng ngần đó điểm
            {
                if (diem == 2) return a.mau;
                for (int k = 0; k < 4; k++) for (int x = 0; x < 6; x++) for (int n = 1; n <= 4; n++) for (int y = 0; y < 6; y++) for (int m = 0; m <= 3; m++)
                { var b = new BouquetWrap.Bo { giay = k }; for (int i = 0; i < n; i++) b.h.Add(x); for (int i = 0; i < m; i++) b.h.Add(y); if (BouquetWrap.Cham(a, b, out _) == diem) return b; }
                return null;
            }
            foreach (var a in BouquetWrap.TestDs) { int d = BouquetWrap.Cham(a, a.mau, out var n); if (d != 2 || n != a.ung || a.mau.N > BouquetWrap.NHIEU || a.mau.N == 0) s += a.hinh + " bo mau " + d + " "; foreach (int q in new[] { 0, 1 }) { var b = Tim(a, q); if (b == null) { s += a.hinh + " khong co muc " + q + " "; continue; } BouquetWrap.Cham(a, b, out n); if (n == a.ung) s += a.hinh + " trat van khen "; } }
            Ok("goi bong: khach nao cung lam vua y duoc, trat thi noi trat cho nao", s == "" && BouquetWrap.TestDs.Length >= 8, s);
            int Goi(params int[] diem) { var m = (BouquetWrap)g.ui.minigame; int lan = 0; for (int i = 0; i < 9000 && !m.PadDone; i++) { if (m.TestCho) { if (m.TestBo.N == 0) { var b = Tim(m.TestAi, diem[Mathf.Min(lan++, diem.Length - 1)]); m.Giay(b.giay); foreach (int x in b.h) m.Them(x); } m.Giao(); } Step2(m, 1 / 30f); } int v = m.PadDone ? BouquetWrap.Ve(m.TestTong) : -1; Het(g); return v; }
            s = ""; int ve = Season.Tickets; LeKhu.Vao(g, "goi"); Click(g, 0); { var m = (BouquetWrap)g.ui.minigame; for (int i = 0; i < 200 && !m.TestCho; i++) Step2(m, 1 / 30f); for (int i = 0; i < 20; i++) Step2(m, 1 / 30f); m.Giao(); if (!m.TestCho) s += "bo trong van giao "; for (int i = 0; i < 9; i++) m.Them(i % 6); if (m.TestBo.N != BouquetWrap.NHIEU) s += "bo " + m.TestBo.N + " bong "; m.Rut(); if (m.TestBo.N != 6) s += "rut "; while (m.TestBo.N > 0) m.Rut(); m.Rut(); }
            int a1 = Goi(1, 2, 0); bool goi = CoSo("p8", "goi"), y0 = CoSo("p8", "y"); LeKhu.Vao(g, "goi"); Click(g, 0); int a2 = Goi(2); LeKhu.Vao(g, "goi"); Click(g, 0); int a3 = Goi(0);
            if (a1 != 2 || a2 != 3 || a3 != 1 || !goi || y0 || !CoSo("p8", "y") || Season.Tickets != ve + 6) s += "ve " + a1 + a2 + a3 + " " + goi + y0; LeKhu.Vao(g, "goi"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 1) s += "van con luot "; Clear(g); Ok("goi bong: them, rut, giao, ba luot mot ngay", s == "", s);
            s = ""; for (int k = 0; k < 3; k++) { Life.Del("qua_tit"); Life.Del("so:p8"); LeKhu.Vao(g, "chon"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 4) s += "hoi " + k + " "; Click(g, k); string noi = g.ui.modal?.lines[0].Item2; Click(g, 0); if (string.IsNullOrEmpty(noi) || !CoSo("p8", "chon")) s += "lua " + k + " "; Clear(g); }
            LeKhu.Vao(g, "chon"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 1) s += "mua roi con hoi "; Clear(g); To(g, 2028, 3, 4); g.SwitchMap(0, 1); Pho(g, 10); LeKhu.Vao(g, "chon"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 4) s += "nam sau khong hoi "; Clear(g); Ok("Tit hoi lua qua moi nam mot lan", s == "", s);
            To(g, 2027, 3, 4); g.SwitchMap(0, 1); s = Chung(g, "p8"); Ok("8/3: giao don, phu treo, tang qua, choi quay deu vo so", s == "", s); g.SwitchMap(1, 1);
        }

        // ---------- đường hoa: chụp hình giùm, tưới bông ----------
        static void Photos(Game g)
        {
            To(g, 2027, 4, 12); g.SwitchMap(0, 1); Pho(g, 10); string s = ""; int cho = 0;
            // nhóm nào đứng chỗ nào cũng có góc lấy đủ người, đủ cảnh, và đợi một lúc là chụp được tấm đẹp
            for (int v = 0; v < 24; v++)
            {
                UnityEngine.Random.InitState(300 + v); var m = new FlowerPhoto(n => { }); int nhom = 0; float lau = 0;
                for (int i = 0; i < 20000 && !m.PadDone; i++)
                {
                    if (m.TestCoi) { m.Key(-1); Step2(m, 1 / 30f); continue; }
                    if (m.TestCho) { var q = m.TestTam; m.TestDat(q.x, q.y); if ((m.Dieu() & 3) != 3) { s += v + ":khong co goc " + m.Dieu() + " "; break; } lau += 1 / 30f; if (m.Dieu() == 15) { m.Chup(); if (m.TestCoi) { nhom++; cho += Mathf.RoundToInt(lau * 10); lau = 0; } } }
                    Step2(m, 1 / 30f);
                }
                if (nhom != 3 || m.TestTong != 12) s += v + ":" + nhom + "/" + m.TestTong + " ";
            }
            Ok("chup hinh: nhom nao cung co goc dep", s == "", s); Debug.Log("TEST chup hinh: doi trung binh " + (cho / 720f).ToString("0.0") + " giay mot tam, khong keu");
            int Choi(bool ky) { var m = (FlowerPhoto)g.ui.minigame; for (int i = 0; i < 20000 && !m.PadDone; i++) { if (m.TestCoi) m.Key(-1); else if (m.TestCho) { var q = m.TestTam; if (ky) { m.TestDat(q.x, q.y); if (i % 40 == 0) m.Keu(); if (m.Dieu() == 15) m.Chup(); } else { m.TestDat(q.x < 320 ? 520 : 120, 208); m.Chup(); } } Step2(m, 1 / 30f); } int v = m.PadDone ? FlowerPhoto.Ve(m.TestTong) : -1; Het(g); return v; }
            s = ""; int ve = Season.Tickets; LeKhu.Vao(g, "chup"); Click(g, 0); int a = Choi(false); bool chup = CoSo("hoa", "chup"), dep0 = CoSo("hoa", "dep"); LeKhu.Vao(g, "chup"); Click(g, 0); int b = Choi(true); if (a != 1 || b != 3 || !chup || dep0 || !CoSo("hoa", "dep") || Season.Tickets != ve + 4) s += "ve " + a + b + " " + chup + dep0; Ok("chup hinh: chup dai mot ve, chup ky ba ve", s == "", s);
            s = ""; void Tuoi(int i) { LeKhu.Vao(g, "tuoi" + i); for (int j = 0; j < 4000 && LeKhu.TestTuoi; j++) LeKhu.Tick(g); } for (int i = 0; i < 3; i++) { if (CoSo("hoa", "tuoi")) s += "som "; Tuoi(i); Tuoi(i); if (Life.N("tuoi:b") != (2 << i) - 1) s += i + " " + Life.N("tuoi:b") + " "; } Click(g, 0); if (!CoSo("hoa", "tuoi")) s += "khong vo so "; Clear(g);
            g.SwitchMap(1, 1); g.SwitchMap(0, 1); if (LeKhu.TestBon != 3) s += "dung lai map mat bong " + LeKhu.TestBon + " "; To(g, 2028, 4, 12); g.SwitchMap(0, 1); if (LeKhu.TestBon != 0) s += "nam sau " + LeKhu.TestBon + " "; Ok("tuoi ba bon bong, no het dot, nam sau tuoi lai", s == "", s);
            To(g, 2027, 4, 12); g.SwitchMap(0, 1); s = Chung(g, "hoa"); Ok("duong hoa: giao don, phu treo, tang qua, choi quay deu vo so", s == "", s); g.SwitchMap(1, 1);
        }

        // ---------- sinh nhật Giao Lẹ: cắt bánh, đem bong bóng cho ba đứa nhỏ ----------
        static void Cakes(Game g)
        {
            To(g, 2027, 5, 17); g.SwitchMap(0, 1); Pho(g, 10); string s = ""; int tim = 0;
            // ổ bánh nào khách nào cũng có chỗ cắt vừa ý, cắt hết năm khách vẫn đủ bánh
            for (int v = 0; v < 200; v++)
            {
                UnityEngine.Random.InitState(500 + v); var m = new CakeCut(n => { }); int khach = 0;
                for (int i = 0; i < 9000 && !m.PadDone; i++) { if (m.TestCho) { int den = m.TestDich; if (den <= 0) { s += v + ":het cho cat "; break; } tim += m.TestTim > 0 ? 1 : 0; int truoc = m.TestTong; m.TestDao(den); m.Cat(); if (!m.TestCho) { khach++; if (m.TestTong != truoc + 2) s += v + ":cat dung ma " + (m.TestTong - truoc) + " "; } } Step2(m, 1 / 15f); }
                if (khach != 5 || m.TestTong != 10 || m.TestCon < 0) s += v + ":" + khach + "/" + m.TestTong + "/" + m.TestCon + " ";
            }
            Ok("cat banh: o nao khach nao cung cat vua y duoc", s == "" && tim >= 400, s + tim);
            int Cat(Func<CakeCut, float> lech) { var m = (CakeCut)g.ui.minigame; for (int i = 0; i < 9000 && !m.PadDone; i++) { if (m.TestCho) { m.TestDao(m.TestDich + lech(m)); m.Cat(); } Step2(m, 1 / 15f); } int v = m.PadDone ? CakeCut.Ve(m.TestTong) : -1; Het(g); return v; }
            s = ""; int ve = Season.Tickets; LeKhu.Vao(g, "cat"); Click(g, 0); int a = Cat(m => m.TestTim > 0 ? -40 : 30); bool cat = CoSo("sn", "cat"), deu0 = CoSo("sn", "deu"); LeKhu.Vao(g, "cat"); Click(g, 0); int b = Cat(m => 0); LeKhu.Vao(g, "cat"); Click(g, 0); int c = Cat(m => m.TestTim > 0 ? 0 : 5);
            if (a != 1 || b != 3 || c != 2 || !cat || deu0 || !CoSo("sn", "deu") || Season.Tickets != ve + 6) s += "ve " + a + b + c + " " + cat + deu0; LeKhu.Vao(g, "cat"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 1) s += "van con luot "; Clear(g); Ok("cat banh: cat au mot ve, cat kheo ba ve, ba luot mot ngay", s == "", s);
            // bong bóng: hỏi, đưa sai, đưa đúng
            s = ""; void Lay(int mau) { LeKhu.Vao(g, "bong"); int nut = LeKhu.TestTay >= 0 && mau > LeKhu.TestTay ? mau - 1 : mau; if (g.ui.modal == null || g.ui.modal.buttons.Count != (LeKhu.TestTay >= 0 ? 4 : 5)) s += "bang xe " + mau + " "; Click(g, nut); if (LeKhu.TestTay != mau) s += "lay " + mau + " ra " + LeKhu.TestTay + " "; }
            for (int i = 0; i < 3; i++)
            {
                int mau = LeKhu.TestMau(i); if (CoSo("sn", "bong")) s += "som "; LeKhu.Vao(g, "be" + i); if (LeKhu.TestBeNoi != i || Life.N("bong:b") != (1 << i) - 1) s += i + " hoi "; Lay((mau + 1) % 4); LeKhu.Vao(g, "be" + i); if (LeKhu.TestTay < 0 || Life.N("bong:b") != (1 << i) - 1) s += i + " sai mau van nhan ";
                Lay(mau); LeKhu.Vao(g, "be" + i); LeKhu.Tick(g); if (LeKhu.TestTay >= 0 || Life.N("bong:b") != (2 << i) - 1 || LeKhu.TestBongBe != i + 1) s += i + " dung mau khong nhan " + LeKhu.TestBongBe + " "; LeKhu.Vao(g, "be" + i); if (Life.N("bong:b") != (2 << i) - 1) s += i + " dua hai lan ";
            }
            if (!CoSo("sn", "bong")) s += "khong vo so "; Clear(g); Lay(2); g.SwitchMap(1, 1); g.SwitchMap(0, 1); Pho(g, 10); LeKhu.Tick(g); if (LeKhu.TestBongBe != 3 || LeKhu.TestTay >= 0) s += "dung lai map " + LeKhu.TestBongBe + LeKhu.TestTay + " ";
            var cu = new[] { LeKhu.TestMau(0), LeKhu.TestMau(1), LeKhu.TestMau(2) }; To(g, 2028, 5, 17); g.SwitchMap(0, 1); Pho(g, 10); LeKhu.Tick(g); if (LeKhu.TestBongBe != 0 || LeKhu.TestMau(0) == cu[0] || cu[0] == cu[1] || cu[1] == cu[2] || cu[0] == cu[2]) s += "nam sau " + LeKhu.TestBongBe + " "; Ok("bong bong: hoi mau, sai thi khong lay, du ba dua, nam sau lam lai", s == "", s);
            To(g, 2027, 5, 17); g.SwitchMap(0, 1); s = Chung(g, "sn"); Ok("sinh nhat: giao don, phu treo, tang qua, choi quay deu vo so", s == "", s); g.SwitchMap(1, 1);
        }

        // ---------- đón hè: bóng chuyền, quầy kem, vỏ sò trên bãi cát ----------
        static void Beach(Game g)
        {
            To(g, 2027, 6, 3); g.SwitchMap(3, 1); Pho(g, 10); string s = "";
            // tre: mình thấy vòng tròn rồi mới chạy trễ mấy giây; dap: có canh nhảy đập không
            (int qua, int rot) Choi(BeachVolley m, float tre, bool dap) { float cho = 0; var cuoi = Vector2.zero; for (int i = 0; i < 20000 && !m.PadDone; i++) { if (m.TestTui) { if (m.TestRoi != cuoi) { cuoi = m.TestRoi; cho = tre; } if ((cho -= 1 / 30f) <= 0) m.TestDi(m.TestRoi); if (dap && m.TestCon < .2f) m.Key(-2); } Step2(m, 1 / 30f); } return (m.TestQua, m.TestRot); }
            float tong = 0, dapT = 0; string bang = ""; foreach (float tre in new[] { .3f, .45f, .75f, .9f }) { float x = 0; for (int v = 0; v < 40; v++) { UnityEngine.Random.InitState(900 + v); x += Choi(new BeachVolley(n => { }), tre, false).qua / 40f; } bang += tre.ToString("0.00") + ":" + x.ToString("0.0") + " "; } Debug.Log("TEST bong chuyen, tre bao nhieu giay thi qua luoi may cai: " + bang);
            for (int v = 0; v < 40; v++)
            {
                UnityEngine.Random.InitState(900 + v); var a = Choi(new BeachVolley(n => { }), .15f, false); if (a.rot != 0 && a.qua < BeachVolley.NGHI || a.qua < BeachVolley.NGHI) s += v + ":chay kip ma rot " + a.qua + "/" + a.rot + " ";
                UnityEngine.Random.InitState(900 + v); tong += Choi(new BeachVolley(n => { }), .62f, false).qua / 40f; UnityEngine.Random.InitState(900 + v); var d = Choi(new BeachVolley(n => { }), .15f, true); dapT += d.qua / 40f; if (d.qua < BeachVolley.NGHI) s += v + ":nhay dap ma rot " + d.qua + " ";
            }
            Ok("bong chuyen: trai nao cung chay toi kip", s == "", s); Debug.Log("TEST bong chuyen: nguoi cham (.62 giay moi chay) qua luoi trung binh " + tong.ToString("0.0") + ", nguoi le " + dapT.ToString("0.0"));
            s = ""; { var m = new BeachVolley(n => { }); for (int i = 0; i < 20000 && !m.PadDone; i++) { m.TestDi(new Vector2(74, 156)); Step2(m, 1 / 30f); } if (m.TestRot != BeachVolley.ROT || BeachVolley.Ve(m.TestQua) == 3) s += "dung yen " + m.TestQua + "/" + m.TestRot + " "; }
            int Van(float tre) { int q = BeachVolley.Ve(Choi((BeachVolley)g.ui.minigame, tre, false).qua); Het(g); return q; }
            int ve = Season.Tickets; LeKhu.Vao(g, "banh"); Click(g, 0); { var m = (BeachVolley)g.ui.minigame; for (int i = 0; i < 20000 && !m.PadDone; i++) { m.TestDi(new Vector2(74, 156)); Step2(m, 1 / 30f); } } int a1 = BeachVolley.Ve(((BeachVolley)g.ui.minigame).TestQua); Het(g); bool banh = CoSo("he", "banh"), lau0 = CoSo("he", "lau"); LeKhu.Vao(g, "banh"); Click(g, 0); int a2 = Van(.1f);
            if (a2 != 3 || !banh || lau0 || !CoSo("he", "lau") || Season.Tickets != ve + a1 + a2) s += "ve " + a1 + a2 + " " + banh + lau0; Ok("bong chuyen: dung yen thi thua, choi hay ba ve", s == "", s);
            s = ""; g.money = 100000; Needs.full = 50; LeKhu.Vao(g, "mat"); Click(g, 0); Click(g, 0); if (g.money != 85000 || !CoSo("he", "mat")) s += "kem " + g.money + " "; Clear(g); LeKhu.Vao(g, "mat"); Click(g, 1); Clear(g); if (g.money != 73000) s += "nuoc mia " + g.money + " "; g.money = 5000; LeKhu.Vao(g, "mat"); Click(g, 0); if (g.money != 5000 || g.ui.modal != null) s += "het tien van ban "; g.money = 1000000; Clear(g);
            var so = Food.stops.FindAll(x => x.kind == "shell"); if (so.Count == 0) s += "khong co vo so "; else { foreach (var x in so) if (LeKhu.TrenCat(g.world, x.pos.y)) s += "vo so nam trong khu "; Shells.Pick(g, so[0].id); if (!CoSo("he", "so")) s += "luom so khong vo so "; }
            Clear(g); Fair.Enter(g, "nieu"); Clear(g); s += Chung2(g, "he"); Ok("don he: kem, vo so, don le, quay tro choi deu vo so", s == "", s); g.SwitchMap(1, 1);
        }
        // ---------- tuần âm nhạc: lên hát, ngồi nghe, đánh thử organ ----------
        static void Band(Game g)
        {
            To(g, 2027, 7, 12); g.SwitchMap(0, 1); Pho(g, 10); string s = ""; const float DT = 1 / 30f;
            // tre: thấy nốt tới rồi mới đổi giọng trễ mấy giây; run: giọng lệch qua lệch lại mấy nửa cung
            float Hat(SongStage m, float tre, float run) { int cu = 0; float cho = 0, den = 60; for (int i = 0; i < 20000 && !m.PadDone; i++) { var (a, b, mi) = m.TestNot(0); if (mi != cu) { cu = mi; cho = tre; } if ((cho -= DT) <= 0) den = mi; m.TestHat(a < .1f, den + Mathf.Sin(i * .17f) * run); Step2(m, DT); } return m.TestDung; }
            for (int b = 0; b < SongStage.Bai.Length; b++)
            {
                var m = new SongStage(b, false, n => { }); string ten = SongStage.Bai[b].id; if (m.TestDai < 20 || m.TestDai > 45) s += ten + " dai " + m.TestDai + " "; float sau = 0; for (int i = 0; i < 400; i++) { var (x, y, mi) = m.TestNot(sau); if (x > 90) break; if (y - x < .12f || mi < 60 || mi > 81) s += ten + " not " + x + "-" + y + "/" + mi + " "; sau = y + .001f; }
                float hay = Hat(m, 0, .4f), vua = Hat(new SongStage(b, false, n => { }), .18f, 1), cham = Hat(new SongStage(b, false, n => { }), .38f, 1.4f), im = 0, ngang = 0; { var q = new SongStage(b, false, n => { }); for (int i = 0; i < 20000 && !q.PadDone; i++) { q.TestHat(false, 67); Step2(q, DT); } im = q.TestDung; q = new SongStage(b, false, n => { }); for (int i = 0; i < 20000 && !q.PadDone; i++) { q.TestHat(true, 69); Step2(q, DT); } ngang = q.TestDung; }
                Debug.Log("TEST hat " + ten + ": dai " + m.TestDai.ToString("0.0") + " giay, hay " + hay.ToString("0.00") + ", vua " + vua.ToString("0.00") + ", cham " + cham.ToString("0.00") + ", hat mot not " + ngang.ToString("0.00")); if (SongStage.Ve(hay) != 3 || hay < .93f || SongStage.Ve(vua) != 3 || SongStage.Ve(cham) < 2 || im > 0 || SongStage.Ve(ngang) == 3) s += ten + " " + hay + "/" + vua + "/" + cham + "/" + im + "/" + ngang + " ";
            }
            Ok("hat: bai nao cung luyen kip, hat mot not thi khong duoc ba ve", s == "", s);
            s = ""; int ve = Season.Tickets, bai = SongStage.Bai.Length; LeKhu.Vao(g, "hat"); if (g.ui.modal == null || g.ui.modal.buttons.Count != bai + 1) s += "bang chon bai "; Click(g, bai); if (g.ui.minigame != null) s += "de lat nua van vo hat "; LeKhu.Vao(g, "hat"); Click(g, 1); { var m = (SongStage)g.ui.minigame; for (int i = 0; i < 20000 && !m.PadDone; i++) { m.TestHat(false, 60); Step2(m, DT); } Het(g); } bool hat = CoSo("nhac", "hat"), hay0 = CoSo("nhac", "hay");
            LeKhu.Vao(g, "hat"); Click(g, 0); Hat((SongStage)g.ui.minigame, .1f, .5f); Het(g); if (!hat || hay0 || !CoSo("nhac", "hay") || Season.Tickets != ve + 4) s += "ve " + (Season.Tickets - ve) + " " + hat + hay0 + " "; LeKhu.Vao(g, "hat"); Click(g, 2); Hat((SongStage)g.ui.minigame, .1f, .5f); Het(g); LeKhu.Vao(g, "hat"); if (g.ui.modal == null || g.ui.modal.buttons.Count != 1) s += "van con luot "; Clear(g); Ok("hat: im re mot ve, hat hay ba ve, ba luot mot ngay", s == "", s);
            s = ""; void Nghe(float giay, bool bam) { LeKhu.Vao(g, "nghe"); var m = (SongStage)g.ui.minigame; int i = 0; for (; i < 20000 && g.ui.minigame == m && m.TestGio < giay; i++) Step2(m, DT); if (bam && g.ui.minigame == m) { m.Key(-2); Step2(m, DT); } if (g.ui.minigame != null) s += "chua dung day duoc " + giay + " "; Clear(g); }
            Nghe(3, true); if (CoSo("nhac", "nghe")) s += "moi nghe ba giay da vo so "; Nghe(16, true); if (!CoSo("nhac", "nghe")) s += "nghe nua bai khong vo so "; Nghe(999, false); Ok("ngoi nghe: dung day luc nao cung duoc, nghe nua bai thi vo so, het bai tu dung day", s == "", s);
            s = ""; void Dan(int n) { LeKhu.Vao(g, "thu"); if (!(g.ui.minigame is NhacScreen)) { s += "khong mo dan "; return; } g.ui.minigame.Draw(g.ui, .02f); g.ui.minigame.Draw(g.ui, .02f); g.ui.minigame.Draw(g.ui, .02f); for (int i = 0; i < n; i++) Synth.Note(Synth.ORGAN, 60 + i); LeKhu.Tick(g); if (CoSo("nhac", "thu")) s += "chua dung day da vo so "; g.ui.minigame = null; LeKhu.Tick(g); }
            Dan(3); if (CoSo("nhac", "thu")) s += "ba tieng da vo so "; Dan(9); if (!CoSo("nhac", "thu")) s += "danh chin tieng khong vo so "; Ok("organ cong cong: danh chung tam tieng moi vo so", s == "", s);
            s = ""; var sk = LeKhu.TestCho("hat"); g.P.x = sk.x; g.P.y = sk.y; if (!LeKhu.GanSan(g)) s += "dung sat ma khong nghe "; int p0 = Synth.played; for (int i = 0; i < 60; i++) LeKhu.Tick(g); g.P.x = sk.x + 400; if (LeKhu.GanSan(g)) s += "xa van nghe "; g.P.x = sk.x; Pho(g, 23); if (LeKhu.GanSan(g)) s += "khuya van dan "; Pho(g, 10); Clear(g); s += Chung(g, "nhac"); Ok("am nhac: lai gan thi nghe dan, giao don, phu treo, choi quay deu vo so", s == "", s); g.SwitchMap(1, 1); if (LeKhu.GanSan(g)) { Ok("qua map khac thi thoi nghe dan", false); }
        }
        static string Chung2(Game g, string le) // giao đơn, chơi quầy ngay ở thị trấn
        {
            g.SwitchMap(0, 1); return Chung(g, le);
        }

        // ---------- chuyện của bảy lễ (ChuyenLe.cs, LeChuyen.cs) ----------
        /// <summary>chạy một chuyện từ đầu tới cuối; bot 1 khéo, 2 dở. Trả về mấy hộp thoại đã qua, -1 là không tới cuối</summary>
        static int Chay(Game g, int bot, int nut)
        {
            FestScene.bot = bot; var sc = g.ui.minigame as FestScene; var cu = Shot.Gia; Shot.Gia = new HashSet<K>(); int hop = 0; var hoi = new Dictionary<string, int>();
            var step = typeof(FestScene).GetMethod("Step", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            for (int i = 0; i < 40000 && sc != null && g.ui.minigame == sc; i++)
            {
                if (g.ui.modal is Modal m)
                {
                    g.ui.modal = null; hop++; int n = Mathf.Max(1, m.buttons.Count); string k = string.Join("|", m.buttons); hoi.TryGetValue(k, out int lan); hoi[k] = lan + 1;
                    if (m.portrait != null && !Art.Has(m.portrait)) throw new Exception("thieu mat " + m.portrait); m.cb?.Invoke(lan == 0 ? Mathf.Min(nut, n - 1) : (nut + lan) % n);
                }
                if (sc.TrongTro || i % 12 == 0) sc.Draw(g.ui, 1 / 20f); else step.Invoke(sc, new object[] { 1 / 20f });
            }
            Shot.Gia = cu; FestScene.bot = 0; return g.ui.minigame == null && g.ui.modal == null ? hop : -1;
        }
        static void Chuyen(Game g, string le)
        {
            var so = LeKhu.Cua(le); var (m, d) = Hen[le]; int back = Array.IndexOf(Maps.All, g.world.map), noi = le == "p8" ? Maps.homeMap : so.map, lv = Level.lv; Level.lv = 6; string s = "";
            bool Co() => Food.stops.Exists(x => x.kind == "khu" && x.id == "chuyen");
            for (int nam = 2027; nam <= 2028; nam++) // năm đầu chơi khéo, bấm câu thứ nhất; năm sau chơi dở, bấm câu thứ nhì
            {
                To(g, nam, m, d); g.SwitchMap(noi, 1); var c = LeKhu.ChuyenNay; if (c == null || c.le != le) { s += nam + " khong co chuyen "; break; }
                if (!LeKhu.ChuaCoi(c) || !Co()) { s += nam + " khong co cho ghe "; break; }
                Pho(g, c.h0 - 1); LeKhu.Vao(g, "chuyen"); if (g.ui.minigame != null) s += nam + " chua toi gio van mo "; Clear(g);
                Pho(g, c.h0 + .5f); Season.Decorate(g.world); Food.stops.RemoveAll(x => x.kind == "khu"); LeKhu.AddStops(g.world); LeKhu.Tick(g); var st = Food.stops.Find(x => x.kind == "khu" && x.id == "chuyen"); g.P.x = st.pos.x; g.P.y = st.pos.y; g.P.sp = 0; if (Food.Near(g) != st) s += nam + " bi cho khac de len ";
                if (LeKhu.TestTrung != "") s += nam + " mot nguoi dung hai cho: " + LeKhu.TestTrung + " ";
                int tem = Le.Tem; Food.Enter(g, st); if (!(g.ui.minigame is FestScene)) { s += nam + " bam khong vo chuyen "; break; }
                int hop = Chay(g, nam == 2027 ? 1 : 2, nam - 2027); if (hop < 10) { s += nam + " khong toi cuoi " + hop + " "; Clear(g); break; }
                if (Le.Tem != tem + Le.STORY) s += nam + " tem " + tem + "->" + Le.Tem + " "; if (Co() || LeKhu.ChuaCoi(c)) s += nam + " coi roi ma con cho ghe "; if (!Town.Has("le-ky-" + le)) s += nam + " khong co mon de danh ";
                LeKhu.Vao(g, "chuyen"); if (g.ui.minigame != null) s += nam + " coi duoc hai lan "; Clear(g);
            }
            if (Town.Def("le-ky-" + le) == null || !Art.Has("props/room2-le-ky-" + le)) s += "thieu hinh mon ";
            Ok("chuyen le " + le + ": nam nao cung coi duoc mot lan, kheo do gi cung toi cuoi", s == "", s); Level.lv = lv; g.SwitchMap(back, 1);
        }

        static void ShortNames(Game g)
        {
            string s = "", la = ""; int dai = 0, ngan = 0; var co = new HashSet<string>(); const int W = 97; // chỗ còn lại trên thẻ đơn mới khi tiền ship hai số
            foreach (var (id, t) in g.story.TestTitles())
            {
                co.Add(id); var o = new Order { story = id, title = t, it = Data.Items[0] }; int w = g.ui.F10.Width(t); if (w <= W) { if (o.Ngan != t && Lang.En == (TenGon.Bang[id].en != null)) la += id + " "; continue; }
                dai++; if (o.Ngan == t || g.ui.F10.Width(o.Ngan) > W) s += t + " (" + w + ") "; else ngan++;
            }
            foreach (var k in TenGon.Bang.Keys) if (!co.Contains(k) && k != "khach_doi_dia_chi") la += k + "? ";
            Ok("ten don dai nao cung co ten ngan vua the", s == "" && ngan == dai && dai > 10, s + ngan + "/" + dai); Ok("ten vua the thi de nguyen, ma su kien nao cung co that", la == "", la);
            Ok("don thuong, don khong co ten ngan thi nhu cu", new Order { it = Data.Items[0] }.Ngan == Data.Items[0].name && new Order { it = Data.Items[0], title = "abc", story = "khong_co" }.Ngan == "abc");
        }

        // ---------- luật ba trò, chạy khống không vẽ ----------
        static void Rules(Game g)
        {
            int ve = 0; RingToss R() => new RingToss(n => ve = n); void Xong(FairGame m) { ve = 0; m.Draw(g.ui, .5f); m.Key(-1); }
            void Toss(RingToss r, float x, float y) { r.Nem(x, y); for (int j = 0; j < 30; j++) Step(r, .05f); }
            var a = R(); for (int i = 0; i < 5; i++) Toss(a, 200 + i * 60, 132); Xong(a); Ok("nem vong: nam trai hang trong la 15 diem, nam ve", a.Diem == 15 && ve == 5, a.Diem + " " + ve);
            a = R(); for (int i = 0; i < 5; i++) Toss(a, 320, 212); Xong(a); Ok("nem vong: mot chai nhan nhieu vong", a.Diem == 5 && ve == 3, a.Diem + " " + ve);
            a = R(); for (int i = 0; i < 5; i++) Toss(a, 320 + 18, 212); Xong(a); Ok("nem vong: lech thi doi ra, van co mot ve", a.Diem == 0 && ve == 1, a.Diem + " " + ve);
            // lô tô: tờ đúng luật, người chơi kỹ trúng chừng 3 trong 5 ván
            string s = ""; int win = 0; const int VAN = 300;
            for (int v = 0; v < VAN; v++)
            {
                UnityEngine.Random.InitState(900 + v); var m = new LotoGame(n => ve = n); m.Lua(v % 3); var to = m.TestTo; var ro = m.TestRo; if (ro.Count != 24 || new HashSet<int>(ro).Count != 24) s += v + ":ro ";
                for (int h = 0; h < 3; h++) { int c = 0; for (int k = 0; k < 10; k++) if (to[h * 10 + k] > 0) c++; if (c != 5) s += v + ":hang" + c + " "; }
                for (int k = 0; k < 10; k++) { int tr = 0, c = 0; for (int h = 0; h < 3; h++) { int q = to[h * 10 + k]; if (q == 0) continue; c++; if (q <= tr || (q - 1) / 3 != k || !ro.Contains(q)) s += v + ":so" + q + " "; tr = q; } if (c < 1 || c > 2) s += v + ":cot" + c + " "; }
                if (v == 0) { int q = Array.FindIndex(to, z => z > 0 && z != ro[0]); m.Dat(q); if (m.TestNhat != 0) s += "dat so chua ho "; m.LaKinh(); if (m.TestXong) s += "kinh hut ma an "; }
                for (int j = 0; j < 400 && !m.TestXong; j++) { Step(m, .25f); int o = m.TestSo > 0 ? Array.IndexOf(to, m.TestSo) : -1; if (o >= 0) m.Dat(o); if (m.TestNhat == 5) m.LaKinh(); }
                if (!m.TestXong) s += v + ":khong dut "; if (m.TestTrung) win++;
            }
            Ok("lo to: to nao cung dung luat", s == "", s.Length > 300 ? s.Substring(0, 300) : s); Ok("lo to: choi ky thi trung chung nua so van", win > VAN * .45f && win < VAN * .75f, win + "/" + VAN); Debug.Log("TEST lo to trung " + win + "/" + VAN);
            Ok("lo to: du 30 cau ho, cau nao cung hai ve", LotoGame.Ho.Length == LotoGame.SO && Array.TrueForAll(LotoGame.Ho, x => x.Split(new[] { " / " }, StringSplitOptions.None).Length == 2 && g.ui.F10.Width(x.Split(new[] { " / " }, StringSplitOptions.None)[0]) < 300));
            // đập niêu: bịt mắt đi theo tiếng người lớn, nghe xong nửa giây mới nhấc chân, thì phải trúng
            var cu = Shot.Gia; Shot.Gia = new HashSet<K>(); string kq = ""; float lau = 0; int tong = 0, tu = 0;
            var noiF = typeof(PotSmash).GetField("noi", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var ptF = typeof(PotSmash).GetField("pt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (float phan in new[] { .2f, .35f, .5f, .65f }) { int trung = 0; for (int v = 0; v < 20; v++) // nhanh tay, vừa, chậm tay
            {
                UnityEngine.Random.InitState(70 + v); var m = new PotSmash(n => ve = n); string nghe = null, dang = null; float tre = 0;
                for (int j = 0; j < 4000 && !m.PadDone; j++)
                {
                    Shot.Gia.Clear(); if (m.Di)
                    {
                        string x = ((string[])noiF.GetValue(m))[0]; if (x != nghe) { nghe = x; tre = phan; } if ((tre -= 1 / 60f) <= 0) dang = nghe;
                        if (dang == Lang.T("Ngay đó, đập đi!")) { lau += (float)ptF.GetValue(m); tu++; m.Dap(); dang = nghe = null; } else if (dang == Lang.T("Qua trái đi con!") || dang == Lang.T("Qua trái chút nữa!")) Shot.Gia.Add(K.Left); else if (dang == Lang.T("Qua phải đi con!") || dang == Lang.T("Qua phải chút nữa!")) Shot.Gia.Add(K.Right);
                        else if (dang == Lang.T("Lố rồi, lui lại!")) Shot.Gia.Add(m.TestLech > 0 ? K.Right : K.Left);
                    }
                    else dang = nghe = null;
                    Step(m, 1 / 60f);
                }
                trung += m.TestTrung;
            } kq += trung + "/60 "; tong = trung < 50 ? -999 : tong + trung; }
            Shot.Gia = cu; Ok("dap nieu: nghe nguoi lon thi trung, nhanh cham gi cung vay", tong > 0, kq); Debug.Log("TEST dap nieu trung " + kq + "trung binh " + (lau / Mathf.Max(1, tu)).ToString("0.0") + " giay mot luot");
        }

        static void Words(Game g)
        {
            string Say() { Clear(g); Le.Morning(g); var m = g.ui.modal; if (m == null) return null; string x = m.lines[0].Item2; m.cb?.Invoke(0); Clear(g); return x; }
            To(g, 2027, 1, 30); string a = Say(); Ok("23 thang Chap: Di Nga bao dua ong Tao", a != null && a.StartsWith(Lang.T("Nay hăm ba, dì mới cúng ông Táo xong. Xóm mình cũng bắt đầu dọn dẹp, treo đèn đón Tết rồi đó con.")), a);
            Ok("ngay pho ke khong noi lai", Say() == null); To(g, 2027, 2, 2); Ok("bua sau cung khong noi lai", Say() == null);
            Life.Del("lemo:tet"); a = Say(); Ok("vo game tre: khong noi 'nay ham ba'", a == Lang.T("Qua ông Táo là thấy không khí Tết liền ha con. Mấy nhà trong xóm bắt đầu dọn dẹp, giăng đèn hết rồi."), a);
            To(g, 2027, 2, 4); a = Say(); Ok("28 thang Chap noi ham tam", a == Lang.T("Hăm tám Tết rồi đó con, hai bữa nay chắc đơn nhiều lắm ha. Tối mai giao thừa rồi, ráng về sớm nghỉ nghen. Mùng Một ở đây người ta cũng nghỉ hết."), a); Ok("chi noi mot lan", Say() == null);
            Ok("29 thang Chap la giao thua", !Le.Eve29(g)); To(g, 2027, 2, 5); Ok("giao thua 2027 la 29", Le.Eve29(g)); Ok("ngay giao thua khong noi gi them", Say() == null);
            To(g, 2027, 2, 6); int m0 = g.money; a = Say(); Ok("mung Mot li xi 50k", a != null && g.money == m0 + 50000, a + " " + (g.money - m0)); Ok("li xi dung mot lan", Say() == null && g.money == m0 + 50000);
            Life.Del("lixi"); To(g, 2027, 2, 9); m0 = g.money; a = Say(); Ok("vo tre van con bao li xi", a != null && g.money == m0 + 50000, a); To(g, 2027, 2, 13); Ok("het Tet thi thoi", Say() == null);
            foreach (var (y, m, d, f) in new[] { (2027, 3, 2, Le.P8), (2027, 4, 10, Le.HOA), (2027, 5, 15, Le.SN), (2027, 6, 1, Le.HE), (2027, 7, 10, Le.NHAC), (2027, 8, 15, Le.TRAI), (2027, 9, 2, 0), (2027, 10, 18, 1), (2027, 11, 14, Le.AN), (2027, 12, 12, 2) }) { To(g, y, m, d); a = Say(); Ok("mo le " + Season.All[f].key, a != null && a == Season.All[f].open && Season.Now == f, a); }
            To(g, 2028, 1, 20); Life.Set("lixi", 2027); a = Say(); Ok("nam sau noi lai tu dau", a != null, a);
            // chúc Tết: mùng Một tới mùng Ba
            string s = ""; foreach (var (d, want) in new[] { (5, false), (6, true), (7, true), (8, true), (9, false) }) { To(g, 2027, 2, d); var l = new List<(string, Action)>(); var fr = Friends.All[0]; g.story.rel[fr.key] = 70; Season.VisitOptions(g, fr, l); bool has = l.Exists(z => z.Item1.Contains(Lang.T("Chúc Tết"))); if (has != want) s += d + "/2 "; }
            Ok("chuc Tet tu mung Mot toi mung Ba", s == "", s);
            // tiền, đơn: chỉ ngày chính
            To(g, 2027, 2, 1); bool b1 = Season.Pay(true) == 1 && Season.Pay(false) == 1; To(g, 2027, 2, 4); bool b2 = Season.Pay(false) == Season.TET_PAY; To(g, 2027, 2, 6); bool b3 = Season.NewYear && Season.Pay(true) == Season.FEST_PAY; To(g, 2027, 2, 10); bool b4 = Season.Pay(true) == 1 && !Season.NewYear;
            Ok("tien ship cao chi may ngay chinh", b1 && b2 && b3 && b4, b1 + " " + b2 + " " + b3 + " " + b4);
            // dòng đếm ngày
            string c = ""; foreach (var (y, m, d) in new[] { (2027, 1, 20), (2027, 1, 29), (2027, 1, 30), (2027, 2, 5), (2027, 2, 6), (2027, 2, 8), (2027, 3, 4), (2027, 9, 10), (2027, 10, 20), (2027, 12, 23), (2027, 12, 25) }) { To(g, y, m, d); c += d + "/" + m + ": " + Season.Countdown(g.day) + " | " + Le.Row() + "\n"; }
            Debug.Log("TEST dong dem ngay:\n" + c);
        }
    }
}
#endif
