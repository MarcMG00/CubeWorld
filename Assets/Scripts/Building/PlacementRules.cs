using System.Collections.Generic;
using CubeWorld.Core;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Building
{
    /// <summary>Zona del mapa donde no se puede construir (alrededor de la fuente, el tótem...).</summary>
    public interface IReservedArea
    {
        bool Contains(Vector3Int cell);
    }

    public class InsideWorldRule : IPlacementRule
    {
        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type) =>
            ctx.World.InBounds(cell) ? PlacementError.None : PlacementError.OutOfBounds;
    }

    public class EmptyCellRule : IPlacementRule
    {
        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type) =>
            ctx.World.HasBlock(cell) ? PlacementError.Occupied : PlacementError.None;
    }

    /// <summary>Nada de cubos flotantes: siempre pegado a la plataforma o a otro cubo (los rails, encima de algo).</summary>
    public class AttachedRule : IPlacementRule
    {
        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type) =>
            ctx.World.IsAttached(cell, type) ? PlacementError.None : PlacementError.Floating;
    }

    public class ReservedAreaRule : IPlacementRule
    {
        private readonly List<IReservedArea> _areas;

        public ReservedAreaRule(params IReservedArea[] areas)
        {
            _areas = new List<IReservedArea>(areas);
        }

        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type)
        {
            foreach (var area in _areas)
                if (area != null && area.Contains(cell)) return PlacementError.Reserved;
            return PlacementError.None;
        }
    }

    /// <summary>Radio de 5 cubos desde los pies del personaje.</summary>
    public class ReachRule : IPlacementRule
    {
        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type) =>
            ctx.Player.IsWithinReach(cell) ? PlacementError.None : PlacementError.OutOfReach;
    }

    /// <summary>No se puede poner un cubo dentro del cuerpo del personaje (un rail, sí: se pisa).</summary>
    public class PlayerOverlapRule : IPlacementRule
    {
        public PlacementError Check(GameContext ctx, Vector3Int cell, BlockType type) =>
            type.IsSolid && ctx.Player.OverlapsCell(cell) ? PlacementError.BlocksPlayer : PlacementError.None;
    }
}
