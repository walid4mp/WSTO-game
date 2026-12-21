using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WSTO
{
    /// <summary>
    /// Creates and caches materials at runtime. Prefers URP shaders (made available to the player
    /// build via Always Included Shaders by the editor setup), with built-in fallbacks.
    /// </summary>
    public static class Mat
    {
        static readonly Dictionary<long, Material> lit = new Dictionary<long, Material>();
        static readonly Dictionary<long, Material> unlit = new Dictionary<long, Material>();
        static Shader litShader, unlitShader, vertexColorShader;
        static Material vertexColorMat;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Glossiness = Shader.PropertyToID("_Glossiness");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public static bool UsingUrp => GraphicsSettings.currentRenderPipeline != null;

        static Shader Find(params string[] names)
        {
            foreach (var n in names)
            {
                var s = Shader.Find(n);
                if (s != null && s.isSupported) return s;
            }
            return null;
        }

        static Shader LitShader => litShader != null ? litShader : (litShader = UsingUrp
            ? Find("Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Sprites/Default")
            : Find("Standard", "Legacy Shaders/Diffuse", "Sprites/Default"));

        static Shader UnlitShader => unlitShader != null ? unlitShader : (unlitShader = UsingUrp
            ? Find("Universal Render Pipeline/Unlit", "Sprites/Default")
            : Find("Unlit/Color", "Sprites/Default"));

        /// <summary>Unlit, vertex-coloured, double sided. Always included in builds by default.</summary>
        public static Material VertexColor
        {
            get
            {
                if (vertexColorMat == null)
                {
                    if (vertexColorShader == null) vertexColorShader = Shader.Find("Sprites/Default");
                    vertexColorMat = new Material(vertexColorShader) { name = "WSTO_VertexColor" };
                }
                return vertexColorMat;
            }
        }

        static long Key(Color c, float gloss, float emission)
        {
            Color32 k = c;
            return ((long)k.r << 32) | ((long)k.g << 24) | ((long)k.b << 16) | ((long)Mathf.RoundToInt(gloss * 15) << 8) | (long)Mathf.RoundToInt(Mathf.Clamp01(emission) * 15);
        }

        public static Material Lit(Color c, float gloss = 0.25f, float emission = 0f)
        {
            long key = Key(c, gloss, emission);
            if (lit.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitShader) { name = "WSTO_Lit_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
            SetColor(m, c);
            if (m.HasProperty(Smoothness)) m.SetFloat(Smoothness, gloss);
            if (m.HasProperty(Glossiness)) m.SetFloat(Glossiness, gloss);
            if (UsingUrp && m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", gloss > 0.4f ? 1f : 0f);
            if (emission > 0f && m.HasProperty(EmissionColor))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionColor, c * emission);
            }
            lit[key] = m;
            return m;
        }

        public static Material Unlit(Color c)
        {
            long key = Key(c, 0, 0);
            if (unlit.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(UnlitShader) { name = "WSTO_Unlit_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
            SetColor(m, c);
            unlit[key] = m;
            return m;
        }

        /// <summary>Unique (uncached) transparent material, used for water, glass and ghosts.</summary>
        public static Material Transparent(Color c)
        {
            Material m;
            if (UsingUrp)
            {
                m = new Material(Find("Universal Render Pipeline/Unlit", "Sprites/Default"));
                if (m.HasProperty("_Surface"))
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
            }
            else
            {
                m = new Material(Find("Sprites/Default"));
            }
            SetColor(m, c);
            m.name = "WSTO_Transparent";
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, c);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }

        public static void ClearCache()
        {
            lit.Clear();
            unlit.Clear();
        }
    }
}
