using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using SixStar.Objects;

namespace SixStar.Helpers;

public static class Dispatch
{
	public struct AreaOverride
	{
		public Geometry.IArea Area;

		public Vector3 Override;
	}

	public static HashSet<AreaOverride> LocationForNearestCarNodeOverrides = new HashSet<AreaOverride>
	{
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-400.4f, -1904.8f, 47.4f),
				End = new Vector3(-248.2f, -2032.5f, 90f),
				Width = 150f
			},
			Override = new Vector3(-252f, -1824f, 28f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-3432.5f, 967.6f, 1.2f),
				End = new Vector3(-3238f, 967.6f, 14.6f),
				Width = 75f
			},
			Override = new Vector3(-3229.3f, 967.6f, 12.2f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(529.2f, -3397f, 0f),
				End = new Vector3(526.7f, -3021.1f, 56f),
				Width = 185f
			},
			Override = new Vector3(556.7f, -3014.3f, 5.2f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-110f, -615.5f, 35.4f),
				End = new Vector3(-135.7f, -606.5999f, 61.6f),
				Width = 150f
			},
			Override = new Vector3(-85.3f, -613.8f, 35.4f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-204.4f, -571.7f, 33.7f),
				End = new Vector3(-133f, -598.2f, 61.8f),
				Width = 95f
			},
			Override = new Vector3(-229.8f, -580.5f, 33.6f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-191.4f, -664.5f, 33.2f),
				End = new Vector3(-179.6f, -632f, 62f),
				Width = 85f
			},
			Override = new Vector3(-200f, -671.3f, 33f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-163.7f, -93.7f, 116f),
				End = new Vector3(-256.9f, -380f, 65.1f),
				Width = 160f
			},
			Override = new Vector3(-221.5f, -212.2f, 48.3f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-807f, 138f, 58.3f),
				End = new Vector3(-805f, 196f, 87.2f),
				Width = 87f
			},
			Override = new Vector3(-862.8f, 160.1f, 64.7f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-1588.3f, -967f, 12.3f),
				End = new Vector3(-1730.3f, -1142.9f, 55f),
				Width = 135f
			},
			Override = new Vector3(-1634.2f, -995.7f, 12.2f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(-1730.3f, -1142.9f, 12.3f),
				End = new Vector3(-1835f, -1267f, 55f),
				Width = 135f
			},
			Override = new Vector3(-1738.3f, -1117.8f, 12.5f)
		},
		new AreaOverride
		{
			Area = new Geometry.AngledArea
			{
				Start = new Vector3(488.4f, -2120.3f, 5.9f),
				End = new Vector3(481.1f, -2128.8f, 54.4f),
				Width = 10f
			},
			Override = new Vector3(472f, -2116.3f, 16.7f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(-970.681f, -2689.634f, 26f),
				End = new Vector3(-880.188f, -2621.037f, 120f)
			},
			Override = new Vector3(-913.58f, -2658.72f, 14.12f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(-957.107f, -2695.732f, 10f),
				End = new Vector3(-892.254f, -2642.378f, 120f)
			},
			Override = new Vector3(-913.58f, -2658.72f, 14.12f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(-993.304f, -2654.573f, 26f),
				End = new Vector3(-942.025f, -2627.134f, 120f)
			},
			Override = new Vector3(-945.07f, -2571.38f, 13.83f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(-1050.615f, -2643.902f, 26f),
				End = new Vector3(-961.631f, -2579.878f, 120f)
			},
			Override = new Vector3(-1036.36f, -2587.29f, 14.12f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3369.932f, 3633.537f, 10f),
				End = new Vector3(3644.426f, 3828.659f, 120f)
			},
			Override = new Vector3(3419.52f, 3757.74f, 30.57f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3486.32f, -4839.75f, 100f),
				End = new Vector3(3569.47f, -4544.64f, 220f)
			},
			Override = new Vector3(3517.73f, -4872.21f, 111.76f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3197.17f, -4702.09f, 100f),
				End = new Vector3(3270.66f, -4498.2f, 220f)
			},
			Override = new Vector3(3223.3f, -4704.42f, 112.86f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3270.66f, -4702.09f, 100f),
				End = new Vector3(3486.32f, -4544.64f, 220f)
			},
			Override = new Vector3(3408.07f, -4852.82f, 111.81f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3228.06f, -5232.61f, 100f),
				End = new Vector3(3354.92f, -4834.54f, 220f)
			},
			Override = new Vector3(3408.07f, -4852.82f, 111.81f)
		},
		new AreaOverride
		{
			Area = new Geometry.BoxArea
			{
				Start = new Vector3(3196.28f, -5227.06f, 100f),
				End = new Vector3(3228.06f, -4834.54f, 220f)
			},
			Override = new Vector3(3200.54f, -4833.9f, 111.82f)
		}
	};

	private static readonly HashSet<Geometry.BoxArea> WaterZoneOverrides = new HashSet<Geometry.BoxArea>(2)
	{
		new Geometry.BoxArea
		{
			Start = new Vector2(-346.284f, -2669.817f),
			End = new Vector2(508.868f, -2221.646f)
		},
		new Geometry.BoxArea
		{
			Start = new Vector2(508.868f, -2669.817f),
			End = new Vector2(845.198f, -2428.963f)
		}
	};

	public static bool IsInsideWaterZoneOverride(Vector2 vPosition)
	{
		foreach (Geometry.BoxArea waterZoneOverride in WaterZoneOverrides)
		{
			if (waterZoneOverride.IsPointInArea(vPosition))
			{
				Log.Write(Log.Level.VERBOSE, "IsInsideWaterZoneOverride", "Inside water override!");
				return true;
			}
		}
		return false;
	}

	private static PathNode FindDispatchNodeFromPosition(Vector3 vPosition, float fMaxRange = 10000f)
	{
		foreach (AreaOverride x in LocationForNearestCarNodeOverrides)
		{
			if (x.Area.IsPointInArea(vPosition))
			{
				vPosition = x.Override;
				Log.Write(Log.Level.VERBOSE, "GetNearestVehicleNode", "Inside location override!");
				break;
			}
		}
		return PathFind.GetClosestVehicleNode(vPosition, fMaxRange, (VehiclePathNodePropertyFlags vehiclePathNodePropertyFlags) => !vehiclePathNodePropertyFlags.HasFlag(VehiclePathNodePropertyFlags.Boat));
	}

	public static Vector3 GetDirectionForPed(Ped pTarget)
	{
		Entity pEntityForDirection = pTarget;
		if (pTarget.IsInVehicle())
		{
			pEntityForDirection = pTarget.CurrentVehicle;
		}
		Vector3 vForwardVector = pEntityForDirection.ForwardVector;
		return (pEntityForDirection.Velocity.Normalized + vForwardVector).Normalized;
	}

	private static bool CanSpawnVehicleAtPosition(Vector3 vPosition, bool bIgnoreViewportCheck = false)
	{
		if (!bIgnoreViewportCheck && GameplayCamera.Position.DistanceTo(vPosition) < 125f && Screen.IsSphereVisible(vPosition, 5f))
		{
			return false;
		}
		if (Native.IsAreaOccupiedByMissionEntity(vPosition, 5f))
		{
			return false;
		}
		return true;
	}

	public static bool CanSpawnVehicleInFront(Ped pTarget, out bool bWaitPulledOver)
	{
		bWaitPulledOver = false;
		bool bWaitCruising = false;
		if (!SixStarResponse.AllowSpawnInFront)
		{
			return false;
		}
		if (pTarget != Me.Ped || !Me.IsWanted)
		{
			return false;
		}
		if (!pTarget.IsInVehicle())
		{
			return false;
		}
		bool bIsAnyoneWaitingInFront = false;
		bool bIsAnyoneWaitingInFrontCruising = false;
		bool bIsAnyoneWaitingInFrontPulledOver = false;
		foreach (Spawned value in EntityMonitor.SpawnedVehicles.Values)
		{
			foreach (Ped pPed in value.Passengers)
			{
				if (pPed.IsUsable() && pPed.IsDriving())
				{
					if (!(pPed.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: var policeDispatchOrder }))
					{
						break;
					}
					switch (policeDispatchOrder)
					{
					case CPoliceOrder.OrderType.PO_WANTED_WAIT_CRUISING_AS_DRIVER:
						bIsAnyoneWaitingInFront = true;
						bIsAnyoneWaitingInFrontCruising = true;
						break;
					case CPoliceOrder.OrderType.PO_WANTED_WAIT_PULLED_OVER_AS_DRIVER:
						bIsAnyoneWaitingInFront = true;
						bIsAnyoneWaitingInFrontPulledOver = true;
						break;
					}
				}
			}
		}
		bool bCanWaitCruising = true;
		bool bCanWaitPulledOver = true;
		if (bIsAnyoneWaitingInFrontPulledOver)
		{
			bCanWaitPulledOver = false;
		}
		bool bIsOnHighway = Me.Player.IsDrivingOnHighway();
		if (!bIsOnHighway)
		{
			if (bIsAnyoneWaitingInFrontCruising)
			{
				bCanWaitCruising = false;
			}
		}
		else
		{
			bCanWaitPulledOver = false;
		}
		if (!bCanWaitPulledOver && !bCanWaitCruising)
		{
			return false;
		}
		bool bForceWaitInFront = false;
		if ((bCanWaitPulledOver | bCanWaitCruising) && !bIsAnyoneWaitingInFront)
		{
			float fWantedDifficulty = Me.Player.GetWanted()?.Difficulty ?? 0.5f;
			float fChances = 0.25f + 0.5f * Math.Min(fWantedDifficulty, 0.4f) / 0.4f;
			if (RandomNumber.GetFloat(0.0, 1.0) < fChances)
			{
				bForceWaitInFront = true;
			}
		}
		if (bForceWaitInFront)
		{
			if (bCanWaitPulledOver && !bCanWaitCruising)
			{
				bWaitPulledOver = true;
			}
			else if (!bCanWaitPulledOver & bCanWaitCruising)
			{
				bWaitCruising = true;
			}
			else if (RandomNumber.GetBool())
			{
				bWaitPulledOver = true;
			}
			else
			{
				bWaitCruising = true;
			}
		}
		else
		{
			if (bCanWaitPulledOver && RandomNumber.GetFloat(0.0, 1.0) < 0.1f)
			{
				bWaitPulledOver = true;
			}
			if (!bWaitPulledOver & bCanWaitCruising)
			{
				float fChances2 = 0.1f;
				if (bIsOnHighway)
				{
					fChances2 = ((!(Me.Speed > 7.5f)) ? 0.25f : 0.6f);
				}
				if (RandomNumber.GetFloat(0.0, 1.0) < fChances2)
				{
					bWaitCruising = true;
				}
			}
		}
		if (!bWaitCruising && !bWaitPulledOver)
		{
			return false;
		}
		return true;
	}

	public static bool FindSpawnPointForAutomobile(Ped pTarget, float fMinDistance, float fMaxDistance, out Matrix mSpawnMatrix, int iMaxSpawnPointsToSearch = 16)
	{
		mSpawnMatrix = Matrix.Zero;
		float fWantedDifficulty = 0f;
		Vector3 vTargetPosition;
		if (pTarget == Me.Ped && Me.IsWanted)
		{
			vTargetPosition = Me.WantedSearchCenterPosition;
			fWantedDifficulty = Me.Player.GetWanted()?.Difficulty ?? 0f;
		}
		else
		{
			vTargetPosition = pTarget.Position;
		}
		if (fWantedDifficulty <= 0f)
		{
			int iWantedLevel = ((!(pTarget == Me.Ped)) ? IncidentManager.WantedLevel : Me.NativeWantedLevel);
			switch (Math.Min(iWantedLevel, 5))
			{
			case 1:
				fWantedDifficulty = 0.2f;
				break;
			case 2:
				fWantedDifficulty = 0.3f;
				break;
			case 3:
				fWantedDifficulty = 0.5f;
				break;
			case 4:
				fWantedDifficulty = 0.75f;
				break;
			case 5:
				fWantedDifficulty = 1f;
				break;
			}
		}
		float fDistanceWeight = 0f + 2.5f * Math.Min(fWantedDifficulty, 1f) / 1f;
		float fDirectionWeight = 0f + 1.5f * Math.Min(fWantedDifficulty, 1f) / 1f;
		float fRandomnessWeight = 2f + -1f * Math.Min(fWantedDifficulty, 1f) / 1f;
		PathNode pNearestNode = FindDispatchNodeFromPosition(vTargetPosition, fMaxDistance);
		if (pNearestNode == null)
		{
			Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", "No valid dispatch node was found...");
			return false;
		}
		Vector3 vNearestNode = pNearestNode.Position;
		float fRange = RandomNumber.Get(fMinDistance, fMaxDistance);
		Dictionary<PathNode, CPathFind.SpawnPoint> sAllPoints = new Dictionary<PathNode, CPathFind.SpawnPoint>(iMaxSpawnPointsToSearch);
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", $"Nearest node Position: {vNearestNode} - Range: {fRange}");
		bool bTargetMovingFast = pTarget.IsInVehicle() && pTarget.Speed > 10f;
		Vector3 vTargetDirection = (bTargetMovingFast ? GetDirectionForPed(pTarget) : Vector3.Zero);
		IEnumerable<Vector3> vAllVehPositions = (from s in EntityMonitor.SpawnedVehicles
			select s.Value.Vehicle into v
			where v.IsUsable()
			select v.Position).Union(Roadblocks.RoadblockLocations);
		for (int i = 0; i < iMaxSpawnPointsToSearch; i++)
		{
			float fAngle = 360f * (float)i * 0.0174533f / (float)iMaxSpawnPointsToSearch;
			Vector3 vDirection = new Vector3
			{
				X = fAngle.Sin(),
				Y = fAngle.Cos(),
				Z = 0f
			};
			if (CPathFind.FindSpawnPointInDirection(pNearestNode, vDirection, fRange, out var sPoint))
			{
				Vector3 vPoint = sPoint.Node.Position;
				float fDistanceScore = 0f;
				float fDirectionScore = 0f;
				float fRandomScore = 0f;
				float fMaxDist = 2f * fRange;
				fDistanceScore = Math.Max(Math.Min(vAllVehPositions.Any() ? vAllVehPositions.Select((Vector3 p) => p.DistanceTo(vPoint)).Min() : fMaxDist, fMaxDist), 0f) / fMaxDist;
				if (bTargetMovingFast)
				{
					fDirectionScore = (Vector3.Dot((vPoint - vTargetPosition).Normalized, vTargetDirection) + 1f) / 2f;
				}
				fRandomScore = RandomNumber.GetFloat(0.0, 1.0);
				float fTotalScore = fDistanceScore * fDistanceWeight + fDirectionScore * fDirectionWeight + fRandomScore * fRandomnessWeight;
				Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", $"Position: {vPoint}; Distance score: {fDistanceScore}; Direction score: {fDirectionScore}; Random score: {fRandomScore}");
				float fMaxScore = (sAllPoints.ContainsKey(sPoint.Node) ? sAllPoints[sPoint.Node].Score : float.MinValue);
				sPoint.Score = Math.Max(fTotalScore, fMaxScore);
				sAllPoints[sPoint.Node] = sPoint;
			}
		}
		if (sAllPoints.Count == 0)
		{
			Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", "No spawn points were found...");
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", $"Found {sAllPoints.Count} distinct spawn points...");
		CPathFind.SpawnPoint? sFinalPoint = null;
		foreach (CPathFind.SpawnPoint sPoint2 in sAllPoints.Values)
		{
			if ((!sFinalPoint.HasValue || sPoint2.Score > sFinalPoint?.Score) && CanSpawnVehicleAtPosition(sPoint2.Matrix.GetD()))
			{
				sFinalPoint = sPoint2;
			}
		}
		if (!sFinalPoint.HasValue)
		{
			Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", "All positions are occupied or in view of player!");
			return false;
		}
		CPathFind.SpawnPoint sSpawnPoint = sFinalPoint.Value;
		mSpawnMatrix = sSpawnPoint.Matrix;
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", $"Best Position: {sSpawnPoint.Node.Position}");
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointForAutomobile", $"Final Position: {mSpawnMatrix.GetD()}");
		return true;
	}

	public static bool FindSpawnPointInFrontForAutomobile(Ped pTarget, float fMinDistance, float fMaxDistance, bool bWaitPulledOver, out Matrix mSpawnMatrix)
	{
		mSpawnMatrix = Matrix.Zero;
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointInFrontForAutomobile", "Attempting to generate a spawn point in front...");
		Vector3 vTargetPosition = ((!(pTarget == Me.Ped) || !Me.IsWanted) ? pTarget.Position : Me.WantedSearchCenterPosition);
		PathNode pNearestNode = FindDispatchNodeFromPosition(vTargetPosition, fMaxDistance);
		if (pNearestNode == null)
		{
			return false;
		}
		Vector3 vNearestNode = pNearestNode.Position;
		float fRange = RandomNumber.Get(fMinDistance, fMaxDistance);
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointInFrontForAutomobile", $"Nearest node Position: {vNearestNode} - Range: {fRange}");
		Vector3 vDirection = GetDirectionForPed(pTarget);
		if (!CPathFind.FindSpawnPointInDirection(pNearestNode, vDirection, fRange, out var sSpawnPoint, bForceInFront: true, bWaitPulledOver))
		{
			return false;
		}
		Vector3 vNodePosition = sSpawnPoint.Node.Position;
		Vector3 vPositionToNode = (vNodePosition - vNearestNode).Normalized;
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointInFrontForAutomobile", $"Node Position: {vNodePosition}");
		float fDot = Vector3.Dot(vDirection, vPositionToNode);
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointInFrontForAutomobile", $"Dot product: {fDot}");
		if (fDot < 0.707f)
		{
			return false;
		}
		mSpawnMatrix = sSpawnPoint.Matrix;
		if (!CanSpawnVehicleAtPosition(mSpawnMatrix.GetD()))
		{
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "FindSpawnPointInFrontForAutomobile", $"Final Position: {mSpawnMatrix.GetD()}");
		return true;
	}

	public static bool FindSpawnPointForAircraft(Ped pTarget, float fMinDistance, float fMaxDistance, float fMinHeight, float fIdealHeight, out Vector3 vSpawnPoint, out float fSpawnHeading, bool bForPlanes = false, int iMaxTries = 5)
	{
		float fTargetHeading = 0f;
		bool bTargetInAirMovingFast = false;
		Vector3 vTargetPosition = ((pTarget == Me.Ped && pTarget.GetConfigFlag(PedConfigFlagToggles.SwatHeliSpawnWithinLastSpottedLocation)) ? Me.LastPositionSpottedByPolice : pTarget.Position);
		if (pTarget.Speed > 25f)
		{
			Vehicle vTargetVehicle = pTarget.CurrentVehicle;
			if (vTargetVehicle != null && vTargetVehicle.IsInAir)
			{
				bTargetInAirMovingFast = true;
			}
		}
		if (bTargetInAirMovingFast)
		{
			fTargetHeading = pTarget.Heading.ToRad();
		}
		vSpawnPoint = Vector3.Zero;
		for (int i = 0; i < iMaxTries; i++)
		{
			float fAngle = RandomNumber.GetFloat(0.0, Math.PI * 2.0);
			float fRange = ((bForPlanes | bTargetInAirMovingFast) ? RandomNumber.GetFloat(Math.Max(fMinDistance, 400f), Math.Max(fMaxDistance, 400f)) : RandomNumber.GetFloat(Math.Max(fMinDistance, 250f), Math.Max(fMaxDistance, 250f)));
			if (bTargetInAirMovingFast)
			{
				bool bKnownLocation = pTarget != Me.Ped || !Me.IsEvadingPolice;
				bool num = bForPlanes & bKnownLocation;
				float fOffsetAngle = RandomNumber.GetFloat(num ? 0.0 : (Math.PI / 8.0), Math.PI / 8.0 * (double)(bKnownLocation ? 3f : 4f));
				fOffsetAngle = (RandomNumber.GetBool() ? fOffsetAngle : (0f - fOffsetAngle));
				fAngle = fTargetHeading + fOffsetAngle;
				fAngle = (num ? (fAngle + Geometry.PI) : fAngle);
			}
			Vector3 vPoint = new Vector3
			{
				X = vTargetPosition.X - fRange * fAngle.Sin(),
				Y = vTargetPosition.Y + fRange * fAngle.Cos(),
				Z = vTargetPosition.Z
			};
			float fMinZ = vPoint.Z + fIdealHeight;
			float fApproxHeight = World.GetApproxHeightForPoint(vPoint);
			if (bForPlanes)
			{
				for (int j = 1; j <= 2; j++)
				{
					Vector2 vFuturePosition = Vector2.Lerp(vPoint, vTargetPosition, 1f * (float)j / 8f);
					fApproxHeight = Math.Max(fApproxHeight, World.GetApproxHeightForPoint(vFuturePosition));
				}
			}
			vPoint.Z = Math.Max(fApproxHeight + fMinHeight, fMinZ);
			if (!CanSpawnVehicleAtPosition(vPoint))
			{
				continue;
			}
			vSpawnPoint = vPoint;
			if (bTargetInAirMovingFast)
			{
				break;
			}
			Vector3 vShiftedPoint = new Vector3
			{
				X = vPoint.X - 75f * fAngle.Cos(),
				Y = vPoint.Y - 75f * fAngle.Sin(),
				Z = vTargetPosition.Z
			};
			fMinZ = vShiftedPoint.Z + fIdealHeight;
			fApproxHeight = World.GetApproxHeightForPoint(vShiftedPoint);
			if (bForPlanes)
			{
				for (int k = 1; k <= 2; k++)
				{
					Vector2 vFuturePosition2 = Vector2.Lerp(vPoint, vTargetPosition, 1f * (float)k / 8f);
					fApproxHeight = Math.Max(fApproxHeight, World.GetApproxHeightForPoint(vFuturePosition2));
				}
			}
			vShiftedPoint.Z = Math.Max(fApproxHeight + fMinHeight, fMinZ);
			if (CanSpawnVehicleAtPosition(vShiftedPoint, bIgnoreViewportCheck: true) && !Screen.IsSphereVisible(vShiftedPoint, 5f))
			{
				vSpawnPoint = vShiftedPoint;
			}
			break;
		}
		fSpawnHeading = Geometry.GetAngleBetweenTwoPoints(vSpawnPoint, vTargetPosition);
		return vSpawnPoint != Vector3.Zero;
	}

	public static bool FindSpawnPointForBoat(Ped pTarget, float fMinDistance, float fMaxDistance, out Vector3 vSpawnPoint, out float fSpawnHeading, int iMaxTries = 5)
	{
		vSpawnPoint = Vector3.Zero;
		float fTargetHeading = 0f;
		bool bTargetMovingFast = false;
		Vector3 vTargetPosition = pTarget.Position;
		if (!IsInsideWaterZoneOverride(vTargetPosition))
		{
			bTargetMovingFast = pTarget.IsInVehicle() && pTarget.Speed > 10f;
		}
		else
		{
			fMinDistance = Math.Min(fMinDistance, 150f);
		}
		if (bTargetMovingFast)
		{
			fTargetHeading = pTarget.Heading.ToRad();
		}
		(Vector3 rearBottomLeft, Vector3 frontTopRight) dimensions = ((Model)VehicleHash.Predator).Dimensions;
		Vector3 vMinDimension = dimensions.rearBottomLeft;
		Vector3 vMaxDimension = dimensions.frontTopRight;
		for (int i = 0; i < iMaxTries; i++)
		{
			float fAngle = RandomNumber.GetFloat(0.0, Math.PI * 2.0);
			float fRange = RandomNumber.GetFloat(fMinDistance, fMaxDistance);
			bool bTrySpawnInFront = i <= iMaxTries / 2;
			if (bTargetMovingFast & bTrySpawnInFront)
			{
				float fOffsetAngle = RandomNumber.GetFloat(Math.PI / 8.0, Math.PI / 2.0);
				fOffsetAngle = (RandomNumber.GetBool() ? fOffsetAngle : (0f - fOffsetAngle));
				fAngle = fTargetHeading + fOffsetAngle;
			}
			Vector3 vPoint = new Vector3
			{
				X = vTargetPosition.X - fRange * fAngle.Sin(),
				Y = vTargetPosition.Y + fRange * fAngle.Cos(),
				Z = vTargetPosition.Z
			};
			if (!Water.GetWaterLevelNoWaves(new Vector3(vPoint.X, vPoint.Y, vPoint.ApproxBottomZ()), out var fWaterHeight))
			{
				continue;
			}
			Vector2 minPosition = new Vector2(vPoint.X + vMinDimension.X, vPoint.Y + vMinDimension.Y);
			Vector2 vMax = new Vector2(vPoint.X + vMaxDimension.X, vPoint.Y + vMaxDimension.Y);
			float fGroundHeight = World.GetApproxHeightForArea(minPosition, vMax);
			if (!(Math.Abs(fWaterHeight - fGroundHeight) > 2f))
			{
				vPoint.Z = fWaterHeight;
				if (CanSpawnVehicleAtPosition(vPoint))
				{
					vSpawnPoint = vPoint;
					break;
				}
			}
		}
		fSpawnHeading = Geometry.GetAngleBetweenTwoPoints(vSpawnPoint, vTargetPosition);
		return vSpawnPoint != Vector3.Zero;
	}

	public static bool FindSpawnPointForSubmarine(Ped pTarget, float fMinDistance, float fMaxDistance, out Vector3 vSpawnPoint, out float fSpawnHeading, int iMaxTries = 5)
	{
		vSpawnPoint = Vector3.Zero;
		bool bTargetMovingFast = pTarget.IsInVehicle() && pTarget.Speed > 10f;
		float fTargetHeading = (bTargetMovingFast ? pTarget.Heading.ToRad() : 0f);
		Vector3 vTargetPosition = pTarget.Position;
		for (int i = 0; i < iMaxTries; i++)
		{
			float fAngle = RandomNumber.GetFloat(0.0, Math.PI * 2.0);
			float fRange = RandomNumber.GetFloat(fMinDistance, fMaxDistance);
			bool bTrySpawnInFront = i <= iMaxTries / 2;
			if (bTargetMovingFast & bTrySpawnInFront)
			{
				float fOffsetAngle = RandomNumber.GetFloat(Math.PI / 8.0, Math.PI * 3.0 / 8.0);
				fOffsetAngle = (RandomNumber.GetBool() ? fOffsetAngle : (0f - fOffsetAngle));
				fAngle = fTargetHeading + fOffsetAngle;
			}
			Vector3 vPoint = new Vector3
			{
				X = vTargetPosition.X - fRange * fAngle.Sin(),
				Y = vTargetPosition.Y + fRange * fAngle.Cos(),
				Z = vTargetPosition.Z
			};
			if (!Water.GetWaterLevelNoWaves(new Vector3(vPoint.X, vPoint.Y, vPoint.ApproxBottomZ()), out var fWaterHeight) || Math.Abs(fWaterHeight - vPoint.ApproxTopZ()) > 2f)
			{
				continue;
			}
			if (!World.GetGroundHeight(new Vector3(vPoint.X, vPoint.Y, fWaterHeight), out var fDepth))
			{
				fDepth = -250f;
			}
			Log.Write(Log.Level.VERBOSE, "FindSpawnPointForSubmarine", $"Start Z: {vPoint.Z} - Water Z: {fWaterHeight} - Depth: {fDepth}");
			if (!(fWaterHeight - fDepth < 9f))
			{
				fDepth = Math.Max(fDepth, -150f);
				vPoint.Z = Math.Min(Math.Max(fDepth + 5f, vPoint.Z), fWaterHeight - 4f);
				Log.Write(Log.Level.VERBOSE, "FindSpawnPointForSubmarine", $"Final Z: {vPoint.Z}");
				if (CanSpawnVehicleAtPosition(vPoint))
				{
					vSpawnPoint = vPoint;
					break;
				}
			}
		}
		fSpawnHeading = Geometry.GetAngleBetweenTwoPoints(vSpawnPoint, vTargetPosition);
		return vSpawnPoint != Vector3.Zero;
	}

	private static float CalculateSearchRadius(float fMinRadius, float fMaxRadius, float fTimeForMaxRadius)
	{
		return Math.Max(Math.Min((float)((Time.Current - Me.Player.GetWanted()?.TimeSearchLastRefocused) ?? Time.Current) / 1000f, fTimeForMaxRadius), 0f) * (fMaxRadius - fMinRadius) / fTimeForMaxRadius;
	}

	public static bool IsDriverAllowedToGoOffroadToReachThisPoint(Vector3 vPoint)
	{
		PathNode pNode = PathFind.GetClosestVehicleNode(vPoint, 15f);
		if (pNode != null)
		{
			return pNode.GetVehicleNodePropertyFlags().HasFlag(VehiclePathNodePropertyFlags.LeadsToDeadEnd);
		}
		return false;
	}

	public static Vector3 FindSearchPointForAutomobile(Vector3 vStartPosition, float fMinRadius, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		return FindSearchPointForAutomobile(vStartPosition, CalculateSearchRadius(fMinRadius, fMaxRadius, 60f), bUseLastSeenPosition);
	}

	public static Vector3 FindSearchPointForBoat(Vector3 vStartPosition, float fMinRadius, float fMaxRadius, bool bUseLastSeenPosition = false, int iMaxTries = 5)
	{
		return FindSearchPointForBoat(vStartPosition, CalculateSearchRadius(fMinRadius, fMaxRadius, 60f), bUseLastSeenPosition, iMaxTries);
	}

	public static Vector3 FindSearchPointForHelicopter(Vector3 vStartPosition, float fMinRadius, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		return FindSearchPointForHelicopter(vStartPosition, CalculateSearchRadius(fMinRadius, fMaxRadius, 120f), bUseLastSeenPosition);
	}

	public static Vector3 FindSearchPointForPlane(Vector3 vStartPosition, float fMinRadius, float fMaxRadius, float fMinHeightFromGround, bool bUseLastSeenPosition = false)
	{
		return FindSearchPointForPlane(vStartPosition, CalculateSearchRadius(fMinRadius, fMaxRadius, 60f), fMinHeightFromGround, bUseLastSeenPosition);
	}

	public static Vector3 FindSearchPointForSubmarine(Vector3 vStartPosition, float fMinRadius, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		return FindSearchPointForSubmarine(vStartPosition, CalculateSearchRadius(fMinRadius, fMaxRadius, 60f), bUseLastSeenPosition);
	}

	public static Vector3 FindSearchPointForAutomobile(Vector3 vStartPosition, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		Vector3 vSearchPoint = Geometry.RandomPointInsideCircle(vStartPosition, fMaxRadius);
		if (bUseLastSeenPosition)
		{
			Vector3 vNearestNodeSearch = Geometry.RandomPointInsideCircle(vStartPosition, 30f);
			PathNode pNearestNode = PathFind.GetClosestVehicleNode(vNearestNodeSearch, fMaxRadius, (VehiclePathNodePropertyFlags x) => !x.HasFlag(VehiclePathNodePropertyFlags.Boat));
			if (pNearestNode != null)
			{
				float fDistance = RandomNumber.GetFloat(0.0, fMaxRadius);
				float fAngle = RandomNumber.GetFloat(-Math.PI, Math.PI);
				Vector2 vDirection = new Vector2(fAngle.Cos(), fAngle.Sin());
				CPathFind.FindNodeInDirectionInput input = new CPathFind.FindNodeInDirectionInput(pNearestNode, vDirection, fDistance);
				input.IncludeSwitchedOffNodes = true;
				input.IncludeDeadEndNodes = true;
				input.CanFollowIncomingLinks = true;
				input.CanFollowOutgoingLinks = true;
				if (CPathFind.FindNodeInDirection(input, out var output))
				{
					PathNode pNode = output.Node;
					PathNode pPreviousNode = output.PreviousNode;
					if (pNode != null && pPreviousNode != null)
					{
						float fWeight = RandomNumber.GetFloat(0.0, 1.0);
						return Vector3.Lerp(pNode.Position, pPreviousNode.Position, fWeight);
					}
				}
			}
			vSearchPoint = Geometry.RandomPointInsideCircle(vNearestNodeSearch, fMaxRadius);
		}
		return World.GetNextPositionOnStreet(vSearchPoint);
	}

	public static Vector3 FindSearchPointForBoat(Vector3 vStartPosition, float fMaxRadius, bool bUseLastSeenPosition = false, int iMaxTries = 5)
	{
		Vector3 vSearchCenterPosition = (bUseLastSeenPosition ? vStartPosition : Vector3.Zero);
		for (int i = 0; i < iMaxTries; i++)
		{
			Vector3 vSearchPoint = Geometry.RandomPointInsideCircle(vStartPosition, fMaxRadius);
			if (bUseLastSeenPosition)
			{
				vSearchPoint = Geometry.RandomPointInsideCircle(vSearchCenterPosition, 0f);
			}
			if (Water.GetWaterLevelNoWaves(new Vector3(vSearchPoint.X, vSearchPoint.Y, vSearchPoint.ApproxBottomZ()), out var fWaterHeight))
			{
				vSearchPoint.Z = fWaterHeight;
				return vSearchPoint;
			}
		}
		return Vector3.Zero;
	}

	public static Vector3 FindSearchPointForHelicopter(Vector3 vStartPosition, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		Vector3 vSearchPoint = Geometry.RandomPointInsideCircle(vStartPosition, fMaxRadius);
		if (bUseLastSeenPosition)
		{
			vSearchPoint = Geometry.RandomPointInsideCircle(vStartPosition, 0f);
		}
		return vSearchPoint;
	}

	public static Vector3 FindSearchPointForPlane(Vector3 vStartPosition, float fMaxRadius, float fMinHeightFromGround, bool bUseLastSeenPosition = false)
	{
		Vector3 vSearchPoint = (bUseLastSeenPosition ? vStartPosition : Geometry.RandomPointInsideCircle(vStartPosition, fMaxRadius));
		vSearchPoint.Z = Math.Max(vSearchPoint.ApproxTopZ() + fMinHeightFromGround, vSearchPoint.Z);
		return vSearchPoint;
	}

	public static Vector3 FindSearchPointForSubmarine(Vector3 vStartPosition, float fMaxRadius, bool bUseLastSeenPosition = false)
	{
		Vector3 vSearchPoint = FindSearchPointForBoat(vStartPosition, fMaxRadius, bUseLastSeenPosition);
		if (vSearchPoint == Vector3.Zero)
		{
			return vSearchPoint;
		}
		if (!World.GetGroundHeight(vSearchPoint, out var fDepth))
		{
			fDepth = float.MinValue;
		}
		fDepth = Math.Max(fDepth, -150f);
		vSearchPoint.Z = Math.Min(Math.Max(vStartPosition.Z, fDepth + 4f), vSearchPoint.Z - 4f);
		return vSearchPoint;
	}
}
