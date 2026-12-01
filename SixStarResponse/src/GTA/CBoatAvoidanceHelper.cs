using System;

namespace GTA;

internal class CBoatAvoidanceHelper
{
	private readonly IntPtr Address;

	public unsafe float TimeOutOfWater
	{
		get
		{
			return *(float*)(void*)(Address + 84);
		}
		set
		{
			*(float*)(void*)(Address + 84) = value;
		}
	}

	public CBoatAvoidanceHelper(IntPtr address)
	{
		Address = address;
	}
}
