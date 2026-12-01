namespace SixStar.Objects;

public struct ResponseRoadblocks(string tag)
{
	public readonly string Tag = tag;

	public double Chance = 1.0;

	public SpiceBlock FrontBlock = default(SpiceBlock);

	public SpiceBlock FrontBlock2 = default(SpiceBlock);

	public SpiceBlock BackBlock = default(SpiceBlock);

	public SpiceBlock BackBlock2 = default(SpiceBlock);

	public override bool Equals(object obj)
	{
		if (obj is ResponseRoadblocks rinfo)
		{
			return rinfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
