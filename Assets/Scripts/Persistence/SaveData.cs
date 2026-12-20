using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeWorld.Persistence
{
    /// <summary>
    /// Lo que se escribe en el archivo de guardado (formato JSON, legible con el Bloc de notas).
    /// Si en el futuro añades campos, sube 'version' para poder convertir partidas antiguas.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2; // 2: colores comprados y cubos pintados
        public string savedAtUtc;
        public int coins;
        public List<SavedBlock> blocks = new List<SavedBlock>();
        public List<SavedStack> inventory = new List<SavedStack>();
        public List<string> unlockedColors = new List<string>();
        public Vector3 playerPosition;
        public float cameraYaw;
        public float cameraPitch;
        public float cameraDistance;
    }

    [Serializable]
    public class SavedBlock
    {
        public int x, y, z;
        public string type;
        public string color; // vacío = color original
    }

    [Serializable]
    public class SavedStack
    {
        public string type;
        public int count;
    }
}
