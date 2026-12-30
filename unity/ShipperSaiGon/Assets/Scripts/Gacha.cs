// Bản 1.8 (Gemini + ChatGPT gợi ý 2026-12-20, user duyệt "vẽ máy gacha, style giống LimeZu"): máy trứng nhựa ở ga Sao Mai.
//   Máy đứng bên trái cầu thang xuống ga (máy bán nước ở cánh phải). 20k một lượt, tối đa 3 lượt/ngày (không thành chỗ đốt tiền).
//   Ra 1 trong 12 món đồ chơi; món mới thì đèn bảng hiệu nháy và báo vào điện thoại. Đủ 12 món: +100k, không buff.
//   Xem bộ sưu tập: điện thoại > Album > Trứng nhựa ga Sao Mai.
//   Hình: máy TỰ VẼ theo style LimeZu (art/src/draw_gacha_v18.py); 12 món CẮT TỪ LimeZu Interiors (art/src/make_lz_gacha_prizes_v18.py).
//   Đếm trong Life: "gc:<id>" số lần ra, "gacha" tổng lượt, "gcd:<ngày>" lượt hôm nay.
using UnityEngine;

namespace Shipper
{
    public static class Gacha
    {
        public const int PRICE = 20000, PER_DAY = 3, BONUS = 100000;
        public class Kind { public string id, name; public int w; }
        public static Kind[] Kinds => _K.V;
        static readonly Tr<Kind[]> _K = new Tr<Kind[]>(() => new[]
        {
            new Kind { id = "bear", name = Lang.T("Gấu nâu"), w = 10 },
            new Kind { id = "bear_pink", name = Lang.T("Gấu khăn hồng"), w = 8 },
            new Kind { id = "bear_red", name = Lang.T("Gấu khăn đỏ"), w = 8 },
            new Kind { id = "wbear", name = Lang.T("Gấu trắng"), w = 10 },
            new Kind { id = "wbear_pink", name = Lang.T("Gấu trắng khăn hồng"), w = 6 },
            new Kind { id = "wbear_green", name = Lang.T("Gấu trắng khăn xanh"), w = 6 },
            new Kind { id = "car_blue", name = Lang.T("Xe xanh mini"), w = 10 },
            new Kind { id = "car_red", name = Lang.T("Xe đỏ mini"), w = 10 },
            new Kind { id = "globe", name = Lang.T("Banh địa cầu"), w = 8 },
            new Kind { id = "ball", name = Lang.T("Banh tưng"), w = 10 },
            new Kind { id = "cup", name = Lang.T("Cúp vàng tí hon"), w = 2 },
            new Kind { id = "statue", name = Lang.T("Tượng gỗ nhỏ"), w = 2 },
        });

        static Vector2? at;
        static float st0;
        static SpriteRenderer sr;
        static Sprite normal, lit;
        static float flash;

        public static int Count { get { int n = 0; foreach (var k in Kinds) if (Life.N("gc:" + k.id) > 0) n++; return n; } }

        public static void Build(World w)
        {
            at = null; sr = null;
            if (Game.I == null || Game.I.challenge || !w.named.TryGetValue("ga_sao_mai", out var st) || !Art.Has("props/gacha")) return;
            var p = new Vector2(st.door.x - 36, st.bottom - 2); // đứng dưới đất bên trái cầu thang xuống ga, đối xứng máy bán nước
            normal = Art.Spr("props/gacha", Art.Bottom);
            lit = Art.Has("props/gacha-lit") ? Art.Spr("props/gacha-lit", Art.Bottom) : normal;
            sr = Art.SR("Gacha", normal, p.x, p.y, Art.Sort(st.bottom + 1), w.root);
            w.solids.Add(new Rect(p.x - 9, p.y - 12, 18, 10));
            at = p; st0 = st.bottom;
        }

        public static void AddStop()
        {
            if (at == null) return;
            var p = at.Value;
            Food.stops.Add(new Stop { kind = "gacha", name = Lang.T("Máy trứng nhựa"), pos = new Vector2(p.x, st0 + 8), labelY = p.y - 40 });
        }

        static string DayKey => "gcd:" + Game.I.day;
        public static string Verb => Life.N(DayKey) >= PER_DAY ? Lang.T("Xem máy") : Lang.T("Quay 20k");

        public static void Update(float dt)
        {
            if (sr == null) return;
            if (flash > 0) { flash -= dt; sr.sprite = Mathf.Repeat(flash * 6, 1) < .5f ? lit : normal; }
            else if (sr.sprite != normal) sr.sprite = normal;
        }

        public static void Use(Game g)
        {
            if (Life.N(DayKey) >= PER_DAY)
            {
                g.ui.Toast(Lang.T("Hôm nay quay đủ 3 lượt rồi. Mai máy có trứng mới.") + " (" + Count + "/" + Kinds.Length + ")");
                return;
            }
            if (!Life.Spend(g, PRICE)) return;
            Life.Add(DayKey); Life.Add("gacha");
            int total = 0; foreach (var k in Kinds) total += k.w;
            int roll = Random.Range(0, total);
            Kind got = Kinds[0];
            foreach (var k in Kinds) { if (roll < k.w) { got = k; break; } roll -= k.w; }
            bool fresh = Life.N("gc:" + got.id) == 0;
            Life.Add("gc:" + got.id);
            Sfx.Play("pick");
            if (fresh)
            {
                flash = 1.4f; Sfx.Play("win", .6f);
                g.ui.Toast(Lang.T("Cạch cạch... Trứng mới: ") + got.name + "! (" + Count + "/" + Kinds.Length + ")");
                if (Count == Kinds.Length)
                {
                    Life.Pay(g, BONUS);
                    g.ui.Notify(Lang.T("Đủ bộ 12 món trứng nhựa ga Sao Mai! Chủ máy gửi lời khen và 100k."), Lang.T("Máy trứng nhựa"));
                }
                else g.ui.Notify(Lang.T("Trứng nhựa mới: ") + got.name + " (" + Count + "/" + Kinds.Length + Lang.T("). Xem ở Album > Trứng nhựa."), Lang.T("Máy trứng nhựa"));
            }
            else g.ui.Toast(Lang.T("Cạch cạch... Lại ") + got.name + Lang.T(" rồi. Lượt sau chắc khác!") + " (" + Count + "/" + Kinds.Length + ")");
        }

        public static void Open(Game g) { Sfx.Play("select"); g.ui.minigame = new GachaBookScreen(g); }
    }

    public class GachaBookScreen : IMinigame
    {
        readonly Game g;
        int frames;
        static readonly Color32 Card = new Color32(255, 238, 212, 255), Dim = new Color32(58, 58, 80, 255), Glass = new Color32(196, 226, 242, 255);
        public GachaBookScreen(Game g) { this.g = g; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab) || Inp.Click)) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 24, 8, 592, 344);
            c.TextOutlined(u.F12, Lang.T("Trứng nhựa · ga Sao Mai"), 40, 14, Pal.White, 0);
            c.TextOutlined(u.F10, Gacha.Count + "/" + Gacha.Kinds.Length + Lang.T(" món · đã quay ") + Life.N("gacha"), 600, 16, Pal.WallYLight, 2);
            var ks = Gacha.Kinds;
            for (int i = 0; i < ks.Length; i++)
            {
                var k = ks[i];
                int cx = 44 + (i % 6) * 94, cy = 54 + (i / 6) * 136;
                bool has = Life.N("gc:" + k.id) > 0;
                c.Fill(cx, cy, 88, 124, Pal.Outline);
                c.Fill(cx + 2, cy + 2, 84, 120, has ? Card : Dim);
                c.Fill(cx + 8, cy + 8, 72, 72, has ? Glass : new Color32(40, 40, 58, 255));
                if (has && Art.Has("props/gacha/" + k.id)) TopView.Blit(c, Art.Img("props/gacha/" + k.id), cx + 44, cy + 76, 4);
                else c.TextOutlined(u.F12, "?", cx + 44, cy + 36, Pal.ConcreteLight, 1);
                c.Text(u.F10, u.Fit(u.F10, has ? k.name : "???", 82), cx + 44, cy + 86, has ? Pal.Outline : Pal.ConcreteLight, 1);
                if (has) c.Text(u.F10, "x" + Life.N("gc:" + k.id), cx + 44, cy + 102, Pal.TealDark, 1);
                else if (k.w <= 2) c.Text(u.F10, Lang.T("hiếm"), cx + 44, cy + 102, Pal.WallYLight, 1);
            }
            c.TextOutlined(u.F10, Lang.T("Máy ở cánh trái ga tàu điện Sao Mai · 20k một lượt, 3 lượt mỗi ngày · đủ bộ +100k"), Ui.SW / 2, 336, Pal.White, 1);
        }
    }
}
