using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class HelicopterAI : AircraftAI
{
	private static readonly CrClipAsset EntryLeftSeatAnimation = new CrClipAsset("veh@helicopter@rds@enter_exit", "get_in_extra");

	private static readonly CrClipAsset EntryRightSeatAnimation = new CrClipAsset("veh@helicopter@rps@enter_exit", "get_in_extra");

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

	protected override string Name => "Helicopter";

	protected override int FlareSetPerCountermeasure => 3;

	protected override float DefaultMinSearchRadius => 30f;

	protected override float DefaultMaxSearchRadius => 150f;

	protected virtual HeliMissionFlags FleeHeliFlags => HeliMissionFlags.None;

	protected virtual HeliMissionFlags SearchHeliFlags => HeliMissionFlags.None;

	protected virtual int SearchFlightHeight => 40;

	protected virtual float SearchCruiseSpeed => 25f;

	public HelicopterAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		base.Driver.SetDecisionMaker(DecisionMakerTypeHash.Swat);
		base.Driver.SetCombatAttribute(CombatAttributes.CruiseAndBlockInVehicle, activeSkill: false);
	}

	protected static CrClipAsset GetEntryAnimationForSeat(VehicleSeat eSeat)
	{
		CrClipAsset rClipAnim = default(CrClipAsset);
		return eSeat switch
		{
			VehicleSeat.LeftRear => EntryLeftSeatAnimation, 
			VehicleSeat.RightRear => EntryRightSeatAnimation, 
			_ => rClipAnim, 
		};
	}

	protected static void RequestEntrySeatDictionaries()
	{
		RequestEntrySeatDictionary(VehicleSeat.LeftRear);
		RequestEntrySeatDictionary(VehicleSeat.RightRear);
	}

	protected static bool RequestEntrySeatDictionary(VehicleSeat eSeat)
	{
		CrClipAsset rClipAnim = GetEntryAnimationForSeat(eSeat);
		if (rClipAnim == default(CrClipAsset))
		{
			return false;
		}
		StreamingController.Request(rClipAnim.ClipDictionary);
		return true;
	}

	protected static bool AreEntrySeatDictionaryLoaded(VehicleSeat eSeat)
	{
		CrClipAsset rClipAnim = GetEntryAnimationForSeat(eSeat);
		if (rClipAnim == default(CrClipAsset))
		{
			return true;
		}
		return rClipAnim.ClipDictionary.IsLoaded;
	}

	protected static bool IsPedWaitingToBeDroppedOff(Ped ped)
	{
		if (!ped.IsInHeli)
		{
			return false;
		}
		VehicleSeat seatIndex = ped.SeatIndex;
		if ((uint)(seatIndex - 1) > 1u)
		{
			return false;
		}
		return true;
	}

	protected static bool DoesHeliHaveAlivePassengers(Vehicle vehicle)
	{
		for (VehicleSeat seat = VehicleSeat.LeftRear; seat <= VehicleSeat.RightRear; seat++)
		{
			Ped ped = vehicle.GetPedOnSeat(seat);
			if (ped.IsHealthy() && ped.IsLawEnforcement())
			{
				return true;
			}
		}
		return false;
	}

	protected static float GetHeliTimeSpentLanded(Vehicle vehicle)
	{
		if (!vehicle.IsUsable())
		{
			return 0f;
		}
		if (!(vehicle.GetIntelligence() is CHeliIntelligence pIntelligence))
		{
			return 0f;
		}
		return pIntelligence.TimeSpentLanded;
	}

	protected static bool IsHeliLanded(Vehicle vehicle)
	{
		return GetHeliTimeSpentLanded(vehicle) > 0f;
	}

	protected override bool IsVehicleInDriveableState()
	{
		if (!base.IsVehicleInDriveableState())
		{
			return false;
		}
		if (!IsHeliLanded(base.Vehicle))
		{
			return true;
		}
		if (base.Vehicle.HeliMainRotorHealth == 0f)
		{
			return false;
		}
		if (!base.Vehicle.IsInDriveableState())
		{
			return false;
		}
		return base.IsVehicleInDriveableState();
	}

	protected override VehicleTask ChooseNextState()
	{
		VehicleTask eNextState = base.ChooseNextState();
		if (eNextState == VehicleTask.Combat && base.Driver.IsTaskActive(TaskType.CTaskSwatWantedResponse) && base.Driver.CurrentScriptTaskStatus != ScriptTaskStatus.WaitingToStart)
		{
			return VehicleTask.Combat;
		}
		return eNextState;
	}

	protected override FSM_Return ProcessPreFSM()
	{
		UpdateRadarTarget();
		ManageCountermeasures();
		return base.ProcessPreFSM();
	}

	protected override void Flee_OnEnter()
	{
		base.Flee_OnEnter();
		int iFlightHeight = ComputeFleeingFlightHeight(base.Vehicle.Position);
		float fCruiseSpeed = ComputeFleeingCruiseSpeed(base.Vehicle);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, Me.Ped, VehicleMissionType.Flee, fCruiseSpeed, 0f, -1, iFlightHeight, -1f, -1f, FleeHeliFlags);
		Log.Write(Debug, Log.Level.DEBUG, this, "Flee");
		if (!string.IsNullOrEmpty(LastFleeFromCombatReason))
		{
			Log.Write(Log.Level.VERBOSE, this, "Flee reason: \"" + LastFleeFromCombatReason + "\"");
		}
	}

	protected override void Flee_OnUpdate()
	{
		base.Flee_OnUpdate();
		if (base.State == VehicleTask.Flee && base.Driver.GetScriptTaskStatus(ScriptTaskNameHash.VehicleMission) == ScriptTaskStatus.Finished)
		{
			FlagsFSM |= FSM_Flags.RestartCurrentState;
		}
	}

	protected override void Flee_OnExit()
	{
		base.Flee_OnExit();
		base.Driver.BlockPermanentEvents = false;
	}

	protected override void Search_OnEnter(bool bGoToLastSeenPosition)
	{
		base.Search_OnEnter(bGoToLastSeenPosition);
		Vector3 vSearchPoint = (CurrentDispatchLocation = Dispatch.FindSearchPointForHelicopter(Me.WantedSearchCenterPosition, MinSearchRadius, MaxSearchRadius, bGoToLastSeenPosition));
		TaskSequence sequence = new TaskSequence();
		sequence.AddTask.StartHeliMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, SearchCruiseSpeed, -1f, -1, SearchFlightHeight, -1f, -1f, SearchHeliFlags);
		sequence.AddTask.StartHeliMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, 0f, 0f, -1, SearchFlightHeight, -1f, -1f, SearchHeliFlags);
		sequence.Close();
		base.Driver.PerformSequence(sequence);
		sequence.Dispose();
		Log.Write(Debug && base.State != VehicleTask.Seek, Log.Level.DEBUG, this, bGoToLastSeenPosition ? "Seek" : "Search");
	}
}
