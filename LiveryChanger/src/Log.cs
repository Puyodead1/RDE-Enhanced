using GTA.UI;

public class Log
{
	public static bool Debug;

	private static void PrintText(string text, int time)
	{
		if (Debug)
		{
			Notification.PostTicker(text, false, true);
			Screen.ShowSubtitle(text, time);
		}
	}

	public static void Write(bool print, object message)
	{
		if (Debug && print)
		{
			PrintText(message.ToString(), 1);
		}
	}
}
