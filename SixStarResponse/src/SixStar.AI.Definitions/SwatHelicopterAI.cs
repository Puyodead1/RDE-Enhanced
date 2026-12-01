using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class SwatHelicopterAI : PoliceHelicopterAI
{
	private class SwatPassengerAI : PedAI
	{
		protected enum Task
		{
			Start = -1,
			StreamAssets,
			EntryAnim,
			ExitVehicle,
			RappelFromHeli,
			Combat,
			Finish
		}

		private bool OrderSet;

		protected override string Name => "SwatPassenger";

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

		public SwatPassengerAI(Ped ped)
			: base(ped)
		{
		}

		protected Task ChooseDropOffState()
		{
			if (HelicopterAI.IsHeliLanded(base.Ped.CurrentVehicle))
			{
				return Task.Combat;
			}
			return Task.RappelFromHeli;
		}

		protected override FSM_Return ProcessPreFSM()
		{
			if (!base.Ped.IsHealthy())
			{
				return FSM_Return.Quit;
			}
			if (!OrderSet && !HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				if (Me.IsWanted)
				{
					CPedIntelligence intelligence = base.Ped.GetIntelligence();
					if (intelligence == null || !intelligence.HasOrder())
					{
						base.Ped.SetLawEnforcementOrder();
						base.Ped.SetConfigFlag(PedConfigFlagToggles.DontRemoveWithValidOrder, value: true);
					}
				}
				OrderSet = true;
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
			case Task.EntryAnim:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					EntryAnim_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					EntryAnim_OnUpdate();
					break;
				case FSM_Event.OnExit:
					EntryAnim_OnExit();
					break;
				}
				break;
			case Task.ExitVehicle:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					ExitVehicle_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					ExitVehicle_OnUpdate();
					break;
				}
				break;
			case Task.RappelFromHeli:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					RappelFromHeli_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					RappelFromHeli_OnUpdate();
					break;
				case FSM_Event.OnExit:
					RappelFromHeli_OnExit();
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

		private void Start_OnUpdate()
		{
			if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else if (base.Ped.GetConfigFlag(PedConfigFlagToggles.AdditionalRappellingPed))
			{
				State = Task.StreamAssets;
			}
			else
			{
				State = ChooseDropOffState();
			}
		}

		private void StreamAssets_OnEnter()
		{
			if (!HelicopterAI.RequestEntrySeatDictionary(base.Ped.SeatIndex))
			{
				State = ChooseDropOffState();
				return;
			}
			base.Ped.IsVisible = false;
			Log.Write(Log.Level.DEBUG, this, "Stream assets");
		}

		private void StreamAssets_OnUpdate()
		{
			if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else if (HelicopterAI.AreEntrySeatDictionaryLoaded(base.Ped.SeatIndex))
			{
				State = Task.EntryAnim;
			}
		}

		private void StreamAssets_OnExit()
		{
			base.Ped.IsVisible = true;
		}

		private void EntryAnim_OnEnter()
		{
			CrClipAsset rEntryAnimation = HelicopterAI.GetEntryAnimationForSeat(base.Ped.SeatIndex);
			if (!rEntryAnimation.ClipDictionary.IsLoaded)
			{
				State = ChooseDropOffState();
				return;
			}
			base.Ped.BlockPermanentEvents = true;
			base.Ped.Task.PlayAnimation(rEntryAnimation, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.None, 0f);
			base.Ped.ForceAIAndAnimationUpdate();
			Log.Write(Log.Level.DEBUG, this, "Entry animation");
		}

		private void EntryAnim_OnUpdate()
		{
			if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.PlayAnim) == ScriptTaskStatus.Finished)
			{
				State = ChooseDropOffState();
			}
		}

		private void EntryAnim_OnExit()
		{
			base.Ped.BlockPermanentEvents = false;
		}

		private void ExitVehicle_OnEnter()
		{
			base.Ped.Task.LeaveVehicle(LeaveVehicleFlags.DontWaitForVehicleToStop | LeaveVehicleFlags.LeaveDoorOpen);
			Log.Write(SwatHelicopterAI.DebugAI, Log.Level.DEBUG, this, "Exit vehicle");
		}

		private void ExitVehicle_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.LeaveAnyVehicle) == ScriptTaskStatus.Finished)
			{
				State = Task.Finish;
			}
		}

		private void RappelFromHeli_OnEnter()
		{
			base.Ped.BlockPermanentEvents = true;
			base.Ped.RappelFromHelicopter(3f);
			Log.Write(SwatHelicopterAI.DebugAI, Log.Level.DEBUG, this, "Rappel");
		}

		private void RappelFromHeli_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.RappelFromHeli) == ScriptTaskStatus.Finished)
			{
				State = Task.Combat;
			}
		}

		private void RappelFromHeli_OnExit()
		{
			base.Ped.BlockPermanentEvents = false;
		}

		private void Combat_OnEnter()
		{
			if (!base.Ped.IsInCombat)
			{
				Ped pTarget = base.Ped.GetBestCombatTarget();
				if (base.Ped.CanAttackPed(pTarget))
				{
					base.Ped.Task.Combat(pTarget, TaskCombatFlags.None, (TaskThreatResponseFlags)4);
				}
			}
			Log.Write(Log.Level.DEBUG, this, "Combat");
		}

		private void Combat_OnUpdate()
		{
			if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Finish;
				return;
			}
			Task eNextState = ChooseDropOffState();
			if (eNextState != Task.Combat)
			{
				State = eNextState;
			}
			else if (!base.Ped.IsInCombat && base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.Combat) == ScriptTaskStatus.Finished)
			{
				State = Task.ExitVehicle;
			}
		}

		private void Finish_OnEnter()
		{
			if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				base.Ped.ResetLastVehicle();
			}
			Log.Write(Log.Level.DEBUG, this, "Finished");
		}
	}

	protected new enum VehicleTask
	{
		Start = -1,
		GoToStagingArea,
		ReduceAltitude,
		DropOffPassengers,
		WaitForPassengers,
		Flee
	}

	private TacticalAnalysis TacticalAnalysis;

	private int LeftSeatSpawnCount;

	private int RightSeatSpawnCount;

	private bool LeftSeatCanSpawn = true;

	private bool RightSeatCanSpawn = true;

	private int TimeLandingAreaBlocked = -1;

	private int TimeUnableToLandNearArea = -1;

	private int TimeSpentAtDropZone = -1;

	private int TimeAfterDropOff = -1;

	private Vector3 DropOffPoint;

	private bool DropOffPassengers = true;

	private WorldProbe HeightMapAvoidProbe;

	private bool? ForceHeightMapAvoidance;

	private WorldProbe LandingProbe;

	private bool? LandAtDropOffPoint;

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

	protected override string Name => "SwatHelicopter";

	protected override int DefaultStateFSM => -1;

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

	protected virtual int IdealFlightHeightForLand => 40;

	protected virtual int IdealFlightHeightForRappel => 30;

	protected virtual int MaxFlightHeightForRappel => 35;

	protected virtual int MinAbsoluteFlightHeight => 15;

	protected virtual float CruiseSpeed => 20f;

	protected virtual float TargetReachedDistance => 7f;

	protected virtual float MinTargetReachedDistance => 4f;

	protected override DispatchType OrderDispatchTypeOverride => DispatchType.DT_SwatHelicopter;

	protected virtual TacticalAnalysis.TacticalAnalysisData AnalysisParams => new TacticalAnalysis.TacticalAnalysisData
	{
		MinHeight = -2f,
		MaxHeight = 2f,
		MinRadius = 2f,
		MaxRadius = 30f,
		MaxPointsToSearch = 64,
		MaxDirectionsToSearch = 32,
		WorldProbeTest = CreateWorldProbe,
		ShouldInvalidateObstructedPoints = true,
		NavmeshFlags = (GetSafePositionFlags.NotInterior | GetSafePositionFlags.NotWater)
	};

	protected virtual int PassengersToDropOffForEachSeat => 2;

	protected virtual int MaxTimeLandingAreaBlocked => 2000;

	protected virtual int MaxTimeUnableToLandNearArea => 8000;

	protected virtual int MaxTimeSpentLandedBeforeFlee => 10000;

	protected virtual int MaxTimeAfterDropOffBeforeFlee => 1000;

	public SwatHelicopterAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}

	private static WorldProbe CreateWorldProbe(Vector3 vNavmeshPoint, Vector3 vSourcePosition)
	{
		Vector3 vStartPosition = new Vector3(vNavmeshPoint.X, vNavmeshPoint.Y, vNavmeshPoint.Z + 0.25f + 9.25f);
		Vector3 vEndPosition = new Vector3(vNavmeshPoint.X, vNavmeshPoint.Y, vNavmeshPoint.Z + 40f - 9.25f);
		return new WorldProbe(WorldProbe.ProbeData.CreateCapsuleProbe(vStartPosition, vEndPosition, 9.25f, IntersectFlags.LosToEntity | IntersectFlags.Vehicles), parallel: true);
	}

	protected static bool CanPassengersExitHeli(Vehicle vehicle)
	{
		return HelicopterAI.GetHeliTimeSpentLanded(vehicle) > 0.5f;
	}

	private void ProcessPedGroups()
	{
		Ped[] pPassengers = new Ped[2]
		{
			base.Vehicle.GetLastPedOnSeat(VehicleSeat.LeftRear),
			base.Vehicle.GetLastPedOnSeat(VehicleSeat.RightRear)
		};
		if (LeftSeatCanSpawn && RightSeatCanSpawn)
		{
			for (int i = 0; i < pPassengers.Length; i++)
			{
				if (!pPassengers[i].IsUsable())
				{
					return;
				}
			}
		}
		List<Ped> pPedGroup = new List<Ped>();
		foreach (Ped pPed in pPassengers)
		{
			if (pPed.IsHealthy() && pPed.PedType == PedType.Swat && !pPed.IsInGroup)
			{
				pPedGroup.Add(pPed);
			}
		}
		if (pPedGroup.Count != 0)
		{
			pPedGroup.CreatePedGroup();
		}
	}

	private void RequestPedModelsForSeat(VehicleSeat eSeat)
	{
		foreach (Model item in Spawned?.VInfo.Peds[eSeat].Items.Select((PedSpawnInfo x) => x.Model).Distinct())
		{
			StreamingController.Request(item);
		}
	}

	private void RequestAllPedModels()
	{
		foreach (Model item in Spawned?.VInfo.Peds[VehicleSeat.LeftRear].Items.Select((PedSpawnInfo x) => x.Model).Distinct().Union(Spawned?.VInfo.Peds[VehicleSeat.RightRear].Items.Select((PedSpawnInfo x) => x.Model)))
		{
			StreamingController.Request(item);
		}
	}

	private void RequestPedAssets()
	{
		RequestAllPedModels();
		HelicopterAI.RequestEntrySeatDictionaries();
	}

	private bool DetermineDropOffParameters()
	{
		if (TacticalAnalysis == null)
		{
			DropOffPassengers = false;
			return true;
		}
		if (!TryFindLocationForDropOff())
		{
			return false;
		}
		bool num = TryCheckShouldLandAtDropOffPoint();
		bool bFinishedHeightCheck = TryCheckShouldForceHeightMapAvoidance();
		return num & bFinishedHeightCheck;
	}

	private bool TryFindLocationForDropOff()
	{
		if (DropOffPoint != Vector3.Zero)
		{
			return true;
		}
		if (!TacticalAnalysis.ScorePoints())
		{
			return false;
		}
		if (!TacticalAnalysis.GetBestPoint(out var vDropOffPoint))
		{
			DropOffPassengers = false;
			return true;
		}
		DropOffPoint = vDropOffPoint;
		Log.Write(Log.Level.DEBUG, this, "Drop off point: " + DropOffPoint);
		return true;
	}

	private bool TryCheckShouldLandAtDropOffPoint()
	{
		if (LandAtDropOffPoint.HasValue)
		{
			return true;
		}
		if (!RandomNumber.GetBool())
		{
			LandAtDropOffPoint = false;
			return true;
		}
		if (LandingProbe == null)
		{
			Vector3 vTestArea = new Vector3(15f, 15f, 40f);
			Vector3 vBoxPosition = new Vector3(DropOffPoint.X, DropOffPoint.Y, DropOffPoint.Z + 20f + 0.15f);
			Vector3 vTestRotation = Geometry.EulerFromDirection(Vector3.Cross(base.Vehicle.ForwardVector, Vector3.RelativeTop / 2f).Normalized).Normalized;
			WorldProbe.ProbeData rProbeDesc = WorldProbe.ProbeData.CreateBoxProbe(vBoxPosition, vTestArea, vTestRotation, EulerRotationOrder.YXZ, IntersectFlags.LosToEntity | IntersectFlags.Vehicles | IntersectFlags.Rivers);
			LandingProbe = new WorldProbe(rProbeDesc);
			LandingProbe.Submit();
		}
		if (LandingProbe.GetResult(out var rProbeResult) != ShapeTestStatus.Ready)
		{
			return false;
		}
		LandAtDropOffPoint = !rProbeResult.DidHit;
		return true;
	}

	private bool TryCheckShouldForceHeightMapAvoidance()
	{
		if (ForceHeightMapAvoidance.HasValue)
		{
			return true;
		}
		if (HeightMapAvoidProbe == null)
		{
			WorldProbe.ProbeData rProbeDesc = WorldProbe.ProbeData.CreateLOSProbe(vEndPosition: new Vector3(DropOffPoint.X, DropOffPoint.Y, DropOffPoint.Z + (float)IdealFlightHeightForRappel), vStartPosition: base.Vehicle.Position);
			HeightMapAvoidProbe = new WorldProbe(rProbeDesc);
			HeightMapAvoidProbe.Submit();
		}
		if (HeightMapAvoidProbe.GetResult(out var rProbeResult) != ShapeTestStatus.Ready)
		{
			return false;
		}
		ForceHeightMapAvoidance = rProbeResult.DidHit;
		return true;
	}

	private static bool CanDropOffNearTarget(Ped pTarget)
	{
		if (pTarget.IsUsable() && !pTarget.IsInVehicle())
		{
			return true;
		}
		return false;
	}

	protected virtual bool ShouldDropOffPassengers(out Ped pTarget)
	{
		pTarget = null;
		if (!base.Vehicle.AllowRappel)
		{
			return false;
		}
		Vector3 vPlayerPosition = Me.Position;
		Ped pPed = Spawned?.Incident?.Enemies.OrderBy((Ped p) => (!p.IsUsable()) ? float.MaxValue : p.Position.DistanceTo(vPlayerPosition)).FirstOrDefault((Ped p) => CanDropOffNearTarget(p));
		if (pPed.IsUsable())
		{
			pTarget = pPed;
			return true;
		}
		if (base.Driver.CanAttackPed(Me.Ped) && CanDropOffNearTarget(Me.Ped))
		{
			pTarget = Me.Ped;
			return true;
		}
		return false;
	}

	private bool ShouldAbortDeployment()
	{
		if (!IncidentManager.HasActiveIncident && !base.Driver.CanAttackPed(Me.Ped))
		{
			LastFleeFromCombatReason = "No wanted incidents are active";
			return true;
		}
		if (!HelicopterAI.DoesHeliHaveAlivePassengers(base.Vehicle) && !HelicopterAI.IsHeliLanded(base.Vehicle))
		{
			LastFleeFromCombatReason = "All passengers are no existant/dead";
			return true;
		}
		return false;
	}

	private Ped CreateExtraPassenger(PedSpawnInfo pInfo, VehicleSeat seat)
	{
		Ped pExtraPed = SpawnQueue.SpawnPedOnSeat(base.Vehicle, seat, pInfo);
		if (!pExtraPed.IsUsable())
		{
			return null;
		}
		pExtraPed.SetPopulationType(EntityPopulationType.RandomAmbient);
		pExtraPed.SetAsLawEnforcement();
		pExtraPed.TargetLossResponse = TargetLossResponse.SearchForTarget;
		pExtraPed.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
		pExtraPed.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
		pExtraPed.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
		pExtraPed.SetCombatAttribute(CombatAttributes.CanFightArmedPedsWhenNotArmed, activeSkill: true);
		pExtraPed.SetConfigFlag(PedConfigFlagToggles.AdditionalRappellingPed, value: true);
		pExtraPed.SetConfigFlag(PedConfigFlagToggles.CreatedByDispatch, value: true);
		Vector3 vPosition = pExtraPed.Position;
		IEnumerable<Ped> pEnemyList = Spawned?.Incident?.Enemies.Where((Ped p) => p.IsHealthy()).OrderBy((Ped p) => p.Position.DistanceTo(vPosition)).Take(8);
		if (pEnemyList != null && pEnemyList.Any())
		{
			foreach (Ped pEnemy in pEnemyList)
			{
				pExtraPed.RegisterThreat(pEnemy);
			}
		}
		else
		{
			pExtraPed.RegisterThreat(Me.Ped);
			pExtraPed.GetTargetting()?.RemoveTarget(Me.Ped);
		}
		Spawned?.Options.ApplyAttributesForPed(pExtraPed, bAllowCombatTask: false);
		Spawned.Incident?.Cops.Add(pExtraPed);
		EntityMonitor.SpawnedPeds.Add(pExtraPed);
		Log.Write(Log.Level.DEBUG, this, $"New ped created on {seat} seat: {pExtraPed.Handle}");
		return pExtraPed;
	}

	private bool TryDropOffPassengerFromSeat(VehicleSeat eSeat, bool bSpawnNewPed)
	{
		int iPedCount;
		switch (eSeat)
		{
		case VehicleSeat.LeftRear:
			if (!LeftSeatCanSpawn)
			{
				return false;
			}
			iPedCount = LeftSeatSpawnCount;
			break;
		case VehicleSeat.RightRear:
			if (!RightSeatCanSpawn)
			{
				return false;
			}
			iPedCount = RightSeatSpawnCount;
			break;
		default:
			return false;
		}
		if (iPedCount >= PassengersToDropOffForEachSeat)
		{
			return false;
		}
		Ped pPassenger;
		if (bSpawnNewPed)
		{
			if (!base.WasSpawnedIn)
			{
				return false;
			}
			if (!base.Vehicle.IsSeatFree(eSeat))
			{
				return false;
			}
			PedSpawnInfo pInfo = Spawned.VInfo.Peds[eSeat].RandomElement();
			pPassenger = CreateExtraPassenger(pInfo, eSeat);
		}
		else
		{
			pPassenger = base.Vehicle.GetLastPedOnSeat(eSeat);
		}
		Log.Write(Log.Level.DEBUG, this, $"Drop off passenger {iPedCount + 1} from {eSeat}");
		if (!pPassenger.IsHealthy())
		{
			return false;
		}
		if (!pPassenger.IsLawEnforcement())
		{
			return false;
		}
		if (AI_Controller.AIEntities.ContainsKey(pPassenger))
		{
			return false;
		}
		switch (eSeat)
		{
		case VehicleSeat.LeftRear:
			LeftSeatSpawnCount++;
			break;
		case VehicleSeat.RightRear:
			RightSeatSpawnCount++;
			break;
		}
		Ped_AI_Controller.LaunchAI(pPassenger, new SwatPassengerAI(pPassenger));
		if (pPassenger.PedType == PedType.Swat && pPassenger.GetIntelligence()?.GetOrder() is CSwatOrder order)
		{
			order.StagingLocation = DropOffPoint;
		}
		if (iPedCount + 1 < PassengersToDropOffForEachSeat)
		{
			RequestPedModelsForSeat(eSeat);
			HelicopterAI.RequestEntrySeatDictionary(eSeat);
		}
		Spawned?.PassengersInfo.Remove(pPassenger);
		return true;
	}

	private bool WaitAndTrySpawnNextSetForSeat(VehicleSeat eSeat)
	{
		int iPedCount;
		switch (eSeat)
		{
		case VehicleSeat.LeftRear:
			if (!LeftSeatCanSpawn)
			{
				return false;
			}
			iPedCount = LeftSeatSpawnCount;
			break;
		case VehicleSeat.RightRear:
			if (!RightSeatCanSpawn)
			{
				return false;
			}
			iPedCount = RightSeatSpawnCount;
			break;
		default:
			return false;
		}
		if (iPedCount >= PassengersToDropOffForEachSeat)
		{
			return false;
		}
		if (!base.Vehicle.IsSeatFree(eSeat))
		{
			return true;
		}
		Ped pLastPed = base.Vehicle.GetLastPedOnSeat(eSeat);
		if (pLastPed.IsUsable())
		{
			if (pLastPed.IsInVehicle(base.Vehicle))
			{
				return true;
			}
			if (pLastPed.IsAttachedToAnyVehicle())
			{
				return true;
			}
		}
		return TryDropOffPassengerFromSeat(eSeat, bSpawnNewPed: true);
	}

	protected override bool ShouldFleeFromCombat()
	{
		if (State == VehicleTask.Flee)
		{
			return true;
		}
		return base.ShouldFleeFromCombat();
	}

	protected override void FrameUpdate()
	{
		base.FrameUpdate();
	}

	public override void Abort()
	{
		base.Abort();
		TacticalAnalysis?.Shutdown();
	}

	protected override FSM_Return ProcessPreFSM()
	{
		if (DropOffPassengers)
		{
			SSRVehicleAI.KeepAliveTargettingForPed(base.Driver);
		}
		return base.ProcessPreFSM();
	}

	protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		if (AI_Controller.AIEntities.ContainsKey(base.Driver))
		{
			return FSM_Return.Continue;
		}
		if (!DropOffPassengers)
		{
			return base.ProcessFSM(iCurrentState, eStateEvent);
		}
		switch ((VehicleTask)iCurrentState)
		{
		case VehicleTask.Start:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Start_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Start_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Start_OnExit();
				break;
			}
			break;
		case VehicleTask.GoToStagingArea:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				GoToStagingArea_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				GoToStagingArea_OnUpdate();
				break;
			case FSM_Event.OnExit:
				GoToStagingArea_OnExit();
				break;
			}
			break;
		case VehicleTask.ReduceAltitude:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				ReduceAltitude_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				ReduceAltitude_OnUpdate();
				break;
			case FSM_Event.OnExit:
				ReduceAltitude_OnExit();
				break;
			}
			break;
		case VehicleTask.DropOffPassengers:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				DropOffPassengers_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				DropOffPassengers_OnUpdate();
				break;
			case FSM_Event.OnExit:
				DropOffPassengers_OnExit();
				break;
			}
			break;
		case VehicleTask.WaitForPassengers:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				WaitForPassengers_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				WaitForPassengers_OnUpdate();
				break;
			case FSM_Event.OnExit:
				WaitForPassenger_OnExit();
				break;
			}
			break;
		case VehicleTask.Flee:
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
		}
		return FSM_Return.Continue;
	}

	private void Start_OnEnter()
	{
		if (base.Driver.GetTargetting() == null)
		{
			base.Driver.RegisterThreat(Me.Ped);
			base.Driver.GetTargetting()?.RemoveTarget(Me.Ped);
		}
		if (!(DropOffPassengers = ShouldDropOffPassengers(out var pTarget)))
		{
			State = (VehicleTask)ChooseNextState();
			return;
		}
		TacticalAnalysis = new TacticalAnalysis(pTarget, base.Vehicle.Position, AnalysisParams);
		TacticalAnalysis.Initialize();
		base.Vehicle.SetTurbulenceScalar(0.1f);
		Log.Write(Log.Level.DEBUG, this, "Deploy Target: " + pTarget.Handle);
	}

	private new void Start_OnUpdate()
	{
		if (DetermineDropOffParameters())
		{
			if (!DropOffPassengers)
			{
				TacticalAnalysis?.Shutdown();
				State = (VehicleTask)ChooseNextState();
			}
			else
			{
				State = VehicleTask.GoToStagingArea;
			}
		}
	}

	private void Start_OnExit()
	{
		HeightMapAvoidProbe?.Dispose();
		HeightMapAvoidProbe = null;
		LandingProbe?.Dispose();
		LandingProbe = null;
		base.Vehicle.SetTurbulenceScalar(1f);
	}

	private void GoToStagingArea_OnEnter()
	{
		int iFlightHeight = IdealFlightHeightForRappel;
		HeliMissionFlags eMissionFlags = ((ForceHeightMapAvoidance == true) ? HeliMissionFlags.HeightMapOnlyAvoidance : HeliMissionFlags.DontDoAvoidance);
		if (LandAtDropOffPoint == true)
		{
			iFlightHeight = IdealFlightHeightForLand;
			eMissionFlags |= HeliMissionFlags.LandOnArrival;
		}
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, DropOffPoint, VehicleMissionType.GoTo, CruiseSpeed, -1f, -1, iFlightHeight, -1f, -1f, eMissionFlags);
		Log.Write(Debug, Log.Level.DEBUG, this, ((LandAtDropOffPoint == true) ? "Land to" : "Go to") + " staging area");
		foreach (Ped ped in base.Vehicle.GetOccupants())
		{
			if (ped.IsHealthy() && ped.PedType == PedType.Swat && ped.GetIntelligence()?.GetOrder() is CSwatOrder order)
			{
				if (LandAtDropOffPoint == true)
				{
					order.SwatDispatchOrder = (ped.IsDriving() ? CSwatOrder.OrderType.SO_WANTED_GOTO_DROP_OFF_LOCATION_AS_DRIVER : CSwatOrder.OrderType.SO_WANTED_GOTO_DROP_OFF_LOCATION_AS_PASSENGER);
				}
				else
				{
					order.SwatDispatchOrder = (ped.IsDriving() ? CSwatOrder.OrderType.SO_WANTED_GOTO_ABSEILING_LOCATION_AS_DRIVER : CSwatOrder.OrderType.SO_WANTED_GOTO_ABSEILING_LOCATION_AS_PASSENGER);
				}
				order.StagingLocation = DropOffPoint;
				order.AllowAdditionalPed = true;
			}
		}
	}

	private void GoToStagingArea_OnUpdate()
	{
		if (ShouldAbortDeployment())
		{
			State = VehicleTask.Flee;
			return;
		}
		if (LandAtDropOffPoint == true)
		{
			if (CanPassengersExitHeli(base.Vehicle))
			{
				State = VehicleTask.DropOffPassengers;
				return;
			}
			if (base.Vehicle.Position.DistanceTo2D(DropOffPoint) < MinTargetReachedDistance && base.Vehicle.Velocity.Z < 1f)
			{
				int iGameTime = Time.Current;
				TimeUnableToLandNearArea = ((TimeUnableToLandNearArea < 0) ? iGameTime : TimeUnableToLandNearArea);
				if (iGameTime > TimeUnableToLandNearArea + MaxTimeUnableToLandNearArea)
				{
					LandAtDropOffPoint = false;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
					return;
				}
			}
			if (base.Vehicle.IsHeliLandingAreaBlocked())
			{
				int iGameTime2 = Time.Current;
				TimeLandingAreaBlocked = ((TimeLandingAreaBlocked < 0) ? iGameTime2 : TimeLandingAreaBlocked);
				if (iGameTime2 > TimeLandingAreaBlocked + MaxTimeLandingAreaBlocked)
				{
					LandAtDropOffPoint = false;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
			}
			else
			{
				TimeLandingAreaBlocked = -1;
			}
			return;
		}
		float fDistanceFromTarget = base.Vehicle.Position.DistanceTo2D(DropOffPoint);
		if (fDistanceFromTarget < TargetReachedDistance && base.GameTimeInStateFSM >= 4000)
		{
			if (base.Vehicle.HeightAboveGround < (float)MaxFlightHeightForRappel)
			{
				State = VehicleTask.DropOffPassengers;
			}
			else if (fDistanceFromTarget < MinTargetReachedDistance)
			{
				State = VehicleTask.ReduceAltitude;
			}
		}
	}

	private void GoToStagingArea_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
		TacticalAnalysis?.Shutdown();
	}

	private void ReduceAltitude_OnEnter()
	{
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, DropOffPoint, VehicleMissionType.GoTo, CruiseSpeed, -1f, -1, MinAbsoluteFlightHeight, -1f, -1f, HeliMissionFlags.DontDoAvoidance);
		Log.Write(Debug, Log.Level.DEBUG, this, "Reducing altitude");
	}

	private void ReduceAltitude_OnUpdate()
	{
		if (CanPassengersExitHeli(base.Vehicle))
		{
			State = VehicleTask.DropOffPassengers;
		}
		else if (ShouldAbortDeployment())
		{
			State = VehicleTask.Flee;
		}
		else if (base.Vehicle.HeightAboveGround < (float)MaxFlightHeightForRappel)
		{
			State = VehicleTask.DropOffPassengers;
		}
	}

	private void ReduceAltitude_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
	}

	private void DropOffPassengers_OnEnter()
	{
		if (!HelicopterAI.IsHeliLanded(base.Vehicle))
		{
			Vector3 vHoverPosition = new Vector3(DropOffPoint.X, DropOffPoint.Y, base.Vehicle.Position.Z);
			base.Vehicle.SetTurbulenceScalar(0.1f);
			base.Driver.BlockPermanentEvents = true;
			base.Driver.Task.StartHeliMission(base.Vehicle, vHoverPosition, VehicleMissionType.GoTo, CruiseSpeed, -1f, -1, MinAbsoluteFlightHeight, -1f, -1f, HeliMissionFlags.DontDoAvoidance);
		}
		base.Vehicle.GetPedOnSeat(VehicleSeat.LeftRear)?.LeaveGroup();
		base.Vehicle.GetPedOnSeat(VehicleSeat.RightRear)?.LeaveGroup();
		RequestPedAssets();
		LeftSeatCanSpawn &= TryDropOffPassengerFromSeat(VehicleSeat.LeftRear, bSpawnNewPed: false);
		RightSeatCanSpawn &= TryDropOffPassengerFromSeat(VehicleSeat.RightRear, bSpawnNewPed: false);
		ProcessPedGroups();
	}

	private void DropOffPassengers_OnUpdate()
	{
		if (LandAtDropOffPoint == true)
		{
			if (HelicopterAI.GetHeliTimeSpentLanded(base.Vehicle) > (float)MaxTimeSpentLandedBeforeFlee)
			{
				State = VehicleTask.Flee;
				LastFleeFromCombatReason = "Deployment time expired (from landed)";
				return;
			}
		}
		else if (!base.Vehicle.IsAnyPedRappelingFromHeli())
		{
			int iGameTime = Time.Current;
			TimeSpentAtDropZone = ((TimeSpentAtDropZone < 0) ? iGameTime : TimeSpentAtDropZone);
			if (iGameTime > TimeSpentAtDropZone + MaxTimeSpentLandedBeforeFlee)
			{
				State = VehicleTask.Flee;
				LastFleeFromCombatReason = "Deployment time expired";
				return;
			}
		}
		else
		{
			TimeSpentAtDropZone = -1;
		}
		if (!LeftSeatCanSpawn && !RightSeatCanSpawn)
		{
			State = VehicleTask.WaitForPassengers;
			return;
		}
		LeftSeatCanSpawn &= WaitAndTrySpawnNextSetForSeat(VehicleSeat.LeftRear);
		RightSeatCanSpawn &= WaitAndTrySpawnNextSetForSeat(VehicleSeat.RightRear);
		ProcessPedGroups();
	}

	private void DropOffPassengers_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
	}

	private void WaitForPassengers_OnEnter()
	{
		if (!HelicopterAI.IsHeliLanded(base.Vehicle))
		{
			Vector3 vHoverPosition = new Vector3(DropOffPoint.X, DropOffPoint.Y, base.Vehicle.Position.Z);
			base.Vehicle.SetTurbulenceScalar(0.1f);
			base.Driver.BlockPermanentEvents = true;
			base.Driver.Task.StartHeliMission(base.Vehicle, vHoverPosition, VehicleMissionType.GoTo, CruiseSpeed, -1f, -1, MinAbsoluteFlightHeight, -1f, -1f, HeliMissionFlags.DontDoAvoidance);
		}
		Log.Write(Debug, Log.Level.DEBUG, this, "Wait for passengers to exit");
	}

	private void WaitForPassengers_OnUpdate()
	{
		if (HelicopterAI.GetHeliTimeSpentLanded(base.Vehicle) > (float)MaxTimeSpentLandedBeforeFlee)
		{
			State = VehicleTask.Flee;
			LastFleeFromCombatReason = "Deployment complete (from landed)";
			return;
		}
		if (base.Vehicle.IsAnyPedRappelingFromHeli() || HelicopterAI.DoesHeliHaveAlivePassengers(base.Vehicle))
		{
			TimeAfterDropOff = -1;
			return;
		}
		int iGameTime = Time.Current;
		TimeAfterDropOff = ((TimeAfterDropOff < 0) ? iGameTime : TimeAfterDropOff);
		if (iGameTime > TimeAfterDropOff + MaxTimeAfterDropOffBeforeFlee)
		{
			State = VehicleTask.Flee;
			LastFleeFromCombatReason = "Deployment complete";
		}
	}

	private void WaitForPassenger_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
	}
}
