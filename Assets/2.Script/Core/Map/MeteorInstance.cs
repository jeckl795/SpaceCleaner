using System;

namespace SpaceCleaner.Core.Map
{
    public class MeteorInstance
    {
        private readonly OrbitPath orbitPath;
        private double angleRadians;
        private float orbitRadius;

        public MeteorData Data { get; private set; }
        public Position2D Position { get; private set; }
        public int CurHP { get; private set; }
        public bool IsDestroyed => CurHP == 0;

        public int Id => Data.Id;
        public float OrbitRadius => orbitRadius;
        public int MaxHP => Data.MaxHP;
        public long CurrencyReward => Data.CurrencyReward;

        public event Action<MeteorInstance> Updated;
        public event Action<MeteorInstance> Destroyed;
        internal event Action<MeteorInstance> PositionChanged;

        internal MeteorInstance(MeteorData data, Position2D center, float gravityReduction, OrbitPath orbitPath)
        {
            this.orbitPath = orbitPath;
            Data = data;
            angleRadians = data.InitialAngleRadians;
            CurHP = data.MaxHP;
            orbitRadius = data.OrbitRadius * (1f - gravityReduction);
            UpdatePosition(center);
        }

        internal bool TakeDamage(int damage)
        {
            if (IsDestroyed) return false;

            CurHP = damage >= CurHP ? 0 : CurHP - damage;
            if (IsDestroyed) return true;
            NotifyUpdated();
            return false;
        }

        internal void NotifyDestroyed()
        {
            Destroyed?.Invoke(this);
            NotifyUpdated();
        }

        internal void Loop(float deltaTime, Position2D center)
        {
            if (IsDestroyed) return;

            double angleDelta = Data.AngularSpeedRadiansPerSecond * deltaTime;
            angleRadians = (angleRadians + angleDelta) % (Math.PI * 2d);
            if (UpdatePosition(center)) NotifyUpdated();
        }

        internal void RestoreHealth(int health)
        {
            if (health < 0 || health > MaxHP) throw new ArgumentOutOfRangeException(nameof(health));
            CurHP = health;
        }

        internal double CaptureAngle() => angleRadians;

        internal void RestoreAngle(double angle, Position2D center)
        {
            if (double.IsNaN(angle) || double.IsInfinity(angle))
                throw new ArgumentOutOfRangeException(nameof(angle));
            angleRadians = angle;
            if (UpdatePosition(center)) NotifyUpdated();
        }

        internal bool RefreshGravity(Position2D center, float gravityReduction)
        {
            if (IsDestroyed) return false;

            orbitRadius = Data.OrbitRadius * (1f - gravityReduction);
            return UpdatePosition(center);
        }

        internal void NotifyGravityUpdated() => NotifyUpdated();

        private bool UpdatePosition(Position2D center)
        {
            Position2D newPosition = orbitPath.GetPosition(angleRadians, center, orbitRadius);

            if (Position.X == newPosition.X && Position.Y == newPosition.Y) return false;

            Position = newPosition;
            PositionChanged?.Invoke(this);
            return true;
        }

        private void NotifyUpdated()
        {
            Updated?.Invoke(this);
        }
    }
}
