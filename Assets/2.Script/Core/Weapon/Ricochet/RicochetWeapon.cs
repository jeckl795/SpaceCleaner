using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Ricochet
{
    public class RicochetWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float Speed { get; }
            public float BounceRange { get; }
            public int MaxBounces { get; }
            public WeaponType Type => WeaponType.Ricochet;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float speed,
                float bounceRange,
                int maxBounces)
            {
                Common = common;
                Range = range;
                Speed = speed;
                BounceRange = bounceRange;
                MaxBounces = maxBounces;
            }
        }

        private sealed class RicochetProjectile
        {
            public int InstanceId;
            public int InitialTargetId;
            public int TargetMeteorId;
            public MeteorInstance Target;
            public Position2D TargetPosition;
            public int LastTargetMeteorId = -1;
            public int RemainingBounces;
            public Position2D Position;
            public readonly HashSet<int> HitMeteorIds = new HashSet<int>();
            public readonly List<WeaponMeteorHitInfo> HitMeteors = new List<WeaponMeteorHitInfo>();
            public readonly List<WeaponChainLinkInfo> ChainLinks = new List<WeaponChainLinkInfo>();

            public void SetTarget(MeteorInstance target)
            {
                DetachTarget();
                Target = target;
                TargetMeteorId = target.Id;
                TargetPosition = target.Position;
                target.Destroyed += OnTargetDestroyed;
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
            }
        }

        private readonly WeaponData weaponData;
        private readonly List<RicochetProjectile> projectiles = new List<RicochetProjectile>();

        public override float EngagementRange => weaponData.Range;

        public RicochetWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            UpdateProjectiles(deltaTime);
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            for (int i = 0; i < projectiles.Count; i++)
            {
                RicochetProjectile projectile = projectiles[i];
                projectile.DetachTarget();
                RaiseEffect(
                    WeaponEffectEventType.ProjectileExpired,
                    projectile.InstanceId,
                    projectile.TargetMeteorId,
                    projectile.Position,
                    projectile.Position);
            }

            projectiles.Clear();
            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            for (int i = 0; i < projectiles.Count; i++)
            {
                RicochetProjectile projectile = projectiles[i];
                Position2D destination = projectile.Target == null ? projectile.TargetPosition : projectile.Target.Position;
                RaiseEffect(WeaponEffectEventType.ProjectileLaunched, projectile.InstanceId, projectile.TargetMeteorId,
                    projectile.Position, destination, destination.X - projectile.Position.X, destination.Y - projectile.Position.Y);
            }
        }

        protected override bool Shoot()
        {
            MeteorInstance target = CurrentTarget;
            if (target == null || target.IsDestroyed || !IsWithinRange(target, weaponData.Range))
            {
                return false;
            }

            var projectile = new RicochetProjectile
            {
                InstanceId = GetNextInstanceId(),
                InitialTargetId = target.Id,
                RemainingBounces = Math.Max(0, weaponData.MaxBounces),
                Position = Player.Position
            };
            projectile.SetTarget(target);
            projectiles.Add(projectile);

            RaiseEffect(
                WeaponEffectEventType.ProjectileLaunched,
                projectile.InstanceId,
                target.Id,
                projectile.Position,
                target.Position,
                target.Position.X - projectile.Position.X,
                target.Position.Y - projectile.Position.Y);
            return true;
        }

        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                if (UpdateProjectile(projectiles[i], deltaTime))
                {
                    projectiles.RemoveAt(i);
                }
            }
        }

        private bool UpdateProjectile(RicochetProjectile projectile, float deltaTime)
        {
            MeteorInstance target = projectile.Target;
            Position2D destination = target == null ? projectile.TargetPosition : target.Position;
            projectile.TargetPosition = destination;
            Position2D previousPosition = projectile.Position;
            projectile.Position = MoveTowards(
                projectile.Position,
                destination,
                weaponData.Speed * deltaTime);

            RaiseEffect(
                WeaponEffectEventType.ProjectileMoved,
                projectile.InstanceId,
                projectile.TargetMeteorId,
                projectile.Position,
                destination,
                projectile.Position.X - previousPosition.X,
                projectile.Position.Y - previousPosition.Y);

            if (!IsAtPosition(projectile.Position, destination)) return false;

            projectile.DetachTarget();
            if (projectile.HitMeteorIds.Add(projectile.TargetMeteorId) && target != null && !target.IsDestroyed)
            {
                ApplyDamage(target, projectile.HitMeteors);
            }

            projectile.LastTargetMeteorId = projectile.TargetMeteorId;
            if (projectile.RemainingBounces > 0)
            {
                MeteorInstance nextTarget = GameCore.MeteorSystem.FindNearestMeteorInRange(
                    projectile.Position,
                    weaponData.BounceRange,
                    projectile.HitMeteorIds);
                if (nextTarget != null)
                {
                    projectile.ChainLinks.Add(new WeaponChainLinkInfo(
                        projectile.LastTargetMeteorId,
                        nextTarget.Id,
                        projectile.Position,
                        nextTarget.Position));
                    projectile.SetTarget(nextTarget);
                    projectile.RemainingBounces--;
                    return false;
                }
            }

            if (IsAwakened)
            {
                var explosionTargets = FindMeteorsInRange(projectile.Position, 1.5f);
                for (int i = 0; i < explosionTargets.Count; i++)
                    ApplyDamage(explosionTargets[i], projectile.HitMeteors);
            }

            RaiseEffect(
                WeaponEffectEventType.ProjectileHit,
                projectile.InstanceId,
                projectile.TargetMeteorId,
                projectile.Position,
                destination,
                attackInfo: CreateAttackInfo(
                    projectile.InitialTargetId,
                    projectile.Position,
                    IsAwakened ? 1.5f : 0f,
                    0f,
                    projectile.HitMeteors,
                    projectile.ChainLinks));
            return true;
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
