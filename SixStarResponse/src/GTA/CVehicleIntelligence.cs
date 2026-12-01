using System;

namespace GTA;

internal class CVehicleIntelligence
{
	protected readonly IntPtr Address;

	public CVehicleIntelligence(IntPtr address)
	{
		Address = address;
	}

	public unsafe CBoatAvoidanceHelper GetBoatAvoidanceHelper()
	{
		IntPtr pBoatAvoidanceHelper = *(IntPtr*)(void*)(Address + 1808);
		if (pBoatAvoidanceHelper == IntPtr.Zero)
		{
			return null;
		}
		return new CBoatAvoidanceHelper(pBoatAvoidanceHelper);
	}
}
