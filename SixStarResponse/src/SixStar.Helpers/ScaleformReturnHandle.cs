using GTA.Native;

namespace SixStar.Helpers;

public readonly struct ScaleformReturnHandle(int handle)
{
	public readonly int Handle = handle;

	public bool IsInvalid => Handle == 0;

	public bool IsReturnValueReady()
	{
		return Native.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, new InputArgument[1] { Handle });
	}

	public int GetReturnValueInt()
	{
		return Native.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, new InputArgument[1] { Handle });
	}

	public bool GetReturnValueBool()
	{
		return Native.Call<bool>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_BOOL, new InputArgument[1] { Handle });
	}

	public string GetReturnValueString()
	{
		return Native.Call<string>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_STRING, new InputArgument[1] { Handle });
	}
}
