using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;
using SixStar.Objects;

namespace SixStar.NativeOverrides;

public class CreatePedReplacer : NativeDictReplacer<int, PedSpawnInfo>
{
	private const int Offset = 8;

	private PedSpawnInfo? PedReplacementInfo;

	public CreatePedReplacer()
		: base(Hash.CREATE_PED)
	{
	}

	public void RegisterScript(string scriptName, Dictionary<string, WeightedList<string>> replacements)
	{
		Dictionary<int, WeightedList<PedSpawnInfo>> dict = new Dictionary<int, WeightedList<PedSpawnInfo>>();
		foreach (KeyValuePair<string, WeightedList<string>> entry in replacements)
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
			dict[entry.Key.ToHash()] = list;
		}
		RegisterScript(scriptName, dict);
	}

	protected override void PreCallModifications(int scriptHash, IntPtr argset)
	{
		if (!Scripts.ContainsKey(scriptHash))
		{
			return;
		}
		Dictionary<int, WeightedList<PedSpawnInfo>> replacements = Scripts[scriptHash];
		IntPtr args = NativeReplacer.GetArguments(argset);
		int hash = Marshal.ReadInt32(args, 8);
		Log.Write(print: false, Log.Level.DEBUG, Name, $"From: {hash:X}");
		if (replacements.ContainsKey(hash))
		{
			PedReplacementInfo = replacements[hash].RandomElement();
			if (PedReplacementInfo.HasValue)
			{
				Model model = PedReplacementInfo.Value.Model;
				Log.Write(print: false, Log.Level.DEBUG, Name, "To: " + PedReplacementInfo?.Tag);
				StreamingController.EnqueueRequest(model);
				Marshal.WriteInt32(args, 8, model.Hash);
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
