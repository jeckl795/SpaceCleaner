using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Deploy
{
    public class DeployWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float TriggerRadius { get; }
            public int MaxDeployables { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Deployable;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float triggerRadius,
                int maxDeployables,
                float explosionRadius)
            {
                Common = common;
                Range = range;
                TriggerRadius = triggerRadius;
                MaxDeployables = maxDeployables;
                ExplosionRadius = explosionRadius;
            }
        }

        private readonly List<Deployable> deployables = new List<Deployable>();
        private readonly WeaponData weaponData;

        public override float EngagementRange => weaponData.Range;

        public DeployWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            UpdateDeployables();
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            for (int i = 0; i < deployables.Count; i++)
            {
                Deployable deployable = deployables[i];
                RaiseEffect(
                    WeaponEffectEventType.DeployableExpired,
                    deployable.Id,
                    -1,
                    deployable.Position,
                    deployable.Position);
            }

            deployables.Clear();
            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            for (int i = 0; i < deployables.Count; i++)
                RaiseEffect(WeaponEffectEventType.DeployablePlaced, deployables[i].Id, -1,
                    deployables[i].Position, deployables[i].Position);
        }

        protected override bool Shoot()
        {
            if (!Player.IsMoving || deployables.Count >= weaponData.MaxDeployables)
            {
                return false;
            }

            var deployable = new Deployable(
                GetNextInstanceId(),
                Player.Position);
            deployables.Add(deployable);
            RaiseEffect(
                WeaponEffectEventType.DeployablePlaced,
                deployable.Id,
                -1,
                deployable.Position,
                deployable.Position);
            return true;
        }

        private void UpdateDeployables()
        {
            for (int i = deployables.Count - 1; i >= 0; i--)
            {
                Deployable deployable = deployables[i];
                MeteorInstance hitMeteor = GameCore.MeteorSystem.FindRandomMeteorInRange(
                    deployable.Position, weaponData.TriggerRadius);
                if (hitMeteor == null) continue;

                var damagedMeteorIds = new HashSet<int>();
                var hitMeteors = new List<WeaponMeteorHitInfo>();
                var chainLinks = new List<WeaponChainLinkInfo>();
                ResolveDeployableImpact(
                    deployable.Position,
                    hitMeteor,
                    damagedMeteorIds,
                    hitMeteors,
                    chainLinks);
                RaiseEffect(
                    WeaponEffectEventType.DeployableTriggered,
                    deployable.Id,
                    hitMeteor.Id,
                    deployable.Position,
                    hitMeteor.Position,
                    attackInfo: CreateAttackInfo(
                        hitMeteor.Id,
                        deployable.Position,
                        weaponData.ExplosionRadius,
                        0f,
                        hitMeteors,
                        chainLinks));
                deployables.RemoveAt(i);
            }
        }

        protected override void SelectTarget()
        {
            if (CurrentTarget != null &&
                !CurrentTarget.IsDestroyed &&
                IsWithinRange(CurrentTarget, weaponData.Range))
            {
                return;
            }

            CurrentTarget = GameCore.MeteorSystem.FindRandomMeteorInRange(
                Player.Position,
                weaponData.Range);
        }

        private void ResolveDeployableImpact(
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

        private class Deployable
        {
            public int Id { get; private set; }
            public Position2D Position { get; private set; }

            public Deployable(int id, Position2D position)
            {
                Id = id;
                Position = position;
            }
        }
    }
}
