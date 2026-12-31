namespace CG.CombatFramework
{
    public struct HealCalculation
    {
        public readonly HealRequest Request;
        public readonly IUnit TargetUnit;
        public float Amount;
        public bool IsCrit;

        public HealCalculation(in HealRequest request, IUnit targetUnit)
        {
            Request = request;
            TargetUnit = targetUnit;
            Amount = request.Amount;
            IsCrit = false;
            IsBlocked = false;
        }

        public bool IsBlocked { get; private set; }

        public void Block()
        {
            IsBlocked = true;
            Amount = 0f;
        }
    }
}
