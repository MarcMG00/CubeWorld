using System.Collections.Generic;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Describe un TIPO de cubo (no un cubo concreto). Hoy solo existen "normal" y "fuente",
    /// pero aquí añadirás en el futuro cubos de colores, de cristal, especiales, etc.
    /// </summary>
    public class BlockType
    {
        /// <summary>Identificador estable que se guarda en el archivo de partida. No lo cambies una vez publicado.</summary>
        public readonly string Id;
        public readonly string DisplayName;
        public readonly Color Color;
        public readonly bool IsDestructible;
        /// <summary>Parte fija del mapa (fuente...): no se guarda y sostiene a los cubos que se le peguen.</summary>
        public readonly bool IsStructure;
        /// <summary>Cuántos caben en el inventario (0 = no se puede guardar).</summary>
        public readonly int InventoryLimit;

        public BlockType(string id, string displayName, Color color, bool isDestructible, bool isStructure, int inventoryLimit)
        {
            Id = id;
            DisplayName = displayName;
            Color = color;
            IsDestructible = isDestructible;
            IsStructure = isStructure;
            InventoryLimit = inventoryLimit;
        }

        public override string ToString() => DisplayName;
    }

    /// <summary>Catálogo de todos los tipos de cubo que existen en el juego.</summary>
    public class BlockRegistry
    {
        private readonly Dictionary<string, BlockType> _types = new Dictionary<string, BlockType>();

        public BlockType Normal { get; }
        public BlockType Fountain { get; }

        public BlockRegistry(GameConfig cfg)
        {
            Normal = Register(new BlockType("normal", "Cubo blanco", cfg.normalCubeColor,
                isDestructible: true, isStructure: false, inventoryLimit: cfg.normalCubeInventoryLimit));

            Fountain = Register(new BlockType("fountain", "Fuente", cfg.fountainColor,
                isDestructible: false, isStructure: true, inventoryLimit: 0));

            // Futuro: Register(new BlockType("glass", "Cristal", ...));
        }

        public BlockType Register(BlockType type)
        {
            _types[type.Id] = type;
            return type;
        }

        public bool TryGet(string id, out BlockType type) => _types.TryGetValue(id, out type);

        public IEnumerable<BlockType> All => _types.Values;
    }
}
