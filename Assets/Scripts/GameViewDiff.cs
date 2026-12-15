using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Difficulty picker on the title screen (Easy / Normal / Hard).</summary>
    public partial class GameView
    {
        static readonly string[] DiffInfo =
        {
            "Weaker enemies, they hit softer, and more health and ammo from pickups.",
            "The standard game.",
            "Tougher enemies that hit harder, and fewer health and ammo from pickups.",
        };

        Rect DiffRect(int i, float s) => new Rect(Screen.width / 2f + (i - 1) * 170 * s - 75 * s, 505 * s, 150 * s, 42 * s);

        void SetDifficulty(int d)
        {
            d = Mathf.Clamp(d, 0, 2);
            if (d == Game.Diff) return;
            Game.Diff = d; PlayerPrefs.SetInt("difficulty", d); PlayerPrefs.Save(); Sfx.Click();
        }

        /// <summary>Returns the difficulty button clicked this frame, or -1.</summary>
        int DiffClick(bool click, float s)
        {
            if (!click) return -1;
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            for (int i = 0; i < 3; i++) if (DiffRect(i, s).Contains(m)) return i;
            return -1;
        }

        void DrawDifficulty(float s, float cx)
        {
            Txt("DIFFICULTY   (click, or LEFT / RIGHT)", cx, 476 * s, 17 * s, new Color(0.7f, 0.7f, 0.7f), TextAnchor.UpperCenter);
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            Color[] cols = { new Color(0.4f, 1f, 0.5f), new Color(1f, 0.84f, 0.1f), new Color(1f, 0.3f, 0.25f) };
            for (int i = 0; i < 3; i++)
            {
                var r = DiffRect(i, s);
                bool sel = i == Game.Diff, hov = r.Contains(m);
                Box(r.x, r.y, r.width, r.height, sel ? new Color(cols[i].r, cols[i].g, cols[i].b, 0.35f) : new Color(1, 1, 1, hov ? 0.2f : 0.08f));
                if (sel) { Box(r.x, r.y, r.width, 3 * s, cols[i]); Box(r.x, r.yMax - 3 * s, r.width, 3 * s, cols[i]); }
                Txt(Game.DiffNames[i], r.center.x, r.y + 7 * s, 24 * s, sel ? Color.white : new Color(0.75f, 0.75f, 0.75f), TextAnchor.UpperCenter);
            }
            Txt(DiffInfo[Game.Diff], cx, 557 * s, 18 * s, cols[Game.Diff], TextAnchor.UpperCenter);
        }
    }
}
