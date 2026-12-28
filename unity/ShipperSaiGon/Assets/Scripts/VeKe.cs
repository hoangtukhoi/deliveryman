// Bản 2.1 đợt 3: Bé Na với Tít ghé phòng có bảng phấn (truong-bang) thì vẽ ké một hình nhỏ vô góc còn trống rồi khoe. Không đè lên hình mình vẽ; bảng kín thì thôi.
// Hình: props/veke21.png, 6 ô 9x9 (tách nét từ bong bóng cảm xúc LimeZu, art/src/make_dot3_v21.py). Vẽ thẳng vô Gallery.board nên lau, sửa như phấn của mình.
// Lưu trong Life: "vk:<ai>" đã vẽ ké mấy lần, "vk_say:<ai>" hình vừa vẽ mà chưa khoe (1..6; 99 = bảng kín).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Doodle
    {
        const int N = 6, S = 9, FULL = 99;
        static readonly byte[] Col = { 28, 0, 16, 16, 24, 0 }; // tim hồng, nốt nhạc trắng, mặt trời vàng, trăng vàng, giọt nước xanh, chữ Z trắng (số màu trong props/mau21, cùng hộp phấn)
        public static bool Kid(string key) => key == "bena" || key == "tit";
        static List<Vector2Int> Cells(int k, out int w, out int h)
        {
            var l = new List<Vector2Int>(); w = h = 0; var im = Art.Img("props/veke21");
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (im.px[y * im.w + k * S + x].a > 0) { l.Add(new Vector2Int(x, y)); w = Mathf.Max(w, x + 1); h = Mathf.Max(h, y + 1); }
            return l;
        }
        /// <summary>vẽ hình k vô chỗ trống sát mép phải nhất; false: hết chỗ</summary>
        static bool Put(int k)
        {
            var l = Cells(k, out int w, out int h); const int W = Gallery.BW, H = Gallery.BH; var b = Gallery.board ?? Gallery.Blank(W * H); if (l.Count == 0) return false;
            for (int x = W - w; x >= 0; x--) for (int y = H - h; y >= 0; y--)
            {
                bool ok = true; for (int j = y - 1; j <= y + h && ok; j++) for (int i = x - 1; i <= x + w && ok; i++) if (i >= 0 && j >= 0 && i < W && j < H && b[j * W + i] != Gallery.NO) ok = false; // chừa một ô quanh hình
                if (!ok) continue;
                foreach (var p in l) b[(y + p.y) * W + x + p.x] = Col[k]; Gallery.board = b; Gallery.Refresh(); return true;
            }
            return false;
        }

        /// <summary>một người vừa ghé phòng (Guests.Count): lần đầu còn lạ nên chưa dám vẽ</summary>
        public static void Visit(string key)
        {
            if (!Kid(key) || !Toys.On || !Room.Shown("truong-bang") || !Art.Has("props/veke21") || Life.N("gs:" + key) < 2) return;
            int k = (Life.N("vk:" + key) + (key == "tit" ? 3 : 0)) % N; if (Put(k)) { Life.Add("vk:" + key); Life.Set("vk_say:" + key, k + 1); } else Life.Set("vk_say:" + key, FULL);
        }

        static readonly Tr<string[]> _Na = new Tr<string[]>(() => new[]
        {
            Lang.T("Con vẽ trái tim lên bảng đó chú. Cho mèo, hổng phải cho chú đâu."), Lang.T("Con vẽ nốt nhạc trên bảng á. Chú thử đàn coi nó kêu sao."), Lang.T("Con vẽ ông mặt trời ở góc bảng cho phòng chú đỡ tối nè."),
            Lang.T("Cái con vẽ trên bảng là mặt trăng, hổng phải trái chuối nha chú."), Lang.T("Bữa nay cô dạy vẽ giọt mưa. Con vẽ lại trên bảng cho chú coi."), Lang.T("Con viết chữ Z trên bảng, là tiếng ngáy đó. Bữa hổm con qua chú đang ngủ."), Lang.T("Bảng chú viết kín hết rồi. Bữa nào chú chừa cho con một góc nha."),
        });
        static readonly Tr<string[]> _Tit = new Tr<string[]>(() => new[]
        {
            Lang.T("Em vẽ trái tim trên bảng á. Anh đừng có chọc em nha."), Lang.T("Nốt nhạc trên bảng là em chép trong sách. Em hổng biết nốt đó tên gì."), Lang.T("Em vẽ mặt trời trên bảng nè. Tính vẽ bánh xe mà nó ra vậy."),
            Lang.T("Trăng trên bảng là em vẽ đó. Lỡ làm gãy cục phấn vàng, em xin lỗi."), Lang.T("Em vẽ giọt nước trên bảng. Bạn em nói giống củ hành, anh thấy giống cái nào?"), Lang.T("Chữ Z trên bảng em viết đó. Nhìn ngầu hông anh?"), Lang.T("Bảng anh kín chỗ rồi. Em tính vẽ mà hổng dám xóa."),
        });
        /// <summary>câu khoe hình vừa vẽ, nói một lần; null: không có gì để khoe</summary>
        public static string Say(string key)
        {
            int v = Life.N("vk_say:" + key); if (v == 0) return null; Life.Del("vk_say:" + key); if (v != FULL && Gallery.board == null) return null; // chưa kịp khoe mà bảng xóa rồi
            return (key == "tit" ? _Tit : _Na).V[v == FULL ? N : v - 1];
        }
    }
}
