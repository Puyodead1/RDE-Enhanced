using GTA;
using GTA.Math;
using GTA.Native;

public static class ExtensionMethods
{
	public static string GetZone(this Vector3 location)
	{
		return Native.Call<string>(Hash.GET_NAME_OF_ZONE, new InputArgument[3] { location.X, location.Y, location.Z });
	}

	public static string GetMapArea(this Vector3 location)
	{
		return Native.Call<uint>(Hash.GET_HASH_OF_MAP_AREA_AT_COORDS, new InputArgument[3] { location.X, location.Y, location.Z }) switch
		{
			4005646697u => "City", 
			2072609373u => "Countryside", 
			_ => "None", 
		};
	}

	public static void SetPedComponentVariation(this Ped p, int componentId, int drawableId)
	{
		Native.Call(Hash.SET_PED_COMPONENT_VARIATION, p, componentId, drawableId, 0, 2);
	}

	public static void SetPedComponentVariation(this Ped p, int componentId, int drawableId, int textureId)
	{
		Native.Call(Hash.SET_PED_COMPONENT_VARIATION, p, componentId, drawableId, textureId, 2);
	}

	public static void SetPedComponentVariation(this Ped p, int componentId, int drawableId, int textureId, int palleteId)
	{
		Native.Call(Hash.SET_PED_COMPONENT_VARIATION, p, componentId, drawableId, textureId, palleteId);
	}

	public static void SetPedPropVariation(this Ped p, int componentId, int drawableId)
	{
		if (componentId >= 0 && drawableId < 0)
		{
			p.ClearPedProp(componentId);
			return;
		}
		Native.Call(Hash.SET_PED_PROP_INDEX, p, componentId, drawableId, 0, true);
	}

	public static void SetPedPropVariation(this Ped p, int componentId, int drawableId, int textureId)
	{
		if (componentId >= 0 && drawableId < 0)
		{
			p.ClearPedProp(componentId);
			return;
		}
		Native.Call(Hash.SET_PED_PROP_INDEX, p, componentId, drawableId, textureId, true);
	}

	public static void ClearPedProp(this Ped p, int anchorId)
	{
		Native.Call(Hash.CLEAR_PED_PROP, p, anchorId);
	}

	public static void ClearAllPedProps(this Ped p)
	{
		Native.Call(Hash.CLEAR_ALL_PED_PROPS, p);
	}

	public static void SetRandomPedProps(this Ped p)
	{
		Native.Call(Hash.SET_PED_RANDOM_PROPS, p);
	}

	public static int GetPedDrawableVariation(this Ped p, int componentId)
	{
		if (componentId < 0)
		{
			return -1;
		}
		return Native.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, new InputArgument[2] { p, componentId });
	}
}
