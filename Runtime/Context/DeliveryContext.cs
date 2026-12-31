using Vector3 = UnityEngine.Vector3;

namespace CG.CombatFramework
{
    public enum OriginPoint { Origin, AimPoint, Source, Target }

    public readonly struct DeliveryContext
    {
        public readonly ActionContext Action;
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;
        public readonly Vector3 AimPoint;

        public DeliveryContext(in ActionContext action, Vector3 origin, Vector3 direction, Vector3 aimPoint)
        {
            Action = action;
            Origin = origin;
            Direction = direction;
            AimPoint = aimPoint;
        }

        public static DeliveryContext FromUnit(IUnit source, IGameDefinition cause, float power = 1f, IGameRandom random = null, EmpowerNextBehavior empower = null)
        {
            var action = new ActionContext(source, cause, null, default, power, 1, 0, random, 0f, empower);
            if (source.TryGet<IAimProvider>(out var aim))
            {
                return new DeliveryContext(in action, aim.Origin, aim.Direction, aim.AimPoint);
            }
            var tf = source.Transform;
            return new DeliveryContext(in action, tf.position, tf.forward, tf.position + tf.forward * 10f);
        }

        public Vector3 PointAt(OriginPoint center)
        {
            switch (center)
            {
                case OriginPoint.AimPoint: return AimPoint;
                case OriginPoint.Source:
                    var source = Action.SourceUnit;
                    return source != null ? source.Transform.position : Origin;
                case OriginPoint.Target:
                    var target = Action.TargetUnit;
                    return target != null ? target.Transform.position : Origin;
                default: return Origin;
            }
        }
    }
}
