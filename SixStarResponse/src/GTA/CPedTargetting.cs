using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GTA;

internal class CPedTargetting
{
	private readonly IntPtr Address;

	private const float TargetingInactiveDisableTime = 4f;

	public unsafe float ActivityTimer
	{
		get
		{
			return *(float*)(void*)(Address + 104);
		}
		set
		{
			*(float*)(void*)(Address + 104) = value;
		}
	}

	public unsafe short TargetCount => *(short*)(void*)(Address + 114);

	public unsafe short BestTargetIndex => *(short*)(void*)(Address + 108);

	public unsafe short SecondBestTargetIndex => *(short*)(void*)(Address + 110);

	public unsafe bool IsActive
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(0);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(0, value);
		}
	}

	public CSingleTargetInfo BestTarget => GetTargetAtIndex(BestTargetIndex);

	public CSingleTargetInfo SecondBestTarget => GetTargetAtIndex(SecondBestTargetIndex);

	public unsafe CTargetScoringFunction ScoringFn
	{
		get
		{
			return Marshal.GetDelegateForFunctionPointer<CTargetScoringFunction>(*(IntPtr*)(void*)(Address + 8));
		}
		set
		{
			*(IntPtr*)(void*)(Address + 8) = Marshal.GetFunctionPointerForDelegate(value);
		}
	}

	public unsafe float ScoringOverrideTimer
	{
		get
		{
			return *(float*)(void*)(Address + 16);
		}
		set
		{
			*(float*)(void*)(Address + 16) = value;
		}
	}

	public CPedTargetting(IntPtr address)
	{
		Address = address;
	}

	public void SetInUse()
	{
		ActivityTimer = 4f;
	}

	public void Shutdown()
	{
		ActivityTimer = 0f;
	}

	public CSingleTargetInfo GetTargetAtIndex(int index)
	{
		if (index < 0 || index >= TargetCount)
		{
			return null;
		}
		return CSingleTargetInfo.Create(Address + 176 + index * 80);
	}

	public CSingleTargetInfo FindTarget(Entity entity)
	{
		if (entity == null)
		{
			return null;
		}
		IntPtr pEntityAddress = entity.MemoryAddress;
		IntPtr pTargetInfoAddress = Address + 176;
		for (short i = 0; i < TargetCount; i++)
		{
			CSingleTargetInfo pTargetInfo = CSingleTargetInfo.Create(pTargetInfoAddress);
			if (pTargetInfo != null && pTargetInfo.EntityAddress == pEntityAddress)
			{
				return pTargetInfo;
			}
			pTargetInfoAddress += 80;
		}
		return null;
	}

	public List<CSingleTargetInfo> GetTargetList()
	{
		IntPtr pTargetInfoAddress = Address + 176;
		List<CSingleTargetInfo> list = new List<CSingleTargetInfo>(TargetCount);
		for (short i = 0; i < TargetCount; i++)
		{
			CSingleTargetInfo pTargetInfo = CSingleTargetInfo.Create(pTargetInfoAddress);
			if (pTargetInfo != null)
			{
				list.Add(pTargetInfo);
			}
			pTargetInfoAddress += 80;
		}
		return list;
	}

	public void RemoveTarget(Entity entity)
	{
		FindTarget(entity)?.Reset();
	}

	public bool AreTargetWhereaboutsKnown(Entity entity)
	{
		CSingleTargetInfo pTargetInfo = FindTarget(entity);
		if (pTargetInfo == null)
		{
			return false;
		}
		if (pTargetInfo.AreWhereaboutsKnown())
		{
			return true;
		}
		return false;
	}

	public void ResetScoringFunction()
	{
		if (ScoringOverrideTimer == 0f)
		{
			ScoringOverrideTimer = 0.1f;
		}
	}
}
