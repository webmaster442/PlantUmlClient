//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Buffers;
using System.IO.Compression;
using System.Text;

namespace PlantUmlClient;

internal static class PlantUmlUrlEncoder
{
    private static readonly UTF8Encoding WithoutBom
        = new(encoderShouldEmitUTF8Identifier: false);

    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";
    private const int MaxLength = 2048;

    internal static Uri? Encode(Uri serverUrl, string plantuml)
    {
        byte[] input = ArrayPool<byte>.Shared.Rent(WithoutBom.GetByteCount(plantuml));
        try
        {
            int inputLength = WithoutBom.GetBytes(plantuml.AsSpan(), input.AsSpan());
            byte[] buffer = ArrayPool<byte>.Shared.Rent(MaxLength);
            try
            {
                if (DeflateEncoder.TryCompress(input.AsSpan(0, inputLength), buffer, out int bytesWritten, quality: 9))
                {
                    if (bytesWritten > MaxLength)
                    {
                        return null;
                    }
                    var request = Encode(buffer, bytesWritten);

                    var urlBuilder = new UriBuilder
                    {
                        Host = serverUrl.Host,
                        Scheme = serverUrl.Scheme,
                        Path = $"{serverUrl.AbsolutePath.TrimEnd('/')}/svg/{request}"
                    };

                    return urlBuilder.Uri;
                }
                else
                {
                    return null;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(input);
        }
    }

    private static string Encode(byte[] buffer, int bytesWritten)
    {
        return string.Create(((bytesWritten + 2) / 3) * 4, (buffer, bytesWritten), static (result, state) =>
        {
            ReadOnlySpan<byte> input = state.buffer.AsSpan(0, state.bytesWritten);
            for (int i = 0, outputIndex = 0; i < input.Length; i += 3, outputIndex += 4)
            {
                int b1 = input[i];
                int b2 = i + 1 < input.Length ? input[i + 1] : 0;
                int b3 = i + 2 < input.Length ? input[i + 2] : 0;

                result[outputIndex] = Alphabet[b1 >> 2];
                result[outputIndex + 1] = Alphabet[((b1 & 0x03) << 4) | (b2 >> 4)];
                result[outputIndex + 2] = Alphabet[((b2 & 0x0F) << 2) | (b3 >> 6)];
                result[outputIndex + 3] = Alphabet[b3 & 0x3F];
            }
        });
    }
}