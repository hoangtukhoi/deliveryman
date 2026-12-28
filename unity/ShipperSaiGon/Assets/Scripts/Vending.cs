// Bản 1.8 (bàn với Gemini + ChatGPT 2026-12-20, "mỗi map một nét riêng": Sao Mai có máy bán nước tự động).
//   Máy đứng bên phải cầu thang xuống ga tàu điện Sao Mai. 12k một lon, ra ngẫu nhiên 1 trong 8 vị: +4 sức khỏe, +2 no.
//   1/8 lần trúng thêm 1 lon (đèn máy nháy). Thử đủ 8 vị thì có tin nhắn vui, không thưởng to, không ép.
//   Hình: LimeZu bộ Subway and Train Station (art/src/make_lz_vending_v18.py). Đếm trong Life: "vend:<i>", "vend".
using UnityEngine;

namespace Shipper
{
    public static class Vending
    {
        public const int PRICE = 12000;
        static Vector2? at;
        static float st0; // đáy tòa ga
        static SpriteRenderer sr;
        static float flash;

        public static string Drink(int i) => i switch
        {
            0 => Lang.T("Trà chanh mát lạnh"), 1 => Lang.T("Nước sâm lon"), 2 => Lang.T("Cà phê sữa lon"), 3 => Lang.T("Sữa đậu nành"),
            4 => Lang.T("Nước cam ép"), 5 => Lang.T("Soda chanh dây"), 6 => Lang.T("Nước dừa hộp"), _ => Lang.T("Trà bí đao"),
        };
        const int N = 8;

        public static void Build(World w)
        {
            at = null; sr = null;
            if (Game.I == null || Game.I.challenge || !w.named.TryGetValue("ga_sao_mai", out var st) || !Art.Has("props/vending-left")) return;
            var p = new Vector2(st.door.x + 36, st.bottom - 2); // đứng dưới đất bên phải cầu thang xuống ga
            sr = Art.SR("Vending", Art.Spr("props/vending-left", Art.Bottom), p.x, p.y, Art.Sort(st.bottom + 1), w.root);
            w.solids.Add(new Rect(p.x - 8, p.y - 12, 16, 10));
            at = p; st0 = st.bottom;
        }

        public static void AddStop()
        {
            if (at == null) return;
            var p = at.Value;
            Food.stops.Add(new Stop { kind = "vend", name = Lang.T("Máy bán nước"), pos = new Vector2(p.x, st0 + 8), labelY = p.y - 60 });
        }

        public static void Update(float dt)
        {
            if (sr == null) return;
            if (flash > 0) { flash -= dt; float k = Mathf.Repeat(flash * 8, 1) < .5f ? 1.35f : 1f; sr.color = new Color(k, k, k * .8f, 1); }
            else sr.color = Color.white;
        }

        public static void Buy(Game g)
        {
            if (!Life.Spend(g, PRICE)) return;
            int i = Random.Range(0, N);
            bool first = Life.N("vend:" + i) == 0;
            Life.Add("vend:" + i); Life.Add("vend");
            Needs.Heal(4); Needs.full = Mathf.Min(100, Needs.full + 2);
            Sfx.Play("pick");
            string msg = Lang.T("Cạch! Ra lon ") + Drink(i) + ".";
            if (Random.value < 1f / 8)
            {
                int j = Random.Range(0, N);
                Life.Add("vend:" + j); Life.Add("vend");
                Needs.Heal(4); Needs.full = Mathf.Min(100, Needs.full + 2);
                flash = 1.6f; Sfx.Play("win", .7f);
                msg += " " + Lang.T("Đèn nháy liên tục: trúng thêm 1 lon ") + Drink(j) + "!";
                first |= Life.N("vend:" + j) == 1 && j != i;
            }
            g.ui.Toast(msg);
            if (first)
            {
                int n = 0; for (int k = 0; k < N; k++) if (Life.N("vend:" + k) > 0) n++;
                if (n == N) g.ui.Notify(Lang.T("Bạn đã thử đủ 8 vị ở máy bán nước ga Sao Mai. Vị nào ngon nhất?"), Lang.T("Trang Góc Phố"));
            }
        }
    }
}
