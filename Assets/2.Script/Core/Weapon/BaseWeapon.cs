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
        public virtual float EngagementRange => 0f;
        protected virtual bool RetargetWhenOutOfRange => true;
        protected bool CanAttack => delayRemaining <= 0f;

        protected BaseWeapon(GameCore gameCore, PlayerInstance player, IWeaponData definition)
        {
            GameCore = gameCore;
            Player = player;
            Definition = definition;
        }

        public virtual void Loop(float deltaTime)
        {
            if (CurrentTarget == null || CurrentTarget.IsDestroyed)
            {
                SelectTarget();
            }

            UpdateCooldown(deltaTime);
            if (CurrentTarget == null || !CanAttack) return;
            if (RetargetWhenOutOfRange && !IsWithinRange(CurrentTarget, EngagementRange))
            {
                SelectTarget();
                if (CurrentTarget == null ||
                    !IsWithinRange(CurrentTarget, EngagementRange))
                {
                    return;
                }
            }

            if (Shoot()) delayRemaining = Definition.Common.Delay;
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
            hitMeteors.Add(new WeaponMeteorHitInfo(meteor.Id, meteor.Position, Definition.Common.Damage));
            GameCore.MeteorSystem.DamageMeteor(meteor.Id, Definition.Common.Damage);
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
