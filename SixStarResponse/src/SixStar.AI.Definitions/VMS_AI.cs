using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using SixStar.Objects;

namespace SixStar.AI.Definitions;

public class VMS_AI : VehicleAI
{
	protected enum VehicleTask
	{
		None = -1,
		StreamAssets,
		Functional,
		NonFunctional,
		Destroyed
	}

	private static readonly ParticleEffectAsset CoreVFX = new ParticleEffectAsset("core");

	private const int NonFunctionalHPThreshold = 800;

	private const int DefaultModSlotsNum = 2;

	private const int SwitchInterval = 2;

	private readonly List<int> ModSlots;

	private int NextSlotTimer;

	private int CurrentSlotIndex;

	protected override int DefaultStateFSM => -1;

	protected VehicleTask State
	{
		get
		{
			return (VehicleTask)base.StateFSM;
		}
		set
		{
			SetStateFSM((int)value);
		}
	}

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

	protected override string Name => "VMS";

	protected override int TimeBetweenAIUpdates => 0;

	public VMS_AI(Vehicle vehicle, VMSInfo vmsInfo, string agency, int numSlots = 2)
		: base(vehicle)
	{
		base.Vehicle.Mods.InstallModKit();
		base.Vehicle.SetExplodesOnHighDamage(toggle: false);
		base.Vehicle.Doors[VehicleDoorIndex.Trunk].Open();
		base.Vehicle.OpenBombBay();
		ModSlots = ChooseSlotList(vmsInfo, numSlots, agency);
	}

	private static List<int> ChooseSlotList(VMSInfo vmsInfo, int slotNum, string agency)
	{
		int[] slots = new int[slotNum];
		int randomNumber = RandomNumber.Get(0, 100);
		for (int i = 0; i < slotNum; Log.Write(Log.Level.DEBUG, "VMS Selection", $"VMS Message Slot {i + 1}: {slots[i]}"), i++)
		{
			bool primarySlotType = i % 2 == 0;
			if (randomNumber < 50)
			{
				if (primarySlotType)
				{
					if (!string.IsNullOrEmpty(agency) && vmsInfo.MilitaryWarnings.SpecificAgency == agency)
					{
						slots[i] = vmsInfo.MilitaryWarnings.List.RandomElement();
					}
					else
					{
						slots[i] = vmsInfo.PublicWarnings.List.RandomElement();
					}
				}
				else
				{
					slots[i] = vmsInfo.LeaveAreaWarning.List.RandomElement();
				}
			}
			else if (primarySlotType)
			{
				slots[i] = vmsInfo.SurrenderTaunts.List.RandomElement();
			}
			else
			{
				slots[i] = vmsInfo.Taunts.List.RandomElement();
			}
			if (primarySlotType || randomNumber < 95)
			{
				continue;
			}
			if (!Me.Player.IsInvincible)
			{
				Vehicle vehicle = Me.Vehicle;
				if ((object)vehicle == null || !vehicle.IsInvincible)
				{
					if (string.IsNullOrEmpty(agency) || !RandomNumber.GetBool())
					{
						continue;
					}
					switch ((PedHash)Me.Ped.Model.Hash)
					{
					case PedHash.Franklin:
						if (vmsInfo.FranklinTaunts.SpecificAgency == agency)
						{
							slots[i] = vmsInfo.FranklinTaunts.List.RandomElement();
						}
						break;
					case PedHash.Michael:
						if (vmsInfo.MichaelTaunts.SpecificAgency == agency)
						{
							slots[i] = vmsInfo.MichaelTaunts.List.RandomElement();
						}
						break;
					case PedHash.Trevor:
						if (vmsInfo.TrevorTaunts.SpecificAgency == agency)
						{
							slots[i] = vmsInfo.TrevorTaunts.List.RandomElement();
						}
						break;
					}
					continue;
				}
			}
			slots[i] = vmsInfo.CheaterTaunts.List.RandomElement();
		}
		return slots.ToList();
	}

	private bool IsVehicleDestroyed()
	{
		return base.Vehicle.Health <= 0;
	}

	private bool IsVehicleNoLongerFunctional()
	{
		return base.Vehicle.Health < 800;
	}

	private void UpdateActiveDisplay()
	{
		base.Vehicle.Mods[VehicleModType.Livery].Index = ModSlots[CurrentSlotIndex];
		Log.Write(Log.Level.DEBUG, this, $"Current Mod Slot: {ModSlots[CurrentSlotIndex]} [{CurrentSlotIndex}]");
		NextSlotTimer = Time.FutureFromSeconds(2);
		CurrentSlotIndex = (CurrentSlotIndex + 1) % ModSlots.Count;
	}

	private VehicleTask ChooseFunctionalState()
	{
		if (IsVehicleNoLongerFunctional())
		{
			if (CoreVFX.IsLoaded)
			{
				return VehicleTask.NonFunctional;
			}
			return VehicleTask.StreamAssets;
		}
		return VehicleTask.Functional;
	}

	protected override FSM_Return ProcessPreFSM()
	{
		if (!base.Vehicle.IsUsable())
		{
			base.Vehicle.SetPopulationType(EntityPopulationType.RandomAmbient);
			Log.Write(Log.Level.VERBOSE, this, "VMS is no longer usable!");
			return FSM_Return.Quit;
		}
		return FSM_Return.Continue;
	}

	protected override FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		switch (State)
		{
		case VehicleTask.None:
			if (eStateEvent == FSM_Event.OnUpdate)
			{
				Start_OnUpdate();
			}
			break;
		case VehicleTask.StreamAssets:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				StreamAssets_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				StreamAssets_OnUpdate();
				break;
			}
			break;
		case VehicleTask.Functional:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Functional_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				Functional_OnUpdate();
				break;
			case FSM_Event.OnExit:
				Functional_OnExit();
				break;
			}
			break;
		case VehicleTask.NonFunctional:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				NonFunctional_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				NonFunctional_OnUpdate();
				break;
			}
			break;
		case VehicleTask.Destroyed:
			switch (eStateEvent)
			{
			case FSM_Event.OnEnter:
				Destroyed_OnEnter();
				break;
			case FSM_Event.OnUpdate:
				return FSM_Return.Quit;
			}
			break;
		}
		return FSM_Return.Continue;
	}

	private void Start_OnUpdate()
	{
		State = ChooseFunctionalState();
	}

	private void StreamAssets_OnEnter()
	{
		StreamingController.Request(CoreVFX);
		Log.Write(Log.Level.DEBUG, this, "Stream assets");
	}

	private void StreamAssets_OnUpdate()
	{
		if (CoreVFX.IsLoaded)
		{
			if (IsVehicleNoLongerFunctional())
			{
				State = VehicleTask.NonFunctional;
			}
			else
			{
				State = VehicleTask.Functional;
			}
		}
	}

	private void Functional_OnEnter()
	{
		UpdateActiveDisplay();
		Log.Write(Debug, Log.Level.DEBUG, this, "VMS is now functional!");
	}

	private void Functional_OnUpdate()
	{
		VehicleTask eNextState = ChooseFunctionalState();
		if (State != eNextState)
		{
			State = eNextState;
		}
		else if (Time.Current > NextSlotTimer)
		{
			UpdateActiveDisplay();
		}
	}

	private void Functional_OnExit()
	{
		base.Vehicle.Mods[VehicleModType.Livery].Index = 0;
	}

	private void NonFunctional_OnEnter()
	{
		if (!CoreVFX.IsLoaded)
		{
			State = VehicleTask.StreamAssets;
			return;
		}
		EntityBone bootBone = base.Vehicle.Bones["boot"];
		Vector3 rightVector = base.Vehicle.RightVector;
		World.CreateParticleEffectNonLooped(CoreVFX, "fire_ped_smoulder", bootBone, Vector3.RelativeTop / 2f, -rightVector, 2f);
		World.CreateParticleEffectNonLooped(CoreVFX, "ent_dst_elec_crackle", bootBone, Vector3.Zero, -rightVector, 2f);
		World.CreateParticleEffectNonLooped(CoreVFX, "ent_dst_elec_crackle", bootBone, Vector3.RelativeFront / 2f, -rightVector, 2f);
		World.CreateParticleEffectNonLooped(CoreVFX, "ent_dst_elec_crackle", bootBone, Vector3.RelativeBack / 2f, -rightVector, 2f);
		World.CreateParticleEffectNonLooped(CoreVFX, "ent_dst_electrical", bootBone, Vector3.Zero, rightVector, 2f);
		CoreVFX.RemoveResourceFromMemory();
		base.Vehicle.Mods[VehicleModType.Livery].Index = 0;
		Log.Write(Debug, Log.Level.DEBUG, this, "VMS is no longer functional!");
	}

	private void NonFunctional_OnUpdate()
	{
		if (IsVehicleDestroyed())
		{
			State = VehicleTask.Destroyed;
		}
	}

	private void Destroyed_OnEnter()
	{
		base.Vehicle.ShouldRenderScorched = true;
		base.Vehicle.Mods[VehicleModType.Livery].Index = 0;
		base.Vehicle.SetPopulationType(EntityPopulationType.RandomAmbient);
		World.AddExplosion(base.Vehicle.Position, ExplosionType.Car, 1f, 1f);
		Log.Write(Debug, Log.Level.DEBUG, this, "VMS is fully destroyed!");
	}
}
