using System;
using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class SubmarineAI : WatercraftAI
{
	private class TaskLeaveSubmarine : PedAI
	{
		protected enum Task
		{
			Start = -1,
			LeaveVehicle,
			Combat,
			Finish
		}

		protected override string Name => "Sub Pilot";

		protected override int TimeBetweenAIUpdates => 0;

		protected override bool BeginTaskImmediately => true;

		protected override int DefaultStateFSM => -1;

		protected Task State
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

		public TaskLeaveSubmarine(Ped ped)
			: base(ped)
		{
		}

		protected override FSM_Return ProcessPreFSM()
		{
			if (!base.Ped.IsHealthy())
			{
				return FSM_Return.Quit;
			}
			SSRVehicleAI.KeepAliveTargettingForPed(base.Ped);
			return FSM_Return.Continue;
		}

		protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
		{
			switch ((Task)iCurrentState)
			{
			case Task.Start:
				if (eStateEvent == FSM_Event.OnUpdate)
				{
					return Start_OnUpdate();
				}
				break;
			case Task.LeaveVehicle:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					LeaveVehicle_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					LeaveVehicle_OnUpdate();
					break;
				case FSM_Event.OnExit:
					LeaveVehicle_OnExit();
					break;
				}
				break;
			case Task.Combat:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Combat_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					Combat_OnUpdate();
					break;
				}
				break;
			case Task.Finish:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Finish_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					return FSM_Return.Quit;
				}
				break;
			}
			return FSM_Return.Continue;
		}

		private FSM_Return Start_OnUpdate()
		{
			if (base.Ped.IsInVehicle())
			{
				State = Task.LeaveVehicle;
				return FSM_Return.Continue;
			}
			return FSM_Return.Quit;
		}

		private void LeaveVehicle_OnEnter()
		{
			base.Ped.Task.LeaveVehicle(LeaveVehicleFlags.LeaveDoorOpen);
			Log.Write(Log.Level.DEBUG, this, "Leave vehicle");
		}

		private void LeaveVehicle_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.LeaveAnyVehicle) == ScriptTaskStatus.Finished)
			{
				State = Task.Combat;
			}
		}

		private void LeaveVehicle_OnExit()
		{
			base.Ped.ResetLastVehicle();
		}

		private void Combat_OnEnter()
		{
			Ped pBestTarget = base.Ped.GetBestCombatTarget();
			if (base.Ped.CanAttackPed(pBestTarget))
			{
				base.Ped.Task.Combat(pBestTarget);
				Log.Write(Log.Level.DEBUG, this, "Combat: " + pBestTarget.Handle);
			}
		}

		private void Combat_OnUpdate()
		{
			if (base.Ped.IsInCombat)
			{
				base.Ped.ResetLastVehicle();
				State = Task.Finish;
			}
		}

		private void Finish_OnEnter()
		{
			Log.Write(Log.Level.DEBUG, this, "Finished");
		}
	}

	protected class TaskSubmarineChase : FSM_Task
	{
		protected enum VehicleTask
		{
			Analyze,
			Chase,
			Approach,
			Reposition,
			Finish
		}

		protected int TimeNextShoutForThreatLocation;

		private float TimeForInjuredTargetToBeValid = -1f;

		protected bool LineOfSightToPlayer;

		private readonly Vehicle Vehicle;

		private readonly Ped Driver;

		private Ped Target;

		protected override int DefaultStateFSM => 0;

		protected VehicleTask State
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

		protected virtual float TargetMaxSpeedForStop => 5f;

		protected virtual float TargetArrivedDistance => 20f;

		protected virtual float RepositionDistance => 30f;

		protected virtual float StopDistance => 40f;

		protected virtual float RepositionCruiseSpeed => 15f;

		protected virtual float ChaseSlowdownDist => 10f;

		protected virtual float ChaseMatchSpeedDist => 40f;

		protected virtual float ApproachSpeed => 15f;

		protected virtual float ApproachCloseSpeed => 7f;

		protected virtual float ApproachStopSpeed => 1f;

		protected virtual float ApproachSlowdownDist => 60f;

		protected virtual float MaxCruiseSpeed => 50f;

		protected virtual int IntervalBetweenShoutsForThreatLocation => 3000;

		public TaskSubmarineChase(Vehicle vehicle, Ped driver, Ped target)
		{
			Vehicle = vehicle;
			Driver = driver;
			Target = target;
		}

		private bool IsRepositionAppropriate()
		{
			return Driver.Position.DistanceTo(Target.Position) < TargetArrivedDistance;
		}

		private bool IsChaseAppropriate()
		{
			return Target.Speed > TargetMaxSpeedForStop;
		}

		private bool IsApproachAppropriate()
		{
			return !IsRepositionAppropriate();
		}

		private bool IsChaseNoLongerAppropriate()
		{
			return !IsChaseAppropriate();
		}

		private bool IsApproachNoLongerAppropriate()
		{
			if (!IsChaseAppropriate())
			{
				return !IsApproachAppropriate();
			}
			return true;
		}

		private bool IsRepositionNoLongerAppropriate()
		{
			if (!IsChaseAppropriate())
			{
				return Driver.Position.DistanceTo(Target.Position) > RepositionDistance;
			}
			return true;
		}

		private float CalculateCruiseSpeedForChase()
		{
			float fTargetSpeed = Target.Speed;
			float num = Driver.Position.DistanceTo(Target.Position);
			float fCruiseSpeed = MaxCruiseSpeed;
			if (num < ChaseMatchSpeedDist)
			{
				fCruiseSpeed = fTargetSpeed;
			}
			if (num < ChaseSlowdownDist)
			{
				fCruiseSpeed = fTargetSpeed * 4f / 5f;
			}
			return Math.Min(MaxCruiseSpeed, fCruiseSpeed);
		}

		private float CalculateCruiseSpeedForApproach()
		{
			float num = Driver.Position.DistanceTo(Target.Position);
			float fCruiseSpeed = ApproachSpeed;
			if (num < ApproachSlowdownDist)
			{
				fCruiseSpeed = ApproachCloseSpeed;
			}
			if (num < StopDistance)
			{
				fCruiseSpeed = ApproachStopSpeed;
			}
			return fCruiseSpeed;
		}

		protected void ShoutTargetLocation(Ped target)
		{
			int iGameTime = Game.GameTime;
			if (iGameTime > TimeNextShoutForThreatLocation)
			{
				Driver.ShoutTargetLocation(target);
				TimeNextShoutForThreatLocation = iGameTime + IntervalBetweenShoutsForThreatLocation;
			}
		}

		protected override FSM_Return ProcessPreFSM()
		{
			CPedTargetting pPedTargetting = Driver.GetTargetting();
			if (pPedTargetting == null)
			{
				State = VehicleTask.Finish;
				return base.ProcessPreFSM();
			}
			SSRVehicleAI.KeepAliveTargettingForPed(Driver);
			CSingleTargetInfo pBestTargetInfo = pPedTargetting.BestTarget;
			Ped pBestTarget = pBestTargetInfo?.Entity as Ped;
			if (!pBestTarget.IsUsable())
			{
				State = VehicleTask.Finish;
				return base.ProcessPreFSM();
			}
			if (!pBestTarget.IsHealthy())
			{
				TimeForInjuredTargetToBeValid = (((double)TimeForInjuredTargetToBeValid < 0.0) ? ((float)Time.Current + Driver.GetCombatFloatAttribute(CombatFloatAttributes.TimeToInvalidateInjuredTarget) * 1000f + RandomNumber.GetFloat(-1500.0, 1500.0)) : TimeForInjuredTargetToBeValid);
				if ((float)Time.Current > TimeForInjuredTargetToBeValid)
				{
					State = VehicleTask.Finish;
					return base.ProcessPreFSM();
				}
			}
			else
			{
				TimeForInjuredTargetToBeValid = -1f;
			}
			if (!pBestTargetInfo.AreWhereaboutsKnown())
			{
				State = VehicleTask.Finish;
				return base.ProcessPreFSM();
			}
			if (pBestTargetInfo.LosStatus == LosStatus.Clear)
			{
				ShoutTargetLocation(pBestTarget);
			}
			pBestTargetInfo.IsBeingTargeted = true;
			if (Target != pBestTarget)
			{
				Target = pBestTarget;
				State = VehicleTask.Analyze;
			}
			return base.ProcessPreFSM();
		}

		protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
		{
			if (AI_Controller.AIEntities.ContainsKey(Driver))
			{
				return FSM_Return.Continue;
			}
			switch ((VehicleTask)iCurrentState)
			{
			case VehicleTask.Analyze:
				if (eStateEvent == FSM_Event.OnUpdate)
				{
					Analyze_OnUpdate();
				}
				break;
			case VehicleTask.Chase:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Chase_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					Chase_OnUpdate();
					break;
				case FSM_Event.OnExit:
					Chase_OnExit();
					break;
				}
				break;
			case VehicleTask.Approach:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Approach_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					Approach_OnUpdate();
					break;
				case FSM_Event.OnExit:
					Approach_OnExit();
					break;
				}
				break;
			case VehicleTask.Reposition:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Reposition_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					Reposition_OnUpdate();
					break;
				case FSM_Event.OnExit:
					Reposition_OnExit();
					break;
				}
				break;
			case VehicleTask.Finish:
				return FSM_Return.Quit;
			}
			return FSM_Return.Continue;
		}

		private void Analyze_OnUpdate()
		{
			if (IsChaseAppropriate())
			{
				State = VehicleTask.Chase;
				return;
			}
			if (IsRepositionAppropriate())
			{
				State = VehicleTask.Reposition;
				return;
			}
			if (IsApproachAppropriate())
			{
				State = VehicleTask.Approach;
				return;
			}
			State = VehicleTask.Finish;
			Log.Write(Log.Level.DEBUG, this, "No state can be selected, exiting task...");
		}

		private void Chase_OnEnter()
		{
			Vehicle.ForceSearchLightOn();
			Driver.BlockPermanentEvents = true;
			Driver.Task.StartVehicleMission(Vehicle, Target, VehicleMissionType.GoTo, CalculateCruiseSpeedForChase(), VehicleDrivingFlags.DrivingModeAvoidVehicles, 0f, -1f);
			Driver.AddVehicleCombatSubtask(Target);
			Log.Write(Log.Level.DEBUG, this, "Chase");
		}

		private void Chase_OnUpdate()
		{
			if (IsChaseNoLongerAppropriate())
			{
				State = VehicleTask.Analyze;
			}
			else if (Driver.GetScriptTaskStatus(ScriptTaskNameHash.VehicleMission) == ScriptTaskStatus.Finished)
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
			else
			{
				Driver.DrivingSpeed = CalculateCruiseSpeedForChase();
			}
		}

		private void Chase_OnExit()
		{
			Vehicle.IsSearchLightOn = false;
			Driver.BlockPermanentEvents = false;
		}

		private void Approach_OnEnter()
		{
			Vehicle.ForceSearchLightOn();
			Driver.BlockPermanentEvents = true;
			Driver.Task.StartVehicleMission(Vehicle, Target, VehicleMissionType.GoTo, CalculateCruiseSpeedForApproach(), VehicleDrivingFlags.DrivingModeAvoidVehicles, 0f, -1f);
			Driver.AddVehicleCombatSubtask(Target);
			Log.Write(Log.Level.DEBUG, this, "Approach");
		}

		private void Approach_OnUpdate()
		{
			if (IsApproachNoLongerAppropriate())
			{
				State = VehicleTask.Analyze;
			}
			else if (Driver.GetScriptTaskStatus(ScriptTaskNameHash.VehicleMission) == ScriptTaskStatus.Finished)
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
			else
			{
				Driver.DrivingSpeed = CalculateCruiseSpeedForApproach();
			}
		}

		private void Approach_OnExit()
		{
			Vehicle.IsSearchLightOn = false;
			Driver.BlockPermanentEvents = false;
		}

		private void Reposition_OnEnter()
		{
			Vector3 vFleePosition = CalculateFleePosition(Vehicle.Position, Target.Position);
			Driver.BlockPermanentEvents = true;
			Driver.Task.StartVehicleMission(Vehicle, vFleePosition, VehicleMissionType.GoTo, RepositionCruiseSpeed, VehicleDrivingFlags.DrivingModeAvoidVehicles, 0f, -1f);
			Log.Write(Log.Level.DEBUG, this, "Reposition");
		}

		private void Reposition_OnUpdate()
		{
			if (IsRepositionNoLongerAppropriate())
			{
				State = VehicleTask.Analyze;
			}
			else if (Driver.GetScriptTaskStatus(ScriptTaskNameHash.VehicleMission) == ScriptTaskStatus.Finished)
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
		}

		private void Reposition_OnExit()
		{
			Driver.BlockPermanentEvents = false;
		}

		public override string ToString()
		{
			return $"TaskSubmarineChase [{Vehicle.Handle}]";
		}
	}

	protected int LeaveBeachedSubTimer;

	protected bool IsExitingOnLowWater;

	private int NextTargettingUpdateFrame;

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

	protected override string Name => "Sub";

	protected override TargetLossResponse TargetLossResponse
	{
		get
		{
			Spawned spawned = Spawned;
			if (spawned == null || !spawned.Options.PedsNeverLoseTarget)
			{
				return TargetLossResponse.ExitTask;
			}
			return TargetLossResponse.NeverLoseTarget;
		}
	}

	protected virtual float FleeCruiseSpeed => 30f;

	protected virtual float SeekCruiseSpeed => 25f;

	protected virtual float SeekTargetArrivedDist => 15f;

	protected virtual float SearchCruiseSpeed => 20f;

	protected virtual float SearchTargetArrivedDist => 20f;

	protected virtual int MaxTimeToLeaveBeachedSub => 5000;

	public SubmarineAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		base.Vehicle.IsSirenActive = false;
		base.Vehicle.ForceInteriorLightOn(toggle: true);
		base.Vehicle.SetScriptedLightSetting(ScriptedVehicleLightSetting.ForceVehicleLightsOn);
		base.Driver.SetDecisionMaker(DecisionMakerTypeHash.Swat);
		base.Driver.SetCombatAttribute(CombatAttributes.CanSeeUnderwaterPeds, activeSkill: true);
		base.Driver.SetCombatAttribute(CombatAttributes.CruiseAndBlockInVehicle, activeSkill: false);
	}

	private static bool IsSubmarineBeached(Vehicle pVehicle)
	{
		if (Water.GetWaterLevel(pVehicle.Position, out var fWaterHeight))
		{
			EntityBone[] array = new EntityBone[6]
			{
				pVehicle.Bones[11],
				pVehicle.Bones[12],
				pVehicle.Bones[13],
				pVehicle.Bones[14],
				pVehicle.Bones[15],
				pVehicle.Bones[16]
			};
			foreach (EntityBone pBone in array)
			{
				if (pBone.IsValid && fWaterHeight > pBone.Position.Z)
				{
					return false;
				}
			}
		}
		return true;
	}

	private void LeaveSubmarineIfBeached()
	{
		if (AI_Controller.AIEntities.ContainsKey(base.Driver))
		{
			return;
		}
		if (base.Vehicle.Speed < 2f && IsSubmarineBeached(base.Vehicle))
		{
			int iGameTime = Time.Current;
			LeaveBeachedSubTimer = ((LeaveBeachedSubTimer < 0) ? (iGameTime + MaxTimeToLeaveBeachedSub) : LeaveBeachedSubTimer);
			if (iGameTime > LeaveBeachedSubTimer)
			{
				base.Vehicle.IsSearchLightOn = false;
				ReleaseOccupant(base.Driver);
				Ped_AI_Controller.LaunchAI(base.Driver, new TaskLeaveSubmarine(base.Driver));
				Log.Write(Debug, Log.Level.DEBUG, this, "Submarine is beached!");
			}
		}
		else
		{
			LeaveBeachedSubTimer = -1;
		}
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

	protected override bool IsVehicleInDriveableState()
	{
		if (!base.IsVehicleInDriveableState())
		{
			return false;
		}
		if (!base.Vehicle.IsInDriveableState(checkUpright: false))
		{
			return false;
		}
		return true;
	}

	private static Vector3 CalculateFleePosition(Vector3 vMyPosition, Vector3 vTargetPosition)
	{
		float fAngle = (vMyPosition - vTargetPosition).Normalized.ToHeading().ToRad() + RandomNumber.GetFloat(0.0, Math.PI / 3.0);
		return Vector3.Clamp(new Vector3
		{
			X = vTargetPosition.X - 16000f * fAngle.Sin(),
			Y = vTargetPosition.Y + 16000f * fAngle.Cos(),
			Z = vTargetPosition.Z
		}, CWorldLimits.BottomLeft, CWorldLimits.TopRight);
	}

	private void UpdateTargetting()
	{
		if (!base.Driver.CanAttackPed(Me.Ped))
		{
			return;
		}
		VehicleType? vehicleType = Me.Vehicle?.Type;
		if (!vehicleType.HasValue)
		{
			return;
		}
		VehicleType valueOrDefault = vehicleType.GetValueOrDefault();
		if (valueOrDefault != VehicleType.SubmarineCar && valueOrDefault != VehicleType.Submarine)
		{
			return;
		}
		int iFrameCount = Game.FrameCount;
		if (iFrameCount < NextTargettingUpdateFrame)
		{
			return;
		}
		CSingleTargetInfo pTargetInfo = base.Driver.GetTargetting()?.FindTarget(Me.Ped);
		switch (pTargetInfo?.LosStatus)
		{
		case LosStatus.Clear:
			NextTargettingUpdateFrame = iFrameCount + RandomNumber.Get(10, 20);
			break;
		case null:
		case LosStatus.Blocked:
			switch (CPedGeometryAnalyser.CanPedTargetPed(base.Driver, Me.Ped))
			{
			case CanTargetResult.CanNotTarget:
				NextTargettingUpdateFrame = iFrameCount + RandomNumber.Get(10, 20);
				break;
			case CanTargetResult.CanTarget:
				if (!base.Driver.BlockPermanentEvents && !base.Driver.IsInCombat)
				{
					base.Driver.Task.Combat(Me.Ped);
				}
				base.Driver.RegisterThreat(Me.Ped);
				ShoutTargetLocation(Me.Ped);
				if (pTargetInfo != null)
				{
					pTargetInfo.LosStatus = LosStatus.Clear;
					pTargetInfo.HasEverHadClearLos = true;
				}
				NextTargettingUpdateFrame = iFrameCount + RandomNumber.Get(10, 20);
				break;
			}
			break;
		}
	}

	protected override void FrameUpdate()
	{
		base.FrameUpdate();
		if (base.Driver.IsHealthy() && base.Driver.IsInVehicle(base.Vehicle))
		{
			UpdateTargetting();
			CSingleTargetInfo pTargetInfo = base.Driver.GetTargetting()?.BestTarget;
			if (pTargetInfo != null && base.State == VehicleTask.Combat)
			{
				pTargetInfo.IsBeingTargeted = true;
			}
		}
	}

	protected virtual FSM_Task CreateChaseTask()
	{
		return new TaskSubmarineChase(base.Vehicle, base.Driver, base.Driver.GetBestCombatTarget());
	}

	protected override FSM_Return ProcessPreFSM()
	{
		LeaveSubmarineIfBeached();
		return base.ProcessPreFSM();
	}

	protected override void Unalerted_OnEnter()
	{
		Vector3 vFleePosition = CalculateFleePosition(base.Vehicle.Position, Me.Position);
		base.Driver.Task.StartVehicleMission(base.Vehicle, vFleePosition, VehicleMissionType.GoTo, FleeCruiseSpeed, VehicleDrivingFlags.DrivingModeAvoidVehicles, 0f, 0f);
		Log.Write(Debug, Log.Level.DEBUG, this, "Wander");
	}

	protected override void Flee_OnEnter()
	{
		base.Flee_OnEnter();
		Vector3 vFleePosition = CalculateFleePosition(base.Vehicle.Position, Me.Position);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartVehicleMission(base.Vehicle, vFleePosition, VehicleMissionType.GoTo, FleeCruiseSpeed, VehicleDrivingFlags.DrivingModeAvoidVehicles, 0f, 0f);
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
		float fCruiseSpeed = (bGoToLastSeenPosition ? SeekCruiseSpeed : SearchCruiseSpeed);
		float fTargetArrivedDist = (bGoToLastSeenPosition ? SeekTargetArrivedDist : SearchTargetArrivedDist);
		Vector3 vSearchPoint = Dispatch.FindSearchPointForSubmarine(Me.WantedSearchCenterPosition, MinSearchRadius, MaxSearchRadius, bGoToLastSeenPosition);
		if (vSearchPoint == Vector3.Zero)
		{
			base.State = VehicleTask.WaitForSearch;
			return;
		}
		CurrentDispatchLocation = vSearchPoint;
		TaskSequence sequence = new TaskSequence();
		sequence.AddTask.StartVehicleMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, fCruiseSpeed, VehicleDrivingFlags.DrivingModeAvoidVehicles, fTargetArrivedDist, 0f);
		sequence.AddTask.StartVehicleMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles, 0f, 0f);
		sequence.Close();
		base.Vehicle.ForceSearchLightOn();
		base.Vehicle.IsSirenActive = false;
		base.Driver.PerformSequence(sequence);
		sequence.Dispose();
		Log.Write(Debug && base.State != VehicleTask.Seek, Log.Level.DEBUG, this, bGoToLastSeenPosition ? "Seek" : "Search");
	}

	protected override void Search_OnExit()
	{
		base.Search_OnExit();
		base.Vehicle.IsSearchLightOn = false;
	}

	protected override void WaitForSearch_OnEnter()
	{
		base.Driver.Task.StartVehicleMission(base.Vehicle, Me.Position, VehicleMissionType.GoTo, 0f, VehicleDrivingFlags.DrivingModeStopForVehicles, 0f, 0f);
		Log.Write(Debug, Log.Level.DEBUG, this, "Wait for search Position");
	}

	protected override void Combat_OnEnter()
	{
		FSM_Task pNewTask = CreateChaseTask();
		SetSubtaskFSM(pNewTask);
		Log.Write(Debug, Log.Level.DEBUG, this, "Attack");
	}

	protected override void Combat_OnUpdate()
	{
		FSM_Task subtaskFSM = base.SubtaskFSM;
		if (subtaskFSM == null || subtaskFSM.HasTerminated)
		{
			base.State = ChooseNextState();
		}
	}

	protected override void Combat_OnExit()
	{
		base.Combat_OnExit();
		base.Driver.BlockPermanentEvents = false;
	}
}
