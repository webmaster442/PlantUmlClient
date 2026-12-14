//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using PlantUmlClient;

try
{
    Arguments arguments = new();
    if (!arguments.Parse(args))
    {
        return ExitCodes.InvalidArguments;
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

    Uri? uri = PlantUmlUrlEncoder.Encode(arguments.ServerUrl, plantuml);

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