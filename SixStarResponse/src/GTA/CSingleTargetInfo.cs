using System;
using GTA.Math;
using SixStar;

namespace GTA;

internal class CSingleTargetInfo
{
	private readonly IntPtr Address;

	public unsafe Vector4 LastPositionSeenAndDistance
	{
		get
		{
			return *(Vector4*)(void*)Address;
		}
		set
		{
			*(Vector4*)(void*)Address = value;
		}
	}

	public unsafe float LastDirectionSeenMovingIn
	{
		get
		{
			return *(float*)(void*)(Address + 20);
		}
		set
		{
			*(float*)(void*)(Address + 20) = value;
		}
	}

	public unsafe IntPtr EntityAddress
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 24);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 24) = value;
		}
	}

	public unsafe IntPtr BlockedByFriendlyPedAddress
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

	public unsafe float TotalScore
	{
		get
		{
			return *(float*)(void*)(Address + 40);
		}
		set
		{
			*(float*)(void*)(Address + 40) = value;
		}
	}

	public unsafe uint TimeExpiringMs
	{
		get
		{
			return *(uint*)(void*)(Address + 44);
		}
		set
		{
			*(uint*)(void*)(Address + 44) = value;
		}
	}

	public unsafe uint LastSeenExpirationTimeMs
	{
		get
		{
			return *(uint*)(void*)(Address + 48);
		}
		set
		{
			*(uint*)(void*)(Address + 48) = value;
		}
	}

	public unsafe LosStatus LosStatus
	{
		get
		{
			return (LosStatus)(*(byte*)(void*)(Address + 52) & 7);
		}
		set
		{
			SetLosStatus(Address + 52, value);
		}
	}

	public unsafe bool LosBlockedNear
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(0);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(0, value);
		}
	}

	public unsafe bool NeverScored
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(1);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(1, value);
		}
	}

	public unsafe bool LastSeenInVehicle
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(2);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(2, value);
		}
	}

	public unsafe bool LosWasDoneAsync
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(3);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(3, value);
		}
	}

	public unsafe bool IsBeingTargeted
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(4);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(4, value);
		}
	}

	public unsafe bool HasEverHadClearLos
	{
		get
		{
			return (*(byte*)(void*)(Address + 56)).GetBit(5);
		}
		set
		{
			(*(byte*)(void*)(Address + 56)).SetBit(5, value);
		}
	}

	public unsafe byte CalcHeadingAndVehicleCountdown
	{
		get
		{
			return *(byte*)(void*)(Address + 57);
		}
		set
		{
			*(byte*)(void*)(Address + 57) = value;
		}
	}

	public unsafe float VisibleTimer
	{
		get
		{
			return *(float*)(void*)(Address + 60);
		}
		set
		{
			*(float*)(void*)(Address + 60) = value;
		}
	}

	public unsafe float BlockedTimer
	{
		get
		{
			return *(float*)(void*)(Address + 64);
		}
		set
		{
			*(float*)(void*)(Address + 64) = value;
		}
	}

	public unsafe float TimeLastHostileActionMs
	{
		get
		{
			return *(float*)(void*)(Address + 68);
		}
		set
		{
			*(float*)(void*)(Address + 68) = value;
		}
	}

	public Vector3 LastPositionSeen => (Vector3)LastPositionSeenAndDistance;

	public Entity Entity => Memory.GetEntityFromAddress(EntityAddress);

	public Ped BlockedByFriendlyPed => Memory.GetEntityFromAddress(BlockedByFriendlyPedAddress) as Ped;

	private CSingleTargetInfo(IntPtr address)
	{
		Address = address;
	}

	private unsafe static void SetLosStatus(IntPtr address, LosStatus status)
	{
		void* intPtr = (void*)address;
		*(byte*)intPtr = (byte)(*(byte*)intPtr & 0xF8);
		void* intPtr2 = (void*)address;
		*(byte*)intPtr2 = (byte)((int)(*(byte*)intPtr2) | (int)status);
	}

	public void Revalidate()
	{
		TimeExpiringMs = (uint)(Time.Current + 10000);
	}

	public bool AreWhereaboutsKnown()
	{
		if (LastSeenExpirationTimeMs > Time.Current)
		{
			return true;
		}
		Entity entity = Entity;
		if ((object)entity != null && entity.Position.DistanceTo(LastPositionSeen) < 10f)
		{
			return true;
		}
		return false;
	}

	public void Reset()
	{
		LastPositionSeenAndDistance = Vector4.Zero;
		LastDirectionSeenMovingIn = 0f;
		EntityAddress = IntPtr.Zero;
		BlockedByFriendlyPedAddress = IntPtr.Zero;
		TotalScore = 0f;
		TimeExpiringMs = 0u;
		LastSeenExpirationTimeMs = 0u;
		LosStatus = LosStatus.Unchecked;
		LosBlockedNear = false;
		NeverScored = true;
		LastSeenInVehicle = false;
		LosWasDoneAsync = false;
		IsBeingTargeted = false;
		HasEverHadClearLos = false;
		CalcHeadingAndVehicleCountdown = 0;
		VisibleTimer = 0f;
		BlockedTimer = 0f;
		TimeLastHostileActionMs = 0f;
	}

	public static CSingleTargetInfo Create(IntPtr address)
	{
		if (address == IntPtr.Zero)
		{
			return null;
		}
		CSingleTargetInfo target = new CSingleTargetInfo(address);
		if (target.TimeExpiringMs <= Time.Current)
		{
			return null;
		}
		return target;
	}
}
