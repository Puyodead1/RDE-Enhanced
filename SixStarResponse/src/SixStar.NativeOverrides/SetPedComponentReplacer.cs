using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

namespace SixStar.NativeOverrides;

public class SetPedComponentReplacer : NativeDictReplacer<(int pedHash, int comp, int draw, int tex), (int comp, int draw, int tex)>
{
	public SetPedComponentReplacer()
		: base(Hash.SET_PED_COMPONENT_VARIATION)
	{
	}

	public void RegisterScript(string scriptName, Dictionary<(string compStr, string pedName), WeightedList<string>> replacements)
	{
		Dictionary<(int, int, int, int), WeightedList<(int, int, int)>> dict = new Dictionary<(int, int, int, int), WeightedList<(int, int, int)>>();
		foreach (KeyValuePair<(string, string), WeightedList<string>> entry in replacements)
		{
			WeightedList<(int, int, int)> list = new WeightedList<(int, int, int)>();
			List<string> strList = entry.Value.Items;
			(int, int, int, int) Key = (0, 0, 0, 0);
			Key.Item1 = entry.Key.Item2.ToHash();
			string[] keyComponents = entry.Key.Item1.Split(',');
			if (keyComponents.Length != 3)
			{
				Log.Write(print: true, Log.Level.ERROR, Name, "Entry \"" + entry.Key.Item1 + "\" for ped " + entry.Key.Item2 + " in script " + scriptName + " is malformed");
				continue;
			}
			if (!int.TryParse(keyComponents[0], out Key.Item2) || !int.TryParse(keyComponents[1], out Key.Item3) || !int.TryParse(keyComponents[2], out Key.Item4))
			{
				Log.Write(print: true, Log.Level.ERROR, Name, "Entry \"" + entry.Key.Item1 + "\" for ped " + entry.Key.Item2 + " in script " + scriptName + " is malformed");
				continue;
			}
			foreach (string valStr in strList)
			{
				string[] valComponents = valStr.Split(',');
				(int, int, int) Val = (0, 0, 0);
				if (valComponents.Length != 3)
				{
					Log.Write(print: true, Log.Level.ERROR, Name, "Entry \"" + valStr + "\" for ped " + entry.Key.Item2 + " in script " + scriptName + " is malformed");
				}
				else if (!int.TryParse(valComponents[0], out Val.Item1) || !int.TryParse(valComponents[1], out Val.Item2) || !int.TryParse(valComponents[2], out Val.Item3))
				{
					Log.Write(print: true, Log.Level.ERROR, Name, "Entry \"" + valStr + "\" for ped " + entry.Key.Item2 + " in script " + scriptName + " is malformed");
				}
				else
				{
					list.Add(Val);
				}
			}
			dict[Key] = list;
		}
		RegisterScript(scriptName, dict);
	}

	protected override void PreCallModifications(int scriptHash, IntPtr argset)
	{
		if (!Scripts.TryGetValue(scriptHash, out Dictionary<(int, int, int, int), WeightedList<(int, int, int)>> replacements))
		{
			return;
		}
		int pedModel = Entity.FromHandle(Marshal.ReadInt32(NativeReplacer.GetArguments(argset))).GetModelDirectly();
		int fromComponent = Marshal.ReadInt32(NativeReplacer.GetArguments(argset), 8);
		int fromDrawable = Marshal.ReadInt32(NativeReplacer.GetArguments(argset), 16);
		int fromTexture = Marshal.ReadInt32(NativeReplacer.GetArguments(argset), 24);
		if (!replacements.TryGetValue((pedModel, fromComponent, fromDrawable, fromTexture), out var newComponents))
		{
			return;
		}
		foreach (var (toComponent, toDrawable, toTexture) in newComponents.Items)
		{
			Marshal.WriteInt32(NativeReplacer.GetArguments(argset), 8, toComponent);
			Marshal.WriteInt32(NativeReplacer.GetArguments(argset), 16, toDrawable);
			Marshal.WriteInt32(NativeReplacer.GetArguments(argset), 24, toTexture);
			OriginalFunc(argset);
		}
	}
}
