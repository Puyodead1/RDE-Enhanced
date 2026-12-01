using System;
using System.Collections.Generic;
using EasyHook;

namespace SixStar;

internal static class UIHook
{
	private static readonly IntPtr ProcessAddress = LocalHook.GetProcAddress("RDE_Auxiliary.asi", "OncePerUiTick");

	private static readonly Dictionary<string, Action> Threads = new Dictionary<string, Action>();

	private static LocalHook Hook;

	private static LocalHook CreateHook()
	{
		LocalHook localHook = LocalHook.Create(ProcessAddress, new Action(ProcessThreads), null);
		localHook.ThreadACL.SetExclusiveACL(Array.Empty<int>());
		return localHook;
	}

	private static void ProcessThreads()
	{
		foreach (Action value in Threads.Values)
		{
			value();
		}
	}

	public static bool IsThreadRunning(string key)
	{
		return Threads.ContainsKey(key);
	}

	public static void AddThread(string key, Action action)
	{
		Threads[key] = action;
		Hook = Hook ?? CreateHook();
	}

	public static void RemoveThread(string key)
	{
		Threads.Remove(key);
		if (Threads.Count == 0)
		{
			Hook?.Dispose();
			Hook = null;
		}
	}
}
