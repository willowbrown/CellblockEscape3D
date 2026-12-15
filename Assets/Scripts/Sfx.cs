using System;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Tiny synthesized sound effects (no audio files).</summary>
    static class Sfx
    {
        const int Rate = 22050;
        static readonly System.Random rnd = new System.Random(3);
        static AudioSource src;
        static AudioClip zap, bite, sniper, pistol, shotgun, enemy, hurt, pickup, door, die, click, win, lose, fanfare, boom, pop;

        public static void Init(AudioSource s)
        {
            src = s;
            pistol = Clip(0.20f, t => (Noise() * 0.7f + MathF.Sin(t * 2 * MathF.PI * 140) * 0.5f) * MathF.Exp(-t * 24));
            shotgun = Clip(0.45f, t => (Noise() * 0.9f + MathF.Sin(t * 2 * MathF.PI * 70) * 0.6f) * MathF.Exp(-t * 9));
            enemy = Clip(0.22f, t => (Noise() * 0.5f + MathF.Sin(t * 2 * MathF.PI * 210) * 0.3f) * MathF.Exp(-t * 18) * 0.7f);
            hurt = Clip(0.28f, t => Saw(t * 95) * MathF.Exp(-t * 9) * 0.7f);
            pickup = Clip(0.22f, t => MathF.Sin(t * 2 * MathF.PI * (t < 0.09f ? 660 : 990)) * MathF.Exp(-t * 9) * 0.5f);
            door = Clip(0.40f, t => Noise() * MathF.Sin(t / 0.40f * MathF.PI) * 0.22f + MathF.Sin(t * 2 * MathF.PI * 55) * 0.2f * MathF.Sin(t / 0.40f * MathF.PI));
            die = Clip(0.45f, t => Saw(t * (210 - t * 300)) * MathF.Exp(-t * 6) * 0.6f);
            click = Clip(0.05f, t => Noise() * MathF.Exp(-t * 80) * 0.5f);
            win = Clip(0.9f, t => MathF.Sin(t * 2 * MathF.PI * (t < 0.2f ? 523 : t < 0.4f ? 659 : t < 0.6f ? 784 : 1047)) * MathF.Exp(-(t % 0.2f) * 6) * 0.5f);
            zap = Clip(0.30f, t => (Saw(t * (700 - t * 1800)) * 0.5f + Noise() * 0.25f) * MathF.Exp(-t * 7) * 0.8f);
            bite = Clip(0.20f, t => Saw(t * (260 - t * 500)) * MathF.Exp(-t * 12) * 0.7f);
            sniper = Clip(0.55f, t => (Noise() * 0.8f + MathF.Sin(t * 2 * MathF.PI * 55) * 0.8f) * MathF.Exp(-t * 7));
            lose = Clip(0.9f, t => Saw(t * (180 - t * 110)) * MathF.Exp(-t * 3) * 0.5f);
            fanfare = Clip(4.6f, Fan);
            boom = Clip(1.0f, t => (Noise() * 0.55f * MathF.Exp(-t * 5f) + MathF.Sin(t * 2 * MathF.PI * (95 - t * 55) ) * 0.8f * MathF.Exp(-t * 6f)) * 0.9f);
            pop = Clip(0.45f, t => (Noise() * 0.6f * MathF.Exp(-t * 12f) + MathF.Sin(t * 2 * MathF.PI * (500 + 900 * MathF.Exp(-t * 20f))) * 0.4f * MathF.Exp(-t * 14f)) * 0.8f);
        }

        static float Noise() => (float)(rnd.NextDouble() * 2 - 1);
        static float Saw(float p) => (p - MathF.Floor(p)) * 2 - 1;

        static AudioClip Clip(float seconds, Func<float, float> f)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f) * 0.7f;
            var c = AudioClip.Create("sfx", d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static void Play(AudioClip c) { if (src != null && c != null) src.PlayOneShot(c); }
        static void Play(AudioClip c, float vol) { if (src != null && c != null) src.PlayOneShot(c, vol); }

        // victory fanfare: a brassy "ta-ta-ta-taaa" melody over a held C major chord
        static readonly (float t, float d, float f)[] FanNotes =
        {
            (0.00f, 0.15f, 523.25f), (0.18f, 0.15f, 523.25f), (0.36f, 0.15f, 523.25f), (0.54f, 0.55f, 523.25f),
            (1.15f, 0.55f, 415.30f), (1.75f, 0.55f, 466.16f), (2.35f, 0.30f, 523.25f), (2.70f, 0.18f, 466.16f), (2.90f, 1.60f, 523.25f),
        };
        static float Fan(float t)
        {
            float s = 0;
            foreach (var n in FanNotes)
            {
                float u = t - n.t; if (u < 0 || u > n.d + 0.25f) continue;
                float env = MathF.Min(1f, u / 0.025f) * (u < n.d ? 1f : MathF.Max(0f, 1f - (u - n.d) / 0.25f)) * (0.8f + 0.2f * MathF.Exp(-u * 3f));
                float ph = u * n.f;
                s += (Saw(ph) * 0.45f + MathF.Sin(ph * 2 * MathF.PI) * 0.5f + Saw(ph * 2f) * 0.15f) * env * 0.5f;
                if (n.t > 2.8f) s += (Saw(u * n.f * 1.25f) * 0.25f + Saw(u * n.f * 1.5f) * 0.25f + Saw(u * n.f * 0.5f) * 0.3f) * env * 0.35f;   // chord + bass
            }
            if (t > 2.9f) s += MathF.Sin(t * 2 * MathF.PI * 1046.5f) * 0.12f * MathF.Max(0f, 1f - (t - 2.9f) / 1.7f);
            return s;
        }

        public static void Zap() => Play(zap);
        public static void Bite() => Play(bite);
        public static void Sniper() => Play(sniper);
        public static void Pistol() => Play(pistol);
        public static void Shotgun() => Play(shotgun);
        public static void EnemyShot() => Play(enemy);
        public static void Hurt() => Play(hurt);
        public static void Pickup() => Play(pickup);
        public static void Door() => Play(door);
        public static void Die() => Play(die);
        public static void Click() => Play(click);
        public static void Win() => Play(win);
        public static void Fanfare() => Play(fanfare, 1f);
        public static void Boom() => Play(boom, 0.45f);
        public static void Pop() => Play(pop, 0.4f);
        public static void Lose() => Play(lose);
    }
}
