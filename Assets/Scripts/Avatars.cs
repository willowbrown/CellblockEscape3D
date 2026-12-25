using System.Collections.Generic;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>
    /// Human enemies drawn with Microsoft Rocketbox avatars (Assets/Resources/Avatars, see THIRD-PARTY-NOTICES.md).
    /// The game's own walk / aim / death animation drives a set of invisible joints; the avatar's bones copy them.
    /// If an avatar is missing, the older code-built character is used instead.
    /// </summary>
    static partial class Models
    {
        public struct BoneBind { public Transform Bone, Joint; public Quaternion Rest; }

        const float AvatarHeight = 1.85f;

        // one entry per boss id (10 and 12 are the twins)
        static readonly string[] BossAvatars =
        {
            "Business_Male_01", "Male_Adult_08", "Military_Male_01", "Military_Male_02", "Medical_Male_01",
            "Construction_Male_01", "Police_Male_02", "Military_Male_02", "Male_Adult_08", "Police_Male_04",
            "Business_Male_04", "Business_Male_01", "Business_Male_04",
        };

        static string AvatarFor(Enemy e, Look L)
        {
            if (e.IsBoss) return BossAvatars[e.BossId % BossAvatars.Length];
            string[] pool;
            switch (e.K)
            {
                case Kind.Riot: pool = new[] { "Police_Male_02", "Police_Female_01" }; break;
                case Kind.Sniper: pool = new[] { "Military_Male_01", "Military_Male_02" }; break;
                case Kind.Brute: pool = new[] { "Male_Adult_01", "Male_Adult_08" }; break;
                default: pool = new[] { "Police_Male_01", "Police_Male_04", "Security_Male_01" }; break;
            }
            return pool[L.Seed % pool.Length];
        }

        /// <summary>Colour multiplied over the clothes, so bosses stay recognisable.</summary>
        static Color ClothesTint(Enemy e)
        {
            if (!e.IsBoss || e.BossId == 3) return Color.white;   // the Rat King keeps his uniform's own colours
            Color uni = e.Def.Uni;
            float max = Mathf.Max(uni.r, uni.g, uni.b, 0.01f);
            var hue = new Color(uni.r / max, uni.g / max, uni.b / max);
            return Color.Lerp(Color.white, hue, 0.6f) * Mathf.Lerp(0.6f, 1f, max);
        }

        static Material AvatarMaterial(string avatar, string name, Color tint, bool inmate)
        {
            bool cutout = name.Contains("opacity");
            bool skin = name.Contains("head") || cutout;
            Color c = skin ? Color.white : tint; c.a = 1f;
            bool jumpsuit = inmate && name.Contains("body");   // orange prison clothes, skin left alone
            string key = $"avatar|{avatar}|{name}|{c}|{jumpsuit}";
            if (mats.TryGetValue(key, out var m) && m != null) return m;

            string path = $"Avatars/{avatar}/{name}_color";
            var tex = Resources.Load<Texture2D>(jumpsuit ? path + "_inmate" : path);
            if (tex == null) tex = Resources.Load<Texture2D>(path + "_acu");
            if (tex == null) Debug.LogWarning("avatar texture missing: " + path);

            if (std == null) std = Shader.Find("Standard");
            m = new Material(std) { color = c, mainTexture = tex };
            m.SetFloat("_Glossiness", 0.12f); m.SetFloat("_Metallic", 0f);
            // a little self-light so people stay readable in dark corridors
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", c * 0.22f);
            if (cutout)   // hair and eyelashes
            {
                m.SetFloat("_Mode", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = 2450;
            }
            mats[key] = m;
            return m;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name)) return t;
            return null;
        }

        static EnemyRig BuildAvatar(Enemy e, Look L)
        {
            string name = AvatarFor(e, L);
            var prefab = Resources.Load<GameObject>($"Avatars/{name}/{name}");
            if (prefab == null) return null;

            var R = new EnemyRig { Scale = L.Scale, Melee = e.Melee || L.Weapon == 2 };
            var b = new B { R = R };
            R.Root = new GameObject(e.IsBoss ? e.Def.Name : "enemy");
            var body = new GameObject("body").transform; body.SetParent(R.Root.transform, false);
            R.Body = body;

            var model = Object.Instantiate(prefab, body, false);
            var animator = model.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;

            Transform thighL = Find(model.transform, "L Thigh"), thighR = Find(model.transform, "R Thigh"),
                      calfL = Find(model.transform, "L Calf"), calfR = Find(model.transform, "R Calf"),
                      footL = Find(model.transform, "L Foot"), footR = Find(model.transform, "R Foot"),
                      toeL = Find(model.transform, "L Toe0"),
                      upperL = Find(model.transform, "L UpperArm"), upperR = Find(model.transform, "R UpperArm"),
                      foreL = Find(model.transform, "L Forearm"), foreR = Find(model.transform, "R Forearm"),
                      handL = Find(model.transform, "L Hand"), handR = Find(model.transform, "R Hand"),
                      head = Find(model.transform, "Head");
            if (!thighL || !thighR || !calfL || !calfR || !footL || !footR || !upperL || !upperR || !foreL || !foreR || !handL || !handR || !head)
            {
                Debug.LogWarning("avatar skeleton not recognised: " + name);
                Object.Destroy(R.Root);
                return null;
            }

            // face +Z (toes point forward)
            if (toeL != null)
            {
                var f = toeL.position - footL.position; f.y = 0;
                if (f.sqrMagnitude > 1e-8f) model.transform.rotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * model.transform.rotation;
            }

            // same height for every file, feet on the floor
            var rends = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (rends.Length == 0) { Object.Destroy(R.Root); return null; }
            var bounds = rends[0].bounds;
            foreach (var r in rends) bounds.Encapsulate(r.bounds);
            float k = AvatarHeight / Mathf.Max(0.001f, bounds.size.y);
            model.transform.localScale *= k;
            model.transform.localPosition = new Vector3(0, -bounds.min.y * k, 0);

            Color tint = ClothesTint(e);
            foreach (var r in rends)
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++) dst[i] = AvatarMaterial(name, src[i] != null ? src[i].name : "", tint, e.K == Kind.Brute && !e.IsBoss);
                r.sharedMaterials = dst;
                r.updateWhenOffscreen = true;
                R.Rends.Add(r); R.Base.Add(tint);
            }

            // arms hang down from the T-pose
            Aim(upperL, foreL, new Vector3(-0.12f, -1f, 0f)); Aim(upperR, foreR, new Vector3(0.12f, -1f, 0f));
            Aim(foreL, handL, new Vector3(-0.04f, -1f, 0.08f)); Aim(foreR, handR, new Vector3(0.04f, -1f, 0.08f));

            // the joints the game animates, placed where the avatar's joints are
            R.LegL = JointAt(body, thighL, "hipL"); R.LegR = JointAt(body, thighR, "hipR");
            R.KneeL = JointAt(R.LegL, calfL, "kneeL"); R.KneeR = JointAt(R.LegR, calfR, "kneeR");
            R.ArmL = JointAt(body, upperL, "shoulderL"); R.ArmR = JointAt(body, upperR, "shoulderR");
            R.ElbowL = JointAt(R.ArmL, foreL, "elbowL"); R.ElbowR = JointAt(R.ArmR, foreR, "elbowR");
            R.Head = JointAt(body, head, "head");

            // parents before children
            Bind(R, thighL, R.LegL); Bind(R, thighR, R.LegR); Bind(R, calfL, R.KneeL); Bind(R, calfR, R.KneeR);
            Bind(R, upperL, R.ArmL); Bind(R, upperR, R.ArmR); Bind(R, foreL, R.ElbowL); Bind(R, foreR, R.ElbowR);
            Bind(R, head, R.Head);

            // weapon: built along the forearm, then carried by the hand bone
            var gun = Pivot(body, body.InverseTransformPoint(handR.position), "weapon");
            gun.localRotation = Quaternion.Euler(90, 0, 0);
            R.Muzzle = BuildWeapon(b, gun, L, e);
            gun.SetParent(handR, true);

            if (e.K == Kind.Riot && !e.IsBoss)
            {
                var shield = Pivot(body, body.InverseTransformPoint(handL.position), "shield");
                b.Prim(shield, PrimitiveType.Cube, new Vector3(-0.04f, 0.2f, 0.14f), new Vector3(0.42f, 0.72f, 0.035f), CMat(new Color(0.18f, 0.2f, 0.22f), null, 0.5f));
                b.Prim(shield, PrimitiveType.Cube, new Vector3(-0.04f, 0.2f, 0.163f), new Vector3(0.36f, 0.66f, 0.012f), CMat(new Color(0.55f, 0.65f, 0.7f), null, 0.9f, 0.1f));
                shield.SetParent(handL, true);
            }

            // whole character size (bosses and brutes are larger)
            body.localScale = Vector3.one * L.Scale;

            if (L.Aura.a > 10) AddAura(body, L);
            AddFlash(R, R.Muzzle, L.Weapon == 5 ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.8f, 0.35f));
            return R;
        }

        static void Aim(Transform bone, Transform child, Vector3 dir)
            => bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir.normalized) * bone.rotation;

        static Transform JointAt(Transform parent, Transform bone, string name)
        {
            var t = Pivot(parent, Vector3.zero, name);
            t.position = bone.position;
            return t;
        }

        // called while every joint is still unrotated, so the bone's world rotation is its rest pose
        static void Bind(EnemyRig r, Transform bone, Transform joint)
            => r.Binds.Add(new BoneBind { Bone = bone, Joint = joint, Rest = Quaternion.Inverse(joint.rotation) * bone.rotation });
    }
}
