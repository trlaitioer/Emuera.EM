using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.GameProc.Function;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Parser;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using MinorShift.Emuera.Runtime.Utils;
using System;
using System.Collections.Generic;
using trerror = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace MinorShift.Emuera.Runtime.Script.Statements;

/// <summary>
/// 命令文1行に相当する抽象クラス
/// </summary>
internal abstract class LogicalLine
{
	protected ScriptPosition? scriptPosition;

	//LogicalLine prevLine;
	// Nullable for unwired paths only: every line the parser builds (LogicalLineParser's ParseLine overloads and
	// ParseLabelLine, fed by ErbLoader.loadErb's position) receives a ScriptPosition, so a reader of a line being
	// executed may assert.
	public ScriptPosition? Position => scriptPosition;

	public FunctionLabelLine? ParentLabelLine { get; set; }

	public LogicalLine NextLine { get; set; } = null!;

	public override string ToString()
	{
		if (scriptPosition == null)
		{
			// object.ToString() is annotated string?, but its implementation always returns a string.
			return base.ToString()!;
		}

		return string.Format("{0}:{1}:{2}", scriptPosition.Value.Filename, scriptPosition.Value.LineNo,
			Process.getRawTextFormFilewithLine(scriptPosition));
	}

	protected bool isError;
	protected string errMes = "";

	public virtual string ErrMes
	{
		get => errMes;
		set => errMes = value;
	}

	public virtual bool IsError
	{
		get => isError;
		set => isError = value;
	}
}

///// <summary>
///// コメント行。
///// </summary>
//internal sealed class CommentLine : LogicalLine
//{
//    public CommentLine(ScriptPosition? thePosition, string str)
//    {
//        base.position = thePosition;
//        //comment = str;
//    }
//    //string comment;
//    public override bool IsError
//    {
//        get { return false; }
//    }
//}

/// <summary>
/// 無効な行。
/// </summary>
internal sealed class InvalidLine : LogicalLine
{
	public InvalidLine(ScriptPosition? thePosition, string err)
	{
		scriptPosition = thePosition;
		errMes = err;
	}

	public override bool IsError => true;
}

/// <summary>
/// 命令文
/// </summary>
internal sealed class InstructionLine : LogicalLine
{
	public InstructionLine(ScriptPosition? thePosition, FunctionIdentifier theFunc, CharStream theArgPrimitive)
	{
		scriptPosition = thePosition;
		func = theFunc;
		argprimitive = theArgPrimitive;
	}

	public InstructionLine(
		ScriptPosition? thePosition,
		FunctionIdentifier functionIdentifier,
		OperatorCode assignOP,
		WordCollection dest,
		CharStream? theArgPrimitive
	)
	{
		scriptPosition = thePosition;
		func = functionIdentifier;
		AssignOperator = assignOP;
		assigndest = dest;
		argprimitive = theArgPrimitive;
	}

	private readonly FunctionIdentifier func;
	private CharStream? argprimitive;

	private WordCollection? assigndest;
	public OperatorCode AssignOperator { get; private set; }
	public FunctionCode FunctionCode => func.Code;

	public FunctionIdentifier Function => func;

	public Argument? Argument { get; set; }

	// Argument stays null until ArgumentParser builds it; every read through BuiltArgument happens
	// after that point (ErbLoader.setArgument before SetJumpTo, Process.ScriptProc before
	// DoInstruction), so the parser-facing null tests keep the nullable property and readers assert
	// in this one place.
	public Argument BuiltArgument => Argument!;

	/// <summary>
	/// Takes the argument primitive. The field is written once by the InstructionLine constructor and taken by
	/// exactly one consumer - ArgumentParser.SetArgumentTo at most once per line, or the VARI/VARS branch of
	/// LogicalLineParser - so a second call means that invariant is broken.
	/// </summary>
	public CharStream PopArgumentPrimitive()
	{
		CharStream? ret = argprimitive;
		argprimitive = null;
		return ret ?? throw new ExeEE(trerror.MissingArg.Text);
	}

	/// <summary>
	/// Takes the assignment target words. Only the assignment-line constructor (LogicalLineParser's
	/// SETFunction path) fills assigndest, and SP_SET_ArgumentBuilder - the only caller - is reached from there.
	/// </summary>
	public WordCollection? PopAssignmentDestStr()
	{
		WordCollection? ret = assigndest;
		assigndest = null;
		return ret;
	}

	/// <summary>
	/// 繰り返しの終了を記憶する
	/// </summary>
	public long LoopEnd { get; set; }

	/// <summary>
	/// 繰り返しにつかう変数を記憶する
	/// </summary>
	public VariableTerm? LoopCounter { get; set; }

	/// <summary>
	/// 繰り返しのたびに増加する値を記憶する
	/// </summary>
	public long LoopStep { get; set; }

	//IF文とSELECT文のみが使う。
	public List<InstructionLine> IfCaseList = null!;

	//PRINTDATA文のみが使う。
	public List<List<InstructionLine>> dataList = null!;

	//TRYCALLLIST系が使う
	public List<InstructionLine> callList = null!;

	public LogicalLine? JumpTo { get; set; }

	public LogicalLine? JumpToEndCatch { get; set; }
}

/// <summary>
/// ファイルの始端と終端
/// </summary>
internal sealed class NullLine : LogicalLine;

/// <summary>
/// ラベルがエラーになっている関数行専用のクラス
/// </summary>
internal sealed class InvalidLabelLine : FunctionLabelLine
{
	public InvalidLabelLine(ScriptPosition? thePosition, string labelname, string err)
	{
		scriptPosition = thePosition;
		LabelName = labelname;
		errMes = err;
		IsSingle = false;
		Index = -1;
		Depth = -1;
		IsMethod = false;
		MethodType = typeof(void);
	}

	public override bool IsError => true;
}

/// <summary>
/// @で始まるラベル行
/// </summary>
internal class FunctionLabelLine : LogicalLine, IComparable<FunctionLabelLine>
{
	protected FunctionLabelLine()
	{
		privateVar = new(Config.Config.ParseOptions.NameComparer);
	}

	public FunctionLabelLine(ScriptPosition? thePosition, string labelname, WordCollection? wc)
	{
		scriptPosition = thePosition;
		LabelName = labelname;
		IsSingle = false;
		hasPrivDynamicVar = false;
		Index = -1;
		Depth = -1;
		LocalLength = 0;
		LocalsLength = 0;
		ArgLength = 0;
		ArgsLength = 0;
		IsMethod = false;
		MethodType = typeof(void);
		this.wc = wc;
		privateVar = new((wc?.ParseOptions ?? Config.Config.ParseOptions).NameComparer);

		//ArgOptional = true;
		//ArgAutoConvert = true;
	}

	private WordCollection? wc;

	public WordCollection? PopRowArgs()
	{
		WordCollection? ret = wc;
		wc = null;
		return ret;
	}

	public string LabelName { get; protected init; } = null!;
	public bool IsEvent { get; set; }
	public bool IsSystem { get; set; }
	public bool IsSingle { get; set; }
	public bool IsPri { get; set; }
	public bool IsLater { get; set; }
	public bool IsOnly { get; set; }
	public bool hasPrivDynamicVar { get; set; }
	public int LocalLength { get; set; }
	public int LocalsLength { get; set; }
	public int ArgLength { get; set; }
	public int ArgsLength { get; set; }

	//public bool ArgOptional { get; set; }
	//public bool ArgAutoConvert { get; set; }

	public bool IsMethod { get; set; }
	public Type MethodType { get; set; } = null!;
	public VariableTerm[]? Arg { get; set; }

	public SingleTerm[]? Def { get; set; }

	//public SingleTerm[] SubNames { get; set; }
	public int Depth { get; set; }

	#region IComparable<FunctionLabelLine> メンバ

	//ソート用情報
	public int Index { get; set; }

	public int FileIndex { get; set; }

	// TODO: IComparable<T> forces the nullable parameter (a non-nullable implementation is CS8767),
	// but null cannot be compared here and 'other' is dereferenced immediately. Return a defined
	// result for null instead of dereferencing.
	public int CompareTo(FunctionLabelLine? other)
	{
		if (FileIndex != other!.FileIndex)
		{
			return FileIndex.CompareTo(other.FileIndex);
		}

		//position == nullであるLine(デバッグコマンドなど)をSortすることはないはず
		if (Position!.Value.LineNo != other.Position!.Value.LineNo)
		{
			return Position.Value.LineNo.CompareTo(other.Position.Value.LineNo);
		}

		return Index.CompareTo(other.Index);
	}

	#endregion

	#region private変数

	private readonly Dictionary<string, UserDefinedVariableToken> privateVar;

	internal bool AddPrivateVariable(UserDefinedVariableData data)
	{
		if (privateVar.ContainsKey(data.Name))
		{
			return false;
		}

		UserDefinedVariableToken var = GlobalStatic.VariableData.CreatePrivateVariable(data);
		privateVar.Add(data.Name, var);
		//静的な変数のみの場合は関数呼び出し時に何もする必要がない
		if (!data.Static)
		{
			hasPrivDynamicVar = true;
		}

		return true;
	}

	internal UserDefinedVariableToken? GetPrivateVariable(string key)
	{
		privateVar.TryGetValue(key, out UserDefinedVariableToken? var);
		return var;
	}

	/// <summary>
	/// 引数の値の確定後、引数の代入より前に呼ぶこと
	/// </summary>
	internal void ScopeIn()
	{
#if DEBUG
		GlobalStatic.StackList.Add(this);
#endif
		foreach (UserDefinedVariableToken var in privateVar.Values)
		{
			if (!var.IsStatic)
			{
				var.ScopeIn();
			}
		}
	}

	internal void ScopeOut()
	{
#if DEBUG
		GlobalStatic.StackList.Remove(this);
#endif
		foreach (UserDefinedVariableToken var in privateVar.Values)
		{
			if (!var.IsStatic)
			{
				var.ScopeOut();
			}
		}
	}

	#endregion
}

/// <summary>
/// $で始まるラベル行
/// </summary>
internal sealed class GotoLabelLine : LogicalLine, IEqualityComparer<GotoLabelLine>
{
	public GotoLabelLine(ScriptPosition? thePosition, string labelname)
	{
		scriptPosition = thePosition;
		this.labelname = labelname;
	}

	private readonly string labelname = "";
	public string LabelName => labelname;

	#region IEqualityComparer<GotoLabelLine> メンバ

	public bool Equals(GotoLabelLine? x, GotoLabelLine? y)
	{
		if (x == null || y == null)
		{
			return false;
		}

		return x.ParentLabelLine == y.ParentLabelLine && x.labelname == y.labelname;
	}

	public int GetHashCode(GotoLabelLine obj)
	{
		// ErbLoader.loadErb sets ParentLabelLine as the label is registered and only registers it while a parent
		// label is open, so any instance that reaches a comparer has one.
		return labelname.GetHashCode() ^ ParentLabelLine!.GetHashCode();
	}

	#endregion
}
