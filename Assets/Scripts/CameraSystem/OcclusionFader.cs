using System.Collections.Generic;
using CubeWorld.Core;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.CameraSystem
{
    /// <summary>
    /// "Ver a través": si algo construido tapa al personaje desde la cámara (un tejado, una pared
    /// delante...), los bloques de esa zona se vuelven semitransparentes. Así, desde fuera una casa
    /// se ve entera, y al entrar se ve el interior.
    ///
    /// Cómo lo decide, cada fotograma:
    ///  1. Lanza rayos desde la cámara al personaje (pecho y cabeza). Si ninguno choca con un bloque,
    ///     no se atenúa nada.
    ///  2. Si alguno choca, atenúa los bloques que están cerca de la línea cámara→personaje
    ///     (dentro de un "tubo" de radio configurable), entre la cámara y el personaje,
    ///     y a la altura de sus pies o más arriba (el suelo que pisa nunca se atenúa).
    /// </summary>
    public class OcclusionFader : MonoBehaviour
    {
        private GameContext _ctx;
        private Camera _cam;
        private readonly HashSet<Vector3Int> _cells = new HashSet<Vector3Int>();

        public void Init(GameContext ctx, Camera cam)
        {
            _ctx = ctx;
            _cam = cam;
        }

        private void LateUpdate()
        {
            if (_ctx == null || _ctx.Player == null) return;
            _cells.Clear();

            Vector3 camPos = _cam.transform.position;
            Vector3 feet = _ctx.Player.transform.position;
            Vector3 target = feet + Vector3.up * 1.0f; // centro del cuerpo

            if (IsOccluded(camPos, feet + Vector3.up * 0.8f) || IsOccluded(camPos, feet + Vector3.up * 1.5f))
                CollectCells(camPos, target, _ctx.Player.FeetCell.y);

            _ctx.WorldRenderer.SetFadedCells(_cells, _ctx.Config.occlusionAlpha);
        }

        /// <summary>¿Hay algún bloque entre la cámara y ese punto?</summary>
        private bool IsOccluded(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float distance = dir.magnitude;
            if (distance < 0.01f) return false;
            var ray = new Ray(from, dir / distance);
            return VoxelRaycaster.Raycast(_ctx.World, ray, distance - 0.4f, out VoxelHit hit) && !hit.IsFloor;
        }

        /// <summary>Bloques dentro del "tubo" entre la cámara y el personaje.</summary>
        private void CollectCells(Vector3 from, Vector3 to, int feetY)
        {
            float radius = _ctx.Config.occlusionRadius;
            Vector3 segment = to - from;
            float length = segment.magnitude;
            Vector3 dir = segment / length;
            int r = Mathf.CeilToInt(radius);

            // Recorremos la línea en pasos de 1 cubo y miramos los cubos de alrededor de cada punto.
            for (float t = 0f; t <= length; t += 1f)
            {
                Vector3 p = from + dir * t;
                int cx = Mathf.FloorToInt(p.x), cy = Mathf.FloorToInt(p.y), cz = Mathf.FloorToInt(p.z);
                for (int x = cx - r; x <= cx + r; x++)
                for (int y = cy - r; y <= cy + r; y++)
                for (int z = cz - r; z <= cz + r; z++)
                {
                    if (y < feetY) continue; // nunca el suelo que pisa ni lo de debajo
                    var cell = new Vector3Int(x, y, z);
                    if (_cells.Contains(cell)) continue;
                    var type = _ctx.World.GetBlock(cell);
                    if (type == null || type.IsStructure) continue; // la fuente no se atenúa

                    // Distancia del centro del cubo a la línea, y que esté ANTES del personaje
                    Vector3 c = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
                    float along = Vector3.Dot(c - from, dir);
                    if (along < 0f || along > length - 0.3f) continue;
                    Vector3 closest = from + dir * along;
                    if ((c - closest).sqrMagnitude <= radius * radius) _cells.Add(cell);
                }
            }
        }
    }
}
