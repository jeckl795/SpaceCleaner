namespace SpaceCleaner.Core.Player
{
    public class PlayerData
    {
        public float StartOffset { get; private set; }
        public float MoveSpeed { get; private set; }
        public long InitialCurrency { get; private set; }

        public PlayerData()
            : this(2f, 20f, 0)
        {
        }

        public PlayerData(float startOffset, float moveSpeed, long initialCurrency)
        {
            StartOffset = startOffset;
            MoveSpeed = moveSpeed;
            InitialCurrency = initialCurrency;
        }
    }
}
