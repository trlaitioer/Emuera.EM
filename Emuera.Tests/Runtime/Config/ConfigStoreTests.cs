using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using Xunit;

namespace Emuera.Tests.Runtime;

/// <summary>验证设置提交会同时核对两个文件的快照，并允许在主配置写入成功后重试 JSON 写入。</summary>
public class ConfigStoreTests
{
	public ConfigStoreTests()
	{
		GameRootScope.UseTempRoot("config-store");
		Assert.True(ConfigData.ReadSettings().SaveConfig());
		File.WriteAllText(JSONConfig.ConfigFilePath.FullName, "{}");
	}

	[Fact]
	public void SharedEditor_AllowsReadingAndStillRejectsAStaleCommit()
	{
		string path = ConfigData.ConfigPath.FullName;
		string json = JSONConfig.ConfigFilePath.FullName;
		string debug = ConfigData.ConfigDebugPath.FullName;
		Directory.CreateDirectory(Program.DebugRoot.FullName);
		File.WriteAllText(debug, "Debug window width:741");
		File.WriteAllText(json, """{"UseNewRandom":true}""");
		File.AppendAllText(path, "Text editor command line arguments:/line:\n");
		ConfigStore.Edit edit;
		using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
		using (File.Open(json, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
		using (File.Open(debug, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
		{
			edit = Assert.IsType<ConfigStore.Edit>(ConfigStore.Open());
			Assert.True(edit.Json.UseNewRandom);
			Assert.Equal(741, ConfigStore.OpenDebug().Settings.GetConfigValue<int>(ConfigCode.DebugWindowWidth));
			Assert.Equal("/line:", edit.Settings.GetConfigValue<string>(ConfigCode.EditorArgument));
			Assert.True(edit.Settings.IsCurrent);
		}

		File.AppendAllText(path, "Text editor command line arguments:/changed:\n");
		Assert.Equal(ConfigCommit.Changed, edit.Commit(edit.Settings.Copy()));
		Assert.Equal("/changed:", ConfigData.ReadSettings().GetConfigValue<string>(ConfigCode.EditorArgument));
	}

	[Fact]
	public void MenuCommand_RespectsNewlyFixedSetting()
	{
		string path = ConfigData.ConfigPath.FullName;
		byte[] original = File.ReadAllBytes(path);
		Directory.CreateDirectory(Program.CsvRoot.FullName);
		File.WriteAllText(Path.Combine(Program.CsvRoot.FullName, "_fixed.config"), "Emuera interface language:eng\n");

		Assert.Equal(ConfigCommit.Unchanged, ConfigStore.UpdateSetting(ConfigCode.EmueraLang, "zhs"));
		Assert.Equal(original, File.ReadAllBytes(path));
		Assert.Equal("eng", ConfigData.ReadSettings().GetConfigValue<string>(ConfigCode.EmueraLang));
	}

	[Fact]
	public void UnchangedSettings_DoNotAttemptToWrite()
	{
		using var locked = File.OpenRead(ConfigData.ConfigPath.FullName);
		Assert.Equal(ConfigCommit.Unchanged, ConfigStore.UpdateSettings(_ => false));
		Assert.Equal(ConfigCommit.Failed, ConfigStore.UpdateSettings(_ => true));
	}

	[Fact]
	public void MacroEdit_HoldsAdmissionGateUntilItReturns()
	{
		bool edited = false;
		Assert.True(ConfigStore.TryEditMacro(() =>
		{
			Assert.Throws<GameLockException>(() => new GameLock(wait: false));
			edited = true;
		}));
		Assert.True(edited);
		Assert.True(GameLock.Writable);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void ChangedFile_RejectsBothWrites(bool changeJson)
	{
		var edit = Assert.IsType<ConfigStore.Edit>(ConfigStore.Open());
		var changes = edit.Settings.Copy();
		changes.ConfigureSaveFolder(true, true);
		edit.Json.UseNewRandom = true;
		string main = ConfigData.ConfigPath.FullName;
		string json = JSONConfig.ConfigFilePath.FullName;
		File.AppendAllText(changeJson ? json : main, " ");
		var expectedMain = File.ReadAllBytes(main);
		var expectedJson = File.ReadAllBytes(json);
		Assert.Equal(ConfigCommit.Changed, edit.Commit(changes));
		Assert.Equal(expectedMain, File.ReadAllBytes(main));
		Assert.Equal(expectedJson, File.ReadAllBytes(json));
	}

	[Fact]
	public void ReadOnlySnapshot_RemainsReadOnlyAfterOtherSessionCloses()
	{
		ConfigStore.Edit view;
		using (var other = new GameLock.Session(false))
		{
			view = Assert.IsType<ConfigStore.Edit>(ConfigStore.Open());
			Assert.True(view.ReadOnly);
		}

		var changes = view.Settings.Copy();
		changes.ConfigureSaveFolder(true, true);
		Assert.Equal(ConfigCommit.ReadOnly, view.Commit(changes));
		Assert.Equal(SaveMigrationState.None, ConfigData.ReadSettings().MigrationState);
		Assert.False(Assert.IsType<ConfigStore.Edit>(ConfigStore.Open()).ReadOnly);
	}

	[Fact]
	public void PartialSave_RetryKeepsCommittedMainSettings()
	{
		var edit = Assert.IsType<ConfigStore.Edit>(ConfigStore.Open());
		var changes = edit.Settings.Copy();
		changes.ConfigureSaveFolder(true, true);
		edit.Json.UseNewRandom = true;
		var previous = JSONConfig.Current;
		Assert.NotNull(previous.Data);
		try
		{
			// 从本用例的文件建立运行时基线，避免依赖其他测试初始化的全局值。
			Assert.True(JSONConfig.Load());
			var baseline = JSONConfig.Current;
			Assert.NotNull(baseline.Data);
			Assert.False(baseline.Data.UseNewRandom);
			Assert.NotSame(edit.Json, baseline.Data);
			using (File.OpenRead(JSONConfig.ConfigFilePath.FullName))
			{
				Assert.Equal(ConfigCommit.MainOnly, edit.Commit(changes));
			}

			Assert.Same(baseline.Data, JSONConfig.Data);
			Assert.False(JSONConfig.Data.UseNewRandom);
			Assert.Equal(SaveMigrationState.Requested, ConfigData.ReadSettings().MigrationState);
			Assert.Equal("{}", File.ReadAllText(JSONConfig.ConfigFilePath.FullName));
			Assert.Equal(ConfigCommit.Saved, edit.Commit(edit.Settings.Copy()));
			Assert.True(JSONConfig.Data.UseNewRandom);
			var saved = Assert.IsType<ConfigStore.Edit>(ConfigStore.Open());
			Assert.True(saved.Json.UseNewRandom);
			Assert.Equal(SaveMigrationState.Requested, saved.Settings.MigrationState);
		}
		finally
		{
			JSONConfig.Publish(previous);
		}
	}
}
