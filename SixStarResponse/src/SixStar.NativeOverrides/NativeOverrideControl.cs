using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using GTA.Native;
using SixStar.Objects;

namespace SixStar.NativeOverrides;

public class NativeOverrideControl
{
	public delegate void NativeDelegate(IntPtr args);

	public static readonly NativeHashReplacer CreateVehicle;

	public static readonly CreatePedReplacer CreatePed;

	public static readonly NativeHashReplacer RegisterEntityForCutscene;

	public static readonly NativeHashReplacer GiveWeaponToPed;

	public static readonly NativeHashReplacer SetCurrentPedWeapon;

	public static readonly SetPedComponentReplacer SetPedComponent;

	public static readonly CreatePedInVehicleReplacer CreatePedInVehicle;

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern void ClearGetEntityModelScripts();

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern void AddGetEntityModelEntry(int script, int from, int to);

	[DllImport("RDE_Auxiliary.asi")]
	protected unsafe static extern void AddModelManagementEntry(int script, int from, int count, int* to);

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern void ClearModelManagementEntries();

	[DllImport("RDE_Auxiliary.asi")]
	protected unsafe static extern void AddIsEntityModelEntry(int script, int from, int count, int* to);

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern void ClearIsEntityModelEntries();

	static NativeOverrideControl()
	{
		CreateVehicle = new NativeHashReplacer(Hash.CREATE_VEHICLE, 0);
		CreatePed = new CreatePedReplacer();
		RegisterEntityForCutscene = new NativeHashReplacer(Hash.REGISTER_ENTITY_FOR_CUTSCENE, 3);
		GiveWeaponToPed = new NativeHashReplacer(Hash.GIVE_WEAPON_TO_PED, 1);
		SetCurrentPedWeapon = new NativeHashReplacer(Hash.SET_CURRENT_PED_WEAPON, 1);
		CreatePedInVehicle = new CreatePedInVehicleReplacer();
		SetPedComponent = new SetPedComponentReplacer();
	}

	internal static void Connect()
	{
		foreach (ScriptReplacementSet set in Storage.ScriptReplacementSets)
		{
			if (set.CreateVehicle.Count > 0)
			{
				CreateVehicle.RegisterScript(set.ScriptName, set.CreateVehicle);
			}
			if (set.CreatePed.Count > 0)
			{
				CreatePed.RegisterScript(set.ScriptName, set.CreatePed);
			}
			if (set.CreatePedInVehicle.Count > 0)
			{
				CreatePedInVehicle.RegisterScript(set.ScriptName, set.CreatePedInVehicle);
			}
			if (set.SetPedComponentVar.Count > 0)
			{
				SetPedComponent.RegisterScript(set.ScriptName, set.SetPedComponentVar);
			}
			if (set.GiveWeaponToPed.Count > 0)
			{
				GiveWeaponToPed.RegisterScript(set.ScriptName, set.GiveWeaponToPed);
			}
			if (set.IsVehicleModel.Count > 0)
			{
				foreach (KeyValuePair<string, WeightedList<string>> e in set.IsVehicleModel)
				{
					NativeAddIsEntityModelEntry(set.ScriptName, e.Key, e.Value.Items.ToList());
				}
			}
			if (set.GetEntityModel.Count > 0)
			{
				foreach (KeyValuePair<string, string> e2 in set.GetEntityModel)
				{
					AddGetEntityModelEntry(set.ScriptName.ToHash(), e2.Key.ToHash(), e2.Value.ToHash());
				}
			}
			if (set.ModelManagement.Count > 0)
			{
				foreach (KeyValuePair<string, WeightedList<string>> e3 in set.ModelManagement)
				{
					NativeAddModelManagementEntry(set.ScriptName, e3.Key, e3.Value.Items.ToList());
				}
			}
			if (set.SetCurrentPedWeapon.Count > 0)
			{
				SetCurrentPedWeapon.RegisterScript(set.ScriptName, set.SetCurrentPedWeapon);
			}
			if (set.RegisterEntityForCutscene.Count > 0)
			{
				RegisterEntityForCutscene.RegisterScript(set.ScriptName, set.RegisterEntityForCutscene);
			}
		}
	}

	internal static void Disconnect()
	{
		CreateVehicle.ClearAllScripts();
		CreatePed.ClearAllScripts();
		CreatePedInVehicle.ClearAllScripts();
		SetPedComponent.ClearAllScripts();
		GiveWeaponToPed.ClearAllScripts();
		SetCurrentPedWeapon.ClearAllScripts();
		RegisterEntityForCutscene.ClearAllScripts();
		ClearIsEntityModelEntries();
		ClearGetEntityModelScripts();
		ClearModelManagementEntries();
	}

	protected unsafe static void NativeAddModelManagementEntry(string scriptName, string from, List<string> to)
	{
		int scriptHash = scriptName.ToHash();
		int fromHash = from.ToHash();
		int count = to.Count;
		int* toHashes = stackalloc int[count];
		for (int i = 0; i < count; i++)
		{
			toHashes[i] = to[i].ToHash();
		}
		AddModelManagementEntry(scriptHash, fromHash, count, toHashes);
	}

	protected unsafe static void NativeAddIsEntityModelEntry(string scriptName, string from, List<string> to)
	{
		int scriptHash = scriptName.ToHash();
		int fromHash = from.ToHash();
		int count = to.Count;
		int* toHashes = stackalloc int[count];
		for (int i = 0; i < count; i++)
		{
			toHashes[i] = to[i].ToHash();
		}
		AddIsEntityModelEntry(scriptHash, fromHash, count, toHashes);
	}
}
