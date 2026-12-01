using System;

namespace SixStar.Objects;

public class LocationVehicleGroup
{
	public readonly VehicleGroup Group;

	public VehicleGroupSpawnInfo SpawnInfo;

	public int ActualMax;

	public LocationVehicleGroup(VehicleGroup group, VehicleGroupSpawnInfo vsi)
	{
		Group = group;
		SpawnInfo = vsi;
	}

	public LocationVehicleGroup(VehicleGroup group, int minQ, int maxQ, int minSpawn, int maxSpawn, int minResp, int maxResp, int minDist, int maxDist)
		: this(group, new VehicleGroupSpawnInfo
		{
			MinQueue = minQ,
			MaxQueue = maxQ,
			MinSpawn = minSpawn,
			MaxSpawn = maxSpawn,
			MinRespawn = minResp,
			MaxRespawn = maxResp,
			MinDistance = minDist,
			MaxDistance = maxDist
		})
	{
	}

	public void NewMax()
	{
		ActualMax = RandomNumber.Get(SpawnInfo.MinQueue, SpawnInfo.MaxQueue);
		Log.Write(Log.Level.VERBOSE, "NewMax", $"New Max for {Group.Tag} changed to: {ActualMax}. Min: {SpawnInfo.MinQueue} Max: {SpawnInfo.MaxQueue}");
	}

	public override bool Equals(object obj)
	{
		if (obj is LocationVehicleGroup lvg)
		{
			return lvg.Group == Group;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Group.GetHashCode();
	}
}
