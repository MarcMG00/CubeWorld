using CubeWorld.Building;
using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Tótem de guardado, al lado de la fuente. Es la ÚNICA forma de guardar la partida:
    /// si no lo usas, al cerrar se pierde lo construido desde el último guardado.
    /// </summary>
    public class SaveTotem : MonoBehaviour, IInteractable, IReservedArea
    {
        private const int Height = 3;
        private Transform _gem;

        public Vector3Int BaseCell { get; private set; }
        public string Prompt => "Guardar partida";
        public Vector3 Position => transform.position + Vector3.up;

        public void Init(GameContext ctx, Vector3Int baseCell)
        {
            BaseCell = baseCell;
            transform.position = new Vector3(baseCell.x + 0.5f, 0f, baseCell.z + 0.5f);

            var wood = new Color(0.36f, 0.24f, 0.16f);
            PrimitiveFactory.Cube("Base", transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.3f, 0.9f), wood);
            PrimitiveFactory.Cube("Pole", transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.45f, 1.2f, 0.45f), wood);
            PrimitiveFactory.Cube("Head", transform, new Vector3(0f, 1.7f, 0f), new Vector3(0.75f, 0.5f, 0.75f), ctx.Config.totemColor);
            _gem = PrimitiveFactory.Cube("Gem", transform, new Vector3(0f, 2.35f, 0f), Vector3.one * 0.35f,
                new Color(0.35f, 0.95f, 0.65f)).transform;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.25f, 0f);
            col.size = new Vector3(1f, 2.5f, 1f);
            col.isTrigger = true;
        }

        private void OnEnable() => Interactables.All.Add(this);
        private void OnDisable() => Interactables.All.Remove(this);

        private void Update()
        {
            if (_gem == null) return;
            _gem.localRotation = Quaternion.Euler(45f, Time.time * 60f, 45f);
            _gem.localPosition = new Vector3(0f, 2.35f + Mathf.Sin(Time.time * 2f) * 0.08f, 0f);
        }

        public bool Contains(Vector3Int cell) => cell.x == BaseCell.x && cell.z == BaseCell.z && cell.y < Height;

        public bool CanInteract(GameContext ctx) => true;

        public void Interact(GameContext ctx)
        {
            if (ctx.SaveSystem.Save(ctx))
            {
                GameEvents.Notify("Partida guardada");
                GameEvents.RaiseGameSaved();
            }
            else
            {
                GameEvents.Notify("No se ha podido guardar (mira la consola)");
            }
        }
    }
}
