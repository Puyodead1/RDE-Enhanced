using System;

namespace GTA;

[Flags]
public enum CanTargetOptions
{
	DoDirectionalTest = 1,
	IgnoreTargetsCover = 2,
	IgnoreVehicles = 4,
	TargetInVehicle = 0x40,
	UseFOVPerception = 0x100,
	TargetIsWantedAndInHeli = 0x800,
	UseCoverVantagePoint = 0x1000,
	UseExtendedCombatRange = 0x10000,
	IgnoreVehicleThisPedIsIn = 0x20000,
	TargetInUnknownVehicleOrBush = 0x40000
}
