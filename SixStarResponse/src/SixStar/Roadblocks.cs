using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Chrono;
using GTA.Math;
using GTA.UI;
using SixStar.AI;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar;

[ScriptAttributes(NoDefaultInstance = true)]
public class Roadblocks : Script
{
	private enum BlockType
	{
		None = -1,
		Main,
		FrontBlock2,
		FrontBlock,
		BackBlock,
		BackBlock2
	}

	private struct RoadblockInfo
	{
		public float RoadWidth;

		public float RoadLength;

		public DispatchGroup Group;

		public DispatchRoadblock Roadblock;

		public HashSet<Prop> SpikeProps;

		public HashSet<Entity> EntityList;

		public HashSet<SpeedZone> SpeedZones;

		public HashSet<PathNode> SwitchedOffNodes;
	}

	private struct NewsCrewSpawnInfo
	{
		public VehicleSpawnInfo NewsVan;

		public PedSpawnInfo CameraMan;

		public PedSpawnInfo Reporter;

		public Model Camera;

		public Model Microphone;
	}

	private struct SpiceSpawnInfo
	{
		public SpiceType Type;

		public Model Model;

		public float Separation;

		public ModelHeading Heading;

		public ModelMeasure Measure;

		public float BlockSpacing;

		public bool RightSideOnly;

		public bool VehicleFillGunnerSeats;

		public PedSpawnInfo? PedInfo;

		public VehicleSpawnInfo? VehicleInfo;

		public PropSpawnInfo? PropInfo;

		public NewsCrewSpawnInfo? NewsCrewInfo;
	}

	[ScriptAttributes(NoDefaultInstance = true)]
	private class SpiceManager : Script
	{
		private static SpiceManager Instance;

		public SpiceManager()
		{
			base.Tick += OnTick;
			base.Aborted += OnAbort;
			Instance = Instance ?? this;
		}

		private void OnAbort(object sender, EventArgs e)
		{
			Log.Write(Log.Level.ERROR, "RoadblockSpiceManager", "Aborted = true");
			foreach (RoadblockSpice activeRoadblock in ActiveRoadblocks)
			{
				activeRoadblock.Release();
			}
			ActiveRoadblocks.Clear();
		}

		private void OnTick(object sender, EventArgs e)
		{
			if (ShouldPauseScript())
			{
				Pause();
			}
			else
			{
				Monitor_Active_Roadblocks();
			}
		}

		public static void WakeUpScript()
		{
			Instance = Instance ?? Script.InstantiateScript<SpiceManager>();
			Instance?.Resume();
		}

		private static bool ShouldPauseScript()
		{
			if (ActiveRoadblocks.Count > 0)
			{
				return false;
			}
			return true;
		}

		private static void Monitor_Active_Roadblocks()
		{
			if (ActiveRoadblocks.Count == 0)
			{
				return;
			}
			foreach (RoadblockSpice spice in ActiveRoadblocks.ToList())
			{
				if (!spice.Update())
				{
					ActiveRoadblocks.Remove(spice);
				}
			}
		}
	}

	private class RoadblockSpice
	{
		private const int DespawnFrameInterval = 10;

		public readonly GUID Guid;

		public readonly Vector3 RoadblockLocation;

		public readonly Ped[] CurrentRoadblockPeds;

		public readonly Vehicle[] CurrentRoadblockVehs;

		public readonly HashSet<Prop> SpikeProps = new HashSet<Prop>();

		public readonly HashSet<Entity> SpiceEntities = new HashSet<Entity>();

		public readonly HashSet<SpeedZone> SpeedZones = new HashSet<SpeedZone>();

		public readonly HashSet<PathNode> SwitchedOffNodes = new HashSet<PathNode>();

		private bool RemovedSpeedzones;

		private bool PopTires;

		public RoadblockSpice(DispatchRoadblock request)
		{
			Guid = GUID.Create();
			RoadblockLocation = request.Position;
			CurrentRoadblockPeds = request.Peds;
			CurrentRoadblockVehs = request.Vehicles;
		}

		private static bool IsPlayerFarAwayFromRoadblock(Vector3 vRoadblockPosition)
		{
			if (Me.Position.DistanceTo(vRoadblockPosition) >= 100f)
			{
				return true;
			}
			return false;
		}

		private static bool IsPlayerLookingAtRoadblock(Vector3 vRoadblockPosition)
		{
			if (!Screen.IsSphereVisible(vRoadblockPosition, 25f))
			{
				return false;
			}
			return true;
		}

		private static bool ShouldSpikesPopTires(Vector3 vRoadblockPosition)
		{
			float fDistanceFromPlayer = Me.Position.DistanceTo(vRoadblockPosition);
			if (fDistanceFromPlayer < 25f)
			{
				return true;
			}
			if (fDistanceFromPlayer > 50f)
			{
				return false;
			}
			if (!Screen.IsSphereVisible(vRoadblockPosition, 5f))
			{
				return false;
			}
			return true;
		}

		private static bool HasEntityStrayedAway(Entity pEntity, Vector3 vRoadblockPosition)
		{
			if (pEntity.Position.DistanceTo(vRoadblockPosition) > 25f)
			{
				return true;
			}
			return false;
		}

		public bool Update()
		{
			UpdateSpeedzones();
			UpdateSpikestrips();
			if (Game.FrameCount % 10 == 0 && AttemptRelease())
			{
				return false;
			}
			return true;
		}

		private void UpdateSpikestrips()
		{
			if (SpikeProps.Count == 0)
			{
				return;
			}
			bool bShouldPopTires = ShouldSpikesPopTires(RoadblockLocation);
			if (PopTires == bShouldPopTires)
			{
				return;
			}
			foreach (Prop pProp in SpikeProps)
			{
				if (pProp.IsUsable())
				{
					pProp.SetConfigFlag(PropConfigFlags.PopTires, bShouldPopTires);
				}
			}
			PopTires = bShouldPopTires;
		}

		private void UpdateSpeedzones()
		{
			if (RemovedSpeedzones)
			{
				return;
			}
			bool bRemoveSpeedzones = false;
			for (int i = 0; i < CurrentRoadblockVehs.Length; i++)
			{
				Vehicle pVehicle = CurrentRoadblockVehs[i];
				if (pVehicle.IsUsable() && pVehicle.HasDriver())
				{
					bRemoveSpeedzones = true;
					break;
				}
			}
			if (!bRemoveSpeedzones)
			{
				return;
			}
			foreach (SpeedZone rNode in SpeedZones.ToList())
			{
				if (rNode.Speed <= 0f)
				{
					rNode.Remove();
					SpeedZones.Remove(rNode);
				}
			}
			RemovedSpeedzones = true;
		}

		private bool AttemptRelease()
		{
			if (SixStarResponse.ScriptDisabled)
			{
				Release();
				return true;
			}
			if (ShouldReleaseDueToEntitiesDespawned())
			{
				Release();
				Log.Write(Log.Level.DEBUG, this, $"Spice was removed because all peds and vehicles have despawned! Peds Count: {CurrentRoadblockPeds.Length} - Vehicle Count: {CurrentRoadblockVehs.Length}");
				return true;
			}
			if (ShouldReleaseDueToEntitiesStrayedAway())
			{
				Release();
				Log.Write(Log.Level.DEBUG, this, $"Spice was removed because all vehicles have despawned or strayed away from the roadblock! Peds Count: {CurrentRoadblockPeds.Length} - Vehicle Count: {CurrentRoadblockVehs.Length}");
				return true;
			}
			return false;
		}

		public void Release()
		{
			foreach (Entity entity in SpiceEntities)
			{
				if (entity.SetPopulationType(EntityPopulationType.RandomAmbient))
				{
					bool delete = false;
					if (entity is Ped ped)
					{
						delete = !ped.IsInVehicle();
						ped.SetConfigFlag(PedConfigFlagToggles.DontRemoveWithValidOrder, value: false);
					}
					if (entity is Vehicle vehicle)
					{
						delete = vehicle.IsEmpty();
						vehicle.SetConfigFlag(VehicleConfigFlags.IsInRoadBlock, toggle: false);
						vehicle.SetConfigFlag(VehicleConfigFlags.TryToRemoveAggressively, toggle: true);
					}
					if (entity is Prop prop && SpikeProps.Contains(prop))
					{
						prop.SetConfigFlag(PropConfigFlags.PopTires, toggle: true);
					}
					if (delete && !entity.IsInViewOfPlayer())
					{
						entity.DeleteEntity();
					}
				}
			}
			SpiceEntities.Clear();
			foreach (PathNode node in SwitchedOffNodes)
			{
				if (node.IsLoaded)
				{
					node.IsSwitchedOff = false;
				}
			}
			SwitchedOffNodes.Clear();
			foreach (SpeedZone speedZone in SpeedZones)
			{
				speedZone.Remove();
			}
			SpeedZones.Clear();
		}

		private bool ShouldReleaseDueToEntitiesDespawned()
		{
			if (CurrentRoadblockVehs.Any((Vehicle v) => v.IsUsable()))
			{
				return false;
			}
			if (CurrentRoadblockPeds.Any((Ped p) => p.IsUsable()))
			{
				return false;
			}
			return true;
		}

		private bool ShouldReleaseDueToEntitiesStrayedAway()
		{
			if (!Me.IsPlaying || Me.HasFailedMission)
			{
				return true;
			}
			if (!IsPlayerFarAwayFromRoadblock(RoadblockLocation))
			{
				return false;
			}
			Vehicle[] currentRoadblockVehs = CurrentRoadblockVehs;
			foreach (Vehicle pVehicle in currentRoadblockVehs)
			{
				if (pVehicle.IsUsable() && !HasEntityStrayedAway(pVehicle, RoadblockLocation))
				{
					return false;
				}
			}
			if (IsPlayerLookingAtRoadblock(RoadblockLocation))
			{
				return false;
			}
			return true;
		}

		public override bool Equals(object obj)
		{
			if (obj is RoadblockSpice r)
			{
				return r.Guid == Guid;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return Guid.GetHashCode();
		}

		public override string ToString()
		{
			return "Roadblock-" + Guid.ToString();
		}
	}

	private class EntityGroundProbe
	{
		public readonly Entity Entity;

		public readonly Vector3 SourcePos;

		public readonly Vector3 Rotation;

		public Vector3 CurrentPos;

		public readonly bool IsDynamic;

		public readonly bool IsSpike;

		public readonly int Time;

		public int FrameTime;

		public int RetryTime => Time + 5000;

		public EntityGroundProbe(Entity entity, Vector3 source, Vector3 current, Vector3 rotation, bool dynamic = false, bool spike = false)
		{
			Entity = entity;
			SourcePos = source;
			CurrentPos = current;
			Rotation = rotation;
			IsDynamic = dynamic;
			IsSpike = spike;
			Time = Environment.TickCount;
			FrameTime = Game.FrameCount;
		}

		public bool Update()
		{
			if (!Entity.IsUsable())
			{
				Log.Write(Log.Level.DEBUG, "OnGroundCorrection", $"Entity [{Entity.Handle}] it's no longer usable, removing...");
				return false;
			}
			if (Entity.IsWaitingForWorldCollision() || !Entity.HasCollisionLoadedAroundEntity())
			{
				Streaming.RequestCollisionAt(SourcePos);
				return true;
			}
			if (Entity is Vehicle vehicle)
			{
				vehicle.Rotation = Rotation;
			}
			if (Entity is Prop prop && !prop.PlaceOnGround(3f))
			{
				Log.Write(Log.Level.DEBUG, "OnGroundCorrection", $"Prop [{Entity.Handle}] was not placed on ground after ground check...");
			}
			EntityType type = Entity.EntityType;
			float entityz = Entity.Position.Z + Entity.Model.Dimensions.rearBottomLeft.Z;
			Log.Write(Log.Level.VERBOSE, "OnGroundCorrection", $"{type} Z: {entityz} - Spawn Z: {SourcePos.Z}");
			if (Math.Abs(entityz - SourcePos.Z) >= 2f)
			{
				Entity.RemoveEntity();
				Log.Write(Log.Level.WARN, "OnGroundCorrection", $"Ground Position is either too low or too high to be used for this {type} [{Entity.Handle}], deleting...");
				return false;
			}
			Log.Write(Log.Level.DEBUG, "OnGroundCorrection", $"{type} [{Entity.Handle}] was placed on ground correctly - Time elapsed: {Environment.TickCount - Time}");
			return false;
		}
	}

	private static Roadblocks Instance;

	public static bool DefensiveCops = false;

	private const float GroundDiffThreshold = 2f;

	private static readonly Model StingerModel = new Model("p_ld_stinger_s");

	private static readonly Queue<DispatchRoadblock> SpawnRequests = new Queue<DispatchRoadblock>();

	private static readonly HashSet<RoadblockSpice> ActiveRoadblocks = new HashSet<RoadblockSpice>();

	private static readonly List<EntityGroundProbe> EntityGroundProbes = new List<EntityGroundProbe>();

	public static IEnumerable<Vector3> RoadblockLocations = ActiveRoadblocks.Select((RoadblockSpice r) => r.RoadblockLocation);

	public Roadblocks()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
		Instance = Instance ?? this;
	}

	private void OnAbort(object sender, EventArgs e)
	{
		Log.Write(Log.Level.ERROR, "Roadblocks Aborted = ", "true");
		EntityGroundProbes.Clear();
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (ShouldPauseScript())
		{
			Pause();
			return;
		}
		ProcessRoadblockRequests();
		ProcessEntityGroundCorrection();
	}

	private static void WakeUpScript()
	{
		Instance = Instance ?? Script.InstantiateScript<Roadblocks>();
		Instance?.Resume();
	}

	private static bool ShouldPauseScript()
	{
		if (SpawnRequests.Count > 0)
		{
			return false;
		}
		if (EntityGroundProbes.Count > 0)
		{
			return false;
		}
		return true;
	}

	public static void AddSpawnRequest(DispatchRoadblock roadblock)
	{
		SpawnRequests.Enqueue(roadblock);
		WakeUpScript();
	}

	private static void AddToGroundCheck(EntityGroundProbe set)
	{
		if (!EntityGroundProbes.Contains(set))
		{
			EntityGroundProbes.Add(set);
			WakeUpScript();
		}
	}

	private static Vector3 GetModelRotation(DispatchRoadblock rinfo, ModelHeading heading, BlockType block)
	{
		Vector3 forward = Vector3.WorldNorth;
		switch (heading)
		{
		case ModelHeading.XForward:
			forward = rinfo.SpawnPoints[4];
			break;
		case ModelHeading.XSide:
			forward = -rinfo.SpawnPoints[3];
			break;
		case ModelHeading.YForward:
			forward = -rinfo.SpawnPoints[4];
			break;
		case ModelHeading.YSide:
			forward = rinfo.SpawnPoints[3];
			break;
		}
		switch (block)
		{
		case BlockType.BackBlock:
		case BlockType.BackBlock2:
			forward.Z = rinfo.BackInclination.Z;
			break;
		case BlockType.FrontBlock2:
		case BlockType.FrontBlock:
			forward.Z = rinfo.FrontInclination.Z;
			break;
		}
		return Geometry.EulerFromDirection(forward);
	}

	private static void ProcessEntityGroundCorrection()
	{
		if (EntityGroundProbes.Count == 0)
		{
			return;
		}
		for (int i = EntityGroundProbes.Count - 1; i >= 0; i--)
		{
			EntityGroundProbe probe = EntityGroundProbes[i];
			if (!probe.Update())
			{
				EntityGroundProbes.Remove(probe);
			}
		}
	}

	private static void ProcessRoadblockRequests()
	{
		if (SpawnRequests.Count != 0 && SetupSpice(SpawnRequests.Dequeue(), out var spice))
		{
			ActiveRoadblocks.Add(spice);
			SpiceManager.WakeUpScript();
		}
	}

	private static bool SetupSpice(DispatchRoadblock rRequest, out RoadblockSpice pSpice)
	{
		pSpice = new RoadblockSpice(rRequest);
		if (SixStarResponse.ScriptDisabled)
		{
			return false;
		}
		if (!Storage.DispatchGroupDictionary.TryGetValue(rRequest.VehicleSetName, out var rGroup))
		{
			Log.Write(print: true, Log.Level.ERROR, "RoadblockSpice", "Unable to find DispatchGroup in dictionary!");
			return false;
		}
		Log.Write(Log.Level.DEBUG, "RoadblockSpice", $"Roadblock Position: {rRequest.Position}");
		Log.Write(Log.Level.DEBUG, "RoadblockSpice", "DispatchGroup Tag: " + rGroup.Tag);
		List<ResponseRoadblocks> roadblockSets = rGroup.RoadblockSets;
		if (roadblockSets == null || !roadblockSets.Any())
		{
			Log.Write(Log.Level.DEBUG, "RoadblockSpice", "No Roadblock Tags found...");
			return false;
		}
		HashSet<Model> pModelRequests = new HashSet<Model>();
		Dictionary<Vehicle, VehicleSpawnInfo> pGunnerVehicles = new Dictionary<Vehicle, VehicleSpawnInfo>(rRequest.Vehicles.Length);
		ResponseRoadblocks rSpiceSet = rGroup.RoadblockSets.RandomElement();
		Log.Write(Log.Level.DEBUG, "RoadblockSpice", "SpiceSet Tag: " + rSpiceSet.Tag);
		float fRoadLength = 0f;
		float fRoadWidth = (rRequest.SpawnPoints[0] - rRequest.SpawnPoints[1]).Length();
		Vehicle[] vehicles = rRequest.Vehicles;
		foreach (Vehicle pVehicle in vehicles)
		{
			if (!pVehicle.IsUsable())
			{
				continue;
			}
			Model rVehicleModel = pVehicle.Model;
			Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Roadblock Vehicle model is {rVehicleModel} [{pVehicle.Handle}]");
			float fVehicleLength = rVehicleModel.Dimensions.GetLength();
			if (fVehicleLength > fRoadLength)
			{
				fRoadLength = fVehicleLength + 0.5f;
			}
			VehicleSpawnInfo rVehicleInfo = rGroup.VehicleInfos.Where((VehicleSpawnInfo x) => x.Model == rVehicleModel).RandomElement();
			List<VehicleSeat> gunnerSeats = rVehicleInfo.GunnerSeats;
			if (gunnerSeats != null && gunnerSeats.Count > 0)
			{
				pGunnerVehicles.Add(pVehicle, rVehicleInfo);
				rGroup.PedInfos.ForEach(delegate(PedSpawnInfo pedSpawnInfo)
				{
					pModelRequests.Add(pedSpawnInfo.Model);
				});
			}
			pVehicle.ApplySpawnInfo(rVehicleInfo);
			pVehicle.IsSirenActive = true;
			pVehicle.NeedsToBeHotwired = false;
			pVehicle.CanPretendOccupants = false;
			pVehicle.PreviouslyOwnedByPlayer = false;
			pVehicle.SetConfigFlag(VehicleConfigFlags.SirenMutedByCode, toggle: false);
			pVehicle.SetScriptedLightSetting(ScriptedVehicleLightSetting.SetVehicleLightsOn);
			pVehicle.SetResetAlphaDisabled(toggle: false);
			pVehicle.SetResetAlpha(toggle: true);
		}
		Ped[] peds = rRequest.Peds;
		foreach (Ped pPed in peds)
		{
			if (pPed.IsUsable())
			{
				Model rPedModel = pPed.Model;
				Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Roadblock Ped Model is {rPedModel} [{pPed.Handle}]");
				PedSpawnInfo pInfo = rGroup.PedInfos.Where((PedSpawnInfo x) => x.Model == rPedModel).RandomElement();
				pPed.ApplySpawnInfo(pInfo);
				SetPedDefensiveAttributes(pPed);
				pPed.ResetDefaultTask();
				pPed.SetResetAlphaDisabled(toggle: false);
				pPed.SetResetAlpha(toggle: true);
			}
		}
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", "VehicleSetName: " + rRequest.VehicleSetName);
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", "IsSpikeStrip: " + rRequest.IsSpikeStrip);
		int iPropCount = rRequest.Props.Count();
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Number of Props for this Roadblock: {iPropCount}");
		if (fRoadWidth <= 0f)
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", "Roadblock is too short to spawn at this Position: " + rRequest.Position);
			return true;
		}
		RoadblockInfo rRoadblockInfo = new RoadblockInfo
		{
			RoadWidth = fRoadWidth,
			RoadLength = fRoadLength,
			Group = rGroup,
			Roadblock = rRequest,
			SpikeProps = pSpice.SpikeProps,
			EntityList = pSpice.SpiceEntities,
			SpeedZones = pSpice.SpeedZones,
			SwitchedOffNodes = pSpice.SwitchedOffNodes
		};
		rRequest.BackNode = rRequest.Position;
		rRequest.FrontNode = rRequest.Position;
		PathNode pRoadblockNode = PathFind.GetClosestVehicleNode(rRequest.Position, 5f);
		if (pRoadblockNode != null)
		{
			Vector3 vNodeCenter = pRoadblockNode.Position;
			CPathFind.FindNodeClosestToNodeFavorDirectionInput rInput = new CPathFind.FindNodeClosestToNodeFavorDirectionInput
			{
				Node = pRoadblockNode,
				Direction = rRequest.SpawnPoints[4],
				RandomVariance = 0f,
				IncludeDeadEndNodes = true,
				IncludeSwitchedOffNodes = true,
				CanFollowIncomingLinks = true,
				CanFollowOutgoingLinks = true
			};
			if (CPathFind.FindNodeClosestToNodeFavorDirection(rInput, out var rOutput))
			{
				rRequest.FrontNode = rOutput.Node.Position;
				rRequest.FrontInclination = vNodeCenter - rRequest.FrontNode;
				rRequest.FrontInclination.Normalize();
			}
			rInput.Direction = -rRequest.SpawnPoints[4];
			if (CPathFind.FindNodeClosestToNodeFavorDirection(rInput, out rOutput))
			{
				rRequest.BackNode = rOutput.Node.Position;
				rRequest.BackInclination = rRequest.BackNode - vNodeCenter;
				rRequest.BackInclination.Normalize();
			}
		}
		int iNumberOfSpeedNodes = (int)Math.Round(fRoadWidth / 0.5f);
		if (iNumberOfSpeedNodes > 0)
		{
			SetupSpeedZones(rRoadblockInfo, rSpiceSet.FrontBlock2.BlockSpacing, rSpiceSet.BackBlock2.BlockSpacing, iNumberOfSpeedNodes);
		}
		SetupVehicleNodes(rRoadblockInfo, 75f);
		foreach (PathNode switchedOffNode in rRoadblockInfo.SwitchedOffNodes)
		{
			switchedOffNode.IsSwitchedOff = true;
		}
		bool bDeleteProps = true;
		Dictionary<BlockType, SpiceSpawnInfo> pSpiceSpawns = new Dictionary<BlockType, SpiceSpawnInfo>();
		(BlockType, SpiceBlock)[] obj = new(BlockType, SpiceBlock)[4]
		{
			(BlockType.FrontBlock2, rSpiceSet.FrontBlock2),
			(BlockType.FrontBlock, rSpiceSet.FrontBlock),
			(BlockType.BackBlock, rSpiceSet.BackBlock),
			(BlockType.BackBlock2, rSpiceSet.BackBlock2)
		};
		if (rRequest.IsSpikeStrip && iPropCount > 0)
		{
			ResponseBarrierTypeSet rBarrierTypeSet = rGroup.BarrierTypeSets.RandomElement();
			Log.Write(Log.Level.VERBOSE, "RoadblockSpice", "BarrierTypeSet chosen is: " + rBarrierTypeSet.Tag);
			WeightedList<PropSpawnInfo> models = rBarrierTypeSet.Models;
			if (models != null && models.Count > 0)
			{
				PropSpawnInfo rBarrierSpawnInfo = rBarrierTypeSet.Models.RandomElement();
				Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"BarrierModel chosen is: {rBarrierSpawnInfo.Model} [{rBarrierSpawnInfo.Tag}]");
				bDeleteProps = false;
				SpiceSpawnInfo rSpawnInfo = new SpiceSpawnInfo
				{
					Type = SpiceType.Prop,
					Model = rBarrierSpawnInfo.Model,
					Separation = rBarrierSpawnInfo.Separation,
					Heading = rBarrierSpawnInfo.Heading,
					Measure = rBarrierSpawnInfo.Measure,
					PropInfo = rBarrierSpawnInfo
				};
				pModelRequests.Add(rBarrierSpawnInfo.Model);
				pSpiceSpawns.Add(BlockType.Main, rSpawnInfo);
			}
		}
		(BlockType, SpiceBlock)[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			(BlockType, SpiceBlock) pBlock = array[i];
			if (!CanSpawnSpiceBlock(pBlock.Item1, pBlock.Item2))
			{
				continue;
			}
			if (!TrySetupSpiceblock(pBlock.Item2, rRoadblockInfo, out var rSpawnInfo2))
				continue;
			if (rSpawnInfo2.Type == SpiceType.NewsCrew)
			{
				if (rSpawnInfo2.NewsCrewInfo.HasValue)
				{
					NewsCrewSpawnInfo rNewsCrew = rSpawnInfo2.NewsCrewInfo.Value;
					pModelRequests.Add(rNewsCrew.NewsVan.Model);
					pModelRequests.Add(rNewsCrew.CameraMan.Model);
					pModelRequests.Add(rNewsCrew.Reporter.Model);
					pModelRequests.Add(rNewsCrew.Camera);
					pModelRequests.Add(rNewsCrew.Microphone);
				}
			}
			else
			{
				pModelRequests.Add(rSpawnInfo2.Model);
			}
			pSpiceSpawns.Add(pBlock.Item1, rSpawnInfo2);
		}
		LoadAllRequestedModels(rRequest.Position, pModelRequests);
		foreach (KeyValuePair<Vehicle, VehicleSpawnInfo> rGunnerVehicle in pGunnerVehicles)
		{
			Vehicle pVehicle2 = rGunnerVehicle.Key;
			if (!pVehicle2.IsUsable())
			{
				continue;
			}
			foreach (Ped pPed2 in FillGunnerSeats(pVehicle2, rGunnerVehicle.Value, rGroup.PedInfos.RandomElement()))
			{
				pSpice.SpiceEntities.Add(pPed2);
			}
		}
		if (bDeleteProps)
		{
			Prop[] props = rRequest.Props;
			for (int i = 0; i < props.Length; i++)
			{
				props[i].DeleteEntity();
			}
		}
		foreach (KeyValuePair<BlockType, SpiceSpawnInfo> pBlock2 in pSpiceSpawns)
		{
			SpawnSpiceBlock(pBlock2.Key, pBlock2.Value, rRoadblockInfo);
		}
		return true;
	}

	private static bool CanSpawnSpiceBlock(BlockType eBlockType, SpiceBlock rSpiceBlock)
	{
		if (rSpiceBlock.Chance < RandomNumber.GetDouble())
		{
			return false;
		}
		if (rSpiceBlock.NightOnly && GameClock.Now.IsDayTime())
		{
			return false;
		}
		switch (rSpiceBlock.Type)
		{
		case SpiceType.Prop:
		{
			WeightedList<PropSpawnInfo> propModels = rSpiceBlock.PropModels;
			if (propModels != null && propModels.Count > 0)
			{
				return true;
			}
			return false;
		}
		case SpiceType.Ped:
		{
			WeightedList<PedSpawnInfo> pedModels = rSpiceBlock.PedModels;
			if (pedModels != null && pedModels.Count > 0)
			{
				return true;
			}
			if (rSpiceBlock.UseRoadblockGroupPeds)
			{
				return true;
			}
			return false;
		}
		case SpiceType.Vehicle:
		{
			WeightedList<VehicleSpawnInfo> vehicleModels2 = rSpiceBlock.VehicleModels;
			if (vehicleModels2 != null && vehicleModels2.Count > 0)
			{
				return true;
			}
			if (rSpiceBlock.UseRoadblockGroupVehicles)
			{
				return true;
			}
			return false;
		}
		case SpiceType.NewsCrew:
		{
			if (!CanSpawnNewsCrewForBlockType(eBlockType))
			{
				return false;
			}
			WeightedList<PedSpawnInfo> cameramanModels = rSpiceBlock.NewsCrew.CameramanModels;
			if (cameramanModels == null || cameramanModels.Count <= 0)
			{
				return false;
			}
			WeightedList<PedSpawnInfo> reporterModels = rSpiceBlock.NewsCrew.ReporterModels;
			if (reporterModels == null || reporterModels.Count <= 0)
			{
				return false;
			}
			WeightedList<VehicleSpawnInfo> vehicleModels = rSpiceBlock.NewsCrew.VehicleModels;
			if (vehicleModels == null || vehicleModels.Count <= 0)
			{
				return false;
			}
			if (rSpiceBlock.NewsCrew.Camera == default(Model))
			{
				return false;
			}
			if (rSpiceBlock.NewsCrew.Microphone == default(Model))
			{
				return false;
			}
			return true;
		}
		default:
			return false;
		}
	}

	private static bool CanSpawnNewsCrewForBlockType(BlockType eBlockType)
	{
		if (eBlockType == BlockType.FrontBlock2 || eBlockType == BlockType.BackBlock2)
		{
			return true;
		}
		return false;
	}

	private static bool TrySetupSpiceblock(SpiceBlock rSpiceBlock, RoadblockInfo rRoadblockInfo, out SpiceSpawnInfo rSpawnInfo)
	{
		rSpawnInfo = new SpiceSpawnInfo
		{
			Type = rSpiceBlock.Type,
			BlockSpacing = rSpiceBlock.BlockSpacing,
			RightSideOnly = rSpiceBlock.RightSideOnly,
			VehicleFillGunnerSeats = rSpiceBlock.VehicleFillGunSeats
		};
		switch (rSpiceBlock.Type)
		{
		case SpiceType.Vehicle:
		{
			IEnumerable<VehicleSpawnInfo> configured = rSpiceBlock.UseRoadblockGroupVehicles
				? rRoadblockInfo.Group.VehicleInfos : rSpiceBlock.VehicleModels;
			var vehicles = DispatchVehicleSelection.AvailableVehicles(configured, DispatchVehicleSelection.IsAvailable);
			if (vehicles.Length == 0)
				return false;
			VehicleSpawnInfo rVehicleInfo = vehicles.RandomElement();
			rSpawnInfo.Model = rVehicleInfo.Model;
			rSpawnInfo.Heading = rSpiceBlock.VehicleHeading;
			rSpawnInfo.Measure = rSpiceBlock.VehicleMeasure;
			rSpawnInfo.Separation = rSpiceBlock.VehicleSeparation;
			rSpawnInfo.VehicleInfo = rVehicleInfo;
			if (rSpawnInfo.VehicleFillGunnerSeats)
			{
				rSpawnInfo.PedInfo = rRoadblockInfo.Group.PedInfos.RandomElement();
			}
			break;
		}
		case SpiceType.Ped:
		{
			PedSpawnInfo rPedInfo = ((!rSpiceBlock.UseRoadblockGroupPeds) ? rSpiceBlock.PedModels.RandomElement() : rRoadblockInfo.Group.PedInfos.RandomElement());
			rSpawnInfo.Model = rPedInfo.Model;
			rSpawnInfo.Heading = rSpiceBlock.PedHeading;
			rSpawnInfo.Measure = rSpiceBlock.PedMeasure;
			rSpawnInfo.Separation = rSpiceBlock.PedSeparation;
			rSpawnInfo.PedInfo = rPedInfo;
			break;
		}
		case SpiceType.Prop:
		{
			PropSpawnInfo rPropInfo = rSpiceBlock.PropModels.RandomElement();
			rSpawnInfo.Model = rPropInfo.Model;
			rSpawnInfo.Heading = rPropInfo.Heading;
			rSpawnInfo.Measure = rPropInfo.Measure;
			rSpawnInfo.Separation = rPropInfo.Separation;
			rSpawnInfo.PropInfo = rPropInfo;
			break;
		}
		case SpiceType.NewsCrew:
		{
			VehicleSpawnInfo rVehicleInfo = rSpiceBlock.NewsCrew.VehicleModels.RandomElement();
			rSpawnInfo.Model = rVehicleInfo.Model;
			rSpawnInfo.Heading = ModelHeading.YForward;
			rSpawnInfo.Measure = ModelMeasure.Length;
			rSpawnInfo.Separation = rSpiceBlock.VehicleSeparation;
			rSpawnInfo.NewsCrewInfo = new NewsCrewSpawnInfo
			{
				NewsVan = rVehicleInfo,
				CameraMan = rSpiceBlock.NewsCrew.CameramanModels.RandomElement(),
				Reporter = rSpiceBlock.NewsCrew.ReporterModels.RandomElement(),
				Camera = rSpiceBlock.NewsCrew.Camera,
				Microphone = rSpiceBlock.NewsCrew.Microphone
			};
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		return true;
	}

	private static void SpawnSpiceBlock(BlockType eBlockType, SpiceSpawnInfo rSpawnInfo, RoadblockInfo rInfo)
	{
		Model rModel = rSpawnInfo.Model;
		string sDebugHeader = "RoadblockSpice-" + eBlockType;
		if (rSpawnInfo.Type == SpiceType.NewsCrew)
		{
			Log.Write(Log.Level.DEBUG, sDebugHeader, "This is a News Crew spawn");
			if (!rSpawnInfo.NewsCrewInfo.HasValue)
			{
				return;
			}
			NewsCrewSpawnInfo rNewsCrewSpawnInfo = rSpawnInfo.NewsCrewInfo.Value;
			if (!rNewsCrewSpawnInfo.NewsVan.Model.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"News Vehicle model {rNewsCrewSpawnInfo.NewsVan.Model} doesn't exist. Check your game files!");
				return;
			}
			if (!rNewsCrewSpawnInfo.CameraMan.Model.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"News cameraman model {rNewsCrewSpawnInfo.CameraMan.Model} doesn't exist. Check your game files!");
				return;
			}
			if (!rNewsCrewSpawnInfo.Reporter.Model.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"News Reporter model {rNewsCrewSpawnInfo.Reporter.Model} doesn't exist. Check your game files!");
				return;
			}
			if (!rNewsCrewSpawnInfo.Camera.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"Camera Prop model {rNewsCrewSpawnInfo.Camera} doesn't exist. Check your game files!");
				return;
			}
			if (!rNewsCrewSpawnInfo.Microphone.IsInCdImage)
			{
				Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"Microphone Prop model {rNewsCrewSpawnInfo.Microphone} doesn't exist. Check your game files!");
				return;
			}
			if (!rNewsCrewSpawnInfo.NewsVan.Model.IsLoaded)
			{
				Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request news Vehicle model {rNewsCrewSpawnInfo.NewsVan.Model}...");
				return;
			}
			if (!rNewsCrewSpawnInfo.CameraMan.Model.IsLoaded)
			{
				Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request news cameraman model {rNewsCrewSpawnInfo.CameraMan.Model}...");
				return;
			}
			if (!rNewsCrewSpawnInfo.Reporter.Model.IsLoaded)
			{
				Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request news reporter model {rNewsCrewSpawnInfo.Reporter.Model}...");
				return;
			}
			if (!rNewsCrewSpawnInfo.Camera.IsLoaded)
			{
				Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request camera pProp model {rNewsCrewSpawnInfo.Camera}...");
				return;
			}
			if (!rNewsCrewSpawnInfo.Microphone.IsLoaded)
			{
				Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request microphone pProp model {rNewsCrewSpawnInfo.Microphone}...");
				return;
			}
		}
		if (!rModel.IsInCdImage)
		{
			Log.Write(print: true, Log.Level.ERROR, sDebugHeader, $"Spice entity model {rModel} doesn't exist. Check your game files!");
			return;
		}
		if (!rModel.IsLoaded)
		{
			Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Unable to request spice entity model {rModel}...");
			return;
		}
		(Vector3, Vector3) vModelDimensions = rModel.Dimensions;
		float fModelWidth = vModelDimensions.GetWidth();
		float fModelLength = vModelDimensions.GetLength();
		string sEntityLogName = "Entity";
		if (rModel.IsVehicle)
		{
			sEntityLogName = ((rSpawnInfo.Type == SpiceType.NewsCrew) ? "News Van" : "Vehicle");
		}
		else if (rModel.IsPed)
		{
			sEntityLogName = "Ped";
		}
		else if (rModel.IsProp)
		{
			sEntityLogName = "Prop";
		}
		string text = sEntityLogName;
		Model model = rModel;
		Log.Write(Log.Level.VERBOSE, sDebugHeader, text + " Model: " + model.ToString());
		Log.Write(Log.Level.VERBOSE, sDebugHeader, sEntityLogName + " Width: " + fModelWidth);
		Log.Write(Log.Level.VERBOSE, sDebugHeader, sEntityLogName + " Length: " + fModelLength);
		Log.Write(Log.Level.VERBOSE, sDebugHeader, "Current Roadblock Width: " + rInfo.RoadLength);
		float fModelSpace = 0f;
		float fModelSeparation = rSpawnInfo.Separation;
		fModelSpace = rSpawnInfo.Measure switch
		{
			ModelMeasure.Width => vModelDimensions.GetWidth() + fModelSeparation, 
			ModelMeasure.Length => vModelDimensions.GetLength() + fModelSeparation, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		float fModelOffset = fModelSpace * 0.5f;
		Vector3 vModelRotation = GetModelRotation(rInfo.Roadblock, rSpawnInfo.Heading, eBlockType);
		if (eBlockType == BlockType.Main)
		{
			int iTotalPropCount = 0;
			(Vector3, Vector3) vSpikePropDimensions = StingerModel.Dimensions;
			float fSpikePropHalfLength = vSpikePropDimensions.GetLength() * 0.5f;
			Prop[] props = rInfo.Roadblock.Props;
			foreach (Prop pProp in props)
			{
				if (!pProp.IsUsable())
				{
					continue;
				}
				Model rPropModel = pProp.Model;
				Log.Write(Log.Level.VERBOSE, sDebugHeader, $"Prop model is {rPropModel} [{pProp.Handle}]");
				if (rPropModel != StingerModel)
				{
					pProp.DeleteEntity();
					Log.Write(print: true, Log.Level.WARN, sDebugHeader, $"Prop [{pProp.Handle}] is not a spikestrip!");
					continue;
				}
				Vector3 vPropPosition = pProp.Position;
				Vector3 vPropRotation = pProp.Rotation;
				Vector3 forwardVector = pProp.ForwardVector;
				Vector3 vPointA = forwardVector * fSpikePropHalfLength + vPropPosition;
				Vector3 vPointB = forwardVector * (0f - fSpikePropHalfLength) + vPropPosition;
				float fWidthBetweenPoints = (vPointA - vPointB).Length();
				pProp.DeleteEntity();
				float num = vPropPosition.Z + vSpikePropDimensions.Item1.Z;
				Log.Write(Log.Level.VERBOSE, sDebugHeader, $"Prop Z: {vPropPosition.Z} - Roadblock Z: {rInfo.Roadblock.Position.Z}");
				if (Math.Abs(num - rInfo.Roadblock.Position.Z) >= 2f)
				{
					Log.Write(Log.Level.DEBUG, sDebugHeader, $"Spike pProp [{pProp.Handle}] is too high or too low from the roadblock origin!");
					continue;
				}
				Log.Write(Log.Level.VERBOSE, sDebugHeader, "Spike Rotation: " + vPropRotation);
				if (rModel == StingerModel)
				{
					Prop pPropSpike = CreateSpiceProp(rModel, vPropPosition, vPropRotation, isDynamic: false, isSpike: true, BlockType.Main);
					if (pPropSpike.IsUsable())
					{
						rInfo.EntityList.Add(pPropSpike);
						rInfo.SpikeProps.Add(pPropSpike);
						iTotalPropCount++;
					}
				}
				else
				{
					if (!rSpawnInfo.PropInfo.HasValue)
					{
						continue;
					}
					PropSpawnInfo rBarrierInfo = rSpawnInfo.PropInfo.Value;
					float fPropOffset = fModelOffset;
					int iNumberOfProps = (int)Math.Round(fWidthBetweenPoints / fModelSpace);
					for (int j = 0; j < iNumberOfProps; j++)
					{
						Vector3 vSpawnPosition = vPointB + rInfo.Roadblock.SpawnPoints[3] * fPropOffset + rInfo.Roadblock.SpawnPoints[4];
						Prop pPropBarrier = CreateSpiceProp(rModel, vSpawnPosition, vModelRotation, rBarrierInfo.IsDynamic, rBarrierInfo.IsSpike, BlockType.Main);
						if (pPropBarrier.IsUsable())
						{
							rInfo.EntityList.Add(pPropBarrier);
							if (rBarrierInfo.IsSpike)
							{
								rInfo.SpikeProps.Add(pPropBarrier);
							}
						}
						fPropOffset += fModelSpace;
						iTotalPropCount++;
					}
				}
			}
			Log.Write(Log.Level.DEBUG, sDebugHeader, $"Can Fit This Many Props: {iTotalPropCount}");
		}
		else
		{
			int iNumberOfModels = ((fModelSpace > 0f) ? ((int)Math.Round(rInfo.RoadWidth / fModelSpace)) : 0);
			if (iNumberOfModels == 0)
			{
				Log.Write(Log.Level.VERBOSE, sDebugHeader, "There isn't enough space to fit any models here...");
				return;
			}
			if (rSpawnInfo.RightSideOnly && iNumberOfModels >= 1)
			{
				iNumberOfModels = 1;
				Log.Write(Log.Level.VERBOSE, sDebugHeader, "RightSideOnly is in use. Allowing only one model on the right side...");
			}
			Log.Write(Log.Level.DEBUG, sDebugHeader, $"Can Fit This Many Models: {iNumberOfModels}");
			if (rSpawnInfo.Type == SpiceType.NewsCrew)
			{
				Vector3[] vSpawnPositions = new Vector3[3];
				Vector3 vDirectionNode;
				switch (eBlockType)
				{
				case BlockType.FrontBlock2:
				case BlockType.FrontBlock:
					vSpawnPositions[0] = rInfo.Roadblock.SpawnPoints[1] + new Vector3(rInfo.Roadblock.SpawnPoints[3].X * -1f, rInfo.Roadblock.SpawnPoints[3].Y * -1f, 0f) * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (rInfo.RoadLength + rSpawnInfo.BlockSpacing + 5f);
					vSpawnPositions[1] = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * (0f - fModelOffset) + rInfo.Roadblock.SpawnPoints[4] * (rInfo.RoadLength + rSpawnInfo.BlockSpacing + 2f);
					vSpawnPositions[2] = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * (0f - fModelOffset) + rInfo.Roadblock.SpawnPoints[4] * (rInfo.RoadLength + rSpawnInfo.BlockSpacing + 5f);
					vDirectionNode = rInfo.Roadblock.FrontNode;
					break;
				case BlockType.BackBlock:
				case BlockType.BackBlock2:
					vSpawnPositions[0] = rInfo.Roadblock.SpawnPoints[1] + new Vector3(rInfo.Roadblock.SpawnPoints[3].X * -1f, rInfo.Roadblock.SpawnPoints[3].Y * -1f, 0f) * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (0f - rInfo.RoadLength + (0f - rSpawnInfo.BlockSpacing) + -5f);
					vSpawnPositions[1] = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * (0f - fModelOffset) + rInfo.Roadblock.SpawnPoints[4] * (0f - rInfo.RoadLength + (0f - rSpawnInfo.BlockSpacing) + -5f);
					vSpawnPositions[2] = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * (0f - fModelOffset) + rInfo.Roadblock.SpawnPoints[4] * (0f - rInfo.RoadLength + (0f - rSpawnInfo.BlockSpacing) + -2f);
					vDirectionNode = rInfo.Roadblock.BackNode;
					break;
				default:
					throw new ArgumentOutOfRangeException();
				}
				for (int k = 0; k < vSpawnPositions.Length; k++)
				{
					Log.Write(Log.Level.VERBOSE, sDebugHeader, $"Spawn point height {k + 1} is: {vSpawnPositions[k].Z}");
					vSpawnPositions[k].Z = Vector3.Lerp(vSpawnPositions[k], vDirectionNode, Math.Min(vSpawnPositions[k].DistanceTo2D(rInfo.Roadblock.Position) / vDirectionNode.DistanceTo2D(rInfo.Roadblock.Position), 1f)).Z;
					Log.Write(Log.Level.VERBOSE, sDebugHeader, $"New spawn point height {k + 1} is: {vSpawnPositions[k].Z}");
				}
				NewsCrewSpawnInfo rNewsCrew = rSpawnInfo.NewsCrewInfo.Value;
				Vehicle pNewsVan = CreateSpiceVehicle(rNewsCrew.NewsVan, vSpawnPositions[0], vModelRotation, rInfo.Group.Agency, eBlockType, placeOnGround: true, isNewsVan: true);
				Ped pCameraman = CreateNewsPed(pNewsVan, rNewsCrew.CameraMan, vSpawnPositions[1], (0f - vModelRotation.Z).Normalize(), eBlockType);
				Ped pReporter = CreateNewsPed(pNewsVan, rNewsCrew.Reporter, vSpawnPositions[2], (0f - vModelRotation.Z).Normalize(), eBlockType, placeOnGround: true, isReporter: true);
				if (!pNewsVan.IsUsable() || !pCameraman.IsUsable() || !pReporter.IsUsable())
				{
					Log.Write(print: true, Log.Level.WARN, sDebugHeader, "Failed to spawn news crew");
					pNewsVan?.RemoveEntity();
					pCameraman?.RemoveEntity();
					pReporter?.RemoveEntity();
					return;
				}
				Prop pCamera = SpawnQueue.CreateProp(rNewsCrew.Camera, vSpawnPositions[1]);
				Prop pMicrophone = SpawnQueue.CreateProp(rNewsCrew.Microphone, vSpawnPositions[2]);
				if (!pCamera.IsUsable() || !pMicrophone.IsUsable())
				{
					Log.Write(print: true, Log.Level.WARN, sDebugHeader, "Failed to spawn news crew props");
					pCamera?.RemoveEntity();
					pMicrophone?.RemoveEntity();
					pNewsVan.RemoveEntity();
					pCameraman.RemoveEntity();
					pReporter.RemoveEntity();
					return;
				}
				pCamera.SetPopulationType(EntityPopulationType.Mission, force: true);
				pMicrophone.SetPopulationType(EntityPopulationType.Mission, force: true);
				pCamera.AttachTo(pCameraman.Bones[Bone.PHRightHand], Vector3.Zero, Vector3.Zero, detachWhenDead: false, detachWhenRagdoll: false, activeCollisions: false, useBasicAttachIfPed: false, EulerRotationOrder.YXZ, attachOffsetIsRelative: true, markAsNoLongerNeededWhenDetached: true);
				pMicrophone.AttachTo(pReporter.Bones[Bone.SkelRightHand], new Vector3(0.11f, 0.05f, -0.02f), new Vector3(-90f, 0f, -15f), detachWhenDead: false, detachWhenRagdoll: false, activeCollisions: false, useBasicAttachIfPed: false, EulerRotationOrder.YXZ, attachOffsetIsRelative: true, markAsNoLongerNeededWhenDetached: true);
				rInfo.EntityList.Add(pNewsVan);
				rInfo.EntityList.Add(pCameraman);
				rInfo.EntityList.Add(pReporter);
				rInfo.EntityList.Add(pCamera);
				rInfo.EntityList.Add(pMicrophone);
				Ped_AI_Controller.LaunchAI(pCameraman, new NewsCameramanAI(pCameraman, pCamera, pReporter, rInfo.Roadblock.Peds));
				Ped_AI_Controller.LaunchAI(pReporter, new NewsReporterAI(pReporter, pMicrophone, pCameraman, rInfo.Roadblock.Peds));
				rNewsCrew.NewsVan.Model.RemoveResourceFromMemory();
				rNewsCrew.CameraMan.Model.RemoveResourceFromMemory();
				rNewsCrew.Reporter.Model.RemoveResourceFromMemory();
				rNewsCrew.Camera.RemoveResourceFromMemory();
				rNewsCrew.Microphone.RemoveResourceFromMemory();
				return;
			}
			List<Ped> pGroupPeds = new List<Ped>();
			for (int l = 0; l < iNumberOfModels; l++)
			{
				Vector3 vSpawnPosition2;
				Vector3 vDirectionNode2;
				switch (eBlockType)
				{
				case BlockType.FrontBlock2:
					vSpawnPosition2 = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (rInfo.RoadLength + rSpawnInfo.BlockSpacing + 2f);
					vDirectionNode2 = rInfo.Roadblock.FrontNode;
					break;
				case BlockType.FrontBlock:
					vSpawnPosition2 = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (rInfo.RoadLength + rSpawnInfo.BlockSpacing);
					vDirectionNode2 = rInfo.Roadblock.FrontNode;
					break;
				case BlockType.BackBlock:
					vSpawnPosition2 = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (0f - rInfo.RoadLength + (0f - rSpawnInfo.BlockSpacing));
					vDirectionNode2 = rInfo.Roadblock.BackNode;
					break;
				case BlockType.BackBlock2:
					vSpawnPosition2 = rInfo.Roadblock.SpawnPoints[0] + rInfo.Roadblock.SpawnPoints[3] * fModelOffset + rInfo.Roadblock.SpawnPoints[4] * (0f - rInfo.RoadLength + (0f - rSpawnInfo.BlockSpacing) + -2f);
					vDirectionNode2 = rInfo.Roadblock.BackNode;
					break;
				default:
					throw new ArgumentOutOfRangeException();
				}
				Log.Write(Log.Level.VERBOSE, sDebugHeader, $"{eBlockType} - Spawn point height {l + 1} is: {vSpawnPosition2.Z}");
				vSpawnPosition2.Z = Vector3.Lerp(vSpawnPosition2, vDirectionNode2, Math.Min(vSpawnPosition2.DistanceTo2D(rInfo.Roadblock.Position) / vDirectionNode2.DistanceTo2D(rInfo.Roadblock.Position), 1f)).Z;
				Log.Write(Log.Level.VERBOSE, sDebugHeader, $"{eBlockType} - New spawn point height {l + 1} is: {vSpawnPosition2.Z}");
				Entity pSpiceEntity = null;
				switch (rSpawnInfo.Type)
				{
				case SpiceType.Vehicle:
					if (rSpawnInfo.VehicleInfo.HasValue)
					{
						pSpiceEntity = CreateSpiceVehicle(rSpawnInfo.VehicleInfo.Value, vSpawnPosition2, vModelRotation, rInfo.Group.Agency, eBlockType);
					}
					break;
				case SpiceType.Ped:
					if (rSpawnInfo.PedInfo.HasValue)
					{
						pSpiceEntity = CreateSpicePed(rSpawnInfo.PedInfo.Value, vSpawnPosition2, (0f - vModelRotation.Z).Normalize(), eBlockType);
					}
					break;
				case SpiceType.Prop:
					if (rSpawnInfo.PropInfo.HasValue)
					{
						PropSpawnInfo pInfo = rSpawnInfo.PropInfo.Value;
						pSpiceEntity = CreateSpiceProp(rModel, vSpawnPosition2, vModelRotation, pInfo.IsDynamic, pInfo.IsSpike, eBlockType);
					}
					break;
				}
				if (pSpiceEntity.IsUsable())
				{
					if (pSpiceEntity is Ped { PedType: PedType.Swat } pPed)
					{
						pGroupPeds.Add(pPed);
					}
					if (pSpiceEntity is Prop pProp2 && pProp2.GetConfigFlag(PropConfigFlags.PopTires))
					{
						rInfo.SpikeProps.Add(pProp2);
					}
					if (pSpiceEntity is Vehicle pVehicle && rSpawnInfo.VehicleFillGunnerSeats && rSpawnInfo.PedInfo.HasValue && rSpawnInfo.VehicleInfo.HasValue)
					{
						PedSpawnInfo pInfo2 = rSpawnInfo.PedInfo.Value;
						VehicleSpawnInfo vInfo = rSpawnInfo.VehicleInfo.Value;
						FillGunnerSeats(pVehicle, vInfo, pInfo2).ForEach(delegate(Ped e)
						{
							rInfo.EntityList.Add(e);
						});
					}
					rInfo.EntityList.Add(pSpiceEntity);
				}
				fModelOffset += fModelSpace;
			}
			if (pGroupPeds.CreatePedGroup())
			{
				foreach (Ped pPed2 in pGroupPeds)
				{
					pPed2.ResetDefaultTask();
					pPed2.Weapons.Select(pPed2.Weapons.BestWeapon, equipNow: true);
				}
			}
		}
		rModel.RemoveResourceFromMemory();
	}

	private static void SetupSpeedZones(RoadblockInfo rRoadblockInfo, float fFrontSpacing, float fBackSpacing, int iNumberOfSpeedNodes)
	{
		SpeedZone rPrimarySpeedNode = new SpeedZone(rRoadblockInfo.Roadblock.Position, 50f, 7f);
		rRoadblockInfo.SpeedZones.Add(rPrimarySpeedNode);
		float fOffset = 0.5f;
		for (int i = 0; i < iNumberOfSpeedNodes; i++)
		{
			Vector3 vSpawnPosition = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (0f - rRoadblockInfo.RoadLength + (0f - fBackSpacing) - 6f);
			SpeedZone rSpeedNode = new SpeedZone(vSpawnPosition, 8f, 3f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode);
			fOffset += 0.5f;
		}
		fOffset = 0.5f;
		for (int j = 0; j < iNumberOfSpeedNodes; j++)
		{
			Vector3 vSpawnPosition2 = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (rRoadblockInfo.RoadLength + fFrontSpacing + 6f);
			SpeedZone rSpeedNode2 = new SpeedZone(vSpawnPosition2, 8f, 3f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode2);
			fOffset += 0.5f;
		}
		fOffset = 0.5f;
		for (int k = 0; k < iNumberOfSpeedNodes; k++)
		{
			Vector3 vSpawnPosition3 = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (0f - rRoadblockInfo.RoadLength + (0f - fBackSpacing) - 4f);
			SpeedZone rSpeedNode3 = new SpeedZone(vSpawnPosition3, 2f, 0f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode3);
			fOffset += 0.5f;
		}
		fOffset = 0.5f;
		for (int l = 0; l < iNumberOfSpeedNodes; l++)
		{
			Vector3 vSpawnPosition4 = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (0f - rRoadblockInfo.RoadLength + (0f - fBackSpacing) - 2f);
			SpeedZone rSpeedNode4 = new SpeedZone(vSpawnPosition4, 2f, 0f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode4);
			fOffset += 0.5f;
		}
		fOffset = 0.5f;
		for (int m = 0; m < iNumberOfSpeedNodes; m++)
		{
			Vector3 vSpawnPosition5 = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (rRoadblockInfo.RoadLength + fFrontSpacing + 4f);
			SpeedZone rSpeedNode5 = new SpeedZone(vSpawnPosition5, 2f, 0f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode5);
			fOffset += 0.5f;
		}
		fOffset = 0.5f;
		for (int n = 0; n < iNumberOfSpeedNodes; n++)
		{
			Vector3 vSpawnPosition6 = rRoadblockInfo.Roadblock.SpawnPoints[0] + rRoadblockInfo.Roadblock.SpawnPoints[3] * fOffset + rRoadblockInfo.Roadblock.SpawnPoints[4] * (rRoadblockInfo.RoadLength + fFrontSpacing + 2f);
			SpeedZone rSpeedNode6 = new SpeedZone(vSpawnPosition6, 2f, 0f);
			rRoadblockInfo.SpeedZones.Add(rSpeedNode6);
			fOffset += 0.5f;
		}
	}

	private static void SetupVehicleNodes(RoadblockInfo rRoadblockInfo, float fMaxDistance)
	{
		for (int i = 0; i < 8; i++)
		{
			float fAngle = 360f * (float)i * 0.0174533f / 8f;
			Vector3 vDirection = new Vector3
			{
				X = fAngle.Sin(),
				Y = fAngle.Cos(),
				Z = 0f
			};
			CPathFind.FindNodeInDirectionInput input = new CPathFind.FindNodeInDirectionInput(rRoadblockInfo.Roadblock.Position, vDirection, fMaxDistance);
			input.MaxRandomVariance = 1.1f;
			input.MaxDistanceToTravel = fMaxDistance;
			input.IncludeSwitchedOffNodes = false;
			input.IncludeDeadEndNodes = true;
			input.UseOriginalSwitchedOffValue = true;
			input.CanFollowIncomingLinks = true;
			ExploreNodesInDirection(input, rRoadblockInfo.SwitchedOffNodes);
		}
	}

	private static void ExploreNodesInDirection(CPathFind.FindNodeInDirectionInput input, HashSet<PathNode> pNodes)
	{
		CPathFind.FindNodeInDirectionOutput output = default(CPathFind.FindNodeInDirectionOutput);
		Vector2 vInitialDirection = input.InitialDirection;
		PathNode pNode = input.Node;
		Vector2 vInitialPosition;
		if ((object)pNode == null || !pNode.IsLoaded)
		{
			vInitialPosition = input.InitialPosition;
			pNode = PathFind.GetClosestVehicleNode(input.InitialPosition, 10000f, (VehiclePathNodePropertyFlags x) => input.IncludeSwitchedOffNodes || !x.HasFlag(VehiclePathNodePropertyFlags.SwitchedOff));
			if (pNode == null)
			{
				return;
			}
		}
		else
		{
			vInitialPosition = pNode.Position;
		}
		output.Node = pNode;
		pNodes.Add(pNode);
		Vector2 vTarget = vInitialPosition + vInitialDirection * input.MinDistance;
		Vector2 vDirection = vInitialDirection;
		float fMinDistanceSq = input.MinDistance * input.MinDistance;
		float fDistanceTraveled = 0f;
		while (fDistanceTraveled < input.MaxDistanceToTravel)
		{
			Vector2 vOldPosition = pNode.Position;
			CPathFind.FindNodeClosestToNodeFavorDirectionInput input2 = new CPathFind.FindNodeClosestToNodeFavorDirectionInput(pNode, vDirection);
			input2.Exception = output.PreviousNode;
			input2.RandomVariance = input.MaxRandomVariance;
			input2.IncludeDeadEndNodes = input.IncludeDeadEndNodes;
			input2.IncludeSwitchedOffNodes = input.IncludeSwitchedOffNodes;
			input2.UseOriginalSwitchedOffValue = input.UseOriginalSwitchedOffValue;
			input2.CanFollowOutgoingLinks = input.CanFollowOutgoingLinks;
			input2.CanFollowIncomingLinks = input.CanFollowIncomingLinks;
			if (CPathFind.FindNodeClosestToNodeFavorDirection(input2, out var rOutput))
			{
				pNode = rOutput.Node;
				if ((object)pNode != null && pNode.IsLoaded)
				{
					fDistanceTraveled += rOutput.Distance;
					output.PreviousNode = output.Node;
					output.Node = pNode;
					pNodes.Add(pNode);
					Vector2 vNewPosition = pNode.Position;
					if (vNewPosition.DistanceToSquared(vInitialPosition) >= fMinDistanceSq)
					{
						break;
					}
					vDirection = ((!input.FollowRoad) ? (vTarget - vNewPosition) : (vNewPosition - vOldPosition));
					vDirection.Normalize();
					continue;
				}
				break;
			}
			break;
		}
	}

	private static void LoadAllRequestedModels(Vector3 position, HashSet<Model> models)
	{
		models.RemoveWhere((Model m) => !m.IsInCdImage);
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Requesting {models.Count} models...");
		foreach (Model model in models)
		{
			StreamingController.Request(model);
		}
		bool bAllModelsLoaded = false;
		int iRequestTime = Environment.TickCount;
		while (Environment.TickCount < iRequestTime + 5000)
		{
			bAllModelsLoaded = true;
			foreach (Model model2 in models)
			{
				if (!model2.IsLoaded)
				{
					bAllModelsLoaded = false;
					break;
				}
			}
			Streaming.RequestCollisionAt(position);
			if (bAllModelsLoaded)
			{
				break;
			}
			Script.Yield();
		}
		Streaming.RequestCollisionAt(position);
		if (bAllModelsLoaded)
		{
			Log.Write(Log.Level.VERBOSE, "RoadblockSpice", "All models have been loaded successfully - Time elapsed: " + (Environment.TickCount - iRequestTime));
		}
		else
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", "Unable to load one or more models...");
		}
	}

	private static List<Ped> FillGunnerSeats(Vehicle vehicle, VehicleSpawnInfo vInfo, PedSpawnInfo pInfo)
	{
		List<Ped> gunners = new List<Ped>();
		if (vInfo.GunnerSeats.Count == 0)
		{
			return gunners;
		}
		if (!vehicle.IsUsable())
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", $"Unable to fill gunner seats because Vehicle [{vehicle?.Handle}] is not usable!");
			return gunners;
		}
		if (!pInfo.Model.IsInCdImage)
		{
			Log.Write(print: true, Log.Level.ERROR, "RoadblockSpice", "Roadblock spice gunner model doesn't exist. Check your game files!");
			return gunners;
		}
		if (!pInfo.Model.IsLoaded)
		{
			pInfo.Model.RemoveResourceFromMemory();
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", "Unable to request the roadblock spice gunner model...");
			return gunners;
		}
		gunners.Capacity = vInfo.GunnerSeats.Count;
		foreach (VehicleSeat gunnerseat in vInfo.GunnerSeats)
		{
			Ped ped = CreateSpicePed(pInfo, Vector3.One, 0f, BlockType.Main, placeOnGround: false);
			if (ped.IsUsable())
			{
				ped.SetIntoVehicle(vehicle, gunnerseat);
				gunners.Add(ped);
			}
		}
		pInfo.Model.RemoveResourceFromMemory();
		GunnerAI_Controller.LaunchVehicleAI(vehicle, vInfo);
		return gunners;
	}

	private static void SetPedDefensiveAttributes(Ped ped)
	{
		if (DefensiveCops)
		{
			ped.CombatMovement = CombatMovement.Defensive;
			ped.SetCombatAttribute(CombatAttributes.CanCommandeerVehicles, activeSkill: false);
			ped.SetCombatAttribute(CombatAttributes.SwitchToAdvanceIfCantFindCover, activeSkill: true);
			ped.SetCombatFloatAttribute(CombatFloatAttributes.BlindFireChance, 0f);
			if (ped.Weapons.BestWeapon.Group == WeaponGroup.Sniper)
			{
				ped.CombatRange = CombatRange.VeryFar;
				ped.SetChanceOfFiringBlanks(0f, 0f);
				ped.SetCombatAttribute(CombatAttributes.UseProximityAccuracy, activeSkill: true);
				ped.SetCombatFloatAttribute(CombatFloatAttributes.StrafeWhenMovingChance, 0f);
			}
			else
			{
				ped.SetCombatFloatAttribute(CombatFloatAttributes.MaxShootingDistance, 150f);
			}
		}
	}

	private static Ped CreateSpicePed(PedSpawnInfo pinfo, Vector3 spawnPos, float heading, BlockType block = BlockType.None, bool placeOnGround = true)
	{
		Model model = pinfo.Model;
		Ped ped = SpawnQueue.CreatePed(model, spawnPos, heading);
		if (!ped.IsUsable())
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", $"{block}: Failed to create spice pPed");
			return null;
		}
		ped.SetPopulationType(EntityPopulationType.RandomAmbient, force: true);
		ped.ApplySpawnInfo(pinfo);
		ped.DontLoadCollision = false;
		ped.SetAsLawEnforcement(PedType.Cop, ped.PedType == PedType.Swat);
		ped.SetLawEnforcementOrder();
		if (ped.GetIntelligence()?.GetOrder() is CPoliceOrder order)
		{
			order.PoliceDispatchOrder = CPoliceOrder.OrderType.PO_WANTED_WAIT_AT_ROAD_BLOCK;
		}
		ped.TargetLossResponse = TargetLossResponse.SearchForTarget;
		ped.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
		ped.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
		ped.SetCombatAttribute(CombatAttributes.DisableFleeFromCombat, activeSkill: true);
		ped.SetConfigFlag(PedConfigFlagToggles.CreatedByDispatch, value: true);
		ped.SetConfigFlag(PedConfigFlagToggles.DontRemoveWithValidOrder, value: true);
		SetPedDefensiveAttributes(ped);
		ped.SetResetAlphaDisabled(toggle: false);
		ped.SetResetAlpha(toggle: true);
		var (minDim, maxDim) = model.Dimensions;
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Ped Model {model} => BottomZ: {minDim.Z} - TopZ: {maxDim.Z}");
		ped.SetConfigFlag(PedConfigFlagToggles.ShouldFixIfNoCollision, value: true);
		ped.AllowsFreezeWaitingOnCollision = true;
		EntityMonitor.SpawnedPeds.Add(ped);
		if (placeOnGround)
		{
			AddToGroundCheck(new EntityGroundProbe(ped, spawnPos, ped.Position, ped.ForwardVector));
			Log.Write(Log.Level.DEBUG, "RoadblockSpice", $"Ped [{ped.Handle}] added to place on ground check: {model}");
		}
		return ped;
	}

	private static Ped CreateNewsPed(Vehicle newsvan, PedSpawnInfo pinfo, Vector3 spawnPos, float heading, BlockType block = BlockType.None, bool placeOnGround = true, bool isReporter = false)
	{
		Model model = pinfo.Model;
		VehicleSeat seat = ((!isReporter) ? VehicleSeat.Driver : VehicleSeat.Passenger);
		if (!newsvan.IsUsable() || !newsvan.IsSeatFree(seat))
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", string.Format("{0}: Failed to create {1}", block, isReporter ? "news reporter" : "news cameraman"));
			return null;
		}
		Ped ped = SpawnQueue.CreatePedInsideVehicle(model, newsvan, seat);
		if (!ped.IsUsable())
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", string.Format("{0}: Failed to create {1}", block, isReporter ? "news reporter" : "news cameraman"));
			return null;
		}
		ped.Task.ClearAllImmediately();
		ped.Position = spawnPos;
		ped.Heading = heading;
		ped.SetPopulationType(EntityPopulationType.RandomPermanent, force: true);
		ped.ApplySpawnInfo(pinfo);
		ped.DontLoadCollision = false;
		ped.SetConfigFlag(PedConfigFlagToggles.AllowMedicsToReviveMe, value: true);
		ped.SetConfigFlag(PedConfigFlagToggles.CanBeAgitated, value: false);
		ped.SetConfigFlag(PedConfigFlagToggles.CreatedByDispatch, value: true);
		ped.SetConfigFlag(PedConfigFlagToggles.DisableTalkTo, value: false);
		ped.SetConfigFlag(PedConfigFlagToggles.DisableShockingEvents, value: true);
		ped.SetConfigFlag(PedConfigFlagToggles.KeepTasksAfterCleanUp, value: true);
		ped.SetConfigFlag(PedConfigFlagToggles.KeepRelationshipGroupAfterCleanUp, value: true);
		ped.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: false);
		ped.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: true);
		ped.SetFleeAttributes(FleeAttributes.DisableHandsUp, activeSkill: true);
		ped.SetResetAlphaDisabled(toggle: false);
		ped.SetResetAlpha(toggle: true);
		var (minDim, maxDim) = model.Dimensions;
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Ped Model {model} => BottomZ: {minDim.Z} - TopZ: {maxDim.Z}");
		ped.SetConfigFlag(PedConfigFlagToggles.ShouldFixIfNoCollision, value: true);
		ped.AllowsFreezeWaitingOnCollision = true;
		EntityMonitor.SpawnedPeds.Add(ped);
		if (placeOnGround)
		{
			AddToGroundCheck(new EntityGroundProbe(ped, spawnPos, ped.Position, ped.ForwardVector));
			Log.Write(Log.Level.DEBUG, "RoadblockSpice", string.Format("{0} [{1}] added to place on ground check: {2}", isReporter ? "News reporter" : "News cameraman", ped.Handle, model));
		}
		return ped;
	}

	private static Vehicle CreateSpiceVehicle(VehicleSpawnInfo vinfo, Vector3 spawnPos, Vector3 spawnRot, string agency, BlockType block = BlockType.None, bool placeOnGround = true, bool isNewsVan = false)
	{
		Model model = vinfo.Model;
		(Vector3 rearBottomLeft, Vector3 frontTopRight) dimensions = model.Dimensions;
		Vector3 minDim = dimensions.rearBottomLeft;
		Vector3 maxDim = dimensions.frontTopRight;
		Vehicle vehicle = SpawnQueue.CreateVehicle(model, spawnPos, (0f - spawnRot.Z).Normalize());
		if (!vehicle.IsUsable())
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", string.Format("{0}: Failed to create {1}", block, isNewsVan ? "news van" : "spice vehicle"));
			return null;
		}
		vehicle.SetPopulationType(EntityPopulationType.Mission, force: true);
		vehicle.ApplySpawnInfo(vinfo, agency);
		vehicle.DontLoadCollision = false;
		vehicle.Rotation = spawnRot;
		if (!isNewsVan)
		{
			vehicle.IsSirenActive = true;
		}
		vehicle.NeedsToBeHotwired = false;
		vehicle.CanPretendOccupants = false;
		vehicle.PreviouslyOwnedByPlayer = false;
		vehicle.SetConfigFlag(VehicleConfigFlags.IsInRoadBlock, toggle: true);
		vehicle.SetConfigFlag(VehicleConfigFlags.WasCreatedByDispatch, toggle: true);
		vehicle.SetConfigFlag(VehicleConfigFlags.RemoveWithEmptyCopOrWreckedVehs, toggle: true);
		vehicle.SetScriptedLightSetting(ScriptedVehicleLightSetting.SetVehicleLightsOn);
		vehicle.SetResetAlphaDisabled(toggle: false);
		vehicle.SetResetAlpha(toggle: true);
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Vehicle Model {model} => BottomZ: {minDim.Z} - TopZ: {maxDim.Z}");
		vehicle.SetShouldFreezeWaitingOnCollision(shouldFreeze: true);
		if (placeOnGround)
		{
			if (vehicle.PlaceOnGround())
			{
				float vehiclez = vehicle.Position.Z + minDim.Z;
				Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Vehicle Z: {vehiclez} - Spawn Z: {spawnPos.Z}");
				if (Math.Abs(vehiclez - spawnPos.Z) >= 2f)
				{
					vehicle.RemoveEntity();
					Log.Write(Log.Level.WARN, "RoadblockSpice", string.Format("{0} Vehicle [{1}] was deleted because ground Position is either too low or too high to be used", isNewsVan ? "News" : "Spice", vehicle.Handle));
					return null;
				}
				vehicle.Rotation = spawnRot;
				Log.Write(Log.Level.DEBUG, "RoadblockSpice", string.Format("{0} Vehicle [{1}] was placed on ground correctly", isNewsVan ? "News" : "Spice", vehicle.Handle));
				return vehicle;
			}
			AddToGroundCheck(new EntityGroundProbe(vehicle, spawnPos, vehicle.Position, spawnRot));
			Log.Write(Log.Level.DEBUG, "RoadblockSpice", string.Format("{0} Vehicle [{1}] added to place on ground check: {2}", isNewsVan ? "News" : "Spice", vehicle.Handle, model));
		}
		return vehicle;
	}

	private static Prop CreateSpiceProp(Model model, Vector3 spawnPos, Vector3 spawnRot, bool isDynamic, bool isSpike, BlockType block = BlockType.None, bool placeOnGround = true)
	{
		(Vector3 rearBottomLeft, Vector3 frontTopRight) dimensions = model.Dimensions;
		Vector3 minDim = dimensions.rearBottomLeft;
		Vector3 maxDim = dimensions.frontTopRight;
		Prop prop = SpawnQueue.CreateProp(model, spawnPos, isDynamic);
		if (!prop.IsUsable())
		{
			Log.Write(print: true, Log.Level.WARN, "RoadblockSpice", $"{block}: Failed to create spice pProp");
			return null;
		}
		prop.SetPopulationType(EntityPopulationType.Mission, force: true);
		prop.ForceVehiclesToAvoid(!isDynamic | isSpike);
		prop.DontLoadCollision = false;
		prop.Rotation = spawnRot;
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", string.Format("{0}  LOD distance is: {1}", isSpike ? "Spike" : "Prop", prop.LodDistance));
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", string.Format("Before GroundCorrection {0} has collision: {1}", isSpike ? "spike" : "entity", prop.IsCollisionEnabled));
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", string.Format("Before GroundCorrection {0} is static: {1}", isSpike ? "spike" : "entity", prop.IsStatic));
		prop.LodDistance = 400;
		if (!isDynamic)
		{
			prop.IsPositionFrozen = true;
		}
		if (isSpike)
		{
			prop.SetConfigFlag(PropConfigFlags.PopTires, toggle: true);
		}
		prop.SetResetAlphaDisabled(toggle: false);
		prop.SetResetAlpha(toggle: true);
		Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Prop Model {model} => BottomZ: {minDim.Z} - TopZ: {maxDim.Z}");
		prop.ActivatePhysicsOnUnfrozen(isDynamic);
		prop.AllowsFreezeWaitingOnCollision = true;
		if (placeOnGround)
		{
			if (prop.HasCollisionLoadedAroundEntity() && prop.PlaceOnGround(3f))
			{
				float propz = prop.Position.Z + minDim.Z;
				Log.Write(Log.Level.VERBOSE, "RoadblockSpice", $"Prop Z: {propz} - Spawn Z: {spawnPos.Z}");
				if (Math.Abs(propz - spawnPos.Z) >= 2f)
				{
					prop.RemoveEntity();
					Log.Write(Log.Level.WARN, "RoadblockSpice", string.Format("{0} [{1}] was deleted because ground Position is either too low or too high to be used", isSpike ? "Spike" : "Prop", prop.Handle));
					return null;
				}
				Log.Write(Log.Level.DEBUG, "RoadblockSpice", string.Format("{0} [{1}] was placed on ground correctly", isSpike ? "Spike" : "Prop", prop.Handle));
				return prop;
			}
			AddToGroundCheck(new EntityGroundProbe(prop, spawnPos, prop.Position, spawnRot, isDynamic, isSpike));
			Log.Write(Log.Level.DEBUG, "RoadblockSpice", string.Format("{0} [{1}] added to place on ground check: {2}", isSpike ? "Spike" : "Prop", prop.Handle, model));
		}
		return prop;
	}
}
