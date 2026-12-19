using System;
using System.IO;
using UnityEngine;

namespace CubeWorld.Persistence
{
    /// <summary>Ajustes del jugador (no forman parte de la partida).</summary>
    [Serializable]
    public class UserSettings
    {
        public int version = 1;
        public float playerSpeed = 7f;
        // Futuro: volumen, sensibilidad de la cámara, idioma, aldeanos sí/no...
    }

    /// <summary>
    /// Guarda y carga los ajustes en su PROPIO archivo (settings.json), separado de la partida.
    /// Se guardan solos en cuanto cambias algo: no hace falta ir al tótem.
    /// </summary>
    public class SettingsStore
    {
        public const string FileName = "settings.json";
        public static string DefaultFilePath => Path.Combine(Application.persistentDataPath, FileName);

        private readonly UserSettings _data;
        private readonly float _minSpeed, _maxSpeed;

        public event Action Changed;

        public SettingsStore(float defaultSpeed, float minSpeed, float maxSpeed)
        {
            _minSpeed = minSpeed;
            _maxSpeed = maxSpeed;
            _data = Load() ?? new UserSettings { playerSpeed = defaultSpeed };
            _data.playerSpeed = Mathf.Clamp(Mathf.Round(_data.playerSpeed), minSpeed, maxSpeed);
        }

        public float MinPlayerSpeed => _minSpeed;
        public float MaxPlayerSpeed => _maxSpeed;

        public float PlayerSpeed
        {
            get => _data.playerSpeed;
            set
            {
                float v = Mathf.Clamp(Mathf.Round(value), _minSpeed, _maxSpeed);
                if (Mathf.Approximately(v, _data.playerSpeed)) return;
                _data.playerSpeed = v;
                Save();
                Changed?.Invoke();
            }
        }

        private static UserSettings Load()
        {
            try
            {
                if (!File.Exists(DefaultFilePath)) return null;
                return JsonUtility.FromJson<UserSettings>(File.ReadAllText(DefaultFilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CubeWorld] No se pudieron leer los ajustes: {e.Message}");
                return null;
            }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(DefaultFilePath, JsonUtility.ToJson(_data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[CubeWorld] No se pudieron guardar los ajustes: {e}");
            }
        }
    }
}
