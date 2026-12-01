using System;
using GTA;
using GTA.UI;
using SixStar.Helpers;

public class WantedDisplay : Script
{
	private const int HudComponentId = 19;

	private const int FrameTimeGetWantedLevelIsValid = 5;

	private static int WantedLevel;

	private static int FrameGetWantedLevelWasCalled;

	private static ScaleformReturnHandle GetWantedLevelHandle;

	private static readonly ScaleformHud NewHudScaleformGFX = new ScaleformHud(19);

	private static int TimeLoopRestartPoliceSearch = 0;

	private static int TimeLoopReportPoliceSpottedPlayer = 0;

	private static int TimeLoopSuppressLosingWantedLevel = 0;

	private static int TimeLoopAllowEvasionWhileSuppressing = 0;

	public WantedDisplay()
	{
		NewHudScaleformGFX.Request();
		base.Tick += delegate
		{
			Update();
		};
		base.Aborted += delegate
		{
			Reset();
		};
	}

	private static void Update()
	{
		UpdateWantedStatus();
		UpdateWantedStarsHud();
	}

	public static void Reset()
	{
		if (Hud.IsComponentActive(HudComponent.WantedStars) && WantedLevel > 5)
		{
			SetWantedLevel(Math.Max(Me.NativeWantedLevel, Me.FakeWantedLevel));
		}
	}

	private static void UpdateWantedStarsHud()
	{
		GetWantedLevelFromGFX();
		UpdateWantedStars();
	}

	private static void GetWantedLevelFromGFX()
	{
		if (!Hud.IsComponentActive(HudComponent.WantedStars))
		{
			WantedLevel = 0;
			GetWantedLevelHandle = default(ScaleformReturnHandle);
			return;
		}
		if (!NewHudScaleformGFX.HasLoaded())
		{
			NewHudScaleformGFX.Request();
			return;
		}
		if (!GetWantedLevelHandle.IsInvalid && GetWantedLevelHandle.IsReturnValueReady())
		{
			WantedLevel = GetWantedLevelHandle.GetReturnValueInt();
			GetWantedLevelHandle = default(ScaleformReturnHandle);
		}
		if (GetWantedLevelHandle.IsInvalid || Game.FrameCount >= FrameGetWantedLevelWasCalled + 5)
		{
			GetWantedLevelHandle = NewHudScaleformGFX.CallFunction("GET_PLAYER_WANTED_LEVEL");
			if (!GetWantedLevelHandle.IsInvalid)
			{
				FrameGetWantedLevelWasCalled = Game.FrameCount;
			}
		}
	}

	private static void UpdateWantedStars()
	{
		int iHudWantedLevel = Math.Max(Me.WantedLevel, Me.FakeWantedLevel);
		if (iHudWantedLevel != WantedLevel && (iHudWantedLevel > 5 || WantedLevel > 5))
		{
			SetWantedLevel(iHudWantedLevel);
		}
	}

	private static void UpdateWantedStatus()
	{
		if (!Me.IsWanted)
		{
			TimeLoopRestartPoliceSearch = 0;
			TimeLoopReportPoliceSpottedPlayer = 0;
			TimeLoopSuppressLosingWantedLevel = 0;
			TimeLoopAllowEvasionWhileSuppressing = 0;
			return;
		}
		int iCurrentTime = Environment.TickCount;
		if (TimeLoopReportPoliceSpottedPlayer < 0 || iCurrentTime <= TimeLoopReportPoliceSpottedPlayer)
		{
			Me.ReportPoliceSpottingPlayer();
		}
		else if (TimeLoopRestartPoliceSearch < 0 || iCurrentTime <= TimeLoopRestartPoliceSearch)
		{
			Me.RestartPoliceSearch();
		}
		else if (TimeLoopSuppressLosingWantedLevel < 0 || iCurrentTime <= TimeLoopSuppressLosingWantedLevel)
		{
			Me.SuppressLosingWantedLevel();
			if (TimeLoopAllowEvasionWhileSuppressing < 0 || iCurrentTime <= TimeLoopAllowEvasionWhileSuppressing)
			{
				Me.AllowEvasionWhileSuppressing();
			}
		}
	}

	public static void SetWantedLevel(int wantedLvl)
	{
		GetWantedLevelHandle = default(ScaleformReturnHandle);
		WantedLevel = Math.Min(Math.Max(wantedLvl, 0), 10);
		NewHudScaleformGFX.CallProcedure("SET_PLAYER_WANTED_LEVEL", wantedLvl);
	}

	public static void FlashWantedStars(bool flashForever = true, bool flashWholeMovie = false, int evasionTime = -1)
	{
		NewHudScaleformGFX.CallProcedure("FLASH_WANTED_STARS", flashForever, evasionTime, flashWholeMovie);
	}

	public static void StopFlashingWantedStars()
	{
		NewHudScaleformGFX.CallProcedure("STOP_FLASHING_WANTED_STARS");
	}

	public static void RestartPoliceSearch(int time = -1)
	{
		if (time < 0)
		{
			TimeLoopRestartPoliceSearch = ((TimeLoopRestartPoliceSearch >= 0) ? (-1) : 0);
		}
		else if (TimeLoopRestartPoliceSearch >= 0)
		{
			TimeLoopRestartPoliceSearch = Math.Max(TimeLoopRestartPoliceSearch, Environment.TickCount + time);
		}
	}

	public static void ReportPoliceSpottingPlayer(int time = -1)
	{
		if (time < 0)
		{
			TimeLoopReportPoliceSpottedPlayer = ((TimeLoopReportPoliceSpottedPlayer >= 0) ? (-1) : 0);
		}
		else if (TimeLoopReportPoliceSpottedPlayer >= 0)
		{
			TimeLoopReportPoliceSpottedPlayer = Math.Max(TimeLoopReportPoliceSpottedPlayer, Environment.TickCount + time);
		}
	}

	public static void SuppressLosingWantedLevel(int time = -1)
	{
		if (time < 0)
		{
			TimeLoopSuppressLosingWantedLevel = ((TimeLoopSuppressLosingWantedLevel >= 0) ? (-1) : 0);
		}
		else if (TimeLoopSuppressLosingWantedLevel >= 0)
		{
			TimeLoopSuppressLosingWantedLevel = Math.Max(TimeLoopSuppressLosingWantedLevel, Environment.TickCount + time);
		}
	}

	public static void AllowEvasionWhileSuppressing(int time = -1)
	{
		if (time < 0)
		{
			TimeLoopAllowEvasionWhileSuppressing = ((TimeLoopAllowEvasionWhileSuppressing >= 0) ? (-1) : 0);
		}
		else if (TimeLoopAllowEvasionWhileSuppressing >= 0)
		{
			TimeLoopAllowEvasionWhileSuppressing = Math.Max(TimeLoopAllowEvasionWhileSuppressing, Environment.TickCount + time);
		}
	}
}
