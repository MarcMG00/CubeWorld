using System.Collections.Generic;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Describe un TIPO de bloque (no un bloque concreto): cubo blanco, fuente, rail...
    /// Mañana: cubos de colores especiales, cristal, magma animado, objetos hechos en Blender...
    ///
    /// Las propiedades básicas van en el constructor; las opcionales se ponen con { ... }:
    ///   new BlockType("rail", "Rail", color, true, false, 20) { Shape = RailShape.Instance, IsSolid = false, ... }
    /// </summary>
    public class BlockType
    {
        /// <summary>Identificador estable que se guarda en el archivo de partida. No lo cambies una vez publicado.</summary>
        public readonly string Id;
        public readonly string DisplayName;
        /// <summary>Color principal (cubos) o color del icono en inventario/mano (objetos).</summary>
        public readonly Color Color;
        public readonly bool IsDestructible;
        /// <summary>Parte fija del mapa (fuente...): no se guarda y sostiene a los cubos que se le peguen.</summary>
        public readonly bool IsStructure;
        /// <summary>Cuántos caben en el inventario (0 = no se puede guardar; Unlimited = sin límite).</summary>
        public readonly int InventoryLimit;

        /// <summary>Valor de InventoryLimit para "sin límite".</summary>
        public const int Unlimited = int.MaxValue;
        public bool HasUnlimitedStorage => InventoryLimit == Unlimited;

        // ── Opcionales (con sus valores por defecto = un cubo normal) ──

        /// <summary>Cómo se dibuja.</summary>
        public IBlockShape Shape { get; set; } = CubeShape.Instance;
        /// <summary>¿Choca el personaje con él? (los objetos como el rail se atraviesan/pisan).</summary>
        public bool IsSolid { get; set; } = true;
        /// <summary>¿Se le pueden pegar otros bloques? (a un rail, no).</summary>
        public bool SupportsAttachment { get; set; } = true;
        /// <summary>¿Necesita algo sólido justo DEBAJO? (el rail solo se pone sobre el suelo o encima de un cubo).</summary>
        public bool RequiresSupportBelow { get; set; }
        /// <summary>¿Se puede colorear?</summary>
        public bool IsPaintable { get; set; } = true;
        /// <summary>¿Se orienta según hacia dónde mira el personaje al colocarlo?</summary>
        public bool IsRotatable { get; set; }
        /// <summary>
        /// Al cogerlo de la fuente, ¿va directo al inventario (sin pasar por la mano)?
        /// Así la fuente suelta enseguida el siguiente objeto.
        /// </summary>
        public bool StoresOnPickup { get; set; }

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

    /// <summary>Catálogo de todos los tipos de bloque que existen en el juego.</summary>
    public class BlockRegistry
    {
        private readonly Dictionary<string, BlockType> _types = new Dictionary<string, BlockType>();

        public BlockType Normal { get; }
        public BlockType Fountain { get; }
        public BlockType Rail { get; }

        public BlockRegistry(GameConfig cfg)
        {
            Normal = Register(new BlockType("normal", "Cubo blanco", cfg.normalCubeColor,
                isDestructible: true, isStructure: false, inventoryLimit: cfg.normalCubeInventoryLimit));

            Fountain = Register(new BlockType("fountain", "Fuente", cfg.fountainColor,
                isDestructible: false, isStructure: true, inventoryLimit: 0)
            {
                IsPaintable = false,
            });

            // Rail estilo Unrailed: se pone sobre el suelo o encima de un cubo, se pisa, no se pinta
            // y se orienta según hacia dónde mira el personaje.
            Rail = Register(new BlockType("rail", "Rail", new Color(0.62f, 0.64f, 0.68f),
                isDestructible: true, isStructure: false, inventoryLimit: BlockType.Unlimited)
            {
                Shape = RailShape.Instance,
                IsSolid = false,
                SupportsAttachment = false,
                RequiresSupportBelow = true,
                IsPaintable = false,
                IsRotatable = true,
                StoresOnPickup = true, // todo lo que no es un cubo normal va directo al inventario (sin límite)
            });

            // Futuro, por ejemplo:
            // Magma = Register(new BlockType("magma", "Cubo de magma", ...) { Shape = new AnimatedTexturedShape("Textures/magma") });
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
