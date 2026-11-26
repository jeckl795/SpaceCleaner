using Newtonsoft.Json;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core
{
    internal sealed class WeaponSaveData
    {
        [JsonProperty(Required = Required.Always)] public int MaxSlotCount;
        [JsonProperty(Required = Required.Always)] public SavedWeapon[] Equipped;
        [JsonProperty(Required = Required.AllowNull)] public WeaponType[] PendingOptions;
    }

    internal sealed class SavedWeapon
    {
        [JsonProperty(Required = Required.Always)] public WeaponType Type;
        [JsonProperty(Required = Required.Always)] public int UpgradeLevel;
        [JsonProperty(Required = Required.Always)] public float DelayRemaining;
    }
}
