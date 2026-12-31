using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CG.CombatFramework.Editor
{
    public static class BlockSummary
    {
        private const string k_Separator = " · ";
        private const int k_FallbackParts = 3;
        private const string k_TypeColors = "TypeColors";

        private static readonly Regex token = new(@"\{(\w+)(\?)?(?::(%))?\}");

        private static readonly Dictionary<Type, string> templates = new()
        {
            { typeof(AllOfCondition), "{conditions} conditions" },
            { typeof(AnyOfCondition), "{conditions} conditions" },
            { typeof(ChanceCondition), "{chance:%}" },
            { typeof(DistanceCondition), "{minDistance}–{maxDistance}m" },
            { typeof(HasStatusEffectCondition), "{effect} · {minStacks}+ stacks · {subject?}" },
            { typeof(HasTagCondition), "{tag} · {subject?}" },
            { typeof(HitZoneCondition), "{zoneTag}" },
            { typeof(IsAliveCondition), "{subject?}" },
            { typeof(NotCondition), "{condition}" },
            { typeof(ProcDepthCondition), "below {below}" },
            { typeof(StatCompareCondition), "{stat} {comparison} {value} · {subject?}" },
            { typeof(ResourceThresholdCondition), "{resource} {comparison} {fraction:%} · {subject?}" },

            { typeof(BoxTargeting), "{length}x{width}m" },
            { typeof(ChainTargeting), "{jumps} jumps · {jumpRange}m" },
            { typeof(ConeTargeting), "{angle}° · {range}m" },
            { typeof(EveryoneTargeting), "{maxDistance?}m · {includeSource?}" },
            { typeof(RaycastTargeting), "{range}m · {radius?}m radius · {spreadDegrees?}° spread · pierce {pierce?}" },
            { typeof(SphereTargeting), "{radius}m · {center?}" },
            { typeof(UnitTargeting), "{subject}" },

            { typeof(HitDelivery), "{targeting} · {filters?} filters · {actions} actions" },
            { typeof(DelayedDelivery), "{delay}s" },
            { typeof(MoveOriginDelivery), "{from} · {direction?}" },
            { typeof(MultiDelivery), "{deliveries} deliveries" },
            { typeof(AtPointDelivery), "{actions} actions" },
            { typeof(ProjectileDelivery), "{prefab} · {speed}m/s · pierce {pierce?} · {bounces?} bounces" },
            { typeof(RadialDelivery), "x{count} · {arc}°" },
            { typeof(RepeatDelivery), "x{count}" },
            { typeof(WeightedRandomDelivery), "{options} options" },

            { typeof(ApplyStatusEffectAction), "{effect} · x{stacks} · {subject?}" },
            { typeof(DamageAction), "{amount} · {type} · {subject?} · {onHit?} on hit · {onAvoided?} on avoided" },
            { typeof(DespawnAction), "{reason} · {subject?}" },
            { typeof(DispelEffectsAction), "{category} · max {max} · {subject?}" },
            { typeof(HealAction), "{amount} · {subject?}" },
            { typeof(KnockbackAction), "{force} · {direction?} · {subject?}" },
            { typeof(ModifyResourceAction), "{amount} · {resource} · {drain?} · {subject?}" },
            { typeof(SpawnUnitAction), "{prefab}" },
            { typeof(AddAmmoAction), "+{amount} · {slot}" },
            { typeof(ReduceCooldownAction), "{seconds}s · {finish?} · {pick?} · {slot}" },
            { typeof(ConditionalAction), "{conditions} conditions · {then} then · {otherwise?} else" },
            { typeof(DelayAction), "{delay}s · {actions} actions" },
            { typeof(DeliverAction), "{deliverFrom} · {deliveries} deliveries" },
            { typeof(KillAction), "{subject?}" },
            { typeof(ReviveAction), "{health:%} · {subject?}" },
            { typeof(TeleportAction), "{to} · {subject?}" },
            { typeof(ConsumeStacksAction), "{effect} · {minimumStacks}+ stacks · {actions?} actions" },
            { typeof(RemoveEffectAction), "{effect} · {subject?}" },

            { typeof(ClampScaler), "{minimum}–{maximum}" },
            { typeof(DistanceFalloffScaler), "{start}–{end}m · min {minimum:%}" },
            { typeof(EffectStacksScaler), "{effect} · +{perStack:%} per stack" },
            { typeof(PercentOfResourceScaler), "{percent:%} · {resource} · {part}" },
            { typeof(PowerScaler), "x{weight}" },
            { typeof(RandomVarianceScaler), "±{variance:%}" },
            { typeof(StacksScaler), "+{perExtraStack:%} per extra stack" },
            { typeof(StatScaler), "{stat} · {mode}" },

            { typeof(BurstFire), "{shots} shots · {interval}s apart" },
            { typeof(ChannelFire), "{pulseInterval}s pulses · {maxDuration?}s max · {toggle?}" },
            { typeof(ChargeFire), "{maxChargeTime}s charge · min {minimumCharge:%}" },

            { typeof(AmmoGate), "{magazineSize} rounds · {reloadSeconds}s reload" },
            { typeof(ChargesGate), "{maxCharges} charges · {rechargeSeconds}s each" },
            { typeof(ConditionGate), "{conditions} conditions" },
            { typeof(CooldownGate), "{seconds}s" },
            { typeof(ResourceCostGate), "{cost} · {resource}" },

            { typeof(ArmorStep), "{armorStat} · halves at {halfAt}" },
            { typeof(HitChanceStep), "{hitChanceStat}" },
            { typeof(CritStrikeStep), "{critChanceStat} · {critMultiplierStat}" },
            { typeof(DamageResistanceStep), "cap {cap:%}" },
            { typeof(EvadeStep), "{evadeChance} · cap {cap:%}" },
            { typeof(FlatReductionStep), "{reduction}" },
            { typeof(FriendlyFireStep), "self damage {allowSelfDamage}" },
            { typeof(HitboxMultiplierStep), "{weakPointBonus}" },
            { typeof(ImmuneWithTagStep), "{tag}" },
            { typeof(MinimumDamageStep), "{minimum} · {minimumShare?:%} of hit" },
            { typeof(ShieldAbsorbStep), "{shield} · {absorbShare:%}" },
            { typeof(StatusModifierStep), "" },
            { typeof(DeathSaveStep), "" },

            { typeof(HealAbsorbStep), "" },
            { typeof(StatMultiplierStep), "{sourceStat} · {targetStat}" },

            { typeof(DecayRegen), "-{perSecond}/s · floor {floorPercent?:%}" },
            { typeof(DelayAfterLoss), "{delay}s · {then}" },
            { typeof(FlatRegen), "{perSecond}/s" },
            { typeof(PercentOfMaxRegen), "{percentPerSecond}% max/s" },
            { typeof(RampUpRegen), "{startPerSecond}→{fullPerSecond}/s" },

            { typeof(ActionsBehavior), "{when} · {actions} actions" },
            { typeof(DamageModifierBehavior), "{side} x{multiplier} · {against} · {conditions?} conditions" },
            { typeof(DeathSaveBehavior), "to {healTo:%} · {cooldown?}s cooldown · {actions?} actions" },
            { typeof(EmpowerNextBehavior), "x{multiplier} · {forceCrit?} · {flags?} · {abilities?} abilities · {onHit?} on hit" },
            { typeof(HealAbsorbBehavior), "{amount}" },
            { typeof(StatModifiersBehavior), "{modifiers} modifiers" },
            { typeof(WhileBehavior), "{effect} · {conditions} conditions" },

            { typeof(OnDamageDealtTrigger), "{when?} · {actions} actions · {critsOnly?} · {cooldown?}s cooldown" },
            { typeof(OnDamageTakenTrigger), "{when?} · {actions} actions · {critsOnly?} · {cooldown?}s cooldown" },
            { typeof(OnDiedTrigger), "{actions} actions" },
            { typeof(OnKillTrigger), "{actions} actions · {directOnly?} · {cooldown?}s cooldown" }
        };

        public static void Register(Type type, string template)
        {
            if(type != null) templates[type] = template;
        }

        public static bool TypeColors => StudioPrefs.Get(k_TypeColors, true);

        public static void Options(GenericMenu menu, string prefix = "")
        {
            StudioPrefs.Toggle(menu, prefix + "Type Colors", k_TypeColors, true);
        }

        public static string Of(SerializedProperty property) => Of(property, false);

        public static string Of(SerializedProperty property, bool rich)
        {
            var type = BlockTypes.ValueType(property);
            if(type == null) return string.Empty;
            rich &= TypeColors;
            return templates.TryGetValue(type, out var template) ? Fill(template, property, rich) : Fallback(property, rich);
        }

        private static string Fill(string template, SerializedProperty property, bool rich)
        {
            var kept = new List<string>();
            foreach(var part in template.Split(new[] { k_Separator }, StringSplitOptions.None))
            {
                bool empty = false;
                string text = token.Replace(part, match =>
                {
                    string value = Format(property.FindPropertyRelative(match.Groups[1].Value), match.Groups[2].Success, match.Groups[3].Success, rich);
                    if(string.IsNullOrEmpty(value)) empty = true;
                    return value;
                });
                if(!empty) kept.Add(text);
            }
            return string.Join(k_Separator, kept);
        }

        private static string Fallback(SerializedProperty property, bool rich)
        {
            var parts = new List<string>();
            foreach(var child in BlockTypes.Children(property))
            {
                if(parts.Count >= k_FallbackParts) break;
                if(child.propertyType == SerializedPropertyType.Generic || child.propertyType == SerializedPropertyType.ManagedReference) continue;
                string value = Format(child, true, false, rich);
                if(string.IsNullOrEmpty(value)) continue;
                bool number = child.propertyType == SerializedPropertyType.Float || child.propertyType == SerializedPropertyType.Integer;
                parts.Add(number ? $"{child.displayName} {value}" : value);
            }
            return string.Join(k_Separator, parts);
        }

        private static string Format(SerializedProperty property, bool optional, bool percent, bool rich)
        {
            if(property == null) return null;
            switch(property.propertyType)
            {
                case SerializedPropertyType.Float:
                    return Number(property.floatValue, optional, percent);
                case SerializedPropertyType.Integer:
                    return Number(property.intValue, optional, percent);
                case SerializedPropertyType.Boolean:
                    if(optional) return property.boolValue ? property.displayName : null;
                    return property.boolValue ? "on" : "off";
                case SerializedPropertyType.Enum:
                    return EnumText(property, optional);
                case SerializedPropertyType.ObjectReference:
                    return rich ? Colored(property.objectReferenceValue) : NameOf(property.objectReferenceValue);
                case SerializedPropertyType.String:
                    return string.IsNullOrEmpty(property.stringValue) ? null : property.stringValue;
                case SerializedPropertyType.ManagedReference:
                    var type = BlockTypes.ValueType(property);
                    return type == null ? null : BlockTypes.DisplayName(type);
                case SerializedPropertyType.Generic:
                    if(property.isArray) return optional && property.arraySize == 0 ? null : property.arraySize.ToString(CultureInfo.InvariantCulture);
                    return Scalable(property, percent);
                default:
                    return null;
            }
        }

        private static string Scalable(SerializedProperty property, bool percent)
        {
            var baseValue = property.FindPropertyRelative(nameof(ScalableValue.Base));
            var scalers = property.FindPropertyRelative(nameof(ScalableValue.Scalers));
            if(baseValue == null || scalers == null) return null;
            string text = Number(baseValue.floatValue, false, percent);
            return scalers.arraySize > 0 ? "~" + text : text;
        }

        private static string Number(float value, bool optional, bool percent)
        {
            if(optional && Mathf.Approximately(value, 0f)) return null;
            return percent
                ? (value * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                : value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string EnumText(SerializedProperty property, bool optional)
        {
            int index = property.enumValueIndex;
            if(index >= 0)
            {
                if(optional && index == 0) return null;
                return property.enumDisplayNames[index];
            }

            var field = BlockTypes.FieldOf(property);
            if(field == null || !field.FieldType.IsEnum) return null;
            if(optional && property.enumValueFlag == 0) return null;
            var names = Enum.ToObject(field.FieldType, property.enumValueFlag).ToString().Split(new[] { ", " }, StringSplitOptions.None);
            for(int i = 0; i < names.Length; i++)
            {
                names[i] = ObjectNames.NicifyVariableName(names[i]);
            }
            return string.Join(" + ", names);
        }

        private static string NameOf(UnityEngine.Object value)
        {
            if(value == null) return null;
            return value is GameDefinition definition ? definition.DisplayName : value.name;
        }

        private static string Colored(UnityEngine.Object value)
        {
            string name = NameOf(value);
            var color = DatabaseCatalog.ColorOf(value);
            if(name == null || !color.HasValue) return name;
            return $"<color=#{ColorUtility.ToHtmlStringRGB(CombatEditorStyles.Readable(color.Value))}>{name}</color>";
        }
    }
}
