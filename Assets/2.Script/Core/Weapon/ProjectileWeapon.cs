using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Projectile
{
    public abstract class ProjectileWeapon : BaseWeapon
    {
        public readonly struct ProjectileSettings
        {
            public float Range { get; }
            public float Speed { get; }

            public ProjectileSettings(float range, float speed)
            {
                Range = range;
                Speed = speed;
            }
        }

        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly ProjectileSettings projectileSettings;

        public override float EngagementRange => projectileSettings.Range;
        protected override float ExplosionRadius { get; }
        protected virtual bool ContinueAfterTargetDestroyed => false;

        protected ProjectileWeapon(
            GameCore gameCore,
            PlayerInstance player,
            IWeaponData definition,
            ProjectileSettings projectileSettings,
            float explosionRadius)
            : base(gameCore, player, definition)
        {
            this.projectileSettings = projectileSettings;
            ExplosionRadius = explosionRadius;
        }

        public override void Loop(float deltaTime)
        {
            UpdateCooldown(deltaTime);
            UpdateProjectiles(deltaTime);
            SelectRandomTarget(projectileSettings.Range);

            if (Definition.Common.Delay > 0f && !CanAttack) return;

            MeteorInstance target = CurrentTarget;
            if (target == null || target.IsDestroyed) return;

            double xDistance = target.Position.X - Player.Position.X;
            double yDistance = target.Position.Y - Player.Position.Y;
            double distanceSquared = xDistance * xDistance + yDistance * yDistance;
            double rangeSquared = (double)projectileSettings.Range * projectileSettings.Range;
            if (distanceSquared == 0d ||
                distanceSquared > rangeSquared ||
                !TryAttack())
            {
                return;
            }

            var projectile = new Projectile(
                GetNextInstanceId(),
                target.Id,
                Player.Position,
                target.Position);
            projectiles.Add(projectile);
            RaiseEffect(
                WeaponEffectEventType.ProjectileLaunched,
                projectile.Id,
                target.Id,
                projectile.Position,
                projectile.TargetPosition,
                projectile.DirectionX,
                projectile.DirectionY);
            GameCore.PlayerSystem.NotifyWeaponAttacked(
                target.Id,
                Player.Position,
                target.Position,
                Definition.Common.Id);
        }

        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = projectiles[i];
                MeteorInstance target = GameCore.MeteorSystem.GetMeteor(projectile.TargetMeteorId);
                bool targetDestroyed = target.IsDestroyed;
                if (targetDestroyed && !ContinueAfterTargetDestroyed)
                {
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileExpired,
                        projectile.Id,
                        projectile.TargetMeteorId,
                        projectile.Position,
                        projectile.TargetPosition,
                        projectile.DirectionX,
                        projectile.DirectionY);
                    projectiles.RemoveAt(i);
                    continue;
                }

                Position2D startPosition = projectile.Position;
                Position2D targetPosition = targetDestroyed
                    ? target.DestroyedPosition
                    : target.Position;
                Position2D endPosition = projectile.Advance(
                    deltaTime,
                    projectileSettings.Speed,
                    targetPosition);

                if (projectile.Progress >= 1f)
                {
                    var damagedMeteorIds = new HashSet<int>();
                    var hitMeteors = new List<WeaponMeteorHitInfo>();
                    var chainLinks = new List<WeaponChainLinkInfo>();
                    Position2D impactPosition = projectile.TargetPosition;
                    if (targetDestroyed)
                    {
                        ResolveExplosion(
                            impactPosition,
                            ExplosionRadius,
                            damagedMeteorIds,
                            hitMeteors);
                    }
                    else
                    {
                        ResolveImpact(
                            impactPosition,
                            target,
                            damagedMeteorIds,
                            hitMeteors,
                            chainLinks);
                    }
                    projectile.SetPosition(impactPosition);
                    Position2D eventTargetPosition = targetDestroyed
                        ? impactPosition
                        : target.Position;
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileHit,
                        projectile.Id,
                        target.Id,
                        impactPosition,
                        eventTargetPosition,
                        projectile.DirectionX,
                        projectile.DirectionY,
                        CreateAttackInfo(
                            target.Id,
                            impactPosition,
                            ExplosionRadius,
                            0f,
                            hitMeteors,
                            chainLinks));
                    projectiles.RemoveAt(i);
                    continue;
                }

                if (startPosition.X != endPosition.X || startPosition.Y != endPosition.Y)
                {
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileMoved,
                        projectile.Id,
                        projectile.TargetMeteorId,
                        projectile.Position,
                        projectile.TargetPosition,
                        projectile.DirectionX,
                        projectile.DirectionY);
                }
            }
        }

        private class Projectile
        {
            private float directionX;
            private float directionY;
            private readonly Position2D startPosition;
            private readonly double travelDistance;

            public int Id { get; private set; }
            public int TargetMeteorId { get; private set; }
            public Position2D Position { get; private set; }
            public Position2D TargetPosition { get; private set; }
            public float DirectionX => directionX;
            public float DirectionY => directionY;
            public float Progress { get; private set; }

            public Projectile(
                int id,
                int targetMeteorId,
                Position2D startPosition,
                Position2D targetPosition)
            {
                double xDistance = targetPosition.X - startPosition.X;
                double yDistance = targetPosition.Y - startPosition.Y;
                double distance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);

                Id = id;
                TargetMeteorId = targetMeteorId;
                this.startPosition = startPosition;
                Position = startPosition;
                TargetPosition = targetPosition;
                travelDistance = distance;
                directionX = distance > 0d ? (float)(xDistance / distance) : 0f;
                directionY = distance > 0d ? (float)(yDistance / distance) : 0f;
            }

            public Position2D Advance(float deltaTime, float speed, Position2D targetPosition)
            {
                Position2D previousPosition = Position;
                TargetPosition = targetPosition;

                if (travelDistance <= 0d)
                {
                    Progress = 1f;
                    Position = TargetPosition;
                    UpdateDirection(previousPosition, Position);
                    return Position;
                }

                Progress = (float)Math.Min(1d, Progress + speed * deltaTime / travelDistance);
                Position = Lerp(startPosition, TargetPosition, Progress);
                UpdateDirection(previousPosition, Position);
                return Position;
            }

            private void UpdateDirection(Position2D from, Position2D to)
            {
                double xDistance = to.X - from.X;
                double yDistance = to.Y - from.Y;
                double distance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);
                if (distance <= 0d) return;

                directionX = (float)(xDistance / distance);
                directionY = (float)(yDistance / distance);
            }

            private static Position2D Lerp(Position2D from, Position2D to, float progress)
            {
                return new Position2D(
                    from.X + (to.X - from.X) * progress,
                    from.Y + (to.Y - from.Y) * progress);
            }

            public void SetPosition(Position2D position)
            {
                Position = position;
            }
        }
    }
}
