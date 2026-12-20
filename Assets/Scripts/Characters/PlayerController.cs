using System;
using CubeWorld.Core;
using CubeWorld.InputHandling;
using CubeWorld.Structures;
using System.Collections.Generic;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Movimiento del personaje sobre la cuadrícula de cubos.
    ///
    /// No usa el motor de física de Unity: comprueba directamente las celdas del VoxelWorld.
    /// Así es preciso y fácil de entender:
    ///  - no atraviesa cubos;
    ///  - sube SOLO escalones de 1 cubo automáticamente;
    ///  - salta con la barra espaciadora;
    ///  - modo "borde" (tecla C, como agacharse en Minecraft): no te deja caer de los cubos;
    ///  - cae desde cualquier altura sin hacerse daño;
    ///  - no sale de la plataforma (sus bordes son como paredes).
    /// La posición del objeto (transform.position) son los PIES del personaje.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public const float HalfWidth = 0.3f;
        public const float Height = 1.75f; // cabe por huecos de 2 cubos
        private const float Epsilon = 0.001f;
        private const float SubStep = 0.05f;

        private GameContext _ctx;
        private float _verticalVelocity;
        private int _lastGroundedY;
        private readonly List<ISolidObstacle> _obstacles = new List<ISolidObstacle>();

        public bool Grounded { get; private set; }

        /// <summary>
        /// Modo borde (tecla C): mientras está activo, el personaje no puede dar un paso que
        /// le deje sin suelo debajo, así que se para en el borde del último cubo.
        /// Se desactiva pulsando C otra vez o saltando. Subir escalones no lo desactiva.
        /// </summary>
        public bool EdgeGuard { get; private set; }

        public event Action<bool> EdgeGuardChanged;

        public void SetEdgeGuard(bool active)
        {
            if (EdgeGuard == active) return;
            EdgeGuard = active;
            EdgeGuardChanged?.Invoke(active);
        }
        /// <summary>Velocidad horizontal (para animar las piernas).</summary>
        public Vector3 Velocity { get; private set; }

        /// <summary>Se dispara al subir un escalón (para suavizarlo visualmente).</summary>
        public event Action<float> SteppedUp;

        /// <summary>Celda en la que están los pies.</summary>
        public Vector3Int FeetCell
        {
            get
            {
                var p = transform.position;
                return new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y + 0.05f), Mathf.FloorToInt(p.z));
            }
        }

        public void Init(GameContext ctx, Vector3 spawnFeetPosition)
        {
            _ctx = ctx;
            Teleport(spawnFeetPosition);
        }

        /// <summary>Añade un objeto que no se puede atravesar (p. ej. la tienda).</summary>
        public void AddObstacle(ISolidObstacle obstacle) => _obstacles.Add(obstacle);

        public void Teleport(Vector3 feetPosition)
        {
            transform.position = feetPosition;
            _verticalVelocity = 0f;
            // Si por lo que sea aparece dentro de cubos, lo subimos hasta que quepa.
            int guard = 0;
            while (Collides(transform.position) && guard++ < 200)
                transform.position += Vector3.up;
            _lastGroundedY = FeetCell.y;
        }

        /// <summary>
        /// Altura desde la que se mide el alcance: la del último suelo pisado.
        /// Así saltar no sirve para llegar más alto (para eso hay que hacer escalones).
        /// </summary>
        public int ReachBaseY => Mathf.Min(FeetCell.y, _lastGroundedY);

        /// <summary>¿Está la celda dentro del radio de alcance (5 cubos)?</summary>
        public bool IsWithinReach(Vector3Int cell)
        {
            var p = transform.position;
            var origin = new Vector3(p.x, ReachBaseY + 0.5f, p.z);
            var target = new Vector3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
            return (target - origin).sqrMagnitude <= _ctx.Config.reachRadius * _ctx.Config.reachRadius + 0.01f;
        }

        /// <summary>¿Ocuparía un cubo en esa celda el mismo espacio que el personaje?</summary>
        public bool OverlapsCell(Vector3Int cell)
        {
            var p = transform.position;
            return p.x + HalfWidth > cell.x + Epsilon && p.x - HalfWidth < cell.x + 1 - Epsilon
                && p.z + HalfWidth > cell.z + Epsilon && p.z - HalfWidth < cell.z + 1 - Epsilon
                && p.y + Height > cell.y + Epsilon && p.y < cell.y + 1 - Epsilon;
        }

        private void Update()
        {
            if (_ctx == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // 1. Dirección según el teclado, relativa a hacia dónde mira la cámara.
            // Mientras se compra en la tienda, el personaje no se mueve ni salta.
            bool frozen = _ctx.Hud != null && _ctx.Hud.ShopOpen;

            if (!frozen && InputAdapter.GetKeyDown(GameKey.EdgeGuard)) SetEdgeGuard(!EdgeGuard);

            Vector2 input = frozen ? Vector2.zero : InputAdapter.Move();
            float yaw = _ctx.CameraRig != null ? _ctx.CameraRig.Yaw : 0f;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 dir = yawRot * new Vector3(input.x, 0f, input.y);
            Velocity = dir * _ctx.Settings.PlayerSpeed; // la velocidad viene del menú de Ajustes

            // 2. Movimiento horizontal (en pasitos pequeños para no atravesar nada).
            Vector3 pos = transform.position;
            MoveHorizontal(ref pos, Velocity * dt);

            // 3. Salto (solo si está en el suelo) y gravedad.
            if (!frozen && Grounded && InputAdapter.GetKeyDown(GameKey.Jump))
            {
                _verticalVelocity = _ctx.Config.jumpSpeed;
                SetEdgeGuard(false); // saltar desactiva el modo borde
            }
            _verticalVelocity = Mathf.Max(_verticalVelocity - _ctx.Config.gravity * dt, -_ctx.Config.maxFallSpeed);
            MoveVertical(ref pos, _verticalVelocity * dt);

            transform.position = pos;
            if (Grounded) _lastGroundedY = FeetCell.y;

            // 4. Girar hacia donde camina.
            if (dir.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 720f * dt);
            }
        }

        private void MoveHorizontal(ref Vector3 pos, Vector3 move)
        {
            int steps = Mathf.CeilToInt(move.magnitude / SubStep);
            if (steps == 0) return;
            Vector3 step = move / steps;
            for (int i = 0; i < steps; i++)
            {
                TryMoveAxis(ref pos, new Vector3(step.x, 0f, 0f));
                TryMoveAxis(ref pos, new Vector3(0f, 0f, step.z));
            }
        }

        private void TryMoveAxis(ref Vector3 pos, Vector3 delta)
        {
            if (delta.sqrMagnitude < 1e-10f) return;
            Vector3 target = pos + delta;
            if (!Collides(target))
            {
                // Modo borde: si este paso nos deja sin nada debajo, no se da.
                if (EdgeGuard && Grounded && !HasGroundBelow(target)) return;
                pos = target;
                return;
            }

            // Hay un cubo delante: ¿podemos subirlo como un escalón?
            if (!Grounded) return;
            Vector3 up = target;
            up.y = Mathf.Floor(pos.y + 0.01f) + 1f;
            float rise = up.y - pos.y;
            if (rise > 0f && rise <= 1.05f && !Collides(up))
            {
                pos = up;
                _verticalVelocity = 0f;
                SteppedUp?.Invoke(rise);
            }
        }

        private void MoveVertical(ref Vector3 pos, float dy)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(dy) / 0.25f));
            float step = dy / steps;
            for (int i = 0; i < steps; i++)
            {
                Vector3 target = pos + Vector3.up * step;
                if (Collides(target))
                {
                    if (step < 0f) pos.y = Mathf.Floor(target.y) + 1f; // aterrizar encima del cubo
                    _verticalVelocity = 0f;
                    break;
                }
                pos = target;
            }
            Grounded = Collides(pos + Vector3.down * 0.03f);
        }

        /// <summary>
        /// ¿Hay algo sólido justo debajo de los pies? Basta con que una parte de la planta
        /// del personaje pise un cubo (o la plataforma): por eso puede asomarse al borde.
        /// </summary>
        private bool HasGroundBelow(Vector3 feet) => Collides(feet + Vector3.down * 0.05f);

        /// <summary>¿Choca la caja del personaje (con los pies en 'feet') con algo sólido?</summary>
        private bool Collides(Vector3 feet)
        {
            int x0 = Mathf.FloorToInt(feet.x - HalfWidth + Epsilon), x1 = Mathf.FloorToInt(feet.x + HalfWidth - Epsilon);
            int z0 = Mathf.FloorToInt(feet.z - HalfWidth + Epsilon), z1 = Mathf.FloorToInt(feet.z + HalfWidth - Epsilon);
            int y0 = Mathf.FloorToInt(feet.y + Epsilon), y1 = Mathf.FloorToInt(feet.y + Height - Epsilon);

            for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                if (IsSolid(new Vector3Int(x, y, z))) return true;
            return false;
        }

        private bool IsSolid(Vector3Int c)
        {
            if (c.y < 0) return true;                          // la plataforma
            if (!_ctx.World.InBoundsXZ(c.x, c.z)) return true; // borde = pared invisible
            var block = _ctx.World.GetBlock(c);
            if (block != null && block.IsSolid) return true;   // los rails no son sólidos: se pisan
            foreach (var o in _obstacles)                      // objetos sólidos (tienda...)
                if (o.IsSolid(c)) return true;
            return false;
        }
    }
}
