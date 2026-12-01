using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA.Native;

namespace SixStar.NativeOverrides;

public class MultiCallReplacer : NativeHashReplacer
{
	public enum CombinationType
	{
		AndResults,
		OrResults,
		NoResult
	}

	protected readonly CombinationType Combination;

	public MultiCallReplacer(Hash hash, int argNum, CombinationType combination = CombinationType.NoResult)
		: base(hash, argNum)
	{
		Combination = combination;
	}

	protected override void HookFunction(IntPtr argset)
	{
		if (NativeReplacer.GetActiveThread() == 0L)
		{
			Log.Write(print: false, Log.Level.DEBUG, Name, "Thread is null, probably coming from a hook");
			OriginalFunc(argset);
			return;
		}
		int scrHash = NativeReplacer.GetScriptNameHash();
		Log.Write(print: false, Log.Level.VERBOSE, Name, $"Call from: {scrHash:X}");
		if (Enabled && Scripts.ContainsKey(scrHash))
		{
			Log.Write(print: false, Log.Level.VERBOSE, Name, "Enabled, replacing");
			Dictionary<int, WeightedList<int>> replacements = Scripts[scrHash];
			IntPtr args = NativeReplacer.GetArguments(argset);
			int hash = Marshal.ReadInt32(args, Offset);
			Log.Write(print: false, Log.Level.VERBOSE, Name, $"From: {hash:X}");
			if (replacements.ContainsKey(hash))
			{
				List<int> items = replacements[hash].Items;
				bool result = false;
				if (Combination == CombinationType.AndResults)
				{
					result = true;
				}
				foreach (int val in items)
				{
					Marshal.WriteInt32(args, Offset, val);
					OriginalFunc(argset);
					if (Combination != CombinationType.NoResult)
					{
						bool intermediate = Marshal.ReadByte(NativeReplacer.GetReturnValue(argset)) != 0;
						if (Combination == CombinationType.AndResults)
						{
							result &= intermediate;
						}
						else if (Combination == CombinationType.OrResults)
						{
							result |= intermediate;
						}
					}
				}
				if (Combination != CombinationType.NoResult)
				{
					byte output = 0;
					if (result)
					{
						output = 1;
					}
					Marshal.WriteByte(NativeReplacer.GetReturnValue(argset), output);
				}
			}
			else
			{
				OriginalFunc(argset);
			}
		}
		else
		{
			OriginalFunc(argset);
		}
	}
}
