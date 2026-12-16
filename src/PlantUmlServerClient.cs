//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Buffers;
using System.IO.Compression;
using System.Text;

namespace PlantUmlClient;

internal sealed class PlantUmlServerClient : IDisposable
{
    private static readonly UTF8Encoding WithoutBom
        = new(encoderShouldEmitUTF8Identifier: false);

    private const int UrlMaxLength = 2048;

    private readonly HttpClient _httpClient;
    private bool _disposed;

    public PlantUmlServerClient(Uri serverUrl)
    {
        _httpClient = new HttpClient();
        ServerUrl = serverUrl;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _disposed = true;
    }

    public Uri ServerUrl { get; }

    public async Task<PlantumlResult> RenderAsync(string plantUmlDiagram, HttpMethod method, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrEmpty(plantUmlDiagram);

        var lineEndingNormalized = plantUmlDiagram.ReplaceLineEndings("\n");
        if (method == HttpMethod.Get)
        {
            Uri? encoded = EncodeUrl(lineEndingNormalized);
            if (encoded is null)
            {
                return new Error($"Encoded URL is too long (max {UrlMaxLength} bytes)", ExitCodes.EncodingError);
            }

            return await MakeGetRequest(encoded, cancellationToken);

        }
        else if (method == HttpMethod.Post)
        {
            return await MakePostRequest(lineEndingNormalized, cancellationToken);
        }

        throw new InvalidOperationException($"Unsupported HTTP method: {method}");
    }

    private async Task<PlantumlResult> MakePostRequest(string lineEndingNormalized, CancellationToken cancellationToken)
    {
        var urlBuilder = new UriBuilder
        {
            Host = ServerUrl.Host,
            Scheme = ServerUrl.Scheme,
            Port = ServerUrl.Port,
            Path = $"{ServerUrl.AbsolutePath.TrimEnd('/')}/svg"
        };

        var content = new StringContent(lineEndingNormalized, WithoutBom, "text/plain");

        using HttpResponseMessage response = await _httpClient.PostAsync(urlBuilder.Uri, content, cancellationToken);

        return response.IsSuccessStatusCode
            ? await response.Content.ReadAsStringAsync(cancellationToken)
            : new Error($"Request failed with status code {response.StatusCode}", ExitCodes.HttpError);
    }

    private async Task<PlantumlResult> MakeGetRequest(Uri encoded, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(encoded,
                                                                        HttpCompletionOption.ResponseHeadersRead,
                                                                        cancellationToken);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadAsStringAsync(cancellationToken)
            : new Error($"Request failed with status code {response.StatusCode}", ExitCodes.HttpError);
    }

    private Uri? EncodeUrl(string plantuml)
    {
        byte[] input = ArrayPool<byte>.Shared.Rent(WithoutBom.GetByteCount(plantuml));
        try
        {
            int inputLength = WithoutBom.GetBytes(plantuml.AsSpan(), input.AsSpan());
            byte[] buffer = ArrayPool<byte>.Shared.Rent(UrlMaxLength);
            try
            {
                if (DeflateEncoder.TryCompress(input.AsSpan(0, inputLength), buffer, out int bytesWritten, quality: 9))
                {
                    if (bytesWritten > UrlMaxLength)
                    {
                        return null;
                    }
                    var request = Encode(buffer, bytesWritten);

                    var urlBuilder = new UriBuilder
                    {
                        Host = ServerUrl.Host,
                        Scheme = ServerUrl.Scheme,
                        Port = ServerUrl.Port,
                        Path = $"{ServerUrl.AbsolutePath.TrimEnd('/')}/svg/{request}"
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
