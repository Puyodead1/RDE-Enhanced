namespace System;

public class RandomNumber
{
	private static readonly Random R = new Random();

	private static readonly object syncLock = new object();

	public static int Get()
	{
		return R.Next();
	}

	public static int Get(int min, int max)
	{
		if (max - min <= 1)
		{
			return min;
		}
		try
		{
			int value;
			lock (syncLock)
			{
				value = R.Next(min, max);
			}
			if (value < min)
			{
				return min;
			}
			if (value > max)
			{
				return max;
			}
			return value;
		}
		catch
		{
			return 0;
		}
	}

	public static int Get(int max)
	{
		return Get(0, max);
	}

	public static float Get(float min, float max)
	{
		return Get((int)min, (int)max);
	}

	public static bool GetBool()
	{
		return GetDouble() >= 0.5;
	}

	public static float GetFloat(double min, double max)
	{
		lock (syncLock)
		{
			return (float)(R.NextDouble() * (max - min) + min);
		}
	}

	public static double GetDouble()
	{
		lock (syncLock)
		{
			return R.NextDouble();
		}
	}
}
