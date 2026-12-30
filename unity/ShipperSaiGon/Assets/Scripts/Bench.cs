// Bản 1.8 (bàn với Gemini + ChatGPT 2026-12-20: "ghế nghỉ ngắm cảnh, hồi sức nhẹ"): ghế đá trong công viên mỗi map thường.
//   Dừng cạnh ghế bấm "Ngồi nghỉ": +12 sức khỏe, +3 tinh thần, một câu ngắm phố theo giờ và thời tiết. Mỗi map 1 lần/ngày được hồi sức,
//   các lần sau vẫn ngồi được (chỉ có câu ngắm phố). Không tua giờ (bản giờ thật không tua).
//   Hình: LimeZu City Props Bench_2 (art/src/make_lz_bench_v18.py).
using UnityEngine;

namespace Shipper
{
    public static class Bench
    {
        static Vector2? at;

        public static void Build(World w)
        {
            at = null;
            var m = Maps.Cur;
            if (Game.I == null || Game.I.challenge || m.haunt || m.camp || m.noel || !Art.Has("props/bench")) return;
            Block park = null;
            foreach (var b in w.blocks) if (b.park) park = b;
            if (park == null) return;
            float x = (park.ox + 4.5f) * World.T, y = (park.oy + 8f) * World.T - 2;
            Art.SR("Bench", Art.Spr("props/bench", Art.Bottom), x, y, Art.Sort(y), w.root);
            w.solids.Add(new Rect(x - 20, y - 12, 40, 10));
            at = new Vector2(x, y);
        }

        public static void AddStop()
        {
            if (at == null) return;
            var p = at.Value;
            Food.stops.Add(new Stop { kind = "bench", name = Lang.T("Ghế đá"), pos = new Vector2(p.x, p.y + 12), labelY = p.y - 34 });
        }

        static string Line(Game g)
        {
            float h = g.Hour % 24;
            if (g.weather.Raining) return Pick(Lang.T("Mưa lất phất, chưa tới nỗi ướt áo."), Lang.T("Mưa rồi, phố vắng hẳn. Ngồi thêm chút cho đỡ mỏi."));
            if (h < 8) return Pick(Lang.T("Sáng sớm, mấy cô chú đi bộ vòng quanh công viên."), Lang.T("Nắng sớm xiên qua kẽ lá, mát rượi."));
            if (h < 16) return Pick(Lang.T("Trưa nắng. Bóng cây che vừa đủ một người."), Lang.T("Con chim sẻ nhảy lò cò dưới chân ghế."));
            if (h < 19) return Pick(Lang.T("Chiều xuống, gió thổi mát, xe cộ bắt đầu đông."), Lang.T("Nắng chiều hắt cam cả dãy nhà bên kia đường."));
            return Pick(Lang.T("Đèn đường vừa lên. Trời bớt nóng rồi."), Lang.T("Ngồi đếm xe chạy ngang. Tới hai mươi mấy thì quên mất."));
        }
        static string Pick(string a, string b) => Random.value < .5f ? a : b;

        public static void Sit(Game g)
        {
            string key = "bench:" + Maps.Cur.id;
            string line = Line(g);
            if (!Life.Today(key))
            {
                Life.Mark(key);
                Needs.Heal(12);
                Life.Soul(g, 3);
                Sfx.Play("select");
                line += " " + Lang.T("(+12 sức khỏe)");
            }
            g.ui.Say(() => new Vector2(g.P.x, g.P.y - 30), line);
        }
    }
}
