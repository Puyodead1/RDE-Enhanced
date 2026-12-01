using System.Collections.Generic;
using GTA.Native;

namespace SixStar.NativeOverrides;

public abstract class NativeDictReplacer<T1, T2> : NativeReplacer
{
	protected Dictionary<int, Dictionary<T1, WeightedList<T2>>> Scripts = new Dictionary<int, Dictionary<T1, WeightedList<T2>>>();

	public NativeDictReplacer(Hash hash)
		: base(hash)
	{
	}

	public virtual void RegisterScript(string scriptName, Dictionary<T1, WeightedList<T2>> replacements)
	{
		Log.Write(Log.Level.DEBUG, Name, "Registered script " + scriptName);
		Scripts[scriptName.ToHash()] = replacements;
	}

	public virtual void ClearScript(string scriptName)
	{
		Scripts.Remove(scriptName.ToHash());
	}

	public virtual void ClearAllScripts()
	{
		Scripts.Clear();
	}

	protected override bool HookScript(int scrHash)
	{
		return Scripts.ContainsKey(scrHash);
	}
}
