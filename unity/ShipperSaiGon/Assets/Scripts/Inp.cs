// Bàn phím: chạy được với cả Input Manager cũ lẫn Input System mới (tuỳ cài đặt project).
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Shipper
{
    public enum K { Up, Down, Left, Right, Brake, N1, N2, N3, N4, Enter, Tab, E, C, P, Esc, N5, N6, N7, M, T, N8, Q, N9, N, H, J, L, B, X, F, R, Minus, Plus, G }

    public static class Inp
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static Key[][] map =
        {
            new[] { Key.W, Key.UpArrow }, new[] { Key.S, Key.DownArrow }, new[] { Key.A, Key.LeftArrow },
            new[] { Key.D, Key.RightArrow }, new[] { Key.Space }, new[] { Key.Digit1, Key.Numpad1 },
            new[] { Key.Digit2, Key.Numpad2 }, new[] { Key.Digit3, Key.Numpad3 }, new[] { Key.Digit4, Key.Numpad4 },
            new[] { Key.Enter, Key.NumpadEnter }, new[] { Key.Tab }, new[] { Key.E }, new[] { Key.C }, new[] { Key.P },
            new[] { Key.Escape }, new[] { Key.Digit5, Key.Numpad5 }, new[] { Key.Digit6, Key.Numpad6 },
            new[] { Key.Digit7, Key.Numpad7 }, new[] { Key.M }, new[] { Key.T }, new[] { Key.Digit8, Key.Numpad8 }, new[] { Key.Q }, new[] { Key.Digit9, Key.Numpad9 }, new[] { Key.N }, new[] { Key.H }, new[] { Key.J }, new[] { Key.L }, new[] { Key.B }, new[] { Key.X }, new[] { Key.F }, new[] { Key.R }, new[] { Key.Minus, Key.NumpadMinus }, new[] { Key.Equals, Key.NumpadPlus }, new[] { Key.G },
        };

        public static bool Held(K k)
        { if (Film.On) return Film.Held(k); if (Bot.On) return Bot.Held(k); if (Shot.Gia != null) return Shot.Gia.Contains(k);
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var key in map[(int)k]) if (kb[key].isPressed) return true;
            return false;
        }

        public static bool Down(K k)
        { if (Film.On) return Film.Down(k); if (Bot.On) return Bot.Down(k); if (Shot.Gia != null) return Shot.Gia.Contains(k);
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var key in map[(int)k]) if (kb[key].wasPressedThisFrame) return true;
            return false;
        }
#else
        static KeyCode[][] map =
        {
            new[] { KeyCode.W, KeyCode.UpArrow }, new[] { KeyCode.S, KeyCode.DownArrow }, new[] { KeyCode.A, KeyCode.LeftArrow },
            new[] { KeyCode.D, KeyCode.RightArrow }, new[] { KeyCode.Space }, new[] { KeyCode.Alpha1, KeyCode.Keypad1 },
            new[] { KeyCode.Alpha2, KeyCode.Keypad2 }, new[] { KeyCode.Alpha3, KeyCode.Keypad3 }, new[] { KeyCode.Alpha4, KeyCode.Keypad4 },
            new[] { KeyCode.Return, KeyCode.KeypadEnter }, new[] { KeyCode.Tab }, new[] { KeyCode.E }, new[] { KeyCode.C },
            new[] { KeyCode.P }, new[] { KeyCode.Escape }, new[] { KeyCode.Alpha5, KeyCode.Keypad5 },
            new[] { KeyCode.Alpha6, KeyCode.Keypad6 }, new[] { KeyCode.Alpha7, KeyCode.Keypad7 }, new[] { KeyCode.M }, new[] { KeyCode.T }, new[] { KeyCode.Alpha8, KeyCode.Keypad8 }, new[] { KeyCode.Q }, new[] { KeyCode.Alpha9, KeyCode.Keypad9 }, new[] { KeyCode.N }, new[] { KeyCode.H }, new[] { KeyCode.J }, new[] { KeyCode.L }, new[] { KeyCode.B }, new[] { KeyCode.X }, new[] { KeyCode.F }, new[] { KeyCode.R }, new[] { KeyCode.Minus, KeyCode.KeypadMinus }, new[] { KeyCode.Equals, KeyCode.KeypadPlus }, new[] { KeyCode.G },
        };

        public static bool Held(K k)
        { if (Film.On) return Film.Held(k); if (Bot.On) return Bot.Held(k); if (Shot.Gia != null) return Shot.Gia.Contains(k);
            if (Web.Busy) return false;
            foreach (var key in map[(int)k]) if (Input.GetKey(key)) return true;
            return Pad.Held(k);
        }

        public static bool Down(K k)
        { if (Film.On) return Film.Down(k); if (Bot.On) return Bot.Down(k); if (Shot.Gia != null) return Shot.Gia.Contains(k);
            if (Web.Busy) return false;
            foreach (var key in map[(int)k]) if (Input.GetKeyDown(key)) return true;
            return Pad.Down(k);
        }
#endif

        // phím thô, nhấn cùng lúc nhiều phím (đàn, trống trong phòng: Nhac.cs)
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        public static bool Raw(KeyCode k) => false;
        public static bool RawHeld(KeyCode k) => false;
#else
        public static bool Raw(KeyCode k) => k != KeyCode.None && !Film.On && !Bot.On && !Web.Busy && Input.GetKeyDown(k);
        public static bool RawHeld(KeyCode k) => k != KeyCode.None && !Film.On && !Bot.On && !Web.Busy && Input.GetKey(k);
#endif

        // ---------- chuột (toạ độ theo tấm UI 640x360) ----------
        public static Rect view = new Rect(0, 0, 640, 360); // khung hình game trên màn hình (toạ độ GUI, gốc trên trái), Game đặt ở OnGUI

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        public static bool MouseHeld => !Shot.On && Mouse.current != null && Mouse.current.leftButton.isPressed;
        static Vector2 RawMouse => Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1, -1);
        public static bool Click => fake != null || !Shot.On && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        public static bool fakeHeld; // bài tự thử: giả đang đè chuột
        public static bool MouseHeld => fakeHeld || !Shot.On && (Pad.On ? Pad.Pressed : Input.GetMouseButton(0));
        static Vector2 RawMouse => Input.mousePosition;
        public static bool Click => fake != null || !Shot.On && !Web.Busy && (Pad.On ? Pad.Click : Input.GetMouseButtonDown(0));
        public static Vector2Int? fake; // Shot.cs: giả một cú bấm chuột
#endif

        // vị trí chuột trên tấm 640x360; (-999,-999) nếu nằm ngoài khung game
        public static Vector2Int Mouse2
        {
            get
            {
                if (fake != null) return fake.Value;
                if (Shot.On && Shot.Tro != null) return Shot.Tro.Value;
                if (Film.On || Bot.On) return new Vector2Int(-999, -999);
                if (Pad.On) return Pad.At;
                var m = RawMouse;
                float gx = m.x, gy = Screen.height - m.y;
                if (view.width < 1 || !view.Contains(new Vector2(gx, gy))) return new Vector2Int(-999, -999);
                return new Vector2Int(Mathf.FloorToInt((gx - view.x) / view.width * 640), Mathf.FloorToInt((gy - view.y) / view.height * 360));
            }
        }

        public static bool Over(RectInt r) { var p = Mouse2; return r.Contains(p); }
        public static bool ClickIn(RectInt r) => Click && Over(r);
        // nút nhỏ trên bản đồ: ngón tay to hơn con trỏ nên nới ra
        public static bool Hit(RectInt r, Vector2Int p) { int m = Pad.On ? 12 : 0; return new RectInt(r.x - m, r.y - m, r.width + 2 * m, r.height + 2 * m).Contains(p); }

        public static int DigitDown()
        {
            if (Down(K.N1)) return 0;
            if (Down(K.N2)) return 1;
            if (Down(K.N3)) return 2;
            if (Down(K.N4)) return 3;
            if (Down(K.N5)) return 4;
            if (Down(K.N6)) return 5;
            if (Down(K.N7)) return 6;
            if (Down(K.N8)) return 7;
            if (Down(K.N9)) return 8;
            return -1;
        }
    }
}
