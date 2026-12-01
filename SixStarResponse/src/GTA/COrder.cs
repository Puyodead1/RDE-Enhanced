using System;
using SixStar;

namespace GTA;

internal class COrder
{
	protected readonly IntPtr Address;

	public unsafe bool FlagForDeletion
	{
		get
		{
			return (*(byte*)(void*)(Address + 16)).GetBit(0);
		}
		set
		{
			(*(byte*)(void*)(Address + 16)).SetBit(0, value);
		}
	}

	public unsafe bool EntityArrivedAtIncident
	{
		get
		{
			return (*(byte*)(void*)(Address + 16)).GetBit(1);
		}
		set
		{
			(*(byte*)(void*)(Address + 16)).SetBit(1, value);
		}
	}

	public unsafe bool EntityFinishedWithIncident
	{
		get
		{
			return (*(byte*)(void*)(Address + 16)).GetBit(2);
		}
		set
		{
			(*(byte*)(void*)(Address + 16)).SetBit(2, value);
		}
	}

	public unsafe bool AssignedToEntity
	{
		get
		{
			return (*(byte*)(void*)(Address + 16)).GetBit(3);
		}
		set
		{
			(*(byte*)(void*)(Address + 16)).SetBit(3, value);
		}
	}

	public unsafe DispatchType DispatchType
	{
		get
		{
			return *(DispatchType*)(void*)(Address + 20);
		}
		set
		{
			*(DispatchType*)(void*)(Address + 20) = value;
		}
	}

	public unsafe IntPtr EntityAddress
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 32);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 32) = value;
		}
	}

	public unsafe uint TimeOfAssignment
	{
		get
		{
			return *(uint*)(void*)(Address + 52);
		}
		set
		{
			*(uint*)(void*)(Address + 52) = value;
		}
	}

	public Entity Entity => Memory.GetEntityFromAddress(EntityAddress);

	public COrder(IntPtr address)
	{
		Address = address;
	}

	public unsafe static COrder GetOrderFromAddress(IntPtr address)
	{
		switch ((DispatchType)(*(int*)(void*)(address + 20)))
		{
		case DispatchType.DT_PoliceAutomobile:
		case DispatchType.DT_PoliceVehicleRequest:
		case DispatchType.DT_PoliceRoadBlock:
		case DispatchType.DT_PoliceAutomobileWaitPulledOver:
		case DispatchType.DT_PoliceAutomobileWaitCruising:
		case DispatchType.DT_PoliceBoat:
			return new CPoliceOrder(address);
		case DispatchType.DT_PoliceHelicopter:
		case DispatchType.DT_SwatAutomobile:
		case DispatchType.DT_SwatHelicopter:
			return new CSwatOrder(address);
		default:
			return null;
		}
	}
}
