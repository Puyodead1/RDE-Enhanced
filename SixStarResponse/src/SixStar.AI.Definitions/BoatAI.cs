using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class BoatAI : WatercraftAI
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

	protected override string Name => "Boat";

	protected new VehicleTask State
	{
		get
		{
			return (VehicleTask)base.StateFSM;
		}
		set
		{
			SetStateFSM((int)value);
		}
	}

	protected virtual BoatMissionFlags SeekBoatMode => BoatMissionFlags.DefaultSettings | BoatMissionFlags.PreferForward | BoatMissionFlags.NeverRoute | BoatMissionFlags.NeverPause;

	protected virtual BoatMissionFlags SearchBoatMode => BoatMissionFlags.DefaultSettings | BoatMissionFlags.NeverPause;

	protected virtual BoatMissionFlags FleeBoatMode => BoatMissionFlags.DefaultSettings | BoatMissionFlags.PreferForward | BoatMissionFlags.NeverStop | BoatMissionFlags.NeverRoute | BoatMissionFlags.NeverPause;

	protected override ResponseHeight WatercraftFleeFlags => ResponseHeight.Air;

	protected virtual float FleeCruiseSpeed => 40f;

	protected virtual float SeekCruiseSpeed => 40f;

	protected virtual float SeekTargetArrivedDist => 15f;

	protected virtual float SearchCruiseSpeed => 30f;

	protected virtual float SearchTargetArrivedDist => 20f;

	public BoatAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		base.Driver.SetCombatAttribute(CombatAttributes.CruiseAndBlockInVehicle, activeSkill: false);
		foreach (Ped item in from p in base.Vehicle.GetOccupants()
			where p.IsHealthy() && p.IsLawEnforcement()
			select p)
		{
			item.SetCombatAttribute(CombatAttributes.CanDoDrivebys, activeSkill: true);
			item.SetCombatAttribute(CombatAttributes.RestrictInVehicleAimingToCurrentSide, activeSkill: false);
		}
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
		CVehicleIntelligence intelligence = base.Vehicle.GetIntelligence();
		if (intelligence != null && intelligence.GetBoatAvoidanceHelper()?.TimeOutOfWater > 3f)
		{
			return false;
		}
		return true;
	}

	protected override FSM_Return ProcessPreFSM()
	{
		UpdateRadarTarget();
		return base.ProcessPreFSM();
	}

	protected override void Flee_OnEnter()
	{
		base.Flee_OnEnter();
		base.Driver.SetCombatAttribute(CombatAttributes.FleeWhilstInVehicle, activeSkill: true);
		base.Driver.Task.StartBoatMission(base.Vehicle, Me.Ped, VehicleMissionType.Flee, FleeCruiseSpeed, (VehicleDrivingFlags)35389493u, 0f, FleeBoatMode);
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
		BoatMissionFlags eBoatflags = (bGoToLastSeenPosition ? SeekBoatMode : SearchBoatMode);
		Vector3 vSearchPoint = Dispatch.FindSearchPointForBoat(Me.WantedSearchCenterPosition, MinSearchRadius, MaxSearchRadius, bGoToLastSeenPosition);
		if (vSearchPoint == Vector3.Zero)
		{
			State = VehicleTask.WaitForSearch;
			return;
		}
		CurrentDispatchLocation = vSearchPoint;
		TaskSequence sequence = new TaskSequence();
		sequence.AddTask.StartBoatMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, fCruiseSpeed, eDriveflags, fTargetArrivedDist, eBoatflags);
		sequence.AddTask.CruiseWithVehicle(base.Vehicle, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles);
		sequence.Close();
		base.Driver.PerformSequence(sequence);
		sequence.Dispose();
		Log.Write(Debug && State != VehicleTask.Seek, Log.Level.DEBUG, this, bGoToLastSeenPosition ? "Seek" : "Search");
	}

	protected override void WaitForSearch_OnEnter()
	{
		base.WaitForSearch_OnEnter();
		base.Driver.Task.CruiseWithVehicle(base.Vehicle, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles);
		Log.Write(Debug, Log.Level.DEBUG, this, "Wait for search Position");
	}
}
