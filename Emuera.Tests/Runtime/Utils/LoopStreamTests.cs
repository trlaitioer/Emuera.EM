using NAudio.Extras;
using NAudio.Wave;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

/// <summary>验证 LoopStream 在无数据、短读和跨流末尾时的读取行为。</summary>
public class LoopStreamTests
{
	[Fact]
	public void Read_EmptyStream_ReturnsZero()
	{
		using LoopStream loop = new(new LimitedWaveStream([]));

		Assert.Equal(0, loop.Read(new byte[1], 0, 1));
	}

	[Fact]
	public void Read_StartingAtEnd_RewindsAndFillsBuffer()
	{
		using LoopStream loop = new(new LimitedWaveStream([7])) { Position = 1 };
		byte[] buffer = new byte[3];

		Assert.Equal(3, loop.Read(buffer.AsSpan()));
		Assert.Equal(new byte[] { 7, 7, 7 }, buffer);
	}

	[Fact]
	public void Read_NoDataAfterRewind_ReturnsBytesAlreadyRead()
	{
		using LoopStream loop = new(new LimitedWaveStream([1, 2], readableBytes: 2));
		byte[] buffer = [0, 0, 9, 9];

		Assert.Equal(2, loop.Read(buffer.AsSpan()));
		Assert.Equal(new byte[] { 1, 2, 9, 9 }, buffer);
	}

	[Theory]
	[InlineData(1)]
	[InlineData(3)]
	public void Read_AcrossEnd_PreservesByteOrderAndFillsBuffer(int maxReadSize)
	{
		using LoopStream loop = new(new LimitedWaveStream([1, 2, 3], maxReadSize));
		byte[] buffer = new byte[8];

		Assert.Equal(8, loop.Read(buffer, 0, buffer.Length));
		Assert.Equal(new byte[] { 1, 2, 3, 1, 2, 3, 1, 2 }, buffer);
	}

	// 限制底层读取次数，避免回归时挂起整个测试进程。
	private sealed class LimitedWaveStream(byte[] data, int maxReadSize = int.MaxValue, int readableBytes = int.MaxValue)
		: RawSourceWaveStream(new MemoryStream(data), new WaveFormat(8000, 8, 1))
	{
		private int reads;

		public override int Read(Span<byte> buffer)
		{
			if (++reads > 32)
			{
				throw new InvalidOperationException("LoopStream 超过读取次数上限");
			}

			int count = Math.Min(buffer.Length, Math.Min(maxReadSize, readableBytes));
			int read = base.Read(buffer[..count]);
			readableBytes -= read;
			return read;
		}
	}
}
