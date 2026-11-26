using Newtonsoft.Json;

namespace SpaceCleaner.Core
{
    internal sealed class GameSaveData
    {
        [JsonProperty(Required = Required.Always)] public int Version;
        [JsonProperty(Required = Required.Always)] public long SavedAtUtcTicks;
        [JsonProperty(Required = Required.Always)] public long Level;
        [JsonProperty(Required = Required.Always)] public PlayerSaveData Player;
        [JsonProperty(Required = Required.Always)] public MeteorSaveData Meteors;
        [JsonProperty(Required = Required.Always)] public WeaponSaveData Weapons;
    }
}
