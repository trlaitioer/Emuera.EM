//This is used by ctrl-z shortcut to undo last input.
//It does this by loading last save, and repeating all inputs except last one.
//TONOTDO:
//* Maybe add ctrl-shift-z hotkey that will undo AND refresh RNG at the end.
//Wouldn't work, need to store new rng separately, too much work.

using System.Collections.Generic;

namespace MinorShift.Emuera.Runtime.Utils;

internal class CtrlZ
{
	public int mLastSave = -1;

	private int mLastSaveExpected = -1;

	//^ only exists because save can have a "confirm" dialogue.
	public readonly List<string> mInputs = new(0x40);

	public readonly long[] mRandomSeed = new long[MTRandom.N32 + 1];

	public bool mRewindInProgress = false;
	public bool mRepeatedUndoRequested = false;

	public void Add(string s)
	{
		if (!Config.Config.Ctrl_Z_Enabled)
		{
			return;
		}

		if (mRewindInProgress)
		{
			return;
		}

		mInputs.Add(s);
	}

	// Called on clicking save file.
	public void OnSavePrepare(int aLastSaveExpected)
	{
		if (!Config.Config.Ctrl_Z_Enabled)
		{
			return;
		}

		mLastSaveExpected = aLastSaveExpected;
	}

	// Called on confirming save overwrite
	public void OnSave()
	{
		if (!Config.Config.Ctrl_Z_Enabled)
		{
			return;
		}

		mLastSave = mLastSaveExpected;
		mInputs.Clear();
		GlobalStatic.VEvaluator.Rand.GetRand(mRandomSeed);
	}

	public long[]? PrepareLoad()
	{
		if (!Config.Config.Ctrl_Z_Enabled || mRewindInProgress)
		{
			return null;
		}

		long[] seed = new long[mRandomSeed.Length];
		GlobalStatic.VEvaluator.Rand.GetRand(seed);
		return seed;
	}

	public void CommitLoad(int saveFile, long[]? randomSeed)
	{
		if (randomSeed == null)
		{
			return;
		}

		mLastSave = saveFile;
		mInputs.Clear();
		randomSeed.CopyTo(mRandomSeed, 0);
	}
}
