using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace SixStar;

public readonly struct IniFile(string path)
{
	public readonly string Path = path;

	private readonly bool IsValid = File.Exists(path);

	[DllImport("kernel32")]
	private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal, int size, string filePath);

	[DllImport("kernel32")]
	private static extern long WritePrivateProfileString(string section, string key, string val, string filePath);

	public void Write(string section, string key, object value)
	{
		if (IsValid)
		{
			WritePrivateProfileString(section, key, value.ToString(), Path);
		}
	}

	public T Read<T>(string section, string key, T @default = default(T))
	{
		if (!IsValid)
		{
			return @default;
		}
		return (T)Parse(GetString(Path, section, key), @default);
	}

	public T[] ReadArray<T>(string section, string key, char delimiter, T @default = default(T))
	{
		if (!IsValid)
		{
			return null;
		}
		return (from @string in GetString(Path, section, key).Split(delimiter)
			select (T)Parse(@string, @default)).ToArray();
	}

	private static string GetString(string path, string section, string key)
	{
		StringBuilder temp = new StringBuilder(255);
		GetPrivateProfileString(section, key, "", temp, temp.Capacity, path);
		string text = temp.ToString();
		if (text == null)
		{
			return null;
		}
		return text.Split('#')[0].Trim();
	}

	private static object Parse<T>(string @string, T @default)
	{
		if (string.IsNullOrEmpty(@string))
		{
			return @default;
		}
		if (@default is string)
		{
			return @string;
		}
		if (@default is bool && int.TryParse(@string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result > 0;
		}
		if (@default is Enum)
		{
			try
			{
				return Enum.Parse(typeof(T), @string, ignoreCase: true);
			}
			catch
			{
			}
			return @default;
		}
		// The shipped INI uses a period for decimals and contains no digit grouping.
		if (@default is float)
		{
			return float.TryParse(@string, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
				&& !float.IsNaN(value) && !float.IsInfinity(value) ? (object)value : @default;
		}
		try
		{
			return Convert.ChangeType(@string, typeof(T), CultureInfo.InvariantCulture);
		}
		catch
		{
		}
		return @default;
	}
}
