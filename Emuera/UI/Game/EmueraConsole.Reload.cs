using MinorShift.Emuera.Forms;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.Runtime.Config;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;
using TrSystemLine = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.SystemLine;

namespace MinorShift.Emuera.GameView;

internal sealed partial class EmueraConsole
{
	private enum ErbReloadState
	{
		Idle,
		Loading,
		AwaitingConfirmation,
		Failed
	}

	private ErbReloadState reloadState;
	private readonly ReloadOutput reloadOutput = new();
	private ReloadDialog? reloadDialog;
	private bool IsLoadingScripts => reloadState == ErbReloadState.Loading;
	internal bool IsSuspendedForReload => reloadState != ErbReloadState.Idle;

	public Task ReloadErb() => ReloadScripts(() => process.ReloadErb());

	public Task ReloadPartialErb(List<string> paths) => ReloadScripts(() => process.ReloadPartialErb(paths));

	public Task ReloadFolder(string directory) => ReloadScripts(() => process.ReloadFolder(directory));

	private async Task ReloadScripts(Func<Task<ErbReloadOutcome>> reload)
	{
		if (IsSuspendedForReload)
		{
			return;
		}
		if (state == ConsoleState.Error)
		{
			MessageBox.Show(TrError.CanNotUseWhenError.Text);
			return;
		}
		if (state == ConsoleState.Initializing)
		{
			MessageBox.Show(TrError.CanNotUseWhenInitialize.Text);
			return;
		}
		if (IsInProcess || state != ConsoleState.WaitInput)
		{
			return;
		}

		reloadState = ErbReloadState.Loading;
		inputSession.Suspend();
		genericTimer.Enabled = false;
		state = ConsoleState.Initializing;
		reloadOutput.Begin(TrSystemLine.ReloadingErb.Text);
		ErbReloadOutcome outcome;
		try
		{
			ShowReloadReport(TrSystemLine.ReloadingErb.Text, loading: true);
			outcome = await reload();
		}
		catch (Exception ex)
		{
			// Unknown failures cannot guarantee that the live labels are intact.
			reloadOutput.Write(ex.Message);
			FailReload();
			throw;
		}

		switch (outcome)
		{
			case ErbReloadOutcome.PreloadFailed:
				FinishReloadReport(TrSystemLine.ReloadPreloadFailed.Text);
				if (ResumeInput() == InputResumeResult.Expired)
				{
					endTimer();
				}
				break;
			case ErbReloadOutcome.Succeeded:
				// Acknowledgement belongs to the UI. Leave the interpreter and its call stack untouched.
				CheckClipboardForKeyWait();
				inputSession.AwaitConfirmation();
				state = ConsoleState.WaitInput;
				reloadState = ErbReloadState.AwaitingConfirmation;
				FinishReloadReport(TrSystemLine.ReloadCompleted.Text);
				break;
			default:
				FailReload();
				break;
		}
		RefreshStrings(true);
	}

	private void FinishReloadReport(string status)
	{
		reloadOutput.Finish(status, Config.MaxLog);
		ShowReloadReport(status, loading: false);
	}

	private void ShowReloadReport(string status, bool loading)
	{
		if (window.IsDisposed || window.Disposing)
		{
			return;
		}
		if (reloadDialog is null or { IsDisposed: true })
		{
			reloadDialog = new ReloadDialog(reloadOutput, TryOpenErrorFile) { Owner = window };
		}
		reloadDialog.UpdateReport(status, loading, reloadState == ErbReloadState.AwaitingConfirmation ? Confirm : null);
		if (window.Visible && !reloadDialog.Visible)
		{
			reloadDialog.Show();
		}

		void Confirm(bool skip)
		{
			if (reloadState == ErbReloadState.AwaitingConfirmation)
			{
				PressEnterKey(skip, "", true);
			}
		}
	}

	private InputResumeResult ResumeInput()
	{
		if (reloadState == ErbReloadState.AwaitingConfirmation)
		{
			reloadDialog?.Hide();
			window.TextBox.Focus();
		}
		InputResumeResult result = inputSession.Resume();
		state = ConsoleState.WaitInput;
		reloadState = ErbReloadState.Idle;
		genericTimer.Enabled = inputSession.TimerRunning;
		return result;
	}

	private void FailReload()
	{
		inputSession.Cancel();
		reloadState = ErbReloadState.Failed;
		ThrowTitleError(true);
		// Closing the report must not leave a frozen game that looks ready for input.
		string message = TrSystemLine.ReloadFailed.Text;
		SetWindowTitle(message);
		DebugPrint(message);
		DebugNewLine();
		FinishReloadReport(message);
	}
}
