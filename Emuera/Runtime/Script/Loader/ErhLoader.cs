using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Parser;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Sub;
using System;
using System.Collections.Generic;
using System.IO;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;
using TrSystemLine = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.SystemLine;

namespace MinorShift.Emuera.Runtime.Script.Loader;

internal sealed class ErhLoader(EmueraConsole? output, IdentifierDictionary idDic, Process parentProcess)
{
	private bool noError = true;
	private Queue<DimLineWC> dimlines = null!;

	/// <summary>
	///
	/// </summary>
	/// <param name="displayReport"></param>
	/// <returns></returns>
	public bool LoadHeaderFiles(string headerDir, bool displayReport)
	{
		List<KeyValuePair<string, string>> headerFiles = Config.Config.GetFiles(headerDir, "*.ERH");
		bool noLoadError = true;

		dimlines = new Queue<DimLineWC>();

		#region EE_ERD

		//ERD読み込み
		if (Config.Config.UseERD)
		{
			PrepareERDFileNames();
		}

		#endregion

		try
		{
			foreach ((string filename, string file) in headerFiles)
			{
				if (displayReport)
				{
					output?.PrintSystemLine(string.Format(TrSystemLine.LoadingFile.Text, filename));
				}

				noLoadError = loadHeaderFile(file, filename);
				if (!noLoadError)
				{
					break;
				}
			}

			//エラーが起きてる場合でも読み込めてる分だけはチェックする
			if (dimlines.Count > 0)
			{
				//&=でないと、ここで起きたエラーをキャッチできない
				noLoadError &= analyzeSharpDimLines();
			}

			dimlines.Clear();
		}
		finally
		{
			ParserMediator.FlushWarningList();

			#region EE_ERD

			erdFileNames = null!;

			#endregion
		}

		return noLoadError;
	}


	private bool loadHeaderFile(string filepath, string filename)
	{
		ScriptPosition? position = null;
		//EraStreamReader eReader = new EraStreamReader(false);
		//1815修正 _rename.csvの適用
		//eramakerEXの仕様的には.ERHに適用するのはおかしいけど、もうEmueraの仕様になっちゃってるのでしかたないか
		if (!Preload.TryGetFileLines(filepath, out string[]? lines))
		{
			throw new CodeEE(string.Format(TrError.FailedOpenFile.Text, filename));
		}

		using EraStreamReader eReader = new(parentProcess.RenameReplacements, idDic.ParseOptions);
		eReader.OpenLines(filename, lines);

		try
		{
			while (eReader.ReadEnabledLine() is { } st)
			{
				if (!noError)
				{
					return false;
				}

				position = new ScriptPosition(filename, eReader.LineNo);
				LexicalAnalyzer.SkipWhiteSpace(st);
				if (st.Current != '#')
				{
					throw new CodeEE(TrError.NotStartedSharpLineInHeader.Text, position);
				}

				st.ShiftNext();
				ReadOnlySpan<char> sharpID = LexicalAnalyzer.ReadSingleIdentifierROS(st);
				if (sharpID.IsEmpty)
				{
					ParserMediator.Warn(TrError.CanNotInterpretSharpLine.Text, position, 1);
					return false;
				}

				LexicalAnalyzer.SkipWhiteSpace(st);
				switch (sharpID)
				{
					case var _ when sharpID.Equals("DEFINE", idDic.ParseOptions.NameComparison):
						analyzeSharpDefine(st, position);
						break;
					case var _ when sharpID.Equals("FUNCTION", idDic.ParseOptions.NameComparison) ||
									sharpID.Equals("FUNCTIONS", idDic.ParseOptions.NameComparison):
						analyzeSharpFunction(st, position, sharpID is "FUNCTIONS");
						break;
					case var _ when sharpID.Equals("DIM", idDic.ParseOptions.NameComparison) ||
									sharpID.Equals("DIMS", idDic.ParseOptions.NameComparison):
					//1822 #DIMは保留しておいて後でまとめてやる
					{
						WordCollection wc = LexicalAnalyzer.Analyse(st, LexEndWith.EoL, LexAnalyzeFlag.AllowAssignment);
						dimlines.Enqueue(new DimLineWC(wc, sharpID is "DIMS", false, position));
						//analyzeSharpDim(st, position, sharpID == "DIMS");
						break;
					}
					default:
						throw new CodeEE(string.Format(TrError.UnknownPreprocessorInSharpLine.Text, sharpID.ToString()), position);
				}
			}
		}
		catch (CodeEE e)
		{
			if (e.Position != null)
			{
				position = e.Position;
			}

			ParserMediator.Warn(e.Message, position, 2);
			return false;
		}
		finally
		{
			eReader.Close();
		}

		return true;
	}

	//#define FOO (～～)     id to wc
	//#define BAR($1) (～～)     idwithargs to wc(replaced)
	//#diseble FOOBAR
	//#dim piyo, i
	//#dims puyo, j
	//static List<string> keywordsList = new List<string>();

	private void analyzeSharpDefine(CharStream st, ScriptPosition? position)
	{
		//LexicalAnalyzer.SkipWhiteSpace(st);呼び出し前に行う。
		string srcID = LexicalAnalyzer.ReadSingleIdentifier(st);
		if (srcID == null)
		{
			throw new CodeEE(TrError.MissingReplacementSource.Text, position);
		}

		//ここで名称重複判定しないと、大変なことになる
		string errMes = "";
		int errLevel = -1;
		idDic.CheckUserMacroName(ref errMes, ref errLevel, srcID);
		if (errLevel >= 0)
		{
			ParserMediator.Warn(errMes, position, errLevel);
			if (errLevel >= 2)
			{
				noError = false;
				return;
			}
		}

		bool hasArg = st.Current == '('; //引数を指定する場合には直後に(が続いていなければならない。ホワイトスペースも禁止。

		//1808a3 代入演算子許可（関数宣言用）
		WordCollection wc = LexicalAnalyzer.Analyse(st, LexEndWith.EoL, LexAnalyzeFlag.AllowAssignment);
		if (wc.EOL)
		{
			//throw new CodeEE("置換先の式がありません", position);
			//1808a3 空マクロの許可
			DefineMacro nullmac = new(srcID, new WordCollection(wc.ParseOptions), 0);
			idDic.AddMacro(nullmac);
			return;
		}

		List<string> argID = [];
		if (hasArg) //関数型マクロの引数解析
		{
			wc.ShiftNext(); //'('を読み飛ばす
			if (wc.Current.Type == ')')
			{
				throw new CodeEE(TrError.FuncMacroArgIs0.Text, position);
			}

			while (!wc.EOL)
			{
				if (wc.Current is not IdentifierWord word)
				{
					throw new CodeEE(TrError.WrongFormatReplacementSource.Text, position);
				}

				word.SetIsMacro();
				string id = word.Code;
				if (argID.Contains(id))
				{
					throw new CodeEE(TrError.DuplicateCharacterReplcaementSource.Text, position);
				}

				argID.Add(id);
				wc.ShiftNext();
				if (wc.Current.Type == ',')
				{
					wc.ShiftNext();
					continue;
				}

				if (wc.Current.Type == ')')
				{
					break;
				}

				throw new CodeEE(TrError.WrongFormatReplacementSource.Text, position);
			}

			if (wc.EOL)
			{
				throw new CodeEE(TrError.NotCloseBrackets.Text, position);
			}

			wc.ShiftNext();
		}

		if (wc.EOL)
		{
			throw new CodeEE(TrError.MissingSubstitution.Text, position);
		}

		WordCollection destWc = new(wc.ParseOptions);
		while (!wc.EOL)
		{
			destWc.Add(wc.Current);
			wc.ShiftNext();
		}

		if (hasArg) //関数型マクロの引数セット
		{
			while (!destWc.EOL)
			{
				if (destWc.Current is not IdentifierWord word)
				{
					destWc.ShiftNext();
					continue;
				}

				for (int i = 0; i < argID.Count; i++)
				{
					if (string.Equals(word.Code, argID[i], idDic.ParseOptions.NameComparison))
					{
						destWc.Remove();
						destWc.Insert(new MacroWord(i));
						break;
					}
				}

				destWc.ShiftNext();
			}

			destWc.PointerReset();
		}

		if (hasArg) //1808a3 関数型マクロの封印
		{
			throw new CodeEE(TrError.CanNotDeclaredFuncMacro.Text, position);
		}

		DefineMacro mac = new(srcID, destWc, argID.Count);
		idDic.AddMacro(mac);
	}

	//private void analyzeSharpDim(StringStream st, ScriptPosition? position, bool dims)
	//{
	//	//WordCollection wc = LexicalAnalyzer.Analyse(st, LexEndWith.EoL, LexAnalyzeFlag.AllowAssignment);
	//	//UserDefinedVariableData data = UserDefinedVariableData.Create(wc, dims, false, position);
	//	//if (data.Reference)
	//	//	throw new NotImplCodeEE();
	//	//VariableToken var = null;
	//	//if (data.CharaData)
	//	//	var = parentProcess.VEvaluator.VariableData.CreateUserDefCharaVariable(data);
	//	//else
	//	//	var = parentProcess.VEvaluator.VariableData.CreateUserDefVariable(data);
	//	//idDic.AddUseDefinedVariable(var);
	//}

	//1822 #DIMだけまとめておいて後で処理
	private bool analyzeSharpDimLines()
	{
		bool noAnalyzeError = true;
		bool tryAgain = true;
		while (dimlines.Count > 0)
		{
			int count = dimlines.Count;
			for (int i = 0; i < count; i++)
			{
				DimLineWC dimline = dimlines.Dequeue();
				try
				{
					UserDefinedVariableData data = UserDefinedVariableData.Create(dimline);
					if (data.Reference)
					{
						throw new NotImplCodeEE();
					}

					VariableToken? var = null;
					if (data.CharaData)
					{
						var = parentProcess.VEvaluator.VariableData.CreateUserDefCharaVariable(data, dimline);
					}
					else
					{
						var = parentProcess.VEvaluator.VariableData.CreateUserDefVariable(data, dimline);
					}

					idDic.AddUseDefinedVariable(var);

					#region EE_ERD

					if (Config.Config.UseERD)
					{
						switch (data.Dimension)
						{
							case 1:
							{
								string key = data.Name.ToUpper();
								if (erdFileNames.TryGetValue(key, out List<string>? info))
								{
									GlobalStatic.ConstantData.UserDefineLoadData(info, data.Name, data.Lengths[0], Config.Config.DisplayReport,
										dimline.SC);
								}

								System.Windows.Forms.Application.DoEvents();
								break;
							}
							case 2 or 3:
							{
								for (int dim = 1; dim <= data.Dimension; dim++)
								{
									string key = data.Name.ToUpper() + "@" + dim;
									if (erdFileNames.TryGetValue(key, out List<string>? info))
									{
										GlobalStatic.ConstantData.UserDefineLoadData(info, data.Name + "@" + dim, data.Lengths[dim - 1],
											Config.Config.DisplayReport, dimline.SC);
									}

									System.Windows.Forms.Application.DoEvents();
								}

								break;
							}
						}
					}

					#endregion
				}
				catch (IdentifierNotFoundCodeEE e)
				{
					//繰り返すことで解決する見込みがあるならキューの最後に追加
					if (tryAgain)
					{
						dimline.WC.PointerReset();
						dimlines.Enqueue(dimline);
					}
					else
					{
						ParserMediator.Warn(e.Message, dimline.SC, 2);
						noAnalyzeError = false;
					}
				}
				catch (CodeEE e)
				{
					ParserMediator.Warn(e.Message, dimline.SC, 2);
					noAnalyzeError = false;
				}
			}

			if (dimlines.Count == count)
			{
				tryAgain = false;
			}
		}

		return noAnalyzeError;
	}

	#region EE_ERD

	private Dictionary<string, List<string>> erdFileNames = null!;

	private void PrepareERDFileNames()
	{
		erdFileNames ??= [];

		foreach (string path in Directory.GetFiles(Program.ErbRoot.FullName, "*.erd", SearchOption.AllDirectories))
		{
			string key = Path.GetFileNameWithoutExtension(path).ToUpper();
			if (!erdFileNames.TryGetValue(key, out List<string>? value))
			{
				erdFileNames[key] = [path];
			}
			else
			{
				value.Add(path);
			}
		}

		foreach (string path in Directory.GetFiles(Program.CsvRoot.FullName, "*.csv", SearchOption.TopDirectoryOnly))
		{
			string key = Path.GetFileNameWithoutExtension(path).ToUpper();
			if (!erdFileNames.TryGetValue(key, out List<string>? value))
			{
				erdFileNames[key] = [path];
			}
			else
			{
				value.Add(path);
			}
		}
	}

	#endregion

	private static void analyzeSharpFunction(CharStream st, ScriptPosition? position, bool funcs)
	{
		throw new NotImplCodeEE();
		//WordCollection wc = LexicalAnalyzer.Analyse(st, LexEndWith.EoL, LexAnalyzeFlag.AllowAssignment);
		//UserDefinedFunctionData data = UserDefinedFunctionData.Create(wc, funcs, position);
		//idDic.AddRefMethod(UserDefinedRefMethod.Create(data));
	}
}
