using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using MinorShift.Emuera.Sub;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.IO;
using System.Linq;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera.Runtime.Config;

/// <summary>
/// プログラム全体で使用される値でWindow作成前に設定して以後変更されないもの
/// (という予定だったが今は違う)
/// 1756 Config → ConfigDataへ改名
/// </summary>
internal sealed class ConfigData
{
	#region eee_カレントディレクトリー

	// Resolved on every read: the game directory is only known once SetDirPaths has run.
	internal static GamePath ConfigPath => Program.GameRoot.CombineName("emuera.config");

	#endregion

	internal static GamePath ConfigDebugPath => Program.DebugRoot.CombineName("debug.config");

	public static ConfigData Instance { get; } = new();

	#region EM_私家版_Emuera多言語化改造

	#region EE_configArrayの拡張

	private readonly List<AConfigItem> configArray = [];

	#endregion

	private readonly List<AConfigItem> replaceArray = [];
	private readonly List<AConfigItem> debugArray = [];

	#endregion

	private ConfigData()
	{
		configArray.Add(new ConfigItem<bool>(ConfigCode.IgnoreCase, "大文字小文字の違いを無視する", "Ignore case", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseRenameFile, "_Rename.csvを利用する", "Use _Rename.csv file", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseReplaceFile, "_Replace.csvを利用する", "Use _Replace.csv file", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseMouse, "マウスを使用する", "Use mouse", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseMenu, "メニューを使用する", "Show menu", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseDebugCommand, "デバッグコマンドを使用する", "Allow debug commands", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.AllowMultipleInstances, "多重起動を許可する", "Allow multiple instances", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.AutoSave, "オートセーブを行なう", "Make autosaves", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseKeyMacro, "キーボードマクロを使用する", "Use keyboard macros", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SizableWindow, "ウィンドウの高さを可変にする", "Changeable window height", true));
		configArray.Add(new ConfigItem<TextDrawingMode>(ConfigCode.TextDrawingMode, "描画インターフェース", "Drawing interface", TextDrawingMode.TEXTRENDERER));

		configArray.Add(new ConfigItem<int>(ConfigCode.WindowX, "ウィンドウ幅", "Window width", 760));
		configArray.Add(new ConfigItem<int>(ConfigCode.WindowY, "ウィンドウ高さ", "Window height", 480));
		configArray.Add(new ConfigItem<int>(ConfigCode.WindowPosX, "ウィンドウ位置X", "Window X position", 0));
		configArray.Add(new ConfigItem<int>(ConfigCode.WindowPosY, "ウィンドウ位置Y", "Window Y position", 0));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SetWindowPos, "起動時のウィンドウ位置を指定する", "Fixed window starting position", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.WindowMaximixed, "起動時にウィンドウを最大化する", "Maximize window on startup", false));
		configArray.Add(new ConfigItem<int>(ConfigCode.MaxLog, "履歴ログの行数", "Max history log lines", 5000));
		configArray.Add(new ConfigItem<int>(ConfigCode.PrintCPerLine, "PRINTCを並べる数", "Items per line for PRINTC", 3));
		configArray.Add(new ConfigItem<int>(ConfigCode.PrintCLength, "PRINTCの文字数", "Number of Item characters for PRINTC", 25));
		configArray.Add(new ConfigItem<string>(ConfigCode.FontName, "フォント名", "Font name", "ＭＳ ゴシック"));
		configArray.Add(new ConfigItem<int>(ConfigCode.FontSize, "フォントサイズ", "Font size", 18));
		configArray.Add(new ConfigItem<int>(ConfigCode.LineHeight, "一行の高さ", "Line height", 19));
		configArray.Add(new ConfigItem<Color>(ConfigCode.ForeColor, "文字色", "Text color", Color.FromArgb(192, 192, 192))); //LIGHTGRAY
		configArray.Add(new ConfigItem<Color>(ConfigCode.BackColor, "背景色", "Background color", Color.FromArgb(0, 0, 0))); //BLACK
		configArray.Add(new ConfigItem<Color>(ConfigCode.FocusColor, "選択中文字色", "Highlight color", Color.FromArgb(255, 255, 0))); //YELLOW
		configArray.Add(new ConfigItem<Color>(ConfigCode.LogColor, "履歴文字色", "History log color",
			Color.FromArgb(192, 192, 192))); //LIGHTGRAY//Color.FromArgb(128, 128, 128));//GRAY
		configArray.Add(new ConfigItem<int>(ConfigCode.FPS, "フレーム毎秒", "FPS", 5));
		configArray.Add(new ConfigItem<int>(ConfigCode.SkipFrame, "最大スキップフレーム数", "Skip frames", 3));
		configArray.Add(new ConfigItem<int>(ConfigCode.ScrollHeight, "スクロール行数", "Lines per scroll", 1));
		configArray.Add(new ConfigItem<int>(ConfigCode.InfiniteLoopAlertTime, "無限ループ警告までのミリ秒数", "Milliseconds for infinite loop warning", 5000));
		configArray.Add(new ConfigItem<int>(ConfigCode.DisplayWarningLevel, "表示する最低警告レベル", "Minimum warning level", 1));
		configArray.Add(new ConfigItem<bool>(ConfigCode.DisplayReport, "ロード時にレポートを表示する", "Display loading report", false));
		configArray.Add(new ConfigItem<ReduceArgumentOnLoadFlag>(ConfigCode.ReduceArgumentOnLoad, "ロード時に引数を解析する", "Reduce argument on load",
			ReduceArgumentOnLoadFlag.NO));

		configArray.Add(new ConfigItem<bool>(ConfigCode.IgnoreUncalledFunction, "呼び出されなかった関数を無視する", "Ignore uncalled functions", true));
		configArray.Add(new ConfigItem<DisplayWarningFlag>(ConfigCode.FunctionNotFoundWarning, "関数が見つからない警告の扱い", "Function is not found warning",
			DisplayWarningFlag.IGNORE));
		configArray.Add(new ConfigItem<DisplayWarningFlag>(ConfigCode.FunctionNotCalledWarning, "関数が呼び出されなかった警告の扱い", "Function not called warning",
			DisplayWarningFlag.IGNORE));


		configArray.Add(
			new ConfigItem<bool>(ConfigCode.ChangeMasterNameIfDebug, "デバッグコマンドを使用した時にMASTERの名前を変更する", "Change MASTER mame in debug", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.ButtonWrap, "ボタンの途中で行を折りかえさない", "Button wrapping", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SearchSubdirectory, "サブディレクトリを検索する", "Search subfolders", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SortWithFilename, "読み込み順をファイル名順にソートする", "Sort filenames", false));
		configArray.Add(new ConfigItem<long>(ConfigCode.LastKey, "最終更新コード", "Latest identify code", 0));
		configArray.Add(new ConfigItem<int>(ConfigCode.SaveDataNos, "表示するセーブデータ数", "Save data count per page", 20));
		configArray.Add(new ConfigItem<bool>(ConfigCode.WarnBackCompatibility, "eramaker互換性に関する警告を表示する", "Eramaker compatibility warning", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.AllowFunctionOverloading, "システム関数の上書きを許可する", "Allow overriding system functions", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.WarnFunctionOverloading, "システム関数が上書きされたとき警告を表示する", "System function override warning", true));
		configArray.Add(new ConfigItem<string>(ConfigCode.TextEditor, "関連づけるテキストエディタ", "Text editor", "notepad"));
		configArray.Add(new ConfigItem<TextEditorType>(ConfigCode.EditorType, "テキストエディタコマンドライン指定", "Text editor command line setting",
			TextEditorType.USER_SETTING));
		configArray.Add(new ConfigItem<string>(ConfigCode.EditorArgument, "エディタに渡す行指定引数", "Text editor command line arguments", ""));
		configArray.Add(new ConfigItem<bool>(ConfigCode.WarnNormalFunctionOverloading, "同名の非イベント関数が複数定義されたとき警告する", "Duplicated functions warning",
			false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiErrorLine, "解釈不可能な行があっても実行する", "Execute error lines", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiCALLNAME, "CALLNAMEが空文字列の時にNAMEを代入する", "Use NAME if CALLNAME is empty", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.UseSaveFolder, "セーブデータをsavフォルダ内に作成する", "Use sav folder", false));
		configArray.Add(new ConfigItem<SaveMigrationState>(ConfigCode.SaveMigration, "セーブデータ移行状態", "Save migration", SaveMigrationState.None));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiRAND, "擬似変数RANDの仕様をeramakerに合わせる", "Imitate behavior for RAND", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiDRAWLINE, "DRAWLINEを常に新しい行で行う", "Always start DRAWLINE in a new line", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiFunctionNoignoreCase, "関数・属性については大文字小文字を無視しない",
			"Do not ignore case for functions and attributes", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SystemAllowFullSpace, "全角スペースをホワイトスペースに含める", "Whitespace includes full-width space", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiLinefeedAs1739, "ver1739以前の非ボタン折り返しを再現する",
			"Reproduce wrapping behavior like in pre ver1739", false));
		configArray.Add(new ConfigItem<UseLanguage>(ConfigCode.useLanguage, "内部で使用する東アジア言語", "Default ANSI encoding", UseLanguage.JAPANESE));
		configArray.Add(new ConfigItem<bool>(ConfigCode.AllowLongInputByMouse, "ONEINPUT系命令でマウスによる2文字以上の入力を許可する",
			"Allow long input by mouse for ONEINPUT", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiCallEvent, "イベント関数のCALLを許可する", "Allow CALL on event functions", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiSPChara, "SPキャラを使用する", "Allow SP characters", false));

		configArray.Add(new ConfigItem<bool>(ConfigCode.SystemSaveInBinary, "セーブデータをバイナリ形式で保存する", "Use the binary format for saving data", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiFuncArgOptional, "ユーザー関数の全ての引数の省略を許可する", "Allow arguments omission for user functions",
			false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CompatiFuncArgAutoConvert, "ユーザー関数の引数に自動的にTOSTRを補完する",
			"Auto TOSTR conversion for user function arguments", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SystemIgnoreTripleSymbol, "FORM中の三連記号を展開しない", "Do not process triple symbols inside FORM",
			false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.TimesNotRigorousCalculation, "TIMESの計算をeramakerにあわせる", "Imitate behavior for TIMES", false));

		configArray.Add(new ConfigItem<bool>(ConfigCode.SystemNoTarget, "キャラクタ変数の引数を補完しない", "Do not auto-complete arguments for character variables",
			false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.SystemIgnoreStringSet, "文字列変数の代入に文字列式を強制する",
			"String variable assignment on valid with string expression", false));

		#region EE_UPDATECHECK

		configArray.Add(new ConfigItem<bool>(ConfigCode.ForbidUpdateCheck, "UPDATECHECKを許可しない", "Disallow UPDATECHECK", false));

		#endregion

		#region EE_ERDConfig

		configArray.Add(new ConfigItem<bool>(ConfigCode.UseERD, "ERD機能を利用する", "Use ERD", true));

		#endregion

		#region EE_ERDNAME

		configArray.Add(new ConfigItem<bool>(ConfigCode.VarsizeDimConfig, "VARSIZEの次元指定をERD機能に合わせる", "Imitate ERD to VARSIZE dimension specification",
			false));

		#endregion

		#region EE_重複定義の確認

		configArray.Add(new ConfigItem<bool>(ConfigCode.CheckDuplicateIdentifier, "ERDで定義した識別子とローカル変数の重複を確認する",
			"Check duplicate ERD identifier and private variablea", false));

		#endregion

		#region EE_行連結の改行コード置換

		configArray.Add(new ConfigItem<string>(ConfigCode.ReplaceContinuationBR, "行連結の改行コードの置換文字列",
			"String of replacing new line code inside continuation", "\" \""));

		#endregion

		#region EE_CALLSHARP注意

		configArray.Add(new ConfigItem<bool>(ConfigCode.PluginAvailableWarn, "外部プラグインが有効時に警告を表示する", "If available pllugins, Show warning", true));

		#endregion

		#region EM_私家版_LoadText＆SaveText機能拡張

		configArray.Add(new ConfigItem<List<string>>(ConfigCode.ValidExtension, "LOADTEXTとSAVETEXTで使える拡張子",
			"Valid extensions for LOADTEXT and SAVETEXT", ["txt"]));

		#endregion

		#region EM_私家版_セーブ圧縮

		configArray.Add(new ConfigItem<bool>(ConfigCode.ZipSaveData, "セーブデータを圧縮して保存する", "Compress save data", false));

		#endregion

		#region EM_私家版_Emuera多言語化改造

		configArray.Add(new ConfigItem<bool>(ConfigCode.EnglishConfigOutput, "CONFIGファイルの内容を英語で保存する", "Output English items in the config file",
			false));
		configArray.Add(new ConfigItem<string>(ConfigCode.EmueraLang, "Emueraの表示言語", "Emuera interface language", string.Empty));

		#endregion

		#region EM_私家版_Icon指定機能

		configArray.Add(new ConfigItem<string>(ConfigCode.EmueraIcon, "Emueraのアイコンのパス", "Path to a custom window icon", string.Empty));

		#endregion

		#region EE_AnchorのCB機能移植

		configArray.Add(new ConfigItem<bool>(ConfigCode.CBUseClipboard, "表示したテキストをクリップボードにコピーする", "Clipboard- Copy text to Clipboard during Game",
			false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBIgnoreTags, "テキスト中の<>タグを無視する", "Clipboard- ignore <> tags in text", false));
		configArray.Add(new ConfigItem<string>(ConfigCode.CBReplaceTags, "<>を次の文で置き換える", "Clipboard- Replace <> with this", "."));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBNewLinesOnly, "新しい行のみコピーする", "Clipboard- Show new lines only", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBClearBuffer, "画面のリフレッシュ時にクリップボードとバッファを消去する",
			"Clipboard- Clear Buffer when game clears screen", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBTriggerLeftClick, "左クリックをトリガーにする", "Clipboard- LeftClick Trigger", true));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBTriggerMiddleClick, "ホイールクリックをトリガーにする", "Clipboard- MiddleClick Trigger", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBTriggerDoubleLeftClick, "ダブルクリックをトリガーにする", "Clipboard- Double Left Click Trigger", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBTriggerAnyKeyWait, "WAITをトリガーにする", "Clipboard- AnyKey Wait Trigger ", false));
		configArray.Add(new ConfigItem<bool>(ConfigCode.CBTriggerInputWait, "INPUTをトリガーにする", "Clipboard- Wait for Input Trigger", true));
		configArray.Add(new ConfigItem<int>(ConfigCode.CBMaxCB, "クリップボードに貼り付ける行数", "Clipboard- Length of Clipboard", 25));
		configArray.Add(new ConfigItem<int>(ConfigCode.CBBufferSize, "総バッファサイズ", "Clipboard- Buffer Size", 300));
		configArray.Add(new ConfigItem<int>(ConfigCode.CBScrollCount, "スクロールの行数", "Clipboard- Scrolled Lines per Key", 5));
		configArray.Add(new ConfigItem<int>(ConfigCode.CBMinTimer, "クリップボードの更新間隔(ミリ秒)", "Clipboard- min time between pastes", 800));

		#endregion

		#region EmuEra-Rikaichan related settings

		configArray.Add(new ConfigItem<bool>(ConfigCode.RikaiEnabled, "Rikaichanを使用する", "Rikai- Enabled", false));
		configArray.Add(new ConfigItem<string>(ConfigCode.RikaiFilename, "Rikaichanのファイルパス", "Rikai- Dictionary Filename",
			"Emuera-Rikai-edict.txt-eucjp"));
		configArray.Add(new ConfigItem<Color>(ConfigCode.RikaiColorBack, "ポップアップの背景色", "Rikai- Back Color",
			Color.FromArgb(0, 0, 0x8B))); ////Color.DarkBlue
		configArray.Add(new ConfigItem<Color>(ConfigCode.RikaiColorText, "ポップアップの文字色", "Rikai- Text Color",
			Color.FromArgb(0xFF, 0xFF, 0xFF))); ////Color.White
		configArray.Add(new ConfigItem<bool>(ConfigCode.RikaiUseSeparateBoxes, "翻訳中の語句を強調表示する", "Rikai- Use Separate Boxes", true));

		#endregion

		configArray.Add(new ConfigItem<bool>(ConfigCode.Ctrl_Z_Enabled, "Ctrl-Zで元に戻す機能を有効にする", "Enable undo with ctrl-z", false));

		debugArray.Add(new ConfigItem<bool>(ConfigCode.DebugShowWindow, "起動時にデバッグウインドウを表示する", "Show debug window on startup", true));
		debugArray.Add(new ConfigItem<bool>(ConfigCode.DebugWindowTopMost, "デバッグウインドウを最前面に表示する", "Debug window always on top", true));
		debugArray.Add(new ConfigItem<int>(ConfigCode.DebugWindowWidth, "デバッグウィンドウ幅", "Debug window width", 400));
		debugArray.Add(new ConfigItem<int>(ConfigCode.DebugWindowHeight, "デバッグウィンドウ高さ", "Debug window height", 300));
		debugArray.Add(new ConfigItem<bool>(ConfigCode.DebugSetWindowPos, "デバッグウィンドウ位置を指定する", "Fixed debug window starting position", false));
		debugArray.Add(new ConfigItem<int>(ConfigCode.DebugWindowPosX, "デバッグウィンドウ位置X", "Debug window X position", 0));
		debugArray.Add(new ConfigItem<int>(ConfigCode.DebugWindowPosY, "デバッグウィンドウ位置Y", "Debug window Y position", 0));

		replaceArray.Add(new ConfigItem<string>(ConfigCode.MoneyLabel, "お金の単位", "Currency symbol", "$"));
		replaceArray.Add(new ConfigItem<bool>(ConfigCode.MoneyFirst, "単位の位置", "Currency symbol position", true));
		replaceArray.Add(new ConfigItem<string>(ConfigCode.LoadLabel, "起動時簡略表示", "Loading message", "Now Loading..."));
		replaceArray.Add(new ConfigItem<int>(ConfigCode.MaxShopItem, "販売アイテム数", "Max shop item storage", 100));
		replaceArray.Add(new ConfigItem<string>(ConfigCode.DrawLineString, "DRAWLINE文字", "DRAWLINE character", "-"));
		replaceArray.Add(new ConfigItem<char>(ConfigCode.BarChar1, "BAR文字1", "BAR character 1", '*'));
		replaceArray.Add(new ConfigItem<char>(ConfigCode.BarChar2, "BAR文字2", "BAR character 2", '.'));
		replaceArray.Add(new ConfigItem<string>(ConfigCode.TitleMenuString0, "システムメニュー0", "System menu 0", "最初からはじめる"));
		replaceArray.Add(new ConfigItem<string>(ConfigCode.TitleMenuString1, "システムメニュー1", "System menu 1", "ロードしてはじめる"));
		replaceArray.Add(new ConfigItem<int>(ConfigCode.ComAbleDefault, "COM_ABLE初期値", "Default COM_ABLE", 1));
		replaceArray.Add(new ConfigItem<List<long>>(ConfigCode.StainDefault, "汚れの初期値", "Default Stain",
			[0, 0, 2, 1, 8]));
		replaceArray.Add(new ConfigItem<string>(ConfigCode.TimeupLabel, "時間切れ表示", "Time up message", "時間切れ"));
		replaceArray.Add(new ConfigItem<List<long>>(ConfigCode.ExpLvDef, "EXPLVの初期値", "Default EXPLV",
			[0, 1, 4, 20, 50, 200]));
		replaceArray.Add(new ConfigItem<List<long>>(ConfigCode.PalamLvDef, "PALAMLVの初期値", "Default PALAMLV",
			[0, 100, 500, 3000, 10000, 30000, 60000, 100000, 150000, 250000]));
		replaceArray.Add(new ConfigItem<long>(ConfigCode.pbandDef, "PBANDの初期値", "Default PBAND", 4));
		replaceArray.Add(new ConfigItem<long>(ConfigCode.RelationDef, "RELATIONの初期値", "Default RELATION", 0));
	}

	public ConfigData Copy()
	{
		#region EM_私家版_Emuera多言語化改造

		ConfigData config = new();
		CopySettingsTo(config);
		CopyDebugTo(config);

		//for (int i = 0; i < replaceArray.Length; i++)
		for (int i = 0; i < replaceArray.Count; i++)
		{
			if (replaceArray[i] != null && config.replaceArray[i] != null)
			{
				replaceArray[i].CopyTo(config.replaceArray[i]);
			}
		}

		return config;

		#endregion
	}

	public Dictionary<ConfigCode, string> GetConfigNameDic()
	{
		Dictionary<ConfigCode, string> ret = [];

		#region EM_私家版_Emuera多言語化改造

		foreach (AConfigItem item in configArray)
		{
			if (item != null)
			// ret.Add(item.Code, item.Text);
			{
				ret.Add(item.Code, $"{item.Text}/{item.EngText}");
			}
		}

		#endregion

		return ret;
	}

	public T GetConfigValue<T>(ConfigCode code)
	{
		AConfigItem item = GetRequiredItem(code);
		//if ((item != null) && (item is ConfigItem<T>))
		return ((ConfigItem<T>)item).Value;
		//throw new ExeEE("GetConfigValueのCodeまたは型が不適切");
	}

	#region getitem

	public AConfigItem? GetItem(ConfigCode code)
	{
		return GetConfigItem(code) ?? GetReplaceItem(code) ?? GetDebugItem(code);
	}

	public AConfigItem? GetItem(string key)
	{
		return GetConfigItem(key) ?? GetReplaceItem(key) ?? GetDebugItem(key);
	}

	public AConfigItem? GetConfigItem(ConfigCode code)
	{
		return FindByCode(configArray, code);
	}

	public AConfigItem? GetConfigItem(string key)
	{
		return FindByKey(configArray, key);
	}

	public AConfigItem? GetReplaceItem(ConfigCode code)
	{
		return FindByCode(replaceArray, code);
	}

	public AConfigItem? GetReplaceItem(string key)
	{
		return FindByKey(replaceArray, key);
	}

	public AConfigItem? GetDebugItem(ConfigCode code)
	{
		return FindByCode(debugArray, code);
	}

	public AConfigItem? GetDebugItem(string key)
	{
		return FindByKey(debugArray, key);
	}

	private static AConfigItem? FindByCode(IEnumerable<AConfigItem> items, ConfigCode code)
	{
		return items.FirstOrDefault(item => item != null && item.Code == code);
	}

	// All three arrays share one key space; the spelling of a line says nothing about which file it came
	// from (see AConfigItem.WrittenKey/Matches in Emuera/Runtime/Config/ConfigItem.cs).
	private static AConfigItem? FindByKey(IEnumerable<AConfigItem> items, string key)
	{
		#region EM_私家版_Emuera多言語化改造

		return items.FirstOrDefault(item => item != null && item.Matches(key));

		#endregion
	}

	// Accessors for call sites whose lookup is known to hit: each of them passes a ConfigCode that the constructor
	// registered in configArray/replaceArray/debugArray, so the Get*Item lookup cannot miss there. A miss still uses
	// the null exactly as before, so "Required" asserts the result rather than introducing a new exception.
	internal AConfigItem GetRequiredItem(ConfigCode code)
	{
		return GetItem(code)!;
	}

	internal AConfigItem GetRequiredConfigItem(ConfigCode code)
	{
		return GetConfigItem(code)!;
	}

	internal ConfigItem<T> GetRequiredConfigItem<T>(ConfigCode code)
	{
		return (ConfigItem<T>)GetConfigItem(code)!;
	}

	internal AConfigItem GetRequiredDebugItem(ConfigCode code)
	{
		return GetDebugItem(code)!;
	}

	internal ConfigItem<T> GetRequiredDebugItem<T>(ConfigCode code)
	{
		return (ConfigItem<T>)GetDebugItem(code)!;
	}

	/// <summary>
	/// Resolves a config name to its value in the form ERB sees it. The two failures - an unknown name and a
	/// name whose value cannot be read this way - are reported through <paramref name="errMes"/>, so a caller
	/// that has nothing to do with the reason uses <see cref="GetConfigValueInERB"/> instead.
	/// </summary>
	public static bool TryGetConfigValueInERB(string text, [NotNullWhen(true)] out SingleTerm? value, [NotNullWhen(false)] out string? errMes)
	{
		errMes = null;
		AConfigItem? item = Instance.GetItem(text);
		if (item == null)
		{
			value = null;
			errMes = string.Format(TrError.InvalidConfigName.Text, text);
			return false;
		}

		SingleTerm term;
		switch (item.Code)
		{
			//<bool>
			case ConfigCode.AutoSave: //"オートセーブを行なう"
			case ConfigCode.MoneyFirst: //"単位の位置"
				term = item.GetValue<bool>() ? new SingleLongTerm(1) : new SingleLongTerm(0);
				break;
			//<int>
			case ConfigCode.WindowX: // "ウィンドウ幅"
			case ConfigCode.PrintCPerLine: // "PRINTCを並べる数"
			case ConfigCode.PrintCLength: // "PRINTCの文字数"
			case ConfigCode.FontSize: // "フォントサイズ"
			case ConfigCode.LineHeight: // "一行の高さ"
			case ConfigCode.SaveDataNos: // "表示するセーブデータ数"
			case ConfigCode.MaxShopItem: // "販売アイテム数"
			case ConfigCode.ComAbleDefault: // "COM_ABLE初期値"
				term = new SingleLongTerm(item.GetValue<int>());
				break;
			//<Color>
			case ConfigCode.ForeColor: //"文字色"
			case ConfigCode.BackColor: //"背景色"
			case ConfigCode.FocusColor: //"選択中文字色"
			case ConfigCode.LogColor: //"履歴文字色"
			{
				Color color = item.GetValue<Color>();
				term = new SingleLongTerm((color.R << 16) | (color.G << 8) | color.B);
			}
			break;

			//<Int64>
			case ConfigCode.pbandDef: // "PBANDの初期値"
			case ConfigCode.RelationDef: // "RELATIONの初期値"
				term = new SingleLongTerm(item.GetValue<long>());
				break;

			//<string>
			case ConfigCode.FontName: // "フォント名"
			case ConfigCode.MoneyLabel: // "お金の単位"
			case ConfigCode.LoadLabel: // "起動時簡略表示"
			case ConfigCode.DrawLineString: // "DRAWLINE文字"
			case ConfigCode.TitleMenuString0: // "システムメニュー0"
			case ConfigCode.TitleMenuString1: // "システムメニュー1"
			case ConfigCode.TimeupLabel: // "時間切れ表示"
				term = new SingleStrTerm(item.GetValue<string>());
				break;

			//<char>
			case ConfigCode.BarChar1: // "BAR文字1"
			case ConfigCode.BarChar2: // "BAR文字2"
				term = new SingleStrTerm(item.GetValue<char>().ToString());
				break;
			//<TextDrawingMode>
			case ConfigCode.TextDrawingMode: // "描画インターフェース"
				term = new SingleStrTerm(item.GetValue<TextDrawingMode>().ToString());
				break;
			default:
			{
				if (!Enum.IsDefined(item.Code))
				{
					value = null;
					errMes = string.Format(TrError.NotAllowGetConfigValue.Text, text);
					return false;
				}

				string val = item.ValueToString();
				switch (val)
				{
					case "YES":
						term = new SingleLongTerm(1);
						break;
					case "NO":
						term = new SingleLongTerm(0);
						break;
					default:
						if (long.TryParse(val, out long i))
						{
							term = new SingleLongTerm(i);
						}
						else
						{
							term = new SingleStrTerm(val);
						}

						break;
				}

				break;
				/** try-catchで解決しようとした名残
				try
				{
					term = item.GetValue<bool>() == true ? new SingleTerm(1) : new SingleTerm(0) ;
				}
				catch
				{
					try
					{
						term = new SingleTerm(item.GetValue<int>());
					}
					catch
					{
						try
						{
							term = new SingleTerm(item.GetValue<string>());
						}
						catch
						{
							errMes = string.Format(TrError.NotAllowGetConfigValue.Text, text);
							return null;
						}
					}
				}
				break;
				**/
			}
		}

		value = term;
		return true;
	}

	/// <summary>
	/// <see cref="TryGetConfigValueInERB"/> for callers that have nothing to do with the refusal reason: an
	/// unresolvable name is refused, as the <see cref="CodeEE"/> the ERB function used to raise itself.
	/// </summary>
	public static SingleTerm GetConfigValueInERB(string text)
	{
		if (!TryGetConfigValueInERB(text, out SingleTerm? term, out string? errMes))
		{
			throw new CodeEE(errMes);
		}

		return term;
	}

	#endregion


	internal SaveMigrationState MigrationState
	{
		get => GetConfigValue<SaveMigrationState>(ConfigCode.SaveMigration);
		set => GetRequiredConfigItem<SaveMigrationState>(ConfigCode.SaveMigration).Value = value;
	}

	private ConfigVersion version;
	private ConfigVersion debugVersion;

	internal void CopySettingsTo(ConfigData target)
	{
		for (int i = 0; i < configArray.Count; i++)
		{
			configArray[i].CopyTo(target.configArray[i]);
		}

		target.version = version;
	}

	internal bool HasUserConfig => version.Exists;
	internal bool IsCurrent => version.Matches(ConfigPath.FullName);

	internal bool RefreshIfChanged()
	{
		if (IsCurrent)
		{
			return false;
		}

		ConfigData latest = ReadSettings();
		if (version.Exists && !latest.version.Exists)
		{
			throw new IOException(ConfigPath.FullName);
		}

		latest.CopySettingsTo(this);
		return true;
	}

	internal bool SaveConfig(GameLock access) => SaveItems(access, ConfigPath, configArray, ref version);

	internal bool SaveDebugConfig(GameLock access) => SaveItems(access, ConfigDebugPath, debugArray, ref debugVersion);

	internal void CopyDebugTo(ConfigData config)
	{
		config.debugVersion = debugVersion;
		for (int i = 0; i < debugArray.Count; i++)
		{
			debugArray[i].CopyTo(config.debugArray[i]);
		}
	}

	private static bool SaveItems(GameLock access, GamePath path, List<AConfigItem> items, ref ConfigVersion expected)
	{
		try
		{
			if (!access.CanWrite)
			{
				return false;
			}

			using MemoryStream buffer = new();
			using (StreamWriter writer = new(buffer, Config.Encode))
			{
				foreach (AConfigItem item in items)
				{
					switch (item.Code)
					{
						case ConfigCode.CompatiDRAWLINE:
						case ConfigCode.ChangeMasterNameIfDebug when item.GetValue<bool>():
						case ConfigCode.LastKey when item.GetValue<long>() == 0:
						case ConfigCode.SaveMigration when item.GetValue<SaveMigrationState>() == SaveMigrationState.None:
							continue;
						case ConfigCode.ValidExtension:
							List<string> extensions = item.GetValue<List<string>>();
							writer.WriteLine(extensions.Count == 0 ? item.WrittenKey : item.WrittenKey + ":" + string.Join(',', extensions));
							break;
						default:
							writer.WriteLine(item.ToString());
							break;
					}
				}
			}

			expected = expected.Write(access, path.FullName, buffer.ToArray());
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	// Reading settings for editing must not reapply startup options to the running game.
	internal static ConfigData ReadSettings()
	{
		ConfigData settings = new();
		settings.ReadFiles();
		return settings;
	}

	private void ReadFiles()
	{
		string defaultConfigPath = Program.CsvRoot.CombineName("_default.config").FullName;
		string fixedConfigPath = Program.CsvRoot.CombineName("_fixed.config").FullName;
		if (!File.Exists(defaultConfigPath))
		{
			defaultConfigPath = Program.CsvRoot.CombineName("default.config").FullName;
		}

		if (!File.Exists(fixedConfigPath))
		{
			fixedConfigPath = Program.CsvRoot.CombineName("fixed.config").FullName;
		}

		LoadIfPresent(defaultConfigPath, false);
		LoadIfPresent(ConfigPath.FullName, false);
		LoadIfPresent(fixedConfigPath, true);
	}

	private void LoadIfPresent(string path, bool fix)
	{
		if (File.Exists(path) && !loadConfig(path, fix))
		{
			throw new IOException(path);
		}
	}

	internal bool loadConfig(string confPath, bool fix)
	{
		if (!File.Exists(confPath))
		{
			return false;
		}

		using EraStreamReader eReader = new();
		bool userFile = !fix && string.Equals(confPath, ConfigPath.FullName, StringComparison.OrdinalIgnoreCase);
		if (userFile)
		{
			MigrationState = SaveMigrationState.None;
			version = ConfigVersion.Read(confPath);
			if (!version.OpenConfig(eReader, confPath))
			{
				return false;
			}
		}
		else if (!eReader.Open(confPath))
		{
			return false;
		}

		ScriptPosition? pos = null;
		try
		{
			//bool defineIgnoreWarningFiles = false;
			while (eReader.ReadLine() is { } line)
			{
				if (line.Length == 0 || line[0] == ';')
				{
					continue;
				}

				pos = new ScriptPosition(eReader.Filename, eReader.LineNo);
				// Only the first colon separates a key from a value. Paths and command line
				// arguments must survive unrelated saves, including migration checkpoints.
				string[] tokens = line.Split(':', 2);
				AConfigItem? item = GetConfigItem(tokens[0].Trim());
				// A malformed recovery marker must never look like an absent one.
				if (item?.Code == ConfigCode.SaveMigration)
				{
					if (userFile && (tokens.Length != 2 || !item.TryParse(tokens[1])))
					{
						return false;
					}

					continue;
				}

				if (tokens.Length < 2)
				{
					continue;
				}

				// An unknown key is not an error and is ignored without a word: config files outlive the item
				// set (hand-written keys, keys written by another Emuera version). This is the one place the
				// silence is justified - the two other loaders below point here.
				if (item == null)
				{
					continue;
				}

				switch (item.Code)
				{
					//1806beta001 CompatiDRAWLINEの廃止、CompatiLinefeedAs1739へ移行
					case ConfigCode.CompatiDRAWLINE:
						item = GetRequiredConfigItem(ConfigCode.CompatiLinefeedAs1739);
						break;
					//if ((item.Code == ConfigCode.IgnoreWarningFiles))
					//{
					//    if (!defineIgnoreWarningFiles)
					//        (item.GetValue<List<string>>()).Clear();
					//    defineIgnoreWarningFiles = true;
					//    if ((item.Fixed) && (fix))
					//        item.Fixed = false;
					//}
					case ConfigCode.EditorArgument:
						//半角スペースを要求する引数が必要なエディタがあるので別処理で
						((ConfigItem<string>)item).Value = tokens[1];
						continue;
					case ConfigCode.MaxLog when Program.AnalysisMode:
						//解析モード時はここを上書きして十分な長さを確保する
						tokens[1] = "10000";
						break;
				}

				bool parsed = item.TryParse(tokens[1]);
				if (parsed && fix)
				{
					item.Fixed = true;
				}
				else if (!parsed && item.Code == ConfigCode.useLanguage && !item.Fixed)
				{
					ParserMediator.ConfigWarn(string.Format(TrError.InvalidScriptLanguage.Text, tokens[1].Trim()), pos, 1, null);
				}
			}
		}
		catch (EmueraException ee)
		{
			ParserMediator.ConfigWarn(ee.Message, pos, 1, null);
			return !userFile;
		}
		catch (Exception exc)
		{
			ParserMediator.ConfigWarn(exc.GetType() + ":" + exc.Message, pos, 1, exc.StackTrace);
			return !userFile;
		}

		return true;
	}

	#region replace

	// 1.52a改変部分　（単位の差し替えおよび前置、後置のためのコンフィグ処理）
	public void LoadReplaceFile(string filename)
	{
		using EraStreamReader eReader = new();
		if (!eReader.Open(filename))
		{
			return;
		}

		ScriptPosition? pos = null;
		try
		{
			while (eReader.ReadLine() is { } line)
			{
				line = line.Trim();
				if (line.Length == 0)
				{
					continue;
				}

				if (line[0] == ';')
				{
					continue;
				}

				pos = new ScriptPosition(eReader.Filename, eReader.LineNo);
				string[] tokens = line.Split(',', ':');
				if (tokens.Length < 2)
				{
					continue;
				}

				string itemName = tokens[0].Trim();
				tokens[1] = line[(tokens[0].Length + 1)..];
				if (string.IsNullOrEmpty(tokens[1].Trim()))
				{
					continue;
				}

				AConfigItem? item = GetReplaceItem(itemName);
				// Unknown key: ignored silently, as loadConfig (Emuera/Runtime/Config/ConfigData.cs) does.
				item?.TryParse(tokens[1]);
			}
		}
		catch (EmueraException ee)
		{
			ParserMediator.Warn(ee.Message, pos, 1);
		}
		catch (Exception exc)
		{
			ParserMediator.Warn(exc.GetType() + ":" + exc.Message, pos, 1, exc.StackTrace);
		}
	}

	#endregion

	#region debug

	public bool LoadDebugConfig()
	{
		bool loaded = ReadDebugFile();
		Config.SetDebugConfig(this);
		return loaded;
	}

	internal static ConfigData ReadDebugSettings()
	{
		ConfigData settings = new();
		if (File.Exists(ConfigDebugPath.FullName) && !settings.ReadDebugFile())
		{
			throw new IOException(ConfigDebugPath.FullName);
		}

		return settings;
	}

	private bool ReadDebugFile()
	{
		using EraStreamReader eReader = new();
		if (!File.Exists(ConfigDebugPath.FullName))
		{
			return false;
		}

		try
		{
			debugVersion = ConfigVersion.Read(ConfigDebugPath.FullName);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return false;
		}

		if (!debugVersion.OpenConfig(eReader, ConfigDebugPath.FullName))
		{
			return false;
		}

		ScriptPosition? pos = null;
		try
		{
			while (eReader.ReadLine() is { } line)
			{
				if (line.Length == 0 || line[0] == ';')
				{
					continue;
				}

				pos = new ScriptPosition(eReader.Filename, eReader.LineNo);
				string[] tokens = line.Split([':']);
				if (tokens.Length < 2)
				{
					continue;
				}

				AConfigItem? item = GetDebugItem(tokens[0].Trim());
				// Unknown key: ignored silently, as loadConfig (Emuera/Runtime/Config/ConfigData.cs) does.
				item?.TryParse(tokens[1]);
#if DEBUG
				//else
				//	throw new Exception("コンフィグファイルが変");
#endif
			}
		}
		catch (EmueraException ee)
		{
			ParserMediator.ConfigWarn(ee.Message, pos, 1, null);
			return false;
		}
		catch (Exception exc)
		{
			ParserMediator.ConfigWarn(exc.GetType() + ":" + exc.Message, pos, 1, exc.StackTrace);
			return false;
		}

		return true;
	}

	#endregion
}
