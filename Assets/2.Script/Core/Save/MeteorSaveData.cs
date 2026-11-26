using Newtonsoft.Json;

namespace SpaceCleaner.Core
{
    internal sealed class MeteorSaveData
    {
        [JsonProperty(Required = Required.Always)] public int[] Health;
        [JsonProperty(Required = Required.Always)] public double[] Angles;
    }
}
