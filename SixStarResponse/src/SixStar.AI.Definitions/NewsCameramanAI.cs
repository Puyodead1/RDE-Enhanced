using GTA;

namespace SixStar.AI.Definitions;

public class NewsCameramanAI : NewsCrewAI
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

	protected override string Name => "Cameraman";

	protected override CrClipAsset Animation => new CrClipAsset("missfinale_c2mcs_1", "fin_c2_mcs_1_camman");

	protected override bool EnterVehicleAsPassenger => false;

	public NewsCameramanAI(Ped ped, Prop prop, Ped friend = null, Ped[] cops = null)
		: base(ped, prop, friend, cops)
	{
	}
}
