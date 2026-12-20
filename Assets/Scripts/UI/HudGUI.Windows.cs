using System;
using CubeWorld.Painting;
using UnityEngine;

namespace CubeWorld.UI
{
    /// <summary>
    /// Segunda parte de HudGUI ("partial class": la misma clase repartida en dos archivos para que
    /// no sea enorme). Aquí están las ventanas más grandes:
    ///  - Tienda de colores (una pestaña por categoría) + vista previa (personaje junto a un cuadrado de
    ///    3x3 cubos del color). Mientras está abierta, el personaje no se mueve.
    ///  - Paleta "Colorear" (colores comprados agrupados por categoría): se queda abierta hasta pulsar
    ///    la X; clic en un cubo y luego en un color.
    ///  - Ventana de confirmación (p. ej. "Se van a destruir 35 cubos").
    /// </summary>
    public partial class HudGUI
    {
        // Tienda
        private bool _shopOpen;
        private ColorDefinition _shopSelected;
        private int _shopCategory; // pestaña de categoría elegida

        // Paleta de colorear
        private bool _paletteOpen;

        // Confirmación
        private bool _confirmOpen;
        private string _confirmMessage, _confirmLabel;
        private Action _confirmAction, _confirmClosed;

        public bool ShopOpen => _shopOpen;
        public bool PaintPaletteOpen => _paletteOpen;

        // ───────────── Tienda ─────────────

        public void OpenShop()
        {
            CloseContextMenu(true);
            _inventoryOpen = false;
            _helpOpen = false;
            _settingsOpen = false;
            _shopOpen = true;
            _shopSelected = null;
        }

        public void CloseShop()
        {
            _shopOpen = false;
            _shopSelected = null;
            _ctx.ColorPreview.Hide();
        }

        private void SelectShopColor(ColorDefinition def)
        {
            _shopSelected = def;
            _ctx.ColorPreview.Show(def.Color);
        }

        private void DrawShopWindow(float w, float h)
        {
            if (!_shopOpen) return;

            const float shopW = 400f, previewW = 404f, gap = 12f, swatch = 74f, swatchGap = 8f, labelW = 92f;
            var categories = _ctx.Colors.Categories;
            if (categories.Count == 0) return;
            _shopCategory = Mathf.Clamp(_shopCategory, 0, categories.Count - 1);
            var category = categories[_shopCategory];

            float tabsY = 96f, headerY = tabsY + 44f, gridY = headerY + 26f;
            float shopH = gridY + category.Rows * (swatch + swatchGap) + 10f;
            float total = shopW + (_shopSelected != null ? gap + previewW : 0f);
            float x0 = (w - total) / 2f;
            float y0 = Mathf.Max(80f, (h - shopH) / 2f - 30f);

            // ── Ventana de la tienda ──
            var shop = new Rect(x0, y0, shopW, shopH);
            Panel(shop, DarkPanelColor, 12f);
            Register(shop);
            GUI.Label(new Rect(shop.x + 16, shop.y + 8, shopW - 70, 34), "Tienda de colores", _title);
            if (GUI.Button(new Rect(shop.xMax - 16 - 32, shop.y + 10, 32, 28), "X", _button)) { CloseShop(); return; }
            GUI.Label(new Rect(shop.x + 16, shop.y + 44, shopW - 32, 44),
                $"<i>Tendero:</i> ¡Hola! Cada color cuesta {_ctx.Config.colorPrice} monedas.\nPulsa uno para verlo en grande.", _labelSmall);

            // Pestañas: una por categoría de colores
            float tabX = shop.x + 16;
            for (int i = 0; i < categories.Count; i++)
            {
                var tab = new Rect(tabX, shop.y + tabsY, 120, 34);
                if (GUI.Button(tab, categories[i].DisplayName, i == _shopCategory ? _buttonActive : _button) && i != _shopCategory)
                {
                    _shopCategory = i;
                    _shopSelected = null;
                    _ctx.ColorPreview.Hide();
                }
                tabX += tab.width + 6;
            }

            // Cabecera de tonos
            float gridX = shop.x + 16 + labelW;
            for (int c = 0; c < category.Columns; c++)
                GUI.Label(new Rect(gridX + c * (swatch + swatchGap), shop.y + headerY, swatch, 22), category.ToneNames[c], _labelCenter);

            // Rejilla: una fila por familia, una columna por tono
            for (int r = 0; r < category.Rows; r++)
                GUI.Label(new Rect(shop.x + 16, shop.y + gridY + r * (swatch + swatchGap), labelW, swatch), category.FamilyNames[r], _label);

            foreach (var def in category.Colors)
            {
                var cell = new Rect(gridX + def.Column * (swatch + swatchGap), shop.y + gridY + def.Row * (swatch + swatchGap), swatch, swatch);
                bool selected = _shopSelected == def;
                if (GUI.Button(cell, GUIContent.none, selected ? _buttonActive : _button)) SelectShopColor(def);
                var colorRect = new Rect(cell.x + 14, cell.y + 8, swatch - 28, swatch - 34);
                Panel(colorRect, def.Color, 4f);
                Outline(colorRect, new Color(0f, 0f, 0f, 0.35f), 1.5f, 4f);
                bool owned = _ctx.OwnedColors.IsOwned(def.Id);
                GUI.Label(new Rect(cell.x, cell.yMax - 26, swatch, 22), owned ? "Comprado" : def.Price.ToString(),
                    owned ? _labelSmallCenterHighlight : _labelCenter);
            }

            if (_shopSelected == null) return;

            // ── Ventana de vista previa (solo para mirar, más el botón de comprar) ──
            float imageH = (previewW - 28) * 0.75f;
            var preview = new Rect(shop.xMax + gap, y0, previewW, Mathf.Max(shopH, 46f + imageH + 12f + 42f + 16f));
            Panel(preview, DarkPanelColor, 12f);
            Register(preview);
            GUI.Label(new Rect(preview.x + 14, preview.y + 8, previewW - 28, 34), _shopSelected.DisplayName, _title);

            var image = new Rect(preview.x + 14, preview.y + 46, previewW - 28, imageH);
            if (_ctx.ColorPreview.Texture != null)
                GUI.DrawTexture(image, _ctx.ColorPreview.Texture, ScaleMode.ScaleToFit, false);

            var buy = new Rect(preview.x + 14, image.yMax + 12, previewW - 28, 42);
            int price = _shopSelected.Price;
            if (_ctx.OwnedColors.IsOwned(_shopSelected.Id))
            {
                GUI.enabled = false;
                GUI.Button(buy, "Comprado", _button);
                GUI.enabled = true;
            }
            else if (_ctx.Wallet.Coins < price)
            {
                GUI.enabled = false;
                GUI.Button(buy, $"Te faltan {price - _ctx.Wallet.Coins} monedas", _button);
                GUI.enabled = true;
            }
            else if (GUI.Button(buy, $"Comprar por {price} monedas", _buttonActive))
            {
                if (_ctx.OwnedColors.TryBuy(_shopSelected, _ctx.Wallet) == ColorCollection.BuyResult.Bought)
                    Core.GameEvents.Notify($"¡Has comprado {_shopSelected.DisplayName}! Ya puedes colorear cubos.");
            }
        }

        // ───────────── Paleta de colorear ─────────────

        public void OpenPaintPalette()
        {
            _paletteOpen = true;
        }

        public void ClosePaintPalette()
        {
            _paletteOpen = false;
            _ctx.Interaction.ClearPaintTarget();
        }

        private void DrawPaintPalette(float w)
        {
            if (!_paletteOpen) return;

            const float width = 268f, sw = 48f, sgap = 8f, pad = 14f, sectionTitle = 24f;
            const int columns = 4;

            // Secciones: "Original" + una por cada categoría con colores comprados
            var sections = new System.Collections.Generic.List<PaletteSection>();
            foreach (var category in _ctx.Colors.Categories)
            {
                var owned = _ctx.OwnedColors.OwnedIn(category);
                if (owned.Count > 0) sections.Add(new PaletteSection(category.DisplayName, owned));
            }
            bool none = sections.Count == 0;

            float contentH = sectionTitle + sw + sgap; // "Original"
            foreach (var sec in sections)
                contentH += sectionTitle + Mathf.CeilToInt(sec.Colors.Count / (float)columns) * (sw + sgap);
            float height = 44f + 44f + contentH + 28f + (none ? 44f : 0f);

            var win = new Rect(w - 16 - width, 16 + _ctx.Config.minimapSize + 12, width, height);
            Panel(win, DarkPanelColor, 12f);
            Register(win);
            GUI.Label(new Rect(win.x + pad, win.y + 6, width - 70, 34), "Colorear", _title);
            if (GUI.Button(new Rect(win.xMax - pad - 32, win.y + 8, 32, 28), "X", _button)) { ClosePaintPalette(); return; }

            var target = _ctx.Interaction.PaintTarget;
            string status = target.HasValue ? "Elige un color para el cubo marcado" : "Haz clic en un cubo de tu radio";
            GUI.Label(new Rect(win.x + pad, win.y + 42, width - pad * 2, 40), status, _labelSmall);
            string current = target.HasValue ? _ctx.World.GetPaint(target.Value) : null;

            float y = win.y + 84;
            // Original (quitar pintura)
            GUI.Label(new Rect(win.x + pad, y, width - pad * 2, sectionTitle), "Original", _labelSmallBold);
            y += sectionTitle;
            DrawPaletteSwatch(new Rect(win.x + pad, y, sw, sw), _ctx.Blocks.Normal.Color, "Original (sin pintar)", null, target.HasValue && current == null);
            y += sw + sgap;

            // Una sección por categoría
            foreach (var sec in sections)
            {
                GUI.Label(new Rect(win.x + pad, y, width - pad * 2, sectionTitle), sec.Title, _labelSmallBold);
                y += sectionTitle;
                for (int i = 0; i < sec.Colors.Count; i++)
                {
                    var def = sec.Colors[i];
                    var r = new Rect(win.x + pad + (i % columns) * (sw + sgap), y + (i / columns) * (sw + sgap), sw, sw);
                    DrawPaletteSwatch(r, def.Color, def.DisplayName, def.Id, current == def.Id);
                }
                y += Mathf.CeilToInt(sec.Colors.Count / (float)columns) * (sw + sgap);
            }

            string hovered = string.IsNullOrEmpty(GUI.tooltip) ? " " : GUI.tooltip;
            GUI.Label(new Rect(win.x + pad, y, width - pad * 2, 24), hovered, _labelSmall);
            if (none)
                GUI.Label(new Rect(win.x + pad, y + 24, width - pad * 2, 44),
                    "Aún no tienes colores: cómpralos en la tienda, junto a la fuente.", _labelSmall);
        }

        /// <summary>Una sección de la paleta: título de la categoría y sus colores comprados.</summary>
        private class PaletteSection
        {
            public readonly string Title;
            public readonly System.Collections.Generic.List<ColorDefinition> Colors;
            public PaletteSection(string title, System.Collections.Generic.List<ColorDefinition> colors) { Title = title; Colors = colors; }
        }

        private void DrawPaletteSwatch(Rect r, Color color, string name, string colorId, bool selected)
        {
            if (GUI.Button(r, new GUIContent("", name), selected ? _buttonActive : _button))
                _ctx.Interaction.PaintSelected(colorId);
            var inner = new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14);
            Panel(inner, color, 4f);
            Outline(inner, selected ? HighlightColor : new Color(0f, 0f, 0f, 0.35f), selected ? 3f : 1.5f, 4f);
        }

        // ───────────── Confirmación ─────────────

        /// <summary>Ventana de aviso con "confirmar" y "Cancelar".</summary>
        public void ShowConfirm(string message, string confirmLabel, Action onConfirm, Action onClosed = null)
        {
            CloseContextMenu(true);
            _confirmOpen = true;
            _confirmMessage = message;
            _confirmLabel = confirmLabel;
            _confirmAction = onConfirm;
            _confirmClosed = onClosed;
        }

        private void CloseConfirm()
        {
            _confirmOpen = false;
            _confirmAction = null;
            var closed = _confirmClosed;
            _confirmClosed = null;
            closed?.Invoke();
        }

        private void DrawConfirmDialog(float w, float h)
        {
            if (!_confirmOpen) return;

            // Oscurece todo un poco para que se note que hay que responder
            var full = new Rect(0, 0, w, h);
            Panel(full, new Color(0f, 0f, 0f, 0.35f), 0f);
            Register(full);

            const float width = 440f, height = 190f;
            var win = new Rect((w - width) / 2f, (h - height) / 2f, width, height);
            Panel(win, DarkPanelColor, 12f);
            Outline(win, new Color(1f, 0.55f, 0.2f, 0.9f), 2f, 12f);
            GUI.Label(new Rect(win.x + 18, win.y + 10, width - 36, 34), "¡Atención!", _title);
            GUI.Label(new Rect(win.x + 18, win.y + 48, width - 36, 80), _confirmMessage, _label);

            float bw = (width - 18 * 2 - 12) / 2f;
            if (GUI.Button(new Rect(win.x + 18, win.yMax - 56, bw, 42), "Cancelar", _button))
            {
                CloseConfirm();
                return;
            }
            if (GUI.Button(new Rect(win.x + 18 + bw + 12, win.yMax - 56, bw, 42), _confirmLabel, _buttonActive))
            {
                var action = _confirmAction;
                CloseConfirm();
                action?.Invoke();
            }
        }
    }
}
