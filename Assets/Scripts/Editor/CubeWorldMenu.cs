using System.IO;
using CubeWorld.Core;
using CubeWorld.Persistence;
using UnityEditor;
using UnityEngine;

namespace CubeWorld.EditorTools
{
    /// <summary>
    /// Añade el menú "CubeWorld" en la barra superior del editor de Unity.
    /// (Los scripts dentro de una carpeta llamada "Editor" solo existen en el editor, no en el juego final.)
    /// </summary>
    public static class CubeWorldMenu
    {
        [MenuItem("CubeWorld/Borrar partida guardada")]
        private static void DeleteSave()
        {
            string path = SaveSystem.DefaultFilePath;
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("CubeWorld", "No hay ninguna partida guardada.", "OK");
                return;
            }
            if (EditorUtility.DisplayDialog("CubeWorld",
                    "¿Borrar la partida guardada? La próxima vez empezarás desde cero.\n\n" + path,
                    "Borrar", "Cancelar"))
            {
                File.Delete(path);
                Debug.Log("[CubeWorld] Partida borrada: " + path);
            }
        }

        [MenuItem("CubeWorld/Borrar ajustes")]
        private static void DeleteSettings()
        {
            string path = SettingsStore.DefaultFilePath;
            if (File.Exists(path)) File.Delete(path);
            Debug.Log("[CubeWorld] Ajustes borrados (se usarán los valores por defecto).");
        }

        [MenuItem("CubeWorld/Abrir carpeta de guardado")]
        private static void OpenSaveFolder()
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem("CubeWorld/Crear archivo de configuración (GameConfig)")]
        private static void CreateConfig()
        {
            const string folder = "Assets/Resources";
            const string path = folder + "/GameConfig.asset";

            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (existing == null)
            {
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Resources");
                existing = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(existing, path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
        }
    }
}
