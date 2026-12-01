using MinorShift.Emuera.Sub;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

/// <summary>
/// EraStreamReader 从调用方提供的行读取内容、显示名和行号。
/// </summary>
public class EraStreamReaderTests
{
	[Fact]
	public void OpenLines_ReadsSuppliedLinesWithTheDisplayNameAndLineNumbers()
	{
		using EraStreamReader reader = new(false);
		reader.OpenLines(@"sub\sample.erb", ["first", "second"]);

		Assert.Equal(@"sub\sample.erb", reader.Filename);
		Assert.Equal("first", reader.ReadLine());
		Assert.Equal(0, reader.LineNo);
		Assert.Equal("second", reader.ReadLine());
		Assert.Equal(1, reader.LineNo);
		Assert.Null(reader.ReadLine());
	}
}
