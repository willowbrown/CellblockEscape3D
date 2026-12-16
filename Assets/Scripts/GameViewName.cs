using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Player name entry on the title screen, and the full screen toggle.</summary>
    public partial class GameView
    {
        public const int MaxName = 16;
        public static string PlayerName = "";
        float nameWarnT;

        void InitName() { PlayerName = PlayerPrefs.GetString("playername", ""); }

        // ---- name -----------------------------------------------------------------------
        Rect NameRect(float s) => new Rect(Screen.width / 2f - 190 * s, 244 * s, 380 * s, 40 * s);

        /// <summary>Reads typed characters into the name box (title screen only).</summary>
        void TypeName()
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b') { if (PlayerName.Length > 0) PlayerName = PlayerName.Substring(0, PlayerName.Length - 1); }
                else if (PlayerName.Length < MaxName && (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == '\''))
                    PlayerName += c;
            }
        }

        /// <summary>Starts the game if a name has been entered, otherwise nudges the player to type one.</summary>
        void TryStart()
        {
            PlayerName = PlayerName.Trim();
            if (PlayerName.Length == 0) { nameWarnT = Time.time + 1.6f; Sfx.Click(); return; }
            PlayerPrefs.SetString("playername", PlayerName); PlayerPrefs.Save();
            StartGame();
        }

        void DrawName(float s, float cx)
        {
            var r = NameRect(s);
            bool warn = Time.time < nameWarnT;
            Txt(warn ? "PLEASE ENTER YOUR NAME" : "PRISONER NAME  (type it, then press ENTER)", cx, r.y - 24 * s, 17 * s,
                warn ? new Color(1f, 0.35f, 0.25f) : new Color(0.7f, 0.7f, 0.7f), TextAnchor.UpperCenter);
            Box(r.x, r.y, r.width, r.height, new Color(1, 1, 1, 0.12f));
            var edge = warn ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.84f, 0.1f);
            Box(r.x, r.yMax - 3 * s, r.width, 3 * s, edge);
            string shown = PlayerName + (((int)(Time.time * 2)) % 2 == 0 ? "_" : " ");
            Txt(shown, cx, r.y + 6 * s, 26 * s, Color.white, TextAnchor.UpperCenter);
        }

        // ---- full screen ----------------------------------------------------------------
        static bool IsFull => Screen.fullScreenMode != FullScreenMode.Windowed;

        void ToggleFullscreen()
        {
            if (IsFull) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else
            {
                var d = Display.main;
                Screen.SetResolution(d.systemWidth, d.systemHeight, FullScreenMode.FullScreenWindow);
            }
            Sfx.Click();
        }

        Rect FsRect(float s) => new Rect(Screen.width - 230 * s, 18 * s, 210 * s, 34 * s);

        bool FsClick(bool click, float s)
        {
            if (!click) return false;
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return FsRect(s).Contains(m);
        }

        void DrawFsButton(float s)
        {
            var r = FsRect(s);
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            Box(r.x, r.y, r.width, r.height, new Color(1, 1, 1, r.Contains(m) ? 0.25f : 0.1f));
            Txt(IsFull ? "WINDOWED  (F11)" : "FULL SCREEN  (F11)", r.center.x, r.y + 6 * s, 19 * s, Color.white, TextAnchor.UpperCenter);
        }
    }
}
