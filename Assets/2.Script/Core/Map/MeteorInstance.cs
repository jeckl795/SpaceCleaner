using System;

namespace SpaceCleaner.Core.Map
{
    public class MeteorInstance
    {
        private double angleRadians;
        private float orbitRadius;

        public MeteorData Data { get; private set; }
        public Position2D Position { get; private set; }
        public Position2D DestroyedPosition { get; private set; }
        public int CurHP { get; private set; }
        public bool IsDestroyed => CurHP == 0;

        public int Id => Data.Id;
        public float OrbitRadius => orbitRadius;
        public int MaxHP => Data.MaxHP;
        public long CurrencyReward => Data.CurrencyReward;

        public event Action<MeteorInstance> Updated;

        internal MeteorInstance(MeteorData data, Position2D center, float gravityReduction)
        {
            Data = data;
            angleRadians = data.InitialAngleRadians;
            CurHP = data.MaxHP;
            orbitRadius = data.OrbitRadius * (1f - gravityReduction);
            UpdatePosition(center);
        }

        public bool TakeDamage(int damage)
        {
            if (IsDestroyed) return false;

            CurHP = damage >= CurHP ? 0 : CurHP - damage;
            if (IsDestroyed) DestroyedPosition = Position;
            NotifyUpdated();
            return IsDestroyed;
        }

        internal void Loop(float deltaTime, Position2D center)
        {
            angleRadians = (angleRadians + Data.AngularSpeedRadiansPerSecond * deltaTime) % (Math.PI * 2d);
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
            Position2D newPosition = new Position2D(
                center.X + orbitRadius * (float)Math.Cos(angleRadians),
                center.Y + orbitRadius * (float)Math.Sin(angleRadians));

            if (Position.X == newPosition.X && Position.Y == newPosition.Y) return false;

            Position = newPosition;
            return true;
        }

        private void NotifyUpdated()
        {
            Updated?.Invoke(this);
        }
    }
}
