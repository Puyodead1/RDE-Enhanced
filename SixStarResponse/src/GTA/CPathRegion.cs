using System.Runtime.InteropServices;

namespace GTA;

[StructLayout(LayoutKind.Explicit)]
public struct CPathRegion
{
	[FieldOffset(16)]
	private unsafe readonly CPathNode* Nodes;

	[FieldOffset(24)]
	public uint NodesCount;

	[FieldOffset(28)]
	public uint VehicleNodesCount;

	[FieldOffset(32)]
	public uint PedNodesCount;

	[FieldOffset(40)]
	private unsafe readonly CPathNodeLink* Links;

	[FieldOffset(48)]
	public uint LinksCount;

	public unsafe CPathNode* GetNode(uint nodeIndex)
	{
		return Nodes + nodeIndex;
	}

	public unsafe CPathNode* GetNodes()
	{
		return Nodes;
	}

	public unsafe CPathNodeLink* GetLink(uint linkIndex)
	{
		return Links + linkIndex;
	}

	public unsafe CPathNodeLink* GetLinks()
	{
		return Links;
	}

	public unsafe CPathNodeLink*[] GetLinksForNode(CPathNode* node)
	{
		uint linksCount = node->NumLinks;
		CPathNodeLink*[] links = new CPathNodeLink*[linksCount];
		int j = 0;
		uint i = node->StartIndexOfLinks;
		while (i < node->StartIndexOfLinks + linksCount)
		{
			CPathNodeLink* link = GetLink(i);
			links[j] = link;
			i++;
			j++;
		}
		return links;
	}
}
