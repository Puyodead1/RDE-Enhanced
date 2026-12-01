using System;
using GTA.Math;

namespace GTA;

internal class CWanted
{
	private readonly IntPtr Address;

	public unsafe int CrimeScore
	{
		get
		{
			return *(int*)(void*)(Address + 32);
		}
		set
		{
			*(int*)(void*)(Address + 32) = value;
		}
	}

	public unsafe int CrimeScoreBeforeParole
	{
		get
		{
			return *(int*)(void*)(Address + 36);
		}
		set
		{
			*(int*)(void*)(Address + 36) = value;
		}
	}

	public unsafe uint LastTimeWantedLevelChanged
	{
		get
		{
			return *(uint*)(void*)(Address + 40);
		}
		set
		{
			*(uint*)(void*)(Address + 40) = value;
		}
	}

	public unsafe uint TimeWhenNewWantedLevelTakesEffect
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

	public unsafe int TimeOutsideCircle
	{
		get
		{
			return *(int*)(void*)(Address + 48);
		}
		set
		{
			*(int*)(void*)(Address + 48) = value;
		}
	}

	public unsafe int TimeOfParole
	{
		get
		{
			return *(int*)(void*)(Address + 52);
		}
		set
		{
			*(int*)(void*)(Address + 52) = value;
		}
	}

	public unsafe float Multiplier
	{
		get
		{
			return *(float*)(void*)(Address + 56);
		}
		set
		{
			*(float*)(void*)(Address + 56) = value;
		}
	}

	public unsafe float Difficulty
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

	public unsafe float TimeSinceLastDifficultyUpdate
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

	public unsafe byte MaxCopCarsInPursuit
	{
		get
		{
			return *(byte*)(void*)(Address + 68);
		}
		set
		{
			*(byte*)(void*)(Address + 68) = value;
		}
	}

	public unsafe Vector3 InitialSearchPosition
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

	public unsafe Vector3 LastSpottedByPolice
	{
		get
		{
			return *(Vector3*)(void*)(Address + 96);
		}
		set
		{
			*(Vector3*)(void*)(Address + 96) = value;
		}
	}

	public unsafe Vector3 CurrentSearchAreaCenter
	{
		get
		{
			return *(Vector3*)(void*)(Address + 112);
		}
		set
		{
			*(Vector3*)(void*)(Address + 112) = value;
		}
	}

	public unsafe uint TimeSearchLastRefocused
	{
		get
		{
			return *(uint*)(void*)(Address + 128);
		}
		set
		{
			*(uint*)(void*)(Address + 128) = value;
		}
	}

	public unsafe uint TimeLastSpotted
	{
		get
		{
			return *(uint*)(void*)(Address + 132);
		}
		set
		{
			*(uint*)(void*)(Address + 132) = value;
		}
	}

	public unsafe uint TimeFirstSpotted
	{
		get
		{
			return *(uint*)(void*)(Address + 136);
		}
		set
		{
			*(uint*)(void*)(Address + 136) = value;
		}
	}

	public unsafe uint TimeHiddenEvasionStarted
	{
		get
		{
			return *(uint*)(void*)(Address + 140);
		}
		set
		{
			*(uint*)(void*)(Address + 140) = value;
		}
	}

	public unsafe uint TimeHiddenWhenEvasionReset
	{
		get
		{
			return *(uint*)(void*)(Address + 144);
		}
		set
		{
			*(uint*)(void*)(Address + 144) = value;
		}
	}

	public unsafe uint TimeInitialSearchAreaWillTimeOut
	{
		get
		{
			return *(uint*)(void*)(Address + 148);
		}
		set
		{
			*(uint*)(void*)(Address + 148) = value;
		}
	}

	public unsafe uint LastEvasionTime
	{
		get
		{
			return *(uint*)(void*)(Address + 152);
		}
		set
		{
			*(uint*)(void*)(Address + 152) = value;
		}
	}

	public unsafe float TimeEvading
	{
		get
		{
			return *(float*)(void*)(Address + 156);
		}
		set
		{
			*(float*)(void*)(Address + 156) = value;
		}
	}

	public unsafe ushort ChanceOnRoadBlock
	{
		get
		{
			return *(ushort*)(void*)(Address + 160);
		}
		set
		{
			*(ushort*)(void*)(Address + 160) = value;
		}
	}

	public unsafe bool PoliceBackOff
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

	public unsafe bool PoliceBackOffGarage
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(1);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(1, value);
		}
	}

	public unsafe bool EverybodyBackOff
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(2);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(2, value);
		}
	}

	public unsafe bool AllRandomsFlee
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(3);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(3, value);
		}
	}

	public unsafe bool AllNeutralRandomsFlee
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(4);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(4, value);
		}
	}

	public unsafe bool AllRandomsOnlyAttackWithGuns
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(5);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(5, value);
		}
	}

	public unsafe bool IgnoreLowPriorityShockingEvents
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(6);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(6, value);
		}
	}

	public unsafe bool DontDispatchCopsForThisPlayer
	{
		get
		{
			return (*(byte*)(void*)(Address + 162)).GetBit(7);
		}
		set
		{
			(*(byte*)(void*)(Address + 162)).SetBit(7, value);
		}
	}

	public unsafe bool MaintainFlashingStarAfterOffence
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(0);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(0, value);
		}
	}

	public unsafe bool CenterWantedPosition
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(1);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(1, value);
		}
	}

	public unsafe bool SuppressLosingWantedLevelIfHiddenThisFrame
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(2);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(2, value);
		}
	}

	public unsafe bool AllowEvasionHUDIfDisablingHiddenEvasionThisFrame
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(3);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(3, value);
		}
	}

	public unsafe bool HasLeftInitialSearchArea
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(4);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(4, value);
		}
	}

	public unsafe bool DisableCallPoliceThisFrame
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(5);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(5, value);
		}
	}

	public unsafe bool LawPedCanAttackNonWantedPlayer
	{
		get
		{
			return (*(byte*)(void*)(Address + 163)).GetBit(6);
		}
		set
		{
			(*(byte*)(void*)(Address + 163)).SetBit(6, value);
		}
	}

	public unsafe float CurrentChaseTimeCounter
	{
		get
		{
			return *(float*)(void*)(Address + 164);
		}
		set
		{
			*(float*)(void*)(Address + 164) = value;
		}
	}

	public unsafe float CurrentChaseTimeCounterMaxStar
	{
		get
		{
			return *(float*)(void*)(Address + 168);
		}
		set
		{
			*(float*)(void*)(Address + 168) = value;
		}
	}

	public unsafe int TimeBeforeAllowReporting
	{
		get
		{
			return *(int*)(void*)(Address + 172);
		}
		set
		{
			*(int*)(void*)(Address + 172) = value;
		}
	}

	public unsafe bool TimeCounting
	{
		get
		{
			return *(bool*)(void*)(Address + 176);
		}
		set
		{
			*(bool*)(void*)(Address + 176) = value;
		}
	}

	public unsafe bool TimeCountingMaxStar
	{
		get
		{
			return *(bool*)(void*)(Address + 177);
		}
		set
		{
			*(bool*)(void*)(Address + 177) = value;
		}
	}

	public unsafe bool IsOutsideCircle
	{
		get
		{
			return *(bool*)(void*)(Address + 178);
		}
		set
		{
			*(bool*)(void*)(Address + 178) = value;
		}
	}

	public unsafe int WantedLevelOld
	{
		get
		{
			return *(int*)(void*)(Address + 180);
		}
		set
		{
			*(int*)(void*)(Address + 180) = value;
		}
	}

	public unsafe int WantedLevel
	{
		get
		{
			return *(int*)(void*)(Address + 184);
		}
		set
		{
			*(int*)(void*)(Address + 184) = value;
		}
	}

	public unsafe int WantedLevelBeforeParole
	{
		get
		{
			return *(int*)(void*)(Address + 188);
		}
		set
		{
			*(int*)(void*)(Address + 188) = value;
		}
	}

	public unsafe int NewCrimeScore
	{
		get
		{
			return *(int*)(void*)(Address + 192);
		}
		set
		{
			*(int*)(void*)(Address + 192) = value;
		}
	}

	public unsafe uint WantedLevelCharId
	{
		get
		{
			return *(uint*)(void*)(Address + 196);
		}
		set
		{
			*(uint*)(void*)(Address + 196) = value;
		}
	}

	public unsafe IntPtr WantedIncident
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 200);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 200) = value;
		}
	}

	public unsafe IntPtr CrimesBeingQd
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 208);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 208) = value;
		}
	}

	public unsafe int MaxCrimesBeingQd
	{
		get
		{
			return *(int*)(void*)(Address + 216);
		}
		set
		{
			*(int*)(void*)(Address + 216) = value;
		}
	}

	public unsafe uint TimeHeliRefuelComplete
	{
		get
		{
			return *(uint*)(void*)(Address + 220);
		}
		set
		{
			*(uint*)(void*)(Address + 220) = value;
		}
	}

	public unsafe uint LastTimeOfScannerRefuelReport
	{
		get
		{
			return *(uint*)(void*)(Address + 224);
		}
		set
		{
			*(uint*)(void*)(Address + 224) = value;
		}
	}

	public unsafe uint DisableRelationshipGroupHashResetThisFrame
	{
		get
		{
			return *(uint*)(void*)(Address + 228);
		}
		set
		{
			*(uint*)(void*)(Address + 228) = value;
		}
	}

	public unsafe IntPtr TacticalAnalysis
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 1016);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 1016) = value;
		}
	}

	public unsafe float TimeSinceLastHostileAction
	{
		get
		{
			return *(float*)(void*)(Address + 1024);
		}
		set
		{
			*(float*)(void*)(Address + 1024) = value;
		}
	}

	public unsafe byte MaxCopsInPursuit
	{
		get
		{
			return *(byte*)(void*)(Address + 1028);
		}
		set
		{
			*(byte*)(void*)(Address + 1028) = value;
		}
	}

	public unsafe bool StoredPoliceBackOff
	{
		get
		{
			return *(bool*)(void*)(Address + 1216);
		}
		set
		{
			*(bool*)(void*)(Address + 1216) = value;
		}
	}

	public unsafe bool ShouldDelayResponse
	{
		get
		{
			return *(bool*)(void*)(Address + 1217);
		}
		set
		{
			*(bool*)(void*)(Address + 1217) = value;
		}
	}

	public unsafe bool HasCopArrivalAudioPlayed
	{
		get
		{
			return *(bool*)(void*)(Address + 1218);
		}
		set
		{
			*(bool*)(void*)(Address + 1218) = value;
		}
	}

	public unsafe bool HasCopSeesWeaponAudioPlayed
	{
		get
		{
			return *(bool*)(void*)(Address + 1219);
		}
		set
		{
			*(bool*)(void*)(Address + 1219) = value;
		}
	}

	public unsafe uint TimeCurrentAmnestyEnds
	{
		get
		{
			return *(uint*)(void*)(Address + 1220);
		}
		set
		{
			*(uint*)(void*)(Address + 1220) = value;
		}
	}

	public unsafe uint TimeWantedLevelCleared
	{
		get
		{
			return *(uint*)(void*)(Address + 1224);
		}
		set
		{
			*(uint*)(void*)(Address + 1224) = value;
		}
	}

	public unsafe float TimeUntilEvasionStarts
	{
		get
		{
			return *(float*)(void*)(Address + 1228);
		}
		set
		{
			*(float*)(void*)(Address + 1228) = value;
		}
	}

	public unsafe uint LastTimeWantedSetByScript
	{
		get
		{
			return *(uint*)(void*)(Address + 1232);
		}
		set
		{
			*(uint*)(void*)(Address + 1232) = value;
		}
	}

	public unsafe int WantedLevelLastSetFrom
	{
		get
		{
			return *(int*)(void*)(Address + 1236);
		}
		set
		{
			*(int*)(void*)(Address + 1236) = value;
		}
	}

	public unsafe uint LastTimeWantedLevelClearedByScript
	{
		get
		{
			return *(uint*)(void*)(Address + 1240);
		}
		set
		{
			*(uint*)(void*)(Address + 1240) = value;
		}
	}

	public unsafe IntPtr PedAddress
	{
		get
		{
			return *(IntPtr*)(void*)(Address + 1248);
		}
		set
		{
			*(IntPtr*)(void*)(Address + 1248) = value;
		}
	}

	public CWanted(IntPtr address)
	{
		Address = address;
	}
}
