//新設したコンフィグ設定のロード、セーブ、公開を担当する。

using MinorShift.Emuera.Runtime.Utils.PathUtils;
using System.IO;
using System.Text.Json;


namespace MinorShift.Emuera.Runtime.Config.JSON;

internal sealed record JsonSnapshot(JSONConfigData Data, ConfigVersion Version);

internal static class JSONConfig
{
	public static JSONConfigData Data = new();

	private const string _configFileName = "setting.json";

	// Resolved on every read: the game directory is only known once SetDirPaths has run.
	internal static GamePath ConfigFilePath => Program.GameRoot.CombineName(_configFileName);

	private static ConfigVersion version;

	public static bool Load()
	{
		using GameLock access = new();
		JsonSnapshot? snapshot = Prepare(access);
		if (snapshot == null)
		{
			return false;
		}

		Publish(snapshot);
		return true;
	}

	internal static JsonSnapshot? Prepare(GameLock access)
	{
		if (!TryRead(out JSONConfigData? loaded, out ConfigVersion disk))
		{
			return null;
		}

		JSONConfigData data = loaded ?? new JSONConfigData();
		if (loaded == null && access.CanWrite)
		{
			disk = WriteFile(access, data, disk);
		}

		return new(data, disk);
	}

	internal static JsonSnapshot Current => new(Data, version);

	internal static void Publish(JsonSnapshot snapshot)
	{
		version = snapshot.Version;
		Data = snapshot.Data;
	}

	internal static bool TryRead(out JSONConfigData? loaded, out ConfigVersion disk)
	{
		loaded = null;
		disk = ConfigVersion.Read(ConfigFilePath.FullName);
		if (!disk.Exists)
		{
			return true;
		}

		try
		{
			using StreamReader reader = new(disk.OpenRead());
			loaded = JsonSerializer.Deserialize<JSONConfigData>(reader.ReadToEnd());
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	public static void Save()
	{
		using GameLock access = new();
		Write(access, Current);
	}

	internal static void Write(GameLock access, JsonSnapshot snapshot)
	{
		ConfigVersion written = WriteFile(access, snapshot.Data, snapshot.Version);
		Publish(new JsonSnapshot(snapshot.Data, written));
	}

	private static ConfigVersion WriteFile(GameLock access, JSONConfigData data, ConfigVersion expected) =>
		expected.Write(access, ConfigFilePath.FullName, JsonSerializer.SerializeToUtf8Bytes(data));
}
