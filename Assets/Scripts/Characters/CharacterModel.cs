using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Characters
{
    /// <summary>
    /// Construye un muñeco de cubos (estilo Unrailed). Lo usan el jugador, el tendero de la tienda
    /// y la vista previa de colores; en el futuro, los aldeanos.
    /// Devuelve las piezas con pivote (piernas, brazos...) para poder animarlas.
    /// </summary>
    public class CharacterModel
    {
        public Transform Root, LegL, LegR, ArmL, ArmR, HeldAnchor;

        /// <summary>Colores del muñeco. Si solo das 'body', el resto se calcula a partir de él.</summary>
        public struct Palette
        {
            public Color Body, Legs, Head, Arms;

            public static Palette FromBody(Color body)
            {
                Color dark = body * 0.75f; dark.a = 1f;
                return new Palette { Body = body, Legs = dark, Head = Color.Lerp(body, Color.white, 0.25f), Arms = body };
            }
        }

        public static CharacterModel Build(Transform parent, Palette colors)
        {
            var m = new CharacterModel();
            m.Root = new GameObject("Model").transform;
            m.Root.SetParent(parent, false);

            // Piernas (con el pivote en la cadera para poder balancearlas)
            m.LegL = m.Pivot("LegL", new Vector3(-0.12f, 0.4f, 0f));
            m.LegR = m.Pivot("LegR", new Vector3(0.12f, 0.4f, 0f));
            PrimitiveFactory.Cube("Leg", m.LegL, new Vector3(0f, -0.2f, 0f), new Vector3(0.18f, 0.4f, 0.22f), colors.Legs);
            PrimitiveFactory.Cube("Leg", m.LegR, new Vector3(0f, -0.2f, 0f), new Vector3(0.18f, 0.4f, 0.22f), colors.Legs);

            // Cuerpo y cabeza (los ojos miran hacia +Z, "delante")
            PrimitiveFactory.Cube("Body", m.Root, new Vector3(0f, 0.68f, 0f), new Vector3(0.5f, 0.56f, 0.4f), colors.Body);
            PrimitiveFactory.Cube("Head", m.Root, new Vector3(0f, 1.26f, 0f), new Vector3(0.62f, 0.6f, 0.56f), colors.Head);
            PrimitiveFactory.Cube("EyeL", m.Root, new Vector3(-0.14f, 1.3f, 0.285f), new Vector3(0.08f, 0.12f, 0.02f), Color.black, false);
            PrimitiveFactory.Cube("EyeR", m.Root, new Vector3(0.14f, 1.3f, 0.285f), new Vector3(0.08f, 0.12f, 0.02f), Color.black, false);

            // Brazos (pivote en el hombro)
            m.ArmL = m.Pivot("ArmL", new Vector3(-0.32f, 0.9f, 0f));
            m.ArmR = m.Pivot("ArmR", new Vector3(0.32f, 0.9f, 0f));
            PrimitiveFactory.Cube("Arm", m.ArmL, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.4f, 0.16f), colors.Arms);
            PrimitiveFactory.Cube("Arm", m.ArmR, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.4f, 0.16f), colors.Arms);

            m.HeldAnchor = m.Pivot("HeldAnchor", new Vector3(0f, 0.78f, 0.46f));
            return m;
        }

        private Transform Pivot(string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root, false);
            t.localPosition = localPos;
            return t;
        }

        /// <summary>Pone el muñeco (y todas sus piezas) en una capa de dibujo concreta.</summary>
        public static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursively(t.GetChild(i), layer);
        }
    }
}
