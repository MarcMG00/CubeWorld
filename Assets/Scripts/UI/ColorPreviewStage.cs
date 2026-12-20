using CubeWorld.Characters;
using CubeWorld.Core;
using CubeWorld.Rendering;
using UnityEngine;

namespace CubeWorld.UI
{
    /// <summary>
    /// "Estudio fotográfico" para la vista previa de la tienda: una mini escena escondida
    /// (muy por debajo de la plataforma y en una capa de dibujo propia) con el personaje al lado
    /// de un cuadrado de 3x3 cubos del color elegido. Una cámara aparte la dibuja en una imagen
    /// (RenderTexture) que la ventana de la tienda muestra. No se puede interactuar con ella.
    /// </summary>
    public class ColorPreviewStage : MonoBehaviour
    {
        /// <summary>Capa de dibujo reservada para la vista previa (la cámara principal no la ve).</summary>
        public const int PreviewLayer = 31;
        private static readonly Vector3 StageOrigin = new Vector3(0f, -500f, 0f);

        private Camera _camera;
        private Transform _stage;
        private readonly MeshRenderer[] _cubes = new MeshRenderer[9];

        public RenderTexture Texture { get; private set; }

        public void Init(GameContext ctx, Camera mainCamera)
        {
            // La cámara principal no debe ver nunca esta mini escena.
            mainCamera.cullingMask &= ~(1 << PreviewLayer);

            _stage = new GameObject("ColorPreviewStage").transform;
            _stage.SetParent(transform, false);
            _stage.position = StageOrigin;

            // Suelo: un trocito de plataforma
            PrimitiveFactory.Cube("Floor", _stage, new Vector3(0.9f, -0.5f, 0.6f), new Vector3(7f, 1f, 4f), ctx.Config.platformColor);

            // Cuadrado de 3x3 cubos (de pie, como una pared, para que se vea grande)
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                var cube = PrimitiveFactory.MeshObject("PreviewCube", PrimitiveFactory.CubeMesh,
                    MaterialFactory.Opaque(Color.white), _stage, new Vector3(0.5f + x, 0.5f + y, 0.5f), Vector3.one);
                _cubes[y * 3 + x] = cube.GetComponent<MeshRenderer>();
            }

            // El personaje a la izquierda, mirando a la cámara
            var character = new GameObject("PreviewCharacter").transform;
            character.SetParent(_stage, false);
            character.localPosition = new Vector3(-0.9f, 0f, 0.2f);
            character.localRotation = Quaternion.Euler(0f, 160f, 0f);
            CharacterModel.Build(character, CharacterModel.Palette.FromBody(ctx.Config.playerColor));

            CharacterModel.SetLayerRecursively(_stage, PreviewLayer);

            // Cámara de la vista previa
            Texture = new RenderTexture(480, 360, 24) { name = "ColorPreview", antiAliasing = 4 };
            _camera = new GameObject("ColorPreviewCamera").AddComponent<Camera>();
            _camera.transform.SetParent(_stage, false);
            _camera.transform.localPosition = new Vector3(0.9f, 2.6f, -6.2f);
            _camera.transform.LookAt(_stage.position + new Vector3(0.75f, 1.2f, 0.5f));
            _camera.cullingMask = 1 << PreviewLayer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.14f, 0.16f, 0.24f);
            _camera.fieldOfView = 35f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 30f;
            _camera.targetTexture = Texture;
            _camera.enabled = false; // solo se enciende mientras se ve la vista previa
        }

        /// <summary>Muestra el cuadrado de 3x3 cubos con este color.</summary>
        public void Show(Color color)
        {
            var mat = MaterialFactory.Opaque(color);
            foreach (var r in _cubes) r.sharedMaterial = mat;
            _camera.enabled = true;
        }

        public void Hide()
        {
            if (_camera != null) _camera.enabled = false;
        }

        private void OnDestroy()
        {
            if (Texture != null) Texture.Release();
        }
    }
}
