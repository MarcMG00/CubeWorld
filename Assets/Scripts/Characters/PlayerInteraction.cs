using CubeWorld.Building;
using CubeWorld.Core;
using CubeWorld.InputHandling;
using CubeWorld.Items;
using CubeWorld.Rendering;
using CubeWorld.Structures;
using CubeWorld.UI;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Todo lo que el jugador hace con el ratón y las teclas de acción:
    ///  - Con cubo en la mano: vista previa VERDE si se puede poner ahí, ROJA si no; clic para pegarlo.
    ///  - Sin cubo: clic sobre un cubo de tu radio → menú "Destruir cubo" / "Colorear cubo".
    ///  - Con la paleta de colorear abierta: clic sobre un cubo lo marca para pintarlo.
    ///  - Clic o E sobre objetos (cubo de la fuente, tótem).
    ///  - Clic donde no se puede hacer nada (fuera del radio de 5 cubos, en el vacío...):
    ///    mantener y arrastrar gira la cámara.
    ///  - Sacar/guardar cubos del inventario (lo llama la interfaz al hacer clic en una casilla).
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        private const float MaxRayDistance = 500f;
        private const float NearbyDistance = 2.5f;

        private GameContext _ctx;
        private Camera _cam;
        private GameObject _preview;
        private Material _previewMaterial;
        private Vector3Int? _pendingDestroy;
        private GameObject _selectionBox;
        // "Fantasmas": copia semitransparente de los bloques que se giran (rail), para ver su orientación
        private readonly System.Collections.Generic.Dictionary<string, GameObject> _ghosts =
            new System.Collections.Generic.Dictionary<string, GameObject>();
        private Material _ghostMaterial;
        private GameObject _activeGhost;
        private Material _selectionMaterial;

        /// <summary>Cubo marcado para pintar (mientras la paleta "Colorear" está abierta).</summary>
        public Vector3Int? PaintTarget { get; private set; }

        /// <summary>Objeto bajo el ratón (para mostrar ayuda en la interfaz).</summary>
        public IInteractable Hovered { get; private set; }
        /// <summary>Objeto más cercano al personaje (tecla E).</summary>
        public IInteractable Nearby { get; private set; }

        public void Init(GameContext ctx, Camera cam)
        {
            _ctx = ctx;
            _cam = cam;
            _previewMaterial = MaterialFactory.Transparent(ctx.Config.previewValidColor);
            _preview = PrimitiveFactory.MeshObject("PlacementPreview", PrimitiveFactory.CubeMesh, _previewMaterial,
                null, Vector3.zero, Vector3.one, castShadows: false);
            _preview.GetComponent<MeshRenderer>().receiveShadows = false;
            _preview.SetActive(false);

            _ghostMaterial = MaterialFactory.Transparent(ctx.Config.previewValidColor);
            _selectionMaterial = MaterialFactory.Transparent(ctx.Config.paintSelectionColor);
            _selectionBox = PrimitiveFactory.MeshObject("PaintSelection", PrimitiveFactory.CubeMesh, _selectionMaterial,
                null, Vector3.zero, Vector3.one * 1.1f, castShadows: false);
            _selectionBox.GetComponent<MeshRenderer>().receiveShadows = false;
            _selectionBox.SetActive(false);
        }

        private void Update()
        {
            if (_ctx == null) return;
            UpdateSelectionBox();
            HandleKeys();
            Nearby = Interactables.FindNearest(transform.position + Vector3.up * 0.5f, NearbyDistance);

            Vector2 mouse = InputAdapter.MousePosition;
            bool blocked = _ctx.CameraRig.IsDragging || _ctx.Hud.BlocksWorldInput || _ctx.Hud.IsPointerOverUI(mouse);
            if (blocked)
            {
                Hovered = null;
                if (_pendingDestroy.HasValue) ShowPreview(_pendingDestroy.Value, _ctx.Config.destroyHighlightColor, 1.06f);
                else HidePreview();
                return;
            }

            bool click = InputAdapter.LeftClickDown;
            Ray ray = _cam.ScreenPointToRay(mouse);
            // Los bloques que se ven transparentes (tapaban al personaje) se atraviesan con el ratón.
            bool hasVoxel = VoxelRaycaster.Raycast(_ctx.World, ray, MaxRayDistance, out VoxelHit hit, _ctx.WorldRenderer.IsFaded);
            float voxelDistance = hasVoxel ? hit.Distance : float.PositiveInfinity;

            // ¿Hay un objeto (cubo suelto, tótem) más cerca que el primer cubo?
            Hovered = null;
            if (Physics.Raycast(ray, out RaycastHit physicsHit, MaxRayDistance, ~0, QueryTriggerInteraction.Collide)
                && physicsHit.distance <= voxelDistance + 0.01f)
            {
                Hovered = physicsHit.collider.GetComponentInParent<IInteractable>();
            }

            // Cada "Handle..." devuelve true si el clic ha servido para algo en el mundo.
            bool used;
            if (Hovered != null) { HidePreview(); used = click && TryInteractByClick(Hovered); }
            else if (!hasVoxel) { HidePreview(); used = false; }
            else if (!_ctx.Hand.IsEmpty) used = HandlePlacement(hit, click);
            else used = HandleDestroyHover(hit, click);

            // Si el clic no servía para nada aquí (p. ej. fuera de tu radio), se usa para girar la cámara.
            if (click && !used) _ctx.CameraRig.BeginDrag(mouse);
        }

        // ───────────── Teclas ─────────────

        private void HandleKeys()
        {
            if (_ctx.Hud.ShopOpen) return; // comprando: nada más
            if (InputAdapter.GetKeyDown(GameKey.Interact) && Nearby != null) TryInteract(Nearby);
        }

        private bool InReachOf(IInteractable target) =>
            (target.Position - transform.position).magnitude <= _ctx.Config.reachRadius + 0.5f;

        private void TryInteract(IInteractable target)
        {
            if (!InReachOf(target)) { GameEvents.Notify("Acércate más"); return; }
            if (target.CanInteract(_ctx)) target.Interact(_ctx);
        }

        /// <summary>Clic sobre un objeto: solo actúa si está en tu radio (si no, el clic gira la cámara).</summary>
        private bool TryInteractByClick(IInteractable target)
        {
            if (!InReachOf(target)) return false;
            if (target.CanInteract(_ctx)) target.Interact(_ctx);
            return true;
        }

        /// <summary>
        /// Pone en la mano un objeto del inventario. Si ya llevabas otro del inventario, lo cambia.
        /// Devuelve true si lo ha conseguido.
        /// </summary>
        public bool TakeFromInventory(BlockType type)
        {
            var hand = _ctx.Hand;
            if (!hand.IsEmpty && hand.Source == ItemSource.Fountain)
            {
                GameEvents.Notify("Primero coloca el cubo de la fuente");
                return false;
            }
            if (!hand.IsEmpty && hand.Type == type) return true; // ya lo llevas

            if (_ctx.Inventory.GetCount(type) <= 0) return false;
            if (!hand.IsEmpty && !StoreHeldInInventory()) return false;

            _ctx.Inventory.TryTake(type);
            hand.Hold(type, ItemSource.Inventory);
            return true;
        }

        /// <summary>Devuelve al inventario lo que llevas en la mano (si viene del inventario).</summary>
        public bool StoreHeldInInventory()
        {
            var hand = _ctx.Hand;
            if (hand.IsEmpty) return true;
            if (hand.Source != ItemSource.Inventory)
            {
                GameEvents.Notify("El cubo de la fuente no se puede guardar: colócalo");
                return false;
            }
            if (_ctx.Inventory.Add(hand.Type, 1) != 1)
            {
                GameEvents.Notify("El inventario está lleno");
                return false;
            }
            hand.Clear();
            return true;
        }

        // ───────────── Poner cubos ─────────────

        private bool HandlePlacement(VoxelHit hit, bool click)
        {
            Vector3Int target = hit.AdjacentCell;
            var error = _ctx.Placement.Validate(target, _ctx.Hand.Type);

            // Celda ocupada o fuera del mundo: no se enseña nada y el clic gira la cámara.
            if (error == PlacementError.OutOfBounds || error == PlacementError.Occupied)
            {
                HidePreview();
                return false;
            }

            bool ok = error == PlacementError.None;
            var color = ok ? _ctx.Config.previewValidColor : _ctx.Config.previewInvalidColor;
            if (_ctx.Hand.Type.IsRotatable)
                ShowGhost(target, _ctx.Hand.Type, color); // se ve el rail tal y como quedará (con su dirección)
            else
                ShowPreview(target, color, 1f, _ctx.Hand.Type.Shape);

            if (!click) return false;
            if (error == PlacementError.OutOfReach) return false; // fuera del radio → girar cámara
            if (!ok) { GameEvents.Notify(PlacementValidator.Describe(error)); return true; }
            PlaceHeldCube(target);
            return true;
        }

        private void PlaceHeldCube(Vector3Int cell)
        {
            var type = _ctx.Hand.Type;
            var source = _ctx.Hand.Source;
            int rotation = type.IsRotatable ? FacingQuarter() : 0;
            if (!_ctx.World.SetBlock(cell, type, rotation)) return;

            _ctx.Hand.Clear();
            _ctx.Wallet.Add(_ctx.Config.coinsPerPlacedCube);
            GameEvents.RaiseCubePlaced(new PlacementInfo { Cell = cell, Type = type, Source = source });
        }

        // ───────────── Destruir cubos ─────────────

        private bool HandleDestroyHover(VoxelHit hit, bool click)
        {
            var type = hit.IsFloor ? null : _ctx.World.GetBlock(hit.Cell);
            if (type == null || !type.IsDestructible || !_ctx.Player.IsWithinReach(hit.Cell))
            {
                HidePreview();
                return false; // nada que destruir en tu radio → el clic gira la cámara
            }

            Vector3Int cell = hit.Cell;

            // Con la paleta abierta, el clic solo marca el cubo que se va a pintar.
            if (_ctx.Hud.PaintPaletteOpen)
            {
                ShowPreview(cell, _ctx.Config.previewValidColor, 1.04f);
                if (click) SelectPaintTarget(cell);
                return click;
            }

            ShowPreview(cell, _ctx.Config.destroyHighlightColor, 1.06f);
            if (!click) return false;

            _pendingDestroy = cell;
            var options = new System.Collections.Generic.List<ContextMenuOption>
            {
                new ContextMenuOption(type.Shape is CubeShape ? "Destruir cubo" : "Quitar " + type.DisplayName.ToLowerInvariant(), () => RequestDestroy(cell)),
            };
            if (type.IsPaintable)
                options.Add(new ContextMenuOption("Colorear cubo", () => { _ctx.Hud.OpenPaintPalette(); SelectPaintTarget(cell); }));
            options.Add(new ContextMenuOption("Cancelar", null));
            _ctx.Hud.OpenContextMenu(InputAdapter.MousePosition, options.ToArray(), onClosed: () => _pendingDestroy = null);
            return true;
        }

        /// <summary>Si se van a destruir muchos cubos de golpe, primero avisa.</summary>
        private void RequestDestroy(Vector3Int cell)
        {
            int count = _ctx.World.PreviewDestroyCount(cell);
            if (count <= _ctx.Config.destroyWarningThreshold)
            {
                DestroyCube(cell);
                return;
            }

            int extra = count - 1; // los que caen además del cubo que quitas
            int limit = _ctx.Inventory.GetLimit(_ctx.Blocks.Normal);
            string message = $"Al quitar este cubo, {extra} cubos más se destruirán. " +
                             $"El máximo actual de espacios en el inventario es de {limit} cubos.\n" +
                             "¿Estás seguro de destruir este cubo?";
            _ctx.Hud.ShowConfirm(message, "Destruir", () => DestroyCube(cell), () => _pendingDestroy = null);
            _pendingDestroy = cell; // mantener el cubo marcado mientras se decide
        }

        private void DestroyCube(Vector3Int cell)
        {
            // Volvemos a comprobar por si algo ha cambiado mientras el menú estaba abierto.
            if (!_ctx.Hand.IsEmpty) { GameEvents.Notify("Suelta el cubo de la mano para destruir"); return; }
            if (!_ctx.Player.IsWithinReach(cell)) { GameEvents.Notify("Demasiado lejos"); return; }

            var removed = _ctx.World.DestroyWithCollapse(cell);
            if (removed.Count == 0) return;

            int stored = 0;
            foreach (var pair in removed) stored += _ctx.Inventory.Add(pair.Value, 1);

            int coins = stored * _ctx.Config.coinsPerDestroyedCube;
            _ctx.Wallet.Add(coins);

            var info = new DestructionInfo { Destroyed = removed.Count, Stored = stored, Lost = removed.Count - stored, Coins = coins };
            GameEvents.RaiseCubesDestroyed(info);

            string msg = info.Destroyed == 1 ? "Cubo destruido" : $"{info.Destroyed} cubos destruidos";
            if (info.Lost > 0) msg += $" ({info.Lost} perdidos: inventario lleno)";
            GameEvents.Notify(msg);
        }

        // ───────────── Colorear cubos ─────────────

        public void SelectPaintTarget(Vector3Int cell)
        {
            var type = _ctx.World.GetBlock(cell);
            if (type == null || !type.IsDestructible) return;
            if (!type.IsPaintable) { GameEvents.Notify(type.DisplayName + ": no se puede colorear"); return; }
            PaintTarget = cell;
        }

        public void ClearPaintTarget() => PaintTarget = null;

        /// <summary>Pinta el cubo marcado. colorId null = volver al color original.</summary>
        public void PaintSelected(string colorId)
        {
            if (!PaintTarget.HasValue)
            {
                GameEvents.Notify("Primero haz clic en un cubo de tu radio");
                return;
            }
            if (_ctx.World.SetPaint(PaintTarget.Value, colorId))
                GameEvents.RaiseCubePainted(PaintTarget.Value, colorId);
        }

        private void UpdateSelectionBox()
        {
            // Si el cubo marcado ha desaparecido (destruido), se desmarca.
            if (PaintTarget.HasValue && !_ctx.World.HasBlock(PaintTarget.Value)) PaintTarget = null;

            bool show = PaintTarget.HasValue && _ctx.Hud.PaintPaletteOpen;
            _selectionBox.SetActive(show);
            if (!show) return;
            var c = PaintTarget.Value;
            _selectionBox.transform.position = new Vector3(c.x + 0.5f, c.y + 0.5f, c.z + 0.5f);
            float pulse = 1.08f + Mathf.Sin(Time.time * 5f) * 0.03f;
            _selectionBox.transform.localScale = Vector3.one * pulse;
        }

        // ───────────── Vista previa ─────────────

        /// <summary>Hacia dónde mira el personaje, en cuartos de vuelta (0 = +Z, 1 = +X, 2 = -Z, 3 = -X).</summary>
        private int FacingQuarter()
        {
            Vector3 f = transform.forward;
            float angle = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; // 0° = +Z
            return Mathf.RoundToInt((angle + 360f) / 90f) % 4;
        }

        /// <summary>Caja de vista previa con la forma del bloque (un rail es una caja baja).</summary>
        private void ShowPreview(Vector3Int cell, Color color, float scale, IBlockShape shape = null)
        {
            if (shape == null)
            {
                var existing = _ctx.World.GetBlock(cell);
                shape = existing != null ? existing.Shape : CubeShape.Instance;
            }
            HideGhost();
            _preview.SetActive(true);
            _preview.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f) + shape.PreviewOffset;
            _preview.transform.localScale = shape.PreviewSize * scale;
            MaterialFactory.SetColor(_previewMaterial, color);
        }

        /// <summary>Muestra el bloque semitransparente, girado como quedará al colocarlo.</summary>
        private void ShowGhost(Vector3Int cell, BlockType type, Color color)
        {
            if (_preview != null) _preview.SetActive(false);

            // Rail: ¿quedará recto o en curva con los rails de al lado?
            int rotation = FacingQuarter();
            int variant = 0;
            if (type.Shape is IConnectingShape connecting)
                variant = connecting.ResolveVariant(_ctx.World, cell, rotation, out rotation);

            string key = type.Id + ":" + variant;
            if (!_ghosts.TryGetValue(key, out var ghost))
            {
                ghost = type.Shape is IConnectingShape c ? c.BuildVariant(variant, null, type.Color) : type.Shape.Build(null, type.Color);
                ghost.name = "Ghost " + type.Id;
                foreach (var r in ghost.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial = _ghostMaterial;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                _ghosts[key] = ghost;
            }
            if (_activeGhost != null && _activeGhost != ghost) _activeGhost.SetActive(false);
            _activeGhost = ghost;

            MaterialFactory.SetColor(_ghostMaterial, color);
            ghost.SetActive(true);
            // Un pelín levantado y más grande para que no se mezcle con el suelo
            ghost.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.52f, cell.z + 0.5f);
            ghost.transform.rotation = Quaternion.Euler(0f, rotation * 90f, 0f);
            ghost.transform.localScale = Vector3.one * 1.04f;
        }

        private void HideGhost()
        {
            if (_activeGhost != null) _activeGhost.SetActive(false);
            _activeGhost = null;
        }

        private void HidePreview()
        {
            HideGhost();
            if (_preview != null) _preview.SetActive(false);
        }
    }
}
