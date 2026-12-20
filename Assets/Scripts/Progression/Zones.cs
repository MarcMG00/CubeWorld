using System;
using System.Collections.Generic;

namespace CubeWorld.Progression
{
    /// <summary>Una zona de la plataforma que se desbloquea al completar etapas (p. ej. "magma").</summary>
    public class ZoneDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;

        public ZoneDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }
    }

    /// <summary>
    /// Zonas que existen y cuáles están desbloqueadas.
    /// Las zonas afectan, por ejemplo, a lo que puede salir de la fuente (FountainLootTable).
    /// En el futuro también pueden ampliar la plataforma o cambiar su aspecto.
    /// </summary>
    public class ZoneRegistry
    {
        private readonly Dictionary<string, ZoneDefinition> _zones = new Dictionary<string, ZoneDefinition>();
        private readonly HashSet<string> _unlocked = new HashSet<string>();

        public event Action<ZoneDefinition> ZoneUnlocked;

        public ZoneDefinition Define(string id, string displayName)
        {
            var zone = new ZoneDefinition(id, displayName);
            _zones[id] = zone;
            return zone;
        }

        public bool TryGet(string id, out ZoneDefinition zone) => _zones.TryGetValue(id, out zone);

        public bool IsUnlocked(string id) => id != null && _unlocked.Contains(id);

        public IEnumerable<string> UnlockedIds => _unlocked;

        public void Unlock(string id, bool silently = false)
        {
            if (id == null || !_zones.TryGetValue(id, out var zone) || !_unlocked.Add(id)) return;
            if (!silently) ZoneUnlocked?.Invoke(zone);
        }
    }
}
