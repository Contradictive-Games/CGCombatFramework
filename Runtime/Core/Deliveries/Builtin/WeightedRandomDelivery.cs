using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [Serializable]
    public sealed class WeightedDelivery
    {
        [Min(0f)] public float Weight = 1f;
        [FormerlySerializedAs("Emissions"), SerializeReference, SelectType] public IDelivery[] Deliveries = Array.Empty<IDelivery>();
    }

    [Serializable, TypeMenu("Weighted Random")]
    [BlockInfo("Picks one option at random, weighted, and runs its deliveries.", Example = "Chaos bolt: Fire weight 3, Frost 2, Lightning 1"), MovedFrom(false, sourceClassName: "WeightedRandomEmission")]
    public sealed class WeightedRandomDelivery : IDelivery
    {
        [SerializeField]
        private WeightedDelivery[] options = Array.Empty<WeightedDelivery>();

        public void Deliver(in DeliveryContext ctx)
        {
            float total = 0f;
            for(int i = 0; i < options.Length; i++)
            {
                if(options[i] != null) total += options[i].Weight;
            }
            if(total <= 0f) return;

            float roll = ctx.Action.Random.Range(0f, total);
            for(int i =0; i < options.Length; i++)
            {
                var option = options[i];
                if(option == null) continue;
                roll -= option.Weight;
                if(roll <= 0f)
                {
                    option.Deliveries.DeliverAll(in ctx);
                    return;
                }
            }
        }
    }
}
