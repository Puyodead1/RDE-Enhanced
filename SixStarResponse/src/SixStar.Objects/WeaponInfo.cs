using System.Collections.Generic;
using GTA;

namespace SixStar.Objects;

public struct WeaponInfo(int hash, int a = 9000)
{
	public int Ammo = a;

	public WeaponHash Hash = (WeaponHash)hash;

	public Dictionary<int, double> Components = new Dictionary<int, double>(7);

	public void AddComponent(string component, double odds = 1.0)
	{
		Components.Add(component.ToHash(), odds);
	}

	public void AddComponent(string component, string oddsString)
	{
		double.TryParse(oddsString, out var odds);
		Components.Add(component.ToHash(), odds);
	}
}
