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
        private double attackDamage;
        private double effectiveDamage;
        private MeteorInstance currentTarget;

        public GameCore GameCore { get; private set; }
        public PlayerInstance Player { get; private set; }
        public IWeaponData Definition { get; private set; }
        public MeteorInstance CurrentTarget
        {
            get => currentTarget;
            protected set
            {
                if (currentTarget == value) return;
                if (currentTarget != null) currentTarget.Destroyed -= OnTargetDestroyed;
                currentTarget = value;
                if (currentTarget != null) currentTarget.Destroyed += OnTargetDestroyed;
            }
        }
        public int UpgradeLevel { get; private set; }
        public double AttackDps => GameCore.WeaponSystem.DpsElapsedSeconds > 0d
            ? attackDamage / GameCore.WeaponSystem.DpsElapsedSeconds : 0d;
        public double EffectiveDps => GameCore.WeaponSystem.DpsElapsedSeconds > 0d
            ? effectiveDamage / GameCore.WeaponSystem.DpsElapsedSeconds : 0d;
        internal double AttackDamage => attackDamage;
        internal double EffectiveDamage => effectiveDamage;
        public int Damage => CalculateDamage(Definition.Common.DamageCoefficient, UpgradeLevel);
        public bool IsAwakened => GameCore.WeaponSystem.IsAwakened(Definition.Type);
        public long NextUpgradeCost => UpgradeCostCalculator.Calculate(
            Definition.Common.BaseUpgradeCost,
            UpgradeLevel - 1L);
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
            UpgradeLevel = 1;
            delayRemaining = definition.Common.Delay;
        }

        public bool TryUpgrade()
        {
            if (!GameCore.WeaponSystem.IsEquipped(this) ||
                UpgradeLevel == int.MaxValue ||
                !GameCore.TrySpendCurrency(NextUpgradeCost))
            {
                return false;
            }

            UpgradeLevel++;
            GameCore.WeaponSystem.ResetDps();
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

        private void OnTargetDestroyed(MeteorInstance meteor) => CurrentTarget = null;

        internal void RestoreUpgradeLevel(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            UpgradeLevel = level;
        }

        internal void ResetDps()
        {
            attackDamage = 0d;
            effectiveDamage = 0d;
        }

        internal virtual void PresentRuntime() { }

        internal float CaptureDelay() => delayRemaining;

        internal void RestoreDelay(float delay)
        {
            if (float.IsNaN(delay) || float.IsInfinity(delay) || delay < 0f)
                throw new ArgumentOutOfRangeException(nameof(delay));
            delayRemaining = delay;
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

        protected List<MeteorInstance> FindMeteorsInRange(Position2D position, float range) =>
            GameCore.MeteorSystem.FindMeteorsInRange(position, range);

        protected void ApplyDamageOnce(
            MeteorInstance meteor,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors)
        {
            if (meteor.IsDestroyed || !damagedMeteorIds.Add(meteor.Id)) return;
            ApplyDamage(meteor, hitMeteors);
        }

        protected void ApplyDamage(MeteorInstance meteor, List<WeaponMeteorHitInfo> hitMeteors)
            => ApplyDamage(meteor, hitMeteors, 1d);

        protected void ApplyDamage(MeteorInstance meteor, List<WeaponMeteorHitInfo> hitMeteors, double multiplier)
        {
            if (meteor.IsDestroyed) return;
            int damage = (int)Math.Max(1d, Math.Min(int.MaxValue, Math.Floor(Damage * multiplier)));
            attackDamage += damage;
            effectiveDamage += Math.Min(damage, meteor.CurHP);
            hitMeteors.Add(new WeaponMeteorHitInfo(meteor.Id, meteor.Position, damage));
            GameCore.MeteorSystem.DamageMeteor(meteor.Id, damage);
        }

        private static int CalculateDamage(float coefficient, int upgradeLevel)
        {
            if (float.IsNaN(coefficient) || float.IsInfinity(coefficient) || coefficient <= 0f)
            {
                throw new InvalidOperationException("Weapon damage coefficient must be finite and positive.");
            }

            double damage = coefficient * 1.1d * upgradeLevel *
                Math.Pow(2d, GetPowerUpLevel(upgradeLevel));
            if (damage >= int.MaxValue) return int.MaxValue;
            return Math.Max(1, (int)Math.Floor(damage));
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
