using System.Collections.Generic;
using UnityEngine;

namespace CG.CombatFramework
{
    public static class CombatScheduler
    {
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

        private static readonly List<Pending> pending = new();
        private static readonly List<Pending> cancelling = new();
        private static int nextKey;

        internal static int Count => pending.Count;

        public static int Schedule(float delay, IDelivery[] deliveries, in DeliveryContext ctx, bool cancelIfSourceDies = false)
        {
            if (deliveries == null) return 0;
            EnsureTicking();
            int key = ++nextKey;
            float wait = Mathf.Max(0f, delay);
            pending.Add(new Pending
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
            pending.Add(new Pending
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
            for(int i = 0; i < pending.Count; i++)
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
            for(int i = pending.Count - 1; i >= 0; i--)
            {
                if(i >= pending.Count || !ReferenceEquals(pending[i].Source, source)) continue;
                CancelAt(i, ScheduleCancelReason.Cancelled);
                cancelled++;
            }
            return cancelled;
        }

        private static void CancelAt(int index, ScheduleCancelReason reason)
        {
            var removed = pending[index];
            pending.RemoveAt(index);
            var source = removed.Source;
            GameEvents.Raise(source, new ScheduleCancelledEvent(source, removed.Key, reason));
        }

        public static void Clear()
        {
            if (pending.Count == 0) return;
            cancelling.AddRange(pending);
            pending.Clear();
            for (int i = 0; i < cancelling.Count; i++)
            {
                var source = cancelling[i].Source;
                GameEvents.Raise(source, new ScheduleCancelledEvent(source, cancelling[i].Key, ScheduleCancelReason.Cleared));
            }
            cancelling.Clear();
        }

        private static void EnsureTicking() => _ = CombatServices.TickSource;

        internal static void RunDue()
        {
            float now = CombatServices.Time;
            for (int i = 0; i < pending.Count;)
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
                pending[i] = pending[pending.Count - 1];
                pending.RemoveAt(pending.Count - 1);
                var source = due.Source;
                GameEvents.Raise(source, new ScheduleResolvedEvent(source, due.Key));
                if (due.Deliveries != null) due.Deliveries.DeliverAll(in due.Delivery);
                else Actions.ApplyAll(due.Actions, in due.Action);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStatics()
        {
            pending.Clear();
            cancelling.Clear();
            nextKey = 0;
        }
    }
}
