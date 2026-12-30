using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Flags]
    public enum ActionEvent
    {
        None = 0,
        Applied = 1 << 0,
        StacksIncreased = 1 << 1,
        StacksDecreased = 1 << 2,
        Tick = 1 << 3,
        Expired = 1 << 4,
        Dispelled = 1 << 5,
        Died = 1 << 6
    }

    [System.Serializable, TypeMenu("Actions")]
    [BlockInfo("Runs actions on the effect's events: applied, stacks up or down, every tick, expired, dispelled or died. Despawning never runs them.", Example = "Burn: Applied + Tick, Deal Damage 4 (Periodic)"), MovedFrom(false, sourceClassName: "PayloadsBehavior")]
    public sealed class ActionsBehavior : IStatusEffectBehavior
    {
        [SerializeField, Tooltip("When these actions will run, despawning never runs them")]
        private ActionEvent when = ActionEvent.Tick;
        [FormerlySerializedAs("payloads"), SerializeReference, SelectType]
        private IAction[] actions = System.Array.Empty<IAction>();


        public void OnApplied(StatusEffectInstance effect) => Run(ActionEvent.Applied, effect);
        public void OnTick(StatusEffectInstance effect) => Run(ActionEvent.Tick, effect);

        public void OnStacksChanged(StatusEffectInstance effect, int previousStacks)
        {
            if(effect.Stacks > previousStacks) Run(ActionEvent.StacksIncreased, effect);
            else if(effect.Stacks < previousStacks) Run(ActionEvent.StacksDecreased, effect);
        }

        public void OnRemoved(StatusEffectInstance effect, EffectRemoveReason reason)
        {
            switch (reason)
            {
                case EffectRemoveReason.Expired:
                    Run(ActionEvent.Expired, effect);
                    break;
                case EffectRemoveReason.Dispelled:
                    Run(ActionEvent.Dispelled, effect);
                    break;
                case EffectRemoveReason.Died:
                    Run(ActionEvent.Died, effect);
                    break;
            }
        }

        private void Run(ActionEvent evt, StatusEffectInstance effect)
        {
            if((when & evt) != 0) Actions.ApplyAll(actions, effect.CreateContext());
        }
    }
}
