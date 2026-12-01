using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using SixStar;
using SixStar.Enums;
using SixStar.Objects;

public class IncidentManager : Script
{
	[ScriptAttributes(NoDefaultInstance = true)]
	private class EntityManager : Script
	{
		private static EntityManager Instance;

		public EntityManager()
		{
			base.Tick += OnTick;
			Instance = Instance ?? this;
		}

		public static void WakeUpScript()
		{
			Instance = Instance ?? Script.InstantiateScript<EntityManager>();
			Instance?.Resume();
		}

		private void OnTick(object sender, EventArgs e)
		{
			if (!HasActiveIncident)
			{
				Pause();
				return;
			}
			foreach (Ped cop in Incident.Cops)
			{
				cop.SetResetFlag(PedResetFlagToggles.CullExtraFarAway, value: true);
				cop.SetResetFlag(PedResetFlagToggles.TaskCullExtraFarAway, value: true);
			}
		}
	}

	private static readonly Dictionary<DispatchType, bool> DispatchTypesDisabled = new Dictionary<DispatchType, bool>
	{
		{
			DispatchType.DT_FireDepartment,
			false
		},
		{
			DispatchType.DT_AmbulanceDepartment,
			false
		},
		{
			DispatchType.DT_PoliceRoadBlock,
			false
		},
		{
			DispatchType.DT_PoliceHelicopter,
			false
		},
		{
			DispatchType.DT_SwatHelicopter,
			false
		}
	}.TrimExcess();

	private static readonly int KillThresholdWanted5 = (SixStarResponse.GetWantedLevelThreshold(5) - SixStarResponse.GetWantedLevelThreshold(3)) / 80;

	private static readonly int KillThresholdWanted4 = (SixStarResponse.GetWantedLevelThreshold(4) - SixStarResponse.GetWantedLevelThreshold(3)) / 80;

	private const int KillThresholdWanted3 = 1;

	public static float CrimeScoreMultiplier = 2.5f;

	public static float MaxIncidentDistance = 250f;

	public static Incident Incident = null;

	private const int MinTimeBetweenScriptedSpeeches = 30000;

	private static int LastTimeRequestBackupSpeechWasSaid = 0;

	private static bool RequestBackupSpeechRequested = false;

	private static FeedPost MonitorFeed = null;

	public static bool Enabled { get; set; }

	public static bool Monitor { get; set; }

	public static bool Blips { get; set; }

	public static bool HasActiveIncident => Incident != null;

	public static int WantedLevel
	{
		get
		{
			if (!HasActiveIncident)
			{
				return 0;
			}
			return Incident.WantedLevel;
		}
		set
		{
			SetIncidentWantedLevel(value);
		}
	}

	public IncidentManager()
	{
		base.Interval = 5000;
		base.Tick += OnTick;
		base.Aborted += OnAbort;
	}

	private void OnAbort(object sender, EventArgs e)
	{
		Reset();
	}

	private void OnTick(object sender, EventArgs e)
	{
		ManageIncidents();
		base.Interval = (HasActiveIncident ? 2500 : 5000);
	}

	private static void ManageIncidents()
	{
		if (!Enabled || SixStarResponse.ScriptDisabled || !Me.IsPlaying || Me.HasFailedMission)
		{
			Reset();
			return;
		}
		int iWantedLevel = Me.WantedLevel;
		Vector3 vPlayerPosition = Me.Position;
		bool bAtLeastOneCopInCombat = false;
		if (iWantedLevel == 0 || HasActiveIncident)
		{
			foreach (Ped pCop in from p in World.GetAllPeds()
				where CanPedScanForWantedIncidents(p)
				select p)
			{
				bAtLeastOneCopInCombat = true;
				Ped pTarget = pCop.CombatTarget;
				if (!pTarget.IsHealthy() || !(pTarget != Me.Ped))
				{
					continue;
				}
				if (!HasActiveIncident)
				{
					CPedTargetting targetting = pCop.GetTargetting();
					if (targetting == null || targetting.FindTarget(pTarget)?.HasEverHadClearLos != true)
					{
						continue;
					}
				}
				if (HasActiveIncident)
				{
					bool bEnemyAlreadyAdded = Incident.Enemies.Contains(pTarget);
					if (bEnemyAlreadyAdded || CanPedBeClassifiedAsWantedPed(pTarget))
					{
						if (Incident.Cops.Add(pCop))
						{
							Log.Write(Log.Level.VERBOSE, "IncidentManager", $"Cop ped {pCop.Handle} added for incident at location: {Incident.Location}");
						}
						if (!bEnemyAlreadyAdded)
						{
							Incident.Enemies.Add(pTarget);
							Log.Write(Log.Level.VERBOSE, "IncidentManager", $"Enemy ped [{pTarget.Handle}] added for incident at location: {Incident.Location}");
						}
					}
				}
				else if (CanPedBeClassifiedAsWantedPed(pTarget))
				{
					Vector3 vTargetPosition = pTarget.Position;
					if (vTargetPosition.DistanceTo(vPlayerPosition) <= MaxIncidentDistance)
					{
						Incident = new Incident(vTargetPosition);
						Incident.Cops.Add(pCop);
						Incident.Enemies.Add(pTarget);
						Log.Write(Log.Level.DEBUG, "IncidentManager", $"Incident added at location: {vTargetPosition}");
					}
				}
			}
		}
		if (!HasActiveIncident)
		{
			return;
		}
		EntityManager.WakeUpScript();
		Ped pClosestEnemy = null;
		Vector3 vClosestEnemyPosition = Vector3.Zero;
		if (Incident.Enemies.Count > 0)
		{
			foreach (Ped pEnemy in Incident.Enemies.ToList())
			{
				if (pEnemy.IsInjured || pEnemy == Me.Ped)
				{
					Incident.Enemies.Remove(pEnemy);
					continue;
				}
				Vector3 vEnemyPosition = pEnemy.Position;
				if (vClosestEnemyPosition == Vector3.Zero || vPlayerPosition.DistanceTo(vEnemyPosition) < vPlayerPosition.DistanceTo(vClosestEnemyPosition))
				{
					pClosestEnemy = pEnemy;
					vClosestEnemyPosition = vEnemyPosition;
				}
			}
		}
		vClosestEnemyPosition = ((vClosestEnemyPosition == Vector3.Zero) ? Incident.Location : vClosestEnemyPosition);
		List<Ped> pTargetList = new List<Ped>();
		if (pClosestEnemy != null)
		{
			if (pClosestEnemy.IsInVehicle())
			{
				pTargetList = pClosestEnemy.CurrentVehicle.GetOccupants().Intersect(Incident.Enemies).ToList();
			}
			else
			{
				pTargetList = new List<Ped>(1) { pClosestEnemy };
			}
		}
		int iGameTime = Time.Current;
		bool bCopsSpottedTarget = false;
		Vector3 vWantedSpottedLocation = Vector3.Zero;
		if (Incident.Cops.Count > 0)
		{
			foreach (Ped pCop2 in Incident.Cops.ToList())
			{
				if (!pCop2.IsInjured)
				{
					CPedTargetting pPedTargetting = pCop2.GetTargetting();
					if (pPedTargetting == null)
					{
						continue;
					}
					CSingleTargetInfo pCopBestTarget = (from pTargetInfo in pPedTargetting.GetTargetList()
						where pTargetInfo.HasEverHadClearLos && pTargetInfo.Entity is Ped ped && ped != Me.Ped && pTargetList.Contains(ped)
						orderby pTargetInfo.LastPositionSeen.DistanceTo(vPlayerPosition)
						select pTargetInfo).FirstOrDefault();
					bool bKnowsWhereaboutsOfAtLeastOneTarget = pCopBestTarget != null;
					bCopsSpottedTarget |= bKnowsWhereaboutsOfAtLeastOneTarget;
					if (bKnowsWhereaboutsOfAtLeastOneTarget)
					{
						Vector3 vCopReportPosition = pCopBestTarget.LastPositionSeen;
						if (vWantedSpottedLocation == Vector3.Zero || vCopReportPosition.DistanceTo(vPlayerPosition) < vWantedSpottedLocation.DistanceTo(vPlayerPosition))
						{
							vWantedSpottedLocation = vCopReportPosition;
						}
					}
					continue;
				}
				Incident.Cops.Remove(pCop2);
				if (!pCop2.Exists())
				{
					continue;
				}
				IEnumerator<EntityDamageRecord> records = pCop2.DamageRecords.GetEnumerator();
				while (records.MoveNext())
				{
					Ped pKiller = records.Current.Attacker as Ped;
					if (!(pKiller != null) || !(pKiller != pCop2))
					{
						continue;
					}
					if (Incident.Enemies.Contains(pKiller))
					{
						Incident.CopsKilled++;
					}
					else if (pKiller.Exists() && pKiller != Me.Ped && pCop2.GetRelationshipWithPed(pKiller) > Relationship.Like && CanPedBeClassifiedAsWantedPed(pKiller))
					{
						Incident.CopsKilled++;
						if (pKiller.IsHealthy() && Incident.Enemies.Add(pKiller))
						{
							Log.Write(Log.Level.VERBOSE, "IncidentManager", $"Enemy ped [{pKiller.Handle}] killed a cop and was added to incident: {Incident.Location}");
						}
					}
					break;
				}
			}
		}
		_ = Incident.WantedLevel;
		Incident.Location = vClosestEnemyPosition;
		if (Incident.WantedLevel > 0)
		{
			int iNewWantedLevel = Math.Max(Incident.WantedLevel, CalculateIncidentWantedLevel(Incident));
			if (iNewWantedLevel > Incident.WantedLevel)
			{
				RequestBackupSpeechRequested = true;
				if (iNewWantedLevel > 2)
				{
					PlayRequestBackupAmbientSpeech();
				}
			}
			Incident.WantedLevel = iNewWantedLevel;
		}
		string sLocationName = SixStarResponse.GetResponseGeography(Incident.Location);
		ResponseFlags rResponseFlags = SixStarResponse.GetResponseFlags(Incident.Location, pClosestEnemy);
		ResponseWanted eResponseWanted = SixStarResponse.GetResponseWanted(Incident.WantedLevel);
		Incident.UpdateActiveDispatch(sLocationName, rResponseFlags, eResponseWanted);
		Incident.LastSeenTime = ((bCopsSpottedTarget || !Incident.CopsAreSearching) ? iGameTime : Incident.LastSeenTime);
		Incident.LastSeenPosition = ((vWantedSpottedLocation != Vector3.Zero) ? vWantedSpottedLocation : Incident.LastSeenPosition);
		Incident.CopsInCombat = bAtLeastOneCopInCombat;
		Incident.CopsAreSearching = !bCopsSpottedTarget;
		float fWantedRadius = MaxIncidentDistance + MaxIncidentDistance / 2f * (float)Incident.WantedLevel;
		bool bPlayerFarAway = Incident.Location.DistanceTo(vPlayerPosition) > MaxIncidentDistance;
		bool bOutsideWantedRadius = Incident.LastSeenPosition.DistanceTo(vClosestEnemyPosition) > fWantedRadius;
		Incident.OutsideWantedRadius = bPlayerFarAway | bOutsideWantedRadius;
		if ((!bAtLeastOneCopInCombat && (bPlayerFarAway || (SpawnQueue.IsQueueEmpty && Incident.AboutToLoseWanted))) || Incident.WantedLevel == 0 || iWantedLevel >= Incident.WantedLevel || (Incident.Enemies.Count == 0 && (!bAtLeastOneCopInCombat || iWantedLevel > 0)))
		{
			Reset();
			return;
		}
		if (Incident.WantedLevel >= 2)
		{
			if (!DispatchTypesDisabled[DispatchType.DT_FireDepartment])
			{
				Memory.SetDispatchTypeSuppressed(DispatchType.DT_FireDepartment, isEnabled: true);
				DispatchTypesDisabled[DispatchType.DT_FireDepartment] = true;
			}
			if (!DispatchTypesDisabled[DispatchType.DT_AmbulanceDepartment])
			{
				Memory.SetDispatchTypeSuppressed(DispatchType.DT_AmbulanceDepartment, isEnabled: true);
				DispatchTypesDisabled[DispatchType.DT_AmbulanceDepartment] = true;
			}
			if (!DispatchTypesDisabled[DispatchType.DT_PoliceRoadBlock])
			{
				Memory.SetDispatchTypeSuppressed(DispatchType.DT_PoliceRoadBlock, isEnabled: true);
				DispatchTypesDisabled[DispatchType.DT_PoliceRoadBlock] = true;
			}
		}
		if (Incident.WantedLevel >= Incident.PoliceHeliWantedLevel && !DispatchTypesDisabled[DispatchType.DT_PoliceHelicopter])
		{
			Memory.SetDispatchTypeSuppressed(DispatchType.DT_PoliceHelicopter, isEnabled: true);
			DispatchTypesDisabled[DispatchType.DT_PoliceHelicopter] = true;
		}
		if (Incident.WantedLevel >= Incident.SwatHeliWantedLevel && !DispatchTypesDisabled[DispatchType.DT_SwatHelicopter])
		{
			Memory.SetDispatchTypeSuppressed(DispatchType.DT_SwatHelicopter, isEnabled: true);
			DispatchTypesDisabled[DispatchType.DT_SwatHelicopter] = true;
		}
		Incident.UnitsDispatched.RemoveAll((Spawned s) => s.HasDespawned);
		Incident.PoliceHeliDispatched.RemoveAll((Spawned s) => s.HasDespawned);
		Incident.SwatHeliDispatched.RemoveAll((Spawned s) => s.HasDespawned);
		if (SixStarResponse.Settings.Debug)
		{
			int kills = Math.Max(Math.Max(GetWantedLevelKillThreshold(Incident.WantedLevel + 1), 1) - Incident.CopsKilled, 0);
			Log.Write(Log.Level.DEBUG, "IncidentManager", "Incident at location [" + Incident.ActiveDispatch.Zone + "]: ");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Wanted Level: {Incident.WantedLevel}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Enemies: {Incident.Enemies.Count}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Cops: {Incident.Cops.Count}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Kills Required: {kills}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Units Dispatched: {Incident.UnitsSpawnedCount}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Police Helicopters: {Incident.PoliceHeliSpawnedCount}");
			Log.Write(Log.Level.DEBUG, "IncidentManager", $"Swat Helicopters: {Incident.SwatHeliSpawnedCount}");
			if (Monitor)
			{
				MonitorFeed?.Delete();
				MonitorFeed = Notification.PostTicker("Incident at location [" + Incident.ActiveDispatch.Zone + "]:~n~" + $"Wanted Level: {Incident.WantedLevel}~n~" + $"Enemies: {Incident.Enemies.Count}~n~" + $"Cops: {Incident.Cops.Count}~n~" + $"Kills Required: {kills}~n~" + $"Units Dispatched: {Incident.UnitsSpawnedCount}~n~" + $"Police Helicopters: {Incident.PoliceHeliSpawnedCount}~n~" + $"Swat Helicopters: {Incident.SwatHeliSpawnedCount}~n~", isImportant: false);
			}
		}
	}

	public static int CalculateIncidentWantedLevel(Incident pIncident, int iWantedLevel = 10)
	{
		iWantedLevel = Math.Max(Math.Min(iWantedLevel, SixStarResponse.MaxActualWantedLevel), 0);
		if (iWantedLevel < 3)
		{
			if ((pIncident.Cops.Count < pIncident.Enemies.Count && pIncident.Enemies.Count > 1) || pIncident.Enemies.Any((Ped p) => p.GetConfigFlag(PedConfigFlagToggles.HasBeenInArmedCombat)))
			{
				return 2;
			}
			return 1;
		}
		if (pIncident.CopsKilled >= GetWantedLevelKillThreshold(iWantedLevel))
		{
			return iWantedLevel;
		}
		return CalculateIncidentWantedLevel(pIncident, iWantedLevel - 1);
	}

	public static int GetWantedLevelKillThreshold(int wantedLvl)
	{
		return wantedLvl switch
		{
			10 => (int)((float)SixStarResponse.TenStarPedsKilledThreshold / CrimeScoreMultiplier) + GetWantedLevelKillThreshold(9), 
			9 => (int)((float)SixStarResponse.NineStarPedsKilledThreshold / CrimeScoreMultiplier) + GetWantedLevelKillThreshold(8), 
			8 => (int)((float)SixStarResponse.EightStarPedsKilledThreshold / CrimeScoreMultiplier) + GetWantedLevelKillThreshold(7), 
			7 => (int)((float)SixStarResponse.SevenStarPedsKilledThreshold / CrimeScoreMultiplier) + GetWantedLevelKillThreshold(6), 
			6 => (int)((float)SixStarResponse.SixStarPedsKilledThreshold / CrimeScoreMultiplier) + GetWantedLevelKillThreshold(5), 
			5 => (int)((float)KillThresholdWanted5 / CrimeScoreMultiplier), 
			4 => (int)((float)KillThresholdWanted4 / CrimeScoreMultiplier), 
			3 => 1, 
			_ => 0, 
		};
	}

	public static Spawned GetSpawnItemFromIncident()
	{
		if (!HasActiveIncident)
		{
			return null;
		}
		return Incident.CreateSpawnQueueItem();
	}

	public static void PlayRequestBackupAmbientSpeech()
	{
		if (!RequestBackupSpeechRequested)
		{
			return;
		}
		RequestBackupSpeechRequested = false;
		if (!HasActiveIncident)
		{
			return;
		}
		int iGameTime = Time.Current;
		if (iGameTime >= LastTimeRequestBackupSpeechWasSaid + 30000)
		{
			Vector3 vPlayerPosition = GameplayCamera.Position;
			Ped pSpeechPed = (from p in Incident.Cops
				where p.IsHealthy() && p.IsInCombat && p.HasContextSpeech("REQUEST_BACKUP") && !p.IsAmbientSpeechPlaying
				orderby p.Position.DistanceTo(vPlayerPosition)
				select p).FirstOrDefault();
			if (pSpeechPed.IsHealthy())
			{
				pSpeechPed.PlayAmbientSpeech("REQUEST_BACKUP");
				LastTimeRequestBackupSpeechWasSaid = iGameTime;
			}
		}
	}

	private static bool CanPedScanForWantedIncidents(Ped ped)
	{
		if (ped.IsInjured)
		{
			return false;
		}
		if (!ped.IsLawEnforcement())
		{
			return false;
		}
		if (ped.GetConfigFlag(PedConfigFlagToggles.DontBehaveLikeLaw))
		{
			return false;
		}
		if (ped.GetConfigFlag(PedConfigFlagToggles.DontInfluenceWantedLevel))
		{
			return false;
		}
		Incident incident = Incident;
		if (incident != null && incident.Enemies.Contains(ped))
		{
			return false;
		}
		if (!ped.GetResetFlag(PedResetFlagToggles.IsInCombat))
		{
			return false;
		}
		if (!ped.PopulationType.IsRandom())
		{
			return false;
		}
		return true;
	}

	private static bool CanPedBeClassifiedAsWantedPed(Ped pTarget)
	{
		switch (pTarget.PedType)
		{
		case PedType.Swat:
		case PedType.Army:
		{
			RelationshipGroup rTargetGroup = pTarget.RelationshipGroup;
			if (rTargetGroup != RelationshipGroupHash.Cop && rTargetGroup != RelationshipGroupHash.Army && rTargetGroup != RelationshipGroupHash.Medic)
			{
				return rTargetGroup != RelationshipGroupHash.Fireman;
			}
			return false;
		}
		default:
			return true;
		case PedType.Cop:
		case PedType.Medic:
		case PedType.Fire:
			return false;
		}
	}

	private static void SetIncidentWantedLevel(int wantedLvl)
	{
		if (wantedLvl < 0 || wantedLvl > 10)
		{
			return;
		}
		if (HasActiveIncident)
		{
			Incident.WantedLevel = wantedLvl;
			Incident.CopsKilled = GetWantedLevelKillThreshold(wantedLvl);
			Log.Write(Log.Level.SPECIAL, "IncidentManager: ", "Incident is now set at " + wantedLvl + " stars");
			return;
		}
		Vector3 vPlayerPosition = Me.Position;
		Ped pClosestPed = (from ped in World.GetAllPeds()
			where ped != Me.Ped && !ped.IsInjured && ped.GetConfigFlag(PedConfigFlagToggles.VisibleOnScreen) && ped.Position.DistanceTo(vPlayerPosition) < 25f && !ped.IsLawEnforcement()
			select ped).GetClosestTo(vPlayerPosition);
		if (pClosestPed.IsHealthy())
		{
			Incident = new Incident(pClosestPed.Position);
			Log.Write(Log.Level.SPECIAL, "IncidentManager: ", $"Incident [{wantedLvl} stars] added at location: {Incident.Location}");
			Ped cop = World.GetAllPeds().FirstOrDefault((Ped ped) => ped != Me.Ped && !ped.IsInjured && ped.PopulationType != EntityPopulationType.Mission && ped.IsLawEnforcement());
			if (cop.IsHealthy())
			{
				cop.Task.Combat(pClosestPed);
				Incident.Cops.Add(cop);
			}
			Incident.Enemies.Add(pClosestPed);
			Incident.WantedLevel = wantedLvl;
			Incident.CopsKilled = ((wantedLvl >= 3) ? GetWantedLevelKillThreshold(wantedLvl) : 0);
		}
		else
		{
			Log.Write(Log.Level.SPECIAL, "IncidentManager: ", "Cant find any valid ped to assign the wanted level.");
		}
	}

	private static void Reset()
	{
		if (HasActiveIncident)
		{
			Log.Write(Log.Level.DEBUG, "IncidentManager", "Incident reset requested");
		}
		foreach (KeyValuePair<DispatchType, bool> service in DispatchTypesDisabled.Where((KeyValuePair<DispatchType, bool> kv) => kv.Value).ToList())
		{
			DispatchTypesDisabled[service.Key] = false;
			Memory.SetDispatchTypeSuppressed(service.Key, isEnabled: false);
		}
		Incident?.Cops.Clear();
		Incident?.Enemies.Clear();
		Incident?.UnitsDispatched.Clear();
		Incident?.PoliceHeliDispatched.Clear();
		Incident?.SwatHeliDispatched.Clear();
		Incident = null;
		MonitorFeed?.Delete();
		MonitorFeed = null;
		RequestBackupSpeechRequested = false;
	}
}
