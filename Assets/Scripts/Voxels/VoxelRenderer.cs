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
            var go = CreateVisual(cell, type);
            _visuals[cell] = go;
            if (AnimateChanges) ScaleTween.Pop(go);
            RefreshConnectingNeighbours(cell);
        }

        /// <summary>Crea el visual de un bloque. Cada tipo sabe dibujarse (cubo, rail...): ver BlockShapes.cs</summary>
        private GameObject CreateVisual(Vector3Int cell, BlockType type)
        {
            GameObject go;
            int rotation = _world.GetRotation(cell);
            if (type.Shape is IConnectingShape connecting)
            {
                // Formas que dependen de sus vecinos (rail recto o curva)
                int variant = connecting.ResolveVariant(_world, cell, rotation, out rotation);
                go = connecting.BuildVariant(variant, _root, ColorOf(cell, type));
            }
            else
            {
                go = type.Shape.Build(_root, ColorOf(cell, type));
            }
            go.name = $"{type.Id} {cell}";
            go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
            go.transform.rotation = Quaternion.Euler(0f, rotation * 90f, 0f);
            return go;
        }

        private static readonly Vector3Int[] Horizontal =
        {
            new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 0), new Vector3Int(0, 0, -1), new Vector3Int(-1, 0, 0),
        };

        /// <summary>Vuelve a dibujar los vecinos que dependen de sus vecinos (rails), por si ahora son curva o recto.</summary>
        private void RefreshConnectingNeighbours(Vector3Int cell)
        {
            foreach (var d in Horizontal)
            {
                var n = cell + d;
                var type = _world.GetBlock(n);
                if (type == null || !(type.Shape is IConnectingShape)) continue;
                if (!_visuals.TryGetValue(n, out var old)) continue;
                Destroy(old);
                _visuals[n] = CreateVisual(n, type);
            }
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
            var type = _world.GetBlock(cell);
            type.Shape.ApplyColor(go, ColorOf(cell, type));
            if (AnimateChanges) ScaleTween.Pop(go, 0.15f);
        }

        private void OnBlockRemoved(Vector3Int cell, BlockType type)
        {
            if (!_visuals.TryGetValue(cell, out var go)) return;
            _visuals.Remove(cell);
            if (AnimateChanges) ScaleTween.ShrinkAndDestroy(go);
            else Destroy(go);
            RefreshConnectingNeighbours(cell);
        }
    }
}
