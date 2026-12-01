using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class JetAI : AircraftAI
{
	private class TaskBailOutFromJet : PedAI
	{
		protected enum Task
		{
			Start = -1,
			BailOut,
			FreeFall,
			Parachute,
			Combat,
			Finish
		}

		protected override string Name => "Jet Pilot";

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

		public TaskBailOutFromJet(Ped ped)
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
			case Task.BailOut:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					BailOut_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					BailOut_OnUpdate();
					break;
				case FSM_Event.OnExit:
					BailOut_OnExit();
					break;
				}
				break;
			case Task.FreeFall:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					FreeFall_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					FreeFall_OnUpdate();
					break;
				}
				break;
			case Task.Parachute:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Parachute_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					Parachute_OnUpdate();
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
					State = Task.Finish;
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
			base.Ped.Weapons.Give(WeaponHash.Parachute, 1, equipNow: true, isAmmoLoaded: true);
			base.Ped.SetParachuteTintIndex(6);
			if (base.Ped.IsInVehicle())
			{
				State = Task.BailOut;
				return FSM_Return.Continue;
			}
			if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.Parachute;
				return FSM_Return.Continue;
			}
			return FSM_Return.Quit;
		}

		private void BailOut_OnEnter()
		{
			base.Ped.Task.LeaveVehicle(LeaveVehicleFlags.BailOut);
			Log.Write(Log.Level.DEBUG, this, "Bail out");
		}

		private void BailOut_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.LeaveAnyVehicle) == ScriptTaskStatus.Finished)
			{
				State = Task.FreeFall;
			}
			else if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.FreeFall;
			}
		}

		private void BailOut_OnExit()
		{
			base.Ped.ResetLastVehicle();
		}

		private void FreeFall_OnEnter()
		{
			Log.Write(Log.Level.DEBUG, this, "Freefall");
		}

		private void FreeFall_OnUpdate()
		{
			switch (base.Ped.ParachuteState)
			{
			case ParachuteState.None:
				if (!base.Ped.IsRunningRagdollTask && base.Ped.GetConfigFlag(PedConfigFlagToggles.IsStanding))
				{
					State = Task.Combat;
				}
				break;
			case ParachuteState.FreeFalling:
				State = Task.Parachute;
				break;
			}
		}

		private void Parachute_OnEnter()
		{
			base.Ped.ForceToOpenParachute();
			Log.Write(Log.Level.DEBUG, this, "Parachute");
		}

		private void Parachute_OnUpdate()
		{
			switch (base.Ped.ParachuteState)
			{
			case ParachuteState.None:
				if (!base.Ped.IsRunningRagdollTask && base.Ped.GetConfigFlag(PedConfigFlagToggles.IsStanding))
				{
					State = Task.Combat;
				}
				break;
			case ParachuteState.FreeFalling:
				if (base.GameTimeInStateFSM > 5000)
				{
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				break;
			}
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

		private void Finish_OnEnter()
		{
			Log.Write(Log.Level.DEBUG, this, "Finished");
		}
	}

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

	protected override string Name => "Jet";

	protected override int DefaultStateFSM => -1;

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

	protected override int FlareSetPerCountermeasure => 5;

	protected override int FleeFlightHeight => 100;

	protected virtual int SearchFlightHeight => 30;

	protected virtual float SearchCruiseSpeed => 60f;

	protected virtual float SearchTargetReachedDist => 30f;

	public JetAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		base.Driver.SetCombatAttribute(CombatAttributes.AllowDogFighting, activeSkill: true);
		base.Driver.SetCombatAttribute(CombatAttributes.CruiseAndBlockInVehicle, activeSkill: false);
	}

	private bool ShouldEjectPilot()
	{
		if (!base.WasSpawnedIn)
		{
			return false;
		}
		if (!base.Vehicle.IsInAir)
		{
			return false;
		}
		if (!base.Driver.IsTaskActive(TaskType.CTaskCarReactToVehicleCollisionGetOut) && base.Vehicle.IsInDriveableState(checkUpright: false))
		{
			return false;
		}
		return true;
	}

	private void EjectPilotIfJetIsDestroyed()
	{
		if (!AI_Controller.AIEntities.ContainsKey(base.Driver) && ShouldEjectPilot())
		{
			ReleaseOccupant(base.Driver);
			Ped_AI_Controller.LaunchAI(base.Driver, new TaskBailOutFromJet(base.Driver));
		}
	}

	protected override bool DoesVehicleHaveAliveOccupants()
	{
		foreach (Ped occupant in base.Vehicle.GetOccupants())
		{
			if (occupant.IsHealthy())
			{
				if (occupant.IsSittingInVehicle(base.Vehicle))
				{
					return true;
				}
				if (occupant == base.Driver && occupant.IsInVehicle(base.Vehicle))
				{
					EjectPilotIfJetIsDestroyed();
				}
			}
		}
		return false;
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

	protected override FSM_Return ProcessPreFSM()
	{
		UpdateRadarTarget();
		ManageCountermeasures();
		return base.ProcessPreFSM();
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ManageWeapons();
		ToggleWeapons();
		EjectPilotIfJetIsDestroyed();
		return base.ProcessPostFSM();
	}

	protected override void Flee_OnEnter()
	{
		base.Flee_OnEnter();
		int iFlightHeight = ComputeFleeingFlightHeight(base.Vehicle.Position);
		float fCruiseSpeed = ComputeFleeingCruiseSpeed(base.Vehicle);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartPlaneMission(base.Vehicle, Me.Ped, VehicleMissionType.Flee, fCruiseSpeed, 0f, -1, iFlightHeight, -1f, precise: false);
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
		Vector3 vSearchPoint = (CurrentDispatchLocation = Dispatch.FindSearchPointForPlane(Me.WantedSearchCenterPosition, MinSearchRadius, MaxSearchRadius, SearchFlightHeight, bGoToLastSeenPosition));
		TaskSequence sequence = new TaskSequence();
		sequence.AddTask.StartPlaneMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, SearchCruiseSpeed, SearchTargetReachedDist, -1, SearchFlightHeight, -1f, precise: false);
		sequence.AddTask.StartPlaneMission(base.Vehicle, vSearchPoint, VehicleMissionType.GoTo, SearchCruiseSpeed, 0f, -1, SearchFlightHeight);
		sequence.Close();
		base.Driver.PerformSequence(sequence);
		sequence.Dispose();
		Log.Write(Debug && base.State != VehicleTask.Seek, Log.Level.DEBUG, this, bGoToLastSeenPosition ? "Seek" : "Search");
	}

	protected override void Unalerted_OnEnter()
	{
		int iFlightHeight = ComputeFleeingFlightHeight(base.Vehicle.Position);
		float fCruiseSpeed = ComputeFleeingCruiseSpeed(base.Vehicle);
		base.Driver.Task.StartPlaneMission(base.Vehicle, Me.Ped, VehicleMissionType.Flee, fCruiseSpeed, 0f, -1, iFlightHeight, -1f, precise: false);
		Log.Write(Debug, Log.Level.DEBUG, this, "Wander");
	}
}
