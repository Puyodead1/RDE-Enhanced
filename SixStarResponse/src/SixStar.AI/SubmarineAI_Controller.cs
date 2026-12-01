using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class SubmarineAI_Controller : VehicleAI_Controller
{
	public static SubmarineAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Sub";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		if (ai is ArmedSubAI)
		{
			return false;
		}
		return ai is SubmarineAI;
	}
}
