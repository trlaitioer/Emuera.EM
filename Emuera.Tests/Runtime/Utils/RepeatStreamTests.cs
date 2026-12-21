using MinorShift.Emuera.Runtime.Utils;
using NAudio.Wave;
using Xunit;

namespace Emuera.Tests.Runtime.Utils;

/// <summary>验证 RepeatStream 的定位、有限次数重复和流末尾行为。</summary>
public class RepeatStreamTests
{
	[Theory]
	[InlineData(0)]
	[InlineData(100)]
	[InlineData(120)]
	[InlineData(200)]
	[InlineData(240)]
	[InlineData(299)]
	[InlineData(300)]
	public void Position_Seek_ReadsRemainingBytesInOrder(int position)
	{
		byte[] data = Enumerable.Range(0, 100).Select(i => (byte)i).ToArray();
		byte[] expected = [.. data, .. data, .. data];
		using RepeatStream stream = new(CreateSource(data), 3);
		byte[] buffer = new byte[expected.Length + 1];

		stream.Position = position;

		Assert.Equal(position, stream.Position);
		Assert.Equal(position < expected.Length, stream.HasData(1));
		int read = stream.Read(buffer, 0, buffer.Length);
		Assert.Equal(expected[position..], buffer[..read]);
		Assert.Equal(expected.Length, stream.Position);
		Assert.False(stream.HasData(1));
		Assert.Equal(0, stream.Read(buffer.AsSpan()));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(7)]
	public void Position_OutOfRange_RejectsSeekAndPreservesRemainingData(long position)
	{
		using RepeatStream stream = new(CreateSource([1, 2, 3]), 2) { Position = 4 };
		byte[] buffer = new byte[3];

		Assert.Throws<ArgumentOutOfRangeException>(() => stream.Position = position);
		Assert.Equal(4, stream.Position);
		Assert.Equal(2, stream.Read(buffer.AsSpan()));
		Assert.Equal(new byte[] { 2, 3, 0 }, buffer);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	[InlineData(int.MinValue)]
	public void Constructor_NonPositiveCount_Throws(int count)
	{
		using RawSourceWaveStream source = CreateSource([1]);

		Assert.Throws<ArgumentOutOfRangeException>("count", () => new RepeatStream(source, count));
	}

	[Theory]
	[InlineData(1)]
	[InlineData(int.MaxValue)]
	public void Position_LastByteAndRewind_WorksAtCountLimits(int count)
	{
		using RepeatStream stream = new(CreateSource([1, 2]), count);
		byte[] buffer = new byte[2];

		Assert.Equal(2L * count, stream.Length);
		stream.Position = stream.Length - 1;
		Assert.Equal(1, stream.Read(buffer.AsSpan()));
		Assert.Equal(2, buffer[0]);
		Assert.Equal(stream.Length, stream.Position);

		stream.Position = 0;
		Assert.Equal(0, stream.Position);
		Assert.Equal(2, stream.Read(buffer.AsSpan()));
		Assert.Equal(new byte[] { 1, 2 }, buffer);
	}

	[Fact]
	public void Length_ExceedsInt64_Throws()
	{
		using RepeatStream stream = new(new LargeWaveStream(), 2);

		Assert.Throws<OverflowException>(() => stream.Length);
	}

	[Fact]
	public void Read_ShortReads_FinishesEachRepetitionBeforeRewinding()
	{
		using RepeatStream stream = new(new LimitedWaveStream([1, 2, 3]), 2);
		byte[] buffer = new byte[7];

		Assert.Equal(6, stream.Read(buffer.AsSpan()));
		Assert.Equal(new byte[] { 1, 2, 3, 1, 2, 3, 0 }, buffer);
		Assert.Equal(6, stream.Position);
	}

	[Fact]
	public void Read_EmptySource_OnlyAllowsPositionZeroAndReturnsImmediately()
	{
		using RepeatStream stream = new(new LimitedWaveStream([]), int.MaxValue);
		byte[] buffer = new byte[1];

		Assert.Equal(0, stream.Length);
		Assert.Equal(0, stream.Read(buffer.AsSpan()));
		Assert.Throws<ArgumentOutOfRangeException>(() => stream.Position = 1);
		stream.Position = 0;
		Assert.Equal(0, stream.Position);
		Assert.False(stream.HasData(1));
		Assert.Equal(0, stream.Read(buffer, 0, 1));
	}

	private static RawSourceWaveStream CreateSource(byte[] data) =>
		new(new MemoryStream(data), new WaveFormat(8000, 8, 1));

	private sealed class LargeWaveStream() : RawSourceWaveStream(new MemoryStream(), new WaveFormat(8000, 8, 1))
	{
		public override long Length => long.MaxValue;
	}

	private sealed class LimitedWaveStream(byte[] data) : RawSourceWaveStream(new MemoryStream(data), new WaveFormat(8000, 8, 1))
	{
		private int reads;

		public override int Read(Span<byte> buffer)
		{
			// 限制空流回绕次数，避免回归时挂起测试进程。
			if (++reads > 16)
			{
				throw new InvalidOperationException("RepeatStream 超过读取次数上限");
			}

			return base.Read(buffer[..Math.Min(1, buffer.Length)]);
		}
	}
}
