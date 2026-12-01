using GTA;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class ApcAI : GroundAI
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

	protected override string Name => "APC";

	public ApcAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}

	protected override void ManageWeapons()
	{
		base.ManageWeapons();
		switch (base.Phase)
		{
		case 0:
			SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			break;
		case 6:
			SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			break;
		}
	}
}
