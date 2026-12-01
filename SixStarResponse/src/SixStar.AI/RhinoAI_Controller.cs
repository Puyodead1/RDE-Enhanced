using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class RhinoAI_Controller : VehicleAI_Controller
{
	public static RhinoAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Rhino";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is TankAI;
	}
}
