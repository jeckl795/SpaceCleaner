using System;

namespace SpaceCleaner.Core.Level
{
    public class LevelSystem
    {
        private readonly LevelData initialLevelData;
        public GameCore GameCore { get; private set; }
        public LevelData LevelData { get; private set; }
        public long CurrentLevel => LevelData.LevelNumber;

        public LevelSystem(GameCore gameCore, LevelData levelData)
        {
            GameCore = gameCore;
            LevelData = levelData;
            initialLevelData = levelData;
        }

        internal void ResetForPrestige() => LevelData = initialLevelData;

        internal void RestoreLevel(long level)
        {
            if (level < initialLevelData.LevelNumber) throw new ArgumentOutOfRangeException(nameof(level));
            LevelData = level == initialLevelData.LevelNumber
                ? initialLevelData
                : initialLevelData.GenerateForLevel(level);
        }

        internal bool AdvanceToNextLevel()
        {
            if (CurrentLevel == long.MaxValue) return false;

            LevelData = LevelData.GenerateForLevel(CurrentLevel + 1L);
            return true;
        }
    }
}
