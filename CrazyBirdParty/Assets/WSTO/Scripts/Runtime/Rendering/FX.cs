using UnityEngine;

namespace WSTO
{
    /// <summary>
    /// Particle effects. Each effect type is a single world-space ParticleSystem that emits on demand,
    /// which keeps draw calls and allocations minimal on mobile.
    /// </summary>
    public class FX : MonoBehaviour
    {
        public static FX Instance { get; private set; }

        ParticleSystem confetti, puff, splash, stars, tears, hearts, sparks;
        static Texture2D circleTex;
        Material softMat, squareMat;

        public static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("[FX]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FX>();
            Instance.Build();
        }

        static Texture2D CircleTexture()
        {
            if (circleTex != null) return circleTex;
            const int n = 32;
            circleTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "WSTO_Circle" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01((1f - d) * 3f) * 255);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            circleTex.SetPixels32(px);
            circleTex.Apply(false, true);
            return circleTex;
        }

        void Build()
        {
            var shader = Shader.Find("Sprites/Default");
            softMat = new Material(shader) { name = "WSTO_FX_Soft", mainTexture = CircleTexture() };
            squareMat = new Material(shader) { name = "WSTO_FX_Square" };

            confetti = Make("Confetti", squareMat, 2.2f, 0.18f, 1.6f, 400, true);
            puff = Make("Puff", softMat, 0.6f, 0.6f, -0.05f, 200, false);
            splash = Make("Splash", softMat, 0.9f, 0.35f, 1.4f, 200, false);
            stars = Make("Stars", softMat, 1.0f, 0.25f, -0.2f, 100, false);
            tears = Make("Tears", softMat, 0.8f, 0.14f, 1.2f, 100, false);
            hearts = Make("Hearts", softMat, 1.2f, 0.3f, -0.3f, 100, false);
            sparks = Make("Sparks", softMat, 0.5f, 0.2f, 0.6f, 200, false);
        }

        ParticleSystem Make(string name, Material mat, float life, float size, float gravity, int max, bool spin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = life;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            if (spin)
            {
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int count, float speed, Color color, float sizeMul = 1f, float upBias = 0.5f, float spread = 0.2f)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams();
            float baseSize = ps.main.startSize.constant;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * upBias + (1 - upBias) * dir.y;
                ep.position = pos + Random.insideUnitSphere * spread;
                ep.velocity = dir.normalized * speed * Random.Range(0.5f, 1.1f);
                ep.startColor = color;
                ep.startSize = baseSize * sizeMul * Random.Range(0.7f, 1.3f);
                ep.rotation = Random.Range(0f, 360f);
                ps.Emit(ep, 1);
            }
        }

        static readonly Color[] ConfettiColors = { Palette.Violet, Palette.Turquoise, Palette.Gold, Palette.Pink, Palette.Coral, Palette.Cloud };

        public static void Confetti(Vector3 pos, int count = 60)
        {
            if (Instance == null) return;
            for (int i = 0; i < count; i++) Emit(Instance.confetti, pos, 1, 7f, ConfettiColors[i % ConfettiColors.Length], 1f, 0.9f, 0.4f);
        }

        public static void Puff(Vector3 pos, int count = 8, float size = 1f) { if (Instance) Emit(Instance.puff, pos, count, 1.5f, new Color(1, 1, 1, 0.8f), size, 0.6f, 0.3f); }
        public static void Splash(Vector3 pos) { if (Instance) Emit(Instance.splash, pos, 30, 6f, new Color(0.75f, 0.95f, 1f, 0.9f), 1f, 1f, 0.5f); }
        public static void Stars(Vector3 pos, int count = 6) { if (Instance) Emit(Instance.stars, pos, count, 1.5f, Palette.Gold, 1f, 0.8f, 0.3f); }
        public static void Tears(Vector3 pos, int count = 2) { if (Instance) Emit(Instance.tears, pos, count, 1.8f, new Color(0.5f, 0.8f, 1f, 1f), 1f, 0.6f, 0.05f); }
        public static void Hearts(Vector3 pos, int count = 5) { if (Instance) Emit(Instance.hearts, pos, count, 1.2f, Palette.Pink, 1f, 0.9f, 0.3f); }
        public static void Sparks(Vector3 pos, Color c, int count = 12) { if (Instance) Emit(Instance.sparks, pos, count, 5f, c, 1f, 0.5f, 0.2f); }
        public static void Anger(Vector3 pos) { if (Instance) Emit(Instance.puff, pos, 3, 1.5f, new Color(0.35f, 0.35f, 0.4f, 0.8f), 0.6f, 1f, 0.1f); }
    }
}
