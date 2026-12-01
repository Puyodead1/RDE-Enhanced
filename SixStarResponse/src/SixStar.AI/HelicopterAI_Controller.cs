using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class HelicopterAI_Controller : VehicleAI_Controller
{
	public static HelicopterAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Chopper";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		if (ai is HunterAI)
		{
			return false;
		}
		if (ai is BuzzardAI)
		{
			return false;
		}
		if (ai is ValkyrieAI)
		{
			return false;
		}
		if (!(ai is HelicopterAI))
		{
			return ai is AttackHelicopterAI;
		}
		return true;
	}
}
