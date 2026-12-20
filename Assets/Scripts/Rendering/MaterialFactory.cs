using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeWorld.Rendering
{
    /// <summary>
    /// Crea materiales por código, funcionando tanto si el proyecto usa el render clásico
    /// ("Built-in") como URP (el que traen por defecto las plantillas 3D de Unity 6).
    /// Así no hace falta crear materiales a mano en el editor.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _lit;
        private static readonly Dictionary<Color, Material> OpaqueCache = new Dictionary<Color, Material>();
        private static readonly Dictionary<Color, Material> TransparentCache = new Dictionary<Color, Material>();

        private static bool IsUrp => GraphicsSettings.currentRenderPipeline != null;

        private static Shader LitShader
        {
            get
            {
                if (_lit != null) return _lit;
                if (IsUrp) _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                if (_lit == null) _lit = Shader.Find("Unlit/Color");
                return _lit;
            }
        }

        /// <summary>Material opaco compartido (se reutiliza para el mismo color).</summary>
        public static Material Opaque(Color color)
        {
            if (OpaqueCache.TryGetValue(color, out var cached) && cached != null) return cached;
            var m = NewOpaque(color);
            OpaqueCache[color] = m;
            return m;
        }

        /// <summary>Material opaco nuevo (no compartido), por si quieres modificarlo luego.</summary>
        public static Material NewOpaque(Color color)
        {
            var m = new Material(LitShader);
            SetColor(m, color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            return m;
        }

        /// <summary>Material semitransparente compartido (se reutiliza para el mismo color+transparencia).</summary>
        public static Material TransparentShared(Color color)
        {
            if (TransparentCache.TryGetValue(color, out var cached) && cached != null) return cached;
            var m = Transparent(color);
            TransparentCache[color] = m;
            return m;
        }

        /// <summary>Material semitransparente (para la zona de alcance y la previsualización).</summary>
        public static Material Transparent(Color color)
        {
            var m = NewOpaque(color);
            if (m.HasProperty("_Surface"))
            {
                // URP
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                SetIntIfExists(m, "_SrcBlend", (int)BlendMode.SrcAlpha);
                SetIntIfExists(m, "_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                SetIntIfExists(m, "_SrcBlendAlpha", (int)BlendMode.One);
                SetIntIfExists(m, "_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                SetIntIfExists(m, "_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                // Built-in "Standard" en modo Fade
                if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 2f);
                m.SetOverrideTag("RenderType", "Transparent");
                SetIntIfExists(m, "_SrcBlend", (int)BlendMode.SrcAlpha);
                SetIntIfExists(m, "_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                SetIntIfExists(m, "_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public static void SetColor(Material m, Color color)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        }

        private static void SetIntIfExists(Material m, string property, int value)
        {
            if (m.HasProperty(property)) m.SetFloat(property, value);
        }
    }
}
