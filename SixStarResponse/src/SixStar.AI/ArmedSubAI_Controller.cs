using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class ArmedSubAI_Controller : VehicleAI_Controller
{
	public static ArmedSubAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "SubArmed";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is ArmedSubAI;
	}
}
