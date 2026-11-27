using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Weapon.OrbitalBlade
{
    public class OrbitalBladeWeapon : BaseWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public float OrbitRadius { get; }
            public float OrbitSpeed { get; }
            public float ContactRadius { get; }
            public float BladeDuration { get; }
            public float DamageInterval { get; }
            public int BladeCount { get; }
            public WeaponType Type => WeaponType.OrbitalBlade;

            public WeaponData(
                WeaponCommonData common,
                float orbitRadius,
                float orbitSpeed,
                float contactRadius,
                float bladeDuration,
                float damageInterval,
                int bladeCount)
            {
                Common = common;
                OrbitRadius = orbitRadius;
                OrbitSpeed = orbitSpeed;
                ContactRadius = contactRadius;
                BladeDuration = bladeDuration;
                DamageInterval = damageInterval;
                BladeCount = bladeCount;
            }
        }

        private readonly WeaponData weaponData;
        private readonly int[] bladeInstanceIds;
        private readonly Position2D[] bladePositions;
        private float angle;
        private float activeTimeRemaining;
        private float damageTimeRemaining;
        private bool bladesActive;
        private readonly Dictionary<int, int> awakeningHits = new Dictionary<int, int>();

        public override float EngagementRange => weaponData.OrbitRadius + weaponData.ContactRadius;
        protected override bool RequiresTarget => false;
        protected override float CooldownAfterShoot =>
            Math.Max(0.01f, weaponData.BladeDuration) + Definition.Common.Delay;

        public OrbitalBladeWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition)
        {
            weaponData = definition;
            bladeInstanceIds = new int[Math.Max(1, weaponData.BladeCount)];
            bladePositions = new Position2D[bladeInstanceIds.Length];
            for (int i = 0; i < bladeInstanceIds.Length; i++)
            {
                bladeInstanceIds[i] = GetNextInstanceId();
            }
        }

        public override void Loop(float deltaTime)
        {
            if (bladesActive) UpdateActiveBlades(deltaTime);
            base.Loop(deltaTime);
        }

        internal override void OnLevelChanged()
        {
            if (bladesActive) EndBladeActivation();
            base.OnLevelChanged();
        }

        internal override void PresentRuntime()
        {
            if (bladesActive) UpdateBladePositions(0f, true);
        }

        protected override bool Shoot()
        {
            awakeningHits.Clear();
            bladesActive = true;
            activeTimeRemaining = Math.Max(0.01f, weaponData.BladeDuration);
            damageTimeRemaining = Math.Max(0.01f, weaponData.DamageInterval);
            UpdateBladePositions(0f, true);
            ApplyBladeDamage();
            return true;
        }

        private void UpdateActiveBlades(float deltaTime)
        {
            activeTimeRemaining -= deltaTime;
            if (activeTimeRemaining <= 0f)
            {
                EndBladeActivation();
                return;
            }

            UpdateBladePositions(deltaTime, false);
            damageTimeRemaining -= deltaTime;
            if (damageTimeRemaining > 0f) return;

            ApplyBladeDamage();
            damageTimeRemaining = Math.Max(0.01f, weaponData.DamageInterval);
        }

        private void ApplyBladeDamage()
        {
            var damagedMeteorIds = new HashSet<int>();
            float contactRadiusSquared = weaponData.ContactRadius * weaponData.ContactRadius;

            for (int bladeIndex = 0; bladeIndex < bladePositions.Length; bladeIndex++)
            {
                var bladeHits = new List<WeaponMeteorHitInfo>();
                List<MeteorInstance> targets = FindMeteorsInRange(
                    bladePositions[bladeIndex],
                    weaponData.ContactRadius);
                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                {
                    MeteorInstance target = targets[targetIndex];
                    double xDistance = target.Position.X - bladePositions[bladeIndex].X;
                    double yDistance = target.Position.Y - bladePositions[bladeIndex].Y;
                    if (xDistance * xDistance + yDistance * yDistance > contactRadiusSquared) continue;
                    if (target.IsDestroyed || !damagedMeteorIds.Add(target.Id)) continue;
                    ApplyDamage(target, bladeHits);
                    if (IsAwakened && !target.IsDestroyed)
                    {
                        awakeningHits.TryGetValue(target.Id, out int hits);
                        hits++;
                        if (hits >= 3)
                        {
                            awakeningHits.Remove(target.Id);
                            ApplyDamage(target, bladeHits, 1.5d);
                        }
                        else awakeningHits[target.Id] = hits;
                    }
                    else if (target.IsDestroyed) awakeningHits.Remove(target.Id);
                }

                if (bladeHits.Count > 0)
                {
                    RaiseEffect(
                        WeaponEffectEventType.ProjectileMoved,
                        bladeInstanceIds[bladeIndex],
                        -1,
                        bladePositions[bladeIndex],
                        bladePositions[bladeIndex],
                        attackInfo: CreateAttackInfo(
                            CurrentTarget == null ? -1 : CurrentTarget.Id,
                            bladePositions[bladeIndex],
                            0f,
                            weaponData.ContactRadius,
                            bladeHits,
                            new List<WeaponChainLinkInfo>()));
                }
            }
        }

        private void UpdateBladePositions(float deltaTime, bool launch)
        {
            angle += weaponData.OrbitSpeed * deltaTime;
            double fullRotation = Math.PI * 2d;
            if (angle >= fullRotation) angle = (float)(angle % fullRotation);

            for (int i = 0; i < bladePositions.Length; i++)
            {
                double bladeAngle = angle + fullRotation * i / bladePositions.Length;
                Position2D position = new Position2D(
                    Player.Position.X + (float)Math.Cos(bladeAngle) * weaponData.OrbitRadius,
                    Player.Position.Y + (float)Math.Sin(bladeAngle) * weaponData.OrbitRadius);
                bladePositions[i] = position;

                RaiseEffect(
                    launch ? WeaponEffectEventType.ProjectileLaunched : WeaponEffectEventType.ProjectileMoved,
                    bladeInstanceIds[i],
                    -1,
                    position,
                    position);
            }
        }

        private void EndBladeActivation()
        {
            awakeningHits.Clear();
            for (int i = 0; i < bladePositions.Length; i++)
            {
                RaiseEffect(
                    WeaponEffectEventType.ProjectileExpired,
                    bladeInstanceIds[i],
                    -1,
                    bladePositions[i],
                    bladePositions[i]);
            }

            bladesActive = false;
        }
    }
}
