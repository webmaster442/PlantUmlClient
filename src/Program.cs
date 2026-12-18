//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;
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

    await cache.OpenAsync(timeOutCts.Token);
    await cache.EvictAsync(timeOutCts.Token);

    using var client = new PlantUmlServerClient(arguments.ServerUrl);

    string? result = await cache.Retrieve(plantuml, arguments.HttpMethod, timeOutCts.Token);

    if (!string.IsNullOrEmpty(result))
    {
        Console.Write(result);
        return ExitCodes.Success;
    }
    else
    {
        PlantumlResult renderResult = await client.RenderAsync(plantuml, arguments.HttpMethod, timeOutCts.Token);
        if (renderResult is Error error)
        {
            Console.Error.WriteLine(error.Message);
            return error.ExitCode;
        }
        else if (renderResult is string responseString)
        {
            string cachedResult = await cache.Store(plantuml, arguments.HttpMethod, responseString, timeOutCts.Token);
            Console.Write(cachedResult);

            return ExitCodes.Success;
        }

        throw new UnreachableException("Unexpected result from PlantUML server.");
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"An error occurred: {ex.Message}");
    return ExitCodes.Crash;
}