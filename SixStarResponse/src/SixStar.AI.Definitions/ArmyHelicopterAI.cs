using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class ArmyHelicopterAI : AttackHelicopterAI
{
	private class ParatrooperAI : PedAI
	{
		protected enum Task
		{
			Start = -1,
			StreamAssets,
			EntryAnim,
			Wait,
			JumpOff,
			WarpOut,
			Parachute,
			Combat,
			Finish
		}

		private static TacticalAnalysis.TacticalAnalysisData TargetSeenParams = new TacticalAnalysis.TacticalAnalysisData
		{
			MinHeight = 0f,
			MaxHeight = 10f,
			MinRadius = 4f,
			MaxRadius = 30f,
			MaxPointsToSearch = 32,
			MaxDirectionsToSearch = 16,
			WorldProbeTest = CreateWorldProbe,
			NavmeshFlags = (GetSafePositionFlags.NotIsolated | GetSafePositionFlags.NotInterior | GetSafePositionFlags.NotWater | GetSafePositionFlags.UseFloodFill)
		};

		private static TacticalAnalysis.TacticalAnalysisData TargetHiddenParams = new TacticalAnalysis.TacticalAnalysisData
		{
			MinHeight = -2f,
			MaxHeight = 2f,
			MinRadius = 4f,
			MaxRadius = 30f,
			MaxPointsToSearch = 32,
			MaxDirectionsToSearch = 16,
			WorldProbeTest = CreateWorldProbe,
			NavmeshFlags = (GetSafePositionFlags.NotIsolated | GetSafePositionFlags.NotInterior | GetSafePositionFlags.NotWater | GetSafePositionFlags.UseFloodFill)
		};

		private Vector3 LandingZone;

		private VehicleSeat LastVehicleSeat;

		private TacticalAnalysis TacticalAnalysis;

		protected override string Name => "Paratrooper";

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

		public ParatrooperAI(Ped ped)
			: base(ped)
		{
		}

		private static WorldProbe CreateWorldProbe(Vector3 vNavmeshPoint, Vector3 vSourcePosition)
		{
			Vector3 vStartPosition = new Vector3(vSourcePosition.X, vSourcePosition.Y, vSourcePosition.Z + -0.8f - 1.5f);
			Vector3 vEndPosition = Vector3.Lerp(vStartPosition, vNavmeshPoint, 1f - Math.Min(0.8f, 1.85f / vStartPosition.DistanceTo(vNavmeshPoint)));
			return new WorldProbe(WorldProbe.ProbeData.CreateCapsuleProbe(vStartPosition, vEndPosition, 1.5f, IntersectFlags.LosToEntity), parallel: true);
		}

		private Ped ChooseTargetToLandNearby()
		{
			if (base.Ped.GetTargetting() != null)
			{
				Ped pTarget = base.Ped.GetBestCombatTarget();
				if (pTarget.IsUsable())
				{
					return pTarget;
				}
			}
			return Me.Ped;
		}

		private bool AreTargetGeneralWhereaboutsKnown(Ped pTarget)
		{
			if (pTarget != Me.Ped)
			{
				return true;
			}
			if (base.Ped.GetTargetting()?.FindTarget(pTarget) == null)
			{
				return false;
			}
			return true;
		}

		public override void Abort()
		{
			base.Abort();
			TacticalAnalysis?.Shutdown();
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
			case Task.JumpOff:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					JumpOff_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					JumpOff_OnUpdate();
					break;
				case FSM_Event.OnExit:
					JumpOff_OnExit();
					break;
				}
				break;
			case Task.WarpOut:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					WarpOut_OnEnter();
					break;
				case FSM_Event.OnUpdate:
					WarpOut_OnUpdate();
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
				case FSM_Event.OnExit:
					Parachute_OnExit();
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

		protected override FSM_Return ProcessPostFSM()
		{
			return base.ProcessPostFSM();
		}

		private void Start_OnUpdate()
		{
			if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.Parachute;
			}
			else if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else
			{
				State = Task.StreamAssets;
			}
		}

		private void StreamAssets_OnEnter()
		{
			base.Ped.IsVisible = false;
			RequestSkydiveExitDictionary();
			HelicopterAI.RequestEntrySeatDictionary(base.Ped.SeatIndex);
			Log.Write(Log.Level.DEBUG, this, "Stream assets");
		}

		private void StreamAssets_OnUpdate()
		{
			if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.Parachute;
			}
			else if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else
			{
				if (!IsSkydiveExitDictionaryLoaded())
				{
					return;
				}
				if (base.Ped.GetConfigFlag(PedConfigFlagToggles.AdditionalRappellingPed))
				{
					if (HelicopterAI.AreEntrySeatDictionaryLoaded(base.Ped.SeatIndex))
					{
						State = Task.EntryAnim;
					}
				}
				else
				{
					State = Task.Wait;
				}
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
				State = Task.Wait;
				return;
			}
			RequestSkydiveExitDictionary();
			base.Ped.BlockPermanentEvents = true;
			base.Ped.Task.PlayAnimation(rEntryAnimation, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.None, 0f);
			base.Ped.ForceAIAndAnimationUpdate();
			Log.Write(Log.Level.DEBUG, this, "Entry animation");
		}

		private void EntryAnim_OnUpdate()
		{
			if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.Parachute;
			}
			else if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.PlayAnim) == ScriptTaskStatus.Finished)
			{
				State = Task.Wait;
			}
		}

		private void EntryAnim_OnExit()
		{
			base.Ped.BlockPermanentEvents = false;
		}

		private void Wait_OnEnter()
		{
			int iTimeToWait = 0;
			switch (base.Ped.SeatIndex)
			{
			case VehicleSeat.LeftRear:
				iTimeToWait = RandomNumber.Get(500, 2000);
				break;
			case VehicleSeat.RightRear:
				iTimeToWait = RandomNumber.Get(25, 1500);
				break;
			}
			RequestSkydiveExitDictionary();
			Ped pTarget = ChooseTargetToLandNearby();
			TacticalAnalysis = new TacticalAnalysis(pTarget, base.Ped.Bones.Root.Position, AreTargetGeneralWhereaboutsKnown(pTarget) ? TargetSeenParams : TargetHiddenParams);
			TacticalAnalysis.Initialize();
			base.Ped.BlockPermanentEvents = true;
			base.Ped.Task.StandStill(iTimeToWait);
			Log.Write(Log.Level.DEBUG, this, "Wait");
		}

		private void Wait_OnUpdate()
		{
			if (base.Ped.ParachuteState != ParachuteState.None)
			{
				State = Task.Parachute;
			}
			else if (!HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				State = Task.Combat;
			}
			else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.StandStill) == ScriptTaskStatus.Finished)
			{
				if (CanJumpOffFromHeli(base.Ped.CurrentVehicle))
				{
					State = Task.JumpOff;
				}
				else
				{
					State = Task.Combat;
				}
			}
		}

		private void Wait_OnExit()
		{
			base.Ped.BlockPermanentEvents = false;
		}

		private void JumpOff_OnEnter()
		{
			if (Me.IsWanted)
			{
				base.Ped.SetLawEnforcementOrder(bIgnoreVehicleCheck: true);
				base.Ped.SetConfigFlag(PedConfigFlagToggles.DontRemoveWithValidOrder, value: true);
			}
			VehicleSeat eSeat = base.Ped.SeatIndex;
			CrClipAsset rExitAnimation = GetExitSkydiveAnimationForSeat(eSeat);
			if (!rExitAnimation.ClipDictionary.IsLoaded)
			{
				State = Task.WarpOut;
				return;
			}
			EntityBone pVehicleBone = GetEntityBoneForVehicleSeat(base.Ped.CurrentVehicle, eSeat);
			if (!pVehicleBone.IsValid)
			{
				State = Task.WarpOut;
				return;
			}
			FwSyncedScene pJumpOffScene = FwSyncedScene.Create(Vector3.Zero, Vector3.Zero);
			if ((object)pJumpOffScene == null || !pJumpOffScene.Exists())
			{
				State = Task.WarpOut;
				return;
			}
			pJumpOffScene.AttachTo(pVehicleBone);
			pJumpOffScene.HoldsLastFrame = false;
			pJumpOffScene.IsLooped = false;
			base.Ped.BlockPermanentEvents = true;
			base.Ped.Task.PlaySynchronizedScene(pJumpOffScene, rExitAnimation, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, SyncedSceneFlags.DontInterrupt | SyncedSceneFlags.OnAbortStopScene | SyncedSceneFlags.AbortOnDeath | SyncedSceneFlags.SetPedOutOfVehicleAtStart, RagdollBlockingFlags.BulletImpact | RagdollBlockingFlags.Fire | RagdollBlockingFlags.Electrocution | RagdollBlockingFlags.Explosion | RagdollBlockingFlags.Melee);
			Log.Write(Log.Level.DEBUG, this, "Jump off");
		}

		private void JumpOff_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.SynchronizedScene) == ScriptTaskStatus.Finished)
			{
				State = Task.Parachute;
				return;
			}
			base.Ped.SetResetFlag(PedResetFlagToggles.DisableAssistedAimLockOn, value: true);
			base.Ped.SetResetFlag(PedResetFlagToggles.DisableDynamicCapsuleRadius, value: true);
			base.Ped.SetResetFlag(PedResetFlagToggles.DisableGaitReduction, value: true);
			base.Ped.SetResetFlag(PedResetFlagToggles.DisableMotionBaseVelocityOverride, value: true);
			base.Ped.SetResetFlag(PedResetFlagToggles.IsEnteringOrExitingVehicle, value: true);
			base.Ped.SetResetFlag(PedResetFlagToggles.IsExitingVehicle, value: true);
		}

		private void JumpOff_OnExit()
		{
			base.Ped.BlockPermanentEvents = false;
			base.Ped.SetResetFlag(PedResetFlagToggles.ExitVehicleTaskFinishedThisFrame, value: true);
		}

		private void WarpOut_OnEnter()
		{
			LastVehicleSeat = base.Ped.SeatIndex;
			if (LastVehicleSeat == VehicleSeat.None)
			{
				State = Task.Parachute;
				return;
			}
			base.Ped.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
			Log.Write(ArmyHelicopterAI.DebugAI, Log.Level.DEBUG, this, "Warp out");
		}

		private void WarpOut_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.LeaveAnyVehicle) == ScriptTaskStatus.Finished)
			{
				Vehicle pVehicle = base.Ped.LastVehicle;
				if (pVehicle.IsUsable())
				{
					base.Ped.Heading = pVehicle.Heading + (((int)LastVehicleSeat % 2 == 0) ? (-90f) : 90f);
				}
				State = Task.Parachute;
			}
		}

		private void Parachute_OnEnter()
		{
			LandingZone = FindLocationForDeployment(TacticalAnalysis);
			switch (base.Ped.ParachuteState)
			{
			case ParachuteState.None:
				base.Ped.BlockPermanentEvents = true;
				base.Ped.SetResetFlag(PedResetFlagToggles.ForcePostCameraAIUpdate, value: true);
				base.Ped.SetResetFlag(PedResetFlagToggles.ForcePostCameraAnimUpdate, value: true);
				base.Ped.Skydive(instantly: true);
				break;
			case ParachuteState.FreeFalling:
			case ParachuteState.Deploying:
			case ParachuteState.Gliding:
			case ParachuteState.LandingOrFallingToDoom:
				TaskInvoker.UpdateParachuteTarget(base.Ped, LandingZone);
				break;
			}
			TacticalAnalysis?.Shutdown();
			Log.Write(Log.Level.DEBUG, this, "Parachute");
		}

		private void Parachute_OnUpdate()
		{
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.SkyDive) != ScriptTaskStatus.WaitingToStart)
			{
				switch (base.Ped.ParachuteState)
				{
				case ParachuteState.None:
					State = Task.Combat;
					break;
				case ParachuteState.FreeFalling:
					TaskInvoker.UpdateParachuteTarget(base.Ped, LandingZone);
					break;
				}
				base.Ped.SetResetFlag(PedResetFlagToggles.DisableAssistedAimLockOn, value: true);
			}
		}

		private void Parachute_OnExit()
		{
			base.Ped.ResetLastVehicle();
			base.Ped.ResetDefaultTask();
			base.Ped.BlockPermanentEvents = false;
		}

		private void Combat_OnEnter()
		{
			Ped pBestTarget = base.Ped.GetBestCombatTarget();
			if (base.Ped.CanAttackPed(pBestTarget))
			{
				base.Ped.Task.Combat(pBestTarget, TaskCombatFlags.None, (TaskThreatResponseFlags)4);
				base.Ped.SetCombatAttribute(CombatAttributes.DisableRespondedToThreatBroadcast, activeSkill: true);
			}
			Log.Write(Log.Level.DEBUG, this, "Combat");
		}

		private void Combat_OnUpdate()
		{
			if (HelicopterAI.IsPedWaitingToBeDroppedOff(base.Ped))
			{
				if (CanJumpOffFromHeli(base.Ped.CurrentVehicle))
				{
					State = Task.JumpOff;
				}
			}
			else
			{
				State = Task.Finish;
			}
		}

		private void Finish_OnEnter()
		{
			Log.Write(Log.Level.DEBUG, this, "Finished");
		}
	}

	protected new enum VehicleTask
	{
		Start = -1,
		Unalerted = 0,
		Chase = 1,
		Seek = 2,
		Search = 3,
		Flee = 4,
		AdjustHeight = 6,
		AdjustOrientation = 7,
		GoToStagingArea = 8,
		Deploy = 9
	}

	private static readonly CrClipDictionary ExitSkydiveDictionary = new CrClipDictionary("veh@helicopter@exit_skydive");

	private static readonly CrClipAsset ExitSkydiveLeftSeatAnimation = new CrClipAsset(ExitSkydiveDictionary, "rds_exit_to_skydive");

	private static readonly CrClipAsset ExitSkydiveRightSeatAnimation = new CrClipAsset(ExitSkydiveDictionary, "rps_exit_to_skydive");

	private Vector3 LastSeenPositionWhenGoToStagingAreaStarted;

	private float TimeForInjuredTargetToBeValid = -1f;

	protected readonly int RefuelTimer = -1;

	private int DeployTimer = -1;

	private int FleeTimer = -1;

	private readonly List<Ped> SwatGroup;

	private int SpawnedPedsCount;

	private Ped CurrentTarget;

	private WorldProbe Probe;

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

	protected override string Name => "ArmyHelicopter";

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

	protected override int FleeFlightHeight => 125;

	protected override float SearchCruiseSpeed => 20f;

	protected override int SearchFlightHeight => 80;

	protected virtual float CruiseSpeed => 30f;

	protected virtual float TargetArrivedDistance => 100f;

	protected virtual int MinHeightFromGround => 100;

	protected virtual int MinHeightFromTarget => 80;

	protected virtual float MinDistanceForDeployment => 150f;

	protected virtual float MaxHeightDiffForDeployment => 200f;

	protected virtual float MaxTargetSpeedForDeployment => 5f;

	protected virtual int DeployTimeInterval => 4000;

	protected virtual int FleeTimeInterval => 3000;

	public ArmyHelicopterAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s)
		: base(driver, vehicle, data, s)
	{
		RefuelTimer = Time.Current;
		SwatGroup = new List<Ped>(Spawned.VInfo.ParatrooperAmount);
	}

	private static void CreateVehicleCombatSubtaskForTarget(Ped pDriver, Ped pTarget)
	{
		bool bAddSubtask = true;
		if (pDriver.GetTargetting()?.FindTarget(pTarget) == null)
		{
			bAddSubtask = false;
			pDriver.RegisterThreat(pTarget);
			CSingleTargetInfo pTargetInfo = pDriver.GetTargetting()?.FindTarget(pTarget);
			if (pTargetInfo != null)
			{
				bAddSubtask = true;
				pTargetInfo.LastSeenInVehicle = false;
				pTargetInfo.LastSeenExpirationTimeMs = 0u;
				pTargetInfo.LastDirectionSeenMovingIn = 0f;
				pTargetInfo.LastPositionSeenAndDistance = Vector4.Zero;
			}
		}
		if (bAddSubtask)
		{
			pDriver.AddVehicleCombatSubtask(pTarget);
		}
	}

	private static bool CanJumpOffFromHeli(Vehicle pVehicle)
	{
		if (!pVehicle.IsAlive())
		{
			return false;
		}
		if (!pVehicle.IsInDriveableState())
		{
			return false;
		}
		if (pVehicle.GetStatus() == DynamicEntityStatus.STATUS_OUT_OF_CONTROL)
		{
			return false;
		}
		if (HelicopterAI.IsHeliLanded(pVehicle))
		{
			return false;
		}
		if (pVehicle.UprightValue < 0.85f)
		{
			return false;
		}
		if (Math.Abs(pVehicle.LocalRotationVelocity.Z) > 0.1f)
		{
			return false;
		}
		Vector3 vVelocity = pVehicle.GetSpeedVector(relativeToEntity: true);
		if (Math.Abs(vVelocity.X) > 1.5f)
		{
			return false;
		}
		if (Math.Abs(vVelocity.Y) > 4f)
		{
			return false;
		}
		if (Math.Abs(vVelocity.Z) > 4f)
		{
			return false;
		}
		return true;
	}

	private static bool CreateSwatGroup(List<Ped> pMembers)
	{
		pMembers.RemoveAll((Ped ped) => ped.IsInjured);
		if (pMembers.Count == 0)
		{
			return false;
		}
		bool bGroupSuccess = pMembers.CreatePedGroup();
		if (bGroupSuccess)
		{
			foreach (Ped pMember in pMembers)
			{
				pMember.ResetDefaultTask();
			}
		}
		pMembers.Clear();
		return bGroupSuccess;
	}

	private static Vector3 FindLocationForDeployment(TacticalAnalysis pTacticalAnalysis)
	{
		if (!pTacticalAnalysis.GetBestPoint(out var vDeployPosition))
		{
			Log.Write(Log.Level.DEBUG, "ArmyHelicopter AI", "Unable to find deployment point for target: " + pTacticalAnalysis?.Target?.Handle);
			vDeployPosition = (Me.IsWanted ? Me.WantedSearchCenterPosition : Me.Position);
			if (World.GetSafePositionForPed(new Vector3(vDeployPosition.X, vDeployPosition.Y, vDeployPosition.ApproxTopZ()), out var vSafePosition, GetSafePositionFlags.NotInterior | GetSafePositionFlags.NotWater | GetSafePositionFlags.OnlyNetworkSpawn))
			{
				vDeployPosition = vSafePosition;
			}
			return vDeployPosition;
		}
		if (World.GetGroundHeight(vDeployPosition, out var fHeight, GetGroundHeightMode.ConsiderWaterAsGroundNoWaves))
		{
			vDeployPosition.Z = fHeight;
		}
		return vDeployPosition;
	}

	protected static EntityBone GetEntityBoneForVehicleSeat(Vehicle pVehicle, VehicleSeat eSeat)
	{
		EntityBone pBone = null;
		switch (eSeat)
		{
		case VehicleSeat.LeftRear:
			pBone = pVehicle.Bones["seat_dside_r"];
			break;
		case VehicleSeat.RightRear:
			pBone = pVehicle.Bones["seat_pside_r"];
			break;
		}
		return pBone;
	}

	protected static CrClipAsset GetExitSkydiveAnimationForSeat(VehicleSeat eSeat)
	{
		CrClipAsset rClipAnim = default(CrClipAsset);
		return eSeat switch
		{
			VehicleSeat.LeftRear => ExitSkydiveLeftSeatAnimation, 
			VehicleSeat.RightRear => ExitSkydiveRightSeatAnimation, 
			_ => rClipAnim, 
		};
	}

	protected static bool RequestSkydiveExitDictionary()
	{
		return StreamingController.Request(ExitSkydiveDictionary);
	}

	protected static bool IsSkydiveExitDictionaryLoaded()
	{
		return ExitSkydiveDictionary.IsLoaded;
	}

	private void RequestAllPedModels()
	{
		foreach (Model item in Spawned?.VInfo.ParatrooperPeds.Items.Select((PedSpawnInfo x) => x.Model).Distinct())
		{
			StreamingController.Request(item);
		}
	}

	private void RequestPedAssets()
	{
		RequestAllPedModels();
		RequestSkydiveExitDictionary();
		HelicopterAI.RequestEntrySeatDictionaries();
	}

	private Ped CreateParatrooper(PedSpawnInfo pInfo, VehicleSeat seat)
	{
		Ped pParatrooper = SpawnQueue.SpawnPedOnSeat(base.Vehicle, seat, pInfo);
		if (!pParatrooper.IsUsable())
		{
			return null;
		}
		pParatrooper.SetPopulationType(EntityPopulationType.RandomAmbient);
		pParatrooper.SetAsLawEnforcement();
		pParatrooper.TargetLossResponse = TargetLossResponse.SearchForTarget;
		pParatrooper.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
		pParatrooper.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
		pParatrooper.SetCombatAttribute(CombatAttributes.CanFightArmedPedsWhenNotArmed, activeSkill: true);
		pParatrooper.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
		pParatrooper.Weapons.Give(WeaponHash.Parachute, 1, equipNow: true, isAmmoLoaded: true);
		pParatrooper.SetParachuteTintIndex(Spawned.VInfo.ParachuteTintIndex);
		pParatrooper.SetConfigFlag(PedConfigFlagToggles.CreatedByDispatch, value: true);
		pParatrooper.SetConfigFlag(PedConfigFlagToggles.AdditionalRappellingPed, value: true);
		pParatrooper.SetConfigFlag(PedConfigFlagToggles.NeverLeavesGroup, pParatrooper.PedType == PedType.Swat);
		EntityMonitor.SpawnedPeds.Add(pParatrooper);
		Spawned?.Incident?.Cops.Add(pParatrooper);
		Vector3 vPosition = pParatrooper.Position;
		IEnumerable<Ped> enemyList = Spawned?.Incident?.Enemies.Where((Ped p) => p.IsHealthy()).OrderBy((Ped p) => p.Position.DistanceTo(vPosition)).Take(8);
		if (enemyList != null && enemyList.Any())
		{
			foreach (Ped pEnemy in enemyList)
			{
				pParatrooper.RegisterThreat(pEnemy);
			}
		}
		else
		{
			pParatrooper.RegisterThreat(Me.Ped);
			pParatrooper.GetTargetting()?.RemoveTarget(Me.Ped);
		}
		Spawned?.Options.ApplyAttributesForPed(pParatrooper, bAllowCombatTask: false);
		return pParatrooper;
	}

	private void TrySpawnParatrooperOnSeat(VehicleSeat seat)
	{
		Ped pParatrooper;
		if (base.Vehicle.IsSeatFree(seat))
		{
			if (SpawnedPedsCount >= Spawned.VInfo.ParatrooperAmount)
			{
				return;
			}
			if (Spawned.VInfo.ParatrooperPeds.Count == 0)
			{
				SpawnedPedsCount = Spawned.VInfo.ParatrooperAmount;
				Log.Write(true, Log.Level.ERROR, this, "There are no valid peds to be spawned as paratroopers!");
				return;
			}
			PedSpawnInfo pInfo = Spawned.VInfo.ParatrooperPeds.RandomElement();
			pParatrooper = CreateParatrooper(pInfo, seat);
		}
		else
		{
			pParatrooper = base.Vehicle.GetPedOnSeat(seat);
		}
		if (pParatrooper.IsHealthy() && !AI_Controller.AIEntities.ContainsKey(pParatrooper))
		{
			SpawnedPedsCount++;
			if (pParatrooper.PedType == PedType.Swat)
			{
				pParatrooper.LeaveGroup();
				SwatGroup.Add(pParatrooper);
			}
			Ped_AI_Controller.LaunchAI(pParatrooper, new ParatrooperAI(pParatrooper));
			if (SpawnedPedsCount < Spawned?.VInfo.ParatrooperAmount)
			{
				RequestPedAssets();
			}
			Spawned?.PassengersInfo.Remove(pParatrooper);
		}
	}

	private Ped GetCurrentTarget()
	{
		Ped pTarget = CurrentTarget;
		if (!pTarget.IsUsable())
		{
			pTarget = base.Driver.GetBestCombatTarget() ?? Me.Ped;
		}
		return pTarget;
	}

	private Vector3 GetTargetPosition(Ped pTarget)
	{
		if (pTarget == Me.Ped && Me.IsWanted)
		{
			CPedTargetting targetting = base.Driver.GetTargetting();
			if (targetting != null && targetting.AreTargetWhereaboutsKnown(pTarget))
			{
				return pTarget.Position;
			}
			return Me.WantedSearchCenterPosition;
		}
		return pTarget.Position;
	}

	private bool CanDeployPedsForTarget(Ped pTarget, bool bInChase)
	{
		if (pTarget.IsInContactWithWater())
		{
			return false;
		}
		if (!bInChase && pTarget.IsInVehicle())
		{
			return false;
		}
		Entity pTargetEntity = pTarget.CurrentVehicle ?? pTarget.GroundEntity ?? pTarget;
		if (pTargetEntity.Speed > MaxTargetSpeedForDeployment)
		{
			return false;
		}
		if (pTargetEntity.IsInAir)
		{
			return false;
		}
		return true;
	}

	private bool AreConditionsOptimalForDeployment(Ped pTarget, bool bInChase)
	{
		Vector3 vCurrentPosition = base.Vehicle.Position;
		Vector3 vTargetPosition = GetTargetPosition(pTarget);
		if (vCurrentPosition.Z - vTargetPosition.Z > MaxHeightDiffForDeployment)
		{
			return false;
		}
		if (vCurrentPosition.DistanceTo2D(vTargetPosition) > MinDistanceForDeployment)
		{
			return false;
		}
		if (!CanDeployPedsForTarget(pTarget, bInChase))
		{
			return false;
		}
		return true;
	}

	private bool IsOrientationGoodForDeployment(Ped pTarget)
	{
		Vector3 vTargetPosition = GetTargetPosition(pTarget);
		if (!Geometry.IsAnglePointLookingAtPoint(base.Vehicle.Position, vTargetPosition, base.Vehicle.Heading, 45f))
		{
			return false;
		}
		return true;
	}

	private bool IsHeightEnoughForDeployment(Ped pTarget, out bool result)
	{
		result = false;
		Vector3 vTargetPosition = GetTargetPosition(pTarget);
		if (base.Vehicle.Position.Z < vTargetPosition.Z + (float)MinHeightFromTarget)
		{
			return true;
		}
		if (base.Vehicle.HeightAboveGround < (float)MinHeightFromGround)
		{
			return true;
		}
		if (!ProbeBuildingCollision(pTarget, out result))
		{
			return false;
		}
		return true;
	}

	private bool ProbeBuildingCollision(Ped pTarget, out bool result)
	{
		result = false;
		if (Probe == null)
		{
			Vector3 position = base.Vehicle.Position;
			Vector3 vTargetPosition = GetTargetPosition(pTarget);
			WorldProbe.ProbeData rProbeData = WorldProbe.ProbeData.CreateCapsuleProbe(position, Vector3.Lerp(position, vTargetPosition, 0.25f), 20f);
			Probe = new WorldProbe(rProbeData);
			Probe.Submit();
		}
		if (Probe.GetResult(out var rProbeResult) == ShapeTestStatus.Ready)
		{
			result = !rProbeResult.DidHit;
			Probe.Dispose();
			Probe = null;
			return true;
		}
		return false;
	}

	protected override bool ShouldFleeFromCombat()
	{
		if (SpawnedPedsCount >= Spawned.VInfo.ParatrooperAmount)
		{
			LastFleeFromCombatReason = "All Paratroopers have been deployed";
			return true;
		}
		if (ThisAiData.RefuelTimeInterval >= 0 && Time.Current > RefuelTimer + ThisAiData.RefuelTimeInterval * 1000)
		{
			LastFleeFromCombatReason = "Refuel timer has expired";
			return true;
		}
		return base.ShouldFleeFromCombat();
	}

	protected override SSRVehicleAI.VehicleTask ChooseNextState()
	{
		return (SSRVehicleAI.VehicleTask)ChooseNextStateInternal();
	}

	private VehicleTask ChooseNextStateInternal()
	{
		switch (State)
		{
		case VehicleTask.Flee:
			return VehicleTask.Flee;
		case VehicleTask.Unalerted:
			return VehicleTask.Unalerted;
		default:
		{
			VehicleTask eNextState = (VehicleTask)base.ChooseNextState();
			if ((uint)(eNextState - 2) <= 1u || eNextState == VehicleTask.GoToStagingArea)
			{
				VehicleTask state = State;
				if ((uint)(state - 2) <= 1u || state == VehicleTask.GoToStagingArea)
				{
					return State;
				}
				if (CanDeployPedsForTarget(GetCurrentTarget(), bInChase: false))
				{
					return VehicleTask.GoToStagingArea;
				}
				return eNextState;
			}
			return eNextState;
		}
		}
	}

	private VehicleTask ChooseNextStateFromChase()
	{
		CPedTargetting pPedTargetting = base.Driver.GetTargetting();
		if (pPedTargetting == null)
		{
			return ChooseNextStateInternal();
		}
		CSingleTargetInfo pBestTargetInfo = pPedTargetting.BestTarget;
		Ped pBestTarget = pBestTargetInfo?.Entity as Ped;
		if (!pBestTarget.IsUsable())
		{
			return ChooseNextStateInternal();
		}
		VehicleTask state = State;
		if ((uint)(state - 6) > 1u && !pBestTargetInfo.AreWhereaboutsKnown())
		{
			return ChooseNextStateInternal();
		}
		float fTimeForInjuredTargetToBeValid = -1f;
		if (!pBestTarget.IsHealthy())
		{
			int iGameTime = Time.Current;
			fTimeForInjuredTargetToBeValid = (((double)TimeForInjuredTargetToBeValid < 0.0) ? ((float)iGameTime + base.Driver.GetCombatFloatAttribute(CombatFloatAttributes.TimeToInvalidateInjuredTarget) * 1000f + RandomNumber.GetFloat(-1500.0, 1500.0)) : TimeForInjuredTargetToBeValid);
			if ((float)iGameTime > fTimeForInjuredTargetToBeValid)
			{
				return ChooseNextStateInternal();
			}
		}
		TimeForInjuredTargetToBeValid = fTimeForInjuredTargetToBeValid;
		if (pBestTargetInfo.LosStatus == LosStatus.Clear)
		{
			ShoutTargetLocation(pBestTarget);
		}
		if (CurrentTarget != pBestTarget)
		{
			if (!CurrentTarget.IsUsable())
			{
				CurrentTarget = pBestTarget;
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
			else
			{
				Vector3 vCurrentPosition = base.Vehicle.Position;
				if (vCurrentPosition.DistanceTo(pBestTarget.Position) < vCurrentPosition.DistanceTo(CurrentTarget.Position))
				{
					CurrentTarget = pBestTarget;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
			}
		}
		return VehicleTask.Chase;
	}

	protected override void FrameUpdate()
	{
		base.FrameUpdate();
		if (!base.Driver.IsHealthy() || !base.Driver.IsInVehicle(base.Vehicle))
		{
			return;
		}
		VehicleTask state = State;
		if (state == VehicleTask.Chase || (uint)(state - 6) <= 1u || state == VehicleTask.Deploy)
		{
			CSingleTargetInfo pTargetInfo = base.Driver.GetTargetting()?.FindTarget(GetCurrentTarget());
			if (pTargetInfo != null)
			{
				pTargetInfo.IsBeingTargeted = true;
			}
		}
	}

	protected override FSM_Return ProcessPostFSM()
	{
		VehicleTask state = State;
		if (state == VehicleTask.Chase || (uint)(state - 6) <= 1u)
		{
			SSRVehicleAI.KeepAliveTargettingForPed(base.Driver);
		}
		return base.ProcessPostFSM();
	}

	protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		if (AI_Controller.AIEntities.ContainsKey(base.Driver))
		{
			return FSM_Return.Continue;
		}
		switch ((VehicleTask)iCurrentState)
		{
		case VehicleTask.Unalerted:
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
		case VehicleTask.AdjustHeight:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				AdjustHeight_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				AdjustHeight_OnUpdate();
				break;
			case FSM_Event.OnExit:
				AdjustHeight_OnExit();
				break;
			}
			break;
		case VehicleTask.AdjustOrientation:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				AdjustOrientation_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				AdjustOrientation_OnUpdate();
				break;
			case FSM_Event.OnExit:
				AdjustOrientation_OnExit();
				break;
			}
			break;
		case VehicleTask.Deploy:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Deploy_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Deploy_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Deploy_OnExit();
				break;
			}
			break;
		default:
			return base.ProcessFSM(iCurrentState, eStateEvent);
		}
		return FSM_Return.Continue;
	}

	private void GoToStagingArea_OnEnter()
	{
		DeployTimer = -1;
		CurrentTarget = GetCurrentTarget();
		LastSeenPositionWhenGoToStagingAreaStarted = Me.LastPositionSpottedByPolice;
		base.Vehicle.IsSirenActive = true;
		base.Vehicle.SetTurbulenceScalar(0.1f);
		Vector3 vCurrentPosition = base.Vehicle.Position;
		Vector3 vTargetPosition = GetTargetPosition(CurrentTarget);
		Vector3 vFuturePosition = Vector3.Lerp(vTargetPosition, vCurrentPosition, Math.Min(TargetArrivedDistance / vCurrentPosition.DistanceTo2D(vTargetPosition), 1f));
		base.Driver.Task.StartHeliMission(base.Vehicle, vFuturePosition, VehicleMissionType.GoTo, CruiseSpeed, -1f, MinHeightFromTarget, MinHeightFromGround);
		Log.Write(Debug, Log.Level.DEBUG, this, "Go to staging area");
	}

	private void GoToStagingArea_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextStateFromChase();
		if (State != eNextState)
		{
			State = eNextState;
			return;
		}
		Ped pTarget = GetCurrentTarget();
		if (base.Vehicle.Position.DistanceTo2D(GetTargetPosition(pTarget)) > MinDistanceForDeployment)
		{
			return;
		}
		int iGameTime = Time.Current;
		DeployTimer = ((DeployTimer < 0) ? iGameTime : DeployTimer);
		if (iGameTime <= DeployTimer + DeployTimeInterval)
		{
			return;
		}
		bool bIsHeightEnough;
		if (!AreConditionsOptimalForDeployment(pTarget, bInChase: false))
		{
			if (LastSeenPositionWhenGoToStagingAreaStarted != Me.LastPositionSpottedByPolice)
			{
				State = VehicleTask.Seek;
			}
			else
			{
				State = VehicleTask.Search;
			}
		}
		else if (LastSeenPositionWhenGoToStagingAreaStarted != Me.LastPositionSpottedByPolice)
		{
			FlagsFSM |= FSM_Flags.RestartCurrentState;
		}
		else if (!IsHeightEnoughForDeployment(pTarget, out bIsHeightEnough))
		{
			State = VehicleTask.AdjustOrientation;
		}
		else if (!bIsHeightEnough)
		{
			State = VehicleTask.AdjustHeight;
		}
		else if (!IsOrientationGoodForDeployment(pTarget))
		{
			State = VehicleTask.AdjustOrientation;
		}
		else
		{
			State = VehicleTask.Deploy;
		}
	}

	private void GoToStagingArea_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
	}

	private void Chase_OnEnter()
	{
		DeployTimer = -1;
		CurrentTarget = GetCurrentTarget();
		base.Vehicle.IsSirenActive = true;
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, CurrentTarget, VehicleMissionType.Attack, CruiseSpeed, TargetArrivedDistance, MinHeightFromTarget, MinHeightFromGround);
		Log.Write(Debug, Log.Level.DEBUG, this, "Chase");
	}

	private void Chase_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextStateFromChase();
		if (State != eNextState)
		{
			State = eNextState;
			return;
		}
		Ped pTarget = GetCurrentTarget();
		if (!AreConditionsOptimalForDeployment(pTarget, bInChase: true))
		{
			DeployTimer = -1;
			return;
		}
		int iGameTime = Time.Current;
		DeployTimer = ((DeployTimer < 0) ? iGameTime : DeployTimer);
		if (iGameTime > DeployTimer + DeployTimeInterval)
		{
			if (!IsHeightEnoughForDeployment(pTarget, out var bIsHeightEnough))
			{
				State = VehicleTask.AdjustOrientation;
			}
			else if (!bIsHeightEnough)
			{
				State = VehicleTask.AdjustHeight;
			}
			else if (!IsOrientationGoodForDeployment(pTarget))
			{
				State = VehicleTask.AdjustOrientation;
			}
			else
			{
				State = VehicleTask.Deploy;
			}
		}
	}

	private void Chase_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
		base.Driver.BlockPermanentEvents = false;
	}

	private void AdjustHeight_OnEnter()
	{
		CurrentTarget = GetCurrentTarget();
		Vector3 vCurrentPosition = base.Vehicle.Position;
		Vector3 targetPosition = GetTargetPosition(CurrentTarget);
		Vector3 vFuturePosition = new Vector3(vCurrentPosition.X, vCurrentPosition.Y, 2500f);
		float fFutureOrientation = (targetPosition - vCurrentPosition).Normalized.ToHeading();
		base.Vehicle.IsSirenActive = true;
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, vFuturePosition, VehicleMissionType.GoTo, CruiseSpeed, TargetArrivedDistance, MinHeightFromTarget, MinHeightFromGround, fFutureOrientation, -1f, HeliMissionFlags.DontDoAvoidance);
		CreateVehicleCombatSubtaskForTarget(base.Driver, CurrentTarget);
		Log.Write(Debug, Log.Level.DEBUG, this, "Adjusting height");
	}

	private void AdjustHeight_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextStateFromChase();
		if (eNextState != VehicleTask.Chase && eNextState != VehicleTask.GoToStagingArea)
		{
			State = eNextState;
			return;
		}
		Ped pTarget = GetCurrentTarget();
		if (IsHeightEnoughForDeployment(pTarget, out var bIsHeightEnough) && bIsHeightEnough)
		{
			if (!IsOrientationGoodForDeployment(pTarget))
			{
				State = VehicleTask.AdjustOrientation;
			}
			else
			{
				State = VehicleTask.Deploy;
			}
		}
	}

	private void AdjustHeight_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
		base.Driver.BlockPermanentEvents = false;
	}

	private void AdjustOrientation_OnEnter()
	{
		CurrentTarget = GetCurrentTarget();
		Vector3 vCurrentPosition = base.Vehicle.Position;
		float fFutureOrientation = (GetTargetPosition(CurrentTarget) - vCurrentPosition).Normalized.ToHeading();
		base.Vehicle.IsSirenActive = true;
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, vCurrentPosition, VehicleMissionType.GoTo, CruiseSpeed, TargetArrivedDistance, MinHeightFromTarget, MinHeightFromGround, fFutureOrientation, -1f, HeliMissionFlags.DontDoAvoidance);
		CreateVehicleCombatSubtaskForTarget(base.Driver, CurrentTarget);
		Log.Write(Debug, Log.Level.DEBUG, this, "Adjusting orientation");
	}

	private void AdjustOrientation_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextStateFromChase();
		if (eNextState != VehicleTask.Chase && eNextState != VehicleTask.GoToStagingArea)
		{
			State = eNextState;
			return;
		}
		Ped pTarget = GetCurrentTarget();
		if (IsHeightEnoughForDeployment(pTarget, out var bIsHeightEnough))
		{
			if (!bIsHeightEnough)
			{
				State = VehicleTask.AdjustHeight;
			}
			else if (IsOrientationGoodForDeployment(pTarget))
			{
				State = VehicleTask.Deploy;
			}
			else if (base.GameTimeInStateFSM >= 2000)
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
		}
	}

	private void AdjustOrientation_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
		base.Driver.BlockPermanentEvents = false;
	}

	private void Deploy_OnEnter()
	{
		FleeTimer = -1;
		CurrentTarget = GetCurrentTarget();
		Probe?.Dispose();
		Probe = null;
		Vector3 vCurrentPosition = base.Vehicle.Position;
		float fFutureOrientation = (GetTargetPosition(CurrentTarget) - vCurrentPosition).Normalized.ToHeading();
		base.Vehicle.IsSirenActive = true;
		base.Vehicle.SetTurbulenceScalar(0.1f);
		base.Driver.BlockPermanentEvents = true;
		base.Driver.Task.StartHeliMission(base.Vehicle, vCurrentPosition, VehicleMissionType.GoTo, CruiseSpeed, TargetArrivedDistance, MinHeightFromTarget, MinHeightFromGround, fFutureOrientation, -1f, HeliMissionFlags.DontDoAvoidance);
		CreateVehicleCombatSubtaskForTarget(base.Driver, CurrentTarget);
		RequestPedAssets();
		Spawned.CanBeDeletedFast = false;
		Log.Write(Debug, Log.Level.DEBUG, this, "Deployment started");
	}

	private void Deploy_OnUpdate()
	{
		if (SpawnedPedsCount < Spawned.VInfo.ParatrooperAmount || HelicopterAI.DoesHeliHaveAlivePassengers(base.Vehicle))
		{
			FleeTimer = -1;
			TrySpawnParatrooperOnSeat(VehicleSeat.LeftRear);
			TrySpawnParatrooperOnSeat(VehicleSeat.RightRear);
			return;
		}
		int iGameTime = Time.Current;
		FleeTimer = ((FleeTimer < 0) ? iGameTime : FleeTimer);
		if (iGameTime > FleeTimer + FleeTimeInterval)
		{
			if (SwatGroup.Count > 0)
			{
				CreateSwatGroup(SwatGroup);
			}
			State = VehicleTask.Flee;
			LastFleeFromCombatReason = "Deployment complete";
		}
	}

	private void Deploy_OnExit()
	{
		base.Vehicle.SetTurbulenceScalar(1f);
		base.Driver.BlockPermanentEvents = false;
	}
}
