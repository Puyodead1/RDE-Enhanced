using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class K9_AI : PedAI
{
	private enum Task
	{
		Start = -1,
		IdleInVehicle,
		TauntInVehicle,
		GoToVehicleEntryPoint,
		WaitToExitVehicle,
		ExitVehicle,
		EnterVehicle,
		FollowTarget,
		TurnToTarget,
		TauntOnFoot,
		CombatTarget,
		SearchArea,
		SearchLastSeenPosition,
		SearchAnimation,
		WanderOnFoot
	}

	private enum VehicleAnim
	{
		StandardCar,
		LowCar,
		SUV,
		Van
	}

	private static readonly Dictionary<VehicleAnim, CrClipDictionary> VehicleDictionarySets = new Dictionary<VehicleAnim, CrClipDictionary>
	{
		{
			VehicleAnim.Van,
			new CrClipDictionary("creatures@rottweiler@in_vehicle@van")
		},
		{
			VehicleAnim.LowCar,
			new CrClipDictionary("creatures@rottweiler@in_vehicle@low_car")
		},
		{
			VehicleAnim.SUV,
			new CrClipDictionary("creatures@rottweiler@in_vehicle@4x4")
		},
		{
			VehicleAnim.StandardCar,
			new CrClipDictionary("creatures@rottweiler@in_vehicle@std_car")
		}
	};

	private static readonly List<uint> BannedVehicleLayouts = new List<uint>
	{
		StringHash.AtStringHash("layout_van"),
		StringHash.AtStringHash("layout_van_boxville"),
		StringHash.AtStringHash("layout_van_trash"),
		StringHash.AtStringHash("layout_van_police"),
		StringHash.AtStringHash("layout_van_bodhi"),
		StringHash.AtStringHash("layout_van_mule")
	};

	private static readonly Dictionary<uint, CrClipDictionary> CustomVehicleLayouts = new Dictionary<uint, CrClipDictionary>
	{
		{
			StringHash.AtStringHash("layout_van_caddy"),
			VehicleDictionarySets[VehicleAnim.Van]
		},
		{
			StringHash.AtStringHash("layout_van_journey"),
			VehicleDictionarySets[VehicleAnim.Van]
		},
		{
			StringHash.AtStringHash("layout_van_roosevelt"),
			VehicleDictionarySets[VehicleAnim.Van]
		},
		{
			StringHash.AtStringHash("layout_4x4_dubsta"),
			VehicleDictionarySets[VehicleAnim.Van]
		},
		{
			StringHash.AtStringHash("layout_low"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_cheetah"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_restricted"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_infernus"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_dune"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_turismor"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_sentinel2"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_furore"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_osiris"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_low_blade"),
			VehicleDictionarySets[VehicleAnim.LowCar]
		},
		{
			StringHash.AtStringHash("layout_4x4"),
			VehicleDictionarySets[VehicleAnim.SUV]
		},
		{
			StringHash.AtStringHash("layout_bison"),
			VehicleDictionarySets[VehicleAnim.SUV]
		},
		{
			StringHash.AtStringHash("layout_ranger"),
			VehicleDictionarySets[VehicleAnim.SUV]
		},
		{
			StringHash.AtStringHash("layout_ranger_swat"),
			VehicleDictionarySets[VehicleAnim.SUV]
		},
		{
			StringHash.AtStringHash("layout_std_highwindow"),
			VehicleDictionarySets[VehicleAnim.SUV]
		}
	};

	private static readonly CrClipDictionary TauntDictionary = new CrClipDictionary("creatures@rottweiler@melee@streamed_taunts@");

	private static readonly CrClipDictionary SearchDictionary = new CrClipDictionary("missfra0_chop_find");

	private static readonly CrClipAsset TauntAnimation = new CrClipAsset(TauntDictionary, "taunt_01");

	private static readonly CrClipAsset SearchAnimation = new CrClipAsset(SearchDictionary, "FRA0_IG_14_CHOP_SNIFF_FWDS");

	private static readonly CTargetScoringFunction PoliceDogScoringFn = CalculateTargetScore;

	private static CTargetScoringFunction DefaultScoringFn;

	private const float DespawnDistance = 200f;

	private const float MaxDespawnDistance = 400f;

	private const float TauntRange = 6f;

	private const float TauntRangeVehicle = 10f;

	private const float MaxSearchRadius = 200f;

	private const float MaxSearchDistance = 50f;

	private const float MinSearchDistance = 10f;

	private const int MinTimeBetweenTauntsInVehicle = 8;

	private const int MaxTimeBetweenTauntsInVehicle = 16;

	private const int SearchFromVehicleTimeThresold = 8;

	private const int MinSniffingTime = 2;

	private const int MaxSniffingTime = 6;

	private const bool DisableRagdollWhenShot = true;

	private FwSyncedScene Scene;

	private bool LongAnimationFlag;

	private bool ArrestTaskInProgress;

	private bool IsConsideredWithOrderAssigned;

	private bool ArrivedAtDispatchLocation;

	private int OpenDoorAttemptTime;

	private int TimeCanTauntInVehicle;

	private int TimeCanLeaveVehicleForSearch;

	private int TimeCanPerformNextSearch;

	private int TimeSinceLastGoodRouteWasFound;

	private int TimeCanShoutTargetLocation;

	private int TimeLastArrestStateUpdate;

	private int TicksSearchRestartForBadRoute;

	private readonly Ped Owner;

	private Ped Target;

	private Vehicle Vehicle;

	private VehicleDoor Door;

	private VehicleSeat Seat = VehicleSeat.RightRear;

	private CrClipDictionary? VehicleDictionary;

	private Vector3 LastPositionSeenByPolice;

	private readonly int Layout;

	private readonly CrClipDictionary? LayoutDictionary;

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

	protected override string Name => "K-9";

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

	protected override int TimeBetweenAIUpdates => 0;

	private int IntervalBetweenShoutsForThreatLocation => (int)(3000f * RandomNumber.GetFloat(0.8999999761581421, 1.100000023841858));

	private K9_AI(Ped dog, Ped owner)
		: base(dog)
	{
		Owner = owner;
	}

	private K9_AI(Ped dog, Ped owner, Vehicle vehicle, CrClipDictionary? vehicleDict)
		: this(dog, owner)
	{
		Layout = vehicle.GetLayout();
		LayoutDictionary = vehicleDict;
	}

	public static void SetDogAttributes(Ped dog)
	{
		if (dog.RelationshipGroup != RelationshipGroupHash.Cop)
		{
			dog.SetAs(PedType.Cop, bResetDecisionMaker: false, bResetRelationshipGroup: true);
		}
		dog.SetupPedType(PedType.Animal);
		dog.CanBeDraggedOutOfVehicle = false;
		dog.CanFlyThroughWindscreen = false;
		dog.TargetLossResponse = TargetLossResponse.SearchForTarget;
		dog.SetConfigFlag(PedConfigFlagToggles.CanAttackNonWantedPlayerAsLaw, value: false);
		dog.SetConfigFlag(PedConfigFlagToggles.DontAttackPlayerWithoutWantedLevel, value: true);
		dog.SetConfigFlag(PedConfigFlagToggles.DontShoutTargetPosition, value: false);
		dog.SetConfigFlag(PedConfigFlagToggles.DontLeaveCombatIfTargetPlayerIsAttackedByPolice, value: true);
		dog.SetConfigFlag(PedConfigFlagToggles.NotAllowedToJackAnyPlayers, value: true);
		dog.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
		dog.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
		dog.SetCombatAttribute(CombatAttributes.CanLeaveVehicle, activeSkill: false);
		dog.SetCombatAttribute(CombatAttributes.CanCommandeerVehicles, activeSkill: false);
		dog.SetCombatAttribute(CombatAttributes.CanDoDrivebys, activeSkill: false);
		dog.SetCombatAttribute(CombatAttributes.CanTauntInVehicle, activeSkill: false);
		dog.SetCombatAttribute(CombatAttributes.CanFightArmedPedsWhenNotArmed, activeSkill: true);
		dog.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
		dog.SetCombatAttribute(CombatAttributes.DisableAllRandomsFlee, activeSkill: true);
		dog.SetCombatAttribute(CombatAttributes.PreferKnownTargetsWhenCombatClosestTarget, activeSkill: true);
		dog.SetRagdollBlockingFlags();
		dog.SetDecisionMaker(DecisionMakerTypeHash.Dog);
		dog.SetDecisionMaker(StringHash.AtStringHash("POLICE_DOG"));
		CPedIntelligence dogIntelligence = dog.GetIntelligence();
		if (dogIntelligence != null)
		{
			DefaultScoringFn = DefaultScoringFn ?? dogIntelligence.DefaultTargettingScoringFn;
			if (DefaultScoringFn != null)
			{
				dogIntelligence.DefaultTargettingScoringFn = PoliceDogScoringFn;
			}
		}
	}

	public static void SetDogInsideVehicle(Ped dog, Vehicle vehicle, VehicleSeat seat, CrClipDictionary? crVehicleDict = null)
	{
		if (crVehicleDict.HasValue && crVehicleDict.GetValueOrDefault().Exists)
		{
			CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict.Value, "sit");
			if (StreamingController.RequestNowAsync(crVehicleDict.Value, 1000))
			{
				dog.BlockPermanentEvents = true;
				dog.SetAllowVehiclesOverride(bAllowVehicleUse: true);
				dog.SetCombatAttribute(CombatAttributes.CanUseVehicles, activeSkill: true);
				dog.SetPopulationType(EntityPopulationType.RandomAmbient);
				dog.SetIntoVehicle(vehicle, seat);
				dog.Task.PlayAnimation(crVehicleAnim, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.Loop | AnimationFlags.NotInterruptable, 0f);
				dog.ForceAIAndAnimationUpdate();
			}
		}
	}

	public static void RegisterDog(Ped dog, Ped owner, Vehicle vehicle, VehicleSeat seat, CrClipDictionary? vehicleDict = null)
	{
		SetDogInsideVehicle(dog, vehicle, seat, vehicleDict);
		Ped_AI_Controller.LaunchAI(dog, new K9_AI(dog, owner, vehicle, vehicleDict));
		Log.Write(print: true, Log.Level.INFO, "K-9 AI", $"Registered dog [{dog.Handle}] with owner [{owner.Handle}]");
	}

	public static void RegisterAmbientDog(Ped dog)
	{
		if (!dog.IsHealthy() || !dog.PopulationType.IsRandom() || (!dog.IsInVehicle() && !dog.GetConfigFlag(PedConfigFlagToggles.SpawnedAtScenario)))
		{
			return;
		}
		Ped owner = null;
		if (dog.IsInVehicle())
		{
			Vehicle vehicle = dog.CurrentVehicle;
			if (vehicle.IsUsable())
			{
				owner = vehicle.GetPedOnSeat(VehicleSeat.Driver);
			}
			CrClipDictionary? dict = (from item in Storage.VehicleInfoDictionary
				where item.Value.Model == vehicle.Model && (item.Value.K9Animation?.Exists ?? false)
				select item.Value.K9Animation).FirstOrDefault();
			VehicleSeat seat = dog.SeatIndex;
			SetDogAttributes(dog);
			SetDogInsideVehicle(dog, vehicle, seat, dict);
			Ped_AI_Controller.LaunchAI(dog, new K9_AI(dog, owner, vehicle, dict));
		}
		else
		{
			SetDogAttributes(dog);
			Vector3 dogPosition = dog.Position;
			owner = (from p in World.GetAllPeds()
				where !p.IsInjured && p.IsLawEnforcement() && p.GetConfigFlag(PedConfigFlagToggles.SpawnedAtScenario)
				select p).GetClosestTo(dogPosition);
			dog.BlockPermanentEvents = false;
			dog.SetAllowVehiclesOverride(bAllowVehicleUse: false);
			dog.ShouldPlayNormalScenarioExit();
			dog.SetCombatAttribute(CombatAttributes.CanUseVehicles, activeSkill: false);
			Ped_AI_Controller.LaunchAI(dog, new K9_AI(dog, owner));
		}
		Log.Write(print: true, Log.Level.INFO, "K-9 AI", $"Registered ambient dog [{dog.Handle}]" + ((owner != null) ? $" with owner [{owner.Handle}]" : ""));
	}

	private static float CalculateTargetScore(IntPtr pTargettingPed, IntPtr pTargetEntity)
	{
		float fScore = DefaultScoringFn(pTargettingPed, pTargetEntity);
		if (fScore == 0f)
		{
			return 0f;
		}
		if (!(Memory.GetEntityFromAddress(pTargetEntity) is Ped pTarget) || !pTarget.IsInVehicle())
		{
			return fScore;
		}
		CPedTargetting pPedTargetting = (Memory.GetEntityFromAddress(pTargettingPed) as Ped)?.GetTargetting();
		if (pPedTargetting?.TargetCount > 1)
		{
			foreach (CSingleTargetInfo target in pPedTargetting.GetTargetList())
			{
				Ped pPed = target.Entity as Ped;
				if (!(pTarget == pPed) && ((object)pPed == null || !pPed.IsInVehicle()))
				{
					return 0f;
				}
			}
		}
		return fScore;
	}

	private static bool IsVehicleLayoutAllowed(Vehicle vehicle)
	{
		return !BannedVehicleLayouts.Contains((uint)vehicle.GetLayout());
	}

	private static bool IsSeatValidForAnimation(VehicleSeat seat)
	{
		if ((uint)(seat - -1) <= 3u)
		{
			return true;
		}
		return false;
	}

	private static bool IsVehicleUsable(Vehicle pVehicle, bool bRequiresDriver, bool bIgnoreCheck = false)
	{
		if (!pVehicle.IsAlive())
		{
			return false;
		}
		if (!pVehicle.IsInDriveableState())
		{
			return false;
		}
		if (bIgnoreCheck)
		{
			return true;
		}
		if (!IsVehicleValid(pVehicle, bRequiresDriver))
		{
			return false;
		}
		return true;
	}

	private static bool IsVehicleValid(Vehicle pVehicle, bool bDriverRequired)
	{
		if (Me.LastVehicle == pVehicle)
		{
			return false;
		}
		Ped pDriver = pVehicle.Driver;
		if (!pDriver.IsHealthy())
		{
			if (bDriverRequired)
			{
				return false;
			}
			return true;
		}
		if (!pDriver.IsLawEnforcement())
		{
			return false;
		}
		return true;
	}

	private bool ShouldWarpIntoVehicleIfPossibile(Ped dog, Vehicle vehicle)
	{
		if (!vehicle.Driver.IsHealthy())
		{
			return false;
		}
		if (Target != Me.Ped)
		{
			return false;
		}
		if (!Me.IsWanted)
		{
			return false;
		}
		Vector3 vPlayerPosition = Me.Position;
		if (dog.Position.DistanceTo(vPlayerPosition) < 15f)
		{
			return false;
		}
		if (dog.GetConfigFlag(PedConfigFlagToggles.VisibleOnScreen))
		{
			return false;
		}
		if (vehicle.IsOnScreen)
		{
			return false;
		}
		return true;
	}

	private static bool DoesUseLongerEntryAnimation(CrClipDictionary anim)
	{
		if (!(anim == VehicleDictionarySets[VehicleAnim.Van]))
		{
			return anim == VehicleDictionarySets[VehicleAnim.SUV];
		}
		return true;
	}

	private static VehicleDoor GetDoorFromSeat(Vehicle veh, VehicleSeat seat)
	{
		return seat switch
		{
			VehicleSeat.LeftRear => veh.Doors[VehicleDoorIndex.BackLeftDoor], 
			VehicleSeat.RightRear => veh.Doors[VehicleDoorIndex.BackRightDoor], 
			VehicleSeat.Passenger => veh.Doors[VehicleDoorIndex.FrontRightDoor], 
			VehicleSeat.Driver => veh.Doors[VehicleDoorIndex.FrontLeftDoor], 
			_ => null, 
		};
	}

	private static EntityBone GetBoneFromSeat(Vehicle veh, VehicleSeat seat)
	{
		return seat switch
		{
			VehicleSeat.LeftRear => veh.Bones["seat_dside_r"], 
			VehicleSeat.RightRear => veh.Bones["seat_pside_r"], 
			VehicleSeat.Passenger => veh.Bones["seat_pside_f"], 
			VehicleSeat.Driver => veh.Bones["seat_dside_f"], 
			_ => null, 
		};
	}

	private static Vector3 RandomSafeCoordForPed(Vector3 vCenter, float fRadius, GetSafePositionFlags eFlags, int iMaxTries = 5)
	{
		int iNumTry = 0;
		Vector3 vPosition;
		while (!World.GetSafePositionForPed(Geometry.RandomPointInsideCircle(vCenter, fRadius), out vPosition, eFlags))
		{
			if (iNumTry >= iMaxTries)
			{
				return Vector3.Zero;
			}
			iNumTry++;
		}
		return vPosition;
	}

	private CrClipDictionary GetVehicleDictionary(Vehicle vehicle)
	{
		uint layoutHash = (uint)vehicle.GetLayout();
		if (Layout == layoutHash)
		{
			ref readonly CrClipDictionary? layoutDictionary = ref LayoutDictionary;
			if (layoutDictionary.HasValue && layoutDictionary.GetValueOrDefault().Exists)
			{
				return LayoutDictionary.Value;
			}
		}
		CrClipDictionary dict = VehicleDictionarySets[VehicleAnim.StandardCar];
		if (CustomVehicleLayouts.ContainsKey(layoutHash))
		{
			dict = CustomVehicleLayouts[layoutHash];
		}
		return dict;
	}

	private void DeleteDebugBlips()
	{
	}

	private void DeleteSearchBlip()
	{
	}

	private void DeleteOriginBlip()
	{
	}

	private void ClearDictionary()
	{
		if (VehicleDictionary.HasValue)
		{
			StreamingController.RemoveResource(VehicleDictionary);
			VehicleDictionary = null;
		}
	}

	private void ClearVehicle()
	{
		Vehicle = null;
	}

	private void ClearDoor()
	{
		OpenDoorAttemptTime = 0;
		Door?.Open(loose: true);
		Door = null;
	}

	private void ClearAssets()
	{
		ClearDictionary();
		ClearVehicle();
		ClearDoor();
	}

	private void ProcessRemoval()
	{
		if (base.Ped.IsUsable())
		{
			if (base.Ped.IsInVehicle())
			{
				base.Ped.RemoveEntity();
			}
			else
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
			}
		}
		ClearAssets();
		DeleteDebugBlips();
		StreamingController.RemoveResource(SearchDictionary);
		StreamingController.RemoveResource(TauntDictionary);
	}

	private void ProcessPoptype()
	{
		if (base.Ped.IsInVehicle())
		{
			base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
		}
		else
		{
			if (base.Ped.PopulationType == EntityPopulationType.RandomScenario)
			{
				return;
			}
			if (!Me.IsPlaying || Me.HasFailedMission)
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
				return;
			}
			Task state = State;
			if (state == Task.GoToVehicleEntryPoint || (uint)(state - 4) <= 1u)
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomPermanent);
				return;
			}
			float fDistanceFromPlayer = base.Ped.Position.DistanceTo(Me.Position);
			if (fDistanceFromPlayer >= 400f)
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
			}
			else if (fDistanceFromPlayer >= 200f && !Owner.IsHealthy())
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
			}
			else if (IsConsideredWithOrderAssigned || Target.IsUsable())
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomPermanent);
			}
			else
			{
				base.Ped.SetPopulationType(EntityPopulationType.RandomAmbient);
			}
		}
	}

	private void ShoutTargetLocation(Ped target)
	{
		int iGameTime = Time.Current;
		if (iGameTime > TimeCanShoutTargetLocation)
		{
			base.Ped.ShoutTargetLocation(target, 50f, RelationshipGroupHash.Cop);
			TimeCanShoutTargetLocation = iGameTime + IntervalBetweenShoutsForThreatLocation;
		}
	}

	private void ForceDogOutsideVehicle()
	{
		base.Ped.SetAllowVehiclesOverride(bAllowVehicleUse: false);
		base.Ped.SetCombatAttribute(CombatAttributes.CanUseVehicles, activeSkill: false);
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
		base.Ped.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
		ClearDoor();
		Scene = null;
		Vehicle = null;
	}

	private void ForceDogInsideVehicle(Vehicle vehicle, VehicleSeat seat)
	{
		base.Ped.SetAllowVehiclesOverride(bAllowVehicleUse: true);
		base.Ped.SetCombatAttribute(CombatAttributes.CanUseVehicles, activeSkill: true);
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
		base.Ped.Task.EnterVehicle(vehicle, seat, -1, 1f, EnterVehicleFlags.WarpIn);
		vehicle.CanPretendOccupants = false;
		Door = Door ?? GetDoorFromSeat(vehicle, seat);
		Door?.Close();
		Door = null;
		Scene = null;
		Vehicle = null;
	}

	private bool ShouldLeaveVehicle(Vehicle pVehicle, Ped pTarget)
	{
		if (State == Task.Start)
		{
			return false;
		}
		if (!pVehicle.IsAlive())
		{
			return true;
		}
		Ped pDriver = pVehicle.Driver;
		if (!pDriver.IsHealthy())
		{
			if (!pVehicle.IsInDriveableState())
			{
				return true;
			}
			if (pVehicle.Speed >= 2f)
			{
				return false;
			}
			if (!Owner.IsHealthy())
			{
				return true;
			}
			Vehicle pOwnerVehicle = Owner.LastVehicle ?? Owner.VehicleTryingToEnter;
			if (pVehicle != pOwnerVehicle)
			{
				return true;
			}
			CPedTargetting targetting = base.Ped.GetTargetting();
			if (targetting != null && targetting.AreTargetWhereaboutsKnown(Target))
			{
				if (!pTarget.IsInVehicle())
				{
					return true;
				}
				return false;
			}
			if (CanSearchForPlayer() && Time.Current > TimeCanLeaveVehicleForSearch + 8000)
			{
				return true;
			}
			return false;
		}
		if (pVehicle.Speed >= 2f)
		{
			return false;
		}
		if (!pDriver.IsLawEnforcement())
		{
			return true;
		}
		return false;
	}

	private bool ShouldTauntInVehicle(Ped pTarget)
	{
		if (State != Task.IdleInVehicle)
		{
			return false;
		}
		if (!pTarget.IsUsable())
		{
			return false;
		}
		if (Time.Current < TimeCanTauntInVehicle)
		{
			return false;
		}
		if (base.Ped.Position.DistanceTo(pTarget.Position) > 20f)
		{
			return false;
		}
		CPedTargetting targetting = base.Ped.GetTargetting();
		if (targetting == null || !targetting.AreTargetWhereaboutsKnown(pTarget))
		{
			return false;
		}
		return true;
	}

	private bool ShouldTauntAfterSearch()
	{
		if (base.Ped.Position.DistanceTo(Me.Position) > 10f)
		{
			return false;
		}
		if (Me.Wanted.EverybodyBackOff)
		{
			return false;
		}
		if (!TauntDictionary.IsLoaded)
		{
			return false;
		}
		return true;
	}

	private bool ShouldTauntOnFoot(Ped pTarget)
	{
		if (pTarget.Speed > 5f)
		{
			return false;
		}
		float fMaxDistanceForTaunt = (pTarget.IsInVehicle() ? 10f : 6f);
		fMaxDistanceForTaunt += ((State == Task.TauntOnFoot) ? 7f : 0f);
		if (base.Ped.Position.DistanceTo(pTarget.Position) > fMaxDistanceForTaunt)
		{
			return false;
		}
		if (!TauntDictionary.IsLoaded)
		{
			return false;
		}
		return true;
	}

	private bool ShouldTurnToTarget(Ped pTarget)
	{
		if (base.Ped.IsFacingPed(pTarget, (State == Task.TurnToTarget) ? 2f : 45f))
		{
			return false;
		}
		return true;
	}

	private bool ShouldRestartStateOnTargetSwitch(Ped pNewTarget)
	{
		if (!pNewTarget.IsUsable())
		{
			return false;
		}
		Task state = State;
		if ((uint)(state - 6) <= 2u)
		{
			return true;
		}
		return false;
	}

	private bool CanSearchForPlayer()
	{
		if (!Me.IsWanted)
		{
			return false;
		}
		if (!Me.IsPlaying)
		{
			return false;
		}
		return IsConsideredWithOrderAssigned;
	}

	private Task ChooseNextState()
	{
		if (base.Ped.IsInVehicle())
		{
			return ChooseStateInVehicle();
		}
		return ChooseNextStateOnFoot();
	}

	private Task ChooseNextStateOnFoot()
	{
		if (CanSearchForPlayer())
		{
			CPedTargetting targetting = base.Ped.GetTargetting();
			if (targetting == null || !targetting.AreTargetWhereaboutsKnown(Target))
			{
				return ChooseSearchState();
			}
		}
		if (!Target.IsUsable())
		{
			return ChooseUnalertedState();
		}
		if (Target.IsInVehicle())
		{
			if (FindSuitableVehicleAndSeat(out var vehicle, out var seat))
			{
				if (Vehicle != vehicle || Seat != seat)
				{
					Seat = seat;
					Vehicle = vehicle;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				return Task.GoToVehicleEntryPoint;
			}
			return ChooseChaseState();
		}
		if (Target == Me.Ped && ArrestTaskInProgress)
		{
			return ChooseChaseState();
		}
		return Task.CombatTarget;
	}

	private Task ChooseSearchState()
	{
		switch (State)
		{
		case Task.GoToVehicleEntryPoint:
		{
			if (Time.Current <= TimeCanLeaveVehicleForSearch + 8000 && FindSuitableVehicleAndSeat(out var vehicle, out var seat))
			{
				if (Vehicle != vehicle || Seat != seat)
				{
					Seat = seat;
					Vehicle = vehicle;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				return Task.GoToVehicleEntryPoint;
			}
			break;
		}
		case Task.TurnToTarget:
			if (!ShouldTurnToTarget(Me.Ped))
			{
				return Task.TauntOnFoot;
			}
			return Task.TurnToTarget;
		case Task.TauntOnFoot:
			if (base.GameTimeInStateFSM > TimeCanPerformNextSearch)
			{
				return Task.SearchArea;
			}
			return Task.TauntOnFoot;
		case Task.SearchArea:
		case Task.SearchLastSeenPosition:
		case Task.SearchAnimation:
			return State;
		}
		if (!ArrivedAtDispatchLocation && Owner.IsHealthy() && Owner.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: var policeDispatchOrder } && policeDispatchOrder - 8 <= CPoliceOrder.OrderType.PO_ARREST_GOTO_DISPATCH_LOCATION_AS_DRIVER)
		{
			return Task.SearchArea;
		}
		return Task.SearchLastSeenPosition;
	}

	private Task ChooseUnalertedState()
	{
		if (FindSuitableVehicleAndSeat(out var vehicle, out var seat))
		{
			if (Vehicle != vehicle || Seat != seat)
			{
				Seat = seat;
				Vehicle = vehicle;
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
			return Task.GoToVehicleEntryPoint;
		}
		return Task.WanderOnFoot;
	}

	private Task ChooseChaseState()
	{
		if (ShouldTauntOnFoot(Target))
		{
			if (!ShouldTurnToTarget(Target))
			{
				return Task.TauntOnFoot;
			}
			return Task.TurnToTarget;
		}
		return Task.FollowTarget;
	}

	private Task ChooseStateInVehicle()
	{
		Vehicle pVehicle = base.Ped.CurrentVehicle;
		if (ShouldLeaveVehicle(pVehicle, Target))
		{
			return Task.WaitToExitVehicle;
		}
		if (ShouldTauntInVehicle(Target))
		{
			return Task.TauntInVehicle;
		}
		return Task.IdleInVehicle;
	}

	private VehicleSeat ChooseSuitableSeat(Vehicle vehicle)
	{
		if (vehicle.IsSeatFree(VehicleSeat.RightRear))
		{
			return VehicleSeat.RightRear;
		}
		if (vehicle.IsSeatFree(VehicleSeat.Passenger))
		{
			return VehicleSeat.Passenger;
		}
		if (vehicle.IsSeatFree(VehicleSeat.LeftRear))
		{
			return VehicleSeat.LeftRear;
		}
		return VehicleSeat.None;
	}

	private Vehicle ChooseSuitableVehicle()
	{
		if (!Owner.IsHealthy())
		{
			return null;
		}
		Vehicle pVehicle = Owner.LastVehicle;
		bool bUsingVehicleTryingToEnter = false;
		if (pVehicle == null && !Owner.GetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack))
		{
			pVehicle = Owner.VehicleTryingToEnter;
			bUsingVehicleTryingToEnter = true;
		}
		if (!IsVehicleUsable(pVehicle, bRequiresDriver: false, bUsingVehicleTryingToEnter))
		{
			return null;
		}
		if (State == Task.GoToVehicleEntryPoint && Vehicle == pVehicle)
		{
			return pVehicle;
		}
		if (base.Ped.Position.DistanceTo(pVehicle.Position) < base.Ped.SeeingRange)
		{
			return pVehicle;
		}
		return null;
	}

	private bool FindSuitableVehicleAndSeat(out Vehicle vehicle, out VehicleSeat seat)
	{
		seat = VehicleSeat.None;
		vehicle = ChooseSuitableVehicle();
		if (vehicle != null)
		{
			seat = ChooseSuitableSeat(vehicle);
			if (seat != VehicleSeat.None)
			{
				return true;
			}
		}
		return false;
	}

	private Vector3 GetLastSeenPositionForSearch()
	{
		return (base.Ped.GetTargetting()?.FindTarget(Me.Ped))?.LastPositionSeen ?? Geometry.RandomPointInsideCircle(Me.WantedSearchCenterPosition, 7f);
	}

	private void UpdateArrestState()
	{
		Task state = State;
		if ((uint)state <= 1u || state == Task.EnterVehicle)
		{
			ArrestTaskInProgress = false;
			return;
		}
		int iGameTime = Time.Current;
		if (iGameTime < TimeLastArrestStateUpdate + 2000)
		{
			return;
		}
		TimeLastArrestStateUpdate = iGameTime;
		if (Me.IsArrested)
		{
			ArrestTaskInProgress = true;
			return;
		}
		switch (Me.NativeWantedLevel)
		{
		case 0:
			ArrestTaskInProgress = false;
			return;
		case 1:
			if (Owner.IsHealthy())
			{
				ArrestTaskInProgress = true;
				return;
			}
			break;
		}
		if (Me.Ped.IsInVehicle())
		{
			ArrestTaskInProgress = false;
			return;
		}
		ArrestTaskInProgress = World.GetNearbyPeds(base.Ped, base.Ped.SeeingRange).Any((Ped p) => p.IsHealthy() && p.IsLawEnforcement() && p.IsTaskActive(TaskType.CTaskArrestPed));
	}

	private void UpdateOrderState()
	{
		IsConsideredWithOrderAssigned = Me.IsWanted && (ArrivedAtDispatchLocation || (Owner.IsHealthy() && (Owner.GetIntelligence()?.HasOrder() ?? false)));
		ArrivedAtDispatchLocation = IsConsideredWithOrderAssigned && (ArrivedAtDispatchLocation || Target == Me.Ped);
	}

	private void PreUpdateTargetting()
	{
		Ped pOldTarget = Target;
		Target = null;
		CPedTargetting pDogTargetting = base.Ped.GetTargetting();
		if (pDogTargetting == null)
		{
			return;
		}
		pDogTargetting.ResetScoringFunction();
		CSingleTargetInfo pBestTargetInfo = pDogTargetting.BestTarget;
		if (pBestTargetInfo != null)
		{
			Ped pBestTarget = pBestTargetInfo.Entity as Ped;
			if (!base.Ped.CanAttackPed(pBestTarget))
			{
				pBestTargetInfo.TimeExpiringMs = 0u;
				pBestTarget = null;
			}
			if (pBestTarget != pOldTarget && ShouldRestartStateOnTargetSwitch(pBestTarget))
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
			Target = pBestTarget;
		}
	}

	private void PostUpdateTargetting()
	{
		if (!Target.IsHealthy())
		{
			return;
		}
		CPedTargetting pDogTargetting = base.Ped.GetTargetting();
		if (pDogTargetting == null)
		{
			return;
		}
		CSingleTargetInfo pTargetInfo = pDogTargetting.FindTarget(Target);
		if (pTargetInfo == null)
		{
			return;
		}
		bool bWhereaboutsKnown = pTargetInfo.AreWhereaboutsKnown();
		switch (State)
		{
		case Task.IdleInVehicle:
		case Task.TauntInVehicle:
		case Task.GoToVehicleEntryPoint:
		case Task.WaitToExitVehicle:
		case Task.ExitVehicle:
		case Task.EnterVehicle:
			if (bWhereaboutsKnown)
			{
				pDogTargetting.SetInUse();
			}
			pDogTargetting.IsActive = true;
			pTargetInfo.IsBeingTargeted = true;
			break;
		default:
			pDogTargetting.SetInUse();
			pDogTargetting.IsActive = true;
			pTargetInfo.IsBeingTargeted = true;
			break;
		case Task.SearchArea:
		case Task.SearchLastSeenPosition:
		case Task.SearchAnimation:
		case Task.WanderOnFoot:
			break;
		}
		if (State != Task.CombatTarget)
		{
			LosStatus losStatus = pTargetInfo.LosStatus;
			if (losStatus == LosStatus.Clear || losStatus == LosStatus.BlockedByFriendly)
			{
				ShoutTargetLocation(Target);
			}
		}
	}

	protected override FSM_Return ProcessPreFSM()
	{
		if (!base.Ped.IsHealthy())
		{
			ProcessRemoval();
			return FSM_Return.Quit;
		}
		PreUpdateTargetting();
		UpdateArrestState();
		UpdateOrderState();
		return FSM_Return.Continue;
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ProcessPoptype();
		PostUpdateTargetting();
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
		case Task.IdleInVehicle:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				IdleInVehicle_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				IdleInVehicle_OnUpdate();
				break;
			case FSM_Event.OnExit:
				IdleInVehicle_OnExit();
				break;
			}
			break;
		case Task.TauntInVehicle:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				TauntInVehicle_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				TauntInVehicle_OnUpdate();
				break;
			case FSM_Event.OnExit:
				TauntInVehicle_OnExit();
				break;
			}
			break;
		case Task.GoToVehicleEntryPoint:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				GoToVehicleEntryPoint_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				GoToVehicleEntryPoint_OnUpdate();
				break;
			case FSM_Event.OnExit:
				GoToVehicleEntryPoint_OnExit();
				break;
			}
			break;
		case Task.WaitToExitVehicle:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				WaitToExitVehicle_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				WaitToExitVehicle_OnUpdate();
				break;
			case FSM_Event.OnExit:
				WaitToExitVehicle_OnExit();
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
			case FSM_Event.OnExit:
				ExitVehicle_OnExit();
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
		case Task.FollowTarget:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				FollowTarget_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				FollowTarget_OnUpdate();
				break;
			case FSM_Event.OnExit:
				FollowTarget_OnExit();
				break;
			}
			break;
		case Task.TurnToTarget:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				TurnToTarget_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				TurnToTarget_OnUpdate();
				break;
			case FSM_Event.OnExit:
				TurnToTarget_OnExit();
				break;
			}
			break;
		case Task.TauntOnFoot:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				TauntOnFoot_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				TauntOnFoot_OnUpdate();
				break;
			case FSM_Event.OnExit:
				TauntOnFoot_OnExit();
				break;
			}
			break;
		case Task.CombatTarget:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				CombatTarget_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				CombatTarget_OnUpdate();
				break;
			}
			break;
		case Task.SearchLastSeenPosition:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				SearchLastSeenPosition_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				SearchLastSeenPosition_OnUpdate();
				break;
			case FSM_Event.OnExit:
				SearchLastSeenPosition_OnExit();
				break;
			}
			break;
		case Task.SearchArea:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				SearchArea_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				SearchArea_OnUpdate();
				break;
			case FSM_Event.OnExit:
				SearchArea_OnExit();
				break;
			}
			break;
		case Task.SearchAnimation:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				SearchAnimation_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				SearchAnimation_OnUpdate();
				break;
			case FSM_Event.OnExit:
				SearchAnimation_OnExit();
				break;
			}
			break;
		case Task.WanderOnFoot:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				WanderOnFoot_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				WanderOnFoot_OnUpdate();
				break;
			}
			break;
		}
		return FSM_Return.Continue;
	}

	private void Start_OnUpdate()
	{
		State = ChooseNextState();
	}

	private void IdleInVehicle_OnEnter()
	{
		Vehicle pVehicle = base.Ped.CurrentVehicle;
		if (!(pVehicle == null))
		{
			CrClipDictionary crVehicleDict = GetVehicleDictionary(pVehicle);
			CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict, "sit");
			VehicleDictionary = crVehicleDict;
			if (StreamingController.Request(crVehicleDict, -1))
			{
				base.Ped.BlockPermanentEvents = true;
				base.Ped.Task.PlayAnimation(crVehicleAnim, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.Loop | AnimationFlags.NotInterruptable, 0f);
				base.Ped.ForceAIAndAnimationUpdate();
				TimeCanTauntInVehicle = Time.Current + RandomNumber.Get(8000, 16000);
				Log.Write(Debug, Log.Level.DEBUG, this, "Idle in vehicle");
			}
		}
	}

	private void IdleInVehicle_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.PlayAnim) == ScriptTaskStatus.Finished)
		{
			VehicleDictionary = VehicleDictionary ?? GetVehicleDictionary(base.Ped.CurrentVehicle);
			if (StreamingController.Request(VehicleDictionary, -1))
			{
				FlagsFSM |= FSM_Flags.RestartCurrentState;
			}
		}
	}

	private void IdleInVehicle_OnExit()
	{
		ClearDictionary();
		base.Ped.BlockPermanentEvents = false;
	}

	private void TauntInVehicle_OnEnter()
	{
		Vehicle pVehicle = base.Ped.CurrentVehicle;
		if (!(pVehicle == null))
		{
			CrClipDictionary crVehicleDict = GetVehicleDictionary(pVehicle);
			CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict, "bark");
			VehicleDictionary = crVehicleDict;
			if (StreamingController.Request(crVehicleDict, -1))
			{
				base.Ped.BlockPermanentEvents = true;
				base.Ped.Task.PlayAnimation(crVehicleAnim, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.NotInterruptable, 0f);
				base.Ped.ForceAIAndAnimationUpdate();
				TimeCanTauntInVehicle = Time.Current + RandomNumber.Get(8000, 16000);
				Log.Write(Debug, Log.Level.DEBUG, this, "Playing taunt in vehicle");
			}
		}
	}

	private void TauntInVehicle_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState && eNextState != Task.IdleInVehicle)
		{
			State = eNextState;
		}
		else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.PlayAnim) == ScriptTaskStatus.Finished)
		{
			State = Task.IdleInVehicle;
		}
	}

	private void TauntInVehicle_OnExit()
	{
		ClearDictionary();
		base.Ped.BlockPermanentEvents = false;
	}

	private void GoToVehicleEntryPoint_OnEnter()
	{
		VehicleSeat seat = Seat;
		if ((uint)seat > 2u || !Vehicle.IsAlive())
		{
			return;
		}
		if (Vehicle.GetEntryPointPosition(Seat) == Vector3.Zero)
		{
			ForceDogInsideVehicle(Vehicle, Seat);
			return;
		}
		if (!IsVehicleLayoutAllowed(Vehicle) || !IsSeatValidForAnimation(Seat))
		{
			ForceDogInsideVehicle(Vehicle, Seat);
			return;
		}
		EntityBone boneFromSeat = GetBoneFromSeat(Vehicle, Seat);
		if ((object)boneFromSeat == null || !boneFromSeat.IsValid)
		{
			ForceDogInsideVehicle(Vehicle, Seat);
			return;
		}
		base.Ped.BlockPermanentEvents = true;
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: true);
		base.Ped.Task.EnterVehicle(Vehicle, Seat, -1, PedMoveBlendRatio.Sprint, EnterVehicleFlags.ResumeIfInterupted | EnterVehicleFlags.BlockSeatShuffling | EnterVehicleFlags.DontJackAnyone);
		Log.Write(Debug, Log.Level.DEBUG, this, "Trying to enter Vehicle from " + Seat.ToString() + " seat");
		VehicleDictionary = GetVehicleDictionary(Vehicle);
		StreamingController.Request(VehicleDictionary, -1);
		TimeCanLeaveVehicleForSearch = Time.Current;
	}

	private void GoToVehicleEntryPoint_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else
		{
			if (FlagsFSM.HasFlag(FSM_Flags.RestartCurrentState))
			{
				return;
			}
			switch (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.EnterVehicle))
			{
			case ScriptTaskStatus.WaitingToStart:
			case ScriptTaskStatus.Dormant:
				return;
			case ScriptTaskStatus.Finished:
				FlagsFSM |= FSM_Flags.RestartCurrentState;
				break;
			}
			Vector3 vDogPosition = base.Ped.Position;
			if (ShouldWarpIntoVehicleIfPossibile(base.Ped, Vehicle))
			{
				ForceDogInsideVehicle(Vehicle, Seat);
				Log.Write(Debug, Log.Level.DEBUG, this, "Player is not looking, warping into " + Seat.ToString() + " seat");
				return;
			}
			Vector3 vEntryPoint = Vehicle.GetEntryPointPosition(Seat);
			if (vEntryPoint == Vector3.Zero)
			{
				ForceDogInsideVehicle(Vehicle, Seat);
				return;
			}
			float fDistanceFromEntry = vEntryPoint.DistanceTo(vDogPosition);
			if (fDistanceFromEntry < 5f)
			{
				if (Door == null)
				{
					Door = GetDoorFromSeat(Vehicle, Seat);
					Door?.Open();
					OpenDoorAttemptTime = Time.Current;
				}
				if (Time.Current >= OpenDoorAttemptTime + 2000)
				{
					ForceDogInsideVehicle(Vehicle, Seat);
					return;
				}
				VehicleDoor door = Door;
				if (door != null && !door.IsBroken && Door.AngleRatio < 0.75f)
				{
					Door.Open();
					return;
				}
			}
			if (!(fDistanceFromEntry < 1.5f))
			{
				return;
			}
			ref CrClipDictionary? vehicleDictionary = ref VehicleDictionary;
			if (vehicleDictionary.HasValue && vehicleDictionary.GetValueOrDefault().IsLoaded)
			{
				if (!Vehicle.IsEntryPointForSeatClear(base.Ped, Seat))
				{
					ForceDogInsideVehicle(Vehicle, Seat);
					Log.Write(Debug, Log.Level.DEBUG, this, "Entry point to seat is obstructed, warping to " + Seat.ToString() + " seat");
				}
				else
				{
					State = Task.EnterVehicle;
				}
			}
		}
	}

	private void GoToVehicleEntryPoint_OnExit()
	{
		ClearDoor();
		ClearDictionary();
		base.Ped.BlockPermanentEvents = false;
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
	}

	private void WaitToExitVehicle_OnEnter()
	{
		Vehicle pVehicle = base.Ped.CurrentVehicle;
		if (pVehicle == null)
		{
			return;
		}
		VehicleSeat eSeat = base.Ped.SeatIndex;
		if (eSeat == VehicleSeat.None)
		{
			return;
		}
		if (!IsVehicleLayoutAllowed(pVehicle) || !IsSeatValidForAnimation(eSeat))
		{
			ForceDogOutsideVehicle();
			return;
		}
		EntityBone boneFromSeat = GetBoneFromSeat(pVehicle, eSeat);
		if ((object)boneFromSeat == null || !boneFromSeat.IsValid)
		{
			ForceDogOutsideVehicle();
			return;
		}
		CrClipDictionary crVehicleDict = GetVehicleDictionary(pVehicle);
		if (!crVehicleDict.Exists)
		{
			ForceDogOutsideVehicle();
			return;
		}
		base.Ped.BlockPermanentEvents = true;
		if (StreamingController.Request(crVehicleDict, -1))
		{
			CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict, "sit");
			base.Ped.Task.PlayAnimation(crVehicleAnim, AnimationBlendDelta.InstantBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.Loop | AnimationFlags.NotInterruptable, 0f);
			base.Ped.ForceAIAndAnimationUpdate();
		}
		VehicleDictionary = crVehicleDict;
		Door = GetDoorFromSeat(pVehicle, base.Ped.SeatIndex);
		Door?.Open();
	}

	private void WaitToExitVehicle_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
			return;
		}
		if (base.TimeInStateFSM >= 2000)
		{
			ForceDogOutsideVehicle();
			return;
		}
		VehicleDoor door = Door;
		if (door != null && !door.IsBroken && Door.AngleRatio < 0.75f)
		{
			Door.Open();
			return;
		}
		ref CrClipDictionary? vehicleDictionary = ref VehicleDictionary;
		if (vehicleDictionary.HasValue && vehicleDictionary.GetValueOrDefault().IsLoaded)
		{
			Vehicle pVehicle = base.Ped.CurrentVehicle;
			if (pVehicle.IsUpsideDown)
			{
				ForceDogOutsideVehicle();
			}
			else if (!pVehicle.IsEntryPointForSeatClear(base.Ped, base.Ped.SeatIndex))
			{
				ForceDogOutsideVehicle();
			}
			else
			{
				State = Task.ExitVehicle;
			}
		}
	}

	private void WaitToExitVehicle_OnExit()
	{
		ClearDoor();
		ClearDictionary();
		base.Ped.BlockPermanentEvents = false;
	}

	private void ExitVehicle_OnEnter()
	{
		VehicleSeat eSeat = base.Ped.SeatIndex;
		Vehicle pVehicle = base.Ped.CurrentVehicle;
		Log.Write(Debug, Log.Level.DEBUG, this, "Exiting from " + eSeat.ToString() + " seat");
		if (!pVehicle.IsUsable())
		{
			return;
		}
		CrClipDictionary crVehicleDict = GetVehicleDictionary(pVehicle);
		CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict, "get_out");
		VehicleDictionary = crVehicleDict;
		if (!StreamingController.Request(crVehicleDict, -1))
		{
			return;
		}
		EntityBone pSeatBone = GetBoneFromSeat(pVehicle, eSeat);
		if ((object)pSeatBone != null && pSeatBone.IsValid)
		{
			Vector3 vRotation = Vector3.Zero;
			if (eSeat == VehicleSeat.Driver || eSeat == VehicleSeat.LeftRear)
			{
				vRotation.Z = 180f;
				base.Ped.SetNoCollision(pVehicle, toggle: true);
			}
			FwSyncedScene pScene = FwSyncedScene.Create(Vector3.Zero, vRotation);
			if ((object)pScene != null && pScene.Exists())
			{
				pScene.AttachTo(pSeatBone);
				pScene.HoldsLastFrame = true;
				pScene.IsLooped = false;
				base.Ped.BlockPermanentEvents = true;
				base.Ped.Task.PlaySynchronizedScene(pScene, crVehicleAnim, AnimationBlendDelta.VerySlowBlendIn, AnimationBlendDelta.VerySlowBlendOut, SyncedSceneFlags.UseKinematicPhysics | SyncedSceneFlags.TagSyncOut | SyncedSceneFlags.OnAbortStopScene | SyncedSceneFlags.SetPedOutOfVehicleAtStart, RagdollBlockingFlags.BulletImpact | RagdollBlockingFlags.Melee | RagdollBlockingFlags.RubberBullet | RagdollBlockingFlags.Falling | RagdollBlockingFlags.WaterJet | RagdollBlockingFlags.Drowning | RagdollBlockingFlags.VehicleGrab, AnimationBlendDelta.InstantBlendIn, AnimationIKControlFlags.DisableArmIK);
				base.Ped.ForceAIAndAnimationUpdate();
				Scene = pScene;
				Seat = eSeat;
				Vehicle = pVehicle;
				Door = GetDoorFromSeat(pVehicle, eSeat);
				Door?.Open();
			}
		}
	}

	private void ExitVehicle_OnUpdate()
	{
		if (!Vehicle.IsUsable())
		{
			State = ChooseNextState();
			return;
		}
		ScriptTaskStatus scriptTaskStatus = base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.SynchronizedScene);
		if (scriptTaskStatus == ScriptTaskStatus.Dormant || scriptTaskStatus == ScriptTaskStatus.Finished)
		{
			State = ChooseNextState();
			return;
		}
		FwSyncedScene scene = Scene;
		if ((object)scene == null || !scene.Exists() || !(Scene.Phase < 0.75f))
		{
			State = ChooseNextState();
		}
	}

	private void ExitVehicle_OnExit()
	{
		ClearAssets();
		base.Ped.BlockPermanentEvents = false;
		base.Ped.SetAllowVehiclesOverride(bAllowVehicleUse: false);
		base.Ped.SetCombatAttribute(CombatAttributes.CanUseVehicles, activeSkill: false);
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
	}

	private void EnterVehicle_OnEnter()
	{
		VehicleSeat seat = Seat;
		if ((uint)seat > 2u || !Vehicle.IsAlive())
		{
			return;
		}
		Log.Write(Debug, Log.Level.DEBUG, this, "Entering from " + Seat.ToString() + " seat");
		CrClipDictionary crVehicleDict = GetVehicleDictionary(Vehicle);
		CrClipAsset crVehicleAnim = new CrClipAsset(crVehicleDict, "get_in");
		VehicleDictionary = crVehicleDict;
		if (!StreamingController.Request(crVehicleDict, -1))
		{
			return;
		}
		EntityBone pSeatBone = GetBoneFromSeat(Vehicle, Seat);
		if ((object)pSeatBone != null && pSeatBone.IsValid)
		{
			Vector3 vRotation = Vector3.Zero;
			seat = Seat;
			if (seat == VehicleSeat.Driver || seat == VehicleSeat.LeftRear)
			{
				vRotation.Z = 180f;
			}
			FwSyncedScene pScene = FwSyncedScene.Create(Vector3.Zero, vRotation);
			if ((object)pScene != null && pScene.Exists())
			{
				pScene.AttachTo(pSeatBone);
				pScene.HoldsLastFrame = true;
				pScene.IsLooped = false;
				Vehicle.BringToHalt(0.125f, 2);
				base.Ped.BlockPermanentEvents = true;
				base.Ped.Task.PlaySynchronizedScene(pScene, crVehicleAnim, AnimationBlendDelta.SlowBlendIn, AnimationBlendDelta.VerySlowBlendOut, SyncedSceneFlags.UseKinematicPhysics | SyncedSceneFlags.OnAbortStopScene | SyncedSceneFlags.VehicleAllowPlayerEntry, RagdollBlockingFlags.BulletImpact | RagdollBlockingFlags.Melee | RagdollBlockingFlags.RubberBullet | RagdollBlockingFlags.Falling | RagdollBlockingFlags.WaterJet | RagdollBlockingFlags.Drowning | RagdollBlockingFlags.VehicleGrab, AnimationBlendDelta.SlowBlendIn, AnimationIKControlFlags.DisableArmIK);
				base.Ped.ForceAIAndAnimationUpdate();
				Scene = pScene;
				LongAnimationFlag = DoesUseLongerEntryAnimation(crVehicleDict);
				Door = GetDoorFromSeat(Vehicle, Seat);
				Door?.Open();
			}
		}
	}

	private void EnterVehicle_OnUpdate()
	{
		if (base.Ped.IsInVehicle())
		{
			State = ChooseNextState();
			return;
		}
		if (!Vehicle.IsAlive() || !Vehicle.IsSeatFree(Seat))
		{
			State = ChooseNextState();
			return;
		}
		if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.SynchronizedScene) == ScriptTaskStatus.Dormant)
		{
			State = ChooseNextState();
			return;
		}
		FwSyncedScene scene = Scene;
		if ((object)scene != null && scene.Exists())
		{
			float fPhase = Scene.Phase;
			bool num = (LongAnimationFlag ? (fPhase < 1f) : (fPhase < 0.8f));
			if (LongAnimationFlag ? (fPhase >= 0.4f) : (fPhase >= 0.3f))
			{
				Door?.Close();
				Door = null;
			}
			if (num)
			{
				return;
			}
		}
		ForceDogInsideVehicle(Vehicle, Seat);
	}

	private void EnterVehicle_OnExit()
	{
		ClearAssets();
		Vehicle?.StopBringingToHalt();
		base.Ped.BlockPermanentEvents = false;
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
	}

	private void SearchLastSeenPosition_OnEnter()
	{
		Vector3 vLastSeenPosition = GetLastSeenPositionForSearch();
		if (!World.GetSafePositionForPed(vLastSeenPosition, out var vSearchPosition, GetSafePositionFlags.NotIsolated | GetSafePositionFlags.NotWater))
		{
			if (World.GetSafePositionForPed(vLastSeenPosition, out vSearchPosition, GetSafePositionFlags.NotIsolated | GetSafePositionFlags.NotWater | GetSafePositionFlags.OnlyNetworkSpawn))
			{
				Log.Write(Debug, Log.Level.DEBUG, this, "Using Network Spawn as search location");
			}
			else
			{
				vSearchPosition = vLastSeenPosition;
				Log.Write(Debug, Log.Level.DEBUG, this, "Using Raw Position as search location");
			}
		}
		base.Ped.BlockPermanentEvents = false;
		base.Ped.Task.FollowNavMeshTo(vSearchPosition, PedMoveBlendRatio.Sprint, -1, 2.5f, FollowNavMeshFlags.GoFarAsPossibleIfTargetNavmeshNotLoaded);
		StreamingController.Request(SearchDictionary, -1);
		TicksSearchRestartForBadRoute = 0;
		TimeSinceLastGoodRouteWasFound = Environment.TickCount;
		TimeCanPerformNextSearch = RandomNumber.Get(2000, 6000);
		LastPositionSeenByPolice = Me.LastPositionSpottedByPolice;
		Log.Write(Debug, Log.Level.DEBUG, this, "Searching last player's location");
	}

	private void SearchLastSeenPosition_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else
		{
			if (base.TimeInStateFSM < 1000)
			{
				return;
			}
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.FollowNavMeshToCoord) == ScriptTaskStatus.Finished)
			{
				ArrivedAtDispatchLocation = true;
				if (SearchDictionary.IsLoaded)
				{
					State = Task.SearchAnimation;
				}
				else if (LastPositionSeenByPolice != Me.LastPositionSpottedByPolice)
				{
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				else
				{
					State = Task.SearchArea;
				}
				return;
			}
			switch (base.Ped.GetNavMeshRouteResult())
			{
			case NavMeshRouteResult.RouteNotFound:
				if (Environment.TickCount > TimeSinceLastGoodRouteWasFound + 1000)
				{
					TicksSearchRestartForBadRoute++;
					State = Task.SearchArea;
					Log.Write(Log.Level.DEBUG, this, $"Destination unreachable [{TicksSearchRestartForBadRoute}]");
				}
				break;
			case NavMeshRouteResult.RouteFound:
				TicksSearchRestartForBadRoute = 0;
				TimeSinceLastGoodRouteWasFound = Environment.TickCount;
				break;
			}
		}
	}

	private void SearchLastSeenPosition_OnExit()
	{
		DeleteSearchBlip();
		StreamingController.RemoveResource(SearchDictionary);
	}

	private void SearchArea_OnEnter()
	{
		Vector3 vDogPosition = base.Ped.Position;
		Vector3 vPlayerPosition = Me.Position;
		bool bCanSensePlayer = !Me.Wanted.EverybodyBackOff;
		float fDistanceFromPlayer = vDogPosition.DistanceTo(vPlayerPosition);
		float fExtraDistance = ((TicksSearchRestartForBadRoute >= 3) ? (10f * (float)(TicksSearchRestartForBadRoute - 2)) : 0f);
		bool bIsVeryCloseToPlayer = bCanSensePlayer && fDistanceFromPlayer < 10f + fExtraDistance;
		float fMultiplier = 0.4f + 0.4f * Math.Min(fDistanceFromPlayer / 200f, 1f);
		Vector3 vCenterPosition = (bIsVeryCloseToPlayer ? vPlayerPosition : Vector3.Lerp(vPlayerPosition, vDogPosition, fMultiplier));
		float fRadius = fDistanceFromPlayer * Math.Min(0.5f + 0.4f * fDistanceFromPlayer / 50f, 1f);
		if (fRadius > 100f || !bCanSensePlayer)
		{
			fRadius = 100f;
		}
		else if (bIsVeryCloseToPlayer)
		{
			fRadius = 1f;
		}
		bool bForceNetworkSpawn = TicksSearchRestartForBadRoute >= 2;
		Vector3 vSearchPosition = Vector3.Zero;
		if (!bForceNetworkSpawn)
		{
			vSearchPosition = RandomSafeCoordForPed(vCenterPosition, fRadius, GetSafePositionFlags.NotWater);
		}
		if (vSearchPosition == Vector3.Zero)
		{
			if (bIsVeryCloseToPlayer)
			{
				vSearchPosition = vCenterPosition;
				Log.Write(Log.Level.DEBUG, this, "Using raw Position as search location");
			}
			else
			{
				vSearchPosition = RandomSafeCoordForPed(vCenterPosition, fRadius, GetSafePositionFlags.NotWater | GetSafePositionFlags.OnlyNetworkSpawn);
				Log.Write(Log.Level.DEBUG, this, "Using spawn candidate as search location");
			}
		}
		Vector3 vTestPoint = ((vSearchPosition == Vector3.Zero) ? Geometry.RandomPointInsideCircle(vDogPosition, fRadius) : vSearchPosition);
		fDistanceFromPlayer = vTestPoint.DistanceTo(vPlayerPosition);
		if (fDistanceFromPlayer > 200f)
		{
			fMultiplier = 200f / fDistanceFromPlayer;
			vTestPoint = Vector3.Lerp(vPlayerPosition, vTestPoint, fMultiplier);
			if (!bForceNetworkSpawn && World.GetSafePositionForPed(vTestPoint, out var vSafePosition, GetSafePositionFlags.NotWater))
			{
				vSearchPosition = vSafePosition;
			}
			else if (World.GetSafePositionForPed(vTestPoint, out vSafePosition, GetSafePositionFlags.NotWater | GetSafePositionFlags.OnlyNetworkSpawn))
			{
				vSearchPosition = vSafePosition;
			}
		}
		base.Ped.BlockPermanentEvents = false;
		base.Ped.Task.FollowNavMeshTo(vSearchPosition, PedMoveBlendRatio.Sprint, -1, bIsVeryCloseToPlayer ? 0.25f : 2.5f, FollowNavMeshFlags.GoFarAsPossibleIfTargetNavmeshNotLoaded);
		StreamingController.Request(SearchDictionary, -1);
		StreamingController.Request(TauntDictionary, -1);
		ArrivedAtDispatchLocation = true;
		LastPositionSeenByPolice = Me.LastPositionSpottedByPolice;
		TimeSinceLastGoodRouteWasFound = Environment.TickCount;
		TimeCanPerformNextSearch = RandomNumber.Get(2000, 6000);
		Log.Write(Debug, Log.Level.DEBUG, this, "Searching for player in nearby area");
	}

	private void SearchArea_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else
		{
			if (base.TimeInStateFSM < 1000)
			{
				return;
			}
			if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.FollowNavMeshToCoord) == ScriptTaskStatus.Finished)
			{
				if (ShouldTauntAfterSearch())
				{
					State = Task.TurnToTarget;
				}
				else if (SearchDictionary.IsLoaded)
				{
					State = Task.SearchAnimation;
				}
				else if (LastPositionSeenByPolice != Me.LastPositionSpottedByPolice)
				{
					State = Task.SearchLastSeenPosition;
				}
				else
				{
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				return;
			}
			switch (base.Ped.GetNavMeshRouteResult())
			{
			case NavMeshRouteResult.RouteNotFound:
				if (Environment.TickCount > TimeSinceLastGoodRouteWasFound + 1000)
				{
					TicksSearchRestartForBadRoute++;
					FlagsFSM |= FSM_Flags.RestartCurrentState;
					Log.Write(Log.Level.DEBUG, this, $"Destination unreachable [{TicksSearchRestartForBadRoute}]");
				}
				break;
			case NavMeshRouteResult.RouteFound:
				TicksSearchRestartForBadRoute = 0;
				TimeSinceLastGoodRouteWasFound = Environment.TickCount;
				break;
			}
		}
	}

	private void SearchArea_OnExit()
	{
		DeleteDebugBlips();
		StreamingController.RemoveResource(SearchDictionary);
		StreamingController.RemoveResource(TauntDictionary);
	}

	private void SearchAnimation_OnEnter()
	{
		if (StreamingController.Request(SearchDictionary, -1))
		{
			base.Ped.BlockPermanentEvents = false;
			base.Ped.Task.PlayAnimation(SearchAnimation, AnimationBlendDelta.VerySlowBlendIn, AnimationBlendDelta.VerySlowBlendOut, -1, AnimationFlags.Loop, 0f);
		}
	}

	private void SearchAnimation_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.PlayAnim) == ScriptTaskStatus.Finished)
		{
			if (LastPositionSeenByPolice != Me.LastPositionSpottedByPolice)
			{
				State = Task.SearchLastSeenPosition;
			}
			else
			{
				State = Task.SearchArea;
			}
		}
		else if (base.GameTimeInStateFSM > TimeCanPerformNextSearch)
		{
			if (LastPositionSeenByPolice != Me.LastPositionSpottedByPolice)
			{
				State = Task.SearchLastSeenPosition;
			}
			else
			{
				State = Task.SearchArea;
			}
		}
	}

	private void SearchAnimation_OnExit()
	{
		StreamingController.RemoveResource(SearchDictionary);
		TimeCanPerformNextSearch = 0;
	}

	private void FollowTarget_OnEnter()
	{
		base.Ped.BlockPermanentEvents = true;
		base.Ped.Task.FollowToOffsetFromEntity(Target, Vector3.Zero, PedMoveBlendRatio.Sprint.Value);
		StreamingController.Request(TauntDictionary, -1);
		Log.Write(Debug, Log.Level.DEBUG, this, string.Format("Follow {0}: {1}", (Target == Me.Ped) ? "player" : "target", Target.Handle));
	}

	private void FollowTarget_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.FollowToOffsetOfEntity) == ScriptTaskStatus.Finished)
		{
			FlagsFSM |= FSM_Flags.RestartCurrentState;
		}
	}

	private void FollowTarget_OnExit()
	{
		base.Ped.BlockPermanentEvents = false;
		StreamingController.RemoveResource(TauntDictionary);
	}

	private void TurnToTarget_OnEnter()
	{
		Ped pTarget = Target ?? Me.Ped;
		base.Ped.BlockPermanentEvents = true;
		base.Ped.Task.TurnTo(pTarget);
		base.Ped.Task.LookAt(pTarget);
		StreamingController.Request(TauntDictionary, -1);
	}

	private void TurnToTarget_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (base.Ped.GetScriptTaskStatus(ScriptTaskNameHash.TurnPedToFaceEntity) == ScriptTaskStatus.Finished)
		{
			FlagsFSM |= FSM_Flags.RestartCurrentState;
		}
	}

	private void TurnToTarget_OnExit()
	{
		base.Ped.BlockPermanentEvents = false;
		base.Ped.Task.ClearLookAt();
		StreamingController.RemoveResource(TauntDictionary);
	}

	private void TauntOnFoot_OnEnter()
	{
		Ped pTarget = Target ?? Me.Ped;
		base.Ped.BlockPermanentEvents = true;
		if (TauntDictionary.IsLoaded)
		{
			base.Ped.Task.PlayAnimation(TauntAnimation, AnimationBlendDelta.NormalBlendIn, AnimationBlendDelta.NormalBlendOut, -1, AnimationFlags.Loop | AnimationFlags.AbortOnWeaponDamage, 0f);
		}
		else
		{
			base.Ped.Task.TurnTo(pTarget);
		}
		base.Ped.Task.LookAt(pTarget);
		StreamingController.Request(TauntDictionary, -1);
		Log.Write(Debug, Log.Level.DEBUG, this, string.Format("Taunt {0}: {1}", (pTarget == Me.Ped) ? "player" : "target", pTarget.Handle));
	}

	private void TauntOnFoot_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
	}

	private void TauntOnFoot_OnExit()
	{
		base.Ped.BlockPermanentEvents = false;
		base.Ped.Task.ClearLookAt();
		StreamingController.RemoveResource(TauntDictionary);
	}

	private void CombatTarget_OnEnter()
	{
		base.Ped.BlockPermanentEvents = false;
		base.Ped.SetConfigFlag(PedConfigFlagToggles.WillArrestRatherThanJack, value: false);
		base.Ped.Task.Combat(Target);
		Log.Write(Debug, Log.Level.DEBUG, this, string.Format("Attack {0}: {1}", (Target == Me.Ped) ? "player" : "target", Target.Handle));
	}

	private void CombatTarget_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
	}

	private void WanderOnFoot_OnEnter()
	{
		base.Ped.BlockPermanentEvents = false;
		base.Ped.ResetLastVehicle();
		if (base.Ped.CurrentScriptTaskStatus != ScriptTaskStatus.Vacant)
		{
			base.Ped.Task.ClearAll();
			base.Ped.ResetDefaultTask();
		}
		Log.Write(Debug, Log.Level.DEBUG, this, "Wander around");
	}

	private void WanderOnFoot_OnUpdate()
	{
		Task eNextState = ChooseNextState();
		if (State != eNextState)
		{
			State = eNextState;
		}
	}
}
