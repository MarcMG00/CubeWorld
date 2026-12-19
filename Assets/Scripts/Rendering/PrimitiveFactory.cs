using UnityEngine;
using UnityEngine.Rendering;

namespace CubeWorld.Rendering
{
    /// <summary>Atajos para crear piezas visuales hechas de cubos.</summary>
    public static class PrimitiveFactory
    {
        private static Mesh _cubeMesh;
        private static Mesh _cylinderMesh;

        public static Mesh CubeMesh => _cubeMesh != null ? _cubeMesh : (_cubeMesh = GrabMesh(PrimitiveType.Cube));
        public static Mesh CylinderMesh => _cylinderMesh != null ? _cylinderMesh : (_cylinderMesh = GrabMesh(PrimitiveType.Cylinder));

        private static Mesh GrabMesh(PrimitiveType type)
        {
            var tmp = GameObject.CreatePrimitive(type);
            var mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(tmp);
            return mesh;
        }

        /// <summary>Crea un objeto con una malla y un material, SIN collider.</summary>
        public static GameObject MeshObject(string name, Mesh mesh, Material material, Transform parent,
            Vector3 localPosition, Vector3 localScale, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Color color, bool castShadows = true)
        {
            return MeshObject(name, CubeMesh, MaterialFactory.Opaque(color), parent, localPosition, localScale, castShadows);
        }
    }
}
