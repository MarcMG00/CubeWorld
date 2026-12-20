using System;
using System.Collections.Generic;
using CubeWorld.Core;
using CubeWorld.InputHandling;
using CubeWorld.Items;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.UI
{
    /// <summary>Opción de un menú contextual (p. ej. "Destruir cubo"). Futuro: "Pintar cubo"...</summary>
    public class ContextMenuOption
    {
        public readonly string Label;
        public readonly Action OnSelected;

        public ContextMenuOption(string label, Action onSelected)
        {
            Label = label;
            OnSelected = onSelected;
        }
    }

    /// <summary>
    /// Interfaz en pantalla, dibujada con IMGUI (OnGUI):
    ///  - arriba a la izquierda: monedas (icono + número);
    ///  - arriba a la derecha: minimapa (Minimap.cs);
    ///  - abajo a la izquierda: botón de ajustes (engranaje) y botón "i" con los controles;
    ///  - abajo en el centro: lo que llevas en la mano + icono del inventario (o tecla Q);
    ///  - ventana de inventario: clic en un objeto para cogerlo;
    ///  - mensajes y menú contextual ("Destruir cubo", "Colorear cubo").
    ///  - Tienda, paleta de colorear y ventana de confirmación: en HudGUI.Windows.cs.
    ///
    /// IMGUI es el sistema de interfaz más simple de Unity (todo por código). Cuando el juego
    /// crezca se puede pasar a UI Toolkit o uGUI cambiando solo esta clase.
    /// </summary>
    public partial class HudGUI : MonoBehaviour
    {
        private const float ReferenceHeight = 900f;
        private const float ToastDuration = 2.6f;
        private const int InventoryColumns = 5;
        private const int InventoryMinSlots = 10;

        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color DarkPanelColor = new Color(0.08f, 0.1f, 0.16f, 0.92f);
        private static readonly Color CoinColor = new Color(1f, 0.8f, 0.15f);
        private static readonly Color HighlightColor = new Color(1f, 0.85f, 0.3f);

        private class Toast { public string Text; public float Time; }

        private GameContext _ctx;
        private float _scale = 1f;

        // Rectángulos ocupados por la interfaz (para no colocar cubos al hacer clic en un botón).
        private readonly List<Rect> _drawingRects = new List<Rect>();
        private List<Rect> _uiRects = new List<Rect>();

        private readonly List<Toast> _toasts = new List<Toast>();
        private float _coinFlashTime = -10f;
        private int _lastCoinDelta;

        // Ventanas y desplegables
        private bool _helpOpen;
        private bool _settingsOpen;
        private bool _inventoryOpen;
        private int _inventoryOpenedFrame;
        private Rect _inventoryRect;

        private bool _menuOpen;
        private Vector2 _menuPos; // coordenadas GUI (sin escalar)
        private ContextMenuOption[] _menuOptions;
        private Action _menuClosed;
        private Rect _menuRect;
        private int _menuOpenedFrame;

        private GUIStyle _label, _labelSmall, _labelSmallBold, _labelSmallCenterHighlight, _labelCenter, _labelCenterHighlight, _button, _buttonActive, _title, _iconLetter;

        public bool ContextMenuOpen => _menuOpen;
        public bool InventoryOpen => _inventoryOpen;

        /// <summary>Hay una ventana "modal" abierta: el ratón no debe actuar sobre el mundo.</summary>
        public bool BlocksWorldInput => _menuOpen || _inventoryOpen || _shopOpen || _confirmOpen;

        public void Init(GameContext ctx)
        {
            _ctx = ctx;
            GameEvents.Notification += AddToast;
            ctx.Wallet.Changed += OnCoinsChanged;
        }

        private void OnDestroy()
        {
            GameEvents.Notification -= AddToast;
            if (_ctx != null) _ctx.Wallet.Changed -= OnCoinsChanged;
        }

        private void AddToast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _toasts.Add(new Toast { Text = text, Time = Time.time });
            if (_toasts.Count > 4) _toasts.RemoveAt(0);
        }

        private void OnCoinsChanged(int delta)
        {
            if (delta == 0) return;
            _lastCoinDelta = delta;
            _coinFlashTime = Time.time;
        }

        /// <summary>¿Está el ratón (coordenadas de pantalla de Unity) encima de la interfaz?</summary>
        public bool IsPointerOverUI(Vector2 screenPos)
        {
            var guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
            foreach (var r in _uiRects)
                if (r.Contains(guiPos)) return true;
            return false;
        }

        // ───────────────────────── Ventanas ─────────────────────────

        public void ToggleInventory()
        {
            if (_inventoryOpen) { _inventoryOpen = false; return; }
            if (_shopOpen) CloseShop();
            CloseContextMenu(true);
            _helpOpen = false;
            _settingsOpen = false;
            _inventoryOpen = true;
            _inventoryOpenedFrame = Time.frameCount;
        }

        public void OpenContextMenu(Vector2 screenPos, ContextMenuOption[] options, Action onClosed)
        {
            CloseContextMenu(runCallback: true);
            _menuPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
            _menuOptions = options;
            _menuClosed = onClosed;
            _menuOpen = true;
            _menuOpenedFrame = Time.frameCount; // el mismo clic que abre el menú no debe cerrarlo
        }

        private void CloseContextMenu(bool runCallback)
        {
            if (!_menuOpen) return;
            _menuOpen = false;
            var cb = _menuClosed;
            _menuClosed = null;
            if (runCallback) cb?.Invoke();
        }

        private void Update()
        {
            if (!_confirmOpen && !_shopOpen && InputAdapter.GetKeyDown(GameKey.Inventory)) ToggleInventory();

            if (InputAdapter.GetKeyDown(GameKey.Cancel))
            {
                // Esc cierra lo que esté abierto, de lo más "encima" a lo de debajo.
                if (_confirmOpen) CloseConfirm();
                else if (_menuOpen) CloseContextMenu(true);
                else if (_shopOpen) CloseShop();
                else if (_inventoryOpen) _inventoryOpen = false;
                else if (_settingsOpen) _settingsOpen = false;
                else if (_helpOpen) _helpOpen = false;
                else if (_paletteOpen) ClosePaintPalette();
            }
            _toasts.RemoveAll(t => Time.time - t.Time > ToastDuration);
        }

        // ───────────────────────── Dibujo ─────────────────────────

        private void OnGUI()
        {
            if (_ctx == null) return;
            EnsureStyles();

            _scale = Mathf.Max(0.75f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) _drawingRects.Clear();

            // Con la ventana de confirmación abierta, todo lo demás queda desactivado.
            GUI.enabled = !_confirmOpen;
            DrawCoins();
            DrawMinimap(w);
            DrawHandAndInventoryButton(w, h);
            DrawPrompt(w, h);
            DrawEdgeGuardIndicator(w, h);
            DrawSettings(h);
            DrawInfo(h);
            DrawToasts(w);
            DrawPaintPalette(w);
            DrawInventoryWindow(w, h);
            DrawShopWindow(w, h);
            DrawContextMenu();
            GUI.enabled = true;
            DrawConfirmDialog(w, h);

            if (repaint) _uiRects = new List<Rect>(_drawingRects);
        }

        /// <summary>Apunta un rectángulo como "interfaz" (en píxeles reales de pantalla).</summary>
        private void Register(Rect r)
        {
            if (Event.current.type == EventType.Repaint)
                _drawingRects.Add(new Rect(r.x * _scale, r.y * _scale, r.width * _scale, r.height * _scale));
        }

        private static void Panel(Rect r, Color color, float radius = 10f)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private static void Outline(Rect r, Color color, float thickness, float radius)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, thickness, radius);
        }

        // Monedas: solo icono + número
        private void DrawCoins()
        {
            string text = _ctx.Wallet.Coins.ToString();
            float width = 64f + text.Length * 13f;
            var r = new Rect(16, 16, width, 48);
            Panel(r, PanelColor);
            Register(r);

            var coin = new Rect(r.x + 12, r.y + 12, 24, 24);
            Panel(coin, CoinColor, 12f);
            Outline(coin, new Color(0.75f, 0.55f, 0.05f), 2f, 12f);
            GUI.Label(new Rect(r.x + 44, r.y, width - 48, r.height), text, _title);

            float since = Time.time - _coinFlashTime;
            if (since < 1.2f)
            {
                var c = _lastCoinDelta > 0 ? CoinColor : new Color(1f, 0.4f, 0.4f);
                c.a = 1f - since / 1.2f;
                var prev = GUI.color;
                GUI.color = c;
                GUI.Label(new Rect(r.xMax + 8, r.y + 8 - since * 14f, 80, 32), (_lastCoinDelta > 0 ? "+" : "") + _lastCoinDelta, _title);
                GUI.color = prev;
            }
        }

        // Minimapa (esquina superior derecha). La cámara se reinicia con la tecla R.
        private void DrawMinimap(float w)
        {
            float size = _ctx.Config.minimapSize;
            var map = new Rect(w - 16 - size, 16, size, size);
            Register(map);
            _ctx.Minimap.Draw(map);
        }

        // Mano + icono de inventario (abajo en el centro)
        private void DrawHandAndInventoryButton(float w, float h)
        {
            const float size = 72f, gap = 10f, handWidth = 220f;
            float total = handWidth + gap + size;
            float x = (w - total) / 2f, y = h - size - 16f;

            // Lo que llevas en la mano
            var handRect = new Rect(x, y, handWidth, size);
            Panel(handRect, PanelColor);
            Register(handRect);
            GUI.Label(new Rect(handRect.x + 12, handRect.y + 6, handWidth - 20, 22), "En la mano", _labelSmall);
            var hand = _ctx.Hand;
            if (hand.IsEmpty)
            {
                GUI.Label(new Rect(handRect.x + 12, handRect.y + 30, handWidth - 20, 30), "Nada", _label);
            }
            else
            {
                DrawBlockIcon(new Rect(handRect.x + 8, handRect.y + 28, 36, 36), hand.Type);
                string from = hand.Source == ItemSource.Fountain ? "fuente" : "inventario";
                GUI.Label(new Rect(handRect.x + 48, handRect.y + 28, handWidth - 54, 40),
                    $"{hand.Type.DisplayName}\n<size=12>de la {from}</size>", _labelSmall);
            }

            // Icono de inventario (mochila)
            var bag = new Rect(handRect.xMax + gap, y, size, size);
            Register(bag);
            if (GUI.Button(bag, GUIContent.none, _inventoryOpen ? _buttonActive : _button))
                ToggleInventory();
            DrawBagIcon(new Rect(bag.x + 14, bag.y + 10, size - 28, size - 22));
            GUI.Label(new Rect(bag.x + 5, bag.y + 2, 20, 18), "Q", _labelSmall);
        }

        /// <summary>Dibuja el icono de un tipo de bloque (foto hecha por BlockIconRenderer).</summary>
        private void DrawBlockIcon(Rect r, BlockType type)
        {
            var icon = _ctx.BlockIcons != null ? _ctx.BlockIcons.Get(type) : null;
            if (icon != null)
            {
                GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit, true);
                return;
            }
            // Por si acaso no hay icono: un cuadrado de su color
            var inner = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8);
            Panel(inner, type.Color, 4f);
            Outline(inner, new Color(0f, 0f, 0f, 0.35f), 1.5f, 4f);
        }

        private static void DrawBagIcon(Rect r)
        {
            var brown = new Color(0.62f, 0.40f, 0.20f);
            var dark = new Color(0.45f, 0.28f, 0.13f);
            // Asa
            Outline(new Rect(r.x + r.width * 0.28f, r.y, r.width * 0.44f, r.height * 0.4f), dark, 4f, 8f);
            // Cuerpo y solapa
            var body = new Rect(r.x, r.y + r.height * 0.22f, r.width, r.height * 0.78f);
            Panel(body, brown, 8f);
            Panel(new Rect(body.x, body.y, body.width, body.height * 0.38f), dark, 8f);
            // Cierre
            Panel(new Rect(body.center.x - 4, body.y + body.height * 0.3f, 8, 8), HighlightColor, 2f);
        }

        // Ventana de inventario: rejilla de casillas, clic para coger
        private void DrawInventoryWindow(float w, float h)
        {
            if (!_inventoryOpen) return;

            var items = new List<KeyValuePair<BlockType, int>>();
            foreach (var pair in _ctx.Inventory.Entries)
                if (pair.Value > 0) items.Add(pair);

            const float slot = 72f, gap = 8f, pad = 14f, header = 38f;
            int slots = Mathf.Max(InventoryMinSlots, Mathf.CeilToInt(items.Count / (float)InventoryColumns) * InventoryColumns);
            int rows = slots / InventoryColumns;
            float width = pad * 2 + InventoryColumns * slot + (InventoryColumns - 1) * gap;
            float footer = HeldFromInventory() ? 46f : 26f;
            float height = header + pad + rows * slot + (rows - 1) * gap + footer + pad;
            _inventoryRect = new Rect((w - width) / 2f, h - 16f - 72f - 12f - height, width, height);
            Register(_inventoryRect);

            // Clic fuera de la ventana → cerrar
            var e = Event.current;
            if (e.type == EventType.MouseDown && Time.frameCount != _inventoryOpenedFrame
                && !_inventoryRect.Contains(e.mousePosition) && !IsOverInventoryButton(e.mousePosition))
            {
                _inventoryOpen = false;
                return;
            }

            Panel(_inventoryRect, DarkPanelColor, 10f);
            GUI.Label(new Rect(_inventoryRect.x + pad, _inventoryRect.y + 6, width - pad * 2 - 40, header), "Inventario", _title);
            if (GUI.Button(new Rect(_inventoryRect.xMax - pad - 32, _inventoryRect.y + 8, 32, 28), "X", _button))
            {
                _inventoryOpen = false;
                return;
            }

            float top = _inventoryRect.y + header + pad / 2f;
            for (int i = 0; i < slots; i++)
            {
                int col = i % InventoryColumns, row = i / InventoryColumns;
                var r = new Rect(_inventoryRect.x + pad + col * (slot + gap), top + row * (slot + gap), slot, slot);

                if (i >= items.Count)
                {
                    Panel(r, new Color(1f, 1f, 1f, 0.06f), 6f);
                    continue;
                }

                var type = items[i].Key;
                bool inHand = !_ctx.Hand.IsEmpty && _ctx.Hand.Source == ItemSource.Inventory && _ctx.Hand.Type == type;
                if (GUI.Button(r, GUIContent.none, inHand ? _buttonActive : _button))
                {
                    if (_ctx.Interaction.TakeFromInventory(type)) _inventoryOpen = false;
                }
                DrawBlockIcon(new Rect(r.x + 14, r.y + 4, 44, 44), type);
                GUI.Label(new Rect(r.x, r.y + 46, slot, 22), type.HasUnlimitedStorage ? $"x{items[i].Value}" : $"{items[i].Value}/{type.InventoryLimit}", _labelCenter);
            }

            float footerY = top + rows * slot + (rows - 1) * gap + 6f;
            if (HeldFromInventory())
            {
                if (GUI.Button(new Rect(_inventoryRect.x + pad, footerY, width - pad * 2, 34), "Guardar lo que llevo en la mano", _button))
                    _ctx.Interaction.StoreHeldInInventory();
            }
            else
            {
                string hint = items.Count == 0 ? "Vacío: destruye cubos para guardarlos aquí" : "Haz clic en un objeto para cogerlo";
                GUI.Label(new Rect(_inventoryRect.x + pad, footerY, width - pad * 2, 22), hint, _labelSmall);
            }
        }

        private bool HeldFromInventory() => !_ctx.Hand.IsEmpty && _ctx.Hand.Source == ItemSource.Inventory;

        private bool IsOverInventoryButton(Vector2 guiPos)
        {
            // El propio icono ya abre/cierra la ventana; no la cerramos dos veces.
            const float size = 72f, gap = 10f, handWidth = 220f;
            float w = Screen.width / _scale, h = Screen.height / _scale;
            float x = (w - (handWidth + gap + size)) / 2f + handWidth + gap;
            return new Rect(x, h - size - 16f, size, size).Contains(guiPos);
        }

        // Aviso de "modo borde" activo (tecla C), encima de la mano y el inventario
        private void DrawEdgeGuardIndicator(float w, float h)
        {
            if (!_ctx.Player.EdgeGuard) return;
            var r = new Rect((w - 302f) / 2f, h - 72 - 16 - 46 - 44, 302f, 36);
            Panel(r, new Color(0.15f, 0.45f, 0.25f, 0.8f), 8f);
            GUI.Label(r, "Modo borde activo  (C para quitar)", _labelCenter);
        }

        private void DrawPrompt(float w, float h)
        {
            if (BlocksWorldInput) return;
            var target = _ctx.Interaction.Hovered ?? _ctx.Interaction.Nearby;
            if (target == null) return;
            string key = _ctx.Interaction.Hovered != null ? "Clic" : "[E]";
            var r = new Rect((w - 320) / 2f, h - 72 - 16 - 46, 320, 38);
            Panel(r, new Color(0f, 0f, 0f, 0.6f), 8f);
            GUI.Label(r, $"{key}  {target.Prompt}", _labelCenter);
        }

        // Botón "i" (abajo a la izquierda) y su ventanita de controles
        private void DrawInfo(float h)
        {
            var button = new Rect(16 + 44 + 10, h - 16 - 44, 44, 44); // a la derecha del engranaje
            Register(button);
            Panel(button, _helpOpen ? HighlightColor : PanelColor, 22f);
            Outline(button, new Color(1f, 1f, 1f, 0.7f), 2f, 22f);
            var prev = GUI.contentColor;
            GUI.contentColor = _helpOpen ? Color.black : Color.white;
            GUI.Label(button, "i", _iconLetter);
            GUI.contentColor = prev;
            if (GUI.Button(button, GUIContent.none, GUIStyle.none))
            {
                _helpOpen = !_helpOpen;
                if (_helpOpen) _settingsOpen = false;
            }

            if (!_helpOpen) return;

            const string text =
                "<b>Controles</b>\n" +
                "WASD / flechas: moverse\n" +
                "Espacio: saltar\n" +
                "C: modo borde (no caerse de los cubos)\n" +
                "Clic en el cubo suelto o E: cogerlo\n" +
                "Clic con cubo en mano: pegarlo\n" +
                "Clic sin cubo: destruir un cubo\n" +
                "Q o icono de mochila: inventario\n" +
                "E junto al tótem: guardar partida\n" +
                "E junto a la tienda: comprar colores\n" +
                "Clic en un cubo → Colorear cubo\n" +
                "Clic derecho + arrastrar: girar cámara\n" +
                "(o clic izquierdo fuera de tu radio)\n" +
                "R: reiniciar la cámara\n" +
                "Rueda: zoom · Esc: cerrar / cancelar";
            var popup = new Rect(16, button.y - 10 - 344, 390, 344);
            Panel(popup, DarkPanelColor);
            Register(popup);
            GUI.Label(new Rect(popup.x + 14, popup.y + 10, popup.width - 24, popup.height - 16), text, _labelSmall);
        }

        // Botón de ajustes (engranaje, abajo a la izquierda) y su ventana
        private void DrawSettings(float h)
        {
            var button = new Rect(16, h - 16 - 44, 44, 44);
            Register(button);
            Panel(button, _settingsOpen ? HighlightColor : PanelColor, 22f);
            Outline(button, new Color(1f, 1f, 1f, 0.7f), 2f, 22f);
            DrawGearIcon(button.center, _settingsOpen ? Color.black : Color.white, _settingsOpen ? HighlightColor : new Color(0.2f, 0.2f, 0.22f));
            if (GUI.Button(button, GUIContent.none, GUIStyle.none))
            {
                _settingsOpen = !_settingsOpen;
                if (_settingsOpen) _helpOpen = false;
            }
            if (!_settingsOpen) return;

            // Velocidad: barra deslizante de niveles 1..N (nivel 1 = velocidad mínima, p. ej. 4).
            var settings = _ctx.Settings;
            int minSpeed = Mathf.RoundToInt(settings.MinPlayerSpeed);
            int levels = Mathf.RoundToInt(settings.MaxPlayerSpeed) - minSpeed + 1;
            int level = Mathf.RoundToInt(settings.PlayerSpeed) - minSpeed + 1;

            const float width = 300f, height = 128f, pad = 18f;
            var popup = new Rect(16, button.y - 10 - height, width, height);
            Panel(popup, DarkPanelColor);
            Register(popup);

            GUI.Label(new Rect(popup.x + pad, popup.y + 6, width - pad * 2, 34), "Ajustes", _title);
            GUI.Label(new Rect(popup.x + pad, popup.y + 42, width - pad * 2, 24), $"Velocidad del personaje: {level}", _labelSmall);

            var slider = new Rect(popup.x + pad, popup.y + 72, width - pad * 2, 20);
            float raw = GUI.HorizontalSlider(slider, level, 1f, levels);
            int newLevel = Mathf.Clamp(Mathf.RoundToInt(raw), 1, levels);
            if (newLevel != level) settings.PlayerSpeed = minSpeed + newLevel - 1; // se guarda solo

            // Números 1..N bajo cada posición de la barra
            float thumb = GUI.skin.horizontalSliderThumb.fixedWidth > 0 ? GUI.skin.horizontalSliderThumb.fixedWidth : 12f;
            for (int i = 1; i <= levels; i++)
            {
                float t = levels > 1 ? (i - 1f) / (levels - 1f) : 0f;
                float x = slider.x + thumb / 2f + t * (slider.width - thumb);
                GUI.Label(new Rect(x - 15f, slider.yMax, 30f, 22f), i.ToString(), i == newLevel ? _labelCenterHighlight : _labelCenter);
            }
        }

        private static void DrawGearIcon(Vector2 c, Color color, Color hole)
        {
            // 8 dientes alrededor + cuerpo redondo + agujero central
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var tooth = new Rect(c.x + Mathf.Cos(a) * 11f - 4f, c.y + Mathf.Sin(a) * 11f - 4f, 8f, 8f);
                Panel(tooth, color, 2f);
            }
            Panel(new Rect(c.x - 11f, c.y - 11f, 22f, 22f), color, 11f);
            Panel(new Rect(c.x - 4.5f, c.y - 4.5f, 9f, 9f), hole, 4.5f);
        }

        private void DrawToasts(float w)
        {
            float y = 80f;
            foreach (var t in _toasts)
            {
                float age = Time.time - t.Time;
                float alpha = Mathf.Clamp01((ToastDuration - age) / 0.5f);
                var r = new Rect((w - 520) / 2f, y, 520, 38);
                Panel(r, new Color(0.08f, 0.1f, 0.16f, 0.8f * alpha), 8f);
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(r, t.Text, _labelCenter);
                GUI.color = prev;
                y += 44f;
            }
        }

        private void DrawContextMenu()
        {
            if (!_menuOpen || _menuOptions == null) return;

            const float itemH = 38f, width = 190f, pad = 6f;
            var pos = _menuPos / _scale;
            float height = pad * 2 + _menuOptions.Length * (itemH + 4) - 4;
            _menuRect = new Rect(pos.x + 8, pos.y + 8, width, height);
            Register(_menuRect);

            // Clic fuera del menú → cerrar
            var e = Event.current;
            if (e.type == EventType.MouseDown && Time.frameCount != _menuOpenedFrame && !_menuRect.Contains(e.mousePosition))
            {
                CloseContextMenu(true);
                e.Use();
                return;
            }

            Panel(_menuRect, DarkPanelColor, 8f);
            for (int i = 0; i < _menuOptions.Length; i++)
            {
                var opt = _menuOptions[i];
                var r = new Rect(_menuRect.x + pad, _menuRect.y + pad + i * (itemH + 4), width - pad * 2, itemH);
                if (GUI.Button(r, opt.Label, _button))
                {
                    CloseContextMenu(true);
                    opt.OnSelected?.Invoke();
                    break;
                }
            }
        }

        private void EnsureStyles()
        {
            if (_label != null) return;

            _label = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true, wordWrap = true };
            _label.normal.textColor = Color.white;

            _labelSmall = new GUIStyle(_label) { fontSize = 14 };
            _labelCenter = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            _labelCenterHighlight = new GUIStyle(_labelCenter) { fontStyle = FontStyle.Bold };
            _labelSmallBold = new GUIStyle(_labelSmall) { fontStyle = FontStyle.Bold };
            _labelSmallBold.normal.textColor = new Color(0.8f, 0.82f, 0.9f);
            _labelSmallCenterHighlight = new GUIStyle(_labelCenter) { fontStyle = FontStyle.Bold, fontSize = 13 };
            _labelSmallCenterHighlight.normal.textColor = HighlightColor;
            _labelCenterHighlight.normal.textColor = HighlightColor;
            _title = new GUIStyle(_label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _iconLetter = new GUIStyle(_label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _iconLetter.normal.textColor = Color.white;

            _button = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            _buttonActive = new GUIStyle(_button);
            _buttonActive.normal.textColor = HighlightColor;
            _buttonActive.hover.textColor = new Color(1f, 0.9f, 0.5f);
        }
    }
}
