using System.Diagnostics;
using System.Text;
using Xunit;

namespace Emuera.Tests.Runtime;

/// <summary>为多实例测试启动独立进程，并为同一游戏目录创建跨进程同步事件。</summary>
internal static class GameTestProcess
{
	internal const string ChildRoot = "EMUERA_TEST_GAME_LOCK_ROOT";
	internal static readonly TimeSpan ProcessTimeout = TimeSpan.FromSeconds(30);

	internal static string[] ClassFilter<T>() =>
		["--filter-class", typeof(T).FullName ?? throw new InvalidOperationException("缺少测试类名称")];

	internal static Process StartChild<T>(string root, string? method = null)
	{
		// 使用测试应用的可执行文件，使重启时 Application.ExecutablePath 仍指向同一测试入口。
		var start = new ProcessStartInfo(Path.ChangeExtension(typeof(T).Assembly.Location, ".exe"))
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
		string[] filter = method == null ? ClassFilter<T>() : ["--filter-method", $"{typeof(T).FullName}.{method}"];
		foreach (string argument in filter)
		{
			start.ArgumentList.Add(argument);
		}

		start.Environment[ChildRoot] = root;
		return Process.Start(start) ?? throw new InvalidOperationException("无法启动测试子进程");
	}

	internal static async Task CheckExit(Process child)
	{
		CancellationToken cancellation = TestContext.Current.CancellationToken;
		Task<string> output = child.StandardOutput.ReadToEndAsync(cancellation);
		Task<string> errors = child.StandardError.ReadToEndAsync(cancellation);
		await child.WaitForExitAsync(cancellation).WaitAsync(ProcessTimeout, cancellation);
		Assert.True(child.ExitCode == 0, await output + await errors);
	}

	// 两端预先打开整组事件，避免发送方先退出时丢失尚未消费的信号。
	internal sealed class Signals<TStep>(string root) : IDisposable where TStep : struct, Enum
	{
		private readonly Dictionary<TStep, EventWaitHandle> events = Enum.GetValues<TStep>().ToDictionary(
			step => step, step => new EventWaitHandle(false, EventResetMode.AutoReset, Path.GetFileName(root) + "-" + step));

		internal EventWaitHandle this[TStep step] => events[step];

		public void Dispose()
		{
			foreach (var signal in events.Values)
			{
				signal.Dispose();
			}
		}
	}
}
