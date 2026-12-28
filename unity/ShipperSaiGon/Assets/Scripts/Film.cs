#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Chế độ quay phim để làm trailer: AnhShipper.exe -film <cảnh> <tiền tố file ra> <số giây> [-ffmpeg <đường dẫn>] [-seed n] [-lang en|vi]
// Game chạy theo nhịp cố định 60 khung/giây (máy chậm cũng không giật), xe tự lái theo kịch bản, mỗi khung đẩy thẳng vào ffmpeg.
// Ra <tiền tố>.mkv (hình) và <tiền tố>.txt (nhật ký âm thanh: thời điểm, tên tiếng, âm lượng, cao độ) để ghép tiếng sau.
// "-film wav <thư mục> 0": xuất các tiếng của Sfx ra file wav. Dựng phim: tools/trailer/make_trailer.py
// Không đụng tới bản lưu thật (dùng chung cờ Shot.On).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Shipper
{
    public class Film : MonoBehaviour
    {
        public const int FPS = 60;
        public static bool On { get; private set; }
        public static bool clean; // giấu HUD, chỉ chừa bong bóng thoại
        static string scene, prefix, ffmpeg = "ffmpeg";
        static float length;
        static int seed = 1, frame;
        static float pre = 1;         // giây chạy nháp trước khi bắt đầu ghi
        static Action<float> act;     // kịch bản từng khung; t < 0 là lúc chạy nháp
        static readonly HashSet<K> held = new HashSet<K>(), last = new HashSet<K>();
        static readonly StringBuilder log = new StringBuilder();

        public static float Dt => On ? 1f / FPS : Bot.On ? Bot.Dt : Time.unscaledDeltaTime;
        public static float Now => On ? frame / (float)FPS : Bot.On ? Bot.Now : Time.unscaledTime;
        static float T => frame / (float)FPS - pre;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-film");
            On = i >= 0 && i + 3 < a.Length;
            if (!On) return;
            scene = a[i + 1]; prefix = a[i + 2];
            length = float.Parse(a[i + 3], CultureInfo.InvariantCulture);
            int k = Array.IndexOf(a, "-ffmpeg"); if (k >= 0) ffmpeg = a[k + 1];
            k = Array.IndexOf(a, "-seed"); if (k >= 0) seed = int.Parse(a[k + 1]);
            frame = 0; clean = false; act = null; held.Clear(); last.Clear(); log.Clear();
            Time.captureFramerate = FPS; Application.runInBackground = true;
            UnityEngine.Random.InitState(seed);
        }

        // ---------- phím giả ----------
        public static bool Held(K k) => held.Contains(k);
        public static bool Down(K k) => held.Contains(k) && !last.Contains(k);
        static void Keys(params K[] ks) { foreach (var k in ks) held.Add(k); }
        static void Tap(float t, float at, K k) { if (t >= at && t < at + 1.5f / FPS) held.Add(k); }

        // ---------- âm thanh ----------
        static string N(float v) => v.ToString("0.0000", CultureInfo.InvariantCulture);
        public static void LogSound(string id, float vol, float pitch) { if (On && T >= 0) log.Append("S ").Append(N(T)).Append(' ').Append(id).Append(' ').Append(N(vol)).Append(' ').Append(N(pitch)).Append('\n'); }
        public static void LogLoop(float eng, float pitch, float rain) { if (On && T >= 0) log.Append("L ").Append(N(T)).Append(' ').Append(N(eng)).Append(' ').Append(N(pitch)).Append(' ').Append(N(rain)).Append('\n'); }

        static void Wav(string path, AudioClip c)
        {
            var d = new float[c.samples]; c.GetData(d, 0);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + d.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(c.frequency); w.Write(c.frequency * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(d.Length * 2);
                foreach (var v in d) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            }
        }

        // ---------- dựng cảnh ----------
        static void At(Game g, float hour) => g.dayT = (hour - Game.START_H) / (Game.END_H - Game.START_H) * Game.DAY_LEN;
        static void Put(Game g, float x, float y, float a, float sp = 0)
        {
            var P = g.P; P.x = x; P.y = y; P.a = a; P.sp = sp; P.vx = Mathf.Cos(a) * sp; P.vy = Mathf.Sin(a) * sp;
        }
        static T0 Get<T0>(object o, string f) => (T0)o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
        static void Set(object o, string f, object v) => o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);

        const float BP = World.BP, PI = Mathf.PI;
        static float Row(int j, bool right) => j * BP + (right ? 38 : 26);
        static float Col(int i, bool down) => i * BP + (down ? 18 : 46);

        // giữ đúng làn: lệch nhiều thì bẻ chéo một chút
        static void RideX(Game g, float y, int dir = 1)
        {
            Keys(dir > 0 ? K.Right : K.Left);
            float d = y - g.P.y; if (Mathf.Abs(d) > 5 && frame % 4 < 2) Keys(d > 0 ? K.Down : K.Up);
        }
        static void RideY(Game g, float x, int dir = 1)
        {
            Keys(dir > 0 ? K.Down : K.Up);
            float d = x - g.P.x; if (Mathf.Abs(d) > 5 && frame % 4 < 2) Keys(d > 0 ? K.Right : K.Left);
        }

        // dọn xe cùng làn phía trước (ngoài khung hình lúc bắt đầu) cho khỏi tông đuôi
        static void ClearLane(Game g)
        {
            var P = g.P; bool hz = Mathf.Abs(Mathf.Cos(P.a)) > .7f;
            foreach (var v in g.traffic.list)
            {
                var p = v.Pos;
                float al = hz ? (p.x - P.x) * Mathf.Cos(P.a) : (p.y - P.y) * Mathf.Sin(P.a), sd = hz ? p.y - P.y : p.x - P.x;
                if (Mathf.Abs(sd) < 24 && al > -60 && al < 900) { v.x += 50000; v.y += 50000; v.max = 0; } // dời hẳn ra ngoài bản đồ cả hai chiều, không thì đèn giao thông tra sai chỉ số
            }
        }
        // xe của người chơi không bao giờ đổ; xe cắt ngang phía trước tự dừng nhường
        static void Safe(Game g)
        {
            var P = g.P; P.hitCd = 9; P.fuel = 100;
            bool hz = Mathf.Abs(Mathf.Cos(P.a)) > .7f; float s = Mathf.Sign(hz ? Mathf.Cos(P.a) : Mathf.Sin(P.a));
            foreach (var v in g.traffic.list)
            {
                if ((v.dir % 2 == 0) == hz) continue;
                var p = v.Pos; var dv = Traffic.DV[v.dir];
                float al = hz ? (p.x - P.x) * s : (p.y - P.y) * s, to = hz ? (P.y - p.y) * dv.y : (P.x - p.x) * dv.x; // to: còn bao xa tới đường chạy của mình
                if (al > -20 && al < 420 && to > v.L / 2 + 22 && to < 170) v.stopT = .2f;
            }
        }

        static Order MakeOrder(Game g, Func<Order, bool> ok = null)
        {
            for (int i = 0; i < 4000; i++) { var o = g.orders.NewOffer(); if (o.story == null && (ok == null || ok(o))) return o; }
            Debug.LogWarning("Film: không tìm được đơn hợp cảnh"); return g.orders.NewOffer();
        }

        static void Fresh(Game g, float hour)
        {
            At(g, hour); g.mapTitleT = 0;
            g.weather.planned = false; g.inc.Reset();
            g.orders.offers.Clear(); Trends.hot.Clear();
        }

        static void Dress(int ao, int mu, int thung) { Town.wear[0] = ao; Town.wear[1] = mu; Town.wear[2] = thung; Town.Apply(); Game.I.P.Reskin(); }

        public static void Begin(Game g)
        {
            g.gameObject.AddComponent<Film>();
            if (scene == "wav") return;
            g.StartNew();
            g.ui.modal = null;
            Fresh(g, 10);
            g.easy = true;
            string arg = ""; int dash = scene.IndexOf('-'); string id = scene;
            if (dash > 0) { arg = scene.Substring(dash + 1); id = scene.Substring(0, dash); }
            switch (id)
            {
                case "mom": // má dặn trước khi đi
                    Prologue.Play(g, () => { });
                    { var cb = g.ui.modal.cb; g.ui.modal = null; pre = .05f; cb(0); g.ui.modal.skip = null; }
                    act = t => Tap(t, 4.2f, K.Enter);
                    break;
                case "leave": // ra khỏi phòng trọ, lên xe
                    Fresh(g, 6.3f); clean = true; pre = .6f;
                    g.EnterHome(); g.home.TestAt(336, 230);
                    float alley = -1;
                    act = t =>
                    {
                        Safe(g);
                        if (g.home != null) { if (t > .28f) Keys(K.Down); return; }
                        if (alley < 0) // hẻm trước cửa nằm ngang: tìm giữa hẻm rồi chạy dọc theo
                        {
                            float y0 = g.P.y - 40; while (y0 < g.P.y + 120 && g.world.TileAt(g.P.x, y0) != World.AL) y0 += 2;
                            float y1 = y0; while (g.world.TileAt(g.P.x, y1) == World.AL) y1 += 2;
                            alley = (y0 + y1) / 2;
                            Debug.Log("[film] nhà " + g.P.x + "," + g.P.y + " hẻm " + y0 + ".." + y1);
                        }
                        if (g.P.y < alley - 6) Keys(K.Down); else Keys(K.Right);
                    };
                    break;
                case "ride": // ride-<map>x<cột>x<hàng>x<giờ>: chạy ngang, giấu HUD
                {
                    var p = arg.Split('x');
                    int m = int.Parse(p[0]);
                    Level.lv = 40;
                    if (m != 1) g.SwitchMap(m, 1);
                    Fresh(g, float.Parse(p[3], CultureInfo.InvariantCulture)); g.fade = 0; clean = true;
                    Upgrades.lv[0] = 2; g.P.Reskin();
                    int j = int.Parse(p[2]);
                    Put(g, float.Parse(p[1], CultureInfo.InvariantCulture) * BP, Row(j, true), 0, 100);
                    ClearLane(g);
                    act = t => { Safe(g); RideX(g, Row(j, true)); };
                    break;
                }
                case "fest": // fest-<mùa 0-3>x<cột>x<hàng>x<giờ>: chạy ngang phố treo đèn
                {
                    var p = arg.Split('x');
                    Season.Trial(g, int.Parse(p[0])); g.ui.modal = null;
                    Fresh(g, float.Parse(p[3], CultureInfo.InvariantCulture)); g.fade = 0; clean = true;
                    int j = int.Parse(p[2]);
                    Put(g, float.Parse(p[1], CultureInfo.InvariantCulture) * BP, Row(j, true), 0, 100);
                    ClearLane(g);
                    act = t => { Safe(g); RideX(g, Row(j, true)); };
                    break;
                }
                case "turn": // turn-<map>x<cột>x<hàng>: chạy ngang rồi rẽ xuống
                {
                    var p = arg.Split('x'); int k = int.Parse(p[1]), j = int.Parse(p[2]);
                    clean = true; Fresh(g, 7.2f);
                    Put(g, k * BP - 250, Row(j, true), 0, 100); ClearLane(g);
                    act = t => { Safe(g); if (g.P.x < k * BP + 2) RideX(g, Row(j, true)); else RideY(g, Col(k, true)); };
                    break;
                }
                case "accept":
                    Fresh(g, 11.2f); Tutorial.Reset();
                    for (int i = 0; i < 3; i++) g.orders.offers.Add(MakeOrder(g));
                    g.orders.offerTimer = 99;
                    Put(g, 1 * BP - 60, Row(2, true), 0, 90); ClearLane(g);
                    act = t => { Safe(g); RideX(g, Row(2, true)); Tap(t, .7f, K.N1); };
                    break;
                case "deliver":
                {
                    Fresh(g, 11.6f);
                    var o = MakeOrder(g, z => z.c.door.x > 700 && z.c.door.x < World.WPX - 300 && z.c.door.y > 500 && z.c.door.y < World.HPX - 300 && Mathf.Abs(Mathf.Round((z.c.door.y - 32) / BP) * BP + 32 - z.c.door.y) < 50 && Mathf.Repeat(z.c.door.x, BP) > 130 && Mathf.Repeat(z.c.door.x, BP) < 320);
                    o.stage = Order.DELIVER; o.t = 60; o.evDone = true; g.orders.active.Add(o);
                    var d = o.c.door; float lane = Mathf.Round((d.y - 32) / BP) * BP + 32;
                    lane = Mathf.MoveTowards(d.y, lane, 24); Put(g, d.x - 175, lane, 0, 100); ClearLane(g); pre = .8f;
                    act = t =>
                    {
                        Safe(g);
                        if (g.P.x < d.x - 20) RideX(g, lane);
                        else Keys(K.Brake);
                        if (o.wait > 0) o.wait = Mathf.Max(o.wait, .6f);
                    };
                    break;
                }
                case "inc": // sự cố trên đường: inc-cattle ...
                {
                    int kind = arg == "melon" ? Incidents.MELON : arg == "cattle" ? Incidents.CATTLE : arg == "checkpoint" ? Incidents.CHECKPOINT : arg == "live" ? Incidents.LIVE : arg == "wedding" ? Incidents.WEDDING : Incidents.ROADWORK;
                    Fresh(g, 9); clean = true; pre = 2;
                    var (ci, cj) = kind == Incidents.CATTLE ? (1.5f, 1) : kind == Incidents.MELON ? (2.5f, 2) : kind == Incidents.WEDDING ? (2.5f, 4) : (1.5f, 3);
                    Put(g, ci * BP, cj * BP - 260, 0); g.SnapCamera();
                    if (!g.inc.TestStart(kind)) Debug.LogWarning("Film: không gọi được " + arg);
                    Vector2 sp = kind == Incidents.WEDDING ? new Vector2(Get<int>(g.inc, "wk") * BP + (BP + 64) / 2, Get<int>(g.inc, "wj") * BP + 32) : g.inc.ShowPos;
                    float y = Mathf.Floor(sp.y / BP) * BP + 40;
                    Put(g, sp.x - 330, y, 0, 60); ClearLane(g);
                    act = t =>
                    {
                        Safe(g);
                        if (g.P.x < sp.x - (kind == Incidents.CHECKPOINT ? 10 : 88)) RideX(g, y); else if (kind != Incidents.CHECKPOINT) Keys(K.Brake); else RideX(g, y);
                        if (kind == Incidents.CATTLE) Tap(t, .5f, K.H);
                    };
                    break;
                }
                case "storm":
                {
                    Fresh(g, 16.5f); clean = true; g.weather.ForceStorm(); g.flood.level = 1;
                    Upgrades.lv[0] = 2; g.P.Reskin();
                    Set(g.weather, "nextFlash", pre + 1.5f);
                    var z = g.flood.zones.FindAll(r => r.width > r.height && r.x > 300 && r.xMax < World.WPX - 200 && r.y > 300 && r.y < World.HPX - 300);
                    Debug.Log("[film] ngập " + z.Count); var q = z.Count > 0 ? z[0] : new Rect(800, 2 * BP, 100, 64);
                    Put(g, q.x - 280, q.y + 46, 0, 90); ClearLane(g);
                    act = t => { Safe(g); Set(g.P, "stallCd", 9f); RideX(g, q.y + 46); if (t > 0 && t < .05f) Set(g.weather, "nextFlash", 1.4f); };
                    break;
                }
                case "grandma":
                {
                    var gp = new GrandmaPhone(_ => { }); g.ui.minigame = gp; pre = .3f;
                    gp.GetType(); int said = 0;
                    act = t =>
                    {
                        if (said == 0 && t > .9f)
                        {
                            said = 1; // cố tình nói câu bà hiểu sai
                            var sh = (IList)Get<object>(gp, "shown");
                            for (int i = 0; i < sh.Count; i++) if (!Get<bool>(sh[i], "ok")) { held.Add(K.N1 + i); break; }
                        }
                    };
                    break;
                }
                case "chicken":
                {
                    var cc = new CatchChicken(_ => { }); g.ui.minigame = cc; pre = .4f;
                    Set(cc, "cx", 330f); Set(cc, "px", 210f);
                    act = t =>
                    {
                        float dx = Get<float>(cc, "cx") - Get<float>(cc, "px"), dy = Get<float>(cc, "cy") - Get<float>(cc, "py");
                        if (Mathf.Abs(dx) > 8) Keys(dx > 0 ? K.Right : K.Left);
                        if (Mathf.Abs(dy) > 8) Keys(dy > 0 ? K.Down : K.Up);
                        Tap(t, 1.05f, K.Brake);
                    };
                    break;
                }
                case "chase":
                {
                    var ce = new ChaseEscape(_ => { }); g.ui.minigame = ce; pre = 3f;
                    Set(ce, "gap", 22f);
                    act = t =>
                    {
                        if (t < 0 && Get<float>(ce, "gap") < 14) Set(ce, "gap", 18f);
                        Set(ce, "openT", 9f);
                        int ln = Get<int>(ce, "lane");
                        var bad = new float[3];
                        foreach (var o in (IList)Get<object>(ce, "obs"))
                        {
                            float oy = Get<float>(o, "y"), ox = Get<float>(o, "x"); int kd = Get<int>(o, "kind");
                            if (oy > 265 || oy < -70) continue;
                            int l = Mathf.Clamp(Mathf.RoundToInt((ox - 320) / 56f) + 1, 0, 2);
                            bad[l] += 1 + oy / 200f; if (kd == 4) bad[1] += .4f;
                        }
                        if (frame % 8 == 0 && bad[ln] > 0)
                        {
                            int best = ln; foreach (int l in new[] { ln - 1, ln + 1 }) if (l >= 0 && l < 3 && bad[l] < bad[best]) best = l;
                            if (best < ln) Keys(K.Left); else if (best > ln) Keys(K.Right);
                        }
                        if (t > .9f) Keys(K.Brake);
                    };
                    break;
                }
                case "sell":
                {
                    var ss = new StreetSell(_ => { }); g.ui.minigame = ss; pre = 4.2f;
                    act = t =>
                    {
                        if (t > -2.8f && t < -2.2f) Keys(K.Brake);
                        if (t > .7f && t < 1.3f) Keys(K.Brake);
                        var q = (Array)Get<object>(ss, "queue"); var p0 = q.GetValue(0);
                        if (p0 != null && t > .2f) Tap(t, .25f, K.N1 + (Get<int>(p0, "want") - 1));
                    };
                    break;
                }
                case "stairs":
                {
                    var sc = new StairClimb(_ => { }); g.ui.minigame = sc; pre = 2.5f;
                    act = t =>
                    {
                        if (frame % 10 != 0) return;
                        bool bl = (bool)sc.GetType().GetProperty("Blocked", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sc);
                        if (bl) Keys(K.Brake); else Keys(Get<int>(sc, "lastFoot") == 0 ? K.Right : K.Left);
                    };
                    break;
                }
                case "cook":
                {
                    Fresh(g, 18.5f); pre = .3f;
                    foreach (var (bi, n) in new[] { ("thit-heo", 2), ("trung", 2), ("nuoc-mam", 5), ("duong", 4), ("rau-muong", 1), ("toi", 5), ("gao", 1), ("ca-chua", 1) }) Bag.n[Bag.Find(bi)] = n;
                    foreach (var r in new[] { "com-trang", "trung-chien", "rau-muong-xao", "thit-kho" }) Kitchen.known.Add(r);
                    g.EnterHome(); g.fade = 0;
                    var cs = new CookScreen(g); g.ui.minigame = cs;
                    cs.Test("cook", "thit-heo", "trung", "nuoc-mam", "duong");
                    act = t =>
                    {
                        Tap(t, .3f, K.Enter);
                        if (t > .8f && Get<int>(cs, "state") == 1 && Mathf.Abs(Mathf.PingPong(Get<float>(cs, "flameT") * 1.6f, 1) - .5f) < .03f) Keys(K.Brake);
                    };
                    break;
                }
                case "fish":
                {
                    Fresh(g, 16.8f); pre = .5f;
                    var ly = RiverScene.Lay; SongLau.Fit(ly.beds.Count, ly.trees.Count, ly.traps.Count);
                    SongLau.rod = 1; Dress(1, 4, 0);
                    g.EnterRiver(); g.river.TestBite(); g.fade = 0;
                    act = t => Tap(t, .9f, K.Brake);
                    break;
                }
                case "title":
                    g.atTitle = true; g.ui.minigame = new TitleScreen(g); pre = .1f;
                    break;
                default: Debug.LogWarning("Film: không có cảnh " + scene); break;
            }
        }

        // gọi đầu mỗi Update của Game
        public static void Step(Game g)
        {
            last.Clear(); foreach (var k in held) last.Add(k);
            held.Clear();
            act?.Invoke(T);
            if (clean) { g.ui.ClearToasts(); }
        }

        // ---------- ghi hình ----------
        IEnumerator Start()
        {
            if (scene == "wav")
            {
                Directory.CreateDirectory(prefix);
                foreach (var kv in Sfx.All) Wav(Path.Combine(prefix, kv.Key + ".wav"), kv.Value);
                Application.Quit(); yield break;
            }
            Process ff = null; byte[] row = null;
            var eof = new WaitForEndOfFrame();
            int total = Mathf.RoundToInt(length * FPS), done = 0;
            while (done < total)
            {
                yield return eof;
                bool rec = T >= 0;
                if (rec)
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    if (ff == null)
                    {
                        string fmt = tex.format == TextureFormat.RGB24 ? "rgb24" : tex.format == TextureFormat.ARGB32 ? "argb" : tex.format == TextureFormat.BGRA32 ? "bgra" : "rgba";
                        Debug.Log("Film: " + tex.width + "x" + tex.height + " " + tex.format);
                        ff = Process.Start(new ProcessStartInfo(ffmpeg, "-y -loglevel error -f rawvideo -pix_fmt " + fmt + " -s " + tex.width + "x" + tex.height + " -r " + FPS
                            + " -i - -vf vflip -c:v libx264rgb -preset ultrafast -crf 6 \"" + prefix + ".mkv\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
                    }
                    var raw = tex.GetRawTextureData<byte>();
                    if (row == null || row.Length != raw.Length) row = new byte[raw.Length];
                    raw.CopyTo(row);
                    ff.StandardInput.BaseStream.Write(row, 0, row.Length);
                    Destroy(tex); done++;
                }
                frame++;
            }
            ff.StandardInput.Close(); ff.WaitForExit(60000);
            File.WriteAllText(prefix + ".txt", log.ToString());
            Application.Quit();
        }
    }
}

#endif
