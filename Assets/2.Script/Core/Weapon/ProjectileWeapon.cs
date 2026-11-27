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
        protected abstract bool ContinueAfterTargetDestroyed { get; }
        protected virtual bool HasFlightTicks => false;
        protected virtual void OnProjectileFlightTick(int instanceId, int targetMeteorId, Position2D position) { }

        protected ProjectileWeapon(
            GameCore gameCore,
            PlayerInstance player,
            IWeaponData definition,
            ProjectileSettings projectileSettings)
            : base(gameCore, player, definition)
        {
            this.projectileSettings = projectileSettings;
        }

        protected abstract WeaponAttackInfo OnFinishedProjectile(
            int targetMeteorId,
            MeteorInstance target,
            bool targetDestroyed,
            Position2D impactPosition);

        public override void Loop(float deltaTime)
        {
            UpdateProjectiles(deltaTime);
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            for (int i = 0; i < projectiles.Count; i++)
            {
                Projectile projectile = projectiles[i];
                projectile.DetachTarget();
                if (!projectile.Expired)
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileExpired,
                        projectile.Id,
                        projectile.TargetMeteorId,
                        projectile.Position,
                        projectile.TargetPosition,
                        projectile.DirectionX,
                        projectile.DirectionY);
            }

            projectiles.Clear();
            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            for (int i = 0; i < projectiles.Count; i++)
            {
                Projectile projectile = projectiles[i];
                if (projectile.Expired) continue;
                RaiseEffect(WeaponEffectEventType.ProjectileLaunched, projectile.Id, projectile.TargetMeteorId,
                    projectile.Position, projectile.TargetPosition, projectile.DirectionX, projectile.DirectionY);
            }
        }

        protected override bool Shoot()
        {
            MeteorInstance target = CurrentTarget;
            if (target == null || target.IsDestroyed) return false;

            double xDistance = target.Position.X - Player.Position.X;
            double yDistance = target.Position.Y - Player.Position.Y;
            double distanceSquared = xDistance * xDistance + yDistance * yDistance;
            if (distanceSquared == 0d ||
                !IsWithinRange(target, projectileSettings.Range))
            {
                return false;
            }

            var projectile = new Projectile(
                this,
                GetNextInstanceId(),
                target,
                Player.Position);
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
            return true;
        }

        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = projectiles[i];
                if (projectile.Expired)
                {
                    projectiles.RemoveAt(i);
                    continue;
                }

                MeteorInstance target = projectile.Target;
                bool targetDestroyed = target == null;
                Position2D startPosition = projectile.Position;
                float startProgress = projectile.Progress;
                Position2D targetPosition = targetDestroyed
                    ? projectile.TargetPosition
                    : target.Position;
                Position2D endPosition = projectile.Advance(
                    deltaTime,
                    projectileSettings.Speed,
                    targetPosition);

                if (HasFlightTicks && projectileSettings.Speed > 0f)
                {
                    float movementTime = (float)((projectile.Progress - startProgress) *
                        projectile.TravelDistance / projectileSettings.Speed);
                    float elapsed = 0f;
                    while (projectile.FlightTickRemaining <= movementTime - elapsed)
                    {
                        elapsed += projectile.FlightTickRemaining;
                        float t = movementTime > 0f ? elapsed / movementTime : 0f;
                        var tickPosition = new Position2D(
                            startPosition.X + (endPosition.X - startPosition.X) * t,
                            startPosition.Y + (endPosition.Y - startPosition.Y) * t);
                        OnProjectileFlightTick(projectile.Id, projectile.TargetMeteorId, tickPosition);
                        projectile.FlightTickRemaining = 1f;
                    }
                    projectile.FlightTickRemaining -= movementTime - elapsed;
                    target = projectile.Target;
                    targetDestroyed = target == null;
                }

                if (projectile.Progress >= 1f)
                {
                    Position2D impactPosition = projectile.TargetPosition;
                    projectile.DetachTarget();
                    WeaponAttackInfo attackInfo = OnFinishedProjectile(
                        projectile.TargetMeteorId,
                        target,
                        targetDestroyed,
                        impactPosition);
                    projectile.SetPosition(impactPosition);
                    Position2D eventTargetPosition = targetDestroyed
                        ? impactPosition
                        : target.Position;
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileHit,
                        projectile.Id,
                        projectile.TargetMeteorId,
                        impactPosition,
                        eventTargetPosition,
                        projectile.DirectionX,
                        projectile.DirectionY,
                        attackInfo);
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
            private readonly ProjectileWeapon weapon;
            private readonly Position2D startPosition;
            private readonly double travelDistance;

            public int Id { get; private set; }
            public int TargetMeteorId { get; private set; }
            public MeteorInstance Target { get; private set; }
            public bool Expired { get; private set; }
            public Position2D Position { get; private set; }
            public Position2D TargetPosition { get; private set; }
            public float DirectionX => directionX;
            public float DirectionY => directionY;
            public float Progress { get; private set; }
            public double TravelDistance => travelDistance;
            public float FlightTickRemaining = 1f;

            public Projectile(
                ProjectileWeapon weapon,
                int id,
                MeteorInstance target,
                Position2D startPosition)
            {
                Position2D targetPosition = target.Position;
                double xDistance = targetPosition.X - startPosition.X;
                double yDistance = targetPosition.Y - startPosition.Y;
                double distance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);

                this.weapon = weapon;
                Id = id;
                TargetMeteorId = target.Id;
                Target = target;
                target.Destroyed += OnTargetDestroyed;
                this.startPosition = startPosition;
                Position = startPosition;
                TargetPosition = targetPosition;
                travelDistance = distance;
                directionX = distance > 0d ? (float)(xDistance / distance) : 0f;
                directionY = distance > 0d ? (float)(yDistance / distance) : 0f;
            }

            public void DetachTarget()
            {
                if (Target == null) return;
                Target.Destroyed -= OnTargetDestroyed;
                Target = null;
            }

            private void OnTargetDestroyed(MeteorInstance meteor)
            {
                TargetPosition = meteor.Position;
                DetachTarget();
                if (weapon.ContinueAfterTargetDestroyed) return;

                Expired = true;
                weapon.RaiseEffect(
                    WeaponEffectEventType.ProjectileExpired,
                    Id,
                    TargetMeteorId,
                    Position,
                    TargetPosition,
                    directionX,
                    directionY);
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
