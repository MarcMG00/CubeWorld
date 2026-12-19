using System.Collections.Generic;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Dibuja el VoxelWorld: escucha "cubo añadido/quitado" y crea/destruye su objeto visual.
    ///
    /// Versión simple: un GameObject por cubo (suficiente para miles de cubos).
    /// Si algún día hay cientos de miles, se cambia SOLO esta clase por un sistema de
    /// "chunks" que junte muchos cubos en una malla, sin tocar el resto del juego.
    /// </summary>
    public class VoxelRenderer : MonoBehaviour
    {
        private readonly Dictionary<Vector3Int, GameObject> _visuals = new Dictionary<Vector3Int, GameObject>();
        private VoxelWorld _world;
        private Transform _root;

        /// <summary>Animar al poner/quitar (se desactiva al cargar partida).</summary>
        public bool AnimateChanges { get; set; } = true;

        public void Init(VoxelWorld world)
        {
            _world = world;
            _root = new GameObject("Blocks").transform;
            _root.SetParent(transform, false);

            foreach (var pair in world.AllBlocks) OnBlockAdded(pair.Key, pair.Value);
            world.BlockAdded += OnBlockAdded;
            world.BlockRemoved += OnBlockRemoved;
        }

        private void OnDestroy()
        {
            if (_world == null) return;
            _world.BlockAdded -= OnBlockAdded;
            _world.BlockRemoved -= OnBlockRemoved;
        }

        private void OnBlockAdded(Vector3Int cell, BlockType type)
        {
            var go = PrimitiveFactory.Cube($"{type.Id} {cell}", _root,
                new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f), Vector3.one, type.Color);
            _visuals[cell] = go;
            if (AnimateChanges) ScaleTween.Pop(go);
        }

        private void OnBlockRemoved(Vector3Int cell, BlockType type)
        {
            if (!_visuals.TryGetValue(cell, out var go)) return;
            _visuals.Remove(cell);
            if (AnimateChanges) ScaleTween.ShrinkAndDestroy(go);
            else Destroy(go);
        }
    }
}
