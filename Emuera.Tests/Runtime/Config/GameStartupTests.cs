using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using Xunit;

namespace Emuera.Tests.Runtime;

/// <summary>启动时锁与配置异常均应在锁外报告，允许在完整核对后重试。</summary>
public class GameStartupTests
{
	[Fact]
	public void LockUnavailableAfterMainRead_RetryLoadsLatestJson()
	{
		string root = GameRootScope.UseTempRoot("startup-lock");
		var config = ConfigData.ReadSettings();
		Assert.True(config.SaveConfig());
		using var blocker = File.Open(Path.Combine(root, ".emuera.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
		int attempts = 0;
		using var session = GameStartup.Start(config, _ => throw new Exception(), problem =>
		{
			Assert.Equal(StartupFailure.LockUnavailable, problem.Kind);
			Assert.False(File.Exists(JSONConfig.ConfigFilePath.FullName));
			Assert.Equal(0, attempts++);
			blocker.Dispose();
			File.WriteAllText(JSONConfig.ConfigFilePath.FullName, """{"UseNewRandom":true}""");
			return true;
		});
		Assert.Equal(1, attempts);
		Assert.NotNull(session);
		Assert.True(session.Json.Data.UseNewRandom);
	}

	[Fact]
	public void InvalidJson_CancelPreservesRequestAndSaves()
	{
		string root = GameRootScope.UseTempRoot("startup-invalid-json");
		var config = ConfigData.ReadSettings();
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		File.WriteAllText(Path.Combine(root, "save01.sav"), "original");
		File.WriteAllText(JSONConfig.ConfigFilePath.FullName, "{");
		var errors = new List<StartupFailure>();
		using var session = GameStartup.Start(config, _ => throw new Exception(), problem =>
		{
			errors.Add(problem.Kind);
			Assert.True(GameLock.Writable);
			return false;
		});
		Assert.Null(session);
		Assert.Equal(StartupFailure.InvalidJson, Assert.Single(errors));
		Assert.Equal(SaveMigrationState.Requested, ConfigData.ReadSettings().MigrationState);
		Assert.False(Directory.Exists(Path.Combine(root, "sav")));
		Assert.Equal("original", File.ReadAllText(Path.Combine(root, "save01.sav")));
	}

	[Fact]
	public void ConfirmedMigration_UsesConfigAndJsonFromTheSameAdmission()
	{
		string root = GameRootScope.UseTempRoot("startup-refresh");
		var config = ConfigData.ReadSettings();
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		File.WriteAllText(Path.Combine(root, "save01.sav"), "original");

		using var session = GameStartup.Start(config, _ =>
		{
			Assert.Equal(ConfigCommit.Saved, ConfigStore.UpdateSettings(settings =>
			{
				settings.GetRequiredConfigItem(ConfigCode.MaxLog).SetValue(7321);
				return true;
			}));
			File.WriteAllText(JSONConfig.ConfigFilePath.FullName, """{"UseNewRandom":true}""");
			return true;
		}, _ => throw new Exception());

		Assert.NotNull(session);
		Assert.True(session.Reloaded);
		Assert.True(session.Json.Data.UseNewRandom);
		Assert.Equal(7321, config.GetConfigValue<int>(ConfigCode.MaxLog));
		Assert.Equal("original", File.ReadAllText(Path.Combine(root, "sav", "save01.sav")));
	}

	[Fact]
	public void InvalidMarkerBeforeMainLoad_CanCancelWithoutWriting()
	{
		GameRootScope.UseTempRoot("startup-marker");
		var config = ConfigData.ReadSettings();
		string path = ConfigData.ConfigPath.FullName;
		const string damaged = "Use sav folder:YES\nSave migration:Pend";
		File.WriteAllText(path, damaged);
		var errors = new List<StartupFailure>();
		Assert.False(GameStartup.LoadConfiguration(config, problem =>
		{
			errors.Add(problem.Kind);
			Assert.True(GameLock.Writable);
			return false;
		}, out bool saved));
		Assert.False(saved);
		Assert.Equal(StartupFailure.ConfigurationError, Assert.Single(errors));
		Assert.Equal(damaged, File.ReadAllText(path));
	}
}
