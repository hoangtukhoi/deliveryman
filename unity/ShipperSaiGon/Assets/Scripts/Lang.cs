// Hai ngôn ngữ trong cùng một bản: chữ trong code viết tiếng Việt và bọc Lang.T("..."), bản tiếng Anh tra ở Resources/i18n/en.json
// (xuất từ tools/i18n/en/*.json: python -X utf8 tools/i18n/i18n.py export). Câu chưa dịch thì giữ tiếng Việt.
// Đổi ngôn ngữ ở menu đầu: game dựng lại từ đầu (Game.SetLang) nên chữ đã ghép sẵn trong đơn hàng, cửa hàng... cũng đổi theo.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Lang
    {
        const string KEY = "lang";
        static Dictionary<string, string> en;
        public static int ver;                       // tăng mỗi lần đổi ngôn ngữ, Tr dựa vào đây để dựng lại bảng
        public static bool En { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            en = null; ver++;
            // lần đầu mở game: theo ngôn ngữ của máy
            string v = PlayerPrefs.GetString(KEY, Application.systemLanguage == SystemLanguage.Vietnamese ? "vi" : "en");
            var a = Environment.GetCommandLineArgs(); // -lang en|vi: ép ngôn ngữ, không ghi lại (chụp ảnh duyệt)
            int i = Array.IndexOf(a, "-lang");
            if (i >= 0 && i + 1 < a.Length) v = a[i + 1];
            En = v == "en";
        }

        // tiêu đề cửa sổ theo ngôn ngữ (chỉ bản Windows)
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool SetWindowTextW(IntPtr w, string s);
        public static void WindowTitle()
        {
            var w = GetActiveWindow();
            if (w != IntPtr.Zero) SetWindowTextW(w, En ? "Delivery Man" : "Anh Shipper");
        }
#else
        public static void WindowTitle() { }
#endif

        // gọi lúc dựng lại game (Game.Update), không gọi giữa chừng
        public static void Set(bool english)
        {
            En = english; ver++;
            PlayerPrefs.SetString(KEY, english ? "en" : "vi");
            PlayerPrefs.Save();
        }

        // cách viết số: tiếng Việt dấu phẩy ở phần lẻ, tiếng Anh dấu chấm (không dựa vào CultureInfo vì bản điện thoại có thể thiếu)
        static readonly System.Globalization.NumberFormatInfo viNum = new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." }, enNum = new System.Globalization.NumberFormatInfo();
        public static System.Globalization.NumberFormatInfo Num => En ? enNum : viNum;

        static Dictionary<string, string> Table
        {
            get
            {
                if (en != null) return en;
                en = new Dictionary<string, string>();
                string txt = Art.Text("i18n/en");
                if (txt != null && MiniJson.Parse(txt) is Dictionary<string, object> d)
                    foreach (var kv in d) en[kv.Key] = kv.Value as string;
                else Debug.LogError("Thiếu Resources/i18n/en.json (python -X utf8 tools/i18n/i18n.py export)");
                return en;
            }
        }

        public static string T(string vi)
        {
            string r = Web.Text(vi, En && vi != null && Table.TryGetValue(vi, out var s) ? s : vi);
            return Pad.On ? PadText.Fix(vi, r) : r; // chơi bằng cảm ứng: không nhắc phím
        }

        // đọc file dữ liệu (Resources/Data): dịch mọi chuỗi có trong bảng; trừ các ô chứa mã (Codes): mã "anh" (loại khách) hay "cam" (tên sự kiện)
        // trùng với chữ thường trong bảng dịch, dịch nhầm là sự kiện không bao giờ chạy ở bản tiếng Anh
        static readonly HashSet<string> Codes = new HashSet<string> { "id", "who", "speaker", "items", "condition", "minigame", "next_minigame", "set_flags", "clear_flags", "requires_flags", "excludes_flags", "schedule", "portrait", "pickup_portrait", "icon", "take", "buff", "cure" };
        public static object Json(string text)
        {
            var o = MiniJson.Parse(text);
            return En || Web.On ? Walk(o) : o;
        }

        static object Walk(object o)
        {
            if (o is string s) return T(s);
            if (o is List<object> l) { for (int i = 0; i < l.Count; i++) l[i] = Walk(l[i]); return l; }
            if (o is Dictionary<string, object> d) { foreach (var k in new List<string>(d.Keys)) if (!Codes.Contains(k) || !(d[k] is string || d[k] is List<object> v && v.Count > 0 && v[0] is string)) d[k] = Walk(d[k]); return d; }
            return o;
        }
    }

    // Bảng dữ liệu tĩnh có chữ: dựng lại khi đổi ngôn ngữ, còn lại dùng đúng một bản.
    public class Tr<T> where T : class
    {
        readonly Func<T> make;
        T v;
        int ver = -1;
        public Tr(Func<T> make) { this.make = make; }
        public T V { get { if (v == null || ver != Lang.ver) { ver = Lang.ver; v = make(); } return v; } }
    }
}
