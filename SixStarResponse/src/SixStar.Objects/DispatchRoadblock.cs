using GTA;
using GTA.Math;

namespace SixStar.Objects;

public struct DispatchRoadblock
{
	public Ped Target;

	public Ped[] Peds;

	public Prop[] Props;

	public Vehicle[] Vehicles;

	public Vector3 Position;

	public Vector3[] SpawnPoints;

	public bool IsSpikeStrip;

	public string VehicleSetName;

	public float DistanceToTarget;

	public Vector3 BackNode;

	public Vector3 FrontNode;

	public Vector3 BackInclination;

	public Vector3 FrontInclination;
}
