using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Los DATOS del mundo: qué cubo hay en cada celda. No dibuja nada (de eso se encarga
    /// VoxelRenderer). Separar datos y dibujo permite, por ejemplo, sincronizar el mundo
    /// por red en el futuro sin tocar lo visual.
    ///
    /// Coordenadas: cada celda (x, y, z) es un cubo de 1x1x1. La plataforma ocupa
    /// x y z de 0 a Size-1; y = 0 es el primer piso encima de la plataforma.
    /// </summary>
    public class VoxelWorld
    {
        public static readonly Vector3Int[] Neighbours6 =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up,
            Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
        };

        private readonly Dictionary<Vector3Int, BlockType> _blocks = new Dictionary<Vector3Int, BlockType>();
        // Color pintado de cada cubo (id del catálogo de colores). Sin entrada = color original del tipo.
        private readonly Dictionary<Vector3Int, string> _paint = new Dictionary<Vector3Int, string>();
        // Orientación de los bloques que se pueden girar (0..3 = 0°, 90°, 180°, 270°). Sin entrada = 0.
        private readonly Dictionary<Vector3Int, int> _rotation = new Dictionary<Vector3Int, int>();

        public int Size { get; }
        public int MaxHeight { get; }
        public int Count => _blocks.Count;

        public event Action<Vector3Int, BlockType> BlockAdded;
        public event Action<Vector3Int, BlockType> BlockRemoved;
        /// <summary>Se dispara al pintar un cubo (colorId null = vuelve a su color original).</summary>
        public event Action<Vector3Int, string> BlockPainted;

        public VoxelWorld(int size, int maxHeight)
        {
            Size = size;
            MaxHeight = maxHeight;
        }

        public bool InBoundsXZ(int x, int z) => x >= 0 && z >= 0 && x < Size && z < Size;

        public bool InBounds(Vector3Int c) => InBoundsXZ(c.x, c.z) && c.y >= 0 && c.y < MaxHeight;

        public bool HasBlock(Vector3Int c) => _blocks.ContainsKey(c);

        public BlockType GetBlock(Vector3Int c)
        {
            _blocks.TryGetValue(c, out var type);
            return type;
        }

        public IEnumerable<KeyValuePair<Vector3Int, BlockType>> AllBlocks => _blocks;

        /// <summary>Id del color pintado en esa celda, o null si tiene su color original.</summary>
        public string GetPaint(Vector3Int c)
        {
            _paint.TryGetValue(c, out var id);
            return id;
        }

        /// <summary>Pinta un cubo existente. colorId null o vacío = quitar la pintura.</summary>
        public bool SetPaint(Vector3Int c, string colorId)
        {
            if (!_blocks.ContainsKey(c)) return false;
            if (string.IsNullOrEmpty(colorId))
            {
                if (!_paint.Remove(c)) return false;
                colorId = null;
            }
            else
            {
                if (_paint.TryGetValue(c, out var current) && current == colorId) return false;
                _paint[c] = colorId;
            }
            BlockPainted?.Invoke(c, colorId);
            return true;
        }

        /// <summary>¿Tocaría esta celda la plataforma u otro cubo?</summary>
        /// <summary>
        /// ¿Se sostendría un bloque de este tipo en esta celda?
        ///  - Bloques normales: tocando la plataforma o pegados a un bloque que admita pegarse (no a un rail).
        ///  - Bloques que necesitan apoyo debajo (rail): sobre la plataforma o encima de un bloque sólido.
        /// </summary>
        public bool IsAttached(Vector3Int c, BlockType type)
        {
            if (type != null && type.RequiresSupportBelow)
            {
                if (c.y == 0) return true;
                var below = GetBlock(c + Vector3Int.down);
                return below != null && below.IsSolid && below.SupportsAttachment;
            }

            if (c.y == 0) return true; // apoyado en la plataforma
            foreach (var n in Neighbours6)
            {
                var neighbour = GetBlock(c + n);
                if (neighbour != null && neighbour.SupportsAttachment) return true;
            }
            return false;
        }

        /// <summary>Orientación del bloque (0..3, en pasos de 90°).</summary>
        public int GetRotation(Vector3Int c)
        {
            _rotation.TryGetValue(c, out var r);
            return r;
        }

        public bool SetBlock(Vector3Int c, BlockType type, int rotation = 0)
        {
            if (type == null || !InBounds(c) || _blocks.ContainsKey(c)) return false;
            _blocks[c] = type;
            rotation = ((rotation % 4) + 4) % 4;
            if (rotation != 0) _rotation[c] = rotation;
            BlockAdded?.Invoke(c, type);
            return true;
        }

        public BlockType RemoveBlock(Vector3Int c)
        {
            if (!_blocks.TryGetValue(c, out var type)) return null;
            _blocks.Remove(c);
            _paint.Remove(c); // un cubo destruido pierde su pintura
            _rotation.Remove(c);
            BlockRemoved?.Invoke(c, type);
            return type;
        }

        /// <summary>
        /// Cuántos cubos desaparecerían si se destruyera este (él + los que se caerían),
        /// SIN destruir nada. Sirve para avisar antes de una destrucción grande.
        /// </summary>
        public int PreviewDestroyCount(Vector3Int c)
        {
            if (!_blocks.TryGetValue(c, out var type) || !type.IsDestructible) return 0;
            _blocks.Remove(c); // se quita un momento, sin avisar a nadie...
            int falling = StructuralIntegrity.FindUnsupported(this, c).Count;
            _blocks[c] = type; // ...y se vuelve a poner
            return 1 + falling;
        }

        /// <summary>
        /// Destruye un cubo y, después, todos los que se quedan "colgando" (sin conexión
        /// con la plataforma ni con una estructura fija). Devuelve todo lo eliminado.
        /// </summary>
        public List<KeyValuePair<Vector3Int, BlockType>> DestroyWithCollapse(Vector3Int c)
        {
            var removed = new List<KeyValuePair<Vector3Int, BlockType>>();
            var type = GetBlock(c);
            if (type == null || !type.IsDestructible) return removed;

            RemoveBlock(c);
            removed.Add(new KeyValuePair<Vector3Int, BlockType>(c, type));

            foreach (var cell in StructuralIntegrity.FindUnsupported(this, c))
            {
                var t = RemoveBlock(cell);
                if (t != null) removed.Add(new KeyValuePair<Vector3Int, BlockType>(cell, t));
            }
            return removed;
        }
    }
}
