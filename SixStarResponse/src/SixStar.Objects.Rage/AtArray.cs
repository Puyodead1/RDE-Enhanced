using System;
using System.Runtime.InteropServices;

namespace SixStar.Objects.Rage;

[StructLayout(LayoutKind.Explicit, Size = 16)]
internal struct AtArray : IDisposable
{
	[FieldOffset(0)]
	public IntPtr Elements;

	[FieldOffset(8)]
	public short Length;

	[FieldOffset(10)]
	public short MaxLength;

	public static AtArray Empty => new AtArray
	{
		Length = 0,
		MaxLength = 0,
		Elements = IntPtr.Zero
	};

	public T Get<T>(int index) where T : unmanaged
	{
		if (index < 0 || index >= Length)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return Marshal.PtrToStructure<T>(Elements + index * Marshal.SizeOf(typeof(T)));
	}

	public void Dispose()
	{
		if (Elements != IntPtr.Zero)
		{
			Marshal.FreeHGlobal(Elements);
			Elements = IntPtr.Zero;
		}
	}

	public static AtArray FromArray<T>(T[] elements) where T : unmanaged
	{
		if (elements != null && elements.Length != 0)
		{
			short length = (short)elements.Length;
			AtArray array = new AtArray
			{
				Length = length,
				MaxLength = length,
				Elements = Marshal.AllocHGlobal(length * Marshal.SizeOf(typeof(T)))
			};
			for (int i = 0; i < length; i++)
			{
				Marshal.StructureToPtr(elements[i], array.Elements + i * Marshal.SizeOf(typeof(T)), fDeleteOld: false);
			}
			return array;
		}
		return Empty;
	}
}
