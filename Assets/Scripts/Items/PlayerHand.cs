using System;
using CubeWorld.Voxels;

namespace CubeWorld.Items
{
    /// <summary>Lo que el personaje lleva en la mano (como mucho, un cubo).</summary>
    public class PlayerHand
    {
        public BlockType Type { get; private set; }
        public ItemSource Source { get; private set; }
        public bool IsEmpty => Type == null;

        public event Action Changed;

        public void Hold(BlockType type, ItemSource source)
        {
            Type = type;
            Source = source;
            Changed?.Invoke();
        }

        public void Clear()
        {
            Type = null;
            Changed?.Invoke();
        }
    }
}
