namespace CG.CombatFramework
{
    internal static class DamageFilter
    {
        public static bool Passes(in DamageResult result, TakenWhen when, DamageType[] types, bool critsOnly, bool ignorePeriodic, float minimumDamage)
        {
            if(ignorePeriodic && result.Request.Has(DamageFlags.Periodic)) return false;
            if(!Matches(types, result.Request.Type)) return false;
            if(result.Avoided) return when != TakenWhen.Landed;
            if(!result.Landed || when == TakenWhen.Avoided) return false;
            if(critsOnly && !result.IsCrit) return false;
            return result.Total > 0f && result.Total >= minimumDamage;
        }

        private static bool Matches(DamageType[] types, DamageType type)
        {
            if(types == null || types.Length == 0) return true;
            if(type == null) return false;
            for(int i = 0; i < types.Length; i++)
            {
                if(ReferenceEquals(types[i], type)) return true;
            }
            return false;
        }
    }
}
