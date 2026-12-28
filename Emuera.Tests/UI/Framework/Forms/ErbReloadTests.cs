using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using Emuera.Tests.Runtime;
using MinorShift.Emuera;
using MinorShift.Emuera.Forms;
using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using Xunit;
using static Emuera.Tests.Runtime.GameTestProcess;

namespace Emuera.Tests.UI.Framework.Forms;

/// <summary>在等待输入时重载脚本，核对窗口输出、计时和恢复后的第一次输入。</summary>
public class ErbReloadTests
{
	private const string Script = "@SYSTEM_TITLE\nPRINTL READY\nTINPUT 60000, 0\nPRINTFORML ACCEPTED {RESULT}\nWAIT\n";
	private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
	private const string Function = "@CHECK57\n#FUNCTION\nRETURNF 573\n";
	private const string Buttons = "@SYSTEM_TITLE\nWAIT\nPRINTBUTTON \"one\", 1\nBINPUT\nPRINTFORML ACCEPTED {RESULT}\nWAIT\n";

	// RunGame 和 InitializeAndCheck 在执行场景委托前初始化这些字段。
	private MainWindow window = null!;
	private EmueraConsole console = null!;
	private System.Timers.Timer timer = null!;
	private Graphics graphics = null!;
	private string csv = null!;
	private string erb = null!;
	private static string Completed => Lang.SystemLine.ReloadCompleted.Text;
	private ReloadDialog Report => Assert.Single(window.OwnedForms.OfType<ReloadDialog>());
	private string[] ReportLines() => Assert.IsType<TextBox>(Report.Controls["details"]).Lines;
	private string[] Lines() => console.DisplayLineList.Select(line => line.ToString()).ToArray();

	// 每个用例独占游戏进程，解析失败后不复用标签和解释器。
	private async Task Run(Func<Task> check, string script = Script, int warningLevel = 1, bool debug = false, [CallerMemberName] string method = "")
	{
		if (Environment.GetEnvironmentVariable(ChildRoot) is string root)
		{
			await GameWindowTests.RunOnSta(() => RunGame(root, check, script, warningLevel, debug));
			return;
		}

		using var child = StartChild<ErbReloadTests>(GameRootScope.NewTempDirectory("erb-reload"), method);
		await CheckExit(child);
	}

	private void RunGame(string root, Func<Task> checkScenario, string script, int warningLevel, bool debug)
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		Program.SetDirPaths(root);
		Directory.CreateDirectory(Program.CsvRoot.FullName);
		Directory.CreateDirectory(Program.ErbRoot.FullName);
		csv = Path.Combine(root, "csv", "GAMEBASE.CSV");
		erb = Path.Combine(root, "erb", "test.erb");
		File.WriteAllText(Path.Combine(root, "emuera.config"), $"Enable undo with ctrl-z:YES\nMax history log lines:500\nMinimum warning level:{warningLevel}\n", Encoding.UTF8);
		File.WriteAllText(csv, "タイトル,Reload\nコード,57\n", Encoding.UTF8);
		File.WriteAllText(erb, script + Function, Encoding.UTF8);
		if (debug)
		{
			Directory.CreateDirectory(Program.DebugRoot.FullName);
			File.WriteAllText(Path.Combine(root, "debug", "debug.config"), "Show debug window on startup:NO\n", Encoding.UTF8);
			var debugMode = typeof(Program).GetProperty(nameof(Program.DebugMode));
			Assert.NotNull(debugMode);
			debugMode.SetValue(null, true);
		}
		Task? check = null;
		Program.RunGame([], [], mainWindow =>
		{
			// 创建隐藏控件并手动绘制首帧。TINPUT 只在绘制后启动计时器。
			window = mainWindow;
			var create = typeof(Control).GetMethod("CreateControl", PrivateInstance, [typeof(bool)]);
			Assert.NotNull(create);
			create.Invoke(window, [true]);
			var field = typeof(MainWindow).GetField("console", PrivateInstance);
			Assert.NotNull(field);
			console = Assert.IsType<EmueraConsole>(field.GetValue(window));
			check = InitializeAndCheck(checkScenario);
			_ = check.ContinueWith(_ => Application.ExitThread(), TaskScheduler.FromCurrentSynchronizationContext());
			Application.Run();
		});
		Assert.NotNull(check);
		check.GetAwaiter().GetResult();
	}

	private async Task InitializeAndCheck(Func<Task> check)
	{
		using var canvas = new Bitmap(1280, 960);
		using var drawing = Graphics.FromImage(canvas);
		graphics = drawing;
		await console.Initialize();
		var timerField = typeof(EmueraConsole).GetField("genericTimer", PrivateInstance);
		Assert.NotNull(timerField);
		timer = Assert.IsType<System.Timers.Timer>(timerField.GetValue(console));
		await check();
	}

	private void PaintTimedInput()
	{
		console.OnPaint(graphics);
		Assert.True(timer.Enabled);
	}

	private async Task CheckCountdown()
	{
		using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
		string initial = Lines()[^1];
		while (Lines()[^1] == initial || !Lines()[^1].StartsWith(Lang.SystemLine.Remaining.Text, StringComparison.Ordinal))
		{
			await Task.Delay(20, deadline.Token);
		}
	}

	[Fact]
	public Task ClosingReportConfirmsOnceAndAllowsRetry() => Run(async () =>
	{
		PaintTimedInput();
		var original = console.inputReq;
		Task reload = window.ReloadErb();
		var dialog = Report;
		Assert.False(Assert.IsType<Button>(dialog.AcceptButton).Enabled);
		await reload;
		Assert.Equal(Completed, dialog.Text);
		Assert.True(Assert.IsType<Button>(dialog.AcceptButton).Enabled);
		Assert.Equal(Lang.UI.ReloadDialog.Confirm.Text, Assert.IsType<Button>(dialog.AcceptButton).Text);
		// 在隐藏的主窗口上创建真实窗体句柄，走 WinForms 的关闭事件。
		_ = dialog.Handle;
		dialog.Close();
		Assert.True(dialog.IsDisposed);
		Assert.Same(original, console.inputReq);
		Assert.True(timer.Enabled);
		await window.ReloadErb();
		Assert.NotSame(dialog, Report);
		console.PressEnterKey(false, @"\n42", false);
		Assert.Contains("ACCEPTED 42", Lines());
	});

	[Fact]
	public Task TimeoutDuringConfirmationMacroDiscardsRemainder() => Run(async () =>
	{
		PaintTimedInput();
		var request = console.inputReq;
		await window.ReloadErb();
		// 确认时仍未超时。在宏处理消息队列时让原请求到期，先执行计时器回调。
		var tick = typeof(EmueraConsole).GetMethod("tickTimer", PrivateInstance);
		Assert.NotNull(tick);
		Thread.Sleep(20);
		window.BeginInvoke(() =>
		{
			request.Timelimit = 1;
			tick.Invoke(console, [timer, EventArgs.Empty]);
		});
		console.PressEnterKey(false, @"\n42", false);
		Assert.Single(Lines(), line => line == "FIRST 0");
		Assert.DoesNotContain(Lines(), line => line.StartsWith("NEXT", StringComparison.Ordinal));
		console.PressEnterKey(false, "7", false);
		Assert.Contains("NEXT 7", Lines());
	}, "@SYSTEM_TITLE\nTINPUT 60000, 0\nPRINTFORML FIRST {RESULT}\nINPUT\nPRINTFORML NEXT {RESULT}\nWAIT\n");

	[Fact]
	public Task DeadlineWinsBeforeQueuedTimerCallback() => Run(async () =>
	{
		PaintTimedInput();
		await window.ReloadErb();
		console.PressEnterKey(false, "", false);
		// 阻塞窗口线程，模拟到期后用户输入先于计时器回调到达。
		console.inputReq.Timelimit = 1;
		Thread.Sleep(20);
		window.TextBox.Text = @"99\n42";
		window.PressEnterKey(true, false);
		await Task.Yield();
		Assert.Single(Lines(), line => line == "ACCEPTED 0");
		Assert.DoesNotContain("ACCEPTED 99", Lines());
		Assert.True(console.IsWaitingEnterKey);
		Assert.False(timer.Enabled);
	});

	[Fact]
	public Task PrimitiveDeadlineWinsBeforeKeyClickAndWheel() => Run(async () =>
	{
		PaintTimedInput();
		await window.ReloadErb();
		console.PressEnterKey(false, "", true);
		void Expire()
		{
			console.inputReq.Timelimit = 1;
			Thread.Sleep(20);
		}
		Expire();
		console.PressPrimitiveKey(Keys.A, Keys.A, Keys.None);
		Assert.Contains("KEY 4", Lines());
		PaintTimedInput();
		Expire();
		Assert.False(console.TryMouseDown(Point.Empty, MouseButtons.Left));
		Assert.Contains("CLICK 4", Lines());
		PaintTimedInput();
		Expire();
		console.MouseWheel(Point.Empty, 120);
		await Task.Yield();
		Assert.Single(Lines(), line => line == "WHEEL 4");
		Assert.False(timer.Enabled);
	}, "@SYSTEM_TITLE\nINPUTMOUSEKEY 60000\nPRINTFORML KEY {RESULT}\nINPUTMOUSEKEY 60000\nPRINTFORML CLICK {RESULT}\nINPUTMOUSEKEY 60000\nPRINTFORML WHEEL {RESULT}\nWAIT\n");

	[Fact]
	public Task ConfirmationCannotReplaceButtonWithCommandEcho() => Run(async () =>
	{
		console.OnPaint(graphics);
		console.PressEnterKey(false, "", false);
		var before = Lines();
		int generation = console.LastButtonGeneration;
		await window.ReloadErb();
		window.TextBox.Text = "@OUTPUTLOG";
		window.PressEnterKey(false, false);
		Assert.Contains(Completed, File.ReadAllText(Program.DefaultLogFile.FullName));
		Assert.Equal(before, Lines());
		window.TextBox.Text = "@PRINT [2]";
		window.PressEnterKey(false, false);
		Assert.Equal(before, Lines());
		Assert.Equal(generation, console.LastButtonGeneration);
		Assert.True(console.IsWaitingEnterKey);
		console.PressEnterKey(false, "", false);
		console.PressEnterKey(false, "2", false);
		Assert.DoesNotContain("ACCEPTED 2", Lines());
		console.PressEnterKey(false, "1", false);
		Assert.Contains("ACCEPTED 1", Lines());
	}, Buttons);

	[Fact]
	public Task MouseDefaultOnlyCommitsBeforeDeadline() => Run(async () =>
	{
		var click = typeof(MainWindow).GetMethod("mainPicBox_MouseDown", PrivateInstance);
		Assert.NotNull(click);
		void Click() => click.Invoke(window, [window.MainPicBox, new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0)]);
		PaintTimedInput();
		await window.ReloadErb();
		console.PressEnterKey(false, "", false);
		Click();
		Assert.Contains("FIRST 7 1", Lines());
		Assert.False(console.IsTimeOut);
		PaintTimedInput();
		console.inputReq.Timelimit = 1;
		Thread.Sleep(20);
		Click();
		Assert.True(console.IsTimeOut);
		Assert.Contains("NEXT 8 0", Lines());
	}, "@SYSTEM_TITLE\nTINPUT 60000, 7, 0, \"\", 1\nPRINTFORML FIRST {RESULT} {RESULT:1}\nRESULT:1 = 0\nTINPUT 60000, 8, 0, \"\", 1\nPRINTFORML NEXT {RESULT} {RESULT:1}\nWAIT\n");

	[Fact]
	public Task ConfirmationMacroCannotSubmitPrimitiveInput() => Run(async () =>
	{
		PaintTimedInput();
		await window.ReloadErb();
		console.PressEnterKey(false, @"\n42", false);
		Assert.True(console.IsWaitingPrimitive);
		Assert.True(timer.Enabled);
		Assert.DoesNotContain("EVENT 99", Lines());
		console.PressPrimitiveKey(Keys.A, Keys.A, Keys.None);
		Assert.Contains("EVENT 3", Lines());
		Assert.False(timer.Enabled);
	}, "@SYSTEM_TITLE\nRESULT = 99\nINPUTMOUSEKEY 60000\nPRINTFORML EVENT {RESULT}\nWAIT\n");

	[Fact]
	public Task PrimitiveTimeoutAfterConfirmationOnlyRunsOnce() => Run(async () =>
	{
		PaintTimedInput();
		await window.ReloadErb();
		await Task.Delay(20);
		console.PressEnterKey(true, "", true);
		Assert.Single(Lines(), line => line == "EVENT 4");
		Assert.False(timer.Enabled);
		Assert.False(console.IsWaitingPrimitive);
	}, "@SYSTEM_TITLE\nINPUTMOUSEKEY 1\nPRINTFORML EVENT {RESULT}\nWAIT\n");

	[Fact]
	public Task ExpiredConfirmationCannotSkipNextInput() => Run(async () =>
	{
		PaintTimedInput();
		await window.ReloadErb();
		await Task.Delay(20);
		window.TextBox.Text = @"\e\n42";
		window.PressEnterKey(false, false);
		Assert.DoesNotContain(Lines(), line => line.StartsWith("ACCEPTED", StringComparison.Ordinal));
		console.PressEnterKey(false, "7", false);
		Assert.Contains("ACCEPTED 7", Lines());
	}, "@SYSTEM_TITLE\nTINPUT 1, 0\nINPUT 5, 0, 1\nPRINTFORML ACCEPTED {RESULT}\nWAIT\n");

	[Fact]
	public Task WarningsBeyondHistoryLimitKeepButton() => Run(async () =>
	{
		console.OnPaint(graphics);
		console.PressEnterKey(false, "", false);
		var before = Lines();
		File.WriteAllText(erb, string.Concat(Enumerable.Repeat("#LOCALSIZE 2\n", 251)) + Buttons, Encoding.UTF8);
		await window.ReloadErb();
		Assert.Contains(Completed, ReportLines());
		console.PressEnterKey(false, "", false);
		Assert.Equal(before, Lines());
		Assert.Equal(251, ReportLines().Count(line => line == "#LOCALSIZE 2"));
		Assert.Equal(251, console.GetLog(true).Split(Environment.NewLine).Count(line => line == "#LOCALSIZE 2"));
		Assert.Contains("one", Lines());
		console.PressEnterKey(false, "1", false);
		Assert.Contains("ACCEPTED 1", Lines());
	}, Buttons);

	[Fact]
	public Task PreloadFailureKeepsUnfinishedLine() => Run(async () =>
	{
		Assert.Contains("PREFIX", Lines());
		using var handle = File.Open(erb, FileMode.Open, FileAccess.Read, FileShare.None);
		await window.ReloadErb();
		Assert.Contains("PREFIX", Lines());
		console.PressEnterKey(false, "", false);
		Assert.Contains("PREFIXAFTER", Lines());
	}, "@SYSTEM_TITLE\nPRINTN PREFIX\nPRINTL AFTER\nWAIT\n");

	[Fact]
	public Task MixedCaseDuplicateRetainsRejectionReason() => Run(async () =>
	{
		File.WriteAllText(erb, Script + Function.Replace("#FUNCTION", "#FUNCTION\n#function"), Encoding.UTF8);
		await window.ReloadErb();
		Assert.True(console.IsError);
		Assert.Contains(Lang.SystemLine.ReloadFailed.Text, ReportLines());
		Assert.Single(ReportLines(), line => line == "#function");
		Assert.Single(ReportLines(), line => line.Contains("test.erb") && line.Contains("CHECK57"));
	}, warningLevel: 3);

	[Fact]
	public Task ExpiredInputWinsOverConfirmationMacro() => Run(async () =>
	{
		PaintTimedInput();
		// 阻塞窗口线程，让超时回调排在消息队列中，再从当前事件启动重载。
		Thread.Sleep(100);
		await window.ReloadErb();
		Assert.Contains(Completed, ReportLines());
		Assert.False(console.IsTimeOut);
		Assert.DoesNotContain("ACCEPTED 0", Lines());
		window.TextBox.Text = @"\n42";
		window.PressEnterKey(false, false);
		Assert.DoesNotContain("ACCEPTED 42", Lines());
		Assert.Single(Lines(), line => line == "ACCEPTED 0");
		Assert.False(timer.Enabled);
	}, Script.Replace("60000", "1"));

	[Fact]
	public Task ExpiredInputAfterPreloadFailureRunsOnce() => Run(async () =>
	{
		PaintTimedInput();
		Thread.Sleep(100);
		using var handle = File.Open(erb, FileMode.Open, FileAccess.Read, FileShare.None);
		await window.ReloadErb();
		Assert.Contains(ReportLines(), line => line.Contains("test.erb"));
		Assert.DoesNotContain(Completed, ReportLines());
		Assert.True(console.IsTimeOut);
		Assert.False(timer.Enabled);
		await Task.Yield();
		Assert.Single(Lines(), line => line == "ACCEPTED 0");
	}, Script.Replace("60000", "1"));

	[Fact]
	public Task FirstPaintDuringReloadDefersCountdownUntilConfirmation() => Run(async () =>
	{
		Assert.False(timer.Enabled);
		Task reload = window.ReloadErb();
		console.OnPaint(graphics);
		Assert.False(timer.Enabled);
		await reload;
		console.OnPaint(graphics);
		Assert.False(timer.Enabled);
		console.PressEnterKey(false, "", false);
		PaintTimedInput();
		await CheckCountdown();
	});

	[Fact]
	public Task RejectReentryUntilConfirmation() => Run(async () =>
	{
		PaintTimedInput();
		var request = console.inputReq;
		var process = GlobalStatic.Process;
		var originalState = process.getCurrentState;
		process.NeedWaitToEventComEnd = true;
		GlobalStatic.ctrlZ.OnSavePrepare(1);
		GlobalStatic.ctrlZ.OnSave();
		GlobalStatic.ctrlZ.Add("42");
		Assert.Equal(1, GlobalStatic.ctrlZ.mLastSave);
		Task reload = window.ReloadErb();
		Assert.True(console.IsInProcess);
		console.GotoTitleAndLoadAndRepeatInput();
		Assert.True(console.IsInProcess);
		Assert.Equal("42", Assert.Single(GlobalStatic.ctrlZ.mInputs));
		await reload;

		// 等待确认时再次重载，不能覆盖原输入请求或重复进入确认流程。
		Assert.Contains(Completed, ReportLines());
		Assert.Same(originalState, process.getCurrentState);
		Assert.True(process.NeedWaitToEventComEnd);
		var confirmation = console.inputReq;
		var output = Lines();
		var report = ReportLines();
		using (File.Open(erb, FileMode.Open, FileAccess.Read, FileShare.None))
		{
			await window.ReloadErb();
			await console.ReloadPartialErb([erb]);
			await console.ReloadFolder("missing");
		}
		window.GotoTitle();
		console.GotoTitleAndLoadAndRepeatInput();
		Assert.Equal(output, Lines());
		Assert.Equal(report, ReportLines());
		Assert.Same(confirmation, console.inputReq);
		Assert.False(timer.Enabled);
		console.PressEnterKey(false, "", true);
		Assert.Same(originalState, process.getCurrentState);
		Assert.True(process.NeedWaitToEventComEnd);
		process.NeedWaitToEventComEnd = false;
		Assert.Same(request, console.inputReq);
		Assert.True(timer.Enabled);
		await console.ReloadPartialErb([erb]);
		Assert.NotSame(request, console.inputReq);
		console.PressEnterKey(true, "", false);
		Assert.Same(request, console.inputReq);
		console.PressEnterKey(false, "42", false);
		Assert.Contains("ACCEPTED 42", Lines());
	});

	[Fact]
	public Task RetryAfterRejectedPreload() => Run(async () =>
	{
		PaintTimedInput();
		var request = console.inputReq;
		var labels = GlobalStatic.LabelDictionary;
		var original = labels.GetNonEventLabel("SYSTEM_TITLE");
		Assert.NotNull(original);
		console.SetRedraw(0);
		var redraw = console.Redraw;
		bool style = console.UseUserStyle;
		Assert.True(Preload.TryGetFileLines(erb, out var source));
		foreach (string locked in new[] { csv, erb })
		{
			using var handle = File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None);
			await CheckRejected(Path.GetFileName(locked));
		}

		// 带 BOM 的损坏 UTF-8 会返回空缓存项，不抛出文件访问异常。
		File.WriteAllBytes(erb, [0xEF, 0xBB, 0xBF, 0xFF]);
		await CheckRejected(string.Format(Lang.Error.FailedOpenFile.Text, "test.erb"));

		async Task CheckRejected(string error)
		{
			var before = Lines();
			await window.ReloadErb();
			console.OnPaint(graphics);
			Assert.Equal(before, Lines());
			Assert.Contains(ReportLines(), line => line.Contains(error, StringComparison.OrdinalIgnoreCase));
			Assert.Contains(Lang.SystemLine.ReloadPreloadFailed.Text, ReportLines());
			Assert.True(Assert.IsType<Button>(Report.AcceptButton).Enabled);
			Assert.Contains(error, console.GetLog(true), StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain(Completed, ReportLines());
			Assert.True(Preload.TryGetFileLines(erb, out var cached));
			Assert.Same(source, cached);
			Assert.Same(original, labels.GetNonEventLabel("SYSTEM_TITLE"));
			Assert.Same(request, console.inputReq);
			Assert.True(timer.Enabled);
			Assert.Equal(redraw, console.Redraw);
			Assert.Equal(style, console.UseUserStyle);
			console.PrintSingleLine("PERSIST");
			Assert.False(console.DisplayLineList[^1].IsTemporary);
		}

		console.SetRedraw(1);
		File.WriteAllText(erb, "#LOCALSIZE 2\n" + Script.Replace("READY", "NEW TITLE"), Encoding.UTF8);
		await window.ReloadErb();
		console.OnPaint(graphics);
		Assert.Contains(Completed, ReportLines());
		Assert.False(timer.Enabled);
		Assert.True(labels.Initialized);
		var updated = labels.GetNonEventLabel("SYSTEM_TITLE");
		Assert.NotNull(updated);
		Assert.NotSame(original, updated);
		console.PressEnterKey(false, "", false);
		Assert.Same(request, console.inputReq);
		Assert.True(timer.Enabled);
		await CheckCountdown();
		console.PressEnterKey(false, "42", false);
		console.OnPaint(graphics);
		Assert.Contains("ACCEPTED 42", Lines());
		window.GotoTitle();
		Assert.Contains("NEW TITLE", Lines());
	});

	[Fact]
	public Task MissingFolderKeepsInputAndAllowsRetry() => Run(async () =>
	{
		PaintTimedInput();
		var request = console.inputReq;
		await console.ReloadFolder(Path.Combine(Program.ErbRoot.FullName, "missing-folder"));
		Assert.Contains(ReportLines(), line => line.Contains("missing-folder"));
		Assert.Same(request, console.inputReq);
		Assert.True(timer.Enabled);
		await console.ReloadFolder(Program.ErbRoot.FullName);
		Assert.Contains(Completed, ReportLines());
		console.PressEnterKey(false, @"\n42", false);
		Assert.Contains("ACCEPTED 42", Lines());
		string log = console.GetLog(false);
		Assert.Contains("missing-folder", log);
		Assert.Contains(Completed, log);
		var path = Path.Combine(Program.GameRoot.FullName, "reload.log");
		Assert.True(console.OutputSystemLog(path));
		Assert.Equal(log, File.ReadAllText(path, Encoding.UTF8));
	});

	[Fact]
	public Task RejectedEncodingRetainsFilePositionAtDefaultWarningLevel() => Run(async () =>
	{
		File.WriteAllBytes(erb, [0xEF, 0xBB, 0xBF, 0xFF]);
		await window.ReloadErb();
		var message = string.Format(Lang.Error.FailedOpenFile.Text, "test.erb");
		int index = Array.IndexOf(ReportLines(), message);
		Assert.True(index >= 0);
		var field = typeof(ReloadDialog).GetField("output", PrivateInstance);
		Assert.NotNull(field);
		var output = Assert.IsType<ReloadOutput>(field.GetValue(Report));
		Assert.Equal(new ScriptPosition("test.erb", -1), output.PositionAt(index));
	});

	[Fact]
	public Task RejectedEncodingKeepsButtons() => Run(async () =>
	{
		console.OnPaint(graphics);
		console.PressEnterKey(false, "", false);
		File.WriteAllBytes(erb, [0xEF, 0xBB, 0xBF, 0xFF]);
		await window.ReloadErb();
		Assert.Contains(ReportLines(), line => line.Contains(Lang.Error.AbnormalEncode.Text));
		console.PressEnterKey(false, "1", false);
		Assert.Contains("ACCEPTED 1", Lines());
	}, Buttons, warningLevel: 0);

	[Fact]
	public Task SuccessfulReloadWithWarningKeepsButtons() => Run(async () =>
	{
		console.OnPaint(graphics);
		console.PressEnterKey(false, "", false);
		File.WriteAllText(erb, "#LOCALSIZE 2\n" + Buttons, Encoding.UTF8);
		await window.ReloadErb();
		Assert.Contains(Completed, ReportLines());
		Assert.Contains(ReportLines(), line => line.Contains("test.erb"));
		console.PressEnterKey(false, "", false);
		console.PressEnterKey(false, "1", false);
		Assert.Contains("ACCEPTED 1", Lines());
	}, Buttons);

	[Fact]
	public Task DebugExecutionResumesOnlyAfterConfirmation() => Run(async () =>
	{
		PaintTimedInput();
		using var dialog = new DebugDialog();
		dialog.SetParent(console);
		var evaluator = GlobalStatic.VEvaluator;
		long initial = evaluator.RESULT;
		Task reload = window.ReloadErb();
		Assert.True(console.IsInProcess);
		CheckBlocked();
		await reload;
		Assert.Contains(Completed, ReportLines());
		CheckBlocked();
		console.PressEnterKey(false, "", false);
		Assert.Equal("573", EditWatch(dialog));
		console.DebugCommand("RESULT = CHECK57()", false, true);
		Assert.Equal(573, evaluator.RESULT);

		void CheckBlocked()
		{
			console.DebugCommand("RESULT = CHECK57()", false, true);
			Assert.Equal(initial, evaluator.RESULT);
			Assert.Empty(EditWatch(dialog));
		}
	}, debug: true);

	[Fact]
	public Task FailedReloadBlocksDebugAndShowsHiddenError() => Run(() => CheckFailure(debug: true), warningLevel: 3, debug: true);

	[Fact]
	public Task ExceptionBeforeFirstPaintStopsTimer() => Run(() => CheckFailure(exception: true));

	[Fact]
	public Task PartialFailureBlocksExecution() => Run(() => CheckFailure(partial: true));

	private async Task CheckFailure(bool debug = false, bool exception = false, bool partial = false)
	{
		if (!exception)
		{
			PaintTimedInput();
		}
		using var dialog = debug ? new DebugDialog() : null;
		if (dialog != null)
		{
			dialog.SetParent(console);
			Assert.Equal("573", EditWatch(dialog));
		}
		string broken = exception ? "@OTHER\nRESULT == 1\n}\n" : "VARI X\n@SYSTEM_TITLE\nWAIT\n" + Function;
		File.WriteAllText(erb, broken, Encoding.UTF8);
		Task failedReload = partial ? console.ReloadPartialErb([erb]) : window.ReloadErb();
		if (exception)
		{
			// 首次绘制落在重载期间时，不能启动尚未开始的倒计时。
			Assert.True(console.IsInProcess);
			console.OnPaint(graphics);
			Assert.False(timer.Enabled);
		}
		await failedReload;
		console.OnPaint(graphics);
		Assert.Contains(ReportLines(), line => line.Contains("test.erb"));
		Assert.DoesNotContain(Completed, ReportLines());
		Assert.Contains(Lang.SystemLine.ReloadFailed.Text, ReportLines());
		Assert.True(console.IsError);
		Assert.True(console.notToTitle);
		Assert.False(timer.Enabled);
		if (dialog != null)
		{
			Assert.Contains("VARI X", ReportLines());
			Assert.Contains("VARI X", console.GetLog(false));
			Assert.NotNull(GlobalStatic.LabelDictionary.GetNonEventLabel("CHECK57"));
			long before = GlobalStatic.VEvaluator.RESULT;
			Assert.NotEqual(573, before);
			console.DebugCommand("RESULT = CHECK57()", false, true);
			Assert.Equal(before, GlobalStatic.VEvaluator.RESULT);
			Assert.Empty(EditWatch(dialog));
		}
		var report = Report;
		_ = report.Handle;
		report.Close();
		Assert.Contains(Lang.SystemLine.ReloadFailed.Text, window.Text);
		Assert.Contains(Lang.SystemLine.ReloadFailed.Text, console.GetLog(true));
		await window.ReloadErb();
		window.GotoTitle();
		Assert.True(console.IsError);
		GlobalStatic.ctrlZ.mLastSave = 1;
		GlobalStatic.ctrlZ.mInputs.Add("42");
		console.GotoTitleAndLoadAndRepeatInput();
		Assert.True(console.IsError);
	}

	private static string EditWatch(DebugDialog dialog)
	{
		var watch = Assert.IsType<ListView>(Assert.Single(dialog.Controls.Find("listViewWatch", true)));
		watch.Items.Clear();
		watch.Items.Add(new ListViewItem(["", ""]));
		var edit = typeof(DebugDialog).GetMethod("listViewWatch_AfterLabelEdit", PrivateInstance);
		Assert.NotNull(edit);
		edit.Invoke(dialog, [watch, new LabelEditEventArgs(0, "CHECK57()")]);
		string value = watch.Items[0].SubItems[1].Text;
		// 编辑与刷新各有入口，切换到监视页后再检查一次。
		watch.Items[0].Text = "CHECK57()";
		var tabs = Assert.IsType<TabControl>(Assert.Single(dialog.Controls.Find("tabControlMain", true)));
		tabs.SelectedTab = Assert.IsType<TabPage>(tabs.TabPages["tabPageWatch"]);
		dialog.UpdateData();
		Assert.Equal(value, watch.Items[0].SubItems[1].Text);
		return value;
	}
}
