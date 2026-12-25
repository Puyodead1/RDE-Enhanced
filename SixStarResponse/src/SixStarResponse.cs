using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using GTA;
using GTA.Graphics;
using GTA.Math;
using GTA.UI;
using SixStar;
using SixStar.AI;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.NativeOverrides;
using SixStar.Objects;

public class SixStarResponse : Script
{
	public new static class Settings
	{
		private const string DirectoryPath = "scripts\\SixStarResponse";

		private const string FileNameRegex = "SixStarResponse*.ini";

		private const string LogHeader = "Startup";

		public static readonly string ConfigDirectory = Path.Combine(Environment.CurrentDirectory, "scripts\\SixStarResponse");

		public static bool Debug = false;

		public static bool DebugUI = false;

		public static bool DebugNatives = false;

		public static bool DebugTimeStamps = false;

		public static bool OverwriteLogEachRun = false;

		public static bool AmbientBackupMonitor = false;

		public static Log.Level LogPrintLevel = Log.Level.WARN;

		public static Log.Level LogDisplayLevel = Log.Level.ERROR;

		public static Keys ZoneNameScanKey = Keys.F7;

		public static Keys WantedToggleKey = Keys.F8;

		public static Keys DisableKey = Keys.F10;

		public static string DisableModifierKey = "Control";

		public static void ReadConfig()
		{
			Log.SendToBuffer("Startup", "Config directory: " + ConfigDirectory);
			IniFile rConfigFile = new IniFile(Directory.GetFiles(ConfigDirectory, "SixStarResponse*.ini", SearchOption.TopDirectoryOnly).FirstOrDefault());
			if (!File.Exists(rConfigFile.Path))
			{
				Log.SendToBuffer("Startup", "No configuration file was found!");
				return;
			}
			Log.SendToBuffer("Startup", "Found configuration file: " + rConfigFile.Path);
			DisableKey = rConfigFile.Read("Settings", "Disable", DisableKey);
			DisableModifierKey = rConfigFile.Read("Settings", "DisableModifier", DisableModifierKey);
			CultureInfo.CurrentCulture.TextInfo.ToTitleCase(DisableModifierKey.ToLowerInvariant());
			Debug = rConfigFile.Read("Debug", "Debug", Debug);
			DebugUI = rConfigFile.Read("Debug", "DebugErrorUI", DebugUI);
			OverwriteLogEachRun = rConfigFile.Read("Debug", "OverwriteLogEachRun", OverwriteLogEachRun);
			LogDisplayLevel = rConfigFile.Read("Debug", "LogOnScreenLevel", LogDisplayLevel);
			LogPrintLevel = rConfigFile.Read("Debug", "LogToFileLevel", LogPrintLevel);
			if (Debug)
			{
				DebugNatives = rConfigFile.Read("Debug", "DebugNatives", DebugNatives);
				DebugTimeStamps = rConfigFile.Read("Debug", "DebugTimeStamps", DebugTimeStamps);
				AmbientBackupMonitor = rConfigFile.Read("Debug", "AmbientBackupMonitor", AmbientBackupMonitor);
				ZoneNameScanKey = rConfigFile.Read("Debug", "ZoneName", ZoneNameScanKey);
				WantedToggleKey = rConfigFile.Read("Debug", "WantedToggle", WantedToggleKey);
			}
			GlobalMaxVehicles[ResponseWanted.WantedLevel_Clear] = 0;
			GlobalMaxVehicles[ResponseWanted.WantedLevel_1] = rConfigFile.Read("Settings", "MaxResponse_1Star", 2);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_2] = rConfigFile.Read("Settings", "MaxResponse_2Star", 3);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_3] = rConfigFile.Read("Settings", "MaxResponse_3Star", 5);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_4] = rConfigFile.Read("Settings", "MaxResponse_4Star", 7);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_5] = rConfigFile.Read("Settings", "MaxResponse_5Star", 10);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_6] = rConfigFile.Read("Settings", "MaxResponse_6Star", 15);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_7] = rConfigFile.Read("Settings", "MaxResponse_7Star", 17);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_8] = rConfigFile.Read("Settings", "MaxResponse_8Star", 18);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_9] = rConfigFile.Read("Settings", "MaxResponse_9Star", 19);
			GlobalMaxVehicles[ResponseWanted.WantedLevel_10] = rConfigFile.Read("Settings", "MaxResponse_10Star", 20);
			HighspeedPursuitSpeedRequired = rConfigFile.Read("Settings", "HighspeedPursuitMPHRequired", HighspeedPursuitSpeedRequired);
			SixStarPedsKilledThreshold = rConfigFile.Read("Settings", "SixStarPedsKilledThreshold", SixStarPedsKilledThreshold);
			SevenStarPedsKilledThreshold = rConfigFile.Read("Settings", "SevenStarPedsKilledThreshold", SevenStarPedsKilledThreshold);
			EightStarPedsKilledThreshold = rConfigFile.Read("Settings", "EightStarPedsKilledThreshold", EightStarPedsKilledThreshold);
			NineStarPedsKilledThreshold = rConfigFile.Read("Settings", "NineStarPedsKilledThreshold", NineStarPedsKilledThreshold);
			TenStarPedsKilledThreshold = rConfigFile.Read("Settings", "TenStarPedsKilledThreshold", TenStarPedsKilledThreshold);
			RadarWantedLevel = Math.Max(rConfigFile.Read("Settings", "RadarWantedLevel", RadarWantedLevel), 0);
			RadarHeight = Math.Max(rConfigFile.Read("Settings", "RadarDetectionHeight", RadarHeight), 0f);
			RadarHelicopter = rConfigFile.Read("Settings", "RadarDetectHelicopters", RadarHelicopter);
			CoolDownInterval = rConfigFile.Read("Settings", "ZoneChangeDelay", CoolDownInterval);
			EntityMonitor.SpeedToBeConsideredEscapingInVehicle = rConfigFile.Read("Settings", "MinSpeedToBeConsideredEscapingInVehicle", EntityMonitor.SpeedToBeConsideredEscapingInVehicle);
			EntityMonitor.MinSpeedDiffForFastDelete = rConfigFile.Read("Settings", "MinSpeedDiffForFastDespawn", EntityMonitor.MinSpeedDiffForFastDelete);
			EntityMonitor.MaxSpeedDiffForFastDelete = rConfigFile.Read("Settings", "MaxSpeedDiffForFastDespawn", EntityMonitor.MaxSpeedDiffForFastDelete);
			EntityMonitor.MinDirectionForFastDelete = rConfigFile.Read("Settings", "MinDirectionForFastDespawn", EntityMonitor.MinDirectionForFastDelete);
			EntityMonitor.MaxDirectionForFastDelete = rConfigFile.Read("Settings", "MaxDirectionForFastDespawn", EntityMonitor.MaxDirectionForFastDelete);
			EntityMonitor.MinDividerDespawnDistForFastDelete = rConfigFile.Read("Settings", "MinDespawnDistDividerForFastDespawn", EntityMonitor.MinDividerDespawnDistForFastDelete);
			EntityMonitor.MaxDividerDespawnDistForFastDelete = rConfigFile.Read("Settings", "MaxDespawnDistDividerForFastDespawn", EntityMonitor.MaxDividerDespawnDistForFastDelete);
			EntityMonitor.TimeRequiredForDelete = rConfigFile.Read("Settings", "DespawnImmunityTime", EntityMonitor.TimeRequiredForDelete / 1000) * 1000;
			EntityMonitor.TimeRequiredForFastDelete = rConfigFile.Read("Settings", "FastDespawnImmunityTime", EntityMonitor.TimeRequiredForFastDelete / 1000) * 1000;
			IncidentManager.Enabled = rConfigFile.Read("Settings", "AmbientBackup", IncidentManager.Enabled);
			IncidentManager.MaxIncidentDistance = rConfigFile.Read("Settings", "MaxIncidentDistance", IncidentManager.MaxIncidentDistance);
			IncidentManager.CrimeScoreMultiplier = rConfigFile.Read("Settings", "CrimeScoreMultiplier", IncidentManager.CrimeScoreMultiplier);
			Incident.PoliceHeliWantedLevel = rConfigFile.Read("Settings", "PoliceHeliWantedLvl", Incident.PoliceHeliWantedLevel);
			Incident.SwatHeliWantedLevel = rConfigFile.Read("Settings", "SwatHeliWantedLvl", Incident.SwatHeliWantedLevel);
			Incident.DriveByWantedLevel = rConfigFile.Read("Settings", "DrivebyWantedLvl", Incident.DriveByWantedLevel);
			Incident.DriveByWantedLevelHeli = rConfigFile.Read("Settings", "DrivebyHeliWantedLvl", Incident.DriveByWantedLevelHeli);
			Roadblocks.DefensiveCops = rConfigFile.Read("Settings", "DefensiveCopsAtRoadblocks", Roadblocks.DefensiveCops);
			PoliceHelicopterAI.RefuelTimeInterval = rConfigFile.Read("Settings", "HelicoptersRefuelTime", PoliceHelicopterAI.RefuelTimeInterval);
			BlipManager.ShowBlips = rConfigFile.Read("Settings", "ShowPoliceBlips", BlipManager.ShowBlips);
			BlipManager.ShowBlipHeading = rConfigFile.Read("Settings", "ShowBlipHeading", BlipManager.ShowBlipHeading);
			Log.SendToBuffer("Startup", "Main Script settings successfully loaded from INI");
		}
	}

	private enum DispatchVehicleSetName
	{
		POLICE_CAR = -363999833,
		POLICE_DISPATCH = -814512844,
		POLICE_MOTORCYCLE = 1599119561,
		SWAT_JEEP = 1769191665,
		POLICE_HELI_1 = -1441525007,
		POLICE_HELI_2 = -554271563,
		AMBULANCE = 1171614426,
		FIRE_TRUCK = -1502748911,
		POLICE_ROAD_BLOCK_CARS = -1958057667,
		POLICE_ROAD_BLOCK_RIOT = -1092789968,
		POLICE_ROAD_BLOCK_SPIKE_STRIP = 793620167,
		GANGS = -1658238931,
		POLICE_BOAT = 456516167,
		ARMY = -472287501,
		BIKER = -458806249,
		ASSASSINS = -674192949
	}

	public static bool ScriptDisabled = true;

	public const string Build = "Release";

	public static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString();

	private static readonly TextureAsset RDELogo = new TextureAsset("RDE_REALISMLOGO", "RDE_REALISMLOGO");

	private static bool BootUpMessageShown = true;

	public static int ForceWantedLevel = 0;

	public const int MaximumCrimeScore = 99999;

	public const int CrimeScoreForEachCopKill = 80;

	public static readonly int OneStarThreshold = DispatchData.GetWantedLevelThreshold(1);

	public static readonly int TwoStarThreshold = DispatchData.GetWantedLevelThreshold(2);

	public static readonly int ThreeStarThreshold = DispatchData.GetWantedLevelThreshold(3);

	public static readonly int FourStarThreshold = DispatchData.GetWantedLevelThreshold(4);

	public static readonly int FiveStarThreshold = DispatchData.GetWantedLevelThreshold(5);

	public static int SixStarPedsKilledThreshold = 20;

	public static int SevenStarPedsKilledThreshold = 20;

	public static int EightStarPedsKilledThreshold = 20;

	public static int NineStarPedsKilledThreshold = 20;

	public static int TenStarPedsKilledThreshold = 20;

	public static int SpawnDelayTimer = 0;

	private const int ExtraDelayTimeForVehicleSetSpawns = 30;

	public const int TimeBetweenItemSpawns = 1;

	public const int TimeBetweenIncidentItemSpawns = 2;

	public static float HighspeedPursuitSpeedRequired = 100f;

	public const float WaterZTolerance = 2f;

	public static bool DisableLawDispatch = false;

	public static bool NativeGroundSpawner = true;

	public static bool NativeBoatSpawner = false;

	public static bool AllowSpawnInFront = true;

	public static bool AllowPopcycleWhenWanted = false;

	public static int RadarWantedLevel = 4;

	public static float RadarHeight = 100f;

	public static bool RadarHelicopter = true;

	public static LocationDispatch ActiveDispatch = LocationDispatch.Default;

	public static int CoolDownInterval = 7;

	private static int CoolDownTimer = int.MinValue;

	private static readonly Dictionary<ResponseWanted, int> GlobalMaxVehicles = new Dictionary<ResponseWanted, int>();

	private const float DistanceForceDispatchUpdate = 150f;

	private static Vector3 LastDetectedPosition = Vector3.Zero;

	private static Vector3 LastValidLandZone = Vector3.Zero;

	private static ResponseWanted LastDetectedWanted = ResponseWanted.WantedLevel_Clear;

	private static readonly object VSCLock = new object();

	private static readonly bool OverrideVSC = true;

	private static long Token;

	private static bool RestartRequired;

	private static bool ShutdownInProgress;

	private static readonly HashSet<Vehicle> FocusTrackVehicles = new HashSet<Vehicle>();

	public static bool SixStarsEnabled => SixStarPedsKilledThreshold >= 0;

	public static int SixStarThreshold => Math.Min(FiveStarThreshold + Math.Max(SixStarScoreThreshold, 80), 99999);

	public static int SixStarScoreThreshold => Math.Max(SixStarPedsKilledThreshold * 80, 0);

	public static bool SevenStarsEnabled => SevenStarPedsKilledThreshold >= 0;

	public static int SevenStarThreshold => Math.Min(SixStarThreshold + Math.Max(SevenStarScoreThreshold, 80), 99999);

	public static int SevenStarScoreThreshold => Math.Max(SevenStarPedsKilledThreshold * 80, 0);

	public static bool EightStarsEnabled => EightStarPedsKilledThreshold >= 0;

	public static int EightStarThreshold => Math.Min(SevenStarThreshold + Math.Max(EightStarScoreThreshold, 80), 99999);

	public static int EightStarScoreThreshold => Math.Max(EightStarPedsKilledThreshold * 80, 0);

	public static bool NineStarsEnabled => NineStarPedsKilledThreshold >= 0;

	public static int NineStarThreshold => Math.Min(EightStarThreshold + Math.Max(NineStarScoreThreshold, 80), 99999);

	public static int NineStarScoreThreshold => Math.Max(NineStarPedsKilledThreshold * 80, 0);

	public static bool TenStarsEnabled => TenStarPedsKilledThreshold >= 0;

	public static int TenStarThreshold => Math.Min(NineStarThreshold + Math.Max(TenStarScoreThreshold, 80), 99999);

	public static int TenStarScoreThreshold => Math.Max(TenStarPedsKilledThreshold * 80, 0);

	public static bool RadarActive { get; private set; }

	public static int CurrentlySpawned => EntityMonitor.SpawnedVehicles.Count;

	public static int MaxActualWantedLevel
	{
		get
		{
			if (!SixStarsEnabled)
			{
				return 5;
			}
			if (!SevenStarsEnabled)
			{
				return 6;
			}
			if (!EightStarsEnabled)
			{
				return 7;
			}
			if (!NineStarsEnabled)
			{
				return 8;
			}
			if (!TenStarsEnabled)
			{
				return 9;
			}
			return 10;
		}
	}

	public SixStarResponse()
	{
		Settings.ReadConfig();
		if (Settings.OverwriteLogEachRun)
		{
			Log.DeleteLog();
		}
		Log.Write(Log.Level.INFO, "", "SixStarResponse Version " + Version + " Release");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "New Game Detected...");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "ScriptHookVDotNet3 Version " + FileVersionInfo.GetVersionInfo(Path.Combine(Environment.CurrentDirectory, "ScriptHookVDotNet3.dll")).FileVersion);
		Log.Write(Log.Level.INFO, "", $"Grand Theft Auto V Version {Game.FileVersion}");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.WriteBuffer(Log.Level.INFO);
		if (!Memory.VerifyPatterns())
		{
			Log.Write(Log.Level.ERROR, "Startup", "Required patterns or SHVDNE methods unavailable. SSR disabled.");
			return;
		}
		ReadXML.GetLoadOutData();
		ReadXML.GetPedData();
		ReadXML.GetVehicleData();
		ReadXML.GetAiData();
		ReadXML.GetResponseSpawnInfo();
		ReadXML.GetVehGroups();
		ReadXML.GetLocations();
		ReadXML.GetResponseZones();
		ReadXML.GetHeavies();
		ReadXML.GetPropData();
		ReadXML.GetRoadblockData();
		ReadXML.GetDispatchGroups();
		ReadXML.GetDispatchLocations();
		ReadXML.GetScriptReplacements();
		if (Memory.InitializeSSR() != 0 || !EnableScript())
		{
			Log.Write(Log.Level.ERROR, "Startup", "Native initialization or connection failed. SSR disabled.");
			return;
		}
		PreJITAssemblies();
		base.Interval = 2000;
		base.Tick += OnTick;
		base.KeyDown += OnKeyDown;
		base.Aborted += OnAbort;
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, base.Name, "Main Thread: Initialized");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
		Log.Write(Log.Level.INFO, "", "--------------------------------------");
	}

	private static bool EnableScript()
	{
		if (RestartRequired || ShutdownInProgress) return false;
		if (!ScriptDisabled) return true;
		Token = Memory.ConnectSSR();
		if (Token != 0) return false;
		bool overridesStarted = false;
		try
		{
			VehicleSetController.Hook(CreateVehicleSetController());
			overridesStarted = true;
			NativeOverrideControl.Connect();
			if (!Memory.SetDispatchTypeSuppressed(DispatchType.DT_PoliceAutomobile, true) ||
				!Memory.SetDispatchTypeSuppressed(DispatchType.DT_PoliceBoat, true) ||
				!Memory.SetDispatchTypeSuppressed(DispatchType.DT_SwatAutomobile, true) ||
				!Memory.SetBlipControlEnabled(true))
				throw new InvalidOperationException("Dispatch or blip setup failed");
			Me.WantedLevel = 0;
			ScriptDisabled = false;
			return true;
		}
		catch (Exception ex)
		{
			RestartRequired = true;
			var failures = new List<string>();
			TryCleanup(failures, "Vehicle sets", VehicleSetController.Unhook);
			if (overridesStarted)
				TryCleanup(failures, "Native overrides", NativeOverrideControl.Disconnect);
			DisconnectNative(failures, -1);
			ReportCleanupFailures(failures);
			Log.Write(Log.Level.ERROR, "EnableScript", ex.ToString());
			return false;
		}
	}

	private static void TryCleanup(List<string> failures, string operation, Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			failures.Add(operation + ": " + ex);
		}
	}

	private static void DisconnectNative(List<string> failures, long token)
	{
		TryCleanup(failures, "Native disconnect", () =>
		{
			int status;
			try
			{
				status = Memory.DisconnectSSRChecked(token);
			}
			catch (EntryPointNotFoundException)
			{
				Memory.DisconnectSSR(-1);
				throw new InvalidOperationException("The native module cannot confirm cleanup. Use the matching build.");
			}
			if (status != 0)
				throw new InvalidOperationException("Native cleanup failed with status " + status);
		});
	}

	private static void ReportCleanupFailures(List<string> failures)
	{
		foreach (string failure in failures)
			Log.Write(Log.Level.ERROR, "SSR cleanup", failure);
		if (failures.Count != 0)
			Log.Write(Log.Level.ERROR, "SSR cleanup", "Incomplete cleanup. Restart the game before enabling SSR.");
	}

	private static void RestoreDispatchService(DispatchType type)
	{
		if (!Memory.SetDispatchTypeSuppressed(type, isEnabled: false))
			throw new InvalidOperationException("Could not restore " + type);
	}

	private static void DisableScript(bool bCleanSpawnQueue = false)
	{
		if (ScriptDisabled || ShutdownInProgress) return;

		ShutdownInProgress = true;
		ScriptDisabled = true;
		var failures = new List<string>();
		try
		{
			TryCleanup(failures, "Wanted level", () => Me.WantedLevel = 0);
			TryCleanup(failures, "AI", AI_Controller.StopAll);
			TryCleanup(failures, "Blips", BlipManager.UntrackAll);
			TryCleanup(failures, "Police focus", StopPoliceFocusWillTrackOnAllVehicles);
			TryCleanup(failures, "Vehicle sets", VehicleSetController.Unhook);
			TryCleanup(failures, "Native overrides", NativeOverrideControl.Disconnect);
			TryCleanup(failures, "Police automobiles", () => RestoreDispatchService(DispatchType.DT_PoliceAutomobile));
			TryCleanup(failures, "Police boats", () => RestoreDispatchService(DispatchType.DT_PoliceBoat));
			TryCleanup(failures, "SWAT automobiles", () => RestoreDispatchService(DispatchType.DT_SwatAutomobile));
			TryCleanup(failures, "Blip control", () =>
			{
				if (!Memory.SetBlipControlEnabled(isEnabled: false))
					throw new InvalidOperationException("Could not restore blip control");
			});
			if (bCleanSpawnQueue)
			{
				TryCleanup(failures, "Spawn queue", () => SpawnQueue.ClearSpawnQueue());
				Spawned[] vehicles = Array.Empty<Spawned>();
				TryCleanup(failures, "Spawned vehicle list", () => vehicles = EntityMonitor.SpawnedVehicles.Values.ToArray());
				foreach (Spawned vehicle in vehicles)
					TryCleanup(failures, "Spawned vehicle", () => DeleteQueue.MoveToDeleteQueue(vehicle));
			}
		}
		finally
		{
			try
			{
				DisconnectNative(failures, failures.Count == 0 ? Token : -1);
				RestartRequired |= failures.Count != 0;
			}
			finally
			{
				ShutdownInProgress = false;
			}
		}
		ReportCleanupFailures(failures);
	}

	private static void OnAbort(object sender, EventArgs e)
	{
		DisableScript();
		Log.Write(Log.Level.ERROR, "SixStarResponse", "Aborted = true");
	}

	private static void OnKeyDown(object sender, KeyEventArgs e)
	{
		if (Settings.Debug)
		{
			_ = e.KeyCode;
			if (e.KeyCode == Settings.WantedToggleKey)
			{
				int iNewWantedLevel = Me.WantedLevel + 1;
				iNewWantedLevel = ((iNewWantedLevel <= GetActualMaxWantedLevel()) ? iNewWantedLevel : 0);
				Me.WantedLevel = iNewWantedLevel;
				Log.Write(Log.Level.SPECIAL, "ActualWantedLevel is : ", Me.WantedLevel);
			}
			else if (e.KeyCode == Settings.ZoneNameScanKey)
			{
				Vector3 position = Me.Position;
				string zoneName = World.GetZoneDisplayName(position).ToLowerInvariant();
				uint streetHash = position.GetStreetHash();
				string streetName = streetHash.GetStreetName().ToLowerInvariant();
				Log.Write(print: true, Log.Level.SPECIAL, "Street&Zone", $"Street: {streetName} ({streetHash}) | Zone: {zoneName}");
			}
		}
		if (e.KeyCode == Settings.DisableKey && ((Settings.DisableModifierKey.Equals("Control", StringComparison.InvariantCultureIgnoreCase) && e.Control) || (Settings.DisableModifierKey.Equals("Alt", StringComparison.InvariantCultureIgnoreCase) && e.Alt) || (Settings.DisableModifierKey.Equals("Shift", StringComparison.InvariantCultureIgnoreCase) && e.Shift)))
		{
			bool bNewEnabledStatus = ScriptDisabled;
			Log.Write(Log.Level.SPECIAL, "SixStarResponse", bNewEnabledStatus ? "Enabling SSR" : "Disabling SSR");
			if (bNewEnabledStatus)
			{
				if (!EnableScript())
				{
					Log.Write(Log.Level.ERROR, "EnableScript", "Connection failed. SSR remains disabled.");
					return;
				}
			}
			else
			{
				DisableScript(bCleanSpawnQueue: true);
			}
			ShowToggleScriptMessage(!ScriptDisabled);
		}
	}

	private static void ShowBootUpMessage()
	{
		if (StreamingController.RequestNow(RDELogo.Txd))
		{
			Notification.PostMessageText("SixStarResponse: ~g~Loaded~w~\nVersion: " + Version + " Release", RDELogo, isImportant: false, FeedTextIcon.Blank, "SixStarResponse", "by The RDE Team");
			Notification.PostMessageText("~y~Disable~w~ SixStarResponse by pressing [" + Settings.DisableKey.ToString() + "] " + ((Settings.DisableModifierKey.Equals("Control", StringComparison.InvariantCultureIgnoreCase) || Settings.DisableModifierKey.Equals("Alt", StringComparison.InvariantCultureIgnoreCase) || Settings.DisableModifierKey.Equals("Shift", StringComparison.InvariantCultureIgnoreCase)) ? ("and [" + Settings.DisableModifierKey + "].") : "."), RDELogo, isImportant: false, FeedTextIcon.Blank, "Disabling SSR");
		}
		RDELogo.Txd.RemoveResourceFromMemory();
		BootUpMessageShown = true;
	}

	private static void ShowToggleScriptMessage(bool bIsNowEnabled)
	{
		if (StreamingController.RequestNow(RDELogo.Txd))
		{
			Notification.PostMessageText(bIsNowEnabled ? "SixStarResponse is now ~g~enabled~w~." : "SixStarResponse is now ~r~disabled~w~. Wanted levels will not work as intended!", RDELogo, isImportant: false, FeedTextIcon.Blank, bIsNowEnabled ? "Enabling SSR" : "Disabling SSR");
		}
		RDELogo.Txd.RemoveResourceFromMemory();
	}

	private static void PreJITAssemblies()
	{
		try
		{
			Assembly thisAssembly = Assembly.GetExecutingAssembly();
			if (!(thisAssembly != null))
			{
				return;
			}
			LoadAssembly(thisAssembly);
			AssemblyName[] references = thisAssembly.GetReferencedAssemblies();
			if (references == null)
			{
				return;
			}
			foreach (Assembly item in from a in AppDomain.CurrentDomain.GetAssemblies()
				where references.Contains(a.GetName())
				select a)
			{
				LoadAssembly(item);
			}
		}
		catch
		{
		}
	}

	private static void LoadAssembly(Assembly assembly)
	{
		if (assembly.GlobalAssemblyCache)
		{
			return;
		}
		Type[] types = assembly.GetTypes();
		foreach (Type t in types)
		{
			MethodInfo[] methods = t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo m in methods)
			{
				if (!m.IsAbstract && !m.ContainsGenericParameters)
				{
					try
					{
						RuntimeHelpers.PrepareMethod(m.MethodHandle);
					}
					catch
					{
					}
				}
			}
			ConstructorInfo[] constructors = t.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (ConstructorInfo c in constructors)
			{
				if (!c.IsAbstract && !c.ContainsGenericParameters)
				{
					try
					{
						RuntimeHelpers.PrepareMethod(c.MethodHandle);
					}
					catch
					{
					}
				}
			}
		}
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (!BootUpMessageShown)
		{
			ShowBootUpMessage();
		}
		if (!ScriptDisabled)
		{
			Update();
		}
	}

	private void Update()
	{
		Ped pPlayerPed = Me.Ped;
		int iWantedLevel = Me.WantedLevel;
		Vector3 vWantedPosition = Me.Position;
		string sZoneName = GetResponseGeography(vWantedPosition, pPlayerPed);
		ResponseFlags rResponseFlags = GetResponseFlags(vWantedPosition, pPlayerPed);
		ResponseWanted eResponseWanted = GetResponseWanted(iWantedLevel);
		try
		{
			UpdateAirRadar(vWantedPosition, iWantedLevel);
			UpdateActiveDispatch(sZoneName, vWantedPosition, rResponseFlags, eResponseWanted);
		}
		catch (Exception text)
		{
			Log.Write(print: true, Log.Level.ERROR, "SixStarResponse", text);
		}
		if (iWantedLevel > 0)
		{
			base.Interval = 1000;
			SpawnDelayTimer = ((SpawnDelayTimer < 0) ? CalculateSpawnDelay(sZoneName) : SpawnDelayTimer);
			if (iWantedLevel < IncidentManager.WantedLevel)
			{
				SpawnQueue.AddToSpawnQueue(SpawnQueue.CreateIncidentSpawnItem());
			}
			else
			{
				SpawnQueue.AddToSpawnQueue(SpawnQueue.CreateSpawnQueueItem());
			}
		}
		else
		{
			base.Interval = 2000;
			SpawnDelayTimer = -1;
			if (IncidentManager.HasActiveIncident)
			{
				SpawnQueue.AddToSpawnQueue(SpawnQueue.CreateIncidentSpawnItem());
			}
		}
		LastDetectedWanted = eResponseWanted;
		LastDetectedPosition = vWantedPosition;
	}

	private static void UpdateAirRadar(Vector3 vPosition, int iWantedLevel)
	{
		if (RadarWantedLevel == 0)
		{
			StopPoliceFocusWillTrackOnAllVehicles();
			RadarActive = false;
			return;
		}
		if (iWantedLevel < RadarWantedLevel)
		{
			StopPoliceFocusWillTrackOnAllVehicles();
			RadarActive = false;
			return;
		}
		Vehicle pVehicle = Me.Vehicle;
		if (!pVehicle.IsUsable())
		{
			StopPoliceFocusWillTrackOnAllVehicles();
			RadarActive = false;
			return;
		}
		VehicleType type = pVehicle.Type;
		if (type != VehicleType.Plane && (!RadarHelicopter || (type != VehicleType.Helicopter && type != VehicleType.Blimp)))
		{
			StopPoliceFocusWillTrackOnAllVehicles();
			RadarActive = false;
		}
		else
		{
			bool bShouldTrack = vPosition.ApproxHeight() > RadarHeight;
			SetPoliceFocusWillTrackVehicle(pVehicle, bShouldTrack);
			RadarActive = bShouldTrack;
		}
	}

	private static void UpdateActiveDispatch(string sResponseZone, Vector3 vResponsePosition, ResponseFlags rResponseFlags, ResponseWanted eResponseWanted, bool bForceUpdate = false)
	{
		LocationDispatch rCurrentDispatch = new LocationDispatch(sResponseZone, rResponseFlags, eResponseWanted);
		if (ActiveDispatch == rCurrentDispatch)
		{
			CoolDownTimer = Time.Current;
		}
		else
		{
			if (!bForceUpdate && !ShouldUpdateDispatch(vResponsePosition, eResponseWanted))
			{
				return;
			}
			CoolDownTimer = Time.Current;
			if (!Storage.LocationConfigDictionary.TryGetValue(sResponseZone, out var rLocationConfig))
			{
				Log.Write(print: true, Log.Level.ERROR, "SixStarResponse", "Location " + sResponseZone + " does not exist!");
				return;
			}
			if (!rLocationConfig.WantedResponse.TryGetValue(rResponseFlags, out var rSituationalResponse))
			{
				Log.Write(print: true, Log.Level.ERROR, "SixStarResponse", $"({rResponseFlags.Weight}, {rResponseFlags.Height}, {rResponseFlags.Speed}) not found in {rLocationConfig.Name}");
				return;
			}
			if (!rSituationalResponse.Response.TryGetValue(eResponseWanted, out var rWantedResponse))
			{
				Log.Write(print: true, Log.Level.ERROR, "SixStarResponse", $"{eResponseWanted} not found in {rLocationConfig.Name}");
				return;
			}
			Log.Write(Log.Level.DEBUG, "SixStarResponse", $"Class has been changed to {rCurrentDispatch.Zone.ToUpperInvariant()} | {eResponseWanted} | {rResponseFlags}");
			foreach (LocationVehicleGroup value in rWantedResponse.PoliceDispatch.Values)
			{
				value.NewMax();
			}
			SpawnQueue.ClearSpawnQueue(onlyPlayerItems: true, enqueueSpawnTimes: true);
			ActiveDispatch = rCurrentDispatch;
			ActiveDispatch.WantedResponse = rWantedResponse;
			ActiveDispatch.EmergencyResponse = rLocationConfig.Emergency;
		}
	}

	private static bool ShouldUpdateDispatch(Vector3 vPosition, ResponseWanted eWanted)
	{
		if (LastDetectedWanted != eWanted)
		{
			return true;
		}
		if (LastDetectedPosition.DistanceTo(vPosition) > 150f)
		{
			return true;
		}
		if (Time.Current >= CoolDownTimer + CoolDownInterval * 1000)
		{
			return true;
		}
		return false;
	}

	private static VehicleSetController CreateVehicleSetController()
	{
		var unavailableSets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var vsc = new VehicleSetController(hash => GetVehicleSetTag(hash, unavailableSets));
		try
		{
			// This runs on the script thread before the callback is installed.
			foreach (DispatchGroup group in Storage.DispatchGroupDictionary.Values)
			{
				var vehicles = DispatchVehicleSelection.AvailableVehicles(group.VehicleInfos, DispatchVehicleSelection.IsAvailable);
				int configuredCount = group.VehicleInfos?.Count ?? 0;
				if (vehicles.Length != configuredCount)
				{
					Log.Write(Log.Level.WARN, "VehicleSetController",
						$"Set {group.Tag} has {vehicles.Length} available vehicles out of {configuredCount} configured entries.");
				}
				if (DispatchVehicleSelection.LostAllConfiguredVehicles(configuredCount, vehicles.Length))
				{
					unavailableSets.Add(group.Tag);
					continue;
				}
				vsc.RegisterVehicleSet(group.Tag.ToLowerInvariant(), vehicles.Select(info => info.Model),
					group.PedInfos?.Select(info => info.Model), group.ObjectModels, group.Pilot?.ModelName);
			}
			return vsc;
		}
		catch
		{
			vsc.Dispose();
			throw;
		}
	}

	private static string GetVehicleSetTag(int setHash, HashSet<string> unavailableSets)
	{
		lock (VSCLock)
		{
			if (!OverrideVSC)
			{
				return null;
			}
		}
		switch (setHash)
		{
		case -1958057667:
		case -1441525007:
		case -1092789968:
		case -554271563:
		case 793620167:
		{
			if (SpawnDelayTimer < 0 || Time.Current < SpawnDelayTimer + 30000)
			{
				return "empty";
			}
			Vector3 vCurrentPosition = Me.Position;
			ResponseWanted eCurrentWanted = GetResponseWanted(Me.WantedLevel);
			if (ShouldUpdateDispatch(vCurrentPosition, eCurrentWanted))
			{
				LastDetectedWanted = eCurrentWanted;
				LastDetectedPosition = vCurrentPosition;
				UpdateActiveDispatch(GetResponseGeography(vCurrentPosition, Me.Ped), vCurrentPosition, ActiveDispatch.Flags, eCurrentWanted, bForceUpdate: true);
			}
			break;
		}
		}
		ICollection<DispatchGroup> pDispatchGroups;
		switch (setHash)
		{
		case -363999833:
			pDispatchGroups = ActiveDispatch.EmergencyResponse.PoliceEmergency;
			break;
		case 1171614426:
			pDispatchGroups = ActiveDispatch.EmergencyResponse.AmbulanceEmergency;
			break;
		case -1502748911:
			pDispatchGroups = ActiveDispatch.EmergencyResponse.FireEmergency;
			break;
		case -1958057667:
		case -1092789968:
		case 793620167:
			pDispatchGroups = ActiveDispatch.WantedResponse.PoliceRoadblock;
			break;
		case -1441525007:
			pDispatchGroups = ActiveDispatch.WantedResponse.PoliceHelicopter;
			break;
		case -554271563:
			pDispatchGroups = ActiveDispatch.WantedResponse.SwatHelicopter;
			break;
		case -814512844:
		case 456516167:
		case 1769191665:
			return "empty";
		default:
			return null;
		}
		var candidates = unavailableSets.Count == 0
			? pDispatchGroups
			: pDispatchGroups.Where(group => !unavailableSets.Contains(group.Tag));
		return candidates.RandomElement().Tag ?? VehicleSetController.EmptyVSCTag;
	}

	private static void SetPoliceFocusWillTrackVehicle(Vehicle vehicle, bool toggle)
	{
		if (toggle)
		{
			vehicle.SetConfigFlag(VehicleConfigFlags.PoliceFocusWillTrackCar, toggle: true);
			FocusTrackVehicles.Add(vehicle);
		}
		else
		{
			StopPoliceFocusWillTrackOnAllVehicles();
		}
	}

	private static void StopPoliceFocusWillTrackOnAllVehicles()
	{
		foreach (Vehicle vehicle in FocusTrackVehicles)
		{
			if (vehicle.IsUsable())
			{
				vehicle.SetConfigFlag(VehicleConfigFlags.PoliceFocusWillTrackCar, toggle: false);
			}
		}
		FocusTrackVehicles.Clear();
	}

	private static int CalculateSpawnDelay(string zone)
	{
		if (IncidentManager.HasActiveIncident)
		{
			return 0;
		}
		CWanted pWanted = Me.Player.GetWanted();
		if (pWanted != null)
		{
			if (!pWanted.ShouldDelayResponse)
			{
				return 0;
			}
			if (pWanted.WantedLevelLastSetFrom == 5 && pWanted.TimeUntilEvasionStarts <= 30f)
			{
				return 0;
			}
		}
		if (!Storage.ZoneSpawnDelays.TryGetValue(zone.ToLowerInvariant(), out (int, int) zonedelay))
		{
			return 0;
		}
		int interval = RandomNumber.Get(zonedelay.Item1 * 1000, zonedelay.Item2 * 1000);
		Log.Write(Log.Level.DEBUG, "CalculateSpawnDelay", $"MinDelay: {zonedelay.Item1 * 1000}|MaxDelay: {zonedelay.Item2 * 1000}|Using: {interval}");
		return Time.FutureFromMilliseconds(interval);
	}

	private static bool IsZoneInvalid(string zone)
	{
		if (!string.IsNullOrEmpty(zone))
		{
			return zone.ToLowerInvariant() == "sanand";
		}
		return true;
	}

	private static bool IsWaterZone(string zone)
	{
		return zone.ToLowerInvariant() == "oceana";
	}

	public static string GetResponseGeography(Vector3 location, Ped target = null)
	{
		if (target.IsUsable() ? target.IsInOrAroundWater() : location.IsAroundWater())
		{
			return GetResponseGeographyWater(location);
		}
		return GetResponseGeographyLand(location);
	}

	private static string GetResponseGeographyLand(Vector3 location)
	{
		foreach (var rect in Storage.SpecialLandZones)
		{
			var (rectangleF, _) = rect;
			if (rectangleF.Contains(location.X, location.Y))
			{
				Log.Write(Log.Level.DEBUG, "GetResponseGeographyLand", location.ToString() + " => " + rect.Name + " (SpecialLandZone)");
				return rect.Name;
			}
		}
		if (location.IsOnHighway())
		{
			Log.Write(Log.Level.DEBUG, "GetResponseGeographyLand", location.ToString() + " => Highway");
			return "highway";
		}
		bool valid = true;
		string debugNote = string.Empty;
		string zone = World.GetZoneDisplayName(location).ToLowerInvariant();
		if (IsZoneInvalid(zone))
		{
			Log.Write(Log.Level.VERBOSE, "GetResponseGeographyLand", location.ToString() + " is San Andreas or invalid");
			if (IsZoneInvalid(zone))
			{
				zone = World.GetZoneDisplayName(new Vector3(location.X, location.Y, location.ApproxTopZ())).ToLowerInvariant();
				debugNote = "HeightMap Max Z";
			}
			if (IsZoneInvalid(zone))
			{
				zone = World.GetZoneDisplayName(new Vector3(location.X, location.Y, location.ApproxBottomZ())).ToLowerInvariant();
				debugNote = "HeightMap Min Z";
			}
			if (IsZoneInvalid(zone))
			{
				valid = false;
				if (LastValidLandZone != Vector3.Zero && location.DistanceTo2D(LastValidLandZone) < 300f)
				{
					zone = World.GetZoneDisplayName(LastValidLandZone).ToLowerInvariant();
					debugNote = "LastValidLandZone";
				}
			}
			if (string.IsNullOrEmpty(zone))
			{
				valid = false;
				zone = World.GetZoneDisplayName(World.GetNextPositionOnStreet(location)).ToLowerInvariant();
				debugNote = "Nearest RoadNode";
			}
		}
		if (IsWaterZone(zone))
		{
			valid = false;
			Log.Write(Log.Level.VERBOSE, "GetResponseGeographyLand", location.ToString() + " is Ocean but isn't around water...");
			if (LastValidLandZone != Vector3.Zero && location.DistanceTo2D(LastValidLandZone) < 300f)
			{
				zone = World.GetZoneDisplayName(LastValidLandZone).ToLowerInvariant();
				debugNote = "LastValidLandZone";
			}
		}
		if (Storage.ZoneAssignments.TryGetValue(zone.ToLowerInvariant(), out var assignment))
		{
			if (valid)
			{
				LastValidLandZone = location;
			}
			debugNote = ((!string.IsNullOrEmpty(debugNote)) ? ("(" + debugNote + ")") : "");
			Log.Write(Log.Level.DEBUG, "GetResponseGeographyLand", location.ToString() + " => " + assignment.ToLowerInvariant() + " [" + zone + "] " + debugNote);
			return assignment.ToLowerInvariant();
		}
		Log.Write(print: true, Log.Level.ERROR, "GetResponseGeographyLand", location.ToString() + " => " + zone + " is missing from ResponseZones.xml!");
		return "null";
	}

	private static string GetResponseGeographyWater(Vector3 location)
	{
		LastValidLandZone = Vector3.Zero;
		foreach (var rect in Storage.SpecialSeaZones)
		{
			var (rectangleF, _) = rect;
			if (rectangleF.Contains(location.X, location.Y))
			{
				Log.Write(Log.Level.DEBUG, "GetResponseGeographyWater", location.ToString() + " => " + rect.Name + " (SpecialSeaZone)");
				return rect.Name;
			}
		}
		Log.Write(Log.Level.DEBUG, "GetResponseGeographyWater", location.ToString() + " => Ocean");
		return "ocean";
	}

	public static int GetWantedLevelThreshold(int iWantedLevel)
	{
		int iCrimeValue = 0;
		switch (Math.Max(Math.Min(iWantedLevel, 10), 0))
		{
		case 10:
			iCrimeValue = TenStarThreshold;
			break;
		case 9:
			iCrimeValue = NineStarThreshold;
			break;
		case 8:
			iCrimeValue = EightStarThreshold;
			break;
		case 7:
			iCrimeValue = SevenStarThreshold;
			break;
		case 6:
			iCrimeValue = SixStarThreshold;
			break;
		case 5:
			iCrimeValue = FiveStarThreshold;
			break;
		case 4:
			iCrimeValue = FourStarThreshold;
			break;
		case 3:
			iCrimeValue = ThreeStarThreshold;
			break;
		case 2:
			iCrimeValue = TwoStarThreshold;
			break;
		case 1:
			iCrimeValue = OneStarThreshold;
			break;
		}
		return iCrimeValue;
	}

	public static int GetActualMaxWantedLevel()
	{
		int iMaxWantedLevel = Game.MaxWantedLevel;
		if (iMaxWantedLevel < 5)
		{
			return iMaxWantedLevel;
		}
		return MaxActualWantedLevel;
	}

	public static int GetActualWantedLevel()
	{
		int iWantedLevel = Me.Wanted.WantedLevel;
		if (iWantedLevel == 5)
		{
			if (ScriptDisabled)
			{
				return 5;
			}
			int iMaxWantedLevel = GetActualMaxWantedLevel();
			ForceWantedLevel = Math.Max(Math.Min(ForceWantedLevel, 10), 5);
			if (ForceWantedLevel > 5)
			{
				return Math.Min(ForceWantedLevel, iMaxWantedLevel);
			}
			int iCrimeScore = Me.Wanted.CurrentCrimeValue;
			for (int iScriptWantedLevel = 10; iScriptWantedLevel > 5; iScriptWantedLevel--)
			{
				if (iMaxWantedLevel >= iScriptWantedLevel && iCrimeScore >= GetWantedLevelThreshold(iScriptWantedLevel))
				{
					return iScriptWantedLevel;
				}
			}
		}
		return iWantedLevel;
	}

	public static void SetActualWantedLevel(int iWantedLevel, bool bDelayResponse = false, int iTimeBeforeNewWantedGetsApplied = 0)
	{
		int iMaxWantedLevel = GetActualMaxWantedLevel();
		int iNewWantedLevel = Math.Max(Math.Min(iWantedLevel, iMaxWantedLevel), 0);
		if (iNewWantedLevel == 0)
		{
			Me.Wanted.SetWantedLevel(iNewWantedLevel, bDelayResponse);
			Me.Wanted.ApplyWantedLevelChangeNow(bDelayResponse);
		}
		else
		{
			int iNewCrimeValue = GetWantedLevelThreshold(iNewWantedLevel) + 20;
			Me.Wanted.NewCrimeValue = iNewCrimeValue;
			if (iTimeBeforeNewWantedGetsApplied <= 0)
			{
				Me.Wanted.ApplyWantedLevelChangeNow(bDelayResponse);
			}
			else
			{
				Me.Wanted.TimeWhenNewCrimeValueTakesEffect = Time.Current + iTimeBeforeNewWantedGetsApplied;
			}
		}
		SpawnDelayTimer = ((bDelayResponse || iNewWantedLevel <= 0) ? SpawnDelayTimer : 0);
		ForceWantedLevel = Math.Min(ForceWantedLevel, iNewWantedLevel);
		if (iTimeBeforeNewWantedGetsApplied <= 0)
		{
			Log.Write(Log.Level.DEBUG, "SetWantedLevel", $"New Wanted Level is: {GetActualWantedLevel()}");
			Log.Write(Log.Level.DEBUG, "SetWantedLevel", $"New Crime Score is: {Me.Wanted.CurrentCrimeValue}");
		}
		else
		{
			Log.Write(Log.Level.DEBUG, "SetWantedLevel", $"New Wanted Level [{iNewWantedLevel}] will be applied after {iTimeBeforeNewWantedGetsApplied} ms");
			Log.Write(Log.Level.DEBUG, "SetWantedLevel", $"New Crime Score queued: {Me.Wanted.NewCrimeValue}");
		}
	}

	public static ResponseWanted GetResponseWanted(int iWantedLevel)
	{
		return iWantedLevel switch
		{
			1 => ResponseWanted.WantedLevel_1, 
			2 => ResponseWanted.WantedLevel_2, 
			3 => ResponseWanted.WantedLevel_3, 
			4 => ResponseWanted.WantedLevel_4, 
			5 => ResponseWanted.WantedLevel_5, 
			6 => ResponseWanted.WantedLevel_6, 
			7 => ResponseWanted.WantedLevel_7, 
			8 => ResponseWanted.WantedLevel_8, 
			9 => ResponseWanted.WantedLevel_9, 
			10 => ResponseWanted.WantedLevel_10, 
			_ => ResponseWanted.WantedLevel_Clear, 
		};
	}

	public static ResponseFlags GetResponseFlags(Vector3 vLocation, Ped pTarget = null)
	{
		ResponseFlags rFlags = ResponseFlags.Default;
		float fMinZ = vLocation.ApproxBottomZ();
		if (vLocation.Z < fMinZ && Water.GetWaterLevelNoWaves(new Vector3(vLocation.X, vLocation.Y, fMinZ), out var fWaterHeight))
		{
			float num = fWaterHeight - vLocation.Z;
			if (num > 5f)
			{
				rFlags.Height = ResponseHeight.Sub;
			}
			if (num > 50f)
			{
				rFlags.Height = ResponseHeight.Deep;
			}
		}
		if (!pTarget.IsUsable())
		{
			return rFlags;
		}
		Vehicle pTargetVehicle = pTarget.CurrentVehicle;
		if (!pTargetVehicle.IsUsable())
		{
			return rFlags;
		}
		VehicleType eVehicleType = pTargetVehicle.Type;
		switch (eVehicleType)
		{
		case VehicleType.Plane:
			rFlags.Speed = ResponseSpeed.Plane;
			break;
		case VehicleType.Helicopter:
		case VehicleType.Blimp:
			rFlags.Speed = ResponseSpeed.Helicopter;
			break;
		default:
			if (pTargetVehicle.Speed > HighspeedPursuitSpeedRequired / 2.236936f)
			{
				rFlags.Speed = ResponseSpeed.VeryFast;
			}
			break;
		}
		Model pVehicleModel = pTargetVehicle.Model;
		if (pVehicleModel.IsVehicleType(VehicleClassType.Tank) || pVehicleModel.IsVehicleType(VehicleClassType.TankAmphibious))
		{
			rFlags.Weight = ResponseWeight.SuperHeavy;
		}
		else if (pVehicleModel.IsVehicleType(VehicleClassType.Heavy) || pVehicleModel.IsVehicleType(VehicleClassType.Ground) || pVehicleModel.IsVehicleType(VehicleClassType.Chopper) || pVehicleModel.IsVehicleType(VehicleClassType.Plane) || pVehicleModel.IsVehicleType(VehicleClassType.ArmedSub) || pVehicleModel.IsVehicleType(VehicleClassType.ArmedBoat))
		{
			rFlags.Weight = ResponseWeight.Heavy;
		}
		if (pTargetVehicle.IsInAir)
		{
			if (eVehicleType == VehicleType.Plane || (uint)(eVehicleType - 8) <= 1u)
			{
				rFlags.Height = ResponseHeight.Air;
			}
			float num2 = vLocation.ApproxHeight();
			if (num2 > 5f)
			{
				rFlags.Height = ResponseHeight.Air;
			}
			if (num2 > 100f)
			{
				rFlags.Height = ResponseHeight.High;
			}
		}
		return rFlags;
	}

	public static int GetGlobalCapForWantedLevel(int iWantedLevel)
	{
		ResponseWanted eResponseWanted = GetResponseWanted(Math.Max(Math.Min(iWantedLevel, 10), 0));
		return GlobalMaxVehicles[eResponseWanted];
	}
}
