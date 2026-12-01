using GTA;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class TankAI : GroundAI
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

	protected override string Name => "Tank";

	public TankAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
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
		case 3:
			SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			break;
		case 6:
			if (IsWeaponSelectable[2])
			{
				SetWeapon(Loadout.TertiaryWeaponSetup, IsWeaponSelectable[2]);
			}
			else if (IsWeaponSelectable[0])
			{
				SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			}
			else if (IsWeaponSelectable[1])
			{
				SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			}
			break;
		case 9:
			if (IsWeaponSelectable[2])
			{
				SetWeapon(Loadout.TertiaryWeaponSetup, IsWeaponSelectable[2]);
			}
			else if (IsWeaponSelectable[0])
			{
				SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			}
			else if (IsWeaponSelectable[1])
			{
				SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			}
			break;
		case 12:
			SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			break;
		case 15:
			SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			break;
		}
	}
}
