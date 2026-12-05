using MinorShift.Emuera;
using MinorShift.Emuera.GameProc;
using MinorShift.Emuera.GameData.Variable;
using MinorShift.Emuera.Runtime.Script;
using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Script.Statements;
using MinorShift.Emuera.Runtime.Script.Statements.Expression;
using MinorShift.Emuera.Runtime.Script.Statements.Variable;
using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Runtime.Utils.PathUtils;
using System.Data;
using System.Reflection;
using System.Xml;
using Xunit;
using static Emuera.Tests.Runtime.Script.Statements.Function.BuiltinFunctionTestKit;
using Config = MinorShift.Emuera.Runtime.Config.Config;
using TrError = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.Error;

namespace Emuera.Tests.Runtime.Script.Statements.Variable;

/// <summary>
/// LOADDATA/LOADGLOBAL 的 MAP/XML/DT 保全(nullable-migration-36):读取先写暂存,成功才与当前状态合成;
/// 失败(二进制档截断、正文中途失败、文本档损坏)不碰当前数据。旧实现是读取前就 Remove,
/// 故各条读档失败用例在旧代码下变红。
/// </summary>
public class EMDataLoadScopeTests : IDisposable
{
	private readonly List<string> saveKeys = [];
	private readonly List<string> globalKeys = [];
	private readonly List<string> staticKeys = [];
	private readonly List<string> tempFiles = [];

	public EMDataLoadScopeTests()
	{
		TestBootstrap.Initialize();
	}

	public void Dispose()
	{
		foreach (string key in saveKeys)
		{
			GlobalStatic.ConstantData.SaveMaps.Remove(key);
			GlobalStatic.ConstantData.SaveXmls.Remove(key);
			GlobalStatic.ConstantData.SaveDTs.Remove(key);
		}

		foreach (string key in globalKeys)
		{
			GlobalStatic.ConstantData.GlobalSaveMaps.Remove(key);
			GlobalStatic.ConstantData.GlobalSaveXmls.Remove(key);
			GlobalStatic.ConstantData.GlobalSaveDTs.Remove(key);
		}

		foreach (string key in staticKeys)
		{
			GlobalStatic.ConstantData.StaticMaps.Remove(key);
			GlobalStatic.ConstantData.StaticXmls.Remove(key);
			GlobalStatic.ConstantData.StaticDTs.Remove(key);
		}

		foreach (string path in tempFiles)
		{
			try
			{
				File.Delete(path);
			}
			catch (IOException)
			{
				// 写入器已释放;删不掉只留下临时目录里的一个文件,不影响断言。
			}
		}
	}

	/// <summary>提交前仍可读取旧数据。提交时清空存档省略的目标键，并发布暂存的值。</summary>
	[Fact]
	public void Commit_AppliesTheDeferredResetAndTheLoadedData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "OLDMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, "OLDXML");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "OLDDT");
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "FILEMAP");
		// OTHERMAP / OTHERFILEMAP 不在任何目标键集合里:旧 Remove 不碰它们,新 Commit 也应保持
		data.DataStringMaps["OLDMAP"] = new Dictionary<string, string> { ["k"] = "old" };
		data.DataStringMaps["FILEMAP"] = new Dictionary<string, string> { ["k"] = "stale" };
		data.DataStringMaps["OTHERMAP"] = new Dictionary<string, string> { ["k"] = "other" };
		data.DataStringMaps["OTHERFILEMAP"] = new Dictionary<string, string> { ["k"] = "stale" };
		data.DataXmlDocument["OLDXML"] = new XmlDocument();
		data.DataDataTables["OLDDT"] = new DataTable();

		using (EMDataLoadScope scope = data.BeginEMSaveDataLoad())
		{
			Assert.Equal("old", data.DataStringMaps["OLDMAP"]["k"]);
			Assert.True(data.DataXmlDocument.ContainsKey("OLDXML"));
			Assert.True(data.DataDataTables.ContainsKey("OLDDT"));

			scope.Staged.Maps["FILEMAP"] = new Dictionary<string, string> { ["k"] = "from-file" };
			scope.Staged.Maps["OTHERFILEMAP"] = new Dictionary<string, string> { ["k"] = "from-file" };
			Assert.Equal("stale", data.DataStringMaps["FILEMAP"]["k"]);
			scope.Commit();
		}

		Assert.True(data.DataStringMaps.TryGetValue("OLDMAP", out Dictionary<string, string>? oldMap));
		Assert.NotNull(oldMap);
		Assert.Empty(oldMap);
		Assert.Equal("from-file", data.DataStringMaps["FILEMAP"]["k"]);
		Assert.Equal("other", data.DataStringMaps["OTHERMAP"]["k"]);
		Assert.Equal("from-file", data.DataStringMaps["OTHERFILEMAP"]["k"]);
		Assert.False(data.DataXmlDocument.ContainsKey("OLDXML"));
		Assert.True(data.DataDataTables.TryGetValue("OLDDT", out DataTable? oldTable));
		Assert.NotNull(oldTable);
		Assert.Empty(oldTable.Rows);
	}

	/// <summary>Commit 在原实例上清空文件未提供的键:外部持有者(插件经 GetDataTable 拿到的表)看到的是同一实例
	/// 且为空,而不是换一张新表、让它继续留着旧行;schema 与主键随实例保留。</summary>
	[Fact]
	public void Commit_EmptiesTheInstancesTheFileDidNotProvide()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "OLDMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "OLDDT");
		Dictionary<string, string> oldMap = new() { ["k"] = "old" };
		DataTable oldTable = new();
		oldTable.Columns.Add("C", typeof(long));
		oldTable.PrimaryKey = [oldTable.Columns["C"]!];
		oldTable.Rows.Add(1L);
		data.DataStringMaps["OLDMAP"] = oldMap;
		data.DataDataTables["OLDDT"] = oldTable;

		using (EMDataLoadScope scope = data.BeginEMSaveDataLoad())
		{
			scope.Commit();
		}

		Assert.Same(oldMap, data.DataStringMaps["OLDMAP"]);
		Assert.Empty(oldMap);
		Assert.Same(oldTable, data.DataDataTables["OLDDT"]);
		Assert.Empty(oldTable.Rows);
		Assert.Single(oldTable.Columns);
		Assert.Single(oldTable.PrimaryKey);
	}

	/// <summary>不 Commit 直接 Dispose:读取写入的键与替换都丢弃,字典引用和内容回到读取前。</summary>
	[Fact]
	public void Dispose_WithoutCommit_LeavesTheCurrentDataUntouched()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");

		using (EMDataLoadScope scope = data.BeginEMSaveDataLoad())
		{
			scope.Staged.Maps["KEEPMAP"] = new Dictionary<string, string> { ["k"] = "from-file" };
			scope.Staged.Maps["NEWMAP"] = new Dictionary<string, string>();
		}

		guard.AssertPreserved();
		Assert.False(data.DataStringMaps.ContainsKey("NEWMAP"));
	}

	/// <summary>全局用暂存只清理 GlobalSave* 组:普通读档的 Save* 键不受影响。</summary>
	[Fact]
	public void BeginEMGlobalDataLoad_CommitsOnlyTheGlobalKeys()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "SAVEMAP");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALMAP");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALFROMFILE");
		data.DataStringMaps["SAVEMAP"] = new Dictionary<string, string> { ["k"] = "current" };
		data.DataStringMaps["GLOBALMAP"] = new Dictionary<string, string> { ["k"] = "old" };

		using (EMDataLoadScope scope = data.BeginEMGlobalDataLoad())
		{
			scope.Staged.Maps["GLOBALFROMFILE"] = new Dictionary<string, string> { ["k"] = "from-file" };
			scope.Commit();
		}

		Assert.Equal("current", data.DataStringMaps["SAVEMAP"]["k"]);
		Assert.True(data.DataStringMaps.TryGetValue("GLOBALMAP", out Dictionary<string, string>? globalMap));
		Assert.NotNull(globalMap);
		Assert.Empty(globalMap);
		Assert.Equal("from-file", data.DataStringMaps["GLOBALFROMFILE"]["k"]);
	}

	/// <summary>头认得出、正文读不出:旧实现已在读取前清掉当前 Save* 数据,新实现连实例带内容都原样保留。</summary>
	[Fact]
	public void LoadFromFile_WhenTheBinarySaveIsTruncated_KeepsTheCurrentSaveData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");

		string path = NewSavePath();
		File.WriteAllBytes(path, SaveFileFixtures.MinimalBinarySave(EraSaveFileType.Normal));

		Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		guard.AssertPreserved();
	}

	/// <summary>LOADDATA 侧的文件类型不符:在复位与读正文之前就抛,当前数据不动(旧实现读取前已清)。</summary>
	[Fact]
	public void LoadFromFile_WhenTheFileTypeIsNotNormal_KeepsTheCurrentSaveData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");

		string path = NewSavePath();
		File.WriteAllBytes(path, SaveFileFixtures.MinimalBinarySave(EraSaveFileType.Global));

		FileEE error = Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		Assert.Equal(TrError.CorruptedSaveData.Text, error.Message);
		guard.AssertPreserved();
	}

	/// <summary>LOADGLOBAL 的删除原本排在打开文件之前,坏档的破坏面比 LOADDATA 更大;这条钉住它。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheBinarySaveIsTruncated_KeepsTheCurrentGlobalData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");

		string path = NewSavePath();
		File.WriteAllBytes(path, SaveFileFixtures.MinimalBinarySave(EraSaveFileType.Global));

		bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

		Assert.False(loaded);
		Assert.Equal(TrError.UnexpectedSaveDataEnd.Text, reason);
		guard.AssertPreserved();
	}

	/// <summary>文件类型不符走 LoadGlobalFile 的提前 return false:暂存从未写入,Dispose 后当前全局数据原样。
	/// 旧实现无论读不读得成都先在打开文件前清掉全局 MAP/XML/DT,这条在旧代码下变红。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheFileTypeIsNotGlobal_KeepsTheCurrentGlobalData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");

		string path = NewSavePath();
		File.WriteAllBytes(path, SaveFileFixtures.MinimalBinarySave(EraSaveFileType.Normal));

		bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

		Assert.False(loaded);
		Assert.Equal(TrError.CorruptedSaveData.Text, reason);
		guard.AssertPreserved();
	}

	/// <summary>失败发生在正文中途:文件已写进暂存的 MAP 必须随暂存一起丢弃(旧实现会把它留在当前状态里)。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheSaveFailsAfterReadingEmData_DiscardsWhatItRead()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "KEEPGLOBALMAP");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveXmls, "KEEPGLOBALXML");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "KEEPGLOBALDT");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "FROMFILE");
		EMDataGuard guard = new(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Global);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteWithKey("FROMFILE", new Dictionary<string, string> { ["k"] = "from-file" });
			// 不写 EOF:读完该块后即遇文件末尾
		}

		bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

		Assert.False(loaded);
		Assert.Equal(TrError.UnexpectedSaveDataEnd.Text, reason);
		guard.AssertPreserved();
		Assert.False(data.DataStringMaps.ContainsKey("FROMFILE"));
	}

	/// <summary>成功读档的终态不变:文件未提供的键仍被清空(旧 Remove 语义),文件提供的取文件值。
	/// 这条在旧实现下也是绿的,用来防「忘记 Commit」把清理整个丢掉。</summary>
	[Fact]
	public void LoadFromFile_OnSuccess_ClearsTheSaveDataTheFileDidNotProvide()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "OLDMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, "OLDXML");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "OLDDT");
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "FILEMAP");
		data.DataStringMaps["OLDMAP"] = new Dictionary<string, string> { ["k"] = "old" };
		data.DataStringMaps["FILEMAP"] = new Dictionary<string, string> { ["k"] = "stale" };
		data.DataXmlDocument["OLDXML"] = new XmlDocument();
		data.DataDataTables["OLDDT"] = new DataTable();

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteInt64(0); // 角色数
			writer.WriteEOF(); // 普通变量段结束
			writer.WriteWithKey("FILEMAP", new Dictionary<string, string> { ["k"] = "from-file" });
			writer.WriteEOF();
		}

		Assert.True(isolated.Evaluator.LoadFromFile(path));

		Assert.True(data.DataStringMaps.TryGetValue("OLDMAP", out Dictionary<string, string>? oldMap));
		Assert.NotNull(oldMap);
		Assert.Empty(oldMap);
		Assert.Equal("from-file", data.DataStringMaps["FILEMAP"]["k"]);
		Assert.False(data.DataXmlDocument.ContainsKey("OLDXML"));
		Assert.True(data.DataDataTables.TryGetValue("OLDDT", out DataTable? oldTable));
		Assert.NotNull(oldTable);
		Assert.Empty(oldTable.Rows);
	}

	/// <summary>文件提供了某个目标键时,该键的旧实例同样被清空:旧「先删后读」会先清,插件持有的旧表不该留着旧行。</summary>
	[Fact]
	public void LoadFromFile_OnSuccess_EmptiesTheInstanceTheFileReplaced()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "FILEMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "FILEDT");
		Dictionary<string, string> oldMap = new() { ["k"] = "stale" };
		DataTable oldTable = new();
		oldTable.Columns.Add("C", typeof(long));
		oldTable.Rows.Add(1L);
		data.DataStringMaps["FILEMAP"] = oldMap;
		data.DataDataTables["FILEDT"] = oldTable;

		DataTable fileTable = new("FILEDT");
		fileTable.Columns.Add("C", typeof(long));
		DataRow fileRow = fileTable.NewRow();
		fileRow["C"] = 42L;
		fileTable.Rows.Add(fileRow);

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteInt64(0); // 角色数
			writer.WriteEOF(); // 普通变量段结束
			writer.WriteWithKey("FILEMAP", new Dictionary<string, string> { ["k"] = "from-file" });
			writer.WriteWithKey("FILEDT", fileTable);
			writer.WriteEOF();
		}

		Assert.True(isolated.Evaluator.LoadFromFile(path));

		Assert.Empty(oldMap);
		Assert.Empty(oldTable.Rows);
		Assert.Single(oldTable.Columns);
		Assert.Equal("from-file", data.DataStringMaps["FILEMAP"]["k"]);
		Assert.Equal(42L, (long)data.DataDataTables["FILEDT"].Rows[0]["C"]);
	}

	/// <summary>LOADGLOBAL 成功读档的终态:GlobalSave* 目标键按旧语义清空/移除,文件提供的取文件值,
	/// 非目标的 Save* 键保持原值。</summary>
	[Fact]
	public void LoadGlobalFile_OnSuccess_ClearsTheGlobalDataTheFileDidNotProvide()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALOLDMAP");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveXmls, "GLOBALOLDXML");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "GLOBALOLDDT");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALFILEMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "SAVEMAP");
		data.DataStringMaps["GLOBALOLDMAP"] = new Dictionary<string, string> { ["k"] = "old" };
		data.DataStringMaps["GLOBALFILEMAP"] = new Dictionary<string, string> { ["k"] = "stale" };
		data.DataStringMaps["SAVEMAP"] = new Dictionary<string, string> { ["k"] = "current" };
		data.DataXmlDocument["GLOBALOLDXML"] = new XmlDocument();
		data.DataDataTables["GLOBALOLDDT"] = new DataTable();

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Global);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteEOF(); // 全局变量段结束
			writer.WriteWithKey("GLOBALFILEMAP", new Dictionary<string, string> { ["k"] = "from-file" });
			writer.WriteEOF();
		}

		Assert.True(isolated.Evaluator.LoadGlobalFile(path, out string? reason));
		Assert.Null(reason);

		Assert.True(data.DataStringMaps.TryGetValue("GLOBALOLDMAP", out Dictionary<string, string>? oldMap));
		Assert.NotNull(oldMap);
		Assert.Empty(oldMap);
		Assert.Equal("from-file", data.DataStringMaps["GLOBALFILEMAP"]["k"]);
		Assert.Equal("current", data.DataStringMaps["SAVEMAP"]["k"]);
		Assert.False(data.DataXmlDocument.ContainsKey("GLOBALOLDXML"));
		Assert.True(data.DataDataTables.TryGetValue("GLOBALOLDDT", out DataTable? oldTable));
		Assert.NotNull(oldTable);
		Assert.Empty(oldTable.Rows);
	}

	/// <summary>文本档读损坏同样不碰当前数据(原议题第 3 条):旧实现在读取前就 Remove,这条在旧代码下变红。
	/// 夹具只有 unique code 与版本两行,读取 PUTFORM 时即遇 EOF。</summary>
	[Fact]
	public void LoadFromFile_WhenTheTextSaveIsTruncated_KeepsTheCurrentSaveData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraDataWriter writer = new(fs))
		{
			writer.Write(0L); // unique code:0 表示不校验
			writer.Write(1000L); // 游戏版本
			// 不写 PUTFORM:读取存档文本时即遇 EOF
		}

		Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		guard.AssertPreserved();
	}

	/// <summary>LOADGLOBAL 的文本档读损坏同样不碰当前数据:旧实现在打开文件前就 Remove,这条在旧代码下变红。
	/// 夹具只有 unique code 与版本两行,读 GLOBAL 数组时即遇 EOF。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheTextSaveIsTruncated_KeepsTheCurrentGlobalData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraDataWriter writer = new(fs))
		{
			writer.Write(0L); // unique code:0 表示不校验
			writer.Write(1000L); // 游戏版本
			// 不写 GLOBAL 数组:ReadInt64Array 即遇 EOF
		}

		bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

		Assert.False(loaded);
		Assert.Equal(TrError.UnexpectedSaveDataEnd.Text, reason);
		guard.AssertPreserved();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadGlobalFile_WhenTheBodyEndsLate_PreservesPreviouslyReadVariables(bool binary)
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		long[] integers = data.DataIntegerArray[(int)(VariableCode.GLOBAL & VariableCode.__LOWERCASE__)];
		string?[] strings = data.DataStringArray[(int)(VariableCode.GLOBALS & VariableCode.__LOWERCASE__)];
		integers[0] = 42;
		strings[0] = "old";
		string path = WriteGlobalSave(binary, complete: false);

		Assert.False(isolated.Evaluator.LoadGlobalFile(path, out string? reason));

		Assert.Equal(TrError.UnexpectedSaveDataEnd.Text, reason);
		Assert.Equal(42L, integers[0]);
		Assert.Equal("old", strings[0]);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadGlobalFile_WhenTheLegacySaveLoads_UsesTheExistingArrays(bool binary)
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		int integerIndex = (int)(VariableCode.GLOBAL & VariableCode.__LOWERCASE__);
		int stringIndex = (int)(VariableCode.GLOBALS & VariableCode.__LOWERCASE__);
		long[] integers = data.DataIntegerArray[integerIndex];
		string?[] strings = data.DataStringArray[stringIndex];
		integers[0] = 42;
		integers[1] = 43;
		strings[0] = "old";
		strings[1] = "tail";
		string path = WriteGlobalSave(binary, complete: true);

		Assert.True(isolated.Evaluator.LoadGlobalFile(path, out string? reason), reason);

		Assert.Same(integers, data.DataIntegerArray[integerIndex]);
		Assert.Same(strings, data.DataStringArray[stringIndex]);
		Assert.Equal(99L, integers[0]);
		Assert.Equal(0L, integers[1]);
		Assert.Equal(binary ? "old" : "incoming", strings[0]);
		Assert.Equal(binary ? "tail" : "", strings[1]);
	}

	[Fact]
	public void LoadGlobalFile_WhenTheTextExtensionIsShort_KeepsTheCustomVariableTail()
	{
		using IsolatedEvaluator isolated = new();
		const string name = "SAVED_GLOBAL";
		UserDefinedVariableData declaration = new() { Name = name, Lengths = [2], Global = true, Save = true };
		UserDefinedVariableToken token = isolated.Data.CreateUserDefVariable(declaration, new DimLineWC(null!, false, false, null));
		long[] current = (long[])token.GetArray();
		current[0] = 42;
		current[1] = 43;
		string path = NewSavePath();
		using (FileStream fs = File.Create(path))
		using (EraDataWriter writer = new(fs))
		{
			writer.Write(0L);
			writer.Write(1000L);
			writer.Write(Array.Empty<long>());
			writer.Write(Array.Empty<string>());
			writer.EmuStart();
			writer.EmuSeparete();
			writer.WriteExtended(name, new long[] { 99 });
			for (int i = 0; i < 5; i++)
			{
				writer.EmuSeparete();
			}
		}

		Assert.True(isolated.Evaluator.LoadGlobalFile(path, out string? reason), reason);

		Assert.Same(current, token.GetArray());
		Assert.Equal(new long[] { 99, 43 }, current);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadFromFile_WhenTheBodyEndsLate_PreservesTheCurrentSlot(bool binary)
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		int saveStrIndex = (int)(VariableCode.SAVESTR & VariableCode.__LOWERCASE__);
		int nameIndex = (int)(VariableCode.NAME & VariableCode.__LOWERCASE__);
		string?[] saveStr = data.DataStringArray[saveStrIndex];
		saveStr[0] = "incoming";
		UserDefinedVariableData declaration = new() { Name = "SLOT_VAR", Lengths = [2], DefaultInt = [4], Save = true };
		UserDefinedVariableToken token = data.CreateUserDefVariable(declaration, new DimLineWC(null!, false, false, null));
		long[] custom = (long[])token.GetArray();
		custom[0] = 77;
		UserDefinedVariableToken privateStatic = data.CreatePrivateVariable(new UserDefinedVariableData
		{
			Name = "SLOT_PRIVATE",
			Lengths = [2],
			DefaultInt = [3],
			Private = true,
		});
		long[] defaulted = (long[])privateStatic.GetArray();
		defaulted[0] = 12;
		defaulted[1] = 13;
		CharacterData savedCharacter = new(GlobalStatic.ConstantData, data);
		savedCharacter.DataString[nameIndex] = "incoming character";
		data.CharacterList.Add(savedCharacter);
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "LATESLOT");
		data.DataStringMaps["LATESLOT"] = new() { ["key"] = "loaded" };
		string path = WriteSlotSave(isolated.Evaluator, binary);
		byte[] intactSave = File.ReadAllBytes(path);
		if (binary)
		{
			using FileStream fs = File.OpenWrite(path);
			fs.SetLength(fs.Length - 1);
		}
		else
		{
			string[] lines = File.ReadAllLines(path, Config.SaveEncode);
			File.WriteAllLines(path, lines[..^1], Config.SaveEncode);
		}

		saveStr[0] = "old";
		custom[0] = 55;
		CharacterData oldCharacter = new(GlobalStatic.ConstantData, data);
		data.CharacterList.Clear();
		data.CharacterList.Add(oldCharacter);
		data.LastLoadVersion = 42;
		data.LastLoadNo = 7;
		data.LastLoadText = "old save";
		FunctionLabelLine label = new(null, "LOAD_TEST", null!) { LocalLength = 1 };
		LocalVariableToken local = data.GetLocalvarTokenDic()["LOCAL"].GetNewVariableTokenIfAbsent(label.LabelName, label);
		local.SetValue(88L, [0]);

		Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		Assert.Same(saveStr, data.DataStringArray[saveStrIndex]);
		Assert.Equal("old", saveStr[0]);
		Assert.Equal(55L, custom[0]);
		Assert.Equal(new long[] { 12, 13 }, defaulted);
		Assert.Same(oldCharacter, Assert.Single(data.CharacterList));
		Assert.Equal(42L, data.LastLoadVersion);
		Assert.Equal(7L, data.LastLoadNo);
		Assert.Equal("old save", data.LastLoadText);
		Assert.Equal(88L, local.GetIntValue(null!, [0]));

		File.WriteAllBytes(path, intactSave);
		Assert.True(isolated.Evaluator.LoadFromFile(path));
		Assert.Same(saveStr, data.DataStringArray[saveStrIndex]);
		Assert.Equal("incoming", saveStr[0]);
		Assert.Same(custom, token.GetArray());
		Assert.Equal(77L, custom[0]);
		Assert.Same(defaulted, privateStatic.GetArray());
		Assert.Equal(new long[] { 3, 0 }, defaulted);
		Assert.Equal("incoming character", Assert.Single(data.CharacterList).DataString[nameIndex]);
		Assert.Equal(GlobalStatic.GameBaseData.ScriptVersion, data.LastLoadVersion);
		Assert.Equal(-1L, data.LastLoadNo);
		Assert.Equal("incoming save", data.LastLoadText);
		Assert.Equal(0L, local.GetIntValue(null!, [0]));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void MenuLoad_UpdatesCtrlZOnlyAfterSuccessAndUsesThePreloadRandomState(bool complete)
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		string path = NewSavePath();
		using (FileStream fs = File.Create(path))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(0);
			writer.WriteInt64(1000);
			writer.WriteString("incoming");
			writer.WriteInt64(0);
			if (complete)
			{
				writer.WriteEOF();
			}
		}

		MTRandom rand = isolated.Evaluator.Rand;
		using DataTable table = new();
		table.Columns.Add("Id", typeof(long));
		table.Rows.Add(1L);
		table.TableCleared += (_, _) => rand.NextUInt64();
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "MENU_TABLE");
		data.DataDataTables["MENU_TABLE"] = table;

		const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
		Process menu = new(null!);
		ProcessState state = new(null!) { SystemState = SystemStateCode.LoadGame_WaitInput };
		typeof(Process).GetField("vEvaluator", privateInstance)!.SetValue(menu, isolated.Evaluator);
		typeof(Process).GetField("state", privateInstance)!.SetValue(menu, state);
		((bool[])typeof(Process).GetField("dataIsAvailable", privateInstance)!.GetValue(menu)!)[0] = true;
		MethodInfo handleMenuLoad = typeof(Process).GetMethod("loadGameWaitInput", privateInstance)!;

		PropertyInfo enabledProperty = typeof(Config).GetProperty(nameof(Config.Ctrl_Z_Enabled))!;
		PropertyInfo saveDirProperty = typeof(Config).GetProperty(nameof(Config.SavDir))!;
		bool oldEnabled = Config.Ctrl_Z_Enabled;
		GamePath? oldSaveDir = Config.SavDir;
		IdentifierDictionary oldIdentifiers = GlobalStatic.IdentifierDictionary;
		CtrlZ undo = GlobalStatic.ctrlZ;
		int oldSlot = undo.mLastSave;
		bool oldRewind = undo.mRewindInProgress;
		string[] oldInputs = [.. undo.mInputs];
		long[] oldSeed = (long[])undo.mRandomSeed.Clone();
		try
		{
			enabledProperty.SetValue(null, true);
			saveDirProperty.SetValue(null, GamePath.FromRoot(PurePath.From(Path.GetDirectoryName(path)!)));
			GlobalStatic.IdentifierDictionary = new IdentifierDictionary(data);
			LabelDictionary labels = new();
			labels.AddLabel(new FunctionLabelLine(new ScriptPosition("test.erb", 1), "SYSTEM_LOADEND", null!));
			labels.SortLabels();
			typeof(Process).GetField("labelDic", privateInstance)!.SetValue(menu, labels);
			data.LastLoadNo = 7;
			undo.mLastSave = 7;
			undo.mRewindInProgress = false;
			undo.mInputs.Clear();
			undo.mInputs.Add("old input");
			Array.Fill(undo.mRandomSeed, -1);
			long[] beforeLoad = new long[undo.mRandomSeed.Length];
			rand.GetRand(beforeLoad);

			if (complete)
			{
				handleMenuLoad.Invoke(menu, null);
				Assert.Equal(0L, data.LastLoadNo);
				Assert.Equal(0, undo.mLastSave);
				Assert.Empty(undo.mInputs);
				Assert.Equal(beforeLoad, undo.mRandomSeed);
				long[] afterLoad = new long[beforeLoad.Length];
				rand.GetRand(afterLoad);
				Assert.NotEqual(beforeLoad[^1], afterLoad[^1]);
			}
			else
			{
				var error = Assert.Throws<TargetInvocationException>(() => handleMenuLoad.Invoke(menu, null));
				Assert.IsType<FileEE>(error.InnerException);
				Assert.Equal(7L, data.LastLoadNo);
				Assert.Equal(7, undo.mLastSave);
				Assert.Equal("old input", Assert.Single(undo.mInputs));
				Assert.All(undo.mRandomSeed, value => Assert.Equal(-1L, value));
			}
		}
		finally
		{
			undo.mLastSave = oldSlot;
			undo.mRewindInProgress = oldRewind;
			undo.mInputs.Clear();
			undo.mInputs.AddRange(oldInputs);
			oldSeed.CopyTo(undo.mRandomSeed, 0);
			GlobalStatic.IdentifierDictionary = oldIdentifiers;
			saveDirProperty.SetValue(null, oldSaveDir);
			enabledProperty.SetValue(null, oldEnabled);
		}
	}

	/// <summary>文本档成功读档:文本格式不保存 MAP/XML/DT,目标键仍按旧语义全部清空,非目标键保留。
	/// 用 SaveToFile 生成真实的文本档(测试未加载配置,SystemSaveInBinary 保持默认 false)。</summary>
	[Fact]
	public void LoadFromFile_WhenTheTextSaveLoads_ClearsTheSaveData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "OLDMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, "OLDXML");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "OLDDT");
		data.DataStringMaps["OLDMAP"] = new Dictionary<string, string> { ["k"] = "old" };
		data.DataStringMaps["OTHERMAP"] = new Dictionary<string, string> { ["k"] = "other" };
		data.DataXmlDocument["OLDXML"] = new XmlDocument();
		data.DataDataTables["OLDDT"] = new DataTable();

		string path = NewSavePath();
		Assert.True(isolated.Evaluator.SaveToFile(path, "TEXT", out string? saveReason));
		Assert.Null(saveReason);
		Assert.True(isolated.Evaluator.LoadFromFile(path));

		Assert.True(data.DataStringMaps.TryGetValue("OLDMAP", out Dictionary<string, string>? oldMap));
		Assert.NotNull(oldMap);
		Assert.Empty(oldMap);
		Assert.Equal("other", data.DataStringMaps["OTHERMAP"]["k"]);
		Assert.False(data.DataXmlDocument.ContainsKey("OLDXML"));
		Assert.True(data.DataDataTables.TryGetValue("OLDDT", out DataTable? oldTable));
		Assert.NotNull(oldTable);
		Assert.Empty(oldTable.Rows);
	}

	/// <summary>唯一码不符在复位与读正文之前就报出:当前数据不动(旧实现在这之前已经清过)。</summary>
	[Fact]
	public void LoadFromFile_WhenTheUniqueCodeDiffers_KeepsTheCurrentSaveData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(1234); // 任意非 0 唯一码:与当前游戏不符
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString("");
		}

		FileEE error = Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		Assert.Equal(TrError.DifferentGame.Text, error.Message);
		guard.AssertPreserved();
	}

	/// <summary>LOADGLOBAL 的唯一码分支与 LOADDATA 同一判据:错码时暂存未写入、当前全局数据原样。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheUniqueCodeDiffers_KeepsTheCurrentGlobalData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Global);
			writer.WriteInt64(1234); // 任意非 0 唯一码:与当前游戏不符
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString("");
		}

		bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

		Assert.False(loaded);
		Assert.Equal(TrError.DifferentGame.Text, reason);
		guard.AssertPreserved();
	}

	/// <summary>版本不符走 LoadGlobalFile 的提前 return false:暂存尚未写入,当前全局数据原样。</summary>
	[Fact]
	public void LoadGlobalFile_WhenTheVersionDiffers_KeepsTheCurrentGlobalData()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPGLOBALMAP", "KEEPGLOBALXML", "KEEPGLOBALDT");
		GameBase gamebase = GlobalStatic.GameBaseData;
		bool defined = gamebase.ScriptVersionDefined;
		long version = gamebase.ScriptVersion;
		long minVersion = gamebase.ScriptCompatibleMinVersion;
		// 夹具里的 GameBase 没有版本定义,CheckVersion 对任何版本都放行;临时给出一组真版本再看 1000 是否被拒
		gamebase.ScriptVersionDefined = true;
		gamebase.ScriptVersion = 1808;
		gamebase.ScriptCompatibleMinVersion = 1808;
		try
		{
			string path = NewSavePath();
			using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
			using (EraBinaryDataWriter writer = new(fs))
			{
				writer.WriteHeader();
				writer.WriteFileType(EraSaveFileType.Global);
				writer.WriteInt64(0); // unique code:0 表示不校验
				writer.WriteInt64(1000); // 游戏版本:低于当前定义版本
				writer.WriteString("");
			}

			bool loaded = isolated.Evaluator.LoadGlobalFile(path, out string? reason);

			Assert.False(loaded);
			Assert.Equal(TrError.DifferentVersion.Text, reason);
			guard.AssertPreserved();
		}
		finally
		{
			gamebase.ScriptVersionDefined = defined;
			gamebase.ScriptVersion = version;
			gamebase.ScriptCompatibleMinVersion = minVersion;
		}
	}

	/// <summary>LOADDATA 侧:失败发生在正文中途时,文件已写进暂存的 MAP 必须随暂存一起丢弃(旧实现会把它留在
	/// 当前状态里,而那时当前数据已被先删过)。</summary>
	[Fact]
	public void LoadFromFile_WhenTheSaveFailsAfterReadingEmData_DiscardsWhatItRead()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = SaveGuard(data, "KEEPMAP", "KEEPXML", "KEEPDT");
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "FROMFILE");

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteInt64(0); // 角色数
			writer.WriteEOF(); // 普通变量段结束
			writer.WriteWithKey("FROMFILE", new Dictionary<string, string> { ["k"] = "from-file" });
			// 不写 EOF:读完该块后即遇文件末尾
		}

		Assert.Throws<FileEE>(() => isolated.Evaluator.LoadFromFile(path));

		guard.AssertPreserved();
		Assert.False(data.DataStringMaps.ContainsKey("FROMFILE"));
	}

	/// <summary>成功路径合并文件提供的 XML 与 DataTable;未提供的声明 DT 保留 schema 与主键(原地清空,不换表)。</summary>
	[Fact]
	public void LoadFromFile_OnSuccess_MergesTheXmlAndDataTableTheFileProvides()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, "FILEXML");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "FILEDT");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "OLDDT");
		DataTable oldTable = new();
		oldTable.Columns.Add("C", typeof(long));
		oldTable.PrimaryKey = [oldTable.Columns["C"]!];
		oldTable.Rows.Add(1L);
		data.DataDataTables["OLDDT"] = oldTable;

		XmlDocument doc = new();
		doc.LoadXml("<root><v>from-file</v></root>");
		DataTable fileTable = new("FILEDT");
		fileTable.Columns.Add("C", typeof(long));
		DataRow row = fileTable.NewRow();
		row["C"] = 42L;
		fileTable.Rows.Add(row);

		string path = NewSavePath();
		using (FileStream fs = new(path, FileMode.Create, FileAccess.Write))
		using (EraBinaryDataWriter writer = new(fs))
		{
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Normal);
			writer.WriteInt64(0); // unique code:0 表示不校验
			writer.WriteInt64(1000); // 游戏版本
			writer.WriteString(""); // saveMes
			writer.WriteInt64(0); // 角色数
			writer.WriteEOF(); // 普通变量段结束
			writer.WriteWithKey("FILEXML", doc);
			writer.WriteWithKey("FILEDT", fileTable);
			writer.WriteEOF();
		}

		Assert.True(isolated.Evaluator.LoadFromFile(path));

		Assert.True(data.DataXmlDocument.TryGetValue("FILEXML", out XmlDocument? loadedXml));
		Assert.NotNull(loadedXml);
		Assert.Equal("from-file", loadedXml.DocumentElement?["v"]?.InnerText);
		Assert.True(data.DataDataTables.TryGetValue("FILEDT", out DataTable? loadedTable));
		Assert.NotNull(loadedTable);
		Assert.Single(loadedTable.Rows);
		Assert.Equal(42L, loadedTable.Rows[0]["C"]);
		Assert.Same(oldTable, data.DataDataTables["OLDDT"]);
		Assert.Empty(oldTable.Rows);
		Assert.Single(oldTable.PrimaryKey);
	}

	/// <summary>路径不存在不再以裸 FileNotFoundException 逃出:与 LoadFrom 同一句「ファイルがありません」。</summary>
	[Fact]
	public void LoadFromFile_WhenTheFileIsMissing_ThrowsTheNotExistPath()
	{
		using IsolatedEvaluator isolated = new();
		string path = Path.Combine(GameRootScope.NewTempDirectory("em-load-scope-missing"), "save00.sav");

		ExeEE error = Assert.Throws<ExeEE>(() => isolated.Evaluator.LoadFromFile(path));

		Assert.Equal(TrError.NotExistPath.Text, error.Message);
	}

	/// <summary>RESETDATA 的即时清理只动普通档组:全局档的条目保持原值。</summary>
	[Fact]
	public void RemoveEMSaveData_ResetsOnlyTheSlotGroup()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "SLOTMAP");
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, "SLOTXML");
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, "SLOTDT");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALMAP");
		data.DataStringMaps["SLOTMAP"] = new Dictionary<string, string> { ["k"] = "slot" };
		data.DataXmlDocument["SLOTXML"] = new XmlDocument();
		data.DataDataTables["SLOTDT"] = new DataTable();
		data.DataStringMaps["GLOBALMAP"] = new Dictionary<string, string> { ["k"] = "global" };

		data.RemoveEMSaveData();

		Assert.Empty(data.DataStringMaps["SLOTMAP"]);
		Assert.False(data.DataXmlDocument.ContainsKey("SLOTXML"));
		Assert.Empty(data.DataDataTables["SLOTDT"].Rows);
		Assert.Equal("global", data.DataStringMaps["GLOBALMAP"]["k"]);
	}

	/// <summary>RESETGLOBAL 连静态组一起清:普通档组不受影响。这两次调用就是 ResetGlobalData 的两行。</summary>
	[Fact]
	public void RemoveEMGlobalDataAndStaticData_ResetBothGlobalGroups()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, "GLOBALMAP");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveXmls, "GLOBALXML");
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "GLOBALDT");
		AddStaticKey(GlobalStatic.ConstantData.StaticMaps, "STATICMAP");
		AddStaticKey(GlobalStatic.ConstantData.StaticXmls, "STATICXML");
		AddStaticKey(GlobalStatic.ConstantData.StaticDTs, "STATICDT");
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, "SLOTMAP");
		data.DataStringMaps["GLOBALMAP"] = new Dictionary<string, string> { ["k"] = "global" };
		data.DataXmlDocument["GLOBALXML"] = new XmlDocument();
		data.DataDataTables["GLOBALDT"] = new DataTable();
		data.DataStringMaps["STATICMAP"] = new Dictionary<string, string> { ["k"] = "static" };
		data.DataXmlDocument["STATICXML"] = new XmlDocument();
		data.DataDataTables["STATICDT"] = new DataTable();
		data.DataStringMaps["SLOTMAP"] = new Dictionary<string, string> { ["k"] = "slot" };

		data.RemoveEMGlobalData();
		data.RemoveEMStaticData();

		Assert.Empty(data.DataStringMaps["GLOBALMAP"]);
		Assert.False(data.DataXmlDocument.ContainsKey("GLOBALXML"));
		Assert.Empty(data.DataDataTables["GLOBALDT"].Rows);
		Assert.Empty(data.DataStringMaps["STATICMAP"]);
		Assert.False(data.DataXmlDocument.ContainsKey("STATICXML"));
		Assert.Empty(data.DataDataTables["STATICDT"].Rows);
		Assert.Equal("slot", data.DataStringMaps["SLOTMAP"]["k"]);
	}

	/// <summary>有效的全局档也可能在清理旧表时失败。外键在删行前拒绝清理，插件回调可在删行后报错。</summary>
	[Theory]
	[InlineData(false, false)]
	[InlineData(true, false)]
	[InlineData(true, true)]
	public void LoadGlobalFile_WhenClearingOldTablesFails_PreservesCurrentData(bool throwAfterClear, bool insertBeforeThrow)
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		EMDataGuard guard = GlobalGuard(data, "KEEPMAP", "KEEPXML", "FIRSTDT");
		DataTable first = data.DataDataTables["FIRSTDT"];
		long[] global = data.DataIntegerArray[(int)(VariableCode.GLOBAL & VariableCode.__LOWERCASE__)];
		global[0] = 42;
		first.AcceptChanges();
		first.Rows[0]["C"] = 2L;
		first.Rows[0].BeginEdit();
		first.Rows[0]["C"] = 3L;

		using DataSet set = new();
		DataTable parent = set.Tables.Add("PARENT");
		DataColumn id = parent.Columns.Add("Id", typeof(int));
		parent.Rows.Add(7);
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "PARENT");
		data.DataDataTables["PARENT"] = parent;
		if (throwAfterClear)
		{
			parent.TableCleared += (_, _) =>
			{
				if (insertBeforeThrow)
				{
					parent.Rows.Add(99);
				}
				throw new InvalidOperationException("plugin rejected clear");
			};
		}
		else
		{
			DataTable child = set.Tables.Add("CHILD");
			DataColumn parentId = child.Columns.Add("ParentId", typeof(int));
			set.Relations.Add("references", id, parentId);
			child.Rows.Add(7);
		}

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(globalValue: 99), out string? reason));
		Assert.NotNull(reason);
		Assert.Equal(42L, global[0]);
		guard.AssertPreserved();
		Assert.False(data.DataStringMaps.ContainsKey("NEWMAP"));
		Assert.Same(parent, data.DataDataTables["PARENT"]);
		Assert.Equal(7, Assert.Single(parent.Rows.Cast<DataRow>()).Field<int>("Id"));
		DataRow restored = Assert.Single(first.Rows.Cast<DataRow>());
		Assert.Equal(DataRowState.Modified, restored.RowState);
		Assert.Equal(1L, restored.Field<long>("C", DataRowVersion.Original));
		Assert.Equal(2L, restored.Field<long>("C", DataRowVersion.Current));
		Assert.Equal(3L, restored.Field<long>("C", DataRowVersion.Proposed));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void LoadGlobalFile_WhenTableClearingChangesRowsThenThrows_RestoresRows(bool removeSecond)
	{
		using IsolatedEvaluator isolated = new();
		using DataSet set = new();
		DataTable table = set.Tables.Add("parent");
		DataColumn parentId = table.Columns.Add("Id", typeof(int));
		DataTable child = set.Tables.Add("child");
		DataColumn childId = child.Columns.Add("ParentId", typeof(int));
		set.Relations.Add("references", parentId, childId);
		foreach (int id in new[] { 7, 8, 9 })
		{
			table.Rows.Add(id);
		}
		child.Rows.Add(7);
		set.AcceptChanges();
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "OLD");
		isolated.Data.DataDataTables["OLD"] = table;
		table.TableClearing += (_, _) =>
		{
			if (removeSecond)
			{
				table.Rows.RemoveAt(1);
			}
			else
			{
				table.Rows[1]["Id"] = 99;
			}
			throw new InvalidOperationException("partial clear");
		};

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));
		Assert.Contains("partial clear", reason);
		Assert.Same(table, isolated.Data.DataDataTables["OLD"]);
		Assert.Equal(new[] { 7, 8, 9 }, table.Rows.Cast<DataRow>().Select(row => row.Field<int>("Id")));
		Assert.All(table.Rows.Cast<DataRow>(), row => Assert.Equal(DataRowState.Unchanged, row.RowState));
		DataRow childRow = Assert.Single(child.Rows.Cast<DataRow>());
		Assert.Equal(DataRowState.Unchanged, childRow.RowState);
		Assert.Equal(7, childRow.Field<int>("ParentId"));
		Assert.True(set.EnforceConstraints);
		Assert.False(isolated.Data.DataStringMaps.ContainsKey("NEWMAP"));
	}

	[Fact]
	public void LoadGlobalFile_WhenPluginIsBulkLoading_LeavesConstraintCheckingToPlugin()
	{
		using IsolatedEvaluator isolated = new();
		using DataTable table = new();
		DataColumn id = table.Columns.Add("Id", typeof(int));
		table.PrimaryKey = [id];
		table.Rows.Add(7);
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, "BULK");
		isolated.Data.DataDataTables["BULK"] = table;
		table.TableCleared += (_, _) => throw new InvalidOperationException("bulk clear");

		table.BeginLoadData();
		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));
		Assert.Contains("bulk clear", reason);
		Assert.Equal(7, Assert.Single(table.Rows.Cast<DataRow>()).Field<int>("Id"));
		// 批量加载允许临时重复键，由插件结束批次时才检查约束。
		table.Rows.Add(7);
		Assert.Throws<ConstraintException>(() => table.EndLoadData());
	}

	[Fact]
	public void LoadGlobalFile_WhenTheFileReplacesAParentButOmitsItsChild_ClearsBothOldTables()
	{
		using IsolatedEvaluator isolated = new();
		using DataSet set = new();
		(string parentKey, string childKey) = AddOrderedGlobalTableKeys();
		DataTable parent = set.Tables.Add(parentKey);
		DataTable child = set.Tables.Add(childKey);
		DataColumn id = parent.Columns.Add("Id", typeof(int));
		DataColumn parentId = child.Columns.Add("ParentId", typeof(int));
		set.Relations.Add("references", id, parentId);
		parent.Rows.Add(7);
		child.Rows.Add(7);
		isolated.Data.DataDataTables[parentKey] = parent;
		isolated.Data.DataDataTables[childKey] = child;
		using DataTable replacement = new(parentKey);
		replacement.Columns.Add("Id", typeof(int));
		replacement.Rows.Add(42);

		Assert.True(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap((parentKey, replacement)), out string? reason), reason);
		Assert.Empty(parent.Rows);
		Assert.Empty(child.Rows);
		Assert.Same(child, isolated.Data.DataDataTables[childKey]);
		DataTable loaded = isolated.Data.DataDataTables[parentKey];
		Assert.NotSame(parent, loaded);
		Assert.Equal(42, Assert.Single(loaded.Rows.Cast<DataRow>()).Field<int>("Id"));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadGlobalFile_WhenClearingAParentCascadesBeforeThrowing_RestoresBothTablesAndEnforcement(bool childIsTarget)
	{
		using IsolatedEvaluator isolated = new();
		using DataSet set = new();
		(string parentKey, string childKey) = childIsTarget ? AddOrderedGlobalTableKeys() : ("PARENT", "NON_TARGET_CHILD");
		if (!childIsTarget)
		{
			AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, parentKey);
		}
		DataTable parent = set.Tables.Add(parentKey);
		DataTable child = set.Tables.Add(childKey);
		DataColumn id = parent.Columns.Add("Id", typeof(int));
		DataColumn parentId = child.Columns.Add("ParentId", typeof(int));
		DataRelation relation = set.Relations.Add("references", id, parentId);
		parent.Rows.Add(7);
		child.Rows.Add(7);
		set.AcceptChanges();
		isolated.Data.DataDataTables[parentKey] = parent;
		isolated.Data.DataDataTables[childKey] = child;
		parent.TableClearing += (_, _) =>
		{
			parent.Rows[0][id] = 99;
			throw new InvalidOperationException("parent rejected clear");
		};

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));
		Assert.Contains("parent rejected clear", reason);
		Assert.Same(parent, isolated.Data.DataDataTables[parentKey]);
		Assert.Same(child, isolated.Data.DataDataTables[childKey]);
		Assert.Equal(7, Assert.Single(parent.Rows.Cast<DataRow>()).Field<int>(id));
		DataRow restored = Assert.Single(child.Rows.Cast<DataRow>());
		Assert.Equal(7, restored.Field<int>(parentId));
		Assert.Equal(DataRowState.Unchanged, restored.RowState);
		Assert.Equal(Rule.Cascade, relation.ChildKeyConstraint!.UpdateRule);
		Assert.True(set.EnforceConstraints);
	}

	[Theory]
	[InlineData("binary")]
	[InlineData("DT_CREATE")]
	[InlineData("DT_FROMXML")]
	public void LoadGlobalFile_WhenAPluginRejectsRowInsertion_RestoresRowsAndKeepsTheSubscription(string source)
	{
		using IsolatedEvaluator isolated = new();
		(string firstKey, string secondKey) = AddOrderedGlobalTableKeys();
		using DataTable saved = new(firstKey);
		saved.Columns.Add("id", typeof(long));
		if (source == "binary")
		{
			Assert.True(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap((firstKey, saved)), out string? loadReason), loadReason);
		}
		else
		{
			List<AExpression?> args = [new SingleStrTerm(firstKey)];
			if (source == "DT_FROMXML")
			{
				using StringWriter schema = new();
				using StringWriter data = new();
				saved.WriteXmlSchema(schema);
				saved.WriteXml(data);
				args.Add(new SingleStrTerm(schema.ToString()));
				args.Add(new SingleStrTerm(data.ToString()));
			}
			ExpressionMediator mediator = new(null!, isolated.Evaluator, null!);
			Assert.Equal(1L, InvokeWith(Method(source), args, mediator));
		}

		DataTable first = isolated.Data.DataDataTables[firstKey];
		first.Rows.Add(7L);
		first.RowChanging += (_, e) =>
		{
			if (e.Action == DataRowAction.Add)
			{
				throw new InvalidOperationException("plugin rejected insert");
			}
		};
		using DataTable second = new(secondKey);
		second.Columns.Add("id", typeof(long));
		second.Rows.Add(9L);
		second.TableClearing += (_, _) => throw new InvalidOperationException("plugin rejected clear");
		isolated.Data.DataDataTables[secondKey] = second;

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));
		Assert.Contains("plugin rejected clear", reason);
		Assert.Same(first, isolated.Data.DataDataTables[firstKey]);
		Assert.Equal(7L, Assert.Single(first.Rows.Cast<DataRow>()).Field<long>("id"));
		Assert.Equal("plugin rejected insert", Assert.Throws<InvalidOperationException>(() => first.Rows.Add(11L)).Message);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void LoadGlobalFile_WhenACallbackPopulatesAnInitiallyEmptyTarget_LeavesItEmpty(bool rejectClear)
	{
		using IsolatedEvaluator isolated = new();
		(string firstKey, string secondKey) = AddOrderedGlobalTableKeys();
		using DataTable first = new(firstKey);
		using DataTable second = new(secondKey);
		first.Columns.Add("id", typeof(long));
		second.Columns.Add("id", typeof(long));
		first.Rows.Add(7L);
		isolated.Data.DataDataTables[firstKey] = first;
		isolated.Data.DataDataTables[secondKey] = second;
		first.TableCleared += (_, _) =>
		{
			second.Rows.Add(9L);
			if (rejectClear)
			{
				throw new InvalidOperationException("plugin rejected after inserting");
			}
		};

		bool loaded = isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason);
		if (rejectClear)
		{
			Assert.False(loaded);
			Assert.Contains("plugin rejected after inserting", reason);
			Assert.Equal(7L, Assert.Single(first.Rows.Cast<DataRow>()).Field<long>("id"));
		}
		else
		{
			Assert.True(loaded, reason);
			Assert.Empty(first.Rows);
		}
		Assert.Same(second, isolated.Data.DataDataTables[secondKey]);
		Assert.Empty(second.Rows);
	}

	[Fact]
	public void LoadGlobalFile_WhenALaterCallbackRefillsAClearedTable_RollsBackTheLoad()
	{
		using IsolatedEvaluator isolated = new();
		VariableData data = isolated.Data;
		(string firstKey, string secondKey) = AddOrderedGlobalTableKeys();
		using DataTable first = new(firstKey);
		using DataTable second = new(secondKey);
		first.Columns.Add("id", typeof(long));
		second.Columns.Add("id", typeof(long));
		first.Rows.Add(7L);
		second.Rows.Add(8L);
		data.DataDataTables[firstKey] = first;
		data.DataDataTables[secondKey] = second;
		int callbackCount = 0;
		second.TableCleared += (_, _) =>
		{
			callbackCount++;
			first.Rows.Add(99L);
		};

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));

		Assert.Contains(firstKey, reason);
		Assert.Equal(1, callbackCount);
		Assert.Same(first, data.DataDataTables[firstKey]);
		Assert.Same(second, data.DataDataTables[secondKey]);
		Assert.Equal(7L, Assert.Single(first.Rows.Cast<DataRow>()).Field<long>("id"));
		Assert.Equal(8L, Assert.Single(second.Rows.Cast<DataRow>()).Field<long>("id"));
	}

	[Fact]
	public void LoadGlobalFile_WhenAColumnBecomesReadOnlyDuringAnEdit_RestoresItsProposedValue()
	{
		using IsolatedEvaluator isolated = new();
		const string key = "EDITED";
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, key);
		using DataTable table = new(key);
		DataColumn value = table.Columns.Add("Value", typeof(long));
		DataRow row = table.Rows.Add(7L);
		table.AcceptChanges();
		row[value] = 8L;
		row.BeginEdit();
		row[value] = 9L;
		value.ReadOnly = true;
		isolated.Data.DataDataTables[key] = table;
		table.TableCleared += (_, _) => throw new InvalidOperationException("plugin rejected after clear");

		Assert.False(isolated.Evaluator.LoadGlobalFile(WriteGlobalSaveWithNewMap(), out string? reason));
		Assert.Contains("plugin rejected after clear", reason);
		Assert.Same(table, isolated.Data.DataDataTables[key]);
		DataRow restored = Assert.Single(table.Rows.Cast<DataRow>());
		Assert.Equal(DataRowState.Modified, restored.RowState);
		Assert.Equal(7L, restored.Field<long>(value, DataRowVersion.Original));
		Assert.Equal(8L, restored.Field<long>(value, DataRowVersion.Current));
		Assert.Equal(9L, restored.Field<long>(value, DataRowVersion.Proposed));
		Assert.True(value.ReadOnly);
	}

	private (string First, string Second) AddOrderedGlobalTableKeys()
	{
		HashSet<string> keys = GlobalStatic.ConstantData.GlobalSaveDTs;
		AddGlobalKey(keys, "ORDER_A");
		AddGlobalKey(keys, "ORDER_B");
		// 共享键集合可能复用此前用例留下的空位。按实际遍历顺序布置两张表。
		string[] ordered = keys.Where(key => key is "ORDER_A" or "ORDER_B").ToArray();
		return (ordered[0], ordered[1]);
	}

	private string WriteGlobalSaveWithNewMap((string Key, DataTable Table)? fileTable = null, long? globalValue = null)
	{
		string path = NewSavePath();
		using FileStream fs = File.Create(path);
		using EraBinaryDataWriter writer = new(fs);
		writer.WriteHeader();
		writer.WriteFileType(EraSaveFileType.Global);
		writer.WriteInt64(0);
		writer.WriteInt64(1000);
		writer.WriteString("");
		if (globalValue is long value)
		{
			writer.WriteWithKey("GLOBAL", new long[] { value });
		}
		writer.WriteEOF();
		writer.WriteWithKey("NEWMAP", new Dictionary<string, string> { ["k"] = "loaded" });
		if (fileTable is { } entry)
		{
			writer.WriteWithKey(entry.Key, entry.Table);
		}
		writer.WriteEOF();
		return path;
	}

	private string WriteGlobalSave(bool binary, bool complete)
	{
		string path = NewSavePath();
		using FileStream fs = File.Create(path);
		if (binary)
		{
			using EraBinaryDataWriter writer = new(fs);
			writer.WriteHeader();
			writer.WriteFileType(EraSaveFileType.Global);
			writer.WriteInt64(0);
			writer.WriteInt64(1000);
			writer.WriteString("");
			writer.WriteWithKey("GLOBAL", new long[] { 99 });
			writer.WriteEOF();
			if (!complete)
			{
				writer.WriteWithKey("GLOBALS", new string[] { "incoming" });
			}
		}
		else
		{
			using EraDataWriter writer = new(fs);
			writer.Write(0L);
			writer.Write(1000L);
			writer.Write(new long[] { 99 });
			if (complete)
			{
				writer.Write(new string[] { "incoming" });
			}
			else
			{
				writer.Write("incoming");
			}
		}
		return path;
	}

	private string WriteSlotSave(VariableEvaluator evaluator, bool binary)
	{
		string path = NewSavePath();
		using FileStream fs = File.Create(path);
		if (binary)
		{
			using EraBinaryDataWriter writer = new(fs);
			evaluator.SaveToStreamBinary(writer, "incoming save");
		}
		else
		{
			using EraDataWriter writer = new(fs);
			evaluator.SaveToStream(writer, "incoming save");
		}
		return path;
	}

	private void AddSaveKey(HashSet<string> keySet, string key)
	{
		keySet.Add(key);
		saveKeys.Add(key);
	}

	private void AddGlobalKey(HashSet<string> keySet, string key)
	{
		keySet.Add(key);
		globalKeys.Add(key);
	}

	private void AddStaticKey(HashSet<string> keySet, string key)
	{
		keySet.Add(key);
		staticKeys.Add(key);
	}

	/// <summary>失败保全用例的共享夹具:登记三把普通档键、放入哨兵值并返回守卫。</summary>
	private EMDataGuard SaveGuard(VariableData data, string mapKey, string xmlKey, string dtKey)
	{
		AddSaveKey(GlobalStatic.ConstantData.SaveMaps, mapKey);
		AddSaveKey(GlobalStatic.ConstantData.SaveXmls, xmlKey);
		AddSaveKey(GlobalStatic.ConstantData.SaveDTs, dtKey);
		return new EMDataGuard(data, mapKey, xmlKey, dtKey);
	}

	/// <summary>同上,针对 global.sav 组。</summary>
	private EMDataGuard GlobalGuard(VariableData data, string mapKey, string xmlKey, string dtKey)
	{
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveMaps, mapKey);
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveXmls, xmlKey);
		AddGlobalKey(GlobalStatic.ConstantData.GlobalSaveDTs, dtKey);
		return new EMDataGuard(data, mapKey, xmlKey, dtKey);
	}

	private string NewSavePath()
	{
		string directory = GameRootScope.NewTempDirectory("em-load-scope");
		string path = Path.Combine(directory, "save00.sav");
		tempFiles.Add(path);
		return path;
	}

	/// <summary>失败保全用例的共用夹具:记下三只字典与三类实体的引用并放入哨兵值,失败后一次核对
	/// 「实例与内容都不变」。</summary>
	private sealed class EMDataGuard
	{
		private readonly VariableData data;
		private readonly Dictionary<string, Dictionary<string, string>> maps;
		private readonly Dictionary<string, XmlDocument> xmls;
		private readonly Dictionary<string, DataTable> tables;
		private readonly string mapKey;
		private readonly string xmlKey;
		private readonly string dtKey;
		private readonly Dictionary<string, string> map;
		private readonly XmlDocument xml;
		private readonly DataTable table;

		public EMDataGuard(VariableData data, string mapKey, string xmlKey, string dtKey)
		{
			this.data = data;
			this.mapKey = mapKey;
			this.xmlKey = xmlKey;
			this.dtKey = dtKey;
			maps = data.DataStringMaps;
			xmls = data.DataXmlDocument;
			tables = data.DataDataTables;
			map = new Dictionary<string, string> { ["k"] = "current" };
			xml = new XmlDocument();
			table = new DataTable();
			table.Columns.Add("C", typeof(long));
			table.Rows.Add(1L);
			data.DataStringMaps[mapKey] = map;
			data.DataXmlDocument[xmlKey] = xml;
			data.DataDataTables[dtKey] = table;
		}

		public void AssertPreserved()
		{
			Assert.Same(maps, data.DataStringMaps);
			Assert.Same(xmls, data.DataXmlDocument);
			Assert.Same(tables, data.DataDataTables);
			Assert.Same(map, data.DataStringMaps[mapKey]);
			Assert.Equal("current", data.DataStringMaps[mapKey]["k"]);
			Assert.Same(xml, data.DataXmlDocument[xmlKey]);
			Assert.Same(table, data.DataDataTables[dtKey]);
			// 表里留一行:旧实现失败时会在读取前 Clear,只比实例认不出这种破坏
			Assert.Single(table.Columns);
			Assert.Single(table.Rows);
		}
	}

	/// <summary>在独立的变量实例上装载，退出时恢复测试程序集共享的评价器。</summary>
	private sealed class IsolatedEvaluator : IDisposable
	{
		private readonly VariableEvaluator previousEvaluator;
		private readonly VariableData previousData;

		public VariableEvaluator Evaluator { get; }
		public VariableData Data => Evaluator.VariableData;

		public IsolatedEvaluator()
		{
			previousEvaluator = GlobalStatic.VEvaluator;
			previousData = GlobalStatic.VariableData;
			Evaluator = new VariableEvaluator(GlobalStatic.GameBaseData, GlobalStatic.ConstantData);
			GlobalStatic.VEvaluator = Evaluator;
		}

		public void Dispose()
		{
			GlobalStatic.VEvaluator = previousEvaluator;
			GlobalStatic.VariableData = previousData;
			Evaluator.Dispose();
		}
	}
}
