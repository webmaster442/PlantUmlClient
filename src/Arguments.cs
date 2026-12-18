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

    private const int MaximumTimeoutSeconds = 90;

    public Arguments()
    {
        ServerUrl = new Uri("https://www.plantuml.com/plantuml");
        TimeoutSeconds = 15;
        HttpMethod = HttpMethod.Get;
    }

    public bool Parse(string[] args)
    {
        Uri serverUrl = ServerUrl;
        int timeoutSeconds = TimeoutSeconds;
        HttpMethod httpMethod = HttpMethod;
        HashSet<string> seen = new(StringComparer.Ordinal);

        for (int i = 0; i < args.Length; i++)
        {
            string argument = args[i];
            if (argument is not ("--server" or "--timeout" or "--post"))
            {
                Console.Error.WriteLine($"Unknown argument: {argument}");
                return false;
            }

            if (!seen.Add(argument))
            {
                Console.Error.WriteLine($"Duplicate argument: {argument}");
                return false;
            }

            if (argument == "--post")
            {
                httpMethod = HttpMethod.Post;
                continue;
            }

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                Console.Error.WriteLine($"Missing value for argument: {argument}");
                return false;
            }

            string value = args[++i];
            if (argument == "--server")
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                    || string.IsNullOrEmpty(uri.Host))
                {
                    Console.Error.WriteLine($"Invalid server URL: {value}. An absolute HTTP or HTTPS URL is required.");
                    return false;
                }

                serverUrl = uri;
            }
            else if (argument == "--timeout")
            {
                if (!int.TryParse(value, out int parsedTimeout)
                    || parsedTimeout < 5 || parsedTimeout > MaximumTimeoutSeconds)
                {
                    Console.Error.WriteLine($"Invalid timeout value: {value}. Timeout must be between 5 and {MaximumTimeoutSeconds} seconds.");
                    return false;
                }

                timeoutSeconds = parsedTimeout;
            }
        }

        ServerUrl = serverUrl;
        TimeoutSeconds = timeoutSeconds;
        HttpMethod = httpMethod;
        return true;
    }
}
