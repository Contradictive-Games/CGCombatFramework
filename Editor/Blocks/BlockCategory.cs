using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace CG.CombatFramework.Editor
{
    public enum BlockCategory
    {
        Other,
        Action,
        Delivery,
        Targeting,
        Condition,
        Scaler,
        Gate,
        FireMode,
        DamageStep,
        HealStep,
        PipelineStep,
        Regen,
        Behavior,
        Trigger,
        Data
    }

    public static class BlockCategories
    {
        private static readonly BlockCategory[] all = (BlockCategory[])Enum.GetValues(typeof(BlockCategory));

        public static BlockCategory Of(Type type)
        {
            if(type == null) return BlockCategory.Other;
            if(IsTrigger(type)) return BlockCategory.Trigger;
            if(typeof(IAction).IsAssignableFrom(type)) return BlockCategory.Action;
            if(typeof(IDelivery).IsAssignableFrom(type)) return BlockCategory.Delivery;
            if(typeof(ITargeting).IsAssignableFrom(type)) return BlockCategory.Targeting;
            if(typeof(ICondition).IsAssignableFrom(type)) return BlockCategory.Condition;
            if(typeof(IValueScaler).IsAssignableFrom(type)) return BlockCategory.Scaler;
            if(typeof(IFireGate).IsAssignableFrom(type)) return BlockCategory.Gate;
            if(typeof(IFireMode).IsAssignableFrom(type)) return BlockCategory.FireMode;
            if(typeof(IPipelineStep).IsAssignableFrom(type)) return BlockCategory.PipelineStep;
            if(typeof(IDamageStep).IsAssignableFrom(type)) return BlockCategory.DamageStep;
            if(typeof(IHealStep).IsAssignableFrom(type)) return BlockCategory.HealStep;
            if(typeof(IRegenRule).IsAssignableFrom(type)) return BlockCategory.Regen;
            if(typeof(IStatusEffectBehavior).IsAssignableFrom(type)) return BlockCategory.Behavior;
            if(typeof(IDefinitionData).IsAssignableFrom(type)) return BlockCategory.Data;
            return BlockCategory.Other;
        }

        public static string Label(BlockCategory category) => ObjectNames.NicifyVariableName(category.ToString());

        public static string ClassName(BlockCategory category) => "cg-" + category.ToString().ToLowerInvariant();

        public static void Apply(VisualElement element, BlockCategory category)
        {
            Clear(element);
            element.AddToClassList(ClassName(category));
        }

        public static void Clear(VisualElement element)
        {
            foreach(var each in all)
            {
                element.RemoveFromClassList(ClassName(each));
            }
        }

        private static bool IsTrigger(Type type)
        {
            for(var current = type; current != null; current = current.BaseType)
            {
                if(current.IsGenericType && current.GetGenericTypeDefinition() == typeof(TriggerBehavior<>)) return true;
            }
            return false;
        }
    }
}
