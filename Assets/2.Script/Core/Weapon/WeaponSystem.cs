using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;

namespace SpaceCleaner.Core.Weapon
{
    public class WeaponSystem
    {
        private int nextInstanceId;
        private readonly List<BaseWeapon> weapons = new List<BaseWeapon>();
        private PlayerInstance player;
        private BaseWeapon basicGunWeapon;

        public GameCore GameCore { get; private set; }
        public IReadOnlyList<BaseWeapon> Weapons => weapons;

        public event Action<WeaponEffectInfo> WeaponEffectTriggered;

        public WeaponSystem(GameCore gameCore)
        {
            GameCore = gameCore;
        }

        internal void Initialize(PlayerInstance player, IWeaponData[] weaponDatas)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (weaponDatas == null) throw new ArgumentNullException(nameof(weaponDatas));
            if (this.player != null) throw new InvalidOperationException("WeaponSystem is already initialized.");

            this.player = player;
            for (int i = 0; i < weaponDatas.Length; i++)
            {
                AddWeapon(weaponDatas[i]);
            }
        }

        public BaseWeapon AddWeapon(IWeaponData definition)
        {
            if (player == null) throw new InvalidOperationException("WeaponSystem is not initialized.");
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            BaseWeapon weapon = WeaponFactory.Create(GameCore, player, definition);
            AddWeapon(weapon);
            return weapon;
        }

        public void AddWeapon(BaseWeapon weapon)
        {
            if (player == null) throw new InvalidOperationException("WeaponSystem is not initialized.");
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            if (weapon.GameCore != GameCore || weapon.Player != player)
            {
                throw new ArgumentException("Weapon must belong to this game and its player.", nameof(weapon));
            }

            weapons.Add(weapon);
            if (basicGunWeapon == null && weapon.Definition.Type == WeaponType.BasicGun)
            {
                basicGunWeapon = weapon;
            }
        }

        internal BaseWeapon FindMovementTargetWeapon()
        {
            if (basicGunWeapon != null && basicGunWeapon.CurrentTarget != null)
            {
                return basicGunWeapon;
            }

            for (int i = 0; i < weapons.Count; i++)
            {
                BaseWeapon weapon = weapons[i];
                if (weapon == basicGunWeapon || weapon.CurrentTarget == null) continue;
                return weapon;
            }

            return null;
        }

        internal void Loop(float deltaTime)
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                weapons[i].Loop(deltaTime);
            }
        }

        internal int GetNextInstanceId()
        {
            return nextInstanceId++;
        }

        internal void RaiseEffect(WeaponEffectInfo info)
        {
            WeaponEffectTriggered?.Invoke(info);
        }
    }
}
