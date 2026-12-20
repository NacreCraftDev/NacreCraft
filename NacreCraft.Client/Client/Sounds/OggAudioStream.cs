using NVorbis;

namespace NacreCraft.Client.Sounds;

//OggAudioStream decodes an Ogg Vorbis stream into 16-bit PCM, maps to vanilla OggAudioStream
public sealed class OggAudioStream : AudioStream
{
    private readonly VorbisReader _reader;
    //_samples grows to the requested frame count; a streaming channel asks for a whole second of audio at once
    private float[] _samples;
    private bool _disposed;

    public OggAudioStream(Stream stream)
    {
        _reader = new VorbisReader(stream, closeOnDispose: true);
        Format = new AudioFormat(_reader.SampleRate, 16, _reader.Channels, true);
        _samples = new float[4096 * _reader.Channels];
    }

    public AudioFormat Format { get; }

    //Read returns interleaved signed 16-bit little-endian PCM, exactly the format SoundBuffer uploads
    public byte[]? Read(int size)
    {
        if (_disposed || size <= 0) return null;
        var frameCount = Math.Max(1, size / (sizeof(short) * Format.Channels));
        var requiredSamples = frameCount * Format.Channels;
        if (_samples.Length < requiredSamples) _samples = new float[requiredSamples];
        var read = _reader.ReadSamples(_samples, 0, requiredSamples);
        if (read <= 0) return null;
        var bytes = new byte[read * sizeof(short)];
        for (var i = 0; i < read; i++)
        {
            var value = (short)Math.Clamp((int)(_samples[i] * short.MaxValue), short.MinValue, short.MaxValue);
            bytes[i * 2] = (byte)(value & 0xFF);
            bytes[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
        }
        return bytes;
    }

    //DecodeAll reads an entire Ogg file into one PCM payload for a static SoundBuffer
    public static (byte[] Pcm, AudioFormat Format)? DecodeAll(Stream stream)
    {
        using var ogg = new OggAudioStream(stream);
        using var output = new MemoryStream();
        while (ogg.Read(16 * 1024) is { } chunk) output.Write(chunk);
        return output.Length == 0 ? null : (output.ToArray(), ogg.Format);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _reader.Dispose();
    }
}
