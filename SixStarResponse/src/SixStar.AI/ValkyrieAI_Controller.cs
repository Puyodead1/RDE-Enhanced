using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class ValkyrieAI_Controller : VehicleAI_Controller
{
	public static ValkyrieAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Valkyrie";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is ValkyrieAI;
	}
}
