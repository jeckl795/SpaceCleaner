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
        protected override float ExplosionRadius => weaponData.ExplosionRadius;

        public DeployWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            SelectRandomTarget(weaponData.Range);
            UpdateCooldown(deltaTime);
            UpdateDeployables();

            if (!Player.IsMoving ||
                deployables.Count >= weaponData.MaxDeployables ||
                !TryAttack())
            {
                return;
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
        }

        private void UpdateDeployables()
        {
            for (int i = deployables.Count - 1; i >= 0; i--)
            {
                Deployable deployable = deployables[i];
                MeteorInstance hitMeteor = GameCore.MeteorSystem.FindRandomMeteorInRange(
                    deployable.Position,
                    weaponData.TriggerRadius);
                if (hitMeteor == null) continue;

                var damagedMeteorIds = new HashSet<int>();
                var hitMeteors = new List<WeaponMeteorHitInfo>();
                var chainLinks = new List<WeaponChainLinkInfo>();
                ResolveImpact(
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
