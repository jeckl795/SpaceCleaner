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
        protected virtual float ExplosionRadius => 0f;
        protected bool CanAttack => delayRemaining <= 0f;

        protected BaseWeapon(GameCore gameCore, PlayerInstance player, IWeaponData definition)
        {
            GameCore = gameCore;
            Player = player;
            Definition = definition;
        }

        public abstract void Loop(float deltaTime);

        protected void UpdateCooldown(float deltaTime)
        {
            delayRemaining = Math.Max(0f, delayRemaining - deltaTime);
        }

        protected void SelectRandomTarget(float range)
        {
            if (CurrentTarget != null && !CurrentTarget.IsDestroyed)
            {
                double xDistance = CurrentTarget.Position.X - Player.Position.X;
                double yDistance = CurrentTarget.Position.Y - Player.Position.Y;
                if (xDistance * xDistance + yDistance * yDistance <= (double)range * range)
                {
                    return;
                }
            }

            CurrentTarget = GameCore.MeteorSystem.FindRandomMeteorInRange(
                Player.Position,
                range);
            if (CurrentTarget == null)
            {
                CurrentTarget = GameCore.MeteorSystem.FindNearestMeteor(Player.Position);
            }
        }

        protected bool TryAttack()
        {
            if (delayRemaining > 0f) return false;

            delayRemaining = Definition.Common.Delay;
            return true;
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

        protected virtual void ResolveImpact(
            Position2D impactPosition,
            MeteorInstance primaryTarget,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors,
            List<WeaponChainLinkInfo> chainLinks)
        {
            if (primaryTarget == null || primaryTarget.IsDestroyed ||
                !damagedMeteorIds.Add(primaryTarget.Id))
            {
                return;
            }

            ApplyDamage(primaryTarget, hitMeteors);
            ResolveExplosion(
                impactPosition,
                ExplosionRadius,
                damagedMeteorIds,
                hitMeteors);
        }

        protected void ResolveExplosion(
            Position2D position,
            float radius,
            HashSet<int> damagedMeteorIds,
            List<WeaponMeteorHitInfo> hitMeteors)
        {
            if (radius <= 0f) return;

            List<MeteorInstance> targets = FindMeteorsInRange(position, radius);
            for (int i = 0; i < targets.Count; i++)
            {
                ApplyDamageOnce(targets[i], damagedMeteorIds, hitMeteors);
            }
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
