using MinorShift.Emuera.GameData.Function;
using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Function;
using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera.Runtime.Script;

internal sealed class UserDefinedFunctionArgument
{
	public UserDefinedFunctionArgument(AExpression?[] srcArgs, VariableTerm[] destArgs)
	{
		Arguments = srcArgs;
		TransporterInt = new long[Arguments.Length];
		TransporterStr = new string[Arguments.Length];
		TransporterRef = new Array[Arguments.Length];
		isRef = new bool[Arguments.Length];
		for (int i = 0; i < Arguments.Length; i++)
		{
			isRef[i] = destArgs[i].Identifier.IsReference;
		}
	}

	public readonly AExpression?[] Arguments;
	public readonly long[] TransporterInt;
	public readonly string[] TransporterStr;
	public readonly Array[] TransporterRef;
	public readonly bool[] isRef;

	public void SetTransporter(ExpressionMediator exm)
	{
		for (int i = 0; i < Arguments.Length; i++)
		{
			if (Arguments[i] == null)
			{
				continue;
			}

			if (isRef[i])
			{
				VariableTerm vTerm = (VariableTerm)Arguments.Required(i);
				if (vTerm.Identifier.IsCharacterData)
				{
					long charaNo = vTerm.GetElementInt(0, exm);
					if (charaNo < 0 || charaNo >= GlobalStatic.VariableData.CharacterList.Count)
					{
						throw new CodeEE(string.Format(TrError.OoRCharaVarArg.Text, vTerm.Identifier.Name, "1", charaNo.ToString()));
					}

					TransporterRef[i] = (Array)vTerm.Identifier.GetArrayChara((int)charaNo);
				}
				else
				{
					TransporterRef[i] = (Array)vTerm.Identifier.GetArray();
				}
			}
			else if (Arguments.Required(i).IsInteger)
			{
				TransporterInt[i] = Arguments.Required(i).GetIntValue(exm);
			}
			else
			{
				TransporterStr[i] = Arguments.Required(i).GetStrValue(exm);
			}
		}
	}

	public UserDefinedFunctionArgument Restructure(ExpressionMediator exm)
	{
		for (int i = 0; i < Arguments.Length; i++)
		{
			if (Arguments[i] == null)
			{
				continue;
			}

			if (isRef[i])
			{
				Arguments.Required(i).Restructure(exm);
			}
			else
			{
				Arguments[i] = Arguments.Required(i).Restructure(exm);
			}
		}

		return this;
	}
}

/// <summary>
/// 現在呼び出し中の関数
/// イベント関数を除いて実行中に内部状態は変化しないので使いまわしても良い
/// </summary>
internal sealed class CalledFunction
{
	private CalledFunction(string label)
	{
		FunctionName = label;
	}

	public static CalledFunction? CallEventFunction(Process parent, string label, LogicalLine? retAddress)
	{
		CalledFunction called = new(label)
		{
			//List<FunctionLabelLine> newLabelList = new List<FunctionLabelLine>();
			Finished = false,
			eventLabelList = parent.LabelDictionary.GetEventLabels(label)
		};
		if (called.eventLabelList == null)
		{
			FunctionLabelLine? line = parent.LabelDictionary.GetNonEventLabel(label);
			// line repeats the lookup the guard performs, so it is non-null exactly inside this branch.
			if (parent.LabelDictionary.GetNonEventLabel(label) != null)
			{
				throw new CodeEE(string.Format(TrError.CalleventToNonEventFunc.Text, label, line!.Position!.Value.Filename,
					line.Position.Value.LineNo));
			}

			return null;
		}

		called.counter = -1;
		called.group = 0;
		called.ShiftNext();
		// ShiftNext cannot exhaust the four groups here: GetEventLabels returned non-null, so at least one of
		// them holds a label.
		called.TopLabel = called.CurrentLabel!;
		called.returnAddress = retAddress;
		called.IsEvent = true;
		return called;
	}

	public static CalledFunction? CallFunction(Process parent, string label, LogicalLine? retAddress)
	{
		CalledFunction called = new(label) { Finished = false };
		FunctionLabelLine? labelline = parent.LabelDictionary.GetNonEventLabel(label);
		if (labelline == null)
		{
			if (parent.LabelDictionary.GetEventLabels(label) != null)
			{
				throw new CodeEE(string.Format(TrError.CallToEventFunc.Text, label, Config.Config.GetConfigName(ConfigCode.CompatiCallEvent)));
			}

			return null;
		}
		else if (labelline.IsMethod)
		{
			throw new CodeEE(string.Format(TrError.CallToUserFunc.Text, labelline.LabelName, labelline.Position!.Value.Filename,
				labelline.Position.Value.LineNo.ToString()));
		}

		called.TopLabel = labelline;
		called.CurrentLabel = labelline;
		called.returnAddress = retAddress;
		called.IsEvent = false;
		return called;
	}

	public static CalledFunction CreateCalledFunctionMethod(FunctionLabelLine labelline, string label)
	{
		CalledFunction called = new(label) { TopLabel = labelline, CurrentLabel = labelline, returnAddress = null, IsEvent = false };
		return called;
	}


	private static FunctionMethod tostrMethod = null!;

	/// <summary>
	/// 1803beta005 予め引数の数を合わせて規定値を代入しておく
	/// 1806+v6.99 式中関数の引数に無効な#DIM変数を与えている場合に例外になるのを修正
	/// 1808beta009 REF型に対応
	/// </summary>
	public bool TryConvertArg(List<AExpression?> srcArgs, [NotNullWhen(false)] out string? errMes, [NotNullWhen(true)] out UserDefinedFunctionArgument? argument)
	{
		errMes = null;
		argument = null;
		if (TopLabel.IsError)
		{
			errMes = TopLabel.ErrMes;
			return false;
		}

		FunctionLabelLine func = TopLabel;
		AExpression?[] convertedArg = new AExpression?[func.Arg!.Length];
		if (convertedArg.Length < srcArgs.Count)
		{
			errMes = string.Format(TrError.TooManyFuncArgs.Text, func.LabelName);
			return false;
		}

		//bool isString = false;
		for (int i = 0; i < func.Arg.Length; i++)
		{
			AExpression? term = i < srcArgs.Count ? srcArgs[i] : null;
			VariableTerm destArg = func.Arg[i];
			//isString = destArg.IsString;
			if (destArg.Identifier.IsReference) //参照渡しの場合
			{
				if (term == null)
				{
					errMes = string.Format(TrError.CanNotOmitRefArg.Text, func.LabelName, (i + 1).ToString());
					return false;
				}

				if (term is not VariableTerm vTerm || vTerm.Identifier.Dimension == 0)
				{
					errMes = string.Format(TrError.RequireArrayBecauseRefArg.Text, func.LabelName, (i + 1).ToString());
					return false;
				}

				//TODO 1810alpha007 キャラ型を認めるかどうかはっきりしたい 今のところ認めない方向
				//型チェック
				if (!((ReferenceToken)destArg.Identifier).MatchType(vTerm.Identifier, false, out errMes))
				{
					errMes = string.Format(TrError.NumberOfArg.Text, func.LabelName, (i + 1).ToString(), errMes);
					return false;
				}
			}
			else if (term == null) //引数が省略されたとき
			{
				term = func.Def![i]; //デフォルト値を代入

				//1808beta001 デフォルト値がない場合はエラーにする
				//一応逃がす
				if (term == null && !Config.Config.CompatiFuncArgOptional)
				{
					errMes = string.Format(TrError.CanNotOmitArgWithMessage.Text, func.LabelName, (i + 1).ToString(),
						Config.Config.GetConfigName(ConfigCode.CompatiFuncArgOptional));
					return false;
				}
			}
			else if (term.GetOperandType() != destArg.GetOperandType())
			{
				if (term.IsString)
				{
					errMes = string.Format(TrError.CanNotConvertStrToInt.Text, func.LabelName, (i + 1).ToString());
					return false;
				}
				else
				{
					if (!Config.Config.CompatiFuncArgAutoConvert)
					{
						errMes = string.Format(TrError.CanNotConvertIntToStr.Text, func.LabelName, (i + 1).ToString(),
							Config.Config.GetConfigName(ConfigCode.CompatiFuncArgAutoConvert));
						return false;
					}

					tostrMethod ??= FunctionMethodCreator.GetMethodList()["TOSTR"];

					// The wrapped term is the integer side of the conversion, so slot 0 is filled and numeric.
					term = new FunctionMethodTerm(tostrMethod, FunctionMethod.ArgumentSlots.Trusted([term],
						[FunctionMethod.SlotRole.Required | FunctionMethod.SlotRole.Int]));
				}
			}

			convertedArg[i] = term;
		}

		argument = new UserDefinedFunctionArgument(convertedArg, func.Arg);
		return true;
	}

	/// <summary>
	/// <see cref="TryConvertArg"/> for callers that have nothing to do with the refusal reason: an argument
	/// list the label cannot take is refused, as the <see cref="CodeEE"/> those callers used to raise themselves.
	/// </summary>
	public UserDefinedFunctionArgument ConvertArg(List<AExpression?> srcArgs)
	{
		if (!TryConvertArg(srcArgs, out string? errMes, out UserDefinedFunctionArgument? argument))
		{
			throw new CodeEE(errMes);
		}

		return argument;
	}

	public GotoLabelLine? CallLabel(Process parent, string label)
	{
		return parent.LabelDictionary.GetLabelDollar(label, CurrentLabel!);
	}

	public void updateRetAddress(LogicalLine? line)
	{
		returnAddress = line;
	}

	public CalledFunction Clone()
	{
		CalledFunction called = new(FunctionName)
		{
			eventLabelList = eventLabelList,
			CurrentLabel = CurrentLabel,
			TopLabel = TopLabel,
			group = group,
			IsEvent = IsEvent,
			counter = counter,
			returnAddress = returnAddress
		};
		return called;
	}

	// Only ever set from LabelDictionary.GetEventLabels (CallEventFunction) and copied by Clone; CallEventFunction
	// returns without building an instance when that lookup misses, so ShiftNext only runs on a non-null list.
	private List<FunctionLabelLine>[]? eventLabelList;
	// Non-null for every entry of ProcessState.functionList: the three private factories all assign a label, and
	// the only null assignment - event iteration running out - happens in the same ProcessState.Return that
	// removes the entry from that list.
	public FunctionLabelLine? CurrentLabel { get; private set; }
	public FunctionLabelLine TopLabel { get; private set; } = null!;
	private int counter = -1;
	private int group;
	private LogicalLine? returnAddress;
	public readonly string FunctionName = "";
	public bool IsJump { get; set; }
	public bool Finished { get; private set; }
	public LogicalLine? ReturnAddress => returnAddress;
	public bool IsEvent { get; private set; }

	public bool HasSingleFlag
	{
		get
		{
			if (CurrentLabel == null)
			{
				return false;
			}

			return CurrentLabel.IsSingle;
		}
	}


	#region イベント関数専用

	public void ShiftNext()
	{
		while (true)
		{
			counter++;
			if (eventLabelList![group].Count > counter)
			{
				CurrentLabel = eventLabelList[group][counter];
				return;
			}

			group++;
			counter = -1;
			if (group >= 4)
			{
				CurrentLabel = null;
				return;
			}
		}
	}

	public void ShiftNextGroup()
	{
		counter = -1;
		group++;
		if (group >= 4)
		{
			CurrentLabel = null;
			return;
		}

		ShiftNext();
	}

	public void FinishEvent()
	{
		group = 4;
		counter = -1;
		CurrentLabel = null;
	}

	public bool IsOnly => CurrentLabel!.IsOnly;

	#endregion
}
