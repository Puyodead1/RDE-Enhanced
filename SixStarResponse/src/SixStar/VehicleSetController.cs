using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using EasyHook;
using GTA;
using SixStar.Objects.Rage;

namespace SixStar;

public class VehicleSetController : IDisposable
{
	[StructLayout(LayoutKind.Explicit, Size = 80)]
	private struct CConditionalVehicleSet(Model[] vehicles = null, Model[] peds = null, Model[] objects = null, Model pilot = default(Model))
	{
		[FieldOffset(0)]
		private readonly int ZoneType = 0;

		[FieldOffset(4)]
		private readonly int NetGameType = 2;

		[FieldOffset(8)]
		[MarshalAs(UnmanagedType.U1)]
		private readonly bool IsMutuallyExclusive = false;

		[FieldOffset(12)]
		public Model Pilot = pilot;

		[FieldOffset(16)]
		public AtArray VehicleModels = AtArray.FromArray(vehicles);

		[FieldOffset(32)]
		public AtArray PedModels = AtArray.FromArray(peds);

		[FieldOffset(48)]
		public AtArray ObjectModels = AtArray.FromArray(objects);

		[FieldOffset(64)]
		public AtArray ClipSets = AtArray.Empty;

		private static bool RequestModel(Model model)
		{
			if (model != default(Model))
			{
				StreamingController.EnqueueRequest(model);
				return model.IsLoaded;
			}
			return true;
		}

		private static bool RequestAllModelsFromArray(AtArray array)
		{
			bool allLoaded = true;
			for (int i = 0; i < array.Length; i++)
			{
				if (!RequestModel(array.Get<Model>(i)))
				{
					allLoaded = false;
				}
			}
			return allLoaded;
		}

		public bool RequestAllModels()
		{
			bool pilotLoaded = RequestModel(Pilot);
			bool num = RequestAllModelsFromArray(PedModels);
			bool vehiclesLoaded = RequestAllModelsFromArray(VehicleModels);
			bool propsLoaded = RequestAllModelsFromArray(ObjectModels);
			return num & vehiclesLoaded & propsLoaded & pilotLoaded;
		}

		public void Dispose()
		{
			PedModels.Dispose();
			VehicleModels.Dispose();
			ObjectModels.Dispose();
			ClipSets.Dispose();
		}
	}

	public delegate string VehicleSetKeyGetter(int setHash);

	private delegate IntPtr VehicleSetGetterFunc(int setHash);

	public const string EmptyVSCTag = "empty";

	private static VehicleSetController CurrentController;

	private static readonly object VSCLock = new object();

	private static VehicleSetGetterFunc OriginalVehicleSetGetter;

	private static LocalHook CurrentHook;

	private static readonly Dictionary<int, string> JoaatToString = new Dictionary<int, string>();

	private readonly Dictionary<string, IntPtr> VehicleSets = new Dictionary<string, IntPtr>();

	private readonly VehicleSetKeyGetter VehicleSetGetter;

	[DllImport("RDE_Auxiliary.asi")]
	private static extern void SetLastVehicleSetHash(int hash);

	[DllImport("RDE_Auxiliary.asi")]
	private static extern uint SetNextHelicopterPilot(int hash);

	public VehicleSetController(VehicleSetKeyGetter getKeyCallback)
	{
		VehicleSetGetter = getKeyCallback;
		RegisterVehicleSet("empty");
	}

	public static void Hook(VehicleSetController vsc)
	{
		// Enhanced: the pattern hits the getter's entry (E0x12d72c0, Legacy 0x620308). Enhanced inlines this getter
		// into 6 dispatch callers; RDE_Auxiliary (vehsets.cpp) detours those back through it, so this hook sees them all.
		IntPtr funcLoc = Game.FindPattern("56 57 44 0F B7 05 ?? ?? ?? ?? 4D 85 C0 74 ?? 44 8B 0D ?? ?? ?? ?? 44 0F B6 1D", (IntPtr)0);
		if (funcLoc == IntPtr.Zero)
		{
			vsc.Dispose();
			throw new InvalidOperationException("Vehicle set getter not found");
		}
		{
			Log.Write(Log.Level.DEBUG, "Hook", funcLoc.ToString("X"));
			Unhook();
			CurrentController = vsc;
			OriginalVehicleSetGetter = OriginalVehicleSetGetter ?? Marshal.GetDelegateForFunctionPointer<VehicleSetGetterFunc>(funcLoc);
			CurrentHook = LocalHook.Create(funcLoc, new VehicleSetGetterFunc(GetVehicleSetOverride), null);
			CurrentHook.ThreadACL.SetExclusiveACL(new int[0]);
		}
	}

	public static void Unhook()
	{
		CurrentController?.Dispose();
		CurrentController = null;
		CurrentHook?.Dispose();
		CurrentHook = null;
	}

	private static IntPtr GetVehicleSetOverride(int setHash)
	{
		IntPtr vehicleSetPointer = IntPtr.Zero;
		lock (VSCLock)
		{
			if (CurrentController != null)
			{
				vehicleSetPointer = CurrentController.GetVehicleSet(setHash);
			}
		}
		if (vehicleSetPointer == IntPtr.Zero && OriginalVehicleSetGetter != null)
		{
			vehicleSetPointer = OriginalVehicleSetGetter(setHash);
		}
		return vehicleSetPointer;
	}

	public static string GetVehicleSetNameFromHash(int hash)
	{
		if (!JoaatToString.TryGetValue(hash, out var key))
		{
			return null;
		}
		return key;
	}

	private IntPtr GetVehicleSet(int vehicleSetHash)
	{
		if (VehicleSetGetter == null)
		{
			return IntPtr.Zero;
		}
		string vehicleSetKey = VehicleSetGetter(vehicleSetHash);
		if (string.IsNullOrWhiteSpace(vehicleSetKey))
		{
			return IntPtr.Zero;
		}
		if (vehicleSetKey != "empty")
		{
			Log.Write(Log.Level.DEBUG, "VehicleSetController", $"Responding {vehicleSetKey} for request 0x{vehicleSetHash:X}");
		}
		if (!VehicleSets.ContainsKey(vehicleSetKey))
		{
			Log.Write(print: true, Log.Level.ERROR, "VehicleSetController", "Tag " + vehicleSetKey + " not found!");
			return IntPtr.Zero;
		}
		IntPtr vehicleSetAddress = VehicleSets[vehicleSetKey];
		if (vehicleSetAddress != IntPtr.Zero)
		{
			SetLastVehicleSetHash(vehicleSetKey.ToHash());
			CConditionalVehicleSet vehicleSet = Marshal.PtrToStructure<CConditionalVehicleSet>(vehicleSetAddress);
			if (!vehicleSet.RequestAllModels())
			{
				Log.Write(Log.Level.VERBOSE, "VehicleSetController", $"Models not yet loaded: {vehicleSetKey} for request 0x{vehicleSetHash:X} at time {Environment.TickCount}");
			}
			SetNextHelicopterPilot(vehicleSet.Pilot);
		}
		return vehicleSetAddress;
	}

	public bool RegisterVehicleSet(string key, IEnumerable<Model> vehicles = null, IEnumerable<Model> peds = null, IEnumerable<Model> objects = null, Model pilot = default(Model))
	{
		CConditionalVehicleSet rNewVehicleSet = new CConditionalVehicleSet(vehicles?.ToArray(), peds?.ToArray(), objects?.ToArray(), pilot);
		if (VehicleSets.TryGetValue(key, out var pNewVehicleSetPtr))
		{
			lock (VSCLock)
			{
				Marshal.PtrToStructure<CConditionalVehicleSet>(pNewVehicleSetPtr).Dispose();
				Marshal.StructureToPtr(rNewVehicleSet, pNewVehicleSetPtr, fDeleteOld: true);
			}
		}
		else
		{
			pNewVehicleSetPtr = Marshal.AllocHGlobal(Marshal.SizeOf(rNewVehicleSet));
			Marshal.StructureToPtr(rNewVehicleSet, pNewVehicleSetPtr, fDeleteOld: false);
			lock (VSCLock)
			{
				VehicleSets.Add(key, pNewVehicleSetPtr);
			}
		}
		JoaatToString[key.ToHash()] = key;
		Log.Write(Log.Level.DEBUG, "VehicleSetController", "Registered set " + key + " including vehicle " + (vehicles?.FirstOrDefault().ToString() ?? "NULL") + ", ped " + (peds?.FirstOrDefault().ToString() ?? "NULL") + ", object " + (objects?.FirstOrDefault().ToString() ?? "NULL"));
		return true;
	}

	public void Dispose()
	{
		foreach (IntPtr value in VehicleSets.Values)
		{
			Marshal.PtrToStructure<CConditionalVehicleSet>(value).Dispose();
			Marshal.DestroyStructure<CConditionalVehicleSet>(value);
			Marshal.FreeHGlobal(value);
		}
		VehicleSets.Clear();
	}
}
