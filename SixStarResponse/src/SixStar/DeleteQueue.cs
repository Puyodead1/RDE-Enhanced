using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using SixStar.Objects;

namespace SixStar;

[ScriptAttributes(NoDefaultInstance = true)]
public class DeleteQueue : Script
{
	private static DeleteQueue Instance;

	private static readonly HashSet<Spawned> Queue = new HashSet<Spawned>();

	public DeleteQueue()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
		base.Interval = 3000;
		Instance = Instance ?? this;
		Log.Write(Log.Level.INFO, "DeleteQueue", $"DeleteQueue Thread: Initialized. Interval: {base.Interval}ms");
	}

	private void OnAbort(object sender, EventArgs e)
	{
		Log.Write(Log.Level.ERROR, "DeleteQueue Aborted = ", "true");
		CleanUpDeleteQueue(force: true);
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (Queue.Count == 0)
		{
			Pause();
		}
		CleanUpDeleteQueue();
	}

	private static void WakeUpScript()
	{
		Instance = Instance ?? Script.InstantiateScript<DeleteQueue>();
		Instance?.Resume();
	}

	public static bool AlreadyInQueue(Spawned s)
	{
		return Queue.Contains(s);
	}

	public static void CleanUpDeleteQueue(bool force = false)
	{
		if (Queue.Count == 0)
		{
			return;
		}
		foreach (Spawned s in Queue.ToList())
		{
			if (force)
			{
				Log.Write(Log.Level.VERBOSE, s, "Forced queue item deletion!");
				s.RemoveEntities();
			}
			if ((force | CanRemoveItemFromLists(s)) && RemoveItemFromLists(s))
			{
				Log.Write(Log.Level.VERBOSE, s, "Removing this item from lists...");
			}
		}
	}

	private static bool CanRemoveItemFromLists(Spawned s)
	{
		DeleteQueue instance = Instance;
		if (instance != null && !instance.IsRunning)
		{
			return true;
		}
		if (s == null)
		{
			return true;
		}
		if (!s.Vehicle.IsUsable())
		{
			return true;
		}
		if (s.Passengers.All((Ped p) => p.IsInjured))
		{
			return true;
		}
		return false;
	}

	private static bool RemoveItemFromLists(Spawned s)
	{
		if (s == null || s.HasDespawned)
		{
			return false;
		}
		s.IsDespawning = false;
		s.HasDespawned = true;
		Queue.Remove(s);
		try
		{
			if (EntityMonitor.SpawnedVehicles.TryRemove(s.Guid, out var _))
			{
				s.VSpawn?.RemoveSpawn(s);
				s.VSpawnLimits?.RemoveSpawn(s);
				if (s.VSpawnLimits?.GlobalGroupLimit != null)
				{
					Log.Write(Log.Level.VERBOSE, "DeleteQueue", $"Selected Vgroup {s.VSpawn.Tag}, GlobalGroupLimit count {s.VSpawnLimits.GlobalGroupLimit.Tag} is reduced to {s.VSpawnLimits.GlobalGroupLimit.CurrentlySpawned}");
				}
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Write(print: true, Log.Level.ERROR, "DeleteQueue", ex.ToString());
		}
		return false;
	}

	public static void MoveToDeleteQueue(Spawned s, bool deleteNow = false)
	{
		if (s == null)
		{
			return;
		}
		if (deleteNow)
		{
			if (s.HasSpawned)
			{
				Log.Write(Log.Level.VERBOSE, s, "Delete Immediately this Vehicle: " + s.VehicleName);
			}
			s.RemoveEntities();
		}
		else
		{
			if (s.HasSpawned)
			{
				Log.Write(Log.Level.VERBOSE, s, "Moving Vehicle to Delete Queue: " + s.VehicleName);
			}
			s.ReleaseEntities();
		}
		s.IsDespawning = true;
		s.IsSpawning = false;
		if (deleteNow || CanRemoveItemFromLists(s))
		{
			if (RemoveItemFromLists(s))
			{
				Log.Write(Log.Level.VERBOSE, s, "Removing this item from lists immediately...");
			}
		}
		else
		{
			Queue.Add(s);
			WakeUpScript();
		}
	}
}
