using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Lightning
{
    public class LightningWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public int ChainBranches { get; }
            public float ChainRange { get; }
            public int MaxChainTransfers { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Lightning;

            public WeaponData(
                WeaponCommonData common,
                float range,
                int chainBranches,
                float chainRange,
                int maxChainTransfers,
                float explosionRadius)
            {
                Common = common;
                Range = range;
                ChainBranches = chainBranches;
                ChainRange = chainRange;
                MaxChainTransfers = maxChainTransfers;
                ExplosionRadius = explosionRadius;
            }
        }

        private readonly WeaponData weaponData;

        public override float EngagementRange => weaponData.Range;
        protected override float ExplosionRadius => weaponData.ExplosionRadius;

        public LightningWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            SelectRandomTarget(weaponData.Range);
            UpdateCooldown(deltaTime);
            if (weaponData.Common.Delay > 0f && !CanAttack) return;

            MeteorInstance target = CurrentTarget;
            if (target == null || !TryAttack()) return;

            var damagedMeteorIds = new HashSet<int>();
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            var chainLinks = new List<WeaponChainLinkInfo>();
            ResolveImpact(
                target.Position,
                target,
                damagedMeteorIds,
                hitMeteors,
                chainLinks);

            RaiseEffect(
                WeaponEffectEventType.LightningAttack,
                GetNextInstanceId(),
                target.Id,
                Player.Position,
                target.Position,
                attackInfo: CreateAttackInfo(
                    target.Id,
                    target.Position,
                    weaponData.ExplosionRadius,
                    0f,
                    hitMeteors,
                    chainLinks));
        }

        protected override void ResolveImpact(
            Position2D impactPosition,
            MeteorInstance primaryTarget,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors,
            List<WeaponChainLinkInfo> chainLinks)
        {
            if (primaryTarget == null || primaryTarget.IsDestroyed ||
                !damagedMeteorIds.Add(primaryTarget.Id))
            {
                return;
            }

            ApplyDamage(primaryTarget, hitMeteors);
            ResolveChain(primaryTarget, damagedMeteorIds, hitMeteors, chainLinks);
            ResolveExplosion(impactPosition, weaponData.ExplosionRadius, damagedMeteorIds, hitMeteors);
        }

        private void ResolveChain(
            MeteorInstance primaryTarget,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors,
            List<WeaponChainLinkInfo> chainLinks)
        {
            int branchCount = System.Math.Min(
                weaponData.ChainBranches,
                GameCore.MeteorSystem.MeteorCount);
            var sourcePositions = new Position2D[branchCount];
            var sourceMeteorIds = new int[branchCount];
            var activeBranches = new bool[branchCount];

            for (int branch = 0; branch < branchCount; branch++)
            {
                sourcePositions[branch] = primaryTarget.Position;
                sourceMeteorIds[branch] = primaryTarget.Id;
                activeBranches[branch] = true;
            }

            for (int transfer = 0; transfer < weaponData.MaxChainTransfers; transfer++)
            {
                for (int branch = 0; branch < branchCount; branch++)
                {
                    if (!activeBranches[branch]) continue;

                    MeteorInstance nextTarget = GameCore.MeteorSystem.FindNearestMeteorInRange(
                        sourcePositions[branch],
                        weaponData.ChainRange,
                        damagedMeteorIds);
                    if (nextTarget == null)
                    {
                        activeBranches[branch] = false;
                        continue;
                    }

                    chainLinks.Add(new WeaponChainLinkInfo(
                        sourceMeteorIds[branch],
                        nextTarget.Id,
                        sourcePositions[branch],
                        nextTarget.Position));
                    ApplyDamageOnce(nextTarget, damagedMeteorIds, hitMeteors);
                    sourcePositions[branch] = nextTarget.Position;
                    sourceMeteorIds[branch] = nextTarget.Id;
                }
            }
        }
    }
}
