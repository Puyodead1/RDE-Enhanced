using System;
using GTA;
using GTA.Math;

namespace SixStar.AI.Definitions;

public abstract class NewsCrewAI : PedAI
{
	private enum Task
	{
		None = -1,
		StreamAssets,
		TurnToPlayer,
		TurnToLastPosition,
		Flee,
		Wait,
		EnterVehicle,
		Unalerted
	}

	protected static readonly RelationshipGroup NewsCrewGroup = CreateRelationshipGroup();

	private const float SeeingRange = 60f;

	private const int IntervalTimeBeforeTargetUpdate = 3000;

	private const int WaitTimeBeforeStartCruiseTask = 4000;

	private const int FleeDelayTimeAfterFriendSpooked = 1000;

	private int TimeBeforeFleeDueToFriendSpooked = -1;

	private int TimeBeforeStartCruiseInVehicle = -1;

	private int TimeBeforeTargetUpdate = -1;

	private bool IsFlagEnabled;

	private bool IsFleeing;

	private readonly Prop Prop;

	private readonly Ped Friend;

	private readonly Ped[] Cops;

	protected abstract CrClipAsset Animation { get; }

	protected abstract bool EnterVehicleAsPassenger { get; }

	protected override int TimeBetweenAIUpdates => 0;

	protected override int DefaultStateFSM => -1;

	private Task State
	{
		get
		{
			return (Task)base.StateFSM;
		}
		set
		{
			SetStateFSM((int)value);
		}
	}

	public NewsCrewAI(Ped ped, Prop prop, Ped friend = null, Ped[] cops = null)
		: base(ped)
	{
		Prop = prop;
		Friend = friend;
		Cops = cops;
		base.Ped.SeeingRange = 60f;
		base.Ped.SetRelationshipGroup(NewsCrewGroup);
	}

	private static RelationshipGroup CreateRelationshipGroup()
	{
		RelationshipGroup group = "NEWS_CREW";
		group.SetRelationshipBetweenGroups(NewsCrewGroup, Relationship.Companion);
		group.SetRelationshipBetweenGroups(RelationshipGroupHash.Cop, Relationship.Respect);
		group.SetRelationshipBetweenGroups(RelationshipGroupHash.Army, Relationship.Respect);
		group.SetRelationshipBetweenGroups(RelationshipGroupHash.SecurityGuard, Relationship.Respect);
		group.SetRelationshipBetweenGroups(RelationshipGroupHash.PrivateSecurity, Relationship.Respect);
		return group;
	}

	private static void DetachPropIfAttached(Prop prop)
	{
		if (prop.IsUsable() && prop.PopulationType == EntityPopulationType.Mission)
		{
			prop.Detach(applyVelocity: true, noCollisionUntilClear: false);
		}
	}

	private static void DeletePropIfAttached(Prop prop)
	{
		if (prop.IsUsable() && prop.PopulationType == EntityPopulationType.Mission)
		{
			prop.RemoveEntity();
		}
	}

	private static Vector3 GetLastSeenPosition(Ped ped)
	{
		CSingleTargetInfo pTargetInfo = ped.GetTargetting()?.FindTarget(Me.Ped);
		if (pTargetInfo != null)
		{
			return pTargetInfo.LastPositionSeen;
		}
		if (Me.IsWanted)
		{
			return Me.WantedSearchCenterPosition;
		}
		return Me.Position;
	}

	private static bool IsPedTryingToGetInsideVehicle(Ped pPed, Vehicle pVehicle)
	{
		if (!pVehicle.IsUsable())
		{
			return false;
		}
		if (!pPed.IsHealthy())
		{
			return false;
		}
		if (pPed.VehicleTryingToEnter == pVehicle)
		{
			return true;
		}
		if (pPed.IsInVehicle(pVehicle) && pPed.IsEnteringVehicle)
		{
			return true;
		}
		return false;
	}

	private static bool IsPedBeingAttacked(Ped ped, CrClipAsset? animation = null)
	{
		if (!ped.IsUsable())
		{
			return false;
		}
		if (!ped.IsHealthy())
		{
			return true;
		}
		if (ped.IsTaskActive(TaskType.CTaskThreatResponse))
		{
			return true;
		}
		if (!animation.HasValue && ped.BlockPermanentEvents && ped.GetScriptTaskStatus(ScriptTaskNameHash.StandStill) != ScriptTaskStatus.Finished)
		{
			return false;
		}
		switch (ped.CurrentScriptTaskStatus)
		{
		case ScriptTaskStatus.WaitingToStart:
			return false;
		case ScriptTaskStatus.Performing:
			if (!animation.HasValue || ped.IsPlayingAnimation(animation.Value, EntityAnimationType.Script))
			{
				return false;
			}
			break;
		default:
		{
			ScriptTaskNameHash currentScriptTaskNameHash = ped.CurrentScriptTaskNameHash;
			if (currentScriptTaskNameHash == ScriptTaskNameHash.TurnPedToFaceCoord || currentScriptTaskNameHash == ScriptTaskNameHash.TurnPedToFaceEntity)
			{
				return false;
			}
			break;
		}
		case ScriptTaskStatus.Finished:
			break;
		}
		return true;
	}

	private bool ShouldStopSecondaryAnimation()
	{
		if (!base.Ped.IsPlayingAnimation(Animation, EntityAnimationType.Script))
		{
			return false;
		}
		switch (base.Ped.CurrentScriptTaskStatus)
		{
		case ScriptTaskStatus.WaitingToStart:
			return false;
		default:
			return true;
		case ScriptTaskStatus.Performing:
		{
			ScriptTaskNameHash currentScriptTaskNameHash = base.Ped.CurrentScriptTaskNameHash;
			if (currentScriptTaskNameHash != ScriptTaskNameHash.TurnPedToFaceCoord && currentScriptTaskNameHash != ScriptTaskNameHash.TurnPedToFaceEntity)
			{
				return true;
			}
			return false;
		}
		}
	}

	private void UpdateTargetting()
	{
		int iCurrentTime = Environment.TickCount;
		if (iCurrentTime > TimeBeforeTargetUpdate)
		{
			TimeBeforeTargetUpdate = iCurrentTime + 3000;
			if (Friend.IsHealthy())
			{
				CPedTargetting targetting = Friend.GetTargetting();
				if (targetting != null && targetting.FindTarget(Me.Ped)?.LosStatus == LosStatus.Clear)
				{
					base.Ped.RegisterThreat(Me.Ped);
					return;
				}
			}
			Ped[] cops = Cops;
			if (cops != null && cops.Length != 0)
			{
				for (int i = 0; i < Cops.Length; i++)
				{
					if (!Cops[i].IsHealthy())
					{
						Cops[i] = null;
					}
					else if (Cops[i].CanSeeTargetInCombat(Me.Ped))
					{
						base.Ped.RegisterThreat(Me.Ped);
						return;
					}
				}
			}
		}
		base.Ped.GetTargetting()?.SetInUse();
	}

	private Task ChooseNextState()
	{
		if (!Me.IsWanted)
		{
			if (base.Ped.IsDriving())
			{
				return Task.Wait;
			}
			return ChooseWanderState();
		}
		CPedTargetting targetting = base.Ped.GetTargetting();
		if (targetting != null && targetting.AreTargetWhereaboutsKnown(Me.Ped))
		{
			return Task.TurnToPlayer;
		}
		return Task.TurnToLastPosition;
	}

	private Task ChooseStateForResume()
	{
		if (IsFleeing)
		{
			return Task.Flee;
		}
		return ChooseWanderState();
	}

	private Task ChooseWanderState()
	{
		if (base.Ped.IsInVehicle())
		{
			return Task.Unalerted;
		}
		if (base.Ped.LastVehicle.IsUsable())
		{
			return Task.EnterVehicle;
		}
		return Task.Unalerted;
	}

	public override void Abort()
	{
		base.Abort();
		base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
	}

	protected override FSM_Return ProcessPreFSM()
	{
		if (!base.Ped.IsHealthy())
		{
			DetachPropIfAttached(Prop);
			return FSM_Return.Quit;
		}
		return base.ProcessPreFSM();
	}

	protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		switch ((Task)iCurrentState)
		{
		case Task.None:
			if (eStateEvent == FSM_Event.OnUpdate)
			{
				Start_OnUpdate();
			}
			break;
		case Task.StreamAssets:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				StreamAssets_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				StreamAssets_OnUpdate();
				break;
			case FSM_Event.OnExit:
				StreamAssets_OnExit();
				break;
			}
			break;
		case Task.TurnToPlayer:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				TurnToPlayer_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Turn_OnUpdate();
				break;
			case FSM_Event.OnExit:
				TurnToPlayer_OnExit();
				break;
			}
			break;
		case Task.TurnToLastPosition:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				TurnToLastPosition_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Turn_OnUpdate();
				break;
			case FSM_Event.OnExit:
				TurnToLastPosition_OnExit();
				break;
			}
			break;
		case Task.Flee:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Flee_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Flee_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Flee_OnExit();
				break;
			}
			break;
		case Task.Wait:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Wait_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Wait_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Wait_OnExit();
				break;
			}
			break;
		case Task.EnterVehicle:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				EnterVehicle_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				EnterVehicle_OnUpdate();
				break;
			case FSM_Event.OnExit:
				EnterVehicle_OnExit();
				break;
			}
			break;
		case Task.Unalerted:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Unalerted_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				return FSM_Return.Quit;
			}
			break;
		}
		return FSM_Return.Continue;
	}

	private void Start_OnUpdate()
	{
		State = Task.StreamAssets;
	}

	private void StreamAssets_OnEnter()
	{
		StreamingController.Request(Animation.ClipDictionary);
		base.Ped.Task.StandStill(-1);
		base.Ped.BlockPermanentEvents = true;
		Log.Write(Log.Level.DEBUG, this, "Stream assets");
	}

	private void StreamAssets_OnUpdate()
	{
		UpdateTargetting();
		if (Animation.ClipDictionary.IsLoaded)
		{
			State = ChooseNextState();
		}
	}

	private void StreamAssets_OnExit()
	{
		base.Ped.Task.ClearSecondary();
		base.Ped.BlockPermanentEvents = false;
	}

	private void TurnToPlayer_OnEnter()
	{
		if (!Animation.ClipDictionary.IsLoaded)
		{
			State = Task.StreamAssets;
			return;
		}
		base.Ped.Task.TurnTo(Me.Ped);
		base.Ped.SetConfigFlag(PedConfigFlagToggles.DisableShockingEvents, value: true);
		Log.Write(Log.Level.DEBUG, this, "Turn to player");
		if (!base.Ped.IsPlayingAnimation(Animation, EntityAnimationType.Script))
		{
			base.Ped.Task.PlayAnimation(Animation, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.StayInEndFrame | AnimationFlags.UpperBodyOnly | AnimationFlags.Secondary, 0f);
			base.Ped.SetResetFlag(PedResetFlagToggles.ForcePostCameraAnimUpdate, value: true);
		}
	}

	private void TurnToPlayer_OnExit()
	{
		Task state = State;
		if ((uint)(state - 1) > 1u)
		{
			base.Ped.Task.ClearSecondary();
		}
		base.Ped.SetConfigFlag(PedConfigFlagToggles.DisableShockingEvents, value: false);
	}

	private void TurnToLastPosition_OnEnter()
	{
		if (!Animation.ClipDictionary.IsLoaded)
		{
			State = Task.StreamAssets;
			return;
		}
		base.Ped.Task.TurnTo(GetLastSeenPosition(base.Ped));
		base.Ped.SetConfigFlag(PedConfigFlagToggles.DisableShockingEvents, value: true);
		Log.Write(Log.Level.DEBUG, this, "Turn to last seen position");
		if (!base.Ped.IsPlayingAnimation(Animation, EntityAnimationType.Script))
		{
			base.Ped.Task.PlayAnimation(Animation, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.StayInEndFrame | AnimationFlags.UpperBodyOnly | AnimationFlags.Secondary, 0f);
			base.Ped.SetResetFlag(PedResetFlagToggles.ForcePostCameraAnimUpdate, value: true);
		}
	}

	private void TurnToLastPosition_OnExit()
	{
		Task state = State;
		if ((uint)(state - 1) > 1u)
		{
			base.Ped.Task.ClearSecondary();
		}
		base.Ped.SetConfigFlag(PedConfigFlagToggles.DisableShockingEvents, value: false);
	}

	private void Turn_OnUpdate()
	{
		UpdateTargetting();
		if (IsPedBeingAttacked(base.Ped, Animation))
		{
			State = Task.Flee;
			return;
		}
		if (IsPedBeingAttacked(Friend))
		{
			int iGameTime = Time.Current;
			TimeBeforeFleeDueToFriendSpooked = ((TimeBeforeFleeDueToFriendSpooked < 0) ? (iGameTime + 1000) : TimeBeforeFleeDueToFriendSpooked);
			if (iGameTime > TimeBeforeFleeDueToFriendSpooked)
			{
				State = Task.Flee;
				return;
			}
		}
		else
		{
			TimeBeforeFleeDueToFriendSpooked = -1;
		}
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (ShouldStopSecondaryAnimation())
		{
			base.Ped.Task.ClearSecondary();
			DetachPropIfAttached(Prop);
		}
	}

	private void Flee_OnEnter()
	{
		DetachPropIfAttached(Prop);
		IsFleeing = true;
		bool bForceFlee = false;
		if (!base.Ped.IsTaskActive(TaskType.CTaskThreatResponse))
		{
			bForceFlee = true;
			base.Ped.Task.Combat(Me.Ped, TaskCombatFlags.None, (TaskThreatResponseFlags)8);
		}
		if (bForceFlee && base.Ped.IsInVehicle())
		{
			IsFlagEnabled = true;
			base.Ped.SetFleeAttributes(FleeAttributes.DisableExitVehicle, activeSkill: true);
		}
		Log.Write(Debug, Log.Level.DEBUG, this, "Flee - Forced: " + bForceFlee);
	}

	private void Flee_OnUpdate()
	{
		if (IsFlagEnabled)
		{
			bool bDisableFlag = false;
			if (!base.Ped.IsInVehicle())
			{
				bDisableFlag = true;
			}
			if (!bDisableFlag && !IsPedTryingToGetInsideVehicle(Friend, base.Ped.CurrentVehicle))
			{
				bDisableFlag = true;
			}
			if (bDisableFlag)
			{
				IsFlagEnabled = false;
				base.Ped.SetFleeAttributes(FleeAttributes.DisableExitVehicle, activeSkill: false);
			}
		}
		if (EnterVehicleAsPassenger)
		{
			Vehicle pVehicleToEnter = base.Ped.VehicleTryingToEnter;
			if (pVehicleToEnter.IsUsable() && IsPedTryingToGetInsideVehicle(Friend, pVehicleToEnter) && pVehicleToEnter.IsSeatFree(VehicleSeat.Passenger))
			{
				State = Task.EnterVehicle;
			}
		}
		else if (base.Ped.IsDriving() && IsPedTryingToGetInsideVehicle(Friend, base.Ped.CurrentVehicle))
		{
			State = Task.Wait;
		}
	}

	private void Flee_OnExit()
	{
		if (IsFlagEnabled)
		{
			IsFlagEnabled = false;
			base.Ped.SetFleeAttributes(FleeAttributes.DisableExitVehicle, activeSkill: false);
		}
	}

	private void Wait_OnEnter()
	{
		DeletePropIfAttached(Prop);
		Vehicle pCurrentVehicle = base.Ped.CurrentVehicle;
		if (!pCurrentVehicle.IsUsable())
		{
			State = ChooseStateForResume();
			return;
		}
		if (base.Ped.IsDriving())
		{
			base.Ped.Task.CruiseWithVehicle(pCurrentVehicle, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles);
		}
		else
		{
			base.Ped.Task.StandStill(-1);
		}
		base.Ped.BlockPermanentEvents = IsFleeing;
		TimeBeforeStartCruiseInVehicle = -1;
		Log.Write(Debug, Log.Level.DEBUG, this, "Wait");
	}

	private void Wait_OnUpdate()
	{
		if (IsFleeing)
		{
			base.Ped.SetResetFlag(PedResetFlagToggles.PanicInVehicle, value: true);
		}
		if (!base.Ped.BlockPermanentEvents && base.Ped.IsTaskActive(TaskType.CTaskThreatResponse))
		{
			State = Task.Flee;
		}
		else if (!base.Ped.IsInVehicle())
		{
			State = ChooseStateForResume();
		}
		else if (!IsPedTryingToGetInsideVehicle(Friend, base.Ped.CurrentVehicle))
		{
			int iGameTime = Time.Current;
			TimeBeforeStartCruiseInVehicle = ((TimeBeforeStartCruiseInVehicle < 0) ? (iGameTime + 4000) : TimeBeforeStartCruiseInVehicle);
			if (IsFleeing || iGameTime > TimeBeforeStartCruiseInVehicle || !base.Ped.IsDriving())
			{
				State = ChooseStateForResume();
			}
		}
		else
		{
			TimeBeforeStartCruiseInVehicle = -1;
		}
	}

	private void Wait_OnExit()
	{
		base.Ped.BlockPermanentEvents = false;
	}

	private void EnterVehicle_OnEnter()
	{
		DeletePropIfAttached(Prop);
		Vehicle pVehicleToEnter = base.Ped.VehicleTryingToEnter ?? base.Ped.LastVehicle;
		if (!pVehicleToEnter.IsUsable())
		{
			State = ChooseStateForResume();
			return;
		}
		VehicleSeat eSeatToEnter = VehicleSeat.Driver;
		if (EnterVehicleAsPassenger)
		{
			eSeatToEnter = VehicleSeat.Passenger;
		}
		PedMoveBlendRatio rMoveRatio = PedMoveBlendRatio.Walk;
		if (IsFleeing)
		{
			rMoveRatio = PedMoveBlendRatio.Run;
		}
		base.Ped.BlockPermanentEvents = IsFleeing;
		base.Ped.Task.EnterVehicle(pVehicleToEnter, eSeatToEnter, -1, rMoveRatio, EnterVehicleFlags.ResumeIfInterupted | EnterVehicleFlags.DontJackAnyone);
		Log.Write(Debug, Log.Level.DEBUG, this, "Enter Vehicle");
	}

	private void EnterVehicle_OnUpdate()
	{
		if (!base.Ped.BlockPermanentEvents && base.Ped.IsTaskActive(TaskType.CTaskThreatResponse))
		{
			State = Task.Flee;
			return;
		}
		switch (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.EnterVehicle))
		{
		case ScriptTaskStatus.Performing:
			if (!base.Ped.IsInVehicle())
			{
				Vehicle vehicleTryingToEnter = base.Ped.VehicleTryingToEnter;
				if ((object)vehicleTryingToEnter != null && !vehicleTryingToEnter.IsSeatFree(base.Ped.GetSeatIsTryingToEnter()))
				{
					State = ChooseStateForResume();
					return;
				}
			}
			break;
		case ScriptTaskStatus.Finished:
			State = ChooseStateForResume();
			return;
		}
		if (EnterVehicleAsPassenger && !IsPedTryingToGetInsideVehicle(Friend, base.Ped.CurrentVehicle ?? base.Ped.VehicleTryingToEnter))
		{
			State = ChooseStateForResume();
		}
	}

	private void EnterVehicle_OnExit()
	{
		base.Ped.BlockPermanentEvents = false;
	}

	private void Unalerted_OnEnter()
	{
		DeletePropIfAttached(Prop);
		base.Ped.Task.ClearAll();
		base.Ped.ResetDefaultTask();
		Log.Write(Debug, Log.Level.DEBUG, this, "Unalerted");
	}
}
