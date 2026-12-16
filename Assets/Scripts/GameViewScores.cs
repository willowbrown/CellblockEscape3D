using UnityEngine;

namespace PrisonBreak
{
    /// <summary>High score table: recording runs and drawing the table.</summary>
    public partial class GameView
    {
        bool showScores, runSaved;
        int lastRank = -1;

        Rect ScoresRect(float s) => new Rect(20 * s, 18 * s, 230 * s, 34 * s);

        bool ScoresClick(bool click, float s)
        {
            if (!click) return false;
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return ScoresRect(s).Contains(m);
        }

        /// <summary>Records the current run once (win, ending the run from pause, or quitting the game).</summary>
        void SubmitRun(bool won)
        {
            if (runSaved || game.Score <= 0 || string.IsNullOrWhiteSpace(PlayerName)) return;
            runSaved = true;
            lastRank = HighScores.Submit(PlayerName, game.Score, game.Level + 1, Game.Diff, won);
        }

        void OnApplicationQuit()
        {
            if (game != null && !shotMode && (game.St == GState.Playing || game.St == GState.Paused || game.St == GState.Dead || game.St == GState.LevelDone)) SubmitRun(false);
        }

        void DrawScoresButton(float s)
        {
            var r = ScoresRect(s);
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            Box(r.x, r.y, r.width, r.height, new Color(1, 1, 1, r.Contains(m) ? 0.25f : 0.1f));
            Txt("HIGH SCORES  (F2)", r.center.x, r.y + 6 * s, 19 * s, Color.white, TextAnchor.UpperCenter);
        }

        void DrawScoreTable(float s, float cx, float sw, float sh)
        {
            Box(0, 0, sw, sh, new Color(0, 0, 0, 0.93f));
            Txt("HIGH SCORES", cx, 40 * s, 52 * s, new Color(1f, 0.84f, 0.1f), TextAnchor.UpperCenter);
            var list = HighScores.Load();
            var dim = new Color(0.6f, 0.6f, 0.6f);
            float hy = 118 * s;
            Txt("#", cx - 330 * s, hy, 17 * s, dim);
            Txt("NAME", cx - 290 * s, hy, 17 * s, dim);
            Txt("SCORE", cx + 70 * s, hy, 17 * s, dim, TextAnchor.UpperRight);
            Txt("LEVEL", cx + 130 * s, hy, 17 * s, dim);
            Txt("MODE", cx + 220 * s, hy, 17 * s, dim);
            if (list.Count == 0) Txt("No scores yet. Escape to get on the board.", cx, 300 * s, 24 * s, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter);
            Color[] cols = { new Color(0.4f, 1f, 0.5f), new Color(1f, 0.84f, 0.1f), new Color(1f, 0.3f, 0.25f) };
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                float y = (150 + i * 42) * s;
                var c = i == lastRank ? new Color(1f, 0.84f, 0.1f) : Color.white;
                if (i == lastRank) Box(cx - 345 * s, y - 4 * s, 690 * s, 38 * s, new Color(1f, 0.84f, 0.1f, 0.15f));
                Txt((i + 1).ToString(), cx - 330 * s, y, 24 * s, c);
                Txt(e.Name, cx - 290 * s, y, 24 * s, c);
                Txt(e.Score.ToString("N0"), cx + 70 * s, y, 24 * s, c, TextAnchor.UpperRight);
                Txt(e.Won ? "ESCAPED" : e.Level + "/" + Game.LevelCount, cx + 130 * s, y, 22 * s, e.Won ? new Color(0.4f, 1f, 0.5f) : c);
                Txt(Game.DiffNames[e.Diff], cx + 220 * s, y, 22 * s, cols[e.Diff]);
            }
            Txt("Click or press ESC to go back", cx, sh - 50 * s, 20 * s, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter);
        }
    }
}
