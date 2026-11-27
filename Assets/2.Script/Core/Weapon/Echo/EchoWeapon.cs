using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Echo
{
    public class EchoWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float EchoDelay { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Echo;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float echoDelay,
                float explosionRadius)
            {
                Common = common;
                Range = range;
                EchoDelay = echoDelay;
                ExplosionRadius = explosionRadius;
            }
        }

        private sealed class EchoCharge
        {
            public int InstanceId;
            public int TargetMeteorId;
            public float RemainingTime;
            public Position2D Position;
            public MeteorInstance Target;
        }

        private readonly WeaponData weaponData;
        private readonly List<EchoCharge> charges = new List<EchoCharge>();

        public override float EngagementRange => weaponData.Range;

        public EchoWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        public override void Loop(float deltaTime)
        {
            UpdateCharges(deltaTime);
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            for (int i = 0; i < charges.Count; i++)
            {
                EchoCharge charge = charges[i];
                RaiseEffect(
                    WeaponEffectEventType.DeployableExpired,
                    charge.InstanceId,
                    charge.TargetMeteorId,
                    charge.Position,
                    charge.Position);
            }

            charges.Clear();
            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            for (int i = 0; i < charges.Count; i++)
                RaiseEffect(WeaponEffectEventType.DeployablePlaced, charges[i].InstanceId, charges[i].TargetMeteorId,
                    charges[i].Position, charges[i].Position);
        }

        protected override bool Shoot()
        {
            MeteorInstance target = CurrentTarget;
            if (target == null || target.IsDestroyed || !IsWithinRange(target, weaponData.Range))
            {
                return false;
            }

            var charge = new EchoCharge
            {
                InstanceId = GetNextInstanceId(),
                TargetMeteorId = target.Id,
                RemainingTime = Math.Max(0f, weaponData.EchoDelay),
                Position = target.Position,
                Target = IsAwakened ? target : null
            };
            charges.Add(charge);
            RaiseEffect(
                WeaponEffectEventType.DeployablePlaced,
                charge.InstanceId,
                charge.TargetMeteorId,
                charge.Position,
                charge.Position);
            return true;
        }

        private void UpdateCharges(float deltaTime)
        {
            for (int i = charges.Count - 1; i >= 0; i--)
            {
                EchoCharge charge = charges[i];
                if (charge.Target != null)
                {
                    Position2D position = charge.Target.Position;
                    if (position.X != charge.Position.X || position.Y != charge.Position.Y)
                    {
                        charge.Position = position;
                        RaiseEffect(WeaponEffectEventType.DeployableMoved, charge.InstanceId,
                            charge.TargetMeteorId, position, position);
                    }
                }
                charge.RemainingTime -= deltaTime;
                if (charge.RemainingTime > 0f) continue;

                List<MeteorInstance> targets = FindMeteorsInRange(
                    charge.Position,
                    weaponData.ExplosionRadius);
                var hitMeteorIds = new HashSet<int>();
                var hitMeteors = new List<WeaponMeteorHitInfo>();
                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                {
                    ApplyDamageOnce(targets[targetIndex], hitMeteorIds, hitMeteors);
                }

                RaiseEffect(
                    WeaponEffectEventType.DeployableTriggered,
                    charge.InstanceId,
                    charge.TargetMeteorId,
                    charge.Position,
                    charge.Position,
                    attackInfo: CreateAttackInfo(
                        charge.TargetMeteorId,
                        charge.Position,
                        weaponData.ExplosionRadius,
                        0f,
                        hitMeteors,
                        new List<WeaponChainLinkInfo>()));
                charges.RemoveAt(i);
            }
        }
    }
}
