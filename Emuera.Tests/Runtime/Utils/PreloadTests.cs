using MinorShift.Emuera.Runtime.Utils;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

/// <summary>预读缓存查找及分析模式的补读策略。</summary>
public class PreloadTests
{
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
		await Preload.Load(path);

		Assert.False(Preload.TryGetFileLines(path, out string[]? lines));
		Assert.Null(lines);

		File.WriteAllText(path, "replacement");
		await Preload.LoadMissingFiles([path]);

		Assert.False(Preload.TryGetFileLines(path, out _));
	}

	[Fact]
	public async Task TryGetFileLines_WithAnEmptyFile_ReturnsAnEmptyArray()
	{
		string path = Path.Combine(GameRootScope.NewTempDirectory("empty-preload"), "empty.erb");
		File.WriteAllText(path, "");
		await Preload.Load(path);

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
		await Preload.Load(erbRoot);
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
