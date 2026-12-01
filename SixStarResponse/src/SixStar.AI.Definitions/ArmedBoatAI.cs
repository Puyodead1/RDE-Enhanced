using GTA;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class ArmedBoatAI : BoatAI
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

	protected override string Name => "ArmedBoat";

	protected virtual float TargetArrivedDist => 25f;

	public ArmedBoatAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		base.Vehicle.SetArriveDistanceOverrideForVehiclePersuitAttack(TargetArrivedDist);
	}

	protected override void SetDriverAttributes()
	{
		base.Driver.SetCombatAttribute(CombatAttributes.UseVehicleAttack, activeSkill: true);
		base.Driver.SetCombatAttribute(CombatAttributes.ForceCheckAttackAngleForMountedGuns, activeSkill: true);
	}

	protected override void UnsetDriverAttributes()
	{
		base.Driver.SetCombatAttribute(CombatAttributes.UseVehicleAttack, activeSkill: false);
		base.Driver.SetCombatAttribute(CombatAttributes.ForceCheckAttackAngleForMountedGuns, activeSkill: false);
	}

	protected override void ManageWeapons()
	{
		base.ManageWeapons();
		switch (base.Phase)
		{
		case 0:
		case 1:
			SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			break;
		case 4:
		case 5:
			SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			break;
		}
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ManageWeapons();
		ToggleWeapons();
		return base.ProcessPostFSM();
	}
}
