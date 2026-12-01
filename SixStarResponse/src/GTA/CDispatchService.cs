using System;
using System.Runtime.InteropServices;

namespace GTA;

[StructLayout(LayoutKind.Explicit)]
internal struct CDispatchService
{
	[FieldOffset(0)]
	private IntPtr VFTable;

	[FieldOffset(8)]
	public DispatchType DispatchType;

	[FieldOffset(24)]
	[MarshalAs(UnmanagedType.U1)]
	public bool DispatchActive;

	[FieldOffset(25)]
	[MarshalAs(UnmanagedType.U1)]
	public bool BlockResourceCreation;

	[FieldOffset(26)]
	[MarshalAs(UnmanagedType.U1)]
	public bool TimerTicking;

	[FieldOffset(28)]
	public float SpawnTimer;

	[FieldOffset(32)]
	public float TimeBetweenSpawnAttemptsOverride;

	[FieldOffset(36)]
	public float TimeBetweenSpawnAttemptsMultiplierOverride;
}
