using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MinorShift.Emuera.Runtime.Utils;

public static class EncodingHandler
{
	public static readonly Encoding UTF8Encoding = new UTF8Encoding(false, true);
	public static readonly Encoding shiftjisEncoding = GetEncoding(932);
	public static readonly Encoding UTF8BOMEncoding = new UTF8Encoding(true, true);

	internal static IEnumerable<string> ReadLines(string path)
	{
		using FileStream file = OpenForReading(path);
		foreach (string line in ReadLines(file))
		{
			yield return line;
		}
	}

	internal static IEnumerable<string> ReadLines(Stream file)
	{
		using StreamReader reader = new(file, DetectFileEncoding(file), leaveOpen: true);
		while (reader.ReadLine() is string line)
		{
			yield return line;
		}
	}

	// A shared editor handle is fine. Exclusive locks must surface as I/O failures.
	internal static FileStream OpenForReading(string path) => File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

	private static Encoding DetectFileEncoding(Stream file)
	{
		Span<byte> prefix = stackalloc byte[3];
		bool hasUtf8Bom = file.ReadAtLeast(prefix, prefix.Length, throwOnEndOfStream: false) == prefix.Length
			&& prefix.SequenceEqual(UTF8BOMEncoding.Preamble);
		file.Position = 0;

		// Keep strict UTF-8 for a declared BOM, even if the body contains invalid bytes.
		return hasUtf8Bom ? UTF8BOMEncoding : DetectEncoding(file);
	}

	public static Encoding DetectEncoding(string filePath)
	{
		try
		{
			using FileStream file = OpenForReading(filePath);
			return DetectFileEncoding(file);
		}
		catch
		{
			return shiftjisEncoding;
		}
	}

	public static Encoding DetectEncoding(Stream stream)
	{
		long pos = stream.Position;
		try
		{
			using StreamReader sr = new(stream, UTF8Encoding, true, -1, true);
			sr.Peek();
			if (!UTF8Encoding.Equals(sr.CurrentEncoding))
			{
				stream.Seek(pos, SeekOrigin.Begin);
				return sr.CurrentEncoding;
			}

			sr.ReadToEnd();
			sr.Dispose();
			stream.Seek(pos, SeekOrigin.Begin);
			return UTF8Encoding;
		}
		catch
		{
			stream.Seek(pos, SeekOrigin.Begin);
			return shiftjisEncoding;
		}
	}

	public static Encoding GetEncoding(int codePage)
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		return Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
	}
}
