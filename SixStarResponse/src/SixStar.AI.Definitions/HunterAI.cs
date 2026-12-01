using GTA;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class HunterAI : AttackHelicopterAI
{
	public new static bool DebugAI { private get; set; }

	protected override bool Debug
	{
		get
		{
			if (!base.Debug)
			{
				return DebugAI;
			}
			return true;
		}
	}

	protected override string Name => "Hunter";

	protected override float AttackTargetArrivedDist => 70f;

	public HunterAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}
}
