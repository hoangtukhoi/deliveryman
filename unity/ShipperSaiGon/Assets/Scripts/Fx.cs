// Hiệu ứng chạy một lần rồi tự xoá: khói xe, vệt phanh, nước bắn, va chạm, đổ hàng, giao xong.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class FxDef
    {
        public Sprite[] frames;
        public float fps;
        public bool ground; // vẽ dưới xe (vệt phanh)
    }

    public class Fx
    {
        class Live
        {
            public SpriteRenderer sr;
            public FxDef def;
            public float t, vy;
        }

        readonly Transform root;
        readonly List<Live> live = new List<Live>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        public readonly FxDef Exhaust, Skid, Splash, Impact, Spill, Delivered;

        public Fx(Transform parent)
        {
            root = new GameObject("Fx").transform;
            root.SetParent(parent, false);
            Exhaust = Def("fx-exhaust", 16, 16, 8, 8, 8);
            Skid = Def("fx-skid", 32, 20, 16, 14, 8);
            Skid.ground = true;
            Splash = Def("fx-splash", 24, 24, 12, 12, 12);
            Impact = Def("fx-impact", 24, 24, 12, 12, 12);
            Spill = Def("fx-spill", 20, 20, 10, 10, 8);
            Delivered = Def("fx-delivered", 24, 32, 12, 24, 10);
        }

        static FxDef Def(string name, int fw, int fh, int ax, int ay, float fps) =>
            new FxDef { frames = Art.Sheet("fx/" + name + "/sheet", fw, fh, ax, ay), fps = fps };

        // a = góc xoay (radian theo hướng xe), NaN = không xoay
        public void Spawn(FxDef d, float x, float y, float a = float.NaN, float rise = 0f)
        {
            var sr = pool.Count > 0 ? pool.Pop() : Art.SR("fx", null, 0, 0, 0, root);
            sr.gameObject.SetActive(true);
            sr.transform.localPosition = Art.W(x, y);
            sr.transform.localRotation = float.IsNaN(a) ? Quaternion.identity : Art.Rot(a);
            sr.sprite = d.frames[0];
            sr.sortingOrder = d.ground ? -29000 : Art.Sort(y) + 40;
            live.Add(new Live { sr = sr, def = d, vy = rise });
        }

        public void Update(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                l.t += dt;
                int f = (int)(l.t * l.def.fps);
                if (f >= l.def.frames.Length)
                {
                    l.sr.gameObject.SetActive(false);
                    pool.Push(l.sr);
                    live.RemoveAt(i);
                    continue;
                }
                l.sr.sprite = l.def.frames[f];
                if (l.vy != 0f) l.sr.transform.localPosition += new Vector3(0f, l.vy * dt, 0f);
            }
        }
    }
}
