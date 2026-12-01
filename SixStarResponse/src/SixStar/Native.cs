using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace SixStar;

public static class Native
{
	public static T Call<T>(Hash hash, params InputArgument[] inputargs)
	{
		if (SixStarResponse.Settings.DebugNatives)
		{
			string s = "";
			foreach (InputArgument ia in inputargs)
			{
				s += ((ia == null) ? "NULL, " : (ia?.ToString() + ", "));
			}
			Log.Write(Log.Level.VERBOSE, "Native", hash.ToString() + "(" + s + ")");
		}
		return Function.Call<T>(hash, inputargs);
	}

	public static void Call(Hash hash, params InputArgument[] inputargs)
	{
		if (SixStarResponse.Settings.DebugNatives)
		{
			string s = "";
			foreach (InputArgument ia in inputargs)
			{
				s += ((ia == null) ? "NULL, " : (ia?.ToString() + ", "));
			}
			Log.Write(Log.Level.VERBOSE, "Native", hash.ToString() + "(" + s + ")");
		}
		Function.Call(hash, inputargs);
	}

	public static int GetNumberOfResourcesAssignedToWantedLvl(DispatchType dispatchType)
	{
		return Call<int>(Hash.GET_NUMBER_RESOURCES_ALLOCATED_TO_WANTED_LEVEL, new InputArgument[1] { (int)dispatchType });
	}

	public static bool DoesScenarioExistInArea(Vector3 vSearchArea, float fRadius, bool bUnoccupied)
	{
		return Call<bool>(Hash.DOES_SCENARIO_EXIST_IN_AREA, new InputArgument[5] { vSearchArea.X, vSearchArea.Y, vSearchArea.Z, fRadius, bUnoccupied });
	}

	public static bool IsCutscenePlaying()
	{
		return Call<bool>(Hash.IS_CUTSCENE_PLAYING, Array.Empty<InputArgument>());
	}

	public static bool IsAreaOccupiedByMissionEntity(Vector3 vOrigin, float fDim)
	{
		return Call<bool>(Hash.IS_POINT_OBSCURED_BY_A_MISSION_ENTITY, new InputArgument[7] { vOrigin.X, vOrigin.Y, vOrigin.Z, fDim, fDim, fDim, 0 });
	}

	public static void AlertGroupPedsInAreaOfTarget(RelationshipGroup group, Ped target, Vector3 center, float radius)
	{
		Call(Hash.TELL_GROUP_PEDS_IN_AREA_TO_ATTACK, target, center.X, center.Y, center.Z, radius, group);
	}

	public static int AddSpeedZone(Vector3 position, float radius, float speed, bool affectsMissionVehs = false)
	{
		return Call<int>(Hash.ADD_ROAD_NODE_SPEED_ZONE, new InputArgument[6] { position.X, position.Y, position.Z, radius, speed, affectsMissionVehs });
	}

	public static void RemoveSpeedZone(int id)
	{
		Call(Hash.REMOVE_ROAD_NODE_SPEED_ZONE, id);
	}
}
