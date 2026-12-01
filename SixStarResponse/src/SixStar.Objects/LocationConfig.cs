using System.Collections.Generic;

namespace SixStar.Objects;

public struct LocationConfig
{
	public readonly string Name;

	public EmergencyResponse Emergency;

	public Dictionary<ResponseFlags, SituationWantedResponse> WantedResponse;

	public static LocationConfig Default => new LocationConfig
	{
		Emergency = EmergencyResponse.Default,
		WantedResponse = new Dictionary<ResponseFlags, SituationWantedResponse>()
	};

	public LocationConfig(string name)
	{
		Name = name;
		this = Default;
	}
}
