// Xe máy góc 3/4 kiểu LimeZu, 8 hướng (art/src/make_moto_limezu.py): mỗi ảnh là dải khung 56x48 nằm ngang,
// gốc (tâm xe trên mặt đất) ở (28, 34). Hướng d = góc d*45 độ, 0 = đông, 2 = nam (cùng quy ước góc a trong game).
using UnityEngine;

namespace Shipper
{
    public static class Moto
    {
        public const int FW = 56, FH = 48, OX = 28, OY = 34;

        // null nếu chưa có ảnh (dùng bộ cũ xoay theo góc)
        public static Sprite[] Load(string path) => Art.Has(path) ? Art.Sheet(path, FW, FH, OX, OY) : null;

        // Cho mini-game vẽ bằng Canvas: ảnh xe cũ (nhìn từ trên, quay xuống/ngang bằng xoay rot) -> khung đúng hướng
        // của dải 8 hướng. rot 0 = đi lên, 1 = đi xuống, 2 = sang phải, 3 = sang trái (như ChaseEscape.Blit2).
        static readonly System.Collections.Generic.Dictionary<string, Img> frames = new System.Collections.Generic.Dictionary<string, Img>();
        static readonly int[] RotDir = { 6, 2, 0, 4 };

        public static Img Frame(string old, int rot)
        {
            string strip = old == "vehicles/npc-bike" ? "vehicles/moto/npc-1" : old == "vehicles/rival-bike" ? "vehicles/moto/rival-1"
                : old == "vehicles/bike-electric" ? "vehicles/moto/npc-2" : null;
            string key = old + "#" + rot;
            if (frames.TryGetValue(key, out var im)) return im;
            if (strip == null || !Art.Has(strip)) return Art.Img(old);
            var src = Art.Img(strip);
            int d = RotDir[rot & 3], x0 = FW, y0 = FH, x1 = 0, y1 = 0;
            for (int j = 0; j < FH; j++) // cắt sát khung
                for (int i = 0; i < FW; i++)
                    if (src.px[j * src.w + d * FW + i].a > 0) { x0 = Mathf.Min(x0, i); y0 = Mathf.Min(y0, j); x1 = Mathf.Max(x1, i); y1 = Mathf.Max(y1, j); }
            im = new Img(x1 - x0 + 1, y1 - y0 + 1);
            for (int j = 0; j < im.h; j++)
                for (int i = 0; i < im.w; i++) im.px[j * im.w + i] = src.px[(y0 + j) * src.w + d * FW + x0 + i];
            frames[key] = im;
            return im;
        }

        public static int Dir(float a) => ((Mathf.RoundToInt(a / (Mathf.PI / 4)) % 8) + 8) % 8;

        // dải 8 hướng: chọn hình theo góc, không xoay; ảnh cũ 1 khung: xoay như trước
        public static void Show(SpriteRenderer sr, Sprite[] set, float a)
        {
            if (set.Length == 8) { sr.sprite = set[Dir(a)]; sr.transform.localRotation = Quaternion.identity; }
            else { sr.sprite = set[0]; sr.transform.localRotation = Art.Rot(a); }
        }
    }
}
