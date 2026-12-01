using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using SixStar.Enums;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public abstract class SSRVehicleAI : VehicleAI
{
	protected enum VehicleTask
	{
		Start = -1,
		Unalerted,
		Combat,
		Seek,
		Search,
		Flee,
		WaitForSearch,
		Max_Tasks
	}

	private bool _Dispose;

	protected const VehicleDrivingFlags SeekDriveMode = (VehicleDrivingFlags)835636u;

	protected const VehicleDrivingFlags SearchDriveMode = (VehicleDrivingFlags)835621u;

	protected const VehicleDrivingFlags FleeDriveMode = (VehicleDrivingFlags)35389493u;

	protected string LastFleeFromCombatReason = string.Empty;

	private readonly HashSet<Ped> ReleasedOccupants = new HashSet<Ped>(2);

	protected readonly VehicleAIInfo ThisAiData;

	protected readonly VehicleLoadoutInfo Loadout;

	protected readonly Spawned Spawned;

	protected int TimeNextShoutForThreatLocation;

	protected Vector3 CurrentDispatchLocation = Vector3.Zero;

	protected readonly float MinSearchRadius = 15f;

	protected readonly float MaxSearchRadius = 100f;

	protected bool[] IsWeaponSelectable = new bool[6];

	protected WeaponAIInfo? LastWeaponShot;

	protected WeaponAIInfo? LastWeaponShotGunner;

	protected WeaponAIInfo? LastWeaponSelected;

	protected WeaponAIInfo? LastWeaponSelectedGunner;

	protected readonly int TimeBetweenVehicleAIUpdates;

	private int LastTimePhaseHasBeenUpdated;

	protected readonly int MaxPhase = 5;

	public static bool DebugWeapons { private get; set; }

	public override bool Dispose => _Dispose;

	protected bool RadarLockedOn { get; private set; }

	protected override int DefaultStateFSM => -1;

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

	protected bool ReleasedVehicle { get; private set; }

	protected Ped Driver { get; private set; }

	protected Ped Gunner { get; private set; }

	protected bool WasSpawnedIn => Spawned != null;

	protected virtual TargetLossResponse TargetLossResponse
	{
		get
		{
			Spawned spawned = Spawned;
			if (spawned == null || !spawned.Options.PedsNeverLoseTarget)
			{
				return TargetLossResponse.SearchForTarget;
			}
			return TargetLossResponse.NeverLoseTarget;
		}
	}

	protected virtual int IntervalBetweenShoutsForThreatLocation => 3000;

	protected virtual float DefaultMinSearchRadius => 15f;

	protected virtual float DefaultMaxSearchRadius => 100f;

	protected virtual bool UseOrderDispatchLocation => false;

	protected override int TimeBetweenAIUpdates => TimeBetweenVehicleAIUpdates;

	private int TimeBetweenPhaseUpdates => ThisAiData.CooldownRate;

	protected int Phase { get; private set; }

	protected SSRVehicleAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned spawned = null)
		: base(vehicle)
	{
		Driver = driver;
		ThisAiData = data;
		Spawned = spawned;
		LastTimePhaseHasBeenUpdated = Time.Current;
		if (Storage.AIPhases.TryGetValue(ThisAiData.Type.ToString(), out var maxPhase))
		{
			MaxPhase = maxPhase;
		}
		TimeBetweenVehicleAIUpdates = VehicleAI_Controller.GetUpdateInterval(ThisAiData.Type);
		MinSearchRadius = DefaultMinSearchRadius;
		MaxSearchRadius = DefaultMaxSearchRadius;
		if (ThisAiData.SearchRadius > 0)
		{
			MaxSearchRadius = ThisAiData.SearchRadius;
		}
		Loadout = ThisAiData.Loadout;
		if (ThisAiData.ModType != VehicleModType.None && ThisAiData.Mod > -1 && base.Vehicle.Mods[ThisAiData.ModType].Index == ThisAiData.Mod)
		{
			Loadout = ThisAiData.ModkitLoadout;
		}
		base.Vehicle.IsSearchLightOn = true;
		base.Vehicle.IsEngineRunning = true;
		base.Vehicle.CanPretendOccupants = false;
		Driver.TargetLossResponse = TargetLossResponse;
		Driver.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
		Driver.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
		Driver.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
		Driver.SetConfigFlag(PedConfigFlagToggles.KeepTasksAfterCleanUp, value: true);
		Driver.SetConfigFlag(PedConfigFlagToggles.KeepTargetLossResponseOnCleanup, value: true);
		SetDriverAttributes();
		if (ThisAiData.SecondaryGunner)
		{
			Gunner = base.Vehicle.GetPedOnSeat(VehicleSeat.Passenger);
			if (Gunner.IsHealthy() && Gunner.IsLawEnforcement() && Gunner != Driver && Gunner != Me.Ped)
			{
				Gunner.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
				Gunner.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
				Gunner.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
				Gunner.SetConfigFlag(PedConfigFlagToggles.KeepTasksAfterCleanUp, value: true);
				Gunner.SetConfigFlag(PedConfigFlagToggles.KeepTargetLossResponseOnCleanup, value: true);
			}
			else
			{
				Gunner = null;
			}
		}
		if (!Loadout.PrimaryWeaponSetup.HasValue)
		{
			return;
		}
		VehicleWeaponHandlingData weaponData = base.Vehicle.HandlingData.VehicleWeaponHandlingData;
		if (!(weaponData != null))
		{
			return;
		}
		VehicleSeat[] weaponSeats = weaponData.WeaponSeats;
		for (int i = 0; i < weaponSeats.Length; i++)
		{
			switch (weaponSeats[i])
			{
			case VehicleSeat.Driver:
				base.Vehicle.SetWeaponRestrictedAmmo(i, 0);
				break;
			case VehicleSeat.Passenger:
				if (Gunner != null)
				{
					base.Vehicle.SetWeaponRestrictedAmmo(i, 0);
				}
				break;
			}
		}
	}

	protected static void KeepAliveTargettingForPed(Ped ped)
	{
		CPedTargetting pPedTargetting = ped.GetTargetting();
		if (pPedTargetting != null)
		{
			pPedTargetting.SetInUse();
			CSingleTargetInfo pBestTargetInfo = pPedTargetting.BestTarget;
			if (pBestTargetInfo != null && !ped.CanAttackPed(pBestTargetInfo.Entity as Ped))
			{
				pBestTargetInfo.TimeExpiringMs = 0u;
			}
		}
	}

	protected static bool IsPedUsingAnyScenario(Ped ped)
	{
		if (!ped.GetConfigFlag(PedConfigFlagToggles.UsingScenario))
		{
			return ped.IsTaskActive(TaskType.CTaskUseVehicleScenario);
		}
		return true;
	}

	protected virtual void SetDriverAttributes()
	{
	}

	protected virtual void UnsetDriverAttributes()
	{
	}

	protected virtual bool ShouldFleeFromCombat()
	{
		Spawned spawned = Spawned;
		if (spawned != null && spawned.Options.IgnoreAllDispatchRules)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		int iWantedLevel = Me.WantedLevel;
		if (iWantedLevel == 0)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		Ped pBestTarget = Driver.GetBestCombatTarget();
		if (pBestTarget == null && ShouldSearchForPlayer())
		{
			pBestTarget = Me.Ped;
		}
		if (pBestTarget != Me.Ped)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		if (iWantedLevel <= ThisAiData.FleesAtThisWantedLevelAndLower)
		{
			LastFleeFromCombatReason = $"Current WantedLevel ({iWantedLevel}) is lower than FleesAtThisWantedLevelAndLower ({ThisAiData.FleesAtThisWantedLevelAndLower})";
			return true;
		}
		if (iWantedLevel >= ThisAiData.DontFleeAtThisWantedLevelAndHigher)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		if (ThisAiData.DontFleeInResponseZones.Contains(SixStarResponse.GetResponseGeography(pBestTarget.Position, pBestTarget)))
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		return ShouldFleeDueToResponseType(SixStarResponse.GetResponseFlags(pBestTarget.Position, pBestTarget));
	}

	protected virtual bool ShouldFleeDueToResponseType(ResponseFlags flags)
	{
		ResponseWeight weight = flags.Weight;
		if ((uint)(weight - 1) <= 1u)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		LastFleeFromCombatReason = "Target is not in a Heavy/SuperHeavy class vehicle";
		return true;
	}

	private bool ShouldSearchForPlayer()
	{
		if (Me.IsWanted)
		{
			if (UseOrderDispatchLocation)
			{
				return Driver.GetIntelligence()?.HasOrder() ?? false;
			}
			return true;
		}
		return false;
	}

	private bool ShouldGoToCombat()
	{
		if (!Driver.IsInCombat)
		{
			ScriptTaskStatus scriptTaskStatus = Driver.GetScriptTaskStatus(ScriptTaskNameHash.Combat);
			if ((uint)(scriptTaskStatus - 2) <= 1u || scriptTaskStatus == ScriptTaskStatus.Finished)
			{
				return false;
			}
		}
		if (!Me.IsWanted)
		{
			return true;
		}
		if (UseOrderDispatchLocation)
		{
			CPedIntelligence intelligence = Driver.GetIntelligence();
			if (intelligence == null || !intelligence.HasOrder())
			{
				return true;
			}
		}
		CPedTargetting pPedTargetting = Driver.GetTargetting();
		if (pPedTargetting == null || !pPedTargetting.AreTargetWhereaboutsKnown(pPedTargetting?.BestTarget?.Entity as Ped))
		{
			return false;
		}
		return true;
	}

	protected void ResetDefaultTaskIfNecessary(bool bLeavingVehicle = false)
	{
		if (!Driver.IsUsable() || AI_Controller.AIEntities.ContainsKey(Driver))
		{
			return;
		}
		Driver.BlockPermanentEvents = false;
		if (Driver.IsHealthy() && (!bLeavingVehicle || !Driver.IsInCombat) && Driver.CurrentScriptTaskStatus != ScriptTaskStatus.Vacant)
		{
			if (bLeavingVehicle && !Driver.IsInVehicle())
			{
				Driver.ResetLastVehicle();
			}
			Ped pTarget = (bLeavingVehicle ? Driver.GetBestCombatTarget() : null);
			if (Driver.CanAttackPed(pTarget))
			{
				Driver.Task.Combat(pTarget, (TaskCombatFlags)8192);
				Log.Write(Log.Level.VERBOSE, this, "Reassigning combat task...");
				return;
			}
			Driver.Task.ClearAll();
			Driver.SetPopulationType(EntityPopulationType.RandomAmbient, force: false, recomputetask: false);
			Driver.ResetDefaultTask();
			Log.Write(Log.Level.VERBOSE, this, "Restarting default task...");
		}
	}

	private bool IsPlayerDetectedByRadar()
	{
		if (!SixStarResponse.RadarActive)
		{
			return false;
		}
		if (!Driver.CanAttackPed(Me.Ped))
		{
			return false;
		}
		if (Me.Wanted.EverybodyBackOff)
		{
			return false;
		}
		return true;
	}

	protected void UpdateRadarTarget()
	{
		bool bShouldUseRadar = IsPlayerDetectedByRadar();
		if (RadarLockedOn == bShouldUseRadar)
		{
			return;
		}
		if (bShouldUseRadar)
		{
			Driver.RegisterThreat(Me.Ped);
			Driver.TargetLossResponse = TargetLossResponse.NeverLoseTarget;
			if (!Driver.BlockPermanentEvents && !Driver.IsInCombat)
			{
				Driver.Task.Combat(Me.Ped);
			}
		}
		else
		{
			Driver.TargetLossResponse = TargetLossResponse;
		}
		RadarLockedOn = bShouldUseRadar;
	}

	protected void ShoutTargetLocation(Ped target)
	{
		int iGameTime = Time.Current;
		if (iGameTime > TimeNextShoutForThreatLocation)
		{
			Driver.ShoutTargetLocation(target);
			TimeNextShoutForThreatLocation = iGameTime + IntervalBetweenShoutsForThreatLocation;
		}
	}

	private bool ShouldAvoidThisTarget(Ped ped, Ped source, Ped target, WeaponAIInfo weaponSetup)
	{
		if (ped.IsInjured)
		{
			return false;
		}
		if (ped == Me.Ped)
		{
			if (ped.IsSittingInVehicle())
			{
				if (ped.CurrentVehicle == target.CurrentVehicle)
				{
					return false;
				}
				if (weaponSetup.DisallowShootOnVehicleTarget)
				{
					return true;
				}
			}
			else if (weaponSetup.DisallowShootOnFootTarget)
			{
				return true;
			}
			Spawned spawned = Spawned;
			if (spawned == null || !spawned.Options.IgnoreAllDispatchRules)
			{
				return Me.WantedLevel <= weaponSetup.DisallowShootAtThisWantedLevelAndLower;
			}
			return false;
		}
		if (!source.IsThreatenedBy(ped))
		{
			if (target == Me.Ped && target.IsInGroup && ped.PedGroup == target.PedGroup)
			{
				return false;
			}
			if (!ped.IsSittingInVehicle())
			{
				return weaponSetup.DisallowShootOnFootTarget;
			}
			if (ped.CurrentVehicle == target.CurrentVehicle)
			{
				return false;
			}
			return weaponSetup.DisallowShootOnVehicleTarget;
		}
		return false;
	}

	protected virtual bool DoesVehicleHaveAliveOccupants()
	{
		foreach (Ped occupant in base.Vehicle.GetOccupants())
		{
			if (occupant.IsHealthy() && occupant.IsSittingInVehicle(base.Vehicle))
			{
				return true;
			}
		}
		return false;
	}

	protected virtual bool IsVehicleInDriveableState()
	{
		if (!base.Vehicle.IsAlive())
		{
			return false;
		}
		return true;
	}

	protected virtual void ManageWeapons()
	{
		if (SixStarResponse.Settings.Debug && DebugWeapons)
		{
			Log.Write(Log.Level.VERBOSE, this, $"ManageWeapons Phase: {Phase} - Last selected: {LastWeaponSelected?.Weapon}");
			Log.Write(Log.Level.VERBOSE, this, $"Weapon Selected: {(int)Driver.VehicleWeapon}");
			Log.Write(Log.Level.VERBOSE, this, $"Seeing Range: {Driver.SeeingRange}");
			Log.Write(Log.Level.VERBOSE, this, $"Accuracy: {Driver.Accuracy}");
			Log.Write(Log.Level.VERBOSE, this, $"Firing Pattern: {Driver.FiringPattern}");
		}
	}

	protected float GetWeaponRange(WeaponAIInfo weaponSetup, Ped pShooter, Ped pTargetOverride = null)
	{
		float fSeeingRange = weaponSetup.SeeingRange;
		if (weaponSetup.AirMultiplier != 1f)
		{
			Ped pTarget = pTargetOverride ?? pShooter.GetBestCombatTarget() ?? Me.Ped;
			if (pTarget.IsUsable())
			{
				Vehicle vTargetVeh = pTarget.CurrentVehicle;
				if ((vTargetVeh != null) ? vTargetVeh.IsInAir : pTarget.IsInAir)
				{
					fSeeingRange *= weaponSetup.AirMultiplier;
				}
			}
		}
		return Math.Max(fSeeingRange, 0f);
	}

	protected void ToggleWeapons()
	{
		if (Loadout.PrimaryWeaponSetup.HasValue)
		{
			for (int i = 0; i < IsWeaponSelectable.Length; i++)
			{
				IsWeaponSelectable[i] = false;
			}
			if (Loadout.PrimaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[0] = UpdateWeapon(Loadout.PrimaryWeaponSetup.Value, bCheckFriendlyFire: true);
			}
			if (Loadout.SecondaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[1] = UpdateWeapon(Loadout.SecondaryWeaponSetup.Value, bCheckFriendlyFire: true);
			}
			if (Loadout.TertiaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[2] = UpdateWeapon(Loadout.TertiaryWeaponSetup.Value);
			}
			if (Loadout.QuaternaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[3] = UpdateWeapon(Loadout.QuaternaryWeaponSetup.Value);
			}
			if (Loadout.QuinaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[4] = UpdateWeapon(Loadout.QuinaryWeaponSetup.Value);
			}
			if (Loadout.SenaryWeaponSetup.HasValue)
			{
				IsWeaponSelectable[5] = UpdateWeapon(Loadout.SenaryWeaponSetup.Value);
			}
		}
	}

	private bool UpdateWeapon(WeaponAIInfo rWeaponSetup, bool bCheckFriendlyFire = false)
	{
		WeaponAIInfo? rCurrentWeaponSetup;
		bool bCanSelect;
		bool bCanShoot;
		bool bSecondaryGunner;
		if (ThisAiData.SecondaryGunner && rWeaponSetup.WeaponOwner == WeaponOwnership.SecondaryGunner)
		{
			rCurrentWeaponSetup = LastWeaponSelectedGunner;
			bCanSelect = CanSelectWeapon(Gunner, rWeaponSetup, bCheckFriendlyFire);
			bCanShoot = bCanSelect && rCurrentWeaponSetup?.Weapon == rWeaponSetup.Weapon && CanShootWeapon(Gunner);
			bSecondaryGunner = true;
		}
		else
		{
			rCurrentWeaponSetup = LastWeaponSelected;
			bCanSelect = CanSelectWeapon(Driver, rWeaponSetup, bCheckFriendlyFire);
			bCanShoot = bCanSelect && rCurrentWeaponSetup?.Weapon == rWeaponSetup.Weapon && CanShootWeapon(Driver);
			bSecondaryGunner = false;
		}
		base.Vehicle.SetWeaponRestrictedAmmo(rWeaponSetup.WeaponIndex, bCanShoot ? (-1) : 0);
		if (rCurrentWeaponSetup?.Weapon == rWeaponSetup.Weapon)
		{
			SetShooterParameters(rWeaponSetup, bCanShoot, bSecondaryGunner);
		}
		return bCanSelect;
	}

	private bool CanSelectWeapon(Ped pShooter, WeaponAIInfo rWeaponInfo, bool bCheckFriendlyFire)
	{
		if (!pShooter.IsHealthy())
		{
			return false;
		}
		if (!pShooter.IsSittingInVehicle(base.Vehicle))
		{
			return false;
		}
		Ped pTarget = pShooter.GetBestCombatTarget();
		if (pTarget.IsUsable())
		{
			if (rWeaponInfo.DisallowShootOnVehicleTarget || rWeaponInfo.DisallowShootOnFootTarget)
			{
				if (pTarget.IsSittingInVehicle())
				{
					if (rWeaponInfo.DisallowShootOnVehicleTarget)
					{
						return false;
					}
				}
				else if (rWeaponInfo.DisallowShootOnFootTarget)
				{
					return false;
				}
			}
			if (rWeaponInfo.DisallowShootAtThisWantedLevelAndLower > 0)
			{
				Spawned spawned = Spawned;
				if ((spawned == null || !spawned.Options.IgnoreAllDispatchRules) && pTarget.IsPlayer && Me.WantedLevel <= rWeaponInfo.DisallowShootAtThisWantedLevelAndLower)
				{
					return false;
				}
			}
			float fDistanceFromTarget = pShooter.Position.DistanceTo(pTarget.Position);
			if ((rWeaponInfo.EnhancedFriendlyFireAvoidance & bCheckFriendlyFire) && fDistanceFromTarget < 10f)
			{
				return false;
			}
			if (fDistanceFromTarget > GetWeaponRange(rWeaponInfo, pShooter, pTarget))
			{
				return false;
			}
			if (rWeaponInfo.EnhancedFriendlyFireAvoidance & bCheckFriendlyFire)
			{
				Ped[] nearbyPeds = World.GetNearbyPeds(pTarget, 10f);
				foreach (Ped ped in nearbyPeds)
				{
					if (ShouldAvoidThisTarget(ped, pShooter, pTarget, rWeaponInfo))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	private bool CanShootWeapon(Ped pShooter)
	{
		if (!pShooter.IsHealthy())
		{
			return false;
		}
		CSingleTargetInfo pTargetInfo = pShooter.GetTargetting()?.BestTarget;
		Ped pTarget = pTargetInfo?.Entity as Ped;
		if (!pTarget.IsHealthy())
		{
			return false;
		}
		if (pTargetInfo == null || !pTargetInfo.AreWhereaboutsKnown())
		{
			return false;
		}
		if (pTarget.IsPlayer)
		{
			if (Me.IsArrested)
			{
				return false;
			}
			if (Me.IgnoredByPolice || Me.IgnoredByEveryone)
			{
				return false;
			}
		}
		return true;
	}

	protected void SetWeapon(WeaponAIInfo? weapon, bool bCanSelectWeapon)
	{
		if (!weapon.HasValue)
		{
			return;
		}
		bool bGunner = false;
		Ped pShooter = Driver;
		WeaponAIInfo weaponSetup = weapon.Value;
		if (weaponSetup.WeaponOwner == WeaponOwnership.SecondaryGunner)
		{
			bGunner = true;
			pShooter = Gunner;
			if (!pShooter.IsUsable())
			{
				return;
			}
		}
		bool num;
		if (!bGunner)
		{
			if (LastWeaponSelected.HasValue)
			{
				if (!bCanSelectWeapon)
				{
					return;
				}
				if (LastWeaponSelected?.Weapon == weaponSetup.Weapon)
				{
					num = pShooter.VehicleWeapon != weaponSetup.Weapon;
					goto IL_011f;
				}
			}
		}
		else if (LastWeaponSelectedGunner.HasValue)
		{
			if (!bCanSelectWeapon)
			{
				return;
			}
			if (LastWeaponSelectedGunner?.Weapon == weaponSetup.Weapon)
			{
				num = pShooter.VehicleWeapon != weaponSetup.Weapon;
				goto IL_011f;
			}
		}
		goto IL_0124;
		IL_011f:
		if (!num)
		{
			return;
		}
		goto IL_0124;
		IL_0124:
		pShooter.CanSwitchWeapons = true;
		pShooter.VehicleWeapon = weaponSetup.Weapon;
		pShooter.CanSwitchWeapons = false;
		if (pShooter.GetResetFlag(PedResetFlagToggles.EquippedWeaponChanged))
		{
			pShooter.FiringPattern = weaponSetup.FiringPattern;
			Log.Write(Log.Level.VERBOSE, this, $"Switched to this weapon: {weaponSetup.Weapon}");
			if (bGunner)
			{
				LastWeaponSelectedGunner = weaponSetup;
			}
			else
			{
				LastWeaponSelected = weaponSetup;
			}
		}
		else
		{
			Log.Write(Log.Level.VERBOSE, this, $"Failed to switch to this weapon: {weaponSetup.Weapon}");
		}
	}

	protected void SetShooterParameters(WeaponAIInfo weaponSetup, bool bCanShootWeapon, bool bGunner = false)
	{
		Ped pShooter = (bGunner ? Gunner : Driver);
		if (!pShooter.IsUsable())
		{
			return;
		}
		if (bCanShootWeapon)
		{
			pShooter.GetIntelligence()?.BlockCopVariablesUpdate();
			if (!(bGunner ? (LastWeaponShotGunner?.Weapon != weaponSetup.Weapon) : (LastWeaponShot?.Weapon != weaponSetup.Weapon)))
			{
				return;
			}
			Log.Write(Log.Level.VERBOSE, this, "Configuring Weapon Parameters...");
			if (pShooter.VehicleWeapon != weaponSetup.Weapon)
			{
				pShooter.CanSwitchWeapons = true;
				pShooter.VehicleWeapon = weaponSetup.Weapon;
				pShooter.CanSwitchWeapons = false;
				if (pShooter.GetResetFlag(PedResetFlagToggles.EquippedWeaponChanged))
				{
					pShooter.FiringPattern = weaponSetup.FiringPattern;
					Log.Write(Log.Level.VERBOSE, this, "Weapon reselected");
				}
				else
				{
					Log.Write(Log.Level.VERBOSE, this, "Failed to reselect weapon!");
				}
			}
			pShooter.SeeingRange = GetWeaponRange(weaponSetup, pShooter);
			pShooter.ShootRate = Math.Max(Math.Min(weaponSetup.ShootRate, 1000), 0);
			pShooter.Accuracy = Math.Max(Math.Min(weaponSetup.Accuracy, 100), 0);
			pShooter.SetCombatAttribute(CombatAttributes.CanLeaveVehicle, activeSkill: true);
			if (bGunner)
			{
				LastWeaponShotGunner = weaponSetup;
			}
			else
			{
				LastWeaponShot = weaponSetup;
			}
			if (SixStarResponse.Settings.Debug && SixStarResponse.Settings.LogPrintLevel == Log.Level.VERBOSE)
			{
				Log.Write(Log.Level.VERBOSE, this, $"Weapon Chosen: {weaponSetup.Weapon}");
				Log.Write(Log.Level.VERBOSE, this, $"Weapon Selected: {(int)pShooter.VehicleWeapon}");
				Log.Write(Log.Level.VERBOSE, this, $"Seeing Range: {pShooter.SeeingRange}");
				Log.Write(Log.Level.VERBOSE, this, $"Accuracy: {pShooter.Accuracy}");
				Log.Write(Log.Level.VERBOSE, this, $"Firing Pattern: {pShooter.FiringPattern}");
			}
		}
		else
		{
			if (bGunner)
			{
				LastWeaponShotGunner = null;
			}
			else
			{
				LastWeaponShot = null;
			}
			pShooter.GetIntelligence()?.UnblockCopVariablesUpdate();
		}
	}

	protected virtual void ReleaseVehicle(bool force = true)
	{
		if (!force && ReleasedVehicle)
		{
			return;
		}
		ReleasedVehicle = true;
		Vehicle vehicle = base.Vehicle;
		if ((object)vehicle != null && vehicle.SetPopulationType(EntityPopulationType.RandomAmbient) && force && base.Vehicle.HandlingData.VehicleWeaponHandlingData != null)
		{
			for (int i = 0; i < base.Vehicle.HandlingData.VehicleWeaponHandlingData.WeaponHash.Length; i++)
			{
				base.Vehicle.SetWeaponRestrictedAmmo(i, -1);
			}
		}
	}

	protected virtual void ReleaseOccupant(Ped ped, bool force = false)
	{
		if (!ReleasedOccupants.Add(ped))
		{
			return;
		}
		if ((object)ped != null && ped.SetPopulationType(EntityPopulationType.RandomAmbient))
		{
			ped.BlockPermanentEvents = false;
			ped.CanSwitchWeapons = true;
			ped.FiringPattern = FiringPattern.BurstFire;
			ped.GetIntelligence()?.UnblockCopVariablesUpdate();
			ped.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockon, value: false);
			ped.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockForVehiclePedInside, value: false);
		}
		if (ped == Driver)
		{
			bool bSirenStatus = false;
			if (!force)
			{
				bSirenStatus = base.Vehicle.IsSirenActive;
			}
			AbortFSM();
			LastWeaponShot = null;
			LastWeaponSelected = null;
			UnsetDriverAttributes();
			if (!force)
			{
				base.Vehicle.IsSirenActive = bSirenStatus;
			}
		}
		if (ped == Gunner)
		{
			LastWeaponShotGunner = null;
			LastWeaponSelectedGunner = null;
		}
	}

	public override void Abort()
	{
		Abort();
	}

	private void Abort(bool force = true)
	{
		base.Abort();
		ResetDefaultTaskIfNecessary(bLeavingVehicle: true);
		ReleaseVehicle();
		ReleaseOccupant(Driver, force: true);
		ReleaseOccupant(Gunner, force: true);
		if (WasSpawnedIn)
		{
			Spawned.AIManager = null;
		}
		_Dispose = true;
		Log.Write(Log.Level.VERBOSE, this, "Abort requested - Forced: " + force);
	}

	protected bool CanUpdate()
	{
		if (Dispose)
		{
			return false;
		}
		if (!base.Vehicle.IsUsable())
		{
			Abort(force: false);
			Log.Write(Log.Level.VERBOSE, this, "Vehicle no longer exists, deleting");
			return false;
		}
		if (!DoesVehicleHaveAliveOccupants() && !IsVehicleInDriveableState())
		{
			Abort(force: false);
			Log.Write(Log.Level.VERBOSE, this, "Vehicle is no longer driveable, deleting");
			return false;
		}
		Ped pDriver = base.Vehicle.Driver;
		if (pDriver != Driver && pDriver.IsUsable())
		{
			if (!pDriver.IsLawEnforcement() || !pDriver.PopulationType.IsRandom())
			{
				Abort(force: false);
				Log.Write(Log.Level.VERBOSE, this, $"Another ped [{pDriver.Handle}] is driving this vehicle, deleting");
				return false;
			}
			ReleaseOccupant(Driver);
			if (pDriver == Gunner)
			{
				ReleaseOccupant(Gunner);
				Gunner = null;
			}
			Driver = pDriver;
			SetDriverAttributes();
			base.Vehicle.SetConfigFlag(VehicleConfigFlags.CanBeDeletedWithAlivePedsInIt, toggle: false);
			Log.Write(Log.Level.VERBOSE, this, $"New driver has been appointed for this vehicle: {pDriver.Handle}");
		}
		if (Gunner != null)
		{
			Ped pPassenger = base.Vehicle.GetPedOnSeat(VehicleSeat.Passenger);
			if (pPassenger != Gunner)
			{
				ReleaseOccupant(Gunner);
				if (pPassenger.IsHealthy() && pPassenger.IsLawEnforcement() && pPassenger.PopulationType.IsRandom())
				{
					if (pPassenger == Driver)
					{
						ReleaseOccupant(Driver);
						Driver = null;
					}
					Gunner = pPassenger;
					Log.Write(Log.Level.VERBOSE, this, $"New gunner has been appointed for this vehicle: {pPassenger.Handle}");
				}
			}
			else if (!Gunner.IsHealthy() || !Gunner.IsSittingInVehicle(base.Vehicle))
			{
				ReleaseOccupant(Gunner);
			}
			else
			{
				ReleasedOccupants.Remove(Gunner);
			}
		}
		if (!Driver.IsHealthy())
		{
			ReleaseOccupant(Driver);
			ReleaseVehicle(force: false);
			base.Vehicle.SetConfigFlag(VehicleConfigFlags.CanBeDeletedWithAlivePedsInIt, toggle: true);
			Log.Write(Log.Level.VERBOSE, this, $"Driver [{Driver.Handle}] is dead or no longer exists");
			return false;
		}
		if (pDriver != Driver || !Driver.IsSittingInVehicle(base.Vehicle))
		{
			ReleaseOccupant(Driver);
			Log.Write(Log.Level.VERBOSE, this, $"Driver [{Driver.Handle}] is not driving this vehicle");
			return false;
		}
		if (ReleasedOccupants.Remove(Driver))
		{
			SetDriverAttributes();
		}
		return true;
	}

	protected virtual bool ProcessPreUpdate()
	{
		return true;
	}

	protected virtual VehicleTask ChooseNextState()
	{
		if (ShouldFleeFromCombat())
		{
			return VehicleTask.Flee;
		}
		if (ShouldGoToCombat())
		{
			return VehicleTask.Combat;
		}
		if (ShouldSearchForPlayer())
		{
			if (Driver.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: var policeDispatchOrder } && policeDispatchOrder - 6 <= CPoliceOrder.OrderType.PO_ARREST_GOTO_DISPATCH_LOCATION_AS_DRIVER)
			{
				return VehicleTask.Seek;
			}
			return VehicleTask.Search;
		}
		return VehicleTask.Unalerted;
	}

	protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		if (AI_Controller.AIEntities.ContainsKey(Driver))
		{
			return FSM_Return.Continue;
		}
		switch ((VehicleTask)iCurrentState)
		{
		case VehicleTask.Start:
			if (eStateEvent == FSM_Event.OnUpdate)
			{
				Start_OnUpdate();
			}
			break;
		case VehicleTask.Unalerted:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Unalerted_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Unalerted_OnUpdate();
				break;
			}
			break;
		case VehicleTask.Combat:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Combat_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Combat_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Combat_OnExit();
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
		case VehicleTask.Seek:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Search_OnEnter(bGoToLastSeenPosition: true);
				break;
			case FSM_Event.OnUpdate:
				Search_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Search_OnExit();
				break;
			}
			break;
		case VehicleTask.Search:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Search_OnEnter(bGoToLastSeenPosition: false);
				break;
			case FSM_Event.OnUpdate:
				Search_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Search_OnExit();
				break;
			}
			break;
		case VehicleTask.WaitForSearch:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				WaitForSearch_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				WaitForSearch_OnUpdate();
				break;
			}
			break;
		}
		return FSM_Return.Continue;
	}

	protected virtual void Start_OnUpdate()
	{
		if (WasSpawnedIn || (!IsPedUsingAnyScenario(Driver) && Driver.IsSittingInVehicle(base.Vehicle)))
		{
			State = ChooseNextState();
		}
	}

	protected virtual void Unalerted_OnEnter()
	{
		base.Vehicle.IsSirenActive = false;
		ResetDefaultTaskIfNecessary();
		Log.Write(Debug, Log.Level.DEBUG, this, "Wander");
	}

	protected virtual void Unalerted_OnUpdate()
	{
		State = ChooseNextState();
	}

	protected virtual void Combat_OnEnter()
	{
		base.Vehicle.IsSirenActive = true;
		Log.Write(Debug, Log.Level.DEBUG, this, "Attack");
	}

	protected virtual void Combat_OnUpdate()
	{
		State = ChooseNextState();
	}

	protected virtual void Combat_OnExit()
	{
	}

	protected virtual void Flee_OnEnter()
	{
		if (WasSpawnedIn)
		{
			Spawned.CanRespawn = false;
		}
		base.Vehicle.IsSirenActive = false;
		base.Vehicle.SetPopulationType(EntityPopulationType.RandomAmbient);
		base.Vehicle.SetConfigFlag(VehicleConfigFlags.CanBeDeletedWithAlivePedsInIt, toggle: true);
	}

	protected virtual void Flee_OnUpdate()
	{
		if (!Driver.IsInCombat)
		{
			KeepAliveTargettingForPed(Driver);
		}
		State = ChooseNextState();
	}

	protected virtual void Flee_OnExit()
	{
		LastFleeFromCombatReason = string.Empty;
		base.Vehicle.SetConfigFlag(VehicleConfigFlags.CanBeDeletedWithAlivePedsInIt, toggle: false);
	}

	protected virtual void Search_OnEnter(bool bGoToLastSeenPosition)
	{
		if (!bGoToLastSeenPosition && Driver.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: var policeDispatchOrder } pOrder && policeDispatchOrder - 6 <= CPoliceOrder.OrderType.PO_ARREST_GOTO_DISPATCH_LOCATION_AS_DRIVER)
		{
			pOrder.PoliceDispatchOrder = CPoliceOrder.OrderType.PO_WANTED_SEARCH_FOR_PED_IN_VEHICLE;
		}
		base.Vehicle.IsSirenActive = true;
	}

	protected virtual void Search_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextState();
		if ((uint)(eNextState - 2) > 1u)
		{
			State = eNextState;
		}
		else
		{
			if (Driver.CurrentScriptTaskStatus == ScriptTaskStatus.WaitingToStart)
			{
				return;
			}
			if (Driver.TaskSequenceProgress != 0)
			{
				if (State == VehicleTask.Search)
				{
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
				else
				{
					State = VehicleTask.Search;
				}
			}
			else
			{
				if (State != VehicleTask.Seek)
				{
					return;
				}
				if (UseOrderDispatchLocation && Driver.GetIntelligence()?.GetOrder() is CPoliceOrder pOrder)
				{
					bool bCheckDispatchLocation = false;
					CPoliceOrder.OrderType policeDispatchOrder = pOrder.PoliceDispatchOrder;
					if (policeDispatchOrder - 6 <= CPoliceOrder.OrderType.PO_ARREST_GOTO_DISPATCH_LOCATION_AS_DRIVER)
					{
						bCheckDispatchLocation = true;
					}
					if (bCheckDispatchLocation && pOrder.DispatchLocation != CurrentDispatchLocation)
					{
						FlagsFSM |= FSM_Flags.RestartCurrentState;
					}
				}
				else if (Me.WantedSearchCenterPosition.DistanceTo2D(CurrentDispatchLocation) > 150f)
				{
					FlagsFSM |= FSM_Flags.RestartCurrentState;
				}
			}
		}
	}

	protected virtual void Search_OnExit()
	{
	}

	protected virtual void WaitForSearch_OnEnter()
	{
		base.Vehicle.IsSirenActive = true;
	}

	protected virtual void WaitForSearch_OnUpdate()
	{
		VehicleTask eNextState = ChooseNextState();
		if ((uint)(eNextState - 2) > 1u)
		{
			State = eNextState;
		}
		else if (base.GameTimeInStateFSM >= 2000)
		{
			State = VehicleTask.Search;
		}
	}

	private void PhaseUpdate()
	{
		int iGameTime = Time.Current;
		if (iGameTime >= LastTimePhaseHasBeenUpdated + TimeBetweenPhaseUpdates)
		{
			Phase = (Phase + 1) % MaxPhase;
			LastTimePhaseHasBeenUpdated = iGameTime;
		}
	}

	protected override void FrameUpdate()
	{
		PhaseUpdate();
	}

	protected sealed override void UpdateAI()
	{
		if (ProcessPreUpdate())
		{
			if (!CanUpdate())
			{
				AbortFSM();
			}
			else if (!base.HasTerminated)
			{
				UpdateFSM();
			}
		}
	}

	public virtual void CreateOrdersForPedsInsideVehicle()
	{
		SpawnQueue.CreateOrdersForPedsInsideVehicle(base.Vehicle, bAllowSwatOrders: false);
	}
}
