using System.Collections.Generic;
using System.Drawing;
using GTA;

namespace SixStar.Objects;

public static class Storage
{
	public static Dictionary<string, HashSet<string>> ResponseZones = new Dictionary<string, HashSet<string>>();

	public static Dictionary<string, VehicleGroup> VGroupDictionary = new Dictionary<string, VehicleGroup>();

	public static Dictionary<string, PropSpawnInfo> ResponsePropsDictonary = new Dictionary<string, PropSpawnInfo>();

	public static Dictionary<string, ResponseBarrierTypeSet> ResponseBarrierTypeSetsDictonary = new Dictionary<string, ResponseBarrierTypeSet>();

	public static Dictionary<string, ResponseRoadblocks> ResponseRoadblocksDictonary = new Dictionary<string, ResponseRoadblocks>();

	public static Dictionary<string, DispatchGroup> DispatchGroupDictionary = new Dictionary<string, DispatchGroup>();

	public static Dictionary<string, LocationConfig> LocationConfigDictionary = new Dictionary<string, LocationConfig>();

	public static Dictionary<string, VehicleSpawnInfo> VehicleInfoDictionary = new Dictionary<string, VehicleSpawnInfo>();

	public static Dictionary<string, HashSet<int>> HeavyClassDictionary = new Dictionary<string, HashSet<int>>();

	public static Dictionary<string, ResponseSpawnInfo> ResponseSpawnInfoDictionary = new Dictionary<string, ResponseSpawnInfo>();

	public static Dictionary<string, LoadoutInfo> LoadoutDictionary = new Dictionary<string, LoadoutInfo>();

	public static Dictionary<string, PedSpawnInfo> PedSpawnInfoDictionary = new Dictionary<string, PedSpawnInfo>();

	public static Dictionary<Model, PedSpawnInfo> PedSpawnInfoModelDictionary = new Dictionary<Model, PedSpawnInfo>();

	public static Dictionary<Model, VehicleAIInfo> AIDictionary = new Dictionary<Model, VehicleAIInfo>();

	public static Dictionary<string, int> AIScriptIntervals = new Dictionary<string, int>();

	public static Dictionary<string, int> AIPhases = new Dictionary<string, int>();

	public static Dictionary<Model, VehicleSpawnInfo> VehicleAmbientMonitor = new Dictionary<Model, VehicleSpawnInfo>();

	public static VMSInfo VMSInfoStorage = default(VMSInfo);

	public static List<ScriptReplacementSet> ScriptReplacementSets = new List<ScriptReplacementSet>();

	public static List<(RectangleF Zone, string Name)> SpecialSeaZones = new List<(RectangleF, string)>();

	public static List<(RectangleF Zone, string Name)> SpecialLandZones = new List<(RectangleF, string)>();

	public static Dictionary<string, string> ZoneAssignments = new Dictionary<string, string>();

	public static Dictionary<string, (int Min, int Max)> ZoneSpawnDelays = new Dictionary<string, (int, int)>();
}
