using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

namespace SixStar.NativeOverrides;

public class NativeHashReplacer : NativeDictReplacer<int, int>
{
	protected readonly int Offset;

	public NativeHashReplacer(Hash hash, int argNum)
		: base(hash)
	{
		Offset = argNum * 8;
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
		if (Scripts.ContainsKey(ScriptHash))
		{
			Dictionary<int, WeightedList<int>> replacements = Scripts[ScriptHash];
			IntPtr args = NativeReplacer.GetArguments(argset);
			int hash = Marshal.ReadInt32(args, Offset);
			Log.Write(print: false, Log.Level.DEBUG, Name, $"From: {hash:X}");
			if (replacements.ContainsKey(hash))
			{
				int newHash = replacements[hash].RandomElement();
				Log.Write(print: false, Log.Level.DEBUG, Name, $"To: ${newHash:X}");
				StreamingController.EnqueueRequest(new Model(newHash));
				Marshal.WriteInt32(args, Offset, newHash);
			}
		}
	}
}
