using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Combat Ticker")]
    public sealed class CombatTicker : MonoBehaviour, ITickSource
    {
        [Header("Settings")]
        [Tooltip("Seconds between each tick")]
        [SerializeField, Min(0f)] private float interval = 0f;
        [SerializeField] private bool useUnscaledTime = false;
        [Tooltip("How many 'catc-up' ticks we will do in one frame after any sort of delay (like lag)")]
        [SerializeField, Min(1)] private int maxTickStepsPerFrame = 5;

        private readonly List<ITickable> tickables = new();
        private readonly Dictionary<ITickable, int> indices = new(ReferenceComparer<ITickable>.Instance);
        private int removed;

        private bool ticking;
        private float accumulator;

        public float Interval
        {
            get => interval;
            set => interval = Mathf.Max(0f, value);
        }
        public bool UseUnscaledTime
        {
            get => useUnscaledTime;
            set => useUnscaledTime = value;
        }

        public void Register(ITickable tickable)
        {
            if(tickable == null || !indices.TryAdd(tickable, tickables.Count)) return;
            tickables.Add(tickable);
        }

        public void Unregister(ITickable tickable)
        {
            if(tickable == null || !indices.Remove(tickable, out int index)) return;
            tickables[index] = null;
            removed++;
            if(!ticking) Compact();
        }


        private void Update()
        {
            if(CombatServices.IsPaused) return;

            float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if(interval <= 0f)
            {
                Step(deltaTime);
                return;
            }

            accumulator = Mathf.Min(accumulator + deltaTime, interval * maxTickStepsPerFrame);
            while(accumulator >= interval)
            {
                accumulator -= interval;
                Step(interval);
            }
        }


        internal void Step(float deltaTime)
        {
            using var sample = CombatProfiler.Tick.Auto();

            ticking = true;
            try
            {
                int count = tickables.Count;
                for(int i = 0; i < count; i++)
                {
                    var tickable = tickables[i];
                    if(tickable == null) continue;
                    try {
                        tickable.Tick(deltaTime);
                    }
                    catch(System.Exception e)
                    {
                        Debug.LogException(e, tickable as Object);
                    }
                }
            }
            finally
            {
                ticking = false;
                Compact();
            }
        }

        private void Compact()
        {
            if(removed == 0 || removed * 4 < tickables.Count) return;
            int kept = 0;
            for(int i = 0; i < tickables.Count; i++)
            {
                var tickable = tickables[i];
                if(tickable == null) continue;
                if(kept != i)
                {
                    tickables[kept] = tickable;
                    indices[tickable] = kept;
                }
                kept++;
            }
            tickables.RemoveRange(kept, tickables.Count - kept);
            removed = 0;
        }
    }
}
