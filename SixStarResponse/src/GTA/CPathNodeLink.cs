using System;
using System.Runtime.InteropServices;

namespace GTA;

[StructLayout(LayoutKind.Explicit, Size = 8)]
public struct CPathNodeLink
{
	private const float LaneWidth = 5.4f;

	private const float LaneWidthNarrow = 4f;

	private const int AllLanesThroughCenterWidth = 15;

	[FieldOffset(0)]
	public ushort RegionId;

	[FieldOffset(2)]
	public ushort NodeId;

	[FieldOffset(4)]
	public byte Flags1;

	[FieldOffset(5)]
	public byte Flags2;

	[FieldOffset(6)]
	public byte Flags3;

	[FieldOffset(7)]
	public byte Flags4;

	public bool GpsCanGoBothWays => (Flags1 & 1) != 0;

	public bool BlockIfNoLanes => (Flags1 & 2) != 0;

	public ushort Tilt => (byte)((Flags1 >> 2) & 0x1F);

	public ushort TiltFalloff => (byte)((Flags1 & 0x80) | (Flags2 & 1));

	public bool NarrowRoad => (Flags2 & 2) != 0;

	public bool LeadsToDeadEnd => (Flags2 & 4) != 0;

	public bool LeadsFromDeadEnd => (Flags2 & 8) != 0;

	public ushort Width => (byte)((Flags2 >> 4) & 0xF);

	public bool DontUseForNavigation => (Flags3 & 1) != 0;

	public bool ShortCut => (Flags3 & 2) != 0;

	public ushort LanesFromOtherNode => (byte)((Flags3 >> 2) & 7);

	public ushort LanesToOtherNode => (byte)((Flags3 >> 5) & 7);

	public ushort Distance => Flags4;

	public float InitialLaneCenterOffset()
	{
		if (Width == 15)
		{
			return 0f;
		}
		float fWidth = (NarrowRoad ? 4f : 5.4f);
		if (LanesToOtherNode == 0)
		{
			return fWidth * (0.5f - (float)(int)LanesFromOtherNode * 0.5f);
		}
		if (LanesFromOtherNode == 0)
		{
			return fWidth * (0.5f - (float)(int)LanesToOtherNode * 0.5f);
		}
		return fWidth * 0.5f + (float)(int)Width * 0.5f;
	}

	public void FindRoadBoundaries(out float fRoadWidthOnLeft, out float fRoadWidthOnRight)
	{
		float fLaneWidth = (NarrowRoad ? 4f : 5.4f);
		if (Width == 15)
		{
			fRoadWidthOnRight = (fRoadWidthOnLeft = System.Math.Max((float)(int)LanesFromOtherNode * fLaneWidth, (float)(int)LanesToOtherNode * fLaneWidth) * 0.5f);
			return;
		}
		if (LanesToOtherNode == 0)
		{
			fRoadWidthOnRight = (fRoadWidthOnLeft = (float)(int)LanesFromOtherNode * fLaneWidth * 0.5f);
			return;
		}
		if (LanesFromOtherNode == 0)
		{
			fRoadWidthOnRight = (fRoadWidthOnLeft = (float)(int)LanesToOtherNode * fLaneWidth * 0.5f);
			return;
		}
		fRoadWidthOnLeft = (float)(int)LanesFromOtherNode * fLaneWidth + (float)(int)Width * 0.5f;
		fRoadWidthOnRight = (float)(int)LanesToOtherNode * fLaneWidth + (float)(int)Width * 0.5f;
	}
}
