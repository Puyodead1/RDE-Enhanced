using System;
using GTA;
using GTA.Math;
using GTA.Native;
using SixStar;

public static class Me
{
	public static Player Player => Game.Player;

	public static Ped Ped => Player.Character;

	public static Wanted Wanted => Player.Wanted;

	public static Vehicle Vehicle => Ped.CurrentVehicle;

	public static Vehicle LastVehicle => Ped.LastVehicle;

	public static Vector3 Position
	{
		get
		{
			return Ped.Position;
		}
		set
		{
			Ped.Position = value;
		}
	}

	public static float Speed => Ped.Speed;

	public static int WantedLevel
	{
		get
		{
			return SixStarResponse.GetActualWantedLevel();
		}
		set
		{
			SixStarResponse.SetActualWantedLevel(value);
		}
	}

	public static int NativeWantedLevel
	{
		get
		{
			return Wanted.WantedLevel;
		}
		set
		{
			Wanted.SetWantedLevel(value, delayLawResponse: false);
			Wanted.ApplyWantedLevelChangeNow(delayLawResponse: false);
		}
	}

	public static int ActualMaxWantedLevel
	{
		get
		{
			return SixStarResponse.GetActualMaxWantedLevel();
		}
		set
		{
			NativeMaxWantedLevel = Math.Max(Math.Min(value, 10), 0);
		}
	}

	public static int NativeMaxWantedLevel
	{
		get
		{
			return Game.MaxWantedLevel;
		}
		set
		{
			Game.MaxWantedLevel = value;
		}
	}

	public static int FakeWantedLevel
	{
		get
		{
			return Native.Call<int>(Hash.GET_FAKE_WANTED_LEVEL, Array.Empty<InputArgument>());
		}
		set
		{
			Native.Call(Hash.SET_FAKE_WANTED_LEVEL, Math.Max(Math.Min(value, 6), 0));
		}
	}

	public static bool IsWanted => NativeWantedLevel > 0;

	public static bool HasWantedHUD
	{
		get
		{
			if (!IsWanted)
			{
				return FakeWantedLevel > 0;
			}
			return true;
		}
	}

	public static bool IsEvadingPolice => Wanted.HasGrayedOutStars;

	public static bool IsSpottedByPolice => Native.Call<bool>(Hash.IS_WANTED_AND_HAS_BEEN_SEEN_BY_COPS, new InputArgument[1] { Player.Handle });

	public static Vector3 LastPositionSpottedByPolice => Wanted.LastPositionSpottedByPolice;

	public static Vector3 WantedSearchCenterPosition => Player.GetWanted()?.CurrentSearchAreaCenter ?? Position;

	public static bool IgnoredByPolice
	{
		get
		{
			return Wanted.PoliceBackOff;
		}
		set
		{
			Player.GetWanted().PoliceBackOff = value;
		}
	}

	public static bool IgnoredByEveryone
	{
		get
		{
			return Wanted.EverybodyBackOff;
		}
		set
		{
			Player.GetWanted().EverybodyBackOff = value;
		}
	}

	public static bool IsPlaying => Player.IsPlaying;

	public static bool IsArrested => Native.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, new InputArgument[2] { Player.Handle, true });

	public static bool HasFailedMission
	{
		get
		{
			int iVariableOffset;
			switch (Game.FileVersion.Build)
			{
			case 3717:
				iVariableOffset = 102429;
				break;
			case 3586:
				iVariableOffset = 101893;
				break;
			default:
				return false;
			}
			try
			{
				switch (GlobalVariable.Get(iVariableOffset).Read<byte>())
				{
				case 0:
				case 1:
				case 2:
				case 3:
				case 4:
				case 5:
				case 6:
					return true;
				case 7:
				case 8:
					return true;
				default:
					return false;
				}
			}
			catch
			{
				return false;
			}
		}
	}

	public static void ForceHiddenEvasion()
	{
		Wanted.ForceStartHiddenEvasion();
	}

	public static void ReportPoliceSpottingPlayer()
	{
		Wanted.ReportPoliceSpottingPlayer();
	}

	public static void RestartPoliceSearch()
	{
		Native.Call(Hash.UPDATE_WANTED_POSITION_THIS_FRAME, Player.Handle);
	}

	public static void SuppressLosingWantedLevel()
	{
		Native.Call(Hash.SUPPRESS_LOSING_WANTED_LEVEL_IF_HIDDEN_THIS_FRAME, Player.Handle);
	}

	public static void AllowEvasionWhileSuppressing()
	{
		Native.Call(Hash.ALLOW_EVASION_HUD_IF_DISABLING_HIDDEN_EVASION_THIS_FRAME, Player.Handle);
	}
}
