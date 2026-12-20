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
        public int version = 3; // 2: colores y pintura · 3: orientación, estadísticas, etapas y zonas
        public string savedAtUtc;
        public int coins;
        public List<SavedBlock> blocks = new List<SavedBlock>();
        public List<SavedStack> inventory = new List<SavedStack>();
        public List<string> unlockedColors = new List<string>();
        public List<SavedStat> stats = new List<SavedStat>();
        public List<string> completedStages = new List<string>();
        public List<string> unlockedZones = new List<string>();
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
        public int rot;      // orientación (0..3) de bloques como el rail
    }

    [Serializable]
    public class SavedStat
    {
        public string id;
        public long value;
    }

    [Serializable]
    public class SavedStack
    {
        public string type;
        public int count;
    }
}
