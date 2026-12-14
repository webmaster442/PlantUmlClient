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

    private readonly ZipArchive _archive;

    public long MaximumCacheSizeBytes { get; }

    public ZipCache(long maximumCacheSizeBytes = DefaultMaximumCacheSizeBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumCacheSizeBytes);

        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".plantumlcache");

        MaximumCacheSizeBytes = maximumCacheSizeBytes;
        _archive = ZipFile.Open(path, ZipArchiveMode.Update);
    }

    public void Dispose()
    {
        _archive.Dispose();
    }

    private static string Encode(Uri uri)
    {
        ulong hash = FNV1aHash.ComputeHash(uri.ToString());
        return hash.ToString("X16");
    }

    public async Task<string> Store(Uri uri, Stream response, CancellationToken cancellationToken)
    {
        string entryName = Encode(uri);

        _archive.GetEntry(entryName)?.Delete();

        ZipArchiveEntry entry = _archive.CreateEntry(entryName, CompressionLevel.NoCompression);

        await using Stream target = await entry.OpenAsync(cancellationToken);

        return await CacheAndRead(response, target, cancellationToken);
    }

    private static async Task<string> CacheAndRead(Stream response, Stream target, CancellationToken cancellationToken)
    {
        await using Stream destination = target;
        byte[] byteBuffer = new byte[8192];
        char[] charBuffer = new char[Encoding.UTF8.GetMaxCharCount(byteBuffer.Length)];
        Decoder decoder = Encoding.UTF8.GetDecoder();
        StringBuilder content = new();
        bool firstCharacter = true;

        void AppendDecoded(int count)
        {
            int start = 0;
            if (firstCharacter && count > 0)
            {
                firstCharacter = false;
                if (charBuffer[0] == '\uFEFF')
                {
                    start = 1;
                }
            }

            if (count > start)
            {
                content.Append(charBuffer, start, count - start);
            }
        }

        int bytesRead;
        while ((bytesRead = await response.ReadAsync(byteBuffer.AsMemory(), cancellationToken)) > 0)
        {
            await destination.WriteAsync(byteBuffer.AsMemory(0, bytesRead), cancellationToken);
            int charsRead = decoder.GetChars(byteBuffer, 0, bytesRead, charBuffer, 0, false);
            AppendDecoded(charsRead);
        }

        int finalCharsRead = decoder.GetChars(Array.Empty<byte>(), 0, 0, charBuffer, 0, true);
        AppendDecoded(finalCharsRead);
        await destination.FlushAsync(cancellationToken);
        return content.ToString();
    }

    public async Task<string?> Retrieve(Uri uri, CancellationToken cancellationToken)
    {
        string entryName = Encode(uri);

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