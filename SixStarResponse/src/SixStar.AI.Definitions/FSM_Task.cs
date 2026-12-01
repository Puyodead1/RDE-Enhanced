using System;
using System.Diagnostics;
using GTA;

namespace SixStar.AI.Definitions;

public abstract class FSM_Task
{
	protected enum FSM_Return
	{
		Continue,
		Quit
	}

	protected enum FSM_Event
	{
		OnEnter,
		OnUpdate,
		OnExit
	}

	[Flags]
	protected enum FSM_Flags
	{
		None = 0,
		HasStarted = 1,
		HasEnded = 2,
		IsAborted = 4,
		TerminationRequested = 8,
		RestartCurrentState = 0x10,
		RestartStateOnResume = 0x20,
		CurrentStateNotYetInitialized = 0x40,
		SkipPreProcess = 0x80,
		SkipPostProcess = 0x100,
		SkipProcess = 0x200,
		SubtaskFinished = 0x400,
		DeleteSubtask = 0x800,
		KeepSubtaskBetweenTransitions = 0x1000
	}

	private const int MaxLoopsFSM = 30;

	private FSM_Task NewTaskFSM;

	private int TimeLastTickFSM;

	private int GameTimeLastTickFSM;

	protected FSM_Flags FlagsFSM = FSM_Flags.CurrentStateNotYetInitialized;

	protected FSM_Task SubtaskFSM { get; private set; }

	protected int TimeRunningFSM { get; private set; }

	protected int TimeInStateFSM { get; private set; }

	protected int GameTimeRunningFSM { get; private set; }

	protected int GameTimeInStateFSM { get; private set; }

	protected int StateFSM { get; private set; }

	protected abstract int DefaultStateFSM { get; }

	public bool HasTerminated => FlagsFSM.HasFlag(FSM_Flags.HasEnded);

	public bool IsAborted => FlagsFSM.HasFlag(FSM_Flags.IsAborted);

	protected FSM_Task()
	{
		StateFSM = DefaultStateFSM;
		GameTimeLastTickFSM = Time.Current;
		TimeLastTickFSM = Environment.TickCount;
	}

	protected virtual FSM_Return ProcessPreFSM()
	{
		return FSM_Return.Continue;
	}

	protected virtual FSM_Return ProcessPostFSM()
	{
		return FSM_Return.Continue;
	}

	protected virtual FSM_Return ProcessFSM(int iCurrentState, FSM_Event eStateEvent)
	{
		return FSM_Return.Quit;
	}

	protected void SetStateFSM(int iNewState)
	{
		if (StateFSM != iNewState)
		{
			FlagsFSM |= FSM_Flags.CurrentStateNotYetInitialized;
		}
		StateFSM = iNewState;
	}

	protected void SetSubtaskFSM(FSM_Task pTask)
	{
		NewTaskFSM?.Abort();
		NewTaskFSM = pTask;
	}

	protected void AbortFSM()
	{
		if (!FlagsFSM.HasFlag(FSM_Flags.HasEnded) && !FlagsFSM.HasFlag(FSM_Flags.IsAborted))
		{
			FlagsFSM |= FSM_Flags.IsAborted;
			FlagsFSM |= FSM_Flags.RestartStateOnResume;
			ProcessFSM(StateFSM, FSM_Event.OnExit);
			SubtaskFSM?.Abort();
		}
	}

	protected bool UpdateFSM()
	{
		if (FlagsFSM.HasFlag(FSM_Flags.HasEnded))
		{
			return false;
		}
		int iCurrentTime = Environment.TickCount;
		TimeInStateFSM += iCurrentTime - TimeLastTickFSM;
		TimeRunningFSM += iCurrentTime - TimeLastTickFSM;
		TimeLastTickFSM = iCurrentTime;
		int iGameTime = Time.Current;
		GameTimeInStateFSM += iGameTime - GameTimeLastTickFSM;
		GameTimeRunningFSM += iGameTime - GameTimeLastTickFSM;
		GameTimeLastTickFSM = iGameTime;
		if (!FlagsFSM.HasFlag(FSM_Flags.SkipPreProcess))
		{
			int ePreviousState = StateFSM;
			if (ProcessPreFSM() == FSM_Return.Quit)
			{
				FlagsFSM |= FSM_Flags.HasEnded;
				return false;
			}
			if (ePreviousState != StateFSM)
			{
				ProcessFSM(ePreviousState, FSM_Event.OnExit);
			}
		}
		bool bQuit = false;
		bool bContinue = true;
		bool bUpdateSubtask = false;
		int iLoopCount = 0;
		while (bContinue)
		{
			bContinue = false;
			int ePreviousState2 = StateFSM;
			if (FlagsFSM.HasFlag(FSM_Flags.RestartStateOnResume) || FlagsFSM.HasFlag(FSM_Flags.CurrentStateNotYetInitialized))
			{
				NewTaskFSM = null;
				if (ProcessFSM(StateFSM, FSM_Event.OnEnter) == FSM_Return.Quit)
				{
					ProcessFSM(StateFSM, FSM_Event.OnExit);
					bQuit = true;
				}
				else
				{
					bContinue = true;
				}
				FlagsFSM |= FSM_Flags.HasStarted;
				FlagsFSM &= ~FSM_Flags.IsAborted;
				FlagsFSM &= ~FSM_Flags.RestartStateOnResume;
				FlagsFSM &= ~FSM_Flags.CurrentStateNotYetInitialized;
			}
			else if (!FlagsFSM.HasFlag(FSM_Flags.SkipProcess))
			{
				FlagsFSM &= ~FSM_Flags.RestartCurrentState;
				FlagsFSM &= ~FSM_Flags.SubtaskFinished;
				switch (ProcessFSM(StateFSM, FSM_Event.OnUpdate))
				{
				case FSM_Return.Continue:
					if (ePreviousState2 != StateFSM || FlagsFSM.HasFlag(FSM_Flags.RestartCurrentState))
					{
						ProcessFSM(ePreviousState2, FSM_Event.OnExit);
						if (!FlagsFSM.HasFlag(FSM_Flags.KeepSubtaskBetweenTransitions))
						{
							NewTaskFSM = null;
						}
						TimeInStateFSM = 0;
						GameTimeInStateFSM = 0;
						if (ProcessFSM(StateFSM, FSM_Event.OnEnter) == FSM_Return.Quit)
						{
							ProcessFSM(StateFSM, FSM_Event.OnExit);
							bQuit = true;
						}
						else
						{
							bContinue = true;
							if (!FlagsFSM.HasFlag(FSM_Flags.KeepSubtaskBetweenTransitions) && NewTaskFSM == null)
							{
								FlagsFSM |= FSM_Flags.DeleteSubtask;
							}
						}
						FlagsFSM &= ~FSM_Flags.KeepSubtaskBetweenTransitions;
						FlagsFSM &= ~FSM_Flags.CurrentStateNotYetInitialized;
					}
					else
					{
						bUpdateSubtask = true;
					}
					break;
				case FSM_Return.Quit:
					ProcessFSM(StateFSM, FSM_Event.OnExit);
					bQuit = true;
					break;
				}
				FlagsFSM &= ~FSM_Flags.RestartCurrentState;
			}
			if (NewTaskFSM != null || FlagsFSM.HasFlag(FSM_Flags.DeleteSubtask))
			{
				SubtaskFSM?.Abort();
				SubtaskFSM = NewTaskFSM;
				NewTaskFSM = null;
				FlagsFSM &= ~FSM_Flags.DeleteSubtask;
			}
			FlagsFSM &= ~FSM_Flags.SubtaskFinished;
			if (bUpdateSubtask)
			{
				bUpdateSubtask = false;
				SubtaskFSM?.Update();
				FSM_Task subtaskFSM = SubtaskFSM;
				if (subtaskFSM != null && subtaskFSM.HasTerminated)
				{
					FlagsFSM |= FSM_Flags.DeleteSubtask;
					FlagsFSM |= FSM_Flags.SubtaskFinished;
					bContinue = true;
				}
				FlagsFSM &= ~FSM_Flags.KeepSubtaskBetweenTransitions;
			}
			iLoopCount++;
			if (iLoopCount >= 30)
			{
				StackTrace stack = new StackTrace(fNeedFileInfo: true);
				Log.Write(print: true, Log.Level.WARN, "FSM_Task", "An infinite loop has been detected while updating the FSM. See log for details...");
				Log.Write(Log.Level.WARN, "FSM_Task", "\n" + stack);
				break;
			}
		}
		if (bQuit || FlagsFSM.HasFlag(FSM_Flags.HasEnded))
		{
			FlagsFSM |= FSM_Flags.HasEnded;
			SubtaskFSM?.Abort();
			return false;
		}
		if (!FlagsFSM.HasFlag(FSM_Flags.SkipPostProcess))
		{
			int ePreviousState3 = StateFSM;
			if (ProcessPostFSM() == FSM_Return.Quit)
			{
				FlagsFSM |= FSM_Flags.HasEnded;
				return false;
			}
			if (ePreviousState3 != StateFSM)
			{
				ProcessFSM(ePreviousState3, FSM_Event.OnExit);
			}
		}
		return true;
	}

	public virtual void Abort()
	{
		AbortFSM();
	}

	public virtual void Update()
	{
		UpdateFSM();
	}
}
