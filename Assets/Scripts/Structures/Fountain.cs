using CubeWorld.Building;
using CubeWorld.Core;
using CubeWorld.Items;
using UnityEngine;

namespace CubeWorld.Structures
{
    /// <summary>
    /// La fuente roja: torre de 5x1 cubos en el centro del lado izquierdo.
    /// Saca UN objeto (sorteado con FountainLootTable: cubo, rail...) y lo deja en el suelo. Solo saca el siguiente cuando el jugador
    /// ha cogido ese cubo Y lo ha colocado.
    /// Además reserva un radio de 2 cubos a su alrededor donde no se puede construir.
    /// </summary>
    public class Fountain : MonoBehaviour, IReservedArea
    {
        private GameContext _ctx;
        private FountainLootTable _loot;
        private LooseCube _current;
        private float _spawnTimer = -1f;

        public Vector3Int BaseCell { get; private set; }

        /// <summary>Punto del suelo donde cae el cubo (dentro de la zona reservada).</summary>
        public Vector3 DropPoint => new Vector3(BaseCell.x + 2.5f, 0f, BaseCell.z + 0.5f);

        public void Init(GameContext ctx, Vector3Int baseCell, FountainLootTable loot)
        {
            _ctx = ctx;
            _loot = loot;
            BaseCell = baseCell;

            // La torre forma parte del mundo (es sólida y no se puede destruir).
            for (int y = 0; y < ctx.Config.fountainHeight; y++)
                ctx.World.SetBlock(baseCell + Vector3Int.up * y, ctx.Blocks.Fountain);

            GameEvents.CubePlaced += OnCubePlaced;
        }

        private void OnDestroy()
        {
            GameEvents.CubePlaced -= OnCubePlaced;
        }

        public bool Contains(Vector3Int cell)
        {
            int r = _ctx.Config.fountainExclusionRadius;
            return Mathf.Abs(cell.x - BaseCell.x) <= r && Mathf.Abs(cell.z - BaseCell.z) <= r;
        }

        /// <summary>Saca un cubo si no hay ya uno esperando ni en la mano.</summary>
        public void SpawnCube()
        {
            if (_current != null) return;
            if (!_ctx.Hand.IsEmpty && _ctx.Hand.Source == ItemSource.Fountain) return;

            // Sorteo: cada objeto tiene su probabilidad; algunos exigen una zona desbloqueada.
            var type = _loot.Roll(_ctx.Progression.Zones.IsUnlocked);
            if (type == null) return;

            var top = new Vector3(BaseCell.x + 0.5f, _ctx.Config.fountainHeight + 0.3f, BaseCell.z + 0.5f);
            _current = LooseCube.Create(type, this, top, DropPoint);
        }

        internal void NotifyTaken(LooseCube cube)
        {
            if (cube == _current) _current = null;
        }

        /// <summary>Saca el siguiente objeto en un momento (cuando el anterior fue directo al inventario).</summary>
        internal void SpawnNextSoon() => _spawnTimer = 0.35f;

        private void OnCubePlaced(PlacementInfo info)
        {
            if (info.Source == ItemSource.Fountain) _spawnTimer = 0.35f;
        }

        private void Update()
        {
            if (_spawnTimer < 0f) return;
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer < 0f) SpawnCube();
        }
    }
}
