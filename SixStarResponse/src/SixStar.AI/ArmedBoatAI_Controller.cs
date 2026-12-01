using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class ArmedBoatAI_Controller : VehicleAI_Controller
{
	public static ArmedBoatAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "BoatArmed";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is ArmedBoatAI;
	}
}
