using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using System;
using System.Windows.Forms;

namespace MinorShift.Emuera.Forms;

internal sealed partial class ReloadDialog : Form
{
	private readonly ReloadOutput output;
	private readonly Func<ScriptPosition, bool> openSource;
	private Action<bool>? confirm;

	internal ReloadDialog(ReloadOutput output, Func<ScriptPosition, bool> openSource)
	{
		InitializeComponent();
		this.output = output;
		this.openSource = openSource;
	}

	// Keep the main window's input box active for macros and mouse/keyboard confirmation.
	protected override bool ShowWithoutActivation => true;

	internal void UpdateReport(string status, bool loading, Action<bool>? confirmation = null)
	{
		confirm = confirmation;
		Text = status;
		dismiss.Text = confirmation == null ? Lang.UI.DebugDialog.Close.Text : Lang.UI.ReloadDialog.Confirm.Text;
		dismiss.Enabled = !loading;
		details.Text = string.Join(Environment.NewLine, output.Lines);
		details.Select(0, 0);
		details.ScrollToCaret();
	}

	private void Details_MouseDoubleClick(object? sender, MouseEventArgs e)
	{
		int index = details.GetLineFromCharIndex(details.GetCharIndexFromPosition(e.Location));
		if (output.PositionAt(index) is { } source && !openSource(source))
		{
			MessageBox.Show(this, Lang.Error.FailedOpenEditor.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}

	private void Dismiss_Click(object? sender, EventArgs e) => Close();

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if (dismiss.Enabled && keyData is Keys.Enter or Keys.Escape)
		{
			if (keyData == Keys.Escape && confirm is { } skip)
			{
				confirm = null;
				skip(true);
			}
			else
			{
				Close();
			}
			return true;
		}
		return base.ProcessCmdKey(ref msg, keyData);
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		base.OnFormClosing(e);
		if (!e.Cancel && e.CloseReason == CloseReason.UserClosing && confirm is { } accept)
		{
			confirm = null;
			accept(false);
		}
	}
}
