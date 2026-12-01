namespace SixStar.Objects;

public struct ResponseSpawnInfo(string t, int minQ, int maxQ, int minSpawn, int maxSpawn, int minResp, int maxResp, int minDist, int maxDist)
{
	public readonly string Tag = t;

	public VehicleGroupSpawnInfo SpawnInfo = new VehicleGroupSpawnInfo
	{
		MinQueue = minQ,
		MaxQueue = maxQ,
		MinSpawn = minSpawn,
		MaxSpawn = maxSpawn,
		MinRespawn = minResp,
		MaxRespawn = maxResp,
		MinDistance = minDist,
		MaxDistance = maxDist
	};

	public override bool Equals(object obj)
	{
		if (obj is ResponseSpawnInfo rsinfo)
		{
			return rsinfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
