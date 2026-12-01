using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using SixStar.Enums;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public abstract class AircraftAI : SSRVehicleAI
{
	private static readonly WeaponAsset FlareAsset = WeaponHash.FlareGun;

	private static readonly Model FlareRound = "w_pi_flaregun_shell";

	protected readonly Model VehicleModel;

	private readonly HashSet<Ped> PedsAffectedByCountermeasures = new HashSet<Ped>();

	private int FlareSetRemainingToFire;

	private int LastFlareSetFiredTime = -1;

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

	protected override string Name => "Aircraft";

	protected virtual int FleeFlightHeight => 50;

	protected virtual float FleeCruiseSpeed => 40f;

	private int MaxCountermeasures => ThisAiData.Countermeasures;

	private int Countermeasures
	{
		get
		{
			return base.Vehicle.CountermeasureAmmoCount;
		}
		set
		{
			base.Vehicle.CountermeasureAmmoCount = Math.Max(Math.Min(value, MaxCountermeasures), 0);
		}
	}

	protected virtual int FlareSetPerCountermeasure => 0;

	protected virtual float MaxCountermeasureRange => 200f;

	protected virtual int CountermeasureCooldown => 3000;

	protected virtual int FlareSetCooldown => 800;

	protected AircraftAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		VehicleModel = vehicle.Model;
		if (base.WasSpawnedIn && FlareRound.IsInCdImage)
		{
			RestockCountermeasures();
		}
		base.Driver.SetDecisionMaker(DecisionMakerTypeHash.Swat);
	}

	protected override void ReleaseOccupant(Ped ped, bool force = false)
	{
		base.ReleaseOccupant(ped, force);
		if (!(ped == base.Driver))
		{
			return;
		}
		LastFlareSetFiredTime = -1;
		FlareSetRemainingToFire = 0;
		foreach (Ped pPed in PedsAffectedByCountermeasures)
		{
			if (pPed.IsUsable())
			{
				pPed.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockon, value: false);
				pPed.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockForVehiclePedInside, value: false);
			}
		}
		PedsAffectedByCountermeasures.Clear();
	}

	protected override bool ShouldFleeDueToResponseType(ResponseFlags flags)
	{
		if (!base.ShouldFleeDueToResponseType(flags))
		{
			return false;
		}
		ResponseSpeed speed = flags.Speed;
		if ((uint)(speed - 3) <= 1u)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		ResponseHeight height = flags.Height;
		if ((uint)(height - 3) <= 1u)
		{
			LastFleeFromCombatReason = string.Empty;
			return false;
		}
		LastFleeFromCombatReason = "Target is not in a Plane/Helicopter and it's not in Air";
		return true;
	}

	public void RestockCountermeasures()
	{
		Countermeasures = MaxCountermeasures;
	}

	protected void ManageCountermeasures()
	{
		if (!base.Vehicle.IsAlive())
		{
			FlareSetRemainingToFire = 0;
			return;
		}
		int iGameTime = Game.GameTime;
		if (FlareSetRemainingToFire <= 0 && FlareSetPerCountermeasure > 0 && Countermeasures > 0 && iGameTime > LastFlareSetFiredTime + CountermeasureCooldown && ScanForIncomingMissiles())
		{
			Countermeasures--;
			FlareSetRemainingToFire = FlareSetPerCountermeasure;
			Log.Write(Debug, Log.Level.DEBUG, this, "Missile incoming!");
		}
		if (FlareSetRemainingToFire > 0 && iGameTime > LastFlareSetFiredTime + FlareSetCooldown && FireFlareSet())
		{
			FlareSetRemainingToFire--;
			LastFlareSetFiredTime = iGameTime;
		}
		if (iGameTime <= LastFlareSetFiredTime + CountermeasureCooldown)
		{
			foreach (Ped pPed in base.Vehicle.GetOccupants())
			{
				if (PedsAffectedByCountermeasures.Add(pPed))
				{
					pPed.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockon, value: true);
					pPed.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockForVehiclePedInside, value: true);
				}
			}
			return;
		}
		foreach (Ped pPed2 in PedsAffectedByCountermeasures)
		{
			if (pPed2.IsUsable())
			{
				pPed2.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockon, value: false);
				pPed2.SetConfigFlag(PedConfigFlagToggles.DisableHomingMissileLockForVehiclePedInside, value: false);
			}
		}
		PedsAffectedByCountermeasures.Clear();
	}

	protected virtual bool FireFlareSet()
	{
		if (!StreamingController.Request(FlareRound))
		{
			return false;
		}
		for (uint i = 0u; i < 4; i++)
		{
			Vector3 offsetPosition = base.Vehicle.GetOffsetPosition(CalculateFlareStartOffset(VehicleModel, i));
			Vector3 end = base.Vehicle.GetOffsetPosition(CalculateFlareEndOffset(i));
			World.ShootSingleBulletIgnoreEntityNew(offsetPosition, end, 0, FlareAsset, base.Driver, perfectAccuracy: true, createTraceVfx: true, allowRumble: true, -1f, null, forceCreateNewProjectileObject: false, disablePlayerCoverStartAdjustment: false, null, freezeProjectileWaitingOnCollision: true);
		}
		Audio.PlaySoundFromEntityAndForget(base.Vehicle, "flares_released", "DLC_SM_Countermeasures_Sounds");
		return true;
	}

	private bool ScanForIncomingMissiles()
	{
		ProjectileRocket[] nearbyRocketProjectiles = World.GetNearbyRocketProjectiles(base.Vehicle.Position, MaxCountermeasureRange);
		foreach (ProjectileRocket pRocket in nearbyRocketProjectiles)
		{
			if (pRocket.Target != base.Vehicle)
			{
				continue;
			}
			Entity pOwnerEntity = pRocket.OwnerEntity;
			if (pOwnerEntity is Vehicle pOwnerVehicle)
			{
				pOwnerEntity = pOwnerVehicle.Driver;
			}
			Ped pOwner = pOwnerEntity as Ped;
			if (pOwner.IsHealthy())
			{
				if (!base.Driver.BlockPermanentEvents && !base.Driver.IsInCombat)
				{
					base.Driver.Task.Combat(pOwner);
				}
				base.Driver.RegisterThreat(pOwner);
			}
			return true;
		}
		return false;
	}

	private static Vector3 CalculateFlareStartOffset(Model model, uint index)
	{
		Vector3 position = Vector3.Zero;
		switch ((VehicleHash)model.Hash)
		{
		case VehicleHash.Hunter:
		case VehicleHash.Akula:
			switch (index)
			{
			case 0u:
				position.X = -1f;
				break;
			case 1u:
				position.X = -0.5f;
				break;
			case 2u:
				position.X = 0.5f;
				break;
			case 3u:
				position.X = 1f;
				break;
			}
			break;
		case VehicleHash.Havok:
			switch (index)
			{
			case 0u:
				position.X = 1.5f;
				break;
			case 1u:
				position.X = 0.5f;
				break;
			case 2u:
				position.X = -0.5f;
				break;
			case 3u:
				position.X = -1.5f;
				break;
			}
			break;
		case VehicleHash.Avenger:
		case VehicleHash.Volatol:
			switch (index)
			{
			case 0u:
				position.X = -4f;
				break;
			case 1u:
				position.X = -3f;
				break;
			case 2u:
				position.X = 3f;
				break;
			case 3u:
				position.X = 4f;
				break;
			}
			break;
		case VehicleHash.Thruster:
			switch (index)
			{
			case 0u:
				position.X = 1f;
				break;
			case 1u:
				position.X = 0.5f;
				break;
			case 2u:
				position.X = -0.5f;
				break;
			case 3u:
				position.X = -1f;
				break;
			}
			break;
		default:
			switch (index)
			{
			case 0u:
				position.X = -3f;
				break;
			case 1u:
				position.X = -1.5f;
				break;
			case 2u:
				position.X = 1.5f;
				break;
			case 3u:
				position.X = 3f;
				break;
			}
			break;
		}
		switch ((VehicleHash)model.Hash)
		{
		case VehicleHash.Avenger:
		case VehicleHash.AlphaZ1:
		case VehicleHash.Howard:
		case VehicleHash.Mogul:
		case VehicleHash.Cuban800:
		case VehicleHash.Bombushka:
		case VehicleHash.Volatol:
		case VehicleHash.Tula:
			position.Y = 3f;
			break;
		case VehicleHash.Pyro:
		case VehicleHash.Nokota:
			position.Y = -0.8f;
			break;
		case VehicleHash.Havok:
		case VehicleHash.Microlight:
		case VehicleHash.Lazer:
		case VehicleHash.Seabreeze:
		case VehicleHash.Alkonost:
		case VehicleHash.Raiju:
		case VehicleHash.Thruster:
			position.Y = 1f;
			break;
		case VehicleHash.Hunter:
		case VehicleHash.Akula:
			position.Y = 4f;
			break;
		}
		switch ((VehicleHash)model.Hash)
		{
		case VehicleHash.Starling:
		case VehicleHash.AlphaZ1:
		case VehicleHash.Pyro:
		case VehicleHash.Howard:
		case VehicleHash.Rogue:
		case VehicleHash.Mogul:
		case VehicleHash.Cuban800:
		case VehicleHash.Seabreeze:
		case VehicleHash.Nokota:
		case VehicleHash.Molotok:
			position.Z = -0.3f;
			break;
		case VehicleHash.Avenger:
		case VehicleHash.Bombushka:
		case VehicleHash.Tula:
			position.Z = 2f;
			break;
		case VehicleHash.Microlight:
			position.Z = 3f;
			break;
		}
		return position;
	}

	private static Vector3 CalculateFlareEndOffset(uint index)
	{
		index %= 4;
		return index switch
		{
			0u => new Vector3(-6f, -4f, -0.2f), 
			1u => new Vector3(-3f, -4f, -0.2f), 
			2u => new Vector3(3f, -4f, -0.2f), 
			3u => new Vector3(6f, -4f, -0.2f), 
			_ => Vector3.Zero, 
		};
	}

	protected virtual int ComputeFleeingFlightHeight(Vector3 vPosition)
	{
		return Math.Max((int)(vPosition.Z - vPosition.ApproxTopZ()), FleeFlightHeight);
	}

	protected virtual float ComputeFleeingCruiseSpeed(Vehicle vehicle)
	{
		return Math.Max(vehicle.MaxFlatVelocity() * 0.9f, FleeCruiseSpeed);
	}
}
