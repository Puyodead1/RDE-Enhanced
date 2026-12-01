using System.Collections.Generic;
using System.Linq;
using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class Ped_AI_Controller : AI_Controller
{
	private static Ped_AI_Controller Instance;

	protected override string Model => "Ped";

	protected override List<IEntityAI> Entities => AI_Controller.AIEntities.Values.Where((IEntityAI ai) => ai.Entity is Ped && ShouldUpdateAI(ai)).ToList();

	protected virtual bool ShouldUpdateAI(IEntityAI ai)
	{
		return true;
	}

	public static bool LaunchAI(Ped ped, IEntityAI ai)
	{
		if (AI_Controller.AIEntities.ContainsKey(ped))
		{
			return false;
		}
		AI_Controller.AIEntities[ped] = ai;
		Instance = Instance ?? Script.InstantiateScript<Ped_AI_Controller>();
		Instance?.Resume();
		return true;
	}
}
