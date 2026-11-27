using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.Scatter
{
    public class ScatterWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float Range { get; }
            public float SpreadAngleDegrees { get; }
            public int PelletCount { get; }
            public WeaponType Type => WeaponType.Scatter;

            public WeaponData(
                WeaponCommonData common,
                float range,
                float spreadAngleDegrees,
                int pelletCount)
            {
                Common = common;
                Range = range;
                SpreadAngleDegrees = spreadAngleDegrees;
                PelletCount = pelletCount;
            }
        }

        private readonly WeaponData weaponData;
        private Random random = new Random();

        public override float EngagementRange => weaponData.Range;

        public ScatterWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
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

            double aimX = target.Position.X - Player.Position.X;
            double aimY = target.Position.Y - Player.Position.Y;
            double aimLength = Math.Sqrt(aimX * aimX + aimY * aimY);
            if (aimLength <= 0d) return false;
            aimX /= aimLength;
            aimY /= aimLength;

            double minimumDot = Math.Cos(weaponData.SpreadAngleDegrees * Math.PI / 360d);
            List<MeteorInstance> inRange = FindMeteorsInRange(Player.Position, weaponData.Range);
            var candidates = new List<MeteorInstance>();
            for (int i = 0; i < inRange.Count; i++)
            {
                MeteorInstance meteor = inRange[i];
                double directionX = meteor.Position.X - Player.Position.X;
                double directionY = meteor.Position.Y - Player.Position.Y;
                double distance = Math.Sqrt(directionX * directionX + directionY * directionY);
                if (distance <= 0d ||
                    (directionX / distance) * aimX + (directionY / distance) * aimY < minimumDot)
                {
                    continue;
                }

                candidates.Add(meteor);
            }

            int pelletCount = IsAwakened && candidates.Count > 0
                ? weaponData.PelletCount
                : Math.Min(weaponData.PelletCount, candidates.Count);
            var repeatCandidates = IsAwakened ? new List<MeteorInstance>(candidates) : null;
            var hitMeteors = new List<WeaponMeteorHitInfo>(pelletCount);
            var chainLinks = new List<WeaponChainLinkInfo>(pelletCount);
            var hitIds = new HashSet<int>();
            for (int pellet = 0; pellet < pelletCount; pellet++)
            {
                var targets = candidates.Count > 0 ? candidates : repeatCandidates;
                if (targets == null || targets.Count == 0) break;
                int selectedIndex = random.Next(targets.Count);
                MeteorInstance selected = targets[selectedIndex];
                if (targets == candidates) candidates.RemoveAt(selectedIndex);
                if (IsAwakened) ApplyDamage(selected, hitMeteors);
                else ApplyDamageOnce(selected, hitIds, hitMeteors);
                chainLinks.Add(new WeaponChainLinkInfo(
                    -1,
                    selected.Id,
                    Player.Position,
                    selected.Position));
                if (IsAwakened && selected.IsDestroyed) repeatCandidates.Remove(selected);
            }

            RaiseEffect(
                WeaponEffectEventType.LightningAttack,
                GetNextInstanceId(),
                target.Id,
                Player.Position,
                target.Position,
                (float)aimX,
                (float)aimY,
                CreateAttackInfo(
                    target.Id,
                    target.Position,
                    0f,
                    0f,
                    hitMeteors,
                    chainLinks));
            return true;
        }
    }
}
