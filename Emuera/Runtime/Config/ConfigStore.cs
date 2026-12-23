using MinorShift.Emuera.Runtime.Config.JSON;
using System;
using System.IO;

namespace MinorShift.Emuera.Runtime.Config;

internal enum ConfigCommit
{
	Saved,
	Unchanged,
	ReadOnly,
	Changed,
	Failed,
	MainOnly
}

internal static class ConfigStore
{
	// A nonblocking hint for UI state. Persistence always checks again under the gate.
	internal static bool Writable => GameLock.Writable;

	internal static bool CanRememberResize => GameLock.IsSoleInstance();

	internal static bool TryEditMacro(Action edit) => GameLock.TryEdit(edit);

	internal static bool LoadConfig(this ConfigData config)
	{
		using (GameLock read = new())
		{
			ConfigData.ReadSettings().CopySettingsTo(config);
		}

		// Applying settings can display validation warnings.
		Config.SetConfig(config);
		bool needSave = !config.HasUserConfig;
		if (Config.CheckUpdate())
		{
			config.GetRequiredItem(ConfigCode.LastKey).SetValue(Config.LastKey);
			needSave = true;
		}

		if (!needSave)
		{
			return true;
		}

		using GameLock access = new();
		return !access.CanWrite || !config.IsCurrent || config.SaveConfig(access);
	}

	internal static bool SaveConfig(this ConfigData config) => TryWrite(config.SaveConfig);

	internal static bool SaveDebugConfig(this ConfigData config) => TryWrite(config.SaveDebugConfig);

	internal static bool SaveMacro(string path, Action<StreamWriter> write) => TryWrite(_ =>
	{
		using StreamWriter writer = new(path, false, Config.Encode);
		write(writer);
		return true;
	});

	// Menu commands and window geometry edit only their own fields in the current disk version.
	internal static ConfigCommit UpdateSetting<T>(ConfigCode code, T value) =>
		UpdateSettings(settings =>
		{
			ConfigItem<T> item = settings.GetRequiredConfigItem<T>(code);
			if (item.Fixed)
			{
				return false;
			}

			item.Value = value;
			return true;
		});

	internal static ConfigCommit UpdateSettings(Func<ConfigData, bool> change) =>
		WithWriteAccess(access =>
		{
			ConfigData settings = ConfigData.ReadSettings();
			if (!change(settings))
			{
				return ConfigCommit.Unchanged;
			}

			return settings.SaveConfig(access) ? ConfigCommit.Saved : ConfigCommit.Failed;
		});

	private static bool TryWrite(Func<GameLock, bool> write) =>
		WithWriteAccess(access => write(access) ? ConfigCommit.Saved : ConfigCommit.Failed) == ConfigCommit.Saved;

	private static ConfigCommit WithWriteAccess(Func<GameLock, ConfigCommit> write)
	{
		try
		{
			using GameLock access = new();
			return access.CanWrite ? write(access) : ConfigCommit.ReadOnly;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.EncoderFallbackException)
		{
			return ConfigCommit.Failed;
		}
	}

	internal static (ConfigData Settings, bool ReadOnly) OpenDebug()
	{
		using GameLock access = new();
		return (ConfigData.ReadDebugSettings(), !access.CanWrite);
	}

	internal static Edit? Open()
	{
		using GameLock access = new();
		ConfigData settings = ConfigData.ReadSettings();
		if (!JSONConfig.TryRead(out JSONConfigData? json, out ConfigVersion version))
		{
			return null;
		}

		return new Edit(settings, new JsonSnapshot(json ?? new JSONConfigData(), version), !access.CanWrite);
	}

	// The dialog holds an editable snapshot, never the admission gate. Both versions must
	// still match before the first write. A partial commit advances only the main version.
	internal sealed class Edit(ConfigData settings, JsonSnapshot json, bool readOnly)
	{
		internal ConfigData Settings { get; private set; } = settings;
		internal JSONConfigData Json => json.Data;
		internal bool ReadOnly { get; } = readOnly;

		internal ConfigCommit Commit(ConfigData changes)
		{
			using GameLock access = new();
			if (ReadOnly || !access.CanWrite)
			{
				return ConfigCommit.ReadOnly;
			}

			if (!Settings.IsCurrent || !json.Version.Matches(JSONConfig.ConfigFilePath.FullName))
			{
				return ConfigCommit.Changed;
			}

			if (!changes.SaveConfig(access))
			{
				return ConfigCommit.Failed;
			}

			Settings = changes;
			try
			{
				JSONConfig.Write(access, json);
				return ConfigCommit.Saved;
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.EncoderFallbackException)
			{
				return ConfigCommit.MainOnly;
			}
		}
	}
}
