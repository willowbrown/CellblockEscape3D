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
        static AudioClip zap, bite, sniper, pistol, shotgun, enemy, hurt, pickup, door, die, click, win, lose;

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
        public static void Lose() => Play(lose);
    }
}
