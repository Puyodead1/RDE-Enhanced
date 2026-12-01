using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;
using SixStar.Objects;

namespace SixStar.NativeOverrides;

public class CreatePedInVehicleReplacer : NativeDictReplacer<(int, int), PedSpawnInfo>
{
	private const int Offset = 16;

	private PedSpawnInfo? PedReplacementInfo;

	public CreatePedInVehicleReplacer()
		: base(Hash.CREATE_PED_INSIDE_VEHICLE)
	{
	}

	public void RegisterScript(string scriptName, Dictionary<(string, string), WeightedList<string>> replacements)
	{
		Dictionary<(int, int), WeightedList<PedSpawnInfo>> dict = new Dictionary<(int, int), WeightedList<PedSpawnInfo>>();
		foreach (KeyValuePair<(string, string), WeightedList<string>> entry in replacements)
		{
			WeightedList<PedSpawnInfo> list = new WeightedList<PedSpawnInfo>();
			foreach (string item in entry.Value.Items)
			{
				if (Storage.PedSpawnInfoDictionary.TryGetValue(item.ToLowerInvariant(), out var psi))
				{
					list.Add(psi, entry.Value[item]);
					continue;
				}
				Log.Write(print: true, Log.Level.ERROR, Name, "Script " + scriptName + " PedSpawnInfo " + item + " is not defined!");
			}
			int vehHash = 0;
			if (entry.Key.Item2 != "")
			{
				vehHash = entry.Key.Item2.ToHash();
			}
			dict[(entry.Key.Item1.ToHash(), vehHash)] = list;
		}
		RegisterScript(scriptName, dict);
	}

	protected override void PreCallModifications(int scriptHash, IntPtr argset)
	{
		if (!Scripts.ContainsKey(scriptHash))
		{
			return;
		}
		Dictionary<(int, int), WeightedList<PedSpawnInfo>> replacements = Scripts[scriptHash];
		IntPtr args = NativeReplacer.GetArguments(argset);
		int hash = Marshal.ReadInt32(args, 16);
		int vehModel = Entity.FromHandle(Marshal.ReadInt32(args)).GetModelDirectly();
		Log.Write(print: false, Log.Level.DEBUG, Name, $"From: {hash:X} in {vehModel:X}");
		if (replacements.ContainsKey((hash, vehModel)))
		{
			PedReplacementInfo = replacements[(hash, vehModel)].RandomElement();
			if (PedReplacementInfo.HasValue)
			{
				Model model = PedReplacementInfo.Value.Model;
				Log.Write(print: false, Log.Level.DEBUG, Name, "To: " + PedReplacementInfo?.Tag);
				StreamingController.EnqueueRequest(model);
				Marshal.WriteInt32(args, 16, model.Hash);
			}
		}
		else if (replacements.ContainsKey((hash, 0)))
		{
			PedReplacementInfo = replacements[(hash, 0)].RandomElement();
			if (PedReplacementInfo.HasValue)
			{
				Model model2 = PedReplacementInfo.Value.Model;
				Log.Write(print: false, Log.Level.DEBUG, Name, "To: " + PedReplacementInfo?.Tag);
				StreamingController.EnqueueRequest(model2);
				Marshal.WriteInt32(args, 16, model2.Hash);
			}
		}
	}

	protected override void PostCallModifications(int scriptHash, IntPtr argset)
	{
		if (PedReplacementInfo.HasValue && !(NativeReplacer.GetReturnValue(argset) == IntPtr.Zero) && Marshal.ReadInt32(NativeReplacer.GetReturnValue(argset)) != 0)
		{
			Ped ped = Entity.FromHandle(Marshal.ReadInt32(NativeReplacer.GetReturnValue(argset))) as Ped;
			if ((NativeReplacer.DirectInvokeNative(Hash.DOES_ENTITY_EXIST, ped) & 1) != 0L && PedReplacementInfo.HasValue)
			{
				NativeReplacer.ApplyPedSpawnInfo(ped, PedReplacementInfo.Value);
			}
		}
	}
}
