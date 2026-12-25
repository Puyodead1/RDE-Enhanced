using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace SixStar.Objects;

internal static class DispatchVehicleSelection
{
	internal static bool IsAvailable(Model model)
	{
		return model.IsInCdImage && model.IsValid && model.IsVehicle;
	}

	internal static VehicleSpawnInfo[] AvailableVehicles(
		IEnumerable<VehicleSpawnInfo> configured, Func<Model, bool> isAvailable)
	{
		return configured?.Where(info => isAvailable(info.Model)).ToArray()
			?? Array.Empty<VehicleSpawnInfo>();
	}

	internal static bool LostAllConfiguredVehicles(int configuredCount, int availableCount)
	{
		return configuredCount > 0 && availableCount == 0;
	}
}
