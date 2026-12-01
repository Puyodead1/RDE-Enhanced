using System;
using System.Collections.Generic;
using GTA;
using SixStar.AI.Definitions;

namespace SixStar.AI;

public abstract class AI_Controller : Script
{
	public static readonly Dictionary<Entity, IEntityAI> AIEntities = new Dictionary<Entity, IEntityAI>();

	protected abstract string Model { get; }

	protected string LogName => Model + " AI Queue";

	protected abstract List<IEntityAI> Entities { get; }

	protected AI_Controller()
	{
		base.Tick += OnTick;
		base.Aborted += OnAbort;
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (SixStarResponse.ScriptDisabled)
		{
			return;
		}
		List<IEntityAI> list = Entities;
		if (list.Count == 0)
		{
			Pause();
			return;
		}
		foreach (IEntityAI ai in list)
		{
			try
			{
				ai.Update();
				if (ai.Dispose)
				{
					AIEntities.Remove(ai.Entity);
				}
			}
			catch (Exception text)
			{
				Log.Write(print: true, Log.Level.ERROR, LogName + $" [{ai.Entity?.Handle}]", "An Error occured while updating " + Model + " AI. See log for details...");
				Log.Write(Log.Level.ERROR, LogName + $" [{ai.Entity?.Handle}]", text);
				ai.Abort();
				AIEntities.Remove(ai.Entity);
			}
		}
	}

	protected void OnAbort(object sender, EventArgs e)
	{
		Log.Write(Log.Level.WARN, LogName, "Aborted = true");
		foreach (IEntityAI ai in Entities)
		{
			ai.Abort();
			AIEntities.Remove(ai.Entity);
		}
	}

	public static void StopAll()
	{
		foreach (IEntityAI value in AIEntities.Values)
		{
			value.Abort();
		}
		AIEntities.Clear();
	}
}
