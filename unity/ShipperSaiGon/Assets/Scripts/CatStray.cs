// Bản 2.1 (bản giờ thật): mèo bị bỏ đói thì bỏ đi thành mèo hoang, phải đi tìm về. Luật do user chốt 27/12:
// 2 NGÀY TRONG GAME không cho ăn là đi. Ngày nào tắt game suốt (hoặc chỉ mở vô ngó dưới 5 phút) thì Dì Nga cho ăn giùm, không tính:
// 1 ngày phố chỉ 5h40 thật, tính luôn thì ngủ một đêm dậy là mất mèo. Muốn tính cả lúc tắt game thì đổi COUNT_AWAY = true.
//   Bữa đầu quên: Dì Nga nhắn. Tối hôm sau còn quên thì nhắn thêm một lần. Sang ngày nữa: mèo đi. Mấy con đi cùng ngày thì kéo nhau về cùng một khu, đi kiếm một chuyến là gặp.
//   Đi tìm: con đi lạc vẫn đeo vòng cổ, tới gần chừng một màn hình là nghe tiếng kêu, bong bóng hiện ở mép màn phía nó. Cho ăn một bữa là nó theo về liền. Không mất hẳn con nào.
// Lưu trong Life: "catsec" đã chơi mấy giây trong ngày phố này, "catmiss:<mã>" bỏ mấy bữa, "catlost:<mã>" ngày nó đi (0 = không lạc), "catmap:<mã>" map nó đang ở, "cat_found" đã tìm về mấy lần.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class CatStray
    {
        // --- chỉnh ở đây ---
        public const int LEAVE = 2;           // bỏ đói mấy ngày phố thì đi
        public const bool COUNT_AWAY = false; // true: tính luôn ngày tắt game
        public const int MIN_PLAY = 300;      // chơi trong ngày phố đó ít nhất bấy nhiêu giây mới tính là có ở nhà
        public const float HEAR = 470;        // cách bao xa (px, cộng hai chiều) thì nghe tiếng kêu; màn hình rộng 640

        static float acc;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => acc = 0;

        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial;
        public static bool Lost(CatDef c) => Life.N("catlost:" + c.id) > 0;
        public static int MapOf(CatDef c) => Life.N("catmap:" + c.id, Maps.homeMap);
        public static List<CatDef> All() { var l = new List<CatDef>(); if (RealTime.On) foreach (var c in Cats.All) if (Lost(c)) l.Add(c); return l; }
        /// <summary>bữa trước đã nhịn rồi, nay chưa ăn: để qua ngày nữa là đi</summary>
        public static bool Risk(string id) => RealTime.On && CatBowl.Hungry(id) && Life.N("catmiss:" + id) >= LEAVE - 1;

        static string Names(List<CatDef> l) { string s = ""; foreach (var c in l) s += (s == "" ? "" : ", ") + c.name; return s; }

        // mỗi khung hình khi phố đang chạy (ngoài đường lẫn trong phòng)
        public static void Tick(Game g, float dt)
        {
            if (!On(g)) return;
            acc += dt;
            if (acc < 5) return;
            Life.Add("catsec", (int)acc); acc -= (int)acc;
            if (g.Hour < 19 || Life.Today("catcall") || g.ui.modal != null || g.ui.minigame != null) return;
            var l = new List<CatDef>(); foreach (var c in Cats.All) if (Cats.Home(c) && Risk(c.id)) l.Add(c);
            if (l.Count == 0) return;
            Life.Mark("catcall");
            g.ui.Notify(l.Count == 1 ? string.Format(Lang.T("Tối rồi mà con {0} chưa có gì ăn đó con. Để tới mai là nó bỏ đi à."), l[0].name)
                : string.Format(Lang.T("Tối rồi mà tụi {0} chưa có gì ăn đó con. Để tới mai là tụi nó bỏ đi à."), Names(l)), Lang.T("Dì Nga"));
        }

        /// <summary>phố vừa sang ngày khác (đang chơi, hoặc mở lại game): xét ngày cũ. Trả về mấy con vừa bỏ đi</summary>
        public static List<CatDef> DayOver(Game g, int old, int now)
        {
            var gone = new List<CatDef>();
            if (!On(g)) return gone;
            if (Cats.Adopted == Cats.All.Length) Life.Set("cat_all", 1); // bản lưu cũ đủ 10 con là đã lãnh thưởng rồi
            int sec = Life.N("catsec"); Life.Set("catsec", 0);
            if (!COUNT_AWAY && sec < MIN_PLAY) return gone;
            var skip = new List<CatDef>();
            foreach (var c in Cats.All)
            {
                if (!Cats.Home(c)) continue;
                int ate = Life.N("d:catate:" + c.id, old);
                if (!Life.Has("d:catate:" + c.id)) Life.Set("d:catate:" + c.id, old); // chưa từng ghi bữa nào (bản lưu cũ): coi như bữa cũ có ăn
                int miss = COUNT_AWAY ? now - 1 - ate : ate == old ? 0 : Life.N("catmiss:" + c.id) + 1;
                Life.Set("catmiss:" + c.id, miss);
                if (miss >= LEAVE) gone.Add(c); else if (miss > 0) skip.Add(c);
            }
            if (gone.Count > 0) Leave(g, gone, now);
            if (skip.Count > 0)
                g.ui.Notify(skip.Count == 1 ? string.Format(Lang.T("Bữa trước con quên cho con {0} ăn rồi. Nay mà quên nữa là nó bỏ đi đó nghen."), skip[0].name)
                    : string.Format(Lang.T("Bữa trước con quên cho tụi {0} ăn rồi. Nay mà quên nữa là tụi nó bỏ đi đó nghen."), Names(skip)), Lang.T("Dì Nga"));
            return gone;
        }

        static int PickMap()
        {
            var l = new List<int>();
            for (int i = 0; i < Maps.All.Length; i++) if (Maps.Open(i) && Array.Exists(Cats.All, c => c.map == Maps.All[i].id)) l.Add(i);
            return l.Count > 0 ? l[UnityEngine.Random.Range(0, l.Count)] : Maps.homeMap;
        }

        public static void Leave(Game g, List<CatDef> l, int day, int map = -1)
        {
            if (map < 0) map = PickMap();
            foreach (var c in l)
            {
                Town.furn.Remove("meo-" + c.id);
                Life.Set("catlost:" + c.id, Mathf.Max(1, day)); Life.Set("catmap:" + c.id, map); Life.Set("catmiss:" + c.id, 0);
            }
            RoomCats.Drop();
            g.ui.Notify(l.Count == 1 ? string.Format(Lang.T("Con ơi, con {0} nhịn hai bữa nên bỏ đi rồi. Có người thấy nó bên {1} đó. Con đi kiếm nó về đi, nhớ đem theo đồ ăn nghen."), l[0].name, Maps.All[map].name)
                : string.Format(Lang.T("Con ơi, tụi {0} nhịn hai bữa nên kéo nhau đi rồi. Có người thấy tụi nó bên {1} đó. Con đi kiếm tụi nó về đi, nhớ đem theo đồ ăn nghen."), Names(l), Maps.All[map].name), Lang.T("Dì Nga"));
            Sfx.Play("lose", .5f);
        }

        /// <summary>chỗ hiện bong bóng tiếng kêu: đầu con mèo, ở ngoài màn thì kéo vô mép màn phía nó</summary>
        public static Vector2 Ear(Game g, Vector2 cat)
        {
            var v = g.View; bool cards = g.ui.phoneOpen;
            return new Vector2(Mathf.Clamp(cat.x, v.x + 40, v.xMax - (cat.y - v.y < 150 || cards ? 210 : 40)), Mathf.Clamp(cat.y - 24, v.y + (cat.x - v.x < 180 ? 130 : 40), v.yMax - 24));
        }

        // ---------- gặp lại con đi lạc ----------
        public static void Meet(Game g, CatDef c)
        {
            var ch = new List<(string, Action)>();
            Cats.FeedChoices(ch, i => { if (Bag.n[i] <= 0) return; Bag.n[i]--; Back(g, c, Bag.Defs[i].id); });
            bool food = ch.Count > 0;
            ch.Add((Lang.T("Gọi tên nó"), () => { Sfx.Play("meo", .6f); Life.Say(g, c.name, "shipper", "", c.name + Lang.T(" Nó vểnh tai, bước lại hai bước rồi ngồi xuống. Nó ngó cái túi của bạn.")); }));
            ch.Add((Lang.T("Đi tiếp"), null));
            Life.Ask(g, c.name, "shipper", new[] { ("", (Collar.Of(c.id) > 0 ? string.Format(Lang.T("Đúng là {0} nhà mình rồi, cái vòng {1} còn nguyên trên cổ. Nó ốm đi thấy rõ, lông dính đầy bụi."), c.name, Collar.Name(Collar.Of(c.id))) : string.Format(Lang.T("Đúng là {0} nhà mình rồi, cái vòng cổ còn nguyên. Nó ốm đi thấy rõ, lông dính đầy bụi."), c.name))
                + (food ? "" : Lang.T(" (Trong túi không có gì cho mèo ăn. Hạt với pate bán ở Tạp hóa Bảy.)"))) }, ch.ToArray());
        }

        static void Back(Game g, CatDef c, string food)
        {
            Life.Set("catlost:" + c.id, 0); Life.Set("catmiss:" + c.id, 0);
            Town.furn.Add("meo-" + c.id);
            CatBowl.Ate(c.id, food);
            Life.Add("cat_found");
            Cats.TakeOff(c);
            CatPet.Take(c);
            Needs.Buff("vui"); Life.Soul(g, 2); Sfx.Play("meo", .7f);
            Cats.AllHome(g);
            int left = 0; foreach (var o in All()) if (MapOf(o) == Maps.cur) left++;
            Life.Say(g, c.name, "shipper", "", string.Format(Lang.T("{0} ăn một hơi sạch trơn, rồi dụi đầu vô chân bạn. Đeo dây vô, dắt nó về nhà thôi."), c.name)
                + (left > 0 ? string.Format(Lang.T(" Quanh đây còn {0} con nữa."), left) : ""));
        }
    }
}
