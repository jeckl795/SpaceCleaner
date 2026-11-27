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
        private readonly List<(Position2D position, float remaining)> echoes =
            new List<(Position2D position, float remaining)>();

        public override float EngagementRange => weaponData.AreaRadius;
        protected override bool RequiresTarget => false;

        public AreaWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            for (int i = echoes.Count - 1; i >= 0; i--)
            {
                var echo = echoes[i];
                echo.remaining -= deltaTime;
                if (echo.remaining > 0f)
                {
                    echoes[i] = echo;
                    continue;
                }

                echoes.RemoveAt(i);
                float radius = weaponData.AreaRadius * 0.75f;
                var targets = FindMeteorsInRange(echo.position, radius);
                var hits = new List<WeaponMeteorHitInfo>();
                for (int j = 0; j < targets.Count; j++) ApplyDamage(targets[j], hits, 0.5d);
                RaiseEffect(WeaponEffectEventType.AreaAttack, -1, -1, echo.position, echo.position,
                    attackInfo: CreateAttackInfo(-1, echo.position, 0f, radius, hits,
                        new List<WeaponChainLinkInfo>()));
            }
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            echoes.Clear();
            base.OnLevelChanged();
        }

        protected override bool Shoot()
        {
            List<MeteorInstance> targets = FindMeteorsInRange(Player.Position, weaponData.AreaRadius);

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
            if (IsAwakened) echoes.Add((Player.Position, 0.5f));
            return true;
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
