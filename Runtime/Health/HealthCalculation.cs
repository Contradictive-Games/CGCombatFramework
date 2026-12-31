namespace CG.CombatFramework
{
    public struct HealthCalculation
    {
        public readonly ActionContext Context;
        public readonly IUnit TargetUnit;
        public readonly DamageType DamageType;
        public readonly float Requested;
        public readonly bool IsHeal;
        public readonly bool IsPeriodic;
        public readonly bool CannotCrit;
        public readonly bool CannotBlock;
        public float Amount;
        public float Absorbed;
        public bool IsCrit;
        public HitResult Result;

        public HealthCalculation(in DamageRequest request, IUnit targetUnit)
        {
            Context = request.Context;
            TargetUnit = targetUnit;
            DamageType = request.Type;
            Requested = request.Amount;
            IsHeal = false;
            IsPeriodic = request.Has(DamageFlags.Periodic);
            CannotCrit = request.Has(DamageFlags.CannotCrit);
            CannotBlock = request.Has(DamageFlags.CannotBlock);
            Amount = request.Amount;
            Absorbed = 0f;
            IsCrit = false;
            Result = HitResult.Hit;
        }

        public HealthCalculation(in HealRequest request, IUnit targetUnit)
        {
            Context = request.Context;
            TargetUnit = targetUnit;
            DamageType = null;
            Requested = request.Amount;
            IsHeal = true;
            IsPeriodic = request.Has(HealFlags.Periodic);
            CannotCrit = request.Has(HealFlags.CannotCrit);
            CannotBlock = request.Has(HealFlags.CannotBlock);
            Amount = request.Amount;
            Absorbed = 0f;
            IsCrit = false;
            Result = HitResult.Hit;
        }

        public readonly bool IsCancelled => Result != HitResult.Hit;

        public void Cancel(HitResult result)
        {
            Result = result;
            Amount = 0f;
        }
    }
}
