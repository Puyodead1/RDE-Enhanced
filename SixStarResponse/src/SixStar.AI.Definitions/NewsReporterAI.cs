using GTA;

namespace SixStar.AI.Definitions;

public class NewsReporterAI : NewsCrewAI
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

	protected override string Name => "Reporter";

	protected override CrClipAsset Animation => new CrClipAsset("amb@world_human_drinking@coffee@male@base", "base");

	protected override bool EnterVehicleAsPassenger => true;

	public NewsReporterAI(Ped ped, Prop prop, Ped friend = null, Ped[] cops = null)
		: base(ped, prop, friend, cops)
	{
	}
}
