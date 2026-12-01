using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.AI;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar;

public class EntityMonitor : Script
{
	public class AmbientMonitor : Script
	{
		private static Model[] PedModels;

		private static Model[] VehicleModels;

		private static List<Ped> PedPoolCached;

		private static List<Vehicle> VehiclePoolCached;

		private const int PoolScanFrameOffset = 5;

		public AmbientMonitor()
		{
			base.Tick += OnTick;
		}

		private void OnTick(object sender, EventArgs e)
		{
			if (!SixStarResponse.ScriptDisabled)
			{
				int frame = Game.FrameCount % 5;
				MonitorAmbientPeds(frame);
				MonitorAmbientVehicles(frame);
			}
		}

		private void MonitorAmbientPeds(int frame)
		{
			PedModels = PedModels ?? Storage.PedSpawnInfoModelDictionary?.Keys.ToArray();
			if (PedModels == null)
			{
				Log.Write(print: true, Log.Level.ERROR, "EntityMonitor", "PedSpawnInfo Database is empty! Please make sure that ResponsePeds.xml is properly installed inside the following directory: ./Grand Theft Auto V/Scripts/SixStarResponse/ . If you don't have this file, please reinstall RDE on a clean game folder without any other mods.");
				base.Interval = 300000;
				return;
			}
			PedPoolCached = ((frame == 0) ? null : PedPoolCached);
			PedPoolCached = PedPoolCached ?? new List<Ped>(World.GetAllPeds(PedModels));
			foreach (Ped ped in ExtractList(PedPoolCached, frame))
			{
				try
				{
					if (ShouldMonitorPed(ped) && Storage.PedSpawnInfoModelDictionary.TryGetValue(ped.Model, out var pinfo))
					{
						if (pinfo.K9 && !AI_Controller.AIEntities.ContainsKey(ped))
						{
							K9_AI.RegisterAmbientDog(ped);
						}
						BlipInfo? binfo = pinfo.BlipInfo;
						if (binfo.HasValue)
						{
							BlipManager.TrackPedBlip(ped, binfo, bDerivativeTrack: false, pinfo.K9);
						}
					}
				}
				catch (Exception text)
				{
					Log.Write(print: true, Log.Level.ERROR, "MonitorPeds", text);
				}
			}
		}

		private void MonitorAmbientVehicles(int frame)
		{
			VehicleModels = VehicleModels ?? Storage.VehicleAmbientMonitor?.Keys.ToArray();
			if (VehicleModels == null)
			{
				Log.Write(print: true, Log.Level.ERROR, "EntityMonitor", "VehicleSpawnInfo Database is empty! Please make sure that ResponseVehicles.xml is properly installed inside the following directory: ./Grand Theft Auto V/Scripts/SixStarResponse/ . If you don't have this file, please reinstall RDE on a clean game folder without any other mods.");
				base.Interval = 300000;
				return;
			}
			VehiclePoolCached = ((frame == 2) ? null : VehiclePoolCached);
			VehiclePoolCached = VehiclePoolCached ?? new List<Vehicle>(World.GetAllVehicles(VehicleModels));
			foreach (Vehicle pVehicle in ExtractList(VehiclePoolCached, frame))
			{
				try
				{
					if (ShouldMonitorVehicle(pVehicle) && Storage.VehicleAmbientMonitor.TryGetValue(pVehicle.Model, out var rVehicleInfo))
					{
						UniversalVehicleMonitor(pVehicle, rVehicleInfo);
					}
				}
				catch (Exception text)
				{
					Log.Write(print: true, Log.Level.ERROR, "EntityMonitor-" + pVehicle?.Handle, text);
				}
			}
		}

		private static List<T> ExtractList<T>(IList<T> list, int index)
		{
			List<T> result = new List<T>(list.Count / 5 + 1);
			for (int i = list.Count - index % 5 - 1; i >= 0; i -= 5)
			{
				result.Add(list[i]);
			}
			return result;
		}

		private static bool ShouldMonitorPed(Ped ped)
		{
			if (ped.IsDeadOrDying())
			{
				return false;
			}
			if (ped.IsPlayer)
			{
				return false;
			}
			Spawned currentlySpawningItem = SpawnQueue.CurrentlySpawningItem;
			if (currentlySpawningItem != null && currentlySpawningItem.Passengers.Contains(ped))
			{
				return false;
			}
			if (ped.GetConfigFlag(PedConfigFlagToggles.CreatedByDispatch))
			{
				return false;
			}
			return true;
		}

		private static bool ShouldMonitorVehicle(Vehicle vehicle)
		{
			if (SpawnQueue.CurrentlySpawningItem?.Vehicle == vehicle)
			{
				return false;
			}
			if (vehicle.GetConfigFlag(VehicleConfigFlags.WasCreatedByDispatch))
			{
				return false;
			}
			return true;
		}
	}

	public class DispatchMonitor : Script
	{
		public DispatchMonitor()
		{
			base.Tick += OnTick;
		}

		private static void OnTick(object sender, EventArgs e)
		{
			if (!SixStarResponse.ScriptDisabled)
			{
				MonitorDispatchEntities();
			}
		}

		private static void MonitorDispatchEntities()
		{
			DispatchRoadblock roadblock;
			while (Memory.GetNextRoadblock(out roadblock))
			{
				try
				{
					if (string.IsNullOrEmpty(roadblock.VehicleSetName))
					{
						Log.Write(print: true, Log.Level.WARN, "DT_PoliceRoadblock", "Found invalid VehicleSetName for " + SixStarResponse.ActiveDispatch.Zone);
						continue;
					}
					Log.Write(print: true, Log.Level.INFO, "DT_PoliceRoadblock", roadblock.VehicleSetName ?? "");
					Roadblocks.AddSpawnRequest(roadblock);
				}
				catch (Exception text)
				{
					Log.Write(print: true, Log.Level.ERROR, "DT_PoliceRoadblock", text);
				}
			}
			DispatchType dispatchType;
			Entity entity;
			string groupTag;
			while (Memory.GetNextDispatchSpawnedEntity(out dispatchType, out entity, out groupTag))
			{
				try
				{
					EntityType entityType = entity.EntityType;
					if (entityType == EntityType.Vehicle)
					{
						Log.Write(true, Log.Level.INFO, dispatchType, groupTag);
					}
					Log.Write(Log.Level.INFO, dispatchType, $"Found {entityType} [{entity.Handle}] from with DispatchGroup tag: {groupTag}");
					if (string.IsNullOrEmpty(groupTag) && dispatchType == DispatchType.DT_PoliceVehicleRequest)
					{
						Ped ped = entity as Ped;
						if (ped == null)
						{
							continue;
						}
						Vehicle vehicle = ped.CurrentVehicle;
						if (vehicle == null || !Storage.VehicleAmbientMonitor.TryGetValue(vehicle.Model, out var vinfo))
						{
							continue;
						}
						foreach (Ped occupant in vehicle.GetOccupants())
						{
							if (vinfo.Peds.TryGetValue(occupant.SeatIndex, out var list))
							{
								Model model = occupant.Model;
								IEnumerable<PedSpawnInfo> pinfos = list.Where((PedSpawnInfo pinf) => pinf.Model == model);
								if (pinfos.Any())
								{
									PedSpawnInfo pinfo = pinfos.RandomElement();
									occupant.ApplySpawnInfo(pinfo);
									ResetDefaultTaskForPed(occupant, dispatchType);
									Log.Write(Log.Level.DEBUG, dispatchType, $"Ped [{ped.Handle}] SpawnInfo Tag: {pinfo.Tag}");
								}
							}
						}
						vehicle.ApplySpawnInfo(vinfo);
						Log.Write(Log.Level.DEBUG, dispatchType, $"Vehicle [{vehicle.Handle}] SpawnInfo Tag: {vinfo.Tag}");
						continue;
					}
					switch (entityType)
					{
					case EntityType.Vehicle:
						ApplySpawnInfoForVehicle(entity as Vehicle, groupTag);
						break;
					case EntityType.Ped:
					{
						Ped ped2 = entity as Ped;
						ApplySpawnInfoForPed(ped2, groupTag, dispatchType);
						ResetDefaultTaskForPed(ped2, dispatchType);
						SpawnedPeds.Add(ped2);
						break;
					}
					}
				}
				catch (Exception text2)
				{
					Log.Write(print: true, Log.Level.ERROR, "MonitorDispatchEntities", text2);
				}
			}
		}

		private static bool PickSpawnInfoForPed(Ped ped, string tag, DispatchType dispatchType, out PedSpawnInfo pinfo)
		{
			pinfo = default(PedSpawnInfo);
			if (string.IsNullOrEmpty(tag))
			{
				return false;
			}
			if (!Storage.DispatchGroupDictionary.TryGetValue(tag, out var group))
			{
				return false;
			}
			bool setPilot = false;
			if (dispatchType == DispatchType.DT_PoliceHelicopter || dispatchType == DispatchType.DT_SwatHelicopter)
			{
				setPilot = ped.IsDriving();
			}
			if (setPilot && group.Pilot.HasValue)
			{
				pinfo = group.Pilot.Value;
				return true;
			}
			if (group.PedInfos.Count == 0)
			{
				return false;
			}
			Model model = ped.Model;
			IEnumerable<PedSpawnInfo> infos = group.PedInfos.Where((PedSpawnInfo i) => i.Model == model);
			if (!infos.Any())
			{
				return false;
			}
			pinfo = infos.RandomElement();
			return true;
		}

		private static bool PickSpawnInfoForVehicle(Vehicle vehicle, string tag, out VehicleSpawnInfo vinfo)
		{
			vinfo = default(VehicleSpawnInfo);
			if (string.IsNullOrEmpty(tag))
			{
				return false;
			}
			if (!Storage.DispatchGroupDictionary.TryGetValue(tag, out var group))
			{
				return false;
			}
			if (group.VehicleInfos.Count == 0)
			{
				return false;
			}
			Model model = vehicle.Model;
			IEnumerable<VehicleSpawnInfo> infos = group.VehicleInfos.Where((VehicleSpawnInfo i) => i.Model == model);
			if (!infos.Any())
			{
				return false;
			}
			vinfo = infos.RandomElement();
			return true;
		}

		private static void ApplySpawnInfoForPed(Ped ped, string tag, DispatchType dispatchType)
		{
			if (!(ped == null) && PickSpawnInfoForPed(ped, tag, dispatchType, out var pinfo))
			{
				ped.ApplySpawnInfo(pinfo);
				Log.Write(Log.Level.VERBOSE, "MonitorDispatchEntities", $"Ped [{ped.Handle}] SpawnInfo Tag: {pinfo.Tag}");
			}
		}

		private static void ApplySpawnInfoForVehicle(Vehicle vehicle, string tag)
		{
			if (!(vehicle == null) && PickSpawnInfoForVehicle(vehicle, tag, out var vinfo))
			{
				vehicle.ApplySpawnInfo(vinfo);
				Log.Write(Log.Level.VERBOSE, "MonitorDispatchEntities", $"Vehicle [{vehicle.Handle}] SpawnInfo Tag: {vinfo.Tag}");
			}
		}

		private static void ResetDefaultTaskForPed(Ped ped, DispatchType dispatchType)
		{
			switch (dispatchType)
			{
			case DispatchType.DT_AmbulanceDepartment:
				if ((object)ped != null)
				{
					DecisionMaker? rDecisionMaker = DecisionMakerTypeHash.Medic;
					ped.SetupPedType(PedType.Medic, null, rDecisionMaker);
				}
				break;
			case DispatchType.DT_FireDepartment:
				if ((object)ped != null)
				{
					DecisionMaker? rDecisionMaker = DecisionMakerTypeHash.Fireman;
					ped.SetupPedType(PedType.Fire, null, rDecisionMaker);
				}
				ped?.GiveWeapon(WeaponHash.FireExtinguisher);
				break;
			case DispatchType.DT_PoliceVehicleRequest:
				ped?.SetAsLawEnforcement(PedType.Cop, bForced: true);
				break;
			case DispatchType.DT_PoliceHelicopter:
			case DispatchType.DT_SwatHelicopter:
				ped?.SetAsLawEnforcement(PedType.Swat, bForced: true);
				break;
			}
		}
	}

	public static readonly ConcurrentDictionary<GUID, Spawned> SpawnedVehicles = new ConcurrentDictionary<GUID, Spawned>();

	public static readonly Dictionary<Vehicle, string> SpawnedDispatchVehicles = new Dictionary<Vehicle, string>();

	public static readonly HashSet<Ped> SpawnedPeds = new HashSet<Ped>();

	private static readonly HashSet<Vehicle> AlreadyCheckedPopCycle = new HashSet<Vehicle>();

	public static float MinDividerDespawnDistForFastDelete = 1.5f;

	public static float MaxDividerDespawnDistForFastDelete = 4f;

	public static float MinDirectionForFastDelete = -0.75f;

	public static float MaxDirectionForFastDelete = -0.5f;

	public static float MinSpeedDiffForFastDelete = 10f;

	public static float MaxSpeedDiffForFastDelete = 50f;

	public static float SpeedToBeConsideredEscapingInVehicle = 10f;

	public static int TimeRequiredForDelete = 20000;

	public static int TimeRequiredForFastDelete = 5000;

	private bool ScanVehicles;

	public EntityMonitor()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
		base.Interval = 500;
		Log.Write(Log.Level.INFO, "EntityMonitor", $"EntityMonitor Thread: Initialized. Interval: {base.Interval}ms");
	}

	private void OnAbort(object sender, EventArgs e)
	{
		Log.Write(Log.Level.ERROR, "EntityMonitor Aborted = ", "true");
		foreach (Spawned value in SpawnedVehicles.Values)
		{
			value.ReleaseEntities();
		}
		SpawnedVehicles.Clear();
		foreach (Ped spawnedPed in SpawnedPeds)
		{
			spawnedPed.SetPopulationType(EntityPopulationType.RandomAmbient);
		}
		SpawnedPeds.Clear();
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (!SixStarResponse.ScriptDisabled)
		{
			ScanVehicles = !ScanVehicles;
			Monitor(ScanVehicles);
		}
	}

	private void Monitor(bool vehicles)
	{
		if (vehicles)
		{
			MonitorVehicles();
		}
		else
		{
			MonitorPeds();
		}
	}

	private void MonitorPeds()
	{
		int spawned = SpawnedPeds.Count;
		foreach (Ped ped in SpawnedPeds.ToList())
		{
			try
			{
				if (!ped.IsHealthy())
				{
					if (SpawnedPeds.Remove(ped))
					{
						ped.SetPopulationType(EntityPopulationType.RandomAmbient);
					}
					Log.Write(Log.Level.VERBOSE, "MonitorPeds", $"Ped [{ped.Handle}] was marked for deletion!");
				}
				else if (ShouldPedLeaveGroup(ped))
				{
					ped.LeaveGroup();
					Log.Write(Log.Level.DEBUG, "FixSwatDespawn", $"Ped [{ped.Handle}] is not running any order, leaving group...");
				}
			}
			catch (Exception text)
			{
				Log.Write(print: true, Log.Level.ERROR, "MonitorPeds", text);
				ped.SetPopulationType(EntityPopulationType.RandomAmbient);
				SpawnedPeds.Remove(ped);
			}
		}
		if (spawned > 0)
		{
			Log.Write(Log.Level.DEBUG, "EntityMonitor", $"{spawned} Spawned Peds were found and monitored");
		}
	}

	private static bool ShouldPedLeaveGroup(Ped ped)
	{
		if (!ped.IsInGroup)
		{
			return false;
		}
		if (ped.PedType != PedType.Swat)
		{
			return false;
		}
		if (ped.IsInVehicle())
		{
			return false;
		}
		CPedIntelligence intelligence = ped.GetIntelligence();
		if (intelligence != null && intelligence.HasOrder())
		{
			return false;
		}
		return true;
	}

	private void MonitorVehicles()
	{
		foreach (Spawned s in SpawnedVehicles.Values)
		{
			try
			{
				UniversalVehicleMonitor(s.Vehicle, s.VInfo, s);
			}
			catch (Exception text)
			{
				Log.Write(print: true, Log.Level.ERROR, "EntityMonitor-" + s, text);
				DeleteQueue.MoveToDeleteQueue(s);
			}
		}
		SpawnedDispatchVehicles.Keys.Where((Vehicle veh) => !veh.IsUsable()).ToList().ForEach(delegate(Vehicle veh)
		{
			SpawnedDispatchVehicles.Remove(veh);
		});
		AlreadyCheckedPopCycle.RemoveWhere((Vehicle x) => !x.IsUsable());
		int spawned = SpawnedVehicles.Count;
		if (spawned > 0)
		{
			Log.Write(Log.Level.DEBUG, "EntityMonitor", $"{spawned} Spawned Vehicles were found and monitored");
		}
	}

	private static void UniversalVehicleMonitor(Vehicle pVehicle, VehicleSpawnInfo rVehicleInfo, Spawned pSpawned = null)
	{
		if (pSpawned == null)
		{
			Ped pDriver;
			if (!pVehicle.IsAlive() || Me.Ped.IsInVehicle(pVehicle) || (!(pDriver = pVehicle.Driver).IsHealthy() && !pVehicle.GetConfigFlag(VehicleConfigFlags.UsingPretendOccupants)))
			{
				if (rVehicleInfo.ModifyPopCycle)
				{
					ExcludeFromPopCycle(pVehicle);
				}
				return;
			}
			if (rVehicleInfo.ModifyPopCycle && AlreadyCheckedPopCycle.Add(pVehicle))
			{
				TryApplyPopCycle(pVehicle, rVehicleInfo);
			}
			if (rVehicleInfo.BlipInfo.HasValue || rVehicleInfo.GunnerBlipInfo.HasValue)
			{
				BlipManager.TrackVehicleBlip(pVehicle, rVehicleInfo);
			}
			TryApplyVehicleAI(pVehicle, pDriver);
		}
		else
		{
			if (DeleteQueue.AlreadyInQueue(pSpawned))
			{
				return;
			}
			string sVehicleName = rVehicleInfo.Name;
			Log.Write(Log.Level.DEBUG, "EntityMonitor/UniversalVehicleMonitor", pSpawned?.ToString() + $" {sVehicleName} [{pVehicle?.Handle}] found in spawn queue");
			bool bDelete = false;
			bool bDeleteImmediately = false;
			bool bRespawnNow = false;
			bool bReplaceNow = false;
			bool bLeaveGroup = false;
			if (!pSpawned.Options.IgnoreAllDispatchRules)
			{
				if (!Me.IsPlaying || Me.HasFailedMission)
				{
					bDelete = true;
					Log.Write(Log.Level.DEBUG, pSpawned, "Player is dead, arrested or failed the mission. Deleting vehicle...");
				}
				else if (Game.IsCutsceneActive)
				{
					bDelete = true;
					Log.Write(Log.Level.DEBUG, pSpawned, "Cutscene is playing or about to play. Deleting vehicle...");
				}
				else if (!pSpawned.Options.AllowDispatchForNonWantedPeds && (pSpawned.DispatchedForPlayer ? (!Me.IsWanted) : (!IncidentManager.HasActiveIncident)))
				{
					bDelete = true;
					Log.Write(Log.Level.DEBUG, pSpawned, "Target is no longer wanted. Deleting vehicle...");
				}
			}
			if (!bDelete)
			{
				bDelete = (bLeaveGroup = ShouldDelete(pVehicle, rVehicleInfo, out bDeleteImmediately, pSpawned));
				if (bDeleteImmediately)
				{
					if (Me.Ped.IsInVehicle() && Me.Speed > SpeedToBeConsideredEscapingInVehicle)
					{
						if (bRespawnNow = ShouldRespawn(pSpawned))
						{
							Log.Write(Log.Level.VERBOSE, pSpawned, $"{sVehicleName} is too far but alive and you're still in its vspawn area, set to respawn if respawned less than {3} times. Respawn count: {pSpawned.RespawnCount}.");
						}
						else if (bReplaceNow = ShouldReplace(pSpawned))
						{
							Log.Write(Log.Level.VERBOSE, pSpawned, sVehicleName + " is too far, is alive but you're not in its vspawn area, spawning from latest queue instead.");
						}
					}
					if (bRespawnNow)
					{
						Log.Write(Log.Level.DEBUG, pSpawned, $"{sVehicleName} [{pVehicle.Handle}] is going to be respawned");
					}
					else if (bReplaceNow)
					{
						Log.Write(Log.Level.DEBUG, pSpawned, $"{sVehicleName} [{pVehicle.Handle}] is going to be deleted and replaced");
					}
					else
					{
						Log.Write(Log.Level.DEBUG, pSpawned, $"{sVehicleName} [{pVehicle.Handle}] is going to be deleted");
					}
				}
			}
			if (!bDelete)
			{
				return;
			}
			if (bDeleteImmediately)
			{
				Log.Write(Log.Level.DEBUG, pSpawned, "Moving Vehicle " + sVehicleName + " to Delete Immediately Queue.");
			}
			else if (bLeaveGroup)
			{
				foreach (Ped ped in pSpawned.Passengers)
				{
					if (!ped.IsInjured && ShouldPedLeaveGroup(ped))
					{
						ped.LeaveGroup();
						Log.Write(Log.Level.DEBUG, "FixSwatDespawn", $"Ped [{ped.Handle}] is not running any order, leaving group...");
					}
				}
				Log.Write(Log.Level.DEBUG, pSpawned, "Moving Vehicle " + sVehicleName + " to Delete Queue.");
			}
			DeleteQueue.MoveToDeleteQueue(pSpawned, bDeleteImmediately);
			if (bRespawnNow)
			{
				SpawnQueue.AddToSpawnQueue(SpawnQueue.CreateSpawnQueueItem(pSpawned));
			}
			else if (bReplaceNow)
			{
				SpawnQueue.AddToSpawnQueue(SpawnQueue.CreateSpawnQueueItem(bIsRespawn: true));
			}
		}
	}

	private static void ExcludeFromPopCycle(Vehicle vehicle)
	{
		AlreadyCheckedPopCycle.Add(vehicle);
	}

	private static void TryApplyPopCycle(Vehicle pVehicle, VehicleSpawnInfo rVehicleInfo)
	{
		if (rVehicleInfo.MaxPassengers <= 1 || (!SixStarResponse.AllowPopcycleWhenWanted && Me.IsWanted) || !pVehicle.IsAlive() || !pVehicle.CanPretendOccupants || !pVehicle.PopulationType.IsRandom() || pVehicle.GetConfigFlag(VehicleConfigFlags.WasCreatedByDispatch) || pVehicle.PassengerCount > 0)
		{
			return;
		}
		Ped pDriver = pVehicle.Driver;
		if (!pDriver.IsHealthy())
		{
			if (pVehicle.GetConfigFlag(VehicleConfigFlags.UsingPretendOccupants))
			{
				AlreadyCheckedPopCycle.Remove(pVehicle);
			}
		}
		else
		{
			if (!pDriver.PopulationType.IsRandom())
			{
				return;
			}
			Model rDriverModel = pDriver.Model;
			HashSet<Model> pedModels = rVehicleInfo.PedModels;
			if (pedModels == null || !pedModels.Contains(rDriverModel) || (GameplayCamera.Position.DistanceTo(pVehicle.Position) < 5f && pVehicle.IsInViewOfPlayer()))
			{
				return;
			}
			Dictionary<Ped, PedSpawnInfo> pPassengersInfo = SpawnQueue.SpawnPedsInsideVehicle(pVehicle, rVehicleInfo, rVehicleInfo.GeneratePassengerSpawns(bPrioritizeAlreadyLoadedModels: true));
			if (pPassengersInfo.Count < rVehicleInfo.MaxPassengers - 1)
			{
				foreach (Ped key in pPassengersInfo.Keys)
				{
					key.RemoveEntity();
				}
				foreach (Model pedModel in rVehicleInfo.PedModels)
				{
					StreamingController.Request(pedModel);
				}
				AlreadyCheckedPopCycle.Remove(pVehicle);
				Log.Write(Log.Level.DEBUG, "CheckPopcycle", $"One or more peds didn't spawn for this vehicle {rVehicleInfo.Name} [{pVehicle?.Handle}], retrying next tick...");
				return;
			}
			foreach (KeyValuePair<Ped, PedSpawnInfo> rPassengerInfo in pPassengersInfo)
			{
				Ped pPed = rPassengerInfo.Key;
				PedSpawnInfo rPedInfo = rPassengerInfo.Value;
				if (!pPed.SetPopulationType(EntityPopulationType.RandomAmbient))
				{
					Log.Write(Log.Level.WARN, "CheckPopcycle", $"Ped [{pPed?.Handle}] failed to spawn!");
					continue;
				}
				if (!pPed.IsInVehicle(pVehicle))
				{
					pPed.RemoveEntity();
					Log.Write(Log.Level.WARN, "CheckPopcycle", $"Ped [{pPed?.Handle}] didn't spawn in the correct vehicle!");
					continue;
				}
				if (rPedInfo.K9)
				{
					K9_AI.RegisterDog(pPed, pDriver, pVehicle, pPed.SeatIndex, rVehicleInfo.K9Animation);
				}
				Log.Write(Log.Level.VERBOSE, "EntityMonitor", $"PopCycle Monitor is adding ped [{pPed?.Handle}] to this vehicle: {rVehicleInfo.Name} [{pVehicle?.Handle}]");
			}
			pVehicle.CanPretendOccupants = false;
			Log.Write(Log.Level.DEBUG, "EntityMonitor", $"PopCycle Monitor found {rVehicleInfo.Name} [{pVehicle?.Handle}] from vinfo {rVehicleInfo.Tag}");
		}
	}

	private static void TryApplyVehicleAI(Vehicle pVehicle, Ped pDriver)
	{
		if (!AI_Controller.AIEntities.ContainsKey(pVehicle) && !SpawnedDispatchVehicles.ContainsKey(pVehicle) && Storage.AIDictionary.TryGetValue(pVehicle.Model, out var rVehicleAIInfo) && rVehicleAIInfo.Type != VehicleAIType.Paratrooper && pDriver.IsLawEnforcement() && pDriver.PopulationType.IsRandom())
		{
			VehicleAI_Controller.LaunchAI(pVehicle, rVehicleAIInfo);
		}
	}

	private static bool ShouldDelete(Vehicle pVehicle, VehicleSpawnInfo rVehicleInfo, out bool bDeleteImmediately, Spawned pSpawned = null)
	{
		bDeleteImmediately = false;
		if (!pVehicle.IsUsable())
		{
			bDeleteImmediately = pSpawned.Passengers.All((Ped p) => !p.Exists());
			Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"Vehicle [{pVehicle?.Handle}] is NOT usable");
			return true;
		}
		int iTimeSinceSpawn = int.MaxValue;
		bool bWasSpawnedIn = pSpawned != null;
		string sVehicleName = rVehicleInfo.Name;
		if (bWasSpawnedIn)
		{
			if (!pSpawned.CanBeDeleted)
			{
				return false;
			}
			if (pSpawned.IsSpawning)
			{
				return false;
			}
			if (DeleteQueue.AlreadyInQueue(pSpawned))
			{
				return true;
			}
			bool bCanDeleteAlivePassengers = !pSpawned.AIVehicle || !pVehicle.HasDriver();
			if (pSpawned.Passengers.All(delegate(Ped p)
			{
				if (!p.IsInjured)
				{
					if (bCanDeleteAlivePassengers && !p.IsTargettingActive())
					{
						CPedIntelligence intelligence = p.GetIntelligence();
						if (intelligence == null)
						{
							return true;
						}
						return !intelligence.HasOrder();
					}
					return false;
				}
				return true;
			}))
			{
				Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"All spawned peds are dead or no longer running any order for this vehicle {sVehicleName} [{pVehicle.Handle}]");
				return true;
			}
			iTimeSinceSpawn = Time.Current - pSpawned.CreateAt;
			if (iTimeSinceSpawn < TimeRequiredForFastDelete)
			{
				return false;
			}
		}
		Vector3 vPlayerPosition = Me.Position;
		Vector3 vVehiclePosition = pVehicle.Position;
		if (vVehiclePosition.DistanceTo(vPlayerPosition) < rVehicleInfo.DespawnDistance || iTimeSinceSpawn < TimeRequiredForDelete)
		{
			if (!bWasSpawnedIn)
			{
				return false;
			}
			if (!pSpawned.CanBeDeletedFast)
			{
				return false;
			}
			if (!pSpawned.DispatchedForPlayer)
			{
				return false;
			}
			if (SpeedToBeConsideredEscapingInVehicle < 0f)
			{
				return false;
			}
			Vehicle pPlayerVehicle = Me.Vehicle;
			if (pPlayerVehicle == null)
			{
				return false;
			}
			if (pPlayerVehicle == pVehicle)
			{
				return false;
			}
			float fPlayerSpeed = Me.Speed;
			if (fPlayerSpeed <= SpeedToBeConsideredEscapingInVehicle)
			{
				return false;
			}
			float fSpeedDifference = fPlayerSpeed - pVehicle.Speed;
			if (fSpeedDifference < 0f)
			{
				return false;
			}
			float fMinReducedDespawnDist = rVehicleInfo.DespawnDistance / MaxDividerDespawnDistForFastDelete;
			float fMaxReducedDespawnDist = rVehicleInfo.DespawnDistance / MinDividerDespawnDistForFastDelete;
			float fAdjustedDespawnDist = (fMaxReducedDespawnDist - fMinReducedDespawnDist) * Math.Max(fSpeedDifference - MinSpeedDiffForFastDelete, 0f) / (MaxSpeedDiffForFastDelete - MinSpeedDiffForFastDelete);
			fAdjustedDespawnDist = fMaxReducedDespawnDist - Math.Min(fAdjustedDespawnDist, fMaxReducedDespawnDist - fMinReducedDespawnDist);
			fAdjustedDespawnDist = Math.Max(fAdjustedDespawnDist, fMinReducedDespawnDist);
			if (vVehiclePosition.DistanceTo2D(vPlayerPosition) < fAdjustedDespawnDist)
			{
				return false;
			}
			Vector3 vVehicleDirection = (vVehiclePosition - vPlayerPosition).Normalized;
			float fDirectionThreshold = (MaxDirectionForFastDelete - MinDirectionForFastDelete) * Math.Max(fSpeedDifference - MinSpeedDiffForFastDelete, 0f) / (MaxSpeedDiffForFastDelete - MinSpeedDiffForFastDelete);
			fDirectionThreshold = MinDirectionForFastDelete + Math.Min(fDirectionThreshold, MaxDirectionForFastDelete - MinDirectionForFastDelete);
			fDirectionThreshold = Math.Max(fDirectionThreshold, MinDirectionForFastDelete);
			if (Vector3.Dot(vVehicleDirection, Me.Ped.ForwardVector) > fDirectionThreshold)
			{
				return false;
			}
			if (Vector3.Dot(vVehicleDirection, Me.Ped.Velocity.Normalized) > fDirectionThreshold)
			{
				return false;
			}
			Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"{sVehicleName} [{pVehicle.Handle}] is lagging behind - New despawn distance: {fAdjustedDespawnDist}");
		}
		if (pVehicle.IsInViewOfPlayer())
		{
			Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"{sVehicleName} [{pVehicle.Handle}] is too far away but still visible to the player...");
			return false;
		}
		Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"{sVehicleName} [{pVehicle.Handle}] is too far away");
		if (!bWasSpawnedIn)
		{
			Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", $"{sVehicleName} [{pVehicle.Handle}] was not spawned in");
			return true;
		}
		if (!pSpawned.Passengers.Any((Ped p) => p.IsUsable() && !p.IsInVehicle(pVehicle) && p.IsInViewOfPlayer(60f)))
		{
			bDeleteImmediately = true;
			Log.Write(Log.Level.DEBUG, "EntityMonitor/ShouldDelete", sVehicleName + " all passengers are too far away or out of view");
		}
		return true;
	}

	private static bool ShouldRespawn(Spawned s)
	{
		if (s == null)
		{
			return false;
		}
		if (!s.DispatchedForPlayer)
		{
			return false;
		}
		if (!s.CanRespawn)
		{
			return false;
		}
		if (s.IsDespawning || s.HasDespawned)
		{
			return false;
		}
		if (s.RespawnCount >= 3)
		{
			return false;
		}
		if (string.IsNullOrEmpty(s.VSpawn?.Tag))
		{
			return false;
		}
		Dictionary<string, LocationVehicleGroup> policeDispatch = SixStarResponse.ActiveDispatch.WantedResponse.PoliceDispatch;
		if (policeDispatch == null || !policeDispatch.ContainsKey(s.VSpawn.Tag))
		{
			return false;
		}
		if (!SpawnQueue.CanSpawnQueuedItem(s, respawn: true))
		{
			return false;
		}
		if (s.Passengers.Any((Ped p) => p.IsUsable() && p.GetConfigFlag(PedConfigFlagToggles.PedHasBeenSeen) && !p.IsInVehicle(s.Vehicle)))
		{
			return false;
		}
		return true;
	}

	private static bool ShouldReplace(Spawned s)
	{
		if (s == null)
		{
			return false;
		}
		if (!s.DispatchedForPlayer)
		{
			return false;
		}
		if (!s.CanRespawn)
		{
			return false;
		}
		if (s.IsDespawning || s.HasDespawned)
		{
			return false;
		}
		if (s.Passengers.Any((Ped p) => p.IsUsable() && p.GetConfigFlag(PedConfigFlagToggles.PedHasBeenSeen) && !p.IsInVehicle(s.Vehicle)))
		{
			return false;
		}
		return true;
	}
}
