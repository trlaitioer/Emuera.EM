using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using MinorShift.Emuera.Runtime.Utils.PathUtils;

namespace MinorShift.Emuera.Runtime.Utils.EvilMask;

internal sealed partial class Lang
{
	public sealed class TranslatableString
	{
		public TranslatableString(string text)
		{
			Text = text;
			tr = null;
		}

		public void Clear()
		{
			tr = null;
		}

		public void Set(string tr)
		{
			this.tr = tr;
		}

		private string? tr;

		public string Text => tr ?? field;
	}

	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class)] private sealed class Managed : Attribute;

	[AttributeUsage(AttributeTargets.Class)]
	private sealed class Translate : Attribute
	{
		public Translate(string text)
		{
			String = text;
		}

		public string String { get; private set; }
	}

	[Managed]
	public sealed class UI
	{
		[Managed]
		public sealed class MainWindow
		{
			[Translate("ファイル(&F)")]
			[Managed]
			public sealed class File
			{
				public static string Text => trClass[typeof(File)].Text;
				[Managed] public static TranslatableString Restart { get; } = new("再起動(&R)");
				[Managed] public static TranslatableString RestartDebug { get; } = new("デバッグモードで再起動");
				[Managed] public static TranslatableString SaveLog { get; } = new("ログを保存する...(&S)");
				[Managed] public static TranslatableString CopyLogToClipboard { get; } = new("ログをクリップボードにコピー(&C)");
				[Managed] public static TranslatableString BackToTitle { get; } = new("タイトル画面へ戻る(&T)");
				[Managed] public static TranslatableString ReloadAllScripts { get; } = new("全コードを読み直す(&C)");
				[Managed] public static TranslatableString ReloadFolder { get; } = new("フォルダを読み直す(&F)");
				[Managed] public static TranslatableString ReloadScriptFile { get; } = new("ファイルを読み直す(&A)");
				[Managed] public static TranslatableString Exit { get; } = new("終了(&X)");
				[Managed] public static TranslatableString ReloadResource { get; } = new("リソースフォルダを読み直す(&R)");
			}

			[Translate("デバッグ(&D)")]
			[Managed]
			public sealed class Debug
			{
				public static string Text => trClass[typeof(Debug)].Text;
				[Managed] public static TranslatableString OpenDebugWindow { get; } = new("デバッグウインドウを開く");
				[Managed] public static TranslatableString UpdateDebugInfo { get; } = new("デバッグ情報の更新");
			}

			[Translate("ツール")]
			[Managed]
			public sealed class Tools
			{
				public static string Text => trClass[typeof(Tools)].Text;
				[Managed] public static TranslatableString ResetZoom { get; } = new("ウィンドウズームをリセット");
				[Managed] public static TranslatableString CopyToClipboard { get; } = new("クリップボードにコピー");
			}

			[Translate("ヘルプ(&H)")]
			[Managed]
			public sealed class Help
			{
				public static string Text => trClass[typeof(Help)].Text;
				[Managed] public static TranslatableString Config { get; } = new("設定(&C)");
			}

			[Translate("言語 (&L)")]
			[Managed]
			public sealed class Language
			{
				public static string Text => trClass[typeof(Language)].Text;
				[Managed] public static TranslatableString FollowSystem { get; } = new("システムに従う");
			}

			[Managed]
			public sealed class ContextMenu
			{
				[Managed] public static TranslatableString KeyMacro { get; } = new("マクロ");

				[Translate("マクログループ")]
				[Managed]
				public sealed class KeyMacroGroup
				{
					public static string Text => trClass[typeof(KeyMacroGroup)].Text;
					[Managed] public static TranslatableString Group { get; } = new("グループ");
				}

				[Managed] public static TranslatableString Cut { get; } = new("切り取り");
				[Managed] public static TranslatableString Copy { get; } = new("コピー");
				[Managed] public static TranslatableString Paste { get; } = new("貼り付け");
				[Managed] public static TranslatableString Delete { get; } = new("削除");
				[Managed] public static TranslatableString Execute { get; } = new("実行");
			}

			[Managed]
			public sealed class MsgBox
			{
				[Managed] public static TranslatableString InstaceExists { get; } = new("既に起動しています");
				[Managed] public static TranslatableString MultiInstanceInfo { get; } = new("多重起動を許可する場合、emuera.configを書き換えて下さい");
				[Managed] public static TranslatableString FolderNotFound { get; } = new("フォルダなし");
				[Managed] public static TranslatableString NoCsvFolder { get; } = new("csvフォルダが見つかりません");
				[Managed] public static TranslatableString NoErbFolder { get; } = new("erbフォルダが見つかりません");
				[Managed] public static TranslatableString FailedCreateDebugFolder { get; } = new("debugフォルダの作成に失敗しました");
				[Managed] public static TranslatableString ArgPathNotExists { get; } = new("与えられたファイル・フォルダは存在しません");
				[Managed] public static TranslatableString InvalidArg { get; } = new("ドロップ可能なファイルはERBファイルのみです");
			}

			[Managed] public static TranslatableString FileFilter { get; } = new("ERBファイル");
		}

		[Translate("ClipBoardDialog")]
		[Managed]
		public sealed class ClipBoardDialog
		{
			public static string Text => trClass[typeof(ClipBoardDialog)].Text;
		}

		[Translate("ConfigDialog")]
		[Managed]
		public sealed class ConfigDialog
		{
			public static string Text => trClass[typeof(ConfigDialog)].Text;

			[Translate("環境")]
			[Managed]
			public sealed class Environment
			{
				public static string Text => trClass[typeof(Environment)].Text;
				[Managed] public static TranslatableString UseMouse { get; } = new("マウスを使用する");
				[Managed] public static TranslatableString UseMenu { get; } = new("メニューを使用する");
				[Managed] public static TranslatableString UseDebugCommand { get; } = new("デバッグコマンドを使用する");
				[Managed] public static TranslatableString AllowMultipleInstances { get; } = new("多重起動を許可する");
				[Managed] public static TranslatableString UseKeyMacro { get; } = new("キーボードマクロを使用する");
				[Managed] public static TranslatableString AutoSave { get; } = new("オートセーブを行なう");
				[Managed] public static TranslatableString UseSaveFolder { get; } = new("セーブデータをsavフォルダ内に作成する");
				[Managed] public static TranslatableString CheckSaveMigration { get; } = new("次回起動時に旧セーブデータの移行を確認する");
				[Managed] public static TranslatableString EnglishConfigOutput { get; } = new("CONFIGファイルの内容を英語で保存する");
				[Managed] public static TranslatableString MaxLog { get; } = new("履歴ログの行数");
				[Managed] public static TranslatableString InfiniteLoopAlertTime { get; } = new("無限ループ警告までのミリ秒");
				[Managed] public static TranslatableString SaveDataPerPage { get; } = new("使用するセーブデータ数");
				[Managed] public static TranslatableString TextEditor { get; } = new("関連づけるテキストエディタ");
				[Managed] public static TranslatableString Browse { get; } = new("選択");

				[Translate("コマンドライン引数")]
				[Managed]
				public sealed class TextEditorCommandline
				{
					public static string Text => trClass[typeof(TextEditorCommandline)].Text;
					[Managed] public static TranslatableString UserSetting { get; } = new("ユーザー設定");
				}
			}


			[Translate("表示")]
			[Managed]
			public sealed class Display
			{
				public static string Text => trClass[typeof(Display)].Text;
				[Managed] public static TranslatableString TextDrawingMode { get; } = new("描画インターフェース");
				[Managed] public static TranslatableString FPS { get; } = new("フレーム毎秒");
				[Managed] public static TranslatableString PrintCPerLine { get; } = new("PRINTCを並べる数");
				[Managed] public static TranslatableString PrintCLength { get; } = new("PRINTCの文字数");
				[Managed] public static TranslatableString ButtonWrap { get; } = new("ボタンの途中で行を折りかえさない");
				[Managed] public static TranslatableString EmueraLang { get; } = new("Emuera表示言語");
			}

			[Translate("ウィンドウ")]
			[Managed]
			public sealed class Window
			{
				public static string Text => trClass[typeof(Window)].Text;
				[Managed] public static TranslatableString WindowWidth { get; } = new("ウィンドウ幅");
				[Managed] public static TranslatableString WindowHeight { get; } = new("ウィンドウ高さ");
				[Managed] public static TranslatableString GetWindowSize { get; } = new("現在のウィンドウサイズを取得");
				[Managed] public static TranslatableString ChangeableWindowHeight { get; } = new("ウィンドウの高さを可変にする");
				[Managed] public static TranslatableString WindowMaximixed { get; } = new("起動時にウィンドウを最大化する");
				[Managed] public static TranslatableString SetWindowPos { get; } = new("起動時のウィンドウの位置を固定する");
				[Managed] public static TranslatableString WindowX { get; } = new("ウィンドウ位置X");
				[Managed] public static TranslatableString WindowY { get; } = new("ウィンドウ位置Y");
				[Managed] public static TranslatableString GetWindowPos { get; } = new("現在のウィンドウ位置を取得");
				[Managed] public static TranslatableString LinesPerScroll { get; } = new("スクロールの行数");
			}

			[Translate("フォント")]
			[Managed]
			public sealed class Font
			{
				public static string Text => trClass[typeof(Font)].Text;
				[Managed] public static TranslatableString BackgroundColor { get; } = new("背景色");
				[Managed] public static TranslatableString TextColor { get; } = new("文字色");
				[Managed] public static TranslatableString HighlightColor { get; } = new("選択中文字色");
				[Managed] public static TranslatableString LogHistoryColor { get; } = new("履歴文字色");
				[Managed] public static TranslatableString FontName { get; } = new("フォント名");
				[Managed] public static TranslatableString GetFontNames { get; } = new("フォント名一覧を取得");
				[Managed] public static TranslatableString FontSize { get; } = new("フォントサイズ(px)");
				[Managed] public static TranslatableString LineHeight { get; } = new("一行の高さ");
			}

			[Translate("システム")]
			[Managed]
			public sealed class System
			{
				public static string Text => trClass[typeof(System)].Text;
				[Managed] public static TranslatableString Warning { get; } = new("※システムの項目を変化させた場合、\nERBスクリプトが正常に動作しないことがあります");
				[Managed] public static TranslatableString IgnoreCase { get; } = new("大文字小文字の違いを無視する");
				[Managed] public static TranslatableString UseRename { get; } = new("_Rename.csvを利用する");
				[Managed] public static TranslatableString UseReplace { get; } = new("_Replace.csvを利用する");
				[Managed] public static TranslatableString SearchSubfolder { get; } = new("サブディレクトリを検索する");
				[Managed] public static TranslatableString SortFileNames { get; } = new("読み込み順をファイル名順にソートする");
				[Managed] public static TranslatableString SystemFuncOverride { get; } = new("システム関数の上書きを許可する");
				[Managed] public static TranslatableString SystemFuncOverrideWarn { get; } = new("システム関数が上書きされたとき警告を表示する");
				[Managed] public static TranslatableString DuplicateFuncWarn { get; } = new("同名の非イベント関数が複数定義されたとき警告する");
				[Managed] public static TranslatableString WSIncludesFullWidth { get; } = new("全角スペースをホワイトスペースに含める");
				[Managed] public static TranslatableString ANSI { get; } = new("スクリプト処理の言語（再起動後に反映）");
			}

			[Translate("システム2")]
			[Managed]
			public sealed class System2
			{
				public static string Text => trClass[typeof(System2)].Text;
				[Managed] public static TranslatableString IgnoreTripleSymbol { get; } = new("FORM中の三連記号を展開しない");
				[Managed] public static TranslatableString SaveInBinary { get; } = new("セーブデータをバイナリ形式で保存する");
				[Managed] public static TranslatableString CompressSave { get; } = new("セーブデータを圧縮して保存する(バイナリ時のみ)");
				[Managed] public static TranslatableString NoAutoCompleteCVar { get; } = new("キャラクタ変数の引数を補完しない");
				[Managed] public static TranslatableString DisallowUpdateCheck { get; } = new("UPDATECHECKを許可しない");
				[Managed] public static TranslatableString UseERD { get; } = new("ERD機能を利用する");
				[Managed] public static TranslatableString VarsizeDimConfig { get; } = new("VARSIZEの次元指定をERD機能に合わせる");
				[Managed] public static TranslatableString SaveLoadExt { get; } = new("LOADTEXTとSAVETEXTで使える拡張子");
			}

			[Translate("互換性")]
			[Managed]
			public sealed class Compatibility
			{
				public static string Text => trClass[typeof(Compatibility)].Text;

				[Managed]
				public static TranslatableString Warning { get; } =
					new("※eramakerとEmueraで動作が違う、\nEmueraの過去のバージョンで動作したものが動作しない、\nなどの問題を解決するためのオプションです\n標準で問題ない場合は変更しないでください");

				[Managed] public static TranslatableString ExecuteErrorLine { get; } = new("解釈不可能な行があっても実行する");
				[Managed] public static TranslatableString NameForCallname { get; } = new("CALLNAMEが空文字列の時にNAMEを代入する");
				[Managed] public static TranslatableString EramakerRAND { get; } = new("擬似変数RANDの仕様をeramakerに合わせる");
				[Managed] public static TranslatableString EramakerTIMES { get; } = new("TIMESの計算をeramakerにあわせる");
				[Managed] public static TranslatableString NoIgnoreCase { get; } = new("関数・属性については大文字小文字を無視しない");
				[Managed] public static TranslatableString CallEvent { get; } = new("イベント関数のCALLを許可する");
				[Managed] public static TranslatableString UseSPCharacters { get; } = new("SPキャラを使用する");
				[Managed] public static TranslatableString ButtonWarp { get; } = new("ver1739以前の非ボタン折り返しを再現する");
				[Managed] public static TranslatableString OmitArgs { get; } = new("ユーザー関数の全ての引数の省略を許可する");
				[Managed] public static TranslatableString AutoTOSTR { get; } = new("ユーザー関数の引数に自動的にTOSTRを補完する");
				[Managed] public static TranslatableString EramakerStandard { get; } = new("eramakerの仕様にする");
				[Managed] public static TranslatableString EmueraStandard { get; } = new("Emuera標準仕様にする");
			}

			[Translate("解析")]
			[Managed]
			public sealed class Debug
			{
				public static string Text => trClass[typeof(Debug)].Text;
				[Managed] public static TranslatableString CompatibilityWarn { get; } = new("eramaker互換性に関する警告を表示する");
				[Managed] public static TranslatableString LoadingReport { get; } = new("ロード時にレポートを表示する");
				[Managed] public static TranslatableString CheckDuplicateIdentifier { get; } = new("ERDの識別子とローカル変数の重複を確認する");

				[Translate("ロード時に引数を解析する")]
				[Managed]
				public sealed class ReduceArgs
				{
					public static string Text => trClass[typeof(ReduceArgs)].Text;
					[Managed] public static TranslatableString Never { get; } = new("常に行わない");
					[Managed] public static TranslatableString OnUpdate { get; } = new("更新されていれば行う");
					[Managed] public static TranslatableString Always { get; } = new("常に行う");
				}

				[Translate("表示する最低警告レベル")]
				[Managed]
				public sealed class WarnLevel
				{
					public static string Text => trClass[typeof(WarnLevel)].Text;
					[Managed] public static TranslatableString Level0 { get; } = new("0:標準でない文法");
					[Managed] public static TranslatableString Level1 { get; } = new("1:無視可能なエラー");
					[Managed] public static TranslatableString Level2 { get; } = new("2:動作しないエラー");
					[Managed] public static TranslatableString Level3 { get; } = new("3:致命的エラー");
				}

				[Managed] public static TranslatableString IgnoreUnusedFuncs { get; } = new("呼び出されなかった関数を無視する");

				[Managed]
				public sealed class WarnSetting
				{
					[Managed] public static TranslatableString Ignore { get; } = new("無視");
					[Managed] public static TranslatableString TotalNumber { get; } = new("総数のみ表示する");
					[Managed] public static TranslatableString OncePerFile { get; } = new("ファイル毎に一度だけ表示する");
					[Managed] public static TranslatableString Always { get; } = new("表示する");
				}

				[Managed] public static TranslatableString FuncNotFoundWarn { get; } = new("関数が見つからない警告の扱い");
				[Managed] public static TranslatableString UnusedFuncWarn { get; } = new("関数が呼び出されなかった警告の扱い");
				[Managed] public static TranslatableString PlayerStandard { get; } = new("ユーザー向けの設定にする");
				[Managed] public static TranslatableString DeveloperStandard { get; } = new("開発者向けの設定にする");
			}

			[Translate("クリップボード")]
			[Managed]
			public sealed class Clipboard
			{
				public static string Text => trClass[typeof(Clipboard)].Text;
				[Managed] public static TranslatableString CopyToClipboard { get; } = new("表示したテキストをクリップボードにコピーする");
				[Managed] public static TranslatableString IgnoreTags { get; } = new("テキスト中の<>タグを無視する");
				[Managed] public static TranslatableString ReplaceTags { get; } = new("<>を次の文で置き換える");
				[Managed] public static TranslatableString NewLineOnly { get; } = new("新しい行のみコピーする");
				[Managed] public static TranslatableString ClearClipboard { get; } = new("タイトル画面に戻った時にクリップボードとバッファを消去する");
				[Managed] public static TranslatableString TriggerToUse { get; } = new("クリップボードにコピーするタイミング");
				[Managed] public static TranslatableString LClick { get; } = new("左クリック時");
				[Managed] public static TranslatableString MClick { get; } = new("ホイールクリック時");
				[Managed] public static TranslatableString DoubleClick { get; } = new("ダブルクリック時");
				[Managed] public static TranslatableString AnyKeyWait { get; } = new("WAIT時");
				[Managed] public static TranslatableString InputWait { get; } = new("INPUT時");
				[Managed] public static TranslatableString LinesToClipboard { get; } = new("クリップボードに貼り付ける行数");
				[Managed] public static TranslatableString TotalBuffer { get; } = new("総バッファサイズ");
				[Managed] public static TranslatableString LinesToScroll { get; } = new("スクロールの行数");
				[Managed] public static TranslatableString UpdateTime { get; } = new("クリップボードの更新間隔(ミリ秒)");
				[Managed] public static TranslatableString ScrollThrough { get; } = new("Ctrl+↑、Ctrl+↓、またはCtrl+マウスホイールで履歴をスクロールできます");
			}

			[Translate("Rikai")]
			[Managed]
			public sealed class Rikai
			{
				public static string Text => trClass[typeof(Rikai)].Text;
				[Managed] public static TranslatableString RikaiEnable { get; } = new("ポップアップ翻訳辞書を有効にする(日本語→英語)");
				[Managed] public static TranslatableString RikaiFilename { get; } = new("Dictionaryファイルのパス(Emuera本体との相対パス)");
				[Managed] public static TranslatableString RikaiSeparateBox { get; } = new("翻訳中の語句を強調表示する");
				[Managed] public static TranslatableString RikaiLink { get; } = new("Dictionaryファイルは下記リンクからDLできます");
				[Managed] public static TranslatableString OtherEDICT1 { get; } = new("上記以外のEDICT1形式のファイルも使用可能です");
			}

			[Translate("DotNet")]
			[Managed]
			public sealed class DotNet
			{
				public static string Text => trClass[typeof(DotNet)].Text;
				[Managed] public static TranslatableString UseButtonFocusColor { get; } = new("ボタンにカーソルを合わせた時にボタンの背景色を変更する");
				[Managed] public static TranslatableString UseNewRandom { get; } = new("新しい高速な乱数アルゴリズムを使う");
				[Managed] public static TranslatableString UseVAR { get; } = new("VAR系命令を利用可能にする");
			}

			[Managed] public static TranslatableString ChangeWontTakeEffectUntilRestart { get; } = new("※変更は再起動するまで反映されません");
			[Managed] public static TranslatableString Save { get; } = new("保存");
			[Managed] public static TranslatableString SaveAndRestart { get; } = new("保存して再起動");
			[Managed] public static TranslatableString Cancel { get; } = new("キャンセル");
		}


		[Translate("ConfigDialog")]
		[Managed]
		public sealed class DebugConfigDialog
		{
			public static string Text => trClass[typeof(DebugConfigDialog)].Text;
			[Managed] public static TranslatableString Name { get; } = new("デバッグ");
			[Managed] public static TranslatableString Warning { get; } = new("※デバッグ関連のオプションはコマンドライン引数に-Debug\nを指定して起動した時のみ有効です");
			[Managed] public static TranslatableString OpenDebugWindowOnStartup { get; } = new("起動時にデバッグウインドウを表示する");
			[Managed] public static TranslatableString AlwaysOnTop { get; } = new("デバッグウインドウを最前面に表示する");
			[Managed] public static TranslatableString WindowWidth { get; } = new("デバッグウィンドウ幅");

			[Managed] public static TranslatableString WindowHeight { get; } = new("デバッグウィンドウ高さ");

			// [Managed] public static TranslatableString GetWindowSize { get; } = new TranslatableString("現在のウィンドウサイズを取得");
			// Lang.UI.ConfigDialog.Window.GetWindowSize
			[Managed] public static TranslatableString SetWindowPos { get; } = new("デバッグウィンドウ位置を指定する");
			[Managed] public static TranslatableString WindowX { get; } = new("デバッグウィンドウ位置X");

			[Managed] public static TranslatableString WindowY { get; } = new("デバッグウィンドウ位置Y");
			// [Managed] public static TranslatableString Warning { get; } = new TranslatableString("現在のウィンドウ位置を取得");
			// Lang.UI.ConfigDialog.Window.GetWindowPos
		}

		[Managed]
		public sealed class ReloadDialog
		{
			[Managed] public static TranslatableString Confirm { get; } = new("確認");
		}

		[Translate("Emuera - デバッグウインドウ")]
		[Managed]
		public sealed class DebugDialog
		{
			public static string Text => trClass[typeof(DebugDialog)].Text;

			//[Translate("ファイル(&F)"), Managed]
			[Managed]
			public sealed class File
			{
				// public static string Text { get { return trClass[typeof(File)].Text; } }
				// use Lang.UI.MainWindow.File.Text
				[Managed] public static TranslatableString SaveWatchList { get; } = new("ウォッチリストの保存");

				[Managed] public static TranslatableString LoadWatchList { get; } = new("ウォッチリストの読込");
				// Managed] public static TranslatableString Close { get; } = new TranslatableString("閉じる");
				// use Lang.UI.DebugDialog.Close.Text
			}

			[Translate("設定(&C)")]
			[Managed]
			public sealed class Setting
			{
				public static string Text => trClass[typeof(Setting)].Text;
				[Managed] public static TranslatableString Config { get; } = new("コンフィグ(&C)");
			}

			[Translate("変数ウォッチ")]
			[Managed]
			public sealed class VariableWatch
			{
				public static string Text => trClass[typeof(VariableWatch)].Text;
				[Managed] public static TranslatableString Object { get; } = new("対象");
				[Managed] public static TranslatableString Value { get; } = new("値");
			}

			[Managed] public static TranslatableString StackTrace { get; } = new("スタックトレース");
			[Managed] public static TranslatableString Console { get; } = new("コンソール");
			[Managed] public static TranslatableString StayOnTop { get; } = new("最前面に表示");
			[Managed] public static TranslatableString UpdateData { get; } = new("データ更新");
			[Managed] public static TranslatableString Close { get; } = new("閉じる");
		}
	}

	[Managed]
	public sealed class Error
	{
		[Managed] public static TranslatableString WarnPrefix { get; } = new("注意: {0}の{1}行目: {2}");
		[Managed] public static TranslatableString FuncPrefix { get; } = new("{0}関数: {1}");

		[Managed] public static TranslatableString NotExistColorSpecifier { get; } = new("値をColor指定子として認識できません");
		[Managed] public static TranslatableString ContainsNonNumericCharacters { get; } = new("数字でない文字が含まれています");
		[Managed] public static TranslatableString InvalidSpecification { get; } = new("不正な指定です");
		[Managed] public static TranslatableString InvalidScriptLanguage { get; } = new("スクリプト処理の言語「{0}」は無効です。既存の設定を使用します。");
		[Managed]
		public static TranslatableString StringWidthConversionUnavailable { get; } =
			new("{0}を実行できません。スクリプト処理の言語（LCID 0x{1:X4}）に対応する全角・半角変換をWindowsで利用できるか確認してください。");
		[Managed] public static TranslatableString DoesNotMatchCdflagElements { get; } = new("CDFLAGの要素数とCDFLAGNAME1及びCDFLAGNAME2の要素数が一致していません");

		[Managed]
		public static TranslatableString TooManyCdflagElements { get; } =
			new("CDFLAGの要素数が多すぎます（CDFLAGNAME1とCDFLAGNAME2の要素数の積が100万を超えています）");

		[Managed] public static TranslatableString DuplicateErdKey { get; } = new("変数\"{0}\"の置き換え名前\"{1}\"の定義が重複しています。（ファイル1 - {2}）（ファイル2 - {3}）");
		[Managed] public static TranslatableString DuplicateVariableDefine { get; } = new("変数{0}の定義が重複しています。");
		[Managed] public static TranslatableString NotDefinedErdKey { get; } = new("変数\"{0}\"には\"{1}\"の定義がありません");
		[Managed] public static TranslatableString KeywordsCannotBeEmpty { get; } = new("キーワードを空には出来ません");
		[Managed] public static TranslatableString InvalidProhibitedVar { get; } = new("CanForbidでない変数\"{0}\"にIsForbidがついている");
		[Managed] public static TranslatableString CanNotSpecifiedByString { get; } = new("配列変数\"{0}\"の要素を文字列で指定することはできません");
		[Managed] public static TranslatableString NotDefinedKey { get; } = new("\"{0}\"の中に\"{1}\"の定義がありません");
		[Managed] public static TranslatableString CannotIndexSpecifiedByString { get; } = new("配列変数\"{0}\"の{1}番目の要素を文字列で指定することはできません");
		[Managed] public static TranslatableString UseCdflagname { get; } = new("CDFLAGの要素の取得にはCDFLAGNAME1又はCDFLAGNAME2を使用します");
		[Managed] public static TranslatableString NotExistKey { get; } = new("存在しないキーを参照しました");
		[Managed] public static TranslatableString UsedAtForPrivVar { get; } = new("プライベート変数\"{0}\"に対して@が使われました");
		[Managed] public static TranslatableString UsedProhibitedVar { get; } = new("呼び出された変数\"{0}\"は設定により使用が禁止されています");
		[Managed] public static TranslatableString CannotGetKeyNotExistRunningFunction { get; } = new("実行中の関数が存在しないため\"{0}\"を取得又は変更できませんでした");
		[Managed] public static TranslatableString UsedAtForGlobalVar { get; } = new("ローカル変数でない変数{0}に対して@が使われました");
		[Managed] public static TranslatableString InvalidAt { get; } = new("@の使い方が不正です");
		[Managed] public static TranslatableString CallfNonMethodFunc { get; } = new("#FUNCTIONが指定されていない関数\"@{0}\"をCALLF系命令で呼び出そうとしました");
		[Managed] public static TranslatableString UsedNonMethodFunc { get; } = new("#FUNCTIONが定義されていない関数({0}:{1}行目)を式中で呼び出そうとしました");
		[Managed] public static TranslatableString DeclaringDisable { get; } = new("\"{0}\"は#DISABLEが宣言されています");
		[Managed] public static TranslatableString VarNotDefinedThisFunc { get; } = new("変数\"{0}\"はこの関数中では定義されていません");
		[Managed] public static TranslatableString IllegalUseReservedWord { get; } = new("Emueraの予約語\"{0}\"が不正な使われ方をしています");
		[Managed] public static TranslatableString UseVarLikeFunc { get; } = new("変数名\"{0}\"が関数のように使われています");
		[Managed] public static TranslatableString UseFuncLikeVar { get; } = new("関数名\"{0}\"が変数のように使われています");
		[Managed] public static TranslatableString UnexpectedMacro { get; } = new("予期しないマクロ名\"{0}\"です");
		[Managed] public static TranslatableString UseInstructionLikeFunc { get; } = new("命令名\"{0}\"が関数のように使われています");
		[Managed] public static TranslatableString UseInstructionLikeVar { get; } = new("命令名\"{0}\"が変数のように使われています");
		[Managed] public static TranslatableString CanNotInterpreted { get; } = new("\"{0}\"は解釈できない識別子です");
		[Managed] public static TranslatableString AbnormalFirstOperand { get; } = new("三項演算子\\@の第一オペランドが異常です");
		[Managed] public static TranslatableString EmptyBrace { get; } = new("{{}}の中に式が存在しません");
		[Managed] public static TranslatableString EmptyPer { get; } = new("%%の中に式が存在しません");
		[Managed] public static TranslatableString NotSpecifiedLR { get; } = new("','の後にRIGHT又はLEFTがありません");
		[Managed] public static TranslatableString OtherThanLR { get; } = new("','の後にRIGHT又はLEFT以外の単語があります");
		[Managed] public static TranslatableString ExtraCharacterLR { get; } = new("RIGHT又はLEFTの後に余分な文字があります");
		[Managed] public static TranslatableString IsNotNumericBrace { get; } = new("{{}}の中の式が数式ではありません");
		[Managed] public static TranslatableString IsNotStringPer { get; } = new("%%の中の式が文字列式ではありません");
		[Managed] public static TranslatableString OoRForcekanaArg { get; } = new("命令FORCEKANAの引数が指定可能な範囲(0～3)を超えています");
		[Managed] public static TranslatableString MaxBarNotPositive { get; } = new("BARの最大値が正の値ではありません");
		[Managed] public static TranslatableString BarNotPositive { get; } = new("BARの長さが正の値ではありません");
		[Managed] public static TranslatableString TooLongBar { get; } = new("BARが長すぎます");
		[Managed] public static TranslatableString NotCloseSBrackets { get; } = new("'['に対応する']'が見つかりません");
		[Managed] public static TranslatableString NotCloseBrackets { get; } = new("'('に対応する')'が見つかりません");
		[Managed] public static TranslatableString UnexpectedBrackets { get; } = new("構文解析中に予期しない')'を発見しました");
		[Managed] public static TranslatableString UnexpectedSBrackets { get; } = new("構文解析中に予期しない']'を発見しました");
		[Managed] public static TranslatableString CannotOmitFuncArg { get; } = new("関数定義の引数は省略できません");
		[Managed] public static TranslatableString NoExpressionAfterEqual { get; } = new("'='の後に式がありません");
		[Managed] public static TranslatableString DoesNotMatchEqual { get; } = new("'='の前後で型が一致しません");
		[Managed] public static TranslatableString CanNotInterpretedExpression { get; } = new("構文を式として解釈できません");
		[Managed] public static TranslatableString ExpressionResultIsNotNumeric { get; } = new("式の結果が数値ではありません");
		[Managed] public static TranslatableString EmptyStream { get; } = new("空のストリームを渡された");
		[Managed] public static TranslatableString SBracketsFuncNotImprement { get; } = new("[]を使った機能はまだ実装されていません");
		[Managed] public static TranslatableString ThrowFailed { get; } = new("エラー投げ損ねた");
		[Managed] public static TranslatableString NoOpAfterIs { get; } = new("ISキーワードの後に演算子がありません");
		[Managed] public static TranslatableString NotBinaryOpAfterThis { get; } = new("ISキーワードの後の演算子が2項演算子ではありません");
		[Managed] public static TranslatableString NothingAfterIs { get; } = new("ISキーワードの後に式がありません");
		[Managed] public static TranslatableString CanNotOmitCaseArg { get; } = new("CASEの引数は省略できません");
		[Managed] public static TranslatableString NoExpressionAfterTo { get; } = new("TOキーワードの後に式がありません");
		[Managed] public static TranslatableString DuplicateTo { get; } = new("TOキーワードが2度使われています");
		[Managed] public static TranslatableString DoesNotMatchTo { get; } = new("TOキーワードの前後の型が一致していません");
		[Managed] public static TranslatableString InvalidTo { get; } = new("TOキーワードはここでは使用できません");
		[Managed] public static TranslatableString InvalidIs { get; } = new("ISキーワードはここでは使用できません");
		[Managed] public static TranslatableString UnexpectedOpInVarArg { get; } = new("変数の引数の読み取り中に予期しない演算子を発見しました");
		[Managed] public static TranslatableString EqualInExpression { get; } = new("式中で代入演算子'='が使われています(等価比較には'=='を使用してください)");
		[Managed] public static TranslatableString ComparisonOpContinuous { get; } = new("（構文上の注意）比較演算子が連続しています。");
		[Managed] public static TranslatableString MissingQuestion { get; } = new("対応する'?'のない'#'です");
		[Managed] public static TranslatableString NoContainExpressionInBrackets { get; } = new("かっこ\"(\"～\")\"の中に式が含まれていません");
		[Managed] public static TranslatableString UnexpectedSymbol { get; } = new("構文解釈中に予期しない記号\"{0}\"を発見しました");
		[Managed] public static TranslatableString TernaryBinaryError { get; } = new("'?'と'#'の数が正しく対応していません");
		[Managed] public static TranslatableString FailedSolveMacro { get; } = new("マクロ解決失敗");
		[Managed] public static TranslatableString UnrecognizedSyntax { get; } = new("式が異常です");
		[Managed] public static TranslatableString MultipleUnaryOp { get; } = new("後置の単項演算子が複数存在しています");
		[Managed] public static TranslatableString DuplicateIncrementDecrement { get; } = new("インクリメント・デクリメントを前置・後置両方同時に使うことはできません");
		[Managed] public static TranslatableString InsufficientExpression { get; } = new("式の数が不足しています");
		[Managed] public static TranslatableString EmptyFramelist { get; } = new("totaltime > 0なのにFrameListが空");
		[Managed] public static TranslatableString OoRLasframe { get; } = new("SpriteAnime:最終フレームが範囲外");
		[Managed] public static TranslatableString SpriteTimeOut { get; } = new("SpriteAnime:時間外参照");
		[Managed] public static TranslatableString IncrementNonVar { get; } = new("変数以外をインクリメントすることはできません");
		[Managed] public static TranslatableString IncrementConst { get; } = new("変更できない変数をインクリメントすることはできません");

		[Managed] public static TranslatableString NumericType { get; } = new("数値型");
		[Managed] public static TranslatableString StringType { get; } = new("文字列型");
		[Managed] public static TranslatableString UnknownType { get; } = new("不定型");
		[Managed] public static TranslatableString RefType { get; } = new("参照型");
		[Managed] public static TranslatableString MultidimType { get; } = new("多次元型");
		[Managed] public static TranslatableString CharaType { get; } = new("キャラクター型");
		[Managed] public static TranslatableString CanNotAppliedUnaryOp { get; } = new("{0}に単項演算子\"{1}\"は適用できません");
		[Managed] public static TranslatableString CanNotAppliedBinaryOp { get; } = new("{0}と{1}の演算に二項演算子\"{2}\"は適用できません");

		[Managed] public static TranslatableString InvalidTernaryOp { get; } = new("三項演算子の使用法が不正です");
		[Managed] public static TranslatableString MultiplyNegativeToStr { get; } = new("文字列に負の値({0})を乗算しようとしました");
		[Managed] public static TranslatableString Multiply10kToStr { get; } = new("文字列に10000以上の値({0})を乗算しようとしました");
		[Managed] public static TranslatableString DivideByZero { get; } = new("0による除算が行なわれました");
		[Managed] public static TranslatableString XmlGetError { get; } = new("XML_GET関数:\"{0}\"の解析エラー:{1}");
		[Managed] public static TranslatableString XmlGetPathError { get; } = new("XML_GET関数:XPath\"{0}\"の解析エラー:{1}");
		[Managed] public static TranslatableString FirstArg { get; } = new("1番目の引数");
		[Managed] public static TranslatableString NotVarFunc { get; } = new("{0}関数:{1}が変数ではありません");
		[Managed] public static TranslatableString IsCharaVarFunc { get; } = new("{0}関数:{1}がキャラクタ変数です");
		[Managed] public static TranslatableString Not1DFuncArg { get; } = new("{0}関数:{1}番目の引数が一次元文字列配列ではありません");
		[Managed] public static TranslatableString NotDimVarFunc { get; } = new("{0}関数:{1}が配列変数ではありません");
		[Managed] public static TranslatableString AbnormalArray { get; } = new("異常な配列");
		[Managed] public static TranslatableString SetStrToInt { get; } = new("文字列型でない変数\"{0}\"に文字列型を代入しようとしました");
		[Managed] public static TranslatableString SetIntToStr { get; } = new("整数型でない変数\"{0}\"に整数値を代入しようとしました");
		[Managed] public static TranslatableString InvalidRegexArg { get; } = new("{0}関数: 第{1}引数が正規表現として不正です: {2}");
		[Managed] public static TranslatableString XmlParseError { get; } = new("{0}関数:\"{1}\"の解析エラー:{2}");
		[Managed] public static TranslatableString XmlXPathParseError { get; } = new("{0}関数:XPath\"{1}\"の解析エラー:{2}");
		[Managed] public static TranslatableString ReturnTypeDifferentOrNotImpelemnt { get; } = new("戻り値の型が違う or 未実装");
		[Managed] public static TranslatableString NotImplement { get; } = new("未実装");
		[Managed] public static TranslatableString EmptyRefFunc { get; } = new("何も参照していない関数参照\"{0}\"を呼び出しました");
		[Managed] public static TranslatableString RefFuncHasNotArg { get; } = new("引数のない関数参照\"{0}\"を呼び出しました");
		[Managed] public static TranslatableString AbnormalData { get; } = new("データ異常");
		[Managed] public static TranslatableString OoRSortKey { get; } = new("ソートキーが配列外を参照しています");
		[Managed] public static TranslatableString AbnormalVarDeclaration { get; } = new("異常な変数宣言");
		[Managed] public static TranslatableString AssignToConst { get; } = new("読み取り専用の変数\"{0}\"に代入しようとしました");
		[Managed] public static TranslatableString OoRCharaVar { get; } = new("キャラクタ配列変数\"{0}\"の第{1}引数({2})は配列の範囲外です");
		[Managed] public static TranslatableString OoRArrayShift { get; } = new("命令ARRAYSHIFTの第4引数({0})が配列\"{1}\"の範囲を超えています");
		[Managed] public static TranslatableString OoRArrayRemove { get; } = new("命令ARRAYREMOVEの第2引数({0})が配列\"{1}\"の範囲を超えています");
		[Managed] public static TranslatableString OoRArraySort { get; } = new("命令ARRAYSORTの第3引数({0})が配列\"{1}\"の範囲を超えています");
		[Managed] public static TranslatableString OoRCharaNum { get; } = new("存在しない登録キャラクタを参照しようとしました");
		[Managed] public static TranslatableString AddedUndefinedChara { get; } = new("定義していないキャラクタを作成しようとしました");
		[Managed] public static TranslatableString OoRDelChara { get; } = new("存在しない登録キャラクタ({0})を削除しようとしました");
		[Managed] public static TranslatableString DuplicateDelChara { get; } = new("同一の登録キャラクタ番号({0})が複数回指定されました");
		[Managed] public static TranslatableString NotExistFromCopyChara { get; } = new("コピー元のキャラクタが存在しません");
		[Managed] public static TranslatableString NotExistToCopyChara { get; } = new("コピー先のキャラクタが存在しません");
		[Managed] public static TranslatableString OoRSwapChara { get; } = new("存在しない登録キャラクタを入れ替えようとしました");
		[Managed] public static TranslatableString RefUndefinedChara { get; } = new("定義していないキャラクタを参照しようとしました");
		[Managed] public static TranslatableString OoRCstr { get; } = new("CSTRの参照可能範囲外を参照しました");
		[Managed] public static TranslatableString RefDoesNotExistData { get; } = new("存在しないデータを参照しようとしました");
		[Managed] public static TranslatableString RefOoR { get; } = new("参照可能範囲外を参照しました");
		[Managed] public static TranslatableString FailedCreateDataFolder { get; } = new("datフォルダーの作成に失敗しました");
		[Managed] public static TranslatableString NothingFileName { get; } = new("ファイル名が指定されていません");
		[Managed] public static TranslatableString InvalidFileName { get; } = new("ファイル名に不正な文字が含まれています");
		[Managed] public static TranslatableString DifferentGame { get; } = new("異なるゲームのセーブデータです");
		[Managed] public static TranslatableString DifferentVersion { get; } = new("セーブデータのバーションが異なります");
		[Managed] public static TranslatableString CorruptedSaveData { get; } = new("セーブデータが壊れています");
		[Managed] public static TranslatableString FailedToSaveData { get; } = new("セーブデータの書き込みに失敗しました");
		[Managed] public static TranslatableString LoadError { get; } = new("読み込み中にエラーが発生しました");
		[Managed] public static TranslatableString ErrorSavingGlobalData { get; } = new("グローバルデータの保存中にエラーが発生しました");
		[Managed] public static TranslatableString NotExistPath { get; } = new("存在しないパスを指定しました");
		[Managed] public static TranslatableString DelReadOnlyFile { get; } = new("指定されたファイル\"{0}\"は読み込み専用のため削除できません");
		[Managed] public static TranslatableString TooMany2DCharaVarArg { get; } = new("キャラクタ二次元配列変数\"{0}\"の引数が多すぎます");
		[Managed] public static TranslatableString TooMany1DCharaVarArg { get; } = new("キャラクタ配列変数\"{0}\"の引数が多すぎます");

		[Managed] public static TranslatableString TooManyCharaVarArg { get; } = new("キャラクタ変数\"{0}\"の引数が多すぎます");

		//[Managed] public static TranslatableString CanNotOmit2DCharaVarArg { get; } = new TranslatableString("キャラクタ二次元配列変数\"{0}\"の引数は省略できません");
		[Managed] public static TranslatableString CanNotOmit1DCharaVarArg1 { get; } = new("キャラクタ配列変数\"{0}\"の引数は省略できません");
		[Managed] public static TranslatableString CanNotOmit1DCharaVarArg2 { get; } = new("キャラクタ配列変数\"{0}\"の引数は省略できません(コンフィグにより禁止が選択されています)");
		[Managed] public static TranslatableString CanNotOmitCharaVarArg1 { get; } = new("キャラクタ変数\"{0}\"の引数は省略できません");
		[Managed] public static TranslatableString CanNotOmitCharaVarArg2 { get; } = new("キャラクタ変数\"{0}\"の引数は省略できません(コンフィグにより禁止が選択されています)");
		[Managed] public static TranslatableString CanNotOmit3DVarArg { get; } = new("三次元配列変数\"{0}\"の引数は省略できません");
		[Managed] public static TranslatableString CanNotOmit2DVarArg { get; } = new("二次元配列変数\"{0}\"の引数は省略できません");
		[Managed] public static TranslatableString TooMany2DVarArg { get; } = new("二次元配列変数\"{0}\"の引数が多すぎます");
		[Managed] public static TranslatableString TooMany1DVarArg { get; } = new("一次元変数\"{0}\"の引数が多すぎます");
		[Managed] public static TranslatableString OmittedRandArg { get; } = new("RANDの引数が省略されています");
		[Managed] public static TranslatableString RandArgIsZero { get; } = new("RANDの引数に0が与えられています");
		[Managed] public static TranslatableString ZeroDVarHasArg { get; } = new("配列でない変数\"{0}\"を引数付きで呼び出しています");
		[Managed] public static TranslatableString KeywordCanNotEmpty { get; } = new("キーワードを空にはできません");
		[Managed] public static TranslatableString AssignToVarOoR { get; } = new("配列変数\"{0}\"の要素数を超えて代入しようとしました");
		[Managed] public static TranslatableString MissingVarArg { get; } = new("変数\"{0}\"に必要な引数が不足しています");
		[Managed] public static TranslatableString CallStrAsInt { get; } = new("整数型でない変数\"{0}\"を整数型として呼び出しました");
		[Managed] public static TranslatableString CallIntAsStr { get; } = new("文字列型でない変数\"{0}\"を文字列型として呼び出しました");
		[Managed] public static TranslatableString CallNDStrAsInt { get; } = new("整数型配列でない変数\"{0}\"を整数型配列として呼び出しました");
		[Managed] public static TranslatableString CallNDIntAsStr { get; } = new("文字列型配列でない変数\"{0}\"を文字列型配列として呼び出しました");
		[Managed] public static TranslatableString GetSize0DVar { get; } = new("配列型でない変数\"{0}\"の長さを取得しようとしました");
		[Managed] public static TranslatableString CallCharaVarAsVar { get; } = new("キャラクタ変数\"{0}\"を非キャラ変数として呼び出しました");
		[Managed] public static TranslatableString CallVarAsCharaVar { get; } = new("非キャラクタ変数\"{0}\"をキャラ変数として呼び出しました");
		[Managed] public static TranslatableString GetSize0DCharaVar { get; } = new("配列型でないキャラクタ変数\"{0}\"の長さを取得しようとしました");
		[Managed] public static TranslatableString GetSizeCharaVarWithoutDim { get; } = new("{0}次元配列型のキャラ変数\"{1}\"の長さを次元を指定せずに取得しようとしました");
		[Managed] public static TranslatableString GetSizeCharaVarNonExistDim { get; } = new("配列型変数のキャラ変数\"{0}\"の存在しない次元の長さを取得しようとしました");
		[Managed] public static TranslatableString OoRCharaVarArg { get; } = new("キャラクタ配列変数\"{0}\"の第{1}引数({2})はキャラ登録番号または配列の範囲外です");
		[Managed] public static TranslatableString OoRInstructionArg { get; } = new("\"{0}\"命令の第{1}引数({2})は配列\"{3}\"の範囲外です");
		[Managed] public static TranslatableString GetSizeDimError { get; } = new("{0}次元配列型変数\"{1}\"の長さを取得しようとしました");
		[Managed] public static TranslatableString GetSizeNonExistDim { get; } = new("配列型変数\"{0}\"の存在しない次元の長さを取得しようとしました");
		[Managed] public static TranslatableString OoRVarArg { get; } = new("配列変数\"{0}\"の第{1}引数({2})は配列の範囲外です");
		[Managed] public static TranslatableString EmptyRefVar { get; } = new("参照型変数\"{0}\"は何も参照していません");
		[Managed] public static TranslatableString CanNotOmitRefToVar { get; } = new("参照先変数は省略できません");
		[Managed] public static TranslatableString CanNotRefPseudoVar { get; } = new("疑似変数は参照できません");
		[Managed] public static TranslatableString CanNotRefConstVar { get; } = new("定数は参照できません");
		[Managed] public static TranslatableString CanNotGlobalRefLocalVar { get; } = new("広域の参照変数はローカル変数を参照できません");
		[Managed] public static TranslatableString CanNotRefCharaVar { get; } = new("キャラ変数は参照できません");
		[Managed] public static TranslatableString CanNotRefDifferentType { get; } = new("型が異なる変数は参照できません");
		[Managed] public static TranslatableString CanNotRefDifferentDim { get; } = new("次元数が異なる変数は参照できません");
		[Managed] public static TranslatableString AssignToPseudoVar { get; } = new("擬似変数\"{0}\"に代入しようとしました");
		[Managed] public static TranslatableString GetSizePseudoVar { get; } = new("擬似変数\"{0}\"の長さを取得しようとしました");
		[Managed] public static TranslatableString GetDimPseudoVar { get; } = new("擬似変数\"{0}\"の配列を取得しようとしました");
		[Managed] public static TranslatableString RandArgIsNegative { get; } = new("RANDの引数に0以下の値({0})が指定されました");
		[Managed] public static TranslatableString SpriteNameAlreadyUsed { get; } = new("同名のリソースがすでに作成されています:{0}");
		[Managed] public static TranslatableString NotDeclaredAnimationSpriteSize { get; } = new("アニメーションスプライトのサイズが宣言されていません");
		[Managed] public static TranslatableString InvalidAnimationSpriteSize { get; } = new("アニメーションスプライトのサイズの指定が適切ではありません");
		[Managed] public static TranslatableString MissingSecondArgumentExtension { get; } = new("第二引数に拡張子がありません:{0}");
		[Managed] public static TranslatableString NotExistImageFile { get; } = new("指定された画像ファイルが見つかりませんでした:{0}");
		[Managed] public static TranslatableString FailedLoadFile { get; } = new("指定されたファイルの読み込みに失敗しました:{0}");
		[Managed] public static TranslatableString TooLargeImageFile { get; } = new("指定された画像ファイルの大きさが大きすぎます(幅及び高さを{0}px以下にすることを強く推奨します):{1}");
		[Managed] public static TranslatableString FailedCreateResource { get; } = new("画像リソースの作成に失敗しました:{0}");
		[Managed] public static TranslatableString SpriteCreateFromFailedResource { get; } = new("作成に失敗したリソースを元にスプライトを作成しようとしました:{0}");
		[Managed] public static TranslatableString SpriteSizeIsNegatibe { get; } = new("スプライトの高さ又は幅には正の値のみ指定できます:{0}");
		[Managed] public static TranslatableString OoRParentImage { get; } = new("親画像の範囲外を参照しています:{0}");
		[Managed] public static TranslatableString FrameTimeIsNegative { get; } = new("フレーム表示時間には正の値のみ指定できます:{0}");
		[Managed] public static TranslatableString FailedAddSpriteFrame { get; } = new("アニメーションスプライトのフレームの追加に失敗しました:{0}");
		[Managed] public static TranslatableString InvalidConfigName { get; } = new("文字列\"{0}\"は適切なコンフィグ名ではありません");
		[Managed] public static TranslatableString NotAllowGetConfigValue { get; } = new("コンフィグ文字列\"{0}\"の値の取得は許可されていません");

		[Managed]
		public static TranslatableString UseArgVarInHasNotArgFunc { get; } =
			new("関数宣言に引数変数\"{0}\"が使われていない関数中で\"{0}\"が使われています(関数の引数以外の用途に使うことは推奨されません。代わりに#DIMの使用を検討してください)");

		[Managed]
		public static TranslatableString UseArgVarInSystemFunc { get; } =
			new("システム関数\"{0}\"中で\"{1}\"が使われています(関数の引数以外の用途に使うことは推奨されません。代わりに#DIMの使用を検討してください)");

		[Managed] public static TranslatableString FailedOpenFile { get; } = new("{0}のオープンに失敗しました");

		//[Managed] public static TranslatableString LoadingFile { get; } = new TranslatableString("{0}読み込み中・・・");//こいつはエラーメッセージじゃないけどここに置いておく
		[Managed] public static TranslatableString UnexpectedError { get; } = new("予期しないエラーが発生しました");
		[Managed] public static TranslatableString MissingComma { get; } = new("\",\"が必要です");
		[Managed] public static TranslatableString CanNotInterpretVarName { get; } = new("{0}つ目の値を変数名として認識できません");
		[Managed] public static TranslatableString CanNotChange0DVarSize { get; } = new("配列変数でない変数\"{0}\"のサイズを変更できません");
		[Managed] public static TranslatableString CanNotChangeVarSize { get; } = new("{0}のサイズは変更できません");
		[Managed] public static TranslatableString ArrayLengthIs0 { get; } = new("配列長に0は指定できません（変数を使用禁止にするには配列長に負の値を指定してください）");
		[Managed] public static TranslatableString CanNotDisableVarArrayLengthIsNegative { get; } = new("使用禁止にできない変数に対して負の配列長が指定されています");
		[Managed] public static TranslatableString IgnoreNDData { get; } = new("{0}次元配列のサイズ指定に不必要なデータは無視されます");
		[Managed] public static TranslatableString LocalVarSizeCanNotLessThan1 { get; } = new("ローカル変数のサイズを1未満にはできません");
		[Managed] public static TranslatableString InternalVarSizeCanNotLessThan100 { get; } = new("ローカル変数でない一次元配列のサイズを100未満にはできません");
		[Managed] public static TranslatableString OneDVarSizeCanNotGreaterThan1M { get; } = new("一次元配列のサイズを1000000より大きくすることはできません");
		[Managed] public static TranslatableString VarSizeCanNotLessThan1 { get; } = new("配列サイズを1未満にはできません");
		[Managed] public static TranslatableString VarSizeCanNotGreaterThan1M { get; } = new("配列サイズを1000000より大きくすることはできません");
		[Managed] public static TranslatableString MissingVarSizeArg { get; } = new("{0}次元配列のサイズ指定には{0}つの数値が必要です");
		[Managed] public static TranslatableString VarSizeLimitIs1M { get; } = new("{0}次元配列の要素数は最大で100万個までです");
		[Managed] public static TranslatableString VarSizeAlreadyDefined { get; } = new("{0}の要素数は既に定義されています（上書きします）");
		[Managed] public static TranslatableString DifferentVarProhibitSetting { get; } = new("\"{0}\"と\"{1}\"の禁止設定が異なります（使用禁止を解除します）");
		[Managed] public static TranslatableString DifferentVarSize { get; } = new("\"{0}\"と\"{1}\"の要素数が異なります（大きい方に合わせます）");
		[Managed] public static TranslatableString InappropriatePalamJuelPalamname { get; } = new("PALAMとJUELとPALAMNAMEの要素数が不適切です");
		[Managed] public static TranslatableString PalamnameSizeLessThanJuelSize { get; } = new("PALAMNAMEの要素数がJUELより少なくなっています（JUELに合わせます）");

		[Managed]
		public static TranslatableString DuplicateCharaDefine1 { get; } =
			new("番号{0}のキャラが{1}回定義されています(SPキャラとして定義するには互換性オプション「SPキャラを使用する」をONにしてください)");

		[Managed] public static TranslatableString DuplicateCharaDefine2 { get; } = new("番号{0}のキャラが{1}回定義されています");
		[Managed] public static TranslatableString StartedComma { get; } = new("\",\"で始まっています");
		[Managed] public static TranslatableString CharaNoDefinedTwice { get; } = new("番号が二重に定義されました");
		[Managed] public static TranslatableString CanNotConvertToInt { get; } = new("\"{0}\"を整数値に変換できません");
		[Managed] public static TranslatableString StartedDataBeforeCharaNo { get; } = new("番号が定義される前に他のデータが始まりました");
		[Managed] public static TranslatableString ProgramError { get; } = new("プログラムミス");
		[Managed] public static TranslatableString IsProhibitedVar { get; } = new("\"{0}\"は禁止設定された変数です");
		[Managed] public static TranslatableString OoRArray { get; } = new("{0}は配列の範囲外です");
		[Managed] public static TranslatableString MissingSecondIdentifier { get; } = new("二つ目の識別子がありません");
		[Managed] public static TranslatableString MissingThirdIdentifier { get; } = new("三つ目の識別子がありません");
		[Managed] public static TranslatableString VarKeyAreadyDefined { get; } = new("\"{0}\"の\"{1}\"番目の要素は既に定義されています(上書きします)");
		[Managed] public static TranslatableString FirstValueCanNotConvertToInt { get; } = new("一つ目の値を整数値に変換できません");
		[Managed] public static TranslatableString ProhibitedArrayName { get; } = new("禁止設定された名前配列です");
		[Managed] public static TranslatableString CanNotReadAmountOfMoney { get; } = new("金額が読み取れません");
		[Managed] public static TranslatableString SaveCodeIs0 { get; } = new("コード:0のセーブデータはいかなるコードのスクリプトからも読めるデータとして扱われます");
		[Managed] public static TranslatableString CanNotReadVersion { get; } = new("バージョン指定を読み取れなかったので処理を省略します");
		[Managed] public static TranslatableString RequireLaterEmuera { get; } = new("このバリアント動作させるにはVer.{0}以降のバージョンのEmueraが必要です");
		[Managed] public static TranslatableString SomethingErrorInGamebase { get; } = new("GAMEBASE.CSVの読み込み中にエラーが発生したため、読みこみを中断します");
		[Managed] public static TranslatableString Instruction { get; } = new("命令:");
		[Managed] public static TranslatableString MissingArg { get; } = new("引数が設定されていません");
		[Managed] public static TranslatableString NotEnoughArguments { get; } = new("引数が足りません");
		[Managed] public static TranslatableString TooManyArg { get; } = new("引数が多すぎます");
		[Managed] public static TranslatableString CanNotRecognizeArg { get; } = new("第{0}引数を認識できません");
		[Managed] public static TranslatableString IncorrectArg { get; } = new("第{0}引数の型が正しくありません");
		[Managed] public static TranslatableString ArgIsNotVariable { get; } = new("第{0}引数に変数以外を指定することはできません");
		[Managed] public static TranslatableString ArgIsConst { get; } = new("第{0}引数に変更できない変数を指定することはできません");
		[Managed] public static TranslatableString AbnormalSpecification { get; } = new("異常な指定");
		[Managed] public static TranslatableString CanNotOmitArg { get; } = new("第{0}引数を省略することはできません");
		[Managed] public static TranslatableString DifferentArgsCount { get; } = new("引数の数が正しくありません");
		[Managed] public static TranslatableString ArgIsNotRealNumber { get; } = new("第{0}引数が実数値ではありません（常に0と解釈されます）");
		[Managed] public static TranslatableString WrongFormat { get; } = new("書式が間違っています");
		[Managed] public static TranslatableString ArgIsStrVar { get; } = new("第{0}引数を文字列型にすることはできません");
		[Managed] public static TranslatableString MissingArgAfterComma { get; } = new("\',\'の後ろに引数がありません。");
		[Managed] public static TranslatableString ArgIsNotRequired { get; } = new("引数は不要です");
		[Managed] public static TranslatableString TransparentUnsupported { get; } = new("無色透明(Transparent)は色として指定できません");
		[Managed] public static TranslatableString InvalidColorName { get; } = new("指定された色名\"{0}\"は無効な色名です");
		[Managed] public static TranslatableString ArgIsNotArrayVar { get; } = new("第{0}引数に配列でない変数を指定することはできません");
		[Managed] public static TranslatableString ExtraCharacterAfterArg { get; } = new("引数の後に余分な文字があります");
		[Managed] public static TranslatableString ArgIsNotCharaVar { get; } = new("第{0}引数はキャラクタ変数でなければなりません");
		[Managed] public static TranslatableString ArgIsNot1DVar { get; } = new("第{0}引数に１次元配列もしくは配列型キャラクタ変数以外を指定することはできません");
		[Managed] public static TranslatableString IsNotForwardBack { get; } = new("第{0}引数にソート方法指定子（FORWARD or BACK）以外が指定されています");
		[Managed] public static TranslatableString ArgIsNotNumber { get; } = new("第{0}引数が数値ではありません");
		[Managed] public static TranslatableString NotSpecifiedFuncName { get; } = new("関数名が指定されていません");
		[Managed] public static TranslatableString CanNotReadLeft { get; } = new("代入文の左辺の読み取りに失敗しました");
		[Managed] public static TranslatableString LeftHasExtraComma { get; } = new("代入文の左辺に余分な','があります");
		[Managed] public static TranslatableString LeftIsNotVar { get; } = new("代入文の左辺に変数以外を指定することはできません");
		[Managed] public static TranslatableString LeftIsConst { get; } = new("代入文の左辺に変更できない変数を指定することはできません");
		[Managed] public static TranslatableString InvalidOpWithInt { get; } = new("整数型の代入に演算子\"{0}\"は使用できません");
		[Managed] public static TranslatableString InvalidOpWithIncrement { get; } = new("インクリメント行でインクリメント以外の処理が定義されています");
		[Managed] public static TranslatableString InvalidOpWithDecrement { get; } = new("デクリメント行でデクリメント以外の処理が定義されています");
		[Managed] public static TranslatableString CanNotReadRight { get; } = new("代入文の右辺の読み取りに失敗しました");
		[Managed] public static TranslatableString CanNotContainMultipleValue { get; } = new("複合代入演算では右辺に複数の値を含めることはできません");
		[Managed] public static TranslatableString CanNotOmitRight { get; } = new("代入式の右辺の値は省略できません");
		[Managed] public static TranslatableString CanNotAssignStrToInt { get; } = new("数値型変数に文字列は代入できません");
		[Managed] public static TranslatableString StrAssignIsPrihibited { get; } = new("文字列代入は禁止されています（'=を用いるかコンフィグオプションを変えてください)");
		[Managed] public static TranslatableString CanNotAssignIntToStr { get; } = new("文字列変数に数値型は代入できません");
		[Managed] public static TranslatableString RightHasExtraComma { get; } = new("代入文の右辺に余分な','があります");
		[Managed] public static TranslatableString InvalidAssignmentOp { get; } = new("代入式に使用できない演算子が使われました");
		[Managed] public static TranslatableString IgnoreArgBecauseNotInt { get; } = new("第2引数は整数型ではないため、無視されます");
		[Managed] public static TranslatableString OmittedArg1 { get; } = new("省略できない引数が省略されています。Emueraは0を補います");
		[Managed] public static TranslatableString OmittedArg2 { get; } = new("省略できない引数が省略されています。Emueraは0を補いますがeramakerの動作は不定です");
		[Managed] public static TranslatableString CanNotUseRepeat { get; } = new("COUNTが使用禁止変数になっているため、REPEATは使用できません");
		[Managed] public static TranslatableString RepeatCountLessthan0 { get; } = new("0回以下のREPEATです。(eramakerではエラーになります)");
		[Managed] public static TranslatableString ArgLessThan0 { get; } = new("引数に0以下の値が渡されています(この行は何もしません)");
		[Managed] public static TranslatableString ArgIsNegativeValue { get; } = new("引数に負の値が渡されています(結果は不定です)");
		[Managed] public static TranslatableString ReturnArgIsVar { get; } = new("RETURNの引数に変数が渡されています(eramaker：常に0を返します)");
		[Managed] public static TranslatableString ReturnArgIsFormula { get; } = new("RETURNの引数に数式が渡されています(eramaker：Emueraとは異なる値を返します)");
		[Managed] public static TranslatableString ArgIsFormula { get; } = new("\"{0}\"の引数に複数の値が与えられています(eramaker：非対応です)");
		[Managed] public static TranslatableString CharaVarCanNotSpecifiedArg { get; } = new("第{0}引数にキャラクタ変数を指定することはできません");
		[Managed] public static TranslatableString DifferentArgType { get; } = new("第{0}引数の型が違います");
		[Managed] public static TranslatableString ArgIsOoRBit { get; } = new("第{0}引数({1})がビット範囲(0～63)を超えています");
		[Managed] public static TranslatableString SpecifiedConst { get; } = new("値を変更できない変数\"{0}\"が指定されました");
		[Managed] public static TranslatableString CanNotSetthirdLaterArg { get; } = new("対象となる変数\"{0}\"の要素を省略する場合には第3引数以降を設定できません");
		[Managed] public static TranslatableString IgnoreThirdLaterArg { get; } = new("第３引数以降は1次元配列以外では無視されます");
		[Managed] public static TranslatableString NotMatchTwoArg { get; } = new("2つの引数の型が一致していません");
		[Managed] public static TranslatableString ArgIs2DVar { get; } = new("第１引数に二次元配列の変数を指定することはできません");
		[Managed] public static TranslatableString IgnoreFourthLaterArg { get; } = new("第４引数以降は1次元配列以外では無視されます");
		[Managed] public static TranslatableString InvalidSetcolorArgCount { get; } = new("SETCOLORの引数の数が不正です(SETCOLORの引数は1個もしくは3個です)");
		[Managed] public static TranslatableString ArgIsRequiredNonCharaArrayVar { get; } = new("第{0}引数は非キャラ型の1次元配列変数でなければなりません");
		[Managed] public static TranslatableString NotMatchFirstAndThirdVar { get; } = new("第１引数と第３引数の型が違います");
		[Managed] public static TranslatableString CanNotSaveCharaVar { get; } = new("キャラクタ変数\"{0}\"はセーブできません(キャラクタ変数のSAVEにはSAVECHARAを使用します)");
		[Managed] public static TranslatableString CanNotSavePrivVar { get; } = new("プライベート変数\"{0}\"はセーブできません");
		[Managed] public static TranslatableString CanNotSaveLocalVar { get; } = new("ローカル変数\"{0}\"はセーブできません");
		[Managed] public static TranslatableString CanNotSaveConstVar { get; } = new("値を変更できない変数はセーブできません");
		[Managed] public static TranslatableString CanNotSavePseudoVar { get; } = new("疑似変数はセーブできません");
		[Managed] public static TranslatableString CanNotSaveRefVar { get; } = new("参照型変数はセーブできません");
		[Managed] public static TranslatableString DuplicateVarSave { get; } = new("変数\"{0}\"を二度以上保存しようとしています");
		[Managed] public static TranslatableString NotPositiveCharaNo { get; } = new("キャラ登録番号は正の値でなければなりません");
		[Managed] public static TranslatableString CharaNoOverInt32 { get; } = new("キャラ登録番号が32bit符号付整数の上限を超えています");
		[Managed] public static TranslatableString DuplicateCharaSave { get; } = new("キャラ登録番号\"{0}\"を二度以上保存しようとしています");
		[Managed] public static TranslatableString ArgIsNotRef { get; } = new("第{0}引数は関数参照か参照型変数でなければなりません");
		[Managed] public static TranslatableString NotDefinedUserFunc { get; } = new("式中関数\"{0}\"が見つかりません");
		[Managed] public static TranslatableString CanNotRefFunc { get; } = new("#FUNCTION(S)属性を持たない関数\"{0}\"は参照できません");
		[Managed] public static TranslatableString NotDefinedVar { get; } = new("変数\"{0}\"が見つかりません");
		[Managed] public static TranslatableString ArraycopyArgIsNotDefined { get; } = new("ARRAYCOPY命令の第{0}引数\"{1}\"は変数名として存在しません");
		[Managed] public static TranslatableString ArraycopyArgIsNotArray { get; } = new("ARRAYCOPY命令の第{0}引数\"{1}\"は配列変数ではありません");
		[Managed] public static TranslatableString ArraycopyArgIsCharaVar { get; } = new("ARRAYCOPY命令の第{0}引数\"{1}\"はキャラクタ変数です（対応していません）");
		[Managed] public static TranslatableString ArraycopyArgIsConst { get; } = new("ARRAYCOPY命令の第{0}引数\"{1}\"は値を変更できない変数です");
		[Managed] public static TranslatableString DifferentArraycopyArgsDim { get; } = new("ARRAYCOPY命令の2つの引数の次元が異なります");
		[Managed] public static TranslatableString DifferentArraycopyArgsType { get; } = new("ARRAYCOPY命令の２つの配列変数の型が一致していません");
		[Managed] public static TranslatableString MissingArgAfterColon { get; } = new("変数の:の後に引数がありません");
		[Managed] public static TranslatableString AbnormalPrint { get; } = new("PRINT異常");
		[Managed] public static TranslatableString AbnormalPrintdata { get; } = new("PRINTDATA異常");
		[Managed] public static TranslatableString InvalidArg { get; } = new("引数が正しくありません");
		[Managed] public static TranslatableString NotDefinedFunc { get; } = new("指定された関数名\"@{0}\"は存在しません");
		[Managed] public static TranslatableString SPCharaConfigIsOff { get; } = new("SPキャラ関係の機能は標準では使用できません(互換性オプション「SPキャラを使用する」をONにしてください)");
		[Managed] public static TranslatableString OoRCvarsetArg { get; } = new("命令CVARSETの第{0}引数({1})がキャラクタの範囲外です");
		[Managed] public static TranslatableString CvarsetArgIsNotCharaVar { get; } = new("命令CVARSETにキャラクタ変数でない変数\"{0}\"が渡されました");
		[Managed] public static TranslatableString OoRSavecharaArg { get; } = new("SAVECHARAの第{0}引数の値がキャラ登録番号の範囲を超えています");
		[Managed] public static TranslatableString DuplicateCharaNo { get; } = new("同一のキャラ登録番号({0})が複数回指定されました");
		[Managed] public static TranslatableString ArgIsOoRColorCode { get; } = new("第{0}引数が色を表す整数の範囲外です");
		[Managed] public static TranslatableString ArgIsOoR { get; } = new("引数の値が適切な範囲外です");
		[Managed] public static TranslatableString AwaitArgIsNegative { get; } = new("AWAIT命令:負の値({0})が指定されました");
		[Managed] public static TranslatableString AwaitArgIsOver10Seconds { get; } = new("AWAIT命令:10秒以上の待機時間({0}ms)が指定されました");
		[Managed] public static TranslatableString CanNotUseInstructionInfunc { get; } = new("\"@{0}\"中で{1}命令を実行することはできません");
		[Managed] public static TranslatableString NothingAfterSif { get; } = new("SIF文の次の行がありません");
		[Managed] public static TranslatableString FuncCanNotAfterSif { get; } = new("SIF文の次の行を\"{0}\"文にすることはできません");
		[Managed] public static TranslatableString LabelCanNotAfterSif { get; } = new("SIF文の次の行をラベル行にすることはできません");
		[Managed] public static TranslatableString EmptyAfterSif { get; } = new("SIF文の次の行が空行またはコメント行です(eramaker:SIF文は意味を失います)");
		[Managed] public static TranslatableString AbnormalContinue { get; } = new("異常なCONTINUE");
		[Managed] public static TranslatableString CanNotUseReturnf { get; } = new("RETURNFは#FUNCTION(S)以外では使用できません");
		[Managed] public static TranslatableString ReturnfStrInIntFunc { get; } = new("#FUNCTIONで始まる関数の戻り値に文字列型が指定されました");
		[Managed] public static TranslatableString ReturnfIntInStrFunc { get; } = new("#FUCNTIONSで始まる関数の戻り値に数値型が指定されました");
		[Managed] public static TranslatableString CanNotUseCallevent { get; } = new("EVENT関数中にCALLEVENT命令は使用できません");
		[Managed] public static TranslatableString NotDefinedLabelName { get; } = new("指定されたラベル名\"${0}\"は現在の関数内に存在しません");
		[Managed] public static TranslatableString InvalidLabelName { get; } = new("指定されたラベル名\"${0}\"は無効な$ラベル行です");
		[Managed] public static TranslatableString NotStartedSharpLineInHeader { get; } = new("ヘッダーの中に#で始まらない行があります");
		[Managed] public static TranslatableString CanNotInterpretSharpLine { get; } = new("解釈できない#行です");
		[Managed] public static TranslatableString UnknownPreprocessorInSharpLine { get; } = new("\"#{0}\"は解釈できないプリプロセッサです");
		[Managed] public static TranslatableString MissingReplacementSource { get; } = new("置換元の識別子がありません");
		[Managed] public static TranslatableString FuncMacroArgIs0 { get; } = new("関数型マクロの引数を0個にすることはできません");
		[Managed] public static TranslatableString WrongFormatReplacementSource { get; } = new("置換元の引数指定の書式が間違っています");
		[Managed] public static TranslatableString DuplicateCharacterReplcaementSource { get; } = new("置換元の引数に同じ文字が2回以上使われています");
		[Managed] public static TranslatableString MissingSubstitution { get; } = new("置換先の式がありません");
		[Managed] public static TranslatableString CanNotDeclaredFuncMacro { get; } = new("関数型マクロは宣言できません");
		[Managed] public static TranslatableString UnexpectedErrorFrom { get; } = new("予期しないエラーが発生しました:{0}");
		[Managed] public static TranslatableString HasTooManyArg { get; } = new("\"{0}\"に余分な引数があります");
		[Managed] public static TranslatableString DuplicateSkipstart { get; } = new("[SKIPSTART]が重複して使用されています");
		[Managed] public static TranslatableString MissingArguments { get; } = new("\"{0}\"に引数がありません");
		[Managed] public static TranslatableString IsInvalid { get; } = new("不適切な{0}です");
		[Managed] public static TranslatableString UnexpectedSkipend { get; } = new("[SKIPSTART]と対応しない[SKIPEND]です");
		[Managed] public static TranslatableString UnexpectedMacroEndif { get; } = new("対応する[IF]のない[ENDIF]です");
		[Managed] public static TranslatableString UnrecognizedPreprosessor { get; } = new("認識できないプリプロセッサです");
		[Managed] public static TranslatableString TheresNo { get; } = new("[{0}]がありません");
		[Managed] public static TranslatableString InvalidSBrackets { get; } = new("[]の使い方が不正です");
		[Managed] public static TranslatableString IgnoreAfterPreprosessor { get; } = new("[{0}]の後ろは無視されます。");
		[Managed] public static TranslatableString InvalidSharp { get; } = new("関数宣言の直後以外で#行が使われています");
		[Managed] public static TranslatableString FuncIsAlreadyDefined { get; } = new("関数\"@{0}\"は既に定義({1}の{2}行目)されています");
		[Managed] public static TranslatableString LabelIsAlreadyDefined { get; } = new("ラベル名\"${0}\"は既に同じ関数内({1}の{2}行目)で使用されています");
		[Managed] public static TranslatableString LineBeforeFunc { get; } = new("関数が定義されるより前に行があります");
		[Managed] public static TranslatableString FuncArgError { get; } = new("関数\"@{0}\"の引数のエラー:{1}");
		[Managed] public static TranslatableString CalledFailedFunc { get; } = new("ロード時に解析に失敗した関数が呼び出されました");
		[Managed] public static TranslatableString EventFuncHasArg { get; } = new("イベント関数\"@{0}\"に引数は設定できません");
		[Managed] public static TranslatableString SystemFuncHasArg { get; } = new("システム関数\"@{0}\"に引数は設定できません");
		[Managed] public static TranslatableString WrongArgFormat { get; } = new("引数の書式が間違っています");
		[Managed] public static TranslatableString CanNotEmptyFuncSBrackets { get; } = new("関数定義の[]内の引数は空にできません");
		[Managed] public static TranslatableString CanNotOmitFuncDefineArg { get; } = new("関数定義の引数は省略できません");
		[Managed] public static TranslatableString FuncDefineArgOnlyConst { get; } = new("関数定義の[]内の引数は定数のみ指定できます");
		[Managed] public static TranslatableString ArgCanOnlyAssignableVar { get; } = new("関数定義の引数には代入可能な変数を指定してください");
		[Managed] public static TranslatableString ArgHasNotSubscript { get; } = new("関数定義の参照型でない引数\"{0}\"に添え字が指定されていません");
		[Managed] public static TranslatableString ArgSubscriptOnlyConst { get; } = new("関数定義の引数の添え字には定数を指定してください");
		[Managed] public static TranslatableString DuplicateArg { get; } = new("第{0}引数\"{1}\"はすでに第{2}引数として宣言されています");
		[Managed] public static TranslatableString ArgCanOnlyConst { get; } = new("引数の初期値には定数のみを指定できます");
		[Managed] public static TranslatableString ArgCanOnlyPrivVar { get; } = new("引数の初期値を定義できるのは\"ARG\"、\"ARGS\"またはプライベート変数のみです");
		[Managed] public static TranslatableString RefArgCanNotInitialize { get; } = new("参照渡しの引数に初期値は定義できません");
		[Managed] public static TranslatableString NotMatchTypeArgAndInitialValue { get; } = new("引数の型と初期値の型が一致していません");
		[Managed] public static TranslatableString BeNotFuncCheckBecauseUseCallform { get; } = new("CALLFORM系命令が使われたため、呼び出されない関数のチェックは行われません。");
		[Managed] public static TranslatableString FuncNeverCalled { get; } = new("関数\"@{0}\"は定義されていますが一度も呼び出されません");
		[Managed] public static TranslatableString UndefinedFunctions { get; } = new("・定義が見つからなかった関数: 他のファイルで定義されている場合はこの警告は無視できます");
		[Managed] public static TranslatableString GeneralFunc { get; } = new("　○一般関数:");
		[Managed] public static TranslatableString Occurrences { get; } = new("回");
		[Managed] public static TranslatableString SentenceFunc { get; } = new("　○文中関数:");
		[Managed] public static TranslatableString IgnoredFuncNeverCalled { get; } = new("警告Lv1:定義された関数が一度も呼び出されていない事に関する警告を{0}件無視しました");
		[Managed] public static TranslatableString CalledIgnoredFunction { get; } = new("呼び出されないはずの関数が呼ばれた");
		[Managed] public static TranslatableString IgnoredUndefinedFuncCall { get; } = new("警告Lv2:定義されていない関数を呼び出した事に関する警告を{0}件無視しました");
		[Managed] public static TranslatableString TotalFunc { get; } = new("非コメント行数:{0}, 全関数合計:{1}, 被呼出関数合計:{2}");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn1 { get; } = new("＊＊＊＊＊警告＊＊＊＊＊");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn2 { get; } = new("  システム関数\"{0}\"がユーザー定義関数によって上書きされています");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn3 { get; } = new(" 上記の関数を利用するスクリプトは意図通りに動かない可能性があります");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn4 { get; } = new("  ※この警告は該当する式中関数を利用しているEmuera専用スクリプト向けの警告です。");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn5 { get; } = new("  eramaker用のスクリプトの動作には影響しません。");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn6 { get; } = new("  今後この警告が不要ならばコンフィグの「システム関数が上書きされたとき警告を表示する」をOFFにして下さい。");
		[Managed] public static TranslatableString OverWriteSystemFuncWarn7 { get; } = new("＊＊＊＊＊＊＊＊＊＊＊＊");
		[Managed] public static TranslatableString FuncAnalysisError { get; } = new("\"@{0}\"の解析中にエラー:{1}");
		[Managed] public static TranslatableString CanNotUseInUserFunc { get; } = new("\"{0}\"命令は#FUNCTION中で使うことはできません");
		[Managed] public static TranslatableString CanNotLabelDefineInSyntax { get; } = new("\"{0}\"構文中に$ラベルを定義することはできません");
		[Managed] public static TranslatableString InvalidInstructionInSyntax { get; } = new("\"{0}\"構文に使用できない命令\"{1}\"が含まれています");
		[Managed] public static TranslatableString OutsideSelectcase { get; } = new("SELECTCASE構文の分岐の外に命令\"{0}\"が含まれています");
		[Managed] public static TranslatableString NestedRepeat { get; } = new("REPEAT文が入れ子にされています（無限ループの恐れがあります）");
		[Managed] public static TranslatableString RepeatInsideFor { get; } = new("カウンタ変数にCOUNT:{0}を用いたFOR文の中でREPEATが呼び出されています（無限ループの恐れがあります）");
		[Managed] public static TranslatableString InvalidLoopInstruction { get; } = new("REPEAT, FOR, WHILE, DOの中以外で\"{0}\"文が使われました");
		[Managed] public static TranslatableString InvalidElse { get; } = new("IF～ENDIFの外で\"{0}\"文が使われました");
		[Managed] public static TranslatableString InvalidElseAfterElse { get; } = new("ELSE文より後で\"{0}\"文が使われました");
		[Managed] public static TranslatableString UnexpectedEndif { get; } = new("対応するIFの無いENDIF文です");
		[Managed] public static TranslatableString InstructionNotClosed { get; } = new("{0}文に対応する{1}がない状態で{2}文に到達しました");
		[Managed] public static TranslatableString InvalidCaseAfterCaseelse { get; } = new("CASEELSE文より後で\"{0}\"文が使われました");
		[Managed] public static TranslatableString UnexpectedEndselect { get; } = new("対応するSELECTCASEの無いENDSELECT文です");
		[Managed] public static TranslatableString NotMatchCaseTypeAndSelectcaseType { get; } = new("CASEの引数の型がSELECTCASEと一致しません");
		[Managed] public static TranslatableString MissingCorresponding { get; } = new("対応する\"{0}\"の無い\"{1}\"文です");
		[Managed] public static TranslatableString MissingTryc { get; } = new("対応するTRYC系命令がありません");
		[Managed] public static TranslatableString UnexpectedEndcatch { get; } = new("対応するCATCHのないENDCATCHです");
		[Managed] public static TranslatableString NestedPrintdata { get; } = new("PRINTDATA系命令が入れ子にされています");
		[Managed] public static TranslatableString StrdataInsidePrintdata { get; } = new("PRINTDATA系命令の中にSTRDATA系命令が含まれています");
		[Managed] public static TranslatableString NestedStrdata { get; } = new("STRDATA命令が入れ子にされています");
		[Managed] public static TranslatableString PrintdataInsideStrdata { get; } = new("STRDATA系命令の中にPRINTDATA系命令が含まれています");
		[Managed] public static TranslatableString UnexpectedDatalist { get; } = new("対応するPRINTDATA系命令のないDATALISTです");
		[Managed] public static TranslatableString UnexpectedEndlist { get; } = new("対応するDATALISTのないENDLISTです");
		[Managed] public static TranslatableString DatalistDataIsMissing { get; } = new("DATALIST命令に表示データが与えられていません（このDATALISTは空文字列を表示します）");
		[Managed] public static TranslatableString MissingPrintdata { get; } = new("対応するPRINTDATA系命令のない\"{0}\"です");
		[Managed] public static TranslatableString MissingPrintdataStrdata { get; } = new("対応するPRINTDATA系命令もしくはSTRDATAのない\"{0}\"です");
		[Managed] public static TranslatableString InstructionDataIsMissing { get; } = new("\"{0}\"命令に表示データがありません（この命令は無視されます）");
		[Managed] public static TranslatableString DatalistNotClosed { get; } = new("DATALISTが閉じられていません");
		[Managed] public static TranslatableString NestedTrycalllist { get; } = new("TRYCALLLIST系命令が入れ子にされています");
		[Managed] public static TranslatableString MissingTrycalllist { get; } = new("対応するTRYCALLLIST系命令のない\"{0}\"です");
		[Managed] public static TranslatableString InvalidInstructionInTrycalllist { get; } = new("TRYCALLLIST系命令中に無効な\"{0}\"が存在します");
		[Managed] public static TranslatableString TrygotolistToSBrackets { get; } = new("TRYGOTOLISTの呼び出し対象に[～～]が設定されています");
		[Managed] public static TranslatableString TrygotolistTargetHasArg { get; } = new("TRYGOTOLISTの呼び出し対象に引数が設定されています");
		[Managed] public static TranslatableString NestedNoskip { get; } = new("NOSKIP系命令が入れ子にされています");
		[Managed] public static TranslatableString MissingNoskip { get; } = new("対応するNOSKIP系命令のない\"{0}\"です");
		[Managed] public static TranslatableString DefaultError { get; } = new("ディフォルトエラー（Emuera設定漏れ）");
		[Managed] public static TranslatableString UseSingleUserFunc { get; } = new("式中関数では#SINGLEは機能しません");
		[Managed] public static TranslatableString UsableSingleEventFunc { get; } = new("イベント関数以外では#SINGLEは機能しません");
		[Managed] public static TranslatableString DuplicateSingle { get; } = new("#SINGLEが重複して使われています");
		[Managed] public static TranslatableString OnlyWithSingle { get; } = new("#ONLYが指定されたイベント関数では#SINGLEは機能しません");
		[Managed] public static TranslatableString UseLaterUserFunc { get; } = new("式中関数では#LATERは機能しません");
		[Managed] public static TranslatableString UsableLaterEventFunc { get; } = new("イベント関数以外では#LATERは機能しません");
		[Managed] public static TranslatableString DuplicateLater { get; } = new("#LATERが重複して使われています");
		[Managed] public static TranslatableString OnlyWithLater { get; } = new("#ONLYが指定されたイベント関数では#LATERは機能しません");
		[Managed] public static TranslatableString PriWithLater { get; } = new("#PRIと#LATERが重複して使われています(この関数は2度呼ばれます)");
		[Managed] public static TranslatableString UsePriUserFunc { get; } = new("式中関数では#PRIは機能しません");
		[Managed] public static TranslatableString UsablePriEventFunc { get; } = new("イベント関数以外では#PRIは機能しません");
		[Managed] public static TranslatableString DuplicatePri { get; } = new("#PRIが重複して使われています");
		[Managed] public static TranslatableString OnlyWithPri { get; } = new("#ONLYが指定されたイベント関数では#PRIは機能しません");
		[Managed] public static TranslatableString UseOnlyUserFunc { get; } = new("式中関数では#ONLYは機能しません");
		[Managed] public static TranslatableString UsableOnlyEventFunc { get; } = new("イベント関数以外では#ONLYは機能しません");
		[Managed] public static TranslatableString DuplicateOnly { get; } = new("#ONLYが重複して使われています");
		[Managed] public static TranslatableString AlreadyDeclaredOnly { get; } = new("このイベント関数\"@{0}\"にはすでに#ONLYが宣言されています（この関数は実行されません）");
		[Managed] public static TranslatableString BeIgnorePri { get; } = new("このイベント関数には#PRIが宣言されていますが無視されます");
		[Managed] public static TranslatableString BeIgnoreLater { get; } = new("このイベント関数には#LATERが宣言されていますが無視されます");
		[Managed] public static TranslatableString BeIgnoreSingle { get; } = new("このイベント関数には#SINGLEが宣言されていますが無視されます");
		[Managed] public static TranslatableString CanNotDeclaredBeginNumberFunction { get; } = new("\"#{0}\"属性は関数名が数字で始まる関数には指定できません");
		[Managed] public static TranslatableString FuncNameBeginNumber { get; } = new("関数名が数字で始まっています");
		[Managed] public static TranslatableString AlreadySharpDeclared { get; } = new("関数\"{0}\"にはすでに#{1}が宣言されています(この行は無視されます)");
		[Managed] public static TranslatableString AlreadyDeclaredSharpFunction { get; } = new("関数\"{0}\"にはすでに#FUNCTIONが宣言されています");
		[Managed] public static TranslatableString AlreadyDeclaredSharpFunctions { get; } = new("関数\"{0}\"にはすでに#FUNCTIONSが宣言されています");
		[Managed] public static TranslatableString UseSharpInSystemFunc { get; } = new("システム関数に#{0}が指定されています");
		[Managed] public static TranslatableString SharpHasNotValidValue { get; } = new("#{0}の後に有効な数値が指定されていません");
		[Managed] public static TranslatableString EventFuncIgnoreSpecified { get; } = new("イベント関数では#{0}による{1}のサイズ指定は無視されます");
		[Managed] public static TranslatableString LocalsizeLessThan1 { get; } = new("#{0}に0以下の値({1)が与えられました。設定は無視されます");
		[Managed] public static TranslatableString TooManyLocalsize { get; } = new("#{0}に大きすぎる値({1})が与えられました。設定は無視されます");
		[Managed] public static TranslatableString LocalIsProhibited { get; } = new("#{0}が指定されていますが変数{1}は使用禁止されています");
		[Managed] public static TranslatableString DuplicateLocalsize { get; } = new("この関数にはすでに#LOCALSIZEが定義されています。（以前の定義は無視されます）");
		[Managed] public static TranslatableString DuplicateLocalssize { get; } = new("この関数にはすでに#LOCALSSIZEが定義されています。（以前の定義は無視されます）");
		[Managed] public static TranslatableString VarNameAlreadyUsed { get; } = new("変数名\"{0}\"は既に使用されています");
		[Managed] public static TranslatableString ExtraCharacterAfterSharp { get; } = new("#の識別子の後に余分な文字があります");
		[Managed] public static TranslatableString InvalidFunc { get; } = new("関数名が不正であるか存在しません");
		[Managed] public static TranslatableString LabelHasArg { get; } = new("$で始まるラベルに引数が設定されています");
		[Managed] public static TranslatableString StartedPlusButNotIncrement { get; } = new("行が\'+\'から始まっていますが、インクリメントではありません");
		[Managed] public static TranslatableString StartedMinusButNotDecrement { get; } = new("行が\'-\'から始まっていますが、デクリメントではありません");

		[Managed]
		public static TranslatableString InvalidCharacterAfterInstruction1 { get; } =
			new("命令で行が始まっていますが、命令の直後に半角スペース・タブ以外の文字が来ています(この警告はシステムオプション「{0}」により無視できます)");

		[Managed] public static TranslatableString InvalidCharacterAfterInstruction2 { get; } = new("命令で行が始まっていますが、命令の直後に半角スペース・タブ以外の文字が来ています");
		[Managed] public static TranslatableString CanNotInterpretedLine { get; } = new("解釈できない行です");
		[Managed] public static TranslatableString Use2EqualToAssign { get; } = new("代入演算子に\"==\"が使われています");
		[Managed] public static TranslatableString CalleventToNonEventFunc { get; } = new("イベント関数でない関数\"@{0}\"({1}:{2}行目)に対しEVENT呼び出しが行われました");
		[Managed] public static TranslatableString CallToEventFunc { get; } = new("イベント関数\"@{0}\"に対し通常のCALLが行われました(このエラーは互換性オプション「{1}」により無視できます)");
		[Managed] public static TranslatableString CallToUserFunc { get; } = new("#FUCNTION(S)が定義された関数\"@{0}\"({1}:{2}行目)に対し通常のCALLが行われました");
		[Managed] public static TranslatableString CanNotOmitRefArg { get; } = new("\"@{0}\"の{1}番目の引数は参照渡しのため省略できません");
		[Managed] public static TranslatableString RequireArrayBecauseRefArg { get; } = new("\"@{0}\"の{1}番目の引数は参照渡しのための配列変数でなければなりません");
		[Managed] public static TranslatableString NumberOfArg { get; } = new("\"@{0}\"の{1}番目の引数:{2}");
		[Managed] public static TranslatableString CanNotOmitArgWithMessage { get; } = new("\"@{0}\"の{1}番目の引数は省略できません(この警告は互換性オプション「{2}」により無視できます)");
		[Managed] public static TranslatableString CanNotConvertStrToInt { get; } = new("\"@{0}\"の{1}番目の引数を文字列型から整数型に変換できません");

		[Managed]
		public static TranslatableString CanNotConvertIntToStr { get; } =
			new("\"@{0}\"の{1}番目の引数を整数型から文字列型に変換できません(この警告は互換性オプション「{2}」により無視できます)");

		[Managed] public static TranslatableString CalltrainArgMoreThanSelectcom { get; } = new("CALLTRAIN命令の引数の値がSELECTCOMの要素数を超えています");
		[Managed] public static TranslatableString SelectExitInfiniteLoopMB { get; } = new("無限ループの疑いにより強制終了が選択されました");
		[Managed] public static TranslatableString OverflowFuncStack { get; } = new("関数の呼び出しスタックが溢れました(無限に再帰呼び出しされていませんか？)");
		[Managed] public static TranslatableString FuncEndError { get; } = new("関数の終端でエラーが発生しました:{0}");
		[Managed] public static TranslatableString FuncEndEmueraError { get; } = new("関数の終端でEmueraのエラーが発生しました:{0}");
		[Managed] public static TranslatableString FuncEndSaveDataError { get; } = new("関数の終端でセーブデータのエラーが発生しました:{0}");
		[Managed] public static TranslatableString FuncEndUnexpectedError { get; } = new("関数の終端で予期しないエラーが発生しました:{0}");
		[Managed] public static TranslatableString ErrorFileAndLine { get; } = new("{0}の{1}行目で");
		[Managed] public static TranslatableString ErrorFile { get; } = new("{0}で");
		[Managed] public static TranslatableString HasThrow { get; } = new("{0}THROWが発生しました");
		[Managed] public static TranslatableString HasError { get; } = new("{0}エラーが発生しました:{1}");
		[Managed] public static TranslatableString ThrowMessage { get; } = new("THROW内容：{0}");
		[Managed] public static TranslatableString ErrorMessage { get; } = new("エラー内容：{0}");
		[Managed] public static TranslatableString ErrorInFunc { get; } = new("現在の関数：@{0}（{1}の{2}行目）");
		[Managed] public static TranslatableString FuncCallStack { get; } = new("関数呼び出しスタック：");
		[Managed] public static TranslatableString ErrorFuncStack { get; } = new("{0}の{1}行目（関数@{2}内）");
		[Managed] public static TranslatableString HasEmueraError { get; } = new("{0}Emueraのエラーが発生しました:{1}");
		[Managed] public static TranslatableString HasSaveDataError { get; } = new("{0}セーブデータのエラーが発生しました:{1}");
		[Managed] public static TranslatableString HasUnexpectedError { get; } = new("{0}予期しないエラーが発生しました:{1}");
		[Managed] public static TranslatableString SkipdispInputError1 { get; } = new("表示スキップ中にデフォルト値を持たないINPUTに遭遇しました");

		[Managed]
		public static TranslatableString SkipdispInputError2 { get; } =
			new("INPUTに必要な処理をNOSKIP～ENDNOSKIPで囲むか、SKIPDISP 0～SKIPDISP 1で囲ってください");

		[Managed] public static TranslatableString SkipdispInputError3 { get; } = new("無限ループに入る可能性が高いため実行を終了します");
		[Managed] public static TranslatableString DoFailedLine { get; } = new("読込に失敗した行が実行されました。エラーの詳細は読込時の警告を参照してください。");
		[Managed] public static TranslatableString OoRPickupcharaArg { get; } = new("命令PICKUPCHARAの第{0}引数にキャラリストの範囲外の値({1})が与えられました");
		[Managed] public static TranslatableString CanNotUseOutsideSystemtitle { get; } = new("@SYSTEM_TITLE以外でこの命令を使うことはできません");
		[Managed] public static TranslatableString SavedataArgIsNegative { get; } = new("SAVEDATAの引数に負の値({0})が指定されました");
		[Managed] public static TranslatableString TooLargeSavedataArg { get; } = new("SAVEDATAの引数({0})が大きすぎます");

		[Managed]
		public static TranslatableString SavetextContainNewLineCharacter { get; } =
			new("SAVEDATAのセーブテキストに改行文字が与えられました（セーブデータが破損するため改行文字は使えません）");

		[Managed] public static TranslatableString PowerResultNonNumeric { get; } = new("累乗結果が非数値です");
		[Managed] public static TranslatableString PowerResultInfinite { get; } = new("累乗結果が無限大です");
		[Managed] public static TranslatableString PowerResultOverflow { get; } = new("累乗結果({0})が64ビット符号付き整数の範囲外です");
		[Managed] public static TranslatableString VarsTypeDifferent { get; } = new("入れ替える変数の型が異なります");
		[Managed] public static TranslatableString UnknownVarType { get; } = new("不明な変数型です");
		[Managed] public static TranslatableString SetcolorArgLessThan0 { get; } = new("SETCOLORの引数に0未満の値が指定されました");
		[Managed] public static TranslatableString SetcolorArgOver255 { get; } = new("SETCOLORの引数に255を超える値が指定されました");
		[Managed] public static TranslatableString InvalidAlignment { get; } = new("ALIGNMENTのキーワード\"{0}\"は未定義です");
		[Managed] public static TranslatableString MissingEndnoskip { get; } = new("対応するENDNOSKIPのないNOSKIPです");
		[Managed] public static TranslatableString IsUsableOnly1DVar { get; } = new("{0}は1次元配列および配列型キャラクタ変数のみに対応しています");
		[Managed] public static TranslatableString tooLongEncodetouniArg { get; } = new("ENCODETOUNIの引数が長すぎます（現在{0}文字。最大{1}文字まで）");
		[Managed] public static TranslatableString AssertArgIs0 { get; } = new("ASSERT文の引数が0です");
		[Managed] public static TranslatableString LoaddataArgIsNegative { get; } = new("LOADDATAの引数に負の値({0})が指定されました");
		[Managed] public static TranslatableString TooLargeLoaddataArg { get; } = new("LOADDATAの引数({0})が大きすぎます");
		[Managed] public static TranslatableString LoadCorruptedData { get; } = new("不正なデータをロードしようとしました");
		[Managed] public static TranslatableString UnexpectedErrorInLoaddata { get; } = new("ファイルのロード中に予期しないエラーが発生しました");
		[Managed] public static TranslatableString CanNotUseDotrainHere { get; } = new("DOTRAIN命令をこの位置で実行することはできません");
		[Managed] public static TranslatableString DotrainArgLessThan0 { get; } = new("DOTRAIN命令に0未満の値が渡されました");
		[Managed] public static TranslatableString DotrainArgOverTrainnameArray { get; } = new("DOTRAIN命令にTRAINNAMEの配列数以上の値が渡されました");
		[Managed] public static TranslatableString UndefinedFunc { get; } = new("未定義の関数です");
		[Managed] public static TranslatableString InvalidBeginArg { get; } = new("BEGINのキーワード\"{0}\"は未定義です");
		[Managed] public static TranslatableString CalleventBeforeFinishEvent { get; } = new("EVENT関数の解決前にCALLEVENT命令が行われました");
		[Managed] public static TranslatableString FuncIsNotFound { get; } = new("関数\"@{0}\"が見つかりません");
		[Managed] public static TranslatableString InvalidValue { get; } = new("無効な値です");
		[Managed] public static TranslatableString ExecutedCom { get; } = new("＜コマンド連続実行：{0}/{1}＞");
		[Managed] public static TranslatableString CouldNotExecuteCom { get; } = new("コマンドを実行できませんでした");
		[Managed] public static TranslatableString AutoSaveError2 { get; } = new("オートセーブをスキップします");
		[Managed] public static TranslatableString NotEnoughMoney { get; } = new("お金が足りません。");
		[Managed] public static TranslatableString OutOfStock { get; } = new("売っていません。");
		[Managed] public static TranslatableString NoData { get; } = new("データがありません");
		[Managed] public static TranslatableString UnexpectedScriptEnd { get; } = new("予期しないスクリプト終端です");
		[Managed] public static TranslatableString StateAlreadySaved { get; } = new("記憶している状態があるのに再度記憶しようとした");
		[Managed] public static TranslatableString NoSavedState { get; } = new("記憶している状態がないのに呼び戻しされた");
		[Managed] public static TranslatableString CanNotSpecifiedKeyword { get; } = new("{0}中では{1}キーワードは指定できません");
		[Managed] public static TranslatableString NotIdentifierAfterKeyword { get; } = new("{0}の後に有効な識別子が指定されていません");
		[Managed] public static TranslatableString NotIdentifierArg { get; } = new("識別子の後に引数定義がありません");
		[Managed] public static TranslatableString RefArgIsNotArray { get; } = new("REF引数は配列変数でなければなりません");
		[Managed] public static TranslatableString RefArrayCanNotMoreThan4 { get; } = new("REF引数は4次元以上の配列にできません");
		[Managed] public static TranslatableString ExtraCharacterAfterDeclaration { get; } = new("宣言の後に余分な文字があります");
		[Managed] public static TranslatableString UnexpectedToken { get; } = new("引数の解析中に予期しないトークン\"{0}\"を発見しました");
		[Managed] public static TranslatableString ArgParsingError { get; } = new("引数の解析中にエラーが発生しました");
		[Managed] public static TranslatableString NotImplementedOrCallError { get; } = new("未実装 or 呼び出しミス");
		[Managed] public static TranslatableString NotImplemented { get; } = new("実装されていない");
		[Managed] public static TranslatableString StringSplitError { get; } = new("文字列分割異常");
		[Managed] public static TranslatableString StrFormUnexpected { get; } = new("何かおかしい");
		[Managed] public static TranslatableString TypeCheckIsCallersResponsibility { get; } = new("型チェックは呼び出し元が行うこと");
		[Managed] public static TranslatableString ReturnTypeMismatch { get; } = new("戻り値の型が違う");
		[Managed] public static TranslatableString AbnormalBranch { get; } = new("異常な分岐");
		[Managed] public static TranslatableString AbnormalName { get; } = new("異常な名前");
		[Managed] public static TranslatableString Array2DAndArray1DExclusive { get; } = new("ARRAY2DとARRAY1Dは排他");
		[Managed] public static TranslatableString IntegerOrStringRequired { get; } = new("INTEGERとSTRINGのどちらかは必須");
		[Managed] public static TranslatableString IntegerAndStringExclusive { get; } = new("INTEGERとSTRINGは排他");
		[Managed] public static TranslatableString SaveExtendedRequiresExtended { get; } = new("SAVE_EXTENDEDにはEXTENDEDフラグ必須");
		[Managed] public static TranslatableString LocalRequiresExtended { get; } = new("LOCALにはEXTENDEDフラグ必須");
		[Managed] public static TranslatableString GlobalRequiresExtended { get; } = new("GLOBALにはEXTENDEDフラグ必須");
		[Managed] public static TranslatableString Array2DRequiresExtended { get; } = new("ARRAY2DにはEXTENDEDフラグ必須");
		[Managed] public static TranslatableString UnchangeableAndSaveExtendedExclusive { get; } = new("UNCHANGEABLEとSAVE_EXTENDEDは排他");
		[Managed] public static TranslatableString CalcAndSaveExtendedExclusive { get; } = new("CALCとSAVE_EXTENDEDは排他");
		[Managed] public static TranslatableString StringArray2DSaveExtendedNotImplemented { get; } = new("STRINGかつARRAY2DのSAVE_EXTENDEDは未実装");
		[Managed] public static TranslatableString CanNotSpecifiedWith { get; } = new("{0}と{1}キーワードは同時に指定できません");
		[Managed] public static TranslatableString DuplicateKeyword { get; } = new("{0}キーワードが二重に指定されています");
		[Managed] public static TranslatableString CanNotUseKeywordGlobalVar { get; } = new("広域変数の宣言に{0}キーワードは指定できません");
		[Managed] public static TranslatableString CanNotUseKeywordLocalVar { get; } = new("ローカル変数の宣言に{0}キーワードは指定できません");
		[Managed] public static TranslatableString NotVarAfterKeyword { get; } = new("{0}の後に有効な変数名が指定されていません");
		[Managed] public static TranslatableString ConstHasNotInitialValue { get; } = new("CONSTキーワードが指定されていますが初期値が設定されていません");
		[Managed] public static TranslatableString HasNotExpressionAfterComma { get; } = new("カンマの後に有効な定数式が指定されていません");
		[Managed] public static TranslatableString CanNotSizedRef { get; } = new("参照型変数にはサイズを指定できません(サイズを省略するか0を指定してください)");
		[Managed] public static TranslatableString OoRDefinable { get; } = new("ユーザー定義変数のサイズは1以上1000000以下でなければなりません");
		[Managed] public static TranslatableString UnexpectedOp { get; } = new("予期しない演算子を発見しました");
		[Managed] public static TranslatableString CanNotSetInitialValue { get; } = new("{0}変数には初期値を設定できません");
		[Managed] public static TranslatableString ArrayVarCanNotOmitInitialValue { get; } = new("配列の初期値は省略できません");
		[Managed] public static TranslatableString InitialValueMoreThanArraySize { get; } = new("初期値の数が配列のサイズを超えています");
		[Managed] public static TranslatableString ConstInitialValueDifferentArraySize { get; } = new("定数の初期値の数が配列のサイズと一致しません");
		[Managed] public static TranslatableString InitialValueOnlyConst { get; } = new("配列の初期値には定数のみ指定できます");
		[Managed] public static TranslatableString NotMatchVarTypeAndInitialValue { get; } = new("変数の型と初期値の型が一致していません");
		[Managed] public static TranslatableString CanNotDeclareConstArray { get; } = new("CONSTキーワードが指定された変数を多次元配列にはできません");
		[Managed] public static TranslatableString CharaVarCanNotDeclareMoreThan3D { get; } = new("3次元以上のキャラ型変数を宣言することはできません");
		[Managed] public static TranslatableString VarCanNotDeclareMoreThan4D { get; } = new("4次元以上の配列変数を宣言することはできません");
		[Managed] public static TranslatableString StrVarrRequiredBinaryOption { get; } = new("文字列型の多次元配列変数にSAVEDATAフラグを付ける場合には「バイナリ型セーブ」オプションが必須です");
		[Managed] public static TranslatableString CharaStrRequiredBinaryOption { get; } = new("キャラ型変数にSAVEDATAフラグを付ける場合には「バイナリ型セーブ」オプションが必須です");
		[Managed] public static TranslatableString ForceQuitAndRestartError { get; } = new("FORCE_QUIT_AND_RESTARTが連続実行されました");
		[Managed] public static TranslatableString ProgramStatusError { get; } = new("emueraのエラー：プログラムの状態を特定できません");
		[Managed] public static TranslatableString FailedOpenEditor { get; } = new("エディタを開くことができませんでした");
		[Managed] public static TranslatableString CanNotInputTimerWait { get; } = new("タイマー系命令の待ち時間中はコマンドを入力できません");
		[Managed] public static TranslatableString CanNotInputScriptRunning { get; } = new("スクリプト実行中はコマンドを入力できません");
		[Managed] public static TranslatableString CanNotUseDebugWindow { get; } = new("デバッグウインドウは-Debug引数付きで起動したときのみ使えます");
		[Managed] public static TranslatableString CanNotUseDebugCommand { get; } = new("デバッグコマンドを使用できない設定になっています");
		[Managed] public static TranslatableString InvalidDebugCommand { get; } = new("デバッグコマンドで使用できるのは代入文か命令文だけです");
		[Managed] public static TranslatableString CanNotUseFlowInstruction { get; } = new("フロー制御命令は使用できません");
		[Managed] public static TranslatableString CanNotUseInstruction { get; } = new("{0}命令は使用できません");
		[Managed] public static TranslatableString CanNotUseWhenError { get; } = new("エラー発生時はこの機能は使えません");
		[Managed] public static TranslatableString CanNotUseWhenInitialize { get; } = new("初期化中はこの機能は使えません");
		[Managed] public static TranslatableString Warning1 { get; } = new("警告Lv{0}:{1}:{2}行目:{3}");
		[Managed] public static TranslatableString Warning2 { get; } = new("警告Lv{0}:{1}:{2}");
		[Managed] public static TranslatableString Warning3 { get; } = new("警告Lv{0}:{1}");
		[Managed] public static TranslatableString EmptyDrawline { get; } = new("空文字列によるDRAWLINEが行われました");
		[Managed] public static TranslatableString TextAfterP { get; } = new("</p>の後にテキストがあります");
		[Managed] public static TranslatableString TextAfterNobr { get; } = new("</nobr>の後にテキストがあります");
		[Managed] public static TranslatableString NotFoundCloseTag { get; } = new("コメント終了タグ\"-->\"がみつかりません");
		[Managed] public static TranslatableString NotFoundTerminateTag { get; } = new("タグ終端'>'が見つかりません");
		[Managed] public static TranslatableString TagIsNotClosed { get; } = new("閉じられていないタグがあります");
		[Managed] public static TranslatableString CanNotUsePosWithoutNobr { get; } = new("<nobr>が設定されていない行ではpos属性は使用できません");
		[Managed] public static TranslatableString CanOnlyUsePosAssignmentLR { get; } = new("alignがleftでない行ではpos属性は使用できません");
		[Managed] public static TranslatableString MissingSemicolon { get; } = new("'&'に対応する';'がみつかりません");
		[Managed] public static TranslatableString ContinuouslyAndSemicolon { get; } = new("'&'と';'が連続しています");
		[Managed] public static TranslatableString InvalidCharacterReference { get; } = new("\"&{0};\"は適切な文字参照ではありません");
		[Managed] public static TranslatableString OoRUnicodeHtml { get; } = new("\"&{0};\"はUnicodeの範囲外です(サロゲートペアは使えません)");
		[Managed] public static TranslatableString UnexpectedCloseTag { get; } = new("</{0}>の前に<{0}>がありません");
		[Managed] public static TranslatableString CanNotInterpretCloseTag { get; } = new("終了タグ</{0}>は解釈できません");
		[Managed] public static TranslatableString AttributeSetToTag { get; } = new("<{0}>タグにに属性が設定されています");
		[Managed] public static TranslatableString DuplicateTag { get; } = new("<{0}>が二重に使われています");
		[Managed] public static TranslatableString TagIsNotBegin { get; } = new("<{0}>が行頭以外で使われています");
		[Managed] public static TranslatableString TagHasNotAttribute { get; } = new("<{0}>タグに属性が設定されていません");
		[Managed] public static TranslatableString CanNotInterpretPAttribute { get; } = new("<p>タグの属性名{0}は解釈できません");
		[Managed] public static TranslatableString CanNotInterpretAttribute { get; } = new("属性値{0}は解釈できません");
		[Managed] public static TranslatableString DuplicateAttribute { get; } = new("<{0}>タグに{1}属性が2度以上指定されています");
		[Managed] public static TranslatableString AttributeCanNotInterpretNum { get; } = new("<{0}>タグの{1}属性の属性値が数値として解釈できません");
		[Managed] public static TranslatableString CanNotInterpretAttributeName { get; } = new("<{0}>タグの属性名{1}は解釈できません");
		[Managed] public static TranslatableString NotSetAttribute { get; } = new("<{0}>タグに{1}属性が設定されていません");
		[Managed] public static TranslatableString NestedButtonTag { get; } = new("<button>又は<nonbutton>が入れ子にされています");
		[Managed] public static TranslatableString NestedTag { get; } = new("<{0}>が入れ子にされています");
		[Managed] public static TranslatableString ClearbuttonAttributeCanNotInterpretNum { get; } = new("<{0}>タグに{1}属性の値\"{2}\"は解釈できません");
		[Managed] public static TranslatableString HtmlTagError { get; } = new("html文字列\"{0}\"のタグ解析中にエラーが発生しました");
		[Managed] public static TranslatableString RequireColorCode { get; } = new("色を表す単語又は#RRGGBB値が必要です");
		[Managed] public static TranslatableString OoRColorValue { get; } = new("{0}は適切な色指定の範囲外です");
		[Managed] public static TranslatableString CanNotInterpretNumValue { get; } = new("{0}は数値として解釈できません");
		[Managed] public static TranslatableString InvalidColorName2 { get; } = new("指定された色名\"{0}\"は無効な色名です(16進数で色を指定する場合には数値の前に#が必要です)");
		[Managed] public static TranslatableString BufferOverFlow { get; } = new("※※※バッファーの文字数が2000字(全角1000字)を超えています。これ以降は表示できません※※※");
		[Managed] public static TranslatableString CanNotUseFuncCurrentVer { get; } = new("この機能は現バージョンでは使えません");
		[Managed] public static TranslatableString AbnormalFileData { get; } = new("ファイルデータ型異常");
		[Managed] public static TranslatableString AbnormalBinaryData { get; } = new("バイナリデータの異常");
		[Managed] public static TranslatableString InvalidStream { get; } = new("無効なストリームです");
		[Managed] public static TranslatableString NoStrToRead { get; } = new("読み取るべき文字列がありません");
		[Managed] public static TranslatableString NoNumToRead { get; } = new("読み取るべき数値がありません");
		[Managed] public static TranslatableString CanNotInterpretNum { get; } = new("数値として認識できません");
		[Managed] public static TranslatableString InvalidArray { get; } = new("無効な配列が渡されました");
		[Managed] public static TranslatableString UnexpectedSaveDataEnd { get; } = new("予期しないセーブデータの終端です");
		[Managed] public static TranslatableString InvalidSaveDataFormat { get; } = new("セーブデータの形式が不正です");
		[Managed] public static TranslatableString NotSupportStringArray2D { get; } = new("StringArray2Dのロードには対応していません");
		[Managed] public static TranslatableString UnexpectedContinuationEnd { get; } = new("予期しない行連結終端記号'}'が見つかりました");
		[Managed] public static TranslatableString CharacterAfterContinuation { get; } = new("行連結始端記号'{'の行に'{'以外の文字を含めることはできません");
		[Managed] public static TranslatableString NotCloseLineContinuation { get; } = new("行連結始端記号'{'が使われましたが終端記号'}'が見つかりません");
		[Managed] public static TranslatableString CharacterAfterContinuationEnd { get; } = new("行連結終端記号'}'の行に'}'以外の文字を含めることはできません");
		[Managed] public static TranslatableString UnexpectedContinuation { get; } = new("予期しない行連結始端記号'{'が見つかりました");
		[Managed] public static TranslatableString OoRInt64 { get; } = new("\"{0}\"は64ビット符号付き整数の範囲を超えています");
		[Managed] public static TranslatableString CanNotUseBinaryNotate { get; } = new("二進法表記の中で使用できない文字が使われています");
		[Managed] public static TranslatableString LineBeginsIllegalCharacter { get; } = new("不正な文字で行が始まっています");
		[Managed] public static TranslatableString MacroOverLimit { get; } = new("マクロの展開数が1文あたりの上限値{0}を超えました(自己参照・循環参照のおそれ)");
		[Managed] public static TranslatableString MacroIsNotAvailable { get; } = new("マクロ{0}はこの文脈では使用できません(1単語に置き換えるマクロのみが使用できます)");
		[Managed] public static TranslatableString UnexpectedFullWidthSpace { get; } = new("予期しない全角スペースを発見しました(この警告はシステムオプション「{0}」により無視できます)");
		[Managed] public static TranslatableString MissingCharacterAfterEscape { get; } = new("エスケープ文字\\の後に文字がありません");
		[Managed] public static TranslatableString UnexpectedEqual { get; } = new("予期しない代入演算子'='を発見しました(等価比較には'=='を使用してください)");
		[Managed] public static TranslatableString CanNotRecognizedOp { get; } = new("'{0}'は演算子として認識できません");
		[Managed] public static TranslatableString CanNotRecognizedAssignOp { get; } = new("\"{0}\"は代入演算子として認識できません");
		[Managed] public static TranslatableString UnexpectedCharacter { get; } = new("字句解析中に予期しない文字'{0}'を発見しました");
		[Managed] public static TranslatableString EmptyTwoSBrackets { get; } = new("空の[[]]です");
		[Managed] public static TranslatableString MissingTwoSBrackets { get; } = new("対応する\"]]\"のない\"[[\"です");
		[Managed] public static TranslatableString CanNotRenameKey { get; } = new("字句解析中に置換(rename)できない符号{0}を発見しました");
		[Managed] public static TranslatableString NotClosed { get; } = new("\"{0}\"が閉じられていません");
		[Managed] public static TranslatableString MacroHasNotArg { get; } = new("関数形式のマクロ{0}に引数がありません");
		[Managed] public static TranslatableString WrongMacroUsage { get; } = new("関数形式のマクロ{0}の用法が正しくありません");
		[Managed] public static TranslatableString MacroDifferentArgCount { get; } = new("関数形式のマクロ{0}の引数の数が正しくありません");
		[Managed] public static TranslatableString CanNotOmitMacroArg { get; } = new("関数形式のマクロ{0}の引数を省略することはできません");
		[Managed] public static TranslatableString NotFoundCorresponding { get; } = new("\'{0}\'が使われましたが対応する\'{1}\'が見つかりません");
		[Managed] public static TranslatableString OoRSumArray { get; } = new("命令ARRAYSORTの第３引数({0})と第4変数({1})の和が配列\"{2}\"の範囲を超えています");

		[Managed]
		public static TranslatableString CannotRecommendCallLocalVar { get; } =
			new("コード中でローカル変数を@付きで呼ぶことは推奨されません(代わりに*.ERHファイルの利用を検討してください)");

		[Managed] public static TranslatableString LabelNameMissing { get; } = new("ラベル名がありません");
		[Managed] public static TranslatableString LabelContainsOtherThanUnderline { get; } = new("ラベル名\"{0}\"に\"_\"以外の記号が含まれています");
		[Managed] public static TranslatableString LabelStartedHalfDigit { get; } = new("ラベル名\"{0}\"が半角数字から始まっています");

		[Managed]
		public static TranslatableString LabelConflictReservedWord1 { get; } =
			new("関数名\"{0}\"はEmueraの予約語と衝突しています。Emuera専用構文の構文解析に支障をきたす恐れがあります");

		[Managed] public static TranslatableString LabelConflictReservedWord2 { get; } = new("関数名\"{0}\"はEmueraの予約語です");
		[Managed] public static TranslatableString LabelOverwriteInternalExpression { get; } = new("関数名\"{0}\"はEmueraの式中関数を上書きします");
		[Managed] public static TranslatableString LabelNameAlreadyUsedInternalExpression { get; } = new("関数名\"{0}\"はEmueraの式中関数名として使われています");
		[Managed] public static TranslatableString LabelNameAlreadyUsedInternalVariable { get; } = new("関数名\"{0}\"はEmueraの変数で使われています");
		[Managed] public static TranslatableString LabelNameAlreadyUsedInternalInstruction { get; } = new("関数名\"{0}\"はEmueraの変数もしくは命令で使われています");
		[Managed] public static TranslatableString LabelNameAlreadyUsedMacro { get; } = new("関数名\"{0}\"はマクロに使用されています");
		[Managed] public static TranslatableString LabelNameAlreadyUsedRefFunction { get; } = new("関数名\"{0}\"は参照型関数の名称に使用されています");

		[Managed] public static TranslatableString VarContainsOtherThanUnderline { get; } = new("変数名\"{0}\"に\"_\"以外の記号が含まれています");
		[Managed] public static TranslatableString VarConflictReservedWord { get; } = new("変数名\"{0}\"はEmueraの予約語です");
		[Managed] public static TranslatableString VarNameAlreadyUsedInternalInstruction { get; } = new("変数名\"{0}\"はEmueraの変数もしくは命令で使われています");
		[Managed] public static TranslatableString VarNameAlreadyUsedInternalVariable { get; } = new("変数名\"{0}\"はEmueraの変数名として使われています");
		[Managed] public static TranslatableString VarNameAlreadyUsedMacro { get; } = new("変数名\"{0}\"はマクロに使用されています");
		[Managed] public static TranslatableString VarNameAlreadyUsedGlobalVariable { get; } = new("変数名\"{0}\"はユーザー定義の広域変数名に使用されています");
		[Managed] public static TranslatableString VarNameAlreadyUsedRefFunction { get; } = new("変数名\"{0}\"は参照型関数の名称に使用されています");
		[Managed] public static TranslatableString VarStartedHalfDigit { get; } = new("変数名\"{0}\"が半角数字から始まっています");

		[Managed] public static TranslatableString MacroContainsOtherThanUnderline { get; } = new("マクロ名\"{0}\"に\"_\"以外の記号が含まれています");
		[Managed] public static TranslatableString MacroConflictReservedWord { get; } = new("マクロ名\"{0}\"はEmueraの予約語です");
		[Managed] public static TranslatableString MacroNameAlreadyUsedInternalInstruction { get; } = new("マクロ名\"{0}\"はEmueraの変数もしくは命令で使われています");
		[Managed] public static TranslatableString MacroNameAlreadyUsedInternalVariable { get; } = new("マクロ名\"{0}\"はEmueraの変数名として使われています");
		[Managed] public static TranslatableString MacroNameAlreadyUsedMacro { get; } = new("マクロ名\"{0}\"はマクロに使用されています");
		[Managed] public static TranslatableString MacroNameAlreadyUsedGlobalVariable { get; } = new("マクロ名\"{0}\"はユーザー定義の広域変数名に使用されています");
		[Managed] public static TranslatableString MacroNameAlreadyUsedRefFunction { get; } = new("マクロ名\"{0}\"は参照型関数の名称に使用されています");


		[Managed] public static TranslatableString ArgCanNotBeNull { get; } = new("{0}関数: 第{1}引数は省略できません");
		[Managed] public static TranslatableString ArgIsNotCharacterVar { get; } = new("{0}関数: 第{1}引数の変数がキャラクタ変数ではありません");
		[Managed] public static TranslatableString InvalidArgType { get; } = new("{0}関数: 第{1}引数の型が正しくありません");
		[Managed] public static TranslatableString ArgIsNotStr { get; } = new("{0}関数: 第{1}引数は文字列ではありません");
		[Managed] public static TranslatableString ArgIsNotInt { get; } = new("{0}関数: 第{1}引数は整数ではありません");
		[Managed] public static TranslatableString ArgIsNotVar { get; } = new("{0}関数: 第{1}引数は変数ではありません");
		[Managed] public static TranslatableString ArgIsNotStrVar { get; } = new("{0}関数: 第{1}引数は文字列型変数ではありません");
		[Managed] public static TranslatableString ArgIsNotIntVar { get; } = new("{0}関数: 第{1}引数は整数型変数ではありません");
		[Managed] public static TranslatableString ArgIsNotArray { get; } = new("{0}関数: 第{1}引数は配列変数ではありません");
		[Managed] public static TranslatableString ArgIsNotStrArray { get; } = new("{0}関数: 第{1}引数は文字列型配列変数ではありません");
		[Managed] public static TranslatableString ArgIsNotIntArray { get; } = new("{0}関数: 第{1}引数は整数型配列変数ではありません");
		[Managed] public static TranslatableString ArgIsNotNDArray { get; } = new("{0}関数: 第{1}引数は{2}次元配列変数ではありません");
		[Managed] public static TranslatableString ArgIsNotNDStrArray { get; } = new("{0}関数: 第{1}引数は文字列型{2}次元配列変数ではありません");
		[Managed] public static TranslatableString ArgIsNotNDIntArray { get; } = new("{0}関数: 第{1}引数は整数型{2}次元配列変数ではありません");
		[Managed] public static TranslatableString TooManyFuncArgs { get; } = new("{0}関数: 引数が多すぎます");
		[Managed] public static TranslatableString NotEnoughArgs { get; } = new("{0}関数: 少なくとも{1}つの引数が必要です");
		[Managed] public static TranslatableString ArgsCountNotMatches { get; } = new("{0}関数: {1}つの引数が必要ですが，{2}つが与えられています");
		[Managed] public static TranslatableString ArgsNotNeeded { get; } = new("{0}関数: 引数の必要がありません");
		[Managed] public static TranslatableString NotValidArgs { get; } = new("{0}関数: 引数がどの書式にも合わせていません | {1}");
		[Managed] public static TranslatableString NotValidArgsReason { get; } = new("書式{0}: {1}");

		[Managed] public static TranslatableString IsNotVar { get; } = new("\"{0}\"が変数ではありません");
		[Managed] public static TranslatableString IsNotInt { get; } = new("\"{0}\"が整数型ではありません");
		[Managed] public static TranslatableString IsNotStr { get; } = new("\"{0}\"が文字列型ではありません");

		[Managed]
		public static TranslatableString SPCharacterFeatureDisabled { get; } =
			new("SPキャラ関係の機能は標準では使用できません(互換性オプション「SPキャラを使用する」をONにしてください)");

		[Managed] public static TranslatableString CharacterIndexOutOfRange { get; } = new("{0}関数: 第{1}引数({2})はキャラクタ位置の範囲外です");
		[Managed] public static TranslatableString NotVariableName { get; } = new("{0}関数: 第{1}引数(\"{2}\")が変数名ではありません");
		[Managed] public static TranslatableString ArgIsNegative { get; } = new("{0}関数: 第{1}引数に負の値({2})が指定されました");
		[Managed] public static TranslatableString ArgIsNotMoreThan0 { get; } = new("{0}関数: 第{1}引数に0以下の値({2})が指定されました");
		[Managed] public static TranslatableString ArgIsTooLarge { get; } = new("{0}関数: 第{1}引数({2})が大きすぎます");
		[Managed] public static TranslatableString FuncDeprecated { get; } = new("関数{0}()は推奨されません。代わりに関数{1}()を使用してください");
		[Managed] public static TranslatableString ArgIsOutOfRange { get; } = new("{0}関数: 第{1}引数({2})が{3}から{4}の範囲外です");
		[Managed] public static TranslatableString ArgIsOutOfRangeExcept { get; } = new("{0}関数: 第{1}引数({2})が{3}から{4}({5}を除く)の範囲外です");
		[Managed] public static TranslatableString InvalidFormat { get; } = new("{0}関数: 第{1}引数の書式指定が間違っています");
		[Managed] public static TranslatableString NegativeMaximum { get; } = new("{0}関数: 最大値に0以下の値({1})が指定されました");
		[Managed] public static TranslatableString MaximumLowerThanMinimum { get; } = new("{0}関数: 最大値に最小値以下の値({1})が指定されました");

		[Managed] public static TranslatableString ResultIsNaN { get; } = new("{0}関数: 計算結果が非数値です");
		[Managed] public static TranslatableString ResultIsInfinity { get; } = new("{0}関数: 計算結果が無限大です");
		[Managed] public static TranslatableString ResultIsOutOfTheRangeOfInt64 { get; } = new("{0}関数: 計算結果({1})が64ビット符号付き整数の範囲外です");

		[Managed] public static TranslatableString CharacterRangeInvalid { get; } = new("{0}関数: 範囲指定がキャラクタ配列の範囲を超えています({1}～{2})");
		[Managed] public static TranslatableString InvalidUnicode { get; } = new("{0}関数: 制御文字に対応する値(0x{1:X})が渡されました");
		[Managed] public static TranslatableString ArgShouldBeSpecificValue { get; } = new("{0}関数: 第{1}引数は{2}のいずれかでなければなりません");

		[Managed] public static TranslatableString EncodeToUni2ndArgError { get; } = new("{0}関数: 第2引数({1})が第1引数の文字列({2})の文字数を超えています");
		[Managed] public static TranslatableString ArgIsEmptyString { get; } = new("{0}関数: 第{1}引数が空文字列です");

		[Managed] public static TranslatableString InvalidFormString { get; } = new("{0}関数: 文字列\"{1}\"の展開エラー: {2}");
		[Managed] public static TranslatableString UnexectedFormStringErr { get; } = new("{0}関数: 文字列\"{1}\"の展開処理中にエラーが発生しました");

		[Managed] public static TranslatableString InvalidType { get; } = new("{0}関数: 型が違います ({1}関数を使用してください)");
		[Managed] public static TranslatableString GIdIsNegative { get; } = new("{0}関数: GraphicsIDに負の値({1})が指定されました");
		[Managed] public static TranslatableString GIdIsTooLarge { get; } = new("{0}関数: GraphicsIDの値({1})が大きすぎます");
		[Managed] public static TranslatableString InvalidColorARGB { get; } = new("{0}関数: ColorARGB引数に不適切な値(0x{1:X})が指定されました");
		[Managed] public static TranslatableString InvalidColorMatrix { get; } = new("{0}関数: ColorMatrixの指定された要素({1}, {2})が不適切であるか5x5に足りていません");
		[Managed] public static TranslatableString GDIPlusOnly { get; } = new("{0}関数: 描画オプションがWINAPIの時には使用できません");
		[Managed] public static TranslatableString GParamIsNegative { get; } = new("{0}関数: Graphicsの{1}に0以下の値({2})が指定されました");
		[Managed] public static TranslatableString GParamTooLarge { get; } = new("{0}関数: Graphicsの{1}に{2}以上の値({3})が指定されました");
		[Managed] public static TranslatableString ImgRefOutOfRange { get; } = new("{0}関数: 画像の範囲外が指定されています");

		[Managed] public static TranslatableString MinInt64CanNotApplyABS { get; } = new("{0}関数: 符号付き64bit整数の最小値({1})に対して絶対値を取ることはできません");

		[Managed] public static TranslatableString UnsupportedType { get; } = new("{0}関数: 対応していない型が指定されています");
		[Managed] public static TranslatableString ArgsNotFitExpr { get; } = new("{0}関数: 引数の数({1})が{2}+{3}nではありません");
		[Managed] public static TranslatableString DTLackOfNamedColumn { get; } = new("{0}関数: DataTable(\"{1}\")に\"{2}\"を名前とした列がありません");
		[Managed] public static TranslatableString DTInvalidDataType { get; } = new("{0}関数: DataTable(\"{1}\")の\"{2}\"列に違う型の値を指定しようとしています");
		[Managed] public static TranslatableString DTCanNotEditIdColumn { get; } = new("{0}関数: DataTable(\"{1}\")の\"id\"列は変更できません");
		[Managed] public static TranslatableString IsDefinedCsvVariable { get; } = new("変数名\"{0}\"は既にCSV変数の定義に使われており、予期せぬ配列参照を引き起こす場合があります");
		[Managed] public static TranslatableString NothingButtonBinput { get; } = new("デフォルト値が無く、ボタンが一つも無い状態で{0}が行われました。全ての入力を受け付けなくなります");

		[Managed]
		public static TranslatableString DoNotInstallWMP { get; } =
			new("Windows Media Playerがインストールされていない可能性があります。正常に動作させるにはWindows Media Playerをインストールしてください");

		[Managed] public static TranslatableString IsDefinedErdVariable { get; } = new("変数名\"{0}\"は既にERD変数\"{1}\"の定義に使われており、予期せぬ配列参照を引き起こす場合があります");

		[Managed]
		public static TranslatableString CanNotParseStringToIntTooltipImg { get; } =
			new("\"{0}\"を数値型に変換できません（文字列型として使う場合はTOOLTIP_IMGをオフにしてください）");

		[Managed] public static TranslatableString ImcompatibleSoundFile { get; } = new("非対応のサウンドファイルが指定されました");
		[Managed] public static TranslatableString IgnoreRandomize { get; } = new("新しい乱数アルゴリズムではRANDOMIZEは無視されます");
		[Managed] public static TranslatableString CanNotUseInitrand { get; } = new("新しい乱数アルゴリズムではINITRANDは機能しません");
		[Managed] public static TranslatableString CanNotUseDumprand { get; } = new("新しい乱数アルゴリズムではDUMPRANDは機能しません");
		[Managed] public static TranslatableString CanNotUseVAR { get; } = new("{0}命令は現在の設定では使用できません");
		[Managed] public static TranslatableString AbnormalEncode { get; } = new("文字コード異常。文字コードを確認してください（SJIS,UTF-8推奨）");
		[Managed] public static TranslatableString FileUsingOtherProcess { get; } = new("ファイル:{0}は別のプロセスで使用されています（文字コードチェックができないためUTF-8 BOMで読み込みます）");
		[Managed] public static TranslatableString TimeLogFileLocked { get; } = new("time.logファイルが別のプロセスで使用されているため、起動時間の記録ができません");

		[Managed] public static TranslatableString MethodNotFound { get; } = new("\"[0]\"メソッドが見つかりません");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
	}

	[Managed]
	public sealed class MessageBox
	{
		[Managed] public static TranslatableString ConfigError { get; } = new("設定のエラー");
		[Managed] public static TranslatableString ConfigSaveFailed { get; } = new("設定ファイル「{0}」を保存できませんでした。書き込み権限やファイルの使用状況を確認し、再度保存してください。");
		[Managed] public static TranslatableString ConfigPartiallySaved { get; } = new("emuera.config は保存されましたが、setting.json を保存できませんでした。書き込み権限やファイルの使用状況を確認し、再度保存してください。");
		[Managed] public static TranslatableString LanguagePackUnavailable { get; } = new("表示言語「{0}」を読み込めないため、日本語を使用します。");
		[Managed]
		public static TranslatableString InvalidJsonConfig { get; } = new(
			"JSON設定ファイル setting.json の形式が正しくありません。\n"
			+ "ファイルを修正するか削除してからEmueraを再起動してください。\n"
			+ "削除した場合は既定の設定で起動し、設定画面から変更できます。");
		[Managed] public static TranslatableString TooSmallFontSize { get; } = new("フォントサイズが小さすぎます(8が下限)");
		[Managed] public static TranslatableString LineHeightLessThanFontSize { get; } = new("行の高さがフォントサイズより小さいため、フォントサイズと同じ高さと解釈されます");
		[Managed] public static TranslatableString TooSmallDisplaySaveData { get; } = new("表示するセーブデータ数が少なすぎます(20が下限)");
		[Managed] public static TranslatableString TooLargeDisplaySaveData { get; } = new("表示するセーブデータ数が多すぎます(80が上限)");
		[Managed] public static TranslatableString TooSmallLogSize { get; } = new("ログ表示行数が少なすぎます(500が下限)");
		[Managed] public static TranslatableString DataTransfer { get; } = new("セーブデータの移行");
		[Managed] public static TranslatableString DataTransferFailure { get; } = new("セーブデータの移行失敗");
		[Managed] public static TranslatableString ConfigReadOnly { get; } = new("他のウィンドウを閉じてから設定を開き直してください（読み取り専用）。");
		[Managed] public static TranslatableString ConfigChanged { get; } = new("設定が変更されました。設定画面を開き直してください。");
		[Managed] public static TranslatableString SaveFolderBusy { get; } = new("保存先を変更できません。このゲームの他のウィンドウを閉じて再試行するか、起動をキャンセルしてください。");
		[Managed] public static TranslatableString SaveMigrationUnverified { get; } = new("次のファイルと sav 内のコピーが一致することを確認できません。両方を残して内容を確認してください。");
		[Managed] public static TranslatableString AnalysisReadOnly { get; } = new("解析モードでは設定は読み取り専用です。");
		[Managed] public static TranslatableString SaveMigrationOffer { get; } = new("ゲームフォルダのセーブデータを sav に移行しますか？\nすべてのコピーが完了すると元のファイルを削除します。\n「いいえ」を選ぶと元のファイルを残し、sav を使用します。");
		[Managed] public static TranslatableString SaveMigrationResume { get; } = new("前回の移行が中断されました。再開しますか？\n「いいえ」を選ぶとゲームフォルダのセーブデータを使用します。");
		[Managed] public static TranslatableString SaveMigrationConflict { get; } = new("同名のファイルの内容が異なります。両方のファイルを確認してください。");
		[Managed] public static TranslatableString SaveMigrationLink { get; } = new("リンク先への移行はできません。");
		[Managed] public static TranslatableString SaveMigrationFallback { get; } = new("元のファイルは削除していません。ゲームフォルダを使用します。\n問題を解決してから設定で sav を再度有効にしてください。");
		[Managed] public static TranslatableString SaveMigrationNotSaved { get; } = new("設定が固定されているか、保存できませんでした。次回起動時に設定を確認してください。");
		[Managed] public static TranslatableString ActiveSaveFolder { get; } = new("移行が完了しました。現在の保存先は「{0}」です。");
		[Managed] public static TranslatableString SaveMigrationLeftovers { get; } = new("次の元ファイルが残っています。移行先で読み込めることを確認してから、必要に応じて手動で削除してください。");
		[Managed] public static TranslatableString UpdateCheck { get; } = new("アップデートチェック");
		[Managed] public static TranslatableString NewVersionAvailable { get; } = new("新しいバージョン（{0}）が公開されています。URLを開きますか？\nリンク先:{1}");
		[Managed] public static TranslatableString ConfigFileError { get; } = new("コンフィグファイルに異常があります\nEmueraを終了しますか？");
		[Managed] public static TranslatableString ReplaceFileError { get; } = new("_Replace.csvに異常があります\nEmueraを終了しますか？");
		[Managed] public static TranslatableString ReplaceError { get; } = new("_Replace.csvエラー");
		[Managed] public static TranslatableString InfiniteLoop { get; } = new("無限ループの可能性があります");
		[Managed] public static TranslatableString TooLongLoop { get; } = new("現在、{0}の{1}行目を実行中です。\n最後の入力から{3}ミリ秒経過し{2}行が実行されました。\n処理を中断し強制終了しますか？");
		[Managed] public static TranslatableString ForceQuitAndRestart { get; } = new("FORCE_QUIT_AND_RESTARTが入力待ちを挟まず連続実行されました。再起動せず終了しますか？");
		[Managed] public static TranslatableString IllegalFontError { get; } = new("Emueraの表示処理中に不適正なフォントを検出しました\n描画処理を続行できないため強制終了します");
		[Managed] public static TranslatableString IllegalFont { get; } = new("フォント不適正");
		[Managed] public static TranslatableString FailedOutputLogError { get; } = new("ログの出力に失敗しました");
		[Managed] public static TranslatableString FailedOutputLog { get; } = new("ログ出力失敗");
		[Managed] public static TranslatableString CanNotOutputToParentDirectory { get; } = new("ログ出力先に親ディレクトリは指定できません");
		[Managed] public static TranslatableString CanOnlyOutputToSubDirectory { get; } = new("ログファイルは実行ファイル以下のディレクトリにのみ保存できます");
		[Managed] public static TranslatableString NotAvailableDuringScript { get; } = new("スクリプト動作中には使用できません");
		[Managed] public static TranslatableString FileNotFound { get; } = new("ファイルがありません");
		[Managed] public static TranslatableString IsNotErb { get; } = new("ERBファイル以外は読み込めません");
		[Managed] public static TranslatableString FileFormatError { get; } = new("ファイル形式エラー");
		[Managed] public static TranslatableString ErrorInAnalysisMode { get; } = new("コード解析でエラーが発見されたため、タイトルへは飛べません");
		[Managed] public static TranslatableString CanNotReturnToTitle { get; } = new("解析モードのためタイトルへは飛べません");
		[Managed] public static TranslatableString ReturnToTitleAsk { get; } = new("タイトル画面に戻りますか？");
		[Managed] public static TranslatableString ReturnToTitle { get; } = new("タイトルに戻る");
		[Managed] public static TranslatableString RestartAsk { get; } = new("再起動しますか？");
		[Managed] public static TranslatableString Restart { get; } = new("再起動");
		[Managed] public static TranslatableString ExitAsk { get; } = new("ゲームを終了します");
		[Managed] public static TranslatableString Exit { get; } = new("終了");
		[Managed] public static TranslatableString ReloadErbAsk { get; } = new("ERBファイルを読み直します");
		[Managed] public static TranslatableString ReloadErb { get; } = new("ERBファイル再読み込み");
		[Managed] public static TranslatableString CanNotOpenClipboard { get; } = new("予期せぬエラーが発生したためクリップボードを開けません");
		[Managed] public static TranslatableString NotAllowChangeSetting { get; } = new("いくつかの設定は_fixed.configにより変更を許可されていないために変更できませんでした");
		[Managed] public static TranslatableString UnableChangeSetting { get; } = new("設定変更不可");
		[Managed] public static TranslatableString ReloadResourceAsk { get; } = new("リソースフォルダを読み直します");
		[Managed] public static TranslatableString ReloadResource { get; } = new("リソースフォルダを読み直します");
		[Managed] public static TranslatableString DoNotSupportWINAPI { get; } = new("WINAPIモードはサポートされていません");
		[Managed] public static TranslatableString ConsoleLogSaveFailed { get; } = new("コンソールログの保存に失敗しました");
		[Managed] public static TranslatableString WatchListSaveFailed { get; } = new("変数ウォッチリストの保存に失敗しました");
		[Managed] public static TranslatableString WatchListLoadFailed { get; } = new("変数ウォッチリストの読込に失敗しました");

		[Managed] public static TranslatableString DebugWindow { get; } = new("デバッグウインドウ");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
	}

	[Managed]
	public sealed class KeyMacro
	{
		[Managed] public static TranslatableString SetMacroGroup { get; } = new("マクログループ{0}に設定");
		[Managed] public static TranslatableString MacroKeyF { get; } = new("マクロキーF{0}:");
		[Managed] public static TranslatableString GMacroKeyF { get; } = new("G{0}:マクロキーF{1}:");
	}

	[Managed]
	public sealed class SystemLine
	{
		[Managed] public static TranslatableString LoadingFile { get; } = new("{0}読み込み中・・・");
		[Managed] public static TranslatableString Back { get; } = new("[100] 戻る");
		[Managed] public static TranslatableString ElapsedTimeLoad { get; } = new("経過時間:{0}ms:{1}読み込み中・・・");
		[Managed] public static TranslatableString ElapsedTime { get; } = new("経過時間:{0}ms");
		[Managed] public static TranslatableString BuildingUserFunc { get; } = new("ユーザー定義関数のリストを構築中・・・");
		[Managed] public static TranslatableString CheckingSyntax { get; } = new("スクリプトの構文チェック中・・・");
		[Managed] public static TranslatableString LoadComplete { get; } = new("ロード完了");
		[Managed] public static TranslatableString SelectExitConfigMB { get; } = new("コンフィグファイルに異常があり、終了が選択されたため処理を終了しました");
		[Managed] public static TranslatableString ResourceReadError { get; } = new("リソースフォルダ読み込み中に異常が発見されたため処理を終了します");
		[Managed] public static TranslatableString LoadingMacro { get; } = new("macro.txt読み込み中・・・");
		[Managed] public static TranslatableString LoadingReplace { get; } = new("_Replace.csv読み込み中・・・");
		[Managed] public static TranslatableString SelectExitReplaceMB { get; } = new("_Replace.csvに異常があり、終了が選択されたため処理を終了しました");
		[Managed] public static TranslatableString LoadingRename { get; } = new("_Rename.csv読み込み中・・・");
		[Managed] public static TranslatableString MissingRename { get; } = new("csv\\_Rename.csvが見つかりません");
		[Managed] public static TranslatableString GamebaseError { get; } = new("GAMEBASE.CSVの読み込み中に問題が発生したため処理を終了しました");
		[Managed] public static TranslatableString ErhLoadingError { get; } = new("ERHの読み込み中にエラーが発生したため処理を終了しました");
		[Managed] public static TranslatableString DebugTraceCall { get; } = new("CALL :@{0}:{1}:{2}行目");
		[Managed] public static TranslatableString DebugTraceJump { get; } = new("JUMP :@{0}:{1}:{2}行目");
		[Managed] public static TranslatableString DebugTraceCall2 { get; } = new("CALL :@{0}:{1}:{2}行目 Called :{3}行目");
		[Managed] public static TranslatableString DebugTraceJump2 { get; } = new("JUMP :@{0}:{1}:{2}行目 Jumped :{3}行目");
		[Managed] public static TranslatableString AnalysisCompleted { get; } = new("ファイル解析終了：Analysis.logに出力します");
		[Managed] public static TranslatableString PressEnterOrClick { get; } = new("エンターキーもしくはクリックで終了します");
		[Managed] public static TranslatableString ExitBecauseCanNotInterpreted1 { get; } = new("ERBコードに解釈不可能な行があるためEmueraを終了します");
		[Managed] public static TranslatableString ExitBecauseCanNotInterpreted2 { get; } = new("※互換性オプション「{0}」により強制的に動作させることができます");
		[Managed] public static TranslatableString ExitBecauseCanNotInterpreted3 { get; } = new("emuera.logにログを出力します");
		[Managed] public static TranslatableString SaveQuestion { get; } = new("何番にセーブしますか？");
		[Managed] public static TranslatableString LoadQuestion { get; } = new("何番をロードしますか？");
		[Managed] public static TranslatableString DisplaySaveSlot { get; } = new("[{0, 2}] セーブデータ{0, 2}～{1, 2}を表示");
		[Managed] public static TranslatableString DoYouOverwrite { get; } = new("既にデータが存在します。上書きしますか？");
		[Managed] public static TranslatableString Yes { get; } = new("[0] はい");
		[Managed] public static TranslatableString No { get; } = new("[1] いいえ");
		[Managed] public static TranslatableString Remaining { get; } = new("残り ");
		[Managed] public static TranslatableString Processing { get; } = new("*実行中の行");
		[Managed] public static TranslatableString FileNone { get; } = new("ファイル名:なし");
		[Managed] public static TranslatableString LineFuncNone { get; } = new("行番号:なし 関数名:なし");
		[Managed] public static TranslatableString FileName { get; } = new("ファイル名:{0}");
		[Managed] public static TranslatableString LineFuncName { get; } = new("行番号:{0} 関数名:{1}");
		[Managed] public static TranslatableString FuncCallStack { get; } = new("*スタックトレース");
		[Managed] public static TranslatableString ReloadingErb { get; } = new("ERB再読み込み中……");
		[Managed] public static TranslatableString ReloadCompleted { get; } = new("再読み込み完了");
		[Managed] public static TranslatableString ReloadPreloadFailed { get; } = new("ファイルの読み込みに失敗しました。元のスクリプトのまま再試行できます。");
		[Managed] public static TranslatableString ReloadFailed { get; } = new("ERBの再読み込みに失敗しました。スクリプトを修正して再起動してください。");
		[Managed] public static TranslatableString LogFileHasBeenCreated { get; } = new("※※※ログファイルを{0}に出力しました※※※");
		[Managed] public static TranslatableString MinusWontWork { get; } = new("整数型最小値({0})は-を取っても値は変化しません");
		[Managed] public static TranslatableString ReloadResourceMessage { get; } = new("リソースフォルダを読み直しました");
		[Managed] public static TranslatableString EnvironmentInformation { get; } = new("# 環境情報");
		[Managed] public static TranslatableString PatchVersion { get; } = new("# パッチバージョン");
		[Managed] public static TranslatableString Log { get; } = new("# ログ");
		[Managed] public static TranslatableString CreateFromCSV { get; } = new("ファイル「{0}」からスプライト「{1}」を生成・・・");
		[Managed] public static TranslatableString Variant { get; } = new("# バリアント");
		[Managed] public static TranslatableString NotDefinedGameBase { get; } = new("GameBase未定義");

		[Managed] public static TranslatableString PluginAvailable { get; } = new("注意：外部プラグイン機能が有効になっています。この機能で生じた不具合等はEmueraのサポート対象外となります");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
		//[Managed] public static TranslatableString { get; } = new TranslatableString("");
	}

	[GeneratedRegex(@".*emuera.*\.xml")]
	private static partial Regex LangFileRegex();

	private static void AddLanguageFile(string path)
	{
		XmlDocument? xml = ReadLanguageFile(path);
		string? langName = xml?.SelectSingleNode("/lang/name")?.InnerText.Trim();
		if (string.IsNullOrEmpty(langName) || langName == DefaultLanguage)
		{
			return;
		}

		langList.TryAdd(langName, path);
		string? culture = xml?.SelectSingleNode("/lang/culture")?.InnerText.Trim();
		if (!string.IsNullOrEmpty(culture))
		{
			localeList.TryAdd(culture, langName);
		}
	}

	public static void LoadLanguageFiles(GamePath gameRoot)
	{
		langList.Clear();
		localeList.Clear();

		string directory = GetLanguageDirectory(gameRoot).FullName;
		if (Directory.Exists(directory))
		{
			foreach (string path in Directory.EnumerateFiles(directory, "emuera.*.xml", SearchOption.TopDirectoryOnly))
			{
				AddLanguageFile(path);
			}
		}

		Assembly assembly = Assembly.GetExecutingAssembly();
		string[] resources = assembly.GetManifestResourceNames();
		foreach (string path in resources)
		{
			if (LangFileRegex().IsMatch(path))
			{
				AddLanguageFile(path);
			}
		}

		langNames = new string[langList.Count];
		langList.Keys.CopyTo(langNames, 0);
	}

	/// <summary>Applies the selected interface language and returns the name of an unavailable pack, if any.</summary>
	public static string? ApplyLanguage(string requestedLanguage, CultureInfo uiCulture)
	{
		string language = requestedLanguage.Length == 0 ? FindSystemLanguage(uiCulture) : requestedLanguage;
		XmlDocument? xml = null;
		if (langList.TryGetValue(language, out string? path))
		{
			xml = ReadLanguageFile(path);
		}

		foreach (TranslatableString item in trItems.Values)
		{
			item.Clear();
		}

		MFont = DefaultMacroFont;
		if (xml != null)
		{
			ApplyTranslations(xml);
			return null;
		}

		return language == DefaultLanguage ? null : language;
	}

	private static string FindSystemLanguage(CultureInfo uiCulture)
	{
		for (CultureInfo culture = uiCulture; culture.Name.Length > 0; culture = culture.Parent)
		{
			if (localeList.TryGetValue(culture.Name, out string? language))
			{
				return language;
			}
		}

		return DefaultLanguage;
	}

	private static void ApplyTranslations(XmlDocument xml)
	{
		string? font = xml.SelectSingleNode("/lang/mfont")?.InnerText.Trim();
		if (!string.IsNullOrEmpty(font))
		{
			MFont = font;
		}

		if (xml.SelectNodes("/lang/tr") is not XmlNodeList translations)
		{
			return;
		}
		foreach (XmlElement element in translations)
		{
			if (trItems.TryGetValue(element.GetAttribute("id"), out TranslatableString? value))
			{
				value.Set(element.InnerText);
			}
		}
	}

	private static XmlDocument? ReadLanguageFile(string path)
	{
		try
		{
			XmlDocument xml = LoadXmlFile(path);
			return xml.DocumentElement?.Name == "lang" ? xml : null;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
		{
			return null;
		}
	}

	private static XmlDocument LoadXmlFile(string path)
	{
		XmlDocument xml = new();
		if (path.StartsWith("MinorShift"))
		{
			Assembly assembly = Assembly.GetExecutingAssembly();
			using Stream? stream = assembly.GetManifestResourceStream(path);
			if (stream == null)
			{
				throw new FileNotFoundException(path);
			}

			xml.Load(stream);
		}
		else
		{
			xml.Load(path);
		}

		return xml;
	}

	public static string[] GetLangList()
	{
		return langNames;
	}

	public static void GenerateDefaultLangFile()
	{
		GamePath directory = GetLanguageDirectory(Program.GameRoot);
		if (!Directory.Exists(directory.FullName))
		{
			Directory.CreateDirectory(directory.FullName);
		}

		FileStream fs = new(directory.CombineName("emuera-default-lang.xml").FullName, FileMode.Create);
		XmlWriterSettings settings = new() { Indent = true, IndentChars = "\t" };
		XmlWriter writer = XmlWriter.Create(fs, settings);
		XmlDocument xml = new();
		XmlElement root = xml.CreateElement("lang");
		xml.AppendChild(root);
		XmlElement name = xml.CreateElement("name");
		name.InnerText = DefaultLanguage;
		root.AppendChild(name);
		foreach (KeyValuePair<string, TranslatableString> item in trItems)
		{
			XmlElement tr = xml.CreateElement("tr");
			XmlAttribute id = xml.CreateAttribute("id");
			id.Value = item.Key;
			tr.Attributes.Append(id);
			tr.AppendChild(xml.CreateCDataSection(item.Value.Text));
			root.AppendChild(tr);
		}

		xml.WriteTo(writer);
		writer.Flush();
	}

	private static GamePath GetLanguageDirectory(GamePath gameRoot) => gameRoot.CombineName("lang");

	private static readonly Dictionary<string, string> langList = [];
	private static readonly Dictionary<string, string> localeList = new(StringComparer.OrdinalIgnoreCase);
	private const string DefaultMacroFont = "MS UI Gothic";
	public static string MFont { get; private set; } = DefaultMacroFont;
	private static string[] langNames = [];
	private static readonly Dictionary<string, TranslatableString> trItems = [];
	private static readonly Dictionary<Type, TranslatableString> trClass = [];

	static Lang()
	{
		queryManagedClass(typeof(Lang), string.Empty, trItems);
	}

	private static void queryManagedClass(Type t, string addr, Dictionary<string, TranslatableString> trItems)
	{
		if (addr.Length > 0)
		{
			addr += '.';
		}

		foreach (Type nt in t.GetNestedTypes())
		{
			string? tr = null;
			bool managed = false;
			foreach (object attr in nt.GetCustomAttributes(false))
			{
				if (attr is Managed)
				{
					managed = true;
				}
				else if (attr is Translate trAttr)
				{
					tr = trAttr.String;
				}
			}

			if (managed)
			{
				if (tr != null)
				{
					TranslatableString item = new(tr);
					trItems.Add(addr + nt.Name, item);
					trClass.Add(nt, item);
				}

				foreach (PropertyInfo prop in nt.GetProperties())
				{
					if (prop.PropertyType == typeof(TranslatableString))
					{
						foreach (object pattr in prop.GetCustomAttributes(false))
						{
							if (pattr is Managed)
							{
								trItems.Add(addr + nt.Name + '.' + prop.Name, (prop.GetValue(null, null) as TranslatableString)!);
							}
						}
					}
				}

				queryManagedClass(nt, addr + nt.Name, trItems);
			}
		}
	}

	public const string DefaultLanguage = "日本語";
}
