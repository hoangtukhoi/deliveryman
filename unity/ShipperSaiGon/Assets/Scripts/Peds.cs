// Người đi bộ vòng quanh vỉa hè mỗi khối nhà; chó giữ nhà trong hẻm, thấy xe là đuổi.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    // Ảnh người đi bộ vẽ ĐỨNG (nhìn sau lưng), không xoay được: mỗi hướng một bộ ảnh.
    // up = đi lên (đã có), down = đi xuống (mặt trước), side = đi sang phải (đi trái thì lật gương).
    // Thiếu bộ nào thì tạm dùng bộ up, người vẫn đứng thẳng.
    public class PedLook
    {
        public Sprite[] up, down, side, idleDown;

        public static PedLook Load(string kind)
        {
            string b = "anim/ped-" + kind + "-walk";
            var up = Strip4(b + "/sheet");
            return new PedLook
            {
                up = up,
                down = Art.Has(b + "-down/sheet") ? Strip4(b + "-down/sheet") : up,
                side = Art.Has(b + "-side/sheet") ? Strip4(b + "-side/sheet") : up,
                idleDown = Art.Has("anim/ped-" + kind + "-idle-down/sheet") ? Strip4("anim/ped-" + kind + "-idle-down/sheet", 6) : null,
            };
        }

        // Sheet 4 frame nằm ngang, neo ở chân (giữa, cách đáy 2 px) giống các sheet đi bộ đã có.
        static Sprite[] Strip4(string path, int n = 4)
        {
            var t = Art.Tex(path);
            int fw = t.width / n, fh = t.height;
            return Art.Sheet(path, fw, fh, fw / 2, fh - 2);
        }
    }

    public class Ped
    {
        public Block b;
        public float s, spd, down, cd, animT;
        public PedLook look;
        public SpriteRenderer sr;
        public Vector2 pos;
        public float a;
        // mưa: nón lá cứ đi; có dù thì bung dù đi tiếp; còn lại chạy vào mái hiên đứng chờ
        public bool hat, umb, sheltered;
        public float vs, home = float.NaN; // vs: vận tốc dọc vòng đi hiện tại; home: chỗ trú (toạ độ s)
        public float fleeT; public int fleeDir; // bản 1.7: bị Ma Mỡ hù, quay đầu bỏ chạy
        public bool free;       // công viên: rời vòng đi, chạy tới gốc cây
        public Vector2 fpos, tree;
        public int fh;
        public SpriteRenderer usr;
    }

    public class Dog
    {
        public float hx, hy, x, y, t, cd, a = Mathf.PI / 2, animT, barkT;
        public int st;
        public bool moving;
        public SpriteRenderer sr;
    }

    public class Peds
    {
        const float SIDE = 17 * World.T, PER = SIDE * 4;
        public readonly List<Ped> peds = new List<Ped>();
        public readonly List<Dog> dogs = new List<Dog>();
        Sprite[] dogFrames, cho; // cho: con chó nhìn 3/4 của bản giờ thật, đổi khung theo hướng đi chớ không xoay hình

        public Peds(Transform parent)
        {
            var root = new GameObject("Peds").transform;
            root.SetParent(parent, false);
            var sets = new[] { PedLook.Load("nonla"), PedLook.Load("man"), PedLook.Load("girl"), PedLook.Load("vendor") };
            // mùa lễ: Halloween người ta hóa trang, Noel có người mặc đồ đỏ; mùng Một phố vắng
            PedLook[] fest = Season.Now == Season.HW ? new[] { PedLook.Load("masheet"), PedLook.Load("masheet2") } : Season.Now == Season.XM ? new[] { PedLook.Load("santa") } : null;
            float dress = Season.Now == Season.HW && Season.Main ? .45f : .15f;
            if (Maps.Cur.noel) { fest = new[] { PedLook.Load("santa") }; dress = .35f; } // phố Noel: nhiều người mặc đồ ông già Noel
            if (Maps.Cur.haunt) { fest = new[] { PedLook.Load("ghost"), PedLook.Load("ghostg"), PedLook.Load("pumpkin"), PedLook.Load("ghost") }; dress = .8f; } // đồi ma: người đi đường toàn ma với con nít đầu bí ngô
            var umbs = Art.Has("props/umbrella") ? Art.Sheet("props/umbrella", 16, 10, 8, 9) : null;
            var w = Game.I.world;
            foreach (var b in w.blocks)
                for (int i = 0; i < (Season.NewYear ? 1 : b.park && Maps.Cur.Remote ? 1 : b.park ? 3 : 2); i++)
                {
                    var p = new Ped
                    {
                        b = b, s = w.R() * PER, spd = (14 + w.R() * 12) * (w.R() < .5f ? 1 : -1),
                        look = sets[w.R() < .12f ? 3 : w.Ri(0, 2)], animT = w.R(),
                    };
                    if (fest != null && w.R() < dress) p.look = fest[w.Ri(0, fest.Length - 1)];
                    p.sr = Art.SR("ped", p.look.up[0], 0, 0, 0, root);
                    p.hat = p.look == sets[0];
                    p.fh = Mathf.RoundToInt(p.look.up[0].rect.height);
                    p.vs = p.spd;
                    if (umbs != null && !p.hat && p.look != sets[3] && w.R() < .4f)
                    {
                        p.umb = true;
                        p.usr = Art.SR("umbrella", umbs[w.Ri(0, umbs.Length - 1)], 0, 0, 0, root);
                        p.usr.enabled = false;
                    }
                    peds.Add(p);
                }
            // dog-anim: 0-3 chạy, 4 đứng, 5 sủa, 6 ngồi (thiếu sheet thì dùng ảnh tĩnh)
            dogFrames = Art.Has("anim/dog-anim/sheet") ? Art.Sheet("anim/dog-anim/sheet", 11, 22, 5, 11) : new[] { Art.Spr("people/dog", Art.Center) };
            if (RealTime.On && Art.Has("anim/cho/f8")) { cho = new Sprite[9]; for (int i = 0; i < 9; i++) cho[i] = Art.Spr("anim/cho/f" + i, Art.Bottom); } // 0-1 chạy ngang, 2-3 chạy xuống, 4-5 chạy lên, 6 đứng, 7 sủa, 8 ngồi
            var dogSpr = cho != null ? cho[8] : dogFrames[0];
            int n = 0;
            foreach (var b in w.blocks)
            {
                if (!b.Normal || n >= 4 || w.R() < .4f) continue;
                n++;
                float hx = (b.ox + 9) * World.T, hy = (b.oy + 9) * World.T;
                var d = new Dog { hx = hx, hy = hy, x = hx, y = hy };
                d.sr = Art.SR("dog", dogSpr, hx, hy, 0, root);
                dogs.Add(d);
            }
        }

        static Vector2 RingPos(Ped p, out float a)
        {
            float x0 = (p.b.ox + .5f) * World.T, y0 = (p.b.oy + .5f) * World.T;
            float s = ((p.s % PER) + PER) % PER;
            Vector2 v;
            if (s < SIDE) { v = new Vector2(x0 + s, y0); a = 0; }
            else if (s < SIDE * 2) { v = new Vector2(x0 + SIDE, y0 + s - SIDE); a = Mathf.PI / 2; }
            else if (s < SIDE * 3) { v = new Vector2(x0 + SIDE - (s - SIDE * 2), y0 + SIDE); a = Mathf.PI; }
            else { v = new Vector2(x0, y0 + SIDE - (s - SIDE * 3)); a = -Mathf.PI / 2; }
            if (p.vs < 0) a += Mathf.PI;
            return v;
        }

        public void Update(float dt)
        {
            var g = Game.I;
            var P = g.P;
            foreach (var p in peds)
            {
                p.pos = RingPos(p, out p.a);
                if (p.down > 0) { p.down -= dt; continue; }
                if (p.b.park && p.b.trees.Count > 0 && (p.free || (g.weather.Raining && !p.hat && !p.umb)))
                {
                    ParkShelter(p, g.weather.Raining && !p.hat && !p.umb, dt);
                    p.animT += dt;
                    p.cd -= dt;
                    continue;
                }
                bool hide = g.weather.Raining && !p.hat && !p.umb;
                if (hide)
                {
                    if (float.IsNaN(p.home)) p.home = Shelter(p);
                    float diff = Mathf.Repeat(p.home - p.s + PER / 2, PER) - PER / 2; // đường ngắn nhất quanh vòng
                    if (Mathf.Abs(diff) > .5f)
                    {
                        p.vs = Mathf.Sign(diff) * 48; // chạy vội
                        p.s += Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), 48 * dt);
                        p.sheltered = false;
                    }
                    else p.sheltered = true;
                }
                else
                {
                    p.home = float.NaN; p.sheltered = false; p.vs = p.spd;
                    if (p.fleeT > 0) { p.fleeT -= dt; p.vs = p.fleeDir * 62; }
                    p.s += p.vs * dt;
                }
                p.animT += dt;
                p.cd -= dt;
                if (p.cd <= 0 && Mathf.Abs(P.sp) > 20 && !P.Crashing && Vector2.Distance(new Vector2(P.x, P.y), p.pos) < 10)
                {
                    p.down = 2.5f; p.cd = 4;
                    P.sp *= .4f;
                    int paid = Debt.Charge(g, 50000);
                    g.dayS.fines += paid;
                    g.rep = Mathf.Clamp(g.rep - (paid < 50000 ? 8 : 4), 0, 100);
                    g.orders.Damage("crash", 8);
                    g.ui.Toast(Lang.T("Tông trúng người đi bộ! ") + (paid > 0 ? Lang.T("Đưa ") + Data.K(paid) + Lang.T(" tiền thuốc.") : Lang.T("Hết tiền đền, cả xóm nhìn theo.")));
                }
            }
            dogCalm -= dt;
            foreach (var d in dogs)
            {
                d.cd -= dt; d.t -= dt;
                float dp = Mathf.Sqrt((P.x - d.x) * (P.x - d.x) + (P.y - d.y) * (P.y - d.y));
                d.animT += dt;
                d.barkT -= dt;
                float ox = d.x, oy = d.y;
                if (d.st == 1 && dogCalm > 0) { d.st = 2; d.t = 6; } // con kia vừa cắn rồi, cả đàn thôi
                if (d.st == 0 && dp < 75 && d.t <= 0 && dogCalm <= 0) { d.st = 1; d.t = 4; d.barkT = .4f; if (cho != null) d.a = Mathf.Atan2(P.y - d.y, P.x - d.x); var dd = d; g.ui.Say(() => new Vector2(dd.x, dd.y - 14), Lang.T("Gâu gâu!")); }
                if (d.st == 1 && d.barkT <= 0)
                {
                    d.a = Mathf.Atan2(P.y - d.y, P.x - d.x);
                    TryMove(d, Mathf.Cos(d.a) * 85 * dt, Mathf.Sin(d.a) * 85 * dt);
                    if (dp < 10 && d.cd <= 0)
                    {
                        d.cd = 2; P.sp *= .75f; d.st = 2; d.t = 20; dogCalm = 25; // cắn một cái là thôi, cả đàn nghỉ một lát
                        g.orders.Damage("bump", 6);
                        g.ui.Toast(Lang.T("Chó cắn ống quần!"));
                    }
                    if (d.st == 1 && d.t <= 0) { d.st = 2; d.t = 6; }
                }
                if (d.st == 2)
                {
                    d.a = Mathf.Atan2(d.hy - d.y, d.hx - d.x);
                    if (Mathf.Abs(d.hx - d.x) + Mathf.Abs(d.hy - d.y) > 3) TryMove(d, Mathf.Cos(d.a) * 50 * dt, Mathf.Sin(d.a) * 50 * dt);
                    if (d.t <= 0) d.st = 0;
                }
                d.moving = Mathf.Abs(d.x - ox) + Mathf.Abs(d.y - oy) > .01f;
            }
        }

        float dogCalm;
        // Công viên: chạy thẳng qua cỏ tới gốc cây gần nhất, đứng cạnh thân cây; tạnh mưa thì đi về chỗ cũ trên vòng.
        static void ParkShelter(Ped p, bool hide, float dt)
        {
            var ring = p.pos; // RingPos vừa tính
            if (!p.free)
            {
                p.free = true; p.fpos = ring;
                float bd = float.MaxValue;
                foreach (var t in p.b.trees)
                {
                    float d = Vector2.Distance(t, ring);
                    if (d < bd) { bd = d; p.tree = t; }
                }
                p.tree += new Vector2((p.GetHashCode() % 2 == 0 ? -5 : 5), 3); // đứng cạnh thân cây, hơi nhô ra trước
            }
            var target = hide ? p.tree : ring;
            var dv = target - p.fpos;
            float dist = dv.magnitude, v = hide ? 48 : 26;
            if (dist > .5f)
            {
                p.fpos += dv / dist * Mathf.Min(dist, v * dt);
                p.a = Mathf.Atan2(dv.y, dv.x);
                p.vs = v; p.sheltered = false;
            }
            else if (hide) p.sheltered = true;
            else { p.free = false; p.sheltered = false; p.vs = p.spd; } // về tới vòng: đi tiếp như thường
            p.pos = p.fpos;
        }

        // Chỗ trú: mái hiên dãy nhà phía nam của khối (cạnh thứ 3 của vòng đi), chọn chỗ gần nhất, lệch vài px cho khỏi chồng lên nhau.
        static float Shelter(Ped p)
        {
            float best = 0, bd = float.MaxValue;
            for (int k = 0; k < 6; k++)
            {
                float s = SIDE * 2 + SIDE * (k + .5f) / 6;
                float d = Mathf.Abs(Mathf.Repeat(s - p.s + PER / 2, PER) - PER / 2);
                if (d < bd) { bd = d; best = s; }
            }
            return best + (p.GetHashCode() % 7) - 3;
        }

        // Chó không chạy xuyên tường.
        // chụp thử (Shot.cs: cho-pho): xếp mỗi dáng một con quanh chỗ x, y
        internal void TestDogs(float x, float y)
        {
            foreach (var (dx, dy, st, sua) in new[] { (-62, -36, 0, 0), (62, -36, 0, 0), (-34, -40, 1, 99), (36, -40, 1, 99), (-190, 8, 1, 0), (190, 4, 1, 0), (4, -170, 1, 0), (-4, 180, 1, 0) })
                dogs.Add(new Dog { x = x + dx, y = y + dy, hx = x + dx, hy = y + dy, st = st, t = 99, barkT = sua, a = Mathf.Atan2(-dy, -dx), sr = Art.SR("dog", dogs[0].sr.sprite, x + dx, y + dy, 0, dogs[0].sr.transform.parent) });
        }

        static void TryMove(Dog d, float dx, float dy)
        {
            var w = Game.I.world;
            if (!World.Solid(w.TileAt(d.x + dx, d.y))) d.x += dx;
            if (!World.Solid(w.TileAt(d.x, d.y + dy))) d.y += dy;
        }

        public void Sync()
        {
            foreach (var p in peds)
            {
                if (p.pos == Vector2.zero) p.pos = RingPos(p, out p.a);
                p.sr.transform.localPosition = Art.W(p.pos.x, p.pos.y);
                float cx = Mathf.Cos(p.a), cy = Mathf.Sin(p.a);
                bool side = Mathf.Abs(cx) > Mathf.Abs(cy);
                var fr = side ? p.look.side : cy > 0 ? p.look.down : p.look.up;
                if (p.down > 0)
                {
                    // bị tông: nằm ra đường, nhấp nháy rồi đứng dậy
                    p.sr.sprite = fr[1];
                    p.sr.flipX = false;
                    p.sr.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    p.sr.enabled = p.down > 1f || ((int)(p.down * 8)) % 2 == 0;
                }
                else
                {
                    p.sr.enabled = true;
                    if (p.sheltered) { p.sr.sprite = p.look.idleDown != null ? p.look.idleDown[Art.IdleF(6, p.animT * 6)] : p.look.down[0]; p.sr.flipX = false; } // đứng dưới hiên, quay mặt ra đường
                    else
                    {
                        float rate = Mathf.Abs(p.vs) > 40 ? 10 : 6;
                        p.sr.sprite = fr[(int)(p.animT * rate) % fr.Length];
                        p.sr.flipX = side && cx < 0;
                    }
                    p.sr.transform.localRotation = Quaternion.identity;
                }
                p.sr.sortingOrder = Art.Sort(p.pos.y);
                if (p.usr != null)
                {
                    bool on = Game.I.weather.Raining && p.down <= 0;
                    p.usr.enabled = on;
                    if (on)
                    {
                        p.usr.transform.localPosition = Art.W(p.pos.x, p.pos.y - p.fh + 6);
                        p.usr.sortingOrder = p.sr.sortingOrder + 1;
                    }
                }
            }
            foreach (var d in dogs)
            {
                if (cho != null)
                {
                    float dx = Mathf.Cos(d.a), dy = Mathf.Sin(d.a); int k = (int)(d.animT * 9) % 2;
                    d.sr.sprite = cho[d.barkT > 0 ? 7 : !d.moving ? d.st == 0 ? 8 : 6 : Mathf.Abs(dx) > .6f ? k : dy > 0 ? 2 + k : 4 + k];
                    if (Mathf.Abs(dx) > .2f) d.sr.flipX = dx < 0; // hình quay phải; đi gần như thẳng đứng thì giữ phía cũ cho khỏi giật
                    d.sr.transform.localPosition = Art.W(d.x, d.y + 5); d.sr.sortingOrder = Art.Sort(d.y + 5);
                    continue;
                }
                if (dogFrames.Length >= 7)
                    d.sr.sprite = d.barkT > 0 ? dogFrames[5] : d.moving ? dogFrames[(int)(d.animT * 10) % 4] : d.st == 0 ? dogFrames[6] : dogFrames[4];
                d.sr.transform.localPosition = Art.W(d.x, d.y);
                d.sr.transform.localRotation = Art.Rot(d.a);
                d.sr.sortingOrder = Art.Sort(d.y);
            }
        }
    }
}
