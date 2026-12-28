using System.Collections.Generic;

namespace CG.CombatFramework
{
    public sealed class HitCollector
    {
        private static readonly Stack<HitCollector> pool = new();

        private readonly List<HitCandidate> hits = new();
        private readonly Dictionary<IUnit, int> seen = new();

        public IReadOnlyList<HitCandidate> Hits => hits;

        public static HitCollector Rent()
        {
            return pool.Count > 0 ? pool.Pop() : new HitCollector();
        }

        public static void Return(HitCollector collector)
        {
            collector.hits.Clear();
            collector.seen.Clear();
            pool.Push(collector);
        }

        public bool Add(IUnit unit, in HitData hit, float distance)
        {
            if(unit == null || !unit.IsSpawned) return false;
            if(seen.TryGetValue(unit, out int index))
            {
                if(distance < hits[index].Distance) hits[index] = new HitCandidate(unit, hit.AtDistance(distance), distance);
                return false;
            }
            seen.Add(unit, hits.Count);
            hits.Add(new HitCandidate(unit, hit.AtDistance(distance), distance));
            return true;
        }

        public void SortByDistance()
        {
            for(int i = 1; i < hits.Count; i++)
            {
                var current = hits[i];
                int j = i - 1;
                while(j >= 0 && hits[j].Distance > current.Distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = current;
            }
        }


        public bool Contains(IUnit unit) => unit != null && seen.ContainsKey(unit);
    }
}
