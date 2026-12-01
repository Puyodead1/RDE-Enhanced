using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class HydraAI_Controller : VehicleAI_Controller
{
	public static HydraAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Hydra";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is HydraAI;
	}
}
