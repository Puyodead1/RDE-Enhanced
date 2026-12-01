using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class BuzzardAI_Controller : VehicleAI_Controller
{
	public static BuzzardAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Buzzard";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is BuzzardAI;
	}
}
