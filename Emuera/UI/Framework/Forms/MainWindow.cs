using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using MinorShift.Emuera.UI;
using MinorShift.Emuera.UI.Game;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;
using System.ComponentModel;

namespace MinorShift.Emuera.Forms;

internal sealed partial class MainWindow : Form
{
	public MainWindow(string[] args)
	{
		InitializeComponent();
		_args = args;

		if (Program.DebugMode)
		{
			デバッグモードで再起動ToolStripMenuItem.Visible = false;
			デバッグToolStripMenuItem.Visible = true;
		}

		#region EM_私家版_Emuera多言語化改造

		SetLanguageOptions();

		#endregion

		mainPicBox.SetStyle();
		initControlSizeAndLocation();
		lastClientSize = ClientSize;
		richTextBox1.ForeColor = Config.ForeColor;
		richTextBox1.BackColor = Config.BackColor;
		mainPicBox.BackColor = Config.BackColor; //これは実際には使用されないはず

		mainPicBox.BackColor = Config.BackColor; //これは実際には使用されないはず

		BackColor = Config.BackColor;

		richTextBox1.Font = Config.DefaultFont;
		richTextBox1.LanguageOption = RichTextBoxLanguageOptions.UIFonts;
		folderSelectDialog.SelectedPath = Program.ErbRoot.FullName;
		folderSelectDialog.ShowNewFolderButton = false;

		openFileDialog.InitialDirectory = Program.ErbRoot.FullName;
		openFileDialog.FileName = "";
		openFileDialog.Multiselect = true;
		openFileDialog.RestoreDirectory = true;
		string Emuera_verInfo = AssemblyData.EmueraVersionText;
		EmuVerToolStripTextBox.Text = Emuera_verInfo;

		console = new EmueraConsole(this);
		macroMenuItems[0] = マクロ01ToolStripMenuItem;
		macroMenuItems[1] = マクロ02ToolStripMenuItem;
		macroMenuItems[2] = マクロ03ToolStripMenuItem;
		macroMenuItems[3] = マクロ04ToolStripMenuItem;
		macroMenuItems[4] = マクロ05ToolStripMenuItem;
		macroMenuItems[5] = マクロ06ToolStripMenuItem;
		macroMenuItems[6] = マクロ07ToolStripMenuItem;
		macroMenuItems[7] = マクロ08ToolStripMenuItem;
		macroMenuItems[8] = マクロ09ToolStripMenuItem;
		macroMenuItems[9] = マクロ10ToolStripMenuItem;
		macroMenuItems[10] = マクロ11ToolStripMenuItem;
		macroMenuItems[11] = マクロ12ToolStripMenuItem;
		foreach (ToolStripMenuItem item in macroMenuItems)
		{
			item.Click += マクロToolStripMenuItem_Click;
		}

		richTextBox1.MouseWheel += richTextBox1_MouseWheel;
		mainPicBox.MouseWheel += richTextBox1_MouseWheel;
		vScrollBar.MouseWheel += richTextBox1_MouseWheel;


		richTextBox1.KeyDown += richTextBox1_KeyDown;

		#region EM_私家版_INPUT系機能拡張

		richTextBox1.KeyUp += richTextBox1_ModifierRecorder_KeyUp;
		richTextBox1.KeyDown += richTextBox1_ModifierRecorder_KeyDown;

		#endregion

		#region EM_私家版_Emuera多言語化改造

		UpdateMacroGroupFont();
		Disposed += (_, _) => macroGroupFont?.Dispose();
		SetInputFont(Config.FontSize);

		#endregion

		#region EM_textbox位置指定拡張

		textBoxInfo.Left = richTextBox1.Left;
		textBoxInfo.Top = richTextBox1.Top;
		textBoxInfo.Size = richTextBox1.Size;
		textBoxState = TextBoxState.Unchanged;
		vScrollBar.ValueChanged += textBoxHandleScrollValueChanged;

		#endregion
	}

	private readonly ToolStripMenuItem[] macroMenuItems = new ToolStripMenuItem[KeyMacro.MaxFkey];

	//private System.Diagnostics.FileVersionInfo emueraVer = System.Diagnostics.FileVersionInfo.GetVersionInfo(System.Reflection.Assembly.GetExecutingAssembly().Location);
	public PictureBox MainPicBox => mainPicBox;
	public VScrollBar ScrollBar => vScrollBar;
	public RichTextBox TextBox => richTextBox1;

	public ToolTip ToolTip => toolTipButton;

	// Assigned by the constructor and nulled by MainWindow_FormClosing, which disposes it. Every
	// `console!` below sits in an event handler that can only run while the window is alive; the
	// `console == null` guards cover the window between InitializeComponent and the assignment.
	private EmueraConsole? console;

	#region EM_私家版_Icon指定機能

	public void SetupIcon(Icon icon)
	{
		Icon = icon;
	}

	#endregion

	#region EM_私家版_Emuera多言語化改造

	public void TranslateUI()
	{
		fileToolStripMenuItem.Text = Lang.UI.MainWindow.File.Text;
		rebootToolStripMenuItem.Text = Lang.UI.MainWindow.File.Restart.Text;
		デバッグモードで再起動ToolStripMenuItem.Text = Lang.UI.MainWindow.File.RestartDebug.Text;
		ログをクリップボードにコピーToolStripMenuItem.Text = Lang.UI.MainWindow.File.CopyLogToClipboard.Text;
		ログを保存するSToolStripMenuItem.Text = Lang.UI.MainWindow.File.SaveLog.Text;
		タイトルへ戻るTToolStripMenuItem.Text = Lang.UI.MainWindow.File.BackToTitle.Text;
		コードを読み直すcToolStripMenuItem.Text = Lang.UI.MainWindow.File.ReloadAllScripts.Text;
		フォルダを読み直すFToolStripMenuItem.Text = Lang.UI.MainWindow.File.ReloadFolder.Text;
		ファイルを読み直すFToolStripMenuItem.Text = Lang.UI.MainWindow.File.ReloadScriptFile.Text;
		リソースフォルダを読み直すToolStripMenuItem.Text = Lang.UI.MainWindow.File.ReloadResource.Text;
		exitToolStripMenuItem.Text = Lang.UI.MainWindow.File.Exit.Text;
		openFileDialog.Filter = Lang.UI.MainWindow.FileFilter.Text + " (*.erb)|*.erb";

		デバッグToolStripMenuItem.Text = Lang.UI.MainWindow.Debug.Text;
		デバッグウインドウを開くToolStripMenuItem.Text = Lang.UI.MainWindow.Debug.OpenDebugWindow.Text;
		デバッグ情報の更新ToolStripMenuItem.Text = Lang.UI.MainWindow.Debug.UpdateDebugInfo.Text;

		ツールToolStripMenuItem.Text = Lang.UI.MainWindow.Tools.Text;
		ウィンドウズームをリセットToolStripMenuItem.Text = Lang.UI.MainWindow.Tools.ResetZoom.Text;
		クリップボードにコピーToolStripMenuItem.Text = Lang.UI.MainWindow.Tools.CopyToClipboard.Text;

		ヘルプHToolStripMenuItem.Text = Lang.UI.MainWindow.Help.Text;
		コンフィグCToolStripMenuItem.Text = Lang.UI.MainWindow.Help.Config.Text;

		LanguageToolStripMenuItem.Text = Lang.UI.MainWindow.Language.Text;
		systemLanguageMenuItem.Text = Lang.UI.MainWindow.Language.FollowSystem.Text;

		マクロToolStripMenuItem.Text = Lang.UI.MainWindow.ContextMenu.KeyMacro.Text;
		for (int i = 0; i < マクロToolStripMenuItem.DropDownItems.Count; i++)
		{
			マクロToolStripMenuItem.DropDownItems[i].Text = Lang.UI.MainWindow.ContextMenu.KeyMacro.Text + i.ToString("D2");
		}

		マクログループToolStripMenuItem.Text = Lang.UI.MainWindow.ContextMenu.KeyMacroGroup.Text;
		for (int i = 0; i < マクログループToolStripMenuItem.DropDownItems.Count; i++)
		{
			マクログループToolStripMenuItem.DropDownItems[i].Text = Lang.UI.MainWindow.ContextMenu.KeyMacroGroup.Group.Text + i;
		}

		切り取り.Text = Lang.UI.MainWindow.ContextMenu.Cut.Text;
		コピー.Text = Lang.UI.MainWindow.ContextMenu.Copy.Text;
		貼り付け.Text = Lang.UI.MainWindow.ContextMenu.Paste.Text;
		削除.Text = Lang.UI.MainWindow.ContextMenu.Delete.Text;
		実行.Text = Lang.UI.MainWindow.ContextMenu.Execute.Text;
	}

	#endregion

	#region EM_textbox位置指定拡張

	private void textBoxHandleScrollValueChanged(object? sender, EventArgs e)
	{
		if (TextBoxIgnoreScrollBarChanges)
		{
			return;
		}

		if (vScrollBar.Value < vScrollBar.Maximum && TextBoxPosChanged)
		{
			ScrollBackTextBoxPos();
		}
		else if (vScrollBar.Value == vScrollBar.Maximum && TextBoxPosScrolledBack)
		{
			ApplyTextBoxChanges();
		}
	}

	private struct TextBoxInfo
	{
		public int Top, Left;
		public Size Size;
	}

	private readonly TextBoxInfo textBoxInfo;
	private TextBoxInfo nextTextBoxInfo;

	private enum TextBoxState
	{
		Unchanged,
		WatingToChange,
		Changed,
		ScrollBack
	};

	private TextBoxState textBoxState;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool TextBoxIgnoreScrollBarChanges { get; set; }

	public bool TextBoxPosChanged => textBoxState == TextBoxState.Changed;
	public bool TextBoxPosScrolledBack => textBoxState == TextBoxState.ScrollBack;
	public bool TextBoxPosWatingToChange => textBoxState == TextBoxState.WatingToChange;

	public void SetTextBoxPos(int xOffset, int yOffset, int width)
	{
		nextTextBoxInfo.Left = Math.Max(0, Math.Min(xOffset, ClientSize.Width - 50));
		nextTextBoxInfo.Top = Math.Min(Math.Max(ClientSize.Height - yOffset - richTextBox1.Height, 0), ClientSize.Height - richTextBox1.Height);
		nextTextBoxInfo.Size = new Size(Math.Max(50, Math.Min(width, ClientSize.Width - richTextBox1.Left)), richTextBox1.Size.Height);
		textBoxState = TextBoxState.WatingToChange;
	}

	public void ResetTextBoxPos()
	{
		SetTextBoxPos(textBoxInfo);
		textBoxState = TextBoxState.Unchanged;
	}

	public void ScrollBackTextBoxPos()
	{
		SetTextBoxPos(textBoxInfo);
		textBoxState = TextBoxState.ScrollBack;
	}

	public void ApplyTextBoxChanges()
	{
		if (TextBoxPosWatingToChange || TextBoxPosScrolledBack)
		{
			SetTextBoxPos(nextTextBoxInfo);
			textBoxState = TextBoxState.Changed;
		}
	}

	private void SetTextBoxPos(TextBoxInfo info)
	{
		richTextBox1.Left = info.Left;
		richTextBox1.Top = info.Top;
		richTextBox1.Size = info.Size;
		textBoxBottomOffset = ClientSize.Height - info.Top - info.Size.Height;
	}

	#endregion

	#region EE_textbox拡張

	public void ChangeTextBox(string str)
	{
		richTextBox1.Text = str;
	}

	#endregion

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		//1823 INPUTMOUSEKEY Key入力全てを捕まえてERB側で処理する
		//if (console != null && console.IsWaitingPrimitiveKey)
		if (console is { IsWaitingPrimitive: true })
		{
			return false;
		}

		#region EE_ホットキー拡張

		DialogResult result;
		switch (keyData & Keys.KeyCode)
		{
			case Keys.B when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				if (WindowState != FormWindowState.Minimized)
				{
					WindowState = FormWindowState.Minimized;
					return true;
				}

				break;
			case Keys.C when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			case Keys.Insert when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				if (string.IsNullOrEmpty(TextBox.SelectedText))
				{
					ClipBoardDialog dialog = new() { StartPosition = FormStartPosition.CenterParent };
					dialog.Setup(console!);
					dialog.ShowDialog();
					return true;
				}

				break;
			case Keys.O when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			case Keys.Insert when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				if (TryStartScriptFileReload())
				{
					return true;
				}

				break;
			case Keys.T when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			case Keys.Insert when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			{
				bool doit = true;
				{
					if (console == null)
					{
						doit = false;
					}

					if (console is { IsInProcess: true })
					{
						MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
						doit = false;
					}

					if (console!.notToTitle)
					{
						if (console.byError)
						{
							MessageBox.Show(TrMessageBox.ErrorInAnalysisMode.Text);
						}
						else
						{
							MessageBox.Show(TrMessageBox.CanNotReturnToTitle.Text);
						}

						doit = false;
					}

					if (doit)
					{
						result = MessageBox.Show(TrMessageBox.ReturnToTitleAsk.Text, TrMessageBox.ReturnToTitle.Text,
							MessageBoxButtons.OKCancel);
						if (result != DialogResult.OK)
						{
							doit = false;
						}

						if (doit)
						{
							GotoTitle();
							return true;
						}
					}
				}
				break;
			}
			case Keys.R when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			case Keys.Insert when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				result = MessageBox.Show(TrMessageBox.RestartAsk.Text, TrMessageBox.Restart.Text, MessageBoxButtons.OKCancel);
				if (result == DialogResult.OK)
				{
					Reboot();
					return true;
				}

				break;
			case Keys.V when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
			case Keys.Insert when (keyData & Keys.Modifiers & Keys.Shift) == Keys.Shift:
				if (Clipboard.GetDataObject() == null || !Clipboard.ContainsText())
				{
					return true;
				}
				else
				{
					//The call above returned non-null, so the clipboard has a data object here
					if (Clipboard.GetDataObject()!.GetDataPresent(DataFormats.Text))
					{
						TextBox.Paste(DataFormats.GetFormat(DataFormats.UnicodeText));
					}

					return true;
				}
			//else if (((int)keyData == (int)Keys.Control + (int)Keys.D) && Program.DebugMode)
			//{
			//    console.OpenDebugDialog();
			//    return true;
			//}
			//else if (((int)keyData == (int)Keys.Control + (int)Keys.R) && Program.DebugMode)
			//{
			//    if ((console.DebugDialog != null) && (console.DebugDialog.Created))
			//        console.DebugDialog.UpdateData();
			//}

			#region EE_AnchorのCB機能移植

			case Keys.Up when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				if (Config.CBUseClipboard && console!.CBProc.ScrollUp(1))
				{
					return true;
				}

				break;
			case Keys.Down when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				if (Config.CBUseClipboard && console!.CBProc.ScrollDown(1))
				{
					return true;
				}

				break;

			#endregion

			//HOTKEY STATE
			case Keys.D when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				hotkeyState.Toggle();
				break;
			default:
				//if ((keyData & Keys.Modifiers & Keys.Alt) == Keys.Alt) return true;
				if (Config.UseKeyMacro)
				{
					int keyCode = (int)(keyData & Keys.KeyCode);
					bool shiftPressed = (keyData & Keys.Modifiers) == Keys.Shift;
					bool ctrlPressed = (keyData & Keys.Modifiers) == Keys.Control;
					bool unPressed = (keyData & Keys.Modifiers) == 0;
					if (keyCode is >= (int)Keys.F1 and <= (int)Keys.F12)
					{
						int macroNum = keyCode - (int)Keys.F1;
						if (shiftPressed)
						{
							if (!string.IsNullOrEmpty(richTextBox1.Text) && !KeyMacro.TrySetMacro(macroNum, macroGroup, richTextBox1.Text))
							{
								Dialog.Show(TrMessageBox.ConfigError.Text, Dialog.ReadOnlyMessage);
							}

							return true;
						}
						else if (unPressed)
						{
							richTextBox1.Text = KeyMacro.GetMacro(macroNum, macroGroup);
							richTextBox1.SelectionStart = richTextBox1.Text.Length;
							return true;
						}
					}
					else if (ctrlPressed)
					{
						int newGroupNum = -1;
						if (keyCode is >= (int)Keys.D0 and <= (int)Keys.D9)
						{
							newGroupNum = keyCode - (int)Keys.D0;
						}
						else if (keyCode is >= (int)Keys.NumPad0 and <= (int)Keys.NumPad9)
						{
							newGroupNum = keyCode - (int)Keys.NumPad0;
						}

						if (newGroupNum >= 0)
						{
							setNewMacroGroup(newGroupNum);
						}
					}
				}

				break;
			case Keys.Z when (keyData & Keys.Modifiers & Keys.Control) == Keys.Control:
				console?.GotoTitleAndLoadAndRepeatInput();
				break;
		}

		return base.ProcessCmdKey(ref msg, keyData);
	}

		#endregion


	protected override void WndProc(ref Message m)
	{
		const int WM_SYSCOMMAND = 0x112;
		//const int WM_MOUSEWHEEL = 0x020A;
		const int SC_MOVE = 0xf010;
		const int SC_MAXIMIZE = 0xf030;

		// WM_SYSCOMMAND (SC_MOVE) を無視することでフォームを移動できないようにする
		switch (m.Msg)
		{
			case WM_SYSCOMMAND:
			{
				int wparam = m.WParam.ToInt32() & 0xfff0;
				switch (wparam)
				{
					case SC_MOVE:
						//if (WindowState == FormWindowState.Maximized)
						//	return;
						break;
					case SC_MAXIMIZE:
						SetMaximizedBounds();
						break;
				}

				break;
			}

			//MouseWheelイベントをここで処理しようと思ったけどなんかここまで来ない (Windows 7)
			//case WM_MOUSEWHEEL:
			//	{
			//		if (!vScrollBar.Enabled)
			//			break;
			//		if (console == null)
			//			break;
			//		//int wparam_hiword = m.WParam.ToInt32() >> 16;
			//		int move = (m.WParam.ToInt32() >> 16) / 120 * -1;
			//		if ((vScrollBar.Value == vScrollBar.Maximum && move > 0) || (vScrollBar.Value == vScrollBar.Minimum && move < 0))
			//			break;
			//		int value = vScrollBar.Value + move;
			//		if (value >= vScrollBar.Maximum)
			//			vScrollBar.Value = vScrollBar.Maximum;
			//		else if (value <= vScrollBar.Minimum)
			//			vScrollBar.Value = vScrollBar.Minimum;
			//		else
			//			vScrollBar.Value = value;
			//		bool force_refresh = (vScrollBar.Value == vScrollBar.Maximum) || (vScrollBar.Value == vScrollBar.Minimum);

			//		//ボタンとの関係をチェック
			//		if (Config.UseMouse)
			//			force_refresh = console.MoveMouse(mainPicBox.PointToClient(Control.MousePosition)) || force_refresh;
			//		//上端でも下端でもなくボタン選択状態のアップデートも必要ないなら描画を控えめに。
			//		console.RefreshStrings(force_refresh);

			//		break;
			//	}
		}

		base.WndProc(ref m);
	}

	private async void Init(object sender, EventArgs e)
	{
		await console!.Initialize();
	}

	/// <summary>
	/// 1819 リサイズ時の処理を全廃しAnchor&Dock処理にマルナゲ
	/// 初期設定のみここで行う。ついでに再起動時の位置・サイズ処理も追加
	/// </summary>
	private void initControlSizeAndLocation()
	{
		//Windowのサイズ設定
		int winWidth = Config.WindowX + vScrollBar.Width;
		int winHeight = Config.WindowY;
		bool winMaximize = false;
		if (Config.SizableWindow)
		{
			FormBorderStyle = FormBorderStyle.Sizable;
			MaximizeBox = true;
			winMaximize = Config.WindowMaximixed;
		}
		else
		{
			FormBorderStyle = FormBorderStyle.Fixed3D;
			MaximizeBox = false;
		}

		if (Config.UseMenu)
		{
			menuStrip.Enabled = true;
			menuStrip.Visible = true;
			winHeight += menuStrip.Height;
			menuHeight = menuStrip.Height;
		}
		else
		{
			menuStrip.Enabled = false;
			menuStrip.Visible = false;
			menuHeight = 0;
		}

		//Windowの位置設定
		if (Config.SetWindowPos)
		{
			StartPosition = FormStartPosition.Manual;
			Location = new Point(Config.WindowPosX, Config.WindowPosY);
		}
		else if (!winMaximize)
		{
			StartPosition = FormStartPosition.Manual;
		}

		ClientSize = new Size(winWidth, winHeight);

		//EmuVerToolStripTextBox.Location = new Point(Config.WindowX - vScrollBar.Width - EmuVerToolStripTextBox.Width, 3);

		//every zoom step is computed from these sizes
		baseCanvasWidth = Config.WindowX;
		baseFontSize = Config.FontSize;
		baseLineHeight = Config.LineHeight;
		baseScrollBarWidth = vScrollBar.Width;

		minimamY = 100;
		if (minimamY < menuHeight + (Config.LineHeight * 2))
		{
			minimamY = menuHeight + (Config.LineHeight * 2);
		}

		if (minimamY > Height)
		{
			minimamY = Height;
		}

		if (maximamY < Height)
		{
			maximamY = Height;
		}

		layoutControls(Config.LineHeight, baseScrollBarWidth);

		if (Config.SizableWindow)
		{
			MinimumSize = new Size(MinWindowWidth(), minimamY);
			MaximumSize = new Size(int.MaxValue, maximamY);
		}
		else
		{
			MinimumSize = Size;
			MaximumSize = Size;
		}

		if (winMaximize)
		{
			SetMaximizedBounds();
			WindowState = FormWindowState.Maximized;
		}
	}

	#region Runtime window zoom

	/// <summary>Layout at startup. Every zoom step is computed from this size.</summary>
	private int baseCanvasWidth;

	private int baseFontSize;
	private int baseLineHeight;
	private int baseScrollBarWidth;

	/// <summary>Height of the menu (0 when Config.UseMenu is false)</summary>
	private int menuHeight;

	private int minimamY;
	private int maximamY = 2560;

	/// <summary>While dragging, the commit is deferred and a preview is shown</summary>
	private bool resizing;
	private Size lastClientSize;
	internal WindowGeometry? PendingGeometry { get; private set; }

	//Null until SetInputFont builds the first one
	private Font? inputPreviewFont;

	/// <summary>Distance of the input box from the bottom edge, also kept when a script sets the position</summary>
	private int textBoxBottomOffset;

	/// <summary>
	/// Lays out the controls from the current ClientSize, line height and scroll bar width.
	/// </summary>
	private void layoutControls(int lineHeight, int scrollBarWidth)
	{
		int canvasWidth = Math.Max(1, ClientSize.Width - scrollBarWidth);
		int canvasHeight = Math.Max(1, ClientSize.Height - menuHeight - lineHeight);
		mainPicBox.Location = new Point(0, menuHeight);
		mainPicBox.Size = new Size(canvasWidth, canvasHeight);

		int textBoxLeft = Math.Clamp(richTextBox1.Left, 0, Math.Max(0, canvasWidth - 50));
		int textBoxTop = ClientSize.Height - textBoxBottomOffset - lineHeight;
		richTextBox1.SetBounds(textBoxLeft, textBoxTop, Math.Max(50, canvasWidth - textBoxLeft), lineHeight);

		vScrollBar.Location = new Point(ClientSize.Width - scrollBarWidth, menuHeight);
		vScrollBar.Size = new Size(scrollBarWidth, Math.Max(1, ClientSize.Height - menuHeight));
	}

	/// <summary>
	/// Minimum window width that keeps the font size at or above the lower bound (8px), including the frame.
	/// </summary>
	private int MinWindowWidth()
	{
		return WindowZoom.MinCanvasWidth(baseCanvasWidth, baseFontSize) + baseScrollBarWidth + (Width - ClientSize.Width);
	}

	/// <summary>
	/// Replaces the font of the input box and disposes the previously created one. The size handed in is the
	/// configured one; the input box follows the console, so it is built at the derived render size instead
	/// (see ui-modernization-03).
	/// </summary>
	private void SetInputFont(int fontSize)
	{
		int renderFontSize = FontMetrics.FindRenderSizePx(Config.FontName, fontSize);
		Font font = new(Config.DefaultFont.FontFamily, renderFontSize, FontStyle.Regular, GraphicsUnit.Pixel);
		Font? old = inputPreviewFont;
		inputPreviewFont = font;
		richTextBox1.Font = font;
		old?.Dispose();
	}

	private void MainWindow_ResizeBegin(object sender, EventArgs e)
	{
		if (!Config.SizableWindow)
		{
			return;
		}

		resizing = true;
	}

	private void MainWindow_ResizeEnd(object sender, EventArgs e)
	{
		if (!resizing)
		{
			return;
		}

		resizing = false;
		if (WindowState != FormWindowState.Minimized)
		{
			CommitZoom(ComputeGeometry(out int scrollBarWidth), scrollBarWidth);
		}
	}

	private void MainWindow_Resize(object sender, EventArgs e)
	{
		if (!Config.SizableWindow || console == null || WindowState == FormWindowState.Minimized)
		{
			return;
		}

		WindowGeometry geometry = ComputeGeometry(out int scrollBarWidth);
		// Restoring a minimized window raises Resize even when its previous size is unchanged.
		// Only an actual change can replace the snapshot or turn a resize into a temporary one.
		if (ClientSize != lastClientSize)
		{
			lastClientSize = ClientSize;
			PendingGeometry = ConfigStore.CanRememberResize ? geometry : null;
		}

		if (resizing)
		{
			layoutControls(geometry.LineHeight, scrollBarWidth);
			SetInputFont(geometry.FontSize);
			console.UpdateResizePreview(geometry.Width);
			mainPicBox.Invalidate();
		}
		else
		{
			CommitZoom(geometry, scrollBarWidth);
		}
	}

	private WindowGeometry ComputeGeometry(out int scrollBarWidth)
	{
		WindowZoom.Compute(ClientSize.Width, baseCanvasWidth, baseScrollBarWidth, baseFontSize, baseLineHeight,
			out _, out scrollBarWidth, out int fontSize, out int lineHeight);
		return new(Math.Max(1, ClientSize.Width - scrollBarWidth), ClientSize.Height - menuHeight, fontSize, lineHeight);
	}

	private void CommitZoom(WindowGeometry geometry, int scrollBarWidth)
	{
		if (console == null)
		{
			return;
		}

		(int canvasWidth, int height, int fontSize, int lineHeight) = geometry;
		console.ClearResizePreview();

		layoutControls(lineHeight, scrollBarWidth);
		bool fontChanged = fontSize != Config.FontSize || lineHeight != Config.LineHeight;
		SetInputFont(fontSize);
		Config.ApplyWindowGeometry(canvasWidth, height, fontSize, lineHeight);
		if (fontChanged)
		{
			console.InvalidateLayout();
		}

		mainPicBox.Invalidate();
	}

	/// <summary>
	/// Sets the maximized bounds so that the aspect ratio is kept when maximizing.
	/// </summary>
	private void SetMaximizedBounds()
	{
		//Both sources are annotated nullable, but a control always has a screen here
		Screen screen = (Screen.FromControl(this) ?? Screen.PrimaryScreen)!;
		MaximizedBounds = WindowZoom.MaximizedBounds(Size, screen.WorkingArea, maximamY);
	}

	/// <summary>
	/// Resets the zoom to the state at startup.
	/// </summary>
	private void ウィンドウズームをリセットToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!Config.SizableWindow || console == null)
		{
			return;
		}

		if (WindowState != FormWindowState.Normal)
		{
			WindowState = FormWindowState.Normal;
		}

		ClientSize = new Size(baseCanvasWidth + baseScrollBarWidth, ClientSize.Height);
	}

	#endregion

	private void mainPicBox_MouseMove(object sender, MouseEventArgs e)
	{
		if (!Config.UseMouse)
		{
			return;
		}

		if (console == null)
		{
			return;
		}

		if (console.MoveMouse(e.Location))
		{
			console.RefreshStrings(true);
		}
	}

	#region EE_AnchorのCB機能移植

	private void mainPicBox_MouseClickCBCheck(object sender, MouseEventArgs e)
	{
		if (Config.CBUseClipboard)
		{
			if (e.Button == MouseButtons.Left)
			{
				console!.CBProc.Check(ClipboardProcessor.CBTriggers.LeftClick);
			}
			else if (e.Button == MouseButtons.Middle)
			{
				console!.CBProc.Check(ClipboardProcessor.CBTriggers.MiddleClick);
			}
		}
	}

	private void mainPicBox_MouseDoubleClickCBCheck(object sender, MouseEventArgs e)
	{
		if (Config.CBUseClipboard && e.Button == MouseButtons.Left)
		{
			console!.CBProc.Check(ClipboardProcessor.CBTriggers.DoubleLeftClick);
		}
	}

	#endregion

	private bool changeTextbyMouse;

	private void mainPicBox_MouseDown(object sender, MouseEventArgs e)
	{
		if (!Config.UseMouse)
		{
			return;
		}

		if (console == null || console.IsInProcess)
		{
			return;
		}

		if (console.IsWaitingPrimitive)
		//			if (console.IsWaitingPrimitiveMouse)
		{
			if (!console.TryMouseDown(e.Location, e.Button))
			{
				return;
			}

			#region EM_私家版_INPUT系機能拡張

			if (vScrollBar.Value == vScrollBar.Maximum && console.SelectingButton != null)
			{
				GlobalStatic.Process.InputInteger(6, console.SelectingButton.GetMappedColor(e.X, e.Y));
			}

			#endregion

			return;
		}

		// Check the deadline before a click writes mouse coordinates or button results.
		if (console.TryFinishExpiredInput())
		{
			return;
		}
		bool isBacklog = vScrollBar.Value != vScrollBar.Maximum;
		string? str = console.SelectedString;

		if (isBacklog)
		{
			if (e.Button is MouseButtons.Left or MouseButtons.Right)
			{
				vScrollBar.Value = vScrollBar.Maximum;
				console.RefreshStrings(true);
			}
		}

		if (console.IsWaitingEnterKey && str == null)
		{
			if (isBacklog)
			{
				return;
			}

			if (console.IsError)
			{
				if (e.Button == MouseButtons.Left)
				{
					PressEnterKey(false, true);
					return;
				}
			}

			if (e.Button == MouseButtons.Right)
			{
				PressEnterKey(true, true);
			}
			else if (e.Button == MouseButtons.Left)
			{
				PressEnterKey(false, true);
			}

			return;
		}

		#region EM_私家版_INPUT系機能拡張

		else if (console.IsWaintingInputWithMouse && !console.IsError && str != null)
		{
			if (e.Button is MouseButtons.Left or MouseButtons.Right or MouseButtons.Middle)
			{
				if (!isBacklog)
				//A selected string implies a selected button
				{
					GlobalStatic.Process.InputInteger(3, console.SelectingButton!.GetMappedColor(e.X, e.Y));
				}

				if (modifiersWhileWaintingInputWithMouse != null)
				{
					GlobalStatic.Process.InputInteger(2, (long)modifiersWhileWaintingInputWithMouse);
				}

				GlobalStatic.Process.InputString(1, str);
				if (e.Button == MouseButtons.Middle)
				{
					GlobalStatic.Process.InputInteger(1, 3);
					console.PressEnterKey(false, str, true);
				}
				else if (e.Button == MouseButtons.Right)
				{
					GlobalStatic.Process.InputInteger(1, 2);
					console.PressEnterKey(true, str, true);
				}
				else
				{
					GlobalStatic.Process.InputInteger(1, 1);
					console.PressEnterKey(false, str, true);
				}

				return;
			}
		}

		#endregion

		#region EE_INPUT第二引数修正

		if (console.IsWaintingInputWithMouse && !console.IsError &&
			e.Button is MouseButtons.Left or MouseButtons.Right or MouseButtons.Middle)
		{
			//念のため
			if (console.IsWaintingOnePhrase)
			{
				last_inputed = "";
			}

			richTextBox1.Text = string.Empty;

			if (str != null)
			{
				GlobalStatic.VEvaluator.RESULTS_ARRAY[1] = str;
			}

			if (e.Button == MouseButtons.Left)
			{
				GlobalStatic.VEvaluator.RESULT_ARRAY[1] = 1;
			}

			if (e.Button == MouseButtons.Right)
			{
				GlobalStatic.VEvaluator.RESULT_ARRAY[1] = 2;
			}

			if (e.Button == MouseButtons.Middle)
			{
				GlobalStatic.VEvaluator.RESULT_ARRAY[1] = 3;
			}

			long result2 = 0;
			if ((ModifierKeys & Keys.Shift) == Keys.Shift)
			{
				result2 += (long)Math.Pow(2, 16);
			}

			if ((ModifierKeys & Keys.Control) == Keys.Control)
			{
				result2 += (long)Math.Pow(2, 17);
			}

			if ((ModifierKeys & Keys.Alt) == Keys.Alt)
			{
				result2 += (long)Math.Pow(2, 18);
			}

			GlobalStatic.VEvaluator.RESULT_ARRAY[2] = result2;
			// A click without a button accepts the default without reporting a timeout.
			console.forceStopTimer();

			PressEnterKey(false, true);
		}

		#endregion

		//左が押されたなら選択。
		else if (str != null && ((e.Button & MouseButtons.Left) == MouseButtons.Left || (e.Button & MouseButtons.Middle) == MouseButtons.Middle))
		{
			changeTextbyMouse = console.IsWaintingOnePhrase;
			richTextBox1.Text = str;
			//念のため
			if (console.IsWaintingOnePhrase)
			{
				last_inputed = "";
			}

			//ミドルクリックならRESULT:1を1にする
			if ((e.Button & MouseButtons.Middle) == MouseButtons.Middle)
			{
				GlobalStatic.VEvaluator.RESULT_ARRAY[1] = 3;
			}

			//右が押しっぱなしならスキップ追加。
			if ((MouseButtons & MouseButtons.Right) == MouseButtons.Right)
			{
				PressEnterKey(true, true);
			}
			else
			{
				PressEnterKey(false, true);
			}
		}
	}

	private void vScrollBar_Scroll(object sender, ScrollEventArgs e)
	{
		//上端でも下端でもないなら描画を控えめに。
		if (console == null)
		{
			return;
		}

		console.RefreshStrings(vScrollBar.Value == vScrollBar.Maximum || vScrollBar.Value == vScrollBar.Minimum);
	}

	public void PressEnterKey(bool mesSkip, bool inputsByMouse)
	{
		if (console == null || console.IsInProcess)
		{
			return;
		}

		//if (console.inProcess)
		//{
		//	richTextBox1.Text = "";
		//	return;
		//}
		string str = richTextBox1.Text;
		if (console.IsWaintingOnePhrase && last_inputed.Length > 0)
		{
			str = str.Remove(0, last_inputed.Length);
			last_inputed = "";
		}

		changeTextbyMouse = false;
		updateInputs(str);
		console.PressEnterKey(mesSkip, str, inputsByMouse);
	}

	private readonly string[] prevInputs = new string[100];
	private int selectedInputs = 100;
	private int lastSelected = 100;

	private void updateInputs(string cur)
	{
		if (string.IsNullOrEmpty(cur))
		{
			richTextBox1.Text = "";
			return;
		}

		if (selectedInputs == prevInputs.Length || cur != prevInputs[^1])
		{
			for (int i = 0; i < prevInputs.Length - 1; i++)
			{
				prevInputs[i] = prevInputs[i + 1];
			}

			prevInputs[^1] = cur;
			//1729a eramakerと同じ処理系に変更 1730a 再修正
			if (selectedInputs > 0 && selectedInputs != prevInputs.Length && cur == prevInputs[selectedInputs - 1])
			{
				lastSelected = --selectedInputs;
			}
			else
			{
				lastSelected = 100;
			}
		}
		else
		{
			lastSelected = selectedInputs;
		}

		richTextBox1.Text = "";
		selectedInputs = prevInputs.Length;
	}

	private void movePrev(int move)
	{
		if (move == 0)
		{
			return;
		}

		//if((selectedInputs != prevInputs.Length) &&(prevInputs[selectedInputs] != richTextBox1.Text))
		//	selectedInputs =  prevInputs.Length;
		int next;
		if (lastSelected != prevInputs.Length && selectedInputs == prevInputs.Length)
		{
			if (move == -1)
			{
				move = 0;
			}

			next = lastSelected + move;
			lastSelected = prevInputs.Length;
		}
		else
		{
			next = selectedInputs + move;
		}

		if (next < 0 || next > prevInputs.Length)
		{
			return;
		}

		if (next == prevInputs.Length)
		{
			selectedInputs = next;
			richTextBox1.Text = "";
			return;
		}

		if (string.IsNullOrEmpty(prevInputs[next]))
		{
			if (++next == prevInputs.Length)
			{
				return;
			}
		}

		selectedInputs = next;
		richTextBox1.Text = prevInputs[next];
		richTextBox1.SelectionStart = 0;
		richTextBox1.SelectionLength = richTextBox1.Text.Length;
	}

	private void exitToolStripMenuItem_Click(object sender, EventArgs e)
	{
		DialogResult result = MessageBox.Show(TrMessageBox.ExitAsk.Text, TrMessageBox.Exit.Text, MessageBoxButtons.OKCancel);
		if (result != DialogResult.OK)
		{
			return;
		}

		Close();
	}

	private void rebootToolStripMenuItem_Click(object sender, EventArgs e)
	{
		DialogResult result = MessageBox.Show(TrMessageBox.RestartAsk.Text, TrMessageBox.Restart.Text, MessageBoxButtons.OKCancel);
		if (result != DialogResult.OK)
		{
			return;
		}

		Reboot();
	}

	//private void loadToolStripMenuItem_Click(object sender, EventArgs e)
	//{
	//    openFileDialog.InitialDirectory = StaticConfig.SavDir;
	//    DialogResult result = openFileDialog.ShowDialog();
	//    string filepath = openFileDialog.FileName;
	//    if (!File.Exists(filepath))
	//    {
	//        MessageBox.Show("ファイルがありません", "File Not Found");
	//        return;
	//    }
	//}

	private readonly string[] _args = [];

	public void Reboot() => Restart(_args);

	private static void Restart(string[] args)
	{
		Program.RestartArguments = args;
		Application.ExitThread();
	}

	public void GotoTitle()
	{
		if (console == null)
		{
			return;
		}

		console.GotoTitle();
	}

	public async Task ReloadErb()
	{
		if (console == null)
		{
			return;
		}

		await console.ReloadErb();
	}

	private void mainPicBox_MouseLeave(object sender, EventArgs e)
	{
		if (Config.UseMouse)
		{
			console!.LeaveMouse();
		}
	}

	private void コンフィグCToolStripMenuItem_Click(object sender, EventArgs e)
	{
		ShowConfigDialog();
	}

	public void ShowConfigDialog() => ShowConfigDialog(dialog => dialog.ShowDialog());

	internal void ShowConfigDialog(Action<ConfigDialog> show)
	{
		string lang = Config.EmueraLang;
		using ConfigDialog dialog = new();
		try
		{
			if (!dialog.ReadSettings())
			{
				Dialog.Show(TrMessageBox.ConfigError.Text, TrMessageBox.InvalidJsonConfig.Text);
				return;
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			Dialog.Show(TrMessageBox.ConfigError.Text, ex.Message);
			return;
		}

		dialog.TranslateUI();
		dialog.SetupLang(Lang.GetLangList());
		dialog.StartPosition = FormStartPosition.CenterParent;
		dialog.SetConfig(this);
		show(dialog);
		// A committed geometry supersedes the pending resize, including a partial save before cancellation.
		if (dialog.SavedWindowGeometry)
		{
			PendingGeometry = null;
		}

		if (dialog.Result == ConfigDialogResult.SaveReboot)
		{
			Reboot();
			return;
		}

		if (Config.EmueraLang != lang)
		{
			RefreshUiLanguage();
		}
	}

	private void タイトルへ戻るTToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null)
		{
			return;
		}

		if (console.IsInProcess)
		{
			MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
			return;
		}

		if (console.notToTitle)
		{
			if (console.byError)
			{
				MessageBox.Show(TrMessageBox.ErrorInAnalysisMode.Text);
			}
			else
			{
				MessageBox.Show(TrMessageBox.CanNotReturnToTitle.Text);
			}

			return;
		}

		DialogResult result = MessageBox.Show(TrMessageBox.ReturnToTitleAsk.Text, TrMessageBox.ReturnToTitle.Text, MessageBoxButtons.OKCancel);
		if (result != DialogResult.OK)
		{
			return;
		}

		GotoTitle();
	}

	private async void コードを読み直すcToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null)
		{
			return;
		}

		if (console.IsInProcess)
		{
			MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
			return;
		}

		DialogResult result = MessageBox.Show(TrMessageBox.ReloadErbAsk.Text, TrMessageBox.ReloadErb.Text, MessageBoxButtons.OKCancel);
		if (result != DialogResult.OK)
		{
			return;
		}

		await ReloadErb();
	}

	private void mainPicBox_Paint(object sender, PaintEventArgs e)
	{
		if (console == null)
		{
			return;
		}

		console.OnPaint(e.Graphics);
	}

	private void ログを保存するSToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null)
		{
			return;
		}

		#region eee_カレントディレクトリー

		saveFileDialog.InitialDirectory = Program.GameRoot.FullName;

		#endregion

		DateTime time = DateTime.Now;
		string fname = time.ToString("yyyyMMdd-HHmmss");
		fname += ".log";
		saveFileDialog.FileName = fname;
		DialogResult result = saveFileDialog.ShowDialog();
		if (result == DialogResult.OK)
		{
			#region EE_OUTPUTLOG

			// console.OutputLog(Path.GetFullPath(saveFileDialog.FileName));
			console.OutputSystemLog(Path.GetFullPath(saveFileDialog.FileName));

			#endregion
		}
	}

	private void ログをクリップボードにコピーToolStripMenuItem_Click(object sender, EventArgs e)
	{
		try
		{
			ClipBoardDialog dialog = new() { Text = Lang.UI.ClipBoardDialog.Text };
			dialog.Setup(console!);
			dialog.ShowDialog();
		}
		catch (Exception)
		{
			MessageBox.Show(TrMessageBox.CanNotOpenClipboard.Text);
		}
	}

	private void ファイルを読み直すFToolStripMenuItem_Click(object sender, EventArgs e)
	{
		TryStartScriptFileReload();
	}

	private bool TryStartScriptFileReload()
	{
		if (console is not { } activeConsole)
		{
			return false;
		}

		if (activeConsole.IsInProcess)
		{
			MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
			return false;
		}

		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return false;
		}

		List<string> paths = [];
		foreach (string path in openFileDialog.FileNames)
		{
			if (!File.Exists(path))
			{
				MessageBox.Show(TrMessageBox.FileNotFound.Text, TrMessageBox.FileNotFound.Text);
				return false;
			}

			if (!Path.GetExtension(path).Equals(".ERB", StringComparison.OrdinalIgnoreCase))
			{
				MessageBox.Show(TrMessageBox.IsNotErb.Text, TrMessageBox.FileFormatError.Text);
				return false;
			}

			paths.Add(path);
		}

		_ = ReloadScriptFilesAsync(activeConsole, paths);
		return true;
	}

	private async Task ReloadScriptFilesAsync(EmueraConsole activeConsole, List<string> paths)
	{
		try
		{
			await activeConsole.ReloadPartialErb(paths);
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, ex.Message, TrMessageBox.ReloadErb.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void リソースフォルダを読み直すToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null)
		{
			return;
		}

		if (console.IsInProcess)
		{
			MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
			return;
		}

		DialogResult result = MessageBox.Show(TrMessageBox.ReloadResourceAsk.Text, TrMessageBox.ReloadResource.Text, MessageBoxButtons.OKCancel);
		if (result != DialogResult.OK)
		{
			return;
		}

		console.ReloadResource();
	}

	private void MainWindow_FormClosing(object sender, FormClosingEventArgs e)
	{
		SaveWindowGeometry();
		if (Config.UseKeyMacro)
		{
			KeyMacro.SaveMacro();
		}

		if (console != null)
		{
			//ほっとしても勝手に閉じるが、その場合はDebugDialogのClosingイベントが発生しない
			if (Program.DebugMode && console.DebugDialog is { Created: true })
			{
				console.DebugDialog.Close();
			}

			console.Dispose();
			console = null;
		}
	}

	/// <summary>
	/// Writes the current window size and font size back to the configuration file.
	/// Nothing is written when the values are unchanged. SetValue is ignored for items fixed by fixed.config.
	/// </summary>
	internal void SaveWindowGeometry()
	{
		if (PendingGeometry is not WindowGeometry geometry || Program.RestartArguments != null)
		{
			return;
		}

		if (ConfigStore.UpdateSettings(geometry.ApplyTo) == ConfigCommit.Failed)
		{
			Dialog.ShowConfigSaveError(ConfigData.ConfigPath.FullName);
			return;
		}

		// A read-only exit intentionally discards the resize without prompting or retrying.
		PendingGeometry = null;
	}

	private async void フォルダを読み直すFToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null)
		{
			return;
		}

		if (console.IsInProcess)
		{
			MessageBox.Show(TrMessageBox.NotAvailableDuringScript.Text);
			return;
		}

		//List<KeyValuePair<string, string>> filepath = new List<KeyValuePair<string, string>>();
		if (folderSelectDialog.ShowDialog() == DialogResult.OK)
		{
			await console.ReloadFolder(folderSelectDialog.SelectedPath);
		}
	}

	private void richTextBox1_MouseWheel(object? sender, MouseEventArgs e)
	{
		//if (!Config.UseMouse)
		//	return;
		if (!vScrollBar.Enabled)
		{
			return;
		}

		if (console == null)
		{
			return;
		}

		if (console.IsWaitingPrimitive)
		//			if (console.IsWaitingPrimitiveMouse)
		{
			console.MouseWheel(mainPicBox.PointToClient(MousePosition), e.Delta);
			return;
		}

		//e.Deltaには大きな値が入っているので符号のみ採用する
		int move = -Math.Sign(e.Delta) * vScrollBar.SmallChange * Config.ScrollHeight;

		#region EE_AnchorのCB機能移植

		//Clipboard scroll only when using ctrl
		if (Config.CBUseClipboard && ModifierKeys == Keys.Control)
		{
			if (move > 0)
			{
				console.CBProc.ScrollDown(move);
			}
			else if (move < 0)
			{
				console.CBProc.ScrollUp(-move);
			}

			return;
		}

		#endregion

		//スクロールが必要ないならリターンする
		if ((vScrollBar.Value == vScrollBar.Maximum && move > 0) || (vScrollBar.Value == vScrollBar.Minimum && move < 0))
		{
			return;
		}

		int value = vScrollBar.Value + move;
		if (value >= vScrollBar.Maximum)
		{
			vScrollBar.Value = vScrollBar.Maximum;
		}
		else if (value <= vScrollBar.Minimum)
		{
			vScrollBar.Value = vScrollBar.Minimum;
		}
		else
		{
			vScrollBar.Value = value;
		}

		bool force_refresh = vScrollBar.Value == vScrollBar.Maximum || vScrollBar.Value == vScrollBar.Minimum;

		//ボタンとの関係をチェック
		if (Config.UseMouse)
		{
			force_refresh = console.MoveMouse(mainPicBox.PointToClient(MousePosition)) || force_refresh;
		}

		//上端でも下端でもなくボタン選択状態のアップデートも必要ないなら描画を控えめに。
		console.RefreshStrings(force_refresh);
	}

	private bool textBox_flag = true;
	private string last_inputed = "";

	public void update_lastinput()
	{
		richTextBox1.TextChanged -= richTextBox1_TextChanged;
		richTextBox1.KeyDown -= richTextBox1_KeyDown;
		Application.DoEvents();
		richTextBox1.TextChanged += richTextBox1_TextChanged;
		richTextBox1.KeyDown += richTextBox1_KeyDown;
		last_inputed = richTextBox1.Text;
	}

	public void clear_richText()
	{
		richTextBox1.Clear();
	}

	private void richTextBox1_TextChanged(object? sender, EventArgs e)
	{
		if (console == null || console.IsInProcess)
		{
			return;
		}

		if (!textBox_flag)
		{
			return;
		}

		if (!console.IsWaintingOnePhrase && !console.IsWaitAnyKey)
		{
			return;
		}

		if (string.IsNullOrEmpty(richTextBox1.Text))
		{
			return;
		}

		if (changeTextbyMouse)
		{
			return;
		}

		//テキストの削除orテキストに変化がない場合は入力されたとみなさない
		if (richTextBox1.Text.Length <= last_inputed.Length)
		{
			last_inputed = richTextBox1.Text;
			return;
		}

		textBox_flag = false;
		if (console.IsWaitAnyKey)
		{
			richTextBox1.Clear();
			last_inputed = "";
		}

		//if (richTextBox1.Text.Length > 1)
		//    richTextBox1.Text = richTextBox1.Text.Remove(1);
		PressEnterKey(false, false);
		textBox_flag = true;
	}

	#region EM_私家版_INPUT系機能拡張

	private Keys? modifiersWhileWaintingInputWithMouse;

	private void richTextBox1_ModifierRecorder_KeyUp(object? sender, KeyEventArgs e)
	{
		if (console is not { IsWaintingInputWithMouse: true })
		{
			return;
		}

		modifiersWhileWaintingInputWithMouse = null;
	}

	private void richTextBox1_ModifierRecorder_KeyDown(object? sender, KeyEventArgs e)
	{
		if (console is not { IsWaintingInputWithMouse: true })
		{
			return;
		}

		modifiersWhileWaintingInputWithMouse = e.Modifiers;
	}

	#endregion


	//HOTKEY STATE
	public HotkeyState hotkeyState = new();

	private void richTextBox1_KeyDown(object? sender, KeyEventArgs e)
	{
		if (console == null)
		{
			return;
		}

		//1823 INPUTMOUSEKEY Key入力全てを捕まえてERB側で処理する
		//if (console.IsWaitingPrimitiveKey)
		if (console.IsWaitingPrimitive)
		{
			e.SuppressKeyPress = true;
			console.PressPrimitiveKey(e.KeyCode, e.KeyData, e.Modifiers);
			return;
		}

		//HOTKEY STATE
		{
			//int res = hotkeyState.keyToNumberHardcoded(e);
			int res = hotkeyState.keyToNumberRunInterpreter(e);
			if (res != -1)
			{
				richTextBox1.Clear();
				richTextBox1.AppendText(res.ToString());
				e.SuppressKeyPress = true;
				if (!console.IsInProcess)
				{
					PressEnterKey(false, false);
				}

				richTextBox1.SelectAll();
				return;
			}
		}
		if ((int)e.KeyData == (int)Keys.PageUp || (int)e.KeyData == (int)Keys.PageDown)
		{
			e.SuppressKeyPress = true;
			int move = 10;
			if ((int)e.KeyData == (int)Keys.PageUp)
			{
				move *= -1;
			}

			//スクロールが必要ないならリターンする
			if ((vScrollBar.Value == vScrollBar.Maximum && move > 0) || (vScrollBar.Value == vScrollBar.Minimum && move < 0))
			{
				return;
			}

			int value = vScrollBar.Value + move;
			if (value >= vScrollBar.Maximum)
			{
				vScrollBar.Value = vScrollBar.Maximum;
			}
			else if (value <= vScrollBar.Minimum)
			{
				vScrollBar.Value = vScrollBar.Minimum;
			}
			else
			{
				vScrollBar.Value = value;
			}

			//上端でも下端でもないなら描画を控えめに。
			console.RefreshStrings(vScrollBar.Value == vScrollBar.Maximum || vScrollBar.Value == vScrollBar.Minimum);
			return;
		}
		else if (vScrollBar.Value != vScrollBar.Maximum)
		{
			vScrollBar.Value = vScrollBar.Maximum;
			console.RefreshStrings(true);
		}

		if (e.KeyCode == Keys.Return)
		{
			e.SuppressKeyPress = true;
			if (!console.IsInProcess)
			{
				PressEnterKey(false, false);
			}

			return;
		}

		if (e.KeyCode == Keys.Escape)
		{
			e.SuppressKeyPress = true;
			console.KillMacro = true;
			if (!console.IsInProcess)
			{
				PressEnterKey(true, false);
			}

			return;
		}

		if (e.KeyCode is Keys.Left or Keys.Home or Keys.Back)
		{
			if ((richTextBox1.SelectionStart == 0 && richTextBox1.SelectedText.Length == 0) || richTextBox1.Text.Length == 0)
			{
				e.SuppressKeyPress = true;
				return;
			}
		}

		if (e.KeyCode is Keys.Right or Keys.End)
		{
			if (richTextBox1.SelectionStart == richTextBox1.Text.Length || richTextBox1.Text.Length == 0)
			{
				e.SuppressKeyPress = true;
				return;
			}
		}

		if (e.KeyCode == Keys.Up)
		{
			e.SuppressKeyPress = true;
			if (console.IsInProcess)
			{
				return;
			}

			movePrev(-1);
			return;
		}

		if (e.KeyCode == Keys.Down)
		{
			e.SuppressKeyPress = true;
			if (console.IsInProcess)
			{
				return;
			}

			movePrev(1);
			return;
		}

		if (e.KeyCode == Keys.Insert)
		{
			e.SuppressKeyPress = true;
		}
	}

	private void デバッグウインドウを開くToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!Program.DebugMode)
		{
			return;
		}

		console!.OpenDebugDialog();
	}

	private void デバッグ情報の更新ToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (!Program.DebugMode)
		{
			return;
		}

		if (console!.DebugDialog != null && console.DebugDialog.Created)
		{
			console.DebugDialog.UpdateData();
		}
	}

	private void AutoVerbMenu_Opened(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess)
		{
			切り取り.Enabled = false;
			コピー.Enabled = false;
			貼り付け.Enabled = false;
			実行.Enabled = false;
			削除.Enabled = false;
			マクロToolStripMenuItem.Enabled = false;
			for (int i = 0; i < macroMenuItems.Length; i++)
			{
				macroMenuItems[i].Enabled = false;
			}

			return;
		}

		実行.Enabled = true;
		if (Config.UseKeyMacro)
		{
			マクロToolStripMenuItem.Enabled = true;

			for (int i = 0; i < macroMenuItems.Length; i++)
			{
				macroMenuItems[i].Enabled = KeyMacro.GetMacro(i, macroGroup).Length > 0;
			}
		}
		else
		{
			マクロToolStripMenuItem.Enabled = false;
			for (int i = 0; i < macroMenuItems.Length; i++)
			{
				macroMenuItems[i].Enabled = false;
			}
		}

		if (richTextBox1.SelectedText.Length > 0)
		{
			切り取り.Enabled = true;
			コピー.Enabled = true;
			削除.Enabled = true;
		}
		else
		{
			切り取り.Enabled = false;
			コピー.Enabled = false;
			削除.Enabled = false;
		}

		if (Clipboard.ContainsText())
		{
			貼り付け.Enabled = true;
		}
		else
		{
			貼り付け.Enabled = false;
		}
	}

	private void 切り取り_Click(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess || !切り取り.Enabled)
		{
			return;
		}

		if (richTextBox1.SelectedText.Length > 0)
		{
			richTextBox1.Cut();
		}
	}

	private void コピー_Click(object sender, EventArgs e)
	{
		if (console != null && !console.IsInProcess && コピー.Enabled)
		{
			if (richTextBox1.SelectedText.Length > 0)
			{
				richTextBox1.Copy();
			}
		}
	}

	private void 貼り付け_Click(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess || !貼り付け.Enabled)
		{
			return;
		}

		if (Clipboard.GetDataObject() != null && Clipboard.ContainsText())
		{
			// The null check above passed; GetDataObject is read again because each call re-queries the clipboard
			if (Clipboard.GetDataObject()!.GetDataPresent(DataFormats.Text))
			//Clipboard.SetText(Clipboard.GetText(TextDataFormat.UnicodeText));
			{
				richTextBox1.Paste(DataFormats.GetFormat(DataFormats.UnicodeText));
			}
			//richTextBox1.Paste();
			//if (richTextBox1.SelectedText.Length > 0)
			//    richTextBox1.SelectedText = "";
			//richTextBox1.AppendText(Clipboard.GetText());
		}
	}

	private void 削除_Click(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess || !削除.Enabled)
		{
			return;
		}

		if (richTextBox1.SelectedText.Length > 0)
		{
			richTextBox1.SelectedText = "";
		}
	}

	private void 実行_Click(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess || !実行.Enabled)
		{
			return;
		}

		PressEnterKey(false, false);
	}

	private int macroGroup;

	private void マクロToolStripMenuItem_Click(object? sender, EventArgs e)
	{
		if (console == null || console.IsInProcess)
		{
			return;
		}

		if (!Config.UseKeyMacro)
		{
			return;
		}

		if (sender is ToolStripMenuItem item)
		{
			int fkeynum = (int)item.ShortcutKeys - (int)Keys.F1;
			string macro = KeyMacro.GetMacro(fkeynum, macroGroup);
			if (macro.Length > 0)
			{
				richTextBox1.Text = macro;
				richTextBox1.SelectionStart = richTextBox1.Text.Length;
			}
		}
	}

	private void グループToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (console == null || console.IsInProcess)
		{
			return;
		}

		if (!Config.UseKeyMacro)
		{
			return;
		}

		if (sender is ToolStripMenuItem item)
		{
			if (item.Tag is string tag)
			{
				setNewMacroGroup(int.Parse(tag)); //とても無駄なキャスト&Parse
			}
			else
			{
				throw new Exception();
			}
		}
	}

	private void timerKeyMacroChanged_Tick(object sender, EventArgs e)
	{
		labelTimerCount++;
		if (labelTimerCount > 10)
		{
			timerKeyMacroChanged.Stop();
			timerKeyMacroChanged.Enabled = false;
			labelMacroGroupChanged.Visible = false;
		}
	}

	private int labelTimerCount;

	private void setNewMacroGroup(int group)
	{
		labelTimerCount = 0;
		macroGroup = group;
		labelMacroGroupChanged.Text = KeyMacro.GetGroupName(group);
		timerKeyMacroChanged.Interval = 200;
		timerKeyMacroChanged.Enabled = true;
		timerKeyMacroChanged.Start();
		labelMacroGroupChanged.Location = new Point(4, richTextBox1.Location.Y - labelMacroGroupChanged.Height - 4);
		labelMacroGroupChanged.Visible = true;
	}

	/* EMEEではツールチップ拡張が実装されてるからいらないと思う……
	Font? _tooltipFont;

	private void toolTipButton_Draw(object sender, DrawToolTipEventArgs e)
	{
		e.DrawBackground();
		e.DrawBorder();

		TextRenderer.DrawText(e.Graphics, e.ToolTipText, _tooltipFont, new Point(0, 0), Color.Black);
	}

	private void toolTipButton_Popup(object sender, PopupEventArgs e)
	{
		_tooltipFont ??= new Font(Config.DefaultFont.FontFamily, Config.DefaultFont.Size * 0.6f);

		var toolTip = (ToolTip)sender;
		e.ToolTipSize = TextRenderer.MeasureText(toolTip.GetToolTip(e.AssociatedControl), _tooltipFont);
	}
	*/

	private void デバッグモードで再起動ToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Restart([.. _args, "-Debug"]);
	}

	private void クリップボードにコピーToolStripMenuItem_Click_1(object sender, EventArgs e)
	{
		if (ConfigData.Instance.GetRequiredConfigItem(ConfigCode.CBUseClipboard).Fixed)
		{
			クリップボードにコピーToolStripMenuItem.Checked = Config.CBUseClipboard;
			return;
		}

		if (!TrySetClipboard(クリップボードにコピーToolStripMenuItem.Checked))
		{
			クリップボードにコピーToolStripMenuItem.Checked = Config.CBUseClipboard;
			Dialog.ShowConfigWriteError(ConfigData.ConfigPath.FullName);
		}
	}

	internal bool TrySetClipboard(bool enabled)
	{
		if (console == null || ConfigData.Instance.GetRequiredConfigItem(ConfigCode.CBUseClipboard).Fixed)
		{
			return false;
		}

		if (enabled == Config.CBUseClipboard)
		{
			return true;
		}

		if (ConfigStore.UpdateSetting(ConfigCode.CBUseClipboard, enabled) != ConfigCommit.Saved)
		{
			return false;
		}

		ConfigData.Instance.GetRequiredConfigItem(ConfigCode.CBUseClipboard).SetValue(enabled);
		Config.UpdateClipboardSetting(ConfigData.Instance);
		if (Config.CBUseClipboard)
		{
			console.CBProc.Init();
		}
		else
		{
			console.CBProc.Reset();
		}

		return true;
	}

	#region EM_私家版_多言語化改造

	private readonly ToolStripMenuItem systemLanguageMenuItem = new() { Tag = string.Empty };
	private Font? macroGroupFont;

	private void SetLanguageOptions()
	{
		systemLanguageMenuItem.Click += (_, _) => SelectUiLanguage(string.Empty);
		LanguageToolStripMenuItem.DropDownItems.Insert(0, systemLanguageMenuItem);
		JapaneseToolStripMenuItem.Tag = Lang.DefaultLanguage;

		foreach (string lang in Lang.GetLangList())
		{
			ToolStripMenuItem language = new(lang) { Tag = lang };
			language.Click += (_, _) => SelectUiLanguage(lang);
			LanguageToolStripMenuItem.DropDownItems.Add(language);
		}

		ResetCheckedLanguage();
	}

	private void ResetCheckedLanguage()
	{
		LanguageToolStripMenuItem.Enabled = !ConfigData.Instance.GetRequiredConfigItem(ConfigCode.EmueraLang).Fixed;
		foreach (ToolStripMenuItem item in LanguageToolStripMenuItem.DropDownItems)
		{
			item.Checked = item.Tag is string lang && Config.EmueraLang == lang;
		}
	}

	private void SelectUiLanguage(string language)
	{
		if (Config.SetLanguageSetting(ConfigData.Instance, language, () => Dialog.ShowConfigWriteError(ConfigData.ConfigPath.FullName)))
		{
			RefreshUiLanguage();
		}
	}

	private void JapaneseToolStripMenuItem_Click(object sender, EventArgs e) => SelectUiLanguage(Lang.DefaultLanguage);

	private void RefreshUiLanguage()
	{
		string previousFont = Lang.MFont;
		Program.ApplyUiLanguage();
		if (Lang.MFont != previousFont)
		{
			UpdateMacroGroupFont();
		}
		if (labelMacroGroupChanged.Visible)
		{
			labelMacroGroupChanged.Text = KeyMacro.GetGroupName(macroGroup);
		}
		ResetCheckedLanguage();
		TranslateUI();
	}

	private void UpdateMacroGroupFont()
	{
		Font? previous = macroGroupFont;
		macroGroupFont = new Font(Lang.MFont, 24F, FontStyle.Regular, GraphicsUnit.Point, 128);
		labelMacroGroupChanged.Font = macroGroupFont;
		previous?.Dispose();
	}

	#endregion
}
