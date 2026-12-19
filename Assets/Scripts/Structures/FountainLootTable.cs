using System.Collections.Generic;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Qué cubo sale de la fuente, con porcentajes de aparición.
    /// Hoy: 100 % cubo blanco. Mañana, p. ej.: .Add(Normal, 90).Add(Cristal, 9).Add(Dorado, 1)
    /// </summary>
    public class FountainLootTable
    {
        private readonly List<KeyValuePair<BlockType, float>> _entries = new List<KeyValuePair<BlockType, float>>();
        private float _totalWeight;

        public FountainLootTable Add(BlockType type, float weight)
        {
            if (type == null || weight <= 0f) return this;
            _entries.Add(new KeyValuePair<BlockType, float>(type, weight));
            _totalWeight += weight;
            return this;
        }

        public BlockType Roll()
        {
            if (_entries.Count == 0) return null;
            float r = Random.value * _totalWeight;
            foreach (var e in _entries)
            {
                if (r < e.Value) return e.Key;
                r -= e.Value;
            }
            return _entries[_entries.Count - 1].Key;
        }
    }
}
