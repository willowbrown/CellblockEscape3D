using System.Collections.Generic;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Articulated, textured characters: guards, inmates, dogs and the twelve bosses.</summary>
    static partial class Models
    {
        // ------------------------------------------------------------------ rig
        public sealed class EnemyRig
        {
            public GameObject Root;
            public Transform Body, ArmL, ArmR, ElbowL, ElbowR, LegL, LegR, KneeL, KneeR, Head, Muzzle, Jaw;
            public Transform[] DogLegs;
            public readonly List<Renderer> Rends = new List<Renderer>();
            public readonly List<Color> Base = new List<Color>();
            public Light Flash;
            public GameObject FlashBall;
            public bool IsDog, Melee;
            public readonly List<BoneBind> Binds = new List<BoneBind>();
            public float Scale = 1f;
            bool tinted;
            static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

            /// <summary>Copies the animated joints onto the avatar's bones (no-op for code-built characters).</summary>
            public void ApplyPose()
            {
                foreach (var b in Binds) b.Bone.rotation = b.Joint.rotation * b.Rest;
            }

            public void SetTint(bool on)
            {
                if (on == tinted) return;
                tinted = on;
                for (int i = 0; i < Rends.Count; i++)
                {
                    if (!on) { Rends[i].SetPropertyBlock(null); continue; }
                    mpb.Clear();
                    mpb.SetColor("_Color", Color.Lerp(Base[i], new Color(1f, 0.1f, 0.05f), 0.6f));
                    Rends[i].SetPropertyBlock(mpb);
                }
            }
        }

        // ------------------------------------------------------------------ materials (shared + cached)
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material CMat(Color c, Texture2D tex = null, float smooth = 0.12f, float metal = 0f, float emission = 0f, float tile = 1f)
        {
            string key = $"{c.r:F2}{c.g:F2}{c.b:F2}{c.a:F2}|{(tex != null ? tex.name.GetHashCode() ^ tex.width * 31 ^ (tex.GetPixel(3, 5).GetHashCode()) : 0)}|{smooth:F2}|{metal:F2}|{emission:F2}|{tile:F2}";
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            if (std == null) std = Shader.Find("Standard");
            m = new Material(std) { color = c };
            if (tex != null) { m.mainTexture = tex; m.mainTextureScale = new Vector2(tile, tile); }
            m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", metal);
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
            m.enableInstancing = true;
            mats[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ meshes
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        /// <summary>UV sphere whose front (+Z) is the centre (u = 0.5) of the texture. Angles in degrees.</summary>
        static Mesh SpherePart(float thetaMin = 0, float thetaMax = 180, float phiMin = -180, float phiMax = 180, int seg = 40, int rings = 28)
        {
            string key = $"{thetaMin}_{thetaMax}_{phiMin}_{phiMax}_{seg}_{rings}";
            if (meshes.TryGetValue(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int cols = Mathf.Max(2, Mathf.RoundToInt(seg * (phiMax - phiMin) / 360f)), rows = Mathf.Max(2, Mathf.RoundToInt(rings * (thetaMax - thetaMin) / 180f));
            for (int i = 0; i <= rows; i++)
            {
                float th = Mathf.Lerp(thetaMin, thetaMax, i / (float)rows) * Mathf.Deg2Rad;
                for (int j = 0; j <= cols; j++)
                {
                    float ph = Mathf.Lerp(phiMin, phiMax, j / (float)cols) * Mathf.Deg2Rad;
                    verts.Add(new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph)) * 0.5f);
                    uvs.Add(new Vector2(0.5f + ph / (2f * Mathf.PI), 1f - th / Mathf.PI));
                }
            }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    int a = i * (cols + 1) + j, b = a + cols + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var m = new Mesh { name = "spherePart" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            // seam-free normals are good enough for smooth shading on a full sphere
            meshes[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ lathe (tapered, smooth-shaded solids of revolution)
        static Mesh Lathe(string key, float[] prof, bool down, int seg = 24)
        {
            if (meshes.TryGetValue(key, out var c)) return c;
            int n = prof.Length / 2;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float t = prof[i * 2], r = prof[i * 2 + 1];
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(n - 1, i + 1);
                float dr = (prof[i1 * 2 + 1] - prof[i0 * 2 + 1]) / Mathf.Max(1e-4f, prof[i1 * 2] - prof[i0 * 2]);
                for (int j = 0; j <= seg; j++)
                {
                    float ph = j * 2f * Mathf.PI / seg;
                    v.Add(new Vector3(Mathf.Cos(ph) * r, down ? -t : t, Mathf.Sin(ph) * r));
                    nr.Add(new Vector3(Mathf.Cos(ph), down ? dr : -dr, Mathf.Sin(ph)).normalized);
                    uv.Add(new Vector2(j / (float)seg, t));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * (seg + 1) + j, b = a + seg + 1;
                    if (!down) { tr.Add(a); tr.Add(b); tr.Add(a + 1); tr.Add(a + 1); tr.Add(b); tr.Add(b + 1); }
                    else { tr.Add(a); tr.Add(a + 1); tr.Add(b); tr.Add(a + 1); tr.Add(b + 1); tr.Add(b); }
                }
            var m = new Mesh { name = key };
            m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            meshes[key] = m;
            return m;
        }

        static readonly float[] LimbProf = { 0f, 0f, 0.01f, 0.85f, 0.05f, 0.97f, 0.22f, 1.08f, 0.55f, 0.97f, 0.9f, 0.8f, 0.99f, 0.7f, 1f, 0f };
        static readonly float[] TorsoProf = { 0f, 0f, 0.015f, 0.75f, 0.09f, 0.95f, 0.3f, 0.8f, 0.55f, 0.97f, 0.8f, 1.04f, 0.93f, 0.8f, 0.985f, 0.5f, 1f, 0f };

        /// <summary>Head sphere with a narrower jaw and chin.</summary>
        static float G(float d, float s) => Mathf.Exp(-(d * d) / (2f * s * s));

        /// <summary>Sculpted head: jaw, brow ridge, eye sockets, cheekbones, nose, lips and chin are pushed out of a dense sphere.</summary>
        static Mesh HeadMesh()
        {
            if (meshes.TryGetValue("head", out var c)) return c;
            var src = SpherePart(0, 180, -180, 180, 128, 80);
            var m = Object.Instantiate(src); m.name = "head";
            var vs = m.vertices;
            for (int i = 0; i < vs.Length; i++)
            {
                var p0 = vs[i];
                var p = p0;
                float ph = Mathf.Atan2(p0.x, p0.z) * Mathf.Rad2Deg;                  // 0 = straight ahead
                float la = Mathf.Asin(Mathf.Clamp(p0.y / 0.5f, -1f, 1f)) * Mathf.Rad2Deg;   // +up
                float k = Mathf.Clamp01((0.06f - p.y) / 0.56f); k *= k * (3f - 2f * k);
                p.x *= 1f - 0.30f * k; p.z *= 1f - 0.12f * k;
                if (p.z > 0 && p.y < 0) p.z += 0.03f * k;                            // chin juts forward
                p.y *= 1f + 0.05f * k;
                if (Mathf.Abs(ph) < 80f && p0.z > 0)
                {
                    float a = Mathf.Abs(ph);
                    float d = 0f;
                    d += 0.050f * G(ph, 3.2f) * G(la + 13f, 5.5f);                   // nose tip
                    d += 0.030f * G(ph, 3.4f) * G(la - 2f, 11f) * Mathf.Clamp01((la + 20f) / 12f);   // nose bridge
                    d += 0.032f * (G(ph - 6.5f, 2.8f) + G(ph + 6.5f, 2.8f)) * G(la + 12f, 3.6f);     // nostril wings
                    d -= 0.020f * G(ph, 2.2f) * G(la + 19f, 2.2f);                   // under-nose dip
                    d += 0.030f * G(la - 19.5f, 4f) * Mathf.Clamp01((38f - a) / 14f);                // brow ridge
                    d -= 0.040f * (G(ph - 14f, 5.2f) + G(ph + 14f, 5.2f)) * G(la - 11f, 4.6f);       // eye sockets
                    d += 0.024f * (G(ph - 24f, 7.5f) + G(ph + 24f, 7.5f)) * G(la + 5f, 8f);          // cheekbones
                    d += 0.026f * G(ph, 8.5f) * G(la + 31.5f, 2.9f);                                 // upper lip
                    d += 0.030f * G(ph, 8f) * G(la + 36.5f, 3.1f);                                   // lower lip
                    d -= 0.016f * G(ph, 9f) * G(la + 34f, 0.95f);                                    // mouth line
                    d -= 0.014f * G(ph, 8f) * G(la + 41.5f, 3f);                                     // under-lip dip
                    d += 0.034f * G(ph, 8.5f) * G(la + 52f, 6f);                                     // chin
                    d += 0.012f * G(la - 36f, 9f) * Mathf.Clamp01((40f - a) / 20f);                  // forehead
                    var dir = p0.normalized; d *= 0.5f;
                    p += dir * d;
                }
                vs[i] = p;
            }
            m.vertices = vs; m.RecalculateNormals(); m.RecalculateBounds();
            meshes["head"] = m;
            return m;
        }

        static GameObject MeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat, string name = "mesh")
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // ------------------------------------------------------------------ builder helpers
        sealed class B
        {
            public EnemyRig R;
            public GameObject Add(GameObject g, Color tintBase)
            {
                var rd = g.GetComponent<Renderer>();
                R.Rends.Add(rd); R.Base.Add(rd.sharedMaterial.color);
                return g;
            }
            public GameObject Prim(Transform p, PrimitiveType t, Vector3 pos, Vector3 scale, Material m)
                => Add(Part(p, t, pos, scale, m), Color.white);
            public GameObject Mesh(Transform p, Mesh mesh, Vector3 pos, Vector3 scale, Material m)
                => Add(MeshPart(p, mesh, pos, scale, m), Color.white);
            // capsule from a pivot, hanging down by `len` with radius `r`
            public GameObject Limb(Transform pivot, float len, float r, Material m, float xs = 1f, float zs = 1f)
                => Mesh(pivot, Lathe("limb", LimbProf, true), Vector3.zero, new Vector3(r * xs, len, r * zs), m);
        }

        static Transform Pivot(Transform parent, Vector3 pos, string name)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        static Transform Marker(Transform parent, Vector3 pos)
        {
            var t = new GameObject("muzzle").transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        static void AddFlash(EnemyRig r, Transform muzzle, Color c)
        {
            r.FlashBall = Part(muzzle, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.2f, Mat(c, 3f));
            r.FlashBall.SetActive(false);
            r.Flash = r.FlashBall.AddComponent<Light>();
            r.Flash.type = LightType.Point; r.Flash.color = c; r.Flash.range = 6f; r.Flash.intensity = 2.2f;
            r.Flash.enabled = false;
        }

        // ------------------------------------------------------------------ appearance
        sealed class Look
        {
            public Color32 Uni, Pants, Cap, Eye = new Color32(90, 62, 42, 255), Hair = new Color32(50, 36, 26, 255), Aura = new Color32(0, 0, 0, 0);
            public int Head, Weapon, Extra, Tone, Seed;
            public bool Big, Beard, Scar, Camo, Coat, Bald, Glow, Female;
            public float Scale = 1f;
            public string FaceKey = "guard";
        }

        static readonly Color32[] HairCols =
        {
            new Color32(34, 26, 20, 255), new Color32(60, 40, 26, 255), new Color32(92, 64, 36, 255),
            new Color32(24, 22, 22, 255), new Color32(120, 118, 114, 255), new Color32(150, 110, 60, 255),
        };
        static readonly Color32[] EyeCols =
        {
            new Color32(90, 62, 42, 255), new Color32(70, 110, 160, 255), new Color32(80, 128, 84, 255), new Color32(110, 120, 126, 255),
        };
        static readonly int[] BossTone = { 5, 1, 2, 0, 5, 1, 3, 0, 4, 2, 1, 0, 1 };

        static Look LookFor(Enemy e)
        {
            int h = Mathf.Abs((int)(e.X * 7.3f + e.Y * 13.1f) * 31 + (int)e.K * 17);
            var L = new Look { Tone = h % 6, Seed = h, Hair = HairCols[h % HairCols.Length], Eye = EyeCols[(h / 7) % EyeCols.Length], Beard = (h / 3) % 4 == 0, Scale = e.Scale / 0.8f };
            if (e.IsBoss)
            {
                var d = e.Def;
                L.Uni = d.Uni; L.Pants = d.Pants; L.Cap = d.Cap; L.Head = d.Head; L.Weapon = d.Weapon; L.Extra = d.Extra; L.Big = d.Big;
                L.Aura = d.Aura; L.Tone = BossTone[e.BossId % BossTone.Length]; L.FaceKey = "boss_" + e.BossId;
                L.Eye = d.Eye.r > 60 || d.Eye.g > 60 || d.Eye.b > 60 ? d.Eye : L.Eye; L.Glow = d.Eye.r > 60 || d.Eye.g > 60 || d.Eye.b > 60;
                L.Beard = e.BossId == 1 || e.BossId == 8 || e.BossId == 3; L.Scar = e.BossId == 1 || e.BossId == 8 || e.BossId == 7;
                L.Coat = e.BossId == 0 || e.BossId == 4 || e.BossId == 9 || e.BossId == 11;
                L.Bald = d.Head == 3 && e.BossId != 0 && e.BossId != 11;
                if (e.BossId == 0 || e.BossId == 11) L.Hair = new Color32(176, 176, 176, 255);
                if (e.BossId == 11) L.Hair = new Color32(235, 235, 235, 255);
                return L;
            }
            switch (e.K)
            {
                case Kind.Riot: L.Uni = new Color32(52, 56, 62, 255); L.Pants = new Color32(34, 36, 40, 255); L.Cap = new Color32(30, 32, 36, 255); L.Head = 1; L.Extra = 6; L.FaceKey = "riot"; break;
                case Kind.Sniper: L.Uni = new Color32(74, 92, 58, 255); L.Pants = new Color32(54, 68, 44, 255); L.Cap = new Color32(60, 76, 48, 255); L.Head = 2; L.Weapon = 3; L.Camo = true; L.Beard = false; L.FaceKey = "sniper"; break;
                case Kind.Brute: L.Uni = new Color32(232, 112, 26, 255); L.Pants = new Color32(206, 96, 20, 255); L.Cap = L.Hair; L.Head = 3; L.Weapon = 2; L.Big = true; L.Bald = true; L.Scar = true; L.Beard = (h % 2) == 0; L.Extra = 7; L.Scale = 1.25f; L.FaceKey = "brute"; break;
                default: L.Uni = new Color32(72, 108, 178, 255); L.Pants = new Color32(34, 44, 84, 255); L.Cap = new Color32(26, 38, 78, 255); L.Head = 0; L.Extra = 8; L.FaceKey = "guard"; break;
            }
            return L;
        }

        // ------------------------------------------------------------------ humanoid
        public static EnemyRig BuildEnemy(Enemy e)
        {
            if (e.K == Kind.Dog) return BuildDog(e);
            var L = LookFor(e);
            var avatar = BuildAvatar(e, L);
            if (avatar != null) return avatar;
            var R = new EnemyRig { Scale = L.Scale, Melee = e.Melee };
            var b = new B { R = R };
            R.Root = new GameObject(e.IsBoss ? e.Def.Name : "enemy");
            var body = new GameObject("body").transform; body.SetParent(R.Root.transform, false);
            float w = L.Big ? 1.28f : 1f;
            body.localScale = new Vector3(L.Scale * w, L.Scale, L.Scale * w);
            R.Body = body;

            Color skinC = Skins.SkinTones[L.Tone % Skins.SkinTones.Length];
            if (Skins.TryPhotoSkin(L.FaceKey, L.Seed % 5, Skins.SkinTones[L.Tone % Skins.SkinTones.Length], out Color photoSkin)) skinC = photoSkin;
            var skinM = CMat(skinC, null, 0.35f);
            var shirtTex = Skins.Fabric("shirt", L.Uni, 1f, 1f, L.Camo, new Color32((byte)(L.Uni.r * 0.55f), (byte)(L.Uni.g * 0.5f), (byte)(L.Uni.b * 0.4f), 255));
            var pantsTex = Skins.Fabric("pants", L.Pants, 1f, 1.2f, L.Camo, new Color32((byte)(L.Pants.r * 0.55f), (byte)(L.Pants.g * 0.5f), (byte)(L.Pants.b * 0.4f), 255));
            var shirt = CMat(new Color(0.72f, 0.72f, 0.72f), shirtTex, 0.06f, 0f, 0f, 2f);
            var pants = CMat(new Color(0.72f, 0.72f, 0.72f), pantsTex, 0.05f, 0f, 0f, 2f);
            var leather = CMat(Color.white, Skins.Leather(new Color32(34, 26, 22, 255)), 0.4f);
            var dark = CMat(new Color(0.08f, 0.08f, 0.1f), null, 0.3f);
            var steel = CMat(new Color(0.75f, 0.77f, 0.82f), Skins.Metal(new Color32(190, 194, 205, 255)), 0.75f, 0.85f);
            var gunM = CMat(new Color(0.16f, 0.17f, 0.19f), Skins.Metal(new Color32(60, 62, 70, 255)), 0.55f, 0.7f);
            var woodM = CMat(new Color(0.5f, 0.32f, 0.17f), Skins.Leather(new Color32(120, 78, 40, 255)), 0.35f);
            var gold = CMat(new Color(0.95f, 0.78f, 0.2f), null, 0.8f, 0.9f);

            // ---- legs: hip -> thigh -> knee -> shin -> boot
            R.LegL = Pivot(body, new Vector3(-0.1f, 0.93f, 0), "hipL"); R.LegR = Pivot(body, new Vector3(0.1f, 0.93f, 0), "hipR");
            R.KneeL = Pivot(R.LegL, new Vector3(0, -0.45f, 0), "kneeL"); R.KneeR = Pivot(R.LegR, new Vector3(0, -0.45f, 0), "kneeR");
            foreach (var (hip, knee) in new[] { (R.LegL, R.KneeL), (R.LegR, R.KneeR) })
            {
                b.Limb(hip, 0.47f, 0.085f, pants, 1f, 1.05f);
                b.Prim(knee, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.15f, pants);
                b.Limb(knee, 0.44f, 0.068f, pants);
                b.Prim(knee, PrimitiveType.Cube, new Vector3(0, -0.5f, 0.045f), new Vector3(0.12f, 0.1f, 0.26f), leather);       // boot
                b.Prim(knee, PrimitiveType.Cube, new Vector3(0, -0.435f, 0.0f), new Vector3(0.13f, 0.12f, 0.17f), leather);
                b.Prim(knee, PrimitiveType.Cube, new Vector3(0, -0.545f, 0.05f), new Vector3(0.125f, 0.03f, 0.28f), dark);       // sole
            }

            // ---- torso: pelvis, belly, chest
            b.Prim(body, PrimitiveType.Sphere, new Vector3(0, 0.96f, 0), new Vector3(0.36f, 0.2f, 0.24f), pants);
            b.Mesh(body, Lathe("torso", TorsoProf, false), new Vector3(0, 0.93f, 0), new Vector3(0.215f, 0.6f, 0.135f), shirt);
            b.Prim(body, PrimitiveType.Cube, new Vector3(0, 0.99f, 0), new Vector3(0.37f, 0.045f, 0.255f), leather);          // belt
            b.Prim(body, PrimitiveType.Cube, new Vector3(0, 0.99f, 0.128f), new Vector3(0.06f, 0.04f, 0.012f), steel);         // buckle
            b.Prim(body, PrimitiveType.Capsule, new Vector3(0, 1.43f, 0), new Vector3(0.12f, 0.06f, 0.1f), skinM);              // neck base
            b.Prim(body, PrimitiveType.Cube, new Vector3(0, 1.44f, 0.01f), new Vector3(0.2f, 0.03f, 0.17f), shirt);            // collar
            // shoulders
            R.ArmL = Pivot(body, new Vector3(-0.255f, 1.4f, 0), "shoulderL"); R.ArmR = Pivot(body, new Vector3(0.255f, 1.4f, 0), "shoulderR");
            R.ElbowL = Pivot(R.ArmL, new Vector3(0, -0.3f, 0), "elbowL"); R.ElbowR = Pivot(R.ArmR, new Vector3(0, -0.3f, 0), "elbowR");
            foreach (var (sh, el) in new[] { (R.ArmL, R.ElbowL), (R.ArmR, R.ElbowR) })
            {
                b.Prim(sh, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.13f, shirt);
                b.Limb(sh, 0.32f, 0.058f, shirt);
                b.Prim(el, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.105f, shirt);
                b.Limb(el, 0.27f, 0.05f, shirt);
                b.Prim(el, PrimitiveType.Sphere, new Vector3(0, -0.3f, 0), new Vector3(0.075f, 0.09f, 0.055f), skinM);          // hand
            }
            R.ArmL.localRotation = Quaternion.identity;

            // ---- head
            R.Head = Pivot(body, new Vector3(0, 1.745f, 0), "head"); R.Head.localScale = Vector3.one * 1.43f;
            var faceTex = Skins.Face(L.FaceKey, L.Tone, L.Seed % 5, L.Eye, L.Beard, L.Scar, L.Female);
            var faceM = CMat(Color.white, faceTex, 0.3f);
            if (Skins.HasPhoto(L.FaceKey, L.Seed % 5, out _))
            {
                faceM = new Material(Shader.Find("Unlit/Texture")) { mainTexture = faceTex };   // unlit: photos stay bright and readable in dark corridors
            }
            bool hasPhoto = Skins.HasPhoto(L.FaceKey, L.Seed % 5, out Color photoHair);
            b.Mesh(R.Head, HeadMesh(), Vector3.zero, new Vector3(0.215f, 0.265f, 0.235f), faceM);
            if (false) b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(0, -0.035f, 0.118f), new Vector3(0.036f, 0.048f, 0.05f), skinM);   // nose
            foreach (float sx in new[] { -1f, 1f })   // ears: outer rim plus darker inner bowl, angled out from the head
            {
                var ear = b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(sx * 0.1f, -0.012f, -0.012f), new Vector3(0.022f, 0.078f, 0.05f), skinM);
                ear.transform.localRotation = Quaternion.Euler(0, sx * 20f, sx * -8f);
                var bowl = b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(sx * 0.108f, -0.012f, 0.0f), new Vector3(0.008f, 0.052f, 0.03f), CMat(skinC * 0.62f, null, 0.2f));
                bowl.transform.localRotation = Quaternion.Euler(0, sx * 20f, sx * -8f);
            }
            b.Prim(R.Head, PrimitiveType.Capsule, new Vector3(0, -0.14f, -0.01f), new Vector3(0.1f, 0.05f, 0.1f), skinM);             // neck
            // 3D eyeballs (glossy sclera + iris texture) with upper eyelids
            if (!hasPhoto)
            {
                var eyeM = L.Glow ? CMat(L.Eye, Skins.Eye(L.Eye, L.Seed), 0.9f, 0f, 1.4f) : CMat(Color.white, Skins.Eye(L.Eye, L.Seed), 0.92f);
                var lidM = CMat(skinC * 0.96f, null, 0.3f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float ph = sx * 13.7f * Mathf.Deg2Rad, lat = 13.5f * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(ph) * Mathf.Cos(lat) * 0.107f, Mathf.Sin(lat) * 0.1325f, Mathf.Cos(ph) * Mathf.Cos(lat) * 0.1175f) * 0.9f;
                    var eye = b.Mesh(R.Head, SpherePart(), dir, Vector3.one * 0.034f, eyeM);
                    eye.transform.localRotation = Quaternion.Euler(-3f, sx * 4f, 0);
                    var lid = b.Mesh(R.Head, SpherePart(0, 76), dir + new Vector3(0, 0.0012f, 0.0006f), Vector3.one * 0.0375f, lidM);
                    lid.transform.localRotation = Quaternion.Euler(-12f, sx * 4f, 0);
                    var lower = b.Mesh(R.Head, SpherePart(124, 180), dir + new Vector3(0, -0.0008f, 0.0003f), Vector3.one * 0.0365f, lidM);
                    lower.transform.localRotation = Quaternion.Euler(-4f, sx * 4f, 0);
                }
            }
            // hair
            var hairM = CMat(Color.white, Skins.Hair(L.Hair, L.Seed % 5), 0.25f);
            bool hairVisible = !L.Bald && L.Head != 1 && L.Head != 2 && L.Head != 5;
            if (hasPhoto)
            {
                var capM = CMat(photoHair * 0.85f, null, 0.2f);
                b.Mesh(R.Head, SpherePart(0, 112, 96, 180), new Vector3(0, 0.0f, -0.004f), new Vector3(0.224f, 0.277f, 0.246f), capM);
                b.Mesh(R.Head, SpherePart(0, 112, -180, -96), new Vector3(0, 0.0f, -0.004f), new Vector3(0.224f, 0.277f, 0.246f), capM);
            }
            else if (hairVisible && L.Head != 4)
            {
                b.Mesh(R.Head, SpherePart(0, 66), new Vector3(0, 0.0f, -0.004f), new Vector3(0.226f, 0.278f, 0.248f), hairM);
                b.Mesh(R.Head, SpherePart(66, 108, 62, 298), new Vector3(0, 0.0f, -0.006f), new Vector3(0.222f, 0.274f, 0.244f), hairM);
            }
            else if (L.Bald || (L.Head == 3))
            {
                // stubble: faint dark cap
                b.Mesh(R.Head, SpherePart(0, 66), new Vector3(0, 0.0f, -0.003f), new Vector3(0.2165f, 0.2685f, 0.2375f), CMat(new Color(0.1f, 0.08f, 0.07f, 1f), null, 0.15f));
            }

            switch (hasPhoto ? -1 : L.Head)
            {
                case 0:   // peaked cap
                    {
                        var capM = CMat(Color.white, Skins.Fabric("cap", L.Cap, 1f, 0.5f), 0.1f, 0f, 0f, 2f);
                        b.Prim(R.Head, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.24f, 0.03f, 0.26f), capM);
                        b.Mesh(R.Head, SpherePart(0, 88), new Vector3(0, 0.12f, -0.005f), new Vector3(0.245f, 0.2f, 0.265f), capM);
                        b.Prim(R.Head, PrimitiveType.Cube, new Vector3(0, 0.082f, 0.125f), new Vector3(0.22f, 0.012f, 0.1f), dark);
                        b.Prim(R.Head, PrimitiveType.Cube, new Vector3(0, 0.152f, 0.118f), new Vector3(0.045f, 0.05f, 0.012f), gold);
                        break;
                    }
                case 1:   // helmet with visor
                    {
                        var helm = CMat(L.Cap, null, 0.6f, 0.2f);
                        b.Mesh(R.Head, SpherePart(0, 112), new Vector3(0, 0.03f, -0.006f), new Vector3(0.26f, 0.285f, 0.28f), helm);
                        b.Mesh(R.Head, SpherePart(58, 96, -52, 52), new Vector3(0, 0.03f, 0.001f), new Vector3(0.268f, 0.293f, 0.288f), CMat(new Color(0.05f, 0.07f, 0.09f, 1f), null, 0.95f, 0.6f));
                        b.Prim(R.Head, PrimitiveType.Cube, new Vector3(0, -0.11f, 0.095f), new Vector3(0.2f, 0.012f, 0.05f), dark);
                        break;
                    }
                case 2:   // hood / balaclava
                    {
                        var cloth = CMat(Color.white, Skins.Fabric("hood", L.Cap, 1f, 1.4f, L.Camo, new Color32(40, 50, 30, 255)), 0.05f, 0f, 0f, 2f);
                        b.Mesh(R.Head, SpherePart(0, 112, 38, 322), new Vector3(0, 0.02f, -0.01f), new Vector3(0.265f, 0.3f, 0.275f), cloth);
                        b.Mesh(R.Head, SpherePart(0, 58), new Vector3(0, 0.02f, -0.006f), new Vector3(0.262f, 0.3f, 0.272f), cloth);
                        b.Mesh(R.Head, SpherePart(95, 150, 30, 330), new Vector3(0, -0.02f, -0.012f), new Vector3(0.27f, 0.3f, 0.28f), cloth);
                        b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(0, -0.17f, 0), new Vector3(0.3f, 0.12f, 0.24f), cloth);
                        break;
                    }
                case 4:   // mask
                    {
                        var white = CMat(new Color(0.93f, 0.94f, 0.95f), Skins.Fabric("mask", new Color32(235, 238, 240, 255), 1f, 0.4f), 0.15f);
                        b.Mesh(R.Head, SpherePart(94, 134, -56, 56), new Vector3(0, 0.0f, 0.001f), new Vector3(0.222f, 0.274f, 0.242f), white);
                        var scrub = CMat(Color.white, Skins.Fabric("scrub", L.Cap, 1f, 1f), 0.08f, 0f, 0f, 2f);
                        b.Mesh(R.Head, SpherePart(0, 64), new Vector3(0, 0.005f, -0.005f), new Vector3(0.226f, 0.275f, 0.246f), scrub);
                        break;
                    }
                case 5:   // chef's toque
                    {
                        var white = CMat(new Color(0.96f, 0.96f, 0.95f), Skins.Fabric("toque", new Color32(245, 245, 242, 255), 1f, 2f), 0.05f);
                        b.Prim(R.Head, PrimitiveType.Cylinder, new Vector3(0, 0.17f, 0), new Vector3(0.23f, 0.07f, 0.25f), white);
                        b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.2f, 0.32f), white);
                        b.Mesh(R.Head, SpherePart(0, 66), new Vector3(0, 0.0f, -0.004f), new Vector3(0.226f, 0.278f, 0.248f), hairM);
                        break;
                    }
            }
            if (!hasPhoto && e.IsBoss && e.BossId == 5)   // hard hat for the electrician
            {
                var hat = CMat(new Color(0.95f, 0.78f, 0.1f), null, 0.7f, 0.1f);
                b.Mesh(R.Head, SpherePart(0, 100), new Vector3(0, 0.05f, -0.005f), new Vector3(0.27f, 0.27f, 0.29f), hat);
                b.Prim(R.Head, PrimitiveType.Cylinder, new Vector3(0, 0.048f, 0.04f), new Vector3(0.3f, 0.01f, 0.32f), hat);
            }
            if (!hasPhoto && (e.IsBoss && e.BossId == 10 || e.IsBoss && e.BossId == 12))   // domino masks for the twins
                b.Prim(R.Head, PrimitiveType.Cube, new Vector3(0, 0.03f, 0.1f), new Vector3(0.2f, 0.05f, 0.05f), CMat(L.Uni, null, 0.4f));

            // ---- extras
            switch (L.Extra)
            {
                case 1: b.Prim(body, PrimitiveType.Cube, new Vector3(0, 1.2f, 0.135f), new Vector3(0.055f, 0.34f, 0.015f), CMat(new Color(0.7f, 0.08f, 0.1f), null, 0.4f)); break;
                case 2:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2 / 6;
                        b.Prim(R.Head, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.1f, 0.14f, Mathf.Sin(a) * 0.1f), new Vector3(0.03f, 0.055f, 0.03f), gold).transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 12, 0, -Mathf.Cos(a) * 12);
                    }
                    b.Prim(R.Head, PrimitiveType.Cylinder, new Vector3(0, 0.095f, 0), new Vector3(0.23f, 0.018f, 0.25f), gold);
                    break;
                case 3:
                    foreach (float rz in new[] { 38f, -38f })
                        b.Prim(body, PrimitiveType.Capsule, new Vector3(0, 1.26f, 0.12f), new Vector3(0.03f, 0.3f, 0.03f), steel).transform.localRotation = Quaternion.Euler(0, 0, rz);
                    break;
                case 4:
                    b.Prim(body, PrimitiveType.Cube, new Vector3(-0.3f, 1.43f, 0), new Vector3(0.13f, 0.025f, 0.14f), gold);
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.3f, 1.43f, 0), new Vector3(0.13f, 0.025f, 0.14f), gold);
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.1f, 1.33f, 0.135f), new Vector3(0.04f, 0.04f, 0.012f), gold);
                    break;
                case 5:   // butcher's apron
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0, 1.1f, 0.13f), new Vector3(0.38f, 0.78f, 0.025f), CMat(new Color(0.9f, 0.9f, 0.86f), Skins.Fabric("apron", new Color32(235, 235, 228, 255), 1f, 1.5f), 0.1f));
                    b.Prim(body, PrimitiveType.Cube, new Vector3(-0.07f, 1.18f, 0.145f), new Vector3(0.13f, 0.1f, 0.01f), CMat(new Color(0.5f, 0.04f, 0.05f), null, 0.5f));
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.09f, 0.86f, 0.145f), new Vector3(0.09f, 0.16f, 0.01f), CMat(new Color(0.45f, 0.04f, 0.05f), null, 0.5f));
                    break;
                case 6:   // riot armour: chest plate, shoulder guards, shin guards
                    {
                        var plate = CMat(new Color(0.1f, 0.11f, 0.13f), null, 0.55f, 0.3f);
                        b.Prim(body, PrimitiveType.Cube, new Vector3(0, 1.24f, 0.115f), new Vector3(0.4f, 0.42f, 0.07f), plate);
                        b.Prim(body, PrimitiveType.Cube, new Vector3(0, 1.0f, 0.12f), new Vector3(0.34f, 0.12f, 0.05f), plate);
                        b.Prim(R.ArmL, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), new Vector3(0.19f, 0.12f, 0.19f), plate);
                        b.Prim(R.ArmR, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), new Vector3(0.19f, 0.12f, 0.19f), plate);
                        b.Prim(R.KneeL, PrimitiveType.Cube, new Vector3(0, -0.2f, 0.06f), new Vector3(0.12f, 0.26f, 0.04f), plate);
                        b.Prim(R.KneeR, PrimitiveType.Cube, new Vector3(0, -0.2f, 0.06f), new Vector3(0.12f, 0.26f, 0.04f), plate);
                        // riot shield on the left forearm
                        var shield = CMat(new Color(0.55f, 0.65f, 0.7f, 1f), null, 0.9f, 0.1f);
                        b.Prim(R.ElbowL, PrimitiveType.Cube, new Vector3(-0.05f, -0.15f, 0.13f), new Vector3(0.05f, 0.7f, 0.38f), CMat(new Color(0.18f, 0.2f, 0.22f), null, 0.5f));
                        b.Prim(R.ElbowL, PrimitiveType.Cube, new Vector3(-0.075f, -0.15f, 0.13f), new Vector3(0.012f, 0.64f, 0.32f), shield);
                        break;
                    }
                case 7:   // inmate number patch
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.1f, 1.33f, 0.138f), new Vector3(0.1f, 0.06f, 0.012f), CMat(new Color(0.95f, 0.95f, 0.92f), null, 0.1f));
                    break;
                case 8:   // guard: badge, pocket, radio
                    b.Prim(body, PrimitiveType.Cube, new Vector3(-0.1f, 1.34f, 0.138f), new Vector3(0.045f, 0.055f, 0.012f), gold);
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.1f, 1.3f, 0.138f), new Vector3(0.085f, 0.07f, 0.01f), CMat(L.Uni, null, 0.05f));
                    b.Prim(body, PrimitiveType.Cube, new Vector3(-0.2f, 1.36f, 0.05f), new Vector3(0.04f, 0.09f, 0.03f), dark);
                    b.Prim(body, PrimitiveType.Cube, new Vector3(0.23f, 0.97f, 0.06f), new Vector3(0.06f, 0.14f, 0.05f), leather);   // holster
                    break;
            }
            if (L.Coat)   // long coat / lab coat skirts
            {
                var coat = CMat(Color.white, Skins.Fabric("coat", L.Uni, 1f, 1.4f), 0.07f, 0f, 0f, 2f);
                b.Prim(body, PrimitiveType.Cube, new Vector3(0, 0.66f, 0), new Vector3(0.4f, 0.55f, 0.27f), coat).transform.localScale = new Vector3(0.4f, 0.55f, 0.27f);
                b.Prim(body, PrimitiveType.Cube, new Vector3(0, 0.45f, 0.0f), new Vector3(0.46f, 0.1f, 0.3f), coat);
            }

            // ---- weapon: attached to the right hand and aligned with the forearm
            var hand = R.ElbowR;
            var gun = Pivot(hand, new Vector3(0, -0.3f, 0), "weapon");
            gun.localRotation = Quaternion.Euler(90, 0, 0);
            var muzzle = BuildWeapon(b, gun, L, e);
            R.Muzzle = muzzle;
            R.Melee = L.Weapon == 2 || e.Melee;

            if (L.Aura.a > 10) AddAura(body, L);
            AddFlash(R, muzzle, L.Weapon == 5 ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.8f, 0.35f));
            return R;
        }

        static void AddAura(Transform body, Look L)
        {
            var al = new GameObject("aura").AddComponent<Light>();
            al.transform.SetParent(body, false); al.transform.localPosition = new Vector3(0, 1.1f, 0);
            al.type = LightType.Point; al.color = new Color(L.Aura.r / 255f, L.Aura.g / 255f, L.Aura.b / 255f); al.range = 5f; al.intensity = 1.3f;
        }

        /// <summary>Builds the enemy's weapon under 'gun' (+Z = barrel) and returns the muzzle marker.</summary>
        static Transform BuildWeapon(B b, Transform gun, Look L, Enemy e)
        {
            var steel = CMat(new Color(0.75f, 0.77f, 0.82f), Skins.Metal(new Color32(190, 194, 205, 255)), 0.75f, 0.85f);
            var gunM = CMat(new Color(0.16f, 0.17f, 0.19f), Skins.Metal(new Color32(60, 62, 70, 255)), 0.55f, 0.7f);
            var woodM = CMat(new Color(0.5f, 0.32f, 0.17f), Skins.Leather(new Color32(120, 78, 40, 255)), 0.35f);
            float mz;
            switch (L.Weapon)
            {
                case 1:   // pump shotgun
                    b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0.35f), new Vector3(0.03f, 0.32f, 0.03f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, -0.005f, 0.3f), new Vector3(0.028f, 0.26f, 0.028f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0.0f, 0.12f), new Vector3(0.05f, 0.07f, 0.2f), gunM);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.01f, 0.32f), new Vector3(0.06f, 0.05f, 0.14f), woodM);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.01f, -0.1f), new Vector3(0.045f, 0.09f, 0.26f), woodM);
                    mz = 0.67f; break;
                case 2:   // melee: cleaver for the Butcher, shiv / pipe for the rest
                    if (e.IsBoss && e.BossId == 1)
                    {
                        b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0, 0.08f), new Vector3(0.03f, 0.04f, 0.14f), woodM);
                        b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0.0f, 0.3f), new Vector3(0.012f, 0.2f, 0.28f), steel);
                    }
                    else if (e.IsBoss)
                        b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0, 0.22f), new Vector3(0.035f, 0.2f, 0.035f), steel).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    else
                    {
                        b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0, 0.3f), new Vector3(0.04f, 0.32f, 0.04f), CMat(new Color(0.5f, 0.52f, 0.56f), Skins.Metal(new Color32(130, 134, 142, 255)), 0.5f, 0.8f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    mz = 0.5f; break;
                case 3:   // scoped rifle
                    b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.5f), new Vector3(0.022f, 0.4f, 0.022f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0.0f, 0.15f), new Vector3(0.05f, 0.08f, 0.3f), gunM);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.02f, -0.12f), new Vector3(0.045f, 0.1f, 0.3f), woodM);
                    b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0.075f, 0.2f), new Vector3(0.035f, 0.13f, 0.035f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    b.Prim(gun, PrimitiveType.Sphere, new Vector3(0, 0.075f, 0.335f), Vector3.one * 0.03f, CMat(new Color(0.3f, 0.6f, 1f), null, 0.95f, 0f, 0.6f));
                    mz = 0.92f; break;
                case 4:   // minigun
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2 / 6;
                        b.Prim(gun, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.045f, Mathf.Sin(a) * 0.045f, 0.4f), new Vector3(0.022f, 0.34f, 0.022f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0, 0.1f), new Vector3(0.16f, 0.16f, 0.3f), CMat(new Color(0.28f, 0.29f, 0.32f), null, 0.5f, 0.6f));
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.14f, 0.03f), new Vector3(0.14f, 0.14f, 0.12f), CMat(new Color(0.22f, 0.3f, 0.2f), null, 0.3f));
                    mz = 0.78f; break;
                case 5:   // arc gauntlet
                    b.Prim(gun, PrimitiveType.Sphere, new Vector3(0, 0, 0.1f), Vector3.one * 0.15f, CMat(new Color(0.5f, 0.85f, 1f), null, 0.9f, 0f, 3f));
                    b.Prim(gun, PrimitiveType.Cylinder, new Vector3(0, 0, 0.0f), new Vector3(0.1f, 0.05f, 0.1f), gunM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    mz = 0.2f; break;
                default:  // pistol
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, 0.025f, 0.1f), new Vector3(0.032f, 0.042f, 0.2f), gunM);
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.005f, 0.07f), new Vector3(0.03f, 0.03f, 0.12f), CMat(new Color(0.22f, 0.23f, 0.26f), null, 0.5f, 0.6f));
                    b.Prim(gun, PrimitiveType.Cube, new Vector3(0, -0.055f, 0.0f), new Vector3(0.03f, 0.1f, 0.05f), CMat(new Color(0.1f, 0.08f, 0.07f), null, 0.3f)).transform.localRotation = Quaternion.Euler(-12, 0, 0);
                    mz = 0.21f; break;
            }
            return Marker(gun, new Vector3(0, 0.02f, mz));
        }

        // ------------------------------------------------------------------ dog
        static EnemyRig BuildDog(Enemy e)
        {
            int h = Mathf.Abs((int)(e.X * 5.1f + e.Y * 9.7f));
            Color32 coat = (h % 3) == 0 ? new Color32(92, 62, 36, 255) : (h % 3) == 1 ? new Color32(54, 46, 40, 255) : new Color32(138, 100, 58, 255);
            var R = new EnemyRig { IsDog = true, Melee = true, Scale = 1f };
            var b = new B { R = R };
            R.Root = new GameObject("dog");
            var body = new GameObject("body").transform; body.SetParent(R.Root.transform, false); R.Body = body;
            var fur = CMat(Color.white, Skins.Fur(coat, h % 7), 0.12f, 0f, 0f, 2f);
            var furD = CMat(new Color(0.75f, 0.7f, 0.68f), Skins.Fur(coat, h % 7 + 1), 0.1f, 0f, 0f, 2f);
            var nose = CMat(new Color(0.04f, 0.04f, 0.04f), null, 0.7f);
            var white = CMat(new Color(0.95f, 0.94f, 0.9f), null, 0.5f);
            var tongue = CMat(new Color(0.75f, 0.2f, 0.25f), null, 0.6f);

            b.Prim(body, PrimitiveType.Sphere, new Vector3(0, 0.62f, 0.2f), new Vector3(0.38f, 0.4f, 0.55f), fur);          // chest
            b.Prim(body, PrimitiveType.Sphere, new Vector3(0, 0.6f, -0.3f), new Vector3(0.34f, 0.36f, 0.5f), furD);         // haunch
            b.Prim(body, PrimitiveType.Capsule, new Vector3(0, 0.6f, -0.05f), new Vector3(0.3f, 0.2f, 0.3f), fur).transform.localRotation = Quaternion.Euler(90, 0, 0);
            b.Prim(body, PrimitiveType.Capsule, new Vector3(0, 0.82f, 0.46f), new Vector3(0.17f, 0.14f, 0.17f), fur).transform.localRotation = Quaternion.Euler(-35, 0, 0);   // neck
            b.Prim(body, PrimitiveType.Capsule, new Vector3(0, 0.78f, -0.62f), new Vector3(0.06f, 0.2f, 0.06f), furD).transform.localRotation = Quaternion.Euler(-50, 0, 0);   // tail

            R.Head = Pivot(body, new Vector3(0, 0.9f, 0.6f), "head");
            b.Mesh(R.Head, SpherePart(), Vector3.zero, new Vector3(0.2f, 0.2f, 0.25f), fur);
            b.Prim(R.Head, PrimitiveType.Capsule, new Vector3(0, -0.04f, 0.18f), new Vector3(0.1f, 0.11f, 0.1f), furD).transform.localRotation = Quaternion.Euler(90, 0, 0);   // muzzle
            b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(0, -0.01f, 0.34f), new Vector3(0.06f, 0.045f, 0.05f), nose);
            b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(-0.095f, 0.085f, -0.03f), new Vector3(0.05f, 0.14f, 0.1f), furD).transform.localRotation = Quaternion.Euler(0, 0, 20);
            b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(0.095f, 0.085f, -0.03f), new Vector3(0.05f, 0.14f, 0.1f), furD).transform.localRotation = Quaternion.Euler(0, 0, -20);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(sx * 0.06f, 0.05f, 0.15f), Vector3.one * 0.04f, CMat(new Color(1f, 0.8f, 0.1f), null, 0.9f, 0f, 1.5f));
                b.Prim(R.Head, PrimitiveType.Sphere, new Vector3(sx * 0.06f, 0.05f, 0.172f), Vector3.one * 0.016f, nose);
            }
            R.Jaw = Pivot(R.Head, new Vector3(0, -0.085f, 0.1f), "jaw");
            b.Prim(R.Jaw, PrimitiveType.Capsule, new Vector3(0, 0, 0.1f), new Vector3(0.075f, 0.1f, 0.06f), furD).transform.localRotation = Quaternion.Euler(90, 0, 0);
            b.Prim(R.Jaw, PrimitiveType.Sphere, new Vector3(0, 0.018f, 0.1f), new Vector3(0.05f, 0.012f, 0.14f), tongue);
            for (int i = 0; i < 3; i++)
            {
                b.Prim(R.Jaw, PrimitiveType.Cube, new Vector3(-0.026f, 0.03f, 0.15f - i * 0.03f), new Vector3(0.008f, 0.025f, 0.008f), white);
                b.Prim(R.Jaw, PrimitiveType.Cube, new Vector3(0.026f, 0.03f, 0.15f - i * 0.03f), new Vector3(0.008f, 0.025f, 0.008f), white);
                b.Prim(R.Head, PrimitiveType.Cube, new Vector3(-0.026f, -0.075f, 0.26f - i * 0.03f), new Vector3(0.008f, 0.025f, 0.008f), white);
                b.Prim(R.Head, PrimitiveType.Cube, new Vector3(0.026f, -0.075f, 0.26f - i * 0.03f), new Vector3(0.008f, 0.025f, 0.008f), white);
            }

            R.DogLegs = new Transform[4];
            int k = 0;
            foreach (var (x, z, front) in new[] { (-0.14f, 0.3f, true), (0.14f, 0.3f, true), (-0.15f, -0.38f, false), (0.15f, -0.38f, false) })
            {
                var leg = Pivot(body, new Vector3(x, 0.5f, z), "leg");
                if (front)
                {
                    b.Limb(leg, 0.5f, 0.058f, fur);
                    b.Prim(leg, PrimitiveType.Sphere, new Vector3(0, -0.5f, 0.02f), new Vector3(0.08f, 0.05f, 0.12f), furD);
                }
                else
                {
                    b.Prim(leg, PrimitiveType.Capsule, new Vector3(0, -0.12f, -0.05f), new Vector3(0.12f, 0.15f, 0.12f), furD).transform.localRotation = Quaternion.Euler(-20, 0, 0);
                    b.Limb(leg, 0.5f, 0.055f, fur);
                    b.Prim(leg, PrimitiveType.Sphere, new Vector3(0, -0.5f, 0.02f), new Vector3(0.08f, 0.05f, 0.12f), furD);
                }
                R.DogLegs[k++] = leg;
            }
            R.Muzzle = Marker(R.Head, new Vector3(0, 0, 0.3f));
            return R;
        }
    }
}
