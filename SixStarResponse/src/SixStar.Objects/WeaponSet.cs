using System.Collections.Generic;

namespace SixStar.Objects;

public struct WeaponSet
{
	public bool PassengerOnly;

	public bool DoNotSpawnAmbiently;

	public WeightedList<WeaponInfo> Weapons;

	public void AddWeapon(WeaponInfo weapon, int weight)
	{
		Weapons.Add(weapon, weight);
	}

	public void AddWeapon(int weapon, int ammo, int weight)
	{
		Weapons.Add(new WeaponInfo(weapon, ammo), weight);
	}

	public void AddWeapon(string weapon, int ammo, int weight)
	{
		Weapons.Add(new WeaponInfo(weapon.ToHash(), ammo), weight);
	}
}
