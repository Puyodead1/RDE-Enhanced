using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class GroundAI_Controller : VehicleAI_Controller
{
	public static GroundAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Ground";

	protected override string Model => "Ground";

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		if (ai is ApcAI)
		{
			return false;
		}
		if (ai is TankAI)
		{
			return false;
		}
		return ai is GroundAI;
	}
}
