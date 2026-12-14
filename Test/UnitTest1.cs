using PlantUmlClient;

namespace PlantumlClient.Test;

[TestFixture]
public class RenderingTests
{
    private HttpClient _client;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        _client = new HttpClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
    }

    [TestCase("json.puml", "json.svg")]
    [TestCase("timing.puml", "timing.svg")]
    [TestCase("yaml.puml", "yaml.svg")]
    [CancelAfter(10_000)]
    public async Task Test_That_EncodedUrl_CanBeRendered(string input, string output, CancellationToken cancellation)
    {
        string rawInput = ReadEmbedded(input);
        string expectedOutput = ReadEmbedded(output);

        Uri? uri = PlantUmlUrlEncoder.Encode(new Uri("https://www.plantuml.com/plantuml"), rawInput);

        Assert.That(uri, Is.Not.Null, "Failed to encode PlantUML diagram.");

        using HttpResponseMessage response = await _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellation);

        response.EnsureSuccessStatusCode();

        string actualOutput = await response.Content.ReadAsStringAsync(cancellation);

        Assert.That(actualOutput, Is.EqualTo(expectedOutput), "Rendered output does not match expected output.");
    }

    private string ReadEmbedded(string input)
    {
        Stream? embedded = GetType().Assembly.GetManifestResourceStream($"PlantumlClient.Test.Data.{input}")
            ?? throw new FileNotFoundException($"Embedded resource '{input}' not found.");

        using StreamReader reader = new(embedded);

        return reader.ReadToEnd();
    }
}
