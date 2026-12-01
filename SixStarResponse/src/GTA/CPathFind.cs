using System;
using System.Linq;
using System.Runtime.InteropServices;
using GTA.Math;
using SixStar;
using SixStar.Helpers;

namespace GTA;

[StructLayout(LayoutKind.Explicit)]
public readonly struct CPathFind
{
	public struct FindNodeClosestToNodeFavorDirectionInput(PathNode pNode, Vector2 vDirection)
	{
		public PathNode Node = pNode;

		public PathNode Exception = null;

		public Vector2 Direction = vDirection;

		public float RandomVariance = 0f;

		public bool IncludeDeadEndNodes = false;

		public bool IncludeSwitchedOffNodes = false;

		public bool UseOriginalSwitchedOffValue = false;

		public bool CanFollowIncomingLinks = false;

		public bool CanFollowOutgoingLinks = true;
	}

	public struct FindNodeClosestToNodeFavorDirectionOutput
	{
		public PathNode Node;

		public float Distance;
	}

	public struct FindNodeInDirectionInput
	{
		public PathNode Node;

		public PathNode NodeToFind;

		public Vector3 InitialPosition;

		public Vector3 InitialDirection;

		public float MinDistance;

		public float MaxDistanceToTravel;

		public float MaxRandomVariance;

		public int MaxLinks;

		public bool FollowRoad;

		public bool IncludeDeadEndNodes;

		public bool DoNotIncludeDeadEndNodesAfterNonDeadEndEncountered;

		public bool IncludeSwitchedOffNodes;

		public bool DoNotIncludeSwitchedOffNodesAfterSwitchedOnEncountered;

		public bool UseOriginalSwitchedOffValue;

		public bool CanFollowIncomingLinks;

		public bool CanFollowOutgoingLinks;

		public bool CanFollowOutgoingLinksFromDeadEndNodes;

		public FindNodeInDirectionInput(PathNode pNode, Vector3 vInitialDirection, float fMinDistance)
		{
			Node = pNode;
			NodeToFind = null;
			InitialPosition = Vector3.Zero;
			InitialDirection = vInitialDirection;
			MinDistance = fMinDistance;
			MaxDistanceToTravel = 400f;
			MaxRandomVariance = 0f;
			MaxLinks = 0;
			FollowRoad = false;
			IncludeDeadEndNodes = false;
			DoNotIncludeDeadEndNodesAfterNonDeadEndEncountered = false;
			IncludeSwitchedOffNodes = false;
			DoNotIncludeSwitchedOffNodesAfterSwitchedOnEncountered = false;
			UseOriginalSwitchedOffValue = false;
			CanFollowIncomingLinks = false;
			CanFollowOutgoingLinks = true;
			CanFollowOutgoingLinksFromDeadEndNodes = false;
		}

		public FindNodeInDirectionInput(Vector3 vInitialPosition, Vector3 vInitialDirection, float fMinDistance)
		{
			this = default(FindNodeInDirectionInput);
			Node = null;
			NodeToFind = null;
			InitialPosition = vInitialPosition;
			InitialDirection = vInitialDirection;
			MinDistance = fMinDistance;
			MaxDistanceToTravel = 400f;
			MaxRandomVariance = 0f;
			MaxLinks = 0;
			FollowRoad = false;
			IncludeDeadEndNodes = false;
			DoNotIncludeDeadEndNodesAfterNonDeadEndEncountered = false;
			IncludeSwitchedOffNodes = false;
			DoNotIncludeSwitchedOffNodesAfterSwitchedOnEncountered = false;
			CanFollowIncomingLinks = false;
			CanFollowOutgoingLinks = true;
			CanFollowOutgoingLinksFromDeadEndNodes = false;
		}
	}

	public struct FindNodeInDirectionOutput
	{
		public PathNode Node;

		public PathNode PreviousNode;
	}

	public struct SpawnPoint
	{
		public PathNode Node;

		public PathNode PreviousNode;

		public PathNodeLink NodeLink;

		public Matrix Matrix;

		public float Score;
	}

	private unsafe static CPathFind* Instance;

	[FieldOffset(5696)]
	private unsafe readonly CPathRegion* Regions;

	private unsafe static CPathFind* GetInstance()
	{
		if (Instance == null)
		{
			Instance = (CPathFind*)(void*)Memory.Pointers.CPathFind_ThePaths;
		}
		return Instance;
	}

	public unsafe static CPathRegion** GetRegions()
	{
		CPathFind* instance = GetInstance();
		if (instance == null)
		{
			return null;
		}
		return &instance->Regions;
	}

	public unsafe static CPathRegion* GetRegion(uint index)
	{
		CPathRegion** regions = GetRegions();
		if (regions == null)
		{
			return null;
		}
		return regions[index];
	}

	public unsafe static CPathNode* GetNode(CNodeAddress id)
	{
		if (id.RegionId < 1024)
		{
			CPathRegion* region = GetRegion(id.RegionId);
			if (region != null && id.NodeId < region->NodesCount)
			{
				return region->GetNode(id.NodeId);
			}
		}
		return null;
	}

	public unsafe static bool FindNodeClosestToNodeFavorDirection(FindNodeClosestToNodeFavorDirectionInput input, out FindNodeClosestToNodeFavorDirectionOutput output)
	{
		output = default(FindNodeClosestToNodeFavorDirectionOutput);
		PathNode pNode = input.Node;
		if ((object)pNode == null || !pNode.IsLoaded)
		{
			return false;
		}
		float fDistance = 0f;
		float fBestScore = 0f;
		PathNode pBestNode = null;
		Vector2 vPosition = pNode.Position;
		PathNodeLink[] allPathNodeLinks = pNode.GetAllPathNodeLinks();
		foreach (PathNodeLink pLink in allPathNodeLinks)
		{
			bool bCanFollowLink = false;
			CPathNodeLink* pLinkProperties = (CPathNodeLink*)(void*)pLink.MemoryAddress;
			if (input.CanFollowOutgoingLinks && pLinkProperties->LanesToOtherNode != 0)
			{
				bCanFollowLink = true;
			}
			if (input.CanFollowIncomingLinks && pLinkProperties->LanesFromOtherNode != 0)
			{
				bCanFollowLink = true;
			}
			if (!bCanFollowLink)
			{
				continue;
			}
			PathNode pOtherNode = pLink.TargetPathNode;
			if (pOtherNode == null || pNode == pOtherNode || input.Exception == pOtherNode)
			{
				continue;
			}
			CPathNode* pOtherNodeProperties = (CPathNode*)(void*)pOtherNode.MemoryAddress;
			if ((input.IncludeSwitchedOffNodes || !(input.UseOriginalSwitchedOffValue ? pOtherNodeProperties->SwitchedOffOriginal : pOtherNodeProperties->SwitchedOff)) && (input.IncludeDeadEndNodes || pOtherNodeProperties->DeadEndness == 0))
			{
				Vector2 vOtherDirection = ((Vector2)pOtherNode.Position - vPosition).Normalized;
				float fScore = Vector2.Dot(input.Direction, vOtherDirection);
				float fMaxRandomVariance = input.RandomVariance;
				if (fMaxRandomVariance > 0f)
				{
					fScore += RandomNumber.GetFloat(0f - fMaxRandomVariance, fMaxRandomVariance);
				}
				if (!(pBestNode != null) || !(fScore <= fBestScore))
				{
					pBestNode = pOtherNode;
					fBestScore = fScore;
					fDistance = (int)pLinkProperties->Distance;
				}
			}
		}
		if (pBestNode == null)
		{
			return false;
		}
		output.Node = pBestNode;
		output.Distance = fDistance;
		return true;
	}

	public unsafe static bool FindNodeInDirection(FindNodeInDirectionInput input, out FindNodeInDirectionOutput output)
	{
		output = default(FindNodeInDirectionOutput);
		Vector2 vInitialDirection = input.InitialDirection;
		PathNode pNode = input.Node;
		Vector2 vInitialPosition;
		if ((object)pNode == null || !pNode.IsLoaded)
		{
			vInitialPosition = input.InitialPosition;
			pNode = PathFind.GetClosestVehicleNode(input.InitialPosition, 10000f, (VehiclePathNodePropertyFlags x) => input.IncludeSwitchedOffNodes || !x.HasFlag(VehiclePathNodePropertyFlags.SwitchedOff));
			if (pNode == null)
			{
				return false;
			}
		}
		else
		{
			vInitialPosition = pNode.Position;
		}
		output.Node = pNode;
		Vector2 vTarget = vInitialPosition + vInitialDirection * input.MinDistance;
		Vector2 vDirection = vInitialDirection;
		float fMinDistanceSq = input.MinDistance * input.MinDistance;
		bool bSwitchedOnEncountered = false;
		bool bNonDeadEndEncountered = false;
		float fDistanceTraveled = 0f;
		while (fDistanceTraveled < input.MaxDistanceToTravel)
		{
			Vector2 vOldPosition = pNode.Position;
			CPathNode* pNodeProperties = (CPathNode*)(void*)pNode.MemoryAddress;
			if (!bSwitchedOnEncountered)
			{
				bSwitchedOnEncountered = !(input.UseOriginalSwitchedOffValue ? pNodeProperties->SwitchedOffOriginal : pNodeProperties->SwitchedOff);
			}
			bool bIncludeSwitchedOffNodes = input.IncludeSwitchedOffNodes;
			if (bIncludeSwitchedOffNodes && input.DoNotIncludeSwitchedOffNodesAfterSwitchedOnEncountered)
			{
				bIncludeSwitchedOffNodes = !bSwitchedOnEncountered;
			}
			if (!bNonDeadEndEncountered)
			{
				bNonDeadEndEncountered = pNodeProperties->DeadEndness == 0;
			}
			bool bIncludeDeadEndNodes = input.IncludeDeadEndNodes;
			if (bIncludeDeadEndNodes && input.DoNotIncludeDeadEndNodesAfterNonDeadEndEncountered)
			{
				bIncludeDeadEndNodes = !bNonDeadEndEncountered;
			}
			bool bCanFollowOutgoingLinks = input.CanFollowOutgoingLinks;
			if (!bCanFollowOutgoingLinks && input.CanFollowOutgoingLinksFromDeadEndNodes)
			{
				bCanFollowOutgoingLinks = pNodeProperties->DeadEndness != 0;
			}
			FindNodeClosestToNodeFavorDirectionInput input2 = new FindNodeClosestToNodeFavorDirectionInput(pNode, vDirection);
			input2.Exception = output.PreviousNode;
			input2.RandomVariance = input.MaxRandomVariance;
			input2.IncludeDeadEndNodes = bIncludeDeadEndNodes;
			input2.IncludeSwitchedOffNodes = bIncludeSwitchedOffNodes;
			input2.UseOriginalSwitchedOffValue = input.UseOriginalSwitchedOffValue;
			input2.CanFollowOutgoingLinks = bCanFollowOutgoingLinks;
			input2.CanFollowIncomingLinks = input.CanFollowIncomingLinks;
			if (!FindNodeClosestToNodeFavorDirection(input2, out var rOutput))
			{
				break;
			}
			pNode = rOutput.Node;
			if ((object)pNode == null || !pNode.IsLoaded)
			{
				break;
			}
			fDistanceTraveled += rOutput.Distance;
			output.PreviousNode = output.Node;
			output.Node = pNode;
			Vector2 vNewPosition = pNode.Position;
			if (vNewPosition.DistanceToSquared(vInitialPosition) >= fMinDistanceSq && (input.MaxLinks == 0 || pNodeProperties->NumLinks <= input.MaxLinks) && (input.NodeToFind == null || input.NodeToFind == pNode))
			{
				return true;
			}
			vDirection = ((!input.FollowRoad) ? (vTarget - vNewPosition) : (vNewPosition - vOldPosition));
			vDirection.Normalize();
		}
		return false;
	}

	public unsafe static bool FindSpawnPointInDirection(PathNode pNode, Vector2 vDirection, float fIdealDistance, out SpawnPoint sSpawnPoint, bool bForceInFront = false, bool bPulledOver = false)
	{
		sSpawnPoint = default(SpawnPoint);
		if (!pNode.IsLoaded)
		{
			return false;
		}
		FindNodeInDirectionInput rInput;
		if (bForceInFront)
		{
			FindNodeInDirectionInput findNodeInDirectionInput = new FindNodeInDirectionInput(pNode, vDirection, fIdealDistance);
			findNodeInDirectionInput.FollowRoad = true;
			rInput = findNodeInDirectionInput;
			if (bPulledOver)
			{
				rInput.MaxLinks = 2;
			}
		}
		else
		{
			FindNodeInDirectionInput findNodeInDirectionInput = new FindNodeInDirectionInput(pNode, vDirection, fIdealDistance);
			findNodeInDirectionInput.MaxRandomVariance = 1.1f;
			findNodeInDirectionInput.MaxDistanceToTravel = fIdealDistance * 3f;
			rInput = findNodeInDirectionInput;
			CPathNode* pNodeProperties = (CPathNode*)(void*)pNode.MemoryAddress;
			if (pNodeProperties->SwitchedOff)
			{
				rInput.IncludeSwitchedOffNodes = true;
				rInput.DoNotIncludeSwitchedOffNodesAfterSwitchedOnEncountered = true;
				rInput.UseOriginalSwitchedOffValue = true;
			}
			if (pNodeProperties->DeadEndness != 0)
			{
				rInput.IncludeDeadEndNodes = true;
				rInput.DoNotIncludeDeadEndNodesAfterNonDeadEndEncountered = true;
				rInput.CanFollowOutgoingLinksFromDeadEndNodes = true;
			}
			rInput.CanFollowIncomingLinks = true;
			rInput.CanFollowOutgoingLinks = false;
		}
		if (!FindNodeInDirection(rInput, out var rOutput))
		{
			return false;
		}
		PathNode node = rOutput.Node;
		if ((object)node != null && node.IsLoaded)
		{
			PathNode previousNode = rOutput.PreviousNode;
			if ((object)previousNode != null && previousNode.IsLoaded)
			{
				PathNodeLink pPathLink = rOutput.PreviousNode.GetAllPathNodeLinks().FirstOrDefault((PathNodeLink link) => link.TargetPathNode == rOutput.Node);
				if (pPathLink == null)
				{
					return false;
				}
				Vector3 vNodePosition = rOutput.Node.Position;
				Vector3 vNewForward = (bForceInFront ? (vNodePosition - rOutput.PreviousNode.Position).Normalized : (rOutput.PreviousNode.Position - vNodePosition).Normalized);
				sSpawnPoint.Node = rOutput.Node;
				sSpawnPoint.NodeLink = pPathLink;
				sSpawnPoint.PreviousNode = rOutput.PreviousNode;
				float fOffset = pPathLink.InitialLaneCenterOffset();
				if (bPulledOver)
				{
					pPathLink.FindRoadBoundaries(out var _, out fOffset);
				}
				Vector3 vSpawnPosition = new Vector3(vNodePosition.X + vNewForward.Y * fOffset, vNodePosition.Y - vNewForward.X * fOffset, vNodePosition.Z);
				sSpawnPoint.Matrix = Geometry.MatrixFromDirection(vSpawnPosition, vNewForward);
				return true;
			}
		}
		return false;
	}
}
