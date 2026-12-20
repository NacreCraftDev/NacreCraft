using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NacreCraft.Logging;
using NacreCraft.Primitives;

namespace NacreCraft.Util;

//buffered input stream optimized for small reads, maps to vanilla net.minecraft.util.FastBufferedInputStream
public sealed class FastBufferedInputStream : Stream
{
    private readonly Stream _in;
    private readonly byte[] _buffer;
    private int _limit;
    private int _position;

    public FastBufferedInputStream(Stream input) : this(input, 8192) { }

    public FastBufferedInputStream(Stream input, int bufferSize)
    {
        _in = input;
        _buffer = new byte[bufferSize];
    }

    public override bool CanRead => _in.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int ReadByte()
    {
        if (_position >= _limit)
        {
            Fill();
            if (_position >= _limit) return -1;
        }
        return _buffer[_position++];
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var available = BytesInBuffer();
        if (available <= 0)
        {
            if (count >= _buffer.Length) return _in.Read(buffer, offset, count);
            Fill();
            available = BytesInBuffer();
            if (available <= 0) return -1;
        }
        if (count > available) count = available;
        Buffer.BlockCopy(_buffer, _position, buffer, offset, count);
        _position += count;
        return count;
    }

    public long Skip(long count)
    {
        if (count <= 0) return 0;
        var available = BytesInBuffer();
        if (available <= 0) return _in.CanSeek ? SkipUnderlying(count) : ReadAndDiscard(count);
        if (count > available) count = available;
        _position += (int)count;
        return count;
    }

    private long SkipUnderlying(long count)
    {
        var old = _in.Position;
        _in.Seek(count, SeekOrigin.Current);
        return _in.Position - old;
    }

    private long ReadAndDiscard(long count)
    {
        var buffer = new byte[Math.Min(8192, count)];
        long remaining = count;
        while (remaining > 0)
        {
            var read = _in.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
            if (read <= 0) break;
            remaining -= read;
        }
        return count - remaining;
    }

    public override int Read(Span<byte> buffer)
    {
        var temp = new byte[buffer.Length];
        var read = Read(temp, 0, temp.Length);
        if (read > 0) temp.AsSpan(0, read).CopyTo(buffer);
        return read;
    }

    public int Available() => BytesInBuffer();

    protected override void Dispose(bool disposing)
    {
        if (disposing) _in.Dispose();
        base.Dispose(disposing);
    }

    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private int BytesInBuffer() => _limit - _position;

    private void Fill()
    {
        _limit = 0;
        _position = 0;
        var read = _in.Read(_buffer, 0, _buffer.Length);
        if (read > 0) _limit = read;
    }
}

//resolves URI paths across archive filesystems, maps to vanilla net.minecraft.util.FileSystemUtil
public static class FileSystemUtil
{
    public static string SafeGetPath(Uri probeUri)
    {
        if (probeUri.IsFile) return probeUri.LocalPath;
        return probeUri.OriginalString;
    }

    public static string SafeGetPath(string probeUri) => SafeGetPath(new Uri(probeUri));
}

//writes a zip file atomically through a temp archive, maps to vanilla net.minecraft.util.FileZipper
public sealed class FileZipper : IDisposable
{
    private readonly string _outputFile;
    private readonly string _tempFile;
    private readonly FileStream _stream;
    private readonly ZipArchive _archive;
    private bool _closed;

    public FileZipper(string outputFile)
    {
        _outputFile = outputFile;
        _tempFile = outputFile + "_tmp";
        var directory = Path.GetDirectoryName(_tempFile);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        _stream = new FileStream(_tempFile, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        _archive = new ZipArchive(_stream, ZipArchiveMode.Create, leaveOpen: true);
    }

    public void Add(string destinationRelativePath, string content)
    {
        var entry = _archive.CreateEntry(NormalizeEntryName(destinationRelativePath), CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    public void Add(string destinationRelativePath, FileInfo source)
    {
        var entry = _archive.CreateEntry(NormalizeEntryName(destinationRelativePath), CompressionLevel.Optimal);
        using var output = entry.Open();
        using var input = source.OpenRead();
        input.CopyTo(output);
    }

    public void Add(string path)
    {
        if (File.Exists(path))
        {
            var relative = Path.GetFileName(path);
            Add(relative, new FileInfo(path));
            return;
        }
        if (!Directory.Exists(path)) return;
        var parent = Path.GetDirectoryName(Path.GetFullPath(path)) ?? path;
        foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(parent, file).Replace('\\', '/');
            Add(relative, new FileInfo(file));
        }
    }

    private static string NormalizeEntryName(string path) => path.Replace('\\', '/').TrimStart('/');

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _archive.Dispose();
        _stream.Dispose();
        if (File.Exists(_outputFile)) File.Delete(_outputFile);
        File.Move(_tempFile, _outputFile);
        Log.Info($"Compressed to {_outputFile}");
    }

    public void Dispose() => Close();
}

//writes CSV rows with header count validation, maps to vanilla net.minecraft.util.CsvOutput
public sealed class CsvOutput
{
    private const string LineSeparator = "\r\n";
    private const string FieldSeparator = ",";
    private readonly TextWriter _output;
    private readonly int _columnCount;

    private CsvOutput(TextWriter output, IReadOnlyList<string> headers)
    {
        _output = output;
        _columnCount = headers.Count;
        WriteLine(headers);
    }

    public static Builder CreateBuilder() => new();

    public void WriteRow(params object?[] values)
    {
        if (values.Length != _columnCount)
            throw new ArgumentException($"Invalid number of columns, expected {_columnCount}, but got {values.Length}", nameof(values));
        WriteLine(values);
    }

    private void WriteLine(IEnumerable<object?> values)
    {
        _output.Write(string.Join(FieldSeparator, values.Select(GetStringValue)) + LineSeparator);
    }

    private static string GetStringValue(object? value)
    {
        var text = value?.ToString() ?? "[null]";
        if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    public sealed class Builder
    {
        private readonly List<string> _headers = new();

        public Builder AddColumn(string header)
        {
            _headers.Add(header);
            return this;
        }

        public CsvOutput Build(TextWriter writer) => new(writer, _headers);
    }
}

//delegating binary output adapter, maps to vanilla net.minecraft.util.DelegateDataOutput
public sealed class DelegateDataOutput(BinaryWriter parent)
{
    public void Write(int b) => parent.Write((byte)b);
    public void Write(byte[] b) => parent.Write(b);
    public void Write(byte[] b, int off, int len) => parent.Write(b, off, len);
    public void WriteBoolean(bool value) => parent.Write(value);
    public void WriteByte(int value) => parent.Write((byte)value);
    public void WriteShort(int value) => parent.Write((short)value);
    public void WriteChar(int value) => parent.Write((char)value);
    public void WriteInt(int value) => parent.Write(value);
    public void WriteLong(long value) => parent.Write(value);
    public void WriteFloat(float value) => parent.Write(value);
    public void WriteDouble(double value) => parent.Write(value);
    public void WriteBytes(string value) => parent.Write(Encoding.Latin1.GetBytes(value));
    public void WriteChars(string value) => parent.Write(Encoding.BigEndianUnicode.GetBytes(value));
    public void WriteUTF(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length > 65535) throw new ArgumentException("UTF string too long", nameof(value));
        parent.Write((ushort)bytes.Length);
        parent.Write(bytes);
    }
}

//reads width and height from a PNG header, maps to vanilla net.minecraft.util.PngInfo
public sealed class PngInfo : IEquatable<PngInfo>
{
    private const ulong PngHeader = 0x89504E470D0A1A0AUL;
    private const uint IhdrType = 0x49484452U;
    private const int IhdrSize = 13;

    public int Width { get; }
    public int Height { get; }

    public PngInfo(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public static PngInfo FromStream(Stream input)
    {
        Span<byte> header = stackalloc byte[24];
        var total = 0;
        while (total < header.Length)
        {
            var read = input.Read(header[total..]);
            if (read <= 0) break;
            total += read;
        }
        if (total < header.Length) throw new IOException("PNG header truncated");
        var magic = BinaryPrimitives.ReadUInt64BigEndian(header);
        if (magic != PngHeader) throw new IOException($"Bad PNG Signature: 0x{magic:X}");
        var headerSize = BinaryPrimitives.ReadInt32BigEndian(header[8..]);
        if (headerSize != IhdrSize) throw new IOException($"Bad length for IHDR chunk: {headerSize}");
        var headerType = BinaryPrimitives.ReadUInt32BigEndian(header[12..]);
        if (headerType != IhdrType) throw new IOException($"Bad type for IHDR chunk: 0x{headerType:X}");
        return new PngInfo(BinaryPrimitives.ReadInt32BigEndian(header[16..]), BinaryPrimitives.ReadInt32BigEndian(header[20..]));
    }

    public static PngInfo FromBytes(byte[] bytes) => FromStream(new MemoryStream(bytes));

    public static void ValidateHeader(byte[] bytes)
    {
        if (bytes.Length < 16) throw new IOException("PNG header missing");
        if (BinaryPrimitives.ReadUInt64BigEndian(bytes) != PngHeader) throw new IOException("Bad PNG Signature");
        if (BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(8)) != IhdrSize) throw new IOException("Bad length for IHDR chunk!");
        if (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(12)) != IhdrType) throw new IOException("Bad type for IHDR chunk!");
    }

    public bool Equals(PngInfo? other) => other is not null && Width == other.Width && Height == other.Height;
    public override bool Equals(object? obj) => obj is PngInfo other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Width, Height);
    public override string ToString() => $"PngInfo[width={Width}, height={Height}]";
}

//string cleanup and validation helpers, maps to vanilla net.minecraft.util.StringUtil
public static class StringUtil
{
    private static readonly Regex StripColorPattern = new(@"(?i)\u00A7[0-9A-FK-OR]", RegexOptions.Compiled);
    private static readonly Regex LinePattern = new(@"\r\n|\v", RegexOptions.Compiled);
    private static readonly Regex LineEndPattern = new(@"(?:\r\n|\v)$", RegexOptions.Compiled);

    public static string FormatTickDuration(int ticks, float tickrate)
    {
        var seconds = Mth.Floor(ticks / tickrate);
        var minutes = seconds / 60;
        var remainingSeconds = seconds % 60;
        var hours = minutes / 60;
        var remainingMinutes = minutes % 60;
        return hours > 0
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", hours, remainingMinutes, remainingSeconds)
            : string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:00}:{1:00}", remainingMinutes, remainingSeconds);
    }

    public static string StripColor(string input) => StripColorPattern.Replace(input, string.Empty);

    public static bool IsNullOrEmpty(string? s) => string.IsNullOrEmpty(s);

    public static string TruncateStringIfNecessary(string s, int maxLength, bool addDotDotDotIfTruncated)
    {
        if (s.Length <= maxLength) return s;
        if (addDotDotDotIfTruncated && maxLength > 3) return s[..(maxLength - 3)] + "...";
        return s[..maxLength];
    }

    public static int LineCount(string s)
    {
        if (s.Length == 0) return 0;
        var count = 1;
        foreach (Match _ in LinePattern.Matches(s)) count++;
        return count;
    }

    public static bool EndsWithNewLine(string s) => LineEndPattern.IsMatch(s);

    public static string TrimChatMessage(string message) => TruncateStringIfNecessary(message, 256, false);

    public static bool IsAllowedChatCharacter(int ch) => ch != 167 && ch >= 32 && ch != 127;

    public static bool IsValidPlayerName(string name)
    {
        if (name.Length > 16) return false;
        foreach (var c in name)
            if (c <= 32 || c >= 127) return false;
        return true;
    }

    public static string FilterText(string input, bool multiline = false)
    {
        var builder = new StringBuilder();
        foreach (var c in input)
        {
            if (IsAllowedChatCharacter(c)) builder.Append(c);
            else if (multiline && c == '\n') builder.Append(c);
        }
        return builder.ToString();
    }

    public static bool IsWhitespace(int codepoint)
        => char.IsWhiteSpace((char)codepoint) || char.IsWhiteSpace((char)codepoint);

    public static bool IsBlank(string? input)
        => string.IsNullOrEmpty(input) || input.All(char.IsWhiteSpace);
}

//chains tasks in sequence, maps to vanilla net.minecraft.util.TaskChainer
public interface TaskChainer
{
    void Append<T>(Task<T> preparation, Action<T> chainedTask);

    static TaskChainer Immediate(TaskScheduler scheduler) => new ImmediateTaskChainer(scheduler);

    void Append(Action task) => Append(Task.FromResult(0), _ => task());

    private sealed class ImmediateTaskChainer(TaskScheduler scheduler) : TaskChainer
    {
        public void Append<T>(Task<T> preparation, Action<T> chainedTask)
        {
            preparation.ContinueWith(task =>
            {
                try
                {
                    if (task.IsFaulted) Log.Error($"Task failed: {task.Exception}");
                    else if (!task.IsCanceled) chainedTask(task.Result);
                }
                catch (Exception ex)
                {
                    Log.Error($"Task failed: {ex}");
                }
            }, scheduler);
        }
    }
}

//chains asynchronous tasks in order, maps to vanilla net.minecraft.util.FutureChain
public sealed class FutureChain : TaskChainer, IDisposable
{
    private Task _head = Task.CompletedTask;
    private readonly TaskScheduler _scheduler;
    private volatile bool _closed;

    public FutureChain(TaskScheduler scheduler) => _scheduler = scheduler;

    public void Append<T>(Task<T> preparation, Action<T> chainedTask)
    {
        lock (this)
        {
            _head = _head.ContinueWith(previous => preparation, CancellationToken.None,
                    TaskContinuationOptions.None, _scheduler).Unwrap()
                .ContinueWith(task =>
                {
                    if (_closed || task.IsCanceled) return;
                    if (task.IsFaulted)
                    {
                        Log.Error($"Chain link failed, continuing to next one: {task.Exception}");
                        return;
                    }
                    try { chainedTask(task.Result); }
                    catch (Exception ex) { Log.Error($"Chain link failed, continuing to next one: {ex}"); }
                }, _scheduler);
        }
    }

    public void Close() => _closed = true;

    public void Dispose() => Close();
}

//detects concurrent access from multiple threads, maps to vanilla net.minecraft.util.ThreadingDetector
public sealed class ThreadingDetector(string name)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly object _stackTraceLock = new();
    private System.Threading.Thread? _threadThatFailedToAcquire;
    private ReportedException? _fullException;

    public void CheckAndLock()
    {
        var released = false;
        try
        {
            Monitor.Enter(_stackTraceLock);
            if (!_lock.Wait(0))
            {
                _threadThatFailedToAcquire = System.Threading.Thread.CurrentThread;
                released = true;
                Monitor.Exit(_stackTraceLock);
                try { _lock.Wait(); }
                catch (ThreadInterruptedException) { System.Threading.Thread.CurrentThread.Interrupt(); }
                throw _fullException ?? MakeThreadingException(name, _threadThatFailedToAcquire);
            }
        }
        finally
        {
            if (!released) Monitor.Exit(_stackTraceLock);
        }
    }

    public void CheckAndUnlock()
    {
        try
        {
            Monitor.Enter(_stackTraceLock);
            var failed = _threadThatFailedToAcquire;
            if (failed is not null)
            {
                var fullException = MakeThreadingException(name, failed);
                _fullException = fullException;
                _lock.Release();
                throw fullException;
            }
            _lock.Release();
        }
        finally
        {
            Monitor.Exit(_stackTraceLock);
        }
    }

    public static ReportedException MakeThreadingException(string name, System.Threading.Thread threadThatFailedToAcquire)
    {
        static string StackTrace(System.Threading.Thread thread)
            => thread.Name + ": \n\tat " + string.Join("\n\tat ", ThreadStackTrace(thread));
        var threads = string.Join(Crypt.MimeLineSeparator, new[] { StackTrace(System.Threading.Thread.CurrentThread), StackTrace(threadThatFailedToAcquire) });
        var error = "Accessing " + name + " from multiple threads";
        var report = new CrashReport(error, new InvalidOperationException(error));
        var category = report.AddCategory("Thread dumps");
        category.SetDetail("Thread dumps", threads);
        Log.Error("Thread dumps: " + threads);
        return new ReportedException(report);
    }

    private static IEnumerable<string> ThreadStackTrace(System.Threading.Thread thread)
    {
        try
        {
            //The CLR cannot inspect another thread's managed stack; capture the current thread when present
            if (!ReferenceEquals(thread, System.Threading.Thread.CurrentThread)) return Array.Empty<string>();
            var trace = new StackTrace(true);
            return (trace.GetFrames() ?? Array.Empty<StackFrame>()).Select(frame => frame.ToString() ?? "");
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}

//downloads files with optional hash cache, maps to vanilla net.minecraft.util.HttpUtil
public static class HttpUtil
{
    public interface DownloadProgressListener
    {
        void RequestStart();
        void DownloadStart(long? sizeBytes);
        void DownloadedBytes(long bytesSoFar);
        void RequestFinished(bool success);
    }

    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = true });

    public static string DownloadFile(string targetDir, Uri url, IReadOnlyDictionary<string, string>? headers = null,
        string? requestedHash = null, int maxSize = int.MaxValue, DownloadProgressListener? listener = null)
    {
        listener?.RequestStart();
        if (requestedHash is not null)
        {
            var cached = Path.Combine(targetDir, requestedHash.ToLowerInvariant());
            if (File.Exists(cached) && BuildSha256(File.OpenRead(cached)) == requestedHash)
            {
                Log.Info("Returning cached file since actual hash matches requested");
                listener?.RequestFinished(true);
                UpdateModificationTime(cached);
                return cached;
            }
            if (File.Exists(cached))
            {
                Log.Warning($"Mismatched hash of file {cached}, expected {requestedHash}");
                File.Delete(cached);
            }
        }
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (headers is not null)
                foreach (var header in headers) request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            using var response = Client.Send(request, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            var contentLength = response.Content.Headers.ContentLength;
            listener?.DownloadStart(contentLength);
            if (contentLength is not null && contentLength > maxSize)
                throw new IOException($"Filesize is bigger than maximum allowed (file is {contentLength}, limit is {maxSize})");
            Directory.CreateDirectory(targetDir);
            var temp = Path.Combine(targetDir, "download-" + Guid.NewGuid().ToString("N") + ".tmp");
            string actualHash;
            try
            {
                using (var input = response.Content.ReadAsStream())
                using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    var buffer = new byte[8196];
                    long readSoFar = 0;
                    while (true)
                    {
                        var read = input.Read(buffer, 0, buffer.Length);
                        if (read <= 0) break;
                        readSoFar += read;
                        listener?.DownloadedBytes(readSoFar);
                        if (readSoFar > maxSize)
                            throw new IOException($"Filesize was bigger than maximum allowed (got >= {readSoFar}, limit was {maxSize})");
                        output.Write(buffer, 0, read);
                        hasher.AppendData(buffer, 0, read);
                    }
                    actualHash = Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant();
                }
                var target = requestedHash is not null
                    ? Path.Combine(targetDir, requestedHash.ToLowerInvariant())
                    : Path.Combine(targetDir, actualHash);
                if (requestedHash is not null && actualHash != requestedHash.ToLowerInvariant())
                    throw new IOException($"Hash of downloaded file ({actualHash}) did not match requested ({requestedHash})");
                if (File.Exists(target))
                {
                    File.Delete(target);
                }
                File.Move(temp, target);
                UpdateModificationTime(target);
                listener?.RequestFinished(true);
                return target;
            }
            catch
            {
                if (File.Exists(temp)) File.Delete(temp);
                throw;
            }
        }
        catch
        {
            listener?.RequestFinished(false);
            throw;
        }
    }

    private static string BuildSha256(Stream stream)
    {
        using (stream)
        using (var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            var buffer = new byte[8196];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0) hasher.AppendData(buffer, 0, read);
            return Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant();
        }
    }

    private static void UpdateModificationTime(string file)
    {
        try { File.SetLastWriteTimeUtc(file, DateTime.UtcNow); }
        catch (IOException ex) { Log.Warning($"Failed to update modification time of {file}: {ex.Message}"); }
    }

    public static int GetAvailablePort()
    {
        try
        {
            using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
        catch (IOException)
        {
            return 25564;
        }
    }

    public static bool IsPortAvailable(int port)
    {
        if (port < 0 || port > 65535) return false;
        try
        {
            using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Any, port);
            listener.Start();
            return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port == port;
        }
        catch (IOException)
        {
            return false;
        }
    }
}

//lists native modules loaded in the current process, maps to vanilla net.minecraft.util.NativeModuleLister
public static class NativeModuleLister
{
    public sealed record NativeModuleVersion(string Description, string Version, string Company)
    {
        public override string ToString() => $"{Description}:{Version}:{Company}";
    }

    public sealed record NativeModuleInfo(string Name, NativeModuleVersion? Version)
    {
        public override string ToString() => Version is not null ? $"{Name}:{Version}" : Name;
    }

    public static List<NativeModuleInfo> ListModules()
    {
        var result = new List<NativeModuleInfo>();
        if (!OperatingSystem.IsWindows()) return result;
        using var process = Process.GetCurrentProcess();
        foreach (ProcessModule module in process.Modules)
        {
            NativeModuleVersion? version = null;
            try
            {
                if (!string.IsNullOrEmpty(module.FileName))
                    version = TryGetModuleVersion(module.FileName);
            }
            catch
            {
                //A module can unload while enumerating; keep its name without version info
            }
            result.Add(new NativeModuleInfo(module.ModuleName, version));
        }
        return result;
    }

    public static NativeModuleVersion? TryGetModuleVersion(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var info = FileVersionInfo.GetVersionInfo(path);
            return new NativeModuleVersion(info.FileDescription ?? string.Empty, info.FileVersion ?? string.Empty, info.CompanyName ?? string.Empty);
        }
        catch
        {
            return null;
        }
    }

    public static void AddCrashSection(CrashReportCategory category)
    {
        category.SetDetail("Modules", () => string.Concat(ListModules()
            .OrderBy(module => module.Name, StringComparer.Ordinal)
            .Select(module => "\n\t\t" + module)));
    }
}

//ARGB color math helpers, maps to vanilla net.minecraft.util.ARGB
public static class ARGB
{
    private const int LinearChannelDepth = 1024;
    private static readonly short[] SrgbToLinearTable = BuildSrgbToLinear();
    private static readonly byte[] LinearToSrgbTable = BuildLinearToSrgb();

    private static short[] BuildSrgbToLinear()
    {
        var table = new short[256];
        for (var i = 0; i < table.Length; i++)
            table[i] = (short)Math.Round(ComputeSrgbToLinear(i / 255.0f) * 1023.0f);
        return table;
    }

    private static byte[] BuildLinearToSrgb()
    {
        var table = new byte[LinearChannelDepth];
        for (var i = 0; i < table.Length; i++)
            table[i] = (byte)Math.Round(ComputeLinearToSrgb(i / 1023.0f) * 255.0f);
        return table;
    }

    private static float ComputeSrgbToLinear(float x) => x >= 0.04045f ? (float)Math.Pow((x + 0.055d) / 1.055d, 2.4d) : x / 12.92f;
    private static float ComputeLinearToSrgb(float x) => x >= 0.0031308f ? (float)((1.055d * Math.Pow(x, 0.4166666666666667d)) - 0.055d) : 12.92f * x;

    public static float SrgbToLinearChannel(int srgb) => SrgbToLinearTable[srgb & 255] / 1023.0f;
    public static int LinearToSrgbChannel(float linear) => LinearToSrgbTable[Mth.Floor(linear * 1023.0f)] & 255;

    public static int MeanLinear(int srgb1, int srgb2, int srgb3, int srgb4)
        => Color((Alpha(srgb1) + Alpha(srgb2) + Alpha(srgb3) + Alpha(srgb4)) / 4,
            LinearChannelMean(Red(srgb1), Red(srgb2), Red(srgb3), Red(srgb4)),
            LinearChannelMean(Green(srgb1), Green(srgb2), Green(srgb3), Green(srgb4)),
            LinearChannelMean(Blue(srgb1), Blue(srgb2), Blue(srgb3), Blue(srgb4)));

    private static int LinearChannelMean(int c1, int c2, int c3, int c4)
    {
        var linear = (SrgbToLinearTable[c1 & 255] + SrgbToLinearTable[c2 & 255] + SrgbToLinearTable[c3 & 255] + SrgbToLinearTable[c4 & 255]) / 4;
        return LinearToSrgbTable[linear] & 255;
    }

    public static int Alpha(int color) => color >>> 24;
    public static int Red(int color) => (color >> 16) & 255;
    public static int Green(int color) => (color >> 8) & 255;
    public static int Blue(int color) => color & 255;

    public static int Color(int alpha, int red, int green, int blue)
        => ((alpha & 255) << 24) | ((red & 255) << 16) | ((green & 255) << 8) | (blue & 255);

    public static int Color(int red, int green, int blue) => Color(255, red, green, blue);

    public static int Color(Vec3 vec) => Color(As8BitChannel((float)vec.X), As8BitChannel((float)vec.Y), As8BitChannel((float)vec.Z));

    public static int Multiply(int lhs, int rhs)
    {
        if (lhs == -1) return rhs;
        if (rhs == -1) return lhs;
        return Color((Alpha(lhs) * Alpha(rhs)) / 255, (Red(lhs) * Red(rhs)) / 255,
            (Green(lhs) * Green(rhs)) / 255, (Blue(lhs) * Blue(rhs)) / 255);
    }

    public static int AddRgb(int lhs, int rhs)
        => Color(Alpha(lhs), Math.Min(Red(lhs) + Red(rhs), 255), Math.Min(Green(lhs) + Green(rhs), 255), Math.Min(Blue(lhs) + Blue(rhs), 255));

    public static int SubtractRgb(int lhs, int rhs)
        => Color(Alpha(lhs), Math.Max(Red(lhs) - Red(rhs), 0), Math.Max(Green(lhs) - Green(rhs), 0), Math.Max(Blue(lhs) - Blue(rhs), 0));

    public static int MultiplyAlpha(int color, float alphaMultiplier)
    {
        if (color == 0 || alphaMultiplier <= 0.0f) return 0;
        if (alphaMultiplier >= 1.0f) return color;
        return Color(AlphaFloat(color) * alphaMultiplier, color);
    }

    public static int ScaleRgb(int color, float scale) => ScaleRgb(color, scale, scale, scale);

    public static int ScaleRgb(int color, float scaleR, float scaleG, float scaleB)
        => Color(Alpha(color), Math.Clamp((int)(Red(color) * scaleR), 0, 255),
            Math.Clamp((int)(Green(color) * scaleG), 0, 255), Math.Clamp((int)(Blue(color) * scaleB), 0, 255));

    public static int ScaleRgb(int color, int scale)
        => Color(Alpha(color), Math.Clamp((Red(color) * scale) / 255, 0, 255),
            Math.Clamp((Green(color) * scale) / 255, 0, 255), Math.Clamp((Blue(color) * scale) / 255, 0, 255));

    public static int Greyscale(int color)
    {
        var grey = (int)((Red(color) * 0.3f) + (Green(color) * 0.59f) + (Blue(color) * 0.11f));
        return Color(Alpha(color), grey, grey, grey);
    }

    public static int AlphaBlend(int destination, int source)
    {
        var destAlpha = Alpha(destination);
        var sourceAlpha = Alpha(source);
        if (sourceAlpha == 255) return source;
        if (sourceAlpha == 0) return destination;
        var alpha = sourceAlpha + ((destAlpha * (255 - sourceAlpha)) / 255);
        return Color(alpha, BlendChannel(alpha, sourceAlpha, Red(destination), Red(source)),
            BlendChannel(alpha, sourceAlpha, Green(destination), Green(source)),
            BlendChannel(alpha, sourceAlpha, Blue(destination), Blue(source)));
    }

    private static int BlendChannel(int resultAlpha, int sourceAlpha, int destination, int source)
        => ((source * sourceAlpha) + (destination * (resultAlpha - sourceAlpha))) / Math.Max(1, resultAlpha);

    public static int SrgbLerp(float alpha, int p0, int p1)
        => Color(Mth.LerpInt(alpha, Alpha(p0), Alpha(p1)), Mth.LerpInt(alpha, Red(p0), Red(p1)),
            Mth.LerpInt(alpha, Green(p0), Green(p1)), Mth.LerpInt(alpha, Blue(p0), Blue(p1)));

    public static int LinearLerp(float alpha, int p0, int p1)
        => Color(Mth.LerpInt(alpha, Alpha(p0), Alpha(p1)),
            LinearToSrgbTable[Mth.LerpInt(alpha, SrgbToLinearTable[Red(p0)], SrgbToLinearTable[Red(p1)])] & 255,
            LinearToSrgbTable[Mth.LerpInt(alpha, SrgbToLinearTable[Green(p0)], SrgbToLinearTable[Green(p1)])] & 255,
            LinearToSrgbTable[Mth.LerpInt(alpha, SrgbToLinearTable[Blue(p0)], SrgbToLinearTable[Blue(p1)])] & 255);

    public static int Opaque(int color) => color | unchecked((int)0xFF000000);
    public static int Transparent(int color) => color & 0x00FFFFFF;
    public static int Color(int alpha, int rgb) => (alpha << 24) | (rgb & 0x00FFFFFF);
    public static int Color(float alpha, int rgb) => (As8BitChannel(alpha) << 24) | (rgb & 0x00FFFFFF);
    public static int White(float alpha) => (As8BitChannel(alpha) << 24) | 0x00FFFFFF;
    public static int White(int alpha) => (alpha << 24) | 0x00FFFFFF;
    public static int Black(float alpha) => As8BitChannel(alpha) << 24;
    public static int Black(int alpha) => alpha << 24;

    public static int Gray(float brightness)
    {
        var channel = As8BitChannel(brightness);
        return Color(channel, channel, channel);
    }

    public static int ColorFromFloat(float alpha, float red, float green, float blue)
        => Color(As8BitChannel(alpha), As8BitChannel(red), As8BitChannel(green), As8BitChannel(blue));

    public static Vector3 Vector3fFromRgb24(int color) => new(RedFloat(color), GreenFloat(color), BlueFloat(color));
    public static Vector4 Vector4fFromArgb32(int color) => new(RedFloat(color), GreenFloat(color), BlueFloat(color), AlphaFloat(color));
    public static Vector4 SetVector4FfromArgb32(Vector4 dest, int color) => Vector4fFromArgb32(color);

    public static int Average(int lhs, int rhs)
        => Color((Alpha(lhs) + Alpha(rhs)) / 2, (Red(lhs) + Red(rhs)) / 2, (Green(lhs) + Green(rhs)) / 2, (Blue(lhs) + Blue(rhs)) / 2);

    public static int As8BitChannel(float value) => Mth.Floor(value * 255.0f);
    public static float AlphaFloat(int color) => From8BitChannel(Alpha(color));
    public static float RedFloat(int color) => From8BitChannel(Red(color));
    public static float GreenFloat(int color) => From8BitChannel(Green(color));
    public static float BlueFloat(int color) => From8BitChannel(Blue(color));
    private static float From8BitChannel(int value) => value / 255.0f;

    public static int ToAbgr(int color)
        => (color & unchecked((int)0xFF00FF00)) | ((color & 0x00FF0000) >> 16) | ((color & 255) << 16);

    public static int FromAbgr(int color) => ToAbgr(color);

    public static int SetBrightness(int color, float brightness)
    {
        int red = Red(color), green = Green(color), blue = Blue(color), alpha = Alpha(color);
        var rgbMax = Math.Max(Math.Max(red, green), blue);
        var rgbMin = Math.Min(Math.Min(red, green), blue);
        var range = rgbMax - rgbMin;
        var saturation = rgbMax != 0 ? range / rgbMax : 0.0f;
        float hue = 0.0f;
        if (saturation != 0.0f)
        {
            var redC = (rgbMax - red) / (float)range;
            var greenC = (rgbMax - green) / (float)range;
            var blueC = (rgbMax - blue) / (float)range;
            if (red == rgbMax) hue = blueC - greenC;
            else if (green == rgbMax) hue = 2.0f + redC - blueC;
            else hue = 4.0f + greenC - redC;
            hue /= 6.0f;
            if (hue < 0.0f) hue += 1.0f;
        }
        if (saturation == 0.0f)
        {
            var grey = (int)MathF.Round(brightness * 255.0f);
            return Color(alpha, grey, grey, grey);
        }
        var segment = (hue - MathF.Floor(hue)) * 6.0f;
        var offset = segment - MathF.Floor(segment);
        var primary = brightness * (1.0f - saturation);
        var secondary = brightness * (1.0f - saturation * offset);
        var tertiary = brightness * (1.0f - saturation * (1.0f - offset));
        switch ((int)segment)
        {
            case 0: red = (int)MathF.Round(brightness * 255.0f); green = (int)MathF.Round(tertiary * 255.0f); blue = (int)MathF.Round(primary * 255.0f); break;
            case 1: red = (int)MathF.Round(secondary * 255.0f); green = (int)MathF.Round(brightness * 255.0f); blue = (int)MathF.Round(primary * 255.0f); break;
            case 2: red = (int)MathF.Round(primary * 255.0f); green = (int)MathF.Round(brightness * 255.0f); blue = (int)MathF.Round(tertiary * 255.0f); break;
            case 3: red = (int)MathF.Round(primary * 255.0f); green = (int)MathF.Round(secondary * 255.0f); blue = (int)MathF.Round(brightness * 255.0f); break;
            case 4: red = (int)MathF.Round(tertiary * 255.0f); green = (int)MathF.Round(primary * 255.0f); blue = (int)MathF.Round(brightness * 255.0f); break;
            case 5: red = (int)MathF.Round(brightness * 255.0f); green = (int)MathF.Round(primary * 255.0f); blue = (int)MathF.Round(secondary * 255.0f); break;
        }
        return Color(alpha, red, green, blue);
    }
}

//RSA/AES crypto helpers, maps to vanilla net.minecraft.util.Crypt
//Uses .NET RSA/AES primitives; key APIs use RSA instances and byte[] secret keys instead of Java Key/SecretKey
public static class Crypt
{
    public const string SigningAlgorithm = "SHA256withRSA";
    public const int SignatureBytes = 256;
    public const string RsaPublicKeyHeader = "-----BEGIN RSA PUBLIC KEY-----";
    private const string RsaPrivateKeyHeader = "-----BEGIN RSA PRIVATE KEY-----";
    private const string RsaPrivateKeyFooter = "-----END RSA PRIVATE KEY-----";
    private const string RsaPublicKeyFooter = "-----END RSA PUBLIC KEY-----";
    public const string MimeLineSeparator = "\n";

    public static byte[] GenerateSecretKey() => RandomNumberGenerator.GetBytes(16);

    public static RSA GenerateKeyPair()
    {
        var rsa = RSA.Create();
        rsa.KeySize = 1024;
        return rsa;
    }

    public static byte[] DigestData(string serverId, RSA publicKey, byte[] sharedKey)
    {
        var idBytes = Encoding.Latin1.GetBytes(serverId);
        var publicBytes = publicKey.ExportSubjectPublicKeyInfo();
        var all = new byte[idBytes.Length + sharedKey.Length + publicBytes.Length];
        Buffer.BlockCopy(idBytes, 0, all, 0, idBytes.Length);
        Buffer.BlockCopy(sharedKey, 0, all, idBytes.Length, sharedKey.Length);
        Buffer.BlockCopy(publicBytes, 0, all, idBytes.Length + sharedKey.Length, publicBytes.Length);
        return SHA1.HashData(all);
    }

    private static string ExtractPemBody(string pem, string header, string footer)
    {
        var start = pem.IndexOf(header, StringComparison.Ordinal);
        if (start != -1)
        {
            start += header.Length;
            var end = pem.IndexOf(footer, start, StringComparison.Ordinal);
            if (end == -1) end = pem.Length;
            return pem[start..end];
        }
        return pem;
    }

    public static RSA StringToPemRsaPrivateKey(string pem)
    {
        try
        {
            var body = ExtractPemBody(pem, RsaPrivateKeyHeader, RsaPrivateKeyFooter);
            var bytes = Convert.FromBase64String(body);
            var rsa = RSA.Create();
            rsa.ImportRSAPrivateKey(bytes, out _);
            return rsa;
        }
        catch (Exception ex)
        {
            throw new CryptException(ex);
        }
    }

    public static RSA StringToRsaPublicKey(string pem)
    {
        try
        {
            var body = ExtractPemBody(pem, RsaPublicKeyHeader, RsaPublicKeyFooter);
            var bytes = Convert.FromBase64String(body);
            var rsa = RSA.Create();
            rsa.ImportRSAPublicKey(bytes, out _);
            return rsa;
        }
        catch (Exception ex)
        {
            throw new CryptException(ex);
        }
    }

    private static string WrapBase64(string text, string header, string footer)
    {
        var builder = new StringBuilder();
        builder.Append(header).Append('\n');
        for (var i = 0; i < text.Length; i += 76)
            builder.Append(text, i, Math.Min(76, text.Length - i)).Append('\n');
        builder.Append(footer).Append('\n');
        return builder.ToString();
    }

    public static string RsaPublicKeyToString(RSA publicKey)
    {
        if (publicKey.KeySize != 1024) throw new ArgumentException("Public key must be 1024-bit RSA", nameof(publicKey));
        return WrapBase64(Convert.ToBase64String(publicKey.ExportRSAPublicKey()), RsaPublicKeyHeader, RsaPublicKeyFooter);
    }

    public static string PemRsaPrivateKeyToString(RSA privateKey)
    {
        if (privateKey.KeySize != 1024) throw new ArgumentException("Private key must be 1024-bit RSA", nameof(privateKey));
        return WrapBase64(Convert.ToBase64String(privateKey.ExportRSAPrivateKey()), RsaPrivateKeyHeader, RsaPrivateKeyFooter);
    }

    public static RSA ByteToPublicKey(byte[] keyData)
    {
        try
        {
            var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(keyData, out _);
            return rsa;
        }
        catch (Exception ex)
        {
            throw new CryptException(ex);
        }
    }

    public static byte[] DecryptByteToSecretKey(RSA privateKey, byte[] keyData) => DecryptUsingKey(privateKey, keyData);

    public static byte[] EncryptUsingKey(RSA key, byte[] input)
    {
        try { return key.Encrypt(input, RSAEncryptionPadding.Pkcs1); }
        catch (Exception ex) { throw new CryptException(ex); }
    }

    public static byte[] DecryptUsingKey(RSA key, byte[] input)
    {
        try { return key.Decrypt(input, RSAEncryptionPadding.Pkcs1); }
        catch (Exception ex) { throw new CryptException(ex); }
    }

    //GetCipher returns an AES-CFB8 transform matching vanilla getCipher; opMode 1 encrypts, 2 decrypts
    public static ICryptoTransform GetCipher(int opMode, byte[] key)
    {
        try
        {
            var aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.CFB;
            aes.FeedbackSize = 8;
            aes.Padding = PaddingMode.None;
            aes.IV = key.Length >= 16 ? key[..16] : key.Concat(new byte[16 - key.Length]).ToArray();
            return opMode == 1 ? aes.CreateEncryptor() : aes.CreateDecryptor();
        }
        catch (Exception ex)
        {
            throw new CryptException(ex);
        }
    }

    public static class SaltSupplier
    {
        public static long GetLong() => RandomNumberGenerator.GetInt32(int.MaxValue) ^ ((long)RandomNumberGenerator.GetInt32(int.MaxValue) << 31);
    }

    public sealed record SaltSignaturePair(long Salt, byte[] Signature)
    {
        public static readonly SaltSignaturePair Empty = new(0, Array.Empty<byte>());

        public bool IsValid() => Signature.Length > 0;

        public byte[] SaltAsBytes()
        {
            var bytes = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(bytes, Salt);
            return bytes;
        }

        public static void Write(BinaryWriter output, SaltSignaturePair pair)
        {
            output.Write(pair.Salt);
            output.Write(pair.Signature.Length);
            output.Write(pair.Signature);
        }

        public static SaltSignaturePair Read(BinaryReader input)
        {
            var salt = input.ReadInt64();
            var length = input.ReadInt32();
            return new SaltSignaturePair(salt, input.ReadBytes(length));
        }
    }
}
