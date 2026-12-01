using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using GTA;
using GTA.UI;

namespace SixStar;

public static class Log
{
	public enum Level
	{
		VERBOSE = -2,
		DEBUG,
		INFO,
		WARN,
		ERROR,
		SPECIAL
	}

	private const string FileName = "SixStarResponse.log";

	private static List<(object, object)> Buffer;

	private static StreamWriter Writer;

	static Log()
	{
		Initialize();
	}

	private static void Initialize()
	{
		Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
		Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
	}

	public static void SendToBuffer(object header, object text)
	{
		Buffer = Buffer ?? new List<(object, object)>();
		Buffer.Add((header, text));
	}

	public static void WriteBuffer(Level level)
	{
		foreach (var msg in Buffer)
		{
			Write(level, msg.Item1, msg.Item2);
		}
		Buffer.Clear();
		Buffer = null;
	}

	public static void Write(object header, object text)
	{
		Write(print: false, Level.INFO, header, text);
	}

	public static void Write(Level level, object header, object text)
	{
		Write(print: false, level, header, text);
	}

	public static void Write(bool print, Level level, object header, object text)
	{
		Write(print, level, FormatObject(header), FormatObject(text));
	}

	public static void Write(bool print, Level level, object header, string format, params object[] args)
	{
		string text = ((args.Length == 0) ? format : string.Format(format, args));
		Write(print, level, FormatObject(header), text);
	}

	public static void Write(bool print, Level level, string header, string text)
	{
		if (ShouldWriteLog(level))
		{
			WriteLog(level, header, text);
		}
		if (print && ShouldDisplayNotification(level))
		{
			DisplayNotification(level, header.ToString() + "~n~" + text.ToString());
		}
	}

	public static void DeleteLog()
	{
		if (!File.Exists("SixStarResponse.log"))
		{
			return;
		}
		Writer?.Close();
		Writer = null;
		try
		{
			File.WriteAllText("SixStarResponse.log", string.Empty);
		}
		catch
		{
		}
	}

	private static string FormatObject(object printable)
	{
		string text = printable.ToString();
		if (printable is Entity { Handle: var handle })
		{
			text = handle.ToString();
		}
		if (printable is IntPtr pointer)
		{
			text = pointer.ToString("X");
		}
		return text;
	}

	private static bool ShouldDisplayNotification(Level level)
	{
		if (!SixStarResponse.Settings.Debug && !SixStarResponse.Settings.DebugUI)
		{
			return false;
		}
		if (level < SixStarResponse.Settings.LogDisplayLevel)
		{
			return false;
		}
		return true;
	}

	private static bool ShouldWriteLog(Level level)
	{
		if (!SixStarResponse.Settings.Debug)
		{
			return false;
		}
		if (level < SixStarResponse.Settings.LogPrintLevel)
		{
			return false;
		}
		return true;
	}

	private static string GetLogColor(Level level)
	{
		return level switch
		{
			Level.SPECIAL => "~w~", 
			Level.ERROR => "~r~", 
			Level.WARN => "~y~", 
			Level.INFO => "~b~", 
			Level.DEBUG => "~p~", 
			Level.VERBOSE => "~g~", 
			_ => "~w~", 
		};
	}

	private static void DisplayNotification(Level level, string text)
	{
		text = text.Trim();
		text = text.Replace("\r", "").Replace("\t", " ").Replace("\n", "~n~");
		Notification.PostTicker($"{GetLogColor(level)}{level}~w~: {text}", isImportant: false);
	}

	private static StreamWriter CreateStreamWriter()
	{
		return new StreamWriter("SixStarResponse.log", append: true)
		{
			AutoFlush = true
		};
	}

	private static void WriteLog(Level level, string header, string text)
	{
		Writer = Writer ?? CreateStreamWriter();
		if (string.IsNullOrWhiteSpace(text))
		{
			Writer.WriteLine();
			return;
		}
		string msg = (SixStarResponse.Settings.DebugTimeStamps ? $"[{DateTime.UtcNow}] [{level}] - <{header}>: {text}" : $"[{level}] <{header}>: {text}");
		Writer.WriteLine(msg);
	}
}
