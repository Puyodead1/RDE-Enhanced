using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using SixStar.AI.Definitions;
using SixStar.Helpers;

namespace SixStar.Objects;

public class Spawned : IComparable<Spawned>
{
	private class SortBySpawnTimeHelper : IComparer<Spawned>
	{
		public int Compare(Spawned x, Spawned y)
		{
			int result = x.CreateAt.CompareTo(y.CreateAt);
			if (result != 0)
			{
				return result;
			}
			return x.CompareTo(y);
		}
	}

	public struct SpawnOptions
	{
		public Ped PedsCombatTarget;

		public VehicleAIInfo? VehicleAIOverride;

		public Action<Spawned> OnSpawned;

		public bool PedsCanDriveby;

		public bool PedsApplyAIBlip;

		public bool PedsNeverLoseTarget;

		public bool PedsWontBehaveLikeLaw;

		public bool IgnoreAllDispatchRules;

		public bool WontInfluenceWantedLevel;

		public bool AllowDispatchForNonWantedPeds;

		public bool RegisterTargetOnlyIfNotWanted;

		public void ApplyAttributesForVehicle(Vehicle vehicle)
		{
			if (WontInfluenceWantedLevel)
			{
				vehicle.SetConfigFlag(VehicleConfigFlags.InfluenceWantedLevel, toggle: false);
			}
		}

		public void ApplyAttributesForPed(Ped pPed, bool bAllowCombatTask)
		{
			bool bAddToTest = false;
			if (PedsApplyAIBlip)
			{
				pPed.SetAIBlip(toggle: true);
				pPed.SetAIBlipForcedOn(toggle: true);
				pPed.SetAIBlipCone(toggle: false);
			}
			if (PedsNeverLoseTarget)
			{
				pPed.TargetLossResponse = TargetLossResponse.NeverLoseTarget;
			}
			if (PedsCanDriveby)
			{
				pPed.SetCombatAttribute(CombatAttributes.CanDoDrivebys, activeSkill: true);
			}
			if (PedsWontBehaveLikeLaw)
			{
				bAddToTest = true;
				pPed.SetConfigFlag(PedConfigFlagToggles.DontBehaveLikeLaw, value: true);
			}
			if (AllowDispatchForNonWantedPeds)
			{
				bAddToTest = true;
				pPed.SetConfigFlag(PedConfigFlagToggles.CanAttackNonWantedPlayerAsLaw, value: true);
			}
			if (WontInfluenceWantedLevel)
			{
				pPed.SetConfigFlag(PedConfigFlagToggles.DontInfluenceWantedLevel, value: true);
			}
			if (PedsCombatTarget.IsUsable() && (!RegisterTargetOnlyIfNotWanted || PedsCombatTarget != Me.Ped || !Me.IsWanted))
			{
				pPed.RegisterThreat(PedsCombatTarget);
				if (bAllowCombatTask)
				{
					pPed.Task.Combat(PedsCombatTarget);
				}
			}
		}
	}

	public readonly GUID Guid;

	public readonly string VehicleName;

	public readonly VehicleSpawnInfo VInfo;

	public readonly VehicleGroup VSpawn;

	public readonly VehicleSpawnLimit VSpawnLimits;

	public readonly LocationVehicleGroup Lvg;

	public int CreateAt;

	public bool CanBeDeleted = true;

	public bool CanBeDeletedFast = true;

	public bool IsSpawning;

	public bool HasSpawned;

	public bool IsDespawning;

	public bool HasDespawned;

	public const int MaxRespawns = 3;

	public readonly int RespawnCount;

	public bool CanRespawn = true;

	public const int MaxRetries = 5;

	public int RetryCount;

	public bool IgnoreLimits;

	public IEntityAI AIManager;

	public SpawnOptions Options;

	public readonly Incident Incident;

	public readonly Incident.SpawnType IncidentSpawnType;

	public Vehicle Vehicle;

	public Dictionary<Ped, PedSpawnInfo> PassengersInfo = new Dictionary<Ped, PedSpawnInfo>();

	public bool AIVehicle => AIManager != null;

	public bool DispatchedForPlayer => Incident == null;

	public ICollection<Ped> Passengers => PassengersInfo.Keys;

	public Dictionary<VehicleSeat, PedSpawnInfo> PassengersSpawnInfo { get; private set; }

	public Spawned(VehicleSpawnInfo vInfo, int iCreateAt, VehicleGroup vSpawn = null, VehicleSpawnLimit vLimits = null, LocationVehicleGroup lvg = null, Incident incident = null, Incident.SpawnType incidentSpawnType = Incident.SpawnType.Standard)
	{
		Guid = GUID.Create();
		CreateAt = iCreateAt;
		Lvg = lvg;
		VInfo = vInfo;
		VSpawn = vSpawn;
		VSpawnLimits = vLimits;
		VehicleName = vInfo.Name?.ToLowerInvariant();
		Incident = incident;
		IncidentSpawnType = incidentSpawnType;
	}

	public Spawned(Spawned s, int iCreateAt)
		: this(s.VInfo, iCreateAt, s.VSpawn, s.VSpawnLimits, s.Lvg, s.Incident, s.IncidentSpawnType)
	{
		Guid = s.Guid;
		RespawnCount = s.RespawnCount + 1;
		PassengersSpawnInfo = s.PassengersSpawnInfo;
	}

	public static IComparer<Spawned> GetSpawnTimeComparer()
	{
		return new SortBySpawnTimeHelper();
	}

	public bool RequestModels(out bool bIsReadyToBeSpawned, int iModelStreamTime = 5000)
	{
		bIsReadyToBeSpawned = false;
		if (!VInfo.Model.IsInCdImage)
		{
			Log.Write(true, Log.Level.ERROR, this, "Vehicle model " + VInfo.Name + " is not showing in the game files! Check your game files!");
			return false;
		}
		HashSet<Model> pPassengerModels = new HashSet<Model>();
		if (PassengersSpawnInfo == null)
		{
			Dictionary<VehicleSeat, PedSpawnInfo> pPassengersSpawnInfo = VInfo.GeneratePassengerSpawns();
			if (pPassengersSpawnInfo.Count == 0)
			{
				Log.Write(true, Log.Level.ERROR, this, "Vehicle selected " + VInfo.Name + " cannot be spawned because there are no passenger peds assigned to it!");
				return false;
			}
			bool bOneOrMoreModelsDoNotExist = false;
			foreach (PedSpawnInfo rPedSpawnInfo in pPassengersSpawnInfo.Values)
			{
				if (pPassengerModels.Add(rPedSpawnInfo.Model) && !rPedSpawnInfo.Model.IsInCdImage)
				{
					bOneOrMoreModelsDoNotExist = true;
					Log.Write(true, Log.Level.ERROR, this, "Ped model " + rPedSpawnInfo.ModelName + " is not showing in the game files! Check your game files!");
				}
			}
			if (bOneOrMoreModelsDoNotExist)
			{
				Log.Write(Log.Level.ERROR, this, "Vehicle selected " + VInfo.Name + " cannot be spawned because one or mroe passenger ped models do not exist!");
				return false;
			}
			PassengersSpawnInfo = pPassengersSpawnInfo;
		}
		else
		{
			foreach (PedSpawnInfo value in PassengersSpawnInfo.Values)
			{
				pPassengerModels.Add(value.Model);
			}
		}
		bIsReadyToBeSpawned = true;
		if (!StreamingController.Request(VInfo.Model, iModelStreamTime))
		{
			bIsReadyToBeSpawned = false;
			Log.Write(Log.Level.DEBUG, this, VInfo.Name + " has not been loaded yet! Requesting...");
		}
		ref readonly CrClipDictionary? k9Animation = ref VInfo.K9Animation;
		if (k9Animation.HasValue && k9Animation.GetValueOrDefault().Exists && !StreamingController.Request(VInfo.K9Animation.Value, iModelStreamTime))
		{
			bIsReadyToBeSpawned = false;
			Log.Write(Log.Level.DEBUG, this, $"{VInfo.K9Animation.Value} have not been loaded yet! Requesting...");
		}
		foreach (Model rModel in pPassengerModels)
		{
			if (!StreamingController.Request(rModel, iModelStreamTime))
			{
				bIsReadyToBeSpawned = false;
				Log.Write(Log.Level.DEBUG, this, (PassengersSpawnInfo.Values.FirstOrDefault((PedSpawnInfo p) => p.Model == rModel).ModelName ?? rModel.ToString()) + " has not been loaded yet! Requesting...");
			}
		}
		return true;
	}

	public void RemoveVehicle()
	{
		if (Passengers != null)
		{
			foreach (Ped item in Passengers.Where((Ped p) => p.IsUsable() && p.IsInVehicle(Vehicle)))
			{
				item.RemoveEntity();
			}
		}
		Vehicle?.RemoveEntity();
	}

	public void RemoveEntities()
	{
		if (Passengers != null)
		{
			foreach (Ped passenger in Passengers)
			{
				passenger.RemoveEntity();
			}
		}
		Vehicle?.RemoveEntity();
	}

	public void ReleaseEntities()
	{
		if (Passengers != null)
		{
			foreach (Ped passenger in Passengers)
			{
				passenger.SetPopulationType(EntityPopulationType.RandomAmbient);
			}
		}
		Vehicle?.SetPopulationType(EntityPopulationType.RandomAmbient);
	}

	public int CompareTo(Spawned other)
	{
		return Guid.ID.CompareTo(other.Guid.ID);
	}

	public override bool Equals(object obj)
	{
		if (obj is Spawned s)
		{
			return s.Guid == Guid;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Guid.GetHashCode();
	}

	public override string ToString()
	{
		string str = "Spawn-" + Guid.ToString();
		for (int i = 0; i < RespawnCount; i++)
		{
			str += "R";
		}
		return str;
	}
}
