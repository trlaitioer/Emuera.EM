using MinorShift.Emuera.Runtime.Script.Data;
using MinorShift.Emuera.Runtime.Utils;
using Xunit;

namespace Emuera.Tests.Runtime.Script.Data;

/// <summary>验证 GAMEBASE.CSV 预读后实际装载的游戏信息。</summary>
public class GameBaseTests
{
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task LoadGameBaseCsv_ReadsUtf8WithoutBomFromReadOnlyOrSharedFile(bool readOnly)
	{
		string directory = GameRootScope.NewTempDirectory("gamebase");
		string path = Path.Combine(directory, "GAMEBASE.CSV");
		File.WriteAllText(path, "タイトル,テスト\r\nコード,1234\r\n", EncodingHandler.UTF8Encoding);
		using var editor = readOnly ? null : File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
		if (readOnly)
		{
			File.SetAttributes(path, FileAttributes.ReadOnly);
		}
		try
		{
			await Preload.LoadNonErbFiles(directory);
			var game = new GameBase();

			Assert.True(game.LoadGameBaseCsv(path));
			Assert.Equal("テスト", game.ScriptTitle);
			Assert.Equal(1234, game.ScriptUniqueCode);
		}
		finally
		{
			if (readOnly)
			{
				File.SetAttributes(path, FileAttributes.Normal);
			}
		}
	}
}
