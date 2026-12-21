using System;
using System.Threading;
using System.Diagnostics;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NAudio.CoreAudioApi;
using NAudio.Extras;
using NAudio.Vorbis;

namespace MinorShift.Emuera.Runtime.Utils;

internal class AudioDeviceTracker
{
	private readonly MMDeviceEnumerator enumerator;
	public MMDevice? Device { get; private set; }
	public event EventHandler<MMDevice?>? DefaultDeviceChanged;

	public AudioDeviceTracker()
	{
		if (SynchronizationContext.Current == null)
		{
			throw new Exception("SynchronizationContext.Current is null");
		}

		enumerator = new MMDeviceEnumerator();
		enumerator.TryGetDefaultAudioEndpoint(DataFlow.Render, Role.Console, out MMDevice? device);
		Device = device;
		enumerator.CreateNotificationClient().DefaultDeviceChanged += OnDefaultDeviceChanged;
	}

	private void OnDefaultDeviceChanged(object? sender, DefaultDeviceChangedEventArgs args)
	{
		if (args.Flow != DataFlow.Render || args.Role != Role.Console)
		{
			return;
		}

		string? defaultDeviceId = args.DeviceId;
		if (Device?.ID != defaultDeviceId)
		{
			Device = defaultDeviceId == null ? null : enumerator.GetDevice(defaultDeviceId);
			DefaultDeviceChanged?.Invoke(this, Device);
		}
	}
}

internal class DummyOut : IWavePlayer
{
	private readonly SynchronizationContext? syncContext;

	private volatile PlaybackState playbackState = PlaybackState.Stopped;

	// Assigned by Play before the state leaves Stopped
	private Thread playThread = null!;

	// Assigned by Init before the play thread reads it
	private ISampleProvider sampleProvider = null!;
	private readonly int latency;
	public float Volume { get; set; }
	public PlaybackState PlaybackState => playbackState;
	public WaveFormat OutputWaveFormat { get; } = null!;
	public event EventHandler<StoppedEventArgs>? PlaybackStopped;

	public DummyOut(int latency)
	{
		syncContext = SynchronizationContext.Current;
		this.latency = latency;
	}

	public void Play()
	{
		if (playbackState != PlaybackState.Playing)
		{
			if (playbackState == PlaybackState.Stopped)
			{
				playThread = new Thread(PlayThread) { IsBackground = true };
				playbackState = PlaybackState.Playing;
				playThread.Start();
			}
			else
			{
				playbackState = PlaybackState.Playing;
			}
		}
	}

	public void Stop()
	{
		if (playbackState != PlaybackState.Stopped)
		{
			playbackState = PlaybackState.Stopped;
			playThread.Join();
			playThread = null!;
		}
	}

	public void Pause()
	{
		if (playbackState == PlaybackState.Playing)
		{
			playbackState = PlaybackState.Paused;
		}
	}

	public void Init(IWaveProvider waveProvider)
	{
		sampleProvider = waveProvider.ToSampleProvider();
	}

	public void Dispose()
	{
		Stop();
	}

	private void PlayThread()
	{
		Exception? exception = null;
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			TimeSpan prevTime = TimeSpan.Zero;
			WaveFormat format = sampleProvider.WaveFormat;
			float[] buffer = new float[format.SampleRate * format.Channels];
			int samplesRemaining = 0;

			while (playbackState != PlaybackState.Stopped)
			{
				Thread.Sleep(latency);
				if (playbackState == PlaybackState.Playing)
				{
					if (!stopwatch.IsRunning)
					{
						stopwatch.Start();
						continue;
					}

					TimeSpan now = stopwatch.Elapsed;
					TimeSpan delta = now - prevTime;
					prevTime = now;

					samplesRemaining += (int)(delta.TotalSeconds * format.SampleRate * format.Channels);
					while (samplesRemaining > format.Channels)
					{
						int count = Math.Min(buffer.Length, samplesRemaining);
						count -= count % format.Channels;
						int samplesRead = sampleProvider.Read(buffer.AsSpan(0, count));
						samplesRemaining -= samplesRead;
						if (samplesRead == 0)
						{
							playbackState = PlaybackState.Stopped;
							break;
						}
					}
				}
				else if (playbackState == PlaybackState.Paused)
				{
					if (stopwatch.IsRunning)
					{
						stopwatch.Reset();
						prevTime = TimeSpan.Zero;
					}
				}
			}
		}
		catch (Exception e)
		{
			exception = e;
		}
		finally
		{
			EventHandler<StoppedEventArgs>? handler = PlaybackStopped;
			if (handler != null)
			{
				if (syncContext == null)
				{
					handler(this, new StoppedEventArgs(exception));
				}
				else
				{
					syncContext.Post(state => handler(this, new StoppedEventArgs(exception)), null);
				}
			}
		}
	}
}

internal class RepeatStream : WaveStream
{
	private readonly WaveStream sourceStream;
	private readonly int total_count;
	private int remaining_count;

	public RepeatStream(WaveStream source, int count)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
		sourceStream = source;
		total_count = count;
		remaining_count = count;
	}

	public override WaveFormat WaveFormat => sourceStream.WaveFormat;

	public override long Length => checked(sourceStream.Length * total_count);

	public override long Position
	{
		get => ((total_count - remaining_count) * sourceStream.Length) + sourceStream.Position;
		set
		{
			long length = Length;
			ArgumentOutOfRangeException.ThrowIfNegative(value);
			ArgumentOutOfRangeException.ThrowIfGreaterThan(value, length);
			if (value == length)
			{
				// Match the state after reading the last repetition, including an empty source.
				sourceStream.Position = sourceStream.Length;
				remaining_count = 1;
				return;
			}

			long completed = Math.DivRem(value, sourceStream.Length, out long offset);
			sourceStream.Position = offset;
			remaining_count = total_count - (int)completed;
		}
	}

	public override bool HasData(int count)
	{
		return sourceStream.Position < sourceStream.Length;
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		return Read(buffer.AsSpan(offset, count));
	}

	public override int Read(Span<byte> buffer)
	{
		int totalRead = 0;
		while (totalRead < buffer.Length)
		{
			int read = sourceStream.Read(buffer[totalRead..]);
			totalRead += read;
			long position = sourceStream.Position;
			if (read > 0 && position < sourceStream.Length)
			{
				continue;
			}

			if (remaining_count == 1 || (read == 0 && position == 0))
			{
				break;
			}

			sourceStream.Position = 0;
			remaining_count--;
		}

		return totalRead;
	}

	protected override void Dispose(bool disposing)
	{
		sourceStream.Dispose();
		base.Dispose(disposing);
	}
}

internal static class SoundMixer
{
	private static bool initialized;
	public static bool Initialized => initialized;
	public const int SampleRate = 44100;
	private static AudioDeviceTracker deviceTracker = null!;
	private static IWavePlayer output = null!;
	private static MixingSampleProvider mixer = null!;

	public static void Initialize()
	{
		if (initialized)
		{
			return;
		}

		mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2)) { ReadFully = true };
		mixer.MixerInputEnded += SoundEnded;

		deviceTracker = new AudioDeviceTracker();
		InitializeOutput(deviceTracker.Device);
		deviceTracker.DefaultDeviceChanged += ChangeOutput;

		initialized = true;
	}

	private static void SoundEnded(object? sender, SampleProviderEventArgs args)
	{
		((Sound)args.SampleProvider).Playing = false;
	}

	private static void InitializeOutput(MMDevice? device)
	{
		if (SynchronizationContext.Current == null)
		{
			throw new Exception("SynchronizationContext.Current is null");
		}

		if (device != null)
		{
			output = new WasapiPlayerBuilder()
				.WithDevice(device)
				.WithSharedMode()
				.WithEventSync()
				.WithLatency(50)
				.Build();
		}
		else
		{
			output = new DummyOut(200);
		}

		output.Init(mixer);
		output.Play();
	}

	private static void ChangeOutput(object? sender, MMDevice? device)
	{
		if (output != null)
		{
			output.Dispose();
		}

		InitializeOutput(device);
	}

	public static void PlaySound(Sound sound)
	{
		sound.Playing = true;
		mixer.AddMixerInput(sound);
	}

	public static void StopSound(Sound sound)
	{
		sound.Playing = false;
		mixer.RemoveMixerInput(sound);
	}
}

internal class Sound : ISampleProvider
{
	private float volume = 1.0f;

	// Both are (re)assigned by play and cleared by stop/close
	private WaveStream stream = null!;
	private VolumeSampleProvider volumeProvider = null!;
	public volatile bool Playing;
	public WaveFormat WaveFormat => volumeProvider.WaveFormat;

	public int Read(Span<float> buffer)
	{
		return volumeProvider.Read(buffer);
	}

	public void play(string filename, int repeat = 1)
	{
		if (!SoundMixer.Initialized)
		{
			SoundMixer.Initialize();
		}

		stop();

		if (filename.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
		{
			stream = new WaveFileReader(filename);
		}
		else if (filename.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
		{
			stream = new VorbisWaveReader(filename);
		}
		else
		{
			// NOTE: MediaFoundationReader currently seems to only support 16 bit audio files on wine
			MediaFoundationReader.MediaFoundationReaderSettings settings = new() { RequestFloatOutput = true };
			stream = new MediaFoundationReader(filename, settings);
		}

		WaveStream _stream = stream;
		// LoopStream / RepeatStream might cause issues because they seek (see comment in stop method below)
		if (repeat == -1)
		{
			_stream = new LoopStream(_stream);
		}
		else if (repeat > 1)
		{
			_stream = new RepeatStream(_stream, repeat);
		}

		// MediaFoundationResampler is faster and possibly higher quality than WdlResamplingSampleProvider but currently doesn't seem to work on wine
		// var resampler = new MediaFoundationResampler(_stream, WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2));
		// volumeProvider = new VolumeSampleProvider(resampler.ToSampleProvider());

		ISampleProvider sampleProvider = _stream.ToSampleProvider();
		if (sampleProvider.WaveFormat.SampleRate != SoundMixer.SampleRate)
		{
			sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SoundMixer.SampleRate);
		}

		if (sampleProvider.WaveFormat.Channels == 1)
		{
			sampleProvider = sampleProvider.ToStereo();
		}

		volumeProvider = new VolumeSampleProvider(sampleProvider) { Volume = volume };

		SoundMixer.PlaySound(this);
	}

	public void stop()
	{
		if (SoundMixer.Initialized)
		{
			SoundMixer.StopSound(this);
		}

		// don't try to reuse the stream because repositioning a MediaFoundationReader to the beginning sometimes causes WasapiOut to hang when the stream is next read (observed with a 48khz 24 bit FLAC file)
		if (stream != null)
		{
			stream.Dispose();
			stream = null!;
		}
	}

	public void close()
	{
		stop();
		volumeProvider = null!;
	}

	public bool isPlaying()
	{
		return Playing;
	}

	public void setVolume(int volume)
	{
		this.volume = Math.Clamp(volume, 0, 100) / 100.0f;
		if (volumeProvider != null)
		{
			volumeProvider.Volume = this.volume;
		}
	}
}
