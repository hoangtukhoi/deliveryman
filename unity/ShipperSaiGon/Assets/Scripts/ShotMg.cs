#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Chụp nhiều cảnh minigame trong một lần mở game:  -shot mgs <file.png> -mg "6:90;6:200:step=57,heart=80;3:240:lai"
//   số minigame (thứ tự trong MinigameMenu) : số khung chạy trước khi chụp : trường muốn đặt sẵn (a=b), "lai" là cho máy tự lái, "den=trường" là chạy tới khi trường đó dương, "het" là chạy tới lúc xong trò rồi thêm 75 khung, "+Left+Brake" là giữ phím
// Ra <file>-0.png, <file>-1.png ... Chạy trước bằng cách gọi Draw liên tiếp nên không phải chờ.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace Shipper
{
    static class ShotMg
    {
        const BindingFlags MOI = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy;
        static string file; static string[] ds; static int i, buoc;

        public static void Begin(Game g, string f)
        {
            file = f; var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-mg"); ds = k >= 0 && k + 1 < a.Length ? a[k + 1].Split(';') : new[] { "0:60" }; i = -1; buoc = 0; Shot.Gia = new HashSet<K>();
        }

        public static void Tick(Game g)
        {
            buoc++; if (i < 0) { if (buoc > 45) { i = 0; buoc = 0; Mo(g); } return; }
            if (buoc == 2) ScreenCapture.CaptureScreenshot(file.Replace(".png", "-" + i + ".png"));
            if (buoc < 5) return;
            i++; buoc = 0; if (i >= ds.Length) { Application.Quit(); i = ds.Length - 1; buoc = -9999; return; }
            Mo(g);
        }

        static FieldInfo Truong(object o, string ten) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(ten, MOI | BindingFlags.DeclaredOnly); if (f != null) return f; } return null; }
        static T Lay<T>(object o, string ten) => (T)Truong(o, ten).GetValue(o);
        static void Dat(object o, string ten, string v)
        {
            var f = Truong(o, ten); if (f == null) { Debug.Log("MG khong co truong " + ten); return; }
            f.SetValue(o, f.FieldType.IsEnum ? Enum.Parse(f.FieldType, v) : f.FieldType == typeof(int) ? int.Parse(v) : f.FieldType == typeof(float) ? float.Parse(v, CultureInfo.InvariantCulture) : f.FieldType == typeof(bool) ? v == "1" : (object)v);
        }

        static void Mo(Game g)
        {
            var p = ds[i].Split(':'); g.ui.modal = null; Shot.Gia.Clear(); UnityEngine.Random.InitState(7 + i);
            MinigameMenu.Launch(g, int.Parse(p[0])); var m = g.ui.minigame is MinigameTest t ? t.inner : g.ui.minigame; int n = p.Length > 1 ? int.Parse(p[1]) : 60; string den = null; bool lai = false, het = false; Func<bool> xong = () => { foreach (var q in new[] { "finished", "done", "over" }) { var f = Truong(m, q); if (f != null && f.FieldType == typeof(bool)) return (bool)f.GetValue(m); } return false; }; var giu = new List<K>();
            if (p.Length > 2) foreach (var s in p[2].Split(',')) { if (s == "lai") lai = true; else if (s == "het") het = true; else if (s.StartsWith("den=")) den = s.Substring(4); else if (s.StartsWith("khach=")) Khach(m, s[6] - '0'); else if (s.StartsWith("+")) foreach (var q in s.Substring(1).Split('+')) giu.Add((K)Enum.Parse(typeof(K), q)); else if (s.Contains("=")) { var q = s.Split('='); Dat(m, q[0], q[1]); } }
            var chay = m.GetType().GetMethod("Tick", MOI, null, new[] { typeof(float) }, null); var dh = new System.Diagnostics.Stopwatch(); int ve = 0; // khúc đầu chỉ tính luật cho lẹ, 40 khung cuối mới vẽ
            try
            {
                for (int k = 0; k < n && g.ui.modal == null; k++)
                {
                    if (den != null && Lay<float>(m, den) > 0) { n = k + 14; den = null; } // "den=turnT": chạy tới lúc trường đó dương thì thêm 14 khung rồi chụp
                    Shot.Gia.Clear(); foreach (var q in giu) Shot.Gia.Add(q); if (het && xong()) { Debug.Log("MG " + m.GetType().Name + " het o khung " + k); n = k + 75; het = false; lai = false; } if (lai) Lai(m, k); if (chay != null && k < n - 40 && k % 30 != 0) { chay.Invoke(m, new object[] { 1 / 60f }); continue; }
                    if (k >= n - 30) { dh.Start(); ve++; } g.ui.c.Clear(); m.Draw(g.ui, 1 / 60f); dh.Stop();
                }
            }
            catch (Exception e) { Debug.LogException(e); }
            Debug.Log("MG " + m.GetType().Name + " ve 1 khung " + (dh.Elapsed.TotalMilliseconds / Mathf.Max(1, ve)).ToString("0.0", CultureInfo.InvariantCulture) + " ms");
            Shot.Gia.Clear(); foreach (var q in giu) Shot.Gia.Add(q);
        }

        // chọn người mở cửa trong trò Năn nỉ (0 Hạnh, 1 Vy, 2 Tú, 3 chú Ba)
        static void Khach(object m, int k)
        {
            var w = ((Array)typeof(Persuade).GetProperty("People", MOI | BindingFlags.Static).GetValue(null)).GetValue(k); Truong(m, "who").SetValue(m, w); Truong(m, "theirs").SetValue(m, Lay<string>(w, "open"));
        }

        // máy lái giùm từng trò, đủ để tới đoạn giữa trò mà chụp
        static void Lai(IMinigame m, int k)
        {
            if (m is StairClimb sc)
            {
                if (k % 17 != 0 || Lay<float>(sc, "heart") > 90) return;
                if ((bool)typeof(StairClimb).GetProperty("Blocked", MOI).GetValue(sc)) sc.Key(-2); else Shot.Gia.Add(Lay<int>(sc, "lastFoot") == 0 ? K.Right : K.Left);
            }
            else if (m is GrandmaPhone)
            {
                if (k % 20 == 0 && k < 200 && !Lay<bool>(m, "finished")) { int j = 0; foreach (var x in (System.Collections.IEnumerable)Truong(m, "shown").GetValue(m)) { if (Lay<bool>(x, "ok")) { m.Key(j); break; } j++; } } // cứ 20 khung nói đúng một câu
            }
            else if (m is ChaseEscape)
            {
                int lane = Lay<int>(m, "lane"), dich = lane, phia = Lay<int>(m, "openSide"); var ban = new bool[3]; // né món gần nhất, thấy hẻm thì ôm sát làn ngoài
                foreach (var x in (System.Collections.IEnumerable)Truong(m, "obs").GetValue(m)) { float oy = Lay<float>(x, "y"); if (oy > 0 && oy < 230) ban[Mathf.Clamp(Mathf.RoundToInt((Lay<float>(x, "x") - 320) / 56f) + 1, 0, 2)] = true; }
                if (Lay<bool>(m, "openActive")) dich = phia < 0 ? 0 : 2; else if (ban[lane]) dich = !ban[1] ? 1 : !ban[0] ? 0 : 2;
                if (k % 6 == 0 && dich != lane) Shot.Gia.Add(dich < lane ? K.Left : K.Right);
            }
            else if (m is PoemRhythm)
            {
                float t = Lay<float>(m, "t"); int j = 0; // đọc đúng nhịp, lâu lâu vấp một tiếng
                foreach (var x in (System.Collections.IEnumerable)Truong(m, "notes").GetValue(m)) { if (Lay<int>(x, "res") < 0 && Mathf.Abs(Lay<float>(x, "at") - t) < .012f && ++j > 0 && Lay<float>(x, "at") % 1.7f > .2f) { m.Key(-2); break; } }
            }
            else if (m is CanToss) // nhắm cái lon còn đứng đầu tiên từ giữa ra, lực vừa đúng hàng dưới
            {
                int ph = Lay<int>(m, "phase"); object lon = null; foreach (var x in (System.Collections.IEnumerable)Truong(m, "cans").GetValue(m)) if (!Lay<bool>(x, "down") && (lon == null || Lay<int>(x, "row") == 0 && Lay<int>(x, "col") == 1)) lon = x;
                float P(string s) => (float)typeof(CanToss).GetProperty(s, MOI).GetValue(m);
                if (lon != null && (ph == 0 && Mathf.Abs(P("AimX") - Lay<float>(lon, "x")) < 5 || ph == 1 && Mathf.Abs(P("Pow") - .43f) < .02f)) m.Key(-2);
            }
            else if (m is BalloonPop) // dời tâm tới chỗ bong bóng sắp bay tới rồi phóng
            {
                object b = null; foreach (var x in (System.Collections.IEnumerable)Truong(m, "bals").GetValue(m)) { float y = Lay<float>(x, "y"); if (Lay<float>(x, "pop") <= 0 && y > 110 && y < 270 && (b == null || y < Lay<float>(b, "y"))) b = x; }
                if (b == null) return; Dat(m, "ax", Lay<float>(b, "x").ToString(CultureInfo.InvariantCulture)); Dat(m, "ay", (Lay<float>(b, "y") - 24).ToString(CultureInfo.InvariantCulture)); if (k % 40 == 39) m.Key(-2);
            }
            else if (m is RingToss) // nhắm cổ chai còn trống, dãy trong trước; đè tới lúc bóng vòng trượt tới đúng hàng thì thả
            {
                if (Lay<float>(m, "fly") >= 0 || Lay<float>(m, "cho") > 0 || Lay<int>(m, "rings") == 0 || k < 40) return; object b = null; int j = 0, muon = Lay<int>(m, "rings");
                foreach (var x in (System.Collections.IEnumerable)Truong(m, "chai").GetValue(m)) if (Lay<int>(x, "day") == (muon % 3) && ++j == 2 + muon % 3) b = x;
                float bx = Lay<int>(b, "x"), ax = Mathf.MoveTowards(Lay<float>(m, "ax"), bx, 3); Dat(m, "ax", ax.ToString(CultureInfo.InvariantCulture)); if (Mathf.Abs(ax - bx) > 1) return;
                float y = Mathf.Lerp(240, 112, Mathf.PingPong(Lay<float>(m, "keo") * .72f, 1)); if (!Lay<bool>(m, "de") || Mathf.Abs(y - Lay<int>(b, "y")) > 2.5f) Shot.Gia.Add(K.Brake);
            }
            else if (m is LotoGame lt)
            {
                if (k == 40) lt.Lua(1); if (k < 60 || k % 24 != 0) return; int so = lt.TestSo, o = so > 0 ? Array.IndexOf(lt.TestTo, so) : -1; // có số thì đặt hột, không thì giục hô tiếp
                if (lt.TestNhat == 5) lt.LaKinh(); else if (o >= 0 && !Lay<bool[]>(m, "hot")[o]) lt.Dat(o); else lt.HoTiep();
            }
            else if (m is PotSmash ps)
            {
                if (!ps.Di) return; float d = ps.TestLech; if (Mathf.Abs(d) > 5) Shot.Gia.Add(d > 0 ? K.Right : K.Left); else if (k % 20 == 0) m.Key(-2);
            }
            else if (m is SkewerGrill sg) { for (int j = 0; j < 4; j++) if (sg.TestCo(j) && sg.TestDuoi(j) >= (sg.TestSem(j) ? 1.45f : 1.02f) + (j == 2 && k > 1500 ? .4f : 0)) sg.Bam(j); } // canh vừa tới là lật, lâu lâu để quá một chút
            else if (m is MarshRoast mr) { if (mr.Do >= 1.02f) mr.LayRa(); else if (mr.Cao > mr.Lua + .1f && mr.Bung > .4f && !mr.Chay) Shot.Gia.Add(K.Brake); }
            else if (m is BouquetWrap bw) { if (k % 22 != 0 || !bw.TestCho) return; var y = bw.TestAi.mau; var b = bw.TestBo; if (b.giay != y.giay) bw.Giay(y.giay); else if (b.N < y.N && !(k > 700 && b.N == y.N - 1)) bw.Them(y.h[b.N]); else bw.Giao(); } // khách sau cố ý gói thiếu một bông
            else if (m is FlowerPhoto fp) // rê khung lại gần chỗ khách đứng, kêu nhìn máy, đủ bốn điều thì bấm; tấm đầu cố ý bấm đại
            {
                if (fp.TestCoi) { if (k % 150 == 149) m.Key(-1); return; } if (!fp.TestCho) return; var q = fp.TestTam; float x0 = Mathf.MoveTowards(Lay<float>(m, "ax"), q.x, 4), y0 = Mathf.MoveTowards(Lay<float>(m, "ay"), q.y, 3); fp.TestDat(x0, y0);
                if (k % 90 == 60) fp.Keu(); if (Mathf.Abs(x0 - q.x) + Mathf.Abs(y0 - q.y) < 1 && (k > 260 ? fp.Dieu() == 15 : (fp.Dieu() & 8) == 0)) fp.Chup();
            }
            else if (m is BeachVolley bv) { bv.TestDi(bv.TestTui && k < 2400 ? bv.TestRoi : new Vector2(134, 142)); if (bv.TestTui && bv.TestCon < .15f && k % 3 == 0) bv.Key(-2); }
            else if (m is SongStage ss) { var (a, b, mi) = ss.TestNot(0); bool co = a < .1f && b > .02f; ss.TestHat(co, mi + (k > 700 && k % 400 < 90 ? 3.4f : Mathf.Sin(k * .13f) * .5f)); } // thỉnh thoảng hát lệch một khúc
            else if (m is CakeCut cc) { if (!cc.TestCho) return; float den = cc.TestDich + (k > 900 ? 6 : 0); cc.TestDao(Mathf.MoveTowards(cc.TestDaoX, den, .25f)); if (k % 60 == 59 && Mathf.Abs(cc.TestDaoX - den) < .3f || k % 400 == 399) cc.Cat(); } // khách sau cắt lố một chút
            else if (m is FishScoop)
            {
                if (k < 30) return; float x0 = Lay<float>(m, "ax"), y0 = Lay<float>(m, "ay"), gan = 9999, fx = 0, fy = 0; // rê vợt tới con gần nhất, nhúng xuống, nó bơi vô giữa thì nhấc
                foreach (var x in (System.Collections.IEnumerable)Truong(m, "fish").GetValue(m)) { float dx = Lay<float>(x, "x"), dy = Lay<float>(x, "y"), d = Vector2.Distance(new Vector2(dx, dy), new Vector2(x0, y0)); if (d < gan) { gan = d; fx = dx; fy = dy; } }
                if (Lay<bool>(m, "was")) { if (Lay<float>(m, "dip") < .15f || gan > 17) Shot.Gia.Add(K.Brake); return; }
                if (Lay<float>(m, "shown") > -.3f) return; if (gan < 8) { Shot.Gia.Add(K.Brake); return; }
                var toi = Vector2.MoveTowards(new Vector2(x0, y0), new Vector2(fx, fy), 3); Dat(m, "ax", toi.x.ToString(CultureInfo.InvariantCulture)); Dat(m, "ay", toi.y.ToString(CultureInfo.InvariantCulture));
            }
            else if (m is CatchChicken)
            {
                if (Lay<bool>(m, "finished") || k < 20) return; float dx = Lay<float>(m, "cx") - Lay<float>(m, "px"), dy = Lay<float>(m, "cy") - Lay<float>(m, "py"); // rượt thẳng tới con gà, sát thì chộp
                if (Mathf.Abs(dx) > 6) Shot.Gia.Add(dx > 0 ? K.Right : K.Left); if (Mathf.Abs(dy) > 6) Shot.Gia.Add(dy > 0 ? K.Down : K.Up); if (dx * dx + dy * dy < 55 * 55 && Lay<float>(m, "downT") <= 0) m.Key(-2);
            }
            else if (m is BrickStack)
            {
                var ds = (List<(int x, int w)>)Truong(m, "rows").GetValue(m); if (k < 20 || Lay<bool>(m, "finished") || Lay<float>(m, "drop") >= 0) return; // canh ngay lớp dưới thì thả; cứ 4 lớp cố ý lệch một chút
                int lech = Lay<int>(m, "curX") - ds[ds.Count - 1].x - (ds.Count % 4 == 2 ? 9 : 0); if (Mathf.Abs(lech) <= 3) m.Key(-2);
            }
            else if (m is FireHose)
            {
                var lua = Lay<float[]>(m, "fire"); int to = 0; for (int j = 1; j < lua.Length; j++) if (lua[j] > lua[to]) to = j; int s = Lay<int>(m, "sel"); // dập xong đám này mới qua đám to nhất còn lại
                if (lua[s] <= 0) Truong(m, "sel").SetValue(m, to); if (Lay<bool>(m, "empty") == false) Shot.Gia.Add(K.Brake);
            }
            else if (m is DanceTrend) // bấm trúng gần hết, cứ chín mũi tên bỏ một
            {
                float t = Lay<float>(m, "t"); int j = 0;
                foreach (var x in (System.Collections.IEnumerable)Truong(m, "notes").GetValue(m)) if (++j % 9 != 0 && Lay<int>(x, "res") < 0 && Mathf.Abs(Lay<float>(x, "at") - t) < .02f) Shot.Gia.Add(new[] { K.Left, K.Down, K.Up, K.Right }[Lay<int>(x, "lane")]);
            }
            else if (m is StreetSell)
            {
                bool don = Lay<bool>(m, "packed"); float cx = Lay<float>(m, "copX"); bool tuan = Lay<bool>(m, "copWalking"), nguy = Lay<float>(m, "warnT") > 0 && Lay<float>(m, "warnT") < .8f || tuan && cx < 340; // nghe loa thì dọn, đi qua thì bày lại
                if (don != nguy) { m.Key(-1); return; }
                if (don) return; var q0 = ((Array)Truong(m, "queue").GetValue(m)).GetValue(0);
                if (Lay<bool>(m, "charging")) { if (Lay<float>(m, "charge") < .6f) Shot.Gia.Add(K.Brake); } else if (Lay<float>(m, "voice") > 40 && k % 40 == 0) { m.Key(-2); Shot.Gia.Add(K.Brake); }
                if (q0 != null && k % 35 == 0) m.Key(Lay<int>(q0, "want") - 1);
            }
            else if (m is Persuade) // đổi qua đổi lại hai cách hợp tính nhất
            {
                if (k < 60 || Lay<bool>(m, "finished") || Lay<float>(m, "reactT") > 0) return; var g = Lay<int[]>(Truong(m, "who").GetValue(m), "gain"); int nay = Lay<int>(m, "last"), a = -1; for (int i = 0; i < 4; i++) if (i != nay && (a < 0 || g[i] > g[a])) a = i; m.Key(a);
            }
        }
    }
}
#endif
