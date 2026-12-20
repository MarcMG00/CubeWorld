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
        // Bloques que se ven semitransparentes porque tapan al personaje (OcclusionFader)
        private readonly HashSet<Vector3Int> _faded = new HashSet<Vector3Int>();
        private readonly List<Vector3Int> _tmp = new List<Vector3Int>();
        private float _fadeAlpha = 0.25f;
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
            if (_faded.Contains(cell)) ApplyFade(go, true);
            return go;
        }

        // ───────────── Transparencia de lo que tapa al personaje ─────────────

        public bool IsFaded(Vector3Int cell) => _faded.Contains(cell);

        /// <summary>Deja semitransparentes exactamente estas celdas (y vuelve opacas las demás).</summary>
        public void SetFadedCells(HashSet<Vector3Int> cells, float alpha)
        {
            _fadeAlpha = alpha;
            _tmp.Clear();
            foreach (var c in _faded) if (!cells.Contains(c)) _tmp.Add(c);
            foreach (var c in _tmp)
            {
                _faded.Remove(c);
                if (_visuals.TryGetValue(c, out var go)) ApplyFade(go, false);
            }
            foreach (var c in cells)
            {
                if (!_faded.Add(c)) continue;
                if (_visuals.TryGetValue(c, out var go)) ApplyFade(go, true);
            }
        }

        private class FadeData
        {
            public MeshRenderer[] Renderers;
            public Material[] Originals;
        }

        // Materiales originales de cada visual atenuado (para restaurarlos)
        private readonly Dictionary<GameObject, FadeData> _fadeData = new Dictionary<GameObject, FadeData>();

        /// <summary>Cambia los materiales de un visual por su versión transparente (o los restaura).</summary>
        private void ApplyFade(GameObject go, bool faded)
        {
            if (faded)
            {
                if (_fadeData.ContainsKey(go)) return; // ya está atenuado
                var data = new FadeData { Renderers = go.GetComponentsInChildren<MeshRenderer>() };
                data.Originals = new Material[data.Renderers.Length];
                for (int i = 0; i < data.Renderers.Length; i++)
                {
                    var r = data.Renderers[i];
                    data.Originals[i] = r.sharedMaterial;
                    var color = r.sharedMaterial != null ? r.sharedMaterial.color : Color.white;
                    color.a = _fadeAlpha;
                    r.sharedMaterial = MaterialFactory.TransparentShared(color);
                }
                _fadeData[go] = data;
            }
            else
            {
                if (!_fadeData.TryGetValue(go, out var data)) return;
                for (int i = 0; i < data.Renderers.Length; i++)
                    if (data.Renderers[i] != null) data.Renderers[i].sharedMaterial = data.Originals[i];
                _fadeData.Remove(go);
            }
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
                _fadeData.Remove(old);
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
            bool faded = _fadeData.Remove(go); // se vuelve a atenuar después con el color nuevo
            type.Shape.ApplyColor(go, ColorOf(cell, type));
            if (faded) ApplyFade(go, true);
            if (AnimateChanges) ScaleTween.Pop(go, 0.15f);
        }

        private void OnBlockRemoved(Vector3Int cell, BlockType type)
        {
            if (!_visuals.TryGetValue(cell, out var go)) return;
            _visuals.Remove(cell);
            _faded.Remove(cell);
            _fadeData.Remove(go);
            if (AnimateChanges) ScaleTween.ShrinkAndDestroy(go);
            else Destroy(go);
            RefreshConnectingNeighbours(cell);
        }
    }
}
