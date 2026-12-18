//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.IO.Compression;
using System.Text;

namespace PlantUmlClient;

internal sealed class ZipCache : IDisposable
{
    private const long DefaultMaximumCacheSizeBytes = 25 * 1024 * 1024;

    private ZipArchive? _archive;
    private bool _disposed;

    public long MaximumCacheSizeBytes { get; }

    public ZipCache(long maximumCacheSizeBytes = DefaultMaximumCacheSizeBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumCacheSizeBytes);
        MaximumCacheSizeBytes = maximumCacheSizeBytes;
    }

    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".plantumlcache");

        const int retryCount = 3;
        for (int i = 0; i < retryCount; i++)
        {
            try
            {
                _archive = ZipFile.Open(path, ZipArchiveMode.Update);
                return;
            }
            catch (IOException)
            {
                await Task.Delay(1000, cancellationToken);
            }
        }

        throw new IOException($"Failed to open the cache file '{path}' after {retryCount} attempts.");
    }

    public void Dispose()
    {
        _archive?.Dispose();
        _disposed = true;
    }

    private static string Encode(string uml, HttpMethod method)
    {
        return new FNV1aHash()
            .Append(uml)
            .Append(method.ToString())
            .ToString();
    }

    public async Task<string> Store(string uml, HttpMethod method, string response, CancellationToken cancellationToken)
    {
        if (_archive == null)
        {
            throw new InvalidOperationException($"Cache is not opened. Call {nameof(OpenAsync)} before using the cache.");
        }

        ObjectDisposedException.ThrowIf(_disposed, this);

        string entryName = Encode(uml, method);

        _archive.GetEntry(entryName)?.Delete();

        ZipArchiveEntry entry = _archive.CreateEntry(entryName, CompressionLevel.NoCompression);

        await using Stream target = await entry.OpenAsync(cancellationToken);

        using var writer = new StreamWriter(target, Encoding.UTF8, leaveOpen: true);

        await writer.WriteAsync(response, cancellationToken);

        return response;
    }

    public async Task<string?> Retrieve(string plantUmlCode, HttpMethod method, CancellationToken cancellationToken)
    {
        if (_archive == null)
        {
            throw new InvalidOperationException($"Cache is not opened. Call {nameof(OpenAsync)} before using the cache.");
        }

        ObjectDisposedException.ThrowIf(_disposed, this);

        string entryName = Encode(plantUmlCode, method);

        ZipArchiveEntry? entry = _archive.GetEntry(entryName);

        if (entry == null)
        {
            return null;
        }

        await using Stream source = await entry.OpenAsync(cancellationToken);
        using StreamReader reader = new(source, Encoding.UTF8);

        return await reader.ReadToEndAsync(cancellationToken);
    }

    public async Task EvictAsync(CancellationToken cancellationToken = default)
    {
        if (_archive == null)
        {
            throw new InvalidOperationException($"Cache is not opened. Call {nameof(OpenAsync)} before using the cache.");
        }

        ObjectDisposedException.ThrowIf(_disposed, this);

        await Task.Run(() =>
        {
            List<ZipArchiveEntry> entries = _archive.Entries
                .OrderBy(entry => entry.LastWriteTime)
                .ToList();

            long currentSize = entries.Sum(entry => entry.Length);

            while (currentSize > MaximumCacheSizeBytes && entries.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                List<ZipArchiveEntry> oldestEntries = entries.Take(10).ToList();
                foreach (ZipArchiveEntry entry in oldestEntries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    currentSize -= entry.Length;
                    entry.Delete();
                }

                entries.RemoveRange(0, oldestEntries.Count);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

}