using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;

namespace SpaceCleaner.Core.Weapon
{
    public sealed class WeaponSlot
    {
        public int SlotNumber { get; private set; }
        public long UnlockCost { get; private set; }
        public bool IsUnlocked { get; internal set; }
        public BaseWeapon Weapon { get; internal set; }

        internal WeaponSlot(int slotNumber, long unlockCost)
        {
            SlotNumber = slotNumber;
            UnlockCost = unlockCost;
        }
    }

    public sealed class SelectRequest
    {
        private readonly Func<SelectRequest, int, bool> selectOption;
        private bool isChoosing;

        public int SlotNumber { get; private set; }
        public IReadOnlyList<IWeaponData> Options { get; private set; }
        public bool IsCompleted { get; private set; }

        internal SelectRequest(
            int slotNumber,
            IWeaponData[] options,
            Func<SelectRequest, int, bool> selectOption)
        {
            SlotNumber = slotNumber;
            Options = Array.AsReadOnly(options);
            this.selectOption = selectOption;
        }

        public bool Choose(int optionIndex)
        {
            if (IsCompleted || isChoosing || optionIndex < 0 || optionIndex >= Options.Count)
            {
                return false;
            }

            isChoosing = true;
            try
            {
                if (!selectOption(this, optionIndex)) return false;

                IsCompleted = true;
                return true;
            }
            finally
            {
                isChoosing = false;
            }
        }
    }

    public class WeaponSystem
    {
        public const int InitialMaxSlotCount = 3;
        private static readonly long[] slotUnlockCosts = { 0L, 500L, 3000L, 10000L, 50000L, 100000L };
        private int nextInstanceId;
        private readonly List<BaseWeapon> weapons = new List<BaseWeapon>();
        private readonly WeaponSlot[] slots = new WeaponSlot[slotUnlockCosts.Length];
        private readonly List<IWeaponData> availableWeaponDefinitions = new List<IWeaponData>();
        private readonly HashSet<WeaponType> equippedWeaponTypes = new HashSet<WeaponType>();
        private readonly HashSet<WeaponType> awakenedWeaponTypes = new HashSet<WeaponType>();
        private Random random = new Random();
        private PlayerInstance player;
        private IWeaponData basicGunDefinition;
        private BaseWeapon basicGunWeapon;
        private int nextSlotIndex = 1;
        private bool isOpeningSlot;
        private bool isSelecting;

        public GameCore GameCore { get; private set; }
        public IReadOnlyList<BaseWeapon> Weapons => weapons;
        public IReadOnlyList<WeaponSlot> Slots => slots;
        public int MaxSlotCount { get; private set; } = InitialMaxSlotCount;
        public int MaxSlotCapacity => slots.Length;
        public SelectRequest PendingSelectRequest { get; private set; }
        public double DpsElapsedSeconds { get; private set; }
        public double AttackDps => DpsElapsedSeconds > 0d ? GetAttackDamage() / DpsElapsedSeconds : 0d;
        public double EffectiveDps => DpsElapsedSeconds > 0d ? GetEffectiveDamage() / DpsElapsedSeconds : 0d;
        internal bool IsBusy => isOpeningSlot || isSelecting;
        internal bool IsEquipped(BaseWeapon weapon) => weapons.Contains(weapon);

        public event Action<WeaponEffectInfo> WeaponEffectTriggered;
        public event Action<WeaponSlot> SlotChanged;
        public event Action<SelectRequest> SelectPopupOpened;
        public event Action<WeaponType> WeaponAwakened;

        public bool IsAwakened(WeaponType type) => awakenedWeaponTypes.Contains(type);
        public int AwakenedCount => awakenedWeaponTypes.Count;
        public int AwakeningCandidateCount
        {
            get
            {
                var types = new HashSet<WeaponType> { basicGunDefinition.Type };
                for (int i = 0; i < availableWeaponDefinitions.Count; i++)
                    types.Add(availableWeaponDefinitions[i].Type);
                return types.Count - awakenedWeaponTypes.Count;
            }
        }

        internal bool TryAwakenWeapon(out WeaponType type)
        {
            var candidates = new List<WeaponType>();
            var types = new HashSet<WeaponType>();
            if (!IsAwakened(basicGunDefinition.Type) && types.Add(basicGunDefinition.Type))
                candidates.Add(basicGunDefinition.Type);
            for (int i = 0; i < availableWeaponDefinitions.Count; i++)
            {
                var candidate = availableWeaponDefinitions[i].Type;
                if (!IsAwakened(candidate) && types.Add(candidate)) candidates.Add(candidate);
            }

            type = default;
            if (candidates.Count == 0) return false;
            type = candidates[random.Next(candidates.Count)];
            awakenedWeaponTypes.Add(type);
            ResetDps();
            return true;
        }

        internal void NotifyWeaponAwakened(WeaponType type) => WeaponAwakened?.Invoke(type);

        public WeaponSystem(GameCore gameCore)
        {
            GameCore = gameCore;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new WeaponSlot(i + 1, slotUnlockCosts[i]);
            }

            slots[0].IsUnlocked = true;
        }

        internal void Initialize(PlayerInstance player, IWeaponData[] weaponDatas)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (weaponDatas == null) throw new ArgumentNullException(nameof(weaponDatas));
            if (this.player != null) throw new InvalidOperationException("WeaponSystem is already initialized.");

            this.player = player;
            for (int i = 0; i < weaponDatas.Length; i++)
            {
                IWeaponData definition = weaponDatas[i];
                if (definition == null) throw new ArgumentException("Weapon definitions cannot contain null.", nameof(weaponDatas));

                if (definition.Type == WeaponType.BasicGun)
                {
                    if (basicGunDefinition == null) basicGunDefinition = definition;
                }
                else
                {
                    availableWeaponDefinitions.Add(definition);
                }
            }

            if (basicGunDefinition == null)
            {
                throw new ArgumentException("The first weapon slot requires a basic weapon.", nameof(weaponDatas));
            }

            EquipWeapon(0, basicGunDefinition);
        }

        internal bool TryIncreaseMaxSlotCount()
        {
            if (MaxSlotCount >= slots.Length) return false;

            MaxSlotCount++;
            SlotChanged?.Invoke(slots[MaxSlotCount - 1]);
            return true;
        }

        public bool OpenSlot()
        {
            if (player == null) throw new InvalidOperationException("WeaponSystem is not initialized.");
            if (GameCore.IsPrestiging || GameCore.IsSimulating || isOpeningSlot || isSelecting ||
                PendingSelectRequest != null || nextSlotIndex >= MaxSlotCount) return false;
            if (player.Currency < slots[nextSlotIndex].UnlockCost) return false;

            List<IWeaponData> candidates = new List<IWeaponData>();
            HashSet<WeaponType> candidateTypes = new HashSet<WeaponType>();
            for (int i = 0; i < availableWeaponDefinitions.Count; i++)
            {
                IWeaponData definition = availableWeaponDefinitions[i];
                if (equippedWeaponTypes.Contains(definition.Type) ||
                    !candidateTypes.Add(definition.Type))
                {
                    continue;
                }

                candidates.Add(definition);
            }

            if (candidates.Count < 2) return false;

            IWeaponData[] options = new IWeaponData[2];
            for (int i = 0; i < options.Length; i++)
            {
                int selectedIndex = random.Next(candidates.Count);
                options[i] = candidates[selectedIndex];
                candidates.RemoveAt(selectedIndex);
            }

            WeaponSlot slot = slots[nextSlotIndex];
            SelectRequest request = new SelectRequest(
                slot.SlotNumber,
                options,
                CompleteSelection);

            isOpeningSlot = true;
            try
            {
                if (!GameCore.TrySpendCurrency(slot.UnlockCost)) return false;

                slot.IsUnlocked = true;
                PendingSelectRequest = request;
                SlotChanged?.Invoke(slot);
                SelectPopupOpened?.Invoke(request);
                return true;
            }
            finally
            {
                isOpeningSlot = false;
            }
        }

        public bool UpgradeWeapon(WeaponType weaponType)
        {
            return GetEquippedWeapon(weaponType).TryUpgrade();
        }

        public int GetWeaponDamage(WeaponType weaponType)
        {
            return GetEquippedWeapon(weaponType).Damage;
        }

        public long GetUpgradeCost(WeaponType weaponType)
        {
            return GetEquippedWeapon(weaponType).NextUpgradeCost;
        }

        private bool CompleteSelection(SelectRequest request, int optionIndex)
        {
            if (GameCore.IsPrestiging || GameCore.IsSimulating || isSelecting ||
                !ReferenceEquals(PendingSelectRequest, request) ||
                request.SlotNumber != slots[nextSlotIndex].SlotNumber ||
                slots[nextSlotIndex].Weapon != null)
            {
                return false;
            }

            isSelecting = true;
            try
            {
                IWeaponData selectedDefinition = request.Options[optionIndex];
                EquipWeapon(nextSlotIndex, selectedDefinition);
                PendingSelectRequest = null;
                nextSlotIndex++;
                ResetDps();
                SlotChanged?.Invoke(slots[nextSlotIndex - 1]);
                return true;
            }
            finally
            {
                isSelecting = false;
            }
        }

        internal void ResetForPrestige()
        {
            PendingSelectRequest = null;
            for (int i = 0; i < weapons.Count; i++) weapons[i].OnLevelChanged();
            weapons.Clear();
            equippedWeaponTypes.Clear();
            basicGunWeapon = null;
            nextSlotIndex = 1;
            nextInstanceId = 0;
            DpsElapsedSeconds = 0d;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].IsUnlocked = i == 0;
                slots[i].Weapon = null;
            }

            EquipWeapon(0, basicGunDefinition);
        }

        internal void NotifyPrestigeReset() => SlotChanged?.Invoke(slots[0]);

        internal WeaponSaveData CaptureSaveData()
        {
            var saved = new SavedWeapon[weapons.Count];
            for (int i = 0; i < weapons.Count; i++)
                saved[i] = new SavedWeapon
                {
                    Type = weapons[i].Definition.Type,
                    UpgradeLevel = weapons[i].UpgradeLevel,
                    DelayRemaining = weapons[i].CaptureDelay()
                };
            return new WeaponSaveData
            {
                MaxSlotCount = MaxSlotCount,
                Equipped = saved,
                PendingOptions = CapturePendingOptions(),
                Awakened = new List<WeaponType>(awakenedWeaponTypes).ToArray()
            };
        }

        private WeaponType[] CapturePendingOptions()
        {
            if (PendingSelectRequest == null) return null;
            var options = new WeaponType[PendingSelectRequest.Options.Count];
            for (int i = 0; i < options.Length; i++) options[i] = PendingSelectRequest.Options[i].Type;
            return options;
        }

        internal void RestoreSaveData(WeaponSaveData data)
        {
            int maxSlotCount = data.MaxSlotCount;
            SavedWeapon[] saved = data.Equipped;
            WeaponType[] pending = data.PendingOptions;
            WeaponType[] awakened = data.Awakened;
            if (maxSlotCount < 1 || maxSlotCount > slots.Length || saved == null ||
                saved.Length < 1 || saved.Length > maxSlotCount ||
                awakened == null ||
                (pending != null && (pending.Length != 2 || saved.Length >= maxSlotCount)))
                throw new ArgumentException("Invalid saved weapon slots.");

            awakenedWeaponTypes.Clear();
            for (int i = 0; i < awakened.Length; i++)
            {
                FindDefinition(awakened[i]);
                if (!awakenedWeaponTypes.Add(awakened[i]))
                    throw new ArgumentException("Duplicate awakened weapon.");
            }

            for (int i = 0; i < weapons.Count; i++) weapons[i].OnLevelChanged();
            weapons.Clear();
            equippedWeaponTypes.Clear();
            basicGunWeapon = null;
            PendingSelectRequest = null;
            nextSlotIndex = 0;
            nextInstanceId = 0;
            MaxSlotCount = maxSlotCount;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].IsUnlocked = false;
                slots[i].Weapon = null;
            }

            for (int i = 0; i < saved.Length; i++)
            {
                SavedWeapon item = saved[i];
                if (item == null || (i == 0) != (item.Type == WeaponType.BasicGun) ||
                    equippedWeaponTypes.Contains(item.Type))
                    throw new ArgumentException("Invalid saved weapon.");
                EquipWeapon(i, FindDefinition(item.Type));
                weapons[i].RestoreUpgradeLevel(item.UpgradeLevel);
                weapons[i].RestoreDelay(item.DelayRemaining);
                slots[i].IsUnlocked = true;
                nextSlotIndex++;
            }

            if (pending == null) return;
            if (pending[0] == pending[1] || equippedWeaponTypes.Contains(pending[0]) ||
                equippedWeaponTypes.Contains(pending[1]))
                throw new ArgumentException("Invalid saved weapon selection.");
            var options = new[] { FindDefinition(pending[0]), FindDefinition(pending[1]) };
            slots[nextSlotIndex].IsUnlocked = true;
            PendingSelectRequest = new SelectRequest(nextSlotIndex + 1, options, CompleteSelection);
        }

        private IWeaponData FindDefinition(WeaponType type)
        {
            if (type == WeaponType.BasicGun) return basicGunDefinition;
            for (int i = 0; i < availableWeaponDefinitions.Count; i++)
                if (availableWeaponDefinitions[i].Type == type) return availableWeaponDefinitions[i];
            throw new ArgumentException("No weapon definition for saved type '" + type + "'.");
        }

        private double GetAttackDamage()
        {
            double total = 0d;
            for (int i = 0; i < weapons.Count; i++)
                total += weapons[i].AttackDamage;
            return total;
        }

        internal double GetEffectiveDamage()
        {
            double total = 0d;
            for (int i = 0; i < weapons.Count; i++) total += weapons[i].EffectiveDamage;
            return total;
        }

        internal void PresentRuntime()
        {
            for (int i = 0; i < weapons.Count; i++) weapons[i].PresentRuntime();
        }

        internal void ResetDps()
        {
            DpsElapsedSeconds = 0d;
            for (int i = 0; i < weapons.Count; i++) weapons[i].ResetDps();
        }

        private BaseWeapon GetEquippedWeapon(WeaponType weaponType)
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                BaseWeapon weapon = weapons[i];
                if (weapon.Definition.Type == weaponType) return weapon;
            }

            throw new InvalidOperationException(
                "Weapon type '" + weaponType + "' is not equipped.");
        }

        private void EquipWeapon(int slotIndex, IWeaponData definition)
        {
            BaseWeapon weapon = WeaponFactory.Create(GameCore, player, definition);
            weapons.Add(weapon);
            slots[slotIndex].Weapon = weapon;
            equippedWeaponTypes.Add(definition.Type);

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
            DpsElapsedSeconds += deltaTime;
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
