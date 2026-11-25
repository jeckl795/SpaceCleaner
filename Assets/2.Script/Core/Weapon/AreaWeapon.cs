using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Area
{
    public class AreaWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float AreaRadius { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Area;

            public WeaponData(
                WeaponCommonData common,
                float areaRadius,
                float explosionRadius)
            {
                Common = common;
                AreaRadius = areaRadius;
                ExplosionRadius = explosionRadius;
            }
        }

        private readonly WeaponData weaponData;

        public override float EngagementRange => weaponData.AreaRadius;

        public AreaWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        protected override bool Shoot()
        {
            List<MeteorInstance> targets = FindMeteorsInRange(Player.Position, weaponData.AreaRadius);
            if (targets.Count == 0) return false;

            var damagedMeteorIds = new HashSet<int>();
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            var chainLinks = new List<WeaponChainLinkInfo>();
            for (int i = 0; i < targets.Count; i++)
            {
                ResolveAreaImpact(
                    targets[i].Position,
                    targets[i],
                    damagedMeteorIds,
                    hitMeteors,
                    chainLinks);
            }

            RaiseEffect(
                WeaponEffectEventType.AreaAttack,
                -1,
                -1,
                Player.Position,
                Player.Position,
                attackInfo: CreateAttackInfo(
                    -1,
                    Player.Position,
                    weaponData.ExplosionRadius,
                    weaponData.AreaRadius,
                    hitMeteors,
                    chainLinks));
            return true;
        }

        protected override void SelectTarget()
        {
            if (CurrentTarget != null &&
                !CurrentTarget.IsDestroyed &&
                IsWithinRange(CurrentTarget, weaponData.AreaRadius))
            {
                return;
            }

            CurrentTarget = GameCore.MeteorSystem.FindRandomMeteorInRange(
                Player.Position,
                weaponData.AreaRadius);
        }

        private void ResolveAreaImpact(
            Position2D impactPosition,
            MeteorInstance primaryTarget,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors,
            List<WeaponChainLinkInfo> chainLinks)
        {
            if (primaryTarget.IsDestroyed || !damagedMeteorIds.Add(primaryTarget.Id)) return;

            ApplyDamage(primaryTarget, hitMeteors);
            if (weaponData.ExplosionRadius <= 0f) return;

            List<MeteorInstance> explosionTargets = FindMeteorsInRange(
                impactPosition,
                weaponData.ExplosionRadius);
            for (int i = 0; i < explosionTargets.Count; i++)
            {
                ApplyDamageOnce(explosionTargets[i], damagedMeteorIds, hitMeteors);
            }
        }
    }
}
