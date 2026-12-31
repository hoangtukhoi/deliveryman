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
        static void Fresh(Game g) { if (g.home != null) g.LeaveHome(); Toys.Leave(); Life.Import(null); Town.furn.Clear(); Clear(g); g.money = 100000000; Life.Set("rent_city", 1); Life.Set("v20", 1); Life.Set("v21", 1); Rent.Due = g.day + 20; PhoneUI.inbox.Clear(); PhoneUI.Msg = null; }
        /// <summary>nhảy tới giữa trưa một ngày thật; map giữ nguyên</summary>
        static void To(Game g, int y, int m, int d, float h = 12) { RealTime.offsetH += (new DateTime(y, m, d).AddHours(h) - RealTime.Now).TotalHours; g.day = RealTime.Day; g.SkipGap(); }

        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f); keep = RealTime.offsetH;
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { Fresh(g); a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } RealTime.offsetH = keep; g.day = RealTime.Day; Clear(g); }
            Part("lich", "lich le", () => Calendar(g)); Part("loi", "loi Di Nga", () => Words(g)); Part("tem", "tem le", () => Stamps(g)); Part("quay", "quay bon khu", () => Corners(g)); Part("tro", "luat ba tro", () => Rules(g));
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
                case "so": Have(4); Le.Earn(g, Le.DON, 3); Le.Stall(g, true); break;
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
        static void Step(FairGame m, float dt) => m.GetType().GetMethod("Step", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m, new object[] { dt });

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
