using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;

namespace SpaceCleaner.Core.Weapon
{
    public abstract class BaseWeapon
    {
        private float delayRemaining;

        public GameCore GameCore { get; private set; }
        public PlayerInstance Player { get; private set; }
        public IWeaponData Definition { get; private set; }
        public MeteorInstance CurrentTarget { get; protected set; }
        public int UpgradeLevel { get; private set; }
        public int Damage => CalculateDamage(Definition.Common.DamageCoefficient, UpgradeLevel);
        public long NextUpgradeCost => CalculateUpgradeCost(
            Definition.Common.BaseUpgradeCost,
            (long)UpgradeLevel + 1L);
        public virtual float EngagementRange => 0f;
        protected virtual bool RetargetWhenOutOfRange => true;
        protected virtual bool RequiresTarget => true;
        protected virtual float CooldownAfterShoot => Definition.Common.Delay;
        protected bool CanAttack => delayRemaining <= 0f;

        public event Action<BaseWeapon> Upgraded;

        protected BaseWeapon(GameCore gameCore, PlayerInstance player, IWeaponData definition)
        {
            GameCore = gameCore;
            Player = player;
            Definition = definition;
            delayRemaining = definition.Common.Delay;
        }

        public bool TryUpgrade()
        {
            if (UpgradeLevel == int.MaxValue ||
                !GameCore.TrySpendCurrency(NextUpgradeCost))
            {
                return false;
            }

            UpgradeLevel++;
            Upgraded?.Invoke(this);
            return true;
        }

        public static int GetPowerUpLevel(long upgradeLevel)
        {
            if (upgradeLevel < 10) return 0;
            if (upgradeLevel < 25) return 1;
            if (upgradeLevel < 50) return 2;
            if (upgradeLevel < 75) return 3;
            if (upgradeLevel < 100) return 4;
            return 5;
        }

        internal virtual void OnLevelChanged()
        {
            CurrentTarget = null;
        }

        public virtual void Loop(float deltaTime)
        {
            if (RequiresTarget && (CurrentTarget == null || CurrentTarget.IsDestroyed))
            {
                SelectTarget();
            }

            UpdateCooldown(deltaTime);
            if ((RequiresTarget && CurrentTarget == null) || !CanAttack) return;
            if (RequiresTarget &&
                RetargetWhenOutOfRange &&
                !IsWithinRange(CurrentTarget, EngagementRange))
            {
                SelectTarget();
                if (CurrentTarget == null ||
                    !IsWithinRange(CurrentTarget, EngagementRange))
                {
                    return;
                }
            }

            if (Shoot()) delayRemaining = CooldownAfterShoot;
        }

        protected virtual void SelectTarget()
        {
            CurrentTarget = GameCore.MeteorSystem.FindRandomMeteorInRange(
                Player.Position,
                EngagementRange);
        }

        protected abstract bool Shoot();

        protected void UpdateCooldown(float deltaTime)
        {
            delayRemaining = Math.Max(0f, delayRemaining - deltaTime);
        }

        protected bool IsWithinRange(MeteorInstance target, float range)
        {
            if (target == null) return false;

            double xDistance = target.Position.X - Player.Position.X;
            double yDistance = target.Position.Y - Player.Position.Y;
            return xDistance * xDistance + yDistance * yDistance <= (double)range * range;
        }

        protected int GetNextInstanceId()
        {
            return GameCore.WeaponSystem.GetNextInstanceId();
        }

        protected void RaiseEffect(
            WeaponEffectEventType eventType,
            int instanceId,
            int targetMeteorId,
            Position2D position,
            Position2D targetPosition,
            float directionX = 0f,
            float directionY = 0f,
            WeaponAttackInfo attackInfo = null)
        {
            GameCore.WeaponSystem.RaiseEffect(new WeaponEffectInfo(
                Definition,
                eventType,
                instanceId,
                targetMeteorId,
                position,
                targetPosition,
                directionX,
                directionY,
                attackInfo));
        }

        protected List<MeteorInstance> FindMeteorsInRange(Position2D position, float range)
        {
            var targets = new List<MeteorInstance>();
            double rangeSquared = (double)range * range;

            for (int i = 0; i < GameCore.MeteorSystem.MeteorCount; i++)
            {
                MeteorInstance meteor = GameCore.MeteorSystem.GetMeteor(i);
                if (meteor.IsDestroyed) continue;

                double xDistance = meteor.Position.X - position.X;
                double yDistance = meteor.Position.Y - position.Y;
                if (xDistance * xDistance + yDistance * yDistance <= rangeSquared)
                {
                    targets.Add(meteor);
                }
            }

            return targets;
        }

        protected void ApplyDamageOnce(
            MeteorInstance meteor,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors)
        {
            if (meteor.IsDestroyed || !damagedMeteorIds.Add(meteor.Id)) return;
            ApplyDamage(meteor, hitMeteors);
        }

        protected void ApplyDamage(MeteorInstance meteor, List<WeaponMeteorHitInfo> hitMeteors)
        {
            hitMeteors.Add(new WeaponMeteorHitInfo(meteor.Id, meteor.Position, Damage));
            GameCore.MeteorSystem.DamageMeteor(meteor.Id, Damage);
        }

        private static int CalculateDamage(float coefficient, int upgradeLevel)
        {
            if (float.IsNaN(coefficient) || float.IsInfinity(coefficient) || coefficient <= 0f)
            {
                throw new InvalidOperationException("Weapon damage coefficient must be finite and positive.");
            }

            double damage = upgradeLevel == 0
                ? coefficient
                : coefficient * 1.1d * upgradeLevel * Math.Pow(2d, GetPowerUpLevel(upgradeLevel));
            if (damage >= int.MaxValue) return int.MaxValue;
            return Math.Max(1, (int)Math.Floor(damage));
        }

        private static long CalculateUpgradeCost(long baseCost, long upgradeLevel)
        {
            if (baseCost <= 0)
            {
                throw new InvalidOperationException("Weapon base upgrade cost must be positive.");
            }

            double cost = baseCost * Math.Pow(1.2d, upgradeLevel - 1L);
            if (double.IsInfinity(cost) || cost >= long.MaxValue) return long.MaxValue;
            return Math.Max(1L, (long)Math.Floor(cost));
        }

        protected static WeaponAttackInfo CreateAttackInfo(
            int primaryTargetId,
            Position2D position,
            float explosionRadius,
            float areaRadius,
            List<WeaponMeteorHitInfo> hitMeteors,
            List<WeaponChainLinkInfo> chainLinks)
        {
            return new WeaponAttackInfo(
                primaryTargetId,
                position,
                explosionRadius,
                areaRadius,
                hitMeteors.ToArray(),
                chainLinks.ToArray());
        }
    }
}
