using System;
using System.IO;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Persistence
{
    /// <summary>
    /// Guarda y carga la partida en un archivo JSON.
    /// En Windows está en: C:\Users\TU_USUARIO\AppData\LocalLow\DefaultCompany\CubeWorld\cubeworld_save.json
    /// (menú de Unity → CubeWorld → Abrir carpeta de guardado).
    /// </summary>
    public class SaveSystem
    {
        public const string FileName = "cubeworld_save.json";

        public static string DefaultFilePath => Path.Combine(Application.persistentDataPath, FileName);

        public string FilePath => DefaultFilePath;
        public bool HasSave => File.Exists(FilePath);

        public bool Save(GameContext ctx)
        {
            try
            {
                var data = new SaveData
                {
                    savedAtUtc = DateTime.UtcNow.ToString("o"),
                    coins = ctx.Wallet.Coins,
                    playerPosition = ctx.Player.transform.position,
                    cameraYaw = ctx.CameraRig.Yaw,
                    cameraPitch = ctx.CameraRig.Pitch,
                    cameraDistance = ctx.CameraRig.Distance,
                };

                foreach (var pair in ctx.World.AllBlocks)
                {
                    if (pair.Value.IsStructure) continue; // la fuente se crea sola
                    data.blocks.Add(new SavedBlock
                    {
                        x = pair.Key.x, y = pair.Key.y, z = pair.Key.z,
                        type = pair.Value.Id,
                        color = ctx.World.GetPaint(pair.Key) ?? "",
                        rot = ctx.World.GetRotation(pair.Key),
                    });
                }

                data.unlockedColors.AddRange(ctx.OwnedColors.OwnedIds);
                foreach (var s in ctx.Progression.Stats.Entries) data.stats.Add(new SavedStat { id = s.Key, value = s.Value });
                data.completedStages.AddRange(ctx.Progression.CompletedStageIds);
                data.unlockedZones.AddRange(ctx.Progression.Zones.UnlockedIds);

                foreach (var pair in ctx.Inventory.Entries)
                    if (pair.Value > 0) data.inventory.Add(new SavedStack { type = pair.Key.Id, count = pair.Value });

                // Un cubo de inventario en la mano vuelve al inventario al guardar.
                if (!ctx.Hand.IsEmpty && ctx.Hand.Source == Items.ItemSource.Inventory)
                {
                    var stack = data.inventory.Find(s => s.type == ctx.Hand.Type.Id);
                    if (stack != null) stack.count++;
                    else data.inventory.Add(new SavedStack { type = ctx.Hand.Type.Id, count = 1 });
                }

                // Se escribe primero en un archivo temporal para no corromper la partida si algo falla.
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                Debug.Log($"[CubeWorld] Partida guardada en {FilePath} ({data.blocks.Count} cubos)");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[CubeWorld] Error al guardar: {e}");
                return false;
            }
        }

        public bool TryLoad(GameContext ctx)
        {
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null) return false;

                foreach (var b in data.blocks)
                {
                    if (!ctx.Blocks.TryGet(b.type, out var type)) continue;
                    var cell = new Vector3Int(b.x, b.y, b.z);
                    ctx.World.SetBlock(cell, type, b.rot);
                    if (!string.IsNullOrEmpty(b.color) && ctx.Colors.TryGet(b.color, out _))
                        ctx.World.SetPaint(cell, b.color);
                }

                if (data.unlockedColors != null)
                    foreach (var id in data.unlockedColors) ctx.OwnedColors.Unlock(id);

                var stats = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long>>();
                if (data.stats != null)
                    foreach (var s in data.stats) stats.Add(new System.Collections.Generic.KeyValuePair<string, long>(s.id, s.value));
                ctx.Progression.Load(stats, data.completedStages, data.unlockedZones);

                foreach (var s in data.inventory)
                    if (ctx.Blocks.TryGet(s.type, out var type))
                        ctx.Inventory.SetCount(type, s.count);

                ctx.Wallet.Set(data.coins);
                ctx.Player.Teleport(data.playerPosition);
                if (data.cameraDistance > 0f)
                    ctx.CameraRig.SetView(data.cameraYaw, data.cameraPitch, data.cameraDistance);

                Debug.Log($"[CubeWorld] Partida cargada de {FilePath} ({data.blocks.Count} cubos)");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CubeWorld] No se pudo cargar la partida: {e.Message}");
                return false;
            }
        }
    }
}
