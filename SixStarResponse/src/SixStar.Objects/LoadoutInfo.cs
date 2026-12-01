using System.Collections.Generic;

namespace SixStar.Objects;

public struct LoadoutInfo(string tag)
{
	public readonly string Tag = tag;

	public bool RemoveAllWeapons = false;

	public List<WeaponSet> WeaponSets = new List<WeaponSet>();

	public static LoadoutInfo Unarmed
	{
		get
		{
			LoadoutInfo result = new LoadoutInfo("none");
			result.RemoveAllWeapons = true;
			return result;
		}
	}

	public override bool Equals(object obj)
	{
		if (obj is LoadoutInfo linfo)
		{
			return linfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
