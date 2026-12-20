using System.Collections.Generic;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// Cualquier OBJETO con el que se puede interactuar (clic o tecla E): el cubo suelto de la fuente,
    /// el tótem... En el futuro: aldeanos (diálogos), tienda, cofres...
    /// Los objetos se pueden atravesar (salvo los que implementan ISolidObstacle, como la tienda);
    /// los cubos construidos no.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Texto de ayuda, p. ej. "Guardar partida".</summary>
        string Prompt { get; }
        Vector3 Position { get; }
        bool CanInteract(GameContext ctx);
        void Interact(GameContext ctx);
    }

    /// <summary>
    /// Opcional: un interactuable con su propia forma de medir la distancia y su propio alcance
    /// para la tecla E (p. ej. la tienda: a 1 cubo de su borde, no de su centro).
    /// </summary>
    public interface ICustomInteractRange
    {
        float InteractRange { get; }
        /// <summary>Distancia desde un punto (los pies del personaje) hasta el objeto.</summary>
        float DistanceFrom(Vector3 point);
    }

    /// <summary>Un objeto que el personaje NO puede atravesar (ocupa celdas como si fueran cubos).</summary>
    public interface ISolidObstacle
    {
        bool IsSolid(Vector3Int cell);
    }

    /// <summary>Lista de interactuables activos (para buscar el más cercano con la tecla E).</summary>
    public static class Interactables
    {
        public static readonly List<IInteractable> All = new List<IInteractable>();

        public static IInteractable FindNearest(Vector3 position, float maxDistance)
        {
            IInteractable best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var item in All)
            {
                float distance, range;
                if (item is ICustomInteractRange custom)
                {
                    distance = custom.DistanceFrom(position);
                    range = custom.InteractRange;
                }
                else
                {
                    var delta = item.Position - position;
                    delta.y *= 0.5f; // la altura cuenta menos
                    distance = delta.magnitude;
                    range = maxDistance;
                }
                if (distance <= range && distance < bestDistance) { bestDistance = distance; best = item; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();
    }
}
