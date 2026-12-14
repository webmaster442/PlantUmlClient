//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;

using PlantUmlClient;

try
{
    Console.OutputEncoding = Encoding.UTF8;

    Arguments arguments = new();
    if (!arguments.Parse(args))
    {
        return ExitCodes.InvalidArguments;
    }

    if (!Console.IsInputRedirected)
    {
        Console.Error.WriteLine("Enter PlantUML, then press Ctrl+Z and Enter (Windows) or Ctrl+D (Linux/macOS).");
    }

    string plantuml = Console.In.ReadToEnd();

    if (string.IsNullOrEmpty(plantuml))
    {
        Console.Error.WriteLine("No PlantUML input provided.");
        return ExitCodes.NoInput;
    }

    using var cache = new ZipCache();

    using var timeOutCts = new CancellationTokenSource(TimeSpan.FromSeconds(arguments.TimeoutSeconds));

    await cache.EvictAsync(timeOutCts.Token);

    var lineEndingNormalized = plantuml.ReplaceLineEndings("\n");

    Uri? uri = PlantUmlUrlEncoder.Encode(arguments.ServerUrl, lineEndingNormalized);

    if (uri == null)
    {
        Console.Error.WriteLine("Failed to encode PlantUML diagram.");
        return ExitCodes.EncodingError;
    }

    string? result = await cache.Retrieve(uri, CancellationToken.None);

    if (!string.IsNullOrEmpty(result))
    {
        Console.Write(result);
        return ExitCodes.Success;
    }
    else
    {
        using var client = new HttpClient();
        using HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeOutCts.Token);
        if (response.IsSuccessStatusCode)
        {
            Stream responseStream = await response.Content.ReadAsStreamAsync();
            string cachedResult = await cache.Store(uri, responseStream, timeOutCts.Token);
            Console.Write(cachedResult);
            return ExitCodes.Success;
        }
        else
        {
            Console.Error.WriteLine($"Failed to retrieve PlantUML diagram. HTTP Status: {response.StatusCode}");
            return ExitCodes.HttpError;
        }
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"An error occurred: {ex.Message}");
    return ExitCodes.Crash;
}