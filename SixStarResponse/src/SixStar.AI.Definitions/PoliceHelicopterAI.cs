using GTA;
using GTA.Chrono;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class PoliceHelicopterAI : HelicopterAI
{
	private readonly bool HasSearchlight;

	private bool SearchLightActive;

	private Ped SearchLightTarget;

	private TaskType HeliCombatTask;

	private bool HadClearLOSLastTick;

	internal static int RefuelTimeInterval = 180;

	protected readonly int RefuelTimer;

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

	protected override string Name => "PoliceHelicopter";

	protected override int FlareSetPerCountermeasure => 0;

	protected virtual float TimeToInvalidateInjuredTargetOverride => 30f;

	protected virtual DispatchType OrderDispatchTypeOverride => DispatchType.DT_PoliceHelicopter;

	protected bool AllowedDrivebys { get; private set; }

	public PoliceHelicopterAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
		RefuelTimer = Time.Current;
		HasSearchlight = base.Vehicle.HasSearchLight();
		Spawned spawned = Spawned;
		AllowedDrivebys = spawned != null && spawned.Incident?.DriveBysAuthorizedHeli == true;
		base.Driver?.SetCombatFloatAttribute(CombatFloatAttributes.TimeToInvalidateInjuredTarget, TimeToInvalidateInjuredTargetOverride);
	}

	private bool ShouldUseSearchlight()
	{
		if (Dispose)
		{
			return false;
		}
		if (!HasSearchlight)
		{
			return false;
		}
		if (!base.Driver.IsInCombat)
		{
			return false;
		}
		if (GameClock.Now.IsDayTime())
		{
			return false;
		}
		if (Me.IsWanted)
		{
			return false;
		}
		Ped pTarget = base.Driver.GetBestCombatTarget();
		if (!pTarget.IsUsable())
		{
			return false;
		}
		bool bHasClearLOS = base.Driver.CanSeeTargetInCombat(pTarget);
		bool bHadClearLOSLastFrame = HadClearLOSLastTick;
		HadClearLOSLastTick = bHasClearLOS;
		if (!bHasClearLOS && !bHadClearLOSLastFrame)
		{
			return false;
		}
		if (base.Vehicle.Position.Z < pTarget.Position.Z)
		{
			return false;
		}
		if (!base.Driver.IsMountedWeaponTaskRunning())
		{
			return false;
		}
		if (!base.Driver.IsTaskActive(TaskType.CTaskHeliCombat))
		{
			return false;
		}
		return true;
	}

	private void ProcessSearchlight()
	{
		bool bUseLight = ShouldUseSearchlight();
		if (SearchLightActive != bUseLight)
		{
			if (bUseLight)
			{
				base.Vehicle.ForceSearchLightOn();
			}
			else
			{
				base.Vehicle.IsSearchLightOn = false;
			}
			SearchLightActive = bUseLight;
		}
		if (SearchLightActive)
		{
			TaskType task = TaskType.CTaskHelicopterStrafe;
			if (base.Driver.IsTaskActive(TaskType.CTaskHeliChase))
			{
				task = TaskType.CTaskHeliChase;
			}
			Ped pTarget = base.Driver.GetBestCombatTarget();
			if (SearchLightTarget != pTarget || HeliCombatTask != task)
			{
				base.Driver.SetMountedWeaponTarget(pTarget, 2);
				SearchLightTarget = pTarget;
				HeliCombatTask = task;
			}
		}
		else
		{
			SearchLightTarget = null;
			HeliCombatTask = TaskType.MaxTaskType;
		}
	}

	protected override bool ShouldFleeFromCombat()
	{
		if (RefuelTimeInterval >= 0 && Time.Current > RefuelTimer + RefuelTimeInterval * 1000)
		{
			LastFleeFromCombatReason = "Refuel timer has expired";
			return true;
		}
		if (!HelicopterAI.DoesHeliHaveAlivePassengers(base.Vehicle))
		{
			LastFleeFromCombatReason = "All Helicopter Gunners are no existant/dead";
			return true;
		}
		return base.ShouldFleeFromCombat();
	}

	protected override FSM_Return ProcessPostFSM()
	{
		ProcessSearchlight();
		if (!AllowedDrivebys)
		{
			Spawned spawned = Spawned;
			if (spawned != null && spawned.Incident?.DriveBysAuthorizedHeli == true)
			{
				Ped[] passengers = base.Vehicle.Passengers;
				foreach (Ped ped in passengers)
				{
					if (ped.IsHealthy() && ped.IsLawEnforcement())
					{
						ped.SetCombatAttribute(CombatAttributes.CanDoDrivebys, activeSkill: true);
					}
				}
				AllowedDrivebys = true;
			}
		}
		return base.ProcessPostFSM();
	}

	public override void CreateOrdersForPedsInsideVehicle()
	{
		foreach (Ped ped in base.Vehicle.GetOccupants())
		{
			if (ped.IsHealthy())
			{
				ped.SetAsLawEnforcement(PedType.Swat, bForced: true);
				ped.SetLawEnforcementOrder(bIgnoreVehicleCheck: true);
				if (ped.GetIntelligence()?.GetOrder() is CSwatOrder order)
				{
					order.DispatchType = OrderDispatchTypeOverride;
					order.StagingLocation = Me.WantedSearchCenterPosition;
				}
			}
		}
	}
}
