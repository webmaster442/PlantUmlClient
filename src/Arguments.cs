//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace PlantUmlClient;

internal sealed class Arguments
{
    public Uri ServerUrl { get; private set; }

    public HttpMethod HttpMethod { get; private set; }

    public int TimeoutSeconds { get; private set; }

    public Arguments()
    {
        ServerUrl = new Uri("https://www.plantuml.com/plantuml");
        TimeoutSeconds = 15;
        HttpMethod = HttpMethod.Get;
    }

    public bool Parse(string[] args)
    {
        if (TryGetValue(args, "--server", out string? serverUrl))
        {
            if (Uri.TryCreate(serverUrl, UriKind.Absolute, out Uri? uri))
            {
                ServerUrl = uri;
                return true;
            }
            else
            {
                Console.Error.WriteLine($"Invalid server URL: {serverUrl}");
                return false;
            }
        }

        if (TryGetValue(args, "--timeout", out string? timeoutValue))
        {
            if (int.TryParse(timeoutValue, out int timeoutSeconds)
                && timeoutSeconds > 4)
            {
                TimeoutSeconds = timeoutSeconds;
                return true;
            }
            else
            {
                Console.Error.WriteLine($"Invalid timeout value: {timeoutValue}. Timeout must be at least 5 seconds.");
                return false;
            }
        }

        if (TryGetFlag(args, "--post"))
        {
            HttpMethod = HttpMethod.Post;
        }

        return true;
    }

    private static bool TryGetFlag(string[] args, string flag)
    {
        for (int i = 0; i < args.Length; i++)
        {
            string current = args[i];
            string? next = i + 1 < args.Length ? args[i + 1] : null;
            if (current == flag && (next == null || next?.StartsWith("--") == true))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TryGetValue(string[] args, string argument, out string? foundValue)
    {
        for (int i = 0; i < args.Length; i++)
        {
            string current = args[i];
            string? next = i + 1 < args.Length ? args[i + 1] : null;
            if (current == argument && next != null)
            {
                foundValue = next;
                return true;
            }
        }

        foundValue = null;
        return false;
    }
}
