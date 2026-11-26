using System;

namespace SpaceCleaner.Core.Map
{
    internal sealed class OrbitPath
    {
        private const double fullCircle = Math.PI * 2d;
        private struct Segment
        {
            public double X;
            public double Y;
            public double DeltaX;
            public double DeltaY;
        }

        private readonly Segment[] segments;
        private readonly double segmentsPerRadian;

        internal OrbitPath(float smoothingLevel)
        {
            if (float.IsNaN(smoothingLevel) || float.IsInfinity(smoothingLevel) ||
                smoothingLevel <= 0f || smoothingLevel > 100f)
                throw new ArgumentOutOfRangeException(nameof(smoothingLevel), "Orbit smoothing level must be greater than 0 and at most 100.");

            int segmentCount = (int)Math.Round(360d * smoothingLevel, MidpointRounding.AwayFromZero);
            if (segmentCount < 3)
                throw new ArgumentOutOfRangeException(nameof(smoothingLevel), "Orbit smoothing level must produce at least 3 segments.");

            segments = new Segment[segmentCount];
            segmentsPerRadian = segmentCount / fullCircle;
            for (int i = 0; i < segmentCount; i++)
            {
                double angle = fullCircle * i / segmentCount;
                segments[i].X = Math.Cos(angle);
                segments[i].Y = Math.Sin(angle);
            }
            for (int i = 0; i < segmentCount; i++)
            {
                int next = i + 1 == segmentCount ? 0 : i + 1;
                segments[i].DeltaX = segments[next].X - segments[i].X;
                segments[i].DeltaY = segments[next].Y - segments[i].Y;
            }
        }

        internal Position2D GetPosition(double angle, Position2D center, float radius)
        {
            if (!(angle > -fullCircle && angle < fullCircle))
                return GetPositionForLargeAngle(angle, center, radius);
            double segment = angle * segmentsPerRadian;
            if (segment < 0d) segment += segments.Length;
            if (segment >= segments.Length) segment = 0d;

            int index = (int)segment;
            double t = segment - index;
            Segment direction = segments[index];
            double x = direction.X + direction.DeltaX * t;
            double y = direction.Y + direction.DeltaY * t;
            return new Position2D(center.X + radius * (float)x, center.Y + radius * (float)y);
        }

        private Position2D GetPositionForLargeAngle(double angle, Position2D center, float radius)
        {
            angle %= fullCircle;
            if (double.IsNaN(angle)) return new Position2D(float.NaN, float.NaN);
            return GetPosition(angle, center, radius);
        }
    }
}
