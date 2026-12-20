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

        /// <summary>
        /// Traduce el id de un color pintado a su color real (lo conecta GameRoot con el catálogo).
        /// Devuelve false si no lo conoce.
        /// </summary>
        public delegate bool PaintResolver(string colorId, out Color color);
        public PaintResolver ResolvePaint { get; set; }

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
            world.BlockPainted += OnBlockPainted;
        }

        private void OnDestroy()
        {
            if (_world == null) return;
            _world.BlockAdded -= OnBlockAdded;
            _world.BlockRemoved -= OnBlockRemoved;
            _world.BlockPainted -= OnBlockPainted;
        }

        private void OnBlockAdded(Vector3Int cell, BlockType type)
        {
            var go = PrimitiveFactory.Cube($"{type.Id} {cell}", _root,
                new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f), Vector3.one, ColorOf(cell, type));
            _visuals[cell] = go;
            if (AnimateChanges) ScaleTween.Pop(go);
        }

        private Color ColorOf(Vector3Int cell, BlockType type)
        {
            string paint = _world.GetPaint(cell);
            if (paint != null && ResolvePaint != null && ResolvePaint(paint, out var painted)) return painted;
            return type.Color;
        }

        private void OnBlockPainted(Vector3Int cell, string colorId)
        {
            if (!_visuals.TryGetValue(cell, out var go)) return;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Opaque(ColorOf(cell, _world.GetBlock(cell)));
            if (AnimateChanges) ScaleTween.Pop(go, 0.15f);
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
