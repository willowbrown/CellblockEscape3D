using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PrisonBreak
{
    public class ScoreEntry { public string Name; public int Score, Level, Diff; public bool Won; }

    /// <summary>Top-10 local high score table, kept in PlayerPrefs.</summary>
    public static class HighScores
    {
        public const int Max = 10;
        const string Key = "highscores";

        public static List<ScoreEntry> Load()
        {
            var list = new List<ScoreEntry>();
            foreach (var row in PlayerPrefs.GetString(Key, "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = row.Split('|');
                if (f.Length < 5 || !int.TryParse(f[1], out int sc) || !int.TryParse(f[2], out int lv) || !int.TryParse(f[3], out int df)) continue;
                list.Add(new ScoreEntry { Name = f[0], Score = sc, Level = lv, Diff = Mathf.Clamp(df, 0, 2), Won = f[4] == "1" });
            }
            return list;
        }

        /// <summary>Adds a run; returns its 0-based rank in the table, or -1 if it did not make the top 10.</summary>
        public static int Submit(string name, int score, int level, int diff, bool won)
        {
            if (score <= 0) return -1;
            var list = Load();
            var e = new ScoreEntry { Name = name.Replace("|", "").Replace(";", ""), Score = score, Level = level, Diff = diff, Won = won };
            int at = list.FindIndex(x => x.Score < score);
            if (at < 0) at = list.Count;
            list.Insert(at, e);
            if (list.Count > Max) list.RemoveRange(Max, list.Count - Max);
            var sb = new StringBuilder();
            foreach (var x in list) sb.Append(x.Name).Append('|').Append(x.Score).Append('|').Append(x.Level).Append('|').Append(x.Diff).Append('|').Append(x.Won ? 1 : 0).Append(';');
            PlayerPrefs.SetString(Key, sb.ToString()); PlayerPrefs.Save();
            return at < Max ? at : -1;
        }
    }
}
