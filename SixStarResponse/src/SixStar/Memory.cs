using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTA;
using GTA.Math;
using SixStar.Objects;
using SixStar.Objects.Unsafe;

namespace SixStar;

internal static class Memory
{
	private struct MEMORY_BASIC_INFORMATION
	{
		public IntPtr BaseAddress;

		public IntPtr AllocationBase;

		public uint AllocationProtect;

		public IntPtr RegionSize;

		public uint State;

		public uint Protect;

		public uint Type;
	}

	public struct PatternOffsets
	{
		public int CPed_PedType;

		public int CPed_PedIntelligence;

		public int CPedModelInfo_PersonalityIdx;

		public int CPlayerInfo_Wanted;

		public int CVehicle_VehicleType;

		public int CVehicle_VehicleFlags;

		public int CVehicle_VehicleModelFlags;

		public int CVehicle_VehicleAudioEntity;

		public int CObject_ObjectFlags;

		public int CPhysical_PhysicalFlags;
	}

	public struct PatternFunctions
	{
		public PointerDel RemovePedFromPopulationCount;

		public PointerDel AddPedToPopulationCount;

		public PointerDel ResetDecisionMaker;

		public PointerDel ResetRelationshipGroup;

		public ApplySirenDel ApplySiren;
	}

	public struct InstancePointers
	{
		public IntPtr CPedModelInfo_PersonalityList;

		public IntPtr CDispatchManager_DispatchServices;

		public IntPtr CPathFind_ThePaths;
	}

	private static readonly Dictionary<IntPtr, Entity> ScriptEntityCache;

	private static readonly MethodInfo GetEntityHandleFromAddress;

	private static readonly MethodInfo FindCModelInfo;

	public static readonly PatternOffsets Offsets;

	public static readonly PatternFunctions Functions;

	public static readonly InstancePointers Pointers;

	[DllImport("RDE_Auxiliary.asi")]
	public static extern int GetPlayerWantedScore();

	[DllImport("RDE_Auxiliary.asi")]
	public static extern void SetPlayerWantedScore(int Score);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern int AddSearchlightInfo(ref SearchLightInfo Parameters);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool ApplySearchlightInfoToModel(int ModelHash, int SearchlightIndex);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool ReplaceSearchlightInfo(int SearchlightIndex, ref SearchLightInfo NewParameters);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool SetDispatchTypeSuppressed(DispatchType type, bool isEnabled);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool IsDispatchTypeSuppressed(DispatchType type);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool IsDispatchTypeEnabled(DispatchType type);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool SetBlipControlEnabled(bool isEnabled);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool IsBlipControlEnabled();

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool SuppressBlipsForHash(int hash);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool UnsuppressBlipsForHash(int hash);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern bool ClearBlipSuppressionList();

	[DllImport("RDE_Auxiliary.asi")]
	public static extern long ConnectSSR();

	[DllImport("RDE_Auxiliary.asi")]
	public static extern void DisconnectSSR(long token);

	[DllImport("RDE_Auxiliary.asi")]
	private unsafe static extern bool GetNextDispatchEntity(DispatchEntity* entity);

	[DllImport("RDE_Auxiliary.asi")]
	private unsafe static extern AuxRoadblockData* GetNextRoadblock();

	[DllImport("RDE_Auxiliary.asi")]
	private unsafe static extern void ReleaseStructure(void* structure, AuxStructureType type);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern int SpawnDispatchVehicleForPlayer(int hash);

	[DllImport("RDE_Auxiliary.asi")]
	public static extern int SpawnDispatchVehicleForPlayerEx(int hash, DispatchType dispatchType);

	[DllImport("RDE_Auxiliary.asi")]
	private static extern void CreateOrderForPed(IntPtr pedAddr);

	[DllImport("RDE_Auxiliary.asi")]
	private static extern void CreateBasicManagerTaskForPed(IntPtr pedAddr);

	[DllImport("RDE_Auxiliary.asi")]
	private static extern void CreateMoreBasicManagerTaskForPed(IntPtr pedAddr);

	[DllImport("RDE_Auxiliary.asi")]
	private unsafe static extern bool CreatePedGroup(IntPtr* peds, uint nPeds);

	[DllImport("kernel32.dll")]
	private static extern int VirtualQuery(IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, int dwLength);

	static Memory()
	{
		ScriptEntityCache = new Dictionary<IntPtr, Entity>(130);
		Offsets = Setup_Offsets();
		Functions = Setup_Functions();
		Pointers = Setup_Pointers();
		GetEntityHandleFromAddress = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "ScriptHookVDotNet")?.GetType("SHVDN.NativeMemory")?.GetMethod("GetEntityHandleFromAddress");
		FindCModelInfo = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "ScriptHookVDotNet")?.GetType("SHVDN.NativeMemory")?.GetMethod("FindCModelInfo", BindingFlags.Static | BindingFlags.NonPublic);
	}

	public static void VerifyPatterns()
	{
		FieldInfo[] fields = Offsets.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo field in fields)
		{
			object value = field.GetValue(Offsets);
			if (!(value is int) || (int)value == 0)
			{
				PrintError(field.Name);
			}
		}
		fields = Functions.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo field2 in fields)
		{
			if (field2.GetValue(Functions) == null)
			{
				PrintError(field2.Name);
			}
		}
		fields = Pointers.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo field3 in fields)
		{
			if (!(field3.GetValue(Pointers) is IntPtr ptr) || ptr == IntPtr.Zero)
			{
				PrintError(field3.Name);
			}
		}
		if (GetEntityHandleFromAddress == null)
		{
			Log.Write(print: true, Log.Level.ERROR, "VerifyMemoryPatterns", "GetEntityHandleFromAddress was not found inside SHVDN assembly!");
		}
		static void PrintError(string name)
		{
			Log.Write(print: true, Log.Level.ERROR, "VerifyMemoryPatterns", "Pattern for " + name + " was not found!");
		}
	}

	// Enhanced (GTA5_Enhanced.exe) patterns, mapped from the Legacy 1.0.3889 ones. Each one hits exactly once in the
	// Enhanced executable and resolves to the same function or global as the Legacy pattern did.
	private const string PersonalityPattern = "48 0F BF 80 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 89 C0 48 69 C0 B8 00 00 00 0F B6 74 01 7C";

	private unsafe static PatternOffsets Setup_Offsets()
	{
		PatternOffsets rOffsets = default(PatternOffsets);
		IntPtr pAddress = Game.FindPattern("80 8E ?? ?? ?? ?? 01 8B 86 ?? ?? ?? ?? C1 E0 0B C1 F8 19 83 F8 1D 77 0A", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CPed_PedType = *(int*)(void*)(pAddress + 9);
		}
		pAddress = Game.FindPattern("FF 50 38 48 8B 86 ?? ?? ?? ?? C7 80 58 05 00 00 00 00 7A 44", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CPed_PedIntelligence = *(int*)(void*)(pAddress + 6);
		}
		pAddress = Game.FindPattern(PersonalityPattern, (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CPedModelInfo_PersonalityIdx = *(int*)(void*)(pAddress + 4);
		}
		pAddress = Game.FindPattern("83 F8 02 75 ?? 48 8B 87 A8 10 00 00 48 8D 88 ?? ?? ?? ?? 48 85 C0 48 0F 44 C8", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CPlayerInfo_Wanted = *(int*)(void*)(pAddress + 15);
		}
		pAddress = Game.FindPattern("41 83 BC 24 ?? ?? ?? ?? 0B 75 09 41 80 A4 24 B0 14 00 00 F9", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CVehicle_VehicleType = *(int*)(void*)(pAddress + 4);
		}
		pAddress = Game.FindPattern("48 8B 43 20 48 8B 80 B0 00 00 00 48 83 C0 08 48 8B 8B ?? ?? ?? ??", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CVehicle_VehicleFlags = *(int*)(void*)(pAddress + 18) + 8;
		}
		pAddress = Game.FindPattern("F6 80 ?? ?? ?? ?? 80 74 ?? 80 BE 38 1B 00 00 00", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CVehicle_VehicleModelFlags = *(int*)(void*)(pAddress + 2) - 1;
		}
		pAddress = Game.FindPattern("41 F6 84 24 ?? ?? ?? ?? 01 0F 85 ?? ?? ?? ?? EB ?? 3D FF FF FF 86", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CPhysical_PhysicalFlags = Marshal.ReadInt32(pAddress, 4) - 2;
		}
		pAddress = Game.FindPattern("8B 86 ?? ?? ?? ?? A9 00 10 00 00 0F B6 D3", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CObject_ObjectFlags = *(int*)(void*)(pAddress + 2);
		}
		pAddress = Game.FindPattern("E8 ?? ?? ?? ?? 48 8B 8E ?? ?? ?? ?? 48 85 C9 74 22 B2 01 41 89 E8", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rOffsets.CVehicle_VehicleAudioEntity = Marshal.ReadInt32(pAddress, 8);
		}
		return rOffsets;
	}

	private static PatternFunctions Setup_Functions()
	{
		PatternFunctions rFunctions = default(PatternFunctions);
		IntPtr pAddress = Game.FindPattern("56 48 83 EC 20 48 89 CE 48 8B 41 20 44 0F B7 48 ?? BA 01 00 00 00 41 B0 01", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rFunctions.RemovePedFromPopulationCount = Marshal.GetDelegateForFunctionPointer<PointerDel>(pAddress);
		}
		pAddress = Game.FindPattern("48 8B 41 20 44 0F B7 48 ?? 44 8B 81 ?? ?? ?? ?? 41 C1 E8 1E 41 83 E0 01 31 D2 E9", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rFunctions.AddPedToPopulationCount = Marshal.GetDelegateForFunctionPointer<PointerDel>(pAddress);
		}
		pAddress = Game.FindPattern("BA F5 83 07 6F F6 81 ?? ?? ?? ?? 02 75 ?? B8 00 C0 1F 00", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rFunctions.ResetDecisionMaker = Marshal.GetDelegateForFunctionPointer<PointerDel>(pAddress);
		}
		pAddress = Game.FindPattern("56 57 48 83 EC 28 48 89 CE 48 8B 81 ?? ?? ?? ?? F6 80 ?? ?? ?? ?? 02 75", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rFunctions.ResetRelationshipGroup = Marshal.GetDelegateForFunctionPointer<PointerDel>(pAddress);
		}
		pAddress = Game.FindPattern("56 48 83 EC 30 48 89 CE 89 51 08 48 8D 0D", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rFunctions.ApplySiren = Marshal.GetDelegateForFunctionPointer<ApplySirenDel>(pAddress);
		}
		return rFunctions;
	}

	private unsafe static InstancePointers Setup_Pointers()
	{
		InstancePointers rPointers = default(InstancePointers);
		IntPtr pAddress = Game.FindPattern(PersonalityPattern, (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rPointers.CPedModelInfo_PersonalityList = pAddress + *(int*)(void*)(pAddress + 11) + 15;
		}
		pAddress = Game.FindPattern("48 8D 2D ?? ?? ?? ?? EB ?? 0F 1F 80 00 00 00 00 48 83 C3 08", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rPointers.CDispatchManager_DispatchServices = pAddress;
		}
		pAddress = Game.FindPattern("48 8D 35 ?? ?? ?? ?? 48 8D 94 24 D0 00 00 00 F3 0F 10 1D ?? ?? ?? ?? 48 89 F1 E8", (IntPtr)0);
		if (pAddress != IntPtr.Zero)
		{
			rPointers.CPathFind_ThePaths = pAddress + *(int*)(void*)(pAddress + 3) + 7;
		}
		return rPointers;
	}

	private static bool IsAddressReadable(IntPtr address)
	{
		VirtualQuery(address, out var mbi, Marshal.SizeOf<MEMORY_BASIC_INFORMATION>());
		if ((mbi.State & 0x1000) != 0 && (mbi.Protect & 1) == 0)
		{
			return (mbi.Protect & 0x100) == 0;
		}
		return false;
	}

	private static void AddEntityAddressToCache(IntPtr address, Entity entity)
	{
		if (entity == null)
		{
			return;
		}
		ScriptEntityCache[address] = entity;
		if (ScriptEntityCache.Count <= 128)
		{
			return;
		}
		foreach (KeyValuePair<IntPtr, Entity> entry in ScriptEntityCache.ToList())
		{
			if (!entry.Value.IsUsable())
			{
				ScriptEntityCache.Remove(entry.Key);
			}
		}
	}

	public static Entity GetEntityFromAddress(IntPtr address)
	{
		if (address == IntPtr.Zero)
		{
			return null;
		}
		if (ScriptEntityCache.TryGetValue(address, out var entity))
		{
			return entity;
		}
		if (!IsAddressReadable(address))
		{
			Log.Write(print: true, Log.Level.WARN, "GetEntityFromAddress", "Corrupt address found: " + address.ToString("X"));
			return null;
		}
		entity = Entity.FromHandle((int)(GetEntityHandleFromAddress?.Invoke(null, new object[1] { address }) ?? ((object)0)));
		AddEntityAddressToCache(address, entity);
		return entity;
	}

	public static IntPtr GetModelMemoryAddress(Model model)
	{
		return (IntPtr)(FindCModelInfo?.Invoke(null, new object[1] { model.Hash }) ?? ((object)IntPtr.Zero));
	}

	public unsafe static bool CreatePedGroup(Ped leader, IList<Ped> followers)
	{
		int numPeds = followers.Count + 1;
		IntPtr* pedArr = stackalloc IntPtr[numPeds];
		*pedArr = leader.MemoryAddress;
		for (int i = 0; i < followers.Count; i++)
		{
			pedArr[i + 1] = followers[i].MemoryAddress;
		}
		return CreatePedGroup(pedArr, (uint)numPeds);
	}

	public unsafe static bool CreatePedGroup(IList<Ped> members)
	{
		IntPtr* pedArr = stackalloc IntPtr[members.Count];
		for (int i = 0; i < members.Count; i++)
		{
			pedArr[i] = members[i].MemoryAddress;
		}
		return CreatePedGroup(pedArr, (uint)members.Count);
	}

	public static void CreateMoreBasicManagerTaskForPed(Ped ped)
	{
		CreateMoreBasicManagerTaskForPed(ped.MemoryAddress);
	}

	public static void CreateBasicManagerTaskForPed(Ped ped)
	{
		CreateBasicManagerTaskForPed(ped.MemoryAddress);
	}

	public static void CreateOrderForPed(Ped ped)
	{
		CreateOrderForPed(ped.MemoryAddress);
	}

	public unsafe static bool GetNextRoadblock(out DispatchRoadblock roadblock)
	{
		roadblock = default(DispatchRoadblock);
		AuxRoadblockData* auxRB = GetNextRoadblock();
		if (auxRB == null)
		{
			return false;
		}
		// The ASI returns an owned record containing only values and fixed buffers.
		AuxRoadblockData record = *auxRB;
		ReleaseStructure(auxRB, AuxStructureType.ROADBLOCK);
		if (!record.ValidCounts)
		{
			Log.Write(Log.Level.WARN, "GetNextRoadblock", "Rejected invalid roadblock counts");
			return false;
		}
		roadblock = new DispatchRoadblock
		{
			Target = (Entity.FromHandle(record.Target) as Ped),
			Peds = new Ped[record.PedCount],
			Props = new Prop[record.PropCount],
			Vehicles = new Vehicle[record.VehicleCount],
			Position = new Vector3(record.CenterPosition.X, record.CenterPosition.Y, record.CenterPosition.Z),
			SpawnPoints = new Vector3[6],
			IsSpikeStrip = (record.IsSpikeStrip != 0),
			DistanceToTarget = record.DistanceToTarget
		};
		for (int i = 0; i < record.PedCount; i++)
		{
			roadblock.Peds[i] = Entity.FromHandle(record.Peds[i]) as Ped;
		}
		for (int j = 0; j < record.VehicleCount; j++)
		{
			roadblock.Vehicles[j] = Entity.FromHandle(record.Vehicles[j]) as Vehicle;
		}
		for (int k = 0; k < record.PropCount; k++)
		{
			roadblock.Props[k] = Entity.FromHandle(record.Objects[k]) as Prop;
		}
		for (int l = 0; l < 6; l++)
		{
			roadblock.SpawnPoints[l] = new Vector3(record.SpawnPoints[4 * l], record.SpawnPoints[4 * l + 1], record.SpawnPoints[4 * l + 2]);
		}
		roadblock.VehicleSetName = VehicleSetController.GetVehicleSetNameFromHash(record.VehicleSetHash);
		return true;
	}

	public unsafe static bool GetNextDispatchSpawnedEntity(out DispatchType dispatch, out Entity entity, out string tagName)
	{
		entity = null;
		tagName = null;
		dispatch = DispatchType.DT_Invalid;
		DispatchEntity* buffer = stackalloc DispatchEntity[1];
		if (!GetNextDispatchEntity(buffer))
		{
			return false;
		}
		int handle = buffer->Handle;
		entity = Entity.FromHandle(handle);
		if (!entity.IsUsable())
		{
			return false;
		}
		dispatch = (DispatchType)buffer->DispatchType;
		if (buffer->TagHash != 0)
		{
			tagName = VehicleSetController.GetVehicleSetNameFromHash(buffer->TagHash);
			if (tagName != null && entity is Vehicle veh)
			{
				EntityMonitor.SpawnedDispatchVehicles[veh] = tagName;
			}
		}
		else if (buffer->VehicleHandle != 0)
		{
			Vehicle veh2 = Entity.FromHandle(buffer->VehicleHandle) as Vehicle;
			EntityMonitor.SpawnedDispatchVehicles.TryGetValue(veh2, out tagName);
		}
		return true;
	}
}
