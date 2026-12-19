using System;
using System.Reflection;

namespace SixStar;

internal static class StartupChecks
{
	internal static bool Validate(object offsets, object functions, object pointers,
		MethodInfo handle, MethodInfo model, Action<string> error)
	{
		bool valid = true;
		void Require(bool ok, string name)
		{
			if (ok) return;
			valid = false;
			error(name);
		}

		foreach (var field in offsets.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
			Require(field.GetValue(offsets) is int value && value != 0, field.Name);
		foreach (var field in functions.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
			Require(field.GetValue(functions) is Delegate, field.Name);
		foreach (var field in pointers.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
			Require(field.GetValue(pointers) is IntPtr value && value != IntPtr.Zero, field.Name);
		Require(handle?.ReturnType == typeof(int), "GetEntityHandleFromAddress");
		Require(model?.ReturnType == typeof(IntPtr), "FindCModelInfo");
		return valid;
	}
}
