using System.Collections.Generic;
using GTA;
using SixStar.Enums;

namespace SixStar.Objects;

public struct PedSpawnInfo(string tag)
{
	public struct ArmorPedComponent
	{
		public PedComponentType Component;

		public int Drawable;

		public int Armor;
	}

	public struct RandomPedComponent
	{
		public List<KeyValuePair<PedComponentType, PedComponentInfo>> RandomComponents;
	}

	public struct RestrictPedComponent
	{
		public Dictionary<PedComponentType, PedComponentInfo> RestrictedComponents;

		public List<KeyValuePair<PedComponentType, PedComponentInfo>> ReplaceWithComponents;
	}

	public struct WeatherPedComponent
	{
		public KeyValuePair<PedComponentType, PedComponentInfo> WeatherComponent;
	}

	public struct WeatherPedProp
	{
		public KeyValuePair<PedPropAnchorPoint, PedPropInfo> WeatherProp;
	}

	public struct RandomPedProp
	{
		public List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>> RandomProps;
	}

	public struct RestrictPedProp
	{
		public Dictionary<PedPropAnchorPoint, PedPropInfo> RestrictedProps;

		public List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>> ReplaceWithProps;
	}

	public readonly string Tag = tag;

	public readonly Model Model = tag;

	public readonly string ModelName = tag;

	public BlipInfo? BlipInfo = null;

	public int Health = 100;

	public int Armor = 0;

	public List<ArmorPedComponent> ArmorIfComponent = null;

	public bool K9 = false;

	public bool Juggernaut = false;

	public JuggernautType JuggernautType = JuggernautType.Heavy;

	public LoadoutInfo Loadout = LoadoutInfo.Unarmed;

	public Dictionary<PedComponentType, PedComponentInfo> PedComponents = new Dictionary<PedComponentType, PedComponentInfo>();

	public List<RandomPedComponent> RandomPedComponents = new List<RandomPedComponent>();

	public List<RestrictPedComponent> RestrictPedComponents = new List<RestrictPedComponent>();

	public List<WeatherPedComponent> WeatherPedComponents = new List<WeatherPedComponent>();

	public bool GenericRandomProps = false;

	public Dictionary<PedPropAnchorPoint, PedPropInfo> PedProps = new Dictionary<PedPropAnchorPoint, PedPropInfo>();

	public List<RandomPedProp> RandomPedProps = new List<RandomPedProp>();

	public List<RestrictPedProp> RestrictPedProps = new List<RestrictPedProp>();

	public List<WeatherPedProp> WeatherPedProps = new List<WeatherPedProp>();

	public PedSpawnInfo(string tag, string model)
		: this(tag)
	{
		Model = model ?? tag;
		ModelName = model ?? tag;
	}

	public PedSpawnInfo(string tag, Model model)
		: this(tag)
	{
		Model = model;
		ModelName = model.Hash.ToString();
	}

	public override bool Equals(object obj)
	{
		if (obj is PedSpawnInfo pinfo)
		{
			return pinfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
