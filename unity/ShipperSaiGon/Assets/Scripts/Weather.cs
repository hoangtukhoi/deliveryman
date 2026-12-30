// Thời tiết: mỗi ngày bốc lịch mưa (giờ bắt đầu, độ dài, mưa thường hay bão).
// Mưa: đường trơn (xe trượt, phanh dài), vũng nước to ra, hàng dễ ướt bị hỏng dần (trừ khi có bạt trùm),
// đơn tăng giá (+30%, bão x2), trời tối hơn. Vẽ hạt mưa, vệt nước bắn và chớp lên tấm UI.
using UnityEngine;

namespace Shipper
{
    public class Weather
    {
        public bool planned, storm;
        public float startH, endH;
        public float rain; // cường độ hiện tại 0..1 (lên xuống từ từ)
        bool announced;
        float flash, nextFlash = 6;

        public bool Raining => rain > .3f;
        public float Peak => storm ? 1f : .6f;
        public float PayMul => !Raining ? 1f : storm ? 2f : 1.3f;
        public string Name => !Raining ? "" : storm ? Lang.T("Bão") : Lang.T("Mưa");

        // Ngày 1 luôn nắng để làm quen. Các ngày sau: 45% có mưa, 1/4 trong đó là bão.
        public void Plan(int day)
        {
            rain = 0; announced = false;
            planned = day > 1 && Random.value < .45f;
            storm = planned && Random.value < .25f;
            startH = Random.Range(8f, 17f);
            endH = startH + Random.Range(1.5f, storm ? 3f : 4f);
        }

        // Phím M (thử nghiệm): nắng -> mưa -> bão -> nắng, bắt đầu ngay từ giờ hiện tại.
        public void Cycle(Game g)
        {
            bool wasStorm = storm, wasOn = planned && g.Hour >= startH && g.Hour < endH;
            announced = false;
            if (!wasOn) { planned = true; storm = false; }
            else if (!wasStorm) storm = true;
            else { planned = false; storm = false; g.ui.Toast(Lang.T("Tắt mưa (phím M)")); return; }
            startH = g.Hour; endH = startH + 3;
        }

        // thử thách: bão từ đầu tới cuối
        public void ForceStorm()
        {
            planned = true; storm = true; startH = 0; endH = 99; rain = 1; announced = true;
        }

        public string Forecast()
        {
            if (!planned) return Lang.T("Nắng cả ngày");
            string when = startH < 11 ? Lang.T("buổi sáng") : startH < 14 ? Lang.T("buổi trưa") : Lang.T("buổi chiều");
            return (storm ? Lang.T("Bão ") : Lang.T("Mưa ")) + when + " (" + Mathf.FloorToInt(startH) + "h–" + Mathf.CeilToInt(endH) + "h)";
        }

        public void Update(Game g, float dt)
        {
            float h = g.Hour;
            float target = planned && h >= startH && h < endH ? Peak : 0;
            rain = Mathf.MoveTowards(rain, target, dt * .08f);
            if (Raining && !announced)
            {
                announced = true;
                g.ui.Toast(storm ? Lang.T("Bão tới! Đường trơn, nhiều chỗ ngập. Đơn x2 tiền.") : Lang.T("Trời đổ mưa! Đường trơn, hàng dễ ướt. Đơn +30%."));
            }
            if (storm && rain > .7f)
            {
                nextFlash -= dt;
                if (nextFlash <= 0) { flash = .25f; nextFlash = Random.Range(5f, 12f); }
            }
            flash = Mathf.Max(0, flash - dt);
        }

        static float Hash(int i) { uint x = (uint)i * 2654435761u; x ^= x >> 13; x *= 1274126177u; return (x & 0xffff) / 65535f; }

        // Vẽ lên Canvas32 của UI (toạ độ màn hình 640x360). camX/camY để mưa trôi theo khi xe chạy.
        public void Draw(Canvas32 c, float t, int camX, int camY)
        {
            if (rain <= .02f && flash <= 0) return;
            int W = Ui.SW, H = Ui.SH;
            int n = Mathf.RoundToInt(rain * 260);
            var drop = Pal.A(Pal.Glass, 150);
            var dropHi = Pal.A(Pal.White, 120);
            for (int i = 0; i < n; i++)
            {
                float sp = 300 + Hash(i * 3 + 1) * 160;
                float y = Hash(i * 3) * (H + 40) + t * sp;
                float x = Hash(i * 3 + 2) * (W + 40) - y * .25f; // gió thổi nghiêng
                int yi = Mod(Mathf.RoundToInt(y + camY * .2f), H + 40) - 20;
                int xi = Mod(Mathf.RoundToInt(x - camX * .2f), W + 40) - 20;
                int len = 4 + (i % 3);
                var col = i % 5 == 0 ? dropHi : drop;
                for (int k = 0; k < len; k++) c.Put(xi - k / 4, yi - k, col);
            }
            // nước bắn tung trên mặt đất: vạch ngang 3 px, mỗi đợt sống ~0.1 giây
            int bucket = Mathf.FloorToInt(t * 10);
            int m = Mathf.RoundToInt(rain * 40);
            var sp2 = Pal.A(Pal.Glass, 170);
            for (int i = 0; i < m; i++)
            {
                int sx = Mathf.RoundToInt(Hash(bucket * 97 + i * 7) * W), sy = Mathf.RoundToInt(Hash(bucket * 89 + i * 5 + 3) * H);
                c.Put(sx - 1, sy, sp2); c.Put(sx + 1, sy, sp2); c.Put(sx, sy - 1, sp2);
            }
            if (flash > 0)
            {
                byte a = (byte)(Mathf.Clamp01(flash / .25f) * 150);
                c.Fill(0, 0, W, H, Pal.A(Pal.White, a));
            }
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }
}
