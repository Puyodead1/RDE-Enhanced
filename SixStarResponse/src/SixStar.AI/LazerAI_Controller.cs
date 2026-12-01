using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class LazerAI_Controller : VehicleAI_Controller
{
	public static LazerAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Lazer";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		return ai is LazerAI;
	}
}
