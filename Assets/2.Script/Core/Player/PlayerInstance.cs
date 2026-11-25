using System;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Player
{
    public class PlayerInstance
    {
        private const float rotationSpeedDegreesPerSecond = 360f;

        public PlayerData Data { get; private set; }
        public GameCore GameCore { get; private set; }
        public long Currency { get; private set; }
        public Position2D Position { get; private set; }
        public float FacingAngleDegrees { get; private set; }
        public bool IsMoving { get; private set; }

        public event Action<PlayerInstance> Updated;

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
                        Data.MoveSpeed * deltaTime,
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
