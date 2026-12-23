using System;
using System.Collections.Generic;
using System.IO;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;

namespace MinorShift.Emuera.Runtime.Config;

internal enum SaveMigrationState
{
	None,
	Requested,
	Pending
}

internal sealed record SaveMigrationResult(bool UseSaveFolder, bool ConfigSaved, string? Error, IReadOnlyList<string> Leftovers)
{
	internal List<string> Unverified { get; } = [];
}

internal enum MigrationPrompt
{
	Offer,
	Resume
}

internal enum MigrationConsent
{
	Undecided,
	Accepted,
	Declined
}

internal enum MigrationAction
{
	Prompt,
	Copy,
	UseRoot,
	UseFolder
}

internal static class SaveMigration
{
	internal static bool RequiresCheckOnEnable(this ConfigData config) =>
		!config.GetConfigValue<bool>(ConfigCode.UseSaveFolder) || config.MigrationState == SaveMigrationState.Pending;

	// Disabling the folder suspends recovery. Only a complete destination can retire Pending.
	internal static void ConfigureSaveFolder(this ConfigData config, bool enabled, bool requestMigration)
	{
		ConfigItem<bool> folder = config.GetRequiredConfigItem<bool>(ConfigCode.UseSaveFolder);
		bool check = config.RequiresCheckOnEnable() || requestMigration;
		folder.Value = enabled;
		if (config.MigrationState != SaveMigrationState.Pending)
		{
			config.MigrationState = folder.Value && check ? SaveMigrationState.Requested : SaveMigrationState.None;
		}
	}

	internal static bool ShouldCheckAtStartup(ConfigData config, string destination) =>
		!Program.AnalysisMode && config.GetConfigValue<bool>(ConfigCode.UseSaveFolder)
		&& (config.MigrationState != SaveMigrationState.None || !Directory.Exists(destination));

	internal static MigrationAction Decide(SaveMigrationState state, bool hasSources, MigrationConsent consent) =>
		(hasSources, consent, state) switch
		{
			(false, _, _) => MigrationAction.UseFolder,
			(true, MigrationConsent.Undecided, _) => MigrationAction.Prompt,
			(true, MigrationConsent.Accepted, _) => MigrationAction.Copy,
			(true, MigrationConsent.Declined, SaveMigrationState.Pending) => MigrationAction.UseRoot,
			_ => MigrationAction.UseFolder
		};

	// Null requests a prompt. Declining the initial offer keeps sav enabled, declining recovery keeps the originals active.
	internal static SaveMigrationResult? Check(GameLock access, ConfigData config, string destination, MigrationConsent consent)
	{
		try
		{
			List<string> sources = SaveMigrationFiles.FindSaves(Program.GameRoot.FullName);
			SaveMigrationState state = config.MigrationState;
			switch (Decide(state, sources.Count > 0, consent))
			{
				case MigrationAction.Prompt:
					return null;
				case MigrationAction.Copy:
					return Migrate(access, config, sources, destination);
				case MigrationAction.UseRoot:
					return FallBack(access, config, null);
				case MigrationAction.UseFolder:
					break;
				default:
					throw new InvalidOperationException();
			}

			Directory.CreateDirectory(destination);
			config.MigrationState = SaveMigrationState.None;
			return new(true, state == SaveMigrationState.None || config.SaveConfig(access), null, []);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return FallBack(access, config, ex.Message);
		}
	}

	private static SaveMigrationResult Migrate(GameLock access, ConfigData config, List<string> sources, string destination)
	{
		if (config.MigrationState != SaveMigrationState.Pending)
		{
			config.MigrationState = SaveMigrationState.Pending;
			if (!config.SaveConfig(access))
			{
				return FallBack(access, config, string.Format(TrMessageBox.ConfigSaveFailed.Text, ConfigData.ConfigPath.FullName));
			}
		}

		Directory.CreateDirectory(destination);
		SaveMigrationFiles.CopyAll(sources, destination);
		config.MigrationState = SaveMigrationState.None;
		if (!config.SaveConfig(access))
		{
			config.MigrationState = SaveMigrationState.Pending;
			return FallBack(access, config, string.Format(TrMessageBox.ConfigSaveFailed.Text, ConfigData.ConfigPath.FullName));
		}

		// Once the marker is cleared, a restart uses the complete destination even if cleanup was interrupted.
		return SaveMigrationFiles.Cleanup(sources, destination);
	}

	private static SaveMigrationResult FallBack(GameLock access, ConfigData config, string? error)
	{
		config.ConfigureSaveFolder(false, false);
		// A fixed setting cannot be changed on disk. Keep the pending marker for the next launch.
		bool saved = !config.GetConfigValue<bool>(ConfigCode.UseSaveFolder) && config.SaveConfig(access);
		return new(false, saved, error, []);
	}
}
