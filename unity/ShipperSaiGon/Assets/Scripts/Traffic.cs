// Xe NPC chạy theo làn bên phải, dừng đèn đỏ, giữ khoảng cách, rẽ ngẫu nhiên ở ngã tư, bóp còi khi bị người chơi chắn.
// Bản 2.0 "phép lịch sự": xe luôn thấy người chơi (kể cả lúc đang đi xuyên xe khác), đoán trước chỗ người chơi sắp chạy tới,
//   quẹo thì ngó làn trước, ngã tư không đèn ai tới trước đi trước, bị chắn thì lách qua chớ không húc, không bóp còi lúc đèn đỏ.
//   Đo bằng Shot "manners" (Traffic.Manners).
// Hướng: 0 = đông, 1 = nam, 2 = tây, 3 = bắc (y xuống dưới).
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Npc
    {
        public string kind;
        public float L, Wd, max, x, y, ra, sp, off, off0, stopT, stuck, ghost, honk, yieldT;
        public float wait, slow, passT, passOff, honkCd, sx, sy; public int go = -1; // chờ ở ngã tư, bị người chơi chắn bao lâu, đang lách qua, độ lệch lúc vừa quẹo (cho mượt); go = ngã tư đã tới lượt mình
        public int id, dir, planKey = -1, turn = -1, tk, tj;
        public SpriteRenderer sr;
        public Sprite[] dirs; // xe LimeZu góc 3/4: 4 hình theo hướng (đông, nam, tây, bắc); null = ảnh nhìn từ trên, xoay theo hướng

        public Vector2 Pos
        {
            get
            {
                var d = Traffic.DV[dir];
                return new Vector2(x - d.y * off + sx, y + d.x * off + sy);
            }
        }
    }

    public class Traffic
    {
        public static readonly Vector2Int[] DV = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };
        public static readonly float[] DA = { 0, Mathf.PI / 2, Mathf.PI, -Mathf.PI / 2 };
        const int BP = World.BP;
        const float STOP = 7; // dừng cách mép ngã tư (đứng sát quá là xe chạy ngang quẹt mũi)

        struct Kind
        {
            public string sprite;
            public float max;
            public int lz; // > 0: số mẫu trong vehicles/lz/<sprite>-<mẫu>-<hướng>.png
        }

        static readonly Dictionary<string, Kind> KINDS = new Dictionary<string, Kind>
        {
            { "car", new Kind { sprite = "car", max = 63, lz = 26 } },
            { "bike", new Kind { sprite = "npc-bike", max = 70 } },
            { "bus", new Kind { sprite = "bus", max = 47, lz = 6 } },
            { "truck", new Kind { sprite = "truck", max = 52, lz = 1 } },
            { "rival", new Kind { sprite = "rival-bike", max = 80 } },
            { "garbage", new Kind { sprite = "garbage", max = 40, lz = 2 } },
            { "ambulance", new Kind { sprite = "ambulance", max = 72, lz = 2 } },
            { "camper", new Kind { sprite = "camper", max = 50, lz = 1 } },
            { "fire", new Kind { sprite = "fire", max = 55, lz = 1 } },
        };

        public readonly List<Npc> list = new List<Npc>();
        public static int jams; // số lần xe kẹt quá 6 giây phải đi xuyên (đo kẹt xe, Shot "jam")
        readonly Transform root;

        public Traffic(Transform parent)
        {
            root = new GameObject("Traffic").transform;
            root.SetParent(parent, false);
            // 1.8 (bàn với Gemini + ChatGPT): xe LimeZu rộng 48–54 px (tải, cứu thương, cứu hỏa) to hơn làn 32 px, đè sang làn đối diện gây kẹt vô lý.
            //   Bỏ khỏi dòng xe thường ngày; bù bằng ô tô (≤ 37 px); xe rác (44 px) giữ 1 chiếc cho đỡ cảnh 2 xe to chồng hình.
            var counts = new (string, int)[] { ("car", 25), ("bike", 34), ("bus", 3), ("rival", 4), ("garbage", 1), ("camper", 1) };
            float area = World.NBX * World.NBY / 20f * (Season.NewYear ? .3f : 1); // số xe theo cỡ map (map chuẩn 4x5 khối)
            if (Maps.Cur.Remote) { area *= .25f; counts = new (string, int)[] { ("car", 20), ("bike", 34), ("camper", 1) }; } // đồi ma: vắng xe
            foreach (var (kind, n) in counts)
                for (int i = 0, m = n <= 1 ? n : Mathf.RoundToInt(n * area); i < m; i++) Spawn(kind);
        }

        static float Rnd => Random.value;
        static int Ri(int a, int b) => Random.Range(a, b + 1);

        void Spawn(string kind)
        {
            if (!FindSpot(180, out int d, out float x, out float y)) return;
            var K = KINDS[kind];
            var v = new Npc
            {
                kind = kind, max = K.max * (.85f + Rnd * .3f), x = x, y = y, dir = d, ra = DA[d],
                off = kind == "bike" || kind == "rival" ? (Rnd - .5f) * 12 : 2, // xe 4 bánh dạt ra lề 2 px cho xe ngược chiều rộng chỗ
            };
            string lz = "vehicles/lz/" + K.sprite + "-" + Ri(1, Mathf.Max(1, K.lz)) + "-";
            var moto = kind == "bike" ? Moto.Load("vehicles/moto/npc-" + Ri(1, 8)) : kind == "rival" ? Moto.Load("vehicles/moto/rival-" + Ri(1, 2)) : null;
            if (moto != null) // xe máy LimeZu 8 hướng; thân xe vẫn theo cỡ ảnh cũ
            {
                var tex = Art.Tex("vehicles/" + K.sprite);
                v.L = tex.height; v.Wd = tex.width;
                v.dirs = moto;
                v.sr = Art.SR(kind, moto[Moto.Dir(v.ra)], x, y, 0, root);
            }
            else // xe LimeZu 4 hướng
            {
                v.dirs = new Sprite[4];
                for (int i = 0; i < 4; i++) v.dirs[i] = Art.Spr(lz + i, Art.Center);
                // thân xe: dài = bề ngang hình nhìn ngang, rộng = bề ngang hình nhìn dọc (bớt viền)
                v.L = Art.Tex(lz + "0").width - 4; v.Wd = Mathf.Min(Art.Tex(lz + "1").width - 4, 40);
                v.sr = Art.SR(kind, v.dirs[d], x, y, 0, root);
            }
            v.off0 = v.off; v.id = list.Count;
            list.Add(v);
        }

        // chỗ trống ngẫu nhiên trên làn đường, cách người chơi ít nhất far px
        bool FindSpot(float far, out int d, out float x, out float y)
        {
            var P = Game.I.P;
            d = 0; x = y = 0;
            for (int n = 0; n < 60; n++)
            {
                d = Ri(0, 3);
                if (d % 2 == 0)
                {
                    int j = Ri(0, World.NBY), k = Ri(0, World.NBX - 1);
                    y = j * BP + (d == 0 ? 48 : 16);
                    x = k * BP + 64 + 40 + Rnd * (BP - 144);
                }
                else
                {
                    int k = Ri(0, World.NBX), j = Ri(0, World.NBY - 1);
                    x = k * BP + (d == 1 ? 16 : 48);
                    y = j * BP + 64 + 40 + Rnd * (BP - 144);
                }
                bool clash = false;
                foreach (var o in list) if (Mathf.Abs(o.x - x) + Mathf.Abs(o.y - y) < 90) { clash = true; break; }
                if (clash || Mathf.Abs(P.x - x) + Mathf.Abs(P.y - y) < far) continue;
                if (Game.I.inc != null && Game.I.inc.InSegment(x, y)) continue;
                return true;
            }
            return false;
        }

        // rạp cưới vừa dựng (ngoài màn hình): xe đang ở đoạn đó dời đi chỗ khác, xe sắp rẽ vào thì chọn lại hướng
        public void ClearSegment()
        {
            var inc = Game.I.inc;
            foreach (var v in list)
            {
                if (v.turn >= 0 && inc.Blocks(v.turn, v.tk, v.tj)) { v.turn = -1; v.planKey = -1; }
                if (!inc.InSegment(v.x, v.y) || !FindSpot(700, out int d, out float x, out float y)) continue;
                v.x = x; v.y = y; v.dir = d; v.ra = DA[d]; v.sp = 0; v.stuck = 0; v.turn = -1; v.planKey = -1;
            }
        }

        // ---------- đường đua (Race.cs): cất xe 4 bánh đang ở trên vòng đua, đua xong trả lại ----------
        readonly List<Npc> parked = new List<Npc>();
        static bool Heavy(Npc v) => v.kind != "bike" && v.kind != "rival";

        public void ClearCourse()
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var v = list[i];
                if (!Heavy(v)) continue;
                if (Race.OnCourse(v.x, v.y)) { v.sr.enabled = false; parked.Add(v); list.RemoveAt(i); }
                else { v.turn = -1; v.planKey = -1; } // chọn lại hướng, đừng rẽ vào vòng đua
            }
        }

        public void Restore()
        {
            foreach (var v in parked)
            {
                if (v.sr == null) continue; // map đã dỡ
                if (!FindSpot(500, out int d, out float x, out float y) && !FindSpot(180, out d, out x, out y)) { Object.Destroy(v.sr.gameObject); continue; }
                v.x = x; v.y = y; v.dir = d; v.ra = DA[d]; v.sp = v.stuck = v.stopT = 0; v.turn = -1; v.planKey = -1;
                v.sr.enabled = true;
                list.Add(v);
            }
            parked.Clear();
        }

        struct Ix
        {
            public int k, j;
            public float dist;
            public bool inside, ok;
        }

        // Ngã tư kế tiếp trước mũi xe.
        static Ix NextIx(Npc v)
        {
            int d = v.dir;
            float h = v.L / 2;
            if (d % 2 == 0)
            {
                float f = d == 0 ? v.x + h : v.x - h;
                if (f < 0 || f > World.WPX) return default;
                int j = Mathf.FloorToInt(v.y / BP);
                float m = ((f % BP) + BP) % BP;
                if (m < 64) return new Ix { k = Mathf.FloorToInt(f / BP), j = j, dist = -1, inside = true, ok = true };
                if (d == 0)
                {
                    int k = Mathf.FloorToInt(f / BP) + 1;
                    return k > World.NBX ? default : new Ix { k = k, j = j, dist = k * BP - f, ok = true };
                }
                int k2 = Mathf.FloorToInt(f / BP);
                return new Ix { k = k2, j = j, dist = f - (k2 * BP + 64), ok = true };
            }
            else
            {
                float f = d == 1 ? v.y + h : v.y - h;
                if (f < 0 || f > World.HPX) return default;
                int k = Mathf.FloorToInt(v.x / BP);
                float m = ((f % BP) + BP) % BP;
                if (m < 64) return new Ix { k = k, j = Mathf.FloorToInt(f / BP), dist = -1, inside = true, ok = true };
                if (d == 1)
                {
                    int j = Mathf.FloorToInt(f / BP) + 1;
                    return j > World.NBY ? default : new Ix { k = k, j = j, dist = j * BP - f, ok = true };
                }
                int j2 = Mathf.FloorToInt(f / BP);
                return new Ix { k = k, j = j2, dist = f - (j2 * BP + 64), ok = true };
            }
        }

        public static bool Allowed(int nd, int k, int j) => (nd == 0 ? k < World.NBX : nd == 2 ? k > 0 : nd == 1 ? j < World.NBY : j > 0)
            && (Game.I.inc == null || !Game.I.inc.Blocks(nd, k, j)); // đoạn có rạp cưới thì né

        static int ChooseTurn(int d, int k, int j, bool heavy)
        {
            var o = new List<int>();
            bool Allowed(int nd, int kk, int jj) => Traffic.Allowed(nd, kk, jj) && !(heavy && Race.ClosedTo(nd, kk, jj));
            if (Allowed(d, k, j)) { o.Add(d); o.Add(d); o.Add(d); }
            int l = (d + 3) % 4, r = (d + 1) % 4;
            if (Allowed(l, k, j)) o.Add(l);
            if (Allowed(r, k, j)) { o.Add(r); o.Add(r); }
            return o.Count > 0 ? o[Random.Range(0, o.Count)] : (d + 2) % 4;
        }

        // Toạ độ làn đích khi rẽ sang hướng nd tại ngã tư (k, j).
        static float TurnLine(int nd, int k, int j) => nd == 3 ? k * BP + 48 : nd == 1 ? k * BP + 16 : nd == 0 ? j * BP + 48 : j * BP + 16;

        // Khoảng trống từ mũi xe tới xe NPC phía trước.
        float GapAhead(Npc v)
        {
            var dv = DV[v.dir];
            float dx = dv.x, dy = dv.y, px = -dy, py = dx, lim = 1e9f;
            var vp = v.Pos;
            foreach (var o in list)
            {
                if (o == v || o.dir == (v.dir + 2) % 4) continue; // xe ngược chiều ở làn bên kia, không bao giờ chặn nhau (xe to chỉ lấn tim đường vài px)
                if (Mathf.Abs(o.x - vp.x) > 170 || Mathf.Abs(o.y - vp.y) > 170) continue;
                bool same = o.dir == v.dir;
                var op = o.Pos;
                float rx = op.x - vp.x, ry = op.y - vp.y, al = rx * dx + ry * dy;
                if (al <= 0 || al > v.L / 2 + 100) continue;
                if (Mathf.Abs(rx * px + ry * py) > v.Wd / 2 + (same ? o.Wd / 2 : o.L / 2) - 1) continue;
                float gp = al - v.L / 2 - (same ? o.L / 2 : o.Wd / 2);
                if (!same && gp < -3 && v.id < o.id) continue; // lỡ lấn vô nhau rồi: một chiếc đi trước cho thoáng, đừng nhìn nhau hoài
                if (gp < lim) lim = gp;
            }
            return lim;
        }

        // Khoảng trống từ mũi xe (tâm ở at, chạy hướng dir) tới người chơi, tính cả chỗ người chơi sắp chạy tới trong 0,75 giây. 1e9 = không vướng.
        static float PlayerGap(Npc v, int dir, Vector2 at, bool body)
        {
            var P = Game.I.P; var d = DV[dir];
            if (P.boat) return 1e9f;
            float best = 1e9f, half = v.Wd / 2 + (P.onFoot ? 5 : 8), front = v.L / 2 + (P.onFoot ? 5 : Mathf.Abs(d.x * Mathf.Cos(P.a) + d.y * Mathf.Sin(P.a)) > .7f ? 14 : 8);
            bool moving = Mathf.Abs(P.vx) + Mathf.Abs(P.vy) > 12;
            for (int i = 0; i < (moving ? 4 : 1); i++)
            {
                float t = i * .25f, rx = P.x + P.vx * t - at.x, ry = P.y + P.vy * t - at.y;
                float al = rx * d.x + ry * d.y, la = Mathf.Abs(rx * -d.y + ry * d.x);
                if (la > half || al > front + 100) continue;
                if (al < (body ? -front : i == 0 ? 0 : v.L / 4)) continue; // body = xét luôn chỗ thân xe sắp chiếm (lúc quẹo)
                if (al - front < best) best = al - front;
            }
            return best;
        }

        // Có xe khác đang ở trong ô ngã tư, cắt ngang đường mình không
        bool BoxBusy(Npc v, Ix ix)
        {
            float x0 = ix.k * BP, y0 = ix.j * BP;
            foreach (var o in list)
            {
                if (o == v || o.dir % 2 == v.dir % 2 || o.x < x0 - 60 || o.x > x0 + 124 || o.y < y0 - 60 || o.y > y0 + 124) continue;
                var p = o.Pos; bool hz = o.dir % 2 == 0;
                float hx = hz ? o.L / 2 : o.Wd / 2, hy = hz ? o.Wd / 2 : o.L / 2;
                if (p.x + hx > x0 && p.x - hx < x0 + 64 && p.y + hy > y0 && p.y - hy < y0 + 64) return true;
            }
            return false;
        }

        // Ngã tư không đèn: trục ngang hay trục dọc đang tới lượt; bên nào chờ lâu hơn thì được đi trước.
        readonly Dictionary<int, (int ax, float until)> lane = new Dictionary<int, (int, float)>();
        readonly Dictionary<int, (float wait, float at)> queue = new Dictionary<int, (float, float)>();
        bool MayEnter(Npc v, Ix ix, int key, float now)
        {
            if (v.go == key) return true;
            int ax = v.dir % 2;
            if (v.wait < 7)
            {
                if (BoxBusy(v, ix) || ExitFull(v, ix)) return false;
                if (lane.TryGetValue(key, out var h) && h.ax != ax && now < h.until && now > h.until - 3) return false;
                if (queue.TryGetValue(key * 2 + 1 - ax, out var q) && Mathf.Abs(now - q.at) < .1f && q.wait > v.wait + .4f) return false;
            }
            lane[key] = (ax, now + 1.1f); v.go = key;
            return true;
        }

        // Bên kia ngã tư còn chỗ cho mình không (đừng chạy vô rồi nằm chắn giữa ngã tư)
        bool ExitFull(Npc v, Ix ix)
        {
            int nd = v.turn < 0 || v.turn == (v.dir + 2) % 4 ? v.dir : v.turn; var d = DV[nd];
            float ex = ix.k * BP + (nd == 0 ? 64 : nd == 2 ? 0 : nd == 1 ? 16 : 48), ey = ix.j * BP + (nd == 1 ? 64 : nd == 3 ? 0 : nd == 0 ? 48 : 16);
            foreach (var o in list)
            {
                if (o == v || o.dir != nd || o.sp > 8) continue;
                float rx = o.x - ex, ry = o.y - ey, al = rx * d.x + ry * d.y;
                if (Mathf.Abs(rx * -d.y + ry * d.x) < 14 && al > -o.L / 2 && al - o.L / 2 < v.L + 8) return true;
            }
            return false;
        }

        // Chỗ mình sắp quẹo vô có xe khác không; quẹo trái thì phải đợi xe ngược chiều qua hết
        bool TurnBusy(Npc v, int nd, Vector2 at)
        {
            if (nd == (v.dir + 3) % 4)
            {
                var d = DV[v.dir];
                foreach (var o in list)
                {
                    if (o.dir != (v.dir + 2) % 4) continue;
                    var p = o.Pos; float al = (p.x - at.x) * d.x + (p.y - at.y) * d.y, la = Mathf.Abs((p.x - at.x) * -d.y + (p.y - at.y) * d.x);
                    if (la < 50 && al > -o.L / 2 - v.Wd / 2 && al < 58 + o.L / 2 && (o.sp > 5 || al < o.L / 2 + v.Wd / 2)) return true;
                }
            }
            bool hz = nd % 2 == 0; float hx = (hz ? v.L : v.Wd) / 2, hy = (hz ? v.Wd : v.L) / 2;
            foreach (var o in list)
            {
                if (o == v || Mathf.Abs(o.x - at.x) > 90 || Mathf.Abs(o.y - at.y) > 90) continue;
                var p = o.Pos; bool oh = o.dir % 2 == 0;
                if (Mathf.Abs(p.x - at.x) < hx + (oh ? o.L : o.Wd) / 2 && Mathf.Abs(p.y - at.y) < hy + (oh ? o.Wd : o.L) / 2) return true;
            }
            return false;
        }

        // Người chơi đứng chắn: tìm chỗ lách. Trả về độ lệch so với tim làn (âm = phía tim đường), NaN = không lách được.
        float PassSide(Npc v)
        {
            var P = Game.I.P; var d = DV[v.dir];
            float rx = P.x - v.x, ry = P.y - v.y, pl = rx * -d.y + ry * d.x, need = v.Wd / 2 + 8 + 3;
            foreach (float to in new[] { pl + need, pl - need })
            {
                if (to + v.Wd / 2 > 17 || to - v.Wd / 2 < -46) continue; // không leo lề, không lấn hết làn kia
                bool ok = true;
                foreach (var o in list)
                {
                    if (o == v || o.dir % 2 != v.dir % 2) continue;
                    var op = o.Pos; float ox = op.x - v.x, oy = op.y - v.y, al = ox * d.x + oy * d.y, la = ox * -d.y + oy * d.x;
                    if (Mathf.Abs(la - to) > (v.Wd + o.Wd) / 2 + 1) continue;
                    if (o.dir == v.dir ? al > -v.L && al < 70 : al > -30 && al < 200) { ok = false; break; }
                }
                if (ok) return to;
            }
            return float.NaN;
        }

        // Người chơi bóp còi: xe máy NPC phía trước (cùng chiều, trong 110 px) nép sát lề phải. Ô tô, buýt, tải không tạt lề.
        public void YieldTo(Player P)
        {
            float pa = Mathf.Atan2(P.vy, P.vx);
            if (Mathf.Abs(P.sp) < 5) pa = P.a;
            foreach (var v in list)
            {
                if (v.kind != "bike" && v.kind != "rival") continue;
                var d = DV[v.dir];
                float rx = v.x - P.x, ry = v.y - P.y, al = rx * d.x + ry * d.y;
                if (al < 4 || al > 110 || Mathf.Abs(rx * -d.y + ry * d.x) > 28) continue;
                if (Mathf.Cos(pa - DA[v.dir]) < .6f) continue; // chỉ xe cùng chiều phía trước
                v.yieldT = 2.5f;
            }
        }

        // Bị người chơi chắn: chờ, rồi lách qua; lách không được thì nhắc một tiếng cho đàng hoàng; lâu quá thì quay đầu đi đường khác.
        void Manner(Npc v, float dt, bool blocked, bool nearIx)
        {
            var g = Game.I; v.honkCd -= dt;
            bool two = !Heavy(v);
            if (v.passT > 0)
            {
                v.passT -= dt;
                var d = DV[v.dir]; float al = (g.P.x - v.x) * d.x + (g.P.y - v.y) * d.y;
                if (al < -v.L / 2 - 16 || al > 90) v.passT = 0; // qua rồi
            }
            float tgt = v.passT > 0 ? v.passOff : v.yieldT > 0 && two ? 11 : v.off0;
            v.off = Mathf.MoveTowards(v.off, tgt, (v.passT > 0 || Mathf.Abs(v.off - tgt) > 12 ? 30 : 16) * dt);
            if (!blocked) { v.slow = Mathf.Max(0, v.slow - dt * 2); return; }
            v.slow += dt;
            if (v.passT <= 0 && !nearIx && v.slow > (two ? .5f : 1.4f)) { float to = PassSide(v); if (!float.IsNaN(to)) { v.passOff = to; v.passT = 4; } }
            if (v.slow > 3.2f && v.passT <= 0 && v.honkCd <= 0 && g.clock > nextHonk)
            {
                v.honkCd = 12; nextHonk = g.clock + 5; honks++;
                string[] ask = two ? new[] { Lang.T("Cho qua xíu em ơi!"), Lang.T("Nép vô chút nha bạn ơi!"), Lang.T("Bíp!") } : new[] { Lang.T("Bíp!"), Lang.T("Em ơi, cho anh qua với!") };
                g.ui.Say(v.x, v.y - 16, ask[Random.Range(0, ask.Length)]);
            }
            if (v.slow > 8 && v.passT <= 0 && !nearIx) { UTurn(v); v.slow = 0; } // chờ hoài không được: quay đầu
        }
        float nextHonk;

        public void Update(float dt)
        {
            var g = Game.I;
            foreach (var v in list)
            {
                float want = v.max;
                if (v.kind == "bike" || v.kind == "rival")
                {
                    // bị bám đuôi sát (người chơi ngay sau, cùng chiều) cũng tự nép vào
                    var d0 = DV[v.dir];
                    float rx = v.x - g.P.x, ry = v.y - g.P.y, al = rx * d0.x + ry * d0.y;
                    if (al > 4 && al < 38 && Mathf.Abs(rx * -d0.y + ry * d0.x) < 14 && g.P.sp > 20 && Mathf.Cos(g.P.a - DA[v.dir]) > .7f) v.yieldT = Mathf.Max(v.yieldT, 1.5f);
                    if (v.yieldT > 0) { v.yieldT -= dt; want = Mathf.Min(want, v.max * .8f); }
                }
                if (v.stopT > 0) { v.stopT -= dt; want = 0; }
                v.sx = Mathf.MoveTowards(v.sx, 0, 60 * dt); v.sy = Mathf.MoveTowards(v.sy, 0, 60 * dt);
                var ix = NextIx(v); bool red = false;
                if (ix.ok)
                {
                    int key = World.Key(ix.k, ix.j);
                    if (ix.dist < 30 && v.planKey != key)
                    {
                        v.planKey = key;
                        v.turn = ChooseTurn(v.dir, ix.k, ix.j, Heavy(v));
                        v.tk = ix.k; v.tj = ix.j;
                    }
                    if (!g.world.Lit(ix.k, ix.j)) // ngã tư không đèn: chậm lại, trong ô giao đang có xe cắt ngang thì chờ một chút
                    {
                        if (!ix.inside && ix.dist < 40)
                        {
                            want = Mathf.Min(want, v.max * .7f);
                            if (!MayEnter(v, ix, key, g.clock))
                            {
                                want = Mathf.Min(want, Mathf.Max(0, ix.dist - STOP) * 3);
                                if (v.sp < 6) { v.wait += dt; int qk = key * 2 + v.dir % 2; if (!queue.TryGetValue(qk, out var q) || g.clock - q.at > .1f || q.wait < v.wait || q.at > g.clock) queue[qk] = (v.wait, g.clock); }
                            }
                        }
                    }
                    else if (!ix.inside && ix.dist < 36)
                    {
                        char L = g.world.LightAt(ix.k, ix.j, v.dir % 2 == 0, g.clock);
                        if (L == 'r' || (L == 'y' && ix.dist > 14) || (v.go != key && v.wait < 7 && (BoxBusy(v, ix) || ExitFull(v, ix))))
                        {
                            want = Mathf.Min(want, Mathf.Max(0, ix.dist - STOP) * 3); red = true;
                            if (L == 'g' && v.sp < 6) v.wait += dt;
                        }
                        else v.go = key;
                    }
                }
                if (ix.ok && ix.inside && v.go >= 0) { v.go = -1; v.wait = 0; }
                bool byP = false;
                if (v.turn >= 0 && v.turn == (v.dir + 2) % 4) { if (ix.ok && ix.inside) UTurn(v); } // hết lối (đường đua, rạp cưới): quay đầu ngay miệng ngã tư, sang làn ngược lại
                else if (v.turn >= 0 && v.turn != v.dir)
                {
                    float tl = TurnLine(v.turn, v.tk, v.tj);
                    int d = v.dir; bool hz = d % 2 == 0;
                    float rem = d == 0 ? tl - v.x : d == 2 ? v.x - tl : d == 1 ? tl - v.y : v.y - tl;
                    if (rem < 24) // sắp quẹo: ngó chỗ sắp quẹo vô trước
                    {
                        var nd2 = DV[v.turn]; var at = new Vector2((hz ? tl : v.x) - nd2.y * v.off0, (hz ? v.y : tl) + nd2.x * v.off0);
                        float gp = PlayerGap(v, v.turn, at, true);
                        if (gp < 10) { want = Mathf.Min(want, Mathf.Max(0, rem - 2) * 3); byP = true; }
                        else if (v.wait < 4 && v.ghost <= 0 && TurnBusy(v, v.turn, at)) { want = Mathf.Min(want, Mathf.Max(0, rem - 2) * 3); if (v.sp < 6) v.wait += dt; }
                        if (rem <= 0 && gp >= 10)
                        {
                            var was = v.Pos;
                            if (hz) v.x = tl; else v.y = tl;
                            v.dir = v.turn; v.turn = -1; v.wait = 0; v.passT = 0; v.off = v.off0;
                            v.sx = v.sy = 0; var now = v.Pos; v.sx = was.x - now.x; v.sy = was.y - now.y; // trượt êm vô làn mới, không nhảy cái rụp
                        }
                    }
                }
                else if (v.turn == v.dir) v.turn = -1;

                bool blocked = false;
                if (v.ghost > 0) v.ghost -= dt;
                else
                {
                    float gp = GapAhead(v);
                    if (gp < 1e9f)
                    {
                        float w2 = gp <= 4 ? 0 : (gp - 4) * 2.2f;
                        if (w2 < want) { want = w2; blocked = true; }
                    }
                }
                // người chơi: lúc nào cũng tính, không bao giờ đi xuyên
                float pg = PlayerGap(v, v.dir, v.Pos, false);
                if (pg < 1e9f)
                {
                    float w2 = pg <= 9 ? 0 : (pg - 9) * 2.4f;
                    if (v.passT > 0 && pg > 2) w2 = Mathf.Max(w2, 16); // đang lách thì nhích tới
                    if (w2 < want) { want = w2; byP = true; }
                }
                bool straight = v.turn < 0 || v.turn == v.dir;
                Manner(v, dt, byP && !red && !blocked && v.sp < 12, ix.ok && ix.dist < 60 && !straight);
                if (v.slow > 2.5f && !straight && v.turn != (v.dir + 2) % 4 && Allowed(v.dir, v.tk, v.tj)) v.turn = -1; // người chơi đứng ngay chỗ quẹo: thôi đi thẳng
                want *= (1 - .55f * g.flood.Depth(v.x, v.y)) * (1 - .2f * g.weather.rain) * Trends.Slow(v.x, v.y); // bò qua chỗ ngập, mưa thì chạy chậm 20%
                v.sp += Mathf.Clamp(want - v.sp, -200 * dt, 60 * dt);
                var nd = DV[v.dir];
                v.x += nd.x * v.sp * dt;
                v.y += nd.y * v.sp * dt;
                // ra khỏi bản đồ (không có ngã tư phía trước) thì quay đầu
                if (v.x < -20 || v.y < -20 || v.x > World.WPX + 20 || v.y > World.HPX + 20) UTurn(v);
                if (blocked && v.sp < 2) { v.stuck += dt; if (v.stuck > 6) { v.ghost = 1.5f; v.stuck = 0; jams++; } } // xe với xe kẹt nhau: thôi thì lướt qua nhau
                else v.stuck = 0;
                float da = Mathf.Atan2(Mathf.Sin(DA[v.dir] - v.ra), Mathf.Cos(DA[v.dir] - v.ra));
                v.ra += da * Mathf.Min(1, dt * 9);
            }
        }

        // ---------- đo phép lịch sự (Shot "manners") ----------
        // Thả người chơi vô 5 kiểu tình huống, cho phố chạy nhanh, đếm: xe húc người chơi (lỗi của xe), giây xe chồng lên nhau, còi, lần kẹt quá 6 giây.
        public static int honks;
        public string Manners()
        {
            var g = Game.I; var P = g.P; var rep = new System.Text.StringBuilder(); const float DT = 1 / 60f;
            Random.InitState(7); float clock0 = g.clock; int allHit = 0; float allLap = 0; float spd = 0; int spdN = 0;
            string[] names = { "dung giua nga tu khong den", "dung giua lan", "chay thang theo lan phai", "chay bang ngang nga tu", "di bo qua duong" };
            for (int sc = 0; sc < names.Length; sc++)
            {
                int hit = 0, h0 = honks, j0 = jams; float lap = 0; var touch = new HashSet<Npc>();
                for (int rep2 = 0; rep2 < 6; rep2++)
                {
                    int k, j, n = 0; do { k = Ri(1, World.NBX - 1); j = Ri(1, World.NBY - 1); } while (sc == 0 && g.world.Lit(k, j) && n++ < 50);
                    float t = 0; touch.Clear();
                    float cx = k * BP, cy = j * BP;
                    P.vx = P.vy = P.sp = 0; P.a = 0; P.onFoot = sc == 4;
                    if (sc == 0) { P.x = cx + 32 + Ri(-14, 14); P.y = cy + 32 + Ri(-14, 14); }
                    else if (sc == 1) { P.x = cx + 64 + 90; P.y = cy + 48; }
                    else if (sc == 2) { P.x = cx - 300 + 64; P.y = cy + 48; P.vx = P.sp = 95; }
                    else if (sc == 3) { P.x = cx + 48; P.y = cy + 230; P.vy = -95; P.sp = 95; P.a = -Mathf.PI / 2; }
                    else { P.x = cx + 64 + 120; P.y = cy + 74; P.vy = -44; P.sp = 0; P.a = -Mathf.PI / 2; }
                    foreach (var v in list) { var p = v.Pos; if (Mathf.Abs(p.x - P.x) < v.L / 2 + 30 && Mathf.Abs(p.y - P.y) < v.L / 2 + 30 && FindSpot(200, out int d, out float x, out float y)) { v.x = x; v.y = y; v.dir = d; v.ra = DA[d]; v.turn = -1; v.planKey = -1; } }
                    for (; t < 20; t += DT)
                    {
                        g.clock += DT; Update(DT);
                        P.x += P.vx * DT; P.y += P.vy * DT;
                        if (sc == 2 && P.x > World.WPX - 80) P.x = 80;
                        if (sc == 3 && P.y < 80) P.y = World.HPX - 80;
                        if (sc == 4 && (P.y < cy - 10 || P.y > cy + 74)) P.vy = P.y < cy ? 44 : -44; // đi qua đi lại
                        foreach (var v in list)
                        {
                            var p = v.Pos; var d = DV[v.dir]; bool hz = v.dir % 2 == 0;
                            float hx = hz ? v.L / 2 : v.Wd / 2, hy = hz ? v.Wd / 2 : v.L / 2;
                            bool on = Mathf.Abs(P.x - p.x) < hx + 6 && Mathf.Abs(P.y - p.y) < hy + 6;
                            if (!on) { touch.Remove(v); continue; }
                            if (!touch.Add(v)) continue;
                            float al = (P.x - p.x) * d.x + (P.y - p.y) * d.y; // chạm ở mũi xe, xe đang lao tới nhanh hơn người chơi bỏ chạy = lỗi của xe
                            if (al > v.L / 2 - 5 && v.sp > 8 && v.sp - (P.vx * d.x + P.vy * d.y) > 4) hit++;
                        }
                        if ((int)(t / DT) % 60 == 0) foreach (var v in list) { spd += v.sp / v.max; spdN++; }
                        if ((int)(t / DT) % 10 == 0)
                            for (int a = 0; a < list.Count; a++) for (int b = a + 1; b < list.Count; b++)
                            {
                                var u = list[a]; var w = list[b]; if (Mathf.Abs(u.x - w.x) > 80 || Mathf.Abs(u.y - w.y) > 80) continue;
                                var pu = u.Pos; var pw = w.Pos; bool hu = u.dir % 2 == 0, hw = w.dir % 2 == 0;
                                float ox = ((hu ? u.L : u.Wd) + (hw ? w.L : w.Wd)) / 2 - Mathf.Abs(pu.x - pw.x), oy = ((hu ? u.Wd : u.L) + (hw ? w.Wd : w.L)) / 2 - Mathf.Abs(pu.y - pw.y);
                                if (ox > 5 && oy > 5) lap += DT * 10;
                            }
                    }
                }
                rep.AppendLine(names[sc] + ": huc=" + hit + " chong=" + lap.ToString("0") + "s coi=" + (honks - h0) + " ket=" + (jams - j0));
                allHit += hit; allLap += lap;
            }
            P.onFoot = false; g.clock = clock0;
            rep.AppendLine("TONG: huc=" + allHit + " chong=" + allLap.ToString("0") + "s xe=" + list.Count + " toc do tb=" + (spd / spdN * 100).ToString("0") + "% (10 phut pho)");
            return rep.ToString();
        }

        static void UTurn(Npc v)
        {
            int nd = (v.dir + 2) % 4; var was = v.Pos;
            v.x = Mathf.Clamp(v.x, 0, World.WPX);
            v.y = Mathf.Clamp(v.y, 0, World.HPX);
            if (nd % 2 == 0) v.y = Mathf.Floor(v.y / BP) * BP + (nd == 0 ? 48 : 16);
            else v.x = Mathf.Floor(v.x / BP) * BP + (nd == 1 ? 16 : 48);
            v.dir = nd; v.ra = DA[nd]; v.turn = -1; v.passT = 0; v.off = v.off0;
            v.sx = v.sy = 0; var now = v.Pos; v.sx = was.x - now.x; v.sy = was.y - now.y;
        }

        public void Sync()
        {
            foreach (var v in list)
            {
                var p = v.Pos;
                v.sr.transform.localPosition = Art.W(p.x, p.y);
                if (v.dirs != null) // xe góc 3/4: chọn hình theo hướng gần nhất, không xoay
                {
                    int i = v.dirs.Length == 8 ? Moto.Dir(v.ra) : ((Mathf.RoundToInt(v.ra / (Mathf.PI / 2)) % 4) + 4) % 4;
                    v.sr.sprite = v.dirs[i];
                    v.sr.transform.localRotation = Quaternion.identity;
                }
                else v.sr.transform.localRotation = Art.Rot(v.ra);
                v.sr.sortingOrder = Art.Sort(p.y);
            }
        }
    }
}
