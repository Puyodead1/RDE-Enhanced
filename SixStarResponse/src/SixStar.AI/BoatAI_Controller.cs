using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class BoatAI_Controller : VehicleAI_Controller
{
	public static BoatAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Boat";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		if (ai is ArmedBoatAI)
		{
			return false;
		}
		return ai is BoatAI;
	}
}
