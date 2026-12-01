using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class JetAI_Controller : VehicleAI_Controller
{
	public static JetAI_Controller Instance;

	public static int? AIInterval;

	public static string ControllerName => "Jet";

	protected override string Model => ControllerName;

	protected override bool ShouldUpdateAI(IEntityAI ai)
	{
		if (ai is HydraAI)
		{
			return false;
		}
		if (ai is LazerAI)
		{
			return false;
		}
		return ai is JetAI;
	}
}
