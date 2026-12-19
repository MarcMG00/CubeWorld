using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.Voxels
{
    /// <summary>
    /// Crea la plataforma (violeta claro) de 100x100 cuadrados con una cuadrícula dibujada.
    /// Cada cuadrado lleva líneas finas que marcan sus 3x3 posiciones de cubo.
    /// </summary>
    public static class PlatformBuilder
    {
        public static GameObject Build(GameConfig cfg, Transform parent)
        {
            int size = cfg.PlatformSizeInCubes;

            // El color del suelo está en GameConfig.platformColor (archivo Core/GameConfig.cs).
            var mat = MaterialFactory.NewOpaque(cfg.platformColor);
            mat.mainTexture = CreateGridTexture(cfg);
            mat.mainTextureScale = new Vector2(cfg.platformSquares, cfg.platformSquares);

            var go = PrimitiveFactory.MeshObject("Platform", PrimitiveFactory.CubeMesh, mat, parent,
                new Vector3(size / 2f, -0.5f, size / 2f), new Vector3(size, 1f, size), castShadows: false);
            return go;
        }

        /// <summary>Textura de UN cuadrado: borde marcado y 2 líneas suaves que lo parten en 3x3.</summary>
        private static Texture2D CreateGridTexture(GameConfig cfg)
        {
            const int res = 96; // divisible entre 3
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true)
            {
                name = "PlatformGrid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };

            // Textura en blanco y gris: se multiplica por el color del material.
            Color fill = Color.white;
            Color border = new Color(cfg.platformGridShade, cfg.platformGridShade, cfg.platformGridShade);
            Color sub = Color.Lerp(fill, border, 0.45f);
            int third = res / cfg.cubesPerSquare;

            var pixels = new Color[res * res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                bool isBorder = x < 2 || y < 2 || x >= res - 2 || y >= res - 2;
                bool isSub = (x % third == 0 || y % third == 0);
                pixels[y * res + x] = isBorder ? border : (isSub ? sub : fill);
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }
    }
}
