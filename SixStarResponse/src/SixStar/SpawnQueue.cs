using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using SixStar.AI;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar;

public class SpawnQueue : Script
{
	private const int MinSpaceInPoolsForSpawn = 10;

	private const int TimeBetweenSpawnAttempts = 2;

	private static readonly Queue<int> SpawnTimes = new Queue<int>();

	private static readonly SortedSet<Spawned> Queue = new SortedSet<Spawned>(Spawned.GetSpawnTimeComparer());

	public static Spawned CurrentlySpawningItem = null;

	private static CPoliceOrder.OrderType DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;

	private static CPoliceOrder.OrderType PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;

	public static bool CurrentlySpawning => CurrentlySpawningItem != null;

	public static int CurrentlyInSpawnQueue => Queue.Count;

	public static bool IsQueueEmpty => Queue.Count == 0;

	public SpawnQueue()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
		base.Interval = 50;
		Log.Write(Log.Level.DEBUG, "SpawnQueue", $"SpawnQueue Thread: Initialized. Interval: {base.Interval}ms");
	}

	private void OnAbort(object sender, EventArgs e)
	{
		Log.Write(Log.Level.ERROR, "SpawnQueue", "Aborted = true");
		ClearSpawnQueue();
	}

	private void OnTick(object sender, EventArgs e)
	{
		SpawnQueueMonitor();
	}

	public static void ClearSpawnQueue(bool onlyPlayerItems = false, bool enqueueSpawnTimes = false)
	{
		if (enqueueSpawnTimes)
		{
			SpawnTimes.Clear();
		}
		foreach (Spawned s in Queue.ToList())
		{
			if (!s.Options.IgnoreAllDispatchRules && (!onlyPlayerItems || s.DispatchedForPlayer))
			{
				if (enqueueSpawnTimes)
				{
					SpawnTimes.Enqueue(s.CreateAt);
				}
				s.DeleteImmediately();
				s.VSpawn?.ClearSpawns();
				Queue.Remove(s);
			}
		}
	}

	public static bool AddToSpawnQueue(Spawned pSpawned)
	{
		if (pSpawned == null)
		{
			return false;
		}
		if (EntityMonitor.SpawnedVehicles.ContainsKey(pSpawned.Guid))
		{
			Log.Write(print: true, Log.Level.ERROR, "AddToSpawnQueue", $"{pSpawned} cannot be added because an item with the same GUID already exists...");
			pSpawned.DeleteImmediately();
			return false;
		}
		if (CurrentlySpawningItem == pSpawned)
		{
			pSpawned.RetryCount++;
			pSpawned.CreateAt = CalculateSpawnTime(2000, retry: true);
		}
		if (!pSpawned.RequestModels(out var _, pSpawned.CreateAt - Time.Current + 2000))
		{
			Log.Write(Log.Level.WARN, "AddToSpawnQueue", $"{pSpawned} cannot be added to the SpawnQueue because one or more models do not exist...");
			pSpawned.DeleteImmediately();
			return false;
		}
		if (Queue.Add(pSpawned))
		{
			pSpawned.IsSpawning = true;
			pSpawned.VSpawn?.AddSpawn(pSpawned);
			Log.Write(Log.Level.DEBUG, "AddToSpawnQueue", string.Format("[{0}]: Added a {1} {2} to spawn at {3}", pSpawned, pSpawned.VehicleName, (pSpawned.VSpawn != null) ? ("from VGroup " + pSpawned.VSpawn?.Tag) : "", pSpawned.CreateAt));
			return true;
		}
		Log.Write(print: true, Log.Level.ERROR, "AddToSpawnQueue", $"{pSpawned} cannot be added to the SpawnQueue...");
		pSpawned.DeleteImmediately();
		return false;
	}

	public static Spawned CreateSpawnQueueItem(bool bIsRespawn = false, bool bIgnoreSpawnChecks = false)
	{
		return CreateSpawnQueueItem(SixStarResponse.ActiveDispatch.WantedResponse.PoliceDispatch.Values, bIsRespawn, bIgnoreSpawnChecks);
	}

	public static Spawned CreateSpawnQueueItem(IEnumerable<LocationVehicleGroup> pLocationVehicleGroupList, bool bIsRespawn, bool bIgnoreSpawnChecks = false)
	{
		try
		{
			if (!bIgnoreSpawnChecks && !CanCreateNewItemForPlayer())
			{
				return null;
			}
			VehicleGroup vSpawner = GetRandomVehicleGroups(pLocationVehicleGroupList, out var pLocationVehicleGroup);
			if (vSpawner == null || vSpawner.Vehicles.Count <= 0)
			{
				return null;
			}
			Tuple<VehicleSpawnInfo, VehicleSpawnLimit> vehicleGroup = vSpawner.Vehicles.RandomElement();
			return new Spawned(vehicleGroup.Item1, CalculateSpawnTime(pLocationVehicleGroup.SpawnInfo, bIsRespawn), vSpawner, vehicleGroup.Item2, pLocationVehicleGroup);
		}
		catch (Exception ex)
		{
			Log.Write(print: true, Log.Level.ERROR, "SpawnQueue", ex.ToString());
		}
		return null;
	}

	public static Spawned CreateSpawnQueueItem(Spawned pRespawnItem, bool bIgnoreSpawnChecks = false)
	{
		try
		{
			if (pRespawnItem?.Lvg == null)
			{
				return null;
			}
			if (!bIgnoreSpawnChecks && !CanCreateNewItemForPlayer())
			{
				return null;
			}
			return new Spawned(pRespawnItem, CalculateSpawnTime(pRespawnItem.Lvg.SpawnInfo, respawn: true));
		}
		catch (Exception ex)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateSpawnQueueItem", ex.ToString());
		}
		return null;
	}

	public static Spawned CreateIncidentSpawnItem(bool bIgnoreSpawnChecks = false)
	{
		try
		{
			if (!bIgnoreSpawnChecks && !CanCreateNewItemForIncident())
			{
				return null;
			}
			return IncidentManager.GetSpawnItemFromIncident();
		}
		catch (Exception ex)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateIncidentSpawnItem", ex.ToString());
		}
		return null;
	}

	private static void SpawnQueueMonitor()
	{
		Log.Write(Log.Level.VERBOSE, "SpawnQueueMonitor", $"Queue count: {Queue.Count}, currently spawning: {CurrentlySpawning} current time = {Time.Current}");
		if (Queue.Count == 0)
		{
			return;
		}
		Spawned spawnitem = Queue.First();
		Log.Write(Log.Level.VERBOSE, "SpawnQueueMonitor", $"{spawnitem}: {spawnitem.VSpawn?.Tag ?? spawnitem.VehicleName}, Delete? {spawnitem.IsDespawning || spawnitem.HasDespawned}, CreateAt {spawnitem.CreateAt}");
		if (spawnitem.IsDespawning || spawnitem.HasDespawned)
		{
			Queue.Remove(spawnitem);
		}
		else
		{
			if (CurrentlySpawning || spawnitem.CreateAt > Time.Current)
			{
				return;
			}
			if (Queue.Remove(spawnitem))
			{
				spawnitem.IsSpawning = false;
				CurrentlySpawningItem = spawnitem;
				if (!SpawnQueuedItemNow(spawnitem))
				{
					spawnitem.DeleteImmediately();
				}
				else if (!spawnitem.HasSpawned)
				{
					spawnitem.RemoveEntities();
				}
			}
			CurrentlySpawningItem = null;
			DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
			PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
		}
	}

	private static bool SpawnQueuedItemNow(Spawned s)
	{
		try
		{
			if (SixStarResponse.ScriptDisabled)
			{
				return false;
			}
			if (!CanSpawnQueuedItem(s))
			{
				return false;
			}
			if (EntityMonitor.SpawnedVehicles.ContainsKey(s.Guid))
			{
				Log.Write(true, Log.Level.ERROR, s, "An item with the same GUID was already spawned!");
				return false;
			}
			Log.Write(Log.Level.DEBUG, s, $"Spawning a {s.VInfo.Name} now, Time:{s.CreateAt} Current:{Time.Current} | QueueSize: {Queue.Count}");
			if (!s.RequestModels(out var bIsReadyToBeSpawned))
			{
				Log.Write(Log.Level.WARN, s, "Unable to spawn this item [" + s.VInfo.Name + "], skipping...");
				return false;
			}
			bool bShowFailedSpawnMessages = s.RetryCount == 0;
			if (!bIsReadyToBeSpawned)
			{
				if (s.RetryCount >= 5)
				{
					Log.Write(true, Log.Level.WARN, s, $"Unable to spawn this item [{s.VInfo.Name}] after {s.RetryCount} attempts, skipping...");
					return false;
				}
				Log.Write(bShowFailedSpawnMessages, Log.Level.DEBUG, s, $"This item [{s.VInfo.Name}] is not ready to be spawned, attempts tried {s.RetryCount}. Retrying in {2} seconds...");
				return AddToSpawnQueue(s);
			}
			DispatchType eDispatchType = DispatchType.DT_PoliceAutomobile;
			Dictionary<VehicleSeat, PedSpawnInfo> passengersSpawnInfo = s.PassengersSpawnInfo;
			if (passengersSpawnInfo != null && passengersSpawnInfo.TryGetValue(VehicleSeat.Driver, out var rDriverInfo) && rDriverInfo.Model.GetPedType() == PedType.Swat)
			{
				eDispatchType = DispatchType.DT_SwatAutomobile;
			}
			s.Vehicle = DispatchVehicle(s.VInfo, s.Lvg?.SpawnInfo.MinDistance, s.Lvg?.SpawnInfo.MaxDistance, s.Incident?.Enemies.Where((Ped p) => p.IsHealthy()).GetClosestTo(Me.Position), eDispatchType);
			if (!s.Vehicle.IsUsable())
			{
				if (s.RetryCount >= 5)
				{
					Log.Write(true, Log.Level.WARN, s, $"Unable to spawn vehicle [{s.VInfo.Name}] after {s.RetryCount} attempts, skipping item...");
					return false;
				}
				Log.Write(Log.Level.DEBUG, s, $"Unable to spawn vehicle [{s.VInfo.Name}], attempts tried {s.RetryCount}. Retrying in {2} seconds...");
				return AddToSpawnQueue(s);
			}
			s.PassengersInfo = SpawnPedsInsideVehicle(s.Vehicle, s.VInfo, s.PassengersSpawnInfo);
			if (s.Passengers.Count != s.VInfo.MaxPassengers)
			{
				Log.Write(true, Log.Level.WARN, s, "Unable to spawn one or more peds, skipping...");
				return false;
			}
			s.Options.ApplyAttributesForVehicle(s.Vehicle);
			s.Vehicle.SetPopulationType(EntityPopulationType.Mission);
			Log.Write(Log.Level.VERBOSE, s, $"Passenger Count: {s.Passengers.Count}");
			s.Vehicle.IsSirenActive = s.Vehicle.Type != VehicleType.Automobile && Me.IsWanted;
			s.Vehicle.SetResetAlphaDisabled(toggle: false);
			s.Vehicle.SetResetAlpha(toggle: true);
			bool bInvalidSpawn = false;
			foreach (KeyValuePair<Ped, PedSpawnInfo> rPassengerInfo in s.PassengersInfo)
			{
				Ped ped = rPassengerInfo.Key;
				PedSpawnInfo pinfo = rPassengerInfo.Value;
				if (!ped.IsUsable())
				{
					Log.Write(Log.Level.WARN, s, $"Ped [{ped?.Handle}] doesn't exist!");
					bInvalidSpawn = true;
					break;
				}
				if (!ped.IsInVehicle(s.Vehicle))
				{
					Log.Write(Log.Level.WARN, s, $"Ped [{ped.Handle}] spawned but not in the correct vehicle!");
					bInvalidSpawn = true;
					break;
				}
				Incident.SpawnType incidentSpawnType = s.IncidentSpawnType;
				if ((uint)(incidentSpawnType - 1) <= 1u)
				{
					ped.SetAsLawEnforcement(PedType.Swat, bForced: true);
				}
				VehicleSeat seat = ped.SeatIndex;
				Log.Write(Log.Level.VERBOSE, s, $"Checking ped [{ped.Handle}] inside vehicle [{s.Vehicle.Handle}] on seat {seat}");
				ped.SetPopulationType(EntityPopulationType.RandomAmbient);
				ped.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
				ped.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
				ped.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
				ped.SetConfigFlag(PedConfigFlagToggles.CreatedByDispatch, value: true);
				ped.SetResetAlphaDisabled(toggle: false);
				ped.SetResetAlpha(toggle: true);
				s.Options.ApplyAttributesForPed(ped, bAllowCombatTask: true);
				if (pinfo.Juggernaut)
				{
					Log.Write(Log.Level.VERBOSE, "SpawnQueuedItemNow", $"Ped [{ped.Handle}] is a Juggernaut");
				}
				if (pinfo.K9)
				{
					Log.Write(Log.Level.VERBOSE, "SpawnQueuedItemNow", $"Ped [{ped.Handle}] is a K-9");
					K9_AI.RegisterDog(ped, s.Vehicle.Driver, s.Vehicle, seat, s.VInfo.K9Animation);
				}
			}
			if (bInvalidSpawn)
			{
				Log.Write(true, Log.Level.WARN, s, "One or more passenger didn't spawn correctly, removing and skipping item!");
				return false;
			}
			if (!EntityMonitor.SpawnedVehicles.TryAdd(s.Guid, s))
			{
				Log.Write(true, Log.Level.ERROR, s, "An item with the same GUID was already spawned!");
				return false;
			}
			Log.Write(Log.Level.DEBUG, s, $"{s.VehicleName} [{s.Vehicle.Handle}] was spawned successfully!");
			s.IsSpawning = false;
			s.HasSpawned = true;
			s.CreateAt = Time.Current;
			s.VSpawnLimits?.AddSpawn(s);
			CurrentlySpawningItem = null;
			if (ChooseVehicleAI(s, out var vehAiData) && VehicleAI_Controller.LaunchAI(s.Vehicle, vehAiData, s) && s.AIManager is SSRVehicleAI ai)
			{
				ai.CreateOrdersForPedsInsideVehicle();
			}
			else
			{
				CreateOrdersForPedsInsideVehicle(s.Vehicle);
			}
			if (!s.DispatchedForPlayer)
			{
				Log.Write(Log.Level.VERBOSE, s, "Responding to an incident!");
				IncidentManager.PlayRequestBackupAmbientSpeech();
				Incident.SpawnType incidentSpawnType = s.IncidentSpawnType;
				bool bDriveBysAllowed = (((uint)(incidentSpawnType - 1) > 1u) ? s.Incident.DriveBysAuthorized : s.Incident.DriveBysAuthorizedHeli);
				IEnumerable<Ped> pIncidentEnemies = (from p in s.Incident.Enemies
					where p.IsHealthy()
					orderby RandomNumber.Get()
					select p).Take(8);
				foreach (KeyValuePair<Ped, PedSpawnInfo> rPassengerInfo2 in s.PassengersInfo)
				{
					Ped ped2 = rPassengerInfo2.Key;
					s.Incident.Cops.Add(ped2);
					foreach (Ped pEnemy in pIncidentEnemies)
					{
						ped2.RegisterThreat(pEnemy);
						CSingleTargetInfo pTargetInfo = ped2.GetTargetting()?.FindTarget(pEnemy);
						if (pTargetInfo != null)
						{
							pTargetInfo.LastSeenInVehicle = false;
							pTargetInfo.LastSeenExpirationTimeMs = 0u;
							pTargetInfo.LastDirectionSeenMovingIn = 0f;
						}
					}
					if (!rPassengerInfo2.Value.K9)
					{
						ped2.SetCombatAttribute(CombatAttributes.CanDoDrivebys, bDriveBysAllowed);
						ped2.SetCombatAttribute(CombatAttributes.RestrictInVehicleAimingToCurrentSide, activeSkill: false);
						if (pIncidentEnemies.Any())
						{
							ped2.Task.Combat(pIncidentEnemies.First());
						}
					}
				}
			}
			s.Options.OnSpawned?.Invoke(s);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write(true, Log.Level.ERROR, s, ex.ToString());
		}
		return false;
	}

	private static bool IsLawDispatchEnabled()
	{
		if (!Me.IsPlaying || Me.HasFailedMission)
		{
			return false;
		}
		if (Native.IsCutscenePlaying())
		{
			return false;
		}
		if (!Memory.IsDispatchTypeEnabled(DispatchType.DT_PoliceAutomobile))
		{
			return false;
		}
		return true;
	}

	private static bool IsLawDispatchEnabledForPlayer()
	{
		if (!IsLawDispatchEnabled())
		{
			return false;
		}
		if (!Me.Wanted.DispatchesCopsForPlayer)
		{
			return false;
		}
		return true;
	}

	private static bool IsLawDispatchAllowedForPlayer(bool allowNonWantedDispatch = false)
	{
		if (!allowNonWantedDispatch && !Me.IsWanted)
		{
			return false;
		}
		if (!IsLawDispatchEnabledForPlayer())
		{
			return false;
		}
		return true;
	}

	private static bool IsLawDispatchAllowedForIncident(Incident incident, bool allowNonWantedDispatch = false)
	{
		if (incident != IncidentManager.Incident)
		{
			return false;
		}
		if (!allowNonWantedDispatch)
		{
			if (incident.WantedLevel == 0)
			{
				return false;
			}
			if (incident.Enemies.Count == 0)
			{
				return false;
			}
			if (incident.AboutToLoseWanted)
			{
				return false;
			}
		}
		if (!IsLawDispatchEnabled())
		{
			return false;
		}
		return true;
	}

	private static bool IsLawDispatchAllowedForQueuedItem(Spawned s)
	{
		if (s.Options.IgnoreAllDispatchRules)
		{
			return true;
		}
		if (SixStarResponse.DisableLawDispatch)
		{
			return false;
		}
		if (s.DispatchedForPlayer)
		{
			if (!IsLawDispatchAllowedForPlayer(s.Options.AllowDispatchForNonWantedPeds))
			{
				return false;
			}
		}
		else if (!IsLawDispatchAllowedForIncident(s.Incident, s.Options.AllowDispatchForNonWantedPeds))
		{
			return false;
		}
		return true;
	}

	private static bool CanCreateNewItemForPlayer()
	{
		if (!IsLawDispatchEnabledForPlayer())
		{
			return false;
		}
		if (!CanSpawnNewItemForPlayer())
		{
			return false;
		}
		return true;
	}

	private static bool CanCreateNewItemForIncident()
	{
		if (!IsLawDispatchEnabled())
		{
			return false;
		}
		return true;
	}

	private static bool CanSpawnNewItemForPlayer(bool respawn = false)
	{
		if (HasGlobalLimitBeenReached(Me.WantedLevel, respawn))
		{
			return false;
		}
		if (HasLocalLimitBeenReached(SixStarResponse.ActiveDispatch.WantedResponse, respawn))
		{
			return false;
		}
		return true;
	}

	private static bool HasGlobalLimitBeenReached(int wantedLevel, bool respawn = false)
	{
		int myself = (respawn ? 1 : 0);
		int globalCap = SixStarResponse.GetGlobalCapForWantedLevel(wantedLevel);
		if (SixStarResponse.CurrentlySpawned - myself >= globalCap)
		{
			Log.Write(Log.Level.VERBOSE, "HasGlobalLimitBeenReached", $"Global max for this wanted level has been reached. CurrentlySpawned: {SixStarResponse.CurrentlySpawned} - GlobalMax:{globalCap}");
			return true;
		}
		return false;
	}

	private static bool HasLocalLimitBeenReached(WantedResponse response, bool respawn = false)
	{
		int myself = (respawn ? 1 : 0);
		int localCap = response.PoliceDispatch.Values.Sum((LocationVehicleGroup lvg) => lvg.ActualMax);
		if (SixStarResponse.CurrentlySpawned - myself >= localCap)
		{
			Log.Write(Log.Level.VERBOSE, "HasLocalLimitBeenReached", $"Max vehicles reached. CurrentlySpawned: {SixStarResponse.CurrentlySpawned} - LocalMax: {localCap}");
			return true;
		}
		return false;
	}

	public static bool CanSpawnQueuedItem(Spawned s, bool respawn = false)
	{
		if (!IsWorldCapacityEnoughForNewVehicles())
		{
			return false;
		}
		if (!IsWorldCapacityEnoughForNewPeds(s.VInfo.MaxPassengers))
		{
			return false;
		}
		if (!IsLawDispatchAllowedForQueuedItem(s))
		{
			return false;
		}
		if (s.DispatchedForPlayer && !s.IgnoreLimits && !CanSpawnNewItemForPlayer(respawn))
		{
			return false;
		}
		int myself = (respawn ? 1 : 0);
		if (s.VSpawn?.CurrentlySpawned + s.VSpawn?.CurrentlyInSpawnQueue - myself >= s.Lvg?.ActualMax)
		{
			Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", $"Selected Vgroup {s.VSpawn.Tag}, Currently Spawned {s.VSpawn.CurrentlySpawned} | in Queue {s.VSpawn.CurrentlyInSpawnQueue} | Max Spawns {s.Lvg.ActualMax}");
			Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", "Vehicle group type is maxed out, let's try to get another spawn queue vehicle group:'" + s.Lvg.Group.Tag + "'");
			return false;
		}
		VehicleSpawnLimit vSpawnLimits = s.VSpawnLimits;
		if (vSpawnLimits != null && vSpawnLimits.Limit > 0)
		{
			if (s.VSpawnLimits.CurrentlySpawned - myself >= s.VSpawnLimits.Limit)
			{
				Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", $"Selected Vgroup {s.VSpawn.Tag}, SpawnLimit: Currently Spawned {s.VSpawnLimits.CurrentlySpawned} | SpawnLimit {s.VSpawnLimits.Limit}");
				Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", "SpawnLimit has been reached, let's try to get another spawn queue vehicle group:'" + s.Lvg?.Group.Tag + "'");
				return false;
			}
			if (s.VSpawnLimits.GlobalGroupLimit != null)
			{
				VehicleSpawnLimit.GlobalLimit globallimit = s.VSpawnLimits.GlobalGroupLimit;
				Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", $"Selected Vgroup {s.VSpawn.Tag}, GlobalGroupLimit is {globallimit.CurrentlySpawned}");
				if (globallimit.CurrentlySpawned - myself >= s.VSpawnLimits.Limit)
				{
					Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", $"Selected Vgroup {s.VSpawn.Tag}, GlobalGroupLimit: Currently Spawned {globallimit.CurrentlySpawned} | GlobalGroupLimitType {s.VSpawnLimits.GlobalGroupLimit}");
					Log.Write(Log.Level.VERBOSE, "CanSpawnQueuedItem", "GlobalGroupLimit has been reached, let's try to get another spawn queue vehicle group:'" + s.Lvg?.Group.Tag + "'");
					return false;
				}
			}
		}
		return true;
	}

	public static int CalculateSpawnTime(VehicleGroupSpawnInfo vehSpawnInfo, bool respawn)
	{
		int waitTime = (respawn ? RandomNumber.Get(vehSpawnInfo.MinRespawn * 1000, vehSpawnInfo.MaxRespawn * 1000) : RandomNumber.Get(vehSpawnInfo.MinSpawn * 1000, vehSpawnInfo.MaxSpawn * 1000));
		Log.Write(Log.Level.VERBOSE, "CalculateSpawnTime", $"SpawnMin: {vehSpawnInfo.MinSpawn * 1000}|SpawnMax: {vehSpawnInfo.MaxSpawn * 1000}|RespawnMin: {vehSpawnInfo.MinRespawn * 1000}|RespawnMax: {vehSpawnInfo.MaxRespawn * 1000}|Extracted: {waitTime}");
		return CalculateSpawnTime(waitTime, retry: false, respawn);
	}

	public static int CalculateSpawnTime(int waitTime, bool retry = false, bool respawn = false)
	{
		int spawnTime = Time.FutureFromMilliseconds(waitTime);
		Log.Write(Log.Level.VERBOSE, "CalculateSpawnTime", $"Spawn Time: {spawnTime}");
		if (spawnTime < SixStarResponse.SpawnDelayTimer)
		{
			spawnTime = SixStarResponse.SpawnDelayTimer;
			Log.Write(Log.Level.VERBOSE, "CalculateSpawnTime", $"Delayed Time: {spawnTime}");
		}
		if (!retry && SpawnTimes.Count > 0)
		{
			int cachedTime = SpawnTimes.Dequeue();
			Log.Write(Log.Level.VERBOSE, "CalculateSpawnTime", $"Cached Time: {cachedTime}");
			spawnTime = Math.Min(cachedTime, spawnTime);
		}
		spawnTime = AdjustSpawnTime(spawnTime, 1000, respawn);
		Log.Write(Log.Level.VERBOSE, "CalculateSpawnTime", $"Final Spawn Time: {spawnTime}");
		return spawnTime;
	}

	private static int AdjustSpawnTime(int time, int interval, bool respawn)
	{
		IOrderedEnumerable<int> spawntimes = from s in Queue
			select s.CreateAt into t
			orderby t
			select t;
		IEnumerable<int> closetimes = spawntimes.Where((int t) => Math.Abs(time - t) < interval);
		while (closetimes.Any())
		{
			if (respawn)
			{
				int earlytime = closetimes.Min() - interval;
				if (Time.Current < earlytime)
				{
					time = Math.Min(earlytime, time);
					Log.Write(Log.Level.VERBOSE, "AdjustSpawnTime", $"Earliest Spawn Time from Queue: {time}");
				}
				respawn = false;
			}
			else
			{
				int maxtime = closetimes.Max();
				time = maxtime + interval;
				Log.Write(Log.Level.VERBOSE, "AdjustSpawnTime", $"Latest Spawn Time from Queue: {maxtime}");
			}
			closetimes = spawntimes.Where((int t) => Math.Abs(time - t) < interval);
		}
		return time;
	}

	public static VehicleGroup GetRandomVehicleGroups(IEnumerable<LocationVehicleGroup> locationVGroupDict, out LocationVehicleGroup lvg)
	{
		lvg = null;
		if (locationVGroupDict == null || !locationVGroupDict.Any())
		{
			Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", "Current LocationVGroupList is Empty!");
			return null;
		}
		IEnumerable<LocationVehicleGroup> list = locationVGroupDict.Where((LocationVehicleGroup locationVehicleGroup) => locationVehicleGroup.Group.Vehicles.Count > 0 && locationVehicleGroup.Group.CurrentlySpawned + locationVehicleGroup.Group.CurrentlyInSpawnQueue < locationVehicleGroup.ActualMax);
		if (!list.Any())
		{
			Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", $"No available VSpawns to spawn (all full), Current Time: {Time.Current}");
			foreach (LocationVehicleGroup lg in locationVGroupDict)
			{
				Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", $"VGroup {lg.Group.Tag}, Currently Spawned {lg.Group.CurrentlySpawned} | in Queue {lg.Group.CurrentlyInSpawnQueue} | Max Spawns {lg.ActualMax}");
			}
			return null;
		}
		lvg = list.RandomElement();
		Log.Write(print: true, Log.Level.VERBOSE, "GetRandomVGroup", $"Selected VGroup {lvg.Group.Tag}, Currently Spawned {lvg.Group.CurrentlySpawned} | in Queue {lvg.Group.CurrentlyInSpawnQueue} | Max Spawns {lvg.ActualMax}");
		if (lvg.Group.Vehicles.Count == 0)
		{
			Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", "Selected VGroup " + lvg.Group.Tag + " doesn't contain any vehicles!");
			return null;
		}
		if (lvg.Group.CurrentlySpawned + lvg.Group.CurrentlyInSpawnQueue >= lvg.ActualMax)
		{
			Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", "Vehicle spawn count is maxed out for this group: " + lvg.Group.Tag);
			return null;
		}
		Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", "Selected VGroup " + lvg.Group.Tag + " contains following vehicles:");
		foreach (Tuple<VehicleSpawnInfo, VehicleSpawnLimit> v in lvg.Group.Vehicles.Items)
		{
			Log.Write(Log.Level.VERBOSE, "GetRandomVGroup", v.Item1.Tag ?? "");
		}
		return lvg.Group;
	}

	private static bool ChooseVehicleAI(Spawned s, out VehicleAIInfo vehAiData)
	{
		if (s.Options.VehicleAIOverride.HasValue)
		{
			vehAiData = s.Options.VehicleAIOverride.Value;
			return true;
		}
		if (s.IncidentSpawnType == Incident.SpawnType.Standard && Storage.AIDictionary.TryGetValue(s.Vehicle.Model, out vehAiData))
		{
			if (vehAiData.Type != VehicleAIType.Paratrooper)
			{
				return true;
			}
			if (s.VInfo.ParatrooperAmount > 0)
			{
				WeightedList<PedSpawnInfo> paratrooperPeds = s.VInfo.ParatrooperPeds;
				if (paratrooperPeds != null && paratrooperPeds.Items.Any((PedSpawnInfo pInfo) => pInfo.Model.IsInCdImage))
				{
					return true;
				}
			}
		}
		return VehicleAI_Controller.TryGetDefaultAI(s, out vehAiData);
	}

	private static bool IsWorldCapacityEnoughForNewPeds(int peds = 1)
	{
		if (World.PedCount + peds > World.PedCapacity - 10)
		{
			Log.Write(print: true, Log.Level.WARN, "CreatePed", $"Ped Pool is dangerously low on space! Unable to spawn anymore peds... [{World.PedCount} / {World.PedCapacity}]");
			return false;
		}
		return true;
	}

	private static bool IsWorldCapacityEnoughForNewVehicles(int vehicles = 1)
	{
		if (World.VehicleCount + vehicles > World.VehicleCapacity - 10)
		{
			Log.Write(print: true, Log.Level.WARN, "CreateVehicle", $"Vehicle Pool is dangerously low on space! Unable to spawn anymore vehicles... [{World.VehicleCount} / {World.VehicleCapacity}]");
			return false;
		}
		return true;
	}

	private static bool IsWorldCapacityEnoughForNewProps(int props = 1)
	{
		if (World.PropCount + props > World.PropCapacity - 10)
		{
			Log.Write(print: true, Log.Level.WARN, "CreateProp", $"Prop Pool is dangerously low on space! Unable to spawn anymore props... [{World.PropCount} / {World.PropCapacity}]");
			return false;
		}
		return true;
	}

	public static Ped CreatePed(Model rModel, Vector3 vPosition, float fHeading = 0f)
	{
		if (!vPosition.IsWithinWorldLimits())
		{
			Log.Write(print: true, Log.Level.ERROR, "CreatePed", $"Position {vPosition} is outside the world limits!");
			return null;
		}
		if (!IsWorldCapacityEnoughForNewPeds())
		{
			return null;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreatePed", $"Model {rModel} is not loaded and cannot be spawned!");
			return null;
		}
		if (!rModel.IsPed())
		{
			Log.Write(print: true, Log.Level.ERROR, "CreatePed", $"Model {rModel} is not a Ped!");
			return null;
		}
		if (vPosition == Vector3.Zero)
		{
			Log.Write(print: true, Log.Level.WARN, "CreatePed", "Ped is set to spawn at origin point! Perhaps something went wrong?");
		}
		if (vPosition.Z <= -200f)
		{
			Log.Write(print: true, Log.Level.WARN, "CreatePed", $"Position Z [{vPosition.Z}] is below the valid threshold! Ground Z will be used...");
		}
		Log.Write(Log.Level.VERBOSE, "CreatePed", $"Spawning a new Ped right now! Current Count: {World.PedCount} / {World.PedCapacity}");
		return Entity.FromHandle(Native.Call<int>(Hash.CREATE_PED, new InputArgument[8] { 26, rModel.Hash, vPosition.X, vPosition.Y, vPosition.Z, fHeading, false, false })) as Ped;
	}

	public static Ped CreatePedInsideVehicle(Model rModel, Vehicle pVehicle, VehicleSeat eSeat)
	{
		if (!IsWorldCapacityEnoughForNewPeds())
		{
			return null;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreatePedInsideVehicle", $"Model {rModel} is not loaded and cannot be spawned!");
			return null;
		}
		if (!rModel.IsPed())
		{
			Log.Write(print: true, Log.Level.ERROR, "CreatePedInsideVehicle", $"Model {rModel} is not a Ped!");
			return null;
		}
		Log.Write(Log.Level.VERBOSE, "CreatePedInsideVehicle", $"Spawning a new Ped right now! Current Count: {World.PedCount} / {World.PedCapacity}");
		Ped obj = Entity.FromHandle(Native.Call<int>(Hash.CREATE_PED_INSIDE_VEHICLE, new InputArgument[6] { pVehicle.Handle, 26, rModel.Hash, eSeat, false, false })) as Ped;
		if ((object)obj != null)
		{
			obj.SetIntoVehicle(pVehicle, eSeat);
			return obj;
		}
		return obj;
	}

	public static Prop CreateProp(Model rModel, Vector3 vPosition, bool bDynamic = true)
	{
		if (!vPosition.IsWithinWorldLimits())
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateProp", $"Position {vPosition} is outside the world limits!");
			return null;
		}
		if (!IsWorldCapacityEnoughForNewProps())
		{
			return null;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateProp", $"Model {rModel} is not loaded and cannot be spawned!");
			return null;
		}
		if (vPosition == Vector3.Zero)
		{
			Log.Write(print: true, Log.Level.WARN, "CreateProp", "Prop is set to spawn at origin point! Perhaps something went wrong?");
		}
		if (vPosition.Z <= -200f)
		{
			Log.Write(print: true, Log.Level.WARN, "CreateProp", $"Position Z [{vPosition.Z}] is below the valid threshold! Ground Z will be used...");
		}
		Log.Write(Log.Level.VERBOSE, "CreateProp", $"Spawning a new Prop right now! Current Count: {World.PropCount} / {World.PropCapacity}");
		return Entity.FromHandle(Native.Call<int>(Hash.CREATE_OBJECT, new InputArgument[7] { rModel.Hash, vPosition.X, vPosition.Y, vPosition.Z, false, false, bDynamic })) as Prop;
	}

	public static Vehicle CreateVehicle(Model rModel, Vector3 vPosition, float fHeading = 0f)
	{
		if (!vPosition.IsWithinWorldLimits())
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateVehicle", $"Position {vPosition} is outside the world limits!");
			return null;
		}
		if (!IsWorldCapacityEnoughForNewVehicles())
		{
			return null;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateVehicle", $"Model {rModel} is not loaded and cannot be spawned!");
			return null;
		}
		if (!rModel.IsVehicle)
		{
			Log.Write(print: true, Log.Level.ERROR, "CreateVehicle", $"Model {rModel} is not a Vehicle!");
			return null;
		}
		if (vPosition == Vector3.Zero)
		{
			Log.Write(print: true, Log.Level.WARN, "CreateVehicle", "Vehicle is set to spawn at origin point! Perhaps something went wrong?");
		}
		Log.Write(Log.Level.VERBOSE, "CreateVehicle", $"Spawning a new Vehicle right now! Position: {vPosition} - Current Count: {World.VehicleCount} / {World.VehicleCapacity}");
		return Entity.FromHandle(Native.Call<int>(Hash.CREATE_VEHICLE, new InputArgument[8] { rModel.Hash, vPosition.X, vPosition.Y, vPosition.Z, fHeading, false, false, true })) as Vehicle;
	}

	public static bool TryCreateVehicleFromSpawnHelper(Model rModel, DispatchType eDispatchSpawnType, out Vehicle pNewVehicle)
	{
		pNewVehicle = null;
		if (!IsWorldCapacityEnoughForNewVehicles())
		{
			return false;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.ERROR, "NativeCreateVehicle", $"Model {rModel} is not loaded and cannot be spawned!");
			return false;
		}
		if (!rModel.IsVehicle)
		{
			Log.Write(print: true, Log.Level.ERROR, "NativeCreateVehicle", $"Model {rModel} is not a Vehicle!");
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "NativeCreateVehicle", $"Trying Native Spawn for {rModel} with {eDispatchSpawnType}. Current Count: {World.VehicleCount} / {World.VehicleCapacity}");
		pNewVehicle = Entity.FromHandle(Memory.SpawnDispatchVehicleForPlayerEx(rModel.Hash, eDispatchSpawnType)) as Vehicle;
		if (pNewVehicle.IsUsable())
		{
			Log.Write(Log.Level.DEBUG, "NativeCreateVehicle", $"Spawn successful for {eDispatchSpawnType}.");
			return true;
		}
		Log.Write(print: true, Log.Level.WARN, "NativeCreateVehicle", $"Spawn unsuccessful for {eDispatchSpawnType}!");
		return false;
	}

	public static Vehicle DispatchVehicle(VehicleSpawnInfo rVehicleInfo, float? fMinDistance = null, float? fMaxDistance = null, Ped pTarget = null, DispatchType eDispatchType = DispatchType.DT_PoliceAutomobile)
	{
		Vehicle pNewVehicle = SpawnVehicle(rVehicleInfo, fMinDistance, fMaxDistance, pTarget, eDispatchType);
		if (!pNewVehicle.IsUsable())
		{
			return null;
		}
		Log.Write(Log.Level.DEBUG, "DispatchVehicle", $"{rVehicleInfo.Name} [{pNewVehicle.Handle}] spawned successfully!");
		pNewVehicle.SetPopulationType(EntityPopulationType.Mission);
		pNewVehicle.ApplySpawnInfo(rVehicleInfo);
		pNewVehicle.IsEngineRunning = true;
		pNewVehicle.CanPretendOccupants = false;
		pNewVehicle.PreviouslyOwnedByPlayer = false;
		pNewVehicle.SetConfigFlag(VehicleConfigFlags.WasCreatedByDispatch, toggle: true);
		pNewVehicle.SetConfigFlag(VehicleConfigFlags.RemoveWithEmptyCopOrWreckedVehs, toggle: true);
		if (rVehicleInfo.GunnerSeats.Count > 0)
		{
			GunnerAI_Controller.LaunchVehicleAI(pNewVehicle, rVehicleInfo);
		}
		switch (pNewVehicle.Type)
		{
		case VehicleType.Helicopter:
		case VehicleType.Blimp:
			pNewVehicle.HeliBladesSpeed = 1f;
			pNewVehicle.CanEngineDegrade = false;
			pNewVehicle.LandingGearState = VehicleLandingGearState.Retracted;
			break;
		case VehicleType.Plane:
			pNewVehicle.LodDistance = 1500;
			pNewVehicle.ForwardSpeed = 30f;
			pNewVehicle.CanEngineDegrade = false;
			pNewVehicle.SetBrokenPartsDontAffectAIHandling(toggle: true);
			pNewVehicle.LandingGearState = VehicleLandingGearState.Retracted;
			break;
		}
		return pNewVehicle;
	}

	public static Vehicle SpawnVehicle(VehicleSpawnInfo rVehicleInfo, float? fMinDistance = null, float? fMaxDistance = null, Ped pTarget = null, DispatchType eDispatchType = DispatchType.DT_PoliceAutomobile)
	{
		Model rVehicleModel = rVehicleInfo.Model;
		try
		{
			Log.Write(Log.Level.DEBUG, "SpawnVehicle", "Spawning a new " + rVehicleInfo.Name + " right now!");
			if (!rVehicleModel.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, "SpawnVehicle", "Vehicle model " + rVehicleInfo.Name + " is not showing in the game files! Check your game files!");
				return null;
			}
			if (!rVehicleModel.IsLoaded)
			{
				StreamingController.Request(rVehicleModel);
				Log.Write(Log.Level.DEBUG, "SpawnVehicle", "Vehicle model " + rVehicleInfo.Name + " has been requested but is not loaded yet!");
				return null;
			}
			pTarget = pTarget ?? Me.Ped;
			Vehicle pNewVehicle;
			if (pTarget == Me.Ped && Me.IsWanted)
			{
				if (SixStarResponse.NativeGroundSpawner && rVehicleModel.IsGroundVehicle() && TryCreateVehicleFromSpawnHelper(rVehicleModel, eDispatchType, out pNewVehicle))
				{
					rVehicleModel.RemoveResourceFromMemory();
					return pNewVehicle;
				}
				if (SixStarResponse.NativeBoatSpawner && rVehicleModel.IsBoat() && TryCreateVehicleFromSpawnHelper(rVehicleModel, DispatchType.DT_PoliceBoat, out pNewVehicle))
				{
					rVehicleModel.RemoveResourceFromMemory();
					return pNewVehicle;
				}
			}
			Log.Write(Log.Level.VERBOSE, "SpawnVehicle", "Generating Position for " + rVehicleInfo.Name);
			pNewVehicle = GenerateVehicle(rVehicleModel, fMinDistance ?? 150f, fMaxDistance ?? 250f, pTarget);
			pNewVehicle?.SetPopulationType(EntityPopulationType.RandomAmbient, force: true);
			rVehicleModel.RemoveResourceFromMemory();
			return pNewVehicle;
		}
		catch (Exception text)
		{
			Log.Write(print: true, Log.Level.ERROR, "SpawnVehicle", text);
			rVehicleModel.RemoveResourceFromMemory();
			return null;
		}
	}

	private static Vehicle GenerateVehicle(Model rModel, float fMinDistance, float fMaxDistance, Ped pTarget = null, DispatchType eDispatchType = DispatchType.DT_PoliceAutomobile)
	{
		pTarget = pTarget ?? Me.Ped;
		if (pTarget != Me.Ped)
		{
			fMinDistance = Math.Min(fMinDistance, 250f);
			fMaxDistance = Math.Min(fMaxDistance, 250f);
		}
		else
		{
			fMinDistance = Math.Max(fMinDistance, 250f);
			fMaxDistance = Math.Max(fMaxDistance, 250f);
		}
		Vector3 vTargetPosition = pTarget.Position;
		Log.Write(Log.Level.VERBOSE, "GenerateVehicle", "Current Zone: " + World.GetZoneDisplayName(vTargetPosition).ToUpperInvariant());
		if (rModel.IsAirVehicle())
		{
			bool bIsPlane = rModel.IsPlane;
			float fMinSpawnHeight = (bIsPlane ? 150f : 5f);
			if (Dispatch.FindSpawnPointForAircraft(pTarget, fMinDistance, fMaxDistance, fMinSpawnHeight, 40f, out var vSpawnPosition, out var fSpawnHeading, bIsPlane))
			{
				Vehicle pVehicle = CreateVehicle(rModel, vSpawnPosition, fSpawnHeading);
				if (!pVehicle.IsUsable())
				{
					return null;
				}
				Log.Write(Log.Level.DEBUG, "GenerateVehicle", $"Found valid spawn point for Aircraft: {vSpawnPosition}");
				return pVehicle;
			}
			Log.Write(print: true, Log.Level.WARN, "GenerateVehicle", "Unable to find spawn point for Aircraft...");
			return null;
		}
		if (rModel.IsSubmarine())
		{
			if (Dispatch.FindSpawnPointForSubmarine(pTarget, fMinDistance, fMaxDistance, out var vSpawnPosition2, out var vSpawnHeading))
			{
				Vehicle pVehicle2 = CreateVehicle(rModel, vSpawnPosition2, vSpawnHeading);
				if (!pVehicle2.IsUsable())
				{
					return null;
				}
				Log.Write(Log.Level.DEBUG, "GenerateVehicle", $"Found valid spawn point for Submarine: {vSpawnPosition2}");
				return pVehicle2;
			}
			Log.Write(print: true, Log.Level.WARN, "GenerateVehicle", "Unable to find spawn point for Submarine...");
			return null;
		}
		if (rModel.IsBoat())
		{
			if (Dispatch.FindSpawnPointForBoat(pTarget, fMinDistance, fMaxDistance, out var vSpawnPosition3, out var fSpawnHeading2))
			{
				Vehicle pVehicle3 = CreateVehicle(rModel, vSpawnPosition3, fSpawnHeading2);
				if (!pVehicle3.IsUsable())
				{
					return null;
				}
				Log.Write(Log.Level.DEBUG, "GenerateVehicle", $"Found valid spawn point for Boat: {vSpawnPosition3}");
				return pVehicle3;
			}
			Log.Write(print: true, Log.Level.WARN, "GenerateVehicle", "Unable to find spawn point for Boat...");
			return null;
		}
		if (rModel.IsGroundVehicle())
		{
			if (pTarget == Me.Ped)
			{
				float fDistanceCap = 300f;
				if (Me.IsWanted)
				{
					float fWantedDifficulty = Me.Player.GetWanted()?.Difficulty ?? 1f;
					fDistanceCap = 350f + -50f * Math.Min(fWantedDifficulty, 0.25f) / 0.25f;
				}
				fMinDistance = Math.Max(fMinDistance, fDistanceCap);
				fMaxDistance = Math.Max(fMaxDistance, fDistanceCap);
			}
			if (eDispatchType == DispatchType.DT_PoliceAutomobile && Dispatch.CanSpawnVehicleInFront(pTarget, out var bPulledOver) && Dispatch.FindSpawnPointInFrontForAutomobile(pTarget, fMinDistance, fMaxDistance, bPulledOver, out var mMatrixInFront))
			{
				if (bPulledOver)
				{
					Vector3 vBoundingBoxMax = rModel.Dimensions.frontTopRight;
					Vector3 vPosition = mMatrixInFront.GetD();
					Vector3 vForward = mMatrixInFront.GetB();
					mMatrixInFront.SetD(new Vector3(vPosition.X + vForward.Y * (0f - vBoundingBoxMax.X), vPosition.Y - vForward.X * (0f - vBoundingBoxMax.X), vPosition.Z));
				}
				Vehicle pVehicle4 = CreateVehicle(rModel, mMatrixInFront.GetD(), mMatrixInFront.GetB().ToHeading());
				if (!pVehicle4.IsUsable())
				{
					return null;
				}
				if (bPulledOver)
				{
					DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_WANTED_WAIT_PULLED_OVER_AS_DRIVER;
					PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_WANTED_WAIT_PULLED_OVER_AS_PASSENGER;
				}
				else
				{
					pVehicle4.ForwardSpeed = 10f;
					DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_WANTED_WAIT_CRUISING_AS_DRIVER;
					PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_WANTED_WAIT_CRUISING_AS_PASSENGER;
				}
				Log.Write(Log.Level.DEBUG, "GenerateVehicle", $"Found valid spawn point in front for Ground Vehicle: {mMatrixInFront.GetD()} - Pulled over = {bPulledOver}");
				return pVehicle4;
			}
			if (Dispatch.FindSpawnPointForAutomobile(pTarget, fMinDistance, fMaxDistance, out var mSpawnMatrix))
			{
				Vehicle pVehicle5 = CreateVehicle(rModel, mSpawnMatrix.GetD(), mSpawnMatrix.GetB().ToHeading());
				if (!pVehicle5.IsUsable())
				{
					return null;
				}
				pVehicle5.ForwardSpeed = 10f;
				Log.Write(Log.Level.DEBUG, "GenerateVehicle", $"Found valid spawn point for Ground Vehicle: {mSpawnMatrix.GetD()}");
				return pVehicle5;
			}
			Log.Write(print: true, Log.Level.WARN, "GenerateVehicle", "Unable to find spawn point for Ground Vehicle...");
			return null;
		}
		Log.Write(print: true, Log.Level.ERROR, "GenerateVehicle", "This Model is not of a valid Vehicle Type that can be spawned!");
		return null;
	}

	public static Ped SpawnPedOnSeat(Vehicle pVehicle, VehicleSeat eVehicleSeat, PedSpawnInfo rPedInfo)
	{
		Log.Write(Log.Level.DEBUG, "SpawnPedOnSeat", $"Creating ped {rPedInfo.ModelName} inside vehicle [{pVehicle?.Handle}] on seat {eVehicleSeat}");
		if (!rPedInfo.Model.IsInCdImage)
		{
			Log.Write(print: true, Log.Level.ERROR, "SpawnPedOnSeat", "Ped model " + rPedInfo.ModelName + " is not showing in the game files! Check your game files!");
			return null;
		}
		if (!rPedInfo.Model.IsLoaded)
		{
			StreamingController.Request(rPedInfo.Model);
			Log.Write(Log.Level.DEBUG, "SpawnPedOnSeat", "Ped model " + rPedInfo.ModelName + " has been requested but is not loaded yet!");
			return null;
		}
		Ped pPed = CreatePedInsideVehicle(rPedInfo.Model, pVehicle, eVehicleSeat);
		rPedInfo.Model.RemoveResourceFromMemory();
		if (!pPed.IsUsable())
		{
			Log.Write(Log.Level.WARN, "SpawnPedOnSeat", "Unable to spawn this ped model: " + rPedInfo.ModelName);
			return null;
		}
		pPed.SetPopulationType(EntityPopulationType.RandomAmbient, force: true);
		pPed.ApplySpawnInfo(rPedInfo);
		return pPed;
	}

	public static Dictionary<Ped, PedSpawnInfo> SpawnPedsInsideVehicle(Vehicle pVehicle, VehicleSpawnInfo rVehicleInfo, Dictionary<VehicleSeat, PedSpawnInfo> pPassengerSpawns = null)
	{
		Dictionary<Ped, PedSpawnInfo> pList = new Dictionary<Ped, PedSpawnInfo>(rVehicleInfo.Peds.Count);
		if (!pVehicle.IsUsable())
		{
			return pList;
		}
		Log.Write(Log.Level.VERBOSE, "SpawnPedsInsideVehicle", $"Vehicle [{pVehicle.Handle}]: {rVehicleInfo.Name}");
		Log.Write(Log.Level.VERBOSE, "SpawnPedsInsideVehicle", "Max Passengers: " + rVehicleInfo.MaxPassengers);
		bool bDriverSet = false;
		bool bSpawnFailed = false;
		int iPedSpawnCount = 0;
		int iMaxVehicleSeats = pVehicle.GetMaxCapacity();
		VehicleSeat eLastVehicleSeat = (VehicleSeat)(iMaxVehicleSeats - 2);
		pPassengerSpawns = pPassengerSpawns ?? rVehicleInfo.GeneratePassengerSpawns();
		foreach (KeyValuePair<VehicleSeat, PedSpawnInfo> rPassengerInfo in pPassengerSpawns)
		{
			if (iPedSpawnCount > rVehicleInfo.MaxPassengers)
			{
				break;
			}
			VehicleSeat eVehicleSeat = rPassengerInfo.Key;
			bDriverSet |= eVehicleSeat == VehicleSeat.Driver;
			if (eVehicleSeat > eLastVehicleSeat)
			{
				Log.Write(print: true, Log.Level.ERROR, "SpawnPedsInsideVehicle", $"Seat {eVehicleSeat} is larger than the max number of seats for this vehicle: {rVehicleInfo.Name}");
				Log.Write(Log.Level.ERROR, "SpawnPedsInsideVehicle", $"{rVehicleInfo.Name} - Total number of seats: {iMaxVehicleSeats} - Last seat usable: {iMaxVehicleSeats - 2}");
				continue;
			}
			if (!pVehicle.IsSeatFree(eVehicleSeat))
			{
				Log.Write(Log.Level.DEBUG, "SpawnPedsInsideVehicle", $"{eVehicleSeat} seat isn't free in {rVehicleInfo.Name}");
				continue;
			}
			PedSpawnInfo rPedInfo = rPassengerInfo.Value;
			Ped pPed = SpawnPedOnSeat(pVehicle, eVehicleSeat, rPedInfo);
			if (!pPed.IsUsable())
			{
				Log.Write(Log.Level.DEBUG, "SpawnPedsInsideVehicle", $"Couldn't spawn ped in {eVehicleSeat} seat, skipping...");
				continue;
			}
			if (rPedInfo.K9)
			{
				K9_AI.SetDogInsideVehicle(pPed, pVehicle, eVehicleSeat, rVehicleInfo.K9Animation);
			}
			else
			{
				pPed.SetAsLawEnforcement();
				pPed.TargetLossResponse = TargetLossResponse.SearchForTarget;
			}
			if (!pList.TryAdd(pPed, rPedInfo))
			{
				bSpawnFailed = true;
				Log.Write(Log.Level.ERROR, "SpawnPedsInsideVehicle", $"Failed to add ped [{pPed.Handle}] to list!");
			}
			iPedSpawnCount++;
		}
		if (bSpawnFailed)
		{
			Log.Write(print: true, Log.Level.ERROR, "SpawnPedsInsideVehicle", "Unable to add one or more peds to the spawn list!");
		}
		if (!bDriverSet)
		{
			Log.Write(print: true, Log.Level.ERROR, "SpawnPedsInsideVehicle", "No Driver was specified for this vehicle: " + rVehicleInfo.Name + "). Check ResponseVehicles.xml and make sure seat -1 is assigned!");
		}
		return pList;
	}

	public static void CreateOrdersForPedsInsideVehicle(Vehicle pVehicle, bool bAllowSwatOrders = true)
	{
		if (!Me.IsWanted || !pVehicle.IsUsable())
		{
			DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
			PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
			return;
		}
		bool bAssignOrders = Me.IsWanted;
		bAllowSwatOrders &= pVehicle.IsAutomobile;
		List<Ped> pVehicleOccupants = pVehicle.GetOccupants();
		List<Ped> pSwatGroup = new List<Ped>(bAllowSwatOrders ? pVehicleOccupants.Count : 0);
		foreach (Ped pOccupant in pVehicleOccupants)
		{
			if (!pOccupant.IsHealthy())
			{
				continue;
			}
			bool bSetAsCop = false;
			bool bAssignPoliceOrderOverride = false;
			PedType pedType = pOccupant.PedType;
			if (pedType != PedType.Cop)
			{
				if (pedType == PedType.Swat)
				{
					if (bAllowSwatOrders)
					{
						pSwatGroup.Add(pOccupant);
					}
					else
					{
						bSetAsCop = true;
					}
					goto IL_009e;
				}
				if (pedType != PedType.Army)
				{
					continue;
				}
			}
			bAssignPoliceOrderOverride = true;
			goto IL_009e;
			IL_009e:
			if (!bAssignOrders)
			{
				continue;
			}
			if (bSetAsCop)
			{
				pOccupant.SetAsLawEnforcement(PedType.Cop, bForced: true);
			}
			pOccupant.SetLawEnforcementOrder();
			if (!bAssignPoliceOrderOverride || !(pOccupant.GetIntelligence()?.GetOrder() is CPoliceOrder pOrder))
			{
				continue;
			}
			if (pOccupant.IsDriving())
			{
				if (DriverPoliceOrderOverride != CPoliceOrder.OrderType.PO_NONE)
				{
					pOrder.PoliceDispatchOrder = DriverPoliceOrderOverride;
				}
			}
			else if (PassengerPoliceOrderOverride != CPoliceOrder.OrderType.PO_NONE)
			{
				pOrder.PoliceDispatchOrder = PassengerPoliceOrderOverride;
			}
		}
		pSwatGroup.CreatePedGroup();
		DriverPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
		PassengerPoliceOrderOverride = CPoliceOrder.OrderType.PO_NONE;
	}
}
