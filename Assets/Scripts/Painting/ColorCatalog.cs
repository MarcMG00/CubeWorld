using System;
using System.Collections.Generic;
using CubeWorld.Economy;
using UnityEngine;

namespace CubeWorld.Painting
{
    /// <summary>
    /// Una categoría (tipo) de colores: "Primarios" hoy; mañana "Secundarios", "Pastel", "Metálicos"...
    /// Dentro, los colores se organizan en una tabla: una fila por familia (Rojo, Amarillo...)
    /// y una columna por tono (Claro, Normal, Oscuro).
    /// </summary>
    public class ColorCategory
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string[] ToneNames;
        public readonly List<string> FamilyNames = new List<string>();
        public readonly List<ColorDefinition> Colors = new List<ColorDefinition>();

        public ColorCategory(string id, string displayName, string[] toneNames)
        {
            Id = id;
            DisplayName = displayName;
            ToneNames = toneNames;
        }

        public int Rows => FamilyNames.Count;
        public int Columns => ToneNames.Length;
    }

    /// <summary>Un color que se puede comprar en la tienda y usar para pintar cubos.</summary>
    public class ColorDefinition
    {
        /// <summary>Identificador estable (se guarda en la partida). No lo cambies una vez publicado.</summary>
        public readonly string Id;
        public readonly string DisplayName;
        public readonly Color Color;
        public readonly int Price;
        public readonly ColorCategory Category;
        /// <summary>Posición dentro de su categoría: fila = familia, columna = tono.</summary>
        public readonly int Row, Column;

        public ColorDefinition(string id, string displayName, Color color, int price, ColorCategory category, int row, int column)
        {
            Id = id;
            DisplayName = displayName;
            Color = color;
            Price = price;
            Category = category;
            Row = row;
            Column = column;
        }
    }

    /// <summary>
    /// Catálogo de colores de la tienda, agrupados por categorías.
    ///
    /// Para añadir una categoría nueva (ejemplo):
    ///   var sec = AddCategory("secondary", "Secundarios", StandardTones);
    ///   AddFamily(sec, "green", "Verde", price, verdeClaro, verde, verdeOscuro);
    /// La tienda y la paleta la mostrarán solas, en su propia pestaña/sección.
    /// </summary>
    public class ColorCatalog
    {
        public static readonly string[] StandardTones = { "Claro", "Normal", "Oscuro" };
        private static readonly string[] ToneSuffixes = { " claro", "", " oscuro" };
        private static readonly string[] ToneIdSuffixes = { "_light", "", "_dark" };

        private readonly List<ColorCategory> _categories = new List<ColorCategory>();
        private readonly List<ColorDefinition> _all = new List<ColorDefinition>();
        private readonly Dictionary<string, ColorDefinition> _byId = new Dictionary<string, ColorDefinition>();

        public IReadOnlyList<ColorCategory> Categories => _categories;
        public IReadOnlyList<ColorDefinition> All => _all;

        public ColorCatalog(int price)
        {
            // ── Primarios ──
            var primary = AddCategory("primary", "Primarios", StandardTones);
            AddFamily(primary, "red", "Rojo", price,
                new Color(1.00f, 0.55f, 0.55f), new Color(0.90f, 0.15f, 0.15f), new Color(0.55f, 0.05f, 0.07f));
            AddFamily(primary, "yellow", "Amarillo", price,
                new Color(1.00f, 0.95f, 0.55f), new Color(0.98f, 0.85f, 0.10f), new Color(0.72f, 0.58f, 0.05f));
            AddFamily(primary, "blue", "Azul", price,
                new Color(0.55f, 0.75f, 1.00f), new Color(0.15f, 0.35f, 0.90f), new Color(0.07f, 0.15f, 0.50f));

            // ── Futuras categorías aquí (Secundarios, Pastel, Metálicos...) ──
        }

        public ColorCategory AddCategory(string id, string displayName, string[] toneNames)
        {
            var category = new ColorCategory(id, displayName, toneNames);
            _categories.Add(category);
            return category;
        }

        /// <summary>Añade una familia (una fila) con un color por tono: claro, normal, oscuro.</summary>
        public void AddFamily(ColorCategory category, string id, string name, int price, params Color[] tones)
        {
            int row = category.Rows;
            category.FamilyNames.Add(name);
            for (int col = 0; col < tones.Length && col < category.Columns; col++)
            {
                string suffixName = col < ToneSuffixes.Length ? ToneSuffixes[col] : " " + category.ToneNames[col].ToLowerInvariant();
                string suffixId = col < ToneIdSuffixes.Length ? ToneIdSuffixes[col] : "_" + col;
                var def = new ColorDefinition(id + suffixId, name + suffixName, tones[col], price, category, row, col);
                category.Colors.Add(def);
                _all.Add(def);
                _byId[def.Id] = def;
            }
        }

        public bool TryGet(string id, out ColorDefinition def)
        {
            def = null;
            return !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out def);
        }
    }

    /// <summary>Los colores que el jugador ya ha comprado (se guarda con la partida).</summary>
    public class ColorCollection
    {
        private readonly ColorCatalog _catalog;
        private readonly HashSet<string> _owned = new HashSet<string>();

        public event Action Changed;

        public ColorCollection(ColorCatalog catalog) { _catalog = catalog; }

        public bool IsOwned(string id) => _owned.Contains(id);
        public int Count => _owned.Count;

        /// <summary>Colores comprados de una categoría, en el orden del catálogo.</summary>
        public List<ColorDefinition> OwnedIn(ColorCategory category)
        {
            var list = new List<ColorDefinition>();
            foreach (var def in category.Colors)
                if (_owned.Contains(def.Id)) list.Add(def);
            return list;
        }

        public IEnumerable<string> OwnedIds => _owned;

        public void Unlock(string id)
        {
            if (!_catalog.TryGet(id, out _) || !_owned.Add(id)) return;
            Changed?.Invoke();
        }

        public enum BuyResult { Bought, AlreadyOwned, NotEnoughCoins }

        /// <summary>Compra un color si hay monedas suficientes.</summary>
        public BuyResult TryBuy(ColorDefinition def, Wallet wallet)
        {
            if (IsOwned(def.Id)) return BuyResult.AlreadyOwned;
            if (!wallet.TrySpend(def.Price)) return BuyResult.NotEnoughCoins;
            Unlock(def.Id);
            return BuyResult.Bought;
        }
    }
}
