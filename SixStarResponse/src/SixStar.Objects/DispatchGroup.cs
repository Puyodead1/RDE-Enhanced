using System.Collections.Generic;
using GTA;

namespace SixStar.Objects;

public struct DispatchGroup(string tag)
{
	public readonly string Tag = tag;

	public PedSpawnInfo? Pilot = null;

	public List<VehicleSpawnInfo> VehicleInfos = new List<VehicleSpawnInfo>();

	public List<PedSpawnInfo> PedInfos = new List<PedSpawnInfo>();

	public List<Model> ObjectModels = new List<Model>();

	public string Agency = "None";

	public List<ResponseRoadblocks> RoadblockSets = new List<ResponseRoadblocks>();

	public List<ResponseBarrierTypeSet> BarrierTypeSets = new List<ResponseBarrierTypeSet>();

	public override bool Equals(object obj)
	{
		if (obj is DispatchGroup group)
		{
			return group.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
