using System.Runtime.InteropServices;

namespace SixStar.Objects.Unsafe;

[StructLayout(LayoutKind.Sequential, Size = 88)]
internal struct SearchLightInfo
{
	public float Length;

	public float Offset;

	public byte ColorB;

	public byte ColorG;

	public byte ColorR;

	public byte ColorA;

	public float FalloffScale;

	public float FalloffExp;

	public float InnerAngle;

	public float OuterAngle;

	public float GlobalIntensity;

	public float LightIntensityScale;

	public float VolumeIntensityScale;

	public float VolumeSizeScale;

	public byte OuterVolumeColorA;

	public byte OuterVolumeColorB;

	public byte OuterVolumeColorG;

	public byte OuterVolumeColorR;

	public float OuterVolumeIntensity;

	public float OuterVolumeFallOffExponent;

	[MarshalAs(UnmanagedType.U1)]
	public bool Enable;

	[MarshalAs(UnmanagedType.U1)]
	public bool Specular;

	[MarshalAs(UnmanagedType.U1)]
	public bool Shadow;

	[MarshalAs(UnmanagedType.U1)]
	public bool Volume;

	public float LightFadeDist;

	public float CoronaIntensity;

	public float CoronaIntensityFar;

	public float CoronaOffset;

	public float CoronaSize;

	public float CoronaSizeFar;

	public float CoronaZBias;
}
