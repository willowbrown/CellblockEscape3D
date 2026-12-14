using System.Collections.Generic;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>
    /// Procedurally painted texture images for characters: faces, skin, fabric, camo, fur, leather, metal.
    /// If you drop your own pictures into Assets/Resources/Faces (e.g. guard.png, riot.png, boss_3.png)
    /// they are used instead of the painted ones. A face image is wrapped around the head: put the face in
    /// the horizontal centre of the picture.
    /// </summary>
    static class Skins
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static readonly Color32[] SkinTones =
        {
            new Color32(236, 190, 160, 255), new Color32(222, 172, 136, 255), new Color32(198, 146, 108, 255),
            new Color32(160, 108, 76, 255),  new Color32(120, 80, 56, 255),   new Color32(246, 208, 184, 255),
        };

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static float Noise(float x, float y, int s) => Mathf.PerlinNoise(x + s * 31.7f, y + s * 17.3f);

        static Texture2D Finish(Color32[] px, int w, int h, bool repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.Apply();
            return t;
        }

        static Color32 C(float r, float g, float b) => new Color32((byte)Mathf.Clamp(r * 255, 0, 255), (byte)Mathf.Clamp(g * 255, 0, 255), (byte)Mathf.Clamp(b * 255, 0, 255), 255);

        static Texture2D Custom(string name)
        {
            var t = Resources.Load<Texture2D>("Faces/" + name);
            return t;
        }

        // ------------------------------------------------------------------ real photos
        static readonly Dictionary<string, Texture2D> photoCache = new Dictionary<string, Texture2D>();

        public static bool HasPhoto(string key, int variant, out Color hair)
        {
            hair = Color.gray;
            var p = LoadPhoto(key, variant);
            if (p == null) return false;
            Color a = Color.black; int n = 0;
            for (int i = 0; i < 9; i++) { a += p.GetPixelBilinear(0.42f + 0.02f * i, 0.9f); n++; }
            hair = a / n; hair.a = 1;
            return true;
        }

        static Texture2D LoadPhoto(string key, int variant)
        {
            string pk = key + "|" + variant;
            if (photoCache.TryGetValue(pk, out var hit)) return hit;
            var res = LoadPhotoRaw(key, variant);
            photoCache[pk] = res;
            return res;
        }

        static Texture2D LoadPhotoRaw(string key, int variant)
        {
            try
            {
                string dir = System.IO.Path.Combine(Application.streamingAssetsPath, "Faces");
                if (!System.IO.Directory.Exists(dir)) return null;
                var files = new List<string>();
                foreach (var f in System.IO.Directory.GetFiles(dir))
                {
                    string n = System.IO.Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                    string ext = System.IO.Path.GetExtension(f).ToLowerInvariant();
                    if ((ext != ".png" && ext != ".jpg" && ext != ".jpeg") || n == "readme") continue;
                    if (n == key || (n.StartsWith(key + "_") && int.TryParse(n.Substring(key.Length + 1), out _))) files.Add(f);
                }
                if (files.Count == 0) return null;
                files.Sort();
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                return t.LoadImage(System.IO.File.ReadAllBytes(files[variant % files.Count])) ? t : null;
            }
            catch { return null; }
        }

        /// <summary>Skin colour of the person in the photo (cheek/forehead average), brightened so it matches the face under the unlit material.</summary>
        public static Color PhotoSkin(Texture2D photo, Color tone)
        {
            Color avg = Color.black; int cnt = 0;
            for (int i = 0; i < 24; i++) { avg += photo.GetPixelBilinear(0.38f + 0.24f * (i % 6) / 5f, 0.42f + 0.2f * (i / 6) / 3f); cnt++; }
            avg /= cnt; avg.a = 1;
            Color c = Color.Lerp(tone, avg, 0.97f);
            float gain = Mathf.Clamp(0.5f / Mathf.Max(0.05f, c.grayscale), 1f, 2.2f);
            var lit = new Color(Mathf.Clamp01(c.r * gain), Mathf.Clamp01(c.g * gain), Mathf.Clamp01(c.b * gain), 1f);
            return Color.Lerp(new Color(lit.grayscale, lit.grayscale, lit.grayscale, 1f), lit, 0.72f);
        }

        public static bool TryPhotoSkin(string key, int variant, Color32 tone, out Color skin)
        {
            skin = Color.gray; var p = LoadPhoto(key, variant);
            if (p == null) return false;
            skin = PhotoSkin(p, tone); return true;
        }

        /// <summary>Wraps an ordinary front-facing portrait photo onto the front of the head.</summary>
        static Texture2D PhotoFace(Texture2D photo, Color32 tone)
        {
            const int W = 1536, H = 768;
            var px = new Color32[W * H];
            Color baseC = PhotoSkin(photo, tone);
            float aspect = photo.height / (float)photo.width;
            const float halfU = 0.2f;
            float phiMax = halfU * 2f * Mathf.PI;
            bool tight = aspect <= 1.25f;                                // already a tight face crop (recommended: square)
            float halfV = halfU * W / H * (tight ? 1.0f : 1.3f);
            float vc = tight ? -0.02f : 0.02f;
            float cropW = tight ? 1f : 0.62f, cropH = tight ? 1f : 0.62f / aspect * 1.3f;
            if (!tight && aspect < 1f) { cropH = 0.62f; cropW = cropH * aspect / 1.3f; }
            float vMid = tight ? 0.5f : 0.58f;
            // auto-levels so dark, moody photos still read clearly on the head
            var lums = new List<float>();
            for (int iy = 0; iy < 20; iy++) for (int ix = 0; ix < 20; ix++)
            {
                var q = photo.GetPixelBilinear(0.5f + (ix / 19f - 0.5f) * cropW * 0.6f, vMid + (iy / 19f - 0.5f) * cropH * 0.7f);
                lums.Add(q.grayscale);
            }
            lums.Sort();
            float lo = lums[12], hi = Mathf.Max(lums[388], lo + 0.1f);
            float meanN = 0f; foreach (var lv in lums) meanN += Mathf.Clamp01((lv - lo) / (hi - lo)) ;
            meanN = Mathf.Clamp(meanN / lums.Count * 0.88f + 0.08f, 0.15f, 0.85f);
            float gam = Mathf.Clamp(Mathf.Log(0.56f) / Mathf.Log(meanN), 0.35f, 1.3f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W - 0.5f, v = (y + 0.5f) / H - 0.5f;
                    float shade = 1f - Mathf.Abs(u) * 0.5f;
                    Color c = baseC * shade;
                    float phi = u * 2f * Mathf.PI;
                    float px01 = Mathf.Sin(phi) / Mathf.Sin(phiMax);           // planar (cylindrical) projection
                    float py01 = (v - vc) / halfV;
                    float r = Mathf.Sqrt(px01 * px01 + py01 * py01 * 0.6f);
                    if (Mathf.Abs(phi) < phiMax && Mathf.Abs(py01) < 1f)
                    {
                        float m = 1f - Mathf.SmoothStep(0.86f, 1f, Mathf.Max(r, Mathf.Abs(px01) * 0.97f));
                        var s = photo.GetPixelBilinear(0.5f + px01 * 0.5f * cropW, vMid + py01 * 0.5f * cropH);
                        float L0 = Mathf.Max(0.02f, s.grayscale);
                        float L1 = Mathf.Pow(Mathf.Clamp01((L0 - lo) / (hi - lo) * 0.88f + 0.08f), gam);
                        L1 = Mathf.Clamp01((L1 - 0.5f) * 1.25f + 0.55f);
                        float kk = Mathf.Min(L1 / L0, 3.5f);                 // change brightness only, keep the photo colours
                        s = new Color(Mathf.Clamp01(s.r * kk), Mathf.Clamp01(s.g * kk), Mathf.Clamp01(s.b * kk));
                        s = Color.Lerp(new Color(L1, L1, L1), s, 0.72f);                 // brightening inflates saturation, which turned everyone orange-brown
                        c = Color.Lerp(c, s * shade, m);
                    }
                    c.a = 1; px[y * W + x] = c;
                }
            var t = Finish(px, W, H, false);
            t.wrapMode = TextureWrapMode.Repeat;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dumpfaces") >= 0) System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, "face_" + photo.GetHashCode() + ".png"), t.EncodeToPNG());
            return t;
        }

        // ---------------------------------------------------------------- face
        /// <summary>Face painted onto an equirectangular head image (centre of the image = the front).</summary>
        public static Texture2D Face(string key, int toneIdx, int variant, Color32 eye, bool beard, bool scar, bool female = false)
        {
            string ck = $"face_{key}_{toneIdx}_{variant}_{beard}_{scar}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            var photo = LoadPhoto(key, variant);
            if (photo != null) { var pf = PhotoFace(photo, SkinTones[toneIdx % SkinTones.Length]); cache[ck] = pf; return pf; }
            var custom = Custom(key);
            if (custom != null) { cache[ck] = custom; return custom; }

            const int W = 512, H = 256;
            var px = new Color32[W * H];
            Color skin = SkinTones[toneIdx % SkinTones.Length];
            Color eyeC = eye;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;       // v: 0 bottom .. 1 top
                    float du = u - 0.5f;                                // horizontal offset from face centre (0..±0.5)
                    float dv = v - 0.5f;
                    // base skin with soft shading and mottling
                    float mott = Noise(u * 40f, v * 20f, variant) * 0.12f + Noise(u * 160f, v * 80f, variant + 3) * 0.05f;
                    float shade = 1f - Mathf.Abs(du) * 0.5f - Mathf.Max(0, 0.5f - v) * 0.12f;
                    var col = skin * (shade + mott - 0.06f);
                    // cheeks flush, nose/forehead highlights
                    col = Color.Lerp(col, new Color(0.85f, 0.45f, 0.4f), 0.16f * Mathf.Exp(-(Sq(Mathf.Abs(du) - 0.055f) / 0.0009f + Sq(v - 0.46f) / 0.003f)));
                    col += new Color(1, 1, 0.9f) * 0.06f * Mathf.Exp(-(Sq(du) / 0.0006f + Sq(v - 0.62f) / 0.004f));
                    // eye sockets
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ex = du - side * 0.038f, ey = v - 0.575f;
                        float sock = Mathf.Exp(-(Sq(ex) / 0.0006f + Sq(ey) / 0.0004f));
                        col = Color.Lerp(col, skin * 0.55f, 0.35f * sock);
                        // eyeball
                        float e2 = Sq(ex / 0.0235f) + Sq(ey / 0.0125f);
                        if (false && e2 < 1f)
                        {
                            var white = new Color(0.93f, 0.9f, 0.88f) * (0.85f + 0.15f * (1 - e2));
                            float ir = Mathf.Sqrt(Sq(ex - side * -0.0f) + Sq(ey * 1.6f));
                            if (ir < 0.0105f)
                            {
                                white = Color.Lerp(eyeC * (0.6f + 0.6f * (ir / 0.0105f)), eyeC * 1.25f, Noise(ex * 900f, ey * 900f, 5) * 0.6f);
                                if (ir < 0.0048f) white = new Color(0.03f, 0.03f, 0.04f);
                                if (ex > -0.003f && ex < 0.001f && ey > 0.001f && ey < 0.004f) white = Color.white;   // catch-light
                            }
                            // upper lid shadow
                            white *= 1f - 0.55f * Mathf.Clamp01((ey - 0.004f) / 0.009f);
                            col = white;
                        }
                        // lid line and lashes
                        float lid = Mathf.Abs(Sq(ex / 0.0255f) + Sq((ey - 0.001f) / 0.0145f) - 1f);
                        if (lid < 0.16f && ey > -0.003f) col = Color.Lerp(col, new Color(0.08f, 0.05f, 0.05f), 0.75f * (1f - lid / 0.16f));
                        // eyebrow
                        float by = v - (0.625f + 0.012f * Mathf.Abs(ex) * 10f * (side == 1 ? 1 : 1));
                        float bx = ex;
                        float bw = 0.034f;
                        if (Mathf.Abs(bx) < bw && Mathf.Abs(by - bx * 0.15f * side) < 0.0085f * (1.1f - Mathf.Abs(bx) / bw * 0.6f))
                        {
                            float a = 0.85f * (1f - Mathf.Abs(by) / 0.01f) * (0.7f + 0.3f * Hash(x, y, 9));
                            col = Color.Lerp(col, new Color(0.1f, 0.07f, 0.05f), Mathf.Clamp01(a));
                        }
                    }
                    // nose: bridge shadows, tip, nostrils
                    float nose = Mathf.Exp(-(Sq(Mathf.Abs(du) - 0.018f) / 0.00008f + Sq(v - 0.5f) / 0.006f));
                    col = Color.Lerp(col, skin * 0.62f, 0.4f * nose * Mathf.Clamp01((0.6f - v) * 6f));
                    col += new Color(1, 0.95f, 0.85f) * 0.1f * Mathf.Exp(-(Sq(du) / 0.00012f + Sq(v - 0.5f) / 0.002f));
                    float nostril = Mathf.Exp(-(Sq(Mathf.Abs(du) - 0.011f) / 0.000012f + Sq(v - 0.463f) / 0.000012f));
                    col = Color.Lerp(col, new Color(0.12f, 0.05f, 0.05f), 0.8f * nostril);
                    // mouth
                    float mw = 0.034f;
                    if (Mathf.Abs(du) < mw)
                    {
                        float curve = (female ? 0.0f : -0.003f) * (1f - Sq(du / mw)) + (female ? 0.004f : 0f) * (du * du / (mw * mw));
                        float my = v - (0.405f + curve);
                        float lipU = Mathf.Exp(-Sq((my - 0.006f) / 0.0045f)) * (1f - Sq(du / mw));
                        float lipL = Mathf.Exp(-Sq((my + 0.0075f) / 0.0058f)) * (1f - Sq(du / mw));
                        var lip = Color.Lerp(skin, new Color(0.66f, 0.28f, 0.28f), 0.7f);
                        col = Color.Lerp(col, lip * 0.9f, Mathf.Clamp01(lipU * 0.9f + lipL * 0.9f));
                        float line = Mathf.Exp(-Sq(my / 0.0016f)) * (1f - Sq(du / mw));
                        col = Color.Lerp(col, new Color(0.18f, 0.06f, 0.06f), 0.9f * line);
                        col *= 1f - 0.2f * Mathf.Exp(-Sq((my + 0.022f) / 0.006f)) * (1f - Sq(du / mw));   // chin shadow
                    }
                    // facial hair / stubble
                    if (v < 0.5f && v > 0.27f && Mathf.Abs(du) < 0.115f)
                    {
                        float jaw = Mathf.Clamp01((0.5f - v) * 6f) * Mathf.Clamp01((0.115f - Mathf.Abs(du)) * 22f);
                        float st = Hash(x, y, 2);
                        if (beard) { if (st < 0.86f * jaw && !(v > 0.385f && v < 0.43f && Mathf.Abs(du) < mw)) col = Color.Lerp(col, new Color(0.1f, 0.075f, 0.06f), 0.85f * jaw); }
                        else if (st < 0.38f * jaw) col = Color.Lerp(col, new Color(0.15f, 0.12f, 0.1f), 0.45f);
                    }
                    // forehead lines
                    if (v > 0.665f && v < 0.77f && Mathf.Abs(du) < 0.07f)
                    {
                        float fl = Mathf.Abs(Mathf.Sin(v * 220f));
                        if (fl > 0.96f) col *= 0.93f;
                    }
                    // scar across the cheek / eye
                    if (scar)
                    {
                        float sx = du - 0.052f, sy = v - 0.5f;
                        float d = Mathf.Abs(sy + sx * 1.6f);
                        if (Mathf.Abs(sx) < 0.04f && d < 0.0035f) col = Color.Lerp(col, new Color(0.62f, 0.3f, 0.3f), 0.85f * (1f - d / 0.0035f));
                        if (Mathf.Abs(sx) < 0.04f && d < 0.0035f && Mathf.Abs(Mathf.Sin(sx * 500f)) > 0.8f) col = Color.Lerp(col, new Color(0.9f, 0.7f, 0.65f), 0.5f);
                    }
                    // back of the head and neck get darker, hairline gradient is handled by the hair mesh
                    px[y * W + x] = col;
                }
            var t = Finish(px, W, H, false);
            t.wrapMode = TextureWrapMode.Repeat;
            cache[ck] = t;
            return t;
        }

        public static Texture2D Eye(Color32 iris, int seed)
        {
            string ck = $"eye_{iris.r}_{iris.g}_{iris.b}_{seed % 4}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            const int W = 256, H = 128;
            var px = new Color32[W * H];
            Color ir = iris;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float ph = (u - 0.5f) * 2f * Mathf.PI, la = (0.5f - v) * Mathf.PI;
                    float d = Mathf.Sqrt(ph * ph + la * la);
                    float ang = Mathf.Atan2(la, ph);
                    Color c = new Color(0.93f, 0.91f, 0.88f) * (0.94f + 0.06f * Noise(x * 0.3f, y * 0.3f, 2));
                    float vein = Mathf.Clamp01(Noise(x * 0.15f, y * 0.4f, 5) - 0.62f) * 2.2f * Mathf.Clamp01((d - 0.5f) / 0.5f);
                    c = Color.Lerp(c, new Color(0.8f, 0.45f, 0.42f), Mathf.Clamp01(vein) * 0.5f);
                    if (d < 0.43f)
                    {
                        float fib = 0.65f + 0.45f * Noise(ang * 6f + 20f, d * 22f, seed % 4) + 0.2f * Mathf.Sin(ang * 36f);
                        Color irc = ir * (0.55f + 0.7f * fib);
                        irc = Color.Lerp(irc, ir * 1.5f + new Color(0.1f, 0.08f, 0.04f), Mathf.Clamp01((0.3f - d) * 5f) * 0.5f);
                        float limb = Mathf.Clamp01((d - 0.34f) / 0.09f);
                        irc = Color.Lerp(irc, new Color(0.04f, 0.04f, 0.05f), limb * 0.85f);
                        c = Color.Lerp(c, irc, Mathf.Clamp01((0.43f - d) * 60f));
                        if (d < 0.17f) c = Color.Lerp(c, new Color(0.01f, 0.01f, 0.012f), Mathf.Clamp01((0.17f - d) * 60f));
                    }
                    px[y * W + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), 255);
                }
            var t = Finish(px, W, H, false);
            t.wrapMode = TextureWrapMode.Repeat;
            cache[ck] = t;
            return t;
        }

        static float Sq(float a) => a * a;

        // ------------------------------------------------------------------ cloth, leather, fur, metal
        public static Texture2D Fabric(string key, Color32 baseCol, float weave = 1f, float folds = 1f, bool camo = false, Color32? alt = null)
        {
            string ck = $"fab_{key}_{baseCol.r}_{baseCol.g}_{baseCol.b}_{camo}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            var custom = Custom(key);
            if (custom != null) { cache[ck] = custom; return custom; }
            const int N = 128;
            var px = new Color32[N * N];
            Color b = baseCol; Color a = alt.HasValue ? (Color)alt.Value : b * 0.5f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float thread = (((x & 1) == 0) ^ ((y & 1) == 0)) ? 1f : 0.94f;
                    float wv = 1f - 0.07f * weave + 0.07f * weave * thread;
                    float fold = Noise(x * 0.05f, y * 0.035f, key.Length) * 0.5f + Noise(x * 0.015f, y * 0.12f, 4) * 0.5f;
                    float f = 1f - 0.24f * folds * fold + 0.1f * folds;
                    float grain = 0.95f + 0.1f * Hash(x, y, 1);
                    Color c = b;
                    if (camo)
                    {
                        float m = Noise(x * 0.07f, y * 0.07f, 11);
                        float m2 = Noise(x * 0.1f + 40, y * 0.1f, 12);
                        c = m > 0.58f ? a : (m2 > 0.6f ? b * 0.6f : b);
                    }
                    px[y * N + x] = C(c.r * wv * f * grain, c.g * wv * f * grain, c.b * wv * f * grain);
                }
            var t = Finish(px, N, N, true);
            cache[ck] = t;
            return t;
        }

        public static Texture2D Fur(Color32 baseCol, int seed)
        {
            string ck = $"fur_{baseCol.r}_{baseCol.g}_{seed}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            const int N = 128;
            var px = new Color32[N * N];
            Color b = baseCol;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float strand = Mathf.Abs(Mathf.Sin(x * 1.3f + Noise(x * 0.1f, y * 0.06f, seed) * 9f));
                    float patch = Noise(x * 0.04f, y * 0.04f, seed + 2);
                    float k = 0.7f + 0.25f * strand + 0.25f * (patch - 0.5f);
                    px[y * N + x] = C(b.r * k, b.g * k, b.b * k);
                }
            var t = Finish(px, N, N, true);
            cache[ck] = t;
            return t;
        }

        public static Texture2D Hair(Color32 baseCol, int seed)
        {
            string ck = $"hair_{baseCol.r}_{baseCol.g}_{baseCol.b}_{seed}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            const int N = 128;
            var px = new Color32[N * N];
            Color b = baseCol;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float strand = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(x * 1.1f + Noise(x * 0.08f, y * 0.02f, seed) * 12f));
                    float g = 0.9f + 0.2f * Hash(x, y, 4);
                    px[y * N + x] = C(b.r * strand * g, b.g * strand * g, b.b * strand * g);
                }
            var t = Finish(px, N, N, true);
            cache[ck] = t;
            return t;
        }

        public static Texture2D Leather(Color32 baseCol)
        {
            string ck = $"leather_{baseCol.r}_{baseCol.g}_{baseCol.b}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            const int N = 64;
            var px = new Color32[N * N];
            Color b = baseCol;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float cell = Noise(x * 0.35f, y * 0.35f, 7);
                    float k = 0.8f + 0.35f * cell;
                    px[y * N + x] = C(b.r * k, b.g * k, b.b * k);
                }
            var t = Finish(px, N, N, true);
            cache[ck] = t;
            return t;
        }

        public static Texture2D Metal(Color32 baseCol)
        {
            string ck = $"metal_{baseCol.r}_{baseCol.g}_{baseCol.b}";
            if (cache.TryGetValue(ck, out var tx)) return tx;
            const int N = 64;
            var px = new Color32[N * N];
            Color b = baseCol;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float k = 0.85f + 0.2f * Noise(x * 0.02f, y * 0.7f, 3) + 0.05f * Hash(x, y, 8);
                    px[y * N + x] = C(b.r * k, b.g * k, b.b * k);
                }
            var t = Finish(px, N, N, true);
            cache[ck] = t;
            return t;
        }
    }
}
