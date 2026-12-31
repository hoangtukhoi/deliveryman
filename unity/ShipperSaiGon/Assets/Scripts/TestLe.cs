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
            Part("lich", "lich le", () => Calendar(g)); Part("loi", "loi Di Nga", () => Words(g));
            Debug.Log("TEST XONG le " + part + " hong=" + bad + " tong=" + all);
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
