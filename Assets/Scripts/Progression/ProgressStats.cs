using System;
using System.Collections.Generic;

namespace CubeWorld.Progression
{
    /// <summary>Nombres de las estadísticas que se cuentan (las misiones se basan en ellas).</summary>
    public static class StatIds
    {
        public const string CubesPlaced = "cubes_placed";       // cualquier bloque colocado
        public const string CubesDestroyed = "cubes_destroyed"; // incluye los que caen en cadena
        public const string CubesPainted = "cubes_painted";
        public const string CoinsEarned = "coins_earned";

        /// <summary>Bloques colocados de un tipo concreto, p. ej. "placed_rail".</summary>
        public static string Placed(string blockTypeId) => "placed_" + blockTypeId;
    }

    /// <summary>
    /// Contadores de la partida: cubos colocados, pintados, destruidos, monedas ganadas...
    /// Se guardan con la partida y sirven para las misiones.
    /// </summary>
    public class ProgressStats
    {
        private readonly Dictionary<string, long> _values = new Dictionary<string, long>();

        /// <summary>Se dispara con (estadística, nuevo valor).</summary>
        public event Action<string, long> Changed;

        public long Get(string id) => _values.TryGetValue(id, out var v) ? v : 0;

        public void Add(string id, long amount)
        {
            if (amount == 0) return;
            long value = Get(id) + amount;
            _values[id] = value;
            Changed?.Invoke(id, value);
        }

        /// <summary>Fija un valor sin avisar (carga de partida).</summary>
        public void SetSilently(string id, long value) => _values[id] = value;

        public IEnumerable<KeyValuePair<string, long>> Entries => _values;
    }
}
