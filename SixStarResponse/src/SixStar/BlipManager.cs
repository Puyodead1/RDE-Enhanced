using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using GTA;
using SixStar.Objects;

namespace SixStar;

[ScriptAttributes(NoDefaultInstance = true)]
public class BlipManager : Script
{
	private class BlippedEntity
	{
		public readonly Entity Entity;

		public Ped PedHook;

		public List<Ped> VehicleOccupants;

		public BlipInfo? BlipInfo;

		public VehicleSpawnInfo? VehicleInfo;

		public Blip CurrentBlip;

		public BlipColor Color1;

		public BlipColor Color2;

		public bool IsColor2;

		public bool IsFlashing;

		public int FlashTime;

		public bool FadeIn;

		public bool DerivativeTrack;

		public bool IgnoreLawCheck;

		public bool IgnoreFlagCheck;

		public bool DontBlip;

		private BlippedEntity(Entity entity, bool derivative, bool ignoreLawCheck, bool ignoreFlagCheck)
		{
			Entity = entity;
			PedHook = entity as Ped;
			VehicleOccupants = null;
			CurrentBlip = null;
			BlipInfo = null;
			VehicleInfo = null;
			Color1 = BlipColor.Red;
			Color2 = BlipColor.Red;
			FlashTime = 0;
			IsFlashing = false;
			IsColor2 = false;
			FadeIn = true;
			DerivativeTrack = derivative;
			IgnoreLawCheck = ignoreLawCheck;
			IgnoreFlagCheck = ignoreFlagCheck;
		}

		public BlippedEntity(Ped ped, BlipInfo? binfo, bool derivative, bool ignoreLawCheck, bool ignoreFlagCheck)
			: this(ped, derivative, ignoreLawCheck, ignoreFlagCheck)
		{
			BlipInfo = binfo;
		}

		public BlippedEntity(Vehicle vehicle, VehicleSpawnInfo? vinfo, bool derivative, bool ignoreLawCheck, bool ignoreFlagCheck)
			: this(vehicle, derivative, ignoreLawCheck, ignoreFlagCheck)
		{
			VehicleInfo = vinfo;
		}

		public void RemoveBlip(bool fade = true)
		{
			CurrentBlip?.RemoveBlip();
			CurrentBlip = null;
			FadeIn |= fade;
		}
	}

	public static readonly BlipInfo GenericEnemyBlip = new BlipInfo
	{
		Color = BlipColor.Red,
		Color2 = BlipColor.Red,
		Sprite = BlipSprite.Standard,
		Size = 0.7f
	};

	public static readonly BlipInfo GenericArmyBlip = new BlipInfo
	{
		Color = BlipColor.NetPlayer11,
		Color2 = BlipColor.NetPlayer6,
		Sprite = BlipSprite.Standard,
		Size = 0.7f,
		FlashBlip = true
	};

	public static readonly BlipInfo GenericCopBlip = new BlipInfo
	{
		Color = BlipColor.RedDark,
		Color2 = BlipColor.BlueDark,
		Sprite = BlipSprite.PoliceOfficer,
		Size = 0.4f,
		FlashBlip = true
	};

	private static BlipManager Instance;

	private const float BlipSizeForPeds = 0.7f;

	private const float BlipSizeForCars = 1f;

	private const float BlipSizeForCopPeds = 0.4f;

	private const float BlipSizeForCopCars = 0.4f;

	private const float BlipSizeForCopHelis = 0.8f;

	private const int BlipFlashIntervalMs = 500;

	private const string HookKey = "BlipManager";

	private static readonly Dictionary<Vehicle, BlippedEntity> BlipTrackedVehicles = new Dictionary<Vehicle, BlippedEntity>();

	private static readonly Dictionary<Ped, BlippedEntity> BlipTrackedPeds = new Dictionary<Ped, BlippedEntity>();

	private static int SystemTimeBeforeFlashUpdate = Environment.TickCount;

	private static bool DisplayBlipCones = false;

	private static bool IsWantedHudActive = false;

	public static bool ShowBlips = true;

	public static bool ShowBlipHeading = false;

	private static bool UseHookForUIUpdate => UIHook.IsThreadRunning("BlipManager");

	[DllImport("RDE_Auxiliary.asi")]
	[return: MarshalAs(UnmanagedType.I1)]
	private static extern bool SuppressBlipsForPointer(IntPtr ptr);

	[DllImport("RDE_Auxiliary.asi")]
	[return: MarshalAs(UnmanagedType.I1)]
	private static extern bool ClearBlipPointerSuppressionList();

	public BlipManager()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
		Instance = Instance ?? this;
		UIHook.AddThread("BlipManager", delegate
		{
			ProcessUI();
		});
	}

	public static BlipInfo GetGenericBlipInfo(Ped pPed)
	{
		switch (pPed.PedType)
		{
		case PedType.Cop:
		case PedType.Swat:
			return GenericCopBlip;
		case PedType.Army:
			return GenericArmyBlip;
		default:
			return GenericEnemyBlip;
		}
	}

	private static float GetBlipSizeForSprite(BlipSprite? eSprite, bool bIsVehicle)
	{
		float size = (IsSpriteCop(eSprite) ? 0.4f : 0.7f);
		if (bIsVehicle)
		{
			if (eSprite == BlipSprite.PoliceHelicopterAnimated)
			{
				return 0.8f;
			}
			size = (IsSpriteCop(eSprite) ? 0.4f : 1f);
		}
		return size;
	}

	private static bool IsSpriteGeneric(BlipSprite? eSprite)
	{
		switch (eSprite)
		{
		case null:
		case BlipSprite.Standard:
		case BlipSprite.PoliceOfficer:
		case BlipSprite.PoliceOfficer2:
		case BlipSprite.PoliceCarDot:
			return true;
		default:
			return false;
		}
	}

	private static bool IsSpriteCop(BlipSprite? eSprite)
	{
		switch (eSprite)
		{
		case BlipSprite.PoliceOfficer:
		case BlipSprite.PoliceHelicopterAnimated:
		case BlipSprite.PoliceOfficer2:
		case BlipSprite.PoliceCarDot:
			return true;
		default:
			return false;
		}
	}

	public static bool IsSpriteFixedColor(BlipSprite eSprite)
	{
		if (eSprite == BlipSprite.PoliceOfficer || eSprite == BlipSprite.PoliceHelicopterAnimated || (uint)(eSprite - 41) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static void ImplementBlip(BlippedEntity pBlipped, BlipInfo rBlipInfo)
	{
		if (!IsWantedHudActive && !rBlipInfo.DisplayWhenNotWanted)
		{
			pBlipped.RemoveBlip();
			return;
		}
		if (!rBlipInfo.Sprite.HasValue && !rBlipInfo.Color.HasValue && !rBlipInfo.ShowOnLegend.HasValue)
		{
			pBlipped.RemoveBlip();
			return;
		}
		if (!rBlipInfo.DoesBlipMatch(pBlipped.CurrentBlip, pBlipped.IsColor2))
		{
			pBlipped.RemoveBlip(fade: false);
		}
		if (pBlipped.PedHook.IsDeadOrDying())
		{
			pBlipped.RemoveBlip();
			return;
		}
		if (!pBlipped.IgnoreLawCheck && !pBlipped.PedHook.IsLawEnforcement())
		{
			pBlipped.RemoveBlip();
			return;
		}
		if (!pBlipped.IgnoreFlagCheck && (pBlipped.PedHook.GetConfigFlag(PedConfigFlagToggles.DontBlip) || pBlipped.PedHook.GetConfigFlag(PedConfigFlagToggles.DontBlipCop) || pBlipped.PedHook.GetConfigFlag(PedConfigFlagToggles.DontBlipNotSynced)))
		{
			pBlipped.RemoveBlip();
			return;
		}
		if (pBlipped.Entity == pBlipped.PedHook)
		{
			SuppressBlipsForPointer(pBlipped.Entity.MemoryAddress);
		}
		if (pBlipped.Entity is Vehicle { Driver: var pDriver } && !pDriver.IsDeadOrDying())
		{
			SuppressBlipsForPointer(pDriver.MemoryAddress);
		}
		Blip pBlip = pBlipped.CurrentBlip;
		if (!pBlip.IsUsable())
		{
			if (pBlipped.PedHook.GetPhysicalFlag(PhysicalFlags.CreatedBlip))
			{
				return;
			}
			pBlip = (pBlipped.CurrentBlip = pBlipped.PedHook.AddBlip());
			if (!pBlip.IsUsable())
			{
				return;
			}
			BlipInfo rDefaultBlip = GetGenericBlipInfo(pBlipped.PedHook);
			pBlip.Sprite = rBlipInfo.Sprite ?? (rBlipInfo.Color.HasValue ? BlipSprite.Standard : (rDefaultBlip.Sprite ?? BlipSprite.Standard));
			pBlip.Scale = rBlipInfo.Size ?? GetBlipSizeForSprite(pBlip.Sprite, pBlipped.Entity is Vehicle);
			if (string.IsNullOrEmpty(rBlipInfo.Text))
			{
				pBlip.DisplayType = BlipDisplayType.BothMapNoSelectable;
				pBlip.IsHiddenOnLegend = true;
			}
			else
			{
				pBlip.Name = rBlipInfo.Text;
				pBlip.CategoryType = (BlipCategoryType)6;
				pBlip.DisplayType = BlipDisplayType.BothMapSelectable;
				pBlip.IsHiddenOnLegend = false;
			}
			pBlip.ShowsHeadingIndicator = ShowBlipHeading;
			pBlipped.IsFlashing = (rBlipInfo.FlashBlip ?? rDefaultBlip.FlashBlip) == true;
			pBlipped.Color1 = rBlipInfo.Color ?? rDefaultBlip.Color ?? BlipColor.Red;
			if (pBlipped.IsFlashing)
			{
				pBlipped.Color2 = rBlipInfo.Color2 ?? rDefaultBlip.Color2 ?? BlipColor.Red;
			}
			pBlipped.FlashTime = 0;
			pBlipped.IsColor2 = false;
			pBlipped.IsFlashing &= (pBlipped.Color1 != pBlipped.Color2) & !IsSpriteFixedColor(pBlip.Sprite);
			if (!IsSpriteFixedColor(pBlip.Sprite))
			{
				pBlip.Color = pBlipped.Color1;
			}
			if (rBlipInfo.Alpha.HasValue)
			{
				pBlip.Alpha = (pBlipped.FadeIn ? Math.Min(rBlipInfo.Alpha.Value, 64) : rBlipInfo.Alpha.Value);
			}
			else if (pBlipped.FadeIn)
			{
				pBlip.Alpha = 64;
			}
		}
		else if (pBlipped.FadeIn)
		{
			int iAlpha = pBlip.Alpha;
			int iAlphaTarget = rBlipInfo.Alpha ?? 255;
			if (iAlpha != iAlphaTarget)
			{
				pBlip.Alpha = Math.Min(iAlpha + 32, iAlphaTarget);
			}
			else
			{
				pBlipped.FadeIn = false;
			}
		}
		pBlip.ShowVisionCone(DisplayBlipCones);
		if (rBlipInfo.RotateBlip == true)
		{
			pBlip.RotationFloat = pBlipped.Entity.Heading;
		}
	}

	private static void ImplementBlips()
	{
		ClearBlipPointerSuppressionList();
		foreach (KeyValuePair<Ped, BlippedEntity> rPedBlip in BlipTrackedPeds)
		{
			if (!rPedBlip.Value.DontBlip)
			{
				try
				{
					ImplementPedBlip(rPedBlip.Key, rPedBlip.Value);
				}
				catch (Exception text)
				{
					Log.Write(print: true, Log.Level.ERROR, $"BlipManager-PedBlip [{rPedBlip.Key?.Handle}]", text);
					rPedBlip.Value.RemoveBlip();
					rPedBlip.Value.DontBlip = true;
				}
			}
		}
		foreach (KeyValuePair<Vehicle, BlippedEntity> rVehicleBlip in BlipTrackedVehicles)
		{
			if (!rVehicleBlip.Value.DontBlip)
			{
				try
				{
					ImplementVehicleBlip(rVehicleBlip.Key, rVehicleBlip.Value);
				}
				catch (Exception text2)
				{
					Log.Write(print: true, Log.Level.ERROR, $"BlipManager-VehicleBlip [{rVehicleBlip.Key?.Handle}]", text2);
					rVehicleBlip.Value.RemoveBlip();
					rVehicleBlip.Value.DontBlip = true;
				}
			}
		}
	}

	private static void ImplementPedBlip(Ped pPed, BlippedEntity pBlipped)
	{
		if (!pBlipped.BlipInfo.HasValue || pPed.IsInVehicle())
		{
			pBlipped.RemoveBlip();
		}
		else
		{
			ImplementBlip(pBlipped, pBlipped.BlipInfo.Value);
		}
	}

	private static void ImplementVehicleBlip(Vehicle pVehicle, BlippedEntity pBlipped)
	{
		Ped pDriver = pVehicle.Driver;
		Ped pPedHook = ((!pDriver.IsDeadOrDying()) ? pDriver : null);
		BlipInfo? rBlipInfo = pBlipped.VehicleInfo?.BlipInfo;
		if (pBlipped.VehicleInfo?.GunnerSeats != null)
		{
			if (!(pPedHook == null))
			{
				ref VehicleSpawnInfo? vehicleInfo = ref pBlipped.VehicleInfo;
				if (!vehicleInfo.HasValue || !vehicleInfo.GetValueOrDefault().GunnerBlipInfo.HasValue)
				{
					goto IL_00f6;
				}
			}
			VehicleSpawnInfo rVehicleInfo = pBlipped.VehicleInfo.Value;
			for (int i = 0; i < rVehicleInfo.GunnerSeats.Count; i++)
			{
				Ped pGunner = pVehicle.GetPedOnSeat(rVehicleInfo.GunnerSeats[i]);
				if (!pGunner.IsDeadOrDying())
				{
					pPedHook = pPedHook ?? pGunner;
					rBlipInfo = rVehicleInfo.GunnerBlipInfo ?? rBlipInfo;
					break;
				}
			}
		}
		goto IL_00f6;
		IL_00f6:
		ref BlipInfo? blipInfo = ref pBlipped.BlipInfo;
		if (blipInfo.HasValue && !blipInfo.GetValueOrDefault().Equals(rBlipInfo))
		{
			pBlipped.RemoveBlip();
		}
		Ped pedHook = pBlipped.PedHook;
		if ((object)pedHook != null && !pedHook.Equals(pPedHook))
		{
			pBlipped.RemoveBlip(fade: false);
		}
		pBlipped.PedHook = pPedHook;
		pBlipped.BlipInfo = rBlipInfo;
		if (pPedHook == null)
		{
			pBlipped.RemoveBlip();
			return;
		}
		BlipInfo? rPedBlipInfo = (BlipTrackedPeds.TryGetValue(pPedHook, out var pBlippedPed) ? pBlippedPed.BlipInfo : ((BlipInfo?)null));
		if (IsSpriteGeneric(rPedBlipInfo?.Sprite))
		{
			foreach (Ped pPed in pBlipped.VehicleOccupants)
			{
				if (BlipTrackedPeds.TryGetValue(pPed, out pBlippedPed) && !IsSpriteGeneric(pBlippedPed.BlipInfo?.Sprite))
				{
					rPedBlipInfo = pBlippedPed.BlipInfo;
					break;
				}
			}
		}
		if (!rPedBlipInfo.HasValue)
		{
			if (!pBlipped.BlipInfo.HasValue)
			{
				pBlipped.RemoveBlip();
				return;
			}
			rPedBlipInfo = GetGenericBlipInfo(pPedHook);
		}
		BlipInfo rFinalBlipInfo = pBlipped.BlipInfo.GetValueOrDefault();
		if (IsSpriteGeneric(rFinalBlipInfo.Sprite) && (!rFinalBlipInfo.Sprite.HasValue || !IsSpriteGeneric(rPedBlipInfo?.Sprite)))
		{
			switch (pVehicle.Type)
			{
			case VehicleType.Helicopter:
				rFinalBlipInfo.Sprite = (IsSpriteCop(rPedBlipInfo?.Sprite) ? BlipSprite.PoliceHelicopterAnimated : BlipSprite.HelicopterAnimated);
				break;
			case VehicleType.Plane:
				rFinalBlipInfo.Sprite = BlipSprite.Jet;
				rFinalBlipInfo.RotateBlip = rFinalBlipInfo.RotateBlip ?? true;
				break;
			case VehicleType.Submarine:
				rFinalBlipInfo.Sprite = BlipSprite.Kosatka;
				rFinalBlipInfo.RotateBlip = rFinalBlipInfo.RotateBlip ?? true;
				break;
			default:
				if (rPedBlipInfo.HasValue && rPedBlipInfo.GetValueOrDefault().Sprite.HasValue)
				{
					rFinalBlipInfo.Sprite = rPedBlipInfo?.Sprite;
				}
				else if (!rFinalBlipInfo.Sprite.HasValue)
				{
					if ((rFinalBlipInfo.Color ?? rPedBlipInfo?.Color).HasValue)
					{
						rFinalBlipInfo.Sprite = BlipSprite.Standard;
						break;
					}
					BlipInfo genericBlip = GetGenericBlipInfo(pPedHook);
					rFinalBlipInfo.Sprite = genericBlip.Sprite;
					rFinalBlipInfo.Color = genericBlip.Color;
					rFinalBlipInfo.Color2 = rFinalBlipInfo.Color2 ?? genericBlip.Color2;
					rFinalBlipInfo.FlashBlip = rFinalBlipInfo.FlashBlip ?? genericBlip.FlashBlip;
				}
				break;
			}
		}
		rFinalBlipInfo.Color = rFinalBlipInfo.Color ?? rPedBlipInfo?.Color;
		rFinalBlipInfo.Color2 = rFinalBlipInfo.Color2 ?? rPedBlipInfo?.Color2;
		rFinalBlipInfo.FlashBlip = rFinalBlipInfo.FlashBlip ?? rPedBlipInfo?.FlashBlip;
		rFinalBlipInfo.RotateBlip = rFinalBlipInfo.RotateBlip ?? rPedBlipInfo?.RotateBlip;
		rFinalBlipInfo.Text = rFinalBlipInfo.Text ?? rPedBlipInfo?.Text;
		rFinalBlipInfo.ShowOnLegend = rFinalBlipInfo.ShowOnLegend ?? rPedBlipInfo?.ShowOnLegend;
		rFinalBlipInfo.DisplayWhenNotWanted = rFinalBlipInfo.DisplayWhenNotWanted || (rPedBlipInfo?.DisplayWhenNotWanted ?? false);
		ImplementBlip(pBlipped, rFinalBlipInfo);
	}

	private static void FlashBlips()
	{
		int tickCount = Environment.TickCount;
		int iTimeStep = tickCount - SystemTimeBeforeFlashUpdate;
		SystemTimeBeforeFlashUpdate = tickCount;
		foreach (BlippedEntity pBlipped in BlipTrackedPeds.Values)
		{
			try
			{
				FlashBlip(pBlipped, iTimeStep);
			}
			catch (Exception text)
			{
				Log.Write(Log.Level.ERROR, "BlipManager", text);
				pBlipped.RemoveBlip();
				pBlipped.DontBlip = true;
			}
		}
		foreach (BlippedEntity pBlipped2 in BlipTrackedVehicles.Values)
		{
			try
			{
				FlashBlip(pBlipped2, iTimeStep);
			}
			catch (Exception text2)
			{
				Log.Write(Log.Level.ERROR, "BlipManager", text2);
				pBlipped2.RemoveBlip();
				pBlipped2.DontBlip = true;
			}
		}
	}

	private static void FlashBlip(BlippedEntity pBlipped, int iTimeStep)
	{
		if (!pBlipped.IsFlashing)
		{
			return;
		}
		pBlipped.FlashTime += iTimeStep;
		if (pBlipped.FlashTime >= 500)
		{
			pBlipped.FlashTime %= 500;
			pBlipped.IsColor2 = !pBlipped.IsColor2;
			Blip pBlip = pBlipped.CurrentBlip;
			if (pBlip.IsUsable())
			{
				pBlip.Color = (pBlipped.IsColor2 ? pBlipped.Color2 : pBlipped.Color1);
			}
		}
	}

	private static void UntrackEntities()
	{
		if (BlipTrackedPeds.Count > 0)
		{
			foreach (KeyValuePair<Ped, BlippedEntity> rPedBlip in BlipTrackedPeds.ToList())
			{
				Ped pPed = rPedBlip.Key;
				BlippedEntity pBlipped = rPedBlip.Value;
				try
				{
					if (pPed.IsDeadOrDying() || (pBlipped.DerivativeTrack && !pPed.IsInVehicle()))
					{
						pBlipped.RemoveBlip();
						BlipTrackedPeds.Remove(pPed);
					}
				}
				catch (Exception text)
				{
					Log.Write(print: true, Log.Level.ERROR, $"BlipManager-PedBlip [{pPed?.Handle}]", text);
					pBlipped.RemoveBlip();
					BlipTrackedPeds.Remove(pPed);
				}
			}
		}
		if (BlipTrackedVehicles.Count <= 0)
		{
			return;
		}
		foreach (KeyValuePair<Vehicle, BlippedEntity> rVehicleBlip in BlipTrackedVehicles.ToList())
		{
			Vehicle pVehicle = rVehicleBlip.Key;
			BlippedEntity pBlipped2 = rVehicleBlip.Value;
			try
			{
				if (!pVehicle.IsUsable())
				{
					pBlipped2.RemoveBlip();
					BlipTrackedVehicles.Remove(pVehicle);
				}
				else
				{
					if (!pBlipped2.DerivativeTrack && pVehicle.IsAlive())
					{
						continue;
					}
					bool bRemove = true;
					foreach (Ped pPed2 in pBlipped2.VehicleOccupants = pVehicle.GetOccupants())
					{
						if (!pPed2.IsDeadOrDying() && (!pBlipped2.DerivativeTrack || (BlipTrackedPeds.TryGetValue(pPed2, out var pBlippedPed) && !pBlippedPed.DerivativeTrack)))
						{
							bRemove = false;
							break;
						}
					}
					if (bRemove)
					{
						pBlipped2.RemoveBlip();
						BlipTrackedVehicles.Remove(pVehicle);
					}
					continue;
				}
			}
			catch (Exception text2)
			{
				Log.Write(print: true, Log.Level.ERROR, $"BlipManager-VehicleBlip [{pVehicle?.Handle}]", text2);
				pBlipped2.RemoveBlip();
				BlipTrackedVehicles.Remove(pVehicle);
			}
		}
	}

	private static void RetrackEntities()
	{
		foreach (KeyValuePair<Ped, BlippedEntity> rPedBlip in BlipTrackedPeds)
		{
			Ped pPed = rPedBlip.Key;
			BlippedEntity pBlipped = rPedBlip.Value;
			try
			{
				if (pBlipped.DerivativeTrack)
				{
					continue;
				}
				Vehicle pVehicle = pPed.CurrentVehicle;
				if (pVehicle.IsAlive() && !BlipTrackedVehicles.ContainsKey(pVehicle))
				{
					VehicleSpawnInfo? rVehicleInfo = null;
					if (Storage.VehicleAmbientMonitor.TryGetValue(pVehicle.Model, out var rVehicleSpawnInfo))
					{
						rVehicleInfo = rVehicleSpawnInfo;
					}
					TrackVehicleBlip(pVehicle, rVehicleInfo, bDerivativeTrack: true);
				}
			}
			catch (Exception text)
			{
				Log.Write(print: true, Log.Level.ERROR, $"BlipManager-PedBlip [{pPed?.Handle}]", text);
				pBlipped.RemoveBlip();
				pBlipped.DontBlip = true;
			}
		}
		foreach (KeyValuePair<Vehicle, BlippedEntity> rVehicleBlip in BlipTrackedVehicles)
		{
			Vehicle pVehicle2 = rVehicleBlip.Key;
			BlippedEntity pBlipped2 = rVehicleBlip.Value;
			try
			{
				List<Ped> obj = pBlipped2.VehicleOccupants ?? pVehicle2.GetOccupants();
				List<Ped> list = obj;
				pBlipped2.VehicleOccupants = obj;
				foreach (Ped pPed2 in list)
				{
					if (!BlipTrackedPeds.ContainsKey(pPed2) && !pPed2.IsDeadOrDying())
					{
						BlipInfo? rBlipInfo = null;
						PedSpawnInfo? rPedInfo = null;
						if (Storage.PedSpawnInfoModelDictionary.TryGetValue(pPed2.Model, out var rPedSpawnInfo))
						{
							rPedInfo = rPedSpawnInfo;
							rBlipInfo = rPedSpawnInfo.BlipInfo;
						}
						TrackPedBlip(pPed2, rBlipInfo, bDerivativeTrack: true, pBlipped2.IgnoreLawCheck || (rPedInfo?.K9 ?? false));
					}
				}
			}
			catch (Exception text2)
			{
				Log.Write(print: true, Log.Level.ERROR, $"BlipManager-VehicleBlip [{pVehicle2?.Handle}]", text2);
				pBlipped2.RemoveBlip();
				pBlipped2.DontBlip = true;
			}
		}
	}

	private static void GetWantedFlags(out bool bSuppressLosingWantedLevelIfHiddenThisFrame, out bool bAllowEvasionHUDIfDisablingHiddenEvasionThisFrame)
	{
		CWanted pWanted = Me.Player.GetWanted();
		bSuppressLosingWantedLevelIfHiddenThisFrame = pWanted.SuppressLosingWantedLevelIfHiddenThisFrame;
		bAllowEvasionHUDIfDisablingHiddenEvasionThisFrame = pWanted.AllowEvasionHUDIfDisablingHiddenEvasionThisFrame;
	}

	private static void UpdateBlipFlags()
	{
		bool num = BlipTrackedPeds.Count > 0;
		bool bAnyTrackVehs = BlipTrackedVehicles.Count > 0;
		bool bAnyTrack = num | bAnyTrackVehs;
		int num2;
		int isWantedHudActive;
		if (bAnyTrack)
		{
			num2 = (Me.IsWanted ? 1 : 0);
			if (num2 != 0)
			{
				isWantedHudActive = 1;
				goto IL_003d;
			}
		}
		else
		{
			num2 = 0;
		}
		isWantedHudActive = ((bAnyTrack && Me.FakeWantedLevel > 0) ? 1 : 0);
		goto IL_003d;
		IL_003d:
		IsWantedHudActive = (byte)isWantedHudActive != 0;
		DisplayBlipCones = num2 != 0 && Me.IsEvadingPolice && !Me.Ped.IsDeadOrDying();
		if (DisplayBlipCones)
		{
			GetWantedFlags(out var bSuppressLosingWanted, out var bAllowEvasionWhileSuppress);
			DisplayBlipCones &= !bSuppressLosingWanted | bAllowEvasionWhileSuppress;
		}
	}

	private static void FixupTracking()
	{
		UntrackEntities();
		RetrackEntities();
	}

	private static void ProcessUI()
	{
		FlashBlips();
		UpdateBlipFlags();
	}

	private static void OnTick(object sender, EventArgs e)
	{
		if (!UseHookForUIUpdate)
		{
			ProcessUI();
		}
		FixupTracking();
		ImplementBlips();
	}

	private static void OnAbort(object sender, EventArgs e)
	{
		UntrackAll();
		UIHook.RemoveThread("BlipManager");
	}

	private static void WakeUpScript()
	{
		Instance = Instance ?? Script.InstantiateScript<BlipManager>();
		Instance?.Resume();
	}

	public static void TrackVehicleBlip(Vehicle pVehicle, VehicleSpawnInfo? rVehicleInfo, bool bDerivativeTrack = false, bool bAllowBlipNonLawPeds = false)
	{
		if (!ShowBlips || (!bDerivativeTrack && (!rVehicleInfo.HasValue || !rVehicleInfo.GetValueOrDefault().BlipInfo.HasValue) && (!rVehicleInfo.HasValue || !rVehicleInfo.GetValueOrDefault().GunnerBlipInfo.HasValue)))
		{
			return;
		}
		WakeUpScript();
		if (BlipTrackedVehicles.TryGetValue(pVehicle, out var pBlipped))
		{
			pBlipped.DerivativeTrack &= bDerivativeTrack;
			return;
		}
		bool bAllowBlipWithDontBlipFlag = false;
		if (!bAllowBlipNonLawPeds)
		{
			string text = pVehicle.OwnerScriptName?.ToLowerInvariant();
			if (!(text == "rural_bank_heist"))
			{
				if (text == "re_armybase")
				{
					bAllowBlipNonLawPeds = true;
				}
			}
			else
			{
				bAllowBlipWithDontBlipFlag = true;
			}
		}
		BlipTrackedVehicles[pVehicle] = new BlippedEntity(pVehicle, rVehicleInfo, bDerivativeTrack, bAllowBlipNonLawPeds, bAllowBlipWithDontBlipFlag);
	}

	public static void TrackPedBlip(Ped pPed, BlipInfo? rBlipInfo, bool bDerivativeTrack = false, bool bAllowBlipNonLawPeds = false)
	{
		if (!ShowBlips || (!bDerivativeTrack && !rBlipInfo.HasValue))
		{
			return;
		}
		WakeUpScript();
		if (BlipTrackedPeds.TryGetValue(pPed, out var pBlipped))
		{
			pBlipped.DerivativeTrack &= bDerivativeTrack;
			return;
		}
		bool allowBlipWithDontBlipFlag = false;
		if (!bAllowBlipNonLawPeds)
		{
			string text = pPed.OwnerScriptName?.ToLowerInvariant();
			if (!(text == "rural_bank_heist"))
			{
				if (text == "re_armybase")
				{
					bAllowBlipNonLawPeds = true;
				}
			}
			else
			{
				allowBlipWithDontBlipFlag = true;
			}
		}
		BlipTrackedPeds[pPed] = new BlippedEntity(pPed, rBlipInfo, bDerivativeTrack, bAllowBlipNonLawPeds, allowBlipWithDontBlipFlag);
	}

	public static void UntrackVehicleBlip(Vehicle pVehicle)
	{
		if (BlipTrackedVehicles.TryGetValue(pVehicle, out var pBlipped))
		{
			pBlipped.RemoveBlip();
			BlipTrackedVehicles.Remove(pVehicle);
		}
	}

	public static void UntrackPedBlip(Ped pPed)
	{
		if (BlipTrackedPeds.TryGetValue(pPed, out var pBlipped))
		{
			pBlipped.RemoveBlip();
			BlipTrackedPeds.Remove(pPed);
		}
	}

	public static void UntrackAll()
	{
		foreach (BlippedEntity value in BlipTrackedPeds.Values)
		{
			value.RemoveBlip();
		}
		foreach (BlippedEntity value2 in BlipTrackedVehicles.Values)
		{
			value2.RemoveBlip();
		}
		BlipTrackedPeds.Clear();
		BlipTrackedVehicles.Clear();
	}

	public static bool IsVehicleTracked(Vehicle pVehicle)
	{
		if (BlipTrackedVehicles.TryGetValue(pVehicle, out var pBlipped))
		{
			return !pBlipped.DerivativeTrack;
		}
		return false;
	}

	public static bool IsPedTracked(Ped pPed)
	{
		if (BlipTrackedPeds.TryGetValue(pPed, out var pBlipped))
		{
			return !pBlipped.DerivativeTrack;
		}
		return false;
	}
}
