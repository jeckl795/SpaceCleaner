using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Level;

namespace SpaceCleaner.Core.Map
{
    public class MeteorSystem
    {
        private MeteorInstance[] meteors;
        private readonly Random random = new Random();
        private int remainingMeteorCount;
        private int damageDepth;

        public GameCore GameCore { get; private set; }
        public int MeteorCount => meteors.Length;
        public int RemainingMeteorCount => remainingMeteorCount;
        internal bool IsProcessingDamage => damageDepth > 0;

        public event Action<MeteorInstance> MeteorDestroyed;

        public MeteorSystem(GameCore gameCore)
        {
            GameCore = gameCore;
            LoadLevelData(GameCore.LevelSystem.LevelData);
        }

        public MeteorInstance GetMeteor(int index)
        {
            return meteors[index];
        }

        public MeteorInstance FindNearestMeteor(Position2D position)
        {
            MeteorInstance nearestMeteor = null;
            double nearestDistanceSquared = double.MaxValue;

            for (int i = 0; i < meteors.Length; i++)
            {
                MeteorInstance meteor = meteors[i];
                if (meteor.IsDestroyed) continue;

                double xDistance = meteor.Position.X - position.X;
                double yDistance = meteor.Position.Y - position.Y;
                double distanceSquared = xDistance * xDistance + yDistance * yDistance;
                if (distanceSquared >= nearestDistanceSquared) continue;

                nearestMeteor = meteor;
                nearestDistanceSquared = distanceSquared;
            }

            return nearestMeteor;
        }

        public MeteorInstance FindRandomMeteorInRange(
            Position2D position,
            float range,
            HashSet<int> excludedMeteorIds = null)
        {
            MeteorInstance selectedMeteor = null;
            int candidateCount = 0;
            double rangeSquared = (double)range * range;

            for (int i = 0; i < meteors.Length; i++)
            {
                MeteorInstance meteor = meteors[i];
                if (meteor.IsDestroyed ||
                    (excludedMeteorIds != null && excludedMeteorIds.Contains(meteor.Id)))
                {
                    continue;
                }

                double xDistance = meteor.Position.X - position.X;
                double yDistance = meteor.Position.Y - position.Y;
                if (xDistance * xDistance + yDistance * yDistance > rangeSquared) continue;

                candidateCount++;
                if (random.Next(candidateCount) == 0) selectedMeteor = meteor;
            }

            return selectedMeteor;
        }

        public MeteorInstance FindNearestMeteorInRange(
            Position2D position,
            float range,
            HashSet<int> excludedMeteorIds = null)
        {
            MeteorInstance nearestMeteor = null;
            double nearestDistanceSquared = (double)range * range;

            for (int i = 0; i < meteors.Length; i++)
            {
                MeteorInstance meteor = meteors[i];
                if (meteor.IsDestroyed ||
                    (excludedMeteorIds != null && excludedMeteorIds.Contains(meteor.Id)))
                {
                    continue;
                }

                double xDistance = meteor.Position.X - position.X;
                double yDistance = meteor.Position.Y - position.Y;
                double distanceSquared = xDistance * xDistance + yDistance * yDistance;
                if (distanceSquared > nearestDistanceSquared) continue;

                nearestMeteor = meteor;
                nearestDistanceSquared = distanceSquared;
            }

            return nearestMeteor;
        }

        public bool DamageMeteor(int meteorId, int damage)
        {
            if (GameCore.IsPrestiging) return false;
            damageDepth++;
            try
            {
                MeteorInstance meteor = GetMeteor(meteorId);
                if (!meteor.TakeDamage(damage)) return false;

                remainingMeteorCount--;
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
            var changed = new bool[meteors.Length];
            for (int i = 0; i < meteors.Length; i++)
            {
                changed[i] = meteors[i].RefreshGravity(center, reduction);
            }

            for (int i = 0; i < meteors.Length; i++)
            {
                if (changed[i]) meteors[i].NotifyGravityUpdated();
            }
        }

        internal void LoadLevelData(LevelData levelData)
        {
            if (levelData == null) throw new ArgumentNullException(nameof(levelData));

            meteors = new MeteorInstance[levelData.MeteorCount];
            for (int i = 0; i < meteors.Length; i++)
            {
                meteors[i] = new MeteorInstance(
                    levelData.GetMeteor(i),
                    levelData.GravityFieldPosition,
                    GameCore.PlayerSystem.PlayerInstance.GravityReduction);
            }

            remainingMeteorCount = meteors.Length;
        }

        internal void Loop(float deltaTime)
        {
            for (int i = 0; i < meteors.Length; i++)
            {
                meteors[i].Loop(deltaTime, GameCore.LevelSystem.LevelData.GravityFieldPosition);
            }
        }
    }
}
