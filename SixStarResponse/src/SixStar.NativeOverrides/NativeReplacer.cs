using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using EasyHook;
using GTA;
using GTA.Native;
using SixStar.Objects;

namespace SixStar.NativeOverrides;

public abstract class NativeReplacer
{
	protected const int ArgumentOffset = 8;

	private static readonly Random RNG;

	private static readonly Func<InputArgument, ulong> GetInputArgData;

	protected static readonly Dictionary<ulong, IntPtr> BypassAddresses;

	protected static readonly Dictionary<ulong, NativeOverrideControl.NativeDelegate> NativeDelegates;

	protected readonly string Name;

	protected readonly LocalHook Hook;

	protected readonly NativeOverrideControl.NativeDelegate OriginalFunc;

	protected long ElapsedMs;

	protected long CallCount;

	public bool Enabled;

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern IntPtr GetNativeAddress(ulong hash);

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern long GetActiveThread();

	[DllImport("RDE_Auxiliary.asi")]
	protected static extern ulong TranslateHash(ulong hash);

	public NativeReplacer(Hash hash)
	{
		Enabled = false;
		Name = hash.ToString();
		ulong realHash = TranslateHash((ulong)hash);
		IntPtr loc = GetNativeAddress(realHash);
		Log.Write(false, Log.Level.INFO, Name, "{0} -> {1}: {2}", hash.ToString("X"), realHash.ToString("X"), loc.ToString("X"));
		if (!(loc == IntPtr.Zero))
		{
			Hook = LocalHook.Create(loc, new NativeOverrideControl.NativeDelegate(HookFunction), null);
			Hook.ThreadACL.SetExclusiveACL(Array.Empty<int>());
			OriginalFunc = Marshal.GetDelegateForFunctionPointer<NativeOverrideControl.NativeDelegate>(Hook.HookBypassAddress);
			RegisterHook(realHash, Hook.HookBypassAddress);
			Enabled = true;
		}
	}

	static NativeReplacer()
	{
		RNG = new Random();
		GetInputArgData = null;
		BypassAddresses = new Dictionary<ulong, IntPtr>();
		NativeDelegates = new Dictionary<ulong, NativeOverrideControl.NativeDelegate>();
		if (GetInputArgData == null)
		{
			FieldInfo field = typeof(InputArgument).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic);
			ParameterExpression argExpression = Expression.Parameter(typeof(InputArgument));
			GetInputArgData = Expression.Lambda<Func<InputArgument, ulong>>(Expression.Field(argExpression, field), new ParameterExpression[1] { argExpression }).Compile();
		}
	}

	protected virtual void PreCallModifications(int ScriptHash, IntPtr argset)
	{
	}

	protected virtual void PostCallModifications(int ScriptHash, IntPtr argset)
	{
	}

	protected abstract bool HookScript(int scrHash);

	protected virtual void HookFunction(IntPtr argset)
	{
		if (GetActiveThread() == 0L)
		{
			Log.Write(print: false, Log.Level.DEBUG, Name, "Thread is null, probably coming from a hook");
			OriginalFunc(argset);
			return;
		}
		int scrHash = GetScriptNameHash();
		Log.Write(false, Log.Level.VERBOSE, Name, "Call from: {0}", scrHash.ToString("X"));
		if (Enabled && HookScript(scrHash))
		{
			Log.Write(Log.Level.VERBOSE, Name, "Enabled, replacing");
			PreCallModifications(scrHash, argset);
			OriginalFunc(argset);
			PostCallModifications(scrHash, argset);
		}
		else
		{
			OriginalFunc(argset);
		}
	}

	protected static void ApplyPedSpawnInfo(Ped ped, PedSpawnInfo pinfo)
	{
		foreach (KeyValuePair<PedComponentType, PedComponentInfo> component in pinfo.PedComponents)
		{
			ApplyPedComponentInfo(ped, component.Key, component.Value);
		}
		foreach (PedSpawnInfo.RandomPedComponent randomPedComponent in pinfo.RandomPedComponents)
		{
			KeyValuePair<PedComponentType, PedComponentInfo> component2 = randomPedComponent.RandomComponents.RandomElement();
			ApplyPedComponentInfo(ped, component2.Key, component2.Value);
		}
		foreach (PedSpawnInfo.RestrictPedComponent item in pinfo.RestrictPedComponents)
		{
			foreach (KeyValuePair<PedComponentType, PedComponentInfo> restricted in item.RestrictedComponents)
			{
				if (restricted.Value.Drawable == GetPedComponentDrawable(ped, restricted.Key))
				{
					KeyValuePair<PedComponentType, PedComponentInfo> component3 = item.ReplaceWithComponents.RandomElement();
					ApplyPedComponentInfo(ped, component3.Key, component3.Value);
				}
			}
		}
		if (pinfo.GenericRandomProps)
		{
			RandomizePedProps(ped);
		}
		foreach (KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop in pinfo.PedProps)
		{
			ApplyPedPropInfo(ped, prop.Key, prop.Value);
		}
		foreach (PedSpawnInfo.RandomPedProp randomPedProp in pinfo.RandomPedProps)
		{
			KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop2 = randomPedProp.RandomProps.RandomElement();
			ApplyPedPropInfo(ped, prop2.Key, prop2.Value);
		}
		foreach (PedSpawnInfo.RestrictPedProp item2 in pinfo.RestrictPedProps)
		{
			foreach (KeyValuePair<PedPropAnchorPoint, PedPropInfo> restricted2 in item2.RestrictedProps)
			{
				if (restricted2.Value.Drawable == GetPedPropDrawable(ped, restricted2.Key))
				{
					KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop3 = item2.ReplaceWithProps.RandomElement();
					ApplyPedPropInfo(ped, prop3.Key, prop3.Value);
				}
			}
		}
	}

	private static int GetPedComponentDrawable(Ped ped, PedComponentType comp)
	{
		return (int)DirectInvokeNative(Hash.GET_PED_DRAWABLE_VARIATION, ped, comp);
	}

	private static int GetPedComponentTextureCount(Ped ped, PedComponentType comp, int drawable)
	{
		return (int)DirectInvokeNative(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, comp, drawable);
	}

	private static int GetPedPropDrawable(Ped ped, PedPropAnchorPoint anchor)
	{
		return (int)DirectInvokeNative(Hash.GET_PED_PROP_INDEX, ped, anchor);
	}

	private static int GetPedPropTextureCount(Ped ped, PedPropAnchorPoint anchor, int drawable)
	{
		return (int)DirectInvokeNative(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, anchor, drawable);
	}

	private static void RandomizePedProps(Ped ped)
	{
		DirectInvokeNative(Hash.SET_PED_RANDOM_PROPS, ped);
	}

	private static void ClearPedProp(Ped ped, PedPropAnchorPoint anchor)
	{
		DirectInvokeNative(Hash.CLEAR_PED_PROP, ped, anchor);
	}

	private static void ApplyPedComponentInfo(Ped ped, PedComponentType type, PedComponentInfo info)
	{
		int textureId = info.Texture;
		if (textureId < 0)
		{
			textureId = RNG.Next(GetPedComponentTextureCount(ped, type, info.Drawable));
		}
		DirectInvokeNative(Hash.SET_PED_COMPONENT_VARIATION, ped, type, info.Drawable, textureId);
	}

	private static void ApplyPedPropInfo(Ped ped, PedPropAnchorPoint anchor, PedPropInfo info)
	{
		if (info.RemoveIf.HasValue && info.Drawable < 0)
		{
			if (info.RemoveIf.Value.Drawable == GetPedComponentDrawable(ped, info.RemoveIf.Value.Component))
			{
				ClearPedProp(ped, anchor);
			}
			return;
		}
		int textureId = info.Texture;
		if (textureId < 0)
		{
			textureId = RNG.Next(GetPedPropTextureCount(ped, anchor, info.Drawable));
		}
		DirectInvokeNative(Hash.SET_PED_PROP_INDEX, ped, anchor, info.Drawable, textureId);
	}

	protected static IntPtr GetReturnValue(IntPtr nativeArgs)
	{
		return Marshal.ReadIntPtr(nativeArgs);
	}

	protected static IntPtr GetArguments(IntPtr nativeArgs)
	{
		return Marshal.ReadIntPtr(nativeArgs, 16);
	}

	protected static int GetScriptNameHash()
	{
		return (int)DirectInvokeNative(9951982208438757502uL);
	}

	protected static ulong DirectInvokeNative(Hash NativeHash, params InputArgument[] inputArguments)
	{
		return DirectInvokeNative((ulong)NativeHash, inputArguments);
	}

	protected unsafe static ulong DirectInvokeNative(ulong NativeHash, params InputArgument[] inputArguments)
	{
		int retLen = 2;
		int argLen = inputArguments.Length;
		if (argLen < 2)
		{
			argLen = 2;
		}
		if (argLen % 2 != 0)
		{
			argLen++;
		}
		ulong** mainArgs = stackalloc ulong*[4];
		ulong* ret = stackalloc ulong[retLen];
		ulong* args = stackalloc ulong[argLen];
		*mainArgs = ret;
		mainArgs[1] = null;
		mainArgs[2] = args;
		mainArgs[3] = null;
		for (int i = 0; i < argLen; i++)
		{
			args[i] = 0uL;
		}
		*ret = 0uL;
		ret[1] = 0uL;
		for (int j = 0; j < inputArguments.Length; j++)
		{
			args[j] = GetInputArgData(inputArguments[j]);
		}
		if (!NativeDelegates.TryGetValue(NativeHash, out var func))
		{
			ulong realNative = TranslateHash(NativeHash);
			IntPtr funcAddr = IntPtr.Zero;
			if (!BypassAddresses.TryGetValue(realNative, out funcAddr))
			{
				funcAddr = GetNativeAddress(realNative);
			}
			if (funcAddr == IntPtr.Zero)
			{
				// Enhanced: the ASI's GetNativeAddress (N_1) is not ported yet and returns 0. No hook is installed
				// then either (constructor above), so only direct calls get here; return 0 instead of crashing.
				return 0uL;
			}
			func =Marshal.GetDelegateForFunctionPointer<NativeOverrideControl.NativeDelegate>(funcAddr);
			NativeDelegates[NativeHash] = func;
		}
		func((IntPtr)mainArgs);
		return *ret;
	}

	protected static bool RegisterHook(ulong hash, IntPtr bypassAddress)
	{
		if (BypassAddresses.ContainsKey(hash))
		{
			return false;
		}
		BypassAddresses[hash] = bypassAddress;
		return true;
	}
}
