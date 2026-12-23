using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Utils.EvilMask;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;

namespace MinorShift.Emuera.Forms;

internal enum ConfigDialogResult
{
	Cancel = 0,
	Save = 1,
	SaveReboot = 2
}

internal sealed partial class ConfigDialog : Form
{
	private readonly FlowLayoutPanel[] pages;

	public ConfigDialog()
	{
		InitializeComponent();
		numericUpDown1.Minimum = 1; //PrintCPerLine
		numericUpDown1.Maximum = 100;
		numericUpDown2.Minimum = 128; //ConfigCode.WindowX(Width)
		numericUpDown2.Maximum = 5000;
		numericUpDown3.Minimum = 128; //ConfigCode.WindowY(Height)
		numericUpDown3.Maximum = 5000;
		numericUpDown4.Minimum = 500; //MaxLog
		numericUpDown4.Maximum = 1000000;
		numericUpDown5.Minimum = 8; //FontSize
		numericUpDown5.Maximum = 144;
		numericUpDown6.Minimum = 8; //LineHeight
		numericUpDown6.Maximum = 144;
		numericUpDown7.Minimum = 1; //FPS
		numericUpDown7.Maximum = 240;
		numericUpDown8.Minimum = 1; //ScrollHeight
		numericUpDown8.Maximum = 10;
		numericUpDown9.Minimum = 1; //PrintCLength
		numericUpDown9.Maximum = 100;
		numericUpDown10.Minimum = 0; //InfiniteLoopAlertTime
		numericUpDown10.Maximum = 100000;
		numericUpDown11.Minimum = 20; //SaveDataNos
		numericUpDown11.Maximum = 80;
		numericUpDownPosX.Maximum = 10000; //WindowPosX
		numericUpDownPosY.Maximum = 10000;

		#region EE_AnchorのCB機能移植

		numericUpDownCBMaxCB.Minimum = 1; //CB Length of Clipboard
		numericUpDownCBMaxCB.Maximum = 200;
		numericUpDownCBBufferSize.Minimum = 50; //CB Buffer Size
		numericUpDownCBBufferSize.Maximum = 5000;
		numericUpDownCBScrollCount.Minimum = 1; //CB Scroll lines per key press
		numericUpDownCBScrollCount.Maximum = 100;
		numericUpDownCBMinTimer.Minimum = 300; //CB Min timer between updates
		numericUpDownCBMinTimer.Maximum = 60000;

		#endregion

		pages =
		[
			flowLayoutPanel13,
			flowLayoutPanel17,
			flowLayoutPanel23,
			flowLayoutPanel27,
			flowLayoutPanel29,
			flowLayoutPanel30,
			flowLayoutPanel32,
			flowLayoutPanel33,
			flowLayoutPanel35,
			rikaiFlowLayoutPanel
		];
	}

	// Loaded before SetupLang and SetConfig. The controls edit only this snapshot.
	private ConfigStore.Edit edit = null!;
	private ConfigData Settings => edit.Settings;

	internal bool ReadSettings()
	{
		ConfigStore.Edit? snapshot = ConfigStore.Open();
		if (snapshot == null)
		{
			return false;
		}

		edit = snapshot;
		return true;
	}

	internal void SetupLang(string[] langs)
	{
		ConfigItem<string> item = Settings.GetRequiredConfigItem<string>(ConfigCode.EmueraLang);
		comboBox7.Items.Clear();
		comboBox7.Items.Add(new LanguageOption(string.Empty, Lang.UI.MainWindow.Language.FollowSystem.Text));
		comboBox7.Items.Add(new LanguageOption(Lang.DefaultLanguage, Lang.DefaultLanguage));
		foreach (string lang in langs)
		{
			comboBox7.Items.Add(new LanguageOption(lang, lang));
		}

		comboBox7.Enabled = !item.Fixed;
		foreach (LanguageOption option in comboBox7.Items)
		{
			if (option.Value == item.Value)
			{
				comboBox7.SelectedItem = option;
				return;
			}
		}

		// Retain a configured pack that is currently unavailable when other settings are saved.
		comboBox7.SelectedIndex = comboBox7.Items.Add(new LanguageOption(item.Value, item.Value));
	}

	private sealed record LanguageOption(string Value, string Text)
	{
		public override string ToString() => Text;
	}

	internal void TranslateUI()
	{
		Text = Lang.UI.ConfigDialog.Text;

		tabEnvironment.Text = Lang.UI.ConfigDialog.Environment.Text;
		checkBox3.Text = Lang.UI.ConfigDialog.Environment.UseMouse.Text;
		checkBox4.Text = Lang.UI.ConfigDialog.Environment.UseMenu.Text;
		checkBox5.Text = Lang.UI.ConfigDialog.Environment.UseDebugCommand.Text;
		checkBox6.Text = Lang.UI.ConfigDialog.Environment.AllowMultipleInstances.Text;
		checkBox18.Text = Lang.UI.ConfigDialog.Environment.UseKeyMacro.Text;
		checkBox7.Text = Lang.UI.ConfigDialog.Environment.AutoSave.Text;
		checkBox24.Text = Lang.UI.ConfigDialog.Environment.UseSaveFolder.Text;
		checkSaveMigration.Text = Lang.UI.ConfigDialog.Environment.CheckSaveMigration.Text;
		checkBox33.Text = Lang.UI.ConfigDialog.Environment.EnglishConfigOutput.Text;
		label6.Text = Lang.UI.ConfigDialog.Environment.MaxLog.Text;
		label17.Text = Lang.UI.ConfigDialog.Environment.InfiniteLoopAlertTime.Text;
		label20.Text = Lang.UI.ConfigDialog.Environment.SaveDataPerPage.Text;
		label22.Text = Lang.UI.ConfigDialog.Environment.TextEditor.Text;
		button4.Text = Lang.UI.ConfigDialog.Environment.Browse.Text;
		label23.Text = Lang.UI.ConfigDialog.Environment.TextEditorCommandline.Text;
		comboBox6.Items[3] = Lang.UI.ConfigDialog.Environment.TextEditorCommandline.UserSetting.Text;

		tabPageView.Text = Lang.UI.ConfigDialog.Display.Text;
		label18.Text = Lang.UI.ConfigDialog.Display.TextDrawingMode.Text;
		label9.Text = Lang.UI.ConfigDialog.Display.FPS.Text;
		label5.Text = Lang.UI.ConfigDialog.Display.PrintCPerLine.Text;
		label1.Text = Lang.UI.ConfigDialog.Display.PrintCLength.Text;
		checkBox14.Text = Lang.UI.ConfigDialog.Display.ButtonWrap.Text;
		label26.Text = Lang.UI.ConfigDialog.Display.EmueraLang.Text;

		tabPageWindow.Text = Lang.UI.ConfigDialog.Window.Text;
		label2.Text = Lang.UI.ConfigDialog.Window.WindowWidth.Text;
		label3.Text = Lang.UI.ConfigDialog.Window.WindowHeight.Text;
		button1.Text = Lang.UI.ConfigDialog.Window.GetWindowSize.Text;
		checkBox8.Text = Lang.UI.ConfigDialog.Window.ChangeableWindowHeight.Text;
		checkBox21.Text = Lang.UI.ConfigDialog.Window.WindowMaximixed.Text;
		checkBox17.Text = Lang.UI.ConfigDialog.Window.SetWindowPos.Text;
		label19.Text = Lang.UI.ConfigDialog.Window.WindowX.Text;
		label10.Text = Lang.UI.ConfigDialog.Window.WindowY.Text;
		button3.Text = Lang.UI.ConfigDialog.Window.GetWindowPos.Text;
		ScrollRange.Text = Lang.UI.ConfigDialog.Window.LinesPerScroll.Text;

		tabPageFont.Text = Lang.UI.ConfigDialog.Font.Text;
		colorBoxBG.ButtonText = Lang.UI.ConfigDialog.Font.BackgroundColor.Text;
		colorBoxFG.ButtonText = Lang.UI.ConfigDialog.Font.TextColor.Text;
		colorBoxSelecting.ButtonText = Lang.UI.ConfigDialog.Font.HighlightColor.Text;
		colorBoxBacklog.ButtonText = Lang.UI.ConfigDialog.Font.LogHistoryColor.Text;
		label4.Text = Lang.UI.ConfigDialog.Font.FontName.Text;
		button2.Text = Lang.UI.ConfigDialog.Font.GetFontNames.Text;
		label8.Text = Lang.UI.ConfigDialog.Font.FontSize.Text;
		label7.Text = Lang.UI.ConfigDialog.Font.LineHeight.Text;

		tabPageSystem.Text = Lang.UI.ConfigDialog.System.Text;
		label21.Text = Lang.UI.ConfigDialog.System.Warning.Text;
		checkBox1.Text = Lang.UI.ConfigDialog.System.IgnoreCase.Text;
		checkBox2.Text = Lang.UI.ConfigDialog.System.UseRename.Text;
		checkBox10.Text = Lang.UI.ConfigDialog.System.UseReplace.Text;
		checkBox15.Text = Lang.UI.ConfigDialog.System.SearchSubfolder.Text;
		checkBox16.Text = Lang.UI.ConfigDialog.System.SortFileNames.Text;
		checkBox20.Text = Lang.UI.ConfigDialog.System.SystemFuncOverride.Text;
		checkBox19.Text = Lang.UI.ConfigDialog.System.SystemFuncOverrideWarn.Text;
		checkBox22.Text = Lang.UI.ConfigDialog.System.DuplicateFuncWarn.Text;
		checkBoxSystemFullSpace.Text = Lang.UI.ConfigDialog.System.WSIncludesFullWidth.Text;
		label11.Text = Lang.UI.ConfigDialog.System.ANSI.Text;

		tabPageSystem2.Text = Lang.UI.ConfigDialog.System2.Text;
		label24.Text = Lang.UI.ConfigDialog.System.Warning.Text;
		checkBoxSystemTripleSymbol.Text = Lang.UI.ConfigDialog.System2.IgnoreTripleSymbol.Text;
		checkBox26.Text = Lang.UI.ConfigDialog.System2.SaveInBinary.Text;
		checkBox32.Text = Lang.UI.ConfigDialog.System2.CompressSave.Text;
		checkBox29.Text = Lang.UI.ConfigDialog.System2.NoAutoCompleteCVar.Text;
		checkBox30.Text = Lang.UI.ConfigDialog.System2.DisallowUpdateCheck.Text;
		checkBox31.Text = Lang.UI.ConfigDialog.System2.UseERD.Text;
		checkBox34.Text = Lang.UI.ConfigDialog.System2.VarsizeDimConfig.Text;
		label25.Text = Lang.UI.ConfigDialog.System2.SaveLoadExt.Text;

		tabPageCompati.Text = Lang.UI.ConfigDialog.Compatibility.Text;
		label30.Text = Lang.UI.ConfigDialog.Compatibility.Warning.Text;
		checkBoxCompatiErrorLine.Text = Lang.UI.ConfigDialog.Compatibility.ExecuteErrorLine.Text;
		checkBoxCompatiCALLNAME.Text = Lang.UI.ConfigDialog.Compatibility.NameForCallname.Text;
		checkBoxCompatiRAND.Text = Lang.UI.ConfigDialog.Compatibility.EramakerRAND.Text;
		checkBox9.Text = Lang.UI.ConfigDialog.Compatibility.EramakerTIMES.Text;
		checkBoxFuncNoIgnoreCase.Text = Lang.UI.ConfigDialog.Compatibility.NoIgnoreCase.Text;
		checkBox28.Text = Lang.UI.ConfigDialog.Compatibility.CallEvent.Text;
		checkBoxCompatiSP.Text = Lang.UI.ConfigDialog.Compatibility.UseSPCharacters.Text;
		checkBoxCompatiLinefeedAs1739.Text = Lang.UI.ConfigDialog.Compatibility.ButtonWarp.Text;
		checkBox12.Text = Lang.UI.ConfigDialog.Compatibility.OmitArgs.Text;
		checkBox25.Text = Lang.UI.ConfigDialog.Compatibility.AutoTOSTR.Text;
		button7.Text = Lang.UI.ConfigDialog.Compatibility.EramakerStandard.Text;
		button8.Text = Lang.UI.ConfigDialog.Compatibility.EmueraStandard.Text;

		tabPageDebug.Text = Lang.UI.ConfigDialog.Debug.Text;
		checkBox23.Text = Lang.UI.ConfigDialog.Debug.CompatibilityWarn.Text;
		checkBox13.Text = Lang.UI.ConfigDialog.Debug.LoadingReport.Text;
		checkBox35.Text = Lang.UI.ConfigDialog.Debug.CheckDuplicateIdentifier.Text;
		label12.Text = Lang.UI.ConfigDialog.Debug.ReduceArgs.Text;
		comboBoxReduceArgumentOnLoad.Items[0] = Lang.UI.ConfigDialog.Debug.ReduceArgs.Never.Text;
		comboBoxReduceArgumentOnLoad.Items[1] = Lang.UI.ConfigDialog.Debug.ReduceArgs.OnUpdate.Text;
		comboBoxReduceArgumentOnLoad.Items[2] = Lang.UI.ConfigDialog.Debug.ReduceArgs.Always.Text;
		label15.Text = Lang.UI.ConfigDialog.Debug.WarnLevel.Text;
		comboBox5.Items[0] = Lang.UI.ConfigDialog.Debug.WarnLevel.Level0.Text;
		comboBox5.Items[1] = Lang.UI.ConfigDialog.Debug.WarnLevel.Level1.Text;
		comboBox5.Items[2] = Lang.UI.ConfigDialog.Debug.WarnLevel.Level2.Text;
		comboBox5.Items[3] = Lang.UI.ConfigDialog.Debug.WarnLevel.Level3.Text;
		checkBox11.Text = Lang.UI.ConfigDialog.Debug.IgnoreUnusedFuncs.Text;
		label13.Text = Lang.UI.ConfigDialog.Debug.FuncNotFoundWarn.Text;
		comboBox3.Items[0] = Lang.UI.ConfigDialog.Debug.WarnSetting.Ignore.Text;
		comboBox3.Items[1] = Lang.UI.ConfigDialog.Debug.WarnSetting.TotalNumber.Text;
		comboBox3.Items[2] = Lang.UI.ConfigDialog.Debug.WarnSetting.OncePerFile.Text;
		comboBox3.Items[3] = Lang.UI.ConfigDialog.Debug.WarnSetting.Always.Text;
		label14.Text = Lang.UI.ConfigDialog.Debug.UnusedFuncWarn.Text;
		comboBox4.Items[0] = Lang.UI.ConfigDialog.Debug.WarnSetting.Ignore.Text;
		comboBox4.Items[1] = Lang.UI.ConfigDialog.Debug.WarnSetting.TotalNumber.Text;
		comboBox4.Items[2] = Lang.UI.ConfigDialog.Debug.WarnSetting.OncePerFile.Text;
		comboBox4.Items[3] = Lang.UI.ConfigDialog.Debug.WarnSetting.Always.Text;
		button5.Text = Lang.UI.ConfigDialog.Debug.PlayerStandard.Text;
		button6.Text = Lang.UI.ConfigDialog.Debug.DeveloperStandard.Text;

		tabPageClipboard.Text = Lang.UI.ConfigDialog.Clipboard.Text;
		checkBoxCBIgnoreTags.Text = Lang.UI.ConfigDialog.Clipboard.IgnoreTags.Text;
		label29.Text = Lang.UI.ConfigDialog.Clipboard.ReplaceTags.Text;
		checkBoxCBNewLinesOnly.Text = Lang.UI.ConfigDialog.Clipboard.NewLineOnly.Text;
		checkBoxCBClearBuffer.Text = Lang.UI.ConfigDialog.Clipboard.ClearClipboard.Text;
		label27.Text = Lang.UI.ConfigDialog.Clipboard.TriggerToUse.Text;
		checkBoxCBTriggerLeftClick.Text = Lang.UI.ConfigDialog.Clipboard.LClick.Text;
		checkBoxCBTriggerMiddleClick.Text = Lang.UI.ConfigDialog.Clipboard.MClick.Text;
		checkBoxCBTriggerDoubleLeftClick.Text = Lang.UI.ConfigDialog.Clipboard.DoubleClick.Text;
		checkBoxCBTriggerAnyKeyWait.Text = Lang.UI.ConfigDialog.Clipboard.AnyKeyWait.Text;
		checkBoxCBTriggerInputWait.Text = Lang.UI.ConfigDialog.Clipboard.InputWait.Text;
		label28.Text = Lang.UI.ConfigDialog.Clipboard.LinesToClipboard.Text;
		label31.Text = Lang.UI.ConfigDialog.Clipboard.TotalBuffer.Text;
		label32.Text = Lang.UI.ConfigDialog.Clipboard.LinesToScroll.Text;
		label33.Text = Lang.UI.ConfigDialog.Clipboard.UpdateTime.Text;
		label34.Text = Lang.UI.ConfigDialog.Clipboard.ScrollThrough.Text;

		tabPageRikai.Text = Lang.UI.ConfigDialog.Rikai.Text;
		rikaiCheckBoxEnable.Text = Lang.UI.ConfigDialog.Rikai.RikaiEnable.Text;
		rikaiDictFilenameLabel.Text = Lang.UI.ConfigDialog.Rikai.RikaiFilename.Text;
		rikaiColorBoxBG.Text = Lang.UI.ConfigDialog.Font.BackgroundColor.Text;
		rikaiColorBoxText.Text = Lang.UI.ConfigDialog.Font.TextColor.Text;
		rikaiCheckBoxSeparateBoxes.Text = Lang.UI.ConfigDialog.Rikai.RikaiSeparateBox.Text;
		rikaiNote1.Text = Lang.UI.ConfigDialog.Rikai.RikaiLink.Text;
		rikaiNote3.Text = Lang.UI.ConfigDialog.Rikai.OtherEDICT1.Text;


		buttonSave.Text = Lang.UI.ConfigDialog.Save.Text;
		buttonReboot.Text = Lang.UI.ConfigDialog.SaveAndRestart.Text;
		buttonCancel.Text = Lang.UI.ConfigDialog.Cancel.Text;
		label16.Text = Lang.UI.ConfigDialog.ChangeWontTakeEffectUntilRestart.Text;

		#region Emuera.NET

		_useButtonFocusColor.Text = Lang.UI.ConfigDialog.DotNet.UseButtonFocusColor.Text;
		_useNewRandom.Text = Lang.UI.ConfigDialog.DotNet.UseNewRandom.Text;
		_useVAR.Text = Lang.UI.ConfigDialog.DotNet.UseVAR.Text;

		#endregion

		Size diff = tabControl.Size - tabControl.DisplayRectangle.Size + (Size)tabControl.Padding;
		Size size = new(0, 0);
		foreach (FlowLayoutPanel page in pages)
		{
			if (page.Size.Width + page.Margin.Size.Width > size.Width)
			{
				size.Width = page.Size.Width + page.Margin.Size.Width;
			}

			if (page.Size.Height + page.Margin.Size.Height > size.Height)
			{
				size.Height = page.Size.Height + page.Margin.Size.Height;
			}
		}

		tabControl.Size = new Size(size.Width + diff.Width, tabControl.Size.Height);
		diff = tabControl.Size - tabControl.DisplayRectangle.Size + (Size)tabControl.Padding;
		tabControl.Size = size + diff;

		foreach (FlowLayoutPanel page in pages)
		{
			diff = tabControl.DisplayRectangle.Size - page.Size;
			page.Location = new Point(diff.Width / 2, diff.Height / 2);
		}
	}

	private void shown(object sender, EventArgs e)
	{
		//フォントを事前読み込み
		foreach (FontFamily ff in new InstalledFontCollection().Families)
		{
			if (ff.IsStyleAvailable(FontStyle.Regular) &&
				ff.IsStyleAvailable(FontStyle.Bold) &&
				ff.IsStyleAvailable(FontStyle.Italic) &&
				ff.IsStyleAvailable(FontStyle.Strikeout) &&
				ff.IsStyleAvailable(FontStyle.Underline))
			{
				comboBox2.Items.Add(ff.Name);
			}
		}
	}

	private void buttonSave_Click(object sender, EventArgs e)
	{
		SaveAndClose(ConfigDialogResult.Save);
	}

	private void buttonReboot_Click(object sender, EventArgs e)
	{
		SaveAndClose(ConfigDialogResult.SaveReboot);
	}

	private void SaveAndClose(ConfigDialogResult result)
	{
		if (TrySaveAndClose(result) is string error)
		{
			Dialog.Show(TrMessageBox.ConfigError.Text, error);
		}
	}

	internal string? TrySaveAndClose(ConfigDialogResult result)
	{
		try
		{
			if (Commit(ReadControls(), result) is string error)
			{
				return error;
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return ex.Message;
		}

		Result = result;
		Close();
		return null;
	}

	private void buttonCancel_Click(object sender, EventArgs e)
	{
		Result = ConfigDialogResult.Cancel;
		Close();
	}

	public ConfigDialogResult Result = ConfigDialogResult.Cancel;

	internal bool SavedWindowGeometry { get; private set; }

	private void setCheckBox(CheckBox checkbox, ConfigCode code)
	{
		ConfigItem<bool> item = Settings.GetRequiredConfigItem<bool>(code);
		checkbox.Checked = item.Value;
		checkbox.Enabled = !item.Fixed;
	}

	private void setNumericUpDown(NumericUpDown updown, ConfigCode code)
	{
		ConfigItem<int> item = Settings.GetRequiredConfigItem<int>(code);
		decimal value = item.Value;
		if (updown.Maximum < value)
		{
			updown.Maximum = value;
		}

		if (updown.Minimum > value)
		{
			updown.Minimum = value;
		}

		updown.Value = value;
		updown.Enabled = !item.Fixed;
	}

	private void setColorBox(ColorBox colorBox, ConfigCode code)
	{
		ConfigItem<Color> item = Settings.GetRequiredConfigItem<Color>(code);
		colorBox.SelectingColor = item.Value;
		colorBox.Enabled = !item.Fixed;
	}

	/*		void setTextBox(TextBox textBox, ConfigCode code)
			{
				ConfigItem<string> item = (ConfigItem<string>)Settings.GetConfigItem(code);
				textBox.Text = item.Value;
				textBox.Enabled = !item.Fixed;
			}
	*/
	private void SaveFolderChanged(object? sender, EventArgs e)
	{
		UpdateMigrationOption(true);
	}

	private void UpdateMigrationOption(bool requested)
	{
		// Enabling the folder and recovering an interruption always require a check on startup.
		bool required = Settings.RequiresCheckOnEnable();
		checkSaveMigration.Enabled = checkBox24.Checked && !required;
		checkSaveMigration.Checked = checkBox24.Checked && (required || requested);
	}

	// Assigned by SetConfig(MainWindow) before the dialog is shown.
	private MainWindow parent = null!;

	public void SetConfig(MainWindow mainWindow)
	{
		parent = mainWindow;
		setCheckBox(checkBox1, ConfigCode.IgnoreCase);
		setCheckBox(checkBox2, ConfigCode.UseRenameFile);
		setCheckBox(checkBox3, ConfigCode.UseMouse);
		setCheckBox(checkBox4, ConfigCode.UseMenu);
		setCheckBox(checkBox5, ConfigCode.UseDebugCommand);
		setCheckBox(checkBox6, ConfigCode.AllowMultipleInstances);
		setCheckBox(checkBox7, ConfigCode.AutoSave);
		setCheckBox(checkBox8, ConfigCode.SizableWindow);
		setCheckBox(checkBox10, ConfigCode.UseReplaceFile);
		setCheckBox(checkBox11, ConfigCode.IgnoreUncalledFunction);
		//setCheckBox(checkBox12, ConfigCode.ReduceFormattedStringOnLoad);
		setCheckBox(checkBox13, ConfigCode.DisplayReport);
		setCheckBox(checkBox14, ConfigCode.ButtonWrap);
		setCheckBox(checkBox15, ConfigCode.SearchSubdirectory);
		setCheckBox(checkBox16, ConfigCode.SortWithFilename);
		setCheckBox(checkBox17, ConfigCode.SetWindowPos);
		setCheckBox(checkBox18, ConfigCode.UseKeyMacro);
		setCheckBox(checkBox20, ConfigCode.AllowFunctionOverloading);
		setCheckBox(checkBox19, ConfigCode.WarnFunctionOverloading);
		setCheckBox(checkBox21, ConfigCode.WindowMaximixed);
		setCheckBox(checkBox22, ConfigCode.WarnNormalFunctionOverloading);
		setCheckBox(checkBox23, ConfigCode.WarnBackCompatibility);
		setCheckBox(checkBoxCompatiErrorLine, ConfigCode.CompatiErrorLine);
		setCheckBox(checkBoxCompatiCALLNAME, ConfigCode.CompatiCALLNAME);
		setCheckBox(checkBox24, ConfigCode.UseSaveFolder);
		UpdateMigrationOption(Settings.MigrationState == SaveMigrationState.Requested);

		#region EM_私家版_Emuera多言語化改造

		setCheckBox(checkBox33, ConfigCode.EnglishConfigOutput);

		#endregion

		setCheckBox(checkBoxCompatiRAND, ConfigCode.CompatiRAND);
		setCheckBox(checkBoxCompatiLinefeedAs1739, ConfigCode.CompatiLinefeedAs1739);
		setCheckBox(checkBox28, ConfigCode.CompatiCallEvent);
		setCheckBox(checkBoxFuncNoIgnoreCase, ConfigCode.CompatiFunctionNoignoreCase);
		setCheckBox(checkBoxSystemFullSpace, ConfigCode.SystemAllowFullSpace);
		setCheckBox(checkBox12, ConfigCode.CompatiFuncArgOptional);
		setCheckBox(checkBox25, ConfigCode.CompatiFuncArgAutoConvert);
		setCheckBox(checkBox26, ConfigCode.SystemSaveInBinary);
		setCheckBox(checkBoxSystemTripleSymbol, ConfigCode.SystemIgnoreTripleSymbol);
		setCheckBox(checkBoxCompatiSP, ConfigCode.CompatiSPChara);
		setCheckBox(checkBox9, ConfigCode.TimesNotRigorousCalculation);
		setCheckBox(checkBox29, ConfigCode.SystemNoTarget);
		setCheckBox(checkBox30, ConfigCode.ForbidUpdateCheck);
		setCheckBox(checkBox31, ConfigCode.UseERD);
		setCheckBox(checkBox34, ConfigCode.VarsizeDimConfig);
		setCheckBox(checkBox35, ConfigCode.CheckDuplicateIdentifier);

		#region EM_私家版_セーブ圧縮

		setCheckBox(checkBox32, ConfigCode.ZipSaveData);

		#endregion

		LoadGeometryControls();
		setNumericUpDown(numericUpDown4, ConfigCode.MaxLog);
		setNumericUpDown(numericUpDown1, ConfigCode.PrintCPerLine);
		setNumericUpDown(numericUpDown9, ConfigCode.PrintCLength);
		setNumericUpDown(numericUpDown7, ConfigCode.FPS);
		setNumericUpDown(numericUpDown8, ConfigCode.ScrollHeight);
		setNumericUpDown(numericUpDown10, ConfigCode.InfiniteLoopAlertTime);
		setNumericUpDown(numericUpDown11, ConfigCode.SaveDataNos);

		setNumericUpDown(numericUpDownPosX, ConfigCode.WindowPosX);
		setNumericUpDown(numericUpDownPosY, ConfigCode.WindowPosY);

		setColorBox(colorBoxFG, ConfigCode.ForeColor);
		setColorBox(colorBoxBG, ConfigCode.BackColor);
		setColorBox(colorBoxSelecting, ConfigCode.FocusColor);
		setColorBox(colorBoxBacklog, ConfigCode.LogColor);

		setCheckBox(checkBox36, ConfigCode.PluginAvailableWarn);


		ConfigItem<TextDrawingMode> itemTDM = Settings.GetRequiredConfigItem<TextDrawingMode>(ConfigCode.TextDrawingMode);
		switch (itemTDM.Value)
		{
			case TextDrawingMode.WINAPI:
				comboBoxTextDrawingMode.SelectedIndex = 0; break;
			case TextDrawingMode.TEXTRENDERER:
				comboBoxTextDrawingMode.SelectedIndex = 1; break;
			case TextDrawingMode.GRAPHICS:
				comboBoxTextDrawingMode.SelectedIndex = 2; break;
		}

		comboBoxTextDrawingMode.Enabled = !itemTDM.Fixed;

		ConfigItem<string> itemStr = Settings.GetRequiredConfigItem<string>(ConfigCode.FontName);
		string fontname = itemStr.Value;
		int nameIndex = comboBox2.Items.IndexOf(fontname);
		if (nameIndex >= 0)
		{
			comboBox2.SelectedIndex = nameIndex;
		}
		else
		{
			comboBox2.Text = fontname;
			//nameIndex = comboBox2.Items.IndexOf("ＭＳ ゴシック");
			//if (nameIndex >= 0)
			//    comboBox2.SelectedIndex = nameIndex;
		}

		comboBox2.Enabled = !itemStr.Fixed;


		ConfigItem<ReduceArgumentOnLoadFlag> itemRA =
			Settings.GetRequiredConfigItem<ReduceArgumentOnLoadFlag>(ConfigCode.ReduceArgumentOnLoad);
		switch (itemRA.Value)
		{
			case ReduceArgumentOnLoadFlag.NO:
				comboBoxReduceArgumentOnLoad.SelectedIndex = 0; break;
			case ReduceArgumentOnLoadFlag.ONCE:
				comboBoxReduceArgumentOnLoad.SelectedIndex = 1; break;
			case ReduceArgumentOnLoadFlag.YES:
				comboBoxReduceArgumentOnLoad.SelectedIndex = 2; break;
		}

		comboBoxReduceArgumentOnLoad.Enabled = !itemRA.Fixed;


		ConfigItem<int> itemInt = Settings.GetRequiredConfigItem<int>(ConfigCode.DisplayWarningLevel);
		if (itemInt.Value <= 0)
		{
			comboBox5.SelectedIndex = 0;
		}
		else if (itemInt.Value >= 3)
		{
			comboBox5.SelectedIndex = 3;
		}
		else
		{
			comboBox5.SelectedIndex = itemInt.Value;
		}

		comboBox5.Enabled = !itemInt.Fixed;


		ConfigItem<DisplayWarningFlag> itemDWF = Settings.GetRequiredConfigItem<DisplayWarningFlag>(ConfigCode.FunctionNotFoundWarning);
		switch (itemDWF.Value)
		{
			case DisplayWarningFlag.IGNORE:
				comboBox3.SelectedIndex = 0; break;
			case DisplayWarningFlag.LATER:
				comboBox3.SelectedIndex = 1; break;
			case DisplayWarningFlag.ONCE:
				comboBox3.SelectedIndex = 2; break;
			case DisplayWarningFlag.DISPLAY:
				comboBox3.SelectedIndex = 3; break;
		}

		comboBox3.Enabled = !itemDWF.Fixed;

		itemDWF = Settings.GetRequiredConfigItem<DisplayWarningFlag>(ConfigCode.FunctionNotCalledWarning);
		switch (itemDWF.Value)
		{
			case DisplayWarningFlag.IGNORE:
				comboBox4.SelectedIndex = 0; break;
			case DisplayWarningFlag.LATER:
				comboBox4.SelectedIndex = 1; break;
			case DisplayWarningFlag.ONCE:
				comboBox4.SelectedIndex = 2; break;
			case DisplayWarningFlag.DISPLAY:
				comboBox4.SelectedIndex = 3; break;
		}

		comboBox4.Enabled = !itemDWF.Fixed;

		ConfigItem<UseLanguage> itemLang = Settings.GetRequiredConfigItem<UseLanguage>(ConfigCode.useLanguage);
		comboBox1.Enabled = !itemLang.Fixed;
		switch (itemLang.Value)
		{
			case UseLanguage.JAPANESE:
				comboBox1.SelectedIndex = 0; break;
			case UseLanguage.KOREAN:
				comboBox1.SelectedIndex = 1; break;
			case UseLanguage.CHINESE_HANS:
				comboBox1.SelectedIndex = 2; break;
			case UseLanguage.CHINESE_HANT:
				comboBox1.SelectedIndex = 3; break;
		}

		ConfigItem<TextEditorType> itemET = Settings.GetRequiredConfigItem<TextEditorType>(ConfigCode.EditorType);
		switch (itemET.Value)
		{
			case TextEditorType.SAKURA:
				comboBox6.SelectedIndex = 0; break;
			case TextEditorType.TERAPAD:
				comboBox6.SelectedIndex = 1; break;
			case TextEditorType.EMEDITOR:
				comboBox6.SelectedIndex = 2; break;
			case TextEditorType.USER_SETTING:
				comboBox6.SelectedIndex = 3; break;
		}

		comboBox6.Enabled = !itemET.Fixed;


		textBox1.Text = Settings.GetConfigValue<string>(ConfigCode.TextEditor);
		textBox2.Text = Settings.GetConfigValue<string>(ConfigCode.EditorArgument);
		textBox2.Enabled = itemET.Value == TextEditorType.USER_SETTING;

		_useButtonFocusColor.Checked = edit.Json.UseButtonFocusBackgroundColor;
		_useNewRandom.Checked = edit.Json.UseNewRandom;
		_useVAR.Checked = edit.Json.UseScopedVariableInstruction;

		#region EM_私家版_LoadText＆SaveText機能拡張

		{
			ConfigItem<List<string>> item = Settings.GetRequiredConfigItem<List<string>>(ConfigCode.ValidExtension);
			textBox3.Text = item.ValueToString();
			textBox3.Enabled = !item.Fixed;
		}

		#endregion

		#region EE_行連結の改行コード置換

		{
			textBox4.Text = Settings.GetConfigValue<string>(ConfigCode.ReplaceContinuationBR);
		}

		#endregion

		#region EE_AnchorのCB機能移植

		setCheckBox(checkBoxCBIgnoreTags, ConfigCode.CBIgnoreTags);
		textBoxCBReplaceTags.Text = Settings.GetConfigValue<string>(ConfigCode.CBReplaceTags);
		setCheckBox(checkBoxCBNewLinesOnly, ConfigCode.CBNewLinesOnly);
		setCheckBox(checkBoxCBClearBuffer, ConfigCode.CBClearBuffer);
		setCheckBox(checkBoxCBTriggerLeftClick, ConfigCode.CBTriggerLeftClick);
		setCheckBox(checkBoxCBTriggerMiddleClick, ConfigCode.CBTriggerMiddleClick);
		setCheckBox(checkBoxCBTriggerDoubleLeftClick, ConfigCode.CBTriggerDoubleLeftClick);
		setCheckBox(checkBoxCBTriggerAnyKeyWait, ConfigCode.CBTriggerAnyKeyWait);
		setCheckBox(checkBoxCBTriggerInputWait, ConfigCode.CBTriggerInputWait);
		setNumericUpDown(numericUpDownCBMaxCB, ConfigCode.CBMaxCB);
		setNumericUpDown(numericUpDownCBBufferSize, ConfigCode.CBBufferSize);
		setNumericUpDown(numericUpDownCBScrollCount, ConfigCode.CBScrollCount);
		setNumericUpDown(numericUpDownCBMinTimer, ConfigCode.CBMinTimer);

		#endregion

		setCheckBox(rikaiCheckBoxEnable, ConfigCode.RikaiEnabled);
		setCheckBox(rikaiCheckBoxSeparateBoxes, ConfigCode.RikaiUseSeparateBoxes);
		setColorBox(rikaiColorBoxBG, ConfigCode.RikaiColorBack);
		setColorBox(rikaiColorBoxText, ConfigCode.RikaiColorText);
		rikaiDictFilenameTextBox.Text = Settings.GetConfigValue<string>(ConfigCode.RikaiFilename);

		setCheckBox(checkBox27, ConfigCode.Ctrl_Z_Enabled);
		if (edit.ReadOnly)
		{
			Dialog.ShowReadOnlySettings(label16, [.. pages, buttonSave, buttonReboot]);
		}
	}

	private void LoadGeometryControls()
	{
		setNumericUpDown(numericUpDown2, ConfigCode.WindowX);
		setNumericUpDown(numericUpDown3, ConfigCode.WindowY);
		setNumericUpDown(numericUpDown5, ConfigCode.FontSize);
		setNumericUpDown(numericUpDown6, ConfigCode.LineHeight);
	}

	private ConfigData ReadControls()
	{
		ConfigData config = Settings.Copy();
		config.GetRequiredConfigItem(ConfigCode.IgnoreCase).SetValue(checkBox1.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseRenameFile).SetValue(checkBox2.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseMouse).SetValue(checkBox3.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseMenu).SetValue(checkBox4.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseDebugCommand).SetValue(checkBox5.Checked);
		config.GetRequiredConfigItem(ConfigCode.AllowMultipleInstances).SetValue(checkBox6.Checked);
		config.GetRequiredConfigItem(ConfigCode.AutoSave).SetValue(checkBox7.Checked);
		config.GetRequiredConfigItem(ConfigCode.SizableWindow).SetValue(checkBox8.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseReplaceFile).SetValue(checkBox10.Checked);
		config.GetRequiredConfigItem(ConfigCode.IgnoreUncalledFunction).SetValue(checkBox11.Checked);
		//config.GetConfigItem(ConfigCode.ReduceFormattedStringOnLoad).SetValue<bool>(checkBox12.Checked);
		config.GetRequiredConfigItem(ConfigCode.DisplayReport).SetValue(checkBox13.Checked);
		config.GetRequiredConfigItem(ConfigCode.ButtonWrap).SetValue(checkBox14.Checked);
		config.GetRequiredConfigItem(ConfigCode.SearchSubdirectory).SetValue(checkBox15.Checked);
		config.GetRequiredConfigItem(ConfigCode.SortWithFilename).SetValue(checkBox16.Checked);
		config.GetRequiredConfigItem(ConfigCode.SetWindowPos).SetValue(checkBox17.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseKeyMacro).SetValue(checkBox18.Checked);
		config.GetRequiredConfigItem(ConfigCode.AllowFunctionOverloading).SetValue(checkBox20.Checked);
		config.GetRequiredConfigItem(ConfigCode.WarnFunctionOverloading).SetValue(checkBox19.Checked);
		config.GetRequiredConfigItem(ConfigCode.WindowMaximixed).SetValue(checkBox21.Checked);
		config.GetRequiredConfigItem(ConfigCode.WarnNormalFunctionOverloading).SetValue(checkBox22.Checked);
		config.GetRequiredConfigItem(ConfigCode.WarnBackCompatibility).SetValue(checkBox23.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiErrorLine).SetValue(checkBoxCompatiErrorLine.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiCALLNAME).SetValue(checkBoxCompatiCALLNAME.Checked);
		config.ConfigureSaveFolder(checkBox24.Checked, checkSaveMigration.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiRAND).SetValue(checkBoxCompatiRAND.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiLinefeedAs1739).SetValue(checkBoxCompatiLinefeedAs1739.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiCallEvent).SetValue(checkBox28.Checked);

		config.GetRequiredConfigItem(ConfigCode.CompatiFuncArgOptional).SetValue(checkBox12.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiFuncArgAutoConvert).SetValue(checkBox25.Checked);
		config.GetRequiredConfigItem(ConfigCode.SystemSaveInBinary).SetValue(checkBox26.Checked);
		config.GetRequiredConfigItem(ConfigCode.SystemIgnoreTripleSymbol).SetValue(checkBoxSystemTripleSymbol.Checked);

		config.GetRequiredConfigItem(ConfigCode.CompatiFunctionNoignoreCase).SetValue(checkBoxFuncNoIgnoreCase.Checked);
		config.GetRequiredConfigItem(ConfigCode.SystemAllowFullSpace).SetValue(checkBoxSystemFullSpace.Checked);
		config.GetRequiredConfigItem(ConfigCode.CompatiSPChara).SetValue(checkBoxCompatiSP.Checked);
		config.GetRequiredConfigItem(ConfigCode.TimesNotRigorousCalculation).SetValue(checkBox9.Checked);
		config.GetRequiredConfigItem(ConfigCode.SystemNoTarget).SetValue(checkBox29.Checked);
		config.GetRequiredConfigItem(ConfigCode.ForbidUpdateCheck).SetValue(checkBox30.Checked);
		config.GetRequiredConfigItem(ConfigCode.UseERD).SetValue(checkBox31.Checked);
		config.GetRequiredConfigItem(ConfigCode.VarsizeDimConfig).SetValue(checkBox34.Checked);
		config.GetRequiredConfigItem(ConfigCode.CheckDuplicateIdentifier).SetValue(checkBox35.Checked);

		config.GetRequiredConfigItem(ConfigCode.WindowX).SetValue((int)numericUpDown2.Value);
		config.GetRequiredConfigItem(ConfigCode.WindowY).SetValue((int)numericUpDown3.Value);
		config.GetRequiredConfigItem(ConfigCode.MaxLog).SetValue((int)numericUpDown4.Value);
		config.GetRequiredConfigItem(ConfigCode.PrintCPerLine).SetValue((int)numericUpDown1.Value);
		config.GetRequiredConfigItem(ConfigCode.PrintCLength).SetValue((int)numericUpDown9.Value);
		config.GetRequiredConfigItem(ConfigCode.LineHeight).SetValue((int)numericUpDown6.Value);
		config.GetRequiredConfigItem(ConfigCode.FPS).SetValue((int)numericUpDown7.Value);
		config.GetRequiredConfigItem(ConfigCode.ScrollHeight).SetValue((int)numericUpDown8.Value);
		config.GetRequiredConfigItem(ConfigCode.InfiniteLoopAlertTime).SetValue((int)numericUpDown10.Value);
		config.GetRequiredConfigItem(ConfigCode.SaveDataNos).SetValue((int)numericUpDown11.Value);

		config.GetRequiredConfigItem(ConfigCode.WindowPosX).SetValue((int)numericUpDownPosX.Value);
		config.GetRequiredConfigItem(ConfigCode.WindowPosY).SetValue((int)numericUpDownPosY.Value);

		config.GetRequiredConfigItem(ConfigCode.FontSize).SetValue((int)numericUpDown5.Value);
		int nameIndex = comboBox2.SelectedIndex;
		if (nameIndex >= 0)
		{
			// The list holds font family names only, so a selected index implies a selected string
			config.GetRequiredConfigItem(ConfigCode.FontName).SetValue((string)comboBox2.SelectedItem!);
		}
		else
		{
			config.GetRequiredConfigItem(ConfigCode.FontName).SetValue(comboBox2.Text);
		}


		config.GetRequiredConfigItem(ConfigCode.ForeColor).SetValue(colorBoxFG.SelectingColor);
		config.GetRequiredConfigItem(ConfigCode.BackColor).SetValue(colorBoxBG.SelectingColor);
		config.GetRequiredConfigItem(ConfigCode.FocusColor).SetValue(colorBoxSelecting.SelectingColor);
		config.GetRequiredConfigItem(ConfigCode.LogColor).SetValue(colorBoxBacklog.SelectingColor);

		switch (comboBoxTextDrawingMode.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.TextDrawingMode).SetValue(TextDrawingMode.WINAPI); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.TextDrawingMode).SetValue(TextDrawingMode.TEXTRENDERER); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.TextDrawingMode).SetValue(TextDrawingMode.GRAPHICS); break;
		}

		switch (comboBoxReduceArgumentOnLoad.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.ReduceArgumentOnLoad).SetValue(ReduceArgumentOnLoadFlag.NO); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.ReduceArgumentOnLoad).SetValue(ReduceArgumentOnLoadFlag.ONCE); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.ReduceArgumentOnLoad).SetValue(ReduceArgumentOnLoadFlag.YES); break;
		}

		config.GetRequiredConfigItem(ConfigCode.DisplayWarningLevel).SetValue(comboBox5.SelectedIndex);


		switch (comboBox3.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotFoundWarning).SetValue(DisplayWarningFlag.IGNORE); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotFoundWarning).SetValue(DisplayWarningFlag.LATER); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotFoundWarning).SetValue(DisplayWarningFlag.ONCE); break;
			case 3:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotFoundWarning).SetValue(DisplayWarningFlag.DISPLAY); break;
		}

		switch (comboBox4.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotCalledWarning).SetValue(DisplayWarningFlag.IGNORE); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotCalledWarning).SetValue(DisplayWarningFlag.LATER); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotCalledWarning).SetValue(DisplayWarningFlag.ONCE); break;
			case 3:
				config.GetRequiredConfigItem(ConfigCode.FunctionNotCalledWarning).SetValue(DisplayWarningFlag.DISPLAY); break;
		}

		switch (comboBox1.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.useLanguage).SetValue(UseLanguage.JAPANESE); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.useLanguage).SetValue(UseLanguage.KOREAN); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.useLanguage).SetValue(UseLanguage.CHINESE_HANS); break;
			case 3:
				config.GetRequiredConfigItem(ConfigCode.useLanguage).SetValue(UseLanguage.CHINESE_HANT); break;
		}

		switch (comboBox6.SelectedIndex)
		{
			case 0:
				config.GetRequiredConfigItem(ConfigCode.EditorType).SetValue(TextEditorType.SAKURA); break;
			case 1:
				config.GetRequiredConfigItem(ConfigCode.EditorType).SetValue(TextEditorType.TERAPAD); break;
			case 2:
				config.GetRequiredConfigItem(ConfigCode.EditorType).SetValue(TextEditorType.EMEDITOR); break;
			case 3:
				config.GetRequiredConfigItem(ConfigCode.EditorType).SetValue(TextEditorType.USER_SETTING); break;
		}

		config.GetRequiredConfigItem(ConfigCode.TextEditor).SetValue(textBox1.Text);
		config.GetRequiredConfigItem(ConfigCode.EditorArgument).SetValue(textBox2.Text);

		#region EM_私家版_LoadText＆SaveText機能拡張

		config.GetRequiredConfigItem(ConfigCode.ValidExtension).TryParse(textBox3.Text);

		#endregion

		#region EE_行連結の改行コード置換

		config.GetRequiredConfigItem(ConfigCode.ReplaceContinuationBR).TryParse(textBox4.Text);

		#endregion

		#region EM_私家版_セーブ圧縮

		config.GetRequiredConfigItem(ConfigCode.ZipSaveData).SetValue(checkBox32.Checked);

		#endregion

		#region EM_私家版_多言語化改造

		if (comboBox7.SelectedItem is LanguageOption language)
		{
			config.GetRequiredConfigItem(ConfigCode.EmueraLang).SetValue(language.Value);
		}

		config.GetRequiredConfigItem(ConfigCode.EnglishConfigOutput).SetValue(checkBox33.Checked);

		#endregion

		#region EE_AnchorのCB機能移植

		config.GetRequiredConfigItem(ConfigCode.CBIgnoreTags).SetValue(checkBoxCBIgnoreTags.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBReplaceTags).SetValue(textBoxCBReplaceTags.Text);
		config.GetRequiredConfigItem(ConfigCode.CBNewLinesOnly).SetValue(checkBoxCBNewLinesOnly.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBClearBuffer).SetValue(checkBoxCBClearBuffer.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBTriggerLeftClick).SetValue(checkBoxCBTriggerLeftClick.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBTriggerMiddleClick).SetValue(checkBoxCBTriggerMiddleClick.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBTriggerDoubleLeftClick).SetValue(checkBoxCBTriggerDoubleLeftClick.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBTriggerAnyKeyWait).SetValue(checkBoxCBTriggerAnyKeyWait.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBTriggerInputWait).SetValue(checkBoxCBTriggerInputWait.Checked);
		config.GetRequiredConfigItem(ConfigCode.CBMaxCB).SetValue((int)numericUpDownCBMaxCB.Value);
		config.GetRequiredConfigItem(ConfigCode.CBBufferSize).SetValue((int)numericUpDownCBBufferSize.Value);
		config.GetRequiredConfigItem(ConfigCode.CBScrollCount).SetValue((int)numericUpDownCBScrollCount.Value);
		config.GetRequiredConfigItem(ConfigCode.CBMinTimer).SetValue((int)numericUpDownCBMinTimer.Value);

		#endregion

		config.GetRequiredConfigItem(ConfigCode.RikaiEnabled).SetValue(rikaiCheckBoxEnable.Checked);
		config.GetRequiredConfigItem(ConfigCode.RikaiFilename).SetValue(rikaiDictFilenameTextBox.Text);
		config.GetRequiredConfigItem(ConfigCode.RikaiColorBack).SetValue(rikaiColorBoxBG.SelectingColor);
		config.GetRequiredConfigItem(ConfigCode.RikaiColorText).SetValue(rikaiColorBoxText.SelectingColor);
		config.GetRequiredConfigItem(ConfigCode.RikaiUseSeparateBoxes).SetValue(rikaiCheckBoxSeparateBoxes.Checked);

		config.GetRequiredConfigItem(ConfigCode.Ctrl_Z_Enabled).SetValue(checkBox27.Checked);

		config.GetRequiredConfigItem(ConfigCode.PluginAvailableWarn).SetValue(checkBox36.Checked);

		return config;
	}

	private string? Commit(ConfigData config, ConfigDialogResult action)
	{
		WindowGeometry previous = WindowGeometry.FromSettings(Settings);
		// ExitThread can skip FormClosing. Include the pending resize in this same guarded
		// commit unless the user explicitly edited geometry, including on a previous attempt.
		if (action == ConfigDialogResult.SaveReboot && !SavedWindowGeometry
			&& previous == WindowGeometry.FromSettings(config) && parent.PendingGeometry is WindowGeometry pending)
		{
			pending.ApplyTo(config);
		}

		edit.Json.UseButtonFocusBackgroundColor = _useButtonFocusColor.Checked;
		edit.Json.UseNewRandom = _useNewRandom.Checked;
		edit.Json.UseScopedVariableInstruction = _useVAR.Checked;
		ConfigCommit result = edit.Commit(config);
		switch (result)
		{
			case ConfigCommit.ReadOnly:
				return Dialog.ReadOnlyMessage;
			case ConfigCommit.Changed:
				return TrMessageBox.ConfigChanged.Text;
			case ConfigCommit.Failed:
				return string.Format(TrMessageBox.ConfigSaveFailed.Text, ConfigData.ConfigPath.FullName);
			case ConfigCommit.Saved:
			case ConfigCommit.MainOnly:
				// A partial commit still supersedes any pending resize, even if the user cancels.
				SavedWindowGeometry |= previous != WindowGeometry.FromSettings(Settings);
				if (result == ConfigCommit.MainOnly && SavedWindowGeometry)
				{
					// A retry reads the controls again. Keep them in sync with the committed geometry.
					LoadGeometryControls();
				}

				ConfigData.Instance.GetRequiredConfigItem(ConfigCode.EmueraLang).SetValue(config.GetConfigValue<string>(ConfigCode.EmueraLang));
				Config.UpdateLangSetting(ConfigData.Instance);
				return result == ConfigCommit.Saved ? null : TrMessageBox.ConfigPartiallySaved.Text;
			default:
				throw new InvalidOperationException();
		}
	}

	private void comboBoxReduceArgumentOnLoad_SelectedIndexChanged(object sender, EventArgs e)
	{
		//いちいち切り替えるのが面倒なのでまとめて却下
		/*if (comboBoxReduceArgumentOnLoad.SelectedIndex == 0)
		{
			comboBox3.Enabled = false;
			comboBox4.Enabled = false;
			comboBox5.Enabled = false;
			checkBox12.Enabled = false;
			checkBox11.Enabled = false;
		}
		else
		{
			comboBox3.Enabled = true;
			comboBox4.Enabled = true;
			comboBox5.Enabled = true;
			checkBox12.Enabled = true;
			checkBox11.Enabled = true;
		}*/
	}


	private void button1_Click(object sender, EventArgs e)
	{
		if (parent == null)
		{
			return;
		}

		if (numericUpDown2.Enabled)
		{
			numericUpDown2.Value = parent.MainPicBox.Width;
		}

		if (numericUpDown3.Enabled)
		{
			numericUpDown3.Value = parent.MainPicBox.Height + Config.LineHeight;
		}
	}

	private void button3_Click(object sender, EventArgs e)
	{
		if (parent == null)
		{
			return;
		}

		if (numericUpDownPosX.Enabled)
		{
			if (numericUpDownPosX.Maximum < parent.Location.X)
			{
				numericUpDownPosX.Maximum = parent.Location.X;
			}

			if (numericUpDownPosX.Minimum > parent.Location.X)
			{
				numericUpDownPosX.Minimum = parent.Location.X;
			}

			numericUpDownPosX.Value = parent.Location.X;
		}

		if (numericUpDownPosY.Enabled)
		{
			if (numericUpDownPosY.Maximum < parent.Location.Y)
			{
				numericUpDownPosY.Maximum = parent.Location.Y;
			}

			if (numericUpDownPosY.Minimum > parent.Location.Y)
			{
				numericUpDownPosY.Minimum = parent.Location.Y;
			}

			numericUpDownPosY.Value = parent.Location.Y;
		}
	}

	private void button2_Click(object sender, EventArgs e)
	{
		if (!comboBox2.Enabled)
		{
			return;
		}

		foreach (FontFamily ff in new InstalledFontCollection().Families)
		{
			if (ff.IsStyleAvailable(FontStyle.Regular) &&
				ff.IsStyleAvailable(FontStyle.Bold) &&
				ff.IsStyleAvailable(FontStyle.Italic) &&
				ff.IsStyleAvailable(FontStyle.Strikeout) &&
				ff.IsStyleAvailable(FontStyle.Underline))
			{
				comboBox2.Items.Add(ff.Name);
			}
		}

		string selectedFontName = comboBox2.Text;

		#region EE_フォントファイル対応

		if (Directory.Exists(Program.FontRoot.FullName))
		{
			PrivateFontCollection pfc = new();
			foreach (string fontFile in Directory.GetFiles(Program.FontRoot.FullName, "*.ttf", SearchOption.AllDirectories))
			{
				pfc.AddFontFile(fontFile);
			}

			foreach (string fontFile in Directory.GetFiles(Program.FontRoot.FullName, "*.otf", SearchOption.AllDirectories))
			{
				pfc.AddFontFile(fontFile);
			}

			foreach (FontFamily ff in pfc.Families)
			{
				/**
				if (!ff.IsStyleAvailable(FontStyle.Regular))
					continue;
				if (!ff.IsStyleAvailable(FontStyle.Bold))
					continue;
				if (!ff.IsStyleAvailable(FontStyle.Italic))
					continue;
				if (!ff.IsStyleAvailable(FontStyle.Strikeout))
					continue;
				if (!ff.IsStyleAvailable(FontStyle.Underline))
					continue;
				**/
				comboBox2.Items.Add(ff.Name);
			}
		}

		#endregion

		string fontname = comboBox2.Text;
		if (!string.IsNullOrEmpty(fontname))
		{
			int nameIndex = comboBox2.Items.IndexOf(fontname);
			if (nameIndex >= 0)
			{
				comboBox2.SelectedIndex = nameIndex;
			}
		}
	}

	private void button4_Click(object sender, EventArgs e)
	{
		openFileDialog1.InitialDirectory = @"c:\Program Files";
		openFileDialog1.FileName = "";
		DialogResult res = openFileDialog1.ShowDialog();
		if (res == DialogResult.OK)
		{
			textBox1.Text = openFileDialog1.FileName;
		}
	}


	private static int setCheckBoxChecked(CheckBox checkbox, bool flag)
	{
		if (checkbox.Checked == flag)
		{
			return 0; //変更不要
		}

		if (!checkbox.Enabled)
		{
			return -1; //変更したいけど許可されなかった
		}

		checkbox.Checked = flag;
		return 1; //変更した
	}

	private static int setComboBoxChanged(ComboBox combobox, int value)
	{
		if (combobox.SelectedIndex == value)
		{
			return 0; //変更不要
		}

		if (!combobox.Enabled)
		{
			return -1; //変更したいけど許可されなかった
		}

		combobox.SelectedIndex = value;
		return 1; //変更した
	}

	private void button7_Click(object sender, EventArgs e)
	{
		//eramaker仕様
		bool disenabled = false;
		disenabled |= setCheckBoxChecked(checkBoxCompatiErrorLine, true) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiCALLNAME, true) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiRAND, true) < 0;
		disenabled |= setCheckBoxChecked(checkBoxFuncNoIgnoreCase, true) < 0;
		disenabled |= setCheckBoxChecked(checkBox28, true) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiSP, true) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiLinefeedAs1739, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox12, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox25, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox9, true) < 0;
		if (disenabled)
		{
			Dialog.Show(TrMessageBox.UnableChangeSetting.Text, TrMessageBox.NotAllowChangeSetting.Text);
		}
	}

	private void button8_Click(object sender, EventArgs e)
	{
		//最新Emuera仕様 - 全部false
		bool disenabled = false;
		disenabled |= setCheckBoxChecked(checkBoxCompatiErrorLine, false) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiCALLNAME, false) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiRAND, false) < 0;
		disenabled |= setCheckBoxChecked(checkBoxFuncNoIgnoreCase, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox28, false) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiLinefeedAs1739, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox12, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox25, false) < 0;
		disenabled |= setCheckBoxChecked(checkBoxCompatiSP, false) < 0;
		disenabled |= setCheckBoxChecked(checkBox9, false) < 0;
		if (disenabled)
		{
			Dialog.Show(TrMessageBox.UnableChangeSetting.Text, TrMessageBox.NotAllowChangeSetting.Text);
		}
	}

	//互換性チェックはいじらないように変更
	private void button5_Click(object sender, EventArgs e)
	{
		//解析のユーザー向け設定（デフォルト設定と同じ）
		bool disenabled = false;
		//disenabled |= setCheckBoxChecked(checkBox23, true) < 0;
		disenabled |= setCheckBoxChecked(checkBox13, false) < 0;
		disenabled |= setComboBoxChanged(comboBoxReduceArgumentOnLoad, 0) < 0;
		disenabled |= setComboBoxChanged(comboBox5, 1) < 0;
		disenabled |= setCheckBoxChecked(checkBox11, true) < 0;
		disenabled |= setComboBoxChanged(comboBox3, 0) < 0;
		disenabled |= setComboBoxChanged(comboBox4, 0) < 0;
		if (disenabled)
		{
			Dialog.Show(TrMessageBox.UnableChangeSetting.Text, TrMessageBox.NotAllowChangeSetting.Text);
		}
	}

	private void button6_Click(object sender, EventArgs e)
	{
		//解析の開発者向け設定（関数名以外はしっかりチェックする）
		bool disenabled = false;
		//disenabled |= setCheckBoxChecked(checkBox23, true) < 0;
		disenabled |= setCheckBoxChecked(checkBox13, true) < 0;
		disenabled |= setComboBoxChanged(comboBoxReduceArgumentOnLoad, 2) < 0;
		disenabled |= setComboBoxChanged(comboBox5, 0) < 0;
		disenabled |= setCheckBoxChecked(checkBox11, true) < 0;
		disenabled |= setComboBoxChanged(comboBox3, 0) < 0;
		disenabled |= setComboBoxChanged(comboBox4, 0) < 0;
		if (disenabled)
		{
			Dialog.Show(TrMessageBox.UnableChangeSetting.Text, TrMessageBox.NotAllowChangeSetting.Text);
		}
	}

	private void comboBox6_SelectedIndexChanged(object sender, EventArgs e)
	{
		textBox2.Enabled = ((ComboBox)sender).SelectedIndex == 3;
	}

	private void rikaiFlowLayoutPanel_Paint(object sender, PaintEventArgs e)
	{ }

	private void rikaiDictFilenameLabel_Click(object sender, EventArgs e)
	{ }

	private void rikaiNote2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
	{
		// UseShellExecute defaults to false on .NET, so the URL has to be opened through the shell
		Process.Start(new ProcessStartInfo("https://wiki.eragames.rip/index.php/Emuera-Rikaichan") { UseShellExecute = true });
	}

	private void checkBox36_CheckedChanged(object sender, EventArgs e)
	{ }

	private void flowLayoutPanel30_Paint(object sender, PaintEventArgs e)
	{ }

	private void checkBox34_CheckedChanged(object sender, EventArgs e)
	{ }
}
