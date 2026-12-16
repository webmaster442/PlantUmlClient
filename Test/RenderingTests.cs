using PlantUmlClient;

namespace PlantumlClient.Test;

[TestFixture]
public class RenderingTests
{
    private PlantUmlServerClient _client;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        _client = new PlantUmlServerClient(new Uri("http://bubu.local:18080/"));
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
    }

    private string ReadEmbedded(string input)
    {
        Stream? embedded = GetType().Assembly.GetManifestResourceStream($"PlantumlClient.Test.Data.{input}")
            ?? throw new FileNotFoundException($"Embedded resource '{input}' not found.");

        using StreamReader reader = new(embedded);

        return reader.ReadToEnd();
    }

    [Test]
    [CancelAfter(10_000)]
    public async Task Test_That_Request_CanBeRendered(
        [Values("json.puml", "timing.puml", "yaml.puml")] string input, 
        [Values] bool usePost, 
        CancellationToken cancellation)
    {
        string rawInput = ReadEmbedded(input);

        var result = await _client.RenderAsync(rawInput, usePost ? HttpMethod.Post : HttpMethod.Get, cancellation);

        if (result is Error error)
        {
            Assert.Fail($"Rendering failed with message: {error.Message}");
        }
        else if (result is string responseString)
        {
            Assert.That(responseString, Is.Not.Null.And.Not.Empty, "Rendered output should not be null or empty.");
            using (Assert.EnterMultipleScope())
            {
                
                Assert.That(responseString, Does.Contain("<svg"), "Rendered output should contain <svg>.");
                Assert.That(responseString, Does.Contain("</svg>"), "Rendered output should contain </svg>.");
            }
        }
        else
        {
            Assert.Fail("Unexpected result type returned from RenderAsync.");
        }
    }
}
