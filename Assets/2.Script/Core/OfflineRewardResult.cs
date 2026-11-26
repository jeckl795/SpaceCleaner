namespace SpaceCleaner.Core
{
    public sealed class OfflineRewardResult
    {
        public GameCore Core { get; internal set; }
        public double ElapsedSeconds { get; internal set; }
        public long CurrencyReward { get; internal set; }
        public long DestroyedMeteorCount { get; internal set; }
        public long StartLevel { get; internal set; }
        public long EndLevel { get; internal set; }
    }
}
