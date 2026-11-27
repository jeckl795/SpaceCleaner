using System;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Player
{
    public class PlayerInstance
    {
        private const float rotationSpeedDegreesPerSecond = 360f;
        public const int MaxPrestigeUpgradeCount = 10;
        public const long WeaponAwakeningCost = 100L;
        private bool isUpgrading;

        public PlayerData Data { get; private set; }
        public GameCore GameCore { get; private set; }
        public long Currency { get; private set; }
        public long PrestigeToken { get; private set; }
        public int MoveSpeedUpgradeCount { get; private set; }
        public int GravityUpgradeCount { get; private set; }
        public int WeaponSlotUpgradeCount => GameCore.WeaponSystem.MaxSlotCount - WeaponSystem.InitialMaxSlotCount;
        public int MaxWeaponSlotUpgradeCount => GameCore.WeaponSystem.MaxSlotCapacity - WeaponSystem.InitialMaxSlotCount;
        public float MoveSpeed => (float)(Data.MoveSpeed * (1d + Data.MoveSpeedCoefficient * (double)MoveSpeedUpgradeCount));
        public float GravityStrength => 1f + Data.GravityCoefficient * GravityUpgradeCount;
        public float GravityReduction => Math.Min(0.9f, Data.GravityCoefficient * GravityUpgradeCount);
        public Position2D Position { get; private set; }
        public float FacingAngleDegrees { get; private set; }
        public bool IsMoving { get; private set; }

        public event Action<PlayerInstance> Updated;
        public event Action<PlayerInstance> PrestigeTokenChanged;
        public event Action<PlayerInstance> PrestigeUpgraded;
        public event Action<PlayerInstance> GravityUpgraded;
        internal bool IsUpgrading => isUpgrading;

        internal PlayerInstance(
            GameCore gameCore,
            PlayerData data,
            Position2D position)
        {
            GameCore = gameCore;
            Data = data;
            Position = position;
            Currency = data.InitialCurrency;
        }

        public void EarnCurrency(long amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Currency rewards cannot be negative.");
            }

            Currency = Currency > long.MaxValue - amount
                ? long.MaxValue
                : Currency + amount;
        }

        internal bool TrySpendCurrency(long amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Currency spending cannot be negative.");
            }

            if (Currency < amount) return false;
            Currency -= amount;
            return true;
        }

        public long GetMoveSpeedUpgradeCost() =>
            UpgradeCostCalculator.Calculate(Data.PrestigeUpgradeBaseCost, MoveSpeedUpgradeCount);

        public long GetGravityUpgradeCost() =>
            UpgradeCostCalculator.Calculate(Data.PrestigeUpgradeBaseCost, GravityUpgradeCount);

        public bool TryUpgradeMoveSpeed() => TryUpgradePrestige(false);

        public bool TryUpgradeGravity() => TryUpgradePrestige(true);

        public bool TryAwakenWeapon(out WeaponType type)
        {
            type = default;
            if (isUpgrading || GameCore.IsPrestiging || GameCore.IsSimulating ||
                PrestigeToken < WeaponAwakeningCost) return false;

            isUpgrading = true;
            try
            {
                if (!GameCore.WeaponSystem.TryAwakenWeapon(out type)) return false;
                PrestigeToken -= WeaponAwakeningCost;
                PrestigeTokenChanged?.Invoke(this);
                PrestigeUpgraded?.Invoke(this);
                GameCore.WeaponSystem.NotifyWeaponAwakened(type);
                return true;
            }
            finally
            {
                isUpgrading = false;
            }
        }

        public long         GetWeaponSlotUpgradeCost() =>            UpgradeCostCalculator.Calculate(
                Data.WeaponSlotUpgradeBaseCost,
                WeaponSlotUpgradeCount,
                Data.WeaponSlotUpgradeCostMultiplier);

        public bool TryUpgradeWeaponSlot()
        {
            if (isUpgrading || GameCore.IsPrestiging || GameCore.IsSimulating) return false;
            if (WeaponSlotUpgradeCount >= MaxWeaponSlotUpgradeCount) return false;

            long cost = GetWeaponSlotUpgradeCost();
            if (PrestigeToken < cost) return false;

            isUpgrading = true;
            try
            {
                if (!GameCore.WeaponSystem.TryIncreaseMaxSlotCount()) return false;

                PrestigeToken -= cost;
                PrestigeTokenChanged?.Invoke(this);
                PrestigeUpgraded?.Invoke(this);
                return true;
            }
            finally
            {
                isUpgrading = false;
            }
        }

        private bool TryUpgradePrestige(bool gravity)
        {
            if (isUpgrading || GameCore.IsPrestiging || GameCore.IsSimulating) return false;
            int upgradeCount = gravity ? GravityUpgradeCount : MoveSpeedUpgradeCount;
            if (upgradeCount >= MaxPrestigeUpgradeCount) return false;

            long cost = gravity ? GetGravityUpgradeCost() : GetMoveSpeedUpgradeCost();
            if (PrestigeToken < cost) return false;

            isUpgrading = true;
            try
            {
                PrestigeToken -= cost;
                if (gravity) GravityUpgradeCount++;
                else MoveSpeedUpgradeCount++;

                if (gravity) GravityUpgraded?.Invoke(this);
                PrestigeTokenChanged?.Invoke(this);
                PrestigeUpgraded?.Invoke(this);
                return true;
            }
            finally
            {
                isUpgrading = false;
            }
        }

        internal void ResetForPrestige(Position2D position, long reward)
        {
            Currency = Data.InitialCurrency;
            PrestigeToken = PrestigeToken > long.MaxValue - reward ? long.MaxValue : PrestigeToken + reward;
            Position = position;
            FacingAngleDegrees = 0f;
            IsMoving = false;
        }

        internal void NotifyPrestigeReset()
        {
            PrestigeTokenChanged?.Invoke(this);
            NotifyUpdated();
        }

        internal PlayerSaveData CaptureSaveData()
        {
            return new PlayerSaveData
            {
                Currency = Currency,
                PrestigeToken = PrestigeToken,
                MoveSpeedUpgradeCount = MoveSpeedUpgradeCount,
                GravityUpgradeCount = GravityUpgradeCount,
                X = Position.X,
                Y = Position.Y,
                Angle = FacingAngleDegrees
            };
        }

        internal void RestoreSaveData(PlayerSaveData data)
        {
            if (data.Currency < 0 || data.PrestigeToken < 0 ||
                data.MoveSpeedUpgradeCount < 0 || data.MoveSpeedUpgradeCount > MaxPrestigeUpgradeCount ||
                data.GravityUpgradeCount < 0 || data.GravityUpgradeCount > MaxPrestigeUpgradeCount ||
                float.IsNaN(data.X) || float.IsInfinity(data.X) ||
                float.IsNaN(data.Y) || float.IsInfinity(data.Y) ||
                float.IsNaN(data.Angle) || float.IsInfinity(data.Angle))
                throw new ArgumentException("Invalid saved player state.", nameof(data));

            Currency = data.Currency;
            PrestigeToken = data.PrestigeToken;
            MoveSpeedUpgradeCount = data.MoveSpeedUpgradeCount;
            GravityUpgradeCount = data.GravityUpgradeCount;
            Position = new Position2D(data.X, data.Y);
            FacingAngleDegrees = data.Angle;
            IsMoving = false;
        }

        internal void Loop(float deltaTime)
        {
            IsMoving = false;
            BaseWeapon targetWeapon = GameCore.WeaponSystem.FindMovementTargetWeapon();
            if (targetWeapon != null && targetWeapon.CurrentTarget != null)
            {
                MeteorInstance currentTarget = targetWeapon.CurrentTarget;
                float attackRange = targetWeapon.EngagementRange;
                double xDistance = currentTarget.Position.X - Position.X;
                double yDistance = currentTarget.Position.Y - Position.Y;
                double distance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);
                RotateTowards(
                    currentTarget.Position,
                    rotationSpeedDegreesPerSecond * deltaTime);
                IsMoving = distance > attackRange;

                if (IsMoving)
                {
                    float approachDistance = attackRange * 0.5f;
                    float moveDistance = Math.Min(
                        MoveSpeed * deltaTime,
                        (float)distance - approachDistance);
                    MoveTowards(currentTarget.Position, moveDistance);
                }
            }

        }

        internal void MoveTowards(Position2D target, float distance)
        {
            if (distance <= 0f) return;

            double xDistance = target.X - Position.X;
            double yDistance = target.Y - Position.Y;
            double totalDistance = Math.Sqrt(xDistance * xDistance + yDistance * yDistance);
            if (totalDistance == 0d) return;

            if (totalDistance <= distance)
            {
                Position = target;
            }
            else
            {
                Position = new Position2D(
                    Position.X + (float)(xDistance / totalDistance * distance),
                    Position.Y + (float)(yDistance / totalDistance * distance));
            }

            NotifyUpdated();
        }

        internal bool RotateTowards(Position2D target, float maxDegreesDelta)
        {
            double xDistance = target.X - Position.X;
            double yDistance = target.Y - Position.Y;
            if (xDistance == 0d && yDistance == 0d) return true;

            float targetAngle = (float)(Math.Atan2(yDistance, xDistance) * 180d / Math.PI) - 90f;
            float angleDifference = NormalizeDegrees(targetAngle - FacingAngleDegrees);
            bool wasLockedOn = Math.Abs(angleDifference) <= 1f;
            float rotationAmount = Math.Min(Math.Abs(angleDifference), maxDegreesDelta);

            if (rotationAmount > 0f)
            {
                FacingAngleDegrees = NormalizeDegrees(
                    FacingAngleDegrees + Math.Sign(angleDifference) * rotationAmount);
                NotifyUpdated();
            }

            return wasLockedOn;
        }

        private void NotifyUpdated()
        {
            Updated?.Invoke(this);
        }

        private static float NormalizeDegrees(float angle)
        {
            angle %= 360f;
            if (angle > 180f) return angle - 360f;
            if (angle < -180f) return angle + 360f;
            return angle;
        }

    }
}
