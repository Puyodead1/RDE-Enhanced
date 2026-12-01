using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using SixStar.Helpers;

namespace SixStar.AI.Definitions;

public class TacticalAnalysis
{
	private class TacticalPoint
	{
		public readonly Vector3 Position;

		private readonly Vector3 TargetPosition;

		private readonly Vector3 SourcePosition;

		private readonly TacticalAnalysisData Params;

		public float Score;

		public bool HasBeenScored;

		private WorldProbe LosProbe;

		private WorldProbe WorldProbe;

		public TacticalPoint(Vector3 position, Vector3 targetPos, Vector3 sourcePos, TacticalAnalysisData data)
		{
			Position = position;
			TargetPosition = targetPos;
			SourcePosition = sourcePos;
			Score = float.MaxValue;
			HasBeenScored = false;
			Params = data;
		}

		public void RemoveBlip()
		{
		}

		public void SubmitLOSProbe()
		{
			if (Params.LOSProbeTest != null && LosProbe == null)
			{
				LosProbe = Params.LOSProbeTest(Position, TargetPosition);
				LosProbe.Submit();
			}
		}

		public void SubmitWorldProbe()
		{
			if (Params.WorldProbeTest != null && WorldProbe == null)
			{
				WorldProbe = Params.WorldProbeTest(Position, SourcePosition);
				WorldProbe.Submit();
			}
		}

		public bool IsReadyToBeScored()
		{
			if (HasBeenScored)
			{
				return true;
			}
			WorldProbe losProbe = LosProbe;
			if (losProbe == null || !losProbe.IsReady())
			{
				return false;
			}
			WorldProbe worldProbe = WorldProbe;
			if (worldProbe == null || !worldProbe.IsReady())
			{
				return false;
			}
			return true;
		}

		public bool IsAreaAroundPointClear()
		{
			if (WorldProbe.GetResult(out var rProbeResult) != ShapeTestStatus.Ready)
			{
				return false;
			}
			return !rProbeResult.DidHit;
		}

		public bool IsLosToTargetClear()
		{
			if (LosProbe.GetResult(out var rProbeResult) != ShapeTestStatus.Ready)
			{
				return false;
			}
			return !rProbeResult.DidHit;
		}

		public void ScorePoint()
		{
			float fDesiredZ = TargetPosition.Z + Params.MaxHeight;
			Score = fDesiredZ - Position.Z + RandomNumber.GetFloat(-4.0, 4.0);
			if (!IsLosToTargetClear())
			{
				Score *= 1000f;
			}
			if (!IsAreaAroundPointClear())
			{
				Score *= 10000f;
			}
		}
	}

	public struct TacticalAnalysisData
	{
		public float MinHeight;

		public float MaxHeight;

		public float MinRadius;

		public float MaxRadius;

		public int MaxPointsToSearch;

		public int MaxDirectionsToSearch;

		public bool ShouldInvalidateObstructedPoints;

		public GetSafePositionFlags NavmeshFlags;

		internal Func<Vector3, Vector3, WorldProbe> LOSProbeTest;

		internal Func<Vector3, Vector3, WorldProbe> WorldProbeTest;
	}

	private readonly List<TacticalPoint> TacticalPoints;

	private readonly TacticalAnalysisData Params;

	public readonly Ped Target;

	public readonly Vector3 SourcePosition;

	public TacticalAnalysis(Ped target, Vector3 source, TacticalAnalysisData parameters)
	{
		Target = target;
		SourcePosition = source;
		Params = parameters;
		Params.LOSProbeTest = Params.LOSProbeTest ?? new Func<Vector3, Vector3, WorldProbe>(CreateLOSProbe);
		TacticalPoints = new List<TacticalPoint>(Params.MaxPointsToSearch);
	}

	private static WorldProbe CreateLOSProbe(Vector3 vNavmeshPoint, Vector3 vTargetPosition)
	{
		return new WorldProbe(WorldProbe.ProbeData.CreateLOSProbe(new Vector3(vNavmeshPoint.X, vNavmeshPoint.Y, vNavmeshPoint.Z + 0.82f), vTargetPosition, IntersectFlags.LosToEntity, null, ShapeTestOptions.IgnoreSeeThrough | ShapeTestOptions.IgnoreNoCollision), parallel: true);
	}

	private void GeneratePoints()
	{
		int iCurrentDirection = 0;
		Vector3 vTargetPosition;
		if (Target.IsUsable() && (Target != Me.Ped || Me.IsSpottedByPolice))
		{
			vTargetPosition = (Target.Bones[Bone.SkelHead].IsValid ? Target.Bones[Bone.SkelHead].Position : Target.Position);
			if (Target.IsInCover)
			{
				vTargetPosition.X += (Target.IsInCoverFacingLeft ? (-0.85f) : 0.8f);
				vTargetPosition.Y += -0.85f;
				vTargetPosition.Z += (Target.IsInHighCover() ? 0f : 0.45f);
			}
		}
		else
		{
			vTargetPosition = (Me.IsWanted ? Me.WantedSearchCenterPosition : Me.Position);
			vTargetPosition.Z += (Me.Ped.Bones[Bone.SkelHead].IsValid ? Me.Ped.Bones[Bone.SkelHead].RelativePosition.Z : 0f);
		}
		for (int i = 0; i < Params.MaxPointsToSearch; i++)
		{
			float fRadius = RandomNumber.GetFloat(Params.MinRadius, Params.MaxRadius);
			float fHeight = RandomNumber.GetFloat(Params.MinHeight, Params.MaxHeight);
			float fAngle = 360f * (float)iCurrentDirection * 0.0174533f / (float)Params.MaxDirectionsToSearch;
			Vector3 position = new Vector3
			{
				X = vTargetPosition.X + fAngle.Sin() * fRadius,
				Y = vTargetPosition.Y + fAngle.Cos() * fRadius,
				Z = vTargetPosition.Z + fHeight
			};
			iCurrentDirection = (iCurrentDirection + 1) % Params.MaxDirectionsToSearch;
			if (!World.GetSafePositionForPed(position, out var vNavmeshPoint, Params.NavmeshFlags))
			{
				continue;
			}
			float fHeightFromTarget = vNavmeshPoint.Z - vTargetPosition.Z;
			if (!(fHeightFromTarget < 0f - Params.MaxHeight) && !(fHeightFromTarget > Params.MaxHeight))
			{
				float fDistanceFromTarget = vTargetPosition.DistanceTo(vNavmeshPoint);
				if (!(fDistanceFromTarget < Params.MinRadius) && !(fDistanceFromTarget > Params.MaxRadius))
				{
					TacticalPoint pNewPoint = new TacticalPoint(vNavmeshPoint, vTargetPosition, SourcePosition, Params);
					TacticalPoints.Add(pNewPoint);
				}
			}
		}
	}

	private void SubmitProbes()
	{
		for (int i = 0; i < TacticalPoints.Count; i++)
		{
			TacticalPoints[i].SubmitWorldProbe();
		}
		for (int j = 0; j < TacticalPoints.Count; j++)
		{
			TacticalPoints[j].SubmitLOSProbe();
		}
	}

	public void Initialize()
	{
		GeneratePoints();
		SubmitProbes();
	}

	public bool ScorePoints()
	{
		for (int i = 0; i < TacticalPoints.Count; i++)
		{
			if (!TacticalPoints[i].IsReadyToBeScored())
			{
				return false;
			}
		}
		for (int j = 0; j < TacticalPoints.Count; j++)
		{
			TacticalPoint pTacPoint = TacticalPoints[j];
			if (!pTacPoint.HasBeenScored)
			{
				pTacPoint.ScorePoint();
			}
		}
		return true;
	}

	public bool GetBestPoint(out Vector3 vTacticalPosition)
	{
		vTacticalPosition = Vector3.Zero;
		if (TacticalPoints.Count == 0)
		{
			Log.Write(Log.Level.VERBOSE, "TacticalAnalysis", "No valid tactical point was found!");
			return false;
		}
		if (!ScorePoints())
		{
			Log.Write(Log.Level.VERBOSE, "TacticalAnalysis", "Unable to score points yet!");
			return false;
		}
		TacticalPoint pBestPoint = null;
		for (int i = 0; i < TacticalPoints.Count; i++)
		{
			TacticalPoint pTacPoint = TacticalPoints[i];
			if ((!Params.ShouldInvalidateObstructedPoints || pTacPoint.IsAreaAroundPointClear()) && (pBestPoint == null || pTacPoint.Score < pBestPoint.Score))
			{
				pBestPoint = pTacPoint;
			}
		}
		if (pBestPoint == null)
		{
			Log.Write(Log.Level.VERBOSE, "TacticalAnalysis", "No valid tactical point was found!");
			return false;
		}
		pBestPoint.RemoveBlip();
		vTacticalPosition = pBestPoint.Position;
		Log.Write(Log.Level.VERBOSE, "TacticalAnalysis", string.Format("Best point: Position = {0}; Score = {1}; LOS Status: {2}", vTacticalPosition, pBestPoint.Score, pBestPoint.IsLosToTargetClear() ? "Clear" : "Blocked"));
		return true;
	}

	public void Shutdown()
	{
		TacticalPoints.ForEach(delegate(TacticalPoint p)
		{
			p.RemoveBlip();
		});
		TacticalPoints.Clear();
	}
}
