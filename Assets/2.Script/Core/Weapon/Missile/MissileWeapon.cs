using System.Collections.Generic;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon.Projectile;

namespace SpaceCleaner.Core.Weapon.Missile
{
    public class MissileWeapon : ProjectileWeapon
    {
        private readonly float explosionRadius;

        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public ProjectileWeapon.ProjectileSettings Projectile { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Missile;

            public WeaponData(
                WeaponCommonData common,
                ProjectileWeapon.ProjectileSettings projectile,
                float explosionRadius)
            {
                Common = common;
                Projectile = projectile;
                ExplosionRadius = explosionRadius;
            }
        }

        public MissileWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition, definition.Projectile)
        {
            explosionRadius = definition.ExplosionRadius;
        }

        protected override bool ContinueAfterTargetDestroyed => true;
        protected override bool HasFlightTicks => IsAwakened;

        protected override void OnProjectileFlightTick(int instanceId, int targetMeteorId, Position2D position)
        {
            var targets = FindMeteorsInRange(position, 1f);
            var hits = new List<WeaponMeteorHitInfo>();
            for (int i = 0; i < targets.Count; i++) ApplyDamage(targets[i], hits, 0.3d);
            RaiseEffect(WeaponEffectEventType.ProjectileMoved, instanceId, targetMeteorId, position, position,
                attackInfo: CreateAttackInfo(targetMeteorId, position, 0f, 1f, hits,
                    new List<WeaponChainLinkInfo>()));
        }

        protected override void SelectTarget()
        {
            CurrentTarget = GameCore.MeteorSystem.FindRandomMeteorInRange(
                Player.Position,
                EngagementRange);
        }

        protected override WeaponAttackInfo OnFinishedProjectile(
            int targetMeteorId,
            MeteorInstance target,
            bool targetDestroyed,
            Position2D impactPosition)
        {
            var damagedMeteorIds = new HashSet<int>();
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            if (!targetDestroyed && !target.IsDestroyed &&
                damagedMeteorIds.Add(target.Id))
            {
                ApplyDamage(target, hitMeteors);
            }

            List<MeteorInstance> explosionTargets = FindMeteorsInRange(
                impactPosition,
                explosionRadius);
            for (int i = 0; i < explosionTargets.Count; i++)
            {
                ApplyDamageOnce(explosionTargets[i], damagedMeteorIds, hitMeteors);
            }

            return CreateAttackInfo(
                targetMeteorId,
                impactPosition,
                explosionRadius,
                0f,
                hitMeteors,
                new List<WeaponChainLinkInfo>());
        }
    }
}
