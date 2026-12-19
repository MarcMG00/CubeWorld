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
    ///  - Sin cubo: clic sobre un cubo de tu radio → menú "Destruir cubo".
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
        }

        private void Update()
        {
            if (_ctx == null) return;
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
            bool hasVoxel = VoxelRaycaster.Raycast(_ctx.World, ray, MaxRayDistance, out VoxelHit hit);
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
            ShowPreview(target, ok ? _ctx.Config.previewValidColor : _ctx.Config.previewInvalidColor, 1f);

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
            if (!_ctx.World.SetBlock(cell, type)) return;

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

            ShowPreview(hit.Cell, _ctx.Config.destroyHighlightColor, 1.06f);
            if (!click) return false;

            Vector3Int cell = hit.Cell;
            _pendingDestroy = cell;
            _ctx.Hud.OpenContextMenu(InputAdapter.MousePosition, new[]
            {
                new ContextMenuOption("Destruir cubo", () => DestroyCube(cell)),
                new ContextMenuOption("Cancelar", null),
            }, onClosed: () => _pendingDestroy = null);
            return true;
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

        // ───────────── Vista previa ─────────────

        private void ShowPreview(Vector3Int cell, Color color, float scale)
        {
            _preview.SetActive(true);
            _preview.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
            _preview.transform.localScale = Vector3.one * scale;
            MaterialFactory.SetColor(_previewMaterial, color);
        }

        private void HidePreview()
        {
            if (_preview != null) _preview.SetActive(false);
        }
    }
}
