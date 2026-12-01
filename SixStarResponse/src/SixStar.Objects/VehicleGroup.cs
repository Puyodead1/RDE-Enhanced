using System;
using System.Collections.Generic;
using System.Linq;

namespace SixStar.Objects;

public class VehicleGroup
{
	public readonly string Tag;

	public WeightedList<Tuple<VehicleSpawnInfo, VehicleSpawnLimit>> Vehicles = new WeightedList<Tuple<VehicleSpawnInfo, VehicleSpawnLimit>>();

	private readonly HashSet<Spawned> Spawns = new HashSet<Spawned>();

	public int CurrentlySpawned => Spawns.Where((Spawned s) => s.HasSpawned).Count();

	public int CurrentlyInSpawnQueue => Spawns.Where((Spawned s) => !s.HasSpawned && s.IsSpawning && s != SpawnQueue.CurrentlySpawningItem).Count();

	public VehicleGroup(string tag)
	{
		Tag = tag;
	}

	public bool AddSpawn(Spawned s)
	{
		return Spawns.Add(s);
	}

	public bool RemoveSpawn(Spawned s)
	{
		return Spawns.Remove(s);
	}

	public void ClearSpawns()
	{
		Spawns.Clear();
	}

	public override bool Equals(object obj)
	{
		if (obj is VehicleGroup vg)
		{
			return vg.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
