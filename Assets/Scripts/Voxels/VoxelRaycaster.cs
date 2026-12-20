using UnityEngine;

namespace CubeWorld.Voxels
{
    public struct VoxelHit
    {
        /// <summary>Celda tocada. Si es el suelo, y = -1.</summary>
        public Vector3Int Cell;
        /// <summary>Cara tocada (dirección hacia fuera del cubo).</summary>
        public Vector3Int Normal;
        public float Distance;
        public bool IsFloor;

        /// <summary>Celda donde se pegaría un cubo nuevo al hacer clic en esta cara.</summary>
        public Vector3Int AdjacentCell => Cell + Normal;
    }

    /// <summary>
    /// "Rayo del ratón" sobre la cuadrícula: recorre celda a celda (algoritmo DDA) hasta
    /// chocar con un cubo o con la plataforma. No necesita colliders de física en los cubos,
    /// lo que hace que miles de cubos sigan siendo baratos.
    /// </summary>
    public static class VoxelRaycaster
    {
        /// <param name="ignore">Celdas que el rayo atraviesa como si no estuvieran (p. ej. las transparentes).</param>
        public static bool Raycast(VoxelWorld world, Ray ray, float maxDistance, out VoxelHit hit,
            System.Func<Vector3Int, bool> ignore = null)
        {
            hit = default(VoxelHit);
            Vector3 d = ray.direction;
            if (d.sqrMagnitude < 1e-8f) return false;
            d.Normalize();

            // Si la cámara está por encima de la altura máxima, saltamos directamente hasta ella.
            Vector3 o = ray.origin;
            float tStart = 0f;
            if (o.y > world.MaxHeight)
            {
                if (d.y >= 0f) return false;
                tStart = (o.y - world.MaxHeight) / -d.y;
            }
            Vector3 p = o + d * tStart;

            var cell = new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z));
            int sx = d.x > 0 ? 1 : (d.x < 0 ? -1 : 0);
            int sy = d.y > 0 ? 1 : (d.y < 0 ? -1 : 0);
            int sz = d.z > 0 ? 1 : (d.z < 0 ? -1 : 0);

            float tDx = sx != 0 ? Mathf.Abs(1f / d.x) : float.PositiveInfinity;
            float tDy = sy != 0 ? Mathf.Abs(1f / d.y) : float.PositiveInfinity;
            float tDz = sz != 0 ? Mathf.Abs(1f / d.z) : float.PositiveInfinity;

            float tMx = sx > 0 ? (cell.x + 1 - p.x) * tDx : sx < 0 ? (p.x - cell.x) * tDx : float.PositiveInfinity;
            float tMy = sy > 0 ? (cell.y + 1 - p.y) * tDy : sy < 0 ? (p.y - cell.y) * tDy : float.PositiveInfinity;
            float tMz = sz > 0 ? (cell.z + 1 - p.z) * tDz : sz < 0 ? (p.z - cell.z) * tDz : float.PositiveInfinity;

            Vector3Int normal = Vector3Int.up;
            float t = 0f;
            float maxT = maxDistance - tStart;

            for (int i = 0; i < 4096 && t <= maxT; i++)
            {
                if (cell.y < -1) return false;

                if (IsHit(world, cell, out bool isFloor) && (isFloor || ignore == null || !ignore(cell)))
                {
                    hit = new VoxelHit { Cell = cell, Normal = normal, Distance = tStart + t, IsFloor = isFloor };
                    return true;
                }

                if (tMx < tMy && tMx < tMz)
                {
                    cell.x += sx; t = tMx; tMx += tDx; normal = new Vector3Int(-sx, 0, 0);
                }
                else if (tMy < tMz)
                {
                    cell.y += sy; t = tMy; tMy += tDy; normal = new Vector3Int(0, -sy, 0);
                }
                else
                {
                    cell.z += sz; t = tMz; tMz += tDz; normal = new Vector3Int(0, 0, -sz);
                }
            }
            return false;
        }

        private static bool IsHit(VoxelWorld world, Vector3Int cell, out bool isFloor)
        {
            isFloor = false;
            if (cell.y == -1)
            {
                isFloor = world.InBoundsXZ(cell.x, cell.z);
                return isFloor;
            }
            return world.HasBlock(cell);
        }
    }
}
