using MinorShift.Emuera.Runtime.Config.JSON;
using System;
using System.IO;

namespace MinorShift.Emuera.Runtime.Config;

internal enum StartupFailure
{
	MultipleInstancesDisabled,
	SaveFolderBusy,
	LockUnavailable,
	ConfigurationError,
	InvalidJson
}

internal readonly record struct StartupProblem(StartupFailure Kind, string? Detail = null);

internal sealed class GameSession(GameLock.Session lease, SaveMigrationResult migration, JsonSnapshot json, bool reloaded) : IDisposable
{
	internal SaveMigrationResult Migration { get; } = migration;
	internal JsonSnapshot Json { get; } = json;
	internal bool Reloaded { get; } = reloaded;

	public void Dispose() => lease.Dispose();
}

internal static class GameStartup
{
	// The main settings determine the language of subsequent prompts. No prompt holds the gate.
	internal static bool LoadConfiguration(ConfigData config, Func<StartupProblem, bool> retry, out bool saved)
	{
		saved = false;
		while (true)
		{
			try
			{
				saved = config.LoadConfig();
				return true;
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				if (!retry(Describe(ex)))
				{
					return false;
				}
			}
		}
	}

	private static StartupProblem Describe(Exception ex) =>
		new(ex is GameLockException ? StartupFailure.LockUnavailable : StartupFailure.ConfigurationError, ex.Message);

	internal static GameSession? Start(ConfigData config, Func<MigrationPrompt, bool> confirm, Func<StartupProblem, bool> retry)
	{
		SaveMigrationState? prompted = null;
		MigrationConsent answer = MigrationConsent.Undecided;
		bool reloaded = false;
		while (true)
		{
			StartupProblem? problem;
			try
			{
				using GameLock access = new();
				reloaded |= config.RefreshIfChanged();
				MigrationConsent consent = prompted == config.MigrationState ? answer : MigrationConsent.Undecided;
				GameSession? session = TryJoin(access, config, consent, reloaded, out problem);
				if (session != null)
				{
					return session;
				}
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				problem = Describe(ex);
			}

			if (problem is StartupProblem failure)
			{
				if (!retry(failure))
				{
					return null;
				}

				prompted = null;
				continue;
			}

			prompted = config.MigrationState;
			MigrationPrompt prompt = prompted == SaveMigrationState.Pending ? MigrationPrompt.Resume : MigrationPrompt.Offer;
			answer = confirm(prompt) ? MigrationConsent.Accepted : MigrationConsent.Declined;
		}
	}

	// Admission, JSON validation, migration and registration share one gate. Only a successful
	// admission publishes its snapshot. A null session without an error requests user consent.
	private static GameSession? TryJoin(GameLock access, ConfigData config, MigrationConsent consent, bool reloaded, out StartupProblem? problem)
	{
		string destination = Path.Combine(Program.GameRoot.FullName, "sav");
		bool enabled = config.GetConfigValue<bool>(ConfigCode.UseSaveFolder);
		bool check = SaveMigration.ShouldCheckAtStartup(config, destination);
		if (!access.CanJoin(enabled) || (check && !access.Exclusive))
		{
			problem = new(StartupFailure.SaveFolderBusy);
			return null;
		}

		if (!access.Exclusive && !config.GetConfigValue<bool>(ConfigCode.AllowMultipleInstances))
		{
			problem = new(StartupFailure.MultipleInstancesDisabled);
			return null;
		}

		JsonSnapshot? json = JSONConfig.Prepare(access);
		if (json == null)
		{
			problem = new(StartupFailure.InvalidJson);
			return null;
		}

		problem = null;
		SaveMigrationResult? result = check
			? SaveMigration.Check(access, config, destination, consent)
			: new(enabled, true, null, []);
		return result == null ? null : new GameSession(access.Join(result.UseSaveFolder), result, json, reloaded);
	}
}
