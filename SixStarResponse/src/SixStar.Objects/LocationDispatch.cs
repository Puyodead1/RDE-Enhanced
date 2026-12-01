using GTA;
using SixStar.Enums;

namespace SixStar.Objects;

public struct LocationDispatch
{
	public readonly string Zone;

	public readonly int CurrentTime;

	public readonly ResponseFlags Flags;

	public readonly ResponseWanted Wanted;

	public WantedResponse WantedResponse;

	public EmergencyResponse EmergencyResponse;

	public static LocationDispatch Default => new LocationDispatch
	{
		WantedResponse = WantedResponse.Default,
		EmergencyResponse = EmergencyResponse.Default
	};

	public LocationDispatch(string zone, ResponseFlags flags, ResponseWanted wanted)
	{
		this = Default;
		Zone = zone;
		Flags = flags;
		Wanted = wanted;
		CurrentTime = Time.Current;
	}

	public override int GetHashCode()
	{
		return Zone.GetHashCode() ^ Flags.GetHashCode() ^ Wanted.GetHashCode();
	}

	public override bool Equals(object obj)
	{
		if (obj is LocationDispatch ld)
		{
			if (Zone != ld.Zone)
			{
				return false;
			}
			if (Wanted != ld.Wanted)
			{
				return false;
			}
			if (Flags != ld.Flags)
			{
				return false;
			}
			return true;
		}
		return false;
	}

	public static bool operator !=(LocationDispatch left, LocationDispatch right)
	{
		return !left.Equals(right);
	}

	public static bool operator ==(LocationDispatch left, LocationDispatch right)
	{
		return left.Equals(right);
	}
}
