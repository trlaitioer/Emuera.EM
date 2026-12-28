using System.Diagnostics;
using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using Xunit;
using static Emuera.Tests.Runtime.GameTestProcess;

namespace Emuera.Tests.Runtime;

/// <summary>协调窗口测试的三个进程，验证并发启动、不同游戏目录隔离和重启时的锁交接。</summary>
internal static class GameWindowTests
{
	internal const string RestartParent = "EMUERA_TEST_RESTART_PARENT";
	internal enum Step { Begin, Running, Joined, CheckedUi, Single, Resized, GateReleased, Restart, Done }

	internal static async Task RunAsync<T>(Action<string> runWindow)
	{
		if (Environment.GetEnvironmentVariable(ChildRoot) is string childRoot)
		{
			if (Environment.GetEnvironmentVariable(RestartParent) is string parent)
			{
				CheckReplacement(childRoot, int.Parse(parent));
				return;
			}

			await RunOnSta(() => runWindow(childRoot));
			return;
		}

		string root = GameRootScope.UseTempRoot("game-window");
		Directory.CreateDirectory(Program.ErbRoot.FullName);
		Directory.CreateDirectory(Program.CsvRoot.FullName);
		Directory.CreateDirectory(Program.DebugRoot.FullName);
		File.WriteAllText(Path.Combine(root, "save01.sav"), "original");
		var config = ConfigData.ReadSettings();
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());

		using var signals = new Signals<Step>(root);
		using Process child = StartChild<T>(root);
		Task completion = CheckExit(child);
		void WaitForChild(EventWaitHandle signal)
		{
			Assert.Equal(0, WaitHandle.WaitAny([signal, ((IAsyncResult)completion).AsyncWaitHandle], ProcessTimeout));
		}
		try
		{
			// 父进程等待用户确认时，另一进程先完成迁移并启动。旧答复不能改变已选目录。
			var result = GameStartup.Start(config, _ =>
			{
				signals[Step.Begin].Set();
				WaitForChild(signals[Step.Running]);
				CheckIndependentGame(root);
				return false;
			}, _ => throw new Exception("并发启动未读取最新配置"));
			using (result)
			{
				Assert.True(result?.Migration.UseSaveFolder);
				Assert.Equal("original", File.ReadAllText(Path.Combine(root, "sav", "save01.sav")));
				signals[Step.Joined].Set();
				WaitForChild(signals[Step.CheckedUi]);
			}

			// 模拟新进程只在检查启动条件，未登记为运行实例。整个缩放过程持有首字节锁。
			using (var checking = new GameLock())
			{
				Assert.False(checking.Exclusive);
				signals[Step.Single].Set();
				WaitForChild(signals[Step.Resized]);
			}
			signals[Step.GateReleased].Set();
			WaitForChild(signals[Step.Restart]);
			// 接替进程已获得根目录的运行锁，直到父进程通知它退出。
			Assert.False(GameLock.Writable);
		}
		finally
		{
			signals[Step.Done].Set();
			await completion;
		}
	}

	internal static Task RunOnSta(Action action)
	{
		var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var thread = new Thread(() =>
		{
			try
			{
				action();
				finished.SetResult();
			}
			catch (Exception ex)
			{
				finished.SetException(ex);
			}
		}) { IsBackground = true };
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		return finished.Task.WaitAsync(ProcessTimeout, TestContext.Current.CancellationToken);
	}

	private static void CheckIndependentGame(string root)
	{
		// 另一个进程仍在运行原游戏，此时独立目录可以禁用多开、启动并保存。
		try
		{
			GameRootScope.UseTempRoot("other-game");
			var config = ConfigData.ReadSettings();
			config.GetRequiredConfigItem(ConfigCode.AllowMultipleInstances).SetValue(false);
			Assert.True(config.SaveConfig());
			using var other = GameStartup.Start(config, _ => throw new Exception(), _ => throw new Exception());
			Assert.NotNull(other);
			Assert.True(GameLock.Writable);
			Assert.True(config.SaveConfig());
		}
		finally
		{
			Program.SetDirPaths(root);
		}
	}

	private static void CheckReplacement(string root, int oldPid)
	{
		Program.SetDirPaths(root);
		using var signals = new Signals<Step>(root);
		using var old = Process.GetProcessById(oldPid);
		Assert.NotEqual(old.Id, Environment.ProcessId);
		var next = ConfigData.ReadSettings();
		Assert.False(next.GetConfigValue<bool>(ConfigCode.AllowMultipleInstances));
		using var restarted = GameStartup.Start(next, _ => throw new Exception(), _ => throw new Exception("旧锁未释放"));
		Assert.False(restarted?.Migration.UseSaveFolder);
		Assert.True(GameLock.Writable);
		Assert.False(old.HasExited);
		signals[Step.Restart].Set();
		Assert.True(signals[Step.Done].WaitOne(ProcessTimeout));
	}
}
