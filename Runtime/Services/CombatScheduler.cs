using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    public static class CombatScheduler
    {
        private const int k_InitialCapacity = 16;

        private struct Pending
        {
            public int Key;
            public float Due;
            public IDelivery[] Deliveries;
            public DeliveryContext Delivery;
            public IAction[] Actions;
            public ActionContext Action;
            public bool NeedsSource;

            public IUnit Source => Deliveries != null ? Delivery.Action.SourceUnit : Action.SourceUnit;
        }

        private static Pending[] pending = new Pending[k_InitialCapacity];
        private static readonly List<Pending> cancelling = new();
        private static int count;
        private static int watchedSources;
        private static float nextDue = float.MaxValue;
        private static int nextKey;

        internal static int Count => count;

        public static int Schedule(float delay, IDelivery[] deliveries, in DeliveryContext ctx, bool cancelIfSourceDies = false)
        {
            if (deliveries == null) return 0;
            EnsureTicking();
            int key = ++nextKey;
            float wait = Mathf.Max(0f, delay);
            Add(new Pending
            {
                Key = key,
                Due = CombatServices.Time + wait,
                Deliveries = deliveries,
                Delivery = ctx,
                NeedsSource = cancelIfSourceDies
            });
            var source = ctx.Action.SourceUnit;
            GameEvents.Raise(source, new ScheduledEvent(source, key, wait, ctx.Action.Cause, ctx.Origin, ctx.AimPoint));
            return key;
        }

        public static int Schedule(float delay, IAction[] actions, in ActionContext ctx, bool cancelIfSourceDies = false)
        {
            if (actions == null || actions.Length == 0) return 0;
            EnsureTicking();
            int key = ++nextKey;
            float wait = Mathf.Max(0f, delay);
            Add(new Pending
            {
                Key = key,
                Due = CombatServices.Time + wait,
                Actions = actions,
                Action = ctx,
                NeedsSource = cancelIfSourceDies
            });
            var source = ctx.SourceUnit;
            GameEvents.Raise(source, new ScheduledEvent(source, key, wait, ctx.Cause, ctx.Hit.Point, ctx.Hit.Point));
            return key;
        }

        public static bool Cancel(int key)
        {
            for(int i = 0; i < count; i++)
            {
                if(pending[i].Key != key) continue;
                CancelAt(i, ScheduleCancelReason.Cancelled);
                return true;
            }
            return false;
        }

        public static int CancelFrom(IUnit source)
        {
            if(source == null) return 0;
            int cancelled = 0;
            for(int i = count - 1; i >= 0; i--)
            {
                if(i >= count || !ReferenceEquals(pending[i].Source, source)) continue;
                CancelAt(i, ScheduleCancelReason.Cancelled);
                cancelled++;
            }
            return cancelled;
        }

        private static void CancelAt(int index, ScheduleCancelReason reason)
        {
            var removed = pending[index];
            count--;
            System.Array.Copy(pending, index + 1, pending, index, count - index);
            pending[count] = default;
            if(removed.NeedsSource) watchedSources--;
            var source = removed.Source;
            GameEvents.Raise(source, new ScheduleCancelledEvent(source, removed.Key, reason));
        }

        public static void Clear()
        {
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                cancelling.Add(pending[i]);
            }
            Empty();
            for (int i = 0; i < cancelling.Count; i++)
            {
                var source = cancelling[i].Source;
                GameEvents.Raise(source, new ScheduleCancelledEvent(source, cancelling[i].Key, ScheduleCancelReason.Cleared));
            }
            cancelling.Clear();
        }

        private static void Add(in Pending item)
        {
            if(count == pending.Length) System.Array.Resize(ref pending, count * 2);
            pending[count++] = item;
            if(item.NeedsSource) watchedSources++;
            if(item.Due < nextDue) nextDue = item.Due;
        }

        private static void Empty()
        {
            System.Array.Clear(pending, 0, count);
            count = 0;
            watchedSources = 0;
            nextDue = float.MaxValue;
        }

        private static void EnsureTicking() => _ = CombatServices.TickSource;

        internal static void RunDue()
        {
            float now = CombatServices.Time;
            if(watchedSources == 0 && now < nextDue) return;
            for (int i = 0; i < count;)
            {
                if (pending[i].NeedsSource && !(pending[i].Source?.IsAlive ?? false))
                {
                    CancelAt(i, ScheduleCancelReason.SourceDied);
                    continue;
                }
                if(pending[i].Due > now)
                {
                    i++;
                    continue;
                }
                var due = pending[i];
                pending[i] = pending[--count];
                pending[count] = default;
                if(due.NeedsSource) watchedSources--;
                var source = due.Source;
                GameEvents.Raise(source, new ScheduleResolvedEvent(source, due.Key));
                if (due.Deliveries != null) due.Deliveries.DeliverAll(in due.Delivery);
                else Actions.ApplyAll(due.Actions, in due.Action);
            }

            nextDue = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if(pending[i].Due < nextDue) nextDue = pending[i].Due;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStatics()
        {
            Empty();
            cancelling.Clear();
            nextKey = 0;
        }
    }
}
