using System;
using CubeWorld.Items;
using CubeWorld.Voxels;
using UnityEngine;

namespace CubeWorld.Core
{
    /// <summary>Datos de un cubo recién colocado.</summary>
    public struct PlacementInfo
    {
        public Vector3Int Cell;
        public BlockType Type;
        public ItemSource Source;
    }

    /// <summary>Resultado de destruir un cubo (y los que se cayeron con él).</summary>
    public struct DestructionInfo
    {
        public int Destroyed; // total de cubos que han desaparecido
        public int Stored;    // los que han entrado en el inventario
        public int Lost;      // los que no cabían (se pierden)
        public int Coins;     // monedas ganadas
    }

    /// <summary>
    /// "Tablón de anuncios" del juego. Un sistema avisa ("se ha colocado un cubo") y
    /// cualquier otro sistema puede escuchar sin que se conozcan entre sí.
    /// Así, por ejemplo, la fuente o un futuro sistema de aldeanos/logros pueden reaccionar
    /// a los cubos colocados sin tocar el código del jugador.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<PlacementInfo> CubePlaced;
        public static event Action<DestructionInfo> CubesDestroyed;
        public static event Action<Vector3Int, string> CubePainted;
        public static event Action<string> Notification;
        public static event Action GameSaved;

        public static void RaiseCubePlaced(PlacementInfo info) => CubePlaced?.Invoke(info);
        public static void RaiseCubesDestroyed(DestructionInfo info) => CubesDestroyed?.Invoke(info);
        public static void RaiseCubePainted(Vector3Int cell, string colorId) => CubePainted?.Invoke(cell, colorId);
        public static void Notify(string message) => Notification?.Invoke(message);
        public static void RaiseGameSaved() => GameSaved?.Invoke();

        // Limpia los suscriptores cada vez que se pulsa Play (por si Unity no recarga el código).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CubePlaced = null;
            CubesDestroyed = null;
            CubePainted = null;
            Notification = null;
            GameSaved = null;
        }
    }
}
