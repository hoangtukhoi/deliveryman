// Bản 1.8 (bàn với Gemini + ChatGPT 2026-12-20: "Hẻm Rối: đồ trôi khi ngập"): đường ngập sâu thì có đồ trôi lềnh bềnh.
//   Mực nước trên nửa thì mỗi lúc có tối đa 3 món trôi trong các vùng ngập; chạy xe đi qua sát là vớt luôn, không cần dừng.
//   Ve chai (chai, lon) hay gặp, dây đồng ít hơn, thỉnh thoảng vớt được chiếc dép lạc (chỉ để cười). Đem ra vựa Ba Đồng bán.
//   Mỗi ngày vớt tối đa 10 món để không thành chỗ cày. Hình có sẵn: props/river/loot-*.png, props/mini/sandals.png.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class FloodJunk
    {
        const int MAX = 3, PER_DAY = 10;
        class Bit { public string kind, art; public Vector2 pos, drift; public float t; public SpriteRenderer sr; }
        static readonly List<Bit> bits = new List<Bit>();
        static Transform root;
        static float spawnT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bits.Clear(); root = null; spawnT = 0; }

        public static void Build(Transform parent)
        {
            bits.Clear();
            root = new GameObject("FloodJunk").transform;
            root.SetParent(parent, false);
        }

        public static void Update(Game g, float dt)
        {
            var f = g.flood;
            if (root == null || f == null) return;
            bool on = f.level > .5f && f.zones.Count > 0 && !g.challenge && !Race.On;
            if (!on)
            {
                if (bits.Count > 0) { foreach (var b in bits) if (b.sr != null) Object.Destroy(b.sr.gameObject); bits.Clear(); }
                return;
            }
            if (bits.Count < MAX && Life.N("fj:" + g.day) < PER_DAY && (spawnT -= dt) <= 0)
            {
                spawnT = 4 + Random.value * 4;
                var z = f.zones[Random.Range(0, f.zones.Count)];
                var p = new Vector2(z.x + z.width * (.25f + Random.value * .5f), z.y + z.height * (.25f + Random.value * .5f));
                float r = Random.value;
                string kind = r < .6f ? "ve-chai" : r < .85f ? "lon" : r < .93f ? "day-dong" : "dep";
                string art = kind == "dep" ? RealTime.On && Art.Has("props/hap/dep") ? "props/hap/dep" : "props/mini/sandals" : kind == "lon" ? "props/river/loot-lon" : "props/river/loot-" + kind;
                if (Art.Has(art))
                {
                    var sr = Art.SR("Junk", Art.Spr(art, Art.Center), p.x, p.y, -29980, root);
                    var d = z.width > z.height ? new Vector2(Random.value < .5f ? -6 : 6, 0) : new Vector2(0, Random.value < .5f ? -6 : 6);
                    bits.Add(new Bit { kind = kind, art = art, pos = p, drift = d, t = Random.value * 6, sr = sr });
                }
            }
            var P = g.P;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.t += dt;
                b.pos += b.drift * dt;
                if (f.Depth(b.pos.x, b.pos.y) < .15f) b.drift = -b.drift; // trôi tới mép nước thì dội lại
                float bob = Mathf.Sin(b.t * 2.2f) * 1.5f;
                b.sr.transform.localPosition = Art.W(b.pos.x, b.pos.y + bob);
                b.sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(b.t * 1.3f) * 12);
                if (g.home == null && (new Vector2(P.x, P.y) - b.pos).sqrMagnitude < 16 * 16) { Pick(g, b); Object.Destroy(b.sr.gameObject); bits.RemoveAt(i); }
            }
        }

        public static void Test(Game g) { for (int k = 0; k < MAX; k++) { spawnT = 0; Update(g, 0); } } // Shot

        static void Pick(Game g, Bit b)
        {
            Life.Add("fj:" + g.day);
            Life.Add("floodjunk");
            if (b.kind == "dep")
            {
                Sfx.Play("splash", .5f);
                g.ui.Say(() => new Vector2(g.P.x, g.P.y - 30), Lang.T("Vớt được chiếc dép tổ ong lạc bầy. Chiếc kia đâu rồi?"));
                return;
            }
            string id = b.kind == "day-dong" ? "day-dong" : "ve-chai";
            int bi = Bag.Find(id);
            string err = bi >= 0 ? Bag.Put(g, bi, 1) : "?";
            if (err != null) { g.ui.Toast(err); return; }
            Sfx.Play("pick");
            g.ui.Float(g.P.x, g.P.y - 26, "+1 " + Bag.Defs[bi].name.ToLower(), Pal.WallYLight);
        }
    }
}
