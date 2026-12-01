using System;
using GTA;

namespace SixStar.AI.Definitions;

public abstract class EntityAI : FSM_Task, IEntityAI
{
	private readonly int Frame = Game.FrameCount;

	private int LastTimeAIHasBeenUpdated;

	public virtual bool Dispose => base.HasTerminated;

	public abstract Entity Entity { get; }

	protected abstract override int DefaultStateFSM { get; }

	public static bool DebugAI { private get; set; }

	protected virtual bool Debug => DebugAI;

	protected abstract string Name { get; }

	protected virtual bool BeginTaskImmediately => false;

	protected abstract int TimeBetweenAIUpdates { get; }

	protected virtual void FrameUpdate()
	{
	}

	private bool ShouldDoFullUpdate()
	{
		if (Environment.TickCount < LastTimeAIHasBeenUpdated + TimeBetweenAIUpdates)
		{
			return false;
		}
		return true;
	}

	protected void ForceFullUpdateNow()
	{
		LastTimeAIHasBeenUpdated = 0;
	}

	protected virtual void UpdateAI()
	{
		UpdateFSM();
	}

	public sealed override void Update()
	{
		if (BeginTaskImmediately || Frame != Game.FrameCount)
		{
			FrameUpdate();
			if (ShouldDoFullUpdate())
			{
				UpdateAI();
				LastTimeAIHasBeenUpdated = Environment.TickCount;
			}
		}
	}

	public override string ToString()
	{
		return $"{Name} AI [{Entity?.Handle}]";
	}
}
