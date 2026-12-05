using MinorShift.Emuera.GameData.Function;
using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.GameProc.Function;
using MinorShift.Emuera.Runtime.Config;
using MinorShift.Emuera.Runtime.Config.JSON;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Function;
using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera;

//1756 新設。
//また、使用されている名前を記憶し衝突を検出する。
internal partial class IdentifierDictionary
{
	private static readonly System.Buffers.SearchValues<char> badSymbolAsIdentifier = System.Buffers.SearchValues.Create(
	[
		'+', '-', '*', '/', '%', '=', '!', '<', '>', '|', '&', '^', '~',
		' ', ' ', '\t',
		'\"', '(', ')', '{', '}', '[', ']', ',', '.', ':',
		'\\', '@', '$', '#', '?', ';', '\''
		//'_'はOK
	]);

	#region EM_私家版_辞書獲得

	public string[] VarKeys => [.. varTokenDic.Keys];
	public string[] MacroKeys => [.. macroDic.Values.Select(v => v.Keyword)];

	#endregion

	private enum DefinedNameType
	{
		None = 0,
		Reserved,
		SystemVariable,
		SystemMethod,
		SystemInstrument,

		//UserIdentifier,
		UserGlobalVariable,
		UserMacro,
		UserRefMethod,
		NameSpace
	}

	private static readonly Regex regexCom = preCompiledComRegex();
	private static readonly Regex regexComAble = preCompiledComAbleRegex();
	private static readonly Regex regexAblup = preCompiledAblupRegex();

	#region static

	public static bool IsEventLabelName(string labelName)
	{
		return labelName switch
		{
			"EVENTFIRST" or "EVENTTRAIN" or "EVENTSHOP" or "EVENTBUY" or "EVENTCOM" or "EVENTTURNEND" or "EVENTCOMEND" or "EVENTEND" or "EVENTLOAD" => true,
			_ => false
		};
	}

	public static bool IsSystemLabelName(string labelName)
	{
		switch (labelName)
		{
			case "EVENTFIRST":
			case "EVENTTRAIN":
			case "EVENTSHOP":
			case "EVENTBUY":
			case "EVENTCOM":
			case "EVENTTURNEND":
			case "EVENTCOMEND":
			case "EVENTEND":
			case "SHOW_STATUS":
			case "SHOW_USERCOM":
			case "USERCOM":
			case "SOURCE_CHECK":
			case "CALLTRAINEND":
			case "SHOW_JUEL":
			case "SHOW_ABLUP_SELECT":
			case "USERABLUP":
			case "SHOW_SHOP":
			case "SAVEINFO":
			case "USERSHOP":

			case "EVENTLOAD":
			case "TITLE_LOADGAME":
			case "SYSTEM_AUTOSAVE":
			case "SYSTEM_TITLE":
			case "SYSTEM_LOADEND":
				return true;
		}

		return regexCom.IsMatch(labelName) || regexComAble.IsMatch(labelName) || regexAblup.IsMatch(labelName);
	}

	#endregion


	private readonly Dictionary<string, DefinedNameType> nameDic;

	private readonly List<string> privateDimList = [];
	//Dictionary<string, VariableToken> userDefinedVarDic = new Dictionary<string, VariableToken>();

	private VariableData varData;
	private readonly Dictionary<string, VariableToken> varTokenDic;
	private readonly Dictionary<string, VariableLocal> localvarTokenDic;
	private readonly Dictionary<string, FunctionIdentifier> instructionDic;
	private readonly Dictionary<string, FunctionMethod> methodDic;
	private readonly Dictionary<string, UserDefinedRefMethod> refmethodDic;
	public List<UserDefinedCharaVariableToken> CharaDimList = [];
	public ScriptParseOptions ParseOptions { get; }

	#region initialize

	public IdentifierDictionary(VariableData varData)
	{
		this.varData = varData;
		ParseOptions = varData.ParseOptions;
		nameDic = new(ParseOptions.NameComparer);
		macroDic = new(ParseOptions.NameComparer);
		//予約語を登録。式中に登場すると構文解析が崩壊する名前群。
		//ただしeramaker用スクリプトなら特に気にすることはない。式中に出てこない単語も同様。
		nameDic.Add("IS", DefinedNameType.Reserved);
		nameDic.Add("TO", DefinedNameType.Reserved);
		nameDic.Add("INT", DefinedNameType.Reserved);
		nameDic.Add("STR", DefinedNameType.Reserved);
		nameDic.Add("REFFUNC", DefinedNameType.Reserved);
		nameDic.Add("STATIC", DefinedNameType.Reserved);
		nameDic.Add("DYNAMIC", DefinedNameType.Reserved);
		nameDic.Add("GLOBAL", DefinedNameType.Reserved);
		nameDic.Add("PRIVATE", DefinedNameType.Reserved);
		nameDic.Add("SAVEDATA", DefinedNameType.Reserved);
		nameDic.Add("CHARADATA", DefinedNameType.Reserved); //CHARDATAから変更
		nameDic.Add("REF", DefinedNameType.Reserved);
		nameDic.Add("__DEBUG__", DefinedNameType.Reserved);
		nameDic.Add("__SKIP__", DefinedNameType.Reserved);
		nameDic.Add("_", DefinedNameType.Reserved);
		try
		{
			instructionDic = FunctionIdentifier.GetInstructionNameDic(ParseOptions.IgnoreCase);
		}
		catch
		{
			throw new CodeEE(TrError.DoNotInstallWMP.Text);
		}


		varTokenDic = varData.GetVarTokenDicClone();
		localvarTokenDic = varData.GetLocalvarTokenDic();
		methodDic = FunctionMethodCreator.GetMethodList(ParseOptions.IgnoreCase);
		refmethodDic = new(ParseOptions.NameComparer);

		foreach (KeyValuePair<string, FunctionMethod> pair in methodDic)
		{
			nameDic.Add(pair.Key, DefinedNameType.SystemMethod);
		}

		foreach (KeyValuePair<string, VariableToken> pair in varTokenDic)
		{
			//RANDが衝突している
			//1808a3 GLOBAL、PRIVATEも
			//1808beta009 REFも
			nameDic.TryAdd(pair.Key, DefinedNameType.SystemVariable);
		}

		foreach (KeyValuePair<string, VariableLocal> pair in localvarTokenDic)
		{
			nameDic.Add(pair.Key, DefinedNameType.SystemVariable);
		}

		foreach (KeyValuePair<string, FunctionIdentifier> pair in instructionDic)
		{
			//Methodと被る
			//1808a3 SAVEDATAも
			nameDic.TryAdd(pair.Key, DefinedNameType.SystemInstrument);
		}
	}

	//public void SetSystemInstrumentName(List<string> names)
	//{
	//}

	public void CheckUserLabelName(out string errMes, ref int warnLevel, bool isFunction, string labelName)
	{
		errMes = "";
		if (labelName.Length == 0)
		{
			errMes = TrError.LabelNameMissing.Text;
			warnLevel = 2;
			return;
		}

		//1.721 記号をサポートしない方向に変更
		if (labelName.AsSpan().ContainsAny(badSymbolAsIdentifier))
		{
			errMes = string.Format(TrError.LabelContainsOtherThanUnderline.Text, labelName);
			warnLevel = 1;
			return;
		}

		if (char.IsDigit(labelName[0]) && labelName[0].ToString().Length == LangManager.GetStrlenLang(labelName[0].ToString()))
		{
			errMes = string.Format(TrError.LabelStartedHalfDigit.Text, labelName);
			warnLevel = 0;
			return;
		}

		if (!isFunction || !Config.WarnFunctionOverloading)
		{
			return;
		}

		if (!nameDic.TryGetValue(labelName, out DefinedNameType value))
		{
			return;
		}

		switch (value)
		{
			case DefinedNameType.Reserved:
				if (Config.AllowFunctionOverloading)
				{
					errMes = string.Format(TrError.LabelConflictReservedWord1.Text, labelName);
					warnLevel = 1;
				}
				else
				{
					errMes = string.Format(TrError.LabelConflictReservedWord2.Text, labelName);
					warnLevel = 2;
				}

				break;
			case DefinedNameType.SystemMethod:
				if (Config.AllowFunctionOverloading)
				{
					errMes = string.Format(TrError.LabelOverwriteInternalExpression.Text, labelName);
					warnLevel = 1;
				}
				else
				{
					errMes = string.Format(TrError.LabelNameAlreadyUsedInternalExpression.Text, labelName);
					warnLevel = 2;
				}

				break;
			case DefinedNameType.SystemVariable:
				errMes = string.Format(TrError.LabelNameAlreadyUsedInternalVariable.Text, labelName);
				warnLevel = 1;
				break;
			case DefinedNameType.SystemInstrument:
				errMes = string.Format(TrError.LabelNameAlreadyUsedInternalInstruction.Text, labelName);
				warnLevel = 1;
				break;
			case DefinedNameType.UserMacro:
				//字句解析がうまくいっていれば本来あり得ないはず
				errMes = string.Format(TrError.LabelNameAlreadyUsedMacro.Text, labelName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserRefMethod:
				errMes = string.Format(TrError.LabelNameAlreadyUsedRefFunction.Text, labelName);
				warnLevel = 2;
				break;
		}
	}

	public void CheckUserVarName(ref string errMes, ref int warnLevel, string varName)
	{
		//if (varName.Length == 0)
		//{
		//    errMes = "変数名がありません";
		//    warnLevel = 2;
		//    return;
		//}
		//1.721 記号をサポートしない方向に変更
		if (varName.AsSpan().IndexOfAny(badSymbolAsIdentifier) != -1)
		{
			errMes = string.Format(TrError.VarContainsOtherThanUnderline.Text, varName);
			warnLevel = 2;
			return;
		}
		//if (char.IsDigit(varName[0]))
		//{
		//    errMes = "変数名" + varName + "が半角数字から始まっています";
		//    warnLevel = 2;
		//    return;
		//}

		if (!nameDic.TryGetValue(varName, out DefinedNameType value))
		{
			return;
		}

		switch (value)
		{
			case DefinedNameType.Reserved:
				errMes = string.Format(TrError.VarConflictReservedWord.Text, varName);
				warnLevel = 2;
				break;
			case DefinedNameType.SystemInstrument:
			case DefinedNameType.SystemMethod:
				//代入文が使えなくなるために命令名との衝突は致命的。
				errMes = string.Format(TrError.VarNameAlreadyUsedInternalInstruction.Text, varName);
				warnLevel = 2;
				break;
			case DefinedNameType.SystemVariable:
				errMes = string.Format(TrError.VarNameAlreadyUsedInternalVariable.Text, varName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserMacro:
				errMes = string.Format(TrError.VarNameAlreadyUsedMacro.Text, varName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserGlobalVariable:
				errMes = string.Format(TrError.VarNameAlreadyUsedGlobalVariable.Text, varName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserRefMethod:
				errMes = string.Format(TrError.VarNameAlreadyUsedRefFunction.Text, varName);
				warnLevel = 2;
				break;
		}
	}

	public void CheckUserMacroName(ref string errMes, ref int warnLevel, string macroName)
	{
		if (macroName.AsSpan().IndexOfAny(badSymbolAsIdentifier) != -1)
		{
			errMes = string.Format(TrError.MacroContainsOtherThanUnderline.Text, macroName);
			warnLevel = 2;
			return;
		}

		if (!nameDic.TryGetValue(macroName, out DefinedNameType value))
		{
			return;
		}

		switch (value)
		{
			case DefinedNameType.Reserved:
				errMes = string.Format(TrError.MacroConflictReservedWord.Text, macroName);
				warnLevel = 2;
				break;
			case DefinedNameType.SystemInstrument:
			case DefinedNameType.SystemMethod:
				//命令名を上書きした時が面倒なのでとりあえず許可しない
				errMes = string.Format(TrError.MacroNameAlreadyUsedInternalInstruction.Text, macroName);
				warnLevel = 2;
				break;
			case DefinedNameType.SystemVariable:
				//別に上書きしてもいいがとりあえず許可しないでおく。いずれ解放するかもしれない
				errMes = string.Format(TrError.MacroNameAlreadyUsedInternalVariable.Text, macroName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserMacro:
				errMes = string.Format(TrError.MacroNameAlreadyUsedMacro.Text, macroName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserGlobalVariable:
				errMes = string.Format(TrError.MacroNameAlreadyUsedGlobalVariable.Text, macroName);
				warnLevel = 2;
				break;
			case DefinedNameType.UserRefMethod:
				errMes = string.Format(TrError.MacroNameAlreadyUsedRefFunction.Text, macroName);
				warnLevel = 2;
				break;
		}
	}

	public void CheckUserPrivateVarName(ref string errMes, ref int warnLevel, string varName)
	{
		if (varName.Length == 0)
		{
			errMes = TrError.LabelNameMissing.Text;
			warnLevel = 2;
			return;
		}

		//1.721 記号をサポートしない方向に変更
		if (varName.AsSpan().IndexOfAny(badSymbolAsIdentifier) != -1)
		{
			errMes = string.Format(TrError.VarContainsOtherThanUnderline.Text, varName);
			warnLevel = 2;
			return;
		}

		if (char.IsDigit(varName[0]))
		{
			errMes = string.Format(TrError.VarStartedHalfDigit.Text, varName);
			warnLevel = 2;
			return;
		}

		if (nameDic.TryGetValue(varName, out DefinedNameType value))
		{
			switch (value)
			{
				case DefinedNameType.Reserved:
					errMes = string.Format(TrError.VarConflictReservedWord.Text, varName);
					warnLevel = 2;
					return;
				case DefinedNameType.SystemInstrument:
				case DefinedNameType.SystemMethod:
					//代入文が使えなくなるために命令名との衝突は致命的。
					errMes = string.Format(TrError.VarNameAlreadyUsedInternalInstruction.Text, varName);
					warnLevel = 2;
					return;
				case DefinedNameType.SystemVariable:
					//システム変数の上書きは不可
					errMes = string.Format(TrError.VarNameAlreadyUsedInternalVariable.Text, varName);
					warnLevel = 2;
					break;
				case DefinedNameType.UserMacro:
					//字句解析がうまくいっていれば本来あり得ないはず
					errMes = string.Format(TrError.VarNameAlreadyUsedMacro.Text, varName);
					warnLevel = 2;
					break;
				case DefinedNameType.UserGlobalVariable:
					//広域変数の上書きは禁止しておく
					errMes = string.Format(TrError.VarNameAlreadyUsedGlobalVariable.Text, varName);
					warnLevel = 2;
					break;
				case DefinedNameType.UserRefMethod:
					errMes = string.Format(TrError.VarNameAlreadyUsedRefFunction.Text, varName);
					warnLevel = 2;
					break;
			}
		}

		privateDimList.Add(varName);
	}

	#endregion

	#region header.erb

	//1807 ErbLoaderに移動
	private readonly Dictionary<string, DefineMacro> macroDic;

	internal void AddUseDefinedVariable(VariableToken var)
	{
		varTokenDic.Add(var.Name, var);
		nameDic.Add(var.Name, DefinedNameType.UserGlobalVariable);
	}

	internal void AddMacro(DefineMacro mac)
	{
		nameDic.Add(mac.Keyword, DefinedNameType.UserMacro);
		macroDic.Add(mac.Keyword, mac);
	}

	internal void AddRefMethod(UserDefinedRefMethod refm)
	{
		refmethodDic.Add(refm.Name, refm);
		nameDic.Add(refm.Name, DefinedNameType.UserRefMethod);
	}

	#endregion

	#region get

	public bool UseMacro()
	{
		return macroDic.Count > 0;
	}

	public DefineMacro? GetMacro(string key)
	{
		return macroDic.GetValueOrDefault(key);
	}

	public VariableToken? GetVariableToken(string key, string? subKey, bool allowPrivate)
	{
		VariableToken? ret;
		//if (Config.Config.IgnoreCase)
		//	key = key.ToUpper();
		if (allowPrivate)
		{
			LogicalLine? line = GlobalStatic.Process.GetScaningLine();
			if (line is { ParentLabelLine: not null })
			{
				ret = line.ParentLabelLine.GetPrivateVariable(key);
				if (ret != null)
				{
					return subKey != null ? throw new CodeEE(string.Format(TrError.UsedAtForPrivVar.Text, key)) : ret;
				}
			}
		}

		if (localvarTokenDic.TryGetValue(key, out VariableLocal? value))
		{
			if (value.IsForbid)
			{
				throw new CodeEE(string.Format(TrError.UsedProhibitedVar.Text, key));
			}

			LogicalLine? line = GlobalStatic.Process.GetScaningLine();
			// The parent label is the key a local variable is stored under, and its sizes come from that
			// label: without one there is nothing to create a token for. Absent for a debug command or a
			// plugin line run outside a running function (scaningLine itself may be null), and while the
			// first @function of a file is parsed - ErbLoader only hands each line its parent label once
			// it has seen one.
			FunctionLabelLine? parentLabel = line?.ParentLabelLine;
			if (parentLabel == null)
			{
				throw new CodeEE(string.Format(TrError.CannotGetKeyNotExistRunningFunction.Text, key));
			}

			if (string.IsNullOrEmpty(subKey))
			{
				subKey = parentLabel.LabelName;
			}
			else
			{
				// parentLabel is derived from line, so line is non-null here
				ParserMediator.Warn(TrError.CannotRecommendCallLocalVar.Text, line!, 1, false, false);
			}

			LocalVariableToken retLocal = value.GetNewVariableTokenIfAbsent(subKey, parentLabel);
			return retLocal;
		}

		if (!varTokenDic.TryGetValue(key, out ret))
		{
			return subKey != null ? throw new CodeEE(TrError.InvalidAt.Text) : null;
		}

		//一文字変数の禁止オプションを考えた名残
		//if (Config.ForbidOneCodeVariable && ret.CanForbid)
		//    throw new CodeEE("設定によりシステム一文字数値変数の使用が禁止されています(呼び出された変数：" + ret.Name +")");
		if (!ret.IsForbid)
		{
			return subKey != null ? throw new CodeEE(string.Format(TrError.UsedAtForGlobalVar.Text, key)) : ret;
		}

		if (!ret.CanForbid)
		{
			throw new ExeEE(string.Format(TrError.InvalidProhibitedVar.Text, ret.Name));
		}

		throw new CodeEE(string.Format(TrError.UsedProhibitedVar.Text, ret.Name));
	}

	public FunctionIdentifier? GetFunctionIdentifier(string str)
	{
		string key = str;
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}

		if (ParseOptions.IgnoreCase)
		{
			key = key.ToUpper();
		}

		return instructionDic.GetValueOrDefault(key);
	}

	public List<string> GetOverloadedList(LabelDictionary labelDic)
	{
		return [.. methodDic.Where(pair => labelDic.GetNonEventLabel(pair.Key) is { IsMethod: true }).Select(pair => pair.Key)];
	}

	public UserDefinedRefMethod? GetRefMethod(string codeStr)
	{
		return refmethodDic.GetValueOrDefault(codeStr);
	}

	public AExpression? GetFunctionMethod(LabelDictionary? labelDic, string codeStr, List<AExpression?>? arguments, bool userDefinedOnly)
	{
		//if (Config.Config.IgnoreCase)
		//	codeStr = codeStr.ToUpper();
		if (arguments == null) //引数なし、名前のみの探索
		{
			return refmethodDic.TryGetValue(codeStr, out UserDefinedRefMethod? value) ? new UserDefinedRefMethodNoArgTerm(value) : null;
		}

		if (labelDic is { Initialized: true })
		{
			if (refmethodDic.TryGetValue(codeStr, out UserDefinedRefMethod? value))
			{
				return new UserDefinedRefMethodTerm(value, arguments);
			}

			FunctionLabelLine? func = labelDic.GetNonEventLabel(codeStr);
			if (func != null)
			{
				if (userDefinedOnly && !func.IsMethod)
				{
					throw new CodeEE(string.Format(TrError.CallfNonMethodFunc.Text, func.LabelName));
				}

				if (func.IsMethod)
				{
					return UserDefinedMethodTerm.Create(func, arguments);
				}

				//1.721 #FUNCTIONが定義されていない関数は組み込み関数を上書きしない方向に。 PANCTION.ERBのRANDとか。
				if (!methodDic.ContainsKey(codeStr))
				{
					// FunctionLabelLine is built by LogicalLineParser.ParseLabelLine with a position
					throw new CodeEE(string.Format(TrError.UsedNonMethodFunc.Text, func.Position!.Value.Filename, func.Position!.Value.LineNo));
				}
			}
		}

		if (userDefinedOnly)
		{
			return null;
		}

		if (!methodDic.TryGetValue(codeStr, out FunctionMethod? method))
		{
			return null;
		}

		// One checker pass yields both the message and the slot view: the rule-table family gets the roles of the
		// block that matched, while a class without a rule table (`MesSkipMethod`) claims nothing.
		string? errmes = method.CheckAndResolveSlots(codeStr, arguments, out FunctionMethod.ArgumentSlots slots);
		if (errmes != null)
		{
			throw new CodeEE(errmes);
		}

		return new FunctionMethodTerm(method, slots);
	}

	//1756 作成中途
	//名前リストを元に何がやりたかったのかを推定してCodeEEを投げる
	//1822 DIMリストの解決中にIdentifierNotFoundCodeEEが飛んだ場合にはやり直しの可能性がある
	public void ThrowException(string idStr, bool isFunc)
	{
		//if (Config.Config.IgnoreCase || Config.Config.IgnoreCase) //片方だけなのは互換性用オプションなのでレアケースのはず。対応しない。
		//	idStr = idStr.ToUpper();
		if (!isFunc && privateDimList.Contains(idStr))
		{
			throw new IdentifierNotFoundCodeEE(string.Format(TrError.VarNotDefinedThisFunc.Text, idStr));
		}

		if (nameDic.TryGetValue(idStr, out DefinedNameType value))
		{
			switch (value)
			{
				case DefinedNameType.Reserved:
					throw new CodeEE(string.Format(TrError.IllegalUseReservedWord.Text, idStr));
				case DefinedNameType.SystemVariable:
				case DefinedNameType.UserGlobalVariable:
					if (isFunc)
					{
						throw new CodeEE(string.Format(TrError.UseVarLikeFunc.Text, idStr));
					}

					break;
				case DefinedNameType.SystemMethod:
				case DefinedNameType.UserRefMethod:
					if (!isFunc)
					{
						throw new CodeEE(string.Format(TrError.UseFuncLikeVar.Text, idStr));
					}

					break;
				case DefinedNameType.UserMacro:
					throw new CodeEE(string.Format(TrError.UnexpectedMacro.Text, idStr));
				case DefinedNameType.SystemInstrument:
					if (isFunc)
					{
						throw new CodeEE(string.Format(TrError.UseInstructionLikeFunc.Text, idStr));
					}

					throw new CodeEE(string.Format(TrError.UseInstructionLikeVar.Text, idStr));
			}
		}

		if (!JSONConfig.Data.UseScopedVariableInstruction && idStr is "VARS" or "VARI")
		{
			throw new CodeEE(string.Format(TrError.CanNotUseVAR.Text, idStr));
		}

		throw new IdentifierNotFoundCodeEE(string.Format(TrError.CanNotInterpreted.Text, idStr));
	}

	[GeneratedRegex("^COM[0-9]+$")]
	private static partial Regex preCompiledComRegex();

	[GeneratedRegex("^COM_ABLE[0-9]+$")]
	private static partial Regex preCompiledComAbleRegex();

	[GeneratedRegex("^ABLUP[0-9]+$")]
	private static partial Regex preCompiledAblupRegex();

	#endregion

	#region util

	public void resizeLocalVars(string key, string subKey, int newSize)
	{
		localvarTokenDic[key].ResizeLocalVariableToken(subKey, newSize);
	}

	public int getLocalDefaultSize(string key)
	{
		return localvarTokenDic[key].GetDefaultSize();
	}

	public bool getLocalIsForbid(string key)
	{
		return localvarTokenDic[key].IsForbid;
	}

	public bool getVarTokenIsForbid(string key)
	{
		if (localvarTokenDic.TryGetValue(key, out VariableLocal? value))
		{
			return value.IsForbid;
		}

		varTokenDic.TryGetValue(key, out VariableToken? var);
		return var == null || var.IsForbid;
	}

	#endregion
}
