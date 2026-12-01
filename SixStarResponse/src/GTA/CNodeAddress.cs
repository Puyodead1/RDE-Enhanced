using System.Runtime.InteropServices;

namespace GTA;

[StructLayout(LayoutKind.Explicit, Size = 4)]
public struct CNodeAddress(ushort region, ushort node)
{
	[FieldOffset(0)]
	public ushort RegionId = region;

	[FieldOffset(2)]
	public ushort NodeId = node;

	public static CNodeAddress Invalid => new CNodeAddress
	{
		NodeId = ushort.MaxValue,
		RegionId = ushort.MaxValue
	};

	public uint GetHandle()
	{
		return (uint)(((NodeId << 16) | RegionId) + 1);
	}

	public static CNodeAddress FromHandle(uint handle)
	{
		uint value = handle - 1;
		return new CNodeAddress((ushort)(value & 0xFFFF), (ushort)(value >> 16));
	}

	public static implicit operator CNodeAddress(uint i)
	{
		return new CNodeAddress((ushort)(i & 0xFFFF), (ushort)(i >> 16));
	}
}
