using GTA;
using SixStar.Enums;

namespace SixStar.Objects;

public struct WeaponAIInfo
{
	public int WeaponIndex;

	public VehicleWeaponHash Weapon;

	public WeaponOwnership WeaponOwner;

	public int Accuracy;

	public float AirMultiplier;

	public int ShootRate;

	public float SeeingRange;

	public FiringPattern FiringPattern;

	public bool EnhancedFriendlyFireAvoidance;

	public bool DisallowShootOnFootTarget;

	public bool DisallowShootOnVehicleTarget;

	public int DisallowShootAtThisWantedLevelAndLower;
}
