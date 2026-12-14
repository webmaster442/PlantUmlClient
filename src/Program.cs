using PlantUmlClient;

try
{
    string plantuml = Console.In.ReadToEnd();

    if (string.IsNullOrEmpty(plantuml))
    {
        Console.Error.WriteLine("No PlantUML input provided.");
        return ExitCodes.NoInput;
    }

    var cache = new ZipCache();

    Uri? uri = PlantUmlUrlEncoder.Encode(plantuml);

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
        using HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None);
        if (response.IsSuccessStatusCode)
        {
            Stream responseStream = await response.Content.ReadAsStreamAsync();
            string cachedResult = await cache.Store(uri, responseStream, CancellationToken.None);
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