using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace HorseRacer
{
    /// <summary>Keyboard input that works with either the legacy Input Manager or the new Input System.</summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static Keyboard K { get { return Keyboard.current; } }
        static bool Held(Key a) { return K != null && K[a].isPressed; }
        static bool Down(Key a) { return K != null && K[a].wasPressedThisFrame; }

        public static bool Accelerate { get { return Held(Key.W) || Held(Key.UpArrow); } }
        public static bool Brake { get { return Held(Key.S) || Held(Key.DownArrow); } }
        public static bool Left { get { return Held(Key.A) || Held(Key.LeftArrow); } }
        public static bool Right { get { return Held(Key.D) || Held(Key.RightArrow); } }
        public static bool Jump { get { return Down(Key.Space); } }
        public static bool JumpHeld { get { return Held(Key.Space); } }
        public static bool Confirm { get { return Down(Key.Enter) || Down(Key.NumpadEnter) || Down(Key.Space); } }
        public static bool Back { get { return Down(Key.Backspace); } }
        public static bool Pause { get { return Down(Key.Escape); } }
        public static bool ToggleMusic { get { return Down(Key.M); } }
        public static bool Restart { get { return Down(Key.R); } }
        public static bool Horn { get { return Down(Key.H); } }
        public static bool ToggleCrt { get { return Down(Key.C); } }
        public static bool MenuUp { get { return Down(Key.W) || Down(Key.UpArrow); } }
        public static bool MenuDown { get { return Down(Key.S) || Down(Key.DownArrow); } }
        public static bool MenuLeft { get { return Down(Key.A) || Down(Key.LeftArrow); } }
        public static bool MenuRight { get { return Down(Key.D) || Down(Key.RightArrow); } }
#else
        public static bool Accelerate { get { return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow); } }
        public static bool Brake { get { return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow); } }
        public static bool Left { get { return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow); } }
        public static bool Right { get { return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow); } }
        public static bool Jump { get { return Input.GetKeyDown(KeyCode.Space); } }
        public static bool JumpHeld { get { return Input.GetKey(KeyCode.Space); } }
        public static bool Confirm { get { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space); } }
        public static bool Back { get { return Input.GetKeyDown(KeyCode.Backspace); } }
        public static bool Pause { get { return Input.GetKeyDown(KeyCode.Escape); } }
        public static bool ToggleMusic { get { return Input.GetKeyDown(KeyCode.M); } }
        public static bool Restart { get { return Input.GetKeyDown(KeyCode.R); } }
        public static bool Horn { get { return Input.GetKeyDown(KeyCode.H); } }
        public static bool ToggleCrt { get { return Input.GetKeyDown(KeyCode.C); } }
        public static bool MenuUp { get { return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow); } }
        public static bool MenuDown { get { return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow); } }
        public static bool MenuLeft { get { return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow); } }
        public static bool MenuRight { get { return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow); } }
#endif
    }

    /// <summary>Best race times, stored in PlayerPrefs.</summary>
    public static class Records
    {
        const string Key = "HorsePower_Times";
        const int Max = 5;

        public static System.Collections.Generic.List<float> Load()
        {
            var list = new System.Collections.Generic.List<float>();
            string s = PlayerPrefs.GetString(Key, "");
            foreach (var part in s.Split(';'))
            {
                float v;
                if (float.TryParse(part, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0)
                    list.Add(v);
            }
            list.Sort();
            return list;
        }

        /// <summary>Adds a time; returns its rank (0 = new best) or -1 if it didn't make the table.</summary>
        public static int Add(float time)
        {
            var list = Load();
            list.Add(time);
            list.Sort();
            int rank = list.IndexOf(time);
            if (list.Count > Max) list.RemoveRange(Max, list.Count - Max);
            var parts = new string[list.Count];
            for (int i = 0; i < list.Count; i++) parts[i] = list[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Key, string.Join(";", parts));
            PlayerPrefs.Save();
            return rank < Max ? rank : -1;
        }

        public static string Format(float t)
        {
            if (t < 0) t = 0;
            int m = (int)(t / 60f);
            float s = t - m * 60;
            int cs = (int)((s - (int)s) * 100);
            return string.Format("{0}'{1:00}\"{2:00}", m, (int)s, cs);
        }
    }
}
