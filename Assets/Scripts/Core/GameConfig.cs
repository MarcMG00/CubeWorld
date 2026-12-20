using UnityEngine;

namespace CubeWorld.Core
{
    /// <summary>
    /// Todos los "números mágicos" del juego en un solo sitio.
    ///
    /// Es un ScriptableObject: un tipo de archivo de datos de Unity (.asset) que puedes
    /// editar desde el Inspector sin tocar código. Si existe el archivo
    /// Assets/Resources/GameConfig.asset se usa ese; si no, se usan los valores por defecto
    /// de abajo. Para crearlo: menú superior de Unity → CubeWorld → Crear archivo de configuración.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "CubeWorld/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Plataforma")]
        [Tooltip("Lado de la plataforma en 'cuadrados'.")]
        public int platformSquares = 100;

        [Tooltip("Cubos por lado de un cuadrado (3 → un cuadrado = 3x3 = 9 posiciones, como el teclado numérico).")]
        public int cubesPerSquare = 3;

        [Tooltip("Altura máxima de construcción, en cubos.")]
        public int maxBuildHeight = 64;

        [Header("Construcción")]
        [Tooltip("Radio (en cubos) dentro del cual el personaje puede poner o destruir cubos.")]
        public float reachRadius = 5f;

        [Tooltip("Distancia (en cubos) alrededor de la fuente donde no se puede construir.")]
        public int fountainExclusionRadius = 2;

        [Tooltip("Altura de la torre de la fuente, en cubos.")]
        public int fountainHeight = 5;

        [Tooltip("Columna X de la fuente (0 = borde izquierdo). La Z siempre es el centro del lado izquierdo.")]
        public int fountainColumnX = 1;

        [Tooltip("Posición del tótem de guardado relativa a la fuente (en cubos).")]
        public Vector2Int totemOffsetFromFountain = new Vector2Int(0, -3);

        [Header("Inventario y economía")]
        public int normalCubeInventoryLimit = 20;

        [Header("Fuente: probabilidades (pesos relativos)")]
        [Tooltip("Peso del cubo blanco en el sorteo de la fuente.")]
        public float fountainWeightNormal = 50f;
        [Tooltip("Peso del rail en el sorteo de la fuente (50 y 50 = mitad y mitad).")]
        public float fountainWeightRail = 50f;
        public int coinsPerPlacedCube = 2;
        public int coinsPerDestroyedCube = 1;
        [Tooltip("Si al destruir un cubo se van a quitar MÁS cubos que este número, se pide confirmación.")]
        public int destroyWarningThreshold = 20;

        [Header("Tienda")]
        [Tooltip("Precio de cada color de la tienda.")]
        public int colorPrice = 20;
        [Tooltip("Esquina de la tienda relativa a la fuente (a su izquierda mirando hacia la plataforma).")]
        public Vector2Int shopOffsetFromFountain = new Vector2Int(-1, 4);

        [Header("Personaje")]
        [Tooltip("Velocidad por defecto (la primera vez). Luego manda la elegida en Ajustes.")]
        public float playerSpeed = 7f;
        [Tooltip("Velocidad mínima y máxima elegibles en el menú de Ajustes (un nivel por cada número entero).")]
        public float playerSpeedMin = 4f;
        public float playerSpeedMax = 7f;
        [Tooltip("Velocidad inicial del salto (8.5 ≈ salta poco más de 1 cubo).")]
        public float jumpSpeed = 8.5f;
        public float gravity = 30f;
        public float maxFallSpeed = 40f;

        [Header("Cámara (estilo Unrailed)")]
        public float cameraPitch = 52f;
        public float cameraYaw = 0f;
        public float cameraDistance = 22f;
        public float cameraFieldOfView = 35f;
        public float cameraRotateSensitivity = 0.25f;
        [Tooltip("Ángulo mínimo de la cámara. Negativo = puede bajar casi al suelo y mirar hacia arriba.")]
        public float cameraMinPitch = -35f;
        [Tooltip("Altura mínima de la cámara sobre la plataforma (no atraviesa el suelo).")]
        public float cameraMinHeight = 0.4f;
        [Tooltip("Píxeles que hay que arrastrar antes de empezar a girar (evita giros por clics sueltos).")]
        public float cameraDragThreshold = 4f;

        [Header("Ver a través de lo que tapa al personaje")]
        [Tooltip("Radio (en cubos) alrededor de la línea cámara→personaje que se vuelve transparente.")]
        public float occlusionRadius = 2.2f;
        [Tooltip("Opacidad de los bloques que tapan al personaje (0 = invisibles, 1 = opacos).")]
        [Range(0f, 1f)] public float occlusionAlpha = 0.25f;

        [Header("Minimapa")]
        [Tooltip("Radio (en cubos) de la zona que muestra el minimapa alrededor del personaje.")]
        public float minimapRadius = 32f;
        [Tooltip("Tamaño del minimapa en pantalla (píxeles de referencia).")]
        public float minimapSize = 170f;

        [Header("Luz")]
        [Tooltip("Intensidad del 'sol'. Si los colores claros se ven blancos, bájala.")]
        public float sunIntensity = 0.85f;
        [Tooltip("Luz ambiente (la que llega a todas partes, también a las sombras).")]
        public Color ambientLight = new Color(0.40f, 0.42f, 0.48f);

        [Header("Colores")]
        [Tooltip("Color del suelo de la plataforma.")]
        public Color platformColor = new Color(0.72f, 0.58f, 0.93f); // violeta claro
        [Tooltip("Oscurecimiento de las líneas de la cuadrícula (1 = invisibles, 0 = negras).")]
        [Range(0f, 1f)] public float platformGridShade = 0.85f;
        public Color reachZoneColor = new Color(0.20f, 0.42f, 0.80f, 0.30f);
        public Color fountainColor = new Color(0.86f, 0.18f, 0.18f);
        public Color playerColor = new Color(0.55f, 0.34f, 0.18f);
        public Color normalCubeColor = new Color(0.97f, 0.97f, 0.97f);
        public Color previewValidColor = new Color(0.30f, 0.90f, 0.40f, 0.55f);   // verde: se puede
        public Color previewInvalidColor = new Color(1f, 0.30f, 0.30f, 0.45f);    // rojo: no se puede
        public Color paintSelectionColor = new Color(1f, 1f, 1f, 0.35f);
        public Color destroyHighlightColor = new Color(1f, 0.15f, 0.15f, 0.40f);
        public Color totemColor = new Color(0.95f, 0.75f, 0.20f);
        public Color backgroundColor = new Color(0.14f, 0.18f, 0.27f);

        /// <summary>Lado de la plataforma medido en cubos (100 cuadrados x 3 = 300 cubos).</summary>
        public int PlatformSizeInCubes => platformSquares * cubesPerSquare;

        public static GameConfig LoadOrDefault()
        {
            var fromResources = Resources.Load<GameConfig>("GameConfig");
            return fromResources != null ? fromResources : CreateInstance<GameConfig>();
        }
    }
}
