using System.Collections.Generic;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Cualquier OBJETO con el que se puede interactuar (clic o tecla E): el cubo suelto de la fuente,
    /// el tótem... En el futuro: aldeanos (diálogos), tienda, cofres...
    /// Los objetos se pueden atravesar; los cubos construidos no.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Texto de ayuda, p. ej. "Guardar partida".</summary>
        string Prompt { get; }
        Vector3 Position { get; }
        bool CanInteract(GameContext ctx);
        void Interact(GameContext ctx);
    }

    /// <summary>Lista de interactuables activos (para buscar el más cercano con la tecla E).</summary>
    public static class Interactables
    {
        public static readonly List<IInteractable> All = new List<IInteractable>();

        public static IInteractable FindNearest(Vector3 position, float maxDistance)
        {
            IInteractable best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (var item in All)
            {
                var delta = item.Position - position;
                delta.y *= 0.5f; // la altura cuenta menos
                float sqr = delta.sqrMagnitude;
                if (sqr <= bestSqr) { bestSqr = sqr; best = item; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();
    }
}
