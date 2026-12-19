using System.Collections.Generic;
using CubeWorld.Core;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.UI
{
    /// <summary>
    /// Minimapa circular y semitransparente.
    ///  - Muestra en gris los cubos colocados ALREDEDOR del personaje (radio configurable):
    ///    más claro cuanto más alta es la columna.
    ///  - El personaje es el punto marrón del centro.
    ///  - La fuente es un punto rojo SIEMPRE visible: si está lejos, se queda en el borde
    ///    señalando hacia dónde está.
    ///  - Gira con la cámara: "arriba" en el mapa es "hacia delante" en pantalla.
    ///
    /// Esta clase prepara la imagen; HudGUI decide dónde dibujarla (método Draw).
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        private const int TextureSize = 128;
        private const float RefreshInterval = 0.1f;

        private GameContext _ctx;
        private Texture2D _texture;
        private Color32[] _pixels;
        private float _refreshTimer;

        // Cuántos cubos hay en cada columna (x, z). Así no hay que recorrer todo el mundo.
        private readonly Dictionary<Vector2Int, int> _columns = new Dictionary<Vector2Int, int>();

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Background = new Color32(20, 22, 35, 70);
        private static readonly Color32 Rim = new Color32(255, 255, 255, 90);

        public void Init(GameContext ctx)
        {
            _ctx = ctx;
            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "Minimap",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            _pixels = new Color32[TextureSize * TextureSize];

            foreach (var pair in ctx.World.AllBlocks) OnBlockAdded(pair.Key, pair.Value);
            ctx.World.BlockAdded += OnBlockAdded;
            ctx.World.BlockRemoved += OnBlockRemoved;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (_ctx == null) return;
            _ctx.World.BlockAdded -= OnBlockAdded;
            _ctx.World.BlockRemoved -= OnBlockRemoved;
        }

        private void OnBlockAdded(Vector3Int cell, BlockType type)
        {
            if (type.IsStructure) return; // la fuente tiene su propio punto rojo
            var key = new Vector2Int(cell.x, cell.z);
            _columns.TryGetValue(key, out int count);
            _columns[key] = count + 1;
        }

        private void OnBlockRemoved(Vector3Int cell, BlockType type)
        {
            if (type.IsStructure) return;
            var key = new Vector2Int(cell.x, cell.z);
            if (!_columns.TryGetValue(key, out int count)) return;
            if (count <= 1) _columns.Remove(key);
            else _columns[key] = count - 1;
        }

        private void Update()
        {
            if (_ctx == null) return;
            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = RefreshInterval;
            Rebuild();
        }

        /// <summary>Dirección "derecha" y "delante" del mapa en el mundo (según la cámara).</summary>
        private void Axes(out Vector2 right, out Vector2 forward)
        {
            float yaw = _ctx.CameraRig.Yaw * Mathf.Deg2Rad;
            forward = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
        }

        private void Rebuild()
        {
            float radius = _ctx.Config.minimapRadius;
            Vector3 p = _ctx.Player.transform.position;
            Axes(out Vector2 right, out Vector2 forward);

            const float half = TextureSize / 2f;
            for (int j = 0; j < TextureSize; j++)
            for (int i = 0; i < TextureSize; i++)
            {
                // (u, v) de -1 a 1 desde el centro del mapa; v positivo = arriba.
                float u = (i + 0.5f - half) / half;
                float v = (j + 0.5f - half) / half;
                float d2 = u * u + v * v;
                int index = j * TextureSize + i;

                if (d2 > 1f) { _pixels[index] = Clear; continue; }
                if (d2 > 0.94f) { _pixels[index] = Rim; continue; }

                float wx = p.x + (right.x * u + forward.x * v) * radius;
                float wz = p.z + (right.y * u + forward.y * v) * radius;
                var key = new Vector2Int(Mathf.FloorToInt(wx), Mathf.FloorToInt(wz));

                if (_columns.TryGetValue(key, out int count))
                {
                    byte shade = (byte)Mathf.Clamp(120 + count * 15, 120, 230);
                    _pixels[index] = new Color32(shade, shade, shade, 200);
                }
                else
                {
                    _pixels[index] = Background;
                }
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        /// <summary>Dibuja el minimapa en el rectángulo dado (coordenadas de OnGUI).</summary>
        public void Draw(Rect rect)
        {
            if (_texture == null) return;
            GUI.DrawTexture(rect, _texture, ScaleMode.StretchToFill, true);

            Vector2 center = rect.center;
            float r = rect.width / 2f;

            // Fuente: punto rojo, pegado al borde si está fuera del alcance del mapa.
            var fountain = _ctx.Fountain.BaseCell;
            Vector3 p = _ctx.Player.transform.position;
            Vector2 delta = new Vector2(fountain.x + 0.5f - p.x, fountain.z + 0.5f - p.z);
            Axes(out Vector2 right, out Vector2 forward);
            Vector2 m = new Vector2(Vector2.Dot(delta, right), Vector2.Dot(delta, forward)) / _ctx.Config.minimapRadius;
            const float edge = 0.86f;
            bool far = m.magnitude > edge;
            if (far) m = m.normalized * edge;
            float dot = far ? 12f : 10f;
            var fountainPos = new Vector2(center.x + m.x * r, center.y - m.y * r);
            Dot(fountainPos, dot + 3f, new Color(1f, 1f, 1f, 0.85f));
            Dot(fountainPos, dot, new Color(0.9f, 0.15f, 0.15f, 1f));

            // Personaje: punto marrón en el centro.
            Dot(center, 11f, new Color(1f, 1f, 1f, 0.9f));
            Dot(center, 8f, _ctx.Config.playerColor);
        }

        private static void Dot(Vector2 center, float size, Color color)
        {
            var r = new Rect(center.x - size / 2f, center.y - size / 2f, size, size);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, size / 2f);
        }
    }
}
