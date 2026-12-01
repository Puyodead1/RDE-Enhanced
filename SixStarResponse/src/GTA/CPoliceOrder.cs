using System;
using GTA.Math;

namespace GTA;

internal class CPoliceOrder : COrder
{
	public enum OrderType : byte
	{
		PO_NONE,
		PO_ARREST_GOTO_DISPATCH_LOCATION_AS_DRIVER,
		PO_ARREST_GOTO_DISPATCH_LOCATION_AS_PASSENGER,
		PO_ARREST_WAIT_AT_DISPATCH_LOCATION_AS_DRIVER,
		PO_ARREST_WAIT_AT_DISPATCH_LOCATION_AS_PASSENGER,
		PO_WANTED_GOTO_DISPATCH_LOCATION_ON_FOOT,
		PO_WANTED_GOTO_DISPATCH_LOCATION_AS_DRIVER,
		PO_WANTED_GOTO_DISPATCH_LOCATION_AS_PASSENGER,
		PO_WANTED_SEARCH_FOR_PED_ON_FOOT,
		PO_WANTED_SEARCH_FOR_PED_IN_VEHICLE,
		PO_WANTED_ATTEMPT_ARREST,
		PO_WANTED_COMBAT,
		PO_WANTED_WAIT_PULLED_OVER_AS_DRIVER,
		PO_WANTED_WAIT_PULLED_OVER_AS_PASSENGER,
		PO_WANTED_WAIT_CRUISING_AS_DRIVER,
		PO_WANTED_WAIT_CRUISING_AS_PASSENGER,
		PO_WANTED_WAIT_AT_ROAD_BLOCK,
		PO_NUM_ORDER_TYPES
	}

	public unsafe Vector3 DispatchLocation
	{
		get
		{
			return *(Vector3*)(void*)(Address + 64);
		}
		set
		{
			*(Vector3*)(void*)(Address + 64) = value;
		}
	}

	public unsafe Vector3 SearchLocation
	{
		get
		{
			return *(Vector3*)(void*)(Address + 80);
		}
		set
		{
			*(Vector3*)(void*)(Address + 80) = value;
		}
	}

	public unsafe bool NeedsToUpdateLocation
	{
		get
		{
			return *(bool*)(void*)(Address + 96);
		}
		set
		{
			*(bool*)(void*)(Address + 96) = value;
		}
	}

	public unsafe OrderType PoliceDispatchOrder
	{
		get
		{
			return *(OrderType*)(void*)(Address + 100);
		}
		set
		{
			*(OrderType*)(void*)(Address + 100) = value;
		}
	}

	public CPoliceOrder(IntPtr address)
		: base(address)
	{
	}
}
