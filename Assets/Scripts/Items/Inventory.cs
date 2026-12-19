using System;
using System.Collections.Generic;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Items
{
    /// <summary>De dónde viene el cubo que tienes en la mano.</summary>
    public enum ItemSource
    {
        Fountain,
        Inventory,
    }

    /// <summary>
    /// Inventario: cuántos cubos de cada tipo tienes guardados. Cada tipo tiene su límite
    /// (los cubos normales: 20). Lo que no cabe se pierde.
    /// </summary>
    public class Inventory
    {
        private readonly Dictionary<BlockType, int> _counts = new Dictionary<BlockType, int>();

        public event Action Changed;

        public int GetCount(BlockType type) => type != null && _counts.TryGetValue(type, out var c) ? c : 0;

        public int GetLimit(BlockType type) => type?.InventoryLimit ?? 0;

        /// <summary>Intenta guardar 'amount' cubos. Devuelve cuántos han cabido.</summary>
        public int Add(BlockType type, int amount)
        {
            if (type == null || amount <= 0) return 0;
            int space = Mathf.Max(0, GetLimit(type) - GetCount(type));
            int accepted = Mathf.Min(space, amount);
            if (accepted > 0)
            {
                _counts[type] = GetCount(type) + accepted;
                Changed?.Invoke();
            }
            return accepted;
        }

        public bool TryTake(BlockType type)
        {
            int count = GetCount(type);
            if (count <= 0) return false;
            _counts[type] = count - 1;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Fija la cantidad directamente (lo usa la carga de partida).</summary>
        public void SetCount(BlockType type, int count)
        {
            if (type == null) return;
            _counts[type] = Mathf.Clamp(count, 0, GetLimit(type));
            Changed?.Invoke();
        }

        public IEnumerable<KeyValuePair<BlockType, int>> Entries => _counts;
    }
}
