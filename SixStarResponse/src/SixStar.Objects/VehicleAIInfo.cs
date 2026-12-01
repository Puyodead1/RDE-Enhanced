using System.Collections.Generic;
using GTA;
using SixStar.Enums;

namespace SixStar.Objects;

public struct VehicleAIInfo(int hash = 0, VehicleAIType type = VehicleAIType.None)
{
	public int VehicleHash = hash;

	public VehicleAIType Type = type;

	public int FleesAtThisWantedLevelAndLower = 0;

	public int DontFleeAtThisWantedLevelAndHigher = 1;

	public List<string> DontFleeInResponseZones = new List<string>();

	public int SearchRadius = -1;

	public int Countermeasures = 0;

	public int RefuelTimeInterval = 120;

	public int CooldownRate = 1000;

	public bool PilotGunner = true;

	public bool SecondaryGunner = false;

	public VehicleLoadoutInfo Loadout = default(VehicleLoadoutInfo);

	public int Mod = -1;

	public VehicleModType ModType = VehicleModType.None;

	public VehicleLoadoutInfo ModkitLoadout = default(VehicleLoadoutInfo);
}
