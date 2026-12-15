using System.Collections.Generic;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Victory fireworks on the "YOU ESCAPED" screen.</summary>
    public partial class GameView
    {
        sealed class Spark { public float x, y, vx, vy, life, max, size; public Color c; }
        sealed class Rocket { public float x, y, vy, targetY; public Color c; }

        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Rocket> rockets = new List<Rocket>();
        float fwT, fwNext;
        static readonly Color[] FwColors =
        {
            new Color(1f, 0.3f, 0.25f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 1f), new Color(0.45f, 1f, 0.4f),
            new Color(1f, 0.45f, 0.95f), new Color(1f, 0.6f, 0.15f), new Color(0.65f, 0.55f, 1f), new Color(1f, 1f, 1f),
        };

        void UpdateFireworks()
        {
            if (game == null) return;
            if (game.St != GState.Won) { if (sparks.Count > 0 || rockets.Count > 0 || fwT > 0) { sparks.Clear(); rockets.Clear(); fwT = 0; } return; }
            float dt = Time.deltaTime, sw = Screen.width, sh = Screen.height, s = sh / 720f;
            bool first = fwT == 0f;
            fwT += dt;
            if (first) { fwNext = 0f; for (int i = 0; i < 4; i++) Launch(sw, sh, 0.15f * i); }
            fwNext -= dt;
            if (fwNext <= 0f)
            {
                Launch(sw, sh, 0f);
                if (Random.value < 0.4f) Launch(sw, sh, 0.1f);
                fwNext = fwT < 5f ? Random.Range(0.12f, 0.35f) : Random.Range(0.35f, 0.9f);
            }
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i];
                r.y += r.vy * dt;
                if (r.y <= r.targetY) { Burst(r.x, r.y, r.c, s); rockets.RemoveAt(i); }
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var p = sparks[i];
                p.life -= dt;
                if (p.life <= 0) { sparks.RemoveAt(i); continue; }
                p.vy += 170f * s * dt; p.vx *= 1f - 0.8f * dt; p.vy *= 1f - 0.5f * dt;
                p.x += p.vx * dt; p.y += p.vy * dt;
            }
        }

        void Launch(float sw, float sh, float delayY)
        {
            var c = FwColors[Random.Range(0, FwColors.Length)];
            rockets.Add(new Rocket { x = Random.Range(0.12f, 0.88f) * sw, y = sh + delayY * 300f, vy = -Random.Range(0.75f, 1.05f) * sh, targetY = Random.Range(0.12f, 0.5f) * sh, c = c });
        }

        void Burst(float x, float y, Color c, float s)
        {
            if (Random.value < 0.5f) Sfx.Boom(); else Sfx.Pop();
            int n = Random.Range(90, 140);
            bool two = Random.value < 0.35f;
            var c2 = FwColors[Random.Range(0, FwColors.Length)];
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f, sp = Random.Range(0.55f, 1f) * (two && i % 2 == 0 ? 0.55f : 1f) * 300f * s;
                sparks.Add(new Spark { x = x, y = y, vx = Mathf.Cos(a) * sp, vy = Mathf.Sin(a) * sp, life = Random.Range(1.1f, 1.9f), max = 1.9f, size = Random.Range(4f, 7f) * s, c = two && i % 2 == 0 ? c2 : c });
            }
            sparks.Add(new Spark { x = x, y = y, vx = 0, vy = 0, life = 0.18f, max = 0.18f, size = 70f * s, c = Color.white });      // flash
        }

        void DrawFireworks(float s)
        {
            foreach (var r in rockets)
            {
                Box(r.x - 2 * s, r.y, 4 * s, 18 * s, new Color(1f, 0.85f, 0.4f, 0.35f));
                Box(r.x - 3 * s, r.y - 3 * s, 6 * s, 6 * s, new Color(1f, 0.95f, 0.7f, 1f));
            }
            foreach (var p in sparks)
            {
                float a = Mathf.Clamp01(p.life / p.max * 1.3f);
                if (p.size > 20f * s) { Box(p.x - p.size / 2, p.y - p.size / 2, p.size, p.size, new Color(1, 1, 1, 0.35f * (p.life / p.max))); continue; }
                var col = new Color(p.c.r, p.c.g, p.c.b, a);
                Box(p.x - p.size / 2, p.y - p.size / 2, p.size, p.size, col);
                Box(p.x - p.vx * 0.035f - p.size / 3, p.y - p.vy * 0.035f - p.size / 3, p.size * 0.66f, p.size * 0.66f, new Color(col.r, col.g, col.b, a * 0.45f));
            }
        }
    }
}
