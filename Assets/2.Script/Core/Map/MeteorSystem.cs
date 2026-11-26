using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Level;

namespace SpaceCleaner.Core.Map
{
    public class MeteorSystem
    {
        private readonly List<MeteorInstance> meteors = new List<MeteorInstance>();
        private readonly Dictionary<int, MeteorInstance> meteorsById = new Dictionary<int, MeteorInstance>();
        private readonly Dictionary<int, int> meteorIndexes = new Dictionary<int, int>();
        private readonly MeteorGrid grid = new MeteorGrid();
        private int damageDepth;

        public GameCore GameCore { get; private set; }
        public IReadOnlyList<MeteorInstance> Meteors { get; private set; }
        public int MeteorCount => GameCore.LevelSystem.LevelData.MeteorCount;
        public int RemainingMeteorCount => meteors.Count;
        internal bool IsProcessingDamage => damageDepth > 0;

        public event Action<MeteorInstance> MeteorDestroyed;

        public MeteorSystem(GameCore gameCore)
        {
            GameCore = gameCore;
            Meteors = meteors.AsReadOnly();
            LoadLevelData(GameCore.LevelSystem.LevelData);
        }

        public MeteorInstance GetMeteor(int id)
        {
            return meteorsById[id];
        }

        public bool TryGetMeteor(int id, out MeteorInstance meteor) => meteorsById.TryGetValue(id, out meteor);

        public MeteorInstance FindNearestMeteor(Position2D position) => grid.FindNearestMeteor(position);

        public MeteorInstance FindRandomMeteorInRange(
            Position2D position, float range, HashSet<int> excludedMeteorIds = null) =>
            grid.FindRandomMeteorInRange(position, range, excludedMeteorIds);

        public MeteorInstance FindNearestMeteorInRange(
            Position2D position, float range, HashSet<int> excludedMeteorIds = null) =>
            grid.FindNearestMeteorInRange(position, range, excludedMeteorIds);

        internal List<MeteorInstance> FindMeteorsInRange(Position2D position, float range) =>
            grid.FindMeteorsInRange(position, range);

        internal List<MeteorInstance> FindMeteorCandidatesAlongSegment(Position2D start, Position2D end, float radius) =>
            grid.FindMeteorCandidatesAlongSegment(start, end, radius);

        internal int NextMeteorIndex(int index, MeteorInstance meteor)
        {
            if (index < meteors.Count && meteors[index] == meteor) return index + 1;

            int previousIndex = meteorIndexes[meteor.Id];
            index = Math.Min(index, meteors.Count);
            while (index > 0 && meteorIndexes[meteors[index - 1].Id] > previousIndex) index--;
            while (index < meteors.Count && meteorIndexes[meteors[index].Id] <= previousIndex) index++;
            return index;
        }

        public bool DamageMeteor(int meteorId, int damage)
        {
            if (GameCore.IsPrestiging) return false;
            damageDepth++;
            try
            {
                MeteorInstance meteor;
                if (!meteorsById.TryGetValue(meteorId, out meteor))
                {
                    if (!meteorIndexes.ContainsKey(meteorId)) throw new ArgumentOutOfRangeException(nameof(meteorId));
                    return false;
                }
                if (!meteor.TakeDamage(damage)) return false;

                meteorsById.Remove(meteorId);
                meteors.Remove(meteor);
                meteor.NotifyDestroyed();
                GameCore.OnMeteorDestroyed(meteor);
                MeteorDestroyed?.Invoke(meteor);
                return true;
            }
            finally
            {
                damageDepth--;
            }
        }

        internal void RefreshGravity()
        {
            Position2D center = GameCore.LevelSystem.LevelData.GravityFieldPosition;
            float reduction = GameCore.PlayerSystem.PlayerInstance.GravityReduction;
            var changed = new List<MeteorInstance>();
            for (int i = 0; i < meteors.Count; i++)
            {
                if (meteors[i].RefreshGravity(center, reduction)) changed.Add(meteors[i]);
            }

            for (int i = 0; i < changed.Count; i++)
            {
                if (!changed[i].IsDestroyed) changed[i].NotifyGravityUpdated();
            }
        }

        internal void LoadLevelData(LevelData levelData)
        {
            if (levelData == null) throw new ArgumentNullException(nameof(levelData));

            grid.Clear();
            meteors.Clear();
            meteorsById.Clear();
            meteorIndexes.Clear();
            for (int i = 0; i < levelData.MeteorCount; i++)
            {
                MeteorData data = levelData.GetMeteor(i);
                var meteor = new MeteorInstance(
                    data,
                    levelData.GravityFieldPosition,
                    GameCore.PlayerSystem.PlayerInstance.GravityReduction,
                    GameCore.OrbitPath);
                meteors.Add(meteor);
                meteorsById.Add(data.Id, meteor);
                meteorIndexes.Add(data.Id, i);
                grid.Add(meteor);
            }
        }

        internal MeteorSaveData CaptureSaveData()
        {
            return new MeteorSaveData { Health = CaptureHealth(), Angles = CaptureAngles() };
        }

        internal void RestoreSaveData(MeteorSaveData data)
        {
            RestoreHealth(data.Health);
            RestoreAngles(data.Angles);
        }

        private int[] CaptureHealth()
        {
            var health = new int[MeteorCount];
            for (int i = 0; i < meteors.Count; i++)
                health[meteorIndexes[meteors[i].Id]] = meteors[i].CurHP;
            return health;
        }

        private double[] CaptureAngles()
        {
            var angles = new double[MeteorCount];
            for (int i = 0; i < meteors.Count; i++)
                angles[meteorIndexes[meteors[i].Id]] = meteors[i].CaptureAngle();
            return angles;
        }

        private void RestoreAngles(double[] angles)
        {
            if (angles == null || angles.Length != MeteorCount)
                throw new ArgumentException("Saved meteor count does not match the level.", nameof(angles));
            for (int i = 0; i < angles.Length; i++)
                if (double.IsNaN(angles[i]) || double.IsInfinity(angles[i])) throw new ArgumentOutOfRangeException(nameof(angles));
            Position2D center = GameCore.LevelSystem.LevelData.GravityFieldPosition;
            for (int i = 0; i < meteors.Count; i++)
                meteors[i].RestoreAngle(angles[meteorIndexes[meteors[i].Id]], center);
        }

        private void RestoreHealth(int[] health)
        {
            if (health == null || health.Length != MeteorCount)
                throw new ArgumentException("Saved meteor count does not match the level.", nameof(health));

            for (int i = 0; i < health.Length; i++)
            {
                if (health[i] < 0 || health[i] > GameCore.LevelSystem.LevelData.GetMeteor(i).MaxHP)
                    throw new ArgumentOutOfRangeException(nameof(health));
            }
            grid.Clear();
            for (int i = meteors.Count - 1; i >= 0; i--)
            {
                MeteorInstance meteor = meteors[i];
                int currentHealth = health[meteorIndexes[meteor.Id]];
                if (currentHealth == 0)
                {
                    meteorsById.Remove(meteor.Id);
                    meteors.RemoveAt(i);
                }
                else meteor.RestoreHealth(currentHealth);
            }
            for (int i = 0; i < meteors.Count; i++)
                grid.Add(meteors[i]);
        }

        internal void Loop(float deltaTime)
        {
            for (int i = 0; i < meteors.Count;)
            {
                MeteorInstance meteor = meteors[i];
                meteor.Loop(deltaTime, GameCore.LevelSystem.LevelData.GravityFieldPosition);
                i = NextMeteorIndex(i, meteor);
            }
        }
    }
}
