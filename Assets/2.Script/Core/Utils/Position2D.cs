namespace SpaceCleaner.Core
{
    public struct Position2D
    {
        public float X { get; private set; }
        public float Y { get; private set; }

        public Position2D(float x, float y)
        {
            X = x;
            Y = y;
        }
    }
}
