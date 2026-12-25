using System.Runtime.InteropServices;
using GTA.Math;

namespace SixStar.Objects.Unsafe;

[StructLayout(LayoutKind.Sequential, Size = 180)]
internal struct AuxRoadblockData
{
	private const int MaxPeds = 4;
	private const int MaxVehicles = 4;
	private const int MaxProps = 5;

	internal bool ValidCounts => PedCount <= MaxPeds && VehicleCount <= MaxVehicles && PropCount <= MaxProps;

	public byte IsSpikeStrip;

	public byte PedCount;

	public byte VehicleCount;

	public byte PropCount;

	public unsafe fixed int Peds[MaxPeds];

	public unsafe fixed int Vehicles[MaxVehicles];

	public unsafe fixed int Objects[MaxProps];

	public int Target;

	public float DistanceToTarget;

	public Vector3 CenterPosition;

	public unsafe fixed float SpawnPoints[24];

	public int VehicleSetHash;
}
