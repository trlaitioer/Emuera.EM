using System.Text;
using MinorShift.Emuera.GameView;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;

namespace Emuera.Tests.UI.Game;

/// <summary>检查重载报告的编辑器定位及日志保留规则。</summary>
public class ReloadOutputTests
{
	[Fact]
	public void MultilineMessagesDoNotShiftSourceLocations()
	{
		var output = new ReloadOutput();
		var position = new ScriptPosition("error.erb", 1);
		output.Begin("loading");
		output.Write("first\r\nsecond\nthird");
		output.Write("diagnostic", position);
		output.Finish("failed", 500);
		Assert.Equal("diagnostic", output.Lines[4]);
		Assert.Equal(position, output.PositionAt(4));
		Assert.Null(output.PositionAt(3));
		output.Begin("retry");
		Assert.Null(output.PositionAt(4));
	}

	[Fact]
	public void LogEvictsWholeReportsAndKeepsOversizedLatestReport()
	{
		var output = new ReloadOutput();
		output.Begin("old");
		output.Write("old diagnostic");
		output.Finish("old result", 4);
		output.Begin("new");
		output.Write("first");
		output.Write("second");
		output.Write("third");
		output.Finish("new result", 4);
		var log = new StringBuilder("game");
		output.AppendTo(log);
		Assert.Equal(["game", "new", "first", "second", "third", "new result"],
			log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
	}
}
