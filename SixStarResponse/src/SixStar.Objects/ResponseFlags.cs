using SixStar.Enums;

namespace SixStar.Objects;

public struct ResponseFlags(ResponseWeight weight, ResponseHeight height, ResponseSpeed speed)
{
	public ResponseWeight Weight = weight;

	public ResponseHeight Height = height;

	public ResponseSpeed Speed = speed;

	public static ResponseFlags Default => Min;

	public static ResponseFlags Min => new ResponseFlags(ResponseWeight.Regular, ResponseHeight.Regular, ResponseSpeed.Regular);

	public static ResponseFlags Max => new ResponseFlags(ResponseWeight.Max, ResponseHeight.Regular, ResponseSpeed.Regular);

	private void Increment()
	{
		Speed++;
		if (Speed >= ResponseSpeed.Max)
		{
			Speed = ResponseSpeed.Regular;
			Height++;
		}
		if (Height >= ResponseHeight.Max)
		{
			Height = ResponseHeight.Regular;
			Weight++;
		}
	}

	private void Decrement()
	{
		Speed--;
		if (Speed < ResponseSpeed.Regular)
		{
			Speed = ResponseSpeed.Plane;
			Height--;
		}
		if (Height < ResponseHeight.Regular)
		{
			Height = ResponseHeight.High;
			Weight--;
		}
	}

	public override int GetHashCode()
	{
		return Weight.GetHashCode() ^ Height.GetHashCode() ^ Speed.GetHashCode();
	}

	public override bool Equals(object obj)
	{
		if (obj is ResponseFlags p)
		{
			if (Weight == p.Weight && Height == p.Height)
			{
				return Speed == p.Speed;
			}
			return false;
		}
		return false;
	}

	public override string ToString()
	{
		return $"(Weight: {Weight}, Height: {Height}, Speed: {Speed})";
	}

	public static explicit operator int(ResponseFlags p)
	{
		int weight = (int)p.Weight;
		int height = (int)p.Height;
		ResponseSpeed speed = p.Speed;
		int maxspeed = 5;
		int maxheight = 5;
		return (int)(speed + height * maxspeed + weight * maxspeed * maxheight);
	}

	public static implicit operator (ResponseWeight, ResponseHeight, ResponseSpeed)(ResponseFlags p)
	{
		return (p.Weight, p.Height, p.Speed);
	}

	public static implicit operator ResponseFlags((ResponseWeight, ResponseHeight, ResponseSpeed) v)
	{
		return new ResponseFlags(v.Item1, v.Item2, v.Item3);
	}

	public static ResponseFlags operator ++(ResponseFlags operand)
	{
		operand.Increment();
		return operand;
	}

	public static ResponseFlags operator +(ResponseFlags left, int right)
	{
		for (int i = 0; i < right; i++)
		{
			left.Increment();
		}
		return left;
	}

	public static ResponseFlags operator --(ResponseFlags operand)
	{
		operand.Decrement();
		return operand;
	}

	public static ResponseFlags operator -(ResponseFlags left, int right)
	{
		for (int i = 0; i < right; i++)
		{
			left.Decrement();
		}
		return left;
	}

	public static bool operator !=(ResponseFlags left, ResponseFlags right)
	{
		return !left.Equals(right);
	}

	public static bool operator ==(ResponseFlags left, ResponseFlags right)
	{
		return left.Equals(right);
	}

	public static bool operator >(ResponseFlags left, ResponseFlags right)
	{
		return (int)left > (int)right;
	}

	public static bool operator <(ResponseFlags left, ResponseFlags right)
	{
		return (int)left < (int)right;
	}

	public static bool operator >=(ResponseFlags left, ResponseFlags right)
	{
		if (left.Equals(right))
		{
			return true;
		}
		return left > right;
	}

	public static bool operator <=(ResponseFlags left, ResponseFlags right)
	{
		if (left.Equals(right))
		{
			return true;
		}
		return left < right;
	}
}
