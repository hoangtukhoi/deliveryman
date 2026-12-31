// Bản 1.7 (PLAN_1.7.md): bên trong Biệt thự Bà Bảy (Đồi Sương Mù). 5 phòng nhìn từ trên xuống, shipper đi bộ:
//   Sảnh · Thư viện (trái) · Bếp (phải) · Phòng ngủ (vòm cửa trên) · Hầm (cửa sập trong bếp)
// Chuyện chính "Đơn hàng trễ 30 năm": Bà Bảy (ma) đặt tô hủ tiếu năm 1995, shipper Tư Đèn chạy lên đồi bị lạc trong sương, tới giờ chưa giao.
//   Bà cần muỗng (bếp), đũa (thư viện) để dọn bàn; hóa đơn giấu sau gương (phòng ngủ) ghi tên shipper -> mở cửa hầm -> gặp anh Tư
//   ngồi trong hầm vẫn ôm tô hủ tiếu -> dẫn anh lên sảnh -> giao đơn, Bà Bảy chấm 5 sao. Xong rồi thì mỗi ngày chơi trốn tìm với lũ ma nhỏ.
// Đi lòng vòng thỉnh thoảng bị hù (ma chui lên, chữ "HÙ!", màn hình rung): chỗ quay clip.
// Hình: art/src/make_lz_haunt_rooms.py (Room_Builder + bộ Halloween LimeZu), rooms.json là khung từng món đồ. Tiến độ lưu qua Life.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public interface ITalkScene { } // cảnh có hộp thoại nằm trên (Game.HandleInput, Ui.OverScene)

    public class HauntHouse : IMinigame, ITalkScene
    {
        const int RW = 288, RH = 152, WT = 8, FT = 40, FB = 144, S = 2, OX = (640 - RW * S) / 2, OY = 38;
        const float SPEED = 62;

        class Thing { public string id; public RectInt r; public bool solid; }
        class Room { public string id; public List<Thing> things = new List<Thing>(); public Dictionary<string, string> exits = new Dictionary<string, string>(); public RectInt arch; }
        static Dictionary<string, Room> rooms;

        readonly Game g;
        Room room;
        float x = 144, y = 136, animT, t, scareT = 18, shake, hideT;
        int dir = TopView.UP, frames;
        string msg;
        bool tuFollow;                        // anh Tư đang đi theo
        readonly List<Vector2> trail = new List<Vector2>();
        float trapT = -1;                     // cửa hầm đang mở
        Vector2 scareAt; float scareAge = -1; string scareWord = "";
        readonly HashSet<string> hidden = new HashSet<string>(); // trốn tìm: "phòng:đồ" còn ma nhỏ trốn
        int found;
        bool seeking;

        static string Q => "haunt_q";
        static bool Has(string k) => Life.N("haunt_" + k) > 0;
        static void Set(string k) => Life.Set("haunt_" + k, 1);
        public static bool Done => Life.N("haunt_done") > 0;

        HauntHouse(Game g, string start = "hall")
        {
            this.g = g;
            Load();
            Go(start, "down");
            msg = start == "chapel"
                ? (g.Hour >= 21 ? Lang.T("Ca đoàn ma đang tập hát. Ngồi xuống ghế mà nghe (E)") : Lang.T("Nhà nguyện vắng. Thắp đèn cầy ở bàn thờ, hoặc thử đánh đàn (E)"))
                : Lang.T("Mũi tên: đi · E / Enter: xem đồ, nói chuyện · đi ra cửa dưới để về");
        }

        bool Chapel => room != null && room.id == "chapel";

        // Nhà nguyện trên đồi: một phòng riêng, cùng cách đi lại với biệt thự
        public static void OpenChapel(Game g)
        {
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao")); return; }
            Sfx.Play("select");
            Life.Add("chapel_visits");
            g.ui.minigame = new HauntHouse(g, "chapel");
        }

        static void Load()
        {
            if (rooms != null) return;
            rooms = new Dictionary<string, Room>();
            var ta = Resources.Load<TextAsset>("Art/props/haunt/rooms");
            if (ta == null) return;
            var root = MiniJson.Parse(ta.text) as Dictionary<string, object>; if (root == null) return;
            foreach (var kv in root)
            {
                var d = kv.Value as Dictionary<string, object>;
                var r = new Room { id = kv.Key };
                foreach (var o in MiniJson.L(d, "things"))
                {
                    var td = o as Dictionary<string, object>;
                    r.things.Add(new Thing { id = MiniJson.S(td, "id"), r = new RectInt((int)MiniJson.N(td, "x"), (int)MiniJson.N(td, "y"), (int)MiniJson.N(td, "w"), (int)MiniJson.N(td, "h")), solid = MiniJson.N(td, "solid") > 0 });
                }
                if (d.TryGetValue("exits", out var ex)) foreach (var e in ex as Dictionary<string, object>) r.exits[e.Key] = e.Value as string;
                if (d.TryGetValue("arch", out var a)) { var l = a as List<object>; r.arch = new RectInt(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]), Convert.ToInt32(l[2]), Convert.ToInt32(l[3])); }
                rooms[r.id] = r;
            }
            // Bà Bảy đứng giữa sảnh, anh Tư ngồi trong hầm: điểm bấm riêng (vẽ bằng sprite ma, không nằm trong ảnh phòng)
            if (rooms.TryGetValue("hall", out var hall)) hall.things.Add(new Thing { id = "ba-bay", r = new RectInt(186, 70, 20, 26), solid = true });
            if (rooms.TryGetValue("cellar", out var cel)) cel.things.Add(new Thing { id = "tu", r = new RectInt(168, 92, 20, 24), solid = false });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { rooms = null; }

        // ---------- gõ cửa ngoài đường ----------
        public static void Knock(Game g)
        {
            if (g.orders.active.Count > 0) { g.ui.Toast(Lang.T("Còn đơn đang giao, vô nhà ma rồi ra không kịp đâu")); return; }
            bool first = Life.N("haunt_visits") == 0;
            Life.Ask(g, Lang.T("Biệt thự Bà Bảy"), "ba-bay", new[] { ("", first
                ? Lang.T("Cánh cửa gỗ cao gấp ba người, gõ một cái là nó tự kẽo kẹt mở ra. Bên trong tối om, có mùi nhang với mùi... hủ tiếu? Một giọng bà cụ vọng ra: \"Thằng nhỏ giao hủ tiếu đó hả? Vô đi con, bà chờ con lâu lắm rồi.\"")
                : Done ? Lang.T("Cửa tự mở. Trong nhà vọng ra tiếng cười của Bà Bảy với anh Tư, và tiếng mấy đứa ma nhỏ rượt nhau.") : Lang.T("Cửa tự kẽo kẹt mở ra. \"Vô đi con, tô hủ tiếu của bà sao rồi?\"")) },
                (Lang.T("Bước vào"), () => Open(g)),
                (Lang.T("Thôi, để bữa khác"), null));
        }

        public static void Open(Game g)
        {
            Life.Add("haunt_visits");
            Sfx.Play("select");
            g.ui.minigame = new HauntHouse(g);
        }

        void Leave()
        {
            g.ui.minigame = null;
            g.Skip(Mathf.RoundToInt(t / 6)); // mỗi 6 giây thật trong nhà = 1 phút
            if (tuFollow) g.ui.Toast(Lang.T("Anh Tư sợ ánh đèn đường, lủi về hầm mất rồi"));
        }

        // ---------- phòng, đi lại ----------
        void Go(string id, string from)
        {
            if (!rooms.TryGetValue(id, out room)) return;
            trapT = -1;
            switch (from) // vào từ phía nào thì đứng ở cửa phía đó
            {
                case "left": x = RW - WT - 10; y = 112; dir = TopView.LEFT; break;   // đi sang trái -> xuất hiện ở mép phải phòng mới
                case "right": x = WT + 10; y = 112; dir = TopView.RIGHT; break;
                case "up": x = 144; y = FB - 8; dir = TopView.UP; break;
                case "down": bool fromBed = last == "bed"; x = 144; y = fromBed ? FT + 14 : FB - 8; dir = fromBed ? TopView.DOWN : TopView.UP; break;
                case "cellar": x = 236; y = 84; dir = TopView.DOWN; break;
                case "trap": x = 236; y = 118; dir = TopView.UP; break;
            }
            last = id;
            trail.Clear();
            Sfx.Play("click", .5f);
            if (id == "cellar" && Life.N("haunt_cellar") == 0) { Life.Set("haunt_cellar", 1); Talk(Lang.T("Hầm"), "shipper", "", Lang.T("Dưới hầm tối thui, chỉ thấy một vòng sáng quanh chân. Có tiếng ai lẩm bẩm: \"Nhà có cây cười... nhà có cây cười...\"")); }
        }
        string last = "hall";

        bool Free(float px, float py)
        {
            bool sideDoor = py > 96 && py < 128;
            if (px < WT + 5 && !(sideDoor && room.exits.ContainsKey("left"))) return false;
            if (px > RW - WT - 5 && !(sideDoor && room.exits.ContainsKey("right"))) return false;
            bool downDoor = px > 130 && px < 158 && room.exits.ContainsKey("down") && room.id != "kitchen";
            if (py > FB - 2 && !downDoor) return false;
            bool upDoor = room.arch.width > 0 && px > room.arch.x + 6 && px < room.arch.xMax - 6;
            if (py < FT + 10 && !upDoor) return false;
            foreach (var th in room.things)
                if (th.solid && px > th.r.x + 1 && px < th.r.xMax - 1 && py > th.r.yMax - 9 && py < th.r.yMax + 2) return false;
            return true;
        }

        void Move(float dt)
        {
            int mx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), my = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            var v = new Vector2(mx, my);
            if (v.sqrMagnitude == 0) { animT = 0; return; }
            v = v.normalized * SPEED * dt;
            dir = TopView.Dir(v.x, v.y);
            if (Free(x + v.x, y)) x += v.x;
            if (Free(x, y + v.y)) y += v.y;
            animT += dt;
            if (tuFollow && (trail.Count == 0 || Vector2.Distance(trail[trail.Count - 1], new Vector2(x, y)) > 3)) { trail.Add(new Vector2(x, y)); if (trail.Count > 40) trail.RemoveAt(0); }
            // ra cửa
            if (x < WT + 2 && room.exits.TryGetValue("left", out var l)) Go(l, "left");
            else if (x > RW - WT - 2 && room.exits.TryGetValue("right", out var r)) Go(r, "right");
            else if (y > FB + 2 && room.exits.TryGetValue("down", out var d) && room.id != "kitchen") { if (d == "out") Leave(); else Go(d, "down"); }
            else if (y < FT + 4 && room.arch.width > 0 && room.exits.TryGetValue("up", out var u)) Go(u, "up");
        }

        // ---------- đồ trong phòng ----------
        /// <summary>nút to bên phải trên điện thoại: việc làm được với món đang đứng gần</summary>
        public string PadVerb { get { var th = trapT < 0 ? Near() : null; return th == null ? null : Verb(th); } }
        Thing Near()
        {
            Thing best = null; float bd = 26;
            foreach (var th in room.things)
            {
                if (Verb(th) == null) continue;
                float cx = Mathf.Clamp(x, th.r.x, th.r.xMax), cy = Mathf.Clamp(y, th.r.y, th.r.yMax + 6);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                if (d < bd) { bd = d; best = th; }
            }
            return best;
        }

        bool Hid(Thing th) => seeking && hidden.Contains(room.id + ":" + th.id);

        string Verb(Thing th)
        {
            if (Hid(th)) return Lang.T("Lục tìm");
            switch (room.id + ":" + th.id)
            {
                case "hall:ba-bay": return Lang.T("Nói chuyện");
                case "hall:sheet-ghost": return Lang.T("Giật khăn");
                case "cellar:tu": return Done ? null : Lang.T("Nói chuyện");
                case "kitchen:cauldron": return Lang.T("Khuấy vạc");
                case "kitchen:trapdoor": return Lang.T("Mở cửa hầm");
                case "lib:shelf-1": case "lib:shelf-2": case "lib:shelf-3": return Lang.T("Lục kệ sách");
                case "lib:cat": return Lang.T("Vuốt mèo");
                case "lib:books": return Lang.T("Đọc sách");
                case "bed:mirror": return Lang.T("Soi gương");
                case "bed:tv": return Lang.T("Mở TV");
                case "bed:bed": return Lang.T("Nằm thử");
                case "bed:coffin-1": case "bed:coffin-2": return Lang.T("Gõ quan tài");
                case "cellar:ladder": return Lang.T("Leo lên bếp");
                case "hall:paint1": case "hall:paint2": case "hall:paint3": return Lang.T("Xem tranh");
                case "chapel:altar": return Lang.T("Thắp đèn cầy");
                case "chapel:organ": return Lang.T("Đánh đàn");
                case "chapel:harp": return Lang.T("Gảy đàn hạc");
                case "chapel:window": case "chapel:window2": return Lang.T("Ngắm trăng");
            }
            if (Chapel && th.id.StartsWith("pew")) return Lang.T("Ngồi nghe");
            return seeking && (th.solid || th.id.StartsWith("shelf") || th.id == "rug") ? Lang.T("Lục tìm") : null;
        }

        void Talk(string title, string face, string who, string text, Action then = null) => Life.Say(g, title, face, who, text, then);
        void Ba(string text, Action then = null) => Talk(Lang.T("Bà Bảy"), "ba-bay", Lang.T("Bà Bảy"), text, then);
        void Tu(string text, Action then = null) => Talk(Lang.T("Anh Tư Đèn"), "anh-tu", Lang.T("Anh Tư"), text, then);
        void Me(string text) => Talk(Lang.T("Biệt thự Bà Bảy"), "shipper", "", text);

        void Use(Thing th)
        {
            Sfx.Play("select");
            if (seeking && Hid(th)) { Found(th); return; }
            switch (room.id + ":" + th.id)
            {
                case "hall:ba-bay": BaBay(); return;
                case "hall:sheet-ghost": Me(Lang.T("Giật cái khăn trắng ra: bên trong trống trơn. Quay lại thì cái khăn đã trùm lại y chỗ cũ.")); return;
                case "cellar:tu": AnhTu(); return;
                case "kitchen:cauldron":
                    if (!Has("muong")) { Set("muong"); Sfx.Play("coin"); Me(Lang.T("Bạn khuấy vạc canh xanh lè sôi lục bục. Cạch! Đáy vạc có cái muỗng nhôm khắc hai chữ B.B. Muỗng của Bà Bảy! (Có muỗng)")); }
                    else Me(Random.value < .5f ? Lang.T("Canh xanh vẫn sôi, không có lửa. Mùi như canh rau má để ba ngày.") : Lang.T("Một con mắt nổi lên giữa vạc, nháy với bạn một cái rồi chìm xuống."));
                    return;
                case "kitchen:trapdoor":
                    if (!Has("bill")) { Me(Lang.T("Cửa hầm khóa chặt, trên ổ khóa ghi: \"Chỉ mở cho người có giấy tính tiền\". Ma mà cũng đòi giấy tờ.")); return; }
                    trapT = 0; Sfx.Play("click"); return;
                case "cellar:ladder": Go("kitchen", "trap"); return;
                case "lib:shelf-2":
                    if (!Has("dua")) { Set("dua"); Sfx.Play("coin"); Me(Lang.T("Kệ giữa có cuốn \"Hủ tiếu Nam Vang 100 cách nấu\", kẹp trong đó làm dấu trang là... một đôi đũa tre. Đôi đũa của Bà Bảy! (Có đũa)")); }
                    else Me(Lang.T("Toàn sách nấu ăn. Có cuốn \"Nấu cho ma ăn: không cần lửa\"."));
                    return;
                case "lib:shelf-1": case "lib:shelf-3":
                    Needs.Hurt(1); shake = .3f; Sfx.Play("lose", .5f);
                    Me(Random.value < .5f ? Lang.T("Vừa kéo một cuốn ra, cả chồng sách rơi trúng đầu. Cuốn trên cùng tên \"Đừng đụng vô kệ này\".") : Lang.T("Một cuốn sách tự bay ra, lật soạt soạt rồi đóng cái bốp ngay mũi bạn. Thư viện này có thủ thư."));
                    return;
                case "lib:cat": Sfx.Play("click"); Me(Lang.T("Con mèo đen ngẩng đầu, nhìn bạn, rồi nhìn chằm chằm vô kệ sách ở giữa. Nhìn lâu lắm. Mèo ma cũng biết gợi ý.")); return;
                case "lib:books": Me(Lang.T("Sách mở sẵn tới trang: \"Ma không ăn được, ma chỉ hít hơi. Nên đồ cúng phải nóng, nguội là ma đói.\"")); return;
                case "bed:mirror":
                    if (!Has("bill"))
                    {
                        Set("bill"); Scare(new Vector2(x + 16, y - 6), Lang.T("Trong gương có ai đứng sau lưng bạn!"));
                        Talk(Lang.T("Sau tấm gương"), "shipper", "", Lang.T("Quay lại thì không có ai. Lúc gương rung, có tờ giấy vàng khè rơi ra từ sau khung: \"13/7/1995. Một tô hủ tiếu mì thêm trứng, ba ngàn rưỡi. Thằng Tư Đèn chạy Cub đem lên đồi, nhà có cây cười.\" (Có giấy tính tiền: cửa hầm trong bếp mở được)"));
                    }
                    else Me(DoiMa.Masked ? Lang.T("Trong gương là một trái bí đỏ đứng nhìn bạn chằm chằm. Bạn giật mình la lên trước. Trái bí cũng la theo.") : Lang.T("Gương phản chiếu bạn. Ủa, bạn trong gương vừa chớp mắt trước bạn nửa giây."));
                    return;
                case "bed:tv": Sfx.Play("click"); Me(Random.value < .5f ? Lang.T("TV tự mở, đang chiếu lại bản tin thời tiết năm 1995. \"Đêm nay vùng đồi sương mù dày đặc, bà con hạn chế đi lại ban đêm.\"") : Lang.T("Màn hình toàn hột mè, kêu rè rè. Nhìn một hồi thấy như có hình một cái tô.")); return;
                case "bed:bed":
                    if (!Life.Today("haunt_nap")) { Life.Mark("haunt_nap"); g.Skip(30); Needs.Heal(6); }
                    Me(Lang.T("Nệm êm bất ngờ. Bạn chợp mắt nửa tiếng, mơ thấy mình giao hàng cho cả xóm ma, ai cũng chấm năm sao. (+6 sức khỏe)")); return;
                case "bed:coffin-1": case "bed:coffin-2": Sfx.Play("click"); Me(Random.value < .5f ? Lang.T("Cốc cốc. Bên trong gõ lại: cốc cốc cốc. Rồi một giọng ngái ngủ: \"Hết giờ thăm rồi.\"") : Lang.T("Cốc cốc. Im lặng. Rồi tiếng ngáy.")); return;
                case "chapel:altar": DoiMa.ChapelCandle(g); return;
                case "chapel:organ":
                    Sfx.Play("whistle", .6f);
                    if (Random.value < .35f) { Scare(new Vector2(th.r.center.x + 10, th.r.yMax + 4), Lang.T("Bạn đứng dậy rồi mà cây đàn vẫn tự chơi tiếp!")); return; }
                    Talk(Lang.T("Nhà nguyện trên đồi"), "shipper", "", g.Hour >= 21 ? Lang.T("Bạn bấm bừa mấy phím. Ca đoàn ma quay lại nhìn, rồi hát theo luôn, lạc tông còn hơn bạn. Cả nhà nguyện cười rần.") : Lang.T("Đàn cũ kêu rè rè. Phím Đô tự lún xuống trước khi bạn kịp bấm.")); return;
                case "chapel:harp": Sfx.Play("coin", .4f); Talk(Lang.T("Nhà nguyện trên đồi"), "shipper", "", Lang.T("Tưng... Dây đàn rung mãi không dứt, ngân dài như có ai ôm đàn gảy tiếp. Bạn rút tay về, tiếng đàn vẫn còn.")); return;
                case "chapel:window": case "chapel:window2":
                    Talk(Lang.T("Nhà nguyện trên đồi"), "shipper", "", DoiMa.FullMoon(g) ? Lang.T("Trăng tròn vành vạnh. Dưới nghĩa trang, ma ra đông như đi hội: có con đang đánh cầu lông, có con ngồi chải đầu trên bia mộ.") : Lang.T("Trăng khuyết treo trên đỉnh đồi. Sương bò qua mấy hàng bia mộ, im re.")); return;
                case "hall:paint1": case "hall:paint2": case "hall:paint3": Me(Lang.T("Hai con mắt trong tranh nhìn theo bạn. Bạn bước qua trái, mắt nó qua trái. Bạn bước qua phải... nó nháy mắt.")); return;
            }
            if (Chapel && th.id.StartsWith("pew")) { DoiMa.ChapelSit(g); return; }
            if (seeking) Me(Lang.T("Không có ai trốn ở đây. Có tiếng cười khúc khích ở phòng khác."));
        }

        // ---------- Bà Bảy, anh Tư ----------
        void BaBay()
        {
            int q = Life.N(Q);
            if (DoiMa.Masked && Life.N("mask_babay") == 0) { Life.Set("mask_babay", 1); Ba(Lang.T("Ủa... trái bí đỏ biết đi? À, con đó hả! Đội chi cho nóng. Bà còn tưởng cái lồng đèn của bà nó chạy mất.")); return; }
            if (Done) { Hangout(); return; }
            if (tuFollow) { Finale(); return; }
            if (q == 0)
            {
                Life.Set(Q, 1);
                Ba(Lang.T("Con đem đồ ăn tới hả? Trời ơi, ba chục năm rồi! Bữa đó bà gọi điện ra quán kêu một tô hủ tiếu mì thêm trứng, thằng nhỏ trong quán nói mười lăm phút là đem tới. Bà chờ tới giờ, chờ tới chết luôn, chết rồi vẫn còn chờ."), () =>
                Ba(Lang.T("Chưa ăn được thì bà chưa đầu thai được, con hiểu hông. Mà nhà cửa giờ lộn xộn quá: cái muỗng với đôi đũa của bà đâu mất tiêu, mấy đứa ma nhỏ giấu đi rồi. Con kiếm giùm bà, rồi coi tờ giấy tính tiền hồi đó nó lạc ở đâu.")));
                return;
            }
            string need = (Has("muong") ? "" : Lang.T(" cái muỗng (bếp),")) + (Has("dua") ? "" : Lang.T(" đôi đũa (thư viện),")) + (Has("bill") ? "" : Lang.T(" tờ giấy tính tiền,"));
            if (!Has("bill")) Ba(Lang.T("Còn thiếu") + need.TrimEnd(',') + Lang.T(". Giấy tính tiền hả? Bà nhét đâu đó trong phòng ngủ... bà không dám vô, trong đó có cái kiếng, ma như bà soi kiếng là thấy ghê lắm."));
            else Ba(Lang.T("Tư Đèn! Đúng rồi, thằng nhỏ tên Tư Đèn, chạy chiếc Cub đỏ. Bữa đó sương xuống dày đặc... Hay nó lạc xuống hầm nhà bà? Cửa hầm ở trong bếp đó con.") + (need.Length > 0 ? Lang.T(" Mà nhớ kiếm luôn") + need.TrimEnd(',') + Lang.T(" nghen.") : ""));
        }

        void AnhTu()
        {
            if (Done) { Me(Lang.T("Chỗ anh Tư ngồi ba chục năm còn in dấu đít. Giờ anh lên sảnh ăn hủ tiếu với Bà Bảy rồi.")); return; }
            if (tuFollow) { Tu(Lang.T("Đi trước đi em, anh theo sau. Ba chục năm rồi anh mới thấy đường.")); return; }
            Tu(Lang.T("Ủa... người sống hả? Em ơi cho anh hỏi, nhà có cây cười ở đâu vậy em? Anh chạy vòng vòng trên đồi này hoài, sương dày quá. Tô hủ tiếu của khách anh còn ôm đây nè, chắc nguội rồi..."), () =>
            Life.Ask(g, Lang.T("Anh Tư Đèn"), "anh-tu", new[] { (Lang.T("Anh Tư"), Lang.T("Anh đem tô hủ tiếu này từ năm 1995 mà kiếm hoài không ra nhà khách. Em chỉ đường giùm anh được hông?")) },
                (Lang.T("Nhà có cây cười chính là nhà này! Khách ở ngay trên lầu"), () => { tuFollow = true; trail.Clear(); Sfx.Play("win"); Tu(Lang.T("Trời đất! Ngay trên đầu mà anh kiếm ba chục năm! Dẫn anh lên đi em, khách chờ lâu lắm rồi.")); }),
                (Lang.T("Để em tính đã"), null)));
        }

        void Finale()
        {
            bool table = Has("muong") && Has("dua");
            if (!table) { Ba(Lang.T("Thằng Tư đó hả?! Trời đất... Mà khoan, bàn chưa dọn: còn thiếu") + (Has("muong") ? "" : Lang.T(" cái muỗng") + (Has("dua") ? "" : ",")) + (Has("dua") ? "" : Lang.T(" đôi đũa")) + Lang.T(". Con kiếm giùm bà rồi mình ăn.")); return; }
            tuFollow = false;
            Tu(Lang.T("Dạ... tô hủ tiếu mì thêm trứng của bà Bảy đây. Con xin lỗi bà, con đem trễ... ba mươi năm."), () =>
            Ba(Lang.T("Nguội ngắt! ...Mà thôi, ma đâu có ăn được, ma hít hơi thôi. Hơi của tô hủ tiếu này... thơm thiệt. Thằng nhỏ dễ thương quá, có điều hơi chậm."), () =>
            Ba(Lang.T("Còn con, nhờ con mà bà ăn được bữa này. Nè, cái đèn bí đỏ của bà, con đem về phòng mà treo. Với chút tiền bà để dành từ hồi đó, giờ chắc mất giá rồi, con cầm đỡ."), () =>
            {
                Life.Set("haunt_done", 1); Life.Set(Q, 9);
                Life.Pay(g, 500000); Life.Rep(g, 5); Life.Soul(g, 5);
                Town.furn.Add("den-bi-ngo-lon");
                Sfx.Play("win");
                g.ui.Toast(Lang.T("Đơn hàng trễ nhất lịch sử: 30 năm. +500k, Danh tiếng +5, Đèn bí đỏ của Bà Bảy"));
                Me(Lang.T("Bà Bảy với anh Tư ngồi xuống, kể chuyện hồi đó cười quá trời. Mấy đứa ma nhỏ ló đầu ra từ khắp các phòng, đòi chơi trốn tìm."));
            })));
        }

        void Hangout()
        {
            var ch = new List<(string, Action)>();
            ch.Add((Lang.T("Chơi trốn tìm với mấy đứa ma nhỏ"), () =>
            {
                if (Life.Today("haunt_seek")) { g.ui.Toast(Lang.T("Hôm nay chơi rồi, tụi nhỏ đi ngủ hết rồi")); return; }
                Life.Mark("haunt_seek");
                StartSeek();
            }));
            ch.Add((Lang.T("Ngồi hít hơi hủ tiếu chung"), () =>
            {
                if (!Life.Today("haunt_eat")) { Life.Mark("haunt_eat"); Needs.Buff("vui"); Needs.full = Mathf.Min(100, Needs.full + 5); }
                Tu(Random.value < .5f ? Lang.T("Hồi đó một tô có ba ngàn rưỡi em ơi. Giờ bao nhiêu? Năm chục?! Thôi anh làm ma tiếp cho rồi.") : Lang.T("Em chạy đêm nhớ coi kỹ đường nghen. Đừng có chạy đại vô sương mù như anh."));
            }));
            ch.Add((Lang.T("Chụp hình kỷ niệm với Bà Bảy"), () => { GhostAlbum.Shoot(g, "babay"); Ba(Lang.T("Chụp đi con! Bà đứng đây, thằng Tư đứng kế. ...Tấm này mà đem rửa ra chắc chỉ thấy cái ghế trống, mà thôi, bà biết là có bà trong đó.")); }));
            ch.Add((Lang.T("Chào rồi đi"), null));
            Life.Ask(g, Lang.T("Bà Bảy"), "ba-bay", new[] { (Lang.T("Bà Bảy"), Lang.T("Con tới chơi đó hả! Thằng Tư nó ở luôn đây rồi, ngày nào cũng ngồi ăn hủ tiếu với bà. Tụi nhỏ cứ đòi chơi trốn tìm với con hoài.")) }, ch.ToArray());
        }

        // ---------- trốn tìm: 5 ma nhỏ trốn sau đồ đạc khắp nhà, 120 giây ----------
        void StartSeek()
        {
            hidden.Clear(); found = 0; seeking = true; hideT = 120;
            var pool = new List<string>();
            foreach (var r in rooms.Values)
                if (r.id != "hall" && r.id != "chapel")
                    foreach (var th in r.things) if (th.solid) pool.Add(r.id + ":" + th.id);
            for (int i = 0; i < 5 && pool.Count > 0; i++) { int k = Random.Range(0, pool.Count); hidden.Add(pool[k]); pool.RemoveAt(k); }
            msg = Lang.T("Trốn tìm! 5 con ma nhỏ trốn sau đồ đạc khắp nhà. 120 giây!");
            Sfx.Play("select");
        }

        void Found(Thing th)
        {
            hidden.Remove(room.id + ":" + th.id);
            found++;
            Sfx.Play("coin");
            Scare(new Vector2(th.r.center.x, th.r.yMax - 4), Lang.T("Ú òa! Bị bắt rồi!"), false);
            msg = Lang.T("Tìm được ") + found + Lang.T("/5 con ma nhỏ!");
            if (found >= 5) EndSeek(true);
        }

        void EndSeek(bool win)
        {
            seeking = false; hidden.Clear();
            if (win) { Life.Pay(g, 100000); Needs.Buff("vui"); Life.Add("haunt_seek_win"); Sfx.Play("win"); }
            Ba(win ? Lang.T("Tìm ra hết rồi! Tụi nhỏ phục con sát đất. Nè, tiền lì xì của bà. (+100k)") : Lang.T("Hết giờ! Tìm được ") + found + Lang.T(" đứa. Mấy đứa còn lại trốn kỹ quá, giờ ngủ quên trong đó luôn rồi."));
        }

        // ---------- hù ----------
        void Scare(Vector2 at, string text, bool count = true)
        {
            scareAt = at; scareAge = 0; shake = .45f; scareWord = count ? Lang.T("HÙ!") : Lang.T("Ú òa!");
            Sfx.Play("lose", .7f);
            if (count) Life.Add("haunt_scared");
            msg = text;
        }

        // ---------- vẽ ----------
        public void Key(int n)
        {
            if (g.ui.modal != null) return;
            if (n == -1 || n == -2) { var th = Near(); if (th != null) Use(th); }
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            bool live = u.modal == null;
            if (live)
            {
                t += dt;
                if (trapT < 0) Move(dt); else animT = 0;
                if (u.minigame != this) return; // vừa ra khỏi nhà
                if (Inp.Down(K.E)) { var th = Near(); if (th != null) Use(th); }
                if (u.minigame != this) return;
                // thỉnh thoảng bị hù khi đang đi (ma chui lên ngay trước mặt)
                if ((scareT -= dt) <= 0 && animT > 0 && !seeking && !Chapel)
                {
                    scareT = Random.Range(22f, 45f);
                    if (DoiMa.Masked) { msg = Random.value < .5f ? Lang.T("Một con ma chui lên định hù, thấy cái đầu bí đỏ, nó gật đầu chào như người quen rồi lặn mất.") : Lang.T("Có con ma lướt ngang, vỗ vai: \"Ê đầu bí, khuya nay xuống hầm chơi nha!\""); Life.Add("mask_fooled"); }
                    else
                    {
                        var at = new Vector2(Mathf.Clamp(x + (dir == TopView.LEFT ? -24 : dir == TopView.RIGHT ? 24 : 0), 20, RW - 20), Mathf.Clamp(y + (dir == TopView.UP ? -20 : dir == TopView.DOWN ? 18 : 0), FT + 20, FB - 4));
                        Scare(at, Random.value < .5f ? Lang.T("HÙ!!! Một con ma chui lên ngay trước mặt!") : Lang.T("Á! Có cái gì lạnh lạnh vừa lướt qua cổ!"));
                    }
                }
                if (seeking && (hideT -= dt) <= 0) EndSeek(false);
                if (trapT >= 0 && (trapT += dt) > 1.4f) { trapT = -1; Go("cellar", "cellar"); }
            }
            if (scareAge >= 0) scareAge += dt;
            if (shake > 0) shake -= dt;

            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, new Color32(58, 58, 80, 255));
            int sx = shake > 0 ? Random.Range(-4, 5) : 0, sy = shake > 0 ? Random.Range(-3, 4) : 0;
            int ox = OX + sx, oy = OY + sy;
            TopView.Blit(c, Art.Img("props/haunt/room-" + room.id), ox + RW, oy + RH * S, S);
            if (room.id == "kitchen" && trapT >= 0) // cửa hầm mở ra (khung động LimeZu)
            {
                var tr = room.things.Find(z => z.id == "trapdoor");
                var sheet = Art.Img("props/haunt/trapdoor");
                int k = Mathf.Clamp((int)(trapT / 1.4f * (sheet.w / 48)), 0, sheet.w / 48 - 1);
                TopView.Blit(c, sheet.Sub(k * 48, 0, 48, sheet.h), ox + (tr.r.x + tr.r.width / 2) * S, oy + (tr.r.yMax + 2) * S, S);
            }

            // người, ma: vẽ theo thứ tự chân từ trên xuống
            var who = new List<(float y, Action draw)>();
            int fr = animT > 0 ? (int)(animT * 8) % 4 : 1;
            who.Add((y, () => TopView.Person(c, DoiMa.Me, dir, fr, ox + Mathf.RoundToInt(x * S), oy + Mathf.RoundToInt(y * S))));
            float bob = Mathf.Sin(t * 2.4f) * 3;
            if (room.id == "hall")
            {
                who.Add((96, () => Ghost(c, "ped-ghost", ox + 196 * S, oy + 96 * S - (int)bob)));
                if (Done) who.Add((98, () => Ghost(c, "ped-ghostship", ox + 220 * S, oy + 98 * S + (int)bob)));
            }
            if (Chapel && g.Hour >= 21) // ca đoàn ma: hai bên bàn thờ, thêm một con ngồi đàn
            {
                who.Add((74, () => Ghost(c, "ped-ghost", ox + 94 * S, oy + 74 * S - (int)bob)));
                who.Add((74, () => Ghost(c, "ped-ghostg", ox + 194 * S, oy + 74 * S + (int)bob)));
                who.Add((80, () => Ghost(c, "ped-ghost", ox + 34 * S, oy + 80 * S - (int)(bob * .5f), TopView.UP)));
            }
            if (room.id == "cellar" && !Done && !tuFollow) who.Add((116, () => Ghost(c, "ped-ghostship", ox + 178 * S, oy + 116 * S - (int)bob, TopView.LEFT)));
            if (tuFollow && trail.Count > 12)
            {
                var p = trail[trail.Count - 12];
                who.Add((p.y, () => Ghost(c, "ped-ghostship", ox + Mathf.RoundToInt(p.x * S), oy + Mathf.RoundToInt(p.y * S) - (int)bob)));
            }
            who.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var w in who) w.draw();

            // ma hù / ma nhỏ bị bắt: khung ma chui lên của LimeZu
            if (scareAge >= 0)
            {
                var rise = Art.Img("props/m6-ghostrise");
                int n = rise.w / 32, k = (int)(scareAge * 11);
                if (k >= n) scareAge = -1;
                else TopView.Blit(c, rise.Sub(k * 32, 0, 32, rise.h), ox + Mathf.RoundToInt(scareAt.x * S), oy + Mathf.RoundToInt(scareAt.y * S) + 10, 3);
                if (scareAge >= 0 && scareAge < .9f) c.TextOutlined(u.F12, scareWord, ox + Mathf.RoundToInt(scareAt.x * S), Mathf.Max(48, oy + Mathf.RoundToInt(scareAt.y * S) - 170), Pal.RedLight);
            }

            if (scareAge >= 0 && scareAge < .1f && scareWord == Lang.T("HÙ!")) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.White, 110)); // chớp trắng lúc bị hù
            // tối: hầm chỉ thấy vòng sáng quanh người, phòng khác âm u
            int px = ox + Mathf.RoundToInt(x * S), py = oy + Mathf.RoundToInt(y * S) - 20;
            c.Darken(room.id == "cellar" ? .9f : Chapel ? .3f : .38f, px, py, room.id == "cellar" ? 80 : Chapel ? 240 : 190);

            // nhãn đồ gần nhất
            var near = live ? Near() : null;
            if (near != null)
            {
                int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4f)) * -3);
                int cx = ox + (near.r.x + near.r.width / 2) * S, ty = Mathf.Max(52, oy + near.r.y * S - 18);
                Ui.Arrow(c, cx, ty + ab, false);
                c.TextOutlined(u.F10, Verb(near), cx, ty + ab - 14, Pal.White, 1);
            }

            // bảng gỗ: tên phòng, tiến độ
            GridShop.Wood(c, 8, 2, Ui.SW - 16, 30);
            c.TextOutlined(u.F12, Chapel ? Lang.T("Nhà nguyện trên đồi") : Lang.T("Biệt thự Bà Bảy · ") + RoomName(room.id), 20, 7, Pal.White, 0);
            string got = (Has("muong") ? Lang.T(" muỗng") : "") + (Has("dua") ? Lang.T(" đũa") : "") + (Has("bill") ? Lang.T(" giấy tính tiền") : "") + (tuFollow ? Lang.T(" anh Tư") : "");
            string prog = Chapel ? (g.Hour >= 21 ? Lang.T("Ca đoàn ma đang tập") : Lang.T("Ca đoàn tập sau 21h")) : seeking ? Lang.T("Trốn tìm: ") + found + "/5 · " + Mathf.CeilToInt(hideT) + "s"
                : Done ? Lang.T("Hủ tiếu đã giao, Bà Bảy ưng bụng") : Life.N(Q) == 0 ? "" : Lang.T("Đã có:") + (got.Length > 0 ? got : Lang.T(" chưa gì"));
            c.TextOutlined(u.F10, prog, Ui.SW - 20, 10, Pal.WallYLight, 2);
            u.Nine("panel", 8, Ui.SH - 20, Ui.SW - 16, 18);
            c.Text(u.F10, u.Fit(u.F10, msg, Ui.SW - 40), Ui.SW / 2, Ui.SH - 18, Pal.Outline, 1);
        }

        static void Ghost(Canvas32 c, string kind, int x, int feet, int dir = TopView.DOWN) => TopView.Person(c, kind, dir, 1, x, feet);

        static string RoomName(string id) => id == "hall" ? Lang.T("Sảnh") : id == "lib" ? Lang.T("Thư viện") : id == "kitchen" ? Lang.T("Bếp") : id == "bed" ? Lang.T("Phòng ngủ") : Lang.T("Hầm");

        // Shot: đứng ở phòng nào, chỗ nào
        public static HauntHouse Test(Game g, string id, float tx, float ty)
        {
            var h = new HauntHouse(g);
            h.Go(id, "down"); h.x = tx; h.y = ty;
            g.ui.minigame = h;
            return h;
        }
        public static void TestChapel(Game g) { OpenChapel(g); }
        public void TestSeek() { StartSeek(); }
        public void TestFollow() { tuFollow = true; for (int i = 0; i < 20; i++) trail.Add(new Vector2(x + 20 - i, y)); }
        public void TestScare() { Scare(new Vector2(x + 30, y - 4), Lang.T("HÙ!!! Một con ma chui lên ngay trước mặt!")); scareAge = .62f; shake = 5f; }
    }
}
