using CubeWorld.Building;
using CubeWorld.CameraSystem;
using CubeWorld.Characters;
using CubeWorld.Economy;
using CubeWorld.Items;
using CubeWorld.Painting;
using CubeWorld.Progression;
using CubeWorld.Persistence;
using CubeWorld.Structures;
using CubeWorld.UI;
using CubeWorld.Voxels;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeWorld.Core
{
    /// <summary>
    /// Punto de entrada del juego. Crea y conecta todos los sistemas en orden.
    /// Si quieres saber "qué pasa al pulsar Play", empieza a leer por aquí.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public GameContext Context { get; private set; }

        private void Awake()
        {
            var cfg = GameConfig.LoadOrDefault();
            var ctx = new GameContext { Config = cfg };
            Context = ctx;

            // 1. Datos del mundo (sin nada visual todavía)
            ctx.Blocks = new BlockRegistry(cfg);
            ctx.World = new VoxelWorld(cfg.PlatformSizeInCubes, cfg.maxBuildHeight);
            ctx.Colors = new ColorCatalog(cfg.colorPrice);
            ctx.OwnedColors = new ColorCollection(ctx.Colors);

            // 2. Cámara y luz
            Camera cam = SetupCamera(cfg);
            SetupLighting(cfg);

            // 3. Lo visual del mundo
            ctx.WorldRenderer = gameObject.AddComponent<VoxelRenderer>();
            ctx.WorldRenderer.ResolvePaint = (string id, out Color color) =>
            {
                bool found = ctx.Colors.TryGet(id, out var def);
                color = found ? def.Color : Color.white;
                return found;
            };
            ctx.WorldRenderer.Init(ctx.World);
            ctx.WorldRenderer.AnimateChanges = false; // sin animaciones mientras montamos/cargamos
            PlatformBuilder.Build(cfg, transform);

            // 4. Sistemas "de bolsillo" del jugador
            ctx.Inventory = new Inventory();
            ctx.Wallet = new Wallet();
            ctx.Progression = new ProgressionManager();          // estadísticas, misiones, etapas y zonas
            ctx.Wallet.Changed += ctx.Progression.OnCoinsChanged;
            ctx.Hand = new PlayerHand();
            ctx.SaveSystem = new SaveSystem();
            ctx.Settings = new SettingsStore(cfg.playerSpeed, cfg.playerSpeedMin, cfg.playerSpeedMax);

            // 5. Estructuras fijas: fuente (centro del lado izquierdo) y tótem
            int size = cfg.PlatformSizeInCubes;
            var fountainCell = new Vector3Int(cfg.fountainColumnX, 0, size / 2);
            ctx.Fountain = new GameObject("Fountain").AddComponent<Fountain>();
            ctx.Fountain.transform.SetParent(transform, false);
            // Sorteo de la fuente: cada objeto con su peso (y, en el futuro, la zona que exige)
            var loot = new FountainLootTable()
                .Add(ctx.Blocks.Normal, cfg.fountainWeightNormal)
                .Add(ctx.Blocks.Rail, cfg.fountainWeightRail);
            // Futuro: .Add(ctx.Blocks.Magma, 10f, requiredZone: "magma")
            ctx.Fountain.Init(ctx, fountainCell, loot);

            var totemCell = new Vector3Int(
                fountainCell.x + cfg.totemOffsetFromFountain.x, 0, fountainCell.z + cfg.totemOffsetFromFountain.y);
            ctx.Totem = new GameObject("SaveTotem").AddComponent<SaveTotem>();
            ctx.Totem.transform.SetParent(transform, false);
            ctx.Totem.Init(ctx, totemCell);

            var shopCorner = new Vector3Int(
                fountainCell.x + cfg.shopOffsetFromFountain.x, 0, fountainCell.z + cfg.shopOffsetFromFountain.y);
            ctx.Shop = new GameObject("Shop").AddComponent<Shop>();
            ctx.Shop.transform.SetParent(transform, false);
            ctx.Shop.Init(ctx, shopCorner);

            // 6. Reglas de construcción (cada regla es una clase: fácil añadir/quitar)
            ctx.Placement = new PlacementValidator(ctx)
                .AddRule(new InsideWorldRule())
                .AddRule(new EmptyCellRule())
                .AddRule(new AttachedRule())
                .AddRule(new ReservedAreaRule(ctx.Fountain, ctx.Totem, ctx.Shop))
                .AddRule(new ReachRule())
                .AddRule(new PlayerOverlapRule());

            // 7. Personaje
            var playerGo = new GameObject("Player");
            ctx.Player = playerGo.AddComponent<PlayerController>();
            var spawn = new Vector3(fountainCell.x + 6.5f, 0f, fountainCell.z + 0.5f);
            ctx.Player.Init(ctx, spawn);
            ctx.Player.AddObstacle(ctx.Shop); // la tienda no se atraviesa
            playerGo.AddComponent<CharacterVisual>().Init(ctx);
            new GameObject("ReachZone").AddComponent<ReachZone>().Init(ctx);

            // 8. Cámara que sigue al personaje
            ctx.CameraRig = cam.gameObject.AddComponent<CameraRig>();
            ctx.CameraRig.Init(ctx, cam, playerGo.transform);
            cam.gameObject.AddComponent<OcclusionFader>().Init(ctx, cam); // tejados/paredes que tapan → transparentes

            // 9. Interfaz y ratón
            ctx.ColorPreview = gameObject.AddComponent<ColorPreviewStage>();
            ctx.ColorPreview.Init(ctx, cam);
            ctx.BlockIcons = gameObject.AddComponent<BlockIconRenderer>(); // "fotos" para el inventario
            ctx.BlockIcons.Init(ctx, cam);
            ctx.Minimap = gameObject.AddComponent<Minimap>();
            ctx.Minimap.Init(ctx);
            ctx.Hud = gameObject.AddComponent<HudGUI>();
            ctx.Interaction = playerGo.AddComponent<PlayerInteraction>();
            ctx.Interaction.Init(ctx, cam);
            ctx.Hud.Init(ctx);

            // 10. Cargar partida guardada (si existe)
            if (ctx.SaveSystem.HasSave && ctx.SaveSystem.TryLoad(ctx))
                GameEvents.Notify("Partida cargada");
            else
                GameEvents.Notify("Nueva partida: coge el cubo que sale de la fuente roja");

            ctx.WorldRenderer.AnimateChanges = true;
            ctx.Fountain.SpawnCube();
        }

        private static Camera SetupCamera(GameConfig cfg)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = cfg.backgroundColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            return cam;
        }

        private static void SetupLighting(GameConfig cfg)
        {
            Light sun = null;
#if UNITY_2023_1_OR_NEWER
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            var lights = Object.FindObjectsOfType<Light>();
#endif
            foreach (var l in lights)
                if (l.type == LightType.Directional) { sun = l; break; }

            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            sun.intensity = cfg.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = cfg.ambientLight;
        }
    }
}
