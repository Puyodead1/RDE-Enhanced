using System;
using System.Collections.Generic;
using SixStar.Enums;

namespace SixStar.Objects;

public struct RawLocationConfig
{
	public string Name;

	public string Parent;

	public Dictionary<string, string> Variables;

	public Dictionary<ResponseFlags, List<List<(string, string)>>> SpawnDict;

	public Dictionary<ResponseFlags, List<List<(string, string)>>> RoadblockDict;

	public Dictionary<ResponseFlags, List<List<(string, string)>>> SwatHeliDict;

	public Dictionary<ResponseFlags, List<List<(string, string)>>> CopHeliDict;

	public List<string> PoliceEmergency;

	public List<string> FireEmergency;

	public List<string> EmsEmergency;

	private bool Circular;

	private bool ImportedParent;

	private void ImportParent(Dictionary<string, RawLocationConfig> rawConfigs)
	{
		if (ImportedParent)
		{
			return;
		}
		if (Circular)
		{
			Log.Write(print: true, Log.Level.ERROR, "RawLocationConfig", "Location " + Name + " has circular dependencies");
			ImportedParent = true;
			Circular = false;
			return;
		}
		Circular = true;
		if (Parent == null)
		{
			ImportedParent = true;
			Circular = false;
			return;
		}
		if (!rawConfigs.TryGetValue(Parent, out var parent))
		{
			Log.Write(print: true, Log.Level.ERROR, "RawLocationConfig", "Location " + Name + " has nonexistent parent " + Parent);
			ImportedParent = true;
			Circular = false;
			return;
		}
		parent.ImportParent(rawConfigs);
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val in parent.SpawnDict)
		{
			SpawnDict.TryAdd(val.Key, val.Value);
		}
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val2 in parent.RoadblockDict)
		{
			RoadblockDict.TryAdd(val2.Key, val2.Value);
		}
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val3 in parent.SwatHeliDict)
		{
			SwatHeliDict.TryAdd(val3.Key, val3.Value);
		}
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val4 in parent.CopHeliDict)
		{
			CopHeliDict.TryAdd(val4.Key, val4.Value);
		}
		foreach (KeyValuePair<string, string> val5 in parent.Variables)
		{
			Variables.TryAdd(val5.Key, val5.Value);
		}
		if (PoliceEmergency.Count == 0)
		{
			PoliceEmergency = parent.PoliceEmergency;
		}
		if (EmsEmergency.Count == 0)
		{
			EmsEmergency = parent.EmsEmergency;
		}
		if (FireEmergency.Count == 0)
		{
			FireEmergency = parent.FireEmergency;
		}
		Circular = false;
		ImportedParent = true;
	}

	public LocationConfig Compile(Dictionary<string, RawLocationConfig> rawConfigs)
	{
		ImportParent(rawConfigs);
		LocationConfig config = new LocationConfig(Name);
		ResolveWantedResponse(config.WantedResponse);
		ResolveEmergencySet(PoliceEmergency, config.Emergency.PoliceEmergency);
		ResolveEmergencySet(FireEmergency, config.Emergency.FireEmergency);
		ResolveEmergencySet(EmsEmergency, config.Emergency.AmbulanceEmergency);
		return config;
	}

	private string ResolveVar(string tag)
	{
		if (tag[0] == '$')
		{
			if (!Variables.TryGetValue(tag.ToLowerInvariant(), out var newTag))
			{
				Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "Variable " + tag + " is not defined in configuration " + Name);
				return null;
			}
			return newTag;
		}
		return tag;
	}

	private void ResolveWantedResponse(Dictionary<ResponseFlags, SituationWantedResponse> output)
	{
		Dictionary<ResponseFlags, Dictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>>> spawnDict = new Dictionary<ResponseFlags, Dictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>>>();
		Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>> copHeliDict = new Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>>();
		Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>> swatHeliDict = new Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>>();
		Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>> roadblockDict = new Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>>();
		ResolveSpawnSet(SpawnDict, spawnDict);
		ResolveDispatchSet(CopHeliDict, copHeliDict);
		ResolveDispatchSet(SwatHeliDict, swatHeliDict);
		ResolveDispatchSet(RoadblockDict, roadblockDict);
		for (ResponseFlags type = ResponseFlags.Min; type < ResponseFlags.Max; ++type)
		{
			IDictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>> spawnTypeDict = GetSetFromResponseFlags(type, spawnDict);
			IDictionary<ResponseWanted, WeightedList<DispatchGroup>> copHeliTypeDict = GetSetFromResponseFlags(type, copHeliDict);
			IDictionary<ResponseWanted, WeightedList<DispatchGroup>> swatHeliTypeDict = GetSetFromResponseFlags(type, swatHeliDict);
			IDictionary<ResponseWanted, WeightedList<DispatchGroup>> roadblockTypeDict = GetSetFromResponseFlags(type, roadblockDict);
			SituationWantedResponse dict = SituationWantedResponse.Default;
			for (ResponseWanted wanted = ResponseWanted.WantedLevel_Clear; wanted < ResponseWanted.WantedLevel_Max; wanted++)
			{
				WantedResponse response = WantedResponse.Default;
				if (spawnTypeDict.TryGetValue(wanted, out var lvgList))
				{
					response.PoliceDispatch = lvgList;
				}
				if (copHeliTypeDict.TryGetValue(wanted, out var groupList))
				{
					response.PoliceHelicopter = groupList;
				}
				if (swatHeliTypeDict.TryGetValue(wanted, out groupList))
				{
					response.SwatHelicopter = groupList;
				}
				if (roadblockTypeDict.TryGetValue(wanted, out groupList))
				{
					response.PoliceRoadblock = groupList;
				}
				dict.Response.Add(wanted, response);
			}
			output.Add(type, dict);
		}
	}

	private void ResolveSpawnSet(Dictionary<ResponseFlags, List<List<(string, string)>>> input, Dictionary<ResponseFlags, Dictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>>> output)
	{
		if (input == null)
		{
			return;
		}
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val in input)
		{
			Dictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>> responseList = new Dictionary<ResponseWanted, Dictionary<string, LocationVehicleGroup>>();
			for (ResponseWanted wanted = ResponseWanted.WantedLevel_Clear; wanted < ResponseWanted.WantedLevel_Max; wanted++)
			{
				int index = (int)wanted;
				if (index >= val.Value.Count)
				{
					break;
				}
				List<(string, string)> list = val.Value[index];
				Dictionary<string, LocationVehicleGroup> dict = new Dictionary<string, LocationVehicleGroup>(list.Count);
				foreach (var (siStr, tagRaw) in list)
				{
					if (string.IsNullOrEmpty(siStr))
					{
						Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "Tag " + tagRaw + " is missing a SpawnInfo in config " + Name);
						continue;
					}
					if (!Storage.ResponseSpawnInfoDictionary.TryGetValue(siStr, out var rsi))
					{
						Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "SpawnInfo " + siStr + " does not exist!");
						continue;
					}
					VehicleGroupSpawnInfo vsi = rsi.SpawnInfo;
					string tag = ResolveVar(tagRaw);
					if (!string.IsNullOrEmpty(tag))
					{
						VehicleGroup group;
						if (dict.ContainsKey(tag))
						{
							dict[tag].SpawnInfo.MinQueue += vsi.MinQueue;
							dict[tag].SpawnInfo.MaxQueue += vsi.MaxQueue;
							dict[tag].SpawnInfo.MinSpawn = Math.Min(dict[tag].SpawnInfo.MinSpawn, vsi.MinSpawn);
							dict[tag].SpawnInfo.MaxSpawn = Math.Max(dict[tag].SpawnInfo.MaxSpawn, vsi.MaxSpawn);
							dict[tag].SpawnInfo.MinRespawn = Math.Min(dict[tag].SpawnInfo.MinRespawn, vsi.MinRespawn);
							dict[tag].SpawnInfo.MaxRespawn = Math.Max(dict[tag].SpawnInfo.MaxRespawn, vsi.MaxRespawn);
							dict[tag].SpawnInfo.MinDistance = Math.Min(dict[tag].SpawnInfo.MinDistance, vsi.MinDistance);
							dict[tag].SpawnInfo.MaxDistance = Math.Max(dict[tag].SpawnInfo.MaxDistance, vsi.MaxDistance);
						}
						else if (!Storage.VGroupDictionary.TryGetValue(tag, out group))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "VehicleGroup " + tag + " does not exist!");
						}
						else
						{
							dict.Add(tag, new LocationVehicleGroup(group, vsi));
						}
					}
				}
				responseList.Add(wanted, dict);
			}
			output.Add(val.Key, responseList);
		}
	}

	private void ResolveDispatchSet(Dictionary<ResponseFlags, List<List<(string, string)>>> input, Dictionary<ResponseFlags, Dictionary<ResponseWanted, WeightedList<DispatchGroup>>> output)
	{
		if (input == null)
		{
			return;
		}
		foreach (KeyValuePair<ResponseFlags, List<List<(string, string)>>> val in input)
		{
			Dictionary<ResponseWanted, WeightedList<DispatchGroup>> responseList = new Dictionary<ResponseWanted, WeightedList<DispatchGroup>>();
			for (ResponseWanted wanted = ResponseWanted.WantedLevel_Clear; wanted < ResponseWanted.WantedLevel_Max; wanted++)
			{
				int index = (int)wanted;
				if (index >= val.Value.Count)
				{
					break;
				}
				List<(string, string)> list = val.Value[index];
				WeightedList<DispatchGroup> list2 = new WeightedList<DispatchGroup>();
				foreach (var item in list)
				{
					string tag = ResolveVar(item.Item2);
					if (tag != null)
					{
						if (!Storage.DispatchGroupDictionary.TryGetValue(tag, out var dg))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "DispatchGroup " + tag + " does not exist!");
						}
						else
						{
							list2.Add(dg);
						}
					}
				}
				responseList.Add(wanted, list2);
			}
			output.Add(val.Key, responseList);
		}
	}

	private void ResolveEmergencySet(List<string> input, WeightedList<DispatchGroup> output)
	{
		if (input == null)
		{
			return;
		}
		foreach (string respEntry in input)
		{
			string tag = ResolveVar(respEntry);
			if (tag != null)
			{
				if (!Storage.DispatchGroupDictionary.TryGetValue(tag, out var dg))
				{
					Log.Write(print: true, Log.Level.ERROR, "LocationConfig", "DispatchGroup " + tag + " does not exist!");
				}
				else
				{
					output.Add(dg);
				}
			}
		}
	}

	private static IDictionary<ResponseWanted, T> GetSetFromResponseFlags<T>(ResponseFlags flags, Dictionary<ResponseFlags, Dictionary<ResponseWanted, T>> response)
	{
		if (response.ContainsKey(flags))
		{
			return response[flags];
		}
		for (ResponseFlags p = flags; p >= ResponseFlags.Min; --p)
		{
			if (!response.ContainsKey(p) || p.Speed > flags.Speed || p.Height > flags.Height || p.Weight > flags.Weight)
			{
				continue;
			}
			if (flags.Height >= ResponseHeight.Air)
			{
				ResponseHeight height = p.Height;
				if ((uint)(height - 1) <= 1u)
				{
					continue;
				}
			}
			return response[p];
		}
		return new Dictionary<ResponseWanted, T>();
	}
}
