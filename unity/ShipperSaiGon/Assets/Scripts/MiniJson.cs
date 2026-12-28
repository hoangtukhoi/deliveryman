// Bộ đọc JSON tối giản: object -> Dictionary<string, object>, array -> List<object>, số -> double, chuỗi, bool, null.
// JsonUtility của Unity không đọc được dictionary và kiểu lẫn lộn như trong data/events.json.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Shipper
{
    public static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i);
                    string k = Str(s, ref i);
                    Ws(s, ref i); i++; // ':'
                    d[k] = Val(s, ref i);
                    Ws(s, ref i);
                    if (s[i++] == '}') return d; // ',' hoặc '}'
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i));
                    Ws(s, ref i);
                    if (s[i++] == ']') return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // '"'
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++;
            return sb.ToString();
        }

        // tiện ích đọc
        public static Dictionary<string, object> D(object o, string k) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) ? v as Dictionary<string, object> : null;
        public static List<object> L(object o, string k) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) ? v as List<object> : null;
        public static string S(object o, string k, string def = null) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) && v is string s ? s : def;
        public static double N(object o, string k, double def = 0) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) && v is double n ? n : def;
        public static bool B(object o, string k) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) && v is bool b && b;
        public static bool Has(object o, string k) => o is Dictionary<string, object> d && d.ContainsKey(k);
    }
}
