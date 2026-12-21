//新設したコンフィグ設定のロード、セーブ、公開を担当する。

using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using System.IO;
using System.Text.Json;


namespace MinorShift.Emuera.Runtime.Config.JSON;

internal static class JSONConfig
{
	public static JSONConfigData Data = null!;

	private const string _configFileName = "setting.json";

	// Resolved on every read: the game directory is only known once SetDirPaths has run.
	internal static GamePath ConfigFilePath => Program.GameRoot.CombineName(_configFileName);

	public static bool Load()
	{
		JSONConfigData? loaded = null;
		if (File.Exists(ConfigFilePath.FullName))
		{
			string json = File.ReadAllText(ConfigFilePath.FullName);
			try
			{
				loaded = JsonSerializer.Deserialize<JSONConfigData>(json);
			}
			catch (JsonException)
			{
				return false;
			}
		}

		// Publish defaults for a missing file or JSON null only once they are on disk.
		if (loaded == null)
		{
			loaded = new JSONConfigData();
			Write(loaded);
		}

		Data = loaded;
		return true;
	}

	public static void Save() => Write(Data);

	private static void Write(JSONConfigData data)
	{
		TempFileWriter.Write(ConfigFilePath.FullName, stream => JsonSerializer.Serialize(stream, data));
	}
}
