using System.Collections.Generic;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Decide qué cubos se caen cuando se quita uno.
    ///
    /// Regla: un grupo de cubos pegados entre sí se sostiene si AL MENOS UNO de ellos
    /// toca la plataforma (y = 0) o es una estructura fija. Si no, el grupo entero cae.
    ///
    /// Ejemplos del diseño:
    ///  - Torre 1x5, quitas el 2º → los 3 de arriba ya no tocan nada → caen.
    ///  - Torre 2x5, quitas el 2º de la derecha → los de arriba a la derecha siguen
    ///    pegados a la columna izquierda, que toca el suelo → no cae nada.
    ///
    /// Los bloques que NO admiten que se les pegue nada (rails) no sirven de unión entre cubos.
    /// Solo se sostienen por el bloque de debajo: si ese bloque cae, el rail cae con él.
    /// </summary>
    public static class StructuralIntegrity
    {
        public static List<Vector3Int> FindUnsupported(VoxelWorld world, Vector3Int removedCell)
        {
            var result = new List<Vector3Int>();
            var visited = new HashSet<Vector3Int>();
            var queue = new Queue<Vector3Int>();

            foreach (var dir in VoxelWorld.Neighbours6)
            {
                var start = removedCell + dir;
                if (!IsConnector(world, start) || visited.Contains(start)) continue;

                // Recorremos TODO el grupo conectado (búsqueda en anchura).
                var group = new List<Vector3Int>();
                bool supported = false;
                visited.Add(start);
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    group.Add(cell);
                    if (cell.y == 0 || world.GetBlock(cell).IsStructure) supported = true;

                    foreach (var n in VoxelWorld.Neighbours6)
                    {
                        var next = cell + n;
                        if (IsConnector(world, next) && visited.Add(next)) queue.Enqueue(next);
                    }
                }

                if (!supported) result.AddRange(group);
            }

            // Rails (y objetos parecidos) que se quedan sin el bloque de debajo
            var falling = new HashSet<Vector3Int>(result) { removedCell };
            foreach (var cell in falling)
            {
                var above = cell + Vector3Int.up;
                var type = world.GetBlock(above);
                if (type != null && !type.SupportsAttachment && !falling.Contains(above) && !result.Contains(above))
                    result.Add(above);
            }
            return result;
        }

        /// <summary>¿Este bloque une a sus vecinos? (los cubos sí; los rails no).</summary>
        private static bool IsConnector(VoxelWorld world, Vector3Int cell)
        {
            var type = world.GetBlock(cell);
            return type != null && type.SupportsAttachment;
        }
    }
}
