using System;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Events
{
    public enum WeaponEffectEventType
    {
        ProjectileLaunched,
        ProjectileMoved,
        ProjectileHit,
        ProjectileExpired,
        DeployablePlaced,
        DeployableMoved,
        DeployableTriggered,
        AreaAttack,
        LightningAttack,
        DeployableExpired
    }

    public class WeaponMeteorHitInfo
    {
        public int MeteorId { get; private set; }
        public Position2D Position { get; private set; }
        public int Damage { get; private set; }

        public WeaponMeteorHitInfo(int meteorId, Position2D position, int damage)
        {
            MeteorId = meteorId;
            Position = position;
            Damage = damage;
        }
    }

    public class WeaponChainLinkInfo
    {
        public int FromMeteorId { get; private set; }
        public int ToMeteorId { get; private set; }
        public Position2D FromPosition { get; private set; }
        public Position2D ToPosition { get; private set; }

        public WeaponChainLinkInfo(
            int fromMeteorId,
            int toMeteorId,
            Position2D fromPosition,
            Position2D toPosition)
        {
            FromMeteorId = fromMeteorId;
            ToMeteorId = toMeteorId;
            FromPosition = fromPosition;
            ToPosition = toPosition;
        }
    }

    public class WeaponAttackInfo
    {
        public int PrimaryTargetId { get; private set; }
        public Position2D Position { get; private set; }
        public float ExplosionRadius { get; private set; }
        public float AreaRadius { get; private set; }
        public WeaponMeteorHitInfo[] HitMeteors { get; private set; }
        public WeaponChainLinkInfo[] ChainLinks { get; private set; }

        public WeaponAttackInfo(
            int primaryTargetId,
            Position2D position,
            float explosionRadius,
            float areaRadius,
            WeaponMeteorHitInfo[] hitMeteors,
            WeaponChainLinkInfo[] chainLinks)
        {
            PrimaryTargetId = primaryTargetId;
            Position = position;
            ExplosionRadius = explosionRadius;
            AreaRadius = areaRadius;
            HitMeteors = hitMeteors;
            ChainLinks = chainLinks;
        }
    }

    public class WeaponEffectInfo : EventArgs
    {
        public IWeaponData WeaponData { get; private set; }
        public string WeaponId => WeaponData.Common.Id;
        public WeaponEffectEventType EventType { get; private set; }
        public int InstanceId { get; private set; }
        public int TargetMeteorId { get; private set; }
        public Position2D Position { get; private set; }
        public Position2D TargetPosition { get; private set; }
        public float DirectionX { get; private set; }
        public float DirectionY { get; private set; }
        public WeaponAttackInfo AttackInfo { get; private set; }

        public WeaponEffectInfo(
            IWeaponData weaponData,
            WeaponEffectEventType eventType,
            int instanceId,
            int targetMeteorId,
            Position2D position,
            Position2D targetPosition,
            float directionX = 0f,
            float directionY = 0f,
            WeaponAttackInfo attackInfo = null)
        {
            WeaponData = weaponData;
            EventType = eventType;
            InstanceId = instanceId;
            TargetMeteorId = targetMeteorId;
            Position = position;
            TargetPosition = targetPosition;
            DirectionX = directionX;
            DirectionY = directionY;
            AttackInfo = attackInfo;
        }
    }
}
