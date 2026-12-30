using MegaCrit.Sts2.Core.Entities.Powers;

namespace Rosmontisa.Scripts.Powers;

public class SensePower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}