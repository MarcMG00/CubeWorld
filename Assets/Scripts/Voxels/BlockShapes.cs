using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Cómo se DIBUJA un tipo de bloque. El objeto que devuelve Build tiene su origen en el
    /// centro de la celda (la celda mide 1x1x1, de -0.5 a +0.5 en cada eje).
    ///
    /// Formas posibles hoy: cubo normal y rail. En el futuro:
    ///  - un modelo hecho en Blender (cargado con Resources.Load&lt;GameObject&gt;),
    ///  - un cubo con textura (Resources.Load&lt;Texture2D&gt;),
    ///  - un cubo animado (p. ej. magma: se añade un componente que haga latir su brillo).
    /// Todo eso se añade creando una clase nueva que implemente IBlockShape.
    /// </summary>
    public interface IBlockShape
    {
        GameObject Build(Transform parent, Color color);
        /// <summary>Cambia el color de un visual ya creado (pintar).</summary>
        void ApplyColor(GameObject visual, Color color);
        /// <summary>Caja para la vista previa/resaltado (centro relativo a la celda y tamaño).</summary>
        Vector3 PreviewOffset { get; }
        Vector3 PreviewSize { get; }
    }

    /// <summary>El cubo de toda la vida.</summary>
    public class CubeShape : IBlockShape
    {
        public static readonly CubeShape Instance = new CubeShape();

        public GameObject Build(Transform parent, Color color) =>
            PrimitiveFactory.Cube("Cube", parent, Vector3.zero, Vector3.one, color);

        public void ApplyColor(GameObject visual, Color color)
        {
            var r = visual.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = MaterialFactory.Opaque(color);
        }

        public Vector3 PreviewOffset => Vector3.zero;
        public Vector3 PreviewSize => Vector3.one;
    }

    /// <summary>
    /// Forma que cambia según sus vecinos (p. ej. los rails: recto o curva).
    /// "Variante" = qué dibujo toca (0 = el normal); "rotation" = giro en cuartos de vuelta.
    /// </summary>
    public interface IConnectingShape
    {
        /// <param name="placedRotation">Giro con el que se colocó (hacia dónde miraba el personaje).</param>
        int ResolveVariant(VoxelWorld world, Vector3Int cell, int placedRotation, out int rotation);
        GameObject BuildVariant(int variant, Transform parent, Color color);
    }

    /// <summary>
    /// Rail estilo Unrailed: dos raíles metálicos sobre traviesas de madera, pegado al suelo de su celda.
    ///  - Recto: va a lo largo del eje Z (girado 90° → a lo largo de X).
    ///  - Curva: cuando tiene un rail vecino delante/detrás y otro a un lado (formando esquina),
    ///    se dibuja un cuarto de círculo que los une.
    /// Un vecino solo "se conecta" si apunta hacia este rail (se colocó en esa dirección):
    /// así dos vías paralelas pegadas no se curvan entre sí.
    /// </summary>
    public class RailShape : IBlockShape, IConnectingShape
    {
        public static readonly RailShape Instance = new RailShape();

        public const int Straight = 0;
        public const int Curve = 1;

        private static readonly Color Wood = new Color(0.50f, 0.32f, 0.18f);
        private static readonly Color Metal = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color MetalTop = new Color(0.82f, 0.84f, 0.88f);

        // Direcciones horizontales: 0 = Norte (+Z), 1 = Este (+X), 2 = Sur (-Z), 3 = Oeste (-X)
        private static readonly Vector3Int[] Dirs =
        {
            new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 0), new Vector3Int(0, 0, -1), new Vector3Int(-1, 0, 0),
        };

        public GameObject Build(Transform parent, Color color) => BuildVariant(Straight, parent, color);

        public GameObject BuildVariant(int variant, Transform parent, Color color)
        {
            var root = new GameObject(variant == Curve ? "RailCurve" : "Rail");
            root.transform.SetParent(parent, false);
            if (variant == Curve) BuildCurve(root.transform);
            else BuildStraight(root.transform);
            return root;
        }

        public int ResolveVariant(VoxelWorld world, Vector3Int cell, int placedRotation, out int rotation)
        {
            // ¿En qué direcciones hay un rail que apunta hacia nosotros?
            bool[] connected = new bool[4];
            int count = 0;
            for (int d = 0; d < 4; d++)
            {
                var neighbour = world.GetBlock(cell + Dirs[d]);
                if (neighbour == null || !(neighbour.Shape is RailShape)) continue;
                int neighbourRotation = world.GetRotation(cell + Dirs[d]);
                bool neighbourAlongZ = neighbourRotation % 2 == 0;
                bool directionAlongZ = d % 2 == 0;
                if (neighbourAlongZ == directionAlongZ) { connected[d] = true; count++; }
            }

            // Exactamente dos conexiones en esquina → curva
            if (count == 2)
            {
                // Curva base (sin girar) une Sur(2) y Este(1). Cada giro de 90° la rota en sentido horario:
                // giro 1 → Oeste(3)+Sur(2), giro 2 → Norte(0)+Oeste(3), giro 3 → Este(1)+Norte(0).
                if (connected[2] && connected[1]) { rotation = 0; return Curve; }
                if (connected[3] && connected[2]) { rotation = 1; return Curve; }
                if (connected[0] && connected[3]) { rotation = 2; return Curve; }
                if (connected[1] && connected[0]) { rotation = 3; return Curve; }
            }

            rotation = placedRotation;
            return Straight;
        }

        private static void BuildStraight(Transform t)
        {
            // Traviesas de madera (atravesadas)
            for (int i = 0; i < 4; i++)
            {
                float z = -0.375f + i * 0.25f;
                PrimitiveFactory.Cube("Sleeper", t, new Vector3(0f, -0.46f, z), new Vector3(0.9f, 0.08f, 0.15f), Wood);
            }
            // Raíles (a lo largo), con un brillo más claro arriba
            foreach (float x in new[] { -0.24f, 0.24f })
            {
                PrimitiveFactory.Cube("Rail", t, new Vector3(x, -0.37f, 0f), new Vector3(0.08f, 0.1f, 1f), Metal);
                PrimitiveFactory.Cube("RailTop", t, new Vector3(x, -0.315f, 0f), new Vector3(0.1f, 0.02f, 1f), MetalTop, false);
            }
        }

        /// <summary>
        /// Cuarto de círculo que une el lado Sur (-Z) con el lado Este (+X).
        /// Centro del arco en la esquina (+0.5, -0.5) de la celda; radio de la vía = 0.5.
        /// </summary>
        private static void BuildCurve(Transform t)
        {
            var center = new Vector3(0.5f, 0f, -0.5f);
            const float trackRadius = 0.5f;

            // Traviesas: apuntando hacia el centro del arco
            for (int i = 0; i < 3; i++)
            {
                float a = (i + 0.5f) / 3f * 90f; // 0° = lado Sur, 90° = lado Este
                Vector3 radial = ArcDirection(a);
                var sleeper = PrimitiveFactory.Cube("Sleeper", t, center + radial * trackRadius + Vector3.up * -0.46f,
                    new Vector3(0.15f, 0.08f, 0.9f), Wood);
                sleeper.transform.localRotation = Quaternion.LookRotation(radial, Vector3.up);
            }

            // Raíles: tramos cortos que siguen el arco (radio interior y exterior)
            const int segments = 8;
            foreach (float radius in new[] { trackRadius - 0.24f, trackRadius + 0.24f })
            {
                float segmentLength = radius * Mathf.PI / 2f / segments + 0.02f;
                for (int i = 0; i < segments; i++)
                {
                    float a = (i + 0.5f) / segments * 90f;
                    Vector3 radial = ArcDirection(a);
                    Vector3 tangent = new Vector3(radial.z, 0f, -radial.x);
                    var rot = Quaternion.LookRotation(tangent, Vector3.up);
                    var pos = center + radial * radius;
                    var rail = PrimitiveFactory.Cube("Rail", t, pos + Vector3.up * -0.37f, new Vector3(0.08f, 0.1f, segmentLength), Metal);
                    rail.transform.localRotation = rot;
                    var top = PrimitiveFactory.Cube("RailTop", t, pos + Vector3.up * -0.315f, new Vector3(0.1f, 0.02f, segmentLength), MetalTop, false);
                    top.transform.localRotation = rot;
                }
            }
        }

        /// <summary>Dirección desde el centro del arco: 0° apunta al lado Sur (-X desde la esquina), 90° al lado Este (+Z).</summary>
        private static Vector3 ArcDirection(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Cos(r), 0f, Mathf.Sin(r));
        }

        public void ApplyColor(GameObject visual, Color color) { } // los rails no se pintan

        public Vector3 PreviewOffset => new Vector3(0f, -0.38f, 0f);
        public Vector3 PreviewSize => new Vector3(1f, 0.25f, 1f);
    }
}
