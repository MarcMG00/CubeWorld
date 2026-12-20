using CubeWorld.Building;
using CubeWorld.Characters;
using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Tienda: un puestecito con toldo de rayas y un tendero dentro, a la izquierda de la fuente
    /// (mirando desde la fuente hacia la plataforma).
    ///  - Es SÓLIDA: el personaje no la atraviesa (ISolidObstacle).
    ///  - Se abre solo con la tecla E, estando a 1 cubo o menos de ella (ICustomInteractRange).
    ///  - No se puede construir encima ni pegado a ella (IReservedArea).
    /// </summary>
    public class Shop : MonoBehaviour, IInteractable, ICustomInteractRange, ISolidObstacle, IReservedArea
    {
        private const int Size = 3;   // ocupa 3x3 cubos (un "cuadrado")
        private const int Margin = 1; // y 1 cubo libre alrededor para poder acercarse
        private const int Height = 4;
        private const float Reach = 1f; // a cuántos cubos de su borde se puede abrir con E

        private Transform _keeper;
        private CharacterModel _keeperModel;

        /// <summary>Esquina (x mínima, z mínima) del puesto.</summary>
        public Vector3Int Corner { get; private set; }
        public string Prompt => "Abrir tienda";
        public Vector3 Position => transform.position + new Vector3(Size - 0.5f, 1f, Size / 2f);

        public void Init(GameContext ctx, Vector3Int corner)
        {
            Corner = corner;
            transform.position = new Vector3(corner.x, 0f, corner.z);

            var wood = new Color(0.55f, 0.36f, 0.20f);
            var woodLight = new Color(0.72f, 0.52f, 0.32f);
            var woodDark = new Color(0.38f, 0.24f, 0.13f);

            // Pared del fondo, mostrador delante (mirando hacia +X = hacia la plataforma) y postes
            PrimitiveFactory.Cube("BackWall", transform, new Vector3(0.12f, 1.3f, 1.5f), new Vector3(0.24f, 2.6f, 3f), woodDark);
            PrimitiveFactory.Cube("Counter", transform, new Vector3(2.5f, 0.5f, 1.5f), new Vector3(0.8f, 1f, 3f), wood);
            PrimitiveFactory.Cube("CounterTop", transform, new Vector3(2.5f, 1.05f, 1.5f), new Vector3(1f, 0.12f, 3.15f), woodLight);
            foreach (var p in new[] { new Vector2(0.15f, 0.15f), new Vector2(0.15f, 2.85f), new Vector2(2.85f, 0.15f), new Vector2(2.85f, 2.85f) })
                PrimitiveFactory.Cube("Post", transform, new Vector3(p.x, 1.35f, p.y), new Vector3(0.18f, 2.7f, 0.18f), woodDark);

            // Toldo de rayas rojas y blancas, un poco inclinado hacia delante
            var roof = new GameObject("Awning").transform;
            roof.SetParent(transform, false);
            roof.localPosition = new Vector3(1.6f, 2.85f, 1.5f);
            roof.localRotation = Quaternion.Euler(0f, 0f, -10f);
            for (int i = 0; i < 6; i++)
            {
                var stripe = (i % 2 == 0) ? new Color(0.88f, 0.2f, 0.2f) : new Color(0.97f, 0.97f, 0.95f);
                PrimitiveFactory.Cube("Stripe", roof, new Vector3(0f, 0f, -1.25f + i * 0.5f), new Vector3(3.6f, 0.14f, 0.52f), stripe);
            }

            // Cartel con los tres colores primarios
            PrimitiveFactory.Cube("Sign", transform, new Vector3(2.95f, 3.35f, 1.5f), new Vector3(0.1f, 0.55f, 1.9f), woodLight);
            var signColors = new[] { new Color(0.9f, 0.15f, 0.15f), new Color(0.98f, 0.85f, 0.1f), new Color(0.15f, 0.35f, 0.9f) };
            for (int i = 0; i < 3; i++)
                PrimitiveFactory.Cube("SignColor", transform, new Vector3(3.01f, 3.35f, 1.0f + i * 0.5f), new Vector3(0.04f, 0.32f, 0.32f), signColors[i], false);

            // Tendero: muñeco de cubos con delantal verde, detrás del mostrador mirando a la plataforma
            _keeper = new GameObject("Shopkeeper").transform;
            _keeper.SetParent(transform, false);
            _keeper.localPosition = new Vector3(1.4f, 0f, 1.5f);
            _keeper.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _keeperModel = CharacterModel.Build(_keeper, new CharacterModel.Palette
            {
                Body = new Color(0.25f, 0.62f, 0.38f),
                Legs = new Color(0.22f, 0.24f, 0.32f),
                Head = new Color(0.93f, 0.76f, 0.6f),
                Arms = new Color(0.93f, 0.76f, 0.6f),
            });

            // Sin collider: el ratón no interactúa con la tienda (solo la tecla E).
        }

        private void OnEnable() => Interactables.All.Add(this);
        private void OnDisable() => Interactables.All.Remove(this);

        private void Update()
        {
            if (_keeperModel == null) return;
            // El tendero se balancea un poco y saluda de vez en cuando
            float t = Time.time;
            _keeperModel.Root.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 1.6f)) * 0.04f, 0f);
            bool waving = Mathf.Repeat(t, 6f) < 1.2f;
            float arm = waving ? -150f + Mathf.Sin(t * 12f) * 25f : 0f;
            _keeperModel.ArmR.localRotation = Quaternion.Euler(arm, 0f, 0f);
        }

        /// <summary>Las celdas del puesto (3x3, hasta el toldo) son sólidas para el personaje.</summary>
        public bool IsSolid(Vector3Int cell) =>
            cell.x >= Corner.x && cell.x < Corner.x + Size &&
            cell.z >= Corner.z && cell.z < Corner.z + Size &&
            cell.y < Height;

        // Distancia desde los pies del personaje hasta el borde del puesto (no hasta su centro).
        // Se suma medio ancho del personaje: "a 1 cubo" se mide desde su cuerpo.
        public float InteractRange => Reach + PlayerControllerHalfWidth;
        private const float PlayerControllerHalfWidth = 0.3f;

        public float DistanceFrom(Vector3 point)
        {
            float dx = Mathf.Max(Corner.x - point.x, 0f, point.x - (Corner.x + Size));
            float dz = Mathf.Max(Corner.z - point.z, 0f, point.z - (Corner.z + Size));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public bool Contains(Vector3Int cell) =>
            cell.x >= Corner.x - Margin && cell.x < Corner.x + Size + Margin &&
            cell.z >= Corner.z - Margin && cell.z < Corner.z + Size + Margin &&
            cell.y < Height;

        public bool CanInteract(GameContext ctx) => true;

        public void Interact(GameContext ctx) => ctx.Hud.OpenShop();
    }
}
