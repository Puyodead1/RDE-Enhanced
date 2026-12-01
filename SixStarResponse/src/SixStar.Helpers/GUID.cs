namespace SixStar.Helpers;

public struct GUID
{
	private static long Counter;

	public long ID { get; private set; }

	private GUID(long counter)
	{
		ID = counter;
	}

	public static GUID Create()
	{
		return new GUID(++Counter);
	}

	public static bool operator ==(GUID left, GUID right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(GUID left, GUID right)
	{
		return !left.Equals(right);
	}

	public override bool Equals(object obj)
	{
		if (obj is GUID guid)
		{
			return ID == guid.ID;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return ID.GetHashCode();
	}

	public override string ToString()
	{
		return ID.ToString("D6");
	}
}
