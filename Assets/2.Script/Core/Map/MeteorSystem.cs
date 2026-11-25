using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Level;

namespace SpaceCleaner.Core.Map
{
    public class MeteorSystem
    {
        private readonly MeteorInstance[] meteors;
        private readonly Random random = new Random();

        public GameCore GameCore { get; private set; }
        public int MeteorCount => meteors.Length;

        public event Action<MeteorInstance> MeteorDestroyed;

        public MeteorSystem(GameCore gameCore)
        {
            GameCore = gameCore;

            LevelData levelData = GameCore.LevelSystem.LevelData;
            meteors = new MeteorInstance[levelData.MeteorCount];
            for (int i = 0; i < meteors.Length; i++)
            {
                meteors[i] = new MeteorInstance(levelData.GetMeteor(i), levelData.GravityFieldPosition);
            }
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
            MeteorInstance meteor = GetMeteor(meteorId);
            if (!meteor.TakeDamage(damage)) return false;

            MeteorDestroyed?.Invoke(meteor);
            return true;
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
