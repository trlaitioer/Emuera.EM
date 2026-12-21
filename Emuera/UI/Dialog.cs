using System.Windows.Forms;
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
