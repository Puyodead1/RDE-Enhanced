using System;
using GTA.Math;

namespace GTA;

internal class CSwatOrder : COrder
{
	public enum OrderType : byte
	{
		SO_NONE,
		SO_WANTED_GOTO_STAGING_LOCATION_AS_DRIVER,
		SO_WANTED_GOTO_STAGING_LOCATION_AS_PASSENGER,
		SO_WANTED_GOTO_ABSEILING_LOCATION_AS_DRIVER,
		SO_WANTED_GOTO_ABSEILING_LOCATION_AS_PASSENGER,
		SO_WANTED_GOTO_DROP_OFF_LOCATION_AS_DRIVER,
		SO_WANTED_GOTO_DROP_OFF_LOCATION_AS_PASSENGER,
		SO_WANTED_APPROACH_TARGET_IN_PAIRS,
		SO_WANTED_APPROACH_TARGET_IN_LINE,
		SO_WANTED_COMBAT,
		SO_NUM_ORDER_TYPES
	}

	public unsafe Vector3 StagingLocation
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

	public unsafe bool NeedsToUpdateLocation
	{
		get
		{
			return *(bool*)(void*)(Address + 80);
		}
		set
		{
			*(bool*)(void*)(Address + 80) = value;
		}
	}

	public unsafe bool AllowAdditionalPed
	{
		get
		{
			return *(bool*)(void*)(Address + 81);
		}
		set
		{
			*(bool*)(void*)(Address + 81) = value;
		}
	}

	public unsafe bool AdditionalRappellingOrder
	{
		get
		{
			return *(bool*)(void*)(Address + 82);
		}
		set
		{
			*(bool*)(void*)(Address + 82) = value;
		}
	}

	public unsafe OrderType SwatDispatchOrder
	{
		get
		{
			return *(OrderType*)(void*)(Address + 84);
		}
		set
		{
			*(OrderType*)(void*)(Address + 84) = value;
		}
	}

	public CSwatOrder(IntPtr address)
		: base(address)
	{
	}
}
