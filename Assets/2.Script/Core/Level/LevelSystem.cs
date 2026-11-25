namespace SpaceCleaner.Core.Level
{
    public class LevelSystem
    {
        public GameCore GameCore { get; private set; }
        public LevelData LevelData { get; private set; }

        public LevelSystem(GameCore gameCore, LevelData levelData)
        {
            GameCore = gameCore;
            LevelData = levelData;
        }
    }
}
