using System.Runtime.InteropServices;
using GTA.Math;

namespace SixStar.Objects.Unsafe;

[StructLayout(LayoutKind.Sequential, Size = 96)]
internal struct AuxRoadblockData
{
	public byte IsSpikeStrip;

	public byte PedCount;

	public byte VehicleCount;

	public byte PropCount;

	public unsafe fixed int Peds[4];

	public unsafe fixed int Vehicles[4];

	public unsafe fixed int Objects[5];

	public int Target;

	public float DistanceToTarget;

	public Vector3 CenterPosition;

	public unsafe fixed float SpawnPoints[24];

	public int VehicleSetHash;
}
