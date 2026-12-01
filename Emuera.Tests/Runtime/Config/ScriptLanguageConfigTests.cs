using MinorShift.Emuera.Runtime.Config;
using Xunit;

namespace Emuera.Tests.Runtime;

public class ScriptLanguageConfigTests
{
	[Theory]
	[InlineData("Japanese", "JAPANESE")]
	[InlineData("KOREAN", "KOREAN")]
	[InlineData("chinese_hans", "CHINESE_HANS")]
	[InlineData("CHINESE_HANT", "CHINESE_HANT")]
	[InlineData("0", "JAPANESE")]
	[InlineData("1", "KOREAN")]
	[InlineData("2", "CHINESE_HANS")]
	[InlineData("3", "CHINESE_HANT")]
	public void TryParse_AcceptsExistingNamesAndNumbers(string value, string expected)
	{
		ConfigItem<UseLanguage> item = NewLanguageItem();

		Assert.True(item.TryParse(value));
		Assert.Equal(expected, item.Value.ToString());
	}

	[Theory]
	[InlineData("-1")]
	[InlineData("9999")]
	[InlineData("UNKNOWN")]
	[InlineData("JAPANESE,KOREAN")]
	public void TryParse_RejectsInvalidValuesAndKeepsThePreviousLanguage(string value)
	{
		ConfigItem<UseLanguage> item = NewLanguageItem();

		Assert.False(item.TryParse(value));
		Assert.Equal(UseLanguage.CHINESE_HANT, item.Value);
	}

	[Fact]
	public void LoadConfig_LocksTheScriptLanguageFromFixedConfig()
	{
		ConfigData config = ConfigData.Instance.Copy();
		ConfigItem<UseLanguage> item = config.GetRequiredConfigItem<UseLanguage>(ConfigCode.useLanguage);
		item.Fixed = false;
		item.Value = UseLanguage.JAPANESE;
		string directory = GameRootScope.NewTempDirectory("script-language-config");
		string path = Path.Combine(directory, "_fixed.config");
		File.WriteAllText(path, $"{item.EngText}:KOREAN");

		Assert.True(config.loadConfig(path, true));
		Assert.True(item.Fixed);
		Assert.False(item.TryParse("JAPANESE"));
		Assert.Equal(UseLanguage.KOREAN, item.Value);
	}

	private static ConfigItem<UseLanguage> NewLanguageItem()
	{
		return new ConfigItem<UseLanguage>(ConfigCode.useLanguage, "Script language", "Script language", UseLanguage.CHINESE_HANT);
	}
}
