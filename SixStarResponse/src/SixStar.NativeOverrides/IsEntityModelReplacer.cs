using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

namespace SixStar.NativeOverrides;

public class IsEntityModelReplacer : NativeDictReplacer<int, int>
{
	private bool FoundModel;

	public IsEntityModelReplacer(int entityType)
		: this(SelectType(entityType))
	{
	}

	public IsEntityModelReplacer(Hash method)
		: base(method)
	{
	}

	protected static Hash SelectType(int entityType)
	{
		return entityType switch
		{
			1 => Hash.IS_PED_MODEL, 
			2 => Hash.IS_VEHICLE_MODEL, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	public void RegisterScript(string scriptName, Dictionary<string, WeightedList<string>> replacements)
	{
		Dictionary<int, WeightedList<int>> dict = new Dictionary<int, WeightedList<int>>();
		foreach (KeyValuePair<string, WeightedList<string>> entry in replacements)
		{
			WeightedList<int> list = new WeightedList<int>();
			foreach (string item in entry.Value.Items)
			{
				list.Add(item.ToHash(), entry.Value[item]);
			}
			dict[entry.Key.ToHash()] = list;
		}
		RegisterScript(scriptName, dict);
	}

	protected override void PreCallModifications(int ScriptHash, IntPtr argset)
	{
		if (!Scripts.TryGetValue(ScriptHash, out var replacements))
		{
			return;
		}
		int testHash = Marshal.ReadInt32(NativeReplacer.GetArguments(argset), 8);
		if (replacements.TryGetValue(testHash, out var equivList))
		{
			Log.Write(Log.Level.VERBOSE, Name, $"Testing for {testHash:X}");
			int entityModel = Entity.FromHandle(Marshal.ReadInt32(NativeReplacer.GetArguments(argset))).GetModelDirectly();
			Log.Write(Log.Level.VERBOSE, Name, $"Entity is {entityModel:X}");
			if (equivList.Contains(entityModel))
			{
				Marshal.WriteInt32(NativeReplacer.GetArguments(argset), 8, entityModel);
				Log.Write(Log.Level.VERBOSE, Name, "Overwriting");
				FoundModel = true;
			}
		}
	}

	protected override void PostCallModifications(int scriptHash, IntPtr argset)
	{
		if (FoundModel)
		{
			FoundModel = false;
			Log.Write(Log.Level.VERBOSE, Name, $"Result: {Marshal.ReadByte(NativeReplacer.GetReturnValue(argset))}");
		}
	}
}
