using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;

namespace SixStar.Objects;

public struct VehicleSpawnInfo(string tag)
{
	public enum LiveryMode
	{
		NeverRandomize,
		RandomizeIfNoModkit,
		AlwaysRandomize
	}

	public struct ColorSet
	{
		public int PrimaryColor;

		public int SecondaryColor;

		public int PearlescentColor;

		public int RimColor;

		public int TrimColor;
	}

	public struct CustomColorSet
	{
		public Color PrimaryColor;

		public Color SecondaryColor;
	}

	public struct ModkitColorSet
	{
		public int PrimaryColor;

		public int PrimaryPaintType;

		public int PrimaryPearlescentColor;

		public int SecondaryColor;

		public int SecondaryPaintType;
	}

	public readonly string Tag = tag;

	public readonly Model Model = tag;

	public readonly string Name = tag;

	public int MaxPassengers = 0;

	public HashSet<Model> PedModels = new HashSet<Model>();

	public Dictionary<VehicleSeat, WeightedList<PedSpawnInfo>> Peds = new Dictionary<VehicleSeat, WeightedList<PedSpawnInfo>>();

	public BlipInfo? BlipInfo = null;

	public BlipInfo? GunnerBlipInfo = null;

	public int GunnerAccuracy = 12;

	public int GunnerShootRate = 50;

	public List<VehicleSeat> GunnerSeats = new List<VehicleSeat>();

	public FiringPattern GunnerFiringPattern = FiringPattern.BurstFire;

	public int ParatrooperAmount = 6;

	public int ParachuteTintIndex = 6;

	public WeightedList<PedSpawnInfo> ParatrooperPeds = new WeightedList<PedSpawnInfo>();

	public bool RandomColorVariation = true;

	public LiveryMode RandomLivery = LiveryMode.RandomizeIfNoModkit;

	public List<int> ColorVariations = new List<int>();

	public List<ColorSet> VehicleColorSets = new List<ColorSet>();

	public List<CustomColorSet> CustomColorSets = new List<CustomColorSet>();

	public List<ModkitColorSet> ModkitColorSets = new List<ModkitColorSet>();

	public List<KeyValuePair<int, bool>> Extras = new List<KeyValuePair<int, bool>>();

	public List<KeyValuePair<int, int>> Modkits = new List<KeyValuePair<int, int>>();

	public List<KeyValuePair<int, int>> Liveries = new List<KeyValuePair<int, int>>();

	public string ForceSirenHash = string.Empty;

	public int? LicensePlateIndex = null;

	public bool BulletProofTires = false;

	public CrClipDictionary? K9Animation = null;

	public bool VMS = false;

	public bool ModifyPopCycle = false;

	public float DespawnDistance = 300f;

	public Dictionary<VehicleSeat, PedSpawnInfo> GeneratePassengerSpawns(bool bPrioritizeAlreadyLoadedModels = false)
	{
		Dictionary<VehicleSeat, PedSpawnInfo> dict = new Dictionary<VehicleSeat, PedSpawnInfo>(MaxPassengers);
		if (Peds != null)
		{
			foreach (KeyValuePair<VehicleSeat, WeightedList<PedSpawnInfo>> rPassengerInfo in Peds)
			{
				dict.Add(value: (!bPrioritizeAlreadyLoadedModels || !rPassengerInfo.Value.Any((PedSpawnInfo pInfo) => pInfo.Model.IsLoaded)) ? rPassengerInfo.Value.RandomElement() : rPassengerInfo.Value.Where((PedSpawnInfo pInfo) => pInfo.Model.IsLoaded).RandomElement(), key: rPassengerInfo.Key);
			}
		}
		return dict;
	}

	public VehicleSpawnInfo(string tag, string model)
		: this(tag)
	{
		Model = model ?? tag;
		Name = model ?? tag;
	}

	public VehicleSpawnInfo(string tag, Model model)
		: this(tag)
	{
		Model = model;
		Name = Vehicle.GetModelDisplayName(model);
	}

	public override bool Equals(object obj)
	{
		if (obj is VehicleSpawnInfo vinfo)
		{
			return vinfo.Tag == Tag;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Tag.GetHashCode();
	}
}
