using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar;
using SixStar.Helpers;

internal class WorldProbe
{
	[ScriptAttributes(NoDefaultInstance = true)]
	private class AsyncProbeHelper : Script
	{
		private static AsyncProbeHelper Instance;

		private static readonly HashSet<WorldProbe> AsyncProbes = new HashSet<WorldProbe>();

		private const int MaxAsyncProbesPerFrame = 10;

		private static readonly WorldProbe[] AsyncProbesInProcess = new WorldProbe[10];

		private static WorldProbe CurrentProbe
		{
			get
			{
				return AsyncProbesInProcess[0];
			}
			set
			{
				AsyncProbesInProcess[0] = value;
			}
		}

		public AsyncProbeHelper()
		{
			base.Tick += OnTick;
			Instance = Instance ?? this;
		}

		public static void Submit(WorldProbe pAsyncProbe)
		{
			if (AsyncProbes.Add(pAsyncProbe))
			{
				Request();
			}
		}

		private static void Request()
		{
			Instance = Instance ?? Script.InstantiateScript<AsyncProbeHelper>();
			Instance?.Resume();
		}

		private static bool IsSlotUsableForNewAsyncTest(WorldProbe pProbe)
		{
			if (pProbe == null)
			{
				return true;
			}
			if (pProbe.Remove)
			{
				return true;
			}
			if (!pProbe.IsActive())
			{
				return true;
			}
			if (pProbe.IsReady())
			{
				return true;
			}
			return false;
		}

		private static bool DoesProbeNeedToBeProcessed(WorldProbe pProbe)
		{
			if (pProbe == null)
			{
				return false;
			}
			if (pProbe.Remove)
			{
				return false;
			}
			if (pProbe.IsReady())
			{
				return false;
			}
			if (!pProbe.IsActive())
			{
				return false;
			}
			return true;
		}

		private static bool DoesProbeNeedToBeRemovedFromQueue(WorldProbe pProbe)
		{
			if (pProbe == null)
			{
				return true;
			}
			if (pProbe.Remove)
			{
				return true;
			}
			if (pProbe.IsReady())
			{
				return true;
			}
			return false;
		}

		public static void StartAsyncTestNow(WorldProbe pAsyncProbe)
		{
			if (!AsyncProbes.Contains(pAsyncProbe) || pAsyncProbe.IsActive())
			{
				return;
			}
			if (pAsyncProbe.AllowParallelProcessing)
			{
				for (int i = 0; i < 10; i++)
				{
					if (IsSlotUsableForNewAsyncTest(AsyncProbesInProcess[i]))
					{
						AsyncProbesInProcess[i] = pAsyncProbe;
						AsyncProbesInProcess[i]?.StartProbeTest();
					}
				}
			}
			else if (IsSlotUsableForNewAsyncTest(CurrentProbe))
			{
				CurrentProbe = pAsyncProbe;
				CurrentProbe?.StartProbeTest();
			}
		}

		private static void StartNewAsyncTests()
		{
			Queue<WorldProbe> pProbeQueue = new Queue<WorldProbe>(AsyncProbes.Where((WorldProbe probe) => probe.AllowParallelProcessing && !probe.IsActive()));
			for (int i = 0; i < 10; i++)
			{
				if (pProbeQueue.Count == 0)
				{
					break;
				}
				if (IsSlotUsableForNewAsyncTest(AsyncProbesInProcess[i]))
				{
					AsyncProbesInProcess[i] = pProbeQueue.Dequeue();
					AsyncProbesInProcess[i]?.StartProbeTest();
				}
			}
			if (IsSlotUsableForNewAsyncTest(CurrentProbe))
			{
				CurrentProbe = AsyncProbes.FirstOrDefault((WorldProbe probe) => !probe.IsActive());
				CurrentProbe?.StartProbeTest();
			}
		}

		private static void ProcessAsyncTests()
		{
			for (int i = 0; i < 10; i++)
			{
				WorldProbe pProbe = AsyncProbesInProcess[i];
				if (!DoesProbeNeedToBeProcessed(pProbe))
				{
					AsyncProbesInProcess[i] = null;
				}
				else
				{
					pProbe.ProcessResult();
				}
			}
		}

		private static void RemoveTerminatedAsyncTests()
		{
			foreach (WorldProbe pAsyncProbe in AsyncProbes.ToList())
			{
				if (DoesProbeNeedToBeRemovedFromQueue(pAsyncProbe))
				{
					if (pAsyncProbe.IsReady())
					{
						pAsyncProbe.OnReady?.Invoke(pAsyncProbe, EventArgs.Empty);
					}
					AsyncProbes.Remove(pAsyncProbe);
				}
			}
		}

		private void OnTick(object sender, EventArgs e)
		{
			if (AsyncProbes.Count == 0)
			{
				Pause();
				return;
			}
			StartNewAsyncTests();
			ProcessAsyncTests();
			RemoveTerminatedAsyncTests();
		}
	}

	public enum ProbeType
	{
		None,
		LOS,
		Box,
		Capsule,
		Bound,
		BoundingBox,
		SweptSphere,
		ExpensiveLOS,
		MouseCursorLOS
	}

	public struct ProbeData
	{
		public struct ProbeShapeData
		{
			public Vector3 Start;

			public Vector3 End;

			public Entity BoundEntity;

			public float CapsuleRadius;

			public Vector3 BoxRotation;

			public Vector3 BoxDimension;

			public EulerRotationOrder BoxRotationOrder;
		}

		public ProbeType Type;

		public ProbeShapeData Shape;

		public Entity ExcludeEntity;

		public IntersectFlags IntersectFlags;

		public ShapeTestOptions OptionsFlags;

		public static ProbeData CreateLOSProbe(Vector3 vStartPosition, Vector3 vEndPosition, IntersectFlags eIntersectFlags = IntersectFlags.Map, Entity pExcludeEntity = null, ShapeTestOptions eOptionsFlags = ShapeTestOptions.Default, bool bDoSynchronousTest = false)
		{
			return new ProbeData
			{
				Type = ((!bDoSynchronousTest) ? ProbeType.LOS : ProbeType.ExpensiveLOS),
				Shape = new ProbeShapeData
				{
					Start = vStartPosition,
					End = vEndPosition
				},
				IntersectFlags = eIntersectFlags,
				ExcludeEntity = pExcludeEntity,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateBoxProbe(Vector3 vBoxPosition, Vector3 vBoxDimensions, Vector3 vBoxRotation, EulerRotationOrder eBoxRotationOrder = EulerRotationOrder.YXZ, IntersectFlags eIntersectFlags = IntersectFlags.Map, Entity pExcludeEntity = null, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.Box,
				Shape = new ProbeShapeData
				{
					Start = vBoxPosition,
					BoxDimension = vBoxDimensions,
					BoxRotation = vBoxRotation,
					BoxRotationOrder = eBoxRotationOrder
				},
				IntersectFlags = eIntersectFlags,
				ExcludeEntity = pExcludeEntity,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateCapsuleProbe(Vector3 vStartPosition, Vector3 vEndPosition, float fCapsuleRadius, IntersectFlags eIntersectFlags = IntersectFlags.Map, Entity pExcludeEntity = null, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.Capsule,
				Shape = new ProbeShapeData
				{
					Start = vStartPosition,
					End = vEndPosition,
					CapsuleRadius = fCapsuleRadius
				},
				IntersectFlags = eIntersectFlags,
				ExcludeEntity = pExcludeEntity,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateSweptSphereProbe(Vector3 vStartPosition, Vector3 vEndPosition, float fCapsuleRadius, IntersectFlags eIntersectFlags = IntersectFlags.Map, Entity pExcludeEntity = null, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.SweptSphere,
				Shape = new ProbeShapeData
				{
					Start = vStartPosition,
					End = vEndPosition,
					CapsuleRadius = fCapsuleRadius
				},
				IntersectFlags = eIntersectFlags,
				ExcludeEntity = pExcludeEntity,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateBoundProbe(Entity pEntity, IntersectFlags eIntersectFlags = IntersectFlags.Map, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.Bound,
				Shape = new ProbeShapeData
				{
					BoundEntity = pEntity
				},
				IntersectFlags = eIntersectFlags,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateBoundingBoxProbe(Entity pEntity, IntersectFlags eIntersectFlags = IntersectFlags.BoundingBox, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.BoundingBox,
				Shape = new ProbeShapeData
				{
					BoundEntity = pEntity
				},
				IntersectFlags = eIntersectFlags,
				OptionsFlags = eOptionsFlags
			};
		}

		public static ProbeData CreateMouseCursorLOSProbe(IntersectFlags eIntersectFlags = IntersectFlags.BoundingBox, ShapeTestOptions eOptionsFlags = ShapeTestOptions.IgnoreNoCollision)
		{
			return new ProbeData
			{
				Type = ProbeType.MouseCursorLOS,
				IntersectFlags = eIntersectFlags,
				OptionsFlags = eOptionsFlags
			};
		}

		public override string ToString()
		{
			string msg = $"Probe data: Type = {Type}; ";
			switch (Type)
			{
			case ProbeType.LOS:
			case ProbeType.ExpensiveLOS:
				msg += $"Start = {Shape.Start}; End = {Shape.End}; IntersectFlags = {IntersectFlags}; OptionFlags: {OptionsFlags}";
				break;
			case ProbeType.Capsule:
			case ProbeType.SweptSphere:
				msg += $"Start = {Shape.Start}; End = {Shape.End}; Radius = {Shape.CapsuleRadius}; IntersectFlags = {IntersectFlags}; OptionFlags: {OptionsFlags}";
				break;
			case ProbeType.Box:
				msg += $"Start = {Shape.Start}; Dimensions = {Shape.BoxDimension}; Rotation = {Shape.BoxRotation} (Euler_{Shape.BoxRotationOrder}); IntersectFlags = {IntersectFlags}; OptionFlags: {OptionsFlags}";
				break;
			case ProbeType.Bound:
			case ProbeType.BoundingBox:
				msg += $"Start = {Shape.BoundEntity?.Handle}; IntersectFlags = {IntersectFlags}; OptionFlags: {OptionsFlags}";
				break;
			case ProbeType.MouseCursorLOS:
				msg += $"IntersectFlags = {IntersectFlags}; OptionFlags: {OptionsFlags}";
				break;
			}
			return msg;
		}
	}

	private struct ProbeTestData
	{
		private ShapeTestStatus Status;

		private ShapeTestResult Result;

		private ShapeTestHandle Probe;

		private int StartTime;

		public void StartNew(ShapeTestHandle rHandle)
		{
			Probe = rHandle;
			if (IsActive())
			{
				StartTime = Environment.TickCount;
				Log.Write(Log.Level.VERBOSE, this, $"Test started - Current Time: {StartTime}");
			}
			else
			{
				Log.Write(Log.Level.VERBOSE, this, $"Test failed to start - Current Time: {Environment.TickCount}");
			}
		}

		public bool IsActive()
		{
			return !Probe.IsRequestFailed;
		}

		public bool IsReady()
		{
			return Status == ShapeTestStatus.Ready;
		}

		public ShapeTestResult GetResult()
		{
			ShapeTestStatus eOldStatus = Status;
			Status = Probe.GetResult(out Result);
			if (IsReady() && Status != eOldStatus)
			{
				int iTimeElapsed = Environment.TickCount - StartTime;
				Log.Write(Log.Level.VERBOSE, this, $"Test was completed successfully - Time Elapsed: {iTimeElapsed}");
				Log.Write(Log.Level.VERBOSE, this, $"Results: DidHit = {Result.DidHit}; HitPosition = {Result.HitPosition}");
			}
			return Result;
		}

		public ShapeTestStatus GetResult(out ShapeTestResult rResult)
		{
			if (IsReady())
			{
				rResult = Result;
				return ShapeTestStatus.Ready;
			}
			if (IsActive())
			{
				rResult = GetResult();
				return Status;
			}
			rResult = default(ShapeTestResult);
			return ShapeTestStatus.NonExistent;
		}

		public override bool Equals(object obj)
		{
			if (obj is ProbeTestData p)
			{
				return p.Probe == Probe;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return Probe.GetHashCode();
		}

		public override string ToString()
		{
			return "ShapeTest-" + Probe.Handle;
		}
	}

	private readonly GUID Guid;

	private readonly ProbeData Data;

	private readonly bool AllowParallelProcessing;

	private bool Remove;

	private ProbeTestData Test;

	public ProbeType Type => Data.Type;

	public event EventHandler OnActive;

	public event EventHandler OnReady;

	public WorldProbe(ProbeData data, bool parallel = false)
	{
		Data = data;
		Guid = GUID.Create();
		Test = default(ProbeTestData);
		AllowParallelProcessing = parallel;
	}

	public void Dispose()
	{
		Remove = true;
	}

	public void Submit()
	{
		if (!IsActive())
		{
			switch (Type)
			{
			case ProbeType.None:
				break;
			case ProbeType.ExpensiveLOS:
				StartProbeTest();
				break;
			default:
				AsyncProbeHelper.Submit(this);
				break;
			}
		}
	}

	public bool IsActive()
	{
		return Test.IsActive();
	}

	public bool IsReady()
	{
		return Test.IsReady();
	}

	public ShapeTestStatus GetResult(out ShapeTestResult rProbeResult)
	{
		if (!Test.IsActive())
		{
			AsyncProbeHelper.StartAsyncTestNow(this);
		}
		return Test.GetResult(out rProbeResult);
	}

	private void ProcessResult()
	{
		Test.GetResult();
	}

	private void StartProbeTest()
	{
		Log.Write(Log.Level.VERBOSE, this, "Initializing ShapeTest...");
		switch (Type)
		{
		case ProbeType.LOS:
			Test.StartNew(ShapeTest.StartTestLOSProbe(Data.Shape.Start, Data.Shape.End, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		case ProbeType.Box:
			Test.StartNew(ShapeTest.StartTestBox(Data.Shape.Start, Data.Shape.BoxDimension, Data.Shape.BoxRotation, Data.Shape.BoxRotationOrder, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		case ProbeType.Capsule:
			Test.StartNew(ShapeTest.StartTestCapsule(Data.Shape.Start, Data.Shape.End, Data.Shape.CapsuleRadius, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		case ProbeType.Bound:
			Test.StartNew(ShapeTest.StartTestBound(Data.Shape.BoundEntity, Data.IntersectFlags, Data.OptionsFlags));
			break;
		case ProbeType.BoundingBox:
			Test.StartNew(ShapeTest.StartTestBoundingBox(Data.Shape.BoundEntity, Data.IntersectFlags, Data.OptionsFlags));
			break;
		case ProbeType.SweptSphere:
			Test.StartNew(ShapeTest.StartTestSweptSphere(Data.Shape.Start, Data.Shape.End, Data.Shape.CapsuleRadius, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		case ProbeType.MouseCursorLOS:
		{
			Test.StartNew(ShapeTest.StartTestMouseCursorLOSProbe(out var _, out var _, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		}
		case ProbeType.ExpensiveLOS:
			Test.StartNew(ShapeTest.StartExpensiveSyncTestLOSProbe(Data.Shape.Start, Data.Shape.End, Data.IntersectFlags, Data.ExcludeEntity, Data.OptionsFlags));
			break;
		}
		string str = $"{Test} couldn't start...";
		if (IsActive())
		{
			OnActive?.Invoke(this, EventArgs.Empty);
			str = $"{Test} started successfully...";
		}
		Log.Write(Log.Level.VERBOSE, this, str);
		Log.Write(Log.Level.VERBOSE, this, Data);
	}

	public override bool Equals(object obj)
	{
		if (obj is WorldProbe p)
		{
			return p.Guid == Guid;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Guid.GetHashCode();
	}

	public override string ToString()
	{
		return "WorldProbe-" + Guid.ToString();
	}
}
