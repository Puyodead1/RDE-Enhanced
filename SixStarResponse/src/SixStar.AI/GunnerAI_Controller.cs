using System.Collections.Generic;
using System.Linq;
using GTA;
using SixStar.AI.Definitions;
using SixStar.Objects;

namespace SixStar.AI;

[ScriptAttributes(NoDefaultInstance = true)]
public class GunnerAI_Controller : AI_Controller
{
	private class GunnerVehicleAI : VehicleAI
	{
		protected readonly VehicleSpawnInfo VehicleInfo;

		public new static bool DebugAI { private get; set; }

		protected override bool Debug
		{
			get
			{
				if (!base.Debug)
				{
					return DebugAI;
				}
				return true;
			}
		}

		protected override string Name => "GunnerVehicle";

		protected override int DefaultStateFSM => -1;

		protected override int TimeBetweenAIUpdates => 0;

		protected override bool BeginTaskImmediately => true;

		public GunnerVehicleAI(Vehicle vehicle, VehicleSpawnInfo vInfo)
			: base(vehicle)
		{
			VehicleInfo = vInfo;
		}

		protected override FSM_Return ProcessPreFSM()
		{
			if (!base.Vehicle.IsUsable())
			{
				Log.Write(Log.Level.VERBOSE, this, "Vehicle is no longer usable!");
				return FSM_Return.Quit;
			}
			return FSM_Return.Continue;
		}

		protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
		{
			List<VehicleSeat> gunnerSeats = VehicleInfo.GunnerSeats;
			if (gunnerSeats != null && gunnerSeats.Count > 0)
			{
				foreach (VehicleSeat eSeat in VehicleInfo.GunnerSeats)
				{
					Ped pTurretPed = base.Vehicle.GetPedOnSeat(eSeat);
					if (pTurretPed.IsHealthy() && pTurretPed.IsSittingInVehicle(base.Vehicle) && !AIGunnerEntities.ContainsKey(pTurretPed))
					{
						LaunchPedAI(pTurretPed, new GunnerPedAI(pTurretPed, base.Vehicle, eSeat, VehicleInfo.GunnerFiringPattern, VehicleInfo.GunnerAccuracy, VehicleInfo.GunnerShootRate));
						Log.Write(Log.Level.INFO, this, $"Registered Ped [{pTurretPed.Handle}] to Gunner AI");
					}
				}
			}
			return FSM_Return.Continue;
		}
	}

	private class GunnerPedAI : PedAI
	{
		protected enum Task
		{
			Default,
			Combat,
			WaitAtRoadblock
		}

		private readonly Vehicle Vehicle;

		private readonly VehicleSeat TurretSeat;

		private readonly int Accuracy;

		private readonly int ShootRate;

		private readonly int SeeingRange;

		private readonly FiringPattern GunnerFiringPattern;

		private readonly FiringPattern OriginalFiringPattern;

		public new static bool DebugAI { private get; set; }

		protected override bool Debug
		{
			get
			{
				if (!base.Debug)
				{
					return DebugAI;
				}
				return true;
			}
		}

		protected override string Name => "Gunner";

		protected override int DefaultStateFSM => 0;

		protected Task State
		{
			get
			{
				return (Task)base.StateFSM;
			}
			set
			{
				SetStateFSM((int)value);
			}
		}

		protected override int TimeBetweenAIUpdates => 0;

		protected override bool BeginTaskImmediately => true;

		public GunnerPedAI(Ped ped, Vehicle vehicle, VehicleSeat seat, FiringPattern pattern = FiringPattern.FullAuto, int accuracy = 8, int shootrate = 100, int seeingrange = 90)
			: base(ped)
		{
			Vehicle = vehicle;
			TurretSeat = seat;
			Accuracy = accuracy;
			ShootRate = shootrate;
			SeeingRange = seeingrange;
			GunnerFiringPattern = pattern;
			OriginalFiringPattern = ped.FiringPattern;
			ped.FiringPattern = GunnerFiringPattern;
		}

		private void ResetCombatParameters()
		{
			base.Ped.GetIntelligence()?.UnblockCopVariablesUpdate();
		}

		private void ApplyCombatParameters()
		{
			base.Ped.Accuracy = Accuracy;
			base.Ped.ShootRate = ShootRate;
			base.Ped.SeeingRange = SeeingRange;
			base.Ped.SetCombatAttribute(CombatAttributes.CanLeaveVehicle, activeSkill: false);
			base.Ped.GetIntelligence()?.BlockCopVariablesUpdate();
		}

		private Task ChooseNextState()
		{
			if (!Vehicle.GetConfigFlag(VehicleConfigFlags.IsInRoadBlock))
			{
				return Task.Default;
			}
			if (base.Ped.IsInCombat)
			{
				return Task.Combat;
			}
			if (base.Ped.GetIntelligence()?.GetOrder() is CPoliceOrder { PoliceDispatchOrder: CPoliceOrder.OrderType.PO_WANTED_WAIT_AT_ROAD_BLOCK })
			{
				return Task.WaitAtRoadblock;
			}
			return Task.Default;
		}

		protected override FSM_Return ProcessPreFSM()
		{
			if (!base.Ped.IsHealthy())
			{
				if (base.Ped.IsUsable())
				{
					ResetCombatParameters();
					base.Ped.FiringPattern = OriginalFiringPattern;
				}
				Log.Write(Log.Level.VERBOSE, this, "Ped is dead or no longer exists!");
				return FSM_Return.Quit;
			}
			if (!base.Ped.IsSittingInVehicle(Vehicle) || base.Ped.SeatIndex != TurretSeat)
			{
				ResetCombatParameters();
				base.Ped.FiringPattern = OriginalFiringPattern;
				Log.Write(Log.Level.VERBOSE, this, "Ped is no longer sitting in a gunner seat!");
				return FSM_Return.Quit;
			}
			return FSM_Return.Continue;
		}

		protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
		{
			switch ((Task)iCurrentState)
			{
			case Task.Default:
				if (eStateEvent == FSM_Event.OnUpdate)
				{
					State = ChooseNextState();
				}
				break;
			case Task.Combat:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					ApplyCombatParameters();
					break;
				case FSM_Event.OnUpdate:
					State = ChooseNextState();
					break;
				case FSM_Event.OnExit:
					ResetCombatParameters();
					break;
				}
				break;
			case Task.WaitAtRoadblock:
				switch (eStateEvent)
				{
				case FSM_Event.OnEnter:
					Vehicle.SetTurretTarget(Me.Position, -1, snapToPosition: true);
					break;
				case FSM_Event.OnUpdate:
					State = ChooseNextState();
					break;
				}
				break;
			}
			return FSM_Return.Continue;
		}
	}

	private static GunnerAI_Controller Instance;

	private static readonly Dictionary<Entity, IEntityAI> AIGunnerEntities = new Dictionary<Entity, IEntityAI>();

	protected override string Model => "Gunner";

	protected override List<IEntityAI> Entities => AIGunnerEntities.Values.ToList();

	public static bool LaunchVehicleAI(Vehicle vehicle, VehicleSpawnInfo vinfo)
	{
		if (!vehicle.IsUsable())
		{
			return false;
		}
		if (AIGunnerEntities.ContainsKey(vehicle))
		{
			return false;
		}
		AIGunnerEntities[vehicle] = new GunnerVehicleAI(vehicle, vinfo);
		Instance = Instance ?? Script.InstantiateScript<GunnerAI_Controller>();
		Instance?.Resume();
		Log.Write(Log.Level.INFO, "GunnerAI", $"Registered Vehicle {vehicle.Handle} to Gunner AI");
		return true;
	}

	private static bool LaunchPedAI(Ped ped, GunnerPedAI ai)
	{
		if (!ped.IsHealthy())
		{
			return false;
		}
		if (AIGunnerEntities.ContainsKey(ped))
		{
			return false;
		}
		AIGunnerEntities[ped] = ai;
		Instance = Instance ?? Script.InstantiateScript<GunnerAI_Controller>();
		Instance?.Resume();
		return true;
	}
}
