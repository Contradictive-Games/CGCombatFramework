namespace CG.CombatFramework
{
    public enum Subject
    {
        Target, //who received (was hit)
        Source, //who sent (created)
        Owner //source unit owner (e.g: player on summoned turret)
    }

    public struct ActionContext
    {
        public readonly UnitHandle Source;
        public UnitHandle Target;
        public readonly IGameDefinition Cause;
        public HitData Hit;
        public readonly float Power;
        public readonly int Stacks;
        public readonly int ProcDepth;
        public readonly float Amount;
        public readonly EmpowerNextBehavior Empower;
        private readonly IGameRandom random;

        public ActionContext(IUnit sourceUnit, IGameDefinition cause, IUnit targetUnit = null, in HitData data = default,
            float power = 1f, int stacks = 1, int procDepth = 0, IGameRandom random = null, float amount = 0f, EmpowerNextBehavior empower = null)
        {
            Source = new UnitHandle(sourceUnit);
            Target = new UnitHandle(targetUnit);
            Cause = cause;
            Hit = data;
            Power = power;
            Stacks = stacks;
            ProcDepth = procDepth;
            Amount = amount;
            Empower = empower;
            this.random = random;
        }

        private ActionContext(in ActionContext from, UnitHandle target, in HitData hit, int procDepth, int stacks, EmpowerNextBehavior empower)
        {
            Source = from.Source;
            Target = target;
            Cause = from.Cause;
            Hit = hit;
            Power = from.Power;
            Stacks = stacks;
            ProcDepth = procDepth;
            Amount = from.Amount;
            random = from.random;
            Empower = empower;
        }


        public readonly IUnit SourceUnit => Source.Get();
        public readonly IUnit TargetUnit => Target.Get();
        public readonly IGameRandom Random => random ?? CombatServices.Random;

        public readonly IUnit GetUnit(Subject subject) => subject switch
        {
            Subject.Target => TargetUnit,
            Subject.Owner => SourceUnit?.Root(),
            _ => SourceUnit
        };

        /// <summary>
        /// Create a new ActionContext with same parameters but aimed at another target
        /// </summary>
        /// <param name="target"></param>
        /// <param name="hit"></param>
        /// <returns></returns>
        public readonly ActionContext Retarget(IUnit target, in HitData hit)
        {
            var aimed = this;
            aimed.Aim(target, in hit);
            return aimed;
        }

        internal void Aim(IUnit target, in HitData hit)
        {
            Target = new UnitHandle(target);
            Hit = hit;
        }

        public readonly ActionContext Nested(IUnit target) => new(in this, new UnitHandle(target), in Hit, ProcDepth + 1, Stacks, Empower);
        public readonly ActionContext ForStacks(int stacks) => new(in this, Target, in Hit, ProcDepth, stacks, Empower);
        internal readonly ActionContext WithoutEmpower() => new(in this, Target, in Hit, ProcDepth, Stacks, null);
    }
}
