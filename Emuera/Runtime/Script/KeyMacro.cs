using ConfigStore = MinorShift.Emuera.Runtime.Config.ConfigStore;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using MinorShift.Emuera.Sub;
using System;
using TrKeyMacro = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.KeyMacro;

namespace MinorShift.Emuera.Runtime.Script;

internal static class KeyMacro
{
	#region eee_カレントディレクトリー

	// Resolved on every read: the game directory is only known once SetDirPaths has run.
	internal static GamePath MacroPath => Program.GameRoot.CombineName("macro.txt");

	#endregion

	public const string gID = "グループ";
	public const int MaxGroup = 10;
	public const int MaxFkey = 12;
	public const int MaxMacro = MaxFkey * MaxGroup;

	/// <summary>
	/// マクロの内容
	/// </summary>
	private static readonly string[] macro = new string[MaxMacro];

	/// <summary>
	/// マクロキー
	/// </summary>
	private static readonly string[] macroName = new string[MaxMacro];

	private static readonly string?[] groupName = new string?[MaxGroup];
	private static bool isMacroChanged;

	static KeyMacro()
	{
		for (int g = 0; g < MaxGroup; g++)
		{
			for (int f = 0; f < MaxFkey; f++)
			{
				int i = f + (g * MaxFkey);
				macro[i] = "";
				if (g == 0)
				{
					macroName[i] = string.Format(TrKeyMacro.MacroKeyF.Text, (f + 1).ToString());
				}
				else
				{
					macroName[i] = string.Format(TrKeyMacro.GMacroKeyF.Text, g.ToString(), (f + 1).ToString());
				}
			}
		}
	}

	public static bool SaveMacro()
	{
		if (!isMacroChanged)
		{
			return true;
		}

		return ConfigStore.SaveMacro(MacroPath.FullName, writer =>
		{
			for (int g = 0; g < MaxGroup; g++)
			{
				if (groupName[g] is string customName)
				{
					writer.WriteLine(gID + g + ":" + customName);
				}
			}

			for (int i = 0; i < MaxMacro; i++)
			{
				writer.WriteLine(macroName[i] + macro[i]);
			}
		});
	}

	public static void LoadMacroFile(string filename)
	{
		using EraStreamReader eReader = new();
		if (!eReader.Open(filename))
		{
			return;
		}

		try
		{
			while (eReader.ReadLine() is { } line)
			{
				if (line.Length == 0 || line[0] == ';')
				{
					continue;
				}

				if (line.StartsWith(gID))
				{
					if (line.Length < gID.Length + 4)
					{
						continue;
					}

					int num = line[gID.Length] - '0';
					if (num is < 0 or > 9)
					{
						continue;
					}

					if (line[gID.Length + 1] != ':')
					{
						continue;
					}

					groupName[num] = line[(gID.Length + 2)..];
				}

				for (int i = 0; i < MaxMacro; i++)
				{
					if (line.StartsWith(macroName[i]))
					{
						macro[i] = line[macroName[i].Length..];
						break;
					}
				}
			}
		}
		catch
		{ }
		finally
		{
			eReader.Dispose();
		}
	}

	public static bool TrySetMacro(int FkeyNum, int groupNum, string macroStr) =>
		ConfigStore.TryEditMacro(() =>
		{
			macro[FkeyNum + (groupNum * MaxFkey)] = macroStr;
			isMacroChanged = true;
		});

	public static string GetMacro(int FkeyNum, int groupNum)
	{
		return macro[FkeyNum + (groupNum * MaxFkey)];
	}

	public static string GetGroupName(int groupNum)
	{
		return groupName[groupNum] ?? string.Format(TrKeyMacro.SetMacroGroup.Text, groupNum);
	}
}
