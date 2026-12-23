using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using System.Diagnostics;
using Emuera.Tests.Runtime.Script.Loader;
using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using MinorShift.Emuera.UI.Game.Image;
using Xunit;
using static Emuera.Tests.Runtime.GameTestProcess;

namespace Emuera.Tests.Runtime;

/// <summary>用真实子进程验证同一游戏的共享运行、配置写入限制和进程退出后的锁释放。</summary>
public class GameLockTests
{
	private enum Step { Ready, Release, Requested, Finish }

	// 子进程只执行本测试。握手保证每次断言时对方仍在运行，不依赖进程启动速度。
	[Fact]
	public async Task SharedGame_AcrossProcesses()
	{
		TestBootstrap.Initialize();
		if (Environment.GetEnvironmentVariable(ChildRoot) is string childRoot)
		{
			await RunSecondInstance(childRoot);
			return;
		}

		string root = GameRootScope.UseTempRoot("game-lock");
		Directory.CreateDirectory(Program.CsvRoot.FullName);
		Directory.CreateDirectory(Program.ErbRoot.FullName);
		Directory.CreateDirectory(Program.DebugRoot.FullName);
		Directory.CreateDirectory(Program.ContentRoot.FullName);
		var config = ConfigData.ReadSettings();
		config.GetRequiredConfigItem(ConfigCode.ReduceArgumentOnLoad).SetValue(ReduceArgumentOnLoadFlag.ONCE);
		File.WriteAllText(Path.Combine(root, "erb", "test.erb"), "@SYSTEM_TITLE");
		Assert.True(config.SaveConfig());
		using var first = JoinRoot();
		Assert.True(GameLock.Writable);

		using var signals = new Signals<Step>(root);
		using var child = StartChild<GameLockTests>(root);
		Task completion = CheckExit(child);
		try
		{
			Assert.True(signals[Step.Ready].WaitOne(ProcessTimeout));
			Assert.False(GameLock.Writable);
			Assert.False(config.SaveConfig());
			Assert.False(config.SaveDebugConfig());
			Assert.Throws<IOException>(JSONConfig.Save);
			Assert.Equal(ConfigCommit.ReadOnly, ConfigStore.UpdateSettings(_ => throw new Exception("多开时不能开始编辑")));
			Assert.False(ConfigStore.TryEditMacro(() => throw new Exception("多开时不能修改宏")));
			var previousEvaluator = GlobalStatic.VEvaluator;
			var previousData = GlobalStatic.VariableData;
			try
			{
				using var evaluator = new VariableEvaluator(GlobalStatic.GameBaseData, GlobalStatic.ConstantData);
				GlobalStatic.VEvaluator = evaluator;
				Assert.True(evaluator.LoadFromFile(Path.Combine(root, "save01.sav")));
			}
			finally
			{
				GlobalStatic.VEvaluator = previousEvaluator;
				GlobalStatic.VariableData = previousData;
			}
			first.Dispose();
			signals[Step.Release].Set();
			Assert.True(signals[Step.Requested].WaitOne(ProcessTimeout));

			// 另一个实例已恢复单开并申请迁移，但仍使用根目录。取消和重试都不能提前复制。
			Assert.Null(GameStartup.Start(config, _ => throw new Exception(), _ => false));
			Assert.Equal(SaveMigrationState.Requested, ConfigData.ReadSettings().MigrationState);
			bool retried = false;
			var result = GameStartup.Start(config, _ => true, problem =>
			{
				Assert.Equal(StartupFailure.SaveFolderBusy, problem.Kind);
				Assert.False(retried);
				Assert.False(Directory.Exists(Path.Combine(root, "sav")));
				retried = true;
				signals[Step.Finish].Set();
				Assert.True(child.WaitForExit((int)ProcessTimeout.TotalMilliseconds));
				return true;
			});
			using (result)
			{
				Assert.True(retried);
				Assert.True(result?.Migration.UseSaveFolder);
				Assert.True(GameLock.Writable);
				Assert.True(File.Exists(Path.Combine(root, "sav", "save01.sav")));
				Assert.Equal(6234, ConfigData.ReadSettings().GetConfigValue<int>(ConfigCode.MaxLog));
			}
		}
		finally
		{
			signals[Step.Release].Set();
			signals[Step.Finish].Set();
			await completion;
		}
	}

	private static async Task RunSecondInstance(string root)
	{
		Program.SetDirPaths(root);
		using var signals = new Signals<Step>(root);
		var config = ConfigData.ReadSettings();
		string path = ConfigData.ConfigPath.FullName;
		byte[] original = File.ReadAllBytes(path);
		Assert.True(config.LoadConfig());
		Assert.True(JSONConfig.Load());
		Assert.False(File.Exists(JSONConfig.ConfigFilePath.FullName));
		Assert.Equal(original, File.ReadAllBytes(path));

		// 故意不 Dispose，覆盖操作系统在进程终止后释放占用的路径。
		_ = JoinRoot();
		Assert.False(GameLock.Writable);
		Assert.False(Config.SetLanguageSetting(config, "English"));
		Assert.Equal(original, File.ReadAllBytes(path));
		Assert.True(GlobalStatic.VEvaluator.SaveToFile(Path.Combine(root, "save01.sav"), "TEST", out string? reason), reason);

		string erb = Path.Combine(root, "erb", "test.erb");
		string resource = Path.Combine(root, "resources", "test.csv");
		foreach (string id in new[] { "ONE", "TWO" })
		{
			File.WriteAllLines(erb, ["@SYSTEM_TITLE", "PRINT " + id]);
			Assert.True((await ErbLoaderFixture.LoadErbFile(erb)).Loaded);
			File.WriteAllText(resource, id + ",ANIME,10,10");
			Assert.Null(AppContents.LoadContents(true));
			Assert.NotNull(AppContents.GetSprite(id));
		}
		Assert.Null(AppContents.GetSprite("ONE"));

		signals[Step.Ready].Set();
		Assert.True(signals[Step.Release].WaitOne(ProcessTimeout));
		Assert.True(GameLock.Writable);
		Assert.Equal(ConfigCommit.Saved, ConfigStore.UpdateSettings(latest =>
		{
			latest.ConfigureSaveFolder(true, true);
			latest.GetRequiredConfigItem(ConfigCode.MaxLog).SetValue(6234);
			return true;
		}));
		Assert.False(config.SaveConfig());
		Assert.False(Config.UseSaveFolder);
		signals[Step.Requested].Set();
		Assert.True(signals[Step.Finish].WaitOne(ProcessTimeout));
	}

	private static GameLock.Session JoinRoot()
	{
		using var access = new GameLock();
		return access.Join(false);
	}
}
