using System;

namespace GTA;

internal class CHeliIntelligence : CVehicleIntelligence
{
	public unsafe float TimeSpentLanded
	{
		get
		{
			return *(float*)(void*)(Address + 2672);
		}
		set
		{
			*(float*)(void*)(Address + 2672) = value;
		}
	}

	public CHeliIntelligence(IntPtr address)
		: base(address)
	{
	}
}
