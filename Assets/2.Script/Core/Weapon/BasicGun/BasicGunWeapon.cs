using System.Collections.Generic;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon.Projectile;

namespace SpaceCleaner.Core.Weapon.BasicGun
{
    public class BasicGunWeapon : ProjectileWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public ProjectileSettings Projectile { get; }
            public WeaponType Type => WeaponType.BasicGun;

            public WeaponData(
                WeaponCommonData common,
                ProjectileSettings projectile)
            {
                Common = common;
                Projectile = projectile;
            }
        }

        protected override bool ContinueAfterTargetDestroyed => false;
        protected override bool RetargetWhenOutOfRange => false;

        public BasicGunWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition, definition.Projectile)
        {
        }

        protected override void SelectTarget()
        {
            base.SelectTarget();
            if (CurrentTarget == null)
            {
                CurrentTarget = GameCore.MeteorSystem.FindNearestMeteor(Player.Position);
            }
        }

        protected override WeaponAttackInfo OnFinishedProjectile(
            int targetMeteorId,
            MeteorInstance target,
            bool targetDestroyed,
            Position2D impactPosition)
        {
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            if (!targetDestroyed && !target.IsDestroyed)
            {
                ApplyDamage(target, hitMeteors);
            }
            if (IsAwakened)
            {
                var targets = FindMeteorsInRange(impactPosition, 1f);
                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i].Id == targetMeteorId) continue;
                    ApplyDamage(targets[i], hitMeteors, 0.5d);
                }
            }

            return CreateAttackInfo(
                targetMeteorId,
                impactPosition,
                IsAwakened ? 1f : 0f,
                0f,
                hitMeteors,
                new List<WeaponChainLinkInfo>());
        }
    }
}
