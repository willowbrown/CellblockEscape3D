using System.Collections.Generic;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Builds every 3D model out of Unity primitives (no imported assets).</summary>
    static partial class Models
    {
        static Shader std;

        public static Material Mat(Color c, float emission = 0f, float smooth = 0.15f)
        {
            if (std == null) std = Shader.Find("Standard");
            var m = new Material(std) { color = c };
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", 0f);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

        public static Material TexMat(Texture2D t, float tilesX = 1, float tilesY = 1)
        {
            if (std == null) std = Shader.Find("Standard");
            var m = new Material(std) { mainTexture = t };
            m.SetFloat("_Glossiness", 0.05f);
            m.SetFloat("_Metallic", 0f);
            m.mainTextureScale = new Vector2(tilesX, tilesY);
            m.enableInstancing = true;
            return m;
        }

        public static GameObject Part(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, string name = "part")
        {
            var g = GameObject.CreatePrimitive(t);
            Object.Destroy(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }



        // ---------------------------------------------------------------- pickups
        public static GameObject BuildItem(ItemKind k)
        {
            var root = new GameObject("item_" + k);
            var rig = new EnemyRig();
            Color glow = Color.clear;
            switch (k)
            {
                case ItemKind.Ammo:
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.24f, 0.28f), Mat(new Color32(84, 96, 48, 255)));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.12f, 0.141f), new Vector3(0.26f, 0.12f, 0.01f), Mat(new Color32(230, 200, 60, 255)));
                    for (int i = 0; i < 4; i++)
                        Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.14f + i * 0.093f, 0.3f, 0), new Vector3(0.06f, 0.07f, 0.06f), Mat(new Color32(205, 160, 50, 255), 0.2f));
                    glow = new Color(1f, 0.85f, 0.3f);
                    break;
                case ItemKind.Medkit:
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.15f, 0), new Vector3(0.44f, 0.3f, 0.3f), Mat(new Color(0.93f, 0.93f, 0.93f)));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.151f), new Vector3(0.07f, 0.2f, 0.01f), Mat(new Color(0.85f, 0.1f, 0.1f), 0.6f));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.151f), new Vector3(0.2f, 0.07f, 0.01f), Mat(new Color(0.85f, 0.1f, 0.1f), 0.6f));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0.33f, 0), new Vector3(0.14f, 0.05f, 0.06f), Mat(new Color(0.45f, 0.45f, 0.5f)));
                    glow = new Color(1f, 0.4f, 0.4f);
                    break;
                case ItemKind.KeyY:
                case ItemKind.KeyR:
                    {
                        var c = k == ItemKind.KeyY ? new Color(1f, 0.82f, 0.15f) : new Color(1f, 0.2f, 0.2f);
                        var m = Mat(c, 1.2f, 0.6f);
                        var ring = Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.17f, 0.3f, 0), new Vector3(0.22f, 0.025f, 0.22f), m);
                        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.17f, 0.3f, 0), new Vector3(0.1f, 0.03f, 0.1f), Mat(new Color(0.05f, 0.05f, 0.05f))).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        Part(root.transform, PrimitiveType.Cube, new Vector3(0.08f, 0.3f, 0), new Vector3(0.4f, 0.06f, 0.035f), m);
                        Part(root.transform, PrimitiveType.Cube, new Vector3(0.2f, 0.25f, 0), new Vector3(0.05f, 0.1f, 0.035f), m);
                        Part(root.transform, PrimitiveType.Cube, new Vector3(0.1f, 0.25f, 0), new Vector3(0.05f, 0.07f, 0.035f), m);
                        glow = c;
                        break;
                    }
                case ItemKind.Shotgun:
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0.1f, 0.25f, 0), new Vector3(0.75f, 0.05f, 0.07f), Mat(new Color(0.14f, 0.15f, 0.17f)));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0.08f, 0.2f, 0), new Vector3(0.6f, 0.04f, 0.06f), Mat(new Color(0.3f, 0.3f, 0.34f)));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(-0.34f, 0.2f, 0), new Vector3(0.32f, 0.1f, 0.07f), Mat(new Color(0.43f, 0.27f, 0.14f)));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0.02f, 0.18f, 0), new Vector3(0.2f, 0.07f, 0.09f), Mat(new Color(0.43f, 0.27f, 0.14f)));
                    glow = new Color(0.6f, 0.8f, 1f);
                    break;
                case ItemKind.Pistol:
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0.05f, 0.25f, 0), new Vector3(0.36f, 0.08f, 0.06f), Mat(new Color(0.25f, 0.26f, 0.3f), 0f, 0.5f));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(-0.07f, 0.17f, 0), new Vector3(0.09f, 0.18f, 0.06f), Mat(new Color(0.15f, 0.12f, 0.1f)));
                    glow = new Color(0.6f, 0.8f, 1f);
                    break;
            }
            if (glow.a > 0)
            {
                var l = new GameObject("glow").AddComponent<Light>();
                l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 0.6f, 0);
                l.type = LightType.Point; l.color = glow; l.range = (k == ItemKind.KeyY || k == ItemKind.KeyR) ? 5f : 3f; l.intensity = (k == ItemKind.KeyY || k == ItemKind.KeyR) ? 1.6f : 0.8f;
            }
            return root;
        }

        // ---------------------------------------------------------------- first-person weapons
        public sealed class ViewModel
        {
            public Transform Root, Pistol, Shotgun;
            public GameObject PistolFlash, ShotgunFlash;
            public Light FlashLight;
        }

        public static ViewModel BuildViewModel(Transform cam)
        {
            var vm = new ViewModel();
            vm.Root = new GameObject("viewmodel").transform;
            vm.Root.SetParent(cam, false);
            var gun = new Color(0.16f, 0.17f, 0.2f); var skin = new Color32(214, 170, 132, 255);
            var orange = new Color32(222, 108, 22, 255); var wood = new Color(0.43f, 0.27f, 0.14f);

            vm.Pistol = new GameObject("pistol").transform; vm.Pistol.SetParent(vm.Root, false);
            vm.Pistol.localPosition = new Vector3(0.19f, -0.22f, 0.5f); vm.Pistol.localScale = Vector3.one * 0.7f;
            Part(vm.Pistol, PrimitiveType.Cube, new Vector3(0, 0.04f, 0.1f), new Vector3(0.055f, 0.07f, 0.3f), Mat(new Color(0.24f, 0.25f, 0.29f), 0f, 0.5f));
            Part(vm.Pistol, PrimitiveType.Cube, new Vector3(0, -0.02f, 0.05f), new Vector3(0.05f, 0.05f, 0.18f), Mat(gun));
            Part(vm.Pistol, PrimitiveType.Cube, new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.14f, 0.07f), Mat(new Color(0.12f, 0.1f, 0.09f))).transform.localRotation = Quaternion.Euler(-12, 0, 0);
            Part(vm.Pistol, PrimitiveType.Cube, new Vector3(0, -0.09f, -0.04f), new Vector3(0.075f, 0.1f, 0.1f), Mat(skin));
            Part(vm.Pistol, PrimitiveType.Cube, new Vector3(0.03f, -0.19f, -0.2f), new Vector3(0.11f, 0.12f, 0.4f), Mat(orange)).transform.localRotation = Quaternion.Euler(-20, 0, 0);
            vm.PistolFlash = Part(vm.Pistol, PrimitiveType.Sphere, new Vector3(0, 0.04f, 0.3f), Vector3.one * 0.12f, Mat(new Color(1f, 0.85f, 0.4f), 4f));
            vm.PistolFlash.SetActive(false);

            vm.Shotgun = new GameObject("shotgun").transform; vm.Shotgun.SetParent(vm.Root, false);
            vm.Shotgun.localPosition = new Vector3(0.17f, -0.21f, 0.45f); vm.Shotgun.localScale = Vector3.one * 0.8f;
            Part(vm.Shotgun, PrimitiveType.Cylinder, new Vector3(-0.015f, 0.03f, 0.35f), new Vector3(0.035f, 0.4f, 0.035f), Mat(gun, 0f, 0.5f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Part(vm.Shotgun, PrimitiveType.Cylinder, new Vector3(0.025f, 0.03f, 0.35f), new Vector3(0.035f, 0.4f, 0.035f), Mat(gun, 0f, 0.5f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Part(vm.Shotgun, PrimitiveType.Cube, new Vector3(0.005f, 0.0f, 0.12f), new Vector3(0.08f, 0.08f, 0.25f), Mat(new Color(0.28f, 0.28f, 0.32f), 0f, 0.5f));
            Part(vm.Shotgun, PrimitiveType.Cube, new Vector3(0.005f, -0.02f, 0.3f), new Vector3(0.09f, 0.06f, 0.2f), Mat(wood));
            Part(vm.Shotgun, PrimitiveType.Cube, new Vector3(0.005f, -0.05f, -0.1f), new Vector3(0.07f, 0.1f, 0.32f), Mat(wood));
            Part(vm.Shotgun, PrimitiveType.Cube, new Vector3(0.0f, -0.07f, 0.3f), new Vector3(0.1f, 0.09f, 0.12f), Mat(skin));
            Part(vm.Shotgun, PrimitiveType.Cube, new Vector3(0.05f, -0.2f, -0.2f), new Vector3(0.13f, 0.12f, 0.4f), Mat(orange)).transform.localRotation = Quaternion.Euler(-20, 0, 0);
            vm.ShotgunFlash = Part(vm.Shotgun, PrimitiveType.Sphere, new Vector3(0, 0.03f, 0.62f), Vector3.one * 0.2f, Mat(new Color(1f, 0.8f, 0.35f), 4f));
            vm.ShotgunFlash.SetActive(false);

            var fl = new GameObject("muzzleLight").AddComponent<Light>();
            fl.transform.SetParent(vm.Root, false); fl.transform.localPosition = new Vector3(0.2f, 0f, 0.9f);
            fl.type = LightType.Point; fl.color = new Color(1f, 0.8f, 0.4f); fl.range = 14f; fl.intensity = 3.5f; fl.enabled = false;
            vm.FlashLight = fl;
            return vm;
        }
    }
}
