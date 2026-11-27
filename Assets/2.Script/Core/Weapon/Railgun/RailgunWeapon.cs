using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Railgun
{
    public class RailgunWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float BeamLength { get; }
            public float BeamRadius { get; }
            public WeaponType Type => WeaponType.Railgun;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float beamLength,
                float beamRadius)
            {
                Common = common;
                Range = range;
                BeamLength = beamLength;
                BeamRadius = beamRadius;
            }
        }

        private readonly WeaponData weaponData;

        public override float EngagementRange => weaponData.Range;

        public RailgunWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
        }

        protected override bool Shoot()
        {
            MeteorInstance target = CurrentTarget;
            if (target == null || target.IsDestroyed || !IsWithinRange(target, weaponData.Range))
            {
                return false;
            }

            double beamX = target.Position.X - Player.Position.X;
            double beamY = target.Position.Y - Player.Position.Y;
            double aimLength = Math.Sqrt(beamX * beamX + beamY * beamY);
            if (aimLength <= 0d || weaponData.BeamLength <= 0f) return false;

            double directionX = beamX / aimLength;
            double directionY = beamY / aimLength;
            beamX = directionX * weaponData.BeamLength;
            beamY = directionY * weaponData.BeamLength;
            double beamLengthSquared = beamX * beamX + beamY * beamY;
            double beamRadiusSquared = weaponData.BeamRadius * weaponData.BeamRadius;
            Position2D beamEnd = new Position2D(
                Player.Position.X + (float)beamX,
                Player.Position.Y + (float)beamY);
            List<MeteorInstance> candidates = FindMeteorsInRange(
                Player.Position,
                weaponData.BeamLength);
            var hitMeteors = new List<WeaponMeteorHitInfo>();
            var hitIds = new HashSet<int>();

            for (int i = 0; i < candidates.Count; i++)
            {
                MeteorInstance meteor = candidates[i];
                double projection = beamLengthSquared <= 0d
                    ? 0d
                    : ((meteor.Position.X - Player.Position.X) * beamX +
                       (meteor.Position.Y - Player.Position.Y) * beamY) / beamLengthSquared;
                if (projection < 0d || projection > 1d) continue;

                double closestX = Player.Position.X + projection * beamX;
                double closestY = Player.Position.Y + projection * beamY;
                double xDistance = meteor.Position.X - closestX;
                double yDistance = meteor.Position.Y - closestY;
                if (xDistance * xDistance + yDistance * yDistance > beamRadiusSquared) continue;

                ApplyDamageOnce(meteor, hitIds, hitMeteors);
            }

            if (IsAwakened)
            {
                var shockHits = new HashSet<int>();
                int beamHitCount = hitMeteors.Count;
                for (int i = 0; i < beamHitCount; i++)
                {
                    var source = hitMeteors[i];
                    var targets = FindMeteorsInRange(source.Position, 1f);
                    for (int j = 0; j < targets.Count; j++)
                    {
                        var meteor = targets[j];
                        if (meteor.Id == source.MeteorId || !shockHits.Add(meteor.Id)) continue;
                        ApplyDamage(meteor, hitMeteors, 0.5d);
                    }
                }
            }

            RaiseEffect(
                WeaponEffectEventType.LightningAttack,
                GetNextInstanceId(),
                target.Id,
                Player.Position,
                beamEnd,
                (float)directionX,
                (float)directionY,
                CreateAttackInfo(
                    target.Id,
                    beamEnd,
                    0f,
                    0f,
                    hitMeteors,
                    new List<WeaponChainLinkInfo>()));
            return true;
        }
    }
}
