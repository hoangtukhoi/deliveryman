// Phòng trọ (PLAN_DOISONG.md mục 9): một phòng nhìn từ trên xuống, shipper đi bộ.
// Mặc định chỉ có giường (chiếu) và bếp ga mini. Click vào đồ vật (hoặc đứng gần bấm E) để dùng; click sàn để đi tới.
// Đồng hồ và độ no vẫn chạy khi ở trong nhà; nấu, ngủ thì tua nhanh. Nền: art/final/props/home-room.png (Gemini, xử lý bằng art/src/make_home_room.py); thiếu ảnh thì vẽ tạm bằng code.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class HomeScene
    {
        class Thing { public string name, verb; public RectInt rect; public Vector2 stand; public Action act; }

        readonly Game g;
        readonly List<Thing> things = new List<Thing>();
        static Img bg, bg2, room;
        // Vẽ theo Art Bible: phòng ghép ở px art 1x (1/3 toạ độ logic 640x360) rồi phóng 2 lần ra giữa màn,
        // cùng cỡ điểm với người; phòng chiếm 2/3 màn cho đúng tỉ lệ người. Logic đi lại vẫn dùng toạ độ 640x360.
        const int KD = 3, Z = 2, OX = (640 - 640 / KD * Z) / 2, OY = (360 - 360 / KD * Z) / 2;
        static int SX(float v) => OX + Mathf.RoundToInt(v * Z / KD);
        static int SY(float v) => OY + Mathf.RoundToInt(v * Z / KD);
        static RectInt SR(RectInt r) => new RectInt(SX(r.x), SY(r.y), r.width * Z / KD, r.height * Z / KD);
        static readonly List<int> winPx2 = new List<int>();
        float x = 336, y = 290, animT;
        int dir = TopView.UP;
        Vector2? goal; List<Vector2> way; Vector2 wayTo; int wayI;

        // ---------- đồ xài được (Toys.cs) ----------
        /// <summary>đang làm gì đó tại chỗ (chạy bộ, nâng tạ, nằm lều): đứng yên một chỗ, bấm hướng hay chạm bất kỳ là thôi</summary>
        public class Doing { public Action<Canvas32> draw; public Vector2 at; public float layer = -1, walk, len = 3; public int dir; public bool hide, sit, lie; public string stop; public Action<float> tick; public Func<float, int> bob; public Func<string> label; public Action end; }
        Doing doing; float doT, lungeT; Vector2 back, lungeD; string noteTx;
        public Vector2 Feet => new Vector2(x, y);
        public Vector2 Head => new Vector2(x, y - 98 - (doing?.bob == null ? 0 : doing.bob(doT) * 3));
        public float DoneFor => doT;
        public bool Busy => doing != null;
        public void Begin(Doing d) { EndDoing(); doing = d; doT = 0; back = Feet; x = d.at.x; y = d.at.y; dir = d.dir; goal = null; pending = null; animT = 0; }
        public void EndDoing() { var d = doing; if (d == null) return; doing = null; x = back.x; y = back.y; animT = 0; d.end?.Invoke(); }
        /// <summary>chồm tới một cái (đấm bao cát)</summary>
        public void Lunge(Vector2Int to) { lungeT = .18f; lungeD = (new Vector2(to.x, to.y) - Feet).normalized; dir = TopView.Dir(lungeD.x, lungeD.y); }
        /// <summary>mẩu giấy gỗ dưới màn: xài món đó thì thấy gì</summary>
        /// <summary>mẩu giấy không gắn với món đồ nào (mèo ghé phòng)</summary>
        public void Say(string head, string s, float sec) { note = new FurnDef { id = "", name = head }; noteTx = s; noteT = sec; TestLong(s, 332); }
        void TestLong(string s, int w) { if (Shot.On && s != null && Art.F10.Wrap(s, w).Count > 3) Shot.Cut(s); }
        public void Tell(string key, string s, float sec) { var f = Town.Def(key); if (f == null) return; note = f; noteTx = s; noteT = sec; TestLong(s, 332); }

        // ---------- màn nhạc cụ nhìn vô phòng: chép một khung quanh món đồ, đúng cỡ điểm của phòng ----------
        string peekKey; RectInt peekR; Img peek;
        public void PeekAt(string key, int w = 0, int h = 0)
        {
            var it = key == null ? null : Room.Items().Find(z => z.key == key); peekKey = it == null ? null : key; peek = null; if (it == null) return;
            var p = it.Pos; peekR = new RectInt(Mathf.Clamp(SX(p.x) - w / 2, OX, OX + 426 - w), Mathf.Clamp(SY(p.y) - it.im.h - h / 2, OY, OY + 240 - h), w, h);
        }
        /// <summary>vẽ khung đó vào màn (viền ngoài thêm 2 điểm), trả về chỗ món đồ đang nằm trong khung</summary>
        public RectInt PeekDraw(Canvas32 c, int x, int y)
        {
            if (peekKey == null) return default; c.Fill(x, y, peekR.width + 4, peekR.height + 4, Pal.Outline); if (peek != null) c.Blit(peek, x + 2, y + 2);
            var it = Room.Items().Find(z => z.key == peekKey); if (it == null) return default; var p = it.Pos;
            return new RectInt(OX + (p.x / 3 - it.im.w / 2) * Z - peekR.x + x + 2, OY + (p.y / 3 - it.im.h) * Z - peekR.y + y + 2, it.im.w * Z, it.im.h * Z);
        }
        void PeekTake(Canvas32 c) { if (peek == null) peek = new Img(peekR.width, peekR.height); for (int j = 0; j < peekR.height; j++) Array.Copy(c.buf, (peekR.y + j) * Ui.SW + peekR.x, peek.px, j * peekR.width, peekR.width); }
        /// <summary>trong lúc mở màn nhạc cụ: mèo vẫn đi lại, đồ vẫn rung</summary>
        public void Idle(float dt) { if (roof != null) { roof.Idle(dt); return; } RoomCats.Update(dt, Free, false); CatGuest.Update(g, dt, Free, true); Toys.Tick(g, dt); lungeT -= dt; }
        /// <summary>chỗ trống sát hông món đồ (nâng tạ: đứng kế bên chứ đừng che)</summary>
        public Vector2 Side(Room.Item it) { var p = it.Pos; int d = it.im.w * 3 / 2 + 26; foreach (var q in new[] { new Vector2(p.x + d, p.y + 1), new Vector2(p.x - d, p.y + 1) }) if (Free(q.x, q.y)) return q; return Feet; }

        // chỗ đứng cạnh một món đồ; null: bị bít hết
        Vector2? StandBy(Room.Item it)
        {
            var p = it.Pos; int hw = it.im.w * 3 / 2;
            if (it.under) { var mid = new Vector2(p.x, p.y - it.im.h * 3 / 2); if (Free(mid.x, mid.y)) return mid; }
            if (it.wall && Toys.Afar(it.key)) foreach (int d in new[] { 0, -30, 30, -60, 60 }) if (Free(p.x + d, 222)) return new Vector2(p.x + d, 222);
            if (it.wall) { foreach (int d in new[] { 0, -36, 36, -72, 72 }) if (Free(p.x + d, 140)) return new Vector2(p.x + d, 140); return null; }
            foreach (var q in new[] { new Vector2(p.x, p.y + 13), new Vector2(p.x + hw + 15, p.y - 2), new Vector2(p.x - hw - 15, p.y - 2), new Vector2(p.x, p.y - 20) }) if (Free(q.x, q.y)) return q;
            return null;
        }
        void UseToy(string key)
        {
            var it = Room.Items().Find(z => z.key == key); if (it == null) return;
            var p = it.Pos; dir = it.wall ? TopView.UP : Mathf.Abs(p.x - x) < 24 ? p.y <= y ? TopView.UP : TopView.DOWN : p.x > x ? TopView.RIGHT : TopView.LEFT;
            Toys.Use(g, key);
        }
        // bấm trúng món nào: ưu tiên đúng điểm ảnh có hình; ngón tay thì chạm lệch chút cũng được
        Room.Item PickPx(Vector2Int m)
        {
            var l = Room.Items();
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var r = l[i].Rect; if (!r.Contains(m)) continue; int px = Mathf.Min(l[i].im.w - 1, (m.x - r.x) / 3), py = Mathf.Min(l[i].im.h - 1, (m.y - r.y) / 3);
                if (l[i].im.px[py * l[i].im.w + px].a > 0) return l[i];
            }
            if (Pad.On) for (int i = l.Count - 1; i >= 0; i--) if (!l[i].under && l[i].Rect.Contains(m)) return l[i];
            return null;
        }
        // đi tới rồi xài; đứng sẵn kế bên thì xài liền
        void GoUse(Room.Item it)
        {
            var s = StandBy(it); string key = it.key; if (s == null) { UseToy(key); return; }
            if (Vector2.Distance(Feet, s.Value) < 34) { UseToy(key); return; }
            var def = Town.Def(key); if (def != null && Life.N("xt:" + key) < 2) { note = def; noteTx = null; noteT = 9; } // hai lần đầu: trên đường đi thì coi lại chuyện của món đó
            goal = s; pending = new Thing { act = () => UseToy(key) }; Sfx.Play("click", .6f);
        }
        public bool TestUse(string key) { var it = Room.Items().Find(z => z.key == key); if (it == null || Toys.Of(key) == null) return false; var s = StandBy(it); if (s != null) { x = s.Value.x; y = s.Value.y; } UseToy(key); return true; }
        public Func<float, float, bool> TestFree => Free;
        public bool TestStand(string key) { var it = Room.Items().Find(z => z.key == key); return it != null && StandBy(it) != null; }
        public string TestNoteText => note == null ? null : noteTx ?? note.desc;
        Thing pending;
        float stuckT;

        // khung phòng (toạ độ màn 640x360)
        const int L = 96, R = 544, WALL_T = 40, FLOOR_T = 120, B = 312; // chỉ dùng cho nền vẽ tạm
        // phòng LimeZu (art/src/make_home_room_limezu.py): sàn chữ nhật y 120..336, x 30..606; khe cửa ở tường trước x 288..384
        const float FT = 120, FB = 336, FL = 30, FR = 606;
        // giường, tủ, chậu, lịch: khung bấm chạy theo chỗ người chơi kê (RoomEdit.cs)
        static RectInt Bed { get { if (Town.BedLv == 0) return new RectInt(45, 114, 96, 120); var f = System.Array.Find(Town.Furn, d => d.bed == Town.BedLv); var p = Room.At(f); int h = f.bed == 2 ? 120 : 81; return new RectInt(p.x - 48, p.y - h, 96, h); } }
        static readonly RectInt Stove = new RectInt(462, 84, 144, 75), Door = new RectInt(288, 318, 96, 42);
        static RectInt Furn { get { var p = Room.At(Room.BOX, 438, 156); return new RectInt(p.x - 24, p.y - 72, 48, 72); } } // thùng xốp / tủ lạnh, trái tủ bếp
        // bản 2.1: phòng chính và tới 3 phòng thuê thêm nằm thành dãy, thông nhau bằng khe cửa ở hai vách hông (Market.Rooms, Room.cur)
        static bool Main => Room.cur == 0; // giường, bếp, tủ, chậu cây, khách, hàng mới chở tới: chỉ có ở phòng chính
        static bool GapL => Room.cur > 0;
        static bool GapR => Room.cur < Market.Rooms;
        static readonly RectInt SideL = new RectInt(3, 180, 30, 84), SideR = new RectInt(603, 180, 30, 84);
        static readonly RectInt GoL = new RectInt(8, 150, 84, 28), GoR = new RectInt(548, 150, 84, 28); // nút sang phòng bên, ngoài lề (điện thoại: chỉ hiện lúc kê đồ)
        static readonly RectInt Win = new RectInt(264, 24, 132, 81); // cửa sổ: điểm kính màu Night đổi theo màu trời
        static readonly List<int> winPx = new List<int>();
        static RectInt PotR { get { var p = Room.At(Room.POT, 330, 150); return new RectInt(p.x - 24, p.y - 96, 48, 96); } } // chậu cây dưới cửa sổ (Pot.cs), đáy ở y 150

        public HomeScene(Game g)
        {
            this.g = g;
            LoadBg();
            Room.cur = 0;
            BuildThings();
            RoomCats.Enter(Free);
            Guests.Seat(Free);
            BuildThings(); // khách ngồi rồi mới biết chỗ trống cho kiện hàng
        }

        static void LoadBg()
        {
            if (bg == null)
            {
                bg = Art.Has("props/home-room") ? Art.Img("props/home-room") : Bake();
                bg2 = Art.Has("props/home-room2") ? Art.Img("props/home-room2") : null;
                if (bg2 != null)
                {
                    room = new Img(bg2.w, bg2.h);
                    winPx2.Clear();
                    for (int j = Win.y / KD; j < Win.yMax / KD; j++)
                        for (int i = Win.x / KD; i < Win.xMax / KD; i++)
                        {
                            var p = bg2.px[j * bg2.w + i];
                            if (p.r == Pal.Night.r && p.g == Pal.Night.g && p.b == Pal.Night.b) winPx2.Add(j * bg2.w + i);
                        }
                }
                winPx.Clear();
                for (int j = Win.y; j < Win.yMax; j++)
                    for (int i = Win.x; i < Win.xMax; i++)
                    {
                        var p = bg.px[j * bg.w + i];
                        if (p.r + p.g + p.b < 150) winPx.Add(j * bg.w + i);
                    }
            }
        }

        // chỗ đứng cạnh món đồ: lấy chỗ ưu tiên nếu trống, không thì tìm chỗ trống quanh khung
        Vector2 StandAt(RectInt r, Vector2 want)
        {
            if (Free(want.x, want.y)) return want;
            var l = new[] { new Vector2(r.xMax + 18, r.yMax - 20), new Vector2(r.x - 18, r.yMax - 20), new Vector2(r.x + r.width / 2, r.yMax + 14), new Vector2(r.x + r.width / 2, r.y - 10), new Vector2(r.xMax + 18, r.y + 30), new Vector2(r.x - 18, r.y + 30) };
            foreach (var p in l) if (Free(p.x, p.y)) return p;
            return want;
        }

        void BuildThings()
        {
            things.Clear(); SpotBoxes();
            if (GapL) things.Add(new Thing { name = Market.RoomName(Room.cur - 1), verb = Lang.T("Qua ") + Market.Low(Market.RoomName(Room.cur - 1)), rect = SideL, stand = new Vector2(48, 228), act = () => Go(Room.cur - 1) });
            if (GapR) things.Add(new Thing { name = Market.RoomName(Room.cur + 1), verb = Lang.T("Qua ") + Market.Low(Market.RoomName(Room.cur + 1)), rect = SideR, stand = new Vector2(588, 228), act = () => Go(Room.cur + 1) });
            else if (Market.On(g) && Market.Rooms < 3) things.Add(new Thing { name = Lang.T("Vách phòng kế bên"), verb = Lang.T("Thuê phòng kế bên"), rect = SideR, stand = new Vector2(588, 228), act = () => Market.AskRoom(g) });
            if (!Main) { things.Add(new Thing { name = Lang.T("Cửa"), verb = Lang.T("Ra ngoài"), rect = Door, stand = new Vector2(336, 304), act = () => g.LeaveHome() }); return; }
            if (boxN > 0) things.Add(new Thing { name = Lang.T("Hàng mới tới"), verb = Lang.T("Khui hàng") + (boxN > 1 ? " (" + boxN + ")" : ""), rect = BoxR, stand = StandAt(BoxR, new Vector2(BoxR.x - 14, BoxR.yMax - 4)), act = () => UnboxScreen.Open(g) });
            things.Add(new Thing { name = Lang.T("Giường"), verb = Lang.T("Ngủ"), rect = Bed, stand = StandAt(Bed, new Vector2(Bed.xMax + 18, Bed.y + 60)), act = SleepAsk });
            things.Add(new Thing { name = Lang.T("Bếp ga mini"), verb = Lang.T("Nấu ăn"), rect = Stove, stand = new Vector2(Stove.xMax - 24, Stove.yMax + 20), act = Cook });
            if (Kitchen.boxLv > 0)
                things.Add(new Thing { name = Kitchen.BoxName[Kitchen.boxLv], verb = Kitchen.boxLv == 1 ? Lang.T("Mở thùng") : Lang.T("Mở tủ"), rect = Furn, stand = StandAt(Furn, new Vector2(Furn.x + Furn.width / 2, Furn.yMax + 20)), act = () => { GridShop.OpenBag(g); Sfx.Play("select"); } });
            if (Room.Shown("lich"))
            {
                var lp = Room.At(System.Array.Find(Town.Furn, d => d.id == "lich"));
                things.Add(new Thing { name = Lang.T("Lịch treo tường"), verb = Lang.T("Xem lịch"), rect = new RectInt(lp.x - 18, lp.y - 39, 36, 39), stand = StandAt(new RectInt(lp.x - 18, 84, 36, 40), new Vector2(lp.x, 142)), act = () => { Sfx.Play("select"); Rent.Calendar(g); } });
            }
            if (Life.N("mamo_home") > 0) // bản 1.7: Ma Mỡ dọn về ở, bay lơ lửng góc phải phòng
                things.Add(new Thing { name = Lang.T("Ma Mỡ"), verb = Lang.T("Nói chuyện"), rect = new RectInt((int)MaMoAt.x - 30, (int)MaMoAt.y - 66, 60, 66), stand = MaMoAt + new Vector2(-40, 12), act = () => DoiMa.MaMoHome(g) });
            if (CatBowl.On)
            {
                var bp = CatBowl.Pos; var br = new RectInt(bp.x - 24, bp.y - 30, 48, 36);
                things.Add(new Thing { name = Lang.T("Tô của mèo"), verb = Lang.T("Cho mèo ăn"), rect = br, stand = StandAt(br, new Vector2(bp.x - 30, bp.y + 6)), act = StartFeed });
            }
            Pot.Sync(g);
            things.Add(new Thing { name = Lang.T("Chậu cây"), verb = Pot.Verb, rect = PotR, stand = StandAt(PotR, new Vector2(PotR.x - 14, PotR.yMax - 6)), act = () => Pot.Use(g) });
            things.Add(new Thing { name = Lang.T("Cửa"), verb = Lang.T("Ra ngoài"), rect = Door, stand = new Vector2(336, 304), act = () => g.LeaveHome() });
        }

        // ---------- kiện hàng Chợ Đồ Cũ chờ khui: dựng gần cửa, chỗ nào trống ----------
        int boxN; Vector2Int boxAt;
        static Img BoxImg(int n) => Art.Img(n > 1 ? "props/kien221" : "props/kien21");
        RectInt BoxR { get { var im = BoxImg(boxN); return new RectInt(boxAt.x - im.w * 3 / 2, boxAt.y - im.h * 3, im.w * 3, im.h * 3); } }
        void SpotBoxes()
        {
            boxN = Main && Market.On(g) && Art.Has("props/kien21") ? Market.Boxes().Count : 0;
            if (boxN == 0) return;
            var im = BoxImg(boxN); int w = im.w * 3; boxAt = new Vector2Int(438, 321);
            foreach (var p in new[] { new Vector2Int(438, 321), new Vector2Int(234, 321), new Vector2Int(498, 321), new Vector2Int(174, 321), new Vector2Int(438, 279), new Vector2Int(234, 279), new Vector2Int(336, 240), new Vector2Int(438, 228), new Vector2Int(234, 228) })
            {
                var r = new RectInt(p.x - w / 2, p.y - 36, w, 36); bool bad = Guests.Now != null && Guests.seat != Vector2.zero && new RectInt((int)Guests.seat.x - 26, (int)Guests.seat.y - 78, 52, 84).Overlaps(new RectInt(p.x - w / 2, p.y - im.h * 3, w, im.h * 3)); // đừng che khách
                foreach (var it in Room.Items(0)) if (!it.wall && !it.under && it.Rect.Overlaps(r)) { bad = true; break; }
                if (!bad) { boxAt = p; break; }
            }
        }

        // ---------- sân thượng (SanThuong.cs) ----------
        RoofScene roof;
        public RoofScene Top => roof;
        public bool CanRoof => Main && !edit && !feed && Roof.On(g) && Roof.Open;
        public void GoRoof() { if (!CanRoof) return; EndDoing(); g.ui.phoneOpen = false; goal = null; pending = null; animT = 0; note = null; noteTx = null; labelThing = null; g.fade = .8f; Sfx.Play("click", .6f); roof = new RoofScene(g, this); }
        public void LeaveRoof() { if (roof == null) return; roof = null; note = null; noteTx = null; Toys.Leave(); g.fade = .8f; Sfx.Play("click", .6f); BuildThings(); }

        /// <summary>bước qua phòng bên</summary>
        public void Go(int k)
        {
            if (roof != null) LeaveRoof();
            if (k < 0 || k > Market.Rooms || k == Room.cur) return;
            EndDoing(); Toys.Leave(); bool right = k > Room.cur; Room.cur = k; goal = null; pending = null; animT = 0; labelThing = null; note = null; look = -1; pvRoom = -1;
            x = right ? 60 : 576; y = 228; dir = right ? TopView.RIGHT : TopView.LEFT; g.fade = .8f;
            BuildThings();
            if (!Free(x, y)) { x = 336; y = 296; }
            RoomCats.Follow(new Vector2(x + (right ? 54 : -54), y + 8), Free); // mèo lon ton theo qua, chạy trước một chút cho khỏi che người
            Sfx.Play("click", .6f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bg = null; bg2 = null; room = null; mamoFr = null; pvRoom = -1; foreach (var l in looks) l.im = null; }

        static readonly Vector2 MaMoAt = new Vector2(570, 280);
        static Img[] mamoFr;
        public static float mamoOfs; // Shot: dời chu kỳ để chụp lúc đang chơi với mèo

        // vẽ sau lớp tối: ma tự phát sáng
        static void DrawMaMo(Canvas32 c)
        {
            if (!Main || Life.N("mamo_home") == 0 || !Art.Has("props/m6-mamo")) return;
            if (mamoFr == null) { var im = Art.Img("props/m6-mamo"); mamoFr = new Img[im.w / 32]; for (int i = 0; i < mamoFr.Length; i++) mamoFr[i] = im.Sub(i * 32, 0, 32, im.h); }
            int f = (int)(Film.Now * 10) % mamoFr.Length, bob = Mathf.RoundToInt(Mathf.Sin(Film.Now * 2) * 4);
            // có mèo thì lâu lâu bay qua chơi với mèo: chu kỳ 24 giây (bay qua 3s, chơi 7s, bay về 3s, nghỉ ở góc)
            var at = MaMoAt; bool face = true;
            if (RoomCats.First(out var cat))
            {
                var to = new Vector2(cat.x + 30, cat.y - 6);
                float k = Mathf.Repeat(Film.Now + mamoOfs, 24), u = k < 3 ? k / 3 : k < 10 ? 1 : k < 13 ? 1 - (k - 10) / 3 : 0;
                u = u * u * (3 - 2 * u);
                at = Vector2.Lerp(MaMoAt, to, u) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 30); // bay vòng lên rồi đáp xuống
                face = !(k >= 10 && k < 13); // quay về phía mèo, lúc bay về thì quay phải
                if (k >= 3 && k < 10) bob = Mathf.RoundToInt(Mathf.Sin(Film.Now * 6) * 3); // nhún nhảy chọc mèo
            }
            TopView.Blit(c, mamoFr[f], SX(at.x), SY(at.y) + bob, 2, face);
        }

        public void TestAt(float tx, float ty) { x = tx; y = ty; } // Shot
        public bool CanEdit => bg2 != null && roof == null;
        /// <summary>việc làm được với món đang đứng gần (nút to bên phải trên điện thoại), null nếu không có gì</summary>
        public string TestVerb(float px, float py) { x = px; y = py; return Verb; }
        public string Verb { get { if (roof != null) return roof.Verb; if (doing != null) return doing.stop ?? Lang.T("Nghỉ"); var t = NearThing(); return t == null ? null : t.rect == PotR ? Pot.Verb : t.verb; } }

        // ---------- hành động ----------
        void SleepAsk()
        {
            if (g.Hour >= 18 || RealTime.On) { g.Sleep(false); return; } // bản giờ thật: nằm giờ nào cũng được, giờ phố không nhảy
            var m = new Modal { title = Lang.T("Mới ") + g.Hhmm() + Lang.T(" thôi"), escClose = true };
            m.lines.Add(("", Lang.T("Ngủ bây giờ là bỏ luôn phần còn lại của ngày, sáng mai mới dậy.")));
            m.buttons.Add(Lang.T("1. Ngủ luôn tới sáng mai"));
            m.buttons.Add(Lang.T("2. Thôi, còn sớm"));
            m.cb = c => { if (c == 0) g.Sleep(false); };
            g.ui.Open(m);
        }

        // ---------- nằm giường (bản giờ thật): nằm yên đó, giờ phố chạy tiếp; bước đi hay chạm là ngồi dậy (Needs.cs tính giờ) ----------
        public bool Lying { get; private set; }
        public void LieInBed()
        {
            if (Lying || !Main || roof != null || bg2 == null || !Art.Has("anim/shipper-ngu0/f0")) return;
            int lv = Town.BedLv; var p = lv == 0 ? new Vector2Int(93, 228) : Room.At(Array.Find(Town.Furn, d => d.bed == lv)); float z = 1.2f; // giữa đáy chỗ nằm
            var st = StandAt(Bed, new Vector2(Bed.xMax + 18, Bed.y + 60)); x = st.x; y = st.y;                                                    // ngồi dậy thì đứng cạnh giường
            Begin(new Doing
            {
                at = p, layer = p.y + .5f, dir = TopView.DOWN, len = 1e9f, stop = Lang.T("Ngồi dậy"), end = () => Lying = false,
                draw = c => TopView.Blit(c, Art.Img("anim/shipper-ngu" + lv + "/f" + (int)(Film.Now * 3) % 6), SX(p.x), SY(p.y), Z),
                tick = t => { if ((z -= t) <= 0) { z = 5; Toys.Emo(Toys.ZZZ, () => new Vector2(p.x + (lv == 2 ? 0 : 24), p.y - (lv == 1 ? 78 : 102)), 2.6f); } }
            });
            Lying = true;
        }
        string LieText()
        {
            int m = (int)(Needs.LieH * 60); string s = Needs.LieH >= Needs.REST_H ? Lang.T("Ngủ đủ giấc rồi") : m < 60 ? string.Format(Lang.T("Nằm được {0} phút"), m) : string.Format(Lang.T("Nằm được {0} tiếng"), m / 60);
            return s + (Pad.On ? Lang.T(" · chạm để ngồi dậy") : Lang.T(" · bước đi để ngồi dậy"));
        }

        void Cook()
        {
            if (Rent.Cut) { g.ui.Toast(Lang.T("Dì Nga cúp điện rồi, tối thui không nấu được. Đóng tiền trọ hoặc nối điện tạm ở Trạm biến áp.")); Sfx.Play("lose", .6f); return; }
            g.ui.minigame = new CookScreen(g);
            Sfx.Play("select");
        }

        Thing NearThing()
        {
            Thing best = null;
            float bd = 30;
            if (Main && Guests.Near(new Vector2(x, y), 46)) { var gr = Guests.Rect; return new Thing { name = Guests.Now.name, verb = Guests.Now.name, rect = gr, stand = new Vector2(x, y), act = () => Guests.Talk(g) }; }
            foreach (var t in things)
            {
                float d = Vector2.Distance(new Vector2(x, y), t.stand);
                if (d < bd) { bd = d; best = t; }
            }
            if (best == null && y > 280 && Mathf.Abs(x - 336) < 54) foreach (var t in things) if (t.rect == Door) best = t; // tấm thảm rộng hơn vòng bắt cửa: đứng mép nào cũng ra được
            if (best == null && Toys.On) // món xài được đứng gần nhất
            {
                Room.Item at = null; Vector2 sp = default; bd = 32;
                foreach (var it in Room.Items())
                {
                    if (Toys.Of(it.key) == null || Vector2.Distance(Feet, it.Pos) > 170) continue; var s = StandBy(it); if (s == null) continue;
                    float d = Vector2.Distance(Feet, s.Value); if (d < bd) { bd = d; at = it; sp = s.Value; }
                }
                if (at != null) { string key = at.key; best = new Thing { name = at.name, verb = Toys.Of(key).Verb, rect = at.Rect, stand = sp, act = () => UseToy(key) }; }
            }
            if (best == null && CatGuest.Near(new Vector2(x, y - 30), 40)) { var cp = CatGuest.At; string nm = CatGuest.Now.name; return new Thing { name = nm, verb = nm, rect = new RectInt((int)cp.x - 32, (int)cp.y - 75, 64, 75), stand = cp, act = () => CatGuest.Menu(g) }; }
            if (best == null) // không có đồ nào gần thì xét mèo
            {
                string cid = RoomCats.Near(new Vector2(x, y - 30), 40, out var cp);
                if (cid != null) best = new Thing { name = Cats.Of(cid).name, verb = Cats.Of(cid).name, rect = new RectInt((int)cp.x - 32, (int)cp.y - 75, 64, 75), stand = cp, act = () => CatPet.Menu(g, cid) };
            }
            return best;
        }

        bool Free(float px, float py)
        {
            if (px > Door.x + 12 && px < Door.xMax - 12 && py > FB - 30 && py < FB + 20) return true; // khe cửa: đi xuống là ra
            if (py > 200 && py < 254 && (GapR && px > FR - 14 && px < FR + 26 || GapL && px < FL + 14 && px > FL - 26)) return true; // khe cửa hông
            if (py < FT + 14 || py > FB - 6) return false;
            if (px < FL + 12 || px > FR - 12) return false;
            if (!Main) return true;
            if (Guests.Blocks(px, py)) return false;
            if ((px > Bed.x - 8 && px < Bed.xMax + 8 && py > Bed.y && py < Bed.yMax + 6)) return false;
            if (px > Stove.x - 8 && px < Stove.xMax + 8 && py < Stove.yMax + 8) return false;
            if (Life.N("mamo_home") > 0 && Mathf.Abs(px - MaMoAt.x) < 22 && Mathf.Abs(py - MaMoAt.y) < 14) return false;
            if (px > PotR.x + 4 && px < PotR.xMax - 4 && py > PotR.yMax - 26 && py < PotR.yMax + 8) return false;
            if (Kitchen.boxLv > 0 && px > Furn.x - 8 && px < Furn.xMax + 8 && py > Furn.yMax - 40 && py < Furn.yMax + 8) return false;
            return true;
        }

        /// <summary>đồ đặt dưới sàn phòng đầu, để cảnh giao thừa xếp trước sau với người (y tính theo màn hình)</summary>
        public static void FloorLayers(List<(float y, Action draw)> l, Canvas32 c)
        {
            foreach (var it in Room.Items(0)) { if (it.wall || it.under) continue; var ii = it; var p = it.Pos; int ix = OX + (p.x / 3 - ii.im.w / 2) * Z + ii.im.w * Z / 2, iy = OY + p.y / 3 * Z; l.Add((iy, () => TopView.Blit(c, ii.im, ix, iy, Z))); }
        }
        /// <summary>chỗ trống gần (x, y) nhất trong phòng đầu, vừa một khoảng rộng 2*hw, lên tới y - up, xuống tới y + down (toạ độ màn hình); chật hết thì lấy chỗ đụng đồ ít nhất</summary>
        public static Vector2Int Roomy(int x, int y, int hw, int up, int down)
        {
            var l = new List<RectInt>(); void Put(RectInt r, int d) { r = SR(r); d = Mathf.Min(d, r.height); l.Add(new RectInt(r.x, r.yMax - d, r.width, d)); }
            foreach (var it in Room.Items(0)) if (!it.wall && !it.under) Put(it.Rect, 24);
            Put(Stove, 40); Put(Bed, 999); var best = new Vector2Int(x, y); float bd = 1e9f; int x0 = SX(FL) + hw, x1 = SX(FR) - hw, y0 = SY(FT) + up + 4, y1 = SY(FB) - down - 6;
            for (int cy = y0; cy <= y1; cy += 4) for (int cx = x0; cx <= x1; cx += 4)
            {
                float d = Mathf.Abs(cx - x) + Mathf.Abs(cy - y) * 1.5f; var me = new RectInt(cx - hw, cy - up, hw * 2, up + down);
                foreach (var r in l) { int w = Mathf.Min(me.xMax, r.xMax) - Mathf.Max(me.x, r.x), h = Mathf.Min(me.yMax, r.yMax) - Mathf.Max(me.y, r.y); if (w > 0 && h > 0) d += 40 + w * h * .4f; }
                if (d < bd) { bd = d; best = new Vector2Int(cx / 2 * 2, cy / 2 * 2); }
            }
            return best;
        }

        // mỗi frame khi không có hộp thoại: đi lại, tương tác, thời gian trôi
        public void Update(float dt)
        {
            CupDien.Tick(g, dt);
            if (roof != null) { Quen.Tick(g); Season.RoofTick(g, dt); Market.Tick(g); Xom.Tick(g, dt); if (note != null && (noteT -= dt) <= 0) { note = null; noteTx = null; } roof?.Update(dt); return; }
            RoomCats.Update(dt, Free, feed);
            if (!catIn) { catIn = true; CatGuest.Enter(g, Free); } else CatGuest.Update(g, dt, Free, edit || feed); // mèo ghé phòng (MeoGhe.cs)
            if (!edit && Main) Guests.Update(g, dt, Free);
            if (!edit && !feed) { Quen.Tick(g); Season.RoofTick(g, dt); Market.Tick(g); } // Sim không chạy lúc ở trong phòng
            Xom.Tick(g, dt); Quen.Tick(g);
            if (note != null && (noteT -= dt) <= 0) { note = null; noteTx = null; }
            Toys.Tick(g, dt); lungeT -= dt;
            if (newT > 0) newT -= dt;
            if (edit) { EditUpdate(); return; }
            if (feed) { FeedUpdate(); return; }
            bool ph = g.ui.phoneOpen, click = Inp.Click && !PhoneUI.Over(Inp.Mouse2);
            if (click && ph && Pad.On) { g.ui.phoneOpen = false; Sfx.Play("select"); click = false; } // chạm ra ngoài thì cất máy
            if (!Pad.On && click && GapR && Inp.Hit(GoR, Inp.Mouse2)) { Go(Room.cur + 1); return; }
            if (!Pad.On && click && GapL && Inp.Hit(GoL, Inp.Mouse2)) { Go(Room.cur - 1); return; }
            if (!Pad.On && click && Inp.Hit(PhoneBtn, Inp.Mouse2)) { g.ui.phoneOpen = !ph; Sfx.Play("select"); return; }
            if (CanRoof && (Inp.Down(K.H) || !Pad.On && click && Inp.Hit(GoL, Inp.Mouse2))) { GoRoof(); return; }
            if (CatBowl.On && (Pad.On ? !ph && Inp.Down(K.F) : click && Inp.Hit(FeedBtn, Inp.Mouse2) && !EditBtn.Contains(Inp.Mouse2))) { StartFeed(); return; }
            if (bg2 != null && (Inp.Down(K.R) || !Pad.On && click && Inp.Hit(EditBtn, Inp.Mouse2))) { EndDoing(); g.ui.phoneOpen = false; edit = true; held = null; goal = null; pending = null; animT = 0; note = null; look = -1; Sfx.Play("select"); return; }
            g.AdvanceClock(dt);
            Needs.Update(g, dt, false);

            int mx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), my = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            Vector2 v = new Vector2(mx, my);
            if (doing != null)
            {
                doT += dt; animT = doing.walk > 0 ? animT + dt * doing.walk / 8 : 0; doing.tick?.Invoke(dt);
                if (doing != null && (doT >= doing.len || doT > .3f && (v.sqrMagnitude > 0 || click || Inp.Down(K.E) || Inp.Down(K.Enter) || Inp.Down(K.Brake) || Inp.Down(K.Esc)))) EndDoing();
                return;
            }
            if (goal == null) way = null;
            if (v.sqrMagnitude > 0) { goal = null; pending = null; }
            else if (goal != null)
            {
                if (way == null || wayTo != goal.Value) { wayTo = goal.Value; wayI = 0; way = (RealTime.On ? RoomWalk.Path(Feet, wayTo, Free, true) : null) ?? new List<Vector2> { wayTo }; }
                var d = way[wayI] - Feet; if (d.magnitude < 3 && wayI + 1 < way.Count) d = way[++wayI] - Feet;
                if (d.magnitude < 3 && wayI + 1 >= way.Count) { goal = null; way = null; var p = pending; pending = null; p?.act(); }
                else v = d;
            }
            if (v.sqrMagnitude > 0)
            {
                v = v.normalized * (goal != null ? Mathf.Min(v.magnitude, 140 * dt) : 140 * dt);
                dir = TopView.Dir(v.x, v.y);
                bool moved = false;
                if (Free(x + v.x, y)) { x += v.x; moved = true; }
                if (Free(x, y + v.y)) { y += v.y; moved = true; }
                animT += dt;
                if (!moved && goal != null && (stuckT += dt) > .6f) { goal = null; pending = null; }
                else if (moved) stuckT = 0;
            }
            else animT = 0;

            if (y > Door.y + 14) { g.LeaveHome(); return; } // bước vô cửa kéo là ra đường
            if (GapR && x > FR + 6) { Go(Room.cur + 1); return; }
            if (GapL && x < FL - 6) { Go(Room.cur - 1); return; }
            if (Inp.Down(K.E) || Inp.Down(K.Enter)) NearThing()?.act();
            if (click)
            {
                var ms = Inp.Mouse2;
                if (Inp.Hit(labelRect, ms) && labelThing != null) { labelThing.act(); return; }
                var m = bg2 != null ? new Vector2Int((ms.x - OX) * KD / Z, (ms.y - OY) * KD / Z) : ms;
                if (Main && Guests.Hit(m)) // khách ngồi chơi: lại gần rồi mới nói chuyện
                {
                    if (Guests.Near(new Vector2(x, y), 46)) Guests.Talk(g);
                    else { goal = GuestSpot(); pending = new Thing { act = () => { if (Guests.Now != null) Guests.Talk(g); } }; }
                    return;
                }
                if (CatGuest.Near(m, 32)) { CatGuest.Menu(g); return; }
                { string cid = RoomCats.Near(m, 32, out _); if (cid != null) { CatPet.Menu(g, cid); return; } }
                { var hit = Toys.On ? PickPx(m) : null; if (hit != null && !hit.under && Toys.Of(hit.key) != null) { GoUse(hit); return; } } // món xài được: lại xài (thảm, chiếu thì bấm vô là đi tới, đứng lên rồi bấm E)
                foreach (var t in things)
                    if (t.rect.Contains(m))
                    {
                        if (Vector2.Distance(new Vector2(x, y), t.stand) < 30) t.act();
                        else { goal = t.stand; pending = t; }
                        return;
                    }
                if (Market.On(g)) // bấm vào món đồ: coi lại chuyện của nó
                {
                    var hit = PickPx(m); var def = hit == null ? null : Town.Def(hit.key);
                    if (def != null) { note = def; noteTx = null; noteT = 9; Sfx.Play("click", .6f); if (!hit.under) return; }
                    else note = null;
                    if (m.x > FL && m.x < FR && m.y > FT && m.y < FB) { goal = new Vector2(Mathf.Clamp(m.x, FL + 13, FR - 13), Mathf.Clamp(m.y, FT + 15, FB - 7)); pending = null; }
                    return;
                }
                if (m.x > L && m.x < R && m.y > FLOOR_T && m.y < B) { goal = new Vector2(m.x, m.y); pending = null; }
            }
        }

        // ---------- cho mèo ăn: chọn món ở thanh dưới, bấm từng con ----------
        public bool feed;
        int feedItem = -1; // món đang cầm (chỉ số Bag.Defs)
        static RectInt PhoneBtn => new RectInt(548, CatBowl.On ? 62 : 34, 84, 20);
        static readonly RectInt FeedBtn = new RectInt(548, 34, 84, 20), FeedBar = new RectInt(150, 292, 340, 62);
        readonly List<(RectInt r, int i)> feedRects = new List<(RectInt, int)>();

        public void StartFeed()
        {
            EndDoing(); feed = true; goal = null; pending = null; animT = 0; feedRects.Clear();
            var l = Cats.FoodSlots(); if (!l.Contains(feedItem)) feedItem = l.Count > 0 ? l[0] : -1;
            Sfx.Play("select");
        }

        void FeedUpdate()
        {
            var ms = Inp.Mouse2;
            if (Inp.Down(K.Esc) || !Pad.On && Inp.Click && Inp.Hit(EditBtn, ms)) { feed = false; Sfx.Play("select"); return; }
            var l = Cats.FoodSlots(); if (!l.Contains(feedItem)) feedItem = l.Count > 0 ? l[0] : -1;
            int d = Inp.DigitDown(); if (d >= 0 && d < feedRects.Count) { feedItem = feedRects[d].i; Sfx.Play("click"); }
            if (!Inp.Click) return;
            foreach (var (r, i) in feedRects) if (r.Contains(ms)) { feedItem = i; Sfx.Play("click"); return; }
            if (FeedBar.Contains(ms)) return;
            string id = RoomCats.Near(ToRoom(ms), 44, out _);
            if (id == null) return;
            if (feedItem < 0 && CatBowl.Hungry(id)) { g.ui.Toast(Lang.T("Hết đồ ăn cho mèo. Mua hạt hoặc pate ở Tạp hóa Bảy.")); Sfx.Play("lose", .5f); return; }
            RoomCats.Feed(g, id, feedItem);
        }

        void DrawFeed(Ui u, Canvas32 c)
        {
            var ms = Inp.Mouse2;
            string at = Inp.Mouse2.x > -900 ? RoomCats.Near(ToRoom(ms), 44, out _) : null;
            // con chưa ăn: bong bóng có hình món đang cầm nhún trên đầu
            RoomCats.Each((id, p, hungry, eating) =>
            {
                if (!hungry) return;
                int bx = SX(p.x) - 11, by = SY(p.y) - 74 + Mathf.RoundToInt(Mathf.Sin(Film.Now * 5 + p.x) * 2);
                bool hv = id == at;
                c.Fill(bx + 1, by, 20, 22, Pal.Outline); c.Fill(bx, by + 1, 22, 20, Pal.Outline);
                c.Fill(bx + 1, by + 1, 20, 20, hv ? Pal.WallYLight : CatStray.Risk(id) ? new Color32(255, 176, 160, 255) : Pal.White); // nền hồng: nhịn từ bữa trước, nay phải cho ăn
                c.Fill(bx + 9, by + 22, 4, 2, Pal.Outline);
                Icons.DrawSmall(u, feedItem >= 0 ? Bag.Defs[feedItem].id : "hat-meo", bx + 3, by + 3);
                if (hv) c.TextOutlined(u.F10, Cats.Of(id).name, bx + 11, by - 14, Pal.White, 1);
            });
            int all = Cats.Adopted, left = CatBowl.HungryN, stock = CatBowl.Stock;
            c.TextOutlined(u.F12, Lang.T("Cho mèo ăn · ") + (all - left) + "/" + all, Ui.SW / 2, 8, Pal.WallYLight, 1);
            var b = FeedBar;
            GridShop.Wood(c, b.x, b.y, b.width, b.height);
            feedRects.Clear();
            var l = Cats.FoodSlots();
            for (int k = 0; k < l.Count && k < 4; k++)
            {
                var r = new RectInt(b.x + 10 + k * 42, b.y + 12, 38, 38);
                feedRects.Add((r, l[k]));
                GridShop.Slot(c, r, r.Contains(ms) || l[k] == feedItem);
                Icons.Draw(u, Bag.Defs[l[k]].id, Bag.Defs[l[k]].name, r.x + 3, r.y + 3);
                c.TextOutlined(u.F10, Bag.n[l[k]].ToString(), r.xMax - 3, r.yMax - 14, Pal.White, 2);
            }
            int tx = b.x + 16 + Mathf.Min(4, l.Count) * 42, tw = b.xMax - 10 - tx;
            string s1 = l.Count == 0 ? Lang.T("Hết đồ ăn cho mèo rồi") : left == 0 ? Lang.T("Hôm nay con nào cũng ăn rồi") : Lang.T("Bấm vào từng con để cho ăn");
            string s2 = Lang.T("Mỗi ngày tốn ") + all + Lang.T(" phần");
            string s3 = stock == 0 ? Lang.T("Mua hạt, pate ở Tạp hóa Bảy") : stock >= left + all ? Lang.T("Đồ ăn còn đủ ") + (stock - left) / all + Lang.T(" ngày nữa") : Lang.T("Mai không đủ, nhớ mua thêm");
            c.TextOutlined(u.F10, u.Fit(u.F10, s1, tw), tx, b.y + 9, Pal.White, 0);
            c.TextOutlined(u.F10, u.Fit(u.F10, s2, tw), tx, b.y + 24, Pal.WallYLight, 0);
            c.TextOutlined(u.F10, u.Fit(u.F10, s3, tw), tx, b.y + 39, stock >= left + all ? Pal.White : Pal.OrangeLight, 0);
            if (!Pad.On) GridShop.WoodBtn(c, EditBtn, EditBtn.Contains(ms)); if (!Pad.On) c.TextOutlined(u.F10, Lang.T("Xong"), EditBtn.x + EditBtn.width / 2, EditBtn.y + 4, Pal.White, 1);
        }

        // ---------- kê đồ ----------
        public bool edit;
        static readonly RectInt EditBtn = new RectInt(548, 6, 84, 20), DoneBtn = new RectInt(548, 6, 84, 20), ResetBtn = new RectInt(548, 30, 84, 20), CrateBtn = new RectInt(548, 56, 84, 62);
        Room.Item held; Vector2Int from, grab, downAt, lastM; bool dragging;

        static Vector2Int ToRoom(Vector2Int m) => new Vector2Int((m.x - OX) * KD / Z, (m.y - OY) * KD / Z);

        void EditUpdate()
        {
            var ms = Inp.Mouse2; var m = ToRoom(ms);
            if (look >= 0) { LookUpdate(ms); return; }
            if (held == null)
            {
                if (Market.On(g) && (Inp.Down(K.G) || Inp.Click && LookBtn.Contains(ms))) { look = 0; lookSel = -1; Sfx.Play("select"); return; }
                if (GapR && Inp.Click && GoR.Contains(ms)) { Go(Room.cur + 1); return; }
                if (GapL && Inp.Click && GoL.Contains(ms)) { Go(Room.cur - 1); return; }
                if (Inp.Down(K.Esc) || Inp.Down(K.R) || !Pad.On && Inp.Click && Inp.Hit(DoneBtn, ms)) { edit = false; Sfx.Play("select"); return; }
                if (Pad.On ? Inp.Down(K.B) : Inp.Click && Inp.Hit(ResetBtn, ms))
                {
                    if (Market.On(g)) Room.Tidy(Room.cur); else foreach (var it in Room.Items()) Room.Save(it.key, new Vector2Int(it.dx, it.dy));
                    AfterMove(); Sfx.Play("select"); g.ui.Toast(Lang.T("Đã trả mọi món về chỗ cũ"));
                    return;
                }
                if (Inp.Down(K.X) || Inp.Click && CrateBtn.Contains(ms)) { CrateScreen.Open(g); return; }
                if (Inp.Click) { var it = Pick(m); if (it != null) Grab(it, m, ms); }
                else if (Inp.Down(K.Tab)) { var l = Room.Items(); if (l.Count > 0) { tabI = (tabI + 1) % l.Count; Grab(l[tabI], m, ms); dragging = false; } }
                return;
            }
            // đang cầm: đi theo chuột, hoặc nhích bằng phím hướng
            if (ms != lastM && ms.x > -900) { lastM = ms; Room.hold = Room.Clamp(held, m.x + grab.x, m.y + grab.y); }
            int kx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), ky = (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0);
            if ((kx != 0 || ky != 0) && (keyT -= Film.Dt) <= 0) { keyT = .04f; Room.hold = Room.Clamp(held, Room.hold.x + kx * 3, Room.hold.y + ky * 3); }
            if (Inp.Down(K.Esc)) { Release(false); return; }
            if (Inp.Down(K.X) || CrateBtn.Contains(lastM) && (dragging ? !Inp.MouseHeld : Inp.Click)) { Store(); return; } // lastM: nhấc ngón tay lên rồi vẫn biết vừa ở đâu
            foreach (int d in new[] { 1, -1 }) // thả lên nút phòng bên: khiêng món đó qua
                if ((d > 0 ? GapR : GapL) && (d > 0 ? GoR : GoL).Contains(lastM) && (dragging ? !Inp.MouseHeld : Inp.Click)) { Carry(Room.cur + d); return; }
            if (Inp.Down(K.Tab)) { Release(true); return; }
            if (dragging && !Inp.MouseHeld)
            {
                dragging = false;
                if ((ms - downAt).sqrMagnitude > 25) { Release(true); return; } // kéo rồi thả; còn bấm một cái thì món đồ dính theo chuột, bấm lần nữa để đặt
            }
            else if (!dragging && Inp.Click || Inp.Down(K.Enter) || Inp.Down(K.E)) Release(true);
        }
        int tabI = -1; float keyT;

        Room.Item Pick(Vector2Int m)
        {
            var l = Room.Items();
            for (int i = l.Count - 1; i >= 0; i--) if (l[i].Rect.Contains(m)) return l[i];
            return null;
        }

        void Grab(Room.Item it, Vector2Int m, Vector2Int ms)
        {
            held = it; from = it.Pos; grab = from - m; downAt = lastM = ms; dragging = true;
            Room.hold = from; Room.holdKey = it.key;
            Sfx.Play("pick", .6f);
        }

        void Release(bool put)
        {
            var it = held; var to = Room.hold; held = null; dragging = false;
            string why = put && to != from ? Bad(it) : null;
            Room.holdKey = null;
            if (put && why == null) { if (to != from) { Room.Save(it.key, to); Life.Add("kedo"); } Sfx.Play("select"); }
            else { Sfx.Play(why != null ? "lose" : "click", .5f); if (why != null) g.ui.Toast(why); }
            AfterMove();
        }

        // thả món đang cầm vô thùng đồ
        void Store()
        {
            var it = held; held = null; dragging = false; Room.holdKey = null;
            string why = Room.WhyKeep(it);
            if (why != null) { g.ui.Toast(why); Sfx.Play("lose", .5f); }
            else { Room.Store(it.key); Life.Add("kedo"); Sfx.Play("pick"); g.ui.Toast(Lang.T("Cất vô thùng: ") + it.name); }
            AfterMove();
        }
        void Carry(int to)
        {
            var it = held; held = null; dragging = false; Room.holdKey = null;
            if (it.solid || it.key == Room.BOX || it.key == Room.POT || it.key == CatBowl.KEY) { g.ui.Toast(Lang.T("Món này để phòng chính mới xài được")); Sfx.Play("lose", .5f); }
            else
            {
                bool ok = Room.Carry(it.key, to); Life.Add("kedo"); Sfx.Play("pick");
                g.ui.Toast(string.Format(Lang.T("Đã khiêng qua {0}: "), Market.Low(Market.RoomName(to))) + it.name + (ok ? "" : Lang.T(". Bên đó chật nên nó nằm chồng lên món khác.")));
            }
            AfterMove();
        }
        public string TestThings() { string s = ""; foreach (var t in things) s += t.verb + "|"; return s; }
        public void TestCarry(string key, int to) { edit = true; held = Room.Items().Find(z => z.key == key); if (held != null) Carry(to); }

        // ---------- giấy dán tường, gạch nền: chọn trong chế độ kê đồ ----------
        public int look = -1; int lookSel = -1; // look: -1 đóng, 0 giấy dán, 1 gạch; lookSel: mẫu đang xem thử
        static readonly RectInt LookBtn = new RectInt(548, 124, 84, 20), LookP = new RectInt(98, 262, 444, 94);
        static RectInt LookCell(int i) => new RectInt(LookP.x + 7 + i % 12 * 36, LookP.y + 31 + i / 12 * 31, 33, 28);
        static RectInt LookTab(int i) => new RectInt(LookP.x + 8 + i * 92, LookP.y + 7, 88, 18);
        static readonly RectInt LookBuy = new RectInt(LookP.xMax - 100, LookP.y + 7, 92, 18);
        void LookUpdate(Vector2Int ms)
        {
            bool fl = look == 1;
            if (Inp.Down(K.Esc) || Inp.Down(K.R) || Inp.Down(K.G) || !Pad.On && Inp.Click && (Inp.Hit(DoneBtn, ms) || LookBtn.Contains(ms))) { look = -1; pvRoom = -1; Sfx.Play("select"); return; }
            if (Inp.Down(K.Tab)) { look = 1 - look; lookSel = -1; pvRoom = -1; Sfx.Play("click"); return; }
            int cur = lookSel >= 0 ? lookSel : fl ? Market.Floor(Room.cur) : Market.Wall(Room.cur);
            int d = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : Inp.Down(K.Down) ? 12 : Inp.Down(K.Up) ? -12 : 0;
            if (d != 0 && cur + d >= 0 && cur + d < Market.LOOKS) { LookPick(cur + d); return; }
            if (Inp.Down(K.Enter) || Inp.Down(K.E)) { LookBuyNow(); return; }
            if (!Inp.Click) return;
            for (int t = 0; t < 2; t++) if (LookTab(t).Contains(ms)) { look = t; lookSel = -1; pvRoom = -1; Sfx.Play("click"); return; }
            for (int i = 0; i < Market.LOOKS; i++) if (LookCell(i).Contains(ms)) { LookPick(i); return; }
            if (LookBuy.Contains(ms)) { LookBuyNow(); return; }
        }
        void LookPick(int i)
        {
            bool fl = look == 1; lookSel = i; Sfx.Play("click");
            if (Market.OwnLook(fl, i)) { Market.SetLook(Room.cur, fl, i); pvRoom = -1; Life.Add("giaydan"); }
            else { pvRoom = Room.cur; pvWall = fl ? -1 : i; pvFloor = fl ? i : -1; } // chưa có thì cho xem thử, đóng bảng là về như cũ
        }
        void LookBuyNow()
        {
            bool fl = look == 1; int i = lookSel;
            if (i < 0 || Market.OwnLook(fl, i) || Market.LookPrice(fl, i) <= 0) return;
            if (Market.BuyLook(g, fl, i)) LookPick(i);
        }
        public void TestLook(int tab, int i) { edit = true; look = tab; if (i >= 0) LookPick(i); }

        void DrawLook(Ui u, Canvas32 c)
        {
            var ms = Inp.Mouse2; bool fl = look == 1; int now = fl ? Market.Floor(Room.cur) : Market.Wall(Room.cur);
            GridShop.Wood(c, LookP.x, LookP.y, LookP.width, LookP.height);
            for (int t = 0; t < 2; t++)
            {
                var r = LookTab(t); GridShop.WoodBtn(c, r, r.Contains(ms) || look == t);
                c.TextOutlined(u.F10, t == 0 ? Lang.T("Giấy dán tường") : Lang.T("Gạch nền"), r.x + r.width / 2, r.y + 3, look == t ? Pal.WallYLight : Pal.White, 1);
            }
            var sheet = Art.Img(fl ? "props/floor21" : "props/wall21"); int hov = -1;
            for (int i = 0; i < Market.LOOKS; i++)
            {
                var r = LookCell(i); bool own = Market.OwnLook(fl, i), hv = r.Contains(ms); if (hv) hov = i;
                c.Fill(r.x - 1, r.y - 1, r.width + 2, r.height + 2, i == now ? Pal.TealLight : i == lookSel || hv ? Pal.WallYLight : Pal.Outline);
                for (int y = 0; y < r.height; y++) for (int x = 0; x < r.width; x++)
                {
                    var p = sheet.px[(fl ? y / 2 : 6 + y) * sheet.w + i * (fl ? 48 : 16) + (fl ? x / 2 : x % 16)];
                    if (!own) p = new Color32((byte)(p.r * 5 / 10), (byte)(p.g * 5 / 10), (byte)(p.b * 5 / 10), 255);
                    c.Fill(r.x + x, r.y + y, 1, 1, p);
                }
                if (!own && Market.LookPrice(fl, i) > 0) c.TextOutlined(u.F10, Data.K(Market.LookPrice(fl, i)), r.x + r.width / 2 + 1, r.y + 8, Pal.WallYLight, 1);
                else if (!own) Lock(c, r.x + r.width / 2, r.y + r.height / 2);
            }
            int at = hov >= 0 ? hov : lookSel >= 0 ? lookSel : now; string why = Market.LookLock(fl, at);
            bool sell = at == lookSel && !Market.OwnLook(fl, at) && why == null;
            string s = Market.LookName(fl, at) + (at == now ? Lang.T(" · đang dùng") : why != null ? " · " + why : "");
            int sx = LookP.x + 200, sw = (sell ? LookBuy.x - 8 : LookP.xMax - 10) - sx;
            c.TextOutlined(u.F10, u.Fit(u.F10, s, sw), sx, LookP.y + 10, Pal.White, 0);
            if (sell) { GridShop.WoodBtn(c, LookBuy, LookBuy.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Mua ") + Data.K(Market.LookPrice(fl, at)), LookBuy.x + 46, LookBuy.y + 3, Pal.WallYLight, 1); }
        }
        static void Lock(Canvas32 c, int x, int y) // ổ khoá nhỏ 9x10
        {
            c.Fill(x - 5, y - 1, 11, 8, Pal.Outline); c.Fill(x - 4, y - 6, 9, 6, Pal.Outline);
            c.Fill(x - 3, y - 5, 7, 1, Pal.MetalLight); c.Fill(x - 3, y - 4, 1, 4, Pal.MetalLight); c.Fill(x + 3, y - 4, 1, 4, Pal.MetalLight); c.Fill(x - 2, y - 4, 5, 3, Pal.Outline);
            c.Fill(x - 4, y, 9, 6, Pal.WallY); c.Fill(x, y + 2, 1, 2, Pal.Outline);
        }

        // ---------- mẩu giấy ghi chuyện của món đồ ----------
        FurnDef note; float noteT; bool catIn;
        void DrawNote(Ui u, Canvas32 c)
        {
            var f = note; bool mk = noteTx == null && Market.Sold(f); string line = noteTx ?? f.desc, head = f.name;
            if (noteTx != null) { }
            else if (mk) head += " · " + Market.Sets[Market.SetIdx(f.set)].who;
            else if (f.set == "kv") { var k = Market.Keep(f.id); head += " · " + k.who; line = f.desc; }
            else if (Le.IsSet(f.set)) head += " · " + Le.SetName(f.set);
            const int W0 = 356; int tx = 142 + (mk ? 50 : 12); var ls = u.F10.Wrap(line, W0 - (mk ? 50 : 12) - 12); int n = Mathf.Min(3, ls.Count), h = Mathf.Max(mk ? 48 : 30, (n > 2 ? 26 : 22) + n * 13);
            int y0 = 354 - h;
            GridShop.Wood(c, 142, y0, W0, h);
            if (mk) { var r = new RectInt(147, y0 + 4, 40, 40); GridShop.Slot(c, r, false); MarketUi.Head(c, Market.SetIdx(f.set), r.x + 20, r.yMax - 4); }
            c.TextOutlined(u.F10, u.Fit(u.F10, head, W0 - (mk ? 60 : 24)), tx, y0 + 5, Pal.WallYLight, 0);
            for (int i = 0; i < n; i++) c.TextOutlined(u.F10, ls[i], tx, y0 + 18 + i * 13, Pal.White, 0);
        }
        public void TestNote(string id) { note = Town.Def(id); noteTx = null; noteT = 99; }

        // món vừa bày ra: mũi tên nhún chỉ xuống mấy giây cho dễ thấy
        string newKey; float newT;
        public void Shine(string id) { newKey = id; newT = 5; }

        public void TestStore(string key) { edit = true; held = Room.Items().Find(z => z.key == key); if (held != null) Store(); }

        // Shot.cs: cầm món <key> đặt tới (x, y) như người chơi kéo thả; trả về lý do không đặt được (null = được)
        public string TestMove(string key, int tx, int ty, bool put)
        {
            edit = true;
            var it = Room.Items().Find(z => z.key == key);
            if (it == null) return "không có " + key;
            Grab(it, it.Pos, it.Pos);
            Room.hold = Room.Clamp(it, tx, ty);
            string why = put ? Bad(it) : null;
            if (put) Release(true);
            return why;
        }

        // chỗ đứng cạnh khách: trước mặt, không được thì hai bên
        Vector2 GuestSpot()
        {
            var s = Guests.seat;
            foreach (var d in new[] { new Vector2(0, 26), new Vector2(-34, 8), new Vector2(34, 8), new Vector2(0, -24) }) if (Free(s.x + d.x, s.y + d.y)) return s + d;
            return s + new Vector2(0, 26);
        }
        /// <summary>vừa có thêm đồ (khách tặng, quà sổ làm quen): tính lại chỗ đứng</summary>
        public void Refresh() => AfterMove();

        void AfterMove()
        {
            BuildThings();
            if (!Free(x, y)) { x = 336; y = 296; }
            RoomCats.Unstick(Free);
        }

        // vì sao chỗ này không đặt được (null = được). Chỉ xét món chắn đường: giường, tủ, chậu cây. Gọi lúc món còn đang cầm (Room.hold).
        string Bad(Room.Item it)
        {
            if (!it.solid) return null;
            var r = Foot(it);
            if (r.Overlaps(new RectInt(276, 276, 120, 70))) return Lang.T("Chỗ này chắn cửa ra vào rồi");
            if (r.Overlaps(new RectInt(Stove.x, Stove.yMax - 30, Stove.width, 60))) return Lang.T("Chỗ này chắn bếp rồi");
            foreach (var o in Room.Items()) if (o.solid && o.key != it.key && Foot(o).Overlaps(r)) return Lang.T("Đụng ") + o.name.ToLower() + Lang.T(" rồi");
            BuildThings();
            foreach (var t in things) if (t.rect != Door && !Reach(t.stand)) return Lang.T("Đặt vậy là bít lối đi rồi");
            return null;
        }
        static RectInt Foot(Room.Item it) { var r = it.Rect; int h = it.key == Room.BOX ? 40 : it.key == Room.POT ? 26 : r.height; return new RectInt(r.x, r.yMax - h, r.width, h); }

        // loang từ cửa: tới được chỗ đứng này không
        bool Reach(Vector2 to)
        {
            const int S = 6, W = 640 / S, H = 360 / S;
            var seen = new bool[W * H]; var q = new Queue<int>();
            int s0 = 300 / S * W + 336 / S; seen[s0] = true; q.Enqueue(s0);
            while (q.Count > 0)
            {
                int c = q.Dequeue(), cx = c % W, cy = c / W;
                if (Vector2.Distance(new Vector2(cx * S, cy * S), to) < 12) return true;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = cy + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || seen[ny * W + nx] || !Free(nx * S, ny * S)) continue;
                    seen[ny * W + nx] = true; q.Enqueue(ny * W + nx);
                }
            }
            return false;
        }

        void DrawEdit(Ui u, Canvas32 c)
        {
            var ms = Inp.Mouse2;
            var it = held ?? Pick(ToRoom(ms));
            if (it != null)
            {
                if (held != null) Outline(c, SR(it.Rect), Pal.TealLight);
                c.TextOutlined(u.F10, it.name, SX(it.Pos.x), Mathf.Max(24, SY(it.Rect.y) - 16), Pal.White, 1);
            }
            if (!Pad.On) GridShop.WoodBtn(c, DoneBtn, DoneBtn.Contains(ms)); if (!Pad.On) c.TextOutlined(u.F10, Lang.T("Xong"), DoneBtn.x + DoneBtn.width / 2, DoneBtn.y + 4, Pal.White, 1);
            if (!Pad.On) GridShop.WoodBtn(c, ResetBtn, ResetBtn.Contains(ms)); if (!Pad.On) c.TextOutlined(u.F10, Lang.T("Về chỗ cũ"), ResetBtn.x + ResetBtn.width / 2, ResetBtn.y + 4, Pal.White, 1);
            if (look >= 0) { DrawLook(u, c); c.TextOutlined(u.F12, Lang.T("Giấy dán tường, gạch nền"), Ui.SW / 2, 8, Pal.WallYLight, 1); return; }
            if (Market.On(g)) { GridShop.WoodBtn(c, LookBtn, LookBtn.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Giấy dán, gạch"), LookBtn.x + 42, LookBtn.y + 4, Pal.White, 1); }
            DrawGo(u, c, ms);
            bool over = CrateBtn.Contains(ms); int nc = Room.Crate().Count;
            GridShop.Slot(c, CrateBtn, over);
            if (Art.Has("props/thung-do")) TopView.Blit(c, Art.Img(nc > 0 ? "props/thung-do-day" : "props/thung-do"), CrateBtn.x + 42, CrateBtn.yMax - 17, 2);
            c.TextOutlined(u.F10, held != null && over ? Lang.T("Thả để cất") : Lang.T("Thùng đồ") + (nc > 0 ? " (" + nc + ")" : ""), CrateBtn.x + 42, CrateBtn.yMax - 14, held != null ? Pal.WallYLight : Pal.White, 1);
            if (held != null && over && !Pad.On) TopView.Blit(c, held.im, ms.x, ms.y + held.im.h / 2, 1);
            c.TextOutlined(u.F12, Lang.T("Kê đồ") + (Market.Rooms > 0 ? " · " + Market.RoomName(Room.cur) : ""), Ui.SW / 2, 8, Pal.WallYLight, 1);
            c.TextOutlined(u.F10, held != null ? Lang.T("Thả ra để đặt · X: cất vô thùng · Esc: để lại chỗ cũ") : Lang.T("Kéo món đồ tới chỗ mới, thả vô thùng để cất · Tab, phím hướng: nhích"), Ui.SW / 2, 336, Pal.White, 1);
        }

        void DrawGo(Ui u, Canvas32 c, Vector2Int ms)
        {
            foreach (int d in new[] { 1, -1 })
            {
                if (!(d > 0 ? GapR : GapL)) continue;
                var r = d > 0 ? GoR : GoL; bool hv = r.Contains(ms);
                GridShop.WoodBtn(c, r, hv);
                string s = Market.RoomName(Room.cur + d);
                if (held != null) c.TextOutlined(u.F10, hv ? Lang.T("Thả để khiêng") : s, r.x + 42, r.y + 8, Pal.WallYLight, 1);
                else c.TextOutlined(u.F10, d > 0 ? s + " →" : "← " + s, r.x + 42, r.y + 8, Pal.White, 1);
            }
        }

        RectInt labelRect;
        Thing labelThing;

        // ---------- vẽ ----------
        public void Draw(Ui u)
        {
            if (bg2 == null) { DrawOld(u); return; }
            var c = u.c;
            if (roof != null) { roof.Draw(u); if (note != null && u.modal == null && u.minigame == null) DrawNote(u, c); return; }
            if (snap) { snap = false; Shoot(u, c); }
            PaintRoom(c, g.Hour % 24, 0, Room.cur);
            DrawFront(u, c);
        }

        // vẽ phòng cùng đồ đạc; FestScene dùng lại cho đêm giao thừa (warm = 1: đèn sáng ấm)
        public static void PaintRoom(Canvas32 c, float h, int warm, int k = 0)
        {
            if (bg2 == null || room == null) { c.Fill(0, 0, Ui.SW, Ui.SH, Pal.Outline); return; }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.Outline);
            Render(room, k, h, Toys.On);
            for (int j = 0; j < room.h; j++)
                for (int i = 0; i < room.w; i++) c.Fill(OX + i * Z, OY + j * Z, Z, Z, room.px[j * room.w + i]);
            if (warm > 0) c.Fill(OX, OY, room.w * Z, room.h * Z, Pal.A(Pal.OrangeLight, 22));
        }

        /// <summary>ảnh nhỏ 213x120 của một phòng, đủ đồ đang bày (trang Nhà mình trong Chợ Đồ Cũ)</summary>
        public static Img Thumb(int k, float h) { var im = new Img(213, 120); if (bg2 == null) LoadBg(); if (bg2 != null) Render(im, k, h); return im; }

        // ---------- nền phòng bản 2.1: giấy dán tường + gạch + lớp phủ (vách, cửa sổ, cửa), ghép một lần rồi giữ ----------
        class Look { public int w = -1, f, gaps; public Img im; public readonly List<int> win = new List<int>(); }
        static readonly Look[] looks = { new Look(), new Look(), new Look(), new Look() };
        static int pvRoom = -1, pvWall = -1, pvFloor = -1; // phòng đang xem thử mẫu chưa mua
        static Look Base(int k)
        {
            int w = k == pvRoom && pvWall >= 0 ? pvWall : Market.Wall(k), f = k == pvRoom && pvFloor >= 0 ? pvFloor : Market.Floor(k), gaps = (k > 0 && k <= Market.Rooms ? 1 : 0) + (k < Market.Rooms ? 2 : 0);
            var L = looks[k];
            if (L.im != null && L.w == w && L.f == f && L.gaps == gaps) return L;
            const int AW = 213, AH = 120, X0 = 10, X1 = 202, TOP = 5, WB = 40, FB1 = 112;
            Img wall = Art.Img("props/wall21"), fl = Art.Img("props/floor21"), ov = Art.Img("props/home-over" + k);
            var im = L.im = new Img(AW, AH); L.w = w; L.f = f; L.gaps = gaps; L.win.Clear();
            Color32 dark = new Color32(31, 26, 36, 255), ink = new Color32(58, 58, 80, 255);
            for (int i = 0; i < im.px.Length; i++) im.px[i] = dark;
            for (int y = TOP; y < WB; y++) for (int x = X0 - 6; x < X1 + 6; x++) im.px[y * AW + x] = wall.px[(y - TOP) * wall.w + w * 16 + (x - 4) % 16];
            Color32 Tile(int x, int y, double q) { var p = fl.px[(y - WB) % 64 * fl.w + f * 48 + (x - X0 + 48) % 48]; return new Color32((byte)(p.r * q), (byte)(p.g * q), (byte)(p.b * q), 255); }
            for (int y = WB; y < FB1; y++) for (int x = X0; x < X1; x++) im.px[y * AW + x] = Tile(x, y, y == WB ? .72 : y == WB + 1 ? .82 : y == WB + 2 ? .9 : 1);
            for (int i = 0; i < im.px.Length; i++)
            {
                var p = ov.px[i];
                if (p.a == 0) continue;
                if (p.r == Pal.Night.r && p.g == Pal.Night.g && p.b == Pal.Night.b) L.win.Add(i);
                var o = im.px[i]; int a = p.a;
                im.px[i] = a == 255 ? p : new Color32((byte)((p.r * a + o.r * (255 - a)) / 255), (byte)((p.g * a + o.g * (255 - a)) / 255), (byte)((p.b * a + o.b * (255 - a)) / 255), 255);
            }
            // khe cửa hông: khoét vách, lát tiếp gạch cho tối dần ra ngoài
            for (int s = 0; s < 2; s++)
            {
                if ((gaps & (s == 0 ? 1 : 2)) == 0) continue;
                int xa = s == 0 ? X0 - 6 : X1, xb = xa + 5;
                for (int y = 61; y <= 87; y++) for (int x = xa; x <= xb; x++)
                {
                    int away = s == 0 ? xb - x : x - xa; // 0 sát phòng
                    im.px[y * AW + x] = y == 61 || y == 87 ? ink : y < 64 ? new Color32(120, 118, 140, 255) : Tile(x, y, .78 - away * .06);
                }
            }
            return L;
        }

        /// <summary>Test21: nền ghép mặc định (kèm chiếu) khác ảnh phòng cũ mấy điểm</summary>
        public static int TestBase()
        {
            LoadBg(); var b = Base(0).im; var im = new Img(b.w, b.h); Array.Copy(b.px, im.px, b.px.Length); Town.Paste(im, Art.Img("props/chieu21"), 15, 44);
            int n = 0; for (int i = 0; i < im.px.Length; i++) { var p = im.px[i]; var q = bg2.px[i]; if (Mathf.Abs(p.r - q.r) > 1 || Mathf.Abs(p.g - q.g) > 1 || Mathf.Abs(p.b - q.b) > 1) n++; }
            return n;
        }

        static void Render(Img room, int k, float h, bool live = false)
        {
            Color32 sky0 = h < 5.5f || h >= 19 ? Pal.Night : h < 7 || h >= 17.5f ? Pal.OrangeLight : Pal.Glass;
            if (RealTime.On && Art.Has("props/wall21"))
            {
                var b = Base(k); Array.Copy(b.im.px, room.px, room.px.Length);
                if (k == 0 && Town.BedLv == 0) Town.Paste(room, Art.Img("props/chieu21"), 15, 44); // chưa có giường, nệm: trải chiếu
                if (h >= 5.5f && h < 19) foreach (int i in b.win) room.px[i] = sky0;
                Town.DrawRoom2(room, k, live && k == Room.cur);
                return;
            }
            // ghép phòng ở 1x: nền, trời ngoài cửa sổ, đồ đạc
            Array.Copy(bg2.px, room.px, bg2.px.Length);
            if (Town.BedLv > 0) // có giường, nệm rồi: cất chiếu (vẽ sẵn trong ảnh nền), lát gạch từ khoảng sàn trống bên cạnh
                for (int j = 43; j < 78; j++) Array.Copy(bg2.px, j * bg2.w + 62, room.px, j * bg2.w + 14, 34);
            if (h >= 5.5f && h < 19) foreach (int i in winPx2) room.px[i] = sky0;
            Town.DrawRoom2(room);
        }

        void DrawFront(Ui u, Canvas32 c)
        {
            var hover = Inp.Mouse2;
            var hm = new Vector2Int((hover.x - OX) * KD / Z, (hover.y - OY) * KD / Z);
            Room.Item hot = !edit && !feed && doing == null && Toys.On && !Pad.On ? PickPx(hm) : null; if (hot != null && (hot.under || Toys.Of(hot.key) == null)) hot = null;
            DrawPeople(c);
            float dark = edit ? 0 : g.Dark() * (CupDien.On ? .95f : .55f); // kê đồ thì bật đèn cho dễ nhìn
            Dim(c, dark);
            DrawMaMo(c);
            if (Toys.On) Toys.DrawTop(u, c, SX, SY);
            if (peekKey != null) { if (u.minigame != null) PeekTake(c); else PeekAt(null); }
            if (newT > 0 && !edit) foreach (var it in Room.Items()) if (it.key == newKey) { var nr = SR(it.Rect); Ui.Arrow(c, nr.x + nr.width / 2, Mathf.Max(4, nr.y - 16 - Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4)) * 3)), false); }
            if (hot != null && u.modal == null && u.minigame == null) c.TextOutlined(u.F10, Toys.Of(hot.key).Verb, SX(hot.Pos.x), Mathf.Max(24, SY(hot.Rect.y) - 16), Pal.WallYLight, 1);
            DrawFrontUi(u, c, hover);
        }

        // trời tối: bản giờ thật có đèn thì sáng quanh đèn (Toys.Night), bản thường phủ đều
        static void Dim(Canvas32 c, float dark) { if (dark <= 0) return; if (Toys.On) Toys.Night(c, dark); else c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, (byte)(dark * 255))); }

        /// <summary>chụp nguyên phòng làm bưu thiếp: khung giấy kem, không có nút</summary>
        bool snap;
        public void Snap() { if (roof != null) { roof.snap = true; g.ui.phoneOpen = false; note = null; return; } snap = true; g.ui.phoneOpen = false; edit = feed = false; note = null; }
        void Shoot(Ui u, Canvas32 c)
        {
            PaintRoom(c, g.Hour % 24, 0, Room.cur);
            DrawPeople(c);
            float dark = g.Dark() * .35f; if (Toys.On) Dim(c, dark); else if (dark > 0) c.Fill(OX, OY, 426, 240, Pal.A(Pal.Night, (byte)(dark * 255)));
            DrawMaMo(c);
            var paper = new Color32(255, 238, 212, 255); int rx = OX + 6, ry = OY + 8, rr = OX + 418, rb = OY + 240;
            c.Fill(0, 0, Ui.SW, ry, paper); c.Fill(0, rb, Ui.SW, Ui.SH - rb, paper); c.Fill(0, ry, rx, rb - ry, paper); c.Fill(rr, ry, Ui.SW - rr, rb - ry, paper);
            c.Fill(rx - 4, ry - 4, rr - rx + 8, 4, Pal.Outline); c.Fill(rx - 4, rb, rr - rx + 8, 4, Pal.Outline); c.Fill(rx - 4, ry, 4, rb - ry, Pal.Outline); c.Fill(rr, ry, 4, rb - ry, Pal.Outline);
            var pic = Photo.Keep(g, c, (Market.Rooms > 0 ? Market.RoomName(Room.cur) : Lang.T("Phòng trọ")) + " · " + Photo.Bucket(g.Hour % 24));
            Life.Add("roomshot"); if (pic != null && RoomPost.Can(g) && !Photo.openAfter) PostScreen.Open(g, pic); // KhoePhong.cs
        }

        // người, mèo và đồ trên sàn che nhau theo chỗ đứng (dưới thấp hơn thì ở trước)
        void DrawPeople(Canvas32 c)
        {
            int fr = animT > 0 ? (int)(animT * 8) % 4 : 1;
            var layers = new List<(float y, Action draw)>();
            float lg = lungeT > 0 ? Mathf.Sin(lungeT / .18f * Mathf.PI) * 9 : 0; int up = doing?.bob == null ? 0 : doing.bob(doT) * 2;
            if (doing == null || !doing.hide) layers.Add((doing != null && doing.layer >= 0 ? doing.layer : y, () => { if (doing?.draw != null) doing.draw(c); else if (doing != null && doing.lie) TopView.Lie(c, SX(x), SY(y)); else if (doing != null && doing.sit) TopView.Sit(c, "shipper", dir, SX(x), SY(y)); else TopView.Person(c, "shipper", dir, fr, SX(x + lungeD.x * lg), SY(y + lungeD.y * lg) - up); }));
            RoomCats.Layers(layers, (im, px, py, flip) => TopView.Blit(c, im, SX(px), SY(py), 2, flip), (px, py) => TopView.Shadow(c, SX(px), SY(py), 9));
            CatGuest.Layers(layers, (im, px, py, flip) => TopView.Blit(c, im, SX(px), SY(py), 2, flip), (px, py) => TopView.Shadow(c, SX(px), SY(py), 9));
            foreach (var it in Room.Items())
            {
                bool busy = Toys.On && Toys.Busy(it.key); if ((it.wall || it.under) && !busy) continue;
                var ii = it; var ip = it.Pos; int ix = OX + (ip.x / 3 - ii.im.w / 2) * Z + ii.im.w * Z / 2, iy = OY + ip.y / 3 * Z;
                layers.Add((it.under ? 0 : it.wall ? 1 : ip.y, () => { if (busy) Toys.Draw(c, ii, ix, iy); else TopView.Blit(c, ii.im, ix, iy, Z); }));
            }
            // con đang ăn: cái tô đầy trước mặt
            RoomCats.Each((id, p, hungry, eating) => { if (eating >= 0 && Art.Has("props/room2-to-meo-day")) layers.Add((p.y + 1, () => TopView.Blit(c, Art.Img("props/room2-to-meo-day"), SX(p.x) - 24, SY(p.y) + 3, 2))); });
            if (!edit && Main) Guests.Layers(layers, c, SX, SY);
            if (Toys.On) Toys.Layers(layers, c, SX, SY);
            if (CupDien.On && Art.Has("props/st-den")) layers.Add((Toys.LampAt.y, () => TopView.Blit(c, Art.Img("props/st-den"), SX(Toys.LampAt.x), SY(Toys.LampAt.y), Z)));
            if (boxN > 0 && Main) { var bi = BoxImg(boxN); layers.Add((boxAt.y, () => TopView.Blit(c, bi, SX(boxAt.x), SY(boxAt.y), Z))); }
            layers.Sort((p, q) => p.y.CompareTo(q.y));
            foreach (var la in layers) la.draw();
        }

        void DrawFrontUi(Ui u, Canvas32 c, Vector2Int hover)
        {
            RoomCats.Says((s, px, py) => c.TextOutlined(u.F10, s, SX(px), SY(py), Pal.White, 1));
            if (!edit && !feed && Main) Guests.DrawSay(u, c, SX, SY);
            if (edit) { labelThing = null; DrawEdit(u, c); return; }
            if (feed) { labelThing = null; DrawFeed(u, c); return; }
            if (CatBowl.On && !Pad.On) // điện thoại: ba nút này nằm ở Pad.cs, ngay dưới ngón cái
            {
                int hn = CatBowl.HungryN;
                GridShop.WoodBtn(c, FeedBtn, FeedBtn.Contains(hover)); c.TextOutlined(u.F10, Lang.T("Cho mèo ăn"), FeedBtn.x + FeedBtn.width / 2, FeedBtn.y + 4, Pal.White, 1);
                if (hn > 0) { c.Fill(FeedBtn.x - 8, FeedBtn.y - 4, 15, 15, Pal.Outline); c.Fill(FeedBtn.x - 7, FeedBtn.y - 3, 13, 13, Pal.RedLight); c.Text(u.F10, hn.ToString(), FeedBtn.x, FeedBtn.y - 4, Pal.White, 1); }
            }
            if (!Pad.On)
            {
                var pb = PhoneBtn;
                GridShop.WoodBtn(c, pb, pb.Contains(hover)); c.TextOutlined(u.F10, Lang.T("Máy") + " (Tab)", pb.x + pb.width / 2, pb.y + 4, Pal.White, 1);
                if (PhoneUI.unread > 0) { c.Fill(pb.x - 8, pb.y - 4, 15, 15, Pal.Outline); c.Fill(pb.x - 7, pb.y - 3, 13, 13, Pal.RedLight); c.Text(u.F10, Mathf.Min(99, PhoneUI.unread).ToString(), pb.x, pb.y - 4, Pal.White, 1); }
            }
            if (!Pad.On) GridShop.WoodBtn(c, EditBtn, EditBtn.Contains(hover)); if (!Pad.On) c.TextOutlined(u.F10, Lang.T("Kê đồ") + " (R)", EditBtn.x + EditBtn.width / 2, EditBtn.y + 4, Pal.White, 1);

            if (!Pad.On) DrawGo(u, c, hover);
            if (!Pad.On && CanRoof)
            {
                GridShop.WoodBtn(c, GoL, GoL.Contains(hover)); c.TextOutlined(u.F10, Lang.T("Sân thượng") + " (H)", GoL.x + 42, GoL.y + 8, Pal.White, 1);
                if (Life.N("st_n") == 0) c.TextOutlined(u.F10, Lang.T("Mới"), GoL.x + 42, GoL.y - 14, Pal.WallYLight, 1); else if (Roof.RipeN > 0) c.TextOutlined(u.F10, Lang.T("Cây chín rồi"), GoL.x + 42, GoL.y - 14, Pal.WallYLight, 1);
            }
            if (Lying && u.modal == null && u.minigame == null && note == null) c.TextOutlined(u.F10, LieText(), Ui.SW / 2, Ui.SH - 16, Pal.WallYLight, 1);
            if (doing != null) { labelThing = null; labelRect = new RectInt(-99, -99, 0, 0); if (doing.label != null) c.TextOutlined(u.F12, doing.label(), SX(x), SY(y) - 84, Pal.WallYLight, 1); }
            else labelThing = NearThing();
            labelRect = new RectInt(-99, -99, 0, 0);
            if (labelThing != null && !(Main && Guests.Saying && labelThing.rect.Equals(Guests.Rect)))
            {
                var tr = labelThing.rect;
                int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4f)) * -3);
                int ty = tr == Door ? SY(Door.y) + 8 : tr == Furn ? SY(Furn.yMax) - (Kitchen.boxLv == 1 ? 36 : 82) : Mathf.Max(4, SY(tr.y) - 18);
                int cx = SX(tr.x + tr.width / 2);
                labelRect = new RectInt(cx - 8, ty + ab - 2, 16, 16);
                Ui.Arrow(c, cx, ty + ab, labelRect.Contains(hover));
                c.TextOutlined(u.F10, labelThing.rect == PotR ? Pot.Verb : labelThing.verb, cx, ty + ab - 14, Pal.White, 1);
            }

            c.TextOutlined(u.F12, (Market.Rooms > 0 ? Market.RoomName(Room.cur) + " · " : Lang.T("Phòng trọ · ")) + g.world.home?.addr, Ui.SW / 2, 8, Pal.White, 1);
            if (note != null && u.modal == null && u.minigame == null) DrawNote(u, c);
            if (u.modal == null || !u.modal.IsTalk) u.StatsPanel(g, 6, 6);
        }

        // bản cũ (thiếu home-room2): vẽ thẳng 640x360
        void DrawOld(Ui u)
        {
            var c = u.c;
            c.Blit(bg, 0, 0);
            // cửa sổ: trời theo giờ
            float h = g.Hour % 24;
            Color32 sky = h < 5.5f || h >= 19 ? Pal.Night : h < 7 || h >= 17.5f ? Pal.OrangeLight : Pal.Glass;
            if (h >= 5.5f && h < 19) // đêm thì giữ kính tối như ảnh
                foreach (int i in winPx) c.Put(i % bg.w, i / bg.w, sky);

            Town.DrawRoom(u, true);  // thảm
            Town.DrawRoom(u, false); // giường, quạt, bàn, đồ treo tường
            if (Kitchen.boxLv > 0) // đồ đứng trên sàn, đáy chạm mép dưới Furn
            {
                string art = Kitchen.boxLv == 1 ? "props/room-box" : "props/room-fridge";
                if (Art.Has(art))
                {
                    var im = Art.Img(art); // nhìn chính diện, đáy chạm sàn sát chân tường
                    int ix = Furn.x + Furn.width / 2 - im.w / 2, iy = Furn.yMax - im.h;
                    c.Fill(ix + 2, Furn.yMax - 3, im.w - 2, 3, Pal.A(Pal.Outline, 110));
                    c.Blit(im, ix, iy);
                }
                else Icons.DrawBig(u, Kitchen.boxLv == 1 ? "thung-xop" : "tu-lanh", Furn.x - 2, Furn.yMax - 64, 2);
            }
            var hover = Inp.Mouse2;

            int fr = animT > 0 ? (int)(animT * 8) % 4 : 1;
            TopView.Person(c, "shipper", dir, fr, Mathf.RoundToInt(x), Mathf.RoundToInt(y));

            // ban đêm phòng tối lại một chút
            float dark = g.Dark() * .55f;
            if (dark > 0) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Night, (byte)(dark * 255)));

            // lại gần đồ: mũi tên vàng nhún chỉ vào, Enter/E hoặc click để dùng (như ghé quán ngoài đường)
            labelThing = NearThing();
            labelRect = new RectInt(-99, -99, 0, 0);
            if (labelThing != null)
            {
                var tr = labelThing.rect;
                int ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4f)) * -3);
                int ty = tr == Door ? Door.y + 18 : tr == Furn ? Furn.yMax - (Kitchen.boxLv == 1 ? 54 : 80) : Mathf.Max(4, tr.y - 18); // cửa nằm dưới chân: mũi tên trên cánh cửa
                int cx = tr.x + tr.width / 2;
                labelRect = new RectInt(cx - 8, ty + ab - 2, 16, 16);
                Ui.Arrow(c, cx, ty + ab, labelRect.Contains(hover));
            }

            c.Text(u.F12, Lang.T("Phòng trọ · ") + g.world.home?.addr, Ui.SW / 2, 8, Pal.White, 1);
            if (u.modal == null || !u.modal.IsTalk) u.StatsPanel(g, 6, 6);
        }

        static void Outline(Canvas32 c, RectInt r, Color32 col)
        {
            c.Fill(r.x - 2, r.y - 2, r.width + 4, 2, col); c.Fill(r.x - 2, r.yMax, r.width + 4, 2, col);
            c.Fill(r.x - 2, r.y, 2, r.height, col); c.Fill(r.xMax, r.y, 2, r.height, col);
        }

        // ---------- nền phòng nướng một lần ----------
        static Img Bake()
        {
            var im = new Img(Ui.SW, Ui.SH);
            void F(int fx, int fy, int fw, int fh, Color32 col)
            {
                for (int j = Mathf.Max(0, fy); j < Mathf.Min(im.h, fy + fh); j++)
                    for (int i = Mathf.Max(0, fx); i < Mathf.Min(im.w, fx + fw); i++) im.px[j * im.w + i] = col;
            }
            F(0, 0, im.w, im.h, Pal.Outline);

            // tường sau: vàng nhạt, chân tường sẫm
            F(L, WALL_T, R - L, FLOOR_T - WALL_T, Pal.WallYLight);
            for (int yy = WALL_T; yy < FLOOR_T - 10; yy += 8) F(L, yy, R - L, 1, Pal.WallY); // vệt sơn
            F(L, FLOOR_T - 10, R - L, 10, Pal.Orange);
            F(L, FLOOR_T - 2, R - L, 2, Pal.Outline);
            // khung cửa sổ
            F(234, 54, 84, 48, Pal.Concrete); F(236, 56, 80, 44, Pal.MetalLight);
            // mũ bảo hiểm treo tường + áo khoác
            F(372, 66, 18, 12, Pal.Orange); F(372, 78, 18, 3, Pal.Outline); F(376, 62, 10, 4, Pal.Orange); F(380, 56, 2, 6, Pal.AsphaltLight);
            F(400, 58, 2, 6, Pal.AsphaltLight); F(392, 64, 18, 30, Pal.Teal); F(392, 64, 18, 4, Pal.TealDark); F(400, 68, 2, 26, Pal.TealDark);

            // sàn gạch bông
            for (int ty = FLOOR_T; ty < B; ty += 32)
                for (int tx = L; tx < R; tx += 32)
                {
                    F(tx, ty, 32, 32, Pal.Line);
                    F(tx, ty, 32, 1, Pal.ConcreteLight); F(tx, ty, 1, 32, Pal.ConcreteLight);
                    // hoa văn: thoi giữa xanh, bốn góc đỏ
                    for (int k = 0; k < 8; k++) { F(tx + 16 - k, ty + 8 + k, k * 2, 1, Pal.Teal); F(tx + 16 - k, ty + 23 - k, k * 2, 1, Pal.Teal); }
                    F(tx + 14, ty + 14, 4, 4, Pal.WallY);
                    F(tx + 1, ty + 1, 4, 4, Pal.RedLight); F(tx + 27, ty + 1, 4, 4, Pal.RedLight);
                    F(tx + 1, ty + 27, 4, 4, Pal.RedLight); F(tx + 27, ty + 27, 4, 4, Pal.RedLight);
                }
            // bóng dưới chân tường
            for (int k = 0; k < 6; k++) for (int i = L; i < R; i++) { var p = im.px[(FLOOR_T + k) * im.w + i]; im.px[(FLOOR_T + k) * im.w + i] = Dim(p, 60 - k * 10); }

            // tường hai bên và tường trước (nhìn từ trên: dải tối), cửa sắt kéo ở giữa
            F(L - 8, WALL_T, 8, B - WALL_T + 12, Pal.AsphaltLight); F(R, WALL_T, 8, B - WALL_T + 12, Pal.AsphaltLight);
            F(L - 8, B, R - L + 16, 12, Pal.AsphaltLight);
            F(Door.x, B, Door.width, 12, Pal.AsphaltDeep);
            for (int i = 0; i < 8; i++) F(Door.x + 2 + i * 8, B, 2, 12, Pal.Concrete);
            F(Door.x, B, Door.width, 2, Pal.Concrete);

            // chiếu: nền cói vàng, sọc, viền đỏ, gối, chăn gấp
            var bd = Bed;
            F(bd.x + 3, bd.y + 3, bd.width, bd.height, Pal.A(Pal.Outline, 255));
            F(bd.x, bd.y, bd.width, bd.height, Pal.WallY);
            for (int yy = bd.y + 3; yy < bd.yMax - 3; yy += 4) F(bd.x + 3, yy, bd.width - 6, 1, Pal.Orange);
            F(bd.x, bd.y, bd.width, 3, Pal.Red); F(bd.x, bd.yMax - 3, bd.width, 3, Pal.Red);
            F(bd.x + 18, bd.y + 8, 60, 20, Pal.Outline); F(bd.x + 19, bd.y + 9, 58, 18, Pal.White); F(bd.x + 19, bd.y + 22, 58, 5, Pal.MetalLight);
            F(bd.x + 12, bd.yMax - 36, 72, 26, Pal.Outline); F(bd.x + 13, bd.yMax - 35, 70, 24, Pal.TealLight); F(bd.x + 13, bd.yMax - 23, 70, 2, Pal.Teal);

            // bếp: kệ inox, bếp ga mini, nồi, bình ga đỏ
            var st = Stove;
            F(st.x + 3, st.y + 3, st.width, st.height, Pal.Outline);
            F(st.x, st.y, st.width, st.height, Pal.MetalLight);
            F(st.x, st.yMax - 8, st.width, 8, Pal.Concrete);
            F(st.x + 10, st.y + 8, 46, 30, Pal.Outline); F(st.x + 11, st.y + 9, 44, 28, Pal.AsphaltLight);
            Ring(F, st.x + 33, st.y + 23, 9, Pal.Outline); Ring(F, st.x + 33, st.y + 23, 5, Pal.Concrete);
            F(st.x + 64, st.y + 10, 26, 22, Pal.Outline); F(st.x + 65, st.y + 11, 24, 20, Pal.ConcreteLight); F(st.x + 70, st.y + 6, 14, 4, Pal.Outline);
            F(st.x + st.width + 4, st.y + 22, 14, 26, Pal.Outline); F(st.x + st.width + 5, st.y + 23, 12, 24, Pal.Red); F(st.x + st.width + 8, st.y + 19, 6, 4, Pal.Concrete);
            return im;
        }

        static void Ring(Action<int, int, int, int, Color32> F, int cx, int cy, int r, Color32 col)
        {
            for (int a = 0; a < 48; a++)
            {
                float an = a / 48f * Mathf.PI * 2;
                F(cx + Mathf.RoundToInt(Mathf.Cos(an) * r), cy + Mathf.RoundToInt(Mathf.Sin(an) * r), 2, 2, col);
            }
        }

        static Color32 Dim(Color32 a, int k) => new Color32((byte)(a.r * (255 - k) / 255), (byte)(a.g * (255 - k) / 255), (byte)(a.b * (255 - k) / 255), 255);
    }

    /// <summary>tìm đường đi trong phòng, vòng qua giường, tủ, khách (bản 2.1): cho người lúc bấm chuột, cho mèo lúc nhắm một món để leo lên</summary>
    public static class RoomWalk
    {
        const int S = 6, W = 108, H = 61;
        static readonly int[] prev = new int[W * H]; static readonly Queue<int> q = new Queue<int>();
        static Vector2 At(int c) => new Vector2(c % W * S, c / W * S);
        /// <summary>các điểm phải qua (điểm cuối là b); null: không tới được. cut: cắt góc đi chéo (người), không thì đi thẳng từng trục (mèo)</summary>
        public static List<Vector2> Path(Vector2 a, Vector2 b, Func<float, float, bool> free, bool cut)
        {
            if (!free(b.x, b.y)) return null;
            for (int i = 0; i < prev.Length; i++) prev[i] = -1; q.Clear();
            int s = Mathf.Clamp(Mathf.RoundToInt(a.y / S), 0, H - 1) * W + Mathf.Clamp(Mathf.RoundToInt(a.x / S), 0, W - 1), end = -1; prev[s] = s; q.Enqueue(s);
            while (q.Count > 0)
            {
                int c = q.Dequeue(), x = c % W, y = c / W; var p = At(c);
                if (Mathf.Abs(p.x - b.x) <= S * .6f && Mathf.Abs(p.y - b.y) <= S * .6f) { end = c; break; }
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0), n = ny * W + nx;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || prev[n] >= 0 || !free(nx * S, ny * S)) continue;
                    prev[n] = c; q.Enqueue(n);
                }
            }
            if (end < 0) return null;
            var l = new List<Vector2> { b }; int last = 0;
            for (int c = end; ; c = prev[c]) { int st = prev[c] - c; if (st != last || c == s) l.Add(At(c)); last = st; if (c == s) break; }
            l.Reverse(); if (l.Count > 1) l.RemoveAt(0); // ô đang đứng
            if (!cut) return l;
            var o = new List<Vector2>(); var at = a;
            for (int i = 0; i < l.Count;) { int j = l.Count - 1; while (j > i && !Line(at, l[j], free)) j--; o.Add(at = l[j]); i = j + 1; }
            return o;
        }
        static bool Line(Vector2 a, Vector2 b, Func<float, float, bool> free) { float d = Vector2.Distance(a, b); for (float t = 3; t < d; t += 3) { var p = Vector2.Lerp(a, b, t / d); if (!free(p.x, p.y)) return false; } return true; }
    }
}
