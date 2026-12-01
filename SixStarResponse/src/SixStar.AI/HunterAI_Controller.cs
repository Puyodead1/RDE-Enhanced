using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class HunterAI_Controller : VehicleAI_Controller
{
	public static HunterAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Hunter";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is HunterAI;
	}
}
