using GTA.Native;

public static class Native
{
	public static T Call<T>(Hash hash, params InputArgument[] inputargs)
	{
		if (Log.Debug)
		{
			string s = "";
			foreach (InputArgument ia in inputargs)
			{
				s += ((ia == null) ? "NULL, " : (ia?.ToString() + ", "));
			}
			Log.Write(print: false, "Native Caller: " + hash.ToString() + "(" + s + ")");
		}
		return Function.Call<T>(hash, inputargs);
	}

	public static void Call(Hash hash, params InputArgument[] inputargs)
	{
		if (Log.Debug)
		{
			string s = "";
			foreach (InputArgument ia in inputargs)
			{
				s += ((ia == null) ? "NULL, " : (ia?.ToString() + ", "));
			}
			Log.Write(print: false, "Native Caller: " + hash.ToString() + "(" + s + ")");
		}
		Function.Call(hash, inputargs);
	}
}
