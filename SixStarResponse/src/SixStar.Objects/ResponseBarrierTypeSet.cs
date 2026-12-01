using System.Collections.Generic;

namespace SixStar.Objects;

public struct ResponseBarrierTypeSet(string tag)
{
	public readonly string Tag = tag;

	public WeightedList<PropSpawnInfo> Models = new WeightedList<PropSpawnInfo>();

	public override bool Equals(object obj)
	{
		if (obj is ResponseBarrierTypeSet binfo)
		{
			return binfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
