using System.Runtime.InteropServices;
using GTA.Math;

namespace GTA;

[StructLayout(LayoutKind.Explicit, Size = 40)]
public struct CPathNode
{
	[FieldOffset(0)]
	public unsafe CPathNode* Next;

	[FieldOffset(8)]
	public unsafe CPathNode* Previous;

	[FieldOffset(16)]
	public ushort RegionId;

	[FieldOffset(18)]
	public ushort NodeId;

	[FieldOffset(20)]
	public uint StreetNameHash;

	[FieldOffset(26)]
	public ushort StartIndexOfLinks;

	[FieldOffset(28)]
	public short PositionX;

	[FieldOffset(30)]
	public short PositionY;

	[FieldOffset(32)]
	public ushort Flags1;

	[FieldOffset(34)]
	public short PositionZ;

	[FieldOffset(36)]
	public byte Flags2;

	[FieldOffset(37)]
	public byte Flags3;

	[FieldOffset(38)]
	public byte Flags4;

	[FieldOffset(39)]
	public byte Flags5;

	public byte FloodFillGroup => (byte)(Flags1 & 7);

	public bool OffroadNode => (Flags1 & 8) != 0;

	public bool OnPlayersRoad => (Flags1 & 0x10) != 0;

	public bool NoBigVehicles => (Flags1 & 0x20) != 0;

	public bool ForbidsRightTurns => (Flags1 & 0x40) != 0;

	public bool ForbidsLeftTurns => (Flags1 & 0x80) != 0;

	public bool SlipLane => (Flags1 & 0x100) != 0;

	public bool IndicateKeepLeft => (Flags1 & 0x200) != 0;

	public bool IndicateKeepRight => (Flags1 & 0x400) != 0;

	public byte SpecialFunctions => (byte)((Flags1 >> 11) & 0x1F);

	public bool NoGps => (Flags2 & 1) != 0;

	public bool CloseToCamera => (Flags2 & 2) != 0;

	public bool SlipJunction => (Flags2 & 4) != 0;

	public bool AlreadyFound => (Flags2 & 8) != 0;

	public bool SwitchedOffOriginal => (Flags2 & 0x10) != 0;

	public bool WaterNode => (Flags2 & 0x20) != 0;

	public bool HighwayOrLowBridge => (Flags2 & 0x40) != 0;

	public bool SwitchedOff => (Flags2 & 0x80) != 0;

	public bool QualifiesAsJunction => (Flags3 & 1) != 0;

	public byte Speed => (byte)((Flags3 >> 1) & 3);

	public byte NumLinks => (byte)((Flags3 >> 3) & 0x1F);

	public bool InTunnel => (Flags4 & 1) != 0;

	public byte DistanceHash => (byte)((Flags4 >> 1) & 0x7F);

	public byte Density => (byte)(Flags5 & 0xF);

	public byte DeadEndness => (byte)((Flags5 >> 4) & 7);

	public bool LeftOnly => (Flags5 & 0x80) != 0;

	public CNodeAddress GetAddress()
	{
		return new CNodeAddress(RegionId, NodeId);
	}

	public Vector3 GetPosition()
	{
		return new Vector3((float)PositionX * 0.25f, (float)PositionY * 0.25f, (float)PositionZ * (1f / 32f));
	}
}
