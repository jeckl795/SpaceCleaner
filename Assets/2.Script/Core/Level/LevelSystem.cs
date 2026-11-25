namespace SpaceCleaner.Core.Level
{
    public class LevelSystem
    {
        public GameCore GameCore { get; private set; }
        public LevelData LevelData { get; private set; }
        public long CurrentLevel => LevelData.LevelNumber;

        public LevelSystem(GameCore gameCore, LevelData levelData)
        {
            GameCore = gameCore;
            LevelData = levelData;
        }

        internal bool AdvanceToNextLevel()
        {
            if (CurrentLevel == long.MaxValue) return false;

            LevelData = LevelData.GenerateForLevel(CurrentLevel + 1L);
            return true;
        }
    }
}
