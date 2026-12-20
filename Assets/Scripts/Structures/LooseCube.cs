using CubeWorld.Core;
using CubeWorld.Items;
using CubeWorld.Rendering;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Objeto suelto en el suelo (lo que tira la fuente: cubo, rail...). Se puede atravesar.
    /// Se coge con clic o con E.
    /// </summary>
    public class LooseCube : MonoBehaviour, IInteractable
    {
        private const float FallDuration = 0.55f;
        private const float Size = 0.7f;

        private Fountain _owner;
        private Vector3 _from, _to;
        private float _time;
        private Transform _visual;

        public BlockType Type { get; private set; }
        public string Prompt => "Coger " + Type.DisplayName.ToLowerInvariant();
        public Vector3 Position => transform.position;

        public static LooseCube Create(BlockType type, Fountain owner, Vector3 from, Vector3 to)
        {
            var go = new GameObject("LooseCube");
            var cube = go.AddComponent<LooseCube>();
            cube.Type = type;
            cube._owner = owner;
            cube._from = from;
            cube._to = to + Vector3.up * (Size / 2f);
            go.transform.position = from;

            // Visual con la forma de su tipo (cubo, rail...), centrado en el objeto
            var visual = type.Shape.Build(go.transform, type.Color);
            visual.transform.localScale = Vector3.one * Size;
            visual.transform.localPosition = -type.Shape.PreviewOffset * Size;
            cube._visual = visual.transform;

            // Collider SOLO para que el ratón lo detecte (el personaje no usa física, lo atraviesa).
            var col = go.AddComponent<BoxCollider>();
            col.size = Vector3.one * (Size + 0.2f);
            col.isTrigger = true;
            return cube;
        }

        private void OnEnable() => Interactables.All.Add(this);
        private void OnDisable() => Interactables.All.Remove(this);

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time < FallDuration)
            {
                // Pequeño arco: sale de lo alto de la fuente y cae al suelo.
                float k = _time / FallDuration;
                var p = Vector3.Lerp(_from, _to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 1.2f;
                transform.position = p;
                _visual.localRotation = Quaternion.Euler(0f, k * 360f, k * 180f);
            }
            else
            {
                transform.position = _to + Vector3.up * (0.08f + Mathf.Sin(_time * 3f) * 0.06f);
                _visual.localRotation = Quaternion.Euler(0f, _time * 40f, 0f);
            }
        }

        public bool CanInteract(GameContext ctx) => true;

        public void Interact(GameContext ctx)
        {
            // Objetos (rails...): directos al inventario, y la fuente suelta el siguiente.
            if (Type.StoresOnPickup)
            {
                if (ctx.Inventory.Add(Type, 1) != 1) { GameEvents.Notify("El inventario está lleno"); return; }
                GameEvents.Notify($"+1 {Type.DisplayName} al inventario");
                _owner.NotifyTaken(this);
                _owner.SpawnNextSoon();
                Destroy(gameObject);
                return;
            }

            if (!ctx.Hand.IsEmpty)
            {
                GameEvents.Notify("Ya tienes un cubo en la mano");
                return;
            }
            ctx.Hand.Hold(Type, ItemSource.Fountain);
            _owner.NotifyTaken(this);
            Destroy(gameObject);
        }
    }
}
