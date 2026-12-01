using System;

namespace GTA;

public static class Time
{
	public static int Current => Game.GameTime;

	public static int Step => (int)(Game.LastFrameTime * 1000f);

	public static int FutureTimespan(TimeSpan length)
	{
		return Current + (int)length.TotalMilliseconds;
	}

	public static int Future(int minutes, int seconds, int milliseconds)
	{
		return FutureFromMilliseconds(1000 * (minutes * 60 + seconds) + milliseconds);
	}

	public static int FutureFromSeconds(int seconds)
	{
		return FutureFromMilliseconds(1000 * seconds);
	}

	public static int FutureFromMinutes(int minutes)
	{
		return FutureFromMilliseconds(minutes * 60000);
	}

	public static int FutureFromMilliseconds(int milliseconds)
	{
		return Current + milliseconds;
	}
}
