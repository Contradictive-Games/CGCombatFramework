using System.Collections.Generic;

namespace CG.CombatFramework
{
    public sealed class HitCollector
    {
        private static readonly Stack<HitCollector> pool = new();

        private readonly List<HitCandidate> hits = new();
        private readonly Dictionary<IUnit, int> seen = new(ReferenceComparer<IUnit>.Instance);
        private readonly List<HitCandidate> sorted = new();
        private float[] distances = new float[32];
        private int[] order = new int[32];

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
            int count = hits.Count;
            if(count < 2) return;
            if(distances.Length < count)
            {
                int size = System.Math.Max(count, distances.Length * 2);
                distances = new float[size];
                order = new int[size];
            }

            bool moved = false;
            for(int i = 0; i < count; i++)
            {
                float distance = hits[i].Distance;
                int j = i - 1;
                while(j >= 0 && distances[j] > distance)
                {
                    distances[j + 1] = distances[j];
                    order[j + 1] = order[j];
                    j--;
                }
                distances[j + 1] = distance;
                order[j + 1] = i;
                if(j + 1 != i) moved = true;
            }
            if(!moved) return;

            sorted.Clear();
            for(int i = 0; i < count; i++)
            {
                sorted.Add(hits[order[i]]);
            }
            for(int i = 0; i < count; i++)
            {
                hits[i] = sorted[i];
            }
            sorted.Clear();
        }


        public bool Contains(IUnit unit) => unit != null && seen.ContainsKey(unit);
    }
}
