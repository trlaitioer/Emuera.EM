using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Emuera.Tests.Runtime;

/// <summary>三个配置入口在写入或替换失败时保留旧文件，解锁后能再次保存。</summary>
public class ConfigSaveTests : IDisposable
{
	private readonly ConfigData config = ConfigData.Instance.Copy();
	private readonly JSONConfigData originalJson;
	private readonly string root = GameRootScope.UseTempRoot("config-save");

	public ConfigSaveTests()
	{
		TestBootstrap.Initialize();
		originalJson = JSONConfig.Data;
		JSONConfig.Data = new JSONConfigData();
		Directory.CreateDirectory(Program.DebugRoot.FullName);
	}

	public void Dispose() => JSONConfig.Data = originalJson;

	[Fact]
	public void SaveConfig_InvalidUtf16AfterBufferFlush_PreservesOriginal()
	{
		string path = Path.Combine(root, "emuera.config");
		Assert.True(config.SaveConfig());
		byte[] before = File.ReadAllBytes(path);
		ConfigItem<string> editor = config.GetRequiredConfigItem<string>(ConfigCode.TextEditor);
		editor.Fixed = false;
		editor.Value = new string('a', 4096) + "\uD800";

		Assert.False(config.SaveConfig());
		Assert.Equal(before, File.ReadAllBytes(path));
		Assert.False(File.Exists(path + ".tmp"));
	}

	[Fact]
	public void SetLanguageSetting_FailedSave_RestoresSelectionAndReportsOnlyTheFailure()
	{
		ConfigItem<string> language = config.GetRequiredConfigItem<string>(ConfigCode.EmueraLang);
		language.Fixed = false;
		language.Value = "English";
		Assert.True(config.SaveConfig());
		using FileStream handle = File.OpenRead(Path.Combine(root, "emuera.config"));
		int failures = 0;
		Assert.False(Config.SetLanguageSetting(config, "English", () => failures++));
		Assert.Equal(0, failures);
		Assert.False(Config.SetLanguageSetting(config, "日本語", () => failures++));
		Assert.Equal(1, failures);
		Assert.Equal("English", language.Value);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadJson_DefaultWriteFails_DoesNotPublishOrTruncate(bool existingNull)
	{
		string path = Path.Combine(root, "setting.json");
		if (existingNull)
		{
			File.WriteAllText(path, "null");
		}

		JSONConfigData previous = JSONConfig.Data;
		previous.UseNewRandom = true;
		using (FileStream handle = new(path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
		{
			Assert.Throws<IOException>(() => JSONConfig.Load());
		}

		Assert.Same(previous, JSONConfig.Data);
		Assert.Equal(existingNull ? "null" : null, File.Exists(path) ? File.ReadAllText(path) : null);
		Assert.True(JSONConfig.Load());
		Assert.False(JSONConfig.Data.UseNewRandom);
		Assert.Equal(JsonSerializer.SerializeToUtf8Bytes(new JSONConfigData()), File.ReadAllBytes(path));
	}

	[Theory]
	[InlineData("emuera.config", false)]
	[InlineData("debug/debug.config", false)]
	[InlineData("setting.json", false)]
	[InlineData("emuera.config", true)]
	[InlineData("debug/debug.config", true)]
	[InlineData("setting.json", true)]
	public void Save_LockedTargetOrTemporaryFile_PreservesBytesAndAllowsRetry(string file, bool lockTemporary)
	{
		string path = Path.Combine(root, file);
		Save(file, expectFailure: false);
		byte[] before = File.ReadAllBytes(path);
		Assert.NotEmpty(before);

		ConfigItem<int> width = config.GetRequiredConfigItem<int>(ConfigCode.WindowX);
		ConfigItem<int> debugWidth = config.GetRequiredDebugItem<int>(ConfigCode.DebugWindowWidth);
		width.Fixed = debugWidth.Fixed = false;
		width.Value++;
		debugWidth.Value++;
		JSONConfig.Data.UseNewRandom = true;

		// 允许截断但锁住写入范围，同时禁止替换。直接覆盖会先把已有文件截成零字节。
		string locked = lockTemporary ? path + ".tmp" : path;
		using (FileStream handle = new(locked, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite))
		{
			handle.Lock(0, 65536);
			Save(file, expectFailure: true);
		}

		Assert.Equal(before, File.ReadAllBytes(path));
		Save(file, expectFailure: false);
		byte[] after = File.ReadAllBytes(path);
		Assert.NotEqual(before, after);
		Assert.False(File.Exists(path + ".tmp"));
		if (file == "setting.json")
		{
			Assert.Equal(JsonSerializer.SerializeToUtf8Bytes(JSONConfig.Data), after);
			JSONConfig.Data = new JSONConfigData();
			Assert.True(JSONConfig.Load());
			Assert.True(JSONConfig.Data.UseNewRandom);
		}
		else
		{
			Assert.True(after.AsSpan().StartsWith(Encoding.UTF8.Preamble));
			Assert.Contains((file == "emuera.config" ? width : debugWidth).ToString() + Environment.NewLine, File.ReadAllText(path));
			if (file == "emuera.config")
			{
				int saved = width.Value;
				width.Value = 0;
				Assert.True(config.loadConfig(path, false));
				Assert.Equal(saved, width.Value);
			}
		}
	}

	private void Save(string file, bool expectFailure)
	{
		switch (file)
		{
			case "emuera.config":
				Assert.Equal(!expectFailure, config.SaveConfig());
				break;
			case "debug/debug.config":
				Assert.Equal(!expectFailure, config.SaveDebugConfig());
				break;
			case "setting.json" when expectFailure:
				Exception? error = Record.Exception(JSONConfig.Save);
				Assert.True(error is IOException or UnauthorizedAccessException, error?.ToString());
				break;
			case "setting.json":
				JSONConfig.Save();
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(file));
		}
	}
}
