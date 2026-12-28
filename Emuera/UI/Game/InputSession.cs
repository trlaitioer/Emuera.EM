using MinorShift.Emuera.Runtime;
using System;

namespace MinorShift.Emuera.GameView;

internal enum InputResumeResult
{
	Waiting,
	WaitingForPaint,
	Expired
}

// Only the UI thread changes the request or consumes its deadline. A reload confirmation
// temporarily replaces the visible request without starting a second input timer.
internal sealed class InputSession(TimeProvider clock)
{
	private enum TimerState
	{
		Stopped,
		WaitingForPaint,
		Running
	}

	private TimerState timer;
	private long startedAt;
	private InputRequest? suspended;

	// Begin is called before entering WaitInput and before enabling timer callbacks.
	public InputRequest Current { get; private set; } = null!;
	public bool TimerActive => timer != TimerState.Stopped && suspended is null;
	public bool TimerRunning => timer == TimerState.Running && suspended is null;
	public bool IsTimeout { get; private set; }

	public void Begin(InputRequest request)
	{
		if (suspended is not null)
		{
			throw new InvalidOperationException("Cannot replace a suspended input.");
		}
		Current = request;
		timer = request.Timelimit > 0 ? TimerState.WaitingForPaint : TimerState.Stopped;
	}

	public void Suspend()
	{
		if (suspended is not null)
		{
			throw new InvalidOperationException("Input is already suspended.");
		}
		suspended = Current;
	}

	public void AwaitConfirmation()
	{
		if (suspended is null)
		{
			throw new InvalidOperationException("No suspended input to confirm.");
		}
		Current = new InputRequest { InputType = InputType.EnterKey };
	}

	public InputResumeResult Resume()
	{
		Current = suspended ?? throw new InvalidOperationException("No suspended input to resume.");
		suspended = null;
		if (TryExpire(Current))
		{
			return InputResumeResult.Expired;
		}
		return timer == TimerState.WaitingForPaint ? InputResumeResult.WaitingForPaint : InputResumeResult.Waiting;
	}

	public void Cancel()
	{
		suspended = null;
		timer = TimerState.Stopped;
	}

	public bool StartAfterPaint()
	{
		if (timer != TimerState.WaitingForPaint || suspended is not null)
		{
			return false;
		}
		IsTimeout = false;
		startedAt = clock.GetTimestamp();
		timer = TimerState.Running;
		return true;
	}

	public long RemainingMilliseconds => Current.Timelimit - (long)clock.GetElapsedTime(startedAt).TotalMilliseconds;

	public bool TryExpire(InputRequest request)
	{
		if (!TimerRunning || request != Current || RemainingMilliseconds > 0)
		{
			return false;
		}
		timer = TimerState.Stopped;
		IsTimeout = true;
		return true;
	}
}
