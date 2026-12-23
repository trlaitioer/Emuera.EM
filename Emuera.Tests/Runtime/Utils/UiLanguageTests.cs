using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using System.Globalization;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

public class UiLanguageTests : IDisposable
{
	private readonly string root = GameRootScope.NewTempDirectory("ui-language");

	private void DiscoverPacks() => Lang.LoadLanguageFiles(GamePath.FromRoot(PurePath.From(root)));

	public void Dispose()
	{
		Lang.ApplyLanguage(Lang.DefaultLanguage, CultureInfo.InvariantCulture);
	}

	[Theory]
	[InlineData("ja-JP", "", "言語 (&L)")]
	[InlineData("zh-CN", "", "语言(&L)")]
	[InlineData("en-US", "", "Language(&L)")]
	[InlineData("zh-TW", "", "言語 (&L)")]
	[InlineData("ja-JP", "English", "Language(&L)")]
	[InlineData("en-US", "日本語", "言語 (&L)")]
	public void ApplyLanguage_SelectsTheConfiguredOrSystemLanguage(string culture, string selection, string expected)
	{
		DiscoverPacks();

		Assert.Null(Lang.ApplyLanguage(selection, CultureInfo.GetCultureInfo(culture)));

		Assert.Equal(expected, Lang.UI.MainWindow.Language.Text);
	}

	[Fact]
	public void MigrationCleanup_ListsOnlyOriginalsAfterInstructions()
	{
		DiscoverPacks();
		string active = Path.Combine(root, "sav");
		string original = Path.Combine(root, "global.sav");
		foreach (string culture in new[] { "ja-JP", "zh-CN", "en-US" })
		{
			Assert.Null(Lang.ApplyLanguage("", CultureInfo.GetCultureInfo(culture)));
			string message = Program.FormatSaveMigrationLeftovers(active, [original]);
			string[] sections = message.Split(Environment.NewLine + Environment.NewLine);
			Assert.Equal(2, sections.Length);
			Assert.Contains(active, sections[0]);
			Assert.NotEqual(active, sections[0]);
			Assert.Equal(Lang.MessageBox.SaveMigrationLeftovers.Text + Environment.NewLine + original, sections[1]);
		}
	}

	[Fact]
	public void ApplyLanguage_ReplacesTranslationsAndRestoresTheDefaultFont()
	{
		DiscoverPacks();
		CultureInfo culture = CultureInfo.InvariantCulture;
		Lang.ApplyLanguage(Lang.DefaultLanguage, culture);
		string originalDiagnostic = Lang.Error.AbnormalEncode.Text;
		string originalFont = Lang.MFont;

		Lang.ApplyLanguage("简体中文", culture);
		Assert.Equal("文字编码异常。请确认文字编码（推荐SJIS、UTF-8）", Lang.Error.AbnormalEncode.Text);
		Assert.Equal("微软雅黑", Lang.MFont);

		Lang.ApplyLanguage("English", culture);
		Assert.Equal("Language(&L)", Lang.UI.MainWindow.Language.Text);
		Assert.Equal(originalDiagnostic, Lang.Error.AbnormalEncode.Text);
		Assert.Equal(originalFont, Lang.MFont);

		Lang.ApplyLanguage("简体中文", culture);
		Lang.ApplyLanguage(Lang.DefaultLanguage, culture);
		Assert.Equal(originalDiagnostic, Lang.Error.AbnormalEncode.Text);
		Assert.Equal(originalFont, Lang.MFont);
	}

	[Fact]
	public void ApplyLanguage_UpdatesDefaultMacroGroupNames()
	{
		DiscoverPacks();
		CultureInfo culture = CultureInfo.InvariantCulture;
		Assert.Null(Lang.ApplyLanguage("English", culture));
		Assert.Equal("Set to macro group 0", KeyMacro.GetGroupName(0));

		Assert.Null(Lang.ApplyLanguage("简体中文", culture));
		Assert.Equal("设置为按键宏组0", KeyMacro.GetGroupName(0));
	}

	[Fact]
	public void ApplyLanguage_ReportsUnavailablePacksAndFallsBackToJapanese()
	{
		string directory = Directory.CreateDirectory(Path.Combine(root, "lang")).FullName;
		string pack = Path.Combine(directory, "emuera.custom.xml");
		File.WriteAllText(pack, """
			<lang>
			  <name>Custom</name>
			  <culture>ZH-cn</culture>
			  <tr id="UI.MainWindow.Language">Custom language</tr>
			</lang>
			""");
		DiscoverPacks();
		CultureInfo culture = CultureInfo.GetCultureInfo("zh-CN");
		Assert.Null(Lang.ApplyLanguage(string.Empty, culture));
		Assert.Equal("Custom language", Lang.UI.MainWindow.Language.Text);

		File.WriteAllText(pack, "<lang>");
		Assert.Equal("Custom", Lang.ApplyLanguage("Custom", culture));
		Assert.Equal("言語 (&L)", Lang.UI.MainWindow.Language.Text);

		Assert.Equal("Missing", Lang.ApplyLanguage("Missing", culture));
		Assert.Equal("言語 (&L)", Lang.UI.MainWindow.Language.Text);
	}

	[Theory]
	[InlineData("English", "ja-JP", "Language(&L)", "JAPANESE")]
	[InlineData("", "zh-CN", "语言(&L)", "CHINESE_HANT")]
	[InlineData("简体中文", "en-US", "语言(&L)", "CHINESE_HANT")]
	public void SavedLanguage_TakesPrecedenceOverTheGameDefaultAndLoadsOnRestart(string selection, string culture, string expected, string scriptLanguage)
	{
		Program.SetDirPaths(root);
		ConfigData saved = ConfigData.Instance.Copy();
		ConfigItem<string> item = saved.GetRequiredConfigItem<string>(ConfigCode.EmueraLang);
		item.Fixed = false;
		item.Value = selection;
		ConfigItem<UseLanguage> scriptItem = saved.GetRequiredConfigItem<UseLanguage>(ConfigCode.useLanguage);
		scriptItem.Fixed = false;
		scriptItem.Value = Enum.Parse<UseLanguage>(scriptLanguage);
		Assert.True(saved.SaveConfig());
		string userConfig = Path.Combine(root, "emuera.config");
		byte[] savedContents = File.ReadAllBytes(userConfig);

		ConfigData reloaded = ConfigData.Instance.Copy();
		reloaded.GetRequiredConfigItem<string>(ConfigCode.EmueraLang).Fixed = false;
		reloaded.GetRequiredConfigItem<UseLanguage>(ConfigCode.useLanguage).Fixed = false;
		string defaults = Path.Combine(root, "_default.config");
		File.WriteAllText(defaults, "EMuera interface language:日本語");
		Assert.True(reloaded.loadConfig(defaults, false));
		Assert.Equal(Lang.DefaultLanguage, reloaded.GetConfigValue<string>(ConfigCode.EmueraLang));
		Assert.True(reloaded.loadConfig(userConfig, false));

		DiscoverPacks();
		Assert.Null(Lang.ApplyLanguage(reloaded.GetConfigValue<string>(ConfigCode.EmueraLang), CultureInfo.GetCultureInfo(culture)));
		Assert.Equal(selection, reloaded.GetConfigValue<string>(ConfigCode.EmueraLang));
		Assert.Equal(expected, Lang.UI.MainWindow.Language.Text);
		Assert.Equal(scriptLanguage, reloaded.GetConfigValue<UseLanguage>(ConfigCode.useLanguage).ToString());
		Assert.Equal(savedContents, File.ReadAllBytes(userConfig));
	}

	[Fact]
	public void FixedConfig_CanLockTheLanguageToFollowSystem()
	{
		ConfigData config = ConfigData.Instance.Copy();
		ConfigItem<string> item = config.GetRequiredConfigItem<string>(ConfigCode.EmueraLang);
		item.Fixed = false;
		item.Value = "English";
		string path = Path.Combine(root, "_fixed.config");
		File.WriteAllText(path, "EMuera interface language:");

		Assert.True(config.loadConfig(path, true));
		Assert.Equal(string.Empty, item.Value);
		Assert.True(item.Fixed);
		Assert.False(Config.SetLanguageSetting(config, Lang.DefaultLanguage));
		Assert.Equal(string.Empty, item.Value);
	}
}
