using PlantUmlClient;

namespace PlantumlClient.Test;

[TestFixture]
[NonParallelizable]
public class ArgumentsTests
{
    [Test]
    public void Parse_WithoutArguments_UsesDefaults()
    {
        var arguments = new Arguments();

        Assert.That(arguments.Parse([]), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(arguments.ServerUrl, Is.EqualTo(new Uri("https://www.plantuml.com/plantuml")));
            Assert.That(arguments.TimeoutSeconds, Is.EqualTo(15));
            Assert.That(arguments.HttpMethod, Is.EqualTo(HttpMethod.Get));
        }
    }

    private static IEnumerable<TestCaseData> ValidArguments()
    {
        yield return new TestCaseData((object)new[] { "--server", "https://example.com/plantuml", "--timeout", "5", "--post" });
        yield return new TestCaseData((object)new[] { "--post", "--timeout", "5", "--server", "https://example.com/plantuml" });
        yield return new TestCaseData((object)new[] { "--timeout", "5", "--post", "--server", "https://example.com/plantuml" });
    }

    [TestCaseSource(nameof(ValidArguments))]
    public void Parse_ValidOptions_AppliesAllOptions(string[] args)
    {
        var arguments = new Arguments();

        Assert.That(arguments.Parse(args), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(arguments.ServerUrl, Is.EqualTo(new Uri("https://example.com/plantuml")));
            Assert.That(arguments.TimeoutSeconds, Is.EqualTo(5));
            Assert.That(arguments.HttpMethod, Is.EqualTo(HttpMethod.Post));
        }
    }

    [TestCase("5")]
    [TestCase("90")]
    public void Parse_TimeoutBoundaries_CanCreateCancellationTokenSource(string value)
    {
        var arguments = new Arguments();

        Assert.That(arguments.Parse(["--timeout", value]), Is.True);
        Assert.DoesNotThrow(() =>
        {
            using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(arguments.TimeoutSeconds));
        });
    }

    private static IEnumerable<TestCaseData> InvalidArguments()
    {
        yield return new TestCaseData(new string[] { "--unknown" }, "Unknown argument");
        yield return new TestCaseData(new string[] { "unexpected" }, "Unknown argument");
        yield return new TestCaseData(new string[] { "--post", "value" }, "Unknown argument");
        yield return new TestCaseData(new string[] { "--server" }, "Missing value");
        yield return new TestCaseData(new string[] { "--timeout", "--post" }, "Missing value");
        yield return new TestCaseData(new string[] { "--server", "not-a-url" }, "Invalid server URL");
        yield return new TestCaseData(new string[] { "--server", "ftp://example.com" }, "Invalid server URL");
        yield return new TestCaseData(new string[] { "--timeout", "abc" }, "Invalid timeout");
        yield return new TestCaseData(new string[] { "--timeout", "-1" }, "Invalid timeout");
        yield return new TestCaseData(new string[] { "--timeout", "4" }, "Invalid timeout");
        yield return new TestCaseData(new string[] { "--timeout", "4294968" }, "Invalid timeout");
        yield return new TestCaseData(new string[] { "--timeout", "999999999999" }, "Invalid timeout");
        yield return new TestCaseData(new string[] { "--post", "--post" }, "Duplicate argument");
        yield return new TestCaseData(new string[] { "--server", "http://example.com", "--server", "http://other.com" }, "Duplicate argument");
        yield return new TestCaseData(new string[] { "--timeout", "5", "--timeout", "10" }, "Duplicate argument");
        yield return new TestCaseData(new string[] { "--server", "http://example.com", "--timeout", "4" }, "Invalid timeout");
    }

    [TestCaseSource(nameof(InvalidArguments))]
    public void Parse_InvalidArguments_ReportsErrorWithoutChangingValues(string[] args, string error)
    {
        var arguments = new Arguments();
        TextWriter originalError = Console.Error;
        using var output = new StringWriter();
        try
        {
            Console.SetError(output);

            Assert.That(arguments.Parse(args), Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(output.ToString(), Does.Contain(error));
                Assert.That(arguments.ServerUrl, Is.EqualTo(new Uri("https://www.plantuml.com/plantuml")));
                Assert.That(arguments.TimeoutSeconds, Is.EqualTo(15));
                Assert.That(arguments.HttpMethod, Is.EqualTo(HttpMethod.Get));
            }
        }
        finally
        {
            Console.SetError(originalError);
        }
    }
}
