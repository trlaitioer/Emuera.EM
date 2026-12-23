using MinorShift.Emuera.Runtime.Utils;
using MinorShift.Emuera.Sub;
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace MinorShift.Emuera.Runtime.Config;

// Config files are small. Compare their contents, including changes that preserve both length and timestamp.
internal readonly struct ConfigVersion
{
	private readonly string? path;
	private readonly byte[]? bytes;

	private ConfigVersion(string path, byte[] bytes)
	{
		this.path = path;
		this.bytes = bytes;
	}

	internal static ConfigVersion Read(string path)
	{
		try
		{
			using FileStream file = EncodingHandler.OpenForReading(path);
			long length = file.Length;
			if (length > Array.MaxLength)
			{
				throw new IOException(path);
			}

			byte[] contents = new byte[(int)length];
			file.ReadExactly(contents);
			if (file.ReadByte() != -1)
			{
				throw new IOException(path);
			}

			return new(path, contents);
		}
		catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
		{
			return default;
		}
	}

	internal bool Exists => bytes != null;

	internal MemoryStream OpenRead() => new(bytes ?? [], writable: false);

	// Parse exactly the bytes used by the optimistic write check.
	internal bool OpenConfig(EraStreamReader reader, string file)
	{
		if (!Exists)
		{
			return false;
		}

		try
		{
			using MemoryStream stream = OpenRead();
			reader.OpenLines(Path.GetFileName(file), EncodingHandler.ReadLines(stream).ToArray());
			return true;
		}
		catch (DecoderFallbackException)
		{
			return false;
		}
	}

	// Publish the version we actually wrote. A failed read after replacement must not be
	// mistaken for a failed commit, especially when clearing a migration marker.
	internal ConfigVersion Write(GameLock access, string path, byte[] contents)
	{
		if (!access.CanWrite || !Matches(path))
		{
			throw new IOException(path);
		}

		TempFileWriter.Write(path, stream => stream.Write(contents));
		return new(path, contents);
	}

	internal bool Matches(string file)
	{
		ConfigVersion disk = Read(file);
		if (disk.bytes == null)
		{
			return path != file;
		}

		return path == file && bytes != null && bytes.AsSpan().SequenceEqual(disk.bytes);
	}
}
