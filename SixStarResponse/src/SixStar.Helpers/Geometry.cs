using System;
using GTA.Math;

namespace SixStar.Helpers;

public static class Geometry
{
	public interface IArea
	{
		bool IsPointInArea(Vector2 vPoint);

		bool IsPointInArea(Vector3 vPoint);
	}

	public class BoxArea : IArea
	{
		public Vector3 Start;

		public Vector3 End;

		public bool IsPointInArea(Vector2 vPoint)
		{
			if (vPoint.X >= Start.X && vPoint.Y >= Start.Y)
			{
				if (vPoint.X <= End.X)
				{
					return vPoint.Y <= End.Y;
				}
				return false;
			}
			return false;
		}

		public bool IsPointInArea(Vector3 vPoint)
		{
			if (IsPointInArea((Vector2)vPoint))
			{
				if (vPoint.Z >= Start.Z)
				{
					return vPoint.Z <= End.Z;
				}
				return false;
			}
			return false;
		}
	}

	public class AngledArea : IArea
	{
		public Vector3 Start;

		public Vector3 End;

		public float Width;

		public bool IsPointInArea(Vector2 vPoint)
		{
			float fRadiansBetweenPoints1and4 = Vector2.Angle(Start, End) + PI / 2f;
			fRadiansBetweenPoints1and4.Normalize(PI * 2f);
			Vector2 vBottomLeft = new Vector2(Width * 0.5f * fRadiansBetweenPoints1and4.Sin() + Start.X, Width * 0.5f * (0f - fRadiansBetweenPoints1and4.Cos()) + Start.Y);
			Vector2 vTopLeft = new Vector2(Start.X, Start.Y);
			Vector2 vec1To2 = new Vector2(End.X, End.Y) - vTopLeft;
			Vector2 vec1To4 = vTopLeft - vBottomLeft;
			float fDistanceFrom1To2 = vec1To2.Length();
			float fDistanceFrom1To4Test = vec1To4.Length();
			vec1To2.Normalize();
			vec1To4.Normalize();
			Vector2 vec1ToPed = new Vector2(vPoint.X - vTopLeft.X, vPoint.Y - vTopLeft.Y);
			float fTestDistance = Vector2.Dot(vec1ToPed, vec1To2);
			if (fTestDistance >= 0f && fTestDistance <= fDistanceFrom1To2)
			{
				return Math.Abs(Vector2.Dot(vec1ToPed, vec1To4)) <= fDistanceFrom1To4Test;
			}
			return false;
		}

		public bool IsPointInArea(Vector3 vPoint)
		{
			if (IsPointInArea((Vector2)vPoint))
			{
				if (vPoint.Z >= Start.Z)
				{
					return vPoint.Z <= End.Z;
				}
				return false;
			}
			return false;
		}
	}

	public static float PI => (float)Math.PI;

	public static float Cos(this float value)
	{
		return (float)Math.Cos(value);
	}

	public static float Sin(this float value)
	{
		return (float)Math.Sin(value);
	}

	public static float Tan(this float value)
	{
		return (float)Math.Tan(value);
	}

	public static float ACos(this float value)
	{
		return (float)Math.Acos(value);
	}

	public static float ASin(this float value)
	{
		return (float)Math.Asin(value);
	}

	public static float ATan(this float value)
	{
		return (float)Math.Atan(value);
	}

	public static float ATan2(this float value, float value2)
	{
		return (float)Math.Atan2(value, value2);
	}

	public static float Floor(this float value)
	{
		return (float)Math.Floor(value);
	}

	public static int Round(this float value)
	{
		return (int)Math.Round(value);
	}

	public static float ToDeg(this float value)
	{
		return value * (180f / PI);
	}

	public static float ToRad(this float value)
	{
		return value * (PI / 180f);
	}

	public static float Normalize(this float value, float width = 360f)
	{
		return value - (value / width).Floor() * width;
	}

	public static float GetAngleBetweenTwoPoints(Vector2 source, Vector2 target)
	{
		return (target - source).Normalized.ToHeading();
	}

	public static bool IsAnglePointLookingAtPoint(Vector3 position, Vector3 target, float direction, float angle)
	{
		return Math.Abs(GetAngleBetweenTwoPoints(position, target).Normalize() - direction.Normalize()) < angle;
	}

	public static Vector3 RandomPointInsideCircle(Vector3 center, float radius)
	{
		if (radius <= 0f)
		{
			return center;
		}
		double r = (double)radius * Math.Sqrt(RandomNumber.GetDouble());
		double theta = RandomNumber.GetDouble() * 2.0 * Math.PI;
		return new Vector3(center.X + (float)(r * Math.Cos(theta)), center.Y + (float)(r * Math.Sin(theta)), center.Z);
	}

	public static Matrix MatrixFromDirection(Vector3 position, Vector3 forward)
	{
		forward = forward.Normalized;
		Vector3 side = Vector3.Cross(forward, Vector3.RelativeTop).Normalized;
		Vector3 up = Vector3.Cross(side, forward);
		return new Matrix(new float[16]
		{
			side.X, forward.X, up.X, position.X, side.Y, forward.Y, up.Y, position.Y, side.Z, forward.Z,
			up.Z, position.Z, 0f, 0f, 0f, 0f
		});
	}

	public static Vector3 EulerFromDirection(Vector3 forward)
	{
		forward = forward.Normalized;
		Vector3 side = Vector3.Cross(forward, Vector3.RelativeTop).Normalized;
		Vector3 up = Vector3.Cross(side, forward);
		return new Vector3
		{
			X = forward.Z.ASin().ToDeg(),
			Y = (0f - side.Z).ATan2(up.Z).ToDeg(),
			Z = (0f - forward.X).ATan2(forward.Y).ToDeg()
		};
	}

	public static Vector3 RotateX(this Vector3 vector, float angle)
	{
		return new Vector3
		{
			X = vector.X,
			Y = vector.Y * angle.Cos() - vector.Z * angle.Sin(),
			Z = vector.Y * angle.Sin() + vector.Z * angle.Cos()
		};
	}

	public static Vector3 RotateY(this Vector3 vector, float angle)
	{
		return new Vector3
		{
			X = vector.X * angle.Cos() - vector.Z * angle.Sin(),
			Y = vector.Y,
			Z = vector.X * angle.Sin() + vector.Z * angle.Cos()
		};
	}

	public static Vector3 RotateZ(this Vector3 vector, float angle)
	{
		return new Vector3
		{
			X = vector.X * angle.Cos() - vector.Y * angle.Sin(),
			Y = vector.X * angle.Sin() + vector.Y * angle.Cos(),
			Z = vector.Z
		};
	}

	public static Vector3 Transform(this Vector3 vector, Matrix matrix, bool matrix34 = false)
	{
		return new Vector3
		{
			X = vector.X * matrix.GetA(matrix34).X + vector.Y * matrix.GetB(matrix34).X + vector.Z * matrix.GetC(matrix34).X + matrix.GetD(matrix34).X,
			Y = vector.X * matrix.GetA(matrix34).Y + vector.Y * matrix.GetB(matrix34).Y + vector.Z * matrix.GetC(matrix34).Y + matrix.GetD(matrix34).Y,
			Z = vector.X * matrix.GetA(matrix34).Z + vector.Y * matrix.GetB(matrix34).Z + vector.Z * matrix.GetC(matrix34).Z + matrix.GetD(matrix34).Z
		};
	}

	public static void SetA(this ref Matrix matrix, Vector3 vector)
	{
		matrix[0, 0] = vector.X;
		matrix[1, 0] = vector.Y;
		matrix[2, 0] = vector.Z;
	}

	public static void SetB(this ref Matrix matrix, Vector3 vector)
	{
		matrix[0, 1] = vector.X;
		matrix[1, 1] = vector.Y;
		matrix[2, 1] = vector.Z;
	}

	public static void SetC(this ref Matrix matrix, Vector3 vector)
	{
		matrix[0, 2] = vector.X;
		matrix[1, 2] = vector.Y;
		matrix[2, 2] = vector.Z;
	}

	public static void SetD(this ref Matrix matrix, Vector3 vector)
	{
		matrix[0, 3] = vector.X;
		matrix[1, 3] = vector.Y;
		matrix[2, 3] = vector.Z;
	}

	public static Vector3 GetA(this Matrix matrix, bool matrix34 = false)
	{
		return new Vector3
		{
			X = matrix[matrix34 ? 0 : 0, matrix34 ? 0 : 0],
			Y = matrix[(!matrix34) ? 1 : 0, matrix34 ? 1 : 0],
			Z = matrix[(!matrix34) ? 2 : 0, matrix34 ? 2 : 0]
		};
	}

	public static Vector3 GetB(this Matrix matrix, bool matrix34 = false)
	{
		return new Vector3
		{
			X = matrix[matrix34 ? 1 : 0, (!matrix34) ? 1 : 0],
			Y = matrix[matrix34 ? 1 : 1, matrix34 ? 1 : 1],
			Z = matrix[matrix34 ? 1 : 2, (!matrix34) ? 1 : 2]
		};
	}

	public static Vector3 GetC(this Matrix matrix, bool matrix34 = false)
	{
		return new Vector3
		{
			X = matrix[matrix34 ? 2 : 0, (!matrix34) ? 2 : 0],
			Y = matrix[(!matrix34) ? 1 : 2, matrix34 ? 1 : 2],
			Z = matrix[matrix34 ? 2 : 2, matrix34 ? 2 : 2]
		};
	}

	public static Vector3 GetD(this Matrix matrix, bool matrix34 = false)
	{
		return new Vector3
		{
			X = matrix[matrix34 ? 3 : 0, (!matrix34) ? 3 : 0],
			Y = matrix[(!matrix34) ? 1 : 3, matrix34 ? 1 : 3],
			Z = matrix[matrix34 ? 3 : 2, matrix34 ? 2 : 3]
		};
	}

	public static Vector3 GetEulerRotation(this Matrix matrix)
	{
		return new Vector3
		{
			X = matrix[2, 1].ASin().ToDeg(),
			Y = (0f - matrix[2, 0]).ATan2(matrix[2, 2]).ToDeg(),
			Z = (0f - matrix[0, 1]).ATan2(matrix[1, 1]).ToDeg()
		};
	}
}
