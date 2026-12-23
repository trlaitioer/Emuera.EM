using System.Windows.Forms;
using MinorShift.Emuera;
using MinorShift.Emuera.Forms;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using MinorShift.Emuera.Runtime.Script;
using Xunit;
using static Emuera.Tests.Runtime.GameTestProcess;
using static Emuera.Tests.Runtime.GameWindowTests;

namespace Emuera.Tests.UI.Framework.Forms;

/// <summary>验证主窗口及设置对话框的多开权限、缩放写回和保存并重启。</summary>
public class MainWindowTests
{
	[Fact]
	public Task ConcurrentStart_SettingsAndRestart() => RunAsync<MainWindowTests>(RunWindow);

	private static void RunWindow(string root)
	{
		Program.SetDirPaths(root);
		using var signals = new Signals<Step>(root);
		Assert.True(signals[Step.Begin].WaitOne(ProcessTimeout));
		var migrated = GameStartup.Start(ConfigData.ReadSettings(), _ => true, _ => throw new Exception());
		migrated?.Dispose();
		Assert.True(migrated?.Migration.UseSaveFolder);

		// 生产重启路径会原样转发参数，让同一个测试应用在新进程中只运行接替检查。
		string[] args = ClassFilter<MainWindowTests>();
		Environment.SetEnvironmentVariable(RestartParent, Environment.ProcessId.ToString());
		try
		{
			using var replacement = Program.RunGame(args, [], window =>
			{
				// 限制窗口尺寸，覆盖小桌面上 WinForms 会截断连续放大的情况。
				window.MaximumSize = new System.Drawing.Size(1024, 768);
				CheckJoiningInstance(window, signals);
				CheckGeometry(window);
				CheckPartialSave(window);
				SaveAndRestart(window);
			});
			Assert.Equal(args, Program.RestartArguments);
			Assert.NotNull(replacement);
			Assert.True(replacement.WaitForExit(ProcessTimeout));
			Assert.Equal(0, replacement.ExitCode);
		}
		finally
		{
			Environment.SetEnvironmentVariable(RestartParent, null);
		}
	}

	private static void ResizeWidthBy(MainWindow window, int delta)
	{
		int width = window.Width + delta;
		int previous = Config.WindowX;
		window.Width = width;
		Assert.Equal(width, window.Width);
		Assert.NotEqual(previous, Config.WindowX);
	}

	private static void CheckJoiningInstance(MainWindow window, Signals<Step> signals)
	{
		Assert.True(KeyMacro.TrySetMacro(0, 0, "original"));
		// 打开时仍有写权限。提交前另一个实例加入，两种保存都必须被拦截。
		byte[] before = File.ReadAllBytes(ConfigData.ConfigPath.FullName);
		byte[] json = File.ReadAllBytes(JSONConfig.ConfigFilePath.FullName);
		window.ShowConfigDialog(dialog =>
		{
			Assert.True(Find<Button>(dialog, "buttonReboot").Enabled);
			Find<CheckBox>(dialog, "checkBox24").Checked = false;
			Find<CheckBox>(dialog, "_useNewRandom").Checked = true;
			signals[Step.Running].Set();
			Assert.True(signals[Step.Joined].WaitOne(ProcessTimeout));
			Assert.Equal(Dialog.ReadOnlyMessage, dialog.TrySaveAndClose(ConfigDialogResult.Save));
			Assert.Equal(Dialog.ReadOnlyMessage, dialog.TrySaveAndClose(ConfigDialogResult.SaveReboot));
			Assert.Equal(ConfigDialogResult.Cancel, dialog.Result);
		});
		Assert.Null(Program.RestartArguments);
		Assert.False(JSONConfig.Data.UseNewRandom);
		CheckReadOnly(window);
		Assert.Equal(before, File.ReadAllBytes(ConfigData.ConfigPath.FullName));
		Assert.Equal(json, File.ReadAllBytes(JSONConfig.ConfigFilePath.FullName));
		signals[Step.CheckedUi].Set();
		Assert.True(signals[Step.Single].WaitOne(ProcessTimeout));
		CheckTemporaryResize(window);
		Assert.False(GameLock.Writable);
		Assert.Null(window.PendingGeometry);
		var beforeCheck = DiskGeometry();
		ResizeWidthBy(window, 45);
		var resized = RuntimeGeometry();
		signals[Step.Resized].Set();
		Assert.True(signals[Step.GateReleased].WaitOne(ProcessTimeout));
		window.SaveWindowGeometry();
		Assert.NotEqual(beforeCheck, resized);
		Assert.Equal(resized, DiskGeometry());
	}

	private static void CheckTemporaryResize(MainWindow window)
	{
		window.SaveWindowGeometry();
		Assert.NotEqual(Config.WindowX, ConfigData.ReadSettings().GetConfigValue<int>(ConfigCode.WindowX));
		// 还原窗口会再次发出 Resize，客户区尺寸未改变时仍须保留临时调整的来源。
		var beforeRestore = DiskGeometry();
		var onResize = typeof(Control).GetMethod("OnResize", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
		Assert.NotNull(onResize);
		onResize.Invoke(window, [EventArgs.Empty]);
		window.SaveWindowGeometry();
		Assert.Equal(beforeRestore, DiskGeometry());
	}

	private static void CheckPartialSave(MainWindow window)
	{
		// 主配置已写入时取消 JSON 重试，也不能在退出时覆盖用户明确设置的宽度。
		ResizeWidthBy(window, -40);
		using (File.OpenRead(JSONConfig.ConfigFilePath.FullName))
		{
			window.ShowConfigDialog(dialog =>
			{
				Find<NumericUpDown>(dialog, "numericUpDown2").Value = 876;
				Assert.NotNull(dialog.TrySaveAndClose(ConfigDialogResult.SaveReboot));
				Assert.Equal(ConfigDialogResult.Cancel, dialog.Result);
			});
		}
		window.SaveWindowGeometry();
		Assert.Equal(876, DiskGeometry().Width);
		// 自动合并的尺寸在 JSON 写入失败后仍应保留，再次提交不能用旧控件值覆盖。
		ResizeWidthBy(window, 60);
		var partial = RuntimeGeometry();
		window.ShowConfigDialog(dialog =>
		{
			using (File.OpenRead(JSONConfig.ConfigFilePath.FullName))
			{
				Assert.NotNull(dialog.TrySaveAndClose(ConfigDialogResult.SaveReboot));
				Assert.Equal(ConfigDialogResult.Cancel, dialog.Result);
				Assert.Equal(partial, DiskGeometry());
			}
			Assert.Null(dialog.TrySaveAndClose(ConfigDialogResult.Save));
		});
		Assert.Equal(partial, DiskGeometry());
	}

	private static void SaveAndRestart(MainWindow window)
	{
		using (var checking = new GameLock())
		{
			ResizeWidthBy(window, -130);
			window.Height -= 80;
		}
		var resized = RuntimeGeometry();
		Assert.NotEqual(resized, DiskGeometry());
		window.ShowConfigDialog(dialog =>
		{
			Find<CheckBox>(dialog, "checkBox6").Checked = false;
			Find<CheckBox>(dialog, "checkBox24").Checked = false;
			Assert.Null(dialog.TrySaveAndClose(ConfigDialogResult.SaveReboot));
		});
		Assert.True(Config.UseSaveFolder);
		Assert.Equal(resized, DiskGeometry());
	}

	private static void CheckReadOnly(MainWindow window)
	{
		window.ShowConfigDialog(dialog =>
		{
			Assert.True(Find<TabControl>(dialog, "tabControl").Enabled);
			Assert.False(Find<CheckBox>(dialog, "checkBox24").Enabled);
			Assert.False(Find<Button>(dialog, "buttonSave").Enabled);
			Assert.False(Find<Button>(dialog, "buttonReboot").Enabled);
			Assert.False(Find<CheckBox>(dialog, "_useNewRandom").Enabled);
		});
		using var debug = new DebugDialog();
		using var settings = new DebugConfigDialog();
		settings.SetConfig(debug);
		Assert.False(Find<Button>(settings, "buttonSave").Enabled);
		Assert.False(settings.SaveConfig());
		Assert.False(File.Exists(ConfigData.ConfigDebugPath.FullName));
		Assert.False(window.TrySetClipboard(true));
		Assert.False(Config.CBUseClipboard);
		Assert.False(KeyMacro.TrySetMacro(0, 0, "changed"));
		Assert.Equal("original", KeyMacro.GetMacro(0, 0));
		Assert.False(KeyMacro.SaveMacro());
		Assert.False(File.Exists(KeyMacro.MacroPath.FullName));
		using (var checking = new GameLock())
		{
			ResizeWidthBy(window, -60);
			Assert.Null(window.PendingGeometry);
		}
		window.SaveWindowGeometry();
	}

	private static void CheckGeometry(MainWindow window)
	{
		ResizeWidthBy(window, 90);
		window.Height += 100;
		var resized = RuntimeGeometry();
		Assert.NotEqual(DiskGeometry(), resized);
		window.ShowConfigDialog(dialog =>
		{
			Find<NumericUpDown>(dialog, "numericUpDown4").Value = 6234;
			Assert.Null(dialog.TrySaveAndClose(ConfigDialogResult.Save));
		});
		window.SaveWindowGeometry();
		Assert.Equal(6234, ConfigData.ReadSettings().GetConfigValue<int>(ConfigCode.MaxLog));
		Assert.Equal(resized, DiskGeometry());

		// 用户在设置中明确修改宽度时，退出写回不能覆盖用户的选择。
		ResizeWidthBy(window, -100);
		window.ShowConfigDialog(dialog =>
		{
			Find<NumericUpDown>(dialog, "numericUpDown2").Value = 900;
			Assert.Null(dialog.TrySaveAndClose(ConfigDialogResult.Save));
		});
		window.SaveWindowGeometry();
		Assert.Equal((900, resized.Height, resized.FontSize, resized.LineHeight), DiskGeometry());

		// 明确保存以后再次调整窗口，应按最后一次缩放写回。
		ResizeWidthBy(window, 60);
		window.SaveWindowGeometry();
		Assert.Equal(RuntimeGeometry(), DiskGeometry());
	}

	private static (int Width, int Height, int FontSize, int LineHeight) RuntimeGeometry() =>
		(Config.WindowX, Config.WindowY, Config.FontSize, Config.LineHeight);

	private static (int Width, int Height, int FontSize, int LineHeight) DiskGeometry()
	{
		var settings = ConfigData.ReadSettings();
		return (settings.GetConfigValue<int>(ConfigCode.WindowX), settings.GetConfigValue<int>(ConfigCode.WindowY),
			settings.GetConfigValue<int>(ConfigCode.FontSize), settings.GetConfigValue<int>(ConfigCode.LineHeight));
	}

	private static T Find<T>(Form form, string name) where T : Control => Assert.IsType<T>(Assert.Single(form.Controls.Find(name, true)));
}
