using System.Collections.Generic;
using SixStar.Enums;

namespace SixStar.Objects;

public struct SpiceBlock
{
	public SpiceType Type;

	public bool RandomModelOnly;

	public bool BothSidesOnly;

	public bool RightSideOnly;

	public bool NightOnly;

	public double Chance;

	public float BlockSpacing;

	public NewsCrew NewsCrew;

	public WeightedList<PropSpawnInfo> PropModels;

	public bool UseRoadblockGroupVehicles;

	public ModelHeading VehicleHeading;

	public ModelMeasure VehicleMeasure;

	public WeightedList<VehicleSpawnInfo> VehicleModels;

	public bool VehicleFillGunSeats;

	public float VehicleSeparation;

	public bool UseRoadblockGroupPeds;

	public ModelHeading PedHeading;

	public ModelMeasure PedMeasure;

	public WeightedList<PedSpawnInfo> PedModels;

	public float PedSeparation;
}
