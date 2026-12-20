using System.Collections.Generic;
using CubeWorld.Core;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Building
{
    public enum PlacementError
    {
        None,
        OutOfBounds,
        Occupied,
        Floating,
        Reserved,
        OutOfReach,
        BlocksPlayer,
    }

    /// <summary>Una regla de construcción. Devuelve None si se cumple.</summary>
    public interface IPlacementRule
    {
        PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type);
    }

    /// <summary>
    /// Comprueba si se puede poner un cubo en una celda pasando por una lista de reglas.
    /// Para una regla nueva (p. ej. "no construir en terreno de otro jugador" en el online)
    /// se crea una clase IPlacementRule y se añade en GameRoot. Nada más.
    /// </summary>
    public class PlacementValidator
    {
        private readonly GameContext _ctx;
        private readonly List<IPlacementRule> _rules = new List<IPlacementRule>();

        public PlacementValidator(GameContext ctx) { _ctx = ctx; }

        public PlacementValidator AddRule(IPlacementRule rule)
        {
            _rules.Add(rule);
            return this;
        }

        public PlacementError Validate(Vector3Int cell, BlockType type)
        {
            foreach (var rule in _rules)
            {
                var error = rule.Check(_ctx, cell, type);
                if (error != PlacementError.None) return error;
            }
            return PlacementError.None;
        }

        public static string Describe(PlacementError error)
        {
            switch (error)
            {
                case PlacementError.OutOfBounds: return "Fuera de la plataforma";
                case PlacementError.Occupied: return "Ahí ya hay un cubo";
                case PlacementError.Floating: return "Tiene que ir pegado a un cubo (un rail, encima del suelo o de un cubo)";
                case PlacementError.Reserved: return "No puedes construir tan cerca de la fuente o del tótem";
                case PlacementError.OutOfReach: return "Demasiado lejos: acércate (radio de 5 cubos)";
                case PlacementError.BlocksPlayer: return "No puedes poner un cubo donde estás tú";
                default: return "";
            }
        }
    }
}
