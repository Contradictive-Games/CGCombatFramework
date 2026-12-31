namespace CG.CombatFramework
{
    public struct DamageCalculation
    {
        public readonly DamageRequest Request;
        public HealthCalculation Shared;

        public DamageCalculation(in DamageRequest request, IUnit targetUnit)
        {
            Request = request;
            Shared = new HealthCalculation(in request, targetUnit);
        }

        public readonly IUnit TargetUnit => Shared.TargetUnit;
        public readonly bool IsCancelled => Shared.IsCancelled;

        public float Amount
        {
            readonly get => Shared.Amount;
            set => Shared.Amount = value;
        }

        public float Absorbed
        {
            readonly get => Shared.Absorbed;
            set => Shared.Absorbed = value;
        }

        public bool IsCrit
        {
            readonly get => Shared.IsCrit;
            set => Shared.IsCrit = value;
        }

        public HitResult Result
        {
            readonly get => Shared.Result;
            set => Shared.Result = value;
        }

        public void Cancel(HitResult result) => Shared.Cancel(result);
    }
}
