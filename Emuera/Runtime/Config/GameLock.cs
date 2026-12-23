using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace MinorShift.Emuera.Runtime.Config;

internal sealed class GameLockException(Exception cause) : IOException(cause.Message, cause);

/// <summary>
/// Byte zero serializes admission and commits. Byte one protects only slot probes and registration.
/// Each running instance holds one byte in the range
/// corresponding to its effective save directory. Windows releases all locks on process exit.
/// The file contains no data, and its presence alone never indicates a running game.
/// </summary>
internal sealed class GameLock : IDisposable
{
	private const long Range = 1L << 32;
	private const long Admission = 0;
	private const long Slots = 1;
	private const long Root = 2;
	private const long Sav = Root + Range;
	private const int LockViolation = 33;
	private const int StartupTimeoutMs = 10000;
	private const int ResizeTimeoutMs = 50;
	private readonly FileStream gate;
	private static Session? current;

	private static FileStream Open() => new(Path.Combine(Program.GameRoot.FullName, ".emuera.lock"),
		FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);

	internal GameLock(bool wait = true)
	{
		try
		{
			gate = Open();
			int timeoutMs = wait ? StartupTimeoutMs : 0;
			Acquire(gate, Admission, timeoutMs);
			(OtherRoot, OtherSav) = InspectSessions(gate, timeoutMs);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			gate?.Dispose();
			throw new GameLockException(ex);
		}
		catch
		{
			gate?.Dispose();
			throw;
		}
	}

	private bool OtherRoot { get; }
	private bool OtherSav { get; }
	internal bool Exclusive => !OtherRoot && !OtherSav;
	internal bool CanWrite => gate.CanWrite && Exclusive && !Program.AnalysisMode;

	internal bool CanJoin(bool useSaveFolder) => useSaveFolder ? !OtherRoot : !OtherSav;

	internal Session Join(bool useSaveFolder)
	{
		if (!gate.CanWrite || current != null || !CanJoin(useSaveFolder))
		{
			throw new InvalidOperationException();
		}

		return current = new Session(useSaveFolder);
	}

	internal sealed class Session : IDisposable
	{
		private readonly FileStream handle = Open();
		internal long Slot { get; }

		internal bool IsSoleInstance() => InspectSessions(handle, ResizeTimeoutMs) == (false, false);

		internal Session(bool useSaveFolder)
		{
			try
			{
				Acquire(handle, Slots, StartupTimeoutMs);
				long start = useSaveFolder ? Sav : Root;
				for (long slot = start; slot < start + Range; slot++)
				{
					if (TryLock(handle, slot, 1))
					{
						Slot = slot;
						handle.Unlock(Slots, 1);
						return;
					}
				}

				throw new IOException(handle.Name);
			}
			catch
			{
				handle.Dispose();
				throw;
			}
		}

		public void Dispose()
		{
			handle.Dispose();
			if (current == this)
			{
				current = null;
			}
		}
	}

	// A resize needs to know whether another session is running, even if a new process
	// is reading settings under the admission lock. This check never authorizes a write.
	internal static bool IsSoleInstance()
	{
		if (Program.AnalysisMode || current == null)
		{
			return false;
		}

		try
		{
			return current.IsSoleInstance();
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}

	// Range probes take exclusive locks themselves. Serialize them with slot registration
	// so concurrent probes cannot look like occupants. No file I/O or UI runs under Slots.
	private static (bool Root, bool Sav) InspectSessions(FileStream file, int timeoutMs)
	{
		Acquire(file, Slots, timeoutMs);
		try
		{
			return (Occupied(file, Root), Occupied(file, Sav));
		}
		finally
		{
			file.Unlock(Slots, 1);
		}
	}

	private static bool Occupied(FileStream file, long start)
	{
		long own = current?.Slot ?? 0;
		if (own < start || own >= start + Range)
		{
			return !Free(file, start, Range);
		}

		return !Free(file, start, own - start) || !Free(file, own + 1, start + Range - own - 1);
	}

	private static bool Free(FileStream file, long start, long length)
	{
		if (length == 0)
		{
			return true;
		}

		if (!TryLock(file, start, length))
		{
			return false;
		}

		file.Unlock(start, length);
		return true;
	}

	private static void Acquire(FileStream file, long position, int timeoutMs)
	{
		Stopwatch timer = Stopwatch.StartNew();
		while (!TryLock(file, position, 1))
		{
			if (timer.ElapsedMilliseconds >= timeoutMs)
			{
				throw new IOException(file.Name);
			}

			Thread.Sleep(position == Admission ? 20 : 1);
		}
	}

	private static bool TryLock(FileStream file, long start, long length)
	{
		try
		{
			file.Lock(start, length);
			return true;
		}
		catch (IOException ex) when ((ex.HResult & 0xffff) == LockViolation)
		{
			return false;
		}
	}

	internal static bool Writable => TryEdit(null);

	// Keep admission blocked until the in-memory edit has completed.
	internal static bool TryEdit(Action? edit)
	{
		try
		{
			using GameLock access = new(wait: false);
			if (!access.CanWrite)
			{
				return false;
			}

			edit?.Invoke();
			return true;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}

	public void Dispose() => gate.Dispose();
}
