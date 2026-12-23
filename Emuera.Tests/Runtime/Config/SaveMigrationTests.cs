using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using Xunit;

namespace Emuera.Tests.Runtime;

/// <summary>旧存档迁移必须在全部复制成功后才能删除原件。每次重启都从磁盘重读配置。</summary>
public class SaveMigrationTests
{
	private readonly string root = GameRootScope.UseTempRoot("save-migration");
	private readonly ConfigData config = ConfigData.Instance.Copy();
	private string Source(string name) => Path.Combine(root, name);
	private string Target(string name) => Path.Combine(root, "sav", name);

	public SaveMigrationTests()
	{
		var enabled = config.GetRequiredConfigItem<bool>(ConfigCode.UseSaveFolder);
		enabled.Fixed = false;
		enabled.Value = true;
		File.WriteAllText(Source("global.sav"), "global");
		File.WriteAllText(Source("save01.sav"), "slot1");
		Assert.True(config.SaveConfig());
	}

	private static SaveMigrationResult Run(ConfigData config, Func<MigrationPrompt, bool> confirm)
	{
		using var session = GameStartup.Start(config, confirm, problem => throw new Exception($"意外的启动错误 {problem}"));
		Assert.NotNull(session);
		return session.Migration;
	}

	private void AssertConfigReadFailure()
	{
		var problems = new List<StartupFailure>();
		using var session = GameStartup.Start(config, _ => throw new Exception(), problem =>
		{
			problems.Add(problem.Kind);
			return false;
		});
		Assert.Null(session);
		Assert.Equal(StartupFailure.ConfigurationError, Assert.Single(problems));
	}

	private ConfigData Restart()
	{
		var next = ConfigData.Instance.Copy();
		Assert.True(next.loadConfig(Source("emuera.config"), false));
		return next;
	}

	[Fact]
	public void MigrationAndAutomaticWriteBack_PreserveColonsInUnrelatedValues()
	{
		const string arguments = " /line:column: ";
		const string icon = @"C:\icons\game.ico";
		string path = Source("emuera.config");
		File.WriteAllLines(path, ["Use sav folder:YES", "Reduce argument on load:NO",
			"Text editor command line arguments:" + arguments, "Path to a custom window icon:" + icon]);
		Assert.True(Run(ConfigData.ReadSettings(), _ => true).UseSaveFolder);
		void CheckValues()
		{
			var saved = ConfigData.ReadSettings();
			Assert.Equal(arguments, saved.GetConfigValue<string>(ConfigCode.EditorArgument));
			Assert.Equal(icon, saved.GetConfigValue<string>(ConfigCode.EmueraIcon));
			Assert.Equal(SaveMigrationState.None, saved.MigrationState);
		}
		CheckValues();
		Assert.Equal(ConfigCommit.Saved, ConfigStore.UpdateSetting(ConfigCode.CBUseClipboard, true));
		CheckValues();
	}

	[Fact]
	public void FirstUse_CopiesOnlyRootSaves_AndRemovesOriginals()
	{
		File.WriteAllText(Source("other.sav"), "keep");
		var result = Run(config, prompt => { Assert.Equal(MigrationPrompt.Offer, prompt); return true; });
		Assert.True(result.UseSaveFolder);
		Assert.Null(result.Error);
		Assert.Empty(result.Leftovers);
		Assert.Equal("global", File.ReadAllText(Target("global.sav")));
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
		Assert.False(File.Exists(Source("global.sav")));
		Assert.False(File.Exists(Source("save01.sav")));
		Assert.Equal("keep", File.ReadAllText(Source("other.sav")));
		Assert.Equal(SaveMigrationState.None, Restart().MigrationState);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void LockedSecondFile_ReenableAlwaysOffersRecovery(bool accept)
	{
		using (FileStream locked = File.Open(Source("save01.sav"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			var result = Run(config, _ => true);
			Assert.False(result.UseSaveFolder);
			Assert.Contains("save01.sav", result.Error);
			Assert.True(result.ConfigSaved);
		}
		Assert.Equal("global", File.ReadAllText(Source("global.sav")));
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
		Assert.Equal("global", File.ReadAllText(Target("global.sav")));
		Assert.False(File.Exists(Target("save01.sav")));
		Assert.Empty(Directory.GetFiles(Source("sav"), "*.tmp"));

		var next = Restart();
		Assert.False(next.GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.Equal(SaveMigrationState.Pending, next.MigrationState);
		Assert.False(Run(next, _ => throw new Exception()).UseSaveFolder);
		// 保存无关设置、重新启用后再次保存，均不能清除恢复标记。
		next.ConfigureSaveFolder(false, false);
		Assert.True(next.SaveConfig());
		next = Restart();
		next.ConfigureSaveFolder(true, true);
		Assert.True(next.SaveConfig());
		next = Restart();
		Assert.True(next.RequiresCheckOnEnable());
		next.ConfigureSaveFolder(true, false);
		Assert.True(next.SaveConfig());
		using FileStream existing = File.OpenRead(Target("global.sav"));
		bool prompted = false;
		var retry = Run(Restart(), prompt =>
		{
			Assert.Equal(MigrationPrompt.Resume, prompt);
			prompted = true;
			return accept;
		});
		Assert.True(prompted);
		Assert.Equal(accept, retry.UseSaveFolder);
		Assert.True(retry.ConfigSaved);
		Assert.Null(retry.Error);
		Assert.Empty(retry.Leftovers);
		Assert.Equal(!accept, File.Exists(Source("global.sav")));
		Assert.Equal(accept, File.Exists(Target("save01.sav")));
		Assert.Equal("slot1", File.ReadAllText(accept ? Target("save01.sav") : Source("save01.sav")));
		Assert.Equal(accept, Run(Restart(), _ => throw new Exception()).UseSaveFolder);
		Assert.Equal(accept ? SaveMigrationState.None : SaveMigrationState.Pending, Restart().MigrationState);
	}

	[Fact]
	public void DeclinedRecovery_ReenableStillResumesInsteadOfUsingPartialFolder()
	{
		Directory.CreateDirectory(Source("sav"));
		File.Copy(Source("global.sav"), Target("global.sav"));
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		Assert.False(Run(Restart(), _ => false).UseSaveFolder);
		var reenable = Restart();
		reenable.ConfigureSaveFolder(true, false);
		Assert.True(reenable.SaveConfig());
		Assert.True(Run(Restart(), prompt => prompt == MigrationPrompt.Resume).UseSaveFolder);
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
		Assert.Equal(SaveMigrationState.None, Restart().MigrationState);
	}

	[Fact]
	public void Decline_DoesNotAskAgain_ManualRequestRecoversLegacySplit()
	{
		Assert.True(Run(config, _ => false).UseSaveFolder);
		var next = Restart();
		Assert.True(Run(next, _ => throw new Exception()).UseSaveFolder);
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
		Assert.Empty(Directory.GetFiles(Source("sav")));
		File.WriteAllText(Target("save02.sav"), "legacy");
		next.ConfigureSaveFolder(true, true);
		Assert.True(next.SaveConfig());
		Assert.True(Run(Restart(), _ => true).UseSaveFolder);
		Assert.Equal("legacy", File.ReadAllText(Target("save02.sav")));
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Pending_RestartCanResumeOrFallBack(bool accept)
	{
		Directory.CreateDirectory(Source("sav"));
		File.Copy(Source("global.sav"), Target("global.sav"));
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		var result = Run(Restart(), prompt => { Assert.Equal(MigrationPrompt.Resume, prompt); return accept; });
		Assert.Equal(accept, result.UseSaveFolder);
		Assert.Equal(accept, File.Exists(Target("save01.sav")));
		Assert.Equal(!accept, File.Exists(Source("global.sav")));
		Assert.Equal(!accept, File.Exists(Source("save01.sav")));
		var next = Restart();
		Assert.Equal(accept, next.GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.Equal(accept ? SaveMigrationState.None : SaveMigrationState.Pending, next.MigrationState);
	}

	[Fact]
	public void DifferentBytesSameLength_RejectsBeforeCopyingAnything()
	{
		Directory.CreateDirectory(Source("sav"));
		File.WriteAllText(Target("save01.sav"), "slot2");
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		var result = Run(config, _ => true);
		Assert.False(result.UseSaveFolder);
		Assert.Contains("save01.sav", result.Error);
		Assert.Equal("slot2", File.ReadAllText(Target("save01.sav")));
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
		Assert.False(File.Exists(Target("global.sav")));
		Assert.True(File.Exists(Source("global.sav")));
	}

	[Fact]
	public void DeleteDenied_ReportsResidualWithoutRetryOrRollback()
	{
		using (FileStream handle = File.OpenRead(Source("global.sav")))
		{
			var result = Run(config, _ => true);
			Assert.True(result.UseSaveFolder);
			Assert.Contains("global.sav", Assert.Single(result.Leftovers));
			Assert.Null(result.Error);
		}
		Assert.True(Run(Restart(), _ => throw new Exception()).UseSaveFolder);
		Assert.True(File.Exists(Source("global.sav")));
		Assert.False(File.Exists(Source("save01.sav")));
		Assert.Equal("global", File.ReadAllText(Target("global.sav")));
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
	}

	[Fact]
	public void LockedConfig_CannotMarkPending_DoesNotStartCopy()
	{
		using FileStream handle = File.OpenRead(Source("emuera.config"));
		var result = Run(config, _ => true);
		Assert.False(result.UseSaveFolder);
		Assert.False(result.ConfigSaved);
		Assert.True(File.Exists(Source("global.sav")));
		Assert.False(File.Exists(Target("global.sav")));
		Assert.False(Directory.Exists(Source("sav")));
	}

	[Fact]
	public void EmptyRoot_CreatesFolderWithoutPrompt_ConsumesRequest()
	{
		string emptyRoot = GameRootScope.UseTempRoot("empty-save-migration");
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		var result = Run(config, _ => throw new Exception());
		Assert.True(result.UseSaveFolder);
		Assert.True(Directory.Exists(Path.Combine(emptyRoot, "sav")));
		Assert.Equal(SaveMigrationState.None, config.MigrationState);
		Assert.DoesNotContain(config.GetRequiredConfigItem(ConfigCode.SaveMigration).WrittenKey, File.ReadAllText(Path.Combine(emptyRoot, "emuera.config")));
	}

	[Fact]
	public void ExistingFolder_CanCancelScheduledCheckBeforeRestart()
	{
		Directory.CreateDirectory(Source("sav"));
		config.ConfigureSaveFolder(true, true);
		Assert.Equal(SaveMigrationState.Requested, config.MigrationState);
		config.ConfigureSaveFolder(true, false);
		Assert.True(config.SaveConfig());
		Assert.True(Run(Restart(), _ => throw new Exception()).UseSaveFolder);
		Assert.True(File.Exists(Source("save01.sav")));
		Assert.Empty(Directory.GetFiles(Source("sav")));
	}

	[Fact]
	public void Resume_CannotClearMarker_KeepsOriginalsAndRetriesOnRestart()
	{
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		using (FileStream handle = File.OpenRead(Source("emuera.config")))
		{
			var result = Run(config, _ => true);
			Assert.False(result.UseSaveFolder);
			Assert.False(result.ConfigSaved);
			Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
			Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
			Assert.Equal("global", File.ReadAllText(Source("global.sav")));
		}

		var next = Restart();
		Assert.Equal(SaveMigrationState.Pending, next.MigrationState);
		Assert.True(Run(next, prompt => prompt == MigrationPrompt.Resume).UseSaveFolder);
		Assert.False(File.Exists(Source("save01.sav")));
		Assert.Equal(SaveMigrationState.None, Restart().MigrationState);
	}

	[Fact]
	public void Cleanup_NewGenerationWithSameLengthIsPreserved()
	{
		Directory.CreateDirectory(Source("sav"));
		File.Copy(Source("save01.sav"), Target("save01.sav"));
		File.WriteAllText(Source("save01.sav"), "slot2");

		Assert.Throws<IOException>(() => SaveMigrationFiles.DeleteOriginalIfIdentical(Source("save01.sav"), Target("save01.sav")));
		Assert.Equal("slot2", File.ReadAllText(Source("save01.sav")));
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
	}

	[Fact]
	public void ReenableWithoutRestart_UsesLastSavedChoiceForRequiredCheck()
	{
		config.ConfigureSaveFolder(false, false);
		Assert.True(config.SaveConfig());
		Assert.True(config.RequiresCheckOnEnable());

		var next = config.Copy();
		Assert.True(next.RequiresCheckOnEnable());
		next.ConfigureSaveFolder(true, false);
		Assert.Equal(SaveMigrationState.Requested, next.MigrationState);
		Assert.False(next.RequiresCheckOnEnable());
		next.MigrationState = SaveMigrationState.Pending;
		Assert.True(next.RequiresCheckOnEnable());
	}

	[Fact]
	public void RecoveryPrompt_OtherInstanceFinishes_DeclineCannotSwitchToEmptyRoot()
	{
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		var waiting = Restart();
		var result = Run(waiting, prompt =>
		{
			Assert.Equal(MigrationPrompt.Resume, prompt);
			var completed = Run(Restart(), _ => true);
			Assert.True(completed.UseSaveFolder);
			Assert.False(File.Exists(Source("save01.sav")));
			return false;
		});
		Assert.True(result.UseSaveFolder);
		Assert.Equal(SaveMigrationState.None, waiting.MigrationState);
		Assert.True(Restart().GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
	}

	[Fact]
	public void RecoveryPrompt_OtherInstanceFallsBack_ConsentCannotOverrideIt()
	{
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		var waiting = Restart();
		var result = Run(waiting, _ =>
		{
			Assert.False(Run(Restart(), _ => false).UseSaveFolder);
			return true;
		});
		Assert.False(result.UseSaveFolder);
		Assert.False(waiting.GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.False(Restart().GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
	}

	[Fact]
	public void AnalysisMode_LeavesRequestAndOriginalSettingsForNormalStartup()
	{
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		byte[] before = File.ReadAllBytes(Source("emuera.config"));
		bool previous = Program.AnalysisMode;
		try
		{
			Program.AnalysisMode = true;
			var analysis = Restart();
			Assert.Equal(10000, analysis.GetConfigValue<int>(ConfigCode.MaxLog));
			Run(analysis, _ => throw new Exception("分析模式不应弹出迁移提示"));
			Assert.Equal(before, File.ReadAllBytes(Source("emuera.config")));
			Assert.False(Directory.Exists(Source("sav")));
			Assert.Equal(SaveMigrationState.Requested, analysis.MigrationState);
		}
		finally
		{
			Program.AnalysisMode = previous;
		}
	}

	[Fact]
	public void ForcedOption_FallsBackForThisRunAndKeepsRecoveryMarker()
	{
		config.GetRequiredConfigItem<bool>(ConfigCode.UseSaveFolder).Fixed = true;
		using FileStream locked = File.Open(Source("save01.sav"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
		var result = Run(config, _ => true);
		Assert.False(result.UseSaveFolder);
		Assert.False(result.ConfigSaved);
		Assert.True(config.GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		Assert.Equal(SaveMigrationState.Pending, Restart().MigrationState);
	}

	[Fact]
	public void Prompt_ChangesToOtherSettingsSurviveMigration()
	{
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		var result = Run(config, _ =>
		{
			var other = ConfigData.ReadSettings();
			other.GetRequiredConfigItem(ConfigCode.MaxLog).SetValue(6234);
			Assert.True(other.SaveConfig());
			return true;
		});

		Assert.Equal(6234, config.GetConfigValue<int>(ConfigCode.MaxLog));
		Assert.True(result.UseSaveFolder);
		Assert.Equal(6234, Restart().GetConfigValue<int>(ConfigCode.MaxLog));
	}

	[Fact]
	public void Cleanup_OnlyVerifiedOriginalsCanBeRecommendedForRemoval()
	{
		Directory.CreateDirectory(Source("sav"));
		File.Copy(Source("global.sav"), Target("global.sav"));
		File.WriteAllText(Target("save01.sav"), "slot2");
		using var locked = File.OpenRead(Source("global.sav"));
		var result = SaveMigrationFiles.Cleanup([Source("global.sav"), Source("save01.sav")], Source("sav"));

		Assert.True(result.UseSaveFolder);
		Assert.Equal(Source("global.sav"), Assert.Single(result.Leftovers));
		Assert.Equal(Source("save01.sav"), Assert.Single(result.Unverified));
		Assert.Equal("slot2", File.ReadAllText(Target("save01.sav")));
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
	}

	[Fact]
	public void ExistingFolder_CannotVerifySettings_DoesNotFallBackOrWrite()
	{
		Directory.CreateDirectory(Source("sav"));
		File.WriteAllText(Target("save02.sav"), "in use");
		byte[] before = File.ReadAllBytes(Source("emuera.config"));
		using (File.Open(Source("emuera.config"), FileMode.Open, FileAccess.Read, FileShare.None))
		{
			AssertConfigReadFailure();
			Assert.True(config.GetConfigValue<bool>(ConfigCode.UseSaveFolder));
		}

		Assert.Equal(before, File.ReadAllBytes(Source("emuera.config")));
		Assert.True(Run(config, _ => throw new Exception()).UseSaveFolder);
		Assert.Equal("in use", File.ReadAllText(Target("save02.sav")));
	}

	[Fact]
	public void SwitchBackToRoot_WaitsForRunningSavInstanceEvenWithoutMigrationMarker()
	{
		config.ConfigureSaveFolder(false, false);
		Assert.True(config.SaveConfig());
		using var other = new GameLock.Session(true);
		bool asked = false;
		var result = GameStartup.Start(config, _ => throw new Exception(), problem =>
		{
			asked = true;
			Assert.Equal(StartupFailure.SaveFolderBusy, problem.Kind);
			return false;
		});

		Assert.True(asked);
		Assert.Null(result);
		other.Dispose();
		Assert.False(Run(config, _ => throw new Exception()).UseSaveFolder);
	}

	[Fact]
	public void SingleInstanceSetting_OnlyChecksTheSameGameDirectory()
	{
		config.ConfigureSaveFolder(false, false);
		config.GetRequiredConfigItem(ConfigCode.AllowMultipleInstances).SetValue(false);
		Assert.True(config.SaveConfig());
		using var other = new GameLock.Session(false);
		Assert.Null(GameStartup.Start(config, _ => throw new Exception(), problem =>
		{
			Assert.Equal(StartupFailure.MultipleInstancesDisabled, problem.Kind);
			return false;
		}));

		GameRootScope.UseTempRoot("another-game");
		var different = ConfigData.ReadSettings();
		different.GetRequiredConfigItem(ConfigCode.AllowMultipleInstances).SetValue(false);
		Assert.True(different.SaveConfig());
		Assert.False(Run(different, _ => throw new Exception()).UseSaveFolder);
	}

	[Fact]
	public void StaleSettings_CannotRemoveNewRequestEvenWithSameFileTimestamp()
	{
		var stale = Restart();
		DateTime written = File.GetLastWriteTimeUtc(Source("emuera.config"));
		config.ConfigureSaveFolder(true, true);
		Assert.True(config.SaveConfig());
		File.SetLastWriteTimeUtc(Source("emuera.config"), written);
		stale.GetRequiredConfigItem(ConfigCode.MaxLog).SetValue(5001);
		Assert.False(stale.SaveConfig());
		Assert.Equal(SaveMigrationState.Requested, Restart().MigrationState);
	}

	[Fact]
	public void TruncatedParse_CannotCommitAPartialConfigOverMigrationState()
	{
		config.MigrationState = SaveMigrationState.Pending;
		Assert.True(config.SaveConfig());
		string path = Source("emuera.config");
		string damaged = "Window width:INVALID" + Environment.NewLine + File.ReadAllText(path);
		File.WriteAllText(path, damaged);

		Assert.Equal(ConfigCommit.Failed, ConfigStore.UpdateSettings(_ => true));
		AssertConfigReadFailure();
		Assert.Equal(damaged, File.ReadAllText(path));
		Assert.False(Directory.Exists(Source("sav")));
	}

	[Theory]
	[InlineData("Pend")]
	[InlineData("")]
	[InlineData("99")]
	[InlineData("1")]
	[InlineData("Pending:None")]
	[InlineData("Requested, Pending")]
	public void InvalidMarker_BlocksAdmissionAndAllWriteBack(string marker)
	{
		Directory.CreateDirectory(Source("sav"));
		File.Copy(Source("global.sav"), Target("global.sav"));
		string path = Source("emuera.config");
		File.AppendAllText(path, $"Save migration:{marker}\n");
		byte[] before = File.ReadAllBytes(path);
		AssertConfigReadFailure();
		Assert.Equal(ConfigCommit.Failed, ConfigStore.UpdateSettings(_ => true));
		Assert.Equal(before, File.ReadAllBytes(path));
		Assert.False(File.Exists(Target("save01.sav")));
		Assert.Equal("slot1", File.ReadAllText(Source("save01.sav")));
	}

	[Fact]
	public void SwitchFolder_WhenMultipleInstancesDisabled_OffersRetryBeforeJoining()
	{
		config.ConfigureSaveFolder(true, true);
		config.GetRequiredConfigItem(ConfigCode.AllowMultipleInstances).SetValue(false);
		Assert.True(config.SaveConfig());
		using var other = new GameLock.Session(false);
		int attempts = 0;
		var result = GameStartup.Start(config, _ => true, problem =>
		{
			Assert.Equal(StartupFailure.SaveFolderBusy, problem.Kind);
			Assert.Equal(SaveMigrationState.Requested, Restart().MigrationState);
			Assert.False(Directory.Exists(Source("sav")));
			other.Dispose();
			attempts++;
			return true;
		});
		using (result)
		{
			Assert.Equal(1, attempts);
			Assert.True(result?.Migration.UseSaveFolder);
			Assert.Equal("slot1", File.ReadAllText(Target("save01.sav")));
		}
	}
}
