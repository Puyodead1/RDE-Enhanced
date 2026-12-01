using System.Collections.Generic;

namespace SixStar.Objects;

public struct ScriptReplacementSet
{
	public readonly string ScriptName;

	public Dictionary<string, WeightedList<string>> CreatePed;

	public Dictionary<string, WeightedList<string>> CreateVehicle;

	public Dictionary<string, WeightedList<string>> GiveWeaponToPed;

	public Dictionary<string, WeightedList<string>> ModelManagement;

	public Dictionary<string, WeightedList<string>> SetCurrentPedWeapon;

	public Dictionary<string, WeightedList<string>> RegisterEntityForCutscene;

	public Dictionary<(string, string), WeightedList<string>> CreatePedInVehicle;

	public Dictionary<(string, string), WeightedList<string>> SetPedComponentVar;

	public Dictionary<string, WeightedList<string>> IsVehicleModel;

	public Dictionary<string, string> GetEntityModel;

	public ScriptReplacementSet(string tag)
	{
		ScriptName = tag;
		if (ScriptName.EndsWith(".ysc"))
		{
			ScriptName = ScriptName.Substring(0, ScriptName.Length - 4);
		}
		CreatePed = null;
		CreateVehicle = null;
		GiveWeaponToPed = null;
		ModelManagement = null;
		SetCurrentPedWeapon = null;
		RegisterEntityForCutscene = null;
		CreatePedInVehicle = null;
		SetPedComponentVar = null;
		IsVehicleModel = null;
		GetEntityModel = null;
	}

	public override bool Equals(object obj)
	{
		if (obj is ScriptReplacementSet set)
		{
			return set.ScriptName == ScriptName;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return ScriptName.GetHashCode();
	}
}
