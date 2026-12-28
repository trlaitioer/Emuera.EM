using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime;
using Xunit;

namespace Emuera.Tests.UI.Game;

/// <summary>用可控时钟验证暂停、确认和超时的先后顺序，不依赖窗口消息循环。</summary>
public class InputSessionTests
{
	private sealed class Clock : TimeProvider
	{
		public long Now { get; set; }
		public override long TimestampFrequency => 1000;
		public override long GetTimestamp() => Now;
	}

	[Fact]
	public void PaintDuringSuspensionDoesNotStartDeadline()
	{
		var clock = new Clock();
		var session = new InputSession(clock);
		var request = new InputRequest { Timelimit = 10 };
		session.Begin(request);
		Assert.True(session.TimerActive);
		session.Suspend();
		Assert.False(session.TimerActive);
		Assert.False(session.StartAfterPaint());
		session.AwaitConfirmation();
		clock.Now = 500;
		Assert.False(session.StartAfterPaint());
		Assert.Equal(InputResumeResult.WaitingForPaint, session.Resume());
		Assert.True(session.TimerActive);
		Assert.Same(request, session.Current);
		Assert.True(session.StartAfterPaint());
		Assert.Equal(10, session.RemainingMilliseconds);
		clock.Now += 9;
		Assert.False(session.StartAfterPaint());
		Assert.Equal(1, session.RemainingMilliseconds);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void QueuedTimeoutIsConsumedOnlyOnceOnResume(bool confirm)
	{
		var clock = new Clock();
		var session = new InputSession(clock);
		var request = new InputRequest { Timelimit = 10 };
		session.Begin(request);
		Assert.True(session.StartAfterPaint());
		session.Suspend();
		clock.Now = 10;
		Assert.False(session.TryExpire(request));
		if (confirm)
		{
			session.AwaitConfirmation();
			Assert.Equal(InputType.EnterKey, session.Current.InputType);
			Assert.False(session.TryExpire(request));
		}
		Assert.Equal(InputResumeResult.Expired, session.Resume());
		Assert.Same(request, session.Current);
		Assert.True(session.IsTimeout);
		Assert.False(session.TimerActive);
		Assert.False(session.TimerRunning);
		Assert.False(session.TryExpire(request));
		Assert.Throws<InvalidOperationException>(() => session.Resume());
	}

	[Fact]
	public void ResumingKeepsDeadlineAndIgnoresOlderRequest()
	{
		var clock = new Clock();
		var session = new InputSession(clock);
		var request = new InputRequest { Timelimit = 10 };
		session.Begin(request);
		session.StartAfterPaint();
		session.Suspend();
		session.AwaitConfirmation();
		Assert.Throws<InvalidOperationException>(() => session.Suspend());
		Assert.Throws<InvalidOperationException>(() => session.Begin(new InputRequest()));
		clock.Now = 9;
		Assert.Equal(InputResumeResult.Waiting, session.Resume());
		Assert.True(session.TimerRunning);
		Assert.Equal(1, session.RemainingMilliseconds);
		clock.Now++;
		Assert.True(session.TryExpire(request));
		var next = new InputRequest { Timelimit = 1 };
		session.Begin(next);
		Assert.True(session.TimerActive);
		session.StartAfterPaint();
		clock.Now++;
		Assert.False(session.TryExpire(request));
		Assert.True(session.TryExpire(next));
	}

	[Fact]
	public void CancelDiscardsSuspendedRequest()
	{
		var session = new InputSession(new Clock());
		var request = new InputRequest { Timelimit = 10 };
		session.Begin(request);
		session.Suspend();
		session.Cancel();
		Assert.False(session.StartAfterPaint());
		Assert.False(session.TryExpire(request));
		Assert.Throws<InvalidOperationException>(() => session.Resume());
	}
}
