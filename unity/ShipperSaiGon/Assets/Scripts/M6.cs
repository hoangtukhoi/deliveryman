// Bản 1.7 (PLAN_1.7.md): map 6 Đồi Sương Mù. Không cầu nối, chỉ lên bằng chuyến tàu đêm (Metro, từ 18h). Không có sóng nên không có đơn:
// lên đây chỉ để dạo, gặp chuyện lạ, quay clip.
//   - Nghĩa trang cũ thay công viên: bia mộ, nến, quạ; thỉnh thoảng có ma chui lên từ mộ rồi tan. Ông Từ giữ nghĩa trang kể chuyện, nhờ dọn mộ.
//   - Cây Cười: cây ma biết chớp mắt, lại gần thì cười khanh khách; ghé vào là bị đố mẹo (mỗi cây 1 câu/ngày).
//   - Bé Ma Mỡ: ma nhỏ thân thiện đứng đón ở ga, chỉ đường và gợi ý chuyện Biệt thự Bà Bảy.
//   - Ma bay ngang trời; nến và đèn bí ngô sáng trong sương.
//   - Toà riêng: Biệt thự Bà Bảy (vào trong được: HauntHouse.cs), Nhà nguyện trên đồi, Tiệm Bí Ngô.
// Hình: art/src/make_lz_map6.py (toàn LimeZu). Số đếm lưu qua Life.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public static class DoiMa
    {
        public const string MAP = "doi_suong_mu";
        public static bool Here => Maps.Cur.haunt;
        public static bool NightTrain(Game g) => g.Hour >= 18;
        // đêm trăng tròn: mỗi ngày thứ 7 (7, 14, 21…): ma ra gấp đôi, chuyện lạ dày hơn, kênh Săn Ma mua gấp đôi ảnh
        // mặt nạ bí ngô (mua ở Tiệm Bí Ngô): chỉ đội trên đồi; đội thì đi bộ hay chạy xe đều thành đầu bí, ma trong nhà hết hù
        public static bool Masked => Life.N("mask_on") > 0 && Maps.Cur.haunt;
        public static string Me => Masked ? "shipperbn" : "shipper";
        public static bool FullMoon(Game g) => g != null && (RealTime.On ? RealTime.FullMoon(g.day) : g.day % 7 == 0); // bản thời gian thực: đêm 14–16 âm lịch

        class Npc { public string id; public SpriteRenderer sr, face; public Sprite[] fr, blink, laugh; public Vector2 pos; public float ph, laughT, blinkT, talkT; }
        static readonly List<Npc> npcs = new List<Npc>();
        static readonly List<Vector2> graves = new List<Vector2>();     // mộ (chỗ ma chui lên)
        static readonly List<Vector3> glow = new List<Vector3>();       // nến trong nghĩa trang: thêm vào Season.Lights khi dựng xong
        static Block yard;
        static SpriteRenderer fly, rise;
        static Sprite[] flyFr, riseFr;
        static float flyT = 6, riseT = 4, flyAge, riseAge, flyDir;
        static Vector2 flyPos;
        static Stop snapR, snapF; // ma đang hiện: lại gần bấm E để chụp
        public static bool follow; // Ma Mỡ đang bay theo xe

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { npcs.Clear(); graves.Clear(); glow.Clear(); yard = null; fly = rise = null; follow = false; snapR = snapF = null; pal = null; }

        // ---------- nghĩa trang (World.BuildProps gọi thay cho cây công viên) ----------
        static readonly string[] Graves = { "small_grey_tombstone_2", "small_grey_tombstone_3", "small_grey_tombstone_4", "small_grey_tombstone_5", "small_grey_tombstone_6", "small_brown_tombstone_1", "small_brown_tombstone_3", "small_black_tombstone_2", "grey_cross_1", "grey_cross_3", "brown_cross_2", "wood_cross_1", "wood_large_cross_2", "marble_grey_tombstone_1", "marble_brown_tombstone_2", "long_tombstone_1", "long_tombstone_2", "wood_grave_1_brown_1_vers_1", "wood_grave_2_brown_2_vers_1", "wood_grave_3_brown_3_vers_2" };
        static readonly string[] Bits = { "grass_tufts", "red_mushrooms", "brown_2_mushrooms", "white_group_flowers", "violet_group_flowers", "stone_3", "stone_6", "pebbles_2", "skull", "bones", "pile_of_dirt", "little_yellow_lights_pumpkin_1", "tiny_pumpkin_1" };

        static void Put(World w, string name, float x, float y)
        {
            string p = "props/m6g/" + name;
            if (Art.Has(p)) Art.SR(name, Art.Spr(p, Art.Bottom), x, y, Art.Sort(y), w.root);
        }

        public static void Graveyard(World w, Block b)
        {
            graves.Clear(); glow.Clear(); yard = b;
            const int T = World.T;
            for (float ty = 3.6f; ty < 16.5f; ty += 2.6f)
            {
                if (ty > 7.4f && ty < 10.6f) continue; // lối đi ngang
                for (float tx = 2.4f; tx < 16f; tx += 2.1f)
                {
                    if (tx > 7.6f && tx < 10.4f) continue; // lối đi dọc
                    if (tx > 11 && ty > 12) continue;      // góc cửa ga tàu điện (Metro)
                    float x = (b.ox + tx + w.R() * .3f) * T, y = (b.oy + ty) * T;
                    if (w.R() < .12f) { Put(w, Bits[w.Ri(0, Bits.Length - 1)], x, y); continue; }
                    Put(w, Graves[w.Ri(0, Graves.Length - 1)], x, y);
                    graves.Add(new Vector2(x, y));
                    if (w.R() < .22f) { Put(w, w.R() < .5f ? "small_red_candle" : "medium_brown_candle", x + 9, y + 3); glow.Add(new Vector3(x + 9, y - 4, 14)); }
                    else if (w.R() < .15f) Put(w, Bits[w.Ri(0, Bits.Length - 1)], x - 9, y + 4);
                    else if (w.R() < .08f) Put(w, "crow_front", x, y - 12);
                }
            }
            // cây khô ở bốn góc, cổng sắt lối vào phía nam, quan tài lộ thiên ở giữa ngã tư lối đi
            Put(w, "big_gate", (b.ox + 9) * T, (b.oy + 17) * T);
            foreach (var (tx, ty) in new[] { (2.2f, 1.6f), (15.6f, 1.8f), (2.0f, 10.2f), (15.8f, 10.4f) }) Art.SR("tree", Art.Spr("props/m6-tree-med" + (1 + (int)(tx + ty) % 3), Art.Bottom), (b.ox + tx) * T, (b.oy + ty) * T, Art.Sort((b.oy + ty) * T), w.root);
            Put(w, "shovel_big_pile_of_dirt", (b.ox + 11.5f) * T, (b.oy + 6.2f) * T);
            Put(w, "dirt_ditch_2_red_coffin", (b.ox + 5.4f) * T, (b.oy + 12.4f) * T);
            Put(w, "big_red_candle", (b.ox + 8) * T, (b.oy + 9) * T); glow.Add(new Vector3((b.ox + 8) * T, (b.oy + 9) * T - 10, 22));
            Put(w, "big_red_candle", (b.ox + 10) * T, (b.oy + 9) * T); glow.Add(new Vector3((b.ox + 10) * T, (b.oy + 9) * T - 10, 22));
        }

        // ---------- dựng: cây cười, Ma Mỡ, ông Từ, nến trước toà riêng ----------
        static Sprite[] Idle(string kind)
        {
            var l = new List<Sprite>();
            for (int i = 0; i < 6 && Art.Has("anim/" + kind + "-idle-down/f" + i); i++) l.Add(Art.Spr("anim/" + kind + "-idle-down/f" + i, Art.Bottom));
            return l.Count > 0 ? l.ToArray() : new[] { Art.Spr("people/" + kind, Art.Bottom) };
        }

        public static void Build(World w)
        {
            npcs.Clear(); fly = rise = null; flyT = 6; riseT = 4;
            Game.I?.P?.Reskin(); // đội / cất mặt nạ bí ngô theo map
            if (!w.map.haunt && Life.N("mamo_home") == 0) follow = false; // Ma Mỡ ở phòng trọ thì theo xuống phố được
            if (!w.map.haunt || (Game.I != null && Game.I.challenge)) return;
            foreach (var gl in glow) Season.Lights.Add(gl);
            // nến đứng hai bên cửa toà riêng
            var candle = Art.Strip("props/m6-candle", 16, Art.Bottom);
            foreach (var kv in w.named)
            {
                var l = kv.Value;
                foreach (int s in new[] { -1, 1 })
                {
                    float x = l.door.x + s * Mathf.Min(l.w / 2 - 4, 40), y = l.bottom + 4;
                    var sr = Art.SR("candle", candle[0], x, y, Art.Sort(y), w.root);
                    npcs.Add(new Npc { id = "candle", sr = sr, fr = candle, ph = Random.value * 4 });
                    Season.Lights.Add(new Vector3(x, y - 38, 20));
                }
            }
            // cây cười: 4 cây trước sân mấy căn nhà (chọn theo hạt giống map)
            var R = new System.Random(w.map.seed ^ 0x747265);
            var pool = w.lots.FindAll(l => l.place == null && !l.north);
            var blink = Art.Strip("props/m6-htree-blink", 64, Art.Bottom);
            var laugh = Art.Strip("props/m6-htree-laugh", 64, Art.Bottom);
            for (int i = 0; i < 4 && pool.Count > 0; i++)
            {
                var l = pool[R.Next(pool.Count)]; pool.Remove(l);
                var p = new Vector2(l.left + 6, l.bottom + 6);
                var sr = Art.SR("htree", Art.Spr("props/m6-htree", Art.Bottom), p.x, p.y, Art.Sort(p.y), w.root);
                var face = Art.SR("htree-face", blink[0], p.x, p.y, Art.Sort(p.y) + 1, w.root);
                npcs.Add(new Npc { id = "tree" + i, sr = sr, face = face, blink = blink, laugh = laugh, pos = p + new Vector2(0, 8), ph = R.Next(100) / 30f });
            }
            // Ma Mỡ đứng đón ở cửa ga (góc đông nam nghĩa trang), ông Từ ở cổng nghĩa trang
            if (yard != null)
            {
                const int T = World.T;
                var mp = new Vector2((yard.ox + 11.2f) * T, (yard.oy + 18.3f) * T);
                var mfr = Art.Strip("props/m6-mamo", 32, Art.Bottom);
                npcs.Add(new Npc { id = "mamo", sr = Art.SR("MaMo", mfr[0], mp.x, mp.y, Art.Sort(mp.y), w.root), fr = mfr, pos = mp });
                var tp = new Vector2((yard.ox + 6.6f) * T, (yard.oy + 17.4f) * T);
                var tfr = Idle("ped-uncle");
                npcs.Add(new Npc { id = "ongtu", sr = Art.SR("OngTu", tfr[0], tp.x, tp.y, Art.Sort(tp.y), w.root), fr = tfr, pos = tp });
            }
            flyFr = Art.Strip("props/m6-ghostfly", 64, Art.Center);
            riseFr = Art.Strip("props/m6-ghostrise", 32, Art.Bottom);
        }

        public static void AddStops()
        {
            if (!Here) return;
            foreach (var n in npcs)
            {
                if (n.id == "candle") continue;
                string name = n.id == "mamo" ? Lang.T("Bé Ma Mỡ") : n.id == "ongtu" ? Lang.T("Ông Từ giữ nghĩa trang") : Lang.T("Cây Cười");
                Food.stops.Add(new Stop { kind = "m6", id = n.id, name = name, pos = n.pos, labelY = n.pos.y - (n.id.StartsWith("tree") ? 78 : 44) });
            }
        }

        public static string Verb(string id) => id == "snap" ? Lang.T("Chụp ma!") : id == "mamo" ? Lang.T("Nói chuyện") : id == "ongtu" ? Lang.T("Hỏi chuyện") : Lang.T("Nghe đố");

        // ---------- mỗi khung ----------
        public static void Update(Game g, float dt)
        {
            if (g.world == null) return;
            if (!Here) { StreetPal(g, dt); return; }
            var me = new Vector2(g.P.x, g.P.y);
            float t = Time.time;
            foreach (var n in npcs)
            {
                if (n.sr == null) continue;
                if (n.id == "candle") { n.sr.sprite = n.fr[(int)(t * 6 + n.ph) % n.fr.Length]; continue; }
                if (n.id == "mamo")
                {
                    n.sr.sprite = n.fr[(int)(t * 10) % n.fr.Length];
                    if (follow) // bay theo sau xe, lệch một chút cho khỏi che người
                    {
                        var want = me - new Vector2(Mathf.Cos(g.P.a), Mathf.Sin(g.P.a)) * 30 + new Vector2(0, -6);
                        n.pos = Vector2.Lerp(n.pos, want, 1 - Mathf.Exp(-dt * 3.5f));
                        n.sr.flipX = g.P.x > n.pos.x;
                        n.sr.sortingOrder = Art.Sort(n.pos.y) + 3;
                        var st = Food.stops.Find(z => z.kind == "m6" && z.id == "mamo");
                        if (st != null) { st.pos = n.pos; st.labelY = n.pos.y - 44; }
                        if ((n.talkT -= dt) <= 0) { n.talkT = Random.Range(14f, 26f); g.ui.Say(n.pos.x, n.pos.y - 40, Chatter[Random.Range(0, Chatter.Length)]); }
                    }
                    else if ((n.talkT -= dt) <= 0 && Vector2.Distance(me, n.pos) < 140) { g.ui.Say(n.pos.x, n.pos.y - 40, Masked ? Lang.T("Ủa bí đỏ biết đi?! ...Anh đó hả, hù em hết hồn!") : Life.N("mamo_met") == 0 ? Lang.T("Ê! Người sống! Lại đây nè!") : Lang.T("Hù! ...Hông sợ hả?")); n.talkT = 9; }
                    n.sr.transform.localPosition = Art.W(n.pos.x, n.pos.y - 4 - Mathf.Sin(t * 2) * 3);
                    continue;
                }
                if (n.id == "ongtu") { n.sr.sprite = n.fr[(int)(t * 6) % n.fr.Length]; continue; }
                // cây cười: chớp mắt lâu lâu một lần, người lại gần thì cười
                float d = Vector2.Distance(me, n.pos);
                if (d < 70 && n.laughT <= -4) { n.laughT = 2.2f; g.ui.Say(n.pos.x, n.pos.y - 70, Lang.T("Khà khà khà!")); }
                n.laughT -= dt;
                if (n.laughT > 0) n.face.sprite = n.laugh[(int)(t * 8) % n.laugh.Length];
                else
                {
                    n.blinkT -= dt;
                    if (n.blinkT < -3.2f - n.ph % 2) n.blinkT = .5f;
                    n.face.sprite = n.blink[n.blinkT > 0 ? Mathf.Clamp((int)((.5f - n.blinkT) * 8), 0, n.blink.Length - 1) : 0];
                }
            }
            Fly(g, dt);
            Rise(g, dt);
        }

        // ma bay ngang qua màn hình, lâu lâu một con
        static void Fly(Game g, float dt)
        {
            if (flyFr == null || flyFr.Length == 0) return;
            if (fly == null)
            {
                if ((flyT -= dt) > 0) return;
                flyT = Random.Range(10f, 22f) * (FullMoon(g) ? .5f : 1);
                flyDir = Random.value < .5f ? -1 : 1;
                var v = g.View;
                flyPos = new Vector2(flyDir > 0 ? v.xMin - 40 : v.xMax + 40, v.yMin + Random.Range(50f, v.height - 80));
                fly = Art.SR("GhostFly", flyFr[0], flyPos.x, flyPos.y, 29000, g.world.root);
                fly.flipX = flyDir > 0;
                flyAge = 0;
                snapF = AddSnap(flyPos, Lang.T("Ma bay"));
                return;
            }
            flyAge += dt;
            flyPos.x += flyDir * 95 * dt;
            fly.sprite = flyFr[(int)(flyAge * 10) % flyFr.Length];
            fly.transform.localPosition = Art.W(flyPos.x, flyPos.y + Mathf.Sin(flyAge * 3) * 10);
            if (snapF != null) { snapF.pos = flyPos + new Vector2(0, 20); snapF.labelY = flyPos.y - 30; }
            if (flyAge > 12) { UnityEngine.Object.Destroy(fly.gameObject); fly = null; DropSnap(ref snapF); }
        }

        // ma chui lên từ một ngôi mộ gần người chơi rồi tan
        static void Rise(Game g, float dt)
        {
            if (riseFr == null || riseFr.Length == 0 || graves.Count == 0) return;
            if (rise == null)
            {
                if ((riseT -= dt) > 0) return;
                riseT = Random.Range(5f, 11f) * (FullMoon(g) ? .5f : 1);
                var me = new Vector2(g.P.x, g.P.y);
                var near = graves.FindAll(p => Vector2.Distance(p, me) < 260 && g.View.Contains(p));
                if (near.Count == 0) return;
                SpawnRise(g, near[Random.Range(0, near.Count)], me);
                return;
            }
            riseAge += dt;
            int f = (int)(riseAge * 7);
            if (f >= riseFr.Length) { UnityEngine.Object.Destroy(rise.gameObject); rise = null; DropSnap(ref snapR); return; }
            rise.sprite = riseFr[f];
        }

        static void SpawnRise(Game g, Vector2 at, Vector2 me)
        {
            rise = Art.SR("GhostRise", riseFr[0], at.x, at.y - 2, Art.Sort(at.y) + 2, g.world.root);
            riseAge = 0;
            snapR = AddSnap(at, Lang.T("Ma dưới mộ"));
            if (Life.N("snap_tip") == 0) { Life.Set("snap_tip", 1); g.ui.Toast(Lang.T("Có ma! Lại gần bấm E (hoặc chạm mũi tên) để chụp hình")); }
            if (Vector2.Distance(at, me) < 90) g.ui.Say(at.x, at.y - 92, Random.value < .5f ? Lang.T("Ooooo...") : Lang.T("Ai đạp lên mái nhà tui đó?"));
        }

        // ---------- Ma Mỡ dạo phố đêm (đã về ở phòng trọ, rủ đi từ phòng): bay theo xe, hù người đi đường ----------
        static SpriteRenderer pal;
        static Sprite[] palFr;
        static Vector2 palPos;
        static float palTalk = 4, palScare = 5;
        public static bool StreetWalk(Game g) => follow && Life.N("mamo_home") > 0 && g.Hour >= 18;

        static string[] StreetChatter => new[] { Lang.T("Dưới phố đông vui ghê! Em hù ai trước đây?"), Lang.T("Mùi bánh mì nướng! Em hít một hơi là no."), Lang.T("Anh chạy chậm thôi, đèn đỏ kìa! Em thì bay xuyên được, anh thì hông."), Lang.T("Ủa sao người ta nhìn anh lạ vậy? À, tại em."), Lang.T("Trên đồi hông có trà sữa. Em ganh tị với người sống quá.") };
        static string[] CampCheers => new[] { Lang.T("Ủa dễ thương quá! Hóa trang ma hả em?"), Lang.T("Chụp hình chung một tấm nha bé ma!"), Lang.T("Đồ hóa trang xịn ghê, bay được luôn!"), Lang.T("Con cũng muốn hóa trang vậy mẹ ơi!") };
        static string[] Screams => new[] { Lang.T("MA!!!"), Lang.T("Á á á! Má ơi!"), Lang.T("Có ma! Có ma!"), Lang.T("Trời đất ơi!"), Lang.T("Quay clip lẹ lên!") };

        static void StreetPal(Game g, float dt)
        {
            if (!StreetWalk(g) || g.challenge)
            {
                if (pal != null) { UnityEngine.Object.Destroy(pal.gameObject); pal = null; }
                if (follow && Life.N("mamo_home") > 0 && g.Hour < 18 && !Here) { follow = false; g.ui.Toast(Lang.T("Trời sáng rồi, Ma Mỡ bay về phòng trọ ngủ")); }
                return;
            }
            if (testStreet) TestStreetPlace(g);
            var me = new Vector2(g.P.x, g.P.y);
            if (pal == null)
            {
                palFr = Art.Strip("props/m6-mamo", 32, Art.Bottom);
                palPos = me + new Vector2(-30, 10);
                pal = Art.SR("MaMoPho", palFr[0], palPos.x, palPos.y, 0, g.world.root);
                pal.color = Color.white;
            }
            float t = Time.time;
            var want = me - new Vector2(Mathf.Cos(g.P.a), Mathf.Sin(g.P.a)) * 30 + new Vector2(0, -6);
            palPos = Vector2.Lerp(palPos, want, 1 - Mathf.Exp(-dt * 3.5f));
            pal.sprite = palFr[(int)(t * 10) % palFr.Length];
            pal.flipX = g.P.x > palPos.x;
            pal.sortingOrder = Art.Sort(palPos.y) + 3;
            pal.transform.localPosition = Art.W(palPos.x, palPos.y - 4 - Mathf.Sin(t * 2) * 3);
            if ((palTalk -= dt) <= 0) { palTalk = Random.Range(16f, 28f); g.ui.Say(palPos.x, palPos.y - 40, StreetChatter[Random.Range(0, StreetChatter.Length)]); }
            if ((palScare -= dt) <= 0 && g.peds != null)
            {
                palScare = Random.Range(7f, 13f);
                Ped best = null; float bd = 110;
                foreach (var p in g.peds.peds)
                {
                    if (p.down > 0 || p.fleeT > 0 || p.sr == null || !p.sr.enabled) continue;
                    float d = Vector2.Distance(p.pos, palPos);
                    if (d < bd) { bd = d; best = p; }
                }
                if (best != null && (Maps.Cur.camp || Maps.Cur.noel)) // bãi trại đêm rằm: ai cũng tưởng hóa trang, xúm lại khen
                {
                    g.ui.Say(best.pos.x, best.pos.y - 40, CampCheers[Random.Range(0, CampCheers.Length)]);
                    int c = Life.Add("mamo_camp_fans");
                    if (c == 1) g.ui.Toast(Lang.T("Ở bãi trại ai cũng tưởng Ma Mỡ là đồ hóa trang Trung Thu. Ma Mỡ phổng mũi lắm"));
                    if (c == 10) { Life.Soul(g, 2); g.ui.Say(palPos.x, palPos.y - 40, Lang.T("Lần đầu tiên có người khen em dễ thương! Em hông hù ai nữa đâu!")); }
                }
                else if (best != null)
                {
                    best.fleeT = 3.5f; best.fleeDir = best.spd > 0 ? -1 : 1;
                    g.ui.Say(best.pos.x, best.pos.y - 40, Screams[Random.Range(0, Screams.Length)]);
                    int n = Life.Add("mamo_street_scares");
                    if (!Life.Today("mamo_street_fun")) { Life.Mark("mamo_street_fun"); Needs.Buff("vui"); }
                    if (n == 1) g.ui.Toast(Lang.T("Ma Mỡ hù người đi đường! Người ta bỏ chạy mất dép"));
                    if (n == 20) { Life.Rep(g, 2); g.ui.Toast(Lang.T("\"Ma xanh theo shipper\" lên xu hướng! Danh tiếng +2")); }
                }
            }
        }

        // Shot.cs: đứng gần một người đi đường, Ma Mỡ hù ngay
        public static void TestStreet(Game g)
        {
            Life.Set("mamo_home", 1); follow = true; palScare = .4f; palTalk = 99;
            g.peds.Update(.01f); // cho người đi đường có toạ độ
            TestStreetPlace(g);
        }
        static bool testStreet;
        static void TestStreetPlace(Game g) // khung đầu tiên: người đi đường đã có toạ độ
        {
            testStreet = false;
            Ped near = null; float bd = 1e9f;
            foreach (var p in g.peds.peds) { if (p.pos.sqrMagnitude < 1) continue; float d = Vector2.Distance(p.pos, new Vector2(g.P.x, g.P.y)); if (d < bd) { bd = d; near = p; } }
            if (near != null) { g.P.x = near.pos.x + 46; g.P.y = near.pos.y + 6; g.P.sp = 0; g.SnapCamera(); palPos = new Vector2(g.P.x - 20, g.P.y); }
        }

        static string[] Chatter => new[] { Lang.T("Hù! ...Hông ai sợ hết trơn."), Lang.T("Anh chạy chậm thôi, em bay hụt hơi!"), Lang.T("Nhà kia có cây cười đó, hỏi nó đi!"), Lang.T("Hồi xưa em cũng khoái chạy xe vòng vòng lắm."), Lang.T("Ủa, sao anh có bóng còn em hông có?"), Lang.T("Chụp hình em đi! Em ăn ảnh lắm, mà hình hay bị nhòe.") };

        static Stop AddSnap(Vector2 p, string name)
        {
            var s = new Stop { kind = "m6", id = "snap", name = name, pos = p, labelY = p.y - 66 };
            Food.stops.Add(s);
            return s;
        }
        static void DropSnap(ref Stop s) { if (s != null) Food.stops.Remove(s); s = null; }

        // chụp được ma: mỗi ngày 5 tấm đầu bán cho kênh "Săn Ma Sương Mù" 20k/tấm; đủ 10 tấm thì kênh mời làm cộng tác viên
        static readonly string[] SnapLines = { "Ê! Chưa chải đầu mà!", "Xóa liền! Góc này kỳ quá!", "Chụp đẹp nhớ tag tui nha!", "Flash chói quá trời!", "Tui là ma, hông phải người mẫu!", "Cho tui xin một tấm nữa đi!" };
        static void Snap(Game g)
        {
            bool isFly = snapF != null && (snapR == null || Vector2.Distance(new Vector2(g.P.x, g.P.y), snapF.pos) < Vector2.Distance(new Vector2(g.P.x, g.P.y), snapR.pos));
            var at = isFly ? snapF.pos - new Vector2(0, 20) : snapR.pos;
            Sfx.Play("shutter");
            g.ui.Say(at.x, at.y - 60, Lang.T(SnapLines[Random.Range(0, SnapLines.Length)]));
            if (isFly) { if (fly != null) UnityEngine.Object.Destroy(fly.gameObject); fly = null; DropSnap(ref snapF); }
            else { if (rise != null) UnityEngine.Object.Destroy(rise.gameObject); rise = null; DropSnap(ref snapR); }
            GhostAlbum.Shoot(g, isFly ? "fly" : "rise");
            int total = Life.Add("ghost_pics");
            if (Life.N("gp_day") != g.day) { Life.Set("gp_day", g.day); Life.Set("gp_n", 0); }
            int today = Life.Add("gp_n");
            if (today <= (FullMoon(g) ? 10 : 5)) { Life.Pay(g, 20000); g.ui.Toast(string.Format(Lang.T("Tách! Chụp được ma ({0}). Kênh Săn Ma mua 20k"), total)); }
            else g.ui.Toast(string.Format(Lang.T("Tách! Chụp được ma ({0}). Hôm nay kênh hết tiền mua rồi"), total));
            if (total == 10)
            {
                Life.Pay(g, 200000); Needs.Buff("vui");
                Life.Say(g, Lang.T("Kênh Săn Ma Sương Mù"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Anh ơi! Kênh Săn Ma đăng mười tấm của anh, nổ quá trời view! Họ gửi 200k thưởng nè. Mà... tấm nào em cũng bị nhòe hết trơn. Hứ."));
            }
        }

        // Shot.cs: đứng cạnh một ngôi mộ, cho ma chui lên ngay khung sau
        public static void TestRise(Game g)
        {
            if (graves.Count == 0) return;
            var p = graves[graves.Count / 2];
            g.P.x = p.x + 50; g.P.y = p.y + 30; g.P.sp = 0; g.SnapCamera();
            if (rise == null && riseFr != null && riseFr.Length > 0) SpawnRise(g, p, p);
        }

        public static void Clear()
        {
            DropSnap(ref snapR); DropSnap(ref snapF);
            if (fly != null) UnityEngine.Object.Destroy(fly.gameObject);
            if (rise != null) UnityEngine.Object.Destroy(rise.gameObject);
            fly = rise = null;
        }

        // ---------- ghé NPC ----------
        static (string, Action) Bye => (Lang.T("Chào rồi đi"), null);

        public static void Poke(Game g, string id)
        {
            if (id == "snap") { Snap(g); return; }
            Sfx.Play("select");
            if (id == "mamo") MaMo(g);
            else if (id == "ongtu") OngTu(g);
            else if (id.StartsWith("tree")) Riddle(g, id);
        }

        static void MaMo(Game g)
        {
            bool first = Life.N("mamo_met") == 0;
            Life.Set("mamo_met", 1);
            int q = Life.N("haunt_q");
            string hint = Life.N("haunt_done") > 0 ? Lang.T("Bà Bảy với anh Tư giờ ngày nào cũng ngồi ăn hủ tiếu, cười quá trời. Anh rảnh thì vô chơi trốn tìm với tụi em nha, trong biệt thự đó!")
                : q == 0 ? Lang.T("Thấy cái biệt thự nhọn hoắt trên đỉnh đồi hông? Nhà Bà Bảy đó. Bà chờ người ta giao đồ ăn tới, ba chục năm rồi chưa thấy đâu, buồn thiu à. Anh cũng đi giao đồ ăn mà, vô coi thử đi!")
                : Lang.T("Tô hủ tiếu của Bà Bảy hả? Muỗng ở bếp, đũa ở thư viện, còn tờ giấy tính tiền thì... con ma nào cũng sợ soi gương, nên giấu sau gương là chắc ăn nhất. Hì hì.");
            var ch = new List<(string, Action)>
            {
                (Lang.T("Hỏi chuyện Biệt thự Bà Bảy"), () => Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), hint)),
                (Lang.T("Hỏi trên đồi có gì chơi"), () => Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Nghĩa trang có ông Từ kể chuyện ma hay lắm. Nhà nguyện thắp đèn cầy thì ngủ ngon. Tiệm Bí Đỏ bán đồ trang trí, đem về phòng trọ cho ma ghé chơi. Còn đi lòng vòng thì hay gặp chuyện lạ lắm, nhớ mở camera nha!"))),
                (follow ? Lang.T("Thôi, Ma Mỡ về ga đi") : Lang.T("Rủ Ma Mỡ đi dạo một vòng"), () =>
                {
                    follow = !follow; Sfx.Play("select");
                    if (follow) Life.Add("mamo_walks");
                    Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), follow ? Lang.T("Đi đi đi! Em bay sau lưng anh nha. Ai nhìn thấy mình là em hù cho!") : Lang.T("Dạ, em về ga đứng đón khách. Mai rủ em nữa nha!"));
                }),
                (Lang.T("Chụp hình chung với Ma Mỡ"), () => { GhostAlbum.Shoot(g, "mamo"); Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), Random.value < .5f ? Lang.T("Cười lên nè! ...Ủa, sao trong hình chỉ có mình anh? Em đứng ngay đây mà! Thôi, nhòe nhòe là em đó, nhớ ghi chú thích nha.") : Lang.T("Khoan, để em tạo dáng! Rồi, chụp đi!")); }),
                (Lang.T("Xem album ảnh ma"), () => GhostAlbum.Open(g)),
                (Lang.T("Đập tay với Ma Mỡ"), () => { if (!Life.Today("mamo_hi")) { Life.Mark("mamo_hi"); Needs.Buff("vui"); } Sfx.Play("coin", .6f); Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Tay anh xuyên qua người em luôn. Lạnh hông? Hí hí. (Vui vẻ)")); })
            };
            if (Life.N("haunt_done") > 0 && Life.N("mamo_walks") >= 2 && Life.N("mamo_home") == 0)
                ch.Insert(3, (Lang.T("Rủ Ma Mỡ về phòng trọ ở chung"), () =>
                {
                    Life.Set("mamo_home", 1); follow = false; Sfx.Play("win"); Life.Soul(g, 3);
                    Life.Say(g, Lang.T("Bé Ma Mỡ"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Thiệt hả?! Em được ở phòng có máy lạnh... à hông có máy lạnh hả, hông sao, em lạnh sẵn rồi! Em bay về trước nha. Đêm nào anh lên đồi thì em ra ga đón."));
                }));
            ch.Add(Bye);
            Life.Ask(g, Lang.T("Bé Ma Mỡ"), "ma-mo", new[] { (Lang.T("Ma Mỡ"), first
                ? Lang.T("Hù! ...Ủa, hông sợ hả? Chán ghê. Em là Ma Mỡ, ma nhỏ nhất đồi này. Trên đây không có sóng điện thoại đâu, khỏi chạy đơn, đi chơi thôi! Cây nào cười thì đừng sợ, nó thích đố mẹo lắm.")
                : hint) },
                ch.ToArray());
        }

        // Ma Mỡ ở phòng trọ (HomeScene gọi)
        static readonly string[] HomeLines =
        {
            "Hồi chiều dì Nga lên thu tiền trọ, em hù một cái. Dì hông sợ, còn nói phòng này lạnh quá, đòi tính thêm tiền máy lạnh.",
            "Mấy con mèo thấy em là xù lông. Có con Bà Tám là hông sợ, nó đòi nằm lên người em. Xuyên qua luôn, nằm hông được.",
            "Em canh nhà giùm anh rồi nha. Hồi trưa có thằng leo cửa sổ, em ló ra một cái là nó bỏ dép chạy.",
            "Anh ơi, em thử nấu mì gói mà tay xuyên qua cái nồi hoài. Anh nấu giùm em đi, em ngửi thôi cũng no.",
            "Ở dưới phố vui ghê, mà hông có ai đố mẹo. Em nhớ mấy cây cười quá.",
            "Tối nay anh ngủ ngon nha. Em hát ru cho. ...Bài \"Đêm lạnh chùa hoang\" được hông?",
        };

        static readonly string[] CatLines =
        {
            "Em chơi rượt bắt với mấy con mèo cả buổi. Tụi nó rượt em, em bay xuyên tường, tụi nó đâm đầu vô tường. Em thắng hoài.",
            "Con mèo nằm trên nồi cơm điện nhìn em cả tiếng đồng hồ hông chớp mắt. Em nghĩ nó thấy em rõ hơn anh nữa.",
            "Em dạy mấy con mèo hù người. Giờ tụi nó biết ló đầu sau rèm kêu \"meo\" thật nhỏ rồi. Chưa ai sợ, mà dễ thương.",
            "Hồi trưa có con mèo ngủ ngay giữa người em. Nó nói lạnh lạnh dễ chịu, mùa nắng nó đòi nằm hoài.",
        };

        public static void MaMoHome(Game g)
        {
            Sfx.Play("select");
            int i = Life.Add("mamo_home_talk") % HomeLines.Length;
            string line = Lang.T(HomeLines[i]);
            if (Cats.Adopted > 0 && Random.value < .45f) line = Lang.T(CatLines[Random.Range(0, CatLines.Length)]); // phòng có mèo: Ma Mỡ kể chuyện chơi với mèo
            bool buff = !Life.Today("mamo_home_hi");
            if (buff) { Life.Mark("mamo_home_hi"); Needs.Buff("vui"); }
            Life.Ask(g, Lang.T("Phòng trọ"), "ma-mo", new[] { (Lang.T("Ma Mỡ"), line + (buff ? Lang.T(" (Vui vẻ)") : "")) },
                (Lang.T("Ừ, ở chơi tiếp nha"), null),
                (Lang.T("Coi album ảnh ma chung"), () => GhostAlbum.Open(g)),
                (follow ? Lang.T("Thôi, Ma Mỡ ở nhà nghỉ đi") : Lang.T("Rủ Ma Mỡ đi dạo phố đêm nay"), () =>
                {
                    if (!follow && g.Hour < 18) { Life.Say(g, Lang.T("Phòng trọ"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Ban ngày nắng chang chang, em ra là bay hơi mất! Tối tối rủ em nha, sáu giờ chiều trở đi.")); return; }
                    follow = !follow;
                    Life.Say(g, Lang.T("Phòng trọ"), "ma-mo", Lang.T("Ma Mỡ"), follow ? Lang.T("Đi đi đi! Lần đầu em xuống phố chơi ban đêm nè. Ai đi bộ ngoài đường là em hù hết. Anh nhớ quay clip nha!") : Lang.T("Dạ, em ở nhà canh mấy con mèo."));
                }),
                (Lang.T("Đưa Ma Mỡ về lại đồi"), () => { Life.Set("mamo_home", 0); Life.Say(g, Lang.T("Phòng trọ"), "ma-mo", Lang.T("Ma Mỡ"), Lang.T("Dạ... em về ga đứng đón khách. Khi nào buồn thì rủ em xuống nữa nha.")); }));
        }

        static readonly string[] Stories =
        {
            "Hồi đó có anh phụ quán hủ tiếu chạy Cub đem một tô lên đồi, sương xuống dày quá, chạy hoài không thấy nhà. Ba chục năm rồi, đêm nào gió thổi còn nghe tiếng xe Cub nổ bành bạch dưới chân đồi.",
            "Cái cây ngay ngã ba đó, nó cười suốt. Hồi trước nó hiền, từ hồi có người đố nó câu \"con gì đầu dê mình ốc\" mà nó trả lời sai, nó tức, giờ gặp ai nó cũng đố lại.",
            "Nhà nguyện trên đồi nửa đêm có tiếng hát. Ông lên coi thử, thì ra ma trong xóm tập văn nghệ chuẩn bị Trung thu. Hát dở mà nhiệt tình.",
            "Mấy con quạ ở đây biết nói. Nó chỉ biết đúng một câu: \"Còn nợ!\". Hông biết ai dạy nó nữa.",
            "Ma ở đây hiền lắm con. Dưới phố mới đáng sợ: đặt hàng xong bom. Còn ma mà hẹn thì ba chục năm cũng chờ.",
        };

        static void OngTu(Game g)
        {
            Life.Ask(g, Lang.T("Nghĩa trang cũ"), "ong-cu", new[] { (Lang.T("Ông Từ"), FullMoon(g)
                ? Lang.T("Trăng tròn bữa nay đó con. Đêm trăng tròn mấy ông bà dưới này dậy hết, đi dạo, coi hát, chụp hình. Con cầm máy theo, bữa nay chụp được nhiều lắm.")
                : Lang.T("Khuya rồi còn lên đồi chi con? Ờ, lên chơi thì được, nhớ đi nhẹ nói khẽ, mấy ông bà dưới này ngủ không sâu đâu.")) },
                (Lang.T("Nghe ông kể chuyện"), () =>
                {
                    int i = Life.Add("ongtu_story") % Stories.Length;
                    Life.Say(g, Lang.T("Nghĩa trang cũ"), "ong-cu", Lang.T("Ông Từ"), Lang.T(Stories[i]));
                }),
                (Lang.T("Phụ ông dọn cỏ quanh mộ (30 phút)"), () =>
                {
                    if (Life.Today("ongtu_job")) { g.ui.Toast(Lang.T("Hôm nay dọn rồi, mai ghé lại")); return; }
                    if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao")); return; }
                    Life.Mark("ongtu_job"); g.Skip(30); Needs.Hurt(3); Life.Pay(g, 60000); Life.Soul(g, 2);
                    Life.Say(g, Lang.T("Nghĩa trang cũ"), "ong-cu", Lang.T("Ông Từ"), Random.value < .4f
                        ? Lang.T("Sạch bong! Đang nhổ cỏ thì nghe ai thổi nhẹ vô gáy... ông nói là gió. Ông cảm ơn, 60k uống nước nghen con.")
                        : Lang.T("Sạch bong! Mấy ông bà dưới này chắc vui lắm. Ông cảm ơn, 60k uống nước nghen con."));
                }), Bye);
        }

        // ---------- Cây Cười: câu đố mẹo ----------
        static readonly (string q, string[] a, int ok, string lol)[] Riddles =
        {
            ("Con gì đầu dê mình ốc?", new[] { "Con dốc", "Con sên", "Con cừu" }, 0, "Dê với ốc ghép lại là DỐC! Khà khà khà, cái đồi này nè!"),
            ("Cái gì của bạn mà người khác xài nhiều hơn bạn?", new[] { "Cái xe", "Cái tên", "Cái điện thoại" }, 1, "Cái tên chớ gì! Người ta gọi tên bạn hoài mà!"),
            ("Bệnh gì bác sĩ bó tay?", new[] { "Bệnh lười", "Bệnh gãy tay", "Bệnh tương tư" }, 1, "Gãy tay thì bác sĩ phải bó tay chớ sao! Khà khà!"),
            ("Tháng nào có 28 ngày?", new[] { "Tháng Hai", "Tháng nào cũng có", "Không tháng nào" }, 1, "Tháng nào cũng có ngày 28 hết! Khà khà khà!"),
            ("Đàn chim đậu trên cành, thợ săn bắn một phát. Còn mấy con?", new[] { "Không con nào", "Một con", "Còn y nguyên" }, 0, "Nghe tiếng súng bay hết rồi còn con nào!"),
            ("Cái gì có cổ mà không có đầu?", new[] { "Con rắn", "Cái chai", "Cây đèn cầy" }, 1, "Cái chai! Có cổ chai mà đâu có đầu chai!"),
            ("Cái gì đi hoài mà không bao giờ tới?", new[] { "Ngày mai", "Xe buýt", "Đồ ăn của Bà Bảy" }, 0, "Ngày mai! Tới rồi thì nó thành hôm nay mất rồi. Khà khà!"),
            ("Shipper sợ nhất cái gì?", new[] { "Ma", "Khách bom hàng", "Chó rượt" }, 1, "Ma thì có gì đâu mà sợ. Bom hàng mới đáng sợ!"),
            ("Con gì càng to càng nhỏ?", new[] { "Con cua", "Con voi", "Con chim" }, 0, "Con cua! Càng nó to thì người nó nhỏ. Khà khà!"),
            ("Ở đâu mà ai cũng nằm, không ai đứng?", new[] { "Bệnh viện", "Nghĩa trang", "Phòng trọ" }, 1, "Ngay sau lưng bạn đó! Khà khà khà khà!"),
        };

        static void Riddle(Game g, string id)
        {
            var n = npcs.Find(z => z.id == id);
            if (Life.Today("riddle:" + id))
            {
                if (n != null) n.laughT = 2f;
                Life.Ask(g, Lang.T("Cây Cười"), "cay-cuoi", new[] { (Lang.T("Cây Cười"), Lang.T("Đố rồi! Mai lên đố tiếp. Bữa nay tui hết câu rồi, khà khà.")) },
                    (Lang.T("Chụp hình Cây Cười"), () => { if (n != null) n.laughT = 3f; GhostAlbum.Shoot(g, "tree"); Life.Say(g, Lang.T("Cây Cười"), "cay-cuoi", Lang.T("Cây Cười"), Lang.T("Chụp góc nghiêng bên trái nha, bên đó tui nhiều lá hơn. KHÀ KHÀ!")); }),
                    Bye);
                return;
            }
            Life.Mark("riddle:" + id);
            int k = (Life.Add("riddles") + id[id.Length - 1]) % Riddles.Length;
            var r = Riddles[k];
            var ch = new List<(string, Action)>();
            for (int i = 0; i < r.a.Length; i++)
            {
                int pick = i;
                ch.Add((Lang.T(r.a[i]), () =>
                {
                    if (pick == r.ok)
                    {
                        int w = Life.Add("riddle_win");
                        Life.Pay(g, 30000); Needs.Buff("vui"); Sfx.Play("coin");
                        Life.Say(g, Lang.T("Cây Cười"), "cay-cuoi", Lang.T("Cây Cười"), Lang.T("Trời đất, đúng rồi! ") + Lang.T(r.lol) + Lang.T(" Nè, mấy đồng xu người ta làm rơi dưới gốc tui, lượm đi. (+30k, đã giải ") + w + Lang.T(" câu)"));
                    }
                    else
                    {
                        if (n != null) n.laughT = 4f;
                        Sfx.Play("lose", .5f);
                        Life.Say(g, Lang.T("Cây Cười"), "cay-cuoi", Lang.T("Cây Cười"), Lang.T("Sai bét! KHÀ KHÀ KHÀ! ") + Lang.T(r.lol));
                    }
                }));
            }
            if (n != null) n.laughT = 1.5f;
            Life.Ask(g, Lang.T("Cây Cười"), "cay-cuoi", new[] { (Lang.T("Cây Cười"), Lang.T("Khà khà khà! Người sống! Đứng lại! Đố bạn nè: ") + Lang.T(r.q)) }, ch.ToArray());
        }

        // ---------- toà riêng ----------
        public static readonly string[] Ids = { "biet_thu_ma", "nha_nguyen_doi", "tiem_bi_ngo" };
        public static string SpotVerb(string id) => id == "biet_thu_ma" ? Lang.T("Gõ cửa") : id == "nha_nguyen_doi" ? Lang.T("Vào nhà nguyện") : Lang.T("Vào tiệm");

        public static void Enter(Game g, string id)
        {
            switch (id)
            {
                case "biet_thu_ma": HauntHouse.Knock(g); break;
                case "nha_nguyen_doi": HauntHouse.OpenChapel(g); break;
                case "tiem_bi_ngo": PumpkinShop(g); break;
            }
        }

        public static void ChapelCandle(Game g)
        {
            if (Life.Today("chapel_candle")) { g.ui.Toast(Lang.T("Hôm nay thắp rồi")); return; }
            Life.Ask(g, Lang.T("Nhà nguyện trên đồi"), "shipper", new[] { ("", Lang.T("Trên bàn có cả trăm cây đèn cầy ai thắp dở. Gió lùa qua khe cửa nghe như có người thở dài. Mà ấm áp lạ.")) },
                (Lang.T("Thắp một cây đèn cầy (10k)"), () =>
                {
                    if (!Life.Spend(g, 10000)) return;
                    Life.Mark("chapel_candle"); Needs.Buff("tinh"); Needs.Heal(4); Life.Soul(g, 2);
                    Life.Say(g, Lang.T("Nhà nguyện trên đồi"), "shipper", "", Lang.T("Bạn thắp một cây đèn cầy, cầu cho mai đường bớt kẹt, khách đừng bom hàng. Hình như có ai đứng sau lưng nói nhỏ \"Amen\", quay lại thì không thấy ai. (Tỉnh táo, +4 sức khỏe)"));
                }), (Lang.T("Thôi"), null));
        }

        public static void ChapelSit(Game g)
        {
            g.Skip(15);
            bool late = g.Hour >= 21;
            if (late) GhostAlbum.Shoot(g, "choir");
            if (late && !Life.Today("chapel_choir")) { Life.Mark("chapel_choir"); Needs.Buff("vui"); Life.Soul(g, 1); }
            Life.Say(g, Lang.T("Nhà nguyện trên đồi"), late ? "ma-xanh" : "shipper", late ? Lang.T("Ca đoàn") : "", late
                ? Lang.T("Ca đoàn ma tập bài cho Trung thu: hai cái khăn trắng hát bè, một con ma xanh đệm đàn. Hát lạc tông, mà ai cũng vỗ tay. Bạn vỗ tay theo. (Vui vẻ)")
                : Lang.T("Không có ai. Chỉ có tiếng gió hát qua khe cửa. Ma Mỡ nói ca đoàn tập sau chín giờ tối."));
        }

        // Tiệm Bí Ngô: đồ trang trí phòng trọ (cắt từ bộ Halloween LimeZu, art/src/make_lz_haunt_rooms.py)
        static readonly (string id, int price)[] Goods = { ("mang-nhen", 40000), ("vac-xanh", 250000), ("den-bi-ngo-lon", 180000) };

        static void PumpkinShop(Game g)
        {
            var ch = new List<(string, Action)>();
            foreach (var (id, price) in Goods)
            {
                var f = Array.Find(Town.Furn, z => z.id == id);
                if (f == null) continue;
                bool own = Town.furn.Contains(id);
                ch.Add((own ? f.name + Lang.T(" (đã có)") : f.name + " · " + Data.K(price), () =>
                {
                    if (own) { g.ui.Toast(Lang.T("Có rồi, đang ở phòng trọ")); return; }
                    if (!Life.Spend(g, price)) return;
                    Town.furn.Add(id); Sfx.Play("coin");
                    Life.Say(g, Lang.T("Tiệm Bí Đỏ"), "khach-nu", Lang.T("Cô Tư Bí Đỏ"), f.name + Lang.T(" gói rồi đó. Về treo lên, tối có ma ghé thăm thì đừng la nghen. ") + f.desc);
                }));
            }
            bool hasMask = Life.N("mask_own") > 0, on = Life.N("mask_on") > 0;
            ch.Add((!hasMask ? Lang.T("Mặt nạ bí đỏ · ") + Data.K(60000) : on ? Lang.T("Tháo mặt nạ bí đỏ") : Lang.T("Đội mặt nạ bí đỏ"), () =>
            {
                if (!hasMask) { if (!Life.Spend(g, 60000)) return; Life.Set("mask_own", 1); Sfx.Play("coin"); }
                Life.Set("mask_on", on && hasMask ? 0 : 1);
                g.P.Reskin();
                Life.Say(g, Lang.T("Tiệm Bí Đỏ"), "khach-nu", Lang.T("Cô Tư Bí Đỏ"), Life.N("mask_on") > 0
                    ? Lang.T("Đội vô rồi đó! Chạy xe hay đi bộ gì cũng thành đầu bí, ma trên đồi tưởng con là bà con xa. Vô Biệt thự Bà Bảy là hết bị hù luôn. Xuống phố thì cô cất giùm vô cốp xe.")
                    : Lang.T("Tháo ra rồi. Mặt con cũng dễ thương, mà đầu bí đỏ dễ thương hơn chút xíu."));
            }));
            ch.Add((Lang.T("Mua kẹo bí đỏ ăn liền (15k)"), () =>
            {
                if (!Life.Spend(g, 15000)) return;
                Needs.full = Mathf.Min(100, Needs.full + 8); Needs.Buff("vui");
                Life.Say(g, Lang.T("Tiệm Bí Đỏ"), "khach-nu", Lang.T("Cô Tư Bí Đỏ"), Lang.T("Kẹo bí đỏ nhà làm, ngọt lịm. Ăn xong lưỡi cam lè, chụp hình đăng lên là tưởng bị ma nhập."));
            }));
            ch.Add(Bye);
            Life.Ask(g, Lang.T("Tiệm Bí Đỏ"), "khach-nu", new[] { (Lang.T("Cô Tư Bí Đỏ"), Lang.T("Tiệm mở từ sáu giờ chiều tới khi gà gáy. Đồ trang trí cho phòng ma ám, à không, phòng trọ. Mua về ma trên đồi theo xuống chơi đó nha.")) }, ch.ToArray());
        }
    }
}
