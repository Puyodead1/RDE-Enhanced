using System.Collections.Generic;

namespace SixStar.Objects;

public struct EmergencyResponse
{
	public WeightedList<DispatchGroup> PoliceEmergency;

	public WeightedList<DispatchGroup> FireEmergency;

	public WeightedList<DispatchGroup> AmbulanceEmergency;

	public static EmergencyResponse Default => new EmergencyResponse
	{
		PoliceEmergency = new WeightedList<DispatchGroup>(),
		FireEmergency = new WeightedList<DispatchGroup>(),
		AmbulanceEmergency = new WeightedList<DispatchGroup>()
	};
}
