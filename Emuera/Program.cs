using MinorShift.Emuera.GameProc.Function;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime;
using System.Windows.Forms;
using MinorShift.Emuera.Forms;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;

namespace MinorShift.Emuera;

internal static class Program
{
	/*
	コードの開始地点。
	ここでMainWindowを作り、
	MainWindowがProcessを作り、
	ProcessがGameBase・ConstantData・Variableを作る。


	*.ERBの読み込み、実行、その他の処理をProcessが、
	入出力をMainWindowが、
	定数の保存をConstantDataが、
	変数の管理をVariableが行う。

	と言う予定だったが改変するうちに境界が曖昧になってしまった。

	後にEmueraConsoleを追加し、それに入出力を担当させることに。

	1750 DebugConsole追加
	 Debugを全て切り離すことはできないので一部EmueraConsoleにも担当させる

	TODO: 1819 MainWindow & Consoleの入力・表示組とProcess&Dataのデータ処理組だけでも分離したい

	*/
	/// <summary>
	/// アプリケーションのメイン エントリ ポイントです。
	/// </summary>
	[STAThread]
	private static void Main(string[] args)
	{
		ApplicationConfiguration.Initialize();

		// memo: Shift-JISを扱うためのおまじない
		System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

		CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
		CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

		CommandLineArguments arguments = ParseCommandLine(args);

		#region eee_カレントディレクトリー

		//実行ディレクトリが引数で与えられない場合、カレントディレクトリーをゲームフォルダとする
		string? exeDir = arguments.ExeDir;
		SetDirPaths(exeDir ?? Directory.GetCurrentDirectory());

		#endregion

		//エラー出力用
		//1815 .exeが東方板のNGワードに引っかかるそうなので除去
		ExeName = Path.GetFileNameWithoutExtension(AssemblyData.ExeName);


		DebugMode = arguments.DebugMode;

		if (arguments.GenLang)
		{
			Lang.GenerateDefaultLangFile();
		}

		#region EM_私家版_Emuera多言語化改造

		List<string> otherArgs = [];

		//引数の後ろにある他のフラグにマッチしなかった文字列を解析指定されたファイルとみなす
		string[] analysisRequestPaths = arguments.Files;
		if (analysisRequestPaths.Length > 0)
		{
			/*
			foreach (var arg in args)
			{

				//if ((args.Length > 0) && (args[0].Equals("-DEBUG", StringComparison.CurrentCultureIgnoreCase)))
				if (arg.Equals("-DEBUG", StringComparison.CurrentCultureIgnoreCase))
				{
					// argsStart = 1;//デバッグモードかつ解析モード時に最初の1っこ(-DEBUG)を飛ばす
					DebugMode = true;
				}
				else if (arg.Equals("-GENLANG", StringComparison.CurrentCultureIgnoreCase))
				{
					Lang.GenerateDefaultLangFile();
				}
				else otherArgs.Add(arg);
			}
			//if (args.Length > argsStart)
			if (otherArgs.Count > 0)
			{
			*/
			//必要なファイルのチェックにはConfig読み込みが必須なので、ここではフラグだけ立てておく
			AnalysisMode = true;
			//}
		}

		#endregion

		ProfileOptimization.SetProfileRoot(exeDir ?? GameRoot.FullName);
		ProfileOptimization.StartProfile("profile");

		//Font files are registered before the configuration is loaded: loading it derives the render font size
		//by measuring the configured font, and FontFactory gives the private font collection priority over the
		//installed families.

		#region EE_フォントファイル対応

		//フォントファイルを読み込む
		if (Directory.Exists(FontRoot.FullName))
		{
			foreach (string fontFile in Directory.GetFiles(FontRoot.FullName, "*.ttf", SearchOption.AllDirectories))
			{
				GlobalStatic.Pfc.AddFontFile(fontFile);
			}

			foreach (string fontFile in Directory.GetFiles(FontRoot.FullName, "*.otf", SearchOption.AllDirectories))
			{
				GlobalStatic.Pfc.AddFontFile(fontFile);
			}
		}

		#endregion

		using System.Diagnostics.Process? replacement = RunGame(args, analysisRequestPaths, Application.Run);
	}

	internal static string[]? RestartArguments { get; set; }

	internal static System.Diagnostics.Process? RunGame(string[] args, string[] analysisRequestPaths, Action<MainWindow> runWindow)
	{
		RunSession(args, analysisRequestPaths, runWindow);
		// Dispose both the window and the session before starting the replacement process.
		return RestartArguments == null ? null : System.Diagnostics.Process.Start(Application.ExecutablePath, RestartArguments);
	}

	private static void RunSession(string[] args, string[] analysisRequestPaths, Action<MainWindow> runWindow)
	{
		if (!GameStartup.LoadConfiguration(ConfigData.Instance, RetryStartup, out bool configSaved))
		{
			return;
		}

		#region EM_私家版_Emuera多言語化改造

		Lang.LoadLanguageFiles(GameRoot);
		ApplyUiLanguage();

		#endregion

		if (!configSaved)
		{
			Dialog.ShowConfigSaveError(ConfigData.ConfigPath.FullName);
		}

		if (!Directory.Exists(CsvRoot.FullName))
		{
			//Dialog.Show("フォルダなし", "csvフォルダが見つかりません");
			Dialog.Show(Lang.UI.MainWindow.MsgBox.FolderNotFound.Text, Lang.UI.MainWindow.MsgBox.NoCsvFolder.Text);
			return;
		}

		if (!Directory.Exists(ErbRoot.FullName))
		{
			//Dialog.Show("フォルダなし", "erbフォルダが見つかりません");
			Dialog.Show(Lang.UI.MainWindow.MsgBox.FolderNotFound.Text, Lang.UI.MainWindow.MsgBox.NoErbFolder.Text);
			return;
		}

		using GameSession? session = GameStartup.Start(ConfigData.Instance, prompt =>
			Dialog.ShowPrompt(TrMessageBox.DataTransfer.Text,
				prompt == MigrationPrompt.Resume ? TrMessageBox.SaveMigrationResume.Text : TrMessageBox.SaveMigrationOffer.Text),
			RetryStartup);
		if (session == null)
		{
			return;
		}

		if (session.Reloaded)
		{
			Config.SetConfig(ConfigData.Instance);
			Config.CheckUpdate();
			ApplyUiLanguage();
		}

		JSONConfig.Publish(session.Json);
		Config.SetSaveFolder(session.Migration.UseSaveFolder);
		ShowMigrationResult(session.Migration);

		//WMPも終了しておく
		FunctionIdentifier.bgm.close();
		for (int i = 0; i < FunctionIdentifier.sound.Length; i++)
		{
			FunctionIdentifier.sound[i]?.close();
		}

		#region EM_私家版_Icon指定機能

		Icon? icon = null;
		{
			Bitmap? bmp = Utils.LoadImage(Utils.GetValidPath(Config.EmueraIcon));
			if (bmp != null)
			{
				icon = Utils.MakeIconFromBmpFile(bmp);
				bmp.Dispose();
			}
		}

		#endregion

		if (DebugMode)
		{
			ConfigData.Instance.LoadDebugConfig();
			if (!Directory.Exists(DebugRoot.FullName))
			{
				try
				{
					Directory.CreateDirectory(DebugRoot.FullName);
				}
				catch
				{
					Dialog.Show(Lang.UI.MainWindow.MsgBox.FolderNotFound.Text, Lang.UI.MainWindow.MsgBox.FailedCreateDebugFolder.Text);
					return;
				}
			}
		}

		if (AnalysisMode)
		{
			AnalysisFiles = [];

			#region EM_私家版_Emuera多言語化改造

			// for (int i = argsStart; i < args.Length; i++)
			foreach (string path in analysisRequestPaths)
			{
				//if (!File.Exists(args[i]) && !Directory.Exists(args[i]))
				if (!File.Exists(path) && !Directory.Exists(path))
				{
					MessageBox.Show(Lang.UI.MainWindow.MsgBox.ArgPathNotExists.Text);
					return;
				}

				//if ((File.GetAttributes(args[i]) & FileAttributes.Directory) == FileAttributes.Directory)
				if ((File.GetAttributes(path) & FileAttributes.Directory) == FileAttributes.Directory)
				{
					PurePath directory = PurePath.From(path);
					foreach ((string name, string fullPath) in Config.GetFiles(path, "*.ERB"))
					{
						AnalysisFiles.Add(directory.IsFullyQualified ? fullPath : Path.Combine(directory.ToString(), name));
					}
				}
				else
				{
					//if (Path.GetExtension(args[i]).ToUpper() != ".ERB")
					if (!Path.GetExtension(path).Equals(".ERB", StringComparison.OrdinalIgnoreCase))
					{
						MessageBox.Show(Lang.UI.MainWindow.MsgBox.InvalidArg.Text);
						return;
					}

					//AnalysisFiles.Add(args[i]);
					AnalysisFiles.Add(path);
				}
			}

			#endregion
		}

		using MainWindow win = new(args);
		{
			#region EM_私家版_Emuera多言語化改造

			win.TranslateUI();

			#endregion

			#region EM_私家版_Icon指定機能

			if (icon != null)
			{
				win.SetupIcon(icon);
			}

			#endregion

			runWindow(win);
		}
	}

	private static bool RetryStartup(StartupProblem problem)
	{
		switch (problem.Kind)
		{
			case StartupFailure.MultipleInstancesDisabled:
				Dialog.Show(Lang.UI.MainWindow.MsgBox.InstaceExists.Text, Lang.UI.MainWindow.MsgBox.MultiInstanceInfo.Text);
				return false;
			case StartupFailure.InvalidJson:
				Dialog.Show(TrMessageBox.ConfigError.Text, TrMessageBox.InvalidJsonConfig.Text);
				return false;
			case StartupFailure.SaveFolderBusy:
				return MessageBox.Show(TrMessageBox.SaveFolderBusy.Text, TrMessageBox.DataTransfer.Text, MessageBoxButtons.RetryCancel) == DialogResult.Retry;
			default:
				return MessageBox.Show(problem.Detail, TrMessageBox.ConfigError.Text, MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Retry;
		}
	}

	private static void ShowMigrationResult(SaveMigrationResult result)
	{
		List<string> messages = [];
		if (result.Error != null)
		{
			messages.Add(result.Error);
			messages.Add(TrMessageBox.SaveMigrationFallback.Text);
			messages.Add(GameRoot.FullName);
			messages.Add(Config.ForceSavDir.FullName);
		}

		if (!result.ConfigSaved)
		{
			messages.Add(TrMessageBox.SaveMigrationNotSaved.Text);
			messages.Add(ConfigData.ConfigPath.FullName);
		}

		if (result.Unverified.Count > 0)
		{
			messages.Add(TrMessageBox.SaveMigrationUnverified.Text);
			messages.AddRange(result.Unverified);
		}

		if (result.Leftovers.Count > 0)
		{
			messages.Add(FormatSaveMigrationLeftovers(Config.SavDir.FullName, result.Leftovers));
		}

		if (messages.Count > 0)
		{
			string title = result.Error == null ? TrMessageBox.DataTransfer.Text : TrMessageBox.DataTransferFailure.Text;
			Dialog.Show(title, string.Join(Environment.NewLine, messages));
		}
	}

	internal static string FormatSaveMigrationLeftovers(string activeDirectory, IReadOnlyList<string> leftovers)
	{
		return string.Format(TrMessageBox.ActiveSaveFolder.Text, activeDirectory) + Environment.NewLine + Environment.NewLine
			+ TrMessageBox.SaveMigrationLeftovers.Text + Environment.NewLine + string.Join(Environment.NewLine, leftovers);
	}

	internal static void ApplyUiLanguage()
	{
		string? unavailableLanguage = Lang.ApplyLanguage(Config.EmueraLang, CultureInfo.CurrentUICulture);
		if (unavailableLanguage != null)
		{
			Dialog.Show(Lang.MessageBox.ConfigError.Text, string.Format(Lang.MessageBox.LanguagePackUnavailable.Text, unavailableLanguage));
		}
	}

	/// <summary>
	/// Command line values the application starts from.
	/// </summary>
	internal readonly record struct CommandLineArguments(string? ExeDir, bool DebugMode, bool GenLang, string[] Files);

	/// <summary>
	/// Builds the command line and reads the values given on it. Options and aliases keep the spelling
	/// older builds accepted, so existing launch scripts keep working.
	/// </summary>
	internal static CommandLineArguments ParseCommandLine(string[] args)
	{
		RootCommand rootCommand = new("Emuera");

		Option<string> exeDirOption = new("--ExeDir")
		{
			Description = "与えられたフォルダのEraを起動します"
		};
		exeDirOption.Aliases.Add("-exedir");
		exeDirOption.Aliases.Add("-EXEDIR");
		rootCommand.Options.Add(exeDirOption);

		Option<bool> debugModeOption = new("-Debug")
		{
			Description = "デバッグモード"
		};
		debugModeOption.Aliases.Add("-debug");
		debugModeOption.Aliases.Add("-DEBUG");
		rootCommand.Options.Add(debugModeOption);

		Option<bool> genLangOption = new("-GenLang")
		{
			Description = "言語ファイルテンプレ生成"
		};
		genLangOption.Aliases.Add("-genlang");
		genLangOption.Aliases.Add("-GENLANG");
		rootCommand.Options.Add(genLangOption);

		Argument<string[]> filesArg = new(
			"解析するファイル"
		)
		{ Arity = ArgumentArity.ZeroOrMore };
		rootCommand.Arguments.Add(filesArg);

		ParseResult result = rootCommand.Parse(args);

		return new(
			result.GetValue(exeDirOption),
			result.GetValue(debugModeOption),
			result.GetValue(genLangOption),
			result.GetValue(filesArg) ?? []
		);
	}

	/// <summary>
	/// Points every game directory at <paramref name="gameDir"/>. This is the single place a game directory
	/// is normalized: "--ExeDir" may be relative, so it is resolved by the file system against the current
	/// directory rather than lexically.
	/// </summary>
	internal static void SetDirPaths(string gameDir)
	{
		GamePath root = GamePath.FromRoot(PurePath.From(Path.GetFullPath(new DirectoryInfo(gameDir).FullName)));

		gameRoot = root;
		csvRoot = root.CombineName("csv");
		erbRoot = root.CombineName("erb");
		debugRoot = root.CombineName("debug");
		datRoot = root.CombineName("dat");
		contentRoot = root.CombineName("resources");
		soundRoot = root.CombineName("sound");
		fontRoot = root.CombineName("font");
		defaultLogFile = root.CombineName("emuera.log");
	}

	#region eee_カレントディレクトリー

	private static GamePath? gameRoot;
	private static GamePath? csvRoot;
	private static GamePath? erbRoot;
	private static GamePath? debugRoot;
	private static GamePath? datRoot;
	private static GamePath? contentRoot;
	private static GamePath? soundRoot;
	private static GamePath? fontRoot;
	private static GamePath? defaultLogFile;

	/// <summary>The game directory. Every other directory below is one of its entries.</summary>
	public static GamePath GameRoot => gameRoot ?? throw NotSetUpException();

	public static GamePath CsvRoot => csvRoot ?? throw NotSetUpException();
	public static GamePath ErbRoot => erbRoot ?? throw NotSetUpException();
	public static GamePath DebugRoot => debugRoot ?? throw NotSetUpException();
	public static GamePath DatRoot => datRoot ?? throw NotSetUpException();
	public static GamePath ContentRoot => contentRoot ?? throw NotSetUpException();
	public static GamePath SoundRoot => soundRoot ?? throw NotSetUpException();
	public static GamePath FontRoot => fontRoot ?? throw NotSetUpException();

	/// <summary>Log file written when OUTPUTLOG is called without a name.</summary>
	public static GamePath DefaultLogFile => defaultLogFile ?? throw NotSetUpException();

	private static InvalidOperationException NotSetUpException()
	{
		return new InvalidOperationException($"{nameof(SetDirPaths)} has to run before the game directories are read.");
	}

	#endregion

	public static string? ExeName { get; private set; }

	/// <summary>Resolves a script supplied sound name inside the sound directory.</summary>
	public static bool TryResolveSoundFile(string? name, [NotNullWhen(true)] out GamePath? file)
	{
		return SoundRoot.TryResolveChild(name, out file, out _);
	}

	/// <summary>
	/// Resolves a script supplied file name for GCREATEFROMFILE. An absolute name has to live inside the
	/// resources directory; otherwise <paramref name="isRelative"/> picks the game directory itself over
	/// resources\.
	/// </summary>
	public static bool TryResolveContentFile(string? name, bool isRelative, [NotNullWhen(true)] out GamePath? file)
	{
		if (Path.IsPathRooted(name))
		{
			return GamePath.TryResolveAbsolute(ContentRoot, name, out file, out _);
		}

		if (isRelative)
		{
			return GamePath.TryResolve(GameRoot, name, out file, out _);
		}

		return ContentRoot.TryResolveChild(name, out file, out _);
	}

	/// <summary>
	/// Resolves <see cref="ScriptPosition.Filename"/> to the file it names: a rooted value is the file itself,
	/// otherwise the name is relative to csv\ or erb\, chosen by the extension. Callers that must keep an
	/// analyzed position as it was given on the command line use <see cref="TryResolvePositionFile"/> instead.
	/// </summary>
	public static bool TryResolveScriptFile(string? filename, [NotNullWhen(true)] out PurePath? file)
	{
		file = null;
		if (!PurePath.TryFrom(filename, out PurePath? path, out _))
		{
			return false;
		}

		if (!path.IsRooted)
		{
			PurePath baseDirectory = path.Extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) ? CsvRoot : ErbRoot;
			path = baseDirectory.Combine(path);
		}

		file = path;
		return true;
	}

	/// <summary>
	/// Resolves the file a position points at for error reporting. An analyzed position keeps the path it was
	/// given on the command line, which may be relative to the current directory or live outside the game
	/// directory; a csv position is always a name inside csv\, even in AnalysisMode.
	/// </summary>
	public static bool TryResolvePositionFile(ScriptPosition position, [NotNullWhen(true)] out string? file)
	{
		if (AnalysisMode && !position.Filename.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
		{
			file = position.Filename;
			return !string.IsNullOrWhiteSpace(file);
		}

		if (!TryResolveScriptFile(position.Filename, out PurePath? resolved))
		{
			file = null;
			return false;
		}

		file = resolved.ToString();
		return true;
	}

	public static bool rebootFlag;

	//public static int RebootClientX = 0;
	//public static int RebootClientY = 0;
	public static FormWindowState RebootWinState = FormWindowState.Normal;
	//public static Point RebootLocation;

	public static bool AnalysisMode;
	public static List<string>? AnalysisFiles;

	//public static bool debugMode = false;
	//public static bool DebugMode { get { return debugMode; } }
	public static bool DebugMode { get; private set; }
}
