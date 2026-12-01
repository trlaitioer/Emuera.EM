using MinorShift.Emuera.Runtime.Utils.PathUtils;
using Xunit;

namespace Emuera.Tests.Runtime.Utils.PathUtils;

/// <summary>文件枚举的搜索选项、显示名和 ERB 优先顺序。</summary>
public class FileEnumerationTests
{
	[Theory]
	[InlineData(false, false)]
	[InlineData(false, true)]
	[InlineData(true, false)]
	[InlineData(true, true)]
	public void Enumerate_AppliesRecursionAndSortingIndependently(bool recursive, bool sortByName)
	{
		string root = GameRootScope.NewTempDirectory("enumerate-options");
		WriteFiles(root, "z.ERB", "_a.erb", "a.erb");
		WriteFiles(Path.Combine(root, "z"), "z.erb", "a.erb");
		WriteFiles(Path.Combine(root, "_a"), "first.erb");

		IEnumerable<string> subdirectories = recursive ? Directory.GetDirectories(root) : [];
		if (sortByName)
		{
			subdirectories = subdirectories.Order();
		}
		string[] expectedPaths = [.. ExpectedFilesIn(root), .. subdirectories.SelectMany(ExpectedFilesIn)];

		var files = FileEnumeration.Enumerate(root, root, "*.ERB", new(recursive, sortByName));

		Assert.Equal(expectedPaths, files.Select(file => file.Value));
		Assert.Equal(expectedPaths.Select(path => Path.GetRelativePath(root, path)), files.Select(file => file.Key));

		IEnumerable<string> ExpectedFilesIn(string directory)
		{
			string[] paths = Directory.GetFiles(directory, "*.ERB");
			return sortByName ? paths.Order() : paths;
		}
	}

	[Theory]
	[InlineData("erb", "erb", "test.erb")]
	[InlineData(@"erb\sub", "erb", @"sub\test.erb")]
	[InlineData(@"erb\MiXeD", "ERB", @"MiXeD\test.erb")]
	public void Enumerate_UsesRelativeDisplayNames(string directoryName, string displayRootName, string expectedName)
	{
		string root = GameRootScope.NewTempDirectory("enumerate-display-name");
		string directory = Path.Combine(root, directoryName);
		WriteFiles(directory, "test.erb");

		var file = Assert.Single(FileEnumeration.Enumerate(directory, Path.Combine(root, displayRootName), "*.ERB", new(false, false)));

		Assert.Equal(expectedName, file.Key);
		Assert.Equal(Path.Combine(directory, "test.erb"), file.Value);
	}

	[Fact]
	public void Enumerate_KeepsTheFullPrefixForASiblingDirectory()
	{
		string root = GameRootScope.NewTempDirectory("enumerate-sibling");
		string sibling = Path.Combine(root, "erB2");
		WriteFiles(sibling, "test.erb");
		string fullPath = Path.Combine(sibling, "test.erb");

		var file = Assert.Single(FileEnumeration.Enumerate(sibling, Path.Combine(root, "erb"), "*.ERB", new(false, false)));

		Assert.Equal(fullPath, file.Key);
		Assert.Equal(fullPath, file.Value);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Enumerate_PrioritizesHashDirectoriesEvenWithoutRecursion(bool recursive)
	{
		string root = GameRootScope.NewTempDirectory("enumerate-hash");
		WriteFiles(root, "root#.erb");
		WriteFiles(Path.Combine(root, "priority#"), "b.erb", "a.erb");
		WriteFiles(Path.Combine(root, "priority#", "child"), "nested.erb");
		WriteFiles(Path.Combine(root, "ordinary"), "other.erb");
		string[] expected = recursive
			? [@"priority#\a.erb", @"priority#\b.erb", @"priority#\child\nested.erb", "root#.erb", @"ordinary\other.erb"]
			: [@"priority#\a.erb", @"priority#\b.erb", "root#.erb"];

		var files = FileEnumeration.Enumerate(root, root, "*.ERB", new(recursive, SortByName: true, PrioritizeHashDirectories: true));

		Assert.Equal(expected, files.Select(file => file.Key));
	}

	[Fact]
	public void Enumerate_UsesTheFirstOccurrenceOfEachFullPathInNestedHashDirectories()
	{
		string root = GameRootScope.NewTempDirectory("enumerate-nested-hash");
		WriteFiles(root, "same.erb");
		WriteFiles(Path.Combine(root, "outer#"), "same.erb");
		WriteFiles(Path.Combine(root, "outer#", "inner#"), "same.erb");
		string[] expectedNames = [@"outer#\same.erb", @"outer#\inner#\same.erb", "same.erb"];

		var files = FileEnumeration.Enumerate(root, root, "*.ERB", new(true, true, PrioritizeHashDirectories: true));

		Assert.Equal(expectedNames, files.Select(file => file.Key));
		Assert.Equal(expectedNames.Select(name => Path.Combine(root, name)), files.Select(file => file.Value));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Enumerate_AppliesSortOptionAcrossHashDirectories(bool sortByName)
	{
		string root = GameRootScope.NewTempDirectory("enumerate-hash-order");
		WriteFiles(Path.Combine(root, "a#"), "test.erb");
		WriteFiles(Path.Combine(root, "_z#"), "test.erb");
		WriteFiles(root, "ordinary.erb");
		string[] priorityDirectories = Directory.GetDirectories(root, "*#*");
		IEnumerable<string> expectedDirectories = sortByName ? priorityDirectories.Order() : priorityDirectories;
		string[] expectedPaths = [.. expectedDirectories.Select(directory => Path.Combine(directory, "test.erb")), Path.Combine(root, "ordinary.erb")];

		var files = FileEnumeration.Enumerate(root, root, "*.ERB", new(false, sortByName, PrioritizeHashDirectories: true));

		Assert.Equal(expectedPaths, files.Select(file => file.Value));
	}

	private static void WriteFiles(string directory, params string[] filenames)
	{
		Directory.CreateDirectory(directory);
		foreach (string filename in filenames)
		{
			File.WriteAllText(Path.Combine(directory, filename), "");
		}
	}
}
