using System.Collections.Generic;
using CubeWorld.Characters;
using CubeWorld.Core;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.UI
{
    /// <summary>
    /// Hace una "foto" de cada tipo de bloque al empezar la partida y la guarda como icono
    /// (para el inventario y la mano). Funciona con cualquier forma: cubo, rail y, en el futuro,
    /// modelos hechos en Blender, sin tener que dibujar iconos a mano.
    /// </summary>
    public class BlockIconRenderer : MonoBehaviour
    {
        private const int IconSize = 128;
        private static readonly Vector3 StudioOrigin = new Vector3(0f, -800f, 0f);

        private readonly Dictionary<BlockType, Texture2D> _icons = new Dictionary<BlockType, Texture2D>();

        public void Init(GameContext ctx, Camera mainCamera)
        {
            int layer = ColorPreviewStage.PreviewLayer; // capa que la cámara principal no ve
            mainCamera.cullingMask &= ~(1 << layer);

            var studio = new GameObject("IconStudio").transform;
            studio.SetParent(transform, false);
            studio.position = StudioOrigin;

            var camera = new GameObject("IconCamera").AddComponent<Camera>();
            camera.transform.SetParent(studio, false);
            camera.orthographic = true;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f); // fondo transparente
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            camera.enabled = false; // solo dibuja cuando se lo pedimos (Render)

            var rt = new RenderTexture(IconSize, IconSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = rt;

            foreach (var type in ctx.Blocks.All)
            {
                if (type.InventoryLimit <= 0) continue; // solo lo que puede ir al inventario o a la mano
                _icons[type] = RenderIcon(type, studio, camera, rt, layer);
            }

            camera.targetTexture = null;
            rt.Release();
            Destroy(camera.gameObject);
            Destroy(studio.gameObject);
        }

        private static Texture2D RenderIcon(BlockType type, Transform studio, Camera camera, RenderTexture rt, int layer)
        {
            var visual = type.Shape.Build(studio, type.Color);
            visual.transform.localPosition = Vector3.zero;
            CharacterModel.SetLayerRecursively(visual.transform, layer);

            // Encuadre: vista 3/4 desde arriba, centrada en lo que ocupe el objeto
            var bounds = new Bounds(visual.transform.position, Vector3.zero);
            foreach (var r in visual.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            var dir = Quaternion.Euler(32f, -40f, 0f);
            camera.transform.rotation = dir;
            camera.transform.position = bounds.center - dir * Vector3.forward * 6f;
            camera.orthographicSize = Mathf.Max(bounds.extents.magnitude, 0.3f) * 0.95f;

            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false) { name = "Icon " + type.Id };
            icon.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
            icon.Apply();
            RenderTexture.active = previous;

            visual.SetActive(false);
            Destroy(visual);
            return icon;
        }

        /// <summary>Icono de un tipo de bloque (null si no tiene).</summary>
        public Texture2D Get(BlockType type) =>
            type != null && _icons.TryGetValue(type, out var icon) ? icon : null;
    }
}
