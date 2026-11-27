using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Boomerang
{
    public class BoomerangWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float Speed { get; }
            public float TravelDistance { get; }
            public float HitRadius { get; }
            public WeaponType Type => WeaponType.Boomerang;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float speed,
                float travelDistance,
                float hitRadius)
            {
                Common = common;
                Range = range;
                Speed = speed;
                TravelDistance = travelDistance;
                HitRadius = hitRadius;
            }
        }

        private sealed class Boomerang
        {
            public int InstanceId;
            public int TargetMeteorId;
            public Position2D Position;
            public Position2D OutboundDestination;
            public bool Returning;
            public readonly HashSet<int> OutboundHitMeteorIds = new HashSet<int>();
            public readonly HashSet<int> ReturnHitMeteorIds = new HashSet<int>();
        }

        private readonly WeaponData weaponData;
        private Boomerang activeBoomerang;

        public override float EngagementRange => weaponData.Range;

        public BoomerangWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            UpdateBoomerang(deltaTime);
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            if (activeBoomerang != null)
            {
                RaiseEffect(
                    WeaponEffectEventType.ProjectileExpired,
                    activeBoomerang.InstanceId,
                    activeBoomerang.TargetMeteorId,
                    activeBoomerang.Position,
                    activeBoomerang.Position);
                activeBoomerang = null;
            }

            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            if (activeBoomerang == null) return;
            Position2D destination = activeBoomerang.Returning ? Player.Position : activeBoomerang.OutboundDestination;
            RaiseEffect(WeaponEffectEventType.ProjectileLaunched, activeBoomerang.InstanceId,
                activeBoomerang.TargetMeteorId, activeBoomerang.Position, destination,
                destination.X - activeBoomerang.Position.X, destination.Y - activeBoomerang.Position.Y);
        }

        protected override bool Shoot()
        {
            if (activeBoomerang != null || CurrentTarget == null) return false;

            double directionX = CurrentTarget.Position.X - Player.Position.X;
            double directionY = CurrentTarget.Position.Y - Player.Position.Y;
            double directionLength = Math.Sqrt(directionX * directionX + directionY * directionY);
            if (directionLength <= 0d || weaponData.TravelDistance <= 0f) return false;

            Position2D destination = new Position2D(
                Player.Position.X + (float)(directionX / directionLength * weaponData.TravelDistance),
                Player.Position.Y + (float)(directionY / directionLength * weaponData.TravelDistance));
            activeBoomerang = new Boomerang
            {
                InstanceId = GetNextInstanceId(),
                TargetMeteorId = CurrentTarget.Id,
                Position = Player.Position,
                OutboundDestination = destination
            };

            RaiseEffect(
                WeaponEffectEventType.ProjectileLaunched,
                activeBoomerang.InstanceId,
                activeBoomerang.TargetMeteorId,
                activeBoomerang.Position,
                activeBoomerang.OutboundDestination,
                activeBoomerang.OutboundDestination.X - activeBoomerang.Position.X,
                activeBoomerang.OutboundDestination.Y - activeBoomerang.Position.Y);
            return true;
        }

        private void UpdateBoomerang(float deltaTime)
        {
            if (activeBoomerang == null) return;

            Position2D destination = activeBoomerang.Returning
                ? Player.Position
                : activeBoomerang.OutboundDestination;

            Position2D previousPosition = activeBoomerang.Position;
            Position2D nextPosition = MoveTowards(previousPosition, destination, weaponData.Speed * deltaTime);
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            HitMeteorsOnSegment(activeBoomerang, previousPosition, nextPosition, hitMeteors);
            activeBoomerang.Position = nextPosition;

            if (!activeBoomerang.Returning && IsAtPosition(nextPosition, destination))
            {
                activeBoomerang.Returning = true;
            }

            if (activeBoomerang.Returning && IsAtPosition(nextPosition, Player.Position))
            {
                RaiseEffect(
                    WeaponEffectEventType.ProjectileExpired,
                    activeBoomerang.InstanceId,
                    activeBoomerang.TargetMeteorId,
                    nextPosition,
                    Player.Position);
                activeBoomerang = null;
                return;
            }

            RaiseEffect(
                WeaponEffectEventType.ProjectileMoved,
                activeBoomerang.InstanceId,
                activeBoomerang.TargetMeteorId,
                nextPosition,
                destination,
                nextPosition.X - previousPosition.X,
                nextPosition.Y - previousPosition.Y,
                hitMeteors.Count == 0
                    ? null
                    : CreateAttackInfo(
                        activeBoomerang.TargetMeteorId,
                        nextPosition,
                        0f,
                        0f,
                        hitMeteors,
                        new List<WeaponChainLinkInfo>()));
        }

        private void HitMeteorsOnSegment(
            Boomerang boomerang,
            Position2D segmentStart,
            Position2D segmentEnd,
            List<WeaponMeteorHitInfo> hitMeteors)
        {
            double segmentX = segmentEnd.X - segmentStart.X;
            double segmentY = segmentEnd.Y - segmentStart.Y;
            double segmentLengthSquared = segmentX * segmentX + segmentY * segmentY;
            double hitRadiusSquared = weaponData.HitRadius * weaponData.HitRadius;
            HashSet<int> hitMeteorIds = boomerang.Returning
                ? boomerang.ReturnHitMeteorIds
                : boomerang.OutboundHitMeteorIds;

            List<MeteorInstance> meteors = GameCore.MeteorSystem.FindMeteorCandidatesAlongSegment(
                segmentStart, segmentEnd, weaponData.HitRadius);
            for (int i = 0; i < meteors.Count;)
            {
                MeteorInstance meteor = meteors[i];
                if (meteor.IsDestroyed || hitMeteorIds.Contains(meteor.Id))
                {
                    i++;
                    continue;
                }

                double t = segmentLengthSquared <= 0d
                    ? 0d
                    : ((meteor.Position.X - segmentStart.X) * segmentX +
                       (meteor.Position.Y - segmentStart.Y) * segmentY) / segmentLengthSquared;
                t = Math.Max(0d, Math.Min(1d, t));
                double closestX = segmentStart.X + t * segmentX;
                double closestY = segmentStart.Y + t * segmentY;
                double xDistance = meteor.Position.X - closestX;
                double yDistance = meteor.Position.Y - closestY;
                if (xDistance * xDistance + yDistance * yDistance > hitRadiusSquared)
                {
                    i++;
                    continue;
                }

                hitMeteorIds.Add(meteor.Id);
                ApplyDamage(meteor, hitMeteors);
                if (IsAwakened && boomerang.Returning)
                {
                    var targets = FindMeteorsInRange(meteor.Position, 1f);
                    for (int j = 0; j < targets.Count; j++)
                    {
                        if (targets[j].Id == meteor.Id) continue;
                        ApplyDamage(targets[j], hitMeteors, 0.5d);
                    }
                }
                meteors = GameCore.MeteorSystem.FindMeteorCandidatesAlongSegment(
                    segmentStart, segmentEnd, weaponData.HitRadius);
                i = 0;
            }
        }

        private static Position2D MoveTowards(Position2D from, Position2D to, float distance)
        {
            double xDistance = to.X - from.X;
            double yDistance = to.Y - from.Y;
            double remainingDistance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);
            if (remainingDistance <= distance || remainingDistance <= 0d) return to;

            double ratio = distance / remainingDistance;
            return new Position2D(
                from.X + (float)(xDistance * ratio),
                from.Y + (float)(yDistance * ratio));
        }

        private static bool IsAtPosition(Position2D first, Position2D second)
        {
            double xDistance = first.X - second.X;
            double yDistance = first.Y - second.Y;
            return xDistance * xDistance + yDistance * yDistance <= 0.000001d;
        }
    }
}
