using MinorShift.Emuera;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

/// <summary>预读缓存查找及分析模式的补读策略。</summary>
public class PreloadTests
{
	[Theory]
	[InlineData(65001, false)]
	[InlineData(65001, true)]
	[InlineData(932, false)]
	public void Load_ReadOnlyFilePreservesEncoding(int codePage, bool bom)
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("readonly"), "test.erb");
		var encoding = bom ? EncodingHandler.UTF8BOMEncoding : codePage == 932 ? EncodingHandler.shiftjisEncoding : EncodingHandler.UTF8Encoding;
		File.WriteAllText(path, "日本語\r\nあ\n", encoding);
		File.SetAttributes(path, FileAttributes.ReadOnly);
		try
		{
			Preload.LoadFiles([path]);
			Assert.True(Preload.TryGetFileLines(path, out var lines));
			Assert.Equal(["日本語", "あ"], lines);
		}
		finally
		{
			File.SetAttributes(path, FileAttributes.Normal);
		}
	}

	[Theory]
	[InlineData(FileAccess.Read, FileShare.Read)]
	[InlineData(FileAccess.ReadWrite, FileShare.ReadWrite)]
	public void Load_WhenEditorSharesRead_DetectsShiftJis(FileAccess access, FileShare share)
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("shared"), "test.erb");
		File.WriteAllText(path, "あ", EncodingHandler.shiftjisEncoding);
		using var editor = File.Open(path, FileMode.Open, access, share);
		var diagnostics = new ParserDiagnostics();
		using (ParserMediator.Capture(diagnostics))
		{
			Preload.LoadFiles([path]);
		}

		Assert.Empty(diagnostics.Diagnostics);
		Assert.True(Preload.TryGetFileLines(path, out var lines));
		Assert.Equal("あ", Assert.Single(lines));
	}

	[Fact]
	public async Task LoadDirectory_OnlyPreloadsNonErbFilesRecursively()
	{
		string root = GameRootScope.NewTempDirectory("non-erb");
		string sub = Directory.CreateDirectory(Path.Combine(root, "sub")).FullName;
		string[] paths = ["test.CSV", "test.erh", "test.Erd", "test.als"];
		foreach (string name in paths)
		{
			File.WriteAllText(Path.Combine(sub, name), name);
		}
		string excluded = Path.Combine(sub, "skip.ERB");
		File.WriteAllText(excluded, "skip");
		using var held = File.Open(excluded, FileMode.Open, FileAccess.Read, FileShare.None);

		await Preload.LoadNonErbFiles(root);

		Assert.False(Preload.TryGetCachedFile(excluded, out _));
		foreach (string name in paths)
		{
			Assert.True(Preload.TryGetFileLines(Path.Combine(sub, name), out var lines));
			Assert.Equal(name, Assert.Single(lines));
		}
	}

	[Fact]
	public void TryGetFileLines_WithoutAPreload_ReturnsFalse()
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("not-preloaded"), "test.erb");
		File.WriteAllText(path, "test");

		Assert.False(Preload.TryGetFileLines(path, out string[]? lines));
		Assert.Null(lines);
	}

	[Fact]
	public async Task TryGetFileLines_WithInvalidUtf8Bom_ReturnsFalse()
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("bad-preload"), "bad.erb");
		// UTF-8 BOM 后跟非法字节，严格解码失败。
		File.WriteAllBytes(path, [0xEF, 0xBB, 0xBF, 0x41, 0xFF, 0xFE, 0x42]);
		Preload.LoadFiles([path]);

		Assert.False(Preload.TryGetFileLines(path, out string[]? lines));
		Assert.Null(lines);

		File.WriteAllText(path, "replacement");
		await Preload.LoadMissingFiles([path]);

		Assert.False(Preload.TryGetFileLines(path, out _));
	}

	[Fact]
	public void TryGetFileLines_WithAnEmptyFile_ReturnsAnEmptyArray()
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("empty-preload"), "empty.erb");
		File.WriteAllText(path, "");
		Preload.LoadFiles([path]);

		Assert.True(Preload.TryGetFileLines(path, out string[]? lines));
		Assert.Empty(lines);
	}

	[Fact]
	public async Task LoadMissingFiles_ReadsExternalFilesAndLeavesCachedFilesAsTheyWere()
	{
		string root = GameRootScope.NewTempDirectory("analysis-preload");
		string erbRoot = Directory.CreateDirectory(Path.Combine(root, "game", "erb")).FullName;
		string cached = Path.Combine(erbRoot, "cached.erb");
		string external = Path.Combine(root, "external.erb");
		File.WriteAllText(cached, "cached line");
		File.WriteAllText(external, "外部の行");
		Preload.LoadFiles([cached]);
		File.WriteAllText(cached, "updated line");
		string missing = Path.Combine(root, "missing.erb");
		string externalAlias = Path.Combine(root, ".", "external.erb");

		await Preload.LoadMissingFiles([missing, externalAlias, cached]);

		Assert.False(Preload.TryGetFileLines(missing, out _));
		Assert.True(Preload.TryGetFileLines(external.ToUpperInvariant(), out string[]? externalLines));
		Assert.Equal("外部の行", Assert.Single(externalLines));
		Assert.True(Preload.TryGetFileLines(cached, out string[]? cachedLines));
		Assert.Equal("cached line", Assert.Single(cachedLines));
	}
}
