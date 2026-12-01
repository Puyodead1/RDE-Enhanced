using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.Objects;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class VehicleAI_Controller : AI_Controller
{
	private static VehicleAI_Controller Instance;

	protected static readonly VehicleAIInfo DefaultGround = new VehicleAIInfo(0, VehicleAIType.Ground);

	protected static readonly VehicleAIInfo DefaultHeli = new VehicleAIInfo(0, VehicleAIType.Helicopter);

	protected static readonly VehicleAIInfo DefaultAtkHeli = new VehicleAIInfo(0, VehicleAIType.AttackHelicopter);

	protected static readonly VehicleAIInfo DefaultPolHeli = new VehicleAIInfo(0, VehicleAIType.PoliceHelicopter);

	protected static readonly VehicleAIInfo DefaultSwatHeli = new VehicleAIInfo(0, VehicleAIType.SwatHelicopter);

	protected static readonly VehicleAIInfo DefaultJet = new VehicleAIInfo(0, VehicleAIType.Jet);

	protected static readonly VehicleAIInfo DefaultSub = new VehicleAIInfo(0, VehicleAIType.Sub);

	protected static readonly VehicleAIInfo DefaultBoat = new VehicleAIInfo(0, VehicleAIType.Boat);

	protected static readonly VehicleAIInfo DefaultAtkBoat = new VehicleAIInfo(0, VehicleAIType.BoatArmed);

	private const int DefaultTimeBetweenAIUpdates = 1000;

	protected override string Model => "Vehicle";

	protected override List<IEntityAI> Entities => AI_Controller.AIEntities.Values.Where((IEntityAI ai) => ai.Entity is Vehicle && ShouldUpdateAI(ai)).ToList();

	protected virtual bool ShouldUpdateAI(IEntityAI ai)
	{
		return !(ai is SSRVehicleAI);
	}

	public static bool LaunchAI(Vehicle vehicle, IEntityAI ai)
	{
		if (AI_Controller.AIEntities.ContainsKey(vehicle))
		{
			return false;
		}
		AI_Controller.AIEntities[vehicle] = ai;
		Instance = Instance ?? Script.InstantiateScript<VehicleAI_Controller>();
		Instance?.Resume();
		return true;
	}

	public static bool LaunchAI(Vehicle vehicle, VehicleAIInfo thisAiData, Spawned s = null)
	{
		if (!vehicle.IsAlive())
		{
			return false;
		}
		Ped driver = vehicle.Driver;
		if (!driver.IsHealthy() || driver == Me.Ped || !driver.IsLawEnforcement())
		{
			return false;
		}
		bool spawnedIn = s != null;
		if (spawnedIn && s.AIVehicle && !s.AIManager.Dispose)
		{
			return false;
		}
		if (AI_Controller.AIEntities.ContainsKey(vehicle))
		{
			return false;
		}
		string script = (spawnedIn ? "AI" : "AmbientAI");
		Log.Write(Log.Level.DEBUG, script + "Script", $"Adding {vehicle.DisplayName} [{vehicle.Handle}] to {script} queue.");
		try
		{
			IEntityAI aiVehicle;
			switch (thisAiData.Type)
			{
			case VehicleAIType.Hunter:
				aiVehicle = new HunterAI(driver, vehicle, thisAiData, s);
				HunterAI_Controller.Instance = HunterAI_Controller.Instance ?? Script.InstantiateScript<HunterAI_Controller>();
				HunterAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Buzzard:
				aiVehicle = new BuzzardAI(driver, vehicle, thisAiData, s);
				BuzzardAI_Controller.Instance = BuzzardAI_Controller.Instance ?? Script.InstantiateScript<BuzzardAI_Controller>();
				BuzzardAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Valkyrie:
				aiVehicle = new ValkyrieAI(driver, vehicle, thisAiData, s);
				ValkyrieAI_Controller.Instance = ValkyrieAI_Controller.Instance ?? Script.InstantiateScript<ValkyrieAI_Controller>();
				ValkyrieAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.APC:
				aiVehicle = new ApcAI(driver, vehicle, thisAiData, s);
				ApcAI_Controller.Instance = ApcAI_Controller.Instance ?? Script.InstantiateScript<ApcAI_Controller>();
				ApcAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Hydra:
				aiVehicle = new HydraAI(driver, vehicle, thisAiData, s);
				HydraAI_Controller.Instance = HydraAI_Controller.Instance ?? Script.InstantiateScript<HydraAI_Controller>();
				HydraAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Lazer:
				aiVehicle = new LazerAI(driver, vehicle, thisAiData, s);
				LazerAI_Controller.Instance = LazerAI_Controller.Instance ?? Script.InstantiateScript<LazerAI_Controller>();
				LazerAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Tank:
				aiVehicle = new TankAI(driver, vehicle, thisAiData, s);
				RhinoAI_Controller.Instance = RhinoAI_Controller.Instance ?? Script.InstantiateScript<RhinoAI_Controller>();
				RhinoAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Ground:
			case VehicleAIType.Guncar:
				aiVehicle = new GroundAI(driver, vehicle, thisAiData, s);
				GroundAI_Controller.Instance = GroundAI_Controller.Instance ?? Script.InstantiateScript<GroundAI_Controller>();
				GroundAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Jet:
				aiVehicle = new JetAI(driver, vehicle, thisAiData, s);
				JetAI_Controller.Instance = JetAI_Controller.Instance ?? Script.InstantiateScript<JetAI_Controller>();
				JetAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Helicopter:
				aiVehicle = new HelicopterAI(driver, vehicle, thisAiData, s);
				HelicopterAI_Controller.Instance = HelicopterAI_Controller.Instance ?? Script.InstantiateScript<HelicopterAI_Controller>();
				HelicopterAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.AttackHelicopter:
				aiVehicle = new AttackHelicopterAI(driver, vehicle, thisAiData, s);
				HelicopterAI_Controller.Instance = HelicopterAI_Controller.Instance ?? Script.InstantiateScript<HelicopterAI_Controller>();
				HelicopterAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.PoliceHelicopter:
				aiVehicle = new PoliceHelicopterAI(driver, vehicle, thisAiData, s);
				HelicopterAI_Controller.Instance = HelicopterAI_Controller.Instance ?? Script.InstantiateScript<HelicopterAI_Controller>();
				HelicopterAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.SwatHelicopter:
				aiVehicle = new SwatHelicopterAI(driver, vehicle, thisAiData, s);
				HelicopterAI_Controller.Instance = HelicopterAI_Controller.Instance ?? Script.InstantiateScript<HelicopterAI_Controller>();
				HelicopterAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Sub:
				aiVehicle = new SubmarineAI(driver, vehicle, thisAiData, s);
				SubmarineAI_Controller.Instance = SubmarineAI_Controller.Instance ?? Script.InstantiateScript<SubmarineAI_Controller>();
				SubmarineAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.SubArmed:
				aiVehicle = new ArmedSubAI(driver, vehicle, thisAiData, s);
				ArmedSubAI_Controller.Instance = ArmedSubAI_Controller.Instance ?? Script.InstantiateScript<ArmedSubAI_Controller>();
				ArmedSubAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Boat:
				aiVehicle = new BoatAI(driver, vehicle, thisAiData, s);
				BoatAI_Controller.Instance = BoatAI_Controller.Instance ?? Script.InstantiateScript<BoatAI_Controller>();
				BoatAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.BoatArmed:
				aiVehicle = new ArmedBoatAI(driver, vehicle, thisAiData, s);
				ArmedBoatAI_Controller.Instance = ArmedBoatAI_Controller.Instance ?? Script.InstantiateScript<ArmedBoatAI_Controller>();
				ArmedBoatAI_Controller.Instance?.Resume();
				break;
			case VehicleAIType.Paratrooper:
				aiVehicle = new ArmyHelicopterAI(driver, vehicle, thisAiData, s);
				HelicopterAI_Controller.Instance = HelicopterAI_Controller.Instance ?? Script.InstantiateScript<HelicopterAI_Controller>();
				HelicopterAI_Controller.Instance?.Resume();
				break;
			default:
				Log.Write(print: true, Log.Level.ERROR, script + "Script", vehicle.DisplayName + " was not added to " + script + " Queue because it doesn't match an AI Type!");
				return false;
			}
			if (spawnedIn)
			{
				s.AIManager = aiVehicle;
			}
			AI_Controller.AIEntities.Add(vehicle, aiVehicle);
			Log.Write(print: true, Log.Level.INFO, script + "Script", $"{vehicle.DisplayName} [{vehicle.Handle}] added to {script} Queue sucessfully");
			return true;
		}
		catch (Exception text)
		{
			Log.Write(print: true, Log.Level.ERROR, script + "Script", script + " Failed to add queue item " + vehicle.DisplayName + ". See log for details...");
			Log.Write(Log.Level.ERROR, script + "Script", text);
		}
		return false;
	}

	public static int GetUpdateInterval(VehicleAIType type)
	{
		switch (type)
		{
		case VehicleAIType.Hunter:
			HunterAI_Controller.AIInterval = HunterAI_Controller.AIInterval ?? GetUpdateInterval(HunterAI_Controller.ControllerName);
			return HunterAI_Controller.AIInterval.Value;
		case VehicleAIType.Buzzard:
			BuzzardAI_Controller.AIInterval = BuzzardAI_Controller.AIInterval ?? GetUpdateInterval(BuzzardAI_Controller.ControllerName);
			return BuzzardAI_Controller.AIInterval.Value;
		case VehicleAIType.Valkyrie:
			ValkyrieAI_Controller.AIInterval = ValkyrieAI_Controller.AIInterval ?? GetUpdateInterval(ValkyrieAI_Controller.ControllerName);
			return ValkyrieAI_Controller.AIInterval.Value;
		case VehicleAIType.APC:
			ApcAI_Controller.AIInterval = ApcAI_Controller.AIInterval ?? GetUpdateInterval(ApcAI_Controller.ControllerName);
			return ApcAI_Controller.AIInterval.Value;
		case VehicleAIType.Hydra:
			HydraAI_Controller.AIInterval = HydraAI_Controller.AIInterval ?? GetUpdateInterval(HydraAI_Controller.ControllerName);
			return HydraAI_Controller.AIInterval.Value;
		case VehicleAIType.Lazer:
			LazerAI_Controller.AIInterval = LazerAI_Controller.AIInterval ?? GetUpdateInterval(LazerAI_Controller.ControllerName);
			return LazerAI_Controller.AIInterval.Value;
		case VehicleAIType.Tank:
			RhinoAI_Controller.AIInterval = RhinoAI_Controller.AIInterval ?? GetUpdateInterval(RhinoAI_Controller.ControllerName);
			return RhinoAI_Controller.AIInterval.Value;
		case VehicleAIType.Ground:
		case VehicleAIType.Guncar:
			GroundAI_Controller.AIInterval = GroundAI_Controller.AIInterval ?? GetUpdateInterval(GroundAI_Controller.ControllerName);
			return GroundAI_Controller.AIInterval.Value;
		case VehicleAIType.Jet:
			JetAI_Controller.AIInterval = JetAI_Controller.AIInterval ?? GetUpdateInterval(JetAI_Controller.ControllerName);
			return JetAI_Controller.AIInterval.Value;
		case VehicleAIType.Helicopter:
		case VehicleAIType.AttackHelicopter:
			HelicopterAI_Controller.AIInterval = HelicopterAI_Controller.AIInterval ?? GetUpdateInterval(HelicopterAI_Controller.ControllerName);
			return HelicopterAI_Controller.AIInterval.Value;
		case VehicleAIType.Sub:
			SubmarineAI_Controller.AIInterval = SubmarineAI_Controller.AIInterval ?? GetUpdateInterval(SubmarineAI_Controller.ControllerName);
			return SubmarineAI_Controller.AIInterval.Value;
		case VehicleAIType.SubArmed:
			ArmedSubAI_Controller.AIInterval = ArmedSubAI_Controller.AIInterval ?? GetUpdateInterval(ArmedSubAI_Controller.ControllerName);
			return ArmedSubAI_Controller.AIInterval.Value;
		case VehicleAIType.Boat:
			BoatAI_Controller.AIInterval = BoatAI_Controller.AIInterval ?? GetUpdateInterval(BoatAI_Controller.ControllerName);
			return BoatAI_Controller.AIInterval.Value;
		case VehicleAIType.BoatArmed:
			ArmedBoatAI_Controller.AIInterval = ArmedBoatAI_Controller.AIInterval ?? GetUpdateInterval(ArmedBoatAI_Controller.ControllerName);
			return ArmedBoatAI_Controller.AIInterval.Value;
		default:
			return 1000;
		}
	}

	protected static int GetUpdateInterval(string model)
	{
		if (Storage.AIScriptIntervals.TryGetValue(model, out var interval))
		{
			return interval;
		}
		return 1000;
	}

	public static bool TryGetDefaultAI(Spawned s, out VehicleAIInfo thisAiData)
	{
		switch (s.IncidentSpawnType)
		{
		case Incident.SpawnType.PoliceHelicopter:
			thisAiData = DefaultPolHeli;
			return true;
		case Incident.SpawnType.SwatHelicopter:
			thisAiData = DefaultSwatHeli;
			return true;
		default:
			return TryGetDefaultAI(s.Vehicle, out thisAiData);
		}
	}

	private static bool TryGetDefaultAI(Vehicle vehicle, out VehicleAIInfo thisAiData)
	{
		switch (vehicle.Type)
		{
		case VehicleType.Automobile:
		case VehicleType.AmphibiousAutomobile:
			thisAiData = DefaultGround;
			return vehicle.Model.IsTank;
		case VehicleType.Boat:
			if (ShouldUseAttackTask(vehicle))
			{
				thisAiData = DefaultAtkBoat;
				return true;
			}
			thisAiData = DefaultBoat;
			return true;
		case VehicleType.Helicopter:
		case VehicleType.Blimp:
		case VehicleType.Autogyro:
			if (ShouldUseAttackTask(vehicle))
			{
				thisAiData = DefaultAtkHeli;
				return true;
			}
			thisAiData = DefaultHeli;
			return true;
		case VehicleType.Plane:
			thisAiData = DefaultJet;
			return true;
		case VehicleType.Submarine:
			thisAiData = DefaultSub;
			return true;
		default:
			thisAiData = default(VehicleAIInfo);
			return false;
		}
	}

	private static bool ShouldUseAttackTask(Vehicle pVehicle)
	{
		if (!pVehicle.Driver.IsHealthy())
		{
			return false;
		}
		VehicleWeaponHandlingData pWeaponData = pVehicle.HandlingData.VehicleWeaponHandlingData;
		if (pWeaponData == null)
		{
			return false;
		}
		bool bHasWeapons = false;
		VehicleWeaponHash[] pAllWeapons = pWeaponData.WeaponHash;
		VehicleSeat[] pWeaponSeats = pWeaponData.WeaponSeats;
		for (int i = 0; i < pAllWeapons.Length; i++)
		{
			if (pAllWeapons[i].IsLetalWeapon() && pWeaponSeats[i] == VehicleSeat.Driver)
			{
				bHasWeapons = true;
				break;
			}
		}
		if (!bHasWeapons)
		{
			return false;
		}
		return true;
	}
}
