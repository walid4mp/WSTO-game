using UnityEngine;
using UnityEngine.Rendering;

namespace WSTO
{
    /// <summary>Shared Crazy Island scenery: sky, sun, sea, distant islands, clouds and props.</summary>
    public static class EnvironmentKit
    {
        public const float SeaLevel = -2f;

        public static void BuildBase(Transform root, Color? skyTop = null, Color? horizon = null)
        {
            var top = skyTop ?? Palette.Hex("#4FA8F0");
            var hor = horizon ?? Palette.Hex("#BDEBFF");
            Shapes.SkyDome(root, top, hor, Palette.Hex("#2A9FB8"));

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#BFD8FF");
            RenderSettings.ambientEquatorColor = Palette.Hex("#C7B8F0");
            RenderSettings.ambientGroundColor = Palette.Hex("#6A6A8A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = hor;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 380f;
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.Cam.backgroundColor = hor;

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Hex("#FFF2DC");
            sun.intensity = 1.15f;
            sun.shadows = QualityManager.ShadowsEnabled ? LightShadows.Soft : LightShadows.None;
            sun.shadowStrength = 0.55f;
            RenderSettings.sun = sun;

            // Sea: big flat cylinder; colour slightly glossy. Gentle bob animation keeps it alive.
            var sea = Shapes.Prim(PrimitiveType.Cylinder, "Sea", root, new Vector3(0, SeaLevel - 0.5f, 0), new Vector3(900f, 0.5f, 900f), Palette.Sea, false, null, 0.7f);
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var bob = sea.AddComponent<Bobber>(); bob.amplitude = 0.08f; bob.speed = 0.8f; bob.spin = 0f;
        }

        public static void DistantIslands(Transform root, Vector3 center, float radius, int count, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = (float)(i / (double)count * Mathf.PI * 2 + rng.NextDouble() * 0.4);
                float r = radius * (0.9f + (float)rng.NextDouble() * 0.4f);
                var p = center + new Vector3(Mathf.Cos(a) * r, SeaLevel, Mathf.Sin(a) * r);
                float s = 10f + (float)rng.NextDouble() * 18f;
                Shapes.Ball("Island", root, p, new Vector3(s * 2.2f, s * 0.7f, s * 2f), Palette.Sand);
                Shapes.Ball("Hill", root, p + Vector3.up * s * 0.15f, new Vector3(s * 1.5f, s * 0.9f, s * 1.3f), Palette.Leaf);
                for (int k = 0; k < 2; k++) PalmTree(root, p + new Vector3((float)rng.NextDouble() * s - s / 2, s * 0.3f, (float)rng.NextDouble() * s - s / 2), 1.4f + (float)rng.NextDouble());
            }
        }

        public static void Clouds(Transform root, Vector3 center, float radius, int count, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var p = center + new Vector3(((float)rng.NextDouble() - 0.5f) * radius * 2, 35f + (float)rng.NextDouble() * 25f, ((float)rng.NextDouble() - 0.5f) * radius * 2);
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(root, false);
                cloud.localPosition = p;
                for (int k = 0; k < 4; k++)
                {
                    float s = 5f + (float)rng.NextDouble() * 6f;
                    var puff = Shapes.Part("Puff", cloud, Shapes.PrimitiveMesh(PrimitiveType.Sphere), Mat.Unlit(Color.white), new Vector3(k * 4f - 6f, (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 3f), new Vector3(s * 1.4f, s, s), null, false);
                    puff.GetComponent<MeshRenderer>().receiveShadows = false;
                }
                var b = cloud.gameObject.AddComponent<Bobber>(); b.amplitude = 1.2f; b.speed = 0.2f; b.spin = 0f;
            }
        }

        public static void PalmTree(Transform root, Vector3 pos, float scale = 1f)
        {
            var t = new GameObject("Palm").transform;
            t.SetParent(root, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * scale;
            Color trunk = Palette.Hex("#B07B4A");
            for (int i = 0; i < 5; i++)
                Shapes.Cyl("Trunk", t, new Vector3(i * 0.12f, 0.5f + i * 0.9f, 0), new Vector3(0.45f - i * 0.04f, 0.5f, 0.45f - i * 0.04f), i % 2 == 0 ? trunk : Palette.Darken(trunk, 0.1f), false, Quaternion.Euler(0, 0, -5 - i * 2));
            var top = new Vector3(0.6f, 4.6f, 0);
            for (int i = 0; i < 6; i++)
            {
                var leaf = Shapes.Ball("Leaf", t, top, new Vector3(0.6f, 0.15f, 2.8f), i % 2 == 0 ? Palette.Leaf : Palette.Darken(Palette.Leaf, 0.15f));
                leaf.transform.localRotation = Quaternion.Euler(25f, i * 60f, 0);
                leaf.transform.localPosition = top + leaf.transform.localRotation * new Vector3(0, 0, 1.2f);
            }
            Shapes.Ball("Coconut", t, top + new Vector3(0.2f, -0.3f, 0.2f), Vector3.one * 0.35f, Palette.Hex("#6B4A2B"));
            Shapes.Ball("Coconut", t, top + new Vector3(-0.2f, -0.3f, 0.1f), Vector3.one * 0.35f, Palette.Hex("#6B4A2B"));
            // collider for the trunk so birds bump into it
            var col = t.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0.25f, 2.3f, 0); col.height = 4.6f; col.radius = 0.25f;
        }

        public static void Balloon(Transform root, Vector3 pos, Color c)
        {
            var b = Shapes.Ball("Balloon", root, pos, new Vector3(1.1f, 1.35f, 1.1f), c);
            b.GetComponent<MeshRenderer>().sharedMaterial = Mat.Lit(c, 0.8f);
            Shapes.Cyl("String", b.transform, new Vector3(0, -1.2f, 0), new Vector3(0.02f, 0.8f, 0.02f), Color.white, false);
            var bob = b.AddComponent<Bobber>(); bob.amplitude = 0.4f; bob.speed = 1f + Random.value; bob.spin = 15f;
        }

        public static void Flag(Transform root, Vector3 pos, Color c)
        {
            Shapes.Cyl("Pole", root, pos + Vector3.up * 2f, new Vector3(0.12f, 2f, 0.12f), Palette.Cloud, false);
            Shapes.Box("Flag", root, pos + new Vector3(0.6f, 3.4f, 0), new Vector3(1.2f, 0.8f, 0.05f), c, false);
        }

        /// <summary>Stylized rounded platform: main slab with a rim and soft underside.</summary>
        public static GameObject Platform(Transform root, string name, Vector3 center, Vector3 size, Color top, Color side)
        {
            var go = Shapes.Box(name, root, center, size, top, true);
            Shapes.Box("Rim", go.transform, new Vector3(0, -0.5f - 0.15f / size.y, 0), new Vector3(1.04f, 0.3f / size.y, 1.04f), side, false);
            Shapes.Ball("Under", go.transform, new Vector3(0, -0.9f, 0), new Vector3(0.9f, 1.4f / Mathf.Max(0.5f, size.y), 0.9f), Palette.Darken(side, 0.25f));
            return go;
        }

        public static GameObject Disc(Transform root, string name, Vector3 center, float radius, float height, Color top, Color side)
        {
            var go = Shapes.Cyl(name, root, center, new Vector3(radius * 2, height * 0.5f, radius * 2), top, true);
            Shapes.Cyl("Band", go.transform, new Vector3(0, -0.9f, 0), new Vector3(1.03f, 0.3f, 1.03f), side, false);
            Shapes.Ball("Under", go.transform, new Vector3(0, -2.4f, 0), new Vector3(0.9f, 3f, 0.9f), Palette.Darken(side, 0.2f));
            return go;
        }

        public static void Arch(Transform root, Vector3 pos, float width, Color a, Color b)
        {
            Shapes.Cyl("PostL", root, pos + new Vector3(-width / 2, 2.5f, 0), new Vector3(0.6f, 2.5f, 0.6f), a, true);
            Shapes.Cyl("PostR", root, pos + new Vector3(width / 2, 2.5f, 0), new Vector3(0.6f, 2.5f, 0.6f), a, true);
            Shapes.Box("Banner", root, pos + new Vector3(0, 5.4f, 0), new Vector3(width + 1f, 1.2f, 0.4f), b, false);
            for (int i = 0; i < 8; i++)
                Shapes.Box("Check", root, pos + new Vector3(-width / 2 + 0.5f + i * width / 8f, 5.4f, -0.22f), new Vector3(width / 16f, 1.2f, 0.05f), i % 2 == 0 ? Color.white : Palette.Ink, false);
        }

        /// <summary>Low-cost spectator crowd: simplified birds that bounce and cheer (no physics, no AI).</summary>
        public static void Crowd(Transform root, Vector3 start, Vector3 step, int count, int seed)
        {
            var rng = new System.Random(seed);
            var cols = new[] { Palette.Violet, Palette.Turquoise, Palette.Gold, Palette.Pink, Palette.Coral, Palette.TeamBlue, Palette.Leaf };
            for (int i = 0; i < count; i++)
            {
                var c = cols[rng.Next(cols.Length)];
                var t = new GameObject("Fan").transform;
                t.SetParent(root, false);
                t.localPosition = start + step * i;
                Shapes.Ball("Body", t, new Vector3(0, 0.5f, 0), new Vector3(0.8f, 0.8f, 0.8f), c);
                Shapes.Ball("Head", t, new Vector3(0, 1.05f, 0.05f), Vector3.one * 0.55f, c);
                Shapes.Ball("EyeL", t, new Vector3(-0.12f, 1.12f, 0.27f), Vector3.one * 0.14f, Color.white);
                Shapes.Ball("EyeR", t, new Vector3(0.12f, 1.12f, 0.27f), Vector3.one * 0.14f, Color.white);
                Shapes.ConePart("Beak", t, new Vector3(0, 1.0f, 0.3f), new Vector3(0.12f, 0.2f, 0.1f), Palette.Gold, Quaternion.Euler(90, 0, 0));
                var b = t.gameObject.AddComponent<Bobber>(); b.amplitude = 0.15f + (float)rng.NextDouble() * 0.2f; b.speed = 5f + (float)rng.NextDouble() * 4f; b.spin = 0f;
            }
        }
    }
}
