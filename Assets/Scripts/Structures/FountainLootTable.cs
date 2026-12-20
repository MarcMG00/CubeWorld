using System;
using System.Collections.Generic;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Qué sale de la fuente y con qué probabilidad ("peso").
    ///
    /// Los pesos son relativos: Normal 50 + Rail 50 → 50 % cada uno.
    /// Una entrada puede exigir una ZONA desbloqueada (p. ej. "magma"): mientras no lo esté,
    /// esa entrada no participa en el sorteo y las demás se reparten la probabilidad.
    ///
    /// Ejemplo futuro:
    ///   .Add(Normal, 60).Add(Rail, 30).Add(Magma, 10, requiredZone: "magma")
    /// </summary>
    public class FountainLootTable
    {
        private class Entry
        {
            public BlockType Type;
            public float Weight;
            public string RequiredZone; // null = siempre disponible
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public FountainLootTable Add(BlockType type, float weight, string requiredZone = null)
        {
            if (type == null || weight <= 0f) return this;
            _entries.Add(new Entry { Type = type, Weight = weight, RequiredZone = requiredZone });
            return this;
        }

        /// <summary>Sortea un tipo entre las entradas disponibles.</summary>
        /// <param name="isZoneUnlocked">Dice si una zona está desbloqueada.</param>
        public BlockType Roll(Func<string, bool> isZoneUnlocked = null)
        {
            float total = 0f;
            foreach (var e in _entries)
                if (IsAvailable(e, isZoneUnlocked)) total += e.Weight;
            if (total <= 0f) return null;

            float r = UnityEngine.Random.value * total;
            BlockType last = null;
            foreach (var e in _entries)
            {
                if (!IsAvailable(e, isZoneUnlocked)) continue;
                last = e.Type;
                if (r < e.Weight) return e.Type;
                r -= e.Weight;
            }
            return last;
        }

        /// <summary>Probabilidad actual (0..1) de cada tipo disponible (útil para mostrarla en pantalla).</summary>
        public List<KeyValuePair<BlockType, float>> CurrentChances(Func<string, bool> isZoneUnlocked = null)
        {
            var list = new List<KeyValuePair<BlockType, float>>();
            float total = 0f;
            foreach (var e in _entries)
                if (IsAvailable(e, isZoneUnlocked)) total += e.Weight;
            if (total <= 0f) return list;
            foreach (var e in _entries)
                if (IsAvailable(e, isZoneUnlocked)) list.Add(new KeyValuePair<BlockType, float>(e.Type, e.Weight / total));
            return list;
        }

        private static bool IsAvailable(Entry e, Func<string, bool> isZoneUnlocked) =>
            e.RequiredZone == null || (isZoneUnlocked != null && isZoneUnlocked(e.RequiredZone));
    }
}
