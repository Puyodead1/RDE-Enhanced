using System;
using System.Runtime.InteropServices;
using GTA;
using SixStar;

public static class MemoryExtensions
{
	public static bool GetBit(this byte @byte, int pos)
	{
		return ((@byte >> pos) & 1) == 1;
	}

	public static void SetBit(this ref byte @byte, int pos, bool toggle)
	{
		if (toggle)
		{
			@byte |= (byte)(1 << pos);
		}
		else
		{
			@byte &= (byte)(~(1 << pos));
		}
	}

	public unsafe static bool GetFlag(this IntPtr pAddress, int iBitPosition)
	{
		while (iBitPosition >= 64)
		{
			pAddress += 8;
			iBitPosition -= 64;
		}
		iBitPosition = Math.Max(Math.Min(iBitPosition, 63), 0);
		return ((*(long*)(void*)pAddress >>> iBitPosition) & 1) == 1;
	}

	public unsafe static void SetFlag(this IntPtr pAddress, int iBitPosition, bool bToggle)
	{
		while (iBitPosition >= 64)
		{
			pAddress += 8;
			iBitPosition -= 64;
		}
		iBitPosition = Math.Max(Math.Min(iBitPosition, 63), 0);
		if (bToggle)
		{
			*(long*)(void*)pAddress |= 1L << iBitPosition;
		}
		else
		{
			*(long*)(void*)pAddress &= ~(1L << iBitPosition);
		}
	}

	public unsafe static void SetAs(this Ped pPed, PedType ePedType, bool bResetDecisionMaker = false, bool bResetRelationshipGroup = false, RelationshipGroup? rDefaultRelationshipGroup = null)
	{
		IntPtr pPedAddress = pPed.MemoryAddress;
		if (!(pPedAddress == IntPtr.Zero))
		{
			Memory.Functions.RemovePedFromPopulationCount(pPedAddress);
			uint* uPedType = (uint*)(void*)(pPedAddress + Memory.Offsets.CPed_PedType);
			*uPedType ^= (*uPedType ^ (uint)((int)ePedType << 14)) & 0x1FC000;
			Memory.Functions.AddPedToPopulationCount(pPedAddress);
			Log.Write(Log.Level.VERBOSE, $"SetPedType [{pPed.Handle}]", $"New PedType for this Ped is now {ePedType}!");
			if (bResetDecisionMaker)
			{
				Memory.Functions.ResetDecisionMaker(pPedAddress);
				Log.Write(Log.Level.VERBOSE, $"SetPedType [{pPed.Handle}]", $"New DecisionMaker for this Ped is now {pPed.DecisionMaker.Hash}!");
			}
			if (rDefaultRelationshipGroup.HasValue)
			{
				pPed.SetDefaultRelationshipGroup(rDefaultRelationshipGroup.Value);
			}
			if (bResetRelationshipGroup)
			{
				Memory.Functions.ResetRelationshipGroup(pPed.GetIntelligenceAddr());
				Log.Write(Log.Level.VERBOSE, $"SetPedType [{pPed.Handle}]", $"New RelationshipGroup for this Ped is now {(RelationshipGroupHash)pPed.RelationshipGroup.Hash}!");
			}
		}
	}

	public static bool GetCombatAttribute(this Ped ped, CombatAttributes attribute)
	{
		IntPtr pPedIntelligence = ped.GetIntelligenceAddr();
		if (pPedIntelligence == IntPtr.Zero)
		{
			return false;
		}
		return (pPedIntelligence + 3044).GetFlag((int)attribute);
	}

	public static IntPtr GetWantedAddr(this Player pPlayer)
	{
		IntPtr pPlayerAddress = pPlayer.MemoryAddress;
		if (pPlayerAddress == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		return pPlayerAddress + Memory.Offsets.CPlayerInfo_Wanted;
	}

	internal static CWanted GetWanted(this Player pPlayer)
	{
		IntPtr pWantedAddress = pPlayer.GetWantedAddr();
		if (pWantedAddress == IntPtr.Zero)
		{
			return null;
		}
		return new CWanted(pWantedAddress);
	}

	public unsafe static IntPtr GetIntelligenceAddr(this Ped ped)
	{
		IntPtr pPedAddress = ped.MemoryAddress;
		if (pPedAddress == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		return *(IntPtr*)(void*)(pPedAddress + Memory.Offsets.CPed_PedIntelligence);
	}

	public unsafe static IntPtr GetTargettingAddr(this Ped ped)
	{
		IntPtr pPedIntelligence = ped.GetIntelligenceAddr();
		if (pPedIntelligence == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		return *(IntPtr*)(void*)(pPedIntelligence + 2848);
	}

	internal static CPedIntelligence GetIntelligence(this Ped ped)
	{
		IntPtr pPedIntelligence = ped.GetIntelligenceAddr();
		if (pPedIntelligence == IntPtr.Zero)
		{
			return null;
		}
		return new CPedIntelligence(pPedIntelligence);
	}

	internal static CPedTargetting GetTargetting(this Ped ped)
	{
		IntPtr pPedTargetting = ped.GetTargettingAddr();
		if (pPedTargetting == IntPtr.Zero)
		{
			return null;
		}
		return new CPedTargetting(pPedTargetting);
	}

	public static bool IsTargettingActive(this Ped ped)
	{
		return ped.GetTargettingAddr() != IntPtr.Zero;
	}

	public static Ped GetBestCombatTarget(this Ped ped)
	{
		return ped.GetTargetting()?.BestTarget?.Entity as Ped;
	}

	public static IntPtr GetMemoryAddress(this Model model)
	{
		return Memory.GetModelMemoryAddress(model);
	}

	public unsafe static PedType GetPedType(this Model model)
	{
		if (!model.IsPed)
		{
			return PedType.Invalid;
		}
		IntPtr pModelAddress = model.GetMemoryAddress();
		if (pModelAddress == IntPtr.Zero)
		{
			return PedType.Invalid;
		}
		return *(PedType*)(void*)(pModelAddress + Memory.Offsets.CPedModelInfo_PersonalityIdx - 18);
	}

	public unsafe static IntPtr GetPedPersonality(this Model model)
	{
		if (Memory.Pointers.CPedModelInfo_PersonalityList == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		if (!model.IsPed)
		{
			return IntPtr.Zero;
		}
		IntPtr pModelAddress = model.GetMemoryAddress();
		if (pModelAddress == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		short iPersonalityIdx = *(short*)(void*)(pModelAddress + Memory.Offsets.CPedModelInfo_PersonalityIdx);
		if (iPersonalityIdx < 0)
		{
			return IntPtr.Zero;
		}
		return *(IntPtr*)(void*)Memory.Pointers.CPedModelInfo_PersonalityList + iPersonalityIdx * 184;
	}

	public unsafe static bool IsSecurityPed(this Model model)
	{
		IntPtr pPedPersonalityAddress = model.GetPedPersonality();
		if (pPedPersonalityAddress == IntPtr.Zero)
		{
			return false;
		}
		PedPersonality* pPedPersonality = (PedPersonality*)(void*)pPedPersonalityAddress;
		return pPedPersonality->IsSecurity;
	}

	public static bool SetSirenAudioHash(this Vehicle pVehicle, uint uSirenHash)
	{
		IntPtr pVehicleAddress = pVehicle.MemoryAddress;
		if (pVehicleAddress == IntPtr.Zero)
		{
			return false;
		}
		IntPtr pVehicleAudioEntityAddress = Marshal.ReadIntPtr(pVehicleAddress, Memory.Offsets.CVehicle_VehicleAudioEntity);
		if (pVehicleAudioEntityAddress == IntPtr.Zero)
		{
			return false;
		}
		IntPtr pSirenLoopSoundAddress = pVehicleAudioEntityAddress + 176;
		return Memory.Functions.ApplySiren(pSirenLoopSoundAddress, uSirenHash);
	}

	public unsafe static IntPtr GetIntelligenceAddr(this Vehicle vehicle)
	{
		IntPtr pVehicleAddress = vehicle.MemoryAddress;
		if (pVehicleAddress == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		return *(IntPtr*)(void*)(pVehicleAddress + Memory.Offsets.CVehicle_VehicleType - 24);
	}

	internal static CVehicleIntelligence GetIntelligence(this Vehicle vehicle)
	{
		IntPtr pVehicleIntelligence = vehicle.GetIntelligenceAddr();
		if (pVehicleIntelligence == IntPtr.Zero)
		{
			return null;
		}
		if (vehicle.Type == VehicleType.Helicopter)
		{
			return new CHeliIntelligence(pVehicleIntelligence);
		}
		return new CVehicleIntelligence(pVehicleIntelligence);
	}

	public unsafe static int GetModelDirectly(this Entity entity)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (pEntityAddress == IntPtr.Zero)
		{
			return 0;
		}
		IntPtr pModelAddress = *(IntPtr*)(void*)(pEntityAddress + 32);
		if (pModelAddress == IntPtr.Zero)
		{
			return 0;
		}
		return *(int*)(void*)(pModelAddress + 24);
	}

	public static void SetResetAlpha(this Entity entity, bool toggle)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (!(pEntityAddress == IntPtr.Zero))
		{
			(pEntityAddress + 176).SetFlag(2, toggle);
		}
	}

	public static void SetResetAlphaDisabled(this Entity entity, bool toggle)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (!(pEntityAddress == IntPtr.Zero))
		{
			(pEntityAddress + 176).SetFlag(3, toggle);
		}
	}

	public unsafe static DynamicEntityStatus GetStatus(this Entity entity)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (pEntityAddress == IntPtr.Zero)
		{
			return DynamicEntityStatus.STATUS_WRECKED;
		}
		return (DynamicEntityStatus)(*(byte*)(void*)(pEntityAddress + 216) & 7);
	}

	public unsafe static void SetStatus(this Entity entity, DynamicEntityStatus status)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (!(pEntityAddress == IntPtr.Zero))
		{
			IntPtr intPtr = pEntityAddress + 216;
			void* intPtr2 = (void*)intPtr;
			*(byte*)intPtr2 = (byte)(*(byte*)intPtr2 & 0xF8);
			*(DynamicEntityStatus*)(void*)intPtr = status;
		}
	}

	public static bool GetDynamicFlag(this Entity entity, DynamicEntityFlags flag)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (pEntityAddress == IntPtr.Zero)
		{
			return false;
		}
		return (pEntityAddress + 216).GetFlag((int)flag);
	}

	public static void SetDynamicFlag(this Entity entity, DynamicEntityFlags flag, bool toggle)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (!(pEntityAddress == IntPtr.Zero))
		{
			(pEntityAddress + 216).SetFlag((int)flag, toggle);
		}
	}

	public static bool GetPhysicalFlag(this Entity entity, PhysicalFlags flag)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (pEntityAddress == IntPtr.Zero)
		{
			return false;
		}
		return (pEntityAddress + Memory.Offsets.CPhysical_PhysicalFlags).GetFlag((int)flag);
	}

	public static void SetPhysicalFlag(this Entity entity, PhysicalFlags flag, bool toggle)
	{
		IntPtr pEntityAddress = entity.MemoryAddress;
		if (!(pEntityAddress == IntPtr.Zero))
		{
			(pEntityAddress + Memory.Offsets.CPhysical_PhysicalFlags).SetFlag((int)flag, toggle);
		}
	}

	public static bool GetConfigFlag(this Prop prop, PropConfigFlags flag)
	{
		IntPtr pPropAddress = prop.MemoryAddress;
		if (pPropAddress == IntPtr.Zero)
		{
			return false;
		}
		return (pPropAddress + Memory.Offsets.CObject_ObjectFlags).GetFlag((int)flag);
	}

	public static void SetConfigFlag(this Prop prop, PropConfigFlags flag, bool toggle)
	{
		IntPtr pPropAddress = prop.MemoryAddress;
		if (!(pPropAddress == IntPtr.Zero))
		{
			(pPropAddress + Memory.Offsets.CObject_ObjectFlags).SetFlag((int)flag, toggle);
		}
	}

	public static bool GetConfigFlag(this Vehicle vehicle, VehicleConfigFlags flag)
	{
		IntPtr pVehicleAddress = vehicle.MemoryAddress;
		if (pVehicleAddress == IntPtr.Zero)
		{
			return false;
		}
		return (pVehicleAddress + Memory.Offsets.CVehicle_VehicleFlags).GetFlag((int)flag);
	}

	public static void SetConfigFlag(this Vehicle vehicle, VehicleConfigFlags flag, bool toggle)
	{
		IntPtr pVehicleAddress = vehicle.MemoryAddress;
		if (!(pVehicleAddress == IntPtr.Zero))
		{
			(pVehicleAddress + Memory.Offsets.CVehicle_VehicleFlags).SetFlag((int)flag, toggle);
		}
	}

	public static bool GetModelFlag(this Vehicle vehicle, VehicleModelFlags flag)
	{
		return (vehicle.MemoryAddress + Memory.Offsets.CVehicle_VehicleModelFlags).GetFlag((int)flag);
	}

	public unsafe static uint GetStreetHash(this PathNode node)
	{
		return ((CPathNode*)(void*)node.MemoryAddress)->StreetNameHash;
	}

	public unsafe static float InitialLaneCenterOffset(this PathNodeLink link)
	{
		return ((CPathNodeLink*)(void*)link.MemoryAddress)->InitialLaneCenterOffset();
	}

	public unsafe static void FindRoadBoundaries(this PathNodeLink link, out float fRoadWidthOnLeft, out float fRoadWidthOnRight)
	{
		((CPathNodeLink*)(void*)link.MemoryAddress)->FindRoadBoundaries(out fRoadWidthOnLeft, out fRoadWidthOnRight);
	}
}
