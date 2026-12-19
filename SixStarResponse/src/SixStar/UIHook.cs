using System;
using System.Collections.Generic;
using EasyHook;

namespace SixStar;

internal static class UIHook
{
	private static readonly IntPtr ProcessAddress = LocalHook.GetProcAddress("RDE_Auxiliary.asi", "OncePerUiTick");

	private static readonly Dictionary<string, Action> Threads = new Dictionary<string, Action>();

	private static LocalHook Hook;
	private static volatile Action[] Snapshot = Array.Empty<Action>();

	private static void Publish()
	{
		var callbacks = new Action[Threads.Count];
		Threads.Values.CopyTo(callbacks, 0);
		Snapshot = callbacks;
	}

	private static LocalHook CreateHook()
	{
		LocalHook localHook = LocalHook.Create(ProcessAddress, new Action(ProcessThreads), null);
		try
		{
			localHook.ThreadACL.SetExclusiveACL(Array.Empty<int>());
			return localHook;
		}
		catch
		{
			localHook.Dispose();
			throw;
		}
	}

	private static void ProcessThreads()
	{
		foreach (Action value in Snapshot)
		{
			value();
		}
	}

	public static bool IsThreadRunning(string key)
	{
		lock (Threads)
		{
			return Threads.ContainsKey(key);
		}
	}

	public static void AddThread(string key, Action action)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		if (action == null) throw new ArgumentNullException(nameof(action));
		lock (Threads)
		{
			Hook ??= CreateHook();
			Threads[key] = action;
			Publish();
		}
	}

	public static void RemoveThread(string key)
	{
		LocalHook retired = null;
		lock (Threads)
		{
			if (!Threads.Remove(key)) return;
			Publish();
			if (Threads.Count == 0)
			{
				retired = Hook;
				Hook = null;
			}
		}
		retired?.Dispose();
	}
}
