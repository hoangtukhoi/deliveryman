// Phần riêng của bản web (Poki): chỗ lưu game trong trình duyệt, nối với Poki SDK, nội dung sửa cho mọi lứa tuổi, hình phủ kín khung.
// Bản Windows không đổi gì. Muốn xem thử nội dung web trên Windows: AnhShipper.exe -web (thêm -touch để hiện nút cảm ứng).
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Shipper
{
    public static class Web
    {
#if UNITY_WEBGL
        public const bool Build = true;
#else
        public const bool Build = false;
#endif
        public static readonly bool On = Build || Array.IndexOf(Environment.GetCommandLineArgs(), "-web") >= 0;
#if UNITY_ANDROID
        public const bool Phone = true;  // bản APK: nội dung y như Windows, chỉ khác nút cảm ứng và hình phủ kín màn
#else
        public const bool Phone = false;
#endif
        public static readonly bool Fill = On || Phone || Array.IndexOf(Environment.GetCommandLineArgs(), "-touch") >= 0; // phóng lẻ cho vừa khít màn hình
        public static bool Busy; // đang chiếu quảng cáo: game đứng yên, tắt tiếng, không nhận phím

        // ---------- nội dung ----------
        // chuyện bỏ khỏi bản web: rình bắt ghen, gói hàng ma tuý, vé số
        static readonly HashSet<string> skip = new HashSet<string>
        {
            "bat_ghen_quan_cafe", "anh_tuan_chan_duong", "goi_hang_dang_ngo", "nguoi_ao_den_quay_lai", "giay_moi_len_phuong", "to_ve_so_trung",
        };
        public static bool Skip(string eventId) => On && skip.Contains(eventId);
        public static bool NoItem(string bagId) => On && bagId == "lotto";

        // câu đổi lại cho bản web: câu gốc -> (tiếng Việt, tiếng Anh). Không dùng Lang.T ở đây.
        static readonly Dictionary<string, (string vi, string en)> swap = new Dictionary<string, (string, string)>
        {
            ["Đem ra phát cho mấy cô chú bán vé số"] = ("Đem ra phát cho mấy cô chú bán hàng rong", "Hand them out to the street vendors"),
            ["Cả góc đường được bữa no. Một cô bán vé số tặng bạn cặp vé số."] = ("Cả góc đường được bữa no. Một cô bán hoa tặng bạn một bông cúc.", "The whole street corner eats well. A flower seller gives you a daisy."),
            ["Con gà này đá hay lắm nghen, cột kỹ vô. Nó xổng là đi tong 500 ngàn đó."] = ("Con gà này gáy hay nhất chợ nghen, cột kỹ vô. Nó sổng là đi tong 500 ngàn đó.", "This rooster is the best crower in the market, tie him on well. If he gets loose, there goes 500k."),
            ["Con coi, con Đại Ca nè. Hồi đó nó đá mười trận thắng chín. Trận thứ mười nó bỏ chạy, chui vô áo chú."] = ("Con coi, con Đại Ca nè. Hồi đó nó thi gáy mười lần thắng chín. Lần thứ mười nó bỏ chạy, chui vô áo chú.", "Look, this is Big Boss. Back in the day he won nine crowing contests out of ten. In the tenth he ran off and hid inside my shirt."),
            ["Bữa đó chú ẵm nó về, tim nó đập thình thịch. Chú nghĩ bụng: mình thua tiền thì kiếm lại, chớ nó thua là hết. Từ đó chú nghỉ, hổng đá đấm gì nữa."] = ("Bữa đó chú ẵm nó về, tim nó đập thình thịch. Chú nghĩ bụng: cúp thì có rồi, chớ nó sợ thì thôi. Từ đó chú nghỉ, hổng thi thố gì nữa.", "I carried him home with his heart pounding. I thought: we have plenty of trophies, and he's scared, so that's enough. No more contests after that."),
            ["Xe xóc một cái, dây bung. Con gà đá của chú Năm nhảy xuống đường, chạy tót vào sân chợ."] = ("Xe xóc một cái, dây bung. Con gà trống của chú Năm nhảy xuống đường, chạy tót vào sân chợ.", "The bike jolts and the rope snaps. Uncle Năm's rooster jumps onto the road and dashes into the market yard."),
            ["Pizza này ăn vô là trúng vé số đó {x}, em thề!"] = ("Pizza này ăn vô là vui cả ngày đó {x}, em thề!", "Eat this pizza and you'll smile all day, {x}, I swear!"),
            ["Shipper hả? Vô làm ly bia mừng tụi nhỏ!"] = ("Shipper hả? Vô uống ly nước mía mừng tụi nhỏ!", "A delivery man? Come have a sugarcane juice for the newlyweds!"),
            ["Vô làm ly bia!"] = ("Vô uống ly nước mía!", "Come have a juice!"),
            ["Uống một lon bia rồi chạy xe được không?"] = ("Buồn ngủ díp mắt mà còn một đơn, chạy tiếp được không?", "You're falling asleep but have one order left. Keep riding?"),
            ["Không, đã uống là không lái"] = ("Không, tấp vô nghỉ đã", "No, pull over and rest"),
            ["Được, có một lon mà"] = ("Được, có một đơn mà", "Sure, it's just one order"),
            ["Điếu thuốc"] = ("Cây bút chì", "A pencil"),
            ["Cái gì càng kéo càng ngắn?"] = ("Cái gì càng xài càng ngắn?", "What gets shorter the more you use it?"),
            ["Ước trúng số"] = ("Ước cả năm đơn nào cũng 5 sao", "Five stars on every order this year"),
            ["Một phần đồ hoạ: LimeZu (limezu.itch.io)"] = ("Một phần đồ hoạ: LimeZu", "Some graphics: LimeZu"),
            // phím → cảm ứng: câu nào nhắc tới click
            ["Đơn mới hiện ở cột bên phải. Click vào đơn để nhận."] = ("Đơn mới hiện ở cột bên phải. Bấm vào đơn để nhận.", "New orders show up on the right. Tap one to accept it."),
        };
        public static string Text(string vi, string cur) => On && vi != null && swap.TryGetValue(vi, out var w) ? (Lang.En ? w.en : w.vi) : cur;
        public static bool Swapped(string vi) => On && swap.ContainsKey(vi);

        // ---------- hình phủ kín khung ----------
        // Khung của Poki không phải bội số của 640x360: phóng nguyên lần lên tấm lớn rồi mới thu về, để điểm ảnh đều nhau.
        static readonly RenderTexture[] up = new RenderTexture[2];
        public static Texture Up(Texture src, int slot, float s)
        {
            int k = Mathf.Clamp(Mathf.CeilToInt(s), 1, 4);
            if (Mathf.Approximately(s, k)) return src;
            var r = up[slot];
            if (r == null || r.width != Ui.SW * k)
            {
                if (r != null) r.Release();
                r = up[slot] = new RenderTexture(Ui.SW * k, Ui.SH * k, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                r.Create();
            }
            var prev = RenderTexture.active;
            Graphics.Blit(src, r);
            RenderTexture.active = prev;
            return r;
        }

        // ---------- Poki SDK ----------
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ShipperWeb_Init(string obj);
        [DllImport("__Internal")] static extern void ShipperWeb_Call(string fn);
        [DllImport("__Internal")] static extern int ShipperWeb_Break();
        [DllImport("__Internal")] static extern int ShipperWeb_Touch();
        public static bool TouchDevice => ShipperWeb_Touch() != 0;
        static void Call(string fn) => ShipperWeb_Call(fn);
        static bool StartBreak() => ShipperWeb_Break() != 0;
#else
        public static bool TouchDevice => Phone && !Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-touch") >= 0;
        static void Call(string fn) { }
        static bool StartBreak() => false;
#endif
        static bool loaded, playing, want;
        static float wantT, volume = 1;
        static Action after;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Busy = loaded = playing = want = false; after = null;
            if (!Build) return;
            var go = new GameObject("ShipperWeb");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<WebHook>();
#if UNITY_WEBGL && !UNITY_EDITOR
            ShipperWeb_Init(go.name);
#endif
        }

        // gọi mỗi khung (cả lúc chiếu quảng cáo)
        public static void Tick(Game g)
        {
            if (!Build) return;
            if (!loaded) { loaded = true; Call("gameLoadingFinished"); }
            // "đang chơi" = không ở menu, không đọc thoại, không xem bảng tổng kết
            bool p = !Busy && !g.atTitle && !(g.ui.minigame is MenuScreen) && !(g.ui.modal != null && (g.ui.modal.IsTalk || g.ui.modal.table.Count > 0));
            if (p != want) { want = p; wantT = 0; } else wantT += Time.unscaledDeltaTime;
            if (want != playing && (wantT > .3f || !want)) { playing = want; Call(playing ? "gameplayStart" : "gameplayStop"); }
        }

        // chỗ nghỉ tự nhiên (vào game, sang ngày mới): Poki tự quyết có chiếu quảng cáo hay không, xong mới chạy next
        public static void Break(Action next)
        {
            if (!Build || Busy) { next(); return; }
            if (playing) { playing = want = false; Call("gameplayStop"); }
            after = next;
            if (!StartBreak()) { after = null; next(); return; }
            Busy = true; volume = AudioListener.volume; AudioListener.volume = 0;
        }

        public static void BreakDone()
        {
            if (!Busy) return;
            Busy = false; AudioListener.volume = volume;
            var f = after; after = null;
            f?.Invoke();
        }
    }

    // nơi trang web gọi ngược vào game (SendMessage), tên hàm theo đúng bộ nối của Poki
    public class WebHook : MonoBehaviour
    {
        public void ready() { }
        public void adblock() { }
        public void commercialBreakCompleted() => Web.BreakDone();
        public void rewardedBreakCompleted(string ok) { }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // Thay PlayerPrefs của Unity (lưu trong IndexedDB theo đường dẫn trang, đổi phiên bản là mất): ghi thẳng localStorage, bị chặn thì giữ trong RAM.
    public static class PlayerPrefs
    {
        [DllImport("__Internal")] static extern string ShipperWeb_Get(string k);
        [DllImport("__Internal")] static extern int ShipperWeb_Has(string k);
        [DllImport("__Internal")] static extern void ShipperWeb_Set(string k, string v);
        [DllImport("__Internal")] static extern void ShipperWeb_Del(string k);
        static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
        public static bool HasKey(string k) => ShipperWeb_Has(k) != 0;
        public static string GetString(string k, string d = "") => HasKey(k) ? ShipperWeb_Get(k) : d;
        public static int GetInt(string k, int d = 0) => HasKey(k) && int.TryParse(ShipperWeb_Get(k), System.Globalization.NumberStyles.Integer, C, out int v) ? v : d;
        public static float GetFloat(string k, float d = 0) => HasKey(k) && float.TryParse(ShipperWeb_Get(k), System.Globalization.NumberStyles.Float, C, out float v) ? v : d;
        public static void SetString(string k, string v) => ShipperWeb_Set(k, v);
        public static void SetInt(string k, int v) => ShipperWeb_Set(k, v.ToString(C));
        public static void SetFloat(string k, float v) => ShipperWeb_Set(k, v.ToString("R", C));
        public static void DeleteKey(string k) => ShipperWeb_Del(k);
        public static void Save() { }
    }
#endif
}
