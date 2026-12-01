using System;
using System.Runtime.InteropServices;
using SixStar;

namespace GTA;

internal class CPedIntelligence
{
	private readonly IntPtr Address;

	public unsafe uint LastTimeOurPositionWasShouted
	{
		get
		{
			return *(uint*)(void*)(Address + 1316);
		}
		set
		{
			*(uint*)(void*)(Address + 1316) = value;
		}
	}

	public unsafe float TimeUntilNextCopVariableUpdate
	{
		get
		{
			return *(float*)(void*)(Address + 1372);
		}
		set
		{
			*(float*)(void*)(Address + 1372) = value;
		}
	}

	public unsafe IntPtr OrderAddress
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 3432);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 3432) = value;
		}
	}

	public unsafe CTargetScoringFunction DefaultTargettingScoringFn
	{
		get
		{
			return Marshal.GetDelegateForFunctionPointer<CTargetScoringFunction>(*(IntPtr*)(void*)(Address + 2856));
		}
		set
		{
			*(IntPtr*)(void*)(Address + 2856) = Marshal.GetFunctionPointerForDelegate(value);
		}
	}

	public CPedIntelligence(IntPtr address)
	{
		Address = address;
	}

	public bool HasOrder()
	{
		return OrderAddress != IntPtr.Zero;
	}

	public bool IsBlockingCopVariablesUpdate()
	{
		return TimeUntilNextCopVariableUpdate > 0.35f;
	}

	public void BlockCopVariablesUpdate()
	{
		TimeUntilNextCopVariableUpdate = float.MaxValue;
	}

	public void UnblockCopVariablesUpdate()
	{
		if (!(TimeUntilNextCopVariableUpdate <= 0.35f))
		{
			TimeUntilNextCopVariableUpdate = 0f;
		}
	}

	public void ResetRelationshipGroup()
	{
		Memory.Functions.ResetRelationshipGroup(Address);
	}

	public unsafe CPedTargetting GetTargetting()
	{
		IntPtr pPedTargetting = *(IntPtr*)(void*)(Address + 2848);
		if (pPedTargetting == IntPtr.Zero)
		{
			return null;
		}
		return new CPedTargetting(pPedTargetting);
	}

	public COrder GetOrder()
	{
		if (!HasOrder())
		{
			return null;
		}
		return COrder.GetOrderFromAddress(OrderAddress);
	}
}
