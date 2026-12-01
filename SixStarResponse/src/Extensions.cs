using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml.Linq;
using GTA;
using GTA.Chrono;
using GTA.Math;
using GTA.Native;
using SixStar;
using SixStar.AI;
using SixStar.AI.Definitions;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

public static class Extensions
{
	public static bool IsUsable(this PoolObject obj)
	{
		return obj?.Exists() ?? false;
	}

	public static bool IsAlive(this Entity entity)
	{
		return entity?.IsAlive ?? false;
	}

	public static bool IsHealthy(this Ped ped)
	{
		if ((object)ped == null)
		{
			return false;
		}
		return !ped.IsInjured;
	}

	public static bool IsDeadOrDying(this Ped ped, bool checkMeleeDeathFlags = false)
	{
		if (ped == null)
		{
			return true;
		}
		return Native.Call<bool>(Hash.IS_PED_DEAD_OR_DYING, new InputArgument[2] { ped.Handle, checkMeleeDeathFlags });
	}

	public static void RemoveResourceFromMemory(this IScriptStreamingResource resource)
	{
		StreamingController.RemoveResource(resource);
	}

	public static void RemoveEntity(this Entity entity)
	{
		if (!(entity == null))
		{
			Log.Write(Log.Level.VERBOSE, "RemoveEntity", $"Removing entity {entity?.Handle} now");
			entity.SetPopulationType(EntityPopulationType.RandomAmbient);
			entity.DeleteEntity();
		}
	}

	public static void DeleteEntity(this Entity entity)
	{
		Log.Write(Log.Level.VERBOSE, "DeleteEntity", $"Deleting entity {entity?.Handle}");
		if (!entity.IsUsable())
		{
			Log.Write(Log.Level.VERBOSE, "DeleteEntity", $"Entity {entity?.Handle} is NOT USABLE");
			return;
		}
		if (entity is Ped p)
		{
			BlipManager.UntrackPedBlip(p);
		}
		if (entity is Vehicle v)
		{
			BlipManager.UntrackVehicleBlip(v);
			if (!v.IsEmpty())
			{
				foreach (Ped item in from x in v.GetOccupants()
					where x.PopulationType.IsRandom()
					select x)
				{
					item.DeleteEntity();
				}
			}
		}
		Native.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, entity, false, true);
		OutputArgument arg = new OutputArgument(entity);
		Native.Call(Hash.DELETE_ENTITY, arg);
	}

	public static void RemoveBlip(this Blip blip)
	{
		Log.Write(Log.Level.VERBOSE, "RemoveBlip", $"Deleting blip {blip?.Handle}");
		if (!blip.IsUsable())
		{
			Log.Write(Log.Level.VERBOSE, "RemoveBlip", $"Blip {blip?.Handle} is NOT USABLE");
			return;
		}
		OutputArgument arg = new OutputArgument(blip);
		Native.Call(Hash.REMOVE_BLIP, arg);
	}

	public static void DeleteImmediately(this Spawned spawned)
	{
		DeleteQueue.MoveToDeleteQueue(spawned, deleteNow: true);
	}

	public static bool IsPersistent(this EntityPopulationType type)
	{
		switch (type)
		{
		case EntityPopulationType.RandomPermanent:
		case EntityPopulationType.RandomPatrol:
		case EntityPopulationType.Permanent:
		case EntityPopulationType.Mission:
		case EntityPopulationType.Replay:
		case EntityPopulationType.Cache:
		case EntityPopulationType.Tool:
			return true;
		default:
			return false;
		}
	}

	public static bool IsRandom(this EntityPopulationType type, bool bNonPermanent = false)
	{
		switch (type)
		{
		case EntityPopulationType.RandomPermanent:
			return !bNonPermanent;
		case EntityPopulationType.RandomParked:
		case EntityPopulationType.RandomPatrol:
		case EntityPopulationType.RandomScenario:
		case EntityPopulationType.RandomAmbient:
			return true;
		default:
			return false;
		}
	}

	public static bool IsValidForEntityType(this EntityPopulationType type, EntityType entitytype)
	{
		switch (type)
		{
		case EntityPopulationType.RandomPermanent:
		case EntityPopulationType.RandomScenario:
		case EntityPopulationType.RandomAmbient:
		case EntityPopulationType.Mission:
			return true;
		case EntityPopulationType.RandomParked:
			return entitytype == EntityType.Vehicle;
		default:
			return false;
		}
	}

	public static bool SetPopulationType(this Entity entity, EntityPopulationType typeset, bool force = false, bool recomputetask = true)
	{
		if (force)
		{
			Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"Attempting to set PopulationType for this Entity: {entity?.Handle}.");
		}
		if (!entity.IsUsable())
		{
			Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"Entity [{entity?.Handle}] is NOT usable.");
			return false;
		}
		EntityType entitytype = entity.EntityType;
		if (force)
		{
			Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"Entity [{entity.Handle}] is a {entitytype}.");
		}
		if (!typeset.IsValidForEntityType(entitytype))
		{
			if (!force)
			{
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"Entity [{entity.Handle}] is a {entitytype}.");
			}
			Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{typeset} is not a valid PopulationType for {entitytype}.");
			return false;
		}
		EntityPopulationType typecurrent = entity.PopulationType;
		if (entitytype != EntityType.Ped)
		{
			typecurrent = (typecurrent.IsPersistent() ? EntityPopulationType.Mission : EntityPopulationType.RandomAmbient);
			typeset = (typeset.IsPersistent() ? EntityPopulationType.Mission : EntityPopulationType.RandomAmbient);
		}
		if ((force && entitytype == EntityType.Ped) || typecurrent != typeset)
		{
			if (entity is Ped ped)
			{
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] Current PopulationType is {typecurrent}.");
				if (force && typecurrent == EntityPopulationType.Mission)
				{
					ped.SetConfigFlag(PedConfigFlagToggles.KeepTasksAfterCleanUp, value: true);
					ped.Task.ClearAll();
					ped.IsPersistent = false;
					ped.SetConfigFlag(PedConfigFlagToggles.AllowMedicsToReviveMe, value: true);
					ped.SetConfigFlag(PedConfigFlagToggles.CanAttackNonWantedPlayerAsLaw, value: false);
					ped.SetConfigFlag(PedConfigFlagToggles.CanBeAgitated, value: true);
					ped.SetConfigFlag(PedConfigFlagToggles.CanPlayInCarIdles, value: true);
				}
				EntityPopulationType typeold = typecurrent;
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] Try to set this PopulationType: {typeset}.");
				entity.PopulationType = typeset;
				typecurrent = entity.PopulationType;
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] New PopulationType is now {typecurrent}.");
				if (ped.IsLawEnforcement())
				{
					ped.SetConfigFlag(PedConfigFlagToggles.DontAttackPlayerWithoutWantedLevel, typecurrent == EntityPopulationType.Mission);
				}
				if ((!force & recomputetask) && typecurrent.IsRandom() && typeold == EntityPopulationType.Mission && ped.IsHealthy())
				{
					ped.ResetDefaultTask();
				}
			}
			else
			{
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] Current Persistance status is {typecurrent.IsPersistent()}.");
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] Try to set Persistance to: {typeset.IsPersistent()}.");
				entity.IsPersistent = typeset.IsPersistent();
				typecurrent = entity.PopulationType;
				Log.Write(Log.Level.VERBOSE, "SetPopulationType", $"{entitytype} [{entity.Handle}] New Persistance status is now {typecurrent.IsPersistent()}.");
			}
		}
		typecurrent.IsPersistent();
		return true;
	}

	public static int ToHash(this string s)
	{
		return (int)StringHash.AtStringHashUtf8(s);
	}

	public static bool IsInZone(this string s, string z)
	{
		if (Storage.ResponseZones.TryGetValue(z.ToLowerInvariant(), out var zonelist))
		{
			return zonelist.Contains(s.ToLowerInvariant());
		}
		return false;
	}

	public static bool IsDrivingOnHighway(this Player player)
	{
		return Native.Call<bool>(Hash.GET_IS_PLAYER_DRIVING_ON_HIGHWAY, new InputArgument[1] { player.Handle });
	}

	public static bool IsDriving(this Ped ped)
	{
		return ped.SeatIndex == VehicleSeat.Driver;
	}

	public static VehicleSeat GetSeatIsTryingToEnter(this Ped ped)
	{
		return Native.Call<VehicleSeat>(Hash.GET_SEAT_PED_IS_TRYING_TO_ENTER, new InputArgument[1] { ped.Handle });
	}

	public static bool IsInOrAroundWater(this Ped pTarget)
	{
		Vector3 vPosition = pTarget.Position;
		if (vPosition.IsAroundWater())
		{
			return true;
		}
		if (!pTarget.IsInContactWithWater())
		{
			return false;
		}
		if (Dispatch.IsInsideWaterZoneOverride(vPosition))
		{
			return true;
		}
		foreach (Vector2 item in new List<Vector2>(4)
		{
			new Vector2(vPosition.X + 50f, vPosition.Y),
			new Vector2(vPosition.X - 50f, vPosition.Y),
			new Vector2(vPosition.X, vPosition.Y + 50f),
			new Vector2(vPosition.X, vPosition.Y - 50f)
		})
		{
			float fTopZ = World.GetApproxHeightForPoint(item);
			float fBottomZ = World.GetApproxFloorForPoint(item);
			if (fTopZ - fBottomZ <= 2f)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsInContactWithWater(this Ped ped)
	{
		if (ped.GetConfigFlag(PedConfigFlagToggles.IsSwimming))
		{
			return true;
		}
		Vehicle vehicle = ped.CurrentVehicle ?? (ped.GroundEntity as Vehicle);
		if (vehicle == null)
		{
			return false;
		}
		VehicleType type = vehicle.Type;
		if ((uint)(type - 5) > 2u && type != VehicleType.Boat && type != VehicleType.Submarine)
		{
			return false;
		}
		return vehicle.IsInWater;
	}

	public static void SetupPedType(this Ped pPed, PedType ePedType, RelationshipGroup? rRelationshipGroup = null, DecisionMaker? rDecisionMaker = null)
	{
		if (!pPed.IsUsable() || pPed.PedType == ePedType)
		{
			return;
		}
		bool bResetDecisionMaker = false;
		bool bResetRelationshipGroup = false;
		switch (ePedType)
		{
		case PedType.Cop:
			if (rDecisionMaker == DecisionMakerTypeHash.Cop)
			{
				rDecisionMaker = null;
				bResetDecisionMaker = true;
			}
			if (rRelationshipGroup == RelationshipGroupHash.Cop)
			{
				rRelationshipGroup = null;
				bResetRelationshipGroup = true;
			}
			break;
		case PedType.Swat:
			if (rRelationshipGroup == RelationshipGroupHash.Cop)
			{
				rRelationshipGroup = null;
				bResetRelationshipGroup = true;
			}
			break;
		case PedType.Army:
			if (rRelationshipGroup == RelationshipGroupHash.Army)
			{
				rRelationshipGroup = null;
				bResetRelationshipGroup = true;
			}
			break;
		}
		if (rRelationshipGroup.HasValue)
		{
			pPed.SetAs(ePedType, bResetDecisionMaker, bResetRelationshipGroup: true, rRelationshipGroup.Value);
		}
		else
		{
			pPed.SetAs(ePedType, bResetDecisionMaker, bResetRelationshipGroup);
		}
		if (rDecisionMaker.HasValue)
		{
			pPed.SetDecisionMaker(rDecisionMaker.Value);
		}
		pPed.ResetDefaultTask();
	}

	public static void SetDefaultRelationshipGroup(this Ped pPed, RelationshipGroup rRelationshipGroup)
	{
		if (!(rRelationshipGroup == default(RelationshipGroup)) && pPed.IsUsable())
		{
			Native.Call(Hash.SET_PED_RELATIONSHIP_GROUP_DEFAULT_HASH, pPed.Handle, rRelationshipGroup.Hash);
			Log.Write(Log.Level.VERBOSE, $"SetDefaultRelationshipGroup [{pPed.Handle}]", $"New Default RelationshipGroup for this Ped is now {(RelationshipGroupHash)rRelationshipGroup.Hash}!");
		}
	}

	public static void SetRelationshipGroup(this Ped pPed, RelationshipGroup rRelationshipGroup)
	{
		if (!(rRelationshipGroup == default(RelationshipGroup)) && pPed.IsUsable() && !(pPed.RelationshipGroup == rRelationshipGroup))
		{
			pPed.RelationshipGroup = rRelationshipGroup;
			Log.Write(Log.Level.VERBOSE, $"SetRelationshipGroup [{pPed.Handle}]", $"New RelationshipGroup for this Ped is now {(RelationshipGroupHash)rRelationshipGroup.Hash}!");
		}
	}

	public static void SetDecisionMaker(this Ped pPed, DecisionMaker rDecisionMaker)
	{
		if (!(rDecisionMaker == default(DecisionMaker)) && pPed.IsUsable() && !(pPed.DecisionMaker == rDecisionMaker))
		{
			pPed.DecisionMaker = rDecisionMaker;
			Log.Write(Log.Level.VERBOSE, $"SetDecisionMaker [{pPed.Handle}]", $"New DecisionMaker for this Ped is now {rDecisionMaker.Hash}!");
		}
	}

	public static void SetAsLawEnforcement(this Ped pPed, PedType eLawType = PedType.Cop, bool bForced = false)
	{
		if (!pPed.IsUsable())
		{
			return;
		}
		DecisionMaker rDecisionMaker;
		RelationshipGroup rRelationshipGroup;
		switch (eLawType)
		{
		case PedType.Cop:
			rDecisionMaker = DecisionMakerTypeHash.Cop;
			rRelationshipGroup = RelationshipGroupHash.Cop;
			break;
		case PedType.Swat:
			rDecisionMaker = DecisionMakerTypeHash.Swat;
			rRelationshipGroup = RelationshipGroupHash.Cop;
			break;
		case PedType.Army:
			rDecisionMaker = DecisionMakerTypeHash.Swat;
			rRelationshipGroup = RelationshipGroupHash.Army;
			break;
		default:
			Log.Write(print: true, Log.Level.ERROR, "SetAsLawEnforcement", $"{eLawType} is an invalid PedType for this method!");
			return;
		}
		bool bSetPedtype = false;
		bool bSetRelationshipGroup = false;
		if (bForced)
		{
			PedType ePedType = pPed.PedType;
			if (ePedType != eLawType)
			{
				if (ePedType == PedType.Cop || ePedType == PedType.Swat || ePedType == PedType.Army)
				{
					bSetPedtype = true;
				}
				else
				{
					bSetPedtype = true;
					bSetRelationshipGroup = true;
				}
			}
		}
		else
		{
			PedType pedType = pPed.PedType;
			if (pedType != PedType.Cop && pedType != PedType.Swat && pedType != PedType.Army)
			{
				bSetPedtype = true;
				bSetRelationshipGroup = true;
			}
		}
		if (bSetPedtype)
		{
			bool bSetDecisionMaker = false;
			DecisionMakerTypeHash hash = pPed.DecisionMaker.Hash;
			if (hash != DecisionMakerTypeHash.Swat && hash != DecisionMakerTypeHash.Cop)
			{
				bSetDecisionMaker = true;
			}
			pPed.SetupPedType(eLawType, bSetRelationshipGroup ? rRelationshipGroup : ((RelationshipGroup)null), bSetDecisionMaker ? rDecisionMaker : ((DecisionMaker)null));
		}
	}

	public static void SetLawEnforcementOrder(this Ped pPed, bool bIgnoreVehicleCheck = false)
	{
		if (!Me.IsWanted || !pPed.IsHealthy())
		{
			return;
		}
		CPedIntelligence intelligence = pPed.GetIntelligence();
		if (intelligence != null && intelligence.HasOrder())
		{
			Log.Write(print: true, Log.Level.WARN, $"SetLawEnforcementOrder [{pPed.Handle}]", "This ped already has an order!");
			return;
		}
		if (!pPed.PopulationType.IsRandom())
		{
			Log.Write(print: true, Log.Level.WARN, $"SetLawEnforcementOrder [{pPed.Handle}]", "Unable to set orders to mission peds!");
			return;
		}
		DispatchType eOrderType;
		switch (pPed.PedType)
		{
		case PedType.Cop:
		case PedType.Army:
			eOrderType = DispatchType.DT_PoliceAutomobile;
			break;
		case PedType.Swat:
			if (!bIgnoreVehicleCheck)
			{
				Vehicle currentVehicle = pPed.CurrentVehicle;
				if ((object)currentVehicle != null && !currentVehicle.IsAutomobile)
				{
					Log.Write(print: true, Log.Level.WARN, $"SetLawEnforcementOrder [{pPed.Handle}]", "Unable to set orders to swat peds inside a vehicle that isn't a car!");
					return;
				}
			}
			eOrderType = DispatchType.DT_SwatAutomobile;
			break;
		default:
			Log.Write(print: true, Log.Level.WARN, $"SetLawEnforcementOrder [{pPed.Handle}]", "Unable to set orders to non-law pedtype peds!");
			return;
		}
		Memory.CreateOrderForPed(pPed);
		Log.Write(Log.Level.VERBOSE, $"SetLawEnforcementOrder [{pPed.Handle}]", $"Set new {eOrderType} order for this Ped!");
	}

	public static bool IsLawEnforcement(this Ped ped)
	{
		PedType pedType = ped.PedType;
		if (pedType == PedType.Cop || pedType == PedType.Swat || pedType == PedType.Army)
		{
			return true;
		}
		return false;
	}

	public static bool ShouldBehaveLikeLaw(this Ped ped)
	{
		if (!ped.IsLawEnforcement() && !ped.Model.IsSecurityPed())
		{
			return false;
		}
		if (ped.GetConfigFlag(PedConfigFlagToggles.DontBehaveLikeLaw))
		{
			return false;
		}
		return true;
	}

	public static bool IsThreatenedBy(this Ped ped, Ped target)
	{
		if (ped.GetTargetting()?.FindTarget(target) != null)
		{
			return true;
		}
		Relationship relationshipWithPed = ped.GetRelationshipWithPed(target);
		if ((uint)(relationshipWithPed - 4) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static bool CanAttackPed(this Ped ped, Ped target)
	{
		if (!target.IsUsable())
		{
			return false;
		}
		if (target.GetResetFlag(PedResetFlagToggles.CannotBeTargeted))
		{
			return false;
		}
		if (ped.GetCombatAttribute(CombatAttributes.DisableAimAtAITargetsInHelis) && target != Me.Ped && target.IsInHeli)
		{
			return false;
		}
		if (!Me.IsWanted)
		{
			if (target.IsLawEnforcement() && ped.GetConfigFlag(PedConfigFlagToggles.OnlyAttackLawIfPlayerIsWanted))
			{
				return false;
			}
			if (target == Me.Ped)
			{
				if (ped.GetConfigFlag(PedConfigFlagToggles.DontAttackPlayerWithoutWantedLevel))
				{
					return false;
				}
				if (ped.IsLawEnforcement() && target.GetConfigFlag(PedConfigFlagToggles.LawWillOnlyAttackIfPlayerIsWanted))
				{
					return false;
				}
				if (ped.ShouldBehaveLikeLaw() && ped.PopulationType.IsRandom() && !ped.GetConfigFlag(PedConfigFlagToggles.CanAttackNonWantedPlayerAsLaw))
				{
					return false;
				}
			}
		}
		else if (target.IsLawEnforcement() && Me.IsEvadingPolice && ped.GetConfigFlag(PedConfigFlagToggles.OnlyAttackLawIfPlayerIsWanted))
		{
			return false;
		}
		return true;
	}

	public static bool CanSeeTargetInCombat(this Ped targetter, Ped targetee)
	{
		return Native.Call<bool>(Hash.CAN_PED_IN_COMBAT_SEE_TARGET, new InputArgument[2] { targetter, targetee });
	}

	public static void ShoutTargetLocation(this Ped ped, Ped target, float radius = 900f, RelationshipGroup? group = null)
	{
		CPedIntelligence intel = target.GetIntelligence();
		if (intel != null)
		{
			int iGameTime = Time.Current;
			if (iGameTime - intel.LastTimeOurPositionWasShouted < 2500)
			{
				return;
			}
			intel.LastTimeOurPositionWasShouted = (uint)iGameTime;
		}
		group = group ?? ped.RelationshipGroup;
		Native.AlertGroupPedsInAreaOfTarget(group.Value, target, ped.Position, radius);
	}

	public static bool HasContextSpeech(this Ped ped, string context)
	{
		return Native.Call<bool>(Hash.DOES_CONTEXT_EXIST_FOR_THIS_PED, new InputArgument[3] { ped.Handle, context, 0 });
	}

	public static bool CreatePedGroup(this List<Ped> pMembers)
	{
		if (pMembers.Count == 0)
		{
			return false;
		}
		bool bSuccess = true;
		if (pMembers.Count > 8)
		{
			int iPedsPerGroup = pMembers.Count / 2;
			List<Ped> range = pMembers.GetRange(0, iPedsPerGroup);
			pMembers = pMembers.GetRange(iPedsPerGroup, pMembers.Count - iPedsPerGroup);
			bSuccess = range.CreatePedGroup();
		}
		Log.Write(Log.Level.VERBOSE, "CreatePedGroup", "Creating new group for these peds: ");
		for (int i = 0; i < pMembers.Count; i++)
		{
			string role = ((i == 0) ? "Leader" : "Member");
			Log.Write(Log.Level.VERBOSE, "CreatePedGroup", $"{role} [{pMembers[i].Handle}]");
		}
		if (!Memory.CreatePedGroup(pMembers))
		{
			Log.Write(print: true, Log.Level.WARN, "CreatePedGroup", "Ped group creation failed!");
			return false;
		}
		return bSuccess;
	}

	public static bool HasAliveOccupants(this Vehicle v)
	{
		return !v.IsEmpty(bCheckDead: false);
	}

	public static bool IsInVehicleType(this Ped ped, VehicleClassType type = VehicleClassType.Any)
	{
		Vehicle veh = ped.CurrentVehicle;
		if (veh == null)
		{
			return false;
		}
		return veh.IsVehicleType(type);
	}

	public static bool IsVehicleType(this Vehicle v, VehicleClassType type = VehicleClassType.Any)
	{
		if (v.IsUsable())
		{
			return v.Model.IsVehicleType(type);
		}
		return false;
	}

	public static bool IsVehicleType(this Model m, VehicleClassType type = VehicleClassType.Any)
	{
		if (type == VehicleClassType.Any)
		{
			return Storage.HeavyClassDictionary.SelectMany((KeyValuePair<string, HashSet<int>> z) => z.Value).Any((int y) => y == m.Hash);
		}
		if (Storage.HeavyClassDictionary.TryGetValue(type.ToString(), out var classlist))
		{
			return classlist.Contains(m.Hash);
		}
		return false;
	}

	public static Weapon GiveWeapon(this Ped ped, WeaponHash weaponHash, int ammo = 5000, bool equipNow = false, List<WeaponComponentHash> components = null)
	{
		Log.Write(Log.Level.VERBOSE, "GiveWeapon", $"Weapon hash is {weaponHash}");
		if (!ped.Weapons.IsWeaponValid(weaponHash))
		{
			Log.Write(print: true, Log.Level.ERROR, "GiveWeapon", $"Weapon hash {weaponHash} doesn't exist in the game files!");
			return null;
		}
		try
		{
			Weapon weapon = ped.Weapons.Give(weaponHash, ammo, equipNow, isAmmoLoaded: true);
			string weaponname = weapon.WeaponName();
			Log.Write(Log.Level.VERBOSE, "GiveWeapon", $"Gave a {weaponname} to this ped: {ped.Handle}");
			Log.Write(Log.Level.VERBOSE, "GiveWeapon", $"Ammo = {ammo} - EquipNow = {equipNow}");
			if (components == null || components.Count == 0)
			{
				Log.Write(Log.Level.VERBOSE, "GiveWeapon", "No attachments for this weapon");
				return weapon;
			}
			foreach (WeaponComponent attachment in components.Select((WeaponComponentHash a) => weapon.Components[a]))
			{
				attachment.Active = true;
				if (attachment.Active)
				{
					Log.Write(Log.Level.VERBOSE, "GiveWeapon", "Applied " + attachment.AttachmentName() + " to " + weaponname);
				}
				else
				{
					Log.Write(print: true, Log.Level.ERROR, "GiveWeapon", "Attachment " + attachment.AttachmentName() + " can't be applied to " + weaponname);
				}
			}
			return weapon;
		}
		catch (Exception text)
		{
			Log.Write(print: true, Log.Level.ERROR, "GiveWeapon", text);
		}
		return null;
	}

	public static Weapon GiveWeapon(this Ped p, WeaponInfo weapon, bool equipNow = false)
	{
		return p.GiveWeapon(weapon.Hash, weapon.Ammo, equipNow, (from a in weapon.Components
			where RandomNumber.GetDouble() <= a.Value
			select (WeaponComponentHash)a.Key).ToList());
	}

	public static string WeaponName(this Weapon w)
	{
		string name = w.LocalizedName;
		return string.IsNullOrEmpty(name) ? w.Hash.ToString() : name;
	}

	public static string AttachmentName(this WeaponComponent wc)
	{
		string name = wc.LocalizedName;
		return string.IsNullOrEmpty(name) ? wc.ComponentHash.ToString() : name;
	}

	public static bool IsBestWeaponWithLowPriority(this Weapon w)
	{
		WeaponGroup group = w.Group;
		if (group != WeaponGroup.Heavy)
		{
			return group == WeaponGroup.Sniper;
		}
		return true;
	}

	public static bool IsLongArm(this Weapon w)
	{
		WeaponGroup group = w.Group;
		if (group != WeaponGroup.AssaultRifle && group != WeaponGroup.Heavy && group != WeaponGroup.MG && group != WeaponGroup.Shotgun && group != WeaponGroup.SMG)
		{
			return group == WeaponGroup.Sniper;
		}
		return true;
	}

	public static bool IsLongArm(this WeaponHash w)
	{
		WeaponGroup group = w.GetWeaponGroup();
		if (group != WeaponGroup.AssaultRifle && group != WeaponGroup.Heavy && group != WeaponGroup.MG && group != WeaponGroup.Shotgun && group != WeaponGroup.SMG)
		{
			return group == WeaponGroup.Sniper;
		}
		return true;
	}

	public static WeaponGroup GetWeaponGroup(this WeaponHash wh)
	{
		return (WeaponGroup)Native.Call<int>(Hash.GET_WEAPONTYPE_GROUP, new InputArgument[1] { (int)wh });
	}

	public static string GetStreetName(this PathNode node)
	{
		return Native.Call<string>(Hash.GET_STREET_NAME_FROM_HASH_KEY, new InputArgument[1] { node.GetStreetHash() });
	}

	public static uint GetStreetNode(this Vector3 position, float radius, out PathNode streetnode)
	{
		streetnode = PathFind.GetNthClosestVehicleNode(position, 0, GetClosestVehicleNodeFlags.IncludeSwitchedOffNodes);
		if (streetnode != null)
		{
			uint hash = streetnode.GetStreetHash();
			if (hash != 0)
			{
				Log.Write(Log.Level.VERBOSE, "GetStreetNode", "Returning nearest node");
				return hash;
			}
		}
		Vector3 refv = new Vector3(position.X, position.Y, Math.Max(Math.Min(position.Z, position.ApproxTopZ()), position.ApproxBottomZ()));
		IOrderedEnumerable<PathNode> nearbynodes = from pathNode in PathFind.GetNearbyVehicleNodes(refv, radius)
			orderby pathNode.Position.DistanceTo(refv)
			select pathNode;
		Log.Write(Log.Level.VERBOSE, "GetStreetNode", $"Nodes found: {nearbynodes.Count()}");
		foreach (PathNode node in nearbynodes)
		{
			uint hash2 = streetnode.GetStreetHash();
			if (hash2 != 0)
			{
				streetnode = node;
				return hash2;
			}
		}
		streetnode = null;
		return 0u;
	}

	public unsafe static uint GetStreetHash(this Vector3 v)
	{
		int num = 0;
		int num2 = 0;
		Function.Call(Hash.GET_STREET_NAME_AT_COORD, v.X, v.Y, v.Z, &num, &num2);
		return (uint)num;
	}

	public static string GetStreetName(this Vector3 v)
	{
		return v.GetStreetHash().GetStreetName();
	}

	public static string GetStreetName(this uint streetHash)
	{
		return Native.Call<string>(Hash.GET_STREET_NAME_FROM_HASH_KEY, new InputArgument[1] { streetHash });
	}

	public static bool IsOnHighway(this Vector3 position)
	{
		string zone = World.GetZoneDisplayName(position).ToUpperInvariant();
		switch (zone)
		{
		case "JAIL":
		case "ALAMO":
		case "ARMYB":
		case "HUMLAB":
			Log.Write(Log.Level.VERBOSE, "IsOnHighway", zone + " is a bad zone for highway!");
			return false;
		default:
		{
			uint streetHash = position.GetStreetNode(100f, out var streetnode);
			if (streetHash == 0)
			{
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", "No nearby street was found...");
				return false;
			}
			Log.Write(Log.Level.VERBOSE, "IsOnHighway", "Nearest street: " + streetHash.GetStreetName());
			if (!streetHash.ToString().IsInZone("Highway"))
			{
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", "This street is not an highway!");
				return false;
			}
			Vector3 streetpos = streetnode.Position;
			if (position.DistanceTo2D(streetpos) > 40f)
			{
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", $"Not close enough to the street! Distance: {position.DistanceTo2D(streetpos)}");
				return false;
			}
			float height = position.Z - streetpos.Z;
			if (height < -5f)
			{
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", $"This Position is too low! Height: {height}");
				return false;
			}
			if (height > 5f)
			{
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", $"Height: {height}");
				float approxz = streetpos.ApproxTopZ();
				if (!World.GetGroundHeight(new Vector3(streetpos.X, streetpos.Y, approxz), out var groundz))
				{
					groundz = approxz;
					Log.Write(Log.Level.VERBOSE, "IsOnHighway", "Using heightmap");
				}
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", $"Ground Z: {groundz}");
				float diffheight = groundz - streetpos.Z;
				Log.Write(Log.Level.VERBOSE, "IsOnHighway", $"Street height difference: {diffheight}");
				if (diffheight > 5f)
				{
					Log.Write(Log.Level.VERBOSE, "IsOnHighway", "This Position is too high!");
					return false;
				}
			}
			Log.Write(Log.Level.VERBOSE, "IsOnHighway", "This Position is on an Highway");
			return true;
		}
		}
	}

	public static void ShowVisionCone(this Blip b, bool enable, int hudcolor = 11)
	{
		Native.Call(Hash.SET_BLIP_SHOW_CONE, b, enable, hudcolor);
	}

	public static bool IsPed(this Model m)
	{
		return Native.Call<bool>(Hash.IS_MODEL_A_PED, new InputArgument[1] { m.Hash });
	}

	public static bool IsWaitingForWorldCollision(this Entity entity)
	{
		return Native.Call<bool>(Hash.IS_ENTITY_WAITING_FOR_WORLD_COLLISION, new InputArgument[1] { entity.Handle });
	}

	public static bool HasCollisionLoadedAroundEntity(this Entity entity)
	{
		return Native.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, new InputArgument[1] { entity.Handle });
	}

	public static bool IsTaskActive(this Ped ped, TaskType taskId)
	{
		return Native.Call<bool>(Hash.GET_IS_TASK_ACTIVE, new InputArgument[2]
		{
			ped.Handle,
			(int)taskId
		});
	}

	public static void ResetDefaultTask(this Ped ped)
	{
		Native.Call(Hash.CLEAR_DEFAULT_PRIMARY_TASK, ped.Handle);
	}

	public static void ForceToOpenParachute(this Ped ped)
	{
		Native.Call(Hash.FORCE_PED_TO_OPEN_PARACHUTE, ped.Handle);
	}

	public static void ResetLastVehicle(this Ped ped)
	{
		Native.Call(Hash.RESET_PED_LAST_VEHICLE, ped.Handle);
	}

	public static void RegisterThreat(this Ped ped, Ped target)
	{
		Native.Call(Hash.REGISTER_TARGET, ped.Handle, target.Handle);
	}

	public static void SetAllowVehiclesOverride(this Ped ped, bool bAllowVehicleUse)
	{
		Native.Call(Hash.SET_PED_ALLOW_VEHICLES_OVERRIDE, ped.Handle, bAllowVehicleUse);
	}

	public static void ShouldPlayNormalScenarioExit(this Ped ped)
	{
		Native.Call(Hash.SET_PED_SHOULD_PLAY_NORMAL_SCENARIO_EXIT, ped.Handle);
	}

	public static void SetToInformRespectedFriends(this Ped ped, float fMaxInformDistance, int iMaxFriendsToInform)
	{
		Native.Call(Hash.SET_PED_TO_INFORM_RESPECTED_FRIENDS, ped.Handle, fMaxInformDistance, iMaxFriendsToInform);
	}

	public static void SetWillOnlyAttackWantedPlayer(this Ped ped, bool bToggle)
	{
		Native.Call(Hash.SET_PED_WILL_ONLY_ATTACK_WANTED_PLAYER, ped.Handle, bToggle);
	}

	public static void SetChanceOfFiringBlanks(this Ped ped, float fMin, float fMax)
	{
		Native.Call(Hash.SET_PED_CHANCE_OF_FIRING_BLANKS, ped.Handle, fMin, fMax);
	}

	public static void SetParachuteTintIndex(this Ped ped, int index)
	{
		Native.Call(Hash.SET_PED_PARACHUTE_TINT_INDEX, ped.Handle, index);
	}

	public static void SetDriverRacingModifier(this Ped ped, float modifier)
	{
		Native.Call(Hash.SET_DRIVER_RACING_MODIFIER, ped.Handle, modifier);
	}

	public static void ForceAIAndAnimationUpdate(this Ped ped, bool bForceAIPreCameraUpdate = false, bool bForceZeroTimestep = false)
	{
		Native.Call(Hash.FORCE_PED_AI_AND_ANIMATION_UPDATE, ped.Handle, bForceAIPreCameraUpdate, bForceZeroTimestep);
	}

	public static void AddVehicleCombatSubtask(this Ped ped, Ped target)
	{
		Native.Call(Hash.ADD_VEHICLE_SUBTASK_ATTACK_PED, ped.Handle, target.Handle);
	}

	public static void Skydive(this Ped ped, bool instantly = false)
	{
		Native.Call(Hash.TASK_SKY_DIVE, ped.Handle, instantly);
	}

	public static void RappelFromHelicopter(this Ped ped, float minheight = 10f)
	{
		Native.Call(Hash.TASK_RAPPEL_FROM_HELI, ped.Handle, minheight);
	}

	public static void PerformSequence(this Ped ped, TaskSequence sequence)
	{
		Native.Call(Hash.TASK_PERFORM_SEQUENCE, ped.Handle, sequence.Handle);
	}

	public static bool IsInHighCover(this Ped ped)
	{
		return Native.Call<bool>(Hash.IS_PED_IN_HIGH_COVER, new InputArgument[1] { ped.Handle });
	}

	public static bool IsFacingPed(this Ped source, Ped target, float angle)
	{
		return Native.Call<bool>(Hash.IS_PED_FACING_PED, new InputArgument[3] { source.Handle, target.Handle, angle });
	}

	public static bool ComputeFieldOfViewVisibility(this Ped source, Ped target, float angle = -1f, float seeingRange = -1f, float peripheralAngle = -1f, float peripheralRange = -1f)
	{
		return Native.Call<bool>(Hash.IS_TARGET_PED_IN_PERCEPTION_AREA, new InputArgument[6] { source.Handle, target.Handle, angle, seeingRange, peripheralAngle, peripheralRange });
	}

	public static bool ComputeRearViewVisibility(this Ped source, Ped target)
	{
		if (!source.IsInVehicle())
		{
			return false;
		}
		Vector3 sourcePos = source.Position;
		Vector3 targetPos = target.Position;
		if (sourcePos.DistanceTo(targetPos) > source.SeeingRange)
		{
			return false;
		}
		if (!target.IsOnFoot || !source.IsInBoat)
		{
			Vector3 sourceToTarget = (targetPos - sourcePos).Normalized;
			if (Vector3.Dot((-source.ForwardVector).Normalized, sourceToTarget) < 0.707f)
			{
				return false;
			}
		}
		return true;
	}

	public static bool CanSeeOtherPed(this Ped source, Ped target, IntersectFlags LOSFlags = IntersectFlags.LosToEntity)
	{
		if (source.ComputeFieldOfViewVisibility(target))
		{
			return source.HasClearLineOfSightToAdjustForCover(target, LOSFlags);
		}
		return false;
	}

	public static bool HasAIBlip(this Ped ped)
	{
		return Native.Call<bool>(Hash.DOES_PED_HAVE_AI_BLIP, new InputArgument[1] { ped.Handle });
	}

	public static void SetAIBlip(this Ped ped, bool toggle)
	{
		Native.Call(Hash.SET_PED_HAS_AI_BLIP, ped.Handle, toggle);
	}

	public static void SetAIBlipForcedOn(this Ped ped, bool toggle)
	{
		Native.Call(Hash.SET_PED_AI_BLIP_FORCED_ON, ped.Handle, toggle);
	}

	public static void SetAIBlipCone(this Ped ped, bool toggle)
	{
		Native.Call(Hash.SET_PED_AI_BLIP_HAS_CONE, ped.Handle, toggle);
	}

	public static Blip GetAIBlip(this Ped ped)
	{
		if (!ped.HasAIBlip())
		{
			return null;
		}
		if (ped.IsInVehicle())
		{
			return new Blip(Native.Call<int>(Hash.GET_AI_PED_VEHICLE_BLIP_INDEX, new InputArgument[1] { ped.Handle }));
		}
		return new Blip(Native.Call<int>(Hash.GET_AI_PED_PED_BLIP_INDEX, new InputArgument[1] { ped.Handle }));
	}

	public static void RemoveCopBlip(this Ped ped)
	{
		Native.Call(Hash.REMOVE_COP_BLIP_FROM_PED, ped.Handle);
	}

	public static bool IsMountedWeaponTaskRunning(this Ped ped)
	{
		return Native.Call<bool>(Hash.IS_MOUNTED_WEAPON_TASK_UNDERNEATH_DRIVING_TASK, new InputArgument[1] { ped.Handle });
	}

	public static void SetMountedWeaponTarget(this Ped ped, Entity target, int mode)
	{
		switch (target.EntityType)
		{
		case EntityType.Ped:
			Native.Call(Hash.SET_MOUNTED_WEAPON_TARGET, ped.Handle, target.Handle, 0, 0f, 0f, 0f, mode);
			break;
		case EntityType.Vehicle:
			Native.Call(Hash.SET_MOUNTED_WEAPON_TARGET, ped.Handle, 0, target.Handle, 0f, 0f, 0f, mode);
			break;
		}
	}

	public static void SetMountedWeaponTarget(this Ped ped, Vector3 target, int mode)
	{
		Native.Call(Hash.SET_MOUNTED_WEAPON_TARGET, ped.Handle, 0, 0, target.X, target.Y, target.Z, mode);
	}

	public static Ped GetLastPedOnSeat(this Vehicle vehicle, VehicleSeat seat)
	{
		return Entity.FromHandle(Native.Call<int>(Hash.GET_LAST_PED_IN_VEHICLE_SEAT, new InputArgument[2] { vehicle.Handle, seat })) as Ped;
	}

	public static int CountPedsInSeats(this Vehicle vehicle, bool bIncludeDriverSeat = true, bool bIncludeDeadPeds = true)
	{
		return Native.Call<int>(Hash.GET_VEHICLE_NUMBER_OF_PASSENGERS, new InputArgument[3] { vehicle, bIncludeDriverSeat, bIncludeDeadPeds });
	}

	public static int GetMaxCapacity(this Vehicle vehicle)
	{
		return vehicle.PassengerCapacity + 1;
	}

	public static List<Ped> GetOccupants(this Vehicle vehicle)
	{
		List<Ped> occupants = new List<Ped>(vehicle.CountPedsInSeats());
		for (VehicleSeat seat = VehicleSeat.Driver; (int)seat < vehicle.PassengerCapacity; seat++)
		{
			Ped ped = vehicle.GetPedOnSeat(seat);
			if (ped.IsUsable())
			{
				occupants.Add(ped);
			}
		}
		return occupants;
	}

	public static List<Ped> GetPassengers(this Vehicle vehicle)
	{
		List<Ped> passengers = new List<Ped>(vehicle.CountPedsInSeats(bIncludeDriverSeat: false));
		for (VehicleSeat seat = VehicleSeat.Passenger; (int)seat < vehicle.PassengerCapacity; seat++)
		{
			Ped ped = vehicle.GetPedOnSeat(seat);
			if (ped.IsUsable())
			{
				passengers.Add(ped);
			}
		}
		return passengers;
	}

	public static bool IsEmpty(this Vehicle v, bool bCheckDead = true)
	{
		return v.CountPedsInSeats(bIncludeDriverSeat: true, bCheckDead) == 0;
	}

	public static bool HasDriver(this Vehicle v)
	{
		return v.Driver.IsHealthy();
	}

	public static void SetAsLawEnforcement(this Vehicle vehicle)
	{
		vehicle.SetConfigFlag(VehicleConfigFlags.BecomeStationaryQuicker, toggle: true);
		vehicle.SetConfigFlag(VehicleConfigFlags.IsLawEnforcementVehicle, toggle: true);
		vehicle.SetConfigFlag(VehicleConfigFlags.IsLawEnforcementCar, vehicle.Type == VehicleType.Automobile);
	}

	public static float MaxFlatVelocity(this Vehicle vehicle)
	{
		return Native.Call<float>(Hash.GET_VEHICLE_ESTIMATED_MAX_SPEED, new InputArgument[1] { vehicle.Handle });
	}

	public static bool HasSearchLight(this Vehicle vehicle)
	{
		return Native.Call<bool>(Hash.DOES_VEHICLE_HAVE_SEARCHLIGHT, new InputArgument[1] { vehicle.Handle });
	}

	public static void ForceSearchLightOn(this Vehicle vehicle)
	{
		Native.Call(Hash.SET_VEHICLE_SEARCHLIGHT, vehicle.Handle, true, true);
	}

	public static void ForceInteriorLightOn(this Vehicle vehicle, bool toggle)
	{
		Native.Call(Hash.SET_VEHICLE_FORCE_INTERIORLIGHT, vehicle.Handle, toggle);
	}

	public static void SetPoliceFocusWillTrackVehicle(this Vehicle vehicle, bool toggle)
	{
		Native.Call(Hash.SET_POLICE_FOCUS_WILL_TRACK_VEHICLE, vehicle.Handle, toggle);
	}

	public static void SetTurretTarget(this Vehicle vehicle, Vector3 position, int turretIndex = -1, bool snapToPosition = false)
	{
		Native.Call(Hash.SET_VEHICLE_TURRET_TARGET, vehicle.Handle, turretIndex, position.X, position.Y, position.Z, snapToPosition);
	}

	public static void SetExplodesOnHighDamage(this Vehicle vehicle, bool toggle)
	{
		Native.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, vehicle.Handle, toggle);
	}

	public static void SetPrimaryModColor(this Vehicle vehicle, int paintType, VehicleColor color, VehicleColor pearlescent)
	{
		Native.Call(Hash.SET_VEHICLE_MOD_COLOR_1, vehicle.Handle, paintType, color, pearlescent);
	}

	public static void SetSecondaryModColor(this Vehicle vehicle, int paintType, VehicleColor color)
	{
		Native.Call(Hash.SET_VEHICLE_MOD_COLOR_2, vehicle.Handle, paintType, color);
	}

	public static void ClearPrimaryTask(this Vehicle vehicle)
	{
		Native.Call(Hash.CLEAR_PRIMARY_VEHICLE_TASK, vehicle.Handle);
	}

	public static void DisableVehicleWeapon(this Vehicle vehicle, Ped driver, VehicleWeaponHash weapon, bool disable)
	{
		Native.Call(Hash.DISABLE_VEHICLE_WEAPON, disable, weapon, vehicle.Handle, driver.Handle);
	}

	public static int GetLayout(this Vehicle vehicle)
	{
		return Native.Call<int>(Hash.GET_VEHICLE_LAYOUT_HASH, new InputArgument[1] { vehicle.Handle });
	}

	public static Vector3 GetEntryPointPosition(this Vehicle vehicle, VehicleSeat seat)
	{
		return Native.Call<Vector3>(Hash.GET_ENTRY_POINT_POSITION, new InputArgument[2]
		{
			vehicle.Handle,
			(int)(seat + 1)
		});
	}

	public static bool IsUpsideDown(this Vehicle vehicle)
	{
		if (vehicle.UprightValue <= -0.9f)
		{
			return true;
		}
		return false;
	}

	public static bool IsOnItsSide(this Vehicle vehicle)
	{
		float rightZ = vehicle.RightVector.Z;
		if (rightZ >= 0.8f || rightZ <= -0.8f)
		{
			return true;
		}
		return false;
	}

	public static bool IsDriveable(this Vehicle vehicle, bool checkOnFire = true)
	{
		return Native.Call<bool>(Hash.IS_VEHICLE_DRIVEABLE, new InputArgument[2] { vehicle.Handle, checkOnFire });
	}

	public static bool IsInDriveableState(this Vehicle vehicle, bool checkUpright = true, bool checkOnFire = true)
	{
		if (checkOnFire && vehicle.IsOnFire)
		{
			return false;
		}
		if (checkUpright)
		{
			if (vehicle.IsOnItsSide())
			{
				return false;
			}
			if (vehicle.IsUpsideDown())
			{
				return false;
			}
		}
		return vehicle.GetConfigFlag(VehicleConfigFlags.IsThisADriveableCar);
	}

	public static bool IsEntryPointForSeatClear(this Vehicle vehicle, Ped ped, VehicleSeat seat, bool checkSide = false, bool leftSide = false)
	{
		return Native.Call<bool>(Hash.IS_ENTRY_POINT_FOR_SEAT_CLEAR, new InputArgument[5]
		{
			ped.Handle,
			vehicle.Handle,
			(int)seat,
			checkSide,
			leftSide
		});
	}

	public static bool IsAnyPedRappelingFromHeli(this Vehicle vehicle)
	{
		return Native.Call<bool>(Hash.IS_ANY_PED_RAPPELLING_FROM_HELI, new InputArgument[1] { vehicle.Handle });
	}

	public static bool IsHeliLandingAreaBlocked(this Vehicle vehicle)
	{
		return Native.Call<bool>(Hash.IS_HELI_LANDING_AREA_BLOCKED, new InputArgument[1] { vehicle.Handle });
	}

	public static void SetHasBeenDrivenFlag(this Vehicle vehicle, bool flag)
	{
		Native.Call(Hash.SET_VEHICLE_HAS_BEEN_DRIVEN_FLAG, vehicle.Handle, flag);
	}

	public static void SetWeaponRestrictedAmmo(this Vehicle vehicle, int weaponIndex, int ammoConstraint)
	{
		Native.Call(Hash.SET_VEHICLE_WEAPON_RESTRICTED_AMMO, vehicle.Handle, weaponIndex, ammoConstraint);
	}

	public static void SetAllowHomingMissileLockon(this Vehicle vehicle, bool toggle)
	{
		Native.Call(Hash.SET_VEHICLE_ALLOW_HOMING_MISSLE_LOCKON, vehicle.Handle, toggle);
	}

	public static void SetArriveDistanceOverrideForVehiclePersuitAttack(this Vehicle vehicle, float distance)
	{
		Native.Call(Hash.SET_ARRIVE_DISTANCE_OVERRIDE_FOR_VEHICLE_PERSUIT_ATTACK, vehicle.Handle, distance);
	}

	public static void SetBrokenPartsDontAffectAIHandling(this Vehicle vehicle, bool toggle)
	{
		Native.Call(Hash.SET_VEHICLE_BROKEN_PARTS_DONT_AFFECT_AI_HANDLING, vehicle.Handle, toggle);
	}

	public static void SetTurbulenceScalar(this Vehicle vehicle, float scalar)
	{
		Native.Call(Hash.SET_HELI_TURBULENCE_SCALAR, vehicle.Handle, scalar);
	}

	public static bool PlaceOnGround(this Prop prop, float fHeightSample = 10f)
	{
		Vector3 position = prop.Position;
		if (fHeightSample != 10f)
		{
			prop.PositionNoOffset = position + Vector3.UnitZ * (10f - fHeightSample);
		}
		bool num = Native.Call<bool>(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, new InputArgument[1] { prop.Handle });
		if (!num && fHeightSample != 10f)
		{
			prop.PositionNoOffset = position;
		}
		return num;
	}

	public static void ForceVehiclesToAvoid(this Prop prop, bool toggle)
	{
		Native.Call(Hash.SET_OBJECT_FORCE_VEHICLES_TO_AVOID, prop.Handle, toggle);
	}

	public static void ActivatePhysicsOnUnfrozen(this Prop prop, bool toggle)
	{
		Native.Call(Hash.SET_ACTIVATE_OBJECT_PHYSICS_AS_SOON_AS_IT_IS_UNFROZEN, prop.Handle, toggle);
	}

	public static bool IsLetalWeapon(this WeaponHash weapon)
	{
		return weapon.GetDamageType().IsLetalDamageType();
	}

	public static bool IsLetalWeapon(this Weapon weapon)
	{
		return weapon.Hash.IsLetalWeapon();
	}

	public static bool IsLetalWeapon(this VehicleWeaponHash weapon)
	{
		return weapon.GetDamageType().IsLetalDamageType();
	}

	public static WeaponDamageType GetDamageType(this WeaponHash weapon)
	{
		return (WeaponDamageType)Native.Call<int>(Hash.GET_WEAPON_DAMAGE_TYPE, new InputArgument[1] { weapon });
	}

	public static WeaponDamageType GetDamageType(this VehicleWeaponHash weapon)
	{
		return (WeaponDamageType)Native.Call<int>(Hash.GET_WEAPON_DAMAGE_TYPE, new InputArgument[1] { weapon });
	}

	public static bool IsLetalDamageType(this WeaponDamageType damageType)
	{
		switch (damageType)
		{
		case WeaponDamageType.Bullet:
		case WeaponDamageType.Explosive:
		case WeaponDamageType.Fire:
		case WeaponDamageType.Electric:
		case WeaponDamageType.Smoke:
			return true;
		default:
			return false;
		}
	}

	public static bool IsAirVehicle(this Model m)
	{
		if (m.IsVehicle)
		{
			if (!m.IsPlane && !m.IsHelicopter && !m.IsBlimp)
			{
				return m.IsFlyingAutomobile();
			}
			return true;
		}
		return false;
	}

	public static bool IsGroundVehicle(this Model m)
	{
		if (m.IsVehicle)
		{
			if (!m.IsCar && !m.IsBike && !m.IsBicycle && !m.IsQuadBike)
			{
				return m.IsTrain;
			}
			return true;
		}
		return false;
	}

	public static bool IsWaterCraft(this Model m)
	{
		if (m.IsVehicle)
		{
			if (!m.IsBoat())
			{
				return m.IsSubmarine();
			}
			return true;
		}
		return false;
	}

	public static bool IsBoat(this Model m)
	{
		if (!m.IsBoat && !m.IsVehicleType(VehicleClassType.Boat))
		{
			return m.IsVehicleType(VehicleClassType.ArmedBoat);
		}
		return true;
	}

	public static bool IsSubmarine(this Model m)
	{
		if (!m.IsSubmarine && !m.IsVehicleType(VehicleClassType.Submarine) && !m.IsVehicleType(VehicleClassType.ArmedSub))
		{
			return m.IsSubCar();
		}
		return true;
	}

	public static bool IsAmphibious(this Model m)
	{
		if (!m.IsAmphibiousVehicle && !m.IsVehicleType(VehicleClassType.Amphibious))
		{
			return m.IsVehicleType(VehicleClassType.TankAmphibious);
		}
		return true;
	}

	public static bool IsFlyingAutomobile(this Model m)
	{
		return m.IsVehicleType(VehicleClassType.FlyingAutomobile);
	}

	public static bool IsSubCar(this Model m)
	{
		if (!m.IsSubmarineCar)
		{
			return m.IsVehicleType(VehicleClassType.SubCar);
		}
		return true;
	}

	public static float ApproxTopZ(this Vector3 location)
	{
		return World.GetApproxHeightForPoint(location);
	}

	public static float ApproxBottomZ(this Vector3 location)
	{
		return World.GetApproxFloorForPoint(location);
	}

	public static float ApproxHeight(this Vector3 position, bool bottom = false)
	{
		return position.Z - (bottom ? position.ApproxBottomZ() : position.ApproxTopZ());
	}

	public static bool IsAroundWater(this Vector3 position)
	{
		if (World.GetZoneDisplayName(position).ToLowerInvariant() == "prol")
		{
			return false;
		}
		float topz = position.ApproxTopZ();
		if (!Water.GetWaterLevelNoWaves(new Vector3(position.X, position.Y, Math.Max(Math.Min(position.Z, topz), position.ApproxBottomZ())), out var height))
		{
			return false;
		}
		return Math.Abs(height - topz) <= 2f;
	}

	public static bool IsInViewOfPlayer(this Entity pEntity, float fMinRange = 0f, float fMaxRange = float.MaxValue, float fOnScreenRange = float.MaxValue)
	{
		if (pEntity == null)
		{
			return false;
		}
		bool bDoOnScreenCheck = fOnScreenRange > 0f;
		if (fMinRange != 0f || fMaxRange != float.MaxValue || (fOnScreenRange > 0f && fOnScreenRange < float.MaxValue))
		{
			float fDistanceFromPlayer = GameplayCamera.Position.DistanceTo(pEntity.Position);
			Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"Entity [{pEntity.Handle}] distance away is: {fDistanceFromPlayer}");
			if (fDistanceFromPlayer <= fMinRange)
			{
				Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"Too close, Entity [{pEntity.Handle}] is within {fMinRange}f of player");
				Log.Write(Log.Level.DEBUG, "IsInViewOfPlayer", $"Entity [{pEntity.Handle}] is showing in line of sight");
				return true;
			}
			if (fDistanceFromPlayer >= fMaxRange)
			{
				Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"Too far, Entity [{pEntity.Handle}] is over {fMinRange}f from player");
				Log.Write(Log.Level.DEBUG, "IsInViewOfPlayer", $"Entity [{pEntity.Handle}] is NOT showing in line of sight");
				return false;
			}
			bDoOnScreenCheck = fDistanceFromPlayer <= fOnScreenRange;
		}
		bool bResult;
		if (bDoOnScreenCheck)
		{
			bool bIsOnScreen = pEntity.IsOnScreen;
			if (fOnScreenRange != float.MaxValue)
			{
				Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"Entity [{pEntity.Handle}] is within {fOnScreenRange}f distance, running OnScreen check");
			}
			Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"IsOnScreen = {bIsOnScreen}");
			bResult = bIsOnScreen;
		}
		else
		{
			bool bIsOccluded = pEntity.IsOccluded;
			if (fOnScreenRange != float.MaxValue)
			{
				Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"Entity [{pEntity.Handle}] is over {fOnScreenRange}f distance, running Occlusion check");
			}
			Log.Write(Log.Level.VERBOSE, "IsInViewOfPlayer", $"IsOccluded = {bIsOccluded}");
			bResult = !bIsOccluded;
		}
		Log.Write(Log.Level.DEBUG, "IsInViewOfPlayer", string.Format("Entity [{0}] is{1}showing in line of sight", pEntity.Handle, bResult ? " " : " NOT "));
		return bResult;
	}

	public static void ApplySpawnInfo(this Ped ped, PedSpawnInfo pInfo)
	{
		Dictionary<PedComponentType, PedComponentInfo> pedComponents = pInfo.PedComponents;
		if (pedComponents != null && pedComponents.Count > 0)
		{
			foreach (KeyValuePair<PedComponentType, PedComponentInfo> component in pInfo.PedComponents)
			{
				if (ped.ApplyComponentInfo(component.Key, component.Value))
				{
					Log.Write(Log.Level.VERBOSE, "PedComponents", $"New Component set for Ped [{ped.Handle}]: CompID {(int)component.Key} DrawID {ped.GetComponentDrawable(component.Key)} TextID {ped.GetComponentTexture(component.Key)}");
				}
				else
				{
					Log.Write(print: true, Log.Level.ERROR, "PedComponents", $"PedInfo with Tag {pInfo.Tag} is using an invalid Component Variation! CompID {(int)component.Key} DrawID {component.Value.Drawable} TextID {component.Value.Texture}");
				}
			}
		}
		List<PedSpawnInfo.RandomPedComponent> randomPedComponents = pInfo.RandomPedComponents;
		if (randomPedComponents != null && randomPedComponents.Count > 0)
		{
			foreach (PedSpawnInfo.RandomPedComponent item in pInfo.RandomPedComponents)
			{
				Log.Write(Log.Level.VERBOSE, "RandomPedComponents", "RandomComponents list count: " + item.RandomComponents.Count);
				KeyValuePair<PedComponentType, PedComponentInfo> component2 = item.RandomComponents.RandomElement();
				if (ped.ApplyComponentInfo(component2.Key, component2.Value))
				{
					Log.Write(Log.Level.VERBOSE, "RandomPedComponents", $"New Component set for Ped [{ped.Handle}]: CompID {(int)component2.Key} DrawID {ped.GetComponentDrawable(component2.Key)} TextID {ped.GetComponentTexture(component2.Key)}");
				}
				else
				{
					Log.Write(print: true, Log.Level.ERROR, "RandomPedComponents", $"PedInfo with Tag {pInfo.Tag} is using an invalid Component Variation! CompID {(int)component2.Key} DrawID {component2.Value.Drawable} TextID {component2.Value.Texture}");
				}
			}
		}
		List<PedSpawnInfo.RestrictPedComponent> restrictPedComponents = pInfo.RestrictPedComponents;
		if (restrictPedComponents != null && restrictPedComponents.Count > 0)
		{
			foreach (PedSpawnInfo.RestrictPedComponent item2 in pInfo.RestrictPedComponents)
			{
				if (item2.RestrictedComponents.Count == 0)
				{
					Log.Write(print: true, Log.Level.ERROR, "RestrictPedComponents", "PedInfo with Tag " + pInfo.Tag + " is using Restrictions without any Restricted Component specified!");
					continue;
				}
				foreach (KeyValuePair<PedComponentType, PedComponentInfo> restricted in item2.RestrictedComponents)
				{
					if (!ped.MatchesWithComponentInfo(restricted.Key, restricted.Value))
					{
						Log.Write(Log.Level.VERBOSE, "RestrictPedComponents", $"Ped [{ped.Handle}] is not using this Restricted Component: CompID {(int)restricted.Key} DrawID {restricted.Value.Drawable}");
						continue;
					}
					Log.Write(Log.Level.VERBOSE, "RestrictPedComponents", $"Ped [{ped.Handle}] is using a Restricted Component! CompID {(int)restricted.Key} DrawID {restricted.Value.Drawable}");
					if (item2.ReplaceWithComponents.Count == 0)
					{
						Log.Write(print: true, Log.Level.ERROR, "RestrictPedComponents", "PedInfo with Tag " + pInfo.Tag + " has Component Restrictions without any Replacements specified!");
						break;
					}
					Log.Write(Log.Level.VERBOSE, "RestrictPedComponents", "ReplaceWithComponents list count: " + item2.ReplaceWithComponents.Count);
					KeyValuePair<PedComponentType, PedComponentInfo> component3 = item2.ReplaceWithComponents.RandomElement();
					if (ped.ApplyComponentInfo(component3.Key, component3.Value))
					{
						Log.Write(Log.Level.VERBOSE, "RestrictPedComponents", $"New Component set for Ped [{ped.Handle}]: CompID {(int)component3.Key} DrawID {ped.GetComponentDrawable(component3.Key)} TextID {ped.GetComponentTexture(component3.Key)}");
					}
					else
					{
						Log.Write(print: true, Log.Level.ERROR, "RestrictPedComponents", $"PedInfo with Tag {pInfo.Tag} is using an invalid Component Variation! CompID {(int)component3.Key} DrawID {component3.Value.Drawable} TextID {component3.Value.Texture}");
					}
					break;
				}
			}
		}
		List<PedSpawnInfo.WeatherPedComponent> weatherPedComponents = pInfo.WeatherPedComponents;
		if (weatherPedComponents != null && weatherPedComponents.Count > 0)
		{
			Weather weather = World.Weather;
			foreach (PedSpawnInfo.WeatherPedComponent weatherPedComponent in pInfo.WeatherPedComponents)
			{
				KeyValuePair<PedComponentType, PedComponentInfo> component4 = weatherPedComponent.WeatherComponent;
				if (weather == component4.Value.Weather)
				{
					Log.Write(Log.Level.VERBOSE, "WeatherPedComponents", $"Ped [{ped.Handle}] has Weather Component for the current Weather: {weather}.");
					if (ped.ApplyComponentInfo(component4.Key, component4.Value))
					{
						Log.Write(Log.Level.VERBOSE, "WeatherPedComponents", $"New Component set for Ped [{ped.Handle}]: CompID {(int)component4.Key} DrawID {ped.GetComponentDrawable(component4.Key)} TextID {ped.GetComponentTexture(component4.Key)}");
					}
					else
					{
						Log.Write(print: true, Log.Level.ERROR, "WeatherPedComponents", $"PedInfo with Tag {pInfo.Tag} is using an invalid Component Variation! CompID {(int)component4.Key} DrawID {component4.Value.Drawable} TextID {component4.Value.Texture}");
					}
				}
			}
		}
		if (pInfo.GenericRandomProps)
		{
			ped.RandomizeProps();
			Log.Write(Log.Level.VERBOSE, "RandomizePedProps", $"Randomizing Props for this Ped: {ped.Handle}");
		}
		Dictionary<PedPropAnchorPoint, PedPropInfo> pedProps = pInfo.PedProps;
		if (pedProps != null && pedProps.Count > 0)
		{
			foreach (KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop in pInfo.PedProps)
			{
				if (ped.ApplyPropInfo(prop.Key, prop.Value))
				{
					Log.Write(Log.Level.VERBOSE, "PedProps", $"New Prop set for Ped [{ped.Handle}]: AnchorID {(int)prop.Key} DrawID {ped.GetPropDrawable(prop.Key)} TextID {ped.GetPropTexture(prop.Key)}");
				}
				else
				{
					Log.Write(print: true, Log.Level.ERROR, "PedProps", $"PedInfo with Tag {pInfo.Tag} is using an invalid Prop Variation! AnchorID {(int)prop.Key} DrawID {prop.Value.Drawable} TextID {prop.Value.Texture}");
				}
			}
		}
		List<PedSpawnInfo.RandomPedProp> randomPedProps = pInfo.RandomPedProps;
		if (randomPedProps != null && randomPedProps.Count > 0)
		{
			foreach (PedSpawnInfo.RandomPedProp item3 in pInfo.RandomPedProps)
			{
				Log.Write(Log.Level.VERBOSE, "RandomPedProps", "RandomProps list count: " + item3.RandomProps.Count);
				KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop2 = item3.RandomProps.RandomElement();
				if (ped.ApplyPropInfo(prop2.Key, prop2.Value))
				{
					Log.Write(Log.Level.VERBOSE, "RandomPedProps", $"New Prop set for Ped [{ped.Handle}]: AnchorID {(int)prop2.Key} DrawID {ped.GetPropDrawable(prop2.Key)} TextID {ped.GetPropTexture(prop2.Key)}");
				}
				else
				{
					Log.Write(print: true, Log.Level.ERROR, "RandomPedProps", $"PedInfo with Tag {pInfo.Tag} is using an invalid Prop Variation! AnchorID {(int)prop2.Key} DrawID {prop2.Value.Drawable} TextID {prop2.Value.Texture}");
				}
			}
		}
		List<PedSpawnInfo.RestrictPedProp> restrictPedProps = pInfo.RestrictPedProps;
		if (restrictPedProps != null && restrictPedProps.Count > 0)
		{
			foreach (PedSpawnInfo.RestrictPedProp item4 in pInfo.RestrictPedProps)
			{
				if (item4.RestrictedProps.Count == 0)
				{
					Log.Write(print: true, Log.Level.ERROR, "RestrictPedProps", "PedInfo with Tag " + pInfo.Tag + " is using Restrictions without any Restricted Props specified!");
					continue;
				}
				foreach (KeyValuePair<PedPropAnchorPoint, PedPropInfo> restricted2 in item4.RestrictedProps)
				{
					if (!ped.MatchesWithPropInfo(restricted2.Key, restricted2.Value))
					{
						Log.Write(Log.Level.VERBOSE, "RestrictPedProps", $"Ped [{ped.Handle}] is not using this Restricted Prop: AnchorID {(int)restricted2.Key} DrawID {restricted2.Value.Drawable}");
						continue;
					}
					Log.Write(Log.Level.VERBOSE, "RestrictPedProps", $"Ped [{ped.Handle}] is using a Restricted Prop! AnchorID {(int)restricted2.Key} DrawID {restricted2.Value.Drawable}");
					if (item4.ReplaceWithProps.Count == 0)
					{
						Log.Write(print: true, Log.Level.ERROR, "RestrictPedProps", "PedInfo with Tag " + pInfo.Tag + " has Prop Restrictions without any Replacements specified!");
						break;
					}
					Log.Write(Log.Level.VERBOSE, "RestrictPedProps", "ReplaceWithProps list count: " + item4.ReplaceWithProps.Count);
					KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop3 = item4.ReplaceWithProps.RandomElement();
					if (ped.ApplyPropInfo(prop3.Key, prop3.Value))
					{
						Log.Write(Log.Level.VERBOSE, "RestrictPedProps", $"New Prop set for Ped [{ped.Handle}]: AnchorID {(int)prop3.Key} DrawID {ped.GetPropDrawable(prop3.Key)} TextID {ped.GetPropTexture(prop3.Key)}");
					}
					else
					{
						Log.Write(print: true, Log.Level.ERROR, "RestrictPedProps", $"PedInfo with Tag {pInfo.Tag} is using an invalid Prop Variation! AnchorID {(int)prop3.Key} DrawID {prop3.Value.Drawable} TextID {prop3.Value.Texture}");
					}
					break;
				}
			}
		}
		List<PedSpawnInfo.WeatherPedProp> weatherPedProps = pInfo.WeatherPedProps;
		if (weatherPedProps != null && weatherPedProps.Count > 0)
		{
			Weather weather2 = World.Weather;
			foreach (PedSpawnInfo.WeatherPedProp weatherPedProp in pInfo.WeatherPedProps)
			{
				KeyValuePair<PedPropAnchorPoint, PedPropInfo> prop4 = weatherPedProp.WeatherProp;
				if (weather2 == prop4.Value.Weather)
				{
					Log.Write(Log.Level.VERBOSE, "WeatherPedProps", $"Ped [{ped.Handle}] has Weather Prop for the current Weather: {weather2}.");
					if (ped.ApplyPropInfo(prop4.Key, prop4.Value))
					{
						Log.Write(Log.Level.VERBOSE, "WeatherPedProps", $"New Prop set for Ped [{ped.Handle}]: AnchorID {(int)prop4.Key} DrawID {ped.GetPropDrawable(prop4.Key)} TextID {ped.GetPropTexture(prop4.Key)}");
					}
					else
					{
						Log.Write(print: true, Log.Level.ERROR, "WeatherPedProps", $"PedInfo with Tag {pInfo.Tag} is using an invalid Prop Component Variation! CompID {(int)prop4.Key} DrawID {prop4.Value.Drawable} TextID {prop4.Value.Texture}");
					}
				}
			}
		}
		ped.Health = Math.Max(pInfo.Health, 0) + (int)ped.InjuryHealthThreshold;
		ped.Armor = Math.Max(pInfo.Armor, 0);
		List<PedSpawnInfo.ArmorPedComponent> armorIfComponent = pInfo.ArmorIfComponent;
		if (armorIfComponent != null && armorIfComponent.Count > 0)
		{
			foreach (PedSpawnInfo.ArmorPedComponent item5 in pInfo.ArmorIfComponent)
			{
				if (ped.GetComponentDrawable(item5.Component) == item5.Drawable)
				{
					ped.Armor += Math.Max(item5.Armor, 0);
				}
			}
		}
		if (pInfo.Juggernaut)
		{
			Log.Write(Log.Level.INFO, "JuggCheck", "Making a Juggernaut, JuggType = " + pInfo.JuggernautType);
			Juggernaut_AI.SetPedAttributes(ped, pInfo.JuggernautType);
		}
		if (pInfo.K9)
		{
			Log.Write(Log.Level.INFO, "K9Check", "Making a K9");
			K9_AI.SetDogAttributes(ped);
		}
		else
		{
			List<WeaponSet> weaponSets = pInfo.Loadout.WeaponSets;
			if (weaponSets != null && weaponSets.Count > 0)
			{
				ped.Weapons.RemoveAll();
				foreach (WeaponSet ws in pInfo.Loadout.WeaponSets)
				{
					WeightedList<WeaponInfo> weapons = ws.Weapons;
					if (weapons == null || weapons.Count != 0)
					{
						if (ws.PassengerOnly && ped.IsDriving())
						{
							Log.Write(Log.Level.VERBOSE, "GivePedWeapons", "PassengerOnly Weapon, skipping driver");
						}
						else
						{
							ped.GiveWeapon(ws.Weapons.RandomElement());
						}
					}
				}
				ped.Weapons.Select(ped.Weapons.BestWeapon, equipNow: true);
				Log.Write(Log.Level.VERBOSE, "GivePedWeapons", "Ped current weapon shows as " + ped.Weapons.Current.WeaponName());
			}
			else
			{
				if (pInfo.Loadout.RemoveAllWeapons)
				{
					ped.Weapons.RemoveAll();
				}
				Log.Write(Log.Level.VERBOSE, "GivePedWeapons", $"No weapons were specified for this ped: {ped.Handle}");
			}
		}
		if (pInfo.BlipInfo.HasValue)
		{
			BlipManager.TrackPedBlip(ped, pInfo.BlipInfo, bDerivativeTrack: false, bAllowBlipNonLawPeds: true);
		}
	}

	public static void ApplySpawnInfo(this Vehicle vehicle, VehicleSpawnInfo vInfo, string agency = "")
	{
		string displayname = vehicle.DisplayName;
		if (!string.IsNullOrEmpty(vInfo.ForceSirenHash) && Me.IsWanted)
		{
			Log.Write(Log.Level.VERBOSE, "ForceSirenHash", "Override siren for this vehicle " + displayname + " with: " + vInfo.ForceSirenHash);
			vehicle.SetSirenAudioHash(StringHash.AtStringHashUtf8(vInfo.ForceSirenHash));
		}
		if (vInfo.RandomColorVariation)
		{
			vehicle.RandomizeColorVariation();
		}
		List<int> colorVariations = vInfo.ColorVariations;
		if (colorVariations != null && colorVariations.Count > 0)
		{
			int randomvariation = vInfo.ColorVariations.RandomElement();
			if (randomvariation > -1 && randomvariation < vehicle.Mods.ColorCombinationCount)
			{
				vehicle.Mods.ColorCombination = randomvariation;
				Log.Write(Log.Level.VERBOSE, "CarVariations", $"Color index set to {randomvariation}");
			}
			else
			{
				Log.Write(Log.Level.VERBOSE, "CarVariations", "Color has an invalid index for " + displayname);
			}
		}
		List<VehicleSpawnInfo.ColorSet> vehicleColorSets = vInfo.VehicleColorSets;
		if (vehicleColorSets != null && vehicleColorSets.Count > 0)
		{
			VehicleSpawnInfo.ColorSet randomcolorset = vInfo.VehicleColorSets.RandomElement();
			if (randomcolorset.PrimaryColor > -1)
			{
				vehicle.Mods.PrimaryColor = (VehicleColor)randomcolorset.PrimaryColor;
				Log.Write(Log.Level.VERBOSE, "VehicleColorSets", $"Primary color index set to {randomcolorset.PrimaryColor}");
			}
			if (randomcolorset.SecondaryColor > -1)
			{
				vehicle.Mods.SecondaryColor = (VehicleColor)randomcolorset.SecondaryColor;
				Log.Write(Log.Level.VERBOSE, "VehicleColorSets", $"Secondary color index set to {randomcolorset.SecondaryColor}");
			}
			if (randomcolorset.PearlescentColor > -1)
			{
				vehicle.Mods.PearlescentColor = (VehicleColor)randomcolorset.PearlescentColor;
				Log.Write(Log.Level.VERBOSE, "VehicleColorSets", $"Perlescent color index set to {randomcolorset.PearlescentColor}");
			}
			if (randomcolorset.RimColor > -1)
			{
				vehicle.Mods.RimColor = (VehicleColor)randomcolorset.RimColor;
				Log.Write(Log.Level.VERBOSE, "VehicleColorSets", $"Rim color index set to {randomcolorset.RimColor}");
			}
			if (randomcolorset.TrimColor > -1)
			{
				vehicle.Mods.TrimColor = (VehicleColor)randomcolorset.TrimColor;
				Log.Write(Log.Level.VERBOSE, "VehicleColorSets", $"Trim color index set to {randomcolorset.TrimColor}");
			}
		}
		List<VehicleSpawnInfo.CustomColorSet> customColorSets = vInfo.CustomColorSets;
		if (customColorSets != null && customColorSets.Count > 0)
		{
			VehicleSpawnInfo.CustomColorSet randomcustomset = vInfo.CustomColorSets.RandomElement();
			if (randomcustomset.PrimaryColor != Color.Transparent)
			{
				vehicle.Mods.CustomPrimaryColor = randomcustomset.PrimaryColor;
				Log.Write(Log.Level.VERBOSE, "CustomColorSets", $"Primary color set to: A={randomcustomset.PrimaryColor.A}; R={randomcustomset.PrimaryColor.R}; G={randomcustomset.PrimaryColor.G}; B={randomcustomset.PrimaryColor.B}");
			}
			if (randomcustomset.SecondaryColor != Color.Transparent)
			{
				vehicle.Mods.CustomSecondaryColor = randomcustomset.SecondaryColor;
				Log.Write(Log.Level.VERBOSE, "CustomColorSets", $"Secondary color set to: A={randomcustomset.SecondaryColor.A}; R={randomcustomset.SecondaryColor.R}; G={randomcustomset.SecondaryColor.G}; B={randomcustomset.SecondaryColor.B}");
			}
		}
		if (vInfo.RandomLivery != VehicleSpawnInfo.LiveryMode.NeverRandomize)
		{
			vehicle.RandomizeLivery(vInfo.RandomLivery == VehicleSpawnInfo.LiveryMode.AlwaysRandomize);
		}
		List<KeyValuePair<int, int>> liveries = vInfo.Liveries;
		if (liveries != null && liveries.Count > 0)
		{
			int colorvariation = vehicle.Mods.ColorCombination;
			IEnumerable<KeyValuePair<int, int>> liveries2 = vInfo.Liveries.Where((KeyValuePair<int, int> lv) => lv.Value < 0 || lv.Value == colorvariation);
			if (liveries2.Any())
			{
				int livery = liveries2.RandomElement().Key;
				if (livery > -1 && livery < vehicle.Mods.LiveryCount)
				{
					vehicle.Mods.Livery = livery;
					Log.Write(Log.Level.VERBOSE, "Liveries", $"Assigned index {livery}");
				}
				else
				{
					Log.Write(Log.Level.VERBOSE, "Liveries", $"Index {livery} doesn't exist for this vehicle: {displayname}");
				}
			}
			else
			{
				Log.Write(Log.Level.VERBOSE, "Liveries", "No compatible indexes were found for this vehicle: " + displayname);
			}
		}
		List<KeyValuePair<int, bool>> extras = vInfo.Extras;
		if (extras != null && extras.Count > 0)
		{
			Log.Write(Log.Level.VERBOSE, "Extras", "Extras were enabled for this vehicle");
			foreach (KeyValuePair<int, bool> kvp in vInfo.Extras)
			{
				Log.Write(Log.Level.VERBOSE, "Extras", "Extras were added to this vehicle, extraID:" + kvp.Key + " with Value:" + kvp.Value);
				if (vehicle.Extras[(VehicleExtraIndex)kvp.Key].Exists())
				{
					vehicle.Extras[(VehicleExtraIndex)kvp.Key].Enabled = kvp.Value;
				}
				else
				{
					Log.Write(Log.Level.VERBOSE, "Extras", "ExtraID does not exist. ID:" + kvp.Key);
				}
			}
		}
		List<KeyValuePair<int, int>> modkits = vInfo.Modkits;
		if (modkits != null && modkits.Count > 0)
		{
			vehicle.Mods.InstallModKit();
			Log.Write(Log.Level.VERBOSE, "Modkits", "Modkits were enabled for this vehicle");
			foreach (KeyValuePair<int, int> mvp in vInfo.Modkits)
			{
				Log.Write(Log.Level.VERBOSE, "Modkits", "The following modkits were added to this vehicle, ModType:" + mvp.Key + " with Mod:" + mvp.Value);
				if (mvp.Key >= 17 && mvp.Key <= 22)
				{
					vehicle.Mods[(VehicleToggleModType)mvp.Key].IsInstalled = mvp.Value > 0;
				}
				else
				{
					vehicle.Mods[(VehicleModType)mvp.Key].Index = mvp.Value;
				}
			}
		}
		List<VehicleSpawnInfo.ModkitColorSet> modkitColorSets = vInfo.ModkitColorSets;
		if (modkitColorSets != null && modkitColorSets.Count > 0)
		{
			Log.Write(Log.Level.VERBOSE, "ModkitColorSets", "ModkitColorSets were set for this vehicle: " + displayname);
			VehicleSpawnInfo.ModkitColorSet modkitcolor = vInfo.ModkitColorSets.RandomElement();
			if (modkitcolor.PrimaryPaintType > -1 && modkitcolor.PrimaryColor > -1)
			{
				vehicle.SetPrimaryModColor(modkitcolor.PrimaryPaintType, (VehicleColor)modkitcolor.PrimaryColor, (VehicleColor)modkitcolor.PrimaryPearlescentColor);
				Log.Write(Log.Level.VERBOSE, "ModkitColorSets", $"Primary color is set to: PaintType={modkitcolor.PrimaryPaintType}; ColorIndex={modkitcolor.PrimaryColor}; PearlescentIndex={modkitcolor.PrimaryPearlescentColor}");
			}
			if (modkitcolor.SecondaryPaintType > -1 && modkitcolor.SecondaryColor > -1)
			{
				vehicle.SetSecondaryModColor(modkitcolor.SecondaryPaintType, (VehicleColor)modkitcolor.SecondaryColor);
				Log.Write(Log.Level.VERBOSE, "ModkitColorSets", $"Secondary color is set to: PaintType={modkitcolor.SecondaryPaintType}; ColorIndex={modkitcolor.SecondaryColor}");
			}
		}
		if (vInfo.LicensePlateIndex.HasValue)
		{
			vehicle.Mods.LicensePlateStyle = (LicensePlateStyle)vInfo.LicensePlateIndex.Value;
		}
		if (vInfo.BulletProofTires)
		{
			vehicle.CanTiresBurst = false;
			Log.Write(Log.Level.VERBOSE, "ApplyVehSpawnInfo", "Giving bullet proof tires");
		}
		if (vInfo.GunnerBlipInfo.HasValue || vInfo.BlipInfo.HasValue)
		{
			BlipManager.TrackVehicleBlip(vehicle, vInfo);
		}
		if (vInfo.VMS)
		{
			VehicleAI_Controller.LaunchAI(vehicle, new VMS_AI(vehicle, Storage.VMSInfoStorage, agency));
		}
	}

	public static void RandomizeLivery(this Vehicle vehicle, bool forcemodkit = false)
	{
		int liverycount = vehicle.Mods.LiveryCount;
		if (liverycount > 1)
		{
			int livery = vehicle.Mods.Livery;
			string displayname = vehicle.DisplayName;
			Log.Write(print: false, Log.Level.VERBOSE, "RandomizeLivery", $"Current livery for {displayname} is: {livery} / {liverycount}");
			if (!forcemodkit && livery < 0)
			{
				Log.Write(print: false, Log.Level.VERBOSE, "RandomizeLivery", "Modkit liveries are disabled for " + displayname + "!");
				return;
			}
			vehicle.Mods.Livery = RandomNumber.Get(liverycount);
			Log.Write(print: false, Log.Level.VERBOSE, "RandomizeLivery", $"New livery for {displayname} is: {vehicle.Mods.Livery} / {liverycount}");
		}
	}

	public static void RandomizeColorVariation(this Vehicle vehicle)
	{
		int variationcount = vehicle.Mods.ColorCombinationCount;
		if (variationcount > 1)
		{
			string displayname = vehicle.DisplayName;
			Log.Write(print: false, Log.Level.VERBOSE, "RandomizeColorVariation", $"Current variation for {displayname} is: {vehicle.Mods.ColorCombination} / {variationcount}");
			vehicle.Mods.ColorCombination = RandomNumber.Get(variationcount);
			Log.Write(print: false, Log.Level.VERBOSE, "RandomizeColorVariation", $"New variation for {displayname} is: {vehicle.Mods.ColorCombination} / {variationcount}");
		}
	}

	public static float GetLength(this (Vector3 min, Vector3 max) dim)
	{
		return dim.max.Y - dim.min.Y;
	}

	public static float GetWidth(this (Vector3 min, Vector3 max) dim)
	{
		return dim.max.X - dim.min.X;
	}

	public static float GetHeight(this (Vector3 min, Vector3 max) dim)
	{
		return dim.max.Z - dim.min.Z;
	}

	public static int GetComponentDrawable(this Ped p, PedComponentType componentId)
	{
		return Native.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, new InputArgument[2] { p, componentId });
	}

	public static int GetComponentTexture(this Ped p, PedComponentType componentId)
	{
		return Native.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, new InputArgument[2] { p, componentId });
	}

	public static int GetComponentDrawableCount(this Ped p, PedComponentType componentId)
	{
		return Native.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, new InputArgument[2] { p, componentId });
	}

	public static int GetComponentTextureCount(this Ped p, PedComponentType componentId, int drawableId)
	{
		return Native.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, new InputArgument[3] { p, componentId, drawableId });
	}

	public static void SetComponentVariation(this Ped p, PedComponentType componentId, int drawableId, int textureId = 0, int palleteId = 0)
	{
		Native.Call(Hash.SET_PED_COMPONENT_VARIATION, p, componentId, drawableId, textureId, palleteId);
	}

	public static int GetPropDrawable(this Ped p, PedPropAnchorPoint anchorId)
	{
		return Native.Call<int>(Hash.GET_PED_PROP_INDEX, new InputArgument[2] { p, anchorId });
	}

	public static int GetPropTexture(this Ped p, PedPropAnchorPoint anchorId)
	{
		return Native.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, new InputArgument[2] { p, anchorId });
	}

	public static int GetPropDrawableCount(this Ped p, PedPropAnchorPoint anchorId)
	{
		return Native.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, new InputArgument[2] { p, anchorId });
	}

	public static int GetPropTextureCount(this Ped p, PedPropAnchorPoint anchorId, int drawableId)
	{
		return Native.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, new InputArgument[3] { p, anchorId, drawableId });
	}

	public static void SetPropVariation(this Ped p, PedPropAnchorPoint anchorId, int drawableId, int textureId = 0, bool syncWithBlend = true)
	{
		Native.Call(Hash.SET_PED_PROP_INDEX, p, anchorId, drawableId, textureId, syncWithBlend);
	}

	public static void ClearProp(this Ped p, PedPropAnchorPoint anchorid)
	{
		Native.Call(Hash.CLEAR_PED_PROP, p, anchorid);
	}

	public static void ClearAllProps(this Ped p)
	{
		Native.Call(Hash.CLEAR_ALL_PED_PROPS, p);
	}

	public static void RandomizeProps(this Ped p)
	{
		Native.Call(Hash.SET_PED_RANDOM_PROPS, p);
	}

	public static bool MatchesWithComponentInfo(this Ped p, PedComponentType componentId, PedComponentInfo info)
	{
		if (componentId < PedComponentType.Face || componentId > PedComponentType.Torso2)
		{
			return false;
		}
		int drawableId = info.Drawable;
		if (drawableId >= 0 && p.GetComponentDrawable(componentId) != drawableId)
		{
			return false;
		}
		int textureId = info.Texture;
		if (textureId >= 0 && p.GetComponentTexture(componentId) != textureId)
		{
			return false;
		}
		return true;
	}

	public static bool ApplyComponentInfo(this Ped p, PedComponentType componentId, PedComponentInfo info)
	{
		if (componentId < PedComponentType.Face || componentId > PedComponentType.Torso2)
		{
			return false;
		}
		int drawableId = info.Drawable;
		if (drawableId < 0)
		{
			return false;
		}
		int drawableCount = p.GetComponentDrawableCount(componentId);
		if (drawableId >= drawableCount)
		{
			return false;
		}
		int textureId = info.Texture;
		int textureCount = p.GetComponentTextureCount(componentId, info.Drawable);
		if (textureId >= textureCount)
		{
			return false;
		}
		if (textureId < 0)
		{
			textureId = RandomNumber.Get(0, textureCount);
		}
		p.SetComponentVariation(componentId, drawableId, textureId);
		return true;
	}

	public static bool MatchesWithPropInfo(this Ped p, PedPropAnchorPoint anchorId, PedPropInfo info)
	{
		if (anchorId < PedPropAnchorPoint.Head || anchorId > PedPropAnchorPoint.Hip)
		{
			return false;
		}
		int drawableId = info.Drawable;
		if (drawableId >= -1)
		{
			if (p.GetPropDrawable(anchorId) != drawableId)
			{
				return false;
			}
			if (drawableId == -1)
			{
				return true;
			}
		}
		int textureId = info.Texture;
		if (textureId >= 0 && p.GetPropTexture(anchorId) != textureId)
		{
			return false;
		}
		return true;
	}

	public static bool ApplyPropInfo(this Ped p, PedPropAnchorPoint anchorId, PedPropInfo info)
	{
		if (anchorId < PedPropAnchorPoint.Head || anchorId > PedPropAnchorPoint.Hip)
		{
			return false;
		}
		int drawableId = info.Drawable;
		if (drawableId < 0)
		{
			if (!info.RemoveIf.HasValue)
			{
				p.ClearProp(anchorId);
				return true;
			}
			var (component, drawable) = info.RemoveIf.Value;
			if (p.GetComponentDrawable(component) == drawable)
			{
				p.ClearProp(anchorId);
				Log.Write(Log.Level.VERBOSE, "ApplyPropInfo", $"Ped [{p.Handle}] is using a Component marked by RemoveIf! CompID {(int)info.RemoveIf.Value.Component} DrawID {info.RemoveIf.Value.Drawable}");
				Log.Write(Log.Level.VERBOSE, "ApplyPropInfo", $"Removing Prop with AnchorID {(int)anchorId} from this ped: {p.Handle}");
			}
			return true;
		}
		int drawableCount = p.GetPropDrawableCount(anchorId);
		if (drawableId >= drawableCount)
		{
			return false;
		}
		int textureId = info.Texture;
		int textureCount = p.GetPropTextureCount(anchorId, drawableId);
		if (textureId >= textureCount)
		{
			return false;
		}
		if (textureId < 0)
		{
			textureId = RandomNumber.Get(0, textureCount);
		}
		p.SetPropVariation(anchorId, drawableId, textureId);
		return true;
	}

	public static bool IsDayTime(this GameClockDateTime datetime)
	{
		return datetime.Time.IsDayTime();
	}

	public static bool IsDayTime(this GameClockTime time)
	{
		if (time.Hour > 6)
		{
			return time.Hour < 19;
		}
		return false;
	}

	public static bool TryAdd<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, TValue value)
	{
		try
		{
			dictionary.Add(key, value);
		}
		catch (ArgumentException)
		{
			return false;
		}
		return true;
	}

	public static Dictionary<TKey, TValue> TrimExcess<TKey, TValue>(this Dictionary<TKey, TValue> dictionary)
	{
		if (dictionary == null || dictionary.Count == 0)
		{
			return dictionary;
		}
		Dictionary<TKey, TValue> newDictionary = new Dictionary<TKey, TValue>(dictionary.Count, dictionary.Comparer);
		foreach (KeyValuePair<TKey, TValue> kvp in dictionary)
		{
			newDictionary.Add(kvp.Key, kvp.Value);
		}
		return newDictionary;
	}

	public static void Shuffle<T>(this T[] array)
	{
		int n = array.Length;
		while (n > 1)
		{
			int k = RandomNumber.Get(n--);
			int num = k;
			int num2 = n;
			T val = array[n];
			T val2 = array[k];
			array[num] = val;
			array[num2] = val2;
		}
	}

	public static T RandomElement<T>(this IEnumerable<T> enumerable)
	{
		if (enumerable == null || !enumerable.Any())
		{
			return default(T);
		}
		return enumerable.ElementAtOrDefault(RandomNumber.Get(enumerable.Count()));
	}

	public static T GetClosestTo<T>(this IEnumerable<T> enumerable, Vector3 position) where T : ISpatial
	{
		T closest = default(T);
		if (enumerable == null || !enumerable.Any())
		{
			return closest;
		}
		float mindist = float.MaxValue;
		foreach (T item in enumerable)
		{
			float dist = position.DistanceToSquared(item.Position);
			if (dist <= mindist)
			{
				closest = item;
				mindist = dist;
			}
		}
		return closest;
	}

	public static XAttribute AttributeIgnoreCase(this XElement element, string localName)
	{
		return element.Attributes().FirstOrDefault((XAttribute x) => string.Equals(x.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase));
	}

	public static XElement ElementIgnoreCase(this XElement element, string localName)
	{
		return element.Elements().FirstOrDefault((XElement x) => string.Equals(x.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase));
	}
}
