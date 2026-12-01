using System.Collections.Generic;
using GTA;

namespace SixStar.Objects;

public struct NewsCrew
{
	public Model Camera;

	public Model Microphone;

	public WeightedList<PedSpawnInfo> ReporterModels;

	public WeightedList<PedSpawnInfo> CameramanModels;

	public WeightedList<VehicleSpawnInfo> VehicleModels;
}
