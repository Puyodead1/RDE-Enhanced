using GTA.Math;

namespace SixStar;

public struct SpeedZone(Vector3 position, float radius, float speed, bool affectMissionPeds = false)
{
	public readonly int Node = Native.AddSpeedZone(position, radius, speed, affectMissionPeds);

	public Vector3 Position = position;

	public float Radius = radius;

	public float Speed = speed;

	public void Remove()
	{
		Native.RemoveSpeedZone(Node);
	}

	public static bool operator ==(SpeedZone left, SpeedZone right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(SpeedZone left, SpeedZone right)
	{
		return !left.Equals(right);
	}

	public override bool Equals(object obj)
	{
		if (obj is SpeedZone zone)
		{
			return Node == zone.Node;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Node.GetHashCode();
	}
}
