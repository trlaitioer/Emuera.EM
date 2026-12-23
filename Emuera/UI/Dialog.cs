using System.Windows.Forms;
using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Config;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;

internal static class Dialog
{
	public enum Result
	{
		Yes,
		No
	}

	public static void Show(string text)
	{
		MessageBox.Show(text);
	}

	public static void Show(string title, string text)
	{
		MessageBox.Show(text, title);
	}

	public static string ReadOnlyMessage => Program.AnalysisMode ? TrMessageBox.AnalysisReadOnly.Text : TrMessageBox.ConfigReadOnly.Text;

	public static void ShowReadOnlySettings(Label message, params Control[] controls)
	{
		foreach (Control control in controls)
		{
			control.Enabled = false;
		}

		message.Text = ReadOnlyMessage;
	}

	public static void ShowConfigWriteError(string path)
	{
		if (ConfigStore.Writable)
		{
			ShowConfigSaveError(path);
		}
		else
		{
			Show(TrMessageBox.ConfigError.Text, ReadOnlyMessage);
		}
	}

	public static void ShowConfigSaveError(string path)
	{
		Show(TrMessageBox.ConfigError.Text, string.Format(TrMessageBox.ConfigSaveFailed.Text, path));
	}

	public static bool ShowPrompt(string title, string text)
	{
		DialogResult result = MessageBox.Show(text, title, MessageBoxButtons.YesNo);
		return result switch
		{
			DialogResult.Yes => true,
			_ => false
		};
	}
}
