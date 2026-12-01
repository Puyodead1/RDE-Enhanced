using GTA;
using SixStar.Enums;

namespace SixStar.AI.Definitions;

public static class Juggernaut_AI
{
	public static void SetPedAttributes(Ped ped, JuggernautType type)
	{
		if (ped.IsUsable())
		{
			ped.CanSufferCriticalHits = false;
			ped.SetPhysicalFlag(PhysicalFlags.NotDamagedBySmoke, toggle: true);
			ped.SetPhysicalFlag(PhysicalFlags.NotDamagedBySteam, toggle: true);
			ped.SetPhysicalFlag(PhysicalFlags.NotDamagedByFlames, toggle: true);
			switch (type)
			{
			case JuggernautType.Light:
				ped.SetRagdollBlockingFlags(RagdollBlockingFlags.Electrocution);
				break;
			case JuggernautType.Heavy:
				ped.SetPhysicalFlag(PhysicalFlags.NotDamagedByMelee, toggle: true);
				ped.SetRagdollBlockingFlags(RagdollBlockingFlags.BulletImpact | RagdollBlockingFlags.Electrocution);
				break;
			}
			ped.SetConfigFlag(PedConfigFlagToggles.DisableHurt, value: true);
			ped.SetConfigFlag(PedConfigFlagToggles.DisableGoToWritheWhenInjured, value: true);
			ped.SetCombatAttribute(CombatAttributes.AlwaysFlee, activeSkill: false);
			ped.SetCombatAttribute(CombatAttributes.AlwaysFight, activeSkill: true);
			ped.SetCombatAttribute(CombatAttributes.AlwaysEquipBestWeapon, activeSkill: true);
			ped.SetCombatAttribute(CombatAttributes.CanFightArmedPedsWhenNotArmed, activeSkill: true);
			ped.SetFleeAttributes(FleeAttributes.NeverFlee, activeSkill: true);
			Log.Write(Log.Level.INFO, "MakeJuggernaut", $"{type} Juggernaut created successfully for this ped: {ped.Handle}");
		}
	}
}
