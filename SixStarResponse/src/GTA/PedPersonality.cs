using System;
using System.Runtime.InteropServices;

namespace GTA;

[StructLayout(LayoutKind.Explicit, Size = 184)]
internal struct PedPersonality
{
	public enum PersonalityAffluence
	{
		Poor,
		Average,
		Rich
	}

	public enum PersonalityTechSavvy
	{
		Low,
		High
	}

	[FieldOffset(0)]
	public AtHashValue PersonalityName;

	[FieldOffset(4)]
	public AtHashValue DefaultWeaponLoadout;

	[FieldOffset(8)]
	public AtHashValue Bravery;

	[FieldOffset(12)]
	public AtHashValue AgitatedPersonality;

	[FieldOffset(16)]
	public AtHashValue Criminality;

	[FieldOffset(20)]
	public AtHashValue AgitationTriggers;

	[FieldOffset(24)]
	public unsafe AtHashValue* WeaponAnimations;

	[FieldOffset(32)]
	public ushort WeaponAnimations_Count;

	[FieldOffset(34)]
	public ushort WeaponAnimations_Capacity;

	[FieldOffset(40)]
	public AtHashValue AmbientAudio;

	[FieldOffset(44)]
	public AtHashValue WitnessPersonality;

	[FieldOffset(48)]
	public uint Agility_Flags;

	[FieldOffset(52)]
	public float Agility_MovementCostModifier;

	[FieldOffset(56)]
	public float AttackStrengthMin;

	[FieldOffset(60)]
	public float AttackStrengthMax;

	[FieldOffset(64)]
	public float StaminaEfficiency;

	[FieldOffset(68)]
	public float ArmourEfficiency;

	[FieldOffset(72)]
	public float HealthRegenEfficiency;

	[FieldOffset(76)]
	public float ExplosiveDamageMod;

	[FieldOffset(80)]
	public float HandGunDamageMod;

	[FieldOffset(84)]
	public float RifleDamageMod;

	[FieldOffset(88)]
	public float SmgDamageMod;

	[FieldOffset(92)]
	public float PopulationFleeMod;

	[FieldOffset(96)]
	public float HotwireRate;

	[FieldOffset(100)]
	public uint MotivationMin;

	[FieldOffset(104)]
	public uint MotivationMax;

	[FieldOffset(112)]
	public uint VehicleTypes;

	[FieldOffset(120)]
	public byte DrivingAbilityMin;

	[FieldOffset(121)]
	public byte DrivingAbilityMax;

	[FieldOffset(122)]
	public byte DrivingAggressivenessMin;

	[FieldOffset(123)]
	public byte DrivingAggressivenessMax;

	[FieldOffset(124)]
	public bool IsMale;

	[FieldOffset(125)]
	public bool IsHuman;

	[FieldOffset(126)]
	public bool ShouldRewardMoneyOnDeath;

	[FieldOffset(127)]
	public bool IsGang;

	[FieldOffset(128)]
	public bool IsSecurity;

	[FieldOffset(129)]
	public bool IsWeird;

	[FieldOffset(130)]
	public bool IsDangerousAnimal;

	[FieldOffset(131)]
	public bool CausesRumbleWhenCollidesWithPlayer;

	[FieldOffset(132)]
	public bool AllowSlowCruisingWithMusic;

	[FieldOffset(133)]
	public bool AllowRoadCrossHurryOnLightChange;

	[FieldOffset(136)]
	public PersonalityAffluence Affluence;

	[FieldOffset(140)]
	public PersonalityTechSavvy TechSavvy;

	[FieldOffset(144)]
	public AtHashValue MovementModes;

	[FieldOffset(152)]
	public IntPtr MovementModesPtr;

	[FieldOffset(160)]
	public IntPtr CriminalityPtr;

	[FieldOffset(168)]
	public AtHashValue WeaponAnimsFPSIdle;

	[FieldOffset(172)]
	public AtHashValue WeaponAnimsFPSRNG;

	[FieldOffset(176)]
	public AtHashValue WeaponAnimsFPSLT;

	[FieldOffset(180)]
	public AtHashValue WeaponAnimsFPSScope;
}
