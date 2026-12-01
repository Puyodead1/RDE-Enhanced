using GTA.Math;

namespace GTA;

internal static class CWorldLimits
{
	public const float X_Min = -16000f;

	public const float X_Max = 16000f;

	public const float Y_Min = -16000f;

	public const float Y_Max = 16000f;

	public const float Z_Min = -1700f;

	public const float Z_Max = 2700f;

	public const float X_Rep_Min = -8192f;

	public const float X_Rep_Max = 8192f;

	public const float Y_Rep_Min = -8192f;

	public const float Y_Rep_Max = 8192f;

	public const float Z_Valid_Min = -200f;

	public static readonly Vector3 BottomLeft = new Vector3(-16000f, -16000f, -1700f);

	public static readonly Vector3 TopRight = new Vector3(16000f, 16000f, 2700f);

	public static bool IsWithinWorldLimits(this Vector3 position)
	{
		if (position.X > -16000f && position.X < 16000f && position.Y > -16000f && position.Y < 16000f && position.Z > -1700f)
		{
			return position.Z < 2700f;
		}
		return false;
	}

	public static bool IsWithinWorldRepresentationLimits(this Vector3 position)
	{
		if (position.X > -8192f && position.X < 8192f && position.Y > -8192f && position.Y < 8192f && position.Z > -1700f)
		{
			return position.Z < 2700f;
		}
		return false;
	}
}
