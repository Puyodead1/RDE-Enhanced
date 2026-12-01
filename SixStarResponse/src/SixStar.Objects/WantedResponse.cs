using System.Collections.Generic;

namespace SixStar.Objects;

public struct WantedResponse
{
	public Dictionary<string, LocationVehicleGroup> PoliceDispatch;

	public WeightedList<DispatchGroup> PoliceRoadblock;

	public WeightedList<DispatchGroup> PoliceHelicopter;

	public WeightedList<DispatchGroup> SwatHelicopter;

	public static WantedResponse Default => new WantedResponse
	{
		PoliceDispatch = new Dictionary<string, LocationVehicleGroup>(),
		PoliceRoadblock = new WeightedList<DispatchGroup>(),
		PoliceHelicopter = new WeightedList<DispatchGroup>(),
		SwatHelicopter = new WeightedList<DispatchGroup>()
	};
}
