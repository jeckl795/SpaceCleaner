using System;
using System.Collections.Generic;

namespace SpaceCleaner.Core.Map
{
    internal sealed class MeteorGrid
    {
        private const double cellSize = 4d;
        private readonly Dictionary<Cell, List<Entry>> cells = new Dictionary<Cell, List<Entry>>();
        private readonly Dictionary<MeteorInstance, Entry> entries = new Dictionary<MeteorInstance, Entry>();
        private readonly List<MeteorInstance> candidates = new List<MeteorInstance>();
        private Random random = new Random();
        private int unindexedCount;
        private int nextOrder;

        internal void Add(MeteorInstance meteor)
        {
            var entry = new Entry(this, meteor, nextOrder++);
            entries.Add(meteor, entry);
            AddToCell(entry);
            meteor.PositionChanged += entry.OnUpdated;
            meteor.Destroyed += entry.OnDestroyed;
        }

        internal MeteorInstance FindNearestMeteor(Position2D position)
        {
            if (entries.Count == 0) return null;
            bool invalidPosition = float.IsNaN(position.X) || float.IsNaN(position.Y) ||
                float.IsInfinity(position.X) || float.IsInfinity(position.Y);
            float range = invalidPosition || unindexedCount != 0 ? float.PositiveInfinity : 4f;
            while (true)
            {
                List<MeteorInstance> candidates = FindCandidates(position, range);
                try
                {
                    MeteorInstance nearestMeteor = null;
                    double nearestDistanceSquared = double.MaxValue;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        MeteorInstance meteor = candidates[i];
                        if (meteor.IsDestroyed) continue;
                        double xDistance = meteor.Position.X - position.X;
                        double yDistance = meteor.Position.Y - position.Y;
                        double distanceSquared = xDistance * xDistance + yDistance * yDistance;
                        if (distanceSquared > nearestDistanceSquared ||
                            (distanceSquared == nearestDistanceSquared &&
                             (nearestMeteor == null || entries[meteor].Order >= entries[nearestMeteor].Order)))
                            continue;
                        nearestMeteor = meteor;
                        nearestDistanceSquared = distanceSquared;
                    }
                    if (float.IsPositiveInfinity(range) ||
                        (nearestMeteor != null && nearestDistanceSquared <= (double)range * range))
                        return nearestMeteor;
                }
                finally { ClearCandidates(); }
                range = range >= float.MaxValue / 2f ? float.PositiveInfinity : range * 2f;
            }
        }

        internal MeteorInstance FindRandomMeteorInRange(
            Position2D position,
            float range,
            HashSet<int> excludedMeteorIds = null)
        {
            List<MeteorInstance> candidates = FindCandidates(position, range);
            try
            {
                return FindRandomMeteorInRange(position, range, excludedMeteorIds, candidates);
            }
            finally { ClearCandidates(); }
        }

        private MeteorInstance FindRandomMeteorInRange(
            Position2D position,
            float range,
            HashSet<int> excludedMeteorIds,
            IReadOnlyList<MeteorInstance> candidates)
        {
            MeteorInstance selectedMeteor = null;
            int candidateCount = 0;
            double rangeSquared = (double)range * range;

            for (int i = 0; i < candidates.Count; i++)
            {
                MeteorInstance meteor = candidates[i];
                if (meteor.IsDestroyed) continue;
                if (excludedMeteorIds != null && excludedMeteorIds.Contains(meteor.Id))
                {
                    continue;
                }

                double xDistance = meteor.Position.X - position.X;
                double yDistance = meteor.Position.Y - position.Y;
                if (xDistance * xDistance + yDistance * yDistance > rangeSquared) continue;

                candidateCount++;
                if (random.Next(candidateCount) == 0) selectedMeteor = meteor;
            }

            return selectedMeteor;
        }

        internal MeteorInstance FindNearestMeteorInRange(
            Position2D position,
            float range,
            HashSet<int> excludedMeteorIds = null)
        {
            List<MeteorInstance> candidates = FindCandidates(position, range);
            try
            {
                MeteorInstance nearestMeteor = null;
                double nearestDistanceSquared = (double)range * range;
                for (int i = 0; i < candidates.Count; i++)
                {
                    MeteorInstance meteor = candidates[i];
                    if (meteor.IsDestroyed || (excludedMeteorIds != null && excludedMeteorIds.Contains(meteor.Id)))
                        continue;
                    double xDistance = meteor.Position.X - position.X;
                    double yDistance = meteor.Position.Y - position.Y;
                    double distanceSquared = xDistance * xDistance + yDistance * yDistance;
                    if (distanceSquared > nearestDistanceSquared ||
                        (distanceSquared == nearestDistanceSquared && nearestMeteor != null &&
                         entries[meteor].Order <= entries[nearestMeteor].Order))
                        continue;
                    nearestMeteor = meteor;
                    nearestDistanceSquared = distanceSquared;
                }
                return nearestMeteor;
            }
            finally { ClearCandidates(); }
        }

        internal List<MeteorInstance> FindMeteorsInRange(Position2D position, float range)
        {
            List<MeteorInstance> candidates = FindCandidates(position, range);
            try
            {
                var targets = new List<MeteorInstance>();
                double rangeSquared = (double)range * range;
                for (int i = 0; i < candidates.Count; i++)
                {
                    MeteorInstance meteor = candidates[i];
                    if (meteor.IsDestroyed) continue;
                    double xDistance = meteor.Position.X - position.X;
                    double yDistance = meteor.Position.Y - position.Y;
                    if (xDistance * xDistance + yDistance * yDistance <= rangeSquared) targets.Add(meteor);
                }
                return targets;
            }
            finally { ClearCandidates(); }
        }

        internal List<MeteorInstance> FindMeteorCandidatesAlongSegment(Position2D start, Position2D end, float radius)
        {
            List<MeteorInstance> candidates = FindCandidates(start, end, radius);
            try { return new List<MeteorInstance>(candidates); }
            finally { ClearCandidates(); }
        }

        private List<MeteorInstance> FindCandidates(Position2D position, float range)
        {
            double radius = Math.Abs((double)range);
            return FindCandidates(
                (double)position.X - radius, (double)position.Y - radius,
                (double)position.X + radius, (double)position.Y + radius);
        }

        private List<MeteorInstance> FindCandidates(Position2D start, Position2D end, float range)
        {
            double radius = Math.Abs((double)range);
            return FindCandidates(
                Math.Min(start.X, end.X) - radius, Math.Min(start.Y, end.Y) - radius,
                Math.Max(start.X, end.X) + radius, Math.Max(start.Y, end.Y) + radius);
        }

        private List<MeteorInstance> FindCandidates(double minX, double minY, double maxX, double maxY)
        {
            double padding = (Math.Abs(minX) + Math.Abs(minY) + Math.Abs(maxX) + Math.Abs(maxY)) * 0.000001d + 0.000001d;
            Cell minimum;
            Cell maximum;
            candidates.Clear();
            if (unindexedCount != 0 ||
                !TryGetCell(minX - padding, minY - padding, out minimum) ||
                !TryGetCell(maxX + padding, maxY + padding, out maximum))
            {
                foreach (Entry entry in entries.Values) candidates.Add(entry.Meteor);
            }
            else
            {
                long width = (long)maximum.X - minimum.X + 1;
                long height = (long)maximum.Y - minimum.Y + 1;
                if (width > cells.Count || height > cells.Count || width * height > cells.Count)
                {
                    foreach (KeyValuePair<Cell, List<Entry>> pair in cells)
                    {
                        Cell cell = pair.Key;
                        if (cell.X >= minimum.X && cell.X <= maximum.X &&
                            cell.Y >= minimum.Y && cell.Y <= maximum.Y)
                            AddCandidates(pair.Value);
                    }
                }
                else
                {
                    for (long x = minimum.X; x <= maximum.X; x++)
                    {
                        for (long y = minimum.Y; y <= maximum.Y; y++)
                        {
                            List<Entry> cell;
                            if (cells.TryGetValue(new Cell((int)x, (int)y), out cell)) AddCandidates(cell);
                        }
                    }
                }
            }
            return candidates;
        }

        private void AddCandidates(List<Entry> entries)
        {
            for (int i = 0; i < entries.Count; i++) candidates.Add(entries[i].Meteor);
        }

        private void ClearCandidates()
        {
            candidates.Clear();
        }

        internal void Clear()
        {
            foreach (Entry entry in entries.Values)
            {
                entry.Attached = false;
                entry.Meteor.PositionChanged -= entry.OnUpdated;
                entry.Meteor.Destroyed -= entry.OnDestroyed;
            }
            entries.Clear();
            cells.Clear();
            ClearCandidates();
            unindexedCount = 0;
            nextOrder = 0;
        }

        private void OnUpdated(Entry entry)
        {
            RemoveFromCell(entry);
            AddToCell(entry);
        }

        private void OnDestroyed(Entry entry)
        {
            if (!entry.Attached) return;
            entry.Attached = false;
            RemoveFromCell(entry);
            entries.Remove(entry.Meteor);
            entry.Meteor.PositionChanged -= entry.OnUpdated;
            entry.Meteor.Destroyed -= entry.OnDestroyed;
        }

        private void AddToCell(Entry entry)
        {
            Cell cell;
            entry.Indexed = TryGetCell(entry.Meteor.Position.X, entry.Meteor.Position.Y, out cell);
            if (!entry.Indexed)
            {
                unindexedCount++;
                return;
            }
            entry.Cell = cell;
            entry.MinX = cell.X * cellSize;
            entry.MinY = cell.Y * cellSize;
            entry.MaxX = (cell.X + 1d) * cellSize;
            entry.MaxY = (cell.Y + 1d) * cellSize;
            List<Entry> list;
            if (!cells.TryGetValue(cell, out list))
            {
                list = new List<Entry>();
                cells.Add(cell, list);
            }
            list.Add(entry);
        }

        private void RemoveFromCell(Entry entry)
        {
            if (!entry.Indexed)
            {
                unindexedCount--;
                return;
            }
            List<Entry> list = cells[entry.Cell];
            list.Remove(entry);
            if (list.Count == 0) cells.Remove(entry.Cell);
        }

        private static bool TryGetCell(double x, double y, out Cell cell)
        {
            x = Math.Floor(x / cellSize);
            y = Math.Floor(y / cellSize);
            if (double.IsNaN(x) || double.IsNaN(y) ||
                x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
            {
                cell = default(Cell);
                return false;
            }
            cell = new Cell((int)x, (int)y);
            return true;
        }

        private sealed class Entry
        {
            private readonly MeteorGrid grid;
            internal readonly MeteorInstance Meteor;
            internal readonly int Order;
            internal Cell Cell;
            internal bool Indexed;
            internal bool Attached = true;
            internal double MinX;
            internal double MinY;
            internal double MaxX;
            internal double MaxY;

            internal Entry(MeteorGrid grid, MeteorInstance meteor, int order)
            {
                this.grid = grid;
                Meteor = meteor;
                Order = order;
            }

            internal void OnUpdated(MeteorInstance meteor)
            {
                if (!Attached) return;
                Position2D position = meteor.Position;
                if (Indexed &&
                    position.X >= MinX && position.X < MaxX &&
                    position.Y >= MinY && position.Y < MaxY)
                    return;
                grid.OnUpdated(this);
            }
            internal void OnDestroyed(MeteorInstance meteor) => grid.OnDestroyed(this);
        }

        private readonly struct Cell : IEquatable<Cell>
        {
            internal readonly int X;
            internal readonly int Y;

            internal Cell(int x, int y)
            {
                X = x;
                Y = y;
            }

            public bool Equals(Cell other) => X == other.X && Y == other.Y;
            public override bool Equals(object obj) => obj is Cell other && Equals(other);
            public override int GetHashCode() => unchecked(X * 397 ^ Y);
        }
    }
}
