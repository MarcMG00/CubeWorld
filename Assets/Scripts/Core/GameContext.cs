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

namespace CubeWorld.Core
{
    /// <summary>
    /// Agrupa las referencias a todos los sistemas de una partida.
    /// GameRoot lo rellena al arrancar y se lo pasa a cada sistema en su Init(),
    /// así nadie tiene que "buscar" a nadie por la escena.
    /// </summary>
    public class GameContext
    {
        public GameConfig Config;
        public BlockRegistry Blocks;
        public VoxelWorld World;
        public VoxelRenderer WorldRenderer;
        public PlacementValidator Placement;

        public Inventory Inventory;
        public Wallet Wallet;
        public PlayerHand Hand;

        public Fountain Fountain;
        public SaveTotem Totem;
        public Shop Shop;

        public ColorCatalog Colors;
        public ColorCollection OwnedColors;
        public ColorPreviewStage ColorPreview;

        public PlayerController Player;
        public PlayerInteraction Interaction;
        public CameraRig CameraRig;
        public HudGUI Hud;
        public Minimap Minimap;
        public BlockIconRenderer BlockIcons;

        public SaveSystem SaveSystem;
        public SettingsStore Settings;
        public ProgressionManager Progression;
    }
}
