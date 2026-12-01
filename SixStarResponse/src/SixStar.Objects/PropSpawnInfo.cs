using GTA;
using SixStar.Enums;

namespace SixStar.Objects;

public struct PropSpawnInfo(string tag)
{
	public readonly string Tag = tag;

	public Model Model = "p_ld_stinger_s";

	public ModelMeasure Measure = ModelMeasure.Length;

	public ModelHeading Heading = ModelHeading.YSide;

	public float Separation = 0f;

	public bool IsSpike = false;

	public bool IsDynamic = true;

	public override bool Equals(object obj)
	{
		if (obj is PropSpawnInfo pinfo)
		{
			return pinfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
