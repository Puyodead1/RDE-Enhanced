using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class GroundAI : SSRVehicleAI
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

	protected override string Name => "Ground";

	protected virtual float FleeCruiseSpeed => 30f;

	protected virtual float SeekCruiseSpeed => 25f;

	protected virtual float SeekTargetArrivedDist => 15f;

	protected virtual float SearchCruiseSpeed => 20f;

	protected virtual float SearchTargetArrivedDist => 20f;

	protected override bool UseOrderDispatchLocation => true;

	public GroundAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}

	protected override void SetDriverAttributes()
	{
		base.Driver.SetCombatAttribute(CombatAttributes.UseVehicleAttack, activeSkill: true);
	}

	protected override void UnsetDriverAttributes()
	{
		base.Driver.SetCombatAttribute(CombatAttributes.UseVehicleAttack, activeSkill: false);
	}

	protected override bool IsVehicleInDriveableState()
	{
		if (!base.IsVehicleInDriveableState())
		{
			return false;
		}
		if (!base.Vehicle.IsInDriveableState())
		{
			return false;
		}
		return true;
	}

	protected override void ManageWeapons()
	{
		base.ManageWeapons();
		switch (base.Phase)
		{
		case 0:
		case 1:
		case 2:
			SetWeapon(Loadout.PrimaryWeaponSetup, IsWeaponSelectable[0]);
			break;
		case 3:
			SetWeapon(Loadout.SecondaryWeaponSetup, IsWeaponSelectable[1]);
			break;
		}
	}

	protected override FSM_Return ProcessPreFSM()
	{
		UpdateRadarTarget();
		return base.ProcessPreFSM();
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ManageWeapons();
		ToggleWeapons();
		return base.ProcessPostFSM();
	}

	protected override void Start_OnUpdate()
	{
		if (!(base.Driver.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: var policeDispatchOrder }) || policeDispatchOrder - 12 > CPoliceOrder.OrderType.PO_ARREST_WAIT_AT_DISPATCH_LOCATION_AS_DRIVER)
		{
			base.Start_OnUpdate();
		}
	}

	protected override void Flee_OnEnter()
	{
		base.Flee_OnEnter();
		base.Driver.SetCombatAttribute(CombatAttributes.FleeWhilstInVehicle, activeSkill: true);
		base.Driver.Task.StartVehicleMission(base.Vehicle, Me.Ped, VehicleMissionType.Flee, FleeCruiseSpeed, (VehicleDrivingFlags)35389493u, 0f, -1f, driveAgainstTraffic: false);
		Log.Write(Debug, Log.Level.DEBUG, this, "Flee");
		if (!string.IsNullOrEmpty(LastFleeFromCombatReason))
		{
			Log.Write(Log.Level.VERBOSE, this, "Flee reason: \"" + LastFleeFromCombatReason + "\"");
		}
	}

	protected override void Flee_OnExit()
	{
		base.Flee_OnExit();
		base.Driver.SetCombatAttribute(CombatAttributes.FleeWhilstInVehicle, activeSkill: false);
	}

	protected override void Search_OnEnter(bool bGoToLastSeenPosition)
	{
		base.Search_OnEnter(bGoToLastSeenPosition);
		float fCruiseSpeed = (bGoToLastSeenPosition ? SeekCruiseSpeed : SearchCruiseSpeed);
		float fTargetArrivedDist = (bGoToLastSeenPosition ? SeekTargetArrivedDist : SearchTargetArrivedDist);
		VehicleDrivingFlags eDriveflags = (bGoToLastSeenPosition ? ((VehicleDrivingFlags)835636u) : ((VehicleDrivingFlags)835621u));
		Vector3 vSearchPoint;
		if (bGoToLastSeenPosition && base.Driver.GetIntelligence()?.GetOrder() is CPoliceOrder pOrder)
		{
			vSearchPoint = pOrder.DispatchLocation;
			if (Dispatch.IsDriverAllowedToGoOffroadToReachThisPoint(vSearchPoint))
			{
				eDriveflags |= VehicleDrivingFlags.AllowGoingWrongWay;
			}
		}
		else
		{
			vSearchPoint = Dispatch.FindSearchPointForAutomobile(Me.WantedSearchCenterPosition, MinSearchRadius, MaxSearchRadius, bGoToLastSeenPosition);
		}
		CurrentDispatchLocation = vSearchPoint;
		TaskSequence sequence = new TaskSequence();
		sequence.AddTask.StartVehicleMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, fCruiseSpeed, eDriveflags, fTargetArrivedDist, -1f, driveAgainstTraffic: false);
		sequence.AddTask.CruiseWithVehicle(base.Vehicle, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles);
		sequence.Close();
		base.Driver.PerformSequence(sequence);
		sequence.Dispose();
		Log.Write(Debug && base.State != VehicleTask.Seek, Log.Level.DEBUG, this, bGoToLastSeenPosition ? "Seek" : "Search");
	}
}
