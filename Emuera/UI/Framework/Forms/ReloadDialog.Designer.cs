using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace MinorShift.Emuera.Forms;

partial class ReloadDialog
{
	private IContainer components = null;
	private TextBox details;
	private Button dismiss;

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		details = new TextBox();
		dismiss = new Button();
		SuspendLayout();
		//
		// details
		//
		details.Dock = DockStyle.Fill;
		details.Multiline = true;
		details.Name = "details";
		details.ReadOnly = true;
		details.ScrollBars = ScrollBars.Both;
		details.TabIndex = 1;
		details.WordWrap = false;
		details.MouseDoubleClick += Details_MouseDoubleClick;
		//
		// dismiss
		//
		dismiss.Dock = DockStyle.Bottom;
		dismiss.Height = 34;
		dismiss.Name = "dismiss";
		dismiss.TabIndex = 0;
		dismiss.UseVisualStyleBackColor = true;
		dismiss.Click += Dismiss_Click;
		//
		// ReloadDialog
		//
		AcceptButton = dismiss;
		AutoScaleDimensions = new SizeF(96F, 96F);
		AutoScaleMode = AutoScaleMode.Dpi;
		ClientSize = new Size(620, 250);
		Controls.Add(details);
		Controls.Add(dismiss);
		MinimizeBox = false;
		Name = "ReloadDialog";
		ShowInTaskbar = false;
		StartPosition = FormStartPosition.CenterParent;
		ResumeLayout(false);
		PerformLayout();
	}
}
