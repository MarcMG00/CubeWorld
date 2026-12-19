using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Círculo azul semitransparente bajo el personaje: indica el radio de 5 cubos
    /// donde puede poner o destruir cubos. Sigue al personaje a la altura de sus pies.
    /// </summary>
    public class ReachZone : MonoBehaviour
    {
        private GameContext _ctx;

        public void Init(GameContext ctx)
        {
            _ctx = ctx;
            float diameter = ctx.Config.reachRadius * 2f;
            var disc = PrimitiveFactory.MeshObject("Disc", PrimitiveFactory.CylinderMesh,
                MaterialFactory.Transparent(ctx.Config.reachZoneColor), transform,
                Vector3.zero, new Vector3(diameter, 0.005f, diameter), castShadows: false);
            disc.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        private void LateUpdate()
        {
            if (_ctx?.Player == null) return;
            var p = _ctx.Player.transform.position;
            transform.position = new Vector3(p.x, _ctx.Player.ReachBaseY + 0.02f, p.z);
        }
    }
}
