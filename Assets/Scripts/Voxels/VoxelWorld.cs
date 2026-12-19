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

        public int Size { get; }
        public int MaxHeight { get; }
        public int Count => _blocks.Count;

        public event Action<Vector3Int, BlockType> BlockAdded;
        public event Action<Vector3Int, BlockType> BlockRemoved;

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

        /// <summary>¿Tocaría esta celda la plataforma u otro cubo?</summary>
        public bool IsAttached(Vector3Int c)
        {
            if (c.y == 0) return true; // apoyado en la plataforma
            foreach (var n in Neighbours6)
                if (HasBlock(c + n)) return true;
            return false;
        }

        public bool SetBlock(Vector3Int c, BlockType type)
        {
            if (type == null || !InBounds(c) || _blocks.ContainsKey(c)) return false;
            _blocks[c] = type;
            BlockAdded?.Invoke(c, type);
            return true;
        }

        public BlockType RemoveBlock(Vector3Int c)
        {
            if (!_blocks.TryGetValue(c, out var type)) return null;
            _blocks.Remove(c);
            BlockRemoved?.Invoke(c, type);
            return type;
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
