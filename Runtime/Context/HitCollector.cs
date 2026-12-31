using System;
using System.Collections;
using System.Collections.Generic;

namespace CG.CombatFramework
{
    public sealed class HitCollector
    {
        private const int k_InitialCapacity = 32;
        private const int k_RunLength = 16;

        private static readonly Stack<HitCollector> pool = new();

        private readonly Dictionary<IUnit, int> seen = new(ReferenceComparer<IUnit>.Instance);
        private readonly OrderedHits ordered;
        private HitCandidate[] hits = new HitCandidate[k_InitialCapacity];
        private int[] order = new int[k_InitialCapacity];
        private int[] mergedOrder = new int[k_InitialCapacity];
        private float[] distances = new float[k_InitialCapacity];
        private float[] mergedDistances = new float[k_InitialCapacity];
        private int count;

        public IReadOnlyList<HitCandidate> Hits => ordered;
        internal int Count => count;

        public HitCollector() => ordered = new OrderedHits(this);

        public static HitCollector Rent()
        {
            return pool.Count > 0 ? pool.Pop() : new HitCollector();
        }

        public static void Return(HitCollector collector)
        {
            Array.Clear(collector.hits, 0, collector.count);
            collector.count = 0;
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
            if(count == hits.Length) Grow();
            seen.Add(unit, count);
            hits[count] = new HitCandidate(unit, hit.AtDistance(distance), distance);
            order[count] = count;
            count++;
            return true;
        }

        public void SortByDistance()
        {
            if(count < 2) return;
            for(int start = 0; start < count; start += k_RunLength)
            {
                SortRun(start, Math.Min(start + k_RunLength, count));
            }
            for(int width = k_RunLength; width < count; width *= 2)
            {
                for(int start = 0; start < count; start += width * 2)
                {
                    Merge(start, Math.Min(start + width, count), Math.Min(start + width * 2, count));
                }
                (distances, mergedDistances) = (mergedDistances, distances);
                (order, mergedOrder) = (mergedOrder, order);
            }
        }

        public bool Contains(IUnit unit) => unit != null && seen.ContainsKey(unit);

        internal ref readonly HitCandidate At(int index) => ref hits[order[index]];

        private void SortRun(int start, int end)
        {
            for(int i = start; i < end; i++)
            {
                float distance = hits[i].Distance;
                int j = i - 1;
                while(j >= start && distances[j] > distance)
                {
                    distances[j + 1] = distances[j];
                    order[j + 1] = order[j];
                    j--;
                }
                distances[j + 1] = distance;
                order[j + 1] = i;
            }
        }

        private void Merge(int start, int middle, int end)
        {
            int left = start;
            int right = middle;
            for(int i = start; i < end; i++)
            {
                bool takeLeft = left < middle && (right >= end || distances[left] <= distances[right]);
                int from = takeLeft ? left++ : right++;
                mergedDistances[i] = distances[from];
                mergedOrder[i] = order[from];
            }
        }

        private void Grow()
        {
            int size = hits.Length * 2;
            Array.Resize(ref hits, size);
            Array.Resize(ref order, size);
            mergedOrder = new int[size];
            distances = new float[size];
            mergedDistances = new float[size];
        }

        private sealed class OrderedHits : IReadOnlyList<HitCandidate>
        {
            private readonly HitCollector owner;

            public OrderedHits(HitCollector owner) => this.owner = owner;

            public int Count => owner.count;

            public HitCandidate this[int index]
            {
                get
                {
                    if((uint)index >= (uint)owner.count) throw new ArgumentOutOfRangeException(nameof(index));
                    return owner.At(index);
                }
            }

            public IEnumerator<HitCandidate> GetEnumerator()
            {
                for(int i = 0; i < owner.count; i++)
                {
                    yield return owner.At(i);
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
