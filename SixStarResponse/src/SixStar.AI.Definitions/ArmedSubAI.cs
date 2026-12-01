using GTA;
using GTA.Math;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class ArmedSubAI : SubmarineAI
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

	protected override string Name => "ArmedSub";

	public ArmedSubAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}

	protected override void ManageWeapons()
	{
		base.ManageWeapons();
		int phase = base.Phase;
		if ((uint)phase <= 1u)
		{
			SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			ShootWeapon();
		}
	}

	private bool VerifyTargetLos(Ped pTarget)
	{
		Vector3 normalized = base.Driver.ForwardVector.Normalized;
		Vector3 vPedToTarget = (pTarget.Position - base.Driver.Position).Normalized;
		if (Vector3.Dot(normalized, vPedToTarget) < 0.707f)
		{
			return false;
		}
		if (CPedGeometryAnalyser.CanPedTargetPed(base.Driver, pTarget, bAsync: false) != CanTargetResult.CanTarget)
		{
			return false;
		}
		return true;
	}

	private void ShootWeapon()
	{
		if (base.State != VehicleTask.Combat || !IsWeaponSelectable[0])
		{
			return;
		}
		CSingleTargetInfo pTargetInfo = base.Driver.GetTargetting()?.BestTarget;
		if (pTargetInfo != null)
		{
			Ped pTarget = pTargetInfo.Entity as Ped;
			if (pTarget.IsHealthy() && pTargetInfo.AreWhereaboutsKnown() && base.Driver.CanAttackPed(pTarget) && (pTargetInfo.LosStatus == LosStatus.Clear || VerifyTargetLos(pTarget)))
			{
				base.Driver.FireVehicleWeaponAt(pTarget);
			}
		}
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ManageWeapons();
		ToggleWeapons();
		return base.ProcessPostFSM();
	}
}
