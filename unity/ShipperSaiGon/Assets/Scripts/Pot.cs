// Bản 1.8 (PLAN_GIU_CHAN.md "ban công trồng cây", bàn với Gemini + ChatGPT 2026-12-20): chậu cây dưới cửa sổ phòng trọ.
//   Mỗi ngày tưới 1 lần (đứng gần chậu bấm "Tưới cây"). Sáng hôm sau cây lớn thêm 1 nấc: mầm, lá, nụ, nở hoa (3 lần tưới).
//   Quên tưới thì cây đứng yên chờ, không héo, không chết. Hoa nở: "Hái hoa" bán cho sạp đầu hẻm +30k, ghi vào Sổ hoa,
//   rồi gieo hạt màu khác. Đủ 6 màu: +100k. Hình cắt từ LimeZu bộ Garden (art/src/make_lz_pot_v18.py).
//   Life: "pot_st" nấc 0..3, "pot_c" màu (0..5), "pot_w" ngày tưới gần nhất (-1 chưa), "pot_g" ngày tưới đã tính lớn, "hoa:<màu>".
using UnityEngine;

namespace Shipper
{
    public static class Pot
    {
        public static readonly string[] Ids = { "blue", "pink", "red", "white", "yellow", "sun" };
        public static string Name(int i) => i switch
        {
            0 => Lang.T("Lưu ly xanh"), 1 => Lang.T("Mõm sói hồng"), 2 => Lang.T("Hoa hồng đỏ"),
            3 => Lang.T("Linh lan trắng"), 4 => Lang.T("Cúc vàng"), _ => Lang.T("Hướng dương"),
        };
        public const int BLOOM = 3;

        public static int Stage => Life.N("pot_st");
        public static int Col => Life.N("pot_c");
        public static int Count { get { int n = 0; foreach (var id in Ids) if (Life.N("hoa:" + id) > 0) n++; return n; } }
        public static bool WateredToday => Game.I != null && Life.N("pot_w", -1) == Game.I.day;

        // ngày mới: lần tưới của hôm trước làm cây lớn thêm 1 nấc
        public static void Sync(Game g)
        {
            int w = Life.N("pot_w", -1);
            if (Stage < BLOOM && w >= 0 && w < g.day && Life.N("pot_g", -1) != w)
            {
                Life.Set("pot_g", w);
                Life.Add("pot_st");
            }
        }

        static void Now() { if (Game.I != null) Sync(Game.I); } // ngủ qua đêm trong phòng: cây lớn ngay lúc vẽ lại
        public static string ArtPath { get { Now(); return "props/pot/" + (Stage >= BLOOM ? Ids[Mathf.Clamp(Col, 0, Ids.Length - 1)] : "s" + Mathf.Clamp(Stage, 0, 2)); } }
        public static string Verb { get { Now(); return Stage >= BLOOM ? Lang.T("Hái hoa") : WateredToday ? Lang.T("Xem cây") : Lang.T("Tưới cây"); } }

        public static void Use(Game g)
        {
            Sync(g);
            if (Stage >= BLOOM) { Harvest(g); return; }
            string[] what = { Lang.T("Mầm mới nhú."), Lang.T("Lá ra thêm mấy chiếc."), Lang.T("Có nụ rồi, mai là nở.") };
            if (WateredToday) { g.ui.Toast(what[Stage] + " " + Lang.T("Hôm nay tưới rồi, mai cây lớn thêm.")); Sfx.Play("click"); return; }
            Life.Set("pot_w", g.day);
            Sfx.Play("splash", .5f);
            g.ui.Toast(what[Stage] + " " + (Stage == BLOOM - 1 ? Lang.T("Tưới xong, sáng mai hoa nở.") : Lang.T("Tưới xong, sáng mai cây lớn thêm.")));
        }

        static void Harvest(Game g)
        {
            int ci = Mathf.Clamp(Col, 0, Ids.Length - 1);
            bool first = Life.N("hoa:" + Ids[ci]) == 0;
            Life.Add("hoa:" + Ids[ci]);
            Life.Add("hoa");
            Life.Pay(g, 30000);
            int n = Count;
            g.ui.Notify(string.Format(Lang.T("Bó {0} nhà trồng bán được 30k. Cảm ơn con nha!"), Name(ci)), Lang.T("Sạp hoa đầu hẻm"));
            if (first)
            {
                g.ui.Notify(string.Format(Lang.T("Sổ hoa: thêm {0} ({1}/{2})"), Name(ci), n, Ids.Length));
                if (n == Ids.Length) { Life.Pay(g, 100000); Sfx.Play("win"); g.ui.Notify(Lang.T("Đủ 6 màu hoa! Sạp hoa đặt luôn một mùa: +100k"), Lang.T("Sạp hoa đầu hẻm")); }
            }
            // gieo hạt mới: ưu tiên màu chưa có
            var r = new System.Random(g.day * 131 + Life.N("hoa"));
            int pick = r.Next(Ids.Length);
            for (int k = 0; k < Ids.Length; k++) { int i = (pick + k) % Ids.Length; if (Life.N("hoa:" + Ids[i]) == 0) { pick = i; break; } }
            Life.Set("pot_c", pick);
            Life.Set("pot_st", 0);
            Life.Set("pot_w", -1);
            Life.Set("pot_g", -1);
        }
    }
}
