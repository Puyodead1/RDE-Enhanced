using System;
using GTA.Math;

namespace GTA;

internal static class CPedGeometryAnalyser
{
	private class CCanTargetCacheEntry
	{
		public Ped FromPed;

		public Ped ToPed;

		public Vector3 FromPoint;

		public Vector3 ToPoint;

		public Vector3 BlockedPosition;

		public WorldProbe Probe;

		public int TimeIssuedMs;

		public bool LosExists;

		public bool SuccessfulResultQueried;

		public bool IsEmpty()
		{
			if (FromPed.IsUsable())
			{
				return !ToPed.IsUsable();
			}
			return true;
		}

		public bool MatchesPeds(Ped pFromPed, Ped pToPed)
		{
			if (FromPed == pFromPed)
			{
				return ToPed == pToPed;
			}
			return false;
		}

		public void Init(Ped pFromPed, Ped pToPed)
		{
			FromPed = pFromPed;
			ToPed = pToPed;
			FromPoint = pFromPed.Position;
			ToPoint = pToPed.Position;
			BlockedPosition = Vector3.Zero;
			TimeIssuedMs = Time.Current;
			LosExists = (SuccessfulResultQueried = false);
			Probe?.Dispose();
			Probe = null;
		}

		public void Clear()
		{
			FromPed = (ToPed = null);
			FromPoint = (ToPoint = (BlockedPosition = Vector3.Zero));
			LosExists = (SuccessfulResultQueried = false);
			TimeIssuedMs = 0;
			Probe?.Dispose();
			Probe = null;
		}
	}

	private readonly struct CCanTargetCache
	{
		private readonly CCanTargetCacheEntry[] Cache;

		public CCanTargetCache(int entries)
		{
			Cache = new CCanTargetCacheEntry[entries];
			for (int i = 0; i < 40; i++)
			{
				Cache[i] = new CCanTargetCacheEntry();
			}
		}

		public CanTargetResult GetCachedResult(Ped pFromPed, Ped pToPed, out CCanTargetCacheEntry pFreeCacheEntry, bool bReturnOldestIfFull = false)
		{
			CCanTargetCacheEntry pFirstSlot = null;
			CCanTargetCacheEntry pOldestSlot = null;
			int iOldestTime = 0;
			int iCurrentTime = Time.Current;
			pFreeCacheEntry = null;
			for (int i = 0; i < Cache.Length; i++)
			{
				CCanTargetCacheEntry pCacheEntry = Cache[i];
				if (!pCacheEntry.MatchesPeds(pFromPed, pToPed))
				{
					if (pCacheEntry.IsEmpty())
					{
						pCacheEntry.Clear();
						pFirstSlot = pFirstSlot ?? pCacheEntry;
					}
					else if (bReturnOldestIfFull && pFirstSlot == null)
					{
						int iTimeDiff = iCurrentTime - pCacheEntry.TimeIssuedMs;
						if (iTimeDiff > iOldestTime && pCacheEntry.SuccessfulResultQueried)
						{
							pOldestSlot = pCacheEntry;
							iOldestTime = iTimeDiff;
						}
					}
					continue;
				}
				bool? flag = pCacheEntry.Probe?.IsReady();
				if (flag.HasValue)
				{
					if (flag != true)
					{
						pFreeCacheEntry = pCacheEntry;
						return CanTargetResult.NotSureYet;
					}
					pCacheEntry.Probe.GetResult(out var rProbeResult);
					pCacheEntry.LosExists = !rProbeResult.DidHit;
					pCacheEntry.BlockedPosition = rProbeResult.HitPosition;
					pCacheEntry.Probe.Dispose();
					pCacheEntry.Probe = null;
				}
				Vector3 vTargetteePos = pCacheEntry.ToPed.Position;
				float num = pCacheEntry.FromPoint.DistanceToSquared(vTargetteePos);
				float fTargetteeDist = pCacheEntry.ToPoint.DistanceToSquared(vTargetteePos);
				bool bDistExceeded = num > 0.25f || fTargetteeDist > 0.25f;
				int iTimeDelta = iCurrentTime - pCacheEntry.TimeIssuedMs;
				if (!pCacheEntry.SuccessfulResultQueried || (!bDistExceeded && iTimeDelta < 2000))
				{
					if (bDistExceeded)
					{
						pCacheEntry.TimeIssuedMs = 0;
					}
					pCacheEntry.SuccessfulResultQueried = true;
					if (!pCacheEntry.LosExists)
					{
						return CanTargetResult.CanNotTarget;
					}
					return CanTargetResult.CanTarget;
				}
				pCacheEntry.Clear();
				pFirstSlot = pFirstSlot ?? pCacheEntry;
			}
			if (pFirstSlot == null && pOldestSlot != null)
			{
				pOldestSlot.Clear();
				pFirstSlot = pOldestSlot;
			}
			pFirstSlot?.Clear();
			pFreeCacheEntry = pFirstSlot;
			return CanTargetResult.NotSureYet;
		}
	}

	private const int MaxEntries = 40;

	private const int MaxCacheTime = 2000;

	private const float MaxCacheDistanceSqr = 0.25f;

	private static readonly CCanTargetCache Cache = new CCanTargetCache(40);

	private const float MaxPedWaterDepthForVisibility = 5f;

	private const float DistanceSpottedInUnknownVehicle = 20f;

	private const float ExtendedCombatRange = 150f;

	private const float TargetInVehicleRange = 80f;

	private const float TargetInHeliMultiplier = 2f;

	public static CanTargetResult CanPedTargetPed(Ped pTargetter, Ped pTargettee, bool bAsync = true)
	{
		bool bShouldCheckLos = true;
		CSingleTargetInfo pTargetInfo = pTargetter.GetTargetting()?.FindTarget(pTargettee);
		if (pTargetInfo != null && pTargetInfo.LosStatus == LosStatus.Blocked)
		{
			Vector3 vPedPosition = pTargetter.Position;
			Vector3 vTargetPosition = pTargettee.Position;
			bool bPedCanSeeInAnyDir = pTargetter.IsInVehicle() && (pTargetter.IsInHeli || pTargetter.PopulationType == EntityPopulationType.Mission || pTargettee.IsInVehicle());
			if (pTargetter.IsInVehicle() && vPedPosition.DistanceToSquared(vTargetPosition) < 100f)
			{
				bPedCanSeeInAnyDir = true;
			}
			if (Time.Current - pTargetInfo.LastSeenExpirationTimeMs > 2500)
			{
				bPedCanSeeInAnyDir = true;
			}
			if (!bPedCanSeeInAnyDir)
			{
				Vector3 normalized = pTargetter.ForwardVector.Normalized;
				Vector3 vPedToTarget = (vTargetPosition - vPedPosition).Normalized;
				if (Vector3.Dot(normalized, vPedToTarget) < 0.3f)
				{
					bShouldCheckLos = false;
				}
			}
		}
		CanTargetOptions eTargetOptions = (CanTargetOptions)0;
		if (pTargetInfo != null && pTargetInfo.AreWhereaboutsKnown())
		{
			if (pTargetter.GetResetFlag(PedResetFlagToggles.IgnoreTargetsCoverForLos))
			{
				eTargetOptions |= CanTargetOptions.IgnoreTargetsCover;
			}
			eTargetOptions |= CanTargetOptions.UseCoverVantagePoint;
		}
		else
		{
			eTargetOptions |= CanTargetOptions.IgnoreTargetsCover;
			eTargetOptions |= CanTargetOptions.UseFOVPerception;
		}
		if (bShouldCheckLos)
		{
			if (bAsync)
			{
				return CanPedTargetPedAsync(pTargetter, pTargettee, eTargetOptions);
			}
			if (!CanPedTargetPed(pTargetter, pTargettee, eTargetOptions))
			{
				return CanTargetResult.CanNotTarget;
			}
			return CanTargetResult.CanTarget;
		}
		return CanTargetResult.CanNotTarget;
	}

	private static CanTargetResult CanPedTargetPedAsync(Ped pTargetter, Ped pTargettee, CanTargetOptions eTargetOptions = (CanTargetOptions)0, bool bDontIssueAsyncProbe = false)
	{
		CanTargetResult eCanTarget = Cache.GetCachedResult(pTargetter, pTargettee, out var pEmptyCacheEntry, !bDontIssueAsyncProbe);
		if ((uint)eCanTarget <= 1u)
		{
			return eCanTarget;
		}
		if (bDontIssueAsyncProbe)
		{
			return CanTargetResult.NotSureYet;
		}
		if (pEmptyCacheEntry == null)
		{
			if (!CanPedTargetPed(pTargetter, pTargettee, eTargetOptions))
			{
				return CanTargetResult.CanNotTarget;
			}
			return CanTargetResult.CanTarget;
		}
		if (!pEmptyCacheEntry.IsEmpty())
		{
			return CanTargetResult.NotSureYet;
		}
		pEmptyCacheEntry.Init(pTargetter, pTargettee);
		bool bLos = CanPedTargetPed(pTargetter, pTargettee, eTargetOptions, pEmptyCacheEntry);
		if (pEmptyCacheEntry.IsEmpty())
		{
			if (!bLos)
			{
				return CanTargetResult.CanNotTarget;
			}
			return CanTargetResult.CanTarget;
		}
		if (pEmptyCacheEntry.MatchesPeds(pTargetter, pTargettee))
		{
			WorldProbe probe = pEmptyCacheEntry.Probe;
			if (probe == null || probe.IsReady())
			{
				pEmptyCacheEntry.LosExists = bLos;
				if (!bLos)
				{
					return CanTargetResult.CanNotTarget;
				}
				return CanTargetResult.CanTarget;
			}
		}
		return CanTargetResult.NotSureYet;
	}

	private static bool CanPedTargetPed(Ped pTargetter, Ped pTargettee, CanTargetOptions eOptions, CCanTargetCacheEntry pCacheEntry = null)
	{
		bool bIgnoreTargetsCover = eOptions.HasFlag(CanTargetOptions.IgnoreTargetsCover);
		bool bUseCoverVantagePoint = eOptions.HasFlag(CanTargetOptions.UseCoverVantagePoint);
		if (!pTargettee.IsHealthy())
		{
			return false;
		}
		if (pTargettee == Me.Ped)
		{
			if (!Me.IsPlaying)
			{
				return false;
			}
			if (Me.Wanted.EverybodyBackOff)
			{
				return false;
			}
		}
		if (!pTargetter.IsSwimmingUnderWater && !pTargetter.GetCombatAttribute(CombatAttributes.CanSeeUnderwaterPeds) && IsPedInWaterAtDepth(pTargettee, 5f))
		{
			return false;
		}
		CPedTargetting pPedTargetting = pTargetter.GetTargetting();
		if (pPedTargetting != null)
		{
			CSingleTargetInfo pTargetInfo = pPedTargetting.FindTarget(pTargettee);
			if (pTargetInfo != null && pTargetInfo.AreWhereaboutsKnown() && pTargetInfo.TimeLastHostileActionMs > 0f && (float)Time.Current - pTargetInfo.TimeLastHostileActionMs > 5000f)
			{
				eOptions |= CanTargetOptions.UseExtendedCombatRange;
			}
		}
		if (pTargetter.IsInHeli && pTargettee.Position.Z < 0f && pTargettee.CurrentInteriorProxy != null)
		{
			return false;
		}
		if (eOptions.HasFlag(CanTargetOptions.UseFOVPerception) && !pTargetter.ComputeFieldOfViewVisibility(pTargettee))
		{
			return false;
		}
		Entity pProbeException = null;
		Vehicle pTargetteeVehicle = pTargettee.CurrentVehicle;
		Vector3 vTargetteePosition = GetModifiedTargetPosition(pTargetter, pTargettee, !bIgnoreTargetsCover & bUseCoverVantagePoint);
		if (pTargetteeVehicle.IsUsable())
		{
			eOptions |= CanTargetOptions.TargetInVehicle;
			if (pTargetter.IsInVehicle())
			{
				eOptions |= CanTargetOptions.IgnoreVehicles;
			}
			else
			{
				pProbeException = pTargetteeVehicle;
			}
			if (pTargettee == Me.Ped)
			{
				if (!pTargetteeVehicle.IsWanted && pTargetter.IsLawEnforcement() && pTargetter.PopulationType != EntityPopulationType.Mission)
				{
					eOptions |= CanTargetOptions.TargetInUnknownVehicleOrBush;
				}
				if (Me.IsWanted && pTargetteeVehicle.IsHelicopter)
				{
					eOptions |= CanTargetOptions.TargetIsWantedAndInHeli;
				}
			}
		}
		if (pTargettee == Me.Ped && pTargettee.GetResetFlag(PedResetFlagToggles.InContactWithBigFoliage) && pTargetter.IsLawEnforcement() && pTargetter.PopulationType != EntityPopulationType.Mission)
		{
			eOptions |= CanTargetOptions.TargetInUnknownVehicleOrBush;
		}
		if (eOptions.HasFlag(CanTargetOptions.IgnoreVehicleThisPedIsIn) && !eOptions.HasFlag(CanTargetOptions.IgnoreVehicles))
		{
			Vehicle pTargetterVehicle = pTargetter.CurrentVehicle;
			if (pTargetterVehicle.IsUsable())
			{
				if (pProbeException == null)
				{
					pProbeException = pTargetterVehicle;
				}
				else
				{
					pProbeException = null;
					eOptions |= CanTargetOptions.IgnoreVehicles;
				}
			}
		}
		return CanPedTargetPoint(pTargetter, vTargetteePosition, eOptions, pProbeException, pCacheEntry);
	}

	private static bool CanPedTargetPoint(Ped pTargetter, Vector3 vTarget, CanTargetOptions eTargetOptions, Entity pProbeException = null, CCanTargetCacheEntry pCacheEntry = null)
	{
		Vector3 vPedPosition = pTargetter.Position;
		Vector3 vHeadPosition = (pTargetter.Bones[Bone.SkelHead].IsValid ? pTargetter.Bones[Bone.SkelHead].Position : vPedPosition);
		vHeadPosition.X = vPedPosition.X;
		vHeadPosition.Y = vPedPosition.Y;
		if (pCacheEntry != null)
		{
			pCacheEntry.FromPoint = vHeadPosition;
			pCacheEntry.ToPoint = vTarget;
		}
		if (eTargetOptions.HasFlag(CanTargetOptions.DoDirectionalTest))
		{
			Vector3 vPedForward = pTargetter.ForwardVector.Normalized;
			if (Vector3.Dot((vTarget - vPedPosition).Normalized, vPedForward) < 0f)
			{
				return false;
			}
		}
		float fSeeingRange = pTargetter.SeeingRange;
		if (eTargetOptions.HasFlag(CanTargetOptions.TargetInUnknownVehicleOrBush))
		{
			fSeeingRange = System.Math.Min(fSeeingRange, 20f);
		}
		else
		{
			if (eTargetOptions.HasFlag(CanTargetOptions.TargetInVehicle) && pTargetter.IsInVehicle())
			{
				fSeeingRange = System.Math.Max(fSeeingRange, 80f);
			}
			if (eTargetOptions.HasFlag(CanTargetOptions.TargetIsWantedAndInHeli))
			{
				fSeeingRange = System.Math.Max(fSeeingRange, pTargetter.SeeingRange * 2f);
			}
			if (eTargetOptions.HasFlag(CanTargetOptions.UseExtendedCombatRange))
			{
				fSeeingRange = System.Math.Max(fSeeingRange, 150f);
			}
		}
		if (vPedPosition.DistanceTo(vTarget) > fSeeingRange)
		{
			return false;
		}
		IntersectFlags eIntersectFlags = IntersectFlags.LosToEntity;
		if (!eTargetOptions.HasFlag(CanTargetOptions.IgnoreVehicles))
		{
			eIntersectFlags |= IntersectFlags.Vehicles;
		}
		ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreSeeThrough | ShapeTestOptions.IgnoreNoCollision;
		if (pTargetter.GetResetFlag(PedResetFlagToggles.DisableSeeThroughChecksWhenTargeting))
		{
			eOptionsFlags = (ShapeTestOptions)0;
		}
		WorldProbe pProbe = new WorldProbe(WorldProbe.ProbeData.CreateLOSProbe(vHeadPosition, vTarget, eIntersectFlags, pProbeException, eOptionsFlags, pCacheEntry == null));
		pProbe.Submit();
		if (pProbe.GetResult(out var rProbeResult) == ShapeTestStatus.Ready)
		{
			bool bLos = !rProbeResult.DidHit;
			if (pCacheEntry != null)
			{
				pCacheEntry.LosExists = bLos;
				pCacheEntry.BlockedPosition = rProbeResult.HitPosition;
			}
			return bLos;
		}
		if (pCacheEntry != null)
		{
			pCacheEntry.Probe = pProbe;
		}
		return true;
	}

	private static bool IsPedInWaterAtDepth(Ped ped, float depth)
	{
		if (ped.IsInVehicle())
		{
			return false;
		}
		if (!ped.IsInWater)
		{
			return false;
		}
		Vector3 position = ped.Position;
		if (!Water.GetWaterLevelNoWaves(new Vector3(position.X, position.Y, System.Math.Min(position.Z, position.ApproxTopZ())), out var waterheight))
		{
			return false;
		}
		if (waterheight - position.Z <= depth)
		{
			return false;
		}
		return true;
	}

	private static Vector3 GetModifiedTargetPosition(Ped pTargetter, Ped pTargettee, bool bUseCoverVantagePoint = false)
	{
		Vector3 vTargetterPosition = pTargetter.Position;
		Vector3 vTargetteePosition = pTargettee.Position;
		bool bIsTargetInCover = pTargettee.IsInCover;
		Vector3 vTargetPosition = vTargetteePosition;
		if (pTargettee.Bones[Bone.SkelHead].IsValid)
		{
			vTargetPosition = pTargettee.Bones[Bone.SkelHead].Position;
			if (!bIsTargetInCover)
			{
				vTargetPosition.X = vTargetteePosition.X;
				vTargetPosition.Y = vTargetteePosition.Y;
			}
		}
		if (bUseCoverVantagePoint && vTargetterPosition.DistanceTo(vTargetteePosition) >= 2f && pTargettee.IsInCover)
		{
			vTargetPosition.X += (pTargettee.IsInCoverFacingLeft ? (-0.85f) : 0.8f);
			vTargetPosition.Y += -0.85f;
			vTargetPosition.Z += (pTargettee.IsInHighCover() ? 0f : 0.45f);
		}
		return vTargetPosition;
	}
}
