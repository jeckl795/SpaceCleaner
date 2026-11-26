using Newtonsoft.Json;

namespace SpaceCleaner.Core
{
    internal sealed class PlayerSaveData
    {
        [JsonProperty(Required = Required.Always)] public long Currency;
        [JsonProperty(Required = Required.Always)] public long PrestigeToken;
        [JsonProperty(Required = Required.Always)] public int MoveSpeedUpgradeCount;
        [JsonProperty(Required = Required.Always)] public int GravityUpgradeCount;
        [JsonProperty(Required = Required.Always)] public float X;
        [JsonProperty(Required = Required.Always)] public float Y;
        [JsonProperty(Required = Required.Always)] public float Angle;
    }
}
