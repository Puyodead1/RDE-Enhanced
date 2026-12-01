using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA.Native;

namespace SixStar.NativeOverrides;

public class GetEntityModelReplacer : NativeReplacer
{
	protected readonly Dictionary<int, Dictionary<int, int>> Scripts = new Dictionary<int, Dictionary<int, int>>();

	public GetEntityModelReplacer()
		: base(Hash.GET_ENTITY_MODEL)
	{
	}

	protected override bool HookScript(int scrHash)
	{
		return Scripts.ContainsKey(scrHash);
	}

	public void RegisterScript(string scriptName, Dictionary<int, int> replacements)
	{
		Scripts[scriptName.ToHash()] = replacements;
	}

	public void RegisterScript(string scriptName, Dictionary<string, string> replacements)
	{
		Dictionary<int, int> converted = new Dictionary<int, int>();
		foreach (KeyValuePair<string, string> keypair in replacements)
		{
			converted[keypair.Key.ToHash()] = keypair.Value.ToHash();
		}
		RegisterScript(scriptName, converted);
	}

	protected override void PostCallModifications(int scriptHash, IntPtr argset)
	{
		if (Scripts.ContainsKey(scriptHash))
		{
			Dictionary<int, int> dictionary = Scripts[scriptHash];
			int output = Marshal.ReadInt32(NativeReplacer.GetReturnValue(argset));
			if (dictionary.TryGetValue(output, out var newOutput))
			{
				Marshal.WriteInt32(NativeReplacer.GetReturnValue(argset), newOutput);
			}
		}
	}
}
