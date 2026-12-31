// Bản 1.7b (PLAN_1.7.md): map 7 Hồ Trăng Rằm. Bãi cắm trại bên hồ trong rừng thông, KHÔNG mở thường ngày:
// chỉ có tàu đêm lên vào đêm rằm (ngày 7, 14, 21… giống trăng tròn trên Đồi Sương Mù) và suốt mùa Trung Thu.
// Lên đây để dạo, ngồi quanh lửa trại, thả đèn trời, ngắm trăng qua ống nhòm. Không có đơn.
//   - Công viên là bãi trại: cái hồ có cầu ván (art/src/make_lz_lake7.py), lửa trại, ghế gỗ, túi ngủ, lều.
//   - Lửa trại: sưởi, nướng kẹo dẻo, nghe kể chuyện, hát (Ma Mỡ theo xuống thì hát chung).
//   - Chú Năm Lều (trưởng trại): kể chuyện cái hồ, nhờ nhặt củi.
//   - Sạp Đèn Trời: mua đèn, chọn điều ước, thả lên trời (đèn bay lên thật, đèn người khác thả cũng bay quanh).
//   - Thuyền chèo buộc ở cầu ván: thuê 20k, tự chèo bằng phím mũi tên, vớt đồ trôi (chai có thư, xô cá, nhẫn...).
//   - Rước đèn 19h30–21h30: ông trống dẫn đầu, tụi nhỏ cầm đèn (đêm rằm có thêm ma nhỏ) đi vòng nửa dưới bãi trại.
//     Đi theo đoàn đủ lâu thì được thưởng (mỗi ngày một lần).
//   - Ống nhòm cuối cầu ván: ngắm trăng thấy chị Hằng, chú Cuội làm trò; gom đủ 8 cảnh thì có thưởng.
// Hình: art/src/make_lz_map7.py + make_lz_lake7.py (toàn LimeZu). Số đếm lưu qua Life.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class HoTrang
    {
        public const string MAP = "ho_trang_ram";
        public static bool Here => Maps.Cur.camp;
        /// <summary>bản giờ thật, đợt cắm trại cuối hè (Le.cs, LeKhu.cs): hồ mở cả tuần, ngày đêm gì cũng có tàu, cấp nào cũng lên được</summary>
        public static bool Trai => RealTime.On && Season.Now == Le.TRAI;
        // tàu lên hồ: đêm rằm hoặc mùa Trung Thu, từ 17h (ngắm hoàng hôn trên hồ)
        public static bool Open(Game g) => g != null && (DoiMa.FullMoon(g) || Season.Now == Season.TT && Season.Main || Trai);
        public static bool Train(Game g) => Open(g) && (g.Hour >= 17 || Trai);

        class Npc { public string id; public SpriteRenderer sr; public Sprite[] fr; public Vector2 pos; public float ph, talkT; }
        class Lantern { public SpriteRenderer sr; public Vector2 pos; public float age, life, sway, vy; }
        static readonly List<Npc> npcs = new List<Npc>();
        static readonly List<Lantern> lanterns = new List<Lantern>();
        static readonly List<Vector3> glow = new List<Vector3>();
        static readonly List<Vector2> launch = new List<Vector2>(); // chỗ người cắm trại thả đèn
        static Vector2 fire, chief, scope, dock, pierStand;
        public static Vector2 lake0; // góc hồ, Fishing.cs dùng để đặt chỗ câu đầu cầu ván
        // thuyền: buộc ở cầu ván, lên thuyền thì M7 lái, người đứng yên trên thuyền (Player.boat)
        public static bool boating;
        public static bool campWake; // ngủ lều qua đêm: Game.NextDay không đưa về phòng trọ
        static SpriteRenderer boatSr, oarSr; static Sprite[] oarFr; // mái chèo: chỉ bản giờ thật
        static Sprite[] boatL, boatR;
        static Vector2 boatPos, boatV;
        static bool boatLeft = true;
        class Floater { public string kind; public SpriteRenderer sr; public Vector2 pos; public Stop stop; public float ph; }
        static readonly List<Floater> floaters = new List<Floater>();
        static Stop dockStop;
        // rước đèn
        class Marcher { public string kind; public SpriteRenderer sr, lamp; public Sprite[][] walk; public float s; public int light = -1; }
        static readonly List<Marcher> parade = new List<Marcher>();
        static readonly List<Vector2> route = new List<Vector2>();
        static float routeLen, paradeS, joinT, singT;
        static bool built;
        static Sprite[] lanternFr;
        static float ambT = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { npcs.Clear(); lanterns.Clear(); glow.Clear(); launch.Clear(); floaters.Clear(); parade.Clear(); route.Clear(); built = false; ambT = 3; boating = false; boatSr = null; dockStop = null; lake0 = Vector2.zero; }

        static void Put(World w, string name, float x, float y, bool flip = false)
        {
            string p = "props/m7/" + name;
            if (!Art.Has(p)) return;
            var sr = Art.SR(name, Art.Spr(p, Art.Bottom), x, y, Art.Sort(y), w.root);
            sr.flipX = flip;
        }

        // hàng nước trong ảnh hồ (14 x 7 ô; '~' = nước, xe không chạy vào). Khớp với art/final/props/m7-lake.json
        static readonly string[] Water = { "...~~~~~~~~...", ".~~~~~~~~~~~~.", ".~~~~~~~~~~~~.", "~~~~~~..~~~~~~", ".~~~~~..~~~~~.", "..~~~~..~~~~..", ".....~..~....." };

        // ---------- bãi trại (World.BuildProps gọi thay cho cây công viên) ----------
        public static void Campsite(World w, Block b)
        {
            glow.Clear(); launch.Clear();
            const int T = World.T;
            // hồ: góc trên trái ở ô (2, 1) của khối, đáy chạm lối đi ngang (ô 8); cầu ván nối lối đi dọc (ô 8..9)
            float lx0 = (b.ox + 2) * T, ly0 = (b.oy + 1) * T;
            if (Art.Has("props/m7-lake"))
            {
                Art.SR("Lake", Art.Spr("props/m7-lake", Art.Bottom), lx0 + 112, ly0 + 112, -29990, w.root);
                for (int r = 0; r < Water.Length; r++)
                    for (int c = 0; c < Water[r].Length; c++)
                    {
                        if (Water[r][c] != '~') continue;
                        int c1 = c; while (c1 + 1 < Water[r].Length && Water[r][c1 + 1] == '~') c1++;
                        w.solids.Add(new Rect(lx0 + c * T + 3, ly0 + r * T + 3, (c1 - c + 1) * T - 6, T - 6));
                        c = c1;
                    }
                scope = new Vector2(lx0 + 7 * T, ly0 + 3.6f * T); // cuối cầu ván
                lake0 = new Vector2(lx0, ly0);
                dock = new Vector2(lx0 + 3.9f * T, ly0 + 4.6f * T);    // chỗ buộc thuyền, sát mép trái cầu ván
                pierStand = new Vector2(lx0 + 7 * T, ly0 + 5.6f * T);   // đứng trên cầu ván để lên thuyền
                Put(w, "binoculars_1", scope.x + 10, scope.y - 2);
            }
            // lửa trại góc tây nam: ghế gỗ, túi ngủ, nồi treo
            fire = new Vector2((b.ox + 4.6f) * T, (b.oy + 13.6f) * T);
            foreach (var (dx, dy, n) in new[] { (-2.2f, -.4f, "cut_wood_bench_1"), (2.2f, -.4f, "cut_wood_bench_2"), (0f, -2f, "cut_wood_bench_1"), (-1.6f, 1.8f, "sleeping_bag_1"), (1.7f, 1.9f, "sleeping_bag_3"), (-3.4f, 1.6f, "backpack_1"), (3.2f, 1.2f, "cut_wood_1") })
                Put(w, n, fire.x + dx * T, fire.y + dy * T, dx > 0);
            Put(w, "hanging_cooking_pot_1", fire.x + 3.6f * T, fire.y - 2.4f * T);
            glow.Add(new Vector3(fire.x, fire.y - 10, 46));
            chief = new Vector2(fire.x - 2.6f * T, fire.y + .2f * T);
            launch.Add(fire + new Vector2(-30, 26)); launch.Add(fire + new Vector2(34, 24));
            // khu bàn ăn phía đông lối đi dọc, dưới lối đi ngang
            foreach (var (tx, ty, n) in new[] { (11.6f, 11.4f, "benched_table_1"), (14.6f, 11.6f, "benched_table_2"), (12.4f, 13.2f, "barbecue_1"), (16f, 13.4f, "stump_1"), (10.8f, 15.8f, "sleeping_bag_4") })
            {
                if (tx > 11 && ty > 12.9f && n != "barbecue_1") continue; // chừa góc cửa ga
                if (Trai && n == "benched_table_1") continue;             // đợt cắm trại: chỗ này kê bàn làm bảng trại (LamDo.cs)
                Put(w, n, (b.ox + tx) * T, (b.oy + ty) * T);
                if (n.StartsWith("benched")) launch.Add(new Vector2((b.ox + tx) * T, (b.oy + ty) * T + 14));
            }
            // thông quanh hồ, đá ven bờ, bảng tên bãi trại
            foreach (var (tx, ty) in new[] { (1.2f, 2.2f), (16.4f, 2.6f), (1.4f, 9.6f), (16.6f, 9.8f), (1.3f, 16.6f) })
                Art.SR("tree", Art.Spr("props/m7-tree-" + (1 + (int)(tx * 3 + ty) % 6), Art.Bottom), (b.ox + tx) * T, (b.oy + ty) * T, Art.Sort((b.oy + ty) * T), w.root);
            Put(w, "rock_1", (b.ox + 1.6f) * T, (b.oy + 7.4f) * T);
            Put(w, "rock_2", (b.ox + 16.2f) * T, (b.oy + 7.2f) * T);
            Put(w, "signboard_1", (b.ox + 9f) * T, (b.oy + 17.2f) * T); // cổng bãi trại ở đầu lối đi phía nam
            Put(w, "mushrooms_1", (b.ox + 6.2f) * T, (b.oy + 16.4f) * T);
            // đường rước đèn: lối đi ngang giữa khối -> vỉa hè phía đông -> vỉa hè phía nam -> vỉa hè phía tây, vòng lại
            route.Clear();
            foreach (var (tx, ty) in new[] { (.5f, 9.5f), (17.5f, 9.5f), (17.5f, 17.5f), (.5f, 17.5f), (.5f, 9.5f) }) route.Add(new Vector2((b.ox + tx) * T, (b.oy + ty) * T));
            routeLen = 0; for (int i = 1; i < route.Count; i++) routeLen += Vector2.Distance(route[i - 1], route[i]);
        }

        // ---------- dựng: lửa trại (động), Chú Năm Lều ----------
        public static void Build(World w)
        {
            npcs.Clear(); lanterns.Clear(); built = false;
            if (!w.map.camp || (Game.I != null && Game.I.challenge)) return;
            built = true;
            foreach (var gl in glow) Season.Lights.Add(gl);
            var ff = Art.Strip("props/m7-campfire", 16, Art.Bottom);
            if (ff.Length > 0) npcs.Add(new Npc { id = "fire", sr = Art.SR("Campfire", ff[0], fire.x, fire.y, Art.Sort(fire.y), w.root), fr = ff, pos = fire });
            var cf = Idle("ped-chunam");
            npcs.Add(new Npc { id = "chief", sr = Art.SR("ChuNam", cf[0], chief.x, chief.y, Art.Sort(chief.y), w.root), fr = cf, pos = chief, talkT = 3 });
            // đèn treo cửa nhà xe trưởng trại và sạp đèn
            foreach (var kv in w.named)
            {
                var l = kv.Value;
                Season.Lights.Add(new Vector3(l.door.x, l.bottom - 30, 34));
            }
            lanternFr = Art.Strip("props/m7-lantern", 48, Art.Center);
            boating = false; floaters.Clear(); dockStop = null; boatSr = oarSr = null;
            if (Game.I?.P != null) Game.I.P.boat = false;
            boatL = Art.Strip("props/m7-boat-left", 64, Art.Center);
            boatR = Art.Strip("props/m7-boat-right", 64, Art.Center);
            if (lake0 != Vector2.zero && boatL.Length > 0)
            {
                boatPos = dock; boatLeft = true;
                boatSr = Art.SR("Boat", boatL[0], dock.x, dock.y, Art.Sort(dock.y), w.root);
                if (RealTime.On && Art.Has("props/mai-cheo")) { oarFr = Art.Strip("props/mai-cheo", 52, Art.Bottom); oarSr = Art.SR("Oar", oarFr[0], dock.x, dock.y, 0, w.root); oarSr.enabled = false; }
            }
        }

        static Sprite[] Idle(string kind)
        {
            var l = new List<Sprite>();
            for (int i = 0; i < 6 && Art.Has("anim/" + kind + "-idle-down/f" + i); i++) l.Add(Art.Spr("anim/" + kind + "-idle-down/f" + i, Art.Bottom));
            return l.Count > 0 ? l.ToArray() : new[] { Art.Spr("people/" + kind, Art.Bottom) };
        }

        public static void AddStops()
        {
            if (!Here || !built) return;
            Food.stops.Add(new Stop { kind = "m7", id = "fire", name = Lang.T("Lửa trại"), pos = fire + new Vector2(0, 14), labelY = fire.y - 40 });
            Food.stops.Add(new Stop { kind = "m7", id = "chief", name = Lang.T("Chú Năm Lều"), pos = chief, labelY = chief.y - 44 });
            if (scope != Vector2.zero) Food.stops.Add(new Stop { kind = "m7", id = "scope", name = Lang.T("Ống nhòm ngắm trăng"), pos = scope, labelY = scope.y - 30 });
            if (boatSr != null) Food.stops.Add(new Stop { kind = "m7", id = "boat", name = Lang.T("Xuồng chèo"), pos = pierStand, labelY = pierStand.y - 34 });
        }

        public static string Verb(string id) => id == "boat" ? Lang.T("Chèo xuồng (20k)") : id == "dock" ? Lang.T("Cập bờ") : id.StartsWith("fl") ? Lang.T("Vớt lên") : id == "fire" ? Lang.T("Ngồi quanh lửa") : id == "chief" ? Lang.T("Hỏi chuyện") : Lang.T("Ngắm trăng");

        // ---------- mỗi khung ----------
        static string[] ChiefChatter => new[] { Lang.T("Lửa còn to, ngồi chơi đi con!"), Lang.T("Đèn trời mua ở sạp kia, thả lên là ước được."), Lang.T("Đừng ra mép hồ khuya quá, trơn lắm, trượt chân đó."), Lang.T("Ai rảnh lượm củi giùm chú với!") };

        public static void Update(Game g, float dt)
        {
            if (!Here || !built || g.world == null) { ClearLanterns(); return; }
            float t = Time.time;
            Boat(g, dt, t);
            Parade(g, dt, t);
            var me = new Vector2(g.P.x, g.P.y);
            foreach (var n in npcs)
            {
                if (n.sr == null) continue;
                n.sr.sprite = n.fr[(int)(t * (n.id == "fire" ? 10 : 6) + n.ph) % n.fr.Length];
                if (n.id == "chief" && (n.talkT -= dt) <= 0 && Vector2.Distance(me, n.pos) < 130)
                {
                    n.talkT = Random.Range(12f, 20f);
                    g.ui.Say(n.pos.x, n.pos.y - 40, ChiefChatter[Random.Range(0, ChiefChatter.Length)]);
                }
            }
            // người cắm trại thả đèn: tối mới thả, đêm rằm thả dày
            if (g.Hour >= 18 && launch.Count > 0 && (ambT -= dt) <= 0)
            {
                ambT = Random.Range(5f, 10f) * (DoiMa.FullMoon(g) ? .7f : 1);
                if (lanterns.Count < 7) Release(g, launch[Random.Range(0, launch.Count)], false);
            }
            for (int i = lanterns.Count - 1; i >= 0; i--)
            {
                var L = lanterns[i];
                L.age += dt;
                if (L.sr == null || L.age > L.life) { if (L.sr != null) UnityEngine.Object.Destroy(L.sr.gameObject); lanterns.RemoveAt(i); continue; }
                L.pos.y -= L.vy * dt;
                float x = L.pos.x + Mathf.Sin(L.age * .9f + L.sway) * 10;
                L.sr.transform.localPosition = Art.W(x, L.pos.y);
                L.sr.sprite = lanternFr[(int)(L.age * 6) % lanternFr.Length];
                float k = Mathf.Clamp01(L.age / .8f) * Mathf.Clamp01((L.life - L.age) / 3f);
                float s = Mathf.Lerp(1f, .55f, L.age / L.life); // bay xa thì nhỏ dần
                L.sr.transform.localScale = new Vector3(s, s, 1);
                L.sr.color = new Color(1, 1, 1, k);
            }
        }

        static void Release(Game g, Vector2 at, bool mine)
        {
            if (lanternFr == null || lanternFr.Length == 0 || g.world == null) return;
            var sr = Art.SR("SkyLantern", lanternFr[0], at.x, at.y - 20, 31000, g.world.root); // bay trên mái nhà
            lanterns.Add(new Lantern { sr = sr, pos = new Vector2(at.x, at.y - 20), life = mine ? 16 : Random.Range(11f, 15f), sway = Random.value * 6, vy = mine ? 22 : Random.Range(18f, 26f) });
        }

        static void ClearLanterns()
        {
            foreach (var L in lanterns) if (L.sr != null) UnityEngine.Object.Destroy(L.sr.gameObject);
            lanterns.Clear();
        }

        public static void Clear()
        {
            ClearLanterns();
            EndParade();
            if (boating && Game.I?.P != null) Game.I.P.boat = false;
            boating = false;
            foreach (var f in floaters) Food.stops.Remove(f.stop);
            floaters.Clear();
            if (dockStop != null) Food.stops.Remove(dockStop);
            dockStop = null;
        }

        // sáng dậy trong lều: sương trên mặt hồ, Chú Năm nấu trà
        public static void WakeUp(Game g)
        {
            g.P.x = fire.x + 30; g.P.y = fire.y + 26; g.P.a = -Mathf.PI / 2; g.P.sp = 0;
            if (!g.P.onFoot) g.P.ToggleBike();
            g.SnapCamera();
            Needs.Eat(12, 2, "am"); Life.Soul(g, 1);
            int n = Life.N("camp_nights");
            g.ui.Toast(n == 1 ? Lang.T("Sáng trên hồ: sương trắng mặt nước, chim kêu, Chú Năm rót cho ly trà nóng với trái bắp nướng. (Ấm bụng) Tàu về phố chạy cả ngày.")
                : Lang.T("Thêm một sáng thức dậy bên hồ. Trà nóng, bắp nướng, sương mù. (Ấm bụng)"));
        }

        /// <summary>bản giờ thật: ngủ lều không tua tới sáng, nên phần ăn sáng có lúc ngồi dậy, hoặc lúc mở game lại (đã về tới phòng)</summary>
        public static void RtWake(Game g)
        {
            if (!Life.Has("leu")) return;
            Life.Del("leu"); Needs.Eat(12, 2, "am"); Life.Soul(g, 1);
            g.ui.Toast(Maps.Cur.camp ? Lang.T("Ngủ một giấc dậy, Chú Năm rót cho ly trà nóng, đưa thêm trái bắp nướng. (Ấm bụng)") : Lang.T("Lúc ở trại về, Chú Năm gói cho trái bắp nướng đem theo, vẫn còn ấm. (Ấm bụng)"));
        }

        // ---------- rước đèn ----------
        public static bool ParadeTime(Game g) => g.Hour >= 19.5f && g.Hour < 21.5f;

        static Vector2 RouteAt(float s, out Vector2 dir)
        {
            s = Mathf.Repeat(s, routeLen);
            for (int i = 1; i < route.Count; i++)
            {
                float l = Vector2.Distance(route[i - 1], route[i]);
                if (s <= l) { dir = (route[i] - route[i - 1]).normalized; return Vector2.Lerp(route[i - 1], route[i], s / l); }
                s -= l;
            }
            dir = Vector2.right; return route[0];
        }

        static Sprite[][] Walk(string kind)
        {
            var r = new Sprite[3][]; // 0 lên, 1 xuống, 2 ngang
            string[] suf = { "", "-down", "-side" };
            for (int d = 0; d < 3; d++)
            {
                var l = new List<Sprite>();
                for (int i = 0; i < 4 && Art.Has("anim/" + kind + "-walk" + suf[d] + "/f" + i); i++) l.Add(Art.Spr("anim/" + kind + "-walk" + suf[d] + "/f" + i, Art.Bottom));
                r[d] = l.Count > 0 ? l.ToArray() : new[] { Art.Spr("people/" + kind, Art.Bottom) };
            }
            return r;
        }

        static void StartParade(Game g)
        {
            EndParade();
            if (route.Count < 2 || g.world == null) return;
            var kinds = new List<string> { "ped-drum", "ped-bena", "ped-pumpkin", "ped-bena", "ped-pumpkin", "ped-bena" };
            if (DoiMa.FullMoon(g)) kinds.Add("ped-ghost"); // đêm rằm: ma nhỏ trên đồi xuống rước ké
            string[] lamps = { "lantern_2", "lantern_4", "lantern_6" };
            for (int i = 0; i < kinds.Count; i++)
            {
                var m = new Marcher { kind = kinds[i], walk = Walk(kinds[i]), s = -i * 28 };
                m.sr = Art.SR("Marcher", m.walk[2][0], route[0].x, route[0].y, 0, g.world.root);
                if (i > 0)
                {
                    string lp = "props/m7/" + lamps[i % lamps.Length];
                    if (Art.Has(lp)) m.lamp = Art.SR("Lamp", Art.Spr(lp, Art.Bottom), route[0].x, route[0].y, 0, g.world.root);
                    m.light = Season.Lights.Count; Season.Lights.Add(new Vector3(route[0].x, route[0].y, 18));
                }
                parade.Add(m);
            }
            paradeS = 0; joinT = 0; singT = 2;
        }

        static void EndParade()
        {
            for (int i = parade.Count - 1; i >= 0; i--)
            {
                var m = parade[i];
                if (m.sr != null) UnityEngine.Object.Destroy(m.sr.gameObject);
                if (m.lamp != null) UnityEngine.Object.Destroy(m.lamp.gameObject);
                if (m.light >= 0 && m.light < Season.Lights.Count) Season.Lights[m.light] = Vector3.zero; // tắt (giữ chỗ để chỉ số đèn khác không lệch)
            }
            parade.Clear();
        }

        static string[] Songs => new[] { Lang.T("Tết Trung thu rước đèn đi chơi..."), Lang.T("Tùng dinh dinh, tùng dinh dinh!"), Lang.T("Em rước đèn đi khắp phố phường..."), Lang.T("Chiếc đèn ông sao sao năm cánh!"), Lang.T("Đi theo tụi em nè anh shipper!") };

        static void Parade(Game g, float dt, float t)
        {
            bool on = ParadeTime(g) && (Season.Now == Season.TT && Season.Main || DoiMa.FullMoon(g));
            if (!on) { if (parade.Count > 0) EndParade(); return; }
            if (parade.Count == 0) { StartParade(g); if (parade.Count == 0) return; }
            paradeS += dt * 20;
            var me = new Vector2(g.P.x, g.P.y);
            bool near = false;
            foreach (var m in parade)
            {
                float s = paradeS + m.s;
                if (s < 0) { m.sr.enabled = false; if (m.lamp != null) m.lamp.enabled = false; continue; }
                m.sr.enabled = true; if (m.lamp != null) m.lamp.enabled = true;
                var p = RouteAt(s, out var d);
                int dir = Mathf.Abs(d.x) > .5f ? 2 : d.y < 0 ? 0 : 1;
                var fr = m.walk[dir];
                m.sr.sprite = fr[(int)(t * 7 + 50 - m.s) % fr.Length];
                m.sr.flipX = dir == 2 && d.x < 0;
                m.sr.transform.localPosition = Art.W(p.x, p.y);
                m.sr.sortingOrder = Art.Sort(p.y);
                if (m.lamp != null)
                {
                    float hx = dir == 2 ? (d.x < 0 ? -7 : 7) : 6;
                    var lp = new Vector2(p.x + hx, p.y - 7 + Mathf.Sin(t * 5 + m.s) * 1.2f);
                    m.lamp.transform.localPosition = Art.W(lp.x, lp.y);
                    m.lamp.sortingOrder = Art.Sort(p.y) + (dir == 0 ? -1 : 1);
                    if (m.light >= 0 && m.light < Season.Lights.Count) Season.Lights[m.light] = new Vector3(lp.x, lp.y - 6, 20);
                }
                if (Vector2.Distance(me, p) < 46) near = true;
            }
            if ((singT -= dt) <= 0)
            {
                singT = Random.Range(5f, 9f);
                var who = parade[Random.Range(0, parade.Count)];
                if (who.sr.enabled) { var q = who.sr.transform.localPosition; var wp = RouteAt(paradeS + who.s, out _); g.ui.Say(wp.x, wp.y - 30, Songs[Random.Range(0, Songs.Length)]); }
            }
            if (near && !Life.Today("parade"))
            {
                joinT += dt;
                if (joinT > 20)
                {
                    Life.Mark("parade"); Needs.Buff("vui"); Life.Soul(g, 2); Life.Rep(g, 1); Life.Pay(g, 20000);
                    int n = Life.Add("parade_n");
                    g.ui.Toast(n == 1 ? Lang.T("Bạn đi rước đèn với tụi nhỏ trọn một vòng! Bé Na dúi cho 20k \"tiền lì xì Trung Thu\". (Vui vẻ, Danh tiếng +1)") : Lang.T("Thêm một đêm rước đèn với tụi nhỏ. (Vui vẻ, +20k)"));
                    Sfx.Play("win");
                }
            }
        }

        public static void TestParade(Game g)
        {
            StartParade(g); paradeS = 160;
            var p = RouteAt(paradeS - 60, out _);
            g.P.x = p.x; g.P.y = p.y + 30; g.SnapCamera();
        }

        // ---------- thuyền chèo ----------
        static bool WaterAt(float x, float y)
        {
            int c = Mathf.FloorToInt((x - lake0.x) / World.T), r = Mathf.FloorToInt((y - lake0.y) / World.T);
            if (r < 0 || r >= Water.Length || c < 0 || c >= Water[r].Length) return false;
            return Water[r][c] == '~';
        }
        // thân thuyền dài 4 ô: mũi, lái, giữa đều phải nằm trên nước
        static bool Fits(Vector2 p) => WaterAt(p.x, p.y) && WaterAt(p.x - 24, p.y) && WaterAt(p.x + 24, p.y) && WaterAt(p.x, p.y - 5) && WaterAt(p.x, p.y + 5);

        static void Boat(Game g, float dt, float t)
        {
            if (boatSr == null) return;
            if (boating)
            {
                float ix = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), iy = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
                if (g.ui.modal != null) ix = iy = 0;
                boatV += new Vector2(ix * 70, iy * 45) * dt;
                boatV *= Mathf.Exp(-dt * 1.2f); // nước cản, thả tay thì thuyền trôi chậm lại
                if (boatV.magnitude > 42) boatV = boatV.normalized * 42;
                var nx = boatPos + new Vector2(boatV.x * dt, 0);
                if (Fits(nx)) boatPos = nx; else boatV.x *= -.3f;
                var ny = boatPos + new Vector2(0, boatV.y * dt);
                if (Fits(ny)) boatPos = ny; else boatV.y *= -.3f;
                if (ix < 0) boatLeft = true; else if (ix > 0) boatLeft = false;
                g.P.x = boatPos.x; g.P.y = boatPos.y + 1; g.P.a = boatLeft ? Mathf.PI : 0;
                g.P.rowT = ix != 0 || iy != 0 || boatV.magnitude > 12 ? g.P.rowT + dt : 0;
                bool near = Vector2.Distance(boatPos, dock) < 30;
                if (near && dockStop == null) { dockStop = new Stop { kind = "m7", id = "dock", name = Lang.T("Cầu ván"), pos = boatPos, labelY = boatPos.y - 40 }; Food.stops.Add(dockStop); }
                if (!near && dockStop != null) { Food.stops.Remove(dockStop); dockStop = null; }
                if (dockStop != null) { dockStop.pos = boatPos; dockStop.labelY = boatPos.y - 40; }
            }
            var fr = boatLeft ? boatL : boatR;
            boatSr.sprite = fr[(int)(t * 5) % fr.Length];
            boatSr.transform.localPosition = Art.W(boatPos.x, boatPos.y + 6);
            boatSr.sortingOrder = Art.Sort(boatPos.y);
            if (oarSr != null && (oarSr.enabled = boating)) // tay cầm mái ở (6, -9) so với gót chân, lưỡi chèo thả ra sau lái
            {
                int k = g.P.RowK, s = boatLeft ? -1 : 1; oarSr.sprite = oarFr[k]; oarSr.flipX = boatLeft; oarSr.sortingOrder = Art.Sort(boatPos.y + 1) + 5;
                oarSr.transform.localPosition = Art.W(boatPos.x + s * (Player.Reach(k) - 31), boatPos.y + 13);
            }
            foreach (var f in floaters)
            {
                if (f.sr == null) continue;
                f.sr.transform.localPosition = Art.W(f.pos.x, f.pos.y + Mathf.Sin(t * 2 + f.ph) * 1.5f);
            }
        }

        static void Board(Game g)
        {
            if (boating) return;
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, chèo xuồng chi giờ này")); return; }
            if (g.Hour >= 23.5f) { g.ui.Toast(Lang.T("Khuya rồi, Chú Năm khóa xuồng rồi")); return; }
            if (!g.P.onFoot) { var err = g.P.ToggleBike(); if (err != null) { g.ui.Toast(err); return; } }
            if (!Life.Spend(g, 20000)) return;
            Sfx.Play("select");
            boating = true; g.P.boat = true;
            boatPos = dock; boatV = Vector2.zero; boatLeft = false;
            g.P.x = boatPos.x; g.P.y = boatPos.y + 1;
            int n = Life.Add("boat_rides");
            if (!Life.Today("boat_loot")) { Life.Mark("boat_loot"); SpawnFloaters(g); }
            g.ui.Toast(n == 1 ? Lang.T("Lên xuồng! Phím mũi tên để chèo, thấy đồ trôi thì chèo lại vớt. Về sát cầu ván để cập bờ.") : Lang.T("Chèo một vòng hồ nào"));
        }

        static void Dock(Game g)
        {
            if (!boating) return;
            boating = false; g.P.boat = false;
            if (dockStop != null) Food.stops.Remove(dockStop);
            dockStop = null;
            boatPos = dock; boatV = Vector2.zero; boatLeft = true; LeKhu.Xong(g, "xuong");
            g.P.x = pierStand.x; g.P.y = pierStand.y; g.P.a = -Mathf.PI / 2;
            g.Skip(15);
            Sfx.Play("click");
            g.ui.Toast(floaters.Count > 0 ? Lang.T("Cập bờ. Trên hồ còn ") + floaters.Count + Lang.T(" món trôi, mai lên vớt tiếp") : Lang.T("Cập bờ. Chèo xong mỏi tay mà vui."));
            foreach (var f in floaters) Food.stops.Remove(f.stop);
        }

        static readonly string[] FloatKinds = { "bottle_1", "bottle_3", "bottle_5", "floating_wood_2", "fish_bucket_1", "life_buoy_1", "floating_wood_3" };

        static void SpawnFloaters(Game g)
        {
            foreach (var f in floaters) if (f.sr != null) UnityEngine.Object.Destroy(f.sr.gameObject);
            floaters.Clear();
            var cells = new List<Vector2>();
            for (int r = 1; r < Water.Length - 1; r++)
                for (int c = 1; c < Water[r].Length - 1; c++)
                    if (Water[r][c] == '~' && Water[r - 1][c] == '~' && Water[r][c - 1] == '~' && Water[r][c + 1] == '~')
                    {
                        var p = lake0 + new Vector2((c + .5f) * World.T, (r + .5f) * World.T);
                        if (Vector2.Distance(p, dock) > 50) cells.Add(p);
                    }
            for (int i = 0; i < 3 && cells.Count > 0; i++)
            {
                var p = cells[Random.Range(0, cells.Count)];
                cells.RemoveAll(q => Vector2.Distance(q, p) < 40);
                string k = i == 0 ? (Random.value < .5f ? "bottle_1" : "bottle_5") : FloatKinds[Random.Range(0, FloatKinds.Length)];
                if (!Art.Has("props/m7/" + k)) continue;
                var sr = Art.SR("Float", Art.Spr("props/m7/" + k, Art.Center), p.x, p.y, Art.Sort(p.y) - 2, g.world.root);
                var st = new Stop { kind = "m7", id = "fl" + i, name = Lang.T("Đồ trôi"), pos = p, labelY = p.y - 22 };
                Food.stops.Add(st);
                floaters.Add(new Floater { kind = k, sr = sr, pos = p, stop = st, ph = Random.value * 6 });
            }
        }

        // thư trong chai: người cắm trại thả xuống hồ mấy rằm trước
        static readonly string[] Letters =
        {
            "\"Ai vớt được chai này thì biết: tui thương con Hạnh lớp 12A3 từ năm lớp 10. Giờ tui 35 tuổi rồi, nó có ba đứa con. Thôi kệ.\"",
            "\"Rằm tháng Tám năm nay tui sẽ bỏ thuốc lá. Ký tên: tui.\" Bên dưới có dòng mực khác: \"Rằm năm sau chắc chắn luôn.\"",
            "\"Gửi người vớt được: chúc bạn đi đường toàn đèn xanh, khách nào cũng có tiền lẻ.\" Ủa, sao họ biết bạn là shipper?",
            "Một tờ hóa đơn trà sữa, ghi tay phía sau: \"Đơn này tui bom. Xin lỗi anh shipper bữa đó, tui áy náy mấy năm nay rồi.\"",
            "\"Mẹ ơi, con đậu đại học rồi. Con thả chai này vì không biết gửi lên trời bằng cách nào.\" Bạn cuộn tờ giấy lại, thả cái chai về hồ như cũ.",
            "Bản đồ kho báu vẽ bằng bút sáp màu: dấu X nằm ngay... cái lều của Chú Năm. Phía dưới ghi: \"by bé Na, 6 tuổi\".",
        };

        static void PickUp(Game g, string id)
        {
            var f = floaters.Find(z => z.stop != null && z.stop.id == id);
            if (f == null) return;
            Food.stops.Remove(f.stop);
            if (f.sr != null) UnityEngine.Object.Destroy(f.sr.gameObject);
            floaters.Remove(f);
            Sfx.Play("coin");
            int n = Life.Add("boat_found");
            string txt;
            if (f.kind.StartsWith("bottle"))
            {
                if (Life.N("ring_found") == 0 && (Life.N("d:hap:cau_hon", -1) >= 0 || n >= 6) && Random.value < .35f)
                {
                    Life.Set("ring_found", 1); Life.Pay(g, 150000); Life.Rep(g, 2);
                    txt = Lang.T("Trong chai có... một cái nhẫn! Khắc chữ \"Mãi bên nhau, rằm tháng Tám\". Bạn đem trả cặp đôi mò nhẫn mấy năm nay. Cô gái khóc, anh chàng nhét vô tay bạn 150k: \"Tiền thưởng tìm đồ thất lạc, anh đừng từ chối!\" (+150k, Danh tiếng +2)");
                }
                else
                {
                    int i = Life.Add("letter_n") % Letters.Length;
                    Life.Soul(g, 1); Needs.Buff("vui");
                    txt = Lang.T("Chai thủy tinh, nút bần, trong có lá thư: ") + Lang.T(Letters[i]) + Lang.T(" (Vui vẻ)");
                }
            }
            else if (f.kind == "fish_bucket_1") { Life.Rep(g, 1); txt = Lang.T("Cái xô cá của ông câu đêm bị gió thổi trôi. Bạn chèo vô trả. Ông nói xô trống, ông có câu được con nào đâu, mà vẫn cảm ơn. (Danh tiếng +1)"); }
            else if (f.kind == "life_buoy_1") { Life.Soul(g, 1); txt = Lang.T("Cái phao cứu sinh của bãi trại, ai quăng chơi rồi bỏ. Bạn móc lên đem trả Chú Năm. Chú nói lâu rồi mới có người trả phao."); }
            else { Life.Pay(g, 10000); txt = Lang.T("Khúc củi thông khô cong, trôi lềnh bềnh. Vớt về đốt lửa trại, Chú Năm dúi 10k: \"Củi này cháy thơm lắm!\" (+10k)"); }
            Life.Say(g, Lang.T("Vớt đồ trên hồ"), "shipper", "", txt);
        }

        // ---------- ghé ----------
        static (string, Action) Bye => (Lang.T("Thôi, đi dạo tiếp"), null);
        const string CAMP = "Bãi trại Hồ Trăng Rằm";

        public static void Poke(Game g, string id)
        {
            Sfx.Play("select");
            if (id == "boat") { Board(g); return; }
            if (id == "dock") { Dock(g); return; }
            if (id.StartsWith("fl")) { PickUp(g, id); return; }
            if (id == "fire") Fire(g);
            else if (id == "chief") Chief(g);
            else if (id == "scope") Scope(g);
        }

        static void Fire(Game g)
        {
            bool pal = DoiMa.StreetWalk(g);
            var ch = new List<(string, Action)>
            {
                (Lang.T("Hơ tay sưởi ấm (10 phút)"), () =>
                {
                    g.Skip(10); Needs.Buff("am"); Needs.Heal(2);
                    Life.Say(g, Lang.T(CAMP), "shipper", "", Lang.T("Lửa tí tách, mặt hồ lấp lánh. Gió đêm lạnh mà ngồi đây ấm từ trong ra. (Ấm bụng, +2 sức khỏe)"));
                }),
                (Lang.T("Nướng kẹo dẻo (15k)"), () => Marshmallow(g)),
                (Lang.T("Nghe kể chuyện quanh lửa"), () =>
                {
                    if (g.Hour < 19) { g.ui.Toast(Lang.T("Trời còn sáng, tối mới có người ngồi kể chuyện")); return; }
                    g.Skip(15); LeKhu.Xong(g, "ke");
                    int i = Life.Add("camp_story") % Stories.Length;
                    Life.Say(g, Lang.T(CAMP), "chu-nam", Lang.T("Chú Năm Lều"), Lang.T(Stories[i]));
                }),
                (pal ? Lang.T("Rủ Ma Mỡ hát quanh lửa") : Lang.T("Hát một bài với cả trại"), () =>
                {
                    g.Skip(10); Needs.Buff("vui"); Life.Soul(g, 1); LeKhu.Xong(g, "hat");
                    if (!Life.Today("camp_sing")) { Life.Mark("camp_sing"); Life.Rep(g, 1); }
                    Life.Say(g, Lang.T(CAMP), pal ? "ma-mo" : "shipper", pal ? Lang.T("Ma Mỡ") : "", pal
                        ? Lang.T("Ma Mỡ bay vòng vòng quanh lửa hát \"Rước đèn tháng Tám\", lạc tông mà ai cũng vỗ tay. Có bé hỏi: \"Anh ơi, cái khăn trắng biết hát là đồ chơi gì vậy, mua ở đâu?\" (Vui vẻ)")
                        : Trai ? Lang.T("Duy đánh đàn, cả trại hát theo, tới điệp khúc thì mạnh ai nấy hát. (Vui vẻ)") : Lang.T("Ai đó ôm đàn ghi-ta, cả trại hát \"Chiếc đèn ông sao\". Bạn hát sai lời đoạn hai, không ai để ý. (Vui vẻ)"));
                }),
                Bye,
            };
            Life.Ask(g, Lang.T("Lửa trại"), "shipper", new[] { ("", g.Hour >= 19 ? Trai ? Lang.T("Cả chục người ngồi quanh đống lửa, có nồi bắp luộc, có cây đàn. Tụi nhỏ giành nhau chỗ ngồi gần nồi bắp.") : Lang.T("Cả chục người ngồi quanh đống lửa, có nồi bắp luộc, có cây đàn. Trăng treo ngay trên mặt hồ.") : Lang.T("Đống lửa mới nhóm, khói thơm mùi củi thông. Mấy nhà cắm trại đang dựng lều.")) }, ch.ToArray());
        }

        static readonly string[] Stories =
        {
            "Hồ này tên Trăng Rằm vì đêm rằm bóng trăng nằm ngay giữa hồ, sáng như cái mâm bạc. Đừng có lội xuống đó nha, sâu lắm.",
            "Hồi chú còn trẻ, có ông giao bánh trung thu chạy lạc lên đây. Khách là ai không biết, chỉ ghi địa chỉ: \"Cung Trăng, gần cây đa\". Ổng ngồi chờ tới sáng. Sáng ra hộp bánh mất tiêu, trên ghế có tiền với tờ giấy: \"Cảm ơn, ngon. Hằng.\"",
            "Bên kia hồ có con cá chép già, râu dài tới lưng. Đêm rằm nó ngoi lên nhìn trăng, ai thấy nó thì năm đó buôn bán đắt. Chú thấy nó ba lần rồi mà có giàu đâu.",
            "Ma trên Đồi Sương Mù rằm nào cũng xuống đây thả đèn. Con nít hỏi sao cái đèn này không có ai cầm, chú nói đèn tự bay. Thiệt ra là có người cầm, mà người đó không có chân.",
            "Năm ngoái có cặp đôi chèo xuồng ra giữa hồ cầu hôn. Nhẫn rớt xuống nước. Cô gái vẫn gật đầu. Giờ rằm nào hai đứa cũng lên đây mò nhẫn, mò được toàn nắp chai. Mà vẫn vui.",
            "Chú làm trưởng trại hai chục năm, rằm nào cũng đếm đèn trời. Đèn nào bay thẳng là điều ước thật lòng. Đèn nào bay vòng vòng là ước trúng số. Ông trời cũng biết hết đó con.",
        };

        static void Marshmallow(Game g)
        {
            if (!Life.Spend(g, 15000)) return;
            if (RealTime.On) { g.ui.minigame = new MarshRoast(m => Nuong(g, m)); return; } // giờ thật: tự tay hơ (MgNuong.cs)
            Life.Ask(g, Lang.T("Nướng kẹo dẻo"), "shipper", new[] { ("", Lang.T("Ghim viên kẹo dẻo vô que, chìa ra đống lửa. Nướng tới đâu?")) },
                (Lang.T("Hơ sơ sơ, còn trắng"), () => Roast(g, 0)),
                (Lang.T("Vàng ươm đều tay"), () => Roast(g, 1)),
                (Lang.T("Cháy khét kiểu dân chơi"), () => Roast(g, 2)));
        }

        // m: 1 còn trắng, 2 ngả màu, 5 vàng đều, 3 quá lửa, 4 cháy đen
        static void Nuong(Game g, int m)
        {
            g.ui.minigame = null; g.Skip(5); LeKhu.Xong(g, "keo"); if (m == 5) { Needs.Eat(6, 2, "vui"); Life.Add("roast_gold"); } else Needs.Eat(4);
            Life.Say(g, Lang.T("Nướng kẹo dẻo"), "shipper", "", m == 5 ? Lang.T("Vàng đều, cắn vô thấy giòn, bên trong dẻo kéo sợi. (Vui vẻ)") : m == 1 ? Lang.T("Mới âm ấm bên ngoài, trong ruột còn nguyên. Ăn cũng được, mà chưa thơm.")
                : m == 2 ? Lang.T("Ngoài hơi se lại, trong bắt đầu mềm. Thêm chút nữa là đẹp.") : m == 3 ? Lang.T("Hơi quá lửa, đắng nhẹ ở vỏ, bên trong thì chảy hết rồi.") : Lang.T("Cháy đen thui. Bóc lớp vỏ ra thì bên trong vẫn còn ăn được."));
        }

        static void Roast(Game g, int lv)
        {
            g.Skip(5); LeKhu.Xong(g, "keo");
            float r = Random.value;
            string s;
            if (lv == 1 && r < .6f) { Needs.Eat(6, 2, "vui"); Life.Add("roast_gold"); s = Lang.T("Vàng ươm, giòn ngoài mềm trong, kéo ra thành sợi. Mấy đứa nhỏ xin công thức. (Vui vẻ)"); }
            else if (lv == 1) { Needs.Eat(4); s = Lang.T("Đang vàng đẹp thì nó rớt vô lửa. Bạn nhìn nó cháy trong im lặng. Que trống trơn."); }
            else if (lv == 0) { Needs.Eat(4, 1); s = Lang.T("Mềm mềm, hơi lạnh ở giữa. Ăn được, nhưng Chú Năm lắc đầu: \"Nướng vậy là chưa có hồn.\""); }
            else if (r < .5f) { Needs.Eat(3, 0, "vui"); s = Lang.T("Lửa bùng một phát, viên kẹo thành cục than đen thui. Cắn vô... ngon bất ngờ! Đắng đắng ngọt ngọt. Cả trại kéo nhau nướng cháy theo. (Vui vẻ)"); }
            else { Needs.Hurt(1); s = Lang.T("Viên kẹo bốc cháy như ngọn đuốc. Bạn thổi phù phù, cả trại vỗ tay tưởng bạn diễn xiếc."); }
            Life.Say(g, Lang.T("Nướng kẹo dẻo"), "shipper", "", s);
        }

        static void Chief(Game g)
        {
            Life.Ask(g, Lang.T(CAMP), "chu-nam", new[] { (Lang.T("Chú Năm Lều"), Life.N("chief_met") == 0
                ? Lang.T("Ủa, shipper hả? Lên đây đâu có đơn. À, lên chơi! Chú là Năm Lều, coi bãi trại này. Có lửa, có đèn, có trăng. Thiếu mỗi wifi.")
                : Trai ? Lang.T("Lên chơi nữa hả con? Mấy bữa nay trại đông, có người nói chuyện chú cũng vui.") : Lang.T("Lại lên chơi hả con? Đêm nay trăng đẹp lắm.")) },
                (Lang.T("Hỏi về cái hồ"), () =>
                {
                    Life.Set("chief_met", 1);
                    Life.Say(g, Lang.T(CAMP), "chu-nam", Lang.T("Chú Năm Lều"), Trai ? Lang.T("Thường thì đêm rằm chú mới mở. Tuần này phường mượn chỗ cho tụi nhỏ cắm trại nên chú mở suốt, con rảnh thì cứ lên.") : Lang.T("Hồ này chỉ mở đêm rằm với mùa Trung Thu. Ngày thường sương từ Đồi Sương Mù tràn qua, tàu không lên được. Ra cuối cầu ván có cái ống nhòm, ngắm trăng thử coi, có khi thấy chị Hằng đang làm gì đó."));
                }),
                (Lang.T("Phụ chú lượm củi (20 phút)"), () =>
                {
                    Life.Set("chief_met", 1);
                    if (Life.Today("camp_wood")) { g.ui.Toast(Lang.T("Hôm nay lượm rồi, đủ đốt tới sáng")); return; }
                    Life.Mark("camp_wood"); LeKhu.Xong(g, "cui"); g.Skip(20); Needs.Hurt(2); Life.Pay(g, 50000); Life.Soul(g, 1);
                    Life.Say(g, Lang.T(CAMP), "chu-nam", Lang.T("Chú Năm Lều"), Random.value < .35f
                        ? Lang.T("Ôm một bó củi thông về, trong đó lòi ra cái ví ai làm rớt. Trả lại cho cô bán đèn, cô nói của cô, cảm ơn rối rít. Chú Năm dúi 50k: \"Tiền công, khỏi cãi.\"")
                        : Trai ? Lang.T("Đủ củi đốt tới sáng rồi. Chú Năm nhét tờ 50k vô tay: \"Cầm uống nước đi con, mai rảnh lên chơi.\"") : Lang.T("Đủ củi đốt tới sáng rồi. Chú Năm dúi 50k: \"Tiền công, khỏi cãi. Rằm sau lên nữa nghen.\""));
                }),
                (Lang.T("Thuê lều ngủ qua đêm (60k)"), () =>
                {
                    Life.Set("chief_met", 1);
                    if (g.Hour < 20) { g.ui.Toast(Lang.T("Tám giờ tối mới nhận khách ngủ lều")); return; }
                    if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao")); return; }
                    if (!Life.Spend(g, 60000)) return;
                    if (boating) Dock(g);
                    campWake = true; Life.Add("camp_nights"); LeKhu.Xong(g, "leu");
                    g.Sleep(false, 1);
                }),
                (Lang.T("Hỏi chuyện đèn trời"), () =>
                {
                    Life.Set("chief_met", 1);
                    Life.Say(g, Lang.T(CAMP), "chu-nam", Lang.T("Chú Năm Lều"), Lang.T("Mua ở Sạp Đèn Trời, chọn một điều ước rồi thả. Đèn bay càng cao ước càng mau thành. Thả đủ năm cái, cô bán đèn có quà. Nhớ thả chỗ trống, đừng thả dưới cây thông, cháy rừng là chú đuổi đó."));
                }),
                Bye);
        }

        // ---------- ống nhòm: 8 cảnh trên cung trăng (truyện dân gian chị Hằng, chú Cuội; trò đùa tự nghĩ) ----------
        static readonly string[] Moon =
        {
            "Chú Cuội ngồi gốc cây đa, ôm điện thoại coi clip \"Cách trồng đa ra trái\".",
            "Chị Hằng đang livestream bán bánh trung thu: \"Còn ba hộp thôi nghen mọi người! Ship tận nơi... à quên, ship không lên tới.\"",
            "Thỏ Ngọc giã thuốc trong cái cối. Giã một hồi bỏ cối, lấy điện thoại ra đặt trà sữa. Ứng dụng báo: \"Ngoài vùng phục vụ\".",
            "Chú Cuội leo lên cây đa, phất tay xuống. Hình như chú đang vẫy bạn. Hình như chú đang hỏi: \"Dưới đó có Wi-Fi hông?\"",
            "Chị Hằng tập thể dục, chạy vòng quanh mặt trăng. Một vòng hết ba giây. Thỏ Ngọc ngồi bấm giờ, gật gù.",
            "Cây đa bị gió thổi nghiêng. Chú Cuội ôm gốc cây hét lớn. Hồi xưa cây bay lên trời kéo chú theo, giờ chú hết dám buông.",
            "Thỏ Ngọc cầm tấm bảng giấy, viết nguệch ngoạc: \"5 SAO CHO SHIPPER\". Ai chỉ nó viết vậy?",
            "Cả ba người trên trăng ngồi thành hàng, cầm đèn ông sao vẫy xuống hồ. Dưới hồ, mặt trăng cũng vẫy lại.",
        };

        static void Scope(Game g)
        {
            if (g.Hour < 19) { Life.Say(g, Lang.T("Ống nhòm ngắm trăng"), "shipper", "", Lang.T("Trời còn sáng, trăng mới lên lờ mờ phía chân đồi. Bảy giờ tối quay lại.")); return; }
            g.Skip(5);
            int seen = Life.N("moon_seen"), pick = -1;
            for (int i = 0; i < Moon.Length; i++) { int j = (Life.N("moon_look") + i) % Moon.Length; if ((seen & (1 << j)) == 0) { pick = j; break; } }
            Life.Add("moon_look");
            if (pick < 0) pick = Random.Range(0, Moon.Length);
            bool fresh = (seen & (1 << pick)) == 0;
            seen |= 1 << pick; Life.Set("moon_seen", seen);
            int n = 0; for (int i = 0; i < Moon.Length; i++) if ((seen & (1 << i)) != 0) n++;
            Needs.Buff("vui");
            string tail = fresh ? Lang.T(" (Nhật ký ngắm trăng ") + n + "/" + Moon.Length + ")" : "";
            Life.Say(g, Lang.T("Ống nhòm ngắm trăng"), "shipper", "", Lang.T(Moon[pick]) + tail, () =>
            {
                if (fresh && n == Moon.Length && Life.N("moon_done") == 0)
                {
                    Life.Set("moon_done", 1); Life.Pay(g, 200000); Life.Rep(g, 2); Sfx.Play("win");
                    Life.Say(g, Lang.T(CAMP), "chu-nam", Lang.T("Chú Năm Lều"), Lang.T("Coi đủ tám cảnh rồi hả? Hai chục năm chú mới thấy có năm cảnh! Con có duyên với trăng đó. Nè, 200k chú thưởng, mua bánh trung thu ăn."));
                }
            });
        }

        // ---------- toà riêng ----------
        public static readonly string[] Ids = { "trai_truong", "sap_den_troi" };
        public static string SpotVerb(string id) => id == "trai_truong" ? Lang.T("Gõ cửa nhà xe") : Lang.T("Mua đèn trời");

        public static void Enter(Game g, string id)
        {
            if (id == "sap_den_troi") LanternShop(g);
            else Life.Say(g, Lang.T("Nhà xe Trưởng Trại"), "chu-nam", Lang.T("Chú Năm Lều"), g.Hour >= 19
                ? Lang.T("Chú ra lửa trại rồi! Ra đó kiếm chú. (Tiếng vọng ra từ trong xe, là radio để mở)")
                : Lang.T("Chú đang nấu nồi bắp. Tối ra lửa trại ăn chung nghen con!"));
        }

        static string[] Wishes => new[] { Lang.T("Mai chạy đâu cũng đèn xanh"), Lang.T("Khách nào cũng cho 5 sao"), Lang.T("Cả nhà mạnh khỏe"), Lang.T("Ma Mỡ có thêm bạn"), Lang.T("Trúng số (đèn bay vòng vòng)") };

        static void LanternShop(Game g)
        {
            if (g.Hour < 17) { Life.Say(g, Lang.T("Sạp Đèn Trời"), "khach-nu", Lang.T("Cô bán đèn"), Lang.T("Chiều mới bán con ơi, giờ thả đèn ban ngày ai thấy.")); return; }
            var ch = new List<(string, Action)>();
            var ws = Wishes;
            for (int i = 0; i < ws.Length; i++)
            {
                int k = i;
                ch.Add((Lang.T("Mua đèn, ước: ") + ws[i] + " (" + Data.K(25000) + ")", () => Wish(g, k)));
            }
            if (Trai) ch.Add((Lang.T("Mua trái bắp nướng (30k)"), () => // tháng 8 chưa có bánh trung thu
            {
                if (!Life.Spend(g, 30000)) return;
                string err = Needs.Eat(25, 3, "nolau");
                if (err != null) { g.ui.Toast(err); return; }
                Life.Say(g, Lang.T("Sạp Đèn Trời"), "khach-nu", Lang.T("Cô bán đèn"), Lang.T("Bắp mới nướng quét mỡ hành nóng hổi, đứng bên hồ ăn cái vèo là hết. (No lâu)"));
            }));
            else ch.Add((Lang.T("Mua bánh trung thu (30k)"), () =>
            {
                if (!Life.Spend(g, 30000)) return;
                string err = Needs.Eat(25, 3, "nolau");
                if (err != null) { g.ui.Toast(err); return; }
                Life.Say(g, Lang.T("Sạp Đèn Trời"), "khach-nu", Lang.T("Cô bán đèn"), Lang.T("Bánh nướng nhân thập cẩm, có trứng muối. Ăn bên hồ, ngó trăng, ngon gấp đôi. (No lâu)"));
            }));
            ch.Add(Bye);
            Life.Ask(g, Lang.T("Sạp Đèn Trời"), "khach-nu", new[] { (Lang.T("Cô bán đèn"), Life.N("lantern_n") == 0
                ? Lang.T("Đèn trời đây! Giấy dó, khung tre, đèn cầy. Chọn một điều ước, cô ghi lên đèn cho. Thả đủ năm cái, cô có quà.")
                : Lang.T("Thả thêm một cái hả con? Đã thả ") + Life.N("lantern_n") + Lang.T(" cái rồi đó.")) }, ch.ToArray());
        }

        static void Wish(Game g, int k)
        {
            if (!Life.Spend(g, 25000)) return;
            Sfx.Play("coin");
            int n = Life.Add("lantern_n");
            Release(g, new Vector2(g.P.x, g.P.y), true);
            string txt;
            switch (k)
            {
                case 0: Needs.Buff("tinh"); txt = Lang.T("Đèn bay thẳng một mạch lên trời. Bạn thấy tỉnh cả người, mai chắc đường thông thoáng. (Tỉnh táo)"); break;
                case 1: Life.Rep(g, 1); txt = Lang.T("Đèn bay lên, chao một vòng như cúi chào rồi mới đi. Danh tiếng +1."); break;
                case 2: Needs.Heal(5); txt = Lang.T("Đèn bay chậm, ấm, sáng một vùng. Bạn nhắn tin hỏi thăm nhà. (+5 sức khỏe)"); break;
                case 3:
                    Life.Soul(g, 2);
                    txt = Life.N("haunt_done") > 0 ? Lang.T("Đèn vừa lên tới ngọn thông thì có hai cái bóng trắng bay theo, chơi đuổi bắt quanh đèn. Hình như điều ước linh liền.") : Lang.T("Đèn bay về phía Đồi Sương Mù. Không biết Ma Mỡ là ai, nhưng chắc nó vui.");
                    break;
                default:
                    if (Random.value < .1f) { Life.Pay(g, 100000); txt = Lang.T("Đèn bay vòng vòng ba vòng... rồi từ trên trời rớt xuống một tờ vé số trúng giải tám, được 100k. Ông trời có nghe thiệt!"); }
                    else txt = Lang.T("Đèn bay vòng vòng, vòng vòng, rồi bay mất. Cô bán đèn nói: \"Ước trúng số thì đèn nào cũng bay vậy hết á con.\"");
                    break;
            }
            Life.Say(g, Lang.T("Thả đèn trời"), "shipper", "", txt, () =>
            {
                if (n == 5)
                {
                    Life.Pay(g, 100000); Needs.Buff("vui"); Sfx.Play("win");
                    Life.Say(g, Lang.T("Sạp Đèn Trời"), "khach-nu", Lang.T("Cô bán đèn"), Trai ? Lang.T("Năm cái đèn rồi! Cô tặng lại 100k tiền đèn, coi như cô góp một điều ước: ước con chạy xe bình an. Mai mốt rảnh lên nữa nghen.") : Lang.T("Năm cái đèn rồi! Cô tặng lại 100k tiền đèn, coi như cô góp một điều ước: ước con chạy xe bình an. Rằm sau lên nữa nghen."));
                }
            });
        }

        // ---------- test (Shot.cs) ----------
        public static void TestPlace(Game g, string what)
        {
            var at = what == "scope" ? scope + new Vector2(0, 18) : what == "stall" && g.world.named.TryGetValue("sap_den_troi", out var l) ? new Vector2(l.door.x, l.bottom + 20) : fire + new Vector2(30, 30);
            g.P.x = at.x; g.P.y = at.y; g.SnapCamera();
            if (what == "boat") { var b = Food.stops.Find(z => z.kind == "m7" && z.id == "boat"); g.P.x = b.pos.x; g.P.y = b.pos.y; Board(g); boatPos += new Vector2(20, -30); boatLeft = false; boatV = new Vector2(40, 0); return; }
            if (what == "lantern") for (int i = 0; i < 5; i++) { Release(g, fire + new Vector2(-60 + i * 30, 10), i == 2); lanterns[lanterns.Count - 1].age = 1 + i * 1.2f; lanterns[lanterns.Count - 1].pos.y -= i * 24; }
        }
    }
}
