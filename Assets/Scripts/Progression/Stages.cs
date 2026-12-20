using System;
using System.Collections.Generic;
using CubeWorld.Core;
using UnityEngine;

namespace CubeWorld.Progression
{
    /// <summary>Una misión: llegar a cierto valor en una estadística (p. ej. "coloca 50 cubos").</summary>
    public class Mission
    {
        public readonly string Id;
        public readonly string Description;
        public readonly string StatId;
        public readonly long Target;

        public Mission(string id, string description, string statId, long target)
        {
            Id = id;
            Description = description;
            StatId = statId;
            Target = target;
        }

        public long Progress(ProgressStats stats) => Math.Min(stats.Get(StatId), Target);
        public bool IsComplete(ProgressStats stats) => stats.Get(StatId) >= Target;
    }

    /// <summary>Una etapa: un grupo de misiones. Al completarlas todas, puede desbloquear una zona.</summary>
    public class Stage
    {
        public readonly string Id;
        public readonly string Title;
        public readonly List<Mission> Missions = new List<Mission>();
        public string UnlocksZoneId;

        public Stage(string id, string title)
        {
            Id = id;
            Title = title;
        }

        public Stage AddMission(string id, string description, string statId, long target)
        {
            Missions.Add(new Mission(id, description, statId, target));
            return this;
        }

        public Stage Unlocks(string zoneId)
        {
            UnlocksZoneId = zoneId;
            return this;
        }

        public bool IsComplete(ProgressStats stats)
        {
            foreach (var m in Missions)
                if (!m.IsComplete(stats)) return false;
            return true;
        }
    }

    /// <summary>
    /// Aquí se definen las zonas y las etapas del juego (datos). De momento no hay ninguna activa:
    /// el sistema está preparado y basta con descomentar/añadir.
    /// </summary>
    public static class ProgressionCatalog
    {
        public static void DefineZones(ZoneRegistry zones)
        {
            // Ejemplo: zones.Define("magma", "Zona de magma");
        }

        public static List<Stage> CreateStages()
        {
            var stages = new List<Stage>();

            // Ejemplo (en orden; se completan una detrás de otra):
            // stages.Add(new Stage("stage_1", "Primeros pasos")
            //     .AddMission("place_50", "Coloca 50 cubos", StatIds.CubesPlaced, 50)
            //     .AddMission("paint_20", "Colorea 20 cubos", StatIds.CubesPainted, 20));
            // stages.Add(new Stage("stage_2", "Constructor")
            //     .AddMission("place_200", "Coloca 200 cubos", StatIds.CubesPlaced, 200)
            //     .AddMission("rails_30", "Coloca 30 rails", StatIds.Placed("rail"), 30)
            //     .Unlocks("magma"));

            return stages;
        }
    }

    /// <summary>
    /// Cerebro del progreso: cuenta estadísticas (escuchando los GameEvents), comprueba las misiones
    /// de la etapa actual y, al completarla, desbloquea su zona y pasa a la siguiente.
    /// </summary>
    public class ProgressionManager
    {
        private readonly List<Stage> _stages;
        private readonly HashSet<string> _completed = new HashSet<string>();

        public ProgressStats Stats { get; } = new ProgressStats();
        public ZoneRegistry Zones { get; } = new ZoneRegistry();
        public IReadOnlyList<Stage> Stages => _stages;
        public IEnumerable<string> CompletedStageIds => _completed;

        public event Action<Stage> StageCompleted;

        /// <summary>Etapa en curso (la primera sin completar), o null si no queda ninguna.</summary>
        public Stage CurrentStage
        {
            get
            {
                foreach (var s in _stages)
                    if (!_completed.Contains(s.Id)) return s;
                return null;
            }
        }

        public ProgressionManager()
        {
            ProgressionCatalog.DefineZones(Zones);
            _stages = ProgressionCatalog.CreateStages();

            GameEvents.CubePlaced += info =>
            {
                Stats.Add(StatIds.CubesPlaced, 1);
                Stats.Add(StatIds.Placed(info.Type.Id), 1);
            };
            GameEvents.CubesDestroyed += info => Stats.Add(StatIds.CubesDestroyed, info.Destroyed);
            GameEvents.CubePainted += (cell, colorId) => Stats.Add(StatIds.CubesPainted, 1);
            Stats.Changed += (id, value) => CheckStages(notify: true);
        }

        /// <summary>Monedas ganadas (lo conecta GameRoot con el monedero; solo cuentan las ganancias).</summary>
        public void OnCoinsChanged(int delta)
        {
            if (delta > 0) Stats.Add(StatIds.CoinsEarned, delta);
        }

        /// <summary>Restaura el progreso de una partida guardada.</summary>
        public void Load(IEnumerable<KeyValuePair<string, long>> stats, IEnumerable<string> completedStages, IEnumerable<string> unlockedZones)
        {
            if (stats != null) foreach (var s in stats) Stats.SetSilently(s.Key, s.Value);
            if (completedStages != null) foreach (var id in completedStages) _completed.Add(id);
            if (unlockedZones != null) foreach (var id in unlockedZones) Zones.Unlock(id, silently: true);
            CheckStages(notify: false);
        }

        private void CheckStages(bool notify)
        {
            Stage stage;
            while ((stage = CurrentStage) != null && stage.IsComplete(Stats))
            {
                _completed.Add(stage.Id);
                if (stage.UnlocksZoneId != null) Zones.Unlock(stage.UnlocksZoneId, silently: !notify);
                if (!notify) continue;

                string msg = $"¡Etapa completada: {stage.Title}!";
                if (stage.UnlocksZoneId != null && Zones.TryGet(stage.UnlocksZoneId, out var zone))
                    msg += $" Nueva zona: {zone.DisplayName}";
                GameEvents.Notify(msg);
                StageCompleted?.Invoke(stage);
            }
        }
    }
}
