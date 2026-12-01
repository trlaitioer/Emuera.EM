using System;
using System.Collections.Generic;
using System.IO;

namespace MinorShift.Emuera.Runtime.Utils.PathUtils;

internal readonly record struct FileEnumerationOptions(bool Recursive, bool SortByName, bool PrioritizeHashDirectories = false);

internal static class FileEnumeration
{
	/// <summary>Returns display names relative to <paramref name="displayRoot"/> and full file paths.</summary>
	public static List<KeyValuePair<string, string>> Enumerate(string directory, string displayRoot, string pattern, FileEnumerationOptions options)
	{
		PurePath scanDirectory = PurePath.From(directory);
		PurePath nameRoot = PurePath.From(displayRoot);
		List<KeyValuePair<string, string>> files = [];
		AppendFiles(files, scanDirectory, nameRoot, pattern, options);
		if (!options.PrioritizeHashDirectories)
		{
			return files;
		}

		// Even with recursion disabled, load files directly inside top-level # directories first.
		SearchOption search = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
		string[] priorityDirectories = Directory.GetDirectories(scanDirectory.ToString(), "*#*", search);
		if (options.SortByName)
		{
			Array.Sort(priorityDirectories);
		}

		List<KeyValuePair<string, string>> prioritized = [];
		foreach (string priorityDirectory in priorityDirectories)
		{
			AppendFiles(prioritized, PurePath.From(priorityDirectory), nameRoot, pattern, options);
		}

		// Nested # directories can enumerate the same file through multiple priority roots.
		HashSet<string> seenPaths = new(StringComparer.Ordinal);
		prioritized.RemoveAll(file => !seenPaths.Add(file.Value));

		foreach (KeyValuePair<string, string> file in files)
		{
			if (seenPaths.Add(file.Value))
			{
				prioritized.Add(file);
			}
		}

		return prioritized;
	}

	private static void AppendFiles(List<KeyValuePair<string, string>> files, PurePath directory, PurePath displayRoot, string pattern, FileEnumerationOptions options)
	{
		PurePath? prefix = null;
		if (!directory.Equals(displayRoot))
		{
			prefix = directory.TryRelativeTo(displayRoot, out PurePath? relative) ? relative : directory;
		}

		string[] paths = Directory.GetFiles(directory.ToString(), pattern, SearchOption.TopDirectoryOnly);
		if (options.SortByName)
		{
			Array.Sort(paths);
		}

		bool absoluteDirectory = directory.IsFullyQualified;
		foreach (string path in paths)
		{
			if (Path.GetExtension(path).Length > 4)
			{
				continue;
			}

			string name = Path.GetFileName(path);
			string displayName = prefix is null ? name : prefix.Combine(name).ToString();
			files.Add(new(displayName, absoluteDirectory ? path : Path.GetFullPath(path)));
		}

		if (!options.Recursive)
		{
			return;
		}

		string[] subdirectories = Directory.GetDirectories(directory.ToString(), "*", SearchOption.TopDirectoryOnly);
		if (options.SortByName)
		{
			Array.Sort(subdirectories);
		}

		foreach (string subdirectory in subdirectories)
		{
			AppendFiles(files, PurePath.From(subdirectory), displayRoot, pattern, options);
		}
	}
}
