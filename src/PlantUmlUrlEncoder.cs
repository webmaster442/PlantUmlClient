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
        var s = new StringBuilder();
        for (var i = 0; i < bytesWritten; i += 3)
        {
            var b1 = buffer[i];
            var b2 = i + 1 < bytesWritten ? buffer[i + 1] : (byte)0;
            var b3 = i + 2 < bytesWritten ? buffer[i + 2] : (byte)0;
            s.Append(Append3Bytes(b1, b2, b3));
        }
        return s.ToString();
    }

    private static char[] Append3Bytes(byte b1, byte b2, byte b3)
    {
        var c1 = b1 >> 2;
        var c2 = (b1 & 0x3) << 4 | b2 >> 4;
        var c3 = (b2 & 0xF) << 2 | b3 >> 6;
        var c4 = b3 & 0x3F;
        return
        [
            EncodeByte((byte) (c1 & 0x3F)),
            EncodeByte((byte) (c2 & 0x3F)),
            EncodeByte((byte) (c3 & 0x3F)),
            EncodeByte((byte) (c4 & 0x3F))
         ];
    }

    private static char EncodeByte(byte b)
    {
        var ascii = Encoding.ASCII;
        if (b < 10)
            return ascii.GetChars([(byte)(48 + b)])[0];
        b -= 10;
        if (b < 26)
            return ascii.GetChars([(byte)(65 + b)])[0];
        b -= 26;
        if (b < 26)
            return ascii.GetChars([(byte)(97 + b)])[0];
        b -= 26;
        if (b == 0)
            return '-';
        if (b == 1)
            return '_';
        return '?';
    }
}