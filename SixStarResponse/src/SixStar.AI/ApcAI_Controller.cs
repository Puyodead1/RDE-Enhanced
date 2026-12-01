using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class ApcAI_Controller : VehicleAI_Controller
{
	public static ApcAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "APC";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is ApcAI;
	}
}
