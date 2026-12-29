// Bãi Sông Lau dựng lại ở bản 2.1 (chỉ bản giờ thật; bản thường vẫn vẽ river-map cũ trong SongLau.cs).
// Nền với đồ đạc: art/src/make_song21.py ghép từ LimeZu, lau sậy với sen là ảnh Gemini có sẵn. Rau, xoài, phế liệu, lờ, câu cá giữ luật cũ.
// Thêm ở đây: Chú Tư Râu theo giờ (câu ngoài cầu, ngồi hiên, nhóm lửa, mưa thì ở nhà), chỗ ngồi ngắm sông, trâu, vịt, gà, ghe chạy ngang,
//   sóng ven bờ, bóng cá, lau đung đưa, đèn với bếp lửa ban đêm. Vẽ bằng code: ánh sáng đêm, đom đóm, cần câu với dây câu, gợn nước quanh vịt với ghe.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public partial class RiverScene
    {
        static bool New => Lay.one == 1;
        const string N21 = "props/song21/";
        static Img mini;                               // bản đồ nhỏ thu sẵn
        static byte[] wet;                             // mỗi ô 16 px art: 1 nước cạn, 2 nước sâu, 0 không phải nước trọn ô
        static readonly List<Vector2Int> shal = new List<Vector2Int>(); // ô nước cạn, để thả bóng cá
        static int WW => bg.w / 16;

        static Img I21(string n) { if (!propImg.TryGetValue(n, out var im)) propImg[n] = im = Art.Has(n) ? Art.Img(n) : null; return im; }

        // ---------- dựng cảnh ----------
        readonly List<Vector2> way = new List<Vector2>();       // các chặng còn lại khi chạm để đi
        int seat = -1; float calmT; string calm;                // đang ngồi chỗ nào, câu ngắm sông
        Thing tTu, tBuf, tStump;
        class Beast { public int kind; public float x, y, tx, ty, wait, v, step; public bool left; public RectInt home; } // 0 trâu, 1 gà, 2 vịt trên bờ, 3 vịt dưới nước
        readonly List<Beast> beasts = new List<Beast>();
        struct Seat { public Vector2 stand, at; public int dir; }
        Seat[] seats;

        void Init21()
        {
            var ly = Lay;
            Scan();
            seats = new[]
            {
                new Seat { stand = new Vector2(ly.seat.x, ly.seat.y + 12), at = new Vector2(ly.seat.x, ly.seat.y + 2), dir = TopView.DOWN },                 // ghế gỗ bên bếp lửa
                new Seat { stand = new Vector2(ly.fire.x - 60, ly.fire.y + 8), at = new Vector2(ly.fire.x - 60, ly.fire.y - 4), dir = TopView.RIGHT },      // gốc cây bên trái
            };
            for (int i = 0; i < seats.Length; i++)
            {
                int ii = i; var s = seats[i];
                things.Add(new Thing { name = i == 0 ? Lang.T("Ghế gỗ") : Lang.T("Gốc cây"), verb = Lang.T("Ngồi"), rect = i == 0 ? new RectInt(ly.seat.x - 34, ly.seat.y - 26, 68, 34) : new RectInt((int)s.at.x - 14, (int)s.at.y - 14, 28, 26), stand = s.stand, act = () => SitAt(ii), arrowY = (int)s.at.y - 44 });
            }
            tStump = things[things.Count - 1];
            things.Add(new Thing { name = Lang.T("Bảng gỗ"), verb = Lang.T("Xem"), rect = new RectInt(ly.sign.x - 26, ly.sign.y - 56, 52, 58), stand = StandBelow(ly.sign.x, ly.sign.y + 4), act = Sign, arrowY = ly.sign.y - 70 });
            things.Add(new Thing { name = Lang.T("Nhà Chú Tư"), verb = Lang.T("Gõ cửa"), rect = new RectInt(ly.door.x - 22, ly.door.y - 106, 44, 92), stand = StandBelow(ly.door.x, ly.door.y), act = Door, arrowY = ly.door.y - 122 });
            tTu = new Thing { name = Lang.T("Chú Tư Râu"), verb = Lang.T("Nói chuyện"), act = TalkTu, rect = new RectInt(-999, -999, 0, 0), stand = new Vector2(-999, -999) }; things.Add(tTu);
            tBuf = new Thing { name = Lang.T("Con trâu"), verb = Lang.T("Vuốt"), act = Pat, rect = new RectInt(-999, -999, 0, 0), stand = new Vector2(-999, -999) }; things.Add(tBuf);
            foreach (var t in things) if (t.verb == null) t.verb = t.name == Lang.T("Cọc đặt lờ") ? Lang.T("Lờ") : Lang.T("Hái");

            Herd(0, 22, new RectInt(196, 724, 300, 84)); Herd(1, 40, new RectInt(1064, 788, 196, 34));
            Herd(2, 26, new RectInt(300, 800, 124, 72)); Herd(2, 26, new RectInt(300, 800, 124, 72));
            for (int i = 0; i < 3; i++) Herd(3, 15, new RectInt(66, 918, 180, 62));
            boatWait = Random.Range(5f, 16f);
            TuPut(TuWant(g));
            Relocate();
        }

        void Herd(int kind, float v, RectInt home)
        {
            var b = new Beast { kind = kind, v = v, home = home }; b.x = home.x + home.width * Random.value; b.y = home.y + home.height * Random.value;
            for (int k = 0; k < 30 && kind != 3 && !Free(b.x, b.y); k++) { b.x = home.x + home.width * Random.value; b.y = home.y + home.height * Random.value; }
            b.left = Random.value < .5f; b.wait = Random.Range(.5f, 4f); Aim(b); beasts.Add(b);
        }

        // đọc nền một lần: ô nào là nước, bản đồ nhỏ thu lại cho mịn
        static void Scan()
        {
            if (wet != null) return;
            int w = bg.w / 16, h = bg.h / 16; wet = new byte[w * h]; shal.Clear();
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    bool sh = true, dp = true;
                    for (int y = 0; y < 16 && (sh || dp); y += 3) for (int x = 0; x < 16; x += 3)
                        { var p = bg.px[(j * 16 + y) * bg.w + i * 16 + x]; bool wt = p.b > p.r + 60 && p.b >= p.g; sh &= wt && p.g > 150; dp &= wt && p.g < 110; }
                    wet[j * w + i] = (byte)(sh ? 1 : dp ? 2 : 0);
                    if (sh && j < 37 && (i < 13 || i > 23)) shal.Add(new Vector2Int(i, j));   // chừa quanh cầu
                }
            const int MW = 96; int mh = MW * bg.h / bg.w; mini = new Img(MW, mh);
            for (int j = 0; j < mh; j++)
                for (int i = 0; i < MW; i++)
                {
                    int x0 = i * bg.w / MW, x1 = (i + 1) * bg.w / MW, y0 = j * bg.h / mh, y1 = (j + 1) * bg.h / mh, r = 0, gg = 0, b = 0, n = 0;
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { var p = bg.px[y * bg.w + x]; r += p.r; gg += p.g; b += p.b; n++; }
                    mini.px[j * MW + i] = new Color32((byte)(r / n), (byte)(gg / n), (byte)(b / n), 255);
                }
        }

        // phế liệu của bản lưu cũ rơi theo map cũ: món nào nằm chỗ không tới được thì dời qua chỗ trống
        void Relocate()
        {
            var r = new System.Random(7);
            foreach (var l in SongLau.loot)
            {
                if (Free(l.x, l.y) && Free(l.x, l.y + 6) && !Lay.garden.Contains(new Vector2Int(l.x, l.y))) continue;
                for (int k = 0; k < 400; k++)
                {
                    int nx = 20 + r.Next(Lay.w - 40), ny = 20 + r.Next(Lay.h - 40);
                    if (Lay.garden.Contains(new Vector2Int(nx, ny)) || !Free(nx, ny) || !Free(nx, ny + 6)) continue;
                    bool near = false; foreach (var o in SongLau.loot) if (o != l && Mathf.Abs(o.x - nx) < 40 && Mathf.Abs(o.y - ny) < 30) { near = true; break; }
                    if (near && k < 300) continue;
                    l.x = nx; l.y = ny; break;
                }
            }
        }

        // ---------- tìm đường ----------
        const int S21 = 12;
        static int[] prev21; static readonly Queue<int> q21 = new Queue<int>();
        // đường đi từ a tới gần b nhất (b là gốc cây, mặt nước thì tới mép); null: đứng ngay đó rồi
        List<Vector2> Route(Vector2 a, Vector2 b)
        {
            var ly = Lay; int W = ly.w / S21, H = ly.h / S21;
            if (prev21 == null || prev21.Length != W * H) prev21 = new int[W * H];
            for (int i = 0; i < prev21.Length; i++) prev21[i] = -1; q21.Clear();
            int Cell(Vector2 p) => Mathf.Clamp((int)(p.y / S21), 0, H - 1) * W + Mathf.Clamp((int)(p.x / S21), 0, W - 1);
            Vector2 At(int i) => new Vector2((i % W + .5f) * S21, (i / W + .5f) * S21);
            int s = Cell(a), best = s; float bd = Vector2.Distance(At(s), b); prev21[s] = s; q21.Enqueue(s);
            while (q21.Count > 0 && bd > S21 * .75f)
            {
                int c = q21.Dequeue(), x = c % W, y = c / W;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0), n = ny * W + nx;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || prev21[n] >= 0) continue;
                    var p = At(n); if (!Free(p.x, p.y)) continue;
                    prev21[n] = c; q21.Enqueue(n);
                    float d = Vector2.Distance(p, b); if (d < bd) { bd = d; best = n; }
                }
            }
            var l = new List<Vector2>();
            for (int c = best; c != s; c = prev21[c]) l.Add(At(c));
            l.Reverse();
            var last = l.Count > 0 ? l[l.Count - 1] : a;
            if (Free(b.x, b.y) && Line21(last, b)) l.Add(b);
            if (l.Count == 0) return null;
            var o = new List<Vector2>(); var at = a;                         // kéo thẳng: bỏ mấy chặng gấp khúc thừa
            for (int i = 0; i < l.Count;) { int j = l.Count - 1; while (j > i && !Line21(at, l[j])) j--; o.Add(at = l[j]); i = j + 1; }
            return o;
        }
        bool Line21(Vector2 a, Vector2 b) { float d = Vector2.Distance(a, b); for (float t = 4; t < d; t += 4) { var p = Vector2.Lerp(a, b, t / d); if (!Free(p.x, p.y)) return false; } return true; }

        void Go(Vector2 to, Thing then)
        {
            pending = then; stuckT = 0; way.Clear();
            if (!New) { goal = to; return; }
            var r = Route(new Vector2(x, y), to);
            if (r == null) { goal = null; pending = null; then?.act(); return; }
            goal = r[0]; for (int i = 1; i < r.Count; i++) way.Add(r[i]);
        }

        // ---------- Chú Tư Râu ----------
        enum Tu { Pier, Porch, Fire, Home }
        static Tu TuWant(Game g)
        {
            float h = g.Hour % 24;
            if (g.weather.Raining || h < 5 || h >= 23) return Tu.Home;
            return h < 10.5f || h >= 14 && h < 18 ? Tu.Pier : h < 14 ? Tu.Porch : Tu.Fire;
        }
        Tu tuNow, tuTo; bool tuWalk, tuHi; float tuX, tuY, tuStep; int tuDir; List<Vector2> tuWay;
        Vector2 TuSpot(Tu w) => w == Tu.Pier ? Lay.tu : w == Tu.Fire ? new Vector2(Lay.fire.x + 60, Lay.fire.y + 8) : w == Tu.Porch ? new Vector2(Lay.door.x - 8, Lay.door.y - 4) : new Vector2(Lay.door.x, Lay.door.y);
        void TuPut(Tu w) { tuNow = tuTo = w; tuWalk = false; tuWay = null; var p = TuSpot(w); tuX = p.x; tuY = p.y; tuDir = w == Tu.Pier ? TopView.RIGHT : w == Tu.Fire ? TopView.LEFT : TopView.DOWN; }
        bool TuOut => !tuWalk && tuNow != Tu.Home;

        void TuTick(float dt)
        {
            var want = TuWant(g);
            if (!tuWalk && want != tuNow)
            {
                tuWalk = true; tuTo = want; tuWay = Route(new Vector2(tuX, tuY), TuSpot(want));
                if (tuWay == null) TuPut(want);
            }
            if (tuWalk)
            {
                var d = tuWay[0] - new Vector2(tuX, tuY); float m = d.magnitude, k = 62 * dt; tuStep += dt;
                if (m > 1) tuDir = TopView.Dir(d.x, d.y);
                if (m <= k) { tuX = tuWay[0].x; tuY = tuWay[0].y; tuWay.RemoveAt(0); if (tuWay.Count == 0) TuPut(tuTo); }
                else { tuX += d.x / m * k; tuY += d.y / m * k; }
            }
            bool can = TuOut, fire = can && tuNow == Tu.Fire; var st = seats[1].at;
            tStump.rect = fire ? new RectInt(-999, -999, 0, 0) : new RectInt((int)st.x - 14, (int)st.y - 14, 28, 26); tStump.stand = fire ? new Vector2(-999, -999) : seats[1].stand; // chú đang nhóm lửa: tới đó là ngồi nói chuyện luôn
            tTu.rect = can ? new RectInt((int)tuX - 18, (int)tuY - 52, 36, 56) : new RectInt(-999, -999, 0, 0);
            tTu.stand = can ? tuNow == Tu.Pier ? new Vector2(tuX - 34, tuY + 2) : fire ? seats[1].stand : new Vector2(tuX, tuY + 22) : new Vector2(-999, -999);
            tTu.arrowY = (int)tuY - 66;
            if (can && !tuHi && Vector2.Distance(new Vector2(x, y), new Vector2(tuX, tuY)) < 120 && g.fade <= 0)
            {
                tuHi = true;
                Say21(0, tuNow == Tu.Fire ? Lang.T("Lại đây ngồi con ơi, lửa đang cháy ngon.") : tuNow == Tu.Porch ? Lang.T("Trưa nắng vầy mà xuống đây hả con?") : Lang.T("Xuống chơi hả con!"));
            }
        }

        // chú ngồi đâu thì khỏi đi xuyên qua người chú (lỡ đứng chồng rồi thì cứ bước ra)
        bool Blocks21(float px, float py)
        {
            if (tTu == null || !TuOut) return false;
            bool In(float a, float b) => Mathf.Abs(a - tuX) < 15 && Mathf.Abs(b - tuY) < 9;
            return In(px, py) && !In(x, y);
        }

        static readonly Tr<string[]> _Pier = new Tr<string[]>(() => new[]
        {
            Lang.T("Nước đang lớn đó con. Quăng sát mấy bụi lau thử coi."),
            Lang.T("Nãy giờ được hai con rô, đủ nấu nồi canh chua rồi. Chú ngồi thêm chút cho mát."),
            Lang.T("Cầu này chú với mấy ông trong xóm bắc hồi trước. Mưa trơn lắm, đi từ từ nghen."),
            Lang.T("Con muốn câu thì qua đầu bên kia đứng cho khỏi vướng dây."),
            Lang.T("Hụt thì thôi, quăng lại đi con."),
        });
        static readonly Tr<string[]> _Porch = new Tr<string[]>(() => new[]
        {
            Lang.T("Trưa nắng cá ít ăn câu lắm. Chú vô hiên ngồi cho mát, chiều ra lại."),
            Lang.T("Rau trong vườn con cứ hái ăn, cả xóm trồng chung mà."),
            Lang.T("Con trâu đó của thằng Út bên kia sông, nó gởi chú coi giùm."),
            Lang.T("Nhà tôn trưa hơi hầm, cũng nhờ có gió sông. Mưa lớn thì ồn lắm."),
        });
        static readonly Tr<string[]> _Fire = new Tr<string[]>(() => new[]
        {
            Lang.T("Hồi trẻ chú đi ghe hàng bông, sống trên sông miết."),
            Lang.T("Ễnh ương kêu kiểu này chắc khuya nay mưa."),
            Lang.T("Hồi nhỏ chú hay bắt đom đóm bỏ vô hũ. Má chú kêu thả ra, chú tiếc hùi hụi."),
            Lang.T("Khúc này hồi trước ghe đậu kín. Giờ có đường có cầu nên ghe cũng bớt rồi."),
            Lang.T("Con đi giao cả ngày chắc mỏi lắm. Ngồi đây chút, có ai rượt đâu."),
        });
        static readonly Tr<string[]> _Share = new Tr<string[]>(() => new[]
        {
            Lang.T("Ngồi xuống đây. Cá lóc nướng trui vừa chín tới, ăn liền cho nóng."),
            Lang.T("Chú chừa cho con nửa con nè. Cuốn rau chấm muối ớt, ngon lắm."),
            Lang.T("Nay câu được con cá lóc bự, một mình chú ăn không hết. Ăn phụ chú đi con."),
        });

        void TalkTu()
        {
            if (!TuOut) return;
            if (tuNow == Tu.Fire) { if (seat < 0) SitAt(1); } else seat = -1;
            Sfx.Play("select"); tuHi = true; says.Clear();
            string title = Lang.T("Bãi Sông Lau"), who = Lang.T("Chú Tư Râu"), text;
            int n = Life.Add("tu_song");
            if (!Life.Today("tu-noi")) { Life.Mark("tu-noi"); Life.Add("gp:rau"); }
            var ch = new List<(string, Action)>();
            if (n == 1) text = Life.N("gs:rau") > 0 ? Lang.T("Nay chịu xuống chơi với chú rồi hả. Nhà chú mái đỏ đằng kia đó.") : Lang.T("Con hay chạy giao hàng trong phường phải hông? Chú là Tư, nhà mái đỏ đằng kia.");
            else if (tuNow == Tu.Fire && !Life.Today("tu-ca"))
            {
                Life.Mark("tu-ca"); int k = Life.Add("tu_ca_n");
                text = _Share.V[(k - 1) % _Share.V.Length];
                Life.Say(g, title, "tu-rau", who, text, () => { Needs.full = Mathf.Min(100, Needs.full + 30); Life.Soul(g, 2); Sfx.Play("pick"); g.ui.Toast(Lang.T("Ăn cá lóc nướng với Chú Tư, no thêm 30")); });
                return;
            }
            else { var l = tuNow == Tu.Pier ? _Pier.V : tuNow == Tu.Porch ? _Porch.V : _Fire.V; text = l[n % l.Length]; }
            if (tuNow == Tu.Pier && SongLau.rod > 0) ch.Add((Lang.T("Câu chung với chú"), () => Go(Lay.dock, null)));
            if (tuNow == Tu.Porch && n > 1 && NhaScene.Has("tu_rau")) { ch.Add((Lang.T("Vô nhà chơi"), () => NhaScene.Open(g, "tu_rau"))); if (!Life.Today("tu-ru")) { Life.Mark("tu-ru"); text = Lang.T("Nắng quá, vô nhà chú uống ly trà đã."); } }
            if (tuNow == Tu.Fire) ch.Add((Lang.T("Kể nữa đi chú"), TalkTu));
            ch.Add((tuNow == Tu.Fire ? Lang.T("Ngồi yên ngắm lửa") : Lang.T("Dạ, con đi nha"), null));
            Life.Ask(g, title, "tu-rau", new[] { (who, text) }, ch.ToArray());
        }

        static bool TuQuen => NhaScene.Has("tu_rau") && Life.N("tu_song") + Life.N("gs:rau") > 0; // đã nói chuyện với chú, hoặc chú đã ghé phòng
        void Door()
        {
            Sfx.Play("select"); float h = g.Hour % 24;
            if (tuNow == Tu.Home && !tuWalk && g.weather.Raining && h >= 5 && h < 23) { if (TuQuen) NhaScene.Open(g, "tu_rau"); else Life.Say(g, Lang.T("Nhà Chú Tư"), "tu-rau", Lang.T("Chú Tư Râu"), Loi.Of("tu_rau").refuse); } // quen mặt rồi thì chú kêu vô nhà
            else g.ui.Toast(tuNow == Tu.Home && !tuWalk ? Lang.T("Đèn tắt rồi. Nghe tiếng ngáy đều đều sau cửa.") : tuTo == Tu.Porch ? Lang.T("Chú Tư đang ngồi ngay trước hiên.") : tuTo == Tu.Fire ? Lang.T("Cửa khép hờ. Chú Tư đang ngồi bên bếp lửa.") : Lang.T("Cửa khép hờ. Chú Tư đang câu ngoài cầu."));
        }

        void Sign()
        {
            Sfx.Play("select"); int r = 0, x = 0, l = 0;
            for (int i = 0; i < Lay.beds.Count; i++) if (SongLau.BedRipe(g, i)) r++;
            for (int i = 0; i < Lay.trees.Count; i++) if (SongLau.TreeRipe(g, i)) x++;
            for (int i = 0; i < Lay.traps.Count; i++) if (SongLau.trapDay[i] >= 0 && SongLau.trapDay[i] < g.day) l++;
            var m = new Modal { title = Lang.T("Vườn chung xóm bờ sông"), escClose = true };
            m.lines.Add(("", Lang.T("Rau bà con trồng chung. Hái vừa đủ ăn, nhớ chừa gốc.")));
            m.table.Add((Lang.T("Rau chín"), r + "/" + Lay.beds.Count + Lang.T(" ô"))); m.table.Add((Lang.T("Xoài chín"), x + "/" + Lay.trees.Count + Lang.T(" cây")));
            if (SongLau.Traps > 0) m.table.Add((Lang.T("Lờ kéo được"), l + "/" + SongLau.Traps));
            m.buttons.Add(Lang.T("Đóng")); g.ui.Open(m);
        }

        void Pat()
        {
            foreach (var b in beasts) if (b.kind == 0) { b.wait = Mathf.Max(b.wait, 4); }
            Sfx.Play("select"); if (!Life.Today("trau")) { Life.Mark("trau"); Life.Soul(g, 1); Life.Add("trau_n"); }
            Tell(Life.N("trau_n") % 2 == 1 ? Lang.T("Con trâu ngước lên nhìn, nhai thêm mấy cái rồi cúi xuống gặm tiếp.") : Lang.T("Nó dụi cái mũi ướt nhẹp vô tay áo."));
        }

        // ---------- ngồi ngắm sông ----------
        static readonly Tr<string[][]> _Calm = new Tr<string[][]>(() => new[]
        {
            new[] { Lang.T("Sương còn là đà trên mặt nước."), Lang.T("Bầy vịt lội vòng vòng, con nào cũng kêu."), Lang.T("Nắng mới lên, cỏ còn ướt.") },
            new[] { Lang.T("Nắng gắt mà gió sông thổi lên mát rượi."), Lang.T("Có con cá quẫy ngoài xa, mặt nước gợn lên một chập."), Lang.T("Tiếng máy ghe nhỏ dần rồi mất hẳn.") },
            new[] { Lang.T("Nắng xiên qua bông lau, trắng cả bờ."), Lang.T("Con trâu gặm cỏ, lâu lâu phẩy đuôi một cái."), Lang.T("Gió chiều thổi nhẹ, đám lau khua xào xạc.") },
            new[] { Lang.T("Đom đóm chớp tắt trong bụi lau."), Lang.T("Bên kia sông có nhà mở cải lương nho nhỏ."), Lang.T("Nước vỗ lóc bóc dưới chân cầu.") },
            new[] { Lang.T("Mưa rơi lộp độp trên lá sen."), Lang.T("Mặt sông trắng mưa, không thấy bờ bên kia.") },
        });
        void SitAt(int i)
        {
            if (Fishing) frod.Cancel();
            seat = i; way.Clear(); goal = null; pending = null; x = seats[i].stand.x; y = seats[i].stand.y; dir = seats[i].dir; calmT = 1.2f; Sfx.Play("select");
            if (!Life.Today("song-ngoi")) { Life.Mark("song-ngoi"); Needs.Heal(12); Life.Soul(g, 3); g.ui.Toast(Lang.T("Ngồi nghỉ bên sông (+12 sức khỏe)")); }
        }
        // đang ngồi mà bấm nút: bên bếp lửa thì nói chuyện với chú, không thì đứng dậy
        void SeatKey() { if (TuOut && tuNow == Tu.Fire) TalkTu(); else seat = -1; }
        float tellT; void Tell(string s) { calm = s; tellT = Mathf.Clamp(2 + s.Length * .06f, 3, 6.5f); }
        int calmI;
        void SitTick(float dt)
        {
            if ((calmT -= dt) > 0) return;
            calmT = Random.Range(9f, 13f); calmI++;
            if (tuNow == Tu.Fire && TuOut && calmI % 2 == 1) { Say21(0, _Fire.V[(calmI / 2 + g.day) % _Fire.V.Length]); return; }
            float h = g.Hour % 24; var l = _Calm.V[g.weather.Raining ? 4 : h < 5 || h >= 18 ? 3 : h < 10 ? 0 : h < 15 ? 1 : 2];
            Tell(l[calmI % l.Length]);
        }

        // ---------- bong bóng lời nói ----------
        class Speak { public int who; public string s; public float t, wait; } // 0 Chú Tư, 1 người đi ghe, 2 gà
        readonly List<Speak> says = new List<Speak>();
        void Say21(int who, string s, float wait = 0) { says.RemoveAll(q => q.who == who && q.wait <= 0); says.Add(new Speak { who = who, s = s, wait = wait, t = Mathf.Clamp(1.6f + s.Length * .06f, 2.2f, 6.5f) }); }
        Vector2 Head(int who)
        {
            if (who == 0) return new Vector2(tuX, tuY - (tuWalk ? 52 : tuNow == Tu.Porch ? 54 : tuNow == Tu.Fire ? 62 : 48));
            if (who == 1) return new Vector2(boatX - 24, BOATY - 88);
            foreach (var b in beasts) if (b.kind == 1) return new Vector2(b.x, b.y - 50); return new Vector2(-999, -999);
        }
        static void Bub(Ui u, Canvas32 c, string s, int x, int y, int side = 0) // side 1: chìa qua phải, -1: qua trái
        {
            var l = u.F10.Wrap(s, 178); int w = 0; foreach (var r in l) w = Mathf.Max(w, u.F10.Width(r)); w += 12; int h = l.Count * 12 + 5;
            int y0 = Mathf.Max(22, y - h - 4), x0 = Mathf.Clamp(side > 0 ? x - 14 : side < 0 ? x + 14 - w : x - w / 2, 4, (y0 < 104 ? Ui.SW - 114 : Ui.SW - 4) - w); x = Mathf.Clamp(x, x0 + 6, x0 + w - 7);
            c.Fill(x0 + 1, y0 - 1, w - 2, h + 2, Pal.Outline); c.Fill(x0, y0, w, h, Pal.Outline); c.Fill(x0 + 1, y0, w - 2, h, Pal.White);
            c.Fill(x - 2, y0 + h, 5, 3, Pal.Outline); c.Fill(x - 1, y0 + h, 3, 2, Pal.White);
            for (int i = 0; i < l.Count; i++) c.Text(u.F10, l[i], x0 + w / 2 + 1, y0 + i * 12, Pal.Outline, 1);
        }

        // ---------- ghe chạy ngang ----------
        const int BOATY = 1206; float boatX = -200, boatWait; bool boatGo, boatSaid;
        static readonly Tr<(string, string)[]> _Boat = new Tr<(string, string)[]>(() => new[]
        {
            (Lang.T("Sáng giờ dính con nào chưa Tư?"), Lang.T("Được hai con rô!")),
            (Lang.T("Tư ơi, chiều tui qua ăn cơm nghen!"), Lang.T("Ừ, qua đi!")),
            (Lang.T("Nước ròng rồi, còn ngồi chi nữa ông!"), Lang.T("Kệ tui đi!")),
        });
        void BoatTick(float dt)
        {
            float h = g.Hour % 24;
            if (!boatGo) { if (h >= 5.5f && h < 18.2f && !g.weather.Raining && (boatWait -= dt) <= 0) { boatGo = true; boatSaid = false; boatX = -70; } return; }
            boatX += 36 * dt;
            if (boatX > Lay.w + 80) { boatGo = false; boatX = -200; boatWait = Random.Range(35f, 75f); }
            if (boatSaid || boatX < 470) return;
            boatSaid = true;
            if (TuOut && tuNow == Tu.Pier) { var p = _Boat.V[(g.day + (int)(h / 3)) % _Boat.V.Length]; Say21(1, p.Item1); Say21(0, p.Item2, 2.6f); }
            else if (y > 780) Say21(1, Lang.T("Xuống chơi hả em? Đứng xích vô trong chút nghen!"));
        }

        // ---------- trâu, vịt, gà ----------
        void Aim(Beast b) { b.tx = b.home.x + b.home.width * Random.value; b.ty = b.home.y + b.home.height * Random.value; }
        void Roam(Beast b, float dt)
        {
            if (b.wait > 0) { b.wait -= dt; return; }
            float dx = b.tx - b.x, dy = b.ty - b.y, d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < 2) { b.wait = b.kind == 0 ? Random.Range(4f, 11f) : b.kind == 3 ? Random.Range(.2f, 2f) : Random.Range(1f, 5f); Aim(b); return; }
            float nx = b.x + dx / d * b.v * dt, ny = b.y + dy / d * b.v * dt;
            if (b.kind != 3 && !Free(nx, ny)) { Aim(b); b.wait = .5f; return; }
            b.x = nx; b.y = ny; b.step += dt; if (Mathf.Abs(dx) > 2) b.left = dx < 0;
        }
        // chiều tối dắt trâu về, gà vô chuồng, vịt lên bờ ngủ
        bool Shown(Beast b) { float h = g.Hour % 24; return b.kind == 0 ? h >= 5.5f && h < 18.6f : b.kind == 1 ? h >= 4.6f && h < 18.3f && !g.weather.Raining : h >= 5 && h < 19; }

        // chạy mỗi khung, trước phần đi lại
        float crowT = 3, titleT = 5;
        void Tick21(float dt)
        {
            g.weather.Update(g, dt);
            TuTick(dt); BoatTick(dt);
            foreach (var b in beasts) if (Shown(b)) Roam(b, dt);
            var bf = beasts[0]; bool on = Shown(bf);
            tBuf.rect = on ? new RectInt((int)bf.x - 34, (int)bf.y - 54, 68, 58) : new RectInt(-999, -999, 0, 0);
            tBuf.stand = on ? new Vector2(bf.x, bf.y + 12) : new Vector2(-999, -999); tBuf.arrowY = (int)bf.y - 76;
            if (g.Hour % 24 < 7 && Shown(beasts[1]) && (crowT -= dt) <= 0) { crowT = Random.Range(14f, 26f); Say21(2, Lang.T("Ò ó o o!")); }
            for (int i = says.Count - 1; i >= 0; i--) { var s = says[i]; if (s.wait > 0) s.wait -= dt; else if ((s.t -= dt) <= 0) says.RemoveAt(i); }
            if (tellT > 0) tellT -= dt; if (titleT > 0) titleT -= dt;
            if (seat >= 0) SitTick(dt);
            if (actT <= 0 && Inp.Held(K.E) && seat < 0 && !Fishing) // giữ nút: hái tiếp luống đang đứng
            {
                if ((holdT += dt) > .45f) { var t = NearThing(); if (t != null && t.bed >= 0 && SongLau.BedRipe(g, t.bed)) { t.act(); holdT = .2f; } }
            }
            else holdT = 0;
        }
        float holdT;

        /// <summary>chữ trên nút to của điện thoại; null: không có gì để bấm</summary>
        public string Verb => AtDock && seat < 0 ? Lang.T("CÂU") : !New ? null : seat >= 0 ? TuOut && tuNow == Tu.Fire ? Lang.T("Nói chuyện") : Lang.T("Đứng dậy") : NearThing()?.verb;

        // ---------- vẽ ----------
        static readonly List<(float y, int k, int i)> order = new List<(float, int, int)>(); // k: 0 đồ vật, 1 mình, 2 Chú Tư, 3 con vật, 4 ghe
        static readonly Comparison<(float y, int k, int i)> byY = (a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.k != b.k ? a.k.CompareTo(b.k) : a.i.CompareTo(b.i);

        // phóng 2 lần, cắt gọn ngoài màn hình; lean: ngọn nghiêng mấy px art (lau đung đưa); cut: giấu mấy hàng dưới
        static void B2(Canvas32 c, Img im, int sx, int sw, int x, int feet, bool flip = false, float lean = 0, int cut = 0)
        {
            int H = im.h - cut, x0 = x - sw, y0 = feet - H * 2, W = c.w, CH = c.h; var b = c.buf;
            for (int j = 0; j < H; j++)
            {
                int Y = y0 + j * 2; if (Y <= -2) continue; if (Y >= CH) break;
                int X0 = lean == 0 ? x0 : x0 + Mathf.RoundToInt(lean * (H - j) / H) * 2, row = j * im.w + sx;
                bool inY = Y >= 0 && Y + 1 < CH;
                for (int i = 0; i < sw; i++)
                {
                    var p = im.px[row + (flip ? sw - 1 - i : i)]; if (p.a == 0) continue;
                    int X = X0 + i * 2;
                    if (p.a == 255 && inY && X >= 0 && X + 1 < W) { int o = Y * W + X; b[o] = b[o + 1] = b[o + W] = b[o + W + 1] = p; }
                    else c.Fill(X, Y, 2, 2, p);
                }
            }
        }
        // một ô 16x16 của tờ hình, góc trên trái ở (X, Y), độ đục a
        static void Tile(Canvas32 c, Img im, int sx, int sy, int X, int Y, byte a = 255)
        {
            for (int j = 0; j < 16; j++) for (int i = 0; i < 16; i++) { var p = im.px[(sy + j) * im.w + sx + i]; if (p.a == 0) continue; p.a = (byte)(p.a * a / 255); c.Fill(X + i * 2, Y + j * 2, 2, 2, p); }
        }

        void Ground(Canvas32 c)
        {
            int W = c.w, H = c.h; var b = c.buf; var s = bg.px;
            for (int y = 0; y < H; y++)
            {
                int wy = y + camY; if (y > 0 && (wy & 1) == 1) { Array.Copy(b, (y - 1) * W, b, y * W, W); continue; }
                int o = y * W, r = (wy >> 1) * bg.w; for (int x = 0; x < W; x++) b[o + x] = s[r + ((x + camX) >> 1)];
            }
        }

        static uint Hash(int a, int b) { uint h = (uint)a * 73856093u ^ (uint)b * 19349663u; h ^= h >> 13; h *= 1274126177u; return h ^ h >> 16; }

        // mặt nước: sóng ven bờ, đốm nắng với gợn tròn chớp tắt, bóng cá lượn (đều là hình LimeZu)
        void Water21(Canvas32 c, int ox, int oy, float t)
        {
            var bo = I21(N21 + "bo"); int f = (int)(t * 5) % 8;
            if (bo != null) foreach (var e in Lay.edge) { int X = e.x * 32 + ox, Y = e.y * 32 + oy; if (X > -32 && X < Ui.SW && Y > -32 && Y < Ui.SH) Tile(c, bo, f * 16, e.z * 16, X, Y); }
            var gl = I21(N21 + "gon"); float rain = g.weather.rain; bool sun = g.Dark() < .12f;
            if (gl != null)
                for (int j = camY / 32; j <= (camY + Ui.SH) / 32; j++)
                    for (int i = camX / 32; i <= (camX + Ui.SW) / 32; i++)
                    {
                        if (i >= WW || j * WW + i >= wet.Length || wet[j * WW + i] == 0) continue;
                        uint h = Hash(i, j); float per = rain > .1f ? 2.2f : 7, ph = t / per + (h & 255) / 255f; int turn = (int)ph; ph -= turn;
                        h = Hash((int)(h & 0xffff), turn); if ((h & 7) > (rain > .1f ? 5 : 2) || ph > .5f) continue;
                        int kind = rain > .1f ? 2 + (int)(h >> 4 & 3) % 3 : sun ? (int)(h >> 4 & 7) % 5 : 1 + (int)(h >> 4 & 3);
                        Tile(c, gl, kind * 16, 0, i * 32 + ox, j * 32 + oy, (byte)(Mathf.Sin(ph * 2 * Mathf.PI) * (wet[j * WW + i] == 2 ? 120 : 210)));
                    }
            if (rain < .1f && shal.Count > 0)
                for (int k = 0; k < 9; k++)
                {
                    float ph = t / 11 + k * .37f; int turn = (int)ph; float q = (ph - turn) * 11; int kind = 1 + k % 3; var im = I21(N21 + "ca" + kind); if (im == null) continue;
                    int fr = (int)(q * 6); if (fr >= im.w / 16) continue;
                    var p = shal[(int)(Hash(k, turn) % (uint)shal.Count)]; Tile(c, im, fr * 16, 0, p.x * 32 + ox, p.y * 32 + oy);
                }
        }

        void Prop21(Canvas32 c, Layout.Prop p, int ox, int oy, float t, bool lit)
        {
            if (!p.got)
            {
                p.got = true; p.im = I21(p.img); p.tree = -1;
                if (p.img.EndsWith("tree-mango")) for (int i = 0; i < Lay.trees.Count; i++) if (Lay.trees[i].x == p.x && Lay.trees[i].y == p.y) p.tree = i;
            }
            var im = p.im; if (im == null) return;
            int X = p.x + ox, Y = p.y + oy, sw = im.w / p.f;
            if (X + sw + 6 < 0 || X - sw - 6 > Ui.SW || Y < 0 || Y - im.h * 2 > Ui.SH) return;
            if (p.night && lit) { im = I21("props/m7-campfire"); sw = 16; if (im != null) B2(c, im, (int)(t * 8) % 6 * 16, 16, X, Y); return; }
            if (p.tree >= 0 && SongLau.TreeRipe(g, p.tree)) im = I21(p.img + "-ripe") ?? im;
            float lean = p.sway ? Mathf.Sin(t * 1.3f + p.x * .021f + p.y * .013f) * (1.1f + g.weather.rain * 2.2f) + g.weather.rain * 1.2f : 0;
            B2(c, im, p.f > 1 ? ((int)(t * p.fps) + p.x / 7) % p.f * sw : 0, sw, X, Y, false, lean);
        }

        void Beast21(Canvas32 c, Beast b, int ox, int oy, float t)
        {
            int X = Mathf.RoundToInt(b.x) + ox, Y = Mathf.RoundToInt(b.y) + oy; if (X < -60 || X > Ui.SW + 60 || Y < -10 || Y > Ui.SH + 70) return;
            bool mv = b.wait <= 0; var bird = I21(N21 + "chim");
            if (b.kind == 0)
            {
                TopView.Shadow(c, X, Y, 30); var im = I21("anim/buffalo-walk/f" + (mv ? (int)(b.step * 4) % 4 : 1)); if (im == null) return;
                B2(c, im, 0, im.w, X, Y, b.left);
                var sao = I21(N21 + "sao"); if (sao != null) B2(c, sao, ((int)(t * 3) % 6) * (sao.w / 6), sao.w / 6, X + (b.left ? 10 : -10), Y - 40, !b.left);
            }
            else if (b.kind == 1)
            {
                TopView.Shadow(c, X, Y, 10); var im = I21("anim/rooster-side/f" + (mv ? (int)(b.step * 8) % 4 : (int)(t * 2) % 3 == 0 ? 4 : 5)); if (im != null) B2(c, im, 0, im.w, X, Y, b.left);
            }
            else if (bird != null)
            {
                int bob = b.kind == 3 ? Mathf.RoundToInt(Mathf.Sin(t * 2.2f + b.home.x + b.v + beasts.IndexOf(b))) : 0;
                if (b.kind == 3) { c.Fill(X - 20, Y + 1, 40, 2, Pal.A(Pal.White, 110)); c.Fill(X - 12, Y + 5, 26, 1, Pal.A(Pal.White, 70)); }
                else TopView.Shadow(c, X, Y, 12);
                B2(c, bird, ((int)(t * (mv ? 8 : 3) + b.home.y + beasts.IndexOf(b)) % 6) * 23, 23, X, Y + bob, b.left, 0, b.kind == 3 ? 4 : 0);
            }
        }

        void Tu21(Canvas32 c, int ox, int oy, float t)
        {
            int X = Mathf.RoundToInt(tuX) + ox, Y = Mathf.RoundToInt(tuY) + oy;
            if (tuWalk) { TopView.Person(c, "ped-rau", tuDir, (int)(tuStep * 7) % 4, X, Y); return; }
            if (tuNow == Tu.Home) return;
            if (tuNow == Tu.Fire) { TopView.Sit(c, "ped-rau", TopView.LEFT, X, Y - 12); return; }
            if (tuNow == Tu.Porch) { TopView.Sit(c, "ped-rau", TopView.DOWN, X, Y); return; }
            TopView.Shadow(c, X, Y - 2, 12); TopView.Sit(c, "ped-rau", TopView.RIGHT, X, Y);
            // cần với dây câu: cùng nét với cần của mình trong Fishing.cs
            Vector2 hand = new Vector2(X + 10, Y - 14), tip = hand + new Vector2(30, -26 + Mathf.Sin(t * 1.1f)), bob = new Vector2(X + 66, Y + 14 + Mathf.Sin(t * 1.7f) * 1.2f);
            for (int i = 0; i <= 26; i++) { float k = i / 26f; var p = Vector2.Lerp(hand, tip, k) + new Vector2(0, -4 * k * (1 - k)); c.Fill((int)p.x, (int)p.y, 2, 2, k < .55f ? new Color32(0x6b, 0x4a, 0x2e, 255) : new Color32(0xa8, 0x78, 0x4a, 255)); }
            for (int i = 0; i <= 60; i++) { float k = i / 60f; var p = (1 - k) * (1 - k) * tip + 2 * k * (1 - k) * ((tip + bob) / 2 + new Vector2(0, 12)) + k * k * bob; c.Put((int)p.x, (int)p.y, Pal.A(Pal.White, 190)); }
            int bx = (int)bob.x, by = (int)bob.y; c.Fill(bx - 2, by - 5, 5, 8, Pal.Outline); c.Fill(bx - 1, by - 4, 3, 3, Pal.Red); c.Fill(bx - 1, by - 1, 3, 3, Pal.White); c.Fill(bx - 7, by + 3, 15, 1, Pal.A(Pal.White, 120));
        }

        void Boat21(Canvas32 c, int ox, int oy, float t)
        {
            var im = I21(N21 + "ghe-di"); if (im == null || !boatGo) return;
            int X = Mathf.RoundToInt(boatX) + ox, Y = BOATY + oy, sw = im.w / 8; if (X < -80 || X > Ui.SW + 200) return;
            for (int k = 0; k < 3; k++) c.Fill(X - sw - 26 - k * 22, Y - 16 + k * 3, 18 - k * 4, 2, Pal.A(Pal.White, (byte)(110 - k * 30)));   // vệt nước sau lái
            B2(c, im, (int)(t * 5) % 8 * sw, sw, X, Y);
            // cô lái đò đứng sau lái, chân bước tới bước lui đẩy mái chèo; ghe chìm xuống 1 điểm ở khung 3-6 thì người cũng xuống theo
            int k6 = (int)(t * 4.5f) % 6, sh = k6 == 2 || k6 == 3 ? 2 : k6 == 1 || k6 == 4 ? 1 : 0, bt = (int)(t * 5) % 8, fx = X - 26, fy = Y - 26 + (bt >= 3 && bt <= 6 ? 2 : 0);
            var me = I21("anim/co-do-row/f" + k6); if (me != null) B2(c, me, 0, me.w, fx, fy);
            var mai = I21("props/mai-cheo"); if (mai != null) B2(c, mai, k6 * 52, 52, fx + (6 + sh - 23) * 2, fy + (13 - 1) * 2);
        }

        // ---------- ánh sáng đêm ----------
        static readonly (int x, int y, int r)[] Windows = { (496, 342, 30), (545, 343, 30), (592, 352, 34), (645, 336, 24) }; // px art
        static readonly int[] LampX = { 247, 330 };
        static byte[] lm;
        static void Lamp(float x, float y, float r, float k)
        {
            const int LW = Ui.SW / 2, LH = Ui.SH / 2; x /= 2; y /= 2; r /= 2;
            int x0 = Mathf.Max(0, (int)(x - r)), x1 = Mathf.Min(LW - 1, (int)(x + r)), y0 = Mathf.Max(0, (int)(y - r)), y1 = Mathf.Min(LH - 1, (int)(y + r)); float q = 1 / (r * r);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    float d = ((i - x) * (i - x) + (j - y) * (j - y)) * q; if (((i + j) & 1) == 0) d += .07f; if (d >= 1) continue;
                    int v = (int)(k * (1 - d) * 255), o = j * LW + i; lm[o] = (byte)(255 - (255 - lm[o]) * (255 - v) / 255);
                }
        }
        bool FireLit { get { float h = g.Hour % 24; return h >= 17.8f && h < 23.6f && !g.weather.Raining; } }
        bool LampLit { get { float h = g.Hour % 24; return h >= 17.5f || h < 5.8f; } }
        bool HomeLit { get { float h = g.Hour % 24; return h >= 17.5f && h < 23.2f || h >= 4.8f && h < 6 || g.weather.Raining && g.weather.rain > .5f && h >= 5 && h < 23; } }

        void Night21(Canvas32 c, int ox, int oy, float t)
        {
            float dark = Mathf.Min(.62f, g.Dark() * 1.1f); if (dark < .02f) return;
            const int LW = Ui.SW / 2, LH = Ui.SH / 2; if (lm == null) lm = new byte[LW * LH]; Array.Clear(lm, 0, lm.Length);
            if (LampLit) Lamp(x + ox, y + oy - 20, 52, .3f);
            if (HomeLit) foreach (var w in Windows) Lamp(w.x * 2 + ox, w.y * 2 + oy, w.r * 2, .8f);
            if (LampLit) foreach (int lx in LampX) Lamp(lx * 2 + ox, 516 * 2 + oy, 92 + Mathf.Sin(t * 5 + lx) * 2, .85f);
            if (FireLit) Lamp(Lay.fire.x + ox, Lay.fire.y - 16 + oy, 150 + Mathf.Sin(t * 9) * 4 + Mathf.Sin(t * 23) * 3, 1);
            var b = c.buf; var n = Pal.Night; int W = c.w, D = (int)(dark * 256);
            for (int j = 0; j < LH; j++)
                for (int i = 0; i < LW; i++)
                {
                    int l = lm[j * LW + i], a = D * (255 - l) >> 8, wr = l * D >> 11, wg = l * D >> 12; // chỗ có đèn: bớt tối, ngả vàng
                    int o = j * 2 * W + i * 2;
                    for (int k = 0; k < 4; k++)
                    {
                        int q = o + (k & 1) + (k >> 1) * W; var p = b[q];
                        int r = p.r + ((n.r - p.r) * a >> 8) + wr, gg = p.g + ((n.g - p.g) * a >> 8) + wg, bl = p.b + ((n.b - p.b) * a >> 8);
                        b[q] = new Color32((byte)(r > 255 ? 255 : r), (byte)(gg > 255 ? 255 : gg), (byte)bl, 255);
                    }
                }
            // cửa sổ sáng đèn, đèn bão trên cầu có quầng (hình LimeZu)
            if (HomeLit) foreach (var r in new[] { new RectInt(487, 334, 18, 13), new RectInt(535, 337, 20, 10) }) c.Fill(r.x * 2 + ox, r.y * 2 + oy, r.width * 2, r.height * 2, Pal.A(new Color32(255, 196, 96, 255), (byte)(110 * Mathf.Clamp01(dark * 2.2f))));
            var ld = I21("props/m7-lantern"); if (LampLit && ld != null) foreach (int lx in LampX) { int X = lx * 2 + ox, Y = 524 * 2 + oy; if (X > -60 && X < Ui.SW + 60 && Y > -30 && Y < Ui.SH + 90) B2(c, ld, (int)(t * 5) % 4 * 48, 48, X, Y + 28); }
            float h = g.Hour % 24; if ((h >= 18.2f || h < 4.8f) && g.weather.rain < .15f) Flies(c, ox, oy, t, Mathf.Clamp01(dark * 2.5f));
        }

        // đom đóm quanh mấy bụi lau: chấm sáng chớp tắt
        static readonly Vector2Int[] FlyAt = { new Vector2Int(60, 800), new Vector2Int(150, 800), new Vector2Int(250, 830), new Vector2Int(760, 850), new Vector2Int(980, 870), new Vector2Int(1240, 850), new Vector2Int(1340, 830), new Vector2Int(1190, 1080), new Vector2Int(700, 1190), new Vector2Int(480, 780) };
        static void Flies(Canvas32 c, int ox, int oy, float t, float k)
        {
            for (int i = 0; i < 40; i++)
            {
                var h = FlyAt[i % FlyAt.Length]; float s = i * 1.7f;
                int X = h.x + ox + (int)(Mathf.Sin(t * .31f + s) * 44 + Mathf.Sin(t * .83f + s * 2.1f) * 12), Y = h.y + oy + (int)(Mathf.Cos(t * .27f + s * 1.3f) * 30 + Mathf.Sin(t * .7f + s) * 8);
                if (X < 4 || Y < 4 || X > Ui.SW - 6 || Y > Ui.SH - 6) continue;
                float b = Mathf.Sin(t * 1.1f + s * 3); if (b <= .1f) continue; b = b * b * k;
                c.Fill(X - 3, Y - 3, 8, 8, Pal.A(new Color32(210, 240, 110, 255), (byte)(38 * b))); c.Fill(X - 1, Y - 1, 4, 4, Pal.A(new Color32(216, 246, 120, 255), (byte)(90 * b))); c.Fill(X, Y, 2, 2, Pal.A(new Color32(250, 255, 190, 255), (byte)(255 * b)));
            }
        }

        /// <summary>Shot: đứng sẵn ở từng góc của bãi</summary>
        public void Test21(string k)
        {
            var s = k == "vuon" ? new Vector2(330, 260) : k == "phelieu" ? new Vector2(1000, 330) : k == "nha" ? new Vector2(1100, 800) : k == "cau" ? new Vector2(556, 1066) : k == "bo" || k == "ngoi" ? new Vector2(852, 900) : k == "trau" ? new Vector2(380, 780) : k == "ghe" ? new Vector2(570, 1090) : k == "bang" ? new Vector2(800, 150) : new Vector2(724, 140);
            x = s.x; y = s.y; TuPut(TuWant(g)); if (k == "ngoi") SitAt(0); if (k == "bang") Sign(); if (k == "ghe") { boatGo = true; boatX = 440; }
            if (k == "noi") { x = tTu.stand.x; y = tTu.stand.y; TuTick(0); x = tTu.stand.x; y = tTu.stand.y; TalkTu(); }
            if (k == "vo") { Life.Set("tu_song", 1); x = tTu.stand.x; y = tTu.stand.y; TalkTu(); }
            if (k == "mua") { Life.Set("tu_song", 1); g.weather.ForceStorm(); TuPut(Tu.Home); x = Lay.door.x; y = Lay.door.y + 6; Door(); }
            if (k == "trau") { beasts[0].x = 330; beasts[0].y = 772; beasts[0].wait = 9; }
            Cam();
        }

        /// <summary>đường vô nhà chú Tư: thềm trưa thì chú rủ, mưa thì gõ cửa, chưa quen thì chú nói vọng ra; trả về chỗ sai</summary>
        public string TestTuDoor()
        {
            string s = ""; void Clear() { g.ui.modal = null; g.ui.minigame = null; }
            foreach (var kk in new[] { "tu_song", "gs:rau" }) Life.Del(kk); Clear(); g.weather.planned = false; g.weather.rain = 1; TuPut(Tu.Home); Door(); if (g.ui.minigame is NhaScene || g.ui.modal == null) s += "chua quen ma vo duoc; "; Clear();
            Life.Set("gs:rau", 1); Door(); if (!(g.ui.minigame is NhaScene)) s += "chu da ghe phong ma mua khong vo duoc; "; Clear(); g.weather.rain = 0; TuPut(Tu.Porch);
            TalkTu(); if (g.ui.modal == null) return s + "khong noi chuyen duoc; "; if (g.ui.modal.buttons.Exists(b => b.Contains(Lang.T("Vô nhà chơi")))) s += "lan dau noi chuyen da ru; "; Clear();
            TalkTu(); int i = g.ui.modal == null ? -1 : g.ui.modal.buttons.FindIndex(b => b.Contains(Lang.T("Vô nhà chơi"))); if (i < 0) return s + "lan hai khong co nut; "; var m = g.ui.modal; g.ui.modal = null; m.cb(i); if (!(g.ui.minigame is NhaScene)) s += "bam nut ma khong vo; "; Clear(); if (g.river != this) s += "mat bai song; "; return s;
        }

        void Draw21(Ui u)
        {
            curU = u; var c = u.c; var ly = Lay; int ox = -camX, oy = -camY; float t = Film.Now; bool lit = FireLit;
            Ground(c); Water21(c, ox, oy, t);
            int first = 0; for (; first < ly.props.Count && ly.props[first].flat; first++) Prop21(c, ly.props[first], ox, oy, t, lit); // ghe đậu, lá sen, bèo, khúc gỗ: nằm sát mặt nước
            for (int i = 0; i < ly.beds.Count; i++)
            {
                var b = ly.beds[i]; if (b.xMax + ox < -8 || b.x + ox > Ui.SW + 8 || b.yMax + oy < 0 || b.y + oy > Ui.SH + 30) continue;
                string id = SongLau.Crop(i); int age = g.day - SongLau.bedDay[i], need = SongLau.Regrow(id), st = age >= need ? 2 : age + 1 >= need ? 1 : 0;
                var im = I21(N21 + "crop-" + id + "-" + st); if (im != null) B2(c, im, 0, im.w, b.x + ox + b.width / 2, b.yMax + oy - 3);
            }
            for (int i = 0; i < ly.traps.Count; i++)
            {
                int px = ly.traps[i].x + ox, py = ly.traps[i].y + oy; Spr(c, "props/river/stakes", px, py + 6);
                if (SongLau.trapDay[i] < 0) continue;
                int bob = Mathf.RoundToInt(Mathf.Sin(t * 2 + i) * 1.5f); Spr(c, "props/river/lo", px, py + 8 + bob); c.Fill(px - 16, py + 6 + bob, 32, 2, Pal.A(Pal.White, 110));
                if (SongLau.trapDay[i] < g.day && (int)(t * 2) % 2 == 0) c.TextOutlined(u.F12, "!", px, py - 30, Pal.WallYLight, 1);
            }
            for (int i = 0; i < SongLau.loot.Count; i++)
            {
                var l = SongLau.loot[i]; int lx = l.x + ox, lyy = l.y + oy; if (lx < -20 || lx > Ui.SW + 20 || lyy < -20 || lyy > Ui.SH + 20) continue;
                c.Fill(lx - 6, lyy + 1, 13, 2, Pal.A(Pal.Outline, 70)); string ls = l.id == "ve-chai" && (l.x + l.y) % 3 == 0 ? "lon" : l.id;
                if (!Spr(c, "props/river/loot-" + ls, lx, lyy + 2)) Icons.DrawSmall(u, Icons.OfBag(l.id), lx - 8, lyy - 14);
                if (((int)(t * 2.5f) + i) % 5 == 0) { c.Fill(lx + 4, lyy - 16, 5, 1, Pal.White); c.Fill(lx + 6, lyy - 18, 1, 5, Pal.White); }
            }
            // đồ vật, người, con vật: vẽ theo chân từ trên xuống
            order.Clear();
            for (int i = first; i < ly.props.Count; i++) { var p = ly.props[i]; if (p.x + ox > -220 && p.x + ox < Ui.SW + 220 && p.y + oy > -4 && p.y + oy < Ui.SH + 300) order.Add((p.y, 0, i)); }
            order.Add((seat >= 0 ? seats[seat].at.y + 14 : y, 1, 0));
            if (tuWalk || tuNow != Tu.Home) order.Add((!tuWalk && tuNow == Tu.Fire ? tuY + 1 : tuY, 2, 0));
            for (int i = 0; i < beasts.Count; i++) if (Shown(beasts[i])) order.Add((beasts[i].y, 3, i));
            if (boatGo) order.Add((BOATY, 4, 0));
            order.Sort(byY);
            foreach (var q in order)
                if (q.k == 0) Prop21(c, ly.props[q.i], ox, oy, t, lit);
                else if (q.k == 1) { if (seat >= 0) TopView.Sit(c, "shipper", seats[seat].dir, (int)seats[seat].at.x + ox, (int)seats[seat].at.y + oy); else DrawMe(c, ox, oy); }
                else if (q.k == 2) Tu21(c, ox, oy, t);
                else if (q.k == 3) Beast21(c, beasts[q.i], ox, oy, t);
                else Boat21(c, ox, oy, t);
            Night21(c, ox, oy, t);
            g.weather.Draw(c, g.clock, camX, camY);

            // ---- chữ với bảng nhỏ
            foreach (var f in floats) c.TextOutlined(u.F10, f.s, Mathf.RoundToInt(f.x) + ox, Mathf.RoundToInt(f.y) + oy, Pal.A(f.c, (byte)(255 * Mathf.Clamp01(f.t / .4f))), 1);
            if (Fishing) frod.DrawCard(u);
            else if (AtDock && SongLau.rod > 0 && seat < 0) c.TextOutlined(u.F10, Lang.T("Chạm bất kỳ đâu để quăng câu · B: sổ cá"), Ui.SW / 2, Ui.SH - 54, Pal.WallYLight, 1);
            var hv = Inp.Mouse2; var hw = new Vector2Int(hv.x + camX, hv.y + camY);
            bool talk = u.modal != null && u.modal.IsTalk;
            labelThing = !Fishing && !AtDock && seat < 0 && !talk ? NearThing() : null; labelRect = new RectInt(-99, -99, 0, 0);
            var show = labelThing; if (show == null && seat < 0 && !Fishing && !talk && !Pad.On) foreach (var th in things) if (th.rect.Contains(hw)) { show = th; break; }
            if (show != null && !(show == tTu && says.Exists(s => s.who == 0 && s.wait <= 0)))
            {
                int cx = show.rect.x + show.rect.width / 2 + ox, ty = Mathf.Max(20, show.arrowY + oy), ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 4f)) * -3);
                if (show == labelThing) { labelRect = new RectInt(cx - 8, ty + ab - 2, 16, 16); Ui.Arrow(c, cx, ty + ab, labelRect.Contains(hv)); }
                c.TextOutlined(u.F10, show.name, cx, ty + ab - 14, Pal.White, 1);
            }
            foreach (var s in says) { if (s.wait > 0) continue; var p = Head(s.who); int X = (int)p.x + ox, Y = (int)p.y + oy; if (X > -10 && X < Ui.SW + 10 && Y > 0 && Y < Ui.SH + 20) Bub(u, c, s.s, X, Y, Mathf.Abs(p.x - x) > 150 || Mathf.Abs(p.y - y) > 90 ? 0 : p.x > x ? 1 : -1); }
            if (tellT > 0 && calm != null)
            {
                byte a = (byte)(255 * Mathf.Clamp01(tellT / .6f)); var l = u.F10.Wrap(calm, 300);
                for (int i = 0; i < l.Count; i++) c.TextOutlined(u.F10, l[i], Ui.SW / 2, Ui.SH - 42 - (l.Count - 1 - i) * 13, Pal.A(Pal.White, a), 1);
            }
            else if (seat >= 0 && !Pad.On && !talk) c.TextOutlined(u.F10, TuOut && tuNow == Tu.Fire ? Lang.T("E: nói chuyện · Bước đi: đứng dậy") : Lang.T("E hoặc bước đi: đứng dậy"), Ui.SW / 2, Ui.SH - 24, Pal.WallYLight, 1);
            if (ly.exit.y + oy > -40 && ly.exit.y + oy < Ui.SH + 20)
            {
                int ay = Mathf.Max(64, ly.exit.y + oy + 30); Ui.ExitArrow(c, ly.exit.x + ox, ay, 0, 2);
                c.TextOutlined(u.F10, Lang.T("Về Phường Bến Mới"), ly.exit.x + ox + 26, ay - 6, Pal.WallYLight, 0);
            }
            int mw = mini.w, mh = mini.h, mx0 = Ui.SW - mw - 8, my0 = 8; c.Fill(mx0 - 2, my0 - 2, mw + 4, mh + 4, Pal.Outline); c.Blit(mini, mx0, my0);
            int vx = mx0 + camX * mw / ly.w, vy = my0 + camY * mh / ly.h, vw = Ui.SW * mw / ly.w, vh = Ui.SH * mh / ly.h; var vc = Pal.A(Pal.White, 200);
            c.Fill(vx, vy, vw, 1, vc); c.Fill(vx, vy + vh, vw, 1, vc); c.Fill(vx, vy, 1, vh, vc); c.Fill(vx + vw, vy, 1, vh + 1, vc);
            foreach (var l in SongLau.loot) c.Fill(mx0 + l.x * mw / ly.w - 1, my0 + l.y * mh / ly.h - 1, 2, 2, l.id == "tien" ? Pal.WallYLight : Pal.OrangeLight);
            if (tuWalk || tuNow != Tu.Home) { int a = mx0 + (int)tuX * mw / ly.w, b = my0 + (int)tuY * mh / ly.h; c.Fill(a - 2, b - 2, 4, 4, Pal.Outline); c.Fill(a - 1, b - 1, 2, 2, Pal.TealLight); }
            if ((int)(t * 4) % 2 == 0) c.Fill(mx0 + (int)x * mw / ly.w - 1, my0 + (int)y * mh / ly.h - 1, 3, 3, Pal.Red);
            if (titleT > 0 && !u.Toasting) c.TextOutlined(u.F12, Lang.T("Bãi Sông Lau"), Ui.SW / 2, 8, Pal.A(Pal.White, (byte)(255 * Mathf.Clamp01(titleT))), 1);
            if (!talk) u.StatsPanel(g, 6, 6);
        }
    }
}
