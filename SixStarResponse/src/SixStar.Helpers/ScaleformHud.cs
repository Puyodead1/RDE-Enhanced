using System;
using GTA.Native;

namespace SixStar.Helpers;

public class ScaleformHud
{
	private readonly int ComponentId;

	public ScaleformHud(int componentId)
	{
		ComponentId = componentId;
	}

	public void Request()
	{
		Native.Call(Hash.REQUEST_SCALEFORM_SCRIPT_HUD_MOVIE, ComponentId);
	}

	public bool HasLoaded()
	{
		return Native.Call<bool>(Hash.HAS_SCALEFORM_SCRIPT_HUD_MOVIE_LOADED, new InputArgument[1] { ComponentId });
	}

	private bool BeginMethod(string name)
	{
		return Native.Call<bool>(Hash.BEGIN_SCALEFORM_SCRIPT_HUD_MOVIE_METHOD, new InputArgument[2] { ComponentId, name });
	}

	private bool BeginMethodAndPushParams(string name, object[] arguments)
	{
		if (!BeginMethod(name))
		{
			return false;
		}
		for (int i = 0; i < arguments.Length; i++)
		{
			PushMethodParameter(arguments[i]);
		}
		return true;
	}

	public void CallProcedure(string name, params object[] arguments)
	{
		if (!BeginMethodAndPushParams(name, arguments))
		{
			Log.Write(print: true, Log.Level.WARN, "ScaleformGFX", $"Unable to call method {name} for component id: {ComponentId}");
		}
		else
		{
			Native.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
	}

	public ScaleformReturnHandle CallFunction(string name, params object[] arguments)
	{
		if (!BeginMethodAndPushParams(name, arguments))
		{
			Log.Write(print: true, Log.Level.WARN, "ScaleformGFX", $"Unable to call method {name} for component id: {ComponentId}");
			return default(ScaleformReturnHandle);
		}
		return new ScaleformReturnHandle(Native.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE, Array.Empty<InputArgument>()));
	}

	private static void PushMethodParameter(object argument)
	{
		if (argument is int i)
		{
			Native.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, i);
		}
		else if (argument is string s)
		{
			Native.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Native.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, s);
			Native.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		}
		else if (argument is char c)
		{
			Native.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Native.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, c);
			Native.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		}
		else if (argument is float f)
		{
			Native.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, f);
		}
		else if (argument is double d)
		{
			Native.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, (float)d);
		}
		else
		{
			if (!(argument is bool b))
			{
				throw new ArgumentException("Unknown argument type " + argument.GetType().Name + " passed.", "arguments");
			}
			Native.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, b);
		}
	}
}
