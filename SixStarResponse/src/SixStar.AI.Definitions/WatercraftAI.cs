using System.Linq;
using GTA;
using SixStar.Enums;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public abstract class WatercraftAI : SSRVehicleAI
{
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

	protected override string Name => "Watercraft";

	protected virtual ResponseHeight WatercraftFleeFlags => ResponseHeight.Regular;

	protected WatercraftAI(Ped driver, Vehicle vehicle, VehicleAIInfo data, Spawned s = null)
		: base(driver, vehicle, data, s)
	{
	}

	private bool ShouldFleeDueToPlayerUnreachable()
	{
		Spawned spawned = Spawned;
		if (spawned != null && spawned.Options.IgnoreAllDispatchRules)
		{
			return false;
		}
		if (Spawned?.Lvg == null)
		{
			return false;
		}
		if (SixStarResponse.ActiveDispatch.WantedResponse.PoliceDispatch == null)
		{
			return false;
		}
		if (!Me.IsWanted)
		{
			return false;
		}
		int iCurrentTime = Time.Current;
		if (iCurrentTime <= Spawned.CreateAt + 60000)
		{
			return false;
		}
		if (iCurrentTime <= SixStarResponse.ActiveDispatch.CurrentTime + 20000)
		{
			return false;
		}
		if (SixStarResponse.ActiveDispatch.WantedResponse.PoliceDispatch.Values.Contains(Spawned.Lvg))
		{
			return false;
		}
		Ped pPlayerPed = Me.Ped;
		CSingleTargetInfo pBestTargetInfo = base.Driver.GetTargetting()?.BestTarget;
		if (pBestTargetInfo != null)
		{
			if (pBestTargetInfo.EntityAddress != pPlayerPed.MemoryAddress)
			{
				return false;
			}
			if (pBestTargetInfo.BlockedTimer <= 5f)
			{
				return false;
			}
		}
		if ((SixStarResponse.ActiveDispatch.Flags.Height & WatercraftFleeFlags) == 0 && pPlayerPed.IsInOrAroundWater())
		{
			return false;
		}
		LastFleeFromCombatReason = "Target is unreachable";
		return true;
	}

	protected override bool ShouldFleeFromCombat()
	{
		return base.ShouldFleeFromCombat();
	}

	protected override bool ShouldFleeDueToResponseType(ResponseFlags flags)
	{
		LastFleeFromCombatReason = string.Empty;
		return false;
	}
}
