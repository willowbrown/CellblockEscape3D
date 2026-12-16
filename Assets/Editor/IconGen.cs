using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Draws the game icon procedurally (a barred arched window, one bar bent apart, sunrise behind it),
    /// assigns it as the player icon and writes installer/icon.ico for the installer.</summary>
    public static class IconGen
    {
        static bool InWindow(float x, float y, float grow)
        {
            if (x > 0.22f - grow && x < 0.78f + grow && y > 0.17f - grow && y < 0.60f) return true;
            float dx = x - 0.5f, dy = y - 0.60f;
            return dx * dx + dy * dy < (0.28f + grow) * (0.28f + grow);
        }

        static Color Shade(float x, float y)
        {
            // background stone wall
            Color bg = Color.Lerp(new Color(0.20f, 0.16f, 0.17f), new Color(0.07f, 0.07f, 0.10f), y);
            float brick = ((int)(y * 9) % 2 == 0 ? Mathf.Repeat(x * 6f, 1f) : Mathf.Repeat(x * 6f + 0.5f, 1f));
            if (Mathf.Repeat(y * 9f, 1f) < 0.05f || brick < 0.03f) bg *= 0.8f;
            Color c = bg;

            if (InWindow(x, y, 0f))
            {
                // sunrise sky
                float t = Mathf.InverseLerp(0.17f, 0.88f, y);
                c = Color.Lerp(new Color(1f, 0.42f, 0.08f), new Color(1f, 0.85f, 0.35f), Mathf.Pow(1 - t, 1.4f));
                c = Color.Lerp(new Color(0.55f, 0.18f, 0.25f), c, Mathf.SmoothStep(0f, 1f, 1.25f - t * 1.2f));
                float sd = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.36f) * (y - 0.36f));
                c = Color.Lerp(c, new Color(1f, 0.97f, 0.8f), Mathf.Clamp01(1f - sd / 0.13f) > 0 ? 1f : 0f);
                c += new Color(1f, 0.6f, 0.2f) * Mathf.Clamp01(0.5f - sd) * 0.35f;
                // bars
                float[] bx = { 0.30f, 0.40f, 0.50f, 0.60f, 0.70f };
                for (int i = 0; i < bx.Length; i++)
                {
                    float px = bx[i];
                    if (i == 2) { if (y > 0.30f && y < 0.74f) continue; }            // middle bar sawn away
                    if (i == 1 || i == 3)                                             // neighbours bent apart
                        if (y > 0.30f && y < 0.74f) px += (i == 1 ? -1 : 1) * 0.055f * Mathf.Sin((y - 0.30f) / 0.44f * Mathf.PI);
                    float d = Mathf.Abs(x - px);
                    if (d < 0.020f)
                    {
                        float hi = Mathf.Clamp01((0.010f - (x - px)) / 0.02f);
                        c = Color.Lerp(new Color(0.06f, 0.06f, 0.08f), new Color(0.45f, 0.47f, 0.52f), hi * 0.7f);
                    }
                }
                // cross-bar
                if (Mathf.Abs(y - 0.24f) < 0.014f) c = new Color(0.12f, 0.12f, 0.15f);
            }
            else if (InWindow(x, y, 0.028f))
            {
                float lit = Mathf.Clamp01(1.2f - y * 1.4f);
                c = Color.Lerp(new Color(0.32f, 0.33f, 0.38f), new Color(0.62f, 0.60f, 0.58f), lit);
            }
            return c;
        }

        static Color Pixel(float u, float v)
        {
            // rounded-square mask
            float r = 0.17f, ax = Mathf.Abs(u - 0.5f) - (0.5f - r), ay = Mathf.Abs(v - 0.5f) - (0.5f - r);
            float d = Mathf.Sqrt(Mathf.Max(ax, 0) * Mathf.Max(ax, 0) + Mathf.Max(ay, 0) * Mathf.Max(ay, 0)) - r;
            if (d > 0) return new Color(0, 0, 0, 0);
            Color c = Shade(u, v);
            if (d > -0.012f) c = Color.Lerp(c, new Color(1f, 0.45f, 0.1f), 0.85f);      // orange rim
            return new Color(c.r, c.g, c.b, 1f);
        }

        public static Texture2D Render(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            const int ss = 3;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            var p = Pixel((x + (sx + 0.5f) / ss) / size, (y + (sy + 0.5f) / ss) / size);
                            r += p.r * p.a; g += p.g * p.a; b += p.b * p.a; a += p.a;
                        }
                    t.SetPixel(x, y, a > 0 ? new Color(r / a, g / a, b / a, a / (ss * ss)) : new Color(0, 0, 0, 0));
                }
            t.Apply();
            return t;
        }

        public static void Apply()
        {
            Directory.CreateDirectory("Assets/Icon");
            var big = Render(512);
            File.WriteAllBytes("Assets/Icon/icon.png", big.EncodeToPNG());
            Object.DestroyImmediate(big);
            AssetDatabase.ImportAsset("Assets/Icon/icon.png", ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath("Assets/Icon/icon.png");
            imp.textureType = TextureImporterType.Default; imp.alphaIsTransparency = true; imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { tex, tex, tex, tex, tex, tex, tex, tex }, IconKind.Application);

            // installer/icon.ico  (a PNG-compressed 256x256 icon)
            var small = Render(256);
            byte[] png = small.EncodeToPNG(); Object.DestroyImmediate(small);
            Directory.CreateDirectory("installer");
            using (var fs = File.Create("installer/icon.ico"))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);
                w.Write((byte)0); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32); w.Write(png.Length); w.Write(22);
                w.Write(png);
            }
        }

        [MenuItem("Cellblock Escape/Generate icon")]
        public static void Generate() { Apply(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    }
}
