#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự kiểm tra bản 2.1 đợt 5: Bãi Sông Lau dựng lại, các map được tô điểm thêm (gọi từ Shot.cs: -shot selftest6, selftest6-song, selftest6-map). Kết quả ở log, dòng "TEST".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Test24
    {
        static int bad, all;
        internal static void Ok(string n, bool b, string more = "") { all++; if (!b) bad++; Debug.Log("TEST " + (b ? "dat " : "HONG ") + n + (b ? "" : " " + more)); }
        internal static void Clear(Game g) { g.ui.modal = null; g.ui.minigame = null; }
        internal static void Hour(float h) { RealTime.offsetH += RealTime.MinutesUntil(h) / 60.0 + .02; }
        internal static void Wet(Game g, bool on) { g.weather.planned = on; g.weather.storm = false; g.weather.startH = 0; g.weather.endH = on ? 29 : 0; g.weather.rain = on ? .8f : 0; }

        public static void Go(Game g, string part = "")
        {
            bad = all = 0; Shot.At(g, 10f);
            void Part(string id, string n, Action a) { if (part != "" && part != id) return; try { a(); } catch (Exception e) { Ok(n + ": loi " + e, false); } }
            Part("song", "Bai Song Lau", () => RiverScene.SelfTest(g));
            Part("map", "canh vat cac map", () => Map(g));
            Debug.Log("TEST XONG 2.1e " + part + " hong=" + bad + " tong=" + all);
        }

        // ---------- các map thành phố: thêm cảnh vật mà đường, nhà, cửa, chỗ bấm được vẫn y như cũ ----------
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        static List<string> Print(World w)
        {
            var o = new List<string>(); string F(float v) => v.ToString("0.#", Inv);
            foreach (var l in w.lots) o.Add("nha " + F(l.left) + " " + F(l.w) + " " + F(l.bottom) + " " + l.place + " " + F(l.door.x) + "," + F(l.door.y));
            foreach (var s in Food.stops) o.Add("cho " + s.kind + ":" + s.id + " " + F(s.pos.x) + "," + F(s.pos.y));
            foreach (var c in w.carts) o.Add("xe " + c.name + " " + F(c.pos.x) + "," + F(c.pos.y));
            var sb = new System.Text.StringBuilder(); foreach (var v in w.grid) sb.Append(v == World.B ? World.YD : v); o.Add("luoi " + sb); return o;
        }
        /// <summary>đi bộ từ mặt đường: tới được những chỗ nào trong danh sách</summary>
        static List<string> Far(World w, List<(string n, Vector2 at)> want)
        {
            const int S = 8; int nx = World.WPX / S, ny = World.HPX / S; var seen = new bool[nx * ny]; var q = new Queue<int>(); int st = 4 + 4 * nx; seen[st] = true; q.Enqueue(st);
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % nx, y = i / nx;
                for (int d = 0; d < 4; d++) { int a = x + (d == 0 ? 1 : d == 1 ? -1 : 0), b = y + (d == 2 ? 1 : d == 3 ? -1 : 0); if (a < 0 || b < 0 || a >= nx || b >= ny || seen[b * nx + a]) continue; seen[b * nx + a] = false; if (w.HitsAt(a * S + 4, b * S + 4, 4)) continue; seen[b * nx + a] = true; q.Enqueue(b * nx + a); }
            }
            var o = new List<string>();
            foreach (var (n, at) in want) { bool ok = false; int cx = (int)at.x / S, cy = (int)at.y / S; for (int j = -2; j <= 2 && !ok; j++) for (int i = -2; i <= 2 && !ok; i++) { int a = cx + i, b = cy + j; if (a >= 0 && b >= 0 && a < nx && b < ny && seen[b * nx + a] && new Vector2(a * S + 4 - at.x, b * S + 4 - at.y).magnitude < 15) ok = true; } if (!ok) o.Add(n + "(" + (int)at.x + "," + (int)at.y + ")"); }
            return o;
        }
        static List<(string, Vector2)> Want(World w)
        {
            var o = new List<(string, Vector2)>(); foreach (var s in Food.stops) o.Add((s.kind + ":" + s.id, s.pos)); foreach (var l in w.lots) o.Add(("cua " + l.shell, l.door)); return o;
        }
        static void Map(Game g)
        {
            if (g.home != null) g.LeaveHome(); Clear(g); Wet(g, false); Hour(10); var sw = new System.Diagnostics.Stopwatch();
            for (int k = 0; k < Maps.All.Length; k++)
            {
                string id = Maps.All[k].id;
                Canh.Off = true; g.SwitchMap(k, 1); Clear(g); sw.Restart(); g.SwitchMap(k, 1); long t0 = sw.ElapsedMilliseconds; Clear(g); var a = Print(g.world); var fa = Far(g.world, Want(g.world)); int nA = g.world.solids.Count;
                Canh.Off = false; sw.Restart(); g.SwitchMap(k, 1); long t1 = sw.ElapsedMilliseconds; Clear(g); var w = g.world; if (w.canh == null) { Ok(id + ": co canh vat", false); continue; }
                Ok(id + ": co canh vat", w.canh.Count > 20, w.canh.Count + ""); var b = Print(w); string x = a.Count != b.Count ? a.Count + "/" + b.Count + " " : ""; for (int i = 0; i < a.Count && i < b.Count; i++) if (a[i] != b[i]) x += (a[i].Length > 90 ? a[i].Substring(0, 60) : a[i] + " > " + b[i]) + " | ";
                Ok(id + ": duong, nha, cua, cho bam y cu", x == "", x);
                var fb = Far(w, Want(w)); fb.RemoveAll(s => fa.Contains(s)); Ok(id + ": di bo toi duoc het", fb.Count == 0, string.Join(" ", fb));
                x = ""; bool alley = !w.map.town && !w.map.Remote;
                for (int i = nA; i < w.solids.Count; i++)
                {
                    var r = w.solids[i]; for (float py = r.yMin; py <= r.yMax; py += Mathf.Max(1, r.height / 4)) for (float px = r.xMin; px <= r.xMax; px += Mathf.Max(1, r.width / 4)) { byte v = w.TileAt(px, py); if (v == World.RD || v == World.SW || alley && v == World.AL) { x += r + "@" + v + " "; py = 99999; break; } }
                }
                Ok(id + ": do dac khong lan ra duong, via he, hem", x == "", x);
                sw.Restart(); for (int i = 0; i < 300; i++) w.canh.Tick(.016f); double ms = sw.Elapsed.TotalMilliseconds / 300; Ok(id + ": nhe may", ms < 1.2, ms.ToString("0.00", Inv) + " ms");
                Hour(20); w.canh.Tick(1); int nl = w.canh.Lights.Count; double lms = 0; int most = 0;
                {
                    Vector2 best = Vector2.zero; for (float cy = 180; cy < World.HPX; cy += 90) for (float cx = 320; cx < World.WPX; cx += 160) { int n = 0; foreach (var l in w.canh.Lights) if (Mathf.Abs(l.x - cx) < 320 + l.z && Mathf.Abs(l.y - cy) < 180 + l.z) n++; if (n > most) { most = n; best = new Vector2(cx, cy); } }
                    var c = new Canvas32(640, 360); for (int i = 0; i < 40; i++) { c.NightOverlay(.55f, 320, 180, 60); sw.Restart(); foreach (var l in w.canh.Lights) if (Mathf.Abs(l.x - best.x) < 320 + l.z && Mathf.Abs(l.y - best.y) < 180 + l.z) c.NightLight(.55f, l.x - best.x + 320, l.y - best.y + 180, l.z); lms += sw.Elapsed.TotalMilliseconds / 40; }
                }
                Hour(10); w.canh.Tick(1); Ok(id + ": dem co den, ngay thi tat", nl > 8 && (w.map.haunt || w.canh.Lights.Count == 0), nl + "/" + w.canh.Lights.Count);
                Debug.Log("TEST do " + id + ": dung map " + t0 + " > " + t1 + " ms, moi khung " + ms.ToString("0.000", Inv) + " ms, vat chan " + nA + " > " + w.solids.Count + ", den " + nl + " (mot khung " + most + " ngon, " + lms.ToString("0.00", Inv) + " ms), hinh dong " + w.canh.Count);
            }
            g.SwitchMap(0, 1);
        }
    }

    public partial class RiverScene
    {
        internal static void SelfTest(Game g)
        {
            void Ok(string n, bool b, string more = "") => Test24.Ok(n, b, more); void Clear() => Test24.Clear(g);
            if (g.home != null) g.LeaveHome(); Clear(); Life.Import(null); Bag.Reset(); SongLau.Reset(); g.day = 20; g.money = 5000000; Test24.Wet(g, false); Test24.Hour(8);
            var ly = Lay; Ok("ban gio that dung map moi", New && ly.beds.Count == 48 && ly.trees.Count == 4 && ly.traps.Count == 5, ly.one + " " + ly.beds.Count + " " + ly.trees.Count + " " + ly.traps.Count);
            // bản lưu cũ: mảng ngắn hơn, phế liệu nằm theo toạ độ map cũ
            SongLau.bedDay = new[] { 20, 19, 3 }; SongLau.treeDay = new[] { 20 }; SongLau.trapDay = new[] { 19, -1 }; SongLau.trap = 1; SongLau.rod = 1; SongLau.lootClock = g.day * 24 + g.Hour;
            for (int i = 0; i < 14; i++) SongLau.loot.Add(new SongLau.Loot { id = i == 3 ? "tien" : "ve-chai", money = i == 3 ? 20000 : 0, x = 1540 - i * 105, y = 60 + i * 74 });
            g.river = new RiverScene(g); var s = g.river; Ok("ban luu cu: du o, o cu giu ngay hai", SongLau.bedDay.Length == 48 && SongLau.bedDay[1] == 19 && SongLau.bedDay[47] == -99 && SongLau.trapDay.Length == 5);
            bool To(Vector2 p) { var r = s.Route(new Vector2(ly.spawn.x, ly.spawn.y), p); return r != null && Vector2.Distance(r[r.Count - 1], p) < 15; }
            string x = ""; foreach (var l in SongLau.loot) if (!s.Free(l.x, l.y) || !To(new Vector2(l.x, l.y))) x += l.x + "," + l.y + " "; Ok("phe lieu cu doi ve cho nhat duoc", x == "" && SongLau.loot.Count == 14, x);
            x = ""; foreach (var t in s.things) if (t.stand.x > 0 && !To(t.stand)) x += t.name + "(" + t.stand + ") "; Ok("mon nao tren bai cung di toi duoc", x == "", x);
            x = ""; foreach (var se in s.seats) if (!To(se.stand)) x += se.stand + " "; Ok("cho ngoi toi duoc", x == "", x);
            x = ""; foreach (var t in s.things) if (string.IsNullOrEmpty(t.verb)) x += t.name + " "; Ok("mon nao cung co chu tren nut", x == "", x);
            // chạm để đi: đường nào cũng không cắt qua nước, nhà
            x = ""; var rnd = new System.Random(5); for (int k = 0; k < 60; k++)
            {
                var a = new Vector2(ly.spawn.x, ly.spawn.y); var b = new Vector2(rnd.Next(20, ly.w - 20), rnd.Next(20, ly.h - 20)); var r = s.Route(a, b); if (r == null) continue; var at = a;
                foreach (var q in r) { if (!s.Line21(at, q)) x += at + ">" + q + " "; at = q; }
            }
            Ok("cham de di khong cat qua nuoc", x == "", x.Length > 200 ? x.Substring(0, 200) : x);
            // hái, thả lờ
            int crop = Bag.Find(SongLau.Crop(5)); int n0 = Bag.n[crop]; s.Harvest(5); Ok("hai mot o duoc mot phan", Bag.n[crop] == n0 + 1 && !SongLau.BedRipe(g, 5)); s.Harvest(5); Ok("hai roi thi phai cho", Bag.n[crop] == n0 + 1);
            s.Trap(0); Ok("keo lo hom truoc", SongLau.trapDay[0] == -1 && Bag.n[Bag.Find("tom")] + Bag.n[Bag.Find("cua")] > 0); s.Trap(0); Ok("tha lo lai", SongLau.trapDay[0] == g.day); s.Sign(); Ok("bang vuon chung mo duoc", g.ui.modal != null && g.ui.modal.table.Count == 3); Clear();
            // Chú Tư: đúng chỗ theo giờ, đi bộ tới nơi, mời cá một lần mỗi ngày
            foreach (var (h, w) in new[] { (6f, Tu.Pier), (12f, Tu.Porch), (16f, Tu.Pier), (20f, Tu.Fire), (23.5f, Tu.Home), (3f, Tu.Home) }) { Test24.Hour(h); Ok("chu Tu luc " + h + "h", TuWant(g) == w, TuWant(g) + ""); }
            Test24.Hour(8); s.TuPut(Tu.Pier); foreach (var (h, w) in new[] { (12f, Tu.Porch), (20f, Tu.Fire), (6f, Tu.Pier) })
            {
                Test24.Hour(h); g.weather.rain = 0; if (w == Tu.Pier) s.TuPut(Tu.Porch); int k = 0; x = ""; for (; k < 1600 && (s.tuWalk || s.tuNow != w); k++) { s.TuTick(.05f); if (k > 15 && s.tuWalk && !s.Free(s.tuX, s.tuY) && !s.Free(s.tuX - 3, s.tuY) && !s.Free(s.tuX + 3, s.tuY) && !s.Free(s.tuX, s.tuY - 3) && !s.Free(s.tuX, s.tuY + 3)) /* sượt góc 1-2 điểm thì không sao */ x = s.tuX + "," + s.tuY; }
                Ok("chu Tu di bo toi cho " + w, s.tuNow == w && !s.tuWalk && k > 20 && x == "", k + " " + s.tuNow + " " + x);
            }
            Test24.Hour(20); s.TuPut(Tu.Fire); s.TuTick(0); Needs.full = 40; s.TalkTu(); Ok("lan dau gap thi chao", g.ui.modal != null && Life.N("tu_song") == 1 && s.seat == 1); Clear(); int soul = Life.N("soul"); s.TalkTu(); var m = g.ui.modal; bool ate = Life.Today("tu-ca"); Clear(); m?.cb?.Invoke(0);
            Ok("bep lua: moi an ca", ate && Needs.full >= 69, Needs.full + ""); Clear(); float f0 = Needs.full; for (int i = 0; i < 6; i++) { s.TalkTu(); Ok("noi tiep " + i + " khong duoc cho an nua", g.ui.modal != null && g.ui.modal.buttons.Count >= 2 && Needs.full <= f0); Clear(); }
            int gp = Life.N("gp:rau"); Ok("moi ngay than them mot chut thoi", gp == 1, gp + "");
            s.seat = -1; Test24.Wet(g, true); Ok("mua thi chu ve nha", TuWant(g) == Tu.Home); s.TuPut(Tu.Home); s.TuTick(0); s.Door(); Ok("go cua luc mua, quen roi thi chu keu vo nha", g.ui.minigame is NhaScene && g.ui.modal == null); g.ui.minigame = null; Clear(); Test24.Wet(g, false);
            Test24.Hour(9); s.TuPut(Tu.Pier); for (int i = 0; i < 2; i++) { s.SitAt(i); Ok("ngoi cho " + i, s.seat == i); for (int k = 0; k < 60; k++) s.SitTick(1); } s.seat = -1; s.Pat(); Ok("vuot trau", s.calm != null);
            // để chạy một lúc ở đủ giờ, đủ thời tiết
            foreach (float h in new[] { 4.5f, 5.4f, 8f, 10.4f, 13.9f, 17.4f, 18.5f, 21f, 23f, 1f }) foreach (bool wet in new[] { false, true })
            {
                Test24.Hour(h); Test24.Wet(g, wet); s.x = ly.spawn.x; s.y = ly.spawn.y + 60; for (int k = 0; k < 500; k++) { s.Update(.05f); if (g.river != s) break; if (k % 25 == 0) { s.Cam(); s.Draw(g.ui); } }
                foreach (var b in s.beasts) if (b.kind != 3 && !s.Free(b.x, b.y)) x += h + ":" + b.kind + " ";
            }
            Ok("chay du gio, du mua nang khong loi", g.river == s && x == "", x); Test24.Wet(g, false);
            // chữ vừa khung
            var u = g.ui; x = ""; int L(string t, int w) => u.F10.Wrap(t, w).Count; void Fit(string t, int w, int max) { if (L(t, w) > max) x += t + " | "; }
            foreach (var l in new[] { _Pier.V, _Porch.V, _Fire.V, _Share.V }) foreach (var t in l) { Fit(t, 178, 4); Fit(t, 330, 3); } foreach (var l in _Calm.V) foreach (var t in l) Fit(t, 300, 2); foreach (var (a, b) in _Boat.V) { Fit(a, 178, 3); Fit(b, 178, 3); } Ok("cau noi vua bong bong", x == "", x);
            // thời gian vẽ
            float Ms(Action draw, int n) { draw(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < n; i++) draw(); return (float)w.Elapsed.TotalMilliseconds / n; }
            s.x = 700; s.y = 900; s.Cam(); Test24.Hour(10); float day = Ms(() => s.Draw(u), 40); Test24.Hour(20); float dem = Ms(() => s.Draw(u), 40); Test24.Hour(10); g.LeaveRiver(); g.EnterHome(); Clear(); float room = Ms(() => g.home.Draw(u), 40); g.LeaveHome(); Clear();
            Debug.Log("TEST mili giay moi khung: bai song ngay " + day + ", dem " + dem + ", phong " + room); Ok("bai song ve khong qua nang", day < 14 && dem < 18, day + " " + dem);
            Ok("roi bai thi ve duoc pho", g.river == null);
        }
    }
}
#endif
