// Bản web và điện thoại không mang theo máy chụp ảnh, quay phim và máy tự chơi (cần ổ đĩa, dòng lệnh): chỉ để lại vỏ rỗng.
#if (UNITY_WEBGL || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;

namespace Shipper
{
    public static class Shot
    {
        public const bool On = false;
        public static readonly UnityEngine.Vector2Int? Tro = null;
        public static readonly System.Collections.Generic.HashSet<K> Gia = null;
        public static void Begin(Game g) { }
        public static void Tick(Game g) { }
        public static void Cut(string s) { }
    }
    public static class Bot
    {
        public const bool On = false;
        public static float Now => 0;
        public static void Heard(string s) { }
        public static bool Held(K k) => false;
        public static bool Down(K k) => false;
        public static bool Step(Game g) => false;
    }
    public static class Film
    {
        public const bool On = false, clean = false;
        public static float Dt => Time.unscaledDeltaTime;
        public static float Now => Time.unscaledTime;
        public static bool Held(K k) => false;
        public static bool Down(K k) => false;
        public static void Step(Game g) { }
        public static void LogSound(string id, float vol, float pitch) { }
        public static void LogLoop(float eng, float pitch, float rain) { }
    }
}
#endif
