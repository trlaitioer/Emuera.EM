using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using TrMessageBox = MinorShift.Emuera.Runtime.Utils.EvilMask.Lang.MessageBox;

namespace MinorShift.Emuera.Runtime.Config;

internal static partial class SaveMigrationFiles
{
	internal static SaveMigrationResult Cleanup(List<string> sources, string destination)
	{
		List<string> leftovers = [];
		SaveMigrationResult result = new(true, true, null, leftovers);
		foreach (string source in sources)
		{
			string target = Path.Combine(destination, Path.GetFileName(source));
			try
			{
				DeleteOriginalIfIdentical(source, target);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				// A sharing violation can deny DELETE before we even compared the files.
				try
				{
					RejectLink(source);
					VerifyCopy(source, target);
					leftovers.Add(source);
				}
				catch (Exception verification) when (verification is IOException or UnauthorizedAccessException)
				{
					result.Unverified.Add(source);
				}
			}
		}

		return result;
	}

	internal static List<string> FindSaves(string root)
	{
		List<string> sources = [];
		foreach (string path in Directory.EnumerateFiles(root, "*.sav"))
		{
			string name = Path.GetFileName(path);
			if (name.Equals("global.sav", StringComparison.OrdinalIgnoreCase))
			{
				sources.Insert(0, path);
			}
			else if (name.StartsWith("save", StringComparison.OrdinalIgnoreCase))
			{
				sources.Add(path);
			}
		}

		return sources;
	}

	internal static void CopyAll(List<string> sources, string destination)
	{
		// A junction back to the game root or a link to an original cannot serve as an independent copy.
		RejectLink(destination);
		List<(string Source, string Target)> missing = [];
		foreach (string source in sources)
		{
			string target = Path.Combine(destination, Path.GetFileName(source));
			if (File.Exists(target))
			{
				VerifyCopy(source, target);
			}
			else
			{
				missing.Add((source, target));
			}
		}

		foreach ((string source, string target) in missing)
		{
			using FileStream input = File.OpenRead(source);
			string temporary = Path.Combine(destination, Guid.NewGuid().ToString("N") + ".tmp");
			FileStream output = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
			try
			{
				using (output)
				{
					input.CopyTo(output);
				}

				File.Move(temporary, target);
			}
			catch
			{
				File.Delete(temporary);
				throw;
			}
		}
	}

	private static void RejectLink(string path)
	{
		if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
		{
			throw new IOException(path + Environment.NewLine + TrMessageBox.SaveMigrationLink.Text);
		}
	}

	private static FileStream OpenCopy(string target)
	{
		RejectLink(target);
		return File.OpenRead(target);
	}

	private static void VerifyCopy(string source, string target)
	{
		using FileStream original = File.OpenRead(source);
		using FileStream copy = OpenCopy(target);
		EnsureIdentical(original, copy);
	}

	private static void EnsureIdentical(FileStream original, FileStream copy)
	{
		if (original.Length != copy.Length || !EqualContents(original, copy))
		{
			throw new IOException(copy.Name + Environment.NewLine + TrMessageBox.SaveMigrationConflict.Text);
		}
	}

	// Keep the checked handles open through disposition. Deleting by name could remove a newer
	// save published at the same path. Do not follow a source link to mark its target for deletion.
	internal static void DeleteOriginalIfIdentical(string source, string target)
	{
		const uint readAndDelete = 0x80000000 | 0x00010000;
		const uint openReparsePoint = 0x00200000;
		const int fileDispositionInfo = 4;

		RejectLink(source);
		using FileStream copy = OpenCopy(target);
		using SafeFileHandle handle = CreateFileW(source, readAndDelete, FileShare.Read, 0, FileMode.Open, openReparsePoint, 0);
		if (handle.IsInvalid)
		{
			throw new IOException(new Win32Exception(Marshal.GetLastPInvokeError()).Message);
		}

		using FileStream original = new(handle, FileAccess.Read);
		EnsureIdentical(original, copy);
		byte deleteFile = 1;
		if (SetFileInformationByHandle(handle, fileDispositionInfo, in deleteFile, sizeof(byte)) == 0)
		{
			throw new IOException(new Win32Exception(Marshal.GetLastPInvokeError()).Message);
		}
	}

	[LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
	private static partial SafeFileHandle CreateFileW(string path, uint access, FileShare share, nint security, FileMode mode, uint flags, nint template);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial int SetFileInformationByHandle(SafeFileHandle handle, int infoClass, in byte disposition, uint size);

	private static bool EqualContents(Stream original, Stream copy)
	{
		Span<byte> left = stackalloc byte[8192];
		Span<byte> right = stackalloc byte[8192];
		int count;
		while ((count = original.ReadAtLeast(left, left.Length, throwOnEndOfStream: false)) > 0)
		{
			copy.ReadExactly(right[..count]);
			if (!left[..count].SequenceEqual(right[..count]))
			{
				return false;
			}
		}

		return true;
	}
}
