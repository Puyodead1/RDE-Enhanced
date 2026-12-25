using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Enums;

namespace SixStar.Objects;

public class Incident
{
	public enum SpawnType
	{
		Standard,
		PoliceHelicopter,
		SwatHelicopter
	}

	private static readonly VehicleGroupSpawnInfo PoliceHeliSpawnInfo = new VehicleGroupSpawnInfo
	{
		MinQueue = 1,
		MaxQueue = 1,
		MinSpawn = 45,
		MaxSpawn = 60,
		MaxRespawn = 45,
		MinRespawn = 60,
		MinDistance = 250,
		MaxDistance = 250
	};

	private static readonly VehicleGroupSpawnInfo SwatHeliSpawnInfo = new VehicleGroupSpawnInfo
	{
		MinQueue = 1,
		MaxQueue = 1,
		MinSpawn = 60,
		MaxSpawn = 75,
		MaxRespawn = 60,
		MinRespawn = 75,
		MinDistance = 250,
		MaxDistance = 250
	};

	private static readonly int[] HiddenEvasionTimes = new int[5] { 0, 5000, 10000, 15000, 20000 };

	public static int PoliceHeliWantedLevel = 3;

	public static int SwatHeliWantedLevel = 4;

	public static int DriveByWantedLevel = 4;

	public static int DriveByWantedLevelHeli = 0;

	public readonly List<Spawned> UnitsDispatched = new List<Spawned>();

	public readonly List<Spawned> PoliceHeliDispatched = new List<Spawned>();

	public readonly List<Spawned> SwatHeliDispatched = new List<Spawned>();

	public readonly HashSet<Ped> Cops = new HashSet<Ped>();

	public readonly HashSet<Ped> Enemies = new HashSet<Ped>();

	public int WantedLevel;

	public Vector3 Location = Vector3.Zero;

	public LocationDispatch ActiveDispatch = LocationDispatch.Default;

	public int CopsKilled;

	public bool CopsInCombat;

	public bool CopsAreSearching;

	public bool OutsideWantedRadius;

	public int LastSeenTime;

	public Vector3 LastSeenPosition = Vector3.Zero;

	public int UnitsSpawnedCount => UnitsDispatched.Where((Spawned s) => s.HasSpawned && !s.HasDespawned).Count();

	public int PoliceHeliSpawnedCount => PoliceHeliDispatched.Where((Spawned s) => s.HasSpawned && !s.HasDespawned).Count();

	public int SwatHeliSpawnedCount => SwatHeliDispatched.Where((Spawned s) => s.HasSpawned && !s.HasDespawned).Count();

	public bool DriveBysAuthorized
	{
		get
		{
			if (DriveByWantedLevel >= 0)
			{
				return WantedLevel >= DriveByWantedLevel;
			}
			return false;
		}
	}

	public bool DriveBysAuthorizedHeli
	{
		get
		{
			if (DriveByWantedLevelHeli >= 0)
			{
				return WantedLevel >= DriveByWantedLevelHeli;
			}
			return false;
		}
	}

	public bool AboutToLoseWanted
	{
		get
		{
			if (OutsideWantedRadius)
			{
				return Time.Current > LastSeenTime + HiddenEvasionTimes[Math.Max(Math.Min(WantedLevel, 5) - 1, 0)];
			}
			return false;
		}
	}

	public Incident(Vector3 location, int wantedLvl = 1)
	{
		Location = location;
		WantedLevel = wantedLvl;
		CopsKilled = IncidentManager.GetWantedLevelKillThreshold(wantedLvl);
		LastSeenTime = Time.Current;
		LastSeenPosition = location;
	}

	public void UpdateActiveDispatch(string sZoneName, ResponseFlags rResponseFlags, ResponseWanted eResponseWanted)
	{
		LocationDispatch rCurrentDispatch = new LocationDispatch(sZoneName, rResponseFlags, eResponseWanted);
		if (ActiveDispatch == rCurrentDispatch)
		{
			return;
		}
		if (!Storage.LocationConfigDictionary.TryGetValue(sZoneName, out var rLocationConfig))
		{
			Log.Write(print: true, Log.Level.ERROR, "IncidentManager", "Location " + sZoneName + " does not exist!");
			return;
		}
		if (!rLocationConfig.WantedResponse.TryGetValue(rResponseFlags, out var rSituationalResponse))
		{
			Log.Write(print: true, Log.Level.ERROR, "IncidentManager", $"({rResponseFlags.Weight}, {rResponseFlags.Height}, {rResponseFlags.Speed}) not found in {rLocationConfig.Name}");
			return;
		}
		if (!rSituationalResponse.Response.TryGetValue(eResponseWanted, out var rWantedResponse))
		{
			Log.Write(print: true, Log.Level.ERROR, "IncidentManager", $"{eResponseWanted} not found in {rLocationConfig.Name}");
			return;
		}
		Log.Write(Log.Level.DEBUG, "IncidentManager", $"Class has been changed to {rCurrentDispatch.Zone.ToUpperInvariant()} | {eResponseWanted} | {rResponseFlags}");
		foreach (LocationVehicleGroup value in rWantedResponse.PoliceDispatch.Values)
		{
			value.NewMax();
		}
		ActiveDispatch = rCurrentDispatch;
		ActiveDispatch.WantedResponse = rWantedResponse;
		ActiveDispatch.EmergencyResponse = rLocationConfig.Emergency;
	}

	public Spawned CreateSpawnQueueItem()
	{
		if (WantedLevel <= 0)
		{
			return null;
		}
		if (Enemies.Count == 0)
		{
			return null;
		}
		if (OutsideWantedRadius)
		{
			return null;
		}
		Spawned item = null;
		if (WantedLevel >= PoliceHeliWantedLevel && Math.Max(PoliceHeliDispatched.Count, (Native.GetNumberOfResourcesAssignedToWantedLvl(DispatchType.DT_PoliceHelicopter) + 2) / 3) < PoliceHeliSpawnInfo.MaxQueue)
		{
			item = CreateHelicopterSpawnItem(SpawnType.PoliceHelicopter);
			if (item != null)
			{
				PoliceHeliDispatched.Add(item);
				return item;
			}
		}
		if (WantedLevel >= SwatHeliWantedLevel && Math.Max(SwatHeliDispatched.Count, (Native.GetNumberOfResourcesAssignedToWantedLvl(DispatchType.DT_SwatHelicopter) + 4) / 5) < SwatHeliSpawnInfo.MaxQueue)
		{
			item = CreateHelicopterSpawnItem(SpawnType.SwatHelicopter);
			if (item != null)
			{
				SwatHeliDispatched.Add(item);
				return item;
			}
		}
		int iReducedAmount = ((WantedLevel < 3) ? Math.Max(Cops.Count / 2 - (WantedLevel - 1), 0) : 0);
		if (Math.Max(UnitsDispatched.Count, SixStarResponse.CurrentlySpawned - PoliceHeliSpawnedCount - SwatHeliSpawnedCount) < ActiveDispatch.WantedResponse.PoliceDispatch.Values.Sum((LocationVehicleGroup lvg) => lvg.ActualMax) - iReducedAmount)
		{
			item = CreateStandardSpawnItem();
			if (item != null)
			{
				UnitsDispatched.Add(item);
			}
		}
		return item;
	}

	private Spawned CreateStandardSpawnItem()
	{
		try
		{
			VehicleGroup vSpawner = SpawnQueue.GetRandomVehicleGroups(ActiveDispatch.WantedResponse.PoliceDispatch.Values, out var lvg);
			if (vSpawner == null || vSpawner.Vehicles.Count <= 0)
			{
				return null;
			}
			Tuple<VehicleSpawnInfo, VehicleSpawnLimit> vehicleGroup = vSpawner.Vehicles.RandomElement();
			int createAt = SpawnQueue.CalculateSpawnTime(lvg.SpawnInfo, respawn: false);
			Spawned spawned = new Spawned(vehicleGroup.Item1, createAt, vSpawner, vehicleGroup.Item2, lvg, this);
			if (!SpawnQueue.CanSpawnQueuedItem(spawned))
			{
				return null;
			}
			return spawned;
		}
		catch (Exception ex)
		{
			Log.Write(print: true, Log.Level.ERROR, "IncidentManager", ex.ToString());
			return null;
		}
	}

	private Spawned CreateHelicopterSpawnItem(SpawnType type)
	{
		VehicleGroupSpawnInfo spawnInfo;
		IEnumerable<DispatchGroup> dispatchGroups;
		switch (type)
		{
		case SpawnType.PoliceHelicopter:
			spawnInfo = PoliceHeliSpawnInfo;
			dispatchGroups = ActiveDispatch.WantedResponse.PoliceHelicopter;
			break;
		case SpawnType.SwatHelicopter:
			spawnInfo = SwatHeliSpawnInfo;
			dispatchGroups = ActiveDispatch.WantedResponse.SwatHelicopter;
			break;
		default:
			return null;
		}
		var candidates = dispatchGroups.Select(group =>
			DispatchVehicleSelection.AvailableVehicles(group.VehicleInfos, DispatchVehicleSelection.IsAvailable))
			.Where(vehicles => vehicles.Length > 0).ToArray();
		if (candidates.Length == 0)
			return null;
		VehicleSpawnInfo vInfo = candidates.RandomElement().RandomElement();
		int createAt = SpawnQueue.CalculateSpawnTime(spawnInfo, respawn: false);
		Spawned spawned = new Spawned(vInfo, createAt, null, null, null, this, type);
		if (!SpawnQueue.CanSpawnQueuedItem(spawned))
		{
			return null;
		}
		return spawned;
	}
}
